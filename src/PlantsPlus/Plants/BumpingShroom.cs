using System;
using System.Collections.Generic;
using System.Reflection;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace PlantsPlus.Core
{
    internal static class BumpingShroomBootstrap
    {
        private static bool registered;
        private static bool nativeMixTreeLogged;
        private static bool almanacIngredientLinksLogged;
        private static AlmanacSlot? lobAlmanacSlot;
        private static AlmanacSlot? bounceAlmanacSlot;

        private sealed class AlmanacSlot
        {
            internal Transform Parent = null!;
            internal Vector2 AnchorMin;
            internal Vector2 AnchorMax;
            internal Vector2 Pivot;
            internal Vector2 SizeDelta;
            internal Vector2 AnchoredPosition;
            internal Vector3 LocalScale;
            internal Quaternion LocalRotation;
            internal int SiblingIndex;
        }

        internal static void OnStart()
        {
            if (registered)
                return;

            try
            {
                AssetBundle? bundle = CustomCore.GetAssetBundle(
                    Assembly.GetExecutingAssembly(),
                    "PlantsPlus.Resources.AssetBundles.bumping_shroom"
                );
                GameObject? prefab = bundle?.GetAsset<GameObject>("CaltropPrefab");
                GameObject? preview = bundle?.GetAsset<GameObject>("CaltropPreview");

                if (bundle == null || prefab == null || preview == null)
                    throw new InvalidOperationException(
                        "Bumping-shroom prefab or preview missing."
                    );

                prefab.transform.localPosition = Vector3.zero;
                V11PlantsBootstrap.IsolateAnimationClips(
                    bundle,
                    prefab,
                    "Bumping-shroom",
                    "idle",
                    "attack",
                    "rest",
                    "rest-idle",
                    "wake-up"
                );

                CustomCore.RegisterCustomPlant<Caltrop, Plants.BumpingShroom>(
                    Plants.BumpingShroom.ID,
                    prefab,
                    preview,
                    new List<(int, int)>
                    {
                        (
                            Plants.LobShroom.ID,
                            Plants.BounceShroom.ID
                        ),
                        (
                            Plants.BounceShroom.ID,
                            Plants.LobShroom.ID
                        )
                    },
                    0f,
                    0f,
                    20,
                    600,
                    15f,
                    75
                );

                InstallTypeFlags();
                AlmanacEntry entry = AlmanacContent.BumpingShroom;
                CustomCore.AddPlantAlmanacStrings(
                    (PlantType)Plants.BumpingShroom.ID,
                    entry.Name,
                    entry.Info,
                    entry.Introduce,
                    75
                );

                registered = true;
                Plugin.Logger.LogInfo(
                    "[Bumping-shroom] Registered | ID=6036 | " +
                    "Recipe=3 Lob-shrooms + Bounce-shroom | " +
                    "Bounce then 3 spores"
                );
            }
            catch (Exception exception)
            {
                Plugin.Logger.LogError(
                    "[Bumping-shroom] Registration failed: " + exception
                );
            }
        }

        internal static void OnGameInit()
        {
            InstallTypeFlags();
            AlmanacCompatibility.RefreshLoadedData();
        }

        internal static void EnsureNativeFusionRecipe()
        {
            try
            {
                PlantType lob = (PlantType)Plants.LobShroom.ID;
                PlantType bounce = (PlantType)Plants.BounceShroom.ID;
                PlantType bumping = (PlantType)Plants.BumpingShroom.ID;
                PlantType existing;

                if (!MixData.TryGetMix(
                        lob,
                        bounce,
                        out existing,
                        true
                    ) || existing != bumping)
                {
                    MixData.AddOrderedRecipe(lob, bounce, bumping);
                }

                Plugin.Logger.LogInfo(
                    "[Bumping-shroom] Native fusion ancestry installed " +
                    "| Lob-shroom + Bounce-shroom -> Bumping-shroom"
                );
            }
            catch (Exception exception)
            {
                Plugin.Logger.LogWarning(
                    "[Bumping-shroom] Native fusion ancestry repair " +
                    "failed safely: " + exception.Message
                );
            }
        }

        internal static void EnsureNativeMixTreeRecipe()
        {
            try
            {
                if (!PlantMixTreeManager.IsInitialized)
                    return;

                PlantType lob = (PlantType)Plants.LobShroom.ID;
                PlantType bounce = (PlantType)Plants.BounceShroom.ID;
                PlantType bumping = (PlantType)Plants.BumpingShroom.ID;
                var trees = PlantMixTreeManager.PlantMixTrees;
                var parentsByChild = PlantMixTreeManager.ChildToParents;

                if (trees == null || parentsByChild == null)
                    return;

                PlantMixTreeNode lobNode;
                if (!trees.TryGetValue(lob, out lobNode))
                {
                    lobNode = new PlantMixTreeNode(lob);
                    trees.Add(lob, lobNode);
                }

                PlantMixTreeNode bounceNode;
                if (!trees.TryGetValue(bounce, out bounceNode))
                {
                    bounceNode = new PlantMixTreeNode(bounce);
                    trees.Add(bounce, bounceNode);
                }

                PlantMixTreeNode bumpingNode;
                if (!trees.TryGetValue(bumping, out bumpingNode))
                {
                    bumpingNode = new PlantMixTreeNode(bumping);
                    trees.Add(bumping, bumpingNode);
                }

                lobNode.Recipes[bounce] = bumping;
                bounceNode.Recipes[lob] = bumping;
                AddNodeOnce(lobNode.DirectChildren, bumpingNode);
                AddNodeOnce(bounceNode.DirectChildren, bumpingNode);
                AddNodeOnce(lobNode.AllDescendants, bumpingNode);
                AddNodeOnce(bounceNode.AllDescendants, bumpingNode);

                Il2CppSystem.Collections.Generic.List<
                    PlantMixTreeManager.MixParentInfo> parents;
                if (!parentsByChild.TryGetValue(bumping, out parents))
                {
                    parents = new Il2CppSystem.Collections.Generic.List<
                        PlantMixTreeManager.MixParentInfo>();
                    parentsByChild.Add(bumping, parents);
                }

                bool found = false;
                for (int index = 0; index < parents.Count; index++)
                {
                    PlantMixTreeManager.MixParentInfo parent = parents[index];
                    bool sameOrder =
                        parent.ParentA == lob && parent.ParentB == bounce;
                    bool reverseOrder =
                        parent.ParentA == bounce && parent.ParentB == lob;
                    if (parent.Result == bumping &&
                        (sameOrder || reverseOrder))
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    parents.Add(new PlantMixTreeManager.MixParentInfo(
                        lob,
                        bounce,
                        bumping
                    ));
                }

                if (!nativeMixTreeLogged)
                {
                    nativeMixTreeLogged = true;
                    Plugin.Logger.LogInfo(
                        "[Bumping-shroom] Native fusion tree installed " +
                        "| Lob-shroom x3 + Bounce-shroom -> Bumping-shroom"
                    );
                }
            }
            catch (Exception exception)
            {
                Plugin.Logger.LogWarning(
                    "[Bumping-shroom] Native fusion tree repair " +
                    "failed safely: " + exception.Message
                );
            }
        }

        private static void AddNodeOnce(
            Il2CppSystem.Collections.Generic.List<PlantMixTreeNode> nodes,
            PlantMixTreeNode node)
        {
            if (nodes == null || node == null)
                return;

            for (int index = 0; index < nodes.Count; index++)
            {
                if (nodes[index] != null &&
                    nodes[index].PlantType == node.PlantType)
                {
                    return;
                }
            }

            nodes.Add(node);
        }

        internal static void CaptureAlmanacIngredientSlots(AlmanacCardUI card)
        {
            if (card == null)
                return;

            try
            {
                AlmanacPlantMenu? menu =
                    card.menu?.TryCast<AlmanacPlantMenu>();
                if (menu == null)
                    return;

                ResetAlmanacCardPosition(FindAlmanacCard(
                    menu,
                    (PlantType)Plants.BumpingShroom.ID,
                    false
                ));
                lobAlmanacSlot = CaptureAlmanacSlot(
                    FindAlmanacCard(
                        menu,
                        (PlantType)Plants.LobShroom.ID,
                        true
                    )
                );
                bounceAlmanacSlot = CaptureAlmanacSlot(
                    FindAlmanacCard(
                        menu,
                        (PlantType)Plants.BounceShroom.ID,
                        true
                    )
                );
            }
            catch { }
        }

        internal static void HandleAlmanacIngredientClick(
            AlmanacCardUI card)
        {
            if (card == null)
                return;

            try
            {
                AlmanacPlantMenu? menu =
                    card.menu?.TryCast<AlmanacPlantMenu>();
                if (menu == null)
                    return;

                int clicked = (int)card.PlantType;
                bool isLob = clicked == Plants.LobShroom.ID;
                bool isBounce = clicked == Plants.BounceShroom.ID;
                if (!isLob && !isBounce)
                    return;

                Canvas.ForceUpdateCanvases();
                AlmanacSlot? targetSlot =
                    isLob ? bounceAlmanacSlot : lobAlmanacSlot;
                AlmanacCardUI? bumpingCard = FindAlmanacCard(
                    menu,
                    (PlantType)Plants.BumpingShroom.ID,
                    true
                );
                PlaceAlmanacResult(bumpingCard, targetSlot);

                Canvas.ForceUpdateCanvases();

                if (!almanacIngredientLinksLogged)
                {
                    almanacIngredientLinksLogged = true;
                    Plugin.Logger.LogInfo(
                        "[Bumping-shroom] Card moved onto the opposite " +
                        "Lob/Bounce ingredient slot only | Visible = " +
                        (bumpingCard != null &&
                         bumpingCard.gameObject.activeInHierarchy)
                    );
                }
            }
            catch (Exception exception)
            {
                Plugin.Logger.LogWarning(
                    "[Bumping-shroom] Almanac result display failed " +
                    "safely: " + exception.Message
                );
            }
        }

        private static AlmanacCardUI? FindAlmanacCard(
            AlmanacPlantMenu menu,
            PlantType type,
            bool preferActive = false)
        {
            if (menu.cards == null)
                return null;

            AlmanacCardUI? fallback = null;

            for (int index = 0; index < menu.cards.Count; index++)
            {
                AlmanacCardUI candidate = menu.cards[index];
                if (candidate == null || candidate.PlantType != type)
                    continue;
                fallback ??= candidate;
                if (!preferActive || candidate.gameObject.activeInHierarchy)
                    return candidate;
            }

            // Adventure filters can remove the opposite ingredient from the
            // menu list before the pointer-down postfix runs. It still exists
            // as an inactive Almanac card, so recover it from loaded objects.
            AlmanacCardUI[] loadedCards =
                Resources.FindObjectsOfTypeAll<AlmanacCardUI>();
            for (int index = 0; index < loadedCards.Length; index++)
            {
                AlmanacCardUI candidate = loadedCards[index];
                if (candidate == null || candidate.PlantType != type)
                    continue;

                AlmanacPlantMenu? candidateMenu =
                    candidate.menu?.TryCast<AlmanacPlantMenu>();
                if (candidateMenu != menu)
                    continue;

                fallback ??= candidate;
                if (!preferActive || candidate.gameObject.activeInHierarchy)
                    return candidate;
            }

            return fallback;
        }

        private static AlmanacSlot? CaptureAlmanacSlot(
            AlmanacCardUI? card)
        {
            if (card?.transform is not RectTransform rect)
                return null;

            return new AlmanacSlot
            {
                Parent = rect.parent,
                AnchorMin = rect.anchorMin,
                AnchorMax = rect.anchorMax,
                Pivot = rect.pivot,
                SizeDelta = rect.sizeDelta,
                AnchoredPosition = rect.anchoredPosition,
                LocalScale = rect.localScale,
                LocalRotation = rect.localRotation,
                SiblingIndex = rect.GetSiblingIndex()
            };
        }

        private static void PlaceAlmanacResult(
            AlmanacCardUI? card,
            AlmanacSlot? slot)
        {
            if (card == null || slot == null ||
                card.transform is not RectTransform rect)
            {
                return;
            }

            if (rect.parent != slot.Parent)
                rect.SetParent(slot.Parent, false);

            LayoutElement? layout = card.GetComponent<LayoutElement>();
            if (layout == null)
                layout = card.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;

            rect.anchorMin = slot.AnchorMin;
            rect.anchorMax = slot.AnchorMax;
            rect.pivot = slot.Pivot;
            rect.sizeDelta = slot.SizeDelta;
            rect.localScale = slot.LocalScale;
            rect.localRotation = slot.LocalRotation;
            rect.anchoredPosition = slot.AnchoredPosition;
            rect.SetSiblingIndex(Math.Min(
                slot.SiblingIndex,
                Math.Max(0, slot.Parent.childCount - 1)
            ));

            card.gameObject.SetActive(true);
            card.UnHide();
            if (card.image != null)
                card.image.enabled = true;
            if (card.background != null)
                card.background.enabled = true;
            if (card.cost != null)
                card.cost.enabled = true;
            if (card.shadowMask != null)
                card.shadowMask.enabled = false;

            // UnHide/layout changes can touch the RectTransform. Reapply the
            // captured native ingredient slot last so the result cannot be
            // pushed outside the filtered fusion view.
            rect.anchoredPosition = slot.AnchoredPosition;
        }

        private static void ResetAlmanacCardPosition(AlmanacCardUI? card)
        {
            if (card == null)
                return;

            LayoutElement? layout = card.GetComponent<LayoutElement>();
            if (layout == null || !layout.ignoreLayout)
                return;

            layout.ignoreLayout = false;
            if (card.transform.parent is RectTransform parent)
                LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
        }

        private static void InstallTypeFlags()
        {
            PlantType type = (PlantType)Plants.BumpingShroom.ID;
            if (CustomCore.TypeMgrExtra.IsCaltrop != null &&
                !CustomCore.TypeMgrExtra.IsCaltrop.Contains(type))
            {
                CustomCore.TypeMgrExtra.IsCaltrop.Add(type);
            }

            // This is a fusion result, never a directly selectable basic card.
            CoreEnums.baiscPlants?.Remove(type);
            TypeData.SpecialCardPlants?.Remove(type);
        }

        internal static int CountLobShrooms(int column, int row)
        {
            int count = 0;
            try
            {
                var plants = Lawnf.Get1x1Plants(column, row);
                if (plants == null)
                    return 0;

                for (int index = 0; index < plants.Count; index++)
                {
                    Plant plant = plants[index];
                    if (plant != null && !plant.dying &&
                        plant.thePlantHealth > 0 &&
                        (int)plant.thePlantType == Plants.LobShroom.ID)
                    {
                        count++;
                    }
                }
            }
            catch { }

            return count;
        }

        internal static bool HasBounceShroom(int column, int row)
        {
            try
            {
                var plants = Lawnf.Get1x1Plants(column, row);
                if (plants == null)
                    return false;

                for (int index = 0; index < plants.Count; index++)
                {
                    Plant plant = plants[index];
                    if (plant != null && !plant.dying &&
                        plant.thePlantHealth > 0 &&
                        (int)plant.thePlantType == Plants.BounceShroom.ID)
                    {
                        return true;
                    }
                }
            }
            catch { }

            return false;
        }

    }

    // Keep the recipe native so the game itself creates Bumping-shroom. The
    // guard only lets that recipe resolve after all three Lob-shrooms exist.
    [HarmonyPatch(typeof(CreatePlant), "CheckMix")]
    internal static class BumpingShroomNativeMixGuardPatch
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(
            int theColumn,
            int theRow,
            PlantType theUsedType,
            ref Plant __result,
            out bool __state
        )
        {
            __state = false;
            if ((int)theUsedType != Plants.BounceShroom.ID && (int)theUsedType != Plants.LobShroom.ID) return true;
            int lobCount = BumpingShroomBootstrap.CountLobShrooms(
                theColumn,
                theRow
            );
            bool bounceOntoLobs =
                (int)theUsedType == Plants.BounceShroom.ID && lobCount > 0;
            bool lobOntoBounce =
                (int)theUsedType == Plants.LobShroom.ID &&
                BumpingShroomBootstrap.HasBounceShroom(
                    theColumn,
                    theRow
                );

            if (!bounceOntoLobs && !lobOntoBounce)
                return true;

            // When Bounce is being placed, all three Lobs are already on the
            // tile. When Lob is being placed, two existing Lobs plus the card
            // currently being used make the required three.
            bool hasFullRecipe = bounceOntoLobs
                ? lobCount >= 3
                : lobCount >= 2;
            if (hasFullRecipe)
            {
                __state = true;
                return true;
            }

            __result = null!;
            return false;
        }
        [HarmonyPostfix]
        private static void Postfix(int theColumn, int theRow, Plant __result, bool __state)
        {
            if (!__state) return;
            var result = __result != null && (int)__result.thePlantType == Plants.BumpingShroom.ID ? __result : null;
            Plants.BumpingFusionRunner.Queue(theColumn, theRow, result);
        }

    }

    [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.CheckBox))]
    internal static class BumpingShroomCheckBoxPatch
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(
            int theBoxColumn,
            int theBoxRow,
            PlantType theSeedType,
            ref bool __result
        )
        {
            if (__result || (int)theSeedType != Plants.BounceShroom.ID ||
                BumpingShroomBootstrap.CountLobShrooms(
                    theBoxColumn,
                    theBoxRow
                ) < 3)
            {
                return;
            }

            __result = true;
        }
    }

    [HarmonyPatch(typeof(Caltrop), nameof(Caltrop.AnimAttack))]
    internal static class BumpingShroomAttackPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Caltrop __instance)
        {
            if ((int)__instance.thePlantType != Plants.BumpingShroom.ID)
                return true;

            __instance.GetComponent<Plants.BumpingShroom>()?.AnimAttack();
            return false;
        }
    }

    [HarmonyPatch(typeof(Caltrop), nameof(Caltrop.Tick))]
    internal static class BumpingShroomUpdatePatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Caltrop __instance)
        {
            return (int)__instance.thePlantType != Plants.BumpingShroom.ID;
        }
    }

    [HarmonyPatch(typeof(Caltrop), nameof(Caltrop.KillCar))]
    internal static class BumpingShroomCarPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Caltrop __instance)
        {
            return (int)__instance.thePlantType != Plants.BumpingShroom.ID;
        }
    }

    [HarmonyPatch(typeof(BungiZombie), nameof(BungiZombie.Stealable))]
    internal static class BumpingShroomBungeePatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Plant plant, ref bool __result)
        {
            if (plant == null ||
                (int)plant.thePlantType != Plants.BumpingShroom.ID)
            {
                return true;
            }

            __result = false;
            return false;
        }
    }
}

