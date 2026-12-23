using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime.Attributes;
using PlantsPlus.Core;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace PlantsPlus.Plants;

internal static class PeaMeleeShroomsBootstrap
{
    internal const int PleadId = 7783, SpareId = 7784;
    internal static PlantType PleadKind => (PlantType)PleadId;
    internal static PlantType SpareKind => (PlantType)SpareId;
    private static bool pleadRegistered, spareRegistered;

    internal static void OnStart()
    {
        try { RegisterPlead(); }
        catch (Exception ex) { Plugin.Logger.LogError("[Plead-shroom] " + ex); }
        try { RegisterSpare(); }
        catch (Exception ex) { Plugin.Logger.LogError("[Spare-shroom] " + ex); }
    }

    private static void RegisterPlead()
    {
        var (prefab, preview) = Load(PleadKind, "plead_shroom", "ShieldshroomPrefab", "ShieldshroomPreview", "shield", nameof(Shieldshroom.AnimShield));
        CustomCore.RegisterCustomPlant<Shieldshroom, PeaMeleeShroom>(PleadId, prefab, preview,
            Recipes(PlantType.Shieldshroom), 1.5f, 0f, 20, 500, 7.5f, 150);
        pleadRegistered = true;
    }

    private static void RegisterSpare()
    {
        var (prefab, preview) = Load(SpareKind, "spare_shroom", "SwordshroomPrefab", "SwordshroomPreview", "attack2", nameof(Swordshroom.Shoot2));
        CustomCore.RegisterCustomPlant<Swordshroom, PeaMeleeShroom>(SpareId, prefab, preview,
            Recipes(PlantType.Swordshroom), 1.5f, 0f, 40, 300, 30f, 175);
        spareRegistered = true;
    }

    private static List<(int, int)> Recipes(PlantType melee) =>
        new() { ((int)melee, (int)PlantType.Peashooter), ((int)PlantType.Peashooter, (int)melee) };

    private static (GameObject, GameObject) Load(PlantType id, string resource, string prefabName,
        string previewName, string clipName, string animationEvent)
    {
        if (Enum.IsDefined(typeof(PlantType), id) || CustomCore.CustomPlants.ContainsKey(id))
            throw new InvalidOperationException($"Plant ID {id} is occupied.");
        var bundle = CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(), "PlantsPlus.Resources.AssetBundles." + resource);
        var prefab = bundle?.GetAsset<GameObject>(prefabName);
        var preview = bundle?.GetAsset<GameObject>(previewName);
        if (prefab == null || preview == null)
            throw new InvalidOperationException($"{prefabName}/{previewName} absent from {resource}.");
        var controller = prefab.GetComponentInChildren<Animator>(true)?.runtimeAnimatorController;
        if (controller != null)
            foreach (var clip in controller.animationClips)
                if (clip != null && clip.name == clipName)
                    foreach (var ev in clip.events)
                        if (ev.functionName == animationEvent)
                        {
                            prefab.transform.localPosition = Vector3.zero;
                            return (prefab, preview);
                        }
        throw new InvalidOperationException($"Missing {clipName}/{animationEvent} in {resource}.");
    }

    internal static void OnGameInit()
    {
        foreach (var kind in new[] { PleadKind, SpareKind })
        {
            if (kind == PleadKind ? !pleadRegistered : !spareRegistered) continue;
            CoreEnums.baiscPlants?.Remove(kind);
            TypeData.SpecialCardPlants?.Remove(kind);
        }
        RefreshNativeStats();
    }

    [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
    [HarmonyPostfix]
    private static void RefreshNativeStats()
    {
        if (pleadRegistered) CopyNative(PleadKind, PlantType.Shieldshroom);
        if (spareRegistered) CopyNative(SpareKind, PlantType.Swordshroom);
    }

    private static void CopyNative(PlantType kind, PlantType donor)
    {
        var src = PlantDataManager.GetPlantData(donor);
        if (src == null || !CustomCore.CustomPlants.ContainsKey(kind)) return;
        var custom = CustomCore.CustomPlants[kind];
        var dst = custom.PlantData;
        if (dst == null) return;
        dst.attackInterval = src.attackInterval;
        dst.attackDamage = src.attackDamage;
        dst.maxHealth = src.maxHealth;
        dst.cost = src.cost;
        dst.cd = src.cd;
        CustomCore.CustomPlants[kind] = custom;
    }

    private static PeaMeleeShroom? Mechanics(Plant p) =>
        p != null && (p.thePlantType == PleadKind || p.thePlantType == SpareKind)
            ? p.GetComponent<PeaMeleeShroom>() : null;

    [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.CheckMix))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    private static void AfterCheckMix(Plant __result, PlantType theUsedType) => Queue(theUsedType, __result);

    [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.MixEvent))]
    [HarmonyPostfix]
    private static void AfterMixEvent(PlantType __0, Plant __1) => Queue(__0, __1);

    private static void Queue(PlantType ingredient, Plant result)
    {
        if (ingredient == PlantType.Peashooter || ingredient == PlantType.Swordshroom || ingredient == PlantType.Shieldshroom)
            Mechanics(result)?.QueueFusion();
    }

    [HarmonyPatch(typeof(Shieldshroom), nameof(Shieldshroom.AnimShield))]
    [HarmonyPostfix]
    private static void ShieldFusionImpact(Shieldshroom __instance) => Mechanics(__instance)?.FusionImpact();

    [HarmonyPatch(typeof(Swordshroom), nameof(Swordshroom.Shoot2))]
    [HarmonyPostfix]
    private static void SwordFusionImpact(Swordshroom __instance) => Mechanics(__instance)?.FusionImpact();

    [HarmonyPatch(typeof(Shieldshroom), nameof(Shieldshroom.Shoot1))]
    [HarmonyPostfix]
    private static void PleadAttack(Shieldshroom __instance) => Mechanics(__instance)?.NormalImpact();

    [HarmonyPatch(typeof(Swordshroom), nameof(Swordshroom.Shoot1))]
    [HarmonyPostfix]
    private static void SpareAttack(Swordshroom __instance) => Mechanics(__instance)?.NormalImpact();

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.TakeDamage), new[]
    {
        typeof(int), typeof(IDamageMaker), typeof(DamageType), typeof(PlantType), typeof(bool)
    })]
    [HarmonyPrefix]
    private static void BeforeDamage(Zombie __instance, int __0, IDamageMaker __1, out PeaMeleeShroom? __state)
    {
        __state = null;
        if (__0 <= 0 || !__instance.Alive || __instance.isMindControlled || __1 == null) return;
        if (__1.IsPlant(out var p))
            __state = Mechanics(p);
        else if (__1.IsBullet(out var b) && b != null && b.from != null && b.fromType == b.from.thePlantType)
            __state = Mechanics(b.from);
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.TakeDamage), new[]
    {
        typeof(int), typeof(IDamageMaker), typeof(DamageType), typeof(PlantType), typeof(bool)
    })]
    [HarmonyPostfix]
    private static void AfterDamage(Zombie __instance, PeaMeleeShroom? __state)
    {
        if (!__instance.Alive) __state?.RecordKill(__instance);
    }
}

