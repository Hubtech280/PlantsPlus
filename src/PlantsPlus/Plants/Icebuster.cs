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

internal static class IcebusterBootstrap
{
    internal const int Id = 795;
    internal static PlantType Kind => (PlantType)Id;

    private static bool registered;
    internal static void OnStart()
    {
        if (registered) return;
        if (Enum.IsDefined(typeof(PlantType), Id))
            throw new InvalidOperationException("Icebuster ID collision.");
        var bundle = CustomCore.GetAssetBundle(typeof(IcebusterBootstrap).Assembly,
            "PlantsPlus.Resources.AssetBundles.icebuster")
            ?? throw new InvalidOperationException("Icebuster bundle is missing.");
        var (prefab, preview) = DecemberPrefabPair.Load(bundle, "Icebuster");
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, "Icebuster", "idle", "prebust", "bust");
        if (!NativeParticleBindings.Restore(prefab, PlantType.Gravebuster, "GraveSplat"))
            Plugin.Logger.LogWarning("[Icebuster] Native GraveSplat resources were not bound.");
        int grave = (int)PlantType.Gravebuster, ice = (int)PlantType.IceShroom;
        NativePlantRegistration.Register(Id, prefab, preview,
            new() { (grave, ice), (ice, grave) }, 0, 0, 20, 300, 7.5f, 75, "Gravebuster", Il2CppType.Of<IcebusterRuntime>());
        registered = true;
    }

    internal static void OnGameInit() { PendingActivations.Clear(); }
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
                Plugin.Logger.LogWarning("[Icebuster] Native GraveSplat resources were not bound.");
            else foreach (var renderer in __instance.GetComponentsInChildren<ParticleSystemRenderer>(true))
                if (renderer.name == "GraveSplat") renderer.enabled = true;
            __instance.anim = V11PlantsBootstrap.ApplyExactLocalAnimationController(__instance.gameObject, "Icebuster")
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
        eater.anim = V11PlantsBootstrap.ApplyExactLocalAnimationController(eater.gameObject, "Icebuster")
            ?? eater.GetComponentInChildren<Animator>(true);
        if (eater.anim == null || !eater.anim.isInitialized) return false;
        if (eater.axis == null) eater.axis = eater.transform.Find("Shadow") ?? eater.transform;
        int prebust = Animator.StringToHash("Base Layer.prebust");
        if (!eater.anim.HasState(0, prebust)) return false;
        eater.anim.Play(prebust, 0, 0f);
        Plugin.Logger.LogInfo("[Icebuster] Started authored prebust on a live grave.");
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
            // Spawn a free native Ice-shroom at the just-cleared tile, then invoke its
            // own explosion (damage, freeze immunity, particles, sound and native events).
            // This path is reached solely by successful completion of native grave digestion.
            var creator = CreatePlant.Instance;
            if (creator == null) return;
            var created = creator.SetPlant(__state.Column, __state.Row, PlantType.IceShroom,
                null, default, true, false, null);
            var ice = created?.GetComponent<IceShroom>();
            if (ice != null && !ice.dying) ice.Explode();
            else Plugin.Logger.LogWarning("[Icebuster] Native Ice-shroom effect could not be created on the cleared grave.");
        }
    }

    [HarmonyPatch(typeof(CreatePlant), "CheckMix")]
    private static class FusionActivation
    {
        [HarmonyPostfix]
        private static void Postfix(int __0, int __1, Plant? __result)
        {
            if (__result != null && __result.thePlantType == Kind &&
                Board.Instance is {} board && board != null)
                QueueActivation(board, __0, __1);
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

public sealed class IcebusterRuntime : MonoBehaviour
{
    private Gravebuster? owner;
    public IcebusterRuntime(IntPtr pointer) : base(pointer) { }
    public void LateUpdate()
    {
        owner ??= GetComponent<Gravebuster>();
        if (owner != null && !owner.dying) IcebusterBootstrap.ActivateRuntime(owner);
    }
}



