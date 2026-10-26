using System;
using System.Collections.Generic;
using System.Reflection;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using PlantsPlus.Plants;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class TachyonColliderBootstrap
    {
        internal static AnimationClip? FrontClip, RearClip, ShootClip, ShootingClip;
        internal static void OnStart()
        {
            try
            {
                var bundle = CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(),
                    "PlantsPlus.Resources.AssetBundles.tachyon_collider");
                var prefab = bundle?.GetAsset<GameObject>("UltimateLanternSplitPrefab");
                var preview = bundle?.GetAsset<GameObject>("UltimateLanternSplitPreview");
                if (bundle == null || prefab == null || preview == null)
                    throw new InvalidOperationException("Tachyon bundle/prefab/preview missing.");
                V11PlantsBootstrap.IsolateAnimationClips(bundle, prefab, "Tachyon Collider",
                    "idle", "shoot", "shooting", "singleshoot_head1", "singleshoot_head2");
                foreach (var clip in prefab.GetComponentInChildren<Animator>(true).runtimeAnimatorController.animationClips)
                {
                    if (clip.name == "singleshoot_head1") FrontClip = clip;
                    if (clip.name == "singleshoot_head2") RearClip = clip;
                    if (clip.name == "shoot") ShootClip = clip;
                    if (clip.name == "shooting") ShootingClip = clip;
                }
                CustomCore.RegisterCustomPlant<UltimateLanternSplit, TachyonCollider>(
                    TachyonCollider.ID, prefab, preview,
                    new List<(int, int)> {
                        ((int)PlantType.UltimateLanternSplit, (int)PlantType.UltimateCactus),
                        ((int)PlantType.UltimateCactus, (int)PlantType.UltimateLanternSplit)
                    }, 1.5f, 0f, 300, 6000, 60f, 1000);
                var entry = AlmanacContent.TachyonCollider;
                CustomCore.AddPlantAlmanacStrings((PlantType)TachyonCollider.ID,
                    entry.Name, entry.Info, entry.Introduce, 1000);
                OnGameInit();
                Plugin.Logger.LogInfo("[Tachyon Collider] Registered | ID = 6042 | Tier = Ultimizer");
            }
            catch (Exception e) { Plugin.Logger.LogError("[Tachyon Collider] Registration failed: " + e); }
        }

        internal static void OnGameInit()
        {
            var type = (PlantType)TachyonCollider.ID;
            if (!CustomCore.CustomPlants.ContainsKey(type)) return;
            // Native unlock/card compatibility uses the strongest existing rank.
            // The mod's separate Ultimizer category is above that rank.
            if (!CustomCore.CustomUltimatePlants.Contains(type)) CustomCore.AddUltimatePlant(type);
            if (!CustomCore.CustomStrongUltimatePlants.ContainsKey(type))
                CustomCore.RegisterCustomStrongUltimatePlant(type, (int)TravelUnlocks.UltimateLanternSplit);
            if (!TravelDictionary.allStrongUltimtePlant.Contains(type))
                TravelDictionary.allStrongUltimtePlant.Add(type);
            if (!TravelDictionary.PlantInfo.ContainsKey(type))
                TravelDictionary.PlantInfo.Add(type, new Il2CppSystem.ValueTuple<
                    Il2CppSystem.Nullable<PlantType>, Il2CppSystem.Object, Il2CppSystem.Object, bool>(
                        new Il2CppSystem.Nullable<PlantType>(type), null!, null!, true));
            else TravelDictionary.PlantInfo[type].Item4 = true;
        }
    }

    // Only this ID bypasses the inherited Lumos targeting/energy/black-hole
    // attack. All other Photon Splitters retain their native implementation.
    [HarmonyPatch(typeof(LanternPea), nameof(LanternPea.PlantShootUpdate))]
    internal static class TachyonNativeAttackPatch
    {
        [HarmonyPrefix] private static bool Prefix(LanternPea __instance) =>
            (int)__instance.thePlantType != TachyonCollider.ID;
    }
    [HarmonyPatch(typeof(LanternPea), nameof(LanternPea.StartShoot))]
    internal static class TachyonAnimationEventPatch
    {
        [HarmonyPrefix] private static bool Prefix(LanternPea __instance) =>
            (int)__instance.thePlantType != TachyonCollider.ID;
    }
    [HarmonyPatch(typeof(UltimateLanternSplit), nameof(UltimateLanternSplit.OnFixedUpdate))]
    internal static class TachyonNativeLinesPatch
    {
        [HarmonyPrefix] private static bool Prefix(UltimateLanternSplit __instance) =>
            (int)__instance.thePlantType != TachyonCollider.ID;
    }
    [HarmonyPatch(typeof(UltimateLanternSplit), nameof(UltimateLanternSplit.OnClicked))]
    internal static class TachyonClickPatch
    {
        [HarmonyPrefix] private static bool Prefix(UltimateLanternSplit __instance, ref bool __result)
        {
            if ((int)__instance.thePlantType != TachyonCollider.ID) return true;
            __result = false;
            return false;
        }
    }
    [HarmonyPatch(typeof(Plant), nameof(Plant.KillZombie))]
    internal static class TachyonKillPatch
    {
        [HarmonyPostfix] private static void Postfix(Plant __instance, Zombie zombie) =>
            TachyonCombat.RecordKill(__instance, zombie);
    }
    [HarmonyPatch(typeof(LanternPea), nameof(LanternPea.OnAfterInitText))]
    internal static class TachyonCounterPatch
    {
        [HarmonyPrefix] private static bool Prefix(LanternPea __instance) =>
            (int)__instance.thePlantType != TachyonCollider.ID;
    }
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.TakeDamage), new Type[] {
        typeof(int), typeof(IDamageMaker), typeof(DamageType), typeof(PlantType), typeof(bool) })]
    internal static class TachyonDamageCreditPatch
    {
        internal sealed class Credit { internal Plant? Source; internal bool Alive; }
        [HarmonyPrefix] private static void Prefix(Zombie __instance, IDamageMaker __1, out Credit? __state)
        {
            var source = __1?.TryCast<Plant>() ?? __1?.TryCast<Bullet>()?.from;
            if (source == null || (int)source.thePlantType != TachyonCollider.ID) { __state = null; return; }
            __state = new Credit { Source = source,
                Alive = __instance.Alive && __instance.theHealth > 0 };
        }
        [HarmonyPostfix] private static void Postfix(Zombie __instance, Credit? __state)
        {
            if (__state?.Source != null && __state.Alive && (!__instance.Alive || __instance.theHealth <= 0))
                TachyonCombat.RecordKill(__state.Source, __instance);
        }
    }
    [HarmonyPatch(typeof(Bullet), nameof(Bullet.FixedUpdate))]
    internal static class TachyonSpikeDirectionPatch
    {
        [HarmonyPostfix] private static void Postfix(Bullet __instance)
        {
            if ((int)__instance.fromType == TachyonCollider.ID) TachyonCombat.Orient(__instance);
        }
    }
    [HarmonyPatch(typeof(Bullet), nameof(Bullet.InitData))]
    internal static class TachyonSpikePoolResetPatch
    {
        [HarmonyPostfix] private static void Postfix(Bullet __instance)
        {
            if (__instance.theBulletType == BulletType.Bullet_ultimateCactus)
                foreach (var sprite in __instance.GetComponentsInChildren<SpriteRenderer>(true)) sprite.flipX = false;
        }
    }
}

