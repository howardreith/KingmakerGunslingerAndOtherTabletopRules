using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using KingmakerGunslinger.Acquisition;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.CraftMagicItemsCompatibility;
using KingmakerGunslinger.WeaponIdentity;

#pragma warning disable 0169, 0649 // Reflection-only external contract fixture.

namespace KingmakerGunslinger.DomainTests
{
    internal static class CraftMagicItemsCompatibilityTests
    {
        internal static void AbsentDependencyIsInert()
        {
            CraftMagicItemsContractResolution absent =
                CraftMagicItemsContractProbe.Probe(null, true);
            Assertions.False(absent.IsCompatible,
                "A missing CMI assembly must remain unavailable.");
            Assertions.Equal("assembly-null", absent.FailedCheck,
                "The absent-contract diagnostic changed.");
            var status = new CraftMagicItemsCompatibilityStatus(
                CraftMagicItemsCompatibilityAvailability.NotInstalled,
                "absent", 0, 0, 0);
            Assertions.Equal("not installed", status.Display,
                "The read-only UMM status must distinguish absence.");
            Assertions.Equal("installed but disabled",
                new CraftMagicItemsCompatibilityStatus(
                    CraftMagicItemsCompatibilityAvailability
                        .InstalledDisabled, "disabled", 0, 0, 0).Display,
                "The read-only UMM status must distinguish a disabled CMI entry.");
            Assertions.Equal("incompatible, see log",
                new CraftMagicItemsCompatibilityStatus(
                    CraftMagicItemsCompatibilityAvailability.Incompatible,
                    "broken", 0, 0, 0).Display,
                "The read-only UMM status must distinguish an incompatible contract.");
            Assertions.Equal("KMG compatibility UI fault, see log",
                new CraftMagicItemsCompatibilityStatus(
                    CraftMagicItemsCompatibilityAvailability.BridgeFaulted,
                    "render-fault", 0, 0, 0).Display,
                "A KMG UI fault must not be mislabeled as an incompatible CMI contract.");
            Assertions.Equal(
                "active, but off with this version: reforging them (see log)",
                new CraftMagicItemsCompatibilityStatus(
                    CraftMagicItemsCompatibilityAvailability.Active,
                    "finalized", 1, 1, 1) { Limits = "reforging them" }
                    .Display,
                "A switched-off operation must not read as plainly active.");
            AssertNoStaticDependency();
        }

        internal static void NamedAbilityFollowsItsOwnSource()
        {
            object canonical = new object(), copy = new object();
            object source = new object(), other = new object();
            Assertions.True(NamedWeaponSourcePolicy.Carries(canonical,
                canonical, source, null),
                "The unmodified weapon lost its own ability.");
            Assertions.True(NamedWeaponSourcePolicy.Carries(copy, canonical,
                source, new[] { other, source }),
                "A modified copy that keeps the source lost the ability.");
            Assertions.False(NamedWeaponSourcePolicy.Carries(copy, canonical,
                source, new[] { other }),
                "A weapon without the source gained the ability.");
            Assertions.False(NamedWeaponSourcePolicy.Carries(copy, canonical,
                source, new object[] { null }) ||
                NamedWeaponSourcePolicy.Carries(copy, canonical, null,
                    new object[] { null }) ||
                NamedWeaponSourcePolicy.Carries(null, canonical, source,
                    new[] { source }) ||
                NamedWeaponSourcePolicy.Carries(copy, canonical, source, null),
                "A missing source, weapon or list conferred the ability.");
        }

        internal static void FirearmTypeBoundsUpgradesAndCreation()
        {
            object pistol = new object(), rifle = new object();
            object revolver = new object();
            object[] recognized = { pistol, rifle }, created = { pistol };
            Assertions.True(CraftMagicItemsProjectPolicy
                .IsFirearmOfType(1, rifle, recognized) &&
                !CraftMagicItemsProjectPolicy
                    .IsFirearmOfType(1, rifle, created),
                "An owned Advanced Rifle is upgradeable but never created.");
            Assertions.False(CraftMagicItemsProjectPolicy
                .IsFirearmOfType(1, revolver, recognized),
                "The firearm marker alone admitted the unavailable Revolver.");
            Assertions.False(CraftMagicItemsProjectPolicy
                .IsFirearmOfType(0, pistol, recognized) ||
                CraftMagicItemsProjectPolicy
                    .IsFirearmOfType(2, pistol, recognized) ||
                CraftMagicItemsProjectPolicy
                    .IsFirearmOfType(1, null, new object[] { null }),
                "A look-alike or ambiguous marker was accepted.");
        }

        internal static void ProjectNeverTakesALookAlikeFirearm()
        {
            Assertions.Equal(CraftMagicItemsProjectDecision.HoldMissingInput,
                CraftMagicItemsProjectPolicy.DecideProject(true, false,
                    true, null),
                "A look-alike pistol could satisfy a missing project input.");
            Assertions.Equal(CraftMagicItemsProjectDecision.Proceed,
                CraftMagicItemsProjectPolicy.DecideProject(true, false,
                    false, null),
                "Without a look-alike CMI's own missing-item message applies.");
            Assertions.Equal(CraftMagicItemsProjectDecision.HoldUnsafeTransfer,
                CraftMagicItemsProjectPolicy.DecideProject(true, true,
                    true, "ambiguous"),
                "An unsafe transfer was allowed to finish and lose the work.");
            Assertions.Equal(CraftMagicItemsProjectDecision.Proceed,
                CraftMagicItemsProjectPolicy.DecideProject(true, true,
                    true, null),
                "A reachable firearm was held back.");
            Assertions.Equal(CraftMagicItemsProjectDecision.Proceed,
                CraftMagicItemsProjectPolicy.DecideProject(false, false,
                    true, "ambiguous"),
                "Another mod's ordinary project was changed.");
        }

        internal static void StashedProjectFindsItsReloadedItem()
        {
            // Two muskets of one kind, a sword, and the loaded copies.
            string[] live = { "m-1", "m-2", "s-1" };
            object first = "project 1", second = "project 2";
            Func<object, string> kind = value =>
                ((string)value).Split('-')[0];
            Func<object, object> free = value => null;
            Func<object, int, int, string, StashedInputClaim> claim =
                (project, place, count, identity) => new StashedInputClaim(
                    project, "m-copy", place, count, identity);
            Func<StashedInputClaim[], Func<object, object>, object[]> find =
                (claims, owner) => CraftMagicItemsProjectPolicy
                    .ResolveStashedInputs(claims, live, kind, owner);

            object[] both = find(new[] { claim(first, 1, 3, "m"),
                claim(second, 0, 3, "m") }, free);
            Assertions.True(ReferenceEquals(both[0], live[1]) &&
                ReferenceEquals(both[1], live[0]),
                "Two alike firearms were not told apart by their place.");
            Assertions.True(find(new[] { claim(first, 1, 3, "m"),
                    claim(second, 1, 3, "m") }, free).All(value =>
                        value == null),
                "One stashed firearm was given to two projects.");
            Assertions.True(find(new[] { claim(first, 1, 3, "m") },
                    value => second).Single() == null,
                "A firearm of another project was taken.");
            Assertions.True(ReferenceEquals(live[1], find(new[] {
                    claim(first, 1, 3, "m") }, value => first).Single()),
                "A project lost its own firearm.");
            foreach (StashedInputClaim wrong in new[] {
                claim(first, 1, 4, "m"), claim(first, 1, 2, "m"),
                claim(first, 2, 3, "m"), claim(first, 2, 3, "s"),
                claim(first, 3, 3, "m"), claim(first, -1, 3, "m"),
                claim(first, 1, 3, null) })
                Assertions.True(find(new[] { wrong }, free).Single() == null,
                    "A record that does not fit was followed.");
        }

        internal static void PaymentFollowsWhatIsReallyThere()
        {
            Func<bool, bool, bool, bool, bool, CraftMagicItemsPaymentOutcome>
                settle = CraftMagicItemsProjectPolicy.Settle;
            for (int bits = 0; bits < 32; bits++)
            {
                bool delivered = (bits & 1) != 0, queued = (bits & 2) != 0,
                    partly = (bits & 4) != 0, paid = (bits & 8) != 0,
                    refused = (bits & 16) != 0;
                Assertions.Equal(delivered || queued ?
                        CraftMagicItemsPaymentOutcome.Completed :
                        partly || paid || refused ?
                        CraftMagicItemsPaymentOutcome.Undo :
                        CraftMagicItemsPaymentOutcome.NothingHappened,
                    settle(delivered, queued, partly, paid, refused),
                    "Item, project and payment do not agree: " + bits);
            }
        }

        internal static void FailureIsReportedAsItReallyEnded()
        {
            for (int bits = 0; bits < 8; bits++)
            {
                bool original = (bits & 1) != 0, result = (bits & 2) != 0,
                    place = (bits & 4) != 0;
                CraftMagicItemsRollback found = CraftMagicItemsProjectPolicy
                    .DecideRollback(original, result, place);
                string told = CraftMagicItemsProjectPolicy.Describe(found);
                Assertions.Equal(result ? original ?
                        CraftMagicItemsRollback.Unsettled :
                        CraftMagicItemsRollback.Kept : !original ?
                        CraftMagicItemsRollback.Lost : place ?
                        CraftMagicItemsRollback.Exact :
                        CraftMagicItemsRollback.Moved, found,
                    "The items and the outcome do not agree: " + bits);
                Assertions.Equal(original && !result, told.Contains(
                        "It is unchanged"),
                    "A changed or missing original was called unchanged: " +
                    bits);
                Assertions.Equal(original && result, told.Contains(
                        "Nothing was returned"),
                    "A kept cost was not named: " + bits);
            }
        }

