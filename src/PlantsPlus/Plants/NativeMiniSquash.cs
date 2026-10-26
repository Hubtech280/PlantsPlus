using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace PlantsPlus.Plants
{
    // Avoid compiling the generated generic Instantiate<T>(T,Vector3,Quaternion)
    // wrapper from the native Caltrop animation callback. The user's fatal CLR
    // report names Mini; ordinary offline JIT preparation cannot reproduce it.
    internal static class NativeMiniSquash
    {
        internal const string CloneField="NativeMethodInfoPtr_Instantiate_Public_Static_Object_Object_0";
        private static IntPtr cloneMethod;

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe GameObject Clone(GameObject template)
        {
            if(cloneMethod==IntPtr.Zero)
            {
                var field=typeof(UnityEngine.Object).GetField(CloneField,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)
                    ??throw new MissingFieldException(typeof(UnityEngine.Object).FullName,CloneField);
                cloneMethod=(IntPtr)field.GetValue(null)!;
                if(cloneMethod==IntPtr.Zero)throw new InvalidOperationException("Native clone metadata unavailable");
            }
            void** args=stackalloc void*[1];args[0]=(void*)IL2CPP.Il2CppObjectBaseToPtrNotNull(template);
            IntPtr exception=IntPtr.Zero;
            IntPtr result=IL2CPP.il2cpp_runtime_invoke(cloneMethod,IntPtr.Zero,args,ref exception);
            Il2CppException.RaiseExceptionIfNecessary(exception);
            if(result==IntPtr.Zero)throw new InvalidOperationException("Native mini clone returned null");
            return new GameObject(result);
        }
    }
}
