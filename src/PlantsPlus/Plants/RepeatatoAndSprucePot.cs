using System;
using System.Collections.Generic;
using System.Reflection;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using PlantsPlus.Plants;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class PairPlantsBootstrap
    {
        private static bool registered;
        internal static void OnStart()
        {
            if (registered) return;
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                var mine = CustomCore.GetAssetBundle(assembly, "PlantsPlus.Resources.AssetBundles.repeatato_mine");
                var pot = CustomCore.GetAssetBundle(assembly, "PlantsPlus.Resources.AssetBundles.spruce_pot");
                var minePrefab = mine?.GetAsset<GameObject>("PeaMinePrefab");
                var minePreview = mine?.GetAsset<GameObject>("PeaMinePreview");
                var potPrefab = pot?.GetAsset<GameObject>("PotPrefab");
                var potPreview = pot?.GetAsset<GameObject>("PotPreview");
                if (minePrefab == null || minePreview == null || potPrefab == null || potPreview == null)
                    throw new InvalidOperationException("Repeatato/Spruce bundle prefab or preview missing");
                ConfigurePotPreview(potPreview);
                V11PlantsBootstrap.IsolateAnimationClips(mine!, minePrefab, "Repeatato Mine",
                    "idle", "shoot", "rise", "armed", "mashed");
                V11PlantsBootstrap.IsolateAnimationClips(pot!, potPrefab, "Spruce Pot", "idle");
                CustomCore.RegisterCustomPlant<PeaMine, Plants.RepeatatoMine>(Plants.RepeatatoMine.ID,
                    minePrefab, minePreview, Recipes((int)PlantType.Peashooter, (int)PlantType.PeaMine),
                    1.5f, 0f, 30, 300, 7.5f, 100);
                CustomCore.RegisterCustomPlant<Pot, Plants.SprucePot>(Plants.SprucePot.ID,
                    potPrefab, potPreview, Recipes((int)PlantType.SpruceShooter, (int)PlantType.Pot),
                    0f, 0f, 0, 300, 7.5f, 25);
                if (!CustomCore.TypeMgrExtra.IsPot.Contains((PlantType)Plants.SprucePot.ID))
                    CustomCore.TypeMgrExtra.IsPot.Add((PlantType)Plants.SprucePot.ID);
                if (!CustomCore.TypeMgrExtra.IsPotatoMine.Contains((PlantType)Plants.RepeatatoMine.ID))
                    CustomCore.TypeMgrExtra.IsPotatoMine.Add((PlantType)Plants.RepeatatoMine.ID);
                AddAlmanac(Plants.RepeatatoMine.ID, AlmanacContent.RepeatatoMine, 100);
                AddAlmanac(Plants.SprucePot.ID, AlmanacContent.SprucePot, 25);
                registered = true;
                Plugin.Logger.LogInfo("[Pair plants] Registered Repeatato Mine 6043 and Spruce Pot 6044.");
            }
            catch (Exception e) { Plugin.Logger.LogError("[Pair plants] Registration failed: " + e); }
        }
        private static List<(int,int)> Recipes(int a, int b) => new() { (a,b), (b,a) };
        private static void ConfigurePotPreview(GameObject preview)
        {
            var root = preview.GetComponent<SpriteRenderer>();
            var renderers = preview.GetComponentsInChildren<SpriteRenderer>(true);
            var hasSprites = new List<bool>();
            foreach (var renderer in renderers) hasSprites.Add(renderer.sprite != null);
            int source = PreviewSpriteSelection.Find(root != null && root.sprite != null, hasSprites);
            if (source < 0) return;
            if (root == null) root = preview.AddComponent<SpriteRenderer>();
            root.sprite = renderers[source].sprite;
            // Mouse's held and tile previews both tint/position the ROOT
            // renderer. Flatten the supplied child instead of leaving a second
            // opaque, offset sprite outside that native preview contract.
            Vector3 relativeScale = Vector3.one;
            Transform child = renderers[source].transform;
            while (child != preview.transform && child != null)
            {
                relativeScale = Vector3.Scale(relativeScale, child.localScale);
                child = child.parent;
            }
            Vector3 scale = preview.transform.localScale;
            preview.transform.localScale = new Vector3(
                PreviewSpriteSelection.FlattenScale(scale.x, relativeScale.x),
                PreviewSpriteSelection.FlattenScale(scale.y, relativeScale.y),
                PreviewSpriteSelection.FlattenScale(scale.z, relativeScale.z));
            foreach (var renderer in renderers)
                if (renderer != root) renderer.enabled = false;
            root.enabled = true;
        }
        private static void AddAlmanac(int id, AlmanacEntry entry, int cost) =>
            CustomCore.AddPlantAlmanacStrings((PlantType)id, entry.Name, entry.Info, entry.Introduce, cost);

        internal static void OnGameInit()
        {
            RefreshStats();
            foreach (int id in new[] { Plants.RepeatatoMine.ID, Plants.SprucePot.ID })
                if (GameAPP.resourcesManager?.plantPrefabs != null &&
                    GameAPP.resourcesManager.plantPrefabs.ContainsKey((PlantType)id))
                    Configure(GameAPP.resourcesManager.plantPrefabs[(PlantType)id]);
            SprucePotBonus.RebuildFamily();
            AlmanacCompatibility.RefreshLoadedData();
        }
        internal static void RefreshStats()
        {
            Mirror(Plants.RepeatatoMine.ID, PlantType.PeaMine);
            Mirror(Plants.SprucePot.ID, PlantType.Pot);
        }
        private static void Mirror(int id, PlantType parent)
        {
            if (!CustomCore.CustomPlants.TryGetValue((PlantType)id, out var custom)) return;
            var native = PlantDataManager.GetPlantData(parent);
            var data = custom.PlantData;
            if (!PairPlantDataMirror.TryCopy(native, data, (source,target) =>
            {
                target.attackInterval = source.attackInterval; target.produceInterval = source.produceInterval;
                target.attackDamage = source.attackDamage; target.maxHealth = source.maxHealth;
                target.cd = source.cd; target.cost = source.cost;
            })) return;
            custom.PlantData = data;
            CustomCore.CustomPlants[(PlantType)id] = custom;
        }
        internal static void Configure(GameObject obj)
        {
            var plant = obj.GetComponent<Plant>();
            if (plant == null) return;
            if ((int)plant.thePlantType == Plants.SprucePot.ID)
            {
                var pot = obj.GetComponent<Pot>();
                V13DoublePotsBootstrap.ConfigurePotRuntime(pot, PlantType.Pot, "Spruce Pot");
                V11PlantsBootstrap.ApplyNativeShooterControllerWithLocalClips(obj, "Spruce Pot", PlantType.Pot);
                return;
            }
            // Keep the supplied PeaMine state machine and all five local clips,
            // not a generic shoot/idle controller that loses arming states.
            V11PlantsBootstrap.ApplyLocalAnimationController(obj, "Repeatato Mine");
            plant.anim = obj.GetComponentInChildren<Animator>(true);
            plant.axis = obj.transform;
            plant.shoot = Find(obj.transform, "Shoot") ?? obj.transform;
            plant.shoot2 = plant.shoot;
            plant.rb = obj.GetComponent<Rigidbody2D>();
            plant.board = Board.Instance;
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            if (prefabs != null && prefabs.ContainsKey(PlantType.PeaMine))
            {
                var native = prefabs[PlantType.PeaMine].GetComponent<PeaMine>();
                if (native != null)
                {
                    plant.bulletLayer = native.bulletLayer; plant.plantLayer = native.plantLayer;
                    plant.zombieLayer = native.zombieLayer; plant.potLayer = native.potLayer;
                    plant.plantTag = native.plantTag;
                }
            }
        }
        private static Transform? Find(Transform parent, string name)
        {
            if (parent.name == name) return parent;
            for (int i = 0; i < parent.childCount; i++)
            { var child = Find(parent.GetChild(i), name); if (child != null) return child; }
            return null;
        }
    }

    [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
    internal static class PairPlantStatsReady
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix() => PairPlantsBootstrap.RefreshStats();
    }

    internal static class RepeatatoShots
    {
        private sealed class State
        {
            internal readonly Plants.RepeatatoBurst Burst = new();
            internal bool Extra;
        }
        private static readonly Dictionary<int, State> states = new();
        internal static void Init(GameObject obj)
        {
            PairPlantsBootstrap.Configure(obj);
            states[obj.GetInstanceID()] = new State();
        }
        internal static void Forget(GameObject obj) => states.Remove(obj.GetInstanceID());
        internal static void Tick(GameObject obj)
        {
            if (!states.TryGetValue(obj.GetInstanceID(), out var state)) return;
            var mine = obj.GetComponent<PeaMine>();
            bool live = mine != null && !mine.dying && mine.thePlantHealth > 0 &&
                SuperaquaShroom.IsLiveBoardPlant(mine);
            if (!live) { state.Burst.Cancel(); return; }
            if (!mine!.Active || GameAPP.theGameStatus != GameStatus.InGame || Time.timeScale <= 0f) return;
            if (!state.Burst.Advance(Time.deltaTime, true)) return;
            state.Extra = true;
            try { mine.AnimShoot(); }
            finally { state.Extra = false; }
        }
        [HarmonyPatch(typeof(PeaMine), nameof(PeaMine.AnimShoot))]
        private static class Shot
        {
            [HarmonyPostfix]
            private static void Postfix(PeaMine __instance, Bullet __result)
            {
                if ((int)__instance.thePlantType != Plants.RepeatatoMine.ID || __result == null) return;
                // PeaMine's native shot uses axis + a fixed low offset rather
                // than the shoot reference. Respect this bundle's animated mouth
                // for BOTH shots, retaining the native projectile and its state.
                if (__instance.shoot != null)
                {
                    Vector3 current = __result.transform.position;
                    Vector3 muzzle = __instance.shoot.position;
                    var position = Plants.RepeatatoShotPlacement.AtMuzzle(current.x, current.y, muzzle.x, muzzle.y);
                    Vector3? shadow = __result.shadow != null ? __result.shadow.position : null;
                    __result.transform.position = new Vector3(position.x, position.y, current.z);
                    if (shadow.HasValue && __result.shadow != null)
                        __result.shadow.position = new Vector3(position.x, shadow.Value.y, shadow.Value.z);
                }
                if (states.TryGetValue(__instance.gameObject.GetInstanceID(), out var state) && !state.Extra)
                    state.Burst.Queue();
            }
        }
    }

    internal static class SprucePotBonus
    {
        // A private source in the native outgoing-damage modifier dictionary.
        // Distinct from native enum sources; never overwrite another buff.
        internal const int DamageSource = -6044;
        // Native fusion descendants verified from the installed English recipes.
        // Spruce Ballista is a separate base plant, not a SpruceShooter fusion.
        private static readonly int[] NativeFamily = {36,947,1217,1219,1220,1221,1223,1260,1406};
        private static HashSet<int> family = new(NativeFamily);
        private static int recipeCount = -1;
        internal static void RebuildFamily()
        {
            var recipes = CustomCore.CustomFusions;
            family = Plants.SprucePotLogic.BuildFamily(NativeFamily,
                recipes ?? new List<(int,int,int)>(), Plants.SprucePot.ID);
            recipeCount = recipes?.Count ?? 0;
        }
        internal static bool Boosted(Plant plant)
        {
            if (plant == null) return false;
            if ((CustomCore.CustomFusions?.Count ?? 0) != recipeCount) RebuildFamily();
            if (!family.Contains((int)plant.thePlantType)) return false;
            if (plant.dying || plant.thePlantHealth <= 0 ||
                !SuperaquaShroom.IsLiveBoardPlant(plant)) return false;
            var occupants = Lawnf.Get1x1Plants(plant.thePlantColumn, plant.thePlantRow);
            for (int i = 0; occupants != null && i < occupants.Count; i++)
            {
                var support = occupants[i];
                if (support != null && (int)support.thePlantType == Plants.SprucePot.ID &&
                    !support.dying && support.thePlantHealth > 0 && support.Active)
                    return true;
            }
            return false;
        }
        internal static int DirectDamage(Plant source, int raw) =>
            Plants.SprucePotLogic.Damage(raw, Boosted(source));

        private static void SetNativeModifier(Plant plant, float amount)
        {
            // A C# null cannot marshal the IL2CPP Nullable<float> value type.
            // A boxed finite maximum is equivalent to an uncapped modifier.
            plant.ModifyDamage((PlantDamageAdder)DamageSource, amount, false,
                new Il2CppSystem.Nullable<float>(float.MaxValue));
        }

        // Use the native outgoing modifier API so existing/native/custom
        // shooters reading attackDamage all see the same value. Do not assume
        // AdjustDamage is called periodically, and never touch incoming damage.
        [HarmonyPatch(typeof(Plant), "PlantUpdate")]
        private static class NativeModifier
        {
            [HarmonyPrefix]
            private static void Prefix(Plant __instance)
            {
                if (__instance == null) return;
                if ((CustomCore.CustomFusions?.Count ?? 0) != recipeCount) RebuildFamily();
                var modifiers = __instance.damageAdder;
                if (modifiers == null) return;
                var key = (PlantDamageAdder)DamageSource;
                bool exists = modifiers.ContainsKey(key);
                if (!family.Contains((int)__instance.thePlantType) || !Boosted(__instance))
                {
                    if (exists && modifiers[key] != 0f)
                        SetNativeModifier(__instance, 0f);
                    return;
                }
                // Let the native API evaluate its own percentage AND flat
                // sources. Do not interpret arbitrary enum keys as percentages.
                // Clearing only our source produces the authoritative baseline;
                // then add one quarter of it through the native percentage API.
                SetNativeModifier(__instance, 0f);
                var data = PlantDataManager.GetPlantData(__instance.thePlantType);
                float amount = Plants.SprucePotLogic.Modifier(__instance.attackDamage, data.attackDamage);
                if (amount > 0f) SetNativeModifier(__instance, amount);
            }
        }
        [HarmonyPatch(typeof(Plant), "UpdateAttackCountDown")]
        private static class Speed
        {
            [HarmonyPrefix]
            private static void Prefix(Plant __instance, out float __state) =>
                __state = Boosted(__instance) ? __instance.thePlantAttackCountDown : float.NaN;
            [HarmonyPostfix]
            private static void Postfix(Plant __instance, float __state)
            {
                if (!float.IsNaN(__state)) __instance.thePlantAttackCountDown =
                    Plants.SprucePotLogic.Countdown(__state, __instance.thePlantAttackCountDown, true);
            }
        }
    }
}

namespace PlantsPlus.Plants
{
    public sealed class RepeatatoMine : MonoBehaviour
    {
        public const int ID = 6043;
        public RepeatatoMine(IntPtr pointer) : base(pointer) { }
        public void Start() => Core.RepeatatoShots.Init(gameObject);
        public void Update() => Core.RepeatatoShots.Tick(gameObject);
        public void OnDestroy() => Core.RepeatatoShots.Forget(gameObject);
    }
    public sealed class SprucePot : MonoBehaviour
    {
        public const int ID = 6044;
        public SprucePot(IntPtr pointer) : base(pointer) { }
        public void Start() => Core.PairPlantsBootstrap.Configure(gameObject);
    }
}
