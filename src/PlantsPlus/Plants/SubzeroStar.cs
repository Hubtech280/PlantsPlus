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
    internal static class SubzeroStarBootstrap
    {
        internal const int BulletID = 8094;
        internal const string Name = "Subzero Star";
        internal const int BurstPerType = 50;
        internal const int ChargeKills = 100;
        internal static PlantType Kind => (PlantType)Plants.SubzeroStar.ID;
        internal static BulletType Chronofrost => (BulletType)BulletID;
        internal static GameObject? MeteorPrefab;
        private static GameObject? bulletTemplate;
        private static GameObject? templateHolder;
        private static AssetBundle? bundle;
        private static bool registered;
        private static bool statsLogged;
        private static bool hitErrorLogged;

        // Only track initialized companion instances. Native Plant.OnCreate is
        // invoked by GameAPP.Awake for internal templates whose native fields
        // are not yet safe to read. Never probe arbitrary Plant proxies here.
        private static readonly HashSet<IntPtr> livePointers = new();
        internal static void Track(Plant? p) { if (!ReferenceEquals(p,null) && p.Pointer != IntPtr.Zero) livePointers.Add(p.Pointer); }
        internal static void Untrack(Plant? p) { if (!ReferenceEquals(p,null)) livePointers.Remove(p.Pointer); }
        internal static bool IsSubzero(Plant? p) => !ReferenceEquals(p,null) && p.Pointer != IntPtr.Zero && livePointers.Contains(p.Pointer);

        internal static void OnStart()
        {
            if (registered) return;
            if (Enum.IsDefined(typeof(PlantType), Plants.SubzeroStar.ID) ||
                CustomCore.CustomPlantTypes.Contains(Kind) ||
                Enum.IsDefined(typeof(BulletType), BulletID) ||
                CustomCore.CustomBullets.ContainsKey(Chronofrost))
                throw new InvalidOperationException("Subzero Star ID collision.");

            bundle = CustomCore.GetAssetBundle(typeof(SubzeroStarBootstrap).Assembly,
                "PlantsPlus.Resources.AssetBundles.subzerostar");
            var prefab = bundle?.GetAsset<GameObject>("SubzeroStarPrefab");
            var preview = bundle?.GetAsset<GameObject>("SubzeroStarPreview");
            var authoredBullet = bundle?.GetAsset<GameObject>("SubzeroStarProjectile");
            MeteorPrefab = bundle?.GetAsset<GameObject>("SubzeroStarMeteor");
            if (prefab == null || preview == null || authoredBullet == null || MeteorPrefab == null)
                throw new InvalidOperationException("Subzero Star authored plant, preview, projectile or meteor missing.");
            if (prefab.transform.Find("MeteorSpawnPoint") == null)
                throw new InvalidOperationException("Subzero meteor animation origin missing.");

            V11PlantsBootstrap.IsolateAnimationClips(bundle!, prefab, Name, "idle", "shoot", "summon", "rotors");
            prefab.tag = "Plant"; preview.tag = "Preview";
            // Native Ice Star preview is 1.43 world units wide; this artwork is 3.61 units at scale 1.
            preview.transform.localScale = Vector3.one * .395f;
            prefab.transform.localPosition = Vector3.zero;
            prefab.transform.localRotation = Quaternion.identity;
            // The authored live model is undersized relative to ordinary Starfruit.
            // Scale the model, including its authored animation and placement origin, once.
            prefab.transform.localScale *= 1.15f;

            // Both the orbiting shot and its Chronofrost meteor fragments use a
            // private copy of the exact native Ice Star projectile. Its class,
            // collision, particles, child transforms, and movement remain
            // native. Never overwrite the shared native Ice Star prefab.
            var stock = Resources.Load<GameObject>("bullet/prefabs/Bullet_star_ice");
            var authoredRenderer = authoredBullet.GetComponentInChildren<SpriteRenderer>(true);
            if (stock == null || authoredRenderer == null || authoredRenderer.sprite == null)
                throw new InvalidOperationException("Native Ice Star template or Chronofrost sprite missing.");
            templateHolder = new GameObject("[Fusion+] Chronofrost Projectile Template");
            templateHolder.hideFlags = HideFlags.HideAndDontSave;
            templateHolder.SetActive(false);
            Object.DontDestroyOnLoad(templateHolder);
            bulletTemplate = Object.Instantiate(stock, templateHolder.transform);
            bulletTemplate.name = "Bullet_chronofrostStar";
            bulletTemplate.transform.localPosition = Vector3.zero;
            bulletTemplate.transform.localRotation = Quaternion.identity;
            var nativeBullet = bulletTemplate.GetComponent<Bullet>();
            var spriteNode = bulletTemplate.transform.Find("ProjectileStar");
            var sprite = spriteNode == null ? null : spriteNode.GetComponent<SpriteRenderer>();
            if (nativeBullet == null || sprite == null || sprite.sprite == null)
                throw new InvalidOperationException("Native Ice Star projectile structure incompatible.");
            var oldSize = sprite.sprite.bounds.size;
            var newSize = authoredRenderer.sprite.bounds.size;
            sprite.sprite = authoredRenderer.sprite;
            // Keep the native collision footprint visually legible despite the
            // artist's different pixels-per-unit; never stretch the art.
            float scale = Mathf.Max(oldSize.x, oldSize.y) / Mathf.Max(.001f, Mathf.Max(newSize.x, newSize.y));
            sprite.transform.localScale *= scale;
            nativeBullet.theBulletType = Chronofrost;
            CustomCore.CustomBullets.Add(Chronofrost, bulletTemplate);

            NativePlantRegistration.Register(Plants.SubzeroStar.ID, prefab, preview,
                new List<(int, int)> {
                    (Plants.ChronoFruit.ID, (int)PlantType.IceStar),
                    ((int)PlantType.IceStar, Plants.ChronoFruit.ID)
                },
                Plants.SubzeroStar.AttackInterval, 0f, Plants.SubzeroStar.FallbackDamage,
                Plants.SubzeroStar.Health, Plants.SubzeroStar.CardRecharge,
                Plants.SubzeroStar.CardCost, "IceStar", Il2CppType.Of<Plants.SubzeroStar>());
            registered = true;
            RegisterCategory();
            Plugin.Logger.LogInfo("[Subzero Star] Registered | strong Odyssey 6094 | Chronofrost projectile 8094");
        }

        internal static void RegisterCategory()
        {
            if(!registered || !CustomCore.CustomPlants.ContainsKey(Kind)) return;
            if (!CustomCore.TypeMgrExtra.UncrashablePlants.Contains(Kind)) CustomCore.TypeMgrExtra.UncrashablePlants.Add(Kind);
            if (!CustomCore.TypeMgrExtra.IsIcePlant.Contains(Kind)) CustomCore.TypeMgrExtra.IsIcePlant.Add(Kind);
            if(TypeData.IcePlants!=null&&!TypeData.IcePlants.Contains(Kind))TypeData.IcePlants.Add(Kind);
            if (!CustomCore.CustomUltimatePlants.Contains(Kind)) CustomCore.AddUltimatePlant(Kind);
            if (!CustomCore.CustomStrongUltimatePlants.ContainsKey(Kind))
                CustomCore.RegisterCustomStrongUltimatePlant(Kind, (int)TravelUnlocks.UltimateStar);
            if (!TravelDictionary.PlantInfo.ContainsKey(Kind))
                TravelDictionary.PlantInfo.Add(Kind, new Il2CppSystem.ValueTuple<
                    Il2CppSystem.Nullable<PlantType>, Il2CppSystem.Object, Il2CppSystem.Object, bool>(
                    new Il2CppSystem.Nullable<PlantType>(Kind), null!, null!, true));
            else {var entry=TravelDictionary.PlantInfo[Kind];entry.Item4=true;TravelDictionary.PlantInfo[Kind]=entry;}
            if (!TravelDictionary.allStrongUltimtePlant.Contains(Kind)) TravelDictionary.allStrongUltimtePlant.Add(Kind);
        }

        internal static void OnGameInit()
        {
            if (!registered) return;
            RegisterCategory();
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            if (prefabs != null && prefabs.ContainsKey(Kind)) Configure(prefabs[Kind]);
            // Copy actual native Ice Star cadence and attack, not the generic
            // default serialized on many plant prefabs. Strong card economics
            // are separate and follow native UltimateStar's card.
            var stock = PlantDataManager.GetPlantData(PlantType.IceStar);
            if (stock != null && CustomCore.CustomPlants.TryGetValue(Kind, out var custom))
            {
                var value = custom.PlantData;
                value.attackInterval = stock.attackInterval;
                value.attackDamage = stock.attackDamage;
                value.maxHealth = stock.maxHealth;
                custom.PlantData = value;
                CustomCore.CustomPlants[Kind] = custom;
                var modified = PlantDataManager.PlantData_Modified;
                if (modified != null && modified.ContainsKey(Kind))
                {
                    var live = modified[Kind];
                    live.attackInterval = stock.attackInterval;
                    live.attackDamage = stock.attackDamage;
                    live.maxHealth = stock.maxHealth;
                }
                if (!statsLogged)
                {
                    statsLogged = true;
                    Plugin.Logger.LogInfo("[Subzero Star] Native Ice Star attack " + stock.attackDamage +
                        " / " + stock.attackInterval + " s | HP " + stock.maxHealth);
                }
            }
        }

        internal static void Configure(GameObject obj)
        {
            var plant = obj.GetComponent<Plant>();
            if (plant == null || plant.thePlantType != Kind) return;
            var nativePrefabs = GameAPP.resourcesManager?.plantPrefabs;
            var stock = nativePrefabs != null && nativePrefabs.ContainsKey(PlantType.IceStar)
                ? nativePrefabs[PlantType.IceStar].GetComponent<Plant>() : null;
            if (stock != null)
            {
                plant.plantTag = stock.plantTag;
                if (stock.zombieLayer.value != 0) plant.zombieLayer = stock.zombieLayer;
                if (stock.bulletLayer.value != 0) plant.bulletLayer = stock.bulletLayer;
                if (stock.plantLayer.value != 0) plant.plantLayer = stock.plantLayer;
                if (stock.potLayer.value != 0) plant.potLayer = stock.potLayer;
            }
            if (plant.zombieLayer.value == 0) plant.zombieLayer = LayerMask.GetMask("Zombie");
            var shooter = new Shooter(plant.Pointer);
            V11PlantsBootstrap.EnsureShooterRuntimeReferences(shooter, Name);
            var shot = obj.GetComponentInChildren<Animator>(true);
            if (shot != null) plant.anim = shot;
            foreach (var t in obj.GetComponentsInChildren<Transform>(true))
                if (t.name == "ShootPoint") { plant.shoot = t; plant.shoot2 = t; break; }
            V11PlantsBootstrap.ApplyExactLocalAnimationController(obj, Name);
            HideAttachedPreview(obj);
        }

        // CustomizeLib attaches a rendered copy of the card preview to the live plant.
        // It is not the independent preview asset; disable only that child renderer.
        internal static void HideAttachedPreview(GameObject obj)
        {
            foreach(var sr in obj.GetComponentsInChildren<SpriteRenderer>(true))
                if(sr.gameObject!=obj && sr.gameObject.name=="SubzeroStarPreview")sr.enabled=false;
        }

        internal static bool BurstAvailable =>
            MeteorPrefab != null && CreateBullet.Instance != null &&
            GameAPP.resourcesManager?.bulletPrefabs != null &&
            GameAPP.resourcesManager.bulletPrefabs.ContainsKey(Chronofrost);

        // A narrow scope wraps only the native IceStar.Shoot1 invocation. It
        // changes its bullet factory selection, not its spiral coroutine,
        // search cone, animation timing, or ordinary Ice Star siblings.
        [ThreadStatic] private static Plant? nativeShotSource;
        [HarmonyPatch(typeof(IceStar), "Shoot1")]
        private static class NativeShot
        {
            [HarmonyPrefix] private static bool Prefix(IceStar __instance, ref Bullet? __result, out Plant? __state)
            {
                __state = nativeShotSource;
                if (!IsSubzero(__instance)) return true;
                var runtime = __instance.GetComponent<Plants.SubzeroStar>();
                if (runtime != null && runtime.Summoning) { __result = null; return false; }
                nativeShotSource = __instance;
                return true;
            }
            [HarmonyPostfix] private static void Postfix(IceStar __instance, Bullet? __result)
            {
                if (!IsSubzero(__instance) || __result == null) return;
                __result.from = __instance;
                __result.fromType = Kind;
                __result.Damage = __instance.attackDamage;
                __result.shootingLevel = __instance.shootingLevel;
            }
            [HarmonyFinalizer] private static Exception? Finalizer(Exception? __exception, Plant? __state)
            {
                nativeShotSource = __state;
                return __exception;
            }
        }

        [HarmonyPatch(typeof(CreateBullet), nameof(CreateBullet.SetBullet))]
        private static class ChronofrostFactory
        {
            [HarmonyPrefix] private static void Prefix(ref BulletType __3)
            {
                if (IsSubzero(nativeShotSource) && __3 == BulletType.Bullet_star_ice)
                    __3 = Chronofrost;
            }
        }

        [HarmonyPatch(typeof(Bullet_star_ice), "HitZombie")]
        private static class ChronofrostImpact
        {
            [HarmonyPrefix] private static void Prefix(Bullet_star_ice __instance, Zombie __0)
            {
                if (__instance == null || __instance.theBulletType != Chronofrost ||
                    __0 == null || !__0.Alive || __0.isMindControlled || __0.isPreview)
                    return;
                // The native ice projectile implementation still applies its
                // ordinary cold status and damage; add only portal status.
                try { Plants.NativeChronoshift.Apply(__0); }
                catch (Exception e)
                {
                    if (!hitErrorLogged) { hitErrorLogged = true; Plugin.Logger.LogError("[Subzero Star] Chronoshift failed: " + e); }
                }
            }
        }

        [HarmonyPatch(typeof(Plant), "PlantShootUpdate")]
        private static class SuspendNormalAttack
        {
            [HarmonyPrefix] private static bool Prefix(Plant __instance) =>
                !IsSubzero(__instance) || !(__instance.GetComponent<Plants.SubzeroStar>()?.Summoning ?? false);
        }

        // Use the player's native mouse path only. Plant.OnClicked is also
        // invoked by template probes and produces errors if globally wrapped.
        [HarmonyPatch(typeof(Mouse), "LeftClickWithNothing")]
        private static class MouseClick
        {
            [HarmonyPrefix] private static bool Prefix(Mouse __instance)
            {
                if (__instance == null || __instance.mouseItemType != MouseItemType.Nothing ||
                    GameAPP.theGameStatus != GameStatus.InGame) return true;
                var items = __instance.GetPlantsOnMouse();
                for (int i = 0; items != null && i < items.Count; i++)
                {
                    var p = items[i];
                    if (IsSubzero(p) && (p.GetComponent<Plants.SubzeroStar>()?.TrySummon() ?? false)) return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(Plant), nameof(Plant.KillZombie))]
        private static class NativeCredit
        {
            [HarmonyPostfix] private static void Postfix(Plant __instance, Zombie __0)
            {
                Credit(__instance, __0);
            }
        }

        [HarmonyPatch(typeof(Zombie), nameof(Zombie.TakeDamage), new Type[] {
            typeof(int), typeof(IDamageMaker), typeof(DamageType), typeof(PlantType), typeof(bool) })]
        private static class DirectCredit
        {
            [HarmonyPrefix] private static void Prefix(Zombie __instance, IDamageMaker __1, out Plant? __state)
            {
                __state = null;
                if (__instance == null || !__instance.Alive || __instance.theHealth <= 0 ||
                    __instance.isMindControlled || __1 == null) return;
                var p = __1.TryCast<Plant>() ?? __1.TryCast<Bullet>()?.from;
                if (IsSubzero(p)) __state = p;
            }
            [HarmonyPostfix] private static void Postfix(Zombie __instance, Plant? __state)
            {
                if (__state != null && (!__instance.Alive || __instance.theHealth <= 0))
                    Credit(__state, __instance);
            }
        }

        private static void Credit(Plant? p, Zombie victim)
        {
            if (IsSubzero(p) && victim != null && !victim.isMindControlled && !victim.isPreview)
                p!.GetComponent<Plants.SubzeroStar>()?.RecordKill(victim);
        }
    }

    // Independently testable burst composition, charge spending and angles.
    internal static class SubzeroStarRules
    {
        internal const int RequiredKills = 100;
        internal const int StarsPerType = 50;
        internal static bool CanSummon(int kills, bool busy) => kills >= RequiredKills && !busy;
        internal static int Spend(int kills) => Math.Max(0, kills - RequiredKills);
        internal static bool IsChronofrost(int fragment) => (fragment & 1) != 0;
        internal static float Angle(int fragment) => 360f * fragment / (2 * StarsPerType);
    }
}

