using PlantsPlus.Plants;
int tests = 0;
void Check(bool value, string label) { tests++; if (!value) throw new Exception(label); }
Check(!SpeedyVariantMath.ShouldScanFear(false,true), "Native fear-protection pumpkin suppresses fallback detection");
Check(SpeedyVariantMath.ShouldScanFear(false,false), "Unprotected custom plant receives missing native fear scan");
Check(!SpeedyVariantMath.ShouldScanFear(true,false), "Do not repeat an observed native fear scan in the same frame");
Check(SpeedyVariantMath.RuntimeMask(512,0,512)==512, "Empty prefab mask cannot erase live zombie detection mask");
Check(SpeedyVariantMath.RuntimeMask(128,512,512)==128, "Runtime enemy mask takes priority over prefab defaults");
Check(SpeedyVariantMath.RuntimeMask(0,1024,512)==1024, "Configured native prefab mask used when runtime mask absent");
Check(SpeedyVariantMath.RuntimeMask(0,0,512)==512, "Named zombie layer is fallback when both masks absent");
Check(SpeedyVariantMath.FearClipKey("fs_scaredidle")=="scaredidle", "Flurry hiding clip maps to native hiding state rather than idle");
Check(SpeedyVariantMath.FearClipKey("scaredgrow")=="scaredgrow", "Recovery clip retains distinct state");
Check(SpeedyVariantMath.FearClipKey("fs_idle")=="idle", "Flurry resting clip maps only to native rest");
var fearEdge = new FearEdge();
Check(fearEdge.Observe(true), "Flurry pulses on entering fear");
Check(!fearEdge.Observe(true), "Flurry cannot repeatedly freeze while scared");
Check(!fearEdge.Observe(false) && fearEdge.Observe(true), "Recovery rearms next fear pulse");
Check(SpeedyVariantMath.Boost(1f,1.2f,true) > 1.0999f && SpeedyVariantMath.Boost(1f,1.2f,true) < 1.1001f, "First shot gets half the native boost increment");
Check(SpeedyVariantMath.Boost(1.1f,1.3f,false) == 1.3f, "Second shot keeps full native increment");
Check(SpeedyVariantMath.Boost(4f,4f,true) == 4f, "Native boost cap is preserved");
Check(System.Math.Abs(SpeedyVariantMath.Boost(3.95f,4f,true)-3.975f)<0.00001f,
    "First shot halves the actual native gain even at the cap boundary");
Check(System.Math.Abs(SpeedyVariantMath.AnimationSpeed(3f,2f,1.5f)-2.5f)<0.00001f,
    "Corrected first boost also corrects the native ShootSpeed animation ratio");
Check(SpeedyVariantMath.AnimationSpeed(1f,0.1f,0.05f)==1f,
    "Native minimum animation speed retained after half gain");
Check(SpeedyVariantMath.InFreezeArea(4,2,6,4), "5x5 includes diagonal corner");
Check(!SpeedyVariantMath.InFreezeArea(4,2,7,2), "5x5 excludes third column away");
Check(!SpeedyVariantMath.InFreezeArea(4,2,4,5), "5x5 excludes third row away");
var statsTarget = new StatsFixture { Cost = 25 };
bool missingSkipped = false;
try { missingSkipped = !PairPlantDataMirror.TryCopy<StatsFixture>(null, statsTarget, (a,b) => b.Cost = a.Cost); }
catch (NullReferenceException) { }
Check(missingSkipped && statsTarget.Cost == 25, "Early missing native stats do not abort later plant initialization");
Check(!PairPlantDataMirror.TryCopy(new StatsFixture { Cost = 100 }, (StatsFixture?)null, (a,b) => b.Cost = a.Cost), "Missing custom stats are deferred safely");
Check(PairPlantDataMirror.TryCopy(new StatsFixture { Cost = 100 }, statsTarget, (a,b) => b.Cost = a.Cost) && statsTarget.Cost == 100, "Later native initialization copies actual stats");
float previewScale = PreviewSpriteSelection.FlattenScale(0.10486974f, 0.38075802f);
Check(System.Math.Abs(previewScale - 0.03993f) < 0.00001f, "Single-root preview retains authored world size");
var pots = new HashSet<int> {27};
var pumpkins = new HashSet<int> {30};
var flyers = new HashSet<int> {100};
int SyncLayers() => SpecialLayerCatalog.Sync(new[] {6044,6033,6000,6020,6043},
    id => id == 6044 || id == 6033, id => id == 6000, id => id == 6020,
    pots.Add, pumpkins.Add, flyers.Add);
