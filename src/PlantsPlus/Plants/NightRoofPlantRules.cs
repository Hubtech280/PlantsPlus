namespace PlantsPlus.Plants
{
    public static class NightRoofPlantRules
    {
        public const int ReelsnareId = 6091;
        public const int BalloonId = 6092;
        public const int HydrogenId = 798;
        public const int MaxMeals = 3;
        public const int ReelsnareCost = 125;
        public const int BalloonCost = 75;
        public const float ReelsnareRecharge = 15f;
        public const float BalloonRecharge = 30f;
        public const float DigestSeconds = 20f;
        public static bool InLureArea(int column, int row, int zombieColumn, int zombieRow)
        {
            int dx=zombieColumn-column, dy=System.Math.Abs(zombieRow-row);
            return dx == 0 ? dy == 0 : dx >= 1 && dx <= 2 && dy <= 2;
        }
        public static int PopDamage(bool airborne) => airborne ? 1200 : 600;
    }
}
