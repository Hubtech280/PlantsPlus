using System;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Plants;

internal static class EndofrostBootstrap
{
    internal const int Id = 6100;
    private const string Label = "Endofrost";
    internal const float FreezeDuration = 4f;
    internal static PlantType Kind => (PlantType)Id;
    private static bool registered;
    [ThreadStatic] private static EndofrostRuntime? nativeExpiry;

    internal static void OnStart()
    {
        if (registered) return;
        if (Enum.IsDefined(typeof(PlantType), Id) || CustomCore.CustomPlantTypes.Contains(Kind) ||
            CustomCore.CustomPlants.ContainsKey(Kind))
            throw new InvalidOperationException("Endofrost ID collision.");
        var bundle = CustomCore.GetAssetBundle(typeof(EndofrostBootstrap).Assembly,
            "PlantsPlus.Resources.AssetBundles.endofrost");
        var prefab = bundle?.GetAsset<GameObject>("EndofrostPrefab");
        var preview = bundle?.GetAsset<GameObject>("EndofrostPreview");
        if (bundle == null || prefab == null || preview == null)
            throw new InvalidOperationException("Endofrost authored prefab or preview missing.");
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, Label, "idle");
        prefab.tag = "Plant";
        preview.tag = "Preview";
        int flame = (int)PlantType.EndoFlame, ice = (int)PlantType.IceShroom;
        NativePlantRegistration.Register(Id, prefab, preview,
            new() { (flame, ice), (ice, flame) }, 0f, 0f, 0, 300, 50f, 125,
            "EndoFlame", Il2CppType.Of<EndofrostRuntime>());
        registered = true;
    }

    internal static void OnGameInit() { nativeExpiry = null; RefreshStats(); }
    private static void RefreshStats()
    {
        if (!registered || !CustomCore.CustomPlants.TryGetValue(Kind, out var custom)) return;
        var stock = PlantDataManager.GetPlantData(PlantType.EndoFlame);
        if (stock == null) return;
        void Copy(PlantDataManager.PlantData data)
        {
            data.maxHealth = stock.maxHealth;
            data.attackDamage = stock.attackDamage;
            data.attackInterval = stock.attackInterval;
            data.produceInterval = stock.produceInterval;
            data.cd = stock.cd;
            data.cost = stock.cost;
        }
        Copy(custom.PlantData);
        CustomCore.CustomPlants[Kind] = custom;
        var live = PlantDataManager.PlantData_Modified;
        if (live != null && live.ContainsKey(Kind)) Copy(live[Kind]);
    }
    [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
    private static class NativeStats
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix() => RefreshStats();
    }

    // Reuse actual EndoFlame runtime, including its native six-bullet lifetime,
    // sunlight acquisition, starred behavior and ordinary fertilizer reward.
    private static void BindStock(EndoFlame plant)
    {
        var prefabs = GameAPP.resourcesManager?.plantPrefabs;
        if (prefabs == null || !prefabs.ContainsKey(PlantType.EndoFlame)) return;
        var stock = prefabs[PlantType.EndoFlame]?.GetComponent<Plant>()?.TryCast<EndoFlame>();
        if (stock == null) return;
        if (plant.fertilizePrefab == null) plant.fertilizePrefab = stock.fertilizePrefab;
        plant.plantTag = stock.plantTag;
        plant.freeMoving = stock.freeMoving;
        if (stock.bulletLayer.value != 0) plant.bulletLayer = stock.bulletLayer;
        if (stock.zombieLayer.value != 0) plant.zombieLayer = stock.zombieLayer;
        if (stock.plantLayer.value != 0) plant.plantLayer = stock.plantLayer;
        if (stock.potLayer.value != 0) plant.potLayer = stock.potLayer;
    }
    [HarmonyPatch(typeof(Plant), nameof(Plant.Start))]
    private static class NativeStart
    {
        [HarmonyPrefix]
        private static void Prefix(Plant __instance)
        {
            if (__instance.thePlantType != Kind) return;
            var flame = __instance.TryCast<EndoFlame>();
            if (flame == null) return;
            BindStock(flame);
            flame.anim = V11PlantsBootstrap.ApplyExactLocalAnimationController(flame.gameObject, Label)
                ?? flame.GetComponentInChildren<Animator>(true);
            if (flame.axis == null) flame.axis = flame.transform.Find("Shadow") ?? flame.transform;
            foreach (var sprite in flame.GetComponentsInChildren<SpriteRenderer>(true))
                if (sprite.gameObject != flame.gameObject && sprite.gameObject.name == "EndofrostPreview") sprite.enabled = false;
        }
    }

    // In the native game OnFire decrements attributeCount and executes Die(Default)
    // at zero. AttributeEvent can also execute native disappearance in the special
    // zombie-plant mode. Capture only these lifecycle paths, never the entire
    // FixedUpdate, generic Die, shovel, fusion, damage or scene teardown.
    private static void EnterNativeExpiry(EndoFlame plant, out EndofrostRuntime? previous)
    {
        previous = nativeExpiry;
        if (plant == null || plant.thePlantType != Kind || plant.dying ||
            GameAPP.theGameStatus != GameStatus.InGame || !Bamboom.IsOnBoard(plant)) return;
        nativeExpiry = plant.GetComponent<EndofrostRuntime>();
    }
    [HarmonyPatch(typeof(EndoFlame), "OnFire")]
    private static class NativeAbsorptionLife
    {
        [HarmonyPrefix] private static void Prefix(EndoFlame __instance, out EndofrostRuntime? __state)
            => EnterNativeExpiry(__instance, out __state);
        [HarmonyFinalizer] private static void Finalizer(EndofrostRuntime? __state) => nativeExpiry = __state;
    }
    [HarmonyPatch(typeof(EndoFlame), "AttributeEvent")]
    private static class NativeAttributeLife
    {
        [HarmonyPrefix] private static void Prefix(EndoFlame __instance, out EndofrostRuntime? __state)
            => EnterNativeExpiry(__instance, out __state);
        [HarmonyFinalizer] private static void Finalizer(EndofrostRuntime? __state) => nativeExpiry = __state;
    }

    private sealed record NaturalDeath(Board Board, Vector2 Position);
    [HarmonyPatch(typeof(EndoFlame), "DieEvent", new[] { typeof(Plant.DieReason) })]
    private static class NativeExpire
    {
        [HarmonyPrefix]
        private static void Prefix(EndoFlame __instance, Plant.DieReason __0, out NaturalDeath? __state)
        {
            __state = null;
            if (__instance.thePlantType != Kind || GameAPP.theGameStatus != GameStatus.InGame ||
                (__0 != Plant.DieReason.Default && __0 != Plant.DieReason.BySelf)) return;
            var runtime = __instance.GetComponent<EndofrostRuntime>();
            if (runtime == null || runtime.Resolved || nativeExpiry == null ||
                nativeExpiry.Pointer != runtime.Pointer) return;
            var board = Board.Instance;
            if (board == null || board.boardAction == null) return;
            runtime.Resolved = true;
            BindStock(__instance);
            __state = new(board, __instance.transform.position);
        }
        [HarmonyPostfix]
        private static void Postfix(NaturalDeath? __state, bool __runOriginal)
        {
            if (!__runOriginal || __state == null || __state.Board == null ||
                Board.Instance != __state.Board || __state.Board.boardAction == null ||
                GameAPP.theGameStatus != GameStatus.InGame) return;
            // This is the exact native IceShroom.Explode call: 4 seconds,
            // true native sprite effects, native freeze rules and audio.
            // Do not spawn another IceShroom plant or alter the consumed
            // EndoFlame's original fertilizer reward.
            __state.Board.boardAction.CreateFreeze(__state.Position, FreezeDuration, true);
            Plugin.Logger.LogInfo("[Endofrost] Natural EndoFlame disappearance: native Ice-shroom explosion (4s).");
        }
    }
}

public sealed class EndofrostRuntime : MonoBehaviour
{
    public EndofrostRuntime(IntPtr pointer) : base(pointer) { }
    internal bool Resolved;
    public void OnEnable() { Resolved = false; }
}
