using PlantsPlus.Plants;

int checks=0;
void Equal<T>(T expected,T actual,string name) {checks++; if(!EqualityComparer<T>.Default.Equals(expected,actual)) throw new Exception($"{name}: expected {expected}, got {actual}");}
foreach(var (input,expected) in new[]{(-5,0),(0,0),(1,1),(10,10),(11,10),(1000,10)})
    Equal(expected,V14FourPlantRules.MiniGarlicDamage(input),"Mini Garlic incoming "+input);
for(int x=-4;x<=4;x++) for(int y=-4;y<=4;y++)
    Equal(x>=-2 && x<=2 && y>=-2 && y<=2,V14FourPlantRules.InFlashpointArea(4,2,4+x,2+y),$"aura {x},{y}");
foreach(var (roll,expected) in new[]{(-.1f,false),(0f,true),(.199f,true),(.2f,false),(.99f,false),(float.NaN,false)})
    Equal(expected,V14FourPlantRules.ExtraIceSpore(roll),"ice spore "+roll);
var detonation=new FlashpointDetonation();
Equal(false,detonation.TryTrigger(false,true),"preview cannot detonate");
Equal(false,detonation.TryTrigger(true,false),"calm cannot detonate");
Equal(true,detonation.TryTrigger(true,true),"first fear detonates");
Equal(false,detonation.TryTrigger(true,true),"second callback cannot detonate");
Equal(false,detonation.TryTrigger(true,false),"cannot reset used detonation");
Equal(0f,V14FourPlantRules.AuraBonus(false),"remove aura");
Equal(.25f,V14FourPlantRules.AuraBonus(true),"one nonstacking aura");
Equal("1,2,3",string.Join(',',V14FourPlantRules.ThreeDistinct(new[]{1,1,-1,2,3,4},x=>x>0,x=>x)),"three distinct valid targets");
Equal("",string.Join(',',V14FourPlantRules.ThreeDistinct(Array.Empty<int>(),x=>true,x=>x)),"no targets");
Equal("1,2",string.Join(',',V14FourPlantRules.ThreeDistinct(new[]{1,2,1},x=>true,x=>x)),"two targets");
Equal(1,V14FourPlantRules.BeforeSiblingIndex(1,2,true),"already before stays before");
Equal(2,V14FourPlantRules.BeforeSiblingIndex(4,2,true),"move before from after");
Equal(2,V14FourPlantRules.BeforeSiblingIndex(0,2,false),"move before from another page");
Equal(2,V14FourPlantRules.AfterSiblingIndex(1,2,true),"insert directly after Electronion from before");
Equal(3,V14FourPlantRules.AfterSiblingIndex(4,2,true),"insert directly after Electronion from after");
Equal(3,V14FourPlantRules.AfterSiblingIndex(0,2,false),"insert after Electronion from another page");
Equal(true,V14FourPlantRules.CanPlaceStormion(true,false),"glove move does not require Electronion");
Equal(true,V14FourPlantRules.CanPlaceStormion(false,true),"card upgrades Electronion");
Equal(false,V14FourPlantRules.CanPlaceStormion(false,false),"card cannot plant on empty tile");
var upgradeSlot=typeof(V14FourPlantRules).GetMethod("UpgradeSlot",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)
    ?? throw new Exception("Stormion has no upgrade-column placement policy");
foreach(var item in new[]{(47,9,7,52),(2,9,7,7),(20,9,16,25),(47,0,7,-1),(47,9,-1,-1)})
    Equal(item.Item4,(int)upgradeSlot.Invoke(null,new object[]{item.Item1,item.Item2,item.Item3})!,"upgrade column placement "+item);
foreach(string scope in new[]{"PlantsPlus.Core.V14FourPlants+Stats","PlantsPlus.Core.FlashpointRuntime+Shot","PlantsPlus.Core.FlashpointAura+Damage","PlantsPlus.Core.StormionRuntime+Search"})
    Equal(true,V14FourPlantRules.DeferUntilRegistered(scope),"defer new native parent hook "+scope);
