using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingmakerGunslinger.FeatureModules;
using KingmakerGunslinger.TurnUndead;
using Newtonsoft.Json.Linq;

namespace KingmakerGunslinger.DomainTests
{
    internal static class TurnUndeadPolicyTests
    {

        internal static void SourceCatalogMatchesVerifiedNativeContracts()
        {
            TurnUndeadSourceContract[] all = TurnUndeadSourceCatalog.All.ToArray();
            Assertions.Equal(4, all.Length, "Exactly four native positive-channel sources.");
            var expected = new[]
            {
                new { Kind = TurnUndeadSourceKind.Cleric, Feature = "a79013ff4bcd4864cb669622a29ddafb",
                    Resource = "5e2bba3e07c37be42909a12945c27de7", Cost = 1,
                    Class = "67819271767a9dd4fbfd4ae700befea0", Stat = TurnUndeadDcStat.Charisma,
                    Harm = "279447a6bf2d3544d93a0a39c3b8e91d", Lawful = false },
                new { Kind = TurnUndeadSourceKind.Paladin, Feature = "cb6d55dda5ab906459d18a435994a760",
                    Resource = "9dedf41d995ff4446a181f143c3db98c", Cost = 2,
                    Class = "bfa11238e7ae3544bbeb4d0b92e897ec", Stat = TurnUndeadDcStat.Charisma,
                    Harm = "4937473d1cfd7774a979b625fb833b47", Lawful = true },
                new { Kind = TurnUndeadSourceKind.Hospitaler, Feature = "a9ab1bbc79ecb174d9a04699986ce8d5",
                    Resource = "b0e0c7716ab27c64fb4b131c9845c596", Cost = 1,
                    Class = "bfa11238e7ae3544bbeb4d0b92e897ec", Stat = TurnUndeadDcStat.Charisma,
                    Harm = "cc17243b2185f814aa909ac6b6599eaa", Lawful = true },
                new { Kind = TurnUndeadSourceKind.Empyreal, Feature = "7d49d7f590dc9a948b3bd1c8b7979854",
                    Resource = "f9af9354fb8a79649a6e512569387dc5", Cost = 1,
                    Class = "b3a505fb61437dc4097f43c3f8f9a4cf", Stat = TurnUndeadDcStat.Wisdom,
                    Harm = "e1536ee240c5d4141bf9f9485a665128", Lawful = false },
            };
            foreach (var row in expected)
            {
                TurnUndeadSourceContract source = TurnUndeadSourceCatalog.Require(row.Kind);
                Assertions.True(source.SourceFeatureGuid == row.Feature &&
                    source.ResourceGuid == row.Resource && source.ResourceCost == row.Cost &&
                    source.DcClassGuid == row.Class && source.DcStat == row.Stat &&
                    source.NativeHarmGuid == row.Harm && source.RequiresLawfulGood == row.Lawful,
                    "Source contract drifted for " + row.Kind + ".");
            }
            Assertions.Equal(4, all.Select(value => value.ResourceGuid).Distinct().Count(),
                "Each source spends its own existing pool; no pool is shared or created.");
            Assertions.True(all.All(value => value.ResourceGuid !=
                    TurnUndeadSourceCatalog.WizardTurnUndeadResourceGuid &&
                    value.SourceFeatureGuid != TurnUndeadSourceCatalog.WizardTurnUndeadGuid),
                "The wizard necromancer turning power is not a Turn Undead source.");
            string[] symbols = TurnUndeadSourceCatalog.AllSymbols().ToArray();
            Assertions.Equal(SummoningCurrentSurface.TurnUndeadLedgerIdentityCount, symbols.Length,
                "Feat, flight buff, two actions per source and the CotW paladin extra child.");
            JToken[] manifest = JObject.Parse(File.ReadAllText(Path.Combine(
                Environment.CurrentDirectory, "blueprints", "blueprints.json")))["entries"].ToArray();
            foreach (string symbol in symbols)
            {
                JToken entry = manifest.Single(value => (string)value["symbol"] == symbol);
                string type = symbol == TurnUndeadSourceCatalog.FeatSymbol ? "BlueprintFeature" :
                    symbol == TurnUndeadSourceCatalog.FleeingBuffSymbol ? "BlueprintBuff" : "BlueprintAbility";
                Assertions.True((string)entry["status"] == "active" &&
                    (string)entry["plannedType"] == type &&
                    (string)entry["milestone"] == "Turn Undead feat",
                    "Manifest identity drifted: " + symbol);
            }
            // Later missions append after Turn Undead; its block stays contiguous and immediately precedes them.
            int dualPistols = SummoningCurrentSurface.DualPistolsLedgerIdentityCount;
            int gunChemist = SummoningCurrentSurface.GunChemistLedgerIdentityCount;
            int blackTentacles = SummoningCurrentSurface.BlackTentaclesLedgerIdentityCount;
            int heirloom = SummoningCurrentSurface.HeirloomWeaponLedgerIdentityCount;
            int stacking = SummoningCurrentSurface.GunChemistStackingLedgerIdentityCount;
            int fighter = SummoningCurrentSurface.FighterFirearmsLedgerIdentityCount;
            int lastFeats = SummoningCurrentSurface.SnapShotLedgerIdentityCount + SummoningCurrentSurface.SwordAndPistolLedgerIdentityCount +
                SummoningCurrentSurface.GraveslingerLedgerIdentityCount + SummoningCurrentSurface.DoubleBarreledChoicesLedgerIdentityCount;
            int laterAppends = lastFeats + dualPistols + gunChemist + blackTentacles + heirloom + stacking + fighter +
                SummoningCurrentSurface.StartingFirearmChoiceLedgerIdentityCount +
                SummoningCurrentSurface.DoubleBarreledFirearmLedgerIdentityCount +
                SummoningCurrentSurface.DeadeyeIntentLedgerIdentityCount +
                SummoningCurrentSurface.SignatureDeedLedgerIdentityCount;
            Assertions.True(manifest.Skip(manifest.Length - laterAppends - symbols.Length).Take(symbols.Length)
                    .Select(value => (string)value["symbol"]).SequenceEqual(symbols) &&
                manifest.Skip(manifest.Length - laterAppends).Take(dualPistols)
                    .All(value => (string)value["milestone"] == "Dual pistols") &&
                manifest.Skip(manifest.Length - laterAppends + dualPistols).Take(gunChemist)
                    .All(value => (string)value["milestone"] == "Gun Chemist") &&
                manifest.Skip(manifest.Length - laterAppends + dualPistols + gunChemist).Take(blackTentacles)
                    .All(value => (string)value["milestone"] == "Black Tentacles") &&
                manifest.Skip(manifest.Length - laterAppends + dualPistols + gunChemist + blackTentacles).Take(heirloom)
                    .All(value => (string)value["milestone"] == "Heirloom weapon additions") &&
                manifest.Skip(manifest.Length - laterAppends + dualPistols + gunChemist + blackTentacles + heirloom).Take(stacking)
                    .All(value => (string)value["milestone"] == "Gun Chemist stacking") &&
                manifest.Skip(manifest.Length - laterAppends + dualPistols + gunChemist + blackTentacles + heirloom + stacking).Take(fighter)
                    .All(value => (string)value["milestone"] == "Fighter firearms training") &&
                manifest.Skip(manifest.Length - laterAppends + dualPistols + gunChemist + blackTentacles + heirloom + stacking + fighter)
                    .Take(SummoningCurrentSurface.StartingFirearmChoiceLedgerIdentityCount)
                    .All(value => (string)value["milestone"] == "Starting firearm choice") &&
                manifest.Skip(manifest.Length - lastFeats - SummoningCurrentSurface.SignatureDeedLedgerIdentityCount -
                        SummoningCurrentSurface.DeadeyeIntentLedgerIdentityCount -
                        SummoningCurrentSurface.DoubleBarreledFirearmLedgerIdentityCount)
                    .Take(SummoningCurrentSurface.DoubleBarreledFirearmLedgerIdentityCount)
                    .All(value => (string)value["milestone"] == "Double-barreled firearms") &&
                manifest.Skip(manifest.Length - lastFeats - SummoningCurrentSurface.SignatureDeedLedgerIdentityCount -
                        SummoningCurrentSurface.DeadeyeIntentLedgerIdentityCount)
                    .Take(SummoningCurrentSurface.DeadeyeIntentLedgerIdentityCount)
                    .All(value => (string)value["milestone"] == "Deadeye at the shot") &&
                manifest.Skip(manifest.Length - lastFeats - SummoningCurrentSurface.SignatureDeedLedgerIdentityCount)
                    .Take(SummoningCurrentSurface.SignatureDeedLedgerIdentityCount)
                    .All(value => (string)value["milestone"] == "Signature Deed") &&
                manifest.Skip(manifest.Length - lastFeats).Select(value => (string)value["milestone"]).Distinct().SequenceEqual(new[] { "Snap Shot", "Sword and Pistol", "Graveslinger", "Gunslinger expansion" }),
                "Turn Undead identities are the exact append-only block before the later dual-pistols, Gun Chemist, Black Tentacles, Heirloom Weapon, Gun Chemist stacking, Fighter firearms training, starting firearm, double-barreled firearm, Deadeye, Signature Deed and later feat appends.");
            Assertions.Equal(11, symbols.Distinct(StringComparer.Ordinal).Count(),
                "Source-specific child identities never share a symbol.");
        }