namespace PlantsPlus.Plants
{
    public sealed class BumpingFusionRunner : MonoBehaviour
    {
        public BumpingFusionRunner(IntPtr pointer) : base(pointer) { }

        [HideFromIl2Cpp]
        public static void TryQueue(int column, int row) => BumpingFusionWork.TryQueue(column, row);

        [HideFromIl2Cpp]
        public static void Queue(int column, int row, Plant? nativeResult) => BumpingFusionWork.Queue(column, row, nativeResult);

        // The injected type is only a lifecycle bridge. No pending managed
        // types or ingredient-removal bodies belong to the injected class.
        public void Update() => BumpingFusionWork.Tick(gameObject);
        public void OnDestroy() => BumpingFusionWork.Dispose(gameObject);
    }

    internal static class BumpingFusionWork
    {
        private sealed record Ingredient(Plant Plant, PlantType Type);
        private sealed class Job
        {
            internal int Column, Row, Frames = 1;
            internal bool Failed;
            internal Ingredient[] Ingredients = null!;
            internal Plant? NativeResult;
        }

        private static readonly List<Job> Jobs = new();
        private static Board? board;

        internal static void TryQueue(int x, int y) => Queue(x, y, null);

        // A partial stack is accepted only from the actual CheckMix call
        // that reported a Bumping result, never from an editor/free placement.
        internal static void Queue(int x, int y, Plant? nativeResult)
        {
            Board? current = Board.Instance;
            if (current == null || GameAPP.theGameStatus != GameStatus.InGame ||
                x < 0 || y < 0 || x >= current.columnNum || y >= current.rowNum)
                return;
            if (board != current)
            {
                Jobs.Clear();
                board = current;
            }

            var tile = Lawnf.Get1x1Plants(x, y);
            if (tile == null) return;
            for (int i = Jobs.Count - 1; i >= 0; i--)
            {
                Job prior = Jobs[i];
                if (prior.Column != x || prior.Row != y) continue;
                if (!prior.Failed || (nativeResult == null && Valid(prior, tile)))
                    return;
                Jobs.RemoveAt(i);
            }

            Plant? bounce = null, first = null, second = null, third = null;
            for (int i = 0; i < tile.Count; i++)
            {
                Plant p = tile[i];
                if (p == null || p.dying || p.thePlantHealth <= 0 ||
                    p.thePlantColumn != x || p.thePlantRow != y) continue;
                if ((int)p.thePlantType == LobShroom.ID)
                {
                    if (first == null) first = p;
                    else if (second == null && p != first) second = p;
                    else if (third == null && p != first && p != second) third = p;
                }
                else if ((int)p.thePlantType == BounceShroom.ID && bounce == null)
                    bounce = p;
            }
            if (first == null || second == null) return;

            Ingredient[] ingredients;
            if (bounce != null && third != null)
            {
                ingredients = new Ingredient[] {
                    new(first, first.thePlantType), new(second, second.thePlantType),
                    new(third, third.thePlantType), new(bounce, bounce.thePlantType)
                };
                nativeResult = null;
            }
            else
            {
                if (!Occupies(nativeResult, (PlantType)BumpingShroom.ID, x, y, tile)) return;
                ingredients = new Ingredient[] { new(first, first.thePlantType), new(second, second.thePlantType) };
            }

            var job = new Job { Column = x, Row = y, Ingredients = ingredients, NativeResult = nativeResult };

            Jobs.Add(job);
            try
            {
                if (current.GetComponent<BumpingFusionRunner>() == null)
                    current.gameObject.AddComponent<BumpingFusionRunner>();
            }
            catch (Exception error)
            {
                Jobs.Remove(job);
                Plugin.Logger.LogWarning("[Bumping Fusion] Queue admission failed: " + error.Message);
            }
        }

