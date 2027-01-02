using System;
using Kingmaker.RuleSystem.Rules;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Diagnostics;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Misfires;
using KingmakerGunslinger.Gunsmithing;
using Kingmaker.Items;

namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// Kingmaker adapter that consumes one round at the beginning of the exact
    /// RuleAttackRoll for a marked firearm. Empty, wrecked, or untrustworthy firearms
    /// are forced to miss without touching inventory ammunition.
    /// </summary>
    internal static class FirearmDischargeRuntime
    {
        private static readonly ReferenceEventGate EventGate = new ReferenceEventGate();
        private static readonly FirearmDischargeService Service = new FirearmDischargeService();

        internal static void BeforeAttackRoll(object ruleEvent)
        {
            if (ruleEvent == null)
            {
                return;
            }

            RuleAttackRoll attackRoll = ruleEvent as RuleAttackRoll;
            if (attackRoll == null)
            {
                FirearmDischargeRuntimeDiagnostics.RecordIgnored(
                    "The patched rule event was not a RuleAttackRoll.");
                return;
            }

            // Nothing below applies to an attack without a firearm, and it remembers no such attack.
            if (IsNoFirearm(attackRoll)) return;

            if (DeniedUse(attackRoll)) return;

            if (Deeds.DeadShotRuntime.ShouldBypassDischarge(attackRoll) ||
                Scatter.ScatterVolleyRuntime.ShouldBypassOrdinaryDischarge(attackRoll))
            {
                return;
            }

            if (!EventGate.TryMark(ruleEvent))
            {
                FirearmDischargeRuntimeDiagnostics.RecordDuplicate();
                return;
            }

            // Both rounds of Fire Both Barrels are spent before its first roll.
            if (FireBothRuntime.TryDischarge(attackRoll)) return;

            bool recognizedFirearm = false;
            try
            {
                FirearmMarkerSnapshot marker = FirearmMarkerLookup.ReadFromRuleEvent(ruleEvent);
                if (!marker.IsExactFirearm)
                {
                    FirearmDischargeRuntimeDiagnostics.RecordNoFirearm(marker.HasWeapon);
                    return;
                }

                recognizedFirearm = true;
                object weapon;
                if (!FirearmMarkerLookup.TryResolveWeapon(ruleEvent, out weapon) || weapon == null)
                {
                    throw new InvalidOperationException(
                        "A marked firearm attack did not expose its concrete runtime weapon item.");
                }

                FirearmItemStateSnapshot before;
                string rejection;
                if (!FirearmRuntimeState.Service.TryGetOrCreate(
                    weapon,
                    out before,
                    out rejection))
                {
                    throw new InvalidOperationException(rejection);
                }

                ItemEntityWeapon exactWeapon = weapon as ItemEntityWeapon;
                if (exactWeapon == null)
                    throw new InvalidOperationException(
                        "The exact marked firearm was not an ItemEntityWeapon.");
                BatteredFirearmUseDecision use =
                    new BatteredFirearmRuntimeUseResolver().Evaluate(
                        exactWeapon, attackRoll.Initiator,
                        before.Repository.State.Condition, 0);
                if (before.Repository.State.LoadedAmmunition ==
                    Ammunition.ReloadAmmunitionProfileCatalog.DragonsBreathCartridge.LoadedAmmunition)
                {
                    // Backstop: a Dragon's Breath load never fires as an ordinary shot by any route; nothing is consumed.
                    ForceMiss(attackRoll);
                    FirearmUseEligibility.Refused(attackRoll.Initiator, "dragons-breath-backstop",
                        GunChemist.CartridgeResolutionRuntime.DragonsBreathRouteReason, false);
                    return;
                }
                Rules.FirearmRangeBand range = FirearmReachRuntime.NextShot(attackRoll.Initiator, attackRoll.Target, exactWeapon);
                if (range != null && !range.InRange)
                {
                    // The target left the last range increment after the order began. The round and every armed effect stay.
                    ForceMiss(attackRoll);
                    FirearmUseEligibility.Refused(attackRoll.Initiator, "out-of-range", Rules.FirearmRangeText.OutOfRange(range), false);
                    return;
                }
                string price;
                if (!Deeds.DeadeyeIntentRuntime.IsReaction(attackRoll) &&
                    Deeds.DeadeyeIntentRuntime.RefusesShot(attackRoll.Initiator, attackRoll.Target, exactWeapon, out price))
                {
                    // The target moved beyond what the shooter's grit pays for. The round, the grit and Deadeye stay.
                    ForceMiss(attackRoll);
                    FirearmUseEligibility.Refused(attackRoll.Initiator, "deadeye-price", price, false);
                    return;
                }
                GunChemist.OrdnanceDischargeEvaluation ordnance =
                    before.Repository.State.IsEmpty ? null :
                    GunChemist.GunChemistRuntime.EvaluateShot(attackRoll.Initiator, exactWeapon, attackRoll);
                if (ordnance != null && ordnance.Decision ==
                    GunChemist.OrdnanceDischargeDecision.WithheldRoundAllowance)
                {
                    // The wielder's one live infused discharge this round was already made: the shot is
                    // withheld before it fires, so the item keeps its round and its infusion.
                    ForceMiss(attackRoll);
                    GunChemist.GunChemistRuntime.Withheld(attackRoll.Initiator, exactWeapon);
                    return;
                }
                Graveslinger.GhostbaneRecord ghostbane = Graveslinger.GhostbaneRuntime.Loaded(exactWeapon, before.Repository.State);
                FirearmDischargeResult result = Service.Evaluate(
                    before.Repository.State, use.EffectiveCondition);
                if (result.Status == FirearmDischargeStatus.Fired)
                {
                    FirearmItemStateSnapshot after = FirearmRuntimeState.Service.Transition(
                        weapon,
                        current =>
                        {
                            if (current != result.Before)
                            {
                                throw new InvalidOperationException(
                                    "The firearm state changed between discharge inspection and commit.");
                            }

                            return result.After;
                        });
                    if (after.Repository.State != result.After)
                    {
                        throw new InvalidOperationException(
                            "The loaded-round discharge transition did not verify after commit.");
                    }
                    FirearmLastBarrel.Note(weapon, result.Before);
                    Graveslinger.GhostbaneRuntime.Fired(attackRoll.RuleAttackWithWeapon, ghostbane);

                    GunChemist.OrdnanceInfusionRecord live =
                        GunChemist.GunChemistRuntime.CommitShot(attackRoll, exactWeapon, ordnance);
                    FirearmAttackPreview.Record(attackRoll, live != null, result.Before.LoadedRounds, result.After.LoadedRounds);
                    GunChemist.CartridgeResolutionRuntime.RegisterDischarge(attackRoll, exactWeapon,
                        before.Repository.State.LoadedAmmunition);
                    if (!FirearmMisfireRuntime.TryRegisterEligibleAttack(
                            attackRoll,
                            weapon,
                            after,
                            result.EffectiveCondition,
                            before.Repository.State.LoadedAmmunition,
                            GunChemist.GunChemistRuntime.MisfireAdjustment(attackRoll.Initiator, live,
                                before.Repository.State.LoadedAmmunition, after.Definition.Kind)))
                    {
                        // The round has already discharged. Fail the unresolved attack
                        // closed rather than allowing a hit without misfire evaluation.
                        ForceMiss(attackRoll);
                    }
                }
                else
                {
                    ForceMiss(attackRoll);
                }

                FirearmDischargeRuntimeDiagnostics.Record(
                    result,
                    before.ItemDisplayName);
                LogDecision(result, before);
            }
            catch (Exception exception)
            {
                if (recognizedFirearm)
                {
                    ForceMiss(attackRoll);
                }

                FirearmDischargeRuntimeDiagnostics.RecordFault(
                    exception,
                    recognizedFirearm);
                LogFault(exception, recognizedFirearm);
            }
        }

        private static bool IsNoFirearm(RuleAttackRoll attackRoll)
        {
            try
            {
                FirearmMarkerSnapshot marker = FirearmMarkerLookup.ReadFromRuleEvent(attackRoll);
                if (marker.IsExactFirearm) return false;
                FirearmDischargeRuntimeDiagnostics.RecordNoFirearm(marker.HasWeapon);
                return true;
            }
            catch (Exception)
            {
                // The ordinary path reads it again and records the fault.
                return false;
            }
        }

        /// <summary>
        /// Backstop for the player firearm use rule: a shot by a character without the grit class feature that reached
        /// the attack roll by any route misses without consuming a round. The order routes refuse it earlier.
        /// </summary>
        private static bool DeniedUse(RuleAttackRoll attackRoll)
        {
            try
            {
                if (FirearmUseEligibility.MayFire(attackRoll.Initiator) ||
                    !FirearmMarkerLookup.ReadFromRuleEvent(attackRoll).IsExactFirearm) return false;
                ForceMiss(attackRoll);
                FirearmUseEligibility.Refused(attackRoll.Initiator, "discharge-backstop",
                    FirearmUsePolicy.DeniedMessage(attackRoll.Initiator == null ? null : attackRoll.Initiator.CharacterName,
                        null), false);
                return true;
            }
            catch (Exception exception)
            {
                // Not yet established as a refused firearm shot: the ordinary discharge enforcement continues.
                LogFault(exception, false);
                return false;
            }
        }

        internal static void ForceMiss(RuleAttackRoll attackRoll)
        {
            if (attackRoll == null)
            {
                return;
            }

            // RuleAttackRoll evaluates AutoHit before AutoMiss. Clearing AutoHit is
            // therefore required for an empty firearm to fail even on auto-hit attacks.
            attackRoll.AutoHit = false;
            attackRoll.AutoMiss = true;
        }

        private static void LogDecision(
            FirearmDischargeResult result,
            FirearmItemStateSnapshot firearm)
        {
            ModContext context;
            if (!ModContext.TryGet(out context))
            {
                return;
            }

            context.Logger.Info(
                "firearms",
                result.Status == FirearmDischargeStatus.Fired
                    ? "attack.round-consumed"
                    : "attack.forced-miss",
                result + "; item=" + firearm.ItemDisplayName +
                "; itemBlueprint=" + firearm.ItemBlueprintName);
        }

        private static void LogFault(Exception exception, bool recognizedFirearm)
        {
            ModContext context;
            if (ModContext.TryGet(out context))
            {
                context.Logger.Failure(
                    "firearms",
                    "attack.enforcement-failed",
                    recognizedFirearm
                        ? "Loaded-round attack enforcement failed for a marked firearm; the attack was forced to miss."
                        : "Attack enforcement inspection failed before a firearm was established; the native attack was left unchanged.",
                    exception);
            }
        }
    }
}
