using System;

namespace PlantsPlus.Plants
{
    internal static class ChronoFruitRules
    {
        internal const int BaseDamage=40;
        internal static float ProjectileSize(float authored)=>authored*1.15f;
        internal static int DetectionMask(int live,int prefab,int fallback)=>live!=0?live:prefab!=0?prefab:fallback;
        internal static bool ReticlePixel(float x,float y)
        {
            float radius=MathF.Sqrt(x*x+y*y);
            return MathF.Abs(radius-.91f)<.035f||MathF.Abs(radius-.72f)<.035f||
                (MathF.Abs(x)<.48f&&MathF.Abs(y)<.48f&&MathF.Abs(MathF.Abs(x)-MathF.Abs(y))<.06f);
        }
        internal static int FusionResult(int plant,int ingredient,bool dropped)=>
            dropped?(plant==1093&&ingredient==11?6059:-1):
            ((plant==1093&&ingredient==214)||(plant==214&&ingredient==1093)?6059:-1);
        internal static int PerDirection(int others,bool pumpkin)=>1+Math.Clamp(others,0,pumpkin?8:4);
        internal static bool IsNeighbor(long self,long candidate,int type,bool alive)=>self!=candidate&&type==6059&&alive;
        internal static bool ValidTile(int column,int row,int columns,int rows)=>column>=0&&row>=0&&column<columns&&row<rows;
    }
    // Drives the authored windup even when a native inherited callback never
    // reaches this custom ID. Event and timer share one consumption gate.
    internal sealed class ChronoAttackCycle
    {
        private float cooldown,windup=-1;
        internal bool Ready=>cooldown<=0&&windup<0;
        internal int Tick(float delta,bool target,float interval,float speedAdder)
        {
            if(!float.IsFinite(delta)||delta<=0)return 0;
            float rate=float.IsFinite(speedAdder)?Math.Max(.05f,1+speedAdder):1;
            cooldown-=delta*rate;
            if(windup>=0)
            {
                windup-=delta*rate;
                if(windup<=0){windup=-1;return 2;}
                return 0;
            }
            if(cooldown>0||!target)return 0;
            cooldown=float.IsFinite(interval)&&interval>.45f?interval:1.5f;
            windup=5f/12f;return 1;
        }
        internal bool Signal(){if(windup<0)return false;windup=-1;return true;}
    }
    internal sealed class ChronoFruitClock
    {
        internal float Remaining { get; private set; }
        internal bool Ready=>Remaining<=0;
        internal bool Active=>Remaining>0;
        internal bool TryPlace(bool valid)
        {
            if(!valid||!Ready)return false;
            Remaining=10f;return true;
        }
        internal void Tick(float delta)
        {
            if(float.IsFinite(delta)&&delta>0)Remaining=Math.Max(0,Remaining-delta);
        }
        internal void Cancel()=>Remaining=0;
    }
}
