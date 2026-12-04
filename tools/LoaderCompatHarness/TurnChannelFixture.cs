using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Enums;
using Kingmaker.Localization;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.Alignments;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal static partial class TurnChannelFixture
    {
        internal const string ValidFeature = "a808ba204ce14223a61cc7fd70c2228c";
        internal const string InvalidFeature = "4b98d1b920694bbc8facac9e20a13ad4";
        internal const string Permission = "5e6256a9489c4f878fc6def50c09a2bb";
        internal const string Discount = "2c8cafabff664e96869d20fb363fe69e";
        internal const string Ability = "e42e33f41a7648aa9e8b63f0634d96be";
        internal const string Resource = "40d91cddb6814b4e9510e8d0bd9cc761";

        internal const string Conditional = "17eab56c51e34c99a605f3d9262221c8";
        internal const string AliasFeature = "5a3e13f183cb4b1ea94a966103956477";
        internal const string RequireA = "b5196e4578684f349d5a82742f868793";
        internal const string RequireB = "93656305ad7042a6b26c75d3c534da32";
        internal const string Wrapper = "9ccd6523bff549e1866ca692fa2e52b0";
        internal const string ShipCost = "36a7432083174cf98c794f0b8624c0e8";
        internal const string HealAlias = "eb41f28376e84362a9b6617f58d3951a";
        internal const string OracleHeal = "993d03a1c8b84a0c8d1ce3ee4c375a1e";
        internal const string ClericHealAlias = "4567357ca1294699becc1af546a17093";
        internal const string ClericDirectGrant = "80fea41495c04a00afad50cb27099dbe";
        internal const string ClericHarm = "279447a6bf2d3544d93a0a39c3b8e91d";
        internal const string ClericHeal = "f5fc9a1a2a3c1a946a31b320d1dd31b2";
        internal const string EarthFeature = "f83b1d0f287747ed8104260084b94cda";

        internal const string SharedGrant = "97260196b9ab4c9c8e608015dbaad5fc";
        internal const string DirectLateGrant = "380da356ca9c4ffc9e1845292f95fda7";
        internal const string ExtraSecondary = "51fc367ae94347cea9f4920cb3be5b05";
        internal const string AlternateCost = "91ebc954e71545278c0a9f6ac39b339e";
        internal const string UngrantedWrapper = "5feb077d2e224e4baa9a78e4f75d8429";
        internal const string AddedOracleHarm = "90c55362f15d41d8845f65eaf01b2429";
        internal const string AddedOraclePermission = "72a694bde87a450dbd694c77d4620959";
        internal const string PaladinExtraHeal = "f90d7ae6ed8b480cb72a93689bb8d88d";
        internal const string BrokenExtraHarmGrant = "2106735e9a304742b4ab23c8693929b1";
        internal const string MovedPaladinPool = "11dba14ba05746e48b59773e57eaaa5c";
        internal const string MovedPaladinPoolGrant = "522bc7448fb446e59587bd70989119f2";
        internal const string ClericAcquiredConflictKey = "KMG_TurnUndead_Cleric_Ability.Acquired.Description";
        internal const string ForeignAcquiredText = "round-six foreign acquired description";
        internal const string ExternalSecondAbility = "d25428a81d6541029485909349ed95f9";
        internal const string ExternalSecondPool = "690b4aad191644e992fdf0ccc215af09";
        internal const string ReplacementWrapper = "e9cd4baeabcf41f986ab55ab9638537f";
        internal const string PaladinDonor = "4937473d1cfd7774a979b625fb833b47";
        internal const string AntipaladinDonor = "8ea5dcf34e804f0faef4a67a111e3b1f";
        internal const string ExtraDonor = "c2d7e09fb9484d09932e62b6ed8339d1";
        internal const string PaladinSource = "cb6d55dda5ab906459d18a435994a760";
        internal const string ClericSource = "a79013ff4bcd4864cb669622a29ddafb";
        internal const string AntipaladinSource = "c9981441b724487da6427923ca4d02aa";
        internal const string WarpriestFervorDonor = "a3a954850142480d843e650d578ff210";
        internal const string WarpriestExtraDonor = "2f22717ec541494aa20cebc6ef6a4e89";

        private static bool sharedGrant, extraSecondary, stockHeal, ambiguousWrapper, variedPrices, noVerifiedParent, brokenOrdinary;

        internal const string UnregisteredCloneGrant = "2c91753339164cca87745eecb7d3336c";
        internal const string ShamanIndependentDonor = "18253f35df714fd489d69f2441fadcfa";
        internal const string ShamanIndependentPermission = "7a464f167164457b88e63929b2a5e60e";
        internal static BlueprintUnitFact OrdinaryCollisionOccupant { get; private set; }
        internal static Sprite OrdinaryCollisionIcon { get; private set; }
        private static bool cloneFirst, shamanThird, redundantCleric, wrongTypeOccupant;
        private static bool checkConditional;
        private static bool addAlias;
        private static bool useWrapper;
        private static string installedDc;
        private static bool lateWrapper;
        private static bool overriddenPayment, visibleDenied, ungrantedParent, affordableAliases, pairedRegistry,
            externalPools, stockWithoutHarm, fixedExtraPrice, secondWrapperGrant, extraHealWithoutHarm,
            movedPaladinPool, conflictingClericText;

        internal static void Install(HarmonyInstance harmony, HarnessRequest request)
        {
            roundEightMode = request.Steps.Select(step => step.Match).FirstOrDefault(match =>
                match?.StartsWith("provider-v8-", StringComparison.Ordinal) == true);
            cloneFirst = request.Steps.Any(step => step.Match == "provider-clone-admission");
            shamanThird = request.Steps.Any(step => step.Match == "provider-shaman-heal-pin-third");
            redundantCleric = request.Steps.Any(step => step.Match == "provider-cleric-direct-pin-redundant");
            wrongTypeOccupant = request.Steps.Any(step => step.Match == "provider-ordinary-wrong-type-collision");
            checkConditional = request.Steps.Any(step => step.Match == "provider-conditional");
            addAlias = request.Steps.Any(step => step.Match == "provider-alias" || step.Match == "provider-alias-reload");
            visibleDenied = request.Steps.Any(step => step.Match == "provider-visible-alternate");
            lateWrapper = visibleDenied || request.Steps.Any(step => step.Match == "provider-late-wrapper");
            secondWrapperGrant = request.Steps.Any(step => step.Match == "provider-alias-second-wrapper");
            ungrantedParent = secondWrapperGrant || request.Steps.Any(step =>
                step.Match == "provider-alias-ungranted-parent" || step.Match == "provider-alias-second-removed");
            extraHealWithoutHarm = request.Steps.Any(step => step.Match == "provider-extra-heal-without-harm");
            movedPaladinPool = request.Steps.Any(step => step.Match == "provider-shipped-pool");
            conflictingClericText = request.Steps.Any(step => step.Match == "provider-conflicting-cleric-text");
            affordableAliases = request.Steps.Any(step => step.Match == "provider-affordable-aliases");
            pairedRegistry = request.Steps.Any(step => step.Match == "provider-paired-registry-reload");
            externalPools = request.Steps.Any(step => step.Match == "provider-external-pools");
            stockWithoutHarm = request.Steps.Any(step => step.Match == "provider-stock-heal-no-harm");
            fixedExtraPrice = request.Steps.Any(step => step.Match == "provider-extra-fixed-two");
            overriddenPayment = request.Steps.Any(step => step.Match == "provider-override-payment");
            useWrapper = lateWrapper || roundEightMode == "provider-v8-wrapper-clone" ||
                request.Steps.Any(step => step.Match?.StartsWith("provider-alias", StringComparison.Ordinal) == true);
            bool installProviders = checkConditional || useWrapper || overriddenPayment || externalPools || cloneFirst || request.Steps.Any(step =>
                step.Match == "provider-extension" || step.Match == "provider-menu" || step.Match == "provider-favored-dc");
            MethodInfo load = AccessTools.Method(typeof(LibraryScriptableObject), "LoadDictionary");
            roundNineMode = request.Steps.Select(step => step.Match).FirstOrDefault(match =>
                match?.StartsWith("provider-v9-", StringComparison.Ordinal) == true);
            if (roundNineMode != null && roundNineMode != "provider-v9-private-edges" && roundNineMode != "provider-v9-fatal-text")
                harmony.Patch(load, postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(InstallRoundNine)))
                    { prioritiy = Priority.Last });
            roundTenMode = request.Steps.Select(step => step.Match).FirstOrDefault(match =>
                match?.StartsWith("provider-v10-", StringComparison.Ordinal) == true);
            if (roundTenMode != null && roundTenMode != "provider-v10-private")
                harmony.Patch(load, postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(InstallRoundTen)))
                    { prioritiy = Priority.Last });
            roundElevenMode = request.Steps.Select(step => step.Match).FirstOrDefault(match =>
                match?.StartsWith("provider-v11-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v12-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v13-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v14-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v15-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v16-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v17-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v18-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v19-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v20-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v21-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v22-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v23-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v24-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v25-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v26-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v27-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v28-", StringComparison.Ordinal) == true ||
                match?.StartsWith("provider-v29-", StringComparison.Ordinal) == true);
            if (roundElevenMode != null && roundElevenMode != "provider-v11-private")
                harmony.Patch(load, postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(InstallRoundEleven)))
                    { prioritiy = Priority.Last });
            if (roundElevenMode?.StartsWith("provider-v27-", StringComparison.Ordinal) == true ||
                roundElevenMode?.StartsWith("provider-v28-", StringComparison.Ordinal) == true ||
                roundElevenMode?.StartsWith("provider-v29-", StringComparison.Ordinal) == true)
                WatchSavedTurnState(harmony);
            if (roundElevenMode == "provider-v22-unlisted-api-secondary-direct-heal-acquire" ||
                roundElevenMode == "provider-v22-unlisted-api-secondary-direct-heal-read" ||
                roundElevenMode == "provider-v23-unlisted-api-secondary-direct-heal-rejected-read")
                WatchSecondaryHealLifecycle(harmony);
            if (roundEightMode != null && roundEightMode != "provider-v8-base-text" && roundEightMode != "provider-v8-wrapper-clone")
                harmony.Patch(load, postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(InstallRoundEight)))
                    { prioritiy = Priority.Last });
            if (shamanThird || redundantCleric || wrongTypeOccupant ||
                request.Steps.Any(step => step.Match == "provider-ordinary-direct-collision"))
                harmony.Patch(load, postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(AddRoundSevenContract)))
                    { prioritiy = Priority.Last });
            if (installProviders)
                harmony.Patch(load, postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(AddProviders)))
                    { prioritiy = Priority.Last });
            if (affordableAliases || request.Steps.Any(step => step.Match == "provider-heal-alias"))
                harmony.Patch(load, postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(AddHealAlias)))
                    { prioritiy = Priority.Last });
            if (request.Steps.Any(step => step.Match == "provider-shipped-alias"))
                harmony.Patch(load, postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(AddShippedAliases)))
                    { prioritiy = Priority.Last });
            if (request.Steps.Any(step => step.Match == "provider-extra-missing-menu"))
                harmony.Patch(load, postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(RemoveExtraVariant)))
                    { prioritiy = Priority.Last });
            sharedGrant = request.Steps.Any(step => step.Match == "provider-shared-pin-added");
            brokenOrdinary = request.Steps.Any(step => step.Match == "provider-extra-broken-ordinary");
            extraSecondary = fixedExtraPrice || brokenOrdinary || request.Steps.Any(step => step.Match == "provider-extra-secondary");
            stockHeal = stockWithoutHarm || request.Steps.Any(step => step.Match == "provider-stock-heal");
            ambiguousWrapper = request.Steps.Any(step => step.Match == "provider-wrapper-replaced" ||
                step.Match == "provider-wrapper-ambiguous" || step.Match == "provider-v10-unplaced-pin-read");
            variedPrices = request.Steps.Any(step => step.Match == "provider-variable-labels");
            if (sharedGrant || extraSecondary || stockHeal || ambiguousWrapper || variedPrices || pairedRegistry ||
                extraHealWithoutHarm || movedPaladinPool || conflictingClericText)
            {
                noVerifiedParent = request.Steps.Any(step => step.Match == "provider-wrapper-ambiguous" || step.Match == "provider-v10-unplaced-pin-read");
                harmony.Patch(load, postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(AddRoundFourContracts)))
                    { prioritiy = Priority.Last });
            }
            installedDc = request.Steps.FirstOrDefault(step => step.Match == "provider-installed-dc" ||
                step.Match == "provider-installed-cotw-dc" || step.Match == "provider-shipped-cost" ||
                step.Match == "provider-empyreal-dc" || step.Match == "provider-modified-tooltip")?.Match;
            if (installedDc != null)
                harmony.Patch(load, postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(InstallCalculator)))
                    { prioritiy = Priority.Last });
        }

        private static void AddRoundSevenContract(LibraryScriptableObject __instance)
        {
            if (shamanThird)
            {
                if (!__instance.BlueprintsByAssetId.ContainsKey(ShamanIndependentDonor))
                    AddIndependentRegistryDonor(__instance, "c1f06365791c4aa9a7481ea1253efaab",
                        "708b7f1172bd48aca05454a9791447b3", ShamanIndependentDonor, ShamanIndependentPermission);
                return;
            }
            if (redundantCleric)
            {
                RegisterProvider((BlueprintFeature)__instance.BlueprintsByAssetId[ClericSource],
                    (BlueprintAbility)__instance.BlueprintsByAssetId[ClericHeal]);
                return;
            }
            const string releasedDirect = "8ec33a2aab964efc8b02448c2a3257c0";
            if (__instance.BlueprintsByAssetId.ContainsKey(releasedDirect)) return;
            var spell = (BlueprintAbility)__instance.BlueprintsByAssetId[ClericHarm];
            OrdinaryCollisionOccupant = wrongTypeOccupant
                ? (BlueprintUnitFact)Add(__instance, UnityEngine.Object.Instantiate(
                    (BlueprintFeature)__instance.BlueprintsByAssetId[ClericSource]), releasedDirect)
                : Add(__instance, UnityEngine.Object.Instantiate(spell), releasedDirect);
            OrdinaryCollisionIcon = OrdinaryCollisionOccupant.Icon;
        }

        private static void AddRoundFourContracts(LibraryScriptableObject __instance)
        {
            BlueprintAbility Ability(string id) => (BlueprintAbility)__instance.BlueprintsByAssetId[id];
            BlueprintFeature Feature(string id) => (BlueprintFeature)__instance.BlueprintsByAssetId[id];
            if (sharedGrant && !__instance.BlueprintsByAssetId.ContainsKey(SharedGrant))
            {
                var paladin = Ability(PaladinDonor);
                var antipaladin = Ability(AntipaladinDonor);
                AddGrant(__instance, SharedGrant, Feature(PaladinSource), paladin, antipaladin);
            }
            if (extraSecondary && !__instance.BlueprintsByAssetId.ContainsKey(ExtraSecondary))
            {
                var extra = Ability(ExtraDonor);
                var paladin = Ability(PaladinDonor);
                if (fixedExtraPrice)
                {
                    foreach (var variation in new[] { extra, Ability("f90d7ae6ed8b480cb72a93689bb8d88d") })
                        variation.GetComponent<AbilityResourceLogic>().Amount = 2;
                }
                else if (brokenOrdinary)
                    paladin.ComponentsArray = paladin.ComponentsArray.Where(component => !(component is AbilityResourceLogic)).ToArray();
                else
                {
                    var original = extra.GetComponent<AbilityResourceLogic>();
                    var payment = ScriptableObject.CreateInstance<FixtureOneUsePayment>();
                    payment.name = "$FixtureOneUseExtraPayment";
                    payment.RequiredResource = original.RequiredResource;
                    payment.IsSpendResource = true;
                    payment.Amount = 0;
                    var fx = UnityEngine.Object.Instantiate(extra.GetComponents<AbilitySpawnFx>().First());
                    fx.name = "$FixtureSecondSpawnFx";
                    extra.ComponentsArray = extra.ComponentsArray.Where(component => component != original)
                        .Concat(new BlueprintComponent[] { payment, fx }).ToArray();
                    var alignment = UnityEngine.Object.Instantiate(paladin.GetComponents<AbilityCasterAlignment>().First());
                    alignment.name = "$FixtureSecondAlignment";
                    alignment.Alignment = (AlignmentMaskType)7; // Lawful, neutral and chaotic good.
                    paladin.ComponentsArray = paladin.ComponentsArray.Concat(new BlueprintComponent[] { alignment }).ToArray();
                }
                AddGrant(__instance, ExtraSecondary, Feature(PaladinSource), extra);
                var malformed = Add(__instance, UnityEngine.Object.Instantiate(extra), "302c6ae6b11e47ebbb0634bfc31b6769");
                var cleric = Ability(ClericHarm);
                var badPayment = ScriptableObject.CreateInstance<AbilityResourceLogic>();
                badPayment.name = "$FixtureMissingCustomCalculator";
                badPayment.RequiredResource = cleric.GetComponent<AbilityResourceLogic>().RequiredResource;
                badPayment.IsSpendResource = badPayment.CostIsCustom = true;
                badPayment.Amount = 1;
                malformed.Parent = null;
                malformed.ComponentsArray = malformed.ComponentsArray.Where(value => !(value is AbilityResourceLogic))
                    .Concat(new BlueprintComponent[] { badPayment }).ToArray();
                var clericAlias = AddGrant(__instance, ClericDirectGrant, Feature(ClericSource), cleric, malformed);
                RegisterProvider(clericAlias, malformed);
            }
            if (extraHealWithoutHarm && !__instance.BlueprintsByAssetId.ContainsKey(ExtraSecondary))
            {
                var harm = Ability(ExtraDonor);
                harm.ComponentsArray = harm.ComponentsArray.Where(value => !(value is AbilityResourceLogic)).ToArray();
                AddGrant(__instance, ExtraSecondary, Feature(PaladinSource), Ability(PaladinExtraHeal));
                AddGrant(__instance, BrokenExtraHarmGrant, Feature(PaladinSource), harm);
            }
            if (movedPaladinPool && !__instance.BlueprintsByAssetId.ContainsKey(MovedPaladinPool))
            {
                var donor = Ability(PaladinDonor);
                var originalPool = donor.GetComponent<AbilityResourceLogic>().RequiredResource;
                var pool = Add(__instance, UnityEngine.Object.Instantiate(originalPool), MovedPaladinPool);
                pool.name = "HarborMercyCharge";
                pool.LocalizedName = new LocalizedString(); // Unnamed, but non-null as the engine requires.
                var heal = Ability("6670f0f21a1d7f04db2b8b115e8e6abf");
                foreach (var channel in new[] { donor, heal })
                {
                    var payment = channel.GetComponent<AbilityResourceLogic>();
                    payment.RequiredResource = pool;
                    payment.Amount = 2;
                }
                var funding = AddGrant(__instance, MovedPaladinPoolGrant, Feature(PaladinSource), donor);
                var stock = ScriptableObject.CreateInstance<AddAbilityResources>();
                stock.name = "$FixtureStockLayOnHands";
                stock.Resource = originalPool;
                stock.RestoreAmount = true;
                funding.ComponentsArray = funding.ComponentsArray.Concat(new BlueprintComponent[] { stock }).ToArray();
            }
            if (conflictingClericText && !__instance.BlueprintsByAssetId.ContainsKey(ClericHealAlias))
            {
                var heal = Ability(ClericHeal);
                heal.GetComponent<AbilityResourceLogic>().Amount = 2;
                AddGrant(__instance, ClericHealAlias, Feature(ClericSource), heal);
                Kingmaker.Localization.LocalizationManager.CurrentPack.Strings[ClericAcquiredConflictKey] = ForeignAcquiredText;
                Kingmaker.Localization.LocalizationManager.CurrentPackFast.Strings[ClericAcquiredConflictKey] = ForeignAcquiredText;
            }
            if (stockHeal && !__instance.BlueprintsByAssetId.ContainsKey(ClericHealAlias))
            {
                var heal = Ability(ClericHeal);
                heal.ComponentsArray = heal.ComponentsArray.Where(value => !(value is ContextAbilityParamsCalculator)).ToArray();
                var harm = Ability(ClericHarm);
                if (stockWithoutHarm)
                    harm.ComponentsArray = harm.ComponentsArray.Where(value => !(value is AbilityResourceLogic)).ToArray();
                else
                {
                    var calculator = ScriptableObject.CreateInstance<ContextCalculateAbilityParamsBasedOnClass>();
                    calculator.name = "$FixtureFighterWisdomHarm";
                    calculator.CharacterClass = (BlueprintCharacterClass)__instance.BlueprintsByAssetId["48ac8db94d5de7645906c7d0ad3bcfbd"];
                    calculator.StatType = Kingmaker.EntitySystem.Stats.StatType.Wisdom;
                    harm.ComponentsArray = harm.ComponentsArray.Where(value => !(value is ContextAbilityParamsCalculator))
                        .Concat(new BlueprintComponent[] { calculator }).ToArray();
                }
                AddGrant(__instance, ClericHealAlias, Feature(ClericSource), heal);
            }
            if (ambiguousWrapper && !__instance.BlueprintsByAssetId.ContainsKey(ReplacementWrapper))
            {
                var harm = Ability(ClericHarm);
                var old = harm.Parent;
                var replacement = Add(__instance, UnityEngine.Object.Instantiate(old), ReplacementWrapper);
                var variants = UnityEngine.Object.Instantiate(old.GetComponent<AbilityVariants>());
                replacement.ComponentsArray = old.ComponentsArray.Select(value => value is AbilityVariants ? variants : value).ToArray();
                var source = Feature(ClericSource);
                var extraGrant = ScriptableObject.CreateInstance<AddFacts>();
                extraGrant.name = "$FixtureReplacementChannelGrant";
                extraGrant.Facts = new BlueprintUnitFact[] { replacement };
                source.ComponentsArray = source.ComponentsArray.Concat(new BlueprintComponent[] { extraGrant }).ToArray();
                harm.Parent = noVerifiedParent ? null : replacement;
            }
            if (pairedRegistry && !__instance.BlueprintsByAssetId.ContainsKey(AddedOracleHarm))
                AddIndependentRegistryDonor(__instance, "0013d37dd8b247b496cfe4c5853e4cf6",
                    "98382c1e21e1444b9c5274f86a5d0ad4", AddedOracleHarm, AddedOraclePermission);
            if (variedPrices)
            {
                var high = __instance.BlueprintsByAssetId.TryGetValue(AlternateCost, out var existing)
                    ? (BlueprintFeature)existing : Add(__instance, ScriptableObject.CreateInstance<BlueprintFeature>(), AlternateCost);
                foreach (string id in new[] { WarpriestFervorDonor, WarpriestExtraDonor })
                {
                    var payment = Ability(id).GetComponent<AbilityResourceLogic>();
                    payment.ResourceCostIncreasingFacts = new List<BlueprintUnitFact> { high };
                }
            }
        }

        private static void AddIndependentRegistryDonor(LibraryScriptableObject library,
            string harmId, string sourceId, string independentId, string permissionId,
            bool registryPermission = false, bool rejectedRegistryPermission = false, bool wrapped = false,
            bool wrapperPermission = false, BlueprintAbility sharedWrapper = null, bool coGranted = false,
            bool unrestricted = false, bool visibilityOnDonor = false)
        {
            var original = (BlueprintAbility)library.BlueprintsByAssetId[harmId];
            var source = (BlueprintFeature)library.BlueprintsByAssetId[sourceId];
            var donor = Add(library, UnityEngine.Object.Instantiate(original), independentId);
            donor.Parent = sharedWrapper ?? (wrapped ? CloneWrapper(library, original.Parent, donor, ThirdWrapper) : null);
            var permission = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), permissionId);
            if (visibilityOnDonor || wrapperPermission)
                AddChannelVisibilityRequirement(visibilityOnDonor ? donor : donor.Parent, permission);
            else if (!registryPermission && !unrestricted)
            {
                var gate = ScriptableObject.CreateInstance<AbilityCasterHasFacts>();
                gate.name = "$FixtureIndependentCasterPermission";
                gate.Facts = new BlueprintUnitFact[] { permission };
                var show = ScriptableObject.CreateInstance<AbilityShowIfCasterHasFact>();
                show.name = "$FixtureIndependentCasterVisibility";
                show.UnitFact = permission;
                donor.ComponentsArray = donor.ComponentsArray.Concat(new BlueprintComponent[] { gate, show }).ToArray();
            }
            var root = donor.Parent ?? donor;
            if (coGranted)
            {
                var grant = source.GetComponents<AddFacts>().Single(component =>
                    component.Facts.Contains((BlueprintUnitFact)library.BlueprintsByAssetId[UnlistedHealWrapper]));
                grant.Facts = grant.Facts.Concat(new BlueprintUnitFact[] { root }).ToArray();
            }
            else if (sharedWrapper == null)
            {
                var grant = ScriptableObject.CreateInstance<AddFacts>();
                grant.name = "$FixtureIndependentChannelGrant";
                grant.Facts = new BlueprintUnitFact[] { root };
                source.ComponentsArray = source.ComponentsArray.Concat(new BlueprintComponent[] { grant }).ToArray();
            }
            else
            {
                var variants = sharedWrapper.GetComponent<AbilityVariants>();
                variants.Variants = variants.Variants.Concat(new[] { donor }).ToArray();
            }

            var engine = AppDomain.CurrentDomain.GetAssemblies().Single(value => value.GetName().Name == "CallOfTheWild")
                .GetType("CallOfTheWild.ChannelEnergyEngine", true);
            var registry = (IList)AccessTools.Field(engine, "channel_entires").GetValue(null);
            var entry = registry.Cast<object>().Single(value => ReferenceEquals(AccessTools.Field(value.GetType(), "ability").GetValue(value), original) &&
                AccessTools.Field(value.GetType(), "channel_type").GetValue(value).ToString() == "PositiveHarm");
            var copy = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(entry, null);
            AccessTools.Field(copy.GetType(), "ability").SetValue(copy, donor);
            AccessTools.Field(copy.GetType(), "base_ability").SetValue(copy, root);
            if (registryPermission)
            {
                if (rejectedRegistryPermission)
                {
                    GhostRequirement = UnityEngine.Object.Instantiate(permission);
                    AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(GhostRequirement, permission.AssetGuid);
                    permission = GhostRequirement;
                }
                AccessTools.Field(copy.GetType(), "required_facts").SetValue(copy, new BlueprintUnitFact[] { permission });
            }
            registry.Add(copy);
        }

        private static BlueprintFeature AddGrant(LibraryScriptableObject library, string id, BlueprintFeature template,
            params BlueprintAbility[] abilities)
        {
            var source = Add(library, UnityEngine.Object.Instantiate(template), id);
            source.IsClassFeature = false;
            var grant = ScriptableObject.CreateInstance<AddFacts>();
            grant.name = "$FixtureGrant_" + id;
            grant.Facts = abilities;
            var payment = abilities.Select(ability => ability.GetComponent<AbilityResourceLogic>())
                .FirstOrDefault(logic => logic != null);
            if (payment == null)
            {
                source.ComponentsArray = new BlueprintComponent[] { grant };
                return source;
            }
            var pool = ScriptableObject.CreateInstance<AddAbilityResources>();
            pool.name = "$FixturePool_" + id;
            pool.Resource = payment.RequiredResource;
            pool.RestoreAmount = true;
            source.ComponentsArray = new BlueprintComponent[] { grant, pool };
            return source;
        }

        private static void RegisterProvider(BlueprintFeature source, BlueprintAbility channel)
        {
            ProductProbes.Entry().Assembly.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadChannelProviders", true)
                .GetMethod("Register", BindingFlags.Public | BindingFlags.Static)
                .Invoke(null, new object[] { source, channel, Array.Empty<BlueprintUnitFact>() });
        }

        private static void RemoveExtraVariant(LibraryScriptableObject __instance)
        {
            var wrapper = (BlueprintAbility)__instance.BlueprintsByAssetId["8704cf08891447819530919ec97f9187"];
            var extra = (BlueprintAbility)__instance.BlueprintsByAssetId["c2d7e09fb9484d09932e62b6ed8339d1"];
            var variants = wrapper.GetComponent<AbilityVariants>();
            if (variants.Variants.Contains(extra)) variants.Variants = variants.Variants.Where(value => value != extra).ToArray();
        }

        private static void AddShippedAliases(LibraryScriptableObject __instance)
        {
            if (__instance.BlueprintsByAssetId.ContainsKey(ClericHealAlias)) return;
            var registration = ProductProbes.Entry().Assembly.GetType(
                "KingmakerGunslinger.TurnUndead.TurnUndeadChannelProviders", true)
                .GetMethod("Register", BindingFlags.Public | BindingFlags.Static);
            foreach (var pair in new[] { (Id: ClericHealAlias, Donor: ClericHeal), (Id: ClericDirectGrant, Donor: ClericHarm) })
            {
                var channel = (BlueprintAbility)__instance.BlueprintsByAssetId[pair.Donor];
                var template = (BlueprintFeature)__instance.BlueprintsByAssetId["a79013ff4bcd4864cb669622a29ddafb"];
                var source = Add(__instance, UnityEngine.Object.Instantiate(template), pair.Id);
                source.IsClassFeature = false;
                var grant = ScriptableObject.CreateInstance<AddFacts>();
                grant.name = "$FixtureClericSecondaryGrant";
                grant.Facts = new BlueprintUnitFact[] { channel };
                var pool = ScriptableObject.CreateInstance<AddAbilityResources>();
                pool.name = "$FixtureClericSecondaryPool";
                pool.Resource = channel.GetComponent<AbilityResourceLogic>().RequiredResource;
                pool.RestoreAmount = true;
                source.ComponentsArray = new BlueprintComponent[] { grant, pool };
                if (pair.Id == ClericHealAlias)
                    registration.Invoke(null, new object[] { source, channel, Array.Empty<BlueprintUnitFact>() });
            }
            var earth = (BlueprintFeature)__instance.BlueprintsByAssetId[EarthFeature];
            var earthHarm = (BlueprintAbility)__instance.BlueprintsByAssetId["f1cf7fb96724480bbfc9b1d1c5ba0097"];
            registration.Invoke(null, new object[] { earth, earthHarm, Array.Empty<BlueprintUnitFact>() });
        }

        private static void AddHealAlias(LibraryScriptableObject __instance)
        {
            if (__instance.BlueprintsByAssetId.ContainsKey(HealAlias)) return;
            var heal = (BlueprintAbility)__instance.BlueprintsByAssetId[OracleHeal];
            var higherCost = __instance.BlueprintsByAssetId.TryGetValue(AlternateCost, out var existing)
                ? (BlueprintFeature)existing : Add(__instance, ScriptableObject.CreateInstance<BlueprintFeature>(), AlternateCost);
            if (affordableAliases)
                ((BlueprintAbility)__instance.BlueprintsByAssetId["0013d37dd8b247b496cfe4c5853e4cf6"])
                    .GetComponent<AbilityResourceLogic>().Amount = 2;
            else heal.GetComponent<AbilityResourceLogic>().ResourceCostIncreasingFacts = new List<BlueprintUnitFact> { higherCost };
            var originalCalculator = heal.GetComponents<ContextAbilityParamsCalculator>().Single();
            var calculator = UnityEngine.Object.Instantiate(originalCalculator);
            AccessTools.Field(calculator.GetType(), "StatType").SetValue(calculator, Kingmaker.EntitySystem.Stats.StatType.Wisdom);
            heal.ComponentsArray = heal.ComponentsArray.Select(value => value == originalCalculator ? calculator : value).ToArray();
            var original = (BlueprintFeature)__instance.BlueprintsByAssetId["98382c1e21e1444b9c5274f86a5d0ad4"];
            var alias = Add(__instance, UnityEngine.Object.Instantiate(original), HealAlias);
            var grant = ScriptableObject.CreateInstance<AddFacts>();
            grant.name = "$FixtureOracleHealAliasGrant";
            grant.Facts = new BlueprintUnitFact[] { heal.Parent ?? heal };
            var pool = ScriptableObject.CreateInstance<AddAbilityResources>();
            pool.name = "$FixtureOracleHealAliasPool";
            pool.Resource = heal.GetComponent<AbilityResourceLogic>().RequiredResource;
            pool.RestoreAmount = true;
            alias.ComponentsArray = new BlueprintComponent[] { grant, pool };
            ProductProbes.Entry().Assembly
                .GetType("KingmakerGunslinger.TurnUndead.TurnUndeadChannelProviders", true)
                .GetMethod("Register", BindingFlags.Public | BindingFlags.Static)
                .Invoke(null, new object[] { alias, heal, Array.Empty<BlueprintUnitFact>() });
        }

        private static void InstallCalculator(LibraryScriptableObject __instance)
        {
            var donor = (BlueprintAbility)__instance.BlueprintsByAssetId[installedDc == "provider-empyreal-dc" ?
                "e1536ee240c5d4141bf9f9485a665128" : "279447a6bf2d3544d93a0a39c3b8e91d"];
            var fighter = (BlueprintCharacterClass)__instance.BlueprintsByAssetId["48ac8db94d5de7645906c7d0ad3bcfbd"];
            if (installedDc == "provider-empyreal-dc")
            {
                var progression = donor.GetComponents<ContextAbilityParamsCalculator>().Single();
                var classes = AccessTools.Field(progression.GetType(), "CharacterClasses");
                classes.SetValue(progression, ((BlueprintCharacterClass[])classes.GetValue(progression))
                    .Concat(new[] { fighter }).ToArray());
                return;
            }
            if (installedDc == "provider-shipped-cost")
            {
                donor.GetComponent<AbilityResourceLogic>().Amount = 2;
                return;
            }
            var higherCost = Add(__instance, ScriptableObject.CreateInstance<BlueprintFeature>(), ShipCost);
            var payment = UnityEngine.Object.Instantiate(donor.GetComponent<AbilityResourceLogic>());
            payment.ResourceCostIncreasingFacts = new List<BlueprintUnitFact> { higherCost };
            donor.ComponentsArray = donor.ComponentsArray.Select(component => component is AbilityResourceLogic ? payment : component).ToArray();
            var original = donor.GetComponents<ContextAbilityParamsCalculator>().Single();
            if (installedDc == "provider-installed-cotw-dc")
            {
                AccessTools.Field(original.GetType(), "CharacterClasses").SetValue(original, new[] { fighter });
                AccessTools.Field(original.GetType(), "StatType").SetValue(original, Kingmaker.EntitySystem.Stats.StatType.Wisdom);
                return;
            }
            var calculator = ScriptableObject.CreateInstance<ContextCalculateAbilityParamsBasedOnClass>();
            calculator.name = original.name;
            calculator.CharacterClass = fighter;
            calculator.StatType = Kingmaker.EntitySystem.Stats.StatType.Wisdom;
            donor.ComponentsArray = donor.ComponentsArray.Select(component => component == original ? calculator : component).ToArray();
        }

        private static void AddProviders(LibraryScriptableObject __instance)
        {
            if (__instance.BlueprintsByAssetId.ContainsKey(ValidFeature)) return;
            var oracle = (BlueprintAbility)__instance.BlueprintsByAssetId["0013d37dd8b247b496cfe4c5853e4cf6"];
            var original = (BlueprintFeature)__instance.BlueprintsByAssetId["98382c1e21e1444b9c5274f86a5d0ad4"];
            var sourceResource = oracle.GetComponent<AbilityResourceLogic>().RequiredResource;
            var pool = Add(__instance, UnityEngine.Object.Instantiate(sourceResource), Resource);
            var permit = Add(__instance, ScriptableObject.CreateInstance<BlueprintFeature>(), Permission);
            var discount = Add(__instance, ScriptableObject.CreateInstance<BlueprintFeature>(), Discount);
            var payer = overriddenPayment ? ScriptableObject.CreateInstance<FixtureOverriddenChannelPayment>() :
                ScriptableObject.CreateInstance<AbilityResourceLogic>();
            payer.name = "$FixtureChannelPayment";
            payer.RequiredResource = pool;
            payer.Amount = overriddenPayment ? 0 : 2;
            payer.IsSpendResource = true;
            payer.CostIsCustom = !overriddenPayment;
            var cost = ScriptableObject.CreateInstance<FixtureChannelCost>();
            cost.name = "$FixtureChannelCost";
            cost.Discount = discount;
            var checker = ScriptableObject.CreateInstance<AbilityCasterHasFacts>();
            checker.name = "$FixtureChannelCheck";
            checker.Facts = new BlueprintUnitFact[] { permit };
            var burst = UnityEngine.Object.Instantiate(oracle.GetComponent<AbilityTargetsAround>());
            AccessTools.Field(typeof(AbilityTargetsAround), "m_Radius").SetValue(burst, new Feet(5));
            var ability = Add(__instance, UnityEngine.Object.Instantiate(oracle), Ability);
            ability.Parent = null;
            ability.SetIsFullRoundAction(true);
            ability.ComponentsArray = oracle.ComponentsArray.Where(component =>
                !(component is AbilityResourceLogic) && !(component is AbilityTargetsAround))
                .Concat(new BlueprintComponent[] { payer, checker, burst })
                .Concat(overriddenPayment ? Array.Empty<BlueprintComponent>() : new BlueprintComponent[] { cost }).ToArray();
            BlueprintAbility wrapper = null;
            if (useWrapper)
            {
                wrapper = Add(__instance, UnityEngine.Object.Instantiate(oracle.Parent), Wrapper);
                var variants = ScriptableObject.CreateInstance<AbilityVariants>();
                variants.name = "$FixtureChannelVariants";
                variants.Variants = new[] { ability };
                wrapper.ComponentsArray = new BlueprintComponent[] { variants };
                if (!lateWrapper) ability.Parent = wrapper;
            }
            var broken = Add(__instance, UnityEngine.Object.Instantiate(ability), "d2b9597f01014952925faabce3598e60");
            broken.Parent = null;
            if (overriddenPayment)
            {
                var inherited = ScriptableObject.CreateInstance<FixtureInheritedChannelPayment>();
                inherited.name = "$FixtureInheritedChannelPayment";
                inherited.RequiredResource = pool;
                inherited.IsSpendResource = inherited.CostIsCustom = true;
                broken.ComponentsArray = ability.ComponentsArray.Select(component => component == payer ? inherited : component).ToArray();
            }
            else broken.ComponentsArray = ability.ComponentsArray.Where(component => !(component is ContextAbilityParamsCalculator)).ToArray();

            var product = ProductProbes.Entry().Assembly;
            var registration = product.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadChannelProviders", true)
                .GetMethod("Register", BindingFlags.Public | BindingFlags.Static);
            var requiredA = Add(__instance, ScriptableObject.CreateInstance<BlueprintFeature>(), RequireA);
            var requiredB = Add(__instance, ScriptableObject.CreateInstance<BlueprintFeature>(), RequireB);
            if (lateWrapper)
            {
                BlueprintComponent restrict;
                if (visibleDenied)
                {
                    var check = ScriptableObject.CreateInstance<AbilityCasterHasFacts>();
                    check.Facts = new BlueprintUnitFact[] { requiredB };
                    restrict = check;
                }
                else
                {
                    var show = ScriptableObject.CreateInstance<AbilityShowIfCasterHasFact>();
                    show.UnitFact = requiredB;
                    restrict = show;
                }
                restrict.name = "$FixtureLateWrapperPermission";
                wrapper.ComponentsArray = wrapper.ComponentsArray.Concat(new[] { restrict }).ToArray();
            }
            var grants = new List<Tuple<string, BlueprintAbility, BlueprintUnitFact[]>>
            {
                Tuple.Create(ValidFeature, ability, new BlueprintUnitFact[] { requiredA }),
                Tuple.Create(InvalidFeature, broken, Array.Empty<BlueprintUnitFact>())
            };
            if (addAlias) grants.Add(Tuple.Create(AliasFeature, ability, new BlueprintUnitFact[] { requiredB }));
            foreach (var pair in grants)
            {
                var feature = Add(__instance, UnityEngine.Object.Instantiate(original), pair.Item1);
                var grant = ScriptableObject.CreateInstance<AddFacts>();
                grant.name = "$FixtureChannelGrant";
                grant.Facts = new BlueprintUnitFact[] { pair.Item2 == ability && wrapper != null && !lateWrapper ? wrapper : pair.Item2 };
                var grantPool = ScriptableObject.CreateInstance<AddAbilityResources>();
                grantPool.name = "$FixtureChannelPool";
                grantPool.Resource = pool;
                grantPool.RestoreAmount = true;
                feature.ComponentsArray = new BlueprintComponent[] { grantPool, grant };
                if (cloneFirst && pair.Item1 == ValidFeature)
                {
                    var clone = UnityEngine.Object.Instantiate(ability);
                    clone.name = "$FixtureUnregisteredChannelClone";
                    AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(clone, ability.AssetGuid);
                    var cloneGrant = AddGrant(__instance, UnregisteredCloneGrant, original, clone);
                    registration.Invoke(null, new object[] { cloneGrant, clone, pair.Item3 });
                }
                if (roundEightMode == "provider-v8-wrapper-clone" && pair.Item1 == ValidFeature)
                    AddUnregisteredWrapper(__instance, wrapper, original, ability, pair.Item3);
                registration.Invoke(null, new object[] { feature, pair.Item2, pair.Item3 });
                if (pair.Item1 == ValidFeature)
                {
                    registration.Invoke(null, new object[] { feature, broken, pair.Item3 });
                    if (lateWrapper)
                    {
                        ability.Parent = wrapper;
                        grant.Facts = new BlueprintUnitFact[] { wrapper };
                    }
                }
            }
            if (ungrantedParent)
            {
                var other = Add(__instance, UnityEngine.Object.Instantiate(wrapper), UngrantedWrapper);
                other.ComponentsArray = new BlueprintComponent[] { UnityEngine.Object.Instantiate(wrapper.GetComponent<AbilityVariants>()) };
                ability.Parent = other;
                if (secondWrapperGrant)
                {
                    var second = AddGrant(__instance, AliasFeature, original, other);
                    registration.Invoke(null, new object[] { second, ability, new BlueprintUnitFact[] { requiredA } });
                }
            }
            if (externalPools)
            {
                pool.name = "LanternChannelResource";
                pool.LocalizedName = new LocalizedString(); // Unnamed, but non-null as the engine requires.
                var otherPool = Add(__instance, UnityEngine.Object.Instantiate(pool), ExternalSecondPool);
                otherPool.name = "BeaconChannelResource";
                SetPoolDisplayName(otherPool, "Beacon of Hope");
                var donor = Add(__instance, UnityEngine.Object.Instantiate(ability), ExternalSecondAbility);
                var otherPayment = UnityEngine.Object.Instantiate(payer);
                otherPayment.RequiredResource = otherPool;
                donor.ComponentsArray = ability.ComponentsArray.Select(value => value == payer ? otherPayment : value).ToArray();
                var source = (BlueprintFeature)__instance.BlueprintsByAssetId[ValidFeature];
                var grant = source.GetComponent<AddFacts>();
                grant.Facts = grant.Facts.Concat(new BlueprintUnitFact[] { donor }).ToArray();
                var more = ScriptableObject.CreateInstance<AddAbilityResources>();
                more.name = "$FixtureBeaconPool";
                more.Resource = otherPool;
                more.RestoreAmount = true;
                source.ComponentsArray = source.ComponentsArray.Concat(new BlueprintComponent[] { more }).ToArray();
                registration.Invoke(null, new object[] { source, donor, new BlueprintUnitFact[] { requiredA } });
            }
            if (lateWrapper)
            {
                var direct = AddGrant(__instance, DirectLateGrant, original, ability);
                // The original feature still owns this pool. Removing the alternate grant
                // must only remove its direct ability, without touching the shared pool.
                direct.ComponentsArray = direct.GetComponents<AddFacts>().ToArray();
            }
            if (checkConditional) AddConditional(__instance, registration, ability,
                (BlueprintFeature)__instance.BlueprintsByAssetId[ValidFeature], requiredA);
        }

        private static void SetPoolDisplayName(BlueprintAbilityResource pool, string label)
        {
            string key = "KmgLoaderCompatHarness.Turn.Pool." + pool.AssetGuid;
            LocalizationManager.CurrentPack.Strings[key] = label;
            LocalizationManager.CurrentPackFast.Strings[key] = label;
            pool.LocalizedName = PresentationProbes.Keyed(key);
        }

        private static void AddConditional(LibraryScriptableObject library, MethodInfo registration, BlueprintAbility ability,
            BlueprintFeature donorGrant, BlueprintFeature condition)
        {
            var conditional = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), Conditional);
            conditional.Ranks = 1;
            var conditionalGrant = ScriptableObject.CreateInstance<AddFeatureIfHasFact>();
            conditionalGrant.name = "$ConditionalChannel";
            conditionalGrant.CheckedFact = condition;
            conditionalGrant.Feature = donorGrant;
            var fund = ScriptableObject.CreateInstance<AddAbilityResources>();
            fund.name = "$ConditionalChannelPool";
            fund.Resource = ability.GetComponent<AbilityResourceLogic>().RequiredResource;
            fund.RestoreAmount = true;
            conditional.ComponentsArray = new BlueprintComponent[] { conditionalGrant, fund };
            registration.Invoke(null, new object[] { conditional, ability, Array.Empty<BlueprintUnitFact>() });
            var feats = (BlueprintFeatureSelection)library.BlueprintsByAssetId["247a4068296e8be42890143f451b4b45"];
            feats.AllFeatures = feats.AllFeatures.Concat(new[] { conditional }).ToArray();
        }

        private static T Add<T>(LibraryScriptableObject library, T blueprint, string id) where T : BlueprintScriptableObject
        {
            blueprint.name = "TurnChannelFixture_" + id;
            AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(blueprint, id);
            library.BlueprintsByAssetId.Add(id, blueprint);
            library.GetAllBlueprints().Add(blueprint);
            return blueprint;
        }
    }

    internal sealed class FixtureOverriddenChannelPayment : AbilityResourceLogic
    {
        public override int CalculateCost(AbilityData ability) { return 2; }
    }

    internal sealed class FixtureOneUsePayment : AbilityResourceLogic
    {
        public override int CalculateCost(AbilityData ability) { return 1; }
    }

    internal sealed class FixtureInheritedChannelPayment : AbilityResourceLogic { }

    internal sealed class FixtureChannelCost : BlueprintComponent, IAbilityResourceCostCalculator
    {
        internal BlueprintFeature Discount;
        public int Calculate(AbilityData ability) { return ability.Caster.HasFact(Discount) ? 1 : 2; }
    }

    internal sealed partial class TurnUndeadProbe
    {
        private IEnumerable<object> ProviderAlias()
        {
            var a = Blueprint<BlueprintFeature>(TurnChannelFixture.ValidFeature);
            var b = Blueprint<BlueprintFeature>(TurnChannelFixture.AliasFeature);
            var x = Blueprint<BlueprintFeature>(TurnChannelFixture.RequireA);
            var y = Blueprint<BlueprintFeature>(TurnChannelFixture.RequireB);
            var prerequisite = Feat.GetComponents<Prerequisite>().Single();
            var cases = new[]
            {
                (Name: "A+Y", Facts: new[] { a, y }, Expected: false),
                (Name: "B+X", Facts: new[] { b, x }, Expected: false),
                (Name: "A+X", Facts: new[] { a, x }, Expected: true),
                (Name: "B+Y", Facts: new[] { b, y }, Expected: true),
                (Name: "both", Facts: new[] { a, b, x, y }, Expected: true)
            };
            var rows = new JObject();
            result["aliasPaths"] = rows;
            foreach (var witness in cases)
            {
                var unit = FinalCaster("Alias" + witness.Name, Alignment.TrueNeutral);
                Level(unit, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 2);
                foreach (var fact in witness.Facts) unit.Descriptor.AddFact(fact);
                unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.Permission));
                bool qualified = prerequisite.Check(null, unit.Descriptor, null);
                unit.Descriptor.AddFact(Feat);
                var child = RouteAction(TurnChannelFixture.Ability, "Child");
                var direct = RouteAction(TurnChannelFixture.Ability, "Direct");
                var wrapper = unit.Descriptor.Abilities.GetAbility(child.Parent);
                bool available = wrapper != null && new AbilityData(wrapper.Data, child).IsAvailableForCast;
                int grants = unit.Descriptor.Abilities.Enumerable.Count(ability => ability.Blueprint == direct);
                rows[witness.Name] = new JObject { ["qualification"] = qualified, ["usable"] = available,
                    ["grants"] = grants, ["wrapper"] = wrapper?.Blueprint.AssetGuid, ["child"] = child.AssetGuid };
                if (qualified != witness.Expected || available != witness.Expected || grants != (witness.Expected ? 1 : 0))
                    problems.Add("The acquired grant and required facts were mismatched for " + witness.Name + ".");
            }
            yield break;
        }

        private IEnumerable<object> ProviderHealAlias()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var original = Blueprint<BlueprintFeature>(OracleRevelation);
            var alias = Blueprint<BlueprintFeature>(TurnChannelFixture.HealAlias);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.OracleHeal);
            var pool = heal.GetComponent<AbilityResourceLogic>().RequiredResource;
            var prerequisite = Feat.GetComponents<Prerequisite>().Single();
            var routes = ((IEnumerable)Member(set, "Routes")).Cast<object>().Where(route =>
                ((BlueprintAbility)Member(route, "Donor")).GetComponent<AbilityResourceLogic>().RequiredResource == pool).ToArray();
            var rows = new JObject();
            result["healAlias"] = rows;
            rows["registered"] = new JArray(routes.Select(route => (BlueprintAbility)Member(route, "Direct"))
                .Select(ability => ability.AssetGuid));
            if (routes.Length != 1)
            {
                problems.Add("The paired heal alias created a duplicate Oracle Turn route.");
                yield break;
            }
            var forms = ((IEnumerable)Member(routes[0], "MenuForms")).Cast<object>()
                .Select(form => (BlueprintAbility)Member(form, "Value"))
                .Concat(new[] { (BlueprintAbility)Member(routes[0], "Direct") }).Where(value => value != null).ToArray();
            var cases = new[] { (Name: "native", Facts: new[] { original }),
                (Name: "healAlias", Facts: new[] { alias }), (Name: "both", Facts: new[] { original, alias }) };
            foreach (var witness in cases)
            {
                var unit = witness.Name == "healAlias" ? Game.Instance.Player.MainCharacter.Value :
                    FinalCaster("OracleHealAlias" + witness.Name, Alignment.TrueNeutral);
                unit.Stats.Charisma.BaseValue = 16;
                unit.Stats.Wisdom.BaseValue = 22;
                Level(unit, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 3);
                foreach (var fact in witness.Facts) unit.Descriptor.AddFact(fact);
                bool qualified = prerequisite.Check(null, unit.Descriptor, null);
                unit.Descriptor.AddFact(Feat);
                unit.Descriptor.Resources.Restore(pool);
                var actions = forms.Select(ability => AcquiredDonor(unit, ability))
                    .Where(data => data?.IsAvailableForCast == true && data.IsVisible()).ToArray();
                var row = new JObject { ["qualification"] = qualified, ["uses"] = unit.Descriptor.Resources.GetResourceAmount(pool),
                    ["usable"] = new JArray(actions.Select(action => action.Blueprint.AssetGuid)) };
                rows[witness.Name] = row;
                if (!qualified || actions.Length != 1)
                    problems.Add("Expected one usable Turn action for " + witness.Name + ".");
                if (witness.Name != "healAlias" || actions.Length != 1) continue;
                unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.AlternateCost));
                var nativeChoices = new JArray();
                var nativeMenus = new JArray();
                foreach (var step in ObserveTurnChoices(unit, pool, nativeChoices, nativeMenus, reselect: true)) yield return step;
                row["palette"] = nativeChoices;
                row["menus"] = nativeMenus;
                row["wrapper"] = actions[0].Blueprint.Parent?.AssetGuid;
                if (nativeChoices.Count != 1 || (string)nativeChoices[0]["ability"] != actions[0].Blueprint.AssetGuid ||
                    actions[0].Blueprint.Parent != heal.Parent)
                    problems.Add("The heal-only owner did not have one usable row under its acquired heal wrapper.");
                row["description"] = actions[0].Blueprint.Description;
                row["cost"] = actions[0].ResourceCost;
                if (!((string)row["description"]).Contains("cost can vary") ||
                    !((string)row["description"]).Contains("save DC of your acquired channel") || actions[0].ResourceCost != 2)
                    problems.Add("The alternate Oracle path does not describe its conditional cost and Wisdom-based save honestly.");
                foreach (object step in RenderAcquiredChannelTooltip(unit, actions[0], row)) yield return step;
                var acquiredHeal = AcquiredDonor(unit, heal);
                int dc = EffectiveChannelDc(acquiredHeal);
                int expected = 10 + 3 / 2 + unit.Stats.Wisdom.Bonus;
                row["donorDc"] = dc;
                row["expectedDc"] = expected;
                if (dc != expected || dc == 10 + 3 / 2 + unit.Stats.Charisma.Bonus)
                    problems.Add("The alternate heal calculator did not distinguish the Wisdom and Charisma controls.");
                foreach (object step in CaptureTurnRecovery(unit, actions[0], expected, pool, row,
                    () => unit.Stats.Wisdom.BaseValue = 8, 2)) yield return step;
                var added = unit.Descriptor.AddFact(original);
                var preferred = RouteAction(OracleHarm, "Child");
                var preferredWrapper = unit.Descriptor.Abilities.GetAbility(preferred.Parent);
                if (preferredWrapper == null || AcquiredDonor(unit, (BlueprintAbility)Member(routes[0], "Direct")) == null)
                {
                    problems.Add("The hidden-wrapper control requires both acquired channels.");
                    continue;
                }
                unit.Descriptor.Resources.Restore(pool);
                var beforeHide = new JArray();
                foreach (var step in ObserveTurnChoices(unit, pool, beforeHide, reselect: true)) yield return step;
                bool wasHidden = preferredWrapper.Hidden;
                try
                {
                    preferredWrapper.Hidden = true;
                    var fallback = new JArray();
                    var menuActions = new List<AbilityData>();
                    foreach (var step in ObserveTurnChoices(unit, pool, fallback, reselect: true, actions: menuActions)) yield return step;
                    var hidden = new JObject { ["preferred"] = preferred.AssetGuid,
                        ["before"] = beforeHide, ["wrapperHidden"] = preferredWrapper.Hidden, ["visible"] = fallback };
                    row["hiddenMenuFallback"] = hidden;
                    if (beforeHide.Count != 1 || (string)beforeHide[0]["ability"] != preferred.AssetGuid ||
                        menuActions.Count != 1 || menuActions[0].IsAvailableForCast != true ||
                        menuActions[0].Blueprint.Parent != heal.Parent)
                    {
                        problems.Add("Hiding the preferred wrapper did not preserve one usable native choice.");
                        continue;
                    }

                    var chosen = menuActions[0];
                    var healWrappers = unit.Descriptor.Abilities.Enumerable
                        .Where(fact => fact.Active && fact.Blueprint == heal.Parent).ToArray();
                    hidden["healWrapperCopies"] = healWrappers.Length;
                    if (healWrappers.Length != 2 || !healWrappers.Contains(chosen.Fact))
                    {
                        problems.Add("The overlapping-grant fixture must show two acquired copies of the heal wrapper.");
                        continue;
                    }
                    bool[] wrapperVisibility = healWrappers.Select(fact => fact.Hidden).ToArray();
                    try
                    {
                        chosen.Fact.Hidden = true;
                        var remaining = new JArray();
                        var remainingActions = new List<AbilityData>();
                        foreach (var step in ObserveTurnChoices(unit, pool, remaining, reselect: true, actions: remainingActions)) yield return step;
                        hidden["afterHidingFirstHealCopy"] = remaining;
                        if (remainingActions.Count != 1 || remainingActions[0].IsAvailableForCast != true ||
                            remainingActions[0].Blueprint != chosen.Blueprint || remainingActions[0].Fact == chosen.Fact)
                        {
                            problems.Add("Hiding the selected heal wrapper did not expose the remaining acquired copy.");
                            continue;
                        }

                        var remainingTurn = remainingActions[0];
                        unit.Stats.Wisdom.BaseValue = 22;
                        var actual = new JObject();
                        hidden["survivingCopy"] = actual;
                        foreach (object step in CaptureTurnRecovery(unit, remainingTurn, expected, pool, actual,
                            () => unit.Stats.Wisdom.BaseValue = 8, 2)) yield return step;

                        remainingTurn.Fact.Hidden = true;
                        var absent = new JArray();
                        foreach (var step in ObserveTurnChoices(unit, pool, absent, reselect: true)) yield return step;
                        int before = unit.Descriptor.Resources.GetResourceAmount(pool), seq = Seq;
                        var target = SpawnNative(Skeleton, "HiddenChannelRefusal", NearCaster(unit, 3f, 0f));
                        yield return null;
                        turnSource = remainingTurn.Blueprint.AssetGuid;
                        var refused = new UnitUseAbility(remainingTurn, new TargetWrapper(unit));
                        unit.Commands.Run(refused);
                        foreach (var step in Settle(0, 16, () => refused.IsFinished ||
                            !unit.Commands.Raw.Any(command => ReferenceEquals(command, refused)))) yield return step;
                        int after = unit.Descriptor.Resources.GetResourceAmount(pool);
                        var saves = Saves(target, seq);
                        hidden["allWrappersHidden"] = new JObject { ["visible"] = absent,
                            ["available"] = remainingTurn.IsAvailableForCast, ["command"] = refused.Result.ToString(),
                            ["before"] = before, ["after"] = after, ["saves"] = saves };
                        if (before < 2 || absent.Count != 0 || remainingTurn.IsAvailableForCast ||
                            refused.Result.ToString() == "Success" || before != after || saves.Count != 0)
                            problems.Add("A hidden final wrapper still permitted a funded Turn command.");
                    }
                    finally
                    {
                        for (int index = 0; index < healWrappers.Length; index++)
                            healWrappers[index].Hidden = wrapperVisibility[index];
                    }
                }
                finally
                {
                    preferredWrapper.Hidden = wasHidden;
                    if (added != null) unit.Descriptor.RemoveFact(added);
                }
            }
        }

        private IEnumerable<object> ProviderExtension(bool cloneControl = false)
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var unit = FinalCaster("AdditionalRegisteredChannel", Alignment.TrueNeutral);
            Level(unit, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 2);
            var invalid = Blueprint<BlueprintFeature>(TurnChannelFixture.InvalidFeature);
            var valid = Blueprint<BlueprintFeature>(TurnChannelFixture.ValidFeature);
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.Resource);
            var prerequisite = Feat.GetComponents<Prerequisite>().Single();
            unit.Descriptor.AddFact(invalid);
            var row = new JObject { ["invalidQualified"] = prerequisite.Check(null, unit.Descriptor, null) };
            result["extension"] = row;
            if (cloneControl)
            {
                var cloneOwner = FinalCaster("ExternalUnregisteredDonorOwner", Alignment.TrueNeutral);
                var cloneGrant = Blueprint<BlueprintFeature>(TurnChannelFixture.UnregisteredCloneGrant);
                cloneOwner.Descriptor.AddFact(cloneGrant);
                cloneOwner.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.RequireA));
                cloneOwner.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.Permission));
                var original = Blueprint<BlueprintAbility>(TurnChannelFixture.Ability);
                var ghost = cloneGrant.GetComponent<AddFacts>().Facts.OfType<BlueprintAbility>().Single();
                row["unregisteredCloneQualified"] = prerequisite.Check(null, cloneOwner.Descriptor, null);
                row["cloneHadSameId"] = ghost.AssetGuid == original.AssetGuid;
                row["cloneWasDifferentObject"] = !ReferenceEquals(ghost, original);
                row["registeredDonor"] = original.AssetGuid;
                if ((bool)row["unregisteredCloneQualified"] || !(bool)row["cloneHadSameId"] || !(bool)row["cloneWasDifferentObject"])
                    problems.Add("The unregistered donor clone displaced the genuine registry path or the fixture cloned the wrong identity.");
            }
            if ((bool)row["invalidQualified"]) problems.Add("The malformed optional route qualified.");
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.RequireA));
            unit.Descriptor.AddFact(valid);
            row["validQualified"] = prerequisite.Check(null, unit.Descriptor, null);
            if (!(bool)row["validQualified"]) problems.Add("The unfamiliar provider did not qualify.");
            unit.Descriptor.AddFact(Feat);
            var routes = ((IEnumerable)Member(set, "Routes")).Cast<object>().ToArray();
            var route = routes.Single(entry => (BlueprintFeature)Member(entry, "Source") == valid);
            var direct = (BlueprintAbility)Member(route, "Direct");
            row["direct"] = direct.AssetGuid;
            if (cloneControl && (direct.AssetGuid != "b51f247f31afe98188c9fa0c39dadc1e" ||
                !ReferenceEquals(Member(route, "Donor"), Blueprint<BlueprintAbility>(TurnChannelFixture.Ability))))
                problems.Add("The genuine direct-only donor lost its original saved identity.");
            var acquired = unit.Descriptor.Abilities.GetAbility(direct);
            if (acquired == null) { problems.Add("The unfamiliar provider did not grant a direct action."); yield break; }
            var turn = acquired.Data;
            var donor = unit.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>(TurnChannelFixture.Ability)).Data;
            row["donorFullRound"] = donor.RequireFullRoundAction;
            row["turnFullRound"] = turn.RequireFullRoundAction;
            if (!donor.RequireFullRoundAction || turn.RequireFullRoundAction ||
                direct.ActionType != UnitCommand.CommandType.Standard)
                problems.Add("Turn inherited its donor's full-round action flag.");
            row["checkerRefused"] = !turn.IsAvailableForCast;
            if (!(bool)row["checkerRefused"] || !donor.Blueprint.CasterCheckers.Any(checker => !checker.CorrectCaster(unit)))
                problems.Add("Turn bypassed the donor's checker-only permission.");
            var target = SpawnNative(Skeleton, "OutsideDonorBurstInsideTurn", Spot(6f, 0f));
            var living = SpawnFriendly("LivingPositiveChannelControl", Spot(4.5f, 0f));
            yield return null;
            int funded = unit.Descriptor.Resources.GetResourceAmount(pool), refusedSeq = Seq;
            turnSource = direct.AssetGuid;
            var attempt = new UnitUseAbility(turn, new TargetWrapper(unit));
            unit.Commands.Run(attempt);
            foreach (object step in Settle(0, 12, () => attempt.IsFinished ||
                !unit.Commands.Raw.Any(current => ReferenceEquals(current, attempt)))) yield return step;
            row["refusedCommand"] = new JObject { ["result"] = attempt.Result.ToString(), ["before"] = funded,
                ["after"] = unit.Descriptor.Resources.GetResourceAmount(pool), ["saves"] = Saves(target, refusedSeq) };
            if (funded < 2 || attempt.Result.ToString() == "Success" ||
                (int)row["refusedCommand"]["after"] != funded || Saves(target, refusedSeq).Count != 0)
                problems.Add("The funded donor checker refused availability but allowed a Turn command or debit.");
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.Permission));
            int remaining = unit.Descriptor.Resources.GetResourceAmount(pool);
            if (remaining > 1) unit.Descriptor.Resources.Spend(pool, remaining - 1);
            row["undiscounted"] = turn.ResourceCost;
            row["oneUseBeforeDiscount"] = turn.IsAvailableForCast;
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.Discount));
            row["discounted"] = turn.ResourceCost;
            row["oneUseAfterDiscount"] = turn.IsAvailableForCast;
            if ((int)row["undiscounted"] != 2 || (bool)row["oneUseBeforeDiscount"] ||
                (int)row["discounted"] != 1 || !(bool)row["oneUseAfterDiscount"] || donor.ResourceCost != turn.ResourceCost)
                problems.Add("The registered caster-dependent cost did not mirror its donor.");
            float distance = Vector3.Distance(target.Position, unit.Position);
            row["distanceMeters"] = distance;
            if (distance <= 5.Feet().Meters || distance >= 30.Feet().Meters)
            {
                problems.Add("The fixture target was outside its required donor/Turn distance band.");
                yield break;
            }
            int sequence = Seq;
            int dc = 10 + 2 / 2 + unit.Stats.Charisma.Bonus;
            int undeadDamage = target.Descriptor.Damage, livingDamage = living.Descriptor.Damage;
            turnSource = direct.AssetGuid;
            var command = new UnitUseAbility(turn, new TargetWrapper(unit));
            unit.Commands.Run(command);
            foreach (object step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
            row["command"] = command.Result.ToString();
            row["poolAfter"] = unit.Descriptor.Resources.GetResourceAmount(pool);
            row["saves"] = Saves(target, sequence);
            row["livingSaves"] = Saves(living, sequence);
            row["unchangedHp"] = undeadDamage == target.Descriptor.Damage && livingDamage == living.Descriptor.Damage;
            if ((int)row["poolAfter"] != 0 || command.Result.ToString() != "Success")
                problems.Add("The registered Turn route did not cast and debit its own pool.");
            if (Saves(living, sequence).Count != 0 || !(bool)row["unchangedHp"])
                problems.Add("Turn reapplied a donor effect or affected the living control.");
            Judge("unfamiliar-provider", target, true, sequence, dc);
        }
    }
}
