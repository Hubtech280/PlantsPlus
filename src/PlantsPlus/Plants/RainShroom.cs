using System;
using System.Collections.Generic;
using System.Reflection;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Plants;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class RainShroomBootstrap
    {
        private const string Label="Rain-shroom";
        private static bool registered;
        private static readonly Dictionary<int,List<Transform>> ammoNodes=new();
        internal static void OnStart()
        {
            if(registered)return;
            var type=(PlantType)RainShroom.ID;
            if(Enum.IsDefined(typeof(PlantType),RainShroom.ID)||CustomCore.CustomPlants.ContainsKey(type))throw new InvalidOperationException("Rain-shroom ID collision");
            var bundle=CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(),"PlantsPlus.Resources.AssetBundles.rain_shroom");
            var prefab=bundle?.GetAsset<GameObject>("SmallPuffPrefab");
            var preview=bundle?.GetAsset<GameObject>("SmallPuffPreview");
            if(bundle==null||prefab==null||preview==null)throw new InvalidOperationException("Rain-shroom assets missing");
            foreach(var stale in prefab.GetComponents<Plant>())UnityEngine.Object.DestroyImmediate(stale);
            V11PlantsBootstrap.IsolateAnimationClips(bundle,prefab,Label,"rs_idle","rs_shoot");
            NativePlantRegistration.Register(RainShroom.ID,prefab,preview,
                new List<(int,int)>{(LobShroom.ID,(int)PlantType.WaterAloes),((int)PlantType.WaterAloes,LobShroom.ID)},
                1.5f,0f,20,300,7.5f,75,"WaterAloes",Il2CppType.Of<RainShroom>());
            ShrapnelRules.EnsurePuff(CustomCore.TypeMgrExtra.IsPuff,type);
            var entry=AlmanacContent.RainShroom;
            CustomCore.AddPlantAlmanacStrings(type,entry.Name,entry.Info,entry.Introduce,75);
            registered=true;
            Plugin.Logger.LogInfo("[Rain-shroom] Registered | ID=6055 | native WaterAloes projectiles and charges | puff stack three");
        }
        internal static void RefreshStats()
        {
            var type=(PlantType)RainShroom.ID;
            if(!registered||!CustomCore.CustomPlants.TryGetValue(type,out var custom))return;
            var source=PlantDataManager.GetPlantData(PlantType.WaterAloes);if(source==null)return;
            PairPlantDataMirror.TryCopy(source,custom.PlantData,(a,b)=>
            {b.attackInterval=a.attackInterval;b.produceInterval=a.produceInterval;b.attackDamage=a.attackDamage;b.maxHealth=a.maxHealth;b.cd=a.cd;b.cost=a.cost;});
            CustomCore.CustomPlants[type]=custom;
            var modified=PlantDataManager.PlantData_Modified;
            if(modified!=null&&modified.ContainsKey(type))
            {var b=modified[type];b.attackInterval=source.attackInterval;b.produceInterval=source.produceInterval;b.attackDamage=source.attackDamage;b.maxHealth=source.maxHealth;b.cd=source.cd;b.cost=source.cost;}
        }
        internal static void OnGameInit()
        {
            ammoNodes.Clear();
            RefreshStats();var type=(PlantType)RainShroom.ID;
            ShrapnelRules.EnsurePuff(CustomCore.TypeMgrExtra.IsPuff,type);TypeData.PuffPlants?.Add(type);
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs!=null&&prefabs.ContainsKey(type))Configure(prefabs[type]);
            AlmanacCompatibility.RefreshLoadedData();
        }
        internal static void Configure(GameObject obj)
        {
            var component=obj.GetComponent<Plant>();if(component==null||(int)component.thePlantType!=RainShroom.ID)return;
            var plant=new Thrower(component.Pointer);
            V11PlantsBootstrap.EnsureShooterRuntimeReferences(plant,Label);
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs!=null&&prefabs.ContainsKey(PlantType.WaterAloes))
            {
                var nativeComponent=prefabs[PlantType.WaterAloes].GetComponent<Plant>();
                if(nativeComponent!=null)
                {
                    var native=new Thrower(nativeComponent.Pointer);
                    plant.flightTime=native.flightTime;plant.plantTag=native.plantTag;
                    plant.zombieLayer=native.zombieLayer;plant.bulletLayer=native.bulletLayer;
                    plant.plantLayer=native.plantLayer;plant.potLayer=native.potLayer;
                }
            }
            var tag=plant.plantTag;tag.puffPlant=true;plant.plantTag=tag;
            V11PlantsBootstrap.ApplyNativeShooterControllerWithLocalClips(obj,Label,PlantType.WaterAloes);
        }
        internal static void AmmoVisual(GameObject obj,bool ice)
        {
            int id=obj.GetInstanceID();
            if(!ammoNodes.TryGetValue(id,out var nodes))
            {
                nodes=new List<Transform>();
                foreach(var t in obj.GetComponentsInChildren<Transform>(true))if(RainVisualRules.IsNode(t.name))nodes.Add(t);
                ammoNodes[id]=nodes;
            }
            foreach(var t in nodes)
            {
                if(t==null)continue;
                bool active=RainVisualRules.Active(t.name,ice?1:0);
                if(t.gameObject.activeSelf!=active)t.gameObject.SetActive(active);
                var renderer=t.GetComponent<SpriteRenderer>();
                // spore_ball is the shared animated parent, not a separate shot.
                // Hide only its own legacy renderer; never its children.
                if(renderer!=null)renderer.enabled=RainVisualRules.Renderer(t.name,ice?1:0);
            }
        }
        internal static void ForgetAmmo(GameObject obj){if(obj!=null)ammoNodes.Remove(obj.GetInstanceID());}
        [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
        private static class Stats{[HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix()=>RefreshStats();}
    }
}
namespace PlantsPlus.Plants
{
    public sealed class RainShroom:MonoBehaviour
    {
        public const int ID=6055;
        public RainShroom(IntPtr pointer):base(pointer){}
        public void Start(){Core.RainShroomBootstrap.Configure(gameObject);SyncVisual();}
        public void LateUpdate()=>SyncVisual();
        public void OnDestroy()=>Core.RainShroomBootstrap.ForgetAmmo(gameObject);
        private void SyncVisual()
        {
            var plant=GetComponent<Plant>();if(plant==null)return;
            Core.RainShroomBootstrap.AmmoVisual(gameObject,plant.attributeCount>0);
        }
    }
}
