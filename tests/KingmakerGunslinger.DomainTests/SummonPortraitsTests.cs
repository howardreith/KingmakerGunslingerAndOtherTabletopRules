using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using KingmakerGunslinger.Summoning;
using Newtonsoft.Json.Linq;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// Summon portrait repair: which menu entry leads to which creature, how
    /// each portrait is cut from its art, and whether the shipped pictures and
    /// their recorded consumers are the reviewed ones.
    /// </summary>
    internal static class SummonPortraitsTests
    {
        private const string ArtRoot = "assets-source/original-icons/expanded-summoning/";
        private const string GameRoot = "assets/game/icons/expanded-summoning/";
        // The mission's audit of the released menus and art, made apart from the code under test.
        // A later release that adds a creature or repaints one updates these tables with the reviewed values.
        private const string AuditRoot = "planning/summon-portraits/data/";

        // Reviewed painting for each creature, by content: a swapped pair stays
        // wrong here even when every manifest hash is regenerated around it.
        private static readonly Dictionary<string, string> Paintings = new Dictionary<string, string>
        {
            { "ape", "3fd58bb97d0964dcc64a22bdfd36fe940d0bc66b54ec4f26c036d63970d2fc9b" },
            { "dire-ape", "39d59730d7ddfe65e5cac15379031c746b96291dc4422b3620e8486a52e072ed" },
            { "dire-crocodile", "7121758f7b07ae9cc533298c178c89d6d49b6e30a03307c15887a2eac1487be6" },
            { "dust-mephit", "3c327c732472fe676b92e99d42aff2486bc399885ba6acca19c46d49a7188442" },
            { "fire-beetle", "f756793809d99633309a133b1e151fc12d58ccb3a69afb3d9624964a18977af6" },
            { "giant-ant-drone", "11a0ffb4a401bbc5d094e85cc8b36fe3aba6388a6ec62f82d2bee5c6d08f4b9b" },
            { "giant-ant-soldier", "494130dbf3488e34c455ce1fb23e2c617b5298c22f3e05d0e87496ab6087ae05" },
            { "giant-ant-worker", "de5ac3dda67462cd34ba5b460adf3b18596840dd4e5b6766f2d9e7ad31f11ea7" },
            { "giant-crab", "61480db627cca6b41a660ed690a8b5d321ed27a9d95a2b3bd8e989a19638e055" },
            { "giant-flytrap", "fbbe40291fb8cd79f9a399cb6597604c58ac58097733fb6cfcdb55f09dc92842" },
            { "giant-scorpion", "0d9933847c7810e1a7adbdd2d4fb0cd1ca29553ee576a65075d6c7af04cf85a2" },
            { "giant-stag-beetle", "83b3f7f3d8badabe0db1e6b814b1b522747ae18a54f5030dc55d19ca7f1ba613" },
            { "girallon", "090d823c537936d93d8d0fd92deeba26c8d1787eb5846594559c27c5a4cab22e" },
            { "glabrezu", "e853dc98ae0b920d6f21167d4cb5e4d4fb030c1ffddb3a6d82c6e9e357cf369b" },
            { "ice-mephit", "4b7abe16f1341d3b591c41d03b741193af52f2109aa739cb363f389e89c20204" },
            { "magma-mephit", "1cc99898c5ff6229f5790de954d14007df71ccd9d84211e5f2bf5ed6ec471542" },
            { "nalfeshnee", "3cc2649c7d65fdc0340e01bbee5c960eab429a0bd1d38d256f607cc6a723c498" },
            { "ooze-mephit", "1fe82263626dadb9584848d6ec65241ac8804a55ea2a0aba7546e25242d670c3" },
            { "owlbear", "b8ff9ecd728234c751faa1a5a542f9829626fde1b10ff93f6c0cbe20eb997a4c" },
            { "purple-worm", "cfad7a39936200b0149734c72cf36339699ce8137b2518d4245900bb64387689" },
            { "salt-mephit", "2cea8afcca4cab152504e47ece361fc2b579fce15825c7cc8283bacb0fd485b2" },
            { "shadow-mastiff", "2018922449394fed7155ece3507adec60b9fa21da01b0a4d409d5f71958da0e8" },
            { "shambling-mound", "ae31e385aae5870b6f1875d6f9f27cd45c29ac410a7b5bb85ae4c6c33a0fba94" },
            { "steam-mephit", "cb91cc997bce2577029c881f553e90a10507df5faf50f3156e8829f981653b4a" },
            { "tiger", "a12057c288a7c4f9472a8714e2c350b8121e1b88941b8efde076266456cafe57" },
            { "vrock", "048dce54ff872e745857166729269d20899c594d787c8f6764692e66fede663a" },
            { "xill", "3ccda4a7ce587fd8ab26962e9b8c8f172692827d33739a6037ba1a8440d87206" }
        };

        // Owned, native and withheld entries of Summon Monster I-IX, then
        // Summon Nature's Ally I-IX, counted from the reviewed menus.
        private static readonly int[,] MenuRows =
        {
            { 7, 0, 0 }, { 20, 0, 0 }, { 33, 0, 0 }, { 61, 0, 0 }, { 74, 1, 0 },
            { 88, 3, 0 }, { 99, 4, 0 }, { 106, 5, 0 }, { 112, 4, 0 },
            { 8, 1, 1 }, { 19, 1, 1 }, { 31, 1, 1 }, { 62, 0, 1 }, { 72, 1, 1 },
            { 85, 1, 1 }, { 96, 2, 1 }, { 102, 2, 1 }, { 104, 3, 1 }
        };

        private static readonly Dictionary<string, string> NativeUnits = new Dictionary<string, string>
        {
            { "Redcap", "af8bcff074b93c84b97938e486184222" }, { "Axiomite", "5adafaa653dc4de40b3ac73fa002a2ec" },
            { "SoulEater", "1832be68f9814254dbbdab6df7fd5d0b" }, { "Bogeyman", "4f04734e4ad930e438eec3182dfd95fe" },
            { "MovanicDeva", "afe56099ff6046b40a359b7562c0424e" }, { "FrostGiant", "590cd3d5e76fdc649a5f97bc984cd3c4" },
            { "Thanadaemon", "e287515e761bb1a48a61e1bbcb3527b1" }, { "Mite", "0c433dcdefcaaeb4db78b07c3ebf4c94" },
            { "Manticore", "7b7701ffc8f335a47a9ed97516531b71" }, { "Nereid", "1618961b217a446459c6a91481065d2c" },
            { "Hamadryad", "32a7776fb5bb9fa408b97757c04d4247" }
        };

        internal static void EveryMenuLeadsToItsReviewedCreatures()
        {
            for (int menu = 0; menu < 18; menu++)
            {
                SummonFamily family = menu < 9 ? SummonFamily.Monster : SummonFamily.NaturesAlly;
                int tier = menu % 9 + 1;
                string name = family + " " + tier;
                SummonVariantSpec[] placements = ExpandedSummoningCatalog.GenerateVariants(family)
                    .Where(value => value.ParentTier == tier).ToArray();
                SummonVariantSpec[] published = placements.Where(SummonVisibilityCatalog.IsPublished).ToArray();
                Assertions.Equal(MenuRows[menu, 0], published.Length, name + " published project creatures.");
                Assertions.Equal(MenuRows[menu, 1], SummonNativeExpansionCatalog.For(family, tier).Count, name + " native options.");
                Assertions.Equal(MenuRows[menu, 2], placements.Length - published.Length, name + " withheld entries.");
                Assertions.True(placements.Except(published).All(value => value.Creature.Key == "stirge"),
                    name + " withholds the Stirge and nothing else.");
            }
            foreach (SummonNativeExpansionSpec option in SummonNativeExpansionCatalog.All)
            {
                string unit;
                Assertions.True(NativeUnits.TryGetValue(option.CreatureKey, out unit) && unit == option.UnitGuid,
                    option.Symbol + " summons its own native creature.");
            }
            Assertions.Equal(NativeUnits.Count, SummonNativeExpansionCatalog.All.Select(value => value.CreatureKey)
                .Distinct(StringComparer.Ordinal).Count(), "Every reviewed native creature is still offered.");
            Dictionary<string, JToken> ledger = Ledger();
            foreach (SummonCreatureSpec creature in SummonPortraitPolicy.PortraitCreatures())
                Assertions.True(ledger.ContainsKey(ExpandedSummoningIdentityCatalog.UnitSymbol(creature)),
                    creature.Key + " has a registered unit of its own.");
            RoutesMatchTheAudit(ledger);
            foreach (string unit in NativeUnits.Values)
                Assertions.False(ledger.Values.Any(value => (string)value["guid"] == unit),
                    "A native creature is never one of the project's own registered blueprints: " + unit + ".");
        }

        /// <summary>
        /// Both ways: no audited route is missing and no other route exists.
        /// Spider rows are compared by summon-spider-summoner.matrix, and what
        /// a class can select in play is not a static fact.
        /// </summary>
        private static void RoutesMatchTheAudit(Dictionary<string, JToken> ledger)
        {
            Func<string, string> guid = symbol => ledger.ContainsKey(symbol) ? (string)ledger[symbol]["guid"] : "";
            var routes = new List<string>();
            foreach (SummonFamily family in new[] { SummonFamily.Monster, SummonFamily.NaturesAlly })
                foreach (SummonVariantSpec variant in ExpandedSummoningCatalog.GenerateVariants(family))
                {
                    string symbol = ExpandedSummoningIdentityCatalog.AbilitySymbol(variant);
                    routes.Add(string.Join("|", variant.Creature.Key, family == SummonFamily.Monster ? "SM" : "SNA", variant.ParentTier,
                        variant.Multiplicity, SummonVisibilityCatalog.IsPublished(variant) ? "owned" : "withheld", guid(symbol), symbol,
                        guid(ExpandedSummoningIdentityCatalog.UnitSymbol(variant.Creature)), guid(symbol + ".Celestial"), guid(symbol + ".Fiendish"), ""));
                }
            foreach (SummonNativeExpansionSpec option in SummonNativeExpansionCatalog.All)
                routes.Add(string.Join("|", option.IconKey, option.Family == SummonFamily.Monster ? "SM" : "SNA", option.Tier, option.Multiplicity,
                    "native", guid(option.Symbol), option.Symbol, option.UnitGuid, "", "", option.SourceAbilityGuid));
            string[] columns = { "key", "family", "tier", "quantity", "route", "ability_id", "ability_symbol_or_provider_name", "expected_unit_guid",
                "celestial_id", "fiendish_id", "native_source_id" };
            Same(Table("spell-routes.csv").Where(row => !row["route"].StartsWith("spider", StringComparison.Ordinal))
                .Select(row => string.Join("|", columns.Select(column => row[column]))), routes, "spell route");
            Same(Table("class-adapters.csv").Select(row => row["symbol"] + "|" + row["adapter_id"]),
                ledger.Keys.Where(symbol => symbol.StartsWith(AlternateSummoningProjection.SymbolPrefix, StringComparison.Ordinal))
                    .Select(symbol => symbol + "|" + guid(symbol)), "class entry");
        }

        private static void Same(IEnumerable<string> audited, IEnumerable<string> current, string what)
        {
            string[] before = audited.ToArray(), now = current.ToArray();
            string wrong = before.Except(now).Select(value => "missing " + value)
                .Concat(now.Except(before).Select(value => "unexpected " + value)).FirstOrDefault();
            Assertions.True(wrong == null, what + " differs from the audit: " + wrong);
            Assertions.Equal(before.Length, now.Length, what + " count.");
        }

        private static List<Dictionary<string, string>> Table(string name)
        {
            string[][] lines = File.ReadAllLines(Full(AuditRoot + name)).Where(line => line.Length > 0)
                .Select(line => Regex.Matches(line, "(?:^|,)(?:\"([^\"]*)\"|([^,]*))").Cast<Match>()
                    .Select(cell => cell.Groups[1].Success ? cell.Groups[1].Value : cell.Groups[2].Value).ToArray()).ToArray();
            Assertions.True(lines.All(line => line.Length == lines[0].Length), name + " is complete.");
            return lines.Skip(1).Select(line => lines[0].Select((column, index) => new { column, index })
                .ToDictionary(cell => cell.column, cell => line[cell.index], StringComparer.Ordinal)).ToList();
        }

        internal static void EveryPortraitColumnStaysInsideItsArt()
        {
            int size = SummonPortraitPolicy.IconSize;
            int[] centred = SummonPortraitPolicy.CropRect(size);
            string[] keys = SummonPortraitPolicy.PortraitCreatures().Select(value => value.Key).ToArray();
            string[] moved = SummonPortraitPolicy.ReframedKeys.ToArray();
            Assertions.Equal(20, moved.Length, "Reframed creature count.");
            Assertions.True(moved.All(keys.Contains), "Every reframed key is a creature with a portrait.");
            foreach (string key in keys)
            {
                int[] crop = SummonPortraitPolicy.CropRect(size, key);
                Assertions.True(crop[0] >= 0 && crop[0] + crop[2] <= size && crop[1] == 0 &&
                    crop[2] == centred[2] && crop[3] == size, key + " keeps a full-height portrait column inside its art.");
                Assertions.Equal(moved.Contains(key), crop[0] != centred[0], key + " moves only when it is listed.");
            }
            Dictionary<string, int> audited = Table("creatures.csv").Where(row => row["unit_owner"] == "owned")
                .ToDictionary(row => row["key"], row => int.Parse(row["suggested_x"]), StringComparer.Ordinal);
            Same(audited.Keys, keys, "portrait creature");
            foreach (string key in keys)
                Assertions.Equal(audited[key], SummonPortraitPolicy.CropRect(size, key)[0], key + " left edge.");
            SummonPortraitPolicy.CropRect(size, "dire-rat")[0] = 0;
            Assertions.Equal(28, SummonPortraitPolicy.CropRect(size, "dire-rat")[0], "A caller cannot change the stored edge.");
            Assertions.Equal(15, SummonPortraitPolicy.CropRect(size)[0], "The general column stays centred.");
            Assertions.Throws<InvalidOperationException>(() => SummonPortraitPolicy.CropRect(64, "dire-rat"),
                "An edge measured on the 128 px art is refused for other art.");
            Assertions.Throws<ArgumentException>(() => SummonPortraitPolicy.CropRect(size, ""), "A key is required.");
        }

        internal static void ShippedPicturesAreTheReviewedPaintings()
        {
            JArray rows = (JArray)Json(ArtRoot + "icon-manifest.json")["icons"];
            var game = ((JArray)Json(GameRoot + "icon-manifest.json")["icons"]).ToDictionary(row => (string)row["key"], row => (string)row["sha256"]);
            Assertions.Equal(148, rows.Count, "Art concept count.");
            Assertions.Equal(148, game.Count, "Shipped art count.");
            Assertions.Equal(148, rows.Select(row => (string)row["outputSha256"]).Distinct().Count(), "Every shipped picture is distinct.");
            foreach (JToken row in rows)
            {
                string key = (string)row["key"];
                Assertions.Equal((string)row["outputSha256"], Sha(GameRoot + key + ".png"), key + " shipped bytes.");
                Assertions.Equal((string)row["outputSha256"], game[key], key + " game manifest.");
                Assertions.Equal((string)row["sourceSha256"], Sha((string)row["sourceFile"]), key + " source bytes.");
            }
            var released = (JObject)Json(AuditRoot + "baseline.json")["all_runtime_sha256"];
            Same(released.Properties().Select(value => value.Name), rows.Select(row => (string)row["key"]), "art concept");
            foreach (JProperty before in released.Properties())
                Assertions.Equal(Paintings.ContainsKey(before.Name), Sha(GameRoot + before.Name + ".png") != (string)before.Value,
                    before.Name + ": exactly the repainted pictures differ from the released ones.");
            var thumbnails = Paintings.Keys.ToDictionary(key => key, key => Thumbnail(ArtRoot + "edits/" + key + "/" + key + ".png"));
            foreach (KeyValuePair<string, string> painting in Paintings)
            {
                string key = painting.Key;
                JToken row = rows.Single(value => (string)value["key"] == key);
                Assertions.Equal(ArtRoot + "edits/" + key + "/" + key + ".png", (string)row["sourceFile"], key + " uses its painting.");
                Assertions.Equal(painting.Value, (string)row["sourceSha256"], key + " painting is the reviewed one.");
                Assertions.Equal(ArtRoot + "sources/" + key + ".png", (string)row["originalSourceFile"], key + " keeps its first render.");
                Assertions.Equal((string)row["originalSourceSha256"], Sha(ArtRoot + "sources/" + key + ".png"), key + " first render is untouched.");
                int[] shown = Thumbnail(GameRoot + key + ".png");
                Assertions.Equal(key, thumbnails.OrderBy(value => Distance(shown, value.Value)).First().Key,
                    key + " shows its own painting and no other.");
                using (var image = new Bitmap(Full(GameRoot + key + ".png")))
                {
                    int[] crop = SummonPortraitPolicy.CropRect(SummonPortraitPolicy.IconSize, key);
                    Assertions.True(image.Width == 128 && image.Height == 128, key + " export size.");
                    var colours = new HashSet<int>();
                    for (int y = 0; y < crop[3]; y += 2)
                        for (int x = crop[0]; x < crop[0] + crop[2]; x += 2)
                            colours.Add(image.GetPixel(x, y).ToArgb());
                    Assertions.True(colours.Count > 500, key + " portrait column is a picture, not a blank.");
                }
            }
        }

        internal static void EveryArtConsumerIsRecordedOnce()
        {
            Dictionary<string, JToken> ledger = Ledger();
            var owners = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (JToken row in (JArray)Json(ArtRoot + "icon-manifest.json")["icons"])
                foreach (string symbol in row["blueprintSymbols"].Select(value => (string)value))
                {
                    Assertions.False(owners.ContainsKey(symbol), symbol + " is recorded once.");
                    owners.Add(symbol, (string)row["key"]);
                    Assertions.True(ledger.ContainsKey(symbol), symbol + " is an active identity.");
                }
            foreach (SummonCreatureSpec creature in SummonPortraitPolicy.PortraitCreatures())
                Owned(owners, ExpandedSummoningIdentityCatalog.UnitSymbol(creature), creature.Key);
            foreach (SummonFamily family in new[] { SummonFamily.Monster, SummonFamily.NaturesAlly })
                foreach (SummonVariantSpec variant in ExpandedSummoningCatalog.GenerateVariants(family))
                {
                    string symbol = ExpandedSummoningIdentityCatalog.AbilitySymbol(variant);
                    if (ledger.ContainsKey(symbol)) Owned(owners, symbol, variant.Creature.Key);
                    else Assertions.False(SummonVisibilityCatalog.IsPublished(variant), symbol + " is published without an identity.");
                }
            foreach (SummonNativeExpansionSpec option in SummonNativeExpansionCatalog.All) Owned(owners, option.Symbol, option.IconKey);
            Assertions.Equal("KMG.Summoning.Ability.SM.Tier9.Nalfeshnee.One|KMG.Summoning.Unit.Nalfeshnee",
                string.Join("|", owners.Where(value => value.Value == "nalfeshnee").Select(value => value.Key).OrderBy(value => value, StringComparer.Ordinal)),
                "Nalfeshnee has exactly its unit and its one spell entry.");
        }

        internal static void TrackerFallbackReachesOnlyItsOwnSummons()
        {
            const string movanic = "afe56099ff6046b40a359b7562c0424e", axiomite = "5adafaa653dc4de40b3ac73fa002a2ec";
            Dictionary<string, JToken> ledger = Ledger();
            foreach (var creature in new[] {
                new { Unit = movanic, Art = "movanic-deva", Token = "MovanicDeva", Defect = SummonNativePicture.Missing, Spells = 2, Classes = 8 },
                new { Unit = axiomite, Art = "axiomite", Token = "Axiomite", Defect = SummonNativePicture.AnotherCreature, Spells = 3, Classes = 12 } })
            {
                string[] sources = SummonTrackerPortraitPolicy.SourceNames(creature.Unit).ToArray();
                string[] registered = ledger.Keys.Where(symbol => symbol.Contains(".NativeOption.") && symbol.Contains("." + creature.Token + "."))
                    .Select(symbol => symbol.Replace('.', '_')).ToArray();
                Assertions.Equal(creature.Spells + creature.Classes, sources.Length, creature.Art + " source count.");
                Assertions.True(new HashSet<string>(sources).SetEquals(registered), creature.Art + " sources are exactly its registered entries.");
                foreach (string source in sources)
                {
                    Assertions.Equal(creature.Art, Fallback(creature.Unit, source, creature.Defect), source + " shows its menu art.");
                    Assertions.Equal(null, SummonTrackerPortraitPolicy.ArtKeyFor(creature.Unit, false, false, source, true, creature.Defect), "Module off.");
                    Assertions.Equal(null, SummonTrackerPortraitPolicy.ArtKeyFor(creature.Unit, true, true, source, true, creature.Defect), "A portrait set on the unit wins.");
                    Assertions.Equal(null, SummonTrackerPortraitPolicy.ArtKeyFor(creature.Unit, true, false, source, false, creature.Defect), "The spell must summon this creature and no other.");
                    Assertions.Equal(null, Fallback(creature.Unit, source, SummonNativePicture.Own), "A picture of its own wins.");
                    Assertions.Equal(null, Fallback(creature.Unit == movanic ? axiomite : movanic, source, creature.Defect), "Another creature's entry.");
                }
                foreach (string other in new[] { null, "", "SummonMonsterVIII", "KMG_Summoning_NativeOption_SM_Tier8_FrostGiant_One",
                    "KMG_Summoning_Adapter_MonsterTactician_Preserved_Tier8_One", sources[0] + "_Copy", sources[0].ToLowerInvariant() })
                    Assertions.Equal(null, Fallback(creature.Unit, other, creature.Defect), "Not an entry for this creature: " + other + ".");
            }
            Assertions.Equal(null, Fallback(movanic, "KMG_Summoning_NativeOption_SM_Tier8_MovanicDeva_One", SummonNativePicture.AnotherCreature),
                "Movanic Deva is replaced only while it has no picture.");
            foreach (SummonNativeExpansionSpec option in SummonNativeExpansionCatalog.All.Where(value => value.UnitGuid != movanic && value.UnitGuid != axiomite))
                foreach (SummonNativePicture picture in Enum.GetValues(typeof(SummonNativePicture)))
                    Assertions.Equal(null, Fallback(option.UnitGuid, option.Symbol.Replace('.', '_'), picture), option.CreatureKey + " keeps the game's picture.");
            Assertions.Equal(null, Fallback(null, "KMG_Summoning_NativeOption_SM_Tier8_MovanicDeva_One", SummonNativePicture.Missing), "No unit.");
            foreach (string key in SummonTrackerPortraitPolicy.ArtKeysInUse)
                Assertions.True(SummonIconCatalog.All.Any(icon => icon.Key == key), key + " uses art the menu already shows.");
        }

        private static string Fallback(string unit, string source, SummonNativePicture picture)
        { return SummonTrackerPortraitPolicy.ArtKeyFor(unit, true, false, source, true, picture); }

        private static void Owned(IDictionary<string, string> owners, string symbol, string key)
        {
            string owner;
            Assertions.True(owners.TryGetValue(symbol, out owner), symbol + " has no recorded art.");
            Assertions.Equal(key, owner, symbol + " art.");
        }

        private static Dictionary<string, JToken> Ledger()
        {
            return ((JArray)Json("blueprints/blueprints.json")["entries"]).Where(value => (string)value["status"] == "active")
                .ToDictionary(value => (string)value["symbol"], value => value, StringComparer.Ordinal);
        }

        private static string Full(string path)
        {
            var directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md"))) directory = directory.Parent;
            if (directory == null) throw new InvalidOperationException("Repository root unavailable.");
            return Path.Combine(directory.FullName, path.Replace('/', Path.DirectorySeparatorChar));
        }

        private static JObject Json(string path) { return JObject.Parse(File.ReadAllText(Full(path))); }

        private static string Sha(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(Full(path)))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        private static int[] Thumbnail(string path)
        {
            using (var image = new Bitmap(Full(path)))
            using (var small = new Bitmap(16, 16))
            {
                using (Graphics graphics = Graphics.FromImage(small))
                {
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.DrawImage(image, 0, 0, 16, 16);
                }
                return Enumerable.Range(0, 256).Select(index => small.GetPixel(index % 16, index / 16))
                    .SelectMany(pixel => new int[] { pixel.R, pixel.G, pixel.B }).ToArray();
            }
        }

        private static long Distance(int[] left, int[] right)
        { return left.Select((value, index) => (long)Math.Abs(value - right[index])).Sum(); }
    }
}
