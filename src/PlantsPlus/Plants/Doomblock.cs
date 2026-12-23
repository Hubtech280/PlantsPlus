using System;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Plants;

internal static class DoomblockBootstrap
{
    private const string Asset = "PlantsPlus.Resources.AssetBundles.doomblock";
    private const string CanonicalName = "Doomblock";
    private const int BamblockFallbackCost = 125;

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void OnStart(AlmanacEntry almanac)
    {
        if (Enum.IsDefined(typeof(PlantType), Doomblock.ID))
            throw new InvalidOperationException("Doomblock plant ID is already used.");

        var bundle = CustomCore.GetAssetBundle(typeof(DoomblockBootstrap).Assembly, Asset);
        var prefab = bundle?.GetAsset<GameObject>("BambooPrefab");
        var preview = bundle?.GetAsset<GameObject>("BambooPreview");
        if (bundle == null || prefab == null || preview == null)
            throw new InvalidOperationException("Missing Doomblock prefab or preview.");

        prefab.tag = "Plant";
        preview.tag = "Preview";
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, CanonicalName, "idle");

        int doom = (int)PlantType.DoomShroom, bamboo = (int)PlantType.Bamboo;
        NativePlantRegistration.Register(Doomblock.ID, prefab, preview,
            new() { (doom, bamboo), (bamboo, doom) },
            0, 0, 0, 1500, 15, BamblockFallbackCost, "Bamboo", Il2CppType.Of<Doomblock>());
        var kind = (PlantType)Doomblock.ID;
        CustomCore.TypeMgrExtra.UncrashablePlants.Add(kind);
        var entry = AlmanacContent.ForCurrentLanguage(almanac);
        CustomCore.AddPlantAlmanacStrings(kind, entry.Name, entry.Info, entry.Introduce, BamblockFallbackCost);
    }

    [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
    private static class NativeStats
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix()
        {
            var kind = (PlantType)Doomblock.ID;
            if (!CustomCore.CustomPlants.TryGetValue(kind, out var custom)) return;
            var bamboo = PlantDataManager.GetPlantData(PlantType.Bamboo);
            if (bamboo == null || custom.PlantData == null) return;

            CopyStats(bamboo, custom.PlantData);
            CustomCore.CustomPlants[kind] = custom;
            var modified = PlantDataManager.PlantData_Modified;
            if (modified != null && modified.ContainsKey(kind))
                CopyStats(bamboo, modified[kind]);
        }

        private static void CopyStats(PlantDataManager.PlantData source, PlantDataManager.PlantData destination)
        {
            destination.maxHealth = source.maxHealth;
            destination.attackDamage = source.attackDamage;
            destination.attackInterval = source.attackInterval;
            destination.produceInterval = source.produceInterval;
            destination.cd = source.cd;
            destination.cost = source.cost;
        }
    }

    [HarmonyPatch(typeof(Plant), nameof(Plant.Start))]
    private static class NativeStart
    {
        [HarmonyPrefix]
        private static void Prefix(Plant __instance)
        {
            if ((int)__instance.thePlantType == Doomblock.ID)
                ConfigureBamboo(__instance);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ConfigureBamboo(Plant plant)
        {
            plant.anim = V11PlantsBootstrap.ApplyExactLocalAnimationController(plant.gameObject, CanonicalName)
                ?? plant.GetComponentInChildren<Animator>(true);
            if (plant.axis == null)
                plant.axis = plant.transform.Find("Shadow") ?? plant.transform;

            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            if (prefabs == null || !prefabs.ContainsKey(PlantType.Bamboo)) return;
            var stock = prefabs[PlantType.Bamboo].GetComponent<Plant>();
            if (stock == null) return;
            plant.plantTag = stock.plantTag;
            plant.zombieLayer = stock.zombieLayer;
            plant.bulletLayer = stock.bulletLayer;
        }
    }
}

public sealed class Doomblock : MonoBehaviour
{
    public const int ID = 6081;
    internal const float IrradiationSeconds = 10f;
    internal const int DoomDamage = 1800;

    private bool exploded;

    public Doomblock(IntPtr pointer) : base(pointer) { }

    public void OnEnable() => exploded = false;

    internal bool TryArmDeath()
    {
        if (exploded) return false;
        exploded = true;
        return true;
    }
}

[HarmonyPatch(typeof(Bamboo), "CrashWithZombie", new Type[] { typeof(Zombie), typeof(float) })]
internal static class DoomblockContact
{
    [HarmonyPostfix]
    private static void IrradiateSurvivor(Bamboo __instance, Zombie __0)
    {
        // Use the native Bamblock contact, not every nearby collider or Zombie.EatEffect:
        // Bamblock can hit a zombie without that zombie performing a bite.
        if (__instance == null || (int)__instance.thePlantType != Doomblock.ID ||
            __0 == null || !__0.Alive || __0.isMindControlled) return;
        EffectManager.SetEffect(__0, EffectType.Ember, Doomblock.IrradiationSeconds, 1f);
    }
}

[HarmonyPatch(typeof(Plant), nameof(Plant.Die))]
internal static class DoomblockDeath
{
    private sealed class Blast
    {
        internal readonly Board Board;
        internal readonly int Column;
        internal readonly int Row;
        internal readonly Vector2 Position;

        internal Blast(Board board, int column, int row, Vector2 position)
        {
            Board = board;
            Column = column;
            Row = row;
            Position = position;
        }
    }

    [HarmonyPrefix]
    private static void CaptureDeath(Plant __instance, Plant.DieReason __0, out Blast? __state)
    {
        __state = null;
        if (__instance == null || (int)__instance.thePlantType != Doomblock.ID ||
            GameAPP.theGameStatus != GameStatus.InGame || !IsCombatDeath(__0)) return;

        var board = Board.Instance;
        if (board == null || board.boardAction == null || !Bamboom.IsOnBoard(__instance)) return;
        var runtime = GetRuntime(__instance);
        if (runtime == null || !runtime.TryArmDeath()) return;

        var position = __instance.transform.position;
        __state = new Blast(board, __instance.thePlantColumn, __instance.thePlantRow,
            new Vector2(position.x, position.y));
    }

    // Keep the IL2CPP component lookup separate from the hot general Plant.Die hook.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Doomblock? GetRuntime(Plant plant) => plant.GetComponent<Doomblock>();

    [HarmonyPostfix]
    private static void ExplodeAfterDeath(Blast? __state)
    {
        if (__state == null || __state.Board == null || Board.Instance != __state.Board) return;
        var action = __state.Board.boardAction;
        if (action == null) return;

        // Snapshot the tile before native death can retire the plant. Use the same
        // native Doom blast/particles as the other Doom fusions, without adding a pit.
        action.SetDoom(__state.Column, __state.Row, false, __state.Position,
            Doomblock.DoomDamage, null, true, (PlantType)Doomblock.ID);
    }

    private static bool IsCombatDeath(Plant.DieReason reason) =>
        reason is Plant.DieReason.Default or Plant.DieReason.BySelf or Plant.DieReason.ByFreeze
            or Plant.DieReason.Crash or Plant.DieReason.CrashInWater or Plant.DieReason.Wheel;
}

