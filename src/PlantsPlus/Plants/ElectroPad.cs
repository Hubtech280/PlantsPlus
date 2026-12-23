using System;
using System.IO;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PlantsPlus.Core;

// A native Lily Pad variant, with the original generator's timing, spawning,
// occupied-tile logic, water support and saved theLilyType. No plant ID or Almanac entry.
internal static class ElectroPad
{
    private static Sprite? sprite;
    private static bool IsLily(LilyPad lily) => lily != null && !lily.dying && lily.thePlantType == PlantType.LilyPad;

    // AllowChange is an image-relative native jump table. Never detour it.
    // Also cover the normal placement path, including a plant placed on a
    // previously converted pad. Never interfere with other plant types.
    [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.SetPlant))]
    private static class ElectronionPlaced
    {
        [HarmonyPostfix]
        private static void Postfix(Plant __result)
        {
            if (__result == null || __result.dying || __result.thePlantType != PlantType.ElectricOnion) return;
            var plants = Lawnf.Get1x1Plants(__result.thePlantColumn, __result.thePlantRow);
            for (int i = 0; plants != null && i < plants.Count; ++i)
            {
                var support = plants[i];
                if (support == null || support.dying || support.thePlantType != PlantType.LilyPad) continue;
                var lily = new LilyPad(support.Pointer);
                if (lily.theLilyType != PlantType.ElectricOnion)
                {
                    lily.theLilyType = PlantType.ElectricOnion;
                    lily.growTime = 0f;
                }
                ApplySprite(lily);
                break;
            }
        }
    }

    // Native AllowChange and ChangeSprite remain untouched by Electro Pad.
    // The existing Pie Pad hook shares MixUpdate; on saved Electro variants,
    // the native sprite switch does not know this type, so restore our art
    // without scanning every tile on every physics tick.
    [HarmonyPatch(typeof(LilyPad), "MixUpdate", new Type[] {})]
    private static class RestoreElectroSprite
    {
        [HarmonyPostfix]
        private static void Postfix(LilyPad __instance)
        {
            if (IsLily(__instance) && __instance.theLilyType == PlantType.ElectricOnion)
                ApplySprite(__instance);
        }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static bool ApplySprite(LilyPad lily)
    {
        var r = lily.r;
        if (r == null || r.sprite == null) return false;
        if (sprite == null)
        {
            using var asset = typeof(Plugin).Assembly.GetManifestResourceStream("PlantsPlus.Resources.Sprites.electro_pad.png");
            if (asset == null) { Plugin.Logger.LogError("[Electro Pad] Sprite resource missing."); return false; }
            using var bytes = new MemoryStream();
            asset.CopyTo(bytes);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(texture, bytes.ToArray(), true))
            { Object.Destroy(texture); return false; }
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var original = r.sprite;
            var pivot = new Vector2(original.pivot.x / original.rect.width, original.pivot.y / original.rect.height);
            float ppu = original.pixelsPerUnit * texture.width / original.rect.width / 1.12f;
            sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot, ppu);
            sprite.name = "Electro Pad";
            Object.DontDestroyOnLoad(texture);
            Object.DontDestroyOnLoad(sprite);
        }
        if (r.sprite != sprite) r.sprite = sprite;
        return true;
    }
}