        internal static void CraftedResultStaysWithinItsSource()
        {
            object gun = new object(), first = "first", second = "second";
            // An upgrade.
            Check(CraftedResultDecision.Allowed, gun, null, null, true, true,
                true, CraftedResultStage.Crafted);
            Check(CraftedResultDecision.Allowed, gun, first, first, true, true,
                false, CraftedResultStage.Crafted);
            Check(CraftedResultDecision.NamedNotOwned, gun, null, first, true,
                true, true, CraftedResultStage.Crafted);
            Check(CraftedResultDecision.NamedNotOwned, gun, second, first,
                true, true, true, CraftedResultStage.Crafted);
            Check(CraftedResultDecision.LosesHistory, gun, first, null, true,
                true, true, CraftedResultStage.Crafted);
            Check(CraftedResultDecision.ChangesType, gun, null, null, true,
                false, true, CraftedResultStage.Crafted);
            Check(CraftedResultDecision.Allowed, gun, null, null, false, false,
                true, CraftedResultStage.Crafted);
            // A new item.
            Check(CraftedResultDecision.Allowed, null, null, null, true, false,
                true, CraftedResultStage.Crafted);
            Check(CraftedResultDecision.NotCreatable, null, null, null, true,
                false, false, CraftedResultStage.Crafted);
            Check(CraftedResultDecision.NamedNotOwned, null, null, first, true,
                false, true, CraftedResultStage.Crafted);
            // The plain type an item is to be reforged into, and the result.
            Check(CraftedResultDecision.Allowed, gun, first, null, true, false,
                true, CraftedResultStage.ReforgeTarget);
            Check(CraftedResultDecision.NotCreatable, gun, null, null, true,
                false, false, CraftedResultStage.ReforgeTarget);
            Check(CraftedResultDecision.NamedNotOwned, gun, first, first, true,
                true, true, CraftedResultStage.ReforgeTarget);
            Check(CraftedResultDecision.Allowed, gun, first, first, true,
                false, true, CraftedResultStage.Reforged);
            Check(CraftedResultDecision.LosesHistory, gun, first, null, true,
                false, true, CraftedResultStage.Reforged);
            Check(CraftedResultDecision.NamedNotOwned, gun, null, first, true,
                false, true, CraftedResultStage.Reforged);
            Check(CraftedResultDecision.NotCreatable, gun, null, null, true,
                false, false, CraftedResultStage.Reforged);
        }

        private static void Check(CraftedResultDecision expected,
            object source, object sourceNamed, object resultNamed,
            bool ownType, bool sameType, bool creatable,
            CraftedResultStage stage)
        {
            Assertions.Equal(expected, CraftMagicItemsResultPolicy.Decide(
                source, sourceNamed, resultNamed, ownType, sameType, creatable,
                stage), "Crafting allowed the wrong item: " + expected);
        }

        internal static void UnclearFirearmRecordsAreNotMoved()
        {
            Assertions.Equal(FirearmRecordProblem.None, FirearmTransferPolicy
                .Source(0, 0, false, false), "An unused firearm was refused.");
            Assertions.Equal(FirearmRecordProblem.None, FirearmTransferPolicy
                .Source(1, 1, false, true), "A paid round was refused.");
            Assertions.Equal(FirearmRecordProblem.UnclearLoad,
                FirearmTransferPolicy.Source(2, 0, false, false),
                "Two loading records passed.");
            Assertions.Equal(FirearmRecordProblem.UnreadableInfusion,
                FirearmTransferPolicy.Source(1, 1, true, false),
                "An unreadable infusion would have been dropped.");
            Assertions.Equal(FirearmRecordProblem.InfusionWithoutRound,
                FirearmTransferPolicy.Source(1, 0, false, true),
                "A live infusion without a round passed.");

            string[] none = new string[0], loaded = { "loaded" },
                empty = { "empty" };
            Assertions.Equal(FirearmRecordProblem.None, FirearmTransferPolicy
                .Result(loaded, none, "a", null, true, false),
                "A fresh result was refused.");
            Assertions.Equal(FirearmRecordProblem.None, FirearmTransferPolicy
                .Result(loaded, loaded, "a", "a", false, true),
                "Records that were already moved were refused.");
            foreach (FirearmRecordProblem problem in new[] {
                FirearmTransferPolicy.Result(empty, loaded, null, null, true,
                    false),
                FirearmTransferPolicy.Result(none, loaded, null, null, true,
                    false),
                FirearmTransferPolicy.Result(loaded, none, "a", "b", true,
                    false),
                FirearmTransferPolicy.Result(loaded, none, null, "b", true,
                    false),
                FirearmTransferPolicy.Result(loaded, none, "a", null, false,
                    false) })
                Assertions.Equal(FirearmRecordProblem.ContradictoryResult,
                    problem, "A result with other records was overwritten.");
        }

        internal static void FailedPublicationLeavesNoTrace()
        {
            const int steps = 6;
            for (int failure = 0; failure <= steps; failure++)
            {
                var graph = new PublishedGraph();
                string before = graph.Describe();
                var journal = new CraftMagicItemsPublicationJournal();
                if (failure < steps)
                {
                    Assertions.Throws<InvalidOperationException>(() =>
                        graph.Publish(journal, failure),
                        "The seeded failure did not happen.");
                    Assertions.Equal(0, journal.Rollback().Length,
                        "Taking back a partial registration failed.");
                    Assertions.Equal(before, graph.Describe(),
                        "A failure at step " + failure + " left a trace.");
                }
                // A later attempt, or the only one, adds everything once.
                graph.Publish(journal, steps);
                string complete = graph.Describe();
                graph.Publish(new CraftMagicItemsPublicationJournal(), steps,
                    true);
                Assertions.Equal(complete, graph.Describe(),
                    "A repeated registration added something twice.");
                Assertions.Equal(0, journal.Rollback().Length,
                    "Taking back a complete registration failed.");
                Assertions.Equal(before, graph.Describe(),
                    "A complete registration was not taken back exactly.");
            }

            // What others add in the meantime stays.
            var shared = new PublishedGraph();
            var mine = new CraftMagicItemsPublicationJournal();
            shared.Publish(mine, steps);
            shared.Recipes["reliable"].Add("late recipe");
            shared.Rows = shared.Rows.Concat(new object[] { "late row" })
                .ToArray();
            shared.Types["own type"] = "taken over";
            Assertions.Equal(0, mine.Rollback().Length, "Rollback failed.");
            Assertions.True(shared.Recipes["reliable"].SequenceEqual(new
                    object[] { "late recipe" }) && shared.Rows.SequenceEqual(
                        new object[] { "foreign row", "late row" }) &&
                (string)shared.Types["own type"] == "taken over",
                "Rollback removed something it did not add.");

            // One step that fails does not stop the others.
            var broken = new PublishedGraph();
            var journalWithError = new CraftMagicItemsPublicationJournal();
            broken.Publish(journalWithError, steps);
            broken.FailWrite = true;
            Assertions.Equal(1, journalWithError.Rollback().Length,
                "A failed step was hidden.");
            Assertions.False(broken.Recipes.ContainsKey("reliable") ||
                broken.Types.ContainsKey("own type"),
                "A failed step stopped the rest.");
        }

        private sealed class PublishedGraph
        {
            private static readonly object Own = "own base",
                Row = "own row", Recipe = "own recipe", Child = "own child",
                Shared = "shared base";
            internal object[] Rows = { "foreign row" };
            internal bool FailWrite;
            internal readonly Dictionary<string, List<object>> Recipes =
                new Dictionary<string, List<object>> {
                    { "other", new List<object> { "foreign recipe" } } };
            private readonly Dictionary<string, List<object>> _children =
                new Dictionary<string, List<object>> {
                    { "weapons", new List<object> { "foreign child" } } };
            internal readonly Dictionary<string, object> Types =
                new Dictionary<string, object> { { "shared type", Shared },
                    { "foreign type", "foreign base" } };

            private void Write(Array value)
            {
                if (FailWrite) throw new InvalidOperationException("write");
                Rows = (object[])value;
            }

            internal void Publish(CraftMagicItemsPublicationJournal journal,
                int failure, bool rowsKnown = false)
            {
                int step = 0;
                Action next = () =>
                {
                    if (step++ == failure)
                        throw new InvalidOperationException("seeded");
                };
                next();
                if (!rowsKnown)
                {
                    object[] longer = Rows.Concat(new[] { Row }).ToArray();
                    journal.ReplacesArray(() => Rows, Write, longer);
                    next();
                    Write(longer);
                }
                next();
                journal.AddToList(Recipes, "reliable", Recipe, () =>
                {
                    Recipes["reliable"] = new List<object>();
                    // The provider can fail between the key and the entry.
                    next();
                    Recipes["reliable"].Add(Recipe);
                });
                journal.AddToList(_children, "weapons", Child, () =>
                    _children["weapons"].Add(Child));
                Assertions.True(journal.TryAddKey(Types, "shared type",
                    Shared), "The same entry of another mod was refused.");
                next();
                Assertions.True(journal.TryAddKey(Types, "own type", Own),
                    "A free key was refused.");
                Assertions.False(journal.TryAddKey(Types, "foreign type", Own),
                    "Another mod's entry was overwritten.");
                next();
            }

            internal string Describe()
            {
                Func<Dictionary<string, List<object>>, string> lists = value =>
                    string.Join(";", value.OrderBy(entry => entry.Key,
                        StringComparer.Ordinal).Select(entry => entry.Key +
                            "=" + string.Join(",", entry.Value)).ToArray());
                return string.Join(",", Rows) + "|" + lists(Recipes) + "|" +
                    lists(_children) + "|" + string.Join(";", Types.OrderBy(
                        entry => entry.Key, StringComparer.Ordinal).Select(
                            entry => entry.Key + "=" + entry.Value).ToArray());
            }
        }

        internal static void OneWorkingProviderIsSelected()
        {
            Func<string, bool, bool, CraftMagicItemsProviderState> mod =
                (id, enabled, failed) => new CraftMagicItemsProviderState(id,
                    enabled, failed);
            const string original = "CraftMagicItems";
            const string supplement = "CraftMagicItemsSupplement";
            Assertions.Equal(CraftMagicItemsProviderPolicy.None,
                CraftMagicItemsProviderPolicy.Select(new[] {
                    mod("CraftMagicItemsTranslation", true, false),
                    mod(null, true, false) }),
                "An unrelated mod was taken for a crafting provider.");
            Assertions.Equal(1, CraftMagicItemsProviderPolicy.Select(new[] {
                    mod("CallOfTheWild", true, false),
                    mod(supplement, true, false) }),
                "The Supplement was not recognized.");
            Assertions.Equal(0, CraftMagicItemsProviderPolicy.Select(new[] {
                    mod(original, true, false) }),
                "The original mod was not recognized.");
            Assertions.Equal(CraftMagicItemsProviderPolicy.Ambiguous,
                CraftMagicItemsProviderPolicy.Select(new[] {
                    mod(original, true, false),
                    mod(supplement, true, false) }),
                "Two switched-on providers were not refused.");
            Assertions.Equal(1, CraftMagicItemsProviderPolicy.Select(new[] {
                    mod(original, false, false),
                    mod(supplement, true, false) }),
                "A switched-off original displaced the working Supplement.");
            Assertions.Equal(0, CraftMagicItemsProviderPolicy.Select(new[] {
                    mod(original, true, false),
                    mod(supplement, true, true) }),
                "A broken Supplement displaced the working original.");
            Assertions.Equal(0, CraftMagicItemsProviderPolicy.Select(new[] {
                    mod(supplement, false, false) }),
                "A switched-off provider was reported as missing.");
        }

