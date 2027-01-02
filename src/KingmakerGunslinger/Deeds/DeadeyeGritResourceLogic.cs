using Kingmaker.Blueprints;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using UnityEngine;

namespace KingmakerGunslinger.Deeds
{
    /// <summary>
    /// The grit component of the Deadeye button. Arming needs at least 1 grit and spends none (DeadeyeCostPolicy); the shot is paid
    /// by DeadeyeRuntime. The button shows no number: how many shots the remaining grit buys depends on their range.
    /// </summary>
    internal sealed class DeadeyeGritResourceLogic : AbilityResourceLogic
    {
        internal static DeadeyeGritResourceLogic Create(BlueprintAbilityResource grit)
        {
            var value = ScriptableObject.CreateInstance<DeadeyeGritResourceLogic>();
            value.name = "$KMG_DeadeyeNativeGrit";
            value.RequiredResource = grit;
            value.IsSpendResource = false;
            value.CostIsCustom = true;
            value.Amount = 0;
            return value;
        }

        public override bool IsAvailableFor(AbilityData ability)
        {
            return ability != null && ability.Caster != null && RequiredResource != null && DeadeyeIntent.Ready &&
                DeadeyeCostPolicy.MayArm(ability.Caster.Resources.GetResourceAmount(RequiredResource), DeadeyeIntentRuntime.IsArmed(ability.Caster));
        }

        public override string GetReason()
        {
            return "Deadeye needs at least 1 grit and can't be armed twice.";
        }

        // The game divides the remaining resource by this number, so it must never be 0.
        public override int CalculateCost(AbilityData ability) { return 1; }

        public override void Spend(AbilityData ability) { }
    }
}
