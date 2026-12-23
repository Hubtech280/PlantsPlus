using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Plants;

internal static class SnowyNutBootstrap
{
    internal const string Name = "Snowy-nut";
    internal const int SunCost = 50;
    internal const int Toughness = 4000;
    internal const float Recharge = 30f;
    private static PlantType Kind => (PlantType)SnowyNut.ID;
    private static bool registered;

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void OnStart()
    {
        if (registered) return;
        if (Enum.IsDefined(typeof(PlantType), SnowyNut.ID) || CustomCore.CustomPlantTypes.Contains(Kind))
            throw new InvalidOperationException("Snowy-nut ID collision.");
        var bundle = CustomCore.GetAssetBundle(typeof(SnowyNutBootstrap).Assembly,
            "PlantsPlus.Resources.AssetBundles.snowy_nut");
        var model = bundle?.GetAsset<GameObject>("WallNutPrefab");
        var preview = bundle?.GetAsset<GameObject>("WallNutPreview");
        if (bundle == null || model == null || preview == null)
            throw new InvalidOperationException("Snowy-nut's authored model/preview are missing.");
        CorrectArtworkScale(model, preview);
        model.tag = "Plant";
        preview.tag = "Preview";
        V11PlantsBootstrap.IsolateAnimationClips(bundle, model, Name, "idle", "healing");
        int lotus = (int)PlantType.IceLotus, nut = (int)PlantType.WallNut;
        NativePlantRegistration.Register(SnowyNut.ID, model, preview,
            new() { (lotus, nut), (nut, lotus) }, 0f, 0f, 0, Toughness, Recharge, SunCost,
            "WallNut", Il2CppType.Of<SnowyNut>());
        if (!CustomCore.TypeMgrExtra.IsNut.Contains(Kind)) CustomCore.TypeMgrExtra.IsNut.Add(Kind);
        registered = true;
    }

