using System;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;
using PlantsPlus.Plants;
using PlantsPlus.Core;

namespace PlantsPlus.Core
{
    internal static class StormionRuntime
    {
        internal static bool Ours(Plant? plant) => plant != null &&
            ((int)plant.thePlantType == Stormion.ID || (int)plant.thePlantType == Blizzarnion.ID);

        internal static Prismflower? Configure( GameObject obj, bool cold)
        {
            var plant = obj.GetComponent<Prismflower>();
            if (plant == null) return null;
            if (!cold)
                V14FourPlants.Configure(obj);
            else
            {
                if (plant.axis == null) plant.axis = obj.transform.Find("Shadow") ?? obj.transform;
                if (plant.rb == null) plant.rb = obj.GetComponent<Rigidbody2D>();
                if (plant.board == null && Board.Instance != null) plant.board = Board.Instance;
                plant.anim = V11PlantsBootstrap.ApplyExactLocalAnimationController(obj, "Blizzarnion") ??
                    obj.GetComponentInChildren<Animator>(true);
            }
            // Native line creation requires Prismflower.prism, but the
            // authored cloud transforms, sprites and 3-state controller
            // remain exactly those of the delivered bundle.
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            if (prefabs != null && prefabs.ContainsKey(PlantType.ElectricOnion))
            {
                var native = prefabs[PlantType.ElectricOnion].GetComponent<Prismflower>();
                if (native != null)
                {
                    plant.prism = native.prism;
                    plant.plantTag = native.plantTag;
                    plant.bulletLayer = native.bulletLayer;
                    plant.zombieLayer = SpeedyVariantMath.RuntimeMask(plant.zombieLayer.value,
                        native.zombieLayer.value, LayerMask.GetMask("Zombie"));
                    plant.plantLayer = native.plantLayer;
                    plant.potLayer = native.potLayer;
                }
            }
            return plant;
        }

        [HarmonyPatch(typeof(Prismflower), "SearchZombieUpdate")]
        private static class Search
        {
            [HarmonyPrefix] private static bool Prefix(Prismflower __instance) => !Ours(__instance);
        }

        [HarmonyPatch(typeof(ParticleManager), nameof(ParticleManager.Spawn), new[] {
            typeof(ParticleType), typeof(Vector3), typeof(int), typeof(bool),
            typeof(Il2CppSystem.Nullable<Quaternion>), typeof(Transform) })]
        private static class LightningImpact
        {
            [HarmonyPostfix]
            private static void Postfix(ParticleType __0, GameObject __result)
            {
                if (__0 == ParticleType.ElectricSplat) StormionLightning.CaptureImpact(__result);
            }
        }

        [HarmonyPatch(typeof(Prismflower), "AnimShoot")]
        private static class Shoot
        {
            [HarmonyPrefix]
            private static bool Prefix(Prismflower __instance)
            {
                if (!Ours(__instance)) return true;
                if ((int)__instance.thePlantType == Stormion.ID)
                    __instance.GetComponent<Stormion>()?.ResolveShot();
                else __instance.GetComponent<Blizzarnion>()?.ResolveShot();
                return false;
            }
        }

        [HarmonyPatch(typeof(Prismflower), "AttackOtherZombie")]
        private static class NoOldChain
        {
            [HarmonyPrefix] private static bool Prefix(Prismflower __instance) => !Ours(__instance);
        }

        [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.CheckBox))]
        private static class UpgradeOnly
        {
            // The one secret card-on-Icytronion route is only visible to
            // game placement, never published as an ordinary fusion pair.
            [HarmonyPrefix]
            private static void Prefix(PlantType theSeedType, out int __state)
            { __state = BlizzarnionBootstrap.EnterPlacement(theSeedType); }

            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix(int theBoxColumn, int theBoxRow,
                PlantType theSeedType, ref bool __result)
            {
                if ((int)theSeedType != Stormion.ID || !__result) return;
                var moving = Mouse.Instance?.thePlantOnGlove;
                bool relocating = moving != null && (int)moving.thePlantType == Stormion.ID;
                bool parent = false;
                var plants = Lawnf.Get1x1Plants(theBoxColumn, theBoxRow);
                for (int i = 0; plants != null && i < plants.Count; ++i)
                {
                    var p = plants[i];
                    if (p != null && V14FourPlants.Live(p) &&
                        (p.thePlantType == PlantType.ElectricOnion ||
                         (int)p.thePlantType == Icytronion.IcytronionID)) parent = true;
                }
                __result = V14FourPlantRules.CanPlaceStormion(relocating, parent);
            }

            [HarmonyFinalizer]
            private static Exception? Finalizer(Exception? __exception, int __state)
            { BlizzarnionBootstrap.LeavePlacement(__state); return __exception; }
        }
    }
}

namespace PlantsPlus.Plants
{
    public sealed class Stormion : MonoBehaviour
    {
        public const int ID = 6051;
        private StormionClouds? clouds;

        public Stormion(IntPtr ptr) : base(ptr) { }

        public void Start()
        {
            var plant = StormionRuntime.Configure(gameObject, false);
            if (plant != null) clouds = new StormionClouds(plant, false);
        }
        public void Update() => clouds?.Tick();
        public void LateUpdate() => clouds?.LateTick();
        public void ResolveShot() => clouds?.ResolveShot();
        public void OnDisable() => clouds?.Clear();
        public void OnDestroy() => clouds?.Clear();
    }
}
