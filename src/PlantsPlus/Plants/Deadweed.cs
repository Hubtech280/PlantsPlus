using System;
using System.Collections.Generic;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Plants;

public static class Deadweed
{
    public const int ID = 6097;
    internal const float DoomChance = .15f;
    internal static bool ShouldExplode(float roll) => roll < DoomChance;
}

// The authored model is another TumbleSnow rig, not a Caltrop. Keep stock
// Tundraweed walk/rolling, cooldown, targeting and actual contact damage.
internal static class DeadweedBootstrap
{
    private const string Label = "Deadweed";
    private static PlantType Kind => (PlantType)Deadweed.ID;
    private static bool registered, loggedIrradiation, loggedBlast;

    internal static void OnStart()
    {
        if (registered) return;
        if (Enum.IsDefined(typeof(PlantType), Deadweed.ID) || CustomCore.CustomPlantTypes.Contains(Kind) ||
            CustomCore.CustomPlants.ContainsKey(Kind))
            throw new InvalidOperationException("Deadweed ID collision.");
        var bundle = CustomCore.GetAssetBundle(typeof(DeadweedBootstrap).Assembly,
            "PlantsPlus.Resources.AssetBundles.deadweed");
        var prefab = bundle?.GetAsset<GameObject>("TumbleSnowPrefab");
        var preview = bundle?.GetAsset<GameObject>("TumbleSnowPreview");
        if (bundle == null || prefab == null || preview == null)
            throw new InvalidOperationException("Deadweed prefab or preview missing.");
        if (prefab.transform.Find("body") == null || prefab.transform.Find("Shadow") == null)
            throw new InvalidOperationException("Deadweed authored body or Shadow anchor missing.");
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, Label, "idle", "walk", "rolling");
        prefab.tag = "Plant";
        preview.tag = "Preview";
        int tumble = (int)PlantType.TumbleSnow, doom = (int)PlantType.DoomShroom;
        NativePlantRegistration.Register(Deadweed.ID, prefab, preview,
            new() { (tumble, doom), (doom, tumble) }, .25f, 0f, 50, 500, 15f, 50, "TumbleSnow");
        registered = true;
    }

    internal static void OnGameInit()
    {
        if (registered) ColdestNativeContact.RefreshStats(Kind, PlantType.TumbleSnow);
    }

    [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
    private static class NativeStats
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix() => OnGameInit();
    }

    private static void BindImpactOrigin(Plant plant)
    {
        if (plant.shoot != null) return;
        plant.shoot = plant.transform.Find("body");
        if (plant.shoot == null)
            throw new InvalidOperationException("Deadweed native impact origin (body) is missing.");
    }

    [HarmonyPatch(typeof(Plant), nameof(Plant.Start))]
    private static class NativeStart
    {
        [HarmonyPrefix]
        private static void Prefix(Plant __instance)
        {
            if (__instance.thePlantType != Kind) return;
            var stock = ColdestNativeContact.PrepareNativePlant(__instance, PlantType.TumbleSnow, Label);
            BindImpactOrigin(__instance);
            if (__instance.moveSpeed <= 0f && stock != null && stock.moveSpeed > 0f)
                __instance.moveSpeed = stock.moveSpeed;
            if (__instance.attributeSpeed <= 0f && stock != null && stock.attributeSpeed > 0f)
                __instance.attributeSpeed = stock.attributeSpeed;
        }
    }

    private sealed record Contact(Board Board, int Row, float X);
    private static readonly Queue<Contact> Pending = new();

    // Called by the native collision/attack cycle. Each completed native
    // contact has a single roll, including lethal natural contact damage.
    [HarmonyPatch(typeof(TumbleSnow), "AttackZombie", new[] { typeof(Zombie) })]
    private static class NativeAttack
    {
        [HarmonyPrefix]
        private static void Prefix(TumbleSnow __instance, Zombie __0, out Contact? __state)
        {
            __state = null;
            if (__instance.thePlantType != Kind) return;
            BindImpactOrigin(__instance);
            var board = Board.Instance;
            if (GameAPP.theGameStatus != GameStatus.InGame || board == null ||
                board.boardAction == null || !ColdestNativeContact.IsEnemy(__0)) return;
            int row = __0.theZombieRow;
            if (row < 0 || row >= board.rowNum) return;
            __state = new(board, row, __0.ColliderCenter.x);
        }

        [HarmonyPostfix]
        private static void Postfix(Zombie __0, Contact? __state, bool __runOriginal)
        {
            if (!__runOriginal || __state == null || Board.Instance != __state.Board ||
                GameAPP.theGameStatus != GameStatus.InGame) return;
            // Native Ember is the mod's Irradiation status, not its Radiation
            // or Smolder status. A dead target still permits its blast roll.
            if (ColdestNativeContact.IsEnemy(__0) && EffectManager.SetEffect(__0, EffectType.Ember) && !loggedIrradiation)
            {
                loggedIrradiation = true;
                Plugin.Logger.LogInfo("[Deadweed] Native rolling contact applied irradiation (Ember).");
            }
            if (Deadweed.ShouldExplode(UnityEngine.Random.value)) Pending.Enqueue(__state);
        }
    }

    // Defer the real native Doom event until the Board tick is complete so a
    // blast never mutates the zombie list being traversed by the rolling attack.
    [HarmonyPatch(typeof(Board), "Update")]
    private static class ResolveBlasts
    {
        [HarmonyPostfix]
        private static void Postfix(Board __instance)
        {
            if (Pending.Count == 0) return;
            var action = __instance.boardAction;
            for (int n = Pending.Count; n > 0; n--)
            {
                var hit = Pending.Dequeue();
                if (hit.Board == null || hit.Board != __instance || Board.Instance != __instance ||
                    GameAPP.theGameStatus != GameStatus.InGame || action == null ||
                    hit.Row < 0 || hit.Row >= __instance.rowNum || __instance.columnNum <= 0) continue;
                var point = new Vector2(hit.X, Lawnf.GetBoxYFromRow(hit.Row));
                int column = Mathf.Clamp(Lawnf.GetColumnFromX(hit.X), 0, __instance.columnNum - 1);
                action.SetDoom(column, hit.Row, false, point, DoomFusionRules.Damage, null, true, Kind);
                if (!loggedBlast)
                {
                    loggedBlast = true;
                    Plugin.Logger.LogInfo("[Deadweed] Native Doom burst at rolling contact (1800, no crater).");
                }
            }
        }
    }

    // The native Mix path may run the spent Doom ingredient's explosion at
    // the fusion tile. Delay only that exact ingredient event, replay if the mix
    // fails, and allow all ordinary Doom explosions outside this scope.
    private sealed record PendingDoom(BoardAction Action, bool Pit, Vector2 Position, int Damage,
        Il2CppSystem.Collections.Generic.List<DoomEffect>? Effects, bool Particles, PlantType Source, ParticleType Particle);
    private sealed record FusionFrame(Board Board, int Column, int Row, FusionFrame? Previous)
    {
        internal PendingDoom? Pending;
    }
    [ThreadStatic] private static FusionFrame? fusion;

    [HarmonyPatch(typeof(CreatePlant), "CheckMix")]
    private static class FusionGate
    {
        [HarmonyPrefix]
        private static void Prefix(int __0, int __1, PlantType __2, out FusionFrame? __state)
        {
            __state = null;
            var board = Board.Instance;
            if (!registered || board == null || (__2 != PlantType.DoomShroom && __2 != PlantType.TumbleSnow) ||
                __0 < 0 || __1 < 0 || __0 >= board.columnNum || __1 >= board.rowNum) return;
            var other = __2 == PlantType.DoomShroom ? PlantType.TumbleSnow : PlantType.DoomShroom;
            if (!MixData.TryGetMix(other, __2, out var result, true) || result != Kind) return;
            var occupants = Lawnf.Get1x1Plants(__0, __1);
            if (occupants == null) return;
            foreach (var target in occupants)
            {
                if (target == null || target.dying || target.thePlantType != other) continue;
                fusion = __state = new(board, __0, __1, fusion);
                return;
            }
        }

        [HarmonyFinalizer]
        private static void Finalizer(FusionFrame? __state, Plant? __result, Exception? __exception)
        {
            if (__state == null || !ReferenceEquals(fusion, __state)) return;
            fusion = __state.Previous;
            if (__state.Pending is not {} old || Board.Instance != __state.Board ||
                (__exception == null && __result != null && __result.thePlantType == Kind)) return;
            old.Action.SetDoom(__state.Column, __state.Row, old.Pit, old.Position,
                old.Damage, old.Effects, old.Particles, old.Source, old.Particle);
        }
    }

    [HarmonyPatch(typeof(BoardAction), nameof(BoardAction.SetDoom))]
    private static class DelayIngredientBlast
    {
        [HarmonyPrefix]
        private static bool Prefix(BoardAction __instance, int __0, int __1, bool __2, Vector2 __3, int __4,
            Il2CppSystem.Collections.Generic.List<DoomEffect>? __5, bool __6,
            PlantType __7, ParticleType __8, ref Crater? __result)
        {
            var f = fusion;
            if (f == null || f.Pending != null || f.Board == null || __instance != f.Board.boardAction ||
                __0 != f.Column || __1 != f.Row || !__6 || __7 != PlantType.DoomShroom || __8 != ParticleType.Doom)
                return true;
            f.Pending = new(__instance, __2, __3, __4, __5, __6, __7, __8);
            __result = null;
            return false;
        }
    }
}