        internal static void LifecycleRegistersIndependentlyOfPublication()
        {
            for (int update = 0; update < 5000; update++)
                Assertions.Equal(TurnUndeadStartupDecision.Wait, TurnUndeadLifecyclePolicy.Decide(false, false),
                    "Registration waits for the real ready state, never an update count.");
            Assertions.Equal(TurnUndeadStartupDecision.Run, TurnUndeadLifecyclePolicy.Decide(true, false),
                "Ready after more than 600 updates still registers.");
            Assertions.Equal(TurnUndeadStartupDecision.Run, TurnUndeadLifecyclePolicy.Decide(true, true),
                "A ready library registers even if a later step reported failure.");
            Assertions.Equal(TurnUndeadStartupDecision.Blocked, TurnUndeadLifecyclePolicy.Decide(false, true),
                "Only the terminal core failure blocks.");

            // A publication failure after valid registration: the registered identities stay, the
            // foreign surface (here a stand-in feat list) is restored exactly.
            var identities = new List<string>();
            var foreignSurface = new List<string> { "native-a", "native-b" };
            string[] surfaceBefore = foreignSurface.ToArray();
            bool registrationRolledBack = false;
            TurnUndeadInstallOutcome outcome = TurnUndeadLifecyclePolicy.Install(
                () => identities.AddRange(TurnUndeadSourceCatalog.AllSymbols()),
                () => { registrationRolledBack = true; identities.Clear(); },
                () => { foreignSurface.Add(TurnUndeadSourceCatalog.FeatSymbol); throw new InvalidOperationException("offer"); },
                () => foreignSurface.Remove(TurnUndeadSourceCatalog.FeatSymbol));
            Assertions.True(outcome.Registered && !outcome.Published && outcome.PublicationFailure != null &&
                outcome.RegistrationFailure == null && !registrationRolledBack,
                "A publication failure keeps the registration.");
            Assertions.True(identities.Count == 11 && identities.Distinct(StringComparer.Ordinal).Count() == 11,
                "The eleven saved identities stay singular and resolvable.");
            Assertions.True(foreignSurface.SequenceEqual(surfaceBefore), "The foreign surface is restored exactly.");

            bool publicationRan = false;
            TurnUndeadInstallOutcome failed = TurnUndeadLifecyclePolicy.Install(
                () => { identities.Add("partial"); throw new InvalidOperationException("register"); },
                () => identities.Remove("partial"),
                () => publicationRan = true, () => { });
            Assertions.True(!failed.Registered && !failed.Published && failed.RegistrationFailure != null &&
                !publicationRan && !identities.Contains("partial"),
                "A registration failure rolls back registration and never publishes.");
        }

