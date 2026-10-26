using PlantsPlus.Zombies;
int count=0;
void Eq<T>(T want,T got,string why){count++;if(!Equals(want,got))throw new Exception(why+": wanted "+want+", got "+got);}
Eq(1500,ZombillagerRules.HalfHealth(3000),"half body");Eq(6000,ZombillagerRules.HalfHealth(12000),"half armor");
Eq(0,ZombillagerRules.HalfHealth(0),"absent armor stays absent");Eq(1,ZombillagerRules.HalfHealth(1),"tiny pool stays positive");
foreach(int id in new[]{109,204,257,304,305,7000})Eq(true,ZombillagerRules.FootballNut(id),"football nut family");
foreach(int id in new[]{9,61,66,78,79,91,118,218,220,225,256,260,303,306})Eq(false,ZombillagerRules.FootballNut(id),"unrelated football excluded");
Eq(1.25f,ZombillagerRules.Aura(true,true),"eligible aura");Eq(1f,ZombillagerRules.Aura(false,true),"no source");Eq(1f,ZombillagerRules.Aura(true,false),"unrelated target");
var sources=new[]{new AuraSource(true,false),new AuraSource(true,false),new AuraSource(false,true)};
Eq(true,ZombillagerRules.HasSource(sources,false),"two hostile sources present");
Eq(false,ZombillagerRules.HasSource(sources,true),"dead hypnotized source does not boost allies");
Eq(125,ZombillagerRules.BiteDamage(100,true,false,0,false),"normal family bite aura");
Eq(156,ZombillagerRules.BiteDamage(100,true,true,1134,true),"aura plus marigold bonus");
Eq(175,ZombillagerRules.BiteDamage(100,true,true,916,true),"Midas override, not double target bonus");
Eq(175,ZombillagerRules.BiteDamage(100,true,true,923,true),"Aegis override");
Eq(140,ZombillagerRules.BiteDamage(100,false,true,916,true),"personal bonus without aura");
Eq(100,ZombillagerRules.BiteDamage(100,false,false,916,true),"other zombie no personal bonus");
Eq(100,ZombillagerRules.BiteDamage(100,false,true,19,false),"ordinary plant");
Eq(int.MaxValue,ZombillagerRules.BiteDamage(int.MaxValue,true,true,916,true),"overflow saturates");
for(int i=0;i<100;i++)Eq(2.5f,ZombillagerRules.Speed(2f,true),"native speed recalculation never compounds");
Eq(0f,ZombillagerRules.Speed(0,true),"frozen stays stopped");Eq(.625f,ZombillagerRules.Speed(.5f,true),"cold multiplier retained");Eq(2f,ZombillagerRules.Speed(2,false),"aura removal");
var field=100;
try{using var scope=new BiteScope(()=>field,v=>field=v,125);Eq(125,field,"scope applies boost");throw new InvalidOperationException("native fixture");}catch(InvalidOperationException){}
Eq(100,field,"exception restores damage");
using(var outer=new BiteScope(()=>field,v=>field=v,125)){using(var inner=new BiteScope(()=>field,v=>field=v,175))Eq(175,field,"nested bite");Eq(125,field,"inner restores outer");}
Eq(100,field,"nested scopes restore original");
var repeated=new BiteScope(()=>field,v=>field=v,125);repeated.Dispose();field=90;repeated.Dispose();Eq(90,field,"postfix plus finalizer restores only once");
var family=ZombillagerRules.Marigolds(new[]{(31,33,1143),(1143,3,1144),(31,31,1140),(3,4,999)},new[]{(7007,1144,3),(7008,7007,4)});
foreach(int id in new[]{1143,1144,1140,7007,7008})Eq(true,family.Contains(id),"native/custom marigold ancestry");
Eq(false,family.Contains(31),"plain Marigold is not a fusion");Eq(false,family.Contains(999),"unrelated fusion");
Eq(false,ZombillagerRules.HasSource(new[]{new AuraSource(false,false),new AuraSource(false,false)},false),"last source dead");
Eq(true,ZombillagerRules.HasSource(new[]{new AuraSource(true,true)},true),"hypnotized aura on friendly side");
Eq(false,ZombillagerRules.HasSource(new[]{new AuraSource(true,true)},false),"hypnotized source stops hostile aura");
Console.WriteLine($"PASS: {count} Zombillager checks");
