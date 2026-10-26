using System.Reflection;
using System.Text.RegularExpressions;
using System.Text.Json;
var assembly=Assembly.LoadFrom(Path.GetFullPath("src/build/PvZFusionPlus.dll"));
var content=assembly.GetType("PlantsPlus.Core.FinalPeaAlmanac");
if(content==null){Console.Error.WriteLine("FAIL: structured Frost/Magma Almanacs and independent flavor text absent");return 1;}
var language=assembly.GetType("PlantsPlus.Core.PlantsPlusLanguage",true)!;
var create=content.GetMethod("Create",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)!;
int checks=0;
void Require(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
string Plain(string s)=>Regex.Replace(s,"<[^>]+>","");
var exports=new Dictionary<string,List<object>>();
foreach(var lang in new[]{"English","French","Chinese"}) {
 exports[lang]=new();string? firstFlavor=null;
 foreach(var fixture in new[]{(id:6056,cost:175,coins:8000,damage:"50/2s"),(id:6057,cost:175,coins:7000,damage:"40/1s")}){
  var entry=create.Invoke(null,new[]{(object)fixture.id,Enum.Parse(language,lang)})!;
  string Get(string field)=>(string)entry.GetType().GetProperty(field)!.GetValue(entry)!;
  var info=Get("Info");var lore=Get("Introduce");var cost=Get("Cost");var name=Get("Name");
  Require(Plain(info).Contains(fixture.damage),"explicit damage and interval");
  Require(!Regex.IsMatch(info,@"native|inherited|unspecified|same as",RegexOptions.IgnoreCase),"no inheritance shortcuts");
  Require(!info.Contains("Toughness"),"no irrelevant shooter Toughness");
  Require(Plain(lore).Length>(lang=="Chinese"?35:85) && Plain(lore).Length<700,"independent developed flavor text");
  Require(firstFlavor!=lore,"distinct plant personalities");firstFlavor=lore;
  Require(!Regex.IsMatch(Plain(cost),@"(?m)^\s*175\s*$"),"bare inherited price removed");
  Require(Plain(cost).Contains(fixture.coins.ToString()),"correct recipe unlock price");
  Require(!Plain(cost).Contains("175"),"fusion-only entry omits inherited Sun value");
  foreach(var s in new[]{info,lore,cost})Require(Regex.Matches(s,"<color[=>]").Count==Regex.Matches(s,"</color>").Count,"balanced Unity colors");
  if(lang=="English"){
   Require(Plain(cost).Contains("Fusion Recipe:")&&Plain(cost).Contains("Unlock Condition:"),"recipe separate from unlock");
   Require(!Plain(cost).Contains("Cost:")&&!Plain(cost).Contains("Recharge:"),"fusion entries do not display packet cost or recharge");
   Require(Plain(info).Contains("85%")&&Plain(info).Contains("15%"),"progress recovery distinguished from remaining cooldown");
   if(fixture.id==6057)Require(Plain(info).Contains("Peanix")&&Plain(info).Contains("Enflamed")&&Plain(info).Contains("50%"),"standalone fire interaction");
  }
  exports[lang].Add(new{seedType=fixture.id,name,introduce=lore,info,cost});
 }
}
var policy=assembly.GetType("PlantsPlus.Core.FinalPeaVisualPolicy");
Require(policy!=null,"scoped projectile visual policy");
var rotate=policy!.GetMethod("AllowsRotation",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static)!;
foreach(int id in new[]{8056,8057,8058,97,18})Require((bool)rotate.Invoke(null,new object[]{id})! == (id!=8056),"only Frost custom projectile suppresses inherited rotation");
var scale=policy.GetMethod("ScaleMultiplier",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static)!;
foreach(int id in new[]{8056,8057,8058,87,107})Require(Math.Abs((float)scale.Invoke(null,new object[]{id})!-(id==8057?1.15f:1f))<0.0001f,"only ordinary Magma projectile enlarged");
if(args.Length>0){Directory.CreateDirectory(args[0]);foreach(var pair in exports)File.WriteAllText(Path.Combine(args[0],pair.Key+".json"),JsonSerializer.Serialize(new{plants=pair.Value},new JsonSerializerOptions{WriteIndented=true,Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping}));}
Console.WriteLine($"PASS: {checks} final pea content/visual policy checks; 2 entries x 3 languages");return 0;
