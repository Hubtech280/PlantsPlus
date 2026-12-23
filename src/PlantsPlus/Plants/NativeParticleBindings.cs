using Il2Cpp;
using System;
using UnityEngine;

namespace PlantsPlus.Plants;

internal static class NativeParticleBindings
{
    // Match exact names in the specific stock plant. Never substitute a
    // different emitter, overwrite valid authored assets, or copy its timing.
    internal static bool Restore(GameObject instance, PlantType donorKind, params string[] emitterNames)
    {
        var prefabs = GameAPP.resourcesManager?.plantPrefabs;
        if (instance == null || prefabs == null || !prefabs.ContainsKey(donorKind)) return false;
        var native = prefabs[donorKind];
        if (native == null) return false;

        var donors = native.GetComponentsInChildren<ParticleSystemRenderer>(true);
        var targets = instance.GetComponentsInChildren<ParticleSystemRenderer>(true);
        bool complete = true;
        foreach (var name in emitterNames)
        {
            ParticleSystemRenderer? donor = null, target = null;
            foreach (var renderer in donors)
            {
                if (renderer == null || !string.Equals(renderer.name, name, StringComparison.Ordinal)) continue;
                if (donor != null) { donor = null; break; }
                donor = renderer;
            }
            foreach (var renderer in targets)
            {
                if (renderer == null || !string.Equals(renderer.name, name, StringComparison.Ordinal)) continue;
                if (target != null) { target = null; break; }
                target = renderer;
            }
            if (donor == null || target == null || !RestoreEmitter(donor, target))
                complete = false;
        }
        return complete;
    }

    private static bool RestoreEmitter(ParticleSystemRenderer donor, ParticleSystemRenderer target)
    {
        if (!Usable(target.sharedMaterial))
        {
            if (!Usable(donor.sharedMaterial)) return false;
            target.sharedMaterial = donor.sharedMaterial;
        }
        if (target.trailMaterial == null && donor.trailMaterial != null)
            target.trailMaterial = donor.trailMaterial;

        var src = donor.GetComponent<ParticleSystem>();
        var dst = target.GetComponent<ParticleSystem>();
        if (dst == null || src == null) return false;
        var from = src.textureSheetAnimation;
        var to = dst.textureSheetAnimation;
        if (to.spriteCount == 0) return from.spriteCount == 0;
        bool complete = true;
        for (int i = 0; i < to.spriteCount; i++)
        {
            if (to.GetSprite(i) != null) continue;
            var sprite = i < from.spriteCount ? from.GetSprite(i) : null;
            if (sprite == null) { complete = false; continue; }
            to.SetSprite(i, sprite);
        }
        return complete;
    }

    private static bool Usable(Material? material) => material != null && material.shader != null
        && material.shader.isSupported && !material.shader.name.Contains("Error");
}
