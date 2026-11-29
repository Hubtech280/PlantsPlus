using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using Il2CppGameLevel;
using UnityEngine;

namespace PlantsPlus.Core.Adventure
{
    internal static class AdventureSeedReward
    {
        private static int boardId;
        private static int[] candidates=Array.Empty<int>();
        private static PrizeMgr? owner;
        private static RewardSequence? sequence;
        private static PlantRewardPage? page;
        private static IntPtr completedPrize;
        private static bool resuming;
        private static bool pickedUp;

        [HarmonyPostfix, HarmonyPatch(typeof(Board), "Start")]
        private static void Capture(Board __instance)
        {
            Clear();
            boardId=__instance.GetInstanceID();
            try
            {
                if(!RewardSequence.EligibleLevel((int)GameAPP.theBoardType,false,
                    __instance.boardTag.customEdit || __instance.boardTag.isIZ || __instance.boardTag.evolutionWar,
                    __instance.boardTag.allCards)) return;
                var rewards=new List<int>();
                int level=GameAPP.theBoardLevel;
                if(GameAPP.theBoardType==LevelType.Advanture)
                {
                    var passed=GameAPP.LevelCompletion;
                    if(passed==null || level<0 || passed.IsCompleted(LevelType.Advanture,level)) return;
                    foreach(int id in RewardSequence.ClassicPlantsForLevel(level))
                        if(!PlantDataManager.IsUnlocked((PlantType)id)) rewards.Add(id);
                }
                else if(GameAPP.theBoardType==LevelType.NewAdvanture)
                {
                    var mapping=AdvantureConfig.unlockLevels;
                    if(mapping!=null)
                        foreach(var pair in mapping)
                            if((int)pair.Value==level && !AdvantureConfig.CheckPlantUnlock(pair.Key))
                                rewards.Add((int)pair.Key);
                }
                else if(GameAPP.theBoardType==LevelType.StarAdvanture &&
                    LevelManager.TryGetLevelData(out var data) && data!=null && !data.Passed)
                {
                    int id=(int)data.PlantUnlockedIfPassedThisLevel;
                    if(id>=0 && !PlantDataManager.IsUnlocked((PlantType)id)) rewards.Add(id);
                }
                var previews=GameAPP.resourcesManager?.plantPreviews;
                rewards.RemoveAll(id=>previews==null || !previews.ContainsKey((PlantType)id));
                candidates=rewards.ToArray();
                Plugin.Logger.LogInfo("[Seed Reward] Board captured | mode="+GameAPP.theBoardType+
                    " | level="+level+" | new plants="+string.Join(",",candidates));
            }
            catch(Exception error)
            {
                candidates=Array.Empty<int>();
                Plugin.Logger.LogWarning("[Seed Reward] Native trophy retained: "+error.Message);
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(PrizeMgr), "Start")]
        private static void Packet(PrizeMgr __instance)
        {
            if(__instance==null || __instance.fake || candidates.Length==0 || owner!=null ||
                Board.Instance==null || Board.Instance.GetInstanceID()!=boardId ||
                !__instance.gameObject.name.StartsWith("TrophyPrefab",StringComparison.Ordinal)) return;
            GameObject? packet=null;
            SpriteRenderer? image=null;
            try
            {
                // Native PrizeMgr keeps its original fall, glow and pickup hit test.
                image=__instance.transform.Find("Image")?.GetComponent<SpriteRenderer>();
                var resources=GameAPP.resourcesManager;
                if(image==null || resources?.CardBgTypes==null ||
                    !resources.CardBgTypes.ContainsKey(CardBgType.Default)) return;
                var preview=resources.plantPreviews[(PlantType)candidates[0]];
                var portrait=preview.GetComponentInChildren<SpriteRenderer>(true);
                if(portrait==null || portrait.sprite==null) return;
                packet=new GameObject("PlantsPlus_RewardPacket");
                packet.layer=image.gameObject.layer;
                packet.transform.SetParent(image.transform,false);
                var background=packet.AddComponent<SpriteRenderer>();
                background.sprite=resources.CardBgTypes[CardBgType.Default];
                background.sortingLayerID=image.sortingLayerID;
                background.sortingOrder=image.sortingOrder+1;
                float height=background.sprite.bounds.size.y;
                packet.transform.localScale=Vector3.one*(1.15f/Mathf.Max(height,0.01f));
                var face=new GameObject("PlantPortrait");
                face.layer=packet.layer;
                face.transform.SetParent(packet.transform,false);
                var faceRenderer=face.AddComponent<SpriteRenderer>();
                faceRenderer.sprite=portrait.sprite;
                faceRenderer.sortingLayerID=background.sortingLayerID;
                faceRenderer.sortingOrder=background.sortingOrder+1;
                var b=portrait.sprite.bounds;
                var card=background.sprite.bounds;
                float scale=Mathf.Min(card.size.x*0.72f/Mathf.Max(b.size.x,0.01f),
                    card.size.y*0.58f/Mathf.Max(b.size.y,0.01f));
                face.transform.localScale=Vector3.one*scale;
                face.transform.localPosition=new Vector3(-b.center.x*scale,card.size.y*0.04f-b.center.y*scale,-0.01f);
                image.enabled=false;
                owner=__instance;
                sequence=new RewardSequence(candidates);
                Plugin.Logger.LogInfo("[Seed Reward] Collectible packet ready | plants="+string.Join(",",candidates));
            }
            catch(Exception error)
            {
                if(packet!=null) UnityEngine.Object.Destroy(packet);
                if(image!=null) image.enabled=true;
                owner=null; sequence=null;
                Plugin.Logger.LogWarning("[Seed Reward] Packet unavailable; native trophy retained: "+error);
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(PrizeMgr), "Clicked")]
        private static bool Pickup(PrizeMgr __instance)
        {
            if(__instance.Pointer==completedPrize) return false;
            if(owner==null || owner.Pointer!=__instance.Pointer || sequence==null) return true;
            if(pickedUp)return false;
            pickedUp=true;
            return true;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(PrizeMgr), nameof(PrizeMgr.GoBack))]
        private static bool PresentationAfterNativePickup(PrizeMgr __instance)
        {
            if(resuming)return true;
            if(owner==null || owner.Pointer!=__instance.Pointer || sequence==null || !pickedUp)return true;
            if(!sequence.TryOpen()) return false;
            try
            {
                page=new PlantRewardPage(Continue);
                page.Show((PlantType)sequence.CurrentPlant);
                Plugin.Logger.LogInfo("[Seed Reward] Page opened; native completion waits for Continue.");
                return false;
            }
            catch(Exception error)
            {
                page?.Dispose(); page=null; sequence=null; owner=null;
                Plugin.Logger.LogError("[Seed Reward] Page failed; continuing native reward: "+error);
                return true;
            }
        }

