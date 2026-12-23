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

internal static class EradictorDroneBootstrap
{
    internal const int Id = 7785;
    internal static PlantType Kind => (PlantType)Id;
    // Native Doom family in this build. Extend only through registered custom recipes,
    // not through damage categories or runtime IL2CPP recipe tuples.
    private static readonly HashSet<PlantType> DoomFamily = new()
    {
        PlantType.DoomShroom, PlantType.UltimateHypnoDoom, PlantType.Tower_doomFume, PlantType.Tower_doomStar,
        PlantType.DoomGatling, PlantType.SuperHypnoDoom, PlantType.GatlingDoomScaredy, PlantType.GoldHypnoDoom,
        PlantType.NuclearDoomCherry, PlantType.UltimateDoomGatling, PlantType.UltimateDoomScaredy, PlantType.UltimateIceDoom,
        PlantType.IceDoom, PlantType.ScaredyDoom, PlantType.DoomFume, PlantType.PuffDoom, PlantType.HypnoDoom,
        PlantType.DoomCactus, PlantType.DoomChomper, PlantType.DoomPeashooter, PlantType.DoomTorch, PlantType.MagnetDoom,
        PlantType.PortalDoom, PlantType.DoomNut, PlantType.BucketDoom, PlantType.JackboxDoom, PlantType.DoomSunflower,
        PlantType.DoomSeed, PlantType.SilverDoom, PlantType.GoldDoom, PlantType.DoomSniper, PlantType.DoomBlover, PlantType.DoomStar,
        PlantType.DoomSeaShroom, PlantType.DoomJalapeno, PlantType.DoomCherry, PlantType.DoomPlantern,
        PlantType.DoomSquash, PlantType.DoomGarlic, PlantType.PotatoDoom, PlantType.DoomPumpkin, PlantType.DoomCabbage,
        PlantType.DoomMelon, PlantType.DoomCorn, PlantType.DoomKelp, PlantType.DoomThreePeater, PlantType.DoomPot,
        PlantType.DoomUmbrella, PlantType.DoomCaltrop, PlantType.SuperHypnoDoom_sp, PlantType.GoldHypnoDoom_sp,
        PlantType.BigDoomNut, PlantType.LongDoomCaltrop, DoomSharpshooterBootstrap.Kind, CrucibleShroomBootstrap.Kind,
        BarricadeShroomBootstrap.Kind, BromineShroomBootstrap.Kind, (PlantType)Doomblock.ID, DoombusterBootstrap.Kind
    };

    private static void RefreshDoomFamily()
    {
        var recipes = CustomCore.CustomFusions;
        if (recipes == null) return;
        bool added;
        do
        {
            added = false;
            foreach (var (result, first, second) in recipes)
            {
                var kind = (PlantType)result;
                if (kind == Kind || !CustomCore.CustomPlantTypes.Contains(kind) || DoomFamily.Contains(kind)) continue;
                if (DoomFamily.Contains((PlantType)first) || DoomFamily.Contains((PlantType)second))
                    added |= DoomFamily.Add(kind);
            }
        } while (added);
    }

    private static bool IsDoomHit(IDamageMaker? maker, DamageType damage, PlantType source)
    {
        // Absorption still deals the stated fixed 300 before ordinary mitigation.
        if (source == Kind) return damage == DamageType.DoomExplode;
        if (DoomFamily.Contains(source)) return true;
        if (maker == null) return false;
        if (maker.IsBullet(out var bullet) && bullet != null) return DoomFamily.Contains(bullet.fromType);
        if (!maker.IsPlant(out var plant) || plant == null) return false;
        return DoomFamily.Contains(plant.thePlantType);
    }

    private static bool registered;

