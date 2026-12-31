using System;
using System.Reflection;
using CustomizeLib.MelonLoader;
using Il2Cpp;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PlantsPlus.Core
{
    internal static class BelltronionSkinBootstrap
    {
        private const string BundleResource = "PlantsPlus.Resources.AssetBundles.belltronion";
        private const string PrefabName = "BelltronionPrefab";
        private static AssetBundle? bundle;
        private static GameObject? artwork;
        private static GameObject? preview;
        private static GameObject? template;

        private static readonly string[] NativeRenderers =
        {
            "body", "body/body2", "body/C1", "body/Ball0", "body/Ball1",
            "body/eyebrow1", "body/eyebrow2", "body/blink1", "body/blink2", "Shadow"
        };

        private static readonly (string Parent, string Name)[] Decorations =
        {
            ("body/body2", "BellLeft"), ("body/body2", "BellRight"),
            ("body/body2", "SnowTipL"), ("body/body2", "SnowTipR"),
            ("", "SnowGround")
        };

        internal static void OnStart()
        {
            if (bundle != null) return;
            try
            {
                bundle = CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(), BundleResource);
                artwork = bundle?.GetAsset<GameObject>(PrefabName);
                preview = bundle?.GetAsset<GameObject>("BelltronionPreview");
                if (artwork == null || preview?.GetComponent<SpriteRenderer>()?.sprite == null)
                    throw new InvalidOperationException("Belltronion artwork or preview missing");

                foreach (var piece in Decorations)
                {
                    var path = string.IsNullOrEmpty(piece.Parent) ? piece.Name : piece.Parent + "/" + piece.Name;
                    if (NativeSkinRegistration.Require(artwork.transform, path).GetComponent<SpriteRenderer>()?.sprite == null)
                        throw new InvalidOperationException("Missing Belltronion sprite: " + path);
                }
                Plugin.Logger.LogInfo("[Skin] Belltronion bundle loaded");
            }
            catch (Exception ex)
            {
                artwork = null;
                preview = null;
                Plugin.Logger.LogError("[Skin] Belltronion assets: " + ex);
            }
        }

        internal static void OnGameInit()
        {
            if (artwork == null || preview == null) return;
            try
            {
                var stock = NativeSkinRegistration.Stock(PlantType.ElectricOnion);
                if (stock == null) return;
                if (template == null)
                {
                    // This is a visual-only skin. Clone the actual native plant,
                    // retaining Prismflower, its serialized ray/prefab references,
                    // animation state machine, collider and all gameplay fields.
                    if (stock.GetComponent<Prismflower>() == null)
                        throw new InvalidOperationException("Native Electronion Prismflower missing");

                    var authored = artwork;
                    template = NativeSkinRegistration.CreateTemplate(stock, PrefabName, clone =>
                    {
                        var body = NativeSkinRegistration.Require(clone.transform, "body").GetComponent<SpriteRenderer>();
                        if (body == null) throw new InvalidOperationException("Native Electronion renderer missing");

                        // The exported base artwork is unchanged from the native
                        // rig. Only use its rendering order to layer the bells and
                        // snow around the genuine animated sprites and shadow.
                        foreach (var path in NativeRenderers)
                        {
                            var native = NativeSkinRegistration.Require(clone.transform, path).GetComponent<SpriteRenderer>();
                            var visual = NativeSkinRegistration.Require(authored.transform, path).GetComponent<SpriteRenderer>();
                            if (native == null || visual == null)
                                throw new InvalidOperationException("Missing native or authored renderer: " + path);
                            native.sortingOrder = visual.sortingOrder;
                        }
                        foreach (var piece in Decorations)
                        {
                            var from = string.IsNullOrEmpty(piece.Parent) ? authored.transform
                                : NativeSkinRegistration.Require(authored.transform, piece.Parent);
                            var to = string.IsNullOrEmpty(piece.Parent) ? clone.transform
                                : NativeSkinRegistration.Require(clone.transform, piece.Parent);
                            var source = NativeSkinRegistration.Require(from, piece.Name);
                            var added = Object.Instantiate(source.gameObject, to, false);
                            added.name = source.name;
                            added.transform.localPosition = source.localPosition;
                            added.transform.localRotation = source.localRotation;
                            added.transform.localScale = source.localScale;
                            var renderer = added.GetComponent<SpriteRenderer>();
                            if (renderer == null || renderer.sprite == null)
                                throw new InvalidOperationException("Missing cloned decoration: " + piece.Name);
                            renderer.sharedMaterial = body.sharedMaterial;
                            renderer.sortingLayerID = body.sortingLayerID;
                            added.layer = body.gameObject.layer;
                        }
                    });
                }
                int index = NativeSkinRegistration.Publish(PlantType.ElectricOnion, template, preview);
                if (index >= 0)
                {
                    var original = GameAPP.resourcesManager._plantPreviews[PlantType.ElectricOnion][0].GetComponent<SpriteRenderer>();
                    if (original?.sharedMaterial != null) preview.GetComponent<SpriteRenderer>().sharedMaterial = original.sharedMaterial;
                }
            }
            catch (Exception ex) { Plugin.Logger.LogError("[Skin] Belltronion registration: " + ex); }
        }
    }
}