namespace PlantsPlus.Plants
{
    // Keep managed combat state out of injected MonoBehaviour metadata.
    public sealed class TachyonCollider : MonoBehaviour
    {
        public const int ID = 6042;
        public TachyonCollider(IntPtr pointer) : base(pointer) { }
        public void Start() => TachyonCombat.Attach(gameObject);
        public void Update() => TachyonCombat.Tick(gameObject);
        public void LateUpdate() => TachyonCombat.LateVisuals(gameObject);
        public void OnDestroy() => TachyonCombat.Detach(gameObject);
    }

    internal static class TachyonCombat
    {
        private sealed class Combat
        {
            internal readonly TachyonCycle Cycle = new();
            internal readonly HashSet<int> Victims = new();
            internal int VictimFrame = -1;
            internal readonly List<LineRenderer> Lines = new();
            internal readonly List<float> LineWidths = new();
            internal readonly List<Vector3> RayTips = new();
            internal readonly List<float> RayOrigins = new();
            internal readonly List<int> RayDirections = new();
            internal readonly List<Material> BeamMaterials = new();
            internal UltimateLanternSplit Plant = null!;
            internal Animator? Animator;
            internal float ShotTimer;
            internal float RayTimer = 0.1f;
            internal double Accumulator;
            internal bool Faulted;
            internal bool MissingRayLogged;
            internal bool CounterReady;
            internal bool FirstRayHitLogged;
            internal readonly TachyonBurst Rear = new();
            internal float FrontAnimation = -1f, RearAnimation = -1f;
            internal bool FrontBeam, BackBeam, BeamAnimation;
            internal float BeamTime;
        }
        private static readonly Dictionary<int, Combat> Instances = new();

