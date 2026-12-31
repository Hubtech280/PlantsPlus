using BepInEx.Logging;
using CustomizeLib.MelonLoader;
using Il2CppInterop.Runtime.Injection;
using PlantsPlus.Core;
using PlantsPlus.Plants;

namespace PlantsPlus
{
    public sealed class Plugin : CorePlugin
    {
        // Keep the original static logging surface used by the plant classes.
        public static new ManualLogSource Logger { get; private set; } = null!;

        public override void Load()
        {
            // Preserve CorePlugin's registration/lifecycle, replacing only its
            // assembly-wide CreateAndPatchAll attribute-instantiation scan.
            base.Logger = Log;
            Logger = base.Logger;
            foreach (System.Type type in Tools.GetAllMonoBehaviourTypes(typeof(Plugin).Assembly))
                if (!ClassInjector.IsTypeRegisteredInIl2Cpp(type))
                    ClassInjector.RegisterTypeInIl2Cpp(type);
            MixBombCompatibility.Install();
            ResourceReloadCompatibility.Install();
            MetadataPatchBootstrap.Apply(typeof(Plugin).Assembly);
            OnStart();
            MetadataPatchBootstrap.Apply(typeof(Plugin).Assembly, afterPlantRegistration: true);
            CorePlugin.OnGameInitAction.Add(new System.Action(OnGameInit));
        }

