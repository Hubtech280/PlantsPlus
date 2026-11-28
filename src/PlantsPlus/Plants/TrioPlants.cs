using System;
using System.Collections.Generic;
using System.Reflection;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using PlantsPlus.Plants;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class TrioPlants
    {
        internal static readonly int[] IDs={BigCrunchweed.ID,Lureweed.ID,BoltShroom.ID};
        internal static string Label(int id)=>id==BigCrunchweed.ID?"Big Crunchweed":id==Lureweed.ID?"Lureweed":"Bolt-shroom";
        internal static PlantType Parent(int id)=>id==BigCrunchweed.ID?PlantType.SquashSpike:id==Lureweed.ID?PlantType.Caltrop:(PlantType)LobShroom.ID;
        private static bool registered;
        internal static GameObject? ElectricImpact;
        internal static RuntimeAnimatorController? ElectricImpactController;
        internal static void OnStart()
        {
            if(registered)return;
            foreach(int id in IDs)if(Enum.IsDefined(typeof(PlantType),id)||CustomCore.CustomPlants.ContainsKey((PlantType)id))throw new InvalidOperationException("Trio ID collision: "+id);
            if(Enum.IsDefined(typeof(BulletType),BoltProjectile.ID)||CustomCore.CustomBullets.ContainsKey((BulletType)BoltProjectile.ID))throw new InvalidOperationException("Bolt bullet ID collision");
            var bulletBundle=CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(),"PlantsPlus.Resources.AssetBundles.bolt_bullet");
            var projectile=bulletBundle?.GetAsset<GameObject>("Bullet_pea")??throw new InvalidOperationException("Bolt bullet prefab missing");
            ElectricImpact=projectile.transform.Find("Electricity")?.gameObject;
            ElectricImpactController=projectile.GetComponent<Animator>()?.runtimeAnimatorController;
            foreach(var stale in projectile.GetComponents<Bullet>())UnityEngine.Object.DestroyImmediate(stale);
            CustomCore.RegisterCustomBullet<Bullet_puff,BoltProjectile>((BulletType)BoltProjectile.ID,projectile);
            Register<Caltrop,BigCrunchweed>(BigCrunchweed.ID,"big_crunchweed","SquashSpike",PlantType.NuclearSquash,(int)PlantType.Caltrop);
            Register<Caltrop,Lureweed>(Lureweed.ID,"lureweed","Caltrop",PlantType.Caltrop,(int)PlantType.Magnetshroom);
            Register<Cabbage,BoltShroom>(BoltShroom.ID,"bolt_shroom","SmallPuff",PlantType.ElectricOnion,LobShroom.ID);
            ShrapnelRules.EnsurePuff(CustomCore.TypeMgrExtra.IsPuff,(PlantType)BoltShroom.ID);
            foreach(int id in new[]{BigCrunchweed.ID,Lureweed.ID})if(!CustomCore.TypeMgrExtra.IsCaltrop.Contains((PlantType)id))CustomCore.TypeMgrExtra.IsCaltrop.Add((PlantType)id);
            registered=true;
        }
        private static void Register<TBase,TBehaviour>(int id,string resource,string asset,PlantType a,int b) where TBase:Plant where TBehaviour:MonoBehaviour
        {
            var bundle=CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(),"PlantsPlus.Resources.AssetBundles."+resource);
            var prefab=bundle?.GetAsset<GameObject>(asset+"Prefab");var preview=bundle?.GetAsset<GameObject>(asset+"Preview");
            if(bundle==null||prefab==null||preview==null)throw new InvalidOperationException(Label(id)+" assets missing");
            prefab.transform.localPosition=Vector3.zero;
            foreach(var stale in prefab.GetComponents<Plant>())UnityEngine.Object.DestroyImmediate(stale);
            V11PlantsBootstrap.IsolateAnimationClips(bundle,prefab,Label(id),id==BoltShroom.ID?new[]{"bolt_idle","bolt_shoot"}:new[]{"idle","attack"});
            CustomCore.RegisterCustomPlant<TBase,TBehaviour>(id,prefab,preview,new List<(int,int)>{((int)a,b),(b,(int)a)},1.5f,0f,20,300,7.5f,id==BoltShroom.ID?0:100);
            var entry=id==BigCrunchweed.ID?AlmanacContent.BigCrunchweed:id==Lureweed.ID?AlmanacContent.Lureweed:AlmanacContent.BoltShroom;
            CustomCore.AddPlantAlmanacStrings((PlantType)id,entry.Name,entry.Info,entry.Introduce,id==BoltShroom.ID?0:100);
            Plugin.Logger.LogInfo("[Three fusions] Registered "+Label(id)+" | ID="+id);
        }
        internal static void RefreshStats()
        {
            foreach(int id in IDs)
            {
                var type=(PlantType)id;if(!CustomCore.CustomPlants.TryGetValue(type,out var custom))continue;
                var source=PlantDataManager.GetPlantData(Parent(id));if(source==null)continue;
                PairPlantDataMirror.TryCopy(source,custom.PlantData,(a,b)=>{b.attackInterval=a.attackInterval;b.produceInterval=a.produceInterval;b.attackDamage=a.attackDamage;b.maxHealth=a.maxHealth;b.cd=a.cd;b.cost=a.cost;});
                CustomCore.CustomPlants[type]=custom;
                var modified=PlantDataManager.PlantData_Modified;
                if(modified!=null&&modified.ContainsKey(type)){var data=modified[type];data.attackInterval=source.attackInterval;data.produceInterval=source.produceInterval;data.attackDamage=source.attackDamage;data.maxHealth=source.maxHealth;data.cd=source.cd;data.cost=source.cost;}
            }
        }
        internal static void OnGameInit()
        {
            MiniSquashWork.Clear();
            RefreshStats();var puff=(PlantType)BoltShroom.ID;
            TypeData.CaltropPlants?.Add((PlantType)BigCrunchweed.ID);
            TypeData.CaltropPlants?.Add((PlantType)Lureweed.ID);
            ShrapnelRules.EnsurePuff(CustomCore.TypeMgrExtra.IsPuff,puff);TypeData.PuffPlants?.Add(puff);
            var strong=(PlantType)BigCrunchweed.ID;
            if(!CustomCore.CustomUltimatePlants.Contains(strong))CustomCore.AddUltimatePlant(strong);
            if(!CustomCore.CustomStrongUltimatePlants.ContainsKey(strong))CustomCore.RegisterCustomStrongUltimatePlant(strong,(int)TravelUnlocks.UltimateLanternSplit);
            if(!TravelDictionary.allStrongUltimtePlant.Contains(strong))TravelDictionary.allStrongUltimtePlant.Add(strong);
            if(!TravelDictionary.PlantInfo.ContainsKey(strong))TravelDictionary.PlantInfo.Add(strong,new Il2CppSystem.ValueTuple<Il2CppSystem.Nullable<PlantType>,Il2CppSystem.Object,Il2CppSystem.Object,bool>(new Il2CppSystem.Nullable<PlantType>(strong),null!,null!,true));
            else TravelDictionary.PlantInfo[strong].Item4=true;
            foreach(int id in IDs)if(GameAPP.resourcesManager?.plantPrefabs!=null&&GameAPP.resourcesManager.plantPrefabs.ContainsKey((PlantType)id))Configure(GameAPP.resourcesManager.plantPrefabs[(PlantType)id]);
            AlmanacCompatibility.RefreshLoadedData();
        }
        internal static void Configure(GameObject obj)
        {
            var plant=obj.GetComponent<Plant>();if(plant==null)return;
            int id=(int)plant.thePlantType;bool bolt=id==BoltShroom.ID;
            if(plant.anim==null)plant.anim=obj.GetComponentInChildren<Animator>(true);
            if(plant.axis==null)plant.axis=obj.transform;
            if(plant.rb==null)plant.rb=obj.GetComponent<Rigidbody2D>();
            if(plant.board==null&&Board.Instance!=null)plant.board=Board.Instance;
            var parent=bolt?PlantType.Cabbagepult:PlantType.Caltrop;
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs!=null&&prefabs.ContainsKey(parent))
            {
                var native=prefabs[parent].GetComponent<Plant>();
                if(native!=null){plant.plantTag=native.plantTag;plant.bulletLayer=native.bulletLayer;plant.plantLayer=native.plantLayer;plant.potLayer=native.potLayer;plant.zombieLayer=SpeedyVariantMath.RuntimeMask(plant.zombieLayer.value,native.zombieLayer.value,LayerMask.GetMask("Zombie"));}
                if(!bolt){var caltrop=obj.GetComponent<Caltrop>();var original=prefabs[parent].GetComponent<Caltrop>();if(caltrop!=null&&original!=null)caltrop.range=original.range;}
            }
            if(bolt){var tag=plant.plantTag;tag.puffPlant=true;plant.plantTag=tag;V11PlantsBootstrap.EnsureShooterRuntimeReferences(obj.GetComponent<Cabbage>(),Label(id));V11PlantsBootstrap.ApplyNativeShooterControllerWithLocalClips(obj,Label(id),parent);}
            else
            {
                var tag=plant.plantTag;
                tag.caltropPlant=TrioRules.ContactTag(tag.caltropPlant,id);
                plant.plantTag=tag;
                V11PlantsBootstrap.ApplyNativeContactControllerWithLocalClips(obj,Label(id));
            }
        }
        [HarmonyPatch(typeof(TypeMgr),nameof(TypeMgr.GetPlantTag))]
        private static class ContactCategory
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix(Plant __0)
            {
                if(__0==null)return;int id=(int)__0.thePlantType;
                if(id!=BigCrunchweed.ID&&id!=Lureweed.ID)return;
                var tag=__0.plantTag;tag.caltropPlant=TrioRules.ContactTag(tag.caltropPlant,id);__0.plantTag=tag;
            }
        }
        [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
        private static class Stats{[HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix()=>RefreshStats();}
    }
}
namespace PlantsPlus.Plants
{
    public sealed class BigCrunchweed:MonoBehaviour
    {
        public const int ID=6052;
        public BigCrunchweed(IntPtr ptr):base(ptr){}
        public void Start()
        {
            Core.TrioPlants.Configure(gameObject);
            var plant=GetComponent<Caltrop>();
            if(plant!=null&&plant.board!=null&&SuperaquaShroom.IsLiveBoardPlant(plant))MiniSquashWork.EnsureRunner(plant.board);
        }
    }
    public sealed class Lureweed:MonoBehaviour
    {public const int ID=6053;public Lureweed(IntPtr ptr):base(ptr){} public void Start()=>Core.TrioPlants.Configure(gameObject);}
    public sealed class BoltShroom:MonoBehaviour
    {public const int ID=6054;public BoltShroom(IntPtr ptr):base(ptr){} public void Start()=>Core.TrioPlants.Configure(gameObject);}
}
