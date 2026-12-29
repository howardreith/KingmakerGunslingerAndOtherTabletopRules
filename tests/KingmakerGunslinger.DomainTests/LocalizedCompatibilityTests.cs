using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KingmakerGunslinger.Compatibility;
using KingmakerGunslinger.FavoredClass;
using KingmakerGunslinger.GunChemist;
using KingmakerGunslinger.RuntimeTesting;
using KingmakerGunslinger.UrbanBarbarian;
using Newtonsoft.Json.Linq;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>The separate decisions about a Favored Class or Call of the Wild build other than the reference pair.</summary>
    internal static class LocalizedCompatibilityTests
    {
        private static readonly string[] AllRequirements = {
            "PrerequisiteRace.Check", "Core.initialization", "PrerequisiteFeatureFullRank.Check", "Core.addFavoredClassBonus",
            "Core.loadCustomFeature", "Core.load", "Main.LoadDictionary.Postfix", "StackingArchetypes.combined_archetypes",
            "StackingArchetypes.canCombineArchetypes", "StackingArchetypes.AddArchetype.Postfix" };

        /// <summary>The reported Chinese files, by the hashes in the report. The Favored Class module ID was not reported.</summary>
        private static FavoredClassHostObservation Reported(bool hostToo, bool inspected)
        {
            var observed = new FavoredClassHostObservation {
                HostState = LiveProviderState.Ready, HostModVersion = "1.3.1",
                HostAssemblyName = "ZFavoredClass", CallOfTheWildState = LiveProviderState.Ready,
                HostModuleVersionId = hostToo ? "00000000-0000-0000-0000-000000000001" : "3efd38e7-8682-4b4d-8d53-e368a3664919",
                HostFileSha256 = hostToo ? "d03f5a001663819eba3cb61466bb9577e1b1dcfc5de27d78890f6035462d01e2" :
                    "dcd3adf98d1a04c30d772381e7c56ce4beff35a98bcea165aff206a2f0aac26c",
                CallOfTheWildModuleVersionId = "82ed16a7-e7bc-4dc6-91e5-894187388af7",
                CallOfTheWildFileSha256 = "63aa79b0bafc9acd15f9f20a850f29b61f5d2fecbcea0df38c30da07d3880d2a" };
            if (inspected) foreach (string requirement in AllRequirements) observed.Behavior[requirement] = null;
            return observed;
        }

        internal static void AnotherHashAloneStillRefuses()
        {
            foreach (Func<FavoredClassHostObservation, FavoredClassHostDecision> route in new Func<FavoredClassHostObservation, FavoredClassHostDecision>[] {
                FavoredClassHostContract.EvaluateBinary, FavoredClassHostContract.EvaluateRaceRoute, FavoredClassHostContract.EvaluateStack })
            {
                // The two reasons the reporter's log can show, in the order the checks run.
                Expect(route(Reported(true, false)), "binary-sha256");
                Expect(route(Reported(false, false)), "dependency-sha256");
                Func<LiveProviderState, LiveProviderState, FavoredClassHostDecision> running = (host, dependency) =>
                {
                    FavoredClassHostObservation observed = Reported(true, true);
                    observed.HostState = host;
                    observed.CallOfTheWildState = dependency;
                    return route(observed);
                };
                Assertions.Equal(FavoredClassHostState.Disabled, running(LiveProviderState.Disabled, LiveProviderState.Ready).State, "off");
                Assertions.Equal("not-started", running(LiveProviderState.NotReady, LiveProviderState.Ready).Reason, "too early");
                Assertions.Equal("load-failed", running(LiveProviderState.Failed, LiveProviderState.Ready).Reason, "its start failed");
                Expect(running(LiveProviderState.Ambiguous, LiveProviderState.Ready), "provider-binding");
                Expect(running(LiveProviderState.Unreadable, LiveProviderState.Ready), "binary-unreadable");
                Expect(running(LiveProviderState.Ready, LiveProviderState.Absent), "dependency-not-loaded");
                Expect(running(LiveProviderState.Ready, LiveProviderState.NotReady), "dependency-not-started");
                foreach (LiveProviderState state in Enum.GetValues(typeof(LiveProviderState)))
                {
                    Assertions.Equal(state == LiveProviderState.NotReady, new FavoredClassHostWait().Again(running(state, LiveProviderState.Ready)),
                        "only a host that has not started is looked at again: " + state);
                    Assertions.Equal(state == LiveProviderState.NotReady, new FavoredClassHostWait().Again(running(LiveProviderState.Ready, state)),
                        "only a dependency that has not started is looked at again: " + state);
                }
                Expect(running(LiveProviderState.Ready, LiveProviderState.Disabled), "dependency-disabled");
                Expect(running(LiveProviderState.Ready, LiveProviderState.Failed), "dependency-failed");
                Expect(running(LiveProviderState.Ready, LiveProviderState.Ambiguous), "provider-binding");
                Expect(running(LiveProviderState.Ready, LiveProviderState.Unreadable), "dependency-unreadable");
            }
        }

        internal static void EachRouteNeedsOnlyItsOwnBehavior()
        {
            foreach (bool hostToo in new[] { true, false })
            {
                FavoredClassHostDecision ready = FavoredClassHostContract.EvaluateBinary(Reported(hostToo, true));
                Assertions.Equal(FavoredClassHostState.Ready, ready.State, "verified behavior is accepted");
                Assertions.Equal("equivalent-build", ready.Reason, "and is not called the reference build");
                Assertions.True(ready.Detail.Contains("82ed16a7-e7bc-4dc6-91e5-894187388af7"), "the log names the observed build");
            }
            // Requirement, bonuses, Mostly Human access, combined archetype.
            var expected = new Dictionary<string, bool[]> {
                { "PrerequisiteRace.Check", new[] { false, false, true } },
                { "Core.initialization", new[] { false, false, false } },
                { "PrerequisiteFeatureFullRank.Check", new[] { false, true, true } },
                { "Core.addFavoredClassBonus", new[] { false, true, true } },
                { "Core.loadCustomFeature", new[] { false, true, true } },
                { "Core.load", new[] { false, true, true } },
                { "Main.LoadDictionary.Postfix", new[] { false, true, true } },
                { "StackingArchetypes.combined_archetypes", new[] { true, true, false } },
                { "StackingArchetypes.canCombineArchetypes", new[] { true, true, false } },
                { "StackingArchetypes.AddArchetype.Postfix", new[] { true, true, false } } };
            Assertions.Equal(AllRequirements.Length, expected.Count, "every requirement has an expectation");
            foreach (KeyValuePair<string, bool[]> row in expected)
                foreach (bool absent in new[] { false, true })
                {
                    FavoredClassHostObservation changed = Reported(true, true);
                    if (absent) changed.Behavior.Remove(row.Key);
                    else changed.Behavior[row.Key] = "ZFavoredClass.Some.method";
                    FavoredClassHostDecision[] actual = { FavoredClassHostContract.EvaluateBinary(changed),
                        FavoredClassHostContract.EvaluateRaceRoute(changed), FavoredClassHostContract.EvaluateStack(changed) };
                    for (int route = 0; route < 3; route++)
                        if (row.Value[route]) Assertions.True(actual[route].IsReady, row.Key + " does not concern route " + route);
                        else Expect(actual[route], "unverified-behavior:" + row.Key);
                }
            // Who else a missing member concerns: bonuses, Mostly Human access, combined archetype.
            Action<Action<FavoredClassHostObservation>, string, bool, bool> only = (change, reason, race, stack) =>
            {
                FavoredClassHostObservation observed = Reported(true, true);
                change(observed);
                Expect(FavoredClassHostContract.EvaluateBinary(observed), reason);
                Assertions.Equal(race, FavoredClassHostContract.EvaluateRaceRoute(observed).IsReady, reason + ", Mostly Human access");
                Assertions.Equal(stack, FavoredClassHostContract.EvaluateStack(observed).IsReady, reason + ", combined archetype");
            };
            only(value => value.MissingMember = "Core.favored_hp", "required-member", true, true);
            only(value => value.LoadHookProblem = "hook-not-installed", "unverified-hook:Main.LoadDictionary.Postfix", true, true);
            only(value => value.MissingRaceMember = "PrerequisiteRace.race", "required-member", false, true);
            only(value => value.MissingSharedMember = "Main.library", "required-member", false, false);
        }

        internal static void VerifiedCodeStillNeedsAFinishedHost()
        {
            FavoredClassHostDecision binary = FavoredClassHostContract.EvaluateBinary(Reported(true, true));
            Func<FavoredClassHostReadinessObservation> finished = () => new FavoredClassHostReadinessObservation {
                LibraryAssigned = true, LibraryIsLive = true, CoreLoadCompleted = true, CompletionIsLive = true, FavoredClassSelectionPresent = true };
            FavoredClassHostDecision host = FavoredClassHostContract.EvaluateHost(binary, finished());
            Assertions.True(host.IsReady && host.Detail.StartsWith("equivalent-build;", StringComparison.Ordinal), "ready, and labeled");
            FavoredClassHostReadinessObservation stray = finished();
            stray.GraphProblem = "class abca4797366d4df0831a418eee39069a";
            Assertions.Equal("unverified-graph", FavoredClassHostContract.EvaluateHost(binary, stray).Reason, "a foreign live object refuses");
            Assertions.True(FavoredClassHostContract.EvaluateRaceHost(FavoredClassHostContract.EvaluateRaceRoute(Reported(true, true)), stray).IsReady,
                "but not Mostly Human access, which does not use the menus");
            stray.FavoredClassSelectionPresent = false;
            Assertions.True(FavoredClassHostContract.EvaluateRaceHost(FavoredClassHostContract.EvaluateRaceRoute(Reported(true, true)), stray).IsReady,
                "nor a missing menu");
            stray.LibraryIsLive = false;
            Assertions.Equal("library-not-live", FavoredClassHostContract.EvaluateRaceHost(
                FavoredClassHostContract.EvaluateRaceRoute(Reported(true, true)), stray).Reason, "a host on another library refuses it");
            stray.LibraryIsLive = true;
            stray.CoreLoadCompleted = false;
            Assertions.Equal("core-load-incomplete", FavoredClassHostContract.EvaluateRaceHost(
                FavoredClassHostContract.EvaluateRaceRoute(Reported(true, true)), stray).Reason, "an unfinished host refuses both");
            // The object that shows the finished load concerns every route; what cannot be read of the bonuses, only them.
            FavoredClassHostDecision race = FavoredClassHostContract.EvaluateRaceRoute(Reported(true, true)), rows = FavoredClassHostContract.EvaluateStack(Reported(true, true));
            FavoredClassHostReadinessObservation replaced = finished();
            replaced.CompletionIsLive = false;
            foreach (FavoredClassHostDecision refused in new[] { FavoredClassHostContract.EvaluateHost(binary, replaced),
                FavoredClassHostContract.EvaluateRaceHost(race, replaced), FavoredClassHostContract.EvaluateStackReadiness(rows, replaced) })
                Assertions.Equal("completion-object-not-live", refused.Reason, "another object in its place refuses every route");
            FavoredClassHostReadinessObservation unread = finished();
            unread.RewardProblem = "ambiguous-member";
            Assertions.Equal("unreadable-rewards", FavoredClassHostContract.EvaluateHost(binary, unread).Reason, "unreadable bonuses are declined");
            Assertions.True(FavoredClassHostContract.EvaluateRaceHost(race, unread).IsReady && FavoredClassHostContract.EvaluateStackReadiness(rows, unread).IsReady,
                "and nothing else is");
            Assertions.Equal("gunslinger-not-scanned", FavoredClassHostContract.EvaluateGunslinger(host, new FavoredClassHostReadinessObservation())
                .Reason, "only the Gunslinger entry is missing");
            FavoredClassHostDecision stack = FavoredClassHostContract.EvaluateStack(Reported(true, true));
            Assertions.Equal("library-unassigned", FavoredClassHostContract.EvaluateStackReadiness(stack, null).Reason, "too early");
            FavoredClassHostReadinessObservation shared = finished();
            shared.LibraryIsLive = false;
            Assertions.Equal("library-not-live", FavoredClassHostContract.EvaluateStackReadiness(stack, shared).Reason, "another library");
            shared.LibraryIsLive = true;
            shared.CoreLoadCompleted = false;
            Assertions.Equal("core-load-incomplete", FavoredClassHostContract.EvaluateStackReadiness(stack, shared).Reason,
                "a shared initialization failure still matters");
            shared.CoreLoadCompleted = true;
            shared.GraphProblem = "a bonus menu";
            Assertions.True(FavoredClassHostContract.EvaluateStackReadiness(stack, shared).IsReady, "finished, whatever the bonuses are");
            Assertions.Equal("binary-sha256", FavoredClassHostContract.EvaluateStackReadiness(
                FavoredClassHostContract.EvaluateStack(Reported(true, false)), shared).Reason, "readiness never replaces the check");
        }

        internal static void PairTextIsNotIdentity()
        {
            string reason;
            Func<string, string, StackClaims> pair = (name, description) => new StackClaims { IdentityOccupied = true, IdentityEquivalent = true,
                LookupOccupied = true, LookupSame = true, OwnRows = 1, TextProblem = ToxicantStackRules.TextProblem(name, description, "毒药师", "火药师", "一名毒药师", "一名火药师") };
            foreach (string name in new[] { "Toxicant / Gun Chemist", "毒", "毒药师／火药师" })
                Assertions.Equal(StackPlan.Reuse, ToxicantStackRules.Plan(pair(name, "说明"), true, out reason), "any readable name");
            Assertions.Equal(StackPlan.Conflict, ToxicantStackRules.Plan(pair(" ", "说明"), true, out reason), "nothing to read");
            Assertions.Equal("pair-name-missing", reason, "the name is named");
            ToxicantStackRules.Plan(pair("毒", ""), true, out reason);
            Assertions.Equal("pair-description-missing", reason, "the description is named");
            Assertions.Equal(StackPlan.Conflict, ToxicantStackRules.Plan(pair("毒药师", "说明"), true, out reason), "the name of one member");
            Assertions.Equal("pair-name-of-a-member", reason, "does not say what the row is");
            ToxicantStackRules.Plan(pair("毒药师／火药师", "一名火药师"), true, out reason);
            Assertions.Equal("pair-description-of-a-member", reason, "nor does its description");
            StackClaims foreign = pair("Toxicant / Gun Chemist", "A toxicant gun chemist");
            foreign.IdentityEquivalent = false;
            Assertions.Equal(StackPlan.Conflict, ToxicantStackRules.Plan(foreign, true, out reason), "the right text on another object");
            Assertions.Equal("identity-occupied", reason, "is still another object");
        }

        private const string OtherBuff = "c9740cc8686045bf8b9a72b41b08aa9e";
        private const string Powers = "c52e4fdad5df5d047b7ab077a9907937+caster-only+once>a8a733d2605c66548b652f312ea4dbf3";

        private static UrbanRageGraph Rage()
        {
            string[] native = {
                "Kingmaker.Designers.Mechanics.Buffs.TemporaryHitPointsPerLevel", "Kingmaker.Designers.Mechanics.Buffs.BuffParticleEffectPlay",
                "Kingmaker.UnitLogic.Mechanics.Components.AddFactContextActions", "Kingmaker.UnitLogic.Mechanics.Components.ContextRankConfig",
                "Kingmaker.UnitLogic.FactLogic.AddContextStatBonus", "Kingmaker.UnitLogic.FactLogic.AddContextStatBonus",
                "Kingmaker.UnitLogic.Mechanics.Components.ContextCalculateSharedValue", "Kingmaker.UnitLogic.Buffs.Components.WeaponAttackTypeDamageBonus",
                "Kingmaker.UnitLogic.FactLogic.ForbidSpellCasting", "Kingmaker.Blueprints.Classes.Spells.SpellDescriptorComponent",
                "Kingmaker.Designers.Mechanics.Facts.WeaponGroupDamageBonus", "Kingmaker.Designers.Mechanics.Facts.AttackTypeAttackBonus" };
            return new UrbanRageGraph {
                NativeTypes = native.Concat(Enumerable.Repeat("CallOfTheWild.NewMechanics.FeatureReplacement", 4)).ToArray(),
                UrbanTypes = new[] { native[1], native[2], native[3], native[6], native[8], native[9],
                    "KingmakerGunslinger.UrbanBarbarian.ControlledRageAbilityScoreBonus" },
                NativePowers = UrbanRageGraphPolicy.NativePowers.Concat(new[] { "a-power-of-call-of-the-wild>its-buff" }).ToArray(),
                NativeRoundPowers = new[] { "another-power>another-buff" }.Concat(UrbanRageGraphPolicy.NativePowers).ToArray(),
                Strays = new[] { "end:ContextActionRemoveBuff>" + OtherBuff },
                NativeEndings = new[] { "a8a733d2605c66548b652f312ea4dbf3", "9a8a16f5734eec7439c5c77000316742",
                    "c6271b3183c48d54b8defd272bea0665", "3858dd3e9a94f0b41abdc58387d68ccf" },
                Routes = new[] { "30e6b21b6baa49669b33adf46806fdfa", "0ffae7df4361457794a5b382ef7ce32c",
                    "11f9497d3a414ee1b4af910e1c285952", "fbc46d182c1e4e44befd24799c87b96e" },
                SameActions = true, NativeDescriptor = 0x4000000000L, UrbanDescriptor = 0x4000000000L };
        }

        internal static void RageIsJudgedByItsFinishedGraph()
        {
            Assertions.Equal(null, UrbanRageGraphPolicy.FailedCheck(Rage()), "the reviewed layout");
            Assertions.Equal("rage-graph-missing", UrbanRageGraphPolicy.FailedCheck(null), "nothing to look at");
            Action<string, Action<UrbanRageGraph>> refuse = (reason, change) =>
            {
                UrbanRageGraph graph = Rage();
                change(graph);
                string actual = UrbanRageGraphPolicy.FailedCheck(graph);
                Assertions.True(actual != null && actual.StartsWith(reason, StringComparison.Ordinal), reason + " was reported as " + actual);
            };
            refuse("native-rage-components", graph => graph.NativeTypes[2] = graph.NativeTypes[3]);
            refuse("finalized-native-rage-tail", graph => graph.NativeTypes = graph.NativeTypes.Take(15).ToArray());
            // The same component types, with another meaning.
            refuse("cotw-rage-routes", graph => Array.Reverse(graph.Routes));
            refuse("cotw-rage-routes", graph => graph.Routes[1] = graph.Routes[0]);
            refuse("cotw-rage-routes", graph => graph.Routes[2] += "-replaced");
            refuse("cotw-rage-routing", graph => graph.RoutingProblem = "not-installed");
            refuse("native-rage-action", graph => graph.NativePowers[0] = "4b3fb3c9473a00f4fa526f4bd3fc8b7a+caster-only+once>a8a733d2605c66548b652f312ea4dbf3");
            // Without these two an ally who shares the rage would gain the power, or each round would give it again.
            refuse("native-rage-action=" + Powers.Replace("+caster-only", string.Empty), graph => graph.NativePowers[0] = Powers.Replace("+caster-only", string.Empty));
            refuse("native-rage-action=" + Powers.Replace("+once", string.Empty), graph => graph.NativePowers[0] = Powers.Replace("+once", string.Empty));
            // The expected step is there, and another one gives, takes away or replaces the same buff.
            const string second = "602d2684add008b4ba748af95c3f8b2e+once>a8a733d2605c66548b652f312ea4dbf3";
            refuse("native-rage-action=" + second, graph => graph.NativePowers = graph.NativePowers.Concat(new[] { second }).ToArray());
            refuse("native-rage-action=" + second, graph => graph.NativeRoundPowers = graph.NativeRoundPowers.Concat(new[] { second }).ToArray());
            refuse("native-rage-action=" + Powers + "(own-life)", graph => graph.NativePowers[0] += "(own-life)");
            refuse("native-rage-action=" + Powers + "-replaced", graph => graph.NativePowers[0] += "-replaced");
            refuse("native-rage-conflict=start:ContextActionApplyBuff", graph => graph.Strays = graph.Strays.Concat(
                new[] { "start:ContextActionApplyBuff>a8a733d2605c66548b652f312ea4dbf3" }).ToArray());
            refuse("native-rage-action", graph => graph.NativeRoundPowers = new string[0]);
            refuse("native-rage-action", graph => graph.NativeEndings = graph.NativeEndings.Concat(
                new[] { "ec7db4946877f73439c4ee661f645452" }).ToArray());
            refuse("native-rage-action", graph => graph.NativePowers = graph.NativePowers.Concat(new[] { Powers }).ToArray());
            refuse("native-rage-action=order", graph => Array.Reverse(graph.NativePowers));
            refuse("native-rage-action", graph => graph.NativeEndings = graph.NativeEndings.Take(3).ToArray());
            refuse("native-rage-descriptor", graph => graph.NativeDescriptor = graph.UrbanDescriptor = 2);
            refuse("duplicate-cotw-behavior", graph => graph.UrbanTypes = graph.UrbanTypes.Concat(
                new[] { "CallOfTheWild.NewMechanics.FeatureReplacement" }).ToArray());
            refuse("urban-rage-components", graph => graph.UrbanTypes = graph.UrbanTypes.Skip(1).ToArray());
            refuse("urban-rage-actions", graph => graph.SameActions = false);
            refuse("urban-rage-descriptor", graph => graph.UrbanDescriptor = 0);
        }

        internal static void UrbanStatusSaysWhatIsKnown()
        {
            Func<UrbanCotwSurface, string> text = surface => UrbanCotwCompatibilityPolicy.Evaluate(surface, true, true, false, "native-rage-action=x").InteroperabilityStatus;
            const string unverified = "Urban Barbarian is available. Compatibility with this build of Call of the Wild hasn’t been verified.";
            Assertions.Equal("Call of the Wild is optional for Urban Barbarian.", text(UrbanCotwSurface.Absent), "absent");
            Assertions.Equal("Urban Barbarian works with Call of the Wild’s rage abilities.", text(UrbanCotwSurface.Supported), "verified");
            Assertions.Equal(unverified, text(UrbanCotwSurface.Unknown), "present but unverified");
            Assertions.Equal(unverified, text(UrbanCotwSurface.Ambiguous), "present twice");
            Assertions.True(UrbanCotwCompatibilityPolicy.Evaluate(UrbanCotwSurface.Unknown, false, false, false, "native-rage-action=x")
                .Diagnostic.Contains("native-rage-action=x"), "the log names the check");
        }

        /// <summary>A consumer looks again for a bounded time, and at a final answer not at all.</summary>
        internal static void WaitingForAProviderEnds()
        {
            Func<FavoredClassHostState, string, FavoredClassHostDecision> says = (state, reason) => FavoredClassHostDecision.Of(state, reason, null);
            FavoredClassHostDecision start = says(FavoredClassHostState.IncompleteInitialization, "not-started"),
                library = says(FavoredClassHostState.IncompleteInitialization, "library-unassigned"),
                final = says(FavoredClassHostState.UnsupportedBinary, "unverified-behavior:Core.load"), ready = says(FavoredClassHostState.Ready, "host-ready");
            Func<FavoredClassHostWait, FavoredClassHostDecision[], int> looks = (wait, routes) =>
            {
                int count = 0;
                while (count < 1000 && wait.Again(routes)) count++;
                return count;
            };
            var one = new FavoredClassHostWait();
            Assertions.Equal(LiveProvider.StartUpdates, looks(one, new[] { start }), "a provider that never starts");
            Assertions.Equal(FavoredClassHostWait.LibraryUpdates, looks(one, new[] { library }), "then its library, which has its own limit");
            Assertions.Equal(LiveProvider.StartUpdates + FavoredClassHostWait.LibraryUpdates, one.Used, "every look is counted");
            Assertions.False(one.Again(start, library), "and nothing starts over");
            Assertions.Equal(LiveProvider.StartUpdates, looks(new FavoredClassHostWait(), new[] { final, start }), "one route is final and the other is not");
            Assertions.Equal(0, looks(new FavoredClassHostWait(), new[] { final, ready }), "both are final");
            Assertions.True(ToxicantStackRules.MaximumPendingUpdates > LiveProvider.StartUpdates + FavoredClassHostWait.LibraryUpdates,
                "the combined archetype does not give up before the coordinator does");
        }

        /// <summary>
        /// The coordinator and the combined archetype on the same updates, in both orders, with the decisions, the shared wait and
        /// the archetype's own step as the game uses them. A provider starts at a given update, or never (0).
        /// </summary>
        private sealed class Start
        {
            internal int Host = 1, Dependency = 1, Library = 1, Looks, StackLooks, Published, Registered, Offered, DecidedAt, StackDecidedAt;
            internal LiveProviderState HostElse = LiveProviderState.NotReady, DependencyElse = LiveProviderState.NotReady;
            /// <summary>It stops at its first update for a reason of its own; or it never runs.</summary>
            internal bool CoordinatorStops, CoordinatorMissing, StackFirst;
            internal string Reason, StackReason;

            internal string Run()
            {
                var wait = new FavoredClassHostWait();
                bool attached = true, pending = true;
                int waited = 0;
                for (int update = 1; update <= 1000; update++)
                {
                    FavoredClassHostObservation observed = Reported(true, true);
                    observed.HostState = Host > 0 && update >= Host ? LiveProviderState.Ready : HostElse;
                    observed.CallOfTheWildState = Dependency > 0 && update >= Dependency ? LiveProviderState.Ready : DependencyElse;
                    bool library = Library > 0 && update >= Library;
                    var readiness = new FavoredClassHostReadinessObservation { LibraryAssigned = library, LibraryIsLive = library,
                        CoreLoadCompleted = library, CompletionIsLive = library };
                    Action coordinator = () =>
                    {
                        if (!attached || CoordinatorMissing) return;
                        if (!CoordinatorStops)
                        {
                            Looks++;
                            FavoredClassHostDecision race = FavoredClassHostContract.EvaluateRaceHost(FavoredClassHostContract.EvaluateRaceRoute(observed), readiness);
                            if (wait.Again(race)) return;
                            Reason = race.Reason;
                            if (race.IsReady) Published++;
                        }
                        attached = false;
                        DecidedAt = update;
                    };
                    Action stack = () =>
                    {
                        if (!pending) return;
                        FavoredClassHostDecision last = null;
                        if (ToxicantStackRules.StillPending(!attached, ref waited, wait, () =>
                        {
                            StackLooks++;
                            return last = FavoredClassHostContract.EvaluateStackReadiness(FavoredClassHostContract.EvaluateStack(observed), readiness);
                        })) return;
                        pending = false;
                        StackDecidedAt = update;
                        Registered++;
                        StackReason = last.Reason;
                        if (last.IsReady) Offered++;
                    };
                    if (StackFirst) { stack(); coordinator(); } else { coordinator(); stack(); }
                }
                return "looks " + Looks + "+" + StackLooks + ", published " + Published + ", registered " + Registered + ", offered " + Offered +
                    (attached && !CoordinatorMissing || pending ? ", STILL WAITING" : string.Empty);
            }
        }

        internal static void TheRewardsAndTheCombinationShareOneDeadline()
        {
            const int last = LiveProvider.StartUpdates + 1;
            foreach (bool stackFirst in new[] { false, true })
            {
                string order = stackFirst ? " (combination first)" : " (coordinator first)";
                Func<Start, string, string, Start> expect = (start, outcome, text) =>
                {
                    start.StackFirst = stackFirst;
                    Assertions.Equal(outcome, start.Run(), text + order);
                    // A thousand updates ran. Whoever comes second decides with the other, or on the next update.
                    if (!start.CoordinatorMissing && !start.CoordinatorStops)
                        Assertions.Equal(start.DecidedAt + (stackFirst ? 1 : 0), start.StackDecidedAt, text + ": both decide together" + order);
                    return start;
                };
                expect(new Start(), "looks 1+1, published 1, registered 1, offered 1", "both have started");
                expect(new Start { Host = last }, "looks 61+1, published 1, registered 1, offered 1", "the host starts at the last look");
                expect(new Start { Dependency = last }, "looks 61+1, published 1, registered 1, offered 1", "Call of the Wild starts at the last look");
                expect(new Start { Host = 20, Dependency = 45 }, "looks 45+1, published 1, registered 1, offered 1", "the host first, Call of the Wild later");
                expect(new Start { Host = last, Dependency = 7 }, "looks 61+1, published 1, registered 1, offered 1", "Call of the Wild first, the host at the last look");
                expect(new Start { Host = last, Library = last + 2 }, "looks 63+1, published 1, registered 1, offered 1", "and then its library, as late as it may come");
                Start never = expect(new Start { Host = 0 }, "looks 61+1, published 0, registered 1, offered 0", "a host that never starts");
                Assertions.Equal("not-started/not-started", never.Reason + "/" + never.StackReason, "the same reason for both" + order);
                never = expect(new Start { Host = 30, Dependency = 0 }, "looks 61+1, published 0, registered 1, offered 0", "Call of the Wild never starts");
                Assertions.Equal("dependency-not-started/dependency-not-started", never.Reason + "/" + never.StackReason, "names the one that is missing" + order);
                // With the combination first, its look is one update later. It draws on the same looks, and it is over there too.
                Start late = expect(new Start { Host = last + 2 }, "looks 61+1, published 0, registered 1, offered 0", "after the window");
                Assertions.Equal("not-started", late.StackReason, "nobody uses it" + order);
                foreach (LiveProviderState state in new[] { LiveProviderState.Absent, LiveProviderState.Disabled, LiveProviderState.Failed, LiveProviderState.Ambiguous, LiveProviderState.Unreadable })
                {
                    expect(new Start { Host = 5, HostElse = state }, "looks 1+1, published 0, registered 1, offered 0", "a host that is " + state + " is not waited for");
                    expect(new Start { Dependency = 5, DependencyElse = state }, "looks 1+1, published 0, registered 1, offered 0", "Call of the Wild that is " + state + " is not waited for");
                }
                expect(new Start { Host = 30, CoordinatorStops = true }, "looks 0+" + (stackFirst ? 29 : 30) + ", published 0, registered 1, offered 1", "the coordinator stops for a reason of its own, and the combination waits");
                expect(new Start { Host = 0, CoordinatorStops = true }, "looks 0+61, published 0, registered 1, offered 0", "and not longer than the coordinator would");
                expect(new Start { CoordinatorMissing = true }, "looks 0+1, published 0, registered 1, offered 1", "a coordinator that never finishes");
                expect(new Start { Host = 0, CoordinatorMissing = true }, "looks 0+61, published 0, registered 1, offered 0", "a coordinator that never finishes and a host that never starts");
            }
        }

        internal static void OneRunningProviderIsNamed()
        {
            Assembly own = typeof(LocalizedCompatibilityTests).Assembly, other = typeof(Enumerable).Assembly;
            string name = own.GetName().Name;
            Func<LiveProviderEntry> entry = () => new LiveProviderEntry { Id = name, Version = "1", Enabled = true, Loaded = true, Active = true, Assembly = own };
            Action<string, LiveProviderState, string, Action<LiveProviderEntry>, Assembly[]> judge = (text, state, problem, change, loaded) =>
            {
                LiveProviderEntry one = entry();
                change(one);
                LiveProvider live = LiveProvider.Judge(name, new[] { one, new LiveProviderEntry { Id = "Another" } }, loaded);
                Assertions.Equal(state, live.State, text);
                Assertions.Equal(problem, live.Problem, text);
                Assertions.Equal(live.IsReady, live.Assembly != null, text + ": an assembly only when it can be used");
            };
            Assembly[] alone = { other, own };
            judge("running", LiveProviderState.Ready, null, value => { }, alone);
            judge("switched off, still loaded", LiveProviderState.Disabled, "disabled", value => value.Enabled = false, alone);
            judge("its start failed, still loaded", LiveProviderState.Failed, "load-failed", value => value.ErrorOnLoading = true, alone);
            judge("not started yet", LiveProviderState.NotReady, "not-loaded", value => { value.Loaded = value.Active = false; value.Assembly = null; }, new[] { other });
            judge("another file under the ID", LiveProviderState.Ambiguous, "assembly-name:" + other.GetName().Name, value => value.Assembly = other, alone);
            judge("loaded twice", LiveProviderState.Ambiguous, "assembly-count:" + name + "=2", value => { }, new[] { own, own });
            foreach (bool on in new[] { true, false })
            {
                LiveProvider shared = LiveProvider.Judge(name, new[] { new LiveProviderEntry { Id = "Another", Enabled = on, Loaded = on, Active = on, Assembly = own }, entry() }, alone);
                Assertions.Equal("assembly-owners:" + name + "=2", shared.Problem, "a mod under another name owns the same assembly, switched on: " + on);
                Assertions.Equal(LiveProviderState.Ambiguous, shared.State, "so nobody knows who runs it");
            }
            Assertions.Equal(LiveProviderState.Ambiguous, LiveProvider.Unobservable(name, new InvalidOperationException()).State, "the mods cannot be listed");
            Assertions.Equal(LiveProviderState.Absent, LiveProvider.Judge(name, new LiveProviderEntry[0], new[] { other }).State, "not installed");
            LiveProvider orphan = LiveProvider.Judge(name, new LiveProviderEntry[0], alone);
            Assertions.Equal("assembly-without-mod:" + name + "=1", orphan.Problem, "loaded, and no mod owns it");
            Assertions.Equal(LiveProviderState.Ambiguous, orphan.State, "is not absent");
            Assertions.Equal("mod-count:" + name + "=2", LiveProvider.Judge(name, new[] { entry(), entry() }, alone).Problem, "installed twice");
            // An assembly without a file, as a build that cannot be read.
            Assembly made = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("Made"), System.Reflection.Emit.AssemblyBuilderAccess.Run);
            LiveProvider unread = LiveProvider.Judge("Made", new[] { new LiveProviderEntry { Id = "Made", Enabled = true, Loaded = true, Active = true,
                Assembly = made } }, new[] { made });
            Assertions.Equal(LiveProviderState.Unreadable, unread.State, "no readable file");
            Assertions.False(unread.IsReady, "is not used");
        }

        /// <summary>A run that was interrupted has no failures of its own to show. Its verdict must not depend on that.</summary>
        internal static void AnElementalVerdictNeedsItsMeasurements()
        {
            Func<JObject> complete = () =>
            {
                var monk = new JArray();
                for (int investment = 1; investment <= 6; investment++)
                    monk.Add(new JObject { ["investment"] = investment, ["selectable"] = investment % 3 == 0 ? "full" : "partial", ["committed"] = 1,
                        ["grappleCmdDelta"] = investment, ["stunningUsesDelta"] = investment / 3, ["ranks"] = investment / 3 + "/" + (investment - investment / 3) });
                var fighter = new JArray();
                for (int investment = 1; investment <= 3; investment++)
                    fighter.Add(new JObject { ["investment"] = investment, ["selectable"] = "full", ["committed"] = 1, ["bullRushCmdDelta"] = investment });
                return new JObject { ["undineMonk"] = new JObject { ["investments"] = monk }, ["oreadFighter"] = new JObject { ["investments"] = fighter } };
            };
            Func<JToken, string> problems = value => string.Join(", ", ElementalRewardPolicy.ProgressionProblems(value));
            Assertions.Equal(string.Empty, problems(complete()), "six and three investments, all measured");
            string none = "undineMonk: 0 of 6 investments observed, oreadFighter: 0 of 3 investments observed";
            foreach (JToken value in new JToken[] { null, JValue.CreateNull(), new JObject(), new JObject { ["undineMonk"] = null, ["oreadFighter"] = new JObject() } })
            {
                Assertions.Equal(none, problems(value), "never begun");
                Assertions.Equal("not observed", ElementalRewardPolicy.Rows(value), "and says so");
            }
            Action<string, string, Action<JArray>> changed = (text, expected, change) =>
            {
                JObject value = complete();
                change((JArray)value["undineMonk"]["investments"]);
                Assertions.Equal(expected, problems(value), text);
            };
            JObject noMonk = complete();
            noMonk["undineMonk"] = new JObject();
            Assertions.Equal("undineMonk: 0 of 6 investments observed", problems(noMonk), "no menu for the Monk; the Fighter was measured");
            Assertions.True(ElementalRewardPolicy.Rows(noMonk).StartsWith("oreadFighter#1:", StringComparison.Ordinal), "and is still shown");
            changed("stopped after the second", "undineMonk: 2 of 6 investments observed", rows => { while (rows.Count > 2) rows.RemoveAt(2); });
            changed("the third is missing", "undineMonk: 5 of 6 investments observed, undineMonk#3 investment=4 expected 3, undineMonk#3 selectable=partial expected full, undineMonk#3 grappleCmdDelta=4 expected 3, " +
                "undineMonk#4 investment=5 expected 4, undineMonk#4 grappleCmdDelta=5 expected 4, undineMonk#5 investment=6 expected 5, undineMonk#5 selectable=full expected partial, " +
                "undineMonk#5 grappleCmdDelta=6 expected 5, undineMonk#5 stunningUsesDelta=2 expected 1", rows => rows.RemoveAt(2));
            changed("nothing measured at the third", "undineMonk#3 stunningUsesDelta=not observed expected 1", rows => ((JObject)rows[2]).Remove("stunningUsesDelta"));
            changed("no menu at the third", "undineMonk#3 selectable=not observed expected full", rows => rows[2]["selectable"] = null);
            changed("both choices at once", "undineMonk#2 selectable=full+partial expected partial", rows => rows[1]["selectable"] = "full+partial");
            changed("no rank", "undineMonk#2 committed=0 expected 1", rows => rows[1]["committed"] = 0);
            changed("a use too early", "undineMonk#2 stunningUsesDelta=1 expected 0", rows => rows[1]["stunningUsesDelta"] = 1);
            changed("a number in words", "undineMonk#2 grappleCmdDelta=2 expected 2", rows => rows[1]["grappleCmdDelta"] = "2");

            Func<int, JArray> menus = count => new JArray(Enumerable.Range(0, count).Select(index => new JObject { ["class"] = "x", ["offered"] = new JArray() }).ToArray());
            Assertions.Equal(0, ElementalRewardPolicy.MenuProblems(menus(ElementalRewardPolicy.MenuCases)).Length, "every menu opened, also those that offer nothing");
            Assertions.Equal("0 of 10 menus observed", ElementalRewardPolicy.MenuProblems(null).Single(), "never opened");
            Assertions.Equal("9 of 10 menus observed", ElementalRewardPolicy.MenuProblems(menus(9)).Single(), "one short");
            JArray unread = menus(10);
            ((JObject)unread[4]).Remove("offered");
            Assertions.Equal("9 of 10 menus observed", ElementalRewardPolicy.MenuProblems(unread).Single(), "one without an answer");
        }

        /// <summary>The guarded request normally takes no parameters. A refused one leaves the game waiting for the runner's limit.</summary>
        internal static void OnlyTheTwoObserversMayDeclareAPair()
        {
            Func<string, string, bool> accepts = (scenario, json) =>
                DeclaredProviderPolicy.IsDeclaration(scenario, json == null ? null : JObject.Parse(json));
            foreach (string observer in new[] { RuntimeTestScenarioCatalog.ObserveFavoredClassContract, RuntimeTestScenarioCatalog.ObserveFavoredClassHostDefects })
            {
                Assertions.True(accepts(observer, "{\"providerBuild\":\"equivalent\"}"), observer + " with a rebuilt pair");
                Assertions.True(accepts(observer, "{\"providerBuild\":\"reference\"}"), observer + " with the reference pair");
                foreach (string refused in new[] { null, "{}", "{\"providerBuild\":\"trusted\"}", "{\"providerBuild\":true}",
                    "{\"providerBuild\":\"equivalent\",\"save\":\"x\"}", "{\"provider\":\"equivalent\"}" })
                    Assertions.False(accepts(observer, refused), observer + " with " + (refused ?? "no parameters"));
            }
            Assertions.False(accepts("disposable-favored-class-grit", "{\"providerBuild\":\"equivalent\"}"), "another scenario");
        }

        private static void Expect(FavoredClassHostDecision decision, string reason)
        {
            Assertions.Equal(FavoredClassHostState.UnsupportedBinary, decision.State, reason + ": " + decision);
            Assertions.Equal(reason, decision.Reason, "the reason");
        }
    }
}
