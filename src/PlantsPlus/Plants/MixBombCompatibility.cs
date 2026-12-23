using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;

namespace PlantsPlus.Core
{
    // CustomizeLib 4.2.0-ml.1's MixBombPatch enters multiple nested LINQ
    // specializations over generated Il2Cpp proxies even when the custom
    // recipe dictionary is empty. On the real MelonLoader/MonoMod host this
    // was observed to terminate the CLR before the native fusion could run.
    // Replace that exact prefix, never the game's MixBomb.AttributeEvent.
    internal static class MixBombCompatibility
    {
        private const string SourceType="CustomizeLib.MelonLoader.MixBombPatch";
        private static bool nativePathLogged;
        private static bool installed;

        internal static bool Install()
        {
            var target=AccessTools.DeclaredMethod(typeof(MixBomb),"AttributeEvent",Type.EmptyTypes);
            var declaring=typeof(CustomCore).Assembly.GetType(SourceType,false);
            var obsolete=declaring==null?null:AccessTools.DeclaredMethod(declaring,"Prefix",new[]{typeof(MixBomb)});
            var replacement=AccessTools.DeclaredMethod(typeof(MixBombCompatibility),nameof(Prefix),new[]{typeof(Plant)});
            if(target==null||obsolete==null||replacement==null)
            {
                Plugin.Logger.LogWarning("[MixBomb Compatibility] Exact CustomizeLib prefix signature not present; no external patch changed.");
                return false;
            }

            var info=HarmonyLib.Harmony.GetPatchInfo(target);
            Patch? old=null;
            bool foundReplacement=false;
            if(info!=null)
                foreach(var p in info.Prefixes)
                {
                    if(p.PatchMethod==obsolete)old=p;
                    if(p.PatchMethod==replacement)foundReplacement=true;
                }
            if(old==null)
            {
                if(foundReplacement){installed=true;return true;}
                Plugin.Logger.LogWarning("[MixBomb Compatibility] Original prefix not installed at this stage; retry after CustomizeLib initialization.");
                return false;
            }

            // Preserve the original registration owner, priority and ordering
            // metadata. Other prefixes/postfixes remain attached. Install our
            // replacement before removing the old method so an unsuccessful
            // install never silently removes the custom fusion extension.
            var harmony=new HarmonyLib.Harmony(old.owner);
            if(!foundReplacement)
                harmony.Patch(target,prefix:new HarmonyMethod{
                    method=replacement,priority=old.priority,before=old.before,after=old.after
                });
            harmony.Unpatch(target,obsolete);
            bool originalStillInstalled=false,newInstalled=false;
            info=HarmonyLib.Harmony.GetPatchInfo(target);
            if(info!=null)foreach(var p in info.Prefixes)
            {
                if(p.PatchMethod==obsolete)originalStillInstalled=true;
                if(p.PatchMethod==replacement)newInstalled=true;
            }
            installed=newInstalled&&!originalStillInstalled;
            if(installed)
                Plugin.Logger.LogInfo("[MixBomb Compatibility] Replaced only CustomizeLib.MixBombPatch.Prefix; original native event retained; custom recipes="+CustomCore.CustomMixBombFusions.Count);
            else
                Plugin.Logger.LogError("[MixBomb Compatibility] Prefix replacement verification FAILED; do not assume MixBomb is repaired.");
            return installed;
        }

        // Do not inline the custom-recipe implementation into the native-only
        // path: this path should not JIT any collection specialization that
        // enumerates plants or recipe actions unless custom entries exist.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool Prefix(Plant __instance)
        {
            if(__instance==null)return true;
            if(CustomCore.CustomMixBombFusions.Count==0)
            {
                if(!nativePathLogged)
                {
                    nativePathLogged=true;
                    Plugin.Logger.LogInfo("[MixBomb Compatibility] Empty custom registry: delegated native MixBomb AttributeEvent unchanged.");
                }
                return true;
            }
            return EvaluateCustom(__instance);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool EvaluateCustom(Plant bomb)
        {
            var board=bomb.board??Board.Instance;
            var centers=Snapshot(bomb.thePlantColumn,bomb.thePlantRow,board);
            bool triggered=false;
            for(int i=0;i<centers.Count;i++)
            {
                var center=centers[i];if(center==null)continue;
                // The old extension first snapshots matching keys for the
                // center and snapshots neighbor tiles once before firing any
                // action. Retain that ordering and random callback selection.
                var candidates=new List<(PlantType,PlantType,PlantType)>();
                foreach(var entry in CustomCore.CustomMixBombFusions)
                    if(entry.Key.Item2==center.thePlantType)candidates.Add(entry.Key);
                if(candidates.Count==0)continue;
                var left=Snapshot(bomb.thePlantColumn-1,bomb.thePlantRow,board);
                var right=Snapshot(bomb.thePlantColumn+1,bomb.thePlantRow,board);
                for(int j=0;j<candidates.Count;j++)
                {
                    var key=candidates[j];
                    if(!CustomCore.CustomMixBombFusions.TryGetValue(key,out var callbacks))continue;
                    var a=First(left,key.Item1);
                    var b=First(right,key.Item3);
                    bool matched=a!=null&&b!=null;
                    var actions=matched?callbacks.Item1:callbacks.Item2;
                    if(actions==null||actions.Count==0)continue;
                    var callback=actions[UnityEngine.Random.Range(0,actions.Count)];
                    if(callback==null)continue;
                    callback(a,center,b);
                    if(matched)triggered=true;
                }
            }
            if(triggered&&bomb!=null)bomb.Die(Plant.DieReason.Default);
            // Custom success retains the original extension's suppression
            // semantics; all native recipes/no match/fallback run vanilla.
            return !triggered;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static List<Plant> Snapshot(int column,int row,Board? board)
        {
            var result=new List<Plant>();
            if(board!=null&&(column<0||column>=board.columnNum||row<0||row>=board.rowNum))return result;
            var native=Lawnf.Get1x1Plants(column,row);
            if(native==null)return result;
            for(int i=0;i<native.Count;i++)
            {
                var p=native[i];if(p!=null)result.Add(p);
            }
            return result;
        }

        private static Plant? First(List<Plant> list,PlantType type)
        {
            for(int i=0;i<list.Count;i++)
            {
                var p=list[i];if(p!=null&&p.thePlantType==type)return p;
            }
            return null;
        }
    }
}

