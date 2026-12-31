using HarmonyLib;
using Il2Cpp;

namespace PlantsPlus.Core
{
    internal static class NightRoofAvailability
    {
        internal static bool IsStarter(PlantType type) => type == PlantType.ElectricOnion ||
            (int)type == Plants.Stormion.ID || type == Plants.MoonBloomBootstrap.Kind ||
            (int)type == Plants.BorealOrchid.BorealOrchidID ||
            (int)type == Plants.LobShroom.ID || (int)type == Plants.BounceShroom.ID || Plants.NightRoofNewPlants.IsStarter(type);

        internal static bool ProgressUnlocked
        {
            get
            {
                bool roofComplete=GameAPP.LevelCompletion?.IsCompleted(LevelType.Advanture,45)??false;
                if(GameAPP.theBoardType==LevelType.NewAdvanture && AdvantureConfig.data!=null)
                    roofComplete=(AdvantureConfig.data.levelCompleted?.Contains(AdvantureLevel.Roof6)??false) ||
                        (AdvantureConfig.data.levelCompletedHard?.Contains(AdvantureLevel.Roof6)??false);
                return NightRoofCardPolicy.Unlocked(roofComplete);
            }
        }

        // Adventure's mission/plant progression gate is separate from the
        // generic PlantDataManager unlock flag already repaired by this mod.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AdvantureConfig), nameof(AdvantureConfig.CheckPlantUnlock))]
        private static void Unlock(PlantType plantType, ref bool __result)
        {
            if (IsStarter(plantType)) __result = ProgressUnlocked;
        }

        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.IsUnlocked))]
        private static void CachedUnlock(PlantType plantType,ref bool __result)
        {if(IsStarter(plantType))__result=ProgressUnlocked;}

        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        [HarmonyPatch(typeof(CardUI), "LevelLim")]
        private static void LevelLimit(CardUI __instance)
        {
            if (!IsStarter(__instance.thePlantType) || __instance.onCardBank ||
                SeedLibrary.Instance == null || Board.Instance == null ||
                Board.Instance.boardTag.evolutionWar ||
                (GameAPP.theBoardType != LevelType.Advanture &&
                 GameAPP.theBoardType != LevelType.NewAdvanture &&
                 GameAPP.theBoardType != LevelType.Survival)) return;
            __instance.isAvailable = ProgressUnlocked;
            __instance.disabled = !ProgressUnlocked;
        }
    }
}
