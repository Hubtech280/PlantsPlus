using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PlantsPlus.Core.Shop
{
    // Same renderer is used by the isolated Unity visual audit and by the mod.
    internal static class ShopArtwork
    {
        internal static Dictionary<string,Image> Build(GameObject prefab,Transform parent)
        {
            var parts=new List<SpriteRenderer>();
            foreach(var renderer in prefab.GetComponentsInChildren<SpriteRenderer>(true))
                if(renderer.sprite!=null)parts.Add(renderer);
            if(parts.Count==0)throw new InvalidOperationException("Shop prefab has no sprites");
            var bounds=WorldBounds(parts[0]);
            foreach(var part in parts)bounds.Encapsulate(WorldBounds(part));
            float scale=Mathf.Min(800f/bounds.size.x,600f/bounds.size.y);
            // Bg and Prev share sortingOrder=0 in the authored prefab. Force
            // the background behind its labels rather than relying on tie order.
            parts.Sort((a,b)=>a==b ? 0 : a.name=="Bg" ? -1 : b.name=="Bg" ? 1 : a.sortingOrder.CompareTo(b.sortingOrder));
            var images=new Dictionary<string,Image>();
            foreach(var part in parts)
            {
                var b=WorldBounds(part);
                var go=new GameObject(part.name);go.layer=parent.gameObject.layer;
                var rect=go.AddComponent<RectTransform>();rect.SetParent(parent,false);
                rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
                rect.anchoredPosition=new Vector2((b.center.x-bounds.center.x)*scale,(b.center.y-bounds.center.y)*scale);
                rect.sizeDelta=new Vector2(b.size.x*scale,b.size.y*scale);
                var image=go.AddComponent<Image>();image.sprite=part.sprite;image.color=part.color;image.raycastTarget=false;
                go.SetActive(part.gameObject.activeSelf);images.Add(part.name,image);
            }
            foreach(string name in new[]{"Bg","CrazyD_shopsign","Menu_signtext","Menu_highlight","Prev_signtext","Prev_highlight","Next_signtext","Next_highlight"})
                if(!images.ContainsKey(name))throw new InvalidOperationException("Missing shop artwork: "+name);
            return images;
        }
        private static Bounds WorldBounds(SpriteRenderer renderer)
        {
            Bounds local=renderer.sprite.bounds;
            var bounds=new Bounds(renderer.transform.TransformPoint(local.center),Vector3.zero);
            foreach(float x in new[]{local.min.x,local.max.x})
                foreach(float y in new[]{local.min.y,local.max.y})
                    bounds.Encapsulate(renderer.transform.TransformPoint(new Vector3(x,y,0)));
            return bounds;
        }
    }
}
