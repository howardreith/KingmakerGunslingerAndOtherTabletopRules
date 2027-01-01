using System;
using KingmakerGunslinger.Deeds;

namespace KingmakerGunslinger.DomainTests
{
    internal static class GunslingerDodgeExpiryTests
    {
        // The game's own duration of one round.
        private const double Round = 6d;

        internal static void TwoArmorClassForExactlyOneRound()
        {
            foreach (double step in new[] { 0.016, 0.1, 0.5, 7d })
            {
                TimeSpan start = TimeSpan.FromSeconds(1000), end = start + TimeSpan.FromSeconds(Round);
                int ended = 0;
                bool active = true;
                for (TimeSpan now = start; now < start + TimeSpan.FromSeconds(15); now += TimeSpan.FromSeconds(step))
                {
                    if (active && GunslingerDodgeExpiry.IsDue(end - now, end, now)) { active = false; ended++; }
                    Assertions.Equal(now < end ? 2 : 0, active ? 2 : 0, "the bonus " + (now - start).TotalSeconds + " s after the deed, in steps of " + step);
                }
                Assertions.Equal(1, ended, "ends once");
            }
        }

        internal static void EitherNativeClockEndsIt()
        {
            TimeSpan now = TimeSpan.FromSeconds(1000), later = TimeSpan.FromSeconds(1001), left = TimeSpan.FromSeconds(1);
            Assertions.False(GunslingerDodgeExpiry.IsDue(left, later, now), "time left and an end to come");
            Assertions.True(GunslingerDodgeExpiry.IsDue(TimeSpan.Zero, later, now), "no time left");
            Assertions.True(GunslingerDodgeExpiry.IsDue(TimeSpan.FromSeconds(-1), later, now), "less than none");
            Assertions.True(GunslingerDodgeExpiry.IsDue(left, now, now), "the end is now");
            Assertions.False(GunslingerDodgeExpiry.IsDue(left, now + TimeSpan.FromTicks(1), now), "one tick before the end");
            Assertions.False(GunslingerDodgeExpiry.IsDue(TimeSpan.MaxValue, TimeSpan.MaxValue, TimeSpan.MaxValue), "a buff without an end");
        }
    }
}
