using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class TectonicNut
    {
        internal const int ID=6073,Capacity=40,Toughness=20000,BiteDamage=100;

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void OnStart()
        {
            try
            {
                if(Enum.IsDefined(typeof(PlantType),ID))throw new InvalidOperationException("Tectonic-nut ID collision");
                var bundle=CustomCore.GetAssetBundle(typeof(TectonicNut).Assembly,"PlantsPlus.Resources.AssetBundles.tectonic-nut");
                var model=bundle?.GetAsset<GameObject>("MagnetSquashNutPrefab");
                var preview=bundle?.GetAsset<GameObject>("MagnetSquashNutPreview");
                if(bundle==null||model==null||preview==null)throw new InvalidOperationException("Missing Tectonic-nut prefab");
                model.tag="Plant";preview.tag="Preview";
                V11PlantsBootstrap.IsolateAnimationClips(bundle,model,"Tectonic-nut","idle","jump");
                int a=(int)PlantType.MagnetSquashNut,b=(int)PlantType.ObsidianWallNut;
                NativePlantRegistration.Register(ID,model,preview,new(){(a,b),(b,a)},1.5f,0,1800,Toughness,30,225,
                    "MagnetSquashNut",Il2CppType.Of<Plants.TectonicContacts>());
                CustomCore.TypeMgrExtra.UncrashablePlants.Add((PlantType)ID);
                var entry=AlmanacContent.ForCurrentLanguage(AlmanacContent.TectonicNut);
                CustomCore.AddPlantAlmanacStrings((PlantType)ID,entry.Name,entry.Info,entry.Introduce,225);
            }
            catch(Exception e){Plugin.Logger.LogError("[Tectonic-nut] "+e);}
        }
        private static bool IsTectonic(Plant p)=>p!=null&&(int)p.thePlantType==ID;
        internal static void OnGameInit()
        {
            var type=(PlantType)ID;
            if(!CustomCore.CustomPlants.ContainsKey(type))return;
            if(!CustomCore.CustomUltimatePlants.Contains(type))CustomCore.AddUltimatePlant(type);
            if(!CustomCore.CustomStrongUltimatePlants.ContainsKey(type))
                CustomCore.RegisterCustomStrongUltimatePlant(type,(int)TravelUnlocks.UltimateLanternSplit);
            if(!TravelDictionary.allStrongUltimtePlant.Contains(type))TravelDictionary.allStrongUltimtePlant.Add(type);
            if(!TravelDictionary.PlantInfo.ContainsKey(type))
                TravelDictionary.PlantInfo.Add(type,new Il2CppSystem.ValueTuple<Il2CppSystem.Nullable<PlantType>,Il2CppSystem.Object,Il2CppSystem.Object,bool>(
                    new Il2CppSystem.Nullable<PlantType>(type),null!,null!,true));
            else TravelDictionary.PlantInfo[type].Item4=true;
        }
        private static bool Vehicle(Zombie z)=>z.theZombieType is
            ZombieType.DriverZombie or ZombieType.SuperDriver or ZombieType.CatapultZombie or
            ZombieType.CherryCatapultZombie or ZombieType.JacksonDriver or ZombieType.UltimateJacksonDriver or
            ZombieType.JacksonDriverBoss or ZombieType.Driver_a or ZombieType.Driver_b or ZombieType.Driver_c;
        [HarmonyPatch(typeof(Plant),nameof(Plant.Start))]
        private static class Model
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance)
            {
                if(!IsTectonic(__instance))return;
                var stock=GameAPP.resourcesManager?.plantPrefabs;
                var parent=stock!=null&&stock.ContainsKey(PlantType.MagnetSquashNut)?stock[PlantType.MagnetSquashNut]:null;
                var controller=parent?.GetComponentInChildren<Animator>(true)?.runtimeAnimatorController;
                V11PlantsBootstrap.ApplyLocalAnimationController(__instance.gameObject,"Tectonic-nut",controller);
                __instance.anim=__instance.GetComponentInChildren<Animator>(true);
                if(__instance.axis==null)__instance.axis=__instance.transform.Find("Shadow")??__instance.transform;
                var original=parent?.GetComponent<Plant>();
                if(original!=null)
                {
                    __instance.zombieLayer=original.zombieLayer;__instance.bulletLayer=original.bulletLayer;
                    CopyGraviGeometry(__instance,original);
                }
            }
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void CopyGraviGeometry(Plant plant,Plant original)
        {
            var native=new MagnetSquashNut(original.Pointer);
            var target=new MagnetSquashNut(plant.Pointer);
            target.attractRange=native.attractRange>0?native.attractRange:1.5f;
            target.attackRange=native.attackRange>0?native.attackRange:2.5f;
            target.impactRange=native.impactRange;
            target.projectileHeight=native.projectileHeight;
            target.orbitRadius=native.orbitRadius;
            target.projectileSpread=native.projectileSpread;
            if(target.body==null)
                foreach(var tr in plant.GetComponentsInChildren<Transform>(true))
                    if(tr.name.Equals("Wallnut_body",StringComparison.OrdinalIgnoreCase)){target.body=tr;break;}
        }
        [HarmonyPatch(typeof(Zombie),nameof(Zombie.EatEffect))]
        private static class Bite
        {
            [HarmonyPrefix]private static bool Prefix(Zombie __instance,Plant __0,ref bool __result)
            {
                if(!IsTectonic(__0)||__0.dying||__instance==null||!__instance.Alive||__instance.isMindControlled)return true;
                Plants.NativeFourPlantDamage.Apply(__instance,__0,BiteDamage);
                if(__instance!=null&&__instance.Alive&&__instance.theHealth>0)return true;
                __result=true;
                return false;
            }
        }
        [HarmonyPatch(typeof(MagnetSquashNut),"get_MaxBulletCount")]
        private static class Storage
        {[HarmonyPostfix]private static void Postfix(Plant __instance,ref int __result){if(IsTectonic(__instance))__result=Capacity;}}
        [HarmonyPatch(typeof(HealthSlider),nameof(HealthSlider.UpdateText))]
        private static class StorageDisplay
        {
            [HarmonyPostfix]private static void Postfix(HealthSlider __instance)
            {
                var plant=__instance.follow;
                if(!IsTectonic(plant))return;
                var stored=new MagnetSquashNut(plant.Pointer).projectiles;
                if(stored==null||__instance.registedTexts==null)return;
                foreach(var label in __instance.registedTexts.Keys)
                {
                    if(label==null)continue;
                    string value=label.text;
                    if(string.IsNullOrEmpty(value))continue;
                    label.text=System.Text.RegularExpressions.Regex.Replace(value,
                        @"(?<!\d)\d+\s*/\s*10(?!\d)",$"{stored.Count}/{Capacity}");
                }
            }
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Capture(Plant plant)
        {
            var bullets=Board.Instance?.boardEntity?.bulletArray;
            if(bullets==null||!Plants.SuperaquaShroom.IsLiveBoardPlant(plant))return;
            var native=new MagnetSquashNut(plant.Pointer);
            if(native.jumping)return;
            var stored=native.projectiles;
            if(stored==null||stored.Count>=Capacity)return;
            var center=plant.transform.position;
            float range=native.attractRange>0?native.attractRange:4f;
            for(int i=bullets.Count-1;i>=0;i--)
            {
                var b=bullets[i];
                if(b==null||b.dying||!b.gameObject.activeInHierarchy||b.Team!=Team.Player||b.from==plant||
                    (int)b.fromType==ID||b.Damage<=0||b.MoveWay is not (BulletMoveWay.MoveRight or BulletMoveWay.Left or BulletMoveWay.Split_left))continue;
                var p=b.transform.position;
                float x=p.x-center.x,y=p.y-center.y;
                if(x*x+y*y>range*range)continue;
                StoreOne(native,b,stored.Count);
                return;
            }
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void StoreOne(MagnetSquashNut plant,Bullet bullet,int count)
        {
            int damage=bullet.Damage;
            var visual=plant.CreateProjectile(bullet);
            if(visual==null)return;
            if(plant.projectiles.Count==count)
                plant.projectiles.Add(new MagnetSquashNut.StoredProjectile{visual=visual,damage=damage,angle=count*137.5f});
            if(bullet!=null&&!bullet.dying)bullet.Die();
        }
        [HarmonyPatch(typeof(MagnetSquashNut),nameof(MagnetSquashNut.CrashProjectile))]
        private static class ProjectileSource
        {[HarmonyPrefix]private static void Prefix(Plant __instance,ref PlantType __3){if(IsTectonic(__instance))__3=(PlantType)ID;}}
        [HarmonyPatch(typeof(Zombie),nameof(Zombie.TakeDamage),new[]{typeof(int),typeof(IDamageMaker),typeof(DamageType),typeof(PlantType),typeof(bool)})]
        private static class BonusDamage
        {
            [HarmonyPrefix]private static void Prefix(Zombie __instance,ref int __0,PlantType __3)
            {
                if((int)__3!=ID||__0<=0||__instance==null)return;
                if(__instance.theFirstArmorHealth>0||__instance.theSecondArmorHealth>0||Vehicle(__instance))
                    __0=(int)Math.Min(int.MaxValue,(__0*3L+1)/2);
            }
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void CheckVehicles(Plant plant,HashSet<int> seen)
        {
            if(!IsTectonic(plant)||!Plants.SuperaquaShroom.IsLiveBoardPlant(plant))return;
            var zombies=Lawnf.GetAllZombies(false);
            if(zombies==null)return;
            int row=plant.thePlantRow;
            float x=plant.transform.position.x;
            foreach(var z in zombies)
            {
                if(z==null||!z.Alive||z.isMindControlled||z.isPreview||z.theZombieRow!=row||
                    Mathf.Min(Mathf.Abs(z.ColliderCenter.x-x),Mathf.Abs(z.transform.position.x-x))>.85f||
                    !Vehicle(z)||seen.Contains(z.GetInstanceID()))continue;
                PopVehicle(z);
                if(z!=null&&!z.Alive)seen.Add(z.GetInstanceID());
                break;
            }
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void PopVehicle(Zombie vehicle)
        {
            // Use the vehicle's override, not the base Zombie wrapper.
            var driver=vehicle.GetComponent(Il2CppType.Of<DriverZombie>());
            if(driver!=null)new DriverZombie(driver.Pointer).KillByCaltrop();
            else vehicle.KillByCaltrop();
            if(vehicle!=null&&vehicle.Alive)vehicle.Die();
        }
    }
}
namespace PlantsPlus.Plants
{
    public sealed class TectonicContacts:MonoBehaviour
    {
        private readonly HashSet<int> vehicles=new();
        private Plant? plant;
        private float nextCheck;
        private int displayed=-1;
        public TectonicContacts(IntPtr p):base(p){}
        public void Start()=>plant=GetComponent<Plant>();
        public void FixedUpdate()
        {
            if(plant==null||plant.dying||Time.time<nextCheck)return;
            nextCheck=Time.time+.06f;
            Core.TectonicNut.Capture(plant);
            Core.TectonicNut.CheckVehicles(plant,vehicles);
            int count=new MagnetSquashNut(plant.Pointer).StoredBulletCount;
            if(count!=displayed&&plant.healthSlider!=null)
            {
                displayed=count;
                plant.healthSlider.UpdateText();
            }
        }
    }
}
