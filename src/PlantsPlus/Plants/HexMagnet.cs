using System;
using System.Collections.Generic;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class HexMagnetBootstrap
    {
        private const string Name = "Hex-Magnet";
        private static bool registered;
        internal static AnimationClip? BackAttractClip { get; private set; }
        private static PlantType Type => (PlantType)Plants.HexMagnet.ID;

        internal static void OnStart()
        {
            if (registered) return;
            var bundle = CustomCore.GetAssetBundle(typeof(HexMagnetBootstrap).Assembly,
                "PlantsPlus.Resources.AssetBundles.hex_magnet");
            var model = bundle?.GetAsset<GameObject>("ThreeMagnetshroomPrefab");
            var preview = bundle?.GetAsset<GameObject>("ThreeMagnetshroomPreview");
            if (model == null || preview == null) throw new InvalidOperationException("Hex-Magnet prefabs missing.");
            var animator = model.GetComponent<Animator>();
            if (animator?.runtimeAnimatorController != null)
                foreach (var clip in animator.runtimeAnimatorController.animationClips)
                    if (clip != null && clip.name == "back_attrack") BackAttractClip = clip;
            model.tag = "Plant";
            preview.tag = "Preview";
            var donor = (int)PlantType.ThreeMagnetshroom;
            NativePlantRegistration.Register(Plants.HexMagnet.ID, model, preview,
                new() { (donor, donor) }, 0f, 0f, 0, 300, 15f, 0,
                "ThreeMagnetshroom", Il2CppType.Of<Plants.HexMagnet>());
            registered = true;
        }

        internal static void OnGameInit()
        {
            if (!registered) return;
            OdysseyRegistration.RegisterWeak(Type, Name);
            var donor = PlantDataManager.GetPlantData(PlantType.ThreeMagnetshroom);
            if (donor == null) return;
            if (CustomCore.CustomPlants.TryGetValue(Type, out var custom))
            {
                CopyStats(donor, custom.PlantData);
                CustomCore.CustomPlants[Type] = custom;
            }
            var live = PlantDataManager.PlantData_Modified;
            if (live != null && live.ContainsKey(Type)) CopyStats(donor, live[Type]);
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

        [HarmonyPatch(typeof(TravelHelper), nameof(TravelHelper.GetAllUltimatePlantTypes),
            new Type[] { typeof(bool), typeof(bool) })]
        private static class OdysseyLookup
        {
            [HarmonyPostfix]
            private static void Postfix(bool __0, Il2CppSystem.Collections.Generic.List<PlantType> __result)
            {
                if (!registered || __result == null) return;
                OdysseyRegistration.RegisterWeak(Type, Name);
                if (__0) __result.Remove(Type);
                else if (!__result.Contains(Type)) __result.Add(Type);
            }
        }

        [HarmonyPatch(typeof(ThreeMagnetshroom), nameof(ThreeMagnetshroom.TryGetFreeSlot))]
        private static class ExtraSlots
        {
            [HarmonyPostfix]
            private static void Postfix(ThreeMagnetshroom __instance, ref ThreeMagnetshroom.Hand __0, ref bool __result)
            {
                if (__result || __instance.thePlantType != Type) return;
                var hex = __instance.GetComponent<Plants.HexMagnet>();
                if (hex == null) return;
                hex.Configure(__instance);
                var free = hex.GetFreeExtraSlot();
                if (free == null) return;
                __0 = free;
                __result = true;
            }
        }

        [HarmonyPatch(typeof(ThreeMagnetshroom), nameof(ThreeMagnetshroom.OnUpdate))]
        private static class NativeTick
        {
            [HarmonyPostfix]
            private static void Postfix(ThreeMagnetshroom __instance, float __0)
            {
                if (__instance.thePlantType != Type) return;
                var hex = __instance.GetComponent<Plants.HexMagnet>();
                if (hex == null) return;
                hex.Configure(__instance);
                hex.TickExtraSlots(__0);
            }
        }

        [HarmonyPatch(typeof(ThreeMagnetshroom), nameof(ThreeMagnetshroom.DieEventMustExecute))]
        private static class NativeDeath
        {
            [HarmonyPrefix]
            private static void Prefix(ThreeMagnetshroom __instance)
            {
                if (__instance.thePlantType != Type) return;
                __instance.GetComponent<Plants.HexMagnet>()?.DropExtraSlots();
            }
        }

        [HarmonyPatch(typeof(ThreeMagnetshroom), nameof(ThreeMagnetshroom.UpdateHand))]
        private static class TripleCooldown
        {
            [HarmonyPrefix]
            private static void Prefix(ThreeMagnetshroom __instance, ThreeMagnetshroom.Hand __0, ref float __1)
            {
                if (__instance.thePlantType == PlantType.ThreeMagnetshroom && __0 != null &&
                    __0.cooldown > 0f && __0.item == null && !__0.throwing &&
                    Plants.HexMagnet.HasNearbySupport(__instance))
                    __1 /= HexMagnetRules.CooldownMultiplier;
            }
        }

        [HarmonyPatch(typeof(Plant), nameof(Plant.UpdateAttackCountDown))]
        private static class BasicCooldown
        {
            [HarmonyPrefix]
            private static void Prefix(Plant __instance, ref float __0)
            {
                if (__instance.thePlantType == PlantType.Magnetshroom &&
                    __instance.thePlantAttackCountDown > 0f && Plants.HexMagnet.HasNearbySupport(__instance))
                    __0 /= HexMagnetRules.CooldownMultiplier;
            }
        }
    }
}

