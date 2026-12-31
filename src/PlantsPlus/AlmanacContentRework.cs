using System.Collections.Generic;
using System.Text;

namespace PlantsPlus.Core
{
    /// <summary>
    /// Almanac source for both the Chinese game and the optional translator.
    /// </summary>
    internal static class AlmanacContent
    {
        private const string BlackOpen = "<color=black>";
        private const string BrownOpen = "<color=#955300>";
        private const string RedOpen = "<color=#8B0000>";
        private const string UsageOpen = "<color=#4A2900>";
        private const string Close = "</color>";

        private static readonly Dictionary<string,
            (AlmanacEntry English, AlmanacEntry Chinese,
                AlmanacEntry French)> LocalizedEntries = new();

        private static string Black(string text) => BlackOpen + text + Close;
        private static string Brown(string text) => BrownOpen + text + Close;
        private static string Red(string text) => RedOpen + text + Close;

        private static AlmanacEntry Plant(
            string name,
            string summary,
            string lore,
            string? recipe,
            string? usage = null,
            string[]? stats = null,
            string[]? special = null,
            string[]? modifiers = null,
            string? conversion = null,
            (int Sun, float Recharge)? seedPacket = null
        )
        {
            AlmanacVoice.English(name, ref summary, ref lore);
            lore = PlantFlavorText.Get(name, PlantsPlusLanguage.English, lore);
            // Native entries leave the opening description uncoloured. The
            // Almanac UI then applies the correct colour for the plant class.
            StringBuilder info = new StringBuilder(summary);
            info.Append("\n\n");

            if (!string.IsNullOrWhiteSpace(usage))
            {
                info.Append(UsageOpen).Append("Usage Condition: ")
                    .Append(usage).Append(Close).Append('\n');
            }

            if (stats != null)
            {
                for (int index = 0; index + 1 < stats.Length; index += 2)
                {
                    info.Append(Black(stats[index] + ": "))
                        .Append(Red(stats[index + 1])).Append('\n');
                }
            }

            if (special != null && special.Length > 0)
            {
                info.Append(Black("Special: ")).Append('\n');
                for (int index = 0; index < special.Length; index++)
                {
                    info.Append(Black("-"))
                        .Append(Red(" " + special[index]));
                    if (index + 1 < special.Length)
                        info.Append('\n');
                }
            }

            if (modifiers != null && modifiers.Length > 0)
            {
                info.Append('\n').Append(Black("Odyssey Modifiers:"));
                for (int index = 0; index < modifiers.Length; index++)
                {
                    info.Append('\n').Append(Red(
                        (index + 1) + ". " + modifiers[index]
                    ));
                }
            }

            string introduce = Black(lore);
            StringBuilder cost = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(recipe))
            {
                cost.Append('\n').Append("Fusion Recipe: ")
                    .Append(Red(recipe));
            }
            if (!string.IsNullOrWhiteSpace(conversion))
            {
                if (cost.Length > 0)
                    cost.Append('\n');
                else
                    cost.Append('\n');
                cost.Append("Conversion Recipe: ")
                    .Append(Red(conversion));
            }

            if (name == "Stormion")
            {
                cost.Clear();
                cost.Append("Cost: ").Append(Red("225 Sun"))
                    .Append("\nRecharge: ").Append(Red("7.5s"))
                    .Append("\nUpgrade: ").Append(Red("Plant on Electronion"));
            }

            AlmanacEntry english = new AlmanacEntry(
                name,
                info.ToString().TrimEnd(),
                introduce,
                cost.ToString()
            );
            if (!ChineseAlmanacContent.TryCreate(
                name, usage, stats, out AlmanacEntry chinese))
                chinese = english;
            if (!FrenchAlmanacContent.TryCreate(name, usage, stats, out AlmanacEntry french))
                french = new AlmanacEntry(
                    FrenchAlmanacContent.TranslateApprovedNames(name),
                    FrenchAlmanacContent.TranslateApprovedNames(info.ToString().TrimEnd()),
                    FrenchAlmanacContent.TranslateApprovedNames(introduce),
                    FrenchAlmanacContent.TranslateApprovedNames(cost.ToString()));

            if (seedPacket is { } packet)
            {
                string seconds = packet.Recharge.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
                english = english.WithCost("Cost: " + Red(packet.Sun + " Sun") + "\nRecharge: " + Red(seconds + "s"));
                chinese = chinese.WithCost("花费：<color=red>" + packet.Sun + "</color>\n冷却时间：<color=red>" + seconds + "秒</color>");
                french = french.WithCost("Coût : " + Red(packet.Sun + " soleils") + "\nRecharge : " + Red(seconds.Replace('.', ',') + " s"));
            }

            LocalizedEntries[english.Name] = (english, chinese, french);
            LocalizedEntries[chinese.Name] = (english, chinese, french);
            LocalizedEntries[french.Name] = (english, chinese, french);
            return LocalizationBridge.Current switch
            {
                PlantsPlusLanguage.Chinese => chinese,
                PlantsPlusLanguage.French => french,
                _ => english
            };
        }

        internal static AlmanacEntry ForCurrentLanguage(AlmanacEntry entry)
        {
            if (!LocalizedEntries.TryGetValue(entry.Name, out var variants))
                return entry;

            return LocalizationBridge.Current switch
            {
                PlantsPlusLanguage.Chinese => variants.Chinese,
                PlantsPlusLanguage.French => variants.French,
                _ => variants.English
            };
        }

        public static readonly AlmanacEntry FlurryShroom = Plant(
            "Flurry-shroom", "Flurry-shroom accelerates like Speedy-shroom and fires Snow Pea projectiles. Entering fear freezes nearby zombies.",
            "Flurry-shroom promised a gentle breeze. The forecast is now buried under the snow, and he would rather not go outside to check it.",
            "Peashooter + Scaredy-shroom + Ice-shroom", stats: new[] { "Damage", "20/1.5s" }, special: new[] {
                "Each shot increases attack speed by 5% up to +150%; each 5% increase adds one damage. Fear resets the boost.",
                "Fires native Snow Pea projectiles with their usual chilling effect.",
                "Entering fear freezes hostile zombies in the centered 5 x 5 area for 4s. One pulse per fear episode, rearmed after recovery.",
                "Fuse Speedy-shroom with Ice-shroom, or Ice Scaredy-shroom with Peashooter." });
        public static readonly AlmanacEntry SpeediestShroom = Plant(
            "Speediest-shroom", "Speediest-shroom fires two successive shots. The first gains half Speedy-shroom's normal speed boost; the second gains the full boost.",
            "Speediest-shroom arrived early for his own surprise party. Twice. His friends are still deciding which arrival to celebrate.",
            "Speedy-shroom + Peashooter", stats: new[] { "Damage", "20 x2/1.5s" }, special: new[] {
                "Two shots 0.15s apart: first adds 2.5% attack speed, second adds 5%, up to +150%.",
                "Fear resets the speed boost and cancels a pending second shot." });

        public static readonly AlmanacEntry RepeatatoMine = Plant(
            "Repeatato Mine",
            "Repeatato Mine inherits Peatato Mine's explosive temper, but fires two successive shots.",
            "Repeatato Mine always checks everything twice. He counts the zombies twice, checks the fuse twice, and signs every letter twice. His pen supplier is delighted.",
            "Peashooter + Peatato Mine",
            stats: new[] { "Damage", "30 x2/1.5s" }, special: new[] {
                "Fires two potato peas 0.15s apart per attack, each dealing 30 damage.",
                "Can shoot before emerging. Attack interval decreases as zombies approach, down to 0.5s. Death launches 36 potato peas in a ring."
            });

        public static readonly AlmanacEntry SprucePot = Plant(
            "Spruce Pot", "Spruce Pot supports a plant and improves the firepower of a Spruce Sharpshooter fusion planted inside it.",
            "Spruce Pot has adjusted every grain of soil to the perfect angle. His occupant asked for a cushion. He offered a precisely calibrated pine needle instead.", "Spruce Sharpshooter + Flower Pot",
            special: new[] {
                "Allows a plant to grow on a roof tile.",
                "Its occupant gains 25% damage and 25% attack speed if it belongs to the Spruce Sharpshooter fusion family. Spruce Ballista is excluded.",
                "No bonus to neighbouring plants or unrelated occupants. Multiple bonuses do not stack.",
                "The bonus ends when the occupant leaves or the pot dies; it does not permanently change the plant's statistics."
            });

        public static readonly AlmanacEntry BigCrunchweed = Plant(
            "Big Crunchweed", "Big Crunchweed repels nearby zombies with explosive contact attacks and can release a miniature Big Crunch Squash.",
            "Big Crunchweed calls it a small gardening experiment. The garden has requested a second opinion.", "Big Crunch Squash + Spikeweed", usage:"Odyssey Mode | Strong Odyssey",
            stats: new[] { "Damage", "20/1.5s" }, special:new[]{"Contact attacks damage and knock back zombies, with an explosion at impact.","Each attack that hits a zombie has a 35% chance to release a native miniature Big Crunch Squash: six forward hops, explosions on landing and twelve cosmic fragments on the final landing.","Each miniature deals 450 base damage (one eighth of Big Crunch Squash's 3600)."});
        public static readonly AlmanacEntry Lureweed = Plant(
            "Lureweed", "Lureweed hurts zombies that step on it, dealing twice as much contact damage to those carrying metal equipment.",
            "Lureweed insists the sign says FREE PARKING, not FREE PIERCING. The buckets disagree.", "Spikeweed + Magnet-shroom",
            stats: new[] { "Damage", "20/1s" },
            special: new[] {
                "Deals 40 contact damage instead of 20 while the target has a recognised metal helmet, shield or tool that is still equipped and intact.",
                "The bonus ends when the equipment breaks or is removed. Does not pull off, steal or store equipment."
            });

        public static readonly AlmanacEntry RainShroom = Plant(
            "Rain-shroom", "Rain-shroom lobs water drops and spends ice charges to throw stronger ice cubes.",
            "Rain-shroom packed an umbrella. The forecast came from inside his basket.", "Lob-shroom + Aloe Aqua",
            stats: new[] { "Damage", "20/3s" },
            special: new[] {
                "Stacks up to three on one tile. Immune to freeze and glaciation.",
                "Gains 1 ice charge from a snowball, 1 from a snow trident and 15 from Ice-shroom. Ice Pot supplies one charge every 5s to each Rain-shroom planted in it.",
                "With a charge, replaces a water drop with an ice cube and spends exactly one charge: double projectile damage, Deep Chill and 40 Cryo points.",
                "Deep Chill slows zombies and also affects Frost Legionnaires; Zombonis are immune. Deals four times damage to frozen zombies."
            });

