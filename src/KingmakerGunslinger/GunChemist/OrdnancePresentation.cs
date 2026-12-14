using System.Globalization;
using KingmakerGunslinger.Diagnostics;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>Player-facing Gun Chemist combat-log lines (wording validated; names are not).</summary>
    internal static class OrdnancePresentation
    {
        internal static PlayerCombatLogLine Delivery(string shooter, string target, string firearm, int dice, int bonus,
            int applied)
        {
            string formula = dice.ToString(CultureInfo.InvariantCulture) + "d6" + (bonus == 0 ? string.Empty :
                (bonus > 0 ? "+" : "-") + System.Math.Abs(bonus).ToString(CultureInfo.InvariantCulture));
            return PlayerCombatLogLine.Compose(
                "{0}'s alchemical ordnance from {1} burns {2} for " +
                applied.ToString(CultureInfo.InvariantCulture) + " fire damage (" + formula + ").",
                shooter ?? "Someone", firearm ?? "a firearm", target ?? "the target");
        }

        /// <summary>A converted infusion's direct hit: its own damage kind and die, or the rider it carries instead.</summary>
        internal static PlayerCombatLogLine ConvertedDelivery(string shooter, string target, string firearm,
            OrdnanceConversion conversion, int dice, int bonus, int applied)
        {
            if (conversion == null || conversion.Code == OrdnanceModifierCodes.Unmodified)
                return Delivery(shooter, target, firearm, dice, bonus, applied);
            if (!conversion.DealsAlchemicalDamage)
                return PlayerCombatLogLine.Compose(
                    "{0}'s alchemical ordnance from {1} strikes {2} with " + conversion.Title + ".",
                    shooter ?? "Someone", firearm ?? "a firearm", target ?? "the target");
            string formula = dice.ToString(CultureInfo.InvariantCulture) + "d" +
                conversion.DieSides.ToString(CultureInfo.InvariantCulture) + (bonus == 0 ? string.Empty :
                (bonus > 0 ? "+" : "-") + System.Math.Abs(bonus).ToString(CultureInfo.InvariantCulture));
            return PlayerCombatLogLine.Compose(
                "{0}'s alchemical ordnance from {1} (" + conversion.Title + ") hits {2} for " +
                applied.ToString(CultureInfo.InvariantCulture) + " " + KindWord(conversion.Damage) + " damage (" +
                formula + ").",
                shooter ?? "Someone", firearm ?? "a firearm", target ?? "the target");
        }

        internal static string KindWord(OrdnanceDamageKind kind)
        {
            switch (kind)
            {
                case OrdnanceDamageKind.Acid: return "acid";
                case OrdnanceDamageKind.Force: return "force";
                case OrdnanceDamageKind.Holy: return "holy";
                default: return "fire";
            }
        }
    }
}
