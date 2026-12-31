using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;
using UnityEngine.UI;

namespace PlantsPlus.Core
{
    // ClassicMix populates the native second grid using each slot's realType.
    // The displayed PlantType changes to the fusion result, so it must never
    // be used to identify an ingredient in that grid.
    [HarmonyPatch(typeof(AlmanacPlantMenu), nameof(AlmanacPlantMenu.ClassicMix))]
    internal static class ClassicFusionSlots
    {
        internal static bool CreatingSlot;
        private static bool repairWarningLogged;
        private sealed record Cell(Vector2 AnchorMin, Vector2 AnchorMax, Vector2 Pivot,
            Vector2 Size, Vector3 Position, Vector3 Scale, Quaternion Rotation);
        private static AlmanacPlantMenu? currentMenu;
        private static readonly Dictionary<PlantType,Cell> cells = new();
        private static Vector2 gridSize;

        [HarmonyPrefix]
        private static void Prefix(AlmanacPlantMenu __instance, PlantType thePlantType)
        {
            if (__instance == null || CreatingSlot)
                return;

            // Special cards are not classical ingredient selectors. The
            // existing NightRoofCardPatches prefix retains that classification.
            if ((int)thePlantType == Plants.Stormion.ID || thePlantType == Plants.MoonBloomBootstrap.Kind)
                return;

            Transform grid = __instance.basicCardHead2;
            Transform basics = __instance.basicCardHead;
            if (grid == null || basics == null)
                return;

            try
            {
                Synchronize(__instance, basics, grid);
                RememberFirstLayout(__instance);
                AlignExactCells(__instance);
            }
            catch (Exception exception)
            {
                if (!repairWarningLogged)
                {
                    repairWarningLogged = true;
                    Plugin.Logger.LogWarning("[Classic fusion slots] Synchronization failed safely: " +
                        exception.Message);
                }
            }
        }