        internal static void Attach(GameObject obj)
        {
            var plant = obj.GetComponent<UltimateLanternSplit>();
            if (plant == null) return;
            Instances[obj.GetInstanceID()] = new Combat {
                Plant = plant,
                Animator = V11PlantsBootstrap.ApplyExactLocalAnimationController(obj, "Tachyon Collider")
            };
        }

        internal static void Detach(GameObject obj)
        {
            if (!Instances.TryGetValue(obj.GetInstanceID(), out var state)) return;
            foreach (var line in state.Lines) if (line != null) UnityEngine.Object.Destroy(line.gameObject);
            foreach (var material in state.BeamMaterials) if (material != null) UnityEngine.Object.Destroy(material);
            Instances.Remove(obj.GetInstanceID());
        }

        internal static void RecordKill(Plant source, Zombie zombie)
        {
            if (source == null || zombie == null || (int)source.thePlantType != TachyonCollider.ID) return;
            if (!Instances.TryGetValue(source.gameObject.GetInstanceID(), out var state)) return;
            // Native notification and damage fallback run in the same frame.
            // Don't blacklist a pooled zombie's instance ID for its next life.
            if (state.VictimFrame != Time.frameCount)
            { state.Victims.Clear(); state.VictimFrame = Time.frameCount; }
            if (state.Victims.Add(zombie.GetInstanceID()))
            {
                state.Cycle.AddKills(1);
                if (state.Cycle.PendingKills <= 3 || state.Cycle.PendingKills % 25 == 0)
                    Plugin.Logger.LogInfo("[Tachyon Collider] Personal kill | instance = " + source.GetInstanceID() + " | pending = " + state.Cycle.PendingKills);
            }
        }

        internal static void Tick(GameObject obj)
        {
            if (!Instances.TryGetValue(obj.GetInstanceID(), out var state) || state.Faulted) return;
            var plant = state.Plant;
            if (!state.CounterReady && plant.healthSlider != null)
            {
                plant.RegisterText(new Color(0.7f, 0.3f, 1f), () => state.Cycle.PendingKills.ToString());
                state.CounterReady = true;
            }
            if (!SuperaquaShroom.IsLiveBoardPlant(plant) || !plant.Active ||
                GameAPP.theGameStatus != GameStatus.InGame || Time.timeScale <= 0f)
            { HideLines(state); return; }
            try
            {
                state.Accumulator += Time.deltaTime;
                while (state.Accumulator >= 0.05)
                {
                    state.Accumulator -= 0.05;
                    HideLines(state);
                    Fight(state, 0.05f);
                }
            }
            catch (Exception e)
            {
                state.Faulted = true;
                HideLines(state);
                Plugin.Logger.LogError("[Tachyon Collider] Combat stopped for this instance: " + e);
            }
        }

