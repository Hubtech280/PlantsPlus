using System;
using System.Reflection;
using Il2Cpp;
using Il2CppInterop.Runtime;

namespace PlantsPlus.Plants
{
    internal static class NativeIcebergDamage
    {
        internal const string DamageField="NativeMethodInfoPtr_TakeDamage_Public_Virtual_New_Void_Int32_IDamageMaker_DamageType_PlantType_Boolean_0";
        private static IntPtr damageMethod;
        // Avoid compiling the generated Entity.TakeDamage/managed interface
        // cast on the explosion callback's first execution under MonoMod.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        internal static unsafe void Apply(Zombie target,Plant source,int damage)
        {
            if(damageMethod==IntPtr.Zero)
            {
                var field=typeof(Entity).GetField(DamageField,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static)
                    ?? throw new MissingFieldException(typeof(Entity).FullName,DamageField);
                damageMethod=(IntPtr)field.GetValue(null)!;
                if(damageMethod==IntPtr.Zero) throw new InvalidOperationException("Entity damage metadata unavailable.");
            }
            IntPtr instance=IL2CPP.Il2CppObjectBaseToPtrNotNull(target);
            IntPtr method=IL2CPP.il2cpp_object_get_virtual_method(instance,damageMethod);
            if(method==IntPtr.Zero) throw new InvalidOperationException("Native virtual damage method unavailable.");
            int damageType=(int)DamageType.IceAll;
            int report=IcebergShroom.IcebergShroomID;
            bool fix=false;
            void** arguments=stackalloc void*[5];
            arguments[0]=&damage;
            arguments[1]=(void*)IL2CPP.Il2CppObjectBaseToPtrNotNull(source);
            arguments[2]=&damageType;
            arguments[3]=&report;
            arguments[4]=&fix;
            IntPtr exception=IntPtr.Zero;
            IL2CPP.il2cpp_runtime_invoke(method,instance,arguments,ref exception);
            Il2CppException.RaiseExceptionIfNecessary(exception);
        }
    }
}
