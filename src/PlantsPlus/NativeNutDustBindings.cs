using Il2Cpp;
using UnityEngine;

namespace PlantsPlus.Core;

/// <summary>Restores only stripped native crack-particle references on known authored prefabs.</summary>
internal static class NativeNutDustBindings
{
    private static readonly string[] TallNutPaths = { "tnf2/NutDust", "tnf3/NutDust" };
    private static readonly string[] PumpkinPaths = { "pumpkin_damage1/NutDust", "pumpkin_damage2/NutDust" };
    private static readonly string[] ObsidianPaths = { "Wallnut_cracked1/NutDust", "Wallnut_cracked2/NutDust" };

    internal static void OnGameInit()
    {
        RestoreRegistered(EntranceGrave.Entrance, PlantType.TallNut, TallNutPaths);
        RestoreRegistered(Plants.LotusPumpkin.LotusPumpkinID, PlantType.Pumpkin, PumpkinPaths);
        RestoreRegistered(PumblockSunbuster.Pumblock, PlantType.Pumpkin, PumpkinPaths);
        RestoreRegistered(Plants.PumpkinPodbomber.PumpkinPodbomberID, PlantType.PeaPumpkin, PumpkinPaths);
        RestoreRegistered(Plants.WitchfirePumpkin.WitchfirePumpkinID, PlantType.JalaPumpkin, PumpkinPaths);
    }

    /// <summary>The selected stock and authored skin prefabs are explicit; never alter skin indices.</summary>
    internal static void RestoreExcavator(GameObject? destinationSkin, GameObject? stockObsidian)
    {
        Restore(destinationSkin, stockObsidian, ObsidianPaths);
    }

    private static void RestoreRegistered(int id, PlantType nativeType, string[] paths)
    {
        var prefabs = GameAPP.resourcesManager?.plantPrefabs;
        if (prefabs == null || !prefabs.TryGetValue((PlantType)id, out var custom) ||
            !prefabs.TryGetValue(nativeType, out var native))
            return;

        Restore(custom, native, paths);
    }

    private static void Restore(GameObject? destination, GameObject? donor, string[] paths)
    {
        if (destination == null || donor == null || destination == donor)
            return;

        int restoredMaterials = 0, restoredFrames = 0;
        foreach (var path in paths)
        {
            var targetNode = destination.transform.Find(path);
            var donorNode = donor.transform.Find(path);
            if (targetNode == null || donorNode == null)
                continue;

            var targetParticles = targetNode.GetComponent<ParticleSystem>();
            var donorParticles = donorNode.GetComponent<ParticleSystem>();
            var targetRenderer = targetNode.GetComponent<ParticleSystemRenderer>();
            var donorRenderer = donorNode.GetComponent<ParticleSystemRenderer>();
            if (targetParticles == null || donorParticles == null ||
                targetRenderer == null || donorRenderer == null)
                continue;

            var targetSheet = targetParticles.textureSheetAnimation;
            var donorSheet = donorParticles.textureSheetAnimation;
            if (targetSheet.spriteCount == 0 || targetSheet.spriteCount != donorSheet.spriteCount)
                continue;

            // Preserve layout, material when authored, nonempty authored frames, and emission timing.
            var stockMaterial = donorRenderer.sharedMaterial;
            if (targetRenderer.sharedMaterial == null && stockMaterial != null)
            {
                targetRenderer.sharedMaterial = stockMaterial;
                restoredMaterials++;
            }

            for (int i = 0; i < targetSheet.spriteCount; i++)
            {
                if (targetSheet.GetSprite(i) != null)
                    continue;
                var stockSprite = donorSheet.GetSprite(i);
                if (stockSprite != null)
                {
                    targetSheet.SetSprite(i, stockSprite);
                    restoredFrames++;
                }
            }
        }

        if (restoredMaterials != 0 || restoredFrames != 0)
            Plugin.Logger.LogInfo($"[NutDust] {destination.name}: restored {restoredMaterials} materials and {restoredFrames} missing sprite frames from {donor.name}.");
    }
}
