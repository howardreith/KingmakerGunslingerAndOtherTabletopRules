using System;

namespace KingmakerGunslinger.ElementalRaces
{
    internal static class ElementalTreacherousPolicy
    {
        internal const int RadiusFeet = 10;
        internal static int DurationMinutes(int totalLevel) { return Math.Max(1, totalLevel); }
        internal static bool Eligible(bool legalGroundContact, bool touchReachable,
            bool lineOfEffect, bool continuousGroundPath)
        {
            return legalGroundContact && touchReachable && lineOfEffect && continuousGroundPath;
        }
        internal const string Description = "Once per rest, as a standard action, touch the ground or a floor. The surface shifts into difficult terrain in a 10-foot radius for 1 minute per character level.";
    }
}
