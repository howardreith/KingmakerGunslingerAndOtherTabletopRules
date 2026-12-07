using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using KingmakerGunslinger.Bootstrap;
using UnityModManagerNet;

namespace KingmakerGunslinger.Reloading
{
    internal enum FirearmHandlingAction
    {
        Holster = 1,
        Reload = 2
    }

    /// <summary>
    /// One handling sequence's provoked reactions: resolved once every reaction it reserved has been taken, refused by
    /// the native checks, or dropped (foe gone, dead, no longer engaged, or too late).
    /// </summary>
    internal sealed class FirearmHandlingTicket
    {
        internal readonly List<FirearmHandlingProvocation.Entry> Entries = new List<FirearmHandlingProvocation.Entry>();
        internal UnitEntityData Actor;

        internal bool Resolved
        {
            get { return Entries.All(entry => entry.Done); }
        }

        internal int Reserved { get { return Entries.Count; } }
    }

    /// <summary>
    /// Ordinary holstering and reloading (and ordinary sheathing) provoke attacks of opportunity; drawing does not. A free
    /// action is not exempt. Each provoking action is a separate opportunity for every foe engaging the actor at that
    /// moment, reserved against that foe's remaining attacks of opportunity right then (a later round's refreshed budget
    /// never pays for it). Reactions are offered through the native forced attack of opportunity, which applies every
    /// native budget, threat, reach and condition check, one per foe at a time: the engine runs an attack of opportunity as
    /// a unit command, and a second one started while the first runs would replace it. Callers that can wait (Reload
    /// Firearm's delivery, a later attack in a full attack) commit their reload only after their ticket resolves and the
    /// actor can still act.
    /// </summary>
    internal static class FirearmHandlingProvocation
    {
        private const double DeadlineSeconds = 6.0;
        private const int RefusalFrames = 10;

        internal sealed class Entry
        {
            internal UnitEntityData Foe, Target;
            internal FirearmHandlingAction Action;
            internal int CreatedFrame, DispatchedFrame = -1;
            internal int BudgetGeneration;
            internal double Deadline;
            internal bool Dispatched, Seen, Done, Declined;
        }

        private static readonly object Gate = new object();
        private static readonly List<Entry> Pending = new List<Entry>();

        /// <summary>
        /// Per foe: the attacks of opportunity it had left when last observed and how many native budget refreshes have
        /// been observed since. Natively the count only rises when the engine refills it (the real-time cooldown expiring,
        /// a turn-based turn starting, combat ending), so any observed rise is a refresh, even back to the same number a
        /// reservation saw.
        /// </summary>
        private sealed class BudgetTrack { internal int LastCount; internal int Generation; }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<UnitEntityData, BudgetTrack> Budgets =
            new System.Runtime.CompilerServices.ConditionalWeakTable<UnitEntityData, BudgetTrack>();

        private static BudgetTrack Track(UnitEntityData foe)
        {
            BudgetTrack track;
            if (!Budgets.TryGetValue(foe, out track))
            {
                track = new BudgetTrack { LastCount = foe.CombatState.AttackOfOpportunityCount };
                Budgets.Add(foe, track);
            }
            return track;
        }