Equal(false,V14FourPlantRules.DeferUntilRegistered("PlantsPlus.Core.SpeedyVariants+Shot"),"preserve existing startup phase");
Equal(false,V14FourPlantRules.DeferUntilRegistered("PlantsPlus.Core.V14FourPlantsUnrelated+Stats"),"exact deferred scope boundary");
Console.WriteLine($"FourPlantsAudit: {checks} checks passed");

var resolve=typeof(V14FourPlantRules).GetMethod("ResolveStormionHits",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)
    ??throw new Exception("A failing Stormion visual still aborts damage to the volley");
int[] health={270,270,270};var errors=new List<Exception>();
resolve.MakeGenericMethod(typeof(int)).Invoke(null,new object[]{new[]{0,1,2},
    (Action<int>)(i=>health[i]-=20),(Action<int>)(_=>throw new InvalidOperationException("missing particle asset")),
    (Action<Exception>)(error=>errors.Add(error))});
Equal("250,250,250",string.Join(',',health),"missing visual cannot cancel any hit");
Equal(3,errors.Count,"visual failure is reported for each affected hit");
health=new[]{270,270,270};errors.Clear();
resolve.MakeGenericMethod(typeof(int)).Invoke(null,new object[]{new[]{0,1,2},
    (Action<int>)(i=>{if(i==0)throw new InvalidOperationException("invalid target");health[i]-=20;}),
    (Action<int>)(_=>{}),(Action<Exception>)(error=>errors.Add(error))});
Equal("270,250,250",string.Join(',',health),"one invalid target cannot cancel other hits");
Equal(1,errors.Count,"damage failure reported");

var chain=typeof(V14FourPlantRules).GetMethod("StormionChains",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)
    ??throw new Exception("Stormion has no two-bounce-per-primary planner");
// Three widely separated primaries each have a straight two-link path.
int[] candidates={0,1,2,100,101,102,200,201,202,999};
string Plan(int[] primary,int[] pool,float radius=1f)=>string.Join(";",((System.Collections.IEnumerable)chain.MakeGenericMethod(typeof(int),typeof(int)).Invoke(null,
    new object[]{primary,pool,(Func<int,bool>)(i=>i!=999),(Func<int,int>)(i=>i),
        (Func<int,int,float>)((a,b)=>(a-b)*(a-b)),radius})!).Cast<object>().Select(edge=>{
            var type=edge.GetType();return $"{type.GetProperty("From")!.GetValue(edge)}>{type.GetProperty("To")!.GetValue(edge)}:{type.GetProperty("Branch")!.GetValue(edge)}:{type.GetProperty("Depth")!.GetValue(edge)}";}));
Equal("0>0:0:0;100>100:1:0;200>200:2:0;0>1:0:1;1>2:0:2;100>101:1:1;101>102:1:2;200>201:2:1;201>202:2:2",
    Plan(new[]{0,100,200},candidates),"three primaries each get two successive nonduplicate bounces");
Equal("0>0:0:0;2>2:1:0;0>1:0:1",Plan(new[]{0,2},new[]{0,1,1,2,999}),"reserved primaries and duplicate candidates cannot be hit again");
Equal("0>0:0:0",Plan(new[]{0},new[]{0,2,999}),"outside chain radius excluded");
Equal("",Plan(Array.Empty<int>(),candidates),"no primaries means no free chain hits");
Equal("0>0:0:0;0>1:0:1;1>2:0:2",Plan(new[]{0,0,999},new[]{0,1,2,3,999}),"two bounces is a hard cap even with more candidates");
var hitDamage=typeof(V14FourPlantRules).GetMethod("StormionDamage",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)
    ??throw new Exception("Stormion must retain full primary damage and native-style half-damage chain hits");
foreach(var item in new[]{(20,0,20),(20,1,10),(20,2,10),(21,1,10),(1,1,1),(0,2,0),(-1,0,0)})
    Equal(item.Item3,(int)hitDamage.Invoke(null,new object[]{item.Item1,item.Item2})!,"Stormion direct/chain damage "+item);
Console.WriteLine($"FourPlantsAudit including failure isolation/chains: {checks} checks passed");