        private static void Fight(Combat state, float delta)
        {
            var plant = state.Plant;
            float x = plant.transform.position.x;
            Plant? front = null, back = null;
            var plants = Lawnf.GetAllPlants();
            for (int i = 0; i < plants.Count; i++)
            {
                var p = plants[i];
                if (p == null || p.Pointer == plant.Pointer || p.dying || !p.Active ||
                    p.thePlantRow != plant.thePlantRow || p.thePlantType == PlantType.Plantern ||
                    (int)p.thePlantType == TachyonCollider.ID || !TypeMgr.IsPlantern(p.thePlantType)) continue;
                float px = p.transform.position.x;
                if (px >= x && (front == null || px < front.transform.position.x)) front = p;
                if (px < x && (back == null || px > back.transform.position.x)) back = p;
            }
            var cycle = state.Cycle;
            if (cycle.Begin(front != null, back != null))
                Plugin.Logger.LogInfo("[Tachyon Collider] Ultimate | personal kills spent = 200 | surplus = " + cycle.PendingKills);
            cycle.Adapt(front != null, back != null);
            bool supported = front != null || back != null;
            bool frontProjectiles = cycle.ProjectilesForSide(false, supported);
            bool backProjectiles = cycle.ProjectilesForSide(true, supported);
            if (!backProjectiles) state.Rear.Cancel();

            var zombies = Lawnf.GetZombiesByRow(plant.thePlantRow, false);
            Zombie? nearest = null;
            bool hasFront = false, hasBack = false;
            for (int i = 0; i < zombies.Count; i++)
            {
                var z = zombies[i];
                if (!Valid(z)) continue;
                if (z.transform.position.x >= x) hasFront = true; else hasBack = true;
                if (nearest == null || Mathf.Abs(z.transform.position.x - x) < Mathf.Abs(nearest.transform.position.x - x)) nearest = z;
            }
            state.FrontBeam = cycle.Ultimate ? cycle.FrontRay : supported && nearest != null;
            state.BackBeam = cycle.Ultimate ? cycle.BackRay : supported && nearest != null;
            bool beamAnimation = state.FrontBeam || state.BackBeam;
            if (beamAnimation && !state.BeamAnimation)
            {
                state.BeamTime = 0f;
                for (int i = 0; i < state.RayDirections.Count; i++) state.RayDirections[i] = 0;
            }
            state.BeamAnimation = beamAnimation;
            if (cycle.Ultimate)
            {
                // Two front spikes / four rear spikes is the V1 ultimate salvo.
                if (cycle.SalvoDue(delta))
                {
                    if (frontProjectiles) Fire(state, false, 2);
                    if (backProjectiles) Fire(state, true, 4);
                }
                if (cycle.FrontRay) Draw(state, 0, Origin(plant, false), Origin(plant, false) + Vector3.right * 18f, true, delta);
                if (cycle.BackRay) Draw(state, 1, Origin(plant, true), Origin(plant, true) + Vector3.left * 18f, true, delta);
            }
            else
            {
                state.ShotTimer -= delta;
                if (!supported && state.ShotTimer <= 0f && (hasFront || hasBack))
                {
                    state.ShotTimer = 1.5f;
                    Fire(state, false, 1);
                    Fire(state, true, 2);
                }
                if (supported && nearest != null)
                    Draw(state, 0, Origin(plant, nearest.transform.position.x < x), BeamTarget(nearest), false, delta);
            }
            state.RayTimer -= delta;
            float step = cycle.Ultimate ? Math.Min(delta, cycle.Remaining) : delta;
            // Fixed 0.1s damage pulses; never apply damage per rendered frame.
            if (state.RayTimer <= 0f)
            {
                state.RayTimer += 0.1f;
                if (cycle.Ultimate)
                {
                    for (int i = 0; i < zombies.Count; i++)
                    {
                        var z = zombies[i];
                        if (!Valid(z)) continue;
                        bool rear = z.transform.position.x < x;
                        if ((rear ? cycle.BackRay : cycle.FrontRay) && RayReaches(state, rear ? 1 : 0, z)) Hurt(state, z, 150, 5);
                    }
                }
                else if (supported && nearest != null && RayReaches(state, 0, nearest)) Hurt(state, nearest, 60, 2);
            }
            if (backProjectiles && state.Rear.Tick(delta)) FireOne(state, true);
            Animate(state, delta);
            cycle.Advance(step);
        }

