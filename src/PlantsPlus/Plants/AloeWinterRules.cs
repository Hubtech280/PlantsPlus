namespace PlantsPlus.Core
{
    internal static class AloeWinterRules
    {
        internal static bool IsCharged(bool nativeBigWater, bool nativeBigIce) => nativeBigWater || nativeBigIce;
    }
}
