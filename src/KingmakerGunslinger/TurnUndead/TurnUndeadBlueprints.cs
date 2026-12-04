using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.Localization;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using Kingmaker.Utility;
using KingmakerGunslinger.Blueprints;
using UnityEngine;

namespace KingmakerGunslinger.TurnUndead
{
    internal sealed class TurnUndeadSourceBlueprints
    {
        internal TurnUndeadSourceBlueprints(TurnUndeadSourceContract contract,
            BlueprintFeature sourceFeature, BlueprintAbility nativeHarm,
            BlueprintAbility direct, BlueprintAbility menuChild)
        {
            Contract = contract;
            SourceFeature = sourceFeature;
            NativeHarm = nativeHarm;
            ConstructionDonor = nativeHarm;
            Direct = direct;
            MenuChild = menuChild;
        }

        internal TurnUndeadSourceContract Contract { get; private set; }
        internal BlueprintFeature SourceFeature { get; private set; }
        internal BlueprintAbility NativeHarm { get; private set; }
        internal BlueprintAbility ConstructionDonor { get; set; }
        internal BlueprintAbility Direct { get; private set; }
        internal BlueprintAbility MenuChild { get; private set; }

        /// <summary>
        /// Call of the Wild's alternate paladin payment route, when loaded: its extra-channel harm
        /// (the donor) and Turn's child that spends the same extra pool. Null otherwise.
        /// </summary>
        internal BlueprintAbility ExtraHarm { get; private set; }
        internal BlueprintAbility ExtraConstructionDonor { get; private set; }
        internal BlueprintAbility ExtraMenuChild { get; private set; }

        /// <summary>
        /// How this source's DC level is computed: "native" (source class only), "progression"
        /// (the installed donor's CotW channel progression), or "fallback: reason" (the donor's
        /// progression could not be copied; source class only, reported).
        /// </summary>
        internal string DcStatus { get; set; }
        internal bool HasSpendingContract { get; set; } = true;

        internal void AttachExtraRoute(BlueprintAbility harm, BlueprintAbility payer, BlueprintAbility child)
        {
            ExtraHarm = harm;
            ExtraConstructionDonor = payer;
            ExtraMenuChild = child;
        }

        /// <summary>Every Turn child this source places under a loaded provider's wrapper.</summary>
        internal IEnumerable<KeyValuePair<BlueprintAbility, BlueprintAbility>> MenuRoutes
        {
            get
            {
                yield return new KeyValuePair<BlueprintAbility, BlueprintAbility>(NativeHarm, MenuChild);
                if (ExtraMenuChild != null)
                    yield return new KeyValuePair<BlueprintAbility, BlueprintAbility>(ExtraHarm, ExtraMenuChild);
            }
        }
    }

    internal sealed class TurnUndeadBlueprintSet
    {
        internal TurnUndeadBlueprintSet(BlueprintFeature feat, BlueprintBuff fleeing,
            TurnUndeadSourceBlueprints[] sources)
        {
            Feat = feat;
            Fleeing = fleeing;
            Sources = sources;
        }

        internal BlueprintFeature Feat { get; private set; }
        internal BlueprintBuff Fleeing { get; private set; }
        internal TurnUndeadSourceBlueprints[] Sources { get; private set; }
        internal TurnUndeadChannelRoute[] Routes { get; set; } = Array.Empty<TurnUndeadChannelRoute>();
        internal List<TurnUndeadChannelRoute> AdditionalRoutes { get; } = new List<TurnUndeadChannelRoute>();
        internal List<TurnUndeadArchivedPair> ArchivedPairs { get; } = new List<TurnUndeadArchivedPair>();

        /// <summary>Why the CotW paladin extra route is or is not present ("absent", "present", or a drift reason).</summary>
        internal string ExtraRouteStatus { get; set; }

        /// <summary>Per-source DC computation for the completion line, e.g. "cleric:progression,...".</summary>
        internal string DcSummary
        {
            get
            {
                return string.Join(",", Sources.Select(value => value.Contract.Key + ":" +
                    (value.DcStatus == null ? "?" : value.DcStatus.StartsWith("fallback", StringComparison.Ordinal) ?
                        "fallback" : value.DcStatus)).ToArray());
            }
        }

        internal IEnumerable<BlueprintAbility> AllAbilities
        {
            get
            {
                if (Routes.Length != 0)
                    return Routes.SelectMany(route => route.Actions);
                return Sources.SelectMany(value => value.ExtraMenuChild == null
                    ? new[] { value.Direct, value.MenuChild }
                    : new[] { value.Direct, value.MenuChild, value.ExtraMenuChild }).Where(ability => ability != null);
            }
        }
    }

    /// <summary>A validated DC calculator plan: its status and a factory for one fresh calculator per ability.</summary>
    internal sealed class TurnUndeadDcPlan
    {
        internal TurnUndeadDcPlan(string status, Func<BlueprintComponent> create)
        {
            Status = status;
            Create = create;
        }

        internal string Status { get; private set; }
        internal Func<BlueprintComponent> Create { get; private set; }
    }

    /// <summary>
    /// Private Turn Undead definitions. Native donors (each source's
    /// harm-undead channel and the shared FrightenedUndead buff) are read and
    /// cloned, never edited; every kept component is a fresh instance so no
    /// native ScriptableObject is shared or mutated.
    /// </summary>
    internal static class TurnUndeadBlueprints
    {
        internal const string FeatIconKey = "turn-undead-feat";
        internal const string ActionIconKey = "turn-undead-action";

        private const BindingFlags PrivateInstance =
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        internal static TurnUndeadBlueprintSet Register(LibraryScriptableObject library, BlueprintRegistry registry)
        {
            return RegisterWithProviders(library, registry, Array.Empty<TurnUndeadChannelRoute>());
        }

        internal static TurnUndeadBlueprintSet RegisterWithProviders(LibraryScriptableObject library,
            BlueprintRegistry registry, IEnumerable<TurnUndeadChannelRoute> discovered)
        {
            if (library == null) throw new ArgumentNullException("library");
            if (registry == null) throw new ArgumentNullException("registry");
            Sprite featIcon = ProjectAssetIcons.RequireIcon(FeatIconKey);
            Sprite actionIcon = ProjectAssetIcons.RequireIcon(ActionIconKey);
            BlueprintFeature undeadType = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(
                library, TurnUndeadSourceCatalog.UndeadTypeGuid, "native UndeadType");
            BlueprintBuff nativeFlight = BlueprintLibraryLookup.RequireExact<BlueprintBuff>(
                library, TurnUndeadSourceCatalog.NativeFrightenedUndeadGuid,
                "native FrightenedUndead buff");
            ValidateNativeFlight(nativeFlight);

            var (fleeing, feat) = RegisterCore(registry, nativeFlight, featIcon);

            BlueprintFeature selective = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(
                library, TurnUndeadSourceCatalog.SelectiveChannelGuid, "native Selective Channel");
            var stockContracts = StockContracts();
            var sources = new List<TurnUndeadSourceBlueprints>();
            foreach (TurnUndeadSourceContract contract in TurnUndeadSourceCatalog.All)
            {
                var sourceFeature = FindBlueprint<BlueprintFeature>(library, contract.SourceFeatureGuid);
                var harm = FindBlueprint<BlueprintAbility>(library, contract.NativeHarmGuid);
                var dcClass = FindBlueprint<BlueprintCharacterClass>(library, contract.DcClassGuid);
                var donor = FindStockConstructionDonor(library, contract, stockContracts, harm);
                var payment = ReadPayment(donor);
                bool supported = sourceFeature != null && dcClass != null && payment != null;
                BlueprintAbility direct = null, child = null;
                var undoText = new List<Action>();
                TurnUndeadDcPlan dc = null;
                if (supported)
                {
                    try
                    {
                        dc = PlanDcCalculator(contract, contract.DisplayName, donor, dcClass, true);
                        var route = new TurnUndeadRoute(contract.DisplayName, contract.DisplayName, donor,
                            payment.RequiredResource, payment.Amount, DescribeShippedPayment(contract, payment),
                            selective: selective, undoText: undoText, ordinaryPresentation: true);
                        direct = CreateAbility(contract, route, dc, dcClass, sourceFeature, feat, undeadType, fleeing, actionIcon, false);
                        child = CreateAbility(contract, route, dc, dcClass, sourceFeature, feat, undeadType, fleeing, actionIcon, true);
                        foreach (var ability in new[] { direct, child })
                            ValidateAbility(contract, ability, donor, payment.RequiredResource.AssetGuid, payment.Amount,
                                fleeing, actionIcon, selective);
                    }
                    catch (Exception exception)
                    {
                        if (direct != null) DestroyConstructed(direct, donor);
                        if (child != null) DestroyConstructed(child, donor);
                        RollbackText(undoText);
                        undoText.Clear();
                        supported = false;
                        TurnUndeadDiagnostics.Warning("provider.shipped-construction-unavailable",
                            contract.Key + ": " + exception.Message);
                    }
                }
                if (!supported)
                {
                    TurnUndeadDiagnostics.Warning("provider.shipped-unavailable", contract.Key +
                        ": a required source, donor, class or spending contract is unavailable. Saved actions still resolve.");
                    dc = new TurnUndeadDcPlan("unavailable", () =>
                    {
                        var calculator = ScriptableObject.CreateInstance<ContextCalculateAbilityParamsBasedOnClass>();
                        calculator.name = "$KMG_TurnUndead_" + contract.Key + "_UnavailableDc";
                        return calculator;
                    });
                    var route = new TurnUndeadRoute(contract.DisplayName, contract.DisplayName, null, null, 0,
                        "your channel's required uses", selective: selective, undoText: undoText, ordinaryPresentation: true);
                    direct = CreateAbility(contract, route, dc, dcClass, sourceFeature, feat, undeadType, fleeing, actionIcon, false);
                    child = CreateAbility(contract, route, dc, dcClass, sourceFeature, feat, undeadType, fleeing, actionIcon, true);
                }
                direct = RegisterShippedForm(registry, contract.DirectAbilitySymbol, direct, donor);
                child = RegisterShippedForm(registry, contract.MenuChildSymbol, child, donor);
                if (direct == null && child == null) RollbackText(undoText);
                var built = new TurnUndeadSourceBlueprints(contract, sourceFeature, harm, direct, child)
                { DcStatus = dc.Status, HasSpendingContract = supported, ConstructionDonor = donor };
                sources.Add(built);
            }

            var set = new TurnUndeadBlueprintSet(feat, fleeing, sources.ToArray());
            var safeDescription = BlueprintUnitFactAccess.Resolve().GetDescription(feat);
            BindProviders(library, registry, set, discovered, stockContracts, undeadType, selective, actionIcon, safeDescription);
            Validate(set, featIcon);
            var released = set.Sources.SelectMany(source => new[] { source.Direct, source.MenuChild, source.ExtraMenuChild });
            foreach (var ability in released.Where(ability => ability != null &&
                ability.GetComponent<TurnUndeadChannelAccess>() == null))
                MarkUnavailable(ability);
            return set;
        }

