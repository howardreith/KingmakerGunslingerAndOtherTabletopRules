using System;

namespace KingmakerGunslinger.ElementalRaces
{
    /// <summary>Printed Undine breath scaling, independent of class split or spell level.</summary>
    internal static class ElementalBreathPolicy
    {
        internal const int MaximumDamageDice = 5;
        internal const int ConeFeet = 5;
        internal const int SickenedRounds = 3;

        internal static int HalfLevel(int totalLevel)
        {
            return Math.Max(0, totalLevel) / 2;
        }

        internal static int DamageDice(int totalLevel)
        {
            return Math.Min(MaximumDamageDice, HalfLevel(totalLevel));
        }

        internal static int DifficultyClass(int totalLevel, int constitutionModifier)
        {
            return 10 + HalfLevel(totalLevel) + constitutionModifier;
        }

        internal static string Description(bool ooze)
        {
            return ooze ? "Once per rest, as a standard action, breathe a 5-foot cone of slime. It deals 1d4 acid damage per two character levels (maximum 5d4, no damage at 1st level) and sickens creatures for 3 rounds, even if they take no damage. A Reflex save halves the damage and prevents sickness (DC 10 + half your character level + your Constitution modifier)." :
                "Once per rest, as a standard action, breathe a 5-foot cone of acid. It deals 1d8 acid damage per two character levels (maximum 5d8, no damage at 1st level). A Reflex save halves the damage (DC 10 + half your character level + your Constitution modifier).";
        }
    }
}