        public static readonly AlmanacEntry BoltShroom = Plant(
            "Bolt-shroom", "Bolt-shroom lobs electric spores that can arc to a second zombie.",
            "Bolt-shroom was told to stay grounded. He bought a basket and immediately misunderstood the assignment.", "Electronion + Lob-shroom",
            stats: new[] { "Damage", "20/1.5s" },
            special: new[] {
                "Stacks up to three on one tile. Lobs its shots at zombies in its lane.",
                "Each projectile hit has a 20% chance to electrocute the nearest other hostile zombie within 1.6 units of the victim.",
                "The extra hit deals the projectile's damage. It cannot trigger another arc."
            });

        public static readonly AlmanacEntry MiniGarlic = Plant(
            "Mini Garlic", "Mini Garlic sends biting zombies into another lane while losing at most 10 HP per bite.",
            "Mini Garlic bought a large sign saying THIS WAY. Nobody can read it through their tears.", "Puff-shroom + Garlic",
            stats: new[] { "Toughness", "150" },
            special: new[] {
                "Stacks up to three on one tile.",
                "Zombies that bite it change lanes. Each bite removes at most 10 HP; this is not protection against every form of damage.",
                "Short plant: evades straight-firing projectiles."
            });

        public static readonly AlmanacEntry Bamblocky = Plant(
            "Bamblocky", "Bamblocky stops incoming zombies by trading its own HP for contact damage.",
            "Bamblocky insists he is not short. He is simply storing the rest of his height for emergencies.", "Puff-shroom + Bamblock",
            stats: new[] { "Toughness", "750" },
            special: new[] {
                "Stacks up to three on one tile. Immune to crushing.",
                "On contact, defeats a zombie whose HP does not exceed its own, losing HP equal to that zombie's HP.",
                "Against a zombie with more HP, deals damage equal to its remaining HP and destroys itself.",
                "Other plants cannot absorb damage for it."
            });

        public static readonly AlmanacEntry FlashpointShroom = Plant(
            "Flashpoint-shroom", "Flashpoint-shroom fires Apeacalypse Minigun's projectiles, with a 20% chance per shot of an additional ice spore.",
            "Flashpoint-shroom keeps a fire extinguisher and a blanket nearby. Neither is for him.", "Flurry-shroom + Spicicle",usage:"Odyssey Mode | Strong Odyssey",
            stats: new[] { "Damage", "20/1.5s" }, special:new[]{"On becoming scared, self-destructs, freezes hostile zombies on screen for 4 seconds and burns its lane with a Jalapeno effect.","Flurry-, Speedy- and Speediest-shroom in the surrounding 5 x 5 gain 25% damage and firing speed. Multiple auras do not stack; leaving range removes the bonus."});
        public static readonly AlmanacEntry MoonBloom = Plant(
            "Moon Bloom", "Moon Bloom calls down the Night Roof moon, then disappears.",
            "The neighbors asked her to turn down the moon. Moon Bloom misunderstood and brought it closer.",
            null, seedPacket: (100, 90f),
            special: new[] { "After being planted, completes her call and fully heals every living plant.",
                "The moon stays for seven minutes. Another call refreshes it without creating a second moon.",
                "An active Blood Moon is not replaced." });

        public static readonly AlmanacEntry Stormion = Plant(
            "Stormion", "Sends thunderclouds to electrocute zombies.",
            "Stormion checked the forecast. Three chances of lightning, all at once.", "Upgrade card on Electronion",
            stats: new[] { "Damage", "100/1.5s" },
            special: new[] {
                "Upgrade card: plant on Electronion, never on an empty tile. Available in the Night Roof upgrade column.",
                "Up to three clouds select three different random hostile zombies anywhere on the lawn.",
                "Each cloud travels above its target and repeatedly electrocutes it until it dies. It then returns to Stormion before seeking another target."
            });
        public static readonly AlmanacEntry Blizzarnion = Plant(
            "Blizzarnion", "Sends icy thunderclouds to electrocute and chill zombies.",
            "Blizzarnion writes the weather forecast in ice crystals. The other plants still have trouble reading it: by the time they reach the weekend, their leaves are numb.", "Stormion + Ice-shroom",
            stats: new[] { "Damage", "100/1.5s" },
            special: new[] { "Up to three clouds target different random hostile zombies anywhere on the lawn.", "Each cloud follows its target, striking and applying Chill until the zombie dies. The cloud then returns to Blizzarnion before seeking another target." });
        public static readonly AlmanacEntry AuroraCabbage = Plant(
            "Aurora Cabbage", "Hurls six radiant cabbages and summons an auroral moon.",
            "Aurora Cabbage used to collect postcards of distant skies. Now the other plants send him their photographs: somehow, no two nights under his aurora ever look quite the same.", "Selene Cabbage + Subzero Star", usage: "Odyssey Mode | Ultimizer",
            stats: new[] { "Toughness", "300", "Damage", "800 x 6/2s", "Recharge", "60s" },
            special: new[] { "Costs 1000 Sun. Each of the six cabbages deals 800 base damage and freezes zombies.", "Automatically summons a moon every 30s; the 1000-coin ultimate also summons it. The moon lasts 30s and restores 700 HP per second to plants for each Aurora Cabbage on the lawn.", "The moon deals 4800 damage per second to hostile zombies and freezes them." });

        public static readonly AlmanacEntry ShrapnelShroom = Plant(
            "Shrapnel-shroom", "Shrapnel-shroom fires piercing poison shards and stacks up to three on one tile like Puff-shroom. Its special shot can turn a poisoned victim into a toxic cloud or a black hole.",
            "Shrapnel-shroom labels every crate with a skull, then a second skull for clarity. Axion Orbiter asked for a safety manual. He sent a third skull.",
            "SP Gatling Icicle-shroom + Axion Orbiter", usage: "Odyssey Mode | Ultimizer",
            stats: new[] { "Damage", "40/1.5s" }, special: new[] {
                "Base damage is 40 per normal shot; every fourth is a special shot.",
                "Retains the three normal shots and fourth special shot, native penetration and Odyssey splitting modifier. Poison replaces Chill and Cryo points: each surviving hit applies Toxic Effect for 10s and 5 Poison points.",
                "Poisoned targets receive the SP damage bonus instead of frozen targets. Special shots retain their native 12x base damage and deal 48x base damage against already poisoned targets.",
                "Only a direct special-shot kill of an already poisoned zombie triggers a field: 75% a native Poison Cloud, 25% Axion Orbiter's native black hole instead. Never both.",
                "No field on normal-shot kills, unpoisoned victims, surviving targets or later poison damage."
            });

        public static readonly AlmanacEntry TachyonCollider = Plant(
            "Tachyon Collider", "Tachyon Collider fires Doom-Hypno Spikes in both directions and channels icy lasers through Plantern fusions.",
            "Tachyon Collider insists his experiments are perfectly safe. He has the paperwork to prove it, signed tomorrow afternoon. The safety inspector would like to know why her signature is already on it.",
            "Photon Splitter + Thornminator", usage: "Odyssey Mode | Ultimizer",
            stats: new[] { "Toughness", "6000", "Damage", "300/1.5s", "Recharge", "60s" },
            special: new[] {
                "Ultimizer: a tier above Strong Odyssey. Costs 1000 Sun.",
                "Normal volley: one Thornminator spike forward, two successive spikes backward. Rear spikes bounce at the screen edge and return, like Split-pea. Retains the native spike effects.",
                "A Plantern fusion anywhere in the same lane replaces normal spikes with Photon Splitter's attack laser: 600 DPS against the nearest enemy, with Chill. No connecting beam.",
                "Every 200 personal kills triggers a 6s ultimate. Extra kills are carried over; ultimates cannot overlap.",
                "Without a Plantern fusion: two spikes forward and four backward every 0.3s. With one: two lane-piercing rays, each dealing 1500 DPS and applying Chill.",
                "During a projectile ultimate, placing a Plantern fusion converts only its side to a ray. The other side keeps firing. The remaining duration is unchanged; the next ultimate checks the lane again."
            });

        public static readonly AlmanacEntry Ceasarweed = Plant(
            "Ceasarweed", "Ceasarweed throws more salads when projectiles miss.",
            "Ceasarweed brought lunch for everyone. Nobody asked for a second helping.",
            "", stats: new[] { "Toughness", "4000", "Damage", "80/3s" },
            special: new[] {
                "Throws 1 + the previous volley's missed salads, up to 10. Other missed lobbed projectiles also add one salad.",
                "Each hit butters the zombie for 4s.",
                "Normal zombies and Zombonis ignore him. Gargantuars can still attack him."
            }, conversion: "Spikeweed <-> Melon-pult");
        public static readonly AlmanacEntry SolarFirnace = Plant(
            "Solar Firnace", "Solar Firnace produces Sun until his timer runs out. Click him to buy more time.",
            "His alarm clock goes off every morning. He pays it to come back later.",
            "Firnace + Sunflower", stats: new[] { "Toughness", "4000", "Lifetime", "90s", "Sun Output", "25/25s" },
            special: new[] {
                "Click to spend 100 Sun and add 45s. Each purchase costs 50 more Sun than the last.",
                "Protects the plant below from snow freezing.",
                "Turns back into Firnace when his time runs out."
            });

        public static readonly AlmanacEntry LotusPumpkin = Plant(
            "Lotus Pumpkin",
            "Lotus Pumpkin converts the punishment she receives into healing for the plant inside.",
            "Lotus Pumpkin keeps a calm smile through every bite. She says serenity is easy when every bruise can be turned into somebody else's recovery.",
            "Pumpkin + Snow Lotus",
            stats: new[] { "Toughness", "4000" },
            special: new[]
            {
                "Protects one plant on the same tile.",
                "Gains charges over time and when she loses HP.",
                "At 5 charges, heals the protected plant for up to 600 Toughness instead of healing herself."
            }
        );

        public static readonly AlmanacEntry Bambnut = Plant(
            "Bambnut",
            "Bambnut is a defensive plant that punishes zombies for getting too close.",
            "Bambnut studied patience under Wall-nut and retaliation under Bamboo. His final lesson was simple: stand still and let the problem hit you first.",
            "Bamboo + Wall-nut",
            stats: new[] { "Toughness", "4000" },
            special: new[]
            {
                "Blocks zombies like a Nut-type defensive plant.",
                "Counterattacks zombies that collide with or bite him."
            }
        );

