namespace PlantsPlus.Core
{
    internal static class ChangelogContent
    {
        internal static string ButtonLabel => LocalizationBridge.Current switch
        {
            PlantsPlusLanguage.French => "PvZ Fusion+ Nouveautés",
            PlantsPlusLanguage.English => "PvZ Fusion+ Updates",
            _ => "PvZ Fusion+ 更新"
        };
        private const string Header = "<align=center><size=135%><b>PvZ Fusion+ · 1.5.0</b></size></align>\n<align=center>PvZ Fusion 4.1</align>\n\n";
        private const string UpdateHeader = "<align=center><size=135%><b>PvZ Fusion+ · 1.5.1</b></size></align>\n<align=center>PvZ Fusion 4.2</align>\n\n";
        private static string LatestUpdate => LocalizationBridge.Current switch
        {
            PlantsPlusLanguage.English => "<b>What’s new</b>\nPvZ Fusion+ now supports Fusion 4.2.\nPie Pad — Place a Pumpkin on a Lily Pad to grow more Pumpkins.\nSeablock = Sea-shroom + Bamblock. A Bamblock that can live on land or in water.",
            PlantsPlusLanguage.French => "<b>Nouveautés</b>\nPvZ Fusion+ passe à Fusion 4.2.\nPie Pad — Posez une Citrouille sur un Nénuphar pour faire repousser des Citrouilles.\nBambou marin = Champi-marin + Bam’bou. Un Bam’bou qui se plante sur terre comme dans l’eau.",
            _ => "<b>新内容</b>\nPvZ Fusion+ 现已支持融合版 4.2。\n南瓜派睡莲：在睡莲上种下南瓜，就能长出更多南瓜。\n海竹 = 海蘑菇 + 竹子。陆地和水中都可以种植。"
        };

        private static string V16Header => "<align=center><size=135%><b>PvZ Fusion+ · 1.6.0</b></size></align>\n<align=center>" + LocalizationBridge.Select("毁灭更新", "The Doom Update", "The Doom Update") + " · PvZ Fusion 4.2</align>\n\n";

        private static string V16Heading(string chinese, string english, string french) =>
            "\n<b>" + LocalizationBridge.Select(chinese, english, french) + "</b>\n";

        // Use the recipe already localized by the Almanac, not a second
        // hand-maintained translation of every ingredient on the menu.
        private static string V16Plant(AlmanacEntry entry)
        {
            var localized = AlmanacContent.ForCurrentLanguage(entry);
            const string color = "<color=#8B0000>";
            string cost = localized.Cost;
            int start = cost.IndexOf(color, System.StringComparison.Ordinal);
            if (start >= 0)
            {
                start += color.Length;
                int end = cost.IndexOf("</color>", start, System.StringComparison.Ordinal);
                if (end > start) return localized.Name + " = " + cost.Substring(start, end - start) + "\n";
            }
            return localized.Name + "\n";
        }

