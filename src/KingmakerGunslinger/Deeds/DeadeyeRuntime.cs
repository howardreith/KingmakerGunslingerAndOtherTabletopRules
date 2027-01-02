using System;
using System.Runtime.CompilerServices;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Diagnostics;
using KingmakerGunslinger.Misfires;
using KingmakerGunslinger.Blueprints;

namespace KingmakerGunslinger.Deeds
{
    internal static class DeadeyeRuntime
    {
        private static readonly DeadeyeService Service = new DeadeyeService();
        private static readonly ConditionalWeakTable<RuleAttackRoll, DeadeyeDecision>
            Decisions = new ConditionalWeakTable<RuleAttackRoll, DeadeyeDecision>();

        internal static void BeforeAttackRoll(RuleAttackRoll attackRoll)
        {
            if (DeadShotRuntime.IsProbe(attackRoll)) return;
            if (attackRoll == null) return;
            try
            {
                DeadeyeBlueprintSet blueprints = BlueprintBootstrap.Deadeye;
                UnitEntityData initiator = attackRoll.Initiator;
                UnitEntityData target = attackRoll.Target;
                if (blueprints == null || initiator == null || target == null ||
                    initiator.Descriptor == null) return;
                UnitDescriptor descriptor = initiator.Descriptor;
                if (descriptor.HasFact(blueprints.ArmedMarker))
                    descriptor.RemoveFact(blueprints.ArmedMarker);
                var intent = DeadeyeIntentRuntime.Unpaid(descriptor);
                if (intent != null)
                {
                    Resolve(attackRoll, descriptor, intent);
                    return;
                }
                // Armed and paid for before the price moved to the shot: two range increments, and no second price.
                var armedBuff = BuffScan.First(descriptor.Buffs, blueprints.ArmedBuff);
                if (armedBuff == null) return;

                FirearmMarkerSnapshot marker = FirearmMarkerLookup.ReadFromRuleEvent(attackRoll);
                // The shot spends nothing: arming was paid at activation.
                DeadeyeDecision decision = Service.Evaluate(new DeadeyeRequest(
                    true, marker.IsExactFirearm, marker.MarkerCount, marker.Definition,
                    Rules.FirearmRangeBandRuntime.EdgeMeters(initiator, target),
                    Rules.EffectiveFirearmRangeRuntime.GetBonusFeet(attackRoll)));

                // The native persisted marker applies to the next firearm attack only.
                // Non-firearm actions leave it armed; any exact firearm shot consumes it.
                if (!marker.IsExactFirearm) return;
                if (!FirearmMisfireRuntime.IsEligibleAttack(attackRoll)) return;
                // A target that moved beyond the paid reach is shot at without Deadeye, which stays armed.
                if (decision.Status == DeadeyeStatus.BeyondPaidReach) return;
                descriptor.Buffs.RemoveFact(armedBuff);
                if (decision.UsesTouchArmorClass)
                {
                    lock (Decisions) { Decisions.Add(attackRoll, decision); }
                }
                DeadeyeRuntimeDiagnostics.Record(decision);
            }
            catch (Exception exception)
            {
                DeadeyeRuntimeDiagnostics.RecordFault(exception);
                ModContext context;
                if (ModContext.TryGet(out context))
                    context.Logger.Failure("deadeye", "attack.failed",
                        "Deadeye failed closed before firearm AC selection.", exception);
            }
        }

        /// <summary>
        /// The next direct shot of an early firearm uses Deadeye, hit or miss, and pays for its own range. Reactions, cones, other
        /// weapons and rolls that fire no round leave it armed. Steady Aim has already settled this roll's increment, from the grit
        /// the shooter had before this payment.
        /// </summary>
        private static void Resolve(RuleAttackRoll roll, UnitDescriptor shooter, Kingmaker.UnitLogic.Buffs.Buff intent)
        {
            if (DeadeyeIntentRuntime.IsReaction(roll) || !FirearmMisfireRuntime.IsEligibleAttack(roll)) return;
            Rules.FirearmRangeBand band = Rules.FirearmRangeBandRuntime.Of(roll);
            if (band == null) return;
            DeadeyeShotQuote quote = DeadeyeIntentRuntime.Price(shooter, band);
            // The discharge step has refused this shot already. It is never made as an ordinary one instead.
            if (!quote.Affordable) return;
            shooter.Buffs.RemoveFact(intent);
            GritPayment.Pay(shooter, BlueprintBootstrap.GunslingerClass.Grit.Resource, TrueGritDeed.Deadeye, quote.Cost);
            var decision = new DeadeyeDecision(band.Number > 1 ? DeadeyeStatus.Eligible : DeadeyeStatus.WithinFirstIncrement, band.Number);
            if (decision.UsesTouchArmorClass)
                lock (Decisions) { Decisions.Add(roll, decision); }
            DeadeyeRuntimeDiagnostics.Record(decision);
            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Info("deadeye", "shot.paid", "unit=" + shooter.Unit.CharacterName + ";increment=" + band.Number + ";grit=" +
                    quote.Grit + ";paid=" + quote.Cost.EffectiveCost + ";signature=" + quote.Cost.SignatureApplied);
        }

        /// <summary>
        /// The reach of a shot that was paid for when Deadeye was armed: two printed increments, as when it was bought. Null without one.
        /// </summary>
        internal static double? PaidReachMeters(UnitEntityData shooter, Firearms.FirearmDefinition definition)
        {
            if (shooter == null || shooter.Descriptor == null || definition == null || DeadeyeIntentRuntime.Paid(shooter.Descriptor) == null)
                return null;
            return definition.RangeIncrementFeet * DeadeyeService.PaidIncrements * Rules.FirearmArmorClassService.MetersPerFoot;
        }

        internal static bool IsAuthorized(RuleAttackRoll attackRoll)
        {
            if (attackRoll == null) return false;
            lock (Decisions)
            {
                DeadeyeDecision decision;
                return Decisions.TryGetValue(attackRoll, out decision) &&
                    decision.UsesTouchArmorClass;
            }
        }
    }
}
