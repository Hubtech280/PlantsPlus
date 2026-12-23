using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using PlantsPlus.Core;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace PlantsPlus.Plants;

internal static class BarricadeShroomBootstrap
{
    internal const int Id = 72102;
    internal const int Toughness = 500;
    internal const int Damage = 20;
    internal const float AttackInterval = 1.5f;
    internal static PlantType Kind => (PlantType)Id;
    internal static bool Registered { get; private set; }

    internal static void OnStart()
    {
        if (CustomCore.CustomPlants.ContainsKey(Kind) || Enum.IsDefined(typeof(PlantType), Kind))
            throw new InvalidOperationException("Barricade ID already in use.");
        var bundle = CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(),
            "PlantsPlus.Resources.AssetBundles.barricade_shroom");
        var prefab = bundle?.GetAsset<GameObject>("ShieldshroomPrefab");
        var preview = bundle?.GetAsset<GameObject>("ShieldshroomPreview");
        if (prefab == null || preview == null)
            throw new InvalidOperationException("Barricade prefab/preview absent.");
        var animator = prefab.GetComponentInChildren<Animator>(true);
        if (animator == null || animator.runtimeAnimatorController == null ||
            !HasShieldEvent(animator))
            throw new InvalidOperationException("Barricade shield/AnimShield event absent.");
        prefab.transform.localPosition = Vector3.zero;
        CustomCore.RegisterCustomPlant<Shieldshroom, BarricadeShroom>(Id, prefab,
            preview, new List<(int, int)>
            {
                ((int)PlantType.Shieldshroom, (int)PlantType.DoomShroom),
                ((int)PlantType.DoomShroom, (int)PlantType.Shieldshroom)
            }, AttackInterval, 0f, Damage, Toughness, 7.5f, 150);
        Registered = true;
        var entry = AlmanacContent.ForCurrentLanguage(AlmanacContent.BarricadeShroom);
        CustomCore.AddPlantAlmanacStrings(Kind, entry.Name, entry.Info, entry.Introduce, 150);
        Plugin.Logger.LogInfo("[Barricade-shroom] Prefab, shield event and recipe registered.");
    }

    private static bool HasShieldEvent(Animator animator)
    {
        foreach (var clip in animator.runtimeAnimatorController.animationClips)
            if (clip != null && clip.name == "shield")
                foreach (var ev in clip.events)
                    if (ev.functionName == nameof(Shieldshroom.AnimShield))
                        return true;
        return false;
    }

    internal static void OnGameInit()
    {
        if (!Registered)
            return;
        CoreEnums.baiscPlants?.Remove(Kind);
        TypeData.SpecialCardPlants?.Remove(Kind);
    }

    [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.CheckMix))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    private static void AfterCheckMix(Plant __result, PlantType theUsedType) =>
        QueueFusion(theUsedType, __result);

    [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.MixEvent))]
    [HarmonyPostfix]
    private static void AfterMixEvent(PlantType __0, Plant __1) => QueueFusion(__0, __1);

    private static void QueueFusion(PlantType ingredient, Plant result)
    {
        if (result != null && result.thePlantType == Kind &&
            (ingredient == PlantType.Shieldshroom || ingredient == PlantType.DoomShroom))
            result.GetComponent<BarricadeShroom>()?.QueueFusion();
    }

    [HarmonyPatch(typeof(Shieldshroom), nameof(Shieldshroom.AnimShield))]
    [HarmonyPrefix]
    private static void ShieldImpact(Shieldshroom __instance, out BarricadeShroom? __state)
    {
        // Capture the target before the native bash can push it out of range.
        __state = __instance.thePlantType == Kind
            ? __instance.GetComponent<BarricadeShroom>()
            : null;
        __state?.BeforeShieldImpact(__instance);
    }

    [HarmonyPatch(typeof(Shieldshroom), nameof(Shieldshroom.AnimShield))]
    [HarmonyPostfix]
    private static void AfterShieldImpact(Shieldshroom __instance, BarricadeShroom? __state) =>
        __state?.AfterShieldImpact(__instance);

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.TakeDamage), new[]
    {
        typeof(int), typeof(IDamageMaker), typeof(DamageType), typeof(PlantType), typeof(bool)
    })]
    [HarmonyPostfix]
    private static void IrradiateHit(Zombie __instance, int __0, IDamageMaker __1)
    {
        if (__0 <= 0 || !__instance.Alive || __1 == null)
            return;
        // Shield-shroom's regular bash is direct; recognize native bullet provenance
        // too without changing the project's global damage or projectile tables.
        Plant? attacker = null;
        if (__1.IsPlant(out var plant))
            attacker = plant;
        else if (__1.IsBullet(out var bullet) && bullet != null)
            attacker = bullet.from;
        if (attacker == null || attacker.thePlantType != Kind ||
            attacker.GetComponent<BarricadeShroom>()?.InFusionShield == true)
            return;
        EffectManager.SetEffect(__instance, EffectType.Ember);
    }
}

public sealed class BarricadeShroom : MonoBehaviour
{
    private static readonly int ShieldState = Animator.StringToHash("Base Layer.shield");
    private Shieldshroom? shield;
    private Animator? animator;
    private bool pending, played, exploded, queuedImpact, sawAnimation;
    private int impactRow;
    private float impactX;

    public BarricadeShroom(IntPtr p) : base(p) { }

    internal bool InFusionShield { get; private set; }

    public void Start()
    {
        shield = GetComponent<Shieldshroom>();
        animator = GetComponentInChildren<Animator>(true);
    }

    public void LateUpdate()
    {
        if (pending)
        {
            shield ??= GetComponent<Shieldshroom>();
            animator ??= GetComponentInChildren<Animator>(true);
            if (shield == null || animator == null || Board.Instance == null)
                return;
            pending = false;
            played = true;
            InFusionShield = true;
            animator.ResetTrigger("shoot");
            animator.Play(ShieldState, 0, 0f);
            return;
        }
        if (!InFusionShield || animator == null)
            return;
        bool inShield = animator.GetCurrentAnimatorStateInfo(0).fullPathHash == ShieldState;
        if (inShield)
            sawAnimation = true;
        else if (sawAnimation || exploded)
            InFusionShield = false;
    }

    internal void QueueFusion()
    {
        if (!played)
            pending = true;
    }

    internal void BeforeShieldImpact(Shieldshroom source)
    {
        if (!InFusionShield || exploded)
            return;
        var target = source.SearchZombie()?.GetComponent<Zombie>();
        impactRow = target != null && target.Alive ? target.theZombieRow : source.thePlantRow;
        impactX = target != null && target.Alive ? target.transform.position.x : source.transform.position.x;
        queuedImpact = true;
    }

    internal void AfterShieldImpact(Shieldshroom source)
    {
        if (!queuedImpact || exploded)
            return;
        queuedImpact = false;
        exploded = true;
        var board = Board.Instance;
        if (board == null || board.boardAction == null)
            return;
        board.boardAction.SetDoom(Lawnf.GetColumnFromX(impactX), impactRow, false,
            new Vector2(impactX, Lawnf.GetBoxYFromRow(impactRow)),
            DoomFusionRules.Damage, null, true, BarricadeShroomBootstrap.Kind);
        Plugin.Logger.LogInfo($"[Barricade-shroom] Fusion shield exploded once at row {impactRow}, x={impactX:F2}.");
    }
}

