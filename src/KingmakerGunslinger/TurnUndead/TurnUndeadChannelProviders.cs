using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Facts;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerGunslinger.Blueprints;
using Newtonsoft.Json;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerGunslinger.TurnUndead
{
    /// <summary>
    /// Registers a mod's acquired positive-channel capability during blueprint initialization.
    /// Supply its standard channel, including its existing resource logic, parameter calculator
    /// and caster permissions. Register one donor per payment route.
    /// </summary>
    public static class TurnUndeadChannelProviders
    {
        private static readonly List<TurnUndeadChannelRoute> Providers = new List<TurnUndeadChannelRoute>();
        private static bool _closed;

        public static void Register(BlueprintFeature source, BlueprintAbility channel, params BlueprintUnitFact[] requiredFacts)
        {
            if (_closed)
                throw new InvalidOperationException("Register positive channels before KMG's first blueprint-ready update.");
            var route = new TurnUndeadChannelRoute(source, channel, channel == null ? null : channel.Parent, requiredFacts);
            if (!Providers.Any(entry => entry.Source == source && entry.Donor == channel))
                Providers.Add(route);
        }

        internal static TurnUndeadChannelRoute[] CloseRegistration()
        {
            _closed = true;
            return Providers.ToArray();
        }
    }

    internal sealed class TurnUndeadChannelRoute
    {
        internal TurnUndeadChannelRoute(BlueprintFeature source, BlueprintAbility donor, BlueprintAbility wrapper,
            BlueprintUnitFact[] requiredFacts)
        {
            Source = source;
            Donor = donor;
            Wrapper = wrapper;
            RequiredFacts = requiredFacts == null ? Array.Empty<BlueprintUnitFact>() : requiredFacts.ToArray();
            GrantingFeatures = new[] { source };
        }

        internal BlueprintFeature Source { get; }
        internal BlueprintAbility Donor { get; }
        internal BlueprintAbility Wrapper { get; set; }
        internal BlueprintUnitFact[] RequiredFacts { get; }
        internal BlueprintFeature[] GrantingFeatures { get; set; }
        internal BlueprintAbility Direct { get; set; }
        internal BlueprintAbility Child { get; set; }
        internal bool PositiveHarm { get; set; }

        internal AbilityResourceLogic Payment
        {
            get { return Donor == null ? null : Donor.GetComponent<AbilityResourceLogic>(); }
        }

        internal string Key
        {
            get
            {
                return BlueprintId.Parse(Source.AssetGuid, "channel source").Value + "." +
                    BlueprintId.Parse(Payment.RequiredResource.AssetGuid, "channel pool").Value;
            }
        }

        internal bool IsAcquired(UnitDescriptor unit, FeatureSelectionState selection = null)
        {
            return IsAcquired(unit, GrantingFeatures, RequiredFacts, selection);
        }

        internal static bool IsAcquired(UnitDescriptor unit, BlueprintFeature[] grantingFeatures,
            BlueprintUnitFact[] requiredFacts, FeatureSelectionState selection = null)
        {
            return unit != null &&
                grantingFeatures.Any(feature => unit.HasFact(feature) ||
                    (selection != null && selection.IsSelectedInChildren(feature))) &&
                requiredFacts.All(fact => fact != null && (unit.HasFact(fact) ||
                    (selection != null && fact is BlueprintFeature feature && selection.IsSelectedInChildren(feature))));
        }

        internal AbilityData DonorData(UnitDescriptor caster)
        {
            var fact = caster.Abilities.GetAbility(Wrapper ?? Donor);
            if (fact == null) return new AbilityData(Donor, caster);
            return Wrapper == null ? fact.Data : new AbilityData(fact.Data, Donor);
        }

        internal void FindGrantingFeatures(IEnumerable<BlueprintFeature> features)
        {
            // CotW's Versatile Channeler grants the positive wrapper via a hidden feature.
            // Use that exact grant edge, including when the registry's original feature is absent.
            BlueprintAbility granted = Wrapper ?? Donor;
            GrantingFeatures = new[] { Source }.Concat(features.Where(feature => feature.GetComponents<AddFacts>()
                .Any(add => add.Facts != null && add.Facts.Contains(granted)))).Distinct().ToArray();
        }
    }

    internal static class TurnUndeadCotwChannels
    {
        internal static TurnUndeadChannelRoute[] Read(UnityModManager.ModEntry self)
        {
            var mod = TurnUndeadCotwPublication.ReadEntries(self)
                .SingleOrDefault(entry => entry.Info != null && entry.Info.Id == TurnUndeadCotwPublication.ModId);
            if (mod == null || !mod.Loaded || !mod.Active || mod.ErrorOnLoading || mod.Assembly == null)
                return Array.Empty<TurnUndeadChannelRoute>();

            Type engine = mod.Assembly.GetType(TurnUndeadCotwPublication.EngineTypeName, true);
            Type entryType = engine.GetNestedType("ChannelEntry");
            Type type = engine.GetNestedType("ChannelType");
            Type predicate = typeof(Predicate<>).MakeGenericType(entryType);
            MethodInfo read = engine.GetMethod("getChannels", BindingFlags.Public | BindingFlags.Static,
                null, new[] { predicate }, null);
            if (read == null || !typeof(IEnumerable).IsAssignableFrom(read.ReturnType))
                throw new MissingMethodException(engine.FullName, "getChannels(Predicate<ChannelEntry>)");
            FieldInfo ability = RequireField(entryType, "ability", typeof(BlueprintAbility));
            FieldInfo wrapper = RequireField(entryType, "base_ability", typeof(BlueprintAbility));
            FieldInfo source = RequireField(entryType, "parent_feature", typeof(BlueprintFeature));
            FieldInfo mode = RequireField(entryType, "channel_type", type);
            FieldInfo facts = RequireField(entryType, "required_facts", typeof(BlueprintUnitFact[]));
            object harm = Enum.Parse(type, "PositiveHarm");
            object heal = Enum.Parse(type, "PositiveHeal");
            MethodInfo accept = typeof(TurnUndeadCotwChannels).GetMethod(nameof(Accept),
                BindingFlags.NonPublic | BindingFlags.Static).MakeGenericMethod(entryType);
            var all = (IEnumerable)read.Invoke(null, new object[] { Delegate.CreateDelegate(predicate, accept) });
            if (all == null) throw new InvalidOperationException("CotW's public channel registry returned null.");

            var routes = new List<TurnUndeadChannelRoute>();
            foreach (object entry in all)
            {
                if (entry == null) continue;
                object flags = mode.GetValue(entry);
                if (!Equals(flags, harm) && !Equals(flags, heal)) continue;
                // Exact enum values exclude smite, quick, cones, lines and shield derivatives.
                var donor = (BlueprintAbility)ability.GetValue(entry);
                // TweakOrTreat 1.1.0 publishes Earth Channel with positive tags to reuse CotW's
                // derivatives, then replaces the target conditions with the Earth subtype.
                if (IsStonelordEarthChannel(donor)) continue;
                routes.Add(new TurnUndeadChannelRoute((BlueprintFeature)source.GetValue(entry),
                    donor, (BlueprintAbility)wrapper.GetValue(entry),
                    (BlueprintUnitFact[])facts.GetValue(entry)) { PositiveHarm = Equals(flags, harm) });
            }
            return routes.ToArray();
        }

        private static bool Accept<T>(T _) { return true; }

        private static bool IsStonelordEarthChannel(BlueprintAbility donor)
        {
            return donor != null && (donor.AssetGuid == "f1cf7fb96724480bbfc9b1d1c5ba0097" ||
                donor.AssetGuid == "732efcaf5bca4d7da9be0c587c065b46");
        }

        private static FieldInfo RequireField(Type entry, string name, Type type)
        {
            FieldInfo field = entry.GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (field == null || field.FieldType != type) throw new MissingFieldException(entry.FullName, name);
            return field;
        }
    }

    internal sealed class PrerequisiteTurnUndeadChannel : PrerequisiteFeaturesFromList
    {
        internal TurnUndeadChannelRoute[] Routes;

        public override bool Check(FeatureSelectionState selection, UnitDescriptor unit, LevelUpState state)
        {
            return Routes.Any(route => route.IsAcquired(unit, selection));
        }

        public override string GetUIText() { return "Channel positive energy"; }
    }

    internal sealed class TurnUndeadChannelAccess : BlueprintComponent, IAbilityAvailabilityProvider, IAbilityVisibilityProvider
    {
        internal TurnUndeadChannelRoute Route;

        public bool IsAvailableFor(AbilityData ability)
        {
            if (!IsAbilityVisible(ability)) return false;
            AbilityData donor = Route.DonorData(ability.Caster);
            return Route.Donor.AvailabilityProviders.All(provider => provider is AbilityResourceLogic ||
                provider.IsAvailableFor(donor));
        }

        public bool IsAbilityVisible(AbilityData ability)
        {
            if (!Route.IsAcquired(ability.Caster)) return false;
            AbilityData donor = Route.DonorData(ability.Caster);
            return Route.Donor.GetComponents<IAbilityVisibilityProvider>().All(provider => provider.IsAbilityVisible(donor));
        }

        public string GetReason() { return "Requires this positive channel and permission to use it."; }
    }

    internal sealed class TurnUndeadChannelPayment : AbilityResourceLogic
    {
        internal TurnUndeadChannelRoute Route;

        public override int CalculateCost(AbilityData ability)
        {
            return Route.Payment.CalculateCost(Route.DonorData(ability.Caster));
        }
    }

    internal sealed class TurnUndeadChannelGrant : OwnedGameLogicComponent<UnitDescriptor>,
        IUnitGainFactHandler, IUnitLostFactHandler, IUnitGainLevelHandler
    {
        // Kingmaker instantiates a separate component per fact through Unity.
        // Blueprint references must survive that native clone.
        [SerializeField] private BlueprintAbility _action;
        [SerializeField] private BlueprintFeature[] _grantingFeatures;
        [SerializeField] private BlueprintUnitFact[] _requiredFacts;

        // Retain the shipped conditional grant's saved field and component name.
        [JsonProperty]
        private Fact m_AppliedFact;

        internal BlueprintAbility Action { get { return _action; } }

        internal void Configure(TurnUndeadChannelRoute route)
        {
            _action = route.Direct;
            _grantingFeatures = route.GrantingFeatures;
            _requiredFacts = route.RequiredFacts;
        }

        public override void OnFactActivate() { Reconcile(); }

        public override void OnFactDeactivate() { Remove(); }

        public void HandleUnitGainFact(Fact fact) { OnSourceChange(fact); }

        public void HandleUnitLostFact(Fact fact) { OnSourceChange(fact); }

        public void HandleUnitGainLevel(UnitDescriptor unit, BlueprintCharacterClass @class)
        {
            if (unit == Owner) Reconcile();
        }

        private void OnSourceChange(Fact fact)
        {
            if (_grantingFeatures.Contains(fact.Blueprint as BlueprintFeature) ||
                _requiredFacts.Contains(fact.Blueprint as BlueprintUnitFact)) Reconcile();
        }

        private void Reconcile()
        {
            if (TurnUndeadChannelRoute.IsAcquired(Owner, _grantingFeatures, _requiredFacts))
            {
                if (m_AppliedFact == null)
                    m_AppliedFact = (Fact)Owner.Abilities.GetAbility(_action) ?? Owner.AddFact(_action);
                return;
            }
            Remove();
        }

        private void Remove()
        {
            Fact applied = m_AppliedFact ?? Owner.Abilities.GetAbility(_action);
            m_AppliedFact = null;
            if (applied != null) Owner.RemoveFact(applied);
        }
    }
}
