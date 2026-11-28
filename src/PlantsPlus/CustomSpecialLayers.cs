using System;
using CustomizeLib.MelonLoader;
using Il2Cpp;
using Il2CppPlaceRule;
using PlantsPlus.Plants;
using HarmonyLib;
using System.Collections.Generic;

namespace PlantsPlus.Core
{
    internal static class CustomSpecialLayers
    {
        private static int LayerOf(PlantType type) => TypeMgr.IsPot(type) ? 3 :
            TypeMgr.IsPumpkin(type) ? 2 : TypeMgr.FlyingPlants(type) ? 4 : 0;

        [HarmonyPatch(typeof(PlaceManager),nameof(PlaceManager.GetLayer))]
        private static class NativeLayer
        {
            [HarmonyPostfix]private static void Postfix(PlantType __0,ref Layer __result)
            {
                bool custom=CustomCore.CustomPlantTypes.Contains(__0);
                if(custom)__result=(Layer)SpecialLayerCatalog.ResolveLayer((int)__result,true,LayerOf(__0));
            }
        }

        internal static void Enforce(int column, int row, PlantType seed, ref bool allowed)
        {
            if (!allowed || Board.Instance == null) return;
            int layer = LayerOf(seed);
            if (layer == 0) return;
            bool customSeed = CustomCore.CustomPlantTypes.Contains(seed);
            // Read actual living occupants, not only the native layer cache:
            // a custom plant may have been indexed before classification sync.
            var occupants = Lawnf.Get1x1Plants(column, row);
            for (int i = 0; occupants != null && i < occupants.Count; i++)
            {
                Plant plant = occupants[i];
                if (plant == null || plant.dying || plant.thePlantHealth <= 0) continue;
                bool custom = customSeed || CustomCore.CustomPlantTypes.Contains(plant.thePlantType);
                int otherLayer = LayerOf(plant.thePlantType);
                if (!custom || layer != otherLayer) continue;
                bool fusion = MixData.TryGetMix(plant.thePlantType, seed, out _, true);
                allowed = SpecialLayerOccupancy.Allow(allowed, layer, otherLayer, custom, fusion);
                if (!allowed) return;
            }
        }
        internal static void OnGameInit()
        {
            // Current native placement/BoardGrid code reads TypeData directly.
            // Legacy TypeMgr detours alone do not populate those collections.
            // Synchronize before any board or placement-rule cache is built.
            try
            {
                int added = SpecialLayerCatalog.Sync(CustomCore.CustomPlantTypes,
                    TypeMgr.IsPot, TypeMgr.IsPumpkin, TypeMgr.FlyingPlants,
                    TypeData.PotPlants.Add, TypeData.PumpkinPlants.Add, TypeData.FlyingPlants.Add);
                // Rebuild even if the category sets were already synchronized:
                // cached EmptyLayerRule objects may predate layer registration.
                PlaceManager.Reset();
                Plugin.Logger.LogInfo("[Custom layers] Native special-layer entries added = " + added);
            }
            catch (Exception error)
            {
                Plugin.Logger.LogError("[Custom layers] Native category synchronization failed: " + error);
            }
        }
    }

    internal static class CustomPotPlacementTrace
    {
        private static Board? boardSeen;
        private static readonly HashSet<string> seen = new();
        private static bool inspecting;
        internal static void Report(int column,int row,PlantType seed,bool nativeAllowed,bool finalAllowed,string entry)
        {
            var board=Board.Instance;
            if (inspecting || board == null || board.gridSystem == null) return;
            if (boardSeen != board) { boardSeen=board; seen.Clear(); }
            if (seen.Count >= 20) return;
            var plants=Lawnf.Get1x1Plants(column,row);
            bool customPot=false;
            for (int i=0; plants != null && i<plants.Count; i++)
                if (plants[i] != null && !plants[i].dying && TypeMgr.IsPot(plants[i].thePlantType) &&
                    CustomCore.CustomPlantTypes.Contains(plants[i].thePlantType)) { customPot=true; break; }
            if (!customPot) return;
            string key=entry+":"+(int)seed+":"+column+":"+row+":"+nativeAllowed+":"+finalAllowed;
            if (!seen.Add(key)) return;
            try
            {
                inspecting=true;
                var grid=board.gridSystem.GetGrid(column,row);
                if (grid == null) return;
                var contents=new List<string>();
                for (int i=0; plants != null && i<plants.Count; i++)
                {
                    var plant=plants[i]; if (plant == null || plant.dying) continue;
                    contents.Add((int)plant.thePlantType+"/layer="+PlaceManager.GetLayer(plant.thePlantType)+
                        "/tagPot="+plant.plantTag.potPlant+"/nativePot="+TypeData.PotPlants.Contains(plant.thePlantType));
                }
                var failed=new List<string>();
                var rules=PlaceManager.GetRules(seed);
                var collection=rules.Cast<Il2CppSystem.Collections.Generic.IReadOnlyCollection<IPlantPlaceRule>>();
                for (int i=0; i<collection.Count; i++)
                {
                    var rule=rules[i];
                    if (!rule.Check(board,grid,seed))
                        failed.Add(rule.Cast<Il2CppSystem.Object>().GetIl2CppType().Name);
                }
                Plugin.Logger.LogWarning("[Custom pot placement] "+key+" | scene="+(int)board.sceneType+
                    " | potNum="+grid.potNum+" | seedLayer="+PlaceManager.GetLayer(seed)+
                    " | tile="+string.Join(",",contents)+" | rejected="+string.Join(",",failed));
            }
            catch (Exception error) { Plugin.Logger.LogWarning("[Custom pot placement] Diagnostic failed: "+error.Message); }
            finally { inspecting=false; }
        }
    }

    [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.CheckBox))]
    internal static class CustomSpecialLayerCheckBox
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix(int __0, int __1, PlantType __2, ref bool __result)
        {
            bool nativeAllowed=__result;
            CustomSpecialLayers.Enforce(__0, __1, __2, ref __result);
            CustomPotPlacementTrace.Report(__0,__1,__2,nativeAllowed,__result,"CheckBox");
        }
    }

    [HarmonyPatch(typeof(PlaceManager), nameof(PlaceManager.CanPlace))]
    internal static class CustomSpecialLayerCanPlace
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix(int __0, int __1, PlantType __2, ref bool __result)
        {
            bool nativeAllowed=__result;
            CustomSpecialLayers.Enforce(__0, __1, __2, ref __result);
            CustomPotPlacementTrace.Report(__0,__1,__2,nativeAllowed,__result,"CanPlace");
        }
    }
}
