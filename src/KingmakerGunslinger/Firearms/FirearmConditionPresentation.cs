using System;
using System.Globalization;
using KingmakerGunslinger.Ammunition;

namespace KingmakerGunslinger.Firearms
{
    internal static class FirearmConditionPresentation
    {
        internal static string Describe(FirearmCondition condition, FirearmDefinition definition = null)
        {
            switch (condition)
            {
                case FirearmCondition.Normal:
                    return "Normal";
                case FirearmCondition.Broken:
                    return "Broken. The misfire value increases by 4, or by 2 with the appropriate firearm training." +
                        (definition != null && definition.Era == FirearmEra.Early
                            ? (definition.Kind == FirearmKind.Pistol
                                ? " You take −2 on attack and damage rolls. Critical hits require a natural 20 and deal ×2 damage." : "") +
                              " Another misfire can cause an explosion." : "") +
                        " Use Quick Clear or Clear Misfire, or use Repair Firearm outside combat.";
                case FirearmCondition.Wrecked:
                    return "Wrecked. This firearm cannot fire or reload. To repair it, complete a full rest with a Gunsmith's Kit and a party member who has Gunsmithing.";
                default:
                    throw new ArgumentOutOfRangeException("condition");
            }
        }

        internal static bool HasShot(FirearmState state)
        {
            return !state.IsEmpty && state.LoadedAmmunition != null &&
                state.Condition != FirearmCondition.Wrecked;
        }

        internal static bool HoldsDragonsBreath(FirearmState state)
        {
            return !state.IsEmpty &&
                ReloadAmmunitionProfileCatalog.DragonsBreathCartridge.LoadedAmmunition.Equals(state.LoadedAmmunition);
        }

        internal static string DescribeQualities(FirearmDefinition definition,
            FirearmState state, int? effective = null, FirearmCondition? wielded = null)
        {
            if (definition == null) throw new ArgumentNullException("definition");
            if (state == null) throw new ArgumentNullException("state");
            string handedness = definition.Kind == FirearmKind.Pistol ||
                definition.Kind == FirearmKind.Revolver
                    ? "One-Handed" : "Two-Handed";
            string range = definition.HasFixedRangeIncrement
                ? "Range increment " + definition.RangeIncrementFeet.ToString(
                    CultureInfo.InvariantCulture) + " ft."
                : "Scatter Cone";
            int misfire = effective ?? definition.MisfireValue;
            string preview = HoldsDragonsBreath(state) ? "Dragon’s Breath misfires on a natural 1 on either damage die." :
                (effective.HasValue ? "Misfire" : "Base misfire") +
                (misfire == 0 ? " value 0" : misfire == 1 ? " on a natural 1" :
                    " on a natural 1–" + misfire.ToString(CultureInfo.InvariantCulture));
            // The header describes physical damage and its remedies. Only an
            // ownership penalty belongs beside the wielder's shot estimate.
            string difference = string.Empty;
            if (wielded.HasValue && wielded.Value != state.Condition)
                difference = wielded.Value == FirearmCondition.Wrecked
                    ? "\nThis wielder cannot fire it."
                    : "\nThis firearm counts as Broken for this wielder.";
            return string.Format(CultureInfo.InvariantCulture,
                "{0} firearm · {1} · Capacity {2}\n{3} · {4}{5}",
                definition.Era, handedness, definition.Capacity, range, preview, difference);
        }
    }
}
