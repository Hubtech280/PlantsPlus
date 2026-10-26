using System;
using System.IO;
using System.Reflection;
using CustomizeLib.MelonLoader;
using Il2Cpp;
using UnityEngine;
using UnityEngine.Events;

namespace PlantsPlus.Core.Shop
{
    internal static class DaveShopMenu
    {
        private static GameObject? prefab;
        private static Sprite? zipper;
        private static RuntimeAnimatorController? controller;
        private static AnimationClip? opening;
        private static GameObject? entryObject;
        private static MainMenu? entryOwner;
        private static DaveShopPage? page;
        private static bool failed;

        private static Sprite LoadZipper()
        {
            if(zipper!=null)return zipper;
            using var stream=typeof(DaveShopMenu).Assembly.GetManifestResourceStream("PlantsPlus.Resources.UI.shop_zipper.png")
                ??throw new InvalidOperationException("Authored shop zipper resource missing");
            using var bytes=new MemoryStream();stream.CopyTo(bytes);
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                // Keep CPU data: Image's alpha hit-test samples the PNG alpha.
                if(!ImageConversion.LoadImage(texture,bytes.ToArray(),false))throw new InvalidOperationException("Shop zipper could not decode");
                texture.name="PlantsPlus_AuthoredShopZipper";texture.filterMode=FilterMode.Bilinear;
                zipper=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100);
                return zipper;
            }
            catch{UnityEngine.Object.Destroy(texture);throw;}
        }
        internal static void Ensure(MainMenu menu)
        {
            if(failed || (entryObject!=null && entryOwner==menu))return;
            if(entryObject!=null)UnityEngine.Object.Destroy(entryObject);
            GameObject? entry=null;
            try
            {
                if(prefab==null)
                {
                    var bundle=CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(),"PlantsPlus.Resources.AssetBundles.dave_shop_menu");
                    prefab=bundle?.GetAsset<GameObject>("Dave_shop");
                    controller=bundle?.GetAsset<RuntimeAnimatorController>("Dave_shop");
                    opening=bundle?.GetAsset<AnimationClip>("opening");
                    if(prefab==null)throw new InvalidOperationException("Authored Dave_shop prefab missing");
                }
                var anchor=ShopEntryArtwork.FindAnchor(menu.transform);
                if(anchor==null)throw new InvalidOperationException("Native MainMenu Grave/LowerButtons anchor missing");
                var button=ShopEntryArtwork.Build(anchor,LoadZipper());entry=button.gameObject;
                entryObject=entry;entryOwner=menu;
                var lifetime=entry.AddComponent<DaveShopEntryLifetime>();lifetime.owner=menu;lifetime.button=button;
                button.interactable=menu.Interactable;
                Action open=()=>
                {
                    if(menu==null || !menu.gameObject.activeInHierarchy || !menu.Interactable)return;
                    try {page?.Dispose();page=new DaveShopPage(prefab,controller!,opening!,menu);}
                    catch(Exception error){Plugin.Logger.LogError("[Dave Shop] Open failed safely: "+error);}
                };
                UnityAction callback=open;button.onClick.AddListener(callback);entry.SetActive(true);
                Plugin.Logger.LogInfo("[Dave Shop] Zipper attached to animated Grave/LowerButtons at stone foot; authored scene ready.");
            }
            catch(Exception error)
            {
                if(entry!=null)UnityEngine.Object.Destroy(entry);
                failed=true;Plugin.Logger.LogError("[Dave Shop] Entry unavailable; native menu retained: "+error);
            }
        }
    }
}
