using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace PlantsPlus.Core
{
    // Resolve native components by metadata instead of closing generic methods
    // over their generated proxies. Both Bamboo and the four-plant startup
    // have failed in MonoMod's real-host CompileMethodHook at this boundary.
    internal static class NativePlantRegistration
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Attach(GameObject prefab,int id,string nativeClass,Il2CppSystem.Type? companion)
        {
            var klass=IL2CPP.GetIl2CppClass("Assembly-CSharp.dll","",nativeClass);
            if(klass==IntPtr.Zero)throw new InvalidOperationException("Native "+nativeClass+" class unavailable");
            var component=prefab.AddComponent(Il2CppType.TypeFromPointer(klass,nativeClass));
            if(component==null)throw new InvalidOperationException("Native "+nativeClass+" attachment failed");
            new Plant(component.Pointer).thePlantType=(PlantType)id;
            if(companion!=null&&prefab.AddComponent(companion)==null)
                throw new InvalidOperationException("Plant companion attachment failed: "+id);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Register(int id,GameObject prefab,GameObject preview,
            List<(int,int)> recipes,float attackInterval,float produceInterval,
            int damage,int health,float cooldown,int cost,string nativeClass="Bamboo",Il2CppSystem.Type? companion=null)
        {
            var type=(PlantType)id;
            if(CustomCore.CustomPlantTypes.Contains(type)||CustomCore.CustomPlants.ContainsKey(type))
                throw new InvalidOperationException("Duplicate native plant ID: "+id);
            Plugin.Logger.LogInfo("[Native Plant] Attach "+nativeClass+" | "+id);
            Attach(prefab,id,nativeClass,companion);
            // Same data and fusion publication as CustomizeLib's native-only
            // generic overloads, without instantiating a native managed proxy.
            CustomCore.CustomPlantTypes.Add(type);
            CustomCore.CustomPlants.Add(type,new CustomPlantData {
                ID=id,Prefab=prefab,Preview=preview,
                PlantData=new PlantDataManager.PlantData {
                    thePlantType=type,attackInterval=attackInterval,
                    produceInterval=produceInterval,attackDamage=damage,
                    maxHealth=health,cd=cooldown,cost=cost
                }
            });
            foreach(var recipe in recipes)CustomCore.AddFusion(id,recipe.Item1,recipe.Item2);
            Plugin.Logger.LogInfo("[Native Plant] Registered "+id);
        }
    }
}
