using System;
using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlantsPlus.Core
{
    internal static class StormionLightning
    {
        private sealed class Beam
        {
            internal GameObject Root = null!;
            internal Transform Origin = null!;
            internal Zombie Target = null!;
            internal Zombie? Previous;
            internal LineRenderer[] Lines = null!;
            internal ParticleLease? NativeImpact, SourceImpact;
            internal float Remaining = .9f;
        }

        [ThreadStatic] private static Beam? creating;
        private static readonly Dictionary<int, List<Beam>> beams = new();
        private static readonly Color Tint = new(.72f, .89f, .86f, 1f);
        private static int impactTraces, impactErrors;

        // Only capture the checkout made by Prismflower.CreateLine for OUR
        // beam. The point effect remains a pooled native object, not a clone.
        internal static void CaptureImpact(GameObject root)
        {
            var beam = creating;
            if (beam == null || root == null) return;
            try
            {
                if (beam.NativeImpact?.IsValid != true)
                    beam.NativeImpact = ValidLease(root);
            }
            catch (Exception error) { ReportImpactFailure(error); }
        }

        private static ParticleLease? ValidLease(GameObject root)
        {
            var particle = root.GetComponent<Particle>();
            if (particle == null) return null;
            var lease = particle.Lease;
            return lease?.IsValid == true ? lease : null;
        }

        internal static void Show(Prismflower source, Zombie target, int index, Zombie? previousTarget = null)
        {
            if (source.prism == null) return;
            var origin = source.transform.Find("body/cloud" + (index + 1)) ?? source.shoot ?? source.transform;
            var beam = new Beam { Origin = origin, Target = target, Previous = previousTarget };
            var previous = creating;
            creating = beam;
            try
            {
                // In 4.2 CreateLine calls ParticleManager.Spawn directly.
                beam.Root = source.CreateLine(StartAnchor(beam), ZombieAnchor(target), 0f, target.theZombieRow);
            }
            catch { Release(beam); throw; }
            finally { creating = previous; }

            if (beam.Root == null) return;
            try
            {
                beam.Root.name = "StormionLightning";
                beam.Lines = beam.Root.GetComponentsInChildren<LineRenderer>(true);
                foreach (var group in beam.Root.GetComponentsInChildren<SortingGroup>(true))
                    group.sortingLayerName = "particle" + Math.Max(source.thePlantRow, target.theZombieRow);
                // Keep native shader, texture, width and glow. Only this
                // private beam is tinted, never a borrowed particle's material.
                foreach (var line in beam.Lines) { line.useWorldSpace = true; line.positionCount = 2; }
                TrySpawnSourceImpact(beam, source.thePlantRow);
                Paint(beam);
                int key = source.gameObject.GetInstanceID();
                if (!beams.TryGetValue(key, out var owned)) beams[key] = owned = new List<Beam>();
                owned.Add(beam);
            }
            catch { Release(beam); throw; }
        }

        private static void TrySpawnSourceImpact(Beam beam, int sourceRow)
        {
            if (beam.NativeImpact?.IsValid != true) return;
            var previous = creating;
            // Do not attribute this second, mod-requested effect to a native
            // CreateLine scope, including a possible outer nested beam.
            creating = null;
            try
            {
                var spawned = ParticleManager.Instance?.Spawn(
                    ParticleType.ElectricSplat, StartAnchor(beam),
                    beam.Previous != null ? beam.Previous.theZombieRow : sourceRow,
                    true, new Il2CppSystem.Nullable<Quaternion>(), null);
                if (spawned == null) return;
                beam.SourceImpact = ValidLease(spawned);
                if (beam.SourceImpact != null && impactTraces++ < 8)
                    Plugin.Logger.LogInfo("[Stormion] Native ElectricSplat captured; separate source lease acquired.");
            }
            catch (Exception error) { ReportImpactFailure(error); }
            finally { creating = previous; }
        }

        private static void ReportImpactFailure(Exception error)
        {
            if (impactErrors++ < 3)
                Plugin.Logger.LogWarning("[Stormion] ElectricSplat binding failed; retained native effect lifetime: " + error);
        }

        private static Vector3 StartAnchor(Beam beam) => beam.Previous != null ? ZombieAnchor(beam.Previous) : beam.Origin.position;
        private static Vector3 ZombieAnchor(Zombie target) => target.col != null && target.col.enabled
            ? target.col.bounds.center : target.transform.position + new Vector3(0, .75f, 0);

        private static void Paint(Beam beam)
        {
            var start = StartAnchor(beam);
            var end = ZombieAnchor(beam.Target);
            foreach (var line in beam.Lines)
            {
                line.startColor = Tint; line.endColor = Tint;
                line.SetPosition(0, start); line.SetPosition(1, end);
            }
            Follow(beam.NativeImpact, end);
            Follow(beam.SourceImpact, start);
        }

        private static void Follow(ParticleLease? lease, Vector3 position)
        {
            // Particle can already be returned and borrowed by another
            // effect. Only change the transform of this generation.
            if (lease?.IsValid != true) return;
            var particle = lease.Particle;
            if (particle != null) particle.transform.position = position;
        }

        internal static void Tick(GameObject owner)
        {
            int key = owner.GetInstanceID();
            if (!beams.TryGetValue(key, out var owned)) return;
            for (int i = owned.Count - 1; i >= 0; i--)
            {
                var beam = owned[i];
                beam.Remaining -= Time.deltaTime;
                if (beam.Root == null || beam.Origin == null || beam.Target == null || !beam.Target.Alive || beam.Remaining <= 0f)
                { Release(beam); owned.RemoveAt(i); continue; }
                Paint(beam);
            }
            if (owned.Count == 0) beams.Remove(key);
        }

        private static void Release(Beam beam)
        {
            if (beam.Root != null) UnityEngine.Object.Destroy(beam.Root);
            // The native target impact is owned by ParticleManager and
            // retains its normal timer. Explicitly release only our extra
            // effect. ParticleLease.Release itself rechecks the generation.
            try
            {
                if (beam.SourceImpact?.IsValid == true) beam.SourceImpact.Release();
            }
            catch (Exception error) { ReportImpactFailure(error); }
            beam.NativeImpact = beam.SourceImpact = null;
        }

        internal static void Clear(int key)
        {
            if (!beams.TryGetValue(key, out var owned)) return;
            foreach (var beam in owned) Release(beam);
            beams.Remove(key);
        }
    }
}