        private static void Continue()
        {
            if(sequence==null) return;
            int action=sequence.Continue();
            if(action==0) return;
            if(action==1)
            {
                try { page!.Show((PlantType)sequence.CurrentPlant); return; }
                catch(Exception error) { Plugin.Logger.LogError("[Seed Reward] Next preview failed; native continuation: "+error); }
            }
            // Native pickup already finished; resume its original completion once.
            var prize=owner;
            owner=null; sequence=null;
            if(prize==null) {page?.Dispose();page=null;return;}
            completedPrize=prize.Pointer;
            resuming=true;
            try { prize.GoBack(); }
            catch {page?.Dispose();page=null;throw;}
            finally { resuming=false; }
        }

        [HarmonyPostfix,HarmonyPatch(typeof(PrizeMgr),nameof(PrizeMgr.GoBack))]
        private static void NativeResultsReady(PrizeMgr __instance)
        {
            if(!resuming || __instance.Pointer!=completedPrize)return;
            page?.Dispose();page=null;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Board), "OnDestroy")]
        private static void BoardGone(Board __instance)
        {
            if(__instance.GetInstanceID()==boardId) Clear();
        }

        private static void Clear()
        {
            page?.Dispose(); page=null; owner=null; sequence=null;
            candidates=Array.Empty<int>(); completedPrize=IntPtr.Zero; resuming=false;
            pickedUp=false;
        }
    }
}
