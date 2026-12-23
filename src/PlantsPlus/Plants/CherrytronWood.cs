using System;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class CherrytronWoodBootstrap
    {
        private const string Name = "Cherrytron-Wood";
        internal const int NativeCherryWoodCost = 325;
        private static bool registered;
        private static PlantType Type => (PlantType)Plants.CherrytronWood.ID;

        internal static void OnStart()
        {
            if (registered) return;
            if (Enum.IsDefined(typeof(PlantType), Plants.CherrytronWood.ID))
                throw new InvalidOperationException("Cherrytron-Wood plant ID is already in use.");
            var bundle = CustomCore.GetAssetBundle(typeof(CherrytronWoodBootstrap).Assembly,
                "PlantsPlus.Resources.AssetBundles.cherrytron_wood");
            var model = bundle?.GetAsset<GameObject>("CherryTorchPrefab");
            var preview = bundle?.GetAsset<GameObject>("CherryTorchPreview");
            if (bundle == null || model == null || preview == null)
                throw new InvalidOperationException("Cherrytron-Wood plant or preview prefab is missing.");
            model.tag = "Plant";
            preview.tag = "Preview";
            V11PlantsBootstrap.IsolateAnimationClips(bundle, model, Name, "idle");
            int jala = (int)PlantType.JalaTorch;
            int magnet = (int)PlantType.CherryMagnet;
            NativePlantRegistration.Register(Plants.CherrytronWood.ID, model, preview,
                new() { (jala, magnet), (magnet, jala) }, 0f, 0f, 0, 300, 15f, NativeCherryWoodCost,
                "CherryTorch", Il2CppType.Of<Plants.CherrytronWood>());
            if (!CustomCore.CustomUltimatePlants.Contains(Type))
                CustomCore.AddUltimatePlant(Type);
            registered = true;
        }

        internal static void OnGameInit()
        {
            if (!registered) return;
            PublishWeakMetadata();

            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            if (prefabs != null && prefabs.ContainsKey(Type))
                Configure(prefabs[Type]);

            var data = PlantDataManager.GetPlantData(PlantType.CherryTorch);
            if (data != null)
            {
                if (CustomCore.CustomPlants.TryGetValue(Type, out var custom))
                {
                    CopyStats(data, custom.PlantData);
                    CustomCore.CustomPlants[Type] = custom;
                }
                var live = PlantDataManager.PlantData_Modified;
                if (live != null && live.ContainsKey(Type))
                    CopyStats(data, live[Type]);
            }
        }

        private static void PublishWeakMetadata()
        {
            if (!registered) return;
            if (!CustomCore.CustomUltimatePlants.Contains(Type))
                CustomCore.AddUltimatePlant(Type);
            if (!TravelDictionary.PlantInfo.ContainsKey(Type))
            {
                TravelDictionary.PlantInfo[Type] =
                    new Il2CppSystem.ValueTuple<Il2CppSystem.Nullable<PlantType>,
                        Il2CppSystem.Object, Il2CppSystem.Object, bool>(
                        new Il2CppSystem.Nullable<PlantType>(Type), null!, null!, false);
            }
            if (TravelDictionary.allStrongUltimtePlant.Contains(Type))
                TravelDictionary.allStrongUltimtePlant.Remove(Type);
        }

        // Game startup rebuilds the native dictionary after CorePlugin.OnGameInit.
        // Refresh at the actual Odyssey lookup rather than polling every frame.
        [HarmonyPatch(typeof(TravelHelper), nameof(TravelHelper.GetAllUltimatePlantTypes),
            new Type[] { typeof(bool), typeof(bool) })]
        private static class OdysseyLookup
        {
            [HarmonyPrefix]
            private static void Prefix() => PublishWeakMetadata();

            [HarmonyPostfix]
            private static void Postfix(bool __0, Il2CppSystem.Collections.Generic.List<PlantType> __result)
            {
                if (!registered || __result == null) return;
                if (__0) __result.Remove(Type);
                else if (!__result.Contains(Type)) __result.Add(Type);
            }
        }

        private static void CopyStats(PlantDataManager.PlantData source, PlantDataManager.PlantData target)
        {
            target.maxHealth = source.maxHealth;
            target.attackDamage = source.attackDamage;
            target.attackInterval = source.attackInterval;
            target.produceInterval = source.produceInterval;
            target.cd = source.cd;
            target.cost = source.cost;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Configure(GameObject model)
        {
            var torch = model.GetComponent<CherryTorch>();
            if (torch == null) return;
            torch.anim = V11PlantsBootstrap.ApplyExactLocalAnimationController(model, Name)
                ?? model.GetComponentInChildren<Animator>(true);
            if (torch.axis == null)
                torch.axis = model.transform.Find("Shadow") ?? model.transform;
            // Keep the real CherryLittleFly prefab and native per-plant drone pool.
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            if (prefabs != null && prefabs.ContainsKey(PlantType.CherryTorch))
            {
                var native = prefabs[PlantType.CherryTorch].GetComponent<CherryTorch>();
                if (native != null)
                {
                    torch.cherryFlyPrefab = native.cherryFlyPrefab;
                    torch.plantTag = native.plantTag;
                    torch.zombieLayer = native.zombieLayer;
                    torch.bulletLayer = native.bulletLayer;
                }
            }
        }

        internal static BulletType? CherryVersion(BulletType source) => source switch
        {
            BulletType.Bullet_pea => BulletType.Bullet_cherry,
            BulletType.Bullet_cherry => BulletType.Bullet_superCherry,
            BulletType.Bullet_star => BulletType.Bullet_cherryStar,
            BulletType.Bullet_puff => BulletType.Bullet_puff_cherry,
            BulletType.Bullet_cabbage => (BulletType)Plants.CherryCabbage.ID,
            _ => null
        };

        [HarmonyPatch(typeof(CherryTorch), nameof(CherryTorch.OnTriggerEnter2D))]
        private static class ConvertProjectile
        {
            [HarmonyPrefix]
            [MethodImpl(MethodImplOptions.NoInlining)]
            private static bool Prefix(CherryTorch __instance, Collider2D __0)
            {
                if (__instance.thePlantType != Type) return true;
                var bullet = __0 == null ? null : __0.GetComponent<Bullet>();
                if (bullet == null || bullet.shootByZombie || bullet.dying || !__instance.CheckFire(bullet))
                    return false;

                // Dispatch only on the type that crossed the trigger. FirePeas stamps the
                // new bullet's native torchWood field; CheckFire rejects that same torch,
                // but allows another torch further down the lane. No managed pool state.
                var originalType = bullet.theBulletType;
                if (originalType == BulletType.Bullet_superCherry)
                {
                    if (__instance.cherryFlyPrefab != null && __instance.SummonPlant(bullet.Damage))
                        bullet.Die();
                    return false;
                }

                var next = CherryVersion(originalType);
                var action = Board.Instance?.boardAction;
                var projectiles = GameAPP.resourcesManager?.bulletPrefabs;
                if (next.HasValue && action != null && projectiles != null && projectiles.ContainsKey(next.Value))
                    action.FirePeas(bullet, __instance, 0, next.Value, true);
                return false;
            }
        }
    }
}

namespace PlantsPlus.Plants
{
    public sealed class CherrytronWood : MonoBehaviour
    {
        public const int ID = 6083;
        public CherrytronWood(IntPtr pointer) : base(pointer) { }
        public void Start() => Core.CherrytronWoodBootstrap.Configure(gameObject);
    }
}
