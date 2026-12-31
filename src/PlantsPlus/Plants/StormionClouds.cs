using System;
using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;
using PlantsPlus.Plants;

namespace PlantsPlus.Core
{
    // One state machine per plant, three independent authored cloud slots.
    // The local controller owns the body and docked clouds; a visual copy
    // of exactly the dispatched cloud follows its chosen zombie in world space.
    internal sealed class StormionClouds
    {
        private enum Phase { Docked, Queued, Flying, Striking, Returning }

        private sealed class Slot
        {
            internal Transform Anchor = null!;
            internal SpriteRenderer Dock = null!;
            internal bool DockVisible;
            internal GameObject? Visual;
            internal SpriteRenderer? Renderer;
            internal Zombie? Target;
            internal Phase State;
            internal float HitTimer;
        }

        private readonly Prismflower owner;
        private readonly bool cold;
        private readonly int ownerID;
        private readonly IntPtr boardID;
        private readonly Slot?[] slots = new Slot?[3];
        private float scan = .25f, impactTimer, clipTimer;
        private int pendingSlot = -1;
        private bool awaitingEvent, cleared;
        private float launchSpeed = 1f;
        private static int initReports, dispatchReports, returnReports, hitReports, failures;
        private const float Speed = 6f;
        private const float Arrival = .035f;
        private const float CloudGap = .13f;

        internal StormionClouds(Prismflower plant, bool ice)
        {
            owner = plant;
            cold = ice;
            ownerID = plant.gameObject.GetInstanceID();
            boardID = Board.Instance == null ? IntPtr.Zero : Board.Instance.Pointer;
            for (int i = 0; i < slots.Length; ++i)
            {
                var anchor = plant.transform.Find("body/cloud" + (i + 1));
                var sr = anchor == null ? null : anchor.GetComponent<SpriteRenderer>();
                if (anchor == null || sr == null || sr.sprite == null)
                {
                    if (failures++ < 8) Plugin.Logger.LogWarning("[" + Label +
                        "] Authored cloud" + (i + 1) + " is absent; no invented sprite will be used.");
                    continue;
                }
                slots[i] = new Slot { Anchor = anchor, Dock = sr, DockVisible = sr.enabled };
            }
            if (initReports++ < 12) Plugin.Logger.LogInfo("[" + Label + "] Cloud slots initialized | authored=" +
                CountAuthored() + " | independent target/flight/return");
        }

        private string Label => cold ? "Blizzarnion" : "Stormion";
        private int CountAuthored()
        {
            int n = 0;
            foreach (var slot in slots) if (slot != null) n++;
            return n;
        }

        private bool BoardMatches => Board.Instance != null &&
            (boardID == IntPtr.Zero || Board.Instance.Pointer == boardID);

        private bool AliveSource => BoardMatches && owner != null &&
            !owner.dying && !owner.waitingDestory && owner.thePlantHealth > 0 &&
            StormionRuntime.Ours(owner) && V14FourPlants.Live(owner);

        private bool Hostile(Zombie? z)
        {
            return z != null && z.Alive && !z.isMindControlled && !z.isPreview &&
                z.theHealth > 0 && z.board != null && z.board == Board.Instance &&
                z.Team != owner.Team;
        }

        private float AttackSpeed => Mathf.Max(.05f, 1f + owner.attributeSpeed);
        private float AttackInterval => Mathf.Max(.1f, owner.thePlantAttackInterval) / AttackSpeed;

        private bool AnyDocked()
        {
            foreach (var slot in slots)
                if (slot != null && slot.State == Phase.Docked) return true;
            return false;
        }

        private void ReserveTargets()
        {
            // Reserve all free slots against one randomized, de-duplicated
            // pool. Each source can have at most three distinct victims.
            var used = new HashSet<IntPtr>();
            foreach (var slot in slots)
                if (slot != null && slot.Target != null && slot.State != Phase.Docked &&
                    slot.State != Phase.Returning) used.Add(slot.Target.Pointer);
            var candidates = new List<Zombie>();
            var all = Lawnf.GetAllZombies(false);
            for (int i = 0; all != null && i < all.Count; ++i)
            {
                var z = all[i];
                if (Hostile(z) && used.Add(z.Pointer)) candidates.Add(z);
            }
            if (candidates.Count == 0) return;
            foreach (var slot in slots)
            {
                if (slot == null || slot.State != Phase.Docked || candidates.Count == 0) continue;
                int pick = UnityEngine.Random.Range(0, candidates.Count);
                slot.Target = candidates[pick];
                candidates.RemoveAt(pick);
                slot.State = Phase.Queued;
            }
        }

