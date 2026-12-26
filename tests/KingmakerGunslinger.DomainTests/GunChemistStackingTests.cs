using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingmakerGunslinger.FavoredClass;
using KingmakerGunslinger.GunChemist;
using Newtonsoft.Json.Linq;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>The Toxicant / Gun Chemist pair: identity, eligibility, claims, position and rollback.</summary>
    internal static class GunChemistStackingTests
    {
        private const string Grenadier = "6af888a7800b3e949a40f558ff204aae", Vivisectionist = "68cbcd9fbf1fb1d489562f829bb97e38";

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
                Removals = ToxicantStackRules.ToxicantTrade() };
        }

        private static StackMember Chemist()
        {
            return new StackMember { Id = ToxicantStackRules.GunChemistGuid, Name = ToxicantStackRules.GunChemistName,
                ParentId = ToxicantStackRules.AlchemistGuid, Standalone = true, Listed = 1, Index = 7,
                Removals = ToxicantStackRules.GunChemistTrade().Reverse().ToArray() };
        }

        private static string Offer(Action<StackMember, StackMember> change)
        {
            StackMember first = Toxicant(), second = Chemist();
            change(first, second);
            return ToxicantStackRules.OfferProblem(first, second);
        }

        internal static void OnlyTheReviewedTradeIsOffered()
        {
            Assertions.Equal(15, ToxicantStackRules.GunChemistTrade().Length, "Throw Anything, ten Bombs, three resistance, immunity");
            Assertions.Equal(null, Offer((toxicant, chemist) => { }), "the real pair, in any entry order");
            string bomb = ChemistRow("1:", 1), resistance = ChemistRow("5:", 1);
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

        private static string ChemistRow(string prefix, int skip)
        {
            string[] rows = ToxicantStackRules.GunChemistTrade().Where(row => row.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
            return rows[Math.Min(skip, rows.Length - 1)];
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
            expect(new StackClaims { RivalNames = 1 }, false, StackPlan.Conflict, "name-occupied");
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

        /// <summary>The journal and undo order the adapter relies on, with a failure before and after every write.</summary>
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
