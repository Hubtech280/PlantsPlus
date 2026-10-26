using System;
using HarmonyLib;
using Il2Cpp;
using PlantsPlus.Plants;
using UnityEngine;
namespace PlantsPlus.Core
{
    internal static class TrioWeeds
    {
        internal sealed class Attack
        {internal Attack? Previous;internal Caltrop Source=null!;internal bool Hit;internal Vector2 Position;internal int Row;}
        [ThreadStatic]private static Attack? current;
        private static int failures;
        internal static bool Metal(Zombie z)
        {
            bool unique=false;var items=z.theUniqueItems;
            for(int i=0;items!=null&&i<items.Count;i++)if(items[i]!=null&&items[i].activeInHierarchy){unique=true;break;}
            return TrioRules.Metal((int)z.theFirstArmorType,z.theFirstArmorHealth,z.theFirstArmor!=null&&z.theFirstArmor.activeInHierarchy,
                (int)z.theSecondArmorType,z.theSecondArmorHealth,z.theSecondArmor!=null&&z.theSecondArmor.activeInHierarchy,(int)z.theUniqueItemType,unique);
        }
        internal static void Report(Exception error){if(failures++<5)Plugin.Logger.LogWarning("[Three fusions] Effect failure isolated: "+error);}
        private static void Finish(Attack attack)
        {
            if(!attack.Hit||attack.Source==null)return;
            try{if(attack.Source.board?.boardAction!=null)NativeTrioEffects.Explosion(attack.Source.board.boardAction,attack.Position,attack.Row,attack.Source.attackDamage);}catch(Exception e){Report(e);}
            if(TrioRules.MiniProc(attack.Hit,UnityEngine.Random.Range(0,100)))try
            {
                var board=attack.Source.board;
                if(board!=null)
                {
                    var position=attack.Source.transform.position;
                    MiniSquashWork.Queue(board.gameObject.GetInstanceID(),attack.Source.thePlantRow,position.x,position.y,Time.frameCount);
                }
            }
            catch(Exception e){Report(e);}
        }
        [HarmonyPatch(typeof(Caltrop),"AnimAttack")]
        private static class ContactScope
        {
            [HarmonyPrefix]private static void Prefix(Caltrop __instance,out Attack? __state)
            {__state=null;if((int)__instance.thePlantType!=BigCrunchweed.ID)return;__state=new Attack{Previous=current,Source=__instance};current=__state;}
            [HarmonyPostfix]private static void Postfix(Attack? __state){if(__state==null)return;try{Finish(__state);}finally{current=__state.Previous;}}
            [HarmonyFinalizer]private static Exception? Finalizer(Exception? __exception,Attack? __state){if(__state!=null)current=__state.Previous;return __exception;}
        }
        [HarmonyPatch(typeof(Caltrop),"OnAttack")]
        private static class ContactHit
        {
            [HarmonyPrefix]private static bool Prefix(Caltrop __instance,Zombie __0)
            {
                int id=(int)__instance.thePlantType;if(id!=Lureweed.ID&&id!=BigCrunchweed.ID)return true;
                if(__0==null||!__0.Alive||__0.isMindControlled)return false;
                var position=(Vector2)__0.transform.position;int row=__0.theZombieRow;
                try
                {
                    int damage=id==Lureweed.ID?TrioRules.LureDamage(__instance.attackDamage,Metal(__0)):__instance.attackDamage;
                    NativeTrioEffects.Damage(__0,__instance,damage,id,DamageType.Shieldless);
                    if(id==BigCrunchweed.ID)
                    {
                        if(current!=null&&current.Source.Pointer==__instance.Pointer){if(!current.Hit){current.Position=position;current.Row=row;}current.Hit=true;}
                        if(__0!=null&&__0.Alive)try{NativeTrioEffects.KnockBack(__0);}catch(Exception e){Report(e);}
                    }
                }
                catch(Exception e){Report(e);}
                return false;
            }
        }
    }
}
