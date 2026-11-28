using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Il2Cpp;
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
        private static Il2CppSystem.Type? pumpkinType,miniType;

        // The reported Template frame must not initialize the generated
        // SquashPumpkin/LittleSquash generic component proxy under MonoMod.
        // This is the same non-generic native type route as Zombillager.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static Component Component(GameObject root,string name,ref Il2CppSystem.Type? cached)
        {
            if(cached==null)
            {
                var klass=Class(name);
                cached=Il2CppType.TypeFromPointer(klass,name);
            }
            return root.GetComponent(cached)??throw new InvalidOperationException("Native "+name+" component missing");
        }
        private static IntPtr Class(string name)
        {
            var klass=IL2CPP.GetIl2CppClass("Assembly-CSharp.dll","",name);
            if(klass==IntPtr.Zero)throw new InvalidOperationException("Native "+name+" class unavailable");
            return klass;
        }
        private static IntPtr Field(string owner,string name)
        {
            var field=IL2CPP.GetIl2CppField(Class(owner),name);
            if(field==IntPtr.Zero)throw new MissingFieldException(owner,name);
            return field;
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe GameObject NuclearTemplate(GameObject parent)
        {
            var pumpkin=Component(parent,"SquashPumpkin",ref pumpkinType);
            IntPtr prefab=IntPtr.Zero;
            IL2CPP.il2cpp_field_get_value(pumpkin.Pointer,Field("SquashPumpkin","squashPrefab_nuclear"),&prefab);
            if(prefab==IntPtr.Zero)throw new InvalidOperationException("Native nuclear mini prefab unavailable");
            var result=new GameObject(prefab);
            Component(result,"LittleSquash",ref miniType);
            return result;
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe void Initialize(GameObject root,Board board,int row,int damage,int source,int jumps)
        {
            var mini=Component(root,"LittleSquash",ref miniType);
            var pointer=mini.Pointer;
            SetInt(pointer,"theRow",row);
            SetInt(pointer,"theDamage",damage);
            SetInt(pointer,"thePlantType",source);
            SetInt(pointer,"maxCrashCount",jumps);
            var owner=IL2CPP.Il2CppObjectBaseToPtrNotNull(board);
            // Field setters take the ADDRESS of a reference value (unlike
            // runtime_invoke's reference arguments); preserve the GC barrier.
            IL2CPP.il2cpp_field_set_value(pointer,Field("LittleSquash","board"),&owner);
        }
        private static unsafe void SetInt(IntPtr target,string name,int value)=>
            IL2CPP.il2cpp_field_set_value(target,Field("LittleSquash",name),&value);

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