        internal static void CotwSeamsSeparateShapeFromOptionalValues()
        {
            Assertions.Equal(TurnUndeadSeamState.OptionalAbsent, TurnUndeadCotwSeamPolicy.Classify(true, true, false, 0),
                "A valid member whose optional holder was never created is reported absent.");
            Assertions.Equal(TurnUndeadSeamState.Apply, TurnUndeadCotwSeamPolicy.Classify(true, true, true, 1),
                "A valid holder with its component integrates.");
            Assertions.Equal(TurnUndeadSeamState.Drift, TurnUndeadCotwSeamPolicy.Classify(false, false, false, 0),
                "A missing required member is drift.");
            Assertions.Equal(TurnUndeadSeamState.Drift, TurnUndeadCotwSeamPolicy.Classify(true, false, true, 1),
                "A member of the wrong type is drift.");
            Assertions.Equal(TurnUndeadSeamState.Drift, TurnUndeadCotwSeamPolicy.Classify(true, true, true, 0),
                "A present holder without its required component is drift, never a silent success.");
            // An already-populated list (every Turn identity present after earlier entries) is unchanged.
            object[] turn = { new object(), new object() };
            object[] populated = { new object(), turn[0], turn[1] };
            Assertions.True(TurnUndeadListPolicy.AppendMissing(populated, turn) == null,
                "An already-populated list is not appended again.");
        }

