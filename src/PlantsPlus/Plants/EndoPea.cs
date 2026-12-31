using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using Il2CppPlaceRule;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class EndoPeaBootstrap
    {
        internal const string Label = "Endo-pea";
        internal const int ShotLimit = 10;
        private static readonly PlantType Kind = (PlantType)Plants.EndoPea.ID;
        private const BulletType ShotType = BulletType.Bullet_firePea_yellow;
        private static bool registered;
        private static Texture2D? bodyTexture;
        private static readonly Texture2D?[] trailTextures = new Texture2D?[3];

        internal static void OnStart()
        {
            if (registered) return;
            if (Enum.IsDefined(typeof(PlantType), Plants.EndoPea.ID) ||
                CustomCore.CustomPlants.ContainsKey(Kind))
                throw new InvalidOperationException("Endo-pea plant ID collision");
            var bundle = CustomCore.GetAssetBundle(typeof(EndoPeaBootstrap).Assembly,
                "PlantsPlus.Resources.AssetBundles.endo_pea");
            var model = bundle?.GetAsset<GameObject>("Endo-peaPrefab");
            var preview = bundle?.GetAsset<GameObject>("Endo-peaPreview");
            if (model == null || preview == null) throw new InvalidOperationException("Endo-pea models unavailable");
            V11PlantsBootstrap.IsolateAnimationClips(bundle!, model, Label, "idle", "shoot");
            CorrectArtworkScale(model, preview);
            model.tag = "Plant";
            preview.tag = "Preview";
            NativePlantRegistration.Register(Plants.EndoPea.ID, model, preview,
                new List<(int,int)> {
                    ((int)PlantType.EndoFlame, (int)PlantType.Peashooter),
                    ((int)PlantType.Peashooter, (int)PlantType.EndoFlame)
                }, 1.5f, 0, 20, 300, 7.5f, 100, "Shooter", Il2CppType.Of<Plants.EndoPea>());
            LoadTextures();
            registered = true;
        }

        // The authored rig was reduced by approximately 1/1.3 relative to the
        // Peashooter, but retained the same native-sized interaction colliders.
        // Scale the complete artwork and its animated muzzle together. Adjust
        // both root colliders inversely to preserve their original world bounds.
        private const float ArtworkScale = 1.3f;

        private static void CorrectArtworkScale(GameObject model, GameObject preview)
        {
            var originalScale = model.transform.localScale;
            model.transform.localScale = new Vector3(originalScale.x * ArtworkScale,
                originalScale.y * ArtworkScale, originalScale.z);
            foreach (var collider in model.GetComponents<BoxCollider2D>())
            {
                collider.size /= ArtworkScale;
                collider.offset /= ArtworkScale;
            }
            var previewScale = preview.transform.localScale;
            preview.transform.localScale = new Vector3(previewScale.x * ArtworkScale,
                previewScale.y * ArtworkScale, previewScale.z);
            Plugin.Logger.LogInfo($"[{Label}] Artwork enlarged {ArtworkScale:F2}x; root {originalScale.x:F3}->{model.transform.localScale.x:F3}; interaction collider world bounds preserved.");
        }

        internal static void OnGameInit()
        {
            if (!registered) return;
            var donor = PlantDataManager.GetPlantData(PlantType.Peashooter);
            if (donor != null && CustomCore.CustomPlants.TryGetValue(Kind, out var custom))
            {
                var stats = custom.PlantData;
                stats.cost = donor.cost;
                stats.cd = donor.cd;
                stats.attackDamage = donor.attackDamage;
                stats.attackInterval = donor.attackInterval;
                stats.maxHealth = donor.maxHealth;
                custom.PlantData = stats;
                CustomCore.CustomPlants[Kind] = custom;
                var live = PlantDataManager.GetPlantData(Kind);
                if (live != null)
                {
                    live.cost = stats.cost;
                    live.cd = stats.cd;
                    live.attackDamage = stats.attackDamage;
                    live.attackInterval = stats.attackInterval;
                    live.maxHealth = stats.maxHealth;
                }
            }
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            if (prefabs != null && prefabs.ContainsKey(Kind)) Configure(prefabs[Kind]);
        }

        internal static void Configure(GameObject obj)
        {
            var shooter = obj.GetComponent<Shooter>();
            if (shooter == null || shooter.thePlantType != Kind) return;
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            if (prefabs != null && prefabs.ContainsKey(PlantType.Peashooter))
            {
                var donor = prefabs[PlantType.Peashooter].GetComponent<Plant>();
                if (donor != null)
                {
                    shooter.plantTag = donor.plantTag;
                    if (donor.zombieLayer.value != 0) shooter.zombieLayer = donor.zombieLayer;
                    if (donor.plantLayer.value != 0) shooter.plantLayer = donor.plantLayer;
                    if (donor.bulletLayer.value != 0) shooter.bulletLayer = donor.bulletLayer;
                    if (donor.potLayer.value != 0) shooter.potLayer = donor.potLayer;
                }
            }
            if (shooter.zombieLayer.value == 0) shooter.zombieLayer = LayerMask.GetMask(new[]{"Zombie"});
            V11PlantsBootstrap.EnsureShooterRuntimeReferences(shooter, Label);
            V11PlantsBootstrap.ApplyNativeShooterControllerWithLocalClips(obj, Label, PlantType.Peashooter);
        }

        [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
        private static class AfterStats
        {
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix() { if (registered) OnGameInit(); }
        }

        // Reuse the native fire pea's movement, impact and ordinary fire behavior.
        // No persistent Enflammé status is applied, and the genuine animation event
        // is the only path which can issue a projectile. Fertilizer is awarded on contact.
        [HarmonyPatch(typeof(Shooter), "Shoot1")]
        private static class Shot
        {
            [HarmonyPrefix]
            private static bool Prefix(Shooter __instance, ref Bullet __result)
            {
                if (__instance.thePlantType != Kind) return true;
                __result = null!;
                if (!Plants.SuperaquaShroom.IsLiveBoardPlant(__instance)) return false;
                var state = __instance.GetComponent<Plants.EndoPea>();
                if (state == null || !state.MayShoot()) return false;
                var creator = CreateBullet.Instance;
                if (creator == null) return false;
                if (__instance.shoot == null) V11PlantsBootstrap.EnsureShooterRuntimeReferences(__instance, Label);
                if (__instance.shoot == null) return false;
                Vector3 origin = __instance.shoot.position;
                var bullet = creator.SetBullet(origin.x, origin.y, __instance.thePlantRow,
                    ShotType, BulletMoveWay.MoveRight, false);
                if (bullet == null) return false;
                bullet.Damage = __instance.attackDamage;
                bullet.Team = __instance.Team;
                bullet.shootingLevel = __instance.shootingLevel;
                bullet.from = __instance;
                bullet.fromType = Kind;
                __result = bullet;
                state.ShotFired();
                var flight = bullet.GetComponent<Plants.EndoPeaFlight>() ??
                    bullet.gameObject.AddComponent<Plants.EndoPeaFlight>();
                Skin(bullet, flight);
                flight.ArmReward();
                GameAPP.PlaySound(UnityEngine.Random.Range(3,5), .5f, 1f);
                return false;
            }
        }

        // Vanilla EndoFlame holds a native Fertilize prefab, which is not an
        // ItemType coin. Instantiate that precise pickup at the specified world position.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool GiveFertilizer(Board board, Vector3 position)
        {
            if (board == null || board != Board.Instance) return false;
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            if (prefabs == null || !prefabs.ContainsKey(PlantType.EndoFlame)) return false;
            var native = prefabs[PlantType.EndoFlame].GetComponent<EndoFlame>();
            if (native == null || native.fertilizePrefab == null) return false;
            var item = UnityEngine.Object.Instantiate(native.fertilizePrefab, position,
                Quaternion.identity, board.transform);
            return item != null;
        }

        private readonly struct Drop
        {
            internal readonly Board Board;
            internal readonly Vector3 Position;
            internal Drop(Board board, Vector3 position) { Board = board; Position = position; }
        }
        private static readonly Queue<Drop> impactDrops = new();

        // Capture the target before the native impact can kill or move it.
        // The per-flight token survives the plant becoming a Peashooter, and
        // prevents duplicate callbacks or splash targets from granting extras.
        [HarmonyPatch(typeof(Bullet_firePea), "HitZombie")]
        private static class Impact
        {
            [HarmonyPrefix]
            private static void Prefix(Bullet_firePea __instance, Zombie __0, out Drop? __state)
            {
                __state = null;
                if (__instance.fromType != Kind || __0 == null || !__0.Alive) return;
                var board = Board.Instance;
                if (board == null || __instance.board != board) return;
                var flight = __instance.GetComponent<Plants.EndoPeaFlight>();
                if (flight == null || !flight.ConsumeReward()) return;
                __state = new Drop(board, __0.transform.position);
            }

            [HarmonyPostfix]
            private static void Postfix(Drop? __state)
            {
                if (__state is Drop drop) impactDrops.Enqueue(drop);
            }
        }

        // Instantiate outside the native collision trampoline.
        [HarmonyPatch(typeof(Board), "Update")]
        private static class DropAtImpact
        {
            [HarmonyPostfix]
            [MethodImpl(MethodImplOptions.NoInlining)]
            private static void Postfix(Board __instance)
            {
                while (impactDrops.Count != 0)
                {
                    var drop = impactDrops.Dequeue();
                    if (drop.Board == __instance && __instance == Board.Instance)
                        GiveFertilizer(drop.Board, drop.Position);
                }
            }
        }

        private static bool Occupies(Plant? plant, PlantType type, int column, int row)
        {
            if (plant == null || plant.dying || plant.thePlantHealth <= 0 ||
                plant.thePlantType != type || plant.thePlantColumn != column ||
                plant.thePlantRow != row) return false;
            var entries = Lawnf.Get1x1Plants(column, row);
            for (int i=0; entries != null && i<entries.Count; ++i)
                if (entries[i] == plant) return true;
            return false;
        }

        // Conversion is deferred one frame after the tenth emitted pea.
        // This is the established native placement route: never erase the
        // original ingredient before the replacement has been confirmed.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool Convert(Plant owner, Board board, out Vector3 position)
        {
            position = owner.transform.position;
            int column = owner.thePlantColumn, row = owner.thePlantRow;
            var creator = CreatePlant.Instance;
            if (board != Board.Instance || creator == null ||
                !Occupies(owner, Kind, column, row)) return false;
            Plants.BumpingIngredientRemoval.Validate();
            var made = creator.SetPlant(column, row, PlantType.Peashooter, null,
                default, true, false, null);
            if (board != Board.Instance || made == owner ||
                !Occupies(made, PlantType.Peashooter, column, row)) return false;
            if (Occupies(owner, Kind, column, row)) Plants.BumpingIngredientRemoval.ByMix(owner);
            return !Occupies(owner, Kind, column, row);
        }

        private static Texture2D ReadTexture(string name)
        {
            using var stream = typeof(EndoPeaBootstrap).Assembly.GetManifestResourceStream(
                "PlantsPlus.Resources.Sprites." + name + ".png") ??
                throw new InvalidOperationException("Missing authored Endo-pea sprite: " + name);
            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            var texture = new Texture2D(2,2,TextureFormat.RGBA32,false);
            if (!ImageConversion.LoadImage(texture, bytes.ToArray(), true))
                throw new InvalidOperationException("Invalid Endo-pea sprite: " + name);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            UnityEngine.Object.DontDestroyOnLoad(texture);
            return texture;
        }

        private static void LoadTextures()
        {
            bodyTexture = ReadTexture("endo_pea");
            for (int i=0;i<3;i++) trailTextures[i] = ReadTexture("endo_pea_trail"+(i+1));
        }

        private static Sprite? peaSprite;
        private static readonly Sprite?[] trailSprites = new Sprite?[3];
        private static Sprite MakeSprite(Texture2D texture, Sprite original, float scale)
        {
            // Match the ordinary pea's visible world size, not the much larger
            // yellow fire-pea artwork. Leave the native hitbox and movement alone.
            float ppu = texture.height / Mathf.Max(.001f, original.bounds.size.y * scale);
            var sprite = Sprite.Create(texture, new Rect(0,0,texture.width,texture.height),
                new Vector2(.5f,.5f), ppu);
            UnityEngine.Object.DontDestroyOnLoad(sprite);
            return sprite;
        }

        private static float PeaArtworkScale(SpriteRenderer body)
        {
            // Exported vanilla pea: 28 pixels / 100 PPU, visual scale 1.3.
            float nativeHeight = .364f;
            var prefabs = GameAPP.resourcesManager?.bulletPrefabs;
            if (prefabs != null && prefabs.TryGetValue(BulletType.Bullet_pea, out var prefab) && prefab != null)
            {
                foreach (var renderer in prefab.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (renderer == null || renderer.sprite == null ||
                        (renderer.name != "Image" && renderer.name != "Sprite" && renderer.name != "Visual")) continue;
                    float h = renderer.sprite.bounds.size.y * Mathf.Abs(renderer.transform.lossyScale.y);
                    if (h > .001f) { nativeHeight = h; break; }
                }
            }
            float current = body.sprite.bounds.size.y * Mathf.Abs(body.transform.lossyScale.y);
            return Mathf.Clamp(nativeHeight / Mathf.Max(.001f,current), .2f, 1f);
        }

        private static void Skin(Bullet bullet, Plants.EndoPeaFlight skin)
        {
            SpriteRenderer? body = null, trail = null;
            foreach (var renderer in bullet.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (renderer.name == "Image") body = renderer;
                else if (renderer.name == "Flame") trail = renderer;
            }
            if (body == null || body.sprite == null || bodyTexture == null) return;
            float scale = PeaArtworkScale(body);
            if (peaSprite == null)
            {
                peaSprite = MakeSprite(bodyTexture, body.sprite, scale);
                Plugin.Logger.LogInfo($"[{Label}] Projectile artwork scaled {scale:F3}x to vanilla pea size.");
            }
            if (trail != null && trail.sprite != null)
                for (int i=0;i<3;i++)
                    if (trailSprites[i] == null && trailTextures[i] != null)
                        trailSprites[i] = MakeSprite(trailTextures[i]!, trail.sprite, scale);
            skin.Begin(body, trail, peaSprite, trailSprites, scale);
        }

        // A pooled native fire-pea must never carry custom art into the next
        // ordinary fire-pea shot, even if its native animator updates sprites.
        [HarmonyPatch(typeof(CreateBullet), nameof(CreateBullet.SetBullet),
            new Type[]{typeof(float),typeof(float),typeof(int),typeof(BulletType),typeof(BulletMoveWay),typeof(bool)})]
        private static class PoolReset
        {
            [HarmonyPostfix]
            private static void Postfix(Bullet __result)
            {
                if (__result != null && __result.theBulletType == ShotType)
                    __result.GetComponent<Plants.EndoPeaFlight>()?.ResetFlight();
            }
        }
    }
}