Check(SyncLayers() == 4, "Native catalog receives all four custom special-layer plants");
Check(pots.SetEquals(new[] {27,6044,6033}), "Native pot IDs preserved and custom pots added without ordinary mine");
Check(pumpkins.SetEquals(new[] {30,6000}), "Custom pumpkin registered independently of pots");
Check(flyers.SetEquals(new[] {100,6020}), "Custom flying plant registered independently of ground plants");
Check(SyncLayers() == 0, "Repeated initialization does not duplicate native catalog entries");
foreach (int layer in new[] {2,3,4})
{
    Check(!SpecialLayerOccupancy.Allow(true,layer,layer,true,false), "Reject custom special-layer stacking " + layer);
    Check(SpecialLayerOccupancy.Allow(true,layer,layer,true,true), "Keep valid same-layer fusion " + layer);
    Check(SpecialLayerOccupancy.Allow(true,layer,layer,false,false), "Leave native-only replacement rules unchanged " + layer);
    Check(!SpecialLayerOccupancy.Allow(false,layer,layer,true,true), "Fusion never overrides native rejection " + layer);
}
Check(SpecialLayerOccupancy.Allow(true,3,2,true,false), "Pot and pumpkin can coexist");
Check(SpecialLayerOccupancy.Allow(true,4,0,true,false), "Flying plant can coexist with ground plant");
Check(SpecialLayerOccupancy.Allow(true,0,0,true,false), "Ordinary fusion occupancy unchanged");
Check(PreviewSpriteSelection.Find(false, new[] {false,true}) == 1,
    "Card gets the authored child sprite when preview root is empty");
Check(PreviewSpriteSelection.Find(true, new[] {true}) == -1,
    "Existing root sprite is not replaced");
Check(PreviewSpriteSelection.Find(false, new[] {false,false}) == -1,
    "Missing art is not replaced with an arbitrary blank renderer");
var placed = RepeatatoShotPlacement.AtMuzzle(-2.5f,-1f,-2.1f,-0.2f);
Check(placed.x == -2.1f && placed.y == -0.2f, "Projectile starts at authored mouth rather than ground-level axis");
var lower = RepeatatoShotPlacement.AtMuzzle(1f,2f,1.4f,1.8f);
Check(lower.x==1.4f && lower.y==1.8f, "Lower animated mouth handled without fixed upward offset");
var burst = new RepeatatoBurst();
burst.Queue();
Check(burst.Pending, "Native first shot queues its second shot");
Check(!burst.Advance(0.1f, true), "Second shot is separated");
Check(burst.Advance(0.06f, true), "Second shot fires after delay");
Check(!burst.Pending && !burst.Advance(1f, true), "No third shot or backlog");
burst.Queue(); burst.Queue();
Check(burst.Advance(0.2f, true) && !burst.Advance(0.2f, true), "No recursive extra burst");
burst.Queue();
Check(!burst.Advance(0.3f, false) && !burst.Pending, "Dead/moved-away plant cancels pending shot");
burst.Queue(); burst.Cancel();
Check(!burst.Advance(1f, true), "Destroyed instance cancels shot");
foreach (int fps in new[] { 20, 60, 144 })
{
    burst.Queue(); int shots = 0;
    for (int frame = 0; frame < fps; frame++) if (burst.Advance(1f / fps, true)) shots++;
    Check(shots == 1, "One extra shot across frame rates " + fps);
}
var family = SprucePotLogic.BuildFamily(new[] {36, 947},
    new[] { (6044,36,27), (6016,36,1), (6017,6016,2), (6100,6101,2), (6101,6017,3), (6200,0,1) },6044);
Check(family.SetEquals(new[] {36,947,6016,6017,6101,6100}), "Recursive family, unordered recipes, no unrelated plants or pot");
Check(SprucePotLogic.Damage(80,true) == 100, "25 percent damage");
Check(SprucePotLogic.Damage(80,false) == 80, "No damage bonus off pot");
Check(SprucePotLogic.Damage(0,true) == 0, "No invented damage for non-attacker");
Check(System.Math.Abs(SprucePotLogic.Modifier(80,80)-0.25f)<0.00001f, "Native modifier grants quarter damage from base");
Check(System.Math.Abs(SprucePotLogic.Modifier(120,80)-0.375f)<0.00001f, "Native modifier composes as x1.25 with existing buffs");
Check(SprucePotLogic.Modifier(-2,80)==0f, "No positive damage invented from zero or negative native factor");
Check(System.Math.Abs(SprucePotLogic.Modifier(50,30)-0.41666667f)<0.00001f,
    "Native flat20 on base30 is not treated as plus2000percent");
Check(System.Math.Abs(SprucePotLogic.Modifier(80,40)-0.5f)<0.00001f,
    "Native percentage and flat effects compose to plus25percent total");
Check(SprucePotLogic.Modifier(20,0)==0f, "Zero base avoids division by zero");
for (int refresh = 0; refresh < 100; refresh++)
    Check(SprucePotLogic.Damage(80, true) == 100, "Native rebuilt outgoing damage never compounds " + refresh);
Check(SprucePotLogic.Damage(80,false) == 80, "Next native refresh removes bonus off pot");
Check(SprucePotLogic.Damage(20,true)==25 && SprucePotLogic.Damage(40,true)==50 &&
    SprucePotLogic.Damage(60,true)==75, "Aquatic stages boosted exactly once");
Check(System.Math.Abs(SprucePotLogic.Countdown(1f,0.9f,true)-0.875f)<0.00001f, "25 percent cadence, not minus25 interval");
Check(SprucePotLogic.Countdown(1f,0.9f,false)==0.9f, "No speed bonus off pot");
Check(SprucePotLogic.Countdown(0f,1.5f,true)==1.5f, "Native timer reset not boosted");
Check(SprucePotLogic.Countdown(1f,1f,true)==1f, "Paused timer unchanged");
Console.WriteLine($"PairPlantsAudit PASS: {tests} checks.");
sealed class StatsFixture { internal int Cost; }
