using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Compatibility;
using KingmakerGunslinger.FavoredClass;
using KingmakerGunslinger.GunChemist;
using KingmakerGunslinger.UrbanBarbarian;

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
                HostModInstalled = true, HostModEnabled = true, HostModVersion = "1.3.1", HostAssemblyLoaded = true,
                HostAssemblyName = "ZFavoredClass", CallOfTheWildAssemblyLoaded = true,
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
                FavoredClassHostObservation unreadable = Reported(true, true);
                unreadable.HostFileSha256 = "unavailable";
                Expect(route(unreadable), "binary-sha256");
                unreadable = Reported(false, true);
                unreadable.CallOfTheWildFileSha256 = "unavailable";
                Expect(route(unreadable), "dependency-sha256");
                FavoredClassHostObservation disabled = Reported(true, true);
                disabled.HostModEnabled = false;
                Assertions.Equal(FavoredClassHostState.Disabled, route(disabled).State, "a disabled host stays disabled");
                FavoredClassHostObservation alone = Reported(true, true);
                alone.CallOfTheWildAssemblyLoaded = false;
                Expect(route(alone), "dependency-not-loaded");
                FavoredClassHostObservation twice = Reported(true, true);
                twice.BindingProblem = "assembly-count:CallOfTheWild=2";
                Expect(route(twice), "provider-binding");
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
            FavoredClassHostObservation member = Reported(true, true);
            member.MissingMember = "Core.favored_hp";
            Expect(FavoredClassHostContract.EvaluateBinary(member), "required-member");
            Assertions.True(FavoredClassHostContract.EvaluateStack(member).IsReady, "a missing bonus member does not concern the stack");
        }

        internal static void VerifiedCodeStillNeedsAFinishedHost()
        {
            FavoredClassHostDecision binary = FavoredClassHostContract.EvaluateBinary(Reported(true, true));
            Func<FavoredClassHostReadinessObservation> finished = () => new FavoredClassHostReadinessObservation {
                LibraryAssigned = true, CoreLoadCompleted = true, FavoredClassSelectionPresent = true };
            FavoredClassHostDecision host = FavoredClassHostContract.EvaluateHost(binary, finished());
            Assertions.True(host.IsReady && host.Detail.StartsWith("equivalent-build;", StringComparison.Ordinal), "ready, and labeled");
            FavoredClassHostReadinessObservation stray = finished();
            stray.GraphProblem = "class abca4797366d4df0831a418eee39069a";
            Assertions.Equal("unverified-graph", FavoredClassHostContract.EvaluateHost(binary, stray).Reason, "a foreign live object refuses");
            Assertions.True(FavoredClassHostContract.EvaluateRaceHost(FavoredClassHostContract.EvaluateRaceRoute(Reported(true, true)), stray).IsReady,
                "but not Mostly Human access, which does not use the menus");
            stray.CoreLoadCompleted = false;
            Assertions.Equal("core-load-incomplete", FavoredClassHostContract.EvaluateRaceHost(
                FavoredClassHostContract.EvaluateRaceRoute(Reported(true, true)), stray).Reason, "an unfinished host refuses both");
            Assertions.Equal("gunslinger-not-scanned", FavoredClassHostContract.EvaluateGunslinger(host, new FavoredClassHostReadinessObservation {
                GenericHitPointLeafPresent = true, GenericSkillLeavesPresent = true }).Reason, "only the Gunslinger entry is missing");
            FavoredClassHostDecision stack = FavoredClassHostContract.EvaluateStack(Reported(true, true));
            Assertions.Equal("library-unassigned", FavoredClassHostContract.EvaluateStackReadiness(stack, false, false).Reason, "too early");
            Assertions.Equal("core-load-incomplete", FavoredClassHostContract.EvaluateStackReadiness(stack, true, false).Reason,
                "a shared initialization failure still matters");
            Assertions.True(FavoredClassHostContract.EvaluateStackReadiness(stack, true, true).IsReady, "finished");
            Assertions.Equal("binary-sha256", FavoredClassHostContract.EvaluateStackReadiness(
                FavoredClassHostContract.EvaluateStack(Reported(true, false)), true, true).Reason, "readiness never replaces the check");
        }

        internal static void PairTextIsNotIdentity()
        {
            string reason;
            Func<string, string, StackClaims> pair = (name, description) => new StackClaims { IdentityOccupied = true, IdentityEquivalent = true,
                LookupOccupied = true, LookupSame = true, OwnRows = 1, TextProblem = ToxicantStackRules.TextProblem(name, description) };
            foreach (string name in new[] { "Toxicant / Gun Chemist", "毒", "毒药师／火药师" })
                Assertions.Equal(StackPlan.Reuse, ToxicantStackRules.Plan(pair(name, "说明"), true, out reason), "any readable name");
            Assertions.Equal(StackPlan.Conflict, ToxicantStackRules.Plan(pair(" ", "说明"), true, out reason), "nothing to read");
            Assertions.Equal("pair-name-missing", reason, "the name is named");
            ToxicantStackRules.Plan(pair("毒", ""), true, out reason);
            Assertions.Equal("pair-description-missing", reason, "the description is named");
            StackClaims foreign = pair("Toxicant / Gun Chemist", "A toxicant gun chemist");
            foreign.IdentityEquivalent = false;
            Assertions.Equal(StackPlan.Conflict, ToxicantStackRules.Plan(foreign, true, out reason), "the right text on another object");
            Assertions.Equal("identity-occupied", reason, "is still another object");
        }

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
            refuse("native-rage-action=" + Powers, graph => graph.NativePowers[0] = Powers.Replace("+caster-only", string.Empty));
            refuse("native-rage-action=" + Powers, graph => graph.NativePowers[0] = Powers.Replace("+once", string.Empty));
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

        private static void Expect(FavoredClassHostDecision decision, string reason)
        {
            Assertions.Equal(FavoredClassHostState.UnsupportedBinary, decision.State, reason + ": " + decision);
            Assertions.Equal(reason, decision.Reason, "the reason");
        }
    }
}
