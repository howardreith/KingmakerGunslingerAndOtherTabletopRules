using System;
using System.Collections.Generic;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.Utility;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Recovery;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// Gunsmith — Clear Misfire. The order binds the exact item chosen when it is given, through the established
    /// command binding (<see cref="DualPistolActionBinding"/>: the chosen Broken pistol with two pistols, the sole pistol, or
    /// the single firearm recorded at the order). Availability and execution use that bound item; an order whose item is
    /// no longer held is cancelled before it acts, so nothing is spent. One ordnance use is spent and the actual Broken
    /// state is repaired to Normal with its loaded rounds and identity preserved; the infusion layer is a separate
    /// enchantment and is untouched. Any failed mutation restores the state and the use.
    /// </summary>
    internal static class ClearMisfireRuntime
    {
        private static long _cleared;
        internal static long Cleared { get { return System.Threading.Interlocked.Read(ref _cleared); } }

        /// <summary>Evaluates for an order (its bound or recorded item) or, without one, for the current action target.</summary>
        internal static ClearMisfireStatus Evaluate(AbilityData order, UnitDescriptor caster,
            out ExactEquippedFirearmContext firearm)
        {
            firearm = null;
            string reason;
            ItemEntityWeapon chosen = order == null ? null :
                DualPistolActionBinding.BoundTo(order) ?? DualPistolActionBinding.OrderedFirearm(order);
            bool resolved;
            if (chosen != null)
                resolved = caster != null && ExactEquippedFirearmResolver.TryResolveItem(caster, chosen, out firearm, out reason);
            else
                resolved = caster != null && ExactEquippedFirearmResolver.TryResolveActionTarget(caster,
                    candidate => candidate.Firearm.Repository.State.Condition == FirearmCondition.Broken, out firearm, out reason);
            return ClearMisfirePolicy.Decide(GunChemistRuntime.IsGunChemist(caster), resolved,
                resolved ? firearm.Firearm.Repository.State.Condition : FirearmCondition.Normal,
                GunChemistRuntime.UsesRemaining(caster));
        }

        internal static ClearMisfireStatus Evaluate(UnitDescriptor caster, out ExactEquippedFirearmContext firearm)
        {
            return Evaluate(null, caster, out firearm);
        }

        internal static ClearMisfireStatus Execute(UnitDescriptor caster)
        {
            return Execute(null, caster);
        }

        internal static ClearMisfireStatus Execute(AbilityData order, UnitDescriptor caster)
        {
            ExactEquippedFirearmContext firearm;
            ClearMisfireStatus status = Evaluate(order, caster, out firearm);
            if (status != ClearMisfireStatus.Allowed) return status;
            var store = new FirearmItemRepairStateStore(FirearmRuntimeState.Service, firearm.Weapon);
            FirearmState before = store.Read();
            bool spent = false;
            try
            {
                OrdnancePoolSettlement.Debit(caster, ClearMisfirePolicy.OrdnanceCost);
                spent = true;
                FirearmState after = FirearmStateMachine.Repair(before);
                store.Replace(before, after);
                if (store.Read() != after)
                    throw new InvalidOperationException("The cleared firearm did not retain its repaired state.");
                FirearmConditionCombatLog.Publish(firearm.Firearm.ItemDisplayName, before.Condition, after.Condition,
                    "Gunsmith");
            }
            catch
            {
                FirearmState current = FirearmRuntimeState.Service.GetOrCreate(firearm.Weapon).Repository.State;
                if (current != before) FirearmRuntimeState.Service.Set(firearm.Weapon, before);
                if (spent) caster.Resources.Restore(GunChemistRuntime.Blueprints.Resource, ClearMisfirePolicy.OrdnanceCost);
                throw;
            }
            System.Threading.Interlocked.Increment(ref _cleared);
            GunChemistRuntime.ReconcileModes(caster);
            // Past the rollback boundary: Normal releases the misfire locks; nothing is ordered or fired here.
            Firing.BrokenSequenceSuppressionRuntime.OnCommittedRecovery(firearm.Weapon);
            GunChemistRuntime.Log("gunsmith.cleared", "unit=" + caster.CharacterName + ";item=" + firearm.Weapon.Blueprint.name +
                ";loaded=" + before.LoadedRounds + ";usesLeft=" + GunChemistRuntime.UsesRemaining(caster));
            return status;
        }
    }

    [Serializable]
    public sealed class ClearMisfireAbilityLogic : AbilityCustomLogic, IAbilityAvailabilityProvider
    {
        [NonSerialized] private ClearMisfireStatus _status = ClearMisfireStatus.NoFirearm;

        public bool IsAvailableFor(AbilityData ability)
        {
            ExactEquippedFirearmContext ignored;
            _status = ability == null || ability.Caster == null ? ClearMisfireStatus.NoFirearm :
                ClearMisfireRuntime.Evaluate(ability, ability.Caster, out ignored);
            return _status == ClearMisfireStatus.Allowed;
        }

        public string GetReason() { return ClearMisfirePolicy.Reason(_status); }

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            if (context != null && context.Caster != null)
            {
                try { ClearMisfireRuntime.Execute(context.Ability, context.Caster.Descriptor); }
                catch (Exception exception)
                {
                    ModContext mod;
                    if (ModContext.TryGet(out mod)) mod.Logger.Failure("gun-chemist", "gunsmith.failed",
                        "Clear Misfire failed; the firearm and the ordnance use were restored.", exception);
                }
            }
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }
    }
}
