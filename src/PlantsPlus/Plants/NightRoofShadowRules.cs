namespace PlantsPlus.Plants
{
    // Match the native plant Shadow SpriteRenderer and project the shadow on
    // the ground between its source and destination lawn rows independently.
    public static class NightRoofShadowRules
    {
        public const int NativeOrder=0;
        public static float GroundY(float current,float target,float traveled,float distanceBefore)
        {
            if(distanceBefore<=0.0001f)return target;
            return current+(target-current)*System.Math.Clamp(traveled/distanceBefore,0f,1f);
        }
    }
}
