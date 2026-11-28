using System;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class SunnyBlock
    {
        internal const int ID=6068;
        internal static void OnStart()
        {
            try
            {
                if(Enum.IsDefined(typeof(PlantType),ID))throw new InvalidOperationException("Sunny Block ID collision");
                var bundle=CustomCore.GetAssetBundle(typeof(SunnyBlock).Assembly,"PlantsPlus.Resources.AssetBundles.sunny_block");
                var model=bundle?.GetAsset<GameObject>("BambooPrefab");
                var preview=bundle?.GetAsset<GameObject>("BambooPreview");
                if(bundle==null||model==null||preview==null)throw new InvalidOperationException("Missing Sunny Block assets");
                model.tag="Plant";preview.tag="Preview";
                V11PlantsBootstrap.IsolateAnimationClips(bundle,model,"Sunny Block","idle");
                int a=(int)PlantType.Bamboo,b=(int)PlantType.SunFlower;
                NativePlantRegistration.Register(ID,model,preview,new(){(a,b),(b,a)},0,25,0,3000,15,125,
                    "Bamboo",Il2CppType.Of<Plants.SunnyBlockRuntime>());
                var e=AlmanacContent.ForCurrentLanguage(AlmanacContent.SunnyBlock);
                CustomCore.AddPlantAlmanacStrings((PlantType)ID,e.Name,e.Info,e.Introduce,125);
            }
            catch(Exception e){Plugin.Logger.LogError("[Sunny Block] "+e);}
        }
        internal static bool OnBoard(Plant p)=>p!=null&&(int)p.thePlantType==ID&&Board.Instance!=null&&
            GameAPP.theGameStatus==GameStatus.InGame&&p.GetComponent<Plants.SunnyBlockRuntime>()!=null;
        internal static void Sun(int col,int row,ItemType type,int value=0)
        {
            var item=CreateItem.Instance?.SetCoin(col,row,(int)type,0);
            if(value>0&&item!=null&&item.GetComponent<CoinSun>() is {} coin)
            {coin.realCost=value;coin.sunPrice=value;}
        }
        [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
        private static class Stats
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix()
            {
                var type=(PlantType)ID;
                if(!CustomCore.CustomPlants.TryGetValue(type,out var custom))return;
                var bamboo=PlantDataManager.GetPlantData(PlantType.Bamboo);
                var flower=PlantDataManager.GetPlantData(PlantType.SunFlower);
                if(bamboo==null||flower==null)return;
                custom.PlantData.maxHealth=bamboo.maxHealth;custom.PlantData.produceInterval=flower.produceInterval;
                CustomCore.CustomPlants[type]=custom;
                var modified=PlantDataManager.PlantData_Modified;
                if(modified!=null&&modified.ContainsKey(type))
                {modified[type].maxHealth=bamboo.maxHealth;modified[type].produceInterval=flower.produceInterval;}
            }
        }
        [HarmonyPatch(typeof(Plant),"DecreaseHealth")]
        private static class Damage
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,int __0,out (int Hp,int Col,int Row) __state)
            {
                __state=default;
                if(__0>0&&OnBoard(__instance)&&!__instance.dying)
                    __state=(__instance.thePlantHealth,__instance.thePlantColumn,__instance.thePlantRow);
            }
            [HarmonyPostfix]private static void Postfix(Plant __instance,(int Hp,int Col,int Row) __state)
            {
                if(__state.Hp>0&&(__instance==null||__instance.thePlantHealth<__state.Hp))
                    Sun(__state.Col,__state.Row,ItemType.LittleSun,15);
            }
        }
        [HarmonyPatch(typeof(Plant),nameof(Plant.Die))]
        private static class Death
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,Plant.DieReason __0)
            {
                if(__0 is not (Plant.DieReason.Default or Plant.DieReason.BySelf or Plant.DieReason.ByFreeze or
                    Plant.DieReason.Crash or Plant.DieReason.CrashInWater or Plant.DieReason.Wheel)||!OnBoard(__instance)||__instance.dying)return;
                var runtime=__instance.GetComponent<Plants.SunnyBlockRuntime>();
                if(runtime.PaidDeath)return;
                runtime.PaidDeath=true;
                Sun(__instance.thePlantColumn,__instance.thePlantRow,ItemType.BigSun,50);
            }
        }
    }
}
namespace PlantsPlus.Plants
{
    public sealed class SunnyBlockRuntime:MonoBehaviour
    {
        internal bool PaidDeath;
        private Plant? plant;
        private float timer;
        public SunnyBlockRuntime(IntPtr pointer):base(pointer){}
        public void Start()
        {
            plant=GetComponent<Plant>();
            Core.V11PlantsBootstrap.ApplyExactLocalAnimationController(gameObject,"Sunny Block");
            timer=Interval();
        }
        private float Interval()=>plant!=null&&plant.thePlantProduceInterval>0?plant.thePlantProduceInterval:25f;
        public void Update()
        {
            if(plant==null||plant.dying||!plant.Active||!Core.SunnyBlock.OnBoard(plant))return;
            if((timer-=Time.deltaTime)>0)return;
            timer+=Interval();
            Core.SunnyBlock.Sun(plant.thePlantColumn,plant.thePlantRow,ItemType.NormalSun);
        }
    }
}
