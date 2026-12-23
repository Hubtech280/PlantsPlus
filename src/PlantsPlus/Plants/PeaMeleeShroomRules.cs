using System;
namespace PlantsPlus.Plants;
internal static class PeaMeleeShroomRules
{
    internal const int FusionPeas = 5;
    internal static int NormalPeas(bool spare, int kills) => spare ? 1 + Math.Clamp(kills, 0, 3) : 1;
    internal static int PleadHealth(int basis, int kills) => Scale(basis, 100d + 5d * kills);
    internal static int PleadDamage(int basis, int kills) => Scale(basis, Math.Max(0d, 100d - 5d * kills));
    internal static int SpareDamage(int basis, int kills) => Scale(basis, 100d + 10d * kills);
    internal static float PleadSpeed(int kills) => 1f + .15f * kills;
    internal static float SpareAttackRate(int kills) => Math.Max(.05f, 1f - .05f * kills);
    private static int Scale(int basis, double percent) =>
        (int)Math.Clamp(Math.Round(basis * percent / 100d, MidpointRounding.AwayFromZero), 0d, int.MaxValue);
}
