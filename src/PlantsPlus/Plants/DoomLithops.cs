using System;
using System.Collections.Generic;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Plants;

public static class DoomLithops
{
    public const int ID = 789;
    internal const float DoomChance = .15f;
    internal const int DoomDamage = 1800;
    // The mini blast is deliberately local: contact damage is the native
    // Lithops damage, with the same damage to nearby zombies in this lane.
    internal const float MiniBlastRadiusInTiles = .6f;
    internal static bool IsDoomRoll(float roll) => roll < DoomChance;
}

internal static class DoomLithopsBootstrap
{
    private const string Label = "Doom Lithops";
    private static PlantType Kind => (PlantType)DoomLithops.ID;
    private static bool registered;
    [ThreadStatic] private static bool resolvingBlast;

    internal static void OnStart()
    {
        if (registered) return;
        if (Enum.IsDefined(typeof(PlantType), DoomLithops.ID))
            throw new InvalidOperationException("Doom Lithops ID collides with native PlantType.");
        var bundle = CustomCore.GetAssetBundle(typeof(DoomLithopsBootstrap).Assembly,
            "PlantsPlus.Resources.AssetBundles.doom_lithops");
        var prefab = bundle?.GetAsset<GameObject>("DoomLithopsPrefab");
        var preview = bundle?.GetAsset<GameObject>("DoomLithopsPreview");
        if (bundle == null || prefab == null || preview == null)
            throw new InvalidOperationException("Doom Lithops prefab or preview missing.");
        var weapon = prefab.transform.Find("Weapon");
        if (weapon == null || weapon.Find("spike") == null || weapon.Find("snow") == null)
            throw new InvalidOperationException("Doom Lithops authored Weapon rig missing.");
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, Label, "idle", "shoot");
        prefab.tag = "Plant";
        preview.tag = "Preview";
        int lithops = (int)PlantType.Lichen, doom = (int)PlantType.DoomShroom;
        NativePlantRegistration.Register(DoomLithops.ID, prefab, preview,
            new() { (lithops, doom), (doom, lithops) },
            1.5f, 0f, 20, 300, 15f, 150, "Lichen");
        registered = true;
    }

    internal static void OnGameInit() => RefreshStats();

    private static void RefreshStats()
    {
        if (!registered || !CustomCore.CustomPlants.TryGetValue(Kind, out var custom)) return;
        var stock = PlantDataManager.GetPlantData(PlantType.Lichen);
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

    // Retain genuine Lichen targeting, weapon summon, timing and contact.  The
    // only replacement is the designer's authored inactive Weapon child,
    // including its mini Doom-shroom sprite and golden cloud.
    [HarmonyPatch(typeof(Plant), nameof(Plant.Start))]
    private static class NativeStart
    {
        [HarmonyPrefix]
        private static void Prefix(Plant __instance)
        {
            if (__instance.thePlantType != Kind) return;
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            var nativePrefab = prefabs != null && prefabs.ContainsKey(PlantType.Lichen)
                ? prefabs[PlantType.Lichen] : null;
            var stock = nativePrefab?.GetComponent<Plant>();
            var controller = nativePrefab?.GetComponentInChildren<Animator>(true)?.runtimeAnimatorController;
            V11PlantsBootstrap.ApplyLocalAnimationController(__instance.gameObject, Label, controller);
            __instance.anim = __instance.GetComponentInChildren<Animator>(true);
            if (__instance.axis == null)
                __instance.axis = __instance.transform.Find("Shadow") ?? __instance.transform;
            int wakeMask = __instance.zombieLayer.value;
            int prefabMask = stock?.zombieLayer.value ?? 0;
            if (stock != null) __instance.plantTag = stock.plantTag;
            // Entity.Awake constructs the real Zombie mask at runtime. The
            // vanilla Lichen *prefab asset* contains a serialized mask of 0;
            // copying it here erased the live mask before native OverlapCircleAll.
            // Keep the initialized live value, only repair missing masks.
            EnsureDetectionMask(__instance);
            if (__instance.bulletLayer.value == 0 && stock != null && stock.bulletLayer.value != 0)
                __instance.bulletLayer = stock.bulletLayer;
            // Native Lichen.Awake sets the attribute clock to 1s; this is the
            // clock that dispatches AttributeEvent (not the pea attack clock).
            // Repair only a missing first countdown, retain legitimate buffs.
            if (__instance.attributeCountdown <= 0f) __instance.attributeCountdown = 1f;
            if (__instance.attributeSpeed <= 0f) __instance.attributeSpeed = 1f;
            var lichen = __instance.TryCast<Lichen>();
            if (lichen != null) SetWeapon(lichen);
            Plugin.Logger.LogInfo($"[{Label}] Native Start: mask Awake={wakeMask}, stock prefab={prefabMask}, live={__instance.zombieLayer.value}, attribute={__instance.attributeCountdown:F2}, speed={__instance.attributeSpeed:F2}, controller={__instance.anim?.runtimeAnimatorController?.name}, Weapon={lichen?.weapon?.name}");
        }
    }

    private static void EnsureDetectionMask(Plant plant)
    {
        if (plant.zombieLayer.value != 0) return;
        int nativeMask = LayerMask.GetMask("Zombie");
        if (nativeMask == 0) throw new InvalidOperationException("Native Zombie physics layer missing.");
        plant.zombieLayer = nativeMask;
    }

    [HarmonyPatch(typeof(Lichen), "AttributeEvent")]
    private static class NativeAttributeTick
    {
        [HarmonyPrefix]
        private static void Prefix(Lichen __instance)
        {
            if (__instance.thePlantType == Kind)
                EnsureDetectionMask(__instance);
        }
    }

    private static void SetWeapon(Lichen plant)
    {
        var weapon = plant.transform.Find("Weapon");
        if (weapon == null) throw new InvalidOperationException("Doom Lithops live Weapon missing.");
        plant.weapon = weapon.gameObject;
    }

    [HarmonyPatch(typeof(Lichen), "SummonWeapon", new[] { typeof(Zombie) })]
    private static class NativeSummon
    {
        [HarmonyPrefix]
        private static void Prefix(Lichen __instance)
        {
            if (__instance.thePlantType != Kind) return;
            SetWeapon(__instance);
        }
    }

    private sealed class Contact
    {
        internal Board Board = null!;
        internal Plant? Source;
        internal Zombie Target = null!;
        internal Vector2 Position;
        internal int Row, Damage;
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.TakeDamage), new[] {
        typeof(int), typeof(IDamageMaker), typeof(DamageType), typeof(PlantType), typeof(bool) })]
    private static class NativeContact
    {
        [HarmonyPrefix]
        private static void Prefix(Zombie __instance, int __0, IDamageMaker __1,
            PlantType __3, out Contact? __state)
        {
            __state = null;
            if (resolvingBlast || __0 <= 0 || !IsEnemy(__instance) ||
                GameAPP.theGameStatus != GameStatus.InGame) return;
            var source = __1?.TryCast<Plant>();
            if (source != null ? source.thePlantType != Kind : __3 != Kind) return;
            var board = Board.Instance;
            if (board == null || board.boardAction == null) return;
            var row = __instance.theZombieRow;
            if (row < 0 || row >= board.rowNum) return;
            __state = new Contact { Board = board, Source = source, Target = __instance,
                Row = row, Position = new Vector2(__instance.ColliderCenter.x, Lawnf.GetBoxYFromRow(row)),
                Damage = __0 };
        }

        [HarmonyPostfix]
        private static void Postfix(Contact? __state, bool __runOriginal)
        {
            if (!__runOriginal || __state == null || __state.Board != Board.Instance ||
                GameAPP.theGameStatus != GameStatus.InGame) return;
            ResolveContact(__state);
        }
    }

    private static bool IsEnemy(Zombie? z) => z != null && z.Alive && !z.isPreview &&
        !z.isMindControlled && z.theHealth > 0;

    private static void ResolveContact(Contact hit)
    {
        resolvingBlast = true;
        try
        {
            // Capture the position before the native impact destroys or pools
            // the struck zombie. Every actual native hit produces one blast.
            ParticleManager.Instance?.SetParticle(ParticleType.BombCloud_purple_small,
                hit.Position, hit.Row, true, 0f);
            GameAPP.PlaySound(SoundType.SmallDoom, .2f, 1f);
            if (hit.Source != null)
            {
                var enemies = hit.Board.zombieArray;
                if (enemies != null)
                {
                    var targets = new List<Zombie>();
                    float tile = Mathf.Abs(Lawnf.GetBoxXFromColumn(1) - Lawnf.GetBoxXFromColumn(0));
                    float radius = Mathf.Max(.1f, tile * DoomLithops.MiniBlastRadiusInTiles);
                    for (int i = 0; i < enemies.Count; i++)
                    {
                        var candidate = enemies[i];
                        if (!IsEnemy(candidate) || candidate == hit.Target || candidate.theZombieRow != hit.Row ||
                            Mathf.Abs(candidate.ColliderCenter.x - hit.Position.x) > radius) continue;
                        targets.Add(candidate);
                    }
                    foreach (var target in targets)
                        if (IsEnemy(target)) NativeFourPlantDamage.Apply(target, hit.Source, hit.Damage);
                }
            }
            if (DoomLithops.IsDoomRoll(UnityEngine.Random.value))
            {
                int column = Mathf.Clamp(Lawnf.GetColumnFromX(hit.Position.x), 0, hit.Board.columnNum - 1);
                hit.Board.boardAction.SetDoom(column, hit.Row, false, hit.Position,
                    DoomLithops.DoomDamage, null, true, Kind);
            }
        }
        finally { resolvingBlast = false; }
    }
}
