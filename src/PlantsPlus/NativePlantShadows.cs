using Il2Cpp;
using UnityEngine;

namespace PlantsPlus.Core;

internal static class NativePlantShadows
{
    internal static void RestoreMissingSprites()
    {
        Restore(Plants.SeaBallista.SeaBallistaID, PlantType.SpruceBallista, "plantshadow");
        Restore(Plants.SeaSharpshooter.SeaSharpshooterID, PlantType.SpruceShooter, "Shadow");
        Restore(Plants.PumpkinPodbomber.PumpkinPodbomberID, PlantType.PeaPumpkin, "shadowimage");
        Restore(LithopsHarvester.Lithops, PlantType.Lichen, "Shadow", useDonorMaterial: true);
    }

    private static void Restore(int id, PlantType native, string nodeName, bool useDonorMaterial = false)
    {
        var prefabs = GameAPP.resourcesManager?.plantPrefabs;
        var target = (PlantType)id;
        if (prefabs == null || !prefabs.ContainsKey(target) || !prefabs.ContainsKey(native)) return;

        var donor = Find(prefabs[native], nodeName, true);
        var destination = Find(prefabs[target], nodeName, false);
        if (donor == null || destination == null) return;

        // The Lithops bundle's material renders magenta once its sprite is
        // assigned. Only that renderer needs the native material as well.
        if (useDonorMaterial && donor.sharedMaterial != null)
            destination.sharedMaterial = donor.sharedMaterial;
        destination.sprite = donor.sprite;
    }

    private static SpriteRenderer? Find(GameObject root, string nodeName, bool assigned)
    {
        if (root == null) return null;
        for (int i = 0; i < root.transform.childCount; i++)
        {
            var child = root.transform.GetChild(i);
            if (child.name != nodeName) continue;
            var renderer = child.GetComponent<SpriteRenderer>();
            if (renderer != null && (renderer.sprite != null) == assigned) return renderer;
        }
        return null;
    }
}