        private static void Synchronize(AlmanacPlantMenu menu, Transform basics, Transform grid)
        {
            // Moving starter cards out of Grid2 in the Night Roof placement
            // repair can leave a missing genuine native ingredient slot.
            // Recreate only registered starters which are actually present
            // in the first grid. Keep Moon Bloom, the white card, out of this standard ingredient set.
            // Stormion remains an upgrade card with no fusion view of its own. Its one visible
            // ingredient slot allows the canonical Blizzarnion recipe from Ice-shroom.
            PlantType[] starters =
            {
                (PlantType)Plants.BorealOrchid.BorealOrchidID,
                (PlantType)Plants.LobShroom.ID,
                PlantType.ElectricOnion,
                Plants.NightRoofNewPlants.Reel,
                (PlantType)Plants.BounceShroom.ID,
                Plants.NightRoofNewPlants.Balloon,
                Plants.NightRoofNewPlants.Shadow,
                (PlantType)Plants.Stormion.ID // Now a genuine Blizzarnion ingredient.
            };

            // Snapshot the actual first-grid order, not CoreEnums insertion
            // order or numeric plant IDs. Grid1 also contains non-ingredient
            // cards; only matching native ingredient identities are used.
            var rank = new Dictionary<PlantType, int>();
            for (int i = 0; i < basics.childCount; i++)
            {
                var card = basics.GetChild(i).GetComponent<AlmanacCardUI>();
                if (card != null && !rank.ContainsKey(card.PlantType))
                    rank.Add(card.PlantType, i);
            }

            var existing = new HashSet<PlantType>();
            for (int i = 0; i < grid.childCount; i++)
            {
                var card = grid.GetChild(i).GetComponent<AlmanacCardUI>();
                if (card != null)
                    existing.Add(card.realType);
            }

            int created = 0;
            foreach (PlantType kind in starters)
            {
                if (!rank.ContainsKey(kind) || existing.Contains(kind))
                    continue;

                // Use the original game's SetCard so onClick/onMouseDown,
                // menu ownership, unlock flags and native controller wiring
                // are initialized exactly as for any other ingredient.
                bool prior = CreatingSlot;
                CreatingSlot = true;
                try { menu.SetCard(grid, kind); }
                finally { CreatingSlot = prior; }

                if (Find(grid, kind) != null)
                {
                    existing.Add(kind);
                    created++;
                }
                else
                {
                    Plugin.Logger.LogWarning("[Classic fusion slots] Native SetCard did not create ingredient " +
                        (int)kind);
                }
            }

            // Reorder the entire second grid in one stable pass. The previous
            // implementation moved four old cards to *absolute* Grid1
            // positions one by one, shifting neighbouring Snow/Night Snow
            // slots and ignoring the three new starters. It could not keep the
            // ingredient sequence aligned with the actual visible order.
            var children = new List<Transform>();
            var slotPositions = new List<int>();
            var slots = new List<(Transform Transform, int Rank, int OldIndex)>();

            for (int i = 0; i < grid.childCount; i++)
            {
                Transform child = grid.GetChild(i);
                children.Add(child);
                var card = child.GetComponent<AlmanacCardUI>();
                if (card == null)
                    continue;

                slotPositions.Add(i);
                slots.Add((child, rank.TryGetValue(card.realType, out int index) ? index : int.MaxValue, i));
            }

            // The final tie-breaker keeps unmatched/duplicate native slots
            // in their original relative order without deleting or hiding
            // them. No PlantType, realType or click delegate is overwritten.
            slots.Sort((left, right) =>
            {
                int compare = left.Rank.CompareTo(right.Rank);
                return compare != 0 ? compare : left.OldIndex.CompareTo(right.OldIndex);
            });

            for (int i = 0; i < slots.Count; i++)
                children[slotPositions[i]] = slots[i].Transform;

            int moved = 0;
            for (int i = 0; i < children.Count; i++)
            {
                Transform child = children[i];
                if (child.GetSiblingIndex() == i)
                    continue;
                child.SetSiblingIndex(i);
                moved++;
            }

            if (created > 0 || moved > 0)
                Plugin.Logger.LogInfo("[Classic fusion slots] Native ingredient grid synchronized | slots=" +
                    slots.Count + " | new=" + created + " | moved=" + moved);
        }

        // Retain genuine native cards and their callbacks. The grids share the
        // same parent and pivot; copy the actual base card's local geometry
        // rather than sorting/compacting ingredient ranks into consecutive
        // child indices. There must be a hole for each non-ingredient card.
        // Canonical source is LookFirst, including locked cards. Never take
        // geometry from LookUnlocked/Search: those intentionally compact Grid1.
        internal static void RememberFirstLayout(AlmanacPlantMenu menu)
        {
            var basics = menu.basicCardHead;
            if (basics == null || !basics.gameObject.activeInHierarchy) return;
            if (currentMenu != menu) { currentMenu = menu; cells.Clear(); }
            if (cells.Count > 0) return;
            // LookFirst contains both locked and unlocked cards. An inactive
            // Wheat/Imitater is evidence that the first chapter grid is filtered.
            // Do not infer the coordinates of an absent card from nearby cards.
            var layout = basics.GetComponent<GridLayoutGroup>();
            if (layout == null || !layout.enabled) return;
            int columns = Math.Max(1,layout.constraintCount);
            var snapshot = new Dictionary<PlantType,Cell>();
            var occupied = new HashSet<(int,int)>();
            for(int i=0;i<basics.childCount;i++)
            {
                var t=basics.GetChild(i);
                var c=t.GetComponent<AlmanacCardUI>();
                if(c==null) continue;
                if(!t.gameObject.activeSelf || t.GetComponent<RectTransform>() is not RectTransform rt || rt.rect.width<1 || rt.rect.height<1) return;
                // Reject stale geometry until the native layout pass has settled.
                float expectedX=-basics.rect.width*.5f+layout.padding.left+(i%columns)*(layout.cellSize.x+layout.spacing.x)+layout.cellSize.x*rt.pivot.x;
                float expectedY=-layout.padding.top-(i/columns)*(layout.cellSize.y+layout.spacing.y)-layout.cellSize.y*(1-rt.pivot.y);
                if(Mathf.Abs(rt.localPosition.x-expectedX)>1f||Mathf.Abs(rt.localPosition.y-expectedY)>1f)return;
                if(!occupied.Add((Mathf.RoundToInt(rt.localPosition.x),Mathf.RoundToInt(rt.localPosition.y))))return;
                if(!snapshot.ContainsKey(c.PlantType))snapshot.Add(c.PlantType,new Cell(rt.anchorMin,rt.anchorMax,rt.pivot,rt.sizeDelta,rt.localPosition,rt.localScale,rt.localRotation));
            }
            if(snapshot.Count==0)return;
            gridSize=basics.rect.size;
            foreach(var pair in snapshot)cells.Add(pair.Key,pair.Value);
            Plugin.Logger.LogInfo("[Classic fusion slots] Captured native unfiltered first grid: "+cells.Count+" plants.");
        }