        internal static void RepeatSavesAreIntelligentOnly()
        {
            Assertions.Equal(TurnUndeadRoundDecision.NotOwned, TurnUndeadRules.DecideRound(false, false),
                "An uninitialized effect owns no round save.");
            Assertions.Equal(TurnUndeadRoundDecision.NoRepeatSave, TurnUndeadRules.DecideRound(true, true),
                "Mindless undead receive no repeat save.");
            Assertions.Equal(TurnUndeadRoundDecision.RollRepeatSave, TurnUndeadRules.DecideRound(true, false),
                "Intelligent undead roll each round.");
        }

        internal static void PoolLabelsNeverExposeResourceIdentifiers()
        {
            Assertions.Equal("Lantern Channel", TurnUndeadPoolLabelPolicy.FromAssetName("LanternChannelResource"),
                "A provider asset name becomes readable words without its Resource suffix.");
            Assertions.Equal("Harbor Mercy Charge", TurnUndeadPoolLabelPolicy.FromAssetName("HarborMercyCharge"),
                "A letters-only asset name without the suffix is kept.");
            foreach (string unusable in new[] { null, "", "Resource", "$FixtureBeaconPool", "Pool_690b4aad",
                "LanternChannelResource2", "abcdefabResource", "984ee4f5f6a443a4a1680e536993f840" })
                Assertions.Equal((string)null, TurnUndeadPoolLabelPolicy.FromAssetName(unusable),
                    "An empty, symbolic, numbered or identifier-like asset name is not shown: " + (unusable ?? "<null>"));

            Assertions.Equal("Beacon of Hope", TurnUndeadPoolLabelPolicy.Localized(" Beacon of Hope ", "Pool.Key"),
                "A localized pool name is used as written.");
            Assertions.Equal("Lantern of Dawn", TurnUndeadPoolLabelPolicy.Localized("Lantern of Dawn", "Mod.Lantern.Name"),
                "A readable third-party pool name is kept.");
            Assertions.Equal("Ki Pool [Monk]", TurnUndeadPoolLabelPolicy.Localized("Ki Pool [Monk]", "Pool.Key"),
                "A bracketed word that is not an identifier is kept.");
            foreach (string suffixed in new[] { "Beacon of Hope [984ee4f5]", "Beacon of Hope[984EE4F5]",
                "Beacon of Hope [984ee4f5f6a443a4a1680e536993f840]", " Beacon of Hope [984ee4f5-f6a4-43a4-a168-0e536993f840] " })
                Assertions.Equal("Beacon of Hope", TurnUndeadPoolLabelPolicy.Localized(suffixed, "Pool.Key"),
                    "A trailing bracketed resource identifier is removed: " + suffixed);
            foreach (string unusable in new[] { null, "", "  ", "Pool.Key", " Pool.Key ", "{g|Encyclopedia:Channel}Channel{/g}",
                "984ee4f5f6a443a4a1680e536993f840", "984EE4F5-F6A4-43A4-A168-0E536993F840", "[984ee4f5]",
                " 984ee4f5f6a443a4a1680e536993f840 " })
                Assertions.Equal((string)null, TurnUndeadPoolLabelPolicy.Localized(unusable, "Pool.Key"),
                    "A missing, blank, key-echo or template pool name falls back: " + (unusable ?? "<null>"));
        }

