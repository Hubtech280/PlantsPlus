using System;
using System.Collections.Generic;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PlantsPlus.Core
{
    internal static class AuroraCabbageBootstrap
    {
        internal const int BulletID = 8098;
        internal const string Name = "Aurora Cabbage";
        internal const float MoonDuration = 30f;
        internal const float FreezeDuration = 4f;
        internal const int HealPerCabbage = 700;
        // Provisional interpretation pending user confirmation: six base Aurora hits / pulse.
        internal const int MoonDamagePerPulse = Plants.AuroraCabbage.BaseDamage * 6;
        internal static PlantType Kind => (PlantType)Plants.AuroraCabbage.ID;
        internal static BulletType Projectile => (BulletType)BulletID;
        private static bool registered;
        private static AssetBundle? bundle;
        private static GameObject? templateHolder, bulletTemplate;
        private static readonly HashSet<IntPtr> live = new();
        private static Lunar? enhancedMoon;
        private static Board? moonBoard;
        private static NightRoofMoonLight? auroraLight;
        private static double remaining, pulseClock;

        internal static bool IsAurora(Plant? plant) => !ReferenceEquals(plant, null) &&
            plant.Pointer != IntPtr.Zero && live.Contains(plant.Pointer);
        internal static void Track(Plant? plant) { if (!ReferenceEquals(plant, null) && plant.Pointer != IntPtr.Zero) live.Add(plant.Pointer); }
        internal static void Untrack(Plant? plant) { if (!ReferenceEquals(plant, null)) live.Remove(plant.Pointer); }

        internal static void OnStart()
        {
            if (registered) return;
            if (Enum.IsDefined(typeof(PlantType), Plants.AuroraCabbage.ID) || CustomCore.CustomPlantTypes.Contains(Kind) ||
                Enum.IsDefined(typeof(BulletType), BulletID) || CustomCore.CustomBullets.ContainsKey(Projectile))
                throw new InvalidOperationException("Aurora Cabbage ID collision.");
            bundle = CustomCore.GetAssetBundle(typeof(AuroraCabbageBootstrap).Assembly,
                "PlantsPlus.Resources.AssetBundles.auroracabbage");
            var prefab = bundle?.GetAsset<GameObject>("AuroraCabbagePrefab");
            var preview = bundle?.GetAsset<GameObject>("AuroraCabbagePreview");
            var visual = bundle?.GetAsset<GameObject>("AuroraCabbageProjectileVisual");
            if (bundle == null || prefab == null || preview == null || visual == null)
                throw new InvalidOperationException("Aurora Cabbage authored assets missing.");
            if (prefab.transform.Find("back/Cabbagepult_cabbage ") == null || prefab.transform.Find("back") == null)
                throw new InvalidOperationException("Authored Selene rig anchors missing.");
            V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, Name, "idle", "shoot", "super");
            prefab.tag = "Plant";
            preview.tag = "Preview";
            var stock = Resources.Load<GameObject>("bullet/prefabs/Bullet_lunarCabbage");
            var authored = visual.GetComponentInChildren<SpriteRenderer>(true);
            if (stock == null || authored == null || authored.sprite == null)
                throw new InvalidOperationException("Native lunar projectile or authored sprite missing.");
            templateHolder = new GameObject("[Fusion+] Aurora Cabbage Projectile Template");
            templateHolder.hideFlags = HideFlags.HideAndDontSave;
            templateHolder.SetActive(false);
            Object.DontDestroyOnLoad(templateHolder);
            bulletTemplate = Object.Instantiate(stock, templateHolder.transform);
            bulletTemplate.name = "Bullet_auroraCabbage";
            bulletTemplate.transform.localPosition = Vector3.zero;
            bulletTemplate.transform.localRotation = Quaternion.identity;
            var nativeBullet = bulletTemplate.GetComponent<Bullet>();
            var spriteNode = bulletTemplate.transform.Find("Sprite");
            var renderer = spriteNode == null ? null : spriteNode.GetComponent<SpriteRenderer>();
            if (nativeBullet == null || renderer == null || renderer.sprite == null)
                throw new InvalidOperationException("Native lunar projectile structure incompatible.");
            // Preserve the artist's world-space silhouette and the native collider,
            // impact particle, shadow and lob trajectory independently.
            var oldSize = renderer.sprite.bounds.size;
            var newSize = authored.sprite.bounds.size;
            float scale = Mathf.Max(oldSize.x, oldSize.y) / Mathf.Max(.001f, Mathf.Max(newSize.x, newSize.y));
            renderer.sprite = authored.sprite;
            renderer.transform.localScale *= scale;
            nativeBullet.theBulletType = Projectile;
            CustomCore.CustomBullets.Add(Projectile, bulletTemplate);
            int selene = (int)PlantType.UltimateLunarCabbage;
            NativePlantRegistration.Register(Plants.AuroraCabbage.ID, prefab, preview,
                new List<(int, int)> { (selene, Plants.SubzeroStar.ID), (Plants.SubzeroStar.ID, selene) },
                Plants.AuroraCabbage.AttackInterval, 0f, Plants.AuroraCabbage.BaseDamage,
                Plants.AuroraCabbage.Health, Plants.AuroraCabbage.CardRecharge,
                Plants.AuroraCabbage.CardCost, "LunarCabbage", Il2CppType.Of<Plants.AuroraCabbage>());
            registered = true;
            RegisterCategory();
            Plugin.Logger.LogInfo("[Aurora Cabbage] Registered | Ultimizer 6098 | lunar projectile 8098");
        }

        internal static void RegisterCategory()
        {
            if (!registered || !CustomCore.CustomPlants.ContainsKey(Kind)) return;
            if (!CustomCore.CustomUltimatePlants.Contains(Kind)) CustomCore.AddUltimatePlant(Kind);
            if (!CustomCore.CustomStrongUltimatePlants.ContainsKey(Kind))
                CustomCore.RegisterCustomStrongUltimatePlant(Kind, (int)TravelUnlocks.UltimateCabbage);
            if (!TravelDictionary.allStrongUltimtePlant.Contains(Kind)) TravelDictionary.allStrongUltimtePlant.Add(Kind);
            if (!TravelDictionary.PlantInfo.ContainsKey(Kind))
                TravelDictionary.PlantInfo.Add(Kind, new Il2CppSystem.ValueTuple<
                    Il2CppSystem.Nullable<PlantType>, Il2CppSystem.Object, Il2CppSystem.Object, bool>(
                    new Il2CppSystem.Nullable<PlantType>(Kind), null!, null!, true));
            else {var entry = TravelDictionary.PlantInfo[Kind]; entry.Item4 = true; TravelDictionary.PlantInfo[Kind] = entry;}
        }
        internal static void OnGameInit()
        {
            if (!registered) return;
            RegisterCategory();
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            if (prefabs != null && prefabs.ContainsKey(Kind)) Configure(prefabs[Kind]);
        }
        internal static void Configure(GameObject obj)
        {
            var plant = obj.GetComponent<Plant>();
            if (plant == null || plant.thePlantType != Kind) return;
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            var stock = prefabs != null && prefabs.ContainsKey(PlantType.UltimateLunarCabbage)
                ? prefabs[PlantType.UltimateLunarCabbage].GetComponent<Plant>() : null;
            if (stock != null)
            {
                plant.plantTag = stock.plantTag;
                if (stock.zombieLayer.value != 0) plant.zombieLayer = stock.zombieLayer;
                if (stock.bulletLayer.value != 0) plant.bulletLayer = stock.bulletLayer;
                if (stock.plantLayer.value != 0) plant.plantLayer = stock.plantLayer;
                if (stock.potLayer.value != 0) plant.potLayer = stock.potLayer;
            }
            if (plant.zombieLayer.value == 0) plant.zombieLayer = LayerMask.GetMask("Zombie");
            V11PlantsBootstrap.EnsureShooterRuntimeReferences(new Shooter(plant.Pointer), Name);
            var animator = obj.GetComponentInChildren<Animator>(true);
            if (animator != null) plant.anim = animator;
            var shoot = obj.transform.Find("back/Cabbagepult_cabbage ");
            if (shoot != null) plant.shoot = shoot;
            V11PlantsBootstrap.ApplyExactLocalAnimationController(obj, Name);
            foreach (var sprite in obj.GetComponentsInChildren<SpriteRenderer>(true))
                if (sprite.gameObject != obj && sprite.gameObject.name == "AuroraCabbagePreview") sprite.enabled = false;
        }

        // The native Thrower calls its GetBulletType virtual for each of the six
        // authored animation events. Do not generate any supplemental shots.
        [HarmonyPatch(typeof(LunarCabbage), "GetBulletType")]
        private static class NativeProjectile
        {
            [HarmonyPostfix] private static void Postfix(LunarCabbage __instance, ref BulletType __result)
            { if (IsAurora(__instance)) __result = Projectile; }
        }
        [HarmonyPatch(typeof(Bullet_lunarCabbage), "HitZombie")]
        private static class NativeHit
        {
            [HarmonyPrefix] private static void Prefix(Bullet_lunarCabbage __instance, Zombie __0, out bool __state)
            {
                __state = __instance.theBulletType == Projectile && __0 != null && __0.Alive && !__0.isMindControlled && !__0.isPreview;
            }
            [HarmonyPostfix] private static void Postfix(Zombie __0, bool __state)
            {
                if (__state && __0 != null && __0.Alive && __0.theHealth > 0) __0.SetFreeze(FreezeDuration, 0);
            }
        }

        private static void EmpowerNativeMoon(Board board)
        {
            var moon = Lunar.Instance;
            if (moon == null) return;
            // Keep the native Lunar singleton and lifecycle but display the exact
            // same board-anchored, softened Supernova as Moon Bloom. This avoids
            // clipping the native moon at its different stock world coordinates.
            if (moonBoard != board || auroraLight == null)
            {
                auroraLight?.Dispose();
                auroraLight = new NightRoofMoonLight(board);
            }
            var particle = moon.transform.Find("lunar");
            var star = moon.transform.Find("SolarStar");
            if (particle != null) particle.gameObject.SetActive(false);
            if (star != null) star.gameObject.SetActive(false);
            auroraLight.SetState(MoonLightKind.Summoned);
            enhancedMoon = moon;
            moonBoard = board;
            moon.red = false;
            moon.lifeTimer = MoonDuration;
            remaining = MoonDuration;
            pulseClock = 0f;
            Plugin.Logger.LogInfo("[Aurora Cabbage] Native Selene summon empowered for 30s | provisional moon damage=" + MoonDamagePerPulse + "/s.");
        }

        // The native 30-second global Solar/Lunar timer invokes Board.CreateLunar.
        // That routine allocates and concatenates the Selene and Red Lunar lists,
        // then triggers each plant's native super animation before creating the
        // singleton and playing its sound. Inject Aurora into that one allocated
        // list, never general Selene queries or the board's stored plant lists.
        [ThreadStatic] private static Board? nativeLunarCreation;
        [HarmonyPatch(typeof(Board), "CreateLunar")]
        private static class NativePeriodicMoon
        {
            [HarmonyPrefix] private static void Prefix(Board __instance, out Board? __state)
            {
                __state = nativeLunarCreation;
                nativeLunarCreation = __instance;
            }
            [HarmonyPostfix] private static void Postfix(Board __instance)
            {
                if (Board.Instance != __instance) return;
                var plants = Lawnf.GetAllPlants();
                if (plants == null) return;
                for (int i = 0; i < plants.Count; ++i)
                {
                    var plant = plants[i];
                    if (plant != null && !plant.dying && IsAurora(plant))
                    {
                        EmpowerNativeMoon(__instance);
                        break;
                    }
                }
            }
            [HarmonyFinalizer] private static Exception? Finalizer(Exception? __exception, Board? __state)
            {
                nativeLunarCreation = __state;
                return __exception;
            }
        }
        [HarmonyPatch(typeof(Lawnf), "GetPlants", new[] { typeof(PlantType), typeof(Board), typeof(bool) })]
        private static class NativePeriodicPlantList
        {
            [HarmonyPostfix] private static void Postfix(PlantType __0, Board __1, bool __2,
                Il2CppSystem.Collections.Generic.List<Plant> __result)
            {
                if (!__2 || __0 != PlantType.UltimateLunarCabbage || nativeLunarCreation == null ||
                    nativeLunarCreation != __1 || __result == null || Board.Instance != __1) return;
                var plants = Lawnf.GetAllPlants();
                if (plants == null) return;
                for (int i = 0; i < plants.Count; ++i)
                {
                    var plant = plants[i];
                    if (plant != null && !plant.dying && IsAurora(plant)) __result.Add(plant);
                }
            }
        }

        // Also preserve Selene's active coin super: native eligibility, animation,
        // caster self-heal, audio, and native Lunar creation/refresh.
        [HarmonyPatch(typeof(LunarCabbage), nameof(LunarCabbage.SuperSkill))]
        private static class NativeSuper
        {
            [HarmonyPostfix] private static void Postfix(LunarCabbage __instance, bool __result)
            {
                if (__result && IsAurora(__instance) && Board.Instance != null)
                    EmpowerNativeMoon(Board.Instance);
            }
        }

        // Native Money.ReinforcePlant hard-codes native plant IDs. Extend the
        // same Gold Bean UI/price/payment path for this custom native subclass.
        private const int SuperCoinCost = 1000;
        [HarmonyPatch(typeof(Money), nameof(Money.IsGoldPlant))]
        private static class NativeGoldEligibility
        {
            [HarmonyPostfix] private static void Postfix(PlantType __0, ref bool __result)
            { if (__0 == Kind) __result = true; }
        }
        [HarmonyPatch(typeof(Money), "GetSuperSkillCost")]
        private static class NativeGoldPrice
        {
            [HarmonyPostfix] private static void Postfix(PlantType __0, ref int __result)
            { if (__0 == Kind) __result = SuperCoinCost; }
        }
        [HarmonyPatch(typeof(Money), nameof(Money.ReinforcePlant))]
        private static class NativeGoldSuper
        {
            [HarmonyPrefix] private static bool Prefix(Money __instance, Plant __0)
            {
                if (!IsAurora(__0)) return true;
                if (!Plants.SuperaquaShroom.IsLiveBoardPlant(__0) || Board.Instance == null ||
                    GameAPP.theGameStatus != GameStatus.InGame) return false;
                if (Board.Instance.theMoney < SuperCoinCost)
                {
                    Shop.RecipeShop.Notice(LocalizationBridge.Select("需要1000金币。", "Requires 1000 coins.", "Il faut 1 000 pièces."));
                    return false;
                }
                if (new LunarCabbage(__0.Pointer).SuperSkill())
                    __instance.UsedEvent(__0.thePlantColumn, __0.thePlantRow, SuperCoinCost);
                return false;
            }
        }
        // A 30-second moon and the native 30-second board cycle end on the same
        // frame. Resolve the last pulse before the native board's singleton test,
        // so update ordering cannot skip an entire 30-second summon opportunity.
        [HarmonyPatch(typeof(Board), "MeteoriteUpdate")]
        private static class NativeLunarBoundary
        {
            [HarmonyPrefix] private static void Prefix(Board __instance)
            {
                if (enhancedMoon == null || moonBoard != __instance || Board.Instance != __instance ||
                    GameAPP.theGameStatus != GameStatus.InGame || Time.deltaTime <= 0f) return;
                if (__instance.solarCountDown > 0f && __instance.solarCountDown <= Time.deltaTime &&
                    remaining <= Time.deltaTime + .001f)
                    TickMoon(enhancedMoon, remaining);
            }
        }
        [HarmonyPatch(typeof(Lunar), "Update")]
        private static class EnhancedMoonUpdate
        {
            [HarmonyPrefix] private static bool Prefix(Lunar __instance)
            {
                if (enhancedMoon == null || enhancedMoon != __instance) return true;
                if (moonBoard == null || Board.Instance != moonBoard || GameAPP.theGameStatus == GameStatus.OutGame)
                {
                    if (Lunar.Instance == __instance) Lunar.Instance = null!;
                    auroraLight?.Dispose(); auroraLight = null;
                    enhancedMoon = null;
                    moonBoard = null;
                    Object.Destroy(__instance.gameObject);
                    return false;
                }
                if (GameAPP.theGameStatus != GameStatus.InGame || Time.deltaTime <= 0f) return false;
                TickMoon(__instance, Time.deltaTime);
                return false;
            }
        }
        private static void TickMoon(Lunar moon, double dt)
        {
            auroraLight?.SetState(MoonLightKind.Summoned);
            double step = Math.Min(dt, remaining);
            remaining -= step;
            pulseClock += step;
            while (pulseClock + .00001f >= 1f)
            {
                pulseClock -= 1f;
                HealPulse();
                DamagePulse();
            }
            moon.lifeTimer = (float)Math.Max(0, remaining);
            if (remaining <= 0f)
            {
                if (Lunar.Instance == moon) Lunar.Instance = null!;
                auroraLight?.Dispose(); auroraLight = null;
                enhancedMoon = null;
                moonBoard = null;
                Object.Destroy(moon.gameObject);
            }
        }
        private static void DamagePulse()
        {
            var zombies = Lawnf.GetAllZombies(false);
            if (zombies == null) return;
            Plant? source = null;
            var plants = Lawnf.GetAllPlants();
            for (int i = 0; plants != null && i < plants.Count; i++)
            {
                var p = plants[i];
                if (p != null && !p.dying && IsAurora(p)) { source = p; break; }
            }
            // Take a snapshot before damage may remove zombies from the native list.
            var victims = new List<Zombie>();
            for (int i = 0; i < zombies.Count; i++)
            {
                var z = zombies[i];
                if (z != null && z.Alive && !z.isMindControlled && !z.isPreview && z.theHealth > 0 && z.board == moonBoard)
                    victims.Add(z);
            }
            foreach (var z in victims)
            {
                if (z == null || !z.Alive || z.theHealth <= 0) continue;
                z.TakeDamage(MoonDamagePerPulse, source == null ? null! : source.ToIDamageMaker(), DamageType.Normal, Kind, false);
                if (z != null && z.Alive && z.theHealth > 0) z.SetFreeze(FreezeDuration, 0);
            }
        }
        private static void HealPulse()
        {
            var plants = Lawnf.GetAllPlants();
            if (plants == null) return;
            int count = 0;
            for (int i = 0; i < plants.Count; ++i)
            {
                var plant = plants[i];
                if (plant != null && !plant.dying && IsAurora(plant)) count++;
            }
            if (count < 1) return;
            int heal = count * HealPerCabbage;
            for (int i = 0; i < plants.Count; ++i)
            {
                var plant = plants[i];
                if (plant == null || plant.dying) continue;
                int missing = plant.thePlantMaxHealth - plant.thePlantHealth;
                if (missing > 0) plant.Recover(Math.Min(heal, missing), DamageType.Normal, true, false);
            }
        }
    }
}

namespace PlantsPlus.Plants
{
    public sealed class AuroraCabbage : MonoBehaviour
    {
        public const int ID = 6098;
        public const int BaseDamage = 800;
        public const int Health = 300;
        public const float AttackInterval = 2f;
        public const int CardCost = 1000;
        public const float CardRecharge = 60f;
        private Plant? owner;
        public AuroraCabbage(IntPtr pointer) : base(pointer) { }
        public void Start()
        {
            owner = GetComponent<Plant>();
            if (owner == null) return;
            AuroraCabbageBootstrap.Configure(gameObject);
            AuroraCabbageBootstrap.Track(owner);
        }
        public void OnEnable() { if (owner != null) AuroraCabbageBootstrap.Track(owner); }
        public void OnDisable() => AuroraCabbageBootstrap.Untrack(owner);
        public void OnDestroy() => AuroraCabbageBootstrap.Untrack(owner);
        public void Update()
        {
            if (owner != null && SuperaquaShroom.IsLiveBoardPlant(owner) && GameAPP.theGameStatus == GameStatus.InGame)
                MetadataPatchBootstrap.EnsureIceOdysseyGameplay();
        }
    }
}





