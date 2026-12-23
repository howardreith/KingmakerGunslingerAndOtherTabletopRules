using System.Globalization;
using KingmakerGunslinger.Diagnostics;

namespace KingmakerGunslinger.GunChemist
{
    internal enum ContactCue { None, Fire, Acid, Force, Holy, Dispelling, Choking, Blinding, Tanglefoot, Curse, Burning }

    internal static class OrdnanceCuePolicy
    {
        internal static ContactCue Contact(int code, int flags, int applied, DispelOutcome dispel)
        {
            if (OrdnanceConversionDamage.ExchangesDamage(flags))
                return dispel == DispelOutcome.Removed ? ContactCue.Dispelling : ContactCue.None;
            if (code == OrdnanceModifierCodes.Choking) return ContactCue.Choking;
            if (applied <= 0) return ContactCue.None;
            switch (code)
            {
                case OrdnanceModifierCodes.Acid: return ContactCue.Acid;
                case OrdnanceModifierCodes.Force: return ContactCue.Force;
                case OrdnanceModifierCodes.Holy: return ContactCue.Holy;
                case OrdnanceModifierCodes.Blinding: return ContactCue.Blinding;
                case OrdnanceModifierCodes.Tanglefoot: return ContactCue.Tanglefoot;
                case OrdnanceModifierCodes.Explosive: return ContactCue.Burning;
                case OrdnanceModifierCodes.CurseDeterioration:
                case OrdnanceModifierCodes.CurseFeebleBody:
                case OrdnanceModifierCodes.CurseIdiocy:
                case OrdnanceModifierCodes.CurseWeakness: return ContactCue.Curse;
                default: return ContactCue.Fire;
            }
        }
    }

    internal enum DispelOutcome { None, Unavailable, NoEligibleEffect, Failed, Removed }

    /// <summary>Player-facing Gun Chemist combat-log lines (wording validated; names are not).</summary>
    internal static class OrdnancePresentation
    {
        internal static PlayerCombatLogLine Delivery(string shooter, string target, string firearm, int dice, int bonus,
            int applied, int gear = 0)
        {
            string formula = dice.ToString(CultureInfo.InvariantCulture) + "d6" + (bonus == 0 ? string.Empty :
                (bonus > 0 ? "+" : "-") + System.Math.Abs(bonus).ToString(CultureInfo.InvariantCulture));
            return PlayerCombatLogLine.Compose(
                "{0}'s alchemical ordnance from {1} burns {2} for " +
                applied.ToString(CultureInfo.InvariantCulture) + " fire damage (" + formula + ")" + Gear(gear) + ".",
                shooter ?? "Someone", firearm ?? "a firearm", target ?? "the target");
        }

        /// <summary>A converted infusion's direct hit: its own damage kind and die, or the rider it carries instead.</summary>
        internal static PlayerCombatLogLine ConvertedDelivery(string shooter, string target, string firearm,
            OrdnanceConversion conversion, int dice, int bonus, int applied, DispelOutcome dispel, string rider, int gear = 0)
        {
            if (dispel != DispelOutcome.None)
            {
                string result = dispel == DispelOutcome.Removed ? "removed one effect" :
                    dispel == DispelOutcome.NoEligibleEffect ? "found no spell to dispel" :
                    dispel == DispelOutcome.Failed ? "failed to remove an effect" : "could not attempt a dispel";
                string paired = conversion == null || conversion.Code == OrdnanceModifierCodes.Unmodified ? "" :
                    conversion.Code != OrdnanceModifierCodes.Blinding ? " Also used " + conversion.Title + "." :
                    rider == "saved" ? " The target saved against Blinding Bomb." :
                    rider != null && rider.IndexOf(':') > 0 &&
                    !rider.EndsWith(":refused", System.StringComparison.Ordinal) ? " The flash blinds the target." :
                    " The flash fails to blind the target.";
                return PlayerCombatLogLine.Compose("{0}'s Dispelling Bomb from {1} against {2} " + result + "." + paired,
                    shooter ?? "Someone", firearm ?? "a firearm", target ?? "the target");
            }
            if (conversion == null || conversion.Code == OrdnanceModifierCodes.Unmodified)
                return Delivery(shooter, target, firearm, dice, bonus, applied, gear);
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
                formula + ")" + Gear(gear) + ".",
                shooter ?? "Someone", firearm ?? "a firearm", target ?? "the target");
        }

        private static string Gear(int applied)
        {
            return applied <= 0 ? string.Empty : ", plus " + applied.ToString(CultureInfo.InvariantCulture) +
                " damage from bomb gear";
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
