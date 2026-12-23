using System;
using System.Collections.Generic;
using System.Reflection;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Plants;

internal static class BromineShroomBootstrap
{
    internal const int Id = 6082;
    internal const int Toughness = 300;
    internal const int SunCost = 125;
    internal const float Recharge = 50f;
    // Scoped marker intercepted before the enum overload enters the existing native pools.
    internal const ParticleType RedDoom = (ParticleType)17082;
    private static GameObject? redDoomPrefab;
    private static bool warnedMissingRedDoom;
    private static bool warnedRedSpawnFailure;
    internal static PlantType Kind => (PlantType)Id;
    internal static bool Registered { get; private set; }

    internal static void OnStart()
    {
        if (Enum.IsDefined(typeof(PlantType), Id) || CustomCore.CustomPlantTypes.Contains(Kind))
            throw new InvalidOperationException("Bromine-shroom ID collision.");
        var bundle = CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(),
            "PlantsPlus.Resources.AssetBundles.bromine_shroom");
        var prefab = bundle?.GetAsset<GameObject>("DoomShroomPrefab");
        var preview = bundle?.GetAsset<GameObject>("DoomShroomPreview");
        if (prefab == null || preview == null)
            throw new InvalidOperationException("Bromine-shroom prefab or preview absent.");

        bool usesNativeExplosionEvent = false;
        var controller = prefab.GetComponentInChildren<Animator>(true)?.runtimeAnimatorController;
        if (controller != null)
            foreach (var clip in controller.animationClips)
                if (clip != null && clip.name == "explode")
                    foreach (var ev in clip.events)
                        if (ev.functionName == nameof(DoomShroom.AnimExplode))
                            usesNativeExplosionEvent = true;
        if (!usesNativeExplosionEvent)
            throw new InvalidOperationException("Bromine-shroom explode/AnimExplode event absent.");

