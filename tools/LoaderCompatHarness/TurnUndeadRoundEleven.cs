using System;
using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal static partial class TurnChannelFixture
    {
        internal const string SpiritWardenPositive = "d2d8193d87fa4e5a830516d9c009347a";
        internal const string SpiritWardenOriginalWrapper = "68b9675d27a8471a94b7b312024eabef";
        internal const string ApiPairHeal = "581a2559e9b1495db97e9ff0839fb203";
        internal const string ApiPairHarm = "581a2559e9b1495db97e9ff0839fb204";
        internal const string ExtraPairHarm = "c2d7e09fb9484d09932e62b6ed8339d1";
        internal const string ExtraPairWrapper = "8704cf08891447819530919ec97f9187";
        internal const string ExtraReplacementWrapper = "e6e329b0cb5349398dcbaba30bc74499";
        internal const string ExtraSecondHealWrapper = "e6e329b0cb5349398dcbaba30bc74497";
        internal const string ExtraInactiveParent = "e6e329b0cb5349398dcbaba30bc74498";
        internal const string ThirdPermission = "a7e9503d633a4299a55bbc2f7939f00d";
        internal const string HarmRegistryPermission = "a7e9503d633a4299a55bbc2f7939f011";
        internal const string PublicDirectPermission = "a7e9503d633a4299a55bbc2f7939f012";
        internal const string ThirdWrapper = "581a2559e9b1495db97e9ff0839fb205";
        internal const string UnrestrictedDirectGrant = "581a2559e9b1495db97e9ff0839fb206";
        internal const string UnrestrictedWrappedGrant = "581a2559e9b1495db97e9ff0839fb207";
        private const string UnrestrictedSecondWrapper = "581a2559e9b1495db97e9ff0839fb208";
        internal const string UnownedHarmGrant = "581a2559e9b1495db97e9ff0839fb209";
        private static string roundElevenMode;
        internal static BlueprintAbility GhostDeclaredRoot;
        internal static BlueprintFeature GatedVersatileGrant;

        private static void InstallRoundEleven(LibraryScriptableObject __instance)
        {
            switch (roundElevenMode)
            {
                case "provider-v11-rejected-wrapper":
                case "provider-v12-rejected-wrapper":
                case "provider-v13-rejected-wrapper-removed":
                case "provider-v11-copied-root":
                case "provider-v11-duplicate-root":
                case "provider-v12-unrelated-root":
                case "provider-v14-unrelated-root-with-direct":
                case "provider-v15-moved-required-root-with-direct":
                case "provider-v16-moved-invalid-requirement":
                case "provider-v16-moved-required-independent-direct":
                case "provider-v17-moved-wrapper-public-direct":
                case "provider-v17-moved-wrapper-rejected-public-direct":
                case "provider-v18-removed-named-direct-public-wrapper":
                case "provider-v18-named-direct-wrapper-replacement":
                case "provider-v19-moved-named-wrapper-keeps-public-parent":
                case "provider-v20-reparented-wrapper":
                case "provider-v20-reparented-wrapper-with-direct":
                case "provider-v21-wrapper-also-declared-by-unowned-feature":
                case "provider-v25-unlisted-base-required-secondary-wrappers":
                case "provider-v25-unlisted-base-donor-named-secondary-wrappers":
                case "provider-v26-unlisted-with-unowned-wrapper-declaration":
                case "provider-v27-unlisted-unowned-original-parent":
                case "provider-v26-unlisted-public-base-wrapper":
                case "provider-v24-spirit-warden-reparented-wrapper":
                case "provider-v23-reparented-wrapper-before-public-with-direct":
                case "provider-v22-wrapper-on-unowned-paired-feature":
                case "provider-v12-unrestricted-grants":
                case "provider-v12-versatile":
                    InstallDeclarationControl(__instance);
                    break;
                case "provider-v11-unlisted-no-harm-read":
                case "provider-v11-unlisted-final-wrapper-read":
                case "provider-v11-unlisted-api-write":
                case "provider-v11-unlisted-api-read":
                case "provider-v12-unlisted-dormant-third-read":
                case "provider-v12-unlisted-api-read":
                case "provider-v12-unlisted-harm-gate-read":
                case "provider-v13-unlisted-api-harm-gate-read":
                case "provider-v14-unlisted-dormant-third-harm-gate-read":
                case "provider-v15-unlisted-third-other-feature-harm-gate-read":
                case "provider-v15-unlisted-harm-requirement-read":
                case "provider-v16-unlisted-harm-requirement-with-third-read":
                case "provider-v16-unlisted-moved-harm-with-third-read":
                case "provider-v16-unlisted-no-harm-with-third-read":
                case "provider-v16-unlisted-rejected-harm-requirement-read":
                case "provider-v17-unlisted-registry-gated-third-read":
                case "provider-v17-unlisted-rejected-third-registry-read":
                case "provider-v17-unlisted-native-gated-harm-read":
                case "provider-v18-unlisted-wrapped-third-registry-gate-read":
                case "provider-v18-unlisted-rejected-wrapped-third-read":
                case "provider-v18-unlisted-wrapped-third-and-native-harm-gates-read":
                case "provider-v18-unlisted-donor-named-harm-removed-read":
                case "provider-v18-unlisted-donor-named-harm-native-gate-read":
                case "provider-v19-unlisted-learned-third-wrapper-native-gate-read":
                case "provider-v19-unlisted-shared-wrapper-third-registry-gate-read":
                case "provider-v19-unlisted-shared-direct-after-divergent-gates-read":
                case "provider-v19-unlisted-donor-named-heal-surviving-wrapper-read":
                case "provider-v20-unlisted-registry-harm-native-wrapper-third-read":
                case "provider-v20-unlisted-reciprocal-shared-direct-read":
                case "provider-v20-unlisted-registry-harm-removed-read":
                case "provider-v21-unlisted-co-granted-native-wrapper-third-read":
                case "provider-v21-unlisted-native-hard-gate-shared-direct-read":
                case "provider-v21-unlisted-rejected-harm-native-wrapper-read":
                case "provider-v21-unlisted-api-secondary-direct-heal-read":
                case "provider-v22-unlisted-co-granted-registry-harm-and-third-read":
                case "provider-v22-unlisted-native-caster-only-shared-direct-read":
                case "provider-v22-unlisted-two-rejected-harm-rows-read":
                case "provider-v23-unlisted-co-granted-native-donor-gate-read":
                case "provider-v23-unlisted-rejected-harm-valid-third-read":
                case "provider-v23-unlisted-api-secondary-wrapped-heal-read":
                case "provider-v22-unlisted-sole-pair-permissions-differ-read":
                case "provider-v22-unlisted-api-secondary-direct-heal-prepare":
                case "provider-v22-unlisted-api-secondary-direct-heal-acquire":
                case "provider-v22-unlisted-api-secondary-direct-heal-read":
                case "provider-v23-unlisted-api-secondary-direct-heal-rejected-read":
                case "provider-v24-unlisted-third-pin-write":
                case "provider-v24-unlisted-direct-only-write":
                case "provider-v24-unlisted-third-pin-read":
                case "provider-v24-unlisted-direct-only-dormant-read":
                case "provider-v24-unlisted-rejected-harm-donor-named-heal-read":
                case "provider-v24-unlisted-rejected-harm-shared-direct-read":
                case "provider-v24-unlisted-moved-public-harm-with-third-read":
                case "provider-v25-unlisted-shared-wrapper-verified-pair-read":
                case "provider-v25-unlisted-co-granted-wrapper-verified-pair-read":
                case "provider-v25-unlisted-ambiguous-independent-read":
                case "provider-v26-unlisted-broken-harm-payment-read":
                case "provider-v26-unlisted-retired-third-public-read":
                case "provider-v26-unlisted-archive-rewrite":
                case "provider-v26-unlisted-rewritten-read":
                case "provider-v25-unlisted-retired-slot-spare-root-read":
                case "provider-v25-unlisted-direct-only-verified-pair-read":
                case "provider-v27-unlisted-spare-heal-root":
                case "provider-v27-unlisted-rejected-spender":
                case "provider-v27-unlisted-retired-both-public":
                case "provider-v27-unlisted-fresh-independent-write":
                case "provider-v27-unlisted-fresh-independent-read":
                case "provider-v27-unlisted-original-only-pair":
                case "provider-v27-unlisted-pair-with-unowned-public":
                case "provider-v28-unlisted-third-pin-ambiguous-read":
                case "provider-v28-unlisted-third-pin-permissions-write":
                case "provider-v29-write-v1-candidates":
                case "provider-v29-upgrade-v1-candidates":
                case "provider-v28-unlisted-third-pin-swapped-read":
                    InstallRoundElevenPair(__instance);
                    break;
                case "provider-v11-extra-write":
                case "provider-v11-extra-read":
                case "provider-v12-extra-read":
                case "provider-v13-extra-read":
                case "provider-v14-extra-replacement-write":
                case "provider-v14-extra-replacement-read":
                case "provider-v15-extra-unparented-replacement-write":
                case "provider-v15-extra-unparented-replacement-read":
                case "provider-v16-extra-second-heal-wrapper-read":
                    InstallExtraPair(__instance);
                    break;
            }
        }

        private static void InstallDeclarationControl(LibraryScriptableObject library)
        {
            if (library.BlueprintsByAssetId.ContainsKey(ScopedWrapper)) return;
            var template = (BlueprintFeature)library.BlueprintsByAssetId[ClericSource];
            bool spiritWarden = roundElevenMode == "provider-v24-spirit-warden-reparented-wrapper";
            bool unlisted = IsUnlistedSecondaryWrapperControl(roundElevenMode);
            if (unlisted) InstallUnlistedPair(library);
            var heal = (BlueprintAbility)library.BlueprintsByAssetId[unlisted ? UnlistedPairHeal :
                spiritWarden ? SpiritWardenPositive : OracleHeal];
            var nativeParent = spiritWarden ? (BlueprintAbility)library.BlueprintsByAssetId[SpiritWardenOriginalWrapper] : heal.Parent;
            var wrapper = CloneWrapper(library, nativeParent, heal, ScopedWrapper);
            var permission = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ReviewPermission);
            var original = FindCotwEntry(CotwRegistry(), heal, spiritWarden ? "PositiveHarm" : "PositiveHeal");
            var pool = heal.GetComponent<AbilityResourceLogic>().RequiredResource;
            if (unlisted)
            {
                var baseRequirement = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ThirdPermission);
                EntryField(original, "required_facts").SetValue(original, new BlueprintUnitFact[] { baseRequirement });
                if (roundElevenMode == "provider-v25-unlisted-base-donor-named-secondary-wrappers")
                    EntryField(original, "base_ability").SetValue(original, heal);
                if (roundElevenMode == "provider-v26-unlisted-public-base-wrapper")
                {
                    CotwRegistry().Remove(original);
                    RegisterProviderWithRequirements((BlueprintFeature)library.BlueprintsByAssetId[UnlistedPairSource],
                        heal, baseRequirement);
                }
            }
            if (roundElevenMode == "provider-v12-unrestricted-grants")
            {
                var second = CloneWrapper(library, heal.Parent, heal, UnrestrictedSecondWrapper);
                var direct = AddGrant(library, UnrestrictedDirectGrant, template, heal, wrapper);
                var wrapped = AddGrant(library, UnrestrictedWrappedGrant, template, heal, second);
                AppendRegistryEntry(original, heal, heal, direct);
                AppendRegistryEntry(original, heal, second, wrapped);
                GrantFixturePool(direct, pool);
                GrantFixturePool(wrapped, pool);
                return;
            }
            if (roundElevenMode == "provider-v12-versatile")
            {
                var engine = AppDomain.CurrentDomain.GetAssemblies().Single(value => value.GetName().Name == "CallOfTheWild")
                    .GetType("CallOfTheWild.ChannelEnergyEngine", true);
                GatedVersatileGrant = (BlueprintFeature)AccessTools.Field(engine, "versatile_channeler_positive").GetValue(null);
                var grant = ScriptableObject.CreateInstance<AddFacts>();
                grant.name = "$FixtureVersatileDirectGrant";
                grant.Facts = new BlueprintUnitFact[] { heal };
                GatedVersatileGrant.ComponentsArray = GatedVersatileGrant.ComponentsArray
                    .Where(value => !(value is AddFacts) && !(value is AddAbilityResources))
                    .Concat(new BlueprintComponent[] { grant }).ToArray();
                GrantFixturePool(GatedVersatileGrant, pool);
                RegisterProviderWithRequirements(GatedVersatileGrant, heal, permission);
                return;
            }
            if (roundElevenMode.Contains("-rejected-wrapper"))
            {
                var grant = roundElevenMode == "provider-v13-rejected-wrapper-removed"
                    ? AddGrant(library, TwoWrappersGrant, template, heal)
                    : AddGrant(library, TwoWrappersGrant, template, heal, wrapper);
                GhostRequirement = UnityEngine.Object.Instantiate(permission);
                AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(GhostRequirement, permission.AssetGuid);
                if (roundElevenMode == "provider-v11-rejected-wrapper")
                    AppendRegistryEntry(original, heal, heal, grant);
                AppendRegistryEntry(original, heal, wrapper, grant, GhostRequirement);
                GrantFixturePool(grant, heal.GetComponent<AbilityResourceLogic>().RequiredResource);
                return;
            }

            bool unownedPaired = roundElevenMode == "provider-v22-wrapper-on-unowned-paired-feature";
            bool unownedDeclaration = unownedPaired || roundElevenMode == "provider-v21-wrapper-also-declared-by-unowned-feature" ||
                roundElevenMode == "provider-v26-unlisted-with-unowned-wrapper-declaration" ||
                roundElevenMode == "provider-v27-unlisted-unowned-original-parent";
            if (unlisted || spiritWarden || unownedDeclaration || roundElevenMode == "provider-v19-moved-named-wrapper-keeps-public-parent" ||
                roundElevenMode.StartsWith("provider-v20-reparented-wrapper", StringComparison.Ordinal) ||
                roundElevenMode == "provider-v23-reparented-wrapper-before-public-with-direct")
            {
                var originalParent = nativeParent;
                var replacement = CloneWrapper(library, originalParent, heal, ReplacementWrapper);
                var roots = roundElevenMode.EndsWith("-with-direct", StringComparison.Ordinal)
                    ? new[] { originalParent, replacement, heal } : new[] { originalParent, replacement };
                var source = AddGrant(library, TwoWrappersGrant, template, roots);
                AppendRegistryEntry(original, heal, wrapper, source, permission);
                var publicFact = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), PublicDirectPermission);
                if (unlisted && roundElevenMode != "provider-v27-unlisted-unowned-original-parent" ||
                    spiritWarden || roundElevenMode == "provider-v23-reparented-wrapper-before-public-with-direct")
                    heal.Parent = replacement;
                RegisterProviderWithRequirements(source, heal, publicFact);
                GrantFixturePool(source, pool);
                if (unownedDeclaration)
                {
                    var harm = (BlueprintAbility)library.BlueprintsByAssetId["0013d37dd8b247b496cfe4c5853e4cf6"];
                    var rootsOnUnowned = unownedPaired ? new[] { replacement, harm.Parent } : new[] { replacement };
                    var unowned = AddGrant(library, UnownedHarmGrant, template, rootsOnUnowned);
                    var alternatePermission = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(),
                        unlisted ? AnyFactB : ThirdPermission);
                    AppendRegistryEntry(original, heal, replacement, unowned, alternatePermission);
                    if (unownedPaired)
                        AppendRegistryEntry(FindCotwEntry(CotwRegistry(), harm, "PositiveHarm"), harm,
                            harm.Parent, unowned, alternatePermission);
                    GrantFixturePool(unowned, pool);
                }
                if (roundElevenMode.StartsWith("provider-v20-", StringComparison.Ordinal)) heal.Parent = replacement;
                return;
            }

            bool publicWrapper = roundElevenMode == "provider-v18-removed-named-direct-public-wrapper";
            if (publicWrapper || roundElevenMode == "provider-v18-named-direct-wrapper-replacement")
            {
                var source = AddGrant(library, ReplacementOnlySource, template, wrapper);
                AppendRegistryEntry(original, heal, heal, source, permission);
                if (publicWrapper)
                {
                    var publicFact = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), PublicDirectPermission);
                    RegisterProviderWithRequirements(source, heal, publicFact);
                }
                GrantFixturePool(source, pool);
                return;
            }

            bool invalidMovedRequirement = roundElevenMode == "provider-v16-moved-invalid-requirement";
            bool rejectedPublic = roundElevenMode == "provider-v17-moved-wrapper-rejected-public-direct";
            bool publicDirect = rejectedPublic || roundElevenMode == "provider-v17-moved-wrapper-public-direct";
            bool movedRequired = invalidMovedRequirement || roundElevenMode == "provider-v15-moved-required-root-with-direct" ||
                roundElevenMode == "provider-v16-moved-required-independent-direct" || publicDirect;
            bool addDirect = roundElevenMode == "provider-v14-unrelated-root-with-direct" || movedRequired;
            var owner = AddGrant(library, ReplacementOnlySource, template, addDirect ? new[] { wrapper, heal } : new[] { wrapper });
            BlueprintUnitFact required = permission;
            if (invalidMovedRequirement)
            {
                GhostRequirement = UnityEngine.Object.Instantiate(permission);
                AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(GhostRequirement, permission.AssetGuid);
                required = GhostRequirement;
            }
            AppendRegistryEntry(original, heal, heal.Parent, owner,
                movedRequired ? new[] { required } : Array.Empty<BlueprintUnitFact>());
            if (publicDirect)
            {
                var directPermission = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), PublicDirectPermission);
                if (rejectedPublic)
                {
                    GhostRequirement = UnityEngine.Object.Instantiate(directPermission);
                    AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(GhostRequirement, directPermission.AssetGuid);
                    directPermission = GhostRequirement;
                }
                RegisterProviderWithRequirements(owner, heal, directPermission);
            }
            if (roundElevenMode == "provider-v11-copied-root")
            {
                GhostDeclaredRoot = UnityEngine.Object.Instantiate(wrapper);
                AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(GhostDeclaredRoot, wrapper.AssetGuid);
                AppendRegistryEntry(original, heal, GhostDeclaredRoot, owner, permission);
            }
            else if (roundElevenMode == "provider-v12-unrelated-root" || addDirect)
                AppendRegistryEntry(original, heal, (BlueprintAbility)library.BlueprintsByAssetId[PaladinDonor], owner, permission);
            else
                AppendRegistryEntry(original, heal, heal.Parent, owner);
            GrantFixturePool(owner, pool);
        }

        internal static bool IsUnlistedSecondaryWrapperControl(string selection) =>
            selection == "provider-v25-unlisted-base-required-secondary-wrappers" ||
            selection == "provider-v25-unlisted-base-donor-named-secondary-wrappers" ||
            selection == "provider-v26-unlisted-with-unowned-wrapper-declaration" ||
            selection == "provider-v26-unlisted-public-base-wrapper" ||
            selection == "provider-v27-unlisted-unowned-original-parent";

        internal static string UnlistedLayout(string selection)
        {
            switch (selection)
            {
                case "provider-v25-unlisted-shared-wrapper-verified-pair-read":
                case "provider-v25-unlisted-ambiguous-independent-read":
                case "provider-v26-unlisted-broken-harm-payment-read":
                case "provider-v27-unlisted-spare-heal-root":
                case "provider-v27-unlisted-rejected-spender":
                case "provider-v26-unlisted-archive-rewrite":
                case "provider-v26-unlisted-rewritten-read":
                    return "provider-v19-unlisted-shared-wrapper-third-registry-gate-read";
                case "provider-v25-unlisted-co-granted-wrapper-verified-pair-read":
                case "provider-v27-unlisted-fresh-independent-write":
                case "provider-v27-unlisted-fresh-independent-read":
                    return "provider-v21-unlisted-co-granted-native-wrapper-third-read";
                case "provider-v25-unlisted-retired-slot-spare-root-read":
                case "provider-v26-unlisted-retired-third-public-read":
                case "provider-v27-unlisted-retired-both-public":
                case "provider-v28-unlisted-third-pin-ambiguous-read":
                case "provider-v28-unlisted-third-pin-permissions-write":
                case "provider-v29-write-v1-candidates":
                case "provider-v29-upgrade-v1-candidates":
                case "provider-v28-unlisted-third-pin-swapped-read":
                    return "provider-v24-unlisted-third-pin-read";
                case "provider-v25-unlisted-direct-only-verified-pair-read":
                    return "provider-v24-unlisted-direct-only-dormant-read";
                default:
                    return selection;
            }
        }

        private static void RegisterFixtureCounterparts(BlueprintAbility harm, BlueprintAbility heal)
        {
            var providerApi = ProductProbes.Entry().Assembly.GetType(
                "KingmakerGunslinger.TurnUndead.TurnUndeadChannelProviders", true);
            var declare = providerApi.GetMethod("RegisterCounterparts", System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.Public);
            if (declare == null) throw new InvalidOperationException("The provider counterpart contract is unavailable.");
            declare.Invoke(null, new object[] { harm, heal });
        }

        private static void InstallRoundElevenPair(LibraryScriptableObject library)
        {
            if (library.BlueprintsByAssetId.ContainsKey(UnlistedPairSource)) return;
            string selected = roundElevenMode;
            string layout = UnlistedLayout(selected);
            bool api = layout.Contains("-api-");
            InstallUnlistedPair(library, healFirst: api);
            var source = (BlueprintFeature)library.BlueprintsByAssetId[UnlistedPairSource];
            var harm = (BlueprintAbility)library.BlueprintsByAssetId[api ? ApiPairHarm : UnlistedPairHarm];
            var heal = (BlueprintAbility)library.BlueprintsByAssetId[api ? ApiPairHeal : UnlistedPairHeal];
            if (selected == "provider-v25-unlisted-shared-wrapper-verified-pair-read" ||
                selected == "provider-v25-unlisted-co-granted-wrapper-verified-pair-read" ||
                selected == "provider-v25-unlisted-retired-slot-spare-root-read" ||
                selected == "provider-v25-unlisted-direct-only-verified-pair-read" ||
                selected == "provider-v26-unlisted-broken-harm-payment-read" ||
                selected == "provider-v26-unlisted-retired-third-public-read" ||
                selected == "provider-v27-unlisted-rejected-spender" ||
                selected == "provider-v27-unlisted-retired-both-public")
                RegisterFixtureCounterparts(harm, heal);
            if (selected == "provider-v25-unlisted-retired-slot-spare-root-read" ||
                selected == "provider-v26-unlisted-retired-third-public-read" ||
                selected == "provider-v27-unlisted-spare-heal-root" ||
                selected == "provider-v27-unlisted-retired-both-public")
            {
                var old = CloneWrapper(library, heal.Parent, heal, ScopedWrapper);
                var row = FindCotwEntry(CotwRegistry(), heal, "PositiveHeal");
                EntryField(row, "base_ability").SetValue(row, old);
            }
            if (selected == "provider-v27-unlisted-original-only-pair" || selected == "provider-v27-unlisted-pair-with-unowned-public")
            {
                var unownedSecondary = AddGrant(library, UnownedHarmGrant, source, heal.Parent);
                GrantFixturePool(unownedSecondary, heal.GetComponent<AbilityResourceLogic>().RequiredResource);
                AddIndependentRegistryDonor(library, UnlistedPairHarm, UnownedHarmGrant, UnlistedIndependent,
                    ThirdPermission, wrapped: true, wrapperPermission: true);
                var third = (BlueprintAbility)library.BlueprintsByAssetId[UnlistedIndependent];
                var row = FindCotwEntry(CotwRegistry(), third, "PositiveHarm");
                EntryField(row, "parent_feature").SetValue(row, unownedSecondary);
                var harmRequirement = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), HarmRegistryPermission);
                AddChannelVisibilityRequirement(harm.Parent, harmRequirement);
                if (selected == "provider-v27-unlisted-pair-with-unowned-public")
                {
                    var secondaryRequirement = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ReviewPermission);
                    RegisterProviderWithRequirements(unownedSecondary, heal, secondaryRequirement);
                }
                return;
            }
            if (layout == "provider-v23-unlisted-api-secondary-wrapped-heal-read")
            {
                RemoveGrant(source, heal, heal.Parent);
                var replacement = CloneWrapper(library, heal.Parent, heal, ThirdWrapper);
                var secondaryHeal = AddGrant(library, MovedUnlistedHarmSource, source, replacement);
                GrantFixturePool(secondaryHeal, heal.GetComponent<AbilityResourceLogic>().RequiredResource);
                var healPermission = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ReviewPermission);
                RegisterProviderWithRequirements(secondaryHeal, heal, healPermission);
                return;
            }
            bool rejectedSecondary = layout == "provider-v23-unlisted-api-secondary-direct-heal-rejected-read";
            bool activeSecondary = rejectedSecondary ||
                layout.StartsWith("provider-v22-unlisted-api-secondary-direct-heal-", StringComparison.Ordinal);
            if (activeSecondary || layout == "provider-v21-unlisted-api-secondary-direct-heal-read")
            {
                RemoveGrant(source, heal, heal.Parent);
                // Match the archived secondary feature's component layout. AddGrant's
                // normal paid-ability shortcut would introduce a second resource component.
                var secondaryHeal = AddGrant(library, MovedUnlistedHarmSource, source);
                secondaryHeal.GetComponent<AddFacts>().Facts = new BlueprintUnitFact[] { heal };
                heal.Parent = null;
                // The original feature still owns the archived pool. The normal
                // secondary acquisition changes only the capability in this fixture.
                if (!activeSecondary) GrantFixturePool(secondaryHeal, heal.GetComponent<AbilityResourceLogic>().RequiredResource);
                var healPermission = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ReviewPermission);
                if (rejectedSecondary)
                {
                    GhostRequirement = UnityEngine.Object.Instantiate(healPermission);
                    AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(GhostRequirement, healPermission.AssetGuid);
                    healPermission = GhostRequirement;
                }
                RegisterProviderWithRequirements(secondaryHeal, heal, healPermission);
                return;
            }
            bool casterOnlyGate = layout == "provider-v22-unlisted-native-caster-only-shared-direct-read";
            bool nativeHardGate = casterOnlyGate || layout == "provider-v21-unlisted-native-hard-gate-shared-direct-read";
            bool donorGatedThird = layout == "provider-v23-unlisted-co-granted-native-donor-gate-read" ||
                layout == "provider-v24-unlisted-third-pin-read";
            bool coGrantedRegistryHarm = donorGatedThird ||
                layout == "provider-v22-unlisted-co-granted-registry-harm-and-third-read";
            bool coGrantedThird = coGrantedRegistryHarm || layout == "provider-v21-unlisted-co-granted-native-wrapper-third-read";
            bool mixedThird = layout == "provider-v18-unlisted-wrapped-third-and-native-harm-gates-read" ||
                layout == "provider-v19-unlisted-shared-direct-after-divergent-gates-read" || nativeHardGate;
            bool registryHarmWithWrapperThird = coGrantedRegistryHarm ||
                layout == "provider-v20-unlisted-registry-harm-native-wrapper-third-read";
            bool reciprocal = layout == "provider-v20-unlisted-reciprocal-shared-direct-read";
            bool removeRegistryHarm = layout == "provider-v20-unlisted-registry-harm-removed-read";
            bool nativeWrapperThird = registryHarmWithWrapperThird || coGrantedThird ||
                layout == "provider-v19-unlisted-learned-third-wrapper-native-gate-read";
            bool sharedWrapperThird = layout == "provider-v19-unlisted-shared-wrapper-third-registry-gate-read" ||
                layout == "provider-v24-unlisted-third-pin-write";
            if (layout == "provider-v19-unlisted-donor-named-heal-surviving-wrapper-read" ||
                layout == "provider-v24-unlisted-rejected-harm-donor-named-heal-read")
            {
                var declaration = FindCotwEntry(CotwRegistry(), heal, "PositiveHeal");
                EntryField(declaration, "base_ability").SetValue(declaration, heal);
            }
            bool twoRejected = layout == "provider-v22-unlisted-two-rejected-harm-rows-read";
            bool separateValidThird = layout == "provider-v23-unlisted-rejected-harm-valid-third-read" ||
                layout == "provider-v24-unlisted-rejected-harm-donor-named-heal-read" ||
                layout == "provider-v24-unlisted-rejected-harm-shared-direct-read";
            bool publiclyMoved = layout == "provider-v24-unlisted-moved-public-harm-with-third-read";
            bool wrappedThird = separateValidThird || mixedThird || nativeWrapperThird || sharedWrapperThird || twoRejected ||
                layout == "provider-v18-unlisted-wrapped-third-registry-gate-read" ||
                layout == "provider-v18-unlisted-rejected-wrapped-third-read";
            bool rejectedThird = twoRejected || layout == "provider-v17-unlisted-rejected-third-registry-read" ||
                layout == "provider-v18-unlisted-rejected-wrapped-third-read";
            bool thirdRegistryGate = wrappedThird && !nativeWrapperThird || rejectedThird ||
                layout == "provider-v17-unlisted-registry-gated-third-read";
            bool grantedThird = reciprocal || removeRegistryHarm ||
                layout == "provider-v16-unlisted-harm-requirement-with-third-read" ||
                publiclyMoved || layout == "provider-v16-unlisted-moved-harm-with-third-read" ||
                layout == "provider-v16-unlisted-no-harm-with-third-read" || wrappedThird || thirdRegistryGate;
            if (grantedThird)
                AddIndependentRegistryDonor(library, UnlistedPairHarm, UnlistedPairSource, UnlistedIndependent,
                    ThirdPermission, registryPermission: thirdRegistryGate && !separateValidThird,
                    rejectedRegistryPermission: rejectedThird, wrapped: wrappedThird,
                    wrapperPermission: nativeWrapperThird && !donorGatedThird,
                    sharedWrapper: sharedWrapperThird ? heal.Parent : null, coGranted: coGrantedThird,
                    unrestricted: separateValidThird, visibilityOnDonor: donorGatedThird);

            if (selected == "provider-v26-unlisted-broken-harm-payment-read")
                harm.ComponentsArray = harm.ComponentsArray.Where(component => !(component is AbilityResourceLogic)).ToArray();
            if (selected == "provider-v27-unlisted-rejected-spender")
            {
                // The independent third was cloned from harm and shares its component
                // instances. Change only the original harm's own copy.
                var shared = harm.GetComponent<AbilityResourceLogic>();
                var payment = UnityEngine.Object.Instantiate(shared);
                payment.name = shared.name;
                payment.IsSpendResource = false;
                payment.RequiredResource = ((BlueprintAbility)library.BlueprintsByAssetId[ClericHarm])
                    .GetComponent<AbilityResourceLogic>().RequiredResource;
                harm.ComponentsArray = harm.ComponentsArray.Select(value => value == shared ? payment : value).ToArray();
            }
            if (selected == "provider-v26-unlisted-retired-third-public-read" ||
                selected == "provider-v27-unlisted-retired-both-public")
            {
                var third = (BlueprintAbility)library.BlueprintsByAssetId[UnlistedIndependent];
                var registry = CotwRegistry();
                registry.Remove(FindCotwEntry(registry, third, "PositiveHarm"));
                RegisterProvider(source, third);
                if (selected == "provider-v27-unlisted-retired-both-public")
                {
                    registry.Remove(FindCotwEntry(registry, heal, "PositiveHeal"));
                    RegisterProvider(source, heal);
                }
            }

            if (mixedThird)
            {
                var fact = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), HarmRegistryPermission);
                if (!casterOnlyGate) AddChannelVisibilityRequirement(harm, fact);
                if (nativeHardGate)
                {
                    var checker = ScriptableObject.CreateInstance<AbilityCasterHasFacts>();
                    checker.name = "$FixtureNativeCasterGate";
                    checker.Facts = new BlueprintUnitFact[] { fact };
                    harm.ComponentsArray = harm.ComponentsArray.Concat(new BlueprintComponent[] { checker }).ToArray();
                }
                return;
            }
            bool donorNamedGate = layout == "provider-v18-unlisted-donor-named-harm-native-gate-read";
            if (donorNamedGate || layout == "provider-v18-unlisted-donor-named-harm-removed-read")
            {
                var declaration = FindCotwEntry(CotwRegistry(), harm, "PositiveHarm");
                EntryField(declaration, "base_ability").SetValue(declaration, harm);
            }
            if (donorNamedGate || layout == "provider-v17-unlisted-native-gated-harm-read")
            {
                var permission = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ThirdPermission);
                AddChannelVisibilityRequirement(harm, permission);
                return;
            }
            bool invalidHarmWithNativeWrapper = twoRejected || separateValidThird || layout == "provider-v21-unlisted-rejected-harm-native-wrapper-read";
            bool solePairGates = layout == "provider-v22-unlisted-sole-pair-permissions-differ-read";
            bool invalidHarmRequirement = invalidHarmWithNativeWrapper ||
                layout == "provider-v16-unlisted-rejected-harm-requirement-read";
            if (registryHarmWithWrapperThird || reciprocal || removeRegistryHarm || invalidHarmRequirement || solePairGates ||
                layout == "provider-v15-unlisted-harm-requirement-read" ||
                layout == "provider-v16-unlisted-harm-requirement-with-third-read")
            {
                var required = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(),
                    grantedThird || solePairGates ? HarmRegistryPermission : ThirdPermission);
                if (invalidHarmWithNativeWrapper || solePairGates) AddChannelVisibilityRequirement(harm.Parent, required);
                if (invalidHarmRequirement)
                {
                    GhostRequirement = UnityEngine.Object.Instantiate(required);
                    AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(GhostRequirement, required.AssetGuid);
                    required = GhostRequirement;
                }
                var entry = FindCotwEntry(CotwRegistry(), harm, "PositiveHarm");
                EntryField(entry, "required_facts").SetValue(entry, new BlueprintUnitFact[] { required });
                if (selected == "provider-v29-upgrade-v1-candidates")
                {
                    var originalWrapper = harm.Parent;
                    var replacement = CloneWrapper(library, originalWrapper, harm, ReplacementWrapper);
                    foreach (var grant in source.GetComponents<AddFacts>().Where(value => value.Facts.Contains(originalWrapper)))
                        grant.Facts = grant.Facts.Select(value => value == originalWrapper ? replacement : value).ToArray();
                    harm.Parent = replacement;
                    EntryField(entry, "base_ability").SetValue(entry, replacement);
                }
                if (removeRegistryHarm) RemoveGrant(source, harm, harm.Parent);
                return;
            }
            bool separateGrant = layout == "provider-v15-unlisted-third-other-feature-harm-gate-read";
            bool noArchivedHealPin = layout == "provider-v24-unlisted-direct-only-dormant-read";
            bool combined = separateGrant || noArchivedHealPin || layout == "provider-v14-unlisted-dormant-third-harm-gate-read";
            if (noArchivedHealPin || layout.EndsWith("-harm-gate-read", StringComparison.Ordinal))
            {
                var permission = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ThirdPermission);
                AddChannelVisibilityRequirement(harm.Parent, permission);
                if (api)
                {
                    // Keep the writer's secondary feature and both original AddFacts roots.
                    var original = AddGrant(library, MovedUnlistedHarmSource, source);
                    GrantFixturePool(original, harm.GetComponent<AbilityResourceLogic>().RequiredResource);
                    Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ReviewPermission);
                }
                if (!combined) return;
            }
            if (layout == "provider-v12-unlisted-dormant-third-read" || combined)
            {
                var third = Add(library, UnityEngine.Object.Instantiate(harm), UnlistedIndependent);
                third.Parent = CloneWrapper(library, harm.Parent, third, ThirdWrapper);
                AppendRegistryEntry(FindCotwEntry(CotwRegistry(), harm, "PositiveHarm"), third, third.Parent, source);
                if (separateGrant)
                {
                    var required = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ReviewPermission);
                    var alternate = AddGrant(library, UnownedHarmGrant, source, third.Parent);
                    GrantFixturePool(alternate, third.GetComponent<AbilityResourceLogic>().RequiredResource);
                    RegisterProviderWithRequirements(alternate, third, required);
                }
                return;
            }
            if (layout == "provider-v11-unlisted-final-wrapper-read")
            {
                var third = Add(library, UnityEngine.Object.Instantiate(harm), UnlistedIndependent);
                var wrapper = CloneWrapper(library, harm.Parent, third, ThirdWrapper);
                var permission = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ThirdPermission);
                AddChannelVisibilityRequirement(wrapper, permission);
                third.Parent = wrapper;
                var grant = ScriptableObject.CreateInstance<AddFacts>();
                grant.name = "$FixtureFinalWrapperGrant";
                grant.Facts = new BlueprintUnitFact[] { wrapper };
                source.ComponentsArray = source.ComponentsArray.Concat(new BlueprintComponent[] { grant }).ToArray();
                AppendRegistryEntry(FindCotwEntry(CotwRegistry(), harm, "PositiveHarm"), third, third, source);
                return;
            }

            if (layout == "provider-v24-unlisted-third-pin-write" ||
                !layout.EndsWith("-write", StringComparison.Ordinal))
                RemoveGrant(source, harm, harm.Parent);
            if (publiclyMoved || layout == "provider-v16-unlisted-moved-harm-with-third-read")
            {
                var moved = AddGrant(library, MovedUnlistedHarmSource, source, harm.Parent);
                if (publiclyMoved) RegisterProvider(moved, harm);
                else GrantFixturePool(moved, harm.GetComponent<AbilityResourceLogic>().RequiredResource);
            }
            if (!api) return;
            bool writing = layout.EndsWith("-write", StringComparison.Ordinal);
            var secondary = AddGrant(library, MovedUnlistedHarmSource, source,
                writing ? Array.Empty<BlueprintAbility>() : new[] { harm.Parent });
            GrantFixturePool(secondary, harm.GetComponent<AbilityResourceLogic>().RequiredResource);
            var requirement = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ReviewPermission);
            if (!writing) RegisterProviderWithRequirements(secondary, harm, requirement);
            if (layout == "provider-v12-unlisted-api-read")
            {
                var wrapper = CloneWrapper(library, harm.Parent, harm, ThirdWrapper);
                var permission = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ThirdPermission);
                AddChannelVisibilityRequirement(wrapper, permission);
                var alternate = AddGrant(library, UnownedHarmGrant, source, wrapper);
                GrantFixturePool(alternate, harm.GetComponent<AbilityResourceLogic>().RequiredResource);
            }
        }

        private static void AddChannelVisibilityRequirement(BlueprintAbility ability, BlueprintFeature permission)
        {
            var gate = ScriptableObject.CreateInstance<AbilityShowIfCasterHasFact>();
            gate.name = "$FixtureFinalWrapperVisibility";
            gate.UnitFact = permission;
            ability.ComponentsArray = ability.ComponentsArray.Concat(new BlueprintComponent[] { gate }).ToArray();
        }

        internal static readonly JArray SecondaryHealLifecycle = new JArray();

        private static void WatchSecondaryHealLifecycle(HarmonyInstance harmony)
        {
            SecondaryHealLifecycle.Clear();
            harmony.Patch(AccessTools.Method(typeof(FactCollection), "RemoveFact", new[] { typeof(Fact) }),
                prefix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(OnSecondaryHealRemoved))));
            harmony.Patch(AccessTools.Method(typeof(FactCollection), "RemoveFact", new[] { typeof(BlueprintFact) }),
                prefix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(OnSecondaryHealBlueprintRemoved))));
            harmony.Patch(AccessTools.Method(typeof(Fact), "Deactivate"),
                prefix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(OnSecondaryHealDeactivated))));
            harmony.Patch(AccessTools.Method(typeof(Fact), "PostLoad"),
                postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(OnSecondaryHealFactLoaded))));
            harmony.Patch(AccessTools.Method(typeof(UnitDescriptor), "PostLoad"),
                prefix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(OnSecondaryHealOwnerLoading))),
                postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(OnSecondaryHealOwnerLoaded))));
            harmony.Patch(AccessTools.Method(typeof(Fact), "Activate"),
                postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(OnSecondaryHealActivated))));
        }

        private static void OnSecondaryHealRemoved(Fact __0) => RecordSecondaryHeal(__0, "remove");

        private static void OnSecondaryHealBlueprintRemoved(BlueprintFact __0)
        {
            if (__0?.AssetGuid == ApiPairHeal) RecordSecondaryHeal("remove-blueprint", null);
        }

        private static void OnSecondaryHealDeactivated(Fact __instance) => RecordSecondaryHeal(__instance, "deactivate");
        private static void OnSecondaryHealFactLoaded(Fact __instance) => RecordSecondaryHeal(__instance, "fact-post-load");
        private static void OnSecondaryHealOwnerLoading(UnitDescriptor __instance) => RecordSecondaryHealOwner(__instance, "owner-before-post-load");
        private static void OnSecondaryHealOwnerLoaded(UnitDescriptor __instance) => RecordSecondaryHealOwner(__instance, "owner-after-post-load");

        private static void RecordSecondaryHealOwner(UnitDescriptor owner, string operation)
        {
            var blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(MovedUnlistedHarmSource);
            if (blueprint != null && owner?.GetFact(blueprint) is Fact secondary)
            {
                var add = secondary.SelectComponents<AddFacts>().SingleOrDefault();
                var applied = add == null ? null : AccessTools.Field(typeof(AddFacts), "m_AppliedFacts").GetValue(add) as IEnumerable<Fact>;
                var exact = applied?.FirstOrDefault(ability => ability.Blueprint?.AssetGuid == ApiPairHeal);
                RecordSecondaryHeal(operation, exact?.Active, exact != null &&
                    owner.Abilities.Enumerable.Any(ability => ReferenceEquals(ability, exact)));
            }
        }

        private static void OnSecondaryHealActivated(Fact __instance) => RecordSecondaryHeal(__instance, "activate");

        private static void RecordSecondaryHeal(Fact fact, string operation)
        {
            if (fact?.Blueprint?.AssetGuid == ApiPairHeal) RecordSecondaryHeal(operation, fact.Active);
        }

        private static void RecordSecondaryHeal(string operation, bool? active, bool? inCollection = null)
        {
            if (SecondaryHealLifecycle.Count >= 24) return;
            var callers = new System.Diagnostics.StackTrace().GetFrames()
                .Select(frame => frame.GetMethod()).Where(method => method?.DeclaringType != typeof(TurnChannelFixture))
                .Take(14).Select(method => method?.DeclaringType?.FullName + "." + method?.Name);
            SecondaryHealLifecycle.Add(new JObject { ["operation"] = operation,
                ["active"] = JToken.FromObject(active.HasValue ? (object)active.Value : "unknown"),
                ["inCollection"] = JToken.FromObject(inCollection.HasValue ? (object)inCollection.Value : "unknown"),
                ["callers"] = new JArray(callers) });
        }

        private static void InstallExtraPair(LibraryScriptableObject library)
        {
            var source = (BlueprintFeature)library.BlueprintsByAssetId[PaladinSource];
            var harm = (BlueprintAbility)library.BlueprintsByAssetId[ExtraPairHarm];
            var heal = (BlueprintAbility)library.BlueprintsByAssetId[PaladinExtraHeal];
            // LoadDictionary can run again against these same objects after harm was detached.
            var stockWrapper = (BlueprintAbility)library.BlueprintsByAssetId[ExtraPairWrapper];
            var wrapper = stockWrapper;
            bool secondHealWrapper = roundElevenMode == "provider-v16-extra-second-heal-wrapper-read";
            bool unparented = secondHealWrapper ||
                roundElevenMode.StartsWith("provider-v15-extra-unparented-replacement-", StringComparison.Ordinal);
            bool replacement = unparented || roundElevenMode.StartsWith("provider-v14-extra-replacement-", StringComparison.Ordinal);
            if (replacement)
            {
                if (!library.BlueprintsByAssetId.TryGetValue(ExtraReplacementWrapper, out var existing))
                {
                    wrapper = CloneWrapper(library, stockWrapper, harm, ExtraReplacementWrapper);
                    var grant = ScriptableObject.CreateInstance<AddFacts>();
                    grant.name = "$ExtraReplacementWrapperGrant";
                    grant.Facts = new BlueprintUnitFact[] { wrapper };
                    source.ComponentsArray = source.ComponentsArray.Concat(new BlueprintComponent[] { grant }).ToArray();
                }
                else wrapper = (BlueprintAbility)existing;
                var oldVariants = stockWrapper.GetComponent<AbilityVariants>();
                oldVariants.Variants = oldVariants.Variants.Where(ability => ability != harm && ability != heal).ToArray();
                harm.Parent = wrapper;
                EntryField(FindCotwEntry(CotwRegistry(), harm, "PositiveHarm"), "base_ability")
                    .SetValue(FindCotwEntry(CotwRegistry(), harm, "PositiveHarm"), wrapper);
            }
            var oldHealWrapper = heal.Parent;
            if (oldHealWrapper != wrapper && (!replacement || oldHealWrapper != stockWrapper)) RemoveGrant(source, oldHealWrapper);
            RemoveGrant(source, harm, heal);
            heal.Parent = wrapper;
            var healEntry = FindCotwEntry(CotwRegistry(), heal, "PositiveHeal");
            EntryField(healEntry, "base_ability").SetValue(healEntry, wrapper);
            var variants = wrapper.GetComponent<AbilityVariants>();
            bool detachHarm = roundElevenMode == "provider-v13-extra-read";
            bool removeHarmVariant = detachHarm || roundElevenMode == "provider-v11-extra-read";
            variants.Variants = variants.Variants.Concat(new[] { heal }).Distinct()
                .Where(ability => !removeHarmVariant || ability != harm).ToArray();
            if (detachHarm || roundElevenMode == "provider-v12-extra-read" ||
                roundElevenMode == "provider-v14-extra-replacement-read" ||
                roundElevenMode == "provider-v15-extra-unparented-replacement-read" || secondHealWrapper)
                harm.ComponentsArray = harm.ComponentsArray.Where(value => !(value is AbilityResourceLogic)).ToArray();
            if (detachHarm) harm.Parent = null;
            if (unparented)
            {
                var inactive = library.BlueprintsByAssetId.TryGetValue(ExtraInactiveParent, out var existingParent)
                    ? (BlueprintAbility)existingParent : CloneWrapper(library, stockWrapper, harm, ExtraInactiveParent);
                inactive.GetComponent<AbilityVariants>().Variants = new[] { harm, heal };
                harm.Parent = inactive;
                heal.Parent = inactive;
            }
            if (secondHealWrapper)
            {
                var second = library.BlueprintsByAssetId.TryGetValue(ExtraSecondHealWrapper, out var existingSecond)
                    ? (BlueprintAbility)existingSecond : CloneWrapper(library, stockWrapper, heal, ExtraSecondHealWrapper);
                var grant = source.GetComponents<AddFacts>().Single(value => value.Facts.Contains(wrapper));
                grant.Facts = grant.Facts.Concat(new[] { second }).Distinct().ToArray();
            }
        }
    }

    internal sealed partial class TurnUndeadProbe
    {
        private IEnumerable<object> RoundElevenProvider()
        {
            switch (mode)
            {
                case "provider-v11-rejected-wrapper":
                case "provider-v12-rejected-wrapper":
                case "provider-v13-rejected-wrapper-removed": return ObserveRejectedWrapper();
                case "provider-v11-copied-root":
                case "provider-v11-duplicate-root":
                case "provider-v12-unrelated-root":
                case "provider-v14-unrelated-root-with-direct":
                case "provider-v15-moved-required-root-with-direct": return ObserveReplacementAfterRejection();
                case "provider-v16-moved-invalid-requirement": return ObserveMovedRequirementSplit(invalid: true);
                case "provider-v16-moved-required-independent-direct": return ObserveMovedRequirementSplit(invalid: false);
                case "provider-v17-moved-wrapper-public-direct": return ObservePublicAndMovedGrants(rejected: false);
                case "provider-v17-moved-wrapper-rejected-public-direct": return ObservePublicAndMovedGrants(rejected: true);
                case "provider-v18-removed-named-direct-public-wrapper": return ObserveReplacementOfDirectGrant(publicWrapper: true);
                case "provider-v18-named-direct-wrapper-replacement": return ObserveReplacementOfDirectGrant(publicWrapper: false);
                case "provider-v19-moved-named-wrapper-keeps-public-parent":
                case "provider-v20-reparented-wrapper":
                case "provider-v20-reparented-wrapper-with-direct":
                case "provider-v21-wrapper-also-declared-by-unowned-feature":
                case "provider-v25-unlisted-base-required-secondary-wrappers":
                case "provider-v25-unlisted-base-donor-named-secondary-wrappers":
                case "provider-v26-unlisted-with-unowned-wrapper-declaration":
                case "provider-v27-unlisted-unowned-original-parent":
                case "provider-v26-unlisted-public-base-wrapper":
                case "provider-v24-spirit-warden-reparented-wrapper":
                case "provider-v23-reparented-wrapper-before-public-with-direct":
                case "provider-v22-wrapper-on-unowned-paired-feature": return ObserveMovedWrapperBesidePublicParent();
                case "provider-v12-unrestricted-grants": return ObserveUnrestrictedGrantDirections();
                case "provider-v12-versatile": return ObserveGatedVersatile();
                case "provider-v11-private": return CotwRegistrationBoundary();
                case "provider-v24-unlisted-third-pin-write": return WritePreviouslyOfferedThirdPin();
                case "provider-v24-unlisted-third-pin-read":
                case "provider-v25-unlisted-retired-slot-spare-root-read":
                case "provider-v26-unlisted-retired-third-public-read":
                case "provider-v27-unlisted-retired-both-public": return ReadPreviouslyOfferedThirdPin();
                case "provider-v24-unlisted-direct-only-dormant-read":
                case "provider-v25-unlisted-direct-only-verified-pair-read": return ReadUnlistedDirectWithoutHealPin();
                case "provider-v25-unlisted-ambiguous-independent-read": return ReadAmbiguousChannelsWithoutPair();
                case "provider-v26-unlisted-archive-rewrite": return ReSaveArchivedPair();
                case "provider-v26-unlisted-rewritten-read": return ReadReSavedArchivedPair();
                case "provider-v27-unlisted-fresh-independent-write": return WriteFreshIndependentChannels();
                case "provider-v27-unlisted-fresh-independent-read": return ReadFreshIndependentChannels();
                case "provider-v27-unlisted-original-only-pair":
                case "provider-v27-unlisted-pair-with-unowned-public": return ObserveUnaffectedOriginalPair();
                case "provider-v28-unlisted-third-pin-ambiguous-read": return ReadAmbiguousThirdPin(swapped: false);
                case "provider-v28-unlisted-third-pin-permissions-write": return WriteSwappedThirdPinPermissions();
                case "provider-v28-unlisted-third-pin-swapped-read": return ReadAmbiguousThirdPin(swapped: true);
                case "provider-v29-write-v1-candidates": return WriteV1Candidates();
                case "provider-v29-upgrade-v1-candidates": return ReadAmbiguousThirdPin(swapped: true, upgrade: true);
                default: return RoundEightProvider();
            }
        }

        private IEnumerable<object> ReSaveArchivedPair()
        {
            var game = Game.Instance;
            var hero = game.Player.MainCharacter.Value;
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.UnlistedPairPool);
            var harmWrapper = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedHarmWrapper);
            var pin = (hero.UISettings.GetSlot(TurnPinSlot, hero) as MechanicActionBarSlotAbility)?.Ability;
            var row = new JObject { ["pin"] = pin?.Blueprint?.AssetGuid,
                ["originalHarmAcquired"] = hero.Descriptor.Abilities.GetAbility(harmWrapper) != null,
                ["usesBefore"] = hero.Descriptor.Resources.GetResourceAmount(pool) };
            result["roundEightWrite"] = row;
            if ((string)row["pin"] != "43d7460be504da6e6b57be3ce0d7b156" || pin?.IsAvailableForCast != true ||
                (bool)row["originalHarmAcquired"] || (int)row["usesBefore"] != 3 || !game.SaveManager.IsSaveAllowed())
            {
                problems.Add("The archived heal pin must be available before writing without its original harm wrapper.");
                yield break;
            }
            bool paused = game.IsPaused;
            game.IsPaused = true;
            try
            {
                hero.Descriptor.Resources.Spend(pool, 1);
                row["uses"] = hero.Descriptor.Resources.GetResourceAmount(pool);
                foreach (var step in WriteNamedTurnSave("kmgturnarchivepair", row)) yield return step;
            }
            finally { game.IsPaused = paused; }
            for (int frame = 0; frame < 30 && game.IsPaused != paused; frame++) yield return null;
            row["pauseRestored"] = game.IsPaused == paused;
        }

        private IEnumerable<object> ReadReSavedArchivedPair()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var hero = Game.Instance.Player.MainCharacter.Value;
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.UnlistedPairPool);
            var harmWrapper = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedHarmWrapper);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHeal);
            var wrapper = hero.Descriptor.Abilities.GetAbility(heal.Parent);
            var pin = (hero.UISettings.GetSlot(TurnPinSlot, hero) as MechanicActionBarSlotAbility)?.Ability;
            var choices = new JArray();
            foreach (var step in ObserveTurnChoices(hero, pool, choices)) yield return step;
            var row = new JObject { ["pin"] = pin?.Blueprint?.AssetGuid,
                ["originalHarmAcquired"] = hero.Descriptor.Abilities.GetAbility(harmWrapper) != null,
                ["uses"] = hero.Descriptor.Resources.GetResourceAmount(pool), ["choices"] = choices };
            result["roundEightRead"] = row;
            if ((string)row["pin"] != "43d7460be504da6e6b57be3ce0d7b156" || pin?.IsAvailableForCast != true ||
                !ReferenceEquals(pin.Fact, wrapper) || (bool)row["originalHarmAcquired"] ||
                (int)row["uses"] != 2 || choices.Count != 1)
            {
                problems.Add("The re-saved owner lost the exact archived heal pin, paid balance, or one-choice presentation.");
                yield break;
            }
            var target = SpawnNative(Skeleton, "ReSavedArchivedPair", NearCaster(hero, 3f, 0f));
            yield return null;
            foreach (var step in CastAndRecordDc(hero, pin, target, EffectiveChannelDc(new AbilityData(wrapper.Data, heal)),
                pool, row, "cast", 1)) yield return step;
            bool hidden = wrapper.Hidden;
            try
            {
                wrapper.Hidden = true;
                foreach (var step in ObserveDeniedTurn(hero, pin, target, pool, row, "hiddenHealDenied"))
                    yield return step;
            }
            finally { wrapper.Hidden = hidden; }
        }

        private IEnumerable<object> WritePreviouslyOfferedThirdPin()
        {
            var game = Game.Instance;
            var hero = game.Player.MainCharacter.Value;
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.UnlistedPairPool);
            var permission = Blueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission);
            var original = hero.UISettings.GetSlot(TurnPinSlot, hero) as MechanicActionBarSlotAbility;
            bool paused = game.IsPaused;
            var row = new JObject { ["entryPaused"] = paused, ["originalPin"] = original?.Ability?.Blueprint.AssetGuid };
            result["roundEightWrite"] = row;
            if (!game.SaveManager.IsSaveAllowed() || original?.Ability?.Blueprint.AssetGuid != "43d7460be504da6e6b57be3ce0d7b156" ||
                !(hero.UISettings.GetSlot(TurnPinSlot + 1, hero) is MechanicActionBarSlotEmpty) ||
                hero.Descriptor.HasFact(permission) || hero.Descriptor.Resources.GetResourceAmount(pool) != 3)
            {
                problems.Add("The archived owner, funded pool and genuinely empty second pin slot are required.");
                yield break;
            }

            game.IsPaused = true;
            var allowed = hero.Descriptor.AddFact(permission);
            try
            {
                for (int frame = 0; frame < 30 && !game.IsPaused; frame++) yield return null;
                var choices = new JArray();
                var actions = new List<AbilityData>();
                foreach (var step in ObserveTurnChoices(hero, pool, choices, reselect: true, actions: actions)) yield return step;
                var offered = actions.SingleOrDefault(action => action.Blueprint.AssetGuid == "7dd13a23b8092c25f7a8cebba22d38f6");
                row["choices"] = choices;
                row["legacyThirdOrigin"] = offered?.ConvertedFrom?.Blueprint?.AssetGuid;
                if (offered?.IsAvailableForCast != true ||
                    (string)row["legacyThirdOrigin"] != TurnChannelFixture.UnlistedHealWrapper || choices.Count != 2)
                {
                    problems.Add("The previous producer did not offer the independent Turn child on the acquired shared wrapper.");
                    yield break;
                }

                hero.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = hero, Ability = offered }, TurnPinSlot + 1);
                hero.UISettings.SetDirty();
                row["pin"] = offered.Blueprint.AssetGuid;
                row["uses"] = hero.Descriptor.Resources.GetResourceAmount(pool);
                foreach (var step in WriteNamedTurnSave("kmgturnthirdoldpin", row)) yield return step;
            }
            finally
            {
                hero.Descriptor.RemoveFact(allowed);
                game.IsPaused = paused;
            }
            for (int frame = 0; frame < 30 && game.IsPaused != paused; frame++) yield return null;
            row["pauseRestored"] = game.IsPaused == paused;
        }

        private IEnumerable<object> ReadPreviouslyOfferedThirdPin()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var hero = Game.Instance.Player.MainCharacter.Value;
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.UnlistedPairPool);
            var permission = Blueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission);
            var third = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedIndependent);
            var raw = Member(hero.UISettings, "Slots") as MechanicActionBarSlot[];
            var rawOldPin = (raw?[TurnPinSlot + 1] as MechanicActionBarSlotAbility)?.Ability;
            var oldPin = (hero.UISettings.GetSlot(TurnPinSlot + 1, hero) as MechanicActionBarSlotAbility)?.Ability;
            var nativeOldRoot = hero.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedHealWrapper));
            var healPin = (hero.UISettings.GetSlot(TurnPinSlot, hero) as MechanicActionBarSlotAbility)?.Ability;
            var direct = hero.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>("bb749282a818491d0bdb8abf900a4082"))?.Data;
            var held = hero.Descriptor.GetFact(permission);
            var row = new JObject { ["oldThirdPin"] = oldPin?.Blueprint?.AssetGuid,
                ["oldThirdRawPin"] = rawOldPin?.Blueprint?.AssetGuid,
                ["oldThirdPinUsesLiveOriginalWrapper"] = nativeOldRoot?.Active == true && ReferenceEquals(oldPin?.Fact, nativeOldRoot),
                ["oldThirdOrigin"] = oldPin?.ConvertedFrom?.Blueprint?.AssetGuid,
                ["oldHealPin"] = healPin?.Blueprint?.AssetGuid, ["thirdDirect"] = direct?.Blueprint.AssetGuid,
                ["nativeThirdWrapper"] = third.Parent?.AssetGuid, ["permissionHeldAtLoad"] = held?.Active == true,
                ["uses"] = hero.Descriptor.Resources.GetResourceAmount(pool) };
            result["roundEightRead"] = row;
            if (oldPin?.Blueprint?.AssetGuid != "7dd13a23b8092c25f7a8cebba22d38f6" ||
                (string)row["oldThirdOrigin"] != TurnChannelFixture.UnlistedHealWrapper ||
                !(bool)row["oldThirdPinUsesLiveOriginalWrapper"] || direct == null ||
                healPin?.Blueprint.AssetGuid != "43d7460be504da6e6b57be3ce0d7b156" || held?.Active != true ||
                third.Parent?.AssetGuid != TurnChannelFixture.ThirdWrapper || (int)row["uses"] != 3)
            {
                problems.Add("The exact prior third pin, learned third direct, original heal pin and funded permission witness were not restored.");
                yield break;
            }

            var before = new JArray();
            foreach (var step in ObserveTurnChoices(hero, pool, before, reselect: true)) yield return step;
            row["permittedCurrentChoices"] = before;
            hero.Descriptor.RemoveFact(held);
            var after = new JArray();
            foreach (var step in ObserveTurnChoices(hero, pool, after, reselect: true)) yield return step;
            row["choicesWithoutThirdPermission"] = after;
            if (before.Count != 2 || before.Any(choice => (bool?)choice["available"] != true) || after.Count != 1)
                problems.Add("Revoking the independent permission did not leave only the original current choice.");

            var target = SpawnNative(Skeleton, "PriorThirdPinScope", NearCaster(hero, 3f, 0f));
            yield return null;
            foreach (var step in ObserveDeniedTurn(hero, oldPin, target, pool, row, "oldThirdChildDenied")) yield return step;
            foreach (var step in ObserveDeniedTurn(hero, direct, target, pool, row, "thirdDirectDenied")) yield return step;
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHeal);
            var root = hero.Descriptor.Abilities.GetAbility(heal.Parent);
            foreach (var step in CastAndRecordDc(hero, healPin, target, EffectiveChannelDc(new AbilityData(root.Data, heal)),
                pool, row, "originalHealCast", 1)) yield return step;
        }

        private IEnumerable<object> ReadAmbiguousChannelsWithoutPair()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var hero = Game.Instance.Player.MainCharacter.Value;
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.UnlistedPairPool);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHeal);
            var originalHarm = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm);
            var retired = (hero.UISettings.GetSlot(TurnPinSlot, hero) as MechanicActionBarSlotAbility)?.Ability;
            var options = new JArray();
            var actions = new List<AbilityData>();
            foreach (var step in ObserveTurnChoices(hero, pool, options, reselect: true, actions: actions))
                yield return step;
            string currentHealId = DeriveWitnessForm(heal, pool, heal.Parent);
            var current = actions.SingleOrDefault(action => action.Blueprint.AssetGuid == currentHealId);
            var row = new JObject { ["archivedUnverifiedChild"] = retired?.Blueprint.AssetGuid,
                ["archivedUnverifiedAvailable"] = retired?.IsAvailableForCast,
                ["visible"] = options, ["currentHealId"] = currentHealId,
                ["originalHarmWithoutGrant"] = hero.Descriptor.Abilities.GetAbility(originalHarm.Parent) == null,
                ["uses"] = hero.Descriptor.Resources.GetResourceAmount(pool) };
            result["roundEightRead"] = row;
            if (retired?.Blueprint.AssetGuid != DeriveWitnessForm(originalHarm, pool, heal.Parent) ||
                (bool?)row["archivedUnverifiedAvailable"] != false || current?.IsAvailableForCast != true ||
                !(bool)row["originalHarmWithoutGrant"] || options.Count != 1 || (int)row["uses"] != 3)
            {
                problems.Add("The ambiguous archive did not retain its inert historical identity and independent current heal choice.");
                yield break;
            }

            foreach (var step in ObserveUnlistedPermission(hero, current, pool, row, wrapped: true, tryDeniedCommand: true))
                yield return step;
            var target = SpawnNative(Skeleton, "AmbiguousIndependentHeal", NearCaster(hero, 3f, 0f));
            yield return null;
            foreach (var step in CastAndRecordDc(hero, current, target, EffectiveChannelDc(new AbilityData(current.Fact.Data, heal)),
                pool, row, "independentHealCast", 1)) yield return step;
        }

        private IEnumerable<object> ReadUnlistedDirectWithoutHealPin()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var hero = Game.Instance.Player.MainCharacter.Value;
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.UnlistedPairPool);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHeal);
            var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm);
            var dormant = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedIndependent);
            var permission = Blueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission);
            var slots = Member(hero.UISettings, "Slots") as MechanicActionBarSlot[];
            var directPin = (hero.UISettings.GetSlot(TurnPinSlot, hero) as MechanicActionBarSlotAbility)?.Ability;
            string healPinId = DeriveWitnessForm(harm, pool, heal.Parent);
            var learnedHeal = hero.Descriptor.Abilities.GetAbility(heal.Parent);
            var learnedHarm = hero.Descriptor.Abilities.GetAbility(harm.Parent);
            var row = new JObject { ["pin"] = directPin?.Blueprint.AssetGuid,
                ["archivedHealChildNeverPinned"] = slots != null && slots.OfType<MechanicActionBarSlotAbility>()
                    .All(slot => slot.Ability?.Blueprint?.AssetGuid != healPinId),
                ["dormantRootUnlearned"] = hero.Descriptor.Abilities.GetAbility(dormant.Parent) == null,
                ["harmVisibleBeforePermission"] = learnedHarm?.Data.IsVisible(),
                ["uses"] = hero.Descriptor.Resources.GetResourceAmount(pool) };
            result["roundEightRead"] = row;
            if (directPin?.Blueprint.AssetGuid != DeriveWitnessForm(harm, pool, null) ||
                !(bool)row["archivedHealChildNeverPinned"] || !(bool)row["dormantRootUnlearned"] ||
                (bool?)row["harmVisibleBeforePermission"] != false || learnedHeal?.Active != true || (int)row["uses"] != 3)
            {
                problems.Add("The prior direct-only archive did not retain the exact two acquired channel roots and dormant declaration.");
                yield break;
            }

            var target = SpawnNative(Skeleton, "NoArchivedHealPin", NearCaster(hero, 3f, 0f));
            yield return null;
            foreach (var step in CastAndRecordDc(hero, directPin, target, EffectiveChannelDc(new AbilityData(learnedHeal.Data, heal)),
                pool, row, "sharedDirectThroughHeal", 1)) yield return step;
            bool hidden = learnedHeal.Hidden;
            try
            {
                learnedHeal.Hidden = true;
                foreach (var step in ObserveDeniedTurn(hero, directPin, target, pool, row, "sharedDirectBothRootsDenied"))
                    yield return step;
            }
            finally { learnedHeal.Hidden = hidden; }
            var held = hero.Descriptor.AddFact(permission);
            try
            {
                var choices = new JArray();
                var menus = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, choices, menus, reselect: true)) yield return step;
                row["bothOriginalChoices"] = choices;
                row["bothOriginalMenus"] = menus;
                if (choices.Count != 1 || (bool?)choices[0]["available"] != true || !learnedHarm.Data.IsVisible())
                    problems.Add("The two currently learned original roots did not produce one funded choice.");
            }
            finally { hero.Descriptor.RemoveFact(held); }
        }

        private void ObserveInactiveExtraParents(UnitEntityData hero, BlueprintAbility acquired, JObject row)
        {
            var inactive = Blueprint<BlueprintAbility>(TurnChannelFixture.ExtraInactiveParent);
            var harm = Blueprint<BlueprintAbility>(CotwPaladinExtraHarm);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.PaladinExtraHeal);
            row["inactiveNativeParent"] = inactive.AssetGuid;
            row["bothDonorsNameInactiveParent"] = harm.Parent == inactive && heal.Parent == inactive;
            row["inactiveParentAcquired"] = hero.Descriptor.Abilities.GetAbility(inactive) != null;
            row["replacementAcquired"] = hero.Descriptor.Abilities.GetAbility(acquired) != null;
            if (!(bool)row["bothDonorsNameInactiveParent"] || (bool)row["inactiveParentAcquired"] || !(bool)row["replacementAcquired"])
                problems.Add("The expected acquired replacement did not differ from both unacquired native parents.");
        }

        private IEnumerable<object> ObserveUnrestrictedGrantDirections()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var hero = Game.Instance.Player.MainCharacter.Value;
            var donor = Blueprint<BlueprintAbility>(TurnChannelFixture.OracleHeal);
            var pool = donor.GetComponent<AbilityResourceLogic>().RequiredResource;
            Level(hero, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 3);
            hero.Stats.Charisma.BaseValue = 18;
            hero.Descriptor.AddFact(Feat);
            var directions = new JArray();
            result["unrestrictedGrantDirections"] = directions;
            foreach (bool namedDirect in new[] { true, false })
            {
                var source = Blueprint<BlueprintFeature>(namedDirect ? TurnChannelFixture.UnrestrictedDirectGrant :
                    TurnChannelFixture.UnrestrictedWrappedGrant);
                var wrapper = source.GetComponent<AddFacts>().Facts.OfType<BlueprintAbility>().Single(value => value != donor);
                var acquired = hero.Descriptor.AddFact(source);
                var hiddenRoot = hero.Descriptor.Abilities.GetAbility(namedDirect ? donor : wrapper);
                var survivingRoot = hero.Descriptor.Abilities.GetAbility(namedDirect ? wrapper : donor);
                var row = new JObject { ["namedRoot"] = hiddenRoot?.Blueprint.AssetGuid,
                    ["survivingRoot"] = survivingRoot?.Blueprint.AssetGuid, ["namedDirect"] = namedDirect };
                directions.Add(row);
                if (hiddenRoot == null || survivingRoot == null)
                {
                    problems.Add("The fixture did not learn both native roots.");
                    hero.Descriptor.RemoveFact(acquired);
                    yield break;
                }
                bool hidden = hiddenRoot.Hidden;
                try
                {
                    hero.Descriptor.Resources.Restore(pool);
                    var initial = new JArray();
                    foreach (var step in ObserveTurnChoices(hero, pool, initial, reselect: true)) yield return step;
                    hiddenRoot.Hidden = true;
                    var actions = new List<AbilityData>();
                    var choices = new JArray();
                    var menus = new JArray();
                    foreach (var step in ObserveTurnChoices(hero, pool, choices, menus, reselect: true, actions: actions))
                        yield return step;
                    row["initialChoices"] = initial;
                    row["survivingChoices"] = choices;
                    row["menus"] = menus;
                    if (initial.Count != 1 || actions.Count != 1 || !actions[0].IsAvailableForCast ||
                        actions[0].Blueprint.Parent != (namedDirect ? wrapper : null))
                    {
                        problems.Add("An unrestricted native sibling did not retain exactly one visible usable choice.");
                        continue;
                    }
                    var target = SpawnNative(Skeleton, "UnrestrictedGrantTarget", NearCaster(hero, 3f, 0f));
                    yield return null;
                    var native = namedDirect ? new AbilityData(survivingRoot.Data, donor) : survivingRoot.Data;
                    foreach (var step in CastAndRecordDc(hero, actions[0], target, EffectiveChannelDc(native),
                        pool, row, "cast", 1)) yield return step;
                }
                finally
                {
                    hiddenRoot.Hidden = hidden;
                    hero.Descriptor.RemoveFact(acquired);
                }
            }
        }

        private IEnumerable<object> ObserveGatedVersatile()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var hero = Game.Instance.Player.MainCharacter.Value;
            var oracle = Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099");
            var donor = Blueprint<BlueprintAbility>(TurnChannelFixture.OracleHeal);
            var pool = donor.GetComponent<AbilityResourceLogic>().RequiredResource;
            var source = TurnChannelFixture.GatedVersatileGrant;
            var requirement = Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission);
            Level(hero, oracle, 2);
            if (hero.Descriptor.Progression.CharacterLevel % 2 != 0) Level(hero, oracle, 1);
            hero.Stats.Charisma.BaseValue = 18;
            hero.Descriptor.AddFact(source);
            hero.Descriptor.Resources.Restore(pool);
            var native = hero.Descriptor.Abilities.GetAbility(donor);
            var row = new JObject { ["versatileFeature"] = source.AssetGuid, ["nativeDonor"] = native?.Blueprint.AssetGuid,
                ["withoutRequirement"] = SelectOracleTurn(hero, oracle, false, source, donor) };
            result["gatedVersatile"] = row;
            if (native == null || (bool?)row["withoutRequirement"]["selectable"] != false ||
                (bool?)row["withoutRequirement"]["sourceInPreview"] != true)
                problems.Add("The explicit Versatile requirement did not govern normal selection.");
            hero.Descriptor.AddFact(Feat);
            var harm = Blueprint<BlueprintAbility>("0013d37dd8b247b496cfe4c5853e4cf6");
            var direct = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(DeriveWitnessForm(harm, pool, null));
            if (direct == null || native == null)
            {
                problems.Add("The known Versatile donor or its registered Turn definition is unavailable.");
                yield break;
            }
            var target = SpawnNative(Skeleton, "GatedVersatileTarget", NearCaster(hero, 3f, 0f));
            yield return null;
            var deniedChoices = new JArray();
            foreach (var step in ObserveTurnChoices(hero, pool, deniedChoices, reselect: true)) yield return step;
            row["deniedChoices"] = deniedChoices;
            if (deniedChoices.Count != 0) problems.Add("The missing permission exposed a Versatile Turn choice.");
            var refused = new AbilityData(direct, hero.Descriptor);
            foreach (var step in ObserveDeniedTurn(hero, refused, target, pool, row, "deniedCast")) yield return step;
            var required = hero.Descriptor.AddFact(requirement);
            try
            {
                var choices = new JArray();
                var actions = new List<AbilityData>();
                foreach (var step in ObserveTurnChoices(hero, pool, choices, reselect: true, actions: actions)) yield return step;
                row["allowedChoices"] = choices;
                if (actions.Count != 1 || !actions[0].IsAvailableForCast)
                {
                    problems.Add("The Versatile requirement did not enable exactly one usable choice.");
                    yield break;
                }
                foreach (var step in CastAndRecordDc(hero, actions[0], target, EffectiveChannelDc(native.Data),
                    pool, row, "cast", 1)) yield return step;
            }
            finally { hero.Descriptor.RemoveFact(required); }
        }

        private IEnumerable<object> ObserveRejectedWrapper()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var hero = Game.Instance.Player.MainCharacter.Value;
            var donor = Blueprint<BlueprintAbility>(TurnChannelFixture.OracleHeal);
            var wrapper = Blueprint<BlueprintAbility>(TurnChannelFixture.ScopedWrapper);
            var pool = donor.GetComponent<AbilityResourceLogic>().RequiredResource;
            bool wrapperRemoved = mode == "provider-v13-rejected-wrapper-removed";
            var oracle = Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099");
            Level(hero, oracle, 3);
            if (wrapperRemoved && hero.Descriptor.Progression.CharacterLevel % 2 != 0) Level(hero, oracle, 1);
            hero.Stats.Charisma.BaseValue = 18;
            var source = Blueprint<BlueprintFeature>(TurnChannelFixture.TwoWrappersGrant);
            hero.Descriptor.AddFact(source);
            JObject selection = null;
            if (wrapperRemoved) selection = SelectOracleTurn(hero, oracle, true, source, donor);
            else hero.Descriptor.AddFact(Feat);
            hero.Descriptor.Resources.Restore(pool);
            var nativeDirect = hero.Descriptor.Abilities.GetAbility(donor);
            var learnedWrapper = hero.Descriptor.Abilities.GetAbility(wrapper);
            var visible = new JArray();
            var actions = new List<AbilityData>();
            foreach (var step in ObserveTurnChoices(hero, pool, visible, reselect: true, actions: actions)) yield return step;
            var row = new JObject { ["initialChoices"] = visible,
                ["directIndependentlyInferred"] = mode != "provider-v11-rejected-wrapper",
                ["wrapperRemoved"] = wrapperRemoved,
                ["wrapperLearned"] = learnedWrapper != null,
                ["selection"] = selection,
                ["requirementRejectedWitness"] = TurnChannelFixture.GhostRequirement.AssetGuid ==
                    Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission).AssetGuid &&
                    TurnChannelFixture.GhostRequirement != Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission),
                ["wrapperTurnChildren"] = wrapper.GetComponent<AbilityVariants>().Variants.Count(ability =>
                    ability.ComponentsArray.Any(component => component.GetType().Name == "TurnUndeadChannelAccess")) };
            result["rejectedWrapper"] = row;
            if (nativeDirect == null || (learnedWrapper == null) != wrapperRemoved ||
                wrapperRemoved && (bool?)selection["selected"] != true ||
                actions.Count != 1 || !(bool)row["requirementRejectedWitness"])
            {
                problems.Add("The rejected-wrapper control did not retain its expected native roots and permitted direct choice.");
                yield break;
            }

            var target = SpawnNative(Skeleton, "RejectedWrapperTarget", NearCaster(hero, 3f, 0f));
            yield return null;
            bool hidden = nativeDirect.Hidden;
            try
            {
                nativeDirect.Hidden = true;
                var denied = new JArray();
                var menus = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, denied, menus, reselect: true)) yield return step;
                row["deniedChoices"] = denied;
                row["deniedMenus"] = menus;
                if (denied.Count != 0) problems.Add("The rejected wrapper borrowed the hidden direct grant.");
                foreach (var step in ObserveDeniedTurn(hero, actions[0], target, pool, row, "deniedCommand")) yield return step;
            }
            finally { nativeDirect.Hidden = hidden; }

            var restored = new JArray();
            foreach (var step in ObserveTurnChoices(hero, pool, restored, reselect: true)) yield return step;
            row["restoredChoices"] = restored;
            if (restored.Count != 1 || (string)restored[0]["ability"] != actions[0].Blueprint.AssetGuid)
                problems.Add("The original direct grant did not return.");
            foreach (var step in CastAndRecordDc(hero, actions[0], target, EffectiveChannelDc(nativeDirect.Data),
                pool, row, "restoredCast", 1)) yield return step;
        }

        private IEnumerable<object> ObserveDeniedTurn(UnitEntityData owner, AbilityData action, UnitEntityData target,
            BlueprintAbilityResource pool, JObject row, string field)
        {
            int before = owner.Descriptor.Resources.GetResourceAmount(pool);
            int seq = Seq;
            bool available = action.IsAvailableForCast;
            turnSource = action.Blueprint.AssetGuid;
            var command = new UnitUseAbility(action, new TargetWrapper(owner));
            owner.Commands.Run(command);
            foreach (var step in Settle(0, 16, () => command.IsFinished ||
                !owner.Commands.Raw.Any(value => ReferenceEquals(value, command)))) yield return step;
            int after = owner.Descriptor.Resources.GetResourceAmount(pool);
            var saves = Saves(target, seq);
            row[field] = new JObject { ["ability"] = action.Blueprint.AssetGuid, ["available"] = available,
                ["before"] = before, ["after"] = after, ["command"] = command.Result.ToString(), ["saves"] = saves };
            if (available || before <= 0 || before != after || saves.Count != 0 || command.Result.ToString() == "Success")
                problems.Add("The denied saved action spent its pool or affected a target.");
        }

        private IEnumerable<object> ReadSharedPinAfterHarmGate(UnitEntityData hero, AbilityData child,
            BlueprintAbilityResource pool, string childId, BlueprintAbility wrapper, JObject row)
        {
            var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.ApiPairHarm);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.ApiPairHeal);
            var requirement = Blueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission);
            var direct = (hero.UISettings.GetSlot(TurnPinSlot + 1, hero) as
                Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility)?.Ability;
            var learnedHeal = hero.Descriptor.Abilities.GetAbility(heal.Parent);
            var learnedHarm = hero.Descriptor.Abilities.GetAbility(wrapper);
            string directId = DeriveWitnessForm(harm, pool, null);
            row["directPin"] = direct?.Blueprint.AssetGuid;
            row["expectedDirect"] = directId;
            row["directAvailableViaHeal"] = direct?.IsAvailableForCast;
            row["harmVisibilityDenied"] = learnedHarm?.Data.IsVisible() == false;
            if (child?.Blueprint.AssetGuid != childId || child.Blueprint.Parent != wrapper ||
                direct?.Blueprint.AssetGuid != directId || learnedHeal == null || learnedHarm == null ||
                !(bool)row["harmVisibilityDenied"] || child.IsAvailableForCast || !direct.IsAvailableForCast ||
                (int)row["uses"] != 3 || ((JArray)row["visible"]).Count != 1)
            {
                problems.Add("The archived shared direct pin did not retain its heal payer while harm was gated.");
                yield break;
            }

            var target = SpawnNative(Skeleton, "ArchivedDirectHealTarget", NearCaster(hero, 3f, 0f));
            yield return null;
            var healData = new AbilityData(learnedHeal.Data, heal);
            foreach (var step in CastAndRecordDc(hero, direct, target, EffectiveChannelDc(healData), pool, row, "healDirectCast", 1))
                yield return step;

            bool hidden = learnedHeal.Hidden;
            try
            {
                learnedHeal.Hidden = true;
                var denied = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, denied, reselect: true)) yield return step;
                row["bothDeniedChoices"] = denied;
                if (denied.Count != 0) problems.Add("A native root bypassed its own visibility restriction.");
                foreach (var step in ObserveDeniedTurn(hero, direct, target, pool, row, "bothDeniedDirect")) yield return step;
                foreach (var step in ObserveDeniedTurn(hero, child, target, pool, row, "bothDeniedChild")) yield return step;
            }
            finally { learnedHeal.Hidden = hidden; }

            var permission = hero.Descriptor.AddFact(requirement);
            try
            {
                var allowed = new JArray();
                var menus = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, allowed, menus, reselect: true)) yield return step;
                row["bothAllowedChoices"] = allowed;
                row["bothAllowedMenus"] = menus;
                if (allowed.Count != 1 || !child.IsAvailableForCast || !direct.IsAvailableForCast)
                {
                    problems.Add("The two permitted roots did not retain one visible choice and both archived pins.");
                    yield break;
                }
                var second = SpawnNative(Skeleton, "ArchivedHarmChildTarget", NearCaster(hero, 3f, 1f));
                yield return null;
                var harmData = new AbilityData(learnedHarm.Data, harm);
                foreach (var step in CastAndRecordDc(hero, child, second, EffectiveChannelDc(harmData), pool, row, "harmChildCast", 1))
                    yield return step;
            }
            finally { hero.Descriptor.RemoveFact(permission); }
        }

        private IEnumerable<object> ReadExplicitPairPins(UnitEntityData hero, AbilityData child,
            BlueprintAbilityResource pool, string childId, BlueprintAbility wrapper, JObject row)
        {
            var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.ApiPairHarm);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.ApiPairHeal);
            var secondary = Blueprint<BlueprintFeature>(TurnChannelFixture.MovedUnlistedHarmSource);
            var permission = Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission);
            if (mode == "provider-v12-unlisted-api-read")
            {
                var additional = Blueprint<BlueprintFeature>(TurnChannelFixture.UnownedHarmGrant);
                var additionalWrapper = Blueprint<BlueprintAbility>(TurnChannelFixture.ThirdWrapper);
                var independentPermission = Blueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission);
                row["unownedGatedAlias"] = !hero.Descriptor.HasFact(additional) &&
                    additional.GetComponent<AddFacts>().Facts.Contains(additionalWrapper) &&
                    additionalWrapper.GetComponent<AbilityShowIfCasterHasFact>().UnitFact == independentPermission;
                if (!(bool)row["unownedGatedAlias"]) problems.Add("The additional gated acquisition was not isolated.");
            }
            var direct = (hero.UISettings.GetSlot(TurnPinSlot + 1, hero) as
                Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility)?.Ability;
            var oldHeal = hero.Descriptor.Abilities.GetAbility(heal.Parent);
            var learnedHarm = hero.Descriptor.Abilities.GetAbility(wrapper);
            string directId = DeriveWitnessForm(harm, pool, null);
            row["directPin"] = direct?.Blueprint?.AssetGuid;
            row["expectedDirect"] = directId;
            row["registeredChild"] = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(childId)?.AssetGuid;
            row["learnedHarmRoot"] = learnedHarm?.Blueprint.AssetGuid;
            row["directAvailableViaHeal"] = direct?.IsAvailableForCast;
            row["originalPool"] = pool.AssetGuid;
            row["secondaryAlreadyOwned"] = hero.Descriptor.HasFact(secondary);
            row["requirementInitiallyAbsent"] = !hero.Descriptor.HasFact(permission);
            row["healSortsFirst"] = string.CompareOrdinal(heal.AssetGuid, harm.AssetGuid) < 0;
            if (child?.Blueprint.AssetGuid != childId || child.Blueprint.Parent != wrapper ||
                direct?.Blueprint.AssetGuid != directId || oldHeal == null || learnedHarm == null ||
                !(bool)row["secondaryAlreadyOwned"] || !(bool)row["requirementInitiallyAbsent"] || !(bool)row["healSortsFirst"] ||
                (int)row["uses"] != 3 || ((JArray)row["visible"]).Count != 1 ||
                child.IsAvailableForCast || !direct.IsAvailableForCast)
            {
                problems.Add("The archived pair did not retain its two identities and the independent heal choice before permission.");
                yield break;
            }

            var deniedTarget = SpawnNative(Skeleton, "MovedApiDeniedTarget", NearCaster(hero, 3f, 0f));
            yield return null;
            bool hidden = oldHeal.Hidden;
            try
            {
                oldHeal.Hidden = true;
                var denied = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, denied, reselect: true)) yield return step;
                row["deniedChoices"] = denied;
                if (denied.Count != 0) problems.Add("A moved pair bypassed its public acquisition requirement.");
                foreach (var step in ObserveDeniedTurn(hero, child, deniedTarget, pool, row, "deniedChild")) yield return step;
                foreach (var step in ObserveDeniedTurn(hero, direct, deniedTarget, pool, row, "deniedDirect")) yield return step;
            }
            finally { oldHeal.Hidden = hidden; }

            var required = hero.Descriptor.AddFact(permission);
            try
            {
                var allowed = new JArray();
                var menus = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, allowed, menus, reselect: true)) yield return step;
                row["withPermission"] = allowed;
                row["withPermissionMenus"] = menus;
                if (allowed.Count != 1 || !child.IsAvailableForCast || !direct.IsAvailableForCast)
                {
                    problems.Add("The explicitly moved grant did not restore both pins and one current choice.");
                    yield break;
                }

                oldHeal.Hidden = true;
                int dc = EffectiveChannelDc(new AbilityData(learnedHarm.Data, harm));
                foreach (var step in CastAndRecordDc(hero, child, deniedTarget, dc, pool, row, "wrappedCast", 1))
                    yield return step;
                var second = SpawnNative(Skeleton, "MovedApiDirectTarget", NearCaster(hero, 3f, 1f));
                yield return null;
                foreach (var step in CastAndRecordDc(hero, direct, second, dc, pool, row, "directCast", 1))
                    yield return step;
            }
            finally
            {
                oldHeal.Hidden = hidden;
                hero.Descriptor.RemoveFact(required);
            }
            row["wrapperDeniedAfterLoss"] = !child.IsAvailableForCast;
            if (!(bool)row["wrapperDeniedAfterLoss"]) problems.Add("The archived wrapper ignored loss of its own requirement.");
        }

        private IEnumerable<object> ReadSecondaryWrappedHeal(UnitEntityData hero, AbilityData harmPin,
            BlueprintAbilityResource pool, BlueprintAbility originalHarmWrapper, JObject row)
        {
            var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.ApiPairHarm);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.ApiPairHeal);
            var alternate = Blueprint<BlueprintAbility>(TurnChannelFixture.ThirdWrapper);
            var secondary = Blueprint<BlueprintFeature>(TurnChannelFixture.MovedUnlistedHarmSource);
            var requirement = Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission);
            var learnedHeal = hero.Descriptor.Abilities.GetAbility(alternate);
            var learnedHarm = hero.Descriptor.Abilities.GetAbility(originalHarmWrapper);
            var direct = (hero.UISettings.GetSlot(TurnPinSlot + 1, hero) as MechanicActionBarSlotAbility)?.Ability;
            row["directPin"] = direct?.Blueprint.AssetGuid;
            row["secondaryOwned"] = hero.Descriptor.HasFact(secondary);
            row["secondaryHealWrapperActive"] = learnedHeal?.Active == true;
            row["secondaryRequiresItsOwnFact"] = !hero.Descriptor.HasFact(requirement);
            row["originalHealWrapperGone"] = hero.Descriptor.Abilities.GetAbility(heal.Parent)?.Active != true;
            if (direct?.Blueprint.AssetGuid != DeriveWitnessForm(harm, pool, null) ||
                harmPin?.Blueprint.AssetGuid != DeriveWitnessForm(harm, pool, originalHarmWrapper) ||
                learnedHarm?.Active != true || learnedHeal?.Active != true ||
                !(bool)row["secondaryOwned"] || !(bool)row["secondaryRequiresItsOwnFact"] ||
                !(bool)row["originalHealWrapperGone"] || (int)row["uses"] != 3 || ((JArray)row["visible"]).Count != 1)
            {
                problems.Add("The exact original pins, funded pool and independently learned secondary wrapper were not present at entry.");
                yield break;
            }

            var target = SpawnNative(Skeleton, "SecondaryWrappedHealTarget", NearCaster(hero, 3f, 0f));
            yield return null;
            bool hidden = learnedHarm.Hidden;
            Fact held = null;
            try
            {
                learnedHarm.Hidden = true;
                foreach (var step in ObserveDeniedTurn(hero, direct, target, pool, row, "deniedBeforeSecondaryPermission"))
                    yield return step;
                held = hero.Descriptor.AddFact(requirement);
                var choices = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, choices, reselect: true)) yield return step;
                row["secondaryOnlyChoices"] = choices;
                if (choices.Count != 1 || (string)choices[0]["wrapper"] != alternate.AssetGuid)
                    problems.Add("The surviving secondary wrapper did not have its own reachable choice.");
                foreach (var step in CastAndRecordDc(hero, direct, target, EffectiveChannelDc(new AbilityData(learnedHeal.Data, heal)),
                    pool, row, "secondaryWrappedDirectCast", 1)) yield return step;
                learnedHarm.Hidden = hidden;
                var both = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, both, reselect: true)) yield return step;
                row["bothAvailableChoices"] = both;
                if (both.Count != 1) problems.Add("The two acquired payers produced duplicate choices.");
                learnedHarm.Hidden = true;
                hero.Descriptor.RemoveFact(held);
                held = null;
                foreach (var step in ObserveDeniedTurn(hero, direct, target, pool, row, "deniedAfterSecondaryPermissionLoss"))
                    yield return step;
            }
            finally
            {
                learnedHarm.Hidden = hidden;
                if (held != null) hero.Descriptor.RemoveFact(held);
            }
        }

        private IEnumerable<object> ReadSecondaryDirectHeal(UnitEntityData hero, AbilityData child,
            BlueprintAbilityResource pool, BlueprintAbility harmWrapper, JObject row)
        {
            bool prepare = mode == "provider-v22-unlisted-api-secondary-direct-heal-prepare";
            bool rejectedColdReader = mode == "provider-v23-unlisted-api-secondary-direct-heal-rejected-read";
            bool coldReader = rejectedColdReader || mode == "provider-v22-unlisted-api-secondary-direct-heal-read";
            bool acquire = mode == "provider-v22-unlisted-api-secondary-direct-heal-acquire";
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.ApiPairHeal);
            var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.ApiPairHarm);
            var secondary = Blueprint<BlueprintFeature>(TurnChannelFixture.MovedUnlistedHarmSource);
            var permission = Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission);
            var directPin = (hero.UISettings.GetSlot(TurnPinSlot + 1, hero) as MechanicActionBarSlotAbility)?.Ability;
            var learnedHarm = hero.Descriptor.Abilities.GetAbility(harmWrapper);
            var secondaryFact = hero.Descriptor.GetFact(secondary);
            var appliedFacts = AccessTools.Field(typeof(AddFacts), "m_AppliedFacts");
            Ability ReadGrantedHeal(Fact owner)
            {
                var add = owner?.SelectComponents<AddFacts>().SingleOrDefault();
                return add == null ? null : (appliedFacts.GetValue(add) as IEnumerable<Fact>)?.OfType<Ability>()
                    .SingleOrDefault(ability => ability.Blueprint == heal);
            }
            var learnedHeal = ReadGrantedHeal(secondaryFact);
            bool HasActiveHeal() => learnedHeal?.Active == true && hero.Descriptor.Abilities.Enumerable
                .Any(ability => ReferenceEquals(ability, learnedHeal));
            row["directPin"] = directPin?.Blueprint.AssetGuid;
            row["harmPin"] = child?.Blueprint.AssetGuid;
            row["coldSecondaryFactOwned"] = secondaryFact?.Active == true;
            row["coldAppliedHealActive"] = learnedHeal?.Active;
            row["coldExactSecondaryAbilityLearned"] = HasActiveHeal();
            row["coldPaletteHealActive"] = hero.Descriptor.Abilities.GetAbility(heal)?.Active;
            if (coldReader || acquire)
                row["secondaryLifecycleAtEntry"] = TurnChannelFixture.SecondaryHealLifecycle.DeepClone();
            if (coldReader && !rejectedColdReader)
            {
                row["retainedThroughCotwMigration"] = TurnChannelFixture.SecondaryHealLifecycle.Any(entry =>
                    (string)entry["operation"] == "owner-after-post-load" && (bool?)entry["active"] == true &&
                    (bool?)entry["inCollection"] == true) && !TurnChannelFixture.SecondaryHealLifecycle.Any(entry =>
                    (string)entry["operation"] == "deactivate");
                if (!(bool)row["retainedThroughCotwMigration"])
                    problems.Add("The native secondary was not retained through the original cold migration.");
            }
            if (rejectedColdReader)
            {
                var copy = TurnChannelFixture.GhostRequirement;
                row["rejectedRequirementWasExactGuidCopy"] = copy != null && copy != permission && copy.AssetGuid == permission.AssetGuid;
                row["cotwRemovedUnadmittedDirectGrant"] = TurnChannelFixture.SecondaryHealLifecycle.Any(entry =>
                    (string)entry["operation"] == "deactivate" && entry["callers"].Any(frame =>
                        ((string)frame).StartsWith("CallOfTheWild.SaveGameFix", StringComparison.Ordinal)));
                if (!(bool)row["rejectedRequirementWasExactGuidCopy"] || !(bool)row["cotwRemovedUnadmittedDirectGrant"] ||
                    HasActiveHeal() || secondaryFact?.Active != true || (int)row["uses"] != 3 ||
                    directPin?.Blueprint.AssetGuid != DeriveWitnessForm(harm, pool, null) || learnedHarm?.Active != true)
                {
                    problems.Add("The rejected direct edge did not retain the original CotW cleanup or the funded archive.");
                    yield break;
                }

                var denied = SpawnNative(Skeleton, "RejectedColdSecondaryDirectGrant", NearCaster(hero, 3f, 0f));
                yield return null;
                bool wasHidden = learnedHarm.Hidden;
                var heldRequirement = hero.Descriptor.AddFact(permission);
                try
                {
                    learnedHarm.Hidden = true;
                    foreach (var step in ObserveDeniedTurn(hero, directPin, denied, pool, row, "rejectedColdGrantCommand"))
                        yield return step;
                }
                finally
                {
                    learnedHarm.Hidden = wasHidden;
                    hero.Descriptor.RemoveFact(heldRequirement);
                }
                yield break;
            }
            var grant = secondaryFact?.SelectComponents<AddFacts>().SingleOrDefault();
            if ((prepare || acquire) && secondaryFact?.Active == true && grant?.Facts.Contains(heal) == true &&
                directPin?.Blueprint.AssetGuid == DeriveWitnessForm(harm, pool, null) && (int)row["uses"] == 3)
            {
                // Select the real secondary feature through the native fact collection.
                // The original feature remains the pool owner, and these slots are never rewritten.
                hero.Descriptor.RemoveFact(secondaryFact);
                secondaryFact = hero.Descriptor.AddFact(secondary);
                yield return null;
                learnedHeal = ReadGrantedHeal(secondaryFact);
                grant = secondaryFact?.SelectComponents<AddFacts>().SingleOrDefault();
                row["nativeSecondaryAcquired"] = secondaryFact?.Active == true;
                row["originalPinSlotsRetained"] =
                    (hero.UISettings.GetSlot(TurnPinSlot, hero) as MechanicActionBarSlotAbility)?.Ability?.Blueprint == child?.Blueprint &&
                    (hero.UISettings.GetSlot(TurnPinSlot + 1, hero) as MechanicActionBarSlotAbility)?.Ability?.Blueprint == directPin?.Blueprint;
            }
            else if (!prepare && !coldReader && !acquire && !HasActiveHeal() && secondaryFact?.Active == true && grant?.Facts.Contains(heal) == true)
            {
                // Reapply only the owned native grant if save restoration did not learn it.
                // Reapplying the whole feature would run its independent pool component.
                grant.OnFactDeactivate();
                grant.OnFactActivate();
                yield return null;
                learnedHeal = ReadGrantedHeal(secondaryFact);
                row["secondaryReappliedAfterLoad"] = true;
            }
            var applied = grant == null ? null : appliedFacts.GetValue(grant) as IEnumerable<Fact>;
            row["secondaryFactActive"] = secondaryFact?.Active == true;
            row["secondaryDeclaredRoots"] = new JArray(grant?.Facts.Select(fact => fact.AssetGuid) ?? Array.Empty<string>());
            row["secondaryAppliedRoots"] = new JArray(applied?.Select(fact => fact?.Blueprint?.AssetGuid) ?? Array.Empty<string>());
            row["secondaryDirectLearned"] = HasActiveHeal();
            row["secondaryDirectOwned"] = secondaryFact?.Active == true && HasActiveHeal() &&
                grant?.Facts.Contains(heal) == true;
            row["usesAfterSecondaryAcquisition"] = hero.Descriptor.Resources.GetResourceAmount(pool);
            var previousWrapper = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedHealWrapper);
            row["oldHealWrapperGone"] = hero.Descriptor.Abilities.GetAbility(previousWrapper)?.Active != true;
            row["secondaryPermissionInitiallyAbsent"] = !hero.Descriptor.HasFact(permission);
            if (directPin?.Blueprint.AssetGuid != DeriveWitnessForm(harm, pool, null) ||
                child?.Blueprint.AssetGuid != DeriveWitnessForm(harm, pool, harmWrapper) || learnedHarm?.Active != true ||
                !(bool)row["secondaryDirectOwned"] || !(bool)row["oldHealWrapperGone"] ||
                !(bool)row["secondaryPermissionInitiallyAbsent"] || (int)row["uses"] != 3 ||
                (int)row["usesAfterSecondaryAcquisition"] != 3)
            {
                problems.Add("The archived pair did not retain its original actions beside the secondary direct heal acquisition.");
                yield break;
            }
            if (prepare || acquire)
            {
                if ((bool?)row["nativeSecondaryAcquired"] != true || (bool?)row["originalPinSlotsRetained"] != true)
                {
                    problems.Add("The ordinary secondary acquisition did not preserve the two original archived slots.");
                    yield break;
                }
                if (prepare)
                    foreach (var step in WriteNamedTurnSave("kmgturnsecondaryactive", row)) yield return step;
                else row["secondaryLifecycleAfterNativeAcquisition"] = TurnChannelFixture.SecondaryHealLifecycle.DeepClone();
                yield break;
            }

            var target = SpawnNative(Skeleton, "SecondaryDirectHealTarget", NearCaster(hero, 3f, 0f));
            yield return null;
            bool hidden = learnedHarm.Hidden;
            Fact held;
            try
            {
                learnedHarm.Hidden = true;
                held = hero.Descriptor.AddFact(permission);
                try
                {
                    var visible = new JArray();
                    foreach (var step in ObserveTurnChoices(hero, pool, visible, reselect: true)) yield return step;
                    row["secondaryOnlyChoices"] = visible;
                    if (visible.Count != 1 || (string)visible[0]["ability"] != directPin.Blueprint.AssetGuid)
                        problems.Add("The admitted secondary heal did not expose the original shared direct choice.");
                    foreach (var step in CastAndRecordDc(hero, directPin, target, EffectiveChannelDc(learnedHeal.Data),
                        pool, row, "secondaryDirectCast")) yield return step;
                }
                finally { hero.Descriptor.RemoveFact(held); }
                foreach (var step in ObserveDeniedTurn(hero, directPin, target, pool, row, "deniedAfterSecondaryLoss"))
                    yield return step;
            }
            finally { learnedHarm.Hidden = hidden; }

            held = hero.Descriptor.AddFact(permission);
            try
            {
                var both = new JArray();
                var menus = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, both, menus, reselect: true)) yield return step;
                row["bothAvailableChoices"] = both;
                row["bothAvailableMenus"] = menus;
                if (both.Count != 1 || !child.IsAvailableForCast || !directPin.IsAvailableForCast)
                    problems.Add("Restoring both legitimate payers did not leave exactly one current Turn choice.");
            }
            finally { hero.Descriptor.RemoveFact(held); }
        }

        private static BlueprintFeature NativePaladinExtraFeat()
        {
            var cotw = AppDomain.CurrentDomain.GetAssemblies().Single(assembly => assembly.GetName().Name == "CallOfTheWild");
            return (BlueprintFeature)SafeTypes(cotw).Select(type => type.GetField("paladin_channel_extra", Any))
                .First(field => field != null).GetValue(null);
        }
    }
}
