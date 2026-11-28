using System;
using System.Collections.Generic;
namespace PlantsPlus.Plants
{
    internal static class TrioRules
    {
        internal static bool ContactTag(bool original,int id)=>original || id is 6052 or 6053;
        internal static bool Metal(int first,int firstHp,bool firstPresent,int second,int secondHp,bool secondPresent,int unique,bool uniquePresent)=>
            (firstPresent && firstHp>0 && first is 2 or 4 or 7 or 8 or 10) ||
            (secondPresent && secondHp>0 && second is 1 or 3 or 6) ||
            (uniquePresent && unique is >=1 and <=5);
        internal static int LureDamage(int damage,bool metal)=>(int)Math.Min(int.MaxValue,Math.Max(0L,damage)*(metal?2L:1L));
        internal static bool MiniProc(bool hit,int roll)=>hit && roll>=0 && roll<35;
        internal static bool BoltProc(int roll)=>roll>=0 && roll<20;
        internal static T? Nearest<T,TKey>(IEnumerable<T> targets,TKey source,Func<T,TKey> key,Func<T,bool> valid,Func<T,float> distanceSquared,float radiusSquared) where T:class
        {
            T? result=null;float nearest=float.PositiveInfinity;
            foreach(var target in targets){
                if(!valid(target) || EqualityComparer<TKey>.Default.Equals(key(target),source))continue;
                float distance=distanceSquared(target);
                if(distance>=0 && distance<=radiusSquared && distance<nearest){nearest=distance;result=target;}
            }
            return result;
        }
    }
    internal readonly record struct MiniSpawnRequest(int Board,int Row,float X,float Y,int Frame);
    internal sealed class MiniSpawnQueue
    {
        private readonly Queue<MiniSpawnRequest> pending=new();
        internal void Enqueue(MiniSpawnRequest request)=>pending.Enqueue(request);
        internal void Clear()=>pending.Clear();
        internal void Drain(int board,int frame,Action<MiniSpawnRequest> spawn,Action<Exception> report)
        {
            int count=pending.Count;
            for(int i=0;i<count;i++)
            {
                var request=pending.Dequeue();
                if(request.Board!=board)continue;
                if(request.Frame>=frame){pending.Enqueue(request);continue;}
                try{spawn(request);}catch(Exception error){report(error);}
            }
        }
    }
    internal sealed class TrioImpact
    {
        private bool consumed;
        internal bool Consumed=>consumed;
        internal void Reset()=>consumed=false;
        internal bool TryConsume(){if(consumed)return false;consumed=true;return true;}
    }
}
