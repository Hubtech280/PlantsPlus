using System;
using System.Collections.Generic;
using Il2Cpp;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PlantsPlus.Core.Shop
{
    internal sealed class DaveShopPage : IDisposable
    {
        private readonly ShopSession session=new ShopSession();
        private readonly Dictionary<string,RectTransform> hotspots=new Dictionary<string,RectTransform>();
        private GameObject? root;
        private RectTransform? rootRect;
        private ShopInputBlock? input;
        private ShopScene? scene;
        private RawImage? display;
        private ShopInventoryArtwork? magma,frost;
        private GardenMoney? previousMoney,money;
        private float nextInventoryRefresh;

        internal DaveShopPage(GameObject prefab,RuntimeAnimatorController controller,AnimationClip opening,MainMenu owner)
        {
            try
            {
                scene=new ShopScene(prefab,controller,opening);
                root=new GameObject("PlantsPlus_DaveShop");root.layer=GameAPP.canvasUp.gameObject.layer;
                rootRect=root.AddComponent<RectTransform>();
                var canvas=root.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                canvas.sortingLayerID=SortingLayer.NameToID("UI");canvas.sortingOrder=32765;
                var scale=root.AddComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scale.referenceResolution=new Vector2(1920,1080);scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
                root.AddComponent<GraphicRaycaster>();display=root.AddComponent<RawImage>();display.raycastTarget=true;
                Bind("Menu",Dispose,true);
                Bind("Prev",()=>{},session.PageCount>1);Bind("Next",()=>{},session.PageCount>1);
                Inventory();
                var lifetime=root.AddComponent<DaveShopLifetime>();lifetime.owner=owner;lifetime.close=Dispose;lifetime.tick=Update;
                input=new ShopInputBlock(owner.gameObject);
                Canvas.ForceUpdateCanvases();Update();
            }
            catch{Dispose();throw;}
        }
        private void Inventory()
        {
            TextMeshProUGUI? font=null;
            foreach(var text in Resources.FindObjectsOfTypeAll<TextMeshProUGUI>())
                if(text!=null&&text.font!=null&&text.gameObject.activeInHierarchy){font=text;break;}
            if(font==null)throw new InvalidOperationException("Native shop font unavailable");
            var resources=GameAPP.resourcesManager;
            var background=resources.CardBgTypes[CardBgType.Default];
            var magmaFace=resources.plantPreviews[(PlantType)FinalPeas.Magma].GetComponentInChildren<SpriteRenderer>(true).sprite;
            var frostFace=resources.plantPreviews[(PlantType)FinalPeas.Frost].GetComponentInChildren<SpriteRenderer>(true).sprite;
            magma=new ShopInventoryArtwork(root!.transform,"MagmaRecipe",background,magmaFace,font,.72f,()=>{RecipeShop.Buy(FinalPeas.Magma);Update();});
            frost=new ShopInventoryArtwork(root.transform,"FrostRecipe",background,frostFace,font,.87f,()=>{RecipeShop.Buy(FinalPeas.Frost);Update();});
            var garden=Resources.Load<GameObject>("UI/Prefabs/GardenUI");
            var template=garden?.GetComponentInChildren<GardenMoney>(true);
            if(template==null)throw new InvalidOperationException("Native GardenMoney counter unavailable");
            previousMoney=GardenMoney.Instance;
            money=UnityEngine.Object.Instantiate(template,root.transform,false);
            money.gameObject.name="NativeGardenMoney";money.gameObject.SetActive(true);
            var rect=money.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.1f,.08f);
            rect.anchoredPosition=Vector2.zero;rect.localScale=Vector3.one*2;
        }
        private void Bind(string key,Action action,bool enabled)
        {
            scene!.Part(key+"_signtext");scene.Highlight(key,false);
            var go=new GameObject(key+"_Hotspot");go.layer=root!.layer;
            var rect=go.AddComponent<RectTransform>();rect.SetParent(root.transform,false);
            rect.anchorMin=rect.anchorMax=Vector2.zero;rect.pivot=new Vector2(.5f,.5f);
            var image=go.AddComponent<Image>();image.color=Color.clear;image.raycastTarget=enabled;
            var button=go.AddComponent<Button>();button.targetGraphic=image;button.transition=Selectable.Transition.None;
            button.interactable=enabled;button.navigation=new Navigation{mode=Navigation.Mode.None};
            UnityAction callback=action;button.onClick.AddListener(callback);
            if(enabled)
            {
                var trigger=go.AddComponent<EventTrigger>();
                Hover(trigger,EventTriggerType.PointerEnter,()=>scene?.Highlight(key,true));
                Hover(trigger,EventTriggerType.PointerExit,()=>scene?.Highlight(key,false));
            }
            hotspots.Add(key,rect);
        }
        private static void Hover(EventTrigger trigger,EventTriggerType type,Action action)
        {
            var entry=new EventTrigger.Entry();entry.eventID=type;entry.callback=new EventTrigger.TriggerEvent();
            Action<BaseEventData> handler=_=>action();UnityAction<BaseEventData> callback=handler;
            entry.callback.AddListener(callback);trigger.triggers.Add(entry);
        }
        private void Update()
        {
            if(session.Closed || scene==null || rootRect==null)return;
            scene.Resize(Screen.width,Screen.height);display!.texture=scene.Target;
            scene.Tick(Time.unscaledDeltaTime);
            if(Time.unscaledTime>=nextInventoryRefresh)
            {
                nextInventoryRefresh=Time.unscaledTime+.25f;
                magma?.Set(RecipeShop.Owns(FinalPeas.Magma),7000,GameAPP.theMoneyCount>=7000);frost?.Set(RecipeShop.Owns(FinalPeas.Frost),8000,GameAPP.theMoneyCount>=8000);
            }
            foreach(var pair in hotspots)
            {
                var bounds=scene.Part(pair.Key+"_signtext").bounds;
                ShopHotspotLayout.Place(pair.Value,rootRect,scene.Camera,bounds);
            }
        }
        public void Dispose()
        {
            if(!session.Close())return;
            input?.Dispose();input=null;scene?.Dispose();scene=null;
            if(money!=null&&GardenMoney.Instance==money)GardenMoney.Instance=previousMoney;
            if(root!=null){root.SetActive(false);UnityEngine.Object.Destroy(root);root=null;}
            hotspots.Clear();
        }
    }
    public sealed class DaveShopLifetime : MonoBehaviour
    {
        public DaveShopLifetime(IntPtr pointer):base(pointer){}
        internal MainMenu? owner;
        internal Action? close,tick;
        private void LateUpdate(){if(owner==null || !owner.gameObject.activeInHierarchy)close?.Invoke();else tick?.Invoke();}
        private void OnDestroy(){close?.Invoke();close=null;tick=null;}
    }
    public sealed class DaveShopEntryLifetime : MonoBehaviour
    {
        public DaveShopEntryLifetime(IntPtr pointer):base(pointer){}
        internal MainMenu? owner;
        internal Button? button;
        private void LateUpdate()
        {
            if(owner==null || !owner.gameObject.activeInHierarchy)UnityEngine.Object.Destroy(gameObject);
            else if(button!=null)button.interactable=owner.Interactable;
        }
    }
}
