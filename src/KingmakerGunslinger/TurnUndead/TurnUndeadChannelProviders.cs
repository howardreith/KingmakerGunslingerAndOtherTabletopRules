using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Components;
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
            var route = new TurnUndeadChannelRoute(source, channel, null, requiredFacts);
            var requirements = new HashSet<BlueprintUnitFact>(route.RequiredFacts);
            if (!Providers.Any(entry => entry.Source == source && entry.Donor == channel &&
                requirements.SetEquals(entry.RequiredFacts)))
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
        }

        internal BlueprintFeature Source { get; }
        internal BlueprintAbility Donor { get; }
        internal BlueprintAbility Wrapper { get; private set; }
        internal BlueprintUnitFact[] RequiredFacts { get; }
        internal BlueprintAbility Direct { get; set; }
        internal BlueprintAbility Child { get; set; }
        internal bool PositiveHarm { get; set; }
        internal IReadOnlyList<TurnUndeadChannelRoute> AlternateGrants { get; set; } =
            Array.Empty<TurnUndeadChannelRoute>();

        internal AbilityResourceLogic Payment
        {
            get { return Donor == null ? null : Donor.GetComponent<AbilityResourceLogic>(); }
        }

        internal string Key
        {
            get
            {
                return BlueprintId.Parse(Donor.AssetGuid, "channel donor").Value + "." +
                    BlueprintId.Parse(Payment.RequiredResource.AssetGuid, "channel pool").Value;
            }
        }

        internal void ResolveWrapper()
        {
            var parent = Donor.Parent;
            Wrapper = parent != null && parent.GetComponent<AbilityVariants>()?.Variants?.Contains(Donor) == true
                ? parent : null;
        }

        internal bool IsAcquired(UnitDescriptor unit)
        {
            return TryGetDonor(unit, out _, requirePermission: false) != null;
        }

        internal bool HasDirectVariantGrantInPreview(UnitDescriptor unit)
        {
            // A real native preview can retain the granting fact and omit its directly
            // granted variant ability. Only an unconditional edge on that very fact
            // can resolve the missing variant for selection.
            return Representations.Any(path => path.Wrapper != null && path.HasGrantFacts(unit) &&
                path.Source.GetComponents<AddFacts>().Any(grant => !grant.DoNotRestoreMissingFacts &&
                    grant.Facts?.Contains(path.Donor) == true));
        }

        private bool HasGrantFacts(UnitDescriptor unit)
        {
            return RequiredFacts.All(unit.HasFact) && unit.GetFact(Source) is Fact grant &&
                grant.Active && grant.SourceItem == null;
        }

        private IEnumerable<TurnUndeadChannelRoute> Representations
        {
            get
            {
                yield return this;
                foreach (var path in AlternateGrants) yield return path;
            }
        }

        internal bool Watches(BlueprintFact fact)
        {
            return Representations.Any(path => path.Donor == fact || path.Wrapper == fact ||
                path.Source == fact ||
                path.RequiredFacts.Contains(fact as BlueprintUnitFact));
        }

        internal bool SharesPayment(TurnUndeadChannelRoute other)
        {
            return Payment.RequiredResource == other.Payment.RequiredResource &&
                (Source == other.Source || Donor == other.Donor);
        }

        internal bool HasMenuFor(UnitDescriptor unit)
        {
            BlueprintAbility menu = Child?.Parent;
            Ability wrapper = menu == null ? null : unit.Abilities.GetAbility(menu);
            return wrapper != null && wrapper.Active && wrapper.SourceItem == null && !wrapper.Hidden &&
                menu.GetComponent<AbilityVariants>()?.Variants?.Contains(Child) == true;
        }

        internal AbilityData TryGetDonor(UnitDescriptor caster, out TurnUndeadChannelRoute representation,
            bool requirePermission = true)
        {
            representation = null;
            if (caster == null) return null;
            foreach (var path in Representations)
            {
                if (!path.HasGrantFacts(caster)) continue;
                Ability learned = path.OwnedAbility(caster);
                if (learned == null) continue;
                AbilityData donor = learned.Blueprint == path.Donor ? learned.Data : new AbilityData(learned.Data, path.Donor);
                if (requirePermission && !TurnUndeadChannelAccess.MayUseDonor(donor)) continue;
                representation = path;
                return donor;
            }
            return null;
        }

        private Ability OwnedAbility(UnitDescriptor caster)
        {
            foreach (var ability in DirectGrants(Source))
                if ((ability == Donor || ability == Wrapper) && caster.Abilities.GetAbility(ability) is Ability learned &&
                    learned.Active && learned.SourceItem == null)
                    return learned;
            return null;
        }

        internal static IEnumerable<BlueprintAbility> DirectGrants(BlueprintFeature feature)
        {
            return feature.GetComponents<AddFacts>().Where(grant => grant.Facts != null)
                .SelectMany(grant => grant.Facts).OfType<BlueprintAbility>().Distinct();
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
            AddVersatileGrants(engine, routes);
            return routes.ToArray();
        }

        private static void AddVersatileGrants(Type engine, List<TurnUndeadChannelRoute> routes)
        {
            // CotW's hidden Versatile features grant the ability independently of the channel
            // registry's parent feature. Read those exact grant edges without broadening any
            // registered path or inheriting another path's required facts.
            var registered = routes.ToArray();
            foreach (string name in new[] { "versatile_channeler_positive", "versatile_channeler_positive_warpriest" })
            {
                try
                {
                    var feature = engine.GetField(name, BindingFlags.Public | BindingFlags.NonPublic |
                        BindingFlags.Static)?.GetValue(null) as BlueprintFeature;
                    if (feature == null) continue;
                    var grants = feature.GetComponents<AddFacts>().Where(add => add.Facts != null)
                        .SelectMany(add => add.Facts).OfType<BlueprintAbility>().ToArray();
                    foreach (var path in registered.Where(path => grants.Contains(path.Donor) ||
                        path.Wrapper != null && grants.Contains(path.Wrapper)))
                    {
                        if (!routes.Any(route => route.Source == feature && route.Donor == path.Donor))
                            routes.Add(new TurnUndeadChannelRoute(feature, path.Donor, path.Wrapper, null)
                            {
                                PositiveHarm = path.PositiveHarm
                            });
                    }
                }
                catch (Exception exception)
                {
                    TurnUndeadDiagnostics.Warning("cotw.versatile-channeler-grant-unavailable", name + ": " + exception.Message);
                }
            }
        }

        private static bool Accept<T>(T _) { return true; }

        internal static bool IsStonelordEarthChannel(BlueprintAbility donor)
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
            if (unit == null) return false;
            return Routes.Any(route => route.IsAcquired(unit) ||
                (state?.Unit == unit && route.HasDirectVariantGrantInPreview(unit)));
        }

        public override string GetUIText() { return "Channel positive energy"; }
    }

    internal sealed class TurnUndeadChannelAccess : BlueprintComponent, IAbilityAvailabilityProvider,
        IAbilityVisibilityProvider, IAbilityCasterChecker
    {
        internal TurnUndeadChannelRoute Route;

        public bool IsAvailableFor(AbilityData ability)
        {
            return Route?.TryGetDonor(ability.Caster, out _) != null;
        }

        public bool IsAbilityVisible(AbilityData ability)
        {
            AbilityData donor = Route?.TryGetDonor(ability.Caster, out _, requirePermission: false);
            return donor != null && DonorVisible(donor) &&
                (ability.Blueprint != Route.Direct || !Route.HasMenuFor(ability.Caster));
        }

        public bool CorrectCaster(UnitEntityData caster)
        {
            return Route?.TryGetDonor(caster?.Descriptor, out _) != null;
        }

        internal static bool MayUseDonor(AbilityData donor)
        {
            UnitEntityData caster = donor.Caster.Unit;
            AbilityData wrapper = OwningWrapper(donor);
            return caster != null && DonorVisible(donor) &&
                donor.Blueprint.CasterCheckers.All(checker => checker.CorrectCaster(caster)) &&
                donor.Blueprint.AvailabilityProviders.All(provider => provider is AbilityResourceLogic ||
                    provider.IsAvailableFor(donor)) &&
                (wrapper == null ||
                    wrapper.Blueprint.CasterCheckers.All(checker => checker.CorrectCaster(caster)) &&
                    wrapper.Blueprint.AvailabilityProviders.All(provider => provider.IsAvailableFor(wrapper)));
        }

        private static AbilityData OwningWrapper(AbilityData donor)
        {
            return donor.Fact != null && donor.Fact.Blueprint != donor.Blueprint ? donor.Fact.Data : null;
        }

        private static bool DonorVisible(AbilityData donor)
        {
            return donor.IsVisible() && OwningWrapper(donor)?.IsVisible() != false;
        }

        public string GetReason() { return "Requires this positive channel and permission to use it."; }
    }

    [HarmonyPatch(typeof(MechanicsContext), nameof(MechanicsContext.RecalculateAbilityParams))]
    internal static class TurnUndeadDonorParameters
    {
        private static bool Prefix(MechanicsContext __instance, ref AbilityParams ___m_Params)
        {
            if (!(__instance is AbilityExecutionContext turn)) return true;
            var route = turn.Ability.Blueprint.GetComponent<TurnUndeadChannelAccess>()?.Route;
            var donor = route?.TryGetDonor(turn.Ability.Caster, out _);
            var calculators = donor?.Blueprint.GetComponents<ContextAbilityParamsCalculator>().ToArray();
            if (calculators?.Length != 1) return true;
            // Kingmaker recalculates the context again in PrepareCast. Run the installed donor's
            // calculator with its real ability identity so its rulebook modifiers see that donor.
            ___m_Params = calculators[0].Calculate(donor.CreateExecutionContext(turn.ClickedTarget));
            return false;
        }
    }

    internal sealed class TurnUndeadChannelPayment : AbilityResourceLogic
    {
        internal TurnUndeadChannelRoute Route;

        public override int CalculateCost(AbilityData ability)
        {
            TurnUndeadChannelRoute representation;
            AbilityData donor = Route.TryGetDonor(ability.Caster, out representation);
            return donor == null ? Amount : representation.Payment.CalculateCost(donor);
        }

        public override bool IsAvailableFor(AbilityData ability)
        {
            TurnUndeadChannelRoute representation;
            AbilityData donor = Route.TryGetDonor(ability.Caster, out representation);
            return donor != null && representation.Payment.IsAvailableFor(donor);
        }

        public override void Spend(AbilityData ability)
        {
            TurnUndeadChannelRoute representation;
            AbilityData donor = Route.TryGetDonor(ability.Caster, out representation);
            if (donor != null) representation.Payment.Spend(donor);
        }
    }

    internal sealed class TurnUndeadChannelGrant : OwnedGameLogicComponent<UnitDescriptor>,
        IUnitGainFactHandler, IUnitLostFactHandler, IUnitGainLevelHandler, IAreaLoadingStagesHandler, IGlobalSubscriber
    {
        // Kingmaker instantiates a separate component per fact through Unity.
        // Blueprint references must survive that native clone.
        [SerializeField] private BlueprintAbility _action;

        // Retain the shipped conditional grant's saved field and component name.
        [JsonProperty]
        private Fact m_AppliedFact;

        internal BlueprintAbility Action { get { return _action; } }

        internal void Configure(TurnUndeadChannelRoute route)
        {
            _action = route.Direct;
        }

        public override void OnFactActivate() { Reconcile(); }

        public override void OnFactDeactivate() { Remove(); }

        public override void OnTurnOn() { Reconcile(); }

        public void OnAreaScenesLoaded() { }

        public void OnAreaLoadingComplete()
        {
            if (Fact.Active && Fact.IsTurnedOn) Reconcile();
        }

        public void HandleUnitGainFact(Fact fact) { OnSourceChange(fact); }

        public void HandleUnitLostFact(Fact fact) { OnSourceChange(fact); }

        public void HandleUnitGainLevel(UnitDescriptor unit, BlueprintCharacterClass @class)
        {
            if (unit == Owner) Reconcile();
        }

        private void OnSourceChange(Fact fact)
        {
            if (Route.Watches(fact.Blueprint)) Reconcile();
        }

        private TurnUndeadChannelRoute Route { get { return _action.GetComponent<TurnUndeadChannelAccess>().Route; } }

        private void Reconcile()
        {
            if (Route.IsAcquired(Owner))
            {
                Ability current = Owner.Abilities.GetAbility(_action);
                m_AppliedFact = (Fact)current ?? Owner.AddFact(_action);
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
