using System;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Plants;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class LithopsHarvester
    {
        internal const int Lithops=6069,Harvester=6070;
        private const int Fee=1000;
        private static GameObject? spike,silver,gold;
        private static RuntimeAnimatorController? nativeSpikeController;
        [ThreadStatic] private static bool issuingSun;
        [ThreadStatic] private static CoinMoney? landingMoney;

        internal static void OnStart()
        {
            try{RegisterLithops();}catch(Exception e){Plugin.Logger.LogError("[Sunny Lithops] "+e);}
            try{RegisterHarvester();}catch(Exception e){Plugin.Logger.LogError("[Harvester-shroom] "+e);}
        }
        private static AssetBundle Bundle(string n)=>CustomCore.GetAssetBundle(typeof(LithopsHarvester).Assembly,
            "PlantsPlus.Resources.AssetBundles."+n)??throw new InvalidOperationException("Missing bundle "+n);
        private static GameObject Model(AssetBundle b,string n)=>b.GetAsset<GameObject>(n)
            ??throw new InvalidOperationException("Missing prefab "+n);
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterLithops()
        {
            spike=Model(Bundle("sunny_lithops_spike"),"LichenAttack");
            Register(Lithops,Bundle("sunny_lithops"),"Lichen","Lichen",PlantType.SunFlower,PlantType.Lichen,
                AlmanacContent.SunnyLithops,Il2CppType.Of<SunnyLithopsRuntime>(),25,150,new[]{"idle","shoot"});
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterHarvester()
        {
            silver=Model(Bundle("silver_sun-coin"),"Silver");gold=Model(Bundle("gold_sun-coin"),"Gold");
            Register(Harvester,Bundle("harvester-shroom"),"BigSunShroom","BigSunShroom",(PlantType)1447,PlantType.BigSunShroom,
                AlmanacContent.HarvesterShroom,Il2CppType.Of<HarvesterBank>(),0,150,new[]{"idle"});
            CustomCore.AddUltimatePlant((PlantType)Harvester);
        }
        private static void Register(int id,AssetBundle b,string model,string native,PlantType a,PlantType c,
            AlmanacEntry entry,Il2CppSystem.Type runtime,float interval,int cost,string[] clips)
        {
            if(Enum.IsDefined(typeof(PlantType),id))throw new InvalidOperationException("ID collision: "+id);
            var obj=Model(b,model+"Prefab");var preview=Model(b,model+"Preview");
            obj.tag="Plant";preview.tag="Preview";
            V11PlantsBootstrap.IsolateAnimationClips(b,obj,entry.Name,clips);
            NativePlantRegistration.Register(id,obj,preview,new(){((int)a,(int)c),((int)c,(int)a)},1.5f,interval,20,300,15,cost,native,runtime);
            entry=AlmanacContent.ForCurrentLanguage(entry);
            CustomCore.AddPlantAlmanacStrings((PlantType)id,entry.Name,entry.Info,entry.Introduce,cost);
        }
        internal static void OnGameInit()
        {
            RefreshStats();
            if(CustomCore.CustomPlants.ContainsKey((PlantType)Harvester))
                OdysseyRegistration.RegisterWeak((PlantType)Harvester,"Harvester-shroom");
        }
        private static void RefreshStats()
        {
            var id=(PlantType)Lithops;
            if(!CustomCore.CustomPlants.TryGetValue(id,out var custom))return;
            var stock=PlantDataManager.GetPlantData(PlantType.Lichen);
            var sun=PlantDataManager.GetPlantData(PlantType.SunFlower);
            if(stock==null||sun==null)return;
            void Set(PlantDataManager.PlantData p)
            {p.attackDamage=stock.attackDamage;p.attackInterval=stock.attackInterval;p.maxHealth=stock.maxHealth;p.produceInterval=sun.produceInterval;}
            Set(custom.PlantData);CustomCore.CustomPlants[id]=custom;
            var modified=PlantDataManager.PlantData_Modified;
            if(modified!=null&&modified.ContainsKey(id))Set(modified[id]);
        }
        private static bool Live(Plant p)=>p!=null&&!p.dying&&GameAPP.theGameStatus==GameStatus.InGame&&
            Plants.SuperaquaShroom.IsLiveBoardPlant(p);
        internal static void ShowSpike(Zombie target)
        {
            if(spike==null||target==null)return;
            var world=target.transform.position;
            var hitPosition=new Vector3(target.ColliderCenter.x,Lawnf.GetBoxYFromRow(target.theZombieRow),world.z);
            var effect=UnityEngine.Object.Instantiate(spike,hitPosition,Quaternion.identity);
            var animator=effect.GetComponentInChildren<Animator>(true);
            if(animator==null){UnityEngine.Object.Destroy(effect);return;}
            if(animator.runtimeAnimatorController==null)
            {
                // The supplied prefab has an Animator but no controller PPtr.
                // Its Weapon/spike and Weapon/snow paths match the stock rig.
                if(nativeSpikeController==null)
                {
                    var stock=Resources.Load<GameObject>("particle/prefabs/LichenAttack");
                    nativeSpikeController=stock?.GetComponentInChildren<Animator>(true)?.runtimeAnimatorController;
                }
                if(nativeSpikeController==null){UnityEngine.Object.Destroy(effect);return;}
                animator.runtimeAnimatorController=nativeSpikeController;
            }
            CustomizeLib.MelonLoader.ParticleBridge.SetLayer(effect,target.theZombieRow);
            effect.SetActive(true);
            animator.enabled=true;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            animator.Play(0,0,0);
            animator.Update(0f);
            UnityEngine.Object.Destroy(effect,.55f);
        }
        [HarmonyPatch(typeof(Plant),nameof(Plant.Start))]
        private static class Animations
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance)
            {
                int id=(int)__instance.thePlantType;
                if(id!=Lithops&&id!=Harvester)return;
                var parent=id==Lithops?PlantType.Lichen:PlantType.BigSunShroom;
                var prefabs=GameAPP.resourcesManager?.plantPrefabs;
                var orig=prefabs!=null&&prefabs.ContainsKey(parent)?prefabs[parent]:null;
                var controller=orig?.GetComponentInChildren<Animator>(true)?.runtimeAnimatorController;
                V11PlantsBootstrap.ApplyLocalAnimationController(__instance.gameObject,id==Lithops?"Sunny Lithops":"Harvester-shroom",controller);
                __instance.anim=__instance.GetComponentInChildren<Animator>(true);
                if(__instance.axis==null)__instance.axis=__instance.transform.Find("Shadow")??__instance.transform;
                if(id==Lithops)
                {
                    var stock=orig?.GetComponent<Plant>();
                    if(stock!=null)__instance.zombieLayer=stock.zombieLayer;
                }
            }
        }
        [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
        private static class Stats
        {[HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix()=>RefreshStats();}
        [HarmonyPatch(typeof(Lichen),nameof(Lichen.AnimShoot))]
        private static class Attack
        {
            [HarmonyPrefix]private static bool Prefix(Plant __instance)=>(int)__instance.thePlantType!=Lithops;
        }
        [HarmonyPatch(typeof(BigSunShroom),nameof(BigSunShroom.ProduceSun))]
        private static class NoAutomaticWithdraw
        {[HarmonyPrefix]private static bool Prefix(Plant __instance)=>(int)__instance.thePlantType!=Harvester;}
        [HarmonyPatch(typeof(BigSunShroom),nameof(BigSunShroom.SunAction))]
        private static class Absorb
        {
            // Harvester is credited by the claimed pickup, not the native
            // delegate used by Sunrise (which also adds its own multiplier).
            [HarmonyPrefix]private static bool Prefix(Plant __instance)=>(int)__instance.thePlantType!=Harvester;
        }
        [HarmonyPatch(typeof(BigSunShroom),"OnAfterInitText")]
        private static class NativeSunCounter
        {
            [HarmonyPrefix]private static bool Prefix(Plant __instance)=>(int)__instance.thePlantType!=Harvester;
        }
        [HarmonyPatch(typeof(BigSunShroom),nameof(BigSunShroom.ChargeBySun))]
        private static class PayoutBypassesAbsorption
        {
            [HarmonyPrefix]private static bool Prefix(Plant __instance,CoinSun __0)
            {
                if(issuingSun||__0==null)return false;
                var marker=__0.GetComponent<HarvestPickup>();
                if(marker!=null&&(marker.Exempt||marker.Bank!=null))return false;
                return (int)__instance.thePlantType!=Harvester||__instance.GetComponent<HarvesterBank>()!=null;
            }
            [HarmonyPostfix]private static void Postfix(Plant __instance,CoinSun __0,bool __runOriginal)
            {
                if(!__runOriginal||(int)__instance.thePlantType!=Harvester||__0==null)return;
                var bank=__instance.GetComponent<HarvesterBank>();
                if(bank==null)return;
                var marker=__0.GetComponent<HarvestPickup>()??__0.gameObject.AddComponent<HarvestPickup>();
                marker.Bank=bank;
                // The native charge targets Sunrise's serialized receiver;
                // the custom prefab can lack that receiver altogether.
                __0.target=__instance.axis??__instance.transform;
            }
        }
        [HarmonyPatch(typeof(CoinSun),nameof(CoinSun.MoveToPosition))]
        private static class CreditClaimedSun
        {
            [HarmonyPrefix]private static void Prefix(CoinSun __instance)
            {
                var marker=__instance.GetComponent<HarvestPickup>();
                if(marker==null||marker.Credited||marker.Bank==null||__instance.target==null)return;
                int value=__instance.realCost>0?__instance.realCost:__instance.sunPrice;
                if(value<=0)return;
                marker.Credited=true;
                var bank=marker.Bank;
                bank.Stored=(int)Math.Min(1000000L,bank.Stored+(long)value);
            }
        }
        [HarmonyPatch(typeof(Money),nameof(Money.IsGoldPlant))]
        private static class GoldPlant
        {[HarmonyPostfix]private static void Postfix(PlantType __0,ref bool __result){if((int)__0==Harvester)__result=true;}}
        [HarmonyPatch(typeof(Money),nameof(Money.GetSuperSkillCost))]
        private static class Price
        {[HarmonyPostfix]private static void Postfix(PlantType __0,ref int __result){if((int)__0==Harvester)__result=Fee;}}
        [HarmonyPatch(typeof(Money),nameof(Money.ReinforcePlant))]
        private static class Withdraw
        {
            [HarmonyPrefix]private static bool Prefix(Money __instance,Plant __0)
            {
                if(__0==null||(int)__0.thePlantType!=Harvester)return true;
                if(!Live(__0))return false;
                var bank=__0.GetComponent<HarvesterBank>();
                if(Board.Instance.theMoney<Fee){Shop.RecipeShop.Notice(LocalizationBridge.Select("需要1000金币。","Requires 1000 coins.","Il faut 1 000 pièces."));return false;}
                if(bank==null||bank.Stored<=0){Shop.RecipeShop.Notice(LocalizationBridge.Select("没有存储阳光。","No stored sun.","Aucun soleil en réserve."));return false;}
                int x=__0.thePlantColumn,y=__0.thePlantRow;
                int total=(bank.Stored*5+2)/4;
                if(!GiveSun(x,y,__0.transform.position,total))return false;
                bank.Stored=0;
                __instance.UsedEvent(x,y,Fee);
                float roll=UnityEngine.Random.value;
                if(roll<.05f)Gift(__0,true);
                else if(roll<.20f)Gift(__0,false);
                return false;
            }
        }
        private static bool GiveSun(int col,int row,Vector3 pos,int value)
        {
            if(CreateItem.Instance==null)return false;
            bool old=issuingSun;issuingSun=true;
            try
            {
                var obj=CreateItem.Instance.SetCoin(col,row,(int)(value>=50?ItemType.BigSun:value<=15?ItemType.LittleSun:ItemType.NormalSun),0,pos);
                var sun=obj?.GetComponent<CoinSun>();
                if(sun==null)return false;
                sun.realCost=value;sun.sunPrice=value;
                (obj.GetComponent<HarvestPickup>()??obj.AddComponent<HarvestPickup>()).Exempt=true;
                return true;
            }
            finally{issuingSun=old;}
        }
        private static void Gift(Plant source,bool large)
        {
            var model=large?gold:silver;
            if(model==null)return;
            var obj=CreateItem.Instance?.SetCoin(source.thePlantColumn,source.thePlantRow,
                (int)(large?ItemType.GoldCoin:ItemType.SilverCoin),0);
            if(obj==null)return;
            var marker=obj.GetComponent<HarvestPickup>()??obj.AddComponent<HarvestPickup>();
            marker.Sun=large?50:15;marker.Col=source.thePlantColumn;marker.Row=source.thePlantRow;
            marker.Position=source.transform.position;
            var from=model.GetComponentInChildren<SpriteRenderer>(true);
            var to=obj.GetComponentInChildren<SpriteRenderer>(true);
            if(from!=null&&to!=null&&from.sprite!=null)
            {
                marker.Renderer=to;marker.Normal=to.sprite;
                to.sprite=from.sprite;
            }
        }
        [HarmonyPatch(typeof(CoinMoney),nameof(CoinMoney.MoveToPosition))]
        private static class MoneyLanding
        {
            [HarmonyPrefix]private static void Prefix(CoinMoney __instance,out CoinMoney? __state)
            {__state=landingMoney;landingMoney=__instance;}
            [HarmonyFinalizer]private static void Finalizer(CoinMoney? __state)=>landingMoney=__state;
        }
        [HarmonyPatch(typeof(CoinMoney),nameof(CoinMoney.Die))]
        private static class CoinSplit
        {
            [HarmonyPrefix]private static void Prefix(CoinMoney __instance)
            {
                var marker=__instance.GetComponent<HarvestPickup>();
                if(marker==null||marker.Sun<=0)return;
                int amount=marker.Sun;marker.Sun=0;
                if(marker.Renderer!=null)marker.Renderer.sprite=marker.Normal;
                if(landingMoney==__instance&&GameAPP.theGameStatus==GameStatus.InGame)
                    GiveSun(marker.Col,marker.Row,marker.Position,amount);
            }
        }
    }
}
namespace PlantsPlus.Plants
{
    public sealed class SunnyLithopsRuntime:MonoBehaviour
    {
        private Plant? plant;
        private float timer;
        public SunnyLithopsRuntime(IntPtr p):base(p){}
        private float Interval()=>plant!=null&&plant.thePlantProduceInterval>0?plant.thePlantProduceInterval:25f;
        public void Start()
        {
            plant=GetComponent<Plant>();timer=Interval();
            if(plant!=null&&gameObject.GetComponent<FusionAttackRunner>()==null)gameObject.AddComponent<FusionAttackRunner>();
        }
        public void Update()
        {
            if(plant==null||plant.dying||!plant.Active||Board.Instance==null||GameAPP.theGameStatus!=GameStatus.InGame)return;
            if((timer-=Time.deltaTime)>0)return;
            timer+=Interval();Core.SunnyBlock.Sun(plant.thePlantColumn,plant.thePlantRow,ItemType.NormalSun);
        }
    }
    public sealed class HarvesterBank:MonoBehaviour
    {
        internal int Stored;
        private Plant? plant;
        private HealthSlider? reserveSlider;
        private int displayed=-1;
        public HarvesterBank(IntPtr p):base(p){}
        public void Start()=>plant=GetComponent<Plant>();
        public void LateUpdate()
        {
            if(plant==null||plant.healthSlider==null)return;
            if(reserveSlider!=plant.healthSlider)
            {
                if(plant.RegisterText(new Color(1f,.8f,.2f),new Func<string>(Reserve))==null)return;
                reserveSlider=plant.healthSlider;
                displayed=-1;
            }
            if(displayed==Stored)return;
            displayed=Stored;
            plant.healthSlider.UpdateText();
        }
        private string Reserve()=>Core.LocalizationBridge.Select("阳光：","Sun: ","Soleil : ")+Stored;
    }
    public sealed class HarvestPickup:MonoBehaviour
    {
        internal int Sun,Col,Row;
        internal bool Exempt;
        internal bool Credited;
        internal HarvesterBank? Bank;
        internal Vector3 Position;
        internal SpriteRenderer? Renderer;
        internal Sprite? Normal;
        public HarvestPickup(IntPtr p):base(p){}
        public void OnDisable(){if(Renderer!=null)Renderer.sprite=Normal;Renderer=null;Normal=null;Sun=0;Exempt=false;Bank=null;Credited=false;}
    }
}
