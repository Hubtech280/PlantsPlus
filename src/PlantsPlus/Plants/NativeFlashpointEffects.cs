using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Il2Cpp;
using Il2CppInterop.Runtime;

namespace PlantsPlus.Plants
{
    // Keep the first-use callback away from generated default-argument
    // wrappers, as for the existing fusion-death and Iceberg damage bridges.
    internal static class NativeFlashpointEffects
    {
        internal const string FireField="NativeMethodInfoPtr_CreateFireLine_Public_Void_Int32_Int32_Boolean_Boolean_Boolean_Action_1_Zombie_PlantType_0";
        internal const string FreezeField="NativeMethodInfoPtr_SetFreeze_Public_Virtual_New_Void_Single_Int32_0";
        internal const string GarlicField="NativeMethodInfoPtr_EatGarlic_Public_Virtual_New_Void_Plant_Single_Boolean_0";
        private static IntPtr fire,freeze,die,garlic;
        private static IntPtr Resolve(Type type,string name,ref IntPtr cache)
        {
            if(cache!=IntPtr.Zero)return cache;
            var field=type.GetField(name,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)
                ??throw new MissingFieldException(type.FullName,name);
            cache=(IntPtr)field.GetValue(null)!;
            if(cache==IntPtr.Zero)throw new InvalidOperationException(name+" unavailable");
            return cache;
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe void Fire(BoardAction action,int row,int damage)
        {
            var method=Resolve(typeof(BoardAction),FireField,ref fire);
            byte falseValue=0,trueValue=1;int report=FlashpointShroom.ID;
            void** args=stackalloc void*[7];args[0]=&row;args[1]=&damage;
            args[2]=&falseValue;args[3]=&falseValue;args[4]=&trueValue;
            args[5]=null;args[6]=&report;
            IntPtr exception=IntPtr.Zero;
            IL2CPP.il2cpp_runtime_invoke(method,IL2CPP.Il2CppObjectBaseToPtrNotNull(action),args,ref exception);
            Il2CppException.RaiseExceptionIfNecessary(exception);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe void Freeze(Zombie zombie,float seconds)
        {
            var instance=IL2CPP.Il2CppObjectBaseToPtrNotNull(zombie);
            var method=IL2CPP.il2cpp_object_get_virtual_method(instance,Resolve(typeof(Zombie),FreezeField,ref freeze));
            int level=0;void** args=stackalloc void*[2];args[0]=&seconds;args[1]=&level;
            IntPtr exception=IntPtr.Zero;IL2CPP.il2cpp_runtime_invoke(method,instance,args,ref exception);
            Il2CppException.RaiseExceptionIfNecessary(exception);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe void Consume(Plant plant)
        {
            var instance=IL2CPP.Il2CppObjectBaseToPtrNotNull(plant);
            var method=IL2CPP.il2cpp_object_get_virtual_method(instance,Resolve(typeof(Plant),BumpingIngredientRemoval.DieField,ref die));
            int reason=(int)Plant.DieReason.BySelf;void** args=stackalloc void*[1];args[0]=&reason;
            IntPtr exception=IntPtr.Zero;IL2CPP.il2cpp_runtime_invoke(method,instance,args,ref exception);
            Il2CppException.RaiseExceptionIfNecessary(exception);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe void EatGarlic(Zombie zombie,Plant plant)
        {
            var instance=IL2CPP.Il2CppObjectBaseToPtrNotNull(zombie);
            var method=IL2CPP.il2cpp_object_get_virtual_method(instance,Resolve(typeof(Zombie),GarlicField,ref garlic));
            float seconds=1f;byte sound=1;
            void** args=stackalloc void*[3];args[0]=(void*)IL2CPP.Il2CppObjectBaseToPtrNotNull(plant);args[1]=&seconds;args[2]=&sound;
            IntPtr exception=IntPtr.Zero;IL2CPP.il2cpp_runtime_invoke(method,instance,args,ref exception);
            Il2CppException.RaiseExceptionIfNecessary(exception);
        }
    }
}
