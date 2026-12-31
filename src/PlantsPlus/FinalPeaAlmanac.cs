using System;
using System.Text;

namespace PlantsPlus.Core
{
    // Content only: the existing Almanac consumes the same four text fields.
    internal static class FinalPeaAlmanac
    {
        private static string Red(string text)=>"<color=#8B0000>"+text+"</color>";
        private static string Label(string text)=>"<color=black>"+text+": </color>";
        public static AlmanacEntry Create(int id,PlantsPlusLanguage language)
        {
            if(id!=6056 && id!=6057)throw new ArgumentOutOfRangeException(nameof(id));
            bool frost=id==6056,fr=language==PlantsPlusLanguage.French,zh=language==PlantsPlusLanguage.Chinese;
            string summary,lore,recipe;
            string[] special;
            if(frost)
            {
                summary=zh?"冰寒豌豆发射极寒冰豌豆，每第三发改为大型冰弹。":fr?
                    "Frost Pea tire des pois polaires et remplace chaque troisième tir par un gros projectile glacé.":
                    "Frost Pea fires Polar Ice Peas, replacing every third shot with a large ice projectile.";
                lore=zh?"冰寒豌豆一直在练习花园春日庆典的致辞。他备好了提示卡、干净的围巾，还有一句很棒的开场白。去年彩排到一半，有人鼓起了掌。他道谢、鞠躬，然后忘掉了后半篇。今年的笔记里，他特意保留了那阵掌声。":fr?
                    "Frost Pea répète son discours pour la fête du printemps. Il a ses fiches, une écharpe propre et une excellente première phrase. L'an dernier, quelqu'un a applaudi au milieu de la répétition. Il a remercié, salué, puis oublié la suite. Il a conservé les applaudissements dans ses notes.":
                    "Frost Pea has been practising his speech for the garden's spring festival. He has cards, a clean scarf and a very good opening line. At last year's rehearsal, someone applauded halfway through. He thanked them, bowed, and forgot the rest. He's kept the applause in his notes.";
                recipe=zh?"寒冰菇 + 寒冰射手":fr?"Champi-glace + Pois Glacé":"Ice-shroom + Snow Pea";
                special=zh?new[]{
                    "无需冰豆即可发射极寒冰豌豆。普通命中使目标减速50%，并增加20点寒冰值。",
                    "每第三发以自制大型冰弹替代普通子弹：100点直接伤害，击退命中的僵尸，并在落点造成溅射伤害。",
                    "完成融合时，若最后放下的是寒冰菇卡片，其冷却进度恢复85%，还需等待完整冷却的15%；先放寒冰菇再放寒冰射手不会触发此返还。"
                }:fr?new[]{
                    "Tire des pois polaires sans Haricot Gelé. Les impacts ordinaires ralentissent de 50 % et ajoutent 20 points de cryogénie.",
                    "Chaque troisième tir remplace le pois ordinaire par un gros projectile glacé custom : 100 dégâts directs, recul de la cible touchée et dégâts de zone autour du point d'impact.",
                    "Si la carte Champi-glace est posée en dernier pour terminer la fusion, elle récupère 85 % de sa recharge : il reste 15 % du délai complet. Aucun remboursement si Pois Glacé est posé en dernier."
                }:new[]{
                    "Fires Polar Ice Peas without Coldsnap Bean. Normal hits apply Chill (50% slow) and add 20 Cryo points.",
                    "Every third shot replaces the normal pea with a custom large ice projectile: 100 direct damage, knockback on the struck zombie and splash damage around the impact.",
                    "If Ice-shroom is the card placed last to complete the fusion, it recovers 85% of its recharge; 15% of the full cooldown remains. Placing Snow Pea last does not refund Ice-shroom's card."
                };
            }
            else
            {
                summary=zh?"岩浆豌豆发射使目标灼烧的熔岩豌豆，每第五发改为岩浆爆弹。":fr?
                    "Magma Pea tire des pois de lave qui embrasent les zombies et remplace chaque cinquième tir par un projectile de magma.":
                    "Magma Pea fires lava peas that inflict Enflamed, replacing every fifth shot with an explosive magma projectile.";
                lore=zh?"岩浆豌豆会修旧茶杯。他能让裂缝消失，不过通常更愿意留下一道细细的金线，由顾客决定。他最喜欢的仍是自己修好的第一只杯子：把手有些歪，杯口也不平，但他清楚拇指该放在哪里。":fr?
                    "Magma Pea répare les vieilles tasses. Il sait faire disparaître une fissure, mais préfère souvent laisser une fine couture dorée. Au client de choisir. Sa tasse préférée reste la première qu'il a réparée : l'anse penche, le bord est irrégulier, et il sait exactement où poser le pouce.":
                    "Magma Pea repairs old teacups. He can make a crack disappear, but usually leaves a fine golden seam instead. The customer gets to decide. His favourite cup is still the first one he fixed: the handle leans, the rim wobbles, and he knows exactly where to put his thumb.";
                recipe=zh?"火爆辣椒 + 烈焰豌豆":fr?"Jalapeño + Pois Brûlant":"Jalapeno + Blaze Pea";
                special=zh?new[]{
                    "普通熔岩子弹命中时施加灼烧。每第五发由岩浆爆弹替代，在命中处爆炸，伤害并灼烧附近的僵尸。",
                    "灼烧使目标受到的所有伤害提高50%。灼烧僵尸死亡时对一格半径内的僵尸造成100伤害并传播灼烧，也能影响空中目标。灼烧持续到被解除，不能与寒冷、冻结或中毒同时存在。",
                    "经过超级火炬时，普通子弹变为三颗凤凰豌豆，岩浆爆弹变为一颗终极凤凰豌豆。每颗在转换前的伤害上增加30；无强化时均为70伤害。",
                    "两种凤凰豌豆都可穿透僵尸，并对命中的目标施加灼烧。",
                    "若最后放下火爆辣椒卡片来完成融合，该卡片恢复85%的冷却进度，还需等待完整冷却的15%；最后放烈焰豌豆不会返还火爆辣椒卡片。"
                }:fr?new[]{
                    "Les pois de lave ordinaires appliquent l'embrasement. Chaque cinquième tir devient un projectile de magma qui explose à l'impact et inflige dégâts et embrasement aux zombies proches.",
                    "L'embrasement augmente de 50 % tous les dégâts reçus. À sa mort, le zombie embrasé explose pour 100 dégâts et propage l'effet dans un rayon d'une case, y compris aux cibles aériennes. Il dure jusqu'à dissipation et ne se cumule pas avec refroidissement, gel ou poison.",
                    "Avec Torche Infernale, un tir ordinaire devient trois Peanix et un projectile de magma devient un Inferno Peanix. Chaque projectile reçoit 30 dégâts supplémentaires à la conversion, soit 70 sans autre bonus.",
                    "Les Peanix et Inferno Peanix traversent les zombies et appliquent l'embrasement aux cibles touchées.",
                    "Si Jalapeño est posé en dernier pour terminer la fusion, sa carte récupère 85 % de sa recharge : il reste 15 % du délai complet. Poser Pois Brûlant en dernier ne rembourse pas la carte Jalapeño."
                }:new[]{
                    "Normal lava peas apply Enflamed. Every fifth shot is replaced by a magma projectile that explodes on impact, damaging and applying Enflamed to nearby zombies.",
                    "Enflamed makes zombies take 50% more damage from all sources. On death, they explode for 100 damage and spread Enflamed within a 1-tile radius, including aerial targets. It lasts until dispelled and cannot coexist with Chill, Freeze or Poison.",
                    "Infernowood turns a normal shot into three Peanix projectiles and a magma shot into one Inferno Peanix. Each gains 30 damage during conversion: 70 damage without other bonuses.",
                    "Both Peanix and Inferno Peanix pierce through zombies and apply Enflamed to targets they hit.",
                    "If Jalapeno is the card placed last to complete the fusion, it recovers 85% of its recharge; 15% of the full cooldown remains. Placing Blaze Pea last does not refund Jalapeno's card."
                };
            }
            if (zh)
            {
                var native = new StringBuilder(summary).Append("\n\n")
                    .Append("<color=#3D1400>融合配方：</color><color=red>").Append(recipe.Replace(" + ", "+")).Append("</color>\n")
                    .Append("<color=#3D1400>使用条件：</color><color=red>在疯狂戴夫商店购买融合配方，价格")
                    .Append(frost ? "8000" : "7000").Append("金币。</color>\n")
                    .Append("<color=#3D1400>伤害：</color><color=red>").Append(frost ? "50/2秒" : "40/1秒").Append("</color>\n")
                    .Append("<color=#3D1400>范围：</color><color=red>本行</color>");
                const string numbers = "①②③④⑤";
                for (int i = 0; i < special.Length; i++)
                    native.Append("\n<color=#3D1400>").Append(i == 0 ? "特点：" : "").Append(numbers[i])
                        .Append("</color><color=red>").Append(special[i]).Append("</color>");
                return new AlmanacEntry(frost ? "Frost Pea" : "Magma Pea", native.ToString(), "<color=#3D1400>" + lore + "</color>", "");
            }
            var info=new StringBuilder(summary).Append("\n\n")
                .Append(Label(zh?"伤害":fr?"Dégâts":"Damage")).Append(Red(frost?"50/2s":"40/1s")).Append('\n')
                .Append(Label(zh?"范围":fr?"Portée":"Range")).Append(Red(zh?"本行":fr?"Une ligne":"Single lane")).Append('\n')
                .Append(Label(zh?"特点":fr?"Spécial":"Special"));
            foreach(string detail in special)info.Append("\n<color=black>-</color> ").Append(Red(detail));
            var cost=new StringBuilder();
            cost.Append(zh?"合成配方：":fr?"Formule de fusion : ":"Fusion Recipe: ").Append(Red(recipe)).Append('\n')
                .Append(zh?"解锁条件：":fr?"Condition de déblocage : ":"Unlock Condition: ")
                .Append(Red(zh?"在疯狂戴夫商店购买融合配方，价格"+(frost?"8000":"7000")+"金币。":fr?
                    "Acheter la recette chez Crazy Dave pour "+(frost?"8000":"7000")+" pièces.":
                    "Purchase the fusion recipe from Crazy Dave's Shop for "+(frost?"8000":"7000")+" coins."));
            return new AlmanacEntry(frost?"Frost Pea":"Magma Pea",info.ToString(),"<color=black>"+lore+"</color>",cost.ToString());
        }
    }
}