        private bool BeginNextClip()
        {
            for (int i = 0; i < slots.Length; ++i)
            {
                Slot? slot = slots[i];
                if (slot == null || slot.State != Phase.Queued) continue;
                if (!Hostile(slot.Target)) { Dock(slot); continue; }
                pendingSlot = i;
                awaitingEvent = true;
                launchSpeed = AttackSpeed;
                // Both delivered controllers have 1s shoot1/2/3 states and
                // an AnimShoot event at .5s. Explicitly select the slot's
                // authored motion, not the old native single "shoot" state.
                impactTimer = .65f / launchSpeed;
                clipTimer = .95f / launchSpeed;
                var anim = owner.anim;
                string state = "Base Layer.shoot" + (i + 1);
                if (anim != null && anim.HasState(0, Animator.StringToHash(state)))
                {
                    anim.SetFloat("Speed", launchSpeed);
                    anim.Play(state, 0, 0f);
                    if (anim.layerCount > 1)
                    {
                        anim.SetLayerWeight(1, 1f);
                        anim.Play("electric.electric", 1, 0f);
                    }
                }
                else
                {
                    if (failures++ < 8) Plugin.Logger.LogWarning("[" + Label +
                        "] Live controller lacks " + state + "; dispatch keeps single guarded event timeout.");
                }
                return true;
            }
            return false;
        }

        internal void ResolveShot() => ResolveShot(false);

        private void ResolveShot(bool timeout)
        {
            // The controller can emit events during its automatic blend to
            // another state. Only the currently reserved authored slot may
            // consume its own event, once; a mismatched native event leaves
            // the guarded timeout intact.
            if (pendingSlot < 0 || !awaitingEvent || !AliveSource || !owner.Active) return;
            var anim = owner.anim;
            string expected = "Base Layer.shoot" + (pendingSlot + 1);
            if (!timeout && anim != null && anim.HasState(0, Animator.StringToHash(expected)) &&
                !anim.GetCurrentAnimatorStateInfo(0).IsName(expected) &&
                !(anim.IsInTransition(0) && anim.GetNextAnimatorStateInfo(0).IsName(expected))) return;
            awaitingEvent = false;
            Slot? slot = slots[pendingSlot];
            if (slot == null || slot.State != Phase.Queued) return;
            if (!AliveSource || !Hostile(slot.Target)) { Dock(slot); return; }

            try
            {
                var sprite = slot.Dock.sprite;
                if (sprite == null) { Dock(slot); return; }
                var visual = new GameObject(Label + " cloud " + (pendingSlot + 1));
                visual.transform.position = slot.Anchor.position;
                visual.transform.rotation = slot.Anchor.rotation;
                visual.transform.localScale = slot.Anchor.lossyScale;
                var sr = visual.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sharedMaterial = slot.Dock.sharedMaterial;
                sr.color = slot.Dock.color;
                sr.flipX = slot.Dock.flipX;
                sr.flipY = slot.Dock.flipY;
                sr.sortingOrder = slot.Dock.sortingOrder;
                sr.sortingLayerName = "particle" + slot.Target!.theZombieRow;
                slot.Visual = visual;
                slot.Renderer = sr;
                slot.Dock.enabled = false;
                slot.State = Phase.Flying;
                if (dispatchReports++ < 36)
                    Plugin.Logger.LogInfo("[" + Label + "] Cloud dispatched | slot=" +
                        (pendingSlot + 1) + " | target=" + slot.Target.Pointer +
                        " | row=" + slot.Target.theZombieRow);
            }
            catch (Exception error) { Report(error); Dock(slot); }
        }

        private Vector3 Above(Zombie target, Slot slot)
        {
            float height = slot.Renderer != null ? slot.Renderer.bounds.extents.y : .3f;
            Vector3 position;
            if (target.col != null && target.col.enabled)
            {
                Bounds bounds = target.col.bounds;
                position = new Vector3(bounds.center.x, bounds.max.y + height + CloudGap, 0f);
            }
            else position = target.transform.position + new Vector3(0f, 1.1f + height, 0f);
            position.z = slot.Anchor.position.z;
            return position;
        }

        private void Strike(Slot slot)
        {
            var target = slot.Target;
            if (!Hostile(target) || slot.Visual == null) { Return(slot); return; }
            int damage = Math.Max(0, owner.attackDamage);
            if (damage == 0) return;
            try
            {
                long before = target!.theHealth;
                // Proven IL2CPP native virtual damage path used by the
                // existing Stormion. No chain splash or extra pseudo hits.
                NativeFourPlantDamage.Apply(target, owner, damage);
                if (cold && Hostile(target))
                {
                    // Same native cold buildup as the ordinary ice pea:
                    // a hit adds the native cold level; freezing, immunity
                    // and expiry remain under the game's own status rules.
                    try { target.SetCold(10f, 10, false); } catch (Exception error) { Report(error); }
                }
                if (target != null && slot.Visual != null)
                    StormionLightning.ShowCloud(owner, target, slot.Visual.transform, cold);
                try { GameAPP.PlaySound(128, 1f, 1f); } catch (Exception error) { Report(error); }
                if (hitReports++ < 60)
                    Plugin.Logger.LogInfo("[" + Label + "] Cloud hit | target=" +
                        target?.Pointer + " | damage=" + damage + " | HP=" + before +
                        " -> " + (target == null ? 0 : target.theHealth) + " | cold=" + cold);
            }
            catch (Exception error) { Report(error); }
            if (!Hostile(target)) Return(slot);
        }

