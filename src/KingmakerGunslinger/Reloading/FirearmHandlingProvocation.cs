using System;
using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using KingmakerGunslinger.Bootstrap;
using TurnBased.Controllers;
using UnityModManagerNet;

namespace KingmakerGunslinger.Reloading
{
    internal enum FirearmHandlingAction
    {
        Holster = 1,
        Reload = 2
    }

    /// <summary>How one reserved reaction ended.</summary>
    internal enum FirearmReactionOutcome
    {
        Pending = 0,
        /// <summary>The foe's attack of opportunity ran (and has finished).</summary>
        Taken = 1,
        /// <summary>The native attack-of-opportunity checks refused it when offered.</summary>
        Refused = 2,
        /// <summary>
        /// Definitively not offered: the foe's originating budget ended (a new round or turn, combat ended), the foe or
        /// the actor died or left, or the foe no longer engages the actor.
        /// </summary>
        Declined = 3,
        /// <summary>Not resolved within the safety bound. Never authorizes the dependent action.</summary>
        TimedOut = 4
    }

    /// <summary>
    /// One handling sequence's provoked reactions. <see cref="Resolved"/> once every reaction it reserved has ended;
    /// <see cref="Authorizes"/> only when every one ended definitively (taken, refused or declined): a reaction that timed
    /// out never lets the dependent action proceed.
    /// </summary>
    internal sealed class FirearmHandlingTicket
    {
        internal readonly List<FirearmHandlingProvocation.Entry> Entries = new List<FirearmHandlingProvocation.Entry>();
        internal UnitEntityData Actor;

        internal bool Resolved
        {
            get { return Entries.All(entry => entry.Done); }
        }

        internal bool Authorizes
        {
            get { return Entries.All(entry => entry.Done && entry.Outcome != FirearmReactionOutcome.TimedOut); }
        }

        internal int Reserved { get { return Entries.Count; } }
    }

    /// <summary>
    /// Ordinary holstering and reloading (and voluntary sheathing) provoke attacks of opportunity; drawing does not. A free
    /// action is not exempt. Each provoking action is a separate opportunity for every foe engaging the actor at that
    /// moment, reserved against that foe's remaining attacks of opportunity right then and against that foe's current
    /// native budget: the reservation ends with the budget. The budget's end is the engine's own refill, observed where the
    /// engine performs it (the real-time cooldown window closing, a turn-based turn starting, combat state clearing), so a
    /// refill that leaves the remaining count unchanged still ends the old budget, and an old reservation is never charged
    /// to a new round's or turn's opportunity. Reactions are offered one per foe at a time through the native
    /// attack-of-opportunity entry point (every native budget, threat, reach and condition check applies), called directly
    /// so its result is known at once: the engine runs an attack of opportunity as a unit command, and a second one started
    /// while the first runs would replace it. Callers that can wait (Reload Firearm's delivery, a later attack in a full
    /// attack, Lightning Reload's holster) commit only after their ticket authorizes and the actor can still act.
    /// </summary>
    internal static class FirearmHandlingProvocation
    {
        /// <summary>Safety bound (game seconds) after which an unresolved reaction times out, failing closed.</summary>
        private const double SafetySeconds = 30.0;

        internal sealed class Entry
        {
            internal UnitEntityData Foe, Target;
            internal FirearmHandlingAction Action;
            internal int CreatedFrame;
            internal int BudgetGeneration;
            internal double Created, DispatchedAt;
            internal UnitAttackOfOpportunity Command;
            internal FirearmReactionOutcome Outcome;
            internal bool Dispatched;

            internal bool Done { get { return Outcome != FirearmReactionOutcome.Pending; } }
            /// <summary>Reserved and not yet taken: still counts against the foe's remaining attacks.</summary>
            internal bool Outstanding { get { return !Done && Command == null; } }
        }

        private static readonly object Gate = new object();
        private static readonly List<Entry> Pending = new List<Entry>();

