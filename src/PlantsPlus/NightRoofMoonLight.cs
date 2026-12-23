using System.Runtime.CompilerServices;
using System;
using Il2Cpp;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlantsPlus.Core
{
    // Lunar.Awake writes Lunar.Instance; Lunar.Update heals/summons. Never clone
    // that root. Only its verified, script-free visual children are instantiated.
    internal sealed class NightRoofMoonLight : IDisposable
    {
        private readonly Board board;
        private readonly NightRoofLightState<GameObject> state;
        private float nextRetry;
        private bool warned;

        internal NightRoofMoonLight(Board board)
        {
            this.board = board;
            state = new NightRoofLightState<GameObject>(Create, Release);
        }

        internal void SetState(float elapsed, bool blood) =>
            state.SetState(NightRoofLightState<GameObject>.Resolve(elapsed, blood));

        internal void SetState(MoonLightKind kind) => state.SetState(kind);

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private GameObject? Create(MoonLightKind kind)
        {
            if (Time.unscaledTime < nextRetry) return null;
            nextRetry = Time.unscaledTime + 2f;
            GameObject? root = null;
            try
            {
                // A summoned Moon Bloom should show the same native Lunar halo as
                // the natural moon: retain its real particle gradient, materials and
                // sprite rather than drawing a synthetic Award/Glow impostor.
                string name = kind == MoonLightKind.Blood ? "RedLunar" : "Lunar";
                // Native 4.2 ships these under Resources/items, not particlePrefabs.
                // Load the asset only; clone the two script-free children below.
                string resourcePath = kind == MoonLightKind.Blood ? "items/redlunar" : "items/lunar";
                var prefab = UnityEngine.Resources.Load<GameObject>(resourcePath);
                if (prefab == null || prefab.name != name)
                    return Missing(resourcePath);
                if (Mouse.Instance == null || board == null)
                    return Missing(name + " board coordinates");

                Transform particles = prefab.transform.Find("lunar");
                Transform glow = prefab.transform.Find("SolarStar");
                if (particles == null || glow == null ||
                    particles.GetComponent<ParticleSystem>() == null ||
                    glow.GetComponent<SpriteRenderer>() == null ||
                    particles.GetComponentsInChildren<MonoBehaviour>(true).Length != 0 ||
                    glow.GetComponentsInChildren<MonoBehaviour>(true).Length != 0)
                    return Missing(name + " lighting graph");

                root = new GameObject("PlantsPlus_NightRoof_" + name + "Light");
                root.SetActive(false);
                root.transform.SetParent(board.transform, false);
                // Same board-coordinate anchoring as native Lunar.Awake, without
                // executing that controller or changing the native singleton.
                root.transform.position = new Vector3(
                    Mouse.Instance.GetBoxXFromColumn(board.columnNum) + 1f,
                    Mouse.Instance.GetBoxYFromRow(0) + 1f, 0f);
                var sourceSorting = prefab.GetComponent<SortingGroup>();
                if (sourceSorting != null)
                {
                    var sorting = root.AddComponent<SortingGroup>();
                    sorting.sortingLayerID = sourceSorting.sortingLayerID;
                    sorting.sortingOrder = sourceSorting.sortingOrder;
                }
                CloneVisual(particles, root.transform);
                CloneVisual(glow, root.transform);
                root.SetActive(true);
                foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
                    system.Play();
                warned = false;
                Plugin.Logger.LogInfo("[Night Roof Moon] Native lighting = " + name + " (visual children only)");
                return root;
            }
            catch (Exception error)
            {
                if (root != null) Release(root);
                return Missing(error.Message);
            }
        }

        private static void CloneVisual(Transform source, Transform parent)
        {
            var clone = UnityEngine.Object.Instantiate(source.gameObject, parent, false);
            clone.transform.localPosition = source.localPosition;
            clone.transform.localRotation = source.localRotation;
            clone.transform.localScale = source.localScale;
            clone.SetActive(true);
        }

        private GameObject? Missing(string detail)
        {
            if (!warned)
                Plugin.Logger.LogWarning("[Night Roof Moon] Native lighting unavailable; retrying: " + detail);
            warned = true;
            return null;
        }

        private static void Release(GameObject effect)
        {
            if (effect == null) return;
            effect.SetActive(false);
            UnityEngine.Object.Destroy(effect);
        }
        public void Dispose() => state.Dispose();
    }
}
