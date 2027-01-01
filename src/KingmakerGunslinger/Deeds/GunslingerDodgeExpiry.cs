using System;

namespace KingmakerGunslinger.Deeds
{
    /// <summary>
    /// When Gunslinger's Dodge has run out: its native time left is used up, or
    /// its native end has been reached. A buff without an end never runs out.
    /// </summary>
    internal static class GunslingerDodgeExpiry
    {
        internal static bool IsDue(TimeSpan timeLeft, TimeSpan end, TimeSpan now)
        {
            return timeLeft <= TimeSpan.Zero || end != TimeSpan.MaxValue && end <= now;
        }
    }
}
