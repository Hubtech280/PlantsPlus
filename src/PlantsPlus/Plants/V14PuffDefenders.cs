using System;
using System.Collections.Generic;
using System.Reflection;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;
using PlantsPlus.Plants;

namespace PlantsPlus.Core
{
    internal static class V14FourPlants
    {
        private static bool registered;
        internal static readonly int[] IDs={MiniGarlic.ID,Bamblocky.ID,FlashpointShroom.ID,Stormion.ID};
        internal static PlantType Parent(int id)=>id switch {
            MiniGarlic.ID=>PlantType.Garlic,Bamblocky.ID=>PlantType.Bamboo,
            FlashpointShroom.ID=>PlantType.PeaScaredy,_=>PlantType.ElectricOnion};
        internal static string Label(int id)=>id switch {
            MiniGarlic.ID=>"Mini Garlic",Bamblocky.ID=>"Bamblocky",FlashpointShroom.ID=>"Flashpoint-shroom",_=>"Stormion"};
        internal static void OnStart()
        {
            if(registered)return;
            Register<MiniGarlic>(MiniGarlic.ID,"mini_garlic","Garlic","Garlic",PlantType.SmallPuff,(int)PlantType.Garlic,150);
            Register<Bamblocky>(Bamblocky.ID,"bamblocky","Bamboo","Bamboo",PlantType.SmallPuff,(int)PlantType.Bamboo,750);
            Register<FlashpointShroom>(FlashpointShroom.ID,"flashpoint_shroom","PeaScaredy","PeaScaredy",(PlantType)FlurryShroom.ID,(int)PlantType.ObsidianJalapeno,300);
            // A Stormion seed upgrades Electronion. The card itself is the
            // second ingredient; it is not a fusion with another board plant.
            Register<Stormion>(Stormion.ID,"stormion","ElectricOnion","Prismflower",PlantType.ElectricOnion,Stormion.ID,300);
            foreach(int id in new[]{MiniGarlic.ID,Bamblocky.ID})
                ShrapnelRules.EnsurePuff(CustomCore.TypeMgrExtra.IsPuff,(PlantType)id);
            CustomCore.RegisterCustomNormalCard((PlantType)Stormion.ID,0);
            registered=true;
        }
        private static void Register<TBehaviour>(int id,string resource,string asset,string nativeClass,PlantType a,int b,int health)
            where TBehaviour:MonoBehaviour
        {
            if(Enum.IsDefined(typeof(PlantType),id) || CustomCore.CustomPlants.ContainsKey((PlantType)id))
                throw new InvalidOperationException("Four plants ID collision: "+id);
            var bundle=CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(),"PlantsPlus.Resources.AssetBundles."+resource);
            var prefab=bundle?.GetAsset<GameObject>(asset+"Prefab");var preview=bundle?.GetAsset<GameObject>(asset+"Preview");
            if(bundle==null || prefab==null || preview==null)throw new InvalidOperationException(Label(id)+" assets missing");
            V11PlantsBootstrap.IsolateAnimationClips(bundle,prefab,Label(id),id==FlashpointShroom.ID?new[]{"fp_idle","fp_shoot","fp_scared"}:id==Stormion.ID?new[]{"idle","shoot1","shoot2","shoot3","electric"}:new[]{"idle"});
            NativePlantRegistration.Register(id,prefab,preview,new List<(int,int)>{((int)a,b),(b,(int)a)},1.5f,0f,20,health,7.5f,100,nativeClass,Il2CppType.Of<TBehaviour>());
            AlmanacEntry entry=id switch {MiniGarlic.ID=>AlmanacContent.MiniGarlic,Bamblocky.ID=>AlmanacContent.Bamblocky,FlashpointShroom.ID=>AlmanacContent.FlashpointShroom,_=>AlmanacContent.Stormion};
            CustomCore.AddPlantAlmanacStrings((PlantType)id,entry.Name,entry.Info,entry.Introduce,100);
            Plugin.Logger.LogInfo("[Four plants] Registered "+Label(id)+" | ID="+id);
        }
        internal static void RefreshStats()
        {
            foreach(int id in IDs)
            {
                var type=(PlantType)id;
                if(!CustomCore.CustomPlants.TryGetValue(type,out var custom))continue;
                var source=PlantDataManager.GetPlantData(Parent(id));
                if(source==null)continue;
                int health=id==MiniGarlic.ID?150:id==Bamblocky.ID?750:source.maxHealth;
                PairPlantDataMirror.TryCopy(source,custom.PlantData,(a,b)=>{
                    b.attackInterval=a.attackInterval;b.produceInterval=a.produceInterval;b.attackDamage=a.attackDamage;
                    b.maxHealth=health;b.cd=a.cd;b.cost=a.cost;
                });
                CustomCore.CustomPlants[type]=custom;
                var modified=PlantDataManager.PlantData_Modified;
                if(modified!=null && modified.ContainsKey(type))
                {
                    var data=modified[type];data.attackInterval=source.attackInterval;data.produceInterval=source.produceInterval;
                    data.attackDamage=source.attackDamage;data.maxHealth=health;data.cd=source.cd;data.cost=source.cost;
                }
            }
        }
        internal static void OnGameInit()
        {
            RefreshStats();
            foreach(int id in new[]{MiniGarlic.ID,Bamblocky.ID})
            {
                var type=(PlantType)id;ShrapnelRules.EnsurePuff(CustomCore.TypeMgrExtra.IsPuff,type);TypeData.PuffPlants?.Add(type);
            }
            var strong=(PlantType)FlashpointShroom.ID;
            if(!CustomCore.CustomUltimatePlants.Contains(strong))CustomCore.AddUltimatePlant(strong);
            if(!CustomCore.CustomStrongUltimatePlants.ContainsKey(strong))CustomCore.RegisterCustomStrongUltimatePlant(strong,(int)TravelUnlocks.UltimateLanternSplit);
            if(!TravelDictionary.allStrongUltimtePlant.Contains(strong))TravelDictionary.allStrongUltimtePlant.Add(strong);
            if(!TravelDictionary.PlantInfo.ContainsKey(strong))TravelDictionary.PlantInfo.Add(strong,
                new Il2CppSystem.ValueTuple<Il2CppSystem.Nullable<PlantType>,Il2CppSystem.Object,Il2CppSystem.Object,bool>(new Il2CppSystem.Nullable<PlantType>(strong),null!,null!,true));
            else TravelDictionary.PlantInfo[strong].Item4=true;
            var storm=(PlantType)Stormion.ID;
            if(!CoreEnums.baiscPlants.Contains(storm))CoreEnums.baiscPlants.Add(storm);
            TypeData.SpecialCardPlants?.Remove(storm);
            foreach(int id in IDs)
                if(GameAPP.resourcesManager?.plantPrefabs!=null && GameAPP.resourcesManager.plantPrefabs.ContainsKey((PlantType)id))
                    Configure(GameAPP.resourcesManager.plantPrefabs[(PlantType)id]);
            AlmanacCompatibility.RefreshLoadedData();
        }
        internal static bool Live(Plant plant)=>plant!=null && !plant.dying && !plant.waitingDestory && plant.thePlantHealth>0 && SuperaquaShroom.IsLiveBoardPlant(plant);
        internal static void Configure(GameObject obj)
        {
            var plant=obj.GetComponent<Plant>();if(plant==null)return;
            if(plant.anim==null)plant.anim=obj.GetComponentInChildren<Animator>(true);
            if(plant.axis==null)plant.axis=obj.transform;
            if(plant.rb==null)plant.rb=obj.GetComponent<Rigidbody2D>();
            if(plant.board==null && Board.Instance!=null)plant.board=Board.Instance;
            int id=(int)plant.thePlantType;var parent=Parent(id);
            if(id==Stormion.ID) plant.anim=V11PlantsBootstrap.ApplyExactLocalAnimationController(obj,Label(id))??plant.anim;
            else V11PlantsBootstrap.ApplyNativeShooterControllerWithLocalClips(obj,Label(id),parent,id==FlashpointShroom.ID);
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs!=null && prefabs.ContainsKey(parent))
            {
                var native=prefabs[parent].GetComponent<Plant>();
                if(native!=null){plant.plantTag=native.plantTag;plant.bulletLayer=native.bulletLayer;
                    plant.zombieLayer=SpeedyVariantMath.RuntimeMask(plant.zombieLayer.value,native.zombieLayer.value,LayerMask.GetMask("Zombie"));
                    plant.plantLayer=native.plantLayer;plant.potLayer=native.potLayer;}
            }
            if(id==MiniGarlic.ID || id==Bamblocky.ID){var tag=plant.plantTag;tag.puffPlant=true;plant.plantTag=tag;}
            if(id==FlashpointShroom.ID)V11PlantsBootstrap.EnsureShooterRuntimeReferences(obj.GetComponent<PeaScaredy>(),"Flashpoint-shroom");
        }
        [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
        private static class Stats { [HarmonyPostfix,HarmonyPriority(Priority.Last)] private static void Postfix()=>RefreshStats(); }
        // 4.0 ordinary bites call DecreaseHealth, not RealTakeDamage.
        // Avoid another complex IDamageMaker TakeDamage trampoline.
        [HarmonyPatch(typeof(Plant),"DecreaseHealth")]
        private static class CapHealthLoss
        {
            [HarmonyPrefix] private static void Prefix(Plant __instance,ref int __0)
            {if(__instance!=null && (int)__instance.thePlantType==MiniGarlic.ID && __0>0)__0=V14FourPlantRules.MiniGarlicDamage(__0);}
        }
        [HarmonyPatch(typeof(Zombie),"EatEffect")]
        private static class GarlicBite
        {
            [HarmonyPrefix] private static bool Prefix(Zombie __instance,Plant __0,ref bool __result)
            {
                if(__0==null || (int)__0.thePlantType!=MiniGarlic.ID)return true;
                NativeFlashpointEffects.EatGarlic(__instance,__0);
                __result=true;
                return false;
            }
        }
    }
}
namespace PlantsPlus.Plants
{
    public sealed class MiniGarlic:MonoBehaviour
    {
        public const int ID=6048;
        public MiniGarlic(IntPtr ptr):base(ptr){}
        public void Start()=>Core.V14FourPlants.Configure(gameObject);
    }
    public sealed class Bamblocky:MonoBehaviour
    {
        public const int ID=6049;
        public Bamblocky(IntPtr ptr):base(ptr){}
        public void Start()=>Core.V14FourPlants.Configure(gameObject);
    }
}
