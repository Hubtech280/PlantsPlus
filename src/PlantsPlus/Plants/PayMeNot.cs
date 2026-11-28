using System;
using System.Collections.Generic;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class PayMeNot
    {
        internal const int ID=6067;
        internal static void OnStart()
        {
            try
            {
                if(Enum.IsDefined(typeof(PlantType),ID))throw new InvalidOperationException("ID collision");
                var bundle=CustomCore.GetAssetBundle(typeof(PayMeNot).Assembly,"PlantsPlus.Resources.AssetBundles.pay-me-not");
                var model=bundle?.GetAsset<GameObject>("ShulkflowerPrefab");
                var preview=bundle?.GetAsset<GameObject>("ShulkflowerPreview");
                if(bundle==null||model==null||preview==null)throw new InvalidOperationException("Missing Pay-me-not assets");
                model.tag="Plant";preview.tag="Preview";
                V11PlantsBootstrap.IsolateAnimationClips(bundle,model,"Pay-me-not","idle","shoot","shoot_loop");
                int a=(int)PlantType.Marigold,b=(int)PlantType.Shulkflower;
                NativePlantRegistration.Register(ID,model,preview,new(){(a,b),(b,a)},1.5f,0,20,300,7.5f,125,"Shulkflower",
                    Il2CppInterop.Runtime.Il2CppType.Of<Plants.FusionAttackRunner>());
                var entry=AlmanacContent.ForCurrentLanguage(AlmanacContent.PayMeNot);
                CustomCore.AddPlantAlmanacStrings((PlantType)ID,entry.Name,entry.Info,entry.Introduce,125);
            }
            catch(Exception e){Plugin.Logger.LogError("[Pay-me-not] "+e);}
        }
        internal static void OnGameInit()
        {
            var type=(PlantType)ID;
            if(!CustomCore.CustomPlants.TryGetValue(type,out var custom))return;
            var stock=PlantDataManager.GetPlantData(PlantType.Shulkflower);
            if(stock==null)return;
            CopyStats(stock,custom.PlantData);
            CustomCore.CustomPlants[type]=custom;
            var modified=PlantDataManager.PlantData_Modified;
            if(modified!=null&&modified.ContainsKey(type))CopyStats(stock,modified[type]);
        }
        private static void CopyStats(PlantDataManager.PlantData source,PlantDataManager.PlantData target)
        {target.attackDamage=source.attackDamage;target.attackInterval=source.attackInterval;target.maxHealth=source.maxHealth;}
        [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
        private static class Stats
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix()=>OnGameInit();
        }
        [HarmonyPatch(typeof(Plant),nameof(Plant.Start))]
        private static class Animation
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance)
            {
                if((int)__instance.thePlantType!=ID)return;
                RuntimeAnimatorController? nativeStates=null;
                var prefabs=GameAPP.resourcesManager?.plantPrefabs;
                if(prefabs!=null&&prefabs.ContainsKey(PlantType.Shulkflower))
                {
                    var stock=prefabs[PlantType.Shulkflower].GetComponent<Plant>();
                    if(stock!=null){__instance.zombieLayer=stock.zombieLayer;__instance.bulletLayer=stock.bulletLayer;}
                    nativeStates=prefabs[PlantType.Shulkflower].GetComponentInChildren<Animator>(true)?.runtimeAnimatorController;
                }
                // Saw-me-not's shoot_loop state installs the native attack state.
                // Preserve that behaviour and remap only the three visual clips.
                V11PlantsBootstrap.ApplyLocalAnimationController(__instance.gameObject,"Pay-me-not",nativeStates);
                __instance.anim=__instance.GetComponentInChildren<Animator>(true);
                if(__instance.axis==null)__instance.axis=__instance.transform.Find("Shadow")??__instance.transform;
            }
        }
        internal static void PaySilver(Plant p)=>CreateItem.Instance?.SetCoin(p.thePlantColumn,p.thePlantRow,(int)ItemType.SilverCoin,0);
        internal static void PayKill(Plant p)
        {
            float roll=UnityEngine.Random.value;
            if(roll<.005f)CreateItem.Instance?.SetCoin(p.thePlantColumn,p.thePlantRow,(int)ItemType.DiamondCoin,0);
            else if(roll<.155f)CreateItem.Instance?.SetCoin(p.thePlantColumn,p.thePlantRow,(int)ItemType.GoldCoin,0);
        }
        [HarmonyPatch(typeof(Shulkflower),"AttackUpdate")]
        private static class SuppressNative
        {[HarmonyPrefix]private static bool Prefix(Plant __instance)=>(int)__instance.thePlantType!=ID;}
        [HarmonyPatch(typeof(Shulkflower),"SearchUpdate")]
        private static class SuppressNativeSearch
        {[HarmonyPrefix]private static bool Prefix(Plant __instance)=>(int)__instance.thePlantType!=ID;}
    }
}
