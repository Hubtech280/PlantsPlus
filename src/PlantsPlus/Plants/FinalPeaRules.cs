using System;
namespace PlantsPlus.Core
{
    internal sealed class FinalPeaCycle
    {
        private readonly int period;private int count;
        public FinalPeaCycle(int period){if(period<1)throw new ArgumentOutOfRangeException(nameof(period));this.period=period;}
        public bool Next(){count=(count+1)%period;return count==0;}
        public int NextType(int normal,int special)=>Next()?special:normal;
        public void Reset(){count=0;}
        public static float RechargeProgress(float full)=>Math.Max(0,full*.85f);
    }
}