        public static readonly AlmanacEntry IcebergShroom = Plant(
            "Iceberg-shroom",
            "Iceberg-shroom freezes the lawn for twice as long as an Ice-shroom.",
            "\"This is not excessive,\" Iceberg-shroom insists from beneath several tons of ice. \"The lawn simply needed a longer winter.\"",
            "Ice-shroom + Ice-shroom",
            stats: new[] { "Damage", "40" },
            special: new[]
            {
                "Freezes normal zombies for 8 seconds.",
                "Ice-immune zombies cannot be frozen, but are slowed to 50% movement speed for 8 seconds."
            }
        );

        public static readonly AlmanacEntry WitchfirePumpkin = Plant(
            "Witchfire Pumpkin",
            "Witchfire Pumpkin empowers the plant she protects, then sacrifices it to fuel catastrophic fire.",
            "Witchfire Pumpkin refuses to discuss what feeds the flame. She would much rather talk about lavender, moonlight, and why nobody should inspect the inside of her shell.",
            "Pyro Pumpkin + Doom Pumpkin",
            "Odyssey Mode",
            new[] { "Toughness", "4000", "Sacrifice Cooldown", "45s" },
            new[]
            {
                "While unlit, the protected grounded plant deals ×2 damage, heals 50 Toughness per second and deals one-third of its final damage in a 1×1 area.",
                "When lit and ready, consumes the protected plant and creates both Doom-shroom and Jalapeno effects. Each deals 1800 + (stored energy ×10) damage.",
                "A sacrifice grants energy based on the plant's Sun cost. Doom-shroom and Jalapeno fusions are returned as cards and grant 3600 energy.",
                "Kills on Enflamed or Irritated zombies and nearby Doom explosions provide additional energy.",
                "When Witchfire Pumpkin dies, she releases both explosions without sacrificing another plant."
            },
            new[]
            {
                "Grenades — replaces the local Doom effect with one Doom Bomb thrown into every lane.",
                "Radiation — deals 100 damage every 0.2 seconds nearby; kills increase both damage and radius."
            }
        );

        public static readonly AlmanacEntry NuttySharpshooter = Plant(
            "Nutty Sharpshooter",
            "Nutty Sharpshooter combines a Wall-nut shell with heavy, crowd-controlling needles.",
            "Nutty Sharpshooter says the armor improves his aim. The dents, ricochets and zombies shoved into one another are all part of the calculation. Probably.",
            "Spruce Sharpshooter + Wall-nut",
            stats: new[] { "Toughness", "4000", "Damage", "30/1.5s" },
            special: new[]
            {
                "Needles pierce once and knock every struck zombie back by 0.5 tiles.",
                "Projectiles no longer ignore handheld armor.",
                "Immune to Freeze and Glaciation."
            }
        );

        public static readonly AlmanacEntry InfernoTorchflower = Plant(
            "Inferno Torchflower",
            "Inferno Torchflower stores Sun while ignited and releases it with a growing multiplier.",
            "Inferno Torchflower calls the reserve her sunny-day fund. Her accountant calls it an unsafe furnace full of concentrated sunlight.",
            "",
            stats: new[] { "Sun Output", "25/25s", "Maximum Energy", "250", "Maximum Multiplier", "×2.5" },
            special: new[]
            {
                "Before ignition, behaves like a normal Torchflower and drops Sun automatically.",
                "Each Jalapeno fire line grants 50 energy. While lit, stores produced and extracted Sun.",
                "Click to release the reserve. Every 50 energy adds ×0.5 to the payout, then the reserve and energy reset."
            },
            conversion: "Sunflower <-> Torchwood"
        );

        public static readonly AlmanacEntry PumpkinPodbomber = Plant(
            "Pumpkin Podbomber",
            "Pumpkin Podbomber protects a shooter, copies its volleys and regularly replaces them with explosives.",
            "Pumpkin Podbomber learned tactical arithmetic: one, two, three, BOOM. Cherryshooter keeps answering every number with BOOM, which has not helped the lesson.",
            "",
            stats: new[] { "Toughness", "4000", "Attack Rate", "50% of copied shooter" },
            special: new[]
            {
                "Copies the projectile count, damage, type and targeting of a compatible Pea-family plant inside.",
                "Every fourth copied volley becomes Explode-o-peas.",
                "With Cherryshooter inside, every copied projectile is explosive and the attack interval becomes 3 seconds.",
                "Using the Shovel removes the pod and returns an Explode-o-shooter card."
            },
            conversion: "Pumpkin <-> Shovel"
        );

        public static readonly AlmanacEntry CherryStarBomber = Plant(
            "Cherry StarBomber",
            "Cherry StarBomber fills the lawn with two rapid volleys of explosive Cherry Stars.",
            "Cherry StarBomber insists that ten stars are not excessive. A complete tactical constellation simply requires proper coverage—and a second volley for certainty.",
            "",
            "Odyssey Mode | Epic Odyssey",
            new[] { "Damage", "300×10/1.5s" },
            new[]
            {
                "Each attack fires two consecutive volleys of five Cherry Stars.",
                "Uses the Cherry Stars created when Gatling Cherrybomber projectiles pass through Inferno Starwood."
            },
            new[]
            {
                "Guided Constellation — Cherry Stars home in on zombies.",
                "Stellar Momentum — after travelling 3 tiles, Cherry Stars grow and deal ×2 damage.",
                "Rolling Helpers — every Jugger-nut creates a Rolling Wall-nut in its lane every 60 seconds."
            },
            "Starfruit <-> Peashooter"
        );

        public static readonly AlmanacEntry NotAPea = Plant(
            "Not-a-pea",
            "Not-a-pea fires saw-peas that pierce crowds and can remain lodged in zombies.",
            "Not-a-pea is tired of being asked whether he is a pea pretending to be a saw or a saw pretending to be a pea. He cut the interview short.",
            "Saw-me-not + Peashooter",
            stats: new[] { "Damage", "20/1.5s" },
            special: new[]
            {
                "Saw-peas pierce every zombie in their path.",
                "Each hit has a 25% chance to attach the saw to that zombie.",
                "An attached saw deals 10 damage every 1.5 seconds for 10 seconds."
            }
        );

        public static readonly AlmanacEntry NotAStormCommando = Plant(
            "Not-a-storm Commando",
            "Not-a-storm Commando replaces Pea-storm Commando's entire volley with persistent saw-peas.",
            "Every mission is described as surgical precision. Nobody argues after the briefing ends with six smoking barrels and a pile of sawdust.",
            "Saw-me-not + Pea-storm Commando",
            "Odyssey Mode | Epic Odyssey",
            new[] { "Projectile Damage", "20 each", "Attached Damage", "10/1.5s for 10s" },
            new[]
            {
                "Keeps Pea-storm Commando's attack interval, firing angles and projectile count.",
                "Every saw-pea pierces and has a 25% chance per hit to attach to its victim."
            }
        );

        public static readonly AlmanacEntry FrostFurflower = Plant(
            "Frost Furflower",
            "Frost Furflower produces Sun and turns direct snowball hits into a profitable cold snap.",
            "Frost Furflower considers snowball fights a renewable-energy program. Her frozen neighbors have requested a less interactive funding model.",
            "Hoarfrost Lichen + Sunflower",
            stats: new[] { "Sun Output", "25/25s", "Snowball Bonus", "100 Sun" },
            special: new[]
            {
                "Produces Sun with the normal Sunflower cycle.",
                "When struck by a snowball, immediately drops 100 Sun.",
                "The hit freezes every other freezable plant in the surrounding 3×3 area."
            }
        );

        public static readonly AlmanacEntry Doomtronion = Plant(
            "Doomtronion",
            "Doomtronion channels nearby Amp-nions into irradiated chain lightning and unstable Doom reactions.",
            "Doomtronion asks everyone to stop measuring the glow. The Geiger counter cannot respond because it has been screaming since breakfast.",
            "Amp-nion + Doom-shroom",
            stats: new[] { "Damage", "100/1.5s", "Attack Range", "5×5" },
            special: new[]
            {
                "Each idle Amp-nion or Doomtronion in range adds 150 damage to the attack.",
                "Lightning arcs to up to 3 nearby zombies for half damage.",
                "Irradiates susceptible zombies struck by the lightning.",
                "Each struck zombie has a 25% chance to trigger a craterless 1800-damage Doom-shroom explosion."
            }
        );

        public static readonly AlmanacEntry LichenPea = Plant(
            "Lichen-pea",
            "Lichen-pea chills zombies and may freeze friendly plants around each victim.",
            "Lichen-pea calls the white coat winter camouflage. His teammates call it advance warning to stand somewhere else.",
            "Hoarfrost Lichen + Peashooter",
            stats: new[] { "Damage", "20/1.5s" },
            special: new[]
            {
                "Peas inflict Cold on every zombie they hit.",
                "Each hit has a 25% chance to freeze 2–4 random freezable plants in the surrounding 3×3 area."
            }
        );

        public static readonly AlmanacEntry LogicBlover = Plant(
            "Logic Blover",
            "Logic Blover remains on the lawn, blows zombies backward and assigns a random status to each one.",
            "Logic Blover calculates every possible outcome before choosing one at random. Somehow, he considers this proof that luck is perfectly logical.",
            "",
            "Harvest Mode",
            new[] { "Toughness", "300" },
            new[]
            {
                "Each zombie independently receives Ember, Cold, Butter or Poison.",
                "While present, using Blover, Lucky Blover or Mimic Rye adds 5%, 15% or 16% Gift Box luck respectively.",
                "Every Gift Box rolls the accumulated luck chance.",
                "Using a Gold Bean spends 10,000 money to make Logic Blover blow again."
            }
        );

        public static readonly AlmanacEntry SolarSharpshooter = Plant(
            "Solar Sharpshooter",
            "Solar Sharpshooter converts every successful piercing hit into Sun.",
            "Solar Sharpshooter never misses an opportunity to make hay while the Sun shines. Zombies object to being classified as opportunities.",
            "Spruce Sharpshooter + Sunflower",
            stats: new[] { "Damage", "30/1.5s", "Sun per Hit", "25" },
            special: new[]
            {
                "Projectiles pierce multiple zombies.",
                "Each zombie hit gives 25 Sun."
            }
        );

