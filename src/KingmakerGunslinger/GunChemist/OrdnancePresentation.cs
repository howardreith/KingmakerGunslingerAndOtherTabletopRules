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
    }
}
