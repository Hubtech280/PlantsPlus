using System;
using HarmonyLib;
using Il2Cpp;
using PlantsPlus.Plants;
using UnityEngine;

namespace PlantsPlus.Core
{
    // The full board prefab is cloned for Almanac portraits. Stormion's
    // delivered controller automatically leaves Idle for Shoot1; its live
    // combat behaviour suppresses that transition on the lawn, but an Almanac
    // portrait is deliberately not a member of Board.boardEntity.plants.
    // Sample just the genuine authored Idle clip, advancing at normal speed,
    // on that one native portrait. Never change the bundle, controller or
    // gameplay instance, and never invoke animation events in the preview.
    internal static class StormionAlmanacPreview
    {
        private static GameObject? portrait;
        private static Animator? animator;
        private static AnimationClip? idle;
        private static float started;
        private static GameObject? hiddenUpgradeButton;
        private static bool Target(PlantType kind) =>
            (int)kind == Stormion.ID || (int)kind == Blizzarnion.ID;

        private static void Clear()
        {
            portrait = null;
            animator = null;
            idle = null;
        }

        private static void Bind(AlmanacPlantWindow window, PlantType kind)
        {
            Clear();
            if (window == null || !Target(kind) || window.showedPlant == null) return;
            var shown = window.showedPlant;
            var label = (int)kind == Stormion.ID ? "Stormion" : "Blizzarnion";
            var anim = shown.GetComponentInChildren<Animator>(true);
            var authoredIdle = V11PlantsBootstrap.GetAuthoredAnimationClip(label, "idle");
            if (anim == null || authoredIdle == null || authoredIdle.length <= 0f)
            {
                Plugin.Logger.LogWarning("[Cloud Almanac] Authored idle unavailable: " + label);
                return;
            }
            // Only the clone returned by SetPlant is touched. Disabling the
            // Animator stops the automatic transitions and event callbacks.
            anim.fireEvents = false;
            anim.enabled = false;
            portrait = shown;
            animator = anim;
            idle = authoredIdle;
            started = Time.unscaledTime;
            idle.SampleAnimation(anim.gameObject, 0f);
            Plugin.Logger.LogInfo("[Cloud Almanac] " + label + " portrait | idle=" + idle.name + " | animator disabled; samples only");
        }

        // A Stormion upgrade card has no fusion browser. Restoring the
        // previous visible button before a new native selection lets the
        // game's own selection logic decide the next card's controls.
        private static void RestoreUpgradeButton()
        {
            if (hiddenUpgradeButton != null) hiddenUpgradeButton.SetActive(true);
            hiddenUpgradeButton = null;
        }
        private static void HideUpgradeButton(AlmanacPlantWindow? window, PlantType kind)
        {
            if (window == null || (int)kind != Stormion.ID) return;
            var button = window.menu?.button_lookMix;
            if (button != null && button.activeSelf)
            {
                hiddenUpgradeButton = button;
                button.SetActive(false);
            }
        }
        [HarmonyPatch(typeof(AlmanacPlantMenu), nameof(AlmanacPlantMenu.LookMix))]
        private static class UpgradeLookMix
        {
            [HarmonyPrefix, HarmonyPriority(Priority.First)]
            private static bool Prefix(AlmanacPlantMenu __instance) =>
                __instance.window == null || (int)__instance.window.currentPlantType != Stormion.ID;
        }

        [HarmonyPatch(typeof(AlmanacPlantWindow), "SetPlant")]
        private static class PortraitSelection
        {
            [HarmonyPrefix, HarmonyPriority(Priority.First)]
            private static void Prefix() => RestoreUpgradeButton();
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix(AlmanacPlantWindow __instance, PlantType thePlantType)
            {
                Bind(__instance, thePlantType);
                HideUpgradeButton(__instance, thePlantType);
            }
        }

        [HarmonyPatch(typeof(AlmanacPlantMenu), "Update")]
        private static class PortraitTick
        {
            [HarmonyPostfix]
            private static void Postfix(AlmanacPlantMenu __instance)
            {
                var window = __instance.window;
                if (window == null || !window.gameObject.activeInHierarchy || !Target(window.currentPlantType))
                { Clear(); return; }
                HideUpgradeButton(window, window.currentPlantType);
                if (portrait != window.showedPlant || animator == null || idle == null)
                    Bind(window, window.currentPlantType);
                if (portrait == null || animator == null || idle == null) return;
                // The native menu may restore Animator.enabled during setup;
                // keep event playback confined to actual board plants.
                if (animator.enabled) animator.enabled = false;
                idle.SampleAnimation(animator.gameObject, Mathf.Repeat(Time.unscaledTime - started, idle.length));
            }
        }
    }
}
