using System;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;

namespace PlantsPlus.Core
{
    // CustomizeLib's 4.2 GameAPPPatch.Prefix republishes the registered assets
    // on every LoadResources. All resource maps except PlantData_Default use
    // index assignment; the latter unconditionally calls Add and aborts
    // the whole prefix on the second load, leaving later previews absent.
    internal static class ResourceReloadCompatibility
    {
        private const string SourceType = "CustomizeLib.MelonLoader.GameAPPPatch";
        internal static void Install()
        {
            var target = AccessTools.DeclaredMethod(typeof(GameAPP), "LoadResources", Type.EmptyTypes);
            var declaring = typeof(CustomCore).Assembly.GetType(SourceType, false);
            var legacy = declaring == null ? null : AccessTools.DeclaredMethod(declaring, "Prefix", Type.EmptyTypes);
            var prepare = AccessTools.DeclaredMethod(typeof(ResourceReloadCompatibility), nameof(PrepareReload), Type.EmptyTypes);
            if (target == null || legacy == null || prepare == null)
            {
                Plugin.Logger.LogWarning("[Resource Reload] Exact CustomizeLib LoadResources patch not found; no compatibility hook installed.");
                return;
            }
            var info = HarmonyLib.Harmony.GetPatchInfo(target);
            Patch? source = null;
            if (info != null)
                foreach (var patch in info.Prefixes)
                {
                    if (patch.PatchMethod == legacy) source = patch;
                    if (patch.PatchMethod == prepare) return;
                }
            if (source == null)
            {
                Plugin.Logger.LogWarning("[Resource Reload] CustomizeLib prefix not installed; compatibility hook skipped.");
                return;
            }
            var harmony = new HarmonyLib.Harmony("PvZFusionPlus.ResourceReload");
            harmony.Patch(target, prefix: new HarmonyMethod
            {
                method = prepare, priority = Priority.First, before = new[] { source.owner }
            });
            Plugin.Logger.LogInfo("[Resource Reload] Guard before CustomizeLib.GameAPPPatch.Prefix; owner=" + source.owner);
        }

        // Do not skip any of the library's original registrations, recipes,
        // prefabs, previews, bullets or sounds. Clear ONLY keys that the next
        // prefix is about to Add, allowing the full native reload to run.
        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static void PrepareReload()
        {
            var defaults = PlantDataManager.PlantData_Default;
            if (defaults == null || CustomCore.CustomPlants == null) return;
            int removed = 0;
            foreach (var registration in CustomCore.CustomPlants)
            {
                if (registration.Value.PlantData == null) continue;
                if (defaults.ContainsKey(registration.Key) && defaults.Remove(registration.Key))
                    removed++;
            }
            if (removed > 0)
                Plugin.Logger.LogInfo("[Resource Reload] Cleared " + removed + " already-registered custom stat keys for immediate republication.");
        }
    }
}