namespace PlantsPlus.Plants
{
    public sealed class SubzeroStar : MonoBehaviour
    {
        public const int ID = 6094;
        public const int FallbackDamage = 20;
        public const float AttackInterval = 1.5f;
        public const int Health = 300;
        public const int CardCost = 475;
        public const float CardRecharge = 90f;

        private Plant? plant;
        private int pendingKills;
        private int lastVictimFrame = -1;
        private readonly HashSet<int> frameVictims = new();
        private HealthSlider? registeredSlider;
        private bool summoning, launchEmitted, observedState;
        private float castElapsed;
        private bool errorLogged;
        public SubzeroStar(IntPtr pointer) : base(pointer) { }
        internal bool Summoning => summoning;
        internal int PendingKills => pendingKills;

        public void Start()
        {
            plant = GetComponent<Plant>();
            if (plant != null)
            {
                SubzeroStarBootstrap.Configure(gameObject);
                ResetCharge();
                SubzeroStarBootstrap.Track(plant);
            }
        }

        public void OnEnable() => SubzeroStarBootstrap.Track(plant);
        public void OnDestroy() => SubzeroStarBootstrap.Untrack(plant);

        public void OnDisable()
        {
            SubzeroStarBootstrap.Untrack(plant);
            registeredSlider = null;
            summoning = false;
            launchEmitted = false;
            observedState = false;
            castElapsed = 0f;
        }