        /// <summary>Per foe: how many native attack-of-opportunity budgets have ended since it was first tracked.</summary>
        private sealed class BudgetTrack { internal int Generation; }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<UnitEntityData, BudgetTrack> Budgets =
            new System.Runtime.CompilerServices.ConditionalWeakTable<UnitEntityData, BudgetTrack>();

        private static BudgetTrack Track(UnitEntityData foe)
        {
            BudgetTrack track;
            if (!Budgets.TryGetValue(foe, out track))
            {
                track = new BudgetTrack();
                Budgets.Add(foe, track);
            }
            return track;
        }

        internal static int BudgetGeneration(UnitEntityData foe)
        {
            if (foe == null) return 0;
            lock (Gate) return Track(foe).Generation;
        }

        /// <summary>The engine refilled this unit's attacks of opportunity: its previous budget has ended.</summary>
        internal static void BudgetEnded(UnitEntityData unit, string source)
        {
            if (unit == null) return;
            int generation;
            bool reserved;
            lock (Gate)
            {
                BudgetTrack track = Track(unit);
                generation = ++track.Generation;
                reserved = Pending.Any(entry => !entry.Done && ReferenceEquals(entry.Foe, unit));
                // The old budget's reservations not yet offered end here, at the engine's refill, so none of them is
                // ever counted against (or charged to) the new budget.
                foreach (Entry entry in Pending)
                    if (!entry.Done && !entry.Dispatched && entry.Command == null && ReferenceEquals(entry.Foe, unit) &&
                        entry.BudgetGeneration != generation)
                        End(entry, FirearmReactionOutcome.Declined, "budget-ended");
            }
            if (reserved)
                Log("handling.budget-ended", "foe=" + unit.CharacterName + ";source=" + source + ";generation=" + generation);
        }

        private static bool _installed;

        internal static void Install(ModContext context)
        {
            if (context == null) return;
            lock (Gate)
            {
                if (_installed) return;
                _installed = true;
            }
            context.ModEntry.OnUpdate += Tick;
        }

        private static double Now()
        {
            return Game.Instance == null || Game.Instance.TimeController == null ? 0 :
                Game.Instance.TimeController.GameTime.TotalSeconds;
        }

        /// <summary>
        /// Whether this handling action would offer any reaction now (the actor is in combat and engaged). It does not
        /// depend on the current game mode: an action taken from the inventory screen (a full-screen UI mode, which has no
        /// engagement controller) still reserves its reactions, and they are offered once play resumes.
        /// </summary>
        internal static bool WouldProvoke(UnitEntityData unit)
        {
            return unit != null && unit.IsInCombat && unit.CombatState != null && unit.CombatState.IsEngaged &&
                Game.Instance != null;
        }

        /// <summary>Provokes for one handling action without waiting (fire-and-forget callers).</summary>
        internal static void Provoke(UnitEntityData unit, FirearmHandlingAction action)
        {
            Provoke(unit, action, null);
        }

        /// <summary>
        /// Provokes for one handling action. Each foe engaging the actor now gets one reaction reserved against its current
        /// remaining attacks of opportunity (less those already reserved and not yet taken) and its current budget.
        /// Returns the ticket, adding to <paramref name="ticket"/> when given.
        /// </summary>
        internal static FirearmHandlingTicket Provoke(UnitEntityData unit, FirearmHandlingAction action, FirearmHandlingTicket ticket)
        {
            ticket = ticket ?? new FirearmHandlingTicket { Actor = unit };
            if (!WouldProvoke(unit)) return ticket;
            int frame = UnityEngine.Time.frameCount;
            double now = Now();
            int reserved = 0;
            lock (Gate)
            {
                foreach (UnitEntityData foe in unit.CombatState.EngagedBy.ToArray())
                {
                    if (foe == null || foe.CombatState == null || !foe.IsEngage(unit)) continue;
                    int generation = Track(foe).Generation;
                    // Only reservations against the foe's current budget reduce what a new action can reserve.
                    int outstanding = Pending.Count(other => other.Outstanding && ReferenceEquals(other.Foe, foe) &&
                        other.BudgetGeneration == generation);
                    if (foe.CombatState.AttackOfOpportunityCount - outstanding <= 0) continue;
                    var entry = new Entry
                    {
                        Foe = foe, Target = unit, Action = action, CreatedFrame = frame, Created = now,
                        BudgetGeneration = generation
                    };
                    Pending.Add(entry);
                    ticket.Entries.Add(entry);
                    reserved++;
                }
            }
            Log("handling.provoked", "action=" + action + ";unit=" + unit.CharacterName + ";engagedBy=" +
                unit.CombatState.EngagedBy.Count + ";reserved=" + reserved);
            return ticket;
        }