        internal static void ClassificationMatchesReviewedNativeInventory()
        {
            JObject fixture = JObject.Parse(File.ReadAllText(Path.Combine(
                Environment.CurrentDirectory, "tests", "fixtures", "turn-undead",
                "native-undead-classification.json")));
            JToken[] rows = fixture["rows"].ToArray();
            Assertions.Equal(139, rows.Length, "The reviewed historical inventory has 139 distinct identities.");
            Assertions.Equal(rows.Length, rows.Select(row => (string)row["unit"]).Distinct().Count(),
                "Each historical identity occurs once.");
            int mindless = 0;
            foreach (JToken row in rows)
            {
                var record = new TurnUndeadUnitRecord((string)row["unit"], (string)row["typeGuid"],
                    row["identityFacts"].Select(value => (string)value));
                TurnUndeadClassification result = TurnUndeadClassificationPolicy.Classify(record);
                string expected = (string)row["expectedMind"];
                Assertions.Equal(expected, result.Mind.ToString(),
                    "Classification of " + row["name"] + " (" + row["unit"] + ") disagrees with review: " +
                    row["reviewReason"] + "; rule=" + result.Rule);
                if (result.Mind == TurnUndeadMind.Mindless) mindless++;
            }
            Assertions.Equal(29, mindless, "The reviewed inventory has 29 mindless identities after the six owner decisions.");
            Assertions.Equal(110, rows.Length - mindless, "The reviewed inventory has 110 intelligent identities.");
        }