        internal void ResetCharge()
        {
            pendingKills = 0;
            frameVictims.Clear();
            lastVictimFrame = -1;
            summoning = false;
            launchEmitted = false;
            observedState = false;
            castElapsed = 0f;
            errorLogged = false;
            registeredSlider?.UpdateText();
        }
        private string ChargeText() => pendingKills.ToString();

        internal void RecordKill(Zombie victim)
        {
            if (victim == null) return;
            if (lastVictimFrame != Time.frameCount)
            {
                frameVictims.Clear();
                lastVictimFrame = Time.frameCount;
            }
            if (!frameVictims.Add(victim.GetInstanceID())) return;
            if (pendingKills < int.MaxValue) pendingKills++;
            registeredSlider?.UpdateText();
            if (pendingKills == 100)
                Plugin.Logger.LogInfo("[Subzero Star] 100 personal kills; meteor ready.");
        }

        public void Update()
        {
            if (plant == null || !SuperaquaShroom.IsLiveBoardPlant(plant) ||
                GameAPP.theGameStatus != GameStatus.InGame) return;
            MetadataPatchBootstrap.EnsureIceOdysseyGameplay();
            if (plant.healthSlider != null && plant.healthSlider != registeredSlider &&
                plant.RegisterText(new Color(.5f, .9f, 1f), new Func<string>(ChargeText)) != null)
                registeredSlider = plant.healthSlider;
            if (!summoning || plant.anim == null || Time.deltaTime <= 0f) return;
            castElapsed += Time.deltaTime;
            var info = plant.anim.GetCurrentAnimatorStateInfo(0);
            bool playing = info.IsName("summon") || info.IsName("Base Layer.summon");
            if (playing) observedState = true;
            if (!playing && (observedState || castElapsed > .75f))
            {
                if (!launchEmitted && !errorLogged)
                {
                    errorLogged = true;
                    Plugin.Logger.LogError("[Subzero Star] Summon ended without authored AnimSummon; charge retained.");
                }
                summoning = false;
                castElapsed = 0f;
            }
        }

