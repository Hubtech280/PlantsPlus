using System;
using System.Collections.Generic;
using System.Reflection;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;
using PlantsPlus.Plants;

namespace PlantsPlus.Core
{
    internal static class SpeedyVariants
    {
        private static bool registered;
        private sealed class State
        {
            internal readonly RepeatatoBurst Burst = new();
            internal readonly FearEdge Fear = new();
            internal bool Extra;
            internal int FearCheckedFrame=-1;
            internal bool? ReportedFear;
            internal int FearReports;
        }
        private sealed class ShotContext
        {
            internal IntPtr Plant;
            internal int Type;
            internal bool First;
            internal float Before;
        }
        private static readonly Dictionary<int,State> states = new();
        [ThreadStatic] private static ShotContext? shot;
        internal static void OnStart()
        {
            if (registered) return;
            Register<FlurryShroom>(FlurryShroom.ID, "flurry_shroom", "Flurry-shroom", "fs_",
                new List<(int,int)> {
                    ((int)PlantType.PeaScaredy,(int)PlantType.IceShroom),
                    ((int)PlantType.IceShroom,(int)PlantType.PeaScaredy),
                    ((int)PlantType.IceScaredyShroom,(int)PlantType.Peashooter),
                    ((int)PlantType.Peashooter,(int)PlantType.IceScaredyShroom) }, AlmanacContent.FlurryShroom);
            Register<SpeediestShroom>(SpeediestShroom.ID, "speediest_shroom", "Speediest-shroom", "",
                new List<(int,int)> {
                    ((int)PlantType.PeaScaredy,(int)PlantType.Peashooter),
                    ((int)PlantType.Peashooter,(int)PlantType.PeaScaredy) }, AlmanacContent.SpeediestShroom);
            if (!CustomCore.TypeMgrExtra.IsIcePlant.Contains((PlantType)FlurryShroom.ID))
                CustomCore.TypeMgrExtra.IsIcePlant.Add((PlantType)FlurryShroom.ID);
            registered = true;
        }
        private static void Register<T>(int id, string resource, string label, string prefix,
            List<(int,int)> recipes, AlmanacEntry entry) where T : MonoBehaviour
        {
            if (Enum.IsDefined(typeof(PlantType),id) || CustomCore.CustomPlants.ContainsKey((PlantType)id))
                throw new InvalidOperationException(label + " ID collision: " + id);
            var bundle = CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(), "PlantsPlus.Resources.AssetBundles." + resource);
            var prefab = bundle?.GetAsset<GameObject>("PeaScaredyPrefab");
            var preview = bundle?.GetAsset<GameObject>("PeaScaredyPreview");
            if (bundle == null || prefab == null || preview == null) throw new InvalidOperationException(label + " assets missing");
            V11PlantsBootstrap.IsolateAnimationClips(bundle,prefab,label,
                prefix+"idle",prefix+"shoot",prefix+"scared",prefix+"scaredidle",prefix+"scaredgrow");
            CustomCore.RegisterCustomPlant<PeaScaredy,T>(id,prefab,preview,recipes,1.5f,0f,20,300,7.5f,100);
            CustomCore.AddPlantAlmanacStrings((PlantType)id,entry.Name,entry.Info,entry.Introduce,100);
            Plugin.Logger.LogInfo("[Speedy variants] Registered " + label + " | ID=" + id);
        }
        internal static void OnGameInit()
        {
            RefreshStats();
            TypeData.IcePlants?.Add((PlantType)FlurryShroom.ID);
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            foreach (int id in new[] {FlurryShroom.ID,SpeediestShroom.ID})
                if (prefabs != null && prefabs.ContainsKey((PlantType)id)) Configure(prefabs[(PlantType)id]);
            AlmanacCompatibility.RefreshLoadedData();
        }
        internal static void RefreshStats()
        {
            var source = PlantDataManager.GetPlantData(PlantType.PeaScaredy);
            foreach (int id in new[] {FlurryShroom.ID,SpeediestShroom.ID})
            {
                if (!CustomCore.CustomPlants.TryGetValue((PlantType)id,out var data)) continue;
                PairPlantDataMirror.TryCopy(source,data.PlantData,(a,b) => {
                    b.attackInterval=a.attackInterval; b.produceInterval=a.produceInterval;
                    b.attackDamage=a.attackDamage; b.maxHealth=a.maxHealth; b.cd=a.cd; b.cost=a.cost;
                });
            }
        }
        internal static bool Ours(Plant plant) => plant != null &&
            ((int)plant.thePlantType == FlurryShroom.ID || (int)plant.thePlantType == SpeediestShroom.ID);
        private static bool Live(Plant plant) => Ours(plant) && !plant.dying && plant.thePlantHealth > 0 && SuperaquaShroom.IsLiveBoardPlant(plant);
        private static State Get(Plant plant)
        {
            int key = plant.gameObject.GetInstanceID();
            if (!states.TryGetValue(key,out var state)) states[key] = state = new State();
            return state;
        }
        internal static void Configure(GameObject obj)
        {
            var plant = obj.GetComponent<PeaScaredy>();
            if (plant == null) return;
            string label = (int)plant.thePlantType == FlurryShroom.ID ? "Flurry-shroom" : "Speediest-shroom";
            if (!V11PlantsBootstrap.ApplyNativeFearControllerWithLocalClips(obj,label))
                V11PlantsBootstrap.ApplyLocalAnimationController(obj,label);
            V11PlantsBootstrap.EnsureShooterRuntimeReferences(plant,label);
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            if (prefabs != null && prefabs.ContainsKey(PlantType.PeaScaredy))
            {
                var native = prefabs[PlantType.PeaScaredy].GetComponent<Plant>();
                if (native != null) {
                    plant.plantTag=native.plantTag;
                    plant.bulletLayer=SpeedyVariantMath.RuntimeMask(plant.bulletLayer.value,native.bulletLayer.value,0);
                    plant.plantLayer=SpeedyVariantMath.RuntimeMask(plant.plantLayer.value,native.plantLayer.value,0);
                    plant.zombieLayer=SpeedyVariantMath.RuntimeMask(plant.zombieLayer.value,native.zombieLayer.value,LayerMask.GetMask("Zombie"));
                    plant.potLayer=SpeedyVariantMath.RuntimeMask(plant.potLayer.value,native.potLayer.value,0);
                }
            }
        }
        internal static void Init(GameObject obj) { Configure(obj); var plant=obj.GetComponent<Plant>(); if (plant != null) Get(plant); }
        internal static void Forget(GameObject obj) => states.Remove(obj.GetInstanceID());
        internal static void Tick(GameObject obj)
        {
            var plant = obj.GetComponent<PeaScaredy>();
            if (plant == null || !states.TryGetValue(obj.GetInstanceID(),out var state)) return;
            if (!Live(plant)) { state.Burst.Cancel(); return; }
            if (!plant.Active || GameAPP.theGameStatus != GameStatus.InGame || Time.timeScale <= 0) return;
            // Keep the game's own radius, collider and immunity checks. If the
            // inherited native Unity message did not run this frame, dispatch
            // its detector explicitly rather than approximate fear in managed code.
            bool protectedByPumpkin=plant.PumpkinType==PlantType.ScaredyPumpkin;
            if (protectedByPumpkin && plant.anim != null) plant.anim.SetBool("NearZombie",false);
            if (SpeedyVariantMath.ShouldScanFear(state.FearCheckedFrame==Time.frameCount,protectedByPumpkin)) plant.GetNearZombies();
            bool scared = plant.anim != null && plant.anim.GetBool("NearZombie");
            ObserveFear(plant,scared);
            if (scared) { state.Burst.Cancel(); return; }
            if (!state.Burst.Advance(Time.deltaTime,true)) return;
            state.Extra=true;
            try { plant.PublicShoot1(); }
            finally { state.Extra=false; }
        }
        private static float SelfSpeed(Plant plant) => plant.speedAdder != null && plant.speedAdder.ContainsKey(PlantSpeedAdder.Self)
            ? plant.speedAdder[PlantSpeedAdder.Self] : 0f;