    // Measured at alpha >= 16 on the actual native Wallnut_body sprite and
    // Aurora's unmodified Snowy-nut Sprites_4: 118415 / 79471 visible pixels.
    // Matching area (rather than stretching a short, wide plant to WallNut's
    // dimensions) gives 1.2206721x uniform art scale. Its root, native collider,
    // Shadow/axis, animator paths, damage state and hitbox remain untouched.
    internal const float ArtworkScale = 1.2206721f;
    private const float PreviewScale = 0.3673749f; // native preview .3 * sqrt(119175 / 79471)

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void CorrectArtworkScale(GameObject model, GameObject preview)
    {
        string[] paths = { "Wallnut_body", "Wallnut_cracked1", "Wallnut_cracked2",
                           "Wallnut_body/blink1", "Wallnut_body/blink2" };
        int[] widths = { 360, 360, 363, 171, 174 };
        int[] heights = { 326, 325, 322, 90, 92 };
        var renderers = new SpriteRenderer[paths.Length];
        var replacements = new Sprite[paths.Length];

        // The bundle has no atlas dependencies, and the original authoring
        // sheet has no packing tag. Validate the runtime rect before creating
        // each replacement; never alter a shared Sprite asset or texture.
        for (int i = 0; i < paths.Length; i++)
        {
            var renderer = model.transform.Find(paths[i])?.GetComponent<SpriteRenderer>();
            var original = renderer?.sprite;
            if (renderer == null || original == null || original.texture == null || original.packed ||
                !original.name.StartsWith("Snowy-nut Sprites_", StringComparison.Ordinal))
                throw new InvalidOperationException("Snowy-nut unexpected packed/missing art: " + paths[i]);
            var rect = original.rect;
            if (Mathf.Abs(rect.width - widths[i]) > .01f || Mathf.Abs(rect.height - heights[i]) > .01f ||
                rect.xMin < 0f || rect.yMin < 0f || rect.xMax > original.texture.width || rect.yMax > original.texture.height ||
                Mathf.Abs(original.pixelsPerUnit - 100f) > .01f)
                throw new InvalidOperationException("Snowy-nut runtime art dimensions changed: " + paths[i]);
            var textureRect = original.textureRect;
            var normalizedPivot = new Vector2(original.pivot.x / rect.width, original.pivot.y / rect.height);
            var replacement = Sprite.Create(original.texture, rect, normalizedPivot, original.pixelsPerUnit / ArtworkScale);
            if (replacement == null || replacement.texture != original.texture ||
                Mathf.Abs(replacement.rect.width - rect.width) > .01f ||
                Mathf.Abs(replacement.rect.height - rect.height) > .01f ||
                Mathf.Abs(replacement.pivot.x - original.pivot.x) > .01f ||
                Mathf.Abs(replacement.pivot.y - original.pivot.y) > .01f ||
                Mathf.Abs(replacement.bounds.size.y / original.bounds.size.y - ArtworkScale) > .005f)
                throw new InvalidOperationException("Snowy-nut replacement geometry mismatch: " + paths[i]);
            replacement.name = original.name;
            renderers[i] = renderer;
            replacements[i] = replacement;
            Plugin.Logger.LogInfo($"[Snowy-nut] {paths[i]}: rect={rect}, textureRect={textureRect}, PPU={original.pixelsPerUnit:F3}->{replacement.pixelsPerUnit:F3}, bounds={original.bounds.size}->{replacement.bounds.size}");
        }
        // Both authored clips only animate transforms/activation, not sprite
        // references. Native WallNut.ReplaceSprite likewise enables/disables
        // its three separate children, so damage states preserve these sprites.
        for (int i = 0; i < paths.Length; i++)
        {
            renderers[i].sprite = replacements[i];
            if (i < 3) continue;
            // Blink overlays are children of the body: scale their original
            // offsets as well as sprite PPU so eyes stay registered with it.
            var offset = renderers[i].transform.localPosition;
            offset.x *= ArtworkScale;
            offset.y *= ArtworkScale;
            renderers[i].transform.localPosition = offset;
        }
        var previewSize = preview.transform.localScale;
        preview.transform.localScale = new Vector3(PreviewScale, PreviewScale, previewSize.z);
        Plugin.Logger.LogInfo($"[Snowy-nut] Uniform art correction {ArtworkScale:F6}; preview {previewSize.x:F5}->{PreviewScale:F5}; native root/collider/axis unchanged.");
    }
    internal static void OnGameInit()
    {
        if (!registered) return;
        CopyDonorStats();
    }

    private static void CopyDonorStats()
    {
        var native = PlantDataManager.GetPlantData(PlantType.WallNut);
        if (native == null) return;
        if (CustomCore.CustomPlants.TryGetValue(Kind, out var custom) && custom.PlantData != null)
        {
            Copy(native, custom.PlantData);
            CustomCore.CustomPlants[Kind] = custom;
        }
        var live = PlantDataManager.PlantData_Modified;
        if (live != null && live.ContainsKey(Kind)) Copy(native, live[Kind]);
    }

    private static void Copy(PlantDataManager.PlantData from, PlantDataManager.PlantData to)
    {
        to.maxHealth = from.maxHealth;
        to.attackDamage = from.attackDamage;
        to.attackInterval = from.attackInterval;
        to.produceInterval = from.produceInterval;
        to.cd = from.cd;
        to.cost = from.cost;
    }

    [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
    private static class Stats
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix()
        {
            if (registered) CopyDonorStats();
        }
    }

    internal static bool IsSnowy(Plant? plant) => plant != null && (int)plant.thePlantType == SnowyNut.ID;

