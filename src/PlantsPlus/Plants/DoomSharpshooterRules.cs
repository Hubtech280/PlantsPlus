namespace PlantsPlus.Plants;
internal static class DoomSharpshooterRules
{
    internal const int DoomDamage = 1800;
    internal static bool ShouldExplode(float roll) => roll >= 0f && roll < .15f;
}
