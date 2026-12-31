using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppAlmanacData;
using System;
using System.Text.RegularExpressions;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace PlantsPlus.Core
{
    /// <summary>
    /// CustomizeLib 3.8 stores the separate introduce field, but its current
    /// LoadPlantData postfix does not copy it into the game's PlantInfo.
    /// Restore that field for Plants+ entries after every Almanac reload.
    /// </summary>
    internal static class AlmanacCompatibility
    {
        private static bool refreshLogged;
        private static bool borealMechanicLogged;
        private static PlantsPlusLanguage? lastWindowLanguage;
        private const string BorealMechanicTitleChinese = "植物机制-极地系统";
        private const string BorealMechanicTitleEnglish = "Plant System - Boreal System";
        private const string BorealMechanicTitleFrench = "Mécanique végétale - Système boréal";
        private const string BorealMechanicTextChinese =
            "<color=#002461>极光兰</color>及其融合植物会释放极地之波。\n\n" +
            "波经过的行内，夜间植物获得持续10秒的强化：" +
            "伤害、韧性、攻击速度、生产速度和移动速度提高35%。\n\n" +
            "<color=#002461>路灯花</color>也能受到强化，" +
            "此时会获得极地点数。";
        private const string BorealMechanicTextEnglish =
            "<color=#002461>Boreal Orchid</color> and its fusions release Boreal Waves.\n\n" +
            "Night plants in the affected lane gain 35% damage, Toughness, attack speed, " +
            "production speed and movement speed for 10 seconds.\n\n" +
            "<color=#002461>Plantern</color> also receives the boost and gains Boreal Points.";
        private const string BorealMechanicTextFrench =
            "<color=#002461>L'Orchidée Boréale</color> et ses fusions émettent des vagues boréales.\n\n" +
            "Pendant 10 s, les plantes nocturnes de la ligne gagnent 35 % de dégâts, de robustesse, " +
            "de cadence de tir, de production et de vitesse de déplacement.\n\n" +
            "<color=#002461>Planterne</color> reçoit aussi le bonus et gagne des points boréaux.";

        private static readonly (PlantType Type, AlmanacEntry Entry)[] PlantsPlusEntries =
        {
            ((PlantType)HypnoCannonBootstrap.ID, AlmanacContent.HypnoCannon),
            ((PlantType)EntranceGrave.Entrance, AlmanacContent.EntranceNut),
            ((PlantType)EntranceGrave.Casher, AlmanacContent.GraveCasher),
            ((PlantType)CharmSunset.Charm, AlmanacContent.CharmPult),
            ((PlantType)PayMeNot.ID, AlmanacContent.PayMeNot),
            ((PlantType)SunnyBlock.ID, AlmanacContent.SunnyBlock),
            ((PlantType)LithopsHarvester.Lithops, AlmanacContent.SunnyLithops),
            ((PlantType)LithopsHarvester.Harvester, AlmanacContent.HarvesterShroom),
            ((PlantType)SquashMeNot.ID, AlmanacContent.SquashMeNot),
            (Plants.CrucibleShroomBootstrap.Kind, AlmanacContent.CrucibleShroom),
            (Plants.MoonBloomBootstrap.Kind, AlmanacContent.MoonBloom),
            (Plants.DoomSharpshooterBootstrap.Kind, AlmanacContent.DoomSharpshooter),
            (Plants.BoomMeNotBootstrap.Kind, AlmanacContent.BoomMeNot),
            (Plants.DoombusterBootstrap.Kind, AlmanacContent.Doombuster),
            (Plants.PeaMeleeShroomsBootstrap.PleadKind, AlmanacContent.PleadShroom),
            (Plants.PeaMeleeShroomsBootstrap.SpareKind, AlmanacContent.SpareShroom),
            (Plants.EradictorDroneBootstrap.Kind, AlmanacContent.EradictorDrone),
            ((PlantType)Plants.AloeWinter.ID, AlmanacContent.AloeWinter),
            ((PlantType)Plants.HexMagnet.ID, AlmanacContent.HexMagnet),
            ((PlantType)Plants.MaizePult.ID, AlmanacContent.MaizePult),
            ((PlantType)Plants.SnowyNut.ID, AlmanacContent.SnowyNut),
            ((PlantType)Plants.DoomLithops.ID, AlmanacContent.DoomLithops),
            ((PlantType)791, AlmanacContent.Snowweed),
            ((PlantType)Plants.Deadweed.ID, AlmanacContent.Deadweed),
            ((PlantType)792, AlmanacContent.StalagmiteShroom),
            ((PlantType)793, AlmanacContent.EndoPea),
            ((PlantType)794, AlmanacContent.EndoXplosion),
            ((PlantType)795, AlmanacContent.Icebuster),
            ((PlantType)796, AlmanacContent.IcyLithops),
            ((PlantType)797, AlmanacContent.Pyroctronion),
            ((PlantType)6094, AlmanacContent.SubzeroStar),
            ((PlantType)6095, AlmanacContent.GatlingTricepeater),
            ((PlantType)6096, AlmanacContent.Frostriwood),
            ((PlantType)Plants.DeluxMortarModel.ID, AlmanacContent.DeluxMortar),
            ((PlantType)Plants.Doomblock.ID, AlmanacContent.Doomblock),
            (Plants.BromineShroomBootstrap.Kind, AlmanacContent.BromineShroom),
            ((PlantType)Plants.CherrytronWood.ID, AlmanacContent.CherrytronWood),
            (Plants.BarricadeShroomBootstrap.Kind, AlmanacContent.BarricadeShroom),
            ((PlantType)Seablock.ID, AlmanacContent.Seablock),
            ((PlantType)PumblockSunbuster.Pumblock, AlmanacContent.Pumblock),
            ((PlantType)PumblockSunbuster.Sunbuster, AlmanacContent.Sunbuster),
            ((PlantType)TectonicNut.ID, AlmanacContent.TectonicNut),
            ((PlantType)CharmSunset.Sunset, AlmanacContent.SunsetOrchid),
            ((PlantType)RoyalHypno.Enhance, AlmanacContent.EnhanceShroom),
            ((PlantType)PlantsPlus.Plants.ChronoFruit.ID, AlmanacContent.ChronoFruit),
            ((PlantType)PlantsPlus.Plants.ShadowFruit.ID, AlmanacContent.ShadowFruit),
            ((PlantType)PlantsPlus.Plants.TurnaboutShroom.ID, AlmanacContent.TurnaboutShroom),
            ((PlantType)PlantsPlus.Plants.BigCrunchweed.ID, AlmanacContent.BigCrunchweed),
            ((PlantType)PlantsPlus.Plants.Lureweed.ID, AlmanacContent.Lureweed),
            ((PlantType)PlantsPlus.Plants.BoltShroom.ID, AlmanacContent.BoltShroom),
            ((PlantType)PlantsPlus.Plants.RainShroom.ID, AlmanacContent.RainShroom),
            ((PlantType)PlantsPlus.Plants.MiniGarlic.ID, AlmanacContent.MiniGarlic),
            ((PlantType)PlantsPlus.Plants.Bamblocky.ID, AlmanacContent.Bamblocky),
            ((PlantType)PlantsPlus.Plants.FlashpointShroom.ID, AlmanacContent.FlashpointShroom),
            ((PlantType)PlantsPlus.Plants.Stormion.ID, AlmanacContent.Stormion),
            ((PlantType)6099, AlmanacContent.Blizzarnion),
            ((PlantType)6100, AlmanacContent.Endofrost),
            ((PlantType)6101, AlmanacContent.Illuctronion),
            ((PlantType)6102, AlmanacContent.Obsiflower),
            ((PlantType)6104, AlmanacContent.RimeShroom),
            ((PlantType)6105, AlmanacContent.IcyLotus),
            ((PlantType)6103, AlmanacContent.FrostMeNot),
            ((PlantType)6098, AlmanacContent.AuroraCabbage),
            ((PlantType)PlantsPlus.Plants.ShrapnelShroom.ID, AlmanacContent.ShrapnelShroom),
            ((PlantType)PlantsPlus.Plants.FlurryShroom.ID, AlmanacContent.FlurryShroom),
            ((PlantType)PlantsPlus.Plants.SpeediestShroom.ID, AlmanacContent.SpeediestShroom),
            ((PlantType)PlantsPlus.Plants.RepeatatoMine.ID, AlmanacContent.RepeatatoMine),
            ((PlantType)PlantsPlus.Plants.SprucePot.ID, AlmanacContent.SprucePot),
            ((PlantType)PlantsPlus.Plants.TachyonCollider.ID, AlmanacContent.TachyonCollider),
            ((PlantType)PlantsPlus.Plants.Ceasarweed.CeasarweedID, AlmanacContent.Ceasarweed),
            ((PlantType)PlantsPlus.Plants.SolarFirnace.SolarFirnaceID, AlmanacContent.SolarFirnace),
            ((PlantType)PlantsPlus.Plants.LotusPumpkin.LotusPumpkinID, AlmanacContent.LotusPumpkin),
            ((PlantType)PlantRegister.BambnutID, AlmanacContent.Bambnut),
            ((PlantType)PlantsPlus.Plants.Bamboom.ID, AlmanacContent.Bamboom),
            ((PlantType)PlantsPlus.Plants.IcebergShroom.IcebergShroomID, AlmanacContent.IcebergShroom),
            ((PlantType)PlantsPlus.Plants.WitchfirePumpkin.WitchfirePumpkinID, AlmanacContent.WitchfirePumpkin),
            ((PlantType)PlantsPlus.Plants.NuttySharpshooter.NuttySharpshooterID, AlmanacContent.NuttySharpshooter),
            ((PlantType)PlantsPlus.Plants.InfernoTorchflower.InfernoTorchflowerID, AlmanacContent.InfernoTorchflower),
            ((PlantType)PlantsPlus.Plants.PumpkinPodbomber.PumpkinPodbomberID, AlmanacContent.PumpkinPodbomber),
            ((PlantType)PlantsPlus.Plants.NotAPea.NotAPeaID, AlmanacContent.NotAPea),
            ((PlantType)PlantsPlus.Plants.NotAStormCommando.NotAStormCommandoID, AlmanacContent.NotAStormCommando),
            ((PlantType)PlantsPlus.Plants.FrostFurflower.FrostFurflowerID, AlmanacContent.FrostFurflower),
            ((PlantType)PlantsPlus.Plants.Doomtronion.DoomtronionID, AlmanacContent.Doomtronion),
            ((PlantType)PlantsPlus.Plants.LichenPea.LichenPeaID, AlmanacContent.LichenPea),
            ((PlantType)PlantsPlus.Plants.LogicBlover.LogicBloverID, AlmanacContent.LogicBlover),
            ((PlantType)PlantsPlus.Plants.SolarSharpshooter.SolarSharpshooterID, AlmanacContent.SolarSharpshooter),
            ((PlantType)PlantsPlus.Plants.SeaBallista.SeaBallistaID, AlmanacContent.SeaBallista),
            ((PlantType)PlantsPlus.Plants.Pineshooter.PineshooterID, AlmanacContent.Pineshooter),
            ((PlantType)PlantsPlus.Plants.Icytronion.IcytronionID, AlmanacContent.Icytronion),
            ((PlantType)PlantsPlus.Plants.SeaSharpshooter.SeaSharpshooterID, AlmanacContent.SeaSharpshooter),
            ((PlantType)PlantsPlus.Plants.CherryStarBomber.CherryStarBomberID, AlmanacContent.CherryStarBomber),
            ((PlantType)PlantsPlus.Plants.ThreeBuckpeater.ThreeBuckpeaterID, AlmanacContent.ThreeBuckpeater),
            ((PlantType)PlantsPlus.Plants.SakuraSharpshooter.SakuraSharpshooterID, AlmanacContent.SakuraSharpshooter),
            ((PlantType)PlantsPlus.Plants.BomberDrone.BomberDroneID, AlmanacContent.BomberDrone),
            ((PlantType)PlantsPlus.Plants.FrostbiteDrone.ID, AlmanacContent.FrostbiteDrone),
            ((PlantType)PlantsPlus.Plants.IceLordCactus.IceLordCactusID, AlmanacContent.IceLordCactus),
            ((PlantType)PlantsPlus.Plants.ScoviliaPepper.ScoviliaPepperID, AlmanacContent.ScoviliaPepper),
            ((PlantType)PlantsPlus.Plants.AtomrayShroom.AtomrayShroomID, AlmanacContent.AtomrayShroom),
            ((PlantType)PlantsPlus.Plants.SauerkrautPult.SauerkrautPultID, AlmanacContent.SauerkrautPult),
            ((PlantType)PlantsPlus.Plants.CherryCabbage.ID, AlmanacContent.CherryCabbage),
            ((PlantType)PlantsPlus.Plants.LobShroom.ID, AlmanacContent.LobShroom),
            ((PlantType)PlantsPlus.Plants.BorealOrchid.BorealOrchidID, AlmanacContent.BorealOrchid),
            ((PlantType)PlantsPlus.Plants.BounceShroom.ID, AlmanacContent.BounceShroom),
            (Plants.NightRoofNewPlants.Reel, AlmanacContent.Reelsnare),
            (Plants.NightRoofNewPlants.Balloon, AlmanacContent.BalloonShroom),
            (Plants.NightRoofNewPlants.Shadow, AlmanacContent.ShadowShroom),
            (Plants.NightRoofNewPlants.Hydrogen, AlmanacContent.HydrogenShroom),
            ((PlantType)PlantsPlus.Plants.BumpingShroom.ID, AlmanacContent.BumpingShroom),
            ((PlantType)PlantsPlus.Plants.SparkShroom.ID, AlmanacContent.SparkShroom),
            ((PlantType)PlantsPlus.Plants.SuperaquaShroom.ID, AlmanacContent.SuperaquaShroom),
            ((PlantType)PlantsPlus.Plants.PulseShroom.ID, AlmanacContent.PulseShroom),
            ((PlantType)PlantsPlus.Plants.SolsticeShroom.ID, AlmanacContent.SolsticeShroom),
            ((PlantType)PlantsPlus.Plants.SawMyPot.ID, AlmanacContent.SawMyPot),
            ((PlantType)PlantsPlus.Plants.VortexPot.ID, AlmanacContent.VortexPot),
#if ENABLE_MAGNETOPEA
            ((PlantType)PlantsPlus.Plants.MagnetOPea.MagnetOPeaID, AlmanacContent.MagnetOPea),
#endif
        };

        // A registered prefab is not sufficient for AlmanacCardUI.PlantType:
        // the native PlantInfo dictionary must also have the entry. A native
        // resource/data reload can leave registered custom IDs absent.
        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static PlantInfo? EnsurePlantInfo(PlantType type, AlmanacEntry entry)
        {
            var data = AlmanacDataLoader.plantDatas;
            if (data == null || !CustomCore.CustomPlants.ContainsKey(type) ||
                !CustomCore.PlantsAlmanac.ContainsKey(type)) return null;
            if (data.ContainsKey(type) && data[type] != null) return data[type];
            // Same fields as CustomizeLib's own LoadPlantData postfix. Do not
            // create entries for vanilla or unregistered IDs.
            var info = new PlantInfo
            {
                name = entry.Name + " ", info = entry.Info,
                introduce = entry.Introduce, cost = entry.Cost,
                seedType = (int)type
            };
            data[type] = info;
            Plugin.Logger.LogInfo("[Almanac] Restored missing PlantInfo " + (int)type);
            return info;
        }

        [HarmonyPatch(typeof(AlmanacPlantMenu), "SetCard", new Type[] { typeof(Transform), typeof(PlantType) })]
        private static class AlmanacCardDataPatch
        {
            [HarmonyPrefix]
            [HarmonyPriority(Priority.First)]
            [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
            private static void Prefix(PlantType thePlantType)
            {
                var data = AlmanacDataLoader.plantDatas;
                if (data == null || (data.ContainsKey(thePlantType) && data[thePlantType] != null)) return;
                foreach (var (type, entry) in PlantsPlusEntries)
                {
                    if (type != thePlantType) continue;
                    EnsurePlantInfo(type, AlmanacContent.ForCurrentLanguage(entry));
                    break;
                }
            }
        }
        internal static void RefreshLoadedData()
        {
            try
            {
                if (AlmanacDataLoader.plantDatas == null)
                    return;

                try { GatlingTricepeaterBootstrap.RefreshModifierTexts(); } catch (Exception e) { Plugin.Logger.LogWarning("[Ice Odyssey modifiers localization] " + e.Message); }
                int refreshed = 0;
                RoyalHypno.RefreshAlmanac();
                foreach(int id in new[]{FinalPeas.Frost,FinalPeas.Magma})
                {
                    var type=(PlantType)id;
                    if(!CustomCore.PlantsAlmanac.ContainsKey(type)||!AlmanacDataLoader.plantDatas.ContainsKey(type))continue;
                    var target=AlmanacDataLoader.plantDatas[type];if(target==null)continue;
                    var source=CustomCore.PlantsAlmanac[type];
                    var entry=FinalPeaAlmanac.Create(id,LocalizationBridge.Current);
                    source.name=entry.Name;source.info=entry.Info;source.introduce=entry.Introduce;source.cost=entry.Cost;
                    target.name=entry.Name+" ";target.info=entry.Info;target.introduce=entry.Introduce;target.cost=entry.Cost;target.seedType=id;
                    CustomCore.PlantsAlmanac[type]=source;refreshed++;
                }

                foreach (var (type, definition) in PlantsPlusEntries)
                {
                    AlmanacEntry entry = AlmanacContent.ForCurrentLanguage(definition);

                    PlantInfo? target = EnsurePlantInfo(type, entry);
                    if (target == null) continue;
                    PlantAlmanac source = CustomCore.PlantsAlmanac[type];

                    // The native title concatenates name + "(ID)" directly.
                    // One trailing space reproduces vanilla's "Name (ID)".
                    source.name = entry.Name;
                    source.info = entry.Info;
                    source.introduce = entry.Introduce;
                    source.cost = entry.Cost;
                    target.name = entry.Name + " ";
                    target.info = entry.Info;
                    target.introduce = entry.Introduce;
                    target.cost = entry.Cost;
                    CustomCore.PlantsAlmanac[type] = source;
                    target.seedType = (int)type;
                    refreshed++;
                }

                if (!refreshLogged && refreshed > 0)
                {
                    refreshLogged = true;
                    Plugin.Logger.LogInfo(
                        "[Plants+] Almanac data refreshed" +
                        " | Entries = " + refreshed +
                        " | Separate mechanics + lore active"
                    );
                }
            }
            catch (Exception exception)
            {
                Plugin.Logger.LogWarning(
                    "[Plants+] Almanac refresh failed safely: " +
                    exception.Message
                );
            }
        }

        internal static void RefreshMechanicsData()
        {
            try
            {
                PlantsPlusLanguage language = LocalizationBridge.Current;
                string title = language switch
                {
                    PlantsPlusLanguage.English => BorealMechanicTitleEnglish,
                    PlantsPlusLanguage.French => BorealMechanicTitleFrench,
                    _ => BorealMechanicTitleChinese
                };
                string text = language switch
                {
                    PlantsPlusLanguage.English => BorealMechanicTextEnglish,
                    PlantsPlusLanguage.French => BorealMechanicTextFrench,
                    _ => BorealMechanicTextChinese
                };
                var details = AlmanacDataLoader.almanacData?.details;
                if (details == null)
                    return;

                int insertionIndex = -1;
                Details? template = null;
                for (int index = 0; index < details.Count; index++)
                {
                    Details detail = details[index];
                    if (detail == null)
                        continue;

                    if (detail.title == BorealMechanicTitleChinese ||
                        detail.title == BorealMechanicTitleEnglish ||
                        detail.title == BorealMechanicTitleFrench)
                    {
                        detail.title = title;
                        detail.text = text;
                        return;
                    }

                    if (detail.title == "植物机制-传送状态" ||
                        detail.title == "Plant System - Chronoshift")
                    {
                        insertionIndex = index + 1;
                        template = detail;
                    }
                    else if (template == null &&
                        detail.title != null &&
                        (detail.title.StartsWith("植物机制-") ||
                         detail.title.StartsWith("Plant System - ")))
                    {
                        insertionIndex = index + 1;
                        template = detail;
                    }
                }

                if (template == null)
                    return;

                Details boreal = new Details
                {
                    type = template.type,
                    title = title,
                    text = text,
                    link = new Il2CppSystem.Collections.Generic.List<Link>()
                };
                details.Insert(insertionIndex, boreal);

                if (!borealMechanicLogged)
                {
                    borealMechanicLogged = true;
                    Plugin.Logger.LogInfo(
                        "[Boreal System] Added to native Mechanics Almanac"
                    );
                }
            }
            catch (Exception exception)
            {
                Plugin.Logger.LogWarning(
                    "[Boreal System] Mechanics Almanac insertion " +
                    "failed safely: " + exception.Message
                );
            }
        }

        [HarmonyPatch(
            typeof(AlmanacDataLoader),
            nameof(AlmanacDataLoader.LoadPlantData)
        )]
        private static class AlmanacDataLoader_LoadPlantData_Patch
        {
            [HarmonyPostfix]
            [HarmonyPriority(Priority.Last)]
            private static void Postfix()
            {
                RefreshLoadedData();
            }
        }

        [HarmonyPatch(typeof(AlmanacPlantWindow), "SetPlant")]
        private static class AlmanacPlantWindow_Language_Patch
        {
            [HarmonyPrefix]
            [HarmonyPriority(Priority.First)]
            private static void Prefix()
            {
                PlantsPlusLanguage current = LocalizationBridge.Current;
                if (lastWindowLanguage == current)
                    return;

                lastWindowLanguage = current;
                RefreshLoadedData();
                RefreshMechanicsData();
                Plugin.Logger.LogInfo(
                    "[Localization] PvZ Fusion+ Almanac language = " +
                    current + ".");
            }
        }

        [HarmonyPatch(
            typeof(AlmanacDataLoader),
            nameof(AlmanacDataLoader.LoadDetailsData)
        )]
        private static class AlmanacDataLoader_LoadDetailsData_Patch
        {
            [HarmonyPostfix]
            [HarmonyPriority(Priority.Last)]
            private static void Postfix()
            {
                RefreshMechanicsData();
            }
        }

        [HarmonyPatch(
            typeof(AlmanacSelectMenu),
            nameof(AlmanacSelectMenu.InitMenu)
        )]
        private static class AlmanacSelectMenu_InitMenu_Patch
        {
            [HarmonyPrefix]
            [HarmonyPriority(Priority.First)]
            private static void Prefix()
            {
                RefreshMechanicsData();
            }
        }
    }
}
