using System;
using System.Reflection;
using Il2Cpp;
using Il2CppInterop.Runtime;

namespace PlantsPlus.Plants
{
    internal static class NativeShrapnelDamage
    {
        private static IntPtr methodInfo;
        // Same isolated native invocation as the Iceberg repair. No generated
        // Entity.TakeDamage wrapper or managed IDamageMaker cast on first impact.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        internal static unsafe void Apply(Zombie target,Bullet source,int damage,DamageType kind)
        {
            if(methodInfo==IntPtr.Zero)
            {
                var field=typeof(Entity).GetField(NativeIcebergDamage.DamageField,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)
                    ?? throw new MissingFieldException(typeof(Entity).FullName,NativeIcebergDamage.DamageField);
                methodInfo=(IntPtr)field.GetValue(null)!;
                if(methodInfo==IntPtr.Zero) throw new InvalidOperationException("Native damage metadata unavailable.");
            }
            var instance=IL2CPP.Il2CppObjectBaseToPtrNotNull(target);
            var method=IL2CPP.il2cpp_object_get_virtual_method(instance,methodInfo);
            if(method==IntPtr.Zero) throw new InvalidOperationException("Native virtual damage method unavailable.");
            int damageType=(int)kind,report=ShrapnelShroom.ID;
            bool fix=false;
            void** args=stackalloc void*[5];
            args[0]=&damage;args[1]=(void*)IL2CPP.Il2CppObjectBaseToPtrNotNull(source);
            args[2]=&damageType;args[3]=&report;args[4]=&fix;
            IntPtr exception=IntPtr.Zero;
            IL2CPP.il2cpp_runtime_invoke(method,instance,args,ref exception);
            Il2CppException.RaiseExceptionIfNecessary(exception);
        }
    }
}
