using System;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Plants;

public static class Snowweed
{
    public const int ID = 791;
}

public static class IcyLithops
{
    public const int ID = 796;
}

// Both fusions retain their native attack logic and merely add the ordinary
// cold status on contact. It is not the hard immobilization of Ice-shroom.
internal static class ColdestNativeContact
{
    internal const float ColdSeconds = 10f;
    internal static bool IsEnemy(Zombie? z) => z != null && z.Alive && !z.isPreview &&
        !z.isMindControlled && z.theHealth > 0;

    internal static void Chill(Zombie z)
    {
        if (GameAPP.theGameStatus == GameStatus.InGame && IsEnemy(z))
            z.SetCold(ColdSeconds, 0, false);
    }

    internal static void RefreshStats(PlantType kind, PlantType native)
    {
        if (!CustomCore.CustomPlants.TryGetValue(kind, out var custom)) return;
        var stock = PlantDataManager.GetPlantData(native);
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
        CustomCore.CustomPlants[kind] = custom;
        var live = PlantDataManager.PlantData_Modified;
        if (live != null && live.ContainsKey(kind)) Copy(live[kind]);
    }

    internal static Plant? PrepareNativePlant(Plant plant, PlantType native, string label)
    {
        var prefabs = GameAPP.resourcesManager?.plantPrefabs;
        var nativePrefab = prefabs != null && prefabs.ContainsKey(native) ? prefabs[native] : null;
        var stock = nativePrefab?.GetComponent<Plant>();
        var controller = nativePrefab?.GetComponentInChildren<Animator>(true)?.runtimeAnimatorController;
        V11PlantsBootstrap.ApplyLocalAnimationController(plant.gameObject, label, controller);
        plant.anim = plant.GetComponentInChildren<Animator>(true);
        if (plant.axis == null)
            plant.axis = plant.transform.Find("Shadow") ?? plant.transform;
        if (stock != null)
        {
            plant.plantTag = stock.plantTag;
            if (plant.bulletLayer.value == 0 && stock.bulletLayer.value != 0)
                plant.bulletLayer = stock.bulletLayer;
        }
        EnsureDetectionMask(plant);
        return stock;
    }

    internal static void EnsureDetectionMask(Plant plant)
    {
        if (plant.zombieLayer.value != 0) return;
        int nativeMask = LayerMask.GetMask("Zombie");
        if (nativeMask == 0) throw new InvalidOperationException("Native Zombie physics layer missing.");
        plant.zombieLayer = nativeMask;
    }
}

internal static class SnowweedBootstrap
{
    private const string Label = "Snowweed";
    private static PlantType Kind => (PlantType)Snowweed.ID;
    private static bool registered;

    internal static void OnStart()
    {
        if (registered) return;
        if (Enum.IsDefined(typeof(PlantType), Snowweed.ID))
            throw new InvalidOperationException("Snowweed ID collides with native PlantType.");
        var bundle = CustomCore.GetAssetBundle(typeof(SnowweedBootstrap).Assembly,
            "PlantsPlus.Resources.AssetBundles.snowweed");
        var prefab = bundle?.GetAsset<GameObject>("TumbleSnowPrefab");
        var preview = bundle?.GetAsset<GameObject>("TumbleSnowPreview");
        if (bundle == null || prefab == null || preview == null)
            throw new InvalidOperationException("Snowweed prefab or preview missing.");
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, Label, "idle", "walk", "rolling");
        prefab.tag = "Plant";
        preview.tag = "Preview";
        int tumble = (int)PlantType.TumbleSnow, ice = (int)PlantType.IceShroom;
        NativePlantRegistration.Register(Snowweed.ID, prefab, preview,
            new() { (tumble, ice), (ice, tumble) }, 1f, 0f, 20, 300, 15f, 50, "TumbleSnow");
        registered = true;
    }

    internal static void OnGameInit() { if (registered) ColdestNativeContact.RefreshStats(Kind, PlantType.TumbleSnow); }

    [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
    private static class NativeStats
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
            var stock = ColdestNativeContact.PrepareNativePlant(__instance, PlantType.TumbleSnow, Label);
            // Native AttackZombie emits its impact at Plant.shoot (offset 0xB0).
            // Native serialized prefab maps this field to its body child;
            // the authored prefab has that child but no native MonoBehaviour.
            BindImpactOrigin(__instance);
            if (__instance.moveSpeed <= 0f && stock != null && stock.moveSpeed > 0f)
                __instance.moveSpeed = stock.moveSpeed;
            if (__instance.attributeSpeed <= 0f && stock != null && stock.attributeSpeed > 0f)
                __instance.attributeSpeed = stock.attributeSpeed;
        }
    }

    private static void BindImpactOrigin(Plant plant)
    {
        if (plant.shoot != null) return;
        plant.shoot = plant.transform.Find("body");
        if (plant.shoot == null)
            throw new InvalidOperationException("Snowweed native impact origin (body) is missing.");
    }

    // TumbleSnow declares this native override; it already handles the walker
    // collision / attack cycle. Hook it directly rather than imitating rolling.
    [HarmonyPatch(typeof(TumbleSnow), "AttackZombie", new[] { typeof(Zombie) })]
    private static class NativeAttack
    {
        [HarmonyPrefix]
        private static void Prefix(TumbleSnow __instance)
        {
            if (__instance.thePlantType == Kind) BindImpactOrigin(__instance);
        }

        [HarmonyPostfix]
        private static void Postfix(TumbleSnow __instance, Zombie __0, bool __runOriginal)
        {
            if (__runOriginal && __instance.thePlantType == Kind)
                ColdestNativeContact.Chill(__0);
        }
    }
}