        public static readonly AlmanacEntry SeaBallista = Plant(
            "Sea Ballista",
            "Sea Ballista occupies two aquatic tiles and fires delayed explosive bolts at short range.",
            "Sea Ballista claims the tide retrieves every bolt for reuse. Nobody has asked how that works after the bolt explodes.",
            "Spruce Ballista + Sea-shroom",
            stats: new[] { "Damage", "80/3s", "Range", "3.5 tiles" },
            special: new[]
            {
                "Aquatic plant occupying two adjacent tiles.",
                "Bolts pierce twice and explode 0.3 seconds after striking a zombie.",
                "The delayed explosion knocks the struck zombie backward."
            }
        );

        public static readonly AlmanacEntry SeaSharpshooter = Plant(
            "Sea Sharpshooter",
            "Sea Sharpshooter matures through three stages, gaining stronger projectiles as it grows.",
            "Sea Sharpshooter says growing underwater builds character. It also builds much sharper ammunition.",
            "Spruce Sharpshooter + Sea-shroom",
            stats: new[] { "Damage", "20 → 40 → 60/1.5s", "Growth Interval", "30s" },
            special: new[]
            {
                "Aquatic plant with three growth stages.",
                "Starts at 65% size, grows to 82%, then reaches full size."
            }
        );

        public static readonly AlmanacEntry ThreeBuckpeater = Plant(
            "Three-Buckpeater",
            "Three-Buckpeater fires armor-breaking iron peas across three lanes.",
            "Three-Buckpeater could not decide which lane needed the bucket most, so he selected all three.",
            "Threepeater + Bucket",
            stats: new[] { "Damage", "80/1.5s per lane" },
            special: new[]
            {
                "Attacks its own lane and both adjacent lanes.",
                "Iron peas knock zombies backward and instantly destroy Type 2 armor."
            }
        );

        public static readonly AlmanacEntry Pineshooter = Plant(
            "Pineshooter",
            "Pineshooter launches whole pine trees that turn zombies into projectiles of their own.",
            "Pineshooter was told that throwing the entire tree was wasteful. Nobody volunteered to retrieve one from the horde.",
            "Peashooter + Spruce Sharpshooter",
            stats: new[] { "Damage", "40/1.5s" },
            special: new[]
            {
                "Each pine knocks the first zombie hit backward.",
                "If that zombie collides with another zombie, both take 40 extra damage and are briefly stunned.",
                "Immune to Freeze and Glaciation."
            }
        );

        public static readonly AlmanacEntry Icytronion = Plant(
            "Icytronion",
            "Icytronion channels nearby Amp-nions into freezing chain lightning.",
            "Icytronion insists lightning cannot be cold. The frozen zombies are currently unable to disagree.",
            "Amp-nion + Ice-shroom",
            stats: new[] { "Damage", "100/1.5s", "Attack Range", "5×5" },
            special: new[]
            {
                "Each idle Amp-nion or Icytronion in range adds 150 damage.",
                "Lightning arcs to up to 3 nearby zombies for half damage.",
                "Each victim is slowed for 10 seconds and has a 25% chance to be frozen.",
                "Immune to Freeze and Glaciation."
            }
        );

        public static readonly AlmanacEntry SakuraSharpshooter = Plant(
            "Sakura Sharpshooter",
            "Sakura Sharpshooter fires explosive blossom-thorns and amplifies nearby Explode-o-shooter chain reactions.",
            "Sakura Sharpshooter calls the petals decorative. Zombies stopped believing her after one blossom triggered three explosions.",
            "Cherry Bomb + Spruce Sharpshooter",
            stats: new[] { "Damage", "30/1.5s" },
            special: new[]
            {
                "Each thorn has a 15% chance to create a Cherry Bomb explosion on impact.",
                "A zombie damaged by a nearby Explode-o-shooter blast has a 50% chance to explode for the blast's full damage.",
                "A successful chain reaction also makes one random zombie in the surrounding 3×3 explode for half damage."
            }
        );

        public static readonly AlmanacEntry BorealOrchid = Plant(
            "Boreal Orchid",
            "Boreal Orchid periodically covers her lane with a stationary Boreal Wave.",
            "Boreal Orchid does not ask the night to become brighter. She teaches darkness how to bloom.",
            "",
            stats: new[] { "Toughness", "300", "Boreal Wave", "Every 35s" }, seedPacket: (150, 15f),
            special: new[]
            {
                "The wave boosts plants in its lane for 10 seconds.",
                "Night plants in the lane gain 35% damage, Toughness, attack speed, production speed and movement speed.",
                "Plantern receives the boost and generates Boreal Points instead of Lumos Points."
            }
        );

        public static readonly AlmanacEntry BounceShroom = Plant(
            "Bounce-shroom",
            "Bounce-shroom tosses zombies that step on it about one and a half tiles back in a short arc, then rests.",
            "Boing.",
            "",
            stats: new[] { "Toughness", "300" }, seedPacket: (75, 15f),
            special: new[]
            {
                "Bounces multiple zombies in its lane when they step on it.",
                "Rests for 5 seconds between bounces.",
                "Cannot be taken by Bungee Zombies."
            }
        );

        public static readonly AlmanacEntry SuperaquaShroom = Plant(
            "Superaqua-shroom",
            "Superaqua-shroom fights at melee range and shares its icy energy with Super Sharpshooters.",
            "A sharpened blade and a cold head make a powerful partnership.",
            "",
            "Advanced Alt",
            stats: new[] { "Melee Damage", "40/1.5s", "Ice Charges", "Up to 15" },
            special: new[]
            {
                "Its opening slash grants one ice charge to every Super Sharpshooter on the lawn and counters Green Signals.",
                "Its own ice charges raise their firing speed by 4% each, up to 60%.",
                "Gains ice charges when frozen or supplied by Firnurse, up to 15. Charged slashes deal extra damage and chill zombies."
            },
            conversion: "Spruce Sharpshooter <-> Sword-shroom"
        );

        public static readonly AlmanacEntry PulseShroom = Plant(
            "Pulse-shroom",
            "Pulse-shroom bounces intruders and sends a brief Boreal pulse through nearby night plants.",
            "It insists that every bounce has an echo.",
            "Bounce-shroom + Boreal Orchid",
            stats: new[] { "Toughness", "450", "Recharge", "Medium" },
            special: new[]
            {
                "Each successful bounce boosts night plants in the surrounding 3×3 for 10 seconds.",
                "Each bounce has a 25% chance to release Boreal Orchid's full-lane wave.",
                "Bounces zombies about one and a half tiles and rests for 5 seconds."
            }
        );

        public static readonly AlmanacEntry BomberDrone = Plant(
            "Bomber Drone",
            "Bomber Drone hovers above the lawn and fires Cherryshooter projectiles.",
            "Bomber Drone says the cherries are perfectly safe. The emergency landing button remains suspiciously red.",
            "Cherryshooter + Blover",
            stats: new[] { "Damage", "40/1.5s" },
            special: new[]
            {
                "Flying plant.",
                "Uses Cherryshooter projectiles. They do not explode on impact.",
                "If the straight-shooting plant directly below attacks faster than once every 1.5 seconds, Bomber Drone matches its attack interval."
            }
        );

        public static readonly AlmanacEntry FrostbiteDrone = Plant(
            "Frostbite Drone",
            "Frostbite Drone hovers above the lawn and fires Snow Pea projectiles.",
            "Frostbite Drone prefers to keep a cool head. Being several feet above everyone else certainly helps.",
            "Snow Pea + Blover",
            stats: new[] { "Damage", "20/1.5s" },
            special: new[]
            {
                "Flying plant.",
                "Fires Snow Pea projectiles that chill zombies.",
                "If the straight-shooting plant directly below attacks faster than once every 1.5 seconds, Frostbite Drone matches its attack interval."
            }
        );

        public static readonly AlmanacEntry IceLordCactus = Plant(
            "Ice-Lord Cactus",
            "Ice-Lord Cactus changes firing patterns to dominate both ground and airborne zombies.",
            "Ice-Lord Cactus insists the frozen crown is not attached to his head. Nobody has been brave enough to verify the claim.",
            "Ice Cactus + Iceberg-shroom",
            "Odyssey Mode",
            new[] { "Ground Attack", "40×3/2s", "Air Attack", "160/1s" },
            new[]
            {
                "Fires three Ice Cactus projectiles against grounded targets and one raised projectile against airborne targets.",
                "Deals ×4 damage to airborne zombies.",
                "Freezes normal zombies for 8 seconds.",
                "Ice-immune zombies cannot be frozen, but are slowed to 50% movement speed for 8 seconds."
            }
        );

        public static readonly AlmanacEntry ScoviliaPepper = Plant(
            "Scovilia Pepper",
            "Scovilia Pepper unleashes Jalapeno fire across three lanes at once.",
            "Scovilia Pepper stopped measuring heat in Scoville units after the thermometer resigned.",
            "Jalapeno + Jalapeno",
            stats: new[] { "Damage", "1800", "Range", "3 lanes" },
            special: new[]
            {
                "Burns every zombie in its own lane and both adjacent lanes."
            }
        );

        public static readonly AlmanacEntry AtomrayShroom = Plant(
            "Atomray-shroom",
            "Atomray-shroom fires a slowing energy ray and destabilizes the lawn with Demise-shroom effects.",
            "Atomray-shroom says the blue warning glow is simply a courteous reminder to stand somewhere else.",
            "",
            "Odyssey Mode",
            new[] { "Damage", "10/1.5s", "Demise Chance", "25% per attack" },
            new[]
            {
                "The ray slows its target for 3 seconds.",
                "Each attack has a 25% chance to trigger a Demise-shroom effect at the target.",
                "Triggers a Demise-shroom effect when it dies.",
                "Each nearby Atomheart Plantern increases attack speed by 25%, down to a minimum interval of 0.5 seconds."
            },
            conversion: "Plantern <-> Fume-shroom"
        );

        public static readonly AlmanacEntry CherryCabbage = Plant(
            "Cherry Cabbage",
            "Cherry Cabbage lobs volatile cabbages that become more dangerous as zombies approach the house.",
            "Cherry Cabbage has a strict doorstep policy. The closer an uninvited guest gets, the less polite his welcome becomes.",
            "Cherry Bomb + Cabbage-pult",
            stats: new[] { "Damage", "40-160/3s" },
            special: new[] {
                "Damage increases from 40 at the far edge of the lawn to 160 next to the house.",
                "Each cabbage has a 15%-60% chance to explode on impact, increasing as its impact gets closer to the house.",
                "Explosions deal additional area damage equal to the projectile's damage."
            }
        );

