namespace PlantsPlus.Plants;

internal static class EradictorDroneRules
{
    internal static float Cooldown(bool release) => release ? 30f : 5f;
    internal static int PointsForKill(bool alreadySmoldering) => alreadySmoldering ? 2 : 1;
    internal static int Damage(bool release, int points) => release
        ? (int)System.Math.Min(int.MaxValue, 1800L + 100L * points) : 300;
    internal static bool InRange(int columns, int rows) =>
        System.Math.Abs(columns) <= 2 && System.Math.Abs(rows) <= 1;
    internal static int BoostDoomDamage(int damage) =>
        (int)System.Math.Min(int.MaxValue, damage + damage / 2L);
    internal static int DamageAgainstDoomed(int damage, bool isDoomFamily) =>
        isDoomFamily ? BoostDoomDamage(damage) : damage;
}
