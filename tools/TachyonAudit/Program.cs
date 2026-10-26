using PlantsPlus.Plants;

static void Check(bool value, string label)
{
    if (!value) throw new Exception(label);
}
var cycle = new TachyonCycle();
Check(cycle.ProjectilesForSide(false, false) && cycle.ProjectilesForSide(true, false), "unsupported normal uses spikes");
Check(!cycle.ProjectilesForSide(false, true) && !cycle.ProjectilesForSide(true, true), "normal ray mode excludes all spikes");
cycle.AddKills(199);
Check(!cycle.Begin(false, false), "199 kills must not trigger an ultimate");
cycle.AddKills(1);
Check(cycle.Begin(false, false) && cycle.PendingKills == 0, "200 kills triggers");
Check(!cycle.FrontRay && !cycle.BackRay, "unsupported cast starts with projectiles");
cycle.Advance(2f);
cycle.Adapt(true, false);
Check(cycle.FrontRay && !cycle.BackRay && cycle.Remaining == 4f, "front conversion preserves remaining time");
Check(!cycle.ProjectilesForSide(false, true) && cycle.ProjectilesForSide(true, true), "hybrid ultimate keeps only opposite side projectiles");
cycle.Adapt(false, false);
Check(cycle.FrontRay && !cycle.BackRay, "hybrid choice lasts for current cast");
cycle.AddKills(450);
Check(!cycle.Begin(true, true) && cycle.PendingKills == 450, "no overlapping cast or lost kills");
cycle.Advance(4f);
Check(cycle.Begin(false, true) && cycle.PendingKills == 250 && cycle.FrontRay && cycle.BackRay,
    "next supported cast has two rays");
cycle.Advance(6f);
Check(cycle.Begin(false, false) && cycle.PendingKills == 50 && !cycle.FrontRay && !cycle.BackRay,
    "next unsupported cast resets hybrid modes and keeps surplus");
cycle.Advance(6f);
Check(!cycle.Begin(false, false), "surplus under 200 cannot trigger");
cycle.AddKills(150);
Check(cycle.Begin(false, false), "600 total kills triggers a third earned cast");
var other = new TachyonCycle();
Check(other.PendingKills == 0 && !other.Begin(false, false), "separate plants cannot share credit");
foreach (float step in new[] { 0.01f, 0.02f, 0.05f, 0.1f })
{
    var cast = new TachyonCycle(); cast.AddKills(200); cast.Begin(false, false);
    int salvos = 0, frames = 0;
    while (cast.Ultimate && frames++ < 1000)
    {
        if (cast.SalvoDue(step)) salvos++;
        cast.Advance(step);
    }
    Check(salvos == 20, "6s at 0.3s must produce 20 salvos, got " + salvos + " for step " + step);
}
Console.WriteLine("PASS: personal 200-kill cycles, surplus, no overlap, two-ray start, one-sided hybrid conversion, time preservation, 20 salvos per 6s at four frame rates.");
var burst = new TachyonBurst();
burst.Queue(2, 0.18f);
Check(burst.Tick(0.05f), "first rear shot missing");
Check(!burst.Tick(0.05f) && !burst.Tick(0.05f) && !burst.Tick(0.05f), "rear pair fired together");
Check(burst.Tick(0.05f) && burst.Pending == 0, "second rear shot missing");
int rearTotal = 0;
for (int frame = 0; frame < 120; frame++)
{
    if (frame % 6 == 0) burst.Queue(4, 0.05f);
    if (burst.Tick(0.05f)) rearTotal++;
}
Check(rearTotal == 80 && burst.Pending == 0, "ultimate rear queue must not accumulate past the cast");
burst.Queue(4, 0.05f); burst.Cancel();
Check(!burst.Tick(0.05f), "conversion must cancel queued rear spikes immediately");
Console.WriteLine("PASS: rear spikes separated, 80 ultimate rear spikes without backlog, conversion cancels queued spikes.");
Check(TachyonRayPhase.TravelStep(0.4f, 0.5f, 0.05f) == 0f, "ray must not grow during preparation");
Check(!TachyonRayPhase.Ready(0.49f, 0.5f), "damage must not start during preparation");
float tip = 0f;
for (int i = 0; i < 5; i++) tip += TachyonRayPhase.TravelStep(0.5f + i * 0.05f, 0.5f, 0.05f);
Check(tip > 0f && tip < 6f, "beam must extend progressively, not spawn at full range");
Check(!TachyonRayPhase.Reaches(0f, tip, 6f), "unreached zombie cannot take ray damage");
Check(TachyonRayPhase.Reaches(0f, tip, 2f), "reached front zombie must be hittable");
Check(TachyonRayPhase.Reaches(5f, 2f, 3f) && !TachyonRayPhase.Reaches(5f, 2f, 1f), "rear ray respects its visible reach");
Console.WriteLine("PASS: no ray during charge, progressive extension, damage only within visible front/rear reach.");
Check(Math.Abs(TachyonRayPhase.MoveFraction(3f, 4f, 0f, 1f) - 0.2f) < 0.00001f, "managed tip interpolation must preserve travel distance");
Check(TachyonRayPhase.MoveFraction(0f, 0f, 0f, 1f) == 1f, "coincident tip must not produce NaN");
Check(TachyonRayPhase.MoveFraction(1f, 0f, 0f, 10f) == 1f, "tip must not overshoot target");
Console.WriteLine("PASS: managed tip interpolation, coincident endpoints and no overshoot; no Unity calls needed.");
