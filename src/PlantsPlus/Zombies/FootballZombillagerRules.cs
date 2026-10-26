using System;
using System.Collections.Generic;
namespace PlantsPlus.Zombies
{
    internal readonly record struct AuraSource(bool Live,bool Hypnotized);
    internal static class ZombillagerRules
    {
        internal static int HeadStage(int health,int maximum,int nativeStage=0)=>health<=0||maximum<=0?-1:
            Math.Max(health<maximum/3?2:health<2L*maximum/3?1:0,Math.Clamp(nativeStage,0,2));
        internal static HashSet<int> Marigolds(IEnumerable<(int left,int right,int result)> native,IEnumerable<(int target,int left,int right)> custom)
        {
            var recipes=new List<(int,int,int)>();
            foreach(var recipe in native)recipes.Add((recipe.result,recipe.left,recipe.right));
            recipes.AddRange(custom);
            var result=Plants.SprucePotLogic.BuildFamily(new[]{31},recipes,-1);result.Remove(31);return result;
        }
        internal static int HalfHealth(int value)=>value<=0?0:Math.Max(1,value/2);
        internal static bool FootballNut(int type)=>type is 109 or 204 or 257 or 304 or 305 or 7000;
        internal static bool HasSource(IEnumerable<AuraSource> sources,bool hypnotized)
        {foreach(var source in sources)if(source.Live&&source.Hypnotized==hypnotized)return true;return false;}
        internal static float Aura(bool source,bool eligible)=>source&&eligible?1.25f:1f;
        internal static float Speed(float nativeSpeed,bool active)=>nativeSpeed*Aura(active,true);
        internal static int BiteDamage(int value,bool aura,bool personal,int plant,bool marigold)
        {
            double target=personal?(plant is 916 or 923?1.4:marigold?1.25:1):1;
            return (int)Math.Min(int.MaxValue,Math.Max(0d,Math.Round(value*(aura?1.25:1)*target,MidpointRounding.AwayFromZero)));
        }
    }
    internal sealed class BiteScope:IDisposable
    {
        private readonly int original;
        private Action<int>? write;
        internal BiteScope(Func<int> read,Action<int> write,int value){original=read();this.write=write;write(value);}
        public void Dispose(){var restore=write;write=null;restore?.Invoke(original);}
    }
}