        public static readonly AlmanacEntry LobShroom = Plant(
            "Lob-shroom",
            "Lob-shroom launches spores in an arc and can share a tile with other Puff-shrooms.",
            "Lob-shroom claims the basket makes every spore more aerodynamic. The spores refuse to comment.",
            "",
            stats: new[] { "Damage", "20/1.5s", "Toughness", "300" }, seedPacket: (0, 7.5f),
            special: new[]
            {
                "Lobs Puff-shroom spores at zombies.",
                "Can be stacked on the same tile like Puff-shroom."
            }
        );

        public static readonly AlmanacEntry BumpingShroom = Plant(
            "Bumping-shroom",
            "Bumping-shroom bounces nearby zombies, then pelts them with three lobbed spores.",
            "Bumping-shroom insists the three-story spring is perfectly stable. Nobody has volunteered to test the claim twice.",
            "3 Lob-shrooms + Bounce-shroom",
            stats: new[] { "Spore Damage", "20 x3", "Toughness", "600", "Rest", "5s" },
            special: new[]
            {
                "Requires three Lob-shrooms and one Bounce-shroom on the same tile.",
                "Bounces nearby ground zombies about 1.5 tiles back.",
                "After bouncing, lobs three spores among the nearest zombies in its lane, reusing targets if fewer than three remain.",
                "Immune to Bungee Zombie and Catapult Zombie attacks."
            }
        );

        public static readonly AlmanacEntry SparkShroom = Plant(
            "Spark-shroom",
            "Spark-shroom tosses zombies that step on it, then makes each tossed zombie discharge lightning into a nearby zombie.",
            "Spark-shroom calls it conductive momentum. The zombies call it extremely rude.",
            "Electronion + Bounce-shroom",
            stats: new[] { "Lightning Damage", "100", "Toughness", "300", "Rest", "5s" },
            special: new[]
            {
                "Bounces nearby ground zombies about 1.5 tiles back.",
                "Each bounced zombie electrocutes the nearest other zombie in Electronion range.",
                "The bounced zombie is never struck by its own discharge.",
                "Cannot be taken by Bungee Zombies."
            }
        );

        public static readonly AlmanacEntry SauerkrautPult = Plant(
            "Sauerkraut-pult",
            "Sauerkraut-pult changes ammunition according to how far the target has advanced across the lawn.",
            "Sauerkraut-pult calls the close-range shot a focused fermentation. Pepper Popper calls it lunch with consequences.",
            "Garbage-pult + Pepper Popper",
            "Odyssey Mode",
            new[] { "Focus Damage", "300/3s", "Splash Damage", "100/3s" },
            new[]
            {
                "Focus Mode targets zombies 1-5 tiles from the house, dealing high single-target damage and inflicting Enflamed.",
                "Splash Mode targets zombies 6-10 tiles from the house, dealing moderate area damage and inflicting Poison.",
                "Changes ammunition when switching modes."
            }
        );

        public static readonly AlmanacEntry SawMyPot = Plant(
            "Saw-my-pot",
            "Saw-my-pot boosts every Saw-me-not fusion planted on top of it.",
            "Saw-my-pot likes helping the whole family stay sharp. Very, very sharp.",
            "Saw-me-not + Flower Pot",
            stats: new[] { "Damage Boost", "+50%" },
            special: new[]
            {
                "Saw-me-not fusions planted on it deal 50% more damage."
            }
        );

        public static readonly AlmanacEntry Bamboom = Plant(
            "Bamboom", "Bamboom takes hits like Bamblock, heals from nearby Cherry Bomb blasts and explodes when defeated.",
            "Bamboom has been put in charge of the fireworks. He's sorted the colours, checked the fuses and prepared a little speech. Nobody asked for the speech. He practises it anyway, very quietly, while everyone else counts backwards.",
            "Bamblock + Cherry Bomb", stats: new[] { "Toughness", "1500", "Explosion Damage", "1800" },
            special: new[] {
                "Keeps Bamblock's contact attacks and HP consumption.",
                "Cherry Bomb explosions in the surrounding 3 x 3 restore 500 HP, up to his maximum.",
                "Explodes for 1800 damage when defeated. Shovelling or fusing him does not trigger the blast."
            });

        public static readonly AlmanacEntry Reelsnare = Plant("Reelsnare", "Lures nearby zombies into its lane and devours them.", "The berry is not bait, insists Reelsnare. It is an invitation to dinner. He will not elaborate on who is on the menu.", null,
            stats: new[]{"Toughness","300"}, special: new[]{"Pulls ground zombies within two columns ahead and five lanes centered on its own lane toward its mouth.", "Devours up to three nearby zombies at once, then digests for 20s without attracting or eating more."},seedPacket:(125,15f));
        public static readonly AlmanacEntry BalloonShroom = Plant("Balloon-shroom", "Inflates, floats toward the nearest zombie, and pops in an explosion.", "He dreams of being a parade balloon. The zombies have decided to cancel the parade.", null,
            stats: new[]{"Damage","600","Airborne Damage","1200"},special: new[]{"Pops near the nearest zombie, dealing damage to nearby zombies.", "Deals 100% more damage to airborne zombies."},seedPacket:(75,30f));
        public static readonly AlmanacEntry ShadowShroom = Plant("Shadow-shroom", "Spreads a weakening shadow when zombies enter nearby tiles.", "Shadow-shroom prefers to remain unnoticed. He is quite disappointed when someone brings a lantern to the party.", null,
            special: new[]{"Expands its shadow over the surrounding 3×3 tiles. Zombies within it take 25% more damage; overlapping shadows do not stack.", "Zombies ignore Shadow-shroom at night unless a Plantern family plant is within the surrounding 3×3 tiles. During the day, zombies attack it normally."},seedPacket:(50,10f));
        public static readonly AlmanacEntry HydrogenShroom = Plant("Hydrogen-shroom", "Floats toward the nearest zombie and bursts into icy shards.", "She keeps insisting that the weather up there is lovely. Nobody has had the courage to ask her how cold she means.", "Balloon-shroom + Ice-shroom",
            stats: new[]{"Damage","600","Airborne Damage","1200"},special: new[]{"Pops near the nearest zombie, dealing damage to nearby zombies.", "Deals 100% more damage to airborne zombies.", "Surviving zombies hit by the pop receive Chill for 10s."});
        public static readonly AlmanacEntry Snowweed = Plant("Snowweed", "Rolls into nearby zombies and chills them on contact.",
            "Snowweed tried to build a snowman, but the snowman kept rolling away. He has decided to call it a travelling sculpture.", "Tundraweed + Ice-shroom",
            stats: new[] { "Damage", "50/0.25s", "Toughness", "500" },
            special: new[] { "Leaves its tile after one second and rolls toward the leftmost zombie in its lane. If there is no target, slowly rolls right.", "Contact attacks apply Chill for 10s." });
        public static readonly AlmanacEntry Deadweed = Plant("Deadweed", "Rolls into nearby zombies and irradiates them on contact.",
            "Deadweed tried to enter a rolling contest. The judges left as soon as the first mushroom cloud appeared.", "Tundraweed + Doom-shroom",
            stats: new[] { "Damage", "50/0.25s", "Toughness", "500" },
            special: new[] { "Leaves its tile after one second and rolls toward the leftmost zombie in its lane. If there is no target, slowly rolls right.", "Contact attacks apply Irradiation. Each contact has a 15% chance to trigger a Doom-shroom explosion for 1800 damage at the struck zombie, without creating a crater." });
        public static readonly AlmanacEntry StalagmiteShroom = Plant("Stalagmite-shroom", "Swings a sharp ice crystal to slash and chill nearby zombies.",
            "He refuses to stand under the dripstone exhibit. It's not fear, he says; it's professional competition.", "Ice-shroom + Sword-shroom",
            stats: new[] { "Damage", "40/1.5s" },
            special: new[] { "Slashes enemies up to two tiles ahead, piercing Type 2 armor and 200 damage reduction.", "The fusion slash deals 15 times damage up to three tiles ahead and counters Green Signals. A successful counter returns 100 Sun and 90% of the main seed packet recharge.", "The first successful fusion attack freezes susceptible zombies for 4s. Every attack applies Chill for 10s." });
        public static readonly AlmanacEntry RimeShroom = Plant("Rime-shroom", "Bashes enemies with a frosted shield and chills them on impact.",
            "Rime-shroom keeps a little list of everything that has bounced off his shield. He is especially proud of the snowballs.", "Ice-shroom + Shield-shroom",
            stats: new[] { "Toughness", "500", "Damage", "20/1.5s" },
            special: new[] { "Bashes the nearest enemy within 1.5 tiles ahead, knocking it back. Reflects enemy projectiles and takes half their damage.", "On fusion, shield charge knocks enemies within reach back by 1.5 tiles, resists crushing and reduces damage taken by 95% for 1.5s. It destroys Red Signals, returning 100 Sun and 90% of the main seed packet recharge upon success.", "The first successful fusion attack freezes susceptible zombies for 4s. Attacks apply Chill for 10s." });
        public static readonly AlmanacEntry IcyLotus = Plant("Icy Lotus", "Heals nearby plants and freezes zombies with a wave of cold.",
            "Icy Lotus has a very strict bedside manner: all patients must stay still. The zombies in the waiting room have taken that rule rather literally.", "Ice-shroom + Snow Lotus",
            special: new[] { "Immune to freezing and glaciation. Gains one charge every 10s and gains one charge when hit by freezing attacks and 60 charges from a blizzard.", "Spends five charges to awaken and heal plants within a 3×3 area for 50 HP each, followed by at least 2s of rest. In Adventure, the healing-range upgrade extends this area to 5×5.", "Whenever a recovery actually restores HP, freezes susceptible hostile zombies in a centered 5×5 area for 4s." });
        public static readonly AlmanacEntry EndoPea = Plant("Endo-pea", "Shoots burning golden peas and drops fertilizer on hit.",
            "She accepted the Peashooter position as an internship. The garden manager was impressed by her very short, very productive contract.", "Endoflame + Peashooter",
            stats: new[] { "Damage", "20/1.5s", "Range", "Single lane" },
            special: new[] { "Each pea that hits a zombie drops one Fertilizer at the target and burns it without applying the Enflamed status.", "After firing 10 shots, reverts to a Peashooter and produces one additional Fertilizer." });
        public static readonly AlmanacEntry FrostMeNot = Plant("Frost-me-not", "Saws nearby zombies with a ring of icy blades, slowing those it strikes.",
            "Frost-me-not takes great pride in keeping her blades polished. Some of the other flowers wish she would demonstrate her technique a little farther away.", "Saw-me-not + Ice-shroom",
            stats: new[] { "Toughness", "300", "Damage", "8/0.02s" },
            special: new[] { "Splits the saw damage among zombies in reach, dealing at least 1 damage to each.", "Applies Chill for 10s to susceptible zombies hit by the saw, refreshing it while they remain in contact. Regenerates 5 shield points every 0.5s while below maximum shield." });
        public static readonly AlmanacEntry Endofrost = Plant("Endofrost", "Absorbs projectiles to produce Sun and unleashes a freezing blast when it disappears.",
            "Endofrost never joins the others around a campfire. She prefers the company of snowmen, who rarely argue about the temperature.", "Endoflame + Ice-shroom",
            stats: new[] { "Blast Damage", "20" }, special: new[] { "Absorbs plant and zombie projectiles, producing 25 Sun for each. After six, it disappears and drops one Fertilizer.", "Its natural disappearance triggers a lawn-wide Ice-shroom explosion: 20 damage to affected zombies, freezes susceptible zombies for 4s, and follows native exceptions for airborne or resistant targets." });
        public static readonly AlmanacEntry Illuctronion = Plant("Illuctronion", "Electrocutes zombies with pink lightning that can turn them against their own side.",
            "Illuctronion insists the swirling patterns in her eyes are entirely normal. Her neighbors have learned not to stare for too long.", "Hypno-shroom + Electronion",
            stats: new[] { "Damage", "100/1.5s", "Attack Range", "5×5" },
            special: new[] { "Each idle Electronion in range adds 150 damage. Lightning can arc to up to three nearby zombies for half damage.", "Each successful hit on a surviving hostile zombie has a 20% chance to hypnotize it. When charged by an Electronion, the chance rises to 35%." });
        public static readonly AlmanacEntry Obsiflower = Plant("Obsiflower", "Produces Sun and turns chilled zombies into frozen sources of miniature Sun.",
            "Obsiflower's petals are polished every morning. No one has quite figured out where her reflection ends and the little vortex behind her begins.", "Sunflower + Spicicle", usage:"Odyssey Mode | Weak Odyssey",
            stats: new[] { "Toughness", "300", "Sun Production", "25/25s", "Recharge", "50s" },
            special: new[] { "Freezes chilled, unfrozen hostile zombies in a centered 5×5 area for 4s and produces a mini Sun for each successfully frozen zombie.", "Below 20% HP, sacrifices the other plants in its row and burns the row with a Jalapeno blast (1800 damage). Restores 20% of its maximum HP per sacrificed plant and refunds 35% of their Sun costs." });
        public static readonly AlmanacEntry EndoXplosion = Plant("Endo-xplosion", "Absorbs projectiles to produce Sun, then explodes when it disappears.",
            "When the gardener asked what she wanted for her birthday, Endo-xplosion requested a cake with a rather alarming number of candles.", "Endoflame + Cherry Bomb",
            stats: new[] { "Explosion Damage", "1800", "Range", "3×3" },
            special: new[] { "Absorbs up to six projectiles, producing 25 Sun for each.", "Explodes when it disappears naturally. Produces two Fertilizers if the explosion kills at least one zombie; otherwise produces one." });
        public static readonly AlmanacEntry Icebuster = Plant("Icebuster", "Devours a grave and unleashes a chilling blast after finishing it.",
            "He likes his graveyard meals served cold. The other Gravebusters insist he is taking that far too literally.", "Ice-shroom + Gravebuster",
            stats: new[] { "Blast Damage", "20", "Range", "Entire lawn" },
            special: new[] { "After successfully destroying a grave, freezes susceptible zombies for 4s, applies Chill for 10s and damages non-flying zombies." });
        public static readonly AlmanacEntry IcyLithops = Plant("Icy Lithops", "Raises ice spikes beneath nearby zombies to chill them.",
            "Icy Lithops once entered a rock collection competition. The judges kept trying to put the crystals back in the freezer.", "Lithops + Ice-shroom",
            stats: new[] { "Damage", "20/1s", "Range", "3×3" },
            special: new[] { "Short plant. Zombies ignore it.", "Spikes deal damage and apply Chill for 10s on contact." });
        public static readonly AlmanacEntry Pyroctronion = Plant("Pyroctronion", "Channels fiery lightning through approaching zombies and can set an entire lane ablaze.",
            "Pyroctronion is no longer allowed near the garden's power strips. He claims the first three were already smoking when he arrived.", "Electronion + Jalapeno",
            stats: new[] { "Damage", "100/1.5s", "Attack Range", "5×5" },
            special: new[] { "Idle Electronions in range add 150 damage each. Lightning can arc to up to three nearby zombies for half damage.", "Applies Enflamed to zombies hit by lightning.", "When connected to another Electronion, each lightning kill has a 15% chance to trigger a Jalapeno blast in Pyroctronion's lane." });

