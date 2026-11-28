using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Plants;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class TurnaboutBootstrap
    {
        private static bool registered;
        internal static void OnStart()
        {
            if(registered)return;
            if(Enum.IsDefined(typeof(PlantType),TurnaboutShroom.ID))
                throw new InvalidOperationException("Turnabout ID collision");
            var bundle=CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(),"PlantsPlus.Resources.AssetBundles.turnabout_shroom");
            var prefab=bundle?.GetAsset<GameObject>("CaltropPrefab");
            var preview=bundle?.GetAsset<GameObject>("CaltropPreview");
            if(prefab==null||preview==null)throw new InvalidOperationException("Turnabout model/preview missing");
            prefab.transform.localPosition=Vector3.zero;
            V11PlantsBootstrap.IsolateAnimationClips(bundle!,prefab,"Turnabout-shroom","idle","attack","rest","rest-idle","wake-up");
            NativePlantRegistration.Register(TurnaboutShroom.ID,prefab,preview,new List<(int,int)>{
                ((int)PlantType.HypnoShroom,BounceShroom.ID),(BounceShroom.ID,(int)PlantType.HypnoShroom)
            },0f,0f,0,300,15f,75,"Caltrop",Il2CppType.Of<BounceShroom>());
            var entry=AlmanacContent.TurnaboutShroom;
            CustomCore.AddPlantAlmanacStrings((PlantType)TurnaboutShroom.ID,entry.Name,entry.Info,entry.Introduce,75);
            Flags();registered=true;
            Plugin.Logger.LogInfo("[Turnabout-shroom] Registered | ID=6058 | Hypno-shroom + Bounce-shroom | 25% per successful enemy bounce");
        }
        private static void Flags()
        {
            var type=(PlantType)TurnaboutShroom.ID;
            if(!CustomCore.TypeMgrExtra.IsCaltrop.Contains(type))CustomCore.TypeMgrExtra.IsCaltrop.Add(type);
            TypeData.CaltropPlants?.Add(type);
        }
        internal static void OnGameInit()
        {
            Flags();
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs==null||!prefabs.ContainsKey((PlantType)TurnaboutShroom.ID))return;
            var plant=prefabs[(PlantType)TurnaboutShroom.ID].GetComponent<Plant>();
            if(plant!=null){var tag=plant.plantTag;tag.caltropPlant=true;plant.plantTag=tag;}
        }
    }

    internal static class TurnaboutRuntime
    {
        private static bool warned;
        // Lawnf's bool selects alignment. Snapshot BOTH lists before hypnosis
        // can move a zombie to the other side; never mutate the enumerated list.
        internal static List<Zombie> Candidates(bool friendlyToo)
        {
            var result=new List<Zombie>();var seen=new HashSet<IntPtr>();
            foreach(var zombie in Lawnf.GetAllZombies(false))
                if(zombie!=null&&seen.Add(zombie.Pointer))result.Add(zombie);
            if(friendlyToo)foreach(var zombie in Lawnf.GetAllZombies(true))
                if(zombie!=null&&seen.Add(zombie.Pointer))result.Add(zombie);
            return result;
        }
        internal static void OnBounce(Plant source,Zombie zombie)
        {
            if((int)source.thePlantType!=TurnaboutShroom.ID||zombie==null||!zombie.Alive||zombie.isMindControlled)return;
            if(!TurnaboutRules.HypnotizeOnBounce(true,true,false,UnityEngine.Random.value))return;
            try{NativeTurnaboutHypnosis.Apply(zombie);}
            catch(Exception error){if(!warned){warned=true;Plugin.Logger.LogWarning("[Turnabout-shroom] Native hypnosis refused: "+error.Message);}}
        }
    }
}

namespace PlantsPlus.Plants
{
    internal static class NativeTurnaboutHypnosis
    {
        internal const string Field="NativeMethodInfoPtr_SetMindControl_Public_Virtual_New_Void_Int32_0";
        private static IntPtr method;
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe void Apply(Zombie zombie)
        {
            if(method==IntPtr.Zero)
                method=(IntPtr)(typeof(Zombie).GetField(Field,BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public)?.GetValue(null)
                    ??throw new MissingFieldException(typeof(Zombie).FullName,Field));
            if(method==IntPtr.Zero)throw new InvalidOperationException("Native hypnosis metadata unavailable");
            var pointer=IL2CPP.Il2CppObjectBaseToPtrNotNull(zombie);
            var target=IL2CPP.il2cpp_object_get_virtual_method(pointer,method);
            if(target==IntPtr.Zero)throw new InvalidOperationException("Native hypnosis override unavailable");
            // Native default Hypno-shroom level; dispatch overrides so bosses
            // keep their immunities. Do not flip the alignment field manually.
            int level=0;void** args=stackalloc void*[1];args[0]=&level;
            IntPtr exception=IntPtr.Zero;
            IL2CPP.il2cpp_runtime_invoke(target,pointer,args,ref exception);
            Il2CppException.RaiseExceptionIfNecessary(exception);
        }
    }
}
