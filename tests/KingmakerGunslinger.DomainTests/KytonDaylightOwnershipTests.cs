using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.RuntimeTesting;

namespace KingmakerGunslinger.DomainTests
{
    internal static class KytonDaylightOwnershipTests
    {
        internal static void MatchedPhasesStopBeforeForeignClockOrPresentation()
        {
            foreach (string phase in new[] { ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase,
                ExpandedSummoningNativeProfilePolicy.TabletopS4KytonOutdoorPhase })
            {
                var effects = new List<string>();
                bool ownsMode = true;
                Func<bool> advance = () => ExpandedSummoningNativeProfilePolicy.StepOwnedKytonComparison(phase,
                    () => ownsMode, () => effects.Add("clock"), () => { effects.Add("pause-camera"); return true; });
                Assertions.True(advance(), "An owned comparison yields after its clock and presentation step.");
                ownsMode = false;
                AssertModeFailure(phase, () => advance());
                Assertions.True(effects.SequenceEqual(new[] { "clock", "pause-camera" }),
                    "A foreign mode between yields suppresses both the next clock pulse and the observer.");

                effects.Clear();
                ownsMode = true;
                AssertModeFailure(phase, () => ExpandedSummoningNativeProfilePolicy.StepOwnedKytonComparison(phase,
                    () => ownsMode, () => { effects.Add("clock"); ownsMode = false; },
                    () => { effects.Add("pause-camera"); return true; }));
                Assertions.True(effects.SequenceEqual(new[] { "clock" }),
                    "A clock callback that loses ownership cannot resume the presentation.");
            }
        }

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