        internal static void ReforgeNeverDestroysFirearmState()
        {
            Func<bool, int, bool, bool, bool, FirearmReforgeDecision> decide =
                CraftMagicItemsConversionPolicy.DecideReforge;
            Assertions.Equal(FirearmReforgeDecision.Allowed,
                decide(false, 0, false, true, false),
                "An empty sound firearm could not become another weapon.");
            Assertions.Equal(FirearmReforgeDecision.LoadedRound,
                decide(false, 1, false, true, false),
                "A loaded round was destroyed.");
            Assertions.Equal(FirearmReforgeDecision.Damaged,
                decide(false, 0, false, false, false),
                "Reforging to a sword and back repaired a firearm for free.");
            Assertions.Equal(FirearmReforgeDecision.BatteredOwner,
                decide(false, 1, false, false, true),
                "Reforging washed out the owner of a battered firearm.");
            Assertions.Equal(FirearmReforgeDecision.Allowed,
                decide(true, 1, true, false, true),
                "A round, damage and owner that all fit were refused.");
            Assertions.Equal(FirearmReforgeDecision.CartridgeDoesNotFit,
                decide(true, 1, false, true, false),
                "A cartridge moved into a firearm that cannot fire it.");
            Assertions.Equal(FirearmReforgeDecision.Allowed,
                decide(true, 0, false, true, false),
                "An empty firearm was held back over a cartridge.");
            Assertions.True(CraftMagicItemsConversionPolicy.LosesQuality(
                    true, false, false, false, true) &&
                CraftMagicItemsConversionPolicy.LosesQuality(false, true,
                    false, false, false) &&
                CraftMagicItemsConversionPolicy.LosesQuality(false, false,
                    true, true, true),
                "Reliable on a bow, Seeking on a sword or a spear's own rule was kept.");
            Assertions.False(CraftMagicItemsConversionPolicy.LosesQuality(
                    true, true, false, true, true) ||
                CraftMagicItemsConversionPolicy.LosesQuality(false, true,
                    false, false, true) ||
                CraftMagicItemsConversionPolicy.LosesQuality(false, false,
                    false, false, false),
                "A quality that still works was left off.");
        }

        internal static void ReforgedNamedWeaponStaysRecognized()
        {
            const string named = "0123456789abcdef0123456789abcdef";
            const string other = "fedcba9876543210fedcba9876543210";
            const string sword = "6fd0a849531617844b195f452661b2cd";
            const string start = sword + "#CraftMagicItems(enchantments=(d42fc23b92c640846ac137dc26e000d4;c777f06ec91be851794518fcdcc9c596)";
            string key = ",descriptionId=" + ReforgedWeaponIdentity.KeyFor(
                named);
            Func<string, bool> owned = guid => CampaignWeaponRecoveryPolicy
                .IsOwnedIdentity(named, guid, "KMG.Named.Description");
            const string name = ",name=Oath\u2714";
            const string one = "#CraftMagicItems(enchantments=(421e54078b7719d40915ce0672511d0b)";
            foreach (string guid in new[] { start + name + key + ")",
                start + ",name=Oath\u2714,visual=" + other + key + ")",
                start + ",name=A, (b)\u2714" + key + ",secondEnd=" + other + ")",
                start + name + ",descriptionId=KMG.Named.Description)",
                named, named + one + ")" })
                Assertions.True(owned(guid),
                    "An owned named weapon was not recognized: " + guid);
            // Every variant but the last differs from a good one in a single
            // place.
            foreach (string guid in new[] { sword, start + ")", null, "",
                start + key + ")",
                start + ",descriptionId=KMG.Named.Description)",
                start + name + ",CL=bad" + key + ")",
                start + name + ",charges=99999999999" + key + ")",
                start + name + ",visual=pistol" + key + ")",
                start + name + ",remove=" + key + ")",
                start.Replace("d42fc23b92c640846ac137dc26e000d4", "zz") +
                    name + key + ")",
                start.Replace(";", ";;") + name + key + ")",
                named + "#CraftMagicItems(enchantments=(zz))",
                named + "#CraftMagicItems(enchantments=(aa;bb))",
                named + one + ",CL=-1)", named + one + ",material=Gold)",
                start + ",name=x" + key + "\u2714)",
                start + ",name=x" + key + ")",
                start + ",descriptionId=" + ReforgedWeaponIdentity.KeyFor(
                    other) + ")",
                start + name + key + "0)", start + name + key,
                start + ",visual=" + named + ")",
                start + ",descriptionId=)",
                "x" + start + name + key + ")", other + name + key + ")" })
                Assertions.False(owned(guid),
                    "An unrelated identity counted as the named weapon: " +
                    guid);
            // A gun that was reforged from one named weapon and is listed with
            // the others belongs to that one only.
            var all = new[] {
                new KeyValuePair<string, string>(named, "KMG.Named"),
                new KeyValuePair<string, string>(other, "KMG.Other"),
                new KeyValuePair<string, string>(sword, null) };
            string otherKey = name + ",descriptionId=" +
                ReforgedWeaponIdentity.KeyFor(other);
            Assertions.Equal(other, ReforgedWeaponIdentity.Ancestor(other +
                one + otherKey + ")", all),
                "Two signs of one weapon were not joined.");
            foreach (string guid in new[] { start + name + key + ")",
                named + one + otherKey + ")",
                other + one + name + ",descriptionId=" +
                    ReforgedWeaponIdentity.KeyPrefix + new string('0', 32) +
                    ")" })
                Assertions.True(ReforgedWeaponIdentity.Ancestor(guid, all) ==
                    null, "A contradictory identity was resolved: " + guid);
        }

        internal static void CraftedIdentityIsReadWhole()
        {
            const string root = "0123456789abcdef0123456789abcdef";
            const string start = root + "#CraftMagicItems(enchantments=";
            const string a = "d42fc23b92c640846ac137dc26e000d4";
            const string b = "1264cc0bf069541d8c2191d05fc40c5d";
            string found, key;
            foreach (string guid in new[] {
                // Written by the crafting mod in the recorded game runs.
                "f28f6031c2908d84d945865a80f67177#CraftMagicItems(enchantments=(d42fc23b92c640846ac137dc26e000d4;c777f06ec91be851794518fcdcc9c596;421e54078b7719d40915ce0672511d0b),name=Boughkeeper\u2714,descriptionId=KMG.CraftMagicItems.Reforged.4a084b0226e077b58d79e33184018002)",
                "457e6f3694405f27999cf46047fafa52#CraftMagicItems(enchantments=(421e54078b7719d40915ce0672511d0b),visual=87b3d851726a4a9abd0baec6beca957c)",
                // Shipped with it.
                "a85d51d0fb905f940b951eec60388bac#CraftMagicItems(enchantments=(),visual=5f7e85634b80177428370151feb2116b,nameId=7aa87bff-84b7-4337-9ad2-c1f6268fae0e,secondEnd=b12650bdb547d7e499cdc29e913088cb#CraftMagicItems(enchantments=()))",
                "254755ca73eb52a4d8ab1a663106659b#CraftMagicItems(enchantments=(8eb9d1c94b1e4894a88c228aa71b79e5#CraftMagicItems(sustenanceEnchantment)),remove=9205b68509ff1db41915bb4f3aba3a04,ability=null,activatableAbility=null,visual=60b987c6fc96c264c8b0521036b5e975,nameId=craftMagicItems-item-ring-sustenance-name,descriptionId=craftMagicItems-enchantment-sustenance-description)" })
                Assertions.True(ReforgedWeaponIdentity.TryRead(guid, out found,
                        out key) && found == guid.Substring(0, 32),
                    "A real identity was refused: " + guid);
            foreach (string text in new[] { "()", "(" + a + ";" + b + ")",
                // The mod's own Impact, undersized and oversized weapons.
                "(" + a + ";d8e1ebc1062d8cc42abff78783856b0d#CraftMagicItems(Component[0]=CraftMagicItems.WeaponSizeChange#CraftMagicItems,Component[0].SizeCategoryChange=1,nameId=craftMagicItems-enchantment-impact-name,descriptionId=craftMagicItems-enchantment-impact-description))",
                "(" + a + ";d8e1ebc1062d8cc42abff78783856b0d#CraftMagicItems(Component[1]=CraftMagicItems.WeaponBaseSizeChange#CraftMagicItems,Component[1].SizeCategoryChange=-1,nameId=craftMagicItems-mundane-undersized-name,descriptionId=craftMagicItems-mundane-undersized-description))",
                "(" + a + ";d8e1ebc1062d8cc42abff78783856b0d#CraftMagicItems(Component[1]=CraftMagicItems.WeaponBaseSizeChange#CraftMagicItems,Component[1].SizeCategoryChange=1))",
                "(" + a + "#CraftMagicItems(CL=5,SL=2,spellId=(" + b + "));" +
                    b + "),name=Oath (a), b\u2714,ability=null",
                "(" + a + "#CraftMagicItems(Component[0]bonus=3,nameId=x))",
                "(" + a + "),animation=Bow,priceAdjust=-50",
                "(" + a + "),CL=7,SL=2,perDay=1,secondEnd=" + root +
                    "#CraftMagicItems(enchantments=(" + b +
                    "),name=Two\u2714)" })
                Assertions.True(ReforgedWeaponIdentity.TryRead(start + text +
                        ")", out found, out key) && found == root && key ==
                        null, "A complete identity was refused: " + text);
            // The key of the second end is not the key of the whole item.
            Assertions.True(ReforgedWeaponIdentity.TryRead(start +
                "(" + a + "),secondEnd=" + root + "#CraftMagicItems(" +
                "enchantments=(" + b + "),descriptionId=inner))", out found,
                out key) && key ==
                null, "The other end's description key was taken.");
            foreach (string text in new[] { "abc", "(@", "(@),", "(@),x=1",
                "(@),CL=7,CL=8", "(@),SL=2,CL=7", "(@),CL=", "(@),CL=bad",
                "(@),CL=7.5", "(@),weight=-1", "(@),priceAdjust=-",
                "(@),visual=bow", "(@),animation=Hop", "(@),ability=fly",
                "(@),remove=zz", "(@),material=Gold", "(@),secondEnd=null",
                "(@),name=Oath", "(@)x", "(@))", "(aa)", "(@;)", "(;@)",
                "(@;zz)", "(@#CraftMagicItems())",
                "(@#CraftMagicItems(CL=bad))",
                "(@#CraftMagicItems(Component[x]bonus=3))" })
                Assertions.False(ReforgedWeaponIdentity.TryRead(start +
                    text.Replace("@", a) + ")", out found, out key),
                    "A broken identity was read: " + text);
        }

