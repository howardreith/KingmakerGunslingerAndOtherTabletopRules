using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities.Restrictions;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// The daily ordnance pool: Alchemist level + Intelligence modifier, floored at zero (<see cref="OrdnanceRules.DailyUses"/>).
    /// The resource's own base value is zero; this native max-amount handler supplies the whole amount, so an Intelligence
    /// change or a level-up recalculates the maximum through the engine's usual resource handling.
    /// </summary>
    public sealed class AlchemicalOrdnanceResourceAmount : OwnedGameLogicComponent<UnitDescriptor>,
        IResourceAmountBonusHandler, IUnitSubscriber
    {
        public BlueprintAbilityResource Resource;
        public BlueprintCharacterClass AlchemistClass;

        public void CalculateMaxResourceAmount(BlueprintAbilityResource resource, ref int bonus)
        {
            Fact fact = Fact;
            if (fact == null || !fact.Active || Resource == null || resource != Resource || Owner == null ||
                Owner.Progression == null || Owner.Stats == null || AlchemistClass == null)
                return;
            int level = Owner.Progression.GetClassLevel(AlchemistClass);
            bonus += OrdnanceRules.DailyUses(level, Owner.Stats.Intelligence.Bonus);
        }
    }

    /// <summary>Marks the hidden infusion enchantment so native weapon-enchantment text skips it.</summary>
    internal sealed class OrdnanceInfusionMarkerComponent : BlueprintComponent
    {
    }

    /// <summary>
    /// Infuse Next Reload can be switched on only by a Gun Chemist with an ordnance use left. Switching it off is always
    /// possible; an armed intent whose last use was spent elsewhere is cleared, with an explanation, at the next reload.
    /// </summary>
    public sealed class InfuseNextReloadRestriction : ActivatableAbilityRestriction
    {
        public override bool IsAvailable()
        {
            return Owner != null && (Fact != null && Fact.IsOn || GunChemistRuntime.UsesRemaining(Owner) >= 1);
        }
    }
}
