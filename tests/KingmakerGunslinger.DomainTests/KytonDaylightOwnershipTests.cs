using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.RuntimeTesting;
using KytonOwnership = KingmakerGunslinger.RuntimeTesting.ExpandedSummoningNativeProfilePolicy.KytonComparisonOwnership;

namespace KingmakerGunslinger.DomainTests
{
    internal static class KytonDaylightOwnershipTests
    {
        internal static void MatchedPhasesStopBeforeForeignClockOrPresentation()
        {
            foreach (string phase in ComparisonPhases())
            {
                var effects = new List<string>();
                bool ownsMode = true;
                var ownership = new KytonOwnership(phase, _ => ownsMode);
                Func<bool> advance = () => ownership.Step(
                    () => effects.Add("clock"), () => { effects.Add("pause-camera"); return true; });
                Assertions.True(advance(), "An owned comparison yields after its clock and presentation step.");
                ownsMode = false;
                AssertModeFailure(phase, () => advance());
                Assertions.True(effects.SequenceEqual(new[] { "clock", "pause-camera" }),
                    "A foreign mode between yields suppresses both the next clock pulse and the observer.");

                effects.Clear();
                ownsMode = true;
                ownership = new KytonOwnership(phase, _ => ownsMode);
                AssertModeFailure(phase, () => ownership.Step(() => { effects.Add("clock"); ownsMode = false; },
                    () => { effects.Add("pause-camera"); return true; }));
                Assertions.True(effects.SequenceEqual(new[] { "clock" }),
                    "A clock callback that loses ownership cannot resume the presentation.");
            }
        }

        internal static void RequiresEstablishedNarrative()
        {
            string mansion = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonMansionDialog;
            string foreign = "4ba4fa75bc6a4fde9bbcc9fc4c8acfa3";
            foreach (string phase in ComparisonPhases())
            {
                bool interior = phase == ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase;
                string expected = interior ? mansion : null;
                int effects = 0;
                Action<bool, string, bool> admit = (controller, dialog, overlayAbsent) =>
                {
                    var ownership = new KytonOwnership(phase, _ =>
                        ExpandedSummoningNativeProfilePolicy.KytonNarrativeAdmitted(phase, controller, dialog, overlayAbsent));
                    ownership.Require("intake");
                    effects++;
                };
                admit(true, expected, !interior);
                AssertModeFailure(phase, () => admit(false, expected, !interior));
                AssertModeFailure(phase, () => admit(true, foreign, true));
                AssertModeFailure(phase, () => admit(true, null, false));
                Assertions.True(effects == 1, "Only the established narrative reaches the pause or startup effect.");
            }
        }

        internal static void RefusesDeferredSetupBeforeAnyEffects()
        {
            foreach (string phase in ComparisonPhases())
            {
                var effects = new List<string>();
                bool owns = true;
                var ownership = new KytonOwnership(phase, _ => owns);
                Func<int> setup = () =>
                {
                    effects.AddRange(new[] { "caster", "entity tick", "pause write" });
                    return 1;
                };
                ownership.Require("intake");
                owns = false;
                AssertModeFailure(phase, () => ownership.BeginSetup(setup));
                Assertions.True(ownership.Interruption == "fixture setup" && effects.Count == 0,
                    "The same setup boundary that calls the production constructor records the phase failure before its effects.");
                owns = true;
                AssertModeFailure(phase, () => ownership.BeginSetup(setup));
                Assertions.True(effects.Count == 0, "A refused setup remains terminal after the original mode returns.");
                new KytonOwnership(phase, _ => owns).BeginSetup(setup);
                Assertions.True(effects.SequenceEqual(new[] { "caster", "entity tick", "pause write" }),
                    "The retained fixture reaches exactly one setup.");
            }
        }

        internal static void ContactLossStopsLaterCapturesAndPoll()
        {
            string phase = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonOutdoorPhase;
            foreach (bool keepFixture in new[] { true, false })
            {
                bool fixture = true, nativeDefault = true;
                var ownership = new KytonOwnership(phase, _ => fixture);
                var effects = new List<string>();
                Action contact = () =>
                {
                    if (ownership.AllowContact(() => nativeDefault))
                        effects.Add("contact capture");
                };
                contact();
                fixture = keepFixture;
                nativeDefault = !keepFixture;
                contact();
                fixture = nativeDefault = true;
                contact();
                AssertModeFailure(phase, () => ownership.Require("weapon-contact follow-through"));
                AssertModeFailure(phase, () => ownership.Step(
                    () => effects.Add("clock"), () => { effects.Add("later camera"); return true; }));
                Assertions.True(ownership.Interruption == (keepFixture ? "weapon-contact native Default" : "weapon-contact fixture") &&
                    effects.SequenceEqual(new[] { "contact capture" }),
                    "The first loss survives mode recovery, suppresses another callback and follow-through, and reaches the phase failure boundary.");
            }
        }

        private static string[] ComparisonPhases() => new[] {
            ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase,
            ExpandedSummoningNativeProfilePolicy.TabletopS4KytonOutdoorPhase,
            ExpandedSummoningNativeProfilePolicy.TabletopS4KytonDaylightIdlePhase };

        private static void AssertModeFailure(string phase, Action advance)
        {
            try { advance(); }
            catch (InvalidOperationException error)
            {
                Assertions.True(error.Message.Contains(phase + " lost its exact native fixture mode"),
                    "The failure sent to the runner's execution receipt identifies the affected phase.");
                return;
            }
            throw new InvalidOperationException("Expected the exact Kyton phase ownership check to refuse.");
        }

        internal static void StopsBeforeUnownedActions()
        {
            var effects = new List<string>();
            var expected = new[] { "camera", "unpause", "capture" };
            for (int completed = 0; completed < expected.Length; completed++)
            {
                effects.Clear();
                bool ownsMode = true;
                using (var iterator = ExpandedSummoningNativeProfilePolicy.AdvanceOwnedKytonDaylight(
                    () => ownsMode, Observe(effects)).GetEnumerator())
                {
                    for (int i = 0; i < completed; i++)
                        Assertions.True(iterator.MoveNext(), "Owned camera or timer step yields normally.");
                    ownsMode = false;
                    Assertions.Throws<InvalidOperationException>(() => iterator.MoveNext(),
                        "Native Default loss interrupts the selected observer before its next effect.");
                }
                var afterLoss = expected.Take(completed).Concat(completed > 0 ? new[] { "cleanup" } : Array.Empty<string>());
                Assertions.True(effects.SequenceEqual(afterLoss), "No later camera, pause write or capture after loss; entered iterator unwinds.");
            }

            effects.Clear();
            ExpandedSummoningNativeProfilePolicy.AdvanceOwnedKytonDaylight(() => true, Observe(effects)).ToArray();
            Assertions.True(effects.SequenceEqual(expected.Concat(new[] { "cleanup" })), "A retained lease permits the whole observer sequence.");
        }

        private static IEnumerable<int> Observe(List<string> effects)
        {
            try
            {
                effects.Add("camera");
                yield return 0;
                effects.Add("unpause");
                yield return 0;
                effects.Add("capture");
            }
            finally { effects.Add("cleanup"); }
        }
    }
}
