using System;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Attributes;
using Il2CppInterop.Runtime.Injection;
using Il2CppPlaceRule;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class Seablock
    {
        internal const int ID = 6074;
        private const string Name = "Seablock";

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void OnStart()
        {
            if (Enum.IsDefined(typeof(PlantType), ID))
                throw new InvalidOperationException("Seablock plant ID is already used.");
            var bundle = CustomCore.GetAssetBundle(typeof(Seablock).Assembly, "PlantsPlus.Resources.AssetBundles.seablock");
            var model = bundle?.GetAsset<GameObject>("BambooPrefab");
            var preview = bundle?.GetAsset<GameObject>("BambooPreview");
            if (bundle == null || model == null || preview == null)
                throw new InvalidOperationException("Missing Seablock prefabs.");
            model.tag = "Plant";
            preview.tag = "Preview";
            V11PlantsBootstrap.IsolateAnimationClips(bundle, model, Name, "idle");
            int sea = (int)PlantType.SeaShroom, bamboo = (int)PlantType.Bamboo;
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SeablockTerrain>())
                ClassInjector.RegisterTypeInIl2Cpp<SeablockTerrain>();
            NativePlantRegistration.Register(ID, model, preview, new() { (sea, bamboo), (bamboo, sea) },
                0, 0, 0, 1500, 15, 125, "Bamboo", Il2CppType.Of<SeablockTerrain>());
            var entry = AlmanacContent.ForCurrentLanguage(AlmanacContent.Seablock);
            CustomCore.AddPlantAlmanacStrings((PlantType)ID, entry.Name, entry.Info, entry.Introduce, 125);
        }

        [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.CheckBox))]
        private static class GlovePlacement
        {
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix(int __0, int __1, PlantType __2, ref bool __result)
            {
                if (__result || (int)__2 != ID || (int)(Mouse.Instance?.thePlantOnGlove?.thePlantType ?? default) != ID)
                    return;
                var board = Board.Instance;
                if (board != null && Water(board, __0, __1))
                    __result = PlaceManager.CanPlace(__0, __1, PlantType.SeaShroom);
            }
        }

        internal static bool Water(Board board, int column, int row) =>
            board.GetBoxType(column, row) is BoxType.Water or BoxType.River or BoxType.Dirt_water;

        [HarmonyPatch(typeof(PlaceManager), nameof(PlaceManager.CanPlace))]
        private static class TerrainPlacement
        {
            [HarmonyPrefix]
            private static void Prefix(int __0, int __1, ref PlantType __2)
            {
                if ((int)__2 != ID || Board.Instance == null) return;
                // Borrow the stock terrain rules only for this placement check.
                __2 = Water(Board.Instance, __0, __1) ? PlantType.SeaShroom : PlantType.Bamboo;
            }
        }

        [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
        private static class NativeStats
        {
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix()
            {
                var type = (PlantType)ID;
                var source = PlantDataManager.GetPlantData(PlantType.Bamboo);
                if (source == null || !CustomCore.CustomPlants.TryGetValue(type, out var custom)) return;
                custom.PlantData.maxHealth = source.maxHealth;
                custom.PlantData.attackDamage = source.attackDamage;
                custom.PlantData.attackInterval = source.attackInterval;
                custom.PlantData.produceInterval = source.produceInterval;
                custom.PlantData.cd = source.cd;
                custom.PlantData.cost = source.cost;
                CustomCore.CustomPlants[type] = custom;
                var modified = PlantDataManager.PlantData_Modified;
                if (modified != null && modified.ContainsKey(type))
                {
                    var live = modified[type];
                    live.maxHealth = source.maxHealth;
                    live.attackDamage = source.attackDamage;
                    live.attackInterval = source.attackInterval;
                    live.produceInterval = source.produceInterval;
                    live.cd = source.cd;
                    live.cost = source.cost;
                }
            }
        }

        [HarmonyPatch(typeof(Plant), nameof(Plant.Start))]
        private static class Start
        {
            [HarmonyPrefix]
            private static void Prefix(Plant __instance)
            {
                if ((int)__instance.thePlantType != ID) return;
                __instance.anim = V11PlantsBootstrap.ApplyExactLocalAnimationController(__instance.gameObject, Name)
                    ?? __instance.GetComponentInChildren<Animator>(true);
                if (__instance.axis == null)
                    __instance.axis = __instance.transform.Find("Shadow") ?? __instance.transform;
                var prefabs = GameAPP.resourcesManager?.plantPrefabs;
                if (prefabs != null && prefabs.ContainsKey(PlantType.Bamboo))
                {
                    var stock = prefabs[PlantType.Bamboo].GetComponent<Plant>();
                    if (stock != null)
                    {
                        __instance.plantTag = stock.plantTag;
                        __instance.zombieLayer = stock.zombieLayer;
                        __instance.bulletLayer = stock.bulletLayer;
                    }
                }
            }

        }
    }

    public sealed class SeablockTerrain : MonoBehaviour
    {
        private Plant? plant;
        private GameObject? water;
        private GameObject? shadow;
        private bool? lastWet;
        private float nextCheck;
        public SeablockTerrain(IntPtr pointer) : base(pointer) { }

        public void Start()
        {
            plant = GetComponent<Plant>();
            water = (transform.Find("body/water") ?? transform.Find("body/Water"))?.gameObject;
            shadow = transform.Find("Shadow")?.gameObject;
        }

        public void Update() => UpdateTerrainVisuals();

        [HideFromIl2Cpp, MethodImpl(MethodImplOptions.NoInlining)]
        private void UpdateTerrainVisuals()
        {
            if (plant == null || plant.dying || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + .1f;
            var board = Board.Instance;
            bool wet = board != null && plant.board != null && plant.board.Pointer == board.Pointer &&
                Seablock.Water(board, plant.thePlantColumn, plant.thePlantRow);
            if (lastWet == wet) return;
            lastWet = wet;
            if (water != null) water.SetActive(wet);
            if (shadow != null) shadow.SetActive(!wet);
        }
    }
}
