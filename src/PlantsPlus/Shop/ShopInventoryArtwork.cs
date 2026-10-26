using System;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using TMPro;
#else
using Il2CppTMPro;
#endif

namespace PlantsPlus.Core.Shop
{
    internal sealed class ShopInventoryArtwork
    {
        internal readonly RectTransform Root;
        private readonly Image card,portrait;
        private readonly TextMeshProUGUI price;
        private readonly Button button;
        internal ShopInventoryArtwork(Transform parent,string name,Sprite cardSprite,Sprite face,TextMeshProUGUI font,float x,Action purchase)
        {
            Root=Rect(parent,name,new Vector2(x,.365f),new Vector2(112,164));
            card=Root.gameObject.AddComponent<Image>();card.sprite=cardSprite;card.preserveAspect=true;
            button=Root.gameObject.AddComponent<Button>();button.targetGraphic=card;button.transition=Selectable.Transition.None;
#if UNITY_EDITOR
            button.onClick.AddListener(()=>purchase());
#else
            UnityEngine.Events.UnityAction click=purchase;button.onClick.AddListener(click);
#endif
            var image=Rect(Root,"Portrait",new Vector2(.5f,.56f),new Vector2(87,102));
            portrait=image.gameObject.AddComponent<Image>();portrait.sprite=face;portrait.preserveAspect=true;portrait.raycastTarget=false;
            var tag=Rect(Root,"YellowPrice",new Vector2(.5f,0),new Vector2(124,32));
            tag.anchoredPosition=new Vector2(0,-30);
            var yellow=tag.gameObject.AddComponent<Image>();yellow.color=new Color(1f,.84f,.28f);yellow.raycastTarget=false;
            var text=UnityEngine.Object.Instantiate(font,tag,false);text.name="Price";text.gameObject.SetActive(true);
            var tr=text.GetComponent<RectTransform>();tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;tr.offsetMin=tr.offsetMax=Vector2.zero;
            tr.localScale=Vector3.one;tr.localRotation=Quaternion.identity;text.enabled=true;text.margin=Vector4.zero;
            text.fontSize=23;text.enableAutoSizing=false;text.color=new Color(.19f,.09f,.025f);text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;
            text.fontStyle=FontStyles.Bold;price=text;
        }
        internal void Set(bool owned,int cost,bool affordable=true)
        {
            card.color=portrait.color=owned?new Color(.28f,.28f,.28f,1):Color.white;
            price.text=owned?"Sold out":cost.ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
            price.color=!owned&&!affordable?new Color(.65f,.04f,.025f):new Color(.19f,.09f,.025f);
            button.interactable=!owned;
        }
        private static RectTransform Rect(Transform parent,string name,Vector2 anchor,Vector2 size)
        {
            var go=new GameObject(name);go.layer=parent.gameObject.layer;var rect=go.AddComponent<RectTransform>();
            rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=anchor;rect.pivot=new Vector2(.5f,.5f);rect.sizeDelta=size;
            return rect;
        }
    }
}
