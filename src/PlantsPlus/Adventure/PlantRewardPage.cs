using System;
using System.IO;
using System.Reflection;
using Il2Cpp;
using Il2CppAlmanacData;
using Il2CppTMPro;
using PlantsPlus.Plants;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PlantsPlus.Core.Adventure
{
    // Disposable UI only. No live plant component, save writes or unlock calls.
    internal sealed class PlantRewardPage : IDisposable
    {
        private readonly Action next;
        private GameObject? root, studio;
        private RenderTexture? target;
        private Texture2D? background;
        private TextMeshProUGUI? fontTemplate;
        private bool disposed;

        internal PlantRewardPage(Action next) { this.next=next; }

        internal void Show(PlantType type)
        {
            ReleasePage();
            disposed=false;
            if(GameAPP.canvasUp==null) throw new InvalidOperationException("Upper game canvas unavailable");
            foreach(var text in Resources.FindObjectsOfTypeAll<TextMeshProUGUI>())
                if(text!=null && text.font!=null && text.gameObject.activeInHierarchy) { fontTemplate=text; break; }
            if(fontTemplate==null) throw new InvalidOperationException("Game UI font unavailable");

            root=new GameObject("PlantsPlus_PlantReward");
            root.layer=GameAPP.canvasUp.gameObject.layer;
            var full=root.AddComponent<RectTransform>();
            // A nested camera-space canvas inherits the board's render pass;
            // sortingOrder alone cannot put it above every plant sorting layer.
            full.SetParent(null,false);
            full.anchorMin=Vector2.zero; full.anchorMax=Vector2.one;
            full.offsetMin=Vector2.zero; full.offsetMax=Vector2.zero;
            var canvas=root.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingLayerID=SortingLayer.NameToID("UI");
            canvas.overrideSorting=true; canvas.sortingOrder=32766;
            var screenScale=root.AddComponent<CanvasScaler>();
            screenScale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            screenScale.referenceResolution=new Vector2(800,600);
            screenScale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            root.AddComponent<GraphicRaycaster>();
            var curtain=root.AddComponent<Image>();
            curtain.color=new Color(0.12f,0.055f,0.02f,1f);
            curtain.raycastTarget=true;

            // Preserve the original 800x600 page, including on widescreen displays.
            RectTransform frame=Rect(root.transform,"OriginalRewardFrame",new Vector2(400,300),new Vector2(800,600));
            frame.anchorMin=frame.anchorMax=new Vector2(0.5f,0.5f);
            frame.anchoredPosition=Vector2.zero;
            var fit=frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio=4f/3f;
            // Content coordinates stay at 800x600; scale the entire page rather
            // than individually stretching the original drawing and its text.
            var content=Rect(frame,"Content",new Vector2(400,300),new Vector2(800,600));
            content.anchorMin=content.anchorMax=new Vector2(0.5f,0.5f);
            content.anchoredPosition=Vector2.zero;
            var scaler=content.gameObject.AddComponent<RewardPageScale>();
            scaler.parentRect=frame;
            scaler.Apply();

            var picture=Rect(content,"OriginalBackground",new Vector2(400,300),new Vector2(800,600)).gameObject.AddComponent<RawImage>();
            picture.texture=LoadBackground(); picture.raycastTarget=false;
            var info=Info(type);
            string name=Clean(info?.name??type.ToString());
            string brief=RewardSequence.ShortDescription(info?.info??"");
            if(string.IsNullOrWhiteSpace(brief))
                brief=LocalizationBridge.Select("已解锁，可在选卡时使用。","Unlocked! Available in plant selection.","Débloquée ! Disponible dans la sélection des plantes.");
            Label(content,"Unlocked",LocalizationBridge.Select("你获得了一株新植物！","You got a new plant!","Tu as obtenu une nouvelle plante !"),new Vector2(400,49),new Vector2(510,49),26,Color.white);
            Label(content,"PlantName",name,new Vector2(400,316),new Vector2(285,44),25,new Color(0.25f,0.11f,0.025f));
            Label(content,"Description",brief,new Vector2(400,410),new Vector2(275,104),20,new Color(0.25f,0.11f,0.025f));
            MakePreview(content,type);
            var buttonPrefab=Resources.Load<GameObject>("UI/Prefabs/Sample/Button")??Resources.Load<GameObject>("UI/TheButton");
            if(buttonPrefab==null)throw new InvalidOperationException("Native Continue button asset unavailable");
            var nativeButton=UnityEngine.Object.Instantiate(buttonPrefab,content);
            nativeButton.name="NativeContinue";
            var buttonRect=nativeButton.GetComponent<RectTransform>();
            buttonRect.anchorMin=buttonRect.anchorMax=new Vector2(0,1);
            buttonRect.pivot=new Vector2(.5f,.5f);
            buttonRect.anchoredPosition=new Vector2(400,-540);
            buttonRect.sizeDelta=new Vector2(210,53);buttonRect.localScale=Vector3.one;
            foreach(var child in nativeButton.GetComponentsInChildren<Transform>(true))child.gameObject.layer=root.layer;
            var button=nativeButton.GetComponent<TheButton>()??throw new InvalidOperationException("Native TheButton missing");
            button.theEvent=new UnityEvent();button.theEvent_up=new UnityEvent();button.Interactable=true;
            Action action=()=> { if(!disposed) next(); };
            UnityAction onClick=action;
            button.theEvent_up.AddListener(onClick);
            foreach(var label in nativeButton.GetComponentsInChildren<TextMeshProUGUI>(true))
                label.text=LocalizationBridge.Select("继续","Continue","Continuer");
            nativeButton.SetActive(true);
            Plugin.Logger.LogInfo("[Seed Reward] Showing "+(int)type+" | "+name+" | language="+LocalizationBridge.Current);
        }

        private Texture2D LoadBackground()
        {
            if(background!=null) return background;
            using Stream stream=typeof(PlantRewardPage).Assembly.GetManifestResourceStream("PlantsPlus.Resources.UI.award_screen_back.png")
                ??throw new InvalidOperationException("Original reward background missing");
            using var bytes=new MemoryStream(); stream.CopyTo(bytes);
            background=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!ImageConversion.LoadImage(background,bytes.ToArray(),false)) throw new InvalidOperationException("Original reward image could not decode");
            background.filterMode=FilterMode.Bilinear;
            return background;
        }

        private static PlantInfo? Info(PlantType type)
        {
            if(LocalizationBridge.Current!=PlantsPlusLanguage.Chinese)
                foreach(var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if(assembly.GetName().Name!="PvZ_Fusion_Translator") continue;
                    object? cache=assembly.GetType("PvZ_Fusion_Translator.Patches.GameObjects.AlmanacPlantMenu_Patch")?
                        .GetField("plantInfoDict",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(null);
                    if(ReworkCompatibility.TryReadTranslated<PlantInfo>(cache,(int)type,out var entry)) return entry;
                }
            return AlmanacDataLoader.plantDatas!=null && AlmanacDataLoader.plantDatas.ContainsKey(type)
                ? AlmanacDataLoader.plantDatas[type] : null;
        }

        private static string Clean(string text)=>System.Text.RegularExpressions.Regex.Replace(text,"<[^>]*>","").Trim();

        private static RectTransform Rect(Transform parent,string name,Vector2 center,Vector2 size)
        {
            var go=new GameObject(name);
            go.layer=parent.gameObject.layer;
            var rect=go.AddComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=new Vector2(0,1);
            rect.pivot=new Vector2(0.5f,0.5f);
            rect.anchoredPosition=new Vector2(center.x,-center.y);
            rect.sizeDelta=size;
            return rect;
        }

        private void Label(Transform parent,string objectName,string text,Vector2 center,Vector2 size,float fontSize,Color color)
        {
            var label=Rect(parent,objectName,center,size).gameObject.AddComponent<TextMeshProUGUI>();
            label.font=fontTemplate!.font; label.fontSharedMaterial=fontTemplate.fontSharedMaterial;
            label.text=text; label.fontSize=fontSize; label.color=color;
            label.enableAutoSizing=true; label.fontSizeMin=14; label.fontSizeMax=fontSize;
            label.alignment=TextAlignmentOptions.Center; label.enableWordWrapping=true;
            label.raycastTarget=false;
        }

        private void MakePreview(Transform content,PlantType type)
        {
            var prefabs=GameAPP.resourcesManager.plantPrefabs;
            if(prefabs==null || !prefabs.ContainsKey(type)) throw new InvalidOperationException("Plant model missing: "+type);
            studio=new GameObject("PlantsPlus_RewardPreviewStudio");
            studio.transform.position=new Vector3(10000,10000,0);
            // Card plantPreviews are static thumbnails. Rebuild only the visual
            // hierarchy from the real model, NEVER Instantiate its Plant/scripts:
            // disabling a script alone does not prevent native Awake side effects.
            studio.SetActive(false);
            GameObject model=BuildVisualTree(prefabs[type].transform,studio.transform,true);
            model.transform.localPosition=Vector3.zero;
            model.SetActive(true);
            studio.SetActive(true);
            var renders=model.GetComponentsInChildren<SpriteRenderer>(false);
            Bounds bounds=new Bounds(studio.transform.position,Vector3.one);
            bool first=true;
            foreach(var renderer in renders)
                if(renderer.enabled && renderer.sprite!=null)
                { if(first) { bounds=renderer.bounds; first=false; } else bounds.Encapsulate(renderer.bounds); }
            var cameraObject=new GameObject("PreviewCamera");
            cameraObject.transform.SetParent(studio.transform,false);
            cameraObject.transform.position=bounds.center+new Vector3(0,0,-10);
            var camera=cameraObject.AddComponent<Camera>();
            camera.orthographic=true; camera.orthographicSize=Mathf.Max(bounds.extents.y,bounds.extents.x)*1.15f;
            camera.nearClipPlane=0.01f; camera.farClipPlane=30;
            camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=Color.clear;
            camera.cullingMask=1<<31; camera.allowHDR=false;
            target=new RenderTexture(384,384,24); target.Create(); camera.targetTexture=target;
            var display=Rect(content,"AnimatedPlant",new Vector2(400,204),new Vector2(175,175)).gameObject.AddComponent<RawImage>();
            display.texture=target; display.raycastTarget=false;
        }

        private static GameObject BuildVisualTree(Transform source,Transform parent,bool rootNode=false)
        {
            var visual=new GameObject(source.gameObject.name);
            visual.layer=31;
            visual.transform.SetParent(parent,false);
            visual.transform.localPosition=source.localPosition;
            visual.transform.localRotation=source.localRotation;
            visual.transform.localScale=source.localScale;
            var original=source.GetComponent<SpriteRenderer>();
            if(original!=null)
            {
                var sprite=visual.AddComponent<SpriteRenderer>();
                sprite.sprite=original.sprite; sprite.color=original.color;
                sprite.flipX=original.flipX; sprite.flipY=original.flipY;
                sprite.sortingLayerID=original.sortingLayerID; sprite.sortingOrder=original.sortingOrder;
                sprite.sharedMaterials=original.sharedMaterials;
                sprite.enabled=original.enabled;
            }
            for(int i=0;i<source.childCount;i++) BuildVisualTree(source.GetChild(i),visual.transform);
            var sourceAnimator=source.GetComponent<Animator>();
            if(sourceAnimator!=null && sourceAnimator.runtimeAnimatorController!=null)
            {
                var animator=visual.AddComponent<Animator>();
                animator.avatar=sourceAnimator.avatar;
                animator.runtimeAnimatorController=sourceAnimator.runtimeAnimatorController;
                animator.updateMode=AnimatorUpdateMode.UnscaledTime;
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                animator.applyRootMotion=false;
            }
            visual.SetActive(rootNode || source.gameObject.activeSelf);
            return visual;
        }

        private void ReleasePage()
        {
            if(root!=null) { root.SetActive(false); UnityEngine.Object.Destroy(root); root=null; }
            if(studio!=null) { studio.SetActive(false); UnityEngine.Object.Destroy(studio); studio=null; }
            if(target!=null) { target.Release(); UnityEngine.Object.Destroy(target); target=null; }
        }

        public void Dispose()
        {
            disposed=true; ReleasePage();
            if(background!=null) { UnityEngine.Object.Destroy(background); background=null; }
        }
    }

    public sealed class RewardPageScale : MonoBehaviour
    {
        public RewardPageScale(IntPtr pointer):base(pointer) { }
        internal RectTransform? parentRect;
        internal void Apply()
        {
            if(parentRect==null) return;
            float scale=Mathf.Min(parentRect.rect.width/800f,parentRect.rect.height/600f);
            transform.localScale=Vector3.one*Mathf.Max(0.01f,scale);
        }
        private void LateUpdate() { Apply(); }
    }
}
