using System;
using HarmonyLib;
using Il2Cpp;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PlantsPlus.Core
{
    internal static class UltimizerTier
    {
        internal static readonly int[] IDs = {Plants.TachyonCollider.ID,Plants.ShrapnelShroom.ID};
        internal static bool Contains(int id) => id == Plants.TachyonCollider.ID || id == Plants.ShrapnelShroom.ID;
    }

    [HarmonyPatch(typeof(AlmanacPlantMenu), "Awake")]
    internal static class UltimizerAlmanacCategory
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(AlmanacPlantMenu __instance)
        {
            try
            {
                var content = __instance.transform.Find("Scroll View/Viewport/Content");
                if (content == null || content.Find("LookUltimizer") != null) return;
                var template = content.Find("LookRedCard");
                if (template == null) return;
                var category = UnityEngine.Object.Instantiate(template, content);
                category.name = "LookUltimizer";
                category.SetSiblingIndex(template.GetSiblingIndex());
                foreach (var text in category.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    text.text = LocalizationBridge.Select("终极者", "Ultimizer", "Ultimizer");
                }
                var button = category.GetComponent<UIButton>();
                button.clickEvent = new UnityEvent();
                button.clickEvent.AddListener(new Action(() => __instance.ShowPlants(
                    new Func<PlantType, bool>(type => UltimizerTier.Contains((int)type)))));
                var rect = content.GetComponent<RectTransform>();
                var size = category.GetComponent<RectTransform>();
                var layout = content.GetComponent<VerticalLayoutGroup>();
                float step = size.rect.height + (layout != null ? layout.spacing : 5f);
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, rect.sizeDelta.y + step);
                if (layout == null)
                {
                    category.localPosition = template.localPosition;
                    for (int i = category.GetSiblingIndex() + 1; i < content.childCount; i++)
                        content.GetChild(i).localPosition += Vector3.down * step;
                }
                category.gameObject.SetActive(true);
                LayoutRebuilder.MarkLayoutForRebuild(rect);
            }
            catch (Exception e) { Plugin.Logger.LogError("[Ultimizer] Almanac category failed: " + e); }
        }
    }
}
