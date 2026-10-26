using System;
namespace PlantsPlus.Plants
{
    internal static class RainVisualRules
    {
        internal static bool IsNode(string name)=>name.Equals("spore_ball",StringComparison.OrdinalIgnoreCase)||name.Equals("waterball",StringComparison.OrdinalIgnoreCase)||name.Equals("icecube",StringComparison.OrdinalIgnoreCase);
        internal static bool Active(string name,int charges)=>name.Equals("spore_ball",StringComparison.OrdinalIgnoreCase)||
            (name.Equals("waterball",StringComparison.OrdinalIgnoreCase)?charges<=0:charges>0);
        internal static bool Renderer(string name,int charges)=>Active(name,charges)&&!name.Equals("spore_ball",StringComparison.OrdinalIgnoreCase);
    }
}