namespace PlantsPlus.Plants
{
    public sealed class EndoPea : MonoBehaviour
    {
        public const int ID = 793;
        public EndoPea(IntPtr ptr) : base(ptr) { }
        private int shots, lastShotFrame;
        private bool converting, converted;
        private Board? board;
        private Plant? owner;

        public void Start()
        {
            Core.EndoPeaBootstrap.Configure(gameObject);
            owner = GetComponent<Plant>();
        }

        internal bool MayShoot() => !converting && !converted && shots < Core.EndoPeaBootstrap.ShotLimit;

        internal void ShotFired()
        {
            if (!MayShoot()) return;
            ++shots;
            lastShotFrame = Time.frameCount;
            board = Board.Instance;
            // Misses still count toward the ten-shot lifetime; no reward until impact.
        }

        public void Update()
        {
            if (shots < Core.EndoPeaBootstrap.ShotLimit || converted || converting ||
                Time.frameCount <= lastShotFrame || board == null || board != Board.Instance) return;
            owner ??= GetComponent<Plant>();
            if (owner == null || !SuperaquaShroom.IsLiveBoardPlant(owner)) return;
            converting = true;
            try
            {
                if (!Core.EndoPeaBootstrap.Convert(owner, board, out Vector3 position)) return;
                converted = true;
                Core.EndoPeaBootstrap.GiveFertilizer(board, position);
            }
            finally
            {
                // Retry a rejected native placement, but never a committed conversion.
                converting = false;
            }
        }
    }