internal static class IcyLithopsBootstrap
{
    private const string Label = "Icy Lithops";
    private static PlantType Kind => (PlantType)IcyLithops.ID;
    private static bool registered;

    internal static void OnStart()
    {
        if (registered) return;
        if (Enum.IsDefined(typeof(PlantType), IcyLithops.ID))
            throw new InvalidOperationException("Icy Lithops ID collides with native PlantType.");
        var bundle = CustomCore.GetAssetBundle(typeof(IcyLithopsBootstrap).Assembly,
            "PlantsPlus.Resources.AssetBundles.icy_lithops");
        var prefab = bundle?.GetAsset<GameObject>("IcyLithopsPrefab");
        var preview = bundle?.GetAsset<GameObject>("IcyLithopsPreview");
        if (bundle == null || prefab == null || preview == null)
            throw new InvalidOperationException("Icy Lithops prefab or preview missing.");
        var weapon = prefab.transform.Find("Weapon");
        if (weapon == null || weapon.Find("spike") == null || weapon.Find("snow") == null)
            throw new InvalidOperationException("Icy Lithops authored Weapon rig missing.");
        V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, Label, "idle", "shoot");
        prefab.tag = "Plant";
        preview.tag = "Preview";
        int lithops = (int)PlantType.Lichen, ice = (int)PlantType.IceShroom;
        NativePlantRegistration.Register(IcyLithops.ID, prefab, preview,
            new() { (lithops, ice), (ice, lithops) }, 1.5f, 0f, 20, 300, 15f, 150, "Lichen");
        registered = true;
    }

    internal static void OnGameInit() { if (registered) ColdestNativeContact.RefreshStats(Kind, PlantType.Lichen); }

    [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
    private static class NativeStats
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix() => OnGameInit();
    }

    private static void SetWeapon(Lichen plant)
    {
        var weapon = plant.transform.Find("Weapon");
        if (weapon == null) throw new InvalidOperationException("Icy Lithops live Weapon missing.");
        plant.weapon = weapon.gameObject;
    }

    [HarmonyPatch(typeof(Plant), nameof(Plant.Start))]
    private static class NativeStart
    {
        [HarmonyPrefix]
        private static void Prefix(Plant __instance)
        {
            if (__instance.thePlantType != Kind) return;
            ColdestNativeContact.PrepareNativePlant(__instance, PlantType.Lichen, Label);
            // Awake initializes the native attribute clock; repair missing values
            // only, preserving the valid live mask and any legitimate buffs.
            if (__instance.attributeCountdown <= 0f) __instance.attributeCountdown = 1f;
            if (__instance.attributeSpeed <= 0f) __instance.attributeSpeed = 1f;
            var lichen = __instance.TryCast<Lichen>();
            if (lichen != null) SetWeapon(lichen);
        }
    }

    [HarmonyPatch(typeof(Lichen), "AttributeEvent")]
    private static class NativeAttributeTick
    {
        [HarmonyPrefix]
        private static void Prefix(Lichen __instance)
        {
            if (__instance.thePlantType == Kind) ColdestNativeContact.EnsureDetectionMask(__instance);
        }
    }

    [HarmonyPatch(typeof(Lichen), "SummonWeapon", new[] { typeof(Zombie) })]
    private static class NativeSummon
    {
        [HarmonyPrefix]
        private static void Prefix(Lichen __instance)
        {
            if (__instance.thePlantType == Kind) SetWeapon(__instance);
        }
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.TakeDamage), new[] {
        typeof(int), typeof(IDamageMaker), typeof(DamageType), typeof(PlantType), typeof(bool) })]
    private static class NativeContact
    {
        [HarmonyPrefix]
        private static void Prefix(Zombie __instance, int __0, IDamageMaker __1,
            PlantType __3, out bool __state)
        {
            __state = false;
            if (__0 <= 0 || !ColdestNativeContact.IsEnemy(__instance) ||
                GameAPP.theGameStatus != GameStatus.InGame) return;
            var source = __1?.TryCast<Plant>();
            __state = source != null ? source.thePlantType == Kind : __3 == Kind;
        }

        [HarmonyPostfix]
        private static void Postfix(Zombie __instance, bool __state, bool __runOriginal)
        {
            if (__state && __runOriginal) ColdestNativeContact.Chill(__instance);
        }
    }
}