        internal bool TrySummon()
        {
            plant ??= GetComponent<Plant>();
            if (plant == null || !SuperaquaShroom.IsLiveBoardPlant(plant) ||
                !plant.Active || GameAPP.theGameStatus != GameStatus.InGame ||
                !SubzeroStarRules.CanSummon(pendingKills, summoning) ||
                !SubzeroStarBootstrap.BurstAvailable || plant.anim == null)
                return false;
            var state = Animator.StringToHash("Base Layer.summon");
            if (!plant.anim.HasState(0, state))
            {
                if (!errorLogged) { errorLogged = true; Plugin.Logger.LogError("[Subzero Star] Authored summon state missing."); }
                return false;
            }

            summoning = true;
            launchEmitted = false;
            observedState = false;
            castElapsed = 0f;
            plant.anim.ResetTrigger("shoot");
            plant.anim.Play(state, 0, 0f);
            return true;
        }

        // Authored Mealonstorm-derived summon event. Reserve and spend only
        // when the separate meteor has actually been created, never on click.
        public void AnimSummon()
        {
            if (!summoning || launchEmitted || plant == null ||
                !SuperaquaShroom.IsLiveBoardPlant(plant) ||
                !SubzeroStarBootstrap.BurstAvailable) return;
            var anchor = transform.Find("MeteorSpawnPoint");
            if (anchor == null) return;
            GameObject? meteor = null;
            try
            {
                meteor = Object.Instantiate(SubzeroStarBootstrap.MeteorPrefab!,
                    anchor.position, Quaternion.identity);
                var controller = meteor.AddComponent<SubzeroMeteor>();
                controller.Begin(plant, anchor.position);
                launchEmitted = true;
                pendingKills = SubzeroStarRules.Spend(pendingKills);
                registeredSlider?.UpdateText();
                Plugin.Logger.LogInfo("[Subzero Star] Authored AnimSummon launched meteor; remaining kills " + pendingKills);
            }
            catch (Exception e)
            {
                if (meteor != null) Object.Destroy(meteor);
                if (!errorLogged) { errorLogged = true; Plugin.Logger.LogError("[Subzero Star] Meteor launch failed; charge retained: " + e); }
            }
        }
    }