        private static bool Occupies(Plant? p, PlantType type, int x, int y,
            Il2CppSystem.Collections.Generic.List<Plant> tile)
        {
            if (p == null || p.dying || p.thePlantHealth <= 0 || p.thePlantType != type ||
                p.thePlantColumn != x || p.thePlantRow != y) return false;
            for (int i = 0; i < tile.Count; i++) if (tile[i] == p) return true;
            return false;
        }

        private static bool Valid(Job job, Il2CppSystem.Collections.Generic.List<Plant> tile)
        {
            foreach (var ingredient in job.Ingredients)
                if (!Occupies(ingredient.Plant, ingredient.Type, job.Column, job.Row, tile))
                    return false;
            return true;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        internal static void Tick(GameObject owner)
        {
            if (board == null || Board.Instance != board || board.gameObject != owner ||
                GameAPP.theGameStatus != GameStatus.InGame) return;

            for (int i = Jobs.Count - 1; i >= 0; i--)
            {
                if (i >= Jobs.Count) continue;
                Job job = Jobs[i];
                if (job.Failed || job.Frames-- > 0) continue;
                try
                {
                    if (Commit(job)) Jobs.Remove(job);
                    else job.Failed = true; // Don’t retry a rejected auto-fusion every frame.
                }
                catch (Exception error)
                {
                    job.Failed = true;
                    Plugin.Logger.LogWarning("[Bumping Fusion] Commit failed: " + error);
                }
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static bool Commit(Job job)
        {
            int x = job.Column, y = job.Row;
            var creator = CreatePlant.Instance;
            var tile = Lawnf.Get1x1Plants(x, y);
            if (creator == null || tile == null || !Valid(job, tile)) return true;

            BumpingIngredientRemoval.Validate();
            var type = (PlantType)BumpingShroom.ID;
            var existing = job.NativeResult;
            Plant? result = existing != null && existing.GetComponent<BumpingShroom>() != null
                ? existing
                : creator.SetPlant(x, y, type, null, default, true, false, null);
            tile = Lawnf.Get1x1Plants(x, y);
            if (board != Board.Instance || tile == null || !Occupies(result, type, x, y, tile) ||
                result!.GetComponent<BumpingShroom>() == null)
            {
                Plugin.Logger.LogWarning("[Bumping Fusion] Result not placed; reserved plants retained.");
                return false;
            }

            if (existing != null && existing != result && Occupies(existing, type, x, y, tile))
                BumpingIngredientRemoval.ByMix(existing);
            foreach (var ingredient in job.Ingredients)
                if (Occupies(ingredient.Plant, ingredient.Type, x, y, tile))
                    BumpingIngredientRemoval.ByMix(ingredient.Plant);

            Plugin.Logger.LogInfo("[Bumping Fusion] Verified result before consuming exact ingredients at " + x + "," + y);
            return true;
        }

        internal static void Dispose(GameObject owner)
        {
            if (board == null || board.gameObject == owner)
            {
                Jobs.Clear();
                board = null;
            }
        }
    }


    public sealed class BumpingShroom : MonoBehaviour
    {
        public const int ID = 6036;
        public const int Toughness = 600;
        private const float BounceDistanceInTiles = 1.5f;
        private const float BounceFlightSeconds = 0.55f;
        private const float SporeDelayAfterBounce = 0.58f;
        private const float RestAnimationSeconds = 0.8333333f;
        private const float RestSeconds = 5f;
        private const float WakeAnimationSeconds = 0.8333333f;
        private const float SporeFlightSeconds = 0.8f;

        private Caltrop? plant;
        private Animator? animator;
        private float timer;
        private float sporeTimer = -1f;
        private int phase;
        private readonly List<BounceArc> activeArcs = new();
        private readonly List<Zombie> volleyTargets = new();

        private sealed class BounceArc
        {
            internal readonly Zombie Zombie;
            internal readonly Vector3 Start;
            internal readonly float TargetX;
            internal readonly float Height;
            internal float Elapsed;

            internal BounceArc(Zombie zombie, float targetX, float height)
            {
                Zombie = zombie;
                Start = zombie.transform.position;
                TargetX = targetX;
                Height = height;
            }
        }

        public BumpingShroom(IntPtr pointer) : base(pointer) { }

        public void Start()
        {
            plant = GetComponent<Caltrop>();
            animator = Core.V11PlantsBootstrap.ApplyExactLocalAnimationController(
                gameObject,
                "Bumping-shroom"
            );
            Play("idle");
        }

        private void Play(string state)
        {
            if (animator != null)
                animator.Play("Base Layer." + state, 0, 0);
        }

        public void Update()
        {
            if (plant == null || plant.dying || !plant.Active ||
                !SuperaquaShroom.IsLiveBoardPlant(plant))
            {
                return;
            }

            if (sporeTimer >= 0f)
            {
                sporeTimer -= Time.deltaTime;
                if (sporeTimer <= 0f)
                {
                    sporeTimer = -1f;
                    FireThreeSpores();
                }
            }

            timer -= Time.deltaTime;
            if (phase == 1 && timer <= 0f)
            {
                AnimAttack();
                return;
            }
            if (phase == 2 && timer <= 0f)
            {
                phase = 3;
                timer = RestSeconds - RestAnimationSeconds;
                Play("rest-idle");
                return;
            }
            if (phase == 3 && timer <= 0f)
            {
                phase = 4;
                timer = WakeAnimationSeconds;
                Play("wake-up");
                return;
            }
            if (phase == 4 && timer <= 0f)
            {
                phase = 0;
                Play("idle");
            }

            if (phase != 0)
                return;

            foreach (Zombie zombie in Lawnf.GetAllZombies(false))
            {
                if (!InRange(zombie))
                    continue;

                phase = 1;
                timer = 0.75f;
                Play("attack");
                break;
            }
        }

        private bool InRange(Zombie zombie)
        {
            return plant != null && zombie != null && zombie.Alive &&
                !zombie.isMindControlled &&
                zombie.theZombieRow == plant.thePlantRow &&
                Mathf.Abs(zombie.transform.position.x -
                    transform.position.x) < 0.55f &&
                zombie.theZombieType != ZombieType.BalloonZombie &&
                zombie.theZombieType != ZombieType.BungiZombie;
        }

        public void LateUpdate()
        {
            for (int index = activeArcs.Count - 1; index >= 0; index--)
            {
                BounceArc arc = activeArcs[index];
                try
                {
                    if (arc.Zombie == null || !arc.Zombie.Alive)
                    {
                        activeArcs.RemoveAt(index);
                        continue;
                    }

                    arc.Elapsed += Time.deltaTime;
                    float progress = Mathf.Clamp01(
                        arc.Elapsed / BounceFlightSeconds
                    );
                    Vector3 position = arc.Start;
                    position.x = Mathf.Lerp(
                        arc.Start.x,
                        arc.TargetX,
                        Mathf.SmoothStep(0f, 1f, progress)
                    );
                    position.y += Mathf.Sin(Mathf.PI * progress) * arc.Height;
                    arc.Zombie.transform.position = position;

                    if (progress >= 1f)
                        activeArcs.RemoveAt(index);
                }
                catch
                {
                    activeArcs.RemoveAt(index);
                }
            }
        }

        public void OnDestroy()
        {
            for (int index = 0; index < activeArcs.Count; index++)
            {
                BounceArc arc = activeArcs[index];
                try
                {
                    if (arc.Zombie == null || !arc.Zombie.Alive)
                        continue;

                    Vector3 position = arc.Start;
                    position.x = arc.TargetX;
                    arc.Zombie.transform.position = position;
                }
                catch { }
            }

            activeArcs.Clear();
            volleyTargets.Clear();
        }

        private void LaunchArc(Zombie zombie)
        {
            float tileWidth = Mathf.Abs(
                Lawnf.GetBoxXFromColumn(1) - Lawnf.GetBoxXFromColumn(0)
            );
            float rightEdge = Lawnf.GetBoxXFromColumn(
                Mathf.Max(1, Board.Instance.columnNum - 1)
            ) + tileWidth;
            float targetX = Mathf.Min(
                zombie.transform.position.x +
                    tileWidth * BounceDistanceInTiles,
                rightEdge
            );

            activeArcs.Add(new BounceArc(
                zombie,
                targetX,
                tileWidth * 0.55f
            ));
            volleyTargets.Add(zombie);
        }

        public void AnimAttack()
        {
            if (phase != 1 || plant == null)
                return;

            phase = 2;
            timer = RestAnimationSeconds;
            volleyTargets.Clear();

            foreach (Zombie zombie in Lawnf.GetAllZombies(false))
            {
                if (InRange(zombie))
                    LaunchArc(zombie);
            }

            if (volleyTargets.Count > 0)
                sporeTimer = SporeDelayAfterBounce;

            Play("rest");
        }

        private void FireThreeSpores()
        {
            if (plant == null || plant.dying)
                return;

            // Each post-bounce spore selects one of the three closest living
            // zombies in Bumping-shroom's lane, rather than blindly following
            // whichever zombie triggered the spring.
            var validTargets = new List<Zombie>();
            foreach (Zombie zombie in Lawnf.GetZombiesByRow(
                plant.thePlantRow,
                false
            ))
            {
                if (zombie != null && zombie.Alive &&
                    !zombie.isMindControlled &&
                    zombie.theZombieType != ZombieType.BungiZombie)
                {
                    validTargets.Add(zombie);
                }
            }

            if (validTargets.Count == 0)
                return;

            float sourceX = plant.transform.position.x;
            validTargets.Sort((left, right) =>
                Mathf.Abs(left.transform.position.x - sourceX).CompareTo(
                    Mathf.Abs(right.transform.position.x - sourceX)
                )
            );

            if (validTargets.Count > 3)
                validTargets.RemoveRange(3, validTargets.Count - 3);

            CreateBullet? creator = CreateBullet.Instance;
            if (creator == null && Board.Instance != null)
                creator = Board.Instance.GetComponent<CreateBullet>();
            if (creator == null)
                return;

            Transform? shoot = transform.Find("shoot");
            Vector3 origin = shoot != null
                ? shoot.position
                : transform.position + new Vector3(0f, 0.35f, 0f);

            for (int shot = 0; shot < 3; shot++)
            {
                Zombie target = validTargets[shot % validTargets.Count];
                TryFireSpore(creator, origin, target, shot);
            }
        }

        private void TryFireSpore(
            CreateBullet creator,
            Vector3 origin,
            Zombie target,
            int shot
        )
        {
            try
            {
                Vector3 shotOrigin = origin;
                shotOrigin.x += (shot - 1) * 0.08f;
                Bullet bullet = creator.SetBullet(
                    shotOrigin.x,
                    shotOrigin.y,
                    plant!.thePlantRow,
                    BulletType.Bullet_puff,
                    BulletMoveWay.Throw,
                    false
                );

                if (bullet == null)
                    return;

                bullet.from = plant;
                bullet.fromType = (PlantType)ID;
                bullet.theBulletRow = plant.thePlantRow;
                bullet.Damage = 20;

                var projectileOrigin = new Il2CppSystem.Nullable<Vector2>(
                    new Vector2(shotOrigin.x, shotOrigin.y)
                );
                var flightTime = new Il2CppSystem.Nullable<float>(
                    SporeFlightSeconds + shot * 0.04f
                );
                bullet.ThrowTo(target, projectileOrigin, flightTime);
            }
            catch (Exception exception)
            {
                Plugin.Logger.LogWarning(
                    "[Bumping-shroom] Spore shot failed safely: " +
                    exception.Message
                );
            }
        }
    }
}
