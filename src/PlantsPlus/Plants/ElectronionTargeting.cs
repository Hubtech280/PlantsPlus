using System;
using System.Collections.Generic;
using System.IO;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using PlantsPlus.Plants;
using UnityEngine;

namespace PlantsPlus.Core
{
    // An ordinary Electronion can lend its existing electrical network to a
    // selected fusion instead of attacking enemies. State belongs to the live
    // donor instance, not to a prefab, card, or static plant type.
    internal static class ElectronionTargeting
    {
        internal const string ReticleResource = "PlantsPlus.Resources.Sprites.electro_target.png";
        private sealed class Link
        {
            internal Prismflower Source = null!;
            internal Plant Target = null!;
            internal PlantType TargetType;
            internal IntPtr Board;
            internal GameObject? LastBeam;
            internal float Countdown;
            internal float PendingTime;
            internal bool AwaitImpact;
        }

        private static readonly Dictionary<IntPtr, Link> links = new();
        private static Prismflower? selecting;
        private static GameObject? selectionMarker;
        private static Sprite? reticle;
        private static Texture2D? reticleTexture;
        private static int reports;

        private static bool InGame => GameAPP.theGameStatus == GameStatus.InGame &&
            Board.Instance != null;
        private static bool Same(Plant? a, Plant? b) =>
            a != null && b != null && a.Pointer == b.Pointer;

        private static bool Live(Plant? p, Board? board)
        {
            return p != null && board != null && p.board != null &&
                p.board.Pointer == board.Pointer && !p.dying && !p.waitingDestory &&
                p.thePlantHealth > 0 && p.gameObject.activeInHierarchy;
        }

        private static bool Valid(Link link, bool exactType = true)
        {
            var board = Board.Instance;
            if (board == null || board.Pointer != link.Board ||
                !Live(link.Source, board) || !Live(link.Target, board) ||
                link.Source.Team != link.Target.Team) return false;
            // Pyroctronion exposes its native parent type only during a
            // synchronous GetOtherPrismflowers query. Type changes outside
            // that read-only query still terminate a replaced/fused target.
            return !exactType || (link.Source.thePlantType == PlantType.ElectricOnion &&
                link.Target.thePlantType == link.TargetType);
        }

        private static Link? Stored(Plant? source)
        {
            if (source == null || links.Count == 0) return null;
            return links.TryGetValue(source.Pointer, out var state) ? state : null;
        }

        private static Link? Assigned(Plant? source, bool exactType = true)
        {
            var state = Stored(source);
            return state != null && Valid(state, exactType) ? state : null;
        }

        // Reused by the two existing custom network implementations. An
        // explicitly assigned donor is not a general-purpose proximity boost.
        internal static bool CanSupport(Plant support, Plant receiver)
        {
            var link = Assigned(support, false);
            return link == null || Same(link.Target, receiver);
        }

        internal static bool IsExplicitSupport(Plant support, Plant receiver)
        {
            var link = Assigned(support, false);
            return link != null && Same(link.Target, receiver);
        }

        private static bool IsFusion(PlantType kind)
        {
            if (kind == PlantType.ElectricOnion || kind == PlantType.Nothing) return false;
            // PinkOnion is the stock Electronion fusion; Stormion upgrades
            // Electronion with its card rather than an ordinary mix result.
            if (kind == PlantType.PinkOnion || (int)kind == Stormion.ID || (int)kind == Blizzarnion.ID) return true;
            if (MixData._recipes != null)
                foreach (var recipe in MixData._recipes)
                    if (recipe.Value == kind &&
                        (recipe.Key.Item1 == PlantType.ElectricOnion ||
                         recipe.Key.Item2 == PlantType.ElectricOnion)) return true;
            if (CustomCore.CustomFusions != null)
                foreach (var (result, left, right) in CustomCore.CustomFusions)
                    if (result == (int)kind &&
                        (left == (int)PlantType.ElectricOnion ||
                         right == (int)PlantType.ElectricOnion)) return true;
            return false;
        }