        private static bool Valid(Zombie z) => z != null && z.Alive && z.theHealth > 0 && !z.isMindControlled;
        private static Vector3 BeamTarget(Zombie z)
        {
            var collider = z.GetComponent<Collider2D>();
            return collider != null ? collider.bounds.center : z.transform.position + Vector3.up;
        }
        private static Vector3 Origin(Plant p, bool rear)
        {
            Transform t = rear ? p.shoot2 : p.shoot;
            return t != null ? t.position : p.transform.position + new Vector3(rear ? -0.3f : 0.3f, 0.6f, 0f);
        }
        private static void Fire(Combat state, bool rear, int count)
        {
            if (rear)
            {
                state.Rear.Queue(count, state.Cycle.Ultimate ? 0.05f : 0.18f);
                return;
            }
            for (int i = 0; i < count; i++) FireOne(state, false);
        }
        private static void FireOne(Combat state, bool rear)
        {
            var p = state.Plant;
            Vector3 origin = Origin(p, rear);
                var shot = CreateBullet.Instance.SetBullet(origin.x, origin.y,
                    p.thePlantRow, BulletType.Bullet_ultimateCactus,
                    rear ? BulletMoveWay.Split_left : BulletMoveWay.MoveRight, false);
                if (shot == null) return;
                shot.from = p;
                shot.fromType = (PlantType)TachyonCollider.ID;
                shot.Damage = 300;
                shot.shootingLevel = p.shootingLevel;
                Orient(shot);
            if (rear) state.RearAnimation = 0f; else state.FrontAnimation = 0f;
            Animate(state, 0f);
        }
        private static void Animate(Combat state, float delta)
        {
            if (state.Animator == null) return;
            bool playing = false;
            if (state.FrontAnimation >= 0f)
            {
                state.FrontAnimation += delta;
                if (state.FrontAnimation >= 0.75f) state.FrontAnimation = -1f;
                else playing = true;
            }
            if (state.RearAnimation >= 0f)
            {
                state.RearAnimation += delta;
                if (state.RearAnimation >= 0.75f) state.RearAnimation = -1f;
                else playing = true;
            }
            // The supplied single-head clips animate disjoint paths. Sampling
            // each separately allows both heads to move without one Play call
            // cancelling the other head on the controller's single layer.
            state.Animator.enabled = !playing && !state.BeamAnimation;
            if (state.BeamAnimation)
            {
                // Sample the authored charge then sustained-ray clips. Unlike
                // Play/trigger calls this cannot launch native StartShoot events
                // or restart the charge every fixed combat pulse.
                state.BeamTime += delta;
                var charge = TachyonColliderBootstrap.ShootClip;
                var sustain = TachyonColliderBootstrap.ShootingClip;
                float chargeLength = charge != null ? charge.length : 0f;
                if (charge != null && state.BeamTime < chargeLength)
                    charge.SampleAnimation(state.Animator.gameObject, state.BeamTime);
                else if (sustain != null)
                    sustain.SampleAnimation(state.Animator.gameObject, Mathf.Repeat(state.BeamTime - chargeLength, Mathf.Max(0.01f, sustain.length)));
                // During a hybrid ultimate only the projectile head overrides
                // the full-body ray pose; the converted side keeps its ray pose.
                if (!state.FrontBeam && state.FrontAnimation >= 0f)
                    TachyonColliderBootstrap.FrontClip?.SampleAnimation(state.Animator.gameObject, state.FrontAnimation);
                if (!state.BackBeam && state.RearAnimation >= 0f)
                    TachyonColliderBootstrap.RearClip?.SampleAnimation(state.Animator.gameObject, state.RearAnimation);
            }
            else if (playing)
            {
                TachyonColliderBootstrap.FrontClip?.SampleAnimation(state.Animator.gameObject, Mathf.Max(0f, state.FrontAnimation));
                TachyonColliderBootstrap.RearClip?.SampleAnimation(state.Animator.gameObject, Mathf.Max(0f, state.RearAnimation));
            }
            else state.Animator.Play("idle", 0);
        }
        internal static void Orient(Bullet shot)
        {
            bool rear = shot.MoveWay == BulletMoveWay.Split_left || shot.MoveWay == BulletMoveWay.Left;
            if (shot.rb != null && Mathf.Abs(shot.rb.velocity.x) > 0.01f) rear = shot.rb.velocity.x < 0f;
            foreach (var sprite in shot.GetComponentsInChildren<SpriteRenderer>(true))
                if (!sprite.gameObject.name.Equals("Shadow", StringComparison.OrdinalIgnoreCase)) sprite.flipX = rear;
        }
        private static void Hurt(Combat state, Zombie z, int damage, int cryoPoints)
        {
            bool alive = z.Alive && z.theHealth > 0;
            ((Entity)z).TakeDamage(damage, state.Plant.ToIDamageMaker(), DamageType.Normal, (PlantType)TachyonCollider.ID, false);
            // Fallback for native deaths which do not issue Plant.KillZombie;
            // the instance's victim set deduplicates both notification paths.
            if (alive && (!z.Alive || z.theHealth <= 0)) RecordKill(state.Plant, z);
            if (z.Alive)
            {
                z.SetCold(2f, 0, false);
                // Native Cryo accumulation freezes eligible zombies at their
                // own threshold; never force past an immunity with a speed edit.
                z.AddfreezeLevel(cryoPoints, 0);
            }
        }

