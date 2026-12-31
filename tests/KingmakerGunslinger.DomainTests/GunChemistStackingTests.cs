using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingmakerGunslinger.Compatibility;
using KingmakerGunslinger.FavoredClass;
using KingmakerGunslinger.GunChemist;
using Newtonsoft.Json.Linq;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>The Toxicant / Gun Chemist pair: identity, eligibility, claims, position and rollback.</summary>
    internal static class GunChemistStackingTests
    {
        private const string Grenadier = "6af888a7800b3e949a40f558ff204aae", Vivisectionist = "68cbcd9fbf1fb1d489562f829bb97e38";

        // Written out from the installed archetypes, independently of the production lists.
        private const string Bomb = "c59b2f256f5a70a4d896568658315b7d", Resistance = "c9022272c87bd66429176ce5c597989c",
            Improvement = "a18ef0e245904e1a8bd52c6a990a3abb";
        private static readonly string[] ToxicantLoses = {
            "1:cee8f65448ce71c4b8b8ca13751dd8ea", "14:75ba281feb2b96547a3bfb12ecaff052" };
        private static readonly string[] ToxicantGains = {
            "1:ad791400d83d45529b4f572f5ea5c185", "3:" + Improvement, "3:60e0030d30a64d9f8e624d09767594d3", "6:" + Improvement,
            "6:998474cb9c20449ba4230c799201b386", "9:" + Improvement, "12:" + Improvement, "15:" + Improvement, "18:" + Improvement };
        private static readonly string[] ChemistLoses = {
            "1:65c538dcfd91930489ad3ab18ad9204b", "1:" + Bomb, "3:" + Bomb, "5:" + Bomb, "7:" + Bomb, "9:" + Bomb, "11:" + Bomb,
            "13:" + Bomb, "15:" + Bomb, "17:" + Bomb, "19:" + Bomb, "2:" + Resistance, "5:" + Resistance, "8:" + Resistance,
            "10:202af59b918143a4ab7c33d72c8eb6d5" };

        internal static void IdentityIsTheHostsOwn()
        {
            // The same arithmetic gives the ids Favored Class 1.3.1 lists for its existing Toxicant pairs.
            Assertions.Equal("c765be0765dc7700028639010b1b7050",
                FavoredClassHostContract.MergeIds(Grenadier, ToxicantStackRules.ToxicantGuid), "Grenadier / Toxicant");
            Assertions.Equal("c556fb3f5ac8f8401190e3db6f8244c6",
                FavoredClassHostContract.MergeIds(Vivisectionist, ToxicantStackRules.ToxicantGuid), "Vivisectionist / Toxicant");
            Assertions.Equal(ToxicantStackRules.PairGuid, FavoredClassHostContract.MergeIds(
                ToxicantStackRules.ToxicantGuid, ToxicantStackRules.GunChemistGuid), "Toxicant / Gun Chemist");
            Assertions.Equal(ToxicantStackRules.PairGuid, FavoredClassHostContract.MergeIds(
                ToxicantStackRules.GunChemistGuid, ToxicantStackRules.ToxicantGuid), "XOR cannot show the member order");
            Assertions.Equal("ToxicantArchetypeKMG_GunChemist_Archetype", ToxicantStackRules.PairName, "internal name");
            var rows = JObject.Parse(File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "blueprints", "blueprints.json")))
                ["entries"].Children<JObject>().ToArray();
            JObject own = rows.Single(row => (string)row["guid"] == ToxicantStackRules.PairGuid);
            Assertions.True((string)own["symbol"] == ToxicantStackRules.PairSymbol && (string)own["status"] == "active" &&
                (string)own["plannedType"] == "BlueprintArchetype", "manifest identity");
            Assertions.Equal(ToxicantStackRules.GunChemistGuid, (string)rows.Single(row =>
                (string)row["symbol"] == "KMG.GunChemist.Archetype")["guid"], "standalone identity");
            Assertions.False(ToxicantStackRules.Description.Contains("brew mutagens"), "the pair has no mutagen");
        }

        private static StackMember Toxicant()
        {
            return new StackMember { Id = ToxicantStackRules.ToxicantGuid, Name = ToxicantStackRules.ToxicantName,
                ParentId = ToxicantStackRules.AlchemistGuid, Standalone = true, Listed = 1, Index = 3,
                Removals = ToxicantLoses, Additions = ToxicantGains,
                Grants = ToxicantStackRules.ToxicantGrants() };
        }

        private static StackMember Chemist()
        {
            return new StackMember { Id = ToxicantStackRules.GunChemistGuid, Name = ToxicantStackRules.GunChemistName,
                ParentId = ToxicantStackRules.AlchemistGuid, Standalone = true, Listed = 1, Index = 7,
                Removals = ChemistLoses.Reverse().ToArray(),
                Additions = new[] { "1:proficiency", "1:ordnance", "6:repeat" }, Grants = new[] { "1:ordnance", "6:repeat" } };
        }

        private static string Offer(Action<StackMember, StackMember> change, string[] classRows = null)
        {
            StackMember first = Toxicant(), second = Chemist();
            change(first, second);
            return ToxicantStackRules.OfferProblem(first, second, classRows ??
                ToxicantLoses.Concat(ChemistLoses).Concat(new[] { "2:unrelated" }).ToArray());
        }

        internal static void OnlyTheReviewedTradeIsOffered()
        {
            Assertions.Equal(15, ToxicantStackRules.GunChemistTrade().Length, "Throw Anything, ten Bombs, three resistance, immunity");
            Assertions.Equal(null, Offer((toxicant, chemist) => { }), "the real pair, in any entry order");
            string bomb = "1:" + Bomb, resistance = "5:" + Resistance;
            Assertions.Equal("shared-removal=" + resistance, Offer((toxicant, chemist) =>
                toxicant.Removals = toxicant.Removals.Concat(new[] { resistance }).ToArray()), "shared poison resistance");
            Assertions.Equal("shared-removal=" + bomb, Offer((toxicant, chemist) =>
                toxicant.Removals = new[] { bomb }.Concat(toxicant.Removals).ToArray()), "shared bomb in a repeated level row");
            Assertions.Equal("ToxicantArchetype-trade", Offer((toxicant, chemist) =>
                toxicant.Removals = toxicant.Removals.Take(1).ToArray()), "missing trade");
            Assertions.Equal("ToxicantArchetype-trade", Offer((toxicant, chemist) =>
                toxicant.Removals = toxicant.Removals.Concat(toxicant.Removals.Take(1)).ToArray()), "duplicated trade");
            Assertions.Equal("KMG_GunChemist_Archetype-trade", Offer((toxicant, chemist) =>
                chemist.Removals = chemist.Removals.Concat(new[] { "20:unknown" }).ToArray()), "unrecognized trade");
            Assertions.Equal("ToxicantArchetype-rows=0", Offer((toxicant, chemist) => toxicant.Listed = 0), "row missing");
            Assertions.Equal("KMG_GunChemist_Archetype-rows=2", Offer((toxicant, chemist) => chemist.Listed = 2), "row repeated");
            Assertions.Equal("member-order", Offer((toxicant, chemist) => toxicant.Index = 8), "reversed neighbours");
            Assertions.Equal("ToxicantArchetype-grants", Offer((toxicant, chemist) => toxicant.Additions = new string[0]), "no grants");
            Assertions.Equal("ToxicantArchetype-grants", Offer((toxicant, chemist) =>
                toxicant.Additions = ToxicantGains.Where(row => row != "9:" + Improvement).ToArray()), "one improvement missing");
            Assertions.Equal(null, Offer((toxicant, chemist) =>
                toxicant.Additions = ToxicantGains.Concat(new[] { "4:extra" }).ToArray()), "an extra grant is not a conflict");
            Assertions.Equal("ToxicantArchetype-grants", Offer((toxicant, chemist) =>
                toxicant.Additions = ToxicantGains.Concat(new[] { "3:" + Improvement }).ToArray()), "a repeated grant");
            Assertions.Equal("ToxicantArchetype-grants", Offer((toxicant, chemist) =>
                toxicant.Additions = ToxicantGains.Concat(new[] { "2:cee8f65448ce71c4b8b8ca13751dd8ea" }).ToArray()), "mutagen handed back");
            Assertions.Equal("KMG_GunChemist_Archetype-grants", Offer((toxicant, chemist) => chemist.Additions = new string[0]), "no ordnance");
            Assertions.Equal("KMG_GunChemist_Archetype-grants", Offer((toxicant, chemist) =>
                chemist.Additions = chemist.Additions.Concat(new[] { "4:" + Bomb }).ToArray()), "a bomb handed back");
            Assertions.Equal("class-progression-differs=" + ToxicantLoses[0], Offer((toxicant, chemist) => { },
                ToxicantLoses.Concat(ToxicantLoses.Take(1)).Concat(ChemistLoses).ToArray()), "a second mutagen would stay");
            Assertions.Equal("class-progression-differs=" + ToxicantLoses[0], Offer((toxicant, chemist) => { },
                ToxicantLoses.Skip(1).Concat(ChemistLoses).Concat(new[] { "2:cee8f65448ce71c4b8b8ca13751dd8ea" }).ToArray()),
                "mutagen moved to another level, where the removal finds nothing");
            Assertions.Equal("ToxicantArchetype-unsupported=spellbook", Offer((toxicant, chemist) =>
                toxicant.Unsupported = new[] { "spellbook" }), "metadata");

            string id = ToxicantStackRules.ToxicantGuid, name = ToxicantStackRules.ToxicantName;
            Assertions.Equal(null, ToxicantStackRules.IdentityProblem(Toxicant(), id, name), "identity");
            Assertions.Equal("ToxicantArchetype-missing", ToxicantStackRules.IdentityProblem(null, id, name), "absent");
            Assertions.Equal("ToxicantArchetype-identity", ToxicantStackRules.IdentityProblem(Chemist(), id, name), "another archetype");
            StackMember parent = Toxicant(), nested = Toxicant();
            parent.ParentId = "other";
            nested.Standalone = false;
            Assertions.Equal("ToxicantArchetype-parent", ToxicantStackRules.IdentityProblem(parent, id, name), "wrong class");
            Assertions.Equal("ToxicantArchetype-not-standalone", ToxicantStackRules.IdentityProblem(nested, id, name), "a combination");
        }

        /// <summary>A host that stopped halfway, and one that is still pending.</summary>
        internal static void AnUnfinishedHostIsNotTrusted()
        {
            string[] singles = { "a", "b", "c" };
            var made = new List<string> { "ab" };
            Func<string, string, bool> accepts = (left, right) => left + right != "bc", combined = (left, right) => made.Contains(left + right);
            Assertions.False(ToxicantStackRules.HostFinished(singles, accepts, combined), "stopped after its first combination");
            made.Add("ac");
            Assertions.True(ToxicantStackRules.HostFinished(singles, accepts, combined), "a refused pair is not missing");
            Assertions.False(ToxicantStackRules.HostFinished(singles, (left, right) => true, combined), "the last pair is missing");
            Assertions.True(ToxicantStackRules.KeepWaiting(false, 0) && ToxicantStackRules.KeepWaiting(false, LiveProvider.StartUpdates +
                FavoredClassHostWait.LibraryUpdates), "pending, for as long as the coordinator itself may wait");
            Assertions.False(ToxicantStackRules.KeepWaiting(true, 0), "ready at once");
            Assertions.False(ToxicantStackRules.KeepWaiting(false, ToxicantStackRules.MaximumPendingUpdates), "a coordinator that never finishes");
        }

        internal static void ExistingClaimsAreNeverOverwritten()
        {
            Action<StackClaims, bool, StackPlan, string> expect = (claims, offer, plan, reason) =>
            {
                string actual;
                Assertions.Equal(plan, ToxicantStackRules.Plan(claims, offer, out actual), "plan for " + (reason ?? plan.ToString()));
                Assertions.Equal(reason, actual, "reason");
            };
            Func<StackClaims> complete = () => new StackClaims { IdentityOccupied = true, IdentityEquivalent = true,
                LookupOccupied = true, LookupSame = true, OwnRows = 1 };
            expect(new StackClaims(), true, StackPlan.Create, null);
            expect(new StackClaims(), false, StackPlan.Create, null);
            expect(complete(), true, StackPlan.Reuse, null);
            expect(new StackClaims { IdentityOccupied = true, IdentityEquivalent = true }, false, StackPlan.Reuse, null);
            expect(new StackClaims { IdentityOccupied = true }, true, StackPlan.Conflict, "identity-occupied");
            expect(new StackClaims { LookupOccupied = true }, true, StackPlan.Conflict, "host-lookup-occupied");
            expect(new StackClaims { RivalClaims = 1 }, false, StackPlan.Conflict, "rival-claim");
            expect(new StackClaims { RivalRows = 1 }, true, StackPlan.Conflict, "selector-conflict");
            foreach (int rows in new[] { 0, 2 })
            {
                StackClaims partial = complete();
                partial.OwnRows = rows;
                expect(partial, true, StackPlan.Conflict, "stale-entry");
            }
            StackClaims unmapped = complete();
            unmapped.LookupOccupied = unmapped.LookupSame = false;
            expect(unmapped, true, StackPlan.Conflict, "stale-entry");
            expect(complete(), false, StackPlan.Conflict, "stale-entry");
        }

        internal static void PositionFollowsTheHostsWalk()
        {
            // Four singles (Toxicant 2, Gun Chemist 3), then two combinations and an unrelated last row.
            int[] key = { 2, 3 };
            var rows = new List<int[]> { null, null, null, null, new[] { 0, 2 }, new[] { 1, 2 }, null };
            Assertions.Equal(6, ToxicantStackRules.InsertAt(rows, key), "after the last earlier combination, before the unrelated row");
            rows.Insert(6, new[] { 2, 3, 4 });
            Assertions.Equal(6, ToxicantStackRules.InsertAt(rows, key), "a shorter tuple comes first");
            rows[6] = new[] { 3, 4 };
            Assertions.Equal(6, ToxicantStackRules.InsertAt(rows, key), "before a later member");
            rows[6] = new[] { 2, 1 };
            Assertions.Equal(7, ToxicantStackRules.InsertAt(rows, key), "after an earlier second member");
            Assertions.Equal(2, ToxicantStackRules.InsertAt(new int[][] { null, null }, key), "no combination");
        }

        /// <summary>
        /// The journal's own undo order on stand-in lists. The production adapter's faults run natively, in
        /// gun-chemist-stack-publication.
        /// </summary>
        internal static void EveryWriteRollsBack()
        {
            for (int fault = 0; fault <= 8; fault++)
            {
                var text = new Dictionary<string, string> { { "foreign", "text" } };
                var library = new Dictionary<string, string> { { "foreign", "row" } };
                var lookup = new Dictionary<string, string> { { "foreign", "row" } };
                string[] original = { "Toxicant", "Gun Chemist", "foreign pair" }, selector = original;
                int step = 0;
                Action point = () => { if (step++ == fault) throw new InvalidOperationException("fault " + fault); };
                bool failed = false;
                try
                {
                    RegistrationJournal.Run(() => library.Remove("pair"), changes =>
                    {
                        point();
                        changes.OnRollback(() => text.Remove("pair"));
                        text.Add("pair", "name");
                        point();
                        point();
                        library.Add("pair", "row");
                        point();
                        point();
                        changes.OnRollback(() => lookup.Remove("pair"));
                        lookup.Add("pair", "row");
                        point();
                        point();
                        changes.Assign(selector, value => selector = value, selector.Concat(new[] { "pair" }).ToArray());
                        point();
                    });
                }
                catch (InvalidOperationException exception)
                {
                    failed = true;
                    Assertions.Equal("fault " + fault, exception.Message, "the original failure is reported");
                }
                int expected = failed ? 1 : 2;
                Assertions.Equal(fault < 8, failed, "every fault point was reached");
                Assertions.True(text.Count == expected && library.Count == expected && lookup.Count == expected &&
                    ReferenceEquals(selector, original) == failed, "state after fault " + fault);
            }
        }

        internal static void AMissingPairNamesItsProvider()
        {
            FavoredClassDependencyReport report = FavoredClassDependencyPolicy.Classify(new[] { ToxicantStackRules.PairGuid },
                FavoredClassIntegrationAvailability.HostAbsent, new string[0]);
            Assertions.True(report.Relevant && report.Host == 1 && report.Unknown == 0, "attributed to Favored Class");
            Assertions.True(FavoredClassDependencyPolicy.Compose(report).Contains("Do not overwrite it."), "the save is kept");
        }
    }
}