    [HarmonyPatch(typeof(Plant), nameof(Plant.Start))]
    private static class NativeStart
    {
        [HarmonyPrefix]
        private static void Prefix(Plant __instance)
        {
            if (!IsSnowy(__instance)) return;
            ConfigureNative(__instance);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ConfigureNative(Plant plant)
    {
        plant.anim = V11PlantsBootstrap.ApplyExactLocalAnimationController(plant.gameObject, Name)
            ?? plant.GetComponentInChildren<Animator>(true);
        if (plant.axis == null) plant.axis = plant.transform.Find("Shadow") ?? plant.transform;
        var prefabs = GameAPP.resourcesManager?.plantPrefabs;
        if (prefabs == null || !prefabs.ContainsKey(PlantType.WallNut)) return;
        var stock = prefabs[PlantType.WallNut].GetComponent<Plant>();
        if (stock == null) return;
        plant.plantTag = stock.plantTag;
        plant.zombieLayer = stock.zombieLayer;
        plant.bulletLayer = stock.bulletLayer;
    }

    // EatEffect is the native normal-eating callback. Observe it inside the
    // real AttackPlant transaction, then count only if that attack actually
    // removed health. This excludes explosions, projectiles, blocked bites and
    // lethal attacks; it also avoids counting TakeDamage and EatEffect twice.
    private sealed class BiteScope
    {
        internal readonly Zombie Zombie;
        internal readonly Plant Plant;
        internal readonly int Health;
        internal readonly BiteScope? Previous;
        internal bool Ate;
        internal BiteScope(Zombie zombie, Plant plant, BiteScope? previous)
        { Zombie = zombie; Plant = plant; Health = plant.thePlantHealth; Previous = previous; }
    }

    [ThreadStatic] private static BiteScope? activeBite;

    [HarmonyPatch(typeof(Zombie), "AttackPlant", new Type[] { typeof(Plant) })]
    private static class Attack
    {
        [HarmonyPrefix]
        private static void Prefix(Zombie __instance, Plant __0, out BiteScope? __state)
        {
            __state = null;
            if (!IsSnowy(__0) || __0.dying || __instance == null || !__instance.Alive ||
                __instance.isMindControlled || __instance.isPreview || GameAPP.theGameStatus != GameStatus.InGame)
                return;
            __state = new BiteScope(__instance, __0, activeBite);
            activeBite = __state;
        }

        [HarmonyPostfix]
        private static void Postfix(BiteScope? __state)
        {
            if (__state == null) return;
            activeBite = __state.Previous;
            var plant = __state.Plant;
            if (!__state.Ate || !IsSnowy(plant) || plant.dying || plant.thePlantHealth <= 0 ||
                plant.thePlantHealth >= __state.Health) return;
            ReceiveBite(plant);
        }

        [HarmonyFinalizer]
        private static Exception? Finalizer(Exception? __exception, BiteScope? __state)
        {
            if (__state != null && ReferenceEquals(activeBite, __state)) activeBite = __state.Previous;
            return __exception;
        }
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.EatEffect))]
    private static class Eating
    {
        [HarmonyPrefix]
        private static void Prefix(Zombie __instance, Plant __0)
        {
            if (__instance == null || __0 == null) return;
            for (var scope = activeBite; scope != null; scope = scope.Previous)
                if (scope.Zombie.Pointer == __instance.Pointer && scope.Plant.Pointer == __0.Pointer)
                { scope.Ate = true; break; }
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ReceiveBite(Plant plant)
    {
        if (!SuperaquaShroom.IsLiveBoardPlant(plant)) return;
        var behaviour = plant.GetComponent<SnowyNut>();
        if (behaviour != null) behaviour.ReceiveBite(plant);
    }
}

public sealed class SnowyNut : MonoBehaviour
{
    public const int ID = 788;
    internal const int MaxCharges = 5;
    // Same per-target recovery as the existing Lotus Pumpkin mechanic. Never
    // exceed the recipient's own max HP or resurrect a removed/dead plant.
    internal const int HealAmount = 600;
    private Plant? plant;
    private Animator? animator;
    private HealthSlider? registeredSlider;
    private int displayedCharge = -1;
    private bool healing;
    private float healingElapsed;
    private static readonly int HealingState = Animator.StringToHash("Base Layer.healing");
    private static readonly int IdleState = Animator.StringToHash("Base Layer.idle");

