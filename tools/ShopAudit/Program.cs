using System.Reflection;
var assembly=Assembly.LoadFrom(Path.GetFullPath("src/build/PvZFusionPlus.dll"));
var type=assembly.GetType("PlantsPlus.Core.Shop.ShopSession",true)!;
int checks=0;
void Eq(object actual,object want,string name){checks++;if(!Equals(actual,want))throw new Exception(name+": "+actual+" != "+want);}
object Call(object flow,string method,params object[] args)=>type.GetMethod(method)!.Invoke(flow,args)!;
object Value(object flow,string property)=>type.GetProperty(property)!.GetValue(flow)!;
if(type.GetProperty("PageCount")==null){Console.Error.WriteLine("FAIL: empty catalog is not represented; old fake recipe pages remain");return 1;}
var empty=Activator.CreateInstance(type)!;
Eq(Value(empty,"PageCount"),0,"no fictitious recipe pages");Eq(Call(empty,"Move",1),false,"empty shop cannot NEXT");Eq(Call(empty,"Move",-1),false,"empty shop cannot PREV");
Eq(type.GetProperty("RecipeName")==null,true,"no hardcoded unavailable recipe labels");
var catalog=Activator.CreateInstance(type,new object[]{3})!;
Eq(Call(catalog,"Move",-1),false,"lower bound");Eq(Call(catalog,"Move",1),true,"actual catalog next page");Eq(Value(catalog,"Page"),1,"next page index");Eq(Call(catalog,"Move",1),true,"last actual page");Eq(Call(catalog,"Move",1),false,"upper bound");Eq(Call(catalog,"Move",int.MaxValue),false,"invalid delta ignored");Eq(Call(catalog,"Move",-1),true,"previous actual page");Eq(Call(catalog,"Close"),true,"first close");Eq(Call(catalog,"Close"),false,"double close ignored");Eq(Call(catalog,"Move",-1),false,"closed shop stays closed");
Console.WriteLine($"PASS: {checks} empty/real catalog and close policy checks");return 0;
