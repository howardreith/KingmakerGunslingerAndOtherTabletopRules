using System;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Rules
{
    /// <summary>
    /// Measures a direct firearm shot once, when its attack roll begins, so that its penalty, armor class, Deadeye and combat log
    /// agree even if a unit moves while the shot resolves. Cones and other weapons have no band.
    /// </summary>
    internal static class FirearmRangeBandRuntime
    {
        private static readonly ConditionalWeakTable<RuleAttackRoll, FirearmRangeBand> Bands =
            new ConditionalWeakTable<RuleAttackRoll, FirearmRangeBand>();

        internal static double EdgeMeters(UnitEntityData shooter, UnitEntityData target)
        {
            return FirearmRangeBandPolicy.EdgeMeters(shooter.DistanceTo(target), shooter.Corpulence, target.Corpulence);
        }

        /// <summary>The band of a shot with this exact item, or null when the item isn't an early firearm.</summary>
        internal static FirearmRangeBand Measure(UnitEntityData shooter, UnitEntityData target, ItemEntityWeapon weapon, int bonusFeet)
        {
            FirearmDefinition definition;
            if (shooter == null || target == null || !ExactEquippedFirearmResolver.TryReadDefinition(weapon, out definition) ||
                !FirearmRangeBandPolicy.Applies(definition)) return null;
            return FirearmRangeBandPolicy.Measure(definition, bonusFeet, shooter.DistanceTo(target), shooter.Corpulence, target.Corpulence);
        }

        /// <summary>Called after Steady Aim has settled this roll's increment, before anything reads its band.</summary>
        internal static void BeforeAttackRoll(RuleAttackRoll roll)
        {
            if (roll == null || roll.Weapon == null) return;
            try
            {
                if (!ExactEquippedFirearmResolver.IsMarkedFirearm(roll.Weapon) ||
                    Scatter.ScatterVolleyRuntime.ShouldBypassOrdinaryDischarge(roll)) return;
                FirearmRangeBand band = Measure(roll.Initiator, roll.Target, roll.Weapon, EffectiveFirearmRangeRuntime.GetBonusFeet(roll));
                if (band != null) lock (Bands) { Bands.Remove(roll); Bands.Add(roll, band); }
            }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context))
                    context.Logger.Failure("firearms", "range.measure-failed", "The shot has no measured range and takes no range penalty.", exception);
            }
        }

        /// <summary>Kingmaker has no range penalty of its own. Each direct shot takes this one once, whatever the armor class it targets.</summary>
        [HarmonyPatch(typeof(RuleCalculateAttackBonus), "OnTrigger")]
        private static class RangePenalty
        {
            private static void Prefix(RuleCalculateAttackBonus __instance, RulebookEventContext context)
            {
                try
                {
                    if (context == null || __instance.Weapon == null) return;
                    // The rule that is calculating this bonus: the event directly below it on the game's own stack.
                    var roll = context.PreviousEvent as RuleAttackRoll;
                    if (roll == null || !ReferenceEquals(roll.Initiator, __instance.Initiator) ||
                        !ReferenceEquals(roll.Target, __instance.Target) || !ReferenceEquals(roll.Weapon, __instance.Weapon)) return;
                    FirearmRangeBand band = Of(roll);
                    if (band != null && band.AttackPenalty != 0) __instance.AddBonus(band.AttackPenalty, null);
                }
                catch (Exception exception)
                {
                    ModContext mod;
                    if (ModContext.TryGet(out mod))
                        mod.Logger.Failure("firearms", "range.penalty-failed", "This shot takes no range penalty.", exception);
                }
            }
        }

        internal static FirearmRangeBand Of(RuleAttackRoll roll)
        {
            FirearmRangeBand band;
            if (roll == null) return null;
            lock (Bands) { return Bands.TryGetValue(roll, out band) ? band : null; }
        }
    }
}