        private static string V16Update =>
            V16Heading("新增内容", "What's new", "Nouveautés") +
            LocalizationBridge.Select(
                "19种新植物、全新的圣诞节主菜单以及额外的雷葱睡莲变体。\n",
                "19 new plants, a Christmas main menu and the bonus Electro Pad variant.\n",
                "19 nouvelles plantes, un menu principal de Noël et la variante bonus Electro Pad.\n") +
            V16Heading("白卡", "White Card", "Carte blanche") +
            AlmanacContent.ForCurrentLanguage(AlmanacContent.MoonBloom).Name + "\n" +
            V16Heading("基础融合", "Basic Fusion", "Fusion basique") +
            V16Plant(AlmanacContent.Doombuster) +
            V16Heading("交叉融合", "Cross Fusion", "Fusion croisée") +
            V16Plant(AlmanacContent.SquashMeNot) +
            V16Plant(AlmanacContent.SnowyNut) +
            V16Plant(AlmanacContent.DoomSharpshooter) +
            V16Plant(AlmanacContent.BoomMeNot) +
            V16Plant(AlmanacContent.AloeWinter) +
            V16Plant(AlmanacContent.PleadShroom) +
            V16Plant(AlmanacContent.CrucibleShroom) +
            V16Plant(AlmanacContent.BarricadeShroom) +
            V16Plant(AlmanacContent.SpareShroom) +
            V16Plant(AlmanacContent.Doomblock) +
            V16Plant(AlmanacContent.DoomLithops) +
            V16Heading("双重融合", "Double Fusion", "Fusion double") +
            V16Plant(AlmanacContent.BromineShroom) +
            V16Plant(AlmanacContent.MaizePult) +
            V16Heading("奥德赛融合", "Odyssey", "Odyssée") +
            V16Plant(AlmanacContent.DeluxMortar) +
            V16Plant(AlmanacContent.CherrytronWood) +
            V16Plant(AlmanacContent.HexMagnet) +
            V16Plant(AlmanacContent.EradictorDrone) +
            V16Heading("其他新增内容", "Other additions", "Autres ajouts") +
            LocalizationBridge.Select(
                "雷葱睡莲：在睡莲上种植雷葱，即可获得能生成雷葱的雷葱睡莲。\n圣诞节主菜单：全新的雪景、极光和节日装饰，一起庆祝圣诞节！\n",
                "Electro Pad — Place Electronion on a Lily Pad to create an Electro Pad that generates Electronions.\nChristmas Main Menu — Celebrate Christmas with a new snowy main menu featuring northern lights and festive decorations!\n",
                "Electro Pad — Plantez Electronion sur un Nénuphar pour créer un Electro Pad qui produit des Electronion.\nMenu principal de Noël — Fêtez Noël avec un nouveau menu enneigé, des aurores boréales et des décorations festives !\n") +
            V16Heading("修复与改进", "Fixes and improvements", "Corrections et améliorations") +
            LocalizationBridge.Select(
                "修复从平行时空返回后可能出现的错误，包括沙盒中部分自定义植物消失的问题。\n改进图鉴、植物预览、分类顺序和沙盒。\n改进海洋神射手的成长动画和海上弩炮的展开动画。\n时空果融合成功后才消耗传送门之心。\n重命名存档后，已购买的融合配方仍会保留。\n",
                "Fixed errors that could occur when returning from the Parallel Universe, including missing custom plants in the Sandbox.\nImproved the Almanac, plant previews, category ordering and Sandbox.\nImproved Sea Sharpshooter’s growth animations and Sea Ballista’s deployment animation.\nPortal Hearts are only consumed when a Chrono Fruit fusion succeeds.\nPurchased fusion recipes are retained when a save profile is renamed.\n",
                "Correction d'erreurs au retour de la dimension parallèle, notamment de plantes manquantes dans le Sandbox.\nAmélioration de l'Almanach, des aperçus des plantes, de l'ordre des catégories et du Sandbox.\nAmélioration des animations de croissance de Sea Sharpshooter et de déploiement de Sea Ballista.\nLes cœurs de portail ne sont consommés que si la fusion de Chrono Fruit réussit.\nLes recettes de fusion achetées sont conservées lorsque le profil de sauvegarde est renommé.\n");

        private static string V17Header => "<align=center><size=135%><b>PvZ Fusion+ · 1.7.0</b></size></align>\n<align=center>Coldest Year · PvZ Fusion 4.2</align>\n\n";