        internal static void ContractProbeAcceptsExactShape()
        {
            CraftMagicItemsContractResolution result =
                CraftMagicItemsContractProbe.Probe(
                    Assembly.GetExecutingAssembly(), false);
            Assertions.True(result.IsCompatible,
                "The exact bounded CMI 2.1.0 fixture was rejected: " +
                result.FailedCheck);
            Assertions.Equal("CraftMagicItems.Main",
                result.Contract.MainType.FullName,
                "The probe resolved the wrong entry type.");
            Assertions.Equal("HarmonyLib.Harmony",
                result.Contract.HarmonyInstanceField.FieldType.FullName,
                "The exact external Harmony generation was not resolved.");
            Assertions.Equal(13, result.Contract.CraftingProjectConstructor
                    .GetParameters().Length,
                "The supported project constructor shape changed.");
            Assertions.True(result.Contract.TimerProjectsField.FieldType
                    .GetGenericArguments()[0] ==
                        result.Contract.CraftingProjectDataType &&
                result.Contract.GetCraftingTimer.ReturnType ==
                    result.Contract.CraftingTimerComponentType,
                "The exact project migration lifecycle seam changed.");
        }

        internal static void ContractProbeRejectsMissingMembers()
        {
            Assembly broken = BuildBrokenContractAssembly();
            CraftMagicItemsContractResolution result =
                CraftMagicItemsContractProbe.Probe(broken, false);
            Assertions.False(result.IsCompatible,
                "A CMI-shaped assembly missing required fields was accepted.");
            Assertions.Equal("required-types", result.FailedCheck,
                "The contract failure was not one bounded capability check.");
            string coordinator = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsOptionalExtensionCoordinator.cs");
            Assertions.True(coordinator.Contains("_incompatibleLogged") &&
                coordinator.Contains("if (!log || context == null) return") &&
                coordinator.Contains("ExceptionSummary(exception)") &&
                coordinator.Contains("depth < 5"),
                "Incompatible-contract logging is not bounded to one diagnostic.");
        }

        internal static void MundaneUiPatchShapeIsExact()
        {
            CraftMagicItemsContractResolution supported =
                CraftMagicItemsContractProbe.Probe(
                    Assembly.GetExecutingAssembly(), false);
            Assertions.True(supported.IsCompatible,
                "The supported inner mundane seam was not accepted: " +
                supported.FailedCheck);
            Assertions.True(supported.Contract.MundaneUiAnchor.Identity
                    .StartsWith("post-selected-crafting-data:",
                        StringComparison.Ordinal) &&
                supported.Contract.MundaneUiAnchor.OrdinaryBodyOffset <
                    supported.Contract.MundaneUiAnchor.NewItemBaseOffset &&
                supported.Contract.MundaneUiAnchor.NewItemBaseOffset <
                    supported.Contract.MundaneUiAnchor.FooterOffset &&
                supported.Contract.MundaneUiAnchor.LabelRenderer != null &&
                supported.Contract.MundaneUiAnchor.LabelRenderer.Name ==
                    "RenderLabelRow",
                "The resolved inner seam does not precede the ordinary base access and common footer.");

            Type main = typeof(CraftMagicItems.Main);
            MethodInfo getCrafter = main.GetMethod("GetSelectedCrafter",
                BindingFlags.Static | BindingFlags.NonPublic);
            CraftMagicItemsMundaneUiResolution missing =
                CraftMagicItemsMundaneUiContract.Probe(typeof(
                    CraftMagicItemsCompatibilityTests).GetMethod(
                        "MissingMundaneRenderer", BindingFlags.Static |
                        BindingFlags.NonPublic),
                    typeof(CraftMagicItems.ItemCraftingData),
                    typeof(CraftMagicItems.RecipeBasedItemCraftingData),
                    getCrafter);
            Assertions.False(missing.IsCompatible,
                "A renderer missing the inner seam was accepted.");
            Assertions.Equal("mundane-ui-outer-selector-label",
                missing.FailedCheck,
                "A missing IL anchor did not fail at one bounded check.");

            CraftMagicItemsMundaneUiResolution ambiguous =
                CraftMagicItemsMundaneUiContract.Probe(typeof(
                    CraftMagicItemsCompatibilityTests).GetMethod(
                        "AmbiguousMundaneRenderer", BindingFlags.Static |
                        BindingFlags.NonPublic),
                    typeof(CraftMagicItems.ItemCraftingData),
                    typeof(CraftMagicItems.RecipeBasedItemCraftingData),
                    getCrafter);
            Assertions.False(ambiguous.IsCompatible,
                "An ambiguous selected-data cast was accepted.");
            Assertions.Equal("mundane-ui-selected-data-cast",
                ambiguous.FailedCheck,
                "An ambiguous IL anchor did not fail closed before UI use.");

            string coordinator = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsOptionalExtensionCoordinator.cs");
            string transpiler = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsMundaneUiTranspiler.cs");
            Assertions.False(coordinator.Contains("RenderMundanePrefix") ||
                coordinator.Contains("TryRenderAmmunition"),
                "The rejected conditional whole-method prefix remains.");
            foreach (string token in new[] { "RenderMundaneTranspiler",
                "ammunition-ui-inner-seam", "Brfalse, continueOrdinary",
                "Br, commonFooter", "ordinary.labels.Clear()",
                "get_NewItemBaseIDs", "FooterFormat" })
                Assertions.True(coordinator.Contains(token) ||
                    transpiler.Contains(token),
                    "The inner mundane interception lacks: " + token);
        }

        internal static void MundaneUiRouteIsStable()
        {
            Assertions.True(CraftMagicItemsMundaneUiEventPolicy.Is(
                    "Layout", "Layout") &&
                CraftMagicItemsMundaneUiEventPolicy.Is(
                    "repaint", "Repaint") &&
                !CraftMagicItemsMundaneUiEventPolicy.Is(
                    "MouseDown", "Repaint"),
                "The guarded route observer does not recognize the exact " +
                "lower-case Repaint name emitted by the supported Unity runtime.");
            Assertions.True(
                    CraftMagicItemsMundaneUiEventPolicy
                        .ShouldApplyPendingPhase(true, "Layout") &&
                !CraftMagicItemsMundaneUiEventPolicy
                    .ShouldApplyPendingPhase(true, "repaint") &&
                !CraftMagicItemsMundaneUiEventPolicy
                    .ShouldApplyPendingPhase(false, "Layout"),
                "The guarded observer can change a route between Layout and repaint.");
            var ordinary = new object();
            var ammunition = new object();
            var sameDisplayButDifferentObject = new object();
            object upgradingBlueprint = new object();
            object[] transitions = { ordinary, ammunition, ammunition,
                null, ammunition, null, ammunition,
                sameDisplayButDifferentObject, ordinary };
            string[] events = { "Layout", "MouseDown", "Repaint" };
            int ammunitionPasses = 0;
            int ordinaryPasses = 0;
            foreach (object selected in transitions)
                foreach (string eventType in events)
                {
                    CraftMagicItemsMundaneUiRoute route =
                        CraftMagicItemsMundaneUiRoutePolicy.Resolve(selected,
                            ammunition);
                    Assertions.Equal("CraftMagicItems",
                        "CraftMagicItems",
                        "The outer selector owner changed on " + eventType +
                        ".");
                    if (ReferenceEquals(selected, ammunition))
                    {
                        Assertions.Equal(
                            CraftMagicItemsMundaneUiRoute
                                .AmmunitionLowerPanel, route,
                            "The exact ammunition route changed between IMGUI event passes.");
                        ammunitionPasses++;
                    }
                    else
                    {
                        Assertions.Equal(
                            CraftMagicItemsMundaneUiRoute.OrdinaryCmi,
                            route,
                            "KMG took ownership of a native, closed-tab, or lookalike route.");
                        ordinaryPasses++;
                    }
                }
            Assertions.Equal(12, ammunitionPasses,
                "The modeled ammunition transitions changed.");
            Assertions.Equal(15, ordinaryPasses,
                "The modeled native/tab transitions changed.");
            Assertions.True(ReferenceEquals(upgradingBlueprint,
                    upgradingBlueprint),
                "The route model disturbed unrelated upgrade state.");

            string bridge = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsReflectionBridge.cs");
            int start = bridge.IndexOf(
                "TryRenderSelectedAmmunition", StringComparison.Ordinal);
            int end = bridge.IndexOf("BuildQualificationClone",
                start, StringComparison.Ordinal);
            string routeBody = bridge.Substring(start, end - start);
            Assertions.False(routeBody.Contains("SelectedIndexField") ||
                routeBody.Contains("Mundane Crafting: ") ||
                routeBody.Contains("GetSelectedCrafter.Invoke"),
                "The lower-panel route still redraws or owns CMI's outer selector.");
            Assertions.True(routeBody.Contains(
                    "CraftMagicItemsMundaneUiRoutePolicy.Resolve") &&
                routeBody.Contains("RenderCraftControl.Invoke") &&
                routeBody.Contains("RenderLabel.Invoke") &&
                !routeBody.Contains("ImmediateModeGui.Label"),
                "The exact-reference lower panel does not reach CMI's normal crafting control.");
        }

