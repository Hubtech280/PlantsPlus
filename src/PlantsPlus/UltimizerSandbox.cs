using System;
using System.Linq;
using HarmonyLib;
using Il2Cpp;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PlantsPlus.Core
{
    [HarmonyPatch(typeof(IZBottomMenu), nameof(IZBottomMenu.Update))]
    internal static class UltimizerSandbox
    {
        [HarmonyPostfix]
        private static void Postfix(IZBottomMenu __instance)
        {
            var root = __instance.plantLibrary?.transform;
            var buttons = root?.Find("Buttons");
            var template = buttons?.Find("NextPage");
            if (root == null || buttons == null || template == null || buttons.Find("SelectUltimizer") != null) return;
            try
            {
                var clone = UnityEngine.Object.Instantiate(template, buttons);
                clone.name = "SelectUltimizer";
                foreach (var text in clone.GetComponentsInChildren<TextMeshProUGUI>(true))
                    text.text = LocalizationBridge.Select("终极者", "Ultimizer Plants", "Plantes Ultimizer");
                var button = clone.GetComponent<UIButton>();
                button.clickEvent = new UnityEvent();
                button.clickEvent.AddListener(new Action(() => Open(root)));
                // Keep the whole seven-button sidebar within its original span.
                // This sandbox uses manual positions, not an extra panel.
                var old = buttons.GetComponentsInChildren<UIButton>(true)
                    .Where(b => b != button && b.gameObject.activeSelf)
                    .OrderByDescending(b => b.transform.localPosition.y).ToList();
                if (old.Count > 1)
                {
                    float top = old[0].transform.localPosition.y;
                    float bottom = old[old.Count - 1].transform.localPosition.y;
                    old.Insert(Math.Min(3, old.Count), button);
                    for (int i = 0; i < old.Count; i++)
                    {
                        var pos = old[i].transform.localPosition;
                        old[i].transform.localPosition = new Vector3(pos.x, Mathf.Lerp(top, bottom, (float)i / (old.Count - 1)), pos.z);
                        old[i].originPosition = old[i].transform.localPosition;
                    }
                }
                clone.gameObject.SetActive(true);
            }
            catch (Exception e) { Plugin.Logger.LogError("[Ultimizer Sandbox] Button: " + e); }
        }

        private static void Open(Transform root)
        {
            try
            {
                var grid = root.Find("Grid");
                if (grid == null) return;
                var page = grid.Find("UltimizerCards");
                if (page == null)
                {
                    var template = grid.Find("全部植物") ?? grid.Find("Main");
                    if (template == null) throw new InvalidOperationException("Native sandbox card shell missing.");
                    var obj = UnityEngine.Object.Instantiate(template.gameObject, grid);
                    obj.SetActive(false);
                    obj.name = "UltimizerCards";
                    page = obj.transform;
                    // Retain one native card container; remove all other cards
                    // from this clone only. Original adventure pages are untouched.
                    var cards = page.GetComponentsInChildren<CardUI>(true);
                    if (cards.Length == 0) throw new InvalidOperationException("Native sandbox card template missing.");
                    var keep = cards[0];
                    for (int i = 1; i < cards.Length; i++)
                    {
                        cards[i].transform.parent.gameObject.SetActive(false);
                        UnityEngine.Object.Destroy(cards[i].transform.parent.gameObject);
                    }
                    var retainedPage = keep.transform;
                    while (retainedPage.parent != page && retainedPage.parent != null) retainedPage = retainedPage.parent;
                    for (int i = page.childCount - 1; i >= 0; i--)
                    {
                        var child = page.GetChild(i);
                        if (child == retainedPage) continue;
                        child.gameObject.SetActive(false);
                        UnityEngine.Object.Destroy(child.gameObject);
                    }
                    for(int index=0;index<UltimizerTier.IDs.Length;index++)
                    {
                        var card=index==0 ? keep : UnityEngine.Object.Instantiate(keep.transform.parent.gameObject,keep.transform.parent.parent).GetComponentInChildren<CardUI>(true);
                        if(index>0 && card.transform.parent.parent.GetComponent<LayoutGroup>()==null)
                            card.transform.parent.localPosition=keep.transform.parent.localPosition+new Vector3(85f*index,0,0);
                        var type=(PlantType)UltimizerTier.IDs[index];
                        Mouse.Instance.ChangeCardSprite(type,card);
                        card.thePlantType=type;card.theSeedType=(int)type;card.theSeedCost=0;card.fullCD=0f;
                        var preview=card.transform.GetChild(0).GetComponent<Image>();
                        preview.sprite=GameAPP.resourcesManager.plantPreviews[type].GetComponent<SpriteRenderer>().sprite;
                        preview.SetNativeSize();
                        foreach(var text in card.GetComponentsInChildren<TextMeshProUGUI>(true)) text.text="0";
                        var collider=card.GetComponent<BoxCollider2D>();
                        if(collider!=null) collider.enabled=true;
                        card.gameObject.SetActive(true);
                        for(var parent=card.transform.parent;parent!=page && parent!=null;parent=parent.parent) parent.gameObject.SetActive(true);
                    }
                    Plugin.Logger.LogInfo("[Ultimizer Sandbox] Dedicated card section created.");
                }
                for (int i = 0; i < grid.childCount; i++) grid.GetChild(i).gameObject.SetActive(grid.GetChild(i) == page);
            }
            catch (Exception e) { Plugin.Logger.LogError("[Ultimizer Sandbox] Page: " + e); }
        }
    }
}