    internal static void OnStart(AlmanacEntry entry)
    {
        if (Enum.IsDefined(typeof(PlantType), Id))
            throw new InvalidOperationException("Eradicator Drone ID collision.");
        var bundle = CustomCore.GetAssetBundle(typeof(EradictorDroneBootstrap).Assembly,
            "PlantsPlus.Resources.AssetBundles.eradictor_drone")
            ?? throw new InvalidOperationException("Eradicator Drone bundle is missing.");
        var (prefab, preview) = DecemberPrefabPair.Load(bundle, "CherryBlover");
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, entry.Name, "idle");
        int cherry = (int)PlantType.CherryBomb, fallout = (int)PlantType.DoomBlover;
        NativePlantRegistration.Register(Id, prefab, preview, new() { (cherry, fallout), (fallout, cherry) },
            0, 0, 300, 300, 15, 225, "Plant", Il2CppType.Of<EradictorDrone>());
        entry = AlmanacContent.ForCurrentLanguage(entry);
        CustomCore.AddPlantAlmanacStrings(Kind, entry.Name, entry.Info, entry.Introduce, 225);
        registered = true;
    }

    internal static void OnGameInit()
    {
        if (!registered) return;
        if (TypeData.FlyingPlants != null && !TypeData.FlyingPlants.Contains(Kind))
            TypeData.FlyingPlants.Add(Kind);
        OdysseyRegistration.RegisterWeak(Kind, "Eradicator Drone");
        RefreshDoomFamily();
    }

    [HarmonyPatch(typeof(Plant), nameof(Plant.Start))]
    private static class NativeStart
    {
        [HarmonyPrefix]
        private static void Prefix(Plant __instance)
        {
            if (__instance.thePlantType != Kind) return;
            __instance.anim = V11PlantsBootstrap.ApplyExactLocalAnimationController(__instance.gameObject, "Eradicator Drone")
                ?? __instance.GetComponentInChildren<Animator>(true);
            if (__instance.axis == null)
                __instance.axis = __instance.transform.Find("Shadow") ?? __instance.transform;
        }
    }

    [HarmonyPatch(typeof(TypeMgr), nameof(TypeMgr.FlyingPlants))]
    private static class Flying
    {
        [HarmonyPostfix] private static void Postfix(PlantType __0, ref bool __result)
        { if (__0 == Kind) __result = true; }
    }

    [HarmonyPatch(typeof(Mouse), "LeftClickWithNothing")]
    private static class ToggleClick
    {
        [HarmonyPostfix]
        private static void Postfix(Mouse __instance)
        {
            if (__instance == null || __instance.mouseItemType != MouseItemType.Nothing ||
                GameAPP.theGameStatus != GameStatus.InGame || Mouse.RightMenuBlocksPointer) return;
            var plants = __instance.GetPlantsOnMouse();
            if (plants == null) return;
            foreach (var plant in plants)
            {
                if (plant == null || plant.dying || plant.thePlantType != Kind) continue;
                plant.GetComponent<EradictorDrone>()?.Toggle();
                return;
            }
        }
    }

    // Attribute direct melee, projectile, and blast damage to the actual plant family.
    // The marker is attached to the live zombie, and is cleared across pooling.
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.TakeDamage), new[]
    {
        typeof(int), typeof(IDamageMaker), typeof(DamageType), typeof(PlantType), typeof(bool)
    })]
    private static class DoomDamage
    {
        [HarmonyPrefix]
        private static void Prefix(Zombie __instance, ref int __0, IDamageMaker __1, DamageType __2, PlantType __3)
        {
            if (__0 <= 0 || __instance == null) return;
            var marker = __instance.GetComponent<EradictorDoomed>();
            if (marker != null && marker.Active)
                __0 = EradictorDroneRules.DamageAgainstDoomed(__0, IsDoomHit(__1, __2, __3));
        }

        [HarmonyPostfix]
        private static void Postfix(Zombie __instance, int __0, PlantType __3)
        {
            if (EradictorDrone.Releasing && __3 == Kind && __0 > 0 && __instance != null &&
                __instance.Alive && !__instance.isMindControlled)
                EradictorDrone.ApplySmolder(__instance);
        }
    }
}

public sealed class EradictorDoomed : MonoBehaviour
{
    internal bool Active { get; set; }
    internal bool Smoldering { get; set; }
    public EradictorDoomed(IntPtr pointer) : base(pointer) { }
    public void OnDisable()
    {
        Active = false;
        Smoldering = false;
    }
}

public sealed class EradictorDrone : MonoBehaviour
{
    [ThreadStatic] private static bool releasing;
    internal static bool Releasing => releasing;
    // Smolder tracks the drone status only. Native Jala amplifies all damage.

    private static bool loggedReady;
    private static bool loggedTick;
    private static void Trace(string stage)
    {
        if (Environment.GetEnvironmentVariable("PVZF_LAB_RESULT") is string dir && dir.Length != 0)
            System.IO.File.AppendAllText(System.IO.Path.Combine(dir, "eradictor-trace.txt"), stage + Environment.NewLine);
    }
    private Plant? owner;
    private IntPtr boundOwner;
    private bool release;
    private int points;
    private float remaining;
    private Transform? head;
    private Vector3 home;
    private Zombie? flightTarget;
    private bool returning;
    private bool strikeIsRelease;
    // CherryBlover in Fusion 4.2 moves Head at displacement * 5 * dt,
    // impacts within 0.5 units (XY), and returns Head to its local origin.
    private const float FlightResponse = 5f;
    private const float Arrival = 0.5f;