        private static void MarkUnavailable(BlueprintAbility ability)
        {
            var access = ScriptableObject.CreateInstance<TurnUndeadChannelAccess>();
            access.name = "$KMG_TurnUndead_Unavailable";
            ability.ComponentsArray = (ability.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                .Concat(new BlueprintComponent[] { access }).ToArray();
        }

        private static Dictionary<string, TurnUndeadSourceContract> StockContracts()
        {
            var contracts = TurnUndeadSourceCatalog.All.ToDictionary(source => source.NativeHarmGuid);
            foreach (var source in TurnUndeadSourceCatalog.All) contracts.Add(source.NativeHealGuid, source);
            var paladin = TurnUndeadSourceCatalog.All.Single(source => source.Kind == TurnUndeadSourceKind.Paladin);
            contracts.Add(TurnUndeadSourceCatalog.PaladinExtraHarmGuid, paladin);
            contracts.Add(TurnUndeadSourceCatalog.PaladinExtraHealGuid, paladin);
            return contracts;
        }

        private static BlueprintAbility FindStockConstructionDonor(LibraryScriptableObject library,
            TurnUndeadSourceContract contract, IReadOnlyDictionary<string, TurnUndeadSourceContract> stockContracts,
            BlueprintAbility harm)
        {
            bool Admitted(BlueprintAbility donor) => donor != null && TryAdmitDonor(library,
                new TurnUndeadChannelRoute(null, donor, null, null), stockContracts);
            if (Admitted(harm)) return harm;

            var harmPool = harm?.GetComponent<AbilityResourceLogic>()?.RequiredResource;
            var pool = IsRegistered(library, harmPool) ? harmPool :
                FindBlueprint<BlueprintAbilityResource>(library, contract.ResourceGuid);
            var heal = FindBlueprint<BlueprintAbility>(library, contract.NativeHealGuid);
            return ReadPayment(heal)?.RequiredResource == pool && Admitted(heal) ? heal : null;
        }

        private static BlueprintAbility RegisterShippedForm(BlueprintRegistry registry, string symbol,
            BlueprintAbility form, BlueprintAbility donor)
        {
            int checkpoint = registry.RegisteredCount;
            try { return registry.Register(symbol, () => form); }
            catch (Exception exception)
            {
                registry.RollbackTo(checkpoint);
                DestroyConstructed(form, donor);
                TurnUndeadDiagnostics.Warning("provider.shipped-form-unavailable", symbol + ": " + exception.Message);
                return null;
            }
        }

        private static void BindLegacyAccess(TurnUndeadChannelRoute route, BlueprintAbility ability)
        {
            BlueprintComponent[] prior = ability.ComponentsArray;
            var access = ScriptableObject.CreateInstance<TurnUndeadChannelAccess>();
            access.name = "$KMG_TurnUndead_ChannelAccess";
            access.Route = route;
            access.Action = ability;
            AbilityResourceLogic originalPayment = prior.OfType<AbilityResourceLogic>().Single();
            var payment = ScriptableObject.CreateInstance<TurnUndeadChannelPayment>();
            ConfigurePayment(payment, route, originalPayment.name);
            ability.ComponentsArray = prior.Where(component =>
                !component.name.EndsWith("_RequiresSource", StringComparison.Ordinal) &&
                !component.name.EndsWith("_ShowIfSource", StringComparison.Ordinal) &&
                !(component is AbilityCasterAlignment) && component != originalPayment)
                .Concat(new BlueprintComponent[] { access, payment }).ToArray();
            foreach (var retired in prior.Except(ability.ComponentsArray))
                UnityEngine.Object.DestroyImmediate(retired);
        }

        private static void BindProviders(LibraryScriptableObject library, BlueprintRegistry registry,
            TurnUndeadBlueprintSet set,
            IEnumerable<TurnUndeadChannelRoute> discovered, IReadOnlyDictionary<string, TurnUndeadSourceContract> stockContracts,
            BlueprintFeature undeadType, BlueprintFeature selective,
            Sprite icon, LocalizedString safeDescription)
        {
            var paladin = set.Sources.Single(source => source.Contract.Kind == TurnUndeadSourceKind.Paladin);

            var declarations = discovered.ToArray();
            var donors = declarations.Where(route => TryAdmitDonor(library, route, stockContracts)).ToArray();
            var identified = donors.Where(route => TryIdentifyGrant(library, route)).ToArray();
            var scopes = identified.GroupBy(route => new { route.Source, route.Donor });
            // Payment admission must not erase competing registered roles. These rows
            // identify the provider but do not pass a failed donor into grant resolution.
            var registryRows = declarations.Where(route => route.CotwBaseRegistration &&
                route.ValidatedDonorGuid != null && TryIdentifyGrant(library, route)).ToArray();
            var identity = IdentifyProviders(library, registryRows, identified, set.Sources);
            var pairs = identity.Pairs;
            var candidates = new List<TurnUndeadChannelRoute>();
            foreach (var scope in scopes)
            {
                var applicable = DistinctDeclarations(scope.Where(route => HasValidRequirements(library, route))).ToArray();
                var originalWrappers = FindOriginalWrappers(library, scope.Key.Source, scope.Key.Donor, identified, identity);
                ResolveGrantScopes(library, scope, applicable, candidates, originalWrappers);
            }
            AddVerifiedGrantPaths(library, identified, donors, candidates, stockContracts);
            var originalExtraWrapper = FindBlueprint<BlueprintAbility>(library, TurnUndeadSourceCatalog.PaladinExtraWrapperGuid);
            set.ExtraRouteStatus = RegisterPaladinExtra(library, registry, set, paladin, candidates, stockContracts,
                undeadType, selective, icon);
            PreserveProviderForms(library, identity, identified, candidates, set.ArchivedPairs);
            var knownHarm = new HashSet<BlueprintAbility>(registryRows.Where(row => row.PositiveHarm).Select(row => row.Donor));
            foreach (var path in candidates)
            {
                if (pairs.TryGetValue(path.ValidatedDonorGuid, out var pair))
                {
                    path.CapabilityDonorGuid = pair.Harm;
                    path.PositiveHarm = path.ValidatedDonorGuid == pair.Harm;
                }
                else if (knownHarm.Contains(path.Donor)) path.PositiveHarm = true;
            }

            var installed = new List<TurnUndeadChannelRoute>();
            var considered = new HashSet<TurnUndeadChannelRoute>();
            var savedForms = new List<Action>();
            foreach (var source in set.Sources.Where(source => source.HasSpendingContract))
            {
                var stockPool = ReadPayment(source.ConstructionDonor).RequiredResource;
                var primary = candidates.Where(path => path.Payment.RequiredResource == stockPool &&
                        (path.Donor == source.NativeHarm || path.ValidatedDonorGuid == source.Contract.NativeHealGuid))
                    .OrderByDescending(path => path.Donor == source.NativeHarm)
                    .ThenByDescending(path => path.Source == source.SourceFeature).FirstOrDefault();
                if (primary == null) continue;
                primary.CapabilityDonorGuid = source.Contract.NativeHarmGuid;
                primary.AlternateGrants = FindPaymentAliases(primary, candidates, pairs);
                BindLegacy(primary, source.Direct, source.MenuChild, source.ConstructionDonor, safeDescription);
                RegisterAdditional(registry, set, primary, undeadType, selective, icon, savedForms,
                    derivedDirect: false, reservedReleasedWrapper: primary.ReleasedWrapper(source.NativeHarm, source.SourceFeature),
                    previousHealGuid: source.Contract.NativeHealGuid);
                installed.Add(primary);
                considered.UnionWith(primary.Representations);
            }

            foreach (var route in candidates.OrderByDescending(candidate =>
                candidate.ValidatedDonorGuid == candidate.CapabilityDonorGuid)
                .ThenByDescending(candidate => candidate.PositiveHarm)
                .ThenBy(candidate => candidate.Key, StringComparer.Ordinal)
                .ThenBy(candidate => candidate.Source.AssetGuid, StringComparer.Ordinal))
            {
                if (considered.Contains(route)) continue;
                route.AlternateGrants = FindPaymentAliases(route, candidates, pairs);
                pairs.TryGetValue(route.ValidatedDonorGuid, out var pair);
                BlueprintAbility releasedWrapper = null;
                if (IsPaladinExtraDonor(route.Donor) && paladin.ExtraMenuChild != null)
                {
                    BindLegacy(route, null, paladin.ExtraMenuChild, paladin.ExtraConstructionDonor, safeDescription);
                    releasedWrapper = route.ReleasedWrapper(paladin.ExtraHarm, paladin.SourceFeature) ??
                        SurvivingExtraWrapper(route.Representations, paladin.ExtraHarm, paladin.SourceFeature, originalExtraWrapper);
                }
                considered.UnionWith(route.Representations);
                foreach (var archive in set.ArchivedPairs.Where(candidate => candidate.Pool == route.Payment.RequiredResource))
                {
                    if (archive.Harm == route.Donor) archive.BindHarm(route);
                    if (archive.Heal == route.Donor) archive.BindHeal(route);
                }
                RegisterAdditional(registry, set, route, undeadType, selective, icon, savedForms,
                    derivedDirect: true, reservedReleasedWrapper: releasedWrapper,
                    previousHealGuid: IsPaladinExtraDonor(route.Donor) ? null : pair.Heal);
                installed.Add(route);
                if (route.ReleasedChild == null) set.AdditionalRoutes.Add(route);
            }
            foreach (var group in set.ArchivedPairs.Where(pair => pair.HarmRoute == null && pair.HealRoute != null)
                .GroupBy(pair => new { pair.Harm, pair.Pool }))
            {
                // The seed supplies blueprint construction data only. The saved
                // owner's exact association and current donor determine the cast.
                var seed = group.OrderBy(pair => pair.Heal.AssetGuid, StringComparer.Ordinal)
                    .ThenBy(pair => pair.Source.AssetGuid, StringComparer.Ordinal).First().HealRoute;
                var route = new TurnUndeadChannelRoute(seed.Source, seed.Donor, null, null)
                {
                    ValidatedDonorGuid = seed.ValidatedDonorGuid,
                    CapabilityDonorGuid = group.Key.Harm.AssetGuid,
                    StockDcClass = seed.StockDcClass,
                    StockDcStat = seed.StockDcStat,
                    ArchivedOnly = true
                };
                foreach (var archive in group) archive.BindHarm(route);
                RegisterAdditional(registry, set, route, undeadType, selective, icon, savedForms, derivedDirect: true);
                installed.Add(route);
                set.AdditionalRoutes.Add(route);
            }
            set.ArchivedPairs.RemoveAll(pair => pair.HarmRoute?.Direct == null || pair.HealRoute == null);
            // A compatibility form can never reserve an identity ahead of a current form.
            foreach (var register in savedForms) register();
            set.Routes = installed.Where(route => route.Actions.Any()).ToArray();
            set.AdditionalRoutes.RemoveAll(route => !route.Actions.Any());
            AttachFeatComponents(set);
        }

        private static void BindLegacy(TurnUndeadChannelRoute route,
            BlueprintAbility direct, BlueprintAbility child, BlueprintAbility builtFrom, LocalizedString safeDescription)
        {
            route.Direct = direct;
            route.ReleasedChild = child;
            foreach (var ability in new[] { direct, child }.Where(ability => ability != null))
            {
                UpdateAcquiredPresentation(ability, route, builtFrom != route.Donor, safeDescription);
                BindLegacyAccess(route, ability);
            }
        }

        private static void UpdateAcquiredPresentation(BlueprintAbility ability, TurnUndeadChannelRoute route,
            bool donorChanged, LocalizedString safeDescription)
        {
            if (!donorChanged && !route.AlternateGrants.Any(path => PaymentTermsDiffer(route, path) ||
                ProgressionTermsDiffer(route, path))) return;

            var fields = BlueprintUnitFactAccess.Resolve();
            string price = PaymentText(route, DescribePool(route.Payment.RequiredResource));
            string dc = donorChanged ? "the save DC of your acquired channel" :
                SavingDcText(route, ability.GetComponent<ContextAbilityParamsCalculator>());
            var description = TryCreateChannelDescription(route, ability.name + ".Acquired.Description", price, dc) ??
                TryCreateChannelDescription(route, "KMG.TurnUndead.AcquiredChannel.Description",
                    "the uses required by your acquired channel from that channel's own pool (cost can vary)",
                    "the save DC of your acquired channel") ??
                safeDescription;
            fields.Configure(ability, fields.GetDisplayName(ability), description, ability.Icon);
        }

        private static LocalizedString TryCreateChannelDescription(TurnUndeadChannelRoute route,
            string key, string price, string dc)
        {
            var undo = new List<Action>();
            try { return CreateDescription(key, price, dc, undo); }
            catch (Exception exception)
            {
                RollbackText(undo);
                TurnUndeadDiagnostics.Warning("provider.presentation-unavailable", route.Donor.AssetGuid + ": " + exception.Message);
                return null;
            }
        }

        private static void RollbackText(List<Action> undo)
        {
            foreach (Action action in undo.AsEnumerable().Reverse()) action();
        }


        private static bool TryAdmitDonor(LibraryScriptableObject library, TurnUndeadChannelRoute route,
            IReadOnlyDictionary<string, TurnUndeadSourceContract> stockContracts)
        {
            try
            {
                if (route.Donor == null)
                    throw new InvalidOperationException("Channel registry entry has no donor.");
                string donorGuid = BlueprintId.Parse(route.Donor.AssetGuid, "channel donor").Value;
                if (!IsRegistered(library, route.Donor))
                    throw new InvalidOperationException("The declared donor is not the registered blueprint for its GUID.");
                route.ValidatedDonorGuid = donorGuid;
                if (TurnUndeadCotwChannels.IsStonelordEarthChannel(route.Donor))
                    throw new InvalidOperationException("Earth Channel is a distinct non-positive capability.");
                var payment = ReadPayment(route.Donor);
                if (payment == null)
                    throw new InvalidOperationException("Channel has no supported spending contract.");
                if (!IsRegistered(library, payment.RequiredResource))
                    throw new InvalidOperationException("The channel pool is not the registered resource for its GUID.");
                BindStockFallback(library, route, stockContracts);
                if (IsPaladinExtraDonor(route.Donor))
                {
                    var contract = stockContracts[route.ValidatedDonorGuid];
                    var pool = FindBlueprint<BlueprintAbilityResource>(library, TurnUndeadSourceCatalog.PaladinExtraResourceGuid);
                    var ordinary = FindBlueprint<BlueprintAbility>(library, contract.NativeHarmGuid);
                    PlanExtraCalculator(contract, route.Donor, pool, ordinary, route.StockDcClass);
                }
                if (!HasUsableCalculator(route))
                    throw new InvalidOperationException("The channel needs one base ability-parameter calculator.");
                _ = route.Key;
                route.AdmittedPool = payment.RequiredResource;
                return true;
            }
            catch (Exception exception)
            {
                ReportUnsupported(route, exception);
                return false;
            }
        }

        private static bool TryIdentifyGrant(LibraryScriptableObject library, TurnUndeadChannelRoute route)
        {
            if (IsRegistered(library, route.Source) &&
                (route.DeclaredRoot == null || route.HasVerifiedDeclaredRoot(library))) return true;
            ReportUnsupported(route, new InvalidOperationException(
                "The source must be registered and a declared root must be the registered donor or a wrapper for it."));
            return false;
        }

        private static bool HasValidRequirements(LibraryScriptableObject library, TurnUndeadChannelRoute route)
        {
            if (route.RequiredFacts.All(fact => IsRegistered(library, fact))) return true;
            ReportUnsupported(route, new InvalidOperationException("A channel requirement is not the registered fact for its GUID."));
            return false;
        }

        private static IEnumerable<TurnUndeadChannelRoute> DistinctDeclarations(IEnumerable<TurnUndeadChannelRoute> scopes)
        {
            return scopes.GroupBy(route => new
            {
                route.DeclaredRoot, route.CotwBaseRegistration, route.PositiveHarm,
                Requirements = RequirementKey(route)
            }).Select(group => group.First());
        }

        private static string RequirementKey(TurnUndeadChannelRoute route)
        {
            return string.Join(",", route.RequiredFacts.Select(fact => fact.AssetGuid)
                .Distinct().OrderBy(value => value, StringComparer.Ordinal));
        }

        private static void ResolveGrantScopes(LibraryScriptableObject library, IEnumerable<TurnUndeadChannelRoute> identified,
            IReadOnlyCollection<TurnUndeadChannelRoute> valid, ICollection<TurnUndeadChannelRoute> output,
            IEnumerable<BlueprintAbility> originalWrappers = null)
        {
            var representative = identified.First();
            BlueprintAbility[] acquired;
            try { acquired = representative.ReadGrantRoots(library); }
            catch (Exception exception)
            {
                ReportUnsupported(representative, exception);
                return;
            }

            var claimed = new HashSet<BlueprintAbility>(identified.Select(path => path.DeclaredRoot));
            bool hasUnnamedDeclaration = claimed.Remove(null);
            // An unnamed declaration could never have owned a separately named direct
            // grant. Its residual wrapper remains its own when that direct grant disappears.
            var unacquiredScopes = claimed.Except(acquired)
                .Where(root => !hasUnnamedDeclaration || root != representative.Donor).ToArray();
            var stale = valid.Where(path => unacquiredScopes.Contains(path.DeclaredRoot)).ToArray();
            var staleRoots = stale.Select(path => path.DeclaredRoot).Distinct().ToArray();
            bool hasRejectedOldRoot = unacquiredScopes.Except(staleRoots).Any();
            bool moveNamedScope = staleRoots.Length == 1 && !hasRejectedOldRoot;
            // Allocate named scopes before applying unnamed declarations to leftover grants.
            // An old wrapper can reserve wrapped replacements. A separate direct grant remains residual.
            bool reserveReplacements = hasRejectedOldRoot || moveNamedScope || stale.Any(path => path.RequiredFacts.Length != 0);
            var unclaimed = acquired.Where(root => !claimed.Contains(root)).ToArray();
            // A verified original wrapper stays identifiable after another mod changes
            // the donor's mutable Parent. It must still be granted by this exact source.
            var publicWrappers = hasUnnamedDeclaration
                ? unclaimed.Intersect(originalWrappers ?? Enumerable.Empty<BlueprintAbility>())
                : Enumerable.Empty<BlueprintAbility>();
            var replacementWrappers = unclaimed.Where(root => root != representative.Donor).Except(publicWrappers).ToArray();
            bool hasVerifiedReplacement = moveNamedScope && (!hasUnnamedDeclaration || replacementWrappers.Length == 1);
            var residual = reserveReplacements ? unclaimed.Except(replacementWrappers).ToArray() : unclaimed;
            foreach (var path in valid)
            {
                var root = path.DeclaredRoot;
                IEnumerable<BlueprintAbility> owned;
                if (root == null)
                    owned = residual;
                else if (acquired.Contains(root))
                    owned = new[] { root };
                else
                    owned = hasVerifiedReplacement && staleRoots.Contains(root) ? replacementWrappers : Array.Empty<BlueprintAbility>();
                var resolved = owned.ToArray();
                if (resolved.Length == 0)
                {
                    ReportUnsupported(path, new InvalidOperationException("The declaration has no verified grant of this donor or a live wrapper."));
                    continue;
                }
                path.BindGrantRoots(resolved);
                output.Add(path);
            }

            // Even a rejected unnamed declaration continues to reserve its residual grants.
            if (!hasUnnamedDeclaration && residual.Length != 0)
            {
                var independent = new TurnUndeadChannelRoute(representative.Source, representative.Donor, null, null)
                {
                    ValidatedDonorGuid = representative.ValidatedDonorGuid,
                    StockDcClass = representative.StockDcClass,
                    StockDcStat = representative.StockDcStat,
                    PositiveHarm = identified.Any(path => path.PositiveHarm)
                };
                independent.BindGrantRoots(residual);
                output.Add(independent);
            }
        }

        private static IEnumerable<BlueprintAbility> FindOriginalWrappers(LibraryScriptableObject library,
            BlueprintFeature source, BlueprintAbility donor, IEnumerable<TurnUndeadChannelRoute> declarations,
            ProviderIdentity identity)
        {
            var grants = new HashSet<BlueprintAbility>(TurnUndeadChannelRoute.DirectGrants(source));
            var known = TurnUndeadSourceCatalog.VerifiedCotwWrappers.Where(entry => entry.Donor == donor.AssetGuid)
                .Select(entry => FindBlueprint<BlueprintAbility>(library, entry.Wrapper)).Where(grants.Contains).ToArray();
            if (known.Length != 0) return known;

            // A requirement on a corroborating declaration belongs to that other
            // feature. Its verified native grant can identify the original root.
            var corroborating = declarations.Where(path => path.Donor == donor && path.Source != source)
                .Select(path => (Path: path, Root: FindCorroboratedRoot(library, path)))
                .Where(entry => grants.Contains(entry.Root)).ToArray();
            var roots = corroborating.Select(entry => entry.Root).Distinct().ToArray();
            if (roots.Length <= 1) return roots;

            if (identity.Pairs.TryGetValue(donor.AssetGuid, out var pair))
            {
                string counterpart = pair.Harm == donor.AssetGuid ? pair.Heal : pair.Harm;
                var pairedRoots = corroborating.Where(entry => identity.Roles.Any(role =>
                        role.Source == entry.Path.Source && role.ValidatedDonorGuid == counterpart &&
                        HasVerifiedNativeGrant(library, role) && ShareVerifiedIdentityPool(library, entry.Path, role)))
                    .Select(entry => entry.Root).Distinct().ToArray();
                if (pairedRoots.Length == 1) return pairedRoots;
            }
            // The mutable Parent cannot decide which root is original. Leave the
            // moved scopes unresolved rather than risk exchanging their permissions.
            return Array.Empty<BlueprintAbility>();
        }

        private static BlueprintAbility FindCorroboratedRoot(LibraryScriptableObject library, TurnUndeadChannelRoute path)
        {
            var real = TurnUndeadChannelRoute.DirectGrants(path.Source)
                .Where(root => path.HasVerifiedWrapper(library, root)).ToArray();
            if (real.Contains(path.DeclaredRoot)) return path.DeclaredRoot;
            return real.Length == 1 ? real[0] : null;
        }

        private static void BindStockFallback(LibraryScriptableObject library, TurnUndeadChannelRoute route,
            IReadOnlyDictionary<string, TurnUndeadSourceContract> stockContracts)
        {
            if (!stockContracts.TryGetValue(route.ValidatedDonorGuid, out var contract)) return;
            route.StockDcClass = FindBlueprint<BlueprintCharacterClass>(library, contract.DcClassGuid);
            route.StockDcStat = contract.DcStat == TurnUndeadDcStat.Wisdom ? StatType.Wisdom : StatType.Charisma;
        }

        private static bool HasUsableCalculator(TurnUndeadChannelRoute route)
        {
            int count = route.Donor.GetComponents<ContextAbilityParamsCalculator>().Count();
            return count == 1 || count == 0 && route.StockDcClass != null;
        }

        private sealed class ProviderIdentity
        {
            internal Dictionary<string, (string Harm, string Heal)> Pairs { get; } =
                new Dictionary<string, (string Harm, string Heal)>(StringComparer.Ordinal);
            internal TurnUndeadChannelRoute[] Roles;
            internal (TurnUndeadChannelRoute Heal, TurnUndeadChannelRoute Harm)[] HistoricalPairs;

            internal void AddPair(string harm, string heal)
            {
                Pairs.Add(harm, (harm, heal));
                Pairs.Add(heal, (harm, heal));
            }
        }

        private static ProviderIdentity IdentifyProviders(LibraryScriptableObject library,
            IReadOnlyCollection<TurnUndeadChannelRoute> registry, IReadOnlyCollection<TurnUndeadChannelRoute> identified,
            IEnumerable<TurnUndeadSourceBlueprints> sources)
        {
            var identity = new ProviderIdentity();
            foreach (var source in sources) identity.AddPair(source.Contract.NativeHarmGuid, source.Contract.NativeHealGuid);
            identity.AddPair(TurnUndeadSourceCatalog.PaladinExtraHarmGuid, TurnUndeadSourceCatalog.PaladinExtraHealGuid);
            foreach (var pair in TurnUndeadSourceCatalog.VerifiedCotwCounterparts) identity.AddPair(pair.Harm, pair.Heal);

            var registeredRoles = registry.ToLookup(path => path.Donor, path => path.PositiveHarm);
            var identityClaims = registry.Concat(identified).Distinct().ToLookup(path => path.Donor);
            bool RoleMatches(BlueprintAbility donor, bool harm) =>
                !registeredRoles[donor].Any() || registeredRoles[donor].All(value => value == harm);
            var declared = new List<(BlueprintAbility Harm, BlueprintAbility Heal)>();
            var claimedByProvider = new HashSet<BlueprintAbility>();
            foreach (var pair in TurnUndeadChannelProviders.DeclaredCounterparts)
            {
                if (!IsRegistered(library, pair.Harm) || !IsRegistered(library, pair.Heal) ||
                    !RoleMatches(pair.Harm, true) || !RoleMatches(pair.Heal, false) ||
                    !identityClaims[pair.Harm].Any() || !identityClaims[pair.Heal].Any())
                {
                    WarnUnavailablePair(pair, "unsupported counterpart declaration");
                    continue;
                }
                bool knownHarm = identity.Pairs.TryGetValue(pair.Harm.AssetGuid, out var known);
                bool knownHeal = identity.Pairs.ContainsKey(pair.Heal.AssetGuid);
                if (knownHarm || knownHeal)
                {
                    if (!knownHarm || known.Harm != pair.Harm.AssetGuid || known.Heal != pair.Heal.AssetGuid)
                        WarnUnavailablePair(pair, "declaration conflicts with a verified pair");
                    continue;
                }
                if (!identityClaims[pair.Harm].Any(harm => identityClaims[pair.Heal].Any(heal =>
                    ShareVerifiedIdentityPool(library, harm, heal))))
                {
                    bool unresolvedPool = identityClaims[pair.Harm].Any(row => ReadIdentityPool(library, row) == null) ||
                        identityClaims[pair.Heal].Any(row => ReadIdentityPool(library, row) == null);
                    if (unresolvedPool)
                    {
                        claimedByProvider.Add(pair.Harm);
                        claimedByProvider.Add(pair.Heal);
                    }
                    WarnUnavailablePair(pair, "the counterpart pool could not be verified");
                    continue;
                }
                claimedByProvider.Add(pair.Harm);
                claimedByProvider.Add(pair.Heal);
                declared.Add(pair);
            }

            var declaredByDonor = declared.SelectMany(pair => new[] { pair.Harm, pair.Heal }).ToLookup(donor => donor);
            foreach (var pair in declared)
            {
                if (declaredByDonor[pair.Harm].Count() != 1 || declaredByDonor[pair.Heal].Count() != 1)
                {
                    WarnUnavailablePair(pair, "conflicting counterpart declarations");
                    continue;
                }
                identity.AddPair(pair.Harm.AssetGuid, pair.Heal.AssetGuid);
            }

            // Establish counterpart identity from the primary declarations before
            // considering public aliases. A known role never imports a different
            // feature's requirements or creates a competing primary partner.
            var nativeOptions = ReadRoleOptions(library, registry);
            AddUniquePairs(library, identity, nativeOptions, claimedByProvider, reportAmbiguity: true);
            var nativeCompetitors = new HashSet<BlueprintAbility>(nativeOptions
                .SelectMany(pair => new[] { pair.Harm.Donor, pair.Heal.Donor }));
            nativeCompetitors.UnionWith(claimedByProvider);

            var roles = new List<TurnUndeadChannelRoute>(registry);
            foreach (var row in identified.Where(path => !path.CotwBaseRegistration && HasVerifiedNativeGrant(library, path)))
            {
                var role = registeredRoles[row.Donor].Distinct().ToArray();
                if (identity.Pairs.TryGetValue(row.ValidatedDonorGuid, out var pair))
                    row.PositiveHarm = row.ValidatedDonorGuid == pair.Harm;
                else if (role.Length == 1) row.PositiveHarm = role[0];
                else continue;
                roles.Add(row);
            }
            identity.Roles = roles.ToArray();
            var continuity = ReadRoleOptions(library, identity.Roles).Where(pair =>
                pair.Harm.CotwBaseRegistration != pair.Heal.CotwBaseRegistration).ToArray();
            AddUniquePairs(library, identity, continuity, nativeCompetitors, reportAmbiguity: false);
            identity.HistoricalPairs = nativeOptions;
            return identity;
        }

        private static void WarnUnavailablePair((BlueprintAbility Harm, BlueprintAbility Heal) pair, string reason)
        {
            TurnUndeadDiagnostics.Warning("provider.counterpart-unavailable",
                pair.Harm.AssetGuid + "/" + pair.Heal.AssetGuid + ": " + reason + ".");
        }

        private static bool HasVerifiedNativeGrant(LibraryScriptableObject library, TurnUndeadChannelRoute row) =>
            TurnUndeadChannelRoute.DirectGrants(row.Source).Contains(row.Donor) || FindCorroboratedRoot(library, row) != null;

        private static (TurnUndeadChannelRoute Heal, TurnUndeadChannelRoute Harm)[] ReadRoleOptions(
            LibraryScriptableObject library, IEnumerable<TurnUndeadChannelRoute> roles)
        {
            var rows = roles.ToArray();
            var conflicting = new HashSet<BlueprintAbility>(rows.GroupBy(row => row.Donor)
                .Where(group => group.Select(row => row.PositiveHarm).Distinct().Count() != 1).Select(group => group.Key));
            return rows.Where(row => !conflicting.Contains(row.Donor)).GroupBy(row => row.Source)
                .SelectMany(cohort => cohort.Where(row => !row.PositiveHarm)
                    .SelectMany(heal => cohort.Where(harm => harm.PositiveHarm && harm.Donor != heal.Donor &&
                        CouldShareDeclaredPool(library, harm, heal)).Select(harm => (Heal: heal, Harm: harm))))
                .ToArray();
        }

        private static void AddUniquePairs(LibraryScriptableObject library, ProviderIdentity identity,
            IEnumerable<(TurnUndeadChannelRoute Heal, TurnUndeadChannelRoute Harm)> options,
            ISet<BlueprintAbility> reserved, bool reportAmbiguity)
        {
            var eligible = options.Where(pair => !identity.Pairs.ContainsKey(pair.Harm.ValidatedDonorGuid) &&
                !identity.Pairs.ContainsKey(pair.Heal.ValidatedDonorGuid) &&
                !reserved.Contains(pair.Harm.Donor) && !reserved.Contains(pair.Heal.Donor)).ToArray();
            var harmByHeal = eligible.ToLookup(role => role.Heal.Donor, role => role.Harm.Donor);
            var healByHarm = eligible.ToLookup(role => role.Harm.Donor, role => role.Heal.Donor);
            foreach (var row in harmByHeal)
            {
                var heal = row.Key;
                var possible = row.Distinct().ToArray();
                if (possible.Length != 1)
                {
                    if (reportAmbiguity)
                        TurnUndeadDiagnostics.Warning("provider.counterpart-ambiguous", heal.AssetGuid + ": competing harm donors " +
                            string.Join(",", possible.Select(donor => donor.AssetGuid).OrderBy(value => value, StringComparer.Ordinal)) +
                            ". Register the exact counterparts to share a Turn action.");
                    continue;
                }
                var harm = possible[0];
                if (healByHarm[harm].Distinct().Count() != 1 ||
                    !eligible.Any(role => role.Harm.Donor == harm && role.Heal.Donor == heal &&
                        ShareVerifiedIdentityPool(library, role.Harm, role.Heal))) continue;
                identity.AddPair(harm.AssetGuid, heal.AssetGuid);
            }
        }

        private static void PreserveProviderForms(LibraryScriptableObject library, ProviderIdentity identity,
            IEnumerable<TurnUndeadChannelRoute> identified, IEnumerable<TurnUndeadChannelRoute> candidates,
            ICollection<TurnUndeadArchivedPair> archivedPairs)
        {
            var pathsByDonor = candidates.ToLookup(path => path.Donor);
            var realHarmDonors = new HashSet<BlueprintAbility>(pathsByDonor.Select(paths => paths.Key));
            foreach (var role in identity.HistoricalPairs)
            {
                if (identity.Pairs.ContainsKey(role.Heal.ValidatedDonorGuid) ||
                    identity.Pairs.ContainsKey(role.Harm.ValidatedDonorGuid) ||
                    !ShareVerifiedIdentityPool(library, role.Harm, role.Heal)) continue;
                var harmRoot = ReadArchivedOrigin(library, role.Harm);
                if (harmRoot == null) continue;
                foreach (var healRoot in pathsByDonor[role.Heal.Donor].Where(path => path.Source == role.Heal.Source)
                    .SelectMany(path => path.OwnWrappers).Distinct().Where(wrapper => wrapper != harmRoot))
                {
                    if (archivedPairs.Any(pair => pair.Source == role.Heal.Source && pair.Heal == role.Heal.Donor &&
                        pair.Harm == role.Harm.Donor && pair.HealOrigin == healRoot && pair.HarmOrigin == harmRoot)) continue;
                    archivedPairs.Add(new TurnUndeadArchivedPair(role.Heal.Source, role.Harm.Donor, harmRoot,
                        role.Heal.Donor, healRoot, ReadIdentityPool(library, role.Heal)));
                }
            }

            // Register retiring keys independently of how the verified heal was
            // published. None of these identity-only forms contributes a payer.
            var publicBySource = identified.Where(row => !row.CotwBaseRegistration && HasVerifiedNativeGrant(library, row))
                .ToLookup(row => row.Source);
            var retiredOptions = identity.HistoricalPairs.Concat(identity.Roles.Where(row => !row.PositiveHarm)
                .SelectMany(heal => publicBySource[heal.Source].Where(other => other.Donor != heal.Donor &&
                        ShareVerifiedIdentityPool(library, other, heal))
                    .Select(other => (Heal: heal, Harm: other))));
            foreach (var role in retiredOptions)
            {
                if (identity.Pairs.TryGetValue(role.Heal.ValidatedDonorGuid, out var pair) &&
                    pair.Harm == role.Harm.ValidatedDonorGuid) continue;
                foreach (var path in pathsByDonor[role.Heal.Donor].Where(path => path.Source == role.Heal.Source))
                {
                    foreach (var wrapper in path.OwnWrappers)
                    {
                        if (!path.SavedWrapperDonors.TryGetValue(wrapper, out var forms))
                            path.SavedWrapperDonors.Add(wrapper, forms = new HashSet<string>(StringComparer.Ordinal));
                        forms.Add(role.Harm.ValidatedDonorGuid);
                    }
                    if (!realHarmDonors.Contains(role.Harm.Donor))
                        path.DormantSharedDirectDonors.Add(role.Harm.ValidatedDonorGuid);
                }
            }
        }

        private static BlueprintAbility ReadArchivedOrigin(LibraryScriptableObject library, TurnUndeadChannelRoute role)
        {
            if (role.HasVerifiedWrapper(library, role.DeclaredRoot)) return role.DeclaredRoot;
            return role.HasVerifiedWrapper(library, role.Donor.Parent) ? role.Donor.Parent : null;
        }

        private static BlueprintAbilityResource ReadIdentityPool(LibraryScriptableObject library,
            TurnUndeadChannelRoute route)
        {
            if (route.AdmittedPool != null) return route.AdmittedPool;
            // A broken donor can still have an exact pool on its original grant.
            // This is identity evidence only and never contributes spending logic.
            var pools = route.Source.GetComponents<AddAbilityResources>()
                .Select(grant => grant.Resource).Where(pool => IsRegistered(library, pool)).Distinct().ToArray();
            return pools.Length == 1 ? pools[0] : null;
        }

        private static bool CouldShareDeclaredPool(LibraryScriptableObject library,
            TurnUndeadChannelRoute harm, TurnUndeadChannelRoute heal)
        {
            var harmPool = ReadIdentityPool(library, harm);
            var healPool = ReadIdentityPool(library, heal);
            return harmPool == null || healPool == null || harmPool == healPool;
        }

        private static bool ShareVerifiedIdentityPool(LibraryScriptableObject library,
            TurnUndeadChannelRoute harm, TurnUndeadChannelRoute heal)
        {
            var pool = ReadIdentityPool(library, harm);
            return pool != null && pool == ReadIdentityPool(library, heal);
        }

        private static void AddVerifiedGrantPaths(LibraryScriptableObject library,
            TurnUndeadChannelRoute[] declarations, TurnUndeadChannelRoute[] donors, List<TurnUndeadChannelRoute> candidates,
            IReadOnlyDictionary<string, TurnUndeadSourceContract> stockContracts)
        {
            var stockDonors = stockContracts.Keys.Select(key => FindBlueprint<BlueprintAbility>(library, key))
                .Where(donor => donor != null)
                .Select(donor => new TurnUndeadChannelRoute(null, donor, null, null))
                .Where(route => TryAdmitDonor(library, route, stockContracts));
            var known = donors.Concat(stockDonors).GroupBy(path => path.Donor)
                .Select(group => group.FirstOrDefault(path => path.PositiveHarm) ?? group.First());
            var byDonor = known.ToDictionary(path => path.Donor);
            foreach (var feature in library.BlueprintsByAssetId.Values.OfType<BlueprintFeature>())
            {
                foreach (var knownPath in TurnUndeadChannelRoute.DirectGrants(feature)
                    .SelectMany(ability => new[] { ability }.Concat(
                        ability.GetComponent<AbilityVariants>()?.Variants ?? Array.Empty<BlueprintAbility>()))
                    .Where(ability => ability != null && byDonor.ContainsKey(ability)).Distinct()
                    .Select(ability => byDonor[ability]))
                {
                    // An identifiable declaration reserves its scope even if its requirements
                    // were rejected. Infer only where no such declaration governs these edges.
                    if (declarations.Any(path => path.Source == feature && path.Donor == knownPath.Donor)) continue;
                    var alias = new TurnUndeadChannelRoute(feature, knownPath.Donor, null, null)
                    {
                        PositiveHarm = knownPath.PositiveHarm
                    };
                    if (TryAdmitDonor(library, alias, stockContracts))
                        ResolveGrantScopes(library, new[] { alias }, new[] { alias }, candidates);
                }
            }
        }

        private static bool ArePaired(TurnUndeadChannelRoute left, TurnUndeadChannelRoute right,
            IReadOnlyDictionary<string, (string Harm, string Heal)> pairs)
        {
            return left.ValidatedDonorGuid != null && pairs.TryGetValue(left.ValidatedDonorGuid, out var pair) &&
                (left.ValidatedDonorGuid == pair.Harm ? pair.Heal : pair.Harm) == right.ValidatedDonorGuid &&
                left.Payment?.RequiredResource == right.Payment.RequiredResource;
        }

        private static TurnUndeadChannelRoute[] FindPaymentAliases(TurnUndeadChannelRoute canonical,
            IEnumerable<TurnUndeadChannelRoute> candidates, IReadOnlyDictionary<string, (string Harm, string Heal)> pairs)
        {
            return candidates.Where(candidate => candidate != canonical &&
                (candidate.Donor == canonical.Donor || ArePaired(candidate, canonical, pairs))).ToArray();
        }

        private static void ReportUnsupported(TurnUndeadChannelRoute route, Exception exception)
        {
            TurnUndeadDiagnostics.Warning("provider.unsupported", "source=" + route.Source?.AssetGuid +
                ";channel=" + route.Donor?.AssetGuid + "; " + exception.GetType().Name + ": " + exception.Message);
        }

        private static void RegisterAdditional(BlueprintRegistry registry, TurnUndeadBlueprintSet set,
            TurnUndeadChannelRoute channel, BlueprintFeature undeadType, BlueprintFeature selective, Sprite icon,
            ICollection<Action> savedForms, bool derivedDirect, BlueprintAbility reservedReleasedWrapper = null,
            string previousHealGuid = null)
        {
            var donor = channel.Donor;
            var calculator = donor.GetComponents<ContextAbilityParamsCalculator>().SingleOrDefault();
            var plan = calculator == null
                ? StockDcPlan(channel.Key, channel.StockDcClass, channel.StockDcStat)
                : new TurnUndeadDcPlan(calculator.GetType().FullName, () =>
                {
                    var cloned = UnityEngine.Object.Instantiate(calculator);
                    cloned.name = "$KMG_TurnUndead_" + channel.Key + "_Dc";
                    return cloned;
                });
            var payment = channel.Payment;
            string pool = DescribePool(payment.RequiredResource);
            string label = channel.ArchivedOnly ? "Saved Positive Channel" :
                IsPaladinExtraDonor(donor) ? "Extra Channel" : channel.Source.Name;
            if (!channel.ArchivedOnly && ReadCalculator(calculator, out var classes, out _) &&
                !string.IsNullOrEmpty(classes[0].Name))
                label = classes[0].Name + " " + label;
            label += ", " + pool + (CostsVary(channel) ? ", variable cost" :
                ", " + payment.Amount + (payment.Amount == 1 ? " use" : " uses"));

            string key = "PositiveChannel." + channel.Key;
            BlueprintAbility BuildForm(string formKey, bool menuChild, bool identityOnly = false)
            {
                int checkpoint = registry.RegisteredCount;
                var undo = new List<Action>();
                BlueprintAbility created = null;
                try
                {
                    var route = new TurnUndeadRoute(channel.Key, label, donor, payment.RequiredResource,
                        payment.Amount, PaymentText(channel, pool), channel, selective, undo);
                    return registry.RegisterDerived(TurnUndeadSourceCatalog.FeatSymbol, typeof(BlueprintFeature), formKey, () =>
                    {
                        if (!identityOnly)
                            return created = CreateAbility(null, route, plan, null, channel.Source, set.Feat,
                                undeadType, set.Fleeing, icon, menuChild);

                        created = ScriptableObject.CreateInstance<BlueprintAbility>();
                        created.name = "KMG_TurnUndead_" + formKey;
                        created.Range = AbilityRange.Personal;
                        created.CanTargetSelf = true;
                        created.Hidden = true;
                        MarkUnavailable(created);
                        return created;
                    });
                }
                catch (Exception exception)
                {
                    registry.RollbackTo(checkpoint);
                    RollbackText(undo);
                    if (created != null) DestroyConstructed(created, donor);
                    TurnUndeadDiagnostics.Warning(menuChild ? "provider.menu-unavailable" : "provider.direct-unavailable",
                        donor.AssetGuid + ": " + exception.Message);
                    return null;
                }
            }

            if (derivedDirect) channel.Direct = BuildForm(key + ".Ability", false);
            if (previousHealGuid != null && previousHealGuid != (channel.CapabilityDonorGuid ?? channel.ValidatedDonorGuid) &&
                channel.Representations.Any(path => path.ValidatedDonorGuid == previousHealGuid))
            {
                string previousDirectKey = "PositiveChannel." + previousHealGuid + "." + payment.RequiredResource.AssetGuid + ".Ability";
                savedForms.Add(() =>
                {
                    channel.SavedDirect = BuildForm(previousDirectKey, false);
                    if (channel.Direct == null) channel.Direct = channel.SavedDirect;
                });
            }
            foreach (string donorGuid in channel.Representations.SelectMany(path => path.DormantSharedDirectDonors).Distinct())
            {
                string savedKey = "PositiveChannel." + donorGuid + "." + payment.RequiredResource.AssetGuid + ".Ability";
                // An ambiguous counterpart can be necessary to load an acquired fact, but
                // cannot supply a payer or a new action. Unambiguous pairs use the normal form.
                savedForms.Add(() =>
                {
                    if (registry.FindRegistered(TurnUndeadSourceCatalog.FeatSymbol + ".Derived." + savedKey) == null)
                        BuildForm(savedKey, menuChild: false, identityOnly: true);
                });
            }
            var releasedWrapper = reservedReleasedWrapper;
            if (channel.ReleasedChild != null && releasedWrapper == null)
            {
                string warning = IsPaladinExtraDonor(donor) ? "cotw.extra-menu-unavailable" : "provider.menu-unavailable";
                TurnUndeadDiagnostics.Warning(warning, donor.AssetGuid + ": no verified released submenu.");
            }
            foreach (var wrapper in channel.GrantedWrappers.Concat(channel.ArchivedAsHarm
                .Select(pair => pair.HealOrigin)).Distinct().OrderByDescending(wrapper => wrapper == releasedWrapper))
            {
                BlueprintAbility child;
                if (wrapper == releasedWrapper)
                {
                    child = channel.ReleasedChild;
                    // When another wrapper owned the released placement, this
                    // wrapper could already have issued its own derived child.
                    savedForms.Add(() =>
                    {
                        var savedChild = BuildForm(key + "." + wrapper.AssetGuid + ".MenuChild", true);
                        if (savedChild != null)
                            channel.MenuForms.Add(new KeyValuePair<BlueprintAbility, BlueprintAbility>(wrapper, savedChild));
                    });
                }
                else
                {
                    try
                    {
                        string wrapperId = BlueprintId.Parse(wrapper.AssetGuid, "channel wrapper").Value;
                        child = BuildForm(key + "." + wrapperId + ".MenuChild", true);
                    }
                    catch (Exception exception)
                    {
                        TurnUndeadDiagnostics.Warning("provider.menu-unavailable", donor.AssetGuid + ": " + exception.Message);
                        continue;
                    }
                }
                if (child == null) continue;
                channel.MenuForms.Add(new KeyValuePair<BlueprintAbility, BlueprintAbility>(wrapper, child));
                if (channel.ArchivedAsHarm.Any(pair => pair.HealOrigin == wrapper))
                    child.GetComponent<TurnUndeadChannelAccess>().RetiredMenuOrigin = wrapper;
            }

            var retiredForms = channel.Representations.SelectMany(path => path.SavedWrapperDonors)
                .SelectMany(entry => entry.Value.Select(donorGuid => (Wrapper: entry.Key, Donor: donorGuid))).Distinct();
            foreach (var item in retiredForms)
            {
                savedForms.Add(() =>
                {
                    var retiredKey = "PositiveChannel." + item.Donor + "." + payment.RequiredResource.AssetGuid;
                    string formKey = retiredKey + "." + item.Wrapper.AssetGuid + ".MenuChild";
                    if (registry.FindRegistered(TurnUndeadSourceCatalog.FeatSymbol + ".Derived." + formKey) != null) return;
                    var retired = BuildForm(formKey, true, identityOnly: true);
                    if (retired == null) return;
                    retired.Parent = item.Wrapper;
                    retired.GetComponent<TurnUndeadChannelAccess>().RetiredMenuOrigin = item.Wrapper;
                    var fields = BlueprintUnitFactAccess.Resolve();
                    fields.Configure(retired, fields.GetDisplayName(set.Feat), fields.GetDescription(set.Feat), icon);
                });
            }

            // Stock heal once used its own key if harm was rejected.
            var formerHealRoots = channel.Representations.Where(path => path.ValidatedDonorGuid == previousHealGuid)
                .SelectMany(path => path.OwnWrappers).Distinct();
            foreach (var wrapper in formerHealRoots.Where(_ => previousHealGuid != (channel.CapabilityDonorGuid ?? channel.ValidatedDonorGuid)))
            {
                savedForms.Add(() =>
                {
                    var previousKey = "PositiveChannel." + previousHealGuid + "." + payment.RequiredResource.AssetGuid;
                    var savedChild = BuildForm(previousKey + "." + wrapper.AssetGuid + ".MenuChild", true);
                    if (savedChild != null)
                        channel.MenuForms.Add(new KeyValuePair<BlueprintAbility, BlueprintAbility>(wrapper, savedChild));
                });
            }

            TurnUndeadDiagnostics.Info("provider.route", "source=" + channel.Source.AssetGuid + ";channel=" +
                donor.AssetGuid + ";pool=" + payment.RequiredResource.AssetGuid + ";cost=" +
                (payment.CostIsCustom ? "custom" : payment.Amount.ToString()) + ";calculator=" + plan.Status +
                ";wrapper=" + channel.MenuForms.FirstOrDefault().Key?.AssetGuid + ";direct=" + channel.Direct?.AssetGuid +
                ";child=" + channel.Child?.AssetGuid);
        }

        private static bool IsExtraHealPayer(TurnUndeadChannelRoute path) =>
            path.ValidatedDonorGuid == TurnUndeadSourceCatalog.PaladinExtraHealGuid &&
            path.Payment?.RequiredResource?.AssetGuid == TurnUndeadSourceCatalog.PaladinExtraResourceGuid;

        private static BlueprintAbility SurvivingExtraWrapper(IEnumerable<TurnUndeadChannelRoute> paths,
            BlueprintAbility harm, BlueprintFeature source, BlueprintAbility originalWrapper)
        {
            var healPaths = paths.Where(IsExtraHealPayer).ToArray();
            var sourceWrappers = healPaths.Where(path => path.Source == source)
                .SelectMany(path => path.OwnWrappers).Distinct().ToArray();
            var harmParent = harm?.Parent;
            if (harmParent != null && sourceWrappers.Contains(harmParent)) return harmParent;
            if (sourceWrappers.Length == 1) return sourceWrappers[0];

            var wrappers = healPaths.SelectMany(path => path.OwnWrappers).Distinct().ToArray();
            // The exact harm variant is placement evidence even when it cannot pay.
            var placementCandidates = sourceWrappers.Length > 1 ? sourceWrappers : wrappers;
            var harmWrappers = placementCandidates.Where(wrapper => harm != null &&
                wrapper.GetComponent<AbilityVariants>()?.Variants?.Contains(harm) == true).ToArray();
            if (harmWrappers.Length == 1) return harmWrappers[0];
            if (wrappers.Contains(harmParent)) return harmParent;
            if (wrappers.Contains(originalWrapper)) return originalWrapper;
            var healParent = healPaths.FirstOrDefault()?.Donor.Parent;
            if (wrappers.Contains(healParent)) return healParent;
            return wrappers.Length == 1 ? wrappers[0] : null;
        }

        private static string RegisterPaladinExtra(LibraryScriptableObject library, BlueprintRegistry registry,
            TurnUndeadBlueprintSet set, TurnUndeadSourceBlueprints paladin,
            IEnumerable<TurnUndeadChannelRoute> candidates,
            IReadOnlyDictionary<string, TurnUndeadSourceContract> stockContracts,
            BlueprintFeature undeadType, BlueprintFeature selective, Sprite icon)
        {
            var harm = FindBlueprint<BlueprintAbility>(library, TurnUndeadSourceCatalog.PaladinExtraHarmGuid);
            var pool = FindBlueprint<BlueprintAbilityResource>(library, TurnUndeadSourceCatalog.PaladinExtraResourceGuid);
            if (harm == null && pool == null) return "absent";

            var payer = new TurnUndeadChannelRoute(null, harm, null, null);
            if (harm == null || !TryAdmitDonor(library, payer, stockContracts))
            {
                payer = candidates.FirstOrDefault(path => IsExtraHealPayer(path) &&
                    path.Payment.RequiredResource == pool);
            }

            if (payer == null)
            {
                const string drift = "No supported payer for the released Extra Channel child.";
                TurnUndeadDiagnostics.Warning("cotw.extra-route-unavailable", drift);
                return "drift: " + drift;
            }

            BlueprintAbility produced = null;
            var undo = new List<Action>();
            var donor = payer.Donor;
            var contract = paladin.Contract;
            var dcClass = payer.StockDcClass;
            int checkpoint = registry.RegisteredCount;
            try
            {
                var dc = PlanExtraCalculator(contract, donor, pool, paladin.NativeHarm, dcClass);
                var payment = payer.Payment;
                var route = new TurnUndeadRoute("PaladinExtra", "Paladin, Extra Channel", donor, pool,
                    payment.Amount, DescribeShippedPayment(contract, payment), selective: selective, undoText: undo);
                var child = registry.Register<BlueprintAbility>(TurnUndeadSourceCatalog.PaladinExtraMenuChildSymbol, () =>
                {
                    produced = CreateAbility(contract, route, dc, dcClass, paladin.SourceFeature,
                        set.Feat, undeadType, set.Fleeing, icon, true);
                    ValidateAbility(contract, produced, donor, TurnUndeadSourceCatalog.PaladinExtraResourceGuid,
                        payment.Amount, set.Fleeing, icon, selective);
                    return produced;
                });
                paladin.AttachExtraRoute(harm, donor, child);
                return "present";
            }
            catch (Exception exception)
            {
                registry.RollbackTo(checkpoint);
                if (produced != null) DestroyConstructed(produced, donor);
                RollbackText(undo);
                string drift = exception.GetType().Name + ": " + exception.Message;
                TurnUndeadDiagnostics.Warning("cotw.extra-route-unavailable", donor.AssetGuid + ": " + drift);
                return "drift: " + drift;
            }
        }

        private static TurnUndeadDcPlan PlanExtraCalculator(TurnUndeadSourceContract contract,
            BlueprintAbility donor, BlueprintAbilityResource pool, BlueprintAbility ordinary,
            BlueprintCharacterClass dcClass)
        {
            if (donor == null || pool == null || dcClass == null ||
                pool.AssetGuid != TurnUndeadSourceCatalog.PaladinExtraResourceGuid ||
                ReadPayment(donor)?.RequiredResource != pool)
                throw new InvalidOperationException("Extra Channel has no supported spending contract on the extra pool.");
            bool heal = donor.AssetGuid == TurnUndeadSourceCatalog.PaladinExtraHealGuid;
            if (!heal)
            {
                string drift = ExtraRouteDrift(donor, pool, ReadPayment(donor));
                if (drift != null) throw new InvalidOperationException(drift);
            }
            var plan = PlanDcCalculator(contract, "PaladinExtra", donor, dcClass, false);
            if (ordinary != null)
                RequirePlannedProgression(contract, plan, PlanDcCalculator(contract, contract.DisplayName, ordinary, dcClass, true));
            return plan;
        }

        /// <summary>
        /// The extra-channel route spends a different pool for the same paladin channel, so its DC must
        /// count exactly the levels the ordinary paladin route counts. The comparison uses what the
        /// calculator's level sum depends on: the class identities (asset GUIDs, as a multiset, since the
        /// sum is order-independent and a repeated class counts twice), the archetype restrictions CotW's
        /// calculator applies per class (asset GUIDs), and the statistic. A calculator whose shape is
        /// outside the verified one (kineticist or property statistic, an unreadable archetype field) is
        /// unreadable and refused. Asset names appear only in the diagnostic. A donor that lost its
        /// progression, gained a same-named substitute class, or added a restriction is refused here
        /// rather than offered with a different DC.
        /// </summary>
        private static void RequirePlannedProgression(TurnUndeadSourceContract contract, TurnUndeadDcPlan dc,
            TurnUndeadDcPlan ordinary)
        {
            BlueprintComponent extraCalculator = null;
            BlueprintComponent ordinaryCalculator = null;
            try
            {
                extraCalculator = dc.Create();
                ordinaryCalculator = ordinary.Create();
                CompareProgression(contract, extraCalculator, ordinaryCalculator);
            }
            finally
            {
                if (extraCalculator != null) UnityEngine.Object.DestroyImmediate(extraCalculator);
                if (ordinaryCalculator != null) UnityEngine.Object.DestroyImmediate(ordinaryCalculator);
            }
        }

        private static void CompareProgression(TurnUndeadSourceContract contract, BlueprintComponent extra,
            BlueprintComponent ordinary)
        {
            string extraKey = ProgressionKey(extra), ordinaryKey = ProgressionKey(ordinary);
            if (extraKey == null || ordinaryKey == null || !string.Equals(extraKey, ordinaryKey, StringComparison.Ordinal))
                throw new InvalidOperationException("the extra route's DC progression (" + (CalculatorShape(extra) ?? "unreadable") +
                    ") differs from the " + contract.DisplayName + " route's (" + (CalculatorShape(ordinary) ?? "unreadable") +
                    ") in class identities, archetype restrictions or statistic");
        }

        private static BlueprintComponent SingleCalculator(BlueprintAbility ability)
        {
            BlueprintComponent[] calculators = ability == null ? Array.Empty<BlueprintComponent>() :
                (ability.ComponentsArray ?? Array.Empty<BlueprintComponent>()).Where(value => value is ContextAbilityParamsCalculator).ToArray();
            return calculators.Length == 1 ? calculators[0] : null;
        }

        /// <summary>
        /// What a calculator's DC level and statistic depend on, by identity: sorted class GUIDs (with
        /// repeats), sorted archetype-restriction GUIDs, and the statistic. Null when unreadable.
        /// </summary>
        internal static string ProgressionKey(BlueprintComponent calculator)
        {
            BlueprintCharacterClass[] classes;
            StatType stat;
            if (calculator == null || !ReadCalculator(calculator, out classes, out stat)) return null;
            // Every entry needs a usable identity: an unidentified class or restriction is unreadable, never "none".
            if (classes.Any(value => string.IsNullOrEmpty(value.AssetGuid))) return null;
            string[] archetypes = ReadArchetypes(calculator);
            if (archetypes == null) return null;
            return string.Join(",", classes.Select(value => value.AssetGuid).OrderBy(value => value, StringComparer.Ordinal).ToArray()) +
                "|" + string.Join(",", archetypes.OrderBy(value => value, StringComparer.Ordinal).ToArray()) + "|" + stat;
        }

        /// <summary>Archetype-restriction GUIDs: none for the native calculator; CotW's archetypes field, or null if unreadable.</summary>
        private static string[] ReadArchetypes(BlueprintComponent calculator)
        {
            if (calculator is ContextCalculateAbilityParamsBasedOnClass) return Array.Empty<string>();
            FieldInfo field = calculator.GetType().GetField("archetypes", PrivateInstance);
            if (field == null) return null;
            var values = field.GetValue(calculator) as BlueprintArchetype[];
            if (values == null) return null;
            if (values.Any(value => value == null || string.IsNullOrEmpty(value.AssetGuid))) return null;
            return values.Select(value => value.AssetGuid).ToArray();
        }

        private static string GuidPrefix(string guid)
        {
            return string.IsNullOrEmpty(guid) ? "(no GUID)" : guid.Substring(0, Math.Min(8, guid.Length));
        }

        /// <summary>Diagnostic only: class and archetype asset names, and the statistic.</summary>
        private static string CalculatorShape(BlueprintComponent calculator)
        {
            BlueprintCharacterClass[] classes;
            StatType stat;
            if (calculator == null || !ReadCalculator(calculator, out classes, out stat)) return null;
            string[] archetypes = ReadArchetypes(calculator);
            return string.Join(" + ", classes.Select(value => value.name + " " + GuidPrefix(value.AssetGuid)).ToArray()) +
                (archetypes == null ? "; archetypes unreadable" : archetypes.Length == 0 ? "" : "; archetypes " + string.Join(", ", archetypes)) + "; " + stat;
        }

        /// <summary>
        /// Destroys a constructed Turn ability that never reached the registry, with every component it
        /// does not share with its donor (CreateAbility gives it only fresh ones; the donor's stay live).
        /// </summary>
        private static void DestroyConstructed(BlueprintAbility ability, BlueprintAbility donor)
        {
            var shared = new HashSet<BlueprintComponent>(donor == null ? Array.Empty<BlueprintComponent>() :
                donor.ComponentsArray ?? Array.Empty<BlueprintComponent>());
            foreach (BlueprintComponent component in ability.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                if (component != null && !shared.Contains(component)) UnityEngine.Object.DestroyImmediate(component);
            UnityEngine.Object.DestroyImmediate(ability);
        }

        private static string ExtraRouteDrift(BlueprintAbility harm, BlueprintAbilityResource resource,
            AbilityResourceLogic payment)
        {
            string drift = null;
            if (harm == null || resource == null)
                drift = "extra harm " + (harm != null) + ", extra pool " + (resource != null);
            else
            {
                if (payment == null || payment.RequiredResource != resource)
                    drift = "extra harm has no supported spending contract on the extra pool";
                else if (!(harm.ComponentsArray ?? Array.Empty<BlueprintComponent>()).OfType<AbilityCasterAlignment>().Any())
                    drift = "extra harm lost its lawful good restriction";
                else if (harm.ActionType != UnitCommand.CommandType.Standard ||
                    (harm.ComponentsArray ?? Array.Empty<BlueprintComponent>()).OfType<AbilityTargetsAround>().Count() != 1)
                    drift = "extra harm is no longer a standard-action burst";
                else
                {
                    try
                    {
                        NativeSelectiveChannel(harm);
                    }
                    catch (InvalidOperationException exception) { drift = exception.Message; }
                }
            }
            return drift;
        }

        private static (BlueprintBuff Fleeing, BlueprintFeature Feat) RegisterCore(BlueprintRegistry registry,
            BlueprintBuff nativeFlight, Sprite featIcon)
        {
            var undoText = new List<Action>();
            int checkpoint = registry.RegisteredCount;
            BlueprintFeature feat = null;
            BlueprintBuff fleeing = null;
            TurnUndeadFleeingState state = null;
            try
            {
                // Resolve both required descriptions before constructing the saved Unity objects.
                var featName = LocalizationService.Create("KMG.Feat.TurnUndead.Name", "Turn Undead", undoText);
                var featDescription = LocalizationService.Create("KMG.Feat.TurnUndead.Description",
                    "Requires an acquired ability to channel positive energy. As a standard action, spend the uses required by the acquired channel this action uses to turn undead within 30 feet. Each affected undead attempts a Will save against that channel's DC or flees for 1 minute. Intelligent undead can repeat the save each round. Selective Channel limits the burst to enemy undead. Turning has no healing or damage effect.", undoText);
                var fleeingName = LocalizationService.Create("KMG.TurnUndead.Fleeing.Name", "Turned", undoText);
                var fleeingDescription = LocalizationService.Create("KMG.TurnUndead.Fleeing.Description",
                    "This undead creature was turned by channeled positive energy and flees in panic. Intelligent undead attempt a new Will save each round to end the effect; mindless undead do not. The effect lasts 1 minute.", undoText);
                var fields = BlueprintUnitFactAccess.Resolve();
                registry.Register(TurnUndeadSourceCatalog.FleeingBuffSymbol, () =>
                {
                    // Keep the native presentation, stacking and FX links. Own only the new logic.
                    fleeing = BlueprintCloneService.Clone(nativeFlight, "KMG_TurnUndead_Fleeing");
                    state = ScriptableObject.CreateInstance<TurnUndeadFleeingState>();
                    state.name = TurnUndeadFleeingState.ComponentName;
                    fleeing.ComponentsArray = new BlueprintComponent[] { state };
                    fields.Configure(fleeing, fleeingName, fleeingDescription, nativeFlight.Icon);
                    return fleeing;
                });
                registry.Register(TurnUndeadSourceCatalog.FeatSymbol, () =>
                {
                    feat = ScriptableObject.CreateInstance<BlueprintFeature>();
                    feat.name = "KMG_TurnUndead_Feat";
                    feat.Ranks = 1;
                    feat.HideInUI = false;
                    feat.IsClassFeature = false;
                    feat.Groups = new[] { FeatureGroup.Feat };
                    feat.ComponentsArray = Array.Empty<BlueprintComponent>();
                    fields.Configure(feat, featName, featDescription, featIcon);
                    return feat;
                });
                return (fleeing, feat);
            }
            catch
            {
                registry.RollbackTo(checkpoint);
                RollbackText(undoText);
                if (state != null) UnityEngine.Object.DestroyImmediate(state);
                if (fleeing != null) UnityEngine.Object.DestroyImmediate(fleeing);
                if (feat != null) UnityEngine.Object.DestroyImmediate(feat);
                throw;
            }
        }

        private static void AttachFeatComponents(TurnUndeadBlueprintSet set)
        {
            var prerequisite = ScriptableObject.CreateInstance<PrerequisiteTurnUndeadChannel>();
            prerequisite.name = "$KMG_TurnUndead_Prerequisite";
            prerequisite.Routes = set.Routes;
            prerequisite.Features = set.Routes.SelectMany(route => new[] { route.Source }
                .Concat(route.AlternateGrants.Select(path => path.Source))).Distinct().ToArray();
            prerequisite.Amount = 1;
            prerequisite.Group = Prerequisite.GroupType.All;
            var components = new List<BlueprintComponent> { prerequisite };
            foreach (TurnUndeadChannelRoute route in set.Routes.Where(value => value.Direct != null))
            {
                var grant = ScriptableObject.CreateInstance<TurnUndeadChannelGrant>();
                var shipped = set.Sources.FirstOrDefault(source => source.Direct == route.Direct);
                grant.name = "$KMG_TurnUndead_Grant_" + (shipped == null ? route.Key : shipped.Contract.DisplayName);
                grant.Configure(route);
                components.Add(grant);
            }
            var state = ScriptableObject.CreateInstance<TurnUndeadArchiveState>();
            state.name = TurnUndeadArchiveState.ComponentName;
            components.Add(state);
            set.Feat.ComponentsArray = components.ToArray();
        }

        /// <summary>One payment route of a source: the harm channel it mirrors, the pool it spends and its cost.</summary>
        private sealed class TurnUndeadRoute
        {
            internal TurnUndeadRoute(string key, string displayName, BlueprintAbility harm,
                BlueprintAbilityResource resource, int cost, string poolText, TurnUndeadChannelRoute channel = null,
                BlueprintFeature selective = null, ICollection<Action> undoText = null, bool ordinaryPresentation = false)
            {
                Key = key; DisplayName = displayName; Harm = harm; Resource = resource; Cost = cost; PoolText = poolText;
                Channel = channel;
                Selective = selective;
                UndoText = undoText;
                OrdinaryPresentation = ordinaryPresentation;
            }

            internal string Key { get; private set; }
            internal string DisplayName { get; private set; }
            internal BlueprintAbility Harm { get; private set; }
            internal BlueprintAbilityResource Resource { get; private set; }
            internal int Cost { get; private set; }
            internal string PoolText { get; private set; }
            internal TurnUndeadChannelRoute Channel { get; }
            internal BlueprintFeature Selective { get; }
            internal ICollection<Action> UndoText { get; }
            internal bool OrdinaryPresentation { get; }
        }

        /// <summary>
        /// Constructs one Turn ability. It owns every Unity object it allocates until it returns: if any
        /// step throws, those objects are destroyed before the exception leaves (the donor is never touched).
        /// </summary>
        private static BlueprintAbility CreateAbility(TurnUndeadSourceContract contract,
            TurnUndeadRoute route, TurnUndeadDcPlan dc, BlueprintCharacterClass dcClass, BlueprintFeature sourceFeature,
            BlueprintFeature feat, BlueprintFeature undeadType, BlueprintBuff fleeing,
            Sprite icon, bool menuChild)
        {
            var owned = new List<UnityEngine.Object>();
            try
            {
                return BuildAbility(contract, route, dc, sourceFeature, feat, undeadType, fleeing, icon, menuChild, owned);
            }
            catch
            {
                foreach (UnityEngine.Object value in owned)
                    if (value != null) UnityEngine.Object.DestroyImmediate(value);
                throw;
            }
        }

        private static T Own<T>(List<UnityEngine.Object> owned, T value) where T : UnityEngine.Object
        {
            if (value != null) owned.Add(value);
            return value;
        }

        private static BlueprintAbility BuildAbility(TurnUndeadSourceContract contract,
            TurnUndeadRoute route, TurnUndeadDcPlan dc, BlueprintFeature sourceFeature,
            BlueprintFeature feat, BlueprintFeature undeadType, BlueprintBuff fleeing,
            Sprite icon, bool menuChild, List<UnityEngine.Object> owned)
        {
            BlueprintAbility harm = route.Harm;
            string stem = "KMG_TurnUndead_" + route.Key +
                (menuChild ? "_MenuChild" : "_Ability");
            BlueprintAbility result = Own(owned, harm != null
                ? BlueprintCloneService.Clone(harm, stem) : ScriptableObject.CreateInstance<BlueprintAbility>());
            result.name = stem;
            BlueprintComponent parameters = Own(owned, dc.Create());
            string savingDc = route.Channel == null
                ? SavingDcText(parameters, sourceFeature, harm) : SavingDcText(route.Channel, parameters);
            if (route.OrdinaryPresentation) SetOrdinaryPresentation(result, route, savingDc, icon, feat);
            else SetPresentation(result, "KMG.TurnUndead." + route.Key, route.DisplayName, route.PoolText,
                    savingDc, icon, route.UndoText);
            result.Type = AbilityType.Supernatural;
            result.ActionType = UnitCommand.CommandType.Standard;
            result.SetIsFullRoundAction(false);
            result.AvailableMetamagic = 0;
            result.Range = AbilityRange.Personal;
            result.CanTargetSelf = true;
            result.CanTargetEnemies = false;
            result.CanTargetFriends = false;
            result.CanTargetPoint = false;
            result.SpellResistance = false;
            result.Parent = null;
            result.Hidden = false;
            result.LocalizedDuration = LocalizationService.Create(
                "KMG.TurnUndead.Duration", "1 minute", route.UndoText);
            result.LocalizedSavingThrow = LocalizationService.Create(
                "KMG.TurnUndead.SavingThrow", "Will negates", route.UndoText);
            result.MaterialComponent = new BlueprintAbility.MaterialComponentData();

            BlueprintComponent[] native = harm?.ComponentsArray ?? Array.Empty<BlueprintComponent>();
            var components = new List<BlueprintComponent>();

            components.Add(parameters);

            if (route.Resource != null)
            {
                AbilityResourceLogic resourceLogic;
                if (route.Channel == null)
                    resourceLogic = Own(owned, ScriptableObject.CreateInstance<AbilityResourceLogic>());
                else
                {
                    var payment = Own(owned, ScriptableObject.CreateInstance<TurnUndeadChannelPayment>());
                    ConfigurePayment(payment, route.Channel, "$KMG_TurnUndead_" + route.Key + "_Resource");
                    resourceLogic = payment;
                }
                resourceLogic.name = "$KMG_TurnUndead_" + route.Key + "_Resource";
                resourceLogic.RequiredResource = route.Resource;
                resourceLogic.IsSpendResource = true;
                resourceLogic.Amount = route.Cost;
                resourceLogic.CostIsCustom = route.Channel?.Payment.CostIsCustom ?? false;
                if (route.Channel == null) resourceLogic.ResourceCostIncreasingFacts = new List<BlueprintUnitFact>();
                components.Add(resourceLogic);
            }

            AbilityTargetsAround targets = Own(owned, ScriptableObject.CreateInstance<AbilityTargetsAround>());
            targets.name = "$KMG_TurnUndead_" + route.Key + "_Targets";
            SetField(targets, "m_Radius", new Feet(30));
            SetField(targets, "m_TargetType", TargetType.Any);
            SetField(targets, "m_Condition", new ConditionsChecker
            {
                Operation = Operation.And,
                Conditions = new Condition[]
                {
                    // Every undead within the native 30-foot burst, the channeler
                    // included when it is itself undead (the native targeting
                    // includes the caster); no other selection exception exists.
                    new ContextConditionHasFact { Fact = undeadType, Not = false },
                }
            });
            components.Add(targets);

            // The native harm channel's own structure: with Selective Channel the burst
            // reaches only enemy undead, otherwise every undead; only included units
            // roll (the save is inside each branch, the effect's own save is Unknown).
            BlueprintUnitFact selective = route.Selective ?? NativeSelectiveChannel(harm);
            Func<GameAction> turnSave = () => new ContextActionSavingThrow
            {
                Type = SavingThrowType.Will,
                Actions = new ActionList
                {
                    Actions = new GameAction[]
                    {
                        new ContextActionConditionalSaved
                        {
                            Succeed = new ActionList { Actions = Array.Empty<GameAction>() },
                            Failed = new ActionList
                            {
                                Actions = new GameAction[]
                                {
                                    new ContextActionApplyBuff
                                    {
                                        Buff = fleeing,
                                        DurationValue = new ContextDurationValue
                                        {
                                            Rate = DurationRate.Minutes,
                                            DiceType = Kingmaker.RuleSystem.DiceType.Zero,
                                            DiceCountValue = 0,
                                            BonusValue = TurnUndeadRules.DurationMinutes
                                        },
                                        IsFromSpell = false,
                                        IsNotDispelable = true,
                                        AsChild = true
                                    }
                                }
                            }
                        }
                    }
                }
            };
            var effect = Own(owned, ScriptableObject.CreateInstance<AbilityEffectRunAction>());
            effect.name = "$KMG_TurnUndead_" + route.Key + "_Effect";
            effect.SavingThrowType = SavingThrowType.Unknown;
            effect.Actions = new ActionList
            {
                Actions = new GameAction[]
                {
                    new Conditional
                    {
                        Comment = "Selective Channel: enemy undead only",
                        ConditionsChecker = new ConditionsChecker
                        {
                            Operation = Operation.And,
                            Conditions = new Condition[] { new ContextConditionCasterHasFact { Fact = selective, Not = false } }
                        },
                        IfTrue = new ActionList
                        {
                            Actions = new GameAction[]
                            {
                                new Conditional
                                {
                                    Comment = "enemy",
                                    ConditionsChecker = new ConditionsChecker
                                    {
                                        Operation = Operation.And,
                                        Conditions = new Condition[] { new ContextConditionIsEnemy { Not = false } }
                                    },
                                    IfTrue = new ActionList { Actions = new GameAction[] { turnSave() } },
                                    IfFalse = new ActionList { Actions = Array.Empty<GameAction>() }
                                }
                            }
                        },
                        IfFalse = new ActionList { Actions = new GameAction[] { turnSave() } }
                    }
                }
            };
            components.Add(effect);

            foreach (AbilitySpawnFx fx in native.OfType<AbilitySpawnFx>())
            {
                AbilitySpawnFx copy = Own(owned, UnityEngine.Object.Instantiate(fx));
                copy.name = "$KMG_TurnUndead_" + route.Key + "_Fx_" + components.Count;
                components.Add(copy);
            }
            foreach (AbilityCasterAlignment alignment in native.OfType<AbilityCasterAlignment>().Where(_ => route.Channel == null))
            {
                AbilityCasterAlignment copy = Own(owned, UnityEngine.Object.Instantiate(alignment));
                copy.name = "$KMG_TurnUndead_" + route.Key + "_Alignment_" + components.Count;
                components.Add(copy);
            }

            // Execution requires both the feat and this exact source. Two
            // single-fact checkers: the native NeedsAll mode only tests the last.
            components.Add(Own(owned, CasterHas("$KMG_TurnUndead_" + route.Key + "_RequiresFeat", feat)));
            if (route.Channel == null && sourceFeature != null)
                components.Add(Own(owned, CasterHas("$KMG_TurnUndead_" + route.Key + "_RequiresSource", sourceFeature)));
            if (route.Channel != null)
            {
                var access = Own(owned, ScriptableObject.CreateInstance<TurnUndeadChannelAccess>());
                access.name = "$KMG_TurnUndead_" + route.Key + "_Access";
                access.Route = route.Channel;
                access.Action = result;
                components.Add(access);
            }
            if (menuChild)
            {
                // Variant menus show a child only when both facts are present.
                components.Add(Own(owned, ShowIf("$KMG_TurnUndead_" + route.Key + "_ShowIfFeat", feat)));
                if (route.Channel == null && sourceFeature != null)
                    components.Add(Own(owned, ShowIf("$KMG_TurnUndead_" + route.Key + "_ShowIfSource", sourceFeature)));
            }
            result.ComponentsArray = components.ToArray();
            return result;
        }

        private static void ConfigurePayment(TurnUndeadChannelPayment payment, TurnUndeadChannelRoute channel, string name)
        {
            payment.name = name;
            payment.Route = channel;
            payment.RequiredResource = channel.Payment.RequiredResource;
            payment.Amount = channel.Payment.Amount;
            payment.IsSpendResource = channel.Payment.IsSpendResource;
            payment.CostIsCustom = channel.Payment.CostIsCustom;
            payment.ResourceCostIncreasingFacts = channel.Payment.ResourceCostIncreasingFacts == null ?
                new List<BlueprintUnitFact>() : new List<BlueprintUnitFact>(channel.Payment.ResourceCostIncreasingFacts);
        }

        private const string CotwClassesCalculator = "CallOfTheWild.NewMechanics.ContextCalculateAbilityParamsBasedOnClasses";

        internal static TurnUndeadDcPlan PlanDcCalculator(TurnUndeadSourceContract contract, string key,
            BlueprintAbility harm, BlueprintCharacterClass dcClass, bool allowFallback)
        {
            StatType stockStat = contract.DcStat == TurnUndeadDcStat.Wisdom ? StatType.Wisdom : StatType.Charisma;
            TurnUndeadDcPlan native = StockDcPlan(key, dcClass, stockStat);
            var donors = harm.GetComponents<ContextAbilityParamsCalculator>().ToArray();
            if (donors.Length == 0) return native;

            if (donors.Length == 1 && ProgressionKey(donors[0]) != null)
            {
                BlueprintComponent donor = donors[0];
                string status = donor is ContextCalculateAbilityParamsBasedOnClass ? "installed" : "progression";
                return new TurnUndeadDcPlan(status, () => CopyChannelCalculator(contract, harm, donor, key));
            }

            string drift = donors.Length > 1 ? donors.Length + " DC calculators" :
                "unsupported DC calculator " + donors[0].GetType().FullName;
            if (!allowFallback)
                throw new InvalidOperationException("the installed " + harm.name + " DC calculator drifted: " + drift);
            TurnUndeadDiagnostics.Warning("cotw.dc-progression-unavailable",
                "Turn Undead (" + contract.DisplayName + ") uses its " + contract.DcClassName +
                " level alone: the installed " + harm.name + " channel progression could not be copied (" + drift + ").");
            return new TurnUndeadDcPlan("fallback: " + drift, native.Create);
        }

        private static TurnUndeadDcPlan StockDcPlan(string key, BlueprintCharacterClass dcClass, StatType stat)
        {
            return new TurnUndeadDcPlan("native", () =>
            {
                var parameters = ScriptableObject.CreateInstance<ContextCalculateAbilityParamsBasedOnClass>();
                parameters.name = "$KMG_TurnUndead_" + key + "_Dc";
                parameters.CharacterClass = dcClass;
                parameters.StatType = stat;
                return parameters;
            });
        }

        private static BlueprintComponent CopyChannelCalculator(TurnUndeadSourceContract contract,
            BlueprintAbility harm, BlueprintComponent donor, string key)
        {
            BlueprintComponent copy = UnityEngine.Object.Instantiate(donor);
            try
            {
                copy.name = "$KMG_TurnUndead_" + key + "_Dc";
                if (NeedsEmpyrealWisdom(contract, harm, donor))
                    SetField(copy, "StatType", StatType.Wisdom);
                return copy;
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(copy);
                throw;
            }
        }

        private static bool NeedsEmpyrealWisdom(TurnUndeadSourceContract contract, BlueprintAbility harm,
            BlueprintComponent donor)
        {
            // This installed CotW shape has a separate Empyreal override that names the
            // native channel only. A provider-modified class, archetype or statistic stays intact.
            return contract.Kind == TurnUndeadSourceKind.Empyreal && harm.AssetGuid == contract.NativeHarmGuid &&
                donor.GetType().FullName == CotwClassesCalculator && ProgressionKey(donor) ==
                    "3bdfed13c1b747b38b4193faf0213423,88463e2b13924071a0f89b4b59591f38," +
                    contract.DcClassGuid + "||Charisma";
        }

        /// <summary>
        /// The classes whose levels set a calculator's DC level and its statistic. False for an
        /// unknown calculator or one whose statistic is not fixed (kineticist or property override).
        /// </summary>
        internal static bool ReadCalculator(BlueprintComponent component, out BlueprintCharacterClass[] classes,
            out StatType stat)
        {
            classes = Array.Empty<BlueprintCharacterClass>();
            stat = StatType.Unknown;
            var native = component as ContextCalculateAbilityParamsBasedOnClass;
            if (native != null)
            {
                classes = native.CharacterClass == null ? classes : new[] { native.CharacterClass };
                stat = native.StatType;
                return !native.UseKineticistMainStat && native.CharacterClass != null;
            }
            if (component == null || component.GetType().FullName != CotwClassesCalculator) return false;
            Type type = component.GetType();
            FieldInfo classField = type.GetField("CharacterClasses", PrivateInstance);
            FieldInfo statField = type.GetField("StatType", PrivateInstance);
            FieldInfo kineticist = type.GetField("use_kineticist_main_stat", PrivateInstance);
            FieldInfo property = type.GetField("property", PrivateInstance);
            if (classField == null || statField == null || kineticist == null || property == null) return false;
            classes = (classField.GetValue(component) as BlueprintCharacterClass[]) ?? Array.Empty<BlueprintCharacterClass>();
            stat = (StatType)statField.GetValue(component);
            return !(bool)kineticist.GetValue(component) && property.GetValue(component) == null &&
                classes.Length > 0 && classes.All(value => value != null);
        }

        private static AbilityCasterHasFacts CasterHas(string name, BlueprintUnitFact fact)
        {
            var checker = ScriptableObject.CreateInstance<AbilityCasterHasFacts>();
            checker.name = name;
            checker.Facts = new[] { fact };
            checker.NeedsAll = false;
            return checker;
        }

        private static AbilityShowIfCasterHasFact ShowIf(string name, BlueprintUnitFact fact)
        {
            var show = ScriptableObject.CreateInstance<AbilityShowIfCasterHasFact>();
            show.name = name;
            show.UnitFact = fact;
            return show;
        }

        private static void ValidateNativeFlight(BlueprintBuff nativeFlight)
        {
            if (nativeFlight.Icon == null)
                throw new InvalidOperationException("Native FrightenedUndead has no icon.");
        }

        /// <summary>
        /// The Selective Channel fact the installed native harm channel branches on
        /// (its top-level effect Conditional on ContextConditionCasterHasFact). Turn
        /// mirrors that rule; registration refuses if the donor no longer carries it.
        /// </summary>
        private static BlueprintUnitFact NativeSelectiveChannel(BlueprintAbility harm)
        {
            AbilityEffectRunAction run = (harm.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                .OfType<AbilityEffectRunAction>().SingleOrDefault();
            BlueprintUnitFact[] facts = run == null || run.Actions == null || run.Actions.Actions == null
                ? Array.Empty<BlueprintUnitFact>()
                : run.Actions.Actions.OfType<Conditional>()
                    .Where(c => c.ConditionsChecker != null && c.ConditionsChecker.Conditions != null)
                    .SelectMany(c => c.ConditionsChecker.Conditions.OfType<ContextConditionCasterHasFact>())
                    .Where(c => !c.Not && c.Fact != null).Select(c => c.Fact).Distinct().ToArray();
            if (facts.Length != 1 || facts[0].AssetGuid != TurnUndeadSourceCatalog.SelectiveChannelGuid)
                throw new InvalidOperationException("The installed " + harm.name +
                    " no longer limits itself through Selective Channel " + TurnUndeadSourceCatalog.SelectiveChannelGuid + ".");
            return facts[0];
        }

        /// <summary>Every flight application inside a Turn effect, with the branch structure checked.</summary>
        private static ContextActionApplyBuff[] TurnApplications(AbilityEffectRunAction effect, BlueprintUnitFact selective)
        {
            Conditional top = effect.Actions.Actions.Length == 1 ? effect.Actions.Actions[0] as Conditional : null;
            Conditional enemy = top == null || top.IfTrue.Actions.Length != 1 ? null : top.IfTrue.Actions[0] as Conditional;
            if (top == null || enemy == null || top.ConditionsChecker.Conditions.Length != 1 ||
                !(top.ConditionsChecker.Conditions[0] is ContextConditionCasterHasFact) ||
                ((ContextConditionCasterHasFact)top.ConditionsChecker.Conditions[0]).Fact != selective ||
                top.ConditionsChecker.Conditions[0].Not || enemy.ConditionsChecker.Conditions.Length != 1 ||
                !(enemy.ConditionsChecker.Conditions[0] is ContextConditionIsEnemy) ||
                enemy.ConditionsChecker.Conditions[0].Not || enemy.IfFalse.Actions.Length != 0 ||
                enemy.IfTrue.Actions.Length != 1 || top.IfFalse.Actions.Length != 1)
                return null;
            var result = new List<ContextActionApplyBuff>();
            foreach (GameAction branch in new[] { enemy.IfTrue.Actions[0], top.IfFalse.Actions[0] })
            {
                var save = branch as ContextActionSavingThrow;
                ContextActionConditionalSaved saved = save == null || save.Type != SavingThrowType.Will ||
                    save.Actions.Actions.Length != 1 ? null : save.Actions.Actions[0] as ContextActionConditionalSaved;
                if (saved == null || saved.Succeed.Actions.Length != 0 || saved.Failed.Actions.Length != 1 ||
                    !(saved.Failed.Actions[0] is ContextActionApplyBuff)) return null;
                result.Add((ContextActionApplyBuff)saved.Failed.Actions[0]);
            }
            return result.ToArray();
        }

        private static T FindBlueprint<T>(LibraryScriptableObject library, string guid) where T : BlueprintScriptableObject
        {
            return library.BlueprintsByAssetId.TryGetValue(guid, out BlueprintScriptableObject found) ? found as T : null;
        }

        internal static bool IsRegistered(LibraryScriptableObject library, BlueprintScriptableObject blueprint)
        {
            return blueprint != null && Guid.TryParseExact(blueprint.AssetGuid, "N", out var guid) &&
                guid != Guid.Empty && guid.ToString("N") == blueprint.AssetGuid &&
                library.BlueprintsByAssetId.TryGetValue(blueprint.AssetGuid, out var registered) &&
                ReferenceEquals(registered, blueprint);
        }

        private static bool IsPaladinExtraDonor(BlueprintAbility donor)
        {
            return donor.AssetGuid == TurnUndeadSourceCatalog.PaladinExtraHarmGuid ||
                donor.AssetGuid == TurnUndeadSourceCatalog.PaladinExtraHealGuid;
        }

        private static bool OverridesCost(AbilityResourceLogic logic)
        {
            var method = logic.GetType().GetMethod(nameof(AbilityResourceLogic.CalculateCost), new[] { typeof(AbilityData) });
            return method != null && method.DeclaringType != typeof(AbilityResourceLogic) &&
                method.GetBaseDefinition().DeclaringType == typeof(AbilityResourceLogic);
        }

        private static AbilityResourceLogic ReadPayment(BlueprintAbility ability)
        {
            var logic = ability?.GetComponents<AbilityResourceLogic>().ToArray();
            if (logic?.Length != 1 || logic[0].RequiredResource == null || !logic[0].IsSpendResource)
                return null;
            var payment = logic[0];
            if (OverridesCost(payment)) return payment;
            return (payment.CostIsCustom
                ? ability.GetComponent<IAbilityResourceCostCalculator>() != null
                : payment.Amount > 0) ? payment : null;
        }

        private static bool HasVariableCost(AbilityResourceLogic payment)
        {
            return payment.CostIsCustom || OverridesCost(payment) ||
                payment.ResourceCostIncreasingFacts?.Count > 0;
        }

        private static string DescribePool(BlueprintAbilityResource resource, TurnUndeadSourceContract stock = null)
        {
            // These labels describe installed resource contracts. They play no role in admission.
            switch (resource.AssetGuid)
            {
                case "db35f46a44d346c4a895b8caa0b9a5e2": return "Fervor";
                case "8df1ddcf28974dfba7e5e40ab871b245": return "Warpriest Extra Channel";
                case TurnUndeadSourceCatalog.PaladinExtraResourceGuid: return "Paladin Extra Channel";
                case "f34eacb1fc8a4f1eb8316535b0043b04": return "Antipaladin Extra Channel";
                case "9dedf41d995ff4446a181f143c3db98c": return "Lay on Hands";
                default:
                    if (resource.AssetGuid == stock?.ResourceGuid) return "channel positive energy";
                    string label = Regex.Replace(resource.name ?? "", "([a-z0-9])([A-Z])", "$1 $2").Trim();
                    return (label.Length == 0 ? "channel pool" : label) + " [" + GuidPrefix(resource.AssetGuid) + "]";
            }
        }

        private static bool PaymentTermsDiffer(TurnUndeadChannelRoute left, TurnUndeadChannelRoute right)
        {
            var first = left.Payment;
            var second = right.Payment;
            return first != second && (first.Amount != second.Amount || HasVariableCost(first) || HasVariableCost(second));
        }

        private static bool CostsVary(TurnUndeadChannelRoute route)
        {
            return route.ArchivedAsHarm.Count != 0 || HasVariableCost(route.Payment) ||
                route.AlternateGrants.Any(path => PaymentTermsDiffer(route, path));
        }

        private static string PaymentText(TurnUndeadChannelRoute route, string pool)
        {
            int amount = route.Payment.Amount;
            return CostsVary(route) ? "the required uses of " + pool + " (cost can vary)" :
                amount + (amount == 1 ? " use of " : " uses of ") + pool;
        }

        private static bool ProgressionTermsDiffer(TurnUndeadChannelRoute left, TurnUndeadChannelRoute right)
        {
            var first = SingleCalculator(left.Donor);
            var second = SingleCalculator(right.Donor);
            string firstKey = ProgressionKey(first) ?? StockProgressionKey(left, first);
            string secondKey = ProgressionKey(second) ?? StockProgressionKey(right, second);
            return (left.Donor != right.Donor && (firstKey == null || firstKey != secondKey)) ||
                ReplacementStat(left.Source, left.Donor) != ReplacementStat(right.Source, right.Donor);
        }

        private static string StockProgressionKey(TurnUndeadChannelRoute route, BlueprintComponent calculator)
        {
            return calculator == null && route.StockDcClass != null
                ? route.StockDcClass.AssetGuid + "||" + route.StockDcStat : null;
        }

        private static StatType? ReplacementStat(BlueprintFeature source, BlueprintAbility ability)
        {
            return source?.GetComponents<ReplaceAbilityDC>().LastOrDefault(value => value.Ability == ability)?.Stat;
        }

        private static string SavingDcText(TurnUndeadChannelRoute route, BlueprintComponent parameters)
        {
            return route.ArchivedAsHarm.Count != 0 || route.AlternateGrants.Any(path => ProgressionTermsDiffer(route, path))
                ? "the save DC of your acquired channel (the statistic and progression can depend on how you gained it)"
                : SavingDcText(parameters, route.Source, route.Donor);
        }

        private static string SavingDcText(BlueprintComponent parameters, BlueprintFeature source, BlueprintAbility donor)
        {
            if (!ReadCalculator(parameters, out var progression, out var stat)) return "this channel's save DC";
            stat = ReplacementStat(source, donor) ?? stat;
            return "DC 10 + half your effective channel level (rounded down) + your " + stat +
                " modifier. This progression counts " + string.Join(", ", progression.OrderBy(value => value.AssetGuid,
                    StringComparer.Ordinal).Select(value => string.IsNullOrEmpty(value.Name) ? value.name : value.Name)) + " levels";
        }

        private static void SetPresentation(BlueprintAbility ability, string key, string label, string price,
            string savingDc, Sprite icon, ICollection<Action> undo = null)
        {
            BlueprintUnitFactAccess.Resolve().Configure(ability,
                LocalizationService.Create(key + ".Name", "Turn Undead (" + label + ")", undo),
                CreateDescription(key + ".Description", price, savingDc, undo), icon);
        }

        private static void SetOrdinaryPresentation(BlueprintAbility ability, TurnUndeadRoute route,
            string savingDc, Sprite icon, BlueprintFeature feat)
        {
            var key = "KMG.TurnUndead." + route.Key;
            foreach (string attemptKey in new[] { key, key + ".BasePresentationFallback" })
            {
                var inserted = new List<Action>();
                try
                {
                    SetPresentation(ability, attemptKey, route.DisplayName, route.PoolText, savingDc, icon, inserted);
                    foreach (var undo in inserted) route.UndoText.Add(undo);
                    return;
                }
                catch (Exception exception)
                {
                    RollbackText(inserted);
                    TurnUndeadDiagnostics.Warning("provider.presentation-unavailable", route.Key + ": " + exception.Message);
                }
            }
            var fields = BlueprintUnitFactAccess.Resolve();
            fields.Configure(ability, fields.GetDisplayName(feat), fields.GetDescription(feat), icon);
        }

        private static LocalizedString CreateDescription(string key, string price, string savingDc, ICollection<Action> undo = null)
        {
            return LocalizationService.Create(key,
                "As a standard action, spend " + price +
                " to turn undead within 30 feet for 1 minute. Each affected undead can attempt a Will save against " +
                savingDc + ". Selective Channel limits the burst to enemy undead. Intelligent undead repeat the save each round. Turning has no healing or damage effect.",
                undo);
        }

        private static string DescribeShippedPayment(TurnUndeadSourceContract contract, AbilityResourceLogic payment)
        {
            if (payment == null) return "your channel's required uses";
            string pool = DescribePool(payment.RequiredResource, contract);
            if (HasVariableCost(payment)) return "the required uses of " + pool + " (cost can vary)";
            return payment.Amount + (payment.Amount == 1 ? " use of " : " uses of ") + pool;
        }

        private static void Validate(TurnUndeadBlueprintSet set, Sprite featIcon)
        {
            BlueprintFeature feat = set.Feat;
            if (feat.Ranks != 1 || feat.HideInUI || feat.IsClassFeature ||
                feat.Groups == null || !feat.Groups.SequenceEqual(new[] { FeatureGroup.Feat }) ||
                !ReferenceEquals(feat.Icon, featIcon))
                throw new InvalidOperationException("Turn Undead must remain a visible rank-one general feat with its feat icon.");
            var prerequisite = feat.GetComponent<PrerequisiteTurnUndeadChannel>();
            if (!ReferenceEquals(prerequisite.Routes, set.Routes))
                throw new InvalidOperationException("Turn Undead prerequisite must be exactly one supported positive channel.");
            var grants = feat.GetComponents<TurnUndeadChannelGrant>().ToArray();
            if (!grants.Select(grant => grant.Action).SequenceEqual(set.Routes.Where(route => route.Direct != null)
                .Select(route => route.Direct)))
                throw new InvalidOperationException("Turn Undead must grant each source's direct action only with that source.");
            if (set.Fleeing.ComponentsArray.Length != 1 ||
                !(set.Fleeing.ComponentsArray[0] is TurnUndeadFleeingState) ||
                set.Fleeing.ComponentsArray[0].name != TurnUndeadFleeingState.ComponentName)
                throw new InvalidOperationException("Turn Undead flight must carry only its owned state component.");

        }

        /// <summary>
        /// The complete contract of one constructed Turn ability against its donor harm channel, its pool
        /// and cost, and the shared flight buff. The native and Extra construction boundaries run
        /// this check before registration. Throws naming every broken term.
        /// </summary>
        private static void ValidateAbility(TurnUndeadSourceContract contract, BlueprintAbility ability,
            BlueprintAbility harm, string resourceGuid, int cost, BlueprintBuff fleeing, Sprite actionIcon,
            BlueprintFeature selective = null)
        {
            var broken = new List<string>();
            BlueprintComponent[] components = ability.ComponentsArray ?? Array.Empty<BlueprintComponent>();
            BlueprintComponent[] donorComponents = harm.ComponentsArray ?? Array.Empty<BlueprintComponent>();
            AbilityResourceLogic[] resources = components.OfType<AbilityResourceLogic>().ToArray();
            AbilityResourceLogic resource = resources.Length == 1 ? resources[0] : null;
            BlueprintComponent calculator = SingleCalculator(ability);
            BlueprintComponent donor = SingleCalculator(harm);
            string actual = ProgressionKey(calculator);
            string expected = ProgressionKey(donor);
            if (expected == null)
                expected = contract.DcClassGuid + "||" + contract.DcStat;
            else if (NeedsEmpyrealWisdom(contract, harm, donor))
                expected = expected.Substring(0, expected.LastIndexOf('|') + 1) + StatType.Wisdom;
            bool dcValid = actual != null && actual == expected &&
                (donor == null || ProgressionKey(donor) == null || calculator.GetType() == donor.GetType());
            AbilityEffectRunAction[] effects = components.OfType<AbilityEffectRunAction>().ToArray();
            ContextActionApplyBuff[] applications = null;
            if (effects.Length == 1)
            {
                try { applications = TurnApplications(effects[0], selective ?? NativeSelectiveChannel(harm)); }
                catch (InvalidOperationException) { applications = null; }
            }
            if (ability.Type != AbilityType.Supernatural || ability.ActionType != UnitCommand.CommandType.Standard ||
                ability.IsFullRoundAction || ability.AvailableMetamagic != 0 || ability.Parent != null)
                broken.Add("ability type, action, metamagic or parent");
            if (!ReferenceEquals(ability.Icon, actionIcon)) broken.Add("action icon");
            if (resource == null || resource.RequiredResource == null || resource.RequiredResource.AssetGuid != resourceGuid ||
                resource.Amount != cost || !resource.IsSpendResource)
                broken.Add("pool and cost");
            if (!dcValid) broken.Add("DC calculator");
            if (effects.Length != 1 || effects[0].SavingThrowType != SavingThrowType.Unknown || applications == null ||
                applications.Any(apply => !ReferenceEquals(apply.Buff, fleeing) ||
                    apply.DurationValue.Rate != DurationRate.Minutes ||
                    apply.DurationValue.BonusValue.Value != TurnUndeadRules.DurationMinutes))
                broken.Add("selective save structure and flight application");
            if (components.OfType<ContextRankConfig>().Any()) broken.Add("a copied rank config");
            if (components.OfType<AbilityCasterHasFacts>().Count() != 2) broken.Add("feat and source checks");
            if (components.Intersect(donorComponents).Any()) broken.Add("a component shared with the donor");
            if (components.Any(value => value == null) ||
                components.Select(value => value.name).Distinct().Count() != components.Length)
                broken.Add("distinct component names");
            if (broken.Count != 0)
                throw new InvalidOperationException("Turn Undead (" + contract.DisplayName + ", " + ability.name +
                    ") ability contract is incomplete: " + string.Join(", ", broken.ToArray()) + ".");
        }

        private static void SetField(object instance, string name, object value)
        {
            FieldInfo field = instance.GetType().GetField(name, PrivateInstance);
            if (field == null) throw new MissingFieldException(instance.GetType().FullName, name);
            field.SetValue(instance, value);
        }
    }
}
