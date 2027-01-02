using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Diagnostics;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.GunChemist;
using KingmakerGunslinger.Misfires;
using KingmakerGunslinger.Rules;

namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// Fires both rounds of one double-barreled firearm at one target. Both rounds are spent in one change of the item before the
    /// first roll. Each shot then goes through the same discharge, misfire, infusion and hit handling as any other shot, with the
    /// condition the firearm had before either of them, and the misfires are settled once at the end.
    /// </summary>
    internal static class FireBothRuntime
    {
        private sealed class Volley
        {
            internal UnitEntityData Shooter;
            internal ItemEntityWeapon Weapon;
            internal FirearmItemStateSnapshot Spent;
            internal FirearmCondition Condition;
            internal readonly SharedMisfire Misfire = new SharedMisfire();
        }

        private sealed class Shot
        {
            internal Volley Volley;
            /// <summary>Both loads as they were, with this shot's barrel next.</summary>
            internal FirearmState Loaded;
            internal OrdnanceDischargeEvaluation Ordnance;
            internal Graveslinger.GhostbaneRecord Ghostbane;
            internal bool Fired;
        }

        private static readonly ConditionalWeakTable<RuleAttackWithWeapon, Shot> Shots = new ConditionalWeakTable<RuleAttackWithWeapon, Shot>();

        /// <summary>Why the selected firearm of this character can't fire both barrels now, or none.</summary>
        internal static FireBothRefusal Evaluate(UnitDescriptor caster, bool automatic, out ExactEquippedFirearmContext firearm)
        {
            string ignored;
            firearm = null;
            if (caster == null || caster.Unit == null || !ExactEquippedFirearmResolver.TryResolveSelected(caster, out firearm, out ignored) || firearm == null)
                return FireBothRefusal.NoFirearm;
            FirearmState state = firearm.Firearm.Repository.State;
            FirearmBarrels barrels = state.Barrels;
            FirearmAttackOrderLedger orders = BrokenSequenceSuppressionRuntime.Orders;
            return FireBothPolicy.Evaluate(true, firearm.Definition.HasTwoBarrels, FirearmUseEligibility.MayFire(caster.Unit),
                firearm.EffectiveCondition == FirearmCondition.Wrecked, state.LoadedRounds,
                barrels != null && (IsCone(barrels.First) || IsCone(barrels.Second)),
                barrels == null ? 0 : GunChemistRuntime.LiveInfusions(firearm.Weapon), GunChemistRuntime.InfusedShotSpent(caster.Unit), automatic,
                automatic && (orders.IsSuppressed(caster.Unit, firearm.Weapon) || orders.RequiresOrder(caster.Unit, firearm.Weapon)));
        }

        private static bool IsCone(AmmunitionId round)
        {
            return round != null && round == ReloadAmmunitionProfileCatalog.DragonsBreathCartridge.LoadedAmmunition;
        }

        /// <summary>The order's own firearm, by the same rule as the single-shot deeds.</summary>
        internal static FireBothRefusal Evaluate(AbilityData ability, out ExactEquippedFirearmContext firearm)
        {
            firearm = null;
            if (ability == null) return FireBothRefusal.NoFirearm;
            using (DualPistolCommandScope.Enter(ability))
                return Evaluate(ability.Caster, Reloading.AutomaticReloadScope.Active, out firearm);
        }

        /// <summary>The firearm this order would fire, or null.</summary>
        internal static ItemEntityWeapon SelectedWeapon(AbilityData ability)
        {
            string ignored;
            ExactEquippedFirearmContext firearm;
            using (DualPistolCommandScope.Enter(ability))
                return ExactEquippedFirearmResolver.TryResolveSelected(ability.Caster, out firearm, out ignored) && firearm != null ? firearm.Weapon : null;
        }

        internal static bool Execute(AbilityExecutionContext context, UnitEntityData target)
        {
            if (context == null || context.Caster == null || target == null) throw new ArgumentNullException("context");
            UnitEntityData shooter = context.Caster;
            ExactEquippedFirearmContext firearm;
            FireBothRefusal refusal = Evaluate(context.Ability, out firearm);
            if (refusal != FireBothRefusal.None)
            {
                Log("fire-both.refused", "unit=" + shooter.CharacterName + ";reason=" + refusal);
                return false;
            }

            ItemEntityWeapon weapon = firearm.Weapon;
            // The target may have moved after the order was given. An armed Steady Aim helps only one of the two shots.
            FirearmRangeBand range = FirearmRangeBandRuntime.Measure(shooter, target, weapon, 0);
            if (range != null && !range.InRange)
            {
                FirearmUseEligibility.Refused(shooter, "fire-both-range", FirearmRangeText.OutOfRange(range), false);
                return false;
            }
            string price;
            if (Deeds.DeadeyeIntentRuntime.RefusesShot(shooter, target, weapon, out price))
            {
                FirearmUseEligibility.Refused(shooter, "deadeye-price", price, false);
                return false;
            }
            FirearmState before = firearm.Firearm.Repository.State;
            var volley = new Volley { Shooter = shooter, Weapon = weapon, Condition = firearm.EffectiveCondition };
            var shots = new[] { before.NextBarrel, 1 - before.NextBarrel }.Select(barrel => new Shot
            {
                Volley = volley, Loaded = FirearmStateMachine.SelectBarrel(before, barrel),
                Ordnance = GunChemistRuntime.EvaluateBarrel(shooter, weapon, barrel),
                Ghostbane = Graveslinger.GhostbaneRuntime.Loaded(weapon, FirearmStateMachine.SelectBarrel(before, barrel))
            }).ToArray();
            volley.Spent = FirearmRuntimeState.Service.Transition(weapon, current =>
            {
                if (current != before) throw new InvalidOperationException("The firearm changed before both barrels were fired.");
                return FirearmState.WithBarrels(null, before.Condition);
            });
            Log("fire-both.committed", "unit=" + shooter.CharacterName + ";item=" + weapon.Blueprint.name + ";target=" + target.CharacterName +
                ";before=[" + before + "];after=[" + volley.Spent.Repository.State + "]");
            try
            {
                foreach (Shot shot in shots)
                {
                    var attack = new RuleAttackWithWeapon(shooter, target, weapon, FireBothPolicy.AttackPenalty) { Reason = context };
                    Shots.Add(attack, shot);
                    Graveslinger.GhostbaneRuntime.Fired(attack, shot.Ghostbane);
                    // A failure in one shot never keeps the other round in its barrel.
                    try { context.TriggerRule(attack); }
                    catch (Exception exception) { Fault("fire-both.shot-failed", "One of the two shots failed. Its round is spent.", exception); }
                    if (!shot.Fired) Log("fire-both.shot-not-made", "barrel=" + (shot.Loaded.NextBarrel + 1) + ";item=" + weapon.Blueprint.name);
                }
            }
            finally
            {
                // Empty barrels hold no infusion, whatever happened to the shots.
                GunChemistRuntime.DropLostInfusions(weapon);
                try { volley.Misfire.Settle(); }
                catch (Exception exception) { Fault("fire-both.misfire-failed", "The misfire of these shots was not applied to the firearm.", exception); }
            }
            return true;
        }

        /// <summary>The discharge step of a shot whose round is already spent. False for every other attack.</summary>
        internal static bool TryDischarge(RuleAttackRoll roll)
        {
            Shot shot = Of(roll);
            if (shot == null) return false;
            if (shot.Fired) return true;
            shot.Fired = true;
            Volley volley = shot.Volley;
            try
            {
                AmmunitionId fired = shot.Loaded.LoadedAmmunition;
                FirearmLastBarrel.Note(volley.Weapon, shot.Loaded);
                OrdnanceInfusionRecord live = GunChemistRuntime.CommitShot(roll, volley.Weapon, shot.Ordnance);
                FirearmAttackPreview.Record(roll, live != null, shot.Loaded.LoadedRounds, 0);
                CartridgeResolutionRuntime.RegisterDischarge(roll, volley.Weapon, fired);
                if (!FirearmMisfireRuntime.TryRegisterEligibleAttack(roll, volley.Weapon, volley.Spent, volley.Condition, fired,
                        GunChemistRuntime.MisfireAdjustment(roll.Initiator, live, fired, volley.Spent.Definition.Kind)))
                    FirearmDischargeRuntime.ForceMiss(roll);
            }
            catch (Exception exception)
            {
                FirearmDischargeRuntime.ForceMiss(roll);
                Fault("fire-both.discharge-failed", "A shot could not be prepared and misses. Its round is spent.", exception);
            }
            return true;
        }

        /// <summary>Keeps a misfire's consequence until both shots are resolved. False for every other attack, which settles at once.</summary>
        internal static bool Defer(RuleAttackRoll roll, Action settle)
        {
            Shot shot = Of(roll);
            if (shot == null) return false;
            shot.Volley.Misfire.Add(settle);
            return true;
        }

        private static Shot Of(RuleAttackRoll roll)
        {
            Shot shot;
            return roll != null && roll.RuleAttackWithWeapon != null && Shots.TryGetValue(roll.RuleAttackWithWeapon, out shot) ? shot : null;
        }

        private static void Log(string name, string detail)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Info("firearms", name, detail);
        }

        private static void Fault(string name, string message, Exception exception)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Failure("firearms", name, message, exception);
        }
    }
}