        public static readonly AlmanacEntry Doombuster = Plant("Doombuster", "Chews through graves and sets off a Doom-shroom blast when it finishes.",
            "Doombuster calls his work a quiet night shift. The neighbors have asked him to define quiet.", "Doom-shroom + Gravebuster",
            stats: new[] { "Explosion Damage", "1800" }, special: new[] { "The blast triggers only when Doombuster destroys a grave." });

        public static readonly AlmanacEntry AloeWinter = Plant("Aloe Winter", "Lobs ice crystals, using stored ice charges for stronger shots.",
            "Aloe Winter keeps the big crystals for special occasions. On this lawn, there are a surprising number of those.", "Aloe Aqua + Ice-shroom",
            stats: new[] { "Damage", "40/3s" }, special: new[] { "Both sizes deal twice the 20 base damage upon impact (40), or eight times the base damage (160) if the target is frozen after adding 40 Cryo points.", "Aloe Winter resists cold-induced disabling. A non-forced freezing hit grants one ice charge, and an Ice-shroom effect grants 15 ice charges without freezing it.", "Without a charge, throws a small crystal that slows zombies and can build up to a freeze.",
                "With a charge, throws a large crystal that freezes susceptible zombies on impact for 4s. Freeze-immune targets are slowed for 4s instead." });

        public static readonly AlmanacEntry PleadShroom = Plant("Plead-shroom", "Fires peas while defending its tile.",
            "Plead-shroom asked for a moment to make his case. He brought a shield in case the jury got impatient.", "Shield-shroom + Peashooter",
            stats: new[] { "Toughness", "500", "Melee Damage", "20/1.5s", "Projectile Damage", "20 each" }, special: new[] { "Fires five peas during its fusion attack and one on each regular attack.",
                "Each kill adds 5% of base health and 15% of base pea speed, but lowers melee and pea damage by 5% of their base values, to a minimum of zero." });

        public static readonly AlmanacEntry SpareShroom = Plant("Spare-shroom", "Combines sword strikes with an increasingly large pea volley.",
            "Spare-shroom keeps a spare pea in every pocket. The sword used to be the heavy part of the outfit.", "Sword-shroom + Peashooter",
            stats: new[] { "Toughness", "500", "Melee Damage", "40/1.5s", "Projectile Damage", "20 each" }, special: new[] { "Fires five peas during its fusion attack. Normal attacks start at one pea.",
                "Each kill adds 10% of base damage to both the sword and peas and one pea per normal attack, up to four peas total. Melee attack speed falls by 5% of its base value per kill, to a minimum of 5%." });

        public static readonly AlmanacEntry EradictorDrone = Plant("Eradicator Drone", "A flying plant that builds up points with small blasts, then spends them on a Doom-shroom blast.",
            "Eradicator Drone loves sharing its hobbies, and explosions are its favorite art form. The plants get lessons in how explosions work. The zombies get the demonstrations.", "Cherry Bomb + Fallout Blover", usage: "Odyssey Mode",
            special: new[] { "Click to switch modes. The drone dives at zombies in a 3 × 5 area and explodes on approach.",
                "Absorption: every 5s, deals 300 damage in a 3 × 3 area and applies Smolder and Doomed. Doomed zombies take 50% more damage from Doom-shroom and its hybrids.",
                "Absorption earns 1 point per kill, or 2 if the zombie was already Smoldering before the blast.",
                "Release: every 30s, deals 1800 Doom-shroom damage and applies Smolder. Spends all points for 100 extra damage each." });

        public static readonly AlmanacEntry MaizePult = Plant("Maize-pult", "Lobs pairs of kernels or butter, with occasional explosive cobs.",
            "Maize-pult insists that two kernels are a reasonable serving. His butter budget suggests otherwise.", "Kernel-pult + Kernel-pult",
            stats: new[] { "Damage", "20 x2/3s" }, special: new[] { "60% chance to fire two 20-damage kernels, 30% chance to fire two 40-damage lumps of butter in succession, and 10% chance to launch a cob.",
                "Cobs deal 100 damage to zombies in a 3x3 area around the impact." });