public sealed class PeaMeleeShroom : MonoBehaviour
{
    private Plant? owner;
    private Animator? animator;
    private bool spareParticlesReady;
    private bool pendingFusion, fusionStarted, fusionActive, fusionFired, sawFusionState;
    private int kills, lastDeathFrame = -1;
    private float expectedStart;
    private HashSet<int>? dead;
    private Queue<float>? shots;
    public PeaMeleeShroom(IntPtr ptr) : base(ptr) { }
    private bool Spare => owner != null && owner.thePlantType == PeaMeleeShroomsBootstrap.SpareKind;
    private int State => Animator.StringToHash(Spare ? "Base Layer.attack2" : "Base Layer.shield");

    public void Start()
    {
        owner = GetComponent<Plant>();
        animator = GetComponentInChildren<Animator>(true);
        if (owner == null || Board.Instance == null) return;

        // Restore only the external sprite/material bindings missing from the
        // authored Spare emitters. Do not copy native emission modules or clips.
        if (Spare) spareParticlesReady = RestoreSpareParticles();

        // Native melee searches from Entity.axis with Entity.zombieLayer.
        // Authored bundles need not serialize either native component field.
        if (owner.axis == null) owner.axis = transform;
        // Native PlantShootUpdate must trigger the same animator the fusion uses.
        if (animator != null) owner.anim = animator;
        if (owner.zombieLayer.value == 0)
        {
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            var donor = Spare ? PlantType.Swordshroom : PlantType.Shieldshroom;
            if (prefabs != null && prefabs.ContainsKey(donor))
            {
                var native = prefabs[donor]?.GetComponent<Plant>();
                if (native != null) owner.zombieLayer = native.zombieLayer;
            }
        }
    }

    public void LateUpdate()
    {
        if (owner == null || Board.Instance == null || owner.thePlantHealth <= 0) return;
        if (Spare && !spareParticlesReady && particleAttempts < 5 && Time.time >= nextParticleRetry)
            spareParticlesReady = RestoreSpareParticles();
        if (pendingFusion && animator != null)
        {
            pendingFusion = false;
            fusionStarted = fusionActive = true;
            expectedStart = Time.time;
            animator.ResetTrigger("shoot");
            if (Spare) animator.ResetTrigger("shoot2");
            animator.Play(State, 0, 0f);
        }
        else if (fusionActive && animator != null)
        {
            var current = animator.GetCurrentAnimatorStateInfo(0);
            if (current.fullPathHash == State)
            {
                sawFusionState = true;
                if (current.normalizedTime >= 1f && fusionFired) fusionActive = false;
            }
            else if (sawFusionState || Time.time > expectedStart + .5f) fusionActive = false;
        }
        if (shots?.Count > 0 && Time.time >= shots.Peek())
        {
            shots.Dequeue();
            Fire();
        }
    }


