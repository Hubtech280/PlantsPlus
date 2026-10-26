namespace PlantsPlus.Plants
{
    internal enum ShrapnelProc { None, PoisonCloud, BlackHole }
    internal static class ShrapnelRules
    {
        internal static void EnsurePuff<T>(System.Collections.Generic.ICollection<T> registry,T type)
        {if(!registry.Contains(type)) registry.Add(type);}
        internal static ShrapnelProc AfterHit(bool special,bool poisonedBefore,bool aliveBefore,bool deadAfter,int roll) =>
            special && poisonedBefore && aliveBefore && deadAfter
                ? (roll<25 ? ShrapnelProc.BlackHole : ShrapnelProc.PoisonCloud) : ShrapnelProc.None;
        internal static int HitDamage(int damage,bool poisoned,bool modifier) =>
            (int)System.Math.Min(int.MaxValue,(long)System.Math.Max(0,damage)*(poisoned?(modifier?12:4):1));
        internal static bool ShouldSplit(bool modifier,bool diagonal,int hit) => modifier && !diagonal && hit>=1 && hit<=5;
        internal static int SplitDamage(int damage,int hit) =>
            (int)System.Math.Min(int.MaxValue,(long)System.Math.Max(0,damage)*(5+System.Math.Clamp(hit,0,5))/5);
    }
}