        public static readonly AlmanacEntry SnowyNut = Plant("Snowy-nut", "A sturdy nut that restores health to itself and neighboring plants when bitten.",
            "Snowy-nut believes that a little warmth makes even the frostiest day more bearable. His friends agree.", "Snow Lotus + Wall-nut",
            stats: new[] { "Toughness", "4000" },
            special: new[] { "Gains one charge each time a zombie successfully bites it.",
                "At 5 charges, restores 600 HP to itself and each living plant within a 3x3 area, then resets its charges." });
        public static readonly AlmanacEntry DoomLithops = Plant("Doom Lithops", "Summons miniature Doom-shrooms beneath nearby zombies.",
            "He used to collect pebbles. The little purple mushrooms were considerably more interesting.", "Lithops + Doom-shroom",
            stats: new[] { "Damage", "20" }, special: new[] { "Each contact creates a small explosion that damages nearby zombies in the same lane.",
                "Each contact has a 15% chance to trigger a full Doom-shroom blast dealing 1800 damage." });
        public static readonly AlmanacEntry SubzeroStar = Plant("Subzero Star", "Launches spiraling ice stars that chill and Chronoshift zombies.",
            "Subzero Star once tried to count the stars in the winter sky. He lost his place at ninety-nine. Now he starts over every night, much to the frustration of the other astronomers.", "Chrono Fruit + Ice Star", usage: "Odyssey Mode (Strong)",
            stats: new[] { "Damage", "20/1.5s" }, special: new[] { "Its Chronofrost Stars apply cold and Chronoshift on impact.", "After defeating 100 zombies, click Subzero Star to summon a meteor. The meteor splits into 50 Ice Stars and 50 Chronofrost Stars." });
        public static readonly AlmanacEntry GatlingTricepeater = Plant("Gatling Tricepeater", "Three coordinated icy Gatlings target the nearest zombies in three lanes.",
            "Once a Threepeater, they were promoted by the military and became one of the most strategic Gatlings in the pea army. They aim at the nearest foes in any lane and rarely waste a bullet. Professional as they are, they sometimes feel jealous of a certain shorty.", "Ice Threepeater + Ice Gatling", usage: "Odyssey Mode (Strong)",
            stats: new[] { "Damage", "(20 x3) x3/1s" }, special: new[] { "Fires three Snow Peas per head along the selected lane. Heads focus on occupied lanes when fewer than three lanes contain zombies.", "After each volley, the interval decreases by 0.1s, down to 0.5s. At 0.5s, each head fires three volleys of three bullets; the interval then resets to 1.5s." },
            modifiers: new[] { "Glacial Overdrive: No longer resets the attack interval. Every fifth volley, each head fires three times as many bullets, then the volley counter resets. Unlocks the Frostriwood alternate form.", "Absolute Zero: 50% chance to fire Ice Peas instead of Snow Peas; the triple volley always fires Ice Peas. Ice Peas deal 5x damage to frozen zombies." });
        public static readonly AlmanacEntry Frostriwood = Plant("Frostriwood", "Empowers projectiles that travel through its icy flames.",
            "Frostriwood insists on calling the triplets his brothers, even when they are on opposite sides of the lawn. He keeps a spare mug for each of them, but the cocoa never stays warm.", null, usage: "Odyssey Mode (Strong)", conversion: "Gatling Tricepeater + Torchwood (Glacial Overdrive); Frostriwood + Peashooter returns to Gatling Tricepeater",
            special: new[] { "Peas and Snow Peas passing through are frost-ignited and split across three lanes like Triwood. Odyssey peas, Super Cherries and Commando ultimate projectiles are frost-ignited instead of duplicated." },
            modifiers: new[] { "Glacial Overdrive: Unlocks this alternate form; every 30th projectile ignited activates triple duplication for 5s.", "Absolute Zero: Frost-ignites other Odyssey projectiles without duplication. Passing Snow Peas have a 10% chance and Ice Peas a 20% chance to become Special Ice Peas, which instantly freeze zombies." });
        public static readonly AlmanacEntry DeluxMortar = Plant("Delux Mortar", "Fires a barrage of golden and diamond melons at a selected target.",
            "He once tried to count his fortune, but his accountant kept mistaking the ammunition for the savings.", "Melon Mortar + Golden Ice-shroom", usage: "Odyssey Mode (Strong)",
            stats: new[] { "Cooldown", "35s", "Gold Melon Damage", "300", "Diamond Melon Damage", "600" },
            special: new[] { "Launches a barrage of melons at the selected target. One in every three shells is a diamond melon; diamond melons apply cold for 10s.",
                "Feed it a Gold Bean during cooldown to make it immediately ready to fire.",
                "Melons that hit the ground produce a gold coin." },
            modifiers: new[] { "Gilded Barrage: Melon impacts affect the entire lawn. Feeding a Coffee Bean during an active barrage adds two extra melons.",
                "Diamond Targeting: Two in every three melons become diamond melons, and the barrage targets the zombie with the highest current health including armor." });
        public static readonly AlmanacEntry HexMagnet = Plant("Hex-Magnet", "Collects and hurls six pieces of metal equipment, and helps nearby magnets recharge.",
            "Hex-Magnet briefly tried to run a lost-and-found. Customers stopped visiting when it changed the way it returned things.", "Triple Magnet + Triple Magnet", usage: "Odyssey Mode",
            special: new[] { "Holds one item on its head, two on each arm and one on its back. It can hurl the items it collects.",
                "Throws equipment toward zombies: armor deals its remaining durability as damage, other equipment deals 720 damage.", "Magnet-shrooms and Triple Magnets in the surrounding 3x3 area (excluding its own tile) have their attraction cooldown shortened by 25%." });

        public static readonly AlmanacEntry Doomblock = Plant(
            "Doomblock", "Doomblock spends his own health to stop zombies and irradiates those that survive his hits.",
            "Doomblock never skips leg day. He says the lawn needs someone who knows how to stand perfectly still.",
            "Doom-shroom + Bamblock", stats: new[] { "Toughness", "1500", "Explosion Damage", "1800" }, special: new[]
            {
                "Trades his own health for contact damage. Zombies that survive the contact are Irradiated.",
                "When defeated, he sets off a Doom-shroom blast on his tile without leaving a crater."
            });

        public static readonly AlmanacEntry BromineShroom = Plant(
            "Bromine-shroom", "Bromine-shroom erupts in a red Doom blast, leaving surviving zombies Irradiated and Cursed.",
            "Bromine-shroom insists the red cloud was deliberate. The paint shop still won't take back the other samples.",
            "Doom-shroom + Doom-shroom", stats: new[] { "Explosion Damage", "1800" });

        public static readonly AlmanacEntry CherrytronWood = Plant(
            "Cherrytron-wood", "Cherrytron-wood upgrades compatible shots as they pass through him.",
            "Cherrytron-wood runs the fastest fruit stand on the lawn. The customers never have to stop moving.",
            "Jalawood + Cherry Magnet", "Odyssey Mode", special: new[]
            {
                "Compatible projectiles become their cherry versions. A Cherry Pea becomes an explosive cherry shot.",
                "An explosive cherry shot is consumed to summon a mini cherry drone.",
                "Each passage advances the projectile by only one step."
            });
        public static readonly AlmanacEntry EnhanceShroom = Plant(
            "Enhance-shroom", "Enhance-shroom restores and protects the zombie that bites him, turning it into an ally.",
            "Enhance-shroom always offers visitors a second chance. He also offers a full medical check-up. Most visitors did not know either was included with lunch.",
            "Hypno-shroom + Hypno-shroom", stats: new[] { "Toughness", "300", "Damage Reduction", "50%" },
            special: new[] {
                "The first successful bite hypnotizes the biter, fully heals its body and surviving armor, and grants 50% damage reduction while hypnotized. Native hypnosis immunities still apply.",
                "Becomes a normal Hypno-shroom after the bite. The protection does not stack; fixed damage bypasses it.",
                "Golden Hypno-shroom + Enhance-shroom creates Empress-shroom."
            });

        public static readonly AlmanacEntry TectonicNut = Plant(
            "Tectonic-nut", "Attracts and launches nearby plant projectiles like Gravi-nut.",
            "The Zomboni sent Tectonic-nut a bill for four tires. He sent back two and asked for the other two in writing.", "Gravi-nut + Obsidian Spike-nut", usage: "Odyssey Mode | Ultimizer",
            stats: new[]{"Toughness","20000","Damage","1800 (crush)","Bite Retaliation","100"},
            special: new[]{"Stores up to 40 projectiles. Resists crushing and punctures vehicle tires on contact.",
                "Deals 100 damage to zombies that bite it. Deals 50% more damage to armored zombies and vehicles."});
        public static readonly AlmanacEntry CrucibleShroom = Plant(
            "Crucible-shroom",
            "Crucible-shroom slashes nearby zombies.",
            "Crucible-shroom sharpens his blade before every shift. He used to do it in the break room, but the sound made everyone leave. Now he does it there on purpose. The good chair is finally his.",
            "Doom-shroom + Sword-shroom",
            stats: new[]{"Damage","40/1.5s"},
            special: new[]{
                $"At fusion, its slash deals {Plants.DoomFusionRules.Damage} explosion damage around a zombie in reach, or on its own tile if none is in reach. No crater.",
                "Regular slashes Irradiate susceptible zombies."});
        public static readonly AlmanacEntry BarricadeShroom = Plant(
            "Barricade-shroom",
            "Barricade-shroom knocks zombies back with his shield.",
            "The town hired Barricade-shroom to keep the parade route clear. He asked how much of the route they wanted left afterward. Nobody had thought to put that in the contract.",
            "Shield-shroom + Doom-shroom",
            stats: new[]{"Toughness", "500", "Damage", "20/1.5s", "Range", "1.5 tiles ahead"},
            special: new[]{
                $"His fusion bash deals {Plants.DoomFusionRules.Damage} explosion damage around the nearest zombie in reach, or on his own tile if none is in reach. No crater.",
                "Regular bashes Irradiate susceptible zombies.",
                "Reflects enemy projectiles, taking half their damage. His shield charge knocks back zombies in reach by 1.5 tiles, resists crushing and reduces damage by 95% for 1.5 seconds.",
                "His shield charge can destroy red signals, refunding 100 sun and restoring 90% of the original seed packet's recharge."
            });
        public static readonly AlmanacEntry DoomSharpshooter = Plant(
            "Doom Sharpshooter", "Fires piercing needles that Irradiate zombies.",
            "Doom Sharpshooter once entered a darts tournament. He won on his first throw. The organizers are still deciding what to do about the wall behind the board.",
            "Doom-shroom + Spruce Sharpshooter",
            stats: new[]{"Damage", "20/1.5s", "Range", "Single lane"},
            special: new[]{
                "Irradiates susceptible zombies it hits.",
                $"Each hit has a 15% chance to trigger a Doom-shroom explosion for {Plants.DoomSharpshooterRules.DoomDamage} damage at the struck zombie. Leaves no crater."
            });
        public static readonly AlmanacEntry BoomMeNot = Plant(
            "Boom-me-not", "Saws nearby zombies and builds up his shield around cherry explosions.",
            "Every time there's a firework nearby, Boom-me-not is super excited, not because he likes that, it's simply because he can finally explode the insect that annoyed him without having to tell the neighbors.",
            "Saw-me-not + Cherry Bomb", stats: new[]{"Toughness", "300", "Damage", "8/0.02s", "Explosion Damage", "1800"},
            special: new[]{
                "His saw deals 8 damage every 0.02 seconds, split among zombies in reach.",
                "The start of a saw attack and each full follow-up spin have a 25% chance to trigger a Cherry Bomb explosion on the closest zombie hit.",
                "A Cherry Bomb explosion within one tile in either direction grants 2 shield points. A Big Bang Cherry explosion in the same area grants 5 shield points and restores his health."
            });
        public static readonly AlmanacEntry SquashMeNot = Plant(
            "Squash-me-not", "Crushes zombies and keeps sawing after landing.",
            "Squash-me-not heard the referee call the match. The saw didn’t.", "Squash + Saw-me-not",
            stats: new[]{"Damage","1800"},
            special: new[]{"After landing, stays for 2 seconds and deals 20 damage every 0.2 seconds in a 3×3 area."});
        public static readonly AlmanacEntry Seablock = Plant(
            "Seablock", "Blocks zombies on land and in water.",
            "The lifeguard asked Seablock to clear the swimming lane. Seablock asked which zombies he should start with.",
            "Sea-shroom + Bamblock", stats: new[] { "Toughness", "1500" }, special: new[]{"Can be planted directly in water, without a Lily Pad.",
                "On contact, trades its own health for damage, just like Bamblock."});
        public static readonly AlmanacEntry Pumblock = Plant(
            "Pumblock", "A protective shell that rams zombies like a Bamblock.",
            "Pumblock thought babysitting meant sitting on the baby. He’s since been asked to sit around it instead.", "Pumpkin + Bamblock",
            stats: new[]{"Toughness","4000"},special: new[]{"Plants can grow inside it. Crushing does not destroy it.",
                "On contact, trades HP for damage like Bamblock."});
        public static readonly AlmanacEntry Sunbuster = Plant(
            "Sunbuster", "Produces sun like a Sunflower on clear tiles.",
            "Sunbuster still volunteers at the zombie rehab center. They’ve asked him to bring flowers this time, not to eat the headstones.", "Sunflower + Grave Buster",
            stats: new[] { "Sun Output", "25/25s" }, special: new[]{"When planted on a grave, eats it and drops a big sun worth 50 when finished."});
        public static readonly AlmanacEntry SunnyLithops = Plant(
            "Sunny Lithops", "Raises spikes under zombies and produces sun like a Sunflower.",
            "It looks like a pebble until it starts making sunshine.", "Sunflower + Lithops",
            stats: new[]{"Damage","20/1s","Sun Output","25/25s"},
            special: new[]{"Each attack drops a small sun worth 15."});
        public static readonly AlmanacEntry HarvesterShroom = Plant(
            "Harvester-shroom", "Collects nearby dropped sun in a 5×5 area.",
            "Harvester-shroom doesn’t charge for deposits. He does insist that you stop calling him a piggy bank.", "Loan-shroom + Sunrise-shroom",
            special: new[]{"Pay 1000 coins to get all stored sun back with 25% extra.",
                "A withdrawal can drop a Silver Sun-Coin (15%) or a Gold Sun-Coin (5%).",
                "Collecting a Silver Sun-Coin awards a silver coin and drops 15 sun. Gold awards a gold coin and drops 50 sun."});
        public static readonly AlmanacEntry SunnyBlock = Plant(
            "Sunny Block", "Blocks zombies and produces sun like a Sunflower.",
            "Even under pressure, it looks on the bright side.", "Bamblock + Sunflower",
            stats: new[] { "Toughness", "1500", "Sun Output", "25/25s" }, special: new[]{"Drops 15 sun whenever it takes damage and 50 sun when destroyed."});
        public static readonly AlmanacEntry PayMeNot = Plant(
            "Pay-me-not", "Drops one silver coin every four attacks.",
            "It always gets paid for its work.", "Marigold + Saw-me-not",
            stats: new[]{"Damage","8/0.02s"},
            special: new[]{"Each zombie it defeats has a 15% chance to drop a gold coin and a 0.5% chance to drop a diamond."});
        public static readonly AlmanacEntry CharmPult = Plant(
            "Charm-pult", "Lobs cabbages with a 50% chance to hypnotize the zombie they hit.",
            "Her cabbages have a way of winning people over.", "Hypno-shroom + Cabbage-pult",
            stats: new[]{"Damage","40","Toughness","300"},
            special: new[]{"When bitten, hypnotizes the attacker and reverts to Cabbage-pult."});
        public static readonly AlmanacEntry SunsetOrchid = Plant(
            "Sunset Orchid", "Produces sun like a Sunflower.",
            "She saves the warmest light for the end of the day.", "Sunflower + Boreal Orchid",
            stats: new[]{"Toughness","300","Wave Interval","35s"},
            special: new[]{"Her wave makes Sunflower fusions in her lane produce 25% more sun for 10 seconds."});