        private static void HideLines(Combat state)
        {
            foreach (var line in state.Lines) if (line != null) line.gameObject.SetActive(false);
        }
        private static bool RayReaches(Combat state, int index, Zombie zombie)
        {
            if (!TachyonRayPhase.Ready(state.BeamTime, ChargeLength) || index >= state.Lines.Count) return false;
            var line = state.Lines[index];
            if (line == null || !line.gameObject.activeSelf) return false;
            // The visible tip is already stored here. Avoid generated Unity
            // GetPosition/TransformPoint wrappers at the first-hit boundary.
            bool reached = TachyonRayPhase.Reaches(state.RayOrigins[index], state.RayTips[index].x, BeamTarget(zombie).x);
            if (reached && !state.FirstRayHitLogged)
            {
                state.FirstRayHitLogged = true;
                Plugin.Logger.LogInfo("[Tachyon Collider] First ray contact | managed reach gate passed");
            }
            return reached;
        }
        private static float ChargeLength => TachyonColliderBootstrap.ShootClip?.length ?? 0.5f;
        private static void Draw(Combat state, int index, Vector3 from, Vector3 to, bool ultimate, float delta)
        {
            // Neither a visible ray nor damage exists while shoot is charging.
            float travel = TachyonRayPhase.TravelStep(state.BeamTime, ChargeLength, delta);
            if (travel <= 0f) return;
            while (state.Lines.Count <= index)
            {
                var prefabs = GameAPP.resourcesManager?.plantPrefabs;
                // This is the attack-laser factory used by native Photon
                // Splitter, including its complete prefab and visual scripts.
                if (state.Plant.laserPrefab == null && prefabs != null && prefabs.ContainsKey(PlantType.UltimateLanternSplit))
                    state.Plant.laserPrefab = prefabs[PlantType.UltimateLanternSplit].GetComponent<LanternPea>().laserPrefab;
                var template = state.Plant.laserPrefab;
                if (template == null)
                {
                    if (!state.MissingRayLogged)
                    {
                        state.MissingRayLogged = true;
                        Plugin.Logger.LogError("[Tachyon Collider] Native laser visual missing; combat remains active.");
                    }
                    return;
                }
                Plugin.Logger.LogInfo("[Tachyon Collider] Creating ray | native Photon factory");
                var line = new LanternPea.Target(state.Plant).laser;
                TintBeam(state, line);
                Plugin.Logger.LogInfo("[Tachyon Collider] Ray effects initialized");
                line.sortingOrder = 30;
                line.name = "Tachyon ray " + state.Lines.Count;
                line.positionCount = 2;
                state.Lines.Add(line);
                state.LineWidths.Add(line.widthMultiplier);
                state.RayTips.Add(from);
                state.RayOrigins.Add(from.x);
                state.RayDirections.Add(0);
            }
            var ray = state.Lines[index];
            ray.gameObject.SetActive(true);
            // Retain Photon's complete effect and width curve; Tachyon's own
            // purple tint is applied to private materials and child effects.
            ray.widthMultiplier = state.LineWidths[index] * (ultimate ? 3f : 1f);
            ray.transform.position = from;
            int direction = to.x >= from.x ? 1 : -1;
            if (state.RayDirections[index] != direction)
            { state.RayTips[index] = from; state.RayDirections[index] = direction; }
            state.RayOrigins[index] = from.x;
            var tip = state.RayTips[index];
            float fraction = TachyonRayPhase.MoveFraction(to.x - tip.x, to.y - tip.y, to.z - tip.z, travel);
            state.RayTips[index] = new Vector3(tip.x + (to.x - tip.x) * fraction,
                tip.y + (to.y - tip.y) * fraction, tip.z + (to.z - tip.z) * fraction);
            to = state.RayTips[index];
            ray.SetPosition(0, ray.useWorldSpace ? from : ray.transform.InverseTransformPoint(from));
            ray.SetPosition(1, ray.useWorldSpace ? to : ray.transform.InverseTransformPoint(to));
        }

