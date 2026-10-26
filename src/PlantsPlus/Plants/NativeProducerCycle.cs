using System;
using System.Reflection;
using Il2Cpp;
using Il2CppInterop.Runtime;

namespace PlantsPlus.Plants
{
    internal static class NativeProducerCycle
    {
        internal const string CycleField="NativeMethodInfoPtr_ProducerUpdate_Public_Virtual_Void_0";
        private static IntPtr cycleMethod;
        // Deliberately invoke Producer's implementation, not virtual dispatch
        // back into ScaredySun. This preserves native jitter/brightness/Invoke.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        internal static unsafe void Tick(Producer producer)
        {
            if(cycleMethod==IntPtr.Zero)
            {
                var field=typeof(Producer).GetField(CycleField,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)
                    ?? throw new MissingFieldException(typeof(Producer).FullName,CycleField);
                cycleMethod=(IntPtr)field.GetValue(null)!;
                if(cycleMethod==IntPtr.Zero) throw new InvalidOperationException("Producer cycle metadata unavailable.");
            }
            IntPtr exception=IntPtr.Zero;
            IL2CPP.il2cpp_runtime_invoke(cycleMethod,IL2CPP.Il2CppObjectBaseToPtrNotNull(producer),null,ref exception);
            Il2CppException.RaiseExceptionIfNecessary(exception);
        }
    }
}
