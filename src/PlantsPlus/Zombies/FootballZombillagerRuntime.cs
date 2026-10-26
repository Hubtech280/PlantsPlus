using System;
using System.Collections.Generic;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace PlantsPlus.Zombies
{
    internal static class FootballZombillagerRuntime
    {
        private static int cacheFrame=-1,cacheBoard,recipeCount=-1;
        private static readonly List<Zombie> sources=new();
        private static HashSet<int> marigolds=new();
        internal static void Invalidate(){cacheFrame=-1;cacheBoard=0;sources.Clear();}
        private static bool Live(Zombie z)=>z!=null&&z.Alive&&z.theHealth>0&&!z.isPreview&&z.gameObject.activeInHierarchy;
        internal static bool Boosted(Zombie target)
        {
            if(!Live(target)||!ZombillagerRules.FootballNut((int)target.theZombieType)||Board.Instance==null||GameAPP.theGameStatus!=GameStatus.InGame)return false;
            int board=Board.Instance.gameObject.GetInstanceID();
            if(cacheFrame!=Time.frameCount||cacheBoard!=board)
            {
                sources.Clear();
                foreach(bool hypnotized in new[]{false,true})
                {
                    var all=Lawnf.GetAllZombies(hypnotized);
                    for(int i=0;all!=null&&i<all.Count;i++){var z=all[i];if(Live(z)&&(int)z.theZombieType==FootballZombillager.ID)sources.Add(z);}
                }
                cacheBoard=board;cacheFrame=Time.frameCount;
            }
            // Recheck cached references on every query: death/hypnosis in the
            // same frame must not retain an aura until the next scan.
            return ZombillagerRules.HasSource(ReadSources(),target.isMindControlled);
        }
        private static IEnumerable<AuraSource> ReadSources(){foreach(var z in sources)yield return new AuraSource(Live(z),z!=null&&z.isMindControlled);}
        internal static void RebuildMarigold()
        {
            var recipes=new List<(int,int,int)>();
            if(MixData._recipes!=null)foreach(var recipe in MixData._recipes)recipes.Add(((int)recipe.Key.Item1,(int)recipe.Key.Item2,(int)recipe.Value));
            marigolds=ZombillagerRules.Marigolds(recipes,CustomCore.CustomFusions??new List<(int,int,int)>());
            recipeCount=CustomCore.CustomFusions?.Count??0;
        }
        private static bool Marigold(Plant plant)
        {
            if(recipeCount!=(CustomCore.CustomFusions?.Count??0))RebuildMarigold();
            return plant!=null&&marigolds.Contains((int)plant.thePlantType);
        }
        [HarmonyPatch(typeof(MixData),nameof(MixData.InitMixData))]
        private static class Ancestry{[HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix()=>RebuildMarigold();}
        [HarmonyPatch(typeof(Zombie),"UpdateSpeed")]
        private static class Speed
        {
            [HarmonyPostfix]private static void Postfix(Zombie __instance)
            {if(Boosted(__instance))__instance.theSpeed=ZombillagerRules.Speed(__instance.theSpeed,true);}
        }
        [HarmonyPatch(typeof(Zombie),"AttackPlant")]
        private static class Bite
        {
            [HarmonyPrefix]private static void Prefix(Zombie __instance,Plant __0,out BiteScope? __state)
            {
                __state=null;if(__instance==null||__0==null)return;
                bool personal=(int)__instance.theZombieType==FootballZombillager.ID;
                bool aura=Boosted(__instance);
                if(!personal&&!aura)return;
                int value=ZombillagerRules.BiteDamage(__instance.theAttackDamage,aura,personal,(int)__0.thePlantType,personal&&Marigold(__0));
                if(value==__instance.theAttackDamage)return;
                __state=new BiteScope(()=>__instance.theAttackDamage,v=>{if(__instance!=null)__instance.theAttackDamage=v;},value);
            }
            [HarmonyPostfix]private static void Postfix(BiteScope? __state)=>__state?.Dispose();
            [HarmonyFinalizer]private static Exception? Finalizer(Exception? __exception,BiteScope? __state){__state?.Dispose();return __exception;}
        }
        [HarmonyPatch(typeof(Zombie),"AttackZombie")]
        private static class FriendlyBite
        {
            [HarmonyPrefix]private static void Prefix(Zombie __instance,out BiteScope? __state)
            {
                __state=null;if(!Boosted(__instance))return;
                int damage=ZombillagerRules.BiteDamage(__instance.theAttackDamage,true,false,0,false);
                __state=new BiteScope(()=>__instance.theAttackDamage,v=>{if(__instance!=null)__instance.theAttackDamage=v;},damage);
            }
            [HarmonyPostfix]private static void Postfix(BiteScope? __state)=>__state?.Dispose();
            [HarmonyFinalizer]private static Exception? Finalizer(Exception? __exception,BiteScope? __state){__state?.Dispose();return __exception;}
        }
    }
}
