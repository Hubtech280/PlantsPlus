using PlantsPlus.Core;

int checks = 0;
void Check(bool ok, string name) { checks++; if (!ok) throw new Exception(name); }
foreach (var entry in new[] { (0f, MoonLightKind.None), (599.9f, MoonLightKind.None),
    (600f, MoonLightKind.Moon), (1019f, MoonLightKind.Moon), (1020f, MoonLightKind.None) })
    Check(NightRoofLightState<object>.Resolve(entry.Item1, false) == entry.Item2, "Timing " + entry.Item1);
foreach (float time in new[] { 5f, 600f, 1020f, 5000f })
    Check(NightRoofLightState<object>.Resolve(time, true) == MoonLightKind.Blood, "Blood priority " + time);

var created = new List<object>();
var released = new List<object>();
bool available = false;
int attempts = 0;
var state = new NightRoofLightState<object>(kind => {
    attempts++;
    if (!available) return null;
    var effect = new object(); created.Add(effect); return effect;
}, effect => released.Add(effect));
state.SetState(MoonLightKind.None);
Check(attempts == 0, "No creation before arrival");
state.SetState(MoonLightKind.Moon);
available = true;
state.SetState(MoonLightKind.Moon);
Check(attempts == 2 && created.Count == 1, "Unavailable prefab retries");
state.SetState(MoonLightKind.Moon);
Check(created.Count == 1, "No duplicate");
state.SetState(MoonLightKind.Blood);
Check(created.Count == 2 && released.Count == 1 && ReferenceEquals(released[0], created[0]), "Transition releases own normal effect");
state.SetState(MoonLightKind.None);
Check(released.Count == 2, "Expiry clears effect");
state.SetState(MoonLightKind.Blood);
state.Dispose(); state.Dispose();
Check(released.Count == 3, "Teardown exactly once");
state.SetState(MoonLightKind.Blood);
Check(created.Count == 3, "Disposed board cannot recreate effects");
foreach (int scene in new[] { 4, 5 })
{
    Check(!RoofPotPolicy.Filter(true, scene, false, false, false, false), "Ordinary plant requires pot on roof " + scene);
    Check(RoofPotPolicy.Filter(true, scene, false, false, false, true), "Ordinary plant on pot " + scene);
    Check(RoofPotPolicy.Filter(true, scene, true, false, false, false), "Bounce family without pot " + scene);
    Check(RoofPotPolicy.Filter(true, scene, false, true, false, false), "Pot card on bare roof " + scene);
    Check(RoofPotPolicy.Filter(true, scene, false, false, true, false), "Fusion ingredient on Bounce family " + scene);
    foreach (bool family in new[] { false, true })
        Check(!RoofPotPolicy.Filter(false, scene, family, true, true, true), "Other native rejection preserved " + scene);
}
Check(RoofPotPolicy.Filter(true, 0, false, false, false, false), "Lawn unchanged");
Check(!RoofPotPolicy.Filter(false, 0, false, false, false, true), "Native lawn rejection unchanged");
Console.WriteLine($"NightRoofAudit PASS: {checks} checks.");
