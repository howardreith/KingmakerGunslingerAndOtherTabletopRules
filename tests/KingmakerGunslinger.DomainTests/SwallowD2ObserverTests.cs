using System;
using KmgLoaderCompatHarness;

namespace KingmakerGunslinger.DomainTests
{
    internal static class SwallowD2ObserverTests
    {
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
            bool temporaryGrantPresent = true;
            Action removeGrant = SwallowSaveTerminal.RestoreTemporaryAbility(true,
                () => temporaryGrantPresent = false,
                () => { throw new InvalidOperationException("There was no previous grant."); });
            // The early no-hold exit leaves cleanup to the owning probe's Release.
            CleanupReport earlyRelease = ProbeCleanup.RunAll(new[]
            {
                new System.Collections.Generic.KeyValuePair<string, Action>("temporary reach spell", removeGrant)
            });
            Assertions.False(temporaryGrantPresent, "Early release must remove the temporary grant.");
            Assertions.True(earlyRelease.Restored, "The selected cleanup must report restoration.");

            object prior = new object();
            object current = new object();
            bool priorGrantRemoved = false;
            Action restoreParameters = SwallowSaveTerminal.RestoreTemporaryAbility(false,
                () => priorGrantRemoved = true, () => current = prior);
            restoreParameters();
            Assertions.False(priorGrantRemoved, "An existing ability cannot be removed by probe cleanup.");
            Assertions.True(ReferenceEquals(prior, current), "The exact pre-existing parameter object must be kept.");
        }
    }
}
