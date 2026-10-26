using PlantsPlus.Plants;

int checks=0, failures=0;
void Equal<T>(T actual,T expected,string why) where T:notnull
{ checks++; if(!actual.Equals(expected)){failures++;Console.WriteLine($"FAIL: {why}: expected {expected}, got {actual}");} }
var puffs=new List<int>{987,6032};
ShrapnelRules.EnsurePuff(puffs,6047);
Equal(puffs.Contains(6047),true,"Placement registry recognizes the new Puff ID");
Equal(puffs.Count,3,"Existing Puff entries retained when adding Shrapnel");
ShrapnelRules.EnsurePuff(puffs,6047);
Equal(puffs.Count,3,"Repeated initialization does not duplicate Puff registration");
Equal(puffs.Contains(987)&&puffs.Contains(6032),true,"Native SP and Lob classification preserved");
// Changing the special/poison/death guards or the 25% boundary must fail these tests.
int holes=0,clouds=0;
for(int roll=0;roll<100;roll++)
{
    var result=ShrapnelRules.AfterHit(true,true,true,true,roll);
    if(result==ShrapnelProc.BlackHole) holes++;
    if(result==ShrapnelProc.PoisonCloud) clouds++;
    Equal(result,roll<25?ShrapnelProc.BlackHole:ShrapnelProc.PoisonCloud,"Mutually exclusive death proc");
    Equal(ShrapnelRules.AfterHit(false,true,true,true,roll),ShrapnelProc.None,"Normal kills never create fields");
    Equal(ShrapnelRules.AfterHit(true,false,true,true,roll),ShrapnelProc.None,"Poison applied during the lethal hit is not pre-existing poison");
    Equal(ShrapnelRules.AfterHit(true,true,true,false,roll),ShrapnelProc.None,"Surviving targets never create fields");
    Equal(ShrapnelRules.AfterHit(true,true,false,true,roll),ShrapnelProc.None,"An already dead target cannot proc twice");
}
Equal(holes,25,"25 of 100 equally likely rolls create a black hole");
Equal(clouds,75,"The remaining 75 rolls create exactly one cloud");
Equal(ShrapnelRules.HitDamage(40,false,false),40,"SP base shot damage");
Equal(ShrapnelRules.HitDamage(40,true,false),160,"Normal poison bonus replaces the SP frozen-target bonus");
Equal(ShrapnelRules.HitDamage(480,false,false),480,"Native special already carries the 12x multiplier");
Equal(ShrapnelRules.HitDamage(480,true,false),1920,"Poisoned special is 48x base, not multiplied by 12 twice");
Equal(ShrapnelRules.HitDamage(40,true,true),480,"SP damage modifier uses 12x instead of 4x");
Equal(ShrapnelRules.HitDamage(int.MaxValue,true,true),int.MaxValue,"Overflow saturates rather than healing the target");
Equal(ShrapnelRules.HitDamage(-1,true,false),0,"Negative damage never heals");
for(int hit=0;hit<=7;hit++)
{
    Equal(ShrapnelRules.ShouldSplit(true,false,hit),hit>=1&&hit<=5,"Only the first five horizontal hits split");
    Equal(ShrapnelRules.ShouldSplit(true,true,hit),false,"Diagonal child shots never recurse");
    Equal(ShrapnelRules.ShouldSplit(false,false,hit),false,"No splitting without the native Odyssey modifier");
}
Equal(ShrapnelRules.SplitDamage(40,1),48,"First split +20%");
Equal(ShrapnelRules.SplitDamage(40,5),80,"Fifth split +100%");
Equal(ShrapnelRules.SplitDamage(int.MaxValue,5),int.MaxValue,"Split damage cannot wrap");
if(failures>0) throw new Exception($"{failures}/{checks} Shrapnel checks failed");
Console.WriteLine($"PASS: {checks} Shrapnel poison, lethal-hit, exclusive probability, damage and split checks.");
