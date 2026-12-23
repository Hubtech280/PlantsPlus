using System;
using System.Collections.Generic;
using System.Reflection;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Core;
using UnityEngine;
using ZombieList = Il2CppSystem.Collections.Generic.List<Il2Cpp.Zombie>;

namespace PlantsPlus.Plants;

internal static class BoomMeNotBootstrap
{
    internal const int Id = 72105;
    internal const int SawDamage = 8;
    internal const int Toughness = 300;
    internal const int ExplosionChance = 25;
    internal const int CherryDamage = 1800;
    internal const int CherryShield = 2;
    internal const int BigBangShield = 5;
    internal const int BigBangHeal = 500;
    internal static PlantType Kind => (PlantType)Id;
    internal static bool Registered { get; private set; }

    internal static void OnStart()
    {
        if (Enum.IsDefined(typeof(PlantType), Kind) || CustomCore.CustomPlantTypes.Contains(Kind))
            throw new InvalidOperationException("Boom-me-not ID already in use.");
        var bundle = CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(),
            "PlantsPlus.Resources.AssetBundles.boom_me_not");
        var prefab = bundle?.GetAsset<GameObject>("ShulkflowerPrefab");
        var preview = bundle?.GetAsset<GameObject>("ShulkflowerPreview");
        if (bundle == null || prefab == null || preview == null)
            throw new InvalidOperationException("Boom-me-not prefab/preview absent.");

