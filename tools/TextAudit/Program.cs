using System;
using System.Reflection;
using System.Text.RegularExpressions;
using PlantsPlus.Core;

namespace PlantsPlus.Core
{
    internal enum PlantsPlusLanguage { Chinese, English, French }
    internal static class LocalizationBridge
    {
        internal static PlantsPlusLanguage Current { get; set; }
        internal static string Select(string chinese, string english, string french) => Current switch { PlantsPlusLanguage.Chinese => chinese, PlantsPlusLanguage.French => french, _ => english };
    }
}

internal static class Program
{
    static int Main(string[] args)
    {
        if (Array.IndexOf(args, "--changelog-v16") >= 0) return ChangelogV16();
        LocalizationBridge.Current=PlantsPlusLanguage.English;
        foreach(var name in new[]{"CharmPult","SunsetOrchid","PayMeNot","SunnyBlock","SunnyLithops","HarvesterShroom","Pumblock","Sunbuster","TectonicNut"})
            if(typeof(AlmanacContent).GetField(name)==null)throw new Exception(name+": missing Almanac entry");
        foreach(var (name,recipe,effect) in new[]{("EntranceNut","Hypno-shroom + Tall-nut","seven"),("GraveCasher","Marigold + Grave Buster","3000")})
        {
            var field=typeof(AlmanacContent).GetField(name)??throw new Exception(name+": entry missing");
            var entry=(AlmanacEntry)field.GetValue(null)!;
            if(!entry.Cost.Contains(recipe)||!entry.Info.Contains(effect,StringComparison.OrdinalIgnoreCase))
                throw new Exception(name+": public recipe or main effect missing");
            if(name=="EntranceNut"&&Regex.IsMatch(entry.Info+entry.Cost+entry.Introduce,@"fertilizer|seed packet",RegexOptions.IgnoreCase))
                throw new Exception("Entrance-nut alternate recipes must stay hidden");
        }
        var cannonField=typeof(AlmanacContent).GetField("HypnoCannon");
        if(cannonField==null)throw new Exception("Hypno Cannon Almanac missing");
        var cannon=(AlmanacEntry)cannonField.GetValue(null)!;
        string cannonText=Regex.Replace(cannon.Info,"<[^>]+>","");
        if(!Regex.IsMatch(cannonText,@"Damage:\s*1800\b")||!cannonText.Contains("75%")||!cannonText.Contains("before")||!cannonText.Contains("remaining")||!cannonText.Contains("normal Cob Cannon"))throw new Exception("Hypno Cannon must explain hypnosis before damage to remaining enemies, plus stats and bite conversion");
        if(cannonText.Length>700||Regex.IsMatch(cannonText,@"\b(native|rounds|halves|surviv\w*)\b",RegexOptions.IgnoreCase))throw new Exception("Hypno Cannon Almanac must be a concise player description, not implementation notes or survivor-only hypnosis");
        var enhanceField=typeof(AlmanacContent).GetField("EnhanceShroom");
        if(enhanceField==null)throw new Exception("Enhance-shroom: bite/heal/50% DR Almanac entry missing");
        var enhance=(AlmanacEntry)enhanceField.GetValue(null)!;
        if(!enhance.Info.Contains("50%") || !enhance.Info.Contains("Hypno-shroom"))
            throw new Exception("Enhance-shroom: 50% DR and replacement must be explained");
        foreach(string fruit in new[]{"ChronoFruit","ShadowFruit"})
        {
            var field=typeof(AlmanacContent).GetField(fruit);
            if(field==null)throw new Exception(fruit+": separate Almanac entry missing");
            var entry=(AlmanacEntry)field.GetValue(null)!;
            string plain=Regex.Replace(entry.Info,"<[^>]+>","");
            if(!Regex.IsMatch(plain,@"Damage:\s*40\b"))throw new Exception(fruit+": base damage must be visible in Almanac stats");
        }
        int count = 0;
        var approvedNames = new System.Collections.Generic.Dictionary<string, string>
        {
            ["SolarSharpshooter"] = "Epicéa Tireur Solaire",
            ["SakuraSharpshooter"] = "Sakura Tireur d'Explosif",
            ["SeaSharpshooter"] = "Epicéa Tireur des Mers",
            ["Ceasarweed"] = "Ortie de César",
            ["IceLordCactus"] = "Cactus Rois du Givre",
            ["BomberDrone"] = "Drone Bombardeur",
            ["FrostbiteDrone"] = "Drone Givré",
            ["PumpkinPodbomber"] = "Citrouille Grenadière",
            ["BorealOrchid"] = "Orchidée Boréale",
            ["SauerkrautPult"] = "Lance-choucroute",
            ["BumpingShroom"] = "Champi-secousse",
            ["IcebergShroom"] = "Champi-iceberg",
            ["SparkShroom"] = "Champi-éclaire",
            ["RainShroom"] = "Champi-pluie"
        };
        foreach (var field in typeof(AlmanacContent).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.FieldType != typeof(AlmanacEntry)) continue;
            count++;
            var source = (AlmanacEntry)field.GetValue(null)!;
            foreach (var language in Enum.GetValues<PlantsPlusLanguage>())
            {
                LocalizationBridge.Current = language;
                var entry = AlmanacContent.ForCurrentLanguage(source);
                string flavor = Regex.Replace(entry.Introduce, "<[^>]+>", "");
                // Safety ceiling only, not an editorial target. Stories need
                // room for setup, voice and atmosphere.
                if (flavor.Length > 700)
                    throw new Exception(field.Name + ": flavor text too long");
                if (language == PlantsPlusLanguage.French &&
                    approvedNames.TryGetValue(field.Name, out string? approved) && entry.Name != approved)
                    throw new Exception(field.Name + ": expected name " + approved + ", got " + entry.Name);
                if (language == PlantsPlusLanguage.French && entry.Name != "Hex-Magnet" && Regex.IsMatch(entry.Name, @"-\p{Lu}"))
                    throw new Exception(field.Name + ": uppercase letter after hyphen: " + entry.Name);
                string plain = Regex.Replace(entry.Info + entry.Introduce + entry.Cost, "<[^>]+>", "");
                if (string.IsNullOrWhiteSpace(entry.Name) || string.IsNullOrWhiteSpace(entry.Info) || string.IsNullOrWhiteSpace(entry.Introduce))
                    throw new Exception(field.Name + ": empty field");
                // Official plant names intentionally retained in French are
                // proper nouns, not untranslated descriptions or labels.
                string frenchProse = plain.Replace(entry.Name, "", StringComparison.OrdinalIgnoreCase);
                foreach (string approvedIngredient in new[] { "Shield-shroom", "Sword-shroom", "Balloon-shroom" })
                    frenchProse = frenchProse.Replace(approvedIngredient, "", StringComparison.OrdinalIgnoreCase);
                if (language == PlantsPlusLanguage.French &&
                    Regex.IsMatch(frenchProse, @"\b(Special|Toughness|Damage|Fusion Recipe|Conversion Recipe|Usage Condition|native|shroom|Sharpshooter|Every|Medium)\b", RegexOptions.IgnoreCase))
                    throw new Exception(field.Name + ": English in French: " + plain);
                if (language == PlantsPlusLanguage.Chinese && Regex.IsMatch(plain, @"\b[A-Za-z]{3,}\b"))
                    throw new Exception(field.Name + ": untranslated Chinese field: " + plain);
                int opens = Regex.Matches(entry.Info + entry.Introduce + entry.Cost, "<color[=>]").Count;
                int closes = Regex.Matches(entry.Info + entry.Introduce + entry.Cost, "</color>").Count;
                if (opens != closes) throw new Exception(field.Name + ": unbalanced colours");
            }
        }
        if (count != 115) throw new Exception("Expected 115 entries, got " + count);
        foreach (string fieldName in approvedNames.Keys)
            if (typeof(AlmanacContent).GetField(fieldName) == null)
                throw new Exception("Unknown approved-name field: " + fieldName);
        Console.WriteLine("PASS: " + count + " entries x 3 languages; checked fields, language leaks, colour tags, flavor text safety ceiling and " + approvedNames.Count + " expected names.");
        return 0;
    }

    private static int ChangelogV16()
    {
        var fields = new[] { "MoonBloom","Doombuster","SquashMeNot","SnowyNut",
            "DoomSharpshooter","BoomMeNot","AloeWinter","PleadShroom","CrucibleShroom",
            "BarricadeShroom","SpareShroom","Doomblock","DoomLithops","BromineShroom",
            "MaizePult","DeluxMortar","CherrytronWood","HexMagnet","EradictorDrone" };
        foreach (var language in Enum.GetValues<PlantsPlusLanguage>())
        {
            LocalizationBridge.Current = language;
            var text = ChangelogContent.Text;
            var previous = text.IndexOf("1.5.1", StringComparison.Ordinal);
            if (previous < 0 || !text.Contains("1.5.0") || !text.Contains("1.6.0"))
                throw new Exception("Release history missing in " + language);
            var current = text.Substring(0, previous);
            var plain = Regex.Replace(current, "<[^>]+>", "");
            foreach (var name in fields)
            {
                var field = typeof(AlmanacContent).GetField(name) ?? throw new Exception("Missing plant: " + name);
                var entry = AlmanacContent.ForCurrentLanguage((AlmanacEntry)field.GetValue(null)!);
                if (!plain.Contains(entry.Name, StringComparison.Ordinal))
                    throw new Exception(language + " missing plant " + name);
                if (language == PlantsPlusLanguage.Chinese)
                {
                    if (Regex.IsMatch(entry.Name, @"[A-Za-z]"))
                        throw new Exception("Untranslated Chinese plant name: " + name);
                    string line = Array.Find(plain.Split('\n'), l => l.StartsWith(entry.Name, StringComparison.Ordinal)) ?? "";
                    if (Regex.IsMatch(line, @"[A-Za-z]"))
                        throw new Exception("Untranslated Chinese recipe in changelog: " + line);
                    string localizedText = Regex.Replace(entry.Info + entry.Introduce + entry.Cost, "<[^>]+>", "");
                    if (Regex.IsMatch(localizedText, @"\b[A-Za-z]{3,}\b"))
                        throw new Exception("Untranslated Chinese Almanac text: " + name);
                }
                if (language == PlantsPlusLanguage.French)
                {
                    string localizedText = Regex.Replace(entry.Info + entry.Introduce + entry.Cost, "<[^>]+>", "");
                    if (Regex.IsMatch(localizedText, @"\b(Fusion Recipe|Usage Condition|Toughness|Special|Modifiers|Recharge Time|Each hit|When bitten)\b"))
                        throw new Exception("Untranslated French Almanac text: " + name);
                }
                if (name != "MoonBloom" && !plain.Contains(entry.Name + " = ", StringComparison.Ordinal))
                    throw new Exception(language + " missing recipe " + name);
            }
            if (Regex.Matches(plain, " = ").Count != 18)
                throw new Exception(language + " expected precisely 18 fusion recipes");
            if (Regex.Matches(text,"<b>").Count != Regex.Matches(text,"</b>").Count)
                throw new Exception(language + " unbalanced bold tags");
            Console.WriteLine("PASS " + language + ": 19 plants, 18 fusion recipes, prior release history preserved.");
        }
        return 0;
    }
}