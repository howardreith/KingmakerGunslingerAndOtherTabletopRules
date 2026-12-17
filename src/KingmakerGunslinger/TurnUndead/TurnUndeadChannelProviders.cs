using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI._ConsoleUI.Overtips;
using Kingmaker.UI.CombatText;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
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
        private static readonly List<(BlueprintAbility Harm, BlueprintAbility Heal)> Counterparts =
            new List<(BlueprintAbility Harm, BlueprintAbility Heal)>();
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

        /// <summary>
        /// Identifies two already declared positive-channel donors as representations
        /// of one capability and resource pool when a registry has competing roles.
        /// This declares identity only. Each donor keeps its own acquired grants and checks.
        /// </summary>
        public static void RegisterCounterparts(BlueprintAbility positiveHarm, BlueprintAbility positiveHeal)
        {
            if (_closed)
                throw new InvalidOperationException("Register channel counterparts before KMG's first blueprint-ready update.");
            if (positiveHarm == null || positiveHeal == null || positiveHarm == positiveHeal)
                throw new ArgumentException("Channel counterparts must be two distinct positive-channel abilities.");
            var pair = (positiveHarm, positiveHeal);
            if (!Counterparts.Contains(pair)) Counterparts.Add(pair);
        }

        internal static IReadOnlyList<(BlueprintAbility Harm, BlueprintAbility Heal)> DeclaredCounterparts => Counterparts;

        internal static TurnUndeadChannelRoute[] CloseRegistration()
        {
            _closed = true;
            return Providers.ToArray();
        }
    }

    internal sealed class TurnUndeadChannelRoute
    {
        // Kingmaker 2.1.7b serializes the exact facts granted by each live AddFacts instance.
        private static readonly FieldInfo AppliedFacts = AccessTools.Field(typeof(AddFacts), "m_AppliedFacts");
        private readonly BlueprintAbility _declaredWrapper;
        private BlueprintAbility[] _wrappers = Array.Empty<BlueprintAbility>();
        private bool _grantsDonorDirectly;

        internal TurnUndeadChannelRoute(BlueprintFeature source, BlueprintAbility donor, BlueprintAbility wrapper,
            BlueprintUnitFact[] requiredFacts)
        {
            Source = source;
            Donor = donor;
            _declaredWrapper = wrapper;
            RequiredFacts = requiredFacts == null ? Array.Empty<BlueprintUnitFact>() : requiredFacts.ToArray();
        }

        internal BlueprintFeature Source { get; }
        internal BlueprintAbility Donor { get; }
        internal BlueprintAbility Wrapper { get; private set; }
        internal BlueprintUnitFact[] RequiredFacts { get; }
        internal BlueprintAbility Direct { get; set; }
        internal BlueprintAbility SavedDirect { get; set; }
        internal BlueprintAbility ReleasedChild { get; set; }
        internal BlueprintAbility Child
        {
            get { return ReleasedChild ?? MenuForms.Select(form => form.Value).FirstOrDefault(); }
        }

        // Ordered for presentation only. Each successful child has its own saved identity.
        internal List<KeyValuePair<BlueprintAbility, BlueprintAbility>> MenuForms { get; } =
            new List<KeyValuePair<BlueprintAbility, BlueprintAbility>>();
        internal IEnumerable<BlueprintAbility> Actions
        {
            get
            {
                // An existing pin can still cast from a verified wrapper when its released
                // child has no current menu placement.
                var releasedPin = GrantedWrappers.Any() ? ReleasedChild : null;
                return new[] { Direct, SavedDirect, releasedPin }.Concat(MenuForms.Select(form => form.Value))
                    .Where(action => action != null).Distinct();
            }
        }
        internal string ValidatedDonorGuid { get; set; }
        internal BlueprintAbilityResource AdmittedPool { get; set; }
        internal string CapabilityDonorGuid { get; set; }
        internal bool PositiveHarm { get; set; }
        internal bool CotwBaseRegistration { get; set; }
        internal bool ArchivedOnly { get; set; }
        internal List<TurnUndeadArchivedPair> ArchivedAsHarm { get; } = new List<TurnUndeadArchivedPair>();
        internal List<TurnUndeadArchivedPair> ArchivedAsHeal { get; } = new List<TurnUndeadArchivedPair>();
        internal Dictionary<BlueprintAbility, HashSet<string>> SavedWrapperDonors { get; } =
            new Dictionary<BlueprintAbility, HashSet<string>>();
        internal HashSet<string> DormantSharedDirectDonors { get; } = new HashSet<string>(StringComparer.Ordinal);
        internal BlueprintCharacterClass StockDcClass { get; set; }
        internal StatType StockDcStat { get; set; }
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
                return (CapabilityDonorGuid ?? ValidatedDonorGuid) + "." +
                    BlueprintId.Parse(Payment.RequiredResource.AssetGuid, "channel pool").Value;
            }
        }

        internal BlueprintAbility DeclaredRoot => _declaredWrapper;

        internal bool HasVerifiedDeclaredRoot(LibraryScriptableObject library)
        {
            return _declaredWrapper == Donor || HasVerifiedWrapper(library, _declaredWrapper);
        }

        internal bool HasVerifiedWrapper(LibraryScriptableObject library, BlueprintAbility wrapper) =>
            IsWrapper(wrapper) && TurnUndeadBlueprints.IsRegistered(library, wrapper);

        internal BlueprintAbility[] ReadGrantRoots(LibraryScriptableObject library)
        {
            if (AppliedFacts?.FieldType != typeof(List<Fact>))
                throw new InvalidOperationException("This Kingmaker version has no supported AddFacts ownership field.");
            return DirectGrants(Source).Where(root => root == Donor || IsWrapper(root)).Where(root =>
            {
                if (TurnUndeadBlueprints.IsRegistered(library, root)) return true;
                TurnUndeadDiagnostics.Warning("provider.menu-unavailable", ValidatedDonorGuid +
                    ": the granted root is not the registered blueprint for its GUID.");
                return false;
            }).ToArray();
        }

        internal void BindGrantRoots(IEnumerable<BlueprintAbility> roots)
        {
            var applicable = roots.ToArray();
            _grantsDonorDirectly = applicable.Contains(Donor);
            _wrappers = applicable.Where(root => root != Donor)
                .OrderByDescending(wrapper => wrapper == Donor.Parent)
                .ThenByDescending(wrapper => wrapper == _declaredWrapper)
                .ThenBy(wrapper => wrapper.AssetGuid, StringComparer.Ordinal).ToArray();
            Wrapper = _wrappers.FirstOrDefault();
        }

        private bool IsWrapper(BlueprintAbility ability)
        {
            return ability != null && ability.GetComponent<AbilityVariants>()?.Variants?.Contains(Donor) == true;
        }

        internal IEnumerable<BlueprintAbility> GrantedWrappers
        {
            get
            {
                return Representations.SelectMany(path => path._wrappers)
                    .Distinct().OrderByDescending(wrapper => wrapper == Wrapper)
                    .ThenBy(wrapper => wrapper.AssetGuid, StringComparer.Ordinal);
            }
        }

        internal IEnumerable<BlueprintAbility> OwnWrappers => _wrappers;

        internal BlueprintAbility ReleasedWrapper(BlueprintAbility donor, BlueprintFeature source)
        {
            if (donor == null) return null;
            var paths = Representations.Where(path => path.Donor == donor).ToArray();
            var wrappers = paths.SelectMany(path => path._wrappers).Distinct().ToArray();
            var original = paths.Where(path => path.Source == source).SelectMany(path => path._wrappers).Distinct().ToArray();
            if (original.Contains(donor.Parent)) return donor.Parent;
            if (original.Length == 1) return original[0];
            // The stock heal donor may retain the very same wrapper after harm loses payment.
            if (HasWrapper(donor.Parent)) return donor.Parent;
            return wrappers.Length == 1 ? wrappers[0] : null;
        }

        internal bool GrantsNativeDirectly => _grantsDonorDirectly;

        internal bool OwnsExactDirectGrant(UnitDescriptor unit, Ability ability)
        {
            if (!_grantsDonorDirectly || ability?.Active != true || ability.SourceItem != null ||
                ability.Blueprint != Donor) return false;
            var grant = FindOwnedGrant(unit);
            return grant != null && grant.SelectComponents<AddFacts>().Any(add =>
                add.Facts?.Contains(Donor) == true && AppliedFacts?.GetValue(add) is IEnumerable<Fact> applied &&
                applied.Any(fact => ReferenceEquals(fact, ability)));
        }

        internal bool HasWrapper(BlueprintAbility wrapper)
        {
            return wrapper != null && (Representations.Any(path => path._wrappers.Contains(wrapper)) ||
                ArchivedAsHarm.Any(pair => pair.HealOrigin == wrapper));
        }

        internal bool IsAcquired(UnitDescriptor unit)
        {
            return FindDirectDonor(unit, out _) != null;
        }

        internal bool HasReachableAction(UnitDescriptor unit)
        {
            return Direct != null && IsAcquired(unit) || MenuForms.Any(form =>
                IsPublished(form) && FindDonor(unit, out _, menu: form.Key) != null);
        }

        private static bool IsPublished(KeyValuePair<BlueprintAbility, BlueprintAbility> form)
        {
            return form.Value.Parent == form.Key &&
                form.Key.GetComponent<AbilityVariants>()?.Variants?.Contains(form.Value) == true;
        }

        internal bool HasDirectVariantGrantInPreview(UnitDescriptor unit)
        {
            // A real native preview can retain the granting fact and omit its directly
            // granted variant ability. Only an unconditional edge on that very fact
            // can resolve the missing variant for selection.
            return Direct != null && Representations.Any(path => path._grantsDonorDirectly &&
                path.IsWrapper(path.Donor.Parent) && path.FindGrantFact(unit) != null &&
                path.Source.GetComponents<AddFacts>().Any(grant => !grant.DoNotRestoreMissingFacts &&
                    grant.Facts?.Contains(path.Donor) == true));
        }

        private Fact FindGrantFact(UnitDescriptor unit)
        {
            return RequiredFacts.All(unit.HasFact) ? FindOwnedGrant(unit) : null;
        }

        private Fact FindOwnedGrant(UnitDescriptor unit)
        {
            return unit.GetFact(Source) is Fact grant && grant.Active && grant.SourceItem == null ? grant : null;
        }

        internal IEnumerable<TurnUndeadChannelRoute> Representations
        {
            get
            {
                yield return this;
                foreach (var path in AlternateGrants) yield return path;
            }
        }

        internal bool Watches(BlueprintFact fact)
        {
            return Representations.Concat(ArchivedAsHarm.Where(pair => pair.HealRoute != null)
                    .SelectMany(pair => pair.HealRoute.Representations))
                .Any(path => path.Donor == fact || path._wrappers.Contains(fact as BlueprintAbility) ||
                    path.Source == fact || path.RequiredFacts.Contains(fact as BlueprintUnitFact));
        }

        internal bool ShownByArchivedPair(UnitDescriptor unit) => ArchivedAsHeal.Any(pair => pair.Recognized(unit) &&
            (pair.HarmRoute.VisibleMenu(unit, out _) != null ||
                pair.HarmRoute.Direct != null && pair.HarmRoute.IsDirectVisible(unit)));

        internal BlueprintAbility VisibleMenu(UnitDescriptor unit, out Ability wrapperFact)
        {
            var menu = FindLocalMenu(unit, out wrapperFact, funded: true);
            if (menu != null || Direct != null && FindDonor(unit, out _, TurnUndeadChannelAccess.CanCastDonor) != null)
                return menu;
            return FindLocalMenu(unit, out wrapperFact, funded: false);
        }

        private BlueprintAbility FindLocalMenu(UnitDescriptor unit, out Ability wrapperFact, bool funded)
        {
            wrapperFact = null;
            Predicate<AbilityData> accept;
            if (funded) accept = TurnUndeadChannelAccess.CanCastDonor;
            else accept = TurnUndeadChannelAccess.DonorVisible;
            foreach (var form in MenuForms)
            {
                if (!IsPublished(form)) continue;
                var donor = FindDonor(unit, out _, accept, form.Key);
                if (donor == null) continue;
                wrapperFact = donor.Fact;
                return form.Value;
            }
            return null;
        }

        internal bool IsDirectVisible(UnitDescriptor unit) =>
            FindDonor(unit, out _, TurnUndeadChannelAccess.DonorVisible) != null;

        internal bool IsMenu(BlueprintAbility ability)
        {
            return MenuForms.Any(form => form.Value == ability) || ReleasedChild == ability;
        }

        internal AbilityData FindCastDonor(AbilityData action, out TurnUndeadChannelRoute representation) =>
            FindActionDonor(action, out representation, TurnUndeadChannelAccess.CanCastDonor);

        internal AbilityData FindActionDonor(AbilityData action, out TurnUndeadChannelRoute representation,
            Predicate<AbilityData> accept)
        {
            if (!IsMenu(action.Blueprint))
                return FindDirectDonor(action.Caster, out representation, accept);
            var menu = FindActionMenu(action);
            representation = null;
            return menu == null ? null : FindDonor(action.Caster, out representation, accept, menu);
        }

        private BlueprintAbility FindActionMenu(AbilityData action)
        {
            // The native variant origin is serialized even when the learned Fact is not.
            var menu = action.ConvertedFrom?.Blueprint ?? action.Fact?.Blueprint ?? action.Blueprint.Parent;
            return HasWrapper(menu) && (action.Blueprint == ReleasedChild || menu == action.Blueprint.Parent)
                ? menu : null;
        }

        internal AbilityData RebindPin(AbilityData action)
        {
            if (IsMenu(action.Blueprint))
            {
                var menu = FindActionMenu(action);
                if (menu == null) return null;
                var wrapper = FindLearnedDonor(action.Caster, out _, null, menu, requireFacts: false)?.Fact;
                return wrapper == null ? null : new AbilityData(wrapper.Data, action.Blueprint);
            }

            if (action.Blueprint != Direct && action.Blueprint != SavedDirect) return null;
            var current = action.Caster.Abilities.GetAbility(action.Blueprint);
            if (current?.Active == true) return current.Data;
            // A saved identity can keep its slot while its exact current grant is
            // temporarily gated. The detached data cannot supply cast authority.
            return FindDirectDonor(action.Caster, out _, requireFacts: false) != null
                ? new AbilityData(action.Blueprint, action.Caster) : null;
        }

        internal AbilityData FindDonor(UnitDescriptor caster, out TurnUndeadChannelRoute representation,
            Predicate<AbilityData> accept = null, BlueprintAbility menu = null) =>
            FindLearnedDonor(caster, out representation, accept, menu, requireFacts: true);

        internal AbilityData FindDirectDonor(UnitDescriptor caster, out TurnUndeadChannelRoute representation,
            Predicate<AbilityData> accept = null, bool requireFacts = true) =>
            FindLearnedDonor(caster, out representation, accept, null, requireFacts);

        private AbilityData FindLearnedDonor(UnitDescriptor caster, out TurnUndeadChannelRoute representation,
            Predicate<AbilityData> accept, BlueprintAbility menu, bool requireFacts)
        {
            representation = null;
            if (caster == null) return null;
            var ordinary = ArchivedOnly ? Enumerable.Empty<TurnUndeadChannelRoute>() : Representations;
            var migrated = ArchivedAsHarm.Where(pair => pair.Allows(caster, menu))
                .SelectMany(pair => pair.HealRoute.Representations);
            foreach (var path in ordinary.Concat(migrated))
            {
                var grant = requireFacts ? path.FindGrantFact(caster) : path.FindOwnedGrant(caster);
                if (grant == null) continue;
                foreach (var add in grant.SelectComponents<AddFacts>())
                {
                    if (!(AppliedFacts?.GetValue(add) is IEnumerable<Fact> applied)) continue;
                    foreach (var learned in applied.OfType<Ability>())
                    {
                        if (!learned.Active || learned.SourceItem != null ||
                            (menu != null && learned.Blueprint != menu) ||
                            (!(path._grantsDonorDirectly && learned.Blueprint == path.Donor) &&
                                !path._wrappers.Contains(learned.Blueprint))) continue;
                        AbilityData donor = learned.Blueprint == path.Donor ? learned.Data : new AbilityData(learned.Data, path.Donor);
                        if (accept != null && !accept(donor)) continue;
                        representation = path;
                        return donor;
                    }
                }
            }
            return null;
        }

        internal static IEnumerable<BlueprintAbility> DirectGrants(BlueprintFeature feature)
        {
            return (feature?.GetComponents<AddFacts>() ?? Enumerable.Empty<AddFacts>()).Where(grant => grant.Facts != null)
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
                    (BlueprintUnitFact[])facts.GetValue(entry)) { PositiveHarm = Equals(flags, harm), CotwBaseRegistration = true });
            }
            return routes.ToArray();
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
            return Routes.Any(route => route.HasReachableAction(unit) ||
                (state?.Unit == unit && route.HasDirectVariantGrantInPreview(unit)));
        }

        public override string GetUIText() { return "Channel positive energy"; }
    }

    // A legacy derived key proves neither a pair nor casting permission. For an
    // ambiguous unlisted provider require the old owner's exact engine-owned
    // native grants and matching feat-granted direct before associating its roles.
    internal sealed class TurnUndeadArchivedPair
    {
        // Dormant is only an inference result: saved evidence of an older shared
        // heal menu without saved native ownership of its harm root. When that
        // evidence is unique it is recognized with wrapper scope.
        internal enum Access { None, Wrapper, Capability, Dormant }

        private sealed class Recognition
        {
            internal Access Scope;
        }

        private readonly ConditionalWeakTable<UnitDescriptor, Recognition> _owners =
            new ConditionalWeakTable<UnitDescriptor, Recognition>();

        internal TurnUndeadArchivedPair(BlueprintFeature source, BlueprintAbility harm, BlueprintAbility harmOrigin,
            BlueprintAbility heal, BlueprintAbility healOrigin, BlueprintAbilityResource pool)
        {
            Source = source;
            Harm = harm;
            HarmOrigin = harmOrigin;
            Heal = heal;
            HealOrigin = healOrigin;
            Pool = pool;
        }

        internal BlueprintFeature Source { get; }
        internal BlueprintAbility Harm { get; }
        internal BlueprintAbility HarmOrigin { get; }
        internal BlueprintAbility Heal { get; }
        internal BlueprintAbility HealOrigin { get; }
        internal BlueprintAbilityResource Pool { get; }
        internal TurnUndeadChannelRoute HarmRoute { get; private set; }
        internal TurnUndeadChannelRoute HealRoute { get; private set; }

        internal string StateKey => "$KMG_TurnUndead_ArchivedPair_" + Source.AssetGuid + "." +
            Harm.AssetGuid + "." + HarmOrigin.AssetGuid + "." + Heal.AssetGuid + "." + HealOrigin.AssetGuid + "." + Pool.AssetGuid;

        internal void BindHarm(TurnUndeadChannelRoute route)
        {
            HarmRoute = route;
            route.ArchivedAsHarm.Add(this);
        }

        internal void BindHeal(TurnUndeadChannelRoute route)
        {
            HealRoute = route;
            route.ArchivedAsHeal.Add(this);
        }

        internal Access RecognizedScope(UnitDescriptor owner) =>
            owner != null && _owners.TryGetValue(owner, out var value) ? value.Scope : Access.None;

        internal bool Recognized(UnitDescriptor owner) => RecognizedScope(owner) != Access.None;

        internal bool Allows(UnitDescriptor owner, BlueprintAbility menu)
        {
            var scope = RecognizedScope(owner);
            return scope == Access.Capability || scope == Access.Wrapper && menu == HealOrigin;
        }

        internal void Recognize(UnitDescriptor owner, Access scope) =>
            _owners.GetValue(owner, _ => new Recognition()).Scope = scope;


        internal bool? ReadPreviousMarker(Fact feat) => ReadField(feat, StateKey, "Preserved") as bool?;

        private bool HasGrant(Fact feat, HashSet<Ability> abilities, BlueprintAbility donor)
        {
            string grant = "$KMG_TurnUndead_Grant_" + donor.AssetGuid + "." + Pool.AssetGuid;
            return ReadField(feat, grant, "m_AppliedFact") is Ability direct &&
                direct.Blueprint == (donor == Harm ? HarmRoute.Direct : HealRoute.Direct) &&
                direct.SourceItem == null && abilities.Contains(direct);
        }

        internal Access InferOldScope(UnitDescriptor owner, Fact feat, HashSet<Ability> abilities)
        {
            if (!HasGrant(feat, abilities, Harm) || HasGrant(feat, abilities, Heal)) return Access.None;
            var native = owner.GetFact(Source);
            if (native == null || native.SourceItem != null) return Access.None;
            var saved = Source.GetComponents<AddFacts>().SelectMany(add =>
                (ReadField(native, add.name, "m_AppliedFacts") as IEnumerable<Fact> ?? Enumerable.Empty<Fact>())
                    .OfType<Ability>()).Where(ability => ability.SourceItem == null && abilities.Contains(ability)).ToArray();
            if (!saved.Any(ability => ability.Blueprint == HealOrigin)) return Access.None;
            if (saved.Any(ability => ability.Blueprint == HarmOrigin)) return Access.Capability;
            // Identity is decided from saved evidence only. Current permissions or
            // availability never choose between competing historical counterparts.
            return Access.Dormant;
        }

        private static readonly FieldInfo SavedComponents = AccessTools.Field(typeof(Fact), "m_ComponentsData");

        // A saved Turn feat with grant components predates the current format
        // only when the format component itself is absent from its saved data.
        internal static bool HasSavedTurnState(Fact feat)
        {
            if (!(SavedComponents?.GetValue(feat) is IEnumerable entries)) return false;
            foreach (object entry in entries)
                if (entry.GetType().GetField("ComponentName")?.GetValue(entry) is string name &&
                    name.StartsWith("$KMG_TurnUndead_Grant_", StringComparison.Ordinal)) return true;
            return false;
        }

        internal static object ReadField(Fact fact, string name, string member)
        {
            if (!(SavedComponents?.GetValue(fact) is IEnumerable entries)) return null;
            foreach (object entry in entries)
            {
                var type = entry.GetType();
                if (!Equals(type.GetField("ComponentName")?.GetValue(entry), name)) continue;
                return (type.GetField("Data")?.GetValue(entry) as IDictionary)?[member];
            }
            return null;
        }
    }

    internal sealed class TurnUndeadArchiveState : OwnedGameLogicComponent<UnitDescriptor>
    {
        internal const string ComponentName = "$KMG_TurnUndead_GrantFormat";
        internal const string CurrentFormat = "verified-acquisitions-v1";
        [JsonProperty] internal string Format;
        [JsonProperty] internal string CapabilityPairs;
        // Round 27 wrote possible counterparts into this field. Keep the field
        // readable for migration, but never use it to restore authority.
        [JsonProperty] internal string WrapperPairs;
        [JsonProperty] internal string VerifiedWrapperPairs;

        // A loaded legacy feat whose inference did not run keeps its native
        // evidence available to a later load instead of becoming current-format.
        // Keyed by the loaded fact: a later new acquisition is stamped normally.
        private static readonly ConditionalWeakTable<Fact, object> UnevaluatedLegacy =
            new ConditionalWeakTable<Fact, object>();

        internal static void MarkUnevaluated(Fact feat) => UnevaluatedLegacy.GetValue(feat, _ => new object());

        internal static bool IsUnevaluated(Fact feat) => feat != null && UnevaluatedLegacy.TryGetValue(feat, out _);

        public override void OnFactActivate()
        {
            if (!IsUnevaluated(Fact)) Format = CurrentFormat;
        }

        internal static string[] ReadKeys(object value) =>
            (value as string ?? string.Empty).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

        internal void Save(UnitDescriptor owner, IEnumerable<TurnUndeadArchivedPair> pairs)
        {
            WrapperPairs = null;
            if (IsUnevaluated(Fact))
            {
                Format = null;
                return;
            }
            Format = CurrentFormat;
            var recognized = pairs.ToArray();
            CapabilityPairs = WriteKeys(CapabilityPairs, recognized.Where(pair =>
                pair.RecognizedScope(owner) == TurnUndeadArchivedPair.Access.Capability));
            // Only a uniquely identified association is persisted. An ambiguous
            // candidate is never trusted on a later load or after a permission change.
            VerifiedWrapperPairs = WriteKeys(VerifiedWrapperPairs, recognized.Where(pair =>
                pair.RecognizedScope(owner) == TurnUndeadArchivedPair.Access.Wrapper));
        }

        private static string WriteKeys(string previous, IEnumerable<TurnUndeadArchivedPair> pairs) =>
            string.Join(",", ReadKeys(previous).Concat(pairs.Select(pair => pair.StateKey)).Distinct());
    }

    [HarmonyPatch(typeof(UnitDescriptor), nameof(UnitDescriptor.PostLoad))]
    internal static class TurnUndeadArchivedPairLoad
    {
        private static void Prefix(UnitDescriptor __instance)
        {
            var set = TurnUndeadModule.Blueprints;
            if (set == null) return;
            object format = null;
            Fact feat = null;
            try
            {
                feat = __instance.GetFact(set.Feat) as Fact;
                if (feat == null || feat.SourceItem != null) return;
                string component = TurnUndeadArchiveState.ComponentName;
                format = TurnUndeadArchivedPair.ReadField(feat, component, nameof(TurnUndeadArchiveState.Format));
                // Components are not yet instantiated on a deserialized fact here.
                if (format == null && set.Feat.GetComponent<TurnUndeadArchiveState>() != null &&
                    TurnUndeadArchivedPair.HasSavedTurnState(feat) && set.ArchivedPairs.Count == 0)
                {
                    TurnUndeadArchiveState.MarkUnevaluated(feat);
                    return;
                }
                if (set.ArchivedPairs.Count == 0) return;
                var capabilities = TurnUndeadArchiveState.ReadKeys(
                    TurnUndeadArchivedPair.ReadField(feat, component, nameof(TurnUndeadArchiveState.CapabilityPairs)));
                var wrappers = TurnUndeadArchiveState.ReadKeys(
                    TurnUndeadArchivedPair.ReadField(feat, component, nameof(TurnUndeadArchiveState.VerifiedWrapperPairs)));
                var abilities = new HashSet<Ability>(__instance.Abilities.Enumerable);

                TurnUndeadArchivedPair.Access ReadScope(TurnUndeadArchivedPair pair)
                {
                    if (format != null)
                    {
                        if (!Equals(format, TurnUndeadArchiveState.CurrentFormat)) return TurnUndeadArchivedPair.Access.None;
                        if (capabilities.Contains(pair.StateKey)) return TurnUndeadArchivedPair.Access.Capability;
                        return wrappers.Contains(pair.StateKey) ? TurnUndeadArchivedPair.Access.Wrapper
                            : TurnUndeadArchivedPair.Access.None;
                    }
                    var previous = pair.ReadPreviousMarker(feat);
                    if (previous.HasValue)
                        return previous.Value ? TurnUndeadArchivedPair.Access.Capability : TurnUndeadArchivedPair.Access.None;
                    return pair.InferOldScope(__instance, feat, abilities);
                }

                // Every candidate with saved evidence takes part in the uniqueness
                // decision before any scope is granted.
                var witnessed = set.ArchivedPairs.Select(pair => (Pair: pair, Scope: ReadScope(pair)))
                    .Where(entry => entry.Scope != TurnUndeadArchivedPair.Access.None).ToArray();
                foreach (var entry in witnessed)
                {
                    var pair = entry.Pair;
                    // The same harm/heal association can be archived on several heal
                    // wrappers. Only a different counterpart makes it ambiguous.
                    if (witnessed.Where(other => other.Pair.Pool == pair.Pool &&
                            (other.Pair.Harm == pair.Harm || other.Pair.Heal == pair.Heal))
                        .Select(other => (other.Pair.Harm, other.Pair.Heal)).Distinct().Count() != 1)
                    {
                        // The old action keeps its identity but stays unavailable; the
                        // current Turn actions are offered through the normal menu.
                        TurnUndeadDiagnostics.Info("provider.archived-pair-ambiguous", "harm=" + pair.Harm.AssetGuid +
                            ";heal=" + pair.Heal.AssetGuid + ";pool=" + pair.Pool.AssetGuid + ";evidence=" + entry.Scope);
                        continue;
                    }
                    var scope = entry.Scope == TurnUndeadArchivedPair.Access.Dormant
                        ? TurnUndeadArchivedPair.Access.Wrapper : entry.Scope;
                    pair.Recognize(__instance, scope);
                    TurnUndeadDiagnostics.Info("provider.archived-pair-restored", "harm=" + pair.Harm.AssetGuid +
                        ";heal=" + pair.Heal.AssetGuid + ";pool=" + pair.Pool.AssetGuid + ";scope=" + scope);
                }
            }
            catch (Exception exception)
            {
                if (format == null && feat != null) TurnUndeadArchiveState.MarkUnevaluated(feat);
                TurnUndeadDiagnostics.Warning("provider.archived-pair-unavailable", exception.GetType().Name + ": " + exception.Message);
            }
        }

        private static void Postfix(UnitDescriptor __instance)
        {
            var set = TurnUndeadModule.Blueprints;
            if (set == null) return;
            try
            {
                if (!(__instance.GetFact(set.Feat) is Fact feat)) return;
                feat.SelectComponents<TurnUndeadArchiveState>().SingleOrDefault()?.Save(__instance, set.ArchivedPairs);
            }
            catch (Exception exception)
            {
                TurnUndeadDiagnostics.Warning("provider.archived-pair-unavailable", exception.GetType().Name + ": " + exception.Message);
            }
        }
    }

    internal sealed class TurnUndeadChannelAccess : BlueprintComponent, IAbilityAvailabilityProvider,
        IAbilityVisibilityProvider, IAbilityCasterChecker
    {
        internal TurnUndeadChannelRoute Route;
        internal BlueprintAbility Action;
        internal BlueprintAbility RetiredMenuOrigin;

        public bool IsAvailableFor(AbilityData ability)
        {
            return Route != null && (TurnUndeadCastDonor.ForAction(ability) is TurnUndeadCastDonor.Choice choice
                ? choice.Donor != null : Route.FindCastDonor(ability, out _) != null);
        }

        public bool IsAbilityVisible(AbilityData ability)
        {
            if (Route == null || Route.ShownByArchivedPair(ability.Caster)) return false;
            var menu = Route.VisibleMenu(ability.Caster, out var wrapperFact);
            if (Route.IsMenu(ability.Blueprint))
            {
                // Multiple grants can place copies of the same wrapper in the palette.
                return menu == ability.Blueprint && (ability.Fact == null || ReferenceEquals(ability.Fact, wrapperFact));
            }
            return ability.Blueprint == Route.Direct && menu == null &&
                Route.IsDirectVisible(ability.Caster);
        }

        public bool CorrectCaster(UnitEntityData caster)
        {
            if (Route != null && Action == Route.ReleasedChild)
                return Route.GrantedWrappers.Any(wrapper =>
                    Route.FindDonor(caster?.Descriptor, out _, MayUseDonor, wrapper) != null);
            if (Route == null) return false;
            return Route.IsMenu(Action)
                ? Action.Parent != null && Route.FindDonor(caster?.Descriptor, out _, MayUseDonor, Action.Parent) != null
                : Route.FindDirectDonor(caster?.Descriptor, out _, MayUseDonor) != null;
        }

        internal static bool CanCastDonor(AbilityData donor)
        {
            return MayUseDonor(donor) && (donor.Blueprint.GetComponent<AbilityResourceLogic>() as
                IAbilityAvailabilityProvider)?.IsAvailableFor(donor) == true;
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

        internal static bool DonorVisible(AbilityData donor)
        {
            if (donor.Fact?.Hidden == true || !donor.IsVisible() || OwningWrapper(donor)?.IsVisible() == false)
                return false;
            var payment = donor.Blueprint.GetComponent<AbilityResourceLogic>();
            // Keep exhausted actions visible. A funded native payment refusal can also be a caster gate.
            return !HasCustomPaymentAvailability(payment) ||
                !donor.Caster.Resources.HasEnoughResource(payment.RequiredResource, payment.CalculateCost(donor)) ||
                ((IAbilityAvailabilityProvider)payment).IsAvailableFor(donor);
        }

        internal static bool HasCustomPaymentAvailability(AbilityResourceLogic payment)
        {
            if (payment == null || payment.GetType() == typeof(AbilityResourceLogic)) return false;
            var implementation = payment.GetType().GetInterfaceMap(typeof(IAbilityAvailabilityProvider));
            int index = Array.FindIndex(implementation.InterfaceMethods, method =>
                method.Name == nameof(IAbilityAvailabilityProvider.IsAvailableFor));
            return index >= 0 && implementation.TargetMethods[index].DeclaringType != typeof(AbilityResourceLogic);
        }

        public string GetReason() => Route == null && RetiredMenuOrigin != null
            ? "This shortcut is out of date. Look for Turn Undead in your abilities."
            : "You cannot use this source of Channel Positive Energy right now.";
    }

    // Both interfaces display the cast name above the caster. The rule and
    // its combat-log and saving-throw handlers run independently.
    [HarmonyPatch]
    internal static class TurnUndeadCastName
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            var cast = new[] { typeof(RuleCastSpell) };
            yield return AccessTools.Method(typeof(CombatTextManager), nameof(CombatTextManager.OnEventDidTrigger), cast);
            yield return AccessTools.Method(typeof(OvertipsVM), nameof(OvertipsVM.OnEventDidTrigger), cast);
        }

        private static bool Prefix(RuleCastSpell evt)
        {
            var ability = evt?.Spell?.Blueprint;
            return ability == null || ability.GetComponent<TurnUndeadChannelAccess>()?.Action != ability;
        }
    }

    [HarmonyPatch(typeof(MechanicActionBarSlotAbility), nameof(MechanicActionBarSlotAbility.IsBad))]
    internal static class TurnUndeadSavedPin
    {
        private static void Postfix(MechanicActionBarSlotAbility __instance, ref bool __result)
        {
            // A provider's AddFacts.PostLoad can replace an ability fact when its
            // grant list changes. Native cleanup would discard the original child
            // pin because it only searches for a learned fact of that child.
            if (!__result) return;
            var action = __instance.Ability;
            if (action == null || action.SourceItem != null || action.Caster == null ||
                action.Caster.Unit != __instance.Unit) return;
            var access = action.Blueprint?.GetComponent<TurnUndeadChannelAccess>();
            if (access == null) return;
            var feat = TurnUndeadModule.Blueprints?.Feat;
            if (feat == null || !action.Caster.HasFact(feat)) return;

            AbilityData rebound = null;
            if (access.Route != null && access.Action == action.Blueprint && action.Fact?.Active == false)
                rebound = access.Route.RebindPin(action);
            if (rebound == null && access.RetiredMenuOrigin != null)
            {
                // Keep the original obsolete slot through replacement of its exact
                // wrapper fact. The retired blueprint still has no route or payment.
                var origin = action.ConvertedFrom?.Blueprint ?? action.Fact?.Blueprint;
                if (origin == access.RetiredMenuOrigin && action.Blueprint.Parent == origin)
                {
                    var learned = action.Caster.Abilities.GetAbility(origin);
                    if (learned?.Active == true && learned.SourceItem == null)
                        rebound = new AbilityData(learned.Data, action.Blueprint);
                }
            }
            if (rebound == null) return;
            __instance.Ability = rebound;
            __result = false;
        }
    }

    // UnitUseAbility checks and spends synchronously. Its execution context can
    // recalculate later, after the debit changed which representation is affordable.
    [HarmonyPatch(typeof(UnitUseAbility), "OnAction")]
    internal static class TurnUndeadCastDonor
    {
        internal sealed class Choice
        {
            internal readonly UnitUseAbility Command;
            internal readonly AbilityData Action;
            internal readonly AbilityData Donor;
            internal readonly TurnUndeadChannelRoute Representation;

            internal Choice(UnitUseAbility command, TurnUndeadChannelRoute route)
            {
                Command = command;
                Action = command.Spell;
                Donor = route.FindCastDonor(Action, out Representation);
            }
        }

        [ThreadStatic] private static Choice _current;
        private static readonly ConditionalWeakTable<AbilityExecutionContext, Choice> Contexts =
            new ConditionalWeakTable<AbilityExecutionContext, Choice>();

        private static void Prefix(UnitUseAbility __instance, out Choice __state)
        {
            __state = _current?.Command.IsRunning == true && !_current.Command.IsActed ? _current : null;
            AbilityData action = __instance.Spell;
            var route = action?.Blueprint.GetComponent<TurnUndeadChannelAccess>()?.Route;
            _current = route == null ? null : new Choice(__instance, route);
        }

        private static void Postfix(Choice __state) { _current = __state; }

        [HarmonyPatch(typeof(UnitUseAbility), "OnEnded")]
        internal static class ReleaseCommand
        {
            private static void Postfix(UnitUseAbility __instance)
            {
                if (_current?.Command == __instance) _current = null;
            }
        }

        internal static Choice ForAction(AbilityData action)
        {
            return _current?.Command.IsRunning == true && !_current.Command.IsActed &&
                ReferenceEquals(_current.Action, action) ? _current : null;
        }

        internal static Choice ForContext(AbilityExecutionContext context)
        {
            return Contexts.TryGetValue(context, out var choice) ? choice : null;
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.CreateExecutionContext))]
        internal static class CaptureContext
        {
            private static void Postfix(AbilityData __instance, AbilityExecutionContext __result)
            {
                Choice choice = ForAction(__instance);
                if (choice != null && __result != null) Contexts.Add(__result, choice);
            }
        }
    }

    [HarmonyPatch(typeof(MechanicsContext), nameof(MechanicsContext.RecalculateAbilityParams))]
    internal static class TurnUndeadDonorParameters
    {
        private static bool Prefix(MechanicsContext __instance, ref AbilityParams ___m_Params)
        {
            if (!(__instance is AbilityExecutionContext turn)) return true;
            var route = turn.Ability.Blueprint.GetComponent<TurnUndeadChannelAccess>()?.Route;
            if (route == null) return true;
            var choice = TurnUndeadCastDonor.ForContext(turn);
            TurnUndeadChannelRoute representation;
            AbilityData donor;
            if (choice == null)
            {
                donor = route.FindCastDonor(turn.Ability, out representation) ??
                    route.FindActionDonor(turn.Ability, out representation, TurnUndeadChannelAccess.MayUseDonor);
            }
            else
            {
                donor = choice.Donor;
                representation = choice.Representation;
            }
            if (donor == null) return true;
            var calculators = donor.Blueprint.GetComponents<ContextAbilityParamsCalculator>().ToArray();
            // PrepareCast runs this again. Use the acquired donor's identity so its
            // ability-specific modifiers see the same channel they normally affect.
            if (calculators.Length == 1)
            {
                ___m_Params = calculators[0].Calculate(donor.CreateExecutionContext(turn.ClickedTarget));
                return false;
            }
            if (calculators.Length != 0 || representation.StockDcClass == null) return true;

            var fallback = ScriptableObject.CreateInstance<ContextCalculateAbilityParamsBasedOnClass>();
            try
            {
                fallback.CharacterClass = representation.StockDcClass;
                fallback.StatType = representation.StockDcStat;
                ___m_Params = fallback.Calculate(donor.CreateExecutionContext(turn.ClickedTarget));
                return false;
            }
            finally { UnityEngine.Object.DestroyImmediate(fallback); }
        }
    }

    internal sealed class TurnUndeadChannelPayment : AbilityResourceLogic
    {
        internal TurnUndeadChannelRoute Route;

        public override int CalculateCost(AbilityData ability)
        {
            var choice = TurnUndeadCastDonor.ForAction(ability);
            if (choice != null) return choice.Donor == null ? Amount : choice.Representation.Payment.CalculateCost(choice.Donor);
            var donor = Route.FindCastDonor(ability, out var representation) ??
                Route.FindActionDonor(ability, out representation, TurnUndeadChannelAccess.MayUseDonor);
            return donor == null ? Amount : representation.Payment.CalculateCost(donor);
        }

        public override bool IsAvailableFor(AbilityData ability)
        {
            var choice = TurnUndeadCastDonor.ForAction(ability);
            return choice != null ? choice.Donor != null : Route.FindCastDonor(ability, out _) != null;
        }

        public override void Spend(AbilityData ability)
        {
            var choice = TurnUndeadCastDonor.ForAction(ability);
            if (choice != null)
            {
                if (choice.Donor != null) choice.Representation.Payment.Spend(choice.Donor);
                return;
            }
            var donor = Route.FindCastDonor(ability, out var representation);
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
