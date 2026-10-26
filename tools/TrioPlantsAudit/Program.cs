using PlantsPlus.Plants;
int checks=0;
void Equal<T>(T expected,T actual,string label){checks++;if(!Equals(expected,actual))throw new Exception(label+": expected "+expected+", got "+actual);}
foreach(int armor in new[]{2,4,7,8,10})
{
    Equal(true,TrioRules.Metal(armor,1,true,0,0,false,0,false),"live metal armor "+armor);
    Equal(false,TrioRules.Metal(armor,0,true,0,0,false,0,false),"broken armor "+armor);
    Equal(false,TrioRules.Metal(armor,1,false,0,0,false,0,false),"removed armor "+armor);
}
foreach(int armor in new[]{0,1,3,5,6,9})Equal(false,TrioRules.Metal(armor,10,true,0,0,false,0,false),"nonmetal armor "+armor);
foreach(int armor in new[]{1,3,6})Equal(true,TrioRules.Metal(0,0,false,armor,1,true,0,false),"metal shield "+armor);
foreach(int armor in new[]{0,2,4,5})Equal(false,TrioRules.Metal(0,0,false,armor,10,true,0,false),"nonmetal shield "+armor);
for(int item=1;item<=5;item++){
 Equal(true,TrioRules.Metal(0,0,false,0,0,false,item,true),"live tool");
 Equal(false,TrioRules.Metal(0,0,false,0,0,false,item,false),"removed tool");
}
Equal(40,TrioRules.LureDamage(20,true),"double damage");
Equal(20,TrioRules.LureDamage(20,false),"unarmored damage");
Equal(0,TrioRules.LureDamage(-1,true),"negative damage");
Equal(int.MaxValue,TrioRules.LureDamage(int.MaxValue,true),"overflow");
for(int roll=0;roll<100;roll++){
 Equal(roll<35,TrioRules.MiniProc(true,roll),"mini chance");
 Equal(false,TrioRules.MiniProc(false,roll),"no hits no mini");
 Equal(roll<20,TrioRules.BoltProc(roll),"bolt chance");
}
Equal(false,TrioRules.MiniProc(true,-1),"invalid roll");
Equal(false,TrioRules.BoltProc(100),"invalid roll");
var gate=new TrioImpact();Equal(true,gate.TryConsume(),"first impact");Equal(false,gate.TryConsume(),"duplicate impact");gate.Reset();Equal(true,gate.TryConsume(),"pooled reset");
var candidates=new[]{new Candidate(1,0,true),new Candidate(2,4,true),new Candidate(3,.5f,false),new Candidate(4,1,true),new Candidate(5,2,true)};
Equal(4,TrioRules.Nearest(candidates,1,x=>x.Id,x=>x.Live,x=>x.DistanceSquared,2.56f)?.Id??0,"nearest distinct living within range");
Equal(0,TrioRules.Nearest(candidates,1,x=>x.Id,x=>x.Live,x=>x.DistanceSquared,.25f)?.Id??0,"no distant target");
var queue=new MiniSpawnQueue();var spawns=new List<MiniSpawnRequest>();var errors=new List<Exception>();
queue.Enqueue(new(7,2,4.5f,1.5f,10));
Equal(0,spawns.Count,"native attack only enqueues, never spawns inline");
queue.Drain(7,10,spawns.Add,errors.Add);
Equal(0,spawns.Count,"same-frame update must not spawn");
queue.Drain(7,11,spawns.Add,errors.Add);
Equal(1,spawns.Count,"spawn occurs on next frame");
Equal(2,spawns[0].Row,"queued row preserved");Equal(4.5f,spawns[0].X,"queued position preserved");
queue.Drain(7,12,spawns.Add,errors.Add);Equal(1,spawns.Count,"spawn not repeated by other plant updates");
queue.Enqueue(new(7,1,2,3,12));queue.Drain(8,13,spawns.Add,errors.Add);
Equal(1,spawns.Count,"old-board requests discarded");
queue.Enqueue(new(8,1,2,3,13));queue.Clear();queue.Drain(8,14,spawns.Add,errors.Add);
Equal(1,spawns.Count,"game reset cancels pending spawns");
queue.Enqueue(new(8,1,2,3,14));queue.Enqueue(new(8,2,2,3,14));
queue.Drain(8,15,r=>{if(r.Row==1)throw new InvalidOperationException("fixture");spawns.Add(r);},errors.Add);
Equal(1,errors.Count,"spawn failure reported");Equal(2,spawns.Count,"later requests survive failed spawn");
queue.Enqueue(new(8,3,2,3,15));queue.Drain(8,16,r=>{spawns.Add(r);queue.Enqueue(new(8,4,2,3,16));},errors.Add);
Equal(3,spawns.Count,"reentrant request not executed in same drain");
queue.Drain(8,17,spawns.Add,errors.Add);Equal(4,spawns.Count,"reentrant request executes next frame");
Console.WriteLine($"PASS: {checks} trio policy checks");
record Candidate(int Id,float DistanceSquared,bool Live);