        private void Return(Slot slot)
        {
            if (slot.State == Phase.Returning) return;
            if (slot.Visual == null) { Dock(slot); return; }
            slot.Target = null;
            slot.State = Phase.Returning;
            if (returnReports++ < 36) Plugin.Logger.LogInfo("[" + Label + "] Cloud returning.");
        }

        private static void Dock(Slot slot)
        {
            if (slot.Visual != null) UnityEngine.Object.Destroy(slot.Visual);
            slot.Visual = null;
            slot.Renderer = null;
            slot.Target = null;
            slot.State = Phase.Docked;
            slot.HitTimer = 0f;
            if (slot.Dock != null) slot.Dock.enabled = slot.DockVisible;
        }

        private void UpdateFlight(Slot slot, float dt)
        {
            if (slot.State == Phase.Queued)
            {
                if (!Hostile(slot.Target)) Dock(slot);
                return;
            }
            if (slot.State == Phase.Docked) return;
            if (slot.Visual == null || slot.Anchor == null) { Dock(slot); return; }
            if (slot.State != Phase.Returning && !Hostile(slot.Target)) Return(slot);

            if (slot.State == Phase.Returning)
            {
                var home = slot.Anchor.position;
                slot.Visual.transform.position = Vector3.MoveTowards(
                    slot.Visual.transform.position, home, Speed * dt);
                if ((slot.Visual.transform.position - home).sqrMagnitude <= Arrival * Arrival)
                {
                    Dock(slot);
                    if (returnReports++ < 36) Plugin.Logger.LogInfo("[" + Label + "] Cloud docked.");
                }
                return;
            }

            var target = slot.Target!;
            var point = Above(target, slot);
            if (slot.Renderer != null) slot.Renderer.sortingLayerName = "particle" + target.theZombieRow;
            if (slot.State == Phase.Flying)
            {
                slot.Visual.transform.position = Vector3.MoveTowards(slot.Visual.transform.position, point, Speed * dt);
                if ((slot.Visual.transform.position - point).sqrMagnitude > Arrival * Arrival) return;
                slot.State = Phase.Striking;
                slot.HitTimer = 0f;
            }

            // Once it arrives, keep the exact world-space offset over the
            // moving zombie rather than repeatedly seeking new victims.
            slot.Visual.transform.position = point;
            slot.HitTimer -= dt;
            if (slot.HitTimer <= 0f)
            {
                slot.HitTimer = AttackInterval;
                Strike(slot);
            }
        }

        private void HoldIdle()
        {
            // Authored controller's idle has an unconditional transition to
            // shoot1. With no reserved cloud, hold the real idle pose rather
            // than letting free-running animation invent a gameplay attack.
            var anim = owner.anim;
            if (anim == null) return;
            var state = anim.GetCurrentAnimatorStateInfo(0);
            if (!state.IsName("Base Layer.idle") || state.normalizedTime >= .80f ||
                anim.IsInTransition(0))
                anim.Play("Base Layer.idle", 0, 0f);
        }

        internal void Tick()
        {
            if (!AliveSource) { Clear(); return; }
            if (GameAPP.theGameStatus != GameStatus.InGame || Time.deltaTime <= 0f) return;
            if (cleared) { cleared = false; scan = .25f; }
            float dt = Time.deltaTime;
            // Do not electrocute while the owner is incapacitated; returning
            // visuals are also suspended until the live plant resumes.
            if (!owner.Active) return;

            foreach (var slot in slots)
            {
                if (slot == null) continue;
                try { UpdateFlight(slot, dt); }
                catch (Exception error) { Report(error); Dock(slot); }
            }

            scan -= dt;
            if (scan <= 0f && AnyDocked())
            {
                scan = AttackInterval;
                ReserveTargets();
            }

            if (pendingSlot >= 0)
            {
                impactTimer -= dt;
                clipTimer -= dt;
                if (awaitingEvent && impactTimer <= 0f) ResolveShot(true);
                if (clipTimer > 0f) return;
                if (awaitingEvent) ResolveShot(true);
                pendingSlot = -1;
                awaitingEvent = false;
            }

            if (!BeginNextClip()) HoldIdle();
        }

        internal void LateTick()
        {
            // Animator may author enabled flags. Keep the dock invisible
            // only while its world-space cloud exists and restore on return.
            foreach (var slot in slots)
            {
                if (slot != null && slot.Dock != null &&
                    (slot.State == Phase.Flying || slot.State == Phase.Striking ||
                     slot.State == Phase.Returning)) slot.Dock.enabled = false;
            }
            if (owner != null) StormionLightning.Tick(owner.gameObject);
        }

        internal void Clear()
        {
            if (cleared) return;
            cleared = true;
            pendingSlot = -1;
            awaitingEvent = false;
            foreach (var slot in slots) if (slot != null) Dock(slot);
            StormionLightning.Clear(ownerID);
        }

        private static void Report(Exception error)
        {
            if (failures++ < 9) Plugin.Logger.LogWarning("[Stormion cloud] Isolated cloud failure: " + error);
        }
    }
}
