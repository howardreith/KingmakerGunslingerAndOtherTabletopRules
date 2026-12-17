using System;

namespace KingmakerGunslinger.Spells.ProtectionFromAlignment
{
    internal static class ProtectionFromAlignmentDescriptions
    {
        internal const string ExistingControlLimitation =
            "It cannot break an existing hold.";

        internal static string SpecificSpell(ProtectionAlignment alignment,
            bool communal)
        {
            return Ward(communal ? "Each affected ally" : "The target", AlignmentName(alignment) + " creatures");
        }

        private static string Ward(string recipient, string foes)
        {
            return recipient + " gains a +2 deflection bonus to AC and a +2 resistance bonus on saves against " +
                foes + ". The ward prevents new charms, domination and similar control by those creatures. " +
                ExistingControlLimitation;
        }

        internal static string GenericSpell(bool communal)
        {
            return "Choose evil, good, law or chaos. " +
                Ward(communal ? "Each affected ally" : "The target", "creatures of the chosen alignment");
        }

        internal static string Buff(ProtectionAlignment alignment)
        {
            return Ward("This creature", AlignmentName(alignment) + " creatures");
        }

        private static string AlignmentName(ProtectionAlignment alignment)
        {
            if (alignment == ProtectionAlignment.Evil) return "evil";
            if (alignment == ProtectionAlignment.Good) return "good";
            if (alignment == ProtectionAlignment.Law) return "lawful";
            if (alignment == ProtectionAlignment.Chaos) return "chaotic";
            throw new ArgumentOutOfRangeException("alignment", alignment,
                "A single protection alignment is required.");
        }

    }
}