    public EradictorDrone(IntPtr pointer) : base(pointer) { }

    public void OnEnable()
    {
        RestoreFlight();
        owner = null;
        head = null;
        boundOwner = IntPtr.Zero;
        release = false;
        points = 0;
        remaining = EradictorDroneRules.Cooldown(false);
    }

    public void OnDisable() => RestoreFlight();

    private void RestoreFlight()
    {
        if (head != null) head.localPosition = home;
        flightTarget = null;
        returning = false;
    }

    internal void Toggle()
    {
        release = !release;
        remaining = EradictorDroneRules.Cooldown(release);
    }

    internal static void ApplySmolder(Zombie zombie) => MarkEffects(zombie, false);

    // Same per-instance Unity callback as the verified Plead/Spare fusion volleys.
    public void LateUpdate()
    {
        if (GameAPP.theGameStatus != GameStatus.InGame) return;
        var board = Board.Instance;
        if (board == null) return;
        var plant = owner ??= GetComponent<Plant>();
        if (plant == null || plant.thePlantType != EradictorDroneBootstrap.Kind) return;
        if (!loggedTick)
        {
            loggedTick = true;
            Plugin.Logger.LogInfo("[Eradicator Drone] Active on the live tile.");
        }
        Tick(board, plant, Time.deltaTime);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void Tick(Board board, Plant plant, float elapsed)
    {
        if (boundOwner != plant.Pointer)
        {
            RestoreFlight();
            boundOwner = plant.Pointer;
            head = plant.transform.Find("Head");
            if (head != null) home = head.localPosition;
            release = false;
            points = 0;
            remaining = EradictorDroneRules.Cooldown(false);
        }
        if (plant.dying || plant.thePlantHealth <= 0 || !plant.gameObject.activeInHierarchy)
        {
            RestoreFlight();
            return;
        }
        if (plant.freezeLevel > 0 || elapsed <= 0f || head == null || board.boardAction == null) return;
        if (remaining > 0f) remaining -= elapsed;
        if (flightTarget != null)
        {
            AdvanceStrike(board, plant, head, elapsed);
            return;
        }
        // Unity objects compare null when their target was destroyed mid-flight.
        if (!ReferenceEquals(flightTarget, null))
        {
            flightTarget = null;
            returning = true;
        }
        if (returning)
        {
            head.localPosition = Vector3.Lerp(head.localPosition, home, FlightResponse * elapsed);
            if (!AtArrival(head.localPosition, home)) return;
            head.localPosition = home;
            returning = false;
        }
        if (remaining > 0f) return;
        remaining = 0.1f;
        AttackIfReady(board, plant);
    }

    // Keep hot Unity callbacks small; isolate the IL2CPP collections and effect calls.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private void AttackIfReady(Board board, Plant plant)
    {
        if (!Bamboom.IsOnBoard(plant) || board.boardAction == null) return;
        var all = Lawnf.GetAllZombies(false);
        if (all == null) return;
        Zombie? selected = null;
        int distance = int.MaxValue;
        for (int i = 0; i < all.Count; i++)
        {
            var zombie = all[i];
            if (!CanDiveAt(board, plant, zombie, out int c, out int r)) continue;
            int d = Math.Abs(c - plant.thePlantColumn) + Math.Abs(r - plant.thePlantRow);
            if (d >= distance) continue;
            selected = zombie;
            distance = d;
        }

        if (!loggedReady)
        {
            loggedReady = true;
            Plugin.Logger.LogInfo("[Eradicator Drone] Ready: target=" + (selected != null) + " zombies=" + all.Count);
        }
        if (selected == null) return;
        flightTarget = selected;
        strikeIsRelease = release;
        remaining = EradictorDroneRules.Cooldown(strikeIsRelease);
        Trace(strikeIsRelease ? "takeoff Release" : "takeoff Absorption");
    }

    private static bool CanDiveAt(Board board, Plant plant, Zombie? zombie, out int col, out int row)
    {
        col = row = -1;
        if (!LiveEnemy(zombie) || zombie!.beforeDying || !Lawnf.InLandStatus(zombie.theStatus) ||
            zombie.col == null || !zombie.col.enabled) return false;
        col = Lawnf.GetColumnFromX(zombie.transform.position.x);
        row = zombie.theZombieRow;
        return col >= 0 && col < board.columnNum && row >= 0 && row < board.rowNum &&
            EradictorDroneRules.InRange(col - plant.thePlantColumn, row - plant.thePlantRow);
    }

    private static bool AtArrival(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dy = a.y - b.y;
        return dx * dx + dy * dy < Arrival * Arrival;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void AdvanceStrike(Board board, Plant plant, Transform strikeHead, float elapsed)
    {
        var selected = flightTarget;
        if (!CanDiveAt(board, plant, selected, out int col, out int row))
        {
            flightTarget = null;
            returning = true;
            Trace("lost target in flight: returning without impact");
            return;
        }
        Vector3 destination = selected!.col.bounds.center;
        Vector3 next = Vector3.Lerp(strikeHead.position, destination, FlightResponse * elapsed);
        strikeHead.position = next;
        if (!AtArrival(next, destination)) return;

        flightTarget = null;
        returning = true;
        if (!Bamboom.IsOnBoard(plant)) return;
        Trace(strikeIsRelease ? "impact Release" : "impact Absorption");
        Vector2 position = new(next.x, next.y);
        if (strikeIsRelease)
        {
            ReleaseStrike(board, col, row, position);
            return;
        }
        var all = Lawnf.GetAllZombies(false);
        if (all == null) return;

        var hit = new List<Zombie>();
        for (int i = 0; i < all.Count; i++)
        {
            var zombie = all[i];
            if (LiveEnemy(zombie) && Math.Abs(zombie.theZombieRow - row) <= 1 &&
                Math.Abs(Lawnf.GetColumnFromX(zombie.transform.position.x) - col) <= 1)
                hit.Add(zombie);
        }
        Trace("hit list built; calling Absorb");
        Absorb(plant, hit, row, position);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void ReleaseStrike(Board board, int col, int row, Vector2 position)
    {
        int damage = EradictorDroneRules.Damage(true, points);
        var prior = releasing;
        releasing = true;
        try
        {
            board.boardAction.SetDoom(col, row, false, position, damage, null, true, EradictorDroneBootstrap.Kind);
            points = 0;
        }
        finally { releasing = prior; }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void Absorb(Plant plant, List<Zombie> hit, int row, Vector2 position)
    {
        Trace("Absorb entered; about to call visual");
        ShowAbsorptionVisual(row, position);
        Trace("visual returned; iterating hit list");
        foreach (var zombie in hit)
        {
            if (!LiveEnemy(zombie)) continue;
            Trace("calling status query");
            bool alreadySmoldering = ReadSmolder(zombie);
            Trace("status read; calling damage");
            DealAbsorptionDamage(plant, zombie);
            Trace("damage returned");
            if (zombie == null || !zombie.Alive || zombie.theHealth <= 0)
            {
                points = (int)Math.Min(int.MaxValue, (long)points + EradictorDroneRules.PointsForKill(alreadySmoldering));
                continue;
            }
            if (zombie.isMindControlled) continue;
            Trace("applying independent Smolder and Doomed");
            MarkEffects(zombie, true);
            Trace("independent effects applied");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ShowAbsorptionVisual(int row, Vector2 position)
    {
        Trace("visual entered");
        // Presentation of native CherryBlover's Bullet blast only.
        // Its damage routine is not called, so our measured 3x3 hit list stays authoritative.
        ParticleManager.Instance?.SetParticle(ParticleType.BombCloudSmall, position, 11, true, 0f);
        GameAPP.PlaySound(SoundType.CherryBomb, 0.2f, 1f);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool ReadSmolder(Zombie zombie)
    {
        Trace("status query entered");
        return zombie.GetComponent<EradictorDoomed>()?.Smoldering == true;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void DealAbsorptionDamage(Plant plant, Zombie zombie)
    {
        Trace("damage entered; casting maker");
        var maker = plant.ToIDamageMaker();
        Trace("maker cast; calling native damage");
        zombie.TakeDamage(EradictorDroneRules.Damage(false, 0), maker,
            DamageType.CherryExplode, EradictorDroneBootstrap.Kind, false);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void MarkEffects(Zombie zombie, bool doomed)
    {
        var marker = zombie.GetComponent<EradictorDoomed>() ?? zombie.gameObject.AddComponent<EradictorDoomed>();
        marker.Smoldering = true;
        if (doomed) marker.Active = true;
    }

    private static bool LiveEnemy(Zombie? zombie) =>
        zombie != null && zombie.Alive && zombie.theHealth > 0 && !zombie.isMindControlled;
}