namespace PlantsPlus.Plants
{
    public sealed class HexMagnet : MonoBehaviour
    {
        public const int ID = 7786;
        private static readonly HashSet<HexMagnet> active = new();
        private ThreeMagnetshroom? native;
        private ThreeMagnetshroom.Hand[]? extras;
        private readonly float[] throwTimers = new float[Core.HexMagnetRules.SlotCount - 2];
        private const int BackSlot = 3;
        private Transform? backAnchor;
        private SpriteRenderer? backRenderer;
        private Sprite? backRestSprite;
        private Vector3 backRestPosition;
        private Quaternion backRestRotation;
        private float backAnimationTime = -1f;
        private bool backWasHolding;
        private bool resetBackPose;
        private bool configured;
        public HexMagnet(IntPtr pointer) : base(pointer) { }

        public void Start()
        {
            var magnet = GetComponent<ThreeMagnetshroom>();
            if (magnet != null) Configure(magnet);
        }

        internal void Configure(ThreeMagnetshroom magnet)
        {
            if (configured) return;
            var head = transform.Find("Pos/Magnetshroom_head");
            var left = transform.Find("Pos/LeftHand/Magnet_little");
            var right = transform.Find("Pos/RightHand/Magnet_little");
            var back = transform.Find("Pos/Magnetshroom_head/Magnetshroom_back");
            if (head == null || left == null || right == null || back == null) return;
            backAnchor = back;
            backRenderer = back.GetComponent<SpriteRenderer>();
            backRestSprite = backRenderer?.sprite;
            backRestPosition = back.localPosition;
            backRestRotation = back.localRotation;
            native = magnet;
            extras = new[] {
                new ThreeMagnetshroom.Hand(head, "Left"),
                new ThreeMagnetshroom.Hand(left, "Left"),
                new ThreeMagnetshroom.Hand(right, "Right"),
                new ThreeMagnetshroom.Hand(back, "Right")
            };
            configured = true;
            active.Add(this);
        }

        internal ThreeMagnetshroom.Hand? GetFreeExtraSlot()
        {
            if (extras == null) return null;
            foreach (var slot in extras)
                if (slot.CanAttract) return slot;
            return null;
        }

        internal void TickExtraSlots(float dt)
        {
            if (extras == null || native == null) return;
            // The donor's three animation layers cannot reach the authored back state.
            // Sample its one-anchor clip separately while its new object is arriving.
            bool backHolding = extras[BackSlot].item != null;
            if (backHolding && !backWasHolding && Core.HexMagnetBootstrap.BackAttractClip != null)
                backAnimationTime = 0f;
            else if (backAnimationTime >= 0f)
                backAnimationTime += dt;
            backWasHolding = backHolding;

            for (int i = 0; i < extras.Length; i++)
            {
                var slot = extras[i];
                native.UpdateHand(slot, dt);
                if (!slot.throwing) { throwTimers[i] = 0f; continue; }
                throwTimers[i] += dt;
                if (throwTimers[i] < ThreeMagnetshroom.throwReleaseTime) continue;
                if (slot.item != null) native.ReleaseIron(slot);
                if (slot.cooldown <= 0f) slot.cooldown = ThreeMagnetshroom.handCooldown;
                slot.throwing = false;
                throwTimers[i] = 0f;
            }
        }

        public void LateUpdate()
        {
            var clip = Core.HexMagnetBootstrap.BackAttractClip;
            if (backAnimationTime < 0f || clip == null || backAnchor == null) return;
            if (backAnimationTime < clip.length)
            {
                clip.SampleAnimation(gameObject, backAnimationTime);
                resetBackPose = true;
            }
            else RestoreBackPose();
        }

        private void RestoreBackPose()
        {
            backAnimationTime = -1f;
            if (!resetBackPose || backAnchor == null) return;
            resetBackPose = false;
            backAnchor.localPosition = backRestPosition;
            backAnchor.localRotation = backRestRotation;
            if (backRenderer != null) backRenderer.sprite = backRestSprite;
        }

        private void OnDisable()
        {
            backWasHolding = false;
            RestoreBackPose();
        }

        internal void DropExtraSlots()
        {
            active.Remove(this);
            if (native == null || extras == null) return;
            foreach (var slot in extras)
                if (slot.item != null) native.DropHandIron(slot);
        }

        internal static bool HasNearbySupport(Plant plant)
        {
            foreach (var hex in active)
                if (hex != null && hex.isActiveAndEnabled && hex.native != null &&
                    Core.HexMagnetRules.Near(plant.thePlantColumn, plant.thePlantRow,
                        hex.native.thePlantColumn, hex.native.thePlantRow))
                    return true;
            return false;
        }

        public void OnDestroy() => active.Remove(this);
    }
}


