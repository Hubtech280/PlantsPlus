namespace PlantsPlus.Plants
{
    internal static class TurnaboutRules
    {
        internal static bool CanBounce(bool turnabout,bool hypnotized)=>turnabout||!hypnotized;
        internal static bool HypnotizeOnBounce(bool turnabout,bool launched,bool hypnotized,float roll)=>
            turnabout&&launched&&!hypnotized&&roll>=0f&&roll<.25f;
    }
    public static class TurnaboutShroom { public const int ID=6058; }
}
