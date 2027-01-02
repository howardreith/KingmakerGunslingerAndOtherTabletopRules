using Kingmaker.Blueprints;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using TurnBased.Controllers;

namespace KingmakerGunslinger.Deeds
{
    /// <summary>
    /// Ends the actor's "used this round" state with the game's own round clock: six seconds of game time in real time, and the start
    /// of the actor's own turn in turn-based combat, also when the use fell in somebody else's turn. The game saves the state and its
    /// next tick. Nothing else ends it.
    /// </summary>
    public sealed class SignatureDeedRoundMarker : OwnedGameLogicComponent<UnitDescriptor>, ITickEachRound, ITurnBasedModeHandler
    {
        public void OnNewRound()
        {
            End();
        }

        public void HandleTurnStarted(UnitEntityData unit)
        {
            if (Owner != null && SignatureDeedPolicy.TurnStartEndsUse(CombatController.IsInTurnBasedCombat(),
                unit != null && unit == Owner.Unit)) End();
        }

        public void HandleSurpriseRoundStarted()
        {
        }

        public void HandleRoundStarted(int round)
        {
        }

        public void HandleUnitControlChanged(UnitEntityData unit)
        {
        }

        public void HandleUnitNotSurprised(UnitEntityData unit, RuleSkillCheck perceptionCheck)
        {
        }

        private void End()
        {
            if (Owner != null && Owner.Buffs != null && Fact != null) Owner.Buffs.RemoveFact(Fact);
        }
    }
}
