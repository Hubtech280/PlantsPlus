using System;
using System.Collections.Generic;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using PlantsPlus.Core;
using UnityEngine;
using ZombieList = Il2CppSystem.Collections.Generic.List<Il2Cpp.Zombie>;

namespace PlantsPlus.Plants;

internal static class FrostMeNotBootstrap
{
    internal const int Id = 6103;
    private const string Label = "Frost-me-not";
    internal static PlantType Kind => (PlantType)Id;
    private static bool registered;
    // Native saw damage is subdivided into .02s cuts. Apply one ordinary
    // cold status immediately and refresh at most once per enemy per second.
    // Do not repeatedly add Snow Pea's separate freeze-level stacks.
    private const float ColdRefreshInterval = 1f;
    private sealed record ChillStamp(Zombie Zombie, float Next);
    private static readonly Dictionary<int, ChillStamp> chillStamps = new();
    private static Board? stampBoard;
    private static float pruneAfter;

    internal static void OnStart()
    {
        if (registered) return;
        if (Enum.IsDefined(typeof(PlantType), Id) || CustomCore.CustomPlantTypes.Contains(Kind) ||
            CustomCore.CustomPlants.ContainsKey(Kind))
            throw new InvalidOperationException("Frost-me-not ID collision.");
        var bundle = CustomCore.GetAssetBundle(typeof(FrostMeNotBootstrap).Assembly,
            "PlantsPlus.Resources.AssetBundles.frost_me_not");
        var prefab = bundle?.GetAsset<GameObject>("ShulkflowerPrefab");
        var preview = bundle?.GetAsset<GameObject>("ShulkflowerPreview");
        if (bundle == null || prefab == null || preview == null)
            throw new InvalidOperationException("Frost-me-not authored prefab/preview absent.");
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, Label, "idle", "shoot", "shoot_loop");
        prefab.tag = "Plant";
        preview.tag = "Preview";
        prefab.transform.localPosition = Vector3.zero;
        int saw = (int)PlantType.Shulkflower, ice = (int)PlantType.IceShroom;
        NativePlantRegistration.Register(Id, prefab, preview,
            new() { (saw, ice), (ice, saw) }, 0f, 0f, 8, 300, 7.5f, 100, nameof(Shulkflower));
        registered = true;
        Plugin.Logger.LogInfo("[Frost-me-not] Authored Saw-me-not fusion registered.");
    }

    internal static void OnGameInit()
    {
        if (!registered) return;
        CoreEnums.baiscPlants?.Remove(Kind);
        TypeData.SpecialCardPlants?.Remove(Kind);
        ColdestNativeContact.RefreshStats(Kind, PlantType.Shulkflower);
        stampBoard = null;
        chillStamps.Clear();
        pruneAfter = 0f;
    }
    [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
    private static class NativeStats
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix()
        {
            if (registered) ColdestNativeContact.RefreshStats(Kind, PlantType.Shulkflower);
        }
    }

    [HarmonyPatch(typeof(Plant), nameof(Plant.Start))]
    private static class NativeStart
    {
        [HarmonyPrefix] private static void Prefix(Plant __instance)
        {
            if (__instance == null || __instance.thePlantType != Kind) return;
            // Reuse the native animation state behaviors: shoot_loop changes
            // Shulkflower's attack state; preserve authored clip tracks.
            var stock = ColdestNativeContact.PrepareNativePlant(__instance, PlantType.Shulkflower, Label);
            if (stock != null)
            {
                if (stock.zombieLayer.value != 0) __instance.zombieLayer = stock.zombieLayer;
                if (stock.bulletLayer.value != 0) __instance.bulletLayer = stock.bulletLayer;
            }
            foreach (var sprite in __instance.GetComponentsInChildren<SpriteRenderer>(true))
                if (sprite.gameObject != __instance.gameObject && sprite.gameObject.name == "ShulkflowerPreview") sprite.enabled = false;
        }
    }

    private static bool Ready(Zombie zombie, Board board, float now)
    {
        if (!ColdestNativeContact.IsEnemy(zombie) || zombie.board != board) return false;
        return !chillStamps.TryGetValue(zombie.GetInstanceID(), out var stamp) ||
            stamp.Zombie != zombie || now >= stamp.Next;
    }
    private static void PrepareStamps(Board board, float now)
    {
        if (stampBoard != board)
        {
            stampBoard = board;
            chillStamps.Clear();
            pruneAfter = now;
        }
        if (now < pruneAfter) return;
        pruneAfter = now + 5f;
        var expired = new List<int>();
        foreach (var pair in chillStamps)
            if (pair.Value.Zombie == null || !pair.Value.Zombie.Alive || now >= pair.Value.Next)
                expired.Add(pair.Key);
        foreach (int id in expired) chillStamps.Remove(id);
    }

    // Actual native AttackEffect computes max(1, attackDamage / zombie count),
    // then calls each target's virtual TakeDamage with this Shulkflower as
    // damage maker and its actual plant type. No replacement attack, new range,
    // overlapping rotation, extra damage or speculative nearby enemy scan.
    private sealed record Contact(Board Board, List<Zombie> Victims);
    [HarmonyPatch(typeof(Shulkflower), "AttackEffect", new[] { typeof(ZombieList) })]
    private static class NativeSawContact
    {
        [HarmonyPrefix] private static void Prefix(Shulkflower __instance, ZombieList __0, out Contact? __state)
        {
            __state = null;
            if (__instance == null || __instance.thePlantType != Kind || __0 == null || __0.Count == 0 ||
                GameAPP.theGameStatus != GameStatus.InGame) return;
            var board = Board.Instance;
            if (board == null || board.boardEntity == null) return;
            float now = Time.time;
            PrepareStamps(board, now);
            List<Zombie>? victims = null;
            for (int i = 0; i < __0.Count; i++)
            {
                var zombie = __0[i];
                if (zombie == null || !Ready(zombie, board, now)) continue;
                (victims ??= new List<Zombie>()).Add(zombie);
            }
            if (victims != null) __state = new(board, victims);
        }
        [HarmonyPostfix] private static void Postfix(Contact? __state, bool __runOriginal)
        {
            if (!__runOriginal || __state == null || Board.Instance != __state.Board ||
                GameAPP.theGameStatus != GameStatus.InGame) return;
            float now = Time.time;
            foreach (var zombie in __state.Victims)
            {
                if (zombie == null || !Ready(zombie, __state.Board, now)) continue;
                chillStamps[zombie.GetInstanceID()] = new(zombie, now + ColdRefreshInterval);
                // Native ordinary cold (10s, level 0) respects native effect
                // immunity and does not add hard-freeze level stacks.
                ColdestNativeContact.Chill(zombie);
            }
        }
    }
}
