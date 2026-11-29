using System.IO;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace PlantsPlus.Core
{
    // Pie Pad is a native Lily Pad variant, not a separate plant type.
    internal static class PiePad
    {
        private static Sprite? sprite;

        [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.SetPlant))]
        private static class PumpkinPlaced
        {
            [HarmonyPostfix]
            private static void Postfix(Plant __result)
            {
                if (__result == null || __result.dying || __result.thePlantType != PlantType.Pumpkin)
                    return;

                var plants = Lawnf.Get1x1Plants(__result.thePlantColumn, __result.thePlantRow);
                for (int i = 0; plants != null && i < plants.Count; i++)
                {
                    var support = plants[i];
                    if (support == null || support.dying || support.thePlantType != PlantType.LilyPad)
                        continue;
                    var lily = new LilyPad(support.Pointer);
                    if (lily.theLilyType != PlantType.Pumpkin)
                    {
                        lily.theLilyType = PlantType.Pumpkin;
                        lily.growTime = 0f;
                    }
                    ApplySprite(lily);
                    return;
                }
            }
        }

        [HarmonyPatch(typeof(LilyPad), nameof(LilyPad.MixUpdate))]
        private static class KeepPie
        {
            [HarmonyPrefix]
            private static bool Prefix(LilyPad __instance) =>
                __instance.thePlantType != PlantType.LilyPad || __instance.theLilyType != PlantType.Pumpkin;
        }

        [HarmonyPatch(typeof(LilyPad), nameof(LilyPad.ChangeSprite))]
        private static class PieSprite
        {
            [HarmonyPrefix]
            private static bool Prefix(LilyPad __instance, PlantType __0) =>
                __0 != PlantType.Pumpkin || __instance.thePlantType != PlantType.LilyPad || !ApplySprite(__instance);
        }

        private static bool ApplySprite(LilyPad lily)
        {
            var renderer = lily.r;
            if (renderer == null || renderer.sprite == null) return false;
            if (sprite == null)
            {
                using var asset = typeof(Plugin).Assembly.GetManifestResourceStream("PlantsPlus.Resources.Sprites.pie_pad.png");
                if (asset == null) return false;
                using var bytes = new MemoryStream();
                asset.CopyTo(bytes);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(texture, bytes.ToArray(), true))
                {
                    Object.Destroy(texture);
                    return false;
                }
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                var original = renderer.sprite;
                var pivot = new Vector2(original.pivot.x / original.rect.width, original.pivot.y / original.rect.height);
                float ppu = original.pixelsPerUnit * texture.width / original.rect.width;
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot, ppu);
                sprite.name = "Pie Pad";
                Object.DontDestroyOnLoad(texture);
                Object.DontDestroyOnLoad(sprite);
            }
            renderer.sprite = sprite;
            return true;
        }
    }
}
