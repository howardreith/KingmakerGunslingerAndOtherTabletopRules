using System;
using Kingmaker.Items;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Actions
{
    internal enum FirearmHand
    {
        Primary = 0,
        Secondary = 1
    }

    internal sealed class ExactEquippedFirearmContext
    {
        internal ExactEquippedFirearmContext(
            ItemEntityWeapon weapon,
            FirearmDefinition definition,
            FirearmItemStateSnapshot firearm,
            FirearmCondition effectiveCondition)
            : this(weapon, definition, firearm, effectiveCondition, FirearmHand.Primary)
        {
        }

        internal ExactEquippedFirearmContext(
            ItemEntityWeapon weapon,
            FirearmDefinition definition,
            FirearmItemStateSnapshot firearm,
            FirearmCondition effectiveCondition,
            FirearmHand hand)
        {
            Hand = hand;
            Weapon = weapon ?? throw new ArgumentNullException("weapon");
            Definition = definition ?? throw new ArgumentNullException("definition");
            Firearm = firearm ?? throw new ArgumentNullException("firearm");
            EffectiveCondition = effectiveCondition;
        }

        internal ItemEntityWeapon Weapon { get; private set; }

        internal FirearmDefinition Definition { get; private set; }

        internal FirearmItemStateSnapshot Firearm { get; private set; }
        internal FirearmCondition EffectiveCondition { get; private set; }

        /// <summary>The hand slot that held this exact item when it was resolved.</summary>
        internal FirearmHand Hand { get; private set; }
    }
}
