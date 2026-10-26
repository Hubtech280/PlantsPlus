using System.Reflection;
var assembly=Assembly.LoadFrom(Path.GetFullPath("src/build/PvZFusionPlus.dll"));
var type=assembly.GetType("PlantsPlus.Core.FinalPeaCycle");
if(type==null){Console.Error.WriteLine("FAIL: final pea shot cycles absent");return 1;}
int checks=0;
void Eq(object? actual,object expected,string name){checks++;if(!Equals(actual,expected))throw new Exception(name+": "+actual+" != "+expected);}
foreach(int count in new[]{3,5})
{
 var cycle=Activator.CreateInstance(type,new object[]{count})!;
 for(int i=1;i<=count*7;i++)Eq(type.GetMethod("Next")!.Invoke(cycle,null),i%count==0,"special shot "+count+"/"+i);
 type.GetMethod("Reset")!.Invoke(cycle,null);Eq(type.GetMethod("Next")!.Invoke(cycle,null),false,"new plant starts ordinary");
}
Eq(type.GetMethod("RechargeProgress")!.Invoke(null,new object[]{50f}),42.5f,"native85percent recharge reduction");
Console.WriteLine($"PASS: {checks} final pea cycle checks");
var choose=type.GetMethod("NextType");
if(choose==null){Console.Error.WriteLine("FAIL: shot selection without native virtual dispatch is absent");return 1;}
foreach(var fixture in new[]{(period:3,normal:97,special:8056),(period:5,normal:8057,special:8058)})
{
 var cycle=Activator.CreateInstance(type,new object[]{fixture.period})!;
 for(int i=1;i<=fixture.period*3;i++)Eq(choose.Invoke(cycle,new object[]{fixture.normal,fixture.special}),i%fixture.period==0?fixture.special:fixture.normal,"direct projectile sequence "+fixture.period+"/"+i);
}
var purchase=assembly.GetType("PlantsPlus.Core.Shop.RecipePurchaseJournal");
if(purchase==null){Console.Error.WriteLine("FAIL: durable recipe purchase transaction absent");return 1;}
string directory=Path.Combine(Path.GetTempPath(),"FinalPeaAudit-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);
try
{
 object New(string name)=>Activator.CreateInstance(purchase,new object[]{Path.Combine(directory,name)})!;
 object Invoke(object store,string method,params object[] args)=>purchase.GetMethod(method)!.Invoke(store,args)!;
 long wallet=15000,saved=15000;int saves=0;
 Func<long> read=()=>wallet;Action<long> write=value=>wallet=value;Action save=()=>{saved=wallet;saves++;};
 var store=New("normal.json");
 Eq(Invoke(store,"Buy",6057,read,write,save),"Bought","buy Magma");Eq(wallet,8000L,"exact7000 debit");
 Eq(Invoke(store,"Buy",6057,read,write,save),"Owned","duplicate purchase rejected");Eq(wallet,8000L,"no duplicate debit");
 Eq(Invoke(store,"Buy",6056,read,write,save),"Bought","buy Frost");Eq(wallet,0L,"exact8000 debit");Eq(saved,0L,"native wallet saved");
 Eq(Invoke(New("normal.json"),"Owns",6056),true,"Frost receipt survives reopen");Eq(Invoke(New("normal.json"),"Owns",6057),true,"Magma receipt survives reopen");
 wallet=6999;saves=0;var poor=New("poor.json");
 Eq(Invoke(poor,"Buy",6057,read,write,save),"Insufficient","insufficient funds");Eq(wallet,6999L,"no coins consumed on refusal");Eq(saves,0,"no native save on refusal");
 wallet=9000;var failure=New("failure.json");int calls=0;
 Action fail=()=>{calls++;if(calls==1)throw new IOException("native save failed");saved=wallet;};
 Eq(Invoke(failure,"Buy",6056,read,write,fail),"Failed","save failure rolls back");Eq(wallet,9000L,"rollback restores wallet");Eq(Invoke(failure,"Owns",6056),false,"failed purchase does not unlock");
 File.WriteAllText(Path.Combine(directory,"crash.json"),"{\"Version\":1,\"Owned\":[],\"Pending\":{\"Recipe\":6057,\"Before\":15000,\"After\":8000}}");
 var crash=New("crash.json");Eq(Invoke(crash,"Recover",8000L),true,"recover committed debit");Eq(Invoke(crash,"Owns",6057),true,"paid recipe recovered after crash");
 File.WriteAllText(Path.Combine(directory,"unpaid.json"),"{\"Version\":1,\"Owned\":[],\"Pending\":{\"Recipe\":6056,\"Before\":9000,\"After\":1000}}");
 var unpaid=New("unpaid.json");Eq(Invoke(unpaid,"Recover",9000L),true,"cancel uncommitted intent");Eq(Invoke(unpaid,"Owns",6056),false,"unpaid recipe stays locked");
 Eq(Invoke(New("different-profile.json"),"Owns",6057),false,"another profile has no entitlement");
 File.WriteAllText(Path.Combine(directory,"ambiguous.json"),"{\"Version\":1,\"Owned\":[],\"Pending\":{\"Recipe\":6057,\"Before\":15000,\"After\":8000}}");
 var ambiguous=New("ambiguous.json");Eq(Invoke(ambiguous,"Recover",12345L),false,"unknown wallet does not guess transaction outcome");
 wallet=12345;Eq(Invoke(ambiguous,"Buy",6056,read,write,save),"Failed","ambiguous journal blocks further spending");Eq(wallet,12345L,"ambiguous state preserves coins");
 wallet=9000;var rollback=New("rollback-failure.json");Action broken=()=>throw new IOException("wallet persistence unavailable");
 Eq(Invoke(rollback,"Buy",6056,read,write,broken),"Failed","failed save and rollback reported");
 Eq(Invoke(rollback,"Buy",6056,read,write,save),"Failed","uncertain rollback blocks retry until recovery");Eq(wallet,9000L,"blocked retry does not debit");
 Console.WriteLine($"PASS: {checks} combat/purchase checks");
}
finally{foreach(string file in Directory.GetFiles(directory))File.Delete(file);Directory.Delete(directory);}
return 0;