        /// <summary>Observes the foe's remaining count; a rise is a native budget refresh.</summary>
        private static int Observe(UnitEntityData foe)
        {
            BudgetTrack track = Track(foe);
            int count = foe.CombatState.AttackOfOpportunityCount;
            if (count > track.LastCount) track.Generation++;
            track.LastCount = count;
            return track.Generation;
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

        /// <summary>Whether this handling action would offer any reaction now (the actor is in combat and engaged).</summary>
        internal static bool WouldProvoke(UnitEntityData unit)
        {
            return unit != null && unit.IsInCombat && unit.CombatState != null && unit.CombatState.IsEngaged &&
                Game.Instance != null && Game.Instance.CombatEngagementController != null;
        }

        private sealed class PutAwayCandidate { internal UnitEntityData Unit; internal Kingmaker.Items.ItemEntity Item; internal int Frame; }
        private static readonly List<PutAwayCandidate> PutAway = new List<PutAwayCandidate>();

        /// <summary>
        /// A weapon left an active hand outside a set switch. One frame later, once the move has completed, it provokes as
        /// sheathing only if it was put away into the party inventory; a dropped or vanished item provokes nothing.
        /// </summary>
        internal static void ProvokeIfPutAway(UnitEntityData unit, Kingmaker.Items.ItemEntity item)
        {
            if (unit == null || item == null || !WouldProvoke(unit)) return;
            lock (Gate) PutAway.Add(new PutAwayCandidate { Unit = unit, Item = item, Frame = UnityEngine.Time.frameCount });
        }

        /// <summary>Provokes for one handling action without waiting (fire-and-forget callers).</summary>
        internal static void Provoke(UnitEntityData unit, FirearmHandlingAction action)
        {
            Provoke(unit, action, null);
        }

        /// <summary>
        /// Provokes for one handling action. Each foe engaging the actor now gets one reaction reserved against its current
        /// remaining attacks of opportunity (less those already reserved and not yet taken). Returns the ticket, adding to
        /// <paramref name="ticket"/> when given.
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
                    int outstanding = Pending.Count(other => !other.Done && ReferenceEquals(other.Foe, foe) && !other.Seen);
                    if (foe.CombatState.AttackOfOpportunityCount - outstanding <= 0) continue;
                    var entry = new Entry
                    {
                        Foe = foe, Target = unit, Action = action, CreatedFrame = frame, Deadline = now + DeadlineSeconds,
                        BudgetGeneration = Observe(foe)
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

        private static void Tick(UnityModManager.ModEntry entry, float delta)
        {
            PutAwayCandidate[] settled;
            lock (Gate)
            {
                int now = UnityEngine.Time.frameCount;
                settled = PutAway.Where(c => now > c.Frame).ToArray();
                foreach (PutAwayCandidate c in settled) PutAway.Remove(c);
            }
            foreach (PutAwayCandidate c in settled)
            {
                Game current = Game.Instance;
                bool inInventory = current != null && current.Player != null && current.Player.Inventory != null &&
                    current.Player.Inventory.Contains(c.Item);
                if (inInventory) Provoke(c.Unit, FirearmHandlingAction.Holster);
                Log("handling.put-away-checked", "item=" + c.Item.Blueprint.name + ";putAway=" + inInventory);
            }
            var dispatch = new List<Entry>();
            lock (Gate)
            {
                if (Pending.Count == 0) return;
                foreach (UnitEntityData foe in Pending.Where(item => !item.Done && item.Foe != null).Select(item => item.Foe).Distinct().ToArray())
                    Observe(foe);
                int frame = UnityEngine.Time.frameCount;
                double now = Now();
                foreach (Entry item in Pending)
                {
                    if (item.Done) continue;
                    if (item.Foe == null || item.Target == null || item.Foe.Descriptor.State.IsDead ||
                        item.Target.Descriptor.State.IsDead || (!item.Dispatched && now > item.Deadline))
                    {
                        item.Done = true;
                        continue;
                    }
                    if (item.Dispatched)
                    {
                        // Taken once the foe's attack of opportunity has run; refused by the native checks if none starts.
                        bool running = Running(item.Foe);
                        if (running) item.Seen = true;
                        else if (item.Seen || frame - item.DispatchedFrame > RefusalFrames) item.Done = true;
                    }
                }
                var busy = new HashSet<UnitEntityData>(Pending.Where(item => !item.Done && item.Dispatched).Select(item => item.Foe));
                foreach (Entry item in Pending)
                {
                    if (item.Done || item.Dispatched || frame <= item.CreatedFrame) continue;
                    if (busy.Contains(item.Foe) || Running(item.Foe)) continue;
                    if (Track(item.Foe).Generation != item.BudgetGeneration)
                    {
                        // The foe's budget refreshed (a new round or turn) before this reaction was offered: the
                        // originating budget no longer exists, so the reaction is declined, not charged to the new one.
                        item.Done = true;
                        item.Declined = true;
                        Log("handling.reaction-declined", "reason=budget-refreshed;action=" + item.Action + ";foe=" + item.Foe.CharacterName);
                        continue;
                    }
                    busy.Add(item.Foe);
                    dispatch.Add(item);
                }
                Pending.RemoveAll(item => item.Done);
            }
            Game game = Game.Instance;
            foreach (Entry item in dispatch)
            {
                item.Dispatched = true;
                item.DispatchedFrame = UnityEngine.Time.frameCount;
                if (game == null || game.CombatEngagementController == null || !item.Foe.IsEngage(item.Target))
                {
                    item.Done = true;
                    continue;
                }
                game.CombatEngagementController.ForceAttackOfOpportunity(item.Foe, item.Target);
                Log("handling.reaction-offered", "action=" + item.Action + ";foe=" + item.Foe.CharacterName);
            }
        }

        private static void Log(string eventName, string detail)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Info("reload", eventName, detail);
        }
    }
}
