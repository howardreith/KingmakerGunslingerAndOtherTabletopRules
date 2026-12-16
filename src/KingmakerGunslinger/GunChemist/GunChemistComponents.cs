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

        public override void OnTurnOn()
        {
            Owner.Stats.Intelligence.OnChanged -= IntelligenceChanged;
            Owner.Stats.Intelligence.OnChanged += IntelligenceChanged;
        }

        public override void OnTurnOff()
        {
            Owner.Stats.Intelligence.OnChanged -= IntelligenceChanged;
        }

        private void IntelligenceChanged(Kingmaker.EntitySystem.Stats.ModifiableValue value, int previous)
        {
            OrdnancePoolSettlement.Refresh(Owner);
        }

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

    /// <summary>
    /// Fills the pool once when Alchemical Ordnance is first gained. The native resource grant restores the pool before
    /// the max-amount handler above is subscribed (the same ordering the Grit feature meets), so the first maximum reads
    /// zero; this one-time restore at the first level-up reapplication, marked by a hidden feature, is the Grit precedent
    /// (GritInitialLevelRestore). Later recovery is the normal daily rest; an Intelligence change never refills.
    /// </summary>
    public sealed class AlchemicalOrdnanceInitialRestore : OwnedGameLogicComponent<UnitDescriptor>,
        IUnitReapplyFeaturesOnLevelUpHandler, IUnitSubscriber
    {
        public BlueprintAbilityResource Resource;
        public BlueprintFeature InitializedMarker;

        public void HandleUnitReapplyFeaturesOnLevelUp()
        {
            if (Owner == null || Resource == null || InitializedMarker == null)
                return;
            if (Owner.HasFact(InitializedMarker))
            {
                OrdnancePoolSettlement.Refresh(Owner);
                return;
            }
            Owner.Resources.Restore(Resource);
            Owner.AddFact(InitializedMarker);
        }
    }

    /// <summary>Marks the hidden infusion enchantment so native weapon-enchantment text skips it.</summary>
    internal sealed class OrdnanceInfusionMarkerComponent : BlueprintComponent
    {
    }

    // Applied only to the two persistent modes.
    public sealed class InfuseNextReloadRestriction : ActivatableAbilityRestriction
    {
        public override bool IsAvailable()
        {
            return Owner != null && GunChemistRuntime.UsesRemaining(Owner) >= 1;
        }
    }
}
