namespace PlantsPlus.Core
{
    internal static class RoyalHypnoRules
    {
        // -2: untouched native recipe; -1: explicitly removed conversion.
        internal static int Recipe(int a,int b)
        {
            if(a==8&&b==8)return 6061;
            if((a==1450&&b==6061)||(b==1450&&a==6061))return 900;
            if((a==917&&b==31)||(b==917&&a==31))return 900;
            if((a==917&&b==8)||(b==917&&a==8))return -1;
            return -2;
        }
        internal static int Damage(int damage,bool marked,bool hypnotized,bool fixedDamage)
            =>marked&&hypnotized&&!fixedDamage&&damage>0?damage/2+damage%2:damage;
        internal static int Payment(int money,bool created)=>money>=5000&&created?5000:0;
        internal static int ShadowOrder(int[] visualOrders)
        {
            int minimum=short.MaxValue;
            foreach(int order in visualOrders)minimum=System.Math.Min(minimum,order);
            return visualOrders.Length==0?-1:System.Math.Max(short.MinValue,minimum-1);
        }
    }
}
