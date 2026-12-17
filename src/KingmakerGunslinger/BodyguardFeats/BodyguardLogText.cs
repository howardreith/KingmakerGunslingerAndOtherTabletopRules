using System.Globalization;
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
                Normalize(protector, "The protector"),
                Normalize(attacker, "the attacker"),
                Normalize(ally, "the protected ally"));
        }

        internal static PlayerCombatLogLine Attempt(string protector, string ally, string attacker,
            int naturalRoll, int attackBonus, bool success, int armorClassContribution)
        {
            string result = string.Format(CultureInfo.InvariantCulture, "{0} + {1} = {2} vs AC 10 - {3}.",
                naturalRoll, attackBonus, naturalRoll + attackBonus, success
                    ? "success (+" + armorClassContribution.ToString(CultureInfo.InvariantCulture) + " AC)"
                    : "failed");
            return PlayerCombatLogLine.Compose("Bodyguard: {0} aids {1} against {2}. " + result,
                Normalize(protector, "The protector"), Normalize(ally, "the ally"), Normalize(attacker, "the attacker"));
        }

        internal static PlayerCombatLogLine ImmediateUnavailable(string protector, string reason)
        {
            return PlayerCombatLogLine.Compose("In Harm’s Way — {0} " + Explain(reason),
                Normalize(protector, "The protector"));
        }

        private static string Normalize(string value, string fallback)
        { return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim(); }

        private static string Explain(string reason)
        {
            switch (reason)
            {
                case "protector-flat-footed":
                    return "is flat-footed.";
                case "immediate-debt-pending-next-turn":
                    return "has already used next turn’s swift action.";
                case "immediate-debt-charged-turn":
                    return "has no swift action left this turn.";
                case "swift-action-spent-this-turn":
                    return "has spent this turn’s swift action.";
                case "swift-cooldown-active":
                    return "must wait for a swift action.";
                case "protector-dead":
                    return "is dead.";
                case "protector-unconscious":
                    return "is unconscious.";
                case "protector-incapacitated":
                case "protector-unable-to-act":
                    return "cannot act.";
                default:
                    return "cannot take an immediate action.";
            }
        }
    }
}
