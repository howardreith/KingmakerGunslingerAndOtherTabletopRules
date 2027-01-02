using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using Harmony12;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Reloading;
using KingmakerGunslinger.Misfires;
using KingmakerGunslinger.Deeds;

namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// Extends Kingmaker's native full-attack command immediately before each
    /// iterative attack.  At this point Kingmaker has already selected any
    /// replacement target and exposed the exact next PlannedAttack, while
    /// LastAttackRule still identifies the previous completed shot.
    ///
    /// The existing atomic reload transaction runs only when the same exact
    /// firearm is empty and its effective reload action is genuinely Free.
    /// Otherwise the remaining full attack ends before an empty firearm can
    /// create a harmless projectile or consume unrelated action economy.
    ///
    /// A reload that provokes (a supported early pistol while engaged) is made
    /// earlier, when the next attack starts: its reactions are provoked there and
    /// the start waits for them; the reload commits only once they have ended
    /// definitively and the actor can still act, and the shot then proceeds
    /// loaded. A reaction that does not resolve ends the remaining attacks.
    /// </summary>
    internal static class FreeActionFullAttackReloadPatch
    {
        private static long _attempted;
        private static long _succeeded;
        private static long _interrupted;
        private static long _unavailable;
        private static long _failed;

        internal static long Attempted { get { return Interlocked.Read(ref _attempted); } }
        internal static long Succeeded { get { return Interlocked.Read(ref _succeeded); } }
        internal static long Interrupted { get { return Interlocked.Read(ref _interrupted); } }
        internal static long Unavailable { get { return Interlocked.Read(ref _unavailable); } }
        internal static long Failed { get { return Interlocked.Read(ref _failed); } }

        internal static readonly MethodInfo UpdateTargetMethod = AccessTools.Method(typeof(UnitAttack), "UpdateTarget");

        internal static void Install(HarmonyInstance harmony)
        {
            if (harmony == null) throw new ArgumentNullException("harmony");
            MethodInfo target = typeof(UnitAttack).GetMethod("OnAction",
                BindingFlags.Instance | BindingFlags.NonPublic, null,
                Type.EmptyTypes, null);
            MethodInfo prefix = typeof(FreeActionFullAttackReloadPatch).GetMethod(
                "Prefix", BindingFlags.Static | BindingFlags.NonPublic);
            if (target == null || target.ReturnType !=
                    typeof(UnitCommand.ResultType) || prefix == null || UpdateTargetMethod == null)
                throw new MissingMethodException(
                    "Exact UnitAttack.OnAction full-attack boundary was unavailable.");
            harmony.Patch(target, new HarmonyMethod(prefix), null, null);
        }

        /// <summary>What the next iterative attack of a one-firearm full attack needs, from the live state.</summary>
        private sealed class Assessment
        {
            internal ExactEquippedFirearmContext Firearm;
            internal ReloadTestMusketAvailability Availability;
            internal EffectiveReloadAction Action;
            internal FullAttackReloadDecision Decision;
            internal bool DegradedByPrevious;
            internal LightningReloadBlueprintSet Lightning;
        }

        /// <summary>Null when the planned attack is not the exact single equipped firearm.</summary>
        private static Assessment Assess(UnitAttack command)
        {
            RuleAttackWithWeapon previous = command.LastAttackRule;
            AttackHandInfo planned = command.PlannedAttack;
            ItemEntityWeapon previousWeapon = previous == null ? null : previous.Weapon;
            ItemEntityWeapon plannedWeapon = planned == null ? null : planned.Weapon;
            bool sameWeapon = previousWeapon != null && ReferenceEquals(previousWeapon, plannedWeapon);

            ExactEquippedFirearmContext firearm = null;
            string reason;
            bool exactEquipped = plannedWeapon != null &&
                command.Executor != null &&
                command.Executor.Descriptor != null &&
                ExactEquippedFirearmResolver.TryResolve(
                    command.Executor.Descriptor, out firearm, out reason) &&
                ReferenceEquals(firearm.Weapon, plannedWeapon);
            if (!exactEquipped) return null;

            var result = new Assessment { Firearm = firearm };
            // A verified committed degradation of this exact firearm during
            // the previous shot of this command ends the remaining full
            // attack before the next real shot or any associated reload;
            // the misfiring shot itself has already resolved completely.
            object degradedItem;
            if (previous != null && previous.AttackRoll != null &&
                FirearmMisfireRuntime.TryGetCommittedDegradation(
                    previous.AttackRoll, out degradedItem) &&
                ReferenceEquals(degradedItem, plannedWeapon))
            {
                result.DegradedByPrevious = true;
                return result;
            }

            FirearmState currentState = firearm.Firearm.Repository.State;
            bool normalAvailable = !currentState.IsEmpty;
            if (currentState.IsEmpty)
            {
                result.Availability = ReloadTestMusketRuntime.Evaluate(
                    command.Executor.Descriptor, firearm.Weapon.Blueprint,
                    BlueprintBootstrap.BasicAmmunition.BlackPowder,
                    BlueprintBootstrap.BasicAmmunition.LeadBall);
                normalAvailable = result.Availability.IsAvailable && result.Availability.Plan != null &&
                    result.Availability.Plan.Profile.SourceKind != Ammunition.ReloadAmmunitionSourceKind.DragonsBreathCartridge;
                if (result.Availability.Plan != null) result.Action = result.Availability.Plan.Action;
            }
            bool exactAutoUse = command.Executor.AutoUseAbility != null &&
                ReferenceEquals(command.Executor.AutoUseAbility.Blueprint,
                    BlueprintBootstrap.ReloadTestMusketAbility);
            result.Lightning = BlueprintBootstrap.GunslingerClass.LightningReload;
            bool lightningGranted = result.Lightning != null &&
                command.Executor.Descriptor.Abilities.GetAbility(
                    result.Lightning.Ability) != null;
            LightningReloadAvailability lightningAvailability =
                currentState.IsEmpty && normalAvailable &&
                result.Action != EffectiveReloadAction.Free && lightningGranted
                ? LightningReloadRuntime.Evaluate(
                    command.Executor.Descriptor,
                    BlueprintBootstrap.BasicAmmunition.BlackPowder,
                    BlueprintBootstrap.BasicAmmunition.LeadBall,
                    result.Lightning.UsedMarker) : null;
            bool freeLightning = lightningAvailability != null &&
                lightningAvailability.Decision.IsAvailable &&
                lightningAvailability.Decision.Action == LightningReloadAction.Free;
            bool targetAlive = command.Target != null &&
                command.Target.Descriptor != null &&
                command.Target.Descriptor.State != null &&
                !command.Target.Descriptor.State.IsDead;
            result.Decision = FullAttackAutoReloadPolicy.Evaluate(
                true,
                previous != null,
                planned != null,
                sameWeapon,
                targetAlive,
                exactAutoUse,
                normalAvailable,
                result.Action,
                freeLightning,
                currentState,
                firearm.EffectiveCondition);
            return result;
        }

        /// <summary>Whether this ordinary free reload provokes reactions now.</summary>
        private static bool ProvokesNow(UnitAttack command, Assessment assessment)
        {
            return assessment != null && assessment.Decision == FullAttackReloadDecision.Reload &&
                assessment.Availability != null && assessment.Availability.IsAvailable &&
                ReloadTestMusketRuntime.ProvokesHandling(assessment.Availability) &&
                FirearmHandlingProvocation.WouldProvoke(command.Executor);
        }

        private sealed class Waiting
        {
            internal AttackReload Demand;
            internal FirearmHandlingTicket Ticket;
            internal ItemEntityWeapon Weapon;
            internal bool LoadingProvoked;
            internal double Guard;
            // The handling performed before the wait: the hand decision and the exact item a free holster put away.
            internal ReloadHandling Performed;
        }

        private static readonly ConditionalWeakTable<UnitAttack, Waiting> Waits = new ConditionalWeakTable<UnitAttack, Waiting>();

        private static double Now()
        {
            var game = Kingmaker.Game.Instance;
            return game == null || game.TimeController == null ? 0 : game.TimeController.GameTime.TotalSeconds;
        }

        private static bool CanAct(UnitEntityData unit)
        {
            return unit != null && unit.Descriptor != null && !unit.Descriptor.State.IsDead && unit.Descriptor.State.CanAct;
        }

        /// <summary>
        /// The start of a later iterative attack of a one-firearm full attack (called from the native start hook when
        /// the command is not a two-pistol command). A provoking free reload is provoked here and the start waits for its
        /// reactions; it commits only after they end definitively and the actor can still act. Returning false with a
        /// false result ends the remaining attacks (the native command is interrupted).
        /// </summary>
        internal static bool BeforeStartNext(UnitAttack command, bool first, ref bool result)
        {
            if (command == null || first || !command.IsFullAttack || command.Executor == null) return true;
            UnitEntityData actor = command.Executor;
            try
            {
                Waiting waiting;
                if (Waits.TryGetValue(command, out waiting))
                {
                    if (!waiting.Ticket.Resolved && Now() < waiting.Guard && CanAct(actor))
                        return DualFirearmAttackRuntime.Postpone(command, ref result);
                    if (waiting.Ticket.Resolved && waiting.Ticket.Authorizes && !waiting.LoadingProvoked && CanAct(actor))
                    {
                        // The holster's reactions ended: the loading step provokes only if the reload is still legal.
                        Assessment again = Assess(command);
                        if (!ProvokesNow(command, again) || !ReferenceEquals(again.Firearm.Weapon, waiting.Weapon) ||
                            (again.Availability != null && ReloadHandling.Changed(waiting.Performed,
                                again.Availability.HandDecision, again.Availability.OtherHandItem)))
                        {
                            Waits.Remove(command);
                            return End(command, ref result, "full-attack.reload-no-longer-legal", "step=loading");
                        }
                        if (!waiting.Demand.Valid(actor, waiting.Weapon))
                    {
                        Waits.Remove(command);
                        return End(command, ref result, "full-attack.reload-interrupted", "reason=order-changed");
                    }
                    waiting.LoadingProvoked = true;
                        waiting.Ticket = ReloadTestMusketRuntime.ProvokeReload(actor.Descriptor, again.Availability, true);
                        waiting.Guard = Now() + DualFirearmAttackRuntime.ReactionWaitSeconds;
                        if (!waiting.Ticket.Resolved) return DualFirearmAttackRuntime.Postpone(command, ref result);
                    }
                    Waits.Remove(command);
                    if (!waiting.Ticket.Resolved || !waiting.Ticket.Authorizes)
                        return End(command, ref result, "full-attack.reload-reactions-unresolved", "reserved=" + waiting.Ticket.Reserved);
                    if (!CanAct(actor))
                        return End(command, ref result, "full-attack.reload-interrupted", "reason=actor-cannot-act");
                    Assessment final = Assess(command);
                    if (final == null || final.Decision != FullAttackReloadDecision.Reload || final.Availability == null ||
                        !final.Availability.IsAvailable || !ReferenceEquals(final.Firearm.Weapon, waiting.Weapon))
                        return End(command, ref result, "full-attack.reload-no-longer-legal", "step=commit");
                    return Commit(command, final, "resolved", ref result, waiting.Demand, waiting.Performed);
                }

                // Only a supported early pistol's reload provokes, and only while the actor is engaged.
                AttackHandInfo next = command.PlannedAttack;
                if (next == null || !ExactEquippedFirearmResolver.IsEarlyPistol(next.Weapon) ||
                    !FirearmHandlingProvocation.WouldProvoke(actor)) return true;
                // The native start checks the target first (and replaces a dead one); decide for the target the shot uses.
                if (!(bool)UpdateTargetMethod.Invoke(command, null)) return true;
                Assessment assessment = Assess(command);
                if (assessment == null || assessment.DegradedByPrevious || !ProvokesNow(command, assessment)) return true;
                Interlocked.Increment(ref _attempted);
                var demand = new AttackReload(command, assessment.Firearm.Weapon);
            bool holster = ReloadTestMusketRuntime.NeedsHolster(assessment.Availability);
                FirearmHandlingTicket ticket = holster
                    ? ReloadTestMusketRuntime.ProvokeHolster(actor.Descriptor, assessment.Availability)
                    : ReloadTestMusketRuntime.ProvokeReload(actor.Descriptor, assessment.Availability, true);
                if (ticket.Reserved == 0 && !holster)
                    // No foe could react: the reload commits now without provoking again.
                    return Commit(command, assessment, "none-reserved", ref result, demand);
                Waits.Remove(command);
                Waits.Add(command, new Waiting
                {
                    Demand = demand, Ticket = ticket, Weapon = assessment.Firearm.Weapon, LoadingProvoked = !holster,
                    Performed = ReloadHandling.From(assessment.Availability),
                    Guard = Now() + DualFirearmAttackRuntime.ReactionWaitSeconds
                });
                Log("full-attack.reload-awaiting-reactions", "weapon=" + assessment.Firearm.Firearm.ItemDisplayName +
                    ";reserved=" + ticket.Reserved + ";holster=" + holster);
                return DualFirearmAttackRuntime.Postpone(command, ref result);
            }
            catch (Exception exception)
            {
                Interlocked.Increment(ref _failed);
                Waits.Remove(command);
                ModContext context;
                if (ModContext.TryGet(out context))
                    context.Logger.Failure("reload", "full-attack.reload-failed",
                        "The provoking reload before an iterative firearm attack failed; the remaining full attack ended before an empty shot.",
                        exception);
                return End(command, ref result, "full-attack.reload-failed", "stage=start");
            }
        }

        private static bool Commit(UnitAttack command, Assessment assessment, string reactions, ref bool result,
            AttackReload demand, ReloadHandling performed = null)
        {
            FirearmReloadResult reload = ReloadTestMusketRuntime.Commit(command.Executor.Descriptor,
                BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall,
                assessment.Availability, performed ?? ReloadHandling.From(assessment.Availability), demand);
            if (!reload.Succeeded)
                return End(command, ref result, "full-attack.reload-unavailable", "result=" + reload);
            Interlocked.Increment(ref _succeeded);
            if (!GunChemist.GunChemistRuntime.CanFirePlanned(command, assessment.Firearm.Weapon))
            {
                result = false;
                return false;
            }
            Log("full-attack.reload-applied",
                "weapon=" + assessment.Firearm.Firearm.ItemDisplayName +
                ";kind=" + assessment.Firearm.Definition.Kind +
                ";rounds=" + reload.RoundsLoaded +
                ";action=" + assessment.Action +
                ";source=normal;reactions=" + reactions +
                ";nextAttackContinues=true");
            return true;
        }

        private static bool End(UnitAttack command, ref bool result, string eventName, string detail)
        {
            result = false;
            Interlocked.Increment(ref _interrupted);
            FirearmAttackPreview.ExplainStop(command);
            Log(eventName, detail + ";remainingFullAttackEnded=true;" + FirearmAttackPreview.Detail(command));
            return false;
        }

        private static bool Prefix(UnitAttack __instance,
            ref UnitCommand.ResultType __result)
        {
            if (__instance == null || !__instance.IsFullAttack)
                return true;

            bool recognizedFirearm = false;
            try
            {
                Assessment assessment = Assess(__instance);
                if (assessment == null) return true;
                recognizedFirearm = true;
                ExactEquippedFirearmContext firearm = assessment.Firearm;

                if (assessment.DegradedByPrevious)
                {
                    EndRemainingAttacks(__instance, ref __result,
                        "full-attack.ended-after-committed-break",
                        "weapon=" + firearm.Firearm.ItemDisplayName +
                        ";kind=" + firearm.Definition.Kind);
                    return false;
                }

                FullAttackReloadDecision decision = assessment.Decision;
                ReloadTestMusketAvailability availability = assessment.Availability;
                EffectiveReloadAction action = assessment.Action;

                // The round left in the second barrel can be an infused one past this round's limit: it stays in its barrel.
                if (decision == FullAttackReloadDecision.ContinueLoaded &&
                    !GunChemist.GunChemistRuntime.CanFirePlanned(__instance, firearm.Weapon))
                {
                    EndRemainingAttacks(__instance, ref __result, "full-attack.ended-before-infused-repeat",
                        "weapon=" + firearm.Firearm.ItemDisplayName);
                    return false;
                }

                if (decision == FullAttackReloadDecision.None ||
                    decision == FullAttackReloadDecision.ContinueLoaded)
                    return true;

                if (decision == FullAttackReloadDecision.EndFullAttack)
                {
                    EndRemainingAttacks(__instance, ref __result,
                        "full-attack.ended-before-empty-shot",
                        "weapon=" + firearm.Firearm.ItemDisplayName +
                        ";kind=" + firearm.Definition.Kind +
                        ";condition=" + firearm.EffectiveCondition +
                        ";reloadAction=" + action);
                    return false;
                }

                Interlocked.Increment(ref _attempted);
                if (!availability.IsAvailable)
                {
                    Interlocked.Increment(ref _unavailable);
                    EndRemainingAttacks(__instance, ref __result,
                        "full-attack.reload-unavailable",
                        "weapon=" + firearm.Firearm.ItemDisplayName +
                        ";kind=" + firearm.Definition.Kind +
                        ";reason=" + availability.Reason);
                    return false;
                }

                if (decision == FullAttackReloadDecision.Reload && ProvokesNow(__instance, assessment))
                {
                    // A provoking reload resolves its reactions at the attack's start; one still needed here (the actor
                    // became engaged after this attack started) is not committed before its reactions.
                    EndRemainingAttacks(__instance, ref __result,
                        "full-attack.reload-needs-reactions",
                        "weapon=" + firearm.Firearm.ItemDisplayName +
                        ";kind=" + firearm.Definition.Kind);
                    return false;
                }

                var demand = new AttackReload(__instance, firearm.Weapon);
                FirearmReloadResult result = decision == FullAttackReloadDecision.LightningReload
                    ? LightningReloadRuntime.ExecuteInline(__instance.Executor, firearm.Weapon,
                        BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall,
                        assessment.Lightning.UsedMarker, true, demand)
                    : ReloadTestMusketRuntime.Execute(__instance.Executor.Descriptor,
                        BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall,
                        assessment.Availability, true, demand);
                if (!result.Succeeded)
                    throw new InvalidOperationException(
                        "Free-action full-attack reload was rejected: " + result);

                Interlocked.Increment(ref _succeeded);
                if (!GunChemist.GunChemistRuntime.CanFirePlanned(__instance, firearm.Weapon))
                {
                    __result = UnitCommand.ResultType.Success;
                    return false;
                }
                Log("full-attack.reload-applied",
                    "weapon=" + firearm.Firearm.ItemDisplayName +
                    ";kind=" + firearm.Definition.Kind +
                    ";rounds=" + result.RoundsLoaded +
                    ";action=" + action +
                    ";source=" + (decision == FullAttackReloadDecision.LightningReload
                        ? "lightning" : "normal") +
                    ";nextAttackContinues=true");
                return true;
            }
            catch (Exception exception)
            {
                Interlocked.Increment(ref _failed);
                ModContext context;
                if (ModContext.TryGet(out context))
                    context.Logger.Failure("reload",
                        "full-attack.reload-failed",
                        "The free reload before an iterative firearm attack failed; the remaining full attack ended before an empty shot.",
                        exception);
                if (recognizedFirearm)
                {
                    __result = UnitCommand.ResultType.Success;
                    Interlocked.Increment(ref _interrupted);
                    return false;
                }
                return true;
            }
        }

        internal static bool ApplyForRuntimeTest(UnitAttack command,
            out UnitCommand.ResultType result)
        {
            result = UnitCommand.ResultType.None;
            return Prefix(command, ref result);
        }

        private static void EndRemainingAttacks(UnitAttack command,
            ref UnitCommand.ResultType result, string eventName, string detail)
        {
            result = UnitCommand.ResultType.Success;
            Interlocked.Increment(ref _interrupted);
            FirearmAttackPreview.ExplainStop(command);
            Log(eventName, detail + ";remainingFullAttackEnded=true;" + FirearmAttackPreview.Detail(command));
        }

        private static void Log(string eventName, string message)
        {
            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Info("reload", eventName, message);
        }
    }
}