    // A real independent meteor instance uses the artist's prefab. It rises
    // from the actual spawn marker, then falls toward a fixed field position
    // and splits. It never keeps a meteor sprite attached to the plant.
    public sealed class SubzeroMeteor : MonoBehaviour
    {
        private Plant? source;
        private Board? board;
        private Vector3 origin, apex, target;
        private int row, chronofrostDamage, iceDamage, shootingLevel;
        private Team team;
        private float elapsed;
        private bool initialized, released;
        public SubzeroMeteor(IntPtr pointer) : base(pointer) { }

        internal void Begin(Plant owner, Vector3 start)
        {
            source = owner;
            board = owner.board ?? Board.Instance;
            if (board == null) throw new InvalidOperationException("Meteor board missing.");
            origin = start;
            row = owner.thePlantRow;
            chronofrostDamage = Math.Max(1, owner.attackDamage);
            iceDamage = PlantDataManager.GetPlantData(PlantType.IceStar)?.attackDamage ?? SubzeroStar.FallbackDamage;
            shootingLevel = owner.shootingLevel;
            team = owner.Team;
            // Choose one live enemy on the same board at launch. This is a
            // single destination, not a homing missile; an empty board falls
            // back to the original plant's tile.
            target = owner.transform.position + new Vector3(0f, .4f, 0f);
            var targetOrigin = target;
            var enemies = Lawnf.GetAllZombies(false);
            float best = float.MaxValue;
            for (int i = 0; enemies != null && i < enemies.Count; i++)
            {
                var z = enemies[i];
                if (z == null || !z.Alive || z.isMindControlled || z.isPreview ||
                    z.theHealth <= 0 || z.board != board) continue;
                float distance = (z.transform.position - targetOrigin).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                target = z.transform.position + new Vector3(0f, .4f, 0f);
                row = z.theZombieRow;
            }

            apex = target + new Vector3(-2.2f, 4.5f, 0f);
            var visual = GetComponentInChildren<SpriteRenderer>(true);
            if (visual != null)
            {
                // Inherit the active plant's board sorting layer, but render
                // the separate meteor above local plant artwork.
                var plantVisual = owner.GetComponentInChildren<SpriteRenderer>(true);
                if (plantVisual != null) visual.sortingLayerID = plantVisual.sortingLayerID;
                visual.sortingOrder = 50;
            }
            initialized = true;
        }

