using System;
namespace PlantsPlus.Core
{
    internal static class HypnoCannonRules
    {
        internal static int PositionType(int type)=>type==6062?1120:type;
        internal static float VisualScale(float current,float target)=>
            !float.IsFinite(current)||!float.IsFinite(target)||current<=.00001f||target<=.00001f?1f:target/current;
        internal static int Count(int survivors)=>survivors<=0?0:(int)(((long)survivors*3+2)/4);
        internal static bool Eligible(int column,int row,int centerColumn,int centerRow,bool alive,bool friendly)=>
            alive&&!friendly&&Math.Abs((long)column-centerColumn)<=1&&Math.Abs((long)row-centerRow)<=1;
        internal static int[] Select(int survivors,Func<int,int,int> range)
        {
            var pool=new int[Math.Max(0,survivors)];for(int i=0;i<pool.Length;i++)pool[i]=i;
            var chosen=new int[Count(survivors)];
            for(int i=0;i<chosen.Length;i++)
            {int next=range(i,pool.Length);(pool[i],pool[next])=(pool[next],pool[i]);chosen[i]=pool[i];}
            return chosen;
        }
    }
}