        private static readonly Color BeamPurple = new Color(0.92f, 0.82f, 1f, 1f);
        private static void TintBeam(Combat state, LineRenderer line)
        {
            // Renderer.material creates a private copy: never recolour the
            // shared Photon prefab/material used by vanilla plants.
            foreach (var renderer in line.GetComponentsInChildren<Renderer>(true))
            {
                var material = renderer.material;
                if (material == null) continue;
                state.BeamMaterials.Add(material);
                // Tint once via renderer colours, not again via the material:
                // stacked multiplications made alpha.4 much too saturated.
                var white = new Color(1f, 1f, 1f, 1f);
                if (material.HasProperty("_Color")) material.SetColor("_Color", white);
                if (material.HasProperty("_TintColor")) material.SetColor("_TintColor", white);
                if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", white);
            }
            foreach (var particle in line.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = particle.main;
                main.startColor = new ParticleSystem.MinMaxGradient(BeamPurple);
            }
            ApplyBeamColor(line);
        }
        private static void ApplyBeamColor(LineRenderer line)
        {
            line.startColor = line.endColor = BeamPurple;
            foreach (var sprite in line.GetComponentsInChildren<SpriteRenderer>(true)) sprite.color = BeamPurple;
            foreach (var laser in line.GetComponentsInChildren<LanternLaser>(true)) laser.color = BeamPurple;
        }
        internal static void LateVisuals(GameObject obj)
        {
            if (!Instances.TryGetValue(obj.GetInstanceID(), out var state)) return;
            foreach (var line in state.Lines)
                if (line != null && line.gameObject.activeInHierarchy) ApplyBeamColor(line);
        }
    }
}
