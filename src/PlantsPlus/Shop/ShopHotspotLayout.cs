using UnityEngine;
namespace PlantsPlus.Core.Shop
{
    internal static class ShopHotspotLayout
    {
        internal static void Place(RectTransform rect,RectTransform screen,Camera camera,Bounds bounds)
        {
            var lo=camera.WorldToViewportPoint(bounds.min);var hi=camera.WorldToViewportPoint(bounds.max);
            rect.anchoredPosition=new Vector2((lo.x+hi.x)*.5f*screen.rect.width,(lo.y+hi.y)*.5f*screen.rect.height);
            rect.sizeDelta=new Vector2((hi.x-lo.x)*screen.rect.width,(hi.y-lo.y)*screen.rect.height);
        }
    }
}