        public static readonly AlmanacEntry EntranceNut = Plant(
            "Entrance-nut", "Blocks zombies and summons hypnotized Mystery-box Zombies every 30 seconds.",
            "Entrance-nut works the door. His guest list changes every time the lights change color.",
            "Hypno-shroom + Tall-nut", stats: new[] {"Toughness", "8000"}, special: new[] {
                "Each bite has a 4% chance to hypnotize the attacker.",
                "Trippy-shroom spores heal 100 HP. Collecting all seven colors fully heals him and summons a random hypnotized Tall-nut Zombie. Purgatory and Odyssey variants are excluded."
            });

        public static readonly AlmanacEntry GraveCasher = Plant(
            "Grave Casher", "Eats a gravestone and earns 3000 coins when he finishes.",
            "Other plants leave flowers on graves. Grave Casher prefers to leave a receipt.",
            "Marigold + Grave Buster");

        public static readonly AlmanacEntry HypnoCannon = Plant(
            "Hypno Cannon", "Fires explosive cobs that turn zombies into allies.",
            "Hypno Cannon insists his invitations are perfectly ordinary. Cob Cannon would like to know why the guests always arrive from the other side of the lawn.",
            "Hypno-shroom + Cob Cannon", stats: new[] { "Damage", "1800", "Toughness", "300", "Reloading Time", "35s" }, special: new[] { "After loading, chambers the next shell for 1s.",
                "At impact, hypnotizes 75% of zombies in a 3 x 3 area before the explosion. Converted zombies are spared; the remaining enemies take damage.",
                "When bitten, hypnotizes the attacker and becomes a normal Cob Cannon."
            });

        public static readonly AlmanacEntry ChronoFruit = Plant(
            "Chrono Fruit", "Chrono Fruit fires Chronoshifting stars in five directions and projects a temporary Shadow Fruit wherever you aim.",
            "Chrono Fruit insists he is never late. If you see him elsewhere, that is his assistant. If you see two assistants, please stop asking what time it is.",
            "Lure Star + Chrono Device (plant or zombie-dropped item)", stats: new[] { "Damage", "40", "Toughness", "300" }, special: new[] {
                "Joins the magnetic network. Each other connected Chrono Fruit adds one star per direction, up to 5 total; Starry Pumpkin raises this limit to 9.",
                "Click him, then any board tile, even an occupied one, to place a Shadow Fruit for 10 seconds. Recharges in 10 seconds after placement; cancelling does not consume the ability.",
                "Shadow Fruit is a separate plant with its own card, preview and Almanac entry, on an overlay layer. It mirrors the host's volleys without adding magnetic connections. Both forms apply Chronoshift; magnetic stars deal double damage to metal.",
                "Head ornament regrows during recharge. Light slashes appear while another Chrono Fruit shares the network."
            });

        public static readonly AlmanacEntry ShadowFruit = Plant(
            "Shadow Fruit", "Shadow Fruit is Chrono Fruit's temporary counterpart, firing matching Chronoshifting stars from its own position.",
            "Shadow Fruit likes having his own name, his own portrait and his own place in the Almanac. He only wishes the appointment lasted longer than ten seconds.",
            null, stats: new[] { "Damage", "40", "Toughness", "300" }, special: new[] {
                "Created by Chrono Fruit. A separate plant that lasts 10 seconds. Can appear on an occupied tile without replacing its plants.",
                "Matches the host's star count and current damage in five directions. Applies Chronoshift; magnetic stars deal double damage to metal.",
                "Does not create more clones or increase magnetic network counts. Without a host, fires one star per direction."
            });

        public static readonly AlmanacEntry TurnaboutShroom = Plant(
            "Turnabout-shroom", "Turnabout-shroom bounces enemies and hypnotized zombies forward, with a 25% chance to hypnotize each enemy successfully bounced.",
            "Turnabout-shroom used to argue with visitors about which way to go. Now he lets them try the spring. They usually see his point on the way down.",
            "Hypno-shroom + Bounce-shroom", stats: new[] { "Toughness", "300" },
            special: new[] {
                "Bounces nearby ground zombies on his row 1.5 tiles to the right, including hypnotized allies. Rests for 5 seconds afterward.",
                "Rolls 25% hypnosis once per enemy successfully launched. Native hypnosis immunities still apply.",
                "Friendly zombies advance faster during the leap; no permanent speed bonus. Cannot be stolen by Bungee Zombies."
            });

        public static readonly AlmanacEntry SolsticeShroom = Plant(
            "Solstice-shroom", "Solstice-shroom bounces zombies and drops 25 Sun for each one launched.",
            "Solstice-shroom has a long list of things to do on the longest day of the year. Breakfast in the garden, a swim, a picnic, then a walk before sunset. Every year he gets as far as breakfast. He's very fond of breakfast.",
            "Bounce-shroom + Sunflower", stats: new[] { "Toughness", "300" },
            special: new[] {
                "Bounces nearby ground zombies on his row back 1.5 tiles. Rests for 5 seconds afterward.",
                "Drops one 25-Sun pickup per zombie successfully bounced. Three zombies yield 75 Sun.",
                "Does not produce Sun passively. Cannot be stolen by Bungee Zombies."
            });

        public static readonly AlmanacEntry VortexPot = Plant(
            "Vortex Pot",
            "Vortex Pot empowers Ice-shroom fusions and transforms plants placed on top of it.",
            "Vortex Pot keeps every plant cool. Plants without an icy side tend to take that literally.",
            "",
            "Odyssey Mode | Epic Odyssey",
            special: new[]
            {
                "Boosts Ice-shroom fusions planted on it.",
                "Transforms a plant into its Ice-shroom fusion when one exists.",
                "If no Ice-shroom fusion exists, freezes every zombie on the lawn.",
                "Returns Roasted plants to their normal form, like Ice Pot."
            },
            conversion: "Shovel <-> Flower Pot"
        );

#if ENABLE_MAGNETOPEA
        public static readonly AlmanacEntry MagnetOPea = Plant(
            "Magnet-o-pea",
            "Magnet-o-pea copies supported metal items and converts them into specialized ammunition.",
            "\"Clown! Bucket! Football! Hand it over and I'll copy it—in pea form!\" Magnet-o-pea considers remote attraction stealing, but supplied ammunition perfectly legitimate.",
            "Magnet-shroom + Peashooter",
            stats: new[] { "Damage", "20/1.5s" },
            special: new[]
            {
                "Absorbs items placed directly on it, without pulling them from a distance. Keeps its ammunition until given another item.",
                "Bucket, Football Helmet and Chrono Disc select iron, helmet and portal peas.",
                "Jack-in-the-box and Giga Mecha Fragments select explosive projectiles.",
                "Deals ×2 damage to zombies that still carry metal equipment."
            }
        );
#endif
    }
}