        public void Update()
        {
            if (!initialized || released) return;
            if (board == null || board != Board.Instance || GameAPP.theGameStatus == GameStatus.OutGame)
            {
                Object.Destroy(gameObject);
                return;
            }
            if (GameAPP.theGameStatus != GameStatus.InGame || Time.deltaTime <= 0f) return;
            const float ascent = .35f;
            const float descent = .65f;
            elapsed += Time.deltaTime;
            Vector3 next;
            if (elapsed < ascent)
            {
                float t = Mathf.Clamp01(elapsed / ascent);
                next = Vector3.Lerp(origin, apex, 1f - (1f - t) * (1f - t));
            }
            else
            {
                float t = Mathf.Clamp01((elapsed - ascent) / descent);
                next = Vector3.Lerp(apex, target, t * t);
            }
            Vector3 movement = next - transform.position;
            if (movement.sqrMagnitude > .000001f)
            {
                // Existing artist comet points down-right (-45 degrees).
                transform.rotation = Quaternion.Euler(0, 0,
                    Mathf.Atan2(movement.y, movement.x) * Mathf.Rad2Deg + 45f);
            }
            transform.position = next;
            if (elapsed < ascent + descent) return;

            released = true;
            try { Release(); }
            catch (Exception e) { Plugin.Logger.LogError("[Subzero Star] Meteor fragmentation failed: " + e); }
            finally { Object.Destroy(gameObject); }
        }

