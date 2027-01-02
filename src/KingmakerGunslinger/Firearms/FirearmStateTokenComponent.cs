using System;
using Kingmaker.Blueprints;
using UnityEngine;

namespace KingmakerGunslinger.Firearms
{
    /// <summary>
    /// Passive marker carried by a no-op weapon-enchantment blueprint. The item
    /// enchantment instance is the candidate serialized carrier; this component defines
    /// the strict state represented by its stable blueprint GUID.
    /// </summary>
    [Serializable]
    public sealed class FirearmStateTokenComponent : BlueprintComponent
    {
        [SerializeField]
        private string m_TokenId;

        [SerializeField]
        private int m_SchemaVersion;

        [SerializeField]
        private int m_LoadedRounds;

        [SerializeField]
        private string m_LoadedAmmunitionId;

        [SerializeField]
        private FirearmCondition m_Condition;

        // Double-barreled states only; the next barrel is 1 or 2, and 0 for every other state.
        [SerializeField]
        private string m_FirstBarrelAmmunitionId;

        [SerializeField]
        private string m_SecondBarrelAmmunitionId;

        [SerializeField]
        private int m_NextBarrel;

        internal string TokenId
        {
            get { return m_TokenId; }
        }

        internal FirearmStateTokenDefinition Definition
        {
            get
            {
                AmmunitionId ammunition = Ammunition(m_LoadedAmmunitionId);
                if (m_NextBarrel != 0)
                    return new FirearmStateTokenDefinition(m_TokenId, FirearmState.WithBarrels(new FirearmBarrels(
                        Ammunition(m_FirstBarrelAmmunitionId), Ammunition(m_SecondBarrelAmmunitionId), m_NextBarrel - 1), m_Condition));
                return new FirearmStateTokenDefinition(
                    m_TokenId,
                    new FirearmState(
                        m_SchemaVersion,
                        m_LoadedRounds,
                        ammunition,
                        m_Condition));
            }
        }

        private static AmmunitionId Ammunition(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : new AmmunitionId(value);
        }

        internal static FirearmStateTokenComponent Create(
            FirearmStateTokenDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException("definition");
            }

            FirearmStateTokenComponent component =
                ScriptableObject.CreateInstance<FirearmStateTokenComponent>();
            component.m_TokenId = definition.TokenId;
            component.m_SchemaVersion = definition.State.SchemaVersion;
            component.m_LoadedRounds = definition.State.LoadedRounds;
            component.m_LoadedAmmunitionId = definition.State.LoadedAmmunition == null
                ? null
                : definition.State.LoadedAmmunition.Value;
            component.m_Condition = definition.State.Condition;
            FirearmBarrels barrels = definition.State.Barrels;
            if (barrels != null)
            {
                component.m_FirstBarrelAmmunitionId = barrels.First == null ? null : barrels.First.Value;
                component.m_SecondBarrelAmmunitionId = barrels.Second == null ? null : barrels.Second.Value;
                component.m_NextBarrel = barrels.Next + 1;
            }
            if (!definition.Equals(component.Definition))
            {
                throw new InvalidOperationException(
                    "The firearm-state token component failed its definition round-trip.");
            }

            return component;
        }
    }
}
