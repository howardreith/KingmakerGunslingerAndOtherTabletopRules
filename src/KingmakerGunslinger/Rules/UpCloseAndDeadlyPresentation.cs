using KingmakerGunslinger.Diagnostics;

namespace KingmakerGunslinger.Rules
{
    /// <summary>
    /// Player-facing text for Up Close and Deadly (Pistolero playtest repairs, Sprint 2): the ability and feature
    /// description, the armed-state tooltip, and the combat-log lines for a delivery and for a grit award.
    /// </summary>
    internal static class UpCloseAndDeadlyPresentation
    {
        internal const string Description =
            "As a free action, arm your next shot this turn with a one-handed firearm. A scatter shot cannot deliver this " +
            "deed. When the shot resolves, spend 1 grit to deal extra precision damage. The extra damage is 1d6 at 1st " +
            "level, 2d6 at 5th level, 3d6 at 10th level, 4d6 at 15th level, and 5d6 at 20th level. If you miss, you graze " +
            "the target for half the rolled extra damage. This damage stacks with sneak attack and other precision damage " +
            "and is never multiplied on a critical hit. The grit cost cannot be reduced.";

        internal const string ArmedDescription =
            "Your next shot this turn with a one-handed firearm (not a scatter shot) delivers Up Close and Deadly when it " +
            "resolves: spend 1 grit for extra precision damage on a hit, or half the rolled extra damage on a miss. Arming " +
            "it costs no action; it ends at the end of this turn if unused.";

        /// <summary>
        /// The game's log font has no arrow glyph, so grit changes read "2 to 1".
        /// "Up Close and Deadly: Valerie's Pistol hit Kobold Soldier for +2d6 = 7 precision (grit 2 to 1)." A graze shows the
        /// roll and its half; an applied amount below the dealt amount (damage reduction) is shown too.
        /// </summary>
        internal static string DeliveryLine(string actor, string target, string weapon, bool hit, int dice, int rolled,
            int value, int applied, int gritBefore, int gritAfter)
        {
            return Delivery(actor, target, weapon, hit, dice, rolled, value, applied, gritBefore, gritAfter).Text;
        }

        /// <summary>
        /// The delivery line as authored wording plus display names (actor, firearm, target). The names are whatever
        /// the player and the game call them and are never held to the wording rules. The log holds 160 characters:
        /// a line that would be longer drops the firearm's name first ("shot"), and then shortens the longest names.
        /// </summary>
        internal static PlayerCombatLogLine Delivery(string actor, string target, string weapon, bool hit, int dice,
            int rolled, int value, int applied, int gritBefore, int gritAfter)
        {
            string who = string.IsNullOrEmpty(actor) ? "The pistolero" : actor;
            string whom = string.IsNullOrEmpty(target) ? "the target" : target;
            string amount = hit
                ? "hit {2} for +" + dice + "d6 = " + value + " precision"
                : "missed {2}: graze " + dice + "d6 = " + rolled + ", half = " + value;
            string reduced = applied < value ? " (" + applied + " after reduction)" : "";
            string wording = "Up Close and Deadly: {0}'s {1} " + amount + reduced + " (grit " + gritBefore + " to " +
                gritAfter + ").";
            if (!string.IsNullOrEmpty(weapon))
            {
                int unshortened = wording.Length - 9 + who.Length + weapon.Length + whom.Length;
                if (unshortened <= PlayerCombatLogMessagePolicy.HardMaximumLength)
                    return PlayerCombatLogLine.Compose(wording, who, weapon, whom);
            }
            return PlayerCombatLogLine.Compose(wording, who, "shot", whom);
        }

        /// <summary>"Valerie regains 1 grit: killing blow on Kobold Soldier (grit 1 to 2 of 3)."</summary>
        internal static string AwardLine(string actor, string target, bool killingBlow, int before, int after, int maximum)
        {
            return Award(actor, target, killingBlow, before, after, maximum).Text;
        }

        /// <summary>The award line as authored wording plus display names; long names are shortened to fit the log.</summary>
        internal static PlayerCombatLogLine Award(string actor, string target, bool killingBlow, int before, int after,
            int maximum)
        {
            string who = string.IsNullOrEmpty(actor) ? "The gunslinger" : actor;
            string whom = string.IsNullOrEmpty(target) ? "the target" : target;
            return PlayerCombatLogLine.Compose("{0} regains 1 grit: " +
                (killingBlow ? "killing blow on " : "confirmed critical hit on ") + "{1} (grit " + before + " to " + after +
                " of " + maximum + ").", who, whom);
        }
    }
}