        prefab.transform.localPosition = Vector3.zero;
        CustomCore.RegisterCustomPlant<DoomShroom, BromineShroom>(
            Id, prefab, preview, new List<(int, int)>
            {
                ((int)PlantType.DoomShroom, (int)PlantType.DoomShroom)
            }, 0f, 0f, DoomFusionRules.Damage, Toughness, Recharge, SunCost);
        Registered = true;
    }

    internal static void OnGameInit()
    {
        if (!Registered)
            return;
        CoreEnums.baiscPlants?.Remove(Kind);
        TypeData.SpecialCardPlants?.Remove(Kind);
        EnsureRedDoomPrefab();
    }

    private static bool EnsureRedDoomPrefab()
    {
        var prefabs = GameAPP.resourcesManager?.particlePrefabs;
        if (prefabs == null)
            return false;
        if (redDoomPrefab == null)
        {
            if (!prefabs.ContainsKey(ParticleType.Doom_fire))
                return false;
            var donor = prefabs[ParticleType.Doom_fire];
            if (donor == null)
                return false;

            var holder = new GameObject("FusionPlus.BromineVfxTemplates");
            holder.SetActive(false);
            GameObject? clone = null;
            try
            {
                clone = UnityEngine.Object.Instantiate(donor, holder.transform, false);
                var sprites = clone.GetComponentsInChildren<SpriteRenderer>(true);
                var systems = clone.GetComponentsInChildren<ParticleSystem>(true);
                if (sprites.Length == 0 || systems.Length == 0)
                    return false;
                foreach (var system in systems)
                    if (system.main.startColor.m_Mode != ParticleSystemGradientMode.Color)
                        return false; // Do not flatten a different build's authored gradient.
                foreach (var renderer in sprites)
                    renderer.color = RedTint(renderer.color);
                foreach (var system in systems)
                {
                    var main = system.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(RedTint(main.startColor.m_ColorMax));
                }

                clone.name = "FusionPlus.BromineDoom.Red";
                var particle = clone.GetComponent<Particle>();
                if (particle == null)
                    return false;
                // The native pool activates copies, not this inactive template.
                UnityEngine.Object.DontDestroyOnLoad(holder);
                redDoomPrefab = clone;
            }
            finally
            {
                if (redDoomPrefab == null)
                    UnityEngine.Object.Destroy(holder); // owns the unregistered clone
            }

            Plugin.Logger.LogInfo("[Bromine-shroom] Dedicated red Doom palette: preserved sprite alpha, particle timing and native sorting.");
        }

        return true;
    }

    private static Color RedTint(Color source) =>
        new(source.r, source.g * .10f, source.b * .14f, source.a);

    private sealed class BlastScope
    {
        internal readonly BlastScope? Parent;
        internal readonly Board Board;
        internal readonly int Column;
        internal readonly int Row;
        internal readonly Dictionary<IntPtr, Zombie> Hit = new();
        internal bool ClaimedNativeBlast;

        internal BlastScope(BlastScope? parent, Board board, DoomShroom plant)
        {
            Parent = parent;
            Board = board;
            Column = plant.thePlantColumn;
            Row = plant.thePlantRow;
        }
    }

    private sealed record NativeBlastFrame(BlastScope Blast, BlastScope? PreviousCapture);

    // Native CheckMix runs the ingredient's old Doom blast at the fusion tile.
    // Delay only that blast and only for the exact double-Doom recipe. A failed
    // mix replays the original request; a successful mix uses Bromine's own
    // AnimExplode, with the original authored timing and the dedicated effect.
    [HarmonyPatch(typeof(CreatePlant), "CheckMix")]
    private static class DoubleDoomIngredientBlast
    {
        private sealed record Deferred(BoardAction Action,int Column,int Row,bool Pit,Vector2 Position,
            int Damage,Il2CppSystem.Collections.Generic.List<DoomEffect>? Effects,bool Particles,PlantType Source,ParticleType Particle);
        private sealed record MixFrame(MixFrame? Parent, Board Board, int Column, int Row)
        {
            internal Deferred? StockBlast;
        }
        [ThreadStatic] private static MixFrame? pending;

        [HarmonyPrefix]
        private static void Begin(int __0, int __1, PlantType __2, out MixFrame? __state)
        {
            __state=null;
            var board=Board.Instance;
            if(!Registered || __2!=PlantType.DoomShroom || board==null || __0<0 || __1<0 ||
                __0>=board.columnNum || __1>=board.rowNum ||
                !MixData.TryGetMix(__2,__2,out var resolved,true) || resolved!=Kind)
                return;
            var plants=Lawnf.Get1x1Plants(__0,__1);
            if(plants==null)return;
            for(int i=0;i<plants.Count;i++)
            {
                var plant=plants[i];
                if(plant==null || plant.dying || plant.thePlantType!=PlantType.DoomShroom)continue;
                __state=new MixFrame(pending,board,__0,__1);
                pending=__state;
                return;
            }
        }

        [HarmonyFinalizer]
        private static void End(MixFrame? __state, Plant? __result, Exception? __exception)
        {
            if(__state==null || !ReferenceEquals(pending,__state))return;
            pending=__state.Parent;
            if(__state.StockBlast is not Deferred old || Board.Instance!=__state.Board)return;
            if(__exception==null && __result!=null && __result.thePlantType==Kind)return;
            old.Action.SetDoom(old.Column,old.Row,old.Pit,old.Position,old.Damage,old.Effects,old.Particles,old.Source,old.Particle);
        }

        internal static bool Defer(BoardAction action,int column,int row,bool pit,Vector2 position,
            int damage,Il2CppSystem.Collections.Generic.List<DoomEffect>? effects,bool particles,PlantType source,ParticleType particle)
        {
            var f=pending;
            if(f==null || f.StockBlast!=null || f.Board==null || f.Board.boardAction!=action ||
                f.Column!=column || f.Row!=row || !particles || source!=PlantType.DoomShroom ||
                particle!=ParticleType.Doom || executingAnimation!=null)
                return false;
            f.StockBlast=new Deferred(action,column,row,pit,position,damage,effects,particles,source,particle);
            return true;
        }
    }

    [ThreadStatic] private static BlastScope? executingAnimation;
    [ThreadStatic] private static BlastScope? collectingTargets;

    [HarmonyPatch(typeof(DoomShroom), nameof(DoomShroom.AnimExplode))]
    [HarmonyPrefix]
    private static void BeginNativeAnimation(DoomShroom __instance, out BlastScope? __state)
    {
        __state = null;
        if (!Registered || __instance == null || __instance.thePlantType != Kind || Board.Instance == null)
            return;
        __state = new BlastScope(executingAnimation, Board.Instance, __instance);
        executingAnimation = __state;
    }

    [HarmonyPatch(typeof(DoomShroom), nameof(DoomShroom.AnimExplode))]
    [HarmonyFinalizer]
    private static void EndNativeAnimation(BlastScope? __state)
    {
        if (__state != null && ReferenceEquals(executingAnimation, __state))
            executingAnimation = __state.Parent;
    }

    [HarmonyPatch(typeof(BoardAction), nameof(BoardAction.SetDoom))]
    [HarmonyPrefix]
    private static bool BeginNativeBlast(
        BoardAction __instance, int __0, int __1,bool __2,Vector2 __3,int __4,
        Il2CppSystem.Collections.Generic.List<DoomEffect>? __5,bool __6,
        ref PlantType __7, ref ParticleType __8, ref Crater? __result, out NativeBlastFrame? __state)
    {
        __state = null;
        if(DoubleDoomIngredientBlast.Defer(__instance,__0,__1,__2,__3,__4,__5,__6,__7,__8))
        {
            __result=null;
            return false;
        }
        var blast = executingAnimation;
        if (blast == null || blast.ClaimedNativeBlast || blast.Board == null ||
            blast.Board.boardAction != __instance || __0 != blast.Column || __1 != blast.Row ||
            (__7 != PlantType.Nothing && __7 != PlantType.DoomShroom && __7 != Kind))
            return true;

        // Switch only Bromine's native explosion to its own VFX pool.
        // Range, damage, crater, timing and native cleanup remain with DoomShroom.
        blast.ClaimedNativeBlast = true;
        __7 = Kind;
        if (EnsureRedDoomPrefab())
            __8 = RedDoom;
        else if (!warnedMissingRedDoom)
        {
            warnedMissingRedDoom = true;
            Plugin.Logger.LogWarning("[Bromine-shroom] Red Doom template unavailable; preserved original native blast.");
        }
        __state = new NativeBlastFrame(blast, collectingTargets);
        collectingTargets = blast;
        return true;
    }

    [HarmonyPatch(typeof(ParticleManager), nameof(ParticleManager.Spawn), new[]
    {
        typeof(ParticleType), typeof(Vector3), typeof(int), typeof(bool),
        typeof(Il2CppSystem.Nullable<Quaternion>), typeof(Transform)
    })]
    [HarmonyPrefix]
    private static bool SpawnOwnedRedDoom(
        ParticleManager __instance, ref ParticleType __0, Vector3 __1, int __2, bool __3,
        Il2CppSystem.Nullable<Quaternion>? __4, Transform? __5, ref GameObject? __result)
    {
        if (__0 != RedDoom)
            return true;
        if (collectingTargets == null)
            return true;

        // Enum Borrow only knows the pre-existing pools; a dictionary entry
        // does not make one. The native prefab overload creates its own pool
        // lazily and keeps sorting, placement, pooling and lifetime native.
        string? failure = null;
        if (redDoomPrefab != null && __instance != null)
        {
            try
            {
                __result = __instance.Spawn(redDoomPrefab, __1, __2, __3,
                    __4 ?? new Il2CppSystem.Nullable<Quaternion>(), __5);
                if (__result != null)
                    return false;
                failure = "native prefab overload returned null";
            }
            catch (Exception ex)
            {
                failure = ex.GetType().Name + ": " + ex.Message;
            }
        }

        // Failed cosmetics must not interrupt actual blast damage, curse or crater.
        if (!warnedRedSpawnFailure)
        {
            warnedRedSpawnFailure = true;
            Plugin.Logger.LogWarning("[Bromine-shroom] Owned red effect unavailable: " + (failure ?? "no template"));
        }
        __0 = ParticleType.Doom_fire;
        return true;
    }

    [HarmonyPatch(typeof(BoardAction), nameof(BoardAction.SetDoom))]
    [HarmonyFinalizer]
    private static void EndNativeBlast(NativeBlastFrame? __state, Exception? __exception)
    {
        if (__state == null)
            return;
        var blast = __state.Blast;
        collectingTargets = __state.PreviousCapture;
        if (__exception != null || Board.Instance != blast.Board)
            return;
        foreach (var zombie in blast.Hit.Values)
        {
            if (zombie == null || !zombie.Alive || zombie.theHealth <= 0 || zombie.isMindControlled)
                continue;
            // Do not replace the zombie curse with its related plant debuff or hypnosis.
            zombie.SetCursed();
            EffectManager.SetEffect(zombie, EffectType.Ember);
        }
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.TakeDamage), new[]
    {
        typeof(int), typeof(IDamageMaker), typeof(DamageType), typeof(PlantType), typeof(bool)
    })]
    [HarmonyPostfix]
    private static void RecordBlastTarget(Zombie __instance, int __0, PlantType __3)
    {
        var blast = collectingTargets;
        if (blast == null || __3 != Kind || __0 <= 0 || __instance == null ||
            !__instance.Alive || __instance.theHealth <= 0 || __instance.isMindControlled)
            return;
        blast.Hit[__instance.Pointer] = __instance;
    }
}

public sealed class BromineShroom : MonoBehaviour
{
    public BromineShroom(IntPtr ptr) : base(ptr) { }
}
