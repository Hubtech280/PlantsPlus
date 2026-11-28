using System;

namespace PlantsPlus.Core
{
    // Reused by the loaded-data repair AND the final visible projection after
    // the translator. Keep native mechanics, modifiers and lore intact.
    internal static class RoyalHypnoAlmanac
    {
        private static string Ability(int language)=>language switch {
            0=>"属于黄金植物。使用金币工具支付5000金币，随机召唤一个被魅惑的炼狱僵尸。",
            2=>"Plante d'or. Donner 5 000 pièces avec l'outil pièces invoque un zombie Purgatory aléatoire hypnotisé.",
            _=>"Gold plant. Give 5000 coins with the money tool to summon a random hypnotized Purgatory zombie."
        };
        private static string Suffix(int language)=>"\n<color=black>•</color> <color=#8B0000>"+Ability(language)+"</color>";
        internal static string Info(int id,string original,int language)
        {
            if(id!=900)return original;
            foreach(int locale in new[]{0,1,2})
            {
                string suffix=Suffix(locale);
                while(original.EndsWith(suffix,StringComparison.Ordinal))original=original.Substring(0,original.Length-suffix.Length);
            }
            return original+Suffix(language);
        }
        internal static string Cost(int id,int language,string original)
        {
            if(id!=900&&id!=917)return original;
            bool empress=id==900;
            string label=language==0?(empress?"融合配方：":"转化配方："):
                language==2?(empress?"Formule de fusion : ":"Formule de conversion : "):
                empress?"Fusion Recipe: ":"Conversion Recipe: ";
            string recipe=empress?(language==0?"黄金魅惑菇 + 强化菇":language==2?"Champi-hypno doré + Champi-renfort":"Golden Hypno-shroom + Enhance-shroom"):
                language==0?"金盏花 <-> 樱桃炸弹":language==2?"Souci <-> Bombe Cerise":"Marigold <-> Cherry Bomb";
            return label+"<color=#8B0000>"+recipe+"</color>";
        }
    }
}
