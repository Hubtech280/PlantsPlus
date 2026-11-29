using System.Collections;
using System.Reflection;
using System.Runtime.Loader;

// Metadata/target resolution only. No mod initialization, IL2CPP registration,
// native method call or Harmony patch is performed by this audit.
string modPath = Path.GetFullPath(args[0]);
string gamePath = Path.GetFullPath(args[1]);
string[] dirs = { Path.GetDirectoryName(modPath)!, Path.Combine(gamePath, "Mods"),
    Path.Combine(gamePath, "MelonLoader", "net6"),
    Path.Combine(gamePath, "MelonLoader", "Il2CppAssemblies") };
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    foreach (string dir in dirs)
    {
        string path = Path.Combine(dir, name.Name + ".dll");
        if (File.Exists(path)) return context.LoadFromAssemblyPath(path);
    }
    return null;
};
Assembly assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(modPath);
if(args.Length>2&&args[2]=="--hypno-cannon")
{
    var native=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
    if(Enum.IsDefined(native.GetType("Il2Cpp.PlantType",true)!,6062)||Enum.IsDefined(native.GetType("Il2Cpp.BulletType",true)!,8062))throw new Exception("Hypno Cannon ID collision");
    foreach(string bundle in new[]{"hypno_cannob","hypno_cannon_bullet"})
    {
        using var stream=assembly.GetManifestResourceStream("PlantsPlus.Resources.AssetBundles."+bundle)??throw new Exception("Missing cannon bundle");
        using var hash=System.Security.Cryptography.SHA256.Create();
        if(!hash.ComputeHash(stream).SequenceEqual(hash.ComputeHash(File.ReadAllBytes("D:/Cecil-PC/Profil/Desktop/01 - Projets et Mods/PlantsPlusAssetBundles/AssetBundles/"+bundle))))throw new Exception("Stale cannon bundle "+bundle);
    }
    int prepared=0;
    foreach(var type in assembly.GetTypes().Where(t=>t.FullName!.Contains("HypnoCannon")))
        foreach(var method in type.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.DeclaredOnly))
        {
            var il=method.GetMethodBody()?.GetILAsByteArray();if(il==null)continue;
            for(int i=0;i+4<il.Length;i++)if(il[i] is 0x28 or 0x6f or 0x73)
            {
                MethodBase? call;try{call=method.Module.ResolveMethod(BitConverter.ToInt32(il,i+1));}catch(ArgumentException){continue;}
                if(call is MethodInfo generic&&generic.IsGenericMethod&&generic.GetGenericArguments().Any(t=>t.FullName is "Il2Cpp.CobCannon" or "Il2Cpp.Bullet_cannon"))throw new Exception("Fragile generic cannon proxy: "+method.Name);
            }
            System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);prepared++;
        }
    Console.WriteLine("PASS: cannon IDs free, exact two bundles, no native generic registration; "+prepared+" methods prepared. No engine execution.");return;
}
if(args.Length>2&&args[2]=="--royal")
{
    var native=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
    var plantType=native.GetType("Il2Cpp.PlantType",true)!;
    if(Enum.IsDefined(plantType,6061))throw new Exception("Enhance ID collision");
    foreach(var pair in new[]{("HypnoShroom",8),("HypnoEmperor",900),("HypnoQueen",917),("GoldHypnoShroom",1450),("Marigold",31)})
        if(Convert.ToInt32(Enum.Parse(plantType,pair.Item1))!=pair.Item2)throw new Exception("Native royal recipe identity changed: "+pair.Item1);
    foreach(string bundle in new[]{"enhance_shroom","empress_shroom_rework"})
    {
        using var stream=assembly.GetManifestResourceStream("PlantsPlus.Resources.AssetBundles."+bundle)??throw new Exception("Missing royal bundle "+bundle);
        using var hash=System.Security.Cryptography.SHA256.Create();
        if(Convert.ToHexString(hash.ComputeHash(stream))!=Convert.ToHexString(hash.ComputeHash(File.ReadAllBytes("D:/Cecil-PC/Profil/Desktop/01 - Projets et Mods/PlantsPlusAssetBundles/AssetBundles/"+bundle))))throw new Exception("Stale royal bundle "+bundle);
    }
    int prepared=0;
    foreach(var type in assembly.GetTypes().Where(t=>t.FullName!.Contains("RoyalHypno")||t.FullName!.Contains("NativeEmpress")))
        foreach(var method in type.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.DeclaredOnly))
        {
            var il=method.GetMethodBody()?.GetILAsByteArray();if(il==null)continue;
            for(int i=0;i+4<il.Length;i++)if(il[i] is 0x28 or 0x6f or 0x73)
            {
                MethodBase? call;try{call=method.Module.ResolveMethod(BitConverter.ToInt32(il,i+1));}catch(ArgumentException){continue;}
                if(call?.DeclaringType?.FullName=="Il2Cpp.HypnoEmperor")throw new Exception("Royal startup still initializes fragile generated HypnoEmperor proxy: "+method.Name);
            }
            System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);prepared++;
        }
    Console.WriteLine("PASS: Enhance ID free, native recipe identities, both exact bundles, no fragile Emperor proxy; "+prepared+" helper methods prepared. No engine execution.");return;
}
if(args.Length>2&&args[2]=="--rain-startup")
{
    var startup=assembly.GetType("PlantsPlus.Core.RainShroomBootstrap",true)!.GetMethod("OnStart",BindingFlags.Static|BindingFlags.NonPublic)!;
    var il=startup.GetMethodBody()!.GetILAsByteArray()!;
    for(int i=0;i+4<il.Length;i++)if(il[i] is 0x28 or 0x6f)
    {
        MethodBase? call;try{call=startup.Module.ResolveMethod(BitConverter.ToInt32(il,i+1));}catch(ArgumentException){continue;}
        if(call is MethodInfo generic&&generic.Name=="RegisterCustomPlant"&&generic.IsGenericMethod&&generic.GetGenericArguments().Any(t=>t.Namespace=="Il2Cpp"))
            throw new Exception("Rain startup still closes generic registration over native WaterAloes");
    }
    var configure=assembly.GetType("PlantsPlus.Core.RainShroomBootstrap",true)!.GetMethod("Configure",BindingFlags.Static|BindingFlags.NonPublic)!;
    il=configure.GetMethodBody()!.GetILAsByteArray()!;
    for(int i=0;i+4<il.Length;i++)if(il[i] is 0x28 or 0x6f)
    {
        MethodBase? call;try{call=configure.Module.ResolveMethod(BitConverter.ToInt32(il,i+1));}catch(ArgumentException){continue;}
        if(call is MethodInfo generic&&generic.IsGenericMethod&&generic.GetGenericArguments().Any(t=>t.FullName=="Il2Cpp.WaterAloes"))
            throw new Exception("Rain Configure still closes a generic component lookup over WaterAloes");
    }
    Console.WriteLine("PASS: Rain startup avoids native generic registration; behavior remains native WaterAloes. No engine execution.");return;
}
if(args.Length>2&&(args[2]=="--chrono"||args[2]=="--chrono-pair"))
{
    if(args[2]=="--chrono-pair")
    {
        var shadow=assembly.GetType("PlantsPlus.Plants.ShadowFruit");
        if(shadow==null)throw new Exception("Shadow Fruit is still a visual-only object instead of a registered plant");
        if((int)shadow.GetField("ID")!.GetRawConstantValue()! !=6060)throw new Exception("Shadow Fruit identity mismatch");
        foreach(string name in new[]{"PlantsPlus.Plants.ChronoFruit","PlantsPlus.Plants.ShadowFruit"})
            if(assembly.GetType(name,true)!.GetMethod("AnimShoot")==null)throw new Exception("Authored animation receiver missing: "+name);
        var input=assembly.GetType("PlantsPlus.Core.ChronoFruitBootstrap+DroppedDevice",true)!;
        if(!input.GetCustomAttributesData().Any(a=>a.AttributeType.FullName=="HarmonyLib.HarmonyPatch"))throw new Exception("Dropped item route not installed");
    }
    var native=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
    if(Enum.IsDefined(native.GetType("Il2Cpp.PlantType",true)!,6059)||Enum.IsDefined(native.GetType("Il2Cpp.PlantType",true)!,6060)||Enum.IsDefined(native.GetType("Il2Cpp.BulletType",true)!,8059))throw new Exception("Chrono ID collision");
    var bridge=assembly.GetType("PlantsPlus.Plants.NativeChronoshift",true)!;
    string field=(string)bridge.GetField("Field",BindingFlags.NonPublic|BindingFlags.Static)!.GetRawConstantValue()!;
    var zombie=native.GetType("Il2Cpp.Zombie",true)!;
    if(zombie.GetField(field,BindingFlags.NonPublic|BindingFlags.Static)?.FieldType!=typeof(IntPtr))throw new Exception("Chronoshift pointer field mismatch");
    var effect=zombie.GetMethod("SetPortaled",new[]{typeof(float)})!;
    if(!effect.IsVirtual||effect.ReturnType!=typeof(void)||(float)effect.GetParameters()[0].DefaultValue! !=1.5f)throw new Exception("Chronoshift native signature/default changed");
    var plant=native.GetType("Il2Cpp.Plant",true)!;
    var magnet=native.GetType("Il2Cpp.MagnetSystem",true)!;
    if(magnet.GetMethod("GetPlants",new[]{plant})==null)throw new Exception("Magnetic network lookup absent");
    var star=native.GetType("Il2Cpp.StarfruitMagnet",true)!;
    var setter=star.GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly).Single(m=>m.Name=="SetBullet");
    if(!setter.IsVirtual)throw new Exception("Magnetic star setter not virtual");
    var selection=assembly.GetType("PlantsPlus.Core.ChronoFruitBootstrap+SelectShadow",true)!;
    var clickPatch=selection.GetCustomAttributesData().Single(a=>a.AttributeType.FullName=="HarmonyLib.HarmonyPatch");
    if(((Type)clickPatch.ConstructorArguments[0].Value!).FullName!="Il2Cpp.Mouse"||
       (string)clickPatch.ConstructorArguments[1].Value! !="LeftClickWithNothing")
        throw new Exception("Chrono click still detours the shared Plant.OnClicked stub");
    foreach(string bundle in new[]{"chrono_fruit","chrono_fruit_bullet"})
    {
        using var stream=assembly.GetManifestResourceStream("PlantsPlus.Resources.AssetBundles."+bundle)??throw new Exception("Missing Chrono bundle "+bundle);
        using var hash=System.Security.Cryptography.SHA256.Create();
        if(Convert.ToHexString(hash.ComputeHash(stream))!=Convert.ToHexString(hash.ComputeHash(File.ReadAllBytes("D:/Cecil-PC/Profil/Desktop/01 - Projets et Mods/PlantsPlusAssetBundles/AssetBundles/"+bundle))))throw new Exception("Stale Chrono bundle "+bundle);
    }
    int prepared=0;
    foreach(var type in assembly.GetTypes().Where(t=>t.FullName!.Contains("ChronoFruit")||t.FullName!.Contains("NativeChrono")||t.FullName!.Contains("ShadowFruit")))
    {
        if(type.BaseType?.FullName=="UnityEngine.MonoBehaviour"&&type.GetFields(BindingFlags.DeclaredOnly|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Length!=0)throw new Exception("Injected Chrono relay owns managed state");
        foreach(var method in type.GetMethods(BindingFlags.DeclaredOnly|BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic))
            if(!method.ContainsGenericParameters&&method.GetMethodBody()!=null){System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);prepared++;}
    }
    Console.WriteLine($"PASS: {prepared} Chrono method bodies prepared; native IDs free, both exact supplied bundles, virtual star setter, network API and Chronoshift signature verified. No engine execution.");return;
}
if(args.Length>2&&args[2]=="--turnabout")
{
    var native=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
    if(Enum.IsDefined(native.GetType("Il2Cpp.PlantType",true)!,6058))throw new Exception("Turnabout ID collision");
    var bridge=assembly.GetType("PlantsPlus.Plants.NativeTurnaboutHypnosis",true)!;
    string field=(string)bridge.GetField("Field",BindingFlags.NonPublic|BindingFlags.Static)!.GetRawConstantValue()!;
    var zombie=native.GetType("Il2Cpp.Zombie",true)!;
    if(zombie.GetField(field,BindingFlags.NonPublic|BindingFlags.Static)?.FieldType!=typeof(IntPtr))throw new Exception("Native hypnosis pointer field mismatch");
    var method=zombie.GetMethod("SetMindControl",new[]{typeof(int)})!;
    if(!method.IsVirtual||method.ReturnType!=typeof(void)||(int)method.GetParameters()[0].DefaultValue! !=0)throw new Exception("Native hypnosis signature/default changed");
    using var bundle=assembly.GetManifestResourceStream("PlantsPlus.Resources.AssetBundles.turnabout_shroom")??throw new Exception("Turnabout bundle missing");
    using var hash=System.Security.Cryptography.SHA256.Create();
    if(Convert.ToHexString(hash.ComputeHash(bundle))!="2EF6B7D10142833FE4F948388F0DC72C02206AC3E0574615BED002E5AF021765")throw new Exception("Stale Turnabout bundle");
    var roof=assembly.GetType("PlantsPlus.Core.NightRoofSupportedFusion",true)!.GetMethod("Result",BindingFlags.Static|BindingFlags.NonPublic)!;
    int hypno=(int)Enum.Parse(native.GetType("Il2Cpp.PlantType",true)!,"HypnoShroom");
    foreach(var pair in new[]{(6035,hypno),(hypno,6035)})
        if((int)roof.Invoke(null,new object[]{pair.Item1,pair.Item2})! !=6058)throw new Exception("Turnabout roof fusion order missing");
    foreach(string name in new[]{"PlantsPlus.Core.TurnaboutBootstrap","PlantsPlus.Core.TurnaboutRuntime","PlantsPlus.Plants.NativeTurnaboutHypnosis"})
        foreach(var helper in assembly.GetType(name,true)!.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.DeclaredOnly))
            if(helper.GetMethodBody()!=null)System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(helper.MethodHandle);
    Console.WriteLine("PASS: Turnabout ID free, exact supplied bundle, both roof fusion orders, native virtual hypnosis/default verified and helpers prepared. No native execution.");return;
}
if(args.Length>2&&args[2]=="--four-startup")
{
    var registrar=assembly.GetType("PlantsPlus.Core.V14FourPlants",true)!;
    var method=registrar.GetMethod("OnStart",BindingFlags.Static|BindingFlags.NonPublic)!;
    var bytes=method.GetMethodBody()!.GetILAsByteArray()!;
    int registrations=0;
    for(int i=0;i+4<bytes.Length;i++)if(bytes[i] is 0x28 or 0x6f)
    {
        MethodBase? call;try{call=method.Module.ResolveMethod(BitConverter.ToInt32(bytes,i+1));}catch(ArgumentException){continue;}
        if(call is not MethodInfo generic||!generic.IsGenericMethod)continue;
        if(generic.GetGenericArguments().Any(t=>t.IsClass&&t.Namespace=="Il2Cpp"))
            throw new Exception("Four-plant startup still compiles a closed generic native plant proxy: "+generic);
        if(generic.Name=="Register")registrations++;
    }
    if(registrations!=4)throw new Exception("Expected all four companion registrations, got "+registrations);
    Console.WriteLine("PASS: four companion registrations retained; startup no longer closes generic methods over native plant proxies. No engine execution.");return;
}
if(args.Length>2&&args[2]=="--bamboo-startup")
{
    var registrar=assembly.GetType("PlantsPlus.Core.PlantRegister",true)!;
    foreach(string name in new[]{"RegisterBambNut","RegisterBamboom"})
    {
        var method=registrar.GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic)!;
        var bytes=method.GetMethodBody()!.GetILAsByteArray()!;
        for(int i=0;i+4<bytes.Length;i++)if(bytes[i] is 0x28 or 0x6f)
        {
            MethodBase? call;try{call=method.Module.ResolveMethod(BitConverter.ToInt32(bytes,i+1));}catch(ArgumentException){continue;}
            if(call is MethodInfo generic&&generic.IsGenericMethod&&generic.GetGenericArguments().Any(t=>t.FullName=="Il2Cpp.Bamboo"))
                throw new Exception(name+" still compiles the native Bamboo generic registration that crashed the real CLR");
        }
    }
    Console.WriteLine("PASS: both Bamboo registrations avoid the crashing closed generic startup call. Native registration still requires engine verification.");return;
}
if(args.Length>2&&args[2]=="--mini-template")
{
    var work=assembly.GetType("PlantsPlus.Plants.MiniSquashWork",true)!;
    foreach(string name in new[]{"Template","Initialize"})
    {
        var method=work.GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic)!;
        var il=method.GetMethodBody()!.GetILAsByteArray()!;
        for(int i=0;i+4<il.Length;i++)if(il[i] is 0x28 or 0x6f)
        {
            MethodBase? call;try{call=method.Module.ResolveMethod(BitConverter.ToInt32(il,i+1));}catch(ArgumentException){continue;}
            if(call is MethodInfo m&&m.Name=="GetComponent"&&m.IsGenericMethod)
                throw new Exception(name+" still compiles generated generic native component lookup: "+m);
        }
    }
    var native=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
    var pumpkin=native.GetType("Il2Cpp.SquashPumpkin",true)!;
    if(pumpkin.GetProperty("squashPrefab_nuclear")?.PropertyType.FullName!="UnityEngine.GameObject")throw new Exception("Native nuclear prefab field changed");
    var mini=native.GetType("Il2Cpp.LittleSquash",true)!;
    foreach(var field in new[]{("theRow","System.Int32"),("theDamage","System.Int32"),("thePlantType","Il2Cpp.PlantType"),("board","Il2Cpp.Board"),("maxCrashCount","System.Int32")})
        if(mini.GetProperty(field.Item1)?.PropertyType.FullName!=field.Item2)throw new Exception("Native mini field mismatch: "+field.Item1);
    Console.WriteLine("PASS: reported template/initialization boundaries avoid generated generic component lookups; prefab and five native fields match installed metadata. No engine execution.");return;
}
if(args.Length>2 && args[2]=="--final-pea-recursion")
{
    var recursionPlans=(IEnumerable)assembly.GetType("PlantsPlus.Core.MetadataPatchBootstrap",true)!
        .GetMethod("ReadPlan",BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,new object[]{assembly})!;
    bool ownsShot=false;
    foreach(object plan in recursionPlans)
    {
        var pt=plan.GetType();string source=(string)pt.GetProperty("Source")!.GetValue(plan)!;
        if(!source.StartsWith("PlantsPlus.Core.FinalPeas+"))continue;
        var target=(MethodInfo)pt.GetProperty("Target")!.GetValue(plan)!;
        if(target.DeclaringType?.FullName=="Il2Cpp.Shooter" && target.Name=="GetBulletType")
            throw new Exception("Final peas still detour the shared virtual GetBulletType stub: original virtual dispatch can re-enter the detour indefinitely");
        if(target.DeclaringType?.FullName=="Il2Cpp.Shooter" && target.Name=="Shoot1")
        {
            var prefix=pt.GetProperty("Prefix")!.GetValue(plan);
            ownsShot=prefix!=null;
        }
    }
    if(!ownsShot)throw new Exception("Final peas must intercept their own shot before virtual GetBulletType dispatch");
    Console.WriteLine("PASS: final pea patch plan avoids shared GetBulletType detour and intercepts emission before native virtual dispatch. No engine execution.");return;
}
if(args.Length>2 && args[2]=="--final-peas")
{
    int prepared=0;
    foreach(var type in assembly.GetTypes().Where(t=>t.FullName!.StartsWith("PlantsPlus.Core.FinalPea")||t.Namespace=="PlantsPlus.Core.Shop"||t.FullName.StartsWith("PlantsPlus.Core.Shop.RecipeShop+")))
        foreach(var method in type.GetMethods(BindingFlags.DeclaredOnly|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static))
            if(!method.ContainsGenericParameters && method.GetMethodBody()!=null)
            {System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);prepared++;}
    var native=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
    foreach(int id in new[]{6056,6057})if(Enum.IsDefined(native.GetType("Il2Cpp.PlantType",true)!,id))throw new Exception("Plant ID collision");
    foreach(int id in new[]{8056,8057,8058})if(Enum.IsDefined(native.GetType("Il2Cpp.BulletType",true)!,id))throw new Exception("Bullet ID collision");
    foreach(string bundle in new[]{"frost_pea","frost_pea_bullet","magma_pea","magma_pea_bullet"})
    {
        using var stream=assembly.GetManifestResourceStream("PlantsPlus.Resources.AssetBundles."+bundle)??throw new Exception("Bundle missing "+bundle);
        using var hash=System.Security.Cryptography.SHA256.Create();
        string embedded=Convert.ToHexString(hash.ComputeHash(stream));
        string original=Convert.ToHexString(hash.ComputeHash(File.ReadAllBytes("D:/Cecil-PC/Profil/Desktop/01 - Projets et Mods/PlantsPlusAssetBundles/AssetBundles/"+bundle)));
        if(embedded!=original)throw new Exception("Stale bundle "+bundle);
    }
    Console.WriteLine($"PASS: {prepared} final peas/shop method bodies prepared; free native IDs and four exact supplied bundles. No game execution.");return;
}
if(args.Length>2 && args[2]=="--shop")
{
    int prepared=0;
    foreach(var type in assembly.GetTypes().Where(t=>t.Namespace=="PlantsPlus.Core.Shop"))
        foreach(var method in type.GetMethods(BindingFlags.DeclaredOnly|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static))
            if(!method.ContainsGenericParameters && method.GetMethodBody()!=null)
            {System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);prepared++;}
    if(prepared<15)throw new Exception("Shop runtime integration missing");
    using var bundle=assembly.GetManifestResourceStream("PlantsPlus.Resources.AssetBundles.dave_shop_menu")??throw new Exception("User shop bundle missing");
    using var hash=System.Security.Cryptography.SHA256.Create();
    string digest=Convert.ToHexString(hash.ComputeHash(bundle));
    if(digest!="A2CC0118AE6F1C752DBE14D7EEB9C1BF64DB94FF4EF8660974CD0B03F78C0FF2")throw new Exception("Packaged shop differs from author's supplied bundle");
    using var zipper=assembly.GetManifestResourceStream("PlantsPlus.Resources.UI.shop_zipper.png")??throw new Exception("Authored shop zipper missing");
    string zipperHash=Convert.ToHexString(hash.ComputeHash(zipper));
    if(zipperHash!="1597213A93863B1A09D2316283807B2E4A00E1CD43A6424699878DB12076C864")throw new Exception("Packaged zipper differs from author's supplied PNG");
    Console.WriteLine($"PASS: {prepared} shop methods JIT-compiled; exact author bundle and zipper PNG embedded. No engine/menu execution.");
    return;
}
if(args.Length>2 && args[2]=="--reward")
{
    var flow=assembly.GetType("PlantsPlus.Core.Adventure.AdventureSeedReward",true)!;
    List<MethodBase> Calls(MethodInfo method)
    {
        var found=new List<MethodBase>();var bytes=method.GetMethodBody()!.GetILAsByteArray()!;
        for(int i=0;i+4<bytes.Length;i++)if(bytes[i] is 0x28 or 0x6f or 0x73)
        {try{var call=method.Module.ResolveMethod(BitConverter.ToInt32(bytes,i+1));if(call!=null)found.Add(call);}catch(ArgumentException){}}
        return found;
    }
    var pickup=Calls(flow.GetMethod("Pickup",BindingFlags.NonPublic|BindingFlags.Static)!);
    if(pickup.Any(m=>m.DeclaringType?.Name=="PlantRewardPage"))throw new Exception("Pickup still opens the presentation before native animation");
    var transition=Calls(flow.GetMethod("PresentationAfterNativePickup",BindingFlags.NonPublic|BindingFlags.Static)!);
    if(!transition.Any(m=>m.Name=="Show"&&m.DeclaringType?.Name=="PlantRewardPage"))throw new Exception("Native GoBack boundary does not open the presentation");
    var resume=Calls(flow.GetMethod("Continue",BindingFlags.NonPublic|BindingFlags.Static)!);
    if(resume.Any(m=>m.Name=="Clicked"&&m.DeclaringType?.Name=="PrizeMgr")||!resume.Any(m=>m.Name=="GoBack"&&m.DeclaringType?.Name=="PrizeMgr"))throw new Exception("Continue repeats the native pickup instead of resuming completion");
    Console.WriteLine("PASS: presentation is deferred to native GoBack; Continue calls GoBack, never Clicked. Native animation/audio not executed.");
    var pageType=assembly.GetType("PlantsPlus.Core.Adventure.PlantRewardPage",true)!;
    var visualBuilder=pageType.GetMethod("BuildVisualTree",BindingFlags.Static|BindingFlags.NonPublic)
        ??throw new Exception("FAIL: reward preview has no visual-only animated model builder");
    int visualComponents=0;
    foreach(var method in new[]{visualBuilder,pageType.GetMethod("MakePreview",BindingFlags.NonPublic|BindingFlags.Instance)!})
    {
        var il=method.GetMethodBody()!.GetILAsByteArray()!;
        for(int i=0;i+4<il.Length;i++)if(il[i] is 0x28 or 0x6f or 0x73)
        {
            MethodBase? called;try{called=method.Module.ResolveMethod(BitConverter.ToInt32(il,i+1));}catch(ArgumentException){continue;}
            if(called?.DeclaringType?.FullName=="UnityEngine.Object" && called.Name=="Instantiate")
                throw new Exception("Preview must not instantiate a native combat prefab (Awake side effects)");
            if(method==visualBuilder && called is MethodInfo add && add.Name=="AddComponent" && add.IsGenericMethod)
            {
                var component=add.GetGenericArguments().Single().FullName;
                if(component!="UnityEngine.SpriteRenderer" && component!="UnityEngine.Animator")
                    throw new Exception("Preview visual tree copies a gameplay component: "+component);
                visualComponents++;
            }
        }
    }
    if(visualComponents!=2)throw new Exception("Animated visual tree must include only SpriteRenderer and Animator");
    int prepared=0;
    foreach(var type in assembly.GetTypes().Where(t=>t.Namespace=="PlantsPlus.Core.Adventure"))
        foreach(var method in type.GetMethods(BindingFlags.DeclaredOnly|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static))
            if(!method.ContainsGenericParameters && method.GetMethodBody()!=null)
            {
                System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);
                prepared++;
            }
    if(prepared<15)throw new Exception("Plant reward runtime integration missing");
    using var art=assembly.GetManifestResourceStream("PlantsPlus.Resources.UI.award_screen_back.png")??throw new Exception("Original reward art missing");
    using var hash=System.Security.Cryptography.SHA256.Create();
    string digest=Convert.ToHexString(hash.ComputeHash(art));
    Console.WriteLine($"PASS: {prepared} reward methods JIT-compiled; original background embedded SHA256={digest}. No engine/UI execution.");
    return;
}
if(args.Length>2&&args[2]=="--rain")
{
    var rain=assembly.GetType("PlantsPlus.Plants.RainShroom",false)??throw new Exception("Rain-shroom is not registered yet");
    if((int)rain.GetField("ID")!.GetRawConstantValue()! !=6055)throw new Exception("Rain ID changed");
    var native=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
    if(Enum.IsDefined(native.GetType("Il2Cpp.PlantType",true)!,6055))throw new Exception("Rain native ID collision");
    foreach(var pair in new[]{("rain_shroom","B67ABE306F5A74D7CD6CED253D9A59BF389B58117CC81377D5645C4FD1DE9C1D"),("football_zombillager","87322B3B6AD62AA45D994ED9AEF10E4A06BEA6DB6750DED9FE3538CF265FE25C")})
    {
        using var stream=assembly.GetManifestResourceStream("PlantsPlus.Resources.AssetBundles."+pair.Item1);
        using var hash=System.Security.Cryptography.SHA256.Create();
        if(stream==null||Convert.ToHexString(hash.ComputeHash(stream))!=pair.Item2)throw new Exception("Updated bundle missing or stale: "+pair.Item1);
    }
    var rainBootstrap=assembly.GetType("PlantsPlus.Core.RainShroomBootstrap",true)!;bool parent=false;
    foreach(var m in rainBootstrap.GetMethods(BindingFlags.Static|BindingFlags.NonPublic))
    {
        var il=m.GetMethodBody()!.GetILAsByteArray()!;
        for(int i=0;i+4<il.Length;i++)if(il[i] is 0x28 or 0x6f)
        {
            MethodBase? call;try{call=m.Module.ResolveMethod(BitConverter.ToInt32(il,i+1));}catch(ArgumentException){continue;}
            if(call is MethodInfo generic&&generic.Name=="RegisterCustomPlant"&&generic.IsGenericMethod){var types=generic.GetGenericArguments();parent=types.Length==2&&types[0].FullName=="Il2Cpp.WaterAloes"&&types[1]==rain;}
        }
    }
    if(!parent)throw new Exception("Rain must keep native WaterAloes bullet/charge behavior");
    Console.WriteLine("PASS: Rain ID free, native WaterAloes parent, both updated embedded bundles. Native shooting still requires gameplay verification.");return;
}
if(args.Length>3&&args[2]=="--native-rva")
{
    var native=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
    var wanted=new Dictionary<int,string>();
    foreach(var name in args.Skip(3))
    {
        int dot=name.LastIndexOf('.');var type=native.GetType("Il2Cpp."+name[..dot],true)!;
        foreach(var method in type.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly).Where(m=>m.Name==name[(dot+1)..]))wanted[method.MetadataToken]=name;
    }
    using var db=new BinaryReader(File.OpenRead(Path.Combine(dirs[3],"MethodAddressToToken.db")));
    if(db.ReadInt32()!=1297370453||db.ReadInt32()!=1)throw new Exception("Unsupported method map");
    int assemblies=db.ReadInt32(),methods=db.ReadInt32(),offset=db.ReadInt32();var names=new List<string>();
    for(int i=0;i<assemblies;i++)names.Add(db.ReadString());
    db.BaseStream.Position=offset;var addresses=new long[methods];for(int i=0;i<methods;i++)addresses[i]=db.ReadInt64();
    var matches=new List<(long,string)>();
    for(int i=0;i<methods;i++){int token=db.ReadInt32(),index=db.ReadInt32();if(names[index].StartsWith("Assembly-CSharp")&&wanted.TryGetValue(token,out var name))matches.Add((addresses[i],name));}
    var iced=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[2],"Iced.dll"));
    using var file=File.OpenRead(Path.Combine(gamePath,"GameAssembly.dll"));using var pe=new System.Reflection.PortableExecutable.PEReader(file,System.Reflection.PortableExecutable.PEStreamOptions.LeaveOpen);
    foreach(var (rva,name) in matches)
    {
        Console.WriteLine($"{name}: RVA 0x{rva:X}");
        var section=pe.PEHeaders.SectionHeaders.First(s=>rva>=s.VirtualAddress&&rva<s.VirtualAddress+Math.Max(s.VirtualSize,s.SizeOfRawData));
        file.Position=rva-section.VirtualAddress+section.PointerToRawData;var bytes=new byte[256];int read=0;while(read<bytes.Length){int got=file.Read(bytes,read,bytes.Length-read);if(got==0)throw new EndOfStreamException();read+=got;}
        var reader=Activator.CreateInstance(iced.GetType("Iced.Intel.ByteArrayCodeReader",true)!,new object[]{bytes})!;
        var decoderType=iced.GetType("Iced.Intel.Decoder",true)!;
        var create=decoderType.GetMethods().Single(m=>m.Name=="Create"&&m.GetParameters().Length==3&&m.GetParameters()[0].ParameterType==typeof(int)&&m.GetParameters()[1].ParameterType.Name=="CodeReader");
        var decoder=create.Invoke(null,new[]{(object)64,reader,Enum.ToObject(create.GetParameters()[2].ParameterType,0)})!;
        decoderType.GetProperty("IP")!.SetValue(decoder,(ulong)rva);
        var decode=decoderType.GetMethod("Decode",Type.EmptyTypes)!;
        for(int i=0;i<55;i++){var instruction=decode.Invoke(decoder,null)!;string line=instruction.ToString()!;Console.WriteLine("  "+line);if(i>20&&line=="int 3")break;}
    }
    return;
}
if(args.Length>2&&args[2]=="--zombillager-native-type")
{
    var owner=assembly.GetType("PlantsPlus.Zombies.FootballZombillagerBootstrap",true)!;bool lookup=false,convert=false;
    foreach(var method in owner.GetMethods(BindingFlags.Static|BindingFlags.NonPublic))
    {
        var body=method.GetMethodBody()!.GetILAsByteArray()!;
        for(int i=0;i+4<body.Length;i++)if(body[i] is 0x28 or 0x6f or 0x73)
        {
            MethodBase? called;try{called=method.Module.ResolveMethod(BitConverter.ToInt32(body,i+1));}catch(ArgumentException){continue;}
            if(called is MethodInfo generic&&generic.IsGenericMethod&&generic.GetGenericArguments().Any(t=>t.FullName=="Il2Cpp.BlackFootballZombie"))throw new Exception("Startup/GameInit still resolves the crashing managed BlackFootballZombie proxy: "+method.Name+" -> "+generic.Name);
            if(called?.DeclaringType?.FullName=="Il2CppInterop.Runtime.IL2CPP"&&called.Name=="GetIl2CppClass")lookup=true;
            if(called?.DeclaringType?.FullName=="Il2CppInterop.Runtime.Il2CppType"&&called.Name=="TypeFromPointer")convert=true;
        }
    }
    if(!lookup||!convert)throw new Exception("Expected native metadata lookup and non-generic native type conversion");
    if((string)owner.GetField("NativeClassName",BindingFlags.NonPublic|BindingFlags.Static)!.GetRawConstantValue()! !="BlackFootballZombie")throw new Exception("Native parent changed");
    Console.WriteLine("PASS: native BlackFootballZombie resolved by native metadata; managed proxy not used at startup or GameInit.");
    return;
}
if(args.Length>2&&args[2]=="--zombillager-native-add")
{
    var owner=assembly.GetType("PlantsPlus.Zombies.FootballZombillagerBootstrap",true)!;
    var add=owner.GetMethod("AddNative",BindingFlags.Static|BindingFlags.NonPublic)!;
    var body=add.GetMethodBody()!.GetILAsByteArray()!;int steps=0;
    for(int i=0;i+4<body.Length;i++)if(body[i] is 0x28 or 0x6f or 0x73)
    {
        MethodBase? called;try{called=add.Module.ResolveMethod(BitConverter.ToInt32(body,i+1));}catch(ArgumentException){continue;}
        if(called is MethodInfo method&&method.IsGenericMethod||called?.Name=="AddComponent"||called is ConstructorInfo)throw new Exception("Native-add frame still compiles unresolved operations together: "+called);
        if(called?.DeclaringType==owner&&called.Name!="Trace")
        {
            if((called.GetMethodImplementationFlags()&MethodImplAttributes.NoInlining)==0)throw new Exception("Native-add substep can inline before its marker");
            steps++;
        }
    }
    if(steps!=3)throw new Exception("Expected three isolated native-add operations");
    Console.WriteLine("PASS: native type resolution, component attachment and identity assignment separately compiled. Diagnostic boundary only.");
    return;
}
if(args.Length>2 && args[2]=="--zombillager-registration")
{
    var owner=assembly.GetType("PlantsPlus.Zombies.FootballZombillagerBootstrap",true)!;
    var register=owner.GetMethod("RegisterPrefab",BindingFlags.NonPublic|BindingFlags.Static)!;
    var bytes=register.GetMethodBody()!.GetILAsByteArray()!;int isolated=0;
    for(int i=0;i+4<bytes.Length;i++)if(bytes[i] is 0x28 or 0x6f or 0x73)
    {
        MethodBase? called;try{called=register.Module.ResolveMethod(BitConverter.ToInt32(bytes,i+1));}catch(ArgumentException){continue;}
        if(called?.DeclaringType?.FullName=="Il2Cpp.ZombieDataManager+ZombieData")throw new Exception("Registration still directly compiles the native ZombieData constructor/setters implicated in phase 6");
        if(called?.Name=="RegisterCustomZombie")throw new Exception("Registration still calls the shared generic zombie adapter that fails in alpha.33 and alpha.34");
        if(called?.DeclaringType==owner&&called.Name!="Trace")
        {
            if((called.GetMethodImplementationFlags()&MethodImplAttributes.NoInlining)==0)throw new Exception("Inner native registration step is not isolated: "+called.Name);
            isolated++;
        }
    }
    if(isolated<4)throw new Exception("Native registration must separately isolate native component, companion, stats allocation and publication");
    Console.WriteLine("PASS: generic zombie adapter bypassed; native component, companion, data and publication isolated. Compatibility boundary only, not native startup proof.");
    return;
}
if(args.Length>2 && args[2]=="--zombillager-startup")
{
    var startupOwner=assembly.GetType("PlantsPlus.Zombies.FootballZombillagerBootstrap",true)!;
    var entry=startupOwner.GetMethod("OnStart",BindingFlags.NonPublic|BindingFlags.Static)!;
    var bytes=entry.GetMethodBody()!.GetILAsByteArray()!;int boundaries=0;
    for(int i=0;i+4<bytes.Length;i++)if(bytes[i] is 0x28 or 0x6f or 0x73)
    {
        MethodBase? called;try{called=entry.Module.ResolveMethod(BitConverter.ToInt32(bytes,i+1));}catch(ArgumentException){continue;}
        if(called is MethodInfo generic&&generic.IsGenericMethod)throw new Exception("Startup entry still eagerly compiles generic native adapters: "+generic);
        if(called?.DeclaringType==startupOwner&&called.Name!="Trace")
        {
            if((called.GetMethodImplementationFlags()&MethodImplAttributes.NoInlining)==0)throw new Exception("Startup native phase can be inlined before its diagnostic marker: "+called.Name);
            boundaries++;
        }
        if(called?.DeclaringType?.FullName=="Il2Cpp.ZombieDataManager+ZombieData")throw new Exception("Startup entry still constructs native data before a traced boundary");
    }
    if(boundaries<3)throw new Exception("Startup does not isolate native registration phases");
    Console.WriteLine($"PASS: startup entry isolates {boundaries} non-inline phases; no direct generic native adapters or native data construction. Boundary check only, not a crash reproduction.");
    return;
}
if(args.Length>2 && args[2]=="--zombillager")
{
    var native=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
    if(Enum.IsDefined(native.GetType("Il2Cpp.ZombieType",true)!,7000))throw new Exception("Zombillager ID collision");
    var companion=assembly.GetType("PlantsPlus.Zombies.FootballZombillager",true)!;
    if((int)companion.GetField("ID")!.GetRawConstantValue()! !=7000 || companion.BaseType!.FullName!="UnityEngine.MonoBehaviour")throw new Exception("Native zombie must use a MonoBehaviour companion");
    if(companion.GetFields(BindingFlags.DeclaredOnly|BindingFlags.NonPublic|BindingFlags.Instance).Length!=0)throw new Exception("Zombie companion must not own managed combat state");
    using(var stream=assembly.GetManifestResourceStream("PlantsPlus.Resources.AssetBundles.football_zombillager"))
    using(var sha=System.Security.Cryptography.SHA256.Create())
        if(stream==null||Convert.ToHexString(sha.ComputeHash(stream))!="87322B3B6AD62AA45D994ED9AEF10E4A06BEA6DB6750DED9FE3538CF265FE25C")throw new Exception("Zombillager source bundle mismatch");
    var expected=new Dictionary<string,(string,string)>{
        ["FootballZombillagerBootstrap+Stats"]=("ZombieDataManager","LoadData"),
        ["FootballZombillagerRuntime+Ancestry"]=("MixData","InitMixData"),
        ["FootballZombillagerRuntime+Speed"]=("Zombie","UpdateSpeed"),
        ["FootballZombillagerRuntime+Bite"]=("Zombie","AttackPlant"),
        ["FootballZombillagerRuntime+FriendlyBite"]=("Zombie","AttackZombie"),
        ["FootballZombillagerAlmanac+Loaded"]=("AlmanacDataLoader","LoadZombieData"),
        ["FootballZombillagerAlmanac+Visible"]=("AlmanacZombieWindow","UpdateText")};
    var zombiePlans=(IEnumerable)assembly.GetType("PlantsPlus.Core.MetadataPatchBootstrap",true)!.GetMethod("ReadPlan",BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,new object[]{assembly})!;
    var defer=assembly.GetType("PlantsPlus.Plants.V14FourPlantRules",true)!.GetMethod("DeferUntilRegistered",BindingFlags.Static|BindingFlags.NonPublic)!;
    foreach(object plan in zombiePlans)
    {
        string source=(string)plan.GetType().GetProperty("Source")!.GetValue(plan)!;
        if(!source.StartsWith("PlantsPlus.Zombies.FootballZombillager"))continue;
        var target=(MethodInfo)plan.GetType().GetProperty("Target")!.GetValue(plan)!;
        string name=source.Replace("PlantsPlus.Zombies.","");
        if(!expected.Remove(name,out var route)||target.Name!=route.Item2||target.DeclaringType!.Name!=route.Item1)throw new Exception("Unexpected zombie target "+source);
        if(!(bool)defer.Invoke(null,new object[]{source})!)throw new Exception("Zombie patches must follow registration");
        if(name.EndsWith("+Bite")||name.EndsWith("+FriendlyBite"))if(plan.GetType().GetProperty("Finalizer")!.GetValue(plan)==null)throw new Exception("Bite scope needs exception cleanup");
    }
    if(expected.Count!=0)throw new Exception("Missing zombie targets "+string.Join(",",expected.Keys));
    var bootstrapType=assembly.GetType("PlantsPlus.Zombies.FootballZombillagerBootstrap",true)!;
    bool sprite=false,nativeBase=false,companionType=false,typedAdd=false;
    var parentName=bootstrapType.GetField("NativeClassName",BindingFlags.NonPublic|BindingFlags.Static)?.GetRawConstantValue() as string;
    if(parentName=="BlackFootballZombie"&&native.GetType("Il2Cpp."+parentName,false)!=null)nativeBase=true;
    foreach(var register in bootstrapType.GetMethods(BindingFlags.Static|BindingFlags.NonPublic))
    {
    var registerIL=register.GetMethodBody()!.GetILAsByteArray()!;
    for(int i=0;i+4<registerIL.Length;i++)if(registerIL[i] is 0x28 or 0x6f)
    {
        MethodBase? called;try{called=register.Module.ResolveMethod(BitConverter.ToInt32(registerIL,i+1));}catch(ArgumentException){continue;}
        if(called is not MethodInfo method || !method.IsGenericMethod)continue;
        var types=method.GetGenericArguments();
        if(method.Name=="GetAsset"&&types.Length==1&&types[0].FullName=="UnityEngine.Sprite")sprite=true;
        if(method.Name=="Of"&&method.DeclaringType?.FullName=="Il2CppInterop.Runtime.Il2CppType"&&types.Length==1)
        {
            if(types[0].FullName=="Il2Cpp.BlackFootballZombie")nativeBase=true;
            if(types[0]==companion)companionType=true;
        }
    }
    }
    foreach(var method in bootstrapType.GetMethods(BindingFlags.Static|BindingFlags.NonPublic))
    {
        var body=method.GetMethodBody()!.GetILAsByteArray()!;
        for(int i=0;i+4<body.Length;i++)if(body[i] is 0x28 or 0x6f)
        {
            MethodBase? called;try{called=method.Module.ResolveMethod(BitConverter.ToInt32(body,i+1));}catch(ArgumentException){continue;}
            if(called?.Name=="AddComponent")
            {
                if(called.IsGenericMethod||called.GetParameters().Length!=1||called.GetParameters()[0].ParameterType.FullName!="Il2CppSystem.Type")throw new Exception("Expected runtime-Type AddComponent API");
                typedAdd=true;
            }
        }
    }
    if(!sprite||!nativeBase||!companionType||!typedAdd)throw new Exception("Zombie registration must use the real Sprite, native BlackFootballZombie, companion and runtime-Type component API");
    var almanac=assembly.GetType("PlantsPlus.Zombies.FootballZombillagerAlmanac",true)!;
    string exactLore="Every Football Zombie has their own motivation, for Giga Football-nut and Football-nut zombies is to finally beat the wall-nut bowlling, for Football-nut Zombillager it's to eradicate every Marigold and shiny thing on earth, but everyone is still wondering why he can't pass through Obsidian Tall-nut";
    if((string)almanac.GetField("EnglishLore",BindingFlags.NonPublic|BindingFlags.Static)!.GetRawConstantValue()! !=exactLore)throw new Exception("Author's flavor text was changed");
    var infoGetter=almanac.GetProperty("Info",BindingFlags.NonPublic|BindingFlags.Static)!.GetMethod!;
    var infoIL=infoGetter.GetMethodBody()!.GetILAsByteArray()!;int copies=0;
    for(int i=0;i+4<infoIL.Length;i++)if(infoIL[i]==0x72)
    {
        string copy;try{copy=infoGetter.Module.ResolveString(BitConverter.ToInt32(infoIL,i+1));}catch(ArgumentException){continue;}
        if(System.Text.RegularExpressions.Regex.Matches(copy,"<color[=>]").Count!=System.Text.RegularExpressions.Regex.Matches(copy,"</color>").Count)throw new Exception("Unbalanced zombie info colors");copies++;
    }
    if(copies!=3)throw new Exception("Expected EN/FR/ZH zombie mechanics copies");
    int prepared=0;
    foreach(var type in assembly.GetTypes().Where(t=>t.FullName!.StartsWith("PlantsPlus.Zombies.")))
        foreach(var method in type.GetMethods(BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly))
            if(!method.ContainsGenericParameters&&method.GetMethodBody()!=null){System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);prepared++;}
    Console.WriteLine($"PASS: free zombie ID 7000, exact updated bundle, native parent/Sprite registration, seven deferred routes, both bite finalizers, exact author lore, three localized copies, {prepared} managed methods prepared. No native calls or gameplay checks.");
    return;
}
if(args.Length>2 && args[2]=="--unity-object")
{
    var unityAssembly=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"UnityEngine.CoreModule.dll"));
    foreach(var field in unityAssembly.GetType("UnityEngine.Object",true)!.GetFields(BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Where(f=>f.Name.Contains("Instantiate")))Console.WriteLine(field.Name);
    return;
}
if(args.Length>2 && args[2]=="--trio-plants")
{
    var native=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
    var plantEnum=native.GetType("Il2Cpp.PlantType",true)!;var bulletEnum=native.GetType("Il2Cpp.BulletType",true)!;
    foreach(var item in new[]{("BigCrunchweed",6052),("Lureweed",6053),("BoltShroom",6054),("BoltProjectile",8054)})
    {
        if(Enum.IsDefined(item.Item1=="BoltProjectile"?bulletEnum:plantEnum,item.Item2))throw new Exception("Trio native ID collision "+item);
        if((int)assembly.GetType("PlantsPlus.Plants."+item.Item1,true)!.GetField("ID")!.GetRawConstantValue()! !=item.Item2)throw new Exception("Trio ID mismatch "+item);
    }
    foreach(var item in new[]{("big_crunchweed","3F6A70B8801E9F73F1F68D0F367973BB08D6159048A55B88F51A4134E3266AF6"),
        ("lureweed","8ADDD02647CF74BF7E343C93396FAC4EA2CB95ABED3C1FDF7463562A85B7D65B"),
        ("bolt_shroom","D0AC10A31A3323E4581D02AD847CE60628CAC056D0E441C1FA5EEF7D3EBA2D0B"),
        ("bolt_bullet","C3BD316A3C6093AA51E58CA39C03AE5D51C229B8134A74436FBBA7777BBD50F6")})
    {
        using var stream=assembly.GetManifestResourceStream("PlantsPlus.Resources.AssetBundles."+item.Item1);
        using var sha=System.Security.Cryptography.SHA256.Create();
        if(stream==null||Convert.ToHexString(sha.ComputeHash(stream))!=item.Item2)throw new Exception("Trio bundle mismatch "+item.Item1);
    }
    var expected=new Dictionary<string,(string,string)>{
        ["PlantsPlus.Core.TrioPlants+Stats"]=("PlantDataManager","Init"),
        ["PlantsPlus.Core.TrioWeeds+ContactScope"]=("Caltrop","AnimAttack"),
        ["PlantsPlus.Core.TrioWeeds+ContactHit"]=("Caltrop","OnAttack"),
        ["PlantsPlus.Core.BoltRuntime+ProjectileType"]=("Cabbage","GetBulletType"),
        ["PlantsPlus.Core.BoltRuntime+ImpactHit"]=("Bullet_puff","HitZombie"),
        ["PlantsPlus.Core.BoltRuntime+Land"]=("Bullet_puff","HitLand")};
    var trioPlans=(IEnumerable)assembly.GetType("PlantsPlus.Core.MetadataPatchBootstrap",true)!.GetMethod("ReadPlan",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,new object[]{assembly})!;
    var defer=assembly.GetType("PlantsPlus.Plants.V14FourPlantRules",true)!.GetMethod("DeferUntilRegistered",BindingFlags.Static|BindingFlags.NonPublic)!;
    int routes=0;
    foreach(object plan in trioPlans)
    {
        string source=(string)plan.GetType().GetProperty("Source")!.GetValue(plan)!;
        if(!expected.TryGetValue(source,out var wanted))continue;
        var target=(MethodInfo)plan.GetType().GetProperty("Target")!.GetValue(plan)!;
        if(target.DeclaringType!.Name!=wanted.Item1||target.Name!=wanted.Item2)throw new Exception("Wrong trio route "+source);
        if(!(bool)defer.Invoke(null,new object[]{source})!)throw new Exception("Trio route must follow registration "+source);
        expected.Remove(source);routes++;
    }
    if(expected.Count!=0)throw new Exception("Missing trio routes: "+string.Join(",",expected.Keys));
    var effects=assembly.GetType("PlantsPlus.Plants.NativeTrioEffects",true)!;
    foreach(var item in new[]{("KnockField","Zombie"),("CherryField","BoardAction")})
    {
        string field=(string)effects.GetField(item.Item1,BindingFlags.Static|BindingFlags.NonPublic)!.GetRawConstantValue()!;
        if(native.GetType("Il2Cpp."+item.Item2,true)!.GetField(field,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)==null)throw new Exception("Missing native bridge field "+field);
    }
    var pumpkin=native.GetType("Il2Cpp.SquashPumpkin",true)!;
    if(pumpkin.GetProperty("squashPrefab_nuclear")==null)throw new Exception("Missing native nuclear miniature prefab property");
    foreach(string property in new[]{"theRow","theDamage","thePlantType","board","maxCrashCount"})
        if(native.GetType("Il2Cpp.LittleSquash",true)!.GetProperty(property)==null)throw new Exception("Missing miniature property "+property);
    int jitted=0;
    foreach(var type in assembly.GetTypes().Where(t=>t.FullName!.StartsWith("PlantsPlus.Core.Trio")||t.FullName.StartsWith("PlantsPlus.Core.BoltRuntime")||t.FullName=="PlantsPlus.Plants.NativeTrioEffects"||t.FullName=="PlantsPlus.Plants.BoltProjectile"))
        foreach(var method in type.GetMethods(BindingFlags.DeclaredOnly|BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic))
            if(!method.ContainsGenericParameters&&method.GetMethodBody()!=null){System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);jitted++;}
    Console.WriteLine($"PASS: 4 free IDs, 4 exact bundles, {routes} deferred native routes, native miniature/bridge metadata, {jitted} prepared managed methods; no game calls.");
    return;
}
if(args.Length>2 && args[2]=="--four-plants")
{
    Assembly native=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
    var lightning=assembly.GetType("PlantsPlus.Core.StormionLightning",true)!.GetMethod("Show",BindingFlags.NonPublic|BindingFlags.Static)!;
    var lightningIL=lightning.GetMethodBody()!.GetILAsByteArray()!;bool nativeFactory=false;
    for(int i=0;i+4<lightningIL.Length;i++)if(lightningIL[i] is 0x28 or 0x6f)
    {
        MethodBase? called;try{called=lightning.Module.ResolveMethod(BitConverter.ToInt32(lightningIL,i+1));}catch(ArgumentException){continue;}
        if(called?.DeclaringType?.FullName=="Il2Cpp.Prismflower" && called.Name=="CreateLine")nativeFactory=true;
        if(called?.DeclaringType?.FullName=="Il2Cpp.CreateParticle" && called.Name=="SetParticle")
            throw new Exception("Stormion must not request a standalone particle resource: ElectricSplat is absent in the user's game and aborts hits.");
    }
    if(!nativeFactory)throw new Exception("Stormion must use Electronion's native line/electric-impact factory, not clone only its line prefab.");
    var hitMethod=assembly.GetType("PlantsPlus.Core.StormionRuntime",true)!.GetMethod("Hit",BindingFlags.Static|BindingFlags.NonPublic)!;
    var hitIL=hitMethod.GetMethodBody()!.GetILAsByteArray()!;var hitBoundaries=new HashSet<string>();
    for(int i=0;i+4<hitIL.Length;i++)if(hitIL[i] is 0x28 or 0x6f)
    {
        MethodBase? called;try{called=hitMethod.Module.ResolveMethod(BitConverter.ToInt32(hitIL,i+1));}catch(ArgumentException){continue;}
        if(called?.DeclaringType?.FullName=="PlantsPlus.Plants.V14FourPlantRules")hitBoundaries.Add(called.Name);
    }
    if(!hitBoundaries.Contains("ResolveStormionHits") || !hitBoundaries.Contains("StormionChains"))
        throw new Exception("Stormion runtime must execute the tested failure-isolated chain plan.");
    var repairPlans=(IEnumerable)assembly.GetType("PlantsPlus.Core.MetadataPatchBootstrap",true)!.GetMethod("ReadPlan",BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,new object[]{assembly})!;
    var repairTargets=new HashSet<string>();
    foreach(object plan in repairPlans)
    {
        string source=(string)plan.GetType().GetProperty("Source")!.GetValue(plan)!;
        var target=(MethodInfo)plan.GetType().GetProperty("Target")!.GetValue(plan)!;
        if(source.StartsWith("PlantsPlus.Core.V14FourPlants+"))repairTargets.Add(target.DeclaringType!.Name+"."+target.Name);
    }
    if(!repairTargets.Contains("Plant.DecreaseHealth"))throw new Exception("Mini Garlic must cap current 4.0 health deduction, Plant.DecreaseHealth.");
    if(!repairTargets.Contains("Zombie.EatEffect"))throw new Exception("Mini Garlic must route native bite effects to EatGarlic.");
    foreach(var bridge in new[]{("BoardAction","NativeMethodInfoPtr_CreateFireLine_Public_Void_Int32_Int32_Boolean_Boolean_Boolean_Action_1_Zombie_PlantType_0"),
        ("Zombie","NativeMethodInfoPtr_SetFreeze_Public_Virtual_New_Void_Single_Int32_0"),
        ("Zombie","NativeMethodInfoPtr_EatGarlic_Public_Virtual_New_Void_Plant_Single_Boolean_0"),
        ("Plant","NativeMethodInfoPtr_Die_Public_Virtual_New_Void_DieReason_0")})
        if(native.GetType("Il2Cpp."+bridge.Item1,true)!.GetField(bridge.Item2,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)==null)
            throw new Exception("Native effects metadata changed: "+bridge);
    foreach(string typeName in new[]{"PlantsPlus.Core.FlashpointRuntime","PlantsPlus.Plants.NativeFlashpointEffects"})
    {
        var type=assembly.GetType(typeName,true)!;
        foreach(var method in type.GetMethods(BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly))
        {
            var il=method.GetMethodBody()?.GetILAsByteArray();if(il==null)continue;
            for(int i=0;i+4<il.Length;i++)if(il[i] is 0x28 or 0x6f)
            {
                MethodBase? called;try{called=method.Module.ResolveMethod(BitConverter.ToInt32(il,i+1));}catch(ArgumentException){continue;}
                if(called?.DeclaringType?.FullName=="Il2Cpp.Plant" && called.Name=="Die" || called?.DeclaringType?.FullName=="Il2Cpp.BoardAction" && called.Name=="CreateFireLine")
                    throw new Exception("Flashpoint first-use effect must cross the isolated native bridge, not the generated death/fire wrapper.");
            }
        }
    }
    var nativeTypes=native.GetType("Il2Cpp.PlantType",true)!;
    foreach(var item in new[]{("MiniGarlic",6048),("Bamblocky",6049),("FlashpointShroom",6050),("Stormion",6051)})
    {
        if(Enum.IsDefined(nativeTypes,item.Item2))throw new Exception("Native ID collision "+item);
        var type=assembly.GetType("PlantsPlus.Plants."+item.Item1,true)!;
        if((int)type.GetField("ID")!.GetRawConstantValue()! !=item.Item2)throw new Exception("Wrong plant ID "+item);
    }
    foreach(var item in new[]{("mini_garlic","04FF78EA6F338295B846845929251F943606D663DD1F2E5AD22AC23E0B6F77B9"),
        ("bamblocky","2830CED5693A2A56899546DE608C6F94468AF557CA105D364CEE551DB434A564"),
        ("flashpoint_shroom","C5A29D3B2A0B210D4B18EEDC4F9DB9057D1B0FF238C2A13716BF591582867BFB"),
        ("stormion","1C19BDA01254B74FC4FBDB52223FCB7E0EBA55D1A270C29F4EC86403F8529496")})
    {
        using var stream=assembly.GetManifestResourceStream("PlantsPlus.Resources.AssetBundles."+item.Item1);
        using var sha=System.Security.Cryptography.SHA256.Create();
        if(stream==null || Convert.ToHexString(sha.ComputeHash(stream))!=item.Item2)throw new Exception("Bundle mismatch "+item.Item1);
    }
    var fourPlantPlans=(IEnumerable)assembly.GetType("PlantsPlus.Core.MetadataPatchBootstrap",true)!.GetMethod("ReadPlan",BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,new object[]{assembly})!;
    int routes=0,jitted=0;
    foreach(object plan in fourPlantPlans)
    {
        string source=(string)plan.GetType().GetProperty("Source")!.GetValue(plan)!;
        var resolvedTarget=(MethodInfo)plan.GetType().GetProperty("Target")!.GetValue(plan)!;
        if(source.StartsWith("PlantsPlus.Core.V14FourPlants+") && resolvedTarget.DeclaringType!.Name=="WallNut" && resolvedTarget.Name=="TakeDamage")
            throw new Exception("Redundant native WallNut.TakeDamage hook: keep Mini Garlic cap on forwarded Plant.TakeDamage only; avoid the shared Bamboo/WallNut wrapper route implicated in startup.");
        if(source.StartsWith("PlantsPlus.Core.V14FourPlants+") && resolvedTarget.Name=="TakeDamage")
            throw new Exception("Mini Garlic must cap actual HP loss through Plant.RealTakeDamage(int), not the complex IDamageMaker TakeDamage trampoline.");
        if(source.StartsWith("PlantsPlus.Core.V14FourPlants+")||source.StartsWith("PlantsPlus.Core.FlashpointRuntime+")||source.StartsWith("PlantsPlus.Core.FlashpointAura+")||source.StartsWith("PlantsPlus.Core.StormionRuntime+"))
        {
            var target=(MethodInfo)plan.GetType().GetProperty("Target")!.GetValue(plan)!;
            Console.WriteLine(source+" -> "+target.DeclaringType!.Name+"."+target.Name);routes++;
        }
    }
    if(routes!=12)throw new Exception("Expected 12 four-plant patch routes, got "+routes);
    foreach(var type in assembly.GetTypes().Where(t=>t.FullName!.StartsWith("PlantsPlus.Core.V14FourPlants")||t.FullName.StartsWith("PlantsPlus.Core.FlashpointRuntime")||t.FullName.StartsWith("PlantsPlus.Core.FlashpointAura")||t.FullName.StartsWith("PlantsPlus.Core.StormionRuntime")||t.FullName=="PlantsPlus.Plants.NativeFourPlantDamage"||t.FullName=="PlantsPlus.Plants.NativeFlashpointEffects"||t.FullName.StartsWith("PlantsPlus.Core.StormionLightning")))
        foreach(var method in type.GetMethods(BindingFlags.DeclaredOnly|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance))
            if(!method.ContainsGenericParameters && method.GetMethodBody()!=null){System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);jitted++;}
    Console.WriteLine($"PASS: 4 free IDs, 4 exact authored bundles, {routes} native routes, {jitted} managed methods JIT-prepared (no game calls).");
    return;
}
if(args.Length>2 && args[2]=="--shrapnel")
{
    Assembly native=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
    if(Enum.IsDefined(native.GetType("Il2Cpp.PlantType",true)!,6047)) throw new Exception("Shrapnel ID collision");
    Type relay=assembly.GetType("PlantsPlus.Plants.ShrapnelShroom",true)!;
    if((int)relay.GetField("ID")!.GetRawConstantValue()! !=6047 || relay.GetFields(BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Length!=0)
        throw new Exception("Shrapnel relay ID/state invalid");
    foreach(var resource in new[]{("shrapnel_shroom","88137EEADAF6A2C1DAE22593711174FA78D2C2D74332C0112AB58D5872A1662C"),
        ("shrapnel_shroom_bullet","159D26AE89086344A0031D8C02EA9531496ECD63B692D48DCF317ABD1A14AD09")})
    {
        using var stream=assembly.GetManifestResourceStream("PlantsPlus.Resources.AssetBundles."+resource.Item1);
        using var sha=System.Security.Cryptography.SHA256.Create();
        if(stream==null || Convert.ToHexString(sha.ComputeHash(stream))!=resource.Item2)
            throw new Exception("Shrapnel authored bundle mismatch: "+resource.Item1);
    }
    var tier=assembly.GetType("PlantsPlus.Core.UltimizerTier",true)!;
    var contains=tier.GetMethod("Contains",BindingFlags.Static|BindingFlags.NonPublic)!;
    foreach(var item in new[]{(6047,true),(6042,true),(987,false),(989,false),(6046,false)})
        if((bool)contains.Invoke(null,new object[]{item.Item1})! !=item.Item2) throw new Exception("Wrong Ultimizer membership");
    var expected=new Dictionary<string,(string,string)> {
        ["NormalType"]=("UltimateSnowGatlingPuff","GetBulletType"),["NormalShot"]=("Shooter","Shoot1"),
        ["SpecialShot"]=("UltimateSnowGatlingPuff","Shoot2"),["PooledSkin"]=("CreateBullet","SetBullet"),
        ["NormalHit"]=("Bullet_smallIceSpark2","HitZombie"),["SpecialHit"]=("Bullet_smallIceSpark_sp","HitZombie"),
        ["SpecialHit2"]=("Bullet_smallIceSpark_sp2","HitZombie"),["NormalLand"]=("Bullet_iceSpark","HitLand"),
        ["SpecialLand"]=("Bullet_smallIceSpark_sp","HitLand"),["StatsReady"]=("PlantDataManager","Init"),["ClearBoard"]=("Board","OnDestroy") };
    var shrapnelPlans=(IEnumerable)assembly.GetType("PlantsPlus.Core.MetadataPatchBootstrap",true)!
        .GetMethod("ReadPlan",BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,new object[]{assembly})!;
    foreach(object plan in shrapnelPlans)
    {
        string source=(string)plan.GetType().GetProperty("Source")!.GetValue(plan)!;
        if(!source.StartsWith("PlantsPlus.Core.ShrapnelBootstrap+")) continue;
        var target=(MethodInfo)plan.GetType().GetProperty("Target")!.GetValue(plan)!;
        if(!expected.Remove(source.Split('+').Last(),out var route) || target.DeclaringType!.Name!=route.Item1 || target.Name!=route.Item2)
            throw new Exception("Wrong Shrapnel native route: "+source);
    }
    if(expected.Count>0) throw new Exception("Missing Shrapnel routes: "+string.Join(",",expected.Keys));
    var shrapnelBootstrap=assembly.GetType("PlantsPlus.Core.ShrapnelBootstrap",true)!;
    bool CallsRegistration(string name)
    {
        var method=shrapnelBootstrap.GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static)!;
        var body=method.GetMethodBody()!.GetILAsByteArray()!;
        for(int i=0;i+4<body.Length;i++) if(body[i] is 0x28 or 0x6f)
        {
            MethodBase? called;
            try{called=method.Module.ResolveMethod(BitConverter.ToInt32(body,i+1));}catch(ArgumentException){continue;}
            if(called?.DeclaringType==shrapnelBootstrap && called.Name=="RegisterPuffType") return true;
        }
        return false;
    }
    if(!CallsRegistration("OnStart") || !CallsRegistration("OnGameInit"))
        throw new Exception("Puff classification must be registered before placement and reasserted after native initialization.");
    var harmony=Assembly.Load("0Harmony");
    var ht=harmony.GetType("HarmonyLib.Harmony",true)!;var hmt=harmony.GetType("HarmonyLib.HarmonyMethod",true)!;
    object h=Activator.CreateInstance(ht,new object[]{"ShrapnelAudit"})!, prefix=Activator.CreateInstance(hmt)!;
    hmt.GetField("method")!.SetValue(prefix,typeof(FusionJitFixture).GetMethod("Prefix")!);
    var patch=ht.GetMethods().Where(m=>m.Name=="Patch" && m.GetParameters().Length>1 && m.GetParameters()[1].ParameterType==hmt).OrderBy(m=>m.GetParameters().Length).First();
    object?[] patchArgs=new object?[patch.GetParameters().Length];patchArgs[0]=typeof(FusionJitFixture).GetMethod("Target");patchArgs[1]=prefix;patch.Invoke(h,patchArgs);
    foreach(string name in new[]{"PlantsPlus.Core.ShrapnelBootstrap","PlantsPlus.Plants.NativeShrapnelDamage","PlantsPlus.Plants.ShrapnelRules","PlantsPlus.Core.UltimizerSandbox"})
    {
        var helper=assembly.GetType(name,true)!;
        foreach(var type in new[]{helper}.Concat(helper.GetNestedTypes(BindingFlags.NonPublic)))
            foreach(var method in type.GetMethods(BindingFlags.DeclaredOnly|BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic))
            {
                if(!method.ContainsGenericParameters) System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);
                var il=method.GetMethodBody()?.GetILAsByteArray();
                if(il==null) continue;
                for(int i=0;i+4<il.Length;i++) if(il[i] is 0x28 or 0x6f)
                {
                    MethodBase? called;
                    try {called=method.Module.ResolveMethod(BitConverter.ToInt32(il,i+1));} catch(ArgumentException){continue;}
                    if(called?.DeclaringType?.FullName=="Il2Cpp.Entity" && called.Name=="TakeDamage")
                        throw new Exception("Shrapnel damage must use its isolated native bridge, not the generated wrapper.");
                    if(called?.DeclaringType?.FullName=="Il2Cpp.Zombie" && called.Name is "SetCold" or "SetFreeze" or "AddfreezeLevel")
                        throw new Exception("Shrapnel must not emit ice effects.");
                }
            }
    }
    if(native.GetType("Il2Cpp.Entity",true)!.GetField("NativeMethodInfoPtr_TakeDamage_Public_Virtual_New_Void_Int32_IDamageMaker_DamageType_PlantType_Boolean_0",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)==null)
        throw new Exception("Native damage bridge metadata changed");
    Console.WriteLine("PASS: Shrapnel ID, exact authored bundles, two Ultimizers, 11 native routes and isolated damage metadata; helper bodies prepared under managed detour. No native game calls or visual/gameplay validation.");
    return;
}
if(args.Length>2 && args[2]=="--translator-inspect")
{
    Assembly translator=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[1],"PvZ_Fusion_Translator.dll"));
    Console.WriteLine(translator.FullName);
    var type=translator.GetType("PvZ_Fusion_Translator.Patches.GameObjects.AlmanacPlantMenu_Patch",true)!;
    Console.WriteLine(type.GetField("plantInfoDict",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)!.FieldType.AssemblyQualifiedName);
    return;
}
if (args.Length>2 && args[2]=="--rework-inspect")
{
    Assembly native=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
    foreach (string name in args.Skip(3))
    {
        Type? type=native.GetType("Il2Cpp."+name);
        if(type==null) {Console.WriteLine("MISSING "+name); continue;}
        Console.WriteLine(type.FullName+" : "+type.BaseType);
        foreach(var member in type.GetMembers(BindingFlags.DeclaredOnly|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static))
            if(member is MethodInfo or PropertyInfo or FieldInfo) Console.WriteLine(member);
    }
    return;
}
if (args.Length>2 && args[2]=="--fear-inspect")
{
    Assembly native=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
    foreach (var name in new[]{"Il2Cpp.ScaredyShroom","Il2Cpp.PeaScaredy","Il2Cpp.Shooter"})
    {
        Type type=native.GetType(name,true)!;
        Console.WriteLine(name);
        foreach(var method in type.GetMethods(BindingFlags.DeclaredOnly|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance)) Console.WriteLine(method);
    }
    return;
}
if (args.Length > 2 && args[2] == "--speedy-variants")
{
    Assembly game = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
    Type nativeIds=game.GetType("Il2Cpp.PlantType",true)!;
    foreach (var entry in new[] {
        ("FlurryShroom",6045,"flurry_shroom","7875865D5EDCE25A30EFD1DBA0E3DA648DD4B121EC904928BBC6421BF134EB82"),
        ("SpeediestShroom",6046,"speediest_shroom","B4BB0D5B080BD8E63606D728DCF4A037C49563FD9FCB67C0AAEF7A82ABFBE94C") })
    {
        if (Enum.IsDefined(nativeIds,entry.Item2)) throw new Exception("Native ID collision "+entry.Item2);
        Type relay=assembly.GetType("PlantsPlus.Plants."+entry.Item1,true)!;
        if ((int)relay.GetField("ID")!.GetRawConstantValue()! != entry.Item2 ||
            relay.GetFields(BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.DeclaredOnly).Length != 0)
            throw new Exception("Injected variant must be stateless: "+entry.Item1);
        using var stream=assembly.GetManifestResourceStream("PlantsPlus.Resources.AssetBundles."+entry.Item3)!;
        using var sha=System.Security.Cryptography.SHA256.Create();
        if (stream == null || Convert.ToHexString(sha.ComputeHash(stream)) != entry.Item4) throw new Exception("Wrong bundle "+entry.Item3);
    }
    var variantBootstrap=assembly.GetType("PlantsPlus.Core.SpeedyVariants",true)!;
    var hType=Assembly.Load("0Harmony").GetType("HarmonyLib.Harmony",true)!;
    var hmType=Assembly.Load("0Harmony").GetType("HarmonyLib.HarmonyMethod",true)!;
    object h=Activator.CreateInstance(hType,new object[]{"SpeedyVariantAudit"})!;
    object prefix=Activator.CreateInstance(hmType)!;
    hmType.GetField("method")!.SetValue(prefix,typeof(FusionJitFixture).GetMethod("Prefix")!);
    var patch=hType.GetMethods().Where(m=>m.Name=="Patch" && m.GetParameters().Length>1 && m.GetParameters()[1].ParameterType==hmType).OrderBy(m=>m.GetParameters().Length).First();
    object?[] patchArgs=new object?[patch.GetParameters().Length]; patchArgs[0]=typeof(FusionJitFixture).GetMethod("Target"); patchArgs[1]=prefix; patch.Invoke(h,patchArgs);
    foreach (Type type in new[] {variantBootstrap,assembly.GetType("PlantsPlus.Core.CustomPotPlacementTrace",true)!}.Concat(variantBootstrap.GetNestedTypes(BindingFlags.NonPublic)))
        foreach (var method in type.GetMethods(BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly))
            if (!method.ContainsGenericParameters) System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);
    var fearControllerBridge=assembly.GetType("PlantsPlus.Core.V11PlantsBootstrap",true)!
        .GetMethod("ApplyNativeFearControllerWithLocalClips",BindingFlags.Static|BindingFlags.NonPublic)!;
    System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(fearControllerBridge.MethodHandle);
    Console.WriteLine("PASS: two new IDs free, original bundles exact, stateless relays and native callback/helper bodies JIT prepared; no native game methods invoked.");
    return;
}
if (args.Length > 2 && args[2] == "--placement-inspect")
{
    Assembly game = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3], "Assembly-CSharp.dll"));
    foreach (Type t in game.GetTypes().Where(t => new[] {"Il2Cpp.PlantSpeedAdder","Il2Cpp.PlantDamageAdder","Il2Cpp.BulletType"}.Contains(t.FullName)))
    {
        Console.WriteLine(t.FullName);
        foreach (var m in t.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly))
            if (t.Name is "PeaScaredy" or "ScaredyShroom" || new[] {"SetBullet","AddSpeed","ModifySpeed","SetFreeze","Freeze","get_isScared","get_scared","get_speedAdder","get_theZombieColumn","get_theZombieRow","get_zombieList","get_board","get_anim","get_Active","AnimShoot","Shoot1"}.Contains(m.Name))
                Console.WriteLine("  " + m);
        if (t.IsEnum) foreach (var value in Enum.GetValues(t))
            if (t.Name == "PlantSpeedAdder" || Convert.ToInt32(value) == 54 || value.ToString()!.Contains("ice",StringComparison.OrdinalIgnoreCase)) Console.WriteLine("  " + value + "=" + Convert.ToInt32(value));
    }
    return;
}
if (args.Length > 2 && args[2] == "--pair-plants")
{
    Type bonus = assembly.GetType("PlantsPlus.Core.SprucePotBonus", true)!;
    foreach (Type type in new[] { bonus }.Concat(bonus.GetNestedTypes(BindingFlags.NonPublic)))
        foreach (var method in type.GetMethods(BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly))
        {
            var il = method.GetMethodBody()?.GetILAsByteArray();
            if (il == null) continue;
            for (int i = 1; i + 4 < il.Length; i++)
                if (il[i-1] == 0x14 && (il[i] == 0x28 || il[i] == 0x6f))
                {
                    MethodBase? called;
                    try { called = method.Module.ResolveMethod(BitConverter.ToInt32(il, i+1)); }
                    catch (ArgumentException) { continue; }
                    if (called?.DeclaringType?.FullName == "Il2Cpp.Plant" && called.Name == "ModifyDamage")
                        throw new Exception("ModifyDamage max is an IL2CPP value-type wrapper: null cannot be marshalled.");
                }
        }
    Assembly game = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3], "Assembly-CSharp.dll"));
    Type nativeIds = game.GetType("Il2Cpp.PlantType", true)!;
    foreach (var entry in new[] {
        ("RepeatatoMine",6043,"repeatato_mine","AC1589B17075D32BE4D647CED3AD0D14D54B1F45928FEF3EB9B6B3E32D8295C9"),
        ("SprucePot",6044,"spruce_pot","818F840C8BFA94C95CBCD925DE70A9CA5F56F54ABE2D5F6E8636E6C629DC5606") })
    {
        if (Enum.IsDefined(nativeIds, entry.Item2)) throw new Exception("Native plant ID collision: " + entry.Item2);
        Type injected = assembly.GetType("PlantsPlus.Plants." + entry.Item1, true)!;
        if ((int)injected.GetField("ID")!.GetRawConstantValue()! != entry.Item2 ||
            injected.GetFields(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Length != 0)
            throw new Exception("Injected component owns state or wrong ID: " + entry.Item1);
        using Stream bundle = assembly.GetManifestResourceStream("PlantsPlus.Resources.AssetBundles." + entry.Item3)!;
        using var sha = System.Security.Cryptography.SHA256.Create();
        if (bundle == null || Convert.ToHexString(sha.ComputeHash(bundle)) != entry.Item4)
            throw new Exception("Missing or modified author bundle: " + entry.Item3);
    }
    var peaMine = game.GetType("Il2Cpp.PeaMine", true)!;
    if (peaMine.GetMethod("AnimShoot")?.ReturnType.FullName != "Il2Cpp.Bullet")
        throw new Exception("Native PeaMine shot signature changed");
    var pairPlans = (IEnumerable)assembly.GetType("PlantsPlus.Core.MetadataPatchBootstrap", true)!
        .GetMethod("ReadPlan", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, new object[] { assembly })!;
    bool outgoingDamage = false, layerBox = false, layerPlace = false, statsReady = false;
    foreach (object plan in pairPlans)
    {
        string source = (string)plan.GetType().GetProperty("Source")!.GetValue(plan)!;
        var nativeTarget = (MethodInfo)plan.GetType().GetProperty("Target")!.GetValue(plan)!;
        bool postfix = plan.GetType().GetProperty("Postfix")!.GetValue(plan) != null;
        if (source == "PlantsPlus.Core.PairPlantStatsReady")
            statsReady = postfix && nativeTarget.DeclaringType!.FullName == "Il2Cpp.PlantDataManager" && nativeTarget.Name == "Init";
        if (source == "PlantsPlus.Core.CustomSpecialLayerCheckBox")
            layerBox = postfix && nativeTarget.DeclaringType!.FullName == "Il2Cpp.CreatePlant" && nativeTarget.Name == "CheckBox";
        if (source == "PlantsPlus.Core.CustomSpecialLayerCanPlace")
            layerPlace = postfix && nativeTarget.DeclaringType!.FullName == "Il2CppPlaceRule.PlaceManager" && nativeTarget.Name == "CanPlace";
        if (!source.StartsWith("PlantsPlus.Core.SprucePotBonus+")) continue;
        var target = (MethodInfo)plan.GetType().GetProperty("Target")!.GetValue(plan)!;
        if (target.Name == "GetDamage") throw new Exception("Spruce Pot must not modify incoming plant damage.");
        if (target.DeclaringType!.FullName == "Il2Cpp.Plant" && target.Name == "PlantUpdate" && source.EndsWith("+NativeModifier")) outgoingDamage = true;
    }
    if (!outgoingDamage) throw new Exception("Spruce Pot must synchronize its outgoing native modifier on PlantUpdate.");
    if (!layerBox || !layerPlace) throw new Exception("Custom special-layer occupancy must reject stacking at both native entry points.");
    if (!statsReady) throw new Exception("Early missing parent stats must be retried after native PlantDataManager.Init.");
    if (Enum.IsDefined(game.GetType("Il2Cpp.PlantDamageAdder", true)!, -6044))
        throw new Exception("Spruce Pot damage source conflicts with a native modifier.");
    if (game.GetType("Il2Cpp.Plant", true)!.GetMethod("ModifyDamage")?.GetParameters().Length != 4)
        throw new Exception("Native outgoing damage modifier API changed.");
    Console.WriteLine("PASS: new IDs free, author bundles exact, injected relays stateless, native mine shot resolves.");
    return;
}
if (args.Length > 2 && args[2] == "--roof-update")
{
    foreach (var audio in new[] {
        ("night_roof_theme.mp3", "B35F8C17BD74C44AFCD0F138BFCFB2B25FB2E3BCF7EF6AE29C689864DA687153"),
        ("night_roof_horde.mp3", "D5BEAEA149EF054003EAB7A177AC6B869AD0DD7CCFB1D976FDD5BABFF3982883") })
    {
        using Stream stream = assembly.GetManifestResourceStream("PlantsPlus.Resources.Audio." + audio.Item1)!;
        using var sha = System.Security.Cryptography.SHA256.Create();
        if (stream == null || Convert.ToHexString(sha.ComputeHash(stream)) != audio.Item2)
            throw new Exception("Wrong embedded V2 track: " + audio.Item1);
    }
    var bootstrapType = assembly.GetType("PlantsPlus.Core.MetadataPatchBootstrap", true)!;
    var roofPlans = (IEnumerable)bootstrapType.GetMethod("ReadPlan", BindingFlags.Static | BindingFlags.NonPublic)!
        .Invoke(null, new object[] { assembly })!;
    bool canPlace = false, checkBox = false;
    foreach (object plan in roofPlans)
    {
        string source = (string)plan.GetType().GetProperty("Source")!.GetValue(plan)!;
        var target = (MethodInfo)plan.GetType().GetProperty("Target")!.GetValue(plan)!;
        bool postfix = plan.GetType().GetProperty("Postfix")!.GetValue(plan) != null;
        if (source == "PlantsPlus.Core.NightRoofPotCanPlace")
            canPlace = postfix && target.DeclaringType!.FullName == "Il2CppPlaceRule.PlaceManager" && target.Name == "CanPlace";
        if (source == "PlantsPlus.Core.NightRoofPotRule")
            checkBox = postfix && target.DeclaringType!.FullName == "Il2Cpp.CreatePlant" && target.Name == "CheckBox";
    }
    if (!canPlace || !checkBox) throw new Exception("Pot veto must cover BOTH native placement entry points.");
    Console.WriteLine("PASS: V2 audio resource hashes match; pot veto bound to CanPlace and CheckBox.");
    return;
}
if (args.Length > 2 && args[2] == "--night-roof")
{
    using Stream bundle = assembly.GetManifestResourceStream("PlantsPlus.Resources.AssetBundles.nightroofmap")
        ?? throw new Exception("Missing embedded Night Roof bundle");
    using var sha = System.Security.Cryptography.SHA256.Create();
    string hash = Convert.ToHexString(sha.ComputeHash(bundle));
    if (hash != "B1A6C8E4EC03059402FF16A873E1D93DD51A2D002ECBBF034C5AE926A6AB5C88")
        throw new Exception("Stale embedded Night Roof bundle: " + hash);
    Type moon = assembly.GetType("PlantsPlus.Core.NightRoofMoon", true)!;
    if (moon.GetField("moonLight", BindingFlags.NonPublic | BindingFlags.Instance)?.FieldType.Name != "NightRoofMoonLight" ||
        moon.GetMethod("FindNativeMoonSprite", BindingFlags.NonPublic | BindingFlags.Static) != null)
        throw new Exception("Legacy moon icon path remains");
    Console.WriteLine("PASS: embedded Night Roof bundle matches author SHA256; runtime uses isolated native-light adapter.");
    return;
}
Type? supportedFusion = assembly.GetType("PlantsPlus.Core.NightRoofSupportedFusion");
if (supportedFusion != null)
{
    MethodInfo resultMethod = supportedFusion.GetMethod("Result", BindingFlags.NonPublic | BindingFlags.Static)!;
    MethodInfo roofScene = supportedFusion.GetMethod("IsRoofScene", BindingFlags.NonPublic | BindingFlags.Static)!;
    for (int scene = -1; scene < 100; scene++)
        if ((bool)roofScene.Invoke(null, new object[] { scene })! != (scene == 4 || scene == 5))
            throw new Exception("Unexpected roof scene scope.");
    Assembly game = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3], "Assembly-CSharp.dll"));
    Type plantType = game.GetType("Il2Cpp.PlantType", true)!;
    int sun = (int)plantType.GetField("SunFlower")!.GetRawConstantValue()!;
    int electric = (int)plantType.GetField("ElectricOnion")!.GetRawConstantValue()!;
    foreach (var pair in new[] { (sun, 6041), (electric, 6037), (6024, 6039) })
        foreach (var order in new[] { (6035, pair.Item1), (pair.Item1, 6035) })
            if ((int)resultMethod.Invoke(null, new object[] { order.Item1, order.Item2 })! != pair.Item2)
                throw new Exception("Supported fusion order mismatch.");
    foreach (var order in new[] { (27, sun), (sun, 27), (27, 6035), (6035, 27), (1184, sun), (6032, 6035) })
        if ((int)resultMethod.Invoke(null, new object[] { order.Item1, order.Item2 })! != -1)
            throw new Exception("Support pot/unrelated pair intercepted.");
    Console.WriteLine("PASS: supported fusion mapping works in both orders; pots and four-parent recipe excluded.");
}
Type? roofSupport = assembly.GetType("PlantsPlus.Core.NightRoofBounceSupport");
if (roofSupport != null && roofSupport.GetMethod("IsFamily", BindingFlags.NonPublic | BindingFlags.Static) is MethodInfo family)
{
    int[] expected = { 6035, 6036, 6037, 6039, 6041, 6058 };
    for (int id = -1; id <= 7000; id++)
        if ((bool)family.Invoke(null, new object[] { id })! != expected.Contains(id))
            throw new Exception("Unexpected Night Roof support policy for ID " + id);
    Console.WriteLine("PASS: Night Roof support allowlist covers exactly Bounce and its five fusions.");
}
if (args.Length > 2 && (args[2] == "--jit-fusion" || args[2] == "--jit-roof" || args[2] == "--jit-tachyon" || args[2] == "--jit-pair" || args[2]=="--jit-reworks" || args[2]=="--jit-iceberg" || args[2]=="--jit-startup" || args[2]=="--jit-mini" || args[2]=="--jit-zombillager" || args[2]=="--jit-reward" || args[2]=="--jit-final"))
{
    // Install one harmless managed-only fixture hook to activate the same
    // MonoMod JIT hook, without patching or invoking any native game method.
    Assembly harmonyAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[2], "0Harmony.dll"));
    Type harmonyType = harmonyAssembly.GetType("HarmonyLib.Harmony", true)!;
    Type harmonyMethodType = harmonyAssembly.GetType("HarmonyLib.HarmonyMethod", true)!;
    object harmony = Activator.CreateInstance(harmonyType, "PlantsPlus.OfflineFusionJitFixture")!;
    object prefix = Activator.CreateInstance(harmonyMethodType,
        new object[] { typeof(FusionJitFixture).GetMethod("Prefix")! })!;
    MethodInfo patch = harmonyType.GetMethods().Where(m => m.Name == "Patch" &&
        m.GetParameters()[0].ParameterType == typeof(MethodBase) &&
        m.GetParameters().Length > 1 && m.GetParameters()[1].ParameterType == harmonyMethodType)
        .OrderBy(m => m.GetParameters().Length).First();
    object?[] patchArgs = new object?[patch.GetParameters().Length];
    patchArgs[0] = typeof(FusionJitFixture).GetMethod("Target")!;
    patchArgs[1] = prefix;
    patch.Invoke(harmony, patchArgs);
    Console.WriteLine("Managed fixture detour active; no game patches installed.");
    if(args[2]=="--jit-final")
    {
        int prepared=0;
        foreach(var type in assembly.GetTypes().Where(t=>t.FullName!.StartsWith("PlantsPlus.Core.FinalPea") || t.Namespace=="PlantsPlus.Core.Shop" || t.FullName.StartsWith("PlantsPlus.Core.Shop.RecipeShop+")))
            foreach(var method in type.GetMethods(BindingFlags.DeclaredOnly|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static))
                if(!method.ContainsGenericParameters&&method.GetMethodBody()!=null)
                {
                    System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);prepared++;
                    var il=method.GetMethodBody()!.GetILAsByteArray()!;
                    for(int i=0;i+4<il.Length;i++)if(il[i] is 0x28 or 0x6f)
                    {
                        MethodBase? call;try{call=method.Module.ResolveMethod(BitConverter.ToInt32(il,i+1));}catch(ArgumentException){continue;}
                        if(call is MethodInfo m&&m.IsGenericMethod&&!m.ContainsGenericParameters)System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle);
                    }
                }
        Console.WriteLine($"PASS: {prepared} final pea/shop helpers and closed generic native adapters JIT-prepared under managed detour. No game calls.");return;
    }
    if(args[2]=="--jit-reward")
    {
        int prepared=0;
        foreach(var type in assembly.GetTypes().Where(t=>t.Namespace=="PlantsPlus.Core.Adventure" ||
            t.Name is "ModdedMushroomPricing" or "NightRoofAvailability" or "NightRoofCardPolicy"))
            foreach(var method in type.GetMethods(BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly))
                if(!method.ContainsGenericParameters && method.GetMethodBody()!=null)
                {System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);prepared++;}
        if(prepared<15)throw new Exception("Missing reward methods");
        var cards=assembly.GetType("PlantsPlus.Core.NightRoofCards",true)!;
        foreach(string name in new[]{"ConfigureNormalCard","MatchNativeCardRects","ApplyCardSkin","NormalizeNormalCardContainer","RepairCardsAfterCustomizeLibCreation"})
            System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(cards.GetMethod(name,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)!.MethodHandle);
        Console.WriteLine($"PASS: {prepared} plant reward methods compiled under managed detour. No native game/UI execution.");
        return;
    }
    if(args[2]=="--jit-zombillager")
    {
        int prepared=0;
        foreach(var type in assembly.GetTypes().Where(t=>t.FullName!.StartsWith("PlantsPlus.Zombies.")))
            foreach(var method in type.GetMethods(BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly))
                if(!method.ContainsGenericParameters&&method.GetMethodBody()!=null){System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);prepared++;}
        foreach(var register in assembly.GetType("PlantsPlus.Zombies.FootballZombillagerBootstrap",true)!.GetMethods(BindingFlags.NonPublic|BindingFlags.Static))
        {
        var il=register.GetMethodBody()!.GetILAsByteArray()!;
        for(int i=0;i+4<il.Length;i++)if(il[i] is 0x28 or 0x6f)
        {
            MethodBase? called;try{called=register.Module.ResolveMethod(BitConverter.ToInt32(il,i+1));}catch(ArgumentException){continue;}
            if(called is MethodInfo method&&method.IsGenericMethod&&!method.ContainsGenericParameters)System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);
        }
        }
        Console.WriteLine($"PASS: {prepared} zombie helpers and closed native registration/asset adapters prepared with managed detour active. No registration or game calls invoked.");
        return;
    }
    if(args[2]=="--jit-mini")
    {
        var finish=assembly.GetType("PlantsPlus.Core.TrioWeeds",true)!.GetMethod("Finish",BindingFlags.Static|BindingFlags.NonPublic)!;
        var finishIL=finish.GetMethodBody()!.GetILAsByteArray()!;bool queued=false;
        for(int i=0;i+4<finishIL.Length;i++)if(finishIL[i] is 0x28 or 0x6f)
        {
            MethodBase? called;try{called=finish.Module.ResolveMethod(BitConverter.ToInt32(finishIL,i+1));}catch(ArgumentException){continue;}
            if(called?.Name=="Mini" || called?.Name=="Spawn" || called?.DeclaringType?.FullName=="UnityEngine.Object"&&called.Name=="Instantiate")throw new Exception("Attack callback still compiles the mini spawn inline; expected primitive queue handoff only.");
            if(called?.DeclaringType?.FullName=="PlantsPlus.Plants.MiniSquashWork"&&called.Name=="Queue")queued=true;
        }
        if(!queued)throw new Exception("Attack callback does not enqueue a deferred mini");
        var work=assembly.GetType("PlantsPlus.Plants.MiniSquashWork",true)!;
        var miniPath=work.GetMethod("Spawn",BindingFlags.Static|BindingFlags.NonPublic)!;
        if(miniPath.GetParameters().Any(p=>p.ParameterType!=typeof(int)&&p.ParameterType!=typeof(float)))throw new Exception("Mini spawn must use primitive request data, not a live Caltrop argument");
        var miniIL=miniPath.GetMethodBody()!.GetILAsByteArray()!;
        Console.WriteLine("Preparing deferred spawn boundary: "+miniPath);
        System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(miniPath.MethodHandle);
        for(int i=0;i+4<miniIL.Length;i++)if(miniIL[i] is 0x28 or 0x6f)
        {
            MethodBase? called;try{called=miniPath.Module.ResolveMethod(BitConverter.ToInt32(miniIL,i+1));}catch(ArgumentException){continue;}
            Console.WriteLine("Mini boundary: "+called?.DeclaringType?.FullName+"."+called);
            if(called!=null&&!called.ContainsGenericParameters)System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(called.MethodHandle);
        }
        bool isolatedClone=false;
        for(int i=0;i+4<miniIL.Length;i++)if(miniIL[i] is 0x28 or 0x6f)
        {
            MethodBase? called;try{called=miniPath.Module.ResolveMethod(BitConverter.ToInt32(miniIL,i+1));}catch(ArgumentException){continue;}
            if(called?.DeclaringType?.FullName=="UnityEngine.Object"&&called.Name=="Instantiate")throw new Exception("Mini crash path still compiles Unity's generic/value-type Instantiate wrapper. Use the isolated native clone boundary.");
            if(called?.DeclaringType?.FullName=="PlantsPlus.Plants.NativeMiniSquash"&&called.Name=="Clone")isolatedClone=true;
        }
        if(!isolatedClone)throw new Exception("Native mini clone boundary is not wired to the failing path");
        var cloneBridge=assembly.GetType("PlantsPlus.Plants.NativeMiniSquash",true)!;
        string cloneField=(string)cloneBridge.GetField("CloneField",BindingFlags.NonPublic|BindingFlags.Static)!.GetRawConstantValue()!;
        var unityCore=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"UnityEngine.CoreModule.dll"));
        if(unityCore.GetType("UnityEngine.Object",true)!.GetField(cloneField,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static)==null)throw new Exception("Native clone metadata mismatch");
        System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(cloneBridge.GetMethod("Clone",BindingFlags.Static|BindingFlags.NonPublic)!.MethodHandle);
          foreach(var type in new[]{work,cloneBridge,assembly.GetType("PlantsPlus.Plants.MiniSquashRunner",true)!,assembly.GetType("PlantsPlus.Plants.MiniSpawnQueue",true)!})
            foreach(var method in type.GetMethods(BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly))
                if(!method.ContainsGenericParameters)System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);
        Console.WriteLine("PASS: attack only enqueues; primitive deferred spawn, relay and native clone bridge prepared with detour; no native calls or gameplay reproduction.");
        return;
    }
    if(args[2]=="--jit-startup")
    {
        var registrar=assembly.GetType("PlantsPlus.Core.PlantRegister",true)!;
        var flags=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
        var registerBambNut=registrar.GetMethod("RegisterBambNut",flags)!;
        Console.WriteLine("Preparing exact reported startup frame: "+registerBambNut);
        System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(registerBambNut.MethodHandle);
        var nativeStartup=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
        var bamboo=nativeStartup.GetType("Il2Cpp.Bamboo",true)!;
        foreach(var method in registrar.GetMethods(flags))
        {
            if(method.ContainsGenericParameters)
            {
                if(method.GetGenericArguments().Length!=1)continue;
                var closed=method.MakeGenericMethod(bamboo);
                Console.WriteLine("Preparing native Bamboo registration helper: "+closed);
                System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(closed.MethodHandle);
            }
            else if(method.GetMethodBody()!=null)
                System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);
        }
        Console.WriteLine("PASS: reported Bambnut startup frame and registration helpers JIT-prepared with MonoMod active; native registration not invoked.");
        return;
    }
    if(args[2]=="--jit-iceberg")
    {
        Type iceberg=assembly.GetType("PlantsPlus.Plants.IcebergShroom",true)!;
        var apply=iceberg.GetMethod("ApplyEnhancedFreeze",BindingFlags.NonPublic|BindingFlags.Static)!;
        System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(apply.MethodHandle);
        Console.WriteLine("Prepared original explosion path; native calls not invoked.");
        byte[] il=apply.GetMethodBody()!.GetILAsByteArray()!;
        for(int i=0;i+4<il.Length;i++) if(il[i] is 0x28 or 0x6f)
        {
            MethodBase? called;
            try {called=apply.Module.ResolveMethod(BitConverter.ToInt32(il,i+1));} catch(ArgumentException){continue;}
            if(called?.Name=="TakeDamage" && called.DeclaringType?.FullName=="Il2Cpp.Entity")
                throw new Exception("Explosion path still compiles the generated Entity.TakeDamage call site implicated in the runtime JIT crash.");
        }
        var allPlans=(IEnumerable)assembly.GetType("PlantsPlus.Core.MetadataPatchBootstrap",true)!
            .GetMethod("ReadPlan",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,new object[]{assembly})!;
        bool visible=false;
        foreach(object plan in allPlans)
        {
            var target=(MethodInfo)plan.GetType().GetProperty("Target")!.GetValue(plan)!;
            string source=(string)plan.GetType().GetProperty("Source")!.GetValue(plan)!;
            if(source=="PlantsPlus.Core.NativeFusionReworks+VisibleAlmanac" && target.Name=="UpdateText" &&
                target.DeclaringType!.Name=="AlmanacPlantWindow" && plan.GetType().GetProperty("Postfix")!.GetValue(plan)!=null) visible=true;
        }
        if(!visible) throw new Exception("Rework text must project to the visible Almanac after translator UpdateText, not only the native data cache.");
        Type damageBridge=assembly.GetType("PlantsPlus.Plants.NativeIcebergDamage",true)!;
        string damageField=(string)damageBridge.GetField("DamageField",BindingFlags.NonPublic|BindingFlags.Static)!.GetRawConstantValue()!;
        Type nativeEntity=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll")).GetType("Il2Cpp.Entity",true)!;
        if(nativeEntity.GetField(damageField,BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static)==null)
            throw new Exception("Native damage MethodInfo field changed");
        foreach(var type in new[]{iceberg,assembly.GetType("PlantsPlus.Plants.NativeIcebergDamage",true)!,assembly.GetType("PlantsPlus.Core.NativeFusionReworks",true)!})
            foreach(var item in new[]{type}.Concat(type.GetNestedTypes(BindingFlags.NonPublic)))
                foreach(var method in item.GetMethods(BindingFlags.DeclaredOnly|BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic))
                    if(!method.ContainsGenericParameters) System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);
        Console.WriteLine("PASS: Iceberg damage bridge, effect callbacks and visible Almanac route; no game calls invoked.");
        return;
    }
    if(args[2]=="--jit-reworks")
    {
        Assembly native=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3],"Assembly-CSharp.dll"));
        var expected=new Dictionary<string,(string,string)>
        {
            ["IceDamage"]=("Plant","PlantUpdate"),["IceCharges"]=("IcePot","Update"),
            ["GenericCrush"]=("Plant","Crashed"),["PotCrush"]=("Pot","Crashed"),
            ["IronStun"]=("Squash","AttackZombie"),["BlizzardScope"]=("SnowMap","Freeze"),
            ["BlizzardImmunity"]=("FreezedPlant","FreezePlant"),["SunnyProduction"]=("ScaredySun","ProducerUpdate"),
            ["SunnyStore"]=("Producer","ProduceSun"),["StatsReady"]=("PlantDataManager","Init"),
            ["ClearBoard"]=("Board","OnDestroy"),
            ["VisibleAlmanac"]=("AlmanacPlantWindow","UpdateText"),
            ["VisibleAlmanacSelection"]=("AlmanacPlantWindow","SetPlant"),
            ["IronSpawnOwnership"]=("CreatePlant","SetPlant")
        };
        var reworkPlans=(IEnumerable)assembly.GetType("PlantsPlus.Core.MetadataPatchBootstrap",true)!
            .GetMethod("ReadPlan",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,new object[]{assembly})!;
        foreach(object plan in reworkPlans)
        {
            string source=(string)plan.GetType().GetProperty("Source")!.GetValue(plan)!;
            if(!source.StartsWith("PlantsPlus.Core.NativeFusionReworks+")) continue;
            string name=source.Split('+').Last();
            var target=(MethodInfo)plan.GetType().GetProperty("Target")!.GetValue(plan)!;
            if(target.DeclaringType!.FullName=="Il2Cpp.Plant" && target.Name=="DieEventMustExecute")
                throw new Exception("Unsafe native empty-body death hook can receive unrelated startup calls; no plant dereference allowed here.");
            if(!expected.Remove(name,out var route) || target.DeclaringType!.Name!=route.Item1 || target.Name!=route.Item2)
                throw new Exception("Unexpected fusion rework native route: "+source);
            if(name is "BlizzardScope" or "IceCharges" && plan.GetType().GetProperty("Finalizer")!.GetValue(plan)==null)
                throw new Exception("Native context must be restored even on exceptions: "+source);
        }
        if(expected.Count!=0) throw new Exception("Missing fusion rework routes: "+string.Join(",",expected.Keys));
        var ironImpact=assembly.GetType("PlantsPlus.Core.NativeFusionReworks+IronStun",true)!
            .GetMethod("Prefix",BindingFlags.Static|BindingFlags.NonPublic)!;
        byte[] ironIL=ironImpact.GetMethodBody()!.GetILAsByteArray()!;
        bool checkedIronStun=false;
        for(int i=6;i+4<ironIL.Length;i++) if(ironIL[i] is 0x28 or 0x6f)
        {
            MethodBase? called;
            try {called=ironImpact.Module.ResolveMethod(BitConverter.ToInt32(ironIL,i+1));}
            catch(ArgumentException){continue;}
            if(called?.DeclaringType?.FullName!="Il2Cpp.Zombie" || called.Name!="Buttered") continue;
            if(ironIL[i-1]!=0x16 || ironIL[i-6]!=0x22 || BitConverter.ToSingle(ironIL,i-5)!=3f)
                throw new Exception("Iron impact must request 3s native immobilization with sprite=false, not corn butter visuals.");
            checkedIronStun=true;
        }
        if(!checkedIronStun) throw new Exception("Iron impact immobilization call not audited.");
        if(Enum.IsDefined(native.GetType("Il2Cpp.PlantDamageAdder",true)!,-6140)) throw new Exception("Ice damage source collision");
        Type bridge=assembly.GetType("PlantsPlus.Plants.NativeProducerCycle",true)!;
        string field=(string)bridge.GetField("CycleField",BindingFlags.Static|BindingFlags.NonPublic)!.GetRawConstantValue()!;
        if(native.GetType("Il2Cpp.Producer",true)!.GetField(field,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)==null)
            throw new Exception("Base Producer metadata changed");
        foreach(string name in new[]{"PlantsPlus.Core.NativeFusionReworks","PlantsPlus.Plants.NativeProducerCycle","PlantsPlus.Plants.SunnyReserve","PlantsPlus.Plants.FusionReworkRules","PlantsPlus.Plants.ReworkCompatibility"})
        {
            Type helper=assembly.GetType(name,true)!;
            foreach(Type type in new[]{helper}.Concat(helper.GetNestedTypes(BindingFlags.NonPublic)))
                foreach(var method in type.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly))
                    if(!method.ContainsGenericParameters) System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);
        }
        Console.WriteLine("PASS: fourteen native rework/UI/spawn routes, unsafe empty death hook absent, exception cleanup, damage source, base Producer metadata and all rework method bodies prepared under managed detour; no native game methods invoked.");
        return;
    }
    if (args[2] == "--jit-pair")
    {
        foreach (string name in new[] { "PlantsPlus.Core.PairPlantsBootstrap", "PlantsPlus.Core.PairPlantStatsReady", "PlantsPlus.Core.RepeatatoShots", "PlantsPlus.Core.SprucePotBonus", "PlantsPlus.Core.CustomSpecialLayers", "PlantsPlus.Core.CustomSpecialLayerCheckBox", "PlantsPlus.Core.CustomSpecialLayerCanPlace" })
        {
            Type helper = assembly.GetType(name, true)!;
            foreach (Type type in new[] { helper }.Concat(helper.GetNestedTypes(BindingFlags.NonPublic)))
                foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                    System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);
        }
        Console.WriteLine("PASS: pair-plant helpers and nested callback bodies JIT prepared under managed detour; no native methods invoked.");
        return;
    }
    if (args[2] == "--jit-tachyon")
    {
        foreach (string name in new[] { "PlantsPlus.Plants.TachyonCombat", "PlantsPlus.Core.TachyonColliderBootstrap", "PlantsPlus.Core.TachyonDamageCreditPatch", "PlantsPlus.Core.UltimizerSandbox" })
            foreach (var method in assembly.GetType(name, true)!.GetMethods(BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);
                Console.WriteLine("Prepared (not invoked): " + name + "." + method.Name);
            }
        if (args.Contains("--ray-wrappers"))
        {
            var unity = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3], "UnityEngine.CoreModule.dll"));
            foreach (var entry in new[] { ("UnityEngine.Vector3", "MoveTowards"), ("UnityEngine.Color", "get_white"),
                ("UnityEngine.Transform", "TransformPoint"), ("UnityEngine.Transform", "InverseTransformPoint"),
                ("UnityEngine.LineRenderer", "GetPosition") })
                foreach (var method in unity.GetType(entry.Item1, true)!.GetMethods().Where(m => m.Name == entry.Item2))
                {
                    Console.WriteLine("Preparing generated wrapper (not invoking): " + method);
                    System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);
                }
        }
        Console.WriteLine("PASS: Tachyon helper bodies JIT-compiled with a managed detour active; no native game calls invoked.");
        return;
    }
    bool roof = args[2] == "--jit-roof";
    Type fusion = assembly.GetType(args.Length > 3 ? args[3] : roof ? "PlantsPlus.Core.RoofFusionWork" : "PlantsPlus.Plants.BumpingFusionWork", true)!;
    foreach (string name in roof ? new[] { "Tick", "Observe", "Queue" } : new[] { "RemoveIngredients", "CreateResult" })
    {
        MethodInfo method = fusion.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)!;
        Console.WriteLine("Preparing managed JIT (not invoking): " + method);
        System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);
    }
    Type? removal = assembly.GetType("PlantsPlus.Plants.BumpingIngredientRemoval");
    if (removal != null)
    {
        MethodInfo bridge = removal.GetMethod("ByMix", BindingFlags.NonPublic | BindingFlags.Static)!;
        System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(bridge.MethodHandle);
        Console.WriteLine("PASS: native ByMix bridge JIT-compiled (not invoked).");
    }
    Console.WriteLine("PASS: fusion helper bodies JIT-compiled without invoking game methods.");
    return;
}
Type? bumpingRunner = assembly.GetType("PlantsPlus.Plants.BumpingFusionRunner");
Type? nativeRemoval = assembly.GetType("PlantsPlus.Plants.BumpingIngredientRemoval");
if (nativeRemoval != null)
{
    Assembly gameMetadata = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3], "Assembly-CSharp.dll"));
    Type plantMetadata = gameMetadata.GetType("Il2Cpp.Plant", true)!;
    string fieldName = (string)nativeRemoval.GetField("DieField", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;
    FieldInfo field = plantMetadata.GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)!;
    MethodInfo die = plantMetadata.GetMethod("Die")!;
    if (field == null || field.FieldType != typeof(IntPtr) || !die.IsVirtual || die.ReturnType != typeof(void) ||
        die.GetParameters().Length != 1 || Enum.GetUnderlyingType(die.GetParameters()[0].ParameterType) != typeof(int))
        throw new Exception("Native Plant.Die ABI does not match the removal bridge.");
    Console.WriteLine("PASS: native ByMix field and virtual int-enum/void signature match installed metadata (no pointers read).");
}
if (bumpingRunner != null)
{
    foreach (string helper in new[] { "TryQueue", "Queue" })
    {
        MethodInfo method = bumpingRunner.GetMethod(helper, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)!;
        if (!method.GetCustomAttributesData().Any(a =>
            a.AttributeType.FullName == "Il2CppInterop.Runtime.Attributes.HideFromIl2CppAttribute"))
            throw new Exception("Managed fusion helper exposed to IL2CPP: " + helper);
    }
    MethodInfo update = bumpingRunner.GetMethod("Update")!;
    if (update.GetCustomAttributesData().Any(a =>
        a.AttributeType.FullName == "Il2CppInterop.Runtime.Attributes.HideFromIl2CppAttribute"))
        throw new Exception("Fusion runner Update must remain a native lifecycle callback.");
    Type work = assembly.GetType("PlantsPlus.Plants.BumpingFusionWork", true)!;
    if (work.BaseType != typeof(object) || bumpingRunner.GetNestedTypes(BindingFlags.NonPublic).Length != 0 ||
        bumpingRunner.GetFields(BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Length != 0)
        throw new Exception("Injected runner still owns fusion state.");
    foreach (string helper in new[] { "RemoveIngredients", "CreateResult" })
    {
        if (bumpingRunner.GetMethod(helper, BindingFlags.NonPublic | BindingFlags.Static) != null)
            throw new Exception("Fusion helper remains on injected type.");
        MethodInfo method = work.GetMethod(helper, BindingFlags.NonPublic | BindingFlags.Static)!;
        if (!method.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(int), typeof(int) }))
            throw new Exception("Fusion helper has a non-primitive signature.");
    }
    Console.WriteLine("PASS: injected runner has no fusion state/helpers; managed service uses primitive coordinates.");
}
if (args.Length > 2)
{
    Assembly game = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3], "Assembly-CSharp.dll"));
    if (args[2] == "--types")
    {
        foreach (Type type in game.GetTypes())
            if (System.Text.RegularExpressions.Regex.IsMatch(type.FullName!, args[3])) Console.WriteLine(type.FullName);
        return;
    }
    if (args[2] == "--methods")
    {
        foreach (Type type in game.GetTypes())
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                if (System.Text.RegularExpressions.Regex.IsMatch(method.Name, args[3]))
                    Console.WriteLine(type.FullName + ": " + method);
        return;
    }
    foreach (string typeName in args.Skip(2))
    {
        Type type = game.GetType("Il2Cpp." + typeName, false) ?? game.GetType(typeName, true)!;
        foreach (var member in type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            Console.WriteLine(typeName + ": " + member +
                (member is FieldInfo f && f.IsLiteral ? " = " + f.GetRawConstantValue() : ""));
    }
    return;
}
Type bootstrap = assembly.GetType("PlantsPlus.Core.MetadataPatchBootstrap", true)!;
Type? nightSurvival = assembly.GetType("PlantsPlus.Core.NightRoofSurvival");
if (nightSurvival != null)
{
    Type nativeSurvival = AssemblyLoadContext.Default.LoadFromAssemblyPath(
        Path.Combine(dirs[3], "Assembly-CSharp.dll")).GetType("Il2Cpp.SurvivalLevel", true)!;
    foreach (string field in new[] { "Normal", "Hard", "Endless" })
    {
        int id = (int)nightSurvival.GetField(field, BindingFlags.Static | BindingFlags.NonPublic)!.GetRawConstantValue()!;
        if (Enum.IsDefined(nativeSurvival, id)) throw new Exception("Night Roof survival ID collision: " + id);
    }
    Console.WriteLine("PASS: Night Roof survival IDs do not replace native survival IDs.");
}
Type? bamboom = assembly.GetType("PlantsPlus.Plants.Bamboom");
Type? tachyon = assembly.GetType("PlantsPlus.Plants.TachyonCollider");
if (tachyon != null)
{
    int id = (int)tachyon.GetField("ID")!.GetRawConstantValue()!;
    Assembly native = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dirs[3], "Assembly-CSharp.dll"));
    if (Enum.IsDefined(native.GetType("Il2Cpp.PlantType", true)!, id)) throw new Exception("Tachyon native ID collision");
    if (tachyon.GetFields(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Length != 0)
        throw new Exception("Injected Tachyon component owns managed combat state");
    foreach (var name in new[] { "UltimateLanternSplit", "UltimateCactus" })
        if (!Enum.IsDefined(native.GetType("Il2Cpp.PlantType", true)!, name)) throw new Exception("Missing parent " + name);
    using var resource = assembly.GetManifestResourceStream("PlantsPlus.Resources.AssetBundles.tachyon_collider")!;
    if (resource == null || resource.Length != 2290026) throw new Exception("Missing/truncated Tachyon bundle");
    Console.WriteLine("PASS: Tachyon ID " + id + " is free, parent IDs exist, full bundle embedded, injected component has no managed combat state.");
}
Type? solstice = assembly.GetType("PlantsPlus.Plants.SolsticeShroom");
if (solstice != null)
{
    int id = (int)solstice.GetField("ID")!.GetRawConstantValue()!;
    Type nativePlants = AssemblyLoadContext.Default.LoadFromAssemblyPath(
        Path.Combine(dirs[3], "Assembly-CSharp.dll")).GetType("Il2Cpp.PlantType", true)!;
    if (Enum.IsDefined(nativePlants, id)) throw new Exception("Solstice-shroom ID collision: " + id);
    Console.WriteLine("PASS: Solstice-shroom ID " + id + " is not a native plant ID.");
}
if (bamboom != null)
{
    int id = (int)bamboom.GetField("ID")!.GetRawConstantValue()!;
    Type nativePlants = AssemblyLoadContext.Default.LoadFromAssemblyPath(
        Path.Combine(dirs[3], "Assembly-CSharp.dll")).GetType("Il2Cpp.PlantType", true)!;
    if (Enum.IsDefined(nativePlants, id)) throw new Exception("Bamboom ID collides with native plant: " + id);
    Console.WriteLine("PASS: Bamboom ID " + id + " is not a native plant ID.");
}
var plans = (IEnumerable)bootstrap.GetMethod("ReadPlan", BindingFlags.Static | BindingFlags.NonPublic)!
    .Invoke(null, new object[] { assembly })!;
int groups = 0, installed = 0;
foreach (object plan in plans)
{
    groups++;
    foreach (string slot in new[] { "Prefix", "Postfix", "Finalizer" })
        if (plan.GetType().GetProperty(slot)!.GetValue(plan) != null) installed++;
}
int declared = 0;
foreach (Type type in assembly.GetTypes())
    foreach (MethodInfo method in type.GetMethods(BindingFlags.Static | BindingFlags.Public |
        BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        if (method.GetCustomAttributesData().Any(a => a.AttributeType.FullName is
            "HarmonyLib.HarmonyPrefix" or "HarmonyLib.HarmonyPostfix" or "HarmonyLib.HarmonyFinalizer") ||
            (type.GetCustomAttributesData().Any(a => a.AttributeType.FullName == "HarmonyLib.HarmonyPatch") &&
             method.Name is "Prefix" or "Postfix" or "Finalizer")) declared++;
if (installed != declared || groups == 0)
    throw new Exception($"Patch count mismatch: {installed} planned, {declared} declared.");
Console.WriteLine($"PASS: {declared} patch methods in {groups} groups; all targets resolved, no patches applied.");

public static class FusionJitFixture
{
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public static int Target() => 1;
    public static bool Prefix() => true;
}
