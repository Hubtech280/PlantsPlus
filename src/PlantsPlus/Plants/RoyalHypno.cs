using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppAlmanacData;
using Il2CppInterop.Runtime;
using PlantsPlus.Plants;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class RoyalHypno
    {
        internal const int Enhance=6061,Empress=900,Enchantress=917;
        private static bool registered;
        private static GameObject empress=null!,empressPreview=null!;
        private static readonly HashSet<int> consumed=new();
        private static readonly Dictionary<int,Zombie> protectedZombies=new();
        private static Board? protectionBoard;

        internal static void OnStart()
        {
            if(registered)return;
            if(Enum.IsDefined(typeof(PlantType),Enhance)||CustomCore.CustomPlants.ContainsKey((PlantType)Enhance))
                throw new InvalidOperationException("Enhance-shroom ID collision");
            var assembly=typeof(RoyalHypno).Assembly;
            var bundle=CustomCore.GetAssetBundle(assembly,"PlantsPlus.Resources.AssetBundles.enhance_shroom");
            var prefab=bundle?.GetAsset<GameObject>("HypnoShroomPrefab");
            var preview=bundle?.GetAsset<GameObject>("HypnoShroomPreview");
            if(prefab==null||preview==null)throw new InvalidOperationException("Enhance-shroom model/preview missing");
            prefab.transform.localPosition=Vector3.zero;
            V11PlantsBootstrap.IsolateAnimationClips(bundle!,prefab,"Enhance-shroom","idle");
            NativePlantRegistration.Register(Enhance,prefab,preview,new List<(int,int)>{(8,8)},
                0,0,0,300,30,75,"Plant",Il2CppType.Of<EnhanceShroom>());
            var entry=AlmanacContent.EnhanceShroom;
            CustomCore.AddPlantAlmanacStrings((PlantType)Enhance,entry.Name,entry.Info,entry.Introduce,75);
            var royal=CustomCore.GetAssetBundle(assembly,"PlantsPlus.Resources.AssetBundles.empress_shroom_rework");
            empress=royal?.GetAsset<GameObject>("HypnoEmperor1Prefab")!;
            empressPreview=royal?.GetAsset<GameObject>("HypnoEmperor1Preview")!;
            if(empress==null||empressPreview==null)throw new InvalidOperationException("Empress rework model/preview missing");
            empress.transform.localPosition=Vector3.zero;
            // Exported tag indices belong to the asset project: this bundle's
            // 20000 resolves to Card in the game. Glove input needs Plant.
            empress.tag="Plant";empressPreview.tag="Preview";
            V11PlantsBootstrap.IsolateAnimationClips(royal!,empress,"Empress-shroom","idle","summon");
            NativePlantRegistration.Attach(empress,Empress,"HypnoEmperor",Il2CppType.Of<EmpressModel>());
            CustomCore.AddFusion(Empress,1450,Enhance);CustomCore.AddFusion(Empress,Enhance,1450);
            CustomCore.AddFusion(Empress,Enchantress,31);CustomCore.AddFusion(Empress,31,Enchantress);
            registered=true;
            Plugin.Logger.LogInfo("[Royal hypno] Registered Enhance=6061 | DR=50% | native Empress=900 | money tool=5000");
        }
        internal static void OnGameInit()
        {
            Plugin.Logger.LogInfo("[Royal hypno] Init: native data");
            consumed.Clear();protectedZombies.Clear();protectionBoard=null;
            RefreshStats();
            PublishRecipes();
            var resources=GameAPP.resourcesManager;
            if(resources?.plantPrefabs==null||!resources.plantPrefabs.ContainsKey((PlantType)Empress))return;
            var old=resources.plantPrefabs[(PlantType)Empress];
            if(old!=empress)
            {
                var source=old.GetComponent<Plant>();var target=empress.GetComponent<Plant>();
                CopyReferences(target,source);
                // Serialized native five-bite counter is not initialized by Start.
                NativeEmpress.CopyBites(source.Pointer,target.Pointer);
                var anchor=empress.transform.Find("Shoot");
                if(anchor==null){anchor=new GameObject("Shoot").transform;anchor.SetParent(empress.transform,false);}
                anchor.localPosition=source.shoot==null?Vector3.zero:old.transform.InverseTransformPoint(source.shoot.position);
                target.shoot=anchor;
            }
            Configure(empress);
            resources.plantPrefabs[(PlantType)Empress]=empress;
            resources.plantPreviews[(PlantType)Empress]=empressPreview;
            if(resources._plantPrefabs!=null&&resources._plantPrefabs.ContainsKey((PlantType)Empress))
            {
                var skins=resources._plantPrefabs[(PlantType)Empress];
                if(skins.Count>0)skins[0]=empress;
            }
            if(resources._plantPreviews!=null&&resources._plantPreviews.ContainsKey((PlantType)Empress))
            {
                var skins=resources._plantPreviews[(PlantType)Empress];
                if(skins.Count>0)skins[0]=empressPreview;
            }
            if(resources.plantPrefabs.ContainsKey((PlantType)Enhance))Configure(resources.plantPrefabs[(PlantType)Enhance]);
            RefreshAlmanac();
            Plugin.Logger.LogInfo("[Royal hypno] Init: model/preview and native references ready");
        }
        private static void RefreshStats()
        {
            var source=PlantDataManager.GetPlantData(PlantType.HypnoShroom);
            if(source==null||!CustomCore.CustomPlants.TryGetValue((PlantType)Enhance,out var custom))return;
            var data=custom.PlantData;data.cost=source.cost;data.cd=source.cd;data.maxHealth=source.maxHealth;
            custom.PlantData=data;CustomCore.CustomPlants[(PlantType)Enhance]=custom;
            var live=PlantDataManager.GetPlantData((PlantType)Enhance);
            if(live!=null){live.cost=data.cost;live.cd=data.cd;live.maxHealth=data.maxHealth;}
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void PublishRecipes()
        {
            // Native AddRecipe keeps the FIRST parent pair for a plant. Replacing
            // its playable recipe alone leaves disassembly/ancestry as Hypno+Hypno.
            if(NativeEmpress.RemoveParents(Empress))
                MixData.AddRecipe((PlantType)1450,(PlantType)Enhance,(PlantType)Empress);
        }
        private static void CopyReferences(Plant p,Plant source)
        {
            p.plantTag=source.plantTag;
            if(source.bulletLayer.value!=0)p.bulletLayer=source.bulletLayer;
            p.zombieLayer=SpeedyVariantMath.RuntimeMask(p.zombieLayer.value,source.zombieLayer.value,LayerMask.GetMask("Zombie"));
            if(source.plantLayer.value!=0)p.plantLayer=source.plantLayer;
            if(source.potLayer.value!=0)p.potLayer=source.potLayer;
        }
        internal static void Configure(GameObject obj)
        {
            var p=obj.GetComponent<Plant>();if(p==null)return;
            p.anim=obj.GetComponentInChildren<Animator>(true);p.rb=obj.GetComponent<Rigidbody2D>();
            // Native SetLayer root-sorts the axis. A body-only axis splits its
            // group away from the sibling Shadow and lets the shadow overdraw it.
            p.axis=obj.transform;
            if(p.board==null&&Board.Instance!=null)p.board=Board.Instance;
            bool enhance=(int)p.thePlantType==Enhance;
            if(enhance)
            {
                var prefabs=GameAPP.resourcesManager?.plantPrefabs;
                if(prefabs!=null&&prefabs.ContainsKey(PlantType.HypnoShroom))CopyReferences(p,prefabs[PlantType.HypnoShroom].GetComponent<Plant>());
            }
            V11PlantsBootstrap.ApplyLocalAnimationController(obj,enhance?"Enhance-shroom":"Empress-shroom");
            var shadow=obj.transform.Find("Shadow")?.GetComponent<SpriteRenderer>();
            if(shadow!=null)
            {
                var orders=new List<int>();
                foreach(var visual in obj.GetComponentsInChildren<SpriteRenderer>(true))
                    if(visual!=shadow)orders.Add(visual.sortingOrder);
                shadow.sortingOrder=RoyalHypnoRules.ShadowOrder(orders.ToArray());
            }
        }
        private static bool Bite(Zombie zombie,Plant source)
        {
            if(source==null||(int)source.thePlantType!=Enhance||zombie==null)return false;
            if(consumed.Contains(source.GetInstanceID()))return true;
            if(source.dying||!zombie.Alive||zombie.isMindControlled||Board.Instance==null)return false;
            NativeTurnaboutHypnosis.Apply(zombie);
            if(!zombie.isMindControlled)return false; // Preserve native immunity.
            zombie.theHealth=zombie.theMaxHealth;
            // Heal surviving armor; don't resurrect a helmet/shield already lost.
            if(zombie.theFirstArmor!=null&&zombie.theFirstArmor.activeInHierarchy&&zombie.theFirstArmorHealth>0)
                zombie.theFirstArmorHealth=zombie.theFirstArmorMaxHealth;
            if(zombie.theSecondArmor!=null&&zombie.theSecondArmor.activeInHierarchy&&zombie.theSecondArmorHealth>0)
                zombie.theSecondArmorHealth=zombie.theSecondArmorMaxHealth;
            if(protectionBoard!=Board.Instance){protectedZombies.Clear();protectionBoard=Board.Instance;}
            protectedZombies[zombie.GetInstanceID()]=zombie;
            consumed.Add(source.GetInstanceID());
            RoofFusionWork.Queue(Board.Instance,source,(int)PlantType.HypnoShroom,source.thePlantColumn,source.thePlantRow);
            return true;
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool Summon(Plant plant,Money money)
        {
            var board=Board.Instance;
            if(board==null||plant==null||plant.dying||!SuperaquaShroom.IsLiveBoardPlant(plant))return false;
            if(board.theMoney<5000){Shop.RecipeShop.Notice(LocalizationBridge.Select("需要5000金币。","Requires 5000 coins.","Il faut 5 000 pièces."));return false;}
            var pool=new List<ZombieType>();var prefabs=GameAPP.resourcesManager?.zombiePrefabs;
            if(prefabs==null||CreateZombie.Instance==null)return false;
            var terrain=board.GetBoxType(plant.thePlantColumn,plant.thePlantRow);
            bool water=terrain==BoxType.Water||terrain==BoxType.River||terrain==BoxType.Dirt_water;
            foreach(var pair in prefabs)
            {
                var type=pair.Key;
                bool eligible=water?TypeMgr.UltiZombie_level_water(type):TypeMgr.UltiZombie_level(type);
                if(!eligible||pair.Value==null||TypeMgr.IsBossZombie(type)||TypeMgr.IsLeaderZombie(type)||
                    TypeMgr.IsAirZombie(type)||TypeMgr.UselessHypnoZombie(type)||TypeMgr.WaterZombie(type)!=water)continue;
                pool.Add(type);
            }
            if(pool.Count==0){Plugin.Logger.LogWarning("[Empress] No eligible native Purgatory ally on this terrain; no coins spent");return false;}
            var chosen=pool[UnityEngine.Random.Range(0,pool.Count)];
            var zombie=CreateZombie.Instance.SetZombieWithMindControl(plant.thePlantRow,chosen,plant.transform.position.x,true);
            bool created=zombie!=null&&zombie.isMindControlled;
            int cost=RoyalHypnoRules.Payment(board.theMoney,created);
            if(cost>0)money.UsedEvent(plant.thePlantColumn,plant.thePlantRow,cost);
            Plugin.Logger.LogInfo("[Empress] Purgatory summon="+chosen+" | pool="+pool.Count+" | paid="+cost);
            return created;
        }
        internal static void RefreshAlmanac()
        {
            var entries=AlmanacDataLoader.plantDatas;if(entries==null)return;
            foreach(int id in new[]{Empress,Enchantress})
            {
                if(!entries.ContainsKey((PlantType)id))continue;
                var entry=entries[(PlantType)id];if(entry==null)continue;
                int language=(int)LocalizationBridge.Current;
                entry.info=RoyalHypnoAlmanac.Info(id,entry.info??"",language);
                entry.cost=RoyalHypnoAlmanac.Cost(id,language,entry.cost??"");
            }
        }
        [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
        private static class Stats{[HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix()=>RefreshStats();}
        [HarmonyPatch(typeof(MixData),nameof(MixData.InitMixData))]
        private static class RecipeData{[HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix()=>PublishRecipes();}
        [HarmonyPatch(typeof(MixData),nameof(MixData.TryGetMix))]
        private static class Recipes
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix(PlantType a,PlantType b,ref PlantType c,ref bool __result)
            {int result=RoyalHypnoRules.Recipe((int)a,(int)b);if(result==-2)return;c=(PlantType)result;__result=result>=0;}
        }
        [HarmonyPatch(typeof(Zombie),nameof(Zombie.EatEffect))]
        private static class EnhanceBite
        {
            [HarmonyPrefix]private static bool Prefix(Zombie __instance,Plant __0,ref bool __result)
            {
                if(__0==null||(int)__0.thePlantType!=Enhance)return true;
                try{if(!Bite(__instance,__0))return true;__result=true;return false;}
                catch(Exception e){Plugin.Logger.LogError("[Enhance] Bite failed: "+e);return true;}
            }
        }
        [HarmonyPatch(typeof(Zombie),nameof(Zombie.TakeDamage),new[]{typeof(int),typeof(IDamageMaker),typeof(DamageType),typeof(PlantType),typeof(bool)})]
        private static class Protection
        {
            [HarmonyPrefix]private static void Prefix(Zombie __instance,ref int __0,bool __4)
            {
                if(__instance==null||protectedZombies.Count==0)return;
                int id=__instance.GetInstanceID();
                bool marked=protectionBoard==Board.Instance&&protectedZombies.TryGetValue(id,out var zombie)&&zombie==__instance;
                if(marked&&(!__instance.Alive||!__instance.isMindControlled)){protectedZombies.Remove(id);marked=false;}
                __0=RoyalHypnoRules.Damage(__0,marked,__instance.isMindControlled,__4);
            }
        }
        [HarmonyPatch(typeof(Money),nameof(Money.IsGoldPlant))]
        private static class Gold{[HarmonyPostfix]private static void Postfix(PlantType __0,ref bool __result){if((int)__0==Empress)__result=true;}}
        [HarmonyPatch(typeof(Money),nameof(Money.GetSuperSkillCost))]
        private static class Price{[HarmonyPostfix]private static void Postfix(PlantType __0,ref int __result){if((int)__0==Empress)__result=5000;}}
        [HarmonyPatch(typeof(Money),nameof(Money.ReinforcePlant))]
        private static class PaidSummon
        {
            [HarmonyPrefix]private static bool Prefix(Money __instance,Plant __0)
            {
                if(__0==null||(int)__0.thePlantType!=Empress)return true;
                try{Summon(__0,__instance);}catch(Exception e){Plugin.Logger.LogError("[Empress] Summon failed: "+e);}
                return false;
            }
        }
    }
}
namespace PlantsPlus.Plants
{
    public sealed class EnhanceShroom:MonoBehaviour
    {
        public EnhanceShroom(IntPtr pointer):base(pointer){}
        public void Start()=>Core.RoyalHypno.Configure(gameObject);
    }
    public sealed class EmpressModel:MonoBehaviour
    {
        public EmpressModel(IntPtr pointer):base(pointer){}
        public void Start()=>Core.RoyalHypno.Configure(gameObject);
    }
}
