using System;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Newtonsoft.Json;

namespace KingmakerGunslinger.HeirloomWeapons
{
    /// <summary>
    /// The +1 trait bonus on attacks of opportunity with one weapon category.
    /// The released Nodachi choice keeps its own component types because their
    /// names are stored in existing saves.
    /// </summary>
    [Serializable]
    internal sealed class HeirloomWeaponOpportunityBonus :
        OwnedGameLogicComponent<UnitDescriptor>,
        IInitiatorRulebookHandler<RuleAttackRoll>
    {
        public WeaponCategory Category;

        public void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            if (evt == null || evt.Initiator == null || evt.Weapon == null ||
                evt.Weapon.Blueprint == null || evt.Weapon.Blueprint.Type == null ||
                evt.RuleAttackWithWeapon == null ||
                !evt.RuleAttackWithWeapon.IsAttackOfOpportunity ||
                !evt.Weapon.Blueprint.Type.Category.Equals(Category))
                return;
            evt.AddTemporaryModifier(evt.Initiator.Stats.AdditionalAttackBonus
                .AddModifier(1, Fact, GetType().FullName,
                    ModifierDescriptor.Trait));
        }

        public void OnEventDidTrigger(RuleAttackRoll evt) { }
    }

    /// <summary>
    /// Holds the hidden +2 combat maneuver fact only while the owner wields a
    /// weapon of the category in either hand.
    /// </summary>
    [Serializable]
    internal sealed class HeirloomWeaponCombatManeuverCarrier :
        OwnedGameLogicComponent<UnitDescriptor>, IUnitEquipmentHandler,
        IUnitActiveEquipmentSetHandler, IUnitSubscriber
    {
        public WeaponCategory Category;
        public BlueprintFeature Feature;
        [JsonProperty]
        private Fact _appliedFact;

        public override void OnTurnOn() { Apply(); }

        public override void OnTurnOff() { Remove(); }

        public void HandleEquipmentSlotUpdated(ItemSlot slot,
            ItemEntity previousItem)
        {
            if (slot != null && ReferenceEquals(slot.Owner, Owner)) Apply();
        }

        public void HandleUnitChangeActiveEquipmentSet(UnitDescriptor unit)
        {
            if (ReferenceEquals(unit, Owner)) Apply();
        }

        private void Apply()
        {
            Remove();
            if (Owner == null || Owner.Body == null ||
                Owner.Body.IsPolymorphed || Feature == null ||
                !IsHeld(Owner.Body.PrimaryHand) &&
                !IsHeld(Owner.Body.SecondaryHand)) return;
            _appliedFact = Owner.AddFact(Feature, null, null);
        }

        private void Remove()
        {
            if (_appliedFact != null && Owner != null)
                Owner.RemoveFact(_appliedFact);
            _appliedFact = null;
        }

        private bool IsHeld(HandSlot hand)
        {
            ItemEntityWeapon weapon = hand == null ? null : hand.MaybeWeapon;
            return weapon != null && weapon.Blueprint != null &&
                weapon.Blueprint.Type != null &&
                weapon.Blueprint.Type.Category.Equals(Category);
        }
    }
}
