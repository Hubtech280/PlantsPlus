using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Plants;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class CharmSunset
    {
        internal const int Charm=6065,Sunset=6066;
        private const BulletType Shot=(BulletType)8065;
        private static readonly HashSet<PlantType> sunFamily=new();
        private static readonly Dictionary<int,(Plant Plant,float Until)> warmed=new();
        private static Board? board;
        [ThreadStatic] private static Plant? producer;

        internal static void OnStart()
        {
            try { RegisterCharm(); } catch(Exception e) { Plugin.Logger.LogError("[Charm-pult] "+e); }
            try { RegisterSunset(); } catch(Exception e) { Plugin.Logger.LogError("[Sunset Orchid] "+e); }
        }
        private static AssetBundle Bundle(string name)=>CustomCore.GetAssetBundle(typeof(CharmSunset).Assembly,
            "PlantsPlus.Resources.AssetBundles."+name)??throw new InvalidOperationException("Missing "+name);
        private static GameObject Asset(AssetBundle bundle,string name)=>bundle.GetAsset<GameObject>(name)
            ??throw new InvalidOperationException("Missing "+name);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterCharm()
        {
            var bundle=Bundle("charm-pult");
            var model=Asset(bundle,"CabbagepultPrefab");var preview=Asset(bundle,"CabbagepultPreview");
            model.tag="Plant";preview.tag="Preview";
            var projectile=Asset(Bundle("charm-pult_bullet"),"Bullet_CherryCabbage");
            if(Enum.IsDefined(typeof(PlantType),Charm)||Enum.IsDefined(typeof(BulletType),(int)Shot))
                throw new InvalidOperationException("Charm-pult ID collision");
            V11PlantsBootstrap.IsolateAnimationClips(bundle,model,"Charm-pult","charmp_idle","charmp_shoot");
            RegisterShot(projectile);
            int a=(int)PlantType.HypnoShroom,b=(int)PlantType.Cabbagepult;
            NativePlantRegistration.Register(Charm,model,preview,new(){(a,b),(b,a)},3,0,40,300,7.5f,100,"Cabbage");
            Publish(Charm,AlmanacContent.CharmPult,100);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterShot(GameObject projectile)=>
            CustomCore.RegisterCustomBullet<Bullet_cabbage,CharmShot>(Shot,projectile);
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterSunset()
        {
            var bundle=Bundle("sunset_orchid");
            var model=Asset(bundle,"SunflowerPrefab 1");var preview=Asset(bundle,"SunflowerPreview");
            model.tag="Plant";preview.tag="Preview";
            if(Enum.IsDefined(typeof(PlantType),Sunset))throw new InvalidOperationException("Sunset Orchid ID collision");
            V11PlantsBootstrap.IsolateAnimationClips(bundle,model,"Sunset Orchid","so_idle","sunset_effect");
            int a=(int)PlantType.SunFlower,b=BorealOrchid.BorealOrchidID;
            NativePlantRegistration.Register(Sunset,model,preview,new(){(a,b),(b,a)},0,25,0,300,15,150,
                "SunFlower",Il2CppType.Of<SunsetWave>());
            Publish(Sunset,AlmanacContent.SunsetOrchid,150);
        }
        private static void Publish(int id,AlmanacEntry entry,int cost)
        {
            entry=AlmanacContent.ForCurrentLanguage(entry);
            CustomCore.AddPlantAlmanacStrings((PlantType)id,entry.Name,entry.Info,entry.Introduce,cost);
        }
        internal static void OnGameInit()
        {
            RebuildFamily();
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs!=null&&prefabs.ContainsKey((PlantType)Charm))
                ConfigureCharm(prefabs[(PlantType)Charm].GetComponent<Plant>());
            if(prefabs!=null&&prefabs.ContainsKey((PlantType)Sunset))
                BorealOrchidBootstrap.AttachWaveVisual(prefabs[(PlantType)Sunset]);
        }
        private static void ConfigureCharm(Plant plant)
        {
            if(plant==null||(int)plant.thePlantType!=Charm)return;
            var cabbage=new Cabbage(plant.Pointer);
            V11PlantsBootstrap.EnsureShooterRuntimeReferences(cabbage,"Charm-pult");
            V11PlantsBootstrap.ApplyNativeShooterControllerWithLocalClips(plant.gameObject,"Charm-pult",PlantType.Cabbagepult);
        }
        private static void RebuildFamily()
        {
            var recipes=new List<(PlantType A,PlantType B,PlantType Result)>();
            if(MixData._recipes!=null)foreach(var r in MixData._recipes)recipes.Add((r.Key.Item1,r.Key.Item2,r.Value));
            if(CustomCore.CustomFusions!=null)foreach(var (result,a,b) in CustomCore.CustomFusions)
                recipes.Add(((PlantType)a,(PlantType)b,(PlantType)result));
            sunFamily.Clear();
            sunFamily.UnionWith(new[]{PlantType.SunFlower,PlantType.TwinFlower,PlantType.PeaSunFlower,
                PlantType.SolarSunflower,PlantType.SilverSunflower,PlantType.GoldSunflower,
                PlantType.DoomSunflower,PlantType.TorchSunflower,PlantType.UltimateSunflower});
            bool changed;
            do
            {
                changed=false;
                foreach(var (a,b,result) in recipes)
                    if(sunFamily.Contains(a)||sunFamily.Contains(b))changed|=sunFamily.Add(result);
            }while(changed);
            sunFamily.Remove(PlantType.SunFlower);
        }
        private static void SyncBoard()
        {if(board!=Board.Instance){board=Board.Instance;warmed.Clear();}}
        internal static void Wave(Plant source)
        {
            SyncBoard();RebuildFamily();
            var plants=Lawnf.GetAllPlants();if(plants==null)return;
            foreach(var target in plants)
                if(target!=null&&!target.dying&&target.thePlantRow==source.thePlantRow
                    &&target!=source&&sunFamily.Contains(target.thePlantType))
                {warmed[target.GetInstanceID()]=(target,Time.time+10f);target.FlashOnce();}
        }
        private static bool Warm(Plant p)
        {
            SyncBoard();
            return p!=null&&warmed.TryGetValue(p.GetInstanceID(),out var mark)&&mark.Plant==p&&mark.Until>Time.time;
        }

        [HarmonyPatch(typeof(Plant),nameof(Plant.Start))]
        private static class Start
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance)=>ConfigureCharm(__instance);
            [HarmonyPostfix]private static void Postfix(Plant __instance)
            {
                if((int)__instance.thePlantType!=Sunset)return;
                var stock=PlantDataManager.GetPlantData(PlantType.SunFlower);
                if(stock!=null&&stock.produceInterval>0)__instance.thePlantProduceInterval=stock.produceInterval;
            }
        }
        [HarmonyPatch(typeof(Cabbage),"GetBulletType")]
        private static class Projectile
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix(Plant __instance,ref BulletType __result)
            {if((int)__instance.thePlantType==Charm)__result=Shot;}
        }
        [HarmonyPatch(typeof(Bullet_cabbage),"HitZombie")]
        private static class Hit
        {
            [HarmonyPrefix]private static void Prefix(Bullet_cabbage __instance,Zombie __0)=>
                __instance.GetComponent<CharmShot>()?.Impact(__instance,__0);
        }
        [HarmonyPatch(typeof(Bullet_cabbage),nameof(Bullet_cabbage.HitLand))]
        private static class Land
        {
            [HarmonyPrefix]private static void Prefix(Bullet_cabbage __instance)
            {
                var marker=__instance.GetComponent<CharmShot>();if(marker==null)return;
                var target=__instance.targetZombie;
                if(target!=null&&target.theZombieRow==__instance.theBulletRow&&
                    Mathf.Abs(target.ColliderCenter.x-__instance.transform.position.x)<=.8f)marker.Impact(__instance,target);
            }
        }
        [HarmonyPatch(typeof(Zombie),nameof(Zombie.EatEffect))]
        private static class Bite
        {
            [HarmonyPrefix]private static bool Prefix(Zombie __instance,Plant __0,ref bool __result)
            {
                if(__0==null||(int)__0.thePlantType!=Charm||__0.dying||!__instance.Alive||__instance.isMindControlled||Board.Instance==null)return true;
                NativeTurnaboutHypnosis.Apply(__instance);
                if(!__instance.isMindControlled)return true;
                RoofFusionWork.Queue(Board.Instance,__0,(int)PlantType.Cabbagepult,__0.thePlantColumn,__0.thePlantRow);
                __result=true;return false;
            }
        }
        [HarmonyPatch(typeof(Producer),"ProduceSun")]
        private static class SunScope
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state)
            {__state=producer;producer=__instance;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state)=>producer=__state;
        }
        [HarmonyPatch(typeof(Producer),"ProducerUpdate")]
        private static class ProducerTickScope
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state)
            {__state=producer;producer=__instance;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state)=>producer=__state;
        }
        [HarmonyPatch(typeof(Producer),"ProduceSunWithNoSound")]
        private static class QuietSunScope
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state)
            {__state=producer;producer=__instance;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state)=>producer=__state;
        }
        [HarmonyPatch(typeof(TorchSunflower),nameof(TorchSunflower.ProduceSun))]
        private static class TorchSunScope
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state)
            {__state=producer;producer=__instance;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state)=>producer=__state;
        }
        [HarmonyPatch(typeof(TwinFlower),"ProduceSun")]
        private static class TwinFlowerScope
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state)
            {__state=producer;producer=__instance;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state)=>producer=__state;
        }
        [HarmonyPatch(typeof(PeaSunFlower),"ProduceSun")]
        private static class PeaSunFlowerScope
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state)
            {__state=producer;producer=__instance;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state)=>producer=__state;
        }
        [HarmonyPatch(typeof(SolarSunflower),"ProduceSun")]
        private static class SolarSunflowerScope
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state)
            {__state=producer;producer=__instance;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state)=>producer=__state;
        }
        [HarmonyPatch(typeof(UltimateSunflower),"ProduceSun")]
        private static class UltimateSunflowerScope
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state)
            {__state=producer;producer=__instance;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state)=>producer=__state;
        }
        [HarmonyPatch(typeof(SunChomper),"ProduceSun")]
        private static class SunChomperScope
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state)
            {__state=producer;producer=__instance;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state)=>producer=__state;
        }
        [HarmonyPatch(typeof(SunPumpkin),"ProduceSun")]
        private static class SunPumpkinScope
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state)
            {__state=producer;producer=__instance;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state)=>producer=__state;
        }
        [HarmonyPatch(typeof(SunMine),"ProduceSun")]
        private static class SunMineScope
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state)
            {__state=producer;producer=__instance;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state)=>producer=__state;
        }
        [HarmonyPatch(typeof(DoomSunflower),"ProduceSun")]
        private static class DoomSunflowerScope
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state)
            {__state=producer;producer=__instance;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state)=>producer=__state;
        }
        [HarmonyPatch(typeof(SunSeaShroom),"ProduceSun")]
        private static class SunSeaShroomScope
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state)
            {__state=producer;producer=__instance;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state)=>producer=__state;
        }
        [HarmonyPatch(typeof(SunIceShroom),"ProduceSun")]
        private static class SunIceShroomScope
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state)
            {__state=producer;producer=__instance;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state)=>producer=__state;
        }
        [HarmonyPatch(typeof(CreateItem),"SetCoin")]
        private static class SunPickup
        {
            [HarmonyPostfix]private static void Postfix(GameObject __result,int __0,int __1,int __2)
            {
                var p=producer;
                if(p==null||__result==null||p.thePlantColumn!=__0||p.thePlantRow!=__1||
                    !IsSun(__2)||!Warm(p))return;
                var coin=__result.GetComponent<CoinSun>();if(coin==null)return;
                coin.SetCost();
                int newValue=Mathf.RoundToInt(coin.sunPrice*1.25f);
                coin.realCost=newValue;coin.sunPrice=newValue;
            }
            private static bool IsSun(int type)=>(ItemType)type is ItemType.NormalSun or ItemType.BigSun
                or ItemType.SmallSun or ItemType.LittleSun or ItemType.BlueSun or ItemType.SmallBlueSun;
        }
    }
}

