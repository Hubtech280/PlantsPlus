using System;
using System.Collections.Generic;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using Il2CppPlaceRule;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Plants;

internal static class DoombusterBootstrap
{
    internal const int Id = 7781;
    internal static PlantType Kind => (PlantType)Id;

    internal static void OnStart(AlmanacEntry entry)
    {
        if (Enum.IsDefined(typeof(PlantType), Id))
            throw new InvalidOperationException("Doombuster ID collision.");
        var bundle = CustomCore.GetAssetBundle(typeof(DoombusterBootstrap).Assembly,
            "PlantsPlus.Resources.AssetBundles.doombuster")
            ?? throw new InvalidOperationException("Doombuster bundle is missing.");
        var (prefab, preview) = DecemberPrefabPair.Load(bundle, "Gravebuster");
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, entry.Name, "idle", "prebust", "bust");
        if (!NativeParticleBindings.Restore(prefab, PlantType.Gravebuster, "GraveSplat"))
            Plugin.Logger.LogWarning("[Doombuster] Native GraveSplat resources were not bound.");
        int grave = (int)PlantType.Gravebuster, doom = (int)PlantType.DoomShroom;
        NativePlantRegistration.Register(Id, prefab, preview,
            new() { (grave, doom), (doom, grave) }, 0, 0, DoomFusionRules.Damage, 300, 7.5f, 75, "Gravebuster", Il2CppType.Of<DoombusterRuntime>());
        entry = AlmanacContent.ForCurrentLanguage(entry);
        CustomCore.AddPlantAlmanacStrings(Kind, entry.Name, entry.Info, entry.Introduce, 75);
    }

    private static GridItem? FindLiveGrave(Gravebuster eater)
    {
        var items = Board.Instance?.griditemArray;
        if (items == null) return null;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item != null && !item.dying && item.theItemType == GridItemType.Grave &&
                item.theItemColumn == eater.thePlantColumn && item.theItemRow == eater.thePlantRow)
                return item;
        }
        return null;
    }

    [HarmonyPatch(typeof(Gravebuster), "get_GridItem_")]
    private static class GraveLookup
    {
        [HarmonyPostfix]
        private static void Postfix(Gravebuster __instance, ref GridItem? __result)
        {
            if (__instance.thePlantType == Kind && (__result == null || __result.dying))
                __result = FindLiveGrave(__instance);
        }
    }

    [HarmonyPatch(typeof(Gravebuster), nameof(Gravebuster.Start))]
    private static class GraveStart
    {
        [HarmonyPrefix]
        private static void Prefix(Gravebuster __instance)
        {
            if (__instance.thePlantType != Kind) return;
            // At live startup the stock Gravebuster and its particle atlas are loaded.
            if (!NativeParticleBindings.Restore(__instance.gameObject, PlantType.Gravebuster, "GraveSplat"))
                Plugin.Logger.LogWarning("[Doombuster] Native GraveSplat resources were not bound.");
            __instance.anim = V11PlantsBootstrap.ApplyExactLocalAnimationController(__instance.gameObject, "Doombuster")
                ?? __instance.GetComponentInChildren<Animator>(true);
            if (__instance.axis == null)
                __instance.axis = __instance.transform.Find("Shadow") ?? __instance.transform;
        }

        [HarmonyPostfix]
        private static void Postfix(Gravebuster __instance)
        {
            if (__instance.thePlantType == Kind && Board.Instance is {} board && board != null)
                QueueActivation(board, __instance.thePlantColumn, __instance.thePlantRow);
        }
    }

    private sealed record Activation(Board Board, int Column, int Row, int Earliest, float Expiry);
    private static readonly List<Activation> PendingActivations = new();

    private static void QueueActivation(Board board, int col, int row)
    {
        if (col < 0 || row < 0 || col >= board.columnNum || row >= board.rowNum) return;
        for (int i = 0; i < PendingActivations.Count; i++)
        {
            var pending = PendingActivations[i];
            if (pending.Board == board && pending.Column == col && pending.Row == row) return;
        }
        int frame = Time.frameCount;
        PendingActivations.Add(new(board, col, row, frame + 1, Time.time + 2.5f));
    }

    internal static void ActivateRuntime(Gravebuster eater)
    {
        if (PendingActivations.Count == 0 || GameAPP.theGameStatus != GameStatus.InGame) return;
        var board = Board.Instance;
        int frame = Time.frameCount;
        for (int i = PendingActivations.Count - 1; i >= 0; i--)
        {
            var pending = PendingActivations[i];
            if (pending.Board == null || pending.Board != board || Time.time > pending.Expiry)
            {
                PendingActivations.RemoveAt(i);
                continue;
            }
            if (pending.Column != eater.thePlantColumn || pending.Row != eater.thePlantRow ||
                frame < pending.Earliest || !Bamboom.IsOnBoard(eater)) continue;
            if (TryActivate(eater)) PendingActivations.RemoveAt(i);
        }
    }

    private static bool TryActivate(Gravebuster eater)
    {
        if (eater == null || eater.dying || eater.thePlantType != Kind || !eater.gameObject.activeInHierarchy)
            return false;
        if (eater.bust != null) return true;
        if (FindLiveGrave(eater) == null) return true;
        eater.anim = V11PlantsBootstrap.ApplyExactLocalAnimationController(eater.gameObject, "Doombuster")
            ?? eater.GetComponentInChildren<Animator>(true);
        if (eater.anim == null || !eater.anim.isInitialized) return false;
        if (eater.axis == null) eater.axis = eater.transform.Find("Shadow") ?? eater.transform;
        int prebust = Animator.StringToHash("Base Layer.prebust");
        if (!eater.anim.HasState(0, prebust)) return false;
        eater.anim.Play(prebust, 0, 0f);
        Plugin.Logger.LogInfo("[Doombuster] Started authored prebust on a live grave.");
        return true;
    }

    [HarmonyPatch(typeof(Gravebuster), nameof(Gravebuster.AnimBustUp))]
    private static class BustEvent
    {
        [HarmonyPrefix]
        private static bool Prefix(Gravebuster __instance)
        {
            if (__instance.thePlantType != Kind) return true;
            if (__instance.dying || __instance.bust != null) return false;
            var grave = FindLiveGrave(__instance);
            if (grave == null || grave.dying || grave.theItemType != GridItemType.Grave) return false;
            var digestion = __instance.Busting();
            if (digestion != null) __instance.bust = __instance.StartCoroutine(digestion);
            var splat = __instance.transform.Find("GraveSplat");
            if (splat != null)
            {
                splat.gameObject.SetActive(true);
                splat.GetComponentInChildren<ParticleSystem>(true)?.Play(true);
            }
            return false;
        }
    }

    private sealed record GraveFinish(Board Board, GridItem Grave, int Column, int Row, Vector2 Position);

    [HarmonyPatch(typeof(Gravebuster._Busting_d__5), nameof(Gravebuster._Busting_d__5.MoveNext))]
    private static class Digestion
    {
        [HarmonyPrefix]
        private static void Prefix(Gravebuster._Busting_d__5 __instance, out GraveFinish? __state)
        {
            __state = null;
            if (__instance.__1__state < 0 || Board.Instance is not {} board || board == null) return;
            var eater = __instance.__4__this;
            if (eater == null || eater.dying || eater.thePlantType != Kind) return;
            var grave = eater.GridItem_;
            if (grave == null || grave.dying || grave.theItemType != GridItemType.Grave) return;
            var p = eater.transform.position;
            __state = new(board, grave, eater.thePlantColumn, eater.thePlantRow, new(p.x, p.y));
        }

        [HarmonyPostfix]
        private static void Postfix(GraveFinish? __state, bool __result)
        {
            if (__state == null || __result || Board.Instance != __state.Board ||
                GameAPP.theGameStatus != GameStatus.InGame ||
                (__state.Grave != null && !__state.Grave.dying)) return;
            __state.Board.boardAction?.SetDoom(__state.Column, __state.Row, false,
                __state.Position, DoomFusionRules.Damage, null, true, Kind);
        }
    }

    // Native CheckMix can fire the spent Doom ingredient as part of replacing it.
    // Wait for the recipe result before deciding whether that old action belongs.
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
            if (board == null || (__2 != PlantType.DoomShroom && __2 != PlantType.Gravebuster) ||
                __0 < 0 || __1 < 0 || __0 >= board.columnNum || __1 >= board.rowNum) return;
            var other = __2 == PlantType.DoomShroom ? PlantType.Gravebuster : PlantType.DoomShroom;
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

        [HarmonyPostfix]
        private static void Placed(int __0, int __1, Plant? __result)
        {
            if (__result != null && __result.thePlantType == Kind &&
                Board.Instance is {} board && board != null)
                QueueActivation(board, __0, __1);
        }

        [HarmonyFinalizer]
        private static void End(FusionFrame? __state, Plant? __result, Exception? __exception)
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

    [HarmonyPatch(typeof(PlaceManager), nameof(PlaceManager.CanPlace))]
    private static class Placement
    {
        [HarmonyPrefix] private static void Prefix(ref PlantType __2)
        { if (__2 == Kind) __2 = PlantType.Gravebuster; }
    }

    [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.CheckBox))]
    private static class CheckBox
    {
        [HarmonyPrefix] private static void Prefix(ref PlantType __2)
        { if (__2 == Kind) __2 = PlantType.Gravebuster; }
    }

    [HarmonyPatch(typeof(PlaceManager), nameof(PlaceManager.GetRules))]
    private static class Rules
    {
        [HarmonyPrefix] private static void Prefix(ref PlantType __0)
        { if (__0 == Kind) __0 = PlantType.Gravebuster; }
    }

    [HarmonyPatch(typeof(PlaceManager), nameof(PlaceManager.GetLayer))]
    private static class Layer
    {
        [HarmonyPrefix] private static void Prefix(ref PlantType __0)
        { if (__0 == Kind) __0 = PlantType.Gravebuster; }
    }
}

public sealed class DoombusterRuntime : MonoBehaviour
{
    private Gravebuster? owner;
    public DoombusterRuntime(IntPtr pointer) : base(pointer) { }
    public void LateUpdate()
    {
        owner ??= GetComponent<Gravebuster>();
        if (owner != null && !owner.dying) DoombusterBootstrap.ActivateRuntime(owner);
    }
}

internal static class DecemberPrefabPair
{
    internal static (GameObject Prefab, GameObject Preview) Load(AssetBundle bundle, string model)
    {
        var prefab = bundle.GetAsset<GameObject>(model + "Prefab");
        var preview = bundle.GetAsset<GameObject>(model + "Preview");
        if (prefab == null || preview == null) throw new InvalidOperationException(model + ": missing plant prefab/preview.");
        prefab.tag = "Plant"; preview.tag = "Preview";
        return (prefab, preview);
    }
}