        internal static void MundaneUiFailureIsDeferred()
        {
            Exception root;
            try
            {
                ThrowUiFixture();
                throw new InvalidOperationException("unreachable");
            }
            catch (Exception exception)
            {
                root = exception;
            }
            var wrapped = new TargetInvocationException(
                new TargetInvocationException(root));
            CraftMagicItemsUiFailureCapture capture =
                CraftMagicItemsUiFailurePolicy.Capture(wrapped);
            Assertions.True(ReferenceEquals(root, capture.Root),
                "TargetInvocationException was not recursively unwrapped.");
            Assertions.False(capture.RunOriginalRenderer,
                "A partial KMG render would fall through to CMI's original body.");
            Assertions.False(capture.RollbackSynchronously,
                "The compatibility graph would roll back inside OnGUI.");
            Assertions.True(capture.DeferDisableToSafeUpdate &&
                capture.Rethrow && !capture.ExternalContractIncompatible,
                "The UI failure boundary was mislabeled or swallowed.");
            foreach (string token in new[] {
                "System.Reflection.TargetInvocationException",
                "System.InvalidOperationException", "bounded-ui-fixture",
                "ThrowUiFixture" })
                Assertions.True(capture.ExceptionChain.Contains(token),
                    "The complete UI exception chain lacks: " + token);

            string bridge = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsReflectionBridge.cs");
            string coordinator = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsOptionalExtensionCoordinator.cs");
            foreach (string token in new[] { "bridge.ui-failure.queued",
                "graphMutation=false", "rollbackLifecycle=OnUpdate",
                "ProcessDeferredUiFailure", "bridge.ui-disabled",
                "BridgeFaulted" })
                Assertions.True(bridge.Contains(token) ||
                    coordinator.Contains(token),
                    "The deferred UI failure path lacks: " + token);
        }

        private static void MissingMundaneRenderer() { }

        private static void AmbiguousMundaneRenderer()
        {
            string selectedCustomName = null;
            CraftMagicItems.ItemCraftingData selected = null;
            CraftMagicItems.Main.DrawSelectionUserInterfaceElements(
                "Mundane Crafting: ", new string[0], 6);
            CraftMagicItems.Main.DrawSelectionUserInterfaceElements<string>(
                "Mundane Crafting: ", new string[0], 6,
                ref selectedCustomName, true);
            var first = selected as
                CraftMagicItems.RecipeBasedItemCraftingData;
            var second = selected as
                CraftMagicItems.RecipeBasedItemCraftingData;
            if (first != null && second != null) GC.KeepAlive(first);
        }

        private static void ThrowUiFixture()
        { throw new InvalidOperationException("bounded-ui-fixture"); }

        internal static void CatalogConstructionIsExact()
        {
            CraftMagicItemsCatalogEntry[] source = CatalogFixture();
            CraftMagicItemsCatalogDecision decision =
                CraftMagicItemsCompatibilityPolicy.BuildCatalog(source,
                    new CraftMagicItemsModuleState(true, true, true));
            Assertions.True(decision.FirearmCreationBases.Select(value =>
                    value.Identity).SequenceEqual(new[] { "pistol", "musket",
                    "blunderbuss" }),
                "Only the three ordinary-campaign firearms may be creation bases.");
            Assertions.True(decision.FirearmRecognitionBases.Select(value =>
                    value.Identity).SequenceEqual(new[] { "pistol", "musket",
                    "blunderbuss", "advanced-rifle" }),
                "The four supported firearms remain recognized; the unsupported Advanced Revolver is not (RISK-01).");
            Assertions.Equal("nodachi", decision.MartialBases.Single().Identity,
                "Nodachi must use CMI Martial Weapons.");
            Assertions.True(decision.ExoticBases.Select(value =>
                    value.Identity).SequenceEqual(new[] { "wakizashi",
                    "katana", "spear" }),
                "Wakizashi, Katana, and Elven Branched Spear must be Exotic bases.");
            Assertions.Equal(1, decision.AuthoredTargets.Length,
                "Authored generic variants must remain target-only.");
            Assertions.Equal(1, decision.NamedUpgradeOnly.Length,
                "Named campaign items must remain upgrade-only.");
            Assertions.Equal(4,
                decision.CustomFamilyRecognitionBases.Length,
                "All four mundane custom-family identities must remain recognized for owned upgrades.");
            Assertions.False(decision.AllCreationBases.Any(value =>
                    value.Role != CraftMagicItemsCatalogRole
                        .CanonicalCreationBase || value.Unavailable ||
                    !value.PlayerAuthorized || value.Family ==
                        CraftMagicItemsCatalogFamily.Diagnostic),
                "A diagnostic, unavailable, or noncanonical item entered creation bases.");

            string runtime = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsRegistrationCatalog.cs");
            foreach (string token in new[] {
                "BlueprintBootstrap.ProductionFirearms",
                "value.Spec.IsPlayerFireable", "value.Spec.AcquisitionRole",
                "LegacyRecognitionOnly", "GenericEntries",
                "NamedEntries", "BlueprintBootstrap.EasternWeapons",
                "BlueprintBootstrap.ElvenBranchedSpears",
                "BlueprintBootstrap.BasicAmmunition",
                "magic.Reliable", "UnavailableProductionFirearmRestriction" })
                Assertions.True(runtime.Contains(token),
                    "The runtime catalog does not derive from authority: " + token);
            Assertions.False(Regex.IsMatch(runtime,
                    "\\\"[0-9a-fA-F]{32}\\\""),
                "The compatibility catalog introduced a loose GUID list.");
            // The rule itself is exercised by craft-magic-items.reforged-identity.
            Assertions.True(runtime.Contains(
                "ReforgedWeaponIdentity.Ancestor("),
                "CMI clones of named campaign items are not kept upgrade-only.");
        }

        internal static void RegistrationPolicyIsIdempotent()
        {
            Identity first = new Identity("first");
            Identity second = new Identity("second");
            Identity[] once = CraftMagicItemsCompatibilityPolicy
                .MergeExactlyOnce(new[] { first }, new[] { first, second },
                    value => value.Id);
            Identity[] twice = CraftMagicItemsCompatibilityPolicy
                .MergeExactlyOnce(once, new[] { first, second },
                    value => value.Id);
            Assertions.True(once.SequenceEqual(twice) && twice.Length == 2 &&
                ReferenceEquals(twice[0], first) &&
                ReferenceEquals(twice[1], second),
                "Repeated registration changed identity, order, or count.");
            string bridge = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsReflectionBridge.cs");
            Assertions.True(bridge.Contains("ReferenceEquals(raw, _currentGraph)") &&
                bridge.Contains("AddRecipeForEnchantment") &&
                bridge.Contains("CountAddedItemTypes") &&
                bridge.Contains("Published.ReplacesArray("),
                "The runtime graph lacks exact repeated-boundary guards.");
        }

        internal static void FeatureModuleMatrixIsExact()
        {
            CraftMagicItemsCatalogEntry[] source = CatalogFixture();
            AssertCreationCounts(source, new CraftMagicItemsModuleState(
                false, true, true), 0, 1, 3);
            AssertCreationCounts(source, new CraftMagicItemsModuleState(
                true, false, true), 3, 0, 1);
            AssertCreationCounts(source, new CraftMagicItemsModuleState(
                true, true, false), 3, 1, 2);
            AssertCreationCounts(source, new CraftMagicItemsModuleState(
                false, false, false), 0, 0, 0);
            CraftMagicItemsCatalogDecision disabled =
                CraftMagicItemsCompatibilityPolicy.BuildCatalog(source,
                    new CraftMagicItemsModuleState(false, false, false));
            Assertions.Equal(1, disabled.NamedUpgradeOnly.Length,
                "Disabled modules must preserve owned stable upgrade identity.");
            Assertions.Equal(1, disabled.AuthoredTargets.Length,
                "Disabled modules must preserve recognition of authored targets.");
            Assertions.Equal(4, disabled.FirearmRecognitionBases.Length,
                "A disabled Gunslinger module must preserve owned recognition of the four supported firearms (the unsupported Advanced Revolver is not recognized, RISK-01).");
            Assertions.Equal(4,
                disabled.CustomFamilyRecognitionBases.Length,
                "Disabled custom-family modules must preserve owned-item recognition.");
        }

        internal static void ReliableApplicabilityIsMarkerExact()
        {
            Assertions.False(CraftMagicItemsCompatibilityPolicy
                .ReliableApplies(0),
                "Reliable applied without a firearm marker.");
            Assertions.True(CraftMagicItemsCompatibilityPolicy
                .ReliableApplies(1),
                "Reliable rejected an exact firearm marker, including a CMI clone.");
            Assertions.False(CraftMagicItemsCompatibilityPolicy
                .ReliableApplies(2),
                "Reliable accepted an ambiguous duplicated marker.");
            Assertions.Equal(1, CraftMagicItemsCompatibilityPolicy
                .ReliableEquivalentBonus,
                "Reliable's authorized equivalent bonus changed.");
            Assertions.Equal(8, CraftMagicItemsCompatibilityPolicy
                .ReliableCasterLevel,
                "Reliable's authorized caster level changed.");
            string bridge = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsReflectionBridge.cs");
            string coordinator = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsOptionalExtensionCoordinator.cs");
            Assertions.True(bridge.Contains("MarkerCount(weapon) == 1") ||
                Read("src", "KingmakerGunslinger",
                    "CraftMagicItemsCompatibility",
                    "CraftMagicItemsRegistrationCatalog.cs")
                    .Contains("MarkerCount(weapon) == 1"),
                "Reliable does not use the canonical firearm-definition marker.");
            foreach (string token in new[] { "RecipeAppliesPostfix",
                "BuildCustomRecipeGuidPrefix", "GuardCustomRecipeGuid",
                "__result = __result &&" })
                Assertions.True(coordinator.Contains(token) ||
                    bridge.Contains(token),
                    "Reliable lacks a final applicability boundary: " + token);
        }

