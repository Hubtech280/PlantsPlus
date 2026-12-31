using System;
using System.Collections.Generic;
using System.Reflection;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Plants;

internal static class EndoXplosionBootstrap
{
    internal const int Id = 794;
    private const string Label = "Endo-xplosion";
    internal const int CherryDamage = 1800;
    internal static PlantType Kind => (PlantType)Id;
    private static bool registered;
    [ThreadStatic] private static EndoXplosionRuntime? expiring;

    internal static void OnStart()
    {
        if (registered) return;
        if (Enum.IsDefined(typeof(PlantType), Id))
            throw new InvalidOperationException("Endo-xplosion ID collides with native PlantType.");
        var bundle = CustomCore.GetAssetBundle(typeof(EndoXplosionBootstrap).Assembly,
            "PlantsPlus.Resources.AssetBundles.endo_xplosion");
        var prefab = bundle?.GetAsset<GameObject>("Endo-xplosionPrefab");
        var preview = bundle?.GetAsset<GameObject>("Endo-xplosionPreview");
        if (bundle == null || prefab == null || preview == null)
            throw new InvalidOperationException("Endo-xplosion prefab or preview missing.");
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, Label, "idle");
        prefab.tag = "Plant";
        preview.tag = "Preview";
        var flame = (int)PlantType.EndoFlame;
        var cherry = (int)PlantType.CherryBomb;
        NativePlantRegistration.Register(Id, prefab, preview,
            new() { (flame, cherry), (cherry, flame) }, 0, 0, 0, 300, 50, 125,
            "EndoFlame", Il2CppType.Of<EndoXplosionRuntime>());
        registered = true;
    }

    internal static void OnGameInit() { expiring = null; RefreshStats(); }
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

    private static void BindStock(EndoFlame plant)
    {
        var prefabs = GameAPP.resourcesManager?.plantPrefabs;
        if (prefabs == null || !prefabs.ContainsKey(PlantType.EndoFlame)) return;
        var native = prefabs[PlantType.EndoFlame]?.GetComponent<Plant>()?.TryCast<EndoFlame>();
        if (native == null) return;
        if (plant.fertilizePrefab == null) plant.fertilizePrefab = native.fertilizePrefab;
        plant.plantTag = native.plantTag;
        plant.freeMoving = native.freeMoving;
    }

    [HarmonyPatch(typeof(Plant), nameof(Plant.Start))]
    private static class NativeStart
    {
        [HarmonyPrefix]
        private static void Prefix(Plant __instance)
        {
            if (__instance.thePlantType != Kind) return;
            var plant = __instance.TryCast<EndoFlame>();
            if (plant == null) return;
            BindStock(plant);
            plant.anim = V11PlantsBootstrap.ApplyExactLocalAnimationController(plant.gameObject, Label)
                ?? plant.GetComponentInChildren<Animator>(true);
            if (plant.axis == null)
                plant.axis = plant.transform.Find("Shadow") ?? plant.transform;
        }
    }

    // Preserve the actual EndoFlame lifetime rather than introducing a timer.
    // Capture the active native lifecycle call before it removes the plant
    // from the board; this also distinguishes natural Default expiry from
    // a zombie-inflicted Default death or a scene teardown outside the tick.
    private static void EnterNativeLife(EndoFlame plant, out EndoXplosionRuntime? state)
    {
        state = expiring;
        if (plant.thePlantType != Kind || plant.dying ||
            GameAPP.theGameStatus != GameStatus.InGame || !Bamboom.IsOnBoard(plant)) return;
        expiring = plant.GetComponent<EndoXplosionRuntime>();
    }

    [HarmonyPatch(typeof(EndoFlame), "AttributeEvent")]
    private static class NativeAttributeLife
    {
        [HarmonyPrefix] private static void Prefix(EndoFlame __instance, out EndoXplosionRuntime? __state)
            => EnterNativeLife(__instance, out __state);
        [HarmonyFinalizer] private static void Finalizer(EndoXplosionRuntime? __state) => expiring = __state;
    }

    [HarmonyPatch(typeof(EndoFlame), "FixedUpdate")]
    private static class NativeFixedLife
    {
        [HarmonyPrefix] private static void Prefix(EndoFlame __instance, out EndoXplosionRuntime? __state)
            => EnterNativeLife(__instance, out __state);
        [HarmonyFinalizer] private static void Finalizer(EndoXplosionRuntime? __state) => expiring = __state;
    }

    private static bool IsEnemy(Zombie? z) => z != null && z.Alive && !z.isPreview &&
        !z.isMindControlled && z.theHealth > 0;

    [HarmonyPatch(typeof(EndoFlame), "DieEvent", new[] { typeof(Plant.DieReason) })]
    private static class NativeExpire
    {
        [HarmonyPrefix]
        private static void Prefix(EndoFlame __instance, Plant.DieReason __0)
        {
            if (__instance.thePlantType != Kind || GameAPP.theGameStatus != GameStatus.InGame) return;
            var runtime = __instance.GetComponent<EndoXplosionRuntime>();
            if (runtime == null || runtime.Resolved) return;
            bool nativeExpiry = expiring != null && expiring.Pointer == runtime.Pointer;
            if ((__0 != Plant.DieReason.BySelf && __0 != Plant.DieReason.Default) ||
                (!nativeExpiry && (__0 != Plant.DieReason.BySelf || !Bamboom.IsOnBoard(__instance))))
                return;
            var board = Board.Instance;
            if (board == null || board.boardAction == null) return;
            runtime.Resolved = true;
            BindStock(__instance);
            var reward = __instance.fertilizePrefab;
            var location = __instance.transform.position;
            int row = __instance.thePlantRow;
            if (row < 0 || row >= board.rowNum) return;
            var enemies = board.zombieArray;
            var before = new List<Zombie>();
            if (enemies != null)
                for (int i = 0; i < enemies.Count; i++)
                {
                    var enemy = enemies[i];
                    if (IsEnemy(enemy)) before.Add(enemy);
                }
            // Native CherryBomb damage, visuals, sounds and damage immunity rules.
            board.boardAction.CreateCherryExplode(location, row, CherryBombType.Normal, CherryDamage,
                Kind, null, true);
            bool killed = false;
            foreach (var zombie in before)
                if (zombie == null || !zombie.Alive || zombie.theHealth <= 0)
                { killed = true; break; }
            // Let the original EndoFlame.DieEvent award its normal one fertilizer.
            // Only a successful Cherry blast adds one extra, never another baseline.
            if (killed && reward != null)
                UnityEngine.Object.Instantiate(reward, location + new Vector3(.35f, 0, 0), Quaternion.identity, board.transform);
            Plugin.Logger.LogInfo($"[{Label}] Natural expiry; Cherry blast killed enemy={killed}; " +
                $"extra fertilizer={(killed && reward != null ? 1 : 0)}; reason={__0}");
        }
    }
}

public sealed class EndoXplosionRuntime : MonoBehaviour
{
    public EndoXplosionRuntime(IntPtr pointer) : base(pointer) { }
    internal bool Resolved;
    public void OnEnable() { Resolved = false; }
}



