using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingmakerGunslinger.ElementalRaces;
using KingmakerGunslinger.FavoredClass;
using Newtonsoft.Json.Linq;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>The four-race Mostly Human companion trait and its scoped host bridge (Phase 5).</summary>
    internal static class ElementalMostlyHumanTests
    {
        // The Expanded Summoning Phase 1 appends (0.0.139) precede these blocks.
        private static readonly int PrecedingManifestEntries = 1913 + 43 +
            ExpandedSummoningSprint3Tests.AppendedLedgerIdentities +
            ExpandedSummoningSprint4Tests.AppendedLedgerIdentities +
            ExpandedSummoningSprint5Tests.AppendedLedgerIdentities +
            ExpandedSummoningSprint6Tests.AppendedLedgerIdentities +
            ExpandedSummoningSprint7Tests.AppendedLedgerIdentities +
            ExpandedSummoningSprint8Tests.AppendedLedgerIdentities +
            ExpandedSummoningCorrectionTests.AppendedLedgerIdentities;

        private static string Read(params string[] parts)
        {
            return File.ReadAllText(Path.Combine(new[] { Environment.CurrentDirectory }
                .Concat(parts).ToArray()));
        }

        internal static void PolicyInventoryIsExact()
        {
            ElementalMostlyHumanPolicy.Validate();
            IList<string> symbols = ElementalMostlyHumanPolicy.Symbols();
            Assertions.Equal(13, symbols.Count, "Identity plus selection, standard and trait per parent.");
            Assertions.Equal("KMG.MostlyHuman.Identity", symbols[0], "The shared identity comes first.");
            Assertions.True(symbols.All(value => value.StartsWith(ElementalMostlyHumanPolicy.Prefix,
                StringComparison.Ordinal)), "Its own family, outside the pinned KMG.ElementalRaces inventory.");
            string[] languages = { "Ignan", "Terran", "Auran", "Aquan" };
            IList<ElementalMostlyHumanDefinition> ordered = ElementalMostlyHumanPolicy.Ordered();
            Assertions.Equal(4, ordered.Count, "Four parent races.");
            for (int index = 0; index < ordered.Count; index++)
            {
                ElementalMostlyHumanDefinition definition = ordered[index];
                Assertions.Equal((ElementalHeritageRace)index, definition.Race, "Parent order.");
                Assertions.Equal(languages[index], definition.ElementalLanguage, "Elemental language.");
                string basic = definition.DescribeTrait(MostlyHumanBonusAccess.None);
                Assertions.True(basic.Contains("both human and " + definition.RaceName.ToLowerInvariant()) &&
                    !basic.Contains("favored class") && !basic.Contains("grit"), "Only dual identity before the host is ready.");
                string available = definition.DescribeTrait(MostlyHumanBonusAccess.Full);
                Assertions.True(available.StartsWith(basic, StringComparison.Ordinal) &&
                    available.Contains("choose human favored class bonuses") && available.Contains("one bonus per level") &&
                    !available.Contains("grit"), "A host human bonus is enough even with our own integration off.");
                string grit = definition.DescribeTrait(MostlyHumanBonusAccess.GunslingerGrit);
                Assertions.Equal(basic + " As a gunslinger, you can choose the human grit bonus. " +
                    "You can choose only one favored class bonus per level.", grit,
                    "A failed host bridge still advertises our published human grit choice, and only that.");
                Assertions.False(grit.Contains("choose human favored class bonuses"), "Limited access is not full access.");
                Assertions.Equal(basic, definition.DescribeTrait(MostlyHumanBonusAccess.None), "Withdrawing access restores the original trait.");
                Assertions.True(string.CompareOrdinal(
                    ElementalMostlyHumanPolicy.ForSymbol(definition.StandardSymbol).Guid,
                    ElementalMostlyHumanPolicy.ForSymbol(definition.TraitSymbol).Guid) < 0,
                    definition.RaceName + " standard entry sorts first.");
            }
            Assertions.Equal(ElementalMostlyHumanPolicy.IdentitySymbol,
                "KMG.MostlyHuman.Identity", "Permission-graph identity.");
            // Host bridge leaves x our published grit choice.
            Assertions.Equal(MostlyHumanBonusAccess.Full, ElementalMostlyHumanPolicy.BonusAccess(3, true), "full with both");
            Assertions.Equal(MostlyHumanBonusAccess.Full, ElementalMostlyHumanPolicy.BonusAccess(3, false), "host alone, integration off");
            Assertions.Equal(MostlyHumanBonusAccess.GunslingerGrit, ElementalMostlyHumanPolicy.BonusAccess(0, true),
                "bridge failed, grit published");
            Assertions.Equal(MostlyHumanBonusAccess.None, ElementalMostlyHumanPolicy.BonusAccess(0, false), "neither");
        }

        // L08: the committed Mostly Human block follows the Favored Class block exactly.
        internal static void ManifestBlockFollowsTheFavoredClassBlock()
        {
            JToken[] entries = JObject.Parse(Read("blueprints", "blueprints.json"))["entries"].ToArray();
            int start = PrecedingManifestEntries + FavoredClassIdentityCatalog.IdentityCount;
            JToken[] block = entries.Skip(start).Take(ElementalMostlyHumanPolicy.IdentityCount).ToArray();
            IList<ElementalMostlyHumanIdentity> identities = ElementalMostlyHumanPolicy.All;
            Assertions.Equal(identities.Count, block.Length, "Mostly Human identity block remains exact.");
            Assertions.Equal("KMG.Summoning.Natural.DireBat.Blindsense",
                (string)entries[start + identities.Count]["symbol"],
                "The next append belongs to Expanded Summoning Phase 2.");
            for (int index = 0; index < identities.Count; index++)
            {
                Assertions.Equal(identities[index].Symbol, (string)block[index]["symbol"], "Symbol at " + index);
                Assertions.Equal(identities[index].Guid, (string)block[index]["guid"], "GUID at " + index);
                Assertions.Equal(identities[index].PlannedType, (string)block[index]["plannedType"],
                    "Type at " + index);
                Assertions.Equal("active", (string)block[index]["status"], "Status at " + index);
                Assertions.Equal(ElementalMostlyHumanPolicy.Milestone, (string)block[index]["milestone"],
                    "Milestone at " + index);
            }
            Assertions.Equal(240, entries.Count(value => ((string)value["symbol"]).StartsWith(
                "KMG.ElementalRaces.", StringComparison.Ordinal) && !((string)value["symbol"]).StartsWith("KMG.ElementalRaces.CharacterTraits.",StringComparison.Ordinal) && (string)value["status"] == "active"),
                "The pinned elemental race inventory is unchanged.");
        }

        // The companion trait is real racial material: a Heritage-phase
        // choice that keeps the race blueprint, stats, heritages, traits and
        // creature-type facts, and grants one shared identity fact.
        internal static void FactoryAddsAHeritageChoiceWithoutTouchingRaceIdentity()
        {
            string factory = Read("src", "KingmakerGunslinger", "ElementalRaces",
                "ElementalMostlyHumanBlueprints.cs");
            foreach (string token in new[]
            {
                "selection.Group = FeatureGroup.AasimarHeritage;",
                "selection.Obligatory = false;",
                "selection.AllFeatures = new[] { standard, trait };",
                "grant.Facts = new BlueprintUnitFact[] { identity };",
                "feature.HideInUI = true;",
                "feature.IsClassFeature = true;",
                "!set.Identity.IsClassFeature",
                "before.Concat(new BlueprintFeatureBase[] { race.Selection })",
                "if (index < _published.Count && ReferenceEquals(race.Features, _published[index]))"
            })
                Assertions.True(factory.Contains(token), "Mostly Human factory token: " + token);
            foreach (string forbidden in new[]
            {
                "9054d3988d491d944ac144e27b6bc318", "OutsiderType", "0a5d473ead98b0646b94495af250fdc4",
                "SetRace", "RaceId", "AddStatBonus", "Doll", "RemoveFeature"
            })
                Assertions.False(factory.Contains(forbidden),
                    "The companion trait never rewrites race or type identity: " + forbidden);
            string bootstrap = Read("src", "KingmakerGunslinger", "Bootstrap", "BlueprintBootstrap.cs");
            Assertions.True(bootstrap.Contains("var mostlyHumanRegistry = new BlueprintRegistry(") &&
                bootstrap.Contains("mostlyHumanRegistry.RollbackAll();") &&
                bootstrap.Contains("bool offerMostlyHuman = publicationPlan.ElementalRaceSelectors &&") &&
                bootstrap.Contains("_mostlyHuman.Publication = ElementalMostlyHumanPublication.Apply(_mostlyHuman);") &&
                bootstrap.Contains("FavoredClassRuntime.ConfigureMostlyHumanIdentity(\n" +
                    "                        _mostlyHuman.Identity);"),
                "Registered in a contained registry, identity configured, published only when enabled.");
        }

        // Charter 5.2/6.5: exactly the host's own Human race prerequisite
        // instances (its human favored-class leaves and human race traits),
        // only the verified Mostly Human permission, fail closed, and owned by
        // the racial trait rather than the favored-class integration switch.
        internal static void HostBridgeIsExactlyScoped()
        {
            string bridge = Read("src", "KingmakerGunslinger", "FavoredClass", "Hooks",
                "FavoredClassHostRaceBridge.cs");
            foreach (string token in new[]
            {
                "foreach (KeyValuePair<string, BlueprintFeatureSelection> entry in host.BonusSelections)",
                "foreach (BlueprintScriptableObject blueprint in library.BlueprintsByAssetId.Values.Distinct())",
                "component.GetType() == host.PrerequisiteRaceType &&",
                "ReferenceEquals(host.PrerequisiteRaceField.GetValue(component), human)",
                "if (__result || __1 == null || !IsTracked(__instance))",
                "if (FavoredClassRuntime.GrantsHostHumanAccess(__1))",
                "check.DeclaringType != host.PrerequisiteRaceType"
            })
                Assertions.True(bridge.Contains(token), "Bridge scope token: " + token);
            foreach (string forbidden in new[] { "SetRace", "Progression.Race =", "__result = false",
                "ZFavoredClass", "[HarmonyPatch", ".name.Contains(", "Appearance", "Doll" })
                Assertions.False(bridge.Contains(forbidden), "Bridge must not: " + forbidden);
            string coordinator = Read("src", "KingmakerGunslinger", "FavoredClass",
                "FavoredClassIntegrationCoordinator.cs");
            int prepare = coordinator.IndexOf("string attached = PrepareAncestryBridge(context, host)", StringComparison.Ordinal);
            int disabled = coordinator.IndexOf("if (!profile.IntegrationEnabled)\n", StringComparison.Ordinal);
            int commit = coordinator.IndexOf("publication.Commit();", StringComparison.Ordinal);
            Assertions.True(prepare > 0 && disabled > prepare && commit > prepare,
                "The racial bridge is scoped before the integration switch and before any publication commits.");
            Assertions.True(coordinator.Contains("Hooks.FavoredClassHostRaceBridge.Prepare(context.Harmony,") &&
                coordinator.Contains("Hooks.FavoredClassHostRaceBridge.Clear();"),
                "A failed bridge preparation empties only the bridge scope.");
        }

        internal static void HostBridgeAddsOnlyMostlyHumanGeniekin()
        {
            const string fact = "kmg.test.mostly-human";
            foreach (string parent in FavoredClassAncestry.ElementalParents)
            {
                Assertions.True(FavoredClassEligibility.GrantsHostHumanAccess(
                    new FavoredClassAncestryEvidence(parent, new[] { fact }), fact),
                    parent + " with the verified trait counts as human for the host.");
                Assertions.False(FavoredClassEligibility.GrantsHostHumanAccess(
                    new FavoredClassAncestryEvidence(parent, new string[0]), fact),
                    parent + " without the trait gains nothing.");
            }
            foreach (string other in new[]
            {
                FavoredClassAncestry.HalfElf, FavoredClassAncestry.HalfOrc, FavoredClassAncestry.Aasimar,
                FavoredClassAncestry.Tiefling, FavoredClassAncestry.Dwarf, FavoredClassAncestry.Suli,
                FavoredClassAncestry.Human
            })
                Assertions.False(FavoredClassEligibility.GrantsHostHumanAccess(
                    new FavoredClassAncestryEvidence(other, new[] { fact }), fact),
                    other + " keeps exactly the host's own policy.");
            Assertions.False(FavoredClassEligibility.GrantsHostHumanAccess(
                new FavoredClassAncestryEvidence(null, new[] { fact }), fact),
                "An unrecognized race gains nothing.");
            Assertions.False(FavoredClassEligibility.GrantsHostHumanAccess(
                new FavoredClassAncestryEvidence(FavoredClassAncestry.Ifrit, new[] { fact }), null),
                "Without a verified identity nothing is granted.");
            Assertions.False(FavoredClassEligibility.GrantsHostHumanAccess(null, fact),
                "Missing evidence grants nothing.");
        }
    }
}
