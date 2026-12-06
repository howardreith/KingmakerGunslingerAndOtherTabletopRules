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
    /// Ordinary holstering and reloading provoke attacks of opportunity; drawing does not. A free action is not
    /// exempt. Each provoking action is a separate opportunity. The first in a tick goes through the native provoker
    /// set (resolved on the next engagement tick against every engaged foe's own budget). The engine runs an attack of
    /// opportunity as a unit command, and a second one started in the same tick replaces the first, so a further
    /// provoking action is offered to each engaged foe only after that foe's running attack of opportunity has
    /// finished: a foe able to take several attacks of opportunity (Combat Reflexes) responds to each action, a foe
    /// with one left takes one. Native AttackOfOpportunity still applies every budget, threat, reach and condition check.
    /// </summary>
    internal static class FirearmHandlingProvocation
    {
        private const double MinimumDelaySeconds = 0.25;
        private const double DeadlineSeconds = 8.0;

        private sealed class Deferred
        {
            internal UnitEntityData Foe, Target;
            internal FirearmHandlingAction Action;
            internal double NotBefore, Deadline;
        }

        private static readonly object Gate = new object();
        private static readonly List<Deferred> Pending = new List<Deferred>();
        private static readonly HashSet<UnitEntityData> ProvokedThisTick = new HashSet<UnitEntityData>();
        private static int _lastTick = -1;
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

        internal static void Provoke(UnitEntityData unit, FirearmHandlingAction action)
        {
            Game game = Game.Instance;
            if (unit == null || game == null || game.CombatEngagementController == null) return;
            if (!unit.IsInCombat || unit.CombatState == null || !unit.CombatState.IsEngaged) return;
            int tick = UnityEngine.Time.frameCount;
            bool first;
            lock (Gate)
            {
                if (tick != _lastTick)
                {
                    _lastTick = tick;
                    ProvokedThisTick.Clear();
                }
                first = ProvokedThisTick.Add(unit);
                if (!first)
                {
                    double now = Now();
                    foreach (UnitEntityData foe in unit.CombatState.EngagedBy.ToArray())
                        if (foe != null)
                            Pending.Add(new Deferred
                            {
                                Foe = foe, Target = unit, Action = action,
                                NotBefore = now + MinimumDelaySeconds, Deadline = now + DeadlineSeconds
                            });
                }
            }
            if (first) game.CombatEngagementController.ProvokeAttackOfOpportunity(unit);
            Log("handling.provoked", "action=" + action + ";unit=" + unit.CharacterName + ";engagedBy=" +
                unit.CombatState.EngagedBy.Count + ";deferred=" + !first);
        }

        private static void Tick(UnityModManager.ModEntry entry, float delta)
        {
            Deferred[] ready;
            lock (Gate)
            {
                if (Pending.Count == 0) return;
                double now = Now();
                Pending.RemoveAll(item => item.Foe == null || item.Target == null || now > item.Deadline ||
                    item.Foe.Descriptor.State.IsDead || item.Target.Descriptor.State.IsDead);
                ready = Pending.Where(item => now >= item.NotBefore &&
                    !item.Foe.Commands.Raw.Any(command => command is UnitAttackOfOpportunity && !command.IsFinished)).ToArray();
                foreach (Deferred item in ready) Pending.Remove(item);
            }
            Game game = Game.Instance;
            foreach (Deferred item in ready)
            {
                if (game == null || game.CombatEngagementController == null || !item.Foe.IsEngage(item.Target)) continue;
                game.CombatEngagementController.ForceAttackOfOpportunity(item.Foe, item.Target);
                Log("handling.provoked-deferred", "action=" + item.Action + ";foe=" + item.Foe.CharacterName);
            }
        }

        private static void Log(string eventName, string detail)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Info("reload", eventName, detail);
        }
    }
}