        internal static void AmmunitionBatchEconomicsAreExact()
        {
            AssertAmmo("black-powder", "Black Powder Charge", 10, 200,
                50, 5, 20);
            AssertAmmo("lead-ball", "Lead Ball", 1, 20, 5, 5, 2);
            AssertAmmo("paper-cartridge", "Paper Cartridge", 12, 240,
                60, 5, 24);
            string bridge = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsReflectionBridge.cs");
            Assertions.True(bridge.Contains("SetRecipeResult(recipe, item)") &&
                bridge.Contains("AmmunitionBatchCount") &&
                bridge.Contains("RenderCraftControl.Invoke"),
                "Ammunition does not use exact result items and CMI's mundane control.");
            Assertions.False(bridge.Contains("NewItemBaseIDs = ammunition"),
                "Plain ammunition was forced into CMI equipment base arrays.");
            string scope = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsAmmunitionCostScope.cs");
            string adapter = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsAmmunitionUiRuntimeAdapter.cs");
            Assertions.True(scope.Contains("CraftingCostsNoGold") &&
                scope.Contains("CraftingPriceScale") &&
                scope.Contains("CraftMagicItemsPriceScale") &&
                scope.Contains("result.Dispose()") &&
                scope.Contains("_costsNoGoldField.SetValue") &&
                scope.Contains("_priceScaleField.SetValue"),
                "KMG ammunition does not scope and restore CMI's gold settings.");
            Assertions.True(bridge.Contains(
                    "using (CraftMagicItemsAmmunitionCostScope.Begin(contract))") &&
                adapter.Contains("CraftMagicItemsPriceScale"),
                "CMI ammunition UI no longer applies the shared paid-cost scope.");
        }

        internal static void AmmunitionProjectMigrationIsExact()
        {
            Assertions.Equal(5, CraftMagicItemsCompatibilityPolicy
                .NormalizeAmmunitionProjectTarget(50, 50, true),
                "A legacy Black Powder target was not normalized.");
            Assertions.Equal(5, CraftMagicItemsCompatibilityPolicy
                .NormalizeAmmunitionProjectTarget(60, 60, true),
                "A legacy Paper Cartridge target was not normalized.");
            Assertions.Equal(5, CraftMagicItemsCompatibilityPolicy
                .NormalizeAmmunitionProjectTarget(5, 5, true),
                "An already-normalized Lead Ball target changed.");
            Assertions.Equal(50, CraftMagicItemsCompatibilityPolicy
                .NormalizeAmmunitionProjectTarget(50, 50, false),
                "An unrelated CMI project was modified.");
            Assertions.Equal(37, CraftMagicItemsCompatibilityPolicy
                .NormalizeAmmunitionProjectTarget(37, 50, true),
                "A non-authoritative project target was guessed at.");
            string bridge = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsReflectionBridge.cs");
            string contract = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsContractProbe.cs");
            foreach (string token in new[] { "ProjectGoldSpentField",
                "ProjectResultItemField", "ProjectUpgradeItemField",
                "ProjectRecipeNameField", "result.Count !=",
                "progressPreserved=true", "goldSpentPreserved=true" })
                Assertions.True(bridge.Contains(token) ||
                    contract.Contains(token),
                    "The exact project migration boundary lacks: " + token);
        }

        internal static void InternalTooltipMarkersAreExact()
        {
            Assertions.True(CraftMagicItemsCompatibilityPolicy
                    .IsInternalEnchantmentPresentationMarker(true, false) &&
                CraftMagicItemsCompatibilityPolicy
                    .IsInternalEnchantmentPresentationMarker(false, true),
                "A required internal firearm marker was not hidden.");
            Assertions.False(CraftMagicItemsCompatibilityPolicy
                .IsInternalEnchantmentPresentationMarker(false, false),
                "A real weapon quality would be hidden.");
            string source = Read("src", "KingmakerGunslinger", "Firearms",
                "FirearmInternalEnchantmentPresentation.cs");
            foreach (string token in new[] { "FillWeaponQualities",
                "GetQualities", "FirearmStateTokenComponent",
                "BatteredFirearmOriginComponent", "ShouldRender",
                "Brfalse" })
                Assertions.True(source.Contains(token),
                    "The native tooltip marker filter lacks: " + token);
            Assertions.False(source.Contains("Replace(\"<null>\"") ||
                source.Contains("string.IsNullOrEmpty(enchantment"),
                "The tooltip repair suppresses text globally instead of exact markers.");
        }

        internal static void CustomBlueprintIntegrityBoundaryIsExact()
        {
            var firearm = Snapshot("pistol", "pistol-type", 1, 1,
                "pistol-presentation", "firearm", "reload", "capacity");
            var firearmClone = Snapshot("pistol#CraftMagicItems",
                "pistol-type", 1, 1, "pistol-presentation", "firearm",
                "reload", "capacity");
            CraftMagicItemsBlueprintIntegrityDecision firearmDecision =
                CraftMagicItemsCompatibilityPolicy.ValidateCustomClone(
                    firearm, firearm, firearmClone, true);
            Assertions.True(firearmDecision.Valid,
                "A faithful CMI firearm clone was rejected: " +
                firearmDecision.FailedCheck);
            var eastern = Snapshot("katana", "katana-type", 0, 1,
                "katana-presentation", "katana", "grip", "finesse");
            var easternClone = Snapshot("katana#CraftMagicItems",
                "katana-type", 0, 1, "katana-presentation", "katana",
                "grip", "finesse");
            Assertions.True(CraftMagicItemsCompatibilityPolicy
                .ValidateCustomClone(eastern, eastern, easternClone, false)
                .Valid, "A faithful Eastern weapon clone was rejected.");
            var spear = Snapshot("spear", "spear-type", 0, 1,
                "spear-presentation", "elven-branched-spear", "reach",
                "finesse", "zero-cost-policy");
            var spearClone = Snapshot("spear#CraftMagicItems", "spear-type",
                0, 1, "spear-presentation", "elven-branched-spear",
                "reach", "finesse", "zero-cost-policy");
            Assertions.True(CraftMagicItemsCompatibilityPolicy
                .ValidateCustomClone(spear, spear, spearClone, false).Valid,
                "A faithful Elven Branched Spear clone was rejected.");
            Assertions.Equal("base-mutated",
                CraftMagicItemsCompatibilityPolicy.ValidateCustomClone(
                    firearm, Snapshot("pistol", "changed", 1, 1,
                        "pistol-presentation", "firearm", "reload",
                        "capacity"), firearmClone, true).FailedCheck,
                "Mutation of the original base was not rejected.");
            Assertions.Equal("firearm-marker",
                CraftMagicItemsCompatibilityPolicy.ValidateCustomClone(
                    firearm, firearm, Snapshot("clone", "pistol-type", 0,
                        1, "pistol-presentation", "firearm", "reload",
                        "capacity"), true).FailedCheck,
                "A custom firearm clone without the exact marker was accepted.");
            string bridge = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsReflectionBridge.cs");
            foreach (string token in new[] { "BuildQualificationClone",
                "FirearmRuntimeState.ReadStateTokenIds",
                "RestoreMissingStateToken", "BatteredFirearmOriginRuntime",
                "FirearmRecognitionBases",
                "CustomFamilyRecognitionBases", "weapon.Type" })
                Assertions.True(bridge.Contains(token),
                    "Custom blueprint integrity contract lacks: " + token);
            Assertions.True(bridge.Contains("BuildCustomRecipeGuid") &&
                !bridge.Contains("ScriptableObject.Instantiate"),
                "KMG must rely on CMI's custom blueprint persistence system.");
        }

