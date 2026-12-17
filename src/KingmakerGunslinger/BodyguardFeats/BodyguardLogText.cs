using KingmakerGunslinger.Diagnostics;

namespace KingmakerGunslinger.BodyguardFeats
{
    internal static class BodyguardLogText
    {
        internal static PlayerCombatLogLine Interception(string protector, string ally, string attacker, bool swiftDebt)
        {
            return PlayerCombatLogLine.Compose(swiftDebt
                ? "In Harm’s Way — {0} spends their next swift action to intercept {1}’s attack on {2}."
                : "In Harm’s Way — {0} intercepts {1}’s attack on {2}.",
                string.IsNullOrWhiteSpace(protector) ? "The protector" : protector.Trim(),
                string.IsNullOrWhiteSpace(attacker) ? "the attacker" : attacker.Trim(),
                string.IsNullOrWhiteSpace(ally) ? "the protected ally" : ally.Trim());
        }
    }
}