        private static Sprite TargetArtwork()
        {
            if (reticle != null) return reticle;
            using var stream = typeof(ElectronionTargeting).Assembly.GetManifestResourceStream(ReticleResource)
                ?? throw new InvalidOperationException("Missing " + ReticleResource);
            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(tex, bytes.ToArray(), false))
            {
                UnityEngine.Object.Destroy(tex);
                throw new InvalidOperationException("Electronion target sprite decoding failed.");
            }
            tex.name = "Electro-Target";
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            reticleTexture = tex;
            // Trim only transparent padding, not the artwork: the supplied
            // 700px sprite has a 529px visible square. This makes its visible
            // center the pointer and its native-size fit independent of padding.
            var pixels = tex.GetPixels32();
            int minX = tex.width, minY = tex.height, maxX = -1, maxY = -1;
            for (int y = 0; y < tex.height; y++)
                for (int x = 0; x < tex.width; x++)
                {
                    if (pixels[y * tex.width + x].a == 0) continue;
                    minX = Math.Min(minX, x); minY = Math.Min(minY, y);
                    maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y);
                }
            var visible = maxX >= minX && maxY >= minY
                ? new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1)
                : new Rect(0, 0, tex.width, tex.height);
            reticle = Sprite.Create(tex, visible, new Vector2(.5f, .5f), tex.width / .53f);
            tex.Apply(false, true);
            reticle.name = "Electro-Target";
            reticle.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return reticle;
        }

        private static Vector3 Anchor(Plant plant)
        {
            if (plant.shoot != null) return plant.shoot.position;
            // Some direct fusions (e.g. Caltrop-type Spark-shroom) have no
            // Prismflower muzzle. Their normal plant position is sufficient
            // for the purely visual incoming electricity.
            return plant.transform.position + new Vector3(0f, .55f, 0f);
        }

        // Cob Cannon and Chrono Fruit use this native held-item path. Keep the
        // authored Electro-Target sprite, but let the real Mouse own its movement,
        // foreground sorting and cancellation rather than anchoring it to a plant.
        private static bool OwnsAim(Mouse? mouse) => mouse != null && selecting != null &&
            selectionMarker != null && mouse.mouseItemType == MouseItemType.Cannon &&
            mouse.theItemOnMouse == selectionMarker && Same(mouse.cannonPlant, selecting);

        private static void ClearSelection(bool clearMouse = true)
        {
            var marker = selectionMarker;
            var mouse = Mouse.Instance;
            bool owned = OwnsAim(mouse);
            selecting = null;
            selectionMarker = null;
            if (clearMouse && owned && mouse != null) mouse.ClearItemOnMouse();
            if (marker != null) UnityEngine.Object.Destroy(marker);
        }

        private static void Resume(Prismflower source)
        {
            // Discard the abandoned shot target and return to normal native
            // search/animation. Never change unrelated status or plant data.
            source.targetZombie = null!;
            if (source.theStatus == PlantStatus.Prism_shoot)
                source.theStatus = PlantStatus.Default;
            if (source.anim != null && source.anim.HasState(0, Animator.StringToHash("Base Layer.idle")))
                source.anim.Play("Base Layer.idle", 0, 0f);
        }

        private static void Release(IntPtr key, bool resume)
        {
            if (!links.TryGetValue(key, out var link)) return;
            links.Remove(key);
            if (link.LastBeam != null) UnityEngine.Object.Destroy(link.LastBeam);
            if (resume && Live(link.Source, Board.Instance) &&
                link.Source.thePlantType == PlantType.ElectricOnion) Resume(link.Source);
        }

        private static void ClearAll()
        {
            ClearSelection();
            foreach (var link in links.Values)
            {
                if (link.LastBeam != null) UnityEngine.Object.Destroy(link.LastBeam);
            }
            links.Clear();
        }

        private static void SetTarget(Prismflower source, Plant target)
        {
            var board = Board.Instance;
            if (!Live(source, board) || !Live(target, board) || source.Team != target.Team) return;
            Release(source.Pointer, false);
            Resume(source);
            var link = new Link {
                Source = source, Target = target, TargetType = target.thePlantType,
                Board = board!.Pointer, Countdown = 0f
            };
            links.Add(source.Pointer, link);
            Plugin.Logger.LogInfo("[Electronion] Focused electrical support | source=" +
                source.thePlantColumn + "," + source.thePlantRow +
                " | target=" + target.thePlantType + " at " +
                target.thePlantColumn + "," + target.thePlantRow);
        }

        private static void Choose(Prismflower plant, Mouse mouse)
        {
            ClearSelection();
            var template = Resources.Load<GameObject>("items/CobCannon_target");
            if (template == null) throw new InvalidOperationException("Native targeting reticle missing");
            var marker = NativeMiniSquash.Clone(template);
            var renderer = marker.GetComponent<SpriteRenderer>();
            if (renderer == null) { UnityEngine.Object.Destroy(marker); throw new InvalidOperationException("Native reticle renderer missing"); }
            var nativeSprite = renderer.sprite;
            var artwork = TargetArtwork();
            var nativeExtent = nativeSprite.bounds.size;
            var authoredExtent = artwork.bounds.size;
            float fit = Mathf.Max(nativeExtent.x, nativeExtent.y) /
                Mathf.Max(.001f, Mathf.Max(authoredExtent.x, authoredExtent.y));
            renderer.sprite = artwork;
            renderer.color = Color.white;
            marker.transform.SetParent(mouse.transform, false);
            marker.transform.localScale = template.transform.localScale * fit;
            marker.transform.position = new Vector3(mouse.MousePosition.x, mouse.MousePosition.y, 0f);
            marker.name = "cannon";
            marker.SetActive(true);
            selecting = plant;
            selectionMarker = marker;
            mouse.theItemOnMouse = marker;
            mouse.cannonPlant = plant;
            mouse.mouseItemType = MouseItemType.Cannon;
        }

        private static bool HandleClick(Mouse mouse)
        {
            if (!InGame || mouse == null || mouse.mouseItemType != MouseItemType.Nothing) return false;
            var board = Board.Instance;
            var plants = mouse.GetPlantsOnMouse();
            for (int i = 0; plants != null && i < plants.Count; ++i)
            {
                var p = plants[i];
                if (!Live(p, board) || p.thePlantType != PlantType.ElectricOnion) continue;
                var source = p.TryCast<Prismflower>();
                if (source == null || !SuperaquaShroom.IsLiveBoardPlant(source)) continue;
                Choose(source, mouse);
                return true;
            }
            return false;
        }

        private static bool HandleAim(Mouse mouse)
        {
            if (!OwnsAim(mouse)) return false;
            var source = selecting!;
            var board = Board.Instance;
            if (!InGame || !Live(source, board) || source.thePlantType != PlantType.ElectricOnion)
            { ClearSelection(); return true; }
            var plants = mouse.GetPlantsOnMouse();
            for (int i = 0; plants != null && i < plants.Count; ++i)
                if (Same(plants[i], source))
                {
                    Release(source.Pointer, true);
                    ClearSelection();
                    Plugin.Logger.LogInfo("[Electronion] Focus cancelled; native attacks enabled.");
                    return true;
                }
            for (int i = 0; plants != null && i < plants.Count; ++i)
            {
                var p = plants[i];
                if (!Live(p, board) || p.Team != source.Team || !IsFusion(p.thePlantType)) continue;
                SetTarget(source, p);
                ClearSelection();
                return true;
            }
            // Cancel an unfinished choice. Let the usual empty-hand click
            // process the clicked plant, never the cannon firing path.
            ClearSelection();
            mouse.LeftClickWithNothing(mouse.GetRainMowerAtPointer());
            return true;
        }

        private static void Report(Exception error)
        {
            if (reports++ < 8) Plugin.Logger.LogWarning("[Electronion] Targeting: " + error);
        }

        [HarmonyPatch(typeof(Mouse), "LeftClickWithNothing")]
        private static class SelectByNativeMouse
        {
            [HarmonyPrefix, HarmonyPriority(Priority.First)]
            private static bool Prefix(Mouse __instance)
            {
                try { return !HandleClick(__instance); }
                catch (Exception error) { ClearSelection(); Report(error); return true; }
            }
        }

        // The native held-item renderer selects its own Z/layer and may use
        // different coordinates for card previews. Synchronize our owned
        // reticle to the exact world-space pointer after that native update.
        [HarmonyPatch(typeof(Mouse), "Update")]
        private static class FollowNativePointer
        {
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix(Mouse __instance)
            {
                if (!OwnsAim(__instance)) return;
                var pointer = __instance.MousePosition;
                var transform = selectionMarker!.transform;
                transform.position = new Vector3(pointer.x, pointer.y, transform.position.z);
            }
        }

        [HarmonyPatch(typeof(Mouse), "LeftClickWithSomeThing")]
        private static class ConfirmNativeAim
        {
            [HarmonyPrefix, HarmonyPriority(Priority.First)]
            private static bool Prefix(Mouse __instance)
            {
                if (!OwnsAim(__instance)) return true;
                try { return !HandleAim(__instance); }
                catch (Exception error) { ClearSelection(); Report(error); return false; }
            }
        }

        [HarmonyPatch(typeof(Mouse), nameof(Mouse.ClearItemOnMouse))]
        private static class CancelUncommittedSelection
        {
            [HarmonyPostfix]
            private static void Postfix() { if (selecting != null) ClearSelection(false); }
        }

        private static void Zap(Link state)
        {
            state.AwaitImpact = false;
            if (!Valid(state) || !state.Source.Active) return;
            // This verified stock method draws the real PrismLine and native
            // ElectricSplat, without running AnimShoot's zombie damage path.
            if (state.Source.prism != null)
            {
                Vector3 start = Anchor(state.Source);
                Vector3 end = Anchor(state.Target);
                if (state.LastBeam != null) UnityEngine.Object.Destroy(state.LastBeam);
                state.LastBeam = state.Source.CreateLine(start, end, 0f, state.Target.thePlantRow);
                // CreateLine produces a disposable line clone. Its separately
                // pooled impact particle retains the native lifetime.
                if (state.LastBeam != null) UnityEngine.Object.Destroy(state.LastBeam, .9f);
            }
            GameAPP.PlaySound(128, 1f, 1f);
        }

        [HarmonyPatch(typeof(Prismflower), "SearchZombieUpdate")]
        private static class NoEnemySearchWhileAssigned
        {
            [HarmonyPrefix, HarmonyPriority(Priority.First)]
            private static bool Prefix(Prismflower __instance) =>
                links.Count == 0 || !InGame || Stored(__instance) == null;
        }

        [HarmonyPatch(typeof(Prismflower), "AnimShoot")]
        private static class NoEnemyShotWhileAssigned
        {
            [HarmonyPrefix, HarmonyPriority(Priority.First)]
            private static bool Prefix(Prismflower __instance)
            {
                if (links.Count == 0 || !InGame) return true;
                var state = Stored(__instance);
                if (state == null) return true;
                if (state.AwaitImpact && Valid(state))
                    try { Zap(state); } catch (Exception error) { Report(error); }
                // A shot event queued just before linking must not leak
                // through to the old enemy target either.
                return false;
            }
        }

        [HarmonyPatch(typeof(Prismflower), "AttackOtherZombie")]
        private static class NoEnemyChainWhileAssigned
        {
            [HarmonyPrefix, HarmonyPriority(Priority.First)]
            private static bool Prefix(Prismflower __instance) =>
                links.Count == 0 || !InGame || Stored(__instance) == null;
        }

        [HarmonyPatch(typeof(Prismflower), "GetOtherPrismflowers")]
        private static class NativeNetworkAssignment
        {
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix(Prismflower __instance,
                ref Il2CppSystem.Collections.Generic.List<Plant> __result)
            {
                if (links.Count == 0 || !InGame || __instance == null || __result == null) return;
                try
                {
                    // Do not change a list the native routine might reuse.
                    // Return a private projection of the native result only
                    // when the explicit assignment changes its membership.
                    bool changed = false;
                    var filtered = new Il2CppSystem.Collections.Generic.List<Plant>();
                    for (int i = 0; i < __result.Count; ++i)
                    {
                        var member = __result[i];
                        if (CanSupport(member, __instance)) filtered.Add(member);
                        else changed = true;
                    }

                    // Explicitly selecting a receiver replaces the usual
                    // local-network choice; count the selected donor once.
                    foreach (var link in links.Values)
                    {
                        if (!Valid(link, false) || !Same(link.Target, __instance) ||
                            !link.Source.Active || Same(link.Source, __instance)) continue;
                        bool already = false;
                        for (int i = 0; i < filtered.Count; ++i)
                            if (Same(filtered[i], link.Source)) { already = true; break; }
                        if (!already) { filtered.Add(link.Source); changed = true; }
                    }
                    if (changed) __result = filtered;
                }
                catch (Exception error) { Report(error); }
            }
        }

        [HarmonyPatch(typeof(Board), "Update")]
        private static class DriveCommittedLinks
        {
            [HarmonyPostfix]
            private static void Postfix(Board __instance)
            {
                if (links.Count == 0 && selecting == null) return;
                try
                {
                    if (!InGame || __instance == null || __instance != Board.Instance)
                    {
                        ClearSelection();
                        return;
                    }

                    if (selecting != null)
                    {
                        if (!Live(selecting, __instance) ||
                            selecting.thePlantType != PlantType.ElectricOnion ||
                            !OwnsAim(Mouse.Instance))
                            ClearSelection();
                    }

                    List<IntPtr>? ended = null;
                    foreach (var pair in links)
                    {
                        Link state = pair.Value;
                        if (!Valid(state))
                        {
                            (ended ??= new List<IntPtr>()).Add(pair.Key);
                            continue;
                        }
                        if (!state.Source.Active || Time.deltaTime <= 0f) continue;
                        if (state.Source.theStatus == PlantStatus.Prism_shoot)
                            state.Source.theStatus = PlantStatus.Default;
                        float delta = Time.deltaTime;
                        state.Countdown -= delta;

                        if (state.AwaitImpact)
                        {
                            state.PendingTime -= delta;
                            // The authored native clip fires AnimShoot at .5 s.
                            // Fallback covers a replaced/disabled animator or
                            // missing clip event, with a single impact guard.
                            if (state.PendingTime <= 0f) Zap(state);
                            continue;
                        }
                        if (state.Countdown > 0f) continue;

                        float speed = Mathf.Max(.05f, 1f + state.Source.attributeSpeed);
                        state.Countdown = Mathf.Max(.2f, state.Source.thePlantAttackInterval / speed);
                        state.AwaitImpact = true;
                        state.PendingTime = .65f / speed;
                        var animator = state.Source.anim;
                        if (animator == null)
                        {
                            Zap(state);
                            continue;
                        }
                        animator.Play("Base Layer.shoot", 0, 0f);
                        if (animator.layerCount > 1)
                        {
                            animator.SetLayerWeight(1, 1f);
                            animator.Play("electric.electric", 1, 0f);
                        }
                    }
                    if (ended != null) foreach (IntPtr key in ended)
                    {
                        Release(key, true);
                        Plugin.Logger.LogInfo("[Electronion] Linked target removed or fused; native attacks restored.");
                    }
                }
                catch (Exception error) { Report(error); }
            }
        }

        [HarmonyPatch(typeof(Plant), nameof(Plant.Die))]
        private static class PlantRemoved
        {
            [HarmonyPrefix]
            private static void Prefix(Plant __instance, out IntPtr __state)
            {
                __state = IntPtr.Zero;
                if (__instance == null || (links.Count == 0 && selecting == null)) return;
                IntPtr pointer = __instance.Pointer;
                if (links.ContainsKey(pointer) || (selecting != null && selecting.Pointer == pointer))
                {
                    __state = pointer;
                    return;
                }
                foreach (var link in links.Values)
                    if (link.Target != null && link.Target.Pointer == pointer)
                    { __state = pointer; return; }
            }

            [HarmonyPostfix]
            private static void Postfix(Plant __instance, IntPtr __state)
            {
                if (__state == IntPtr.Zero) return;
                // Other plant mechanics can decline a proposed Die; clear a
                // link only when this removal actually proceeded.
                if (__instance != null && !__instance.dying &&
                    !__instance.waitingDestory && __instance.thePlantHealth > 0) return;
                try
                {
                    if (selecting != null && selecting.Pointer == __state) ClearSelection();
                    Release(__state, false);
                    List<IntPtr>? ended = null;
                    foreach (var pair in links)
                        if (pair.Value.Target.Pointer == __state)
                            (ended ??= new List<IntPtr>()).Add(pair.Key);
                    if (ended != null) foreach (IntPtr key in ended)
                    {
                        Release(key, true);
                        Plugin.Logger.LogInfo("[Electronion] Recipient died; native attacks restored.");
                    }
                }
                catch (Exception error) { Report(error); }
            }
        }

        [HarmonyPatch(typeof(Board), "OnDestroy")]
        private static class BoardCleanup
        {
            [HarmonyPrefix]
            private static void Prefix() { ClearAll(); }
        }

        private static readonly string[] note = {
            "点击电子洋葱，再点击其融合植物，即可指定电击支援目标。指定期间，电子洋葱不再攻击僵尸。再次点击电子洋葱并选择自身，即可解除目标，恢复正常攻击。",
            "Click Electronion, then one of its fusions, to direct its electricity to that plant. Electronion will stop attacking zombies while linked. Click Electronion again and select itself to cancel the link and resume attacking.",
            "Cliquez sur Electronion, puis sur l'une de ses fusions, pour diriger son électricité vers cette plante. Electronion n'attaque plus les zombies tant que la liaison est active. Cliquez à nouveau sur Electronion, puis sélectionnez-le lui-même pour annuler la liaison et reprendre ses attaques."
        };

        // Append to the actual selected entry AFTER the regular translator and
        // nested native text updates; keep native description/statistics/lore,
        // and never accumulate duplicates when opening or changing language.
        private static void AppendAlmanac(AlmanacPlantWindow window)
        {
            try
            {
                if (window == null || window.currentPlantType != PlantType.ElectricOnion ||
                    window.showedPlantIntroduce == null) return;
                string current = window.showedPlantIntroduce.text ?? "";
                foreach (string previous in note)
                    current = current.Replace("\n\n" + previous, "").Replace(previous, "");
                string addition = LocalizationBridge.Select(note[0], note[1], note[2]);
                window.showedPlantIntroduce.text = current.TrimEnd() + "\n\n" + addition;
                window.showedPlantIntroduce.ForceMeshUpdate(false, false);
                if (window.plantTextContent != null)
                    window.plantTextContent.sizeDelta = new Vector2(
                        window.plantTextContent.sizeDelta.x, window.showedPlantIntroduce.preferredHeight);
            }
            catch (Exception error) { Report(error); }
        }

        [HarmonyPatch(typeof(AlmanacPlantWindow), "UpdateText")]
        private static class NativeAlmanacText
        {
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix(AlmanacPlantWindow __instance) => AppendAlmanac(__instance);
        }
        [HarmonyPatch(typeof(AlmanacPlantWindow), "SetPlant")]
        private static class NativeAlmanacSelection
        {
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix(AlmanacPlantWindow __instance) => AppendAlmanac(__instance);
        }
        [HarmonyPatch(typeof(AlmanacPlantWindow), "InitWindow")]
        private static class NativeAlmanacOpen
        {
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix(AlmanacPlantWindow __instance) => AppendAlmanac(__instance);
        }
    }
}
