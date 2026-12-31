using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Plants;

internal static class IcyLotusBootstrap
{
    internal const int Id = 6105;
    internal const string Label = "Icy Lotus";
    internal const float FreezeDuration = 4f;
    internal const int Radius = 2;
    internal static PlantType Kind => (PlantType)Id;
    private static bool registered;
    private static int diagnostics;
    [ThreadStatic] private static int blizzardDepth;

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void OnStart()
    {
        if (registered) return;
        if (Enum.IsDefined(typeof(PlantType), Id) || CustomCore.CustomPlantTypes.Contains(Kind) || CustomCore.CustomPlants.ContainsKey(Kind))
            throw new InvalidOperationException("Icy Lotus ID collision.");
        var bundle = CustomCore.GetAssetBundle(typeof(IcyLotusBootstrap).Assembly, "PlantsPlus.Resources.AssetBundles.icy_lotus");
        var prefab = bundle?.GetAsset<GameObject>("IcyLotusPrefab");
        var preview = bundle?.GetAsset<GameObject>("IcyLotusPreview");
        if (bundle == null || prefab == null || preview == null)
            throw new InvalidOperationException("Icy Lotus authored prefab/preview missing.");
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, Label, "idle", "recover");
        prefab.tag = "Plant";
        preview.tag = "Preview";
        int ice = (int)PlantType.IceShroom, lotus = (int)PlantType.IceLotus;
        // Exact donor defaults from 4.2 Resources/data/plants/IceLotus.asset.
        NativePlantRegistration.Register(Id, prefab, preview,
            new() { (ice, lotus), (lotus, ice) }, 0f, 0f, 0, 300, 30f, 50, nameof(IceLotus));
        if (!CustomCore.TypeMgrExtra.IsIcePlant.Contains(Kind)) CustomCore.TypeMgrExtra.IsIcePlant.Add(Kind);
        registered = true;
    }

    internal static void OnGameInit()
    {
        if (!registered) return;
        CoreEnums.baiscPlants?.Remove(Kind);
        TypeData.SpecialCardPlants?.Remove(Kind);
        ColdestNativeContact.RefreshStats(Kind, PlantType.IceLotus);
        RegisterSnowSource();
        if (!CustomCore.TypeMgrExtra.IsIcePlant.Contains(Kind)) CustomCore.TypeMgrExtra.IsIcePlant.Add(Kind);
    }

    private static void RegisterSnowSource()
    {
        // Native IceLotus belongs to SnowSources. TypeData.SnowPlants returns
        // TypeConfiguration.GetSnowPlants, used by both IsSnowPlant and
        // IsIcePlant. Register both the category and its CustomizeLib mirror.
        var snow = TypeData.SnowPlants;
        if (snow != null && !snow.Contains(Kind)) snow.Add(Kind);
    }

    [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
    private static class NativeStats
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix()
        {
            if (registered) { ColdestNativeContact.RefreshStats(Kind, PlantType.IceLotus); RegisterSnowSource(); }
        }
    }

    [HarmonyPatch(typeof(Plant), nameof(Plant.Start))]
    private static class NativeStart
    {
        [HarmonyPrefix]
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Prefix(Plant __instance)
        {
            if (__instance == null || __instance.thePlantType != Kind) return;
            var stock = ColdestNativeContact.PrepareNativePlant(__instance, PlantType.IceLotus, Label);
            __instance.anim = V11PlantsBootstrap.ApplyExactLocalAnimationController(__instance.gameObject, Label) ?? __instance.anim;
            // Native PlantTag defaults on prefab can be zero before native
            // initialization. SnowSources yields both snowPlant (Charge on
            // TryBeDisable) and icePlant (immune to regular disable).
            var tag = __instance.plantTag;
            tag.snowPlant = true;
            tag.icePlant = true;
            __instance.plantTag = tag;
            if (stock != null)
            {
                __instance.zombieLayer = stock.zombieLayer;
                __instance.bulletLayer = stock.bulletLayer;
            }
        }
    }

    private static bool Live(Plant? plant) => plant != null && !plant.dying && !plant.waitingDestory &&
        plant.thePlantHealth > 0 && plant.gameObject.activeInHierarchy;

    // Native SnowMap.Freeze has a hardcoded IceLotus seed (37) branch at
    // 0x4B8A56: add 59 to attributeCount, then virtual TryBeDisable(1f,false).
    // The snow tag results in one native Charge before ice immunity returns.
    // The custom seed is not in that switch, so supply exactly the missing
    // branch at the same per-plant FreezePlant call, never at every tick/row.
    [HarmonyPatch(typeof(SnowMap), "Freeze")]
    private static class BlizzardScope
    {
        [HarmonyPrefix]
        private static void Prefix(out int __state) { __state = blizzardDepth; blizzardDepth++; }
        [HarmonyFinalizer]
        private static Exception? Finalizer(int __state, Exception? __exception)
        { blizzardDepth = __state; return __exception; }
    }

    [HarmonyPatch(typeof(FreezedPlant), nameof(FreezedPlant.FreezePlant))]
    private static class BlizzardCharge
    {
        [HarmonyPrefix, HarmonyPriority(Priority.First)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Prefix(Plant __0)
        {
            if (!registered || blizzardDepth == 0 || GameAPP.theGameStatus != GameStatus.InGame ||
                !Live(__0) || __0.thePlantType != Kind) return;
            try
            {
                __0.attributeCount += 59;
                __0.TryBeDisable(1f, false);
            }
            catch (Exception e) { Warn("apply native blizzard charge", e); }
        }
    }

    private sealed class RecoveryObservation
    {
        internal readonly Board Board;
        internal readonly IceLotus Source;
        internal readonly int Row, Column;
        internal readonly List<(Plant Plant, int Health)> Damaged = new();
        internal RecoveryObservation(Board board, IceLotus source)
        { Board = board; Source = source; Row = source.thePlantRow; Column = source.thePlantColumn; }
    }

    // In the native 4.2 IceLotus.AnimRecover (RVA 0x5614A0), the sixth instruction
    // group selects the 3x3 (or the native upgraded 5x5), then calls virtual
    // Plant.Recover(50f, Normal, true, false) on each returned plant. Observe
    // that exact synchronous transaction; do not simulate the charge timer,
    // duplicate its healing or fire when an animation only plays at full HP.
    [HarmonyPatch(typeof(IceLotus), "AnimRecover")]
    private static class NativeRecovery
    {
        [HarmonyPrefix, HarmonyPriority(Priority.First)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Prefix(IceLotus __instance, out RecoveryObservation? __state)
        {
            __state = null;
            if (!registered || !Live(__instance) || __instance.thePlantType != Kind ||
                GameAPP.theGameStatus != GameStatus.InGame) return;
            var board = Board.Instance;
            if (board == null || board.boardEntity?.plants == null ||
                __instance.thePlantRow < 0 || __instance.thePlantRow >= board.rowNum ||
                __instance.thePlantColumn < 0 || __instance.thePlantColumn >= board.columnNum) return;
            try
            {
                var state = new RecoveryObservation(board, __instance);
                // The native normal 3x3 is a subset of its upgraded radius-2
                // range. Snap only these damaged, live plants before healing.
                var targets = Lawnf.GetRangePlants(state.Column, state.Row, Radius);
                if (targets == null) return;
                for (int i = 0; i < targets.Count; i++)
                {
                    var target = targets[i];
                    if (Live(target) && target.thePlantHealth < target.thePlantMaxHealth)
                        state.Damaged.Add((target, target.thePlantHealth));
                }
                if (state.Damaged.Count > 0) __state = state;
            }
            catch (Exception e) { Warn("observe native recovery", e); }
        }

        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Postfix(RecoveryObservation? __state)
        {
            if (__state == null || GameAPP.theGameStatus != GameStatus.InGame ||
                Board.Instance != __state.Board || !Live(__state.Source)) return;
            try
            {
                // One pulse per native recovery, independent of how many
                // plants were actually healed. No positive net HP = no pulse.
                foreach (var target in __state.Damaged)
                {
                    if (!Live(target.Plant) || target.Plant.thePlantHealth <= target.Health) continue;
                    FreezeNearby(__state);
                    return;
                }
            }
            catch (Exception e) { Warn("apply native recovery freeze", e); }
        }
    }

    private static void FreezeNearby(RecoveryObservation state)
    {
        var zombies = Lawnf.GetAllZombies(false);
        if (zombies == null) return;
        for (int i = 0; i < zombies.Count; i++)
        {
            var target = zombies[i];
            if (!ColdestNativeContact.IsEnemy(target) || Math.Abs(target.theZombieRow - state.Row) > Radius) continue;
            int col = Lawnf.GetColumnFromX(target.ColliderCenter.x);
            if (col < 0 || col >= state.Board.columnNum || Math.Abs(col - state.Column) > Radius) continue;
            // Native hard Freeze (not SetCold), native virtual dispatch retains
            // zombie-specific immunity and avoids manual status mutation.
            NativeFlashpointEffects.Freeze(target, FreezeDuration);
        }
    }

    private static void Warn(string stage, Exception e)
    {
        if (diagnostics++ < 3) Plugin.Logger.LogWarning("[Icy Lotus] Failed to " + stage + ": " + e);
    }
}