        private static string V17Update =>
            V16Heading("更新内容", "What's new", "Nouveautés") +
            LocalizationBridge.Select(
                "新年特别更新：23种新植物、3款新皮肤和3项植物改动。\n",
                "Special New Year update: 23 new plants, 3 new skins and 3 plant reworks.\n",
                "Mise à jour spéciale Nouvel An : 23 nouvelles plantes, 3 apparences et 3 plantes retravaillées.\n") +
            V16Heading("新植物", "New plants", "Nouvelles plantes") +
            V16Plant(AlmanacContent.Reelsnare) +
            V16Plant(AlmanacContent.BalloonShroom) +
            V16Plant(AlmanacContent.ShadowShroom) +
            V16Heading("基础融合", "Basic Fusion", "Fusion basique") +
            V16Plant(AlmanacContent.Icebuster) +
            V16Plant(AlmanacContent.EndoPea) +
            V16Plant(AlmanacContent.EndoXplosion) +
            V16Heading("交叉融合", "Cross Fusion", "Fusion croisée") +
            V16Plant(AlmanacContent.Snowweed) +
            V16Plant(AlmanacContent.Pyroctronion) +
            V16Plant(AlmanacContent.Illuctronion) +
            V16Plant(AlmanacContent.Endofrost) +
            V16Plant(AlmanacContent.IcyLithops) +
            V16Plant(AlmanacContent.StalagmiteShroom) +
            V16Plant(AlmanacContent.HydrogenShroom) +
            V16Plant(AlmanacContent.Deadweed) +
            V16Plant(AlmanacContent.RimeShroom) +
            V16Plant(AlmanacContent.Blizzarnion) +
            V16Plant(AlmanacContent.FrostMeNot) +
            V16Plant(AlmanacContent.IcyLotus) +
            V16Heading("旅行植物", "Odyssey", "Odyssée") +
            V16Plant(AlmanacContent.SubzeroStar) +
            V16Plant(AlmanacContent.Obsiflower) +
            V16Plant(AlmanacContent.GatlingTricepeater) +
            AlmanacContent.ForCurrentLanguage(AlmanacContent.Frostriwood).Name + " — " +
            LocalizationBridge.Select("冰焰超频强化下的转换形式（详见图鉴）\n", "Conversion with Glacial Overdrive (see the Almanac).\n", "Conversion avec Surcadence glaciaire (voir l'Almanach).\n") +
            V16Heading("终极融合", "Ultimizer", "Ultimizer") +
            V16Plant(AlmanacContent.AuroraCabbage) +
            V16Heading("新皮肤", "New skins", "Nouvelles apparences") +
            LocalizationBridge.Select(
                "Slime-shroom、Doctor Firnessence、Belltronion。\n",
                "Slime-shroom (Butter-shroom), Doctor Firnessence (Firnessence Panacea), Belltronion (Electronion).\n",
                "Slime-shroom (Butter-shroom), Doctor Firnessence (Firnessence Panacea), Belltronion (Electronion).\n") +
            V16Heading("植物改动", "Plant reworks", "Plantes retravaillées") +
            LocalizationBridge.Select(
                "Icytronion：全新外观，旧外观仍可作为皮肤使用。\nStormion：新外观和追踪僵尸的雷云。\nElectronion：点击选择要充能的融合植物，再次点击取消。\n",
                "Icytronion: redesigned appearance; the classic look remains available as a skin.\nStormion: redesigned appearance and thunderclouds that follow zombies.\nElectronion: click to select a fusion plant to energize; click again to cancel.\n",
                "Icytronion : nouvelle apparence ; le design classique reste disponible en skin.\nStormion : nouveau design et nuages orageux qui suivent les zombies.\nElectronion : cliquez pour choisir une fusion à alimenter, puis recliquez pour annuler.\n") +
            V16Heading("修复与改进", "Fixes and improvements", "Corrections et améliorations") +
            LocalizationBridge.Select(
                "重启游戏后保留所选皮肤。\n改进图鉴、植物预览及动画。\n",
                "Selected skins are retained after restarting the game.\nImproved Almanac presentation, plant previews and animations.\n",
                "Les apparences sélectionnées sont conservées au redémarrage du jeu.\nAmélioration de la présentation de l'Almanach, des aperçus et des animations.\n");
        internal static string Text => V17Header + V17Update + "\n\n" + V16Header + V16Update + "\n\n" + UpdateHeader + LatestUpdate + "\n\n" + Header + (LocalizationBridge.Current switch
        {
            PlantsPlusLanguage.English => "<b>1. New features</b>\nConnect Chrono Fruits to fire more stars. Click one and pick a tile to summon a Shadow Fruit for 10 seconds, even on a tile that already has a plant.\n\n<b>2. New plants</b>\n\n<b>Cross</b>\n" +
                Plant(AlmanacContent.TurnaboutShroom, "Hypno-shroom + Bounce-shroom", false) +
                Plant(AlmanacContent.ChronoFruit, "Lure Star + Chrono Device", false) +
                Plant(AlmanacContent.ShadowFruit, "Created by Chrono Fruit", true) +
                Plant(AlmanacContent.EnhanceShroom, "Hypno-shroom + Hypno-shroom", false) +
                Plant(AlmanacContent.HypnoCannon, "Hypno-shroom + Cob Cannon", false) +
                Plant(AlmanacContent.EntranceNut, "Hypno-shroom + Tall-nut", false) +
                Plant(AlmanacContent.GraveCasher, "Marigold + Grave Buster", false) +
                Plant(AlmanacContent.CharmPult, "Hypno-shroom + Cabbage-pult", false) +
                Plant(AlmanacContent.SunsetOrchid, "Sunflower + Boreal Orchid", false) +
                Plant(AlmanacContent.PayMeNot, "Marigold + Saw-me-not", false) +
                Plant(AlmanacContent.SunnyBlock, "Bamblock + Sunflower", false) +
                Plant(AlmanacContent.SunnyLithops, "Sunflower + Lithops", false) +
                Plant(AlmanacContent.Pumblock, "Pumpkin + Bamblock", false) +
                Plant(AlmanacContent.Sunbuster, "Sunflower + Grave Buster", false) +
                "\n<b>Odyssey</b>\n" +
                Plant(AlmanacContent.HarvesterShroom, "Loan-shroom + Sunrise-shroom", false) +
                "\n<b>Ultimizers</b>\n" +
                Plant(AlmanacContent.TectonicNut, "Gravi-nut + Obsidian Spike-nut", false) +
                "\n<b>3. Gameplay changes</b>\nEmpress-shroom now comes from Golden Hypno-shroom + Enhance-shroom. Give her 5,000 coins to summon a random hypnotized Purgatory zombie.\nFeed Enchantress-shroom a Marigold to turn her back into Empress-shroom.\n",
            PlantsPlusLanguage.French => "<b>1. Nouveautés</b>\nReliez vos Chrono-fruits pour tirer plus d’étoiles. Cliquez sur l’un d’eux, puis sur une case, pour y faire apparaître un Fruit-ombre pendant 10 secondes, même si la case est déjà occupée.\n\n<b>2. Nouvelles plantes</b>\n\n<b>Croisées</b>\n" +
                Plant(AlmanacContent.TurnaboutShroom, "Champi-hypno + Champi-rebond", false) +
                Plant(AlmanacContent.ChronoFruit, "Étoile-leurre + Dispositif temporel", false) +
                Plant(AlmanacContent.ShadowFruit, "Invoqué par Chrono-fruit", true) +
                Plant(AlmanacContent.EnhanceShroom, "Champi-hypno + Champi-hypno", false) +
                Plant(AlmanacContent.HypnoCannon, "Champi-hypno + Canon à épis", false) +
                Plant(AlmanacContent.EntranceNut, "Champi-hypno + Grande Noix", false) +
                Plant(AlmanacContent.GraveCasher, "Souci + Dévoreur de tombes", false) +
                Plant(AlmanacContent.CharmPult, "Champi-hypno + Chou-pulte", false) +
                Plant(AlmanacContent.SunsetOrchid, "Tournesol + Orchidée boréale", false) +
                Plant(AlmanacContent.PayMeNot, "Souci + Saw-me-not", false) +
                Plant(AlmanacContent.SunnyBlock, "Bam’bou + Tournesol", false) +
                Plant(AlmanacContent.SunnyLithops, "Tournesol + Lithops", false) +
                Plant(AlmanacContent.Pumblock, "Citrouille + Bam’bou", false) +
                Plant(AlmanacContent.Sunbuster, "Tournesol + Dévoreur de tombes", false) +
                "\n<b>Odyssée</b>\n" +
                Plant(AlmanacContent.HarvesterShroom, "Champi-prêteur + Champi-aube", false) +
                "\n<b>Ultimizers</b>\n" +
                Plant(AlmanacContent.TectonicNut, "Noix gravitationnelle + Noix piquante d’obsidienne", false) +
                "\n<b>3. Changements de gameplay</b>\nLe Champi-impératrice s’obtient désormais avec un Champi-hypno doré et un Champi-amélioré. Donnez-lui 5 000 pièces pour invoquer un zombie du Purgatoire hypnotisé au hasard.\nDonnez un Souci au Champi-enchanteresse pour le retransformer en Champi-impératrice.\n",
            _ => "<b>1. 新功能</b>\n连接多个时空果，就能射出更多星星。点击时空果，再选一格，即可召唤持续 10 秒的暗影果，已有植物的格子也可以。\n\n<b>2. 新植物</b>\n\n<b>交叉融合</b>\n" +
                Plant(AlmanacContent.TurnaboutShroom, "魅惑菇 + 弹跳菇", false) +
                Plant(AlmanacContent.ChronoFruit, "诱饵星 + 时空装置", false) +
                Plant(AlmanacContent.ShadowFruit, "由时空果召唤", true) +
                Plant(AlmanacContent.EnhanceShroom, "魅惑菇 + 魅惑菇", false) +
                Plant(AlmanacContent.HypnoCannon, "魅惑菇 + 玉米加农炮", false) +
                Plant(AlmanacContent.EntranceNut, "魅惑菇 + 高坚果", false) +
                Plant(AlmanacContent.GraveCasher, "金盏花 + 墓碑吞噬者", false) +
                Plant(AlmanacContent.CharmPult, "魅惑菇 + 卷心菜投手", false) +
                Plant(AlmanacContent.SunsetOrchid, "向日葵 + 极光兰", false) +
                Plant(AlmanacContent.PayMeNot, "金盏花 + 锯花", false) +
                Plant(AlmanacContent.SunnyBlock, "竹子 + 向日葵", false) +
                Plant(AlmanacContent.SunnyLithops, "向日葵 + 生石花", false) +
                Plant(AlmanacContent.Pumblock, "南瓜 + 竹子", false) +
                Plant(AlmanacContent.Sunbuster, "向日葵 + 墓碑吞噬者", false) +
                "\n<b>奥德赛</b>\n" +
                Plant(AlmanacContent.HarvesterShroom, "借贷菇 + 阳光大蘑菇", false) +
                "\n<b>终极融合</b>\n" +
                Plant(AlmanacContent.TectonicNut, "重力坚果 + 黑曜石刺坚果", false) +
                "\n<b>3. 玩法调整</b>\n黄金魅惑菇与强化菇现在可以融合成女皇菇。花费 5,000 金币，可随机召唤一只被魅惑的炼狱僵尸。\n给女巫菇使用金盏花，可以将其变回女皇菇。\n"
        });

        private static string Plant(AlmanacEntry entry, string recipe, bool summoned) =>
            AlmanacContent.ForCurrentLanguage(entry).Name + (summoned ? " — " : " = ") + recipe + "\n";
    }
}
