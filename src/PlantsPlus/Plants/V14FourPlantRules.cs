using System;
using System.Collections.Generic;
namespace PlantsPlus.Plants
{
    internal static class V14FourPlantRules
    {
        internal static bool DeferUntilRegistered(string source)=>
            source.StartsWith("PlantsPlus.Core.SubzeroStarBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.GatlingTricepeaterBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.FrostriwoodBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.DeluxMortarBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.MaizePultBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.SnowyNutBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.DoomLithopsBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.ElectronionTargeting+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.DoctorFirnessence",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.DeadweedBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.SnowweedBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.SnowweedBootstrap",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.StalagmiteShroomBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.StalagmiteShroomBootstrap",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.EndoPeaBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.EndoPeaBootstrap",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.EndoPeaBootstrap",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.EndoXplosionBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.EndofrostBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.FrostMeNotBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.Illuctronion",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.Illuctronion",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.Obsiflower",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.Obsiflower",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.EndoXplosionBootstrap",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.IcebusterBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.IcebusterBootstrap",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.IcyLithopsBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.IcyLithopsBootstrap",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.PyroctronionBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Plants.PyroctronionBootstrap",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.EntranceGrave+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.CharmSunset+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.PayMeNot+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.SunnyBlock+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.LithopsHarvester+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.PumblockSunbuster+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.TectonicNut+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.HypnoCannonBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.RoyalHypno+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.V14FourPlants+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.FlashpointRuntime+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.FlashpointAura+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.StormionRuntime+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.BlizzarnionBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.TrioPlants+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.RainShroomBootstrap+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.FinalPeas+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.Shop.RecipeShop+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.TrioWeeds+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Core.BoltRuntime+",StringComparison.Ordinal) ||
            source.StartsWith("PlantsPlus.Zombies.FootballZombillager",StringComparison.Ordinal);
        internal static int MiniGarlicDamage(int incoming)=>Math.Clamp(incoming,0,10);
        internal static bool InFlashpointArea(int x,int y,int ox,int oy)=>Math.Abs((long)x-ox)<=2 && Math.Abs((long)y-oy)<=2;
        internal static bool ExtraIceSpore(float roll)=>roll>=0f && roll<.2f;
        internal static float AuraBonus(bool active)=>active?.25f:0f;
        internal static int BeforeSiblingIndex(int current,int target,bool sameParent)=>sameParent&&current<target?target-1:target;
        internal static int AfterSiblingIndex(int current,int target,bool sameParent)=>sameParent&&current<=target?target:target+1;
        internal static bool CanPlaceStormion(bool movingExisting,bool hasElectronion)=>movingExisting||hasElectronion;
        internal static int UpgradeSlot(int rowAnchor,int columns,int nativeUpgradeIndex)=>
            rowAnchor<0 || columns<=0 || nativeUpgradeIndex<0 ? -1 : rowAnchor/columns*columns+nativeUpgradeIndex%columns;
        internal static List<T> ThreeDistinct<T,TKey>(IEnumerable<T> candidates,Func<T,bool> valid,Func<T,TKey> key)
        {
            var result=new List<T>();var seen=new HashSet<TKey>();
            foreach(var candidate in candidates)
                if(valid(candidate) && seen.Add(key(candidate))) {result.Add(candidate);if(result.Count==3)break;}
            return result;
        }
        internal static void ResolveStormionHits<T>(IEnumerable<T> hits,Action<T> damage,Action<T> visual,Action<Exception> report)
        {
            foreach(var hit in hits)
            {
                try{damage(hit);}catch(Exception error){report(error);continue;}
                try{visual(hit);}catch(Exception error){report(error);}
            }
        }
        internal static int StormionDamage(int primary,int depth)=>primary<=0?0:depth<=0?primary:Math.Max(1,primary/2);
        internal static List<StormionArc<T>> StormionChains<T,TKey>(IEnumerable<T> primary,IEnumerable<T> candidates,
            Func<T,bool> valid,Func<T,TKey> key,Func<T,T,float> distanceSquared,float radiusSquared)
        {
            var starts=ThreeDistinct(primary,valid,key);var used=new HashSet<TKey>();
            var result=new List<StormionArc<T>>();var pool=new List<T>(candidates);
            // Reserve all direct hits before finding secondary targets.
            for(int branch=0;branch<starts.Count;branch++)
            {used.Add(key(starts[branch]));result.Add(new(starts[branch],starts[branch],branch,0));}
            for(int branch=0;branch<starts.Count;branch++)
            {
                T previous=starts[branch];
                for(int depth=1;depth<=2;depth++)
                {
                    int nearest=-1;float best=float.PositiveInfinity;
                    for(int i=0;i<pool.Count;i++)
                    {
                        var candidate=pool[i];if(!valid(candidate)||used.Contains(key(candidate)))continue;
                        float distance=distanceSquared(previous,candidate);
                        if(distance>=0 && distance<=radiusSquared && distance<best){nearest=i;best=distance;}
                    }
                    if(nearest<0)break;
                    T target=pool[nearest];used.Add(key(target));
                    result.Add(new(previous,target,branch,depth));previous=target;
                }
            }
            return result;
        }
    }
    internal readonly record struct StormionArc<T>(T From,T To,int Branch,int Depth);
    internal sealed class FlashpointDetonation
    {
        private bool used;
        internal bool TryTrigger(bool live,bool scared)
        {if(used || !live || !scared)return false;used=true;return true;}
    }
}
