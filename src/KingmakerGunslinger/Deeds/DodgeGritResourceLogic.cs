using Kingmaker.Blueprints;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using UnityEngine;

namespace KingmakerGunslinger.Deeds
{
    /// <summary>
    /// The grit of Gunslinger's Dodge: the button's number, whether it can be used, and the payment, all from the deed's one price.
    /// It is one of the registered ability's three components, beside the "not already active" caster check and the run-action effect
    /// that applies the timed buff.
    /// </summary>
    internal sealed class DodgeGritResourceLogic : AbilityResourceLogic
    {
        internal static DodgeGritResourceLogic Create(BlueprintAbilityResource grit)
        {
            var value = ScriptableObject.CreateInstance<DodgeGritResourceLogic>();
            value.name = "$KMG_GunslingerDodge_NativeGrit";
            value.RequiredResource = grit;
            value.IsSpendResource = true;
            value.CostIsCustom = true;
            value.Amount = 0;
            return value;
        }

        public override bool IsAvailableFor(AbilityData ability)
        {
            return ability != null && ability.Caster != null && RequiredResource != null && Price(ability).Available;
        }

        // The game divides the remaining grit by this number to fill in the button, so it must never be 0. A free use still needs 1 grit.
        public override int CalculateCost(AbilityData ability)
        {
            return ability == null || ability.Caster == null ? 1 : System.Math.Max(1, Price(ability).EffectiveCost);
        }

        public override void Spend(AbilityData ability)
        {
            if (!IsAvailableFor(ability) || ability.Caster.Unit == null || ability.Caster.Unit.Blueprint.IsCheater) return;
            GritPayment.Pay(ability.Caster, RequiredResource, TrueGritDeed.GunslingersDodge, Price(ability));
        }

        private static TrueGritDecision Price(AbilityData ability)
        {
            return TrueGritRuntime.Evaluate(ability.Caster, TrueGritDeed.GunslingersDodge, 1, false);
        }
    }
}
