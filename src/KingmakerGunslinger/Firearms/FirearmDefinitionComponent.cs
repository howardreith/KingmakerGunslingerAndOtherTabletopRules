using System;
using Kingmaker.Blueprints;
using UnityEngine;

namespace KingmakerGunslinger.Firearms
{
    /// <summary>
    /// Passive marker/configuration component attached to firearm weapon blueprints.
    /// It stores immutable definition fields only. Loaded ammunition, item condition,
    /// jams, owners, and combat event state belong to later per-item services.
    /// </summary>
    [Serializable]
    public sealed class FirearmDefinitionComponent : BlueprintComponent
    {
        [SerializeField]
        private FirearmEra m_Era;

        [SerializeField]
        private FirearmKind m_Kind;

        [SerializeField]
        private int m_Capacity;

        [SerializeField]
        private int m_RangeIncrementFeet;

        [SerializeField]
        private bool m_HasFixedRangeIncrement;

        [SerializeField]
        private int m_MisfireValue;

        [SerializeField]
        private int m_MisfireBurstRadiusFeet;

        [SerializeField]
        private ReloadActionType m_BaseReloadAction;

        [SerializeField]
        private bool m_RequiresFreeHand;

        [SerializeField]
        private int m_RoundsPerAction;

        [SerializeField]
        private string m_AmmunitionId;

        [SerializeField]
        private bool m_IsScatter;

        // Create is the only writer of the fields above and nothing reads the component before it returns, so this never needs
        // clearing. A copy of the component starts without it.
        [NonSerialized]
        private FirearmDefinition _definition;

        internal FirearmDefinition Definition
        {
            get { return _definition ?? (_definition = BuildDefinition()); }
        }

        private FirearmDefinition BuildDefinition()
        {
            ReloadProfile reload = new ReloadProfile(
                m_BaseReloadAction,
                m_RequiresFreeHand,
                m_RoundsPerAction,
                new AmmunitionId(m_AmmunitionId));
            return new FirearmDefinition(
                m_Era,
                m_Kind,
                m_Capacity,
                m_HasFixedRangeIncrement ? (int?)m_RangeIncrementFeet : null,
                m_MisfireValue,
                m_MisfireBurstRadiusFeet,
                reload,
                m_IsScatter);
        }

        internal static FirearmDefinitionComponent Create(FirearmDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException("definition");
            }

            FirearmDefinitionComponent component =
                ScriptableObject.CreateInstance<FirearmDefinitionComponent>();
            component.m_Era = definition.Era;
            component.m_Kind = definition.Kind;
            component.m_Capacity = definition.Capacity;
            component.m_HasFixedRangeIncrement = definition.HasFixedRangeIncrement;
            component.m_RangeIncrementFeet = definition.FixedRangeIncrementFeet.GetValueOrDefault();
            component.m_MisfireValue = definition.MisfireValue;
            component.m_MisfireBurstRadiusFeet = definition.MisfireBurstRadiusFeet;
            component.m_BaseReloadAction = definition.Reload.BaseAction;
            component.m_RequiresFreeHand = definition.Reload.RequiresFreeHand;
            component.m_RoundsPerAction = definition.Reload.RoundsPerAction;
            component.m_AmmunitionId = definition.Reload.Ammunition.Value;
            component.m_IsScatter = definition.IsScatter;
            return component;
        }
    }
}