        prefab.tag = "Plant";
        preview.tag = "Preview";
        prefab.transform.localPosition = Vector3.zero;
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, "Boom-me-not", "idle", "shoot", "shoot_loop");
        NativePlantRegistration.Register(Id, prefab, preview, new List<(int, int)>
        {
            ((int)PlantType.Shulkflower, (int)PlantType.CherryBomb),
            ((int)PlantType.CherryBomb, (int)PlantType.Shulkflower)
        }, 0f, 0f, SawDamage, Toughness, 7.5f, 100, nameof(Shulkflower), Il2CppType.Of<BoomMeNot>());
        Registered = true;
        Plugin.Logger.LogInfo("[Boom-me-not] Authored Saw-me-not variants and fusion recipe registered.");
    }

    internal static void OnGameInit()
    {
        if (!Registered)
            return;
        CoreEnums.baiscPlants?.Remove(Kind);
        TypeData.SpecialCardPlants?.Remove(Kind);
    }

    [HarmonyPatch(typeof(Plant), nameof(Plant.Start))]
    private static class SawAnimator
    {
        [HarmonyPrefix]
        private static void Prefix(Plant __instance)
        {
            if (__instance == null || __instance.thePlantType != Kind)
                return;
            RuntimeAnimatorController? nativeStates = null;
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            if (prefabs != null && prefabs.TryGetValue(PlantType.Shulkflower, out var original))
            {
                var native = original.GetComponent<Plant>();
                if (native != null)
                {
                    // Preserve the live Awake masks if the source prefab has not instantiated yet.
                    if (native.zombieLayer.value != 0) __instance.zombieLayer = native.zombieLayer;
                    if (native.bulletLayer.value != 0) __instance.bulletLayer = native.bulletLayer;
                }
                nativeStates = original.GetComponentInChildren<Animator>(true)?.runtimeAnimatorController;
            }
            // Native shoot_loop sets Shulkflower's attack state; visual bundle clips
            // have no gameplay state behaviours. Remap just the authored art.
            V11PlantsBootstrap.ApplyLocalAnimationController(__instance.gameObject, "Boom-me-not", nativeStates);
            __instance.anim = __instance.GetComponentInChildren<Animator>(true);
            if (__instance.axis == null)
                __instance.axis = __instance.transform.Find("Shadow") ?? __instance.transform;
        }
    }

    private static bool IsLiveBoard(Board? board) =>
        board != null && board.boardEntity != null && GameAPP.theGameStatus == GameStatus.InGame;

    private readonly struct Impact
    {
        internal readonly Board? Board;
        internal readonly Vector2 Position;
        internal readonly int Row;
        internal Impact(Board board, Vector2 position, int row)
        {
            Board = board;
            Position = position;
            Row = row;
        }
    }

    // The .02s saw cuts share a 2s authored spin loop. Roll once when the saw
    // engages and once per full new spin cycle, not on each damage subdivision.
    // Save the center before the normal saw hit can kill or displace its victim.
    [HarmonyPatch(typeof(Shulkflower), "AttackEffect")]
    private static class SawImpact
    {
        [HarmonyPrefix]
        private static void Prefix(Shulkflower __instance, ZombieList __0, out Impact __state)
        {
            __state = default;
            if (__instance == null || __instance.thePlantType != Kind || __0 == null || __0.Count == 0)
                return;
            var board = Board.Instance;
            if (!IsLiveBoard(board) || board!.boardAction == null)
                return;
            var runtime = __instance.GetComponent<BoomMeNot>();
            if (runtime == null || !runtime.BeginAttack(__instance.anim) ||
                UnityEngine.Random.Range(0, 100) >= ExplosionChance)
                return;
            Vector2 origin = __instance.transform.position;
            Zombie? nearest = null;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < __0.Count; i++)
            {
                var candidate = __0[i];
                if (candidate == null || !candidate.Alive)
                    continue;
                float distance = ((Vector2)candidate.transform.position - origin).sqrMagnitude;
                if (distance < bestDistance)
                {
                    nearest = candidate;
                    bestDistance = distance;
                }
            }
            if (nearest != null)
                __state = new Impact(board, nearest.transform.position, nearest.theZombieRow);
        }

        [HarmonyPostfix]
        private static void Postfix(Impact __state)
        {
            if (__state.Board == null || Board.Instance != __state.Board)
                return;
            __state.Board.boardAction.CreateCherryExplode(__state.Position, __state.Row,
                CherryBombType.Normal, CherryDamage, Kind, null, true);
            RewardNear(__state.Board, __state.Row, Lawnf.GetColumnFromX(__state.Position.x), CherryShield, 0);
        }
    }

    // Native CherryBomb.Bomb and OnCrash can execute different optimized
    // internal blast branches. Observe the actual Cherry plant's entry points.
    [HarmonyPatch(typeof(CherryBomb), nameof(CherryBomb.Bomb))]
    private static class CherryBombDetonation
    {
        [HarmonyPrefix] private static void Prefix(CherryBomb __instance, out BlastCell __state) =>
            __state = CaptureCherry(__instance);
        [HarmonyPostfix] private static void Postfix(BlastCell __state) => FinishCherry(__state);
    }

    [HarmonyPatch(typeof(CherryBomb), "OnCrash")]
    private static class CherryBombCrashDetonation
    {
        [HarmonyPrefix] private static void Prefix(CherryBomb __instance, out BlastCell __state) =>
            __state = CaptureCherry(__instance);
        [HarmonyPostfix] private static void Postfix(BlastCell __state) => FinishCherry(__state);
    }

    private static BlastCell CaptureCherry(CherryBomb plant)
    {
        var board = Board.Instance;
        if (!Registered || plant == null || plant.thePlantType != PlantType.CherryBomb ||
            !plant.gameObject.activeInHierarchy || !IsLiveBoard(board)) return default;
        var stamp = plant.GetComponent<BoomMeNotBigBangStamp>() ??
            plant.gameObject.AddComponent<BoomMeNotBigBangStamp>();
        if (stamp.Awarded) return default;
        stamp.Awarded = true;
        return new BlastCell(board!, plant.thePlantRow, plant.thePlantColumn);
    }

    private static void FinishCherry(BlastCell hit)
    {
        if (hit.Board != null && Board.Instance == hit.Board)
            RewardNear(hit.Board, hit.Row, hit.Column, CherryShield, 0);
    }

    private readonly struct BlastCell
    {
        internal readonly Board? Board;
        internal readonly int Row;
        internal readonly int Column;
        internal BlastCell(Board board, int row, int column)
        {
            Board = board;
            Row = row;
            Column = column;
        }
    }

    // The verified native AttributeEvent releases the Big Bang itself. Its
    // SetDoom call passes a zero position as a tile-center sentinel; capture the
    // actual bomb tile before the native action removes its plant.
    [HarmonyPatch(typeof(NuclearDoomCherry), "AttributeEvent")]
    private static class BigBangDetonation
    {
        [HarmonyPrefix]
        private static void Prefix(NuclearDoomCherry __instance, out BlastCell __state)
        {
            __state = default;
            if (!Registered || __instance == null || __instance.thePlantType != PlantType.NuclearDoomCherry)
                return;
            var board = Board.Instance;
            if (!IsLiveBoard(board) || !__instance.gameObject.activeInHierarchy)
                return;
            var stamp = __instance.GetComponent<BoomMeNotBigBangStamp>() ??
                __instance.gameObject.AddComponent<BoomMeNotBigBangStamp>();
            if (stamp.Awarded)
                return;
            stamp.Awarded = true;
            __state = new BlastCell(board!, __instance.thePlantRow, __instance.thePlantColumn);
        }

        [HarmonyPostfix]
        private static void Postfix(BlastCell __state)
        {
            if (__state.Board != null && Board.Instance == __state.Board)
                RewardNear(__state.Board, __state.Row, __state.Column, BigBangShield, BigBangHeal);
        }
    }

    private static void RewardNear(Board board, int row, int column, int shield, int heal)
    {
        if (!IsLiveBoard(board))
            return;
        var plants = board.boardEntity.plants;
        if (plants == null)
            return;
        for (int i = 0; i < plants.Count; i++)
        {
            var plant = plants[i];
            if (plant == null || plant.thePlantType != Kind || plant.dying ||
                plant.waitingDestory || plant.thePlantHealth <= 0 ||
                !plant.gameObject.activeInHierarchy ||
                Math.Abs(plant.thePlantRow - row) > 1 || Math.Abs(plant.thePlantColumn - column) > 1)
                continue;
            plant.GetShield(shield);
            int missing = plant.thePlantMaxHealth - plant.thePlantHealth;
            if (heal > 0 && missing > 0)
                plant.Recover(Math.Min(heal, missing), DamageType.Normal, true, false);
        }
    }
}

