using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using System;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PlantsPlus.Core
{
    internal static class SlimeShroomSkinBootstrap
    {
        private const string BundleResource = "PlantsPlus.Resources.AssetBundles.slime_shroom";
        internal const string PlantedPrefabName = "SlimeShroomSkinPrefab";
        private static AssetBundle? bundle;
        private static GameObject? source;
        private static GameObject? skinPrefab;
        private static GameObject? skinPreview;
        internal static GameObject? SkinPrefab => skinPrefab;

        internal static void OnStart()
        {
            if (bundle != null) return;
            try
            {
                bundle = CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(), BundleResource);
                source = bundle?.GetAsset<GameObject>("CornFumePrefab");
                skinPreview = bundle?.GetAsset<GameObject>("CornFumePreview");
                if (source == null || skinPreview?.GetComponent<SpriteRenderer>()?.sprite == null)
                    throw new InvalidOperationException("Slime-shroom prefab or preview missing");
                skinPreview.name = "SlimeShroomPreview";
                Plugin.Logger.LogInfo("[Skin] Slime-shroom bundle loaded, native CornFume (1346)");
            }
            catch (Exception ex) { Plugin.Logger.LogError("[Skin] Slime-shroom assets: " + ex); }
        }

        internal static void OnGameInit()
        {
            if (source == null || skinPreview == null) return;
            try
            {
                var stock = NativeSkinRegistration.Stock(PlantType.CornFume);
                if (stock == null) return;
                if (skinPrefab == null)
                {
                    var donor = stock.GetComponent<Plant>();
                    if (donor == null) throw new InvalidOperationException("Native CornFume unavailable");
                    skinPrefab = NativeSkinRegistration.CreateTemplate(source, PlantedPrefabName, clone =>
                    {
                        NativePlantRegistration.Attach(clone, (int)PlantType.CornFume, "CornFume", null);
                        var native = clone.GetComponent<Plant>();
                        if (native == null) throw new InvalidOperationException("Native CornFume missing on skin");
                        var corn = new CornFume(native.Pointer);
                        NativeSkinRegistration.CopyNativeFields(corn, donor);
                        corn.shoot = NativeSkinRegistration.Require(clone.transform, "FumeShroom_head/Shoot");
                        // The supplied skin bundle omitted ButterRelease and its
                        // ButterBud child. Native CornFume expects that exact
                        // transform on click and shooting. Preserve the stock
                        // indicator and bind the actual child on the skin clone.
                        var originalRelease = NativeSkinRegistration.Require(stock.transform, "ButterRelease");
                        var release = Object.Instantiate(originalRelease.gameObject, clone.transform, false);
                        release.name = "ButterRelease";
                        corn.butterRelease = release.transform;
                        NativeSkinRegistration.CopySpriteMaterials(clone, stock);
                    });
                }
                int index = NativeSkinRegistration.Publish(PlantType.CornFume, skinPrefab, skinPreview);
                if (index >= 0)
                {
                    var stockPreview = GameAPP.resourcesManager._plantPreviews[PlantType.CornFume][0].GetComponent<SpriteRenderer>();
                    if (stockPreview?.sharedMaterial != null) skinPreview.GetComponent<SpriteRenderer>().sharedMaterial = stockPreview.sharedMaterial;
                }
            }
            catch (Exception ex) { Plugin.Logger.LogError("[Skin] Slime-shroom native registration: " + ex); }
        }
    }

    // This also repairs the selector on other registered native variants, but
    // never on unpaired lists. No SetPlant redirection to the stock visual is
    // needed now that native clones are active and all references are bound.
    [HarmonyPatch(typeof(AlmanacPlantWindow), "SetPlant")]
    internal static class AlmanacNativeSkinButtonPatch
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(AlmanacPlantWindow __instance, PlantType thePlantType)
        {
            var resources = GameAPP.resourcesManager;
            if (__instance == null || __instance.skinButton == null || resources == null ||
                !resources._plantPrefabs.ContainsKey(thePlantType) || !resources._plantPreviews.ContainsKey(thePlantType) ||
                resources._plantPrefabs[thePlantType].Count < 2 ||
                resources._plantPrefabs[thePlantType].Count != resources._plantPreviews[thePlantType].Count) return;
            if (!resources.plantSkinDic.ContainsKey(thePlantType))
            {
                int selected = resources.plantPrefabs.ContainsKey(thePlantType)
                    ? resources._plantPrefabs[thePlantType].IndexOf(resources.plantPrefabs[thePlantType]) : 0;
                resources.plantSkinDic.Add(thePlantType, Math.Max(0, selected));
            }
            if (!__instance.skinButton.activeSelf) __instance.skinButton.SetActive(true);
        }
    }
}
