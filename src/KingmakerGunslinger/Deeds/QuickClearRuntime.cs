using System;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Recovery;

namespace KingmakerGunslinger.Deeds
{
    internal static class QuickClearRuntime
    {
        private static readonly QuickClearService Policy = new QuickClearService();

        internal static QuickClearDecision Evaluate(UnitDescriptor caster,
            QuickClearMode mode, out ExactEquippedFirearmContext firearm,
            out string reason)
        {
            return Evaluate(caster, mode, null, out firearm, out reason);
        }

        /// <param name="bound">The pistol this command was bound to when created (two pistols), or null.</param>
        internal static QuickClearDecision Evaluate(UnitDescriptor caster,
            QuickClearMode mode, Kingmaker.Items.ItemEntityWeapon bound, out ExactEquippedFirearmContext firearm,
            out string reason)
        {
            firearm = null;
            // With two pistols Quick Clear acts on the chosen pistol (Use Off-Hand Pistol), else the Broken one, main hand
            // first; a command keeps the pistol it was created for.
            bool resolved = bound != null
                ? ExactEquippedFirearmResolver.TryResolveItem(caster, bound, out firearm, out reason)
                : ExactEquippedFirearmResolver.TryResolveActionTarget(caster,
                    candidate => candidate.Firearm.Repository.State.Condition == FirearmCondition.Broken,
                    out firearm, out reason);
            if (!resolved && bound != null) reason = Actions.DualPistolActionBinding.ChosenPistolGone;
            if (!resolved)
                return Policy.Evaluate(new QuickClearRequest(mode, false,
                    FirearmCondition.Normal, false, ReadGrit(caster)));
            // In the current item-state architecture Broken is written only by the
            // misfire transition. Other damage sources never write this token.
            // Quick Clear mutates that actual condition; an ownership-only
            // effective Broken overlay is not a repairable item state.
            QuickClearDecision decision = Policy.Evaluate(new QuickClearRequest(mode,
                true, firearm.Firearm.Repository.State.Condition, true,
                ReadGrit(caster, mode)));
            reason = decision.Status.ToString();
            return decision;
        }

        internal static QuickClearDecision Execute(UnitDescriptor caster,
            QuickClearMode mode)
        {
            return Execute(caster, mode, null);
        }

        internal static QuickClearDecision Execute(UnitDescriptor caster,
            QuickClearMode mode, Kingmaker.Items.ItemEntityWeapon bound)
        {
            ExactEquippedFirearmContext firearm;
            string reason;
            QuickClearDecision decision = Evaluate(caster, mode, bound, out firearm, out reason);
            if (!decision.ShouldRepair) { QuickClearRuntimeDiagnostics.Record(decision); return decision; }
            GunslingerClassBlueprintSet gunslinger = BlueprintBootstrap.GunslingerClass;
            TrueGritDecision trueGrit = TrueGritRuntime.Evaluate(caster,
                TrueGritDeed.QuickClear, decision.GritCost,
                mode == QuickClearMode.Standard);
            bool spent = false;
            FirearmState before = null;
            try
            {
                if (decision.GritCost > 0)
                {
                    caster.Resources.Spend(gunslinger.Grit.Resource,
                        trueGrit.EffectiveCost);
                    spent = true;
                }
                var store = new FirearmItemRepairStateStore(FirearmRuntimeState.Service,
                    firearm.Weapon);
                before = store.Read();
                FirearmState after = FirearmStateMachine.Repair(before);
                store.Replace(before, after);
                FirearmConditionCombatLog.Publish(
                    firearm.Firearm.ItemDisplayName,
                    before.Condition,
                    after.Condition,
                    "Quick Clear");
                QuickClearRuntimeDiagnostics.Record(decision);
            }
            catch
            {
                if (before != null && firearm != null)
                {
                    FirearmState current = FirearmRuntimeState.Service
                        .GetOrCreate(firearm.Weapon).Repository.State;
                    if (current != before)
                        FirearmRuntimeState.Service.Set(firearm.Weapon, before);
                }
                if (spent) caster.Resources.Restore(gunslinger.Grit.Resource,
                    trueGrit.EffectiveCost);
                QuickClearRuntimeDiagnostics.RecordFault();
                throw;
            }
            // POL-01: past the rollback boundary, so the item's committed
            // condition is final. Normal releases its misfire locks; nothing
            // is ordered, targeted or fired here.
            Firing.BrokenSequenceSuppressionRuntime.OnCommittedRecovery(firearm.Weapon);
            return decision;
        }

        private static int ReadGrit(UnitDescriptor caster)
        {
            GunslingerClassBlueprintSet gunslinger = BlueprintBootstrap.GunslingerClass;
            return caster == null || gunslinger == null ? 0 :
                caster.Resources.GetResourceAmount(gunslinger.Grit.Resource);
        }

        private static int ReadGrit(UnitDescriptor caster, QuickClearMode mode)
        {
            int current = ReadGrit(caster);
            int ordinaryCost = mode == QuickClearMode.Move ? 1 : 0;
            return TrueGritRuntime.Evaluate(caster, TrueGritDeed.QuickClear,
                ordinaryCost, mode == QuickClearMode.Standard).Available ?
                Math.Max(1, current) : current;
        }
    }
}
