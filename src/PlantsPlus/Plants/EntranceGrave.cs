using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using Il2CppPlaceRule;
using PlantsPlus.Plants;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class EntranceGrave
    {
        internal const int Entrance=6063,Casher=6064,Reward=3000;
        [ThreadStatic] private static Plant? sporeReceiver;
        private static readonly List<ZombieType> tallZombies=new();

        internal static void OnStart()
        {
            Register(Entrance,"entrance-nut","TallNut","HypnoNut",AlmanacContent.EntranceNut,
                new(){(8,1027),(1027,8)},8000,30,125,"idle");
            Register(Casher,"grave_casher","Gravebuster","Gravebuster",AlmanacContent.GraveCasher,
                new(){(31,239),(239,31)},300,7.5f,75,"idle","prebust","bust");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Register(int id,string resource,string model,string native,AlmanacEntry entry,
            List<(int,int)> recipes,int hp,float recharge,int cost,params string[] clips)
        {
            if(Enum.IsDefined(typeof(PlantType),id))throw new InvalidOperationException("Plant ID collision: "+id);
            var bundle=CustomCore.GetAssetBundle(typeof(EntranceGrave).Assembly,"PlantsPlus.Resources.AssetBundles."+resource)
                ??throw new InvalidOperationException("Missing bundle: "+resource);
            var prefab=bundle.GetAsset<GameObject>(model+"Prefab");var preview=bundle.GetAsset<GameObject>(model+"Preview");
            if(prefab==null||preview==null)throw new InvalidOperationException("Missing model/preview: "+resource);
            prefab.transform.localPosition=Vector3.zero;prefab.tag="Plant";preview.tag="Preview";
            V11PlantsBootstrap.IsolateAnimationClips(bundle,prefab,entry.Name,clips);
            NativePlantRegistration.Register(id,prefab,preview,recipes,0,0,0,hp,recharge,cost,native,
                null);
            entry=AlmanacContent.ForCurrentLanguage(entry);
            CustomCore.AddPlantAlmanacStrings((PlantType)id,entry.Name,entry.Info,entry.Introduce,cost);
        }

        private static void AddTallFlag()=>TypeData.TallNutPlants?.Add((PlantType)Entrance);

        internal static void OnGameInit()
        {
            AddTallFlag();
            RefreshEntranceHealth();
            var manager=GameAPP.resourcesManager;
            if(manager==null)return;
            tallZombies.Clear();
            // Tall-nut family entries in the stock roster. 248/262 are
            // Odyssey variants; the native classifications also veto Purgatory.
            foreach(int id in new[]{109,111,126,127,132,134,227})
            {
                var type=(ZombieType)id;
                if(manager.zombiePrefabs!=null&&manager.zombiePrefabs.ContainsKey(type)
                    &&!TypeMgr.UltimateZombie(type)&&!TypeMgr.UltiZombie_level(type)
                    &&!TypeMgr.UltiZombie_level_water(type)&&!TypeMgr.IsBossZombie(type)
                    &&!TypeMgr.IsLeaderZombie(type)&&!TypeMgr.UselessHypnoZombie(type))tallZombies.Add(type);
            }
            Plugin.Logger.LogInfo("[Entrance-nut] Tall-nut summon pool: "+string.Join(", ",tallZombies));
            foreach(int id in new[]{Entrance,Casher,PumblockSunbuster.Sunbuster})
                if(manager.plantPrefabs!=null&&manager.plantPrefabs.ContainsKey((PlantType)id))
                    Configure(manager.plantPrefabs[(PlantType)id].GetComponent<Plant>());
        }

        private static void Configure(Plant plant)
        {
            if(plant==null)return;
            int id=(int)plant.thePlantType;
            if(id!=Entrance&&!IsGraveEater(id))return;
            var obj=plant.gameObject;
            plant.anim=obj.GetComponentInChildren<Animator>(true);
            if(plant.axis==null)plant.axis=obj.transform.Find("Shadow")??obj.transform;
            // Keep the bundle's own transitions and bind its own clips.
            V11PlantsBootstrap.ApplyLocalAnimationController(obj,id==Entrance?"Entrance-nut":id==Casher?"Grave Casher":"Sunbuster");
            if(IsGraveEater(id))RepairGraveSplat(obj);
            else if(id==Entrance)RepairSporeCollider(obj);
        }
        private static bool IsGraveEater(int id)=>id==Casher||id==PumblockSunbuster.Sunbuster;
        internal static bool HasGrave(int col,int row)
        {
            var items=Board.Instance?.griditemArray;
            if(items==null)return false;
            foreach(var item in items)
                if(item!=null&&!item.dying&&item.theItemType==GridItemType.Grave&&
                    item.theItemColumn==col&&item.theItemRow==row)return true;
            return false;
        }
        private static void AliasGravePlacement(int col,int row,ref PlantType type)
        {
            if((int)type==Casher)type=PlantType.Gravebuster;
            else if((int)type==PumblockSunbuster.Sunbuster)
                type=HasGrave(col,row)?PlantType.Gravebuster:PlantType.SunFlower;
        }

        private static void RefreshEntranceHealth()
        {
            var type=(PlantType)Entrance;
            if(!CustomCore.CustomPlants.TryGetValue(type,out var custom))return;
            var tall=PlantDataManager.GetPlantData(PlantType.TallNut);
            if(tall==null||tall.maxHealth<=0)return;
            custom.PlantData.maxHealth=tall.maxHealth;
            CustomCore.CustomPlants[type]=custom;
            var modified=PlantDataManager.PlantData_Modified;
            if(modified!=null&&modified.ContainsKey(type))modified[type].maxHealth=tall.maxHealth;
        }

        [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
        private static class EntranceStats
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix()=>RefreshEntranceHealth();
        }

        private static void RepairGraveSplat(GameObject model)
        {
            var splat=model.transform.Find("GraveSplat");
            if(model.transform.Find("PlantsPlusStockGraveSplat")!=null)return;
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            var source=prefabs!=null&&prefabs.ContainsKey(PlantType.Gravebuster)
                ?prefabs[PlantType.Gravebuster].transform.Find("GraveSplat"):null;
            if(source==null)return;
            var effect=UnityEngine.Object.Instantiate(source.gameObject,model.transform,false);
            effect.name="GraveSplat";
            effect.SetActive(false);
            if(splat!=null)
            {
                splat.name="GraveSplat_BundleDisabled";
                splat.gameObject.SetActive(false);
            }
            var marker=new GameObject("PlantsPlusStockGraveSplat");
            marker.transform.SetParent(model.transform,false);
        }

        private static void RepairSporeCollider(GameObject model)
        {
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs==null||!prefabs.ContainsKey(PlantType.HypnoNut))return;
            var stock=prefabs[PlantType.HypnoNut];
            var source=stock.GetComponentInChildren<Collider2D>(true);
            if(source==null)return;
            var zone=model.GetComponent<BoxCollider2D>()??model.AddComponent<BoxCollider2D>();
            model.layer=source.gameObject.layer;
            zone.enabled=true;
            zone.isTrigger=source.isTrigger;
            if(source.TryCast<BoxCollider2D>() is {} box)
            {
                zone.offset=box.offset;
                zone.size=box.size;
            }
            else
            {
                zone.offset=source.offset;
                zone.size=new Vector2(.7f,1f);
            }
        }


        [HarmonyPatch(typeof(TypeMgr),nameof(TypeMgr.GetPlantTag))]
        private static class NutTags
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)] private static void Postfix(Plant __0)
            {
                if(__0==null||(int)__0.thePlantType!=Entrance)return;
                var tag=__0.plantTag;tag.nutPlant=true;tag.tallNutPlant=true;__0.plantTag=tag;
            }
        }
        [HarmonyPatch(typeof(Plant),nameof(Plant.Start))]
        private static class NativeStart
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance)=>Configure(__instance);
        }
        [HarmonyPatch(typeof(Gravebuster),nameof(Gravebuster.Start))]
        private static class GraveStart
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance)=>Configure(__instance);
            [HarmonyPostfix]private static void Postfix(Plant __instance)
            {
                if((int)__instance.thePlantType==PumblockSunbuster.Sunbuster&&
                    !HasGrave(__instance.thePlantColumn,__instance.thePlantRow)&&__instance.anim!=null)
                    __instance.anim.ResetTrigger("bust");
            }
        }
        [HarmonyPatch(typeof(Gravebuster),nameof(Gravebuster.AnimBustUp))]
        private static class SunbusterBustEvent
        {
            [HarmonyPrefix]private static bool Prefix(Gravebuster __instance)
            {
                if((int)__instance.thePlantType!=PumblockSunbuster.Sunbuster)return true;
                // The stock animation event assumes the stock prefab's effect
                // wiring. Keep native digestion, but play our repaired effect
                // explicitly rather than calling the stock event on this rig.
                if(__instance.dying||__instance.bust!=null)return false;
                var grave=__instance.GridItem_;
                if(grave==null||grave.dying||grave.theItemType!=GridItemType.Grave)
                {
                    Plugin.Logger.LogWarning("[Sunbuster] Skipped bust event: native grave lookup returned no live grave.");
                    return false;
                }
                var digestion=__instance.Busting();
                if(digestion==null)return false;
                __instance.bust=__instance.StartCoroutine(digestion);
                var effect=__instance.transform.Find("GraveSplat");
                if(effect!=null&&__instance.transform.Find("PlantsPlusStockGraveSplat")!=null)
                {
                    effect.gameObject.SetActive(true);
                    var particles=effect.GetComponentInChildren<ParticleSystem>(true);
                    if(particles!=null)particles.Play(true);
                }
                return false;
            }
        }
        [HarmonyPatch(typeof(PlaceManager),nameof(PlaceManager.CanPlace))]
        private static class GravePlacement
        {
            [HarmonyPrefix]private static void Prefix(int __0,int __1,ref PlantType __2)=>AliasGravePlacement(__0,__1,ref __2);
        }
        [HarmonyPatch(typeof(PlaceManager),nameof(PlaceManager.GetRules))]
        private static class GraveRules
        {
            [HarmonyPrefix]private static void Prefix(ref PlantType __0)
            {if((int)__0==Casher)__0=PlantType.Gravebuster;}
        }
        [HarmonyPatch(typeof(PlaceManager),nameof(PlaceManager.GetLayer))]
        private static class GraveLayer
        {
            [HarmonyPrefix]private static void Prefix(ref PlantType __0)
            {if((int)__0==Casher)__0=PlantType.Gravebuster;}
        }
        [HarmonyPatch(typeof(CreatePlant),nameof(CreatePlant.CheckBox))]
        private static class GraveBox
        {
            [HarmonyPrefix]private static void Prefix(int __0,int __1,ref PlantType __2)=>AliasGravePlacement(__0,__1,ref __2);
        }

        // Native HypnoNut owns the seven counters, 100 HP heal, spore
        // consumption and full heal. Only swap the spawn inside that callback.
        [HarmonyPatch(typeof(HypnoNut),nameof(HypnoNut.OnTriggerEnter2D))]
        private static class Spore
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state)
            {__state=sporeReceiver;sporeReceiver=(int)__instance.thePlantType==Entrance?__instance:null;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state)=>sporeReceiver=__state;
        }
        [HarmonyPatch(typeof(CreateZombie),nameof(CreateZombie.SetZombieWithMindControl))]
        private static class Summon
        {
            [HarmonyPrefix]private static bool Prefix(ref ZombieType __1,ref Zombie __result)
            {
                if(sporeReceiver==null)return true;
                if(tallZombies.Count==0){__result=null!;return false;}
                __1=tallZombies[UnityEngine.Random.Range(0,tallZombies.Count)];return true;
            }
        }
        [HarmonyPatch(typeof(Zombie),nameof(Zombie.EatEffect))]
        private static class Bite
        {
            [HarmonyPrefix]private static bool Prefix(Zombie __instance,Plant __0,ref bool __result)
            {
                if(__0==null||(int)__0.thePlantType!=Entrance||__0.dying||!__instance.Alive
                    ||__instance.isMindControlled||UnityEngine.Random.value>=.04f)return true;
                NativeTurnaboutHypnosis.Apply(__instance);
                if(!__instance.isMindControlled)return true;
                __result=true;return false;
            }
        }

        // Hidden secondary recipe: CheckMix passes the existing plant first.
        // Do not publish a second parent pair to the fusion tree.
        [HarmonyPatch(typeof(MixData),nameof(MixData.TryGetMix))]
        private static class NutCard
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix(PlantType a,PlantType b,ref PlantType c,ref bool __result)
            {if(a==PlantType.HypnoNut&&b==PlantType.TallNut){c=(PlantType)Entrance;__result=true;}}
        }
        [HarmonyPatch(typeof(Fertilize),nameof(Fertilize.Upgrade))]
        private static class Fertilizer
        {
            [HarmonyPrefix]private static void Prefix(Fertilize __instance,out Plant? __state)
            {
                var plant=__instance.theTargetPlant;
                __state=!__instance.zombie&&plant!=null&&!plant.dying&&plant.thePlantType==PlantType.HypnoNut?plant:null;
            }
            [HarmonyPostfix]private static void Postfix(Plant? __state)
            {
                if(__state!=null&&!__state.dying&&Board.Instance!=null)
                    RoofFusionWork.Queue(Board.Instance,__state,Entrance,__state.thePlantColumn,__state.thePlantRow);
            }
        }

        [HarmonyPatch(typeof(Gravebuster._Busting_d__5),nameof(Gravebuster._Busting_d__5.MoveNext))]
        private static class Digestion
        {
            [HarmonyPrefix]private static void Prefix(Gravebuster._Busting_d__5 __instance,out (GridItem? Grave,int Id,int Col,int Row) __state)
            {
                __state=default;
                if(__instance.__1__state!=1)return;
                var eater=__instance.__4__this;
                if(eater==null||eater.dying||!IsGraveEater((int)eater.thePlantType))return;
                var grave=eater.GridItem_;
                if(grave!=null&&grave.theItemType==GridItemType.Grave&&!grave.dying)
                    __state=(grave,(int)eater.thePlantType,eater.thePlantColumn,eater.thePlantRow);
            }
            [HarmonyPostfix]private static void Postfix((GridItem? Grave,int Id,int Col,int Row) __state,bool __result)
            {
                // Managed null means no qualifying grave. Unity null instead
                // means the captured grave was destroyed during this step.
                if(__result||ReferenceEquals(__state.Grave,null)||Board.Instance==null)return;
                if(__state.Grave!=null&&!__state.Grave.dying)return;
                if(__state.Id==Casher)Board.Instance.GetMoney(Reward);
                else SunnyBlock.Sun(__state.Col,__state.Row,ItemType.BigSun,50);
            }
        }
    }
}