        internal static void IntelligenceNameAndBrainAreNotEvidence()
        {
            // Ordinary skeleton and zombie both have Intelligence 10 and share
            // "Dumb Monster Brain" with the zombie lord (Intelligence 12).
            var skeleton = Classify("e8658c2a211043e4b983a666d3c7068e",
                TurnUndeadClassificationPolicy.SkeletonType);
            var zombie = Classify("4c44d7b485cbc8741a1c91affd8a03f3",
                TurnUndeadClassificationPolicy.ZombieType);
            var lord = Classify("a2803487ba242f144a3df7c672cf58ac",
                TurnUndeadClassificationPolicy.ZombieType, "8464aa8993bc72343918be0e0c42874a");
            var champion = Classify("f2917899f6976fc4ebc16724a592d0b7",
                TurnUndeadClassificationPolicy.SkeletonType);
            Assertions.True(skeleton.Mind == TurnUndeadMind.Mindless &&
                zombie.Mind == TurnUndeadMind.Mindless, "Int-10 skeleton/zombie stay mindless.");
            Assertions.True(lord.Mind == TurnUndeadMind.Intelligent &&
                lord.Rule == TurnUndeadClassificationPolicy.RuleIntelligentFact,
                "A zombie lord sharing the zombie type and brain is intelligent by identity.");
            Assertions.True(champion.Mind == TurnUndeadMind.Intelligent &&
                champion.Rule == TurnUndeadClassificationPolicy.RuleUnitException,
                "A skeletal champion inside the Skeleton type is intelligent.");
            // The same zombie-lord unit loses its intelligence only if its
            // identity fact is absent; a renamed copy keeps it.
            var unknownUnitWithMarker = Classify("00000000000000000000000000000001",
                TurnUndeadClassificationPolicy.ZombieType, "97db9c223d908ce42a26e2ed04b54129");
            Assertions.Equal(TurnUndeadMind.Intelligent, unknownUnitWithMarker.Mind,
                "Identity facts classify unseen units of a mindless family.");
            var thirdParty = Classify("00000000000000000000000000000002", "0123456789abcdef0123456789abcdef");
            Assertions.True(thirdParty.Mind == TurnUndeadMind.Intelligent &&
                thirdParty.Rule == TurnUndeadClassificationPolicy.RuleUnclassified,
                "Unknown content keeps native every-round saves and is reported as unclassified.");
            // Owner decision 2026-11-28: seven identified creatures inside mindless families are intelligent by
            // explicit exception; the families themselves and the Animate Dead skeleton stay mindless.
            foreach (var decided in new[]
            {
                new { Unit = "f68391521a2175647ab311fc64108574", Type = TurnUndeadClassificationPolicy.SkeletonType },
                new { Unit = "fe662d20a0272bb4ea66bef675b4b52d", Type = TurnUndeadClassificationPolicy.CyclopZombieType },
                new { Unit = "113ee4680b60b974696313c00b29c4aa", Type = TurnUndeadClassificationPolicy.CyclopZombieType },
                new { Unit = "2e286f14e73b385499551761afa66ce1", Type = TurnUndeadClassificationPolicy.CyclopZombieType },
                new { Unit = "f0a4efcaa7173bd43ba7fcf1f576e484", Type = TurnUndeadClassificationPolicy.CyclopZombieType },
                new { Unit = "976d4937eb2620c4baf465bb6c7a00a7", Type = TurnUndeadClassificationPolicy.SkeletonType },
                new { Unit = "39ace3bd77efd5546ad85b9e9947a311", Type = TurnUndeadClassificationPolicy.SkeletonType },
            })
            {
                var value = Classify(decided.Unit, decided.Type);
                Assertions.True(value.Mind == TurnUndeadMind.Intelligent && !value.OwnerReview &&
                    value.Rule == TurnUndeadClassificationPolicy.RuleUnitException,
                    "Owner-decided creature " + decided.Unit + " is intelligent by explicit exception, no longer provisional.");
            }
            foreach (string unit in new[]
            {
                "037c02096637e864ebe2da0fc1122f70",
                "3fefbe1243265274f89e0280fb87a31b",
                "772a2f0e7584047488f574e783389f6a",
                "b421201cd8ab9af4a933602aa0786500",
                "bad3213a31f643a4c947766f489f7b4d",
                "ce2d24dec712e094d94c336053abeb57",
            })
            {
                // Exact identity takes precedence over the family, including an absent or different native type.
                foreach (string type in new[] { TurnUndeadClassificationPolicy.CyclopZombieType, string.Empty })
                {
                    var value = Classify(unit, type);
                    Assertions.True(value.Mind == TurnUndeadMind.Intelligent && !value.OwnerReview &&
                        value.Rule == TurnUndeadClassificationPolicy.RuleUnitException &&
                        TurnUndeadRules.DecideRound(true, value.Mind == TurnUndeadMind.Mindless) ==
                            TurnUndeadRoundDecision.RollRepeatSave,
                        "The owner-approved martial cyclops recovers by explicit identity: " + unit);
                }
            }
            foreach (string unit in new[]
            {
                "5c9facb3d35d6ef449ac8ab5a0b237a7",
                "8d03bafee9a97b84a97ab85275b1e74a",
                "910c593b52847ba45bcd165efafabcbf",
                "af31a643df5a52343b545af8254370fa",
                "b25195b4392405e47b622cda9361d813",
                "c1443f493ff3fcd4c8506818a181652a",
                "ccc5faf34b4788b429b9dacbfbcfdc43",
            })
            {
                var value = Classify(unit, TurnUndeadClassificationPolicy.CyclopZombieType);
                Assertions.True(value.Mind == TurnUndeadMind.Mindless && value.Rule == TurnUndeadClassificationPolicy.RuleMindlessFamily,
                    "The retained native cyclops family rule applies to " + unit);
            }
            var animated = Classify("4050be4512d245f40bf9461074b672f4", TurnUndeadClassificationPolicy.SkeletonType);
            var unlistedCyclops = Classify("00000000000000000000000000000003", TurnUndeadClassificationPolicy.CyclopZombieType);
            Assertions.True(animated.Mind == TurnUndeadMind.Mindless && unlistedCyclops.Mind == TurnUndeadMind.Mindless,
                "The Animate Dead skeleton and unlisted dread zombie cyclopes keep the mindless family rule.");
        }

        internal static void ForeignListAppendIsIdempotentAndPreserving()
        {
            object a = new object(), b = new object(), turn1 = new object(), turn2 = new object();
            object[] before = { a, b };
            object[] after = TurnUndeadListPolicy.AppendMissing(before, new[] { turn1, turn2 });
            Assertions.True(after != null && after.Length == 4 && ReferenceEquals(after[0], a) &&
                ReferenceEquals(after[1], b) && ReferenceEquals(after[2], turn1) &&
                ReferenceEquals(after[3], turn2), "Existing entries and order are preserved.");
            Assertions.True(TurnUndeadListPolicy.AppendMissing(after, new[] { turn1, turn2 }) == null,
                "Repeated publication appends nothing.");
            object[] partial = TurnUndeadListPolicy.AppendMissing(new[] { a, turn2 }, new[] { turn1, turn2 });
            Assertions.True(partial.Length == 3 && partial.Count(value => ReferenceEquals(value, turn2)) == 1,
                "A partially present list gains only the missing identity.");
            Assertions.Equal(2, TurnUndeadListPolicy.AppendMissing<object>(null, new[] { turn1, turn2 }).Length,
                "A null list is treated as empty.");
        }

