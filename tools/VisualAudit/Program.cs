using PlantsPlus.Plants;
using PlantsPlus.Zombies;
int checks=0,failures=0;
void Equal<T>(T actual,T expected,string why)where T:notnull{checks++;if(!actual.Equals(expected)){failures++;Console.WriteLine($"FAIL {why}: expected {expected}, got {actual}");}}
foreach(int count in new[]{-1,0,1,14,int.MaxValue})
{
    Equal(RainVisualRules.Active("spore_ball",count),true,"Ammo parent stays active at every charge count");
    Equal(RainVisualRules.Renderer("spore_ball",count),false,"Only parent's legacy sprite hidden, not descendants");
    Equal(RainVisualRules.Active("waterball",count),count<=0,"Water mesh without charges");
    Equal(RainVisualRules.Renderer("waterball",count),count<=0,"Water renderer matches mesh");
    Equal(RainVisualRules.Active("Icecube",count),count>0,"Authored Icecube object with charges");
    Equal(RainVisualRules.Renderer("icecube",count),count>0,"Disabled authored ice renderer must be enabled");
}
Equal(RainVisualRules.IsNode("ICECUBE"),true,"Case-independent author names");Equal(RainVisualRules.IsNode("basket"),false,"Basket untouched");
Equal(ZombillagerRules.HeadStage(6000,6000,2),2,"Native broken-stage counter remains authoritative after healing");
Equal(ZombillagerRules.HeadStage(0,6000,2),-1,"Fallen armor must not reactivate");
foreach(var test in new[]{(6000,6000,0),(4000,6000,0),(3999,6000,1),(2000,6000,1),(1999,6000,2),(1,6000,2),(0,6000,-1),(-1,6000,-1),(12000,12000,0),(7999,12000,1),(3999,12000,2),(10,0,-1),(3,5,0),(2,5,1),(1,5,1)})
    Equal(ZombillagerRules.HeadStage(test.Item1,test.Item2),test.Item3,"Native strict integer armor thirds");
if(failures!=0)throw new Exception($"{failures}/{checks} visual-policy checks failed");
Console.WriteLine($"PASS: {checks} ammo hierarchy/renderer and native armor-stage checks");