        [HarmonyPatch(typeof(PeaScaredy),"Shoot1")]
        private static class Shot
        {
            [HarmonyPrefix]
            private static void Prefix(PeaScaredy __instance,out ShotContext? __state)
            {
                __state=shot;
                shot = Live(__instance) ? new ShotContext { Plant=__instance.Pointer,Type=(int)__instance.thePlantType,
                    First=!Get(__instance).Extra,Before=SelfSpeed(__instance) } : null;
            }
            [HarmonyPostfix]
            private static void Postfix(PeaScaredy __instance,Bullet __result)
            {
                if (shot == null || shot.Plant != __instance.Pointer || __result == null || !Live(__instance)) return;
                // PublicShoot1 dispatches the extra bullet without the outer
                // animation-event wrapper; retain native ownership on both.
                __result.from=__instance;
                __result.fromType=__instance.thePlantType;
                if (shot.Type != SpeediestShroom.ID || !shot.First) return;
                // Always measure the native capped gain. One path, even when
                // native AddSpeed is inlined; never halve unrelated speed buffs.
                float after=SelfSpeed(__instance);
                float adjusted=SpeedyVariantMath.Boost(shot.Before,after,true);
                if (adjusted != after)
                {
                    float nativeAttribute=__instance.attributeSpeed;
                    float animation=__instance.anim != null ? __instance.anim.GetFloat("ShootSpeed") : 1f;
                    __instance.ModifySpeed(PlantSpeedAdder.Self,adjusted);
                    __instance.ModifyDamage(PlantDamageAdder.Self,__instance.attributeSpeed,false,
                        new Il2CppSystem.Nullable<float>(float.MaxValue));
                    __result.Damage=__instance.attackDamage;
                    if (__instance.anim != null)
                        __instance.anim.SetFloat("ShootSpeed",SpeedyVariantMath.AnimationSpeed(animation,nativeAttribute,__instance.attributeSpeed));
                }
                Get(__instance).Burst.Queue();
            }
            [HarmonyFinalizer]
            private static Exception? Finalizer(Exception? __exception,ShotContext? __state) { shot=__state; return __exception; }
        }
        [HarmonyPatch(typeof(CreateBullet),nameof(CreateBullet.SetBullet),new Type[] {typeof(float),typeof(float),typeof(int),typeof(BulletType),typeof(BulletMoveWay),typeof(bool)})]
        private static class Projectile
        {
            [HarmonyPrefix]
            private static void Prefix(ref BulletType theBulletType)
            { if (shot?.Type == FlurryShroom.ID) theBulletType=BulletType.Bullet_snowPea; }
        }
        [HarmonyPatch(typeof(PeaScaredy),"ScaredEvent")]
        private static class Fear
        {
            [HarmonyPostfix]
            private static void Postfix(PeaScaredy __instance)
            {
                if (!Live(__instance)) return;
                ObserveFear(__instance,true);
            }
        }
        [HarmonyPatch(typeof(ScaredyShroom),"GetNearZombies")]
        private static class FearScan
        {
            [HarmonyPostfix]
            private static void Postfix(ScaredyShroom __instance)
            {
                if (!Live(__instance)) return;
                Get(__instance).FearCheckedFrame=Time.frameCount;
            }
        }
        private static void ObserveFear(Plant plant,bool scared)
        {
                var state=Get(plant);
                if (state.ReportedFear != scared && state.FearReports++ < 12)
                {
                    state.ReportedFear=scared;
                    Plugin.Logger.LogInfo("[Speedy fear] plant="+(int)plant.thePlantType+" | near="+scared+
                        " | zombieMask="+plant.zombieLayer.value+" | nativeScanFrame="+state.FearCheckedFrame);
                }
                if (scared) state.Burst.Cancel();
                if (!state.Fear.Observe(scared) || (int)plant.thePlantType != FlurryShroom.ID) return;
                var zombies=Lawnf.GetAllZombies(false);
                for (int i=0; zombies != null && i<zombies.Count; i++)
                {
                    var zombie=zombies[i];
                    if (zombie == null || !zombie.Alive || zombie.isMindControlled) continue;
                    int column=Lawnf.GetColumnFromX(zombie.transform.position.x);
                    if (SpeedyVariantMath.InFreezeArea(plant.thePlantColumn,plant.thePlantRow,column,zombie.theZombieRow))
                        zombie.SetFreeze(4f);
                }
        }
        [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
        private static class StatsReady
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)] private static void Postfix() => RefreshStats();
        }
    }
}
namespace PlantsPlus.Plants
{
    public sealed class FlurryShroom : MonoBehaviour
    {
        public const int ID=6045;
        public FlurryShroom(IntPtr ptr):base(ptr) { }
        public void Start() => Core.SpeedyVariants.Init(gameObject);
        public void Update() => Core.SpeedyVariants.Tick(gameObject);
        public void OnDestroy() => Core.SpeedyVariants.Forget(gameObject);
    }
    public sealed class SpeediestShroom : MonoBehaviour
    {
        public const int ID=6046;
        public SpeediestShroom(IntPtr ptr):base(ptr) { }
        public void Start() => Core.SpeedyVariants.Init(gameObject);
        public void Update() => Core.SpeedyVariants.Tick(gameObject);
        public void OnDestroy() => Core.SpeedyVariants.Forget(gameObject);
    }
}
