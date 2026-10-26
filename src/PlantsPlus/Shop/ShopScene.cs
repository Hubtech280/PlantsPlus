using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlantsPlus.Core.Shop
{
    // Render the actual authored hierarchy. Animation remains on its original
    // Transform paths; no conversion to disconnected UI sprite copies.
    internal sealed class ShopScene : IDisposable
    {
        internal GameObject Model { get; private set; } = null!;
        internal Camera Camera { get; private set; } = null!;
        internal RenderTexture? Target { get; private set; }
        private readonly Dictionary<string,SpriteRenderer> parts=new Dictionary<string,SpriteRenderer>();
        private SpriteRenderer background=null!;
        private Animator animator=null!;
        private Bounds originalBackground;
        private Vector3 backgroundScale;
        private float elapsed, duration;
        private int width,height;
        private bool disposed;

        internal ShopScene(GameObject prefab,RuntimeAnimatorController controller,AnimationClip opening)
        {
            try
            {
                if(prefab==null || controller==null || opening==null || opening.length<=0)
                    throw new InvalidOperationException("Authored shop scene/animation unavailable");
                Model=UnityEngine.Object.Instantiate(prefab);
                Model.name="PlantsPlus_AuthoredShopScene";
                Model.transform.position=new Vector3(12000,12000,0);
                foreach(var transform in Model.GetComponentsInChildren<Transform>(true))transform.gameObject.layer=31;
                foreach(var renderer in Model.GetComponentsInChildren<SpriteRenderer>(true))parts[renderer.name]=renderer;
                background=Part("Bg");originalBackground=background.bounds;backgroundScale=background.transform.localScale;
                background.sortingOrder=-1000;
                foreach(var renderer in parts.Values)renderer.sortingLayerID=background.sortingLayerID;
                foreach(string key in new[]{"Menu","Prev","Next"})
                {
                    var label=Part(key+"_signtext");var highlight=Part(key+"_highlight");
                    // MENU's supplied text and hover both have order zero.
                    // Resolve only that local overlap; preserve higher authored
                    // orders on PREV/NEXT and every unrelated renderer.
                    highlight.sortingOrder=Math.Max(highlight.sortingOrder,label.sortingOrder+1);
                    highlight.gameObject.SetActive(false);
                }
                animator=Model.GetComponent<Animator>()??Model.AddComponent<Animator>();
                animator.runtimeAnimatorController=controller;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                animator.updateMode=AnimatorUpdateMode.UnscaledTime;animator.applyRootMotion=false;animator.speed=0;
                duration=opening.length;
                animator.Play("Base Layer."+opening.name,0,0);animator.Update(0);
                var cameraObject=new GameObject("PlantsPlus_ShopCamera");
                cameraObject.transform.SetParent(Model.transform,false);
                Camera=cameraObject.AddComponent<Camera>();Camera.orthographic=true;
                Camera.transform.position=originalBackground.center+new Vector3(0,0,-20);
                Camera.nearClipPlane=.01f;Camera.farClipPlane=30;
                Camera.cullingMask=1<<31;Camera.allowHDR=false;Camera.allowMSAA=false;
                Camera.clearFlags=CameraClearFlags.SolidColor;Camera.backgroundColor=Color.black;
            }
            catch{Dispose();throw;}
        }
        internal SpriteRenderer Part(string name)=>parts.TryGetValue(name,out var part) && part!=null
            ? part : throw new InvalidOperationException("Authored shop part missing: "+name);
        internal void Resize(int pixelWidth,int pixelHeight)
        {
            if(disposed)return;
            pixelWidth=Math.Max(1,pixelWidth);pixelHeight=Math.Max(1,pixelHeight);
            if(width==pixelWidth && height==pixelHeight)return;
            width=pixelWidth;height=pixelHeight;
            float aspect=originalBackground.size.x/originalBackground.size.y;
            Camera.aspect=aspect;
            Camera.orthographicSize=originalBackground.extents.y+.05f;
            float viewHeight=Camera.orthographicSize*2,viewWidth=viewHeight*aspect;
            // Keep authored coordinates and projection. The full-screen display
            // scales the complete composition together, so painted background
            // signs and separate labels stay aligned at other screen ratios.
            background.transform.localScale=new Vector3(backgroundScale.x*viewWidth/originalBackground.size.x,
                backgroundScale.y*viewHeight/originalBackground.size.y,backgroundScale.z);
            background.transform.position+=originalBackground.center-background.bounds.center;
            var old=Target;
            Target=new RenderTexture(width,height,24);Target.Create();Camera.targetTexture=Target;
            if(old!=null){old.Release();UnityEngine.Object.Destroy(old);}
        }
        internal void Tick(float unscaledDelta)
        {
            if(disposed || elapsed>=duration)return;
            elapsed=Mathf.Min(duration,elapsed+Mathf.Max(0,unscaledDelta));
            // The supplied clip loops. Sample its authored state explicitly so
            // reopening plays once and its final pose remains after entering.
            animator.Play("Base Layer.opening",0,Mathf.Min(.99999f,elapsed/duration));
            animator.Update(0);animator.speed=0;
        }
        internal void Highlight(string name,bool visible)
        {
            if(!disposed)Part(name+"_highlight").gameObject.SetActive(visible);
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;
            if(Camera!=null)Camera.targetTexture=null;
            if(Target!=null){Target.Release();UnityEngine.Object.Destroy(Target);Target=null;}
            if(Model!=null){Model.SetActive(false);UnityEngine.Object.Destroy(Model);}
            parts.Clear();
        }
    }
}
