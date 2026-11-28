using System;
using System.Runtime.CompilerServices;
using Il2CppInterop.Runtime;

namespace PlantsPlus.Core
{
    // Do not initialize the generated HypnoEmperor proxy in the host's
    // CompileMethodHook. The native component is attached without generics.
    internal static class NativeEmpress
    {
        private static IntPtr remainingBites;
        private static IntPtr Field()
        {
            if(remainingBites!=IntPtr.Zero)return remainingBites;
            var klass=IL2CPP.GetIl2CppClass("Assembly-CSharp.dll","","HypnoEmperor");
            if(klass==IntPtr.Zero)throw new InvalidOperationException("HypnoEmperor class missing");
            remainingBites=IL2CPP.GetIl2CppField(klass,"restHealth");
            if(remainingBites==IntPtr.Zero)throw new MissingFieldException("HypnoEmperor","restHealth");
            return remainingBites;
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe int Bites(IntPtr source)
        {
            int count=0;IL2CPP.il2cpp_field_get_value(source,Field(),&count);return count;
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe void CopyBites(IntPtr source,IntPtr target)
        {
            int count=Bites(source);IL2CPP.il2cpp_field_set_value(target,Field(),&count);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe bool RemoveParents(int plant)
        {
            // Avoid generated ValueTuple<PlantType,PlantType> accessors: enum
            // boxing in that wrapper faults in the actual 4.1 host.
            var klass=IL2CPP.GetIl2CppClass("Assembly-CSharp.dll","","MixData");
            var field=IL2CPP.GetIl2CppField(klass,"_parentNodes");
            if(field==IntPtr.Zero)throw new MissingFieldException("MixData","_parentNodes");
            IntPtr dictionary=IntPtr.Zero;IL2CPP.il2cpp_field_static_get_value(field,&dictionary);
            if(dictionary==IntPtr.Zero)return false;
            var method=IL2CPP.il2cpp_class_get_method_from_name(IL2CPP.il2cpp_object_get_class(dictionary),"Remove",1);
            if(method==IntPtr.Zero)throw new MissingMethodException("Native parent dictionary","Remove");
            void** args=stackalloc void*[1];args[0]=&plant;IntPtr exception=IntPtr.Zero;
            IL2CPP.il2cpp_runtime_invoke(method,dictionary,args,ref exception);
            Il2CppException.RaiseExceptionIfNecessary(exception);return true;
        }
    }
}
