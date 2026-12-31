using System;
using System.Collections.Generic;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Plants;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class BlizzarnionBootstrap
    {
        private const string Label = "Blizzarnion";
        private static PlantType Kind => (PlantType)Blizzarnion.ID;
        private static bool registered;
        [ThreadStatic] private static int placementDepth;

        internal static void OnStart()
        {
            if (registered) return;
            if (Enum.IsDefined(typeof(PlantType), Blizzarnion.ID) ||
                CustomCore.CustomPlants.ContainsKey(Kind))
                throw new InvalidOperationException("Blizzarnion ID collision: " + Blizzarnion.ID);
            var bundle = CustomCore.GetAssetBundle(typeof(BlizzarnionBootstrap).Assembly,
                "PlantsPlus.Resources.AssetBundles.blizzarnion");
            var prefab = bundle?.GetAsset<GameObject>("ElectricOnionPrefab");
            var preview = bundle?.GetAsset<GameObject>("ElectricOnionPreview");
            if (bundle == null || prefab == null || preview == null)
                throw new InvalidOperationException(Label + " authored prefabs missing.");
            V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, Label,
                "idle", "shoot1", "shoot2", "shoot3", "electric");
            prefab.tag = "Plant"; preview.tag = "Preview";
            // Publish only the canonical visible fusion, both directions.
            // The context-gated upgrade paths below never register a recipe
            // in CustomCore, MixData._recipes or the Almanac tree.
            int storm = Stormion.ID, ice = (int)PlantType.IceShroom;
            NativePlantRegistration.Register(Blizzarnion.ID, prefab, preview,
                new List<(int, int)> { (storm, ice), (ice, storm) },
                1.5f, 0f, 100, 300, 7.5f, 225, "Prismflower", Il2CppType.Of<Blizzarnion>());
            registered = true;
            if (!CustomCore.TypeMgrExtra.IsIcePlant.Contains(Kind))
                CustomCore.TypeMgrExtra.IsIcePlant.Add(Kind);
            Plugin.Logger.LogInfo("[Blizzarnion] Registered | ID=" + Blizzarnion.ID +
                " | canonical fusion=Stormion + Ice-shroom.");
        }

        private static void RefreshStats()
        {
            if (!registered || !CustomCore.CustomPlants.TryGetValue(Kind, out var custom)) return;
            // The early native Init returns Stormion's registration seed (20/100)
            // before V14 refreshes its real Electronion data. Use the actual observed
            // Stormion values, not the transient donor, at every refresh.
            void Set(PlantDataManager.PlantData dest)
            {
                dest.attackInterval = 1.5f; dest.produceInterval = 0f;
                dest.attackDamage = 100; dest.maxHealth = 300;
                dest.cd = 7.5f; dest.cost = 225;
            }
            Set(custom.PlantData);
            CustomCore.CustomPlants[Kind] = custom;
            var data = PlantDataManager.PlantData_Modified;
            if (data != null && data.ContainsKey(Kind)) Set(data[Kind]);

        }

        internal static void OnGameInit()
        {
            if (!registered) return;
            RefreshStats();
            if (!CustomCore.TypeMgrExtra.IsIcePlant.Contains(Kind))
                CustomCore.TypeMgrExtra.IsIcePlant.Add(Kind);
            if (TypeData.IcePlants != null && !TypeData.IcePlants.Contains(Kind))
                TypeData.IcePlants.Add(Kind);
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            if (prefabs != null && prefabs.ContainsKey(Kind))
                StormionRuntime.Configure(prefabs[Kind], true);
        }

        [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
        private static class NativeStats
        {
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix() => RefreshStats();
        }

        internal static int EnterPlacement(PlantType card)
        {
            int old = placementDepth;
            if (registered && (int)card == Stormion.ID &&
                GameAPP.theGameStatus == GameStatus.InGame && Board.Instance != null)
                ++placementDepth;
            return old;
        }

        internal static void LeavePlacement(int old) => placementDepth = old;

        // Native CreatePlant.CheckBox is scoped by StormionRuntime.UpgradeOnly.
        // CheckMix is a second entry point for the actual charged card placement.
        [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.CheckMix))]
        private static class NativePlacement
        {
            [HarmonyPrefix]
            private static void Prefix(PlantType theUsedType, out int __state)
            { __state = EnterPlacement(theUsedType); }

            [HarmonyFinalizer]
            private static Exception? Finalizer(Exception? __exception, int __state)
            { LeavePlacement(__state); return __exception; }
        }

        [HarmonyPatch(typeof(MixData), nameof(MixData.TryGetMix))]
        private static class HiddenCardUpgrade
        {
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix(PlantType a, PlantType b, ref PlantType c, ref bool __result)
            {
                if (placementDepth <= 0) return;
                int left = (int)a, right = (int)b;
                // The scoped card is always Stormion. Accommodate the stock
                // query order without enabling the inverse card placement.
                if ((left == Icytronion.IcytronionID && right == Stormion.ID) ||
                    (right == Icytronion.IcytronionID && left == Stormion.ID))
                { c = Kind; __result = true; }
            }
        }

        [HarmonyPatch(typeof(Fertilize), nameof(Fertilize.Upgrade))]
        private static class HiddenFertilizerUpgrade
        {
            [HarmonyPrefix]
            private static void Prefix(Fertilize __instance, out Plant? __state)
            {
                __state = null;
                if (!registered || __instance == null || __instance.zombie ||
                    GameAPP.theGameStatus != GameStatus.InGame || Board.Instance == null) return;
                var plant = __instance.theTargetPlant;
                if (plant != null && (int)plant.thePlantType == Icytronion.IcytronionID &&
                    V14FourPlants.Live(plant)) __state = plant;
            }

            [HarmonyPostfix]
            private static void Postfix(Plant? __state)
            {
                // Use the existing native Fertilize.Upgrade gesture and
                // consumption; defer only the plant replacement to avoid
                // removing the original IL2CPP object inside its upgrade.
                if (__state == null || __state.dying || Board.Instance == null ||
                    (int)__state.thePlantType != Icytronion.IcytronionID) return;
                if (RoofFusionWork.Queue(Board.Instance, __state, Blizzarnion.ID,
                        __state.thePlantColumn, __state.thePlantRow))
                    Plugin.Logger.LogInfo("[Blizzarnion] Fertilizer upgrade queued.");
            }
        }
    }
}

namespace PlantsPlus.Plants
{
    public sealed class Blizzarnion : MonoBehaviour
    {
        public const int ID = 6099;
        private StormionClouds? clouds;

        public Blizzarnion(IntPtr pointer) : base(pointer) { }

        public void Start()
        {
            var plant = StormionRuntime.Configure(gameObject, true);
            if (plant != null) clouds = new StormionClouds(plant, true);
        }
        public void Update() => clouds?.Tick();
        public void LateUpdate() => clouds?.LateTick();
        public void ResolveShot() => clouds?.ResolveShot();
        public void OnDisable() => clouds?.Clear();
        public void OnDestroy() => clouds?.Clear();
    }
}
