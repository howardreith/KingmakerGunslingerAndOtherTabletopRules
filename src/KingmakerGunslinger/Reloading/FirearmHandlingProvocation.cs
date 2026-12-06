using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Reloading
{
    internal enum FirearmHandlingAction
    {
        Holster = 1,
        Reload = 2
    }

    /// <summary>
    /// Ordinary holstering and reloading provoke attacks of opportunity; drawing does not. A free action is not
    /// exempt. Each provoking action is a separate opportunity: the first goes through the native provoker set
    /// (resolved on the next engagement tick against every engaged foe's own budget). A second action in the same tick
    /// is offered as a forced opportunity to each engaged foe, so a foe able to take several attacks of opportunity
    /// (Combat Reflexes) can respond to both while a foe with one remaining takes only one. Native AttackOfOpportunity
    /// still applies every budget, threat and condition check.
    /// </summary>
    internal static class FirearmHandlingProvocation
    {
        private static int _lastTick = -1;
        private static readonly HashSet<UnitEntityData> ProvokedThisTick = new HashSet<UnitEntityData>();

        internal static void Provoke(UnitEntityData unit, FirearmHandlingAction action)
        {
            Game game = Game.Instance;
            if (unit == null || game == null || game.CombatEngagementController == null) return;
            if (!unit.IsInCombat || unit.CombatState == null || !unit.CombatState.IsEngaged) return;
            int tick = UnityEngine.Time.frameCount;
            if (tick != _lastTick)
            {
                _lastTick = tick;
                ProvokedThisTick.Clear();
            }

            if (ProvokedThisTick.Add(unit))
            {
                game.CombatEngagementController.ProvokeAttackOfOpportunity(unit);
            }
            else
            {
                foreach (UnitEntityData foe in unit.CombatState.EngagedBy)
                    if (foe != null) game.CombatEngagementController.ForceAttackOfOpportunity(foe, unit);
            }

            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Info("reload", "handling.provoked",
                    "action=" + action + ";unit=" + unit.CharacterName + ";engagedBy=" + unit.CombatState.EngagedBy.Count);
        }
    }
}
