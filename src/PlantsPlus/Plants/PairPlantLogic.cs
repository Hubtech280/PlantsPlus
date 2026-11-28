using System.Collections.Generic;

namespace PlantsPlus.Plants
{
    internal sealed class FearEdge
    {
        private bool scared;
        internal bool Observe(bool value) { bool entered = value && !scared; scared = value; return entered; }
    }
    internal static class SpeedyVariantMath
    {
        internal static bool ShouldScanFear(bool observed,bool protectedByPumpkin) => !observed && !protectedByPumpkin;
        internal static int RuntimeMask(int current,int template,int fallback) => current != 0 ? current : template != 0 ? template : fallback;
        internal static string FearClipKey(string name)
        {
            name=name.Replace("_", "").Replace(" ", "").ToLowerInvariant();
            return name.StartsWith("fs",System.StringComparison.Ordinal) ? name.Substring(2) : name;
        }
        internal static float AnimationSpeed(float nativeSpeed,float nativeAttribute,float correctedAttribute) =>
            System.Math.Max(1f,nativeSpeed*(1f+correctedAttribute)/System.Math.Max(0.00001f,1f+nativeAttribute));
        internal static float Boost(float before, float after, bool first) => first && after > before ? before + (after-before)*0.5f : after;
        internal static bool InFreezeArea(int x, int y, int otherX, int otherY) => System.Math.Abs(x-otherX) <= 2 && System.Math.Abs(y-otherY) <= 2;
    }
    internal static class PairPlantDataMirror
    {
        internal static bool TryCopy<T>(T? source, T? target, System.Action<T,T> copy) where T : class
        {
            if (source == null || target == null) return false;
            copy(source, target);
            return true;
        }
    }
    internal static class SpecialLayerCatalog
    {
        // 4.0 placement uses a separate layer lookup, not only TypeData sets.
        internal static int ResolveLayer(int nativeLayer,bool custom,int classified)=>
            custom && classified is >=2 and <=4 ? classified : nativeLayer;
        internal static int Sync<T>(IEnumerable<T> plants, System.Func<T,bool> pot,
            System.Func<T,bool> pumpkin, System.Func<T,bool> flying,
            System.Func<T,bool> addPot, System.Func<T,bool> addPumpkin, System.Func<T,bool> addFlying)
        {
            int added = 0;
            foreach (T plant in plants)
            {
                if (pot(plant) && addPot(plant)) added++;
                if (pumpkin(plant) && addPumpkin(plant)) added++;
                if (flying(plant) && addFlying(plant)) added++;
            }
            return added;
        }
    }
    internal static class PreviewSpriteSelection
    {
        internal static float FlattenScale(float rootScale, float childScale) => rootScale * childScale;
        internal static int Find(bool rootHasSprite, IReadOnlyList<bool> children)
        {
            if (!rootHasSprite)
                for (int i = 0; i < children.Count; i++)
                    if (children[i]) return i;
            return -1;
        }
    }
    internal static class SpecialLayerOccupancy
    {
        internal static bool Allow(bool nativeAllowed, int incoming, int occupant,
            bool customInvolved, bool fusion) => nativeAllowed &&
                (!customInvolved || incoming != occupant ||
                 (incoming != 2 && incoming != 3 && incoming != 4) || fusion);
    }
    internal static class RepeatatoShotPlacement
    {
        internal static (float x, float y) AtMuzzle(float x, float y,
            float muzzleX, float muzzleY) => (muzzleX, muzzleY);
    }

    internal sealed class RepeatatoBurst
    {
        internal bool Pending { get; private set; }
        private float remaining;
        internal void Queue() { if (!Pending) { Pending = true; remaining = 0.15f; } }
        internal bool Advance(float delta, bool live)
        {
            if (!live) { Cancel(); return false; }
            if (!Pending || delta <= 0f) return false;
            remaining -= delta;
            if (remaining > 0.000001f) return false;
            Cancel();
            return true;
        }
        internal void Cancel() { Pending = false; remaining = 0f; }
    }

    internal static class SprucePotLogic
    {
        internal static float Modifier(int outgoingWithoutPot, int baseDamage) =>
            baseDamage > 0 ? System.Math.Max(0, outgoingWithoutPot) * 0.25f / baseDamage : 0f;
        internal static HashSet<int> BuildFamily(IEnumerable<int> native,
            IEnumerable<(int target, int left, int right)> recipes, int pot)
        {
            var family = new HashSet<int>(native);
            bool changed;
            do
            {
                changed = false;
                foreach (var recipe in recipes)
                    if (recipe.target != pot && (family.Contains(recipe.left) || family.Contains(recipe.right)))
                        changed |= family.Add(recipe.target);
            } while (changed);
            family.Remove(pot);
            return family;
        }
        internal static int Damage(int original, bool boosted) => !boosted || original <= 0
            ? original : (int)System.Math.Min(int.MaxValue, System.Math.Round(original * 1.25));
        internal static float Countdown(float before, float after, bool boosted) =>
            boosted && before > after ? after - (before - after) * 0.25f : after;
    }
}