namespace PlantsPlus.Plants
{
    public sealed class CharmShot:MonoBehaviour
    {
        private bool consumed;
        public CharmShot(IntPtr p):base(p){}
        public void OnEnable()=>consumed=false;
        internal void Impact(Bullet bullet,Zombie target)
        {
            if(consumed||target==null||!target.Alive||target.isMindControlled)return;
            consumed=true;
            if(UnityEngine.Random.value>=.5f)return;
            NativeTurnaboutHypnosis.Apply(target);
            if(target.isMindControlled)bullet.Damage=0;
        }
    }
    public sealed class SunsetWave:MonoBehaviour
    {
        private Plant? plant;
        private Animator? anim;
        private float timer=35f,animationTimer;
        public SunsetWave(IntPtr p):base(p){}
        public void Start()
        {
            plant=GetComponent<Plant>();
            anim=V11PlantsBootstrap.ApplyExactLocalAnimationController(gameObject,"Sunset Orchid");
        }
        public void Update()
        {
            if(plant==null||plant.dying||!plant.Active||GameAPP.theGameStatus!=GameStatus.InGame)return;
            if(animationTimer>0&&(animationTimer-=Time.deltaTime)<=0)anim?.Play("Base Layer.so_idle",0,0f);
            if((timer-=Time.deltaTime)>0)return;
            timer+=35f;animationTimer=2.4f;
            anim?.Play("Base Layer.sunset_effect",0,0f);
            BorealOrchidBootstrap.SpawnWaveVisual(plant);
            CharmSunset.Wave(plant);
        }
    }
}
