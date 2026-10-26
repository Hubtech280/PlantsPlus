using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;
using PlantsPlus.Plants;

namespace PlantsPlus.Core
{
    internal static class FlashpointRuntime
    {
        [ThreadStatic] private static PeaScaredy? shooting;
        private sealed class State { internal readonly FlashpointDetonation Detonation=new(); internal bool Fear; }
        private static readonly Dictionary<int,State> states=new();
        internal static void Init(GameObject obj){V14FourPlants.Configure(obj);states[obj.GetInstanceID()]=new State();}
        internal static void Forget(GameObject obj)=>states.Remove(obj.GetInstanceID());
        internal static void RequestFear(GameObject obj){if(states.TryGetValue(obj.GetInstanceID(),out var state))state.Fear=true;}
        internal static void Tick(GameObject obj)
        {
            var plant=obj.GetComponent<PeaScaredy>();
            if(!V14FourPlants.Live(plant)||!plant.Active||GameAPP.theGameStatus!=GameStatus.InGame||Time.deltaTime<=0||!states.TryGetValue(obj.GetInstanceID(),out var state))return;
            if(plant.PumpkinType!=PlantType.ScaredyPumpkin)plant.GetNearZombies();
            bool scared=state.Fear || (plant.anim!=null&&plant.anim.GetBool("NearZombie"));
            if(state.Detonation.TryTrigger(true,scared))Detonate(plant);
        }
        internal static bool Ours(Plant p)=>p!=null && (int)p.thePlantType==FlashpointShroom.ID;
        internal static void Detonate(Plant source)
        {
            var board=Board.Instance;if(board?.boardAction==null)return;
            // Native Jalapeno fire first, then Ice-shroom freeze: flames must
            // not immediately remove the promised final frozen state.
            int damage=PlantDataManager.GetPlantData(PlantType.Jalapeno).attackDamage;
            NativeFlashpointEffects.Fire(board.boardAction,source.thePlantRow,damage);
            var zombies=Lawnf.GetAllZombies(false);
            for(int i=0;zombies!=null && i<zombies.Count;i++)
            {
                var zombie=zombies[i];
                if(zombie==null || !zombie.Alive || zombie.isMindControlled)continue;
                var camera=Camera.main;
                if(camera!=null){var point=camera.WorldToViewportPoint(zombie.transform.position);if(point.z<=0 || point.x<0 || point.x>1 || point.y<0 || point.y>1)continue;}
                NativeFlashpointEffects.Freeze(zombie,4f);
            }
            NativeFlashpointEffects.Consume(source);
        }
        [HarmonyPatch(typeof(PeaScaredy),"Shoot1")]
        private static class Shot
        {
            [HarmonyPrefix] private static void Prefix(PeaScaredy __instance,out PeaScaredy? __state)
            {__state=shooting;shooting=Ours(__instance)&&V14FourPlants.Live(__instance)?__instance:null;}
            [HarmonyPostfix] private static void Postfix(PeaScaredy __instance,Bullet __result)
            {
                if(!Ours(__instance)||__result==null||!V14FourPlants.Live(__instance))return;
                __result.from=__instance;__result.fromType=__instance.thePlantType;
                if(!V14FourPlantRules.ExtraIceSpore(UnityEngine.Random.value)||CreateBullet.Instance==null)return;
                // Bypass our scoped replacement for this additional ice spore.
                var previous=shooting;shooting=null;
                try {
                    Vector3 position=__instance.shoot!=null?__instance.shoot.position:__instance.transform.position;
                    var extra=CreateBullet.Instance.SetBullet(position.x,position.y,__instance.thePlantRow,BulletType.Bullet_snowPuff,BulletMoveWay.MoveRight,false);
                    if(extra!=null){extra.from=__instance;extra.fromType=__instance.thePlantType;extra.Damage=__instance.attackDamage;}
                } finally {shooting=previous;}
            }
            [HarmonyFinalizer] private static Exception? Finalizer(Exception? __exception,PeaScaredy? __state){shooting=__state;return __exception;}
        }
        [HarmonyPatch(typeof(CreateBullet),nameof(CreateBullet.SetBullet),new Type[]{typeof(float),typeof(float),typeof(int),typeof(BulletType),typeof(BulletMoveWay),typeof(bool)})]
        private static class Projectile
        {
            [HarmonyPrefix] private static void Prefix(ref BulletType theBulletType,ref BulletMoveWay theMovingWay)
            {
                // Apeacalypse Minigun = UltimateBigGatling (927), not the
                // unrelated UltimateMinigun (301). Its ordinary bullet is 93.
                if(shooting==null)return;
                theBulletType=BulletType.Bullet_steelPea;theMovingWay=BulletMoveWay.MoveRight;
            }
        }
        [HarmonyPatch(typeof(PeaScaredy),"ScaredEvent")]
        private static class Fear
        {
            [HarmonyPrefix] private static bool Prefix(PeaScaredy __instance)
            {
                if(!Ours(__instance))return true;
                var runtime=__instance.GetComponent<FlashpointShroom>();if(runtime!=null)runtime.RequestFear();
                return false;
            }
        }
    }
    internal static class FlashpointAura
    {
        private const int Source=-6050;
        internal static bool Eligible(Plant plant)=>plant!=null && (plant.thePlantType==PlantType.PeaScaredy ||
            (int)plant.thePlantType==FlurryShroom.ID || (int)plant.thePlantType==SpeediestShroom.ID);
        internal static bool Boosted(Plant plant)
        {
            if(!Eligible(plant)||!V14FourPlants.Live(plant))return false;
            var plants=Lawnf.GetAllPlants();
            for(int i=0;plants!=null && i<plants.Count;i++)
            {
                var source=plants[i];
                if(FlashpointRuntime.Ours(source)&&V14FourPlants.Live(source)&&source.Active&&
                    V14FourPlantRules.InFlashpointArea(source.thePlantColumn,source.thePlantRow,plant.thePlantColumn,plant.thePlantRow))return true;
            }
            return false;
        }
        [HarmonyPatch(typeof(Plant),"PlantUpdate")]
        private static class Damage
        {
            [HarmonyPrefix] private static void Prefix(Plant __instance)
            {
                if(!Eligible(__instance)||__instance.damageAdder==null)return;
                var key=(PlantDamageAdder)Source;
                if(!Boosted(__instance))
                {if(__instance.damageAdder.ContainsKey(key)&&__instance.damageAdder[key]!=0)__instance.ModifyDamage(key,0f,false,new Il2CppSystem.Nullable<float>(float.MaxValue));return;}
                __instance.ModifyDamage(key,0f,false,new Il2CppSystem.Nullable<float>(float.MaxValue));
                var data=PlantDataManager.GetPlantData(__instance.thePlantType);
                float amount=data.attackDamage>0?Math.Max(0,__instance.attackDamage)*V14FourPlantRules.AuraBonus(true)/data.attackDamage:0f;
                __instance.ModifyDamage(key,amount,false,new Il2CppSystem.Nullable<float>(float.MaxValue));
            }
        }
        [HarmonyPatch(typeof(Plant),"UpdateAttackCountDown")]
        private static class Speed
        {
            [HarmonyPrefix] private static void Prefix(Plant __instance,out float __state)=>__state=Boosted(__instance)?__instance.thePlantAttackCountDown:float.NaN;
            [HarmonyPostfix] private static void Postfix(Plant __instance,float __state)
            {if(!float.IsNaN(__state))__instance.thePlantAttackCountDown=SprucePotLogic.Countdown(__state,__instance.thePlantAttackCountDown,true);}
        }
    }
}
namespace PlantsPlus.Plants
{
    public sealed class FlashpointShroom:MonoBehaviour
    {
        public const int ID=6050;
        public FlashpointShroom(IntPtr ptr):base(ptr){}
        public void Start()=>Core.FlashpointRuntime.Init(gameObject);
        public void RequestFear()=>Core.FlashpointRuntime.RequestFear(gameObject);
        public void Update()=>Core.FlashpointRuntime.Tick(gameObject);
        public void OnDestroy()=>Core.FlashpointRuntime.Forget(gameObject);
    }
}
