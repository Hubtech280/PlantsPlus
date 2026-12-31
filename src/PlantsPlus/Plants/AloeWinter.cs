using System;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class AloeWinterBootstrap
    {
        private const string Label = "Aloe Winter";
        private const string NativeControllerLabel = Label + " [native WaterAloes states]";
        private static bool registered;
        private static Sprite? miniCrystal;
        private static Sprite? largeCrystal;
        internal static void OnStart()
        {
            if (registered) return;
            var bundle = CustomCore.GetAssetBundle(typeof(AloeWinterBootstrap).Assembly,
                "PlantsPlus.Resources.AssetBundles.aloe_winter");
            var model = bundle?.GetAsset<GameObject>("Aloe Winter - Rig restaure");
            var preview = bundle?.GetAsset<GameObject>("WaterAloesPreview");
            if (model == null || preview == null) throw new InvalidOperationException("Aloe Winter restored rig or preview missing.");
            V11PlantsBootstrap.IsolateAnimationClips(bundle!, model, Label, "idle", "shoot");
            CaptureCrystalSprites(model);
            model.tag = "Plant";
            preview.tag = "Preview";
            int aloe = (int)PlantType.WaterAloes;
            int ice = (int)PlantType.IceShroom;
            NativePlantRegistration.Register(Plants.AloeWinter.ID, model, preview,
                new() { (aloe, ice), (ice, aloe) }, 1.5f, 0f, 20, 300, 7.5f, 0,
                "WaterAloes", Il2CppType.Of<Plants.AloeWinter>());
            // The native WaterAloes Ice-shroom event grants 14 + 1 snow charges, then
            // calls TryBeDisable; icePlant prevents that self-disable, without
            // blocking the charge or the freeze applied to other plants.
            if (!CustomCore.TypeMgrExtra.IsIcePlant.Contains((PlantType)Plants.AloeWinter.ID))
                CustomCore.TypeMgrExtra.IsIcePlant.Add((PlantType)Plants.AloeWinter.ID);
            registered = true;
        }

        internal static void OnGameInit()
        {
            if (!registered) return;
            var type = (PlantType)Plants.AloeWinter.ID;
            if (!CustomCore.TypeMgrExtra.IsIcePlant.Contains(type)) CustomCore.TypeMgrExtra.IsIcePlant.Add(type);
            if (TypeData.IcePlants != null && !TypeData.IcePlants.Contains(type)) TypeData.IcePlants.Add(type);
            if (TypeData.SnowPlants != null && !TypeData.SnowPlants.Contains(type)) TypeData.SnowPlants.Add(type);
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            var winter = (PlantType)Plants.AloeWinter.ID;
            if (prefabs != null && prefabs.ContainsKey(winter))
                ConfigureController(prefabs[winter]);
            var donor = PlantDataManager.GetPlantData(PlantType.WaterAloes);
            if (donor == null) return;
            if (CustomCore.CustomPlants.TryGetValue(type, out var custom))
            {
                CopyStats(donor, custom.PlantData);
                CustomCore.CustomPlants[type] = custom;
            }
            var live = PlantDataManager.PlantData_Modified;
            if (live != null && live.ContainsKey(type)) CopyStats(donor, live[type]);
        }

        // 4.3's WaterAloes is a SnowSources plant. CustomizeLib's custom-tag
        // builder sets icePlant but omits snowPlant; preserve both donor tags
        // when SetPlant initializes this exact fusion. TryBeDisable then awards
        // the additional native charge before declining the cold disable.
        [HarmonyPatch(typeof(TypeMgr), nameof(TypeMgr.GetPlantTag))]
        private static class PreserveSnowSourceTag
        {
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix(Plant __0)
            {
                if (__0 == null || __0.thePlantType != (PlantType)Plants.AloeWinter.ID) return;
                var tag = __0.plantTag;
                tag.snowPlant = true;
                tag.icePlant = true;
                __0.plantTag = tag;
            }
        }

        internal static void ConfigureController(GameObject obj)
        {
            var animator = obj.GetComponentInChildren<Animator>(true);
            if (animator == null || animator.runtimeAnimatorController?.name == NativeControllerLabel)
                return;
            // The authored controller contains both states and AnimShoot, but no
            // transitions. Use native WaterAloes state wiring with both authored clips.
            V11PlantsBootstrap.ApplyNativeShooterControllerWithLocalClips(obj, Label, PlantType.WaterAloes);
        }

        private static void CopyStats(PlantDataManager.PlantData from, PlantDataManager.PlantData to)
        {
            to.maxHealth = from.maxHealth;
            to.attackDamage = from.attackDamage;
            to.attackInterval = from.attackInterval;
            to.produceInterval = from.produceInterval;
            to.cd = from.cd;
            to.cost = from.cost;
        }

        private static void CaptureCrystalSprites(GameObject model)
        {
            foreach (var renderer in model.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (renderer == null || renderer.sprite == null) continue;
                if (renderer.gameObject.name == "water1" && renderer.sprite.name == "Aloe Winter Sprites_3")
                    miniCrystal = renderer.sprite;
                if (renderer.gameObject.name == "ice1" && renderer.sprite.name == "Aloe Winter Sprites_4")
                    largeCrystal = renderer.sprite;
            }

            if (miniCrystal == null || largeCrystal == null)
                Plugin.Logger.LogWarning("[Aloe Winter] Authored crystal sprite mapping is incomplete.");
        }

        private static bool IceType(BulletType kind) =>
            kind == BulletType.Bullet_iceBlock || kind == BulletType.Bullet_iceBlock_big;

        private static bool ReadCrystalBody(Bullet projectile, BulletType kind,
            out SpriteRenderer? body, out SpriteRenderer? stock)
        {
            body = projectile.transform.Find("Sprite")?.GetComponent<SpriteRenderer>();
            stock = null;
            var prefabs = GameAPP.resourcesManager?.bulletPrefabs;
            if (body == null || prefabs == null || !prefabs.TryGetValue(kind, out var factory) || factory == null)
                return false;
            stock = factory.transform.Find("Sprite")?.GetComponent<SpriteRenderer>();
            return stock != null && stock.sprite != null;
        }

        private static void PaintCrystal(Thrower owner, Bullet projectile)
        {
            if (owner.thePlantType != (PlantType)Plants.AloeWinter.ID || projectile == null) return;
            var kind = projectile.theBulletType;
            if (!IceType(kind)) return;
            Sprite? sprite = kind == BulletType.Bullet_iceBlock_big ? largeCrystal : miniCrystal;
            if (sprite == null || !ReadCrystalBody(projectile, kind, out var body, out var stock)) return;

            var size = sprite.bounds.size;
            var original = stock!.sprite.bounds.size;
            float replacementExtent = Mathf.Max(size.x, size.y);
            if (replacementExtent <= 0.0001f) return;
            float ratio = Mathf.Max(original.x, original.y) / replacementExtent;
            // Keep the native world-size envelope, root/collision and shadow intact.
            body!.sprite = sprite;
            body.transform.localScale = stock.transform.localScale * ratio;
        }

        [HarmonyPatch(typeof(Thrower), "Shoot1")]
        private static class CrystalShot1
        {
            [HarmonyPostfix]
            private static void Postfix(Thrower __instance, Bullet __result) =>
                PaintCrystal(__instance, __result);
        }

        [HarmonyPatch(typeof(Thrower), "Shoot2")]
        private static class CrystalShot2
        {
            [HarmonyPostfix]
            private static void Postfix(Thrower __instance, Bullet __result) =>
                PaintCrystal(__instance, __result);
        }

        [HarmonyPatch(typeof(CreateBullet), nameof(CreateBullet.SetBullet))]
        private static class ResetPooledCrystal
        {
            [HarmonyPostfix, HarmonyPriority(Priority.First)]
            private static void Postfix(BulletType theBulletType, Bullet __result)
            {
                if (__result == null || !IceType(theBulletType) ||
                    !ReadCrystalBody(__result, theBulletType, out var body, out var stock) ||
                    body!.sprite == null || (body.sprite != miniCrystal && body.sprite != largeCrystal))
                    return;

                body.sprite = stock!.sprite;
                body.transform.localScale = stock.transform.localScale;
            }
        }

        private const float LargeControlDuration = 4f;

        // Only Aloe Winter's charged crystal upgrades the stock impact. Remember the
        // source before vanilla may recycle the projectile in HitZombie.
        [HarmonyPatch(typeof(Bullet_iceBlock_big), nameof(Bullet_iceBlock_big.HitZombie))]
        private static class ChargedCrystalImpact
        {
            [HarmonyPrefix]
            private static void Prefix(Bullet_iceBlock_big __instance, out bool __state) =>
                __state = __instance.fromType == (PlantType)Plants.AloeWinter.ID;

            [HarmonyPostfix]
            private static void Postfix(Zombie __0, bool __state)
            {
                if (__state && __0 != null && __0.Alive)
                    ControlChargedTarget(__0);
            }
        }

        // Native freeze respects zombie-specific immunity. When a target rejects it,
        // use the existing timed soft-control path rather than changing the zombie class.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void ControlChargedTarget(Zombie target)
        {
            if (IsFrozen(target)) return;
            target.SetFreeze(LargeControlDuration, 10);
            if (!IsFrozen(target)) SlowResistantTarget(target);
        }

        private static bool IsFrozen(Zombie target) =>
            target.HasBuff(EffectType.Freeze) || target.HasBuff(EffectType.IceDoomFreeze);

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void SlowResistantTarget(Zombie target)
        {
            EffectManager.SetEffect(target, EffectType.Cold, LargeControlDuration, Plants.IcebergForcedSlow.SpeedMultiplier);
            var slow = target.GetComponent<Plants.IcebergForcedSlow>();
            if (slow == null) slow = target.gameObject.AddComponent<Plants.IcebergForcedSlow>();
            slow?.Refresh(target, LargeControlDuration);
        }

        // Keep WaterAloes' targeting, throw timing, charge gain/consumption and
        // animation. Native GetBulletType spends a charge before returning.
        // Capture the charge beforehand: its charged return is the small ice block.
        [HarmonyPatch(typeof(WaterAloes), nameof(WaterAloes.GetBulletType))]
        private static class ReplaceWaterProjectile
        {
            [HarmonyPrefix]
            private static void Prefix(WaterAloes __instance, out bool __state) =>
                __state = __instance.thePlantType == (PlantType)Plants.AloeWinter.ID && __instance.attributeCount > 0;

            [HarmonyPostfix]
            private static void Postfix(WaterAloes __instance, ref BulletType __result, bool __state)
            {
                if (__instance.thePlantType != (PlantType)Plants.AloeWinter.ID) return;
                if (__result != BulletType.Bullet_water && __result != BulletType.Bullet_water_big &&
                    __result != BulletType.Bullet_iceBlock && __result != BulletType.Bullet_iceBlock_big)
                    return;
                __result = AloeWinterRules.IsCharged(__state || __result == BulletType.Bullet_water_big,
                    __result == BulletType.Bullet_iceBlock_big)
                    ? BulletType.Bullet_iceBlock_big : BulletType.Bullet_iceBlock;
            }
        }
    }
}

namespace PlantsPlus.Plants
{
    public sealed class AloeWinter : MonoBehaviour
    {
        public const int ID = 7782;
        public AloeWinter(IntPtr pointer) : base(pointer) { }
        public void Start()
        {
            var aloe = GetComponent<WaterAloes>();
            if (aloe == null) return;
            Core.AloeWinterBootstrap.ConfigureController(gameObject);
            aloe.anim = GetComponent<Animator>();
            // Stock WaterAloesPrefab serializes Thrower.shoot to ice1. The native
            // component is attached at runtime, so the bundle cannot supply that link.
            var origin = transform.Find("ice1");
            if (origin != null)
                aloe.shoot = origin;
            else if (aloe.shoot == null)
                aloe.shoot = transform.Find("bone_1/water1") ?? transform;
        }
    }
}
