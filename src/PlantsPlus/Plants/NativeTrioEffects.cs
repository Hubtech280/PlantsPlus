using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Il2Cpp;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;
namespace PlantsPlus.Plants
{
    internal static class NativeTrioEffects
    {
        internal const string KnockField="NativeMethodInfoPtr_KnockBack_Public_Virtual_New_Void_Single_KnockBackReason_0";
        internal const string CherryField="NativeMethodInfoPtr_CreateCherryExplode_Public_BombCherry_Vector2_Int32_CherryBombType_Int32_PlantType_Action_1_Zombie_Boolean_0";
        private static IntPtr damageMethod,knockMethod,cherryMethod;
        private static IntPtr Resolve(Type type,string name,ref IntPtr cache)
        {
            if(cache!=IntPtr.Zero)return cache;
            cache=(IntPtr)(type.GetField(name,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(null)??throw new MissingFieldException(type.FullName,name));
            if(cache==IntPtr.Zero)throw new InvalidOperationException("Native metadata unavailable: "+name);
            return cache;
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe void Damage(Zombie target,Il2CppObjectBase source,int damage,int report,DamageType kind)
        {
            var instance=IL2CPP.Il2CppObjectBaseToPtrNotNull(target);
            var method=IL2CPP.il2cpp_object_get_virtual_method(instance,Resolve(typeof(Entity),NativeIcebergDamage.DamageField,ref damageMethod));
            int damageKind=(int)kind;byte fix=0;
            void** args=stackalloc void*[5];args[0]=&damage;args[1]=(void*)IL2CPP.Il2CppObjectBaseToPtrNotNull(source);args[2]=&damageKind;args[3]=&report;args[4]=&fix;
            IntPtr exception=IntPtr.Zero;IL2CPP.il2cpp_runtime_invoke(method,instance,args,ref exception);Il2CppException.RaiseExceptionIfNecessary(exception);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe void KnockBack(Zombie target)
        {
            var instance=IL2CPP.Il2CppObjectBaseToPtrNotNull(target);
            var method=IL2CPP.il2cpp_object_get_virtual_method(instance,Resolve(typeof(Zombie),KnockField,ref knockMethod));
            float distance=1f;int reason=(int)Zombie.KnockBackReason.Normal;
            void** args=stackalloc void*[2];args[0]=&distance;args[1]=&reason;
            IntPtr exception=IntPtr.Zero;IL2CPP.il2cpp_runtime_invoke(method,instance,args,ref exception);Il2CppException.RaiseExceptionIfNecessary(exception);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe void Explosion(BoardAction source,Vector2 point,int row,int damage)
        {
            // One real native explosion per successful attack, not one per
            // collider. Contact damage and blast damage remain separate.
            int kind=(int)CherryBombType.Bullet,report=BigCrunchweed.ID;byte immediate=1;
            void** args=stackalloc void*[7];args[0]=&point;args[1]=&row;args[2]=&kind;args[3]=&damage;args[4]=&report;args[5]=null;args[6]=&immediate;
            IntPtr exception=IntPtr.Zero;IL2CPP.il2cpp_runtime_invoke(Resolve(typeof(BoardAction),CherryField,ref cherryMethod),IL2CPP.Il2CppObjectBaseToPtrNotNull(source),args,ref exception);Il2CppException.RaiseExceptionIfNecessary(exception);
        }
    }
}
