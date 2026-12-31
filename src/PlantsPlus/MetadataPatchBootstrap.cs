using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace PlantsPlus.Core
{
    // Read declaration data without executing attribute constructors. In this
    // IL2CPP host the automatic attribute-instantiation scan can abort the CLR.
    internal static class MetadataPatchBootstrap
    {
        internal sealed record PatchPlan(MethodInfo Target, HarmonyMethod? Prefix,
            HarmonyMethod? Postfix, HarmonyMethod? Finalizer, string Source);

        internal static List<PatchPlan> ReadPlan(Assembly assembly)
        {
            var result = new List<PatchPlan>();
            foreach (Type type in assembly.GetTypes())
            {
                var classData = type.GetCustomAttributesData();
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Static |
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    var methodData = method.GetCustomAttributesData();
                    string? kind = methodData.Select(a => a.AttributeType.FullName)
                        .FirstOrDefault(n => n == "HarmonyLib.HarmonyPrefix" ||
                            n == "HarmonyLib.HarmonyPostfix" || n == "HarmonyLib.HarmonyFinalizer");
                    // Harmony also recognises convention-named methods in a
                    // patch class, without requiring an explicit marker.
                    if (kind == null && classData.Any(a => a.AttributeType.FullName == "HarmonyLib.HarmonyPatch"))
                        kind = method.Name switch {
                            "Prefix" => "HarmonyLib.HarmonyPrefix",
                            "Postfix" => "HarmonyLib.HarmonyPostfix",
                            "Finalizer" => "HarmonyLib.HarmonyFinalizer",
                            _ => null
                        };
                    if (kind == null) continue;
                    Type? declaringType = null;
                    string? methodName = null;
                    Type[]? parameters = null;
                    int priority = Priority.Normal;
                    foreach (CustomAttributeData attribute in classData.Concat(methodData))
                    {
                        string? name = attribute.AttributeType.FullName;
                        if (name == "HarmonyLib.HarmonyPriority")
                            priority = (int)attribute.ConstructorArguments[0].Value!;
                        if (name != "HarmonyLib.HarmonyPatch") continue;
                        foreach (CustomAttributeTypedArgument arg in attribute.ConstructorArguments)
                        {
                            if (arg.ArgumentType == typeof(Type)) declaringType = (Type)arg.Value!;
                            else if (arg.ArgumentType == typeof(string)) methodName = (string)arg.Value!;
                            else if (arg.ArgumentType == typeof(Type[]))
                                parameters = ((IEnumerable<CustomAttributeTypedArgument>)arg.Value!)
                                    .Select(item => (Type)item.Value!).ToArray();
                            else throw new NotSupportedException("Unsupported patch declaration: " + type.FullName);
                        }
                    }
                    if (declaringType == null || methodName == null)
                        throw new InvalidOperationException("Incomplete patch declaration: " + type.FullName);
                    MethodInfo target = AccessTools.Method(declaringType, methodName, parameters) ??
                        throw new MissingMethodException(declaringType.FullName, methodName);
                    // Do not use HarmonyMethod(MethodInfo): that constructor also
                    // imports instantiated attributes from the patch method.
                    var patch = new HarmonyMethod { method = method, priority = priority };
                    int index = result.FindIndex(p => p.Target == target && p.Source == type.FullName);
                    PatchPlan plan = index < 0 ? new PatchPlan(target, null, null, null, type.FullName!) : result[index];
                    plan = kind switch
                    {
                        "HarmonyLib.HarmonyPrefix" => plan with { Prefix = patch },
                        "HarmonyLib.HarmonyPostfix" => plan with { Postfix = patch },
                        _ => plan with { Finalizer = patch }
                    };
                    if (index < 0) result.Add(plan); else result[index] = plan;
                }
            }
            return result;
        }

        // New Odyssey gameplay hooks must not wrap native template probes
        // while GameAPP.Awake builds resources. Only the pure metadata hooks
        // (torch category and alternate filtering) remain active at startup.
        private static bool IsIceOdysseyGameplay(PatchPlan plan)
        {
            var source=plan.Source;
            if (!(source.StartsWith("PlantsPlus.Core.AuroraCabbageBootstrap+",StringComparison.Ordinal) ||
                  source.StartsWith("PlantsPlus.Core.SubzeroStarBootstrap+",StringComparison.Ordinal) ||
                  source.StartsWith("PlantsPlus.Core.GatlingTricepeaterBootstrap+",StringComparison.Ordinal) ||
                  source.StartsWith("PlantsPlus.Core.FrostriwoodBootstrap+",StringComparison.Ordinal))) return false;
            return !source.EndsWith("+TorchFamily",StringComparison.Ordinal) &&
                   !source.EndsWith("+OdysseyAltSelection",StringComparison.Ordinal);
        }
        private static List<PatchPlan> iceOdysseyGameplay = new();
        private static bool iceOdysseyGameplayAttempted;
        internal static void EnsureIceOdysseyGameplay()
        {
            if (iceOdysseyGameplayAttempted || Il2Cpp.GameAPP.theGameStatus!=Il2Cpp.GameStatus.InGame || Il2Cpp.Board.Instance==null) return;
            iceOdysseyGameplayAttempted=true;
            var harmony=new HarmonyLib.Harmony("PvZFusionPlus.IceOdysseyGameplay");
            int installed=0;
            foreach(var plan in iceOdysseyGameplay)
            {
                try
                {
                    harmony.Patch(plan.Target,prefix:plan.Prefix,postfix:plan.Postfix,finalizer:plan.Finalizer);
                    installed++;
                }
                catch(Exception e) { Plugin.Logger.LogError("[Ice Odyssey gameplay] Patch failed: "+plan.Source+" | "+e); }
            }
            Plugin.Logger.LogInfo("[Ice Odyssey gameplay] Installed "+installed+"/"+iceOdysseyGameplay.Count+" hooks on live board.");
        }

        internal static void Apply(Assembly assembly, bool afterPlantRegistration = false)
        {
            List<PatchPlan> plans = ReadPlan(assembly);
            if(afterPlantRegistration) iceOdysseyGameplay=plans.Where(IsIceOdysseyGameplay).ToList();
            var harmony = new HarmonyLib.Harmony("PvZFusionPlus.MetadataPatches");
            int applied = 0;
            foreach (PatchPlan plan in plans)
            {
                // Register native parent components before adding their new
                // feature hooks. Keep all established patches in their old phase.
                if (IsIceOdysseyGameplay(plan)) continue;
                if (Plants.V14FourPlantRules.DeferUntilRegistered(plan.Source) != afterPlantRegistration)
                    continue;
                Plugin.Logger.LogInfo("[Patch Init] " + plan.Source + " -> " +
                    plan.Target.DeclaringType!.FullName + "." + plan.Target.Name);
                harmony.Patch(plan.Target, prefix: plan.Prefix, postfix: plan.Postfix,
                    finalizer: plan.Finalizer);
                applied++;
            }
            Plugin.Logger.LogInfo("[Patch Init] Installed " + applied + " patch groups " +
                (afterPlantRegistration ? "after plant registration." : "before plant registration."));
        }
    }
}