        private void Release()
        {
            var factory = CreateBullet.Instance;
            if (factory == null) throw new InvalidOperationException("Meteor bullet factory missing.");
            int ice = 0, chrono = 0;
            for (int i = 0; i < SubzeroStarRules.StarsPerType * 2; i++)
            {
                bool frost = SubzeroStarRules.IsChronofrost(i);
                float angle = SubzeroStarRules.Angle(i);
                var bullet = factory.SetBullet(target.x, target.y, row,
                    frost ? SubzeroStarBootstrap.Chronofrost : BulletType.Bullet_star_ice,
                    BulletMoveWay.Free, false);
                if (bullet == null) continue;
                bullet.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                bullet.from = source != null ? source : null!;
                bullet.fromType = SubzeroStarBootstrap.Kind;
                bullet.Team = team;
                bullet.shootingLevel = shootingLevel;
                bullet.Damage = frost ? chronofrostDamage : iceDamage;
                if (frost) chrono++; else ice++;
            }
            Plugin.Logger.LogInfo("[Subzero Star] Meteor fragmented | Ice Star=" + ice + " | Chronofrost Star=" + chrono);
            if (ice != SubzeroStarRules.StarsPerType || chrono != SubzeroStarRules.StarsPerType)
                Plugin.Logger.LogError("[Subzero Star] Native pool rejected some meteor fragments.");
        }
    }
}


