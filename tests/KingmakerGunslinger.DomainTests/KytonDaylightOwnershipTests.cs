using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.RuntimeTesting;

namespace KingmakerGunslinger.DomainTests
{
    internal static class KytonDaylightOwnershipTests
    {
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