        private static bool Running(UnitEntityData foe)
        {
            return foe.Commands.Raw.Any(command => command is UnitAttackOfOpportunity && !command.IsFinished);
        }

        private static void End(Entry entry, FirearmReactionOutcome outcome, string reason)
        {
            entry.Outcome = outcome;
            if (outcome == FirearmReactionOutcome.Declined || outcome == FirearmReactionOutcome.TimedOut)
                Log(outcome == FirearmReactionOutcome.TimedOut ? "handling.reaction-timed-out" : "handling.reaction-declined",
                    "reason=" + reason + ";action=" + entry.Action + ";foe=" + (entry.Foe == null ? "none" : entry.Foe.CharacterName));
        }

        private static void Tick(UnityModManager.ModEntry modEntry, float delta)
        {
            Game game = Game.Instance;
            List<Entry> dispatch;
            lock (Gate)
            {
                if (Pending.Count == 0) return;
                dispatch = new List<Entry>();
                int frame = UnityEngine.Time.frameCount;
                double now = Now();
                foreach (Entry item in Pending)
                {
                    if (item.Done) continue;
                    if (item.Foe == null || item.Target == null || item.Foe.Descriptor.State.IsDead ||
                        item.Target.Descriptor.State.IsDead)
                    {
                        End(item, FirearmReactionOutcome.Declined, "unit-gone");
                        continue;
                    }
                    if (item.Command != null)
                    {
                        // Taken: resolved once the foe's attack of opportunity has run its course.
                        if (item.Command.IsFinished || !item.Foe.Commands.Raw.Contains(item.Command))
                            item.Outcome = FirearmReactionOutcome.Taken;
                        else if (now - item.DispatchedAt > SafetySeconds)
                            End(item, FirearmReactionOutcome.TimedOut, "attack-not-finished");
                        continue;
                    }
                    if (Track(item.Foe).Generation != item.BudgetGeneration)
                    {
                        // The foe's originating budget ended before this reaction was offered: declined, never charged
                        // to the new budget.
                        End(item, FirearmReactionOutcome.Declined, "budget-ended");
                        continue;
                    }
                    if (now - item.Created > SafetySeconds)
                        End(item, FirearmReactionOutcome.TimedOut, "not-offered");
                }
                // Reactions are offered only while play runs (not paused, not under a full-screen UI, dialog or cutscene).
                bool paused = game == null || game.IsPaused || game.CurrentMode != Kingmaker.GameModes.GameModeType.Default;
                var busy = new HashSet<UnitEntityData>(Pending.Where(item => !item.Done && item.Command != null).Select(item => item.Foe));
                foreach (Entry item in Pending)
                {
                    if (paused || item.Done || item.Dispatched || frame <= item.CreatedFrame) continue;
                    if (busy.Contains(item.Foe) || Running(item.Foe)) continue;
                    busy.Add(item.Foe);
                    dispatch.Add(item);
                }
            }
            foreach (Entry item in dispatch)
            {
                item.Dispatched = true;
                item.DispatchedAt = Now();
                if (game == null || !item.Foe.IsEngage(item.Target))
                {
                    End(item, FirearmReactionOutcome.Declined, "not-engaged");
                    continue;
                }
                // The generation is checked in the same synchronous step as the native call: the budget charged is the
                // one the reservation was made against.
                if (BudgetGeneration(item.Foe) != item.BudgetGeneration)
                {
                    End(item, FirearmReactionOutcome.Declined, "budget-ended");
                    continue;
                }
                bool taken = item.Foe.CombatState.AttackOfOpportunity(item.Target);
                if (!taken)
                {
                    item.Outcome = FirearmReactionOutcome.Refused;
                    Log("handling.reaction-refused", "action=" + item.Action + ";foe=" + item.Foe.CharacterName);
                    continue;
                }
                item.Command = item.Foe.Commands.Raw.OfType<UnitAttackOfOpportunity>()
                    .LastOrDefault(command => !command.IsFinished);
                if (item.Command == null) item.Outcome = FirearmReactionOutcome.Taken;
                Log("handling.reaction-offered", "action=" + item.Action + ";foe=" + item.Foe.CharacterName + ";taken=true");
            }
            lock (Gate) Pending.RemoveAll(item => item.Done);
        }

