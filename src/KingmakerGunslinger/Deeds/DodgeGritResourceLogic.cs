using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;

namespace KingmakerGunslinger.Deeds
{
    /// <summary>
    /// The registered Gunslinger's Dodge ability's grit component: the native
    /// resource logic, except that it charges nothing when True Grit reduces
    /// the cost to 0. The native logic charges the same number that the game
    /// divides the pool by for the button's counter, and that number can
    /// never be 0 (TrueGritDecision.NativeCheckCost).
    /// </summary>
    internal sealed class DodgeGritResourceLogic : AbilityResourceLogic
    {
        public override void Spend(AbilityData ability)
        {
            if (ability != null && ability.Caster != null)
            {
                TrueGritDecision cost = TrueGritRuntime.Evaluate(ability.Caster,
                    TrueGritDeed.GunslingersDodge, 1, false);
                if (cost.Available && cost.EffectiveCost == 0) return;
            }
            base.Spend(ability);
        }
    }
}
