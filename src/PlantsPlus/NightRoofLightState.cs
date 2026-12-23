using System;

namespace PlantsPlus.Core
{
    internal enum MoonLightKind { None, Moon, Blood, Summoned }

    // Managed boundary: never instantiate the native Lunar gameplay controller.
    internal sealed class NightRoofLightState<T> : IDisposable where T : class
    {
        private readonly Func<MoonLightKind, T?> create;
        private readonly Action<T> release;
        private T? effect;
        private MoonLightKind current;
        private bool disposed;
        internal NightRoofLightState(Func<MoonLightKind, T?> create, Action<T> release)
        {
            this.create = create;
            this.release = release;
        }

        internal static MoonLightKind Resolve(float elapsed, bool blood) => blood
            ? MoonLightKind.Blood : elapsed >= 600f && elapsed < 1020f
                ? MoonLightKind.Moon : MoonLightKind.None;
        internal void SetState(MoonLightKind desired)
        {
            if (disposed) return;
            if (current != desired)
            {
                Clear();
                current = desired;
            }
            if (desired != MoonLightKind.None && effect == null)
                effect = create(desired);
        }
        private void Clear()
        {
            T? previous = effect;
            effect = null;
            if (previous != null) release(previous);
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Clear();
        }
    }
}
