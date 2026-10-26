using System;

namespace PlantsPlus.Plants
{
    internal static class TachyonRayPhase
    {
        internal static float MoveFraction(float dx, float dy, float dz, float step)
        {
            double distance = Math.Sqrt((double)dx * dx + (double)dy * dy + (double)dz * dz);
            return distance <= 0.000001 ? 1f : (float)Math.Min(1.0, Math.Max(0f, step) / distance);
        }
        internal static bool Ready(float elapsed, float charge) => elapsed >= charge;
        internal static float TravelStep(float elapsed, float charge, float delta) =>
            Ready(elapsed, charge) ? 12f * Math.Max(0f, delta) : 0f;
        internal static bool Reaches(float origin, float tip, float target) =>
            target >= Math.Min(origin, tip) - 0.05f && target <= Math.Max(origin, tip) + 0.05f;
    }
    internal sealed class TachyonBurst
    {
        internal int Pending { get; private set; }
        private float timer, spacing;
        internal void Queue(int count, float interval)
        { Pending += count; spacing = interval; }
        internal void Cancel() { Pending = 0; timer = 0; }
        internal bool Tick(float delta)
        {
            if (Pending == 0) { timer = 0; return false; }
            timer -= delta;
            if (timer > 0.000001f) return false;
            Pending--;
            timer = spacing;
            return true;
        }
    }
    // Pure combat clock: no Unity objects, native wrappers or global kill count.
    internal sealed class TachyonCycle
    {
        internal const int KillsPerUltimate = 200;
        internal const float Duration = 6f;
        internal const float SalvoInterval = 0.3f;
        internal int PendingKills { get; private set; }
        private double remaining;
        internal float Remaining => (float)remaining;
        internal bool Ultimate => remaining > 0.000001;
        internal bool FrontRay { get; private set; }
        internal bool BackRay { get; private set; }
        internal bool RayForSide(bool rear, bool supported) => Ultimate
            ? (rear ? BackRay : FrontRay) : supported;
        internal bool ProjectilesForSide(bool rear, bool supported) => !RayForSide(rear, supported);
        private int salvos;

        internal void AddKills(int count)
        {
            if (count > 0) PendingKills = (int)Math.Min(int.MaxValue, (long)PendingKills + count);
        }

        internal bool Begin(bool frontPlantern, bool backPlantern)
        {
            if (Ultimate || PendingKills < KillsPerUltimate) return false;
            PendingKills -= KillsPerUltimate;
            remaining = Duration;
            // A supported ultimate starts with two rays. A projectile ultimate
            // may subsequently convert just the side receiving a new Plantern.
            FrontRay = BackRay = frontPlantern || backPlantern;
            salvos = 0;
            return true;
        }

        internal void Adapt(bool frontPlantern, bool backPlantern)
        {
            if (!Ultimate) return;
            FrontRay |= frontPlantern;
            BackRay |= backPlantern;
        }

        internal bool SalvoDue(float delta)
        {
            if (!Ultimate || delta <= 0f) return false;
            if (salvos >= 20 || Duration - remaining + 0.000001 < salvos * (double)SalvoInterval) return false;
            salvos++;
            return true;
        }

        internal void Advance(float delta)
        {
            remaining = Math.Max(0.0, remaining - Math.Max(0f, delta));
            if (remaining < 0.000001) remaining = 0;
            if (!Ultimate) FrontRay = BackRay = false;
        }
    }
}
