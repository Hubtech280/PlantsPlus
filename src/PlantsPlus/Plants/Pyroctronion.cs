using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Plants;

public static class Pyroctronion
{
    public const int ID = 797;
    internal const float ExplosionChance = .15f;
    internal static bool RollExplosion(float roll) => roll < ExplosionChance;
}

internal static class PyroctronionBootstrap
{
    private const string Label = "Pyroctronion";
    private static PlantType Kind => (PlantType)Pyroctronion.ID;
    private static bool registered;
    [ThreadStatic] private static bool resolvingFireLine;
    [ThreadStatic] private static Prismflower? currentShot;
    private static IntPtr fireMethod;
    private static int diagnostics;

    internal static void OnStart()
    {
        if (registered) return;
        if (Enum.IsDefined(typeof(PlantType), Pyroctronion.ID))
            throw new InvalidOperationException("Pyroctronion ID collides with native PlantType.");
        var bundle = CustomCore.GetAssetBundle(typeof(PyroctronionBootstrap).Assembly,
            "PlantsPlus.Resources.AssetBundles.pyroctronion");
        var prefab = bundle?.GetAsset<GameObject>("PyroctronionPrefab");
        var preview = bundle?.GetAsset<GameObject>("PyroctronionPreview");
        if (bundle == null || prefab == null || preview == null)
            throw new InvalidOperationException("Pyroctronion authored prefab or preview missing.");
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, Label, "idle", "shoot", "electric");
        prefab.tag = "Plant";
        preview.tag = "Preview";
        int electronion = (int)PlantType.ElectricOnion, jalapeno = (int)PlantType.Jalapeno;
        NativePlantRegistration.Register(Pyroctronion.ID, prefab, preview,
            new() { (electronion, jalapeno), (jalapeno, electronion) },
            1.5f, 0f, 100, 300, 15f, 300, "Prismflower");
        registered = true;
    }

    internal static void OnGameInit() { RefreshStats(); }

    private static void RefreshStats()
    {
        if (!registered || !CustomCore.CustomPlants.TryGetValue(Kind, out var custom)) return;
        if (!CustomCore.TypeMgrExtra.IsFirePlant.Contains(Kind)) CustomCore.TypeMgrExtra.IsFirePlant.Add(Kind);
        var stock = PlantDataManager.GetPlantData(PlantType.ElectricOnion);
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
    private static class NativeStats
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix() => RefreshStats();
    }

    [HarmonyPatch(typeof(Plant), nameof(Plant.Start))]
    private static class Start
    {
        [HarmonyPrefix]
        private static void Prefix(Plant __instance)
        {
            if (__instance.thePlantType != Kind) return;
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            var stock = prefabs != null && prefabs.ContainsKey(PlantType.ElectricOnion)
                ? prefabs[PlantType.ElectricOnion].GetComponent<Prismflower>() : null;
            V11PlantsBootstrap.ApplyNativeShooterControllerWithLocalClips(__instance.gameObject, Label, PlantType.ElectricOnion);
            __instance.anim = __instance.GetComponentInChildren<Animator>(true);
            BindLiveReferences(__instance);
            if (stock != null)
            {
                __instance.plantTag = stock.plantTag;
                if (__instance.bulletLayer.value == 0) __instance.bulletLayer = stock.bulletLayer;
                var prism = __instance.TryCast<Prismflower>();
                if (prism != null) prism.prism = stock.prism;
            }
        }
    }

    // Native ElectricOnionPrefab serializes Plant.shoot to body/Ball0
    // (Transform fileID 4621510681728303). Native-only component attachment
    // does not preserve serialized Plant references from the Unity asset.
    // Rebind to the designer's matching live orb, never the stock prefab's
    // Transform or a substitute position. Board/rb follow sibling hybrids.
    private static void BindLiveReferences(Plant plant)
    {
        if (plant.axis == null) plant.axis = plant.transform;
        if (plant.board == null && Board.Instance != null) plant.board = Board.Instance;
        if (plant.rb == null) plant.rb = plant.GetComponent<Rigidbody2D>();
        if (plant.anim == null) plant.anim = plant.GetComponentInChildren<Animator>(true);
        if (plant.zombieLayer.value == 0) plant.zombieLayer = LayerMask.GetMask("Zombie");
        if (plant.shoot == null)
        {
            var orb = plant.transform.Find("body/Ball0");
            if (orb == null)
            {
                var transforms = plant.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < transforms.Length; ++i)
                    if (transforms[i] != null && transforms[i].name == "Ball0") { orb = transforms[i]; break; }
            }
            if (orb != null)
            {
                plant.shoot = orb;
                Plugin.Logger.LogInfo("[Pyroctronion] Native shoot anchor restored: " + orb.name +
                    " | board=" + (plant.board != null) + " | rb=" + (plant.rb != null) + " | anim=" + (plant.anim != null));
            }
            else if (diagnostics++ < 3) Plugin.Logger.LogWarning("[Pyroctronion] Authored Ball0 shoot anchor missing.");
        }
    }

    [HarmonyPatch(typeof(Prismflower), "SearchZombieUpdate")]
    private static class BindBeforeNativeSearch
    {
        [HarmonyPrefix, HarmonyPriority(Priority.First)]
        private static void Prefix(Prismflower __instance)
        {
            if (__instance.thePlantType == Kind) BindLiveReferences(__instance);
        }
    }
    [HarmonyPatch(typeof(Lawnf), nameof(Lawnf.CheckPlantClass))]
    private static class PlantClass
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix(PlantType thePlantType, ref int __result)
        {
            if (thePlantType == Kind) __result = Lawnf.CheckPlantClass(PlantType.ElectricOnion);
        }
    }

    // Permit the stock network query to decide the true range, eligibility,
    // ordering and count. During that synchronous read-only query only, expose
    // Pyroctronion as the Electronion variant it inherits from. Restore every
    // instance before native damage, animation or resource handling resumes.
    [HarmonyPatch(typeof(Prismflower), "GetOtherPrismflowers")]
    private static class NativeNetwork
    {
        [HarmonyPrefix]
        private static void Prefix(Prismflower __instance, out List<Plant>? __state)
        {
            __state = null;
            if (__instance == null || Board.Instance == null ||
                (__instance.thePlantType != Kind && __instance.thePlantType != PlantType.ElectricOnion)) return;
            var plants = Lawnf.GetAllPlants();
            if (plants == null) return;
            __state = new List<Plant>();
            for (int i = 0; i < plants.Count; ++i)
            {
                var plant = plants[i];
                if (plant == null || plant.thePlantType != Kind) continue;
                __state.Add(plant);
                plant.thePlantType = PlantType.ElectricOnion;
            }
        }
        [HarmonyFinalizer]
        private static Exception? Finalizer(Exception? __exception, List<Plant>? __state)
        {
            if (__state != null)
                foreach (var plant in __state)
                    if (plant != null && plant.thePlantType == PlantType.ElectricOnion) plant.thePlantType = Kind;
            return __exception;
        }
    }

    // This scope is used only if a stock damage call has no IDamageMaker;
    // a known different attacker is never attributed to Pyroctronion.
    [HarmonyPatch(typeof(Prismflower), "AnimShoot")]
    private static class NativeShot
    {
        [HarmonyPrefix]
        private static void Prefix(Prismflower __instance, out Prismflower? __state)
        {
            __state = currentShot;
            if (__instance != null && __instance.thePlantType == Kind) currentShot = __instance;
        }
        [HarmonyFinalizer]
        private static Exception? Finalizer(Exception? __exception, Prismflower? __state)
        { currentShot = __state; return __exception; }
    }

    // Native PrismLine owns one child LineRenderer using Sprites/Default
    // and the original biu (1872x48) texture. Native repeat is 48x48.
    // These two small images are the original sprite pixels with only a
    // yellow-to-red/orange hue transform: dimensions, every alpha sample,
    // edge fade, and the neutral white-hot center are retained. The private
    // returned renderer gets a property block, never a shared material edit.
    [HarmonyPatch(typeof(Prismflower), nameof(Prismflower.CreateLine), new[] { typeof(Vector2), typeof(Vector2), typeof(float), typeof(int) })]
    private static class NativeBeamColor
    {
        private static Texture2D? stretch, repeat;
        private static int visualFailures;

        [HarmonyPostfix]
        private static void Postfix(Prismflower __instance, GameObject __result)
        {
            if (__instance == null || __result == null) return;
            bool pyro = __instance.thePlantType == Kind;
            if (!pyro && stretch == null && repeat == null) return;
            try
            {
                foreach (var line in __result.GetComponentsInChildren<LineRenderer>(true))
                {
                    if (line == null || line.sharedMaterial == null) continue;
                    var original = line.sharedMaterial.mainTexture;
                    var block = new MaterialPropertyBlock();
                    line.GetPropertyBlock(block);
                    if (!pyro)
                    {
                        // If the native VFX pool reused a tinted line, restore
                        // just our texture property. Other renderer state stays native.
                        var applied = block.GetTexture("_MainTex");
                        if (applied != null && (applied == stretch || applied == repeat) && original != null)
                        {
                            block.SetTexture("_MainTex", original);
                            line.SetPropertyBlock(block);
                        }
                        continue;
                    }
                    bool tiled = original != null && original.width == original.height;
                    var texture = tiled ? Acquire(ref repeat, RepeatPng, 48, 48) : Acquire(ref stretch, StretchPng, 1872, 48);
                    block.SetTexture("_MainTex", texture);
                    line.SetPropertyBlock(block);
                    // Preserve native vertex colors, gradient, and endpoint
                    // alpha. The warm texture is the only per-instance change.
                }
            }
            catch (Exception error)
            {
                if (visualFailures++ < 3) Plugin.Logger.LogWarning("[Pyroctronion] Beam texture tint unavailable: " + error.Message);
            }
        }

        private static byte[] ReadBeamResource(string name)
        {
            using var stream = typeof(PyroctronionBootstrap).Assembly.GetManifestResourceStream(name)
                ?? throw new InvalidOperationException("Missing beam resource: " + name);
            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            return bytes.ToArray();
        }

        private static Texture2D Acquire(ref Texture2D? cached, string png, int width, int height)
        {
            if (cached != null) return cached;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(texture, ReadBeamResource(png), true) || texture.width != width || texture.height != height)
            {
                UnityEngine.Object.Destroy(texture);
                throw new InvalidOperationException("Invalid native-shaped orange beam texture.");
            }
            texture.name = "Pyroctronion Native Beam " + width;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = width == height ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            texture.hideFlags = HideFlags.DontUnloadUnusedAsset;
            cached = texture;
            return texture;
        }

        private const string StretchPng = "PlantsPlus.Resources.Sprites.pyroctronion_beam_stretch.png";

        private const string RepeatPng = "PlantsPlus.Resources.Sprites.pyroctronion_beam_repeat.png";
    }

    private static bool HasConnection(Plant source)
    {
        var prism = source.TryCast<Prismflower>();
        if (prism == null) return false;
        // Reflection calls the native wrapper; access level varies between
        // generated IL2CPP references, so no protected method is reimplemented.
        var method = AccessTools.Method(typeof(Prismflower), "GetOtherPrismflowers");
        var supports = method?.Invoke(prism, null) as Il2CppSystem.Collections.Generic.List<Plant>;
        if (supports == null) return false;
        for (int i = 0; i < supports.Count; ++i)
        {
            var support = supports[i];
            if (support != null && support.Pointer != source.Pointer && !support.dying && !support.waitingDestory &&
                support.thePlantHealth > 0) return true;
        }
        return false;
    }

    private static Plant? Source(IDamageMaker? maker, PlantType report)
    {
        if (maker != null)
        {
            if (maker.IsPlant(out Plant plant) && plant != null) return plant;
            if (maker.IsBullet(out Bullet bullet) && bullet != null) return bullet.from;
            return null;
        }
        if (currentShot != null && (report == Kind || report == PlantType.ElectricOnion || report == PlantType.Nothing)) return currentShot;
        return null;
    }

    private sealed class Hit
    {
        internal readonly Board Board;
        internal readonly Plant Source;
        internal readonly int Row;
        internal readonly long Health;
        internal Hit(Board board, Plant source, long health)
        { Board = board; Source = source; Row = source.thePlantRow; Health = health; }
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.TakeDamage), new[] { typeof(int), typeof(IDamageMaker), typeof(DamageType), typeof(PlantType), typeof(bool) })]
    private static class NativeImpact
    {
        [HarmonyPrefix]
        private static void Prefix(Zombie __instance, int __0, IDamageMaker __1, ref PlantType __3, out Hit? __state)
        {
            __state = null;
            if (resolvingFireLine || __0 <= 0 || Board.Instance == null || __instance == null ||
                !__instance.Alive || __instance.theHealth <= 0 || __instance.isMindControlled) return;
            var source = Source(__1, __3);
            if (source == null || source.thePlantType != Kind || source.dying || source.waitingDestory) return;
            __3 = Kind;
            __state = new Hit(Board.Instance, source, __instance.theHealth);
        }
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix(Zombie __instance, Hit? __state, bool __runOriginal)
        {
            if (__state == null || !__runOriginal || Board.Instance != __state.Board || __instance == null) return;
            if (__instance.Alive && __instance.theHealth > 0)
            {
                // Native status includes its own visual and lifetime, not a
                // hand-written damage-over-time effect or custom timer.
                __instance.SetJalaed();
                return;
            }
            // Exactly one roll for a live enemy transitioning into death on
            // our hit; no rolls for pre-dead victims, fire-line damage or other plants.
            if (__state.Health <= 0 || resolvingFireLine) return;
            try
            {
                if (!HasConnection(__state.Source) || !Pyroctronion.RollExplosion(UnityEngine.Random.value)) return;
                var action = __state.Board.boardAction;
                var data = PlantDataManager.GetPlantData(PlantType.Jalapeno);
                if (action == null || data == null || __state.Row < 0 || __state.Row >= __state.Board.rowNum) return;
                resolvingFireLine = true;
                try { FireLine(action, __state.Row, data.attackDamage); }
                finally { resolvingFireLine = false; }
            }
            catch (Exception error)
            {
                if (diagnostics++ < 3) Plugin.Logger.LogWarning("[Pyroctronion] Lane fire failed: " + error);
            }
        }
    }

    // Same native board primitive as Jalapeno, without spawning/consuming a
    // second plant. Native report type stays Pyroctronion for the lane effect.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static unsafe void FireLine(BoardAction action, int row, int damage)
    {
        if (fireMethod == IntPtr.Zero)
        {
            var field = typeof(BoardAction).GetField(NativeFlashpointEffects.FireField,
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                ?? throw new MissingFieldException(typeof(BoardAction).FullName, NativeFlashpointEffects.FireField);
            fireMethod = (IntPtr)field.GetValue(null)!;
        }
        if (fireMethod == IntPtr.Zero) throw new InvalidOperationException("Native lane fire not available.");
        byte no = 0, yes = 1;
        int report = Pyroctronion.ID;
        void** args = stackalloc void*[7];
        args[0] = &row; args[1] = &damage; args[2] = &no; args[3] = &no; args[4] = &yes;
        args[5] = null; args[6] = &report;
        IntPtr exception = IntPtr.Zero;
        IL2CPP.il2cpp_runtime_invoke(fireMethod, IL2CPP.Il2CppObjectBaseToPtrNotNull(action), args, ref exception);
        Il2CppException.RaiseExceptionIfNecessary(exception);
    }
}


