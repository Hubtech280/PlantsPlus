using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppAlmanacData;
using PlantsPlus.Core;

namespace PlantsPlus.Zombies
{
    internal static class FootballZombillagerAlmanac
    {
        internal const string EnglishLore="Every Football Zombie has their own motivation, for Giga Football-nut and Football-nut zombies is to finally beat the wall-nut bowlling, for Football-nut Zombillager it's to eradicate every Marigold and shiny thing on earth, but everyone is still wondering why he can't pass through Obsidian Tall-nut";
        private static string Name=>LocalizationBridge.Select("橄榄球坚果灾厄村民僵尸","Football-nut Zombillager","Zombillageois Football-noix");
        private static string Info=>LocalizationBridge.Select(
            "强化全场同阵营的橄榄球坚果僵尸。\n\n<color=black>耐久：</color><color=#4B0082>1500 + 6000（一类护甲）</color>\n<color=black>特性：</color>\n<color=#4B0082>存活时，同阵营橄榄球坚果僵尸移动速度与攻击伤害提升25%，多个来源不叠加。\n自身对金盏花融合植物伤害增加25%；对金伞与神盾伞改为增加40%。\n耐久为巨型橄榄球坚果僵尸的一半，保留原有啃咬与阻挡规则。</color>",
            "Rallies Football-nut zombies across the lawn.\n\n<color=black>Toughness: </color><color=#4B0082>1500 + 6000 (Type 1)</color>\n<color=black>Traits:</color>\n<color=#4B0082>While alive, grants same-side Football-nut zombies +25% movement speed and damage. Multiple sources do not stack.\nIts bites deal +25% damage to Marigold fusions, or +40% to Midas Umbrella and Aegis Umbrella instead.\nHalf of Giga Football-nut's body health and armor; retains native biting and blocking rules.</color>",
            "Motive les zombies Football-noix de tout le terrain.\n\n<color=black>Robustesse : </color><color=#4B0082>1 500 + 6 000 (armure de type 1)</color>\n<color=black>Particularités :</color>\n<color=#4B0082>Tant qu'il est vivant, les Football-noix du même camp gagnent 25 % de vitesse de déplacement et de dégâts. Plusieurs sources ne se cumulent pas.\nSes morsures infligent 25 % de dégâts supplémentaires aux fusions de Souci, ou 40 % à Midas Umbrella et Aegis Umbrella à la place.\nMoitié des PV et de l'armure du Giga Football-noix ; conserve les règles habituelles de morsure et de blocage.</color>");
        private static string Lore=>LocalizationBridge.Select(
            "每个橄榄球僵尸都有自己的动力。巨型橄榄球坚果和橄榄球坚果僵尸只想终于赢一次坚果保龄球；橄榄球坚果灾厄村民则想消灭地球上所有金盏花和闪亮的东西。但大家仍然不明白，为什么它连黑曜石高坚果也穿不过去。",
            EnglishLore,
            "Chaque zombie Football a sa motivation. Les Football-noix et les Giga Football-noix veulent enfin gagner au bowling de noix. Le Zombillageois Football-noix veut éradiquer tous les Soucis et tout ce qui brille sur Terre. Mais tout le monde se demande encore pourquoi il n'arrive pas à traverser la Grande Noix d'obsidienne.");
        internal static ZombieInfo Create()=>new ZombieInfo{name=Name,theZombieType=(ZombieType)FootballZombillager.ID,info=Info,introduce="<color=black>"+Lore+"</color>"};
        internal static void Refresh()
        {
            var type=(ZombieType)FootballZombillager.ID;
            if(CustomCore.CustomZombieNames.ContainsKey(type))CustomCore.CustomZombieNames[type]=Name;
            if(AlmanacDataLoader.zombieDatas==null||!AlmanacDataLoader.zombieDatas.ContainsKey(type))return;
            var info=AlmanacDataLoader.zombieDatas[type];
            info.name=Name+" ";info.info=Info;info.introduce="<color=black>"+Lore+"</color>";
        }
        [HarmonyPatch(typeof(AlmanacDataLoader),nameof(AlmanacDataLoader.LoadZombieData))]
        private static class Loaded{[HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix()=>Refresh();}
        [HarmonyPatch(typeof(AlmanacZombieWindow),"UpdateText")]
        private static class Visible
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix(AlmanacZombieWindow __instance,ZombieType __0)
            {
                if((int)__0!=FootballZombillager.ID)return;
                Refresh();if(__instance.showedZombieIntroduce!=null)__instance.showedZombieIntroduce.text=Info+"\n\n<color=black>"+Lore+"</color>";
                var names=__instance.showedZombieName;for(int i=0;names!=null&&i<names.Count;i++)if(names[i]!=null)names[i].text=Name+" ("+FootballZombillager.ID+")";
            }
        }
    }
}
