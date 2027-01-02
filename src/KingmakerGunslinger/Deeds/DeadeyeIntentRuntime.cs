using System.Runtime.CompilerServices;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Firing;
using KingmakerGunslinger.Rules;

namespace KingmakerGunslinger.Deeds
{
    /// <summary>
    /// Prices an armed Deadeye from the shooter's own position and stops an order whose shot can't be paid for, before the shot, its
    /// reload or its action. Nothing here spends: DeadeyeRuntime pays when the shot is made.
    /// </summary>
    internal static class DeadeyeIntentRuntime
    {
        private sealed class Refused
        {
            internal Buff Intent;
            internal UnitEntityData Target;
        }

        // The last order that Deadeye stopped, for automatic attacks: they don't try the same shot again and again.
        private static readonly ConditionalWeakTable<UnitEntityData, Refused> Refusals = new ConditionalWeakTable<UnitEntityData, Refused>();

        /// <summary>Deadeye as it is armed now: nothing is paid yet.</summary>
        internal static Buff Unpaid(UnitDescriptor owner)
        {
            return owner == null || DeadeyeIntent.Buff == null ? null : BuffScan.First(owner.Buffs, DeadeyeIntent.Buff);
        }

        /// <summary>Deadeye from a save made when arming it cost 1 grit.</summary>
        internal static Buff Paid(UnitDescriptor owner)
        {
            DeadeyeBlueprintSet blueprints = BlueprintBootstrap.Deadeye;
            return owner == null || blueprints == null ? null : BuffScan.First(owner.Buffs, blueprints.ArmedBuff);
        }

        internal static bool IsArmed(UnitDescriptor owner)
        {
            return Unpaid(owner) != null || Paid(owner) != null;
        }

        internal static DeadeyeShotQuote Price(UnitDescriptor owner, FirearmRangeBand band)
        {
            return DeadeyeCostPolicy.Quote(band, owner.Resources.GetResourceAmount(BlueprintBootstrap.GunslingerClass.Grit.Resource),
                TrueGritRuntime.IsSelected(owner, TrueGritDeed.Deadeye), SignatureDeedRuntime.Ready(owner, TrueGritDeed.Deadeye));
        }

        /// <summary>The price of the next shot with this item at this target, or null while nothing is armed or the item has no range increments.</summary>
        internal static DeadeyeShotQuote Quote(UnitEntityData shooter, UnitEntityData target, ItemEntityWeapon weapon)
        {
            if (shooter == null || target == null || Unpaid(shooter.Descriptor) == null) return null;
            FirearmRangeBand band = FirearmReachRuntime.NextShot(shooter, target, weapon);
            return band == null ? null : Price(shooter.Descriptor, band);
        }

        /// <summary>A reaction isn't the shot that the player armed. It neither uses Deadeye nor pays for it.</summary>
        internal static bool IsReaction(RuleAttackRoll roll)
        {
            return roll != null && roll.RuleAttackWithWeapon != null && roll.RuleAttackWithWeapon.IsAttackOfOpportunity;
        }

        /// <summary>
        /// Whether an order that opens with the held firearm must be refused because its shot can't be paid for. The player is told
        /// the price and can cancel Deadeye.
        /// </summary>
        internal static bool RefusesOrder(UnitEntityData shooter, UnitEntityData target, out string reason)
        {
            return RefusesShot(shooter, target, shooter == null || shooter.Body == null ? null : shooter.GetFirstWeapon(), out reason);
        }

        internal static bool RefusesShot(UnitEntityData shooter, UnitEntityData target, ItemEntityWeapon weapon, out string reason)
        {
            reason = null;
            DeadeyeShotQuote quote = weapon == null ? null : Quote(shooter, target, weapon);
            if (quote == null || quote.Affordable) return false;
            reason = DeadeyeText.Refusal(quote);
            if (!NativeFirearmAttackOrder.SimulatingInput)
            {
                Refused last = Refusals.GetOrCreateValue(shooter);
                last.Intent = Unpaid(shooter.Descriptor);
                last.Target = target;
            }
            return true;
        }

        /// <summary>
        /// Stops an order on its way or about to fire. The engine charges the action only when the command acts, so a stopped order
        /// costs nothing. An order that opens with another weapon is judged only from where that weapon can be used.
        /// </summary>
        internal static bool Stops(UnitCommand command)
        {
            if (command == null || command.Executor == null || command.IsActed || command.IsFinished ||
                Unpaid(command.Executor.Descriptor) == null) return false;
            UnitEntityData shooter = command.Executor, target = command.TargetUnit;
            ItemEntityWeapon weapon;
            bool opens;
            if (target == null || shooter.View == null || target.View == null || !FirstShot(command, out weapon, out opens) ||
                !opens && !command.IsStarted && shooter.DistanceTo(target) > command.ApproachRadius) return false;
            string reason;
            if (!RefusesShot(shooter, target, weapon, out reason)) return false;
            FirearmUseEligibility.Refused(shooter, "deadeye-price", reason, false);
            command.Interrupt(true);
            return true;
        }

        /// <summary>Automatic attacks wait while the shot that Deadeye stopped still can't be paid for.</summary>
        internal static bool HoldsAutomaticAttack(UnitEntityData shooter)
        {
            Refused last;
            if (shooter == null || shooter.Descriptor == null || !Refusals.TryGetValue(shooter, out last) || last.Intent == null) return false;
            if (!ReferenceEquals(last.Intent, Unpaid(shooter.Descriptor)) || last.Target == null || last.Target.View == null)
            {
                last.Intent = null;
                last.Target = null;
                return false;
            }
            DeadeyeShotQuote quote = Quote(shooter, last.Target, shooter.GetFirstWeapon());
            return quote != null && !quote.Affordable;
        }

        private static bool FirstShot(UnitCommand command, out ItemEntityWeapon weapon, out bool opens)
        {
            weapon = null;
            opens = false;
            var attack = command as UnitAttack;
            if (attack != null)
            {
                int first = attack.GetAttackIndex();
                for (int index = first; index < attack.AllAttacks.Count; index++)
                {
                    ItemEntityWeapon item = attack.AllAttacks[index].Hand.MaybeWeapon;
                    if (!HasIncrements(item)) continue;
                    weapon = item;
                    opens = index == first;
                    return true;
                }
                return false;
            }
            var use = command as UnitUseAbility;
            if (use == null || use.Spell == null || use.Spell.Blueprint.Range != AbilityRange.Weapon) return false;
            opens = DoubleBarreledFirearms.IsFireBoth(use.Spell.Blueprint);
            weapon = opens ? FireBothRuntime.SelectedWeapon(use.Spell) : command.Executor.GetFirstWeapon();
            return HasIncrements(weapon);
        }

        private static bool HasIncrements(ItemEntityWeapon item)
        {
            FirearmDefinition definition;
            return Actions.ExactEquippedFirearmResolver.TryReadDefinition(item, out definition) && FirearmRangeBandPolicy.Applies(definition);
        }
    }
}
