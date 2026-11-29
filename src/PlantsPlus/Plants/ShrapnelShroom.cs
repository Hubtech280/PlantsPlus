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
    internal static class ShrapnelBootstrap
    {
        private static GameObject? normalVisual, specialVisual;
        private static bool registered;
        private static bool effectErrorLogged;
        private static readonly HashSet<IntPtr> skinnedShots=new();
        internal const string NativeBlackHoleResource="particle/anim/blackhole/BlackHole";
        // These native AdvBuff names are mangled in the installed interop
        // assembly; values 10/11 are the SP pierce/split and damage modifiers.
        private const AdvBuff PierceModifier=(AdvBuff)10;
        private const AdvBuff DamageModifier=(AdvBuff)11;
        internal static void OnStart()
        {
            if(registered) return;
            try
            {
                var assembly=Assembly.GetExecutingAssembly();
                var bundle=CustomCore.GetAssetBundle(assembly,"PlantsPlus.Resources.AssetBundles.shrapnel_shroom");
                var bullets=CustomCore.GetAssetBundle(assembly,"PlantsPlus.Resources.AssetBundles.shrapnel_shroom_bullet");
                var prefab=bundle?.GetAsset<GameObject>("UltimateSnowGatlingPuffPrefab");
                var preview=bundle?.GetAsset<GameObject>("UltimateSnowGatlingPuffPreview");
                normalVisual=bullets?.GetAsset<GameObject>("Bullet_smallIceSpark2");
                specialVisual=bullets?.GetAsset<GameObject>("Bullet_smallIceSpark_sp2");
                if(bundle==null || prefab==null || preview==null || normalVisual==null || specialVisual==null)
                    throw new InvalidOperationException("Shrapnel plant/preview/two projectile assets missing.");
                if(Enum.IsDefined(typeof(PlantType),ShrapnelShroom.ID) || CustomCore.CustomPlants.ContainsKey((PlantType)ShrapnelShroom.ID))
                    throw new InvalidOperationException("Shrapnel plant ID collision.");
                V11PlantsBootstrap.IsolateAnimationClips(bundle,prefab,"Shrapnel-shroom","idle","shoot");
                RegisterPuffType();
                CustomCore.RegisterCustomPlant<UltimateSnowGatlingPuff,ShrapnelShroom>(ShrapnelShroom.ID,prefab,preview,
                    new List<(int,int)> {
                        ((int)PlantType.UltimateSnowGatlingPuff,(int)PlantType.UltimateGarlicSplit),
                        ((int)PlantType.UltimateGarlicSplit,(int)PlantType.UltimateSnowGatlingPuff) },
                    1.5f,0f,40,300,7.5f,500);
                var entry=AlmanacContent.ShrapnelShroom;
                CustomCore.AddPlantAlmanacStrings((PlantType)ShrapnelShroom.ID,entry.Name,entry.Info,entry.Introduce,500);
                registered=true;
                Plugin.Logger.LogInfo("[Shrapnel-shroom] Registered | ID=6047 | Ultimizer | SP Gatling Icicle-shroom + Axion Orbiter");
            }
            catch(Exception e){Plugin.Logger.LogError("[Shrapnel-shroom] Registration failed: "+e);}
        }
        internal static bool Ours(Plant plant) => plant!=null && (int)plant.thePlantType==ShrapnelShroom.ID;
        private static void RegisterPuffType()
        {
            var type=(PlantType)ShrapnelShroom.ID;
            // Placement queries TypeMgr.IsPuff before any instance exists.
            // A copied plantTag alone cannot enable native CheckPuff/stacking.
            ShrapnelRules.EnsurePuff(CustomCore.TypeMgrExtra.IsPuff,type);
        }
        internal static bool Ours(Bullet bullet) => bullet!=null && (int)bullet.fromType==ShrapnelShroom.ID;
        internal static bool Special(Bullet bullet) => bullet.theBulletType is BulletType.Bullet_smallIceSpark_sp or BulletType.Bullet_smallIceSpark_sp2;
        internal static void RefreshStats()
        {
            var type=(PlantType)ShrapnelShroom.ID;
            if(!CustomCore.CustomPlants.TryGetValue(type,out var data)) return;
            var source=PlantDataManager.GetPlantData(PlantType.UltimateSnowGatlingPuff);
            if(!PairPlantDataMirror.TryCopy(source,data.PlantData,(a,b)=> {
                b.attackInterval=a.attackInterval;b.produceInterval=a.produceInterval;
                b.attackDamage=a.attackDamage;b.maxHealth=a.maxHealth;b.cd=a.cd;b.cost=a.cost;
            })) return;
            CustomCore.CustomPlants[type]=data;
            var modified=PlantDataManager.PlantData_Modified;
            if(modified!=null && modified.ContainsKey(type))
            {
                var target=modified[type];
                target.attackInterval=source.attackInterval;target.produceInterval=source.produceInterval;
                target.attackDamage=source.attackDamage;target.maxHealth=source.maxHealth;target.cd=source.cd;target.cost=source.cost;
            }
        }
        internal static void OnGameInit()
        {
            RegisterPuffType();
            RefreshStats();
            var type=(PlantType)ShrapnelShroom.ID;
            if(!CustomCore.CustomPlants.ContainsKey(type)) return;
            // Native classification is touched only after game initialization.
            TypeData.PuffPlants?.Add(type);
            if(!CustomCore.CustomUltimatePlants.Contains(type)) CustomCore.AddUltimatePlant(type);
            if(!CustomCore.CustomStrongUltimatePlants.ContainsKey(type))
                CustomCore.RegisterCustomStrongUltimatePlant(type,(int)TravelUnlocks.UltimateLanternSplit);
            if(!TravelDictionary.allStrongUltimtePlant.Contains(type)) TravelDictionary.allStrongUltimtePlant.Add(type);
            if(!TravelDictionary.PlantInfo.ContainsKey(type))
                TravelDictionary.PlantInfo.Add(type,new Il2CppSystem.ValueTuple<Il2CppSystem.Nullable<PlantType>,Il2CppSystem.Object,Il2CppSystem.Object,bool>(
                    new Il2CppSystem.Nullable<PlantType>(type),null!,null!,true));
            else TravelDictionary.PlantInfo[type].Item4=true;
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs!=null && prefabs.ContainsKey(type)) Configure(prefabs[type]);
        }
        internal static void Configure(GameObject obj)
        {
            var plant=obj.GetComponent<UltimateSnowGatlingPuff>();
            if(!Ours(plant)) return;
            V11PlantsBootstrap.ApplyNativeShooterControllerWithLocalClips(obj,"Shrapnel-shroom",PlantType.UltimateSnowGatlingPuff);
            V11PlantsBootstrap.EnsureShooterRuntimeReferences(plant,"Shrapnel-shroom");
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs!=null && prefabs.ContainsKey(PlantType.UltimateSnowGatlingPuff))
            {
                var native=prefabs[PlantType.UltimateSnowGatlingPuff].GetComponent<Plant>();
                if(native!=null) {
                    plant.plantTag=native.plantTag;plant.bulletLayer=native.bulletLayer;
                    plant.zombieLayer=native.zombieLayer;plant.plantLayer=native.plantLayer;plant.potLayer=native.potLayer;
                }
            }
            var tags=plant.plantTag;tags.puffPlant=true;tags.icePlant=false;tags.snowPlant=false;plant.plantTag=tags;
        }
        internal static void MarkShot(Plant plant,Bullet bullet)
        {
            if(!Ours(plant) || bullet==null) return;
            bullet.from=plant;bullet.fromType=(PlantType)ShrapnelShroom.ID;
            ApplySkin(bullet,Special(bullet)?specialVisual:normalVisual);
            skinnedShots.Add(bullet.Pointer);
        }
        // Skin the live instance, never the shared native prefab. The factory
        // restores the native skin on every reuse before its new owner skins it.
        private static void ApplySkin(Bullet bullet,GameObject? template)
        {
            if(template==null) return;
            var source=template.GetComponentsInChildren<SpriteRenderer>(true);
            foreach(var target in bullet.GetComponentsInChildren<SpriteRenderer>(true))
            {
                string path=Path(bullet.transform,target.transform);
                SpriteRenderer? match=null;
                foreach(var candidate in source)
                    if(Path(template.transform,candidate.transform)==path) {match=candidate;break;}
                if(match==null) continue;
                target.sprite=match.sprite;target.color=match.color;target.enabled=match.enabled;
                if(target.transform!=bullet.transform) {
                    target.transform.localPosition=match.transform.localPosition;
                    target.transform.localScale=match.transform.localScale;
                    target.transform.localRotation=match.transform.localRotation;
                }
            }
        }
        private static string Path(Transform root,Transform current)
        {
            string path="";
            while(current!=root && current!=null) {path=current.name+"/"+path;current=current.parent;}
            return path;
        }
        internal static void RestoreNativeSkin(Bullet bullet)
        {
            if(bullet==null || !skinnedShots.Remove(bullet.Pointer)) return;
            var prefabs=GameAPP.resourcesManager?.bulletPrefabs;
            if(prefabs!=null && prefabs.ContainsKey(bullet.theBulletType)) ApplySkin(bullet,prefabs[bullet.theBulletType]);
        }
        internal static void Hit(Bullet bullet,Zombie target)
        {
            if(target==null || !target.Alive || target.isMindControlled || Board.Instance==null) return;
            bool poisoned=target.HasBuff(EffectType.Poison);
            var position=(Vector2)target.transform.position;
            int row=target.theZombieRow;
            var board=Board.Instance;
            bool special=Special(bullet);
            int damage=ShrapnelRules.HitDamage(bullet.Damage,poisoned,!special && Lawnf.TravelAdvanced(DamageModifier));
            // Capture poison BEFORE applying this hit. Only its direct lethal
            // damage can create a field, not a later poison tick or another plant.
            NativeShrapnelDamage.Apply(target,bullet,damage,special?DamageType.Shieldless:DamageType.NormalAll);
            bool dead=target==null || !target.Alive || target.theHealth<=0;
            var proc=ShrapnelRules.AfterHit(special,poisoned,true,dead,UnityEngine.Random.Range(0,100));
            if(!dead && target!=null) {target.SetPoison(10f);for(int i=0;i<5;i++) target.AddPoisonLevel();}
            if(proc==ShrapnelProc.PoisonCloud) Miasma.SetMiasma(position,row,board);
            else if(proc==ShrapnelProc.BlackHole) SpawnBlackHole(position,row,bullet);
            if(!special) Split(bullet);
            ParticleManager.Instance.SetParticle(ParticleType.IceDoomSplat_poison,position,row);
        }
        private static void SpawnBlackHole(Vector2 position,int row,Bullet source)
        {
            var prefabs=GameAPP.resourcesManager?.bulletPrefabs;
            var native=prefabs!=null && prefabs.ContainsKey(BulletType.Bullet_shadow_poison)
                ? prefabs[BulletType.Bullet_shadow_poison].GetComponent<Bullet_shadow_poison>() : null;
            // In 4.2 the particle is just the pooled visual; BlackHole owns gameplay.
            var prefab=native?.holePrefab?.gameObject ?? Resources.Load<GameObject>(NativeBlackHoleResource);
            var board=Board.Instance;
            if(prefab==null||board==null)return;
            var manager=ParticleManager.Instance??ParticleManager.GetOrCreate(board.transform);
            var point=new Vector3(position.x,position.y,0);
            var visual=manager?.Spawn(prefab,point,row,true,default,null)?.GetComponent<Particle>();
            if(visual==null)return;
            var hole=new BlackHole(board,point,visual.Lease,false,false,1f);
            hole.Row=row;hole.fromType=(PlantType)ShrapnelShroom.ID;hole.shootLevel=source.shootingLevel;
            hole.theDamage=source.Damage;
            hole.Begin();
        }
        private static void Split(Bullet bullet)
        {
            if(!ShrapnelRules.ShouldSplit(Lawnf.TravelAdvanced(PierceModifier),bullet.MoveWay==BulletMoveWay.Free,bullet.hitCount)) return;
            var pos=bullet.transform.position;
            foreach(float angle in new[]{-15f,15f})
            {
                var child=CreateBullet.Instance.SetBullet(pos.x,pos.y,bullet.theBulletRow,bullet.theBulletType,BulletMoveWay.Free,false);
                if(child==null) continue;
                child.Damage=ShrapnelRules.SplitDamage(bullet.Damage,bullet.hitCount);
                child.shootingLevel=bullet.shootingLevel;child.from=bullet.from;child.fromType=bullet.fromType;
                child.transform.rotation=Quaternion.Euler(0,0,angle);
                ApplySkin(child,normalVisual);
                skinnedShots.Add(child.Pointer);
            }
        }
        internal static bool InterceptHit(Bullet bullet,Zombie target)
        {
            if(!Ours(bullet)) return true;
            try {Hit(bullet,target);}
            catch(Exception e){if(!effectErrorLogged){effectErrorLogged=true;Plugin.Logger.LogError("[Shrapnel-shroom] Impact failed safely: "+e);}}
            return false;
        }
        [HarmonyPatch(typeof(UltimateSnowGatlingPuff),"GetBulletType")]
        private static class NormalType
        {
            [HarmonyPrefix] private static bool Prefix(UltimateSnowGatlingPuff __instance,ref BulletType __result)
            {if(!Ours(__instance)) return true;__result=BulletType.Bullet_smallIceSpark2;return false;}
        }
        [HarmonyPatch(typeof(Shooter),"Shoot1")]
        private static class NormalShot
        { [HarmonyPostfix] private static void Postfix(Shooter __instance,Bullet __result)=>MarkShot(__instance,__result); }
        [HarmonyPatch(typeof(UltimateSnowGatlingPuff),"Shoot2")]
        private static class SpecialShot
        { [HarmonyPostfix] private static void Postfix(UltimateSnowGatlingPuff __instance,Bullet __result)=>MarkShot(__instance,__result); }
        [HarmonyPatch(typeof(CreateBullet),nameof(CreateBullet.SetBullet))]
        private static class PooledSkin
        { [HarmonyPostfix] private static void Postfix(Bullet __result)=>RestoreNativeSkin(__result); }
        [HarmonyPatch(typeof(Bullet_smallIceSpark2),"HitZombie")]
        private static class NormalHit
        { [HarmonyPrefix] private static bool Prefix(Bullet_smallIceSpark2 __instance,Zombie zombie)=>InterceptHit(__instance,zombie); }
        [HarmonyPatch(typeof(Bullet_smallIceSpark_sp),"HitZombie")]
        private static class SpecialHit
        { [HarmonyPrefix] private static bool Prefix(Bullet_smallIceSpark_sp __instance,Zombie zombie)=>InterceptHit(__instance,zombie); }
        [HarmonyPatch(typeof(Bullet_smallIceSpark_sp2),"HitZombie")]
        private static class SpecialHit2
        { [HarmonyPrefix] private static bool Prefix(Bullet_smallIceSpark_sp2 __instance,Zombie zombie)=>InterceptHit(__instance,zombie); }
        [HarmonyPatch(typeof(Bullet_iceSpark),nameof(Bullet_iceSpark.HitLand))]
        private static class NormalLand
        { [HarmonyPrefix] private static bool Prefix(Bullet_iceSpark __instance)=>Land(__instance); }
        [HarmonyPatch(typeof(Bullet_smallIceSpark_sp),nameof(Bullet_smallIceSpark_sp.HitLand))]
        private static class SpecialLand
        { [HarmonyPrefix] private static bool Prefix(Bullet_smallIceSpark_sp __instance)=>Land(__instance); }
        private static bool Land(Bullet bullet)
        {
            if(!Ours(bullet)) return true;
            bullet.Die();return false;
        }
        [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
        private static class StatsReady
        { [HarmonyPostfix] private static void Postfix()=>RefreshStats(); }
        [HarmonyPatch(typeof(Board),"OnDestroy")]
        private static class ClearBoard
        { [HarmonyPostfix] private static void Postfix(){skinnedShots.Clear();effectErrorLogged=false;} }
    }
}
namespace PlantsPlus.Plants
{
    public sealed class ShrapnelShroom : MonoBehaviour
    {
        public const int ID=6047;
        public ShrapnelShroom(IntPtr pointer):base(pointer) { }
        public void Start()=>Core.ShrapnelBootstrap.Configure(gameObject);
    }
}
