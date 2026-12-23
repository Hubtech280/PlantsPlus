using System;
using System.IO;
using System.Text.Json;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;
using CustomizeLib.MelonLoader;

namespace PlantsPlus.Core.Shop
{
    internal static class RecipeShop
    {
        private static float lastNotice=-10;
        internal static void RegisterLocks()
        {
            foreach(int recipe in new[]{FinalPeas.Frost,FinalPeas.Magma})
            {
                int id=recipe;
                CustomCore.RegisterCustomBanMix((PlantType)id,()=>Owns(id),null,LockedNotice);
            }
        }
        private static void LockedNotice()=>Notice(LocalizationBridge.Select("请先在戴夫商店购买此融合配方。","Buy this fusion recipe in Dave’s shop first.","Achète d’abord cette recette dans la boutique de Dave."));
        private static RecipePurchaseJournal Store(SaveInfo save)
        {
            string path=save.FilePath;
            if(string.IsNullOrWhiteSpace(path))throw new InvalidOperationException("No active save");
            var journal=RecipePurchaseJournal.OpenProfile(path,SaveInfo.GetDataPath());
            if(journal.HasPending && (ReadSavedWallet(path) is not long value || !journal.Recover(value)))
                throw new IOException("Ambiguous pending purchase; no coins changed");
            return journal;
        }

        private static long? ReadSavedWallet(string path)
        {
            try
            {
                using var data=JsonDocument.Parse(File.ReadAllText(path));
                return data.RootElement.TryGetProperty("theMoneyCount",out var coins) && coins.TryGetInt64(out long value)
                    ? value : null;
            }
            catch(IOException) { return null; }
            catch(UnauthorizedAccessException) { return null; }
            catch(JsonException) { return null; }
        }

        internal static bool Owns(int id)
        {
            if(!FinalPeas.IsPea(id))return true;
            try{return Store(SaveInfo.Instance??throw new InvalidOperationException("Native save unavailable")).Owns(id);}catch(Exception e){Plugin.Logger.LogWarning("[Recipe Shop] "+e.Message);return false;}
        }
        internal static string Buy(int id)
        {
            try
            {
                var save=SaveInfo.Instance??throw new InvalidOperationException("Native save unavailable");
                string path=save.FilePath;
                string result=Store(save).Buy(id,()=>GameAPP.theMoneyCount,value=>GameAPP.theMoneyCount=value,
                    ()=>save.SavePlayerData(),()=>ReadSavedWallet(path));
                if(result=="Insufficient")Notice(LocalizationBridge.Select("金币不足。","Not enough coins.","Pas assez de pièces."));
                else if(result=="Failed")Notice(LocalizationBridge.Select("购买未完成。","Purchase could not be completed.","L’achat n’a pas pu être effectué."));
                return result;
            }
            catch(Exception e){Plugin.Logger.LogError("[Recipe Shop] Purchase refused: "+e);return "Failed";}
        }
        internal static void Notice(string text)
        {
            if(Time.unscaledTime-lastNotice<1.5f)return;lastNotice=Time.unscaledTime;
            Il2CppCore.InGameText.Instance?.ShowText(text,2f,false,-400f);
        }
        private static int Recipe(int a,int b)
        {
            if((a==10&&b==1034)||(b==10&&a==1034))return FinalPeas.Frost;
            if((a==16&&b==1319)||(b==16&&a==1319))return FinalPeas.Magma;
            return 0;
        }
        private static bool LockedAt(int column,int row,PlantType ingredient)
        {
            int input=(int)ingredient;var board=Board.Instance;
            if((input!=10&&input!=1034&&input!=16&&input!=1319)||board==null||column<0||row<0||column>=board.columnNum||row>=board.rowNum)return false;
            var plants=Lawnf.Get1x1Plants(column,row);
            for(int i=0;plants!=null&&i<plants.Count;i++)
            {
                var plant=plants[i];if(plant==null)continue;
                int recipe=Recipe((int)ingredient,(int)plant.thePlantType);
                if(recipe!=0&&!Owns(recipe))
                {
                    LockedNotice();return true;
                }
            }
            return false;
        }
        [HarmonyPatch(typeof(CreatePlant),"CheckMix")]
        private static class MixGuard
        {
            [HarmonyPrefix,HarmonyPriority(Priority.First+100)]
            private static bool Prefix(int __0,int __1,PlantType __2,ref Plant __result)
            {if(!LockedAt(__0,__1,__2))return true;__result=null!;return false;}
        }
        private sealed class Placement {internal CardUI? Card;internal int Ingredient;internal bool Fused;}
        private static Placement? placement;
        [HarmonyPatch(typeof(Mouse),"TryToSetPlantByCard")]
        private static class MouseGuard
        {
            [HarmonyPrefix,HarmonyPriority(Priority.First+100)]private static bool Prefix(Mouse __instance)
            {
                placement=null;
                if(LockedAt(__instance.theMouseColumn,__instance.theMouseRow,__instance.thePlantTypeOnMouse))return false;
                placement=new Placement{Card=__instance.theCardOnMouse,Ingredient=(int)__instance.thePlantTypeOnMouse};return true;
            }
            [HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix()
            {
                var done=placement;placement=null;
                if(done?.Fused==true && (done.Ingredient==10||done.Ingredient==16) && done.Card!=null)
                    done.Card.CD=FinalPeaCycle.RechargeProgress(done.Card.fullCD);
            }
            [HarmonyFinalizer]private static void Finalizer(){placement=null;}
        }
        [HarmonyPatch(typeof(CreatePlant),nameof(CreatePlant.SetPlant))]
        private static class Created
        {
            [HarmonyPrefix,HarmonyPriority(Priority.First+100)]
            private static bool Prefix(PlantType __2,bool __5,ref Plant __result)
            {
                int id=(int)__2;var board=Board.Instance;
                // Free scripted placements, demonstrations/editor and sandbox
                // can display a finished plant without buying its recipe.
                if(!FinalPeas.IsPea(id)||__5||board==null||board.boardTag.allCards||board.boardTag.customEdit||Owns(id))return true;
                LockedNotice();__result=null!;return false;
            }
            [HarmonyPostfix]private static void Postfix(Plant __result)
            {if(placement!=null&&__result!=null&&FinalPeas.IsPea((int)__result.thePlantType))placement.Fused=true;}
        }
    }
}
