using System;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace PlantsPlus.Core
{
    // CustomizeLib's own skin.json is the source of truth. Only replay the
    // exact published custom slot, never a native or another mod's selection.
    internal static class SkinChoiceFile
    {
        internal static bool MatchesPublished(string file, string plantName, int plantId,
            int publishedIndex, int prefabCount, int previewCount)
        {
            if (publishedIndex <= 0 || prefabCount != previewCount ||
                publishedIndex >= prefabCount || !File.Exists(file)) return false;
            using var json = JsonDocument.Parse(File.ReadAllText(file));
            if (json.RootElement.ValueKind != JsonValueKind.Object) return false;
            string numeric = plantId.ToString(CultureInfo.InvariantCulture);
            foreach (var item in json.RootElement.EnumerateObject())
                if ((item.Name.Equals(plantName, StringComparison.OrdinalIgnoreCase) || item.Name == numeric) &&
                    item.Value.ValueKind == JsonValueKind.Number && item.Value.TryGetInt32(out int saved))
                    return saved == publishedIndex;
            return false;
        }
    }
}
