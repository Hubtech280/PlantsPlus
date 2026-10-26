namespace PlantsPlus.Core
{
    internal static class RoofPotPolicy
    {
        // A veto only: never turn a native obstacle/occupancy rejection into success.
        internal static bool Filter(bool allowed, int scene, bool family,
            bool potCard, bool familyFusion, bool hasPot) => allowed &&
                ((scene != 4 && scene != 5) || family || potCard || familyFusion || hasPot);
    }
}
