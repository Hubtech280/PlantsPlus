using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Plants;

internal static class RimeShroomBootstrap
{
    internal const int Id = 6104;
    internal const float FreezeDuration = StalagmiteShroomBootstrap.FreezeDuration;
    internal const float ColdDuration = StalagmiteShroomBootstrap.ColdDuration;
    internal static PlantType Kind => (PlantType)Id;
    private const string Label = "Rime-shroom";
    private static bool registered;
    private static readonly Dictionary<int, FusionState> states = new();
    private static bool LiveBoard => GameAPP.theGameStatus == GameStatus.InGame && Board.Instance != null;
    private static readonly int ShieldState = Animator.StringToHash("Base Layer.shield");

    private sealed class FusionState
    {
        internal readonly IntPtr Pointer;
        internal bool Queued, Triggered, PendingFreeze, Hit;
        internal int AttackDepth;
        internal readonly HashSet<int> Seen = new();
        internal FusionState(Plant p) => Pointer = p.Pointer;
    }

    private static FusionState State(Plant p)
    {
        int key = p.GetInstanceID();
        if (!states.TryGetValue(key, out var state) || state.Pointer != p.Pointer)
            states[key] = state = new FusionState(p);
        return state;
    }

    internal static void OnStart()
    {
        if (registered) return;
        if (Enum.IsDefined(typeof(PlantType), Id) || CustomCore.CustomPlants.ContainsKey(Kind))
            throw new InvalidOperationException($"{Label} ID already in use.");
        var bundle = CustomCore.GetAssetBundle(typeof(RimeShroomBootstrap).Assembly,
            "PlantsPlus.Resources.AssetBundles.rime_shroom");
        var prefab = bundle?.GetAsset<GameObject>("Rime-shroomPrefab");
        var preview = bundle?.GetAsset<GameObject>("Rime-shroomPreview");
        if (bundle == null || prefab == null || preview == null)
            throw new InvalidOperationException($"{Label} prefab/preview missing.");
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, Label, "idle", "shoot", "shield");
        var animator = prefab.GetComponentInChildren<Animator>(true);
        bool regular = false, special = false;
        if (animator?.runtimeAnimatorController != null)
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                if (clip != null) foreach (var ev in clip.events)
                {
                    if (clip.name == "shoot" && ev.functionName == "AnimShoot") regular = true;
                    if (clip.name == "shield" && ev.functionName == nameof(Shieldshroom.AnimShield)) special = true;
                }
        if (!regular || !special)
            throw new InvalidOperationException($"{Label} native Shield-shroom attack/shield events missing.");
        prefab.tag = "Plant";
        preview.tag = "Preview";
        prefab.transform.localPosition = Vector3.zero;
        int shield = (int)PlantType.Shieldshroom, ice = (int)PlantType.IceShroom;
        NativePlantRegistration.Register(Id, prefab, preview,
            new() { (ice, shield), (shield, ice) }, 1.5f, 0f, 20, 500, 7.5f, 150, "Shieldshroom");
        registered = true;
    }

    internal static void OnGameInit()
    {
        if (!registered) return;
        CoreEnums.baiscPlants?.Remove(Kind);
        TypeData.SpecialCardPlants?.Remove(Kind);
        RefreshStats();
    }

    [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void RefreshStats()
    {
        if (!registered || !CustomCore.CustomPlants.TryGetValue(Kind, out var custom)) return;
        var stock = PlantDataManager.GetPlantData(PlantType.Shieldshroom);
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

    // Bind native references only to our instance; preserve authored controller,
    // native animation events, attack range and the actual Shield-shroom behavior.
    [HarmonyPatch(typeof(Shieldshroom), "Start")]
    [HarmonyPrefix]
    private static void PrepareShield(Shieldshroom __instance)
    {
        if (__instance.thePlantType != Kind) return;
        if (__instance.axis == null) __instance.axis = __instance.transform;
        if (__instance.zombieLayer.value == 0) __instance.zombieLayer = LayerMask.GetMask("Zombie");
        var prefabs = GameAPP.resourcesManager?.plantPrefabs;
        var donor = prefabs != null && prefabs.ContainsKey(PlantType.Shieldshroom)
            ? prefabs[PlantType.Shieldshroom] : null;
        var nativeController = donor?.GetComponentInChildren<Animator>(true)?.runtimeAnimatorController;
        V11PlantsBootstrap.ApplyLocalAnimationController(__instance.gameObject, Label, nativeController);
        __instance.anim = __instance.GetComponentInChildren<Animator>(true);
        var stock = donor?.GetComponent<Plant>();
        if (stock != null) __instance.plantTag = stock.plantTag;
    }

    [HarmonyPatch(typeof(Shooter), nameof(Shooter.Tick))]
    [HarmonyPostfix]
    private static void Tick(Shooter __instance)
    {
        if (__instance.thePlantType != Kind || !LiveBoard || __instance.thePlantHealth <= 0) return;
        if (__instance.anim == null) __instance.anim = __instance.GetComponentInChildren<Animator>(true);
        if (__instance.axis == null) __instance.axis = __instance.transform;
        if (__instance.zombieLayer.value == 0) __instance.zombieLayer = LayerMask.GetMask("Zombie");
        if (__instance.anim == null) return;
        var state = State(__instance);
        if (!state.Queued || state.Triggered) return;
        var animator = __instance.anim;
        if (!animator.HasState(0, ShieldState)) return;
        state.Queued = false;
        state.Triggered = true;
        // Shield-shroom already plays its entrance state natively. Do not restart
        // that state if the native controller is already performing it.
        if (animator.GetCurrentAnimatorStateInfo(0).fullPathHash == ShieldState) return;
        animator.ResetTrigger("shoot");
        animator.Play(ShieldState, 0, 0f);
    }

    [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.CheckMix))]
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void AfterCheckMix(Plant __result, PlantType theUsedType) => Queue(theUsedType, __result);

    [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.MixEvent))]
    [HarmonyPostfix]
    private static void AfterMixEvent(PlantType __0, Plant __1) => Queue(__0, __1);

    private static void Queue(PlantType ingredient, Plant plant)
    {
        if (!LiveBoard || plant == null || plant.thePlantType != Kind ||
            (ingredient != PlantType.Shieldshroom && ingredient != PlantType.IceShroom)) return;
        var state = State(plant);
        if (state.Queued || state.Triggered) return;
        state.Queued = true;
        state.PendingFreeze = true;
    }

    [HarmonyPatch(typeof(Shieldshroom), nameof(Shieldshroom.Shoot1))]
    [HarmonyPrefix]
    private static void BeginNormal(Shieldshroom __instance) => BeginAttack(__instance);

    // Native RealKnockBack is unsafe to detour in the IL2CPP host: the generated
    // virtual proxy can re-enter its own detour. Snapshot actual world positions
    // only during a Rime shield event instead, with no global knockback hook.
    private sealed class ShieldImpact
    {
        internal readonly Board Board;
        internal readonly List<(Zombie Enemy, float X)> Before = new();
        internal ShieldImpact(Board board) => Board = board;
    }

    [HarmonyPatch(typeof(Shieldshroom), nameof(Shieldshroom.AnimShield))]
    [HarmonyPrefix]
    private static void BeginShield(Shieldshroom __instance, out ShieldImpact? __state)
    {
        __state = null;
        if (__instance.thePlantType != Kind || !LiveBoard) return;
        var board = Board.Instance;
        if (board == null) return;
        BeginAttack(__instance);
        var impact = new ShieldImpact(board);
        var enemies = board.zombieArray;
        if (enemies != null)
            for (int i = 0; i < enemies.Count; i++)
            {
                var z = enemies[i];
                if (z == null || !z.Alive || z.isMindControlled || z.isPreview) continue;
                impact.Before.Add((z, z.transform.position.x));
            }
        __state = impact;
    }

    private static void BeginAttack(Shieldshroom plant)
    {
        if (plant.thePlantType != Kind || !LiveBoard) return;
        var state = State(plant);
        if (state.AttackDepth++ != 0) return;
        state.Seen.Clear();
        state.Hit = false;
    }

    [HarmonyPatch(typeof(Shieldshroom), nameof(Shieldshroom.Shoot1))]
    [HarmonyPostfix]
    private static void EndNormal(Shieldshroom __instance) => EndAttack(__instance);

    [HarmonyPatch(typeof(Shieldshroom), nameof(Shieldshroom.AnimShield))]
    [HarmonyPostfix]
    private static void EndShield(Shieldshroom __instance, ShieldImpact? __state)
    {
        if (__state == null) return;
        try
        {
            if (!LiveBoard || Board.Instance != __state.Board) return;
            // Native shield knockback moves enemies synchronously in AnimShield.
            // Count only measured displacement in that event, not speculative
            // search/overlap targets. A missed or immune hit leaves the charge
            // available for the next successful native damage event.
            foreach (var hit in __state.Before)
            {
                var z = hit.Enemy;
                if (z != null && z.Alive && !z.isMindControlled && !z.isPreview &&
                    z.transform.position.x - hit.X > 0.02f)
                    ApplyHit(__instance, z);
            }
        }
        finally { EndAttack(__instance); }
    }

    [HarmonyPatch(typeof(Shieldshroom), nameof(Shieldshroom.AnimShield))]
    [HarmonyFinalizer]
    private static Exception? EndShieldOnException(Shieldshroom __instance, Exception? __exception)
    {
        if (__exception != null && __instance.thePlantType == Kind)
            State(__instance).AttackDepth = 0;
        return __exception;
    }

    private static void EndAttack(Shieldshroom plant)
    {
        if (plant.thePlantType != Kind) return;
        var state = State(plant);
        if (state.AttackDepth <= 0 || --state.AttackDepth != 0) return;
        if (state.Hit) state.PendingFreeze = false;
    }

    // Native Shield-shroom's regular bash uses real direct damage. Match the
    // damage maker rather than freeze the result of a pre-attack search.
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.TakeDamage), new[]
    {
        typeof(int), typeof(IDamageMaker), typeof(DamageType), typeof(PlantType), typeof(bool)
    })]
    [HarmonyPostfix]
    private static void AfterDamage(Zombie __instance, int __0, IDamageMaker __1)
    {
        if (__0 <= 0 || !LiveBoard || !__instance.Alive || __instance.isMindControlled || __1 == null) return;
        Plant? plant = null;
        if (__1.IsPlant(out var direct)) plant = direct;
        else if (__1.IsBullet(out var bullet) && bullet != null && bullet.from != null && bullet.fromType == bullet.from.thePlantType) plant = bullet.from;
        if (plant == null || plant.thePlantType != Kind) return;
        ApplyHit(plant, __instance);
    }

    private static void ApplyHit(Plant plant, Zombie zombie)
    {
        if (!LiveBoard || plant.thePlantType != Kind || zombie == null || !zombie.Alive || zombie.isMindControlled) return;
        var state = State(plant);
        if (state.AttackDepth <= 0 || !state.Seen.Add(zombie.GetInstanceID())) return;
        Chill(zombie);
        if (!state.PendingFreeze) return;
        NativeFlashpointEffects.Freeze(zombie, FreezeDuration);
        state.Hit = true;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Chill(Zombie zombie) => zombie.SetCold(ColdDuration, 0, false);

    [HarmonyPatch(typeof(Plant), nameof(Plant.Die))]
    [HarmonyPostfix]
    private static void Forget(Plant __instance)
    {
        if (__instance.thePlantType == Kind) states.Remove(__instance.GetInstanceID());
    }
}






