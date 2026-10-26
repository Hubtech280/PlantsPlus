using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;

namespace PlantsPlus.Core
{
    internal static class ModdedMushroomPricing
    {
        private static bool Mushroom(CardUI card)=>card!=null && NightRoofCardPolicy.Mushroom((int)card.thePlantType,
            CustomCore.TypeMgrExtra.IsPuff.Contains(card.thePlantType));
        internal static int Tax(CardUI card)
        {
            var board=Board.Instance;
            if(!Mushroom(card) || board==null || board.boardTag.isNight || board.boardTag.isIZ ||
                board.boardTag.customEdit || board.boardTag.allCards || board.boardTag.isConvey) return 0;
            return 75; // Native CardUI.Start's day surcharge, also doubled on Carbon Copy.
        }
        [HarmonyPostfix,HarmonyPatch(typeof(CardUI),"Start")]
        private static void Start(CardUI __instance)
        {
            int tax=Tax(__instance);
            if(tax>0 && !__instance.nightAddCost)
            {
                __instance.theSeedCost+=tax*(__instance.isExtra?2:1);
                __instance.nightAddCost=true;
            }
        }
        [HarmonyPostfix,HarmonyPatch(typeof(CardUI),nameof(CardUI.MushroomExtraCost))]
        private static void Transition(CardUI __instance,int value)
        {
            // The native method excludes custom IDs. Extend the SAME delta,
            // including negative day->night transitions, instead of a new timer.
            var board=Board.Instance;
            if(!Mushroom(__instance) || board==null || board.boardTag.isIZ || board.boardTag.customEdit ||
                board.boardTag.allCards || board.boardTag.isConvey)return;
            __instance.theSeedCost+=value*(__instance.isExtra?2:1);
            __instance.nightAddCost=value>0;
        }
    }
}
