using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using Harmony12;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Misfires;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// Native attack integration for a unit holding two pistols of the supported early-pistol family. The native command
    /// still plans every attack (hands, iteratives, Rapid Shot, haste, two-weapon feats). This component only:
    /// <list type="bullet">
    /// <item>removes, when the command builds its list, attacks a pistol cannot actually make, so no empty pistol is
    /// animated firing and no attack moves to the other hand;</item>
    /// <item>before each later attack starts, skips that pistol's attack if it can no longer fire, or performs a legal
    /// free reload of that exact pistol;</item>
    /// <item>withholds the two-weapon penalty from a full attack that no longer claims an off-hand attack;</item>
    /// <item>picks, for a single attack, a held pistol that can fire.</item>
    /// </list>
    /// Dual commands do not join the single-firearm order ledger. A pistol held back after a committed misfire is
    /// released only by a new player-issued attack order, as the broken-sequence rule requires.
    /// </summary>
    internal static class DualFirearmAttackRuntime
    {
        private static readonly FieldInfo AttackIndexField = AccessTools.Field(typeof(UnitAttack), "m_AttackIndex");
        private static readonly FieldInfo ClearAnimationField = AccessTools.Field(typeof(UnitAttack), "m_ClearAnimationOnFinish");
        private static readonly ConditionalWeakTable<UnitAttack, State> States = new ConditionalWeakTable<UnitAttack, State>();
        private static readonly ConditionalWeakTable<UnitCommand, object> PlayerOrders = new ConditionalWeakTable<UnitCommand, object>();
        [ThreadStatic] private static bool _constructingPlayerOrder;
        [ThreadStatic] private static State _acting;
        private static long _filtered, _skipped, _reloaded, _penaltiesWithheld, _refused;

        internal static long FilteredAttacks { get { return Interlocked.Read(ref _filtered); } }
        internal static long SkippedAttacks { get { return Interlocked.Read(ref _skipped); } }
        internal static long ContinuationReloads { get { return Interlocked.Read(ref _reloaded); } }
        internal static long PenaltiesWithheld { get { return Interlocked.Read(ref _penaltiesWithheld); } }
        internal static long RefusedCommands { get { return Interlocked.Read(ref _refused); } }

        private sealed class State
        {
            internal UnitEntityData Actor;
            internal ItemEntityWeapon Primary, Secondary;
            internal bool PlayerOrder, OffHandAttackClaimed, Refused;
            internal readonly HashSet<ItemEntityWeapon> BrokeDuringCommand = new HashSet<ItemEntityWeapon>();
        }

        internal static void Install(HarmonyInstance harmony)
        {
            if (harmony == null) throw new ArgumentNullException("harmony");
            if (AttackIndexField == null || ClearAnimationField == null)
                throw new MissingFieldException("UnitAttack attack index or animation fields were unavailable.");
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo full = typeof(UnitAttack).GetMethod("CreateFullAttack", all, null, Type.EmptyTypes, null);
            MethodInfo single = typeof(UnitAttack).GetMethod("CreateSingleAttack", all, null, Type.EmptyTypes, null);
            MethodInfo start = typeof(UnitAttack).GetMethod("TryStartNextAttack", all, null, new[] { typeof(bool) }, null);
            MethodInfo action = typeof(UnitAttack).GetMethod("OnAction", all, null, Type.EmptyTypes, null);
            MethodInfo penalty = typeof(TwoWeaponFightingAttackPenalty).GetMethod("OnEventAboutToTrigger", all, null,
                new[] { typeof(RuleCalculateAttackBonusWithoutTarget) }, null);
            if (full == null || single == null || start == null || action == null || penalty == null)
                throw new MissingMethodException("Native dual-weapon attack contract was unavailable.");
            harmony.Patch(full, null, new HarmonyMethod(Own("AfterCreateFullAttack")), null);
            harmony.Patch(single, null, new HarmonyMethod(Own("AfterCreateSingleAttack")), null);
            harmony.Patch(start, new HarmonyMethod(Own("BeforeStartAttack")), null, null);
            harmony.Patch(action, new HarmonyMethod(Own("BeforeAction")), new HarmonyMethod(Own("AfterAction")), null);
            harmony.Patch(penalty, new HarmonyMethod(Own("BeforeTwoWeaponPenalty")), null, null);
        }

        private static MethodInfo Own(string name)
        {
            return typeof(DualFirearmAttackRuntime).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
        }

        // ---- player order provenance ----

        /// <summary>Wraps the native construction of a player-issued attack order for a unit holding two pistols.</summary>
        internal static UnitCommand ConstructPlayerOrder(Func<UnitCommand> construct)
        {
            bool previous = _constructingPlayerOrder;
            _constructingPlayerOrder = true;
            UnitCommand command;
            try { command = construct(); }
            finally { _constructingPlayerOrder = previous; }
            if (command != null)
            {
                PlayerOrders.Remove(command);
                PlayerOrders.Add(command, null);
            }
            return command;
        }

        internal static bool IsConstructingPlayerOrder { get { return _constructingPlayerOrder; } }

        // ---- capacity ----

        /// <summary>Shots one held pistol can make in a new command, from its live state and the unit's capabilities.</summary>
        internal static HandFireCapacity Capacity(UnitEntityData actor, ItemEntityWeapon weapon, bool playerOrder)
        {
            return Capacity(actor, weapon, playerOrder, null);
        }

        /// <param name="lightningTarget">The one pistol a free Lightning Reload would load this round, or null; its
        /// once-per-round allowance is shared by both pistols, so it adds a shot to that pistol only.</param>
        internal static HandFireCapacity Capacity(UnitEntityData actor, ItemEntityWeapon weapon, bool playerOrder,
            ItemEntityWeapon lightningTarget)
        {
            if (actor == null || weapon == null) return new HandFireCapacity(0);
            ExactEquippedFirearmContext context;
            string reason;
            if (!ExactEquippedFirearmResolver.TryResolveItem(actor.Descriptor, weapon, out context, out reason))
                return new HandFireCapacity(0);
            bool usable = context.EffectiveCondition != FirearmCondition.Wrecked &&
                (playerOrder || !BrokenSequenceSuppressionRuntime.IsSuppressed(actor, weapon));
            // A free reload is judged for the chamber after its rounds are fired, not for the loaded state now.
            HandFireCapacity capacity = HandFireCapacity.From(context.Firearm.Repository.State.LoadedRounds, usable,
                usable && LegalFreeReload(actor, weapon, true) != null);
            if (usable && capacity.Shots != HandFireCapacity.Unlimited && ReferenceEquals(weapon, lightningTarget))
                capacity = new HandFireCapacity(capacity.Shots + 1);
            return capacity;
        }

        /// <summary>
        /// The pistol a free Lightning Reload would load right now (Reload Firearm auto-use on, the deed granted,
        /// available this round, its action Free and a legally obtained hand), or null.
        /// </summary>
        internal static ItemEntityWeapon FreeLightningTarget(UnitEntityData actor)
        {
            return FreeLightningTarget(actor, false);
        }

        internal static ItemEntityWeapon FreeLightningTarget(UnitEntityData actor, bool assumeEmpty)
        {
            if (actor == null || actor.Descriptor == null || actor.AutoUseAbility == null ||
                BlueprintBootstrap.ReloadTestMusketAbility == null ||
                !ReferenceEquals(actor.AutoUseAbility.Blueprint, BlueprintBootstrap.ReloadTestMusketAbility)) return null;
            var gunslinger = BlueprintBootstrap.GunslingerClass;
            var lightning = gunslinger == null ? null : gunslinger.LightningReload;
            if (lightning == null || actor.Descriptor.Abilities.GetAbility(lightning.Ability) == null ||
                BlueprintBootstrap.BasicAmmunition == null) return null;
            Deeds.LightningReloadAvailability availability = Deeds.LightningReloadRuntime.Evaluate(actor.Descriptor,
                BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall,
                lightning.UsedMarker, assumeEmpty);
            return availability.Decision.IsAvailable && availability.Decision.Action == Deeds.LightningReloadAction.Free &&
                availability.Firearm != null ? availability.Firearm.Weapon : null;
        }

        /// <summary>
        /// The available reload plan for this exact pistol when the Reload Firearm auto-use setting is on and the
        /// effective reload is genuinely free with a legally obtained hand; otherwise null.
        /// </summary>
        internal static ReloadTestMusketAvailability LegalFreeReload(UnitEntityData actor, ItemEntityWeapon weapon)
        {
            return LegalFreeReload(actor, weapon, false);
        }

        internal static ReloadTestMusketAvailability LegalFreeReload(UnitEntityData actor, ItemEntityWeapon weapon,
            bool assumeEmpty)
        {
            if (actor == null || actor.Descriptor == null || weapon == null) return null;
            if (actor.AutoUseAbility == null || BlueprintBootstrap.ReloadTestMusketAbility == null ||
                !ReferenceEquals(actor.AutoUseAbility.Blueprint, BlueprintBootstrap.ReloadTestMusketAbility)) return null;
            if (BlueprintBootstrap.BasicAmmunition == null) return null;
            ReloadTestMusketAvailability availability = ReloadTestMusketRuntime.EvaluateItem(actor.Descriptor, weapon,
                BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall, assumeEmpty);
            return availability.IsAvailable && availability.Plan != null &&
                availability.Plan.Action == EffectiveReloadAction.Free ? availability : null;
        }

        /// <summary>
        /// Attack-factory decision for two held pistols: allowed when either pistol can make a shot; otherwise the
        /// player-facing reason.
        /// </summary>
        internal static bool MayConstructAttack(UnitEntityData actor, out string reason)
        {
            reason = null;
            ExactEquippedFirearmContext primary, secondary;
            if (!ExactEquippedFirearmResolver.TryResolveDualEarlyPistols(actor.Descriptor, out primary, out secondary))
                return true;
            bool playerOrder = _constructingPlayerOrder;
            if (Capacity(actor, primary.Weapon, playerOrder).Shots > 0 ||
                Capacity(actor, secondary.Weapon, playerOrder).Shots > 0) return true;
            bool bothWrecked = primary.EffectiveCondition == FirearmCondition.Wrecked &&
                secondary.EffectiveCondition == FirearmCondition.Wrecked;
            reason = bothWrecked
                ? "Both pistols are Wrecked."
                : "Neither pistol can fire: both are unloaded (or held back after a misfire). Free a hand to reload.";
            return false;
        }

        // ---- command list construction ----

        private static State Begin(UnitAttack command)
        {
            UnitEntityData actor = command == null ? null : command.Executor;
            ExactEquippedFirearmContext primary, secondary;
            if (actor == null || actor.Descriptor == null ||
                !ExactEquippedFirearmResolver.TryResolveDualEarlyPistols(actor.Descriptor, out primary, out secondary))
                return null;
            object marker;
            var state = new State
            {
                Actor = actor, Primary = primary.Weapon, Secondary = secondary.Weapon,
                PlayerOrder = PlayerOrders.TryGetValue(command, out marker)
            };
            States.Remove(command);
            States.Add(command, state);
            if (state.PlayerOrder)
            {
                // A genuine new player order releases a misfire hold on either pistol (broken-sequence rule).
                BrokenSequenceSuppressionRuntime.Orders.ReleaseForPlayerOrder(actor, state.Primary);
                BrokenSequenceSuppressionRuntime.Orders.ReleaseForPlayerOrder(actor, state.Secondary);
            }
            return state;
        }

        private static PlannedAttackHand HandOf(State state, AttackHandInfo attack)
        {
            HandSlot hand = attack == null ? null : attack.Hand as HandSlot;
            if (hand == null) return PlannedAttackHand.Other;
            return hand.IsPrimaryHand ? PlannedAttackHand.Primary : PlannedAttackHand.Secondary;
        }

        private static void AfterCreateFullAttack(UnitAttack __instance, ref List<AttackHandInfo> __result)
        {
            try
            {
                State state = Begin(__instance);
                if (state == null || __result == null || __result.Count == 0) return;
                var hands = new List<PlannedAttackHand>(__result.Count);
                foreach (AttackHandInfo attack in __result) hands.Add(HandOf(state, attack));
                ItemEntityWeapon lightning = FreeLightningTarget(state.Actor, true);
                DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.FilterFullAttack(hands,
                    Capacity(state.Actor, state.Primary, state.PlayerOrder, lightning),
                    Capacity(state.Actor, state.Secondary, state.PlayerOrder, lightning));
                if (!plan.HasAttack)
                {
                    // Keep the native list so the command can initialize; it is refused before any animation starts.
                    state.Refused = true;
                    Interlocked.Increment(ref _refused);
                    Log("dual.command-refused", "reason=no-pistol-can-fire;planned=" + __result.Count);
                    return;
                }

                state.OffHandAttackClaimed = plan.OffHandAttackClaimed;
                if (plan.Kept.Count == __result.Count) return;
                var kept = new List<AttackHandInfo>(plan.Kept.Count);
                for (int number = 0; number < plan.Kept.Count; number++)
                {
                    AttackHandInfo original = __result[plan.Kept[number]];
                    // Renumber so the first attack that is actually made is the command's first attack.
                    kept.Add(new AttackHandInfo(original.Hand, original.AttackBonusPenalty, number));
                }
                Interlocked.Add(ref _filtered, __result.Count - kept.Count);
                Log("dual.full-attack-filtered", "planned=" + __result.Count + ";kept=" + kept.Count +
                    ";offHandClaimed=" + plan.OffHandAttackClaimed + ";playerOrder=" + state.PlayerOrder);
                __result = kept;
            }
            catch (Exception exception)
            {
                Failure("dual.full-attack-filter-failed", exception);
            }
        }

        private static void AfterCreateSingleAttack(UnitAttack __instance, ref List<AttackHandInfo> __result)
        {
            try
            {
                State state = Begin(__instance);
                if (state == null) return;
                state.OffHandAttackClaimed = false;
                PlannedAttackHand? hand = DualFirearmAttackPlanPolicy.SelectSingleAttack(
                    Capacity(state.Actor, state.Primary, state.PlayerOrder),
                    Capacity(state.Actor, state.Secondary, state.PlayerOrder));
                if (!hand.HasValue)
                {
                    state.Refused = true;
                    Interlocked.Increment(ref _refused);
                    Log("dual.command-refused", "reason=no-pistol-can-fire;single=true");
                    return;
                }

                HandSlot slot = hand.Value == PlannedAttackHand.Primary
                    ? state.Actor.Body.PrimaryHand : state.Actor.Body.SecondaryHand;
                if (__result != null && __result.Count == 1 && ReferenceEquals(__result[0].Hand, slot)) return;
                __result = new List<AttackHandInfo> { new AttackHandInfo(slot, 0, 0) };
                Log("dual.single-attack-hand", "hand=" + hand.Value);
            }
            catch (Exception exception)
            {
                Failure("dual.single-attack-select-failed", exception);
            }
        }

        // ---- per-attack continuation ----

        private static bool BeforeStartAttack(UnitAttack __instance, bool __0, ref bool __result)
        {
            State state;
            if (__instance == null || !States.TryGetValue(__instance, out state)) return true;
            if (state.Refused)
            {
                __result = false;
                return false;
            }

            // The first attack is prepared here, before its animation starts. Later attacks were prepared when the
            // previous attack resolved.
            if (__0) Prepare(__instance, state);
            if (__instance.PlannedAttack == null)
            {
                __result = false;
                return false;
            }
            return true;
        }

        // The acting command is saved and restored around each OnAction so a nested attack resolution cannot drop or
        // leak the outer command's state.
        private static void BeforeAction(UnitAttack __instance, out State __state)
        {
            __state = _acting;
            State state;
            _acting = __instance != null && States.TryGetValue(__instance, out state) ? state : null;
        }

        private static void AfterAction(UnitAttack __instance, ref UnitCommand.ResultType __result, State __state)
        {
            _acting = __state;
            State state;
            try
            {
                if (__instance == null || !States.TryGetValue(__instance, out state)) return;
                RuleAttackWithWeapon previous = __instance.LastAttackRule;
                object degraded;
                if (previous != null && previous.AttackRoll != null &&
                    FirearmMisfireRuntime.TryGetCommittedDegradation(previous.AttackRoll, out degraded))
                {
                    var item = degraded as ItemEntityWeapon;
                    if (item != null) state.BrokeDuringCommand.Add(item);
                }

                if (__result != UnitCommand.ResultType.None) return;
                Prepare(__instance, state);
                if (__instance.PlannedAttack == null)
                {
                    ClearAnimationField.SetValue(__instance, false);
                    __result = UnitCommand.ResultType.Success;
                    Log("dual.sequence-ended", "reason=no-remaining-attack-can-fire");
                }
            }
            catch (Exception exception)
            {
                Failure("dual.continuation-failed", exception);
                // Fail closed: end the remaining attacks rather than animate a shot that may not be legal.
                ClearAnimationField.SetValue(__instance, false);
                __result = UnitCommand.ResultType.Success;
            }
        }

        /// <summary>
        /// Advances past scheduled attacks whose pistol cannot fire now, and performs a legal free reload for the next
        /// attack's exact pistol. Never reassigns an attack.
        /// </summary>
        private static void Prepare(UnitAttack command, State state)
        {
            while (true)
            {
                AttackHandInfo planned = command.PlannedAttack;
                if (planned == null) return;
                ItemEntityWeapon weapon = planned.Weapon;
                HandSlot hand = planned.Hand as HandSlot;
                ItemEntityWeapon recorded = hand == null ? null : hand.IsPrimaryHand ? state.Primary : state.Secondary;
                if (recorded != null && !ReferenceEquals(weapon, recorded))
                {
                    // The hand no longer holds the pistol this attack was planned for (a real equipment change): the
                    // attack is not made with whatever replaced it.
                    AttackIndexField.SetValue(command, (int)AttackIndexField.GetValue(command) + 1);
                    Interlocked.Increment(ref _skipped);
                    Log("dual.attack-skipped", "reason=hand-changed;hand=" + (hand.IsPrimaryHand ? "Primary" : "Secondary"));
                    continue;
                }
                if (!ReferenceEquals(weapon, state.Primary) && !ReferenceEquals(weapon, state.Secondary)) return;
                ExactEquippedFirearmContext context;
                string reason;
                DualFirearmContinuation decision;
                ReloadTestMusketAvailability reload = null;
                if (!ExactEquippedFirearmResolver.TryResolveItem(state.Actor.Descriptor, weapon, out context, out reason))
                {
                    decision = DualFirearmContinuation.Skip;
                }
                else
                {
                    bool loaded = !context.Firearm.Repository.State.IsEmpty;
                    if (!loaded) reload = LegalFreeReload(state.Actor, weapon);
                    decision = DualFirearmContinuationPolicy.Decide(
                        state.BrokeDuringCommand.Contains(weapon),
                        context.EffectiveCondition == FirearmCondition.Wrecked,
                        !state.PlayerOrder && BrokenSequenceSuppressionRuntime.IsSuppressed(state.Actor, weapon),
                        loaded,
                        reload != null);
                }

                if (decision == DualFirearmContinuation.Fire) return;
                if (decision == DualFirearmContinuation.ReloadThenFire)
                {
                    FirearmReloadResult result = ReloadTestMusketRuntime.Execute(state.Actor.Descriptor,
                        BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall, reload);
                    if (result.Succeeded)
                    {
                        Interlocked.Increment(ref _reloaded);
                        Log("dual.reload-before-attack", "hand=" + context.Hand + ";rounds=" + result.RoundsLoaded +
                            ";handling=" + reload.HandDecision);
                        return;
                    }
                    Log("dual.reload-before-attack-failed", "hand=" + context.Hand + ";result=" + result);
                }
                else if (decision == DualFirearmContinuation.Skip && context != null &&
                    context.Firearm.Repository.State.IsEmpty && context.EffectiveCondition != FirearmCondition.Wrecked &&
                    !state.BrokeDuringCommand.Contains(weapon) && ReferenceEquals(FreeLightningTarget(state.Actor), weapon))
                {
                    // Lightning Reload: once per round (shared by both pistols), free here, nonprovoking reload.
                    var lightning = BlueprintBootstrap.GunslingerClass.LightningReload;
                    FirearmReloadResult loaded = Deeds.LightningReloadRuntime.ExecuteInline(state.Actor,
                        BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall,
                        lightning.UsedMarker);
                    if (loaded.Succeeded)
                    {
                        Interlocked.Increment(ref _reloaded);
                        Log("dual.lightning-reload-before-attack", "hand=" + context.Hand + ";rounds=" + loaded.RoundsLoaded);
                        return;
                    }
                }

                AttackIndexField.SetValue(command, (int)AttackIndexField.GetValue(command) + 1);
                Interlocked.Increment(ref _skipped);
                Log("dual.attack-skipped", "hand=" + (context == null ? "unknown" : context.Hand.ToString()) +
                    ";reason=" + decision + ";item=" + (weapon == null ? "none" : weapon.Blueprint.name));
            }
        }

        // ---- two-weapon penalty ----

        private static bool BeforeTwoWeaponPenalty(RuleCalculateAttackBonusWithoutTarget __0)
        {
            State state = _acting;
            if (state == null || __0 == null || state.OffHandAttackClaimed) return true;
            var attack = __0.Reason == null ? null : __0.Reason.Rule as RuleAttackWithWeapon;
            if (attack == null || !attack.IsFullAttack || !ReferenceEquals(attack.Initiator, state.Actor)) return true;
            Interlocked.Increment(ref _penaltiesWithheld);
            return false;
        }

        private static void Log(string eventName, string detail)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Info("firearms", eventName, detail);
        }

        private static void Failure(string eventName, Exception exception)
        {
            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Failure("firearms", eventName, "Dual-pistol attack handling failed.", exception);
        }
    }
}
