using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlantsPlus.Plants;

internal static class StalagmiteShroomBootstrap
{
    internal const int Id = 792;
    internal const float FreezeDuration = 4f;
    internal const float ColdDuration = 10f;
    private const string Label = "Stalagmite-shroom";
    private static PlantType Kind => (PlantType)Id;
    private static bool registered;
    private static readonly Dictionary<int, FusionState> states = new();

    // Only actual fusion events arm the freeze. A direct Sandbox placement
    // remains a regular chilling Sword-shroom.
    private sealed class FusionState
    {
        internal readonly IntPtr Pointer;
        internal bool Queued, Triggered, PendingFreeze;
        internal int AttackDepth;
        internal readonly HashSet<int> Seen = new();
        internal bool Hit;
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
        var bundle = CustomCore.GetAssetBundle(typeof(StalagmiteShroomBootstrap).Assembly,
            "PlantsPlus.Resources.AssetBundles.stalagmite_shroom");
        var prefab = bundle?.GetAsset<GameObject>("Stalagmite-shroomPrefab");
        var preview = bundle?.GetAsset<GameObject>("Stalagmite-shroomPreview");
        if (bundle == null || prefab == null || preview == null)
            throw new InvalidOperationException($"{Label} prefab/preview missing.");
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, Label, "idle", "attack", "attack2");
        var animator = prefab.GetComponentInChildren<Animator>(true);
        bool regular = false, special = false;
        if (animator?.runtimeAnimatorController != null)
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                if (clip != null) foreach (var ev in clip.events)
                {
                    if (clip.name == "attack" && ev.functionName == "Shoot1") regular = true;
                    if (clip.name == "attack2" && ev.functionName == "Shoot2") special = true;
                }
        if (!regular || !special)
            throw new InvalidOperationException($"{Label} authored Sword-shroom attack events missing.");
        // Compare Aurora's side-by-side capture with the native Sword-shroom:
        // ~157px versus ~172px high. Enlarge the artwork by 12% while preserving
        // world interaction bounds and native attack range.
        const float visualScale = 1.12f;
        var rootScale = prefab.transform.localScale;
        prefab.transform.localScale = new Vector3(rootScale.x * visualScale, rootScale.y * visualScale, rootScale.z);
        foreach (var collider in prefab.GetComponents<BoxCollider2D>())
        {
            collider.size /= visualScale;
            collider.offset /= visualScale;
        }
        var previewScale = preview.transform.localScale;
        preview.transform.localScale = new Vector3(previewScale.x * visualScale, previewScale.y * visualScale, previewScale.z);
        prefab.tag = "Plant";
        preview.tag = "Preview";
        int sword = (int)PlantType.Swordshroom, ice = (int)PlantType.IceShroom;
        NativePlantRegistration.Register(Id, prefab, preview,
            new() { (ice, sword), (sword, ice) }, 1.5f, 0f, 40, 300, 30f, 175, "Swordshroom");
        registered = true;
    }

    internal static void OnGameInit()
    {
        if (!registered) return;
        CoreEnums.baiscPlants?.Remove(Kind);
        TypeData.SpecialCardPlants?.Remove(Kind);
        RefreshStats();
    }

    private static void RefreshStats()
    {
        if (!registered || !CustomCore.CustomPlants.TryGetValue(Kind, out var custom)) return;
        var stock = PlantDataManager.GetPlantData(PlantType.Swordshroom);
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
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void InitStats() => RefreshStats();

    [HarmonyPatch(typeof(Swordshroom), "Start")]
    [HarmonyPrefix]
    private static void PrepareSword(Swordshroom __instance)
    {
        if (__instance.thePlantType != Kind) return;
        var prefabs = GameAPP.resourcesManager?.plantPrefabs;
        var donor = prefabs != null && prefabs.ContainsKey(PlantType.Swordshroom)
            ? prefabs[PlantType.Swordshroom] : null;
        var controller = donor?.GetComponentInChildren<Animator>(true)?.runtimeAnimatorController;
        V11PlantsBootstrap.ApplyLocalAnimationController(__instance.gameObject, Label, controller);
        __instance.anim = __instance.GetComponentInChildren<Animator>(true);
        if (__instance.axis == null)
            __instance.axis = __instance.transform.Find("Shadow") ?? __instance.transform;
        if (__instance.zombieLayer.value == 0)
            __instance.zombieLayer = LayerMask.GetMask("Zombie");
        var stock = donor?.GetComponent<Plant>();
        if (stock != null) __instance.plantTag = stock.plantTag;

        // Sword-shroom's native p1/p2 fields back the actual attack VFX.
        // Authored copies can have missing material/sprite refs after export.
        bool bindings = NativeParticleBindings.Restore(__instance.gameObject,
            PlantType.Swordshroom, "Fume", "Fume2");
        foreach (var group in __instance.GetComponentsInChildren<SortingGroup>(true))
        {
            if (group == null) continue;
            if (group.name == "Fume") __instance.p1 = group;
            else if (group.name == "Fume2") __instance.p2 = group;
        }
        if (bindings)
            foreach (var renderer in __instance.GetComponentsInChildren<ParticleSystemRenderer>(true))
                if (renderer != null && (renderer.name == "Fume" || renderer.name == "Fume2"))
                    renderer.enabled = true;
        Plugin.Logger.LogInfo($"[{Label}] Sword native VFX: restored={bindings}; p1={__instance.p1 != null}, p2={__instance.p2 != null}");
    }

    // Both authored Fume emitters use a constant green start color and a
    // separate native white/alpha lifetime gradient. Change only the
    // per-instance start color; preserve lifetime fade and all VFX timing,
    // and never touch the shared material restored from Sword-shroom.
    [HarmonyPatch(typeof(Swordshroom), "Start")]
    [HarmonyPostfix]
    private static void TintSwordSmoke(Swordshroom __instance)
    {
        if (__instance.thePlantType != Kind) return;
        foreach (var system in __instance.GetComponentsInChildren<ParticleSystem>(true))
        {
            if (system == null || (system.name != "Fume" && system.name != "Fume2")) continue;
            var main = system.main;
            var authored = main.startColor;
            if (authored.m_Mode != ParticleSystemGradientMode.Color) continue;
            var color = authored.m_ColorMax;
            float low = Mathf.Min(color.r, Mathf.Min(color.g, color.b));
            float high = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(low, Mathf.Lerp(low, high, 0.45f), high, color.a));
        }
    }
    [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.CheckMix))]
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void AfterCheckMix(Plant __result, PlantType theUsedType) => Queue(theUsedType, __result);

    [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.MixEvent))]
    [HarmonyPostfix]
    private static void AfterMixEvent(PlantType __0, Plant __1) => Queue(__0, __1);

    private static void Queue(PlantType ingredient, Plant plant)
    {
        if (plant == null || plant.thePlantType != Kind ||
            (ingredient != PlantType.Swordshroom && ingredient != PlantType.IceShroom)) return;
        var state = State(plant);
        if (state.Queued || state.Triggered) return;
        state.Queued = true;
        state.PendingFreeze = true;
    }

    [HarmonyPatch(typeof(Shooter), nameof(Shooter.Tick))]
    [HarmonyPostfix]
    private static void AnimateFusion(Shooter __instance)
    {
        if (__instance.thePlantType != Kind || __instance.anim == null) return;
        var state = State(__instance);
        if (!state.Queued || state.Triggered) return;
        var animator = __instance.anim;
        int attack2 = Animator.StringToHash("Base Layer.attack2");
        if (!animator.HasState(0, attack2)) return;
        state.Queued = false;
        state.Triggered = true;
        animator.ResetTrigger("shoot");
        animator.ResetTrigger("shoot2");
        animator.Play(attack2, 0, 0f);
    }

    // Bracket actual native attacks, not search or animation-only events.
    // If both native hit routines visit a target, apply the status once.
    [HarmonyPatch(typeof(Swordshroom), nameof(Swordshroom.Shoot1))]
    [HarmonyPrefix]
    private static void BeginRegular(Swordshroom __instance) => BeginAttack(__instance);

    [HarmonyPatch(typeof(Swordshroom), nameof(Swordshroom.Shoot2))]
    [HarmonyPrefix]
    private static void BeginSpecial(Swordshroom __instance) => BeginAttack(__instance);

    private static void BeginAttack(Swordshroom plant)
    {
        if (plant.thePlantType != Kind) return;
        var state = State(plant);
        if (state.AttackDepth++ != 0) return;
        state.Seen.Clear();
        state.Hit = false;
    }

    [HarmonyPatch(typeof(Swordshroom), nameof(Swordshroom.Shoot1))]
    [HarmonyPostfix]
    private static void EndRegular(Swordshroom __instance) => EndAttack(__instance);

    [HarmonyPatch(typeof(Swordshroom), nameof(Swordshroom.Shoot2))]
    [HarmonyPostfix]
    private static void EndSpecial(Swordshroom __instance) => EndAttack(__instance);

    private static void EndAttack(Swordshroom plant)
    {
        if (plant.thePlantType != Kind) return;
        var state = State(plant);
        if (state.AttackDepth <= 0 || --state.AttackDepth != 0) return;
        if (state.Hit) state.PendingFreeze = false;
    }

    [HarmonyPatch(typeof(Swordshroom), nameof(Swordshroom.AttackZombie))]
    [HarmonyPostfix]
    private static void RegularHit(Swordshroom __instance, Zombie __0) => ApplyHit(__instance, __0);

    [HarmonyPatch(typeof(Swordshroom), nameof(Swordshroom.BigAttackZombie))]
    [HarmonyPostfix]
    private static void SpecialHit(Swordshroom __instance, Zombie __0) => ApplyHit(__instance, __0);

    private static void ApplyHit(Swordshroom plant, Zombie zombie)
    {
        if (plant.thePlantType != Kind || zombie == null || !zombie.Alive) return;
        var state = State(plant);
        if (state.AttackDepth > 0 && !state.Seen.Add(zombie.GetInstanceID())) return;
        Chill(zombie);
        if (!state.PendingFreeze) return;
        NativeFlashpointEffects.Freeze(zombie, FreezeDuration);
        state.Hit = true;
        if (state.AttackDepth == 0) state.PendingFreeze = false;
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