public sealed class BoomMeNot : MonoBehaviour
{
    private static readonly int IdleState = Animator.StringToHash("Base Layer.idle");
    private static readonly int ShootState = Animator.StringToHash("Base Layer.shoot");
    private static readonly int LoopState = Animator.StringToHash("Base Layer.shoot_loop");
    private static readonly int Shooting = Animator.StringToHash("shooting");
    private Animator? animator;
    private bool engaged;
    private int loopIndex;

    public BoomMeNot(IntPtr pointer) : base(pointer) { }

    public void OnEnable()
    {
        engaged = false;
        loopIndex = 0;
    }

    private static bool IsAttackState(int state) => state == ShootState || state == LoopState;

    public void LateUpdate()
    {
        if (!engaged || animator == null || animator.GetBool(Shooting))
            return;
        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash == IdleState && (!animator.IsInTransition(0) ||
            !IsAttackState(animator.GetNextAnimatorStateInfo(0).fullPathHash)))
        {
            engaged = false;
            loopIndex = 0;
        }
    }

    internal bool BeginAttack(Animator? activeAnimator)
    {
        animator = activeAnimator;
        if (animator == null)
            return false;
        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (!animator.GetBool(Shooting) && !IsAttackState(state.fullPathHash))
            return false;
        var currentLoopIndex = state.fullPathHash == LoopState
            ? Mathf.Max(0, Mathf.FloorToInt(state.normalizedTime)) : 0;
        if (!engaged)
        {
            engaged = true;
            loopIndex = currentLoopIndex;
            return true;
        }
        // The wind-up and loop zero are one attack. Later loop boundaries re-arm it.
        if (state.fullPathHash != LoopState || currentLoopIndex <= loopIndex)
            return false;
        loopIndex = currentLoopIndex;
        return true;
    }
}

public sealed class BoomMeNotBigBangStamp : MonoBehaviour
{
    public BoomMeNotBigBangStamp(IntPtr pointer) : base(pointer) { }
    internal bool Awarded;
    public void OnEnable() => Awarded = false;
}