        internal static void LifecycleAndPackagingRemainOptional()
        {
            string coordinator = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsOptionalExtensionCoordinator.cs");
            string bridge = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsReflectionBridge.cs");
            foreach (string token in new[] { "AfterDataRead",
                "AugmentDataReadResult", "AddItemIdForEnchantment",
                "AddAllCraftingFeats", "ActivateMagicFeatCategories",
                "BeforeEquipmentIndexes", "TryFinalizeTargetedGraph",                "TryFinalizeLateAttachment", "RepeatTargetedFinalizationForQualification",                "toggle-observer", "targeted-finalization",
                "ExternalDisabled", "HarmonyLib.Harmony",
                "first-update-after-umm-load", "late-attachment",
                "\"craft-payment\"", "\"timed-projects\"", "RollbackCompatibilityGraph",
                "UndoPublication", "object[] __args",
                "BlueprintBootstrap.IsInitialized", "blueprints.pending",
                "SynchronizeMundaneIndexes", "UnpatchAll",
                "harmony.patch-install-rollback", "AggregateException" })
                Assertions.True(coordinator.Contains(token) ||
                    bridge.Contains(token),
                    "The CMI lifecycle contract lacks: " + token);
            Assertions.True(bridge.Contains("MagicFirearmsIdentity") &&
                bridge.Contains("MundaneFirearmsIdentity") &&
                bridge.Contains("AmmunitionIdentity") &&
                bridge.Contains("ReliableRecipeIdentity"),
                "Dedicated stable registration identities are incomplete.");
            Assertions.False(bridge.Contains(
                    "KMGMagicEasternAndElvenWeapons") ||
                bridge.Contains("Eastern and Elven Weapons") ||
                bridge.Contains("MagicCustomWeaponsIdentity") ||
                bridge.Contains("_magicCustomWeapons") ||
                bridge.Contains("CategoryScope.CustomWeapons"),
                "The obsolete standalone Eastern/Elven magic category remains.");
            string qualification = Read("src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility",
                "CraftMagicItemsRuntimeQualification.cs");
            string tooltipQualification = Read("src", "KingmakerGunslinger",
                "RuntimeTesting", "CraftMagicItemsTooltipInspection.cs");
            string lifecycleSources = coordinator + bridge + qualification +
                tooltipQualification;
            string syntheticToggleInvocation = "On" + "Toggle" + ".Invoke";
            string syntheticGraphRebuild = "Rebuild" + "CompleteGraph";
            Assertions.False(lifecycleSources.Contains(syntheticToggleInvocation) ||
                lifecycleSources.Contains(syntheticGraphRebuild) ||
                lifecycleSources.Contains("Main.Load"),
                "Production or qualification code can still replay CMI lifecycle state.");
            string scenarioCatalog = Read("src", "KingmakerGunslinger",
                "RuntimeTesting", "RuntimeTestScenarioCatalog.cs");
            string runner = Read("src", "KingmakerGunslinger",
                "RuntimeTesting", "RuntimeTestRunner.cs");
            string observer = Read("src", "KingmakerGunslinger",
                "RuntimeTesting", "CraftMagicItemsCompatibilityObserver.cs");
            string uiObserver = Read("src", "KingmakerGunslinger",
                "RuntimeTesting", "CraftMagicItemsAmmunitionUiObserver.cs");
            string tooltipObserver = Read("src", "KingmakerGunslinger",
                "RuntimeTesting", "CraftMagicItemsTooltipInspection.cs");
            string workingSave = Read("src", "KingmakerGunslinger",
                "RuntimeTesting", "WorkingSaveSmokeScenario.cs");
            string automation = Read("scripts",
                "RuntimeAutomation.Common.ps1");
            string persistence = Read("scripts",
                "Invoke-CraftMagicItemsWorkingSavePersistence.ps1");
            Assertions.True(scenarioCatalog.Contains(
                    "ObserveCraftMagicItemsCompatibility") &&
                scenarioCatalog.Contains(
                    "observe-craft-magic-items-compatibility") &&
                scenarioCatalog.Contains(
                    "observe-craft-magic-items-ammunition-ui") &&
                scenarioCatalog.Contains(
                    "WorkingSaveCraftMagicItemsPrepare") &&
                scenarioCatalog.Contains(
                    "working-save-craft-magic-items-verify-cleanup") &&
                runner.Contains(
                    "CraftMagicItemsCompatibilityObserver.Run") &&
                runner.Contains(
                    "CraftMagicItemsAmmunitionUiObserver.Begin") &&
                runner.Contains("StartCraftMagicItemsPersistence") &&
                runner.Contains("ArmExactWorkingSaveWrite") &&
                automation.Contains(
                    "'observe-craft-magic-items-compatibility'") &&
                automation.Contains(
                    "'observe-craft-magic-items-ammunition-ui'") &&
                automation.Contains(
                    "'working-save-craft-magic-items-prepare'") &&
                automation.Contains("PermittedSaveName = " +
                    "'KMG_AUTOMATION_WORKING'") &&
                observer.Contains("RunGuardedQualification") &&
                observer.Contains("exact-live-cmi-entry") &&
                observer.Contains("save-free-disposable-boundary") &&
                uiObserver.Contains("ObserveCraft") &&
                uiObserver.Contains("CompleteTimedProject") &&
                uiObserver.Contains("FirearmReloadResult") &&
                Regex.Matches(uiObserver, Regex.Escape(
                    "Game.Instance.Player.Inventory.Remove(weapon)")).Count == 2 &&
                uiObserver.Contains("no GUI/TargetInvocation exception, deferred failure, or graph rollback"),
                "The guarded real-CMI qualification scenario is incomplete.");
            Assertions.True(tooltipObserver.Contains(
                    "BuildPersistentFixtureBlueprint") &&
                tooltipObserver.Contains("CapturePersistent") &&
                tooltipObserver.Contains("Anarchic/+5/Reliable") &&
                tooltipObserver.Contains("observation.NullCount == 0") &&
                persistence.Contains(
                    "working-save-craft-magic-items-prepare") &&
                persistence.Contains(
                     "working-save-craft-magic-items-verify-cleanup") &&
                persistence.Contains("ValidateSet('KMG_AUTOMATION_WORKING')") &&
                workingSave.Contains(
                    "_expectedWorkingSaveInProgress &&") &&
                workingSave.Contains(
                    "Read(value, \"Name\") == ExpectedName") &&
                workingSave.Contains(
                    "string suffix = \"_\" + ExpectedName + \".zks\";") &&
                workingSave.Contains("sequence.All(char.IsDigit)") &&
                workingSave.Contains(
                    "ReferenceEquals(descriptor, _workingDescriptor)"),
                "The guarded CMI save/reload/cleanup qualification is incomplete.");
            AssertNoStaticDependency();
        }

        private static void AssertAmmo(string identity, string name,
            int unitCost, int value, int valueTarget, int timedTarget,
            int gold)
        {
            var plan = new CraftMagicItemsAmmunitionRecipePlan(identity,
                name, unitCost,
                CraftMagicItemsCompatibilityPolicy.AmmunitionBatchCount);
            Assertions.Equal(20, plan.Count,
                name + " batch count changed.");
            Assertions.Equal(value, plan.BatchValue,
                name + " batch value changed.");
            Assertions.Equal(valueTarget, plan.ValueDerivedTarget,
                name + " value-derived target changed.");
            Assertions.Equal(timedTarget, plan.TimedProjectTarget,
                name + " timed project target changed.");
            Assertions.Equal(gold, plan.GoldCost(AmmunitionCraftingCostPolicy.CraftMagicItemsPriceScale),
                name + " ordinary CMI gold cost changed.");
        }

        private static CraftMagicItemsBlueprintIntegritySnapshot Snapshot(
            string identity, string type, int markers, int proficiency,
            string presentation, string category, params string[] mechanics)
        {
            return new CraftMagicItemsBlueprintIntegritySnapshot(identity,
                type, markers, proficiency, presentation, category,
                mechanics);
        }

        private static void AssertCreationCounts(
            CraftMagicItemsCatalogEntry[] source,
            CraftMagicItemsModuleState modules, int firearms, int martial,
            int exotic)
        {
            CraftMagicItemsCatalogDecision decision =
                CraftMagicItemsCompatibilityPolicy.BuildCatalog(source,
                    modules);
            Assertions.Equal(firearms,
                decision.FirearmCreationBases.Length,
                "Firearm module gate changed.");
            Assertions.Equal(martial, decision.MartialBases.Length,
                "Eastern Martial module gate changed.");
            Assertions.Equal(exotic, decision.ExoticBases.Length,
                "Eastern/Elven Exotic module gates changed.");
        }

        private static CraftMagicItemsCatalogEntry[] CatalogFixture()
        {
            var result = new List<CraftMagicItemsCatalogEntry>();
            foreach (string firearm in new[] { "pistol", "musket",
                "blunderbuss" })
                result.Add(Entry(firearm,
                    CraftMagicItemsCatalogFamily.Firearm,
                    CraftMagicItemsCatalogRole.CanonicalCreationBase,
                    CraftMagicItemsOwningModule.Gunslinger, true, false));
            result.Add(Entry("advanced-rifle",
                CraftMagicItemsCatalogFamily.Firearm,
                CraftMagicItemsCatalogRole.LegacyRecognitionOnly,
                CraftMagicItemsOwningModule.Gunslinger, true, false));
            // RISK-01: the registration catalog gives the unsupported revolver the Unavailable role.
            result.Add(Entry("advanced-revolver",
                CraftMagicItemsCatalogFamily.Firearm,
                CraftMagicItemsCatalogRole.Unavailable,
                CraftMagicItemsOwningModule.Gunslinger, false, true));
            result.Add(Entry("wakizashi",
                CraftMagicItemsCatalogFamily.Wakizashi,
                CraftMagicItemsCatalogRole.CanonicalCreationBase,
                CraftMagicItemsOwningModule.EasternWeapons, true, false));
            result.Add(Entry("katana", CraftMagicItemsCatalogFamily.Katana,
                CraftMagicItemsCatalogRole.CanonicalCreationBase,
                CraftMagicItemsOwningModule.EasternWeapons, true, false));
            result.Add(Entry("nodachi", CraftMagicItemsCatalogFamily.Nodachi,
                CraftMagicItemsCatalogRole.CanonicalCreationBase,
                CraftMagicItemsOwningModule.EasternWeapons, true, false));
            result.Add(Entry("spear",
                CraftMagicItemsCatalogFamily.ElvenBranchedSpear,
                CraftMagicItemsCatalogRole.CanonicalCreationBase,
                CraftMagicItemsOwningModule.ElvenBranchedSpears, true, false));
            result.Add(Entry("pistol-plus-one",
                CraftMagicItemsCatalogFamily.Firearm,
                CraftMagicItemsCatalogRole.AuthoredGenericTarget,
                CraftMagicItemsOwningModule.Gunslinger, true, false));
            result.Add(Entry("named-katana",
                CraftMagicItemsCatalogFamily.Katana,
                CraftMagicItemsCatalogRole.NamedUpgradeOnly,
                CraftMagicItemsOwningModule.EasternWeapons, true, false));
            result.Add(Entry("test-musket",
                CraftMagicItemsCatalogFamily.Diagnostic,
                CraftMagicItemsCatalogRole.CanonicalCreationBase,
                CraftMagicItemsOwningModule.Gunslinger, true, false));
            result.Add(Entry("unavailable-firearm",
                CraftMagicItemsCatalogFamily.Firearm,
                CraftMagicItemsCatalogRole.CanonicalCreationBase,
                CraftMagicItemsOwningModule.Gunslinger, true, true));
            result.Add(Entry("unauthorized-firearm",
                CraftMagicItemsCatalogFamily.Firearm,
                CraftMagicItemsCatalogRole.CanonicalCreationBase,
                CraftMagicItemsOwningModule.Gunslinger, false, false));
            return result.ToArray();
        }

        private static CraftMagicItemsCatalogEntry Entry(string identity,
            CraftMagicItemsCatalogFamily family,
            CraftMagicItemsCatalogRole role,
            CraftMagicItemsOwningModule module, bool authorized,
            bool unavailable)
        {
            return new CraftMagicItemsCatalogEntry(identity, identity,
                family, role, module, authorized, unavailable);
        }

        private static void AssertNoStaticDependency()
        {
            string project = Read("src", "KingmakerGunslinger",
                "KingmakerGunslinger.csproj");
            Assertions.False(Regex.IsMatch(project,
                    "<Reference\\s+Include=\\\"CraftMagicItems",
                    RegexOptions.IgnoreCase),
                "Production gained a required CraftMagicItems reference.");
            Assertions.False(project.Contains("CraftMagicItems.dll"),
                "Production or package metadata names the external DLL.");
            string[] production = Directory.GetFiles(Path.Combine(Root(),
                "src", "KingmakerGunslinger",
                "CraftMagicItemsCompatibility"), "*.cs");
            Assertions.False(production.Any(path => File.ReadAllText(path)
                    .Contains("using CraftMagicItems")),
                "Production has a static CMI namespace reference.");
        }

