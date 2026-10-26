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
    internal static class FinalPeas
    {
        internal const int Frost=6056,Magma=6057,FrostShot=8056,LavaShot=8057,MagmaShot=8058;
        private static readonly Dictionary<int,FinalPeaCycle> cycles=new();
        private static bool registered;
        internal static bool IsPea(int id)=>id==Frost || id==Magma;
        internal static void OnStart()
        {
            if(registered)return;
            foreach(int id in new[]{Frost,Magma})
                if(Enum.IsDefined(typeof(PlantType),id)||CustomCore.CustomPlants.ContainsKey((PlantType)id))throw new InvalidOperationException("Pea ID collision "+id);
            foreach(int id in new[]{FrostShot,LavaShot,MagmaShot})
                if(Enum.IsDefined(typeof(BulletType),id)||CustomCore.CustomBullets.ContainsKey((BulletType)id))throw new InvalidOperationException("Pea bullet ID collision "+id);
            var assembly=typeof(FinalPeas).Assembly;
            var frost=CustomCore.GetAssetBundle(assembly,"PlantsPlus.Resources.AssetBundles.frost_pea_bullet");
            var magma=CustomCore.GetAssetBundle(assembly,"PlantsPlus.Resources.AssetBundles.magma_pea_bullet");
            var ice=frost?.GetAsset<GameObject>("Bullet_pea")??throw new InvalidOperationException("Frost special asset missing");
            var lava=magma?.GetAsset<GameObject>("Bullet_lava")??throw new InvalidOperationException("Magma normal asset missing");
            var rock=magma?.GetAsset<GameObject>("Bullet_magma")??throw new InvalidOperationException("Magma special asset missing");
            foreach(var obj in new[]{ice,lava,rock})foreach(var stale in obj.GetComponents<Bullet>())UnityEngine.Object.DestroyImmediate(stale);
            CustomCore.RegisterCustomBullet<Bullet_snowBall,FrostPeaProjectile>((BulletType)FrostShot,ice);
            CustomCore.RegisterCustomBullet<Bullet_pea_jala,MagmaPeaProjectile>((BulletType)LavaShot,lava);
            CustomCore.RegisterCustomBullet<Bullet_fireMelon,MagmaPeaProjectile>((BulletType)MagmaShot,rock);
            Register<FrostPea>(Frost,"frost_pea","SnowPeashooterPrefab","SnowPeaShooterPreview","idle","shoot",(int)PlantType.SnowPeaShooter,(int)PlantType.IceShroom,2f,50);
            Register<MagmaPea>(Magma,"magma_pea","PeashooterPrefab","PeaShooterPreview","mp_idle","mp_shoot",(int)PlantType.JalaPeashooter,(int)PlantType.Jalapeno,1f,40);
            registered=true;
        }
        private static void Register<T>(int id,string resource,string prefabName,string previewName,string idle,string shoot,int left,int right,float interval,int damage) where T:MonoBehaviour
        {
            var bundle=CustomCore.GetAssetBundle(typeof(FinalPeas).Assembly,"PlantsPlus.Resources.AssetBundles."+resource);
            var prefab=bundle?.GetAsset<GameObject>(prefabName)??throw new InvalidOperationException(resource+" model missing");
            var preview=bundle!.GetAsset<GameObject>(previewName)??throw new InvalidOperationException(resource+" portrait missing");
            foreach(var stale in prefab.GetComponents<Plant>())UnityEngine.Object.DestroyImmediate(stale);
            string label=id==Frost?"Frost Pea":"Magma Pea";
            V11PlantsBootstrap.IsolateAnimationClips(bundle,prefab,label,idle,shoot);
            // Retain native Shooter animation/timing. Our Shoot1 prefix emits
            // only these two plants' shots without detouring its shared getter.
            CustomCore.RegisterCustomPlant<Shooter,T>(id,prefab,preview,new List<(int,int)>{(left,right),(right,left)},interval,0,damage,300,7.5f,0);
            var entry=FinalPeaAlmanac.Create(id,LocalizationBridge.Current);
            CustomCore.AddPlantAlmanacStrings((PlantType)id,entry.Name,entry.Info,entry.Introduce,0);
        }
        internal static void OnGameInit()
        {
            cycles.Clear();
            foreach(int id in new[]{Frost,Magma})
            {
                var type=(PlantType)id;var parent=id==Frost?PlantType.SnowPeaShooter:PlantType.JalaPeashooter;
                var source=PlantDataManager.GetPlantData(parent);
                if(source!=null && CustomCore.CustomPlants.TryGetValue(type,out var custom))
                {
                    custom.PlantData.cost=source.cost;custom.PlantData.cd=source.cd;custom.PlantData.maxHealth=source.maxHealth;
                    custom.PlantData.attackDamage=id==Frost?50:40;custom.PlantData.attackInterval=id==Frost?2:1;
                    CustomCore.CustomPlants[type]=custom;
                    var data=PlantDataManager.GetPlantData(type);
                    if(data!=null){data.cost=source.cost;data.cd=source.cd;data.maxHealth=source.maxHealth;data.attackDamage=custom.PlantData.attackDamage;data.attackInterval=custom.PlantData.attackInterval;}
                }
                var prefabs=GameAPP.resourcesManager?.plantPrefabs;
                if(prefabs!=null&&prefabs.ContainsKey(type))Configure(prefabs[type]);
            }
        }
        internal static void Configure(GameObject obj)
        {
            var plant=obj.GetComponent<Shooter>();if(plant==null)return;
            int id=(int)plant.thePlantType;if(!IsPea(id))return;
            V11PlantsBootstrap.EnsureShooterRuntimeReferences(plant,id==Frost?"Frost Pea":"Magma Pea");
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs!=null && prefabs.ContainsKey(PlantType.Peashooter))
            {
                var source=prefabs[PlantType.Peashooter].GetComponent<Plant>();
                if(source!=null){plant.plantTag=source.plantTag;plant.zombieLayer=source.zombieLayer;plant.plantLayer=source.plantLayer;plant.bulletLayer=source.bulletLayer;plant.potLayer=source.potLayer;}
            }
            V11PlantsBootstrap.ApplyNativeShooterControllerWithLocalClips(obj,id==Frost?"Frost Pea":"Magma Pea",PlantType.Peashooter);
        }
        internal static void Forget(GameObject obj){var shooter=obj?.GetComponent<Shooter>();if(shooter!=null)cycles.Remove(shooter.GetInstanceID());}
        [HarmonyPatch(typeof(Bullet_cabbage),nameof(Bullet_cabbage.RotateUpdate))]
        private static class FrostRotation
        {
            // FixedUpdate still runs the native movement and collision path.
            // Only its separate spinning-sprite callback is suppressed.
            [HarmonyPrefix]private static bool Prefix(Bullet_cabbage __instance)=>FinalPeaVisualPolicy.AllowsRotation((int)__instance.theBulletType);
        }
        [HarmonyPatch(typeof(CreateBullet),nameof(CreateBullet.SetBullet),new Type[]{typeof(float),typeof(float),typeof(int),typeof(BulletType),typeof(BulletMoveWay),typeof(bool)})]
        private static class MagmaVisual
        {
            private static int failures;
            [HarmonyPostfix]private static void Postfix(Bullet __result)
            {
                if(__result==null)return;
                int type=(int)__result.theBulletType;
                if(type!=LavaShot && type!=MagmaShot)return;
                var reference=type==LavaShot?BulletType.Bullet_pea_jala:BulletType.Bullet_fireMelon;
                var prefabs=GameAPP.resourcesManager?.bulletPrefabs;
                if(prefabs!=null && prefabs.ContainsKey(reference) && FinalPeaVisuals.MatchBody(__result.gameObject,prefabs[reference],FinalPeaVisualPolicy.ScaleMultiplier(type)))return;
                if(failures++<3)Plugin.Logger.LogWarning("[Magma Pea] Projectile visual reference unavailable; authored scale retained for "+type);
            }
        }
        [HarmonyPatch(typeof(Shooter),"Shoot1")]
        private static class Shot
        {
            [HarmonyPrefix]private static bool Prefix(Shooter __instance,ref Bullet __result)
            {
                int id=(int)__instance.thePlantType;
                if(!IsPea(id))return true;
                __result=null!;
                if(!SuperaquaShroom.IsLiveBoardPlant(__instance))return false;
                var creator=CreateBullet.Instance;if(creator==null)return false;
                if(__instance.shoot==null)V11PlantsBootstrap.EnsureShooterRuntimeReferences(__instance,id==Frost?"Frost Pea":"Magma Pea");
                if(__instance.shoot==null)return false;
                int key=__instance.GetInstanceID();
                if(!cycles.TryGetValue(key,out var cycle))cycles[key]=cycle=new FinalPeaCycle(id==Frost?3:5);
                int type=cycle.NextType(id==Frost?97:LavaShot,id==Frost?FrostShot:MagmaShot);
                var origin=__instance.shoot.position;
                // Same native factory, muzzle, row, movement and throw sounds
                // as Shooter.Shoot1; never call its virtual getter/wrapper.
                var bullet=creator.SetBullet(origin.x,origin.y,__instance.thePlantRow,(BulletType)type,BulletMoveWay.MoveRight,false);
                if(bullet!=null)
                {
                    bullet.Damage=type==FrostShot?100:__instance.attackDamage;
                    bullet.Team=__instance.Team;bullet.shootingLevel=__instance.shootingLevel;
                    bullet.from=__instance;bullet.fromType=__instance.thePlantType;
                    GameAPP.PlaySound(UnityEngine.Random.Range(3,5),.5f,1f);
                }
                __result=bullet!;
                return false;
            }
        }
        [HarmonyPatch(typeof(Bullet_snowBall),"HitZombie")]
        private static class IceImpact
        {
            [HarmonyPrefix]private static void Prefix(Bullet_snowBall __instance,Zombie __0)
            {
                if((int)__instance.theBulletType==FrostShot && __0!=null && __0.Alive)
                {
                    // SnowBall.HitLand calls this area routine, whereas its
                    // HitZombie only damages/chills the direct victim. Use
                    // the same area effect at direct impact, before knockback
                    // moves the impact's centre. The primary hit stays 100.
                    __instance.AttackOtherZombie(__0,MelonSputterType.Freeze);
                    NativeTrioEffects.KnockBack(__0);
                }
            }
        }
        [HarmonyPatch(typeof(Lawnf),nameof(Lawnf.IsSuperPlant))]
        private static class SuperCategory{[HarmonyPostfix]private static void Postfix(PlantType __0,ref bool __result){if(IsPea((int)__0))__result=true;}}
        [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
        private static class Stats{[HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix(){if(registered)OnGameInit();}}

        // Every conversion receives its own live source: FirePeas retires it.
        [HarmonyPatch(typeof(SuperTorch),"OnTriggerEnter2D")]
        private static class Infernowood
        {
            [HarmonyPrefix]private static bool Prefix(SuperTorch __instance,Collider2D __0)
            {
                var bullet=__0?.GetComponent<Bullet>();
                if(bullet==null || ((int)bullet.theBulletType!=LavaShot && (int)bullet.theBulletType!=MagmaShot))return true;
                if(bullet.torchWood!=null || bullet.shootByZombie || bullet.Team!=__instance.Team)return false;
                bool special=(int)bullet.theBulletType==MagmaShot;
                var action=Board.Instance?.boardAction;if(action==null)return false;
                if(special){action.FirePeas(bullet,__instance,30,(BulletType)107,true);return false;}
                var position=bullet.transform.position;
                var row=bullet.theBulletRow;var damage=bullet.Damage;var team=bullet.Team;var source=bullet.from;var fromType=bullet.fromType;var way=bullet.MoveWay;
                var extra=new Bullet[2];
                for(int i=0;i<extra.Length;i++)
                {
                    extra[i]=CreateBullet.Instance.SetBullet(position.x,position.y,row,(BulletType)LavaShot,way,false);
                    extra[i].Damage=damage;extra[i].Team=team;extra[i].from=source;extra[i].fromType=fromType;
                }
                action.FirePeas(bullet,__instance,30,(BulletType)87,true);
                for(int i=0;i<extra.Length;i++)
                {
                    var phoenix=action.FirePeas(extra[i],__instance,30,(BulletType)87,false);
                    // Cosmetic spacing is based on the authored projectile collider.
                    if(phoenix!=null)phoenix.transform.position+=new Vector3(0,(i==0?-1:1)*__0.bounds.size.y,0);
                }
                return false;
            }
        }
    }
}
namespace PlantsPlus.Plants
{
    public sealed class FrostPea:MonoBehaviour
    {public FrostPea(IntPtr p):base(p){} public void Start()=>Core.FinalPeas.Configure(gameObject);public void OnDestroy()=>Core.FinalPeas.Forget(gameObject);}
    public sealed class MagmaPea:MonoBehaviour
    {public MagmaPea(IntPtr p):base(p){} public void Start()=>Core.FinalPeas.Configure(gameObject);public void OnDestroy()=>Core.FinalPeas.Forget(gameObject);}
    public sealed class FrostPeaProjectile:MonoBehaviour
    {
        public FrostPeaProjectile(IntPtr p):base(p){}
        public void OnEnable()
        {
            // Each pooled flight starts at the supplied artwork's neutral
            // rotation, rather than keeping a previous use's spinning pose.
            Core.FinalPeaVisuals.ResetFrostSprite(gameObject);
        }
    }
    public sealed class MagmaPeaProjectile:MonoBehaviour{public MagmaPeaProjectile(IntPtr p):base(p){}}
}
