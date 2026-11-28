using System;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class PumblockSunbuster
    {
        internal const int Pumblock=6071,Sunbuster=6072;
        internal static void OnStart()
        {
            try
            {
                Register(Pumblock,"pumblock","Pumpkin","Bamboo",PlantType.Pumpkin,PlantType.Bamboo,
                    AlmanacContent.Pumblock,4000,0,125,null,"idle");
                CustomCore.TypeMgrExtra.IsPumpkin.Add((PlantType)Pumblock);
                CustomCore.TypeMgrExtra.UncrashablePlants.Add((PlantType)Pumblock);
            }
            catch(Exception e){Plugin.Logger.LogError("[Pumblock] "+e);}
            try
            {
                Register(Sunbuster,"sunbuster","Gravebuster","Gravebuster",PlantType.SunFlower,PlantType.Gravebuster,
                    AlmanacContent.Sunbuster,300,25,75,Il2CppType.Of<Plants.SunbusterRuntime>(),"idle","prebust","bust");
            }
            catch(Exception e){Plugin.Logger.LogError("[Sunbuster] "+e);}
        }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void Register(int id,string asset,string model,string native,PlantType a,PlantType b,
            AlmanacEntry entry,int hp,float interval,int cost,Il2CppSystem.Type? runtime,params string[] clips)
        {
            if(Enum.IsDefined(typeof(PlantType),id))throw new InvalidOperationException("ID collision: "+id);
            var bundle=CustomCore.GetAssetBundle(typeof(PumblockSunbuster).Assembly,"PlantsPlus.Resources.AssetBundles."+asset);
            var obj=bundle?.GetAsset<GameObject>(model+"Prefab");
            var preview=bundle?.GetAsset<GameObject>(model+"Preview");
            if(bundle==null||obj==null||preview==null)throw new InvalidOperationException("Missing "+asset+" prefabs");
            obj.tag="Plant";preview.tag="Preview";
            V11PlantsBootstrap.IsolateAnimationClips(bundle,obj,entry.Name,clips);
            NativePlantRegistration.Register(id,obj,preview,new(){((int)a,(int)b),((int)b,(int)a)},0,interval,0,hp,15,cost,native,runtime);
            entry=AlmanacContent.ForCurrentLanguage(entry);
            CustomCore.AddPlantAlmanacStrings((PlantType)id,entry.Name,entry.Info,entry.Introduce,cost);
        }
        [HarmonyPatch(typeof(Plant),nameof(Plant.Start))]
        private static class PumblockStart
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance)
            {
                if((int)__instance.thePlantType!=Pumblock)return;
                __instance.anim=V11PlantsBootstrap.ApplyExactLocalAnimationController(__instance.gameObject,"Pumblock");
                if(__instance.axis==null)__instance.axis=__instance.transform.Find("Shadow")??__instance.transform;
            }
        }
        [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
        private static class PumblockHealth
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix()
            {
                var type=(PlantType)Pumblock;
                var pumpkin=PlantDataManager.GetPlantData(PlantType.Pumpkin);
                if(pumpkin==null||pumpkin.maxHealth<=0||!CustomCore.CustomPlants.TryGetValue(type,out var data))return;
                data.PlantData.maxHealth=pumpkin.maxHealth;
                CustomCore.CustomPlants[type]=data;
                var modified=PlantDataManager.PlantData_Modified;
                if(modified!=null&&modified.ContainsKey(type))modified[type].maxHealth=pumpkin.maxHealth;
            }
        }
        [HarmonyPatch(typeof(Bamboo),"ReplaceSprite")]
        private static class PumblockDamageVisual
        {
            [HarmonyPrefix]private static bool Prefix(Plant __instance)
            {
                if((int)__instance.thePlantType!=Pumblock)return true;
                float hp=(float)__instance.thePlantHealth/Math.Max(1,__instance.thePlantMaxHealth);
                int phase=hp>2f/3f?0:hp>1f/3f?1:2;
                foreach(var r in __instance.GetComponentsInChildren<SpriteRenderer>(true))
                    if(r.gameObject.name.StartsWith("pumpkin_damage",StringComparison.OrdinalIgnoreCase))
                        r.gameObject.SetActive(r.gameObject.name=="pumpkin_damage"+phase);
                return false;
            }
        }
        [HarmonyPatch(typeof(TypeMgr),nameof(TypeMgr.GetPlantTag))]
        private static class PumblockTag
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix(Plant __0)
            {
                if(__0==null||(int)__0.thePlantType!=Pumblock)return;
                var tag=__0.plantTag;tag.pumpkinPlant=true;__0.plantTag=tag;
            }
        }
    }
}
namespace PlantsPlus.Plants
{
    public sealed class SunbusterRuntime:MonoBehaviour
    {
        private Plant? plant;
        private float timer,interval;
        private bool startedGrave;
        public SunbusterRuntime(IntPtr p):base(p){}
        public void Start()
        {
            plant=GetComponent<Plant>();
            interval=PlantDataManager.GetPlantData(PlantType.SunFlower)?.produceInterval??25f;
            if(interval<=0)interval=25f;
            timer=interval;
        }
        public void Update()
        {
            if(plant==null||plant.dying||
                !SuperaquaShroom.IsLiveBoardPlant(plant))return;
            if(Core.EntranceGrave.HasGrave(plant.thePlantColumn,plant.thePlantRow))
            {
                if(!startedGrave)
                {
                    var animator=plant.anim;
                    if(animator==null||!animator.isInitialized||animator.IsInTransition(0))return;
                    int preparation=Animator.StringToHash("Base Layer.prebust");
                    if(!animator.HasState(0,preparation))return;
                    if(animator.GetFloat("Speed")<=0f)animator.SetFloat("Speed",1f);
                    var state=animator.GetCurrentAnimatorStateInfo(0);
                    if(state.IsName("Base Layer.idle"))
                    {
                        // Enter the authored preparation explicitly. Its event
                        // starts digestion; its exit transition starts chewing.
                        animator.ResetTrigger("bust");
                        animator.Play(preparation,0,0f);
                    }
                    startedGrave=true;
                }
                return;
            }
            startedGrave=false;
            if(!plant.Active||GameAPP.theGameStatus!=GameStatus.InGame)return;
            if((timer-=Time.deltaTime)>0)return;
            timer+=interval;
            Core.SunnyBlock.Sun(plant.thePlantColumn,plant.thePlantRow,ItemType.NormalSun);
        }
    }
}
