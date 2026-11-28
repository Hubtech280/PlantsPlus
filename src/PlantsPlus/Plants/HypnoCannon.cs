using System;
using System.Collections.Generic;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Plants;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlantsPlus.Core
{
    internal static class HypnoCannonBootstrap
    {
        internal const int ID=6062,BulletID=8062;
        private static bool registered;
        private static readonly HashSet<int> consumed=new();
        private static readonly HashSet<IntPtr> impacted=new();
        [ThreadStatic]private static Plant? shooting;
        [ThreadStatic]private static ImpactState? impact;
        private sealed class ImpactState
        {
            internal Bullet Bullet=null!;internal PlantType Source;internal Board? Board;
            internal int Column,Row;internal ImpactState? Previous;
        }
        internal static void OnStart()
        {
            if(registered)return;
            if(Enum.IsDefined(typeof(PlantType),ID)||CustomCore.CustomPlants.ContainsKey((PlantType)ID)||
               Enum.IsDefined(typeof(BulletType),BulletID)||CustomCore.CustomBullets.ContainsKey((BulletType)BulletID))
                throw new InvalidOperationException("Hypno Cannon ID collision");
            var assembly=typeof(HypnoCannonBootstrap).Assembly;
            var bundle=CustomCore.GetAssetBundle(assembly,"PlantsPlus.Resources.AssetBundles.hypno_cannob");
            var bullets=CustomCore.GetAssetBundle(assembly,"PlantsPlus.Resources.AssetBundles.hypno_cannon_bullet");
            var prefab=bundle?.GetAsset<GameObject>("CobCannonPrefab");
            var preview=bundle?.GetAsset<GameObject>("CobCannonPreview");
            var missile=bullets?.GetAsset<GameObject>("Bullet_cannon");
            if(prefab==null||preview==null||missile==null)throw new InvalidOperationException("Hypno Cannon model, preview or missile missing");
            prefab.transform.localPosition=Vector3.zero;prefab.tag="Plant";preview.tag="Preview";
            HypnoCannonVisuals.HideShadow(prefab);HypnoCannonVisuals.HideShadow(preview);
            V11PlantsBootstrap.IsolateAnimationClips(bundle!,prefab,"Hypno Cannon","idle","idle2","charge","shooting");
            NativePlantRegistration.Register(ID,prefab,preview,new List<(int,int)>{(8,1120),(1120,8)},
                36,0,1800,300,50,700,"CobCannon",Il2CppType.Of<HypnoCannonModel>());
            var klass=IL2CPP.GetIl2CppClass("Assembly-CSharp.dll","","Bullet_cannon");
            if(klass==IntPtr.Zero)throw new InvalidOperationException("Native cannon missile missing");
            // BulletPoolManager unconditionally adds these on the live clone.
            // Pre-adding a Rigidbody makes its AddComponent return null, aborts
            // CreateBullet and leaves an inert, uninitialized missile on screen.
            foreach(var body in missile.GetComponents<Rigidbody2D>())UnityEngine.Object.DestroyImmediate(body);
            foreach(var group in missile.GetComponents<SortingGroup>())UnityEngine.Object.DestroyImmediate(group);
            var component=missile.AddComponent(Il2CppType.TypeFromPointer(klass,"Bullet_cannon"));
            if(component==null)throw new InvalidOperationException("Hypno Cannon missile attachment failed");
            var bullet=new Bullet(component.Pointer);bullet.theBulletType=(BulletType)BulletID;
            ConfigureBullet(bullet);
            CustomCore.CustomBullets.Add((BulletType)BulletID,missile);
            var entry=AlmanacContent.HypnoCannon;
            CustomCore.AddPlantAlmanacStrings((PlantType)ID,entry.Name,entry.Info,entry.Introduce,700);
            Flags();registered=true;
            Plugin.Logger.LogInfo("[Hypno Cannon] Registered 6062 | native CobCannon + missile8062 | damage + 75% group hypnosis");
        }
        private static void Flags()
        {
            var type=(PlantType)ID;
            if(!CustomCore.TypeMgrExtra.DoubleBoxPlants.Contains(type))CustomCore.TypeMgrExtra.DoubleBoxPlants.Add(type);
            TypeData.DoubleBoxPlants?.Add(type);
        }
        internal static void OnGameInit()
        {
            consumed.Clear();impacted.Clear();Flags();
            var bulletPrefabs=GameAPP.resourcesManager?.bulletPrefabs;
            if(bulletPrefabs!=null&&bulletPrefabs.ContainsKey((BulletType)BulletID)&&bulletPrefabs.ContainsKey(BulletType.Bullet_cannon))
            {
                ConfigureBullet(bulletPrefabs[(BulletType)BulletID].GetComponent<Bullet>());
            }
            var source=PlantDataManager.GetPlantData(PlantType.CobCannon);
            if(source!=null&&CustomCore.CustomPlants.TryGetValue((PlantType)ID,out var custom))
            {
                var data=custom.PlantData;data.attackDamage=source.attackDamage;data.attackInterval=source.attackInterval;
                data.maxHealth=source.maxHealth;data.cd=source.cd;data.cost=source.cost;
                custom.PlantData=data;CustomCore.CustomPlants[(PlantType)ID]=custom;
                var live=PlantDataManager.GetPlantData((PlantType)ID);
                if(live!=null){live.attackDamage=data.attackDamage;live.attackInterval=data.attackInterval;live.maxHealth=data.maxHealth;live.cd=data.cd;live.cost=data.cost;}
                Plugin.Logger.LogInfo("[Hypno Cannon] Native stats | damage="+data.attackDamage+" | health="+data.maxHealth+" | reload="+data.attackInterval);
            }
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs!=null&&prefabs.ContainsKey((PlantType)ID))
            {
                Configure(prefabs[(PlantType)ID]);
                if(prefabs.ContainsKey(PlantType.CobCannon))CopyInitialLoad(prefabs[PlantType.CobCannon].GetComponent<Plant>().Pointer,prefabs[(PlantType)ID].GetComponent<Plant>().Pointer);
            }
        }
        private static unsafe void CopyInitialLoad(IntPtr source,IntPtr target)
        {
            var klass=IL2CPP.GetIl2CppClass("Assembly-CSharp.dll","","CobCannon");
            var field=IL2CPP.GetIl2CppField(klass,"firstLoad");
            if(field==IntPtr.Zero)throw new MissingFieldException("CobCannon","firstLoad");
            bool value=false;IL2CPP.il2cpp_field_get_value(source,field,&value);IL2CPP.il2cpp_field_set_value(target,field,&value);
        }
        internal static void Configure(GameObject obj)
        {
            var p=obj.GetComponent<Plant>();if(p==null)return;
            p.anim=obj.GetComponentInChildren<Animator>(true);p.rb=obj.GetComponent<Rigidbody2D>();p.axis=obj.transform;
            if(p.board==null&&Board.Instance!=null)p.board=Board.Instance;
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs!=null&&prefabs.ContainsKey(PlantType.CobCannon))
            {
                var native=prefabs[PlantType.CobCannon].GetComponent<Plant>();
                // Entity placement moves its axis to the tile, not necessarily
                // the model root. Preserve the native cannon's ground pivot.
                // Before Awake, the stock template's axis field is null. Its
                // actual Entity.Awake anchor is Shadow, NOT the model root.
                var nativeAxis=native.axis??native.transform.Find("Shadow")??native.transform;
                // Native Awake binds axis to Shadow BEFORE Start. Normalize
                // that actual anchor on the template, not a later replacement.
                var ground=obj.transform.Find("Shadow");
                if(ground==null){ground=new GameObject("Shadow").transform;ground.SetParent(obj.transform,false);}
                ground.localPosition=native.transform.InverseTransformPoint(nativeAxis.position);p.axis=ground;
                var tag=native.plantTag;tag.doubleBoxPlant=true;p.plantTag=tag;
                // Native Cob Cannon is size=(1,1); its double-box tag owns the
                // two-cell footprint. A 2x1 size additionally shifts placement.
                p.size=native.size;
                p.zombieLayer=SpeedyVariantMath.RuntimeMask(p.zombieLayer.value,native.zombieLayer.value,LayerMask.GetMask("Zombie"));
                p.bulletLayer=native.bulletLayer;p.plantLayer=native.plantLayer;p.potLayer=native.potLayer;
                var anchor=obj.transform.Find("Shoot");
                if(anchor==null){anchor=new GameObject("Shoot").transform;anchor.SetParent(obj.transform,false);}
                anchor.localPosition=native.shoot==null?Vector3.zero:native.transform.InverseTransformPoint(native.shoot.position);
                p.shoot=anchor;
            }
            V11PlantsBootstrap.ApplyLocalAnimationController(obj,"Hypno Cannon");
            HypnoCannonVisuals.HideShadow(obj);
        }
        private static void ConfigureBullet(Bullet bullet)
        {
            bullet.rb=bullet.GetComponent<Rigidbody2D>();bullet.col=bullet.GetComponent<Collider2D>();
            bullet.shadow=bullet.transform.Find("Shadow");bullet.sortingGroup=bullet.GetComponent<SortingGroup>();
            var prefabs=GameAPP.resourcesManager?.bulletPrefabs;
            if(prefabs!=null&&prefabs.ContainsKey(BulletType.Bullet_cannon))
            {
                var reference=prefabs[BulletType.Bullet_cannon];
                var native=reference.GetComponent<Bullet>();bullet.zombieLayer=native.zombieLayer;
                HypnoCannonVisuals.MatchMissile(bullet.gameObject,reference);
            }
        }
        private static void Hypnotize(ImpactState state)
        {
            if(state.Board==null||Board.Instance!=state.Board)return;
            var survivors=new List<Zombie>();
            foreach(var zombie in TurnaboutRuntime.Candidates(false))
                if(zombie!=null&&HypnoCannonRules.Eligible(Lawnf.GetColumnFromX(zombie.transform.position.x),zombie.theZombieRow,
                    state.Column,state.Row,zombie.Alive,zombie.isMindControlled))survivors.Add(zombie);
            var selected=HypnoCannonRules.Select(survivors.Count,(min,max)=>UnityEngine.Random.Range(min,max));
            foreach(int index in selected)
            {
                var zombie=survivors[index];if(zombie!=null&&zombie.Alive&&!zombie.isMindControlled)NativeTurnaboutHypnosis.Apply(zombie);
            }
        }
        [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
        private static class Stats{[HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix(){if(registered)OnGameInit();}}
        [HarmonyPatch(typeof(Lawnf),nameof(Lawnf.GetPlantPosition))]
        private static class NativePosition
        {
            // Ask the real cannon placement function for its offset, including
            // roof/terrain rules. Do not move the object once in Start: that
            // misses glove moves and preview placement, and can accumulate.
            [HarmonyPrefix,HarmonyPriority(Priority.Last)]private static void Prefix(ref PlantType __3)
            {__3=(PlantType)HypnoCannonRules.PositionType((int)__3);}
        }
        [HarmonyPatch(typeof(CobCannon),"Start")]
        private static class StartReferences
        {[HarmonyPrefix]private static void Prefix(Plant __instance){if((int)__instance.thePlantType==ID)Configure(__instance.gameObject);}}
        [HarmonyPatch(typeof(CobCannon),"FirstLoad")]
        private static class InitialReload
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out bool __state){__state=(int)__instance.thePlantType==ID;if(__state)__instance.thePlantType=PlantType.CobCannon;}
            [HarmonyFinalizer]private static void Finalizer(Plant __instance,bool __state){if(__state&&__instance!=null)__instance.thePlantType=(PlantType)ID;}
        }
        [HarmonyPatch(typeof(CobCannon),"AnimShoot")]
        private static class NativeShot
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out Plant? __state){__state=shooting;shooting=(int)__instance.thePlantType==ID?__instance:null;}
            [HarmonyFinalizer]private static void Finalizer(Plant? __state){shooting=__state;}
        }
        [HarmonyPatch(typeof(CreateBullet),nameof(CreateBullet.SetBullet),new[]{typeof(float),typeof(float),typeof(int),typeof(BulletType),typeof(BulletMoveWay),typeof(bool)})]
        private static class Missile
        {
            [HarmonyPrefix]private static void Prefix(ref BulletType __3){if(shooting!=null&&__3==BulletType.Bullet_cannon)__3=(BulletType)BulletID;}
            [HarmonyPostfix]private static void Postfix(Bullet __result)
            {if(__result!=null&&(int)__result.theBulletType==BulletID){impacted.Remove(__result.Pointer);ConfigureBullet(__result);if(shooting!=null){__result.from=shooting;__result.fromType=(PlantType)ID;}}}
        }
        [HarmonyPatch(typeof(Bullet_cannon),nameof(Bullet_cannon.InitData))]
        private static class MissileReferences
        {
            // Bind the pooled instance before native InitData touches its
            // shadow/collider, not only after CreateBullet has returned.
            [HarmonyPrefix]private static void Prefix(Bullet __instance)
            {if((int)__instance.theBulletType==BulletID)ConfigureBullet(__instance);}
        }
        [HarmonyPatch(typeof(Bullet_cannon),nameof(Bullet_cannon.HitLand))]
        private static class NativeImpact
        {
            [HarmonyPrefix]private static bool Prefix(Bullet __instance,out ImpactState? __state)
            {
                __state=null;if((int)__instance.theBulletType!=BulletID)return true;
                if(!impacted.Add(__instance.Pointer))return false;
                __state=new ImpactState{Bullet=__instance,Source=__instance.fromType,Board=Board.Instance,
                    Column=Lawnf.GetColumnFromX(__instance.cannonPos.x),Row=Lawnf.GetRowFromY(__instance.cannonPos.y),Previous=impact};
                impact=__state;__instance.theBulletType=BulletType.Bullet_cannon;__instance.fromType=PlantType.CobCannon;
                // Convert the group BEFORE native damage. Otherwise ordinary
                // zombies die before the advertised hypnosis can ever happen.
                try{Hypnotize(__state);}catch(Exception error){Plugin.Logger.LogError("[Hypno Cannon] Impact hypnosis failed: "+error);}
                return true;
            }
            [HarmonyFinalizer]private static void Finalizer(ImpactState? __state)
            {if(__state==null)return;Restore(__state);impact=__state.Previous;}
        }
        private static void Restore(ImpactState state)
        {if(state.Bullet!=null){state.Bullet.theBulletType=(BulletType)BulletID;state.Bullet.fromType=state.Source;}}
        [HarmonyPatch(typeof(Bullet),nameof(Bullet.Die))]
        private static class PoolIdentity
        {
            // Restore BEFORE native Die reads its pool key. Never put a custom
            // purple missile into the shared vanilla cannon pool.
            [HarmonyPrefix,HarmonyPriority(Priority.First)]private static void Prefix(Bullet __instance)
            {for(var state=impact;state!=null;state=state.Previous)if(state.Bullet.Pointer==__instance.Pointer){Restore(state);return;}}
        }
        [HarmonyPatch(typeof(Zombie),nameof(Zombie.EatEffect))]
        private static class Bite
        {
            [HarmonyPrefix]private static bool Prefix(Zombie __instance,Plant __0,ref bool __result)
            {
                if(__0==null||(int)__0.thePlantType!=ID||__instance==null||!__instance.Alive||__instance.isMindControlled||__0.dying||Board.Instance==null)return true;
                if(consumed.Contains(__0.GetInstanceID())){__result=true;return false;}
                try
                {
                    NativeTurnaboutHypnosis.Apply(__instance);
                    consumed.Add(__0.GetInstanceID());
                    RoofFusionWork.Queue(Board.Instance,__0,1120,__0.thePlantColumn,__0.thePlantRow);
                    __result=true;return false;
                }
                catch(Exception error){Plugin.Logger.LogError("[Hypno Cannon] Bite failed: "+error);return true;}
            }
        }
    }
}
namespace PlantsPlus.Plants
{
    public sealed class HypnoCannonModel:MonoBehaviour
    {
        public HypnoCannonModel(IntPtr pointer):base(pointer){}
        public void Start()=>Core.HypnoCannonBootstrap.Configure(gameObject);
    }
}