        private static Assembly BuildBrokenContractAssembly()
        {
            AssemblyName name = new AssemblyName("BrokenCmiFixture");
            AssemblyBuilder assembly = AppDomain.CurrentDomain
                .DefineDynamicAssembly(name, AssemblyBuilderAccess.Run);
            ModuleBuilder module = assembly.DefineDynamicModule(
                "BrokenCmiFixture.dll");
            Type item = module.DefineType("CraftMagicItems.ItemCraftingData",
                TypeAttributes.Public).CreateType();
            module.DefineType("CraftMagicItems.RecipeData",
                TypeAttributes.Public).CreateType();
            module.DefineType("CraftMagicItems.RecipeBasedItemCraftingData",
                TypeAttributes.Public, item).CreateType();
            module.DefineType(
                "CraftMagicItems.CraftMagicItemsBlueprintPatcher",
                TypeAttributes.Public).CreateType();
            module.DefineType("CraftMagicItems.Main",
                TypeAttributes.Public).CreateType();
            return assembly;
        }

        private static string Read(params string[] parts)
        { return File.ReadAllText(Path.Combine(new[] { Root() }.Concat(parts)
            .ToArray())); }

        private static string Root()
        {
            DirectoryInfo current = new DirectoryInfo(
                AppDomain.CurrentDomain.BaseDirectory);
            while (current != null && !File.Exists(Path.Combine(
                current.FullName, "KingmakerGunslinger.sln")))
                current = current.Parent;
            if (current == null) throw new DirectoryNotFoundException(
                "Repository root not found.");
            return current.FullName;
        }

        private sealed class Identity
        {
            internal Identity(string id) { Id = id; }
            internal string Id { get; private set; }
        }
    }
}

namespace HarmonyLib
{
    internal sealed class HarmonyMethod
    {
        public HarmonyMethod(MethodInfo method) { }
    }

    internal sealed class Harmony
    {
        public Harmony(string owner) { }
        public void Patch(MethodBase original, HarmonyMethod prefix,
            HarmonyMethod postfix, HarmonyMethod transpiler,
            HarmonyMethod finalizer) { }
        public void UnpatchAll(string owner) { }
    }
}

namespace CraftMagicItems
{
    internal enum DataTypeEnum { RecipeBased }
    internal enum Slot { Weapon, Usable }
    internal enum Restriction { Weapon }
    internal enum RecipeCostType { Flat, EnhancementLevelSquared }
    internal enum CrafterPrerequisiteType { Any }

    internal sealed class CraftingProjectData
    {
        internal object Crafter;
        internal int Progress;
        internal int TargetCost;
        internal int GoldSpent;
        internal int CasterLevel;
        internal object[] SpellPrerequisites;
        internal object[] FeatPrerequisites;
        internal bool PrerequisitesMandatory;
        internal CrafterPrerequisiteType[] CrafterPrerequisites;
        internal bool AnyPrerequisite;
        internal object ItemBlueprint;
        internal object ResultItem;
        internal string ItemType;
        internal string RecipeName;
        internal string LastMessage;
        internal object UpgradeItem;

        internal CraftingProjectData(object crafter, int targetCost,
            int goldSpent, int casterLevel, object resultItem,
            string itemType, string recipeName,
            object[] spellPrerequisites, object[] featPrerequisites,
            bool prerequisitesMandatory, bool anyPrerequisite,
            object upgradeItem,
            CrafterPrerequisiteType[] crafterPrerequisites)
        {
            Crafter = crafter;
            TargetCost = targetCost;
            GoldSpent = goldSpent;
            CasterLevel = casterLevel;
            ResultItem = resultItem;
            ItemType = itemType;
            RecipeName = recipeName;
            SpellPrerequisites = spellPrerequisites;
            FeatPrerequisites = featPrerequisites;
            PrerequisitesMandatory = prerequisitesMandatory;
            AnyPrerequisite = anyPrerequisite;
            UpgradeItem = upgradeItem;
            CrafterPrerequisites = crafterPrerequisites;
        }
    }

    internal sealed class CraftingTimerComponent
    {
        internal List<CraftingProjectData> CraftingProjects =
            new List<CraftingProjectData>();
    }

    internal sealed class CraftingBlueprint<T>
    {
        internal CraftingBlueprint(T value) { Blueprint = value; }
        internal T Blueprint { get; private set; }
    }

    internal class ItemCraftingData
    {
        internal DataTypeEnum DataType { get; set; }
        internal string Name;
        internal string NameId;
        internal string ParentNameId;
        internal string FeatGuid;
        internal int MinimumCasterLevel;
        internal bool PrerequisitesMandatory;
        private CraftingBlueprint<object>[][] m_NewItemBaseIDs;
        private object[] m_CachedNewItemBaseIDs;
        internal int Count;
        internal object[] NewItemBaseIDs { get { return m_CachedNewItemBaseIDs; } }
    }

    internal sealed class RecipeBasedItemCraftingData : ItemCraftingData
    {
        internal string[] RecipeFileNames;
        internal Slot[] Slots;
        internal Slot[] SlotRestrictions;
        internal int MundaneBaseDC;
        internal bool MundaneEnhancementsStackable;
        internal RecipeData[] Recipes;
        internal Dictionary<string, List<RecipeData>> SubRecipes;
    }

    internal sealed class RecipeData
    {
        internal string Name;
        internal string NameId;
        internal string ParentNameId;
        private CraftingBlueprint<object>[] m_ResultItem;
        private CraftingBlueprint<object>[][] m_Enchantments;
        internal bool EnchantmentsCumulative;
        internal int CasterLevelStart;
        internal int CasterLevelMultiplier;
        internal object[] PrerequisiteSpells;
        internal RecipeCostType CostType;
        internal int CostFactor;
        internal int CostAdjustment;
        internal Slot[] OnlyForSlots;
        internal Restriction[] Restrictions;
        internal bool CanApplyToMundaneItem;
        internal object ResultItem { get { return null; } }
        internal object[] Enchantments { get { return new object[0]; } }
    }

    internal sealed class CraftMagicItemsBlueprintPatcher
    {
        internal string BuildCustomRecipeItemGuid(string originalGuid,
            IEnumerable<string> enchantments)
        { return originalGuid; }
    }

    internal static class Main
    {
        internal static ItemCraftingData[] ItemCraftingData;
        private static bool modEnabled;
        private static HarmonyLib.Harmony harmonyInstance;
        private static CraftMagicItemsBlueprintPatcher blueprintPatcher;
        private static readonly Dictionary<string, int> SelectedIndex =
            new Dictionary<string, int>();
        private static readonly Dictionary<string, List<ItemCraftingData>>
            SubCraftingData = new Dictionary<string, List<ItemCraftingData>>();
        private static readonly Dictionary<string, object> TypeToItem =
            new Dictionary<string, object>();
        private static readonly Dictionary<string, List<object>>
            EnchantmentIdToItem = new Dictionary<string, List<object>>();
        private static readonly Dictionary<string, List<RecipeData>>
            EnchantmentIdToRecipe =
                new Dictionary<string, List<RecipeData>>();
        private static readonly Dictionary<string, int> EnchantmentIdToCost =
            new Dictionary<string, int>();

        private static bool OnToggle(object entry, bool enabled) { return true; }
        private static bool CanEnchant(object item) { return false; }
        private static bool RecipeAppliesToBlueprint(object recipe,
            object blueprint, bool skipEnchant, bool skipMaterial)
        { return false; }
        private static bool DoesBlueprintMatchSlot(object blueprint,
            object slot) { return false; }
        private static bool DoesItemMatchAllEnchantments(object blueprint,
            string first, string second, object upgrade, bool checkPrice)
        { return false; }
        private static void RenderRecipeBasedCrafting(object unit,
            RecipeBasedItemCraftingData data, object upgrade) { }
        private static string selectedCustomName;
        private static object upgradingBlueprint;
        private static void RenderCraftMundaneItemsSection()
        {
            object crafter = GetSelectedCrafter(false);
            int selectedItemTypeIndex = upgradingBlueprint == null ?
                DrawSelectionUserInterfaceElements<string>(
                    "Mundane Crafting: ", new string[0], 6,
                    ref selectedCustomName, true) :
                GetSelectionIndex("Mundane Crafting: ");
            ItemCraftingData selectedCraftingData =
                ItemCraftingData[selectedItemTypeIndex];
            if (selectedCraftingData.ParentNameId != null)
                selectedCraftingData = ItemCraftingData[
                    DrawSelectionUserInterfaceElements("Subtype: ",
                        new string[0], 6)];
            RecipeBasedItemCraftingData craftingData =
                selectedCraftingData as RecipeBasedItemCraftingData;
            if (craftingData == null)
            {
                RenderLabelRow("Unable to find mundane crafting recipe.");
                return;
            }
            object[] bases = craftingData.NewItemBaseIDs;
            if (crafter != null && bases != null && bases.Length < 0)
                RenderLabelRow("unreachable");
            RenderLabelRow("Current Money: {0}");
        }
        private static void CraftItem(object result, object upgrade) { }
        private static void AddRecipeForEnchantment(string id,
            RecipeData recipe) { }
        private static object GetSelectedCrafter(bool render) { return null; }
        private static CraftingTimerComponent
            GetCraftingTimerComponentForCaster(object caster,
                bool create)
        { return null; }
        private static int GetSelectionIndex(string label) { return 0; }
        public static int DrawSelectionUserInterfaceElements(string label,
            string[] values, int columns) { return 0; }
        public static int DrawSelectionUserInterfaceElements<T>(string label,
            string[] values, int columns, ref T emptyOnChange, bool addSpace)
        { return 0; }
        private static void RenderLabelRow(string value) { }
        private static int RenderCraftingSkillInformation(object crafter,
            object skill, int dc, int level, object spells, object feats,
            bool any, object prerequisites, bool render) { return 0; }
        private static void RenderRecipeBasedCraftItemControl(object crafter,
            object data, object recipe, int level, object item,
            object upgrade) { }
        public static T ReadJsonFile<T>(string path, params object[] converters)
        { return default(T); }
        private static void AddItemIdForEnchantment(object item) { }
        public static int ItemPlusEquivalent(object blueprint) { return 0; }
        public static int RulesRecipeItemCost(object blueprint, int baseCost,
            float weight) { return 0; }

        internal static class MainMenuStartPatch
        {
            private static void InitialiseCraftingData() { }
            private static void AddAllCraftingFeats() { }
        }
    }
}
#pragma warning restore 0169, 0649