        private static void AlignExactCells(AlmanacPlantMenu menu)
        {
            if(currentMenu!=menu||cells.Count==0)return;
            var basics=menu.basicCardHead;var grid=menu.basicCardHead2;
            if(basics==null||grid==null)return;
            var layout=grid.GetComponent<GridLayoutGroup>();if(layout!=null)layout.enabled=false;
            var fitter=grid.GetComponent<ContentSizeFitter>();if(fitter!=null)fitter.enabled=false;
            // Both native grids have the same transform relative to Content.
            grid.anchorMin=basics.anchorMin;grid.anchorMax=basics.anchorMax;
            grid.pivot=basics.pivot;grid.anchoredPosition=basics.anchoredPosition;
            grid.localScale=basics.localScale;grid.localRotation=basics.localRotation;
            float bottom=0;
            foreach(var cell in cells.Values)bottom=Mathf.Max(bottom,-cell.Position.y+cell.Size.y*cell.Pivot.y);
            grid.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,gridSize.x);
            grid.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,bottom);
            int matched=0;
            for(int i=0;i<grid.childCount;i++)
            {
                var child=grid.GetChild(i);var card=child.GetComponent<AlmanacCardUI>();
                var rect=child.GetComponent<RectTransform>();
                if(card==null||rect==null||!cells.TryGetValue(card.realType,out var cell))continue;
                rect.anchorMin=cell.AnchorMin;rect.anchorMax=cell.AnchorMax;rect.pivot=cell.Pivot;rect.sizeDelta=cell.Size;
                rect.localScale=cell.Scale;rect.localRotation=cell.Rotation;rect.localPosition=cell.Position;
                matched++;
            }
            var content=menu.basicCardContent;
            if(grid.gameObject.activeInHierarchy&&content!=null)
            {
                float required=Mathf.Abs(grid.anchoredPosition.y)+bottom*Mathf.Abs(grid.localScale.y)+8f;
                if(content.rect.height<required)content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,required);
            }
            Plugin.Logger.LogInfo("[Classic fusion slots] Exact base-card geometry applied to "+matched+" ingredients; gaps retained.");
        }

        [HarmonyPostfix,HarmonyPriority(Priority.Last)]
        private static void Postfix(AlmanacPlantMenu __instance,PlantType thePlantType)
        {
            if(__instance==null||CreatingSlot||(int)thePlantType==Plants.Stormion.ID||thePlantType==Plants.MoonBloomBootstrap.Kind)return;
            try{AlignExactCells(__instance);}catch(Exception e){Plugin.Logger.LogWarning("[Classic fusion slots] Exact placement: "+e.Message);}
        }

        private static AlmanacCardUI? Find(Transform grid, PlantType kind)
        {
            for (int i = 0; i < grid.childCount; i++)
            {
                AlmanacCardUI card = grid.GetChild(i).GetComponent<AlmanacCardUI>();
                if (card != null && card.realType == kind)
                    return card;
            }
            return null;
        }
    }
}
