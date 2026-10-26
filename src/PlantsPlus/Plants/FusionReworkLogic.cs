namespace PlantsPlus.Plants
{
    internal static class ReworkCompatibility
    {
        internal static bool TryReadTranslated<T>(object? cache,int id,out T? entry) where T:class
        {
            entry=null;
            return cache is System.Collections.Generic.IDictionary<int,T> dictionary && dictionary.TryGetValue(id,out entry);
        }
        internal static bool AllowImpact(bool listed,bool registeredSpawn,bool playing,bool usable) => (listed || registeredSpawn) && playing && usable;
        internal static string ComposeInfo(string original,string? replacement,string note) =>
            (replacement??original)+(string.IsNullOrEmpty(note)?"":"\n\n<color=#8B0000>"+note+"</color>");
    }
    internal sealed class SunnyReserve
    {
        internal int Stored { get; private set; }
        private float elapsed;
        private bool halfReleased;
        private int pending;
        private bool pendingNeedsFear;
        internal void AddCycle() { Stored=System.Math.Min(500,Stored+25); }
        internal int RequestRelease(float seconds,bool scared)
        {
            elapsed+=System.Math.Max(0,seconds);
            if(scared) {pending=Stored;pendingNeedsFear=true;}
            else
            {
                if(pendingNeedsFear) {pending=0;pendingNeedsFear=false;}
                if(pending==0 && !halfReleased && (Stored>=500 || elapsed>=25) && Stored>1)
                {
                    pending=Stored/2;
                    halfReleased=true;
                }
            }
            return pending;
        }
        internal void CommitRelease(int created)
        {
            int paid=System.Math.Min(System.Math.Max(0,created),System.Math.Min(pending,Stored));
            Stored-=paid;
            pending-=paid;
            if(Stored==0) { elapsed=0; halfReleased=false; pendingNeedsFear=false; }
        }
    }
    internal static class FusionReworkRules
    {
        internal static System.Collections.Generic.HashSet<int> AloeFamily(System.Collections.Generic.IEnumerable<int> roots,System.Collections.Generic.IEnumerable<(int result,int left,int right)> recipes)
        {
            var family=new System.Collections.Generic.HashSet<int>(roots);bool changed;
            do {changed=false;foreach(var r in recipes)if(family.Contains(r.left)||family.Contains(r.right))changed|=family.Add(r.result);}while(changed);
            return family;
        }
        internal static bool InStunArea(int x,int y,int otherX,int otherY) =>
            System.Math.Abs(x-otherX)<=1 && System.Math.Abs(y-otherY)<=1;
        internal static bool ProtectPot(bool pot,bool upperUncrushable,bool upperLive) => pot && upperUncrushable && upperLive;
        internal static bool BlockBlizzard(bool blizzard,bool snowPlant) => blizzard && snowPlant;
        internal static float IceDamageBonus(int current,int baseline,bool supported) => supported && baseline>0 ? System.Math.Max(0,(float)current/baseline) : 0;
        internal static int AddCharge(int current) => current<int.MaxValue ? current+1 : current;
    }
    internal sealed class IcePotChargeClock
    {
        private double elapsed;
        internal int Advance(float delta,bool running,bool target)
        {
            if(!target){elapsed=0;return 0;}
            if(!running||!float.IsFinite(delta)||delta<=0)return 0;
            elapsed+=delta;
            int pulses=(int)System.Math.Min(int.MaxValue,System.Math.Floor(elapsed/5d));
            elapsed%=5d;return pulses;
        }
    }
}
