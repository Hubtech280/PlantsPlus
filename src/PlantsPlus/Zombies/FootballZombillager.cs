using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Zombies
{
    public sealed class FootballZombillager:MonoBehaviour
    {
        public const int ID=7000;
        public FootballZombillager(IntPtr pointer):base(pointer){}
        public void Start(){FootballZombillagerBootstrap.Configure(gameObject);FootballZombillagerRuntime.Invalidate();}
        public void LateUpdate()=>FootballZombillagerVisuals.Sync(gameObject);
        public void OnDestroy(){FootballZombillagerRuntime.Invalidate();FootballZombillagerVisuals.Forget(gameObject);}
    }

    internal static class FootballZombillagerBootstrap
    {
        internal const string Label="Football-nut Zombillager";
        internal const string NativeClassName="BlackFootballZombie";
        internal const ZombieType Parent=ZombieType.BlackFootball;
        private static bool registered;
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void OnStart()
        {
            if(registered)return;
            Trace("1/7 validate ID");ValidateID();
            Trace("2/7 load bundle");var bundle=LoadBundle();
            Trace("3/7 load prefab");var prefab=LoadPrefab(bundle);
            Trace("4/7 load portrait Sprite");var preview=LoadPortrait(bundle);
            Trace("5/7 prepare animations");PreparePrefab(bundle,prefab);
            Trace("6/7 native registration");RegisterPrefab(prefab,preview);
            Trace("7/7 almanac");RegisterAlmanac();
            registered=true;
            Trace("Registered | ID=7000 | native BlackFootballZombie | authored Sprite preview");
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Trace(string phase)=>Plugin.Logger.LogInfo("[Football-nut Zombillager] Startup "+phase);
        // Keep native generic adapters behind non-inline boundaries. The fatal
        // alpha.32 report occurs while compiling OnStart, before bundle logging.
        // Each marker must be emitted before compiling its native phase.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ValidateID()
        {
            var type=(ZombieType)FootballZombillager.ID;
            if(Enum.IsDefined(typeof(ZombieType),FootballZombillager.ID)||CustomCore.CustomZombies.ContainsKey(type))throw new InvalidOperationException("Zombillager ID collision");
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static AssetBundle LoadBundle()=>CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(),"PlantsPlus.Resources.AssetBundles.football_zombillager")
            ??throw new InvalidOperationException("Zombillager bundle missing");
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static GameObject LoadPrefab(AssetBundle bundle)=>bundle.GetAsset<GameObject>("BlackFootball")
            ??throw new InvalidOperationException("Zombillager prefab missing");
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static Sprite LoadPortrait(AssetBundle bundle)=>bundle.GetAsset<Sprite>("Football Zombillager")
            ??throw new InvalidOperationException("Zombillager portrait Sprite missing");
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void PreparePrefab(AssetBundle bundle,GameObject prefab)
        {
            FootballZombillagerVisuals.Capture(prefab);
            foreach(var stale in prefab.GetComponents<Zombie>())UnityEngine.Object.DestroyImmediate(stale);
            V11PlantsBootstrap.IsolateAnimationClips(bundle,prefab,Label,"idle","walk","eat","die");
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterPrefab(GameObject prefab,Sprite preview)
        {
            // Both CustomCore overloads fail while compiling this call frame in
            // the native loader. Preserve their registry contract explicitly,
            // using Unity's runtime-Type component API rather than its generic
            // AddComponent<T> adapter. Keep every native operation separately
            // compiled and traced; offline PrepareMethod is not runtime proof.
            Trace("6a/7 add native BlackFootballZombie");AddNative(prefab);
            Trace("6b/7 add companion");AddCompanion(prefab);
            Trace("6c/7 allocate stats");var data=CreateData();
            Trace("6d/7 publish registries");Publish(prefab,preview,data);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void AddNative(GameObject prefab)
        {
            Trace("6a.1/7 resolve native type");var type=ResolveNativeType();
            Trace("6a.2/7 attach native component");var component=AttachNative(prefab,type);
            Trace("6a.3/7 assign native identity");AssignNativeIdentity(component);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static Il2CppSystem.Type ResolveNativeType()
        {
            // Live diagnostic reproduces the fatal JIT error in Of<BlackFootballZombie>
            // before AddComponent. Resolve the same native class without asking
            // the generated managed proxy's generic ClassPointerStore to initialize.
            var pointer=IL2CPP.GetIl2CppClass("Assembly-CSharp.dll","",NativeClassName);
            if(pointer==IntPtr.Zero)throw new InvalidOperationException("Native "+NativeClassName+" class not found");
            return Il2CppType.TypeFromPointer(pointer,NativeClassName);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static Component AttachNative(GameObject prefab,Il2CppSystem.Type type)
        {
            var component=prefab.AddComponent(type);
            if(component==null)throw new InvalidOperationException("Native BlackFootballZombie component missing");
            return component;
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void AssignNativeIdentity(Component component)=>new Zombie(component.Pointer).theZombieType=(ZombieType)FootballZombillager.ID;
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void AddCompanion(GameObject prefab)
        {
            if(prefab.AddComponent(Il2CppType.Of<FootballZombillager>())==null)throw new InvalidOperationException("Zombillager companion missing");
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static ZombieDataManager.ZombieData CreateData()=>new ZombieDataManager.ZombieData
        {
            theZombieType=(ZombieType)FootballZombillager.ID,theAttackDamage=100,theMaxHealth=1500,theFirstArmorMaxHealth=6000,theSecondArmorMaxHealth=0
        };
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Publish(GameObject prefab,Sprite preview,ZombieDataManager.ZombieData data)
        {
            var type=(ZombieType)FootballZombillager.ID;
            if(CustomCore.CustomZombies.ContainsKey(type)||CustomCore.CustomZombieTypes.Contains(type))throw new InvalidOperationException("Zombillager registry collision");
            CustomCore.CustomZombies.Add(type,(prefab,preview,data));
            CustomCore.CustomZombieTypes.Add(type);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterAlmanac()
        {
            var info=FootballZombillagerAlmanac.Create();
            CustomCore.AddZombieAlmanacStrings(FootballZombillager.ID,info);
        }
        internal static void RefreshStats()
        {
            if(!registered)return;
            var source=ZombieDataManager.GetZombieData(Parent);if(source==null)return;
            var type=(ZombieType)FootballZombillager.ID;
            var data=CustomCore.CustomZombies[type].Item3;
            data.theZombieType=type;data.theAttackDamage=source.theAttackDamage;
            data.theMaxHealth=ZombillagerRules.HalfHealth(source.theMaxHealth);
            data.theFirstArmorMaxHealth=ZombillagerRules.HalfHealth(source.theFirstArmorMaxHealth);
            data.theSecondArmorMaxHealth=ZombillagerRules.HalfHealth(source.theSecondArmorMaxHealth);
            data.cost=source.cost;data.cd=source.cd;data.armor=source.armor;data.summonLevel=source.summonLevel;data.summonWeight=source.summonWeight;
            if(ZombieDataManager.zombieDataDic!=null)ZombieDataManager.zombieDataDic[type]=data;
        }
        internal static void OnGameInit()
        {
            RefreshStats();FootballZombillagerRuntime.Invalidate();FootballZombillagerRuntime.RebuildMarigold();
            var prefabs=GameAPP.resourcesManager?.zombiePrefabs;
            if(prefabs!=null&&prefabs.ContainsKey((ZombieType)FootballZombillager.ID))Configure(prefabs[(ZombieType)FootballZombillager.ID],true);
            FootballZombillagerAlmanac.Refresh();
        }
        private static Transform? Map(Transform originalRoot,Transform targetRoot,Transform? value)
        {
            if(value==null)return null;
            string path="";var cursor=value;
            while(cursor!=null&&cursor!=originalRoot){path=cursor.name+(path.Length==0?"":"/"+path);cursor=cursor.parent;}
            return cursor==originalRoot?(path.Length==0?targetRoot:targetRoot.Find(path)):null;
        }
        internal static void Configure(GameObject obj,bool template=false)
        {
            var z=obj.GetComponent<Zombie>();if(z==null||z.theZombieType!=(ZombieType)FootballZombillager.ID)return;
            V11PlantsBootstrap.ApplyLocalAnimationController(obj,Label);
            if(z.anim==null)z.anim=obj.GetComponentInChildren<Animator>(true);
            if(z.rb==null)z.rb=obj.GetComponent<Rigidbody2D>();
            if(z.col==null)z.col=obj.GetComponent<Collider2D>();
            if(!template)return;
            var prefabs=GameAPP.resourcesManager?.zombiePrefabs;
            if(prefabs==null||!prefabs.ContainsKey(Parent))return;
            var native=prefabs[Parent].GetComponent<Zombie>();if(native==null)return;
            z.theOriginSpeed=native.theOriginSpeed;
            z.theFirstArmorType=Zombie.FirstArmorType.TallNutFootball;z.theSecondArmorType=native.theSecondArmorType;
            z.theUniqueItemType=native.theUniqueItemType;
            z.theFirstArmor=Map(native.transform,z.transform,native.theFirstArmor?.transform)?.gameObject;
            z.theSecondArmor=Map(native.transform,z.transform,native.theSecondArmor?.transform)?.gameObject;
            // Only the copied origin and armor identity change. Native cold,
            // freeze, garlic, knockback and hypnosis state stays instance-owned.
        }
        [HarmonyPatch(typeof(ZombieDataManager),nameof(ZombieDataManager.LoadData))]
        private static class Stats{[HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix()=>RefreshStats();}
    }
}