    public sealed class EndoPeaFlight : MonoBehaviour
    {
        public EndoPeaFlight(IntPtr ptr) : base(ptr) { }
        private SpriteRenderer? body, trail;
        private Sprite? oldBody, oldTrail, newBody;
        private Sprite?[]? trailFrames;
        private bool active, rewardArmed;
        private Vector3 oldTrailPosition;
        private float startTime;

        internal void ArmReward() => rewardArmed = true;
        internal bool ConsumeReward()
        {
            if (!rewardArmed) return false;
            rewardArmed = false;
            return true;
        }

        internal void ResetFlight()
        {
            rewardArmed = false;
            Restore();
        }

        internal void Begin(SpriteRenderer bodyRenderer, SpriteRenderer? trailRenderer,
            Sprite image, Sprite?[] frames, float scale)
        {
            Restore();
            body=bodyRenderer; trail=trailRenderer;
            oldBody=body.sprite; oldTrail=trail != null ? trail.sprite : null;
            newBody=image; trailFrames=frames;
            if (trail != null)
            {
                oldTrailPosition = trail.transform.localPosition;
                // Keep the small flame attached to the reduced pea.
                trail.transform.position = body.transform.position +
                    (trail.transform.position - body.transform.position) * scale;
            }
            active=true; startTime=Time.time;
            LateUpdate();
        }

        public void LateUpdate()
        {
            if (!active) return;
            if (body != null && newBody != null) body.sprite = newBody;
            if (trail != null && trailFrames != null)
            {
                var selected = trailFrames[Mathf.FloorToInt((Time.time-startTime)*12f)%trailFrames.Length];
                if (selected != null) trail.sprite = selected;
            }
        }

        internal void Restore()
        {
            if (!active) return;
            if (body != null) body.sprite=oldBody;
            if (trail != null)
            {
                trail.sprite=oldTrail;
                trail.transform.localPosition=oldTrailPosition;
            }
            active=false;
        }

        public void OnDisable() => ResetFlight();
    }
}



