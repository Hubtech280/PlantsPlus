using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Plants;

public static class Obsiflower
{
    public const int ID = 6102;
    internal const int Cost = 250, Health = 300, MiniSunValue = 15;
    internal const float Recharge = 50f, ProduceInterval = 25f, FreezeDuration = 4f;
    internal static bool BelowThreshold(int hp, int max) => hp > 0 && max > 0 && (long)hp * 5 < max;
    internal static int Refund(int cost) => (int)Math.Round(Math.Max(0, cost) * .35, MidpointRounding.AwayFromZero);
    internal static int Heal(int maxHp, int consumed) => (int)Math.Min(int.MaxValue, Math.Max(0L, (long)maxHp * consumed / 5));
}

internal static class ObsiflowerBootstrap
{
    internal const string Label = "Obsiflower";
    internal static PlantType Kind => (PlantType)Obsiflower.ID;
    private static bool registered;
    private static float scanTimer;
    private static Board? previousBoard;
    private static IntPtr fireMethod, dieMethod;
    private static int diagnostics;

    internal static void OnStart()
    {
        if (registered) return;
        if (Enum.IsDefined(typeof(PlantType), Obsiflower.ID) || CustomCore.CustomPlantTypes.Contains(Kind) || CustomCore.CustomPlants.ContainsKey(Kind))
            throw new InvalidOperationException("Obsiflower ID collision.");
        var bundle = CustomCore.GetAssetBundle(typeof(ObsiflowerBootstrap).Assembly, "PlantsPlus.Resources.AssetBundles.obsiflower");
        var prefab = bundle?.GetAsset<GameObject>("ObsiflowerPrefab");
        var preview = bundle?.GetAsset<GameObject>("ObsiflowerPreview");
        if (prefab == null || preview == null) throw new InvalidOperationException("Obsiflower prefab/preview missing.");
        if (prefab.transform.Find("SunFlower_head") == null || prefab.transform.Find("Shadow") == null)
            throw new InvalidOperationException("Obsiflower model anchors missing.");
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, Label, "idle");
        prefab.tag = "Plant"; preview.tag = "Preview";
        int flower = (int)PlantType.SunFlower, spicicle = (int)PlantType.ObsidianJalapeno;
        NativePlantRegistration.Register(Obsiflower.ID, prefab, preview,
            new() { (flower, spicicle), (spicicle, flower) }, 0f, Obsiflower.ProduceInterval, 0,
            Obsiflower.Health, Obsiflower.Recharge, Obsiflower.Cost, "SunFlower");
        registered = true;
    }

    internal static void OnGameInit()
    {
        if (!registered) return;
        OdysseyRegistration.RegisterWeak(Kind, Label);
        var stock = PlantDataManager.GetPlantData(PlantType.SunFlower);
        if (stock == null || stock.produceInterval <= 0f || !CustomCore.CustomPlants.TryGetValue(Kind, out var custom)) return;
        custom.PlantData.produceInterval = stock.produceInterval;
        CustomCore.CustomPlants[Kind] = custom;
        var live = PlantDataManager.PlantData_Modified;
        if (live != null && live.ContainsKey(Kind)) live[Kind].produceInterval = stock.produceInterval;
    }

    [HarmonyPatch(typeof(TravelHelper), nameof(TravelHelper.GetAllUltimatePlantTypes), new Type[] { typeof(bool), typeof(bool) })]
    private static class OdysseyLookup
    {
        [HarmonyPostfix]
        private static void Postfix(bool __0, Il2CppSystem.Collections.Generic.List<PlantType> __result)
        {
            if (!registered || __result == null) return;
            OdysseyRegistration.RegisterWeak(Kind, Label);
            if (__0) __result.Remove(Kind);
            else if (!__result.Contains(Kind)) __result.Add(Kind);
        }
    }

    [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
    private static class Stats
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix() => OnGameInit();
    }

    [HarmonyPatch(typeof(Plant), nameof(Plant.Start))]
    private static class NativeStart
    {
        [HarmonyPrefix]
        private static void Prefix(Plant __instance)
        {
            if (__instance.thePlantType != Kind) return;
            ColdestNativeContact.PrepareNativePlant(__instance, PlantType.SunFlower, Label);
            __instance.anim = V11PlantsBootstrap.ApplyExactLocalAnimationController(__instance.gameObject, Label) ?? __instance.anim;
        }
    }

    private static bool Live(Plant? plant) => plant != null && !plant.dying && !plant.waitingDestory &&
        plant.thePlantHealth > 0 && plant.gameObject.activeInHierarchy;
    private static bool Frozen(Zombie zombie) => zombie.HasBuff(EffectType.Freeze) || zombie.HasBuff(EffectType.IceDoomFreeze);

    // Snapshot the board and defer effects until its native update ends. This
    // avoids mutation of the native tick's plant/zombie collections.
    [HarmonyPatch(typeof(Board), "Update")]
    private static class BoardTick
    {
        [HarmonyPostfix]
        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static void Postfix(Board __instance)
        {
            if (!registered || __instance == null || Board.Instance != __instance ||
                GameAPP.theGameStatus != GameStatus.InGame || Time.deltaTime <= 0f) return;
            if (previousBoard != __instance) { previousBoard = __instance; scanTimer = 0f; }
            scanTimer -= Time.deltaTime;
            if (scanTimer > 0f) return;
            scanTimer = .15f;
            if (__instance.boardEntity?.plants == null || __instance.boardAction == null) return;
            var plants = __instance.boardEntity.plants;
            var sources = new List<Plant>();
            for (int i = 0; i < plants.Count; i++)
            {
                var plant = plants[i];
                if (Live(plant) && plant.thePlantType == Kind && plant.Active) sources.Add(plant);
            }
            foreach (var source in sources)
            {
                if (!Live(source) || source.thePlantRow < 0 || source.thePlantRow >= __instance.rowNum) continue;
                try
                {
                    FreezeNearby(__instance, source);
                    if (Obsiflower.BelowThreshold(source.thePlantHealth, source.thePlantMaxHealth)) Sacrifice(__instance, source);
                }
                catch (Exception e)
                {
                    if (diagnostics++ < 3) Plugin.Logger.LogWarning("[Obsiflower] Native effect failed: " + e);
                }
            }
        }
    }

    private static void FreezeNearby(Board board, Plant source)
    {
        if (CreateItem.Instance == null || board.columnNum <= 0) return;
        var zombies = Lawnf.GetAllZombies(false);
        if (zombies == null) return;
        for (int i = 0; i < zombies.Count; i++)
        {
            var target = zombies[i];
            if (!ColdestNativeContact.IsEnemy(target) || Math.Abs(target.theZombieRow - source.thePlantRow) > 2 ||
                !target.HasBuff(EffectType.Cold) || Frozen(target)) continue;
            int col = Lawnf.GetColumnFromX(target.ColliderCenter.x);
            if (col < 0 || col >= board.columnNum || Math.Abs(col - source.thePlantColumn) > 2) continue;
            var position = target.transform.position;
            NativeFlashpointEffects.Freeze(target, Obsiflower.FreezeDuration);
            // Immunity or an unsuccessful native freeze produces no reward;
            // a second Obsiflower sees the existing freeze and cannot double it.
            if (!ColdestNativeContact.IsEnemy(target) || !Frozen(target)) continue;
            // SmallSun is exactly Sundae-shroom's native item: 15 normally,
            // or 25 with the native Travel sun modifier.
            CreateItem.Instance.SetCoin(col, target.theZombieRow, (int)ItemType.SmallSun, 0, position);
        }
    }

    private static bool IsSupport(Plant plant) => TypeMgr.IsPot(plant.thePlantType) || TypeMgr.IsLily(plant.thePlantType) || plant.plantTag.potPlant;

    private static void Sacrifice(Board board, Plant source)
    {
        var plants = board.boardEntity.plants;
        var candidates = new List<Plant>();
        var seen = new HashSet<IntPtr>();
        for (int i = 0; i < plants.Count; i++)
        {
            var p = plants[i];
            if (!Live(p) || p.Pointer == source.Pointer || p.thePlantRow != source.thePlantRow || !seen.Add(p.Pointer)) continue;
            // Removing the pot/lily under this source could indirectly kill
            // Obsiflower; preserve only its own indispensable support.
            if (p.thePlantColumn == source.thePlantColumn && IsSupport(p)) continue;
            candidates.Add(p);
        }
        // Remove top layers before supports; native removal of a support may
        // otherwise cascade into other plants before each sacrifice is counted.
        candidates.Sort((a,b) => IsSupport(a).CompareTo(IsSupport(b)));
        int row = source.thePlantRow;
        int consumed = 0, refund = 0;
        foreach (var victim in candidates)
        {
            if (!Live(source) || !Live(victim) || victim.Pointer == source.Pointer) continue;
            var data = PlantDataManager.GetPlantData(victim.thePlantType);
            int price = data == null ? 0 : data.cost;
            RemoveVictim(victim);
            if (Live(victim)) continue;
            consumed++;
            refund += Obsiflower.Refund(price);
        }
        if (consumed == 0) return;
        if (refund > 0) board.SetSun((int)Math.Min(int.MaxValue, (long)board.theSun + refund));
        if (Live(source))
        {
            int heal = Math.Min(Obsiflower.Heal(source.thePlantMaxHealth, consumed), source.thePlantMaxHealth - source.thePlantHealth);
            if (heal > 0) source.Recover(heal, DamageType.Normal, true, false);
        }
        var jalapeno = PlantDataManager.GetPlantData(PlantType.Jalapeno);
        if (jalapeno != null && jalapeno.attackDamage > 0) FireLine(board.boardAction, row, jalapeno.attackDamage);
        Plugin.Logger.LogInfo("[Obsiflower] Sacrificed " + consumed + " plants; refunded " + refund + " sun; HP=" + (Live(source) ? source.thePlantHealth : 0));
    }

    private static IntPtr Resolve(Type type, string field, ref IntPtr cache)
    {
        if (cache != IntPtr.Zero) return cache;
        var info = type.GetField(field, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new MissingFieldException(type.FullName, field);
        cache = (IntPtr)info.GetValue(null)!;
        if (cache == IntPtr.Zero) throw new InvalidOperationException("Native metadata missing: " + field);
        return cache;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static unsafe void RemoveVictim(Plant victim)
    {
        // Use the ordinary native clean removal path rather than Unity object
        // deletion or forcing the victim's attack/detonation animation.
        var instance = IL2CPP.Il2CppObjectBaseToPtrNotNull(victim);
        var method = IL2CPP.il2cpp_object_get_virtual_method(instance,
            Resolve(typeof(Plant), BumpingIngredientRemoval.DieField, ref dieMethod));
        int reason = (int)Plant.DieReason.ByShovel;
        void** args = stackalloc void*[1]; args[0] = &reason;
        IntPtr exception = IntPtr.Zero;
        IL2CPP.il2cpp_runtime_invoke(method, instance, args, ref exception);
        Il2CppException.RaiseExceptionIfNecessary(exception);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static unsafe void FireLine(BoardAction action, int row, int damage)
    {
        var method = Resolve(typeof(BoardAction), NativeFlashpointEffects.FireField, ref fireMethod);
        byte no = 0, yes = 1; int report = Obsiflower.ID;
        void** args = stackalloc void*[7]; args[0] = &row; args[1] = &damage;
        args[2] = &no; args[3] = &no; args[4] = &yes; args[5] = null; args[6] = &report;
        IntPtr exception = IntPtr.Zero;
        IL2CPP.il2cpp_runtime_invoke(method, IL2CPP.Il2CppObjectBaseToPtrNotNull(action), args, ref exception);
        Il2CppException.RaiseExceptionIfNecessary(exception);
    }
}

