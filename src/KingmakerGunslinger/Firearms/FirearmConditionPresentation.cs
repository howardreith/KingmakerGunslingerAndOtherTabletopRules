using System;
using System.Globalization;

namespace KingmakerGunslinger.Firearms
{
    internal static class FirearmConditionPresentation
    {
        internal static string Describe(FirearmCondition condition)
        {
            switch (condition)
            {
                case FirearmCondition.Normal:
                    return "Firearm condition: Normal — ready for ordinary use.";
                case FirearmCondition.Broken:
                    return "Firearm condition: Broken — misfire value increases by 4; an early pistol also takes " +
                        "−2 on attack and damage rolls and threatens a critical hit only on a natural 20, for ×2 damage. " +
                        "It can still fire and reload; Quick Clear or Repair Firearm restores Normal.";
                case FirearmCondition.Wrecked:
                    return "Firearm condition: Wrecked — it cannot fire or reload. " +
                        "Repair Firearm with a reusable Gunsmith's Kit restores Normal.";
                default:
                    throw new ArgumentOutOfRangeException("condition");
            }
        }

        internal static string DescribeQualities(FirearmDefinition definition,
            FirearmState state, int? effective = null, bool dragonsBreath = false)
        {
            if (definition == null) throw new ArgumentNullException("definition");
            if (state == null) throw new ArgumentNullException("state");
            string handedness = definition.Kind == FirearmKind.Pistol ||
                definition.Kind == FirearmKind.Revolver
                    ? "One-Handed" : "Two-Handed";
            string range = definition.HasFixedRangeIncrement
                ? definition.RangeIncrementFeet.ToString(
                    CultureInfo.InvariantCulture) + " ft. Range"
                : "Scatter Cone";
            int misfire = effective ?? Math.Min(FirearmDefinition.MaximumMisfireValue,
                definition.MisfireValue +
                    (state.Condition == FirearmCondition.Broken ? 4 : 0));
            string preview = dragonsBreath ? "Dragon's Breath misfires on a natural 1 on either damage die" :
                (effective.HasValue ? "Misfire " : "Base Misfire ") + misfire.ToString(CultureInfo.InvariantCulture);
            return string.Format(CultureInfo.InvariantCulture,
                "Firearm, {0}, {1}, Capacity {2}, {3}, {4}, Condition: {5}. {6}",
                definition.Era, handedness, definition.Capacity, range,
                preview, state.Condition,
                FirearmPenetrationPresentation.Describe(definition));
        }
    }
}
