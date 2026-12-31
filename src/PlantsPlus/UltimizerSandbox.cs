using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;

namespace PlantsPlus.Core
{
    // In 4.3 the sandbox builder owns category selection, card ownership,
    // search indexes and pagination. Never clone a populated category.
    [HarmonyPatch(typeof(PlantCardPackageBuilder), "Start")]
    internal static class UltimizerSandbox
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(PlantCardPackageBuilder __instance)
        {
            if (__instance == null || __instance.groups == null || __instance.searchPages == null)
                return;

            var group = LocalizationBridge.Select("\u7ec8\u6781\u8005", "Ultimizer Plants", "Plantes Ultimizer");
            if (__instance.groups.ContainsKey(group)) return;

            try
            {
                var plants = new Il2CppSystem.Collections.Generic.List<PlantType>();
                var seen = new HashSet<int>();
                foreach (int id in UltimizerTier.IDs)
                {
                    var type = (PlantType)id;
                    if (!seen.Add(id)) continue;
                    if (!GameAPP.resourcesManager.plantPreviews.ContainsKey(type))
                    {
                        Plugin.Logger.LogWarning("[Ultimizer Sandbox 4.3] Missing registered preview: " + id);
                        return;
                    }
                    plants.Add(type);
                }
                if (plants.Count == 0) return;

                __instance.RegisterGroup(group, plants);
                if (__instance.groups.ContainsKey(group) && __instance.currentGroup != group)
                    __instance.groups[group].gameObject.SetActive(false);

                if (__instance.searchPages.ContainsKey(group))
                {
                    var search = __instance.searchPages[group];
                    Plugin.Logger.LogInfo("[Ultimizer Sandbox 4.3] Native category registered | cards=" + plants.Count +
                        " | pages=" + search.pages.Count + " | registered=" + search.registered.Count);
                }
                else
                    Plugin.Logger.LogWarning("[Ultimizer Sandbox 4.3] Native search registration absent.");
            }
            catch (System.Exception exception)
            {
                Plugin.Logger.LogWarning("[Ultimizer Sandbox 4.3] Native registration: " + exception);
            }
        }
    }
}
