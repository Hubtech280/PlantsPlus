using System;
using System.Collections.Generic;
using System.Linq;

namespace PlantsPlus.Core
{
    internal static class NightRoofNativeSandboxOrder
    {
        internal static bool IsAdventureGroup(string name) =>
            name == "\u5192\u9669\u690d\u7269";

        internal static bool TryBuild(
            IReadOnlyList<int> incoming, int snowPresent, IReadOnlyList<int> nightRoof,
            Func<int,int> swapRole, out int[] ordered)
        {
            ordered = incoming.ToArray();
            if (nightRoof.Count != 9 || nightRoof.Distinct().Count() != 9 ||
                nightRoof.Contains(snowPresent))
                return false;

            var native = incoming.Where(id => !nightRoof.Contains(id)).ToList();
            int snow = native.IndexOf(snowPresent);
            if (snow < 8 || native.LastIndexOf(snowPresent) != snow)
                return false;
            int start = snow - 8;
            // SnowPresent is the final card in the native nine-card Snowfield
            // chapter. Refuse an unfamiliar chapter layout rather than moving
            // an arbitrary group of cards.
            if (start % 9 != 0)
                return false;
            native.InsertRange(start, nightRoof);
            ordered = native.Select(swapRole).ToArray();
            return true;
        }
    }
}
