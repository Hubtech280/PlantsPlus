using System;

namespace PlantsPlus.Core
{
    internal static class NightRoofCardPolicy
    {
        // Night Roof is the chapter after native Classic Roof's last level.
        public static bool Unlocked(bool roofComplete)=>roofComplete;
        public static int Cost(int baseCost,bool carbon,int tax)=>Math.Max(0,(baseCost+tax)*(carbon?2:1));
        public static bool AllowCarbon(int id)=>id is not 6051 and not 72103;
        public static bool Mushroom(int id,bool customPuff)=>id>=6000 && (customPuff || id is 6003 or 6028 or 6038 or 6058 or 6061 or 6092 or 6093);
        public static int Column(int id)=>id switch {6024=>0,6032=>1,34=>2,6091=>3,6035=>4,6092=>5,6093=>6,6051=>7,_=>-1};
    }
}
