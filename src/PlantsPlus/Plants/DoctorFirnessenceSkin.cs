using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PlantsPlus.Core
{
    // Manually publish the same four native skin structures that CustomizeLib's
    // RegisterSkin coroutine uses. The library's generic AddComponent<TBase>
    // path has previously crashed this IL2CPP host, and marking an already
    // published entry false makes that coroutine append a second copy.
    internal static class NativeSkinRegistration
    {
        private static GameObject? holder;

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static GameObject CreateTemplate(GameObject source, string distinctName, Action<GameObject> configure)
        {
            if (holder == null)
            {
                holder = new GameObject("FusionPlus Native Skin Templates");
                holder.SetActive(false);
                Object.DontDestroyOnLoad(holder);
            }
            // activeSelf stays TRUE, but activeInHierarchy is FALSE. Attaching
            // native behaviour therefore does not run Awake on a resource.
            // Instantiate from CreatePlant/Almanac produces an active clone.
            var clone = Object.Instantiate(source, holder.transform, false);
            try
            {
                clone.name = distinctName;
                clone.tag = "Plant";
                configure(clone);
                clone.SetActive(true);
                if (clone.activeInHierarchy)
                    throw new InvalidOperationException("Unsafe active skin template: " + distinctName);
                return clone;
            }
            catch
            {
                Object.Destroy(clone);
                throw;
            }
        }

        internal static GameObject? Stock(PlantType kind)
        {
            var res = GameAPP.resourcesManager;
            if (res == null) return null;
            if (res._plantPrefabs.ContainsKey(kind) && res._plantPrefabs[kind].Count > 0)
                return res._plantPrefabs[kind][0];
            return res.plantPrefabs.ContainsKey(kind) ? res.plantPrefabs[kind] : null;
        }

        internal static Transform Require(Transform root, string path) =>
            root.Find(path) ?? throw new InvalidOperationException("Skin hierarchy missing " + path);

        internal static void CopyNativeFields(Plant target, Plant stock)
        {
            target.plantTag = stock.plantTag;
            target.plantLayer = stock.plantLayer;
            target.zombieLayer = stock.zombieLayer;
            target.bulletLayer = stock.bulletLayer;
            target.potLayer = stock.potLayer;
            target.airLayer = stock.airLayer;
            target.zombieList = new Il2CppSystem.Collections.Generic.List<Zombie>();
            target.anim = target.gameObject.GetComponent<Animator>();
            target.rb = target.gameObject.GetComponent<Rigidbody2D>();
        }

        internal static int Publish(PlantType kind, GameObject prefab, GameObject preview)
        {
            var res = GameAPP.resourcesManager;
            if (res == null || !res.plantPrefabs.ContainsKey(kind) || !res.plantPreviews.ContainsKey(kind))
                return -1;
            // Custom plants do not necessarily have native variant lists yet.
            if (!res._plantPrefabs.ContainsKey(kind))
            {
                var list = new Il2CppSystem.Collections.Generic.List<GameObject>();
                list.Add(res.plantPrefabs[kind]);
                res._plantPrefabs.Add(kind, list);
            }
            if (!res._plantPreviews.ContainsKey(kind))
            {
                var list = new Il2CppSystem.Collections.Generic.List<GameObject>();
                list.Add(res.plantPreviews[kind]);
                res._plantPreviews.Add(kind, list);
            }
            var prefabs = res._plantPrefabs[kind];
            var previews = res._plantPreviews[kind];
            if (prefabs.Count == 0 || prefabs.Count != previews.Count)
                throw new InvalidOperationException("Unpaired native skin lists: " + kind);
            preview.tag = "Preview";
            // Restore a paired entry after a resource reload, not another slot.
            int index = prefabs.IndexOf(prefab);
            int previewIndex = previews.IndexOf(preview);
            if (index < 0 && previewIndex < 0)
            {
                prefabs.Add(prefab);
                previews.Add(preview);
                index = prefabs.Count - 1;
            }
            else if (index < 0 || previewIndex != index)
                throw new InvalidOperationException("Mismatched skin indexes: " + kind);
            if (!CustomCore.CustomPlantsSkin.TryGetValue(kind, out var data))
            {
                data = new List<CustomPlantData>();
                CustomCore.CustomPlantsSkin.Add(kind, data);
            }
            if (!data.Exists(entry => entry.Prefab == prefab))
                data.Add(new CustomPlantData { ID = (int)kind, Prefab = prefab, Preview = preview, PlantData = null, BulletList = null });
            if (!CustomCore.CustomPlantSkinIndex.TryGetValue(kind, out var indexes))
            {
                indexes = new List<int>();
                CustomCore.CustomPlantSkinIndex.Add(kind, indexes);
            }
            if (!indexes.Contains(index)) indexes.Add(index);
            // Observed in CustomizeLib's RegisterSkin.MoveNext: TRUE means
            // published, not selected. Without this guard its routine appends
            // the manually published entries again and scans external skin files.
            CustomCore.CustomPlantsSkinActive[kind] = true;
            if (!res.plantSkinDic.ContainsKey(kind))
            {
                int current = prefabs.IndexOf(res.plantPrefabs[kind]);
                res.plantSkinDic.Add(kind, Math.Max(0, current));
            }
            CustomSkinPersistence.RestorePublished(kind, index, prefab, preview);
            int selected = res.plantSkinDic[kind];
            if (selected >= 0 && selected < prefabs.Count)
            {
                res.plantPrefabs[kind] = prefabs[selected];
                res.plantPreviews[kind] = previews[selected];
            }
            Plugin.Logger.LogInfo("[Skin] " + prefab.name + " paired index=" + index + " selected=" + selected +
                " | prefab/preview=" + prefabs.Count + "/" + previews.Count);
            return index;
        }

        // Copy the real sprite material from the corresponding native renderer.
        // Bundle shaders can be missing in the IL2CPP player; avoid a pink quad.
        internal static void CopySpriteMaterials(GameObject skin, GameObject donor)
        {
            var donorBody = donor.transform.Find("body")?.GetComponent<SpriteRenderer>() ??
                donor.transform.Find("FumeShroom_body")?.GetComponent<SpriteRenderer>();
            foreach (var renderer in skin.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (renderer == null) continue;
                var match = donor.transform.Find(renderer.transform.name)?.GetComponent<SpriteRenderer>();
                if (match == null && renderer.transform.name != "Shadow") match = donorBody;
                if (match == null && renderer.transform.name == "Shadow")
                    match = donor.transform.Find("Shadow")?.GetComponent<SpriteRenderer>();
                if (match?.sharedMaterial != null) renderer.sharedMaterial = match.sharedMaterial;
            }
        }
    }

    internal static class DoctorFirnessenceSkinBootstrap
    {
        internal const string PlantedPrefabName = "DoctorFirnessencePrefab";
        private const string BundleResource = "PlantsPlus.Resources.AssetBundles.doctorfirnessence";
        private static AssetBundle? bundle;
        private static GameObject? source;
        private static GameObject? preview;
        private static GameObject? template;
        internal static Sprite? DropSprite { get; private set; }

        internal static void OnStart()
        {
            if (bundle != null) return;
            try
            {
                bundle = CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(), BundleResource);
                source = bundle?.GetAsset<GameObject>(PlantedPrefabName);
                preview = bundle?.GetAsset<GameObject>("DoctorFirnessencePreview");
                var drop = bundle?.GetAsset<GameObject>("DoctorFirnessenceEssenceDrop");
                DropSprite = drop?.GetComponent<SpriteRenderer>()?.sprite;
                if (source == null || preview?.GetComponent<SpriteRenderer>()?.sprite == null)
                    throw new InvalidOperationException("Doctor prefab or preview missing");
                NativeSkinRegistration.Require(source.transform, "s1/Syringe/LiquidLv1");
                for (int i = 1; i <= 3; i++)
                    NativeSkinRegistration.Require(source.transform, "ice" + i + "/LiquidLv" + (i + 1));
            }
            catch (Exception ex) { Plugin.Logger.LogError("[Skin] Doctor Firnessence asset: " + ex); }
        }

        internal static void OnGameInit()
        {
            if (source == null || preview == null) return;
            try
            {
                var stock = NativeSkinRegistration.Stock(PlantType.UltimateFurnace);
                if (stock == null) return;
                if (template == null)
                {
                    var nativePlant = stock.GetComponent<Plant>();
                    if (nativePlant == null) throw new InvalidOperationException("Native UltimateFurnace unavailable");
                    template = NativeSkinRegistration.CreateTemplate(source, PlantedPrefabName, clone =>
                    {
                        NativePlantRegistration.Attach(clone, (int)PlantType.UltimateFurnace, "UltimateFurnace", null);
                        var native = clone.GetComponent<Plant>();
                        if (native == null) throw new InvalidOperationException("UltimateFurnace component missing");
                        var furnace = new UltimateFurnace(native.Pointer);
                        NativeSkinRegistration.CopyNativeFields(furnace, nativePlant);
                        furnace.es1 = NativeSkinRegistration.Require(clone.transform, "ice1").gameObject;
                        furnace.es2 = NativeSkinRegistration.Require(clone.transform, "ice2").gameObject;
                        furnace.es3 = NativeSkinRegistration.Require(clone.transform, "ice3").gameObject;
                        // Exact native serialized reference, no attack changes.
                        furnace.shoot = furnace.es2.transform;
                        NativeSkinRegistration.CopySpriteMaterials(clone, stock);
                        var oldFire = stock.transform.Find("Fire")?.GetComponent<ParticleSystemRenderer>();
                        var fire = clone.transform.Find("Fire")?.GetComponent<ParticleSystemRenderer>();
                                                if (oldFire?.sharedMaterial != null && fire != null)
                        {
                            fire.sharedMaterial = oldFire.sharedMaterial;
                            // Exported Doctor Fire has the same native animation sheet,
                            // but its sole frame is a null sprite reference. Restore
                            // that frame without changing the authored color or timing.
                            var donor = oldFire.GetComponent<ParticleSystem>();
                            var target = fire.GetComponent<ParticleSystem>();
                            if (donor != null && target != null)
                            {
                                var from = donor.textureSheetAnimation;
                                var to = target.textureSheetAnimation;
                                if (from.spriteCount == to.spriteCount)
                                    for (int i = 0; i < to.spriteCount; i++)
                                    {
                                        var frame = from.GetSprite(i);
                                        if (to.GetSprite(i) == null && frame != null)
                                        {
                                            to.SetSprite(i, frame);
                                            Plugin.Logger.LogInfo("[Doctor Firnessence] Restored Fire particle frame " + frame.name);
                                        }
                                    }
                            }
                        }
                    });
                }
                int index = NativeSkinRegistration.Publish(PlantType.UltimateFurnace, template, preview);
                var resources = GameAPP.resourcesManager;
                if (index >= 0 && resources != null)
                {
                    var originalPreview = resources._plantPreviews[PlantType.UltimateFurnace][0].GetComponent<SpriteRenderer>();
                    if (originalPreview?.sharedMaterial != null) preview.GetComponent<SpriteRenderer>().sharedMaterial = originalPreview.sharedMaterial;
                }
            }
            catch (Exception ex) { Plugin.Logger.LogError("[Skin] Doctor Firnessence native registration: " + ex); }
        }

        internal static bool IsDoctor(UltimateFurnace? plant) => plant != null &&
            plant.gameObject != null && plant.gameObject.name.StartsWith(PlantedPrefabName, StringComparison.Ordinal);

        internal static void RefreshLiquid(UltimateFurnace plant)
        {
            // The native setter owns the three charge markers. Only their
            // child renderers change state, so native essence consumption and
            // production still have exactly the original logic. Native charge count
            // is the original 0-3 value; show only its matching liquid.
            var root = plant.transform;
            int level = Mathf.Clamp(plant.EssenceCount, 0, 3) + 1;
            SetChild(root.Find("s1/Syringe/LiquidLv1"), level == 1);
            for (int i = 1; i <= 3; i++) SetChild(root.Find("ice" + i + "/LiquidLv" + (i + 1)), level == i + 1);
        }

        private static void SetChild(Transform? child, bool active)
        {
            if (child != null && child.gameObject.activeSelf != active) child.gameObject.SetActive(active);
        }

        [ThreadStatic] internal static bool doctorShot;
    }

    [HarmonyPatch(typeof(UltimateFurnace), "OnFixedUpdate")]
    internal static class DoctorFirnessenceChargePatch
    {
        [HarmonyPostfix]
        private static void Postfix(UltimateFurnace __instance)
        {
            if (GameAPP.theGameStatus != GameStatus.InGame || Board.Instance == null ||
                !DoctorFirnessenceSkinBootstrap.IsDoctor(__instance) || !__instance.gameObject.activeInHierarchy) return;
            DoctorFirnessenceSkinBootstrap.RefreshLiquid(__instance);
        }
    }

    [HarmonyPatch(typeof(UltimateFurnace), "DropEssence")]
    internal static class DoctorFirnessenceDropScope
    {
        [HarmonyPrefix]
        private static void Prefix(UltimateFurnace __instance, out bool __state)
        {
            __state = DoctorFirnessenceSkinBootstrap.doctorShot;
            DoctorFirnessenceSkinBootstrap.doctorShot = __state || DoctorFirnessenceSkinBootstrap.IsDoctor(__instance);
        }
        [HarmonyFinalizer]
        private static Exception? Finalizer(Exception? __exception, bool __state)
        { DoctorFirnessenceSkinBootstrap.doctorShot = __state; return __exception; }
    }
    [HarmonyPatch(typeof(UltimateFurnace), "AnimShoot")]
    internal static class DoctorFirnessenceShootScope
    {
        [HarmonyPrefix]
        private static void Prefix(UltimateFurnace __instance, out bool __state)
        {
            __state = DoctorFirnessenceSkinBootstrap.doctorShot;
            DoctorFirnessenceSkinBootstrap.doctorShot = __state || DoctorFirnessenceSkinBootstrap.IsDoctor(__instance);
        }
        [HarmonyFinalizer]
        private static Exception? Finalizer(Exception? __exception, bool __state)
        { DoctorFirnessenceSkinBootstrap.doctorShot = __state; return __exception; }
    }
    [HarmonyPatch(typeof(CreateBullet), nameof(CreateBullet.SetBullet), new[] { typeof(float), typeof(float), typeof(int), typeof(BulletType), typeof(BulletMoveWay), typeof(bool) })]
    internal static class DoctorFirnessenceDropVisualPatch
    {
        private static Sprite? original;
        private static Vector3 originalScale;
        [HarmonyPostfix]
        private static void Postfix(BulletType theBulletType, Bullet __result)
        {
            if (theBulletType != BulletType.Bullet_lunarEssence || __result == null ||
                DoctorFirnessenceSkinBootstrap.DropSprite == null) return;
            var renderer = __result.transform.Find("Sprite")?.GetComponent<SpriteRenderer>();
            if (renderer == null || renderer.sprite == null) return;
            var drop = DoctorFirnessenceSkinBootstrap.DropSprite;
            if (renderer.sprite != drop)
            {
                original = renderer.sprite;
                originalScale = renderer.transform.localScale;
            }
            // Reused pool instance must also be restored for the native skin.
            if (!DoctorFirnessenceSkinBootstrap.doctorShot)
            {
                if (renderer.sprite == drop && original != null)
                { renderer.sprite = original; renderer.transform.localScale = originalScale; }
                return;
            }
            if (original == null) return;
            float ratio = original.bounds.size.y / Mathf.Max(0.001f, drop.bounds.size.y);
            renderer.sprite = drop;
            renderer.transform.localScale = originalScale * ratio;
        }
    }
}