        public override void OnStart()
        {
            Logger = base.Logger;

            Logger.LogInfo("PvZ Fusion+ 1.7.0 loaded!");
            Logger.LogInfo(
                "PvZ Fusion+ assembly path: " +
                typeof(Plugin).Assembly.Location
            );
            Logger.LogInfo(
                "PvZ Fusion+ build marker: 1.7.0-coldest-year-fusion43-ultimizer-fix4"
            );

            NightRoofCards.OnStart();
            NightRoofMap.OnStart();
            SuperLevelEditorPlus.OnStart();
            MainMenuBranding.OnStart();
            RegisterIl2CppTypes();
            NightRoofTestLevel.OnStart();
            ReapingCollisionBootstrap.OnStart();
            ExcavatorObsidianSpikeSkinBootstrap.OnStart();
            bool registered = PlantRegister.RegisterPlants();

            if (registered)
            {
#if ENABLE_MAGNETOPEA
                Logger.LogInfo(
                    "PvZ Fusion+ registration finished " +
                    "(safe IDs; Pumpkin Podbomber, Inferno Torchflower, " +
                    "Nutty Sharpshooter, " +
                    "Witchfire Pumpkin, Iceberg-shroom and Magnet-o-pea " +
                    "enabled)."
                );
#else
                Logger.LogInfo(
                    "PvZ Fusion+ registration finished " +
                    "(safe IDs; Pumpkin Podbomber, Inferno Torchflower, " +
                    "Nutty Sharpshooter, " +
                    "Witchfire Pumpkin and Iceberg-shroom enabled; " +
                    "Magnet-o-pea disabled in this fallback build)."
                );
#endif
            }
            else
            {
                Logger.LogError(
                    "PvZ Fusion+ registration failed safely; " +
                    "no custom plant was added."
                );
            }

            FinalPlantsBootstrap.OnStart();
            V11PlantsBootstrap.OnStart();
            V11ExpansionBootstrap.OnStart();
            LogicBloverBootstrap.OnStart();
            SolarSharpshooterBootstrap.OnStart();
            SeaBallistaBootstrap.OnStart();
            PineshooterBootstrap.OnStart();
            IcytronionBootstrap.OnStart();
            SeaSharpshooterBootstrap.OnStart();
            CherryStarBomberBootstrap.OnStart();
            ThreeBuckpeaterBootstrap.OnStart();
            SakuraSharpshooterBootstrap.OnStart();
            BomberDroneBootstrap.OnStart();
            FrostbiteDroneBootstrap.OnStart();
            IceLordCactusBootstrap.OnStart();
            ScoviliaPepperBootstrap.OnStart();
            AtomrayShroomBootstrap.OnStart();
            SauerkrautPultBootstrap.OnStart();
            CherryCabbageBootstrap.OnStart();
            LobShroomBootstrap.OnStart();
            BounceShroomBootstrap.OnStart();
            try { NightRoofNewPlants.Register(); } catch (System.Exception error) { Logger.LogError("[Night Roof new plants] "+error); }
            BumpingShroomBootstrap.OnStart();
            SparkShroomBootstrap.OnStart();
            SlimeShroomSkinBootstrap.OnStart();
            DoctorFirnessenceSkinBootstrap.OnStart();
            BelltronionSkinBootstrap.OnStart();
            BorealOrchidBootstrap.OnStart();
            NightRoofNewFusions.OnStart();
            try { CrucibleShroomBootstrap.OnStart(); }
            catch (System.Exception error) { Logger.LogError("[Crucible-shroom] " + error); }
            try { BarricadeShroomBootstrap.OnStart(); }
            catch (System.Exception error) { Logger.LogError("[Barricade-shroom] " + error); }
            try { DoomblockBootstrap.OnStart(AlmanacContent.Doomblock); }
            catch (System.Exception error) { Logger.LogError("[Doomblock] " + error); }
            try
            {
                BromineShroomBootstrap.OnStart();
                if (BromineShroomBootstrap.Registered)
                {
                    var bromine = AlmanacContent.ForCurrentLanguage(AlmanacContent.BromineShroom);
                    CustomCore.AddPlantAlmanacStrings(BromineShroomBootstrap.Kind, bromine.Name,
                        bromine.Info, bromine.Introduce, BromineShroomBootstrap.SunCost);
                }
            }
            catch (System.Exception error) { Logger.LogError("[Bromine-shroom] " + error); }
            try
            {
                CherrytronWoodBootstrap.OnStart();
                var cherrytron = AlmanacContent.ForCurrentLanguage(AlmanacContent.CherrytronWood);
                var kind = (Il2Cpp.PlantType)CherrytronWood.ID;
                if (CustomCore.CustomPlantTypes.Contains(kind))
                    CustomCore.AddPlantAlmanacStrings(kind, cherrytron.Name,
                        cherrytron.Info, cherrytron.Introduce, CherrytronWoodBootstrap.NativeCherryWoodCost);
            }
            catch (System.Exception error) { Logger.LogError("[Cherrytron-Wood] " + error); }
            try { DoombusterBootstrap.OnStart(AlmanacContent.Doombuster); }
            catch (System.Exception error) { Logger.LogError("[Doombuster] " + error); }
            try { EradictorDroneBootstrap.OnStart(AlmanacContent.EradictorDrone); }
            catch (System.Exception error) { Logger.LogError("[Eradicator Drone] " + error); }
            try
            {
                PeaMeleeShroomsBootstrap.OnStart();
                AddDecemberAlmanac(PeaMeleeShroomsBootstrap.PleadKind, AlmanacContent.PleadShroom);
                AddDecemberAlmanac(PeaMeleeShroomsBootstrap.SpareKind, AlmanacContent.SpareShroom);
            }
            catch (System.Exception error) { Logger.LogError("[Plead-shroom / Spare-shroom] " + error); }
            try
            {
                AloeWinterBootstrap.OnStart();
                AddDecemberAlmanac((Il2Cpp.PlantType)AloeWinter.ID, AlmanacContent.AloeWinter);
            }
            catch (System.Exception error) { Logger.LogError("[Aloe Winter] " + error); }
            try
            {
                HexMagnetBootstrap.OnStart();
                AddDecemberAlmanac((Il2Cpp.PlantType)HexMagnet.ID, AlmanacContent.HexMagnet);
            }
            catch (System.Exception error) { Logger.LogError("[Hex-Magnet] " + error); }
            try { MaizePultBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)MaizePult.ID, AlmanacContent.MaizePult); }
            catch (System.Exception error) { Logger.LogError("[Maize-pult] " + error); }
            try { SnowyNutBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)SnowyNut.ID, AlmanacContent.SnowyNut); }
            catch (System.Exception error) { Logger.LogError("[Snowy-nut] " + error); }
            try { DoomLithopsBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)DoomLithops.ID, AlmanacContent.DoomLithops); }
            catch (System.Exception error) { Logger.LogError("[Doom Lithops] " + error); }
            try { DeluxMortarBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)DeluxMortarModel.ID, AlmanacContent.DeluxMortar); }
            catch (System.Exception error) { Logger.LogError("[Delux Mortar] " + error); }
            try { SubzeroStarBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)6094, AlmanacContent.SubzeroStar); }
            catch (System.Exception error) { Logger.LogError("[Subzero Star] " + error); }
            try { GatlingTricepeaterBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)6095, AlmanacContent.GatlingTricepeater); }
            catch (System.Exception error) { Logger.LogError("[Gatling Tricepeater] " + error); }
            try { OdysseyFrostArtwork.Register(); } catch (System.Exception error) { Logger.LogError("[Icy Projectiles] " + error); }
            try { FrostriwoodBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)6096, AlmanacContent.Frostriwood); }
            catch (System.Exception error) { Logger.LogError("[Frostriwood] " + error); }
            try { GatlingTricepeaterBootstrap.RegisterModifiers(); } catch (System.Exception error) { Logger.LogError("[Gatling/Frostriwood modifiers] " + error); }
            try { SnowweedBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)791, AlmanacContent.Snowweed); }
            catch (System.Exception error) { Logger.LogError("[Snowweed]" + error); }
            try { DeadweedBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)Deadweed.ID, AlmanacContent.Deadweed); } catch (System.Exception error) { Logger.LogError("[Deadweed] "+error); }
            try { StalagmiteShroomBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)792, AlmanacContent.StalagmiteShroom); }
            catch (System.Exception error) { Logger.LogError("[StalagmiteShroom]" + error); }
            try { EndoPeaBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)793, AlmanacContent.EndoPea); }
            catch (System.Exception error) { Logger.LogError("[EndoPea]" + error); }
            try { EndoXplosionBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)794, AlmanacContent.EndoXplosion); }
            catch (System.Exception error) { Logger.LogError("[EndoXplosion]" + error); }
            try { EndofrostBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)6100, AlmanacContent.Endofrost); } catch (System.Exception error) { Logger.LogError("[Endofrost] " + error); }
            try { RimeShroomBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)6104, AlmanacContent.RimeShroom); } catch (System.Exception error) { Logger.LogError("[Rime-shroom] " + error); }
            try { IcyLotusBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)6105, AlmanacContent.IcyLotus); } catch (System.Exception error) { Logger.LogError("[Icy Lotus] " + error); }
            try { FrostMeNotBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)6103, AlmanacContent.FrostMeNot); } catch (System.Exception error) { Logger.LogError("[Frost-me-not] " + error); }
            try { IcebusterBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)795, AlmanacContent.Icebuster); }
            catch (System.Exception error) { Logger.LogError("[Icebuster]" + error); }
            try { IcyLithopsBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)796, AlmanacContent.IcyLithops); }
            catch (System.Exception error) { Logger.LogError("[IcyLithops]" + error); }
            try { PyroctronionBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)797, AlmanacContent.Pyroctronion); }
            catch (System.Exception error) { Logger.LogError("[Pyroctronion]" + error); }
            V13DoublePotsBootstrap.OnStart();
            TachyonColliderBootstrap.OnStart();
            try { AuroraCabbageBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)AuroraCabbage.ID, AlmanacContent.AuroraCabbage); } catch (System.Exception error) { Logger.LogError("[Aurora Cabbage] " + error); }
            PairPlantsBootstrap.OnStart();
            SpeedyVariants.OnStart();
            ShrapnelBootstrap.OnStart();
            V14FourPlants.OnStart();
            try { BlizzarnionBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)Blizzarnion.ID, AlmanacContent.Blizzarnion); } catch (System.Exception error) { Logger.LogError("[Blizzarnion] " + error); }
            try { IlluctronionBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)6101, AlmanacContent.Illuctronion); } catch (System.Exception error) { Logger.LogError("[Illuctronion] " + error); }
            try { ObsiflowerBootstrap.OnStart(); AddDecemberAlmanac((Il2Cpp.PlantType)6102, AlmanacContent.Obsiflower); } catch (System.Exception error) { Logger.LogError("[Obsiflower] " + error); }
            try { DoomSharpshooterBootstrap.OnStart(); }
            catch (System.Exception error) { Logger.LogError("[Doom Sharpshooter] " + error); }
            try
            {
                BoomMeNotBootstrap.OnStart();
                var boom = AlmanacContent.ForCurrentLanguage(AlmanacContent.BoomMeNot);
                CustomCore.AddPlantAlmanacStrings(BoomMeNotBootstrap.Kind, boom.Name, boom.Info, boom.Introduce, 100);
            }
            catch (System.Exception error) { Logger.LogError("[Boom-me-not] " + error); }
            try { MoonBloomBootstrap.OnStart(); }
            catch (System.Exception error) { Logger.LogError("[Moon Bloom] " + error); }
            TrioPlants.OnStart();
            RainShroomBootstrap.OnStart();
            FinalPeas.OnStart();
            TurnaboutBootstrap.OnStart();
            ChronoFruitBootstrap.OnStart();
            RoyalHypno.OnStart();
            HypnoCannonBootstrap.OnStart();
            EntranceGrave.OnStart();
            CharmSunset.OnStart();
            PayMeNot.OnStart();
            SunnyBlock.OnStart();
            LithopsHarvester.OnStart();
            PumblockSunbuster.OnStart();
            try { Seablock.OnStart(); }
            catch (System.Exception error) { Logger.LogError("[Seablock] " + error); }
            try { SquashMeNot.OnStart(); }
            catch (System.Exception error) { Logger.LogError("[Squash-me-not] " + error); }
            TectonicNut.OnStart();
            Core.Shop.RecipeShop.RegisterLocks();
            Zombies.FootballZombillagerBootstrap.OnStart();
        }

        private static void AddDecemberAlmanac(Il2Cpp.PlantType type, AlmanacEntry content)
        {
            if (!CustomCore.CustomPlantTypes.Contains(type) || !CustomCore.CustomPlants.ContainsKey(type))
                return;
            var entry = AlmanacContent.ForCurrentLanguage(content);
            int cost = CustomCore.CustomPlants[type].PlantData.cost;
            CustomCore.AddPlantAlmanacStrings(type, entry.Name, entry.Info, entry.Introduce, cost);
        }

        public override void OnGameInit()
        {
            MixBombCompatibility.Install();
            ResourceReloadCompatibility.Install();
            NightRoofCards.OnGameInit();
            NightRoofMap.OnGameInit();
            // The game rebuilds part of TravelDictionary during startup.
            // Reassert the weak-Odyssey metadata after that native reset.
            PlantRegister.RefreshWitchfireWeakOdysseyRegistration();

            // Refresh the Advanced Alt with Torchflower's exact native card
            // statistics after PVZ Fusion has initialized PlantDataManager.
            InfernoTorchflower.RefreshNativePlantData();
            PumpkinPodbomber.RefreshNativePlantData();
            V11PlantsBootstrap.OnGameInit();
            V11ExpansionBootstrap.OnGameInit();
            LogicBloverBootstrap.OnGameInit();
            SolarSharpshooterBootstrap.OnGameInit();
            DoomSharpshooterBootstrap.OnGameInit();
            BoomMeNotBootstrap.OnGameInit();
            SeaBallistaBootstrap.OnGameInit();
            PineshooterBootstrap.OnGameInit();
            IcytronionBootstrap.OnGameInit();
            SeaSharpshooterBootstrap.OnGameInit();
            CherryStarBomberBootstrap.OnGameInit();
            ThreeBuckpeaterBootstrap.OnGameInit();
            SakuraSharpshooterBootstrap.OnGameInit();
            BomberDroneBootstrap.OnGameInit();
            FrostbiteDroneBootstrap.OnGameInit();
            IceLordCactusBootstrap.OnGameInit();
            ScoviliaPepperBootstrap.OnGameInit();
            AtomrayShroomBootstrap.OnGameInit();
            SauerkrautPultBootstrap.OnGameInit();
            CherryCabbageBootstrap.OnGameInit();
            LobShroomBootstrap.OnGameInit();
            BounceShroomBootstrap.OnGameInit();
            NightRoofNewPlants.Classify();
            BumpingShroomBootstrap.OnGameInit();
            SparkShroomBootstrap.OnGameInit();
            SlimeShroomSkinBootstrap.OnGameInit();
            DoctorFirnessenceSkinBootstrap.OnGameInit();
            BelltronionSkinBootstrap.OnGameInit();
            BorealOrchidBootstrap.OnGameInit();
            NightRoofNewFusions.OnGameInit();
            CrucibleShroomBootstrap.OnGameInit();
            BarricadeShroomBootstrap.OnGameInit();
            BromineShroomBootstrap.OnGameInit();
            CherrytronWoodBootstrap.OnGameInit();
            EradictorDroneBootstrap.OnGameInit();
            PeaMeleeShroomsBootstrap.OnGameInit();
            AloeWinterBootstrap.OnGameInit();
            HexMagnetBootstrap.OnGameInit();
            MaizePultBootstrap.OnGameInit();
            SnowyNutBootstrap.OnGameInit();
            DoomLithopsBootstrap.OnGameInit();
            DeluxMortarBootstrap.OnGameInit();
            try { SubzeroStarBootstrap.OnGameInit(); } catch (System.Exception error) { Logger.LogError("[Subzero Star init] " + error); }
            try { GatlingTricepeaterBootstrap.OnGameInit(); } catch (System.Exception error) { Logger.LogError("[Gatling Tricepeater init] " + error); }
            try { FrostriwoodBootstrap.OnGameInit(); } catch (System.Exception error) { Logger.LogError("[Frostriwood init] " + error); }
            SnowweedBootstrap.OnGameInit();
            DeadweedBootstrap.OnGameInit();
            StalagmiteShroomBootstrap.OnGameInit();
            EndoPeaBootstrap.OnGameInit();
            EndoXplosionBootstrap.OnGameInit();
            EndofrostBootstrap.OnGameInit();
            RimeShroomBootstrap.OnGameInit();
            IcyLotusBootstrap.OnGameInit();
            FrostMeNotBootstrap.OnGameInit();
            IcebusterBootstrap.OnGameInit();
            IcyLithopsBootstrap.OnGameInit();
            PyroctronionBootstrap.OnGameInit();
            V13DoublePotsBootstrap.OnGameInit();
            TachyonColliderBootstrap.OnGameInit();
            AuroraCabbageBootstrap.OnGameInit();
            CustomSpecialLayers.OnGameInit();
            PairPlantsBootstrap.OnGameInit();
            SpeedyVariants.OnGameInit();
            ShrapnelBootstrap.OnGameInit();
            V14FourPlants.OnGameInit();
            BlizzarnionBootstrap.OnGameInit();
            IlluctronionBootstrap.OnGameInit();
            ObsiflowerBootstrap.OnGameInit();
            MoonBloomBootstrap.OnGameInit();
            TrioPlants.OnGameInit();
            RainShroomBootstrap.OnGameInit();
            FinalPeas.OnGameInit();
            TurnaboutBootstrap.OnGameInit();
            ChronoFruitBootstrap.OnGameInit();
            RoyalHypno.OnGameInit();
            HypnoCannonBootstrap.OnGameInit();
            EntranceGrave.OnGameInit();
            CharmSunset.OnGameInit();
            PayMeNot.OnGameInit();
            LithopsHarvester.OnGameInit();
            TectonicNut.OnGameInit();
            Zombies.FootballZombillagerBootstrap.OnGameInit();
            NativePlantShadows.RestoreMissingSprites();
            NativeNutDustBindings.OnGameInit();
            NativeFusionReworks.RefreshStats();
            ExcavatorObsidianSpikeSkinBootstrap.OnGameInit();

            // CustomizeLib 3.8 currently leaves the separate lore field out
            // when it copies custom entries into the native Almanac data.
            AlmanacCompatibility.RefreshLoadedData();
            AlmanacCompatibility.RefreshMechanicsData();
            FinalPlantsBootstrap.OnGameInit();
        }

        private static void RegisterIl2CppTypes()
        {
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<AuroraCabbage>()) ClassInjector.RegisterTypeInIl2Cpp<AuroraCabbage>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<Blizzarnion>()) ClassInjector.RegisterTypeInIl2Cpp<Blizzarnion>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SubzeroStar>()) ClassInjector.RegisterTypeInIl2Cpp<SubzeroStar>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SubzeroMeteor>()) ClassInjector.RegisterTypeInIl2Cpp<SubzeroMeteor>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<GatlingTricepeater>()) ClassInjector.RegisterTypeInIl2Cpp<GatlingTricepeater>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<Frostriwood>()) ClassInjector.RegisterTypeInIl2Cpp<Frostriwood>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<RepeatatoMine>())
                ClassInjector.RegisterTypeInIl2Cpp<RepeatatoMine>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SprucePot>())
                ClassInjector.RegisterTypeInIl2Cpp<SprucePot>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<BorealOrchid>())
                ClassInjector.RegisterTypeInIl2Cpp<BorealOrchid>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<BoomMeNot>())
                ClassInjector.RegisterTypeInIl2Cpp<BoomMeNot>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<BoomMeNotBigBangStamp>())
                ClassInjector.RegisterTypeInIl2Cpp<BoomMeNotBigBangStamp>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<DoomSharpshooter>())
                ClassInjector.RegisterTypeInIl2Cpp<DoomSharpshooter>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<MoonBloom>())
                ClassInjector.RegisterTypeInIl2Cpp<MoonBloom>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<MoonBloomBoardCall>())
                ClassInjector.RegisterTypeInIl2Cpp<MoonBloomBoardCall>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<NightRoofMoon>())
                ClassInjector.RegisterTypeInIl2Cpp<NightRoofMoon>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<BorealWaveRuntime>())
                ClassInjector.RegisterTypeInIl2Cpp<BorealWaveRuntime>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<BorealBoostMarker>())
                ClassInjector.RegisterTypeInIl2Cpp<BorealBoostMarker>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<BounceShroom>())
                ClassInjector.RegisterTypeInIl2Cpp<BounceShroom>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<BumpingShroom>())
                ClassInjector.RegisterTypeInIl2Cpp<BumpingShroom>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<BumpingFusionRunner>())
                ClassInjector.RegisterTypeInIl2Cpp<BumpingFusionRunner>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SparkShroom>())
                ClassInjector.RegisterTypeInIl2Cpp<SparkShroom>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SuperaquaShroom>())
                ClassInjector.RegisterTypeInIl2Cpp<SuperaquaShroom>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SuperaquaShooterBoost>())
                ClassInjector.RegisterTypeInIl2Cpp<SuperaquaShooterBoost>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<PulseShroom>())
                ClassInjector.RegisterTypeInIl2Cpp<PulseShroom>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<LotusPumpkin>())
                ClassInjector.RegisterTypeInIl2Cpp<LotusPumpkin>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<IcebergShroom>())
                ClassInjector.RegisterTypeInIl2Cpp<IcebergShroom>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<IcebergForcedSlow>())
                ClassInjector.RegisterTypeInIl2Cpp<IcebergForcedSlow>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<WitchfirePumpkin>())
                ClassInjector.RegisterTypeInIl2Cpp<WitchfirePumpkin>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<NuttySharpshooter>())
                ClassInjector.RegisterTypeInIl2Cpp<NuttySharpshooter>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<InfernoTorchflower>())
                ClassInjector.RegisterTypeInIl2Cpp<InfernoTorchflower>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<PumpkinPodbomber>())
                ClassInjector.RegisterTypeInIl2Cpp<PumpkinPodbomber>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<Ceasarweed>())
                ClassInjector.RegisterTypeInIl2Cpp<Ceasarweed>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SolarFirnace>())
                ClassInjector.RegisterTypeInIl2Cpp<SolarFirnace>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<NotAPea>())
                ClassInjector.RegisterTypeInIl2Cpp<NotAPea>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<NotAStormCommando>())
                ClassInjector.RegisterTypeInIl2Cpp<NotAStormCommando>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<NotAPeaProjectile>())
                ClassInjector.RegisterTypeInIl2Cpp<NotAPeaProjectile>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<AttachedSawRuntime>())
                ClassInjector.RegisterTypeInIl2Cpp<AttachedSawRuntime>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<FrostFurflower>())
                ClassInjector.RegisterTypeInIl2Cpp<FrostFurflower>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<Doomtronion>())
                ClassInjector.RegisterTypeInIl2Cpp<Doomtronion>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<LichenPea>())
                ClassInjector.RegisterTypeInIl2Cpp<LichenPea>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<LogicBlover>())
                ClassInjector.RegisterTypeInIl2Cpp<LogicBlover>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SolarSharpshooter>())
                ClassInjector.RegisterTypeInIl2Cpp<SolarSharpshooter>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SeaBallista>())
                ClassInjector.RegisterTypeInIl2Cpp<SeaBallista>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<Pineshooter>())
                ClassInjector.RegisterTypeInIl2Cpp<Pineshooter>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<Icytronion>())
                ClassInjector.RegisterTypeInIl2Cpp<Icytronion>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SeaSharpshooter>())
                ClassInjector.RegisterTypeInIl2Cpp<SeaSharpshooter>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<CherryStarBomber>())
                ClassInjector.RegisterTypeInIl2Cpp<CherryStarBomber>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<CherryStarProjectileModifier>())
                ClassInjector.RegisterTypeInIl2Cpp<CherryStarProjectileModifier>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<RollingHelpersController>())
                ClassInjector.RegisterTypeInIl2Cpp<RollingHelpersController>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<ThreeBuckpeater>())
                ClassInjector.RegisterTypeInIl2Cpp<ThreeBuckpeater>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SakuraSharpshooter>())
                ClassInjector.RegisterTypeInIl2Cpp<SakuraSharpshooter>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SakuraProjectileMarker>())
                ClassInjector.RegisterTypeInIl2Cpp<SakuraProjectileMarker>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<BomberDrone>())
                ClassInjector.RegisterTypeInIl2Cpp<BomberDrone>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<FrostbiteDrone>())
                ClassInjector.RegisterTypeInIl2Cpp<FrostbiteDrone>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<IceLordCactus>())
                ClassInjector.RegisterTypeInIl2Cpp<IceLordCactus>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<IceLordProjectileMarker>())
                ClassInjector.RegisterTypeInIl2Cpp<IceLordProjectileMarker>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<ScoviliaPepper>())
                ClassInjector.RegisterTypeInIl2Cpp<ScoviliaPepper>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<AtomrayShroom>())
                ClassInjector.RegisterTypeInIl2Cpp<AtomrayShroom>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SauerkrautPult>())
                ClassInjector.RegisterTypeInIl2Cpp<SauerkrautPult>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<CherryCabbage>())
                ClassInjector.RegisterTypeInIl2Cpp<CherryCabbage>();
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<CherryCabbageProjectile>())
                ClassInjector.RegisterTypeInIl2Cpp<CherryCabbageProjectile>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<LobShroom>())
                ClassInjector.RegisterTypeInIl2Cpp<LobShroom>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SauerkrautProjectileMarker>())
                ClassInjector.RegisterTypeInIl2Cpp<SauerkrautProjectileMarker>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<ExcavatorObsidianSpikeSkinRuntime>())
                ClassInjector.RegisterTypeInIl2Cpp<ExcavatorObsidianSpikeSkinRuntime>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<ReapingCollisionSecondEffect>())
                ClassInjector.RegisterTypeInIl2Cpp<ReapingCollisionSecondEffect>();


            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SawMyPot>())
                ClassInjector.RegisterTypeInIl2Cpp<SawMyPot>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<VortexPot>())
                ClassInjector.RegisterTypeInIl2Cpp<VortexPot>();

            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<DoublePotSwapRunner>())
                ClassInjector.RegisterTypeInIl2Cpp<DoublePotSwapRunner>();

#if ENABLE_MAGNETOPEA
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<MagnetOPea>())
                ClassInjector.RegisterTypeInIl2Cpp<MagnetOPea>();
#endif
        }
    }
}