        internal static void Log(string eventName, string detail)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Info("reload", eventName, detail);
        }
    }

    /// <summary>
    /// The engine's refills of a unit's attacks of opportunity, observed where it performs them. Real time: the cooldown
    /// controller refills the count once the cooldown window has closed; a refill ends the previous budget only when that
    /// budget was in use (a window had been open, or the count was below the per-round number). Turn-based: the unit's
    /// turn start refills it, and every turn start is a new budget whatever the count. Clearing combat state refills it.
    /// </summary>
    [HarmonyPatch(typeof(UnitCombatCooldownsController), "TickOnUnit")]
    internal static class FirearmReactionBudgetCooldownPatch
    {
        internal struct Before { internal bool Valid; internal float Cooldown; internal int Count; }

        private static void Prefix(UnitEntityData unit, out Before __state)
        {
            __state = default(Before);
            try
            {
                UnitCombatState state = unit == null ? null : unit.CombatState;
                if (state == null) return;
                __state = new Before { Valid = true, Cooldown = state.Cooldown.AttackOfOpportunity, Count = state.AttackOfOpportunityCount };
            }
            catch (Exception) { __state = default(Before); }
        }

        private static void Postfix(UnitEntityData unit, Before __state)
        {
            if (!__state.Valid) return;
            try
            {
                UnitCombatState state = unit.CombatState;
                int perRound = state.AttackOfOpportunityPerRound;
                if (perRound > 0 && state.Cooldown.AttackOfOpportunity <= 0f && state.AttackOfOpportunityCount == perRound &&
                    (__state.Cooldown > 0f || __state.Count < perRound))
                    FirearmHandlingProvocation.BudgetEnded(unit, "real-time-window");
            }
            catch (Exception) { }
        }
    }

    [HarmonyPatch(typeof(TurnController), "Prepare")]
    internal static class FirearmReactionBudgetTurnPatch
    {
        private static readonly System.Reflection.FieldInfo CombatStateField =
            AccessTools.Field(typeof(TurnController), "m_CombatState");

        private static void Postfix(TurnController __instance)
        {
            try
            {
                var state = CombatStateField == null ? null : CombatStateField.GetValue(__instance) as UnitCombatState;
                if (state != null && state.AttackOfOpportunityPerRound > 0)
                    FirearmHandlingProvocation.BudgetEnded(state.Unit, "turn-start");
            }
            catch (Exception) { }
        }
    }

    [HarmonyPatch(typeof(UnitCombatState), "Clear")]
    internal static class FirearmReactionBudgetClearPatch
    {
        private static void Postfix(UnitCombatState __instance)
        {
            try { if (__instance != null) FirearmHandlingProvocation.BudgetEnded(__instance.Unit, "combat-cleared"); }
            catch (Exception) { }
        }
    }
}
