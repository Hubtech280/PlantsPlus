using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;
using PlantsPlus.Plants;

namespace PlantsPlus.Core
{
    internal static class StormionRuntime
    {
        private static int damageTraces,reportedFailures;
        internal static bool Ours(Plant plant)=>plant!=null&&(int)plant.thePlantType==Stormion.ID;
        internal static List<Zombie> Targets(Plant source)
        {
            var candidates=new List<Zombie>();var zombies=Lawnf.GetAllZombies(false);
            for(int i=0;zombies!=null&&i<zombies.Count;i++)
            {
                var z=zombies[i];
                if(z!=null&&z.Alive&&!z.isMindControlled&&z.theHealth>0&&
                    V14FourPlantRules.InFlashpointArea(source.thePlantColumn,source.thePlantRow,Lawnf.GetColumnFromX(z.transform.position.x),z.theZombieRow))candidates.Add(z);
            }
            candidates.Sort((a,b)=>(a.transform.position-source.transform.position).sqrMagnitude.CompareTo((b.transform.position-source.transform.position).sqrMagnitude));
            return V14FourPlantRules.ThreeDistinct(candidates,z=>z!=null&&z.Alive&&!z.isMindControlled,z=>z.Pointer);
        }
        internal static void Hit(Prismflower source)
        {
            if(!V14FourPlants.Live(source))return;
            var targets=Targets(source);
            var pool=new List<Zombie>();var all=Lawnf.GetAllZombies(false);
            for(int i=0;all!=null && i<all.Count;i++)if(Hostile(all[i]))pool.Add(all[i]);
            var hits=V14FourPlantRules.StormionChains(targets,pool,Hostile,z=>z.Pointer,
                (a,b)=>((Vector2)a.transform.position-(Vector2)b.transform.position).sqrMagnitude,
                Icytronion.ChainRadius*Icytronion.ChainRadius);
            V14FourPlantRules.ResolveStormionHits(hits,hit=>
            {
                if(!Hostile(hit.To))return;
                int damage=V14FourPlantRules.StormionDamage(source.attackDamage,hit.Depth);
                long before=hit.To.theHealth;
                NativeFourPlantDamage.Apply(hit.To,source,damage);
                if(damageTraces++<18)Plugin.Logger.LogInfo("[Stormion] Hit | branch="+hit.Branch+" | depth="+hit.Depth+
                    " | damage="+damage+" | HP="+before+" -> "+hit.To.theHealth);
            },hit=>StormionLightning.Show(source,hit.To,hit.Branch,hit.Depth==0?null:hit.From),ReportFailure);
            if(targets.Count>0)
                try{GameAPP.PlaySound(128,1f,1f);}catch(Exception error){ReportFailure(error);}
        }
        private static bool Hostile(Zombie target)=>target!=null && target.Alive && !target.isMindControlled && target.theHealth>0;
        private static void ReportFailure(Exception error)
        {if(reportedFailures++<3)Plugin.Logger.LogWarning("[Stormion] Hit/effect failure isolated; other targets continue: "+error);}
        [HarmonyPatch(typeof(Prismflower),"SearchZombieUpdate")]
        private static class Search
        { [HarmonyPrefix] private static bool Prefix(Prismflower __instance)=>!Ours(__instance); }
        [HarmonyPatch(typeof(ParticleManager), nameof(ParticleManager.Spawn), new[]
        {
            typeof(ParticleType), typeof(Vector3), typeof(int), typeof(bool),
            typeof(Il2CppSystem.Nullable<Quaternion>), typeof(Transform)
        })]
        private static class LightningImpact
        {
            [HarmonyPostfix]
            private static void Postfix(ParticleType __0, GameObject __result)
            {
                if (__0 == ParticleType.ElectricSplat)
                    StormionLightning.CaptureImpact(__result);
            }
        }
        [HarmonyPatch(typeof(Prismflower),"AnimShoot")]
        private static class Shoot
        {
            [HarmonyPrefix] private static bool Prefix(Prismflower __instance)
            {if(!Ours(__instance))return true;var runtime=__instance.GetComponent<Stormion>();if(runtime!=null)runtime.ResolveShot();return false;}
        }
        [HarmonyPatch(typeof(CreatePlant),nameof(CreatePlant.CheckBox))]
        private static class UpgradeOnly
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)]
            private static void Postfix(int theBoxColumn,int theBoxRow,PlantType theSeedType,ref bool __result)
            {
                if((int)theSeedType!=Stormion.ID || !__result)return;
                var moving=Mouse.Instance?.thePlantOnGlove;
                bool relocating=moving!=null && Ours(moving);
                bool parent=false;var plants=Lawnf.Get1x1Plants(theBoxColumn,theBoxRow);
                for(int i=0;plants!=null&&i<plants.Count;i++)if(plants[i]!=null&&plants[i].thePlantType==PlantType.ElectricOnion&&V14FourPlants.Live(plants[i]))parent=true;
                __result=V14FourPlantRules.CanPlaceStormion(relocating,parent);
            }
        }
    }
}
namespace PlantsPlus.Plants
{
    public sealed class Stormion:MonoBehaviour
    {
        public const int ID=6051;
        private float remaining=.25f,pendingTime;
        private bool pending;
        public Stormion(IntPtr ptr):base(ptr){}
        public void Start()
        {
            Core.V14FourPlants.Configure(gameObject);
            var plant=GetComponent<Prismflower>();var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(plant!=null&&prefabs!=null&&prefabs.ContainsKey(PlantType.ElectricOnion))
            {var native=prefabs[PlantType.ElectricOnion].GetComponent<Prismflower>();if(native!=null)plant.prism=native.prism;}
        }
        public void Update()
        {
            var plant=GetComponent<Prismflower>();
            if(!Core.V14FourPlants.Live(plant)||!plant.Active||GameAPP.theGameStatus!=GameStatus.InGame||Time.deltaTime<=0)return;
            remaining-=Time.deltaTime;
            if(pending){pendingTime-=Time.deltaTime;if(pendingTime<=0)ResolveShot();return;}
            if(remaining>0)return;
            if(Core.StormionRuntime.Targets(plant).Count==0){remaining=.2f;return;}
            pending=true;pendingTime=.65f;remaining=Math.Max(.1f,plant.thePlantAttackInterval)/Math.Max(.01f,1f+plant.attributeSpeed);
            if(plant.anim!=null){plant.anim.Play("Base Layer.shoot",0,0f);if(plant.anim.layerCount>1){plant.anim.SetLayerWeight(1,1f);plant.anim.Play("electric.electric",1,0f);}}
        }
        public void ResolveShot()
        {if(!pending)return;pending=false;var plant=GetComponent<Prismflower>();if(plant!=null)Core.StormionRuntime.Hit(plant);}
        public void OnDestroy()=>Core.StormionLightning.Clear(gameObject.GetInstanceID());
        public void LateUpdate()=>Core.StormionLightning.Tick(gameObject);
    }
}
