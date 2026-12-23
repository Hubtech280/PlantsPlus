using System;
namespace PlantsPlus.Core
{
    internal static class HexMagnetRules
    {
        internal const int SlotCount = 6;
        internal const float CooldownMultiplier = 0.75f;
        internal static bool Near(int column, int row, int otherColumn, int otherRow) =>
            (column != otherColumn || row != otherRow) &&
            Math.Abs(column - otherColumn) <= 1 && Math.Abs(row - otherRow) <= 1;
    }
}
