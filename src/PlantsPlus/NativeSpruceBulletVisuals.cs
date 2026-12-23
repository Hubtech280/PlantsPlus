using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace PlantsPlus.Core;

// Native checkout resets the bullet root and gameplay fields, not the Sprite child.
// Restore only the two stock models whose live Sprite child Fusion+ customizes.
[HarmonyPatch(typeof(CreateBullet), nameof(CreateBullet.SetBullet))]
internal static class NativeSpruceBulletVisuals
{
    [HarmonyPostfix, HarmonyPriority(Priority.First)]
    private static void Postfix(BulletType theBulletType, Bullet __result)
    {
        if (theBulletType != BulletType.Bullet_spruce && theBulletType != BulletType.Bullet_spruceBallista)
            return;
        if (__result == null)
            return;

        var prefabs = GameAPP.resourcesManager?.bulletPrefabs;
        if (prefabs == null || !prefabs.TryGetValue(theBulletType, out var prefab) || prefab == null)
            return;

        var stock = prefab.transform.Find("Sprite");
        var live = __result.transform.Find("Sprite");
        if (stock == null || live == null || stock == live)
            return;

        var stockRenderer = stock.GetComponent<SpriteRenderer>();
        var liveRenderer = live.GetComponent<SpriteRenderer>();
        if (stockRenderer == null || liveRenderer == null || stockRenderer.sprite == null)
            return;

        if (liveRenderer.sprite != stockRenderer.sprite) liveRenderer.sprite = stockRenderer.sprite;
        if (live.localPosition != stock.localPosition) live.localPosition = stock.localPosition;
        if (live.localScale != stock.localScale) live.localScale = stock.localScale;
        if (live.localRotation != stock.localRotation) live.localRotation = stock.localRotation;
    }
}