    public SnowyNut(IntPtr pointer) : base(pointer) { }

    public void Start()
    {
        plant = GetComponent<Plant>();
        animator = V11PlantsBootstrap.ApplyExactLocalAnimationController(gameObject, SnowyNutBootstrap.Name)
            ?? GetComponentInChildren<Animator>(true);
        if (plant != null)
        {
            plant.anim = animator;
            plant.attributeCount = Mathf.Clamp(plant.attributeCount, 0, MaxCharges - 1);
        }
    }

    public void OnDisable()
    {
        registeredSlider = null;
        displayedCharge = -1;
        healing = false;
        healingElapsed = 0f;
    }

    public void LateUpdate()
    {
        if (plant == null || !SnowyNutBootstrap.IsSnowy(plant) || plant.dying) return;
        if (plant.healthSlider != null && registeredSlider != plant.healthSlider)
        {
            if (plant.RegisterText(new Color(0.55f, 0.9f, 1f), new Func<string>(ChargeText)) != null)
            {
                registeredSlider = plant.healthSlider;
                displayedCharge = -1;
            }
        }
        if (registeredSlider != null && displayedCharge != plant.attributeCount)
        {
            displayedCharge = plant.attributeCount;
            registeredSlider.UpdateText();
        }
        if (!healing || animator == null) return;
        healingElapsed += Time.deltaTime;
        var state = animator.GetCurrentAnimatorStateInfo(0);
        // The authored healing clip loops and has no transition out. Run one
        // complete second (one cycle), then return to the original idle state.
        if (state.IsName("Base Layer.healing") && state.normalizedTime < 1f && healingElapsed < 1.5f)
            return;
        if (healingElapsed < 0.05f) return;
        healing = false;
        if (animator.HasState(0, IdleState)) animator.Play(IdleState, 0, 0f);
    }

    private string ChargeText() => $"{(plant == null ? 0 : plant.attributeCount)}/{MaxCharges}";

    internal void ReceiveBite(Plant source)
    {
        if (!SnowyNutBootstrap.IsSnowy(source) || source.dying || source.thePlantHealth <= 0) return;
        int next = Mathf.Clamp(source.attributeCount, 0, MaxCharges - 1) + 1;
        source.attributeCount = next;
        if (next == MaxCharges)
        {
            source.attributeCount = 0;
            HealNearby(source);
            StartHealingAnimation();
        }
        source.UpdateText();
    }

    private void StartHealingAnimation()
    {
        if (animator == null || !animator.HasState(0, HealingState)) return;
        healingElapsed = 0f;
        healing = true;
        animator.Play(HealingState, 0, 0f);
    }

    private static void HealNearby(Plant source)
    {
        var seen = new HashSet<IntPtr>();
        Heal(source, seen);
        var nearby = Lawnf.Get3x3Plants(source.thePlantColumn, source.thePlantRow);
        if (nearby == null) return;
        for (int i = 0; i < nearby.Count; i++)
        {
            var target = nearby[i];
            if (target == null || Mathf.Abs(target.thePlantColumn - source.thePlantColumn) > 1 ||
                Mathf.Abs(target.thePlantRow - source.thePlantRow) > 1) continue;
            Heal(target, seen);
        }
    }

    private static void Heal(Plant target, HashSet<IntPtr> seen)
    {
        if (target == null || target.dying || target.thePlantHealth <= 0 ||
            !target.gameObject.activeInHierarchy || !seen.Add(target.Pointer)) return;
        int amount = Mathf.Min(HealAmount, target.thePlantMaxHealth - target.thePlantHealth);
        if (amount > 0) target.Recover(amount, DamageType.Normal, true, false);
    }
}
