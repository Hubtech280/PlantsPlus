using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using PlantsPlus.Plants;
using UnityEngine;
namespace PlantsPlus.Core
{
    internal static class BoltRuntime
    {
        internal static bool Hostile(Zombie z)=>z!=null&&z.Alive&&!z.isMindControlled&&z.theHealth>0;
        internal static void Impact(Bullet source,Zombie target)
        {
            var position=target.ColliderCenter;
            // Native puff HitZombie handles primary damage and pool return.
            // The supplied Electricity animation is also used as the impact.
            try{ShowImpact(position,target.theZombieRow);}catch(Exception e){TrioWeeds.Report(e);}
            if(!TrioRules.BoltProc(UnityEngine.Random.Range(0,100)))return;
            var candidates=new List<Zombie>();var all=Lawnf.GetAllZombies(false);
            for(int i=0;all!=null&&i<all.Count;i++)if(Hostile(all[i]))candidates.Add(all[i]);
            var secondary=TrioRules.Nearest(candidates,target.Pointer,z=>z.Pointer,Hostile,z=>((Vector2)z.ColliderCenter-(Vector2)position).sqrMagnitude,1.6f*1.6f);
            if(secondary==null)return;
            // Never let an optional effect prevent chain damage.
            try{NativeTrioEffects.Damage(secondary,source,source.Damage,BoltShroom.ID,DamageType.Normal);}catch(Exception e){TrioWeeds.Report(e);}
            try{IcytronionBootstrap.SpawnZombieLightning(target,secondary);ShowImpact(secondary.ColliderCenter,secondary.theZombieRow);}catch(Exception e){TrioWeeds.Report(e);}
        }
        private static void ShowImpact(Vector3 position,int row)
        {
            var template=TrioPlants.ElectricImpact;if(template==null)return;
            var root=new GameObject("Bolt electrical impact");root.transform.position=position;
            var electric=UnityEngine.Object.Instantiate(template,root.transform);electric.name="Electricity";electric.transform.localPosition=Vector3.zero;electric.SetActive(true);
            // Preserve the authored path Electricity in the clip by putting
            // the animator on a clean wrapper, never cloning a live Bullet.
            if(TrioPlants.ElectricImpactController!=null)root.AddComponent<Animator>().runtimeAnimatorController=TrioPlants.ElectricImpactController;
            foreach(var sprite in root.GetComponentsInChildren<SpriteRenderer>(true)){sprite.sortingLayerName="particle"+row;sprite.sortingOrder=30;}
            UnityEngine.Object.Destroy(root,.45f);
        }
        [HarmonyPatch(typeof(Cabbage),"GetBulletType")]
        private static class ProjectileType
        {[HarmonyPostfix]private static void Postfix(Cabbage __instance,ref BulletType __result){if((int)__instance.thePlantType==BoltShroom.ID)__result=(BulletType)BoltProjectile.ID;}}
        [HarmonyPatch(typeof(Bullet_puff),"HitZombie")]
        private static class ImpactHit
        {
            [HarmonyPrefix]private static bool Prefix(Bullet_puff __instance,Zombie __0)
            {
                if((int)__instance.theBulletType!=BoltProjectile.ID||!Hostile(__0))return true;
                var marker=__instance.GetComponent<BoltProjectile>();if(marker==null)return true;
                if(!marker.Consume())return false;
                try{Impact(__instance,__0);}catch(Exception e){TrioWeeds.Report(e);}
                return true;
            }
        }
        [HarmonyPatch(typeof(Bullet_puff),"HitLand")]
        private static class Land
        {
            [HarmonyPrefix]private static bool Prefix(Bullet_puff __instance)
            {
                if((int)__instance.theBulletType!=BoltProjectile.ID)return true;
                var marker=__instance.GetComponent<BoltProjectile>();var target=__instance.targetZombie;
                if(marker==null||marker.Consumed)return true;
                if(Hostile(target)&&target.theZombieRow==__instance.theBulletRow&&Mathf.Abs(target.ColliderCenter.x-__instance.transform.position.x)<=1f)
                {__instance.HitZombie(target);return false;}
                marker.Consume();return true;
            }
        }
    }
}
namespace PlantsPlus.Plants
{
    public sealed class BoltProjectile:MonoBehaviour
    {
        public const int ID=8054;
        private readonly TrioImpact impact=new();
        internal bool Consumed=>impact.Consumed;
        public BoltProjectile(IntPtr ptr):base(ptr){}
        public void OnEnable()=>impact.Reset();
        internal bool Consume()=>impact.TryConsume();
    }
}