    private static readonly string[] SpareEmitters = { "Fume", "Fume2" };
    private float nextParticleRetry;
    private byte particleAttempts;

    [HideFromIl2Cpp]
    private bool RestoreSpareParticles()
    {
        particleAttempts++;
        nextParticleRetry = Time.time + .5f;
        var sword = owner?.TryCast<Swordshroom>();
        if (sword == null) return false;
        foreach (var emitter in GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>(true))
        {
            if (emitter == null) continue;
            if (sword.p1 == null && emitter.name == SpareEmitters[0]) sword.p1 = emitter;
            if (sword.p2 == null && emitter.name == SpareEmitters[1]) sword.p2 = emitter;
        }
        return NativeParticleBindings.Restore(gameObject, PlantType.Swordshroom, SpareEmitters);
    }

    internal void QueueFusion()
    {
        if (!fusionStarted) pendingFusion = true;
    }

    internal void FusionImpact()
    {
        if (!fusionActive || fusionFired) return;
        fusionFired = true;
        Volley(PeaMeleeShroomRules.FusionPeas);
    }

    internal void NormalImpact()
    {
        if (!fusionActive && !pendingFusion) Volley(PeaMeleeShroomRules.NormalPeas(Spare, kills));
    }

    private void Volley(int count)
    {
        Fire(playPeaSound: true);
        if (count < 2) return;
        shots ??= new Queue<float>();
        for (int i = 1; i < count; i++) shots.Enqueue(Time.time + i * .085f);
    }

    private void Fire(bool playPeaSound = false)
    {
        if (owner == null || owner.thePlantHealth <= 0 || CreateBullet.Instance == null) return;
        var position = owner.shoot != null ? owner.shoot.position : owner.transform.position;
        var bullet = CreateBullet.Instance.SetBullet(position.x, position.y, owner.thePlantRow,
            BulletType.Bullet_pea, BulletMoveWay.MoveRight, false);
        if (bullet == null) return;
        var pea = PlantDataManager.GetPlantData(PlantType.Peashooter);
        int baseDamage = pea != null ? pea.attackDamage : bullet.Damage;
        bullet.Damage = Spare ? PeaMeleeShroomRules.SpareDamage(baseDamage, kills)
            : PeaMeleeShroomRules.PleadDamage(baseDamage, kills);
        bullet.Team = owner.Team;
        bullet.from = owner;
        bullet.fromType = owner.thePlantType;
        bullet.shootingLevel = owner.shootingLevel;
        // Match native PeaShooter's Throw/Throw2 launch cue once per attack.
        if (playPeaSound) GameAPP.PlaySound(UnityEngine.Random.Range(3, 5), .5f, 1f);
        if (!Spare)
        {
            float speed = PeaMeleeShroomRules.PleadSpeed(kills);
            bullet.normalSpeed *= speed;
            bullet.moveSpeed *= speed;
        }
    }

    [HideFromIl2Cpp]
    internal void RecordKill(Zombie target)
    {
        if (owner == null || owner.thePlantHealth <= 0) return;
        dead ??= new HashSet<int>();
        if (lastDeathFrame != Time.frameCount)
        {
            dead.Clear();
            lastDeathFrame = Time.frameCount;
        }
        // Dead callbacks can be nested; the native damage event for this death
        // must change the streak only once.
        if (!dead.Add(target.GetInstanceID())) return;
        int previous = kills++;
        if (Spare)
        {
            int basis = PlantDataManager.GetPlantData(PlantType.Swordshroom)?.attackDamage ?? owner.attackDamage;
            int delta = PeaMeleeShroomRules.SpareDamage(basis, kills) - PeaMeleeShroomRules.SpareDamage(basis, previous);
            owner.attackDamage = (int)Math.Min(int.MaxValue, (long)owner.attackDamage + delta);
            float oldRate = PeaMeleeShroomRules.SpareAttackRate(previous);
            float newRate = PeaMeleeShroomRules.SpareAttackRate(kills);
            owner.thePlantAttackInterval *= oldRate / newRate;
        }
        else
        {
            var donor = PlantDataManager.GetPlantData(PlantType.Shieldshroom);
            int damageBasis = donor?.attackDamage ?? owner.attackDamage;
            int damageDelta = PeaMeleeShroomRules.PleadDamage(damageBasis, kills) - PeaMeleeShroomRules.PleadDamage(damageBasis, previous);
            owner.attackDamage = Math.Max(0, owner.attackDamage + damageDelta);
            int basis = donor?.maxHealth ?? owner.thePlantMaxHealth;
            int delta = PeaMeleeShroomRules.PleadHealth(basis, kills) - PeaMeleeShroomRules.PleadHealth(basis, previous);
            owner.thePlantMaxHealth = (int)Math.Min(int.MaxValue, (long)owner.thePlantMaxHealth + delta);
            owner.thePlantHealth = (int)Math.Min(owner.thePlantMaxHealth, (long)owner.thePlantHealth + delta);
        }
    }
}

