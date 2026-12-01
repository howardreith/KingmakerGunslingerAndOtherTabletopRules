using System;
using KmgLoaderCompatHarness;

namespace KingmakerGunslinger.DomainTests
{
    internal static class SwallowD2ObserverTests
    {
        private sealed class AbilityFixture
        {
            internal object Parameters;
        }

        internal static void CallbackAloneCannotCompleteASave()
        {
            Assertions.True(SwallowSaveTerminal.Complete(true, false, false),
                "Callback with both native flags clear completes.");
            Assertions.False(SwallowSaveTerminal.Complete(true, true, false),
                "A callback cannot hide a pending commit at the deadline.");
            Assertions.False(SwallowSaveTerminal.Complete(true, false, true),
                "A callback cannot hide a pending load at the deadline.");
            Assertions.False(SwallowSaveTerminal.Complete(false, false, false),
                "Clear native flags cannot stand in for a missing callback.");
        }

        internal static void StandardLaneRestoresOwnedAbilityState()
        {
            AbilityFixture installed = null;
            var temporary = new SwallowTemporaryAbility<AbilityFixture, object>(
                () => installed, () => installed = new AbilityFixture(),
                ability =>
                {
                    Assertions.True(ReferenceEquals(ability, installed), "Removal must name the owned ability.");
                    installed = null;
                }, ability => ability.Parameters, (ability, parameters) => ability.Parameters = parameters);
            Assertions.True(ReferenceEquals(temporary.Ability, installed), "Acquisition must install the newly granted ability.");
            // The early no-hold exit leaves cleanup to the owning probe's Release.
            CleanupReport earlyRelease = ProbeCleanup.RunAll(new[]
            {
                new System.Collections.Generic.KeyValuePair<string, Action>("temporary reach spell", temporary.Release)
            });
            Assertions.True(installed == null, "Early release must remove the temporary grant.");
            Assertions.True(earlyRelease.Restored, "The selected cleanup must report restoration.");

            object prior = new object();
            var original = new AbilityFixture { Parameters = prior };
            installed = original;
            var retained = new SwallowTemporaryAbility<AbilityFixture, object>(
                () => installed, () => throw new InvalidOperationException("A new grant would violate ownership."),
                ability => installed = null, ability => ability.Parameters, (ability, parameters) => ability.Parameters = parameters);
            retained.Ability.Parameters = new object();
            retained.Release();
            Assertions.True(ReferenceEquals(original, installed), "A pre-existing grant must survive teardown.");
            Assertions.True(ReferenceEquals(prior, installed.Parameters), "The exact pre-existing parameter object must be kept.");
        }

        internal static void SwallowRequiresObservedOutOfCombatOrder()
        {
            var exit = SwallowReachEdge.CombatExited;
            var enter = SwallowReachEdge.CombatEntered;
            var swallow = SwallowReachEdge.Swallowed;
            Assertions.True(SwallowSaveTerminal.CombatExitPrecedesSwallow(new[] { exit, swallow }),
                "An exit before the matched native promotion qualifies.");
            Assertions.False(SwallowSaveTerminal.CombatExitPrecedesSwallow(new[] { swallow, exit }),
                "A later exit does not qualify an earlier native promotion.");
            Assertions.False(SwallowSaveTerminal.CombatExitPrecedesSwallow(new[] { exit, enter, swallow }),
                "Re-entering combat before promotion invalidates the earlier exit.");
        }

        internal static void RetainedPayloadMustStillBeActiveAndOwned()
        {
            Assertions.True(SwallowSaveTerminal.ActivePayloadPreserved(true, true, true, true),
                "The still-active original owned payload qualifies.");
            Assertions.False(SwallowSaveTerminal.ActivePayloadPreserved(true, false, true, true),
                "An inactive retained payload fails.");
            Assertions.False(SwallowSaveTerminal.ActivePayloadPreserved(true, true, true, false),
                "A foreign payload fails.");
        }
    }
}