        internal static void SettingsKeyDefaultsOnWithoutSchemaMigration()
        {
            string path = Path.Combine(Path.GetTempPath(), "kmg-turn-undead-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            try
            {
                string settings = Path.Combine(path, FeatureModuleSettingsStore.FileName);
                Assertions.True(FeatureModuleSettingsStore.Load(path).ActiveTurnUndead,
                    "Missing settings offer Turn Undead.");
                File.WriteAllText(settings, "{\"schemaVersion\":12,\"bodyguard-feats\":false}");
                FeatureModuleSettingsState existing = FeatureModuleSettingsStore.Load(path);
                Assertions.True(existing.ActiveTurnUndead && existing.Source == "settings" &&
                    !existing.Active.BodyguardFeats, "A schema-12 file without the key is ON and not migrated.");
                existing.SetPendingTurnUndead(false);
                Assertions.True(existing.RestartRequired && existing.ActiveTurnUndead,
                    "Turning the feat off applies only after restart.");
                FeatureModuleSettingsStore.Save(existing);
                JObject saved = JObject.Parse(File.ReadAllText(settings));
                Assertions.True((int)saved["schemaVersion"] == FeatureModuleSettingsStore.CurrentSchemaVersion &&
                    saved[FeatureModuleSettingsStore.TurnUndeadId].Type == JTokenType.Boolean &&
                    !(bool)saved[FeatureModuleSettingsStore.TurnUndeadId] &&
                    !(bool)saved["bodyguard-feats"], "The key saves beside unchanged modules.");
                FeatureModuleSettingsState reloaded = FeatureModuleSettingsStore.Load(path);
                Assertions.True(!reloaded.ActiveTurnUndead && !reloaded.RestartRequired &&
                    reloaded.Active.Equals(existing.Active), "OFF round-trips without touching modules.");
                // Generator-to-loader: the documents the generated profiles write
                // (scripts/FeatureModuleCatalog.ps1 New-KmgFeatureModuleSettingsDocument and the
                // compatibility runner; Test-FeatureModuleCompatibilityParameters.ps1 asserts the
                // generator writes exactly these files) load as written.
                string generated = Path.Combine(Environment.CurrentDirectory, "tests", "fixtures",
                    "turn-undead", "generated-profiles");
                foreach (var expected in new[]
                {
                    new { File = "all-off.json", Gunslinger = false, Turn = false },
                    new { File = "turn-undead-alone.json", Gunslinger = false, Turn = true },
                    new { File = "gunslinger-turn-undead-off.json", Gunslinger = true, Turn = false }
                })
                {
                    File.Copy(Path.Combine(generated, expected.File), settings, true);
                    FeatureModuleSettingsState profile = FeatureModuleSettingsStore.Load(path);
                    FeatureModuleConfiguration modules = profile.Active;
                    Assertions.True(!profile.Recovered && profile.ActiveTurnUndead == expected.Turn &&
                        modules.Gunslinger == expected.Gunslinger && !modules.AcadamaeGraduate && !modules.ShieldOther &&
                        !modules.ExpandedSummoning && !modules.ElvenBranchedSpears && !modules.EasternWeapons &&
                        !modules.BrownFurTransmuter && !modules.UrbanBarbarian && !modules.BodyguardFeats &&
                        !modules.ProtectionFromAlignmentControlImmunity && !modules.ElementalRaces &&
                        !modules.TeleportationSpells && !modules.MagicCircleSpells,
                        "The generated profile " + expected.File + " loads with exactly its written values.");
                }
                File.WriteAllText(settings, "{\"schemaVersion\":12,\"turn-undead\":\"no\"}");
                FeatureModuleSettingsState malformed = FeatureModuleSettingsStore.Load(path, value => { });
                Assertions.True(malformed.Recovered && malformed.ActiveTurnUndead,
                    "A malformed value uses the existing quarantined recovery.");
            }
            finally { Directory.Delete(path, true); }
        }

        private static TurnUndeadClassification Classify(string unit, string type,
            params string[] facts)
        { return TurnUndeadClassificationPolicy.Classify(new TurnUndeadUnitRecord(unit, type, facts)); }
    }
}
