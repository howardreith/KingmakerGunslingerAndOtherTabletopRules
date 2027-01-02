using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Firing;
using KingmakerGunslinger.Explosions;
using KingmakerGunslinger.Misfires;
using KingmakerGunslinger.Development;
using KingmakerGunslinger.Diagnostics;
using KingmakerGunslinger.Rules;
using KingmakerGunslinger.Reloading;
using KingmakerGunslinger.Recovery;
using KingmakerGunslinger.Persistence;
using KingmakerGunslinger.Scatter;
using KingmakerGunslinger.Classes;
using KingmakerGunslinger.Grit;
using KingmakerGunslinger.Feats;

namespace KingmakerGunslinger.DomainTests
{
    internal static partial class Program
    {
        private static readonly TestCase[] Cases =
        {
            Case("expanded-summoning.release143-damage-window", CrocodilianDamageAttributionTests.WindowAndTargetAreExact),
            Case("expanded-summoning.release143-damage-transitions", CrocodilianDamageAttributionTests.EveryMutationIsRetainedWithoutNetting),
            Case("expanded-summoning.release143-damage-unknown", CrocodilianDamageAttributionTests.DirectAndMissedMutationRemainUnknown),
            Case("expanded-summoning.release143-damage-source-ownership", CrocodilianDamageAttributionTests.CrocodilianOwnershipTakesPrecedence),
            Case("expanded-summoning.release143-inventory-owned-references", ExpandedSummoningInventoryObservationTests.QualifiedReferencesAreExactManifestOwnedRows),
            Case("expanded-summoning.release143-inventory-spoof-rejection", ExpandedSummoningInventoryObservationTests.QualifiedReferencesRejectSpoofingAndOtherCarriers),
            Case("expanded-summoning.release143-inventory-salamander-carriers", ExpandedSummoningInventoryObservationTests.SalamanderCarriersDoNotExpectLegacyOnHitRiders),
            Case("expanded-summoning.release143-inventory-bebelith-bite", ExpandedSummoningInventoryObservationTests.BebelithBiteRequiresItsIdentityAndObservedDice),
            Case("expanded-summoning.release143-whole-roster-coverage", ExpandedSummoningRosterPersistenceTests.EveryCreatureAndNativeUnitIsCoveredOnce),
            Case("expanded-summoning.release143-resource-authority", ExpandedSummoningRosterPersistenceTests.ResourceClassificationRequiresExactAuthorityNotNameOrSharing),
            Case("expanded-summoning.release143-resource-flight-repeated-owner", ExpandedSummoningRosterPersistenceTests.OriginalFlightCleanupIsNarrowReferenceOwnedAndRepeatable),
            Case("expanded-summoning.release143-resource-strict-private-cache", ExpandedSummoningRosterPersistenceTests.ResourceCleanupNeverWaivesPrivateOrUnknownAndPinsCacheCounts),
            Case("expanded-summoning.release143-resource-identities", ExpandedSummoningRosterPersistenceTests.ResourceReportKeepsSameNameInstancesAndSharingSeparate),
            Case("expanded-summoning.release143-resource-row-errors", ExpandedSummoningRosterPersistenceTests.ResourceReportPreservesOtherRowsAndClearOnObserverError),
            Case("expanded-summoning.release143-resource-clear-write-boundary", ExpandedSummoningRosterPersistenceTests.ResourceReportDoesNotHideClearFailureOrDiagnosticWriteBoundary),
            Case("expanded-summoning.release143-receipt-authority", ExpandedSummoningRosterPersistenceTests.OwnershipRequiresEveryExactReceiptField),
            Case("expanded-summoning.sprint32-persistence-scope", ExpandedSummoningRosterPersistenceTests.FeyCelestialPersistenceKeepsTwoIndependentOwners),
            Case("expanded-summoning.release143-scope-boundary", ExpandedSummoningRosterPersistenceTests.ScopeCannotOpenAnotherSaveOrScenario),
            Case("expanded-summoning.declared-scope-reaches-roster-persistence", ExpandedSummoningRosterPersistenceTests.EveryDeclaredScopeReachesRosterPersistence),
            Case("expanded-summoning.release143-roster-alignment-boundary", ExpandedSummoningRosterPersistenceTests.NativeEvilRowCannotContaminateNextCelestialCast),
            Case("expanded-summoning.release143-roster-alignment-contract", ExpandedSummoningRosterPersistenceTests.FixtureAlignmentRespectsEveryVariantAndNativeBranch),
            Case("expanded-summoning.release143-readiness-transitions", ExpandedSummoningRosterPersistenceTests.ReadinessFirstTransitionsRemainCompactAndExact),
            Case("expanded-summoning.release143-readiness-visibility", ExpandedSummoningRosterPersistenceTests.ReadinessVisibilityLossDoesNotEraseEarlierSettlementOrWaiveFailure),
            Case("expanded-summoning.release143-readiness-fail-closed", ExpandedSummoningRosterPersistenceTests.ReadinessEveryFalsePredicateAndUnknownSampleRemainVisible),
            Case("expanded-summoning.release143-readiness-json-object", ExpandedSummoningRosterPersistenceTests.ReadinessFrameMapIsObjectWithNullFirstFramesAndStableKeys),
            Case("expanded-summoning.release143-readiness-json-ambient-isolation", ExpandedSummoningRosterPersistenceTests.ReadinessFrameMapIgnoresAmbientGameSerializer),
            Case("expanded-summoning.release143-readiness-json-row-error", ExpandedSummoningRosterPersistenceTests.ReadinessReportPreservesRowsAfterFormattingFailure),
            Case("expanded-summoning.release143-readiness-json-clear-error", ExpandedSummoningRosterPersistenceTests.ReadinessReportNeverClaimsFailedClearSucceeded),
            Case("expanded-summoning.release143-readiness-persistence-visibility", ExpandedSummoningRosterPersistenceTests.PersistenceReadinessSeparatesNativeControlFromCurrentVisibility),
            Case("expanded-summoning.release143-readiness-persistence-control", ExpandedSummoningRosterPersistenceTests.PersistenceReadinessRequiresCurrentControlAndClearsHistory),
            Case("trait-save.AttachedAreaWithoutGlobalEntry", ElementalCharacterTraitSaveTests.AttachedAreaWithoutGlobalEntry),
            Case("trait-save.MirroredAreaDeduplicated", ElementalCharacterTraitSaveTests.MirroredAreaDeduplicated),
            Case("trait-save.DuplicateAttachedAreasDetected", ElementalCharacterTraitSaveTests.DuplicateAttachedAreasDetected),
            Case("trait-save.JsonLeaseTimestamp", ElementalCharacterTraitSaveTests.JsonLeaseTimestamp),
            Case("trait-save.ProcessStartExactTicks", ElementalCharacterTraitSaveTests.ProcessStartExactTicks),
            Case("trait-save.ParsedLeaseExpiry", ElementalCharacterTraitSaveTests.ParsedLeaseExpiry),
            Case("trait-save.ExactExpiryBoundary", ElementalCharacterTraitSaveTests.ExactExpiryBoundary),
            Case("trait-save.WorkingLoadOnly", ElementalCharacterTraitSaveTests.WorkingLoadOnly),
            Case("trait-save.BaselineRejected", ElementalCharacterTraitSaveTests.BaselineRejected),
            Case("trait-save.UniqueDescriptor", ElementalCharacterTraitSaveTests.UniqueDescriptor),
            Case("trait-save.NativeFileContract", ElementalCharacterTraitSaveTests.NativeFileContract),
            Case("trait-save.OnlyOwnedDelta", ElementalCharacterTraitSaveTests.OnlyOwnedDelta),
            Case("trait-save.WorkingHashExact", ElementalCharacterTraitSaveTests.WorkingHashExact),
            Case("trait-save.ForeignHashExact", ElementalCharacterTraitSaveTests.ForeignHashExact),
            Case("trait-save.ForeignRemovalRejected", ElementalCharacterTraitSaveTests.ForeignRemovalRejected),
            Case("trait-save.OwnedOverwrite", ElementalCharacterTraitSaveTests.OwnedOverwrite),
            Case("trait-save.OwnedDeletionExact", ElementalCharacterTraitSaveTests.OwnedDeletionExact),
            Case("trait-save.AutosaveRejected", ElementalCharacterTraitSaveTests.AutosaveRejected),
            Case("trait-save.QuicksaveRejected", ElementalCharacterTraitSaveTests.QuicksaveRejected),
            Case("trait-save.CollisionRejected", ElementalCharacterTraitSaveTests.CollisionRejected),
            Case("trait-save.WrongRunRejected", ElementalCharacterTraitSaveTests.WrongRunRejected),
            Case("trait-save.WrongLeaseRejected", ElementalCharacterTraitSaveTests.WrongLeaseRejected),
            Case("trait-save.StaleLeaseRejected", ElementalCharacterTraitSaveTests.StaleLeaseRejected),
            Case("trait-save.NonownedDeleteRejected", ElementalCharacterTraitSaveTests.NonownedDeleteRejected),
            Case("trait-save.StageOrder", ElementalCharacterTraitSaveTests.StageOrder),
            Case("trait-save.FreshProcess", ElementalCharacterTraitSaveTests.FreshProcess),
            Case("trait-save.QualifiedArtifactRequired", ElementalCharacterTraitSaveTests.QualifiedArtifactRequired),
            Case("trait-save.VerifyAbsentNoWrite", ElementalCharacterTraitSaveTests.VerifyAbsentNoWrite),
            Case("trait-save.StableWitness", ElementalCharacterTraitSaveTests.StableWitness),
            Case("trait-save.TransientRejected", ElementalCharacterTraitSaveTests.TransientRejected),
            Case("trait-save.VisibleRemovalLifecycle", ElementalCharacterTraitSaveTests.VisibleRemovalLifecycle),
            Case("trait-save.NoRawSaveWorkflow", ElementalCharacterTraitSaveTests.NoRawSaveWorkflow),
            Case("trait-save.NoSummoningDependency", ElementalCharacterTraitSaveTests.NoSummoningDependency),
            Case("trait-save.SeedCannotBeOwned", ElementalCharacterTraitSaveTests.SeedCannotBeOwned),
            Case("trait-save.NativeCloneAdmitted", ElementalCharacterTraitSaveTests.NativeCloneAdmitted),
            Case("trait-save.NativeCloneReplayRejected", ElementalCharacterTraitSaveTests.NativeCloneReplayRejected),
            Case("trait-save.NativeCloneNeedsRoutine", ElementalCharacterTraitSaveTests.NativeCloneNeedsRoutine),
            Case("trait-save.NativeCloneMustBeFresh", ElementalCharacterTraitSaveTests.NativeCloneMustBeFresh),
            Case("trait-save.NativeCloneIdentityExact", ElementalCharacterTraitSaveTests.NativeCloneIdentityExact),
            Case("trait-save.NativeCloneSaverAbsent", ElementalCharacterTraitSaveTests.NativeCloneSaverAbsent),
            Case("trait-save.NativeCloneOriginalUntouched", ElementalCharacterTraitSaveTests.NativeCloneOriginalUntouched),
            Case("trait-save.UnknownPhaseRejected", ElementalCharacterTraitSaveTests.UnknownPhaseRejected),
            Case("elemental-character-trait-canonical.FirstInitialization", ElementalCharacterTraitCanonicalTests.FirstInitialization),
            Case("elemental-character-trait-canonical.CompleteCanonicalGraph", ElementalCharacterTraitCanonicalTests.CompleteCanonicalGraph),
            Case("elemental-character-trait-canonical.RepeatedInitialization", ElementalCharacterTraitCanonicalTests.RepeatedInitialization),
            Case("elemental-character-trait-canonical.NewProcessCanonicalGraph", ElementalCharacterTraitCanonicalTests.NewProcessCanonicalGraph),
            Case("elemental-character-trait-canonical.PartialOneRejected", ElementalCharacterTraitCanonicalTests.PartialOneRejected),
            Case("elemental-character-trait-canonical.PartialTenRejected", ElementalCharacterTraitCanonicalTests.PartialTenRejected),
            Case("elemental-character-trait-canonical.ForeignSameGuidRejected", ElementalCharacterTraitCanonicalTests.ForeignSameGuidRejected),
            Case("elemental-character-trait-canonical.WrongTypeRejected", ElementalCharacterTraitCanonicalTests.WrongTypeRejected),
            Case("elemental-character-trait-canonical.MissingGraphNeverRunsValidator", ElementalCharacterTraitCanonicalTests.MissingGraphNeverRunsValidator),
            Case("elemental-character-trait-canonical.PartialNeverRunsValidator", ElementalCharacterTraitCanonicalTests.PartialNeverRunsValidator),
            Case("elemental-character-trait-canonical.ValidatorExceptionFailsClosed", ElementalCharacterTraitCanonicalTests.ValidatorExceptionFailsClosed),
            Case("elemental-character-trait-canonical.LibraryWalkedOnceForAllNodes", ElementalCharacterTraitCanonicalTests.LibraryWalkedOnceForAllNodes),
            Case("elemental-character-trait-canonical.DuplicateOrAbsentReferenceRejected", ElementalCharacterTraitCanonicalTests.DuplicateOrAbsentReferenceRejected),
            Case("elemental-character-trait-canonical.LibraryNotWalkedBeforeOwnChecks", ElementalCharacterTraitCanonicalTests.LibraryNotWalkedBeforeOwnChecks),
            Case("elemental-character-trait-canonical.AcquisitionWithdrawalRetainsIdentity", ElementalCharacterTraitCanonicalTests.AcquisitionWithdrawalRetainsIdentity),
            Case("whiteout-policy.WeatherCatalogObservationIsTypedAndReadOnly", WhiteoutPolicyTests.WeatherCatalogObservationIsTypedAndReadOnly),
            Case("whiteout-policy.ClearWithMarkerInactive", WhiteoutPolicyTests.ClearWithMarkerInactive),
            Case("whiteout-policy.NormalWithMarkerInactive", WhiteoutPolicyTests.NormalWithMarkerInactive),
            Case("whiteout-policy.LightRainActive", WhiteoutPolicyTests.LightRainActive),
            Case("whiteout-policy.ModerateHeavyStormRainActive", WhiteoutPolicyTests.ModerateHeavyStormRainActive),
            Case("whiteout-policy.LightThroughStormSnowActive", WhiteoutPolicyTests.LightThroughStormSnowActive),
            Case("whiteout-policy.PrecipitationWithoutMarkerInactive", WhiteoutPolicyTests.PrecipitationWithoutMarkerInactive),
            Case("whiteout-policy.MagicalFogAloneInactive", WhiteoutPolicyTests.MagicalFogAloneInactive),
            Case("whiteout-policy.SprayAndVfxHaveNoActivationInput", WhiteoutPolicyTests.SprayAndVfxHaveNoActivationInput),
            Case("whiteout-policy.RollOneMisses", WhiteoutPolicyTests.RollOneMisses),
            Case("whiteout-policy.RollTenMisses", WhiteoutPolicyTests.RollTenMisses),
            Case("whiteout-policy.RollElevenContinues", WhiteoutPolicyTests.RollElevenContinues),
            Case("whiteout-policy.RollHundredContinues", WhiteoutPolicyTests.RollHundredContinues),
            Case("whiteout-policy.NativeMissShortCircuits", WhiteoutPolicyTests.NativeMissShortCircuits),
            Case("whiteout-policy.NativeSuccessThenWhiteoutMiss", WhiteoutPolicyTests.NativeSuccessThenWhiteoutMiss),
            Case("whiteout-policy.NativeSuccessThenWhiteoutSuccess", WhiteoutPolicyTests.NativeSuccessThenWhiteoutSuccess),
            Case("whiteout-policy.IndependentTwentyPlusTenIsTwentyEight", WhiteoutPolicyTests.IndependentTwentyPlusTenIsTwentyEight),
            Case("whiteout-policy.IgnoreConcealmentAndSeekingBypass", WhiteoutPolicyTests.IgnoreConcealmentAndSeekingBypass),
            Case("whiteout-policy.MeleeEligibleWithoutWeaponFilter", WhiteoutPolicyTests.MeleeEligibleWithoutWeaponFilter),
            Case("whiteout-policy.RangedEligibleWithoutWeaponFilter", WhiteoutPolicyTests.RangedEligibleWithoutWeaponFilter),
            Case("whiteout-policy.UnmarkedAttackConsumesNoRoll", WhiteoutPolicyTests.UnmarkedAttackConsumesNoRoll),
            Case("whiteout-policy.TwoUnitsHaveIndependentState", WhiteoutPolicyTests.TwoUnitsHaveIndependentState),
            Case("whiteout-policy.WeatherTransitionsOnce", WhiteoutPolicyTests.WeatherTransitionsOnce),
            Case("whiteout-policy.RepeatedEventIdempotent", WhiteoutPolicyTests.RepeatedEventIdempotent),
            Case("whiteout-policy.AreaTransitionClearsAndReconciles", WhiteoutPolicyTests.AreaTransitionClearsAndReconciles),
            Case("whiteout-policy.MarkerRemovalClears", WhiteoutPolicyTests.MarkerRemovalClears),
            Case("whiteout-policy.DisabledOrAbsentFoundationUntouched", WhiteoutPolicyTests.DisabledOrAbsentFoundationUntouched),
            Case("whiteout-policy.PatchContractMismatchFailsClosed", WhiteoutPolicyTests.PatchContractMismatchFailsClosed),
            Case("whiteout-policy.NoSaveVisibleAcquisitionIdentity", WhiteoutPolicyTests.NoSaveVisibleAcquisitionIdentity),
            Case("whiteout-policy.NoTraitOrFeatPublication", WhiteoutPolicyTests.NoTraitOrFeatPublication),
            Case("whiteout-policy.NoIconOrVisibleLocalization", WhiteoutPolicyTests.NoIconOrVisibleLocalization),
            Case("whiteout-policy.ReplayedRuleUsesOneRoll", WhiteoutPolicyTests.ReplayedRuleUsesOneRoll),
            Case("whiteout-policy.InvalidRollFailsBeforeDecisionMutation", WhiteoutPolicyTests.InvalidRollFailsBeforeDecisionMutation),
            Case("whiteout-policy.UnknownWeatherFailsClosed", WhiteoutPolicyTests.UnknownWeatherFailsClosed),
            Case("whiteout-policy.IndoorExclusionIsExplicitObservedInput", WhiteoutPolicyTests.IndoorExclusionIsExplicitObservedInput),
            Case("model-d.PreviousStockShape", ModelDVendorTests.PreviousStockShape),
            Case("model-d.ExactIdentityPreservesForeignNames", ModelDVendorTests.ExactIdentityPreservesForeignNames),
            Case("model-d.NativeNonItemComponentsSurvive", ModelDVendorTests.NativeNonItemComponentsSurvive),
            Case("model-d.DuplicateOwnedRowsCollapse", ModelDVendorTests.DuplicateOwnedRowsCollapse),
            Case("model-d.IncorrectQuantityIsRepaired", ModelDVendorTests.IncorrectQuantityIsRepaired),
            Case("model-d.ModuleDisabledRemovesOnlyOwned", ModelDVendorTests.ModuleDisabledRemovesOnlyOwned),
            Case("model-d.EnableDisableEnable", ModelDVendorTests.EnableDisableEnable),
            Case("model-d.RepeatedInitializationPreservesReferences", ModelDVendorTests.RepeatedInitializationPreservesReferences),
            Case("model-d.RollbackRestoresPreviousShape", ModelDVendorTests.RollbackRestoresPreviousShape),
            Case("model-d.PublicationArraysAreDefensive", ModelDVendorTests.PublicationArraysAreDefensive),
            Case("model-d.NullCatalogFailsClosed", ModelDVendorTests.NullCatalogFailsClosed),
            Case("model-d.DuplicateReferenceFailsClosed", ModelDVendorTests.DuplicateReferenceFailsClosed),
            Case("model-d.DesiredIdentityMustBeUniqueAndOwned", ModelDVendorTests.DesiredIdentityMustBeUniqueAndOwned),
            Case("model-d.InvalidCountsFailClosed", ModelDVendorTests.InvalidCountsFailClosed),
            Case("model-d.FactoryRoundtripFailsBeforePublication", ModelDVendorTests.FactoryRoundtripFailsBeforePublication),
            Case("model-d.FactoryExceptionLeavesInputUntouched", ModelDVendorTests.FactoryExceptionLeavesInputUntouched),
            Case("model-d.OlegExactFiveContract", ModelDVendorTests.OlegExactFiveContract),
            Case("model-d.CapitalExactSevenAndRegionalRetirement", ModelDVendorTests.CapitalExactSevenAndRegionalRetirement),
            Case("model-d.BokkenExactThreeNoKit", ModelDVendorTests.BokkenExactThreeNoKit),
            Case("model-d.ModuleCombinationsAndIndependentOleg", ModelDVendorTests.ModuleCombinationsAndIndependentOleg),
            Case("model-d.RegionalEasternAndNamedLootUnchanged", ModelDVendorTests.RegionalEasternAndNamedLootUnchanged),
            Case("model-d.RegionalSpearsAndNamedLootUnchanged", ModelDVendorTests.RegionalSpearsAndNamedLootUnchanged),
            Case("model-d.RegionalTradersPublishNoAuthoredMelee", ModelDVendorTests.RegionalTradersPublishNoAuthoredMelee),
            Case("model-d.BtslUnchanged", ModelDVendorTests.BtslUnchanged),
            Case("model-d.BetterVendorsCatalogScheduleAndLedgerUnchanged", ModelDVendorTests.BetterVendorsCatalogScheduleAndLedgerUnchanged),
            Case("model-d.SalesmanNamedLootAndStarterUnchanged", ModelDVendorTests.SalesmanNamedLootAndStarterUnchanged),
            Case("model-d.ItemIdentityEconomicsEnchantmentsAndCraftingUnchanged", ModelDVendorTests.ItemIdentityEconomicsEnchantmentsAndCraftingUnchanged),
            Case("firearm-descriptions.penetration-text", FirearmItemDescriptionTests.PenetrationTextIsNaturalAndExact),
            Case("firearm-descriptions.enchantment-sentences", FirearmItemDescriptionTests.EnchantmentSentencesStayTruthful),
            Case("firearm-descriptions.composition-policy", FirearmItemDescriptionTests.DescriptionCompositionUsesSharedClauses),
            Case("firearm-descriptions.no-internal-notes", FirearmItemDescriptionTests.SourcesCarryNoInternalNotes),
            Case("fiery-foundation.NativeStatContract", FieryGlareFoundationTests.NativeStatContract, requiresNativeIl: true),
            Case("fiery-foundation.AbsentControl", FieryGlareFoundationTests.AbsentControl),
            Case("fiery-foundation.OffControl", FieryGlareFoundationTests.OffControl),
            Case("fiery-foundation.SuccessExactlyTen", FieryGlareFoundationTests.SuccessExactlyTen, requiresNativeIl: true),
            Case("fiery-foundation.FailureRollsNormally", FieryGlareFoundationTests.FailureRollsNormally, requiresNativeIl: true),
            Case("fiery-foundation.CombatCompatible", FieryGlareFoundationTests.CombatCompatible, requiresNativeIl: true),
            Case("fiery-foundation.DialogueStatCompatible", FieryGlareFoundationTests.DialogueStatCompatible),
            Case("fiery-foundation.BluffUnaffected", FieryGlareFoundationTests.BluffUnaffected),
            Case("fiery-foundation.DiplomacyUnaffected", FieryGlareFoundationTests.DiplomacyUnaffected),
            Case("fiery-foundation.OtherSkillsUnaffected", FieryGlareFoundationTests.OtherSkillsUnaffected),
            Case("fiery-foundation.FreeActivation", FieryGlareFoundationTests.FreeActivation),
            Case("fiery-foundation.StartsOff", FieryGlareFoundationTests.StartsOff),
            Case("fiery-foundation.DeactivationAndReplay", FieryGlareFoundationTests.DeactivationAndReplay),
            Case("fiery-foundation.IndependentUnits", FieryGlareFoundationTests.IndependentUnits),
            Case("fiery-foundation.NoPublication", FieryGlareFoundationTests.NoPublication),
            Case("fiery-foundation.NoSaveAcquisition", FieryGlareFoundationTests.NoSaveAcquisition),
            Case("fiery-foundation.RepeatedInitializationIsDormant", FieryGlareFoundationTests.RepeatedInitializationIsDormant),
            Case("fiery-foundation.ExactMismatchFailsClosed", FieryGlareFoundationTests.ExactMismatchFailsClosed),
            Case("fiery-foundation.HonestAdaptationDescription", FieryGlareFoundationTests.HonestAdaptationDescription),
            Case("fiery-foundation.NoGlobalPatchOrResources", FieryGlareFoundationTests.NoGlobalPatchOrResources),
            Case("stoic-foundation.NoExistingEffect", StoicDignityFoundationTests.NoExistingEffect),
            Case("stoic-foundation.ExactAbilityMatch", StoicDignityFoundationTests.ExactAbilityMatch),
            Case("stoic-foundation.ExactBuffMatch", StoicDignityFoundationTests.ExactBuffMatch),
            Case("stoic-foundation.ParentSourceLineage", StoicDignityFoundationTests.ParentSourceLineage),
            Case("stoic-foundation.CharmDoesNotSuppressFear", StoicDignityFoundationTests.CharmDoesNotSuppressFear),
            Case("stoic-foundation.FearDoesNotSuppressCharm", StoicDignityFoundationTests.FearDoesNotSuppressCharm),
            Case("stoic-foundation.DifferentAbilitySameCaster", StoicDignityFoundationTests.DifferentAbilitySameCaster),
            Case("stoic-foundation.SameAbilityDifferentCaster", StoicDignityFoundationTests.SameAbilityDifferentCaster),
            Case("stoic-foundation.MissingIdentityGrants", StoicDignityFoundationTests.MissingIdentityGrants),
            Case("stoic-foundation.AmbiguousIdentityGrants", StoicDignityFoundationTests.AmbiguousIdentityGrants),
            Case("stoic-foundation.ExistingAmbiguityGrants", StoicDignityFoundationTests.ExistingAmbiguityGrants),
            Case("stoic-foundation.KnownDifferentBuffsOverrideAbility", StoicDignityFoundationTests.KnownDifferentBuffsOverrideAbility),
            Case("stoic-foundation.SiblingAbilitiesAreUnrelated", StoicDignityFoundationTests.SiblingAbilitiesAreUnrelated),
            Case("stoic-foundation.NameEqualityIsNotIdentity", StoicDignityFoundationTests.NameEqualityIsNotIdentity),
            Case("stoic-foundation.HolderUnconscious", StoicDignityFoundationTests.HolderUnconscious),
            Case("stoic-foundation.HolderDead", StoicDignityFoundationTests.HolderDead),
            Case("stoic-foundation.NonMindAffecting", StoicDignityFoundationTests.NonMindAffecting),
            Case("stoic-foundation.AllyNineFeet", StoicDignityFoundationTests.AllyNineFeet),
            Case("stoic-foundation.ExactlyTenFeet", StoicDignityFoundationTests.ExactlyTenFeet),
            Case("stoic-foundation.AllyBeyondTenFeet", StoicDignityFoundationTests.AllyBeyondTenFeet),
            Case("stoic-foundation.EnemyWithinTenFeet", StoicDignityFoundationTests.EnemyWithinTenFeet),
            Case("stoic-foundation.HolderTraitOnly", StoicDignityFoundationTests.HolderTraitOnly),
            Case("stoic-foundation.ConsciousnessRecovered", StoicDignityFoundationTests.ConsciousnessRecovered),
            Case("stoic-foundation.AbsentFoundation", StoicDignityFoundationTests.AbsentFoundation),
            Case("stoic-foundation.ContractMismatch", StoicDignityFoundationTests.ContractMismatch),
            Case("stoic-foundation.InvalidDistances", StoicDignityFoundationTests.InvalidDistances),
            Case("stoic-foundation.NativeStackingAndReplay", StoicDignityFoundationTests.NativeStackingAndReplay),
            Case("stoic-foundation.NativeAreaLifecycle", StoicDignityFoundationTests.NativeAreaLifecycle),
            Case("stoic-foundation.NoEffectMutation", StoicDignityFoundationTests.NoEffectMutation),
            Case("stoic-foundation.NoPublicationOrSaveIdentity", StoicDignityFoundationTests.NoPublicationOrSaveIdentity),
            Case("stoic-foundation.InstanceReplayNotUnitGlobal", StoicDignityFoundationTests.InstanceReplayNotUnitGlobal),
            Case("stoic-foundation.ExactDescriptorAndContextWalk", StoicDignityFoundationTests.ExactDescriptorAndContextWalk),
            Case("stoic-foundation.NoPollingOrPatch", StoicDignityFoundationTests.NoPollingOrPatch),
            Case("aerial-foundation.Grounded", AerialObserverFoundationTests.Grounded),
            Case("aerial-foundation.ExactFlight", AerialObserverFoundationTests.ExactFlight),
            Case("aerial-foundation.FlightRemoved", AerialObserverFoundationTests.FlightRemoved),
            Case("aerial-foundation.SuppressedFlight", AerialObserverFoundationTests.SuppressedFlight),
            Case("aerial-foundation.VisualWings", AerialObserverFoundationTests.VisualWings),
            Case("aerial-foundation.HoverOnly", AerialObserverFoundationTests.HoverOnly),
            Case("aerial-foundation.ElevatedTerrain", AerialObserverFoundationTests.ElevatedTerrain),
            Case("aerial-foundation.JumpFallOnly", AerialObserverFoundationTests.JumpFallOnly),
            Case("aerial-foundation.PerceptionOnly", AerialObserverFoundationTests.PerceptionOnly),
            Case("aerial-foundation.OtherSkill", AerialObserverFoundationTests.OtherSkill),
            Case("aerial-foundation.DuplicateNativeTrait", AerialObserverFoundationTests.DuplicateNativeTrait),
            Case("aerial-foundation.ForeignTrait", AerialObserverFoundationTests.ForeignTrait),
            Case("aerial-foundation.UnitsIndependent", AerialObserverFoundationTests.UnitsIndependent),
            Case("aerial-foundation.RepeatedInitialization", AerialObserverFoundationTests.RepeatedInitialization),
            Case("aerial-foundation.ExactContractMismatch", AerialObserverFoundationTests.ExactContractMismatch),
            Case("aerial-foundation.CanonicalIdentityOnly", AerialObserverFoundationTests.CanonicalIdentityOnly),
            Case("aerial-foundation.NoPublication", AerialObserverFoundationTests.NoPublication),
            Case("aerial-foundation.NoOrdinarySaveIdentity", AerialObserverFoundationTests.NoOrdinarySaveIdentity),
            Case("aerial-foundation.FoundationAbsent", AerialObserverFoundationTests.FoundationAbsent),
            Case("aerial-foundation.ActiveAndPassivePaths", AerialObserverFoundationTests.ActiveAndPassivePaths, requiresNativeIl: true),
            Case("aerial-foundation.TemporaryCleanup", AerialObserverFoundationTests.TemporaryCleanup),
            Case("aerial-foundation.ReplayOnce", AerialObserverFoundationTests.ReplayOnce),
            Case("aerial-foundation.NoPollingOrGlobalPatch", AerialObserverFoundationTests.NoPollingOrGlobalPatch),
            Case("aerial-foundation.CompleteMechanicalCarrier", AerialObserverFoundationTests.CompleteMechanicalCarrier),
            Case("aerial-foundation.PassiveRawConsumers", AerialObserverFoundationTests.PassiveRawConsumers, requiresNativeIl: true),
            Case("aerial-foundation.NativeFlightTransitions", AerialObserverFoundationTests.NativeFlightTransitions),
            Case("aerial-foundation.NativeSuppressionLifecycle", AerialObserverFoundationTests.NativeSuppressionLifecycle, requiresNativeIl: true),
            Case("aerial-foundation.OwnedListenerCleanup", AerialObserverFoundationTests.OwnedListenerCleanup),
            Case("whiteout-native-contract.ActualWeatherCarrier", WhiteoutNativeContractTests.ActualWeatherCarrier, requiresNativeIl: true),
            Case("whiteout-native-contract.ExactThresholds", WhiteoutNativeContractTests.ExactThresholds, requiresNativeIl: true),
            Case("whiteout-native-contract.NativeNotificationRoute", WhiteoutNativeContractTests.NativeNotificationRoute, requiresNativeIl: true),
            Case("whiteout-native-contract.ControllerIntensitySetter", WhiteoutNativeContractTests.ControllerIntensitySetter, requiresNativeIl: true),
            Case("whiteout-native-contract.PointIndoorPredicate", WhiteoutNativeContractTests.PointIndoorPredicate, requiresNativeIl: true),
            Case("whiteout-native-contract.ExistingConditionHazard", WhiteoutNativeContractTests.ExistingConditionHazard, requiresNativeIl: true),
            Case("whiteout-native-contract.SynchronousNotificationContract", WhiteoutNativeContractTests.SynchronousNotificationContract, requiresNativeIl: true),
            Case("whiteout-native-contract.ClosedAreaRoute", WhiteoutNativeContractTests.ClosedAreaRoute),
            Case("whiteout-native-contract.NoScheduleWriterInNotification", WhiteoutNativeContractTests.NoScheduleWriterInNotification, requiresNativeIl: true),
            Case("whiteout-native-contract.NativeAttackStage", WhiteoutNativeContractTests.NativeAttackStage, requiresNativeIl: true),
            Case("whiteout-native-contract.StageRemainsUnbound", WhiteoutNativeContractTests.StageRemainsUnbound),
            Case("whiteout-native-contract.NativeAttackOrdering", WhiteoutNativeContractTests.NativeAttackOrdering, requiresNativeIl: true),
            Case("whiteout-native-contract.CrossAreaStashDisposesOriginals", WhiteoutNativeContractTests.CrossAreaStashDisposesOriginals, requiresNativeIl: true),
            Case("whiteout-native-contract.ReloadDeserializesReplacementObjects", WhiteoutNativeContractTests.ReloadDeserializesReplacementObjects, requiresNativeIl: true),
            Case("whiteout-native-contract.OriginalFactCollectionsAreDisposed", WhiteoutNativeContractTests.OriginalFactCollectionsAreDisposed, requiresNativeIl: true),
            Case("whiteout-continuation.DisposableSceneReplacement", WhiteoutContinuationTests.DisposableSceneReplacement),
            Case("whiteout-continuation.SameAreaExactRestoration", WhiteoutContinuationTests.SameAreaExactRestoration),
            Case("whiteout-continuation.ExitAndNoSaveMandatory", WhiteoutContinuationTests.ExitAndNoSaveMandatory),
            Case("whiteout-continuation.OneWayNoOriginReturn", WhiteoutContinuationTests.OneWayNoOriginReturn),
            Case("whiteout-continuation.DisposedReferencesNeverReused", WhiteoutContinuationTests.DisposedReferencesNeverReused),
            Case("whiteout-continuation.PersistentStateControls", WhiteoutContinuationTests.PersistentStateControls),
            Case("whiteout-native-foundation.ProviderAbsent", WhiteoutNativeFoundationTests.ProviderAbsent),
            Case("whiteout-native-foundation.RainLight", WhiteoutNativeFoundationTests.RainLight),
            Case("whiteout-native-foundation.SnowLight", WhiteoutNativeFoundationTests.SnowLight),
            Case("whiteout-native-foundation.StrongerPrecipitation", WhiteoutNativeFoundationTests.StrongerPrecipitation),
            Case("whiteout-native-foundation.IndoorRainSnow", WhiteoutNativeFoundationTests.IndoorRainSnow),
            Case("whiteout-native-foundation.ClearAndNormal", WhiteoutNativeFoundationTests.ClearAndNormal),
            Case("whiteout-native-foundation.UnknownMap", WhiteoutNativeFoundationTests.UnknownMap),
            Case("whiteout-native-foundation.ContractMismatch", WhiteoutNativeFoundationTests.ContractMismatch),
            Case("whiteout-native-foundation.ModuleDisabled", WhiteoutNativeFoundationTests.ModuleDisabled),
            Case("whiteout-native-foundation.MissingArea", WhiteoutNativeFoundationTests.MissingArea),
            Case("whiteout-native-foundation.InvalidActualWeather", WhiteoutNativeFoundationTests.InvalidActualWeather),
            Case("whiteout-native-foundation.RepeatedWeatherEvent", WhiteoutNativeFoundationTests.RepeatedWeatherEvent),
            Case("whiteout-native-foundation.ProviderRemoval", WhiteoutNativeFoundationTests.ProviderRemoval),
            Case("whiteout-native-foundation.AreaUnload", WhiteoutNativeFoundationTests.AreaUnload),
            Case("whiteout-native-foundation.TwoOwnerStates", WhiteoutNativeFoundationTests.TwoOwnerStates),
            Case("whiteout-native-foundation.NativeFalseNoRoll", WhiteoutNativeFoundationTests.NativeFalseNoRoll),
            Case("whiteout-native-foundation.InactiveNativeTrue", WhiteoutNativeFoundationTests.InactiveNativeTrue),
            Case("whiteout-native-foundation.Boundary1", WhiteoutNativeFoundationTests.Boundary1),
            Case("whiteout-native-foundation.Boundary10", WhiteoutNativeFoundationTests.Boundary10),
            Case("whiteout-native-foundation.Boundary11", WhiteoutNativeFoundationTests.Boundary11),
            Case("whiteout-native-foundation.Boundary100", WhiteoutNativeFoundationTests.Boundary100),
            Case("whiteout-native-foundation.ReplayOnce", WhiteoutNativeFoundationTests.ReplayOnce),
            Case("whiteout-native-foundation.NativeFalseAfterCachedSuccess", WhiteoutNativeFoundationTests.NativeFalseAfterCachedSuccess),
            Case("whiteout-native-foundation.NativeFalseAfterCachedMiss", WhiteoutNativeFoundationTests.NativeFalseAfterCachedMiss),
            Case("whiteout-native-foundation.RemovalRevalidatesCachedMiss", WhiteoutNativeFoundationTests.RemovalRevalidatesCachedMiss),
            Case("whiteout-native-foundation.InactiveFirstDecisionNeverRerolls", WhiteoutNativeFoundationTests.InactiveFirstDecisionNeverRerolls),
            Case("whiteout-native-foundation.IgnoreConcealmentBypass", WhiteoutNativeFoundationTests.IgnoreConcealmentBypass),
            Case("whiteout-native-foundation.ExactSeekingBypass", WhiteoutNativeFoundationTests.ExactSeekingBypass),
            Case("whiteout-native-foundation.ForeignSeekingNoBypass", WhiteoutNativeFoundationTests.ForeignSeekingNoBypass),
            Case("whiteout-native-foundation.IndependentAttackDecisions", WhiteoutNativeFoundationTests.IndependentAttackDecisions),
            Case("whiteout-native-foundation.ExceptionPreservesNative", WhiteoutNativeFoundationTests.ExceptionPreservesNative),
            Case("whiteout-native-foundation.InvalidRollFailsClosed", WhiteoutNativeFoundationTests.InvalidRollFailsClosed),
            Case("whiteout-native-foundation.ConcurrentReplayOnce", WhiteoutNativeFoundationTests.ConcurrentReplayOnce),
            Case("whiteout-native-foundation.CombinedProbability28", WhiteoutNativeFoundationTests.CombinedProbability28),
            Case("whiteout-native-foundation.NarrowNativePatchAndCoverage", WhiteoutNativeFoundationTests.NarrowNativePatchAndCoverage, requiresNativeIl: true),
            Case("whiteout-native-foundation.NonAttackPathsExcluded", WhiteoutNativeFoundationTests.NonAttackPathsExcluded),
            Case("whiteout-native-foundation.WeakExactAttackOwnership", WhiteoutNativeFoundationTests.WeakExactAttackOwnership),
            Case("whiteout-native-foundation.DiagnosticIsolation", WhiteoutNativeFoundationTests.DiagnosticIsolation),
            Case("whiteout-native-foundation.NoPublication", WhiteoutNativeFoundationTests.NoPublication),
            Case("whiteout-native-foundation.NoPollingOrUnrelatedScan", WhiteoutNativeFoundationTests.NoPollingOrUnrelatedScan),
            Case("elemental-character-trait.FourUniqueFeatures", ElementalCharacterTraitReadinessTests.FourUniqueFeatures),
            Case("elemental-character-trait.HiddenIdentitiesUnique", ElementalCharacterTraitReadinessTests.HiddenIdentitiesUnique),
            Case("elemental-character-trait.StableRebuildIdentities", ElementalCharacterTraitReadinessTests.StableRebuildIdentities),
            Case("elemental-character-trait.ManifestCollisionPreflight", ElementalCharacterTraitReadinessTests.ManifestCollisionPreflight),
            Case("elemental-character-trait.RaceMapping", ElementalCharacterTraitReadinessTests.RaceMapping),
            Case("elemental-character-trait.ExactRaceObject", ElementalCharacterTraitReadinessTests.ExactRaceObject),
            Case("elemental-character-trait.DuplicateFeatureRejected", ElementalCharacterTraitReadinessTests.DuplicateFeatureRejected),
            Case("elemental-character-trait.ExactHostRacePrerequisite", ElementalCharacterTraitReadinessTests.ExactHostRacePrerequisite),
            Case("elemental-character-trait.ExactRacialTarget", ElementalCharacterTraitReadinessTests.ExactRacialTarget),
            Case("elemental-character-trait.AbsentFavoredClass", ElementalCharacterTraitReadinessTests.AbsentFavoredClass),
            Case("elemental-character-trait.IncompatibleFavoredClass", ElementalCharacterTraitReadinessTests.IncompatibleFavoredClass),
            Case("elemental-character-trait.TraitsDisabled", ElementalCharacterTraitReadinessTests.TraitsDisabled),
            Case("elemental-character-trait.ModuleDisabled", ElementalCharacterTraitReadinessTests.ModuleDisabled),
            Case("elemental-character-trait.InvalidGraph", ElementalCharacterTraitReadinessTests.InvalidGraph),
            Case("elemental-character-trait.CurrentAssetGateBlocks", ElementalCharacterTraitReadinessTests.CurrentAssetGateBlocks),
            Case("elemental-character-trait.MissingOneBlocksAll", ElementalCharacterTraitReadinessTests.MissingOneBlocksAll),
            Case("elemental-character-trait.QualifiedReceiptPolicy", ElementalCharacterTraitReadinessTests.QualifiedReceiptPolicy),
            Case("elemental-character-trait.DuplicateAssetKeyRejected", ElementalCharacterTraitReadinessTests.DuplicateAssetKeyRejected),
            Case("elemental-character-trait.CopiedArtRejected", ElementalCharacterTraitReadinessTests.CopiedArtRejected),
            Case("elemental-character-trait.DonorRejected", ElementalCharacterTraitReadinessTests.DonorRejected),
            Case("elemental-character-trait.MissingProvenanceRejected", ElementalCharacterTraitReadinessTests.MissingProvenanceRejected),
            Case("elemental-character-trait.WrongPathRejected", ElementalCharacterTraitReadinessTests.WrongPathRejected),
            Case("elemental-character-trait.WrongDimensionsRejected", ElementalCharacterTraitReadinessTests.WrongDimensionsRejected),
            Case("elemental-character-trait.WrongFormatRejected", ElementalCharacterTraitReadinessTests.WrongFormatRejected),
            Case("elemental-character-trait.WrongApprovalHashRejected", ElementalCharacterTraitReadinessTests.WrongApprovalHashRejected),
            Case("elemental-character-trait.WrongFamilyRejected", ElementalCharacterTraitReadinessTests.WrongFamilyRejected),
            Case("elemental-character-trait.WrongProfileRejected", ElementalCharacterTraitReadinessTests.WrongProfileRejected),
            Case("elemental-character-trait.WrongReviewGroupRejected", ElementalCharacterTraitReadinessTests.WrongReviewGroupRejected),
            Case("elemental-character-trait.CatalogFailureRejected", ElementalCharacterTraitReadinessTests.CatalogFailureRejected),
            Case("elemental-character-trait.ProtectedAssignmentFailureRejected", ElementalCharacterTraitReadinessTests.ProtectedAssignmentFailureRejected),
            Case("elemental-character-trait.AssetGateBeforeNativeAllocation", ElementalCharacterTraitReadinessTests.AssetGateBeforeNativeAllocation),
            Case("elemental-character-trait.NoNativeGateOverride", ElementalCharacterTraitReadinessTests.NoNativeGateOverride),
            Case("elemental-character-trait.TransactionPublishesFour", ElementalCharacterTraitReadinessTests.TransactionPublishesFour),
            Case("elemental-character-trait.TransactionRepeatedCommit", ElementalCharacterTraitReadinessTests.TransactionRepeatedCommit),
            Case("elemental-character-trait.RepeatedPublicationIdempotent", ElementalCharacterTraitReadinessTests.RepeatedPublicationIdempotent),
            Case("elemental-character-trait.ForeignOrderPreserved", ElementalCharacterTraitReadinessTests.ForeignOrderPreserved),
            Case("elemental-character-trait.RegistryFailureRollsBack", ElementalCharacterTraitReadinessTests.RegistryFailureRollsBack),
            Case("elemental-character-trait.SelectorFailureRollsBack", ElementalCharacterTraitReadinessTests.SelectorFailureRollsBack),
            Case("elemental-character-trait.RollbackRestoresExactArray", ElementalCharacterTraitReadinessTests.RollbackRestoresExactArray),
            Case("elemental-character-trait.RollbackPreservesForeignAddition", ElementalCharacterTraitReadinessTests.RollbackPreservesForeignAddition),
            Case("elemental-character-trait.ConflictBeforeRegistration", ElementalCharacterTraitReadinessTests.ConflictBeforeRegistration),
            Case("elemental-character-trait.LateConflictBeforeRegistration", ElementalCharacterTraitReadinessTests.LateConflictBeforeRegistration),
            Case("elemental-character-trait.HostChangeBeforeRegistration", ElementalCharacterTraitReadinessTests.HostChangeBeforeRegistration),
            Case("elemental-character-trait.InvalidIdentityBatchRejected", ElementalCharacterTraitReadinessTests.InvalidIdentityBatchRejected),
            Case("elemental-character-trait.PartialBatchRejected", ElementalCharacterTraitReadinessTests.PartialBatchRejected),
            Case("elemental-character-trait.RevalidationFailureNoMutation", ElementalCharacterTraitReadinessTests.RevalidationFailureNoMutation),
            Case("elemental-character-trait.RegistrationRollbackReverseOrder", ElementalCharacterTraitReadinessTests.RegistrationRollbackReverseOrder),
            Case("elemental-character-trait.ClosedTransactionCannotRecommit", ElementalCharacterTraitReadinessTests.ClosedTransactionCannotRecommit),
            Case("elemental-character-trait.FieryFeatureGrant", ElementalCharacterTraitReadinessTests.FieryFeatureGrant),
            Case("elemental-character-trait.FieryExactNativeCarrier", ElementalCharacterTraitReadinessTests.FieryExactNativeCarrier),
            Case("elemental-character-trait.FieryCopyHonest", ElementalCharacterTraitReadinessTests.FieryCopyHonest),
            Case("elemental-character-trait.StoicCompleteGraph", ElementalCharacterTraitReadinessTests.StoicCompleteGraph),
            Case("elemental-character-trait.StoicBonusAndRadiusPreserved", ElementalCharacterTraitReadinessTests.StoicBonusAndRadiusPreserved),
            Case("elemental-character-trait.StoicCopyHonest", ElementalCharacterTraitReadinessTests.StoicCopyHonest),
            Case("elemental-character-trait.StoicHolderContext", ElementalCharacterTraitReadinessTests.StoicHolderContext),
            Case("elemental-character-trait.AerialExactWings", ElementalCharacterTraitReadinessTests.AerialExactWings),
            Case("elemental-character-trait.AerialPerceptionOnly", ElementalCharacterTraitReadinessTests.AerialPerceptionOnly),
            Case("elemental-character-trait.AerialCopyNamesCarrier", ElementalCharacterTraitReadinessTests.AerialCopyNamesCarrier),
            Case("elemental-character-trait.WhiteoutStableProvider", ElementalCharacterTraitReadinessTests.WhiteoutStableProvider),
            Case("elemental-character-trait.WhiteoutCopyHonest", ElementalCharacterTraitReadinessTests.WhiteoutCopyHonest),
            Case("elemental-character-trait.WhiteoutQualifiedPolicyRetained", ElementalCharacterTraitReadinessTests.WhiteoutQualifiedPolicyRetained),
            Case("elemental-character-trait.HiddenNodesNotSelectable", ElementalCharacterTraitReadinessTests.HiddenNodesNotSelectable),
            Case("elemental-character-trait.NoBootstrapCaller", ElementalCharacterTraitReadinessTests.NoBootstrapCaller),
            Case("elemental-character-trait.NoRegistrationOrLocalization", ElementalCharacterTraitReadinessTests.NoRegistrationOrLocalization),
            Case("elemental-character-trait.NoLiveSelectorOrGrant", ElementalCharacterTraitReadinessTests.NoLiveSelectorOrGrant),
            Case("elemental-character-trait.NoPlaceholderPackaged", ElementalCharacterTraitReadinessTests.NoPlaceholderPackaged),
            Case("elemental-character-trait.CatalogSnapshotIndependent", ElementalCharacterTraitReadinessTests.CatalogSnapshotIndependent),
            Case("elemental-character-trait.PersistentStableLookup", ElementalCharacterTraitReadinessTests.PersistentStableLookup),
            Case("elemental-character-trait.AcquisitionOffSavedIdentityStable", ElementalCharacterTraitReadinessTests.AcquisitionOffSavedIdentityStable),
            Case("elemental-character-trait.ProviderInactiveWhenFeatureRemoved", ElementalCharacterTraitReadinessTests.ProviderInactiveWhenFeatureRemoved),
            Case("elemental-character-trait.ExactOwnedFactReuse", ElementalCharacterTraitReadinessTests.ExactOwnedFactReuse),
            Case("elemental-character-trait.DisposedFactNotReused", ElementalCharacterTraitReadinessTests.DisposedFactNotReused),
            Case("elemental-character-trait.OwnedCleanupNoForeignSweep", ElementalCharacterTraitReadinessTests.OwnedCleanupNoForeignSweep),
            Case("elemental-character-trait.OffByDefaultContract", ElementalCharacterTraitReadinessTests.OffByDefaultContract),
            Case("elemental-character-trait.NoSaveWriter", ElementalCharacterTraitReadinessTests.NoSaveWriter),
            Case("magic-circle.binding-two-valid-fixtures", MagicCirclePreparationBindingTests.DifferentValidPreparationCannotMutate),
            Case("magic-circle.family-general", MagicCircleFamilyAccessTests.GeneralFamilyGrantsItsFourChildren),
            Case("magic-circle.family-restricted", MagicCircleFamilyAccessTests.RestrictedFamiliesDoNotBroadenScrollAccess),
            Case("magic-circle.family-unpublished", MagicCircleFamilyAccessTests.AbsentPublicationDoesNotGrantAccess),
            Case("magic-circle.family-foreign-parent", MagicCircleFamilyAccessTests.ForeignParentsCannotGrantOwnedVariants),
            Case("magic-circle.family-foreign-child", MagicCircleFamilyAccessTests.ForeignChildrenAndMalformedRootsAreIgnored),
            Case("magic-circle.foreign-known-encounter-identity", MagicCircleForeignContentTests.KnownEncounterAbilitiesArePassedOver),
            Case("magic-circle.foreign-other-named-ability", MagicCircleForeignContentTests.EveryOtherNamedAbilityStillCounts),
            Case("magic-circle.foreign-name-rule", MagicCircleForeignContentTests.NameRuleIsUnchanged),
            Case("magic-circle.scroll-probe-inventory-refusal", MagicCircleScrollProbeVerdictTests.InventoryRefusalNeedsAnOpenedMenu),
            Case("magic-circle.scroll-probe-second-copy", MagicCircleScrollProbeVerdictTests.SecondCopyNeedsAnOpenedMenu),
            Case("magic-circle.scroll-probe-belt-group", MagicCircleScrollProbeVerdictTests.BeltGroupOpensOnlyThroughAReachableHeader),
            Case("magic-circle.scroll-probe-belt-refusal", MagicCircleScrollProbeVerdictTests.BeltRefusalNeedsADeliveredClickAndNoSelection),
            Case("magic-circle.scroll-probe-command-witness", MagicCircleScrollProbeVerdictTests.CommandWitnessPreservesTheQueue),
            Case("magic-circle.scroll-probe-buff-instances", MagicCircleScrollProbeVerdictTests.ControlBuffComparisonIsByInstance),
            Case("magic-circle.scroll-probe-witness-lifetime", MagicCircleScrollProbeVerdictTests.WitnessesEndBeforeTimeResumes),
            Case("magic-circle.scroll-probe-interrupted-control", MagicCircleScrollProbeVerdictTests.InterruptedControlCastStillFailsIsolation),
            Case("magic-circle.scroll-probe-resumed-own-move", MagicCircleScrollProbeVerdictTests.ActorsOwnMoveMayRunAfterWithdrawal),
            Case("magic-circle.scroll-probe-release-late-actor", MagicCircleScrollProbeVerdictTests.InterruptedReleaseJudgesActorsFirstSeenBeforeTheClick),
            Case("magic-circle.scroll-probe-release-ownership", MagicCircleScrollProbeVerdictTests.InterruptedReleaseKeepsCasterOwnership),
            Case("magic-circle.binding-rejects-malformed", MagicCirclePreparationBindingTests.MalformedAndMismatchedBindingsFailClosed),
            Case("magic-circle.binding-immutable", MagicCirclePreparationBindingTests.ReceiptOwnsItsImmutableSnapshot),
            Case("elemental-terrain.total-level-duration", ElementalTreacherousPolicyTests.TotalLevelDuration),
            Case("elemental-terrain.material-and-reach", ElementalTreacherousPolicyTests.ExactMaterialAndGroundRequirements),
            Case("elemental-terrain.unknown-closed", ElementalTreacherousPolicyTests.UnknownEvidenceFailsClosed),
            Case("elemental-nereid.level-charisma", ElementalNereidPolicyTests.LevelAndCharismaBoundaries),
            Case("elemental-nereid.multiclass-current-stat", ElementalNereidPolicyTests.ChangedCharismaAndMulticlassLevel),
            Case("elemental-nereid.interruption-terminal", ElementalNereidPolicyTests.SavedOrInterruptedTargetsCannotBeReapplied),
            Case("elemental-nereid.reentry-expiration", ElementalNereidPolicyTests.ReentryCannotRerollOrExtendExpiredEffects),
            Case("teleportation.console-rows.covered", ConsoleRowChoiceTests.ACoveredRowGoesAtTheNextUpdate),
            Case("teleportation.console-rows.same-frame-choice", ConsoleRowChoiceTests.AChoiceInTheSameFrameClosesNothing),
            Case("teleportation.scroll.VisibleSelectionDoesNotMoveViewport", TeleportationScrollTests.VisibleSelectionDoesNotMoveViewport),
            Case("teleportation.scroll.SelectionAboveUsesSmallestScroll", TeleportationScrollTests.SelectionAboveUsesSmallestScroll),
            Case("teleportation.scroll.SelectionBelowUsesSmallestScroll", TeleportationScrollTests.SelectionBelowUsesSmallestScroll),
            Case("teleportation.scroll.FirstAndLastSourcesRemainReachable", TeleportationScrollTests.FirstAndLastSourcesRemainReachable),
            Case("teleportation.scroll.ShortContentDoesNotScroll", TeleportationScrollTests.ShortContentDoesNotScroll),
            Case("teleportation.scroll.OversizedRowHasStableTopAlignment", TeleportationScrollTests.OversizedRowHasStableTopAlignment),
            Case("teleportation.scroll.UnknownGeometryFailsClosed", TeleportationScrollTests.UnknownGeometryFailsClosed),
            Case("teleportation.layout.NativeActionsAndRowsFitAroundSelectedAnchor", TeleportationLayoutTests.NativeActionsAndRowsFitAroundSelectedAnchor),
            Case("teleportation.layout.LongListsScrollBeforeObscuringNativeActions", TeleportationLayoutTests.LongListsScrollBeforeObscuringNativeActions),
            Case("teleportation.layout.UnprovenOrInsufficientGeometryFailsClosed", TeleportationLayoutTests.UnprovenOrInsufficientGeometryFailsClosed),
            Case("teleportation.layout.RowWidthFollowsTheSettledNativeActionExtent", TeleportationLayoutTests.RowWidthFollowsTheSettledNativeActionExtent),
            Case("teleportation.layout.RenderedRowsMustStayInsideTheNativeExtent", TeleportationLayoutTests.RenderedRowsMustStayInsideTheNativeExtent),
            Case("teleportation.layout.SettlementButtonCarriesItsLabelWithNativePadding", TeleportationLayoutTests.SettlementButtonCarriesItsLabelWithNativePadding),
            Case("teleportation.layout.SettlementButtonWidthFailsClosedOnUnprovenGeometry", TeleportationLayoutTests.SettlementButtonWidthFailsClosedOnUnprovenGeometry),
            Case("teleportation.scrolls.ScrollItemsUseApprovedEconomicsAndCanonicalSpells", TeleportationBlueprintContractTests.ScrollItemsUseApprovedEconomicsAndCanonicalSpells),
            Case("teleportation.scrolls.ScrollVendorStockUsesVerifiedTablesAndFiniteBatches", TeleportationBlueprintContractTests.ScrollVendorStockUsesVerifiedTablesAndFiniteBatches),
            Case("teleportation.oracle.OracleLevelSixMergePreservesForeignEntriesOnce", TeleportationOracleRecallTests.OracleLevelSixMergePreservesForeignEntriesOnce),
            Case("teleportation.oracle.OracleMergeFailsClosedOnNullEntries", TeleportationOracleRecallTests.OracleMergeFailsClosedOnNullEntries),
            Case("teleportation.oracle.ReconcilerSourceContract", TeleportationOracleRecallTests.ReconcilerSourceContract),
            Case("teleportation.oracle.BasePublicationPreservedContract", TeleportationOracleRecallTests.BasePublicationPreservedContract),
            Case("teleportation.oracle.ScrollIdentityPreservedContract", TeleportationOracleRecallTests.ScrollIdentityPreservedContract),
            Case("teleportation.favoredClass.VariantsMergePublishesOnceAndPreservesEntries", WordOfRecallFavoredClassTests.VariantsMergePublishesOnceAndPreservesEntries),
            Case("teleportation.favoredClass.VariantsMergeFailsClosedOnNullEntries", WordOfRecallFavoredClassTests.VariantsMergeFailsClosedOnNullEntries),
            Case("teleportation.favoredClass.ReconcilerFavoredClassContract", WordOfRecallFavoredClassTests.ReconcilerFavoredClassContract),
            Case("teleportation.favoredClass.FavoredClassRouteScenarioContract", WordOfRecallFavoredClassTests.FavoredClassRouteScenarioContract),
            Case("teleportation.favoredClass.PersistenceDriverCleanupContract", WordOfRecallFavoredClassTests.PersistenceDriverCleanupContract),
            Case("teleportation.favoredClass.FavoredClassObserverContract", WordOfRecallFavoredClassTests.FavoredClassObserverContract),
            Case("teleportation.favoredClass.PublishAppendsOnceAndPreservesForeignEntries", FavoredClassVariantsTransactionTests.PublishAppendsOnceAndPreservesForeignEntries),
            Case("teleportation.favoredClass.SecondPassRetainsExactAssignedArray", FavoredClassVariantsTransactionTests.SecondPassRetainsExactAssignedArray),
            Case("teleportation.favoredClass.AlreadyCorrectArrayIsNotReplaced", FavoredClassVariantsTransactionTests.AlreadyCorrectArrayIsNotReplaced),
            Case("teleportation.favoredClass.FailureAfterAssignmentRestoresOwnedState", FavoredClassVariantsTransactionTests.FailureAfterAssignmentRestoresOwnedState),
            Case("teleportation.favoredClass.ForeignMutationAfterAssignmentRefusesRestore", FavoredClassVariantsTransactionTests.ForeignMutationAfterAssignmentRefusesRestore),
            Case("teleportation.favoredClass.NullEntryFailsClosedBeforeAnyWrite", FavoredClassVariantsTransactionTests.NullEntryFailsClosedBeforeAnyWrite),
            Case("teleportation.favoredClass.CacheWriterFailureRollsBackInstalledArray", FavoredClassVariantsTransactionTests.CacheWriterFailureRollsBackInstalledArray),
            Case("teleportation.favoredClass.WriterThatChangesTargetThenThrowsIsRolledBack", FavoredClassVariantsTransactionTests.WriterThatChangesTargetThenThrowsIsRolledBack),
            Case("teleportation.favoredClass.RestorationFailurePreservesOriginalAndRestorationFailures", FavoredClassVariantsTransactionTests.RestorationFailurePreservesOriginalAndRestorationFailures),
            Case("teleportation.favoredClass.RestorationRefusalDuringPublicationFailureRefuses", FavoredClassVariantsTransactionTests.RestorationRefusalDuringPublicationFailureRefuses),
            Case("teleportation.favoredClass.ResolutionDistinguishesAbsentMalformedAndAmbiguous", FavoredClassVariantsTransactionTests.ResolutionDistinguishesAbsentMalformedAndAmbiguous),
            Case("teleportation.favoredClass.MalformedSelectionContractTargetsNeverResolve", FavoredClassVariantsTransactionTests.MalformedSelectionContractTargetsNeverResolve),
            Case("teleportation.presentation.ScrollFailureNamesTheActualReaderAndVerifiedExpenditure", TeleportationContextTests.ScrollFailureNamesTheActualReaderAndVerifiedExpenditure),
            Case("teleportation.presentation.PreparedRowIncludesCurrentCount", TeleportationContextTests.PreparedRowIncludesCurrentCount),
            Case("teleportation.presentation.CompactRowUsesTitleAndDetailLines", TeleportationContextTests.CompactRowUsesTitleAndDetailLines),
            Case("teleportation.presentation.CompactSpontaneousRowNamesLevelAndBookWhenAmbiguous", TeleportationContextTests.CompactSpontaneousRowNamesLevelAndBookWhenAmbiguous),
            Case("teleportation.presentation.SettlementLabelDistinguishesNativeTeleport", TeleportationContextTests.SettlementLabelDistinguishesNativeTeleport),
            Case("teleportation.presentation.ArrivalMessagesUseOutcomeAppropriateSentences", TeleportationContextTests.ArrivalMessagesUseOutcomeAppropriateSentences),
            Case("teleportation.presentation.GreaterTeleportSuccessAnnouncementIsSuppressed", TeleportationContextTests.GreaterTeleportSuccessAnnouncementIsSuppressed),
            Case("teleportation.presentation.ScrollRowsUseSharedStockWording", TeleportationContextTests.ScrollRowsUseSharedStockWording),
            Case("teleportation.sources.ScrollSourcesNeedNoSpellbookFacts", TeleportationContextTests.ScrollSourcesNeedNoSpellbookFacts),
            Case("teleportation.presentation.SpontaneousRowsIncludeCorrectLevelAndPlural", TeleportationContextTests.SpontaneousRowsIncludeCorrectLevelAndPlural),
            Case("teleportation.presentation.AmbiguousCasterRowsNameTheBook", TeleportationContextTests.AmbiguousCasterRowsNameTheBook),
            Case("teleportation.presentation.ConfirmationShowsExactOddsAndOrdinaryCount", TeleportationContextTests.ConfirmationShowsExactOddsAndOrdinaryCount),
            Case("teleportation.presentation.ExactSpellConfirmationHasNoDestinationOdds", TeleportationContextTests.ExactSpellConfirmationHasNoDestinationOdds),
            Case("teleportation.presentation.RecallConfirmationNamesSelectedDestination", TeleportationContextTests.RecallConfirmationNamesSelectedDestination),
            Case("teleportation.travelers.ActivePartyOrderIsPreserved", TeleportationTravelerTests.ActivePartyOrderIsPreserved),
            Case("teleportation.travelers.AssociatedUnitsTravelWithTheirOwners", TeleportationTravelerTests.AssociatedUnitsTravelWithTheirOwners),
            Case("teleportation.travelers.ChainedAssociationDoesNotDependOnEnumerationOrder", TeleportationTravelerTests.ChainedAssociationDoesNotDependOnEnumerationOrder),
            Case("teleportation.travelers.DetachedAndInactiveAssociationsAreExcluded", TeleportationTravelerTests.DetachedAndInactiveAssociationsAreExcluded),
            Case("teleportation.travelers.MissingActiveCanonicalUnitFailsClosed", TeleportationTravelerTests.MissingActiveCanonicalUnitFailsClosed),
            Case("teleportation.travelers.AmbiguousCanonicalIdentityFailsClosed", TeleportationTravelerTests.AmbiguousCanonicalIdentityFailsClosed),
            Case("teleportation.travelers.UnrelatedCyclesCannotCreateTravelers", TeleportationTravelerTests.UnrelatedCyclesCannotCreateTravelers),
            Case("teleportation.world.PrebuiltSettlementDoesNotEstablishCapital", TeleportationWorldMapTests.PrebuiltSettlementDoesNotEstablishCapital),
            Case("teleportation.world.EstablishedCapitalRequiresExactOwnedAnchor", TeleportationWorldMapTests.EstablishedCapitalRequiresExactOwnedAnchor),
            Case("teleportation.world.UnknownCapitalDoesNotGuess", TeleportationWorldMapTests.UnknownCapitalDoesNotGuess),
            Case("teleportation.world.DestinationReadsCannotCreateCampaignState", TeleportationWorldMapTests.DestinationReadsCannotCreateCampaignState),
            Case("teleportation.world.NativeContextRequiresCurrentWorldMapAndParty", TeleportationWorldMapTests.NativeContextRequiresCurrentWorldMapAndParty),
            Case("teleportation.resource.PreparedSingleUsesAndReverseOrder", TeleportationResourceTests.PreparedSingleUsesAndReverseOrder),
            Case("teleportation.resource.OppositionGroupsCountOnce", TeleportationResourceTests.OppositionGroupsCountOnce),
            Case("teleportation.resource.SpentAndUnrelatedIgnored", TeleportationResourceTests.SpentAndUnrelatedIgnored),
            Case("teleportation.resource.PartialAndBrokenGroupsFailClosed", TeleportationResourceTests.PartialAndBrokenGroupsFailClosed),
            Case("teleportation.resource.UnknownNativeSlotsFailClosed", TeleportationResourceTests.UnknownNativeSlotsFailClosed),
            Case("teleportation.resource.SpontaneousDeltaIsExact", TeleportationResourceTests.SpontaneousDeltaIsExact),
            Case("teleportation.resource.PreparedDeltaIsExact", TeleportationResourceTests.PreparedDeltaIsExact),
            Case("teleportation.resource.TopologyChangesFailClosed", TeleportationResourceTests.TopologyChangesFailClosed),
            Case("teleportation.resource.AllSingleUseDeltas", TeleportationResourceTests.AllSingleUseDeltas),
            Case("teleportation.resource.OtherOperationCannotBeCompensated", TeleportationResourceTests.OtherOperationCannotBeCompensated),
            Case("teleportation.mishap.NativeStateSurroundsEveryExactDamagePacket", TeleportationMishapTests.NativeStateSurroundsEveryExactDamagePacket),
            Case("teleportation.mishap.NewNativeDeathExcludesSubsequentMishaps", TeleportationMishapTests.NewNativeDeathExcludesSubsequentMishaps),
            Case("teleportation.mishap.PrecedingIndirectDamageCanInvalidateTheNextTarget", TeleportationMishapTests.PrecedingIndirectDamageCanInvalidateTheNextTarget),
            Case("teleportation.mishap.UnconsciousLivingUnitsStillTakeEachMishap", TeleportationMishapTests.UnconsciousLivingUnitsStillTakeEachMishap),
            Case("teleportation.mishap.InvalidRollsAndNativeErrorsAreNotSilentlyReplaced", TeleportationMishapTests.InvalidRollsAndNativeErrorsAreNotSilentlyReplaced),
            Case("teleportation.NoSourcePreservesNative", TeleportationContextTests.NoSourcePreservesNative),
            Case("teleportation.InvalidPointsPreserveNative", TeleportationContextTests.InvalidPointsPreserveNative),
            Case("teleportation.SupportedKindsAndNativeVisit", TeleportationContextTests.SupportedKindsAndNativeVisit),
            Case("teleportation.DestinationReasonsAreExact", TeleportationContextTests.DestinationReasonsAreExact),
            Case("teleportation.ForbiddenCatalogIsStableAndVersioned", TeleportationContextTests.ForbiddenCatalogIsStableAndVersioned),
            Case("teleportation.ActionsOrderAndCounts", TeleportationContextTests.ActionsOrderAndCounts),
            Case("teleportation.RecallUsesOnlyLockedDestination", TeleportationContextTests.RecallUsesOnlyLockedDestination),
            Case("teleportation.DistinctBooksAndEquivalentVariants", TeleportationContextTests.DistinctBooksAndEquivalentVariants),
            Case("teleportation.ReopeningRecalculatesAvailability", TeleportationContextTests.ReopeningRecalculatesAvailability),
            Case("teleportation.EveryWorldMapBlockOmitsActions", TeleportationContextTests.EveryWorldMapBlockOmitsActions),
            Case("teleportation.OnlyRealUsableSpellSources", TeleportationContextTests.OnlyRealUsableSpellSources),
            Case("teleportation.CancellationAndStalenessSpendNothing", TeleportationContextTests.CancellationAndStalenessSpendNothing),
            Case("teleportation.PreparedAndSpontaneousSpendOnce", TeleportationContextTests.PreparedAndSpontaneousSpendOnce),
            Case("teleportation.OnlyVerifiedNativePreservationAllowsUnspentScrollUse", TeleportationContextTests.OnlyVerifiedNativePreservationAllowsUnspentScrollUse),
            Case("teleportation.ProvenPreEffectFailureCompensates", TeleportationContextTests.ProvenPreEffectFailureCompensates),
            Case("teleportation.AmbiguousOrPostEffectFailureNeverRefunds", TeleportationContextTests.AmbiguousOrPostEffectFailureNeverRefunds),
            Case("teleportation.AlternateDistancePreferenceAndExclusions", TeleportationContextTests.AlternateDistancePreferenceAndExclusions),
            Case("teleportation.AlternateSeverityAndInjectedSelection", TeleportationContextTests.AlternateSeverityAndInjectedSelection),
            Case("teleportation.NoAlternateDoesNotRollOrPromote", TeleportationContextTests.NoAlternateDoesNotRollOrPromote),
            Case("teleportation.EveryRulesOutcomeConsumesOneUse", TeleportationContextTests.EveryRulesOutcomeConsumesOneUse),
            Case("teleportation.MishapsCoverLivingTravelersAndAccumulate", TeleportationContextTests.MishapsCoverLivingTravelersAndAccumulate),
            Case("teleportation.DefensiveMishapCapStaysSpentAtOrigin", TeleportationContextTests.DefensiveMishapCapStaysSpentAtOrigin),
            Case("teleportation.ExactSpellsNeverRollDestinationOrDamage", TeleportationContextTests.ExactSpellsNeverRollDestinationOrDamage),
            Case("teleportation.RulesFailureLoggingCannotRefund", TeleportationContextTests.RulesFailureLoggingCannotRefund),
            Case("teleportation.arrival.CrossedBoundariesOnly", TeleportationArrivalTests.CrossedBoundariesOnly),
            Case("teleportation.arrival.PartialStartAndRevisits", TeleportationArrivalTests.PartialStartAndRevisits),
            Case("teleportation.arrival.NativeStopsDoNotCountBeyondArrival", TeleportationArrivalTests.NativeStopsDoNotCountBeyondArrival),
            Case("teleportation.arrival.NonPointEndsAndInactivePointsExcluded", TeleportationArrivalTests.NonPointEndsAndInactivePointsExcluded),
            Case("teleportation.arrival.CompletionIsIdempotentAndRequiresProgress", TeleportationArrivalTests.CompletionIsIdempotentAndRequiresProgress),
            Case("teleportation.arrival.InvalidGeometryFailsClosed", TeleportationArrivalTests.InvalidGeometryFailsClosed),
            Case("teleportation.arrival.SaveOwnedObserverContract", TeleportationArrivalTests.SaveOwnedObserverContract),
            Case("teleportation.exploration.StationaryArrivalSuppressesRepeatedTicks", TeleportationExplorationTests.StationaryArrivalSuppressesRepeatedTicks),
            Case("teleportation.exploration.NativeWalkingReleases", TeleportationExplorationTests.NativeWalkingReleases),
            Case("teleportation.exploration.ChangedPointOrMapReleases", TeleportationExplorationTests.ChangedPointOrMapReleases),
            Case("teleportation.exploration.TravelWhileDisabledDoesNotRetainOldSuppression", TeleportationExplorationTests.TravelWhileDisabledDoesNotRetainOldSuppression),
            Case("teleportation.exploration.SavedBoundaryRoundTripsInvariantly", TeleportationExplorationTests.SavedBoundaryRoundTripsInvariantly),
            Case("teleportation.exploration.LegacyCampaignHasNoBoundary", TeleportationExplorationTests.LegacyCampaignHasNoBoundary),
            Case("teleportation.exploration.OrdinaryWalkingReleasesMalformedSavedData", TeleportationExplorationTests.OrdinaryWalkingReleasesMalformedSavedData),
            Case("teleportation.exploration.InvalidBoundariesFailClosed", TeleportationExplorationTests.InvalidBoundariesFailClosed),
            Case("teleportation.readers.NativeChecksDetermineSuccess", TeleportationReaderTests.NativeChecksDetermineSuccess),
            Case("teleportation.readers.GuaranteedReaderBeatsFallibleAndWinsTies", TeleportationReaderTests.GuaranteedReaderBeatsFallibleAndWinsTies),
            Case("teleportation.readers.BestActualChanceBeatsHighestDisplayedSkill", TeleportationReaderTests.BestActualChanceBeatsHighestDisplayedSkill),
            Case("teleportation.readers.TiesRemainStableAndUnsupportedChancesAreNotInvented", TeleportationReaderTests.TiesRemainStableAndUnsupportedChancesAreNotInvented),
            Case("teleportation.reader.grouped-stock", TeleportationContextTests.EquivalentScrollReadersProduceOneStockRow),
            Case("teleportation.reader.stable-group-identity", TeleportationContextTests.ScrollReaderChangesPreserveActionIdentity),
            Case("teleportation.reader.per-variant-selection", TeleportationContextTests.BestReaderIsSelectedForEachSpellAndVariant),
            Case("teleportation.reader.unsupported-comparison", TeleportationContextTests.UnsupportedReaderComparisonStaysExplicit),
            Case("teleportation.reader.ordinary-teleport-judged-once", TeleportationContextTests.OrdinaryTeleportIsJudgedOncePerComposition),
            Case("teleportation.reader.shared-familiarity-reading", TeleportationContextTests.SharedFamiliarityReadingFollowsTheSavedText),
            Case("teleportation.reader.handler-metadata", TeleportationContextTests.HandlerMetadataAnswersAreUnchanged),
            Case("teleportation.ExactD100Tables", TeleportationPolicyTests.ExactD100Tables),
            Case("teleportation.InvalidRollsFailClosed", TeleportationPolicyTests.InvalidRollsFailClosed),
            Case("teleportation.SeverityIsMonotonic", TeleportationPolicyTests.SeverityIsMonotonic),
            Case("teleportation.BucketsPartitionAllRanks", TeleportationPolicyTests.BucketsPartitionAllRanks),
            Case("teleportation.FamiliarityUsesOnlyRecordedArrivals", TeleportationPolicyTests.FamiliarityUsesOnlyRecordedArrivals),
            Case("teleportation.MigrationIsIdempotentAndRoundTrips", TeleportationPolicyTests.MigrationIsIdempotentAndRoundTrips),
            Case("teleportation.CorruptLedgerFailsClosed", TeleportationPolicyTests.CorruptLedgerFailsClosed),
            Case("teleportation.SpecialistCacheRestoresOnlyTheNativeInvariant", TeleportationPolicyTests.SpecialistCacheRestoresOnlyTheNativeInvariant),
            Case("teleportation.BeginPolicySeparatesModalBlockingFromPresenterAvailability", TeleportationPolicyTests.BeginPolicySeparatesModalBlockingFromPresenterAvailability),
            Case("teleportation.ViewportHeightIncludesSeparatorContent", TeleportationPolicyTests.ViewportHeightIncludesSeparatorContent),

            Case("elemental-chargen.alternate-racial-route", ElementalCharacterCreationRoutingTests.AlternateTraitFactoryUsesRacialRouteAndPublishedChoices),
            Case("elemental-traits.completion-marker-revisions", ElementalAlternateTraitPolicyTests.CompletionMarkersPreserveReplacementAndLegacyRevisionContracts),
            Case("elemental-visuals.native-retention", ElementalVisualResourceRetentionTests.RetainsOwnedIdentitiesAndSharedAssetsWithoutChangingForeignEntries),
            Case("elemental-visuals.retention-preflight", ElementalVisualResourceRetentionTests.InvalidRetentionPlansCannotPartiallyMutateNativeCollections),
            Case("elemental-chargen.heritage-native-route", ElementalCharacterCreationRoutingTests.HeritageFactoryUsesObservedNativeHeritageRoute),
            Case("elemental-chargen.native-revision-coverage", ElementalCharacterCreationRoutingTests.NativeRevisionPlansCoverLegalTransitionsAndAllHeritages),
            Case("elemental-chargen.native-player-respec", ElementalCharacterCreationRoutingTests.FullNativeRespecPlanPreservesOriginalAndSpentIdentities),
            Case("elemental-chargen.respec-owned-snapshot", ElementalCharacterCreationRoutingTests.RespecCapturePreservesOnlyObservedOwnedIdentities),
            Case("elemental-chargen.respec-never-refills", ElementalCharacterCreationRoutingTests.RespecPreservationNeverRefillsOrExceedsCurrentCapacity),
            Case("elemental-chargen.native-respec-blood-spent", ElementalCharacterCreationRoutingTests.NativeRespecBloodExpenditureSurvivesRemovalAndLowerLevel),
            Case("elemental-traits.native-turn-owned-action-costs", ElementalCharacterCreationRoutingTests.NativeTraitTurnFixtureOwnsActionsAndRestoration),
            Case("elemental-chargen.native-creator-fixture", ElementalCharacterCreationRoutingTests.NativeCreatorFixtureIsScopedAndReportsAcceptanceSeparately),
            Case("elemental-chargen.disabled-control-boundary", ElementalCharacterCreationRoutingTests.DisabledControlCannotBootstrapProductionOrCommitCampaign),
            Case("elemental-chargen.observation-identity", ElementalCharacterCreationRoutingTests.ObservationIdentityUsesReferences),
            Case("elemental-chargen.array-contract", ElementalCharacterCreationRoutingTests.ArraysDistinguishIdentityOrderAndNull),
            Case("elemental-chargen.observer-read-only", ElementalCharacterCreationRoutingTests.ObserverCannotOperateCharacterCreator),
            Case("martial-performance.identity", MartialPerformanceCompatibilityTests.ExactOptionalIdentityContract),
            Case("martial-performance.absent", MartialPerformanceCompatibilityTests.AbsentProviderIsInert),
            Case("martial-performance.wrong-contract", MartialPerformanceCompatibilityTests.WrongProviderContractFailsClosed),
            Case("martial-performance.rollback", MartialPerformanceCompatibilityTests.RollbackRestoresExactOriginalState),
            Case("martial-performance.catalog", MartialPerformanceCompatibilityTests.ActiveCatalogIsExactAndOrdered),
            Case("martial-performance.modules", MartialPerformanceCompatibilityTests.ModuleDisabledCategoriesAreAbsent),
            Case("martial-performance.idempotence", MartialPerformanceCompatibilityTests.RepeatedPublicationIsIdempotent),
            Case("martial-performance.proficiency", MartialPerformanceCompatibilityTests.AuthoritativeProficiencyPolicy),
            Case("martial-performance.preview", MartialPerformanceCompatibilityTests.PreviewUnitProficiencyPathIsNative),
            Case("martial-performance.effect-shape", MartialPerformanceCompatibilityTests.SelectedEffectMatchesNativeShape),
            Case("martial-performance.transaction", MartialPerformanceCompatibilityTests.BootstrapAndManifestAreTransactional),
            Case("craft-magic-items.absent", CraftMagicItemsCompatibilityTests.AbsentDependencyIsInert),
            Case("craft-magic-items.contract-supported", CraftMagicItemsCompatibilityTests.ContractProbeAcceptsExactShape),
            Case("craft-magic-items.contract-rejected", CraftMagicItemsCompatibilityTests.ContractProbeRejectsMissingMembers),
            Case("craft-magic-items.mundane-ui-patch-shape", CraftMagicItemsCompatibilityTests.MundaneUiPatchShapeIsExact),
            Case("craft-magic-items.mundane-ui-route", CraftMagicItemsCompatibilityTests.MundaneUiRouteIsStable),
            Case("craft-magic-items.mundane-ui-failure", CraftMagicItemsCompatibilityTests.MundaneUiFailureIsDeferred),
            Case("craft-magic-items.catalog", CraftMagicItemsCompatibilityTests.CatalogConstructionIsExact),
            Case("craft-magic-items.idempotence", CraftMagicItemsCompatibilityTests.RegistrationPolicyIsIdempotent),
            Case("craft-magic-items.feature-matrix", CraftMagicItemsCompatibilityTests.FeatureModuleMatrixIsExact),
            Case("craft-magic-items.reliable", CraftMagicItemsCompatibilityTests.ReliableApplicabilityIsMarkerExact),
            Case("craft-magic-items.ammunition", CraftMagicItemsCompatibilityTests.AmmunitionBatchEconomicsAreExact),
            Case("craft-magic-items.ammunition-project-policy", CraftMagicItemsCompatibilityTests.AmmunitionProjectMigrationIsExact),
            Case("craft-magic-items.tooltip-markers", CraftMagicItemsCompatibilityTests.InternalTooltipMarkersAreExact),
            Case("craft-magic-items.custom-integrity", CraftMagicItemsCompatibilityTests.CustomBlueprintIntegrityBoundaryIsExact),
            Case("craft-magic-items.lifecycle-package", CraftMagicItemsCompatibilityTests.LifecycleAndPackagingRemainOptional),
            Case("favored-class.rank-divisor-four-decomposition", FavoredClassRankPolicyTests.DivisorFourDecompositionMatchesHostFacts),
            Case("favored-class.rank-golden-examples", FavoredClassRankPolicyTests.GoldenExamplesMatchTheCharter),
            Case("favored-class.rank-undine-monk-mixed", FavoredClassRankPolicyTests.UndineMonkMixedRateBundle),
            Case("favored-class.rank-every-rate-walk", FavoredClassRankPolicyTests.EveryRateAlternatesAndClosesAtItsCeiling),
            Case("favored-class.rank-divisor-six-twenty", FavoredClassRankPolicyTests.UncappedDivisorSixDoesNotStopAtEighteen),
            Case("favored-class.rank-inconsistent-fails-closed", FavoredClassRankPolicyTests.InconsistentRanksFailClosedAndBenefitStaysCapped),
            Case("favored-class.rank-invalid-rejected", FavoredClassRankPolicyTests.InvalidRatesAndCountsAreRejected),
            Case("favored-class.catalog-inventory-counts", FavoredClassCatalogTests.InventoryReconcilesToTheCharterCounts),
            Case("favored-class.catalog-dispositions", FavoredClassCatalogTests.DispositionsMatchTheAdoptedScope),
            Case("favored-class.catalog-row-effects", FavoredClassCatalogTests.EveryScheduledRowReachesAnEffectAndNoOtherRowDoes),
            Case("favored-class.catalog-rates-caps", FavoredClassCatalogTests.RatesCapsAndSourceCorrectionsAreExact),
            Case("favored-class.catalog-distinct-variants", FavoredClassCatalogTests.DistinctVariantsKeepTheirOwnRatesAndProfiles),
            Case("favored-class.catalog-adaptation-disclosure", FavoredClassCatalogTests.AdaptationsDiscloseTheirOmissions),
            Case("favored-class.eligibility-race-menus", FavoredClassEligibilityTests.GunslingerMenusForEverySourceAddressableRace),
            Case("favored-class.eligibility-alias-routes", FavoredClassEligibilityTests.AliasRoutesNeverDuplicateOrMultiply),
            Case("favored-class.eligibility-mostly-human", FavoredClassEligibilityTests.MostlyHumanGrantsHumanAccessOnlyToGeniekin),
            Case("favored-class.eligibility-bounded-graph", FavoredClassEligibilityTests.UnknownCyclicAndDuplicateEvidenceIsBounded),
            Case("favored-class.eligibility-absent-provider", FavoredClassEligibilityTests.AbsentProvidersRemoveOnlyTheirRoute),
            Case("favored-class.eligibility-race-identities", FavoredClassEligibilityTests.RaceIdentitiesAreExactAndComplete),
            Case("favored-class.host-identities-merge-ids", FavoredClassHostContractTests.HostIdentitiesDeriveFromTheClassGuid),
            Case("favored-class.host-exact-binary", FavoredClassHostContractTests.ExactQualifiedBinaryIsAccepted),
            Case("favored-class.host-absent-disabled", FavoredClassHostContractTests.AbsentDisabledAndUnloadedHostsAreInactive),
            Case("favored-class.host-same-version-rejected", FavoredClassHostContractTests.SameVersionDifferentBinaryIsRejected),
            Case("favored-class.host-readiness", FavoredClassHostContractTests.ReadinessRequiresCompleteInitializationAndGunslinger),
            Case("compatibility.live-provider", LocalizedCompatibilityTests.OneRunningProviderIsNamed),
            Case("compatibility.live-provider-wait", LocalizedCompatibilityTests.WaitingForAProviderEnds),
            Case("compatibility.live-provider-deadlines", LocalizedCompatibilityTests.TheRewardsAndTheCombinationShareOneDeadline),
            Case("favored-class.elemental-verdict-needs-measurements", LocalizedCompatibilityTests.AnElementalVerdictNeedsItsMeasurements),
            Case("compatibility.declared-provider-request", LocalizedCompatibilityTests.OnlyTheTwoObserversMayDeclareAPair),
            Case("favored-class.host-other-hash", LocalizedCompatibilityTests.AnotherHashAloneStillRefuses),
            Case("favored-class.host-separate-routes", LocalizedCompatibilityTests.EachRouteNeedsOnlyItsOwnBehavior),
            Case("favored-class.host-other-build-readiness", LocalizedCompatibilityTests.VerifiedCodeStillNeedsAFinishedHost),
            Case("localized-compat.reader-rebuilt", ResolvedMethodTextTests.RebuiltAndTranslatedCodeReadsTheSame),
            Case("localized-compat.reader-changed", ResolvedMethodTextTests.ChangedBehaviorReadsDifferently),
            Case("localized-compat.reader-unreadable", ResolvedMethodTextTests.UnreadableAndMisboundCodeMatchesNothing),
            Case("localized-compat.contracts-refuse", ResolvedMethodTextTests.ContractsRefuseWhatTheyDoNotKnow),
            Case("gun-chemist.stacking-localized-text", LocalizedCompatibilityTests.PairTextIsNotIdentity),
            Case("urban-barbarian.cotw-compatibility-graph", LocalizedCompatibilityTests.RageIsJudgedByItsFinishedGraph),
            Case("urban-barbarian.cotw-compatibility-text", LocalizedCompatibilityTests.UrbanStatusSaysWhatIsKnown),
            Case("favored-class.leaf-manifest-tail", FavoredClassLeafCatalogTests.ManifestTailIsExactlyTheCommittedIdentities),
            Case("favored-class.leaf-identities", FavoredClassLeafCatalogTests.EveryLeafHasACommittedIdentity),
            Case("favored-class.leaf-capacity-disclosure", FavoredClassLeafCatalogTests.LeafCapacitiesAndDisclosureFollowThePolicy),
            Case("favored-class.status-registry", FavoredClassLeafCatalogTests.StatusRegistryLogsEachStateOnce),
            Case("favored-class.gunslinger-counter-capacities", FavoredClassGunslingerCoreTests.EveryGunslingerCounterHasExactCapacities),
            Case("favored-class.gunslinger-conditions-disclosed", FavoredClassGunslingerCoreTests.ConditionsAreDisclosed),
            Case("favored-class.misfire-reduction-last", FavoredClassGunslingerCoreTests.MisfireReductionAppliesLastWithItsFloor),
            Case("favored-class.scatter-effective-threshold", FavoredClassGunslingerCoreTests.ScatterAggregateUsesTheEffectiveThreshold),
            Case("favored-class.confirmation-better-bonus", FavoredClassGunslingerCoreTests.ConfirmationPreservesTheBetterBonus),
            Case("favored-class.initiative-active-deed", FavoredClassGunslingerCoreTests.InitiativeImprovesOnlyTheActiveDeed),
            Case("favored-class.mechanics-authoritative-sites", FavoredClassGunslingerCoreTests.MechanicsLiveInTheAuthoritativeCalculations),
            Case("favored-class.settings-valid-file", FavoredClassSettingsTests.ValidFileSetsEveryControl),
            Case("favored-class.settings-integration-off", FavoredClassSettingsTests.DisabledIntegrationOffersNothing),
            Case("favored-class.settings-defaults-and-invalid", FavoredClassSettingsTests.DefaultsAndInvalidFilesUseTheCharterProfile),
            Case("favored-class.host-activation-transitions", FavoredClassHostGateTests.ActivationStartsInactiveAndFollowsTransitions),
            Case("favored-class.host-mechanics-truth-table", FavoredClassHostGateTests.MechanicsNeedIntegrationAndPublishedHost),
            Case("favored-class.host-commit-activates", FavoredClassHostGateTests.OnlyACommitActivatesTheHost),
            Case("favored-class.gate-decision-native", FavoredClassThresholdTests.GateDecisionMatchesTheNativeComponent),
            Case("favored-class.power-use-thresholds", FavoredClassThresholdTests.PowerUseThresholdsFollowTheEffectiveLevel),
            Case("favored-class.power-use-gates", FavoredClassThresholdTests.PowerUseGatesFollowTheEffectiveLevel),
            Case("favored-class.pet-sync-transitions", FavoredClassPetSyncTests.EveryTransitionKeepsOneProjection),
            Case("favored-class.pet-sync-plan", FavoredClassPetSyncTests.PlanDecisionsAreExact),
            Case("favored-class.pet-sync-wiring", FavoredClassPetSyncTests.ProjectionAndUnlinkHookAreWired),
            Case("favored-class.range-widening-success", FavoredClassPerformanceWideningTests.SuccessWidensRingAndRadiusTogether),
            Case("favored-class.range-widening-injected-failures", FavoredClassPerformanceWideningTests.InjectedFailuresRestoreRadiusAndRing),
            Case("favored-class.range-widening-ringless-deferred", FavoredClassPerformanceWideningTests.RinglessAndDeferredTargetsAreDistinguished),
            Case("favored-class.scope-nested-restores-previous", FavoredClassScopeStackTests.NestedScopesRestoreThePreviousFrame),
            Case("favored-class.scope-exception-closes", FavoredClassScopeStackTests.AnExceptionClosesTheScopeAndKeepsTheOuterFrame),
            Case("favored-class.scope-guard-closes-stale-frame", FavoredClassScopeStackTests.AGuardClosesAFrameItsCalleeLeftOpen),
            Case("favored-class.scope-retry-after-failure", FavoredClassScopeStackTests.ARetryAfterAFailureOpensAFreshScope),
            Case("favored-class.scope-finally-sources", FavoredClassScopeStackTests.ScopesCloseInFinallyBlocks),
            Case("favored-class.range-text-follows-live-outcome", FavoredClassRangePresentationTests.FailedOrDeferredLiveAreasKeepTheTextNative),
            Case("favored-class.range-text-no-memory", FavoredClassRangePresentationTests.WithoutALiveAreaTheConfiguredRangeShows),
            Case("favored-class.range-group-success-beside-native", FavoredClassRangePresentationTests.ASuccessBesideNativeSiblingsNeverWidensAlone),
            Case("favored-class.range-group-success-beside-deferred", FavoredClassRangePresentationTests.ASuccessBesideADeferredSiblingIsHeld),
            Case("favored-class.range-group-unverifiable-rollback", FavoredClassRangePresentationTests.AnUnverifiableRollbackEndsTheArea),
            Case("favored-class.range-group-end-throws", FavoredClassRangePresentationTests.AnEndThatThrowsKeepsTheAreaTracked),
            Case("favored-class.range-group-end-no-op", FavoredClassRangePresentationTests.AnEndThatDoesNothingKeepsTheAreaTracked),
            Case("favored-class.range-group-data-unavailable", FavoredClassRangePresentationTests.UnavailableDataKeepsTheAreaTracked),
            Case("favored-class.range-group-liveness-throws", FavoredClassRangePresentationTests.ALivenessReadThatThrowsForgetsNothing),
            Case("favored-class.range-group-no-untracked-widened", FavoredClassRangePresentationTests.NoUntrackedWidenedAreaBesideNativeText),
            Case("favored-class.range-group-toggle-lineage", FavoredClassRangePresentationTests.TheRunningBuffIsAnAncestorOfItsArea),
            Case("favored-class.range-group-invariant", FavoredClassRangePresentationTests.LiveAreasAndTextAlwaysAgree),
            Case("favored-class.range-text-sources", FavoredClassRangePresentationTests.PresentationIsWired),
            Case("favored-class.revelation-scope-active", FavoredClassScopeActivityTests.OnlyActiveRevelationScopesGiveBenefits),
            Case("favored-class.scope-activity-sources", FavoredClassScopeActivityTests.InactiveScopesAreWired),
            Case("mostly-human.policy-inventory", ElementalMostlyHumanTests.PolicyInventoryIsExact),
            Case("mostly-human.manifest-block", ElementalMostlyHumanTests.ManifestBlockFollowsTheFavoredClassBlock),
            Case("mostly-human.factory-keeps-race-identity", ElementalMostlyHumanTests.FactoryAddsAHeritageChoiceWithoutTouchingRaceIdentity),
            Case("mostly-human.host-bridge-scope", ElementalMostlyHumanTests.HostBridgeIsExactlyScoped),
            Case("mostly-human.host-bridge-permission", ElementalMostlyHumanTests.HostBridgeAddsOnlyMostlyHumanGeniekin),
            Case("favored-class.aura-native-read-point", FavoredClassAdvancedTests.AuraIncrementFoldsIntoTheNativeMoraleModifier),
            Case("favored-class.pet-armor-current-pet", FavoredClassAdvancedTests.PetArmorFollowsTheCurrentQualifiedPetOnly),
            Case("favored-class.improved-feature-availability", FavoredClassAdvancedTests.ImprovedFeatureRuleExcludesOnlyFullReplacement),
            Case("favored-class.power-half-level-dc", FavoredClassPowerTests.HalfLevelDcDeltaIsExact),
            Case("favored-class.power-target-rows", FavoredClassPowerTests.PowerTargetsFollowTheirOwnRows),
            Case("favored-class.power-elemental-resistance-gates", FavoredClassPowerTests.ElementalResistanceMovesOnlyItsOwnGates),
            Case("favored-class.power-effective-level-scope", FavoredClassPowerTests.EffectiveLevelIsScopedToTheChosenPower),
            Case("favored-class.stored-plan-same-level-target", FavoredClassPowerTests.StoredPlanScopesItsSameLevelTarget),
            Case("favored-class.dependency-warning-classifies", FavoredClassDependencyWarningTests.MissingReferencesAreClassifiedByProof),
            Case("favored-class.dependency-warning-text", FavoredClassDependencyWarningTests.WarningTextIsPreciseAndSafe),
            Case("favored-class.dependency-warning-hooks", FavoredClassDependencyWarningTests.HooksOnlyObserve),
            Case("favored-class.power-eligible-bloodlines", FavoredClassPowerTests.EligibleBloodlinesAreExact),
            Case("favored-class.icon-domain-census", FavoredClassIconTests.EveryLeafHasAnIconDonor),
            Case("favored-class.icon-never-blank", FavoredClassIconTests.BlankIconsAreNeverPublished),
            Case("favored-class.icon-catalog-donors", FavoredClassIconTests.CatalogRecordsEveryDonor),
            Case("favored-class.revelation-manifest", FavoredClassRevelationTests.ManifestIsTheAuditedImplementableSet),
            Case("favored-class.revelation-leaves", FavoredClassRevelationTests.RevelationLeavesAreCommittedCounters),
            Case("favored-class.revelation-resource-formula", FavoredClassRevelationTests.ResourceMaximumMatchesTheNativeFormula),
            Case("favored-class.revelation-adapter-scope", FavoredClassRevelationTests.AdaptersAreScopedToTheChosenRevelation),
            Case("favored-class.performance-manifest", FavoredClassPerformanceTests.ManifestIsTheAuditedAreaSet),
            Case("favored-class.performance-leaves", FavoredClassPerformanceTests.PerformanceLeavesAreCappedCounters),
            Case("favored-class.performance-radius", FavoredClassPerformanceTests.RadiusFollowsTheEarnedSteps),
            Case("favored-class.performance-hook-scope", FavoredClassPerformanceTests.RangeHookIsCasterAndInstanceScoped),
            Case("favored-class.performance-owner-text", FavoredClassPerformanceTests.OwnerTextStatesTheOwnersRange),
            Case("favored-class.runtime-scenarios-registered", FavoredClassSourceTests.RuntimeScenariosAreRegisteredEverywhere),
            Case("favored-class.source-invariants", FavoredClassSourceTests.IntegrationSourceInvariants),
            Case("favored-class.persistence-families", FavoredClassSourceTests.PersistenceFamiliesCoverEveryMechanicFamily),
            Case("better-vendors.catalog-fifty-entries", BetterVendorsProgressionTests.CatalogHasExactlyTheFiftyAuthorizedEntries),
            Case("better-vendors.catalog-reused-identities", BetterVendorsProgressionTests.ReusedCanonicalIdentitiesAreUnchanged),
            Case("better-vendors.catalog-manifest-append", BetterVendorsProgressionTests.ManifestAppendsExactlyTheNewIdentities),
            Case("manifest-note-exception.approved-note-passes-and-the-historical-hash-holds", ManifestNoteExceptionTests.ApprovedNotePassesAndTheHistoricalHashHolds),
            Case("manifest-note-exception.stale-or-unapproved-note-fails", ManifestNoteExceptionTests.StaleOrUnapprovedNoteFails),
            Case("manifest-note-exception.the-exception-covers-one-note-of-one-record", ManifestNoteExceptionTests.TheExceptionCoversOneNoteOfOneRecord),
            Case("manifest-note-exception.reordered-or-moved-records-fail", ManifestNoteExceptionTests.ReorderedOrMovedRecordsFail),
            Case("manifest-note-exception.the-second-historical-ledger-keeps-its-hash-under-the-same-exception", ManifestNoteExceptionTests.TheSecondHistoricalLedgerKeepsItsHashUnderTheSameException),
            Case("better-vendors.catalog-pricing", BetterVendorsProgressionTests.PricingFollowsTheCompleteEnchantmentPackage),
            Case("better-vendors.catalog-exclusions", BetterVendorsProgressionTests.ExcludedVariantsAndFamiliesAreAbsent),
            Case("better-vendors.catalog-modules", BetterVendorsProgressionTests.ModuleOwnershipIsExplicit),
            Case("better-vendors.catalog-visuals", BetterVendorsProgressionTests.VisualMappingsShareTheCanonicalFamilyVariant),
            Case("better-vendors.catalog-machine-readable", BetterVendorsProgressionTests.MachineReadableCatalogMatchesTheCode),
            Case("better-vendors.schedule-military-ranks", BetterVendorsProgressionTests.ScheduleMatchesTheVerifiedMilitaryRanks),
            Case("better-vendors.pass-catch-up", BetterVendorsProgressionTests.CatchUpPassClassifiesEveryCallAsCatchUp),
            Case("better-vendors.pass-current-tier", BetterVendorsProgressionTests.SingleCurrentRankCallIsBetterVendorsReplenishment),
            Case("better-vendors.pass-unsupported", BetterVendorsProgressionTests.UnsupportedCallsNeverStock),
            Case("better-vendors.pass-unwind", BetterVendorsProgressionTests.PassScopeUnwindsAfterAFailedCall),
            Case("better-vendors.pass-owner-thread", BetterVendorsProgressionTests.PassIsBoundToOneCampaignAndThread),
            Case("better-vendors.query-shape", BetterVendorsProgressionTests.OnlyTheOrdinaryTierQueryIsObserved),
            Case("better-vendors.plan-current-tier", BetterVendorsProgressionTests.CurrentTierEventAddsAndReplenishesItsTier),
            Case("better-vendors.plan-catch-up-call", BetterVendorsProgressionTests.CatchUpCallsNeverRegrantRecordedEntries),
            Case("better-vendors.plan-native-selection", BetterVendorsProgressionTests.BetterVendorsOwnSelectionIsNeverDuplicated),
            Case("better-vendors.plan-modules", BetterVendorsProgressionTests.EachContentModuleIsIndependent),
            Case("better-vendors.plan-milestones", BetterVendorsProgressionTests.CatchUpGrantsOnlyReachedMilestones),
            Case("better-vendors.plan-expansion-reenable", BetterVendorsProgressionTests.CatalogExpansionAndModuleReenablePreserveBookkeeping),
            Case("better-vendors.ledger", BetterVendorsProgressionTests.LedgerIsSortedIdempotentAndSaveLocal),
            Case("better-vendors.applier-partial-failure", BetterVendorsProgressionTests.ApplierRecordsOnlyObservedMutations),
            Case("better-vendors.catalog-degrades-closed", BetterVendorsProgressionTests.ProgressionContractFailuresDisableOnlyMerchantStock),
            Case("better-vendors.applier-uncertain-never-repeated", BetterVendorsProgressionTests.UncertainGrantsAreNeverRepeated),
            Case("better-vendors.reused-fixed-row-reconciliation", BetterVendorsProgressionTests.ModuleOffReconciliationTouchesOnlyReusedFixedRows),
            Case("better-vendors.lifecycle-fresh", BetterVendorsProgressionTests.FreshCampaignFollowsBetterVendorsEvents),
            Case("better-vendors.lifecycle-existing", BetterVendorsProgressionTests.ExistingCampaignCatchesUpExactlyOnce),
            Case("better-vendors.lifecycle-ordering", BetterVendorsProgressionTests.StockEventThenCatchUpAndCatchUpThenStockEvent),
            Case("better-vendors.lifecycle-native-first-catch-up", BetterVendorsProgressionTests.FirstTimeBetterVendorsCatchUpNeverDuplicatesMigration),
            Case("better-vendors.lifecycle-disable-switch", BetterVendorsProgressionTests.DisablingAndSwitchingPreserveBookkeeping),
            Case("better-vendors.contract-verified", BetterVendorsProgressionTests.VerifiedContractIsAccepted),
            Case("better-vendors.contract-fail-closed", BetterVendorsProgressionTests.UnverifiedContractsFailClosed),
            Case("better-vendors.status-once", BetterVendorsProgressionTests.StatusChangesAreReportedOnce),
            Case("better-vendors.hooks-narrow", BetterVendorsProgressionTests.AdapterHooksAreNarrowAndReadOnly),
            Case("better-vendors.acquisition-unchanged", BetterVendorsProgressionTests.OrdinaryAcquisitionPathsExcludeProgressionVariants),
            Case("better-vendors.bootstrap-registration", BetterVendorsProgressionTests.BootstrapRegistersUnconditionallyAfterIcons),
            Case("better-vendors.reliable-mechanics", BetterVendorsProgressionTests.ReliableProgressionVariantsUseCanonicalMechanics),
            Case("compat-attribution.asset-plans", CompatibilityAttributionTests.AssetPlansAreExact),
            Case("compat-attribution.asset-plan-fail-closed", CompatibilityAttributionTests.AssetPlansFailClosed),
            Case("compat-attribution.guarded-runtime-boundary", CompatibilityAttributionTests.GuardedRuntimeBoundaryIsExact),
            Case("compat-attribution.bounded-inventory-and-logs", CompatibilityAttributionTests.AssetInventoryAndLogCollectionAreBounded),
            Case("outfit-audit.guarded-boundary", GunslingerOutfitAuditTests.GuardedBoundaryIsExact),
            Case("outfit-audit.deterministic-read-only", GunslingerOutfitAuditTests.InventoryIsDeterministicAndReadOnly),
            Case("outfit-audit.evidence-manifest", GunslingerOutfitAuditTests.EvidenceManifestPreservesCatalog),
            Case("elemental-probe.identity", ElementalRaceDevelopmentProbeTests.ReservedIdentityIsExactAndUnique),
            Case("elemental-probe.guard", ElementalRaceDevelopmentProbeTests.GuardedScenarioWiringIsSaveFree),
            Case("elemental-races.class-clothing", ElementalRaceDevelopmentProbeTests.ClassClothingMatrixIsExactAndSaveFree),
            Case("elemental-probe.atomic-native-outfit", ElementalRaceDevelopmentProbeTests.ProbeIsAtomicNativeAndOutfitSafe),
            Case("elemental-races.identities", ElementalRaceProductionTests.StableManifestInventoryIsExact),
            Case("elemental-races.catalog", ElementalRaceProductionTests.CatalogMatchesApprovedRules),
            Case("elemental-heritages.catalog", ElementalHeritagePolicyTests.CatalogHasExactChoiceAndProviderInventory),
            Case("elemental-heritages.stats", ElementalHeritagePolicyTests.AbilityModifiersAndOverlayDeltasAreExact),
            Case("elemental-heritages.legacy-resolution", ElementalHeritagePolicyTests.LegacyAbsenceResolvesToGeneralAndInvalidStatesFailClosed),
            Case("elemental-heritages.sla-adaptations", ElementalHeritagePolicyTests.NativeDonorsAndProjectOwnedImplementationsAreExact),
            Case("elemental-feats.concealment-stops-when-settled", ElementalFeatPolicyTests.ConcealmentReadingStopsOnlyWhenSettled),
            Case("elemental-feats.native-audit", ElementalFeatPolicyTests.NativeAuditAndReleaseBPoliciesAreExact),
            Case("elemental-traits.catalog-slots", ElementalAlternateTraitPolicyTests.CatalogAndReplacementSlotsAreExact),
            Case("elemental-traits.passive-save-boundaries", ElementalAlternateTraitPassivePolicyTests.SavesUseOneExactRacialBonus),
            Case("elemental-traits.brazen-melee-boundaries", ElementalAlternateTraitPassivePolicyTests.BrazenFlameRequiresOneNativeMeleeHit),
            Case("elemental-traits.summon-insight-boundaries", ElementalSummonInsightPolicyTests.RequiresTypedTemporaryFamilySpell),
            Case("elemental-traits.blood-healing-cap", ElementalBloodPolicyTests.ActualHealingAndNativeBoundariesAreExact),
            Case("elemental-traits.blood-insight-save-matrix", ElementalBloodInsightPersistencePolicyTests.NativeFixtureCoverageIsExact),
            Case("elemental-traits.efreeti-combined-save-matrix", ElementalBloodInsightPersistencePolicyTests.EfreetiCombinedFixtureCoverageIsExact),
            Case("elemental-traits.crystalline-save-matrix", ElementalBloodInsightPersistencePolicyTests.CrystallineFixtureCoverageIsExact),
            Case("elemental-traits.breath-save-matrix", ElementalBloodInsightPersistencePolicyTests.BreathFixtureCoverageIsExact),
            Case("elemental-traits.visible-save-matrix", ElementalVisibleTraitPersistenceTests.PublishedInventoryDistinguishesHistoricalAndWaivedPersistenceCoverage),
            Case("elemental-traits.passive-sla-save-matrix", ElementalVisibleTraitPersistenceTests.PassiveSlaReplacementsAreExplicitlyRepresented),
            Case("elemental-traits.visible-matrix-isolation", ElementalVisibleTraitPersistenceTests.MatrixRequestsAreIndependentAndFailClosed),
            Case("elemental-traits.persistence-coverage-contract", ElementalPersistenceTraitCoverageTests.ScopeContractsPartitionThePublishedCatalog),
            Case("elemental-traits.persistence-coverage-plan", ElementalPersistenceTraitCoverageTests.FixturePlanSuppliesDeclaredCoverage),
            Case("elemental-traits.persistence-coverage-accepts", ElementalPersistenceTraitCoverageTests.EvaluatorAcceptsCompleteScopeEvidence),
            Case("elemental-traits.persistence-coverage-rejects", ElementalPersistenceTraitCoverageTests.EvaluatorRejectsIncompleteOrInexactEvidence),
            Case("elemental-traits.breeze-defense-boundary", ElementalBreezeKissedPolicyTests.ExactDefenseBoundary),
            Case("elemental-traits.breeze-mundane-ability-sources", ElementalBreezeKissedPolicyTests.ExactMundaneAbilitySources),
            Case("elemental-traits.daily-resource-reconstruction", ElementalTraitDailyResourcePolicyTests.ActivationNeverRefillsSpentUses),
            Case("elemental-traits.breath-damage-breakpoints", ElementalBreathPolicyTests.DamageBreakpointsAndCapAreExact),
            Case("elemental-traits.breath-dc-current-stat", ElementalBreathPolicyTests.DifficultyUsesCurrentConstitutionAndUncappedHalfLevel),
            Case("elemental-traits.breath-zero-dice", ElementalBreathPolicyTests.ConstructionDoesNotInventMinimumDamage),
            Case("elemental-traits.exact-ray-eligibility", ElementalCrystallineFormPolicyTests.ExactSemanticRayBoundaries),
            Case("elemental-traits.deflection-eligibility", ElementalCrystallineFormPolicyTests.DeflectionRequiresEveryNativeBoundary),
            Case("elemental-races.component-save-identities", ElementalComponentIdentityPolicyTests.PreservesLegacyStateAndRejectsAmbiguity),
            Case("elemental-traits.provider-matrix", ElementalAlternateTraitPolicyTests.ExhaustiveProviderAndLegalityMatrixIsExact),
            Case("elemental-traits.ordering-reconstruction", ElementalAlternateTraitPolicyTests.OrderingRemovalAndReconstructionAreDeterministic),
            Case("elemental-heritages.unerring-formula", ElementalHeritageSlaPolicyTests.UnerringWeaponUsesExactBreakpointAndCap),
            Case("elemental-heritages.chill-touch-formula", ElementalHeritageSlaPolicyTests.ChillTouchUsesAndUndeadDurationAreExact),
            Case("elemental-heritages.identities", ElementalRaceProductionTests.HeritageManifestInventoryIsExact),
            Case("elemental-traits.framework-identities", ElementalRaceProductionTests.TraitFrameworkManifestInventoryIsExact),
            Case("elemental-traits.blueprint-architecture", ElementalRaceProductionTests.TraitBlueprintArchitectureIsSlotAware),
            Case("elemental-heritages.architecture", ElementalRaceProductionTests.HeritageBlueprintArchitectureIsNarrow),
            Case("elemental-races.sla-affinity-hydraulic", ElementalRaceProductionTests.SlaAffinityAndHydraulicContractsAreNarrow),
            Case("elemental-affinity.ordinary-spells", ElementalSpellAffinityPolicyTests.OrdinarySpellsRequireMatchingDescriptor),
            Case("elemental-affinity.variants", ElementalSpellAffinityPolicyTests.VariantsAndParentsProduceAtMostOneBonus),
            Case("elemental-affinity.nonspell-sources", ElementalSpellAffinityPolicyTests.NonspellInvocationSourcesAreRejected),
            Case("elemental-affinity.boundary", ElementalSpellAffinityPolicyTests.InvocationBoundaryFailsClosed),
            Case("elemental-sla.parameters", ElementalRacialSpellLikePolicyTests.ParametersUseExactConfiguredLevels),
            Case("elemental-sla.dc", ElementalRacialSpellLikePolicyTests.DcUsesCurrentAbilityModifierExactly),
            Case("elemental-visual-rollback.atomic-conflict", ElementalVisualResourceRollbackPolicyTests.ForeignReplacementRefusesBeforeAnyRemoval),
            Case("elemental-visual-rollback.reverse-plan", ElementalVisualResourceRollbackPolicyTests.OwnedPlanIsReverseOrderedAndSkipsAbsentEntries),
            Case("elemental-visual-recovery.owned-classification", ElementalVisualResourceRecoveryPolicyTests.OwnedClassificationIsSeverityOrdered),
            Case("elemental-visual-recovery.native-classification", ElementalVisualResourceRecoveryPolicyTests.NativeDependencyClassificationIsSeverityOrdered),
            Case("elemental-visual-recovery.recoverable-kinds", ElementalVisualResourceRecoveryPolicyTests.ForeignReplacementIsTheOnlyUnrecoverableDamage),
            Case("elemental-visual-recovery.retention-gate", ElementalVisualResourceRecoveryPolicyTests.RetentionExtendsOnlyAfterFullRecovery),
            Case("elemental-visual-recovery.donor-reload-eviction", ElementalVisualResourceRecoveryPolicyTests.DamagedDependencyEntriesAreEvictedBeforeReload),
            Case("elemental-visual-recovery.rate-gate", ElementalVisualResourceRecoveryPolicyTests.RecoveryAndReportsAreRateGated),
            Case("elemental-races.registration-publication", ElementalRaceProductionTests.RegistrationAndPublicationAreSaveSafe),
            Case("elemental-races.runtime-mechanics", ElementalRaceProductionTests.RuntimeMechanicsScenarioIsGuardedAndNative),
            Case("elemental-races.runtime-affinity", ElementalRaceProductionTests.RuntimeAffinityScenarioUsesNativeAbilityParams),
            Case("elemental-races.runtime-slas", ElementalRaceProductionTests.RuntimeSlaScenarioUsesNativeDelivery),
            Case("elemental-races.runtime-hydraulic-push", ElementalRaceProductionTests.RuntimeHydraulicPushScenarioUsesNativeManeuver),
            Case("elemental-races.runtime-native-identity", ElementalRaceProductionTests.RuntimeNativeIdentityScenarioUsesLiveEngineRules),
            Case("elemental-races.races-unleashed-compatibility", ElementalRaceProductionTests.RacesUnleashedCompatibilityIsExactAndSaveFree),
            Case("outfit-render.guard", GunslingerOutfitRenderTests.GuardedWorkingSaveBoundaryIsExact),
            Case("outfit-render.catalog", GunslingerOutfitRenderTests.CandidateCatalogIsExactAndBounded),
            Case("outfit-render.matrix", GunslingerOutfitRenderTests.RendererRestoresAndCapturesExactMatrix),
            Case("outfit-render.production-compatibility", GunslingerOutfitRenderTests.ProductionCompatibilityIsGuardedAndExact),
            Case("elemental-races.class-equipment", GunslingerOutfitRenderTests.ElementalClassEquipmentReusesProductionTransaction),
            Case("outfit-render.production-motion", GunslingerOutfitRenderTests.ProductionMotionIsGuardedAndExact),
            Case("elemental-races.motion", GunslingerOutfitRenderTests.ElementalRaceMotionReusesProductionTransaction),
            Case("outfit-render.production-persistence", GunslingerOutfitRenderTests.ProductionPersistenceIsGuardedAndExact),
            Case("elemental-races.persistence", GunslingerOutfitRenderTests.ElementalRacePersistenceIsGuardedAndExact),
            Case("outfit-appearance.catalog", GunslingerClassAppearanceTests.CatalogIsExactValidatedAndDefensive),
            Case("outfit-appearance.production", GunslingerClassAppearanceTests.ProductionWiringIsAtomicAndDonorIndependent),
            Case("gunslinger-animal-companion.native-exclusion", GunslingerAnimalCompanionEligibilityTests.ClassCarriesFightersNativeAnimalExclusion),
            Case("gunslinger-animal-companion.identity-publication", GunslingerAnimalCompanionEligibilityTests.IdentityAndCatalogPublicationAreUnchanged),
            Case("brown-fur.progression-normal", BrownFurContractTests.NormalProgressionIsExact),
            Case("brown-fur.progression-balance", BrownFurContractTests.BalanceProgressionIsExact),
            Case("brown-fur.progression-unknown", BrownFurContractTests.UnknownProgressionsFailClosed),
            Case("boundary-observation.provider-isolation", BoundaryObservationTests.AbsentProviderRequiresCompleteIsolation),
            Case("expanded-summoning.native-profile-existing-world", ExpandedSummoningNativeProfileTests.ExistingWorldNeverAdmitted),
            Case("expanded-summoning.native-profile-save-isolation", ExpandedSummoningNativeProfileTests.SaveAndHumanEntryNeverAdmitted),
            Case("expanded-summoning.native-profile-scene-services", ExpandedSummoningNativeProfileTests.RealSceneServicesRequired),
            Case("expanded-summoning.native-profile-startup-overlay", ExpandedSummoningNativeProfileTests.NativeStartupOverlayMustFinish),
            Case("expanded-summoning.native-profile-scene-history", ExpandedSummoningNativeProfileTests.FailedSceneHistoryRetainsActualHandles),
            Case("expanded-summoning.native-profile-entry-loading", ExpandedSummoningNativeProfileTests.EntryCannotReturnToUnownedTick),
            Case("expanded-summoning.native-profile-bite-armor-control", ExpandedSummoningNativeProfileTests.BitesCannotSatisfyClawDismantle),
            Case("expanded-summoning.native-profile-contact-attempt", ExpandedSummoningNativeProfileTests.AttemptExposureRetainsSourceAndDc),
            Case("expanded-summoning.native-profile-visual-accounting", ExpandedSummoningNativeProfileTests.VisualAccountingRejectsMissingDuplicateAndSaturatedEvents),
            Case("boundary-observation.exact-stock", BoundaryObservationTests.StockComparisonPreservesMultiplicityAndCounts),
            Case("boundary-observation.clause-json", BoundaryObservationTests.ClauseSerializationRetainsExpectedActualAndOwner),
            Case("brown-fur.contract-absent", BrownFurContractTests.AbsentCotwIsUnavailable),
            Case("brown-fur.contract-compatible", BrownFurContractTests.CompleteContractIsCompatible),
            Case("brown-fur.contract-required-surfaces", BrownFurContractTests.EveryRequiredSurfaceFailsClosed),
            Case("brown-fur.contract-ambiguous-progression", BrownFurContractTests.AmbiguousProgressionBlocksContract),
            Case("brown-fur.contract-idempotent", BrownFurContractTests.ContractPolicyIsIdempotent),
            Case("brown-fur.runtime-resolver-contract", BrownFurContractTests.RuntimeResolverUsesExactOptionalContract),
            Case("brown-fur.inventory-classification-generic", BrownFurInventoryClassificationTests.GenericContractsAreDeterministic),
            Case("brown-fur.inventory-classification-carriers", BrownFurInventoryClassificationTests.EveryBonusCarrierFamilyIsSupported),
            Case("brown-fur.inventory-classification-durations", BrownFurInventoryClassificationTests.NamedAndNoOpDurationsAreExact),
            Case("brown-fur.inventory-classification-fail-closed", BrownFurInventoryClassificationTests.UnknownStructuresFailClosed),
            Case("brown-fur.identities-permanent", BrownFurIdentityTests.PermanentLedgerIsExact),
            Case("brown-fur.combinations-input-and-grant-drift", BrownFurIdentityTests.CombinationEvidenceRefusesInputAndGrantDrift),
            Case("brown-fur.startup-update-cotw-library", BrownFurStartupTests.UpdateCotwLibrary),
            Case("brown-fur.startup-cotw-library", BrownFurStartupTests.CotwLibrary),
            Case("brown-fur.startup-library-cotw", BrownFurStartupTests.LibraryCotw),
            Case("brown-fur.startup-unsupported", BrownFurStartupTests.UnsupportedRemainsRejected),
            Case("brown-fur.startup-reentrant-and-pending", BrownFurStartupTests.ReentrancyAndDeferredCommit),
            Case("brown-fur.startup-exact-missing-guid-and-status", BrownFurStartupTests.MissingGuidAndPendingStatus),
            Case("brown-fur.identities-manifest", BrownFurIdentityTests.ManifestActiveEntriesMatchLedger),
            Case("brown-fur.repair-once-per-frame", OncePerFrameTests.EachSubjectGetsItsTurn),
            Case("brown-fur.intent-empty", BrownFurPlayerIntentTests.EmptyStateIsUnrequested),
            Case("brown-fur.intent-six-stats", BrownFurPlayerIntentTests.EachAbilityScoreIsExclusive),
            Case("brown-fur.intent-ambiguous", BrownFurPlayerIntentTests.AmbiguousScoresFailClosed),
            Case("brown-fur.intent-share-capstone", BrownFurPlayerIntentTests.ShareAndCapstoneOwnershipAreIndependent),
            Case("brown-fur.intent-feature-ownership", BrownFurPlayerIntentTests.PendingMarkersRequireTheirFeatures),
            Case("brown-fur.intent-runtime-facts", BrownFurContractTests.PlayerIntentRuntimeUsesExactFacts),
            Case("brown-fur.archetype-normal", BrownFurArchetypePlanTests.NormalProgressionIsExact),
            Case("brown-fur.archetype-balance", BrownFurArchetypePlanTests.BalanceProgressionIsExact),
            Case("brown-fur.archetype-unknown", BrownFurArchetypePlanTests.UnknownProgressionCannotBuildShell),
            Case("brown-fur.archetype-blueprint-contract", BrownFurArchetypePlanTests.BlueprintBuilderRetainsPlayerContract),
            Case("brown-fur.presentation-human-review-repair", BrownFurArchetypePlanTests.HumanReviewPresentationRepairIsExplicit),
            Case("brown-fur.targeting-pre-command-repair", BrownFurArchetypePlanTests.PreCommandTargetingRepairIsScoped),
            Case("brown-fur.publication-idempotent", BrownFurPublicationTransactionTests.PublishesAdditivelyAndIdempotently),
            Case("brown-fur.publication-before-combined", BrownFurPublicationTransactionTests.InsertsBeforeCombinedArchetypeBlock),
            Case("brown-fur.publication-no-boundary", BrownFurPublicationTransactionTests.OrderedPublicationAppendsWithoutBoundary),
            Case("brown-fur.publication-ordered-rollback", BrownFurPublicationTransactionTests.OrderedRollbackPreservesLaterAppend),
            Case("brown-fur.publication-failure-rollback", BrownFurPublicationTransactionTests.FailureRollsBackEveryOwnedSurface),
            Case("brown-fur.publication-preserve-later", BrownFurPublicationTransactionTests.RollbackPreservesProvenLaterAppend),
            Case("brown-fur.publication-ambiguous-rollback", BrownFurPublicationTransactionTests.RollbackRefusesAmbiguousMutation),
            Case("brown-fur.publication-guid-conflict", BrownFurPublicationTransactionTests.ConflictingGuidRollsBackRegisteredIdentities),
            Case("brown-fur-publication-boundary.published-then-later-foreign-additions-pass-and-are-listed", BrownFurPublicationBoundaryTests.PublishedThenLaterForeignAdditionsPassAndAreListed),
            Case("brown-fur-publication-boundary.transaction-is-judged-by-its-own-record", BrownFurPublicationBoundaryTests.TransactionIsJudgedByItsOwnRecord),
            Case("brown-fur-publication-boundary.lost-or-reordered-foreign-archetypes-fail-by-identity", BrownFurPublicationBoundaryTests.LostOrReorderedForeignArchetypesFailByIdentity),
            Case("brown-fur-publication-boundary.occurrences-duplicates-and-unreadable-entries-are-named", BrownFurPublicationBoundaryTests.OccurrencesDuplicatesAndUnreadableEntriesAreNamed),
            Case("brown-fur-publication-boundary.ordering-against-known-combined-archetypes", BrownFurPublicationBoundaryTests.OrderingAgainstKnownCombinedArchetypes),
            Case("brown-fur-publication-boundary.module-off-contract", BrownFurPublicationBoundaryTests.ModuleOffContract),
            Case("brown-fur-publication-boundary.absent-provider-contract", BrownFurPublicationBoundaryTests.AbsentProviderContract),
            Case("brown-fur-publication-boundary.transaction-records-identities", BrownFurPublicationBoundaryTests.TransactionRecordsIdentities),
            Case("brown-fur.cast-powerful-six-stats", BrownFurCastTests.PowerfulChangeSupportsEachAbilityScore),
            Case("brown-fur.cast-powerful-invalid-stat", BrownFurCastTests.PowerfulChangeRejectsInvalidStatWithoutCost),
            Case("brown-fur.cast-powerful-arcanist-slot", BrownFurCastTests.PowerfulChangeRequiresArcanistSpellSlot),
            Case("brown-fur.cast-share-willing-creature", BrownFurCastTests.ShareTransmutationUsesWillingCreatureContract),
            Case("brown-fur.cast-share-willingness-delivery", BrownFurCastTests.ShareWillingnessAndDeliveryAreExact),
            Case("brown-fur.cast-share-relationship-policy", BrownFurCastTests.ShareRelationshipFactsFailClosed),
            Case("brown-fur.cast-powerful-capstone", BrownFurCastTests.PowerfulChangeIncreaseUsesCapstoneValue),
            Case("brown-fur.cast-combined-cost", BrownFurCastTests.CombinedUseCostsExactlyTwo),
            Case("brown-fur.cast-supremacy-duration", BrownFurCastTests.SupremacyExtendsOnlyEligibleDuration),
            Case("brown-fur.cast-transaction-debit", BrownFurCastTests.TransactionDebitsExactlyOnce),
            Case("brown-fur.cast-cancel-interrupt", BrownFurCastTests.CancellationAndInterruptionAreAtomic),
            Case("brown-fur.cast-lifecycle-exact", BrownFurCastTests.CastLifecycleIsExact),
            Case("brown-fur.cast-lifecycle-cancel", BrownFurCastTests.CastLifecycleCancellationIsAtomic),
            Case("brown-fur.cast-lifecycle-concurrent", BrownFurCastTests.CastLifecyclesAreIsolated),
            Case("brown-fur.cast-lifecycle-release", BrownFurCastTests.CastLifecycleReleasesExactlyOnce),
            Case("brown-fur.cast-reservation-concurrent", BrownFurCastTests.ReservoirReservationsAreAtomic),
            Case("brown-fur.cast-reservation-terminal", BrownFurCastTests.ReservoirReservationsReleaseOnEveryTerminalCommit),
            Case("brown-fur.cast-commit-coordinator", BrownFurCastTests.CommitCoordinatorIsAtomic),
            Case("brown-fur.cast-commit-rejection", BrownFurCastTests.CommitCoordinatorRejectionCleansUp),
            Case("brown-fur.cast-commit-no-process", BrownFurCastTests.CommitCoordinatorCompletesWithoutProcess),
            Case("brown-fur.cast-direct-delayed-process", BrownFurCastTests.DirectCastCoordinatorRetainsDelayedProcess),
            Case("brown-fur.cast-direct-four-sequential", BrownFurCastTests.DirectCastCoordinatorSupportsFourSequentialCasts),
            Case("brown-fur.cast-direct-revalidation-reuse", BrownFurCastTests.DirectCastRevalidatesAndReusesAbilitySafely),
            Case("brown-fur.cast-reservoir-exact", BrownFurCastTests.ReservoirDebitIsExact),
            Case("brown-fur.cast-reservoir-reject", BrownFurCastTests.ReservoirDebitRejectsBeforeSpend),
            Case("brown-fur.cast-reservoir-rollback", BrownFurCastTests.ReservoirDebitRollsBackAnomaly),
            Case("brown-fur.modifier-descriptor", BrownFurCastTests.ModifierAdjustmentPreservesDescriptor),
            Case("brown-fur.modifier-fail-closed", BrownFurCastTests.ModifierAdjustmentFailsClosed),
            Case("brown-fur.modifier-exactly-once", BrownFurCastTests.ModifierAdjustmentIsExactlyOnce),
            Case("brown-fur.modifier-concurrent", BrownFurCastTests.ModifierTransactionsAreIsolated),
            Case("brown-fur.modifier-persistence-exact", BrownFurCastTests.ModifierPersistenceMatchesExactly),
            Case("brown-fur.modifier-persistence-fail-closed", BrownFurCastTests.ModifierPersistenceFailsClosed),
            Case("brown-fur.modifier-ordinary-recast", BrownFurCastTests.OrdinaryRecastRestoresOriginalTypedValue),
            Case("brown-fur.persistence-released-record", BrownFurPersistenceRecoveryTests.ReleasedRecordRestoresExactlyAndWritesTheReleasedForm),
            Case("brown-fur.persistence-retained-content", BrownFurPersistenceRecoveryTests.UnconvertibleAndUnsupportedEntriesAreRetainedWithTheirContent),
            Case("brown-fur.persistence-duplicates-siblings", BrownFurPersistenceRecoveryTests.DuplicatesAndAmbiguousSiblingsNeverChooseOrMultiply),
            Case("brown-fur.persistence-operations", BrownFurPersistenceRecoveryTests.OperationsAndSavesPreserveRetainedEntries),
            Case("brown-fur.persistence-refused-write", BrownFurPersistenceRecoveryTests.RefusedWritesLeaveActiveAndRetainedStateIntact),
            Case("brown-fur.persistence-raw-numbers", BrownFurPersistenceRecoveryTests.NumbersKeepTheirTextAndNeverThrow),
            Case("brown-fur.persistence-raw-repeated-members", BrownFurPersistenceRecoveryTests.RepeatedMembersAreRetainedWithEveryOccurrence),
            Case("brown-fur.persistence-raw-metadata-scalars", BrownFurPersistenceRecoveryTests.UnsupportedMetadataAndScalarMembersArePreserved),
            Case("brown-fur.persistence-engine-dictionary-path", BrownFurPersistenceRecoveryTests.EngineDictionaryPathKeepsWhatReachesTheOwner),
            Case("brown-fur.share-scope-exact", BrownFurCastTests.ShareTargetingScopeIsExact),
            Case("brown-fur.share-scope-concurrent", BrownFurCastTests.ShareTargetingScopesAreIsolated),
            Case("brown-fur.supremacy-scope-exact", BrownFurCastTests.SupremacyScopeIsExactAndNonStacking),
            Case("brown-fur.supremacy-scope-concurrent", BrownFurCastTests.SupremacyScopesAreIsolated),
            Case("brown-fur.bonus-plan-static", BrownFurCastTests.StaticBonusAdapterPlanIsExact),
            Case("brown-fur.bonus-plan-polymorph", BrownFurCastTests.PolymorphBonusAdapterPlanIsExact),
            Case("brown-fur.bonus-plan-size", BrownFurCastTests.SizeBonusAdapterPlanIsExact),
            Case("brown-fur.bonus-plan-fail-closed", BrownFurCastTests.BonusAdapterPlanFailsClosed),
            Case("eastern-weapons.investigation-guard", EasternWeaponsInvestigationTests.EvidenceAndObserverRemainInvestigationOnly),
            Case("elven-branched-spear.investigation-guard", ElvenBranchedSpearInvestigationTests.EvidenceReportAndObserverAreGuarded),
            Case("elven-branched-spear.foundation-catalog", ElvenBranchedSpearCatalogTests.LockedProfileAndFoundationCatalogAreExact),
            Case("bag-of-tricks-no-item-weight.reporter-zero-effective-weight-valid", BagOfTricksNoItemWeightTests.ReporterZeroEffectiveWeightIsValid),
            Case("bag-of-tricks-no-item-weight.wrong-authored-weight-fatal", BagOfTricksNoItemWeightTests.WrongAuthoredWeightStaysFatal),
            Case("bag-of-tricks-no-item-weight.mechanical-getter-mismatch-fatal", BagOfTricksNoItemWeightTests.MechanicalGetterMismatchStaysFatal),
            Case("elven-branched-spear.bootstrap-repair.engine-attack-range", SpearBootstrapTooltipRepairTests.EngineAttackRangeFollowsKingmakerContract),
            Case("elven-branched-spear.bootstrap-repair.healthy-profile", SpearBootstrapTooltipRepairTests.HealthyProfilePassesWithoutFindings),
            Case("elven-branched-spear.bootstrap-repair.subcategory-text-all-values", SpearBootstrapTooltipRepairTests.SubCategoryTextCoversEverySupportedValue),
            Case("elven-branched-spear.bootstrap-repair.returned-subcategory-list", SpearBootstrapTooltipRepairTests.ReturnedSubCategoryListIsComparedExactly),
            Case("elven-branched-spear.bootstrap-repair.item-damage-diagnostic", SpearBootstrapTooltipRepairTests.ItemDamageFailureIsOneBoundedDiagnostic),
            Case("elven-branched-spear.bootstrap-repair.owned-field-diagnostics", SpearBootstrapTooltipRepairTests.OwnedFieldFailureNamesPredicateAndValues),
            Case("elven-branched-spear.bootstrap-repair.unpatched-getter-fatal", SpearBootstrapTooltipRepairTests.UnpatchedGetterMismatchIsFatal),
            Case("elven-branched-spear.bootstrap-repair.foreign-patched-getter-fatal", SpearBootstrapTooltipRepairTests.ForeignPatchedGetterMismatchIsFatal),
            Case("elven-branched-spear.bootstrap-repair.throwing-owned-getter-fatal", SpearBootstrapTooltipRepairTests.ThrowingOwnedGetterIsFatalAndReported),
            Case("elven-branched-spear.bootstrap-repair.unavailable-donor-not-fatal", SpearBootstrapTooltipRepairTests.UnavailableDonorComparisonIsNotFatal),
            Case("elven-branched-spear.bootstrap-repair.field-only-predicates", SpearBootstrapTooltipRepairTests.FieldOnlyPredicatesReportEnchantmentAndSubcategories),
            Case("elven-branched-spear.bootstrap-repair.deferred-effective-value", SpearBootstrapTooltipRepairTests.DeferredEffectiveValueIsNotJudged),
            Case("elven-branched-spear.bootstrap-repair.bounded-diagnostics", SpearBootstrapTooltipRepairTests.DiagnosticsAreBounded),
            Case("elven-branched-spear.bootstrap-repair.observation-contract", SpearBootstrapTooltipRepairTests.ObservationsMustBeUniqueAndComplete),
            Case("elven-branched-spear.bootstrap-repair.battered-inspection-unavailable-state", SpearBootstrapTooltipRepairTests.BatteredInspectionIsExemptOnlyWhenUnavailable),
            Case("elven-branched-spear.foundation-source-contracts", ElvenBranchedSpearCatalogTests.FoundationSourceContractsAreExact),
            Case("elven-branched-spear.named-catalog-and-triggers", ElvenBranchedSpearCatalogTests.NamedCatalogAndTriggerPoliciesAreExact),
            Case("elven-branched-spear.named-blueprint-contracts", ElvenBranchedSpearCatalogTests.NamedBlueprintSourceContractsAreExact),
            Case("elven-branched-spear.campaign-publication", ElvenBranchedSpearCatalogTests.CampaignPublicationContractsAreExact),
            Case("elven-branched-spear.original-asset-pipeline", ElvenBranchedSpearCatalogTests.OriginalAssetPipelineContractsAreExact),
            Case("elven-branched-spear.runtime-combat-scenario-contracts", ElvenBranchedSpearCatalogTests.RuntimeCombatScenarioContractsAreExact),
            Case("elven-branched-spear.development-grant-contracts", ElvenBranchedSpearCatalogTests.DevelopmentGrantContractsAreExact),
            Case("elven-branched-spear.working-save-persistence-contracts", ElvenBranchedSpearCatalogTests.WorkingSavePersistenceContractsAreExact),
            Case("elven-branched-spear.release-identity", ElvenBranchedSpearCatalogTests.ReleaseIdentityIsSpearSpecific),
            Case("elven-branched-spear.category-display", ElvenBranchedSpearCatalogTests.CategoryDisplayNeverLeaksRawIdentity),
            Case("elven-branched-spear.selector-presentation", ElvenBranchedSpearCatalogTests.SelectorPresentationMatchesNativePolicies),
            Case("elven-branched-spear.exotic-proficiency-presentation", ElvenBranchedSpearCatalogTests.ExoticProficiencyPresentationIsNativeOrdered),
            Case("elven-branched-spear.btsl-publication", ElvenBranchedSpearCatalogTests.BeneathStolenLandsPublicationContractsAreExact),
            Case("weapon-visual-audit.spear-runtime-mapping", WeaponVisualMappingAuditTests.RuntimeCatalogMatchesApprovedSpearVariants),
            Case("weapon-visual-audit.eastern-runtime-mapping", WeaponVisualMappingAuditTests.RuntimeCatalogMatchesApprovedEasternVariants),
            Case("weapon-visual-audit.firearm-runtime-mapping", WeaponVisualMappingAuditTests.RuntimeCatalogMatchesApprovedFirearmVariants),
            Case("weapon-presentation.semantic-frame", WeaponPresentationMissionTests.SemanticFrameContractIsCompleteAndShared),
            Case("weapon-presentation.evidence-scenario", WeaponPresentationMissionTests.EvidenceScenarioIsGuardedAndStateLabelled),
            Case("firearm-fit.generated-candidates", FirearmFitAssetTests.GeneratedCandidatesAreExactAndReproducible),
            Case("firearm-fit.generated-pistol-variants", FirearmFitAssetTests.GeneratedPistolVariantsAreExactAndReproducible),
            Case("firearm-fit.pistol-item-runtime-contract", FirearmFitAssetTests.PistolItemVariantRuntimeContractIsExact),
            Case("firearm-fit.marker-import-fails-closed", FirearmFitAssetTests.MarkerImporterFailsClosed),
            Case("firearm-fit.diagnostic-runtime-boundary", FirearmFitAssetTests.DiagnosticRuntimeBoundaryIsExact),
            Case("firearm-fit.production-binding-frozen", FirearmFitAssetTests.ProductionBindingRemainsFrozen),
            Case("repair-runtime.immutable-reuse", RepairRuntimePolicyTests.ImmutableArtifactReuseIsFailClosed),
            Case("repair-runtime.boundary-generic", RepairRuntimePolicyTests.BoundaryMatrixIsGeneric),
            Case("expanded-summoning.roster-and-placements", ExpandedSummoningCatalogTests.FrozenRosterAndPlacementCounts),
            Case("expanded-summoning.sprint32-public-satyr-routes", ExpandedSummoningCatalogTests.SatyrPublicRoutesPreservePublishedSurface),
            Case("expanded-summoning.sprint32-native-admission", ExpandedSummoningNativeProfileTests.Sprint32RequiresExactFreshSaveFreePhase),
            Case("expanded-summoning.sprint32-public-lillend-routes", ExpandedSummoningCatalogTests.LillendPublicRoutesPreservePublishedSurface),
            Case("expanded-summoning.sprint32-lillend-visual-owner", LillendVisual32Tests.ExactOwnerAndNativeCarrierOnly),
            Case("expanded-summoning.sprint32-lillend-visual-drivers", LillendVisual32Tests.ExportedDriversKeepNativeAndOriginalOwnership),
            Case("expanded-summoning.sprint32-satyr-gait", SatyrGaitTests.RequiresBilateralArticulatedStride),
            Case("expanded-summoning.sprint32-satyr-gait-invalid", SatyrGaitTests.RejectsInvalidAndRetiredEvidence),
            Case("expanded-summoning.sprint32-satyr-bow-retirement", SatyrGaitTests.RetiredBowRequiresActualRecentPlayback),
            Case("expanded-summoning.quantity-same-kind", ExpandedSummoningCatalogTests.QuantityRulesAreExactAndSameKind),
            Case("expanded-summoning.alignment-policies", ExpandedSummoningCatalogTests.AlignmentPoliciesAreFamilyScoped),
            Case("expanded-summoning.catalog-guards", ExpandedSummoningCatalogTests.CatalogGuardsInvalidSpecs),
            Case("expanded-summoning.baseline-frozen-surface", ExpandedSummoningBaselineInventoryTests.ShippedSurfaceMatchesFrozenBaseline),
            Case("expanded-summoning.baseline-visible-decomposition", ExpandedSummoningBaselineInventoryTests.VisibleChoicesDecomposeExactly),
            Case("expanded-summoning.historical-records-retain-figures", ExpandedSummoningBaselineInventoryTests.HistoricalInventoryRecordsRetainPublishedFigures),
            Case("expanded-summoning.baseline-parent-census", ExpandedSummoningBaselineInventoryTests.PerParentCensusReconciles),
            Case("expanded-summoning.baseline-hidden-and-proxies", ExpandedSummoningBaselineInventoryTests.HiddenAndProxyCreaturesAreRecorded),
            Case("expanded-summoning.baseline-observer-inert", ExpandedSummoningBaselineInventoryTests.ObserverIsInertAndDeterministic),
            Case("expanded-summoning.ideal-roster-targets", ExpandedSummoningIdealRosterTests.ManifestMatchesCharterTargets),
            Case("expanded-summoning.ideal-roster-placements", ExpandedSummoningIdealRosterTests.ProjectedPlacementsReconcileToCharter),
            Case("expanded-summoning.ideal-roster-quantities", ExpandedSummoningIdealRosterTests.QuantitySemanticsMatchShippedRules),
            Case("expanded-summoning.ideal-roster-identity-reuse", ExpandedSummoningIdealRosterTests.ShippedIdentitiesAreReusedNotDuplicated),
            Case("expanded-summoning.ideal-roster-publishes-nothing", ExpandedSummoningIdealRosterTests.PlannedRowsPublishNothing),
            Case("expanded-summoning.ideal-roster-isolation", ExpandedSummoningIdealRosterTests.NoPublicationPathReferencesTheManifest),
            Case("expanded-summoning.menu-scale-dedup", ExpandedSummoningMenuScalabilityTests.ProjectedScaleIsDeduplicated),
            Case("expanded-summoning.menu-scale-one-plan", ExpandedSummoningMenuScalabilityTests.EveryTierDerivesFromOneDeduplicatedPlan),
            Case("expanded-summoning.menu-scale-order", ExpandedSummoningMenuScalabilityTests.ProjectedOrderMatchesTheShippedContract),
            Case("expanded-summoning.menu-scale-rubric", ExpandedSummoningMenuScalabilityTests.BaselineAndProjectedScalesSatisfyTheRubric),
            Case("expanded-summoning.menu-scale-stress-sample", ExpandedSummoningMenuScalabilityTests.StressSampleStaysBounded),
            Case("expanded-summoning.menu-scale-every-count", ExpandedSummoningMenuScalabilityTests.EveryOptionCountRemainsBounded),
            Case("expanded-summoning.coverage-native-represented", ExpandedSummoningCoverageTests.RetainedNativeCreaturesAreRepresented),
            Case("expanded-summoning.coverage-union", ExpandedSummoningCoverageTests.RepresentationIsTheUnionOfBothCatalogs),
            Case("expanded-summoning.coverage-frost-giant-split", ExpandedSummoningCoverageTests.FrostGiantSplitsAcrossFamilies),
            Case("expanded-summoning.coverage-per-family", ExpandedSummoningCoverageTests.PerFamilyCoverageAgreesWithTheCatalogs),
            Case("expanded-summoning.sprint3-placements", ExpandedSummoningSprint3Tests.PlacementsMatchTheCharterAndPropagate),
            Case("expanded-summoning.sprint3-donors-profiles", ExpandedSummoningSprint3Tests.DonorsAndProfilesAreExact),
            Case("expanded-summoning.sprint3-frost-giant-sna", ExpandedSummoningSprint3Tests.FrostGiantNaturesAllyWrappersReuseTheUnit),
            Case("expanded-summoning.sprint3-flash-of-insight", ExpandedSummoningSprint3Tests.FlashOfInsightIsBounded),
            Case("expanded-summoning.sprint3-ledger-icons", ExpandedSummoningSprint3Tests.LedgerAndIconsCoverTheNewCreatures),
            Case("expanded-summoning.sprint4-placements", ExpandedSummoningSprint4Tests.PlacementsMatchTheCharterAndPropagate),
            Case("expanded-summoning.sprint4-donors-profiles", ExpandedSummoningSprint4Tests.DonorsAndProfilesAreExact),
            Case("expanded-summoning.sprint4-grapple-lifecycle", ExpandedSummoningSprint4Tests.GrappleLifecycleIsBounded),
            Case("expanded-summoning.c2a-hold-save-suspension", ExpandedSummoningSprint4Tests.HoldSurvivesSaveSuspensionOnly),
            Case("expanded-summoning.sprint4-ledger-icons", ExpandedSummoningSprint4Tests.LedgerAndIconsCoverTheNewCreatures),
            Case("expanded-summoning.sprint5-placements", ExpandedSummoningSprint5Tests.PlacementsMatchTheCharterAndPropagate),
            Case("expanded-summoning.sprint5-donors-profiles", ExpandedSummoningSprint5Tests.DonorsAndProfilesAreExact),
            Case("expanded-summoning.sprint5-mephit-pack", ExpandedSummoningSprint5Tests.MephitPackIsBounded),
            Case("expanded-summoning.sprint5-ledger-icons", ExpandedSummoningSprint5Tests.LedgerAndIconsCoverTheNewCreatures),
            Case("expanded-summoning.sprint6-grab-carriers", ExpandedSummoningSprint6Tests.GrabCarriersRideTheSharedLifecycle),
            Case("expanded-summoning.sprint6-spider-web", ExpandedSummoningSprint6Tests.GiantSpiderWebIsBounded),
            Case("expanded-summoning.sprint6-pixie-verified", ExpandedSummoningSprint6Tests.PixieIsVerifiedNotChanged),
            Case("expanded-summoning.sprint6-ledger", ExpandedSummoningSprint6Tests.LedgerCoversTheRepairSpecials),
            Case("expanded-summoning.sprint7-rake-gate", ExpandedSummoningSprint7Tests.RakeGateIsChargeOrHeldFoe),
            Case("expanded-summoning.sprint7-cat-carriers", ExpandedSummoningSprint7Tests.CatsCarryGrabAndRake),
            Case("expanded-summoning.sprint7-lion-visual", ExpandedSummoningSprint7Tests.LionVisualIsBounded),
            Case("expanded-summoning.sprint7-ledger", ExpandedSummoningSprint7Tests.LedgerCoversTheCatCarriers),
            Case("expanded-summoning.sprint8-tiger", ExpandedSummoningSprint8Tests.TigerIsANewNaturesAllyFourOption),
            Case("expanded-summoning.sprint9-dire-bat-sense", ExpandedSummoningSprint9Tests.DireBatSenseHasASeparateBoundedIdentity),
            Case("expanded-summoning.sprint9-flight-travel-review", ExpandedSummoningSprint9Tests.FlyingReviewRejectsStaticAnimationCaptures),
            Case("expanded-summoning.sprint9-module-boundary", ExpandedSummoningSprint9Tests.ModuleBoundaryObservationIsNarrowAndTyped),
            Case("expanded-summoning.sprint9-module-off-visuals", ExpandedSummoningSprint9Tests.ModuleOffPersistenceRequiresUsableDonorViews),
            Case("expanded-summoning.sprint9-flight-combat-fixture", ExpandedSummoningSprint9Tests.FlyingCombatFixtureUsesOwnTierAndExactTarget),
            Case("expanded-summoning.sprint9-eagle-lunge", ExpandedSummoningSprint9Tests.EagleVisualLungeIsBoundedAndRestored),
            Case("expanded-summoning.sprint10-native-vermin-audit", ExpandedSummoningSprint10Tests.NativeFlyingVerminSurveyStaysMetadataOnly),
            Case("expanded-summoning.sprint11-native-ungulate-audit", ExpandedSummoningSprint11Tests.UngulateDonorSurveyRecordsNativeMechanicGraphs),
            Case("expanded-summoning.sprint11-ungulate-rules", ExpandedSummoningSprint11Tests.UngulateProfilesMatchPrintedRoles),
            Case("expanded-summoning.sprint11-trample-targets", ExpandedSummoningSprint11Tests.TrampleTargetsAndRoundsAreBounded),
            Case("expanded-summoning.sprint11-published-ungulates", ExpandedSummoningSprint11Tests.FourUngulatesPublishAtPrintedTiers),
            Case("expanded-summoning.sprint11-published-ungulate-quantities", ExpandedSummoningSprint11Tests.FourUngulatesPublishQuantityPlacementsInBothFamilies),
            Case("expanded-summoning.sprint11-rhino-charge-facts", ExpandedSummoningSprint11Tests.PublishedRhinosOwnDistinctPowerfulChargeFacts),
            Case("expanded-summoning.sprint11-published-trample-contract", ExpandedSummoningSprint11Tests.PublishedTrampleAbilitiesUseNativePathWithSummonRules),
            Case("expanded-summoning.sprint11-donor-bind-rig-private", ExpandedSummoningSprint11Tests.DonorRigCaptureUsesPrivateBindFrame),
            Case("expanded-summoning.sprint11-original-ungulate-visuals", ExpandedSummoningSprint11Tests.OriginalUngulateVisualsUseNativeBindFramesAndPackage),
            Case("expanded-summoning.sprint11-guarded-ungulate-view-review", ExpandedSummoningSprint11Tests.PublishedUngulatesUseGuardedCreatureViewReview),
            Case("expanded-summoning.sprint12-hidden-foundation", ExpandedSummoningSprint12Tests.Sprint12FoundationStaysHiddenUntilQualified),
            Case("expanded-summoning.sprint12-native-canid-rat-audit", ExpandedSummoningSprint12Tests.NativeCanidAndRatSurveyStaysMetadataOnly),
            Case("expanded-summoning.sprint12-stirge-source-cadence", ExpandedSummoningSprint12Tests.StirgeRosterTextRecordsPrimaryCadenceException),
            Case("expanded-summoning.sprint12-injury-disease-policy", ExpandedSummoningSprint12Tests.InjuryDiseasePolicyRequiresExactPositiveDamage),
            Case("expanded-summoning.sprint12-allergy-healing-policy", ExpandedSummoningSprint12Tests.AllergicReactionRemovalRequiresPositiveMagic),
            Case("expanded-summoning.sprint12-contact-allergy-triggers", ExpandedSummoningSprint12Tests.ContactAllergyTriggersMatchThePrintedRule),
            Case("expanded-summoning.sprint12-disease-blueprints", ExpandedSummoningSprint12Tests.DiseaseBlueprintsStayHiddenAndDisclosed),
            Case("expanded-summoning.sprint13-rage-trigger", ExpandedSummoningSprint13Tests.RageSchedulesOnlyOnRealDamageToTheWolverine),
            Case("expanded-summoning.sprint13-rage-next-turn", ExpandedSummoningSprint13Tests.RageNeverBeginsOnTheTurnTheDamageLanded),
            Case("expanded-summoning.sprint13-rage-penalty", ExpandedSummoningSprint13Tests.RageCarriesThePrintedArmourPenaltyAndNoVoluntaryEnd),
            Case("expanded-summoning.sprint13-rage-round-boundary", ExpandedSummoningSprint13Tests.RageReachesItsStateOnlyThroughARoundBoundary),
            Case("expanded-summoning.sprint13-rage-summon-local", ExpandedSummoningSprint13Tests.RageStaysOnTheOneWolverine),
            Case("expanded-summoning.sprint13-frog-flat-bite", ExpandedSummoningSprint13Tests.PoisonFrogBiteIsThePrintedFlatPoint),
            Case("expanded-summoning.sprint13-identities", ExpandedSummoningSprint13Tests.Sprint13IdentitiesAreDeclaredAndAppendOnly),
            Case("expanded-summoning.sprint13-bay-dc", ExpandedSummoningSprint13Tests.BayDcDerivesToThePrintedSixteen),
            Case("expanded-summoning.sprint14-ant-poison-dc", ExpandedSummoningSprint14Tests.AntPoisonDcDerivesToThePrintedFourteen),
            Case("expanded-summoning.sprint14-printed-skill-totals", ExpandedSummoningSprint14Tests.InsectSkillTotalsMatchThePrintedStatBlocks),
            Case("expanded-summoning.sprint15-registered-and-withheld", ExpandedSummoningSprint15Tests.BothCreaturesAreRegisteredAndPublished),
            Case("expanded-summoning.sprint16-natural-armor-binding", ExpandedSummoningSprint16Tests.EveryProfileResolvesItsNativeNaturalArmor),
            Case("expanded-summoning.sprint16-bone-policy", ExpandedSummoningSprint16Tests.CrocodilianBonesFailClosed),
            Case("expanded-summoning.sprint16-manual-command-completion", ExpandedSummoningSprint16Tests.ManualReviewRequiresItsOwnCompletedCommands),
            Case("expanded-summoning.sprint16-owned-death-pause", ExpandedSummoningSprint16Tests.DeathReviewResumesOnlyItsRequestedOwnedDeath),
            Case("expanded-summoning.sprint16-original-assets", ExpandedSummoningSprint16Tests.CrocodilianOriginalAssetsAreComplete),
            Case("expanded-summoning.sprint16-icon-consumers", ExpandedSummoningSprint16Tests.CrocodilianIconConsumerGraphIsComplete),
            Case("expanded-summoning.sprint16-view-scale", ExpandedSummoningSprint16Tests.CrocodilianScaleChangesOnlyTheDireIdentity),
            Case("expanded-summoning.sprint16-dire-crocodile-published", ExpandedSummoningSprint16Tests.TheDireCrocodilePublishesItsSixPreservedPlacements),
            Case("expanded-summoning.sprint16-dire-crocodile-stat-block", ExpandedSummoningSprint16Tests.TheDireCrocodileMatchesItsPrintedStatBlock),
            Case("expanded-summoning.sprint16-crocodile-preserved", ExpandedSummoningSprint16Tests.TheCrocodilesIdentityAndPlacementsArePreserved),
            Case("expanded-summoning.sprint16-ledger-identities", ExpandedSummoningSprint16Tests.TheLedgerCarriesTheNewIdentities),
            Case("expanded-summoning.sprint17-native-rig-survey-scope", ExpandedSummoningSprint17Tests.RigSurveyUsesOnlyExactNativeSources),
            Case("expanded-summoning.sprint17-closed-body-research-guard", ExpandedSummoningSprint17Tests.BodyResearchIsClosedAndUsesWorkingSaveGuard),
            Case("expanded-summoning.sprint17-measured-ground-evidence", ExpandedSummoningSprint17Tests.GroundResearchRequiresMeasuredSurfaceAndRetainsPenetration),
            Case("expanded-summoning.sprint17-original-body-drivers", ExpandedSummoningSprint17Tests.OriginalBodyBindingRejectsUnreviewedDrivers),
            Case("expanded-summoning.sprint17-original-body-payloads", ExpandedSummoningSprint17Tests.OriginalBodyPayloadsAreCompleteAndRedistributionSafe),
            Case("expanded-summoning.sprint17-original-outward-geometry", ExpandedSummoningSprint17Tests.OriginalBodyWindingHasOutwardGeometryAndFailsClosedOnOldAssets),
            Case("expanded-summoning.sprint17-exact-two-skin-binding", ExpandedSummoningSprint17Tests.MultiRendererBodySwapRequiresExactDonorSet),
            Case("expanded-summoning.sprint17-hybrid-support-native-slot-mapping", ExpandedSummoningSprint17Tests.HybridSupportMappingPreservesEveryNativeSlotAndRejectsUnknowns),
            Case("expanded-summoning.sprint17-original-triangle-order-diagnostic", ExpandedSummoningSprint17Tests.OriginalTriangleDiagnosticIsExactReversibleAndInputPreserving),
            Case("expanded-summoning.sprint17-native-spear-research-identity", ExpandedSummoningSprint17Tests.NativeSpearResearchRejectsEveryChangedIdentity),
            Case("expanded-summoning.sprint17-issued-contact-research", ExpandedSummoningSprint17Tests.ContactResearchRequiresIssuedOwnedMeasuredEvents),
            Case("expanded-summoning.sprint17-acted-fallback-is-not-playback", ExpandedSummoningSprint17Tests.NativeActedFallbackCannotProveClipPlayback),
            Case("expanded-summoning.sprint17-exact-native-piercing-carrier", ExpandedSummoningSprint17Tests.NativePiercingActionRequiresExactCarrierAndRig),
            Case("expanded-summoning.sprint17-closed-manufactured-action-census", ExpandedSummoningSprint17Tests.ManufacturedActionCensusIsClosedAndDefensive),
            Case("expanded-summoning.sprint17-bind-matrix-observation", ExpandedSummoningSprint17Tests.BindMatrixObservationKeepsDisagreementAndMissingData),
            Case("expanded-summoning.sprint17-snake-printed-profiles", SerpentineRulesTests.PrintedProfilesAreMediumAndCreatureOwned),
            Case("expanded-summoning.sprint17-salamander-printed-racial-contributions", SalamanderRulesTests.RacialContributionsProducePrintedTotals),
            Case("expanded-summoning.sprint17-salamander-exact-rules-owner", SalamanderRulesTests.ExactOwnerRejectsPrototypeAndDonors),
            Case("expanded-summoning.sprint17-salamander-no-donor-ranks", SalamanderRulesTests.LandRanksRejectDonorAndRepeatedAllocation),
            Case("expanded-summoning.sprint17-salamander-live-constrict-strength", SalamanderRulesTests.ConstrictUsesLivePositiveAndNegativeStrength),
            Case("expanded-summoning.sprint17-salamander-one-heat-packet", SalamanderRulesTests.HeatClaimsArePerExactWeaponRuleWithoutReplay),
            Case("expanded-summoning.sprint17-salamander-preserved-routes", SalamanderRulesTests.RegistrationPreservesFivePublishedRoutesAndHiddenSnakes),
            Case("expanded-summoning.sprint17-observer-native-reach-floor", Sprint17ObservationTests.NativeReachRetainsTheEngineFloor),
            Case("expanded-summoning.sprint17-observer-miss-delivery", Sprint17ObservationTests.MissDoesNotResolveAPlannedDamageRule),
            Case("expanded-summoning.sprint17-observer-fire-delivery", Sprint17ObservationTests.FireImmunityUsesTheDeliveredBoundary),
            Case("expanded-summoning.sprint17-observer-magic-attribution", Sprint17ObservationTests.MagicReductionRequiresActualWeaponAttribution),
            Case("expanded-summoning.sprint17-observer-link-epochs", Sprint17ObservationTests.RegrabEvidenceCannotMixNativeLinkEpochs),
            Case("expanded-summoning.sprint17-observer-native-expiry", Sprint17ObservationTests.ExpiryCannotWaiveAnAvailableNativeEffect),
            Case("expanded-summoning.sprint17-salamander-production-view-scope", SalamanderProductionViewTests.ProductionBindingIsExactAndSeparateFromPrototype),
            Case("expanded-summoning.sprint17-salamander-native-view-settlement", SalamanderProductionViewTests.BindingRequiresConsecutiveSameNativeMesh),
            Case("expanded-summoning.sprint17-salamander-native-readiness-reset", SalamanderProductionViewTests.UnreadyChangingAndSkippedFramesCannotBind),
            Case("expanded-summoning.sprint17-salamander-no-view-retry-loop", SalamanderProductionViewTests.SettlementIsBoundedAndInvalidClockFailsClosed),
            Case("expanded-summoning.sprint17-salamander-tail-identity", SalamanderTailAnimationTests.OnlyTheClosedOwnedPrototypeMayUseTheAction),
            Case("expanded-summoning.sprint17-salamander-tail-drivers", SalamanderTailAnimationTests.ExactlyTenOriginalTailDriversAreAllowed),
            Case("expanded-summoning.sprint17-salamander-tail-clock", SalamanderTailAnimationTests.NativeClockAndAcknowledgedClipProduceOneAct),
            Case("expanded-summoning.sprint17-salamander-tail-evaluation", SalamanderTailAnimationTests.FailedClipEvaluationCannotBecomeAnAct),
            Case("expanded-summoning.sprint17-salamander-tail-rewind", SalamanderTailAnimationTests.InvalidOrRewoundNativeTimeFailsClosed),
            Case("expanded-summoning.sprint17-salamander-tail-interruption", SalamanderTailAnimationTests.InterruptionAndForeignHandlesDoNotLeakEvents),
            Case("expanded-summoning.sprint17-salamander-human-palette", SalamanderHumanBindingTests.CompleteSelectedPaletteKeepsAllNativeReferences),
            Case("expanded-summoning.sprint17-salamander-human-ambiguity", SalamanderHumanBindingTests.DisagreeingOrAmbiguousSelectedDuplicatesFailClosed),
            Case("expanded-summoning.sprint17-salamander-human-malformed", SalamanderHumanBindingTests.MalformedPaletteNeverCreatesPartialBindings),
            Case("expanded-summoning.sprint17-salamander-human-actions", SalamanderHumanBindingTests.OneTailAppendDoesNotReplaceOrMutateHumanActions),
            Case("expanded-summoning.sprint17-salamander-human-set-guard", SalamanderHumanBindingTests.NativeSetGuardDistinguishesRawTailFromExactSlamFallback),
            Case("expanded-summoning.sprint17-salamander-human-patch-registry", SalamanderHumanBindingTests.PatchMetadataUsesRegistryWithoutMaskingRegisteredFailures),
            Case("expanded-summoning.sprint17-salamander-human-auxiliary", SalamanderHumanBindingTests.AuxiliarySuppressionAcceptsOnlyTheAuditedNativeCape),
            Case("expanded-summoning.sprint17-salamander-human-grip-surface", SalamanderHumanBindingTests.GripSurfaceUsesOnlyTheSelectedHandAndItsThreeFingers),
            Case("expanded-summoning.sprint17-salamander-human-grip-influence", SalamanderHumanBindingTests.GripSurfaceInfluenceCombinesOnlyOneExactHand),
            Case("expanded-summoning.sprint17-salamander-human-grip-malformed", SalamanderHumanBindingTests.MalformedGripSurfaceWeightsFailClosed),
            Case("expanded-summoning.sprint17-salamander-human-grip-rejection-census", SalamanderHumanBindingTests.GripRejectionCensusDoesNotNormalizeOrRelaxSelection),
            Case("expanded-summoning.sprint17-salamander-human-grip-json-isolation", SalamanderHumanBindingTests.GripCountersIgnoreProcessGlobalDictionaryConverters),
            Case("expanded-summoning.sprint17-salamander-human-native-hand-deformers", SalamanderHumanBindingTests.NativeGripDeformersRequireExactAnatomicalParents),
            Case("expanded-summoning.sprint17-salamander-human-native-hand-influence", SalamanderHumanBindingTests.NativeDeformerProjectionPreservesSideAndInfluence),
            Case("expanded-summoning.sprint17-salamander-native-grip-follow", SalamanderHumanBindingTests.NativeGripFollowDistinguishesContactFromAuditedLeadRelease),
            Case("expanded-summoning.sprint17-salamander-native-grip-loss", SalamanderHumanBindingTests.NativeGripFollowRejectsLostGripAndAnyDivergentFrame),
            Case("expanded-summoning.sprint17-salamander-native-grip-evidence", SalamanderHumanBindingTests.NativeGripFollowRejectsMissingReorderedOrFabricatedEvidence),
            Case("expanded-summoning.sprint17-salamander-native-grip-native-act", SalamanderHumanBindingTests.NativeGripFollowPinsReadOnlyNativeActIdentity),
            Case("expanded-summoning.sprint17-salamander-human-bake-frame", SalamanderHumanBindingTests.BakedControlRequiresTheExactFiniteLiveFrame),
            Case("expanded-summoning.sprint17-snake-production-body-identity", SerpentineRulesTests.ProductionBodyHookRequiresExactHiddenSnakeIdentity),
            Case("expanded-summoning.sprint17-snake-closed-profile-request", SerpentineRulesTests.ProfileRequestIsClosedWorkingSaveSlice),
            Case("expanded-summoning.sprint17-snake-closed-signature-request", SerpentineRulesTests.SignatureRequestIsClosedWorkingSaveSlice),
            Case("expanded-summoning.sprint17-persistence-exact-ownership", SerpentineRulesTests.PersistenceReceiptRequiresExactOwnedIdentity),
            Case("expanded-summoning.sprint17-persistence-closed-roles", SerpentineRulesTests.PersistenceFixtureHasOnlySixClosedRoles),
            Case("expanded-summoning.sprint17-persistence-venom-counters", SerpentineRulesTests.PersistenceVenomCannotResetOrDuplicateCounters),
            Case("expanded-summoning.sprint17-poison-native-save-phases", SerpentineRulesTests.NativePoisonSavePhasesRemainDistinct),
            Case("expanded-summoning.sprint17-command-closed-matrix", SerpentineRulesTests.CommandRequestAndMatrixAreClosed),
            Case("expanded-summoning.sprint17-final-closed-request", SerpentineRulesTests.FinalReviewRequestIsClosed),
            Case("expanded-summoning.sprint17-final-closed-routes", SerpentineRulesTests.FinalReviewRoutesAndQuantitiesAreExact),
            Case("expanded-summoning.sprint17-final-native-playback", SerpentineRulesTests.FinalReviewRequiresActualNativePlayback),
            Case("expanded-summoning.sprint17-final-rtwp-duration", SerpentineRulesTests.FinalReviewDurationMatchesNativeRtwp),
            Case("expanded-summoning.sprint17-final-owned-combat", SerpentineRulesTests.FinalReviewLifecycleRejectsForeignCombat),
            Case("expanded-summoning.sprint17-final-frontal-hit", SerpentineRulesTests.FinalReviewRequiresNativeFrontalHitEligibility),
            Case("expanded-summoning.sprint17-final-hit-carrier", SerpentineRulesTests.FinalReviewPreservesNativeHitCarrierContract),
            Case("expanded-summoning.sprint17-passive-trait-icon", SerpentineRulesTests.ConstrictorPassiveIconHasOneExactConsumer),
            Case("expanded-summoning.sprint17-command-native-setup", SerpentineRulesTests.CommandSetupRequiresIntactOriginalAndNativeControl),
            Case("expanded-summoning.sprint17-command-ai-action-preservation", SerpentineRulesTests.AppearanceSuspensionPreservesNativeAiActions),
            Case("expanded-summoning.sprint17-snake-native-footprint", SerpentineRulesTests.SnakeFootprintUsesBodyScaleWithoutChangingNativeFloor),
            Case("expanded-summoning.sprint17-command-retry-policy", SerpentineRulesTests.CommandRetryNeverDrivesAiOrReplaysHeldAttack),
            Case("expanded-summoning.sprint17-command-contact-policy", SerpentineRulesTests.CommandContactRequiresPlayedClipAndActualGap),
            Case("expanded-summoning.sprint17-command-rendered-contact-correlation", SerpentineRulesTests.RenderedContactRequiresExactEventFrameAndIdentities),
            Case("expanded-summoning.sprint17-bite-animation-distance-scope", SerpentineRulesTests.BiteAnimationDistanceIsOwnedVisualOnly),
            Case("expanded-summoning.sprint17-crowd-instance-resources", SerpentineRulesTests.CrowdResourcesAreExactInstanceOwned),
            Case("expanded-summoning.sprint17-crowd-owned-awake-restoration", SerpentineRulesTests.CrowdAwakeRestoresOnlyOwnedReferences),
            Case("expanded-summoning.sprint17-crowd-foreign-awake-rejection", SerpentineRulesTests.CrowdAwakeRejectsForeignChangesWithoutMutation),
            Case("expanded-summoning.sprint17-crowd-malformed-awake-rejection", SerpentineRulesTests.CrowdAwakeRejectsMalformedOrDeadScope),
            Case("expanded-summoning.sprint17-persistence-arming-observation", SerpentineRulesTests.PersistenceArmingDiagnosticsDistinguishNativeOutcomes),
            Case("expanded-summoning.sprint17-persistence-native-appearance-ready", SerpentineRulesTests.PersistenceAppearanceRequiresNativeLocksToEnd),
            Case("expanded-summoning.sprint17-persistence-reset-diagnostic-operands", SerpentineRulesTests.PersistenceResetDiagnosticsPreserveEveryOperand),
            Case("expanded-summoning.sprint17-persistence-load-reset-trace-scope", SerpentineRulesTests.LoadResetTraceIsRestrictedToTheClosedProtocol),
            Case("expanded-summoning.sprint17-persistence-native-load-boundary", SerpentineRulesTests.PersistenceRequiresTheExactNativeLoadCompletion),
            Case("expanded-summoning.sprint17-command-maintain-policy", SerpentineRulesTests.CommandMaintainRequiresLaterRoundWithoutSecondAttack),
            Case("expanded-summoning.sprint17-poison-exhaustion-no-replay", SerpentineRulesTests.NativePoisonExhaustionRequiresRemovalWithoutReplay),
            Case("expanded-summoning.sprint17-snake-exact-land-ranks", SerpentineRulesTests.ExactRanksPreserveNativeContributions),
            Case("expanded-summoning.sprint17-snake-ranks-fail-closed", SerpentineRulesTests.RankAllocationRejectsDonorOrRepeatRanks),
            Case("expanded-summoning.sprint17-snake-live-modifiers", SerpentineRulesTests.PoisonAndDamageUseLiveModifiers),
            Case("expanded-summoning.sprint17-snake-native-size-shift", SerpentineRulesTests.WeaponSizeDropsDonorSizeButKeepsLiveShift),
            Case("expanded-summoning.sprint17-snake-publication-identities", SerpentineRulesTests.QualifiedSnakesPublishWithoutMovingExistingChoices),
            Case("expanded-summoning.sprint17-snake-append-only-ledger", SerpentineRulesTests.LedgerAppendPreservesEveryHistoricalEntry),
            Case("expanded-summoning.sprint17-snake-icon-consumers", SerpentineRulesTests.SnakeArtworkHasExactConsumersAndProvenance),
            Case("expanded-summoning.sprint17-spear-census-exact-archived-equipment", ExpandedSummoningSprint17Tests.SpearCensusPinsArchivedEquipmentWithoutAdoption),
            Case("expanded-summoning.sprint17-action-metadata-structural-preservation", ExpandedSummoningSprint17Tests.ActionMetadataPreservesMissingEmptyAndNullSlots),
            Case("expanded-summoning.sprint17-one-native-action-copy", ExpandedSummoningSprint17Tests.NativeSpearActionCopyPreservesAllOtherReferences),
            Case("expanded-summoning.sprint17-native-spear-bounds-uncertainty", ExpandedSummoningSprint17Tests.NativeSpearBoundsRetainConservativeUncertainty),
            Case("expanded-summoning.sprint17-two-palm-spear-mount", ExpandedSummoningSprint17Tests.TwoPalmSpearMountFitsExistingShaftWithoutRescaling),
            Case("expanded-summoning.sprint34-public-routes", InfernalRules34Tests.PublicRoutesHaveExactScopeAndQuantity),
            Case("expanded-summoning.sprint34-original-models", InfernalRules34Tests.OwnedBodiesDecodeAndHaveMatchingAlbedos),
            Case("expanded-summoning.sprint34-glaive-same-strike-sample", InfernalRules34Tests.GlaiveContactNeedsAQualifiedSampleOfTheSameStrike),
            Case("expanded-summoning.sprint34-native-admission", InfernalRules34Tests.EarlyNativePhaseRetainsClosedAdmission),
            Case("expanded-summoning.sprint34-beard-same-target", InfernalRules34Tests.BeardNeedsTwoDistinctClawsAndOneTarget),
            Case("expanded-summoning.sprint34-beard-miss-duplicate", InfernalRules34Tests.BeardRejectsMissesAndDuplicateEvents),
            Case("expanded-summoning.sprint34-beard-command-owner", InfernalRules34Tests.BeardRejectsStaleCommandsAndSiblingHits),
            Case("expanded-summoning.sprint34-live-ability-modifiers", InfernalRules34Tests.PrintedAbilityModifiersStayLive),
            Case("expanded-summoning.sprint34-mixed-persistence", InfernalRules34Tests.MixedPersistenceOwnsOnlyTheTwoSelectedCreatures),
            Case("expanded-summoning.sprint34-kyton-face-fixture", InfernalRules34Tests.KytonFaceObservationsChooseTheirExactFixtures),
            Case("expanded-summoning.sprint34-kyton-daylight-ownership", KytonDaylightOwnershipTests.StopsBeforeUnownedActions),
            Case("expanded-summoning.sprint34-kyton-matched-ownership", KytonDaylightOwnershipTests.MatchedPhasesStopBeforeForeignClockOrPresentation),
            Case("expanded-summoning.sprint34-kyton-narrative-admission", KytonDaylightOwnershipTests.RequiresEstablishedNarrative),
            Case("expanded-summoning.sprint34-kyton-setup-ownership", KytonDaylightOwnershipTests.RefusesDeferredSetupBeforeAnyEffects),
            Case("expanded-summoning.sprint34-kyton-contact-ownership", KytonDaylightOwnershipTests.ContactLossStopsLaterCapturesAndPoll),
            Case("expanded-summoning.sprint34-kyton-overlay-ownership", KytonDaylightOwnershipTests.OutdoorOverlayLossStaysTerminal),
            Case("expanded-summoning.sprint34-kyton-native-tick-ownership", KytonDaylightOwnershipTests.TickLeaseObeysTheFirstInterruption),
            Case("expanded-summoning.sprint34-kyton-clock-cleanup-owner", KytonDaylightOwnershipTests.ClockCleanupPreservesReplacement),
            Case("expanded-summoning.sprint34-kyton-partial-setup-cleanup", KytonDaylightOwnershipTests.PartialSetupReleasesOwnedResources),
            Case("expanded-summoning.sprint34-kyton-queued-caster", KytonDaylightOwnershipTests.WithdrawsOnlyTheQueuedCaster),
            Case("expanded-summoning.sprint34-kyton-cleanup-control-admission", KytonDaylightOwnershipTests.CleanupControlsRequireMatchingPhaseAndDisposableExit),
            Case("expanded-summoning.sprint34-kyton-foreign-input", KytonDaylightOwnershipTests.ForeignInputDoesNotResumeTheObserver),
            Case("expanded-summoning.sprint35-public-routes", InfernalRules35Tests.HiddenRoutesHaveExactScopeAndQuantity),
            Case("expanded-summoning.sprint35-contact-predicates", InfernalRules35Tests.ContactPredicatesStayDistinct),
            Case("expanded-summoning.sprint35-live-modifiers", InfernalRules35Tests.LiveModifiersDerivePrintedContracts),
            Case("expanded-summoning.sprint35-unholy-blight", InfernalRules35Tests.UnholyBlightKeepsAlignmentAndSaveFractions),
            Case("expanded-summoning.sprint35-poison-gate", InfernalRules35Tests.PoisonRequiresTheWoundingSting),
            Case("expanded-summoning.sprint35-bone-invisibility-identity", InfernalRules35Tests.BoneInvisibilityOwnsItsAppendedEffectIdentity),
            Case("expanded-summoning.sprint35-private-wall-unit-donor", InfernalRules35Tests.PrivateWallUnitHasBoundedShellDonor),
            Case("expanded-summoning.sprint35-wall-formation-breach", InfernalRules35Tests.WallOfIceKeepsFormationAndBreachRulesDistinct),
            Case("expanded-summoning.sprint35-wall-feedback-player-link", InfernalRules35Tests.WallFeedbackReachesAPlayersSummonedBoneDevil),
            Case("expanded-summoning.sprint35-wall-donor-suppression", InfernalRules35Tests.WallSectionHidesOnlyItsDonorBodyMeshes),
            Case("expanded-summoning.sprint35-wall-damage-sequence", InfernalRules35Tests.WallDamageSequenceRequiresContinuousLethalHits),
            Case("expanded-summoning.sprint35-wall-no-blood", InfernalRules35Tests.WallSectionUsesNonBloodHitEffects),
            Case("expanded-summoning.sprint35-wall-feedback-delivery", InfernalRules35Tests.WallFeedbackVerdictRequiresSuccessfulPublication),
            Case("expanded-summoning.sprint35-wall-steam-presentation", InfernalRules35Tests.WallSteamPresentationOnlyFillsTheWallsMissingEffect),
            Case("expanded-summoning.sprint35-wall-steam-no-flames", InfernalRules35Tests.WallSteamHidesOnlyTheCloudsFlameLayers),
            Case("expanded-summoning.sprint35-wall-steam-pool-reuse-verdict", InfernalRules35Tests.WallSteamPoolReuseRequiresTheCapturedInstanceAndACompleteComparison),
            Case("expanded-summoning.sprint35-wall-claim-survives-other-wall", InfernalRules35Tests.WallClaimSurvivesAnotherWallsGridUpdate),
            Case("expanded-summoning.sprint35-wall-section-not-formation-creature", InfernalRules35Tests.WallSectionIsNotAFormationSaveCreature),
            Case("expanded-summoning.sprint35-wall-section-stationary", InfernalRules35Tests.WallSectionIsStationary),
            Case("expanded-summoning.sprint35-wall-section-no-infernal-wound", InfernalRules35Tests.InfernalWoundNeverBleedsAWallSection),
            Case("expanded-summoning.sprint35-bone-natural-reach-not-reach-weapon", InfernalRules35Tests.BoneNaturalReachIsNotAProperFlanking2ReachWeapon),
            Case("expanded-summoning.sprint35-adjacent-routine-complete-passes", InfernalAdjacentRoutineVerdict35Tests.CompleteRoutinesPass),
            Case("expanded-summoning.sprint35-adjacent-routine-misses-resolve", InfernalAdjacentRoutineVerdict35Tests.MissesAreResolvedAttacks),
            Case("expanded-summoning.sprint35-adjacent-routine-partial-fails", InfernalAdjacentRoutineVerdict35Tests.PartialOrLifetimeInterruptedRoutinesFail),
            Case("expanded-summoning.sprint35-adjacent-routine-missing-evidence-fails", InfernalAdjacentRoutineVerdict35Tests.MissingRolesOrEvidenceFail),
            Case("expanded-summoning.sprint35-adjacent-routine-preconditions-fail", InfernalAdjacentRoutineVerdict35Tests.ProperFlanking2AndGeometryPreconditionsFail),
            Case("expanded-summoning.summon-reach4-live-range-preserved-dead-zone-gone", SummonReach4Tests.RowsPreserveLiveRangeAndLeaveTheDeadZone),
            Case("expanded-summoning.summon-reach4-adjacent-outer-beyond", SummonReach4Tests.AdjacentLegalOuterRangeKeptBeyondRejected),
            Case("expanded-summoning.summon-reach4-genuine-reach-weapons-keep-dead-zone", SummonReach4Tests.GenuineReachWeaponsKeepTheirDeadZone),
            Case("expanded-summoning.summon-reach4-mixed-routines-per-attack", SummonReach4Tests.MixedRoutinesKeepPerAttackReach),
            Case("expanded-summoning.summon-reach4-shared-consumers-per-owner", SummonReach4Tests.SharedConsumersAreCorrectedPerOwner),
            Case("expanded-summoning.summon-reach4-correction-exact-stateless", SummonReach4Tests.CorrectionIsExactAndStateless),
            Case("expanded-summoning.summon-reach4-every-pair", SummonReach4Tests.EveryOwnerAndItemPairMatchesARowOrNothing),
            Case("expanded-summoning.summon-reach4-absolute-owners", SummonReach4Tests.AbsoluteRangeOwnersAreTheTwoHugeGiants),
            Case("firearm-marker.count", MarkerCountTests.AgreesWithTheListItReplaces),
            Case("firearm-marker.changes", MarkerCountTests.EveryChangeShowsAtOnce),
            Case("expanded-summoning.summon-reach4-barbed-defense-boundary", SummonReach4Tests.BarbedDefenseFollowsTheSameReachWeaponBoundary),
            Case("expanded-summoning.summon-reach4-adjacent-routine-verdict", SummonAdjacentRoutineVerdict4Tests.Cases),
            Case("expanded-summoning.sprint35-wall-retirement-resumable", InfernalRules35Tests.WallRetirementResumesAndNeverStrandsClaims),
            Case("expanded-summoning.sprint35-original-models", InfernalRules35Tests.OwnedBodiesDecodeAndTailIsIsolated),
            Case("expanded-summoning.sprint36-live-dcs", InfernalRules36Tests.PrintedDcsDeriveFromLiveAbilityScores),
            Case("expanded-summoning.sprint36-public-routes", InfernalRules36Tests.PublicRoutesHaveExactScopeAndQuantity),
            Case("expanded-summoning.sprint36-inert-gaseous-form", InfernalRules36Tests.UnsupportedGaseousFormIdentitiesStayInert),
            Case("expanded-summoning.sprint36-original-models", InfernalRules36Tests.OwnedBodiesDecodeAndRemainDistinct),
            Case("expanded-summoning.sprint36-protective-slime-contact", InfernalRules36Tests.ProtectiveSlimeOnlyQualifiesNaturalContact),
            Case("expanded-summoning.sprint36-useful-dispel", InfernalRules36Tests.DispelNeedsARealUsefulEffect),
            Case("expanded-summoning.sprint36-distinct-sickness", InfernalRules36Tests.StenchAndHeldNauseaKeepSeparateState),
            Case("expanded-summoning.sprint36-cleave-grab-choice", InfernalRules36Tests.HezrouDeclinesGrabOnlyDuringPrivateCleave),
            Case("expanded-summoning.sprint36-alignment-bursts", InfernalRules36Tests.AlignmentBurstsKeepSaveAndSusceptibilityDistinct),
            Case("expanded-summoning.sprint37-public-routes", VrockRules37Tests.PublicRoutesHaveExactScopeAndQuantity),
            Case("expanded-summoning.sprint37-live-screech-dc", VrockRules37Tests.ScreechDifficultyClassFollowsLiveConstitution),
            Case("expanded-summoning.sprint37-recharge-boundary", VrockRules37Tests.RechargingAbilitiesRefuseWhileTheirMarkerStands),
            Case("expanded-summoning.sprint37-demon-exemption", VrockRules37Tests.ScreechExemptsDemonsAndSporesHonourTheirCounters),
            Case("expanded-summoning.sprint37-footprint-relation", VrockRules37Tests.SpatialRelationIsFootprintNotReach),
            Case("expanded-summoning.sprint37-demon-roster", VrockRules37Tests.DemonExemptionResolvesRealIdentities),
            Case("expanded-summoning.sprint37-recorded-speeds", VrockRules37Tests.MovementRecordsBothPrintedSpeeds),
            Case("expanded-summoning.sprint37-printed-defences", VrockRules37Tests.PrintedDefencesDeriveFromTheirBaseValues),
            Case("expanded-summoning.sprint37-original-model", VrockRules37Tests.OwnedBodyDecodesAndIsDistinct),
            Case("expanded-summoning.sprint37-persistence-pair", VrockRules37Tests.PersistenceScopeCarriesTwoOwnedVrocks),
            Case("expanded-summoning.sprint38-printed-contract", GlabrezuRules38Tests.PrintedContractDerivesRatherThanPins),
            Case("expanded-summoning.sprint38-power-word-stun-buckets", GlabrezuRules38Tests.PowerWordStunBucketsFollowCurrentHitPoints),
            Case("expanded-summoning.sprint38-rend-once-per-round", GlabrezuRules38Tests.RendIsOncePerRoundAndNotPerCommand),
            Case("expanded-summoning.sprint38-released-tracker-contrast", GlabrezuRules38Tests.ReleasedTrackerReopensOnACommandChangeAndIsUnchanged),
            Case("expanded-summoning.sprint38-rend-round-stamp", GlabrezuRules38Tests.RendAllowanceReturnsOnTheGameRoundStamp),
            Case("expanded-summoning.sprint40-public-graph", IceDevilRules40Tests.PublicRouteAndDependencies),
            Case("expanded-summoning.sprint40-slow-hit-admission", IceDevilRules40Tests.HitAdmission),
            Case("expanded-summoning.sprint40-native-haste-fallback-hands", IceDevilRules40Tests.NativeHasteAndFallbackHands),
            Case("expanded-summoning.sprint40-bite-strength", IceDevilRules40Tests.BiteStrength),
            Case("expanded-summoning.sprint40-wall-parameters", IceDevilRules40Tests.WallParameters),
            Case("summon-playtest-r1.stirge-canonical-routes", SummonPlaytestR1Tests.StirgeLeavesEveryCanonicalRouteAndNothingElseDoes),
            Case("summon-playtest-r1.stirge-alternate-routes", SummonPlaytestR1Tests.StirgeLeavesEveryAlternateCallerButStaysRegistered),
            Case("summon-playtest-r1.withdrawn-identities-retained", SummonPlaytestR1Tests.WithdrawnIdentitiesStayRegisteredForSaves),
            Case("summon-playtest-r1.only-named-capabilities-withdrawn", SummonPlaytestR1Tests.OnlyTheNamedCapabilitiesAreWithdrawn),
            Case("summon-playtest-r1.load-reconciliation-exact", SummonPlaytestR1Tests.LoadReconciliationIsExactOwnerAndExactIdentity),
            Case("summon-playtest-r2.fear-aura-stationary-once", SummonPlaytestR2Tests.StationaryPairEvaluatesOnceWhenMemoryIsKept),
            Case("summon-playtest-r2.fear-aura-source-specific", SummonPlaytestR2Tests.AdmissionIsSourceSpecificAndKeepsNativeEligibility),
            Case("summon-playtest-r2.fear-aura-memory-durations", SummonPlaytestR2Tests.MemoryDurationsKeepTheEstablishedContract),
            Case("summon-playtest-r2.action-timing-rejects-late-or-unacted", SummonPlaytestR2Tests.ActionTimingRejectsQueuedButLaterOrNeverActed),
            Case("summon-playtest-r2.action-timing-first-cast-round-action", SummonPlaytestR2Tests.ActionTimingAcceptsTheFirstCastRoundAction),
            Case("summon-playtest-r2.readiness-admission-closed", SummonPlaytestR2Tests.ReadinessAdmissionIsClosed),
            Case("summon-playtest-r2.round-zero-first-observation-kept", SummonPlaytestR2Tests.RoundZeroFirstObservationIsKept),
            Case("summon-playtest-r3.portraits-own-art", SummonPlaytestR3Tests.EveryRegisteredSummonOwnsItsPortraitArt),
            Case("summon-playtest-r3.portrait-crop-aspect", SummonPlaytestR3Tests.PortraitCropKeepsTheNativePortraitAspect),
            Case("summon-portraits.menu-routes", SummonPortraitsTests.EveryMenuLeadsToItsReviewedCreatures),
            Case("summon-portraits.portrait-columns", SummonPortraitsTests.EveryPortraitColumnStaysInsideItsArt),
            Case("summon-portraits.reviewed-paintings", SummonPortraitsTests.ShippedPicturesAreTheReviewedPaintings),
            Case("summon-portraits.art-consumers", SummonPortraitsTests.EveryArtConsumerIsRecordedOnce),
            Case("summon-portraits.tracker-fallback", SummonPortraitsTests.TrackerFallbackReachesOnlyItsOwnSummons),
            Case("summon-playtest-r3.ghaele-ray-identities", SummonPlaytestR3Tests.GhaeleLightRayIdentitiesAreRegistered),
            Case("summon-playtest-r3.trample-overrun-rows", SummonPlaytestR3Tests.TrampleAndOverrunRowsStateTheImplementedContract),
            Case("summon-playtest-r3.surface-modal-refusal", SummonPlaytestR3Tests.UnrelatedModalRefusesEveryR3Surface),
            Case("summon-playtest-r4.ten-breath-damage", SummonPlaytestR4Tests.TenBreathsRequireTheMissionDamage),
            Case("summon-playtest-r4.explicit-damage-kinds", SummonPlaytestR4Tests.DamageKindsAreExplicit),
            Case("summon-playtest-r4.exactly-one-redirect", SummonPlaytestR4Tests.RedirectReplacesExactlyOneEntry),
            Case("summon-playtest-r4.owned-breath-identities", SummonPlaytestR4Tests.OwnedBreathIdentitiesAreRegistered),
            Case("summon-playtest-r5.pixie-native-spells", SummonPlaytestR5Tests.PixieAtWillUsesTheNativeSpells),
            Case("summon-playtest-r5.optional-provider-gate", SummonPlaytestR5Tests.OptionalProviderOmitsUnlessExactAndActive),
            Case("summon-playtest-r5.cloud-fog-retired", SummonPlaytestR5Tests.CloudFogRouteIsRetired),
            Case("summon-playtest-r5.mastodon-trample-values", SummonPlaytestR5Tests.MastodonTrampleUsesItsOwnPrintedValues),
            Case("summon-playtest-r5.griffon-one-charge", SummonPlaytestR5Tests.GriffonHasOneNativeCharge),
            Case("risk06-mastodon-trample-ai.actor-predicate", MastodonTrampleAiTests.ActorPredicateIsConservative),
            Case("risk06-mastodon-trample-ai.target-predicate", MastodonTrampleAiTests.TargetPredicateReadsTheLedger),
            Case("risk06-mastodon-trample-ai.planning-never-claims", MastodonTrampleAiTests.PlanningNeverClaims),
            Case("risk06-mastodon-trample-ai.final-segment", MastodonTrampleAiTests.FinalSegmentMustCrossAndPassTheTarget),
            Case("risk06-mastodon-trample-ai.brain-composition", MastodonTrampleAiTests.BrainIsNativePlusOwnedAction),
            Case("summon-playtest-r5.binding-failure-restores-placeholder", SummonPlaytestR5Tests.OptionalBindingFailureRestoresTheGuardedPlaceholder),
            Case("summon-playtest-r5.bindings-independent", SummonPlaytestR5Tests.OneFailedBindingDoesNotBlockTheOther),
            Case("expanded-summoning.sprint39-printed-contract", NalfeshneeRules39Tests.PrintedContractDerivesRatherThanPins),
            Case("expanded-summoning.sprint39-aura-not-double-counted", NalfeshneeRules39Tests.ConstantAuraIsNotCountedTwice),
            Case("expanded-summoning.sprint39-spell-resistance-separation", NalfeshneeRules39Tests.GeneralAndConditionalSpellResistanceStaySeparate),
            Case("expanded-summoning.sprint39-hit-dice-versus-caster-level", NalfeshneeRules39Tests.HitDiceAndCasterLevelAreDifferentQuantities),
            Case("expanded-summoning.sprint39-ranges-scale-with-caster-level", NalfeshneeRules39Tests.SpellLikeRangesScaleWithCasterLevel),
            Case("expanded-summoning.sprint39-greater-dispel-cap", NalfeshneeRules39Tests.GreaterDispelCapIsCasterLevelDerivedAndNotOne),
            Case("expanded-summoning.sprint39-greater-dispel-selection", NalfeshneeRules39Tests.GreaterDispelCarriesOneCheckOverOrderedEffects),
            Case("expanded-summoning.sprint39-nimbus-delayed-identity", NalfeshneeRules39Tests.NimbusKeepsItsOwnDelayedIdentity),
            Case("expanded-summoning.sprint39-attacks-and-feats", NalfeshneeRules39Tests.NaturalAttacksAndFeatsAreThisCreaturesOwn),
            Case("expanded-summoning.sprint18-twenty-six-roots", PrimateRulesTests.TwentySixRootsFollowFromTheCatalogTiers),
            Case("expanded-summoning.sprint18-registered-and-published", PrimateRulesTests.BothApesAreRegisteredAndPublished),
            Case("expanded-summoning.sprint18-ape-two-slams", PrimateRulesTests.ApeProfileIsTwoPrimarySlams),
            Case("expanded-summoning.sprint18-dire-ape-bite-two-claws", PrimateRulesTests.DireApeProfileIsBiteAndTwoPrimaryClaws),
            Case("expanded-summoning.sprint18-rend-live-strength", PrimateRulesTests.RendDamageFollowsLiveStrength),
            Case("expanded-summoning.sprint18-rend-same-target-same-sequence", PrimateRulesTests.RendRequiresBothClawsOnOneTargetInOneSequence),
            Case("expanded-summoning.sprint18-no-stale-rend", PrimateRulesTests.NoStaleRendCrossesACommandOrTurn),
            Case("expanded-summoning.sprint18-exact-land-ranks", PrimateRulesTests.LandSkillsUseExactRanksAndOmitClimbHonestly),
            Case("expanded-summoning.sprint18-omitted-senses", PrimateRulesTests.OmittedSensesAndMovementAreRecordedWithoutSubstitutes),
            Case("expanded-summoning.sprint18-append-only-identities", PrimateRulesTests.NewIdentitiesAppendWithoutMovingAnything),
            Case("expanded-summoning.sprint19-printed-profiles", Sprint19RulesTests.PrintedProfilesDeriveFromTheStatBlocks),
            Case("expanded-summoning.sprint19-climb-costs-no-rank", Sprint19RulesTests.TheOmittedClimbForfeitsNoPrintedRank),
            Case("expanded-summoning.sprint19-merged-skills", Sprint19RulesTests.MergedSkillsAreRecordedRatherThanAdded),
            Case("expanded-summoning.sprint19-ten-roots", Sprint19RulesTests.TenRootsFollowFromTheCatalogTiers),
            Case("expanded-summoning.sprint19-registered-and-published", Sprint19RulesTests.BothCreaturesAreRegisteredAndPublished),
            Case("expanded-summoning.sprint20-printed-profile", Sprint20RulesTests.ThePrintedProfileDerives),
            Case("expanded-summoning.sprint20-no-skill-ranks", Sprint20RulesTests.ItBuysNoSkillRanks),
            Case("expanded-summoning.sprint20-registered-and-withheld", Sprint20RulesTests.TheCreatureIsRegisteredAndWithheld),
            Case("expanded-summoning.sprint20-templated-monster-only", Sprint20RulesTests.ItIsTemplatedOnTheMonsterTableOnly),
            Case("expanded-summoning.sprint20-ledger-append", Sprint20RulesTests.TheLedgerAppendIsExactAndAppendOnly),
            Case("expanded-summoning.sprint20-weapon-keys-resolve", Sprint20RulesTests.EveryProfileWeaponKeyResolvesInTheBuilder),
            Case("expanded-summoning.sprint20-grab-and-poison-stay-put", Sprint20RulesTests.GrabAndPoisonStayOnTheirOwnLimbs),
            Case("expanded-summoning.sprint20-census-wired", Sprint20RulesTests.TheCensusScenarioIsWiredAtEveryGate),
            Case("expanded-summoning.sprint20-review-wired", Sprint20RulesTests.TheReviewScenarioIsWiredAtEveryGate),
            Case("expanded-summoning.sprint20-original-body", Sprint20RulesTests.TheShippedBodyIsTheRefinedOutwardExport),
            Case("expanded-summoning.sprint21-printed-profile", Sprint21RulesTests.ThePrintedProfileDerives),
            Case("expanded-summoning.sprint21-no-skill-ranks", Sprint21RulesTests.ItBuysNoSkillRanks),
            Case("expanded-summoning.sprint21-registered-and-withheld", Sprint21RulesTests.TheCreatureIsRegisteredAndWithheld),
            Case("expanded-summoning.sprint21-quantity-propagation", Sprint21RulesTests.TheQuantityPropagationFollowsTheCharter),
            Case("expanded-summoning.sprint21-ledger-append", Sprint21RulesTests.TheLedgerAppendIsExactAndAppendOnly),
            Case("expanded-summoning.sprint21-weapon-keys-resolve", Sprint21RulesTests.EveryProfileWeaponKeyResolvesInTheBuilder),
            Case("expanded-summoning.sprint21-own-carriers-wired", Sprint21RulesTests.TheOwnCarriersAreWiredRatherThanNamed),
            Case("expanded-summoning.sprint21-grab-rides-both-pincers", Sprint21RulesTests.GrabRidesBothPincers),
            Case("expanded-summoning.sprint21-bebelith-printed-profile", Sprint21RulesTests.TheBebelithPrintedProfileDerives),
            Case("expanded-summoning.sprint21-released-bebelith-identity", Sprint21RulesTests.TheReleasedBebelithIdentityIsPreserved),
            Case("expanded-summoning.sprint21-rot-is-bite-only", Sprint21RulesTests.RotIsBiteOnlyWithThePrintedGraph),
            Case("expanded-summoning.sprint21-rot-clones-released-natives", Sprint21RulesTests.RotClonesTheSameNativeIdentitiesAsTheReleasedPoisons),
            Case("expanded-summoning.sprint21-penetrating-strike", Sprint21RulesTests.PenetratingStrikeIsDescriptorsAndNotABonus),
            Case("expanded-summoning.sprint21-dismantle-touches-no-inventory", Sprint21RulesTests.DismantleArmorTouchesNoInventory),
            Case("expanded-summoning.sprint21-web-reuses-the-seam", Sprint21RulesTests.TheWebReusesTheQualifiedSeam),
            Case("expanded-summoning.sprint21-bebelith-carriers-wired", Sprint21RulesTests.TheBebelithCarriersAreWiredRatherThanNamed),
            Case("expanded-summoning.sprint21-review-wired", Sprint21RulesTests.TheReviewScenarioIsWiredAtEveryGate),
            Case("expanded-summoning.sprint21-census-wired", Sprint21RulesTests.TheDonorCensusIsWiredAndSurveysTwoFamilies),
            Case("expanded-summoning.sprint21-bebelith-review-wired", Sprint21RulesTests.TheBebelithReviewIsReachedAndIsMostlyControls),
            Case("expanded-summoning.sprint21-eighth-foot-is-named", Sprint21RulesTests.OnlyTheEightLeggedCreaturesWalkOnTheFourthChain),
            Case("expanded-summoning.sprint22-published-routes", Sprint22RulesTests.PublishedRoutesRemainAtFiveThroughNine),
            Case("expanded-summoning.sprint22-closed-donor-probe", Sprint22RulesTests.DonorProbeHasAClosedSelection),
            Case("expanded-summoning.sprint22-persistence-native-load-boundary", Sprint22RulesTests.PersistenceScopeArmsTheNativeLoadBoundary),
            Case("expanded-summoning.sprint22-control-alternatives", Sprint22RulesTests.HitsAndCriticalsAreAlternatives),
            Case("expanded-summoning.sprint22-control-negative-cases", Sprint22RulesTests.NegativeControlsCannotManufactureControl),
            Case("expanded-summoning.sprint22-live-strength-dc", Sprint22RulesTests.LiveStrengthAndRacialDiceDriveTheSave),
            Case("expanded-summoning.sprint22-event-identity", Sprint22RulesTests.ReplaysAndDistinctStrikesAreDiscriminated),
            Case("expanded-summoning.sprint22-tail-impact-bound", Sprint22RulesTests.TailImpactPoseIsFiniteAndBounded),
            Case("expanded-summoning.sprint22-profile-carriers", Sprint22RulesTests.TheProfileHasItsPrintedCarriers),
            Case("expanded-summoning.sprint22-original-asset", Sprint22RulesTests.OriginalAssetHasValidGeometryAndReviewedDrivers),
            Case("expanded-summoning.sprint22-diagnostic-values", Sprint22RulesTests.DiagnosticValuesSurviveSerialization),
            Case("expanded-summoning.sprint23-routes", ExpandedSummoningSprint23Tests.RoutesAreExactlyTheCharteredTwelve),
            Case("expanded-summoning.sprint23-profiles", ExpandedSummoningSprint23Tests.ProfilesDeriveThePrintedLines),
            Case("expanded-summoning.sprint23-trample-live-math", ExpandedSummoningSprint23Tests.TrampleUsesD8AndLiveArithmetic),
            Case("expanded-summoning.sprint23-powerful-charge", ExpandedSummoningSprint23Tests.PowerfulChargeIsOneEligibleStrike),
            Case("expanded-summoning.sprint23-tail-trip", ExpandedSummoningSprint23Tests.TailTripRejectsEveryFalsePositive),
            Case("expanded-summoning.sprint23-ledger-append", ExpandedSummoningSprint23Tests.LedgerAppendIsExactAndAllocatedOnce),
            Case("expanded-summoning.sprint23-original-art", ExpandedSummoningSprint23Tests.OriginalBodiesAndIconsOwnExactSilhouettes),
            Case("expanded-summoning.sprint23-released-controls", ExpandedSummoningSprint23Tests.ReleasedControlsStayDistinct),
            Case("expanded-summoning.sprint23-native-scenario", ExpandedSummoningSprint23Tests.NativeReviewScenarioIsExactAndBounded),
            Case("expanded-summoning.sprint23-persistence-published-selection", ExpandedSummoningSprint23Tests.PublishedPersistenceSelectsCreatureRoutes),
            Case("expanded-summoning.sprint23-native-observer", ExpandedSummoningSprint23Tests.NativeReviewObservesRealCommandsAndControls),
            Case("expanded-summoning.sprint23-native-scripts", ExpandedSummoningSprint23Tests.NativeReviewScriptsRejectLooseAdmission),
            Case("expanded-summoning.sprint24-census-selection", Sprint24CensusTests.TheCensusSelectionIsClosedAndExact),
            Case("expanded-summoning.sprint24-census-wiring", Sprint24CensusTests.TheCensusIsWiredAsSaveFreeMetadata),
            Case("expanded-summoning.sprint24-routes", ExpandedSummoningSprint24Tests.RoutesAreTheExactEighteenPublishedRoots),
            Case("expanded-summoning.sprint24-deinonychus-routine", ExpandedSummoningSprint24Tests.DeinonychusHasOneMixedRoleFourAttackRoutine),
            Case("expanded-summoning.sprint24-tyrannosaurus-routine", ExpandedSummoningSprint24Tests.TyrannosaurusHasOnePowerfulBiteAndPrintedFeats),
            Case("expanded-summoning.sprint24-derived-profile", ExpandedSummoningSprint24Tests.HitPointsRanksAndRacialSkillsAreDerived),
            Case("expanded-summoning.sprint24-powerful-bite", ExpandedSummoningSprint24Tests.PowerfulBiteCorrectsOnlyTheSignedStrengthTerm),
            Case("expanded-summoning.sprint24-grab-swallow-gates", ExpandedSummoningSprint24Tests.GrabAndLaterSwallowHaveDifferentSizeGates),
            Case("expanded-summoning.sprint24-bleeding-critical", ExpandedSummoningSprint24Tests.BleedingCriticalRejectsEveryFalsePositive),
            Case("expanded-summoning.sprint24-identity-append", ExpandedSummoningSprint24Tests.IdentityAppendOwnsExactlyTenPrivateCarriers),
            Case("expanded-summoning.sprint24-original-art", ExpandedSummoningSprint24Tests.OriginalBodiesIconsAndRendererOwnershipAreExact),
            Case("expanded-summoning.sprint24-native-review", ExpandedSummoningSprint24Tests.NativeReviewIsClosedAndObservesRequiredSeams),
            Case("expanded-summoning.sprint24-persistence", ExpandedSummoningSprint24Tests.PersistenceScopeOwnsOnlyTheropodsAndNativeStates),
            Case("expanded-summoning.sprint24-swallow-reload-scope", ExpandedSummoningSprint24Tests.NoSwallowerOutlivesTheAcceptedReloadReset),
            Case("swallow.d2-save-callback-with-pending-work", SwallowD2ObserverTests.CallbackAloneCannotCompleteASave),
            Case("swallow.d2-standard-lane-cleanup", SwallowD2ObserverTests.StandardLaneRestoresOwnedAbilityState),
            Case("swallow.d2-real-combat-exit-order", SwallowD2ObserverTests.SwallowRequiresObservedOutOfCombatOrder),
            Case("swallow.d2-retained-payload-is-still-active", SwallowD2ObserverTests.RetainedPayloadMustStillBeActiveAndOwned),
            Case("expanded-summoning.sprint27.profile", ExpandedSummoningSprint27Tests.AdultProfileAndOrdinaryRoles),
            Case("expanded-summoning.sprint27.routes", ExpandedSummoningSprint27Tests.SixNatureRootsRemainHidden),
            Case("expanded-summoning.sprint27.rake", ExpandedSummoningSprint27Tests.RakeIsConditionalWithoutGrab),
            Case("expanded-summoning.sprint27.persistence", ExpandedSummoningSprint27Tests.PersistenceScopeIsExact),
            Case("expanded-summoning.sprint27.reach", ExpandedSummoningSprint27Tests.ReachPreservesNativeBonusesAndOtherConsumers),
            Case("expanded-summoning.sprint27.visual", ExpandedSummoningSprint27Tests.ExactOriginalBodyBinding),
            Case("expanded-summoning.sprint28.routes", ExpandedSummoningSprint28Tests.ElevenRoutesAreSnaOnlyAndPublic),
            Case("expanded-summoning.sprint28.identities", ExpandedSummoningSprint28Tests.IdentitiesAppendAndDonorsRemainExact),
            Case("expanded-summoning.sprint28.rock-policy", ExpandedSummoningSprint28Tests.RockArithmeticAndCatchAreBounded),
            Case("expanded-summoning.sprint28.stone-terrain", ExpandedSummoningSprint28Tests.StoneRockyStealthRequiresSelectedArea),
            Case("expanded-summoning.sprints30-31.exact-public-routes", ExpandedSummoningSprints30And31Tests.BatchKeepsExactPublicRoutesAndReleasedSurface),
            Case("expanded-summoning.sprints30-31.astral-core-rules", ExpandedSummoningSprints30And31Tests.AstralCoreRulesKeepDistinctLevelsAndAuraBoundary),
            Case("expanded-summoning.sprints30-31.astral-hammer-stun", ExpandedSummoningSprints30And31Tests.AstralHammerStunTracksEachOpponentOncePerRound),
            Case("expanded-summoning.sprints30-31.persistence-scope", ExpandedSummoningSprints30And31Tests.PersistenceScopeOwnsExactlySixUnits),
            Case("expanded-summoning.sprints30-31.bootstrap-refusals", ExpandedSummoningSprints30And31Tests.BootstrapCannotAdmitSaveOrUnsupportedPhases),
            Case("expanded-summoning.sprints30-31.outsider-body-contracts", ExpandedSummoningSprints30And31Tests.OutsiderBodiesSatisfyTheirLoaderContracts),
            Case("expanded-summoning.sprint29.public-routes", ExpandedSummoningSprint29Tests.PublicRoutesAreExactAndPriorSurfaceIsPreserved),
            Case("expanded-summoning.sprint29.refusals", ExpandedSummoningSprint29Tests.UnexpectedSuppressionOrMissingIdentityIsRejected),
            Case("expanded-summoning.sprint29.persistence-scope", ExpandedSummoningSprint29Tests.PublicPersistenceScopeRejectsUnrelatedKeys),
            Case("expanded-summoning.sprint26.reach", ExpandedSummoningSprint26Tests.ReachCorrectionPreservesOtherOwnersAndBonuses),
            Case("expanded-summoning.sprint26.temporary-life", ExpandedSummoningSprint26Tests.TemporaryStoneDoesNotAcquireNativeDeathDamage),
            Case("expanded-summoning.sprint26.native-status-mirror", ExpandedSummoningSprint26Tests.OwnCarrierDoesNotMirrorIntoPermanentNativeStone),
            Case("expanded-summoning.sprint26.automatic-recovery", ExpandedSummoningSprint26Tests.AutomaticRecoveryPreservesOnlyOwnedInitializedStone),
            Case("expanded-summoning.sprint26.breath-stage", ExpandedSummoningSprint26Tests.BreathStagesRequireAnotherActivation),
            Case("expanded-summoning.sprint26.live-math", ExpandedSummoningSprint26Tests.BreathMathRemainsLive),
            Case("expanded-summoning.sprint26.charge-runup", ExpandedSummoningSprint26Tests.ChargeRequiresActualRunupBeyondCurrentReach),
            Case("expanded-summoning.sprint26.persistence-scope", ExpandedSummoningSprint26Tests.PersistenceOwnsOnlyTheTwoAssignedCreatures),
            Case("expanded-summoning.sprint26.leap-and-bite", ExpandedSummoningSprint26Tests.LeapBonusAndSavageBiteAreConditionalAndSigned),
            Case("expanded-summoning.sprint25-routes", ExpandedSummoningSprint25Tests.RoutesAreExactlyThreeNatureAllyRootsAndNoMonsterRow),
            Case("expanded-summoning.sprint25-elephant-completed", ExpandedSummoningSprint25Tests.ElephantIsCompletedAndNeverReRegisteredOrSuppressed),
            Case("expanded-summoning.sprint25-public-scope", ExpandedSummoningSprint25Tests.PublicScopePreservesAllReleasedRoutes),
            Case("expanded-summoning.sprint25-derived-arithmetic", ExpandedSummoningSprint25Tests.FrozenAdultArithmeticIsDerivedNotStated),
            Case("expanded-summoning.sprint25-identity-append", ExpandedSummoningSprint25Tests.IdentityAppendOwnsExactlyFivePrivateCarriers),
            Case("expanded-summoning.sprint25-overrun-knockdown", ExpandedSummoningSprint25Tests.OverrunKnocksDownOnlyThroughItsOwnCommand),
            Case("expanded-summoning.sprint25-shipped-bodies", ExpandedSummoningSprint25Tests.ShippedBodiesAreFoundAndAccepted),
            Case("expanded-summoning.sprint25-trample-signed-strength", ExpandedSummoningSprint25Tests.TrampleStrengthArithmeticIsOneRule),
            Case("expanded-summoning.sprint25-donor-rig", ExpandedSummoningSprint25Tests.TheDonorIsTheMeasuredQuadrupedRigAndNotAnIdentity),
            Case("expanded-summoning.sprint25-elephant-profile", ExpandedSummoningSprint25Tests.ElephantProfileIsCorrectedToItsPrintedRoutine),
            Case("expanded-summoning.sprint25-targeted-persistence", ExpandedSummoningSprint25Tests.TargetedPersistenceCannotExpandItsRoster),
            Case("expanded-summoning.sprint25-native-evidence-array", ExpandedSummoningSprint25Tests.NativeEvidenceRetainsArrayAndNestedRuleRows),
            Case("expanded-summoning.sprint25-native-feat-rank-wiring", ExpandedSummoningSprint25Tests.GiantFeatAndRankWiringReachesItsNativeComponents),
            Case("expanded-summoning.sprint25-native-elephant-body-scope", ExpandedSummoningSprint25Tests.ObservedElephantAndBodyCorrectionsStayExact),
            Case("expanded-summoning.sprint19-four-claw-rend", Sprint19RulesTests.FourClawRendNeedsAllFourClawsOnOneTarget),
            Case("expanded-summoning.sprint19-no-stale-rend", Sprint19RulesTests.NoStaleFourClawRendCrossesACommand),
            Case("expanded-summoning.sprint19-review-agrees", Sprint19RulesTests.ReviewExpectationsAgreeWithTheRulesPolicies),
            Case("expanded-summoning.sprint19-scenario-wired", Sprint19RulesTests.TheReviewScenarioIsWiredAtEveryGate),
            Case("expanded-summoning.natural-weapon-keys-resolve", Sprint19RulesTests.EveryProfileWeaponKeyResolvesInTheBuilder),
            Case("expanded-summoning.sprint19-shared-driver-chains", Sprint19RulesTests.BothBodiesDeclareTheSharedDriverChains),
            Case("expanded-summoning.sprint18-donor-is-the-census-choice", PrimateVisualTests.OnlyTheCensusChosenDonorIsAccepted),
            Case("expanded-summoning.sprint18-only-the-two-apes-rebodied", PrimateVisualTests.OnlyTheTwoHiddenApesAreRebodied),
            Case("expanded-summoning.sprint18-no-tail-or-tongue-geometry", PrimateVisualTests.NoApeWeightsTheTailOrTheTongue),
            Case("expanded-summoning.sprint18-shipped-bodies-declare-anatomy", PrimateVisualTests.ShippedBodiesDeclareThePrintedAnatomy),
            Case("expanded-summoning.sprint18-driver-mapping-is-exact", PrimateVisualTests.DriverMappingIsExactAndHasNoFallback),
            Case("expanded-summoning.sprint18-body-pinned-to-its-painting", PrimateVisualTests.EachBodyIsPinnedToItsOwnPainting),
            Case("expanded-summoning.sprint18-instance-owned-resources", PrimateVisualTests.InstanceResourcesAreNamedPerInstance),
            Case("expanded-summoning.sprint18-review-expectations", PrimateVisualTests.ReviewExpectationsAgreeWithThePrintedRules),
            Case("expanded-summoning.sprint18-refined-bodies-outward", PrimateVisualTests.RefinedBodiesShipOutward),
            Case("summon-playtest-r7.glabrezu-small-arms-fused", SummonPlaytestR7Tests.GlabrezuSmallArmsAreOneSkinWithTheChest),
            Case("summon-playtest-r7.export-loader-contracts", SummonPlaytestR7Tests.RevisedExportsSatisfyTheirLoaderContracts),
            Case("sprint7-visual.vis01-nalfeshnee-wing-roots-sound", Sprint7VisualRepairTests.Vis01NalfeshneeWingRootsAreSound),
            Case("tabletop-s5.summon-ownership-mixed", TabletopS5SummonOwnershipTests.MixedOwnersAreSeparated),
            Case("tabletop-s5.summon-ownership-retire", TabletopS5SummonOwnershipTests.OnlyOwnAndAttributableAreRetired),
            Case("sprint7-visual.vis02-salamander-waist-fingers-sound", Sprint7VisualRepairTests.Vis02SalamanderWaistAndFingersAreSound),
            Case("sprint7-visual.vis03-movement-target-identities", Sprint7VisualRepairTests.Vis03MovementTargetIdentitiesAreExact),
            Case("sprint7-visual.vis03-movement-target-text", Sprint7VisualRepairTests.Vis03MovementTargetTextIsTruthful),
            Case("sprint7-visual.vis04-impact-cue-qualification", Sprint7VisualRepairTests.Vis04ImpactCueQualification),
            Case("sprint7-visual.vis05-dust-breath-identity", Sprint7VisualRepairTests.Vis05DustBreathIdentityIsExact),
            Case("sprint7-visual.vis05-dust-tint", Sprint7VisualRepairTests.Vis05DustTintKeepsOpacityAndBrightness),
            Case("sprint7-visual.vis05-call-site-ownership", Sprint7VisualRepairTests.Vis05CallSiteAdoptionOwnership),
            Case("sprint7-visual.admission-boundaries", Sprint7VisualRepairTests.Sprint7AdmissionBoundaries),
            Case("sprint7-visual.observer-ownership", Sprint7VisualRepairTests.Sprint7ObserverOwnsOnlyItsAcquisitions),
            Case("sprint7-visual.trumpet-reload-verdict", Sprint7VisualRepairTests.TrumpetReloadVerdict),
            Case("sprint7-visual.trumpet-probe-abandonment", Sprint7VisualRepairTests.TrumpetProbeAbandonmentRestores),
            Case("sprint7-visual.probe-cleanup-reaches-slot", Sprint7VisualRepairTests.ProbeCleanupReachesSlot),
            Case("sprint7-visual.trumpet-owned-save", Sprint7VisualRepairTests.TrumpetOwnedSaveBoundary),
            Case("sprint7-visual.probe-slot-destroys-each-unit-once", Sprint7VisualRepairTests.ProbeSlotDestroysEachUnitOnce),
            Case("sprint7-visual.impact-cue-playback-verdicts", Sprint7VisualRepairTests.ImpactCuePlaybackVerdicts),
            Case("sprint7-visual.ghaele-attribution", Sprint7VisualRepairTests.GhaeleAttributionRequiresPositiveSamples),
            Case("sprint7-visual.cell-ownership-and-capture", Sprint7VisualRepairTests.Sprint7CellOwnershipAndCaptureVerdicts),
            Case("sprint7-visual.ghaele-lighting-and-loan", Sprint7VisualRepairTests.GhaeleLightingAndLoanVerdicts),
            Case("sprint7-visual.probe-final-releases-per-item", Sprint7VisualRepairTests.ProbeFinalReleasesPerItem),
            Case("sprint7-visual.ghaele-early-release-failures-reach-slot", Sprint7VisualRepairTests.GhaeleEarlyReleaseFailuresReachSlot),
            Case("sprint7-visual.effects-cell-sequence-isolation", Sprint7VisualRepairTests.EffectsCellSequenceIsolation),
            Case("sprint7-visual.ghaele-late-units-reach-slot", Sprint7VisualRepairTests.GhaeleLateUnitsReachSlot),
            Case("sprint7-visual.effects-ownership-recovery", Sprint7VisualRepairTests.EffectsOwnershipRecovery),
            Case("sprint7-visual.combined-run-verdicts-agree", Sprint7VisualRepairTests.CombinedRunVerdictsAgree),
            Case("summon-playtest-r6.aid-cast-style", SummonPlaytestR6Tests.AidCastStyleSurvivesTargetRewriting),
            Case("summon-playtest-r6.redcap-kmg-origin", SummonPlaytestR6Tests.RedcapBindingRequiresKmgSummonContext),
            Case("summon-playtest-r6.observer-cast-gesture", SummonPlaytestR6Tests.ObserverRejectsMissingCastGesture),
            Case("summon-playtest-r6.observer-scythe-roll", SummonPlaytestR6Tests.ObserverRequiresScytheClipAtTheRealRoll),
            Case("summon-playtest-r6.arrival-rim", SummonPlaytestR6Tests.ArrivalRimsEndWithoutTouchingOtherEffects),
            Case("summon-playtest-r6.observer-passive", SummonPlaytestR6Tests.R6ObserverOnlyObservesAbilityProgress),
            Case("summon-playtest-r6.cast-cue-once-per-execution", SummonPlaytestR6Tests.CastCuesFireOncePerExecution),
            Case("summon-playtest-r6.cue-retirement-lifecycle", SummonPlaytestR6Tests.RetirementStopsOnlyUnfinishedOwnedPlayback),
            Case("summon-playtest-r6.cue-retirement-observation", SummonPlaytestR6Tests.ObserverRequiresARealStopAndEnd),
            Case("summon-playtest-r6.lantern-execution-observation", SummonPlaytestR6Tests.ObserverRequiresRealLanternExecution),
            Case("summon-playtest-r6.lantern-donor-per-view", SummonPlaytestR6Tests.LanternDonorChangeIsPerViewAndReversible),
            Case("expanded-summoning.summon-glow-scope", SummonGlowPolicyTests.OnlyKmgSummonsWithoutARegisteredRimLoseTheGlow),
            Case("expanded-summoning.summon-glow-patch", SummonGlowPolicyTests.ThePatchTouchesOnlyTheSummonedCreatureVisualEffect),
            Case("expanded-summoning.salamander-tail-gait-shape", SalamanderTailGaitTests.TheWaveHoldsTheWaistAndHeights),
            Case("expanded-summoning.salamander-tail-gait-inputs", SalamanderTailGaitTests.TheGaitInputsFailSafe),
            Case("expanded-summoning.salamander-tail-gait-malformed", SalamanderTailGaitTests.MalformedRestPointsAreRefused),
            Case("expanded-summoning.salamander-tail-gait-scope", SalamanderTailGaitTests.TheAttachmentDrivesOnlyItsOwnTailOutsideTheSlap),
            Case("expanded-summoning.salamander-undissolved-body", SalamanderTailGaitTests.TheOwnedBodyStartsUndissolved),
            Case("expanded-summoning.salamander-tail-trail-rest", SalamanderTailTrailTests.TheRestCoilIsLaidExactly),
            Case("expanded-summoning.salamander-tail-trail-turn-in-place", SalamanderTailTrailTests.ATurnInPlaceLeavesTheCoil),
            Case("expanded-summoning.salamander-tail-trail-no-skate", SalamanderTailTrailTests.LaidTailDoesNotSkateSideways),
            Case("expanded-summoning.salamander-tail-trail-length", SalamanderTailTrailTests.TheTailNeitherStretchesNorRunsOut),
            Case("expanded-summoning.salamander-tail-trail-retrace", SalamanderTailTrailTests.TheCoilDoesNotPinchWhenTheWaistRetraces),
            Case("expanded-summoning.salamander-tail-trail-scale", SalamanderTailTrailTests.AnEnlargedTailLaysTheSameShapeLarger),
            Case("expanded-summoning.salamander-tail-trail-fill", SalamanderTailTrailTests.FillMatchesPointsWithoutAllocating),
            Case("expanded-summoning.salamander-tail-trail-corners", SalamanderTailTrailTests.SharpCornersNeitherPinchNorSwingTheTip),
            Case("expanded-summoning.salamander-tail-trail-rest-departure", SalamanderTailTrailTests.TheRestCoilIsNotALegToReverse),
            Case("expanded-summoning.salamander-tail-trail-stopped-mid-fold", SalamanderTailTrailTests.TheCoilHoldsStillWhenTheWaistStopsMidFold),
            Case("expanded-summoning.salamander-tail-gait-placement-and-storeys", SalamanderTailTrailTests.PausedRelocationAndStoreysArePlacementsAndHolds),
            Case("expanded-summoning.salamander-tail-trail-no-roll", SalamanderTailTrailTests.BonesTurnAboutTheVerticalWithoutRolling),
            Case("expanded-summoning.salamander-tail-trail-malformed", SalamanderTailTrailTests.MalformedTrailInputsAreRefused),
            Case("expanded-summoning.salamander-tail-trail-scope", SalamanderTailTrailTests.TheAttachmentLaysTheTrailOutsideTheSlap),
            Case("expanded-summoning.babau-readability-gain", BabauReadabilityTests.TheGainIsUniformAndBounded),
            Case("expanded-summoning.babau-readability-albedo", BabauReadabilityTests.TheGainLivesInTheBabausOwnAlbedo),
            Case("expanded-summoning.babau-readability-shipped-png", BabauReadabilityTests.TheShippedAlbedoDoesNotClipAtTheShippedGain),
            Case("expanded-summoning.repaired-first-exports", RepairedBodyTests.FirstExportsShipRepairedOutward),
            Case("expanded-summoning.cleanup2-native-admission", ExpandedSummoningNativeProfileTests.Cleanup2RequiresExactFreshSaveFreePhase),
            Case("expanded-summoning.cleanup2-elemental-learning-copy", Cleanup2ElementalPresentationTests.LearningFilterUsesFreshCopyAndKeepsSelectedKnownAndForeignRows),
            Case("expanded-summoning.cleanup2-elemental-source-selection", Cleanup2ElementalSourceChooserTests.ExplicitSourceSelectionNeverPoolsOrFallsBack),
            Case("expanded-summoning.cleanup2-druid-native-arrays", Cleanup2DruidConversionTests.ExactNativeQuantityArraysReplaceTheIncorrectParentAssumption),
            Case("expanded-summoning.cleanup2-druid-native-quantity", Cleanup2DruidConversionTests.EveryNativeSourceResolvesItsOwnRankAndQuantity),
            Case("expanded-summoning.cleanup2-druid-projection-ownership", Cleanup2DruidConversionTests.ProjectionRetainsOriginalSourceAndForeignObjectAuthority),
            Case("expanded-summoning.cleanup2-druid-menu-records-once", Cleanup2DruidConversionTests.MenuChecksEachRecordOnceAndKeepsRowOrder),
            Case("expanded-summoning.cleanup4-druid-prepared-parent-rows", Cleanup2DruidConversionTests.PreparedParentDropsItsOwnQuantityRowsWithoutDuplicates),
            Case("expanded-summoning.pol06-cotw-additional-conversion-levels", Cleanup2DruidConversionTests.AdditionalConversionLevelsAreLowerHeldOnceTiers),
            Case("expanded-summoning.pol06-cotw-additional-conversion-rank", Cleanup2DruidConversionTests.AdditionalRowsRankAfterOrdinaryRowsInTheirOwnOrder),
            Case("expanded-summoning.pol06-cotw-additional-conversion-projection", Cleanup2DruidConversionTests.AdditionalRowsProjectBesideOrdinaryRowsAndUnprojectedOnesStay),
            Case("expanded-summoning.pol06-observer-exact-associations", Pol06ConversionObservationVerdictTests.ExactAssociationsPass),
            Case("expanded-summoning.pol06-observer-crossed-quantities-fail", Pol06ConversionObservationVerdictTests.CrossedD3AndD4AssociationsFailWhileTheAggregatePasses),
            Case("expanded-summoning.pol06-observer-missing-duplicate-unexpected", Pol06ConversionObservationVerdictTests.MissingDuplicateAndUnexpectedChildrenFail),
            Case("expanded-summoning.pol06-observer-identity-raw-retained", Pol06ConversionObservationVerdictTests.ConversionIdentityRawAndRetainedRowsAreChecked),
            Case("expanded-summoning.pol06-observer-controlled-counts", Pol06ConversionObservationVerdictTests.ControlledCountsAndQuantityExpressions),
            Case("expanded-summoning.cleanup2-elemental-source-stale-cancel", Cleanup2ElementalSourceChooserTests.StaleForeignAndCancelledSelectionsSpendNothing),
            Case("expanded-summoning.cleanup2-elemental-source-identities", Cleanup2ElementalSourceChooserTests.AllSixRanksAndFourElementsHaveExactNativeIdentity),
            Case("expanded-summoning.cleanup2-elemental-source-retained-context", Cleanup2ElementalSourceChooserTests.RetainedInvocationDriftRefusesWithoutSubstitutingFreshChild),
            Case("expanded-summoning.cleanup2-elemental-launcher-no-original-tile", Cleanup2ElementalLauncherStagingTests.ReportedFourthLevelRowWithoutOriginalTileGetsNoLauncher),
            Case("expanded-summoning.cleanup2-elemental-launcher-legacy-original", Cleanup2ElementalLauncherStagingTests.LegacyPreparedOriginalTileKeepsTheLauncherInItsPlace),
            Case("expanded-summoning.cleanup2-elemental-launcher-minimum-level", Cleanup2ElementalLauncherStagingTests.LowerSourceLevelReceivesTheLauncherAndOriginalTileLeaves),
            Case("expanded-summoning.cleanup2-elemental-launcher-refill", Cleanup2ElementalLauncherStagingTests.EveryNativeRefillStagesOneFreshLauncherWithoutWritingRows),
            Case("expanded-summoning.cleanup2-elemental-console-launcher-no-consolidation", Cleanup2ElementalConsoleLauncherTests.NoConsolidationKeepsTheNativeSelectorExactly),
            Case("expanded-summoning.cleanup2-elemental-console-launcher-foreign-removed-rows", Cleanup2ElementalConsoleLauncherTests.ForeignRemovedRowsAreRefused),
            Case("expanded-summoning.cleanup2-elemental-console-launcher-first-consolidated-position", Cleanup2ElementalConsoleLauncherTests.OneLauncherTakesTheFirstConsolidatedPosition),
            Case("expanded-summoning.cleanup2-elemental-console-launcher-stale-before-commit", Cleanup2ElementalConsoleLauncherTests.StaleSelectorBeforeCommitWritesNothing),
            Case("expanded-summoning.cleanup2-elemental-console-launcher-partial-commit-rollback", Cleanup2ElementalConsoleLauncherTests.PartialCommitFailureRollsBackOnlyItsOwnState),
            Case("expanded-summoning.cleanup2-elemental-console-launcher-commit-disposal", Cleanup2ElementalConsoleLauncherTests.SuccessfulCommitDisposesRemovedRowsOnceAfterWrite),
            Case("expanded-summoning.cleanup2-elemental-console-result-routes", Cleanup2ElementalConsoleLauncherTests.ResultRoutesSpendOnlyAnExactCurrentSource),
            Case("expanded-summoning.cleanup2-elemental-chooser-no-original-every-world-mode", Cleanup2ElementalChooserLifecycleTests.NoOriginalTileKeepsNativeRowsInEveryWorldMode),
            Case("expanded-summoning.cleanup2-elemental-chooser-paused-and-unpaused", Cleanup2ElementalChooserLifecycleTests.RetainedOriginalOpensWhilePausedAndUnpaused),
            Case("expanded-summoning.cleanup2-elemental-chooser-pause-transitions-reopen", Cleanup2ElementalChooserLifecycleTests.PauseTransitionsKeepOneViewAndReopenWithoutStaleUi),
            Case("expanded-summoning.cleanup2-elemental-chooser-cancel-no-spend", Cleanup2ElementalChooserLifecycleTests.CancellationSpendsNothingAndReleasesExactlyItsCount),
            Case("expanded-summoning.cleanup2-elemental-chooser-keyboard-recovery", Cleanup2ElementalChooserLifecycleTests.FailedRestorationRecoversOnlyOnAProvablySafeContext),
            Case("expanded-summoning.cleanup2-elemental-chooser-foreign-keyboard-owner", Cleanup2ElementalChooserLifecycleTests.ForeignKeyboardOwnerIsNeverStolenOrCleared),
            Case("expanded-summoning.cleanup2-elemental-chooser-native-rows-fallback", Cleanup2ElementalChooserLifecycleTests.RefusedLauncherRestoresTheOriginalNativeTileOnce),
            Case("expanded-summoning.cleanup2-elemental-chooser-destroyed-owner", Cleanup2ElementalChooserLifecycleTests.DestroyedOwnerOrMissingGameClosesWithoutDereference),
            Case("expanded-summoning.cleanup2-elemental-learning-budget", Cleanup2ElementalPresentationTests.LearningBudgetCountsDistinctUnknownSelectableRowsAndExtraSlots),
            Case("expanded-summoning.cleanup2-elemental-learning-refusal", Cleanup2ElementalPresentationTests.UnverifiedLearningContextAlwaysReturnsIndependentOriginalCopy),
            Case("expanded-summoning.original-summon-elemental-book-hidden", Cleanup2ElementalPresentationTests.DefaultOptionHidesOriginalBookRowsButKeepsSpecialAndForeignRows),
            Case("expanded-summoning.original-summon-elemental-learning-hidden", Cleanup2ElementalPresentationTests.DefaultOptionLearningFilterHidesEveryUnselectedOriginalRank),
            Case("expanded-summoning.original-summon-elemental-decision", Cleanup2ElementalPresentationTests.HideDecisionCoversHiddenRevealedAndModuleInactive),
            Case("expanded-summoning.original-summon-elemental-mixed-metamagic", Cleanup2ElementalPresentationTests.MixedOrdinaryAndMetamagicRowsKeepOrderAndAnyLevelSpecialGrants),
            Case("expanded-summoning.cleanup2-label-map", Cleanup2SummonPresentationTests.ExplicitLabelsCoverPublishedRoutesAndKeepNaturalNames),
            Case("expanded-summoning.cleanup2-currentstack-roster", Cleanup2CreatureReviewRosterTests.EveryAdvertisedWorkingKeyResolvesToItsPublishedNativeObserverVariant),
            Case("expanded-summoning.cleanup2-currentstack-roster-refusal", Cleanup2CreatureReviewRosterTests.FrostUnknownDuplicatesAndUnsupportedQuantitiesFailBeforeAnyBatchIsReturned),
            Case("expanded-summoning.cleanup2-label-metadata", Cleanup2SummonPresentationTests.FamilySubtypeSizeTemplateAndQuantityComposeIndependently),
            Case("expanded-summoning.cleanup2-native-coverage", Cleanup2SummonPresentationTests.EveryLegacySourceRequiresCompleteBehaviorCoverage),
            Case("expanded-summoning.cleanup2-repeat-publication", Cleanup2SummonPresentationTests.RepeatPublicationKeepsForeignChoicesAndRejectsIdentityConflicts),
            Case("expanded-summoning.cleanup2-giant-identities", Cleanup2GiantPresentationTests.ExactIdentitiesMatchReleasedUnitsAndFrostConsumers),
            Case("expanded-summoning.cleanup2-frost-provenance", Cleanup2GiantPresentationTests.NativeFrostRequiresActualSummonedSourceIdentity),
            Case("expanded-summoning.cleanup2-giant-scale", Cleanup2GiantPresentationTests.MeasuredHeightIsRelativeToHumanAndNeverCompounds),
            Case("expanded-summoning.cleanup2-giant-calibration-refusal", Cleanup2GiantPresentationTests.MissingWrongOrInvalidCalibrationNeverChangesScale),
            Case("expanded-summoning.cleanup2-giant-visibility-refusal", Cleanup2GiantPresentationTests.RefusedNativeHideRestoresThatHideNotThePreviousState),
            Case("expanded-summoning.cleanup3-giant-frost-effects", Cleanup2GiantPresentationTests.OnlyFireAndStormDropTheFrostDonorEffects),
            Case("expanded-summoning.cleanup4-giant-native-size", Cleanup2GiantPresentationTests.NativeSizeAppliesFamilyHeightAndHugeSpaceOnce),
            Case("expanded-summoning.cleanup2-giant-palette-scope", Cleanup2GiantPaletteTests.ExactBodySelectorsAndSummonScope),
            Case("expanded-summoning.cleanup2-giant-palette-proof", Cleanup2GiantPaletteTests.ProofRequiresExactIdentityAndWholeBodyTreatment),
            Case("expanded-summoning.cleanup2-giant-palette-channels", Cleanup2GiantPaletteTests.WholeBodyTransformsLiftCloudAndRetainAlphaAndShading),
            Case("expanded-summoning.cleanup2-giant-palette-refusal", Cleanup2GiantPaletteTests.TransformRejectsUnboundedPixelsAndUnreviewedFamilies),
            Case("expanded-summoning.cleanup2-crab-animation-sources", CrabSummonAnimationBindingPolicyTests.AllPublishedSourcesRequireExactScope),
            Case("expanded-summoning.cleanup2-production-gesture-ownership", SummonAttackGesturePolicyTests.ExactSourcesAndEveryOwnershipGate),
            Case("expanded-summoning.cleanup2-production-gesture-sources", SummonAttackGesturePolicyTests.TailSourceCensusMatchesPublishedSummonAdapters),
            Case("expanded-summoning.cleanup2-production-gesture-curves", SummonAttackGesturePolicyTests.OriginalCurvesAreFiniteBoundedAndReturnToZero),
            Case("expanded-summoning.cleanup2-crab-animation-refusal", CrabSummonAnimationBindingPolicyTests.EveryOwnershipGateRejectsIndependently),
            Case("expanded-summoning.cleanup2-elemental-identities", Cleanup2ElementalPresentationTests.ObservedRanksHaveCompleteCanonicalSpeciesMetadata),
            Case("expanded-summoning.cleanup2-elemental-preserve-references", Cleanup2ElementalPresentationTests.CurrentIncompleteInventoryAndSavedInvocationsAlwaysPreserve),
            Case("expanded-summoning.cleanup2-elemental-protected-consumers", Cleanup2ElementalPresentationTests.DomainItemNpcAndUniqueConsumersCannotBecomeRedundantByName),
            Case("expanded-summoning.cleanup2-elemental-access-proof", Cleanup2ElementalPresentationTests.DiscoveryNeedsEveryAccessCoverageAndCompatibilityProof),
            Case("expanded-summoning.refinement-stirge-route", VisualRefinementReviewTests.StirgeRefinementFollowsItsPreyReview),
            Case("expanded-summoning.refinement-packet-complete", VisualRefinementReviewTests.RefinementPacketRequiresEveryStill),
            Case("expanded-summoning.refinement-ant-admission", VisualRefinementReviewTests.AntStanceAdmissionIsExact),
            Case("blueprints.ledger-fits-the-loader-bound", BlueprintManifestSizeTests.ShippedLedgerFitsTheLoaderBound),
            Case("blueprints.ledger-bound-still-rejects", BlueprintManifestSizeTests.TheCorruptionBoundStillRejectsBothEnds),
            Case("blueprints.ledger-hard-link", BlueprintManifestSizeTests.HardLinkUsesTheDeployedLedger),
            Case("blueprints.ledger-symbolic-link", BlueprintManifestSizeTests.SymbolicLinkUsesTheTargetLength),
            Case("blueprints.manifest-generation-shared-once", BlueprintManifestGenerationTests.OneLibraryAndRootReadTheLedgerOnce),
            Case("blueprints.manifest-generation-other-library-or-root", BlueprintManifestGenerationTests.AnotherLibraryOrRootLoadsAgain),
            Case("blueprints.manifest-generation-failure-not-held", BlueprintManifestGenerationTests.AFailedLoadIsNeverHeld),
            Case("blueprints.manifest-generation-failure-elsewhere", BlueprintManifestGenerationTests.AFailureElsewhereKeepsTheHeldManifest),
            Case("blueprints.manifest-generation-same-length-edit", BlueprintManifestGenerationTests.SameLengthEditStaysOutOfTheGenerationAndFailsTheStrictLoad),
            Case("expanded-summoning.crocodilian-death-roll-damage", ExpandedSummoningCrocodilianRulesTests.DeathRollDamageIsDerivedAndNotTheBite),
            Case("expanded-summoning.crocodilian-death-roll-live-strength", ExpandedSummoningCrocodilianRulesTests.DeathRollFollowsLiveStrength),
            Case("expanded-summoning.crocodilian-death-roll-base-bite", ExpandedSummoningCrocodilianRulesTests.DeathRollAdjustsOnlyTheCapturedBaseBite),
            Case("expanded-summoning.crocodilian-land-skills", ExpandedSummoningCrocodilianRulesTests.LandSkillsUseExactRanksWithoutMobility),
            Case("expanded-summoning.crocodilian-death-roll-refusals", ExpandedSummoningCrocodilianRulesTests.DeathRollIsRefusedWhereTheRulesRefuseIt),
            Case("expanded-summoning.crocodilian-death-roll-maneuver", ExpandedSummoningCrocodilianRulesTests.DeathRollObeysTheManeuverRollRules),
            Case("expanded-summoning.crocodilian-one-rider", ExpandedSummoningCrocodilianRulesTests.OneMaintainResolvesExactlyOneRider),
            Case("expanded-summoning.crocodilian-swallow-numbers", ExpandedSummoningCrocodilianRulesTests.SwallowNumbersComeFromTheCreature),
            Case("expanded-summoning.crocodilian-sprint-limit", ExpandedSummoningCrocodilianRulesTests.SprintIsOncePerMinuteAndNotOncePerSummoning),
            Case("expanded-summoning.crocodilian-sprint-ai-fallback", ExpandedSummoningCrocodilianRulesTests.SprintBrainKeepsNaturalActionsAndOneEngagementGate),
            Case("expanded-summoning.sprint15-drone-advanced-template", ExpandedSummoningSprint15Tests.TheDroneIsTheSoldierWithTheAdvancedTemplate),
            Case("expanded-summoning.sprint15-stag-beetle-trample", ExpandedSummoningSprint15Tests.TheStagBeetleTrampleDerivesToItsPrintedLine),
            Case("expanded-summoning.sprint15-stag-beetle-stat-block", ExpandedSummoningSprint15Tests.TheStagBeetleMatchesItsPrintedStatBlock),
            Case("expanded-summoning.sprint14-ant-poison-frequency", ExpandedSummoningSprint14Tests.AntPoisonCarriesThePrintedFrequency),
            Case("expanded-summoning.sprint14-worker-template", ExpandedSummoningSprint14Tests.TheWorkerIsTheSoldierWithoutItsSting),
            Case("expanded-summoning.sprint14-sting-is-its-own-weapon", ExpandedSummoningSprint14Tests.TheStingIsItsOwnWeaponSoThePoisonCannotReachTheBite),
            Case("expanded-summoning.sprint14-luminescence-claims-nothing", ExpandedSummoningSprint14Tests.LuminescenceClaimsNoMechanicalEffect),
            Case("expanded-summoning.sprint14-registered-and-withheld", ExpandedSummoningSprint14Tests.TheThreeInsectsAreRegisteredAndWithheld),
            Case("expanded-summoning.sprint14-tier-coverage", ExpandedSummoningSprint14Tests.EachInsectOccupiesItsTierUpward),
            Case("expanded-summoning.sprint14-identities", ExpandedSummoningSprint14Tests.Sprint14IdentitiesAreDeclaredAndAppendOnly),
            Case("expanded-summoning.sprint14-no-fourth-foot", ExpandedSummoningSprint14Tests.NoSprint14MeshMayBindTheDonorsFourthFoot),
            Case("expanded-summoning.sprint14-six-visible-legs", ExpandedSummoningSprint14Tests.EachShippedInsectMeshDeclaresSixVisibleLegs),
            Case("expanded-summoning.sprint14-per-kind-bone-allowlist", ExpandedSummoningSprint14Tests.EachInsectGetsOnlyTheBonesItsOwnKindMayDrive),
            Case("expanded-summoning.sprint14-loaded-insects-are-shipped", ExpandedSummoningSprint14Tests.EveryLoadedInsectIsAlsoShipped),
            Case("expanded-summoning.sprint14-painting-hashes", ExpandedSummoningSprint14Tests.EachInsectPaintingMatchesItsDeclaredHash),
            Case("expanded-summoning.sprint14-corrupt-mesh-refused", ExpandedSummoningSprint14Tests.ACorruptedSprint14MeshIsRefusedByItsOwnAllowlist),
            Case("expanded-summoning.sprint14-ant-trip-and-skills", ExpandedSummoningSprint14Tests.BothAntCastesCarryTheirPrintedTripDefenceAndSkills),
            Case("expanded-summoning.sprint14-unit-type", ExpandedSummoningSprint14Tests.NoSprint14InsectKeepsTheDonorsUnitType),
            Case("expanded-summoning.sprint14-injury-poison-needs-a-wound", ExpandedSummoningSprint14Tests.AnInjuryPoisonNeedsAnActualWound),
            Case("expanded-summoning.sprint14-glow-lifecycle", ExpandedSummoningSprint14Tests.TheBeetleGlowFollowsItsBodyAndReleasesInFrame),
            Case("expanded-summoning.sprint14-catalog-matches-ledger", ExpandedSummoningSprint14Tests.TheIdentityCatalogMatchesTheLedgerExactly),
            Case("expanded-summoning.sprint13-bay-exemptions", ExpandedSummoningSprint13Tests.BaySparesEvilOutsidersAndHonoursItsOwnImmunity),
            Case("expanded-summoning.sprint13-shadow-blend", ExpandedSummoningSprint13Tests.ShadowBlendHasExactlyThePrintedTwoNegations),
            Case("expanded-summoning.sprint13-mastiff-attacks", ExpandedSummoningSprint13Tests.ShadowMastiffAttacksFollowItsPrintedNumbers),
            Case("expanded-summoning.sprint13-bay-bounded-ai", ExpandedSummoningSprint13Tests.BayIsPlayerActivatedAndNeverAnAiChoice),
            Case("expanded-summoning.sprint13-original-visuals", ExpandedSummoningSprint13Tests.Sprint13OriginalVisualsAreDeterministicAndDelivered),
            Case("expanded-summoning.sprint13-frog-view-scale", ExpandedSummoningSprint13Tests.PoisonFrogIsViewScaledWithoutTouchingItsMechanics),
            Case("harness.focused-selection-filter", FocusedSelectionFilterSelectsWhatItSays),
            Case("expanded-summoning.sprint10-stirge-attach-policy", ExpandedSummoningSprint10Tests.StirgeAttachRulesBoundDrainAndDetachment),
            Case("expanded-summoning.sprint10-stirge-published-registration", ExpandedSummoningSprint10Tests.StirgePublishesAtAllNineNatureTiers),
            Case("expanded-summoning.sprint10-wasp-registration", ExpandedSummoningSprint10Tests.GiantWaspRegisteredUnderSuppressionAtExactTiers),
            Case("expanded-summoning.sprint10-wasp-poison-policy", ExpandedSummoningSprint10Tests.GiantWaspPoisonTracksConstitutionAndTabletopExposure),
            Case("expanded-summoning.sprint10-wasp-original-visual", ExpandedSummoningSprint10Tests.GiantWaspOriginalVisualUsesAuditedInstanceBinding),
            Case("expanded-summoning.sprint10-stirge-original-visual", ExpandedSummoningSprint10Tests.StirgeOriginalVisualIsBoundAndPackaged),
            Case("expanded-summoning.sprint10-wasp-published-icon", ExpandedSummoningSprint10Tests.PublishedWaspHasOwnIconConsumers),
            Case("expanded-summoning.sprint10-stirge-published-review", ExpandedSummoningSprint10Tests.Sprint10CreatureReviewAcceptsPublishedStirge),
            Case("expanded-summoning.sprint10-wasp-quantity", ExpandedSummoningSprint10Tests.WaspQuantityCoveragePublishesAllLegalVariants),
            Case("expanded-summoning.sprint10-wasp-vermin-probe", ExpandedSummoningSprint10Tests.WaspVerminProbeUsesTheNativeTypeFeature),
            Case("expanded-summoning.sprint10-wasp-owned-species-marker", ExpandedSummoningSprint10Tests.WaspHasAnOwnedSpeciesMarker),
            Case("expanded-summoning.sprint10-wasp-native-flight-combat", ExpandedSummoningSprint10Tests.HiddenWaspUsesBoundedNativeFlightCombatReview),
            Case("expanded-summoning.sprint10-stirge-native-attack-visual", ExpandedSummoningSprint10Tests.HiddenStirgeHasBoundedNativeAttackVisualReview),
            Case("expanded-summoning.sprint9-dire-bat-publication", ExpandedSummoningSprint9Tests.DireBatPublishesOnlyItsPreservedPlacements),
            Case("expanded-summoning.sprint9-flying-persistence", ExpandedSummoningSprint9Tests.EagleAndBatPersistWithTheirOwnViews),
            Case("expanded-summoning.sprint9-dire-bat-asset", ExpandedSummoningSprint9Tests.DireBatOriginalMeshAndPaintingAreBound),
            Case("expanded-summoning.sprint9-eagle-asset", ExpandedSummoningSprint9Tests.EagleOriginalMeshAndPaintingAreBound),
            Case("expanded-summoning.sprint8-cheetah-sprint", ExpandedSummoningSprint8Tests.CheetahSprintIsBounded),
            Case("expanded-summoning.sprint8-coats", ExpandedSummoningSprint8Tests.ProceduralCoatsAreBounded),
            Case("expanded-summoning.sprint8-ledger-icons", ExpandedSummoningSprint8Tests.LedgerAndIconsCoverTheTiger),
            Case("expanded-summoning.correction-grab-rake-identity", ExpandedSummoningCorrectionTests.GrabAndRakeFollowAttackIdentity),
            Case("expanded-summoning.correction-grab-sizes", ExpandedSummoningCorrectionTests.GrabSizesAndSwallowLimitsAreUniversal),
            Case("expanded-summoning.correction-mephit-roles", ExpandedSummoningCorrectionTests.MephitRolesAreProjectOwned),
            Case("expanded-summoning.correction-cyclops-web-hooves", ExpandedSummoningCorrectionTests.CyclopsWebAndHoovesAreExact),
            Case("expanded-summoning.correction-final", ExpandedSummoningCorrectionTests.FinalCorrectionsAreImplemented),
            Case("expanded-summoning.correction-visual-ownership", ExpandedSummoningCorrectionTests.VisualVariantsOwnTheirResources),
            Case("expanded-summoning.variant-module-effects", SummonVisualVariantModuleTests.AllVariantsObeyActiveBeforeEffects),
            Case("expanded-summoning.player-path-review-scope", ExpandedSummoningPlayerPathReviewTests.DefaultIsExhaustiveAndRepresentativeCoversContracts),
            Case("expanded-summoning.variant-module-rim", SummonVisualVariantModuleTests.DisabledRimDoesNotResolveOrReturnCachedColour),
            Case("expanded-summoning.variant-module-restart", SummonVisualVariantModuleTests.DisableAndReenableUseRestartSnapshot),
            Case("expanded-summoning.correction-ledger-scenarios", ExpandedSummoningCorrectionTests.LedgerAndScenariosAreWired),
            Case("expanded-summoning.coverage-identities-untouched", ExpandedSummoningCoverageTests.ExistingIdentitiesAreUntouched),
            Case("expanded-summoning.scenario-timeout-wiring", ExpandedSummoningScenarioWiringTests.WorkingSaveScenariosAreAllowedTheirTimeouts),
            Case("expanded-summoning.scenario-pteranodon-wiring", ExpandedSummoningScenarioWiringTests.PteranodonCaptureRidesTheProvenScenario),
            Case("expanded-summoning.scenario-runner-chains", ExpandedSummoningScenarioWiringTests.WorkingSaveScenariosAreNamedInTheRunnerChains),
            Case("expanded-summoning.compatibility-scenarios-launchable", ExpandedSummoningCompatibilityMatrixTests.EveryDeclaredProfileScenarioIsLaunchable),
            Case("expanded-summoning.compatibility-both-surfaces", ExpandedSummoningCompatibilityMatrixTests.EveryProfileObservesBothSummoningSurfaces),
            Case("expanded-summoning.compatibility-working-save-scope", ExpandedSummoningCompatibilityMatrixTests.MechanicalScenarioRunsOnlyWhereSavesAreAllowed),
            Case("expanded-summoning.compatibility-unattended-only", ExpandedSummoningCompatibilityMatrixTests.AutomatedMatrixNeverSchedulesSupervisedScenarios),
            Case("summon-assets.skin-decoder-shipped-meshes", SummonAssetWorkTests.EveryShippedMeshDecodesToTheSameInfluences),
            Case("summon-assets.skin-decoder-partial-and-damaged", SummonAssetWorkTests.NoSlotCarriesOverAndDamageIsRefusedAlike),
            Case("summon-assets.texture-retirement-one-sweep", SummonAssetWorkTests.OneSweepAnswersForEveryWaitingTexture),
            Case("summon-assets.texture-retirement-failure", SummonAssetWorkTests.RetirementSurvivesFailureAndForeignDestruction),
            Case("summon-assets.rim-shares-history", SummonAssetWorkTests.RimSharesMatchTheCompleteHistory),
            Case("summon-assets.rim-shares-retention", SummonAssetWorkTests.RimSharesKeepNoEffectAlive),
            Case("summon-assets.rim-originals", SummonAssetWorkTests.PooledRimGetsItsOwnLookBack),
            Case("summon-assets.giant-texels", SummonAssetWorkTests.GiantTexelsAreTheSameColours),
            Case("pteranodon.mesh-data-well-formed", PteranodonMeshDataTests.ShippedMeshDataIsWellFormed),
            Case("expanded-summoning.overhaul-atlas-seams", PteranodonMeshDataTests.RevisedOutsiderAtlasFacesDoNotCrossTiles),
            Case("pteranodon.mesh-data-payload", PteranodonMeshDataTests.ShippedMeshDataPayloadIsConsistent),
            Case("pteranodon.albedo-manifest", PteranodonMeshDataTests.ShippedAlbedoMatchesItsManifest),
            Case("expanded-summoning.merge-idempotent", SummonPublicationPolicyTests.MergePreservesOrderAndIsIdempotent),
            Case("alternate-summoning.catalog-exact", AlternateSummoningTests.CatalogIsExactAndComplete),
            Case("alternate-summoning.preservationist-extract-tiers", AlternateSummoningTests.PreservationistKeepsTheExtractToTierMapping),
            Case("alternate-summoning.roster-parity-every-tier", AlternateSummoningTests.EveryCallerMatchesTheOrdinarySpellAtEveryTier),
            Case("alternate-summoning.new-placement-propagates", AlternateSummoningTests.NewPlacementReachesOnlyEligibleCallers),
            Case("alternate-summoning.withholding-keeps-identity", AlternateSummoningTests.WithholdingChangesExposureButNotIdentity),
            Case("alternate-summoning.fidelity-update-keeps-routes", AlternateSummoningTests.FidelityUpdateKeepsPublishedRoutes),
            Case("alternate-summoning.identities-deterministic", AlternateSummoningTests.IdentitiesAreDisjointDeterministicAndRegistered),
            Case("alternate-summoning.menu-composition", AlternateSummoningTests.MenuCompositionMatchesTheCanonicalContract),
            Case("alternate-summoning.direct-quantity-root", AlternateSummoningTests.DirectQuantityRootOffersOnlyItsQuantity),
            Case("alternate-summoning.lifecycle", AlternateSummoningTests.LifecycleWaitsBlocksAndStaysAbsent),
            Case("alternate-summoning.family-rollback", AlternateSummoningTests.FamilyRollbackRestoresAndRefusesForeignChanges),
            Case("alternate-summoning.contract-master-summoner", AlternateSummoningContractTests.MasterSummonerContractIsTheProvidersTransform),
            Case("alternate-summoning.verifier-rejects-changes", AlternateSummoningContractTests.VerifierRejectsEverySignificantChange),
            Case("alternate-summoning.contract-occultist", AlternateSummoningContractTests.OccultistContractTracksTierCostAndCapstone),
            Case("alternate-summoning.contract-natures-ally-and-extract", AlternateSummoningContractTests.NaturesAllyCopiesFollowTheirProviders),
            Case("alternate-summoning.contract-tactician", AlternateSummoningContractTests.TacticianNeedsTheCanonicalQuantity),
            Case("alternate-summoning.verifier-adapter-child", AlternateSummoningContractTests.AdapterChildAllowsOnlyTheDeliberateChanges),
            Case("alternate-summoning.player-paths-native-scope", AlternateSummoningContractTests.PlayerPathsUseTheSaveFreeNativeProfile),
            Case("alternate-summoning.composition-unchanged-passes", AlternateSummoningCompositionTests.UnchangedCompositionPasses),
            Case("alternate-summoning.natural-verdict-completion-passes", AlternateSummoningNaturalVerdictTests.OrdinaryCompletionPasses),
            Case("alternate-summoning.natural-verdict-unfinished-command", AlternateSummoningNaturalVerdictTests.UnfinishedCommandFails),
            Case("alternate-summoning.natural-verdict-uncleared-cooldown", AlternateSummoningNaturalVerdictTests.UnclearedCooldownFails),
            Case("alternate-summoning.natural-verdict-deadline", AlternateSummoningNaturalVerdictTests.DeadlineFails),
            Case("alternate-summoning.natural-verdict-group-bounds", AlternateSummoningNaturalVerdictTests.OutOfRangeGroupFails),
            Case("alternate-summoning.natural-verdict-assistance-and-accounting", AlternateSummoningNaturalVerdictTests.AssistanceAndAccountingFail),
            Case("alternate-summoning.natural-verdict-count-modifiers", AlternateSummoningNaturalVerdictTests.NativeCountModifiersAreExplicit),
            Case("alternate-summoning.composition-missing-template-removal", AlternateSummoningCompositionTests.MissingTemplateRemovalFails),
            Case("alternate-summoning.composition-template-removal-identity", AlternateSummoningCompositionTests.TemplateRemovalIdentityIsCompared),
            Case("alternate-summoning.composition-alignment-mode", AlternateSummoningCompositionTests.ChangedAlignmentModeFails),
            Case("alternate-summoning.composition-replaced-buffs", AlternateSummoningCompositionTests.ChangedReplacementBuffsFail),
            Case("alternate-summoning.composition-template-reference", AlternateSummoningCompositionTests.ChangedTemplateReferenceFails),
            Case("alternate-summoning.composition-placement", AlternateSummoningCompositionTests.MisplacedCompositionFails),
            Case("alternate-summoning.composition-canonical-consistent", AlternateSummoningCompositionTests.CanonicalMustBeConsistent),
            Case("expanded-summoning.merge-conflicts", SummonPublicationPolicyTests.MergeDeduplicatesExistingAndRejectsConflicts),
            Case("expanded-summoning.native-reconciliation", SummonPublicationPolicyTests.NativeDuplicateCatalogIsExact),
            Case("expanded-summoning.display-order-effects", SummonPublicationPolicyTests.SummonEffectsFollowThePublishedAbilities),
            Case("expanded-summoning.display-order", SummonPublicationPolicyTests.DisplayOrderIsQuantityThenCreatureName),
            Case("expanded-summoning.alphabetical-mephit-labels", SummonAlphabeticalMenuTests.FamilyFirstMephitsFollowTheirDisplayedNames),
            Case("alternate-summoning.alphabetical-every-family-tier", SummonAlphabeticalMenuTests.EveryAlternateMenuMatchesTheCanonicalOrder),
            Case("alternate-summoning.alphabetical-direct-quantity-roots", SummonAlphabeticalMenuTests.DirectQuantityRootsSortWithoutCombiningRoots),
            Case("expanded-summoning.alphabetical-druid-flattened", SummonAlphabeticalMenuTests.DruidFlattenedListFollowsParentQuantityGroups),
            Case("expanded-summoning.alphabetical-druid-canonical", SummonAlphabeticalMenuTests.DruidOrderMatchesCanonicalNaturesAllyRoster),
            Case("expanded-summoning.alphabetical-late-host-rows", SummonAlphabeticalMenuTests.LateHostRowsJoinTheOrderOnTheFinalPass),
            Case("expanded-summoning.alphabetical-late-sort-rollback", SummonAlphabeticalMenuTests.LateSortKeepsForeignRowsAndRollbackRefuses),
            Case("expanded-summoning.alphabetical-phase-capture-dispatch", SummonAlphabeticalMenuTests.AlphabeticalPhaseIsAdmittedToCaptureAndDispatched),
            Case("expanded-summoning.alphabetical-observer-selection-outcomes", SummonAlphabeticalMenuTests.ObserverSelectionNeverReportsAnUnperformedClick),
            Case("expanded-summoning.alphabetical-observer-late-row-visibility", SummonAlphabeticalMenuTests.ObserverLateRowFollowsItsVisibilityRequirement),
            Case("summon-menu-order.sm7-single-group-first", SummonMenuOrderAndSunderTests.SummonMonsterSevenStartsWithItsSingleGroup),
            Case("summon-menu-order.spider-46-placements", SummonMenuOrderAndSunderTests.SpiderPlacementsSortIntoTheirQuantityGroups),
            Case("summon-menu-order.spider-tier5-mixed", SummonMenuOrderAndSunderTests.TierFiveMixedSpiderMenuGroupsEachSpecies),
            Case("summon-menu-order.spider-conversions", SummonMenuOrderAndSunderTests.SpiderConversionsFollowTheParentGroups),
            Case("summon-menu-order.lillend-label", SummonMenuOrderAndSunderTests.LillendUsesItsFamilyFirstLabel),
            Case("summon-sunder.withdrawn-everywhere", SummonMenuOrderAndSunderTests.SunderIsWithdrawnFromEverySummonThatHadIt),
            Case("summon-sunder.fixer-names", SummonMenuOrderAndSunderTests.SunderFixersUseNewStableNames),
            Case("summon-sunder.legacy-cleanup-exact", SummonMenuOrderAndSunderTests.LegacySunderCleanupIsExactAndIdempotent),
            Case("summon-sunder.verdict-active-exact", SummonMenuOrderAndSunderTests.SunderVerdictActiveExactChainProvesCleanup),
            Case("summon-sunder.verdict-active-mismatch", SummonMenuOrderAndSunderTests.SunderVerdictActiveMismatchFails),
            Case("summon-sunder.verdict-inactive-provider", SummonMenuOrderAndSunderTests.SunderVerdictInactiveProviderIsQualified),
            Case("summon-sunder.verdict-missing-pre-state", SummonMenuOrderAndSunderTests.SunderVerdictMissingPreStateIsNotAProof),
            Case("summon-sunder.census-cleanup-alone-not-carrier", SummonMenuOrderAndSunderTests.SunderCensusCleanupReferencesAloneAreNotACarrier),
            Case("summon-sunder.census-real-fact-still-carrier", SummonMenuOrderAndSunderTests.SunderCensusRealFactStillMakesACarrier),
            Case("summon-sunder.census-real-ai-still-carrier", SummonMenuOrderAndSunderTests.SunderCensusRealAiActionStillMakesACarrier),
            Case("summon-sunder.census-exception-hides-nothing-else", SummonMenuOrderAndSunderTests.SunderCensusExceptionHidesNoOtherReference),
            Case("summon-sunder.bebelith-dismantle-withdrawn", SummonMenuOrderAndSunderTests.BebelithDismantleArmorIsWithdrawn),
            Case("summon-sunder.bebelith-dismantle-trigger-blocked", SummonMenuOrderAndSunderTests.BebelithDismantleTriggerBlockedEvenWithBuffReference),
            Case("summon-sunder.bebelith-legacy-penalty-inert", SummonMenuOrderAndSunderTests.BebelithLegacyDismantledArmorPenaltyIsInert),
            Case("summon-sunder.bebelith-penetrating-strike-retained", SummonMenuOrderAndSunderTests.BebelithPenetratingStrikeUnaffectedByWithdrawal),
            Case("summon-cleric-alignment.both-axes-and-deity", SummonClericAlignmentTests.BothAxesAndDeityRestrictionsApply),
            Case("summon-cleric-alignment.neutral-and-starred", SummonClericAlignmentTests.TrueNeutralAndStarredChoicesFollowTheCaster),
            Case("summon-cleric-alignment.table-exceptions", SummonClericAlignmentTests.TableExceptionsUseTheirPrintedSubtypes),
            Case("summon-cleric-alignment.every-choice-classified", SummonClericAlignmentTests.EveryCurrentChoiceIsClassifiedAcrossQuantities),
            Case("summon-cleric-alignment.membership", SummonClericAlignmentTests.ClericMembershipComesFromRealClassLevels),
            Case("summon-cleric-alignment.unknown-deity", SummonClericAlignmentTests.UnknownDeityIsNeverNeutral),
            Case("summon-cleric-alignment.shared-rows-and-order", SummonClericAlignmentTests.TwoCastersShareRowsAndOrderIsPreserved),
            Case("summon-cleric-alignment.reevaluated-after-change", SummonClericAlignmentTests.ChangesAfterAChoiceWasObtainedAreReevaluated),
            Case("summon-cleric-alignment.herald-route-exact", SummonClericAlignmentTests.HeraldRouteMatchesItsTierAndQuantityArrays),
            Case("summon-cleric-alignment.herald-projection", SummonClericAlignmentTests.HeraldProjectionKeepsTheChainWithoutDuplicates),
            Case("summon-cleric-alignment.native-branch-exact", SummonClericAlignmentTests.RetainedNativeRowsFollowTheirEffectiveBranch),
            Case("summon-cleric-alignment.druid-unchanged", SummonClericAlignmentTests.DruidRouteIsUnchanged),
            Case("summon-cleric-alignment.foreign-executing-branch", SummonClericAlignmentTests.ForeignRowIsJudgedByItsExecutingBranch),
            Case("summon-cleric-alignment.foreign-semantic-negatives", SummonClericAlignmentTests.ForeignRowsAreCoveredOnlyByWhatTheyAre),
            Case("summon-cleric-alignment.foreign-herald-projection", SummonClericAlignmentTests.HeraldProjectionAdmitsVerifiedForeignRowsAtTheirOwnTierAndQuantity),
            Case("summon-cleric-alignment.module-boundary", SummonClericAlignmentTests.ModuleBoundaryLeavesNativeAvailabilityUnchanged),
            Case("summon-spider-summoner.matrix", SummonClericAlignmentTests.SpiderSummonerMatrixMatchesTheTable),
            Case("summon-spider-summoner.input-and-repaired-shapes", SummonClericAlignmentTests.SpiderRowsAcceptOnlyTheKnownInputAndRepairedShapes),
            Case("summon-spider-summoner.family-route", SummonClericAlignmentTests.SpiderRowsAdmittedToTheirOwnFamilyRouteOnly),
            Case("summon-spider-summoner.contract-agreement", SummonClericAlignmentTests.SpiderContractsAgreeAcrossRepairClassificationAndConversion),
            Case("summon-spider-summoner.web-escape-scope", SummonClericAlignmentTests.SpiderWebEscapeAdjustsOnlyTheNativeCmbEscape),
            Case("summon-spider-summoner.escape-verdicts", SummonClericAlignmentTests.SpiderEscapeVerdictsNameEveryFailure),
            Case("summon-spider-summoner.poison-route-verdicts", SummonClericAlignmentTests.SpiderPoisonAndRouteVerdictsRequireIdentity),
            Case("summon-spider-summoner.persistence-stages-duration", SummonClericAlignmentTests.SpiderPersistenceStagesAndDurationVerdict),
            Case("summon-spider-summoner.benefit-scope", SummonClericAlignmentTests.SpiderBenefitIsExactInScopeAndNeverAccumulates),
            Case("summon-cleric-alignment.fixture-prerequisites", SummonClericAlignmentTests.FixturePrerequisitesRejectMissingClassOrBook),
            Case("summon-cleric-alignment.deity-derived-case", SummonClericAlignmentTests.ValidDeityDerivedCaseIsolatesTheDeity),
            Case("summon-cleric-alignment.herald-coverage-fails-uncovered", SummonClericAlignmentTests.HeraldCoverageFailsWhenAConversionIsUncovered),
            Case("summon-cleric-alignment.facts-once-per-pass", SummonClericAlignmentTests.OnePassReadsEachCasterOnce),
            Case("expanded-summoning.icon-catalog", SummonPublicationPolicyTests.IconCatalogCoversEveryCreature),
            Case("expanded-summoning.menu-layout-top", SummonVariantMenuLayoutTests.TopLeftLargeListIsBounded),
            Case("expanded-summoning.menu-layout-top-oversized", SummonVariantMenuLayoutTests.TopLeftOversizedListUsesFullSafeHeight),
            Case("expanded-summoning.menu-layout-bottom", SummonVariantMenuLayoutTests.BottomLeftClampsWithoutDirectionFlip),
            Case("expanded-summoning.menu-layout-middle", SummonVariantMenuLayoutTests.MiddlePlacementRemainsStable),
            Case("expanded-summoning.menu-layout-short", SummonVariantMenuLayoutTests.ShortContentRetainsNativeSize),
            Case("expanded-summoning.menu-layout-scroll", SummonVariantMenuLayoutTests.OversizedContentUsesScrollableViewport),
            Case("expanded-summoning.menu-layout-1600x900", SummonVariantMenuLayoutTests.ScreenshotEquivalentGeometryTopClamps),
            Case("expanded-summoning.menu-layout-rendered-translation", SummonVariantMenuLayoutTests.RenderedBoundsTranslationIgnoresPivotAndAnchors),
            Case("expanded-summoning.menu-layout-narrow", SummonVariantMenuLayoutTests.NarrowResolutionRespectsHorizontalBounds),
            Case("expanded-summoning.menu-layout-ultrawide", SummonVariantMenuLayoutTests.UltrawideUsesActualSafeRectangle),
            Case("expanded-summoning.menu-layout-scale", SummonVariantMenuLayoutTests.CanvasScaleIsCoordinateInvariant),
            Case("expanded-summoning.menu-layout-repeat", SummonVariantMenuLayoutTests.RepeatedDecisionIsIdempotent),
            Case("expanded-summoning.menu-layout-third-party", SummonVariantMenuLayoutTests.ThirdPartyHeightUsesRenderedContent),
            Case("expanded-summoning.menu-layout-native-short", SummonVariantMenuLayoutTests.ShortNativeListNeedsNoCorrection),
            Case("expanded-summoning.menu-layout-navigation", SummonVariantMenuLayoutTests.FirstMiddleAndLastOffsetsAreReachable),
            Case("expanded-summoning.menu-layout-native-adapter", SummonVariantMenuLayoutTests.ExactNativeViewAdapterIsNarrowAndReusable),
            Case("expanded-summoning.menu-layout-source-slot-refresh", SummonVariantMenuLayoutTests.SourceSlotCaptureDoesNotRetainStaleParents),
            Case("expanded-summoning.menu-layout-reusable-viewport", SummonVariantMenuLayoutTests.RepeatedOpenUsesOneReusableViewport),
            Case("expanded-summoning.menu-layout-guarded-observer", SummonVariantMenuLayoutTests.GuardedRenderedMenuObservationIsReadOnly),
            Case("development-firearm.canonical-break-wreck", FirearmConditionDevelopmentControlTests.CanonicalBreakThenWreckPreservesExactItem),
            Case("development-firearm.invalid-order", FirearmConditionDevelopmentControlTests.InvalidTransitionOrderRejectsWithoutMutation),
            Case("development-firearm.production-kinds", FirearmConditionDevelopmentControlTests.ProductionKindsShareTheCanonicalPolicy),
            Case("development-firearm.token-persistence", FirearmConditionDevelopmentControlTests.WreckedTokenSurvivesRepositoryReconstruction),
            Case("development-firearm.umm-exact-bridge", FirearmConditionDevelopmentControlTests.UmmBridgeIsSelectedExactAndFailClosed),
            Case("expanded-summoning.icon-manifest-files", ExpandedSummoningPresentationTests.OriginalIconManifestMatchesFiles),
            Case("expanded-summoning.icon-exclusive-source", ExpandedSummoningPresentationTests.OriginalIconSourceContractIsExclusive),
            Case("expanded-summoning.icon-cache-package", ExpandedSummoningPresentationTests.RuntimeIconCacheAndPackagePathsAreExact),
            Case("expanded-summoning.sna-naming-scale", ExpandedSummoningPresentationTests.SnaWrappersNamingAndScaleAreExact),
            Case("expanded-summoning.player-path-family-parents", ExpandedSummoningPresentationTests.PlayerPathHarnessUsesFamilyParentOffsets),
            Case("expanded-summoning.transaction-rollback", SummonPublicationPolicyTests.TransactionRollsBackExactReferences),
            Case("expanded-summoning.transaction-unsafe-rollback", SummonPublicationPolicyTests.TransactionRefusesUnsafeRollback),
            Case("expanded-summoning.sanitizer-forbidden", SummonUnitSanitizationPolicyTests.RemovesEveryForbiddenCampaignSurface),
            Case("expanded-summoning.sanitizer-replacements", SummonUnitSanitizationPolicyTests.RetainsCombatAndRequiresSafeReplacement),
            Case("expanded-summoning.sanitizer-malformed", SummonUnitSanitizationPolicyTests.RejectsMalformedInventories),
            Case("expanded-summoning.sanitizer-runtime-members", SummonUnitSanitizationPolicyTests.RuntimeMemberNamesFailClosedOnProhibitedPowers),
            Case("expanded-summoning.identities-exact", ExpandedSummoningIdentityCatalogTests.FoundationLedgerIsExactAndDeterministic),
            Case("expanded-summoning.natural-low-tier-profiles", ExpandedSummoningIdentityCatalogTests.LowTierNaturalProfilesAreExact),
            Case("expanded-summoning.natural-tier-three-four-profiles", ExpandedSummoningIdentityCatalogTests.TierThreeFourNaturalProfilesAreExact),
            Case("expanded-summoning.natural-tier-five-seven-profiles", ExpandedSummoningIdentityCatalogTests.TierFiveSevenNaturalProfilesAreExact),
            Case("expanded-summoning.identities-template-scope", ExpandedSummoningIdentityCatalogTests.TemplateExecutionsAreFamilyScoped),
            Case("expanded-summoning.template-hd-bands", ExpandedSummoningIdentityCatalogTests.TemplateHitDiceBandsAreExact),
            Case("expanded-summoning.template-smite", ExpandedSummoningIdentityCatalogTests.TemplateSmitePolicyIsBoundedAndOpposed),
            Case("expanded-summoning.runtime-alignment", ExpandedSummoningIdentityCatalogTests.RuntimeAlignmentPolicyIsFamilyScopedAndExact),
            Case("expanded-summoning.identities-logical-coverage", ExpandedSummoningIdentityCatalogTests.SymbolsEncodeEveryLogicalPlacement),
            Case("expanded-summoning.donors-exact", ExpandedSummoningIdentityCatalogTests.DonorsCoverEveryFrozenCreature),
            Case("expanded-summoning.special-profiles", ExpandedSummoningIdentityCatalogTests.NativeReuseAndLanternProfilesAreExact),
            Case("expanded-summoning.ability-builder", ExpandedSummoningIdentityCatalogTests.AbilityBuilderPreservesNativeGraphContracts),
            Case("expanded-summoning.runtime-publication", ExpandedSummoningIdentityCatalogTests.RuntimePublicationIsAdditiveAndTransactional),
            Case("expanded-summoning.unit-component-isolation", ExpandedSummoningIdentityCatalogTests.RuntimeUnitComponentsAreReferenceIsolated),
            Case("expanded-summoning.template-blueprints", ExpandedSummoningIdentityCatalogTests.TemplateBlueprintsUseNativeBoundedMechanics),
            Case("expanded-summoning.player-path-harness", ExpandedSummoningIdentityCatalogTests.PlayerPathHarnessUsesRealSpellbookParents),
            Case("expanded-summoning.same-turn-real-player-reproduction", ExpandedSummoningIdentityCatalogTests.SameTurnReproductionUsesTheRealAcceleratedPath),
            Case("summon-same-turn.outside-combat", SummonSameTurnActivationTests.OutsideCombatIsNative),
            Case("summon-same-turn.rtw-p", SummonSameTurnActivationTests.RealTimeWithPauseIsNative),
            Case("summon-same-turn.non-summon", SummonSameTurnActivationTests.NonSummonsAreNative),
            Case("summon-same-turn.outside-caster-turn", SummonSameTurnActivationTests.OutsideCasterTurnIsNative),
            Case("summon-same-turn.native-paths", SummonSameTurnActivationTests.NativeFullRoundAndImmediatePathsAreNative),
            Case("summon-same-turn.already-eligible", SummonSameTurnActivationTests.AlreadyEligibleSummonIsNotDuplicated),
            Case("summon-same-turn.correlated-acceleration", SummonSameTurnActivationTests.CorrelatedAcceleratedCommandOverridesStaleGetter),
            Case("summon-same-turn.correlated-idempotence", SummonSameTurnActivationTests.NormalizedAcceleratedCommandRemainsIdempotent),
            Case("summon-same-turn.repair", SummonSameTurnActivationTests.MissingOpportunityIsRepairedExactly),
            Case("summon-same-turn.already-acted", SummonSameTurnActivationTests.AlreadyActedSummonIsNotReactivated),
            Case("summon-same-turn.duplicate-callback", SummonSameTurnActivationTests.DuplicateCallbackIsANoOp),
            Case("summon-same-turn.multiple-units", SummonSameTurnActivationTests.EverySpawnedUnitIsIndependentlyEligible),
            Case("summon-same-turn.next-round", SummonSameTurnActivationTests.FollowingRoundHasNoStaleActivation),
            Case("summon-same-turn.fail-closed", SummonSameTurnActivationTests.AmbiguousStateFailsClosed),
            Case("summon-same-turn.enrollment-stages", SummonSameTurnActivationTests.DeferredEnrollmentStagesHoldCasterEnd),
            Case("summon-same-turn.enrollment-timeout", SummonSameTurnActivationTests.EnrollmentTimeoutFailsOpen),
            Case("summon-same-turn.partial-state", SummonSameTurnActivationTests.PartialNativeStateIsNormalizedOnlyAsNeeded),
            Case("summon-same-turn.runtime-boundary", SummonSameTurnActivationTests.RuntimeSourceUsesExactNativeBoundary),
            Case("crafting-compensation.fault-at-debit", FirearmCraftingCompensationTests.FaultAtDebitRestoresNothingItDidNotTake),
            Case("archetype-steady-aim.decision-uses-resolved-range-band", FirearmDecisionObservationTests.UsesResolvedRangeBand),
            Case("archetype-steady-aim.decision-requires-flight-and-frame-captures", FirearmDecisionObservationTests.RequiresFlightAndFrameCaptures),
            Case("crafting-compensation.fault-after-debit", FirearmCraftingCompensationTests.FaultAfterDebitRefundsExactlyTheDebit),
            Case("crafting-compensation.fault-after-partial-insertion", FirearmCraftingCompensationTests.FaultAfterPartialInsertionRemovesOnlyWhatCommitted),
            Case("crafting-compensation.repeat-safe-after-full-restore", FirearmCraftingCompensationTests.CompensationIsRepeatSafeAfterAFullRestore),
            Case("crafting-compensation.repeat-safety-needs-bookkeeping", FirearmCraftingCompensationTests.RepeatSafetyRequiresDeclaredBookkeeping),
            Case("crafting-compensation.interrupted-resumes-exactly", FirearmCraftingCompensationTests.AnInterruptedCompensationResumesExactly),
            Case("crafting-compensation.external-residual-survives-retry", FirearmCraftingCompensationTests.AnExternalResidualSurvivesTheRetry),
            Case("crafting-compensation.external-gold-reported", FirearmCraftingCompensationTests.AnExternalGoldChangeIsReportedNotAbsorbed),
            Case("crafting-compensation.external-item-reported", FirearmCraftingCompensationTests.AnExternalItemChangeIsReportedNotAbsorbed),
            Case("crafting-compensation.marker-not-stripped", FirearmCraftingCompensationTests.APreExistingMarkerIsNeverStripped),
            Case("crafting-compensation.invalid-inputs", FirearmCraftingCompensationTests.InvalidCompensationInputsFailClosed),
            Case("selection-boundary.foreign-survives-addition", SelectionBoundaryPreservationTests.ForeignEntriesSurviveAnAddition),
            Case("selection-boundary.no-contribution-untouched", SelectionBoundaryPreservationTests.ContributingNothingLeavesTheHostSequenceUntouched),
            Case("selection-boundary.foreign-relative-order", SelectionBoundaryPreservationTests.ForeignEntriesKeepTheirRelativeOrder),
            Case("selection-boundary.all-foreign-not-emptied", SelectionBoundaryPreservationTests.AnAllForeignSequenceIsNeverEmptied),
            Case("selection-boundary.composer-may-filter-ours", SelectionBoundaryPreservationTests.UnderstoodEntriesMayStillBeFilteredByTheComposer),
            Case("selection-boundary.null-and-empty", SelectionBoundaryPreservationTests.NullsAndEmptyInputsAreHandled),
            Case("feature-settings.defaults-and-legacy", FeatureModuleSettingsTests.DefaultsAndLegacyAreOn),
            Case("feature-settings.schemas-zero-through-ten", FeatureModuleSettingsTests.SchemasZeroThroughTenPreserveValuesAndElementalIntent),
            Case("urban-barbarian.rage-inventory-contract", UrbanBarbarianInventoryContractTests.GuardedInventoryIsReadOnlyAndComplete),
            Case("feature-settings.eight-thousand-one-hundred-ninety-two-combinations", FeatureModuleSettingsTests.EightThousandOneHundredNinetyTwoCombinationsRoundTrip),
            Case("feature-settings.malformed-recovery", FeatureModuleSettingsTests.MalformedRecoversAndQuarantines),
            Case("feature-settings.trailing-root-before-migration",
                () => FeatureModuleSettingsTests.AdditionalRootAfterCommentIsMalformed(11)),
            Case("feature-settings.trailing-root-current-schema",
                () => FeatureModuleSettingsTests.AdditionalRootAfterCommentIsMalformed(
                    FeatureModules.FeatureModuleSettingsStore.CurrentSchemaVersion)),
            Case("feature-settings.trailing-comments", FeatureModuleSettingsTests.TrailingCommentsAreAccepted),
            Case("feature-settings.future-schema-oversized-trailing-input",
                FeatureModuleSettingsTests.OversizedNumberWithTrailingInput),
            Case("feature-settings.future-schema-and-order", FeatureModuleSettingsTests.FutureSchemaIsRejectedAndSerializationIsOrdered),
            Case("feature-settings.failed-migration-write-preserves-values", FeatureModuleSettingsTests.FailedMigrationWritePreservesValidSettings),
            Case("feature-settings.successful-migration-write-persists", FeatureModuleSettingsTests.SuccessfulMigrationWriteStillPersists),
            Case("feature-settings.current-schema-no-migration-write", FeatureModuleSettingsTests.CurrentSchemaNeedsNoMigrationWrite),
            Case("feature-settings.show-original-summon-elemental", FeatureModuleSettingsTests.ShowOriginalSummonElementalDefaultsOffAndRoundTrips),
            Case("feature-settings.pending-and-saved", FeatureModuleSettingsTests.PendingAndSavedChoices),
            Case("feature-settings.spell-visibility", FeatureModuleSettingsTests.SpellVisibilityFollowsRegisteredReplacement),
            Case("feature-settings.active-snapshot", FeatureModuleSettingsTests.ActiveSnapshotIsImmutable),
            Case("teleportation.blueprint-identities", TeleportationBlueprintContractTests.StableIdentities),
            Case("teleportation.blueprint-local-isolation", TeleportationBlueprintContractTests.BlueprintPresentationAndModuleIsolation),
            Case("teleportation.publication-contract", TeleportationBlueprintContractTests.PublicationUsesExactListsAndDuplicateSafeMerge),
            Case("feature-settings.teleportation-migration", FeatureModuleSettingsTests.TeleportationMigrationAndIsolation),
            Case("feature-settings.value-semantics", FeatureModuleSettingsTests.ValueSemanticsIncludeAllModules),
            Case("feature-settings.brown-fur-status", FeatureModuleSettingsTests.BrownFurStatusDistinguishesIntentAndDependency),
            Case("feature-settings.matrix-counts", FeatureModuleSettingsTests.ThirteenModuleMatrixCountsAreExact),
            Case("feature-modules.publication-plans", FeatureModuleSettingsTests.PublicationPlansAreIndependent),
            Case("feature-modules.runtime-matrix", FeatureModuleSettingsTests.RuntimeMatrixUsesAuthoritativeTwelveModuleCatalog),
            Case("protection-alignment.policy-alignments", ProtectionFromAlignmentControlImmunityTests.MatchingAndMismatchedAlignmentsAreExact),
            Case("protection-alignment.terminal-and-succubus", ProtectionFromAlignmentControlImmunityTests.TerminalAndExpandedSuccubusRegistrationsBlock),
            Case("protection-alignment.sprint32-suggestion", ProtectionFromAlignmentControlImmunityTests.Sprint32SuggestionUsesLiveAlignmentAndExactTerminal),
            Case("protection-alignment.sprint32-owned-charm", ProtectionFromAlignmentControlImmunityTests.Sprint32OwnedCharmPreservesProtectionAndSleepExclusion),
            Case("protection-alignment.descriptor-regression", ProtectionFromAlignmentControlImmunityTests.BroadDescriptorsAndUnrelatedEffectsRemainAllowed),
            Case("protection-alignment.unknown-source", ProtectionFromAlignmentControlImmunityTests.UnknownSourcesFailOpenUnlessTrusted),
            Case("protection-alignment.catalog", ProtectionFromAlignmentControlImmunityTests.CatalogIsExplicitCompleteAndIdempotent),
            Case("protection-alignment.publication-idempotence", ProtectionFromAlignmentControlImmunityTests.ProtectionPublicationPolicyIsIdempotent),
            Case("protection-alignment.player-descriptions", ProtectionFromAlignmentControlImmunityTests.PlayerFacingDescriptionsAreAccurateAndScoped),
            Case("protection-alignment.description-publication", ProtectionFromAlignmentControlImmunityTests.DescriptionPublicationIsExactAndIdempotent),
            Case("protection-alignment.rule-apply-buff", ProtectionFromAlignmentControlImmunityTests.KingmakerEventAdapterUsesTheNativeTargetSideVeto),
            Case("protection-alignment.inventory-lifecycle", ProtectionFromAlignmentControlImmunityTests.ProtectionAndWrapperInventoryIsCompleteAndLifecycleScoped),
            Case("protection-alignment.optional-isolation", ProtectionFromAlignmentControlImmunityTests.OptionalCotwAndModuleIsolationContractsAreSafe),
            Case("black-tentacles.field-index.counter", SetSelectionTests.CounterFollowsEveryChange),
            Case("black-tentacles.field-index.known-empty", SetSelectionTests.KnownEmptyVisitsNothing),
            Case("black-tentacles.field-index.changes", SetSelectionTests.AChangeIsSeenAtOnce),
            Case("black-tentacles.field-index.worlds", SetSelectionTests.AnotherWorldIsNeverMistakenForThisOne),
            Case("black-tentacles.field-index.failure", SetSelectionTests.AFailedWalkLeavesNothingBehind),
            Case("black-tentacles.field-index.retention", SetSelectionTests.AnUnloadedWorldIsNotKeptAlive),
            Case("black-tentacles.movement-guard.failure-and-recursion", GuardedQuestionTests.AFailedOrRepeatedLookupStaysInside),
            Case("black-tentacles.movement-guard.empty", GuardedQuestionTests.AProvenEmptyAreaCostsNothingFurther),
            Case("black-tentacles.hand-use.in-place-edit", HeldHandsTests.AnEditInPlaceCountsAtOnce),
            Case("black-tentacles.hand-use.cheap", HeldHandsTests.OnlyAHeldUserIsLookedAt),
            Case("snap-shot.memory.area-released", RecentNotesTests.AnAreaIsReleasedWithoutAnotherQuestion),
            Case("snap-shot.memory.departure", RecentNotesTests.ADepartureFindsTheLastMoment),
            Case("strike-pose.course.time-ends-it", StrikeCourseTests.TimeAloneEndsAStrike),
            Case("strike-pose.course.attached", StrikeCourseTests.AnAttachedAttackerKeepsItsPose),
            Case("strike-pose.sting-verdict", StrikeCourseTests.TheFirstTwoStingsDecide),
            Case("strike-pose.sting-identity", StrikeCourseTests.AMeasurementBelongsToItsOwnSting),
            Case("strike-pose.sting-observer", StrikeCourseTests.OnlyStingsCountForTheWasp),
            Case("black-tentacles.mounted-members", BlackTentaclesTests.MountedReleaseMembers),
            Case("black-tentacles.motion", BlackTentaclesTests.LimbsStayPlantedMoveAndCloseAroundTheBody),
            Case("black-tentacles.arithmetic", BlackTentaclesTests.ArithmeticMatchesThePrintedSpell),
            Case("black-tentacles.escape-choice", BlackTentaclesTests.EscapeUsesTheMethodWithMoreWinningFaces),
            Case("black-tentacles.held-hands", BlackTentaclesTests.HeldCreaturesUseOneHandAtATime),
            Case("black-tentacles.attempts-without-actions", BlackTentaclesTests.OneAttemptPerRoundWithoutActions),
            Case("black-tentacles.dismissal-choice", BlackTentaclesTests.DismissalTakesThePointedField),
            Case("black-tentacles.setting", FeatureModuleSettingsTests.BlackTentaclesChoiceAppliesAfterRestart),
            Case("black-tentacles.shared-die", BlackTentaclesTests.OneDieServesEveryCreatureInTheRound),
            Case("black-tentacles.empty-cast", BlackTentaclesTests.EmptyCastKeepsItsDieForTheFirstEntrant),
            Case("black-tentacles.escaped-resident", BlackTentaclesTests.EscapedResidentWaitsForTheNextPulse),
            Case("black-tentacles.duration", BlackTentaclesTests.SevenRoundsHaveSevenOpportunitiesAndNoEighth),
            Case("black-tentacles.turn-anchor", BlackTentaclesTests.TurnOrderAnchorsRoundsToTheCastersTurn),
            Case("black-tentacles.overlap-order", BlackTentaclesTests.TheHighestLevelGovernsWhateverTheOrder),
            Case("black-tentacles.overlap-takeover", BlackTentaclesTests.TakingOverReplacesOrReleasesTheHold),
            Case("black-tentacles.overlap-expiry", BlackTentaclesTests.SurvivingFieldWaitsForItsOwnRoundAfterExpiry),
            Case("black-tentacles.immunity-death", BlackTentaclesTests.ImmunityRemovalAndDeathLeaveNothingBehind),
            Case("black-tentacles.pass.same-decisions", BlackTentaclesTests.ReusedListsDecideTheSame),
            Case("black-tentacles.pass.nested", BlackTentaclesTests.PassWithinAPassKeepsItsOwnLists),
            Case("black-tentacles.pass.nested-opportunities", BlackTentaclesTests.PassWithinAPassKeepsEveryOwnOpportunity),
            Case("black-tentacles.pass.nested-departure", BlackTentaclesTests.PassWithinAPassSeesWhoHasLeft),
            Case("black-tentacles.pass.nested-failure", BlackTentaclesTests.AFailedPassLeavesNothingBehind),
            Case("black-tentacles.pass.allocation", BlackTentaclesTests.ASteadyFieldAllocatesNothingPerPass),
            Case("black-tentacles.pass.own-frame-load", BlackTentaclesTests.OwnWorkDoesNotKeepFramesSlow),
            Case("black-tentacles.restore", BlackTentaclesTests.RestoredFieldNeitherReplaysNorRerolls),
            Case("turn-undead.source-catalog", TurnUndeadPolicyTests.SourceCatalogMatchesVerifiedNativeContracts),
            Case("turn-undead.lifecycle", TurnUndeadPolicyTests.LifecycleRegistersIndependentlyOfPublication),
            Case("turn-undead.cotw-seams", TurnUndeadPolicyTests.CotwSeamsSeparateShapeFromOptionalValues),
            Case("turn-undead.repeat-saves", TurnUndeadPolicyTests.RepeatSavesAreIntelligentOnly),
            Case("turn-undead.pool-labels", TurnUndeadPolicyTests.PoolLabelsNeverExposeResourceIdentifiers),
            Case("turn-undead.classification-inventory", TurnUndeadPolicyTests.ClassificationMatchesReviewedNativeInventory),
            Case("turn-undead.classification-counterexamples", TurnUndeadPolicyTests.IntelligenceNameAndBrainAreNotEvidence),
            Case("turn-undead.list-append", TurnUndeadPolicyTests.ForeignListAppendIsIdempotentAndPreserving),
            Case("turn-undead.settings-key", TurnUndeadPolicyTests.SettingsKeyDefaultsOnWithoutSchemaMigration),
            Case("turn-undead.observer-saves", TurnUndeadObserverRulesTests.InitialAndRepeatSavesFollowTheRoll),
            Case("turn-undead.observer-membership", TurnUndeadObserverRulesTests.MembershipIsExactPerIdentity),
            Case("turn-undead.observer-retained-recovery", TurnUndeadObserverRulesTests.RetainedEarlyRecoveryTraceIsRecovery),
            Case("turn-undead.classification-resolved", TurnUndeadObserverRulesTests.ResolvedIdentitiesClassifyAsTheirCreature),
            Case("turn-undead.observer-stop-check", TurnUndeadObserverRulesTests.RetainedStopCheckAndCounterexamples),
            Case("turn-undead.observer-controlled-fault", TurnUndeadObserverRulesTests.RetainedControlledFaultsAndCounterexamples),
            Case("turn-undead.observer-mixed-failures-outer-slot", TurnUndeadObserverRulesTests.MixedFailuresReachTheOuterSlot),
            Case("turn-undead.observer-driver-exact-consumption", TurnUndeadObserverRulesTests.DriverConsumptionIsExactThroughTheOuterSlot),
            Case("turn-undead.observer-final-release-postcondition", TurnUndeadObserverRulesTests.FinalReleaseChecksEveryItem),
            Case("turn-undead.observer-recovery-before-consumption", TurnUndeadObserverRulesTests.DriversConsumeOnlyAfterVerifiedRecovery),
            Case("turn-undead.observer-reported-survivor-blocks-consumption", TurnUndeadObserverRulesTests.ReportedSurvivorBlocksConsumption),
            Case("turn-undead.observer-unit-removal-per-unit", TurnUndeadObserverRulesTests.UnitRemovalIsGuardedPerUnit),
            Case("turn-undead.observer-open-subscription-blocks-consumption", TurnUndeadObserverRulesTests.OpenSubscriptionBlocksConsumption),
            Case("turn-undead.observer-multiple-controlled-faults", TurnUndeadObserverRulesTests.MultipleControlledFaultsAreJudgedTogether),
            Case("turn-undead.observer-registration-localization-collisions", TurnUndeadObserverRulesTests.RegistrationLocalizationCollisionsAreRecoveryFailures),
            Case("turn-undead.observer-retained-paladin-collision", TurnUndeadObserverRulesTests.RetainedPaladinCollisionKeepsIndependentTestFailures),
            Case("turn-undead.observer-retained-late-baseline", TurnUndeadObserverRulesTests.RetainedLateBaselineKeepsCalculatorAssertion),
            Case("bodyguard-blueprints.identities", BodyguardBlueprintContractTests.ManifestIdentitiesAreExact),
            Case("bodyguard-blueprints.native-and-feats", BodyguardBlueprintContractTests.NativeAndFeatContractsAreExact),
            Case("bodyguard-blueprints.modes", BodyguardBlueprintContractTests.ModeContractsArePersistentAndIndependent),
            Case("bodyguard-publication.atomic-order", BodyguardBlueprintContractTests.PublicationIsAtomicAndDeterministic),
            Case("bodyguard-publication.partial-failure", BodyguardBlueprintContractTests.PartialFailureRestoresEverySurface),
            Case("bodyguard-publication.guid-conflict", BodyguardBlueprintContractTests.GuidConflictFailsBeforeMutation),
            Case("bodyguard-publication.runtime-adapter", BodyguardBlueprintContractTests.RuntimeAdapterTargetsExactSelections),
            Case("bodyguard-policy.eligibility", BodyguardPolicyTests.EligibilityRequiresEveryGate),
            Case("bodyguard-policy.adjacency", BodyguardPolicyTests.AdjacencyBoundariesAreEdgeAware),
            Case("bodyguard-policy.early-refusals", BodyguardPolicyTests.EarlyRefusalsAgreeWithTheRule),
            Case("bodyguard-policy.threat-and-aoo", BodyguardPolicyTests.ThreatAndNativeAooRemainAuthoritative),
            Case("bodyguard-policy.aid-roll", BodyguardPolicyTests.AidAnotherNaturalAndTotalRulesAreExact),
            Case("bodyguard-policy.resource-order", BodyguardPolicyTests.ResourceSpendPrecedesAndControlsAidRoll),
            Case("bodyguard-policy.aid-stacking", BodyguardPolicyTests.AidStackingAndOneAttemptAreExact),
            Case("bodyguard-policy.ac-attribution", BodyguardPolicyTests.ArmorClassAttributionIsTruthfulAndScoped),
            Case("bodyguard-policy.attack-selection", BodyguardPolicyTests.AttackSelectionIsPreRollAndStable),
            Case("bodyguard-policy.frame-deduplication", BodyguardPolicyTests.AttackFramePreauthorizesAndDeduplicates),
            Case("bodyguard-policy.frame-nesting", BodyguardPolicyTests.AttackFramesRemainNestedAndFaultSafe),
            Case("bodyguard-policy.interception-gates", BodyguardPolicyTests.InterceptorEligibilityGatesAreExact),
            Case("bodyguard-policy.interception-gate-diagnostics", BodyguardPolicyTests.InterceptorGateDiagnosticsAreExact),
            Case("bodyguard-policy.interception-order", BodyguardPolicyTests.InterceptorOrderingIsStable),
            Case("immediate-economy.turn-aware", ImmediateActionEconomyPolicyTests.TurnBasedAvailabilityIsTurnAware),
            Case("immediate-economy.next-turn-debt", ImmediateActionEconomyPolicyTests.OffTurnDebtFollowsTheNextActualTurn),
            Case("immediate-economy.rejection-gates", ImmediateActionEconomyPolicyTests.DebtFlatFootedAndIncapacitationFailExactly),
            Case("immediate-economy.rtwp", ImmediateActionEconomyPolicyTests.RealTimeUsesTheNativeSixSecondBudget),
            Case("immediate-economy.completed-turn-swift", ImmediateActionEconomyPolicyTests.CompletedTurnSwiftDoesNotBlockLaterImmediate),
            Case("bodyguard-runtime.native-actions", BodyguardRuntimeContractTests.NativeActionEconomyIsAuthoritative),
            Case("bodyguard-runtime.threat-and-aid", BodyguardRuntimeContractTests.ThreatAndAidUseNativeRulePaths),
            Case("bodyguard-runtime.timing-and-ac", BodyguardRuntimeContractTests.AttackTimingAndAcScopeAreExact),
            Case("bodyguard-runtime.ac-breakdown", BodyguardRuntimeContractTests.ArmorClassBreakdownUsesNativeBodyguardSources, requiresNativeIl: true),
            Case("bodyguard-runtime.delivery-seams", BodyguardRuntimeContractTests.DeliverySeamsRedirectCompleteRecipients),
            Case("bodyguard-runtime.harmony12-cleanup", BodyguardRuntimeContractTests.HarmonyTwelveCleanupContractsAreExplicit),
            Case("bodyguard-runtime.immediate-action-assembly", BodyguardRuntimeContractTests.ImmediateActionAssemblyContractIsExact, requiresNativeIl: true),
            Case("bodyguard-runtime.guarded-scenarios", BodyguardRuntimeContractTests.GuardedRuntimeScenariosCoverTheSubsystem),
            Case("bodyguard-runtime.associated-riders", BodyguardRuntimeContractTests.AssociatedRidersUseTheFinalRecipient),
            Case("bodyguard-runtime.investigation", BodyguardRuntimeContractTests.InvestigationRecordsExactInstalledContracts),
            Case("aid-another.grant-matrix", AidAnotherCompatibilityTests.GrantMatrixIsExact),
            Case("aid-another.grant-validation", AidAnotherCompatibilityTests.GrantValidationFailsClosed),
            Case("aid-another.publication-idempotent", AidAnotherCompatibilityTests.PublicationIsIdempotentAndExact),
            Case("aid-another.foreign-trait-array-contract", AidAnotherCompatibilityTests.ForeignTraitCatalogPreservesEmptyFeatures),
            Case("aid-another.publication-rollback", AidAnotherCompatibilityTests.PublicationFailureRestoresEveryArray),
            Case("aid-another.helpful-blueprint", AidAnotherCompatibilityTests.HelpfulBlueprintAndIdentityAreExact),
            Case("aid-another.cotw-contract", AidAnotherCompatibilityTests.CotwStructuralContractIsExact),
            Case("aid-another.favored-contract", AidAnotherCompatibilityTests.FavoredClassSourceContractIsFailClosed),
            Case("aid-another.favored-contract-ignores-display-text", AidAnotherCompatibilityTests.FavoredClassContractIgnoresDisplayText),
            Case("aid-another.host-fingerprint-on-demand", AidAnotherCompatibilityTests.HostFingerprintReadsTheFileOnlyWhenAsked),
            Case("aid-another.optional-lifecycle", AidAnotherCompatibilityTests.LifecycleAndStatusRemainOptional),
            Case("aid-another.guarded-runtime", AidAnotherCompatibilityTests.GuardedRuntimeContractIsExact),
            Case("urban-barbarian.allocations", UrbanBarbarianPolicyTests.AllocationSetsAreCompleteAndExact),
            Case("urban-barbarian.allocation-identities", UrbanBarbarianPolicyTests.AllocationPresentationAndIdentitiesAreDeterministic),
            Case("urban-barbarian.allocation-icons", UrbanBarbarianPolicyTests.AllocationIconVocabularyIsExactAndLegible),
            Case("urban-barbarian.tier-selection", UrbanBarbarianPolicyTests.TierSelectionDefaultsVisibilityAndGuardsAreExact),
            Case("urban-barbarian.selection-persistence", UrbanBarbarianPolicyTests.TierSelectionPersistenceAndLevelTransitionAreExact),
            Case("urban-barbarian.persistence-released-states", ControlledRagePersistenceTests.EveryReleasedStateRestoresExactlyAsTheStrictParser),
            Case("urban-barbarian.persistence-total-reader", ControlledRagePersistenceTests.RestoreIsTotalAndAgreesWithTheStrictParser),
            Case("urban-barbarian.persistence-malformed-siblings", ControlledRagePersistenceTests.MalformedDuplicateAndUnknownInputKeepOnlyUnambiguousTiers),
            Case("urban-barbarian.persistence-retained-lifecycle", ControlledRagePersistenceTests.RetainedInputSurvivesOperationsAndResaves),
            Case("urban-barbarian.persistence-null-state-beside-history", ControlledRagePersistenceTests.NullStateBesideRetainedHistoryIsNeverANewAllocation),
            Case("urban-barbarian.crowd-control", UrbanBarbarianPolicyTests.CrowdControlThresholdFilteringAndAdjacencyAreExact),
            Case("urban-barbarian.cotw-compatibility", UrbanBarbarianPolicyTests.CotwCompatibilityNeverDisablesCore),
            Case("urban-barbarian.identities", UrbanBarbarianPolicyTests.IdentityManifestIsExactAndCollisionFree),
            Case("urban-barbarian.blueprint-source", UrbanBarbarianPolicyTests.BlueprintAndRageSourceContractsAreNarrow),
            Case("eastern-weapons.locked-category-profiles", EasternWeaponFoundationTests.LockedCategoryProfilesAreExact),
            Case("eastern-weapons.generic-catalog", EasternWeaponFoundationTests.GenericCatalogIsExact),
            Case("eastern-weapons.katana-stance-follows-grip", EasternWeaponFoundationTests.KatanaStanceFollowsItsGrip),
            Case("weapon-focus-plus.exact-categories", WeaponFocusPlusCompatibilityTests.EntriesNameTheExactCategories),
            Case("weapon-focus-plus.adds-and-removes", WeaponFocusPlusCompatibilityTests.AdditionsAreReversible),
            Case("weapon-focus-plus.one-feat-counts-once", WeaponFocusPlusCompatibilityTests.OneFeatCountsOnce),
            Case("weapon-focus-plus.keeps-player-groups", WeaponFocusPlusCompatibilityTests.PlayerGroupsWin),
            Case("weapon-focus-plus.memory-only", WeaponFocusPlusCompatibilityTests.OnlyTheLoadedMapChanges),
            Case("eastern-weapons.category-collision", EasternWeaponFoundationTests.RegistryFailsClosedOnCollisions),
            Case("eastern-weapons.generic-blueprint-source", EasternWeaponFoundationTests.GenericBlueprintSourceContractsAreExact),
            Case("eastern-weapons.proficiency-selectors-groups", EasternWeaponFoundationTests.ProficiencySelectorAndGroupContractsAreExact),
            Case("eastern-weapons.named-native-catalog", EasternWeaponFoundationTests.NamedNativeCatalogIsExact),
            Case("eastern-weapons.named-bespoke-effects", EasternWeaponFoundationTests.NamedBespokeEffectContractsAreExact),
            Case("eastern-weapons.campaign-publication", EasternWeaponFoundationTests.CampaignPublicationIsExactAndTransactional),
            Case("eastern-weapons.border-sentinel-placement", EasternWeaponFoundationTests.BorderSentinelPlacementIsLaterAndSingular),
            Case("eastern-weapons.development-controls", EasternWeaponFoundationTests.DevelopmentControlsAreExactAndInventoryOnly),
            Case("eastern-weapons.working-save-persistence", EasternWeaponFoundationTests.WorkingSavePersistenceContractsAreExact),
            Case("eastern-weapons.original-asset-pipeline", EasternWeaponFoundationTests.OriginalAssetPipelineIsExactAndFailSafe),
            Case("eastern-weapons.combat-scenario-contract", EasternWeaponFoundationTests.CombatScenarioUsesLiveRulesAndCleansUp),
            Case("eastern-weapons.arms-armor-grip-bridge", EasternWeaponFoundationTests.ArmsArmorGripBridgeIsExactAndOptional),
            Case("eastern-weapons.arms-armor-single-penalty", EasternWeaponFoundationTests.ArmsArmorPenaltyIsNeverDoubled),
            Case("eastern-weapons.cotw-focused-weapon", EasternWeaponFoundationTests.CallOfTheWildFocusedWeaponIsExactAndOptional),
            Case("eastern-favored.nodachi-late-policy", EasternFavoredCompatibilityTests.NodachiValueAndLateMartialPolicyAreExact),
            Case("eastern-favored.martial-fact-shapes", EasternFavoredCompatibilityTests.LateMartialPolicyPreservesNativeFactShapes),
            Case("eastern-favored.load-dictionary-boundary", EasternFavoredCompatibilityTests.LoadDictionaryBoundaryIsLateAndTransactional),
            Case("eastern-favored.rollback-and-retry", EasternFavoredCompatibilityTests.LateCoordinatorRollbackAndRetryAreExact),
            Case("eastern-favored.foreign-contracts", EasternFavoredCompatibilityTests.FavoredAndTweakContractsAreExact),
            Case("eastern-favored.heirloom-blueprints", EasternFavoredCompatibilityTests.HeirloomNodachiIdentityAndMechanicsAreExact),
            Case("eastern-favored.heirloom-katana-and-spear", EasternFavoredCompatibilityTests.HeirloomKatanaAndSpearContractsAreExact),
            Case("eastern-favored.heirloom-publication", EasternFavoredCompatibilityTests.HeirloomForeignPublicationIsAtomic),
            Case("eastern-favored.heirloom-partial-rollback", EasternFavoredCompatibilityTests.HeirloomPartialFailureRestoresEveryArray),
            Case("eastern-favored.runtime-profiles", EasternFavoredCompatibilityTests.RuntimeProfilesAndSettingsRestorationAreExact),
            Case("eastern-favored.module-gates", EasternFavoredCompatibilityTests.ModuleAndTraitDisabledGatesRemainIndependent),
            Case("shield-other.damage-split", ShieldOtherPolicyTests.DamageSplitBoundariesAndConservation),
            Case("shield-other.damage-guards", ShieldOtherPolicyTests.DamageSplitGuards),
            Case("shield-other.link-validity", ShieldOtherPolicyTests.LinkValidityMatrix),
            Case("shield-other.close-range", ShieldOtherPolicyTests.CloseRangeScaling),
            Case("shield-other.blueprint-contract", ShieldOtherPolicyTests.BlueprintIdentityAndContractSource),
            Case("shield-other.spell-list-policy", ShieldOtherPolicyTests.SpellListMergeAndRollbackPolicy),
            Case("shield-other.base-publication", ShieldOtherPolicyTests.BasePublicationSourceContract),
            Case("shield-other.optional-publication", ShieldOtherPolicyTests.OptionalPublicationSourceContract),
            Case("shield-other.link-component", ShieldOtherPolicyTests.LinkComponentSourceContract),
            Case("shield-other.damage-runtime", ShieldOtherPolicyTests.DamageRuntimeSourceContract),
            Case("shield-other.runtime-module-request", ShieldOtherPolicyTests.RuntimeModuleRequestSourceContract),
            Case("acadamae.eligibility-matrix", AcadamaeCordPolicyTests.AcadamaeEligibilityMatrix),
            Case("acadamae.multi-round-and-dc", AcadamaeCordPolicyTests.AcadamaeMultiRoundAndDc),
            Case("acadamae.prerequisite-matrix", AcadamaeCordPolicyTests.AcadamaePrerequisiteMatrix),
            Case("acadamae.prerequisite-presentation", AcadamaeCordPolicyTests.AcadamaePrerequisitePresentation),
            Case("acadamae.native-identity-contracts", AcadamaeCordPolicyTests.AcadamaeNativeIdentityContracts),
            Case("acadamae.invocation-correlation", AcadamaeCordPolicyTests.AcadamaeInvocationCorrelation),
            Case("acadamae.mode-fatigue-source-contracts", AcadamaeCordPolicyTests.AcadamaeModeAndFatigueSourceContracts),
            Case("acadamae.mode-identity-contracts", AcadamaeCordPolicyTests.AcadamaeModeIdentityContracts),
            Case("acadamae.conversion-chain-order", AcadamaeConversionChainTests.ChainsAreCollectedInOrderOnce),
            Case("acadamae.conversion-chain-cycle-and-length", AcadamaeConversionChainTests.CyclesAndLongChainsEnd),
            Case("acadamae.incomplete-chain-asks-nothing", AcadamaeInvocationResolverTests.AnIncompleteChainAsksNothingAndBindsNothing),
            Case("acadamae.complete-chain-binds-its-slot", AcadamaeInvocationResolverTests.ACompleteChainBindsTheSlotThatPays),
            Case("acadamae.slot-chain", AcadamaeInvocationResolverTests.ASlotWhoseSpellHasNoKnownEndPaysForNothing),
            Case("acadamae.trace-claimed-before-text", AcadamaeConversionChainTests.ExplanationsAreClaimedBeforeTheyAreWritten),
            Case("mission.acadamae-effective-mode-matrix", MissionRegressionTests.AcadamaeEffectiveModeMatrix),
            Case("mission.acadamae-tracker-clears-stale-command", MissionRegressionTests.AcadamaeTrackerClearsStaleActiveCommand),
            Case("cord.project-icon-contract", AcadamaeCordPolicyTests.CordProjectIconContract),
            Case("cord.campaign-acquisition", AcadamaeCordPolicyTests.CordCampaignAcquisitionContract),
            Case("presentation.review-requirements", PlayerTextReviewTests.Requirements),
            Case("presentation.review-borrowed-cards", PlayerTextReviewTests.BorrowedCards),
            Case("presentation.review-cartridge-cards", PlayerTextReviewTests.CartridgeCards),
            Case("presentation.review-aid-and-cooldown", PlayerTextReviewTests.AidAndCooldown),
            Case("presentation.review-repair-and-training", PlayerTextReviewTests.RepairAndTraining),
            Case("presentation.review-scrolls", PlayerTextReviewTests.Scrolls),
            Case("presentation.review-circles", PlayerTextReviewTests.Circles),
            Case("presentation.review-interceptions", PlayerTextReviewTests.Interceptions),
            Case("presentation.player-text-policy", PlayerFacingPresentationAndDiscoverabilityTests.PlayerFacingTextPolicyRejectsLeaks),
            Case("armed-presentation.unassigned-text-never-accepted", ArmedPresentationRepairTests.UnassignedTextIsNeverAccepted),
            Case("armed-presentation.stored-text-must-resolve", ArmedPresentationRepairTests.StoredTextMustResolve),
            Case("armed-presentation.assigned-text-every-resolution-mode", ArmedPresentationRepairTests.AssignedTextPassesInEveryResolutionMode),
            Case("armed-presentation.rollback-exact-original", ArmedPresentationRepairTests.RollbackRestoresTheExactCapturedOriginal),
            Case("armed-presentation.rollback-foreign-and-continue", ArmedPresentationRepairTests.RollbackKeepsForeignChangesAndContinues),
            Case("armed-presentation.rollback-verified-repeatable", ArmedPresentationRepairTests.RollbackVerifiesAndIsRepeatable),
            Case("armed-presentation.rollback-part-way-write", ArmedPresentationRepairTests.RollbackCoversAWriteThatFailedPartWay),
            Case("armed-presentation.content-status", ArmedPresentationRepairTests.ContentStatusSeparatesLoaderActivityFromContent),
            Case("grit-ui-recipients.session-expects-audited-identities", GritUiRecipientContractTests.SessionExpectsExactlyTheAuditedIdentities),
            Case("grit-ui-recipients.membership-not-from-displayed-text", GritUiRecipientContractTests.MembershipDoesNotComeFromDisplayedText),
            Case("loader.production-dll-references-pinned-loader", LoaderReferenceContractTests.ProductionDllReferencesExactlyThePinnedLoader),
            Case("loader-compat-probe.timed-out-probe-cannot-supply-next-result", LoaderCompatProbeLifecycleTests.TimedOutProbeCannotSupplyTheNextProbesResult),
            Case("loader-compat-probe.script-gives-everything-back-on-every-way-out", LoaderCompatProbeLifecycleTests.AScriptGivesEverythingBackOnEveryWayOut),
            Case("loader-compat-probe.creatures-wake-when-quieting-fails-halfway", LoaderCompatProbeLifecycleTests.CreaturesWakeAgainWhenQuietingFailsHalfway),
            Case("loader-compat-probe.test-units-removed-on-every-way-out", LoaderCompatProbeLifecycleTests.TestUnitsAreRemovedOnEveryWayOut),
            Case("loader-compat-probe.action-debit-watch", LoaderCompatProbeLifecycleTests.ADebitIsSeenEvenWhenItIsGoneAtTheEnd),
            Case("loader-compat-probe.throwing-probe-ended-and-released", LoaderCompatProbeLifecycleTests.ProbeThatThrowsIsEndedAndReleased),
            Case("loader-compat-probe.owned-resources-release-through-the-report", LoaderCompatProbeLifecycleTests.OwnedResourcesReleaseThroughTheReport),
            Case("loader-compat-probe.one-failing-cleanup-does-not-stop-others", LoaderCompatProbeLifecycleTests.OneFailingCleanupDoesNotStopTheOthers),
            Case("tabletop-s6-measures.nearest-rank-summary", TabletopS6MeasuresTests.SummaryUsesNearestRankPercentiles),
            Case("tabletop-s6-measures.expiry-window", TabletopS6MeasuresTests.ExpiryVerdictBoundsTheNativeWindow),
            Case("tabletop-s6-measures.progress-and-owned-kinds", TabletopS6MeasuresTests.ProgressAndOwnedKindsAreExact),
            Case("tabletop-s6-measures.lifetime-continuity-and-names", TabletopS6MeasuresTests.LifetimeContinuityAndNamesAreExact),
            Case("tabletop-s6-measures.workload-requires-every-live-summon", TabletopS6MeasuresTests.WorkloadRequiresEveryLiveSummon),
            Case("loader-compat-probe.cleanup-failure-cannot-pass", LoaderCompatProbeLifecycleTests.CleanupFailureCannotPass),
            Case("loader-compat-probe.suggestion-exact-fx-attribution", LoaderCompatProbeLifecycleTests.SuggestionFxRequiresTheExactRecipientAndPrefab),
            Case("loader-compat-probe.next-probe-only-after-isolation-restored", LoaderCompatProbeLifecycleTests.NextProbeStartsOnlyAfterIsolationIsRestored),
            Case("archetype-steady-aim.observer-exact-weapon-and-state", SteadyAimRouteObservationTests.RejectsSubstitutionAndLateRemoval),
            Case("archetype-steady-aim.observer-requires-completion-before-cleanup", SteadyAimRouteObservationTests.RequiresFinishedCommandAndItsPreCleanupSnapshot),
            Case("archetype-steady-aim.observer-requires-the-recorded-edge-boundary", SteadyAimRouteObservationTests.RejectsAnEdgeOutsideTheComparison),
            Case("dodge-scenario.accepted-activation", GunslingerDodgeScenarioVerdictTests.AcceptedActivation),
            Case("dodge-scenario.accepted-activation-effects", GunslingerDodgeScenarioVerdictTests.AcceptedActivationEffects),
            Case("dodge-scenario.refused-attempt", GunslingerDodgeScenarioVerdictTests.RefusedAttemptChargesAndGrantsNothing),
            Case("dodge-scenario.incoming-attack", GunslingerDodgeScenarioVerdictTests.IncomingAttackReadsTheBonus),
            Case("dodge-scenario.unused-expiry", GunslingerDodgeScenarioVerdictTests.UnusedExpiry),
            Case("dodge-scenario.recast-prerequisites", GunslingerDodgeScenarioVerdictTests.RecastNeedsItsPrerequisites),
            Case("dodge-scenario.recast-timely-overlap-passes", GunslingerDodgeScenarioVerdictTests.RecastTimelyOverlapPasses),
            Case("dodge-scenario.recast-after-old-deadline-fails", GunslingerDodgeScenarioVerdictTests.RecastAfterTheOldDeadlineFails),
            Case("dodge-scenario.recast-deadline-wait-must-reach-deadline", GunslingerDodgeScenarioVerdictTests.RecastDeadlineWaitMustReachItsDeadline),
            Case("dodge-scenario.waits-record-why-they-ended", GunslingerDodgeScenarioVerdictTests.WaitsRecordWhyTheyEnded),
            Case("dodge-scenario.outer-abort-keeps-evidence", GunslingerDodgeScenarioVerdictTests.OuterAbortKeepsScenarioAndCleanupEvidence),
            Case("dodge-scenario.cleanup-failure-beside-abort-reason", GunslingerDodgeScenarioVerdictTests.CleanupFailureAppearsBesideTheAbortReason),
            Case("dodge-scenario.normal-completion-does-not-duplicate", GunslingerDodgeScenarioVerdictTests.NormalCompletionDoesNotDuplicate),
            Case("dodge-scenario.admission-requires-automatic-exit", GunslingerDodgeScenarioVerdictTests.AdmissionRequiresAutomaticExit),
            Case("presentation-audit.rosters-are-the-declared-identities", PresentationAuditTests.RostersAreTheDeclaredIdentities),
            Case("presentation-audit.firearm-visuals-valid-roster-passes", PresentationAuditTests.FirearmVisualsValidRosterPasses),
            Case("presentation-audit.firearm-visuals-count-mismatch-and-bad-binding-both-reported", PresentationAuditTests.FirearmVisualsCountMismatchAndBadBindingBothReported),
            Case("presentation-audit.firearm-visuals-inspection-continues-after-a-bad-binding", PresentationAuditTests.FirearmVisualsInspectionContinuesAfterABadBinding),
            Case("presentation-audit.firearm-visuals-missing-unexpected-and-replacement", PresentationAuditTests.FirearmVisualsMissingUnexpectedAndReplacement),
            Case("presentation-audit.firearm-visuals-unreadable-and-unmapped-inputs", PresentationAuditTests.FirearmVisualsUnreadableAndUnmappedInputsAreReported),
            Case("presentation-audit.item-presentation-valid-roster-passes", PresentationAuditTests.ItemPresentationValidRosterPasses),
            Case("presentation-audit.item-presentation-count-mismatch-does-not-hide-policy-or-membership", PresentationAuditTests.ItemPresentationCountMismatchDoesNotHidePolicyOrMembership),
            Case("presentation-audit.item-presentation-text-failures-stay-visible", PresentationAuditTests.ItemPresentationTextFailuresStayVisibleWhenCensusFails),
            Case("presentation-audit.item-presentation-replacement-duplicates-and-unresolved", PresentationAuditTests.ItemPresentationReplacementDuplicatesAndUnresolved),
            Case("presentation-collection.firearm-entries-healthy-catalog-collects-everything", PresentationCollectionTests.FirearmEntriesHealthyCatalogCollectsEverything),
            Case("presentation-collection.firearm-entries-malformed-entry-does-not-hide-later-binding", PresentationCollectionTests.FirearmEntriesMalformedEntryDoesNotHideLaterBinding),
            Case("presentation-collection.firearm-entries-partial-metadata-and-item-faults", PresentationCollectionTests.FirearmEntriesPartialMetadataAndItemFaults),
            Case("presentation-collection.firearm-entries-source-faults-are-not-entry-faults", PresentationCollectionTests.FirearmEntriesSourceFaultsAreNotEntryFaults),
            Case("presentation-collection.item-sources-healthy-catalogs-collect-everything", PresentationCollectionTests.ItemSourcesHealthyCatalogsCollectEverything),
            Case("presentation-collection.item-sources-keep-entries-around-a-malformed-entry", PresentationCollectionTests.ItemSourcesKeepEntriesAroundAMalformedEntry),
            Case("presentation-collection.item-sources-enumeration-stop-and-unreadable-identity", PresentationCollectionTests.ItemSourcesEnumerationStopAndUnreadableIdentity),
            Case("named-pistol-muzzle.declared-source-markers-are-the-generators-markers", AuthoredMarkerRigContractTests.DeclaredSourceMarkersAreTheGeneratorsMarkers),
            Case("named-pistol-muzzle.valid-rig-in-a-rotated-frame-passes-for-both-variants", AuthoredMarkerRigContractTests.ValidRigInARotatedFramePassesForBothVariants),
            Case("named-pistol-muzzle.raw-source-coordinate-is-not-the-root-position", AuthoredMarkerRigContractTests.RawSourceCoordinateIsNotTheRootPosition),
            Case("named-pistol-muzzle.displaced-root-muzzle-fails-despite-correct-marker-counts", AuthoredMarkerRigContractTests.DisplacedRootMuzzleFailsDespiteCorrectMarkerCounts),
            Case("named-pistol-muzzle.missing-and-duplicated-markers-are-named", AuthoredMarkerRigContractTests.MissingAndDuplicatedMarkersAreNamed),
            Case("named-pistol-muzzle.support-target-and-required-transforms-are-their-own-results", AuthoredMarkerRigContractTests.SupportTargetAndRequiredTransformsAreTheirOwnResults),
            Case("named-pistol-muzzle.held-frame-is-judged-apart-from-marker-agreement", AuthoredMarkerRigContractTests.HeldFrameIsJudgedApartFromMarkerAgreement),
            Case("named-pistol-muzzle.imported-geometry-must-keep-the-declared-distances", AuthoredMarkerRigContractTests.ImportedGeometryMustKeepTheDeclaredDistances),
            Case("named-pistol-muzzle.combined-outcomes-report-each-prefab", AuthoredMarkerRigContractTests.CombinedOutcomesReportEachPrefab),
            Case("named-pistol-muzzle.non-finite-authored-marker-fails-what-depends-on-it", AuthoredMarkerRigContractTests.NonFiniteAuthoredMarkerFailsWhatDependsOnIt),
            Case("named-pistol-muzzle.non-finite-root-markers-and-derived-values-cannot-pass", AuthoredMarkerRigContractTests.NonFiniteRootMarkersAndDerivedValuesCannotPass),
            Case("motion-session-lifecycle.paused-sampling-outer-abort-restores-the-pause", MotionSessionLifecycleTests.PausedSamplingOuterAbortRestoresThePause),
            Case("motion-session-lifecycle.normal-completion-and-repeated-finalization-do-nothing-twice", MotionSessionLifecycleTests.NormalCompletionAndRepeatedFinalizationDoNothingTwice),
            Case("motion-session-lifecycle.initially-running-session-owns-no-pause", MotionSessionLifecycleTests.InitiallyRunningSessionOwnsNoPause),
            Case("motion-session-lifecycle.cleanup-failure-is-reported-and-the-abort-reason-kept", MotionSessionLifecycleTests.CleanupFailureIsReportedAndTheAbortReasonKept),
            Case("motion-session-lifecycle.outer-abort-drill-is-its-own-request", MotionSessionLifecycleTests.OuterAbortDrillIsItsOwnRequestAndFiresOnlyUnderAReleasedPause),
            Case("motion-session-lifecycle.attack-sequence-ends-when-its-command-has-under-an-owned-pause", MotionSessionLifecycleTests.AttackSequenceEndsWhenItsCommandHasUnderAnOwnedPause),
            Case("summoning-publication-boundary.recorded-provider-lists-are-attributed-choice-by-choice", SummoningPublicationBoundaryTests.RecordedProviderListsAreAttributedChoiceByChoice),
            Case("summoning-publication-boundary.missing-required-choice-is-reported-with-its-place", SummoningPublicationBoundaryTests.MissingRequiredChoiceIsReportedWithItsPlace),
            Case("summoning-publication-boundary.same-count-replacement-and-duplicate-stay-detectable", SummoningPublicationBoundaryTests.SameCountReplacementAndDuplicateStayDetectable),
            Case("summoning-publication-boundary.native-and-provider-choices-keep-their-own-classification", SummoningPublicationBoundaryTests.NativeAndProviderChoicesKeepTheirOwnClassification),
            Case("summoning-publication-boundary.unknown-and-wrongly-attributed-choices-stay-visible", SummoningPublicationBoundaryTests.UnknownAndWronglyAttributedChoicesStayVisible),
            Case("summoning-publication-boundary.project-choices-in-a-disabled-state-fail-the-boundary", SummoningPublicationBoundaryTests.ProjectChoicesInADisabledStateFailTheBoundary),
            Case("summoning-publication-boundary.malformed-entries-do-not-suppress-readable-ones", SummoningPublicationBoundaryTests.MalformedEntriesDoNotSuppressReadableOnes),
            Case("summoning-publication-boundary.totals-keep-their-established-keys-and-follow-the-catalogs", SummoningPublicationBoundaryTests.TotalsKeepTheirEstablishedKeysAndFollowTheCatalogs),
            Case("acquisition.distributed-campaign", PlayerFacingPresentationAndDiscoverabilityTests.DistributedCampaignPassesDiscoverabilityPolicy),
            Case("acquisition.weapon-physical-evidence-gates", WeaponFindabilityTests.MissingPhysicalEvidenceNeverPasses),
            Case("acquisition.weapon-curated-measured-gates", WeaponFindabilityTests.CuratedCountsRequireTheirOwnMeasuredGates),
            Case("acquisition.weapon-owned-save-contract", WeaponFindabilityTests.PersistenceOnlyWritesItsNewOwnedDescriptor),
            Case("acquisition.weapon-recovery-owned-identities", WeaponFindabilityTests.RecoveryRecognizesCanonicalAndUpgradeOwnership),
            Case("acquisition.weapon-recovery-prerequisites", WeaponFindabilityTests.RecoveryRefusesEveryMissingPrerequisite),
            Case("acquisition.weapon-native-reference-registry", WeaponFindabilityTests.NativeReferenceCoversCompleteRegistryAndPearlRows),
            Case("acquisition.nodachi-observer-exact-blueprint-types", WeaponFindabilityTests.NodachiObserverUsesExactSelectionAndChoiceReaders),
            Case("acquisition.weapon-active-cleanup-disjoint", WeaponFindabilityTests.EveryActiveTargetIsExcludedFromOwnCleanup),
            Case("acquisition.unsafe-target-rejection", PlayerFacingPresentationAndDiscoverabilityTests.DiscoverabilityPolicyRejectsUnsafeTargets),
            Case("acquisition.source-target-contracts", PlayerFacingPresentationAndDiscoverabilityTests.SourceTablesUseAuditedPersistentTargets),
            Case("presentation.source-tooltip-contracts", PlayerFacingPresentationAndDiscoverabilityTests.SourceTooltipsExcludeImplementationText),
            Case("cord.fatigue-and-exhaustion", AcadamaeCordPolicyTests.CordFatigueAndExhaustion),
            Case("cord.damage-boundaries", AcadamaeCordPolicyTests.CordDamageBoundaries),
            Case("cord.native-condition-source-contract", AcadamaeCordPolicyTests.CordNativeConditionSourceContract),
            Case("fatigue.native-fresh", CanonicalFatiguePolicyTests.FreshOrdinaryFatigueAppliesFatigued),
            Case("fatigue.native-repeat", CanonicalFatiguePolicyTests.RepeatedOrdinaryFatigueRemainsFatigued),
            Case("fatigue.native-same-sequence", CanonicalFatiguePolicyTests.SameSequenceOrdinaryFatigueRemainsFatigued),
            Case("fatigue.native-no-downgrade", CanonicalFatiguePolicyTests.ExhaustedOrdinaryFatigueNeverDowngrades),
            Case("fatigue.native-exhaustion-fresh", CanonicalFatiguePolicyTests.FreshNativeExhaustionAppliesExhausted),
            Case("fatigue.native-exhaustion-replaces", CanonicalFatiguePolicyTests.FatiguedNativeExhaustionReplacesFatigue),
            Case("fatigue.native-exhaustion-idempotent", CanonicalFatiguePolicyTests.ExhaustedNativeExhaustionIsIdempotent),
            Case("fatigue.acadamae-fresh", CanonicalFatiguePolicyTests.FreshAcadamaeFatigueAppliesFatigued),
            Case("fatigue.acadamae-repeat", CanonicalFatiguePolicyTests.RepeatedAcadamaeFatigueEscalates),
            Case("fatigue.acadamae-exhausted", CanonicalFatiguePolicyTests.ExhaustedAcadamaeFatigueRemainsExhausted),
            Case("fatigue.blocked", CanonicalFatiguePolicyTests.BlockedApplicationsPreserveState),
            Case("fatigue.duration-longest", CanonicalFatiguePolicyTests.ShorterDurationCannotShortenCondition),
            Case("fatigue.duration-permanent", CanonicalFatiguePolicyTests.PermanentDurationDominatesTemporary),
            Case("fatigue.cord-order", CanonicalFatiguePolicyTests.CordReceivesIntentSpecificIncomingCondition),
            Case("fatigue.intent-exact-key", CanonicalFatiguePolicyTests.IntentMatchesExactCollectionAndBlueprint),
            Case("fatigue.intent-one-shot", CanonicalFatiguePolicyTests.IntentIsOneShotAndDoesNotLeakLater),
            Case("fatigue.intent-nested", CanonicalFatiguePolicyTests.NestedUnrelatedIntentCannotClaimOuterRequest),
            Case("fatigue.intent-exception", CanonicalFatiguePolicyTests.ExceptionalIntentScopeCannotLeak),
            Case("fatigue.intent-thread", CanonicalFatiguePolicyTests.IntentIsThreadLocal),
            Case("fatigue.runtime-coordinator", CanonicalFatiguePolicyTests.RuntimeCoordinatorUsesExactPostSuccessBoundary),
            Case("fatigue.guarded-actual-path", CanonicalFatiguePolicyTests.GuardedScenariosUseActualCanonicalFacts),
            Case("paper-foundation.profiles-exact", PaperCartridgeFoundationTests.ProfilesAreExact),
            Case("paper-foundation.compatibility-definition-driven", PaperCartridgeFoundationTests.CompatibilityIsDefinitionDriven),
            Case("paper-foundation.unknown-fails-closed", PaperCartridgeFoundationTests.UnknownIdentityFailsClosed),
            Case("paper-foundation.tokens-round-trip", PaperCartridgeFoundationTests.PaperTokensRoundTrip),
            Case("paper-foundation.old-tokens-exact", PaperCartridgeFoundationTests.OldTokensRemainExact),
            Case("paper-foundation.item-source-contract", PaperCartridgeFoundationTests.BlueprintSourceContract),
            Case("paper-reload.action-matrix", PaperCartridgeFoundationTests.ActionMatrix),
            Case("paper-reload.no-fallback", PaperCartridgeFoundationTests.NoFallback),
            Case("paper-reload.atomic-sources", PaperCartridgeFoundationTests.AtomicSources),
            Case("paper-reload.transaction-success", PaperCartridgeFoundationTests.PaperReloadTransactionSuccess),
            Case("paper-reload.state-failure-rollback", PaperCartridgeFoundationTests.PaperStateFailureRestoresInventory),
            Case("paper-reload.mixed-identity-rejected", PaperCartridgeFoundationTests.MixedIdentityRejected),
            Case("paper-mode.source-contract", PaperCartridgeFoundationTests.ModeSourceContract),
            Case("paper-mode.read-only-save-load-contract", PaperCartridgeFoundationTests.ModeReadOnlySourceContract),
            Case("paper-crafting.economy-exact", PaperCartridgeFoundationTests.AmmunitionCraftingEconomyIsExact),
            Case("presentation.failure-reasons-safe", PaperCartridgeFoundationTests.PlayerFacingFailureReasonsAreScreenSafe),
            Case("paper-lightning.dynamic-actions", PaperCartridgeFoundationTests.LightningReloadDynamicActions),
            Case("paper-full-attack.reload-branches", PaperCartridgeFoundationTests.FullAttackReloadBranches),
            Case("paper-misfire.authoritative-order", PaperCartridgeFoundationTests.MisfireAuthoritativeOrder),
            Case("paper-misfire.central-consumers", PaperCartridgeFoundationTests.MisfireCentralConsumers),
            Case("paper-crafting.shared-transaction-contract", PaperCartridgeFoundationTests.CraftingSharedTransactionContract),
            Case("paper-vendors.normalization-contract", PaperCartridgeFoundationTests.VendorNormalizationContract),
            Case("vendors.oleg-maintenance-stock", PaperCartridgeFoundationTests.OlegMaintenanceStockContract),
            Case("vendors.bokken-acquisition-forensics", PaperCartridgeFoundationTests.BokkenAcquisitionForensicsContract),
            Case("vendors.bokken-ammunition-stock", PaperCartridgeFoundationTests.BokkenAmmunitionStockContract),
            Case("mission.vendor-six-row-transaction", MissionRegressionTests.VendorSixRowsPreserveOrderAndRollback),
            Case("midgame-firearms.designs-prices", MidgameFirearmTests.DesignsAndPricesFillTheMissingTier),
            Case("midgame-firearms.truthful-properties", MidgameFirearmTests.PropertyTextKeepsTheTradeoffs),
            Case("midgame-firearms.stable-identities", MidgameFirearmTests.StableIdentitiesAreNewAndExact),
            Case("midgame-firearms.exact-merchant-scope", MidgameFirearmTests.MerchantScopeIncludesBothNativeVariants),
            Case("midgame-firearms.integrated-stock-repeat", MidgameFirearmTests.InsertionPreservesOtherStockAndRepeats),
            Case("seeking.exact-failed-concealment", RareFirearmSeekingTests.ExactFailedConcealmentBypasses),
            Case("seeking.native-success", RareFirearmSeekingTests.NativeSuccessRemainsNative),
            Case("seeking.wrong-check", RareFirearmSeekingTests.WrongCheckFailsClosed),
            Case("seeking.wrong-item", RareFirearmSeekingTests.WrongItemFailsClosed),
            Case("seeking.missing-context", RareFirearmSeekingTests.MissingContextFailsClosed),
            Case("archetype-handedness.catalog-exact", ArchetypeFoundationTests.HandednessCatalogExact),
            Case("archetype-handedness.family-matching", ArchetypeFoundationTests.HandednessFamilyMatching),
            Case("archetype-handedness.unknown-fails-closed", ArchetypeFoundationTests.HandednessUnknownFailsClosed),
            Case("archetype-proficiency.full-permits-all", ArchetypeFoundationTests.FullProficiencyPermitsAll),
            Case("archetype-proficiency.one-handed-exact", ArchetypeFoundationTests.OneHandedProficiencyExact),
            Case("archetype-proficiency.two-handed-exact", ArchetypeFoundationTests.TwoHandedProficiencyExact),
            Case("archetype-proficiency.absent-and-marker-fail-closed", ArchetypeFoundationTests.ProficiencyFailsClosed),
            Case("archetype-proficiency.action-access", ArchetypeFoundationTests.ScopedActionAccess),
            Case("rapid-reload-gate.parent-official-catalog", RapidReloadPrerequisiteTests.ParentGateCoversExactlyTheOfficialCatalog),
            Case("rapid-reload-gate.parent-matches-official-children", RapidReloadPrerequisiteTests.ParentGateIsTheDisjunctionOfItsOfficialChildren),
            Case("rapid-reload-gate.parent-truth-table", RapidReloadPrerequisiteTests.ParentGateTruthTable),
            Case("rapid-reload-gate.children-firearm-exact", RapidReloadPrerequisiteTests.ChildGatesStayFirearmExact),
            Case("rapid-reload-evidence.complete-evidence-accepted", RapidReloadGateEvidenceTests.CompleteEvidenceIsAccepted),
            Case("rapid-reload-evidence.missing-observations-fail", RapidReloadGateEvidenceTests.MissingObservationsCannotScorePass),
            Case("rapid-reload-evidence.null-and-absent-rows-fail", RapidReloadGateEvidenceTests.NullObservationsCannotScorePass),
            Case("rapid-reload-evidence.unreserved-feat-slots-fail", RapidReloadGateEvidenceTests.UnreservedOrFilledFeatSlotsCannotScorePass),
            Case("rapid-reload-evidence.scoring-validates-fixture-proficiency", RapidReloadGateEvidenceTests.FixtureProficiencyIsValidatedByTheScoringEvaluators),
            Case("rapid-reload-evidence.confirmation-requires-native-completeness", RapidReloadGateEvidenceTests.ConfirmationRequiresNativeCompleteness),
            Case("rapid-reload-evidence.cancelled-visits-are-not-a-class-change", RapidReloadGateEvidenceTests.CancelledVisitsCannotStandInForAPendingClassChange),
            Case("rapid-reload-evidence.repaired-completion-fails", RapidReloadGateEvidenceTests.RepairedOrUngatedCompletionCannotScorePass),
            Case("rapid-reload-evidence.hand-granted-musket-master-fails", RapidReloadGateEvidenceTests.ManuallyGrantedMusketMasterCannotScorePass),
            Case("rapid-reload-evidence.class-identity-control-needs-levels", RapidReloadGateEvidenceTests.ClassIdentityControlDemandsRealClassLevels),
            Case("rapid-reload-evidence.archetype-change-tracks-the-invalid-child", RapidReloadGateEvidenceTests.ArchetypeScopeChangeTracksTheInvalidChildNotTheParent),
            Case("rapid-reload-evidence.failed-visit-init-keeps-both-errors", RapidReloadGateEvidenceTests.FailedVisitInitializationNeverDiscardsAnError),
            Case("rapid-reload-evidence.success-path-cleanup-failure-fails", RapidReloadGateEvidenceTests.SuccessPathCleanupFailureCannotScorePass),
            Case("rapid-reload-evidence.cleanup-reporting-is-scored", RapidReloadGateEvidenceTests.CleanupReportingBoundaryScoresAndKeepsDiagnostics),
            Case("rapid-reload-evidence.scenario-uses-native-operations", RapidReloadGateEvidenceTests.ScenarioUsesTheNativeOperationsItClaims),
            Case("firearm-proficiency.publication-policy", FirearmProficiencyPublicationTests.PublicationPolicyIsCompatibilityOnly),
            Case("firearm-proficiency.rapid-reload-combat-feat-classification", FirearmProficiencyPublicationTests.RapidReloadParentIsACombatFeat),
            Case("rapid-reload-evidence.classification-and-fighter-slot", RapidReloadGateEvidenceTests.CombatFeatClassificationAndFighterSlotAreScored),
            Case("firearm-proficiency.stable-identities", FirearmProficiencyPublicationTests.StableIdentitiesRemainExact),
            Case("firearm-proficiency.runtime-contract", FirearmProficiencyPublicationTests.RuntimeScenariosExerciseRealOwnersAndArchetypes),
            Case("firearm-proficiency.respec-reconciliation", FirearmProficiencyPublicationTests.ScopedRespecReconciliationIsLegacySafe),
            Case("weapon-visual-audit.complete-identities", WeaponVisualMappingAuditTests.CoversEveryActiveCustomWeaponIdentity),
            Case("weapon-visual-audit.required-contracts", WeaponVisualMappingAuditTests.RecordsEveryRequiredVisualContract),
            Case("weapon-visual-audit.variant-vocabulary", WeaponVisualMappingAuditTests.VariantVocabularyIsBoundedAndFamilySafe),
            Case("archetype-starter.precedence", ArchetypeFoundationTests.StartingFirearmPrecedence),
            Case("archetype-starter.exact-kind", ArchetypeFoundationTests.StartingFirearmExactKind),
            Case("archetype-starter.choice-publication", ArchetypeFoundationTests.StartingFirearmPublication),
            Case("mission.starter-transition-matrix", MissionRegressionTests.StarterTransitionMatrix),
            Case("mission.starter-durable-receipt", MissionRegressionTests.StarterReceiptSurvivesItemAbsence),
            Case("mission.combat-log-publication", MissionRegressionTests.CombatLogPublicationAndFailureIsolation),
            Case("mission.combat-log-player-facing", MissionRegressionTests.CombatLogMessagesArePlayerFacing),
            Case("mission.native-warning-route", MissionRegressionTests.ProductionUsesNativeWarningHelperOnly),
            Case("condition-notification.broken-format", FirearmConditionNotificationTests.BrokenMessageIsExact),
            Case("condition-notification.wrecked-format", FirearmConditionNotificationTests.WreckedMessageIsExactAndConcise),
            Case("condition-notification.missing-wielder", FirearmConditionNotificationTests.MissingWielderUsesItemFallback),
            Case("condition-notification.normal-broken-once", FirearmConditionNotificationTests.NormalToBrokenDispatchesOnce),
            Case("condition-notification.broken-wrecked-once", FirearmConditionNotificationTests.BrokenToWreckedDispatchesOnce),
            Case("condition-notification.non-degradation-zero", FirearmConditionNotificationTests.UnchangedAndRecoveryTransitionsDoNotDispatch),
            Case("condition-notification.combat-before-top", FirearmConditionNotificationTests.CombatLogPrecedesTopNotification),
            Case("condition-notification.failure-isolated", FirearmConditionNotificationTests.SinkFailureDoesNotUndoCommittedState),
            Case("condition-notification.production-boundary", FirearmConditionNotificationTests.ProductionBoundaryIsPostCommitAndExclusive),
            Case("archetype-training.thresholds-and-families", ArchetypeFoundationTests.TrainingThresholdsAndFamilies),
            Case("archetype-training.overlap-and-negative-dex", ArchetypeFoundationTests.TrainingOverlapAndNegativeDexterity),
            Case("archetype-reload.fast-musket-matrix", ArchetypeFoundationTests.FastMusketReloadMatrix),
            Case("archetype-range.effective-boundaries", ArchetypeFoundationTests.EffectiveRangeContextBoundaries),
            Case("archetype-steady-aim.shot-resolution", ArchetypeFoundationTests.SteadyAimShotResolution),
            Case("archetype-steady-aim.grit-requirement", ArchetypeFoundationTests.SteadyAimGritRequirement),
            Case("archetype-steady-aim.range-reaches-deadeye-and-armor-class", ArchetypeFoundationTests.SteadyAimRangeReachesDeadeyeAndArmorClass),
            Case("archetype-steady-aim.observer-distinguishes-center-and-edge", FiringDistanceObservationTests.DistinguishesCenterAndEdge),
            Case("archetype-pistolero.up-close-policy", ArchetypeFoundationTests.UpCloseAndDeadlyPolicyContract),
            Case("archetype-pistolero.twin-shot-policy", ArchetypeFoundationTests.TwinShotPolicyContract),
            Case("archetype-musket-master.native-starter-skeleton", MusketMasterStarterSkeleton),
            Case("archetype-pistolero.replacement-skeleton", PistoleroReplacementSkeleton),
            Case("audio.catalog-exact", FirearmAudioTests.CatalogExact),
            Case("audio.production-manifest", FirearmAudioTests.ProductionManifestParsing),
            Case("audio.copied-manifest", FirearmAudioTests.CopiedManifestRepresentationParsing),
            Case("audio.serializer-isolation", FirearmAudioTests.ProcessGlobalSerializerIsolation),
            Case("audio.strict-manifest-failures", FirearmAudioTests.StrictManifestParsingFailures),
            Case("audio.manifest-validation", FirearmAudioTests.ManifestValidation),
            Case("audio.bank-binary-validation", FirearmAudioTests.BankBinaryValidation),
            Case("audio.staging-lifecycle", FirearmAudioTests.StagingLifecycle),
            Case("audio.state-machine", FirearmAudioTests.StateMachineLifecycle),
            Case("audio.retry-production-parser", FirearmAudioTests.RetryParserAfterActualFault),
            Case("audio.package-deployment-contracts", FirearmAudioTests.PackageAndDeploymentContracts),
            Case("audio.discharge-route-shape", FirearmAudioDischargeRouteShape),
            Case("vendor-publication.append", VendorPublicationAppendsExactReferences),
            Case("vendor-publication.idempotent", VendorPublicationIsIdempotent),
            Case("vendor-publication.ambiguity", VendorPublicationRejectsAmbiguity),
            Case("vendor-publication.rollback", VendorPublicationRollbackRestoresNativeReferences),
            Case("vendor-publication.integrated-order", VendorPublicationIntegratesByStableKey),
            Case("battered.owner-normal", Sprint83Tests.OwnerNormal),
            Case("battered.owner-broken", Sprint83Tests.OwnerBroken),
            Case("battered.nonowner-normal", Sprint83Tests.NonOwnerNormal),
            Case("battered.nonowner-broken", Sprint83Tests.NonOwnerBroken),
            Case("battered.nonowner-wrecked", Sprint83Tests.NonOwnerWrecked),
            Case("battered.ordinary", Sprint83Tests.OrdinaryFirearm),
            Case("battered.invalid-inputs", Sprint83Tests.InvalidInputs),
            Case("battered-ownership.bind", Sprint83Tests.OwnershipBind),
            Case("battered-ownership.idempotent", Sprint83Tests.OwnershipIdempotent),
            Case("battered-ownership.conflict", Sprint83Tests.OwnershipConflict),
            Case("battered-ownership.isolation", Sprint83Tests.OwnershipIsolation),
            Case("battered-ownership.snapshot", Sprint83Tests.OwnershipSnapshot),
            Case("battered-ownership.invalid", Sprint83Tests.OwnershipInvalid),
            Case("battered-ownership.remove", Sprint83Tests.OwnershipRemove),
            Case("battered.discharge-effective-wrecked", Sprint83Tests.EffectiveWreckedDischarge),
            Case("battered.misfire-effective-broken", Sprint83Tests.EffectiveBrokenMisfire),
            Case("battered.misfire-effective-advanced", Sprint83Tests.EffectiveBrokenAdvancedMisfire),
            Case("class.chassis-constants", ClassChassisConstants),
            Case("class.chassis-exact-rows", ClassChassisExactRows),
            Case("class.chassis-complete-monotonic", ClassChassisCompleteMonotonic),
            Case("class.chassis-save-formulas", ClassChassisSaveFormulas),
            Case("class.chassis-invalid-level", ClassChassisInvalidLevel),
            Case("class.chassis-level-value", ClassChassisLevelValueSemantics),
            Case("grit.maximum-wisdom-minimum", GritMaximumWisdomMinimum),
            Case("grit.daily-reset-exact", GritDailyResetExact),
            Case("grit.state-invalid-bounds", GritStateRejectsInvalidBounds),
            Case("grit.reconcile-clamp-no-refill", GritReconcileClampsWithoutRefill),
            Case("grit.spend-applied", GritSpendApplied),
            Case("grit.spend-insufficient-atomic", GritSpendInsufficientAtomic),
            Case("grit.restore-applied-capped", GritRestoreAppliedAndCapped),
            Case("grit.restore-at-maximum-atomic", GritRestoreAtMaximumAtomic),
            Case("grit.duplicate-spend", GritDuplicateSpendRejected),
            Case("grit.duplicate-restore", GritDuplicateRestoreRejected),
            Case("grit.unit-gates-isolated", GritUnitGatesAreIsolated),
            Case("grit.invalid-transactions", GritInvalidTransactionsRejected),
            Case("grit.recovery-critical-eligible", GritRecoveryCriticalEligible),
            Case("grit.recovery-kill-eligible", GritRecoveryKillEligible),
            Case("grit.recovery-outcome-required", GritRecoveryOutcomeRequired),
            Case("grit.recovery-context-fail-closed", GritRecoveryContextFailsClosed),
            Case("grit.recovery-target-exclusions", GritRecoveryTargetExclusions),
            Case("grit.recovery-half-level-boundary", GritRecoveryHalfLevelBoundary),
            Case("grit.recovery-invalid-request", GritRecoveryInvalidRequestRejected),
            Case("spellstrike-reload.waits-for-real-time-cooldown", RangedSpellstrikeReloadTests.ReloadWaitsOnlyForARealTimeCooldown),
            Case("spellstrike-reload.empty-opening-reloads-first", RangedSpellstrikeReloadTests.EmptyOpeningReloadsFirst),
            Case("spellstrike-reload.loaded-and-other-weapons-native", RangedSpellstrikeReloadTests.LoadedAndOtherWeaponsAreNative),
            Case("spellstrike-reload.refuses-before-commitment", RangedSpellstrikeReloadTests.RefusesBeforeCommitment),
            Case("spellstrike-reload.resumes-once", RangedSpellstrikeReloadTests.ResumesOnceAfterRevalidation),
            Case("spellstrike-reload.commit-boundary", RangedSpellstrikeReloadTests.CommitBoundary),
            Case("spellstrike-reload.feedback-localized", RangedSpellstrikeReloadTests.FeedbackIsLocalized),
            Case("spellstrike-reload.held-cast-survives-ai", RangedSpellstrikeReloadTests.HeldCastSurvivesTheAi),
            Case("spellstrike-reload.native-queue-wiring", RangedSpellstrikeReloadTests.UsesNativeQueueAndNormalReload),
            Case("full-attack-reload.free-eligible", FullAttackAutoReloadEligibleFreeAction),
            Case("full-attack-reload.nonfree-ended", FullAttackAutoReloadInterruptsNonFreeActions),
            Case("full-attack-reload.loaded-capacity", FullAttackAutoReloadContinuesLoadedCapacity),
            Case("full-attack-reload.same-weapon-next-attack", FullAttackAutoReloadRequiresSameWeaponAndNextAttack),
            Case("full-attack-reload.wrecked-ended", FullAttackAutoReloadInterruptsWreckedFirearm),
            Case("full-attack-reload.invalid-inputs", FullAttackAutoReloadRejectsInvalidInputs),
            Case("dual-pistols.attainable-follow-ups", AttainableFollowUps),
            Case("dual-pistols.plan-keeps-all-with-free-reloads", DualPlanKeepsEveryAttackWhenBothPistolsCanFire),
            Case("gun-chemist.publication-rollback", GunChemistOrdnanceTests.PublicationRollback),
            Case("gun-chemist.formulas-level-eight", GunChemistOrdnanceTests.FormulasMatchTheLevelEightExample),
            Case("gun-chemist.dice-by-level", GunChemistOrdnanceTests.DiceGainOneAtEachOddLevel),
            Case("gun-chemist.uses-floor", GunChemistOrdnanceTests.DailyUsesFloorAtZero),
            Case("gun-chemist.savant-breakpoints", GunChemistOrdnanceTests.SavantBreakpointsAndCartridgeCap),
            Case("gun-chemist.record-codec-round-trip", GunChemistOrdnanceTests.RecordRoundTripsThroughTheSlotCodec),
            Case("gun-chemist.record-codec-rejects", GunChemistOrdnanceTests.CodecRejectsCorruptOrUnknownSlots),
            Case("gun-chemist.bomb-bonuses-captured", GunChemistOrdnanceTests.BombBonusesAreCapturedOnce),
            Case("gun-chemist.bomb-bonuses-all-abilities", GunChemistOrdnanceTests.AllAbilitiesDcCountsOnce),
            Case("gun-chemist.bomb-bonuses-records", GunChemistOrdnanceTests.BombBonusRecordsKeepOlderSchemas),
            Case("gun-chemist.bomb-bonuses-wiring", GunChemistOrdnanceTests.BombBonusesNeverUseNativeBombContexts),
            Case("gun-chemist.fractional-deadline", GunChemistOrdnanceTests.FractionalDeadlineSurvivesRoundTrip),
            Case("gun-chemist.lifetime-floor", GunChemistOrdnanceTests.LifetimeHonoursTheFollowingTurnFloor),
            Case("gun-chemist.reload-intent", GunChemistOrdnanceTests.ReloadPreferencePersistsUntilExhausted),
            Case("gun-chemist.discharge-table", GunChemistOrdnanceTests.DischargeDecisionTable),
            Case("gun-chemist.outcome-cues", GunChemistOrdnanceTests.ImpactCues),
            Case("gun-chemist.archetype-order", GunChemistOrdnanceTests.SingleArchetypeOrder),
            Case("gun-chemist.stacking-identity", GunChemistStackingTests.IdentityIsTheHostsOwn),
            Case("gun-chemist.stacking-eligibility", GunChemistStackingTests.OnlyTheReviewedTradeIsOffered),
            Case("gun-chemist.stacking-host-finished", GunChemistStackingTests.AnUnfinishedHostIsNotTrusted),
            Case("gun-chemist.stacking-claims", GunChemistStackingTests.ExistingClaimsAreNeverOverwritten),
            Case("gun-chemist.stacking-position", GunChemistStackingTests.PositionFollowsTheHostsWalk),
            Case("gun-chemist.stacking-rollback", GunChemistStackingTests.EveryWriteRollsBack),
            Case("gun-chemist.stacking-dependency", GunChemistStackingTests.AMissingPairNamesItsProvider),
            Case("gun-chemist.dead-shot-commit", GunChemistOrdnanceTests.DeadShotCommitRecovery),
            Case("gun-chemist.two-identical-items", GunChemistOrdnanceTests.TwoIdenticalItemsOnlyTheInfusedOneDeliversOnce),
            Case("gun-chemist.reverse-order-transfer", GunChemistOrdnanceTests.ReverseOrderAndTransferKeepTheLayerOnTheItem),
            Case("gun-chemist.expiry-drops-layer", GunChemistOrdnanceTests.ExpiredInfusionDropsOnlyTheLayer),
            Case("gun-chemist.withheld-keeps-layer", GunChemistOrdnanceTests.WithheldShotKeepsTheLayer),
            Case("gun-chemist.invalid-metadata", GunChemistOrdnanceTests.InvalidMetadataPreservesTheBaseLoadAndDropsOnce),
            Case("gun-chemist.stale-layer-dropped", GunChemistOrdnanceTests.StaleLayerIsDroppedBeforeAnyLoad),
            Case("gun-chemist.attachment-failure-rollback", GunChemistOrdnanceTests.AttachmentFailureRestoresEverything),
            Case("gun-chemist.attachment-refused-spends-nothing", GunChemistOrdnanceTests.RefusedAttachmentAndRejectedReloadSpendNothing),
            Case("gun-chemist.attachment-may-not-touch-load", GunChemistOrdnanceTests.AttachmentThatTouchesTheLoadIsRejected),
            Case("gun-chemist.ordinary-reload-unchanged", GunChemistOrdnanceTests.OrdinaryReloadIsUnchangedWithoutAnAttachment),
            Case("gun-chemist.cartridge-profiles", GunChemistCartridgeTests.ProfilesAreExact),
            Case("gun-chemist.cartridge-compatibility", GunChemistCartridgeTests.CompatibilityIsDefinitionDriven),
            Case("gun-chemist.cartridge-misfire-by-kind", GunChemistCartridgeTests.MisfireAdjustmentIsPerKindAndReplacesPaper),
            Case("gun-chemist.cartridge-craft-costs-refusals", GunChemistCartridgeTests.CraftingCostsAndRefusals),
            Case("gun-chemist.cartridge-supply-exclusive", GunChemistCartridgeTests.SupplySelectionIsExclusive),
            Case("gun-chemist.cartridge-flare-reload", GunChemistCartridgeTests.FlareReloadDebitsOnlyFlare),
            Case("gun-chemist.cartridge-dragons-breath-reload", GunChemistCartridgeTests.DragonsBreathReloadDebitsOnlyDragonsBreath),
            Case("gun-chemist.cartridge-no-fallback", GunChemistCartridgeTests.MissingCartridgeNeverFallsBack),
            Case("gun-chemist.cartridge-rollback", GunChemistCartridgeTests.FailedStateWriteRestoresCartridge),
            Case("gun-chemist.cartridge-tokens", GunChemistCartridgeTests.TokensRoundTripNormalAndBroken),
            Case("gun-chemist.flare-outcomes", GunChemistResolutionTests.FlareOutcomes),
            Case("gun-chemist.dragons-breath-roll", GunChemistResolutionTests.DragonsBreathSharedRollAndMisfire),
            Case("gun-chemist.savant-eligibility", GunChemistResolutionTests.SavantAppliesOnlyToGunChemistsFromLevelTwo),
            Case("gun-chemist.savant-discriminating-check", GunChemistResolutionTests.DiscriminatingCheckFromTheMission),
            Case("gun-chemist.pr288-opening", GunChemistOrdnanceTests.OrderCommit),
            Case("firearm-order.delayed-predecessor", FirearmAttackOrderLedgerTests.DelayedFailureAfterTransfer),
            Case("gun-chemist.c24-withdrawn-opening", GunChemistOrdnanceTests.WithdrawnOpening),
            Case("gun-chemist.c23-action-price", GunChemistOrdnanceTests.MissingOrderQuote),
            Case("gun-chemist.c22-reaction-authority", GunChemistOrdnanceTests.PreviewBeforeProvocation),
            Case("gun-chemist.dual-preview", GunChemistOrdnanceTests.DualPreview),
            Case("gun-chemist.c22-current-refusal", GunChemistOrdnanceTests.CurrentAttackReason),
            Case("gun-chemist.c20-SubmittedBackground", GunChemistOrdnanceTests.SubmittedBackground),
            Case("gun-chemist.selected-automatic-reload", GunChemistOrdnanceTests.SelectedAutomaticReload),
            Case("gun-chemist.c19-FailedDelivery", GunChemistOrdnanceTests.FailedDelivery),
            Case("gun-chemist.c19-DeferredTarget", GunChemistOrdnanceTests.DeferredTarget),
            Case("gun-chemist.c19-ConditionalSingle", GunChemistOrdnanceTests.ConditionalSingle),
            Case("gun-chemist.c19-RefusalCategory", GunChemistOrdnanceTests.RefusalCategory),
            Case("gun-chemist.pr288-retired-delivery", GunChemistOrdnanceTests.RetiredDelivery),
            Case("gun-chemist.pr288-replacement", GunChemistOrdnanceTests.ChangeBetweenSteps),
            Case("gun-chemist.held-reload-forecast", GunChemistOrdnanceTests.HeldReloadDoesNotClaimHandOrStock),
            Case("gun-chemist.pr288-hands", GunChemistOrdnanceTests.ProspectiveHands),
            Case("gun-chemist.pr288-orders", GunChemistOrdnanceTests.MixedOrders),
            Case("gun-chemist.clear-misfire-decisions", GunChemistClassFeatureTests.ClearMisfireDecisions),
            Case("gun-chemist.starter-shared-once", GunChemistClassFeatureTests.StarterIsSharedOncePerCharacter),
            Case("gun-chemist.starter-first-qualifying-transition", GunChemistClassFeatureTests.FirstQualifyingTransitionsAndReceipts),
            Case("gun-chemist.item-restriction-other-pistol", GunChemistClassFeatureTests.ItemRestrictionLeavesTheOtherPistol),
            Case("gun-chemist.creator-respec-invalidates", GunChemistClassFeatureTests.CreatorRespecInvalidatesLayers),
            Case("gun-chemist.repeat-fire-never-empty", GunChemistClassFeatureTests.RepeatFireIsNeverEmpty),
            Case("gun-chemist.live-ordnance-misfire", GunChemistClassFeatureTests.LiveOrdnanceMisfireAdjustments),
            Case("gun-chemist.exploding-bullet", GunChemistClassFeatureTests.ExplodingBulletAndStarredModifiers),
            Case("gun-chemist.conversion-catalog", GunChemistConversionTests.CatalogMatchesTheInstalledDiscoveries),
            Case("gun-chemist.conversion-branches", GunChemistConversionTests.DirectAndSplashBranches),
            Case("gun-chemist.conversion-holy", GunChemistConversionTests.HolyScaling),
            Case("gun-chemist.precise-bomb-and-swarms", GunChemistConversionTests.PreciseBombAndSwarms),
            Case("gun-chemist.conversion-records", GunChemistConversionTests.RecordsCarryOnlyKnownModifiers),
            Case("gun-chemist.conversion-identities", GunChemistConversionTests.IdentitiesAndText),
            Case("gun-chemist.single-roll-targeted-dispel", GunChemistConversionTests.SingleRollTargetedDispel),
            Case("gun-chemist.fast-ordnance-chain-opens", GunChemistFastOrdnanceTests.ChainOpensOnlyInsideAFreshFullAttack),
            Case("gun-chemist.purchase-before-discharge", GunChemistFastOrdnanceTests.ChargeAtEachEligibleLoad),
            Case("gun-chemist.reload-preview-forecast", GunChemistFastOrdnanceTests.ReloadPreviewForecastsThePurchase),
            Case("gun-chemist.reload-preview-weapon", GunChemistFastOrdnanceTests.ReloadPreviewNeedsALegalReload),
            Case("gun-chemist.autopaid-fixture-plans", GunChemistFastOrdnanceTests.AutoPaidFixtureStatesPlanAsLabelled),
            Case("gun-chemist.fast-ordnance-chain-continues", GunChemistFastOrdnanceTests.ChainContinuesForTheCurrentStep),
            Case("gun-chemist.infuse-full-attack", GunChemistFastOrdnanceTests.OnlyAuthorizedLoadsCanSpend),
            Case("gun-chemist.infusion-modes-exclusive", GunChemistFastOrdnanceTests.InfusionModesAreExclusive),
            Case("gun-chemist.sequence-boundary", GunChemistFastOrdnanceTests.SequenceBoundaryClassifiesTargetChanges),
            Case("gun-chemist.level-plan", GunChemistResolutionTests.LevelPlanMatchesTheInstalledProgression),
            Case("dual-pistols.plan-limits-each-pistol", DualPlanLimitsEachPistolToItsOwnRounds),
            Case("dual-pistols.plan-never-transfers", DualPlanNeverTransfersAnEmptyPistolsAttacks),
            Case("dual-pistols.plan-off-hand-only-keeps-schedule", DualPlanOffHandOnlyKeepsItsScheduledAttacks),
            Case("dual-pistols.plan-shares-ammunition", DualPlanSharesFiniteAmmunition),
            Case("dual-pistols.plan-lightning-for-needed-slot", DualPlanLightningForTheSlotThatNeedsIt),
            Case("dual-pistols.plan-refuses-when-none-can-fire", DualPlanRefusesWhenNeitherPistolCanFire),
            Case("dual-pistols.plan-keeps-other-limbs", DualPlanKeepsOtherLimbsAndOrder),
            Case("dual-pistols.single-attack-pistol", DualSingleAttackPrefersAPistolThatCanFire),
            Case("dual-pistols.capacity-from-state", DualCapacityFromState),
            Case("dual-pistols.continuation", DualContinuationDecisions),
            Case("dual-pistols.reload-hand-rule", ReloadHandRuleSeparatesSpeedFromHands),
            Case("fighter-firearms.coverage", FighterFirearmTrainingTests.OnlyShotsFromSupportedFirearms),
            Case("fighter-firearms.rank", FighterFirearmTrainingTests.EachWeaponHasItsOwnRank),
            Case("fighter-firearms.publication", FighterFirearmTrainingTests.PublicationIsBothOrNeither),
            Case("fighter-firearms.module-off", FighterFirearmTrainingTests.ModuleOffKeepsTheAdvance),
            Case("fighter-firearms.identity", FighterFirearmTrainingTests.IdentityIsPermanent),
            Case("dual-pistols.quick-draw-provider-modes", QuickDrawProviderModes),
            Case("dual-pistols.quick-draw-draw-free-stow-not", QuickDrawDrawIsFreeStowIsNot),
            Case("dual-pistols.quick-draw-cycle", QuickDrawCycleNeedsGunTwirlingForFreeHolster),
            Case("dual-pistols.quick-draw-sheathing-provokes", QuickDrawSheathingProvokes),
            Case("dual-pistols.grit-pool-maximum", GritFeatPoolMaximum),
            Case("dual-pistols.grit-extra-grit-repeat", GritFeatExtraGritRepeat),
            Case("dual-pistols.grit-gun-twirling-passive", GritFeatGunTwirlingPassive),
            Case("dual-pistols.grit-feint-difficulty", GritFeatFeintDifficulty),
            Case("dual-pistols.grit-strict-feint", GritFeatStrictFeintBenefit),
            Case("dual-pistols.grit-feint-eligibility", GritFeatFeintEligibility),
            Case("pistolero-repairs.amateur-retirement", GritFeatAmateurRetirement),
            Case("pistolero-repairs.firearm-use-requires-class-grit", FirearmUseRequiresClassGrit),
            Case("pistolero-repairs.up-close-player-text", UpCloseAndDeadlyPlayerText),
            Case("pistolero-repairs.up-close-combat-log", UpCloseAndDeadlyCombatLogLines),
            Case("pistolero-repairs.killing-blow-spans-shot", KillingBlowSpansTheShot),
            Case("pistolero-repairs.dual-reload-target", DualReloadTargetHonorsChoiceAndAutomaticNeed),
            Case("pistolero-repairs.one-handed-off-hand-offset", OneHandedFirearmOffHandOffset),
            Case("pistolero-repairs.firearm-shot-restricted-per-shot", FirearmShotIsRestrictedPerShot),
            Case("pistolero-repairs.withheld-positions", WithheldShotsKeepTheirPositions),
            Case("pistolero-repairs.combat-log-display-names", CombatLogLinesCarryDisplayNames),
            Case("pistolero-repairs.off-hand-pistol-attack-style", OffHandPistolUsesExtendedHandClips),
            Case("dual-pistols.grit-extra-grit-ranks", GritFeatExtraGritRanks),
            Case("dual-pistols.grit-publication-follows-module", GritFeatPublicationFollowsModule),
            Case("dual-pistols.grit-per-performer-feint", GritFeatPerPerformerFeint),
            Case("dual-pistols.broken-condition-penalty", BrokenConditionPenalty),
            Case("firearm-orders.delayed-automatic-opening", FirearmAttackOrderLedgerTests.DelayedAutomaticOpening),
            Case("firearm-orders.c17-ResumeConstruction", FirearmAttackOrderLedgerTests.ResumeConstruction),
            Case("firearm-orders.c17-PenaltyClaim", FirearmAttackOrderLedgerTests.PenaltyClaim),
            Case("firearm-orders.c17-GritOpening", FirearmAttackOrderLedgerTests.GritOpening),
            Case("firearm-orders.c17-refusal", FirearmAttackOrderLedgerTests.RefusalText),
            Case("firearm-orders.c17-PlanReceipt", FirearmAttackOrderLedgerTests.PlanReceipt),
            Case("firearm-orders.proposal-not-acceptance", FirearmAttackOrderLedgerTests.ProposalIsNotAcceptance),
            Case("firearm-orders.reload-lifetime", FirearmAttackOrderLedgerTests.AcceptedReloadSurvivesTimeNotAnotherOrder),
            Case("firearm-orders.degradation", FirearmAttackOrderLedgerTests.LaterDegradationCancelsAcceptedSequence),
            Case("firearm-orders.isolation", FirearmAttackOrderLedgerTests.ActorAndItemIsolation),
            Case("firearm-orders.supersession", FirearmAttackOrderLedgerTests.SupersededOrdersCannotResume),
            Case("firearm-orders.stale-acceptance", FirearmAttackOrderLedgerTests.DelayedAcceptanceFailsClosed),
            Case("firearm-orders.native-owner", FirearmAttackOrderLedgerTests.OwnershipRequiresAcceptedCurrentOrder),
            Case("firearm-orders.owner-lifetime", FirearmAttackOrderLedgerTests.OwnershipDoesNotAdvanceSubmission),
            Case("firearm-orders.native-retarget-owner", FirearmAttackOrderLedgerTests.RetargetRequiresCurrentCommandOwnership),
            Case("firearm-orders.stale-retarget", FirearmAttackOrderLedgerTests.RetargetCannotReviveDegradedOrSupersededOrders),
            Case("firearm-orders.complete-normal-dead-target", FirearmAttackOrderLedgerTests.NormalFirearmCompletesWithoutSuppression),
            Case("firearm-orders.complete-broken-keeps-order", FirearmAttackOrderLedgerTests.BrokenFirearmKeepsExplicitOrder),
            Case("firearm-orders.complete-repaired-nonzero-epoch", FirearmAttackOrderLedgerTests.RepairedFirearmCompletesAtNonzeroEpoch),
            Case("firearm-orders.complete-stale-cannot-clear", FirearmAttackOrderLedgerTests.StaleOrdersCannotCompleteNewerOrder),
            Case("firearm-orders.complete-pre-degradation-callback", FirearmAttackOrderLedgerTests.PreDegradationCallbackStaysInvalid),
            Case("firearm-recovery.break-suppresses-and-advances-epoch", FirearmMisfireRecoveryTests.BreakSuppressesAndAdvancesTheEpoch),
            Case("firearm-recovery.keeps-epoch-creates-no-order", FirearmMisfireRecoveryTests.RecoveryKeepsTheEpochAndCreatesNoOrder),
            Case("firearm-recovery.pre-break-work-stays-refused", FirearmMisfireRecoveryTests.PreBreakWorkStaysRefusedAfterRecovery),
            Case("firearm-recovery.fresh-automatic-construction", FirearmMisfireRecoveryTests.AFreshAutomaticConstructionIsPermitted),
            Case("firearm-recovery.exact-firearm-scope", FirearmMisfireRecoveryTests.ReleaseIsScopedToTheExactFirearm),
            Case("firearm-recovery.failed-or-rolled-back-repair", FirearmMisfireRecoveryTests.FailedOrRolledBackRepairReleasesNothing),
            Case("firearm-recovery.reload-releases-nothing", FirearmMisfireRecoveryTests.ReloadingABrokenGunReleasesNothing),
            Case("firearm-recovery.incomplete-rest-releases-nothing", FirearmMisfireRecoveryTests.IncompleteRestReleasesNothing),
            Case("firearm-recovery.completed-rest-wherever-the-gun-is", FirearmMisfireRecoveryTests.CompletedRestReleasesTheExactGunWhereverItIs),
            Case("firearm-recovery.second-misfire-suppresses-again", FirearmMisfireRecoveryTests.ASecondMisfireSuppressesAgain),
            Case("firearm-recovery.player-orders-and-stops", FirearmMisfireRecoveryTests.PlayerOrdersAndStopsStillWork),
            Case("firearm-recovery.idempotent-no-leak", FirearmMisfireRecoveryTests.ReleaseIsIdempotentAndLeaksNothing),
            Case("broken-sequence.construction-unsuppressed-allows", BrokenSequenceInterruptionTests.ConstructionUnsuppressedAlwaysAllows),
            Case("broken-sequence.construction-automatic-rejected", BrokenSequenceInterruptionTests.ConstructionAutomaticAfterBreakRejected),
            Case("broken-sequence.construction-player-order-consumes", BrokenSequenceInterruptionTests.ConstructionPlayerIssuedOrderConsumesSuppression),
            Case("broken-sequence.construction-repair-does-not-revive", BrokenSequenceInterruptionTests.ConstructionRepairDoesNotReviveCancelledOrder),
            Case("broken-sequence.full-attack-ends-after-break", BrokenSequenceInterruptionTests.FullAttackEndsAfterCommittedBreak),
            Case("broken-sequence.resume-blocked-by-later-degradation", BrokenSequenceInterruptionTests.ResumeBlockedByLaterDegradation),
            Case("broken-sequence.wiring-misfire-records-degradation", BrokenSequenceInterruptionTests.WiringMisfireRuntimeRecordsCommittedDegradation),
            Case("broken-sequence.wiring-all-commit-paths-notify", BrokenSequenceInterruptionTests.WiringAllCommitPathsNotifyInterruption),
            Case("broken-sequence.wiring-full-attack-gate-first", BrokenSequenceInterruptionTests.WiringFullAttackEndsBeforeNextShot),
            Case("broken-sequence.wiring-construction-and-click-context", BrokenSequenceInterruptionTests.WiringConstructionGateAndPlayerClickContext),
            Case("broken-sequence.wiring-suppression-transient", BrokenSequenceInterruptionTests.WiringSuppressionStateStaysTransient),
            Case("rest-maintenance.genuine-completion-qualifies", CompletedRestMaintenanceTests.GenuineCompletionQualifies),
            Case("rest-maintenance.non-completion-never-qualifies", CompletedRestMaintenanceTests.NonCompletionNeverQualifies),
            Case("rest-maintenance.missing-prerequisites-no-repair", CompletedRestMaintenanceTests.MissingPrerequisitesDoNotRepair),
            Case("rest-maintenance.item-decisions-actual-condition", CompletedRestMaintenanceTests.ItemDecisionsFollowActualCondition),
            Case("rest-maintenance.blocked-report-requires-damage", CompletedRestMaintenanceTests.BlockedReportRequiresDamage),
            Case("rest-maintenance.summaries-honest", CompletedRestMaintenanceTests.SummariesAreHonest),
            Case("rest-maintenance.wiring-completion-boundary-once", CompletedRestMaintenanceTests.WiringUsesCompletionBoundaryAndOnceOnly),
            Case("rest-maintenance.wiring-scope-capability-evidence", CompletedRestMaintenanceTests.WiringScopeAndCapabilityAreEvidenceBased),
            Case("rest-maintenance.wiring-failures-isolated", CompletedRestMaintenanceTests.WiringFailuresNeverBreakTheRest),
            Case("field-repair.combat-beats-eligibility", FieldRepairRestrictionTests.CombatBeatsEveryOtherEligibility),
            Case("field-repair.wrecked-rest-only", FieldRepairRestrictionTests.WreckedIsRestOnly),
            Case("field-repair.normal-and-missing-kit-rejected", FieldRepairRestrictionTests.NormalAndMissingKitRejected),
            Case("field-repair.reload-unaffected", FieldRepairRestrictionTests.ReloadPolicyUnchangedByRepairRestriction),
            Case("field-repair.transaction-rejects-wrecked", FieldRepairRestrictionTests.TransactionRejectsWreckedWithoutMutation),
            Case("field-repair.party-combat-authority", FieldRepairRestrictionTests.RuntimeUsesPartyCombatAuthority),
            Case("field-repair.capability-start-and-delivery", FieldRepairRestrictionTests.CapabilityEnforcedAtStartAndDelivery),
            Case("field-repair.command-start-binding", FieldRepairRestrictionTests.DeliveryRequiresCommandStartBinding),
            Case("field-repair.legacy-alias-broken-only", FieldRepairRestrictionTests.LegacyAliasStaysBrokenOnlyDelegate),
            Case("field-repair.no-wrecked-field-text", FieldRepairRestrictionTests.ActiveTextsNeverPromiseWreckedFieldRepair),
            Case("field-repair.quick-clear-route-intact", FieldRepairRestrictionTests.QuickClearRouteStaysCombatUsable),
            Case("deadeye.second-increment-cost-one", DeadeyeSecondIncrementCostsOne),
            Case("deadeye.cost-grows-with-range", DeadeyeCostScalesBeyondFirst),
            Case("deadeye.first-increment-no-spend", DeadeyeFirstIncrementDoesNotSpend),
            Case("deadeye-cost.increment-sets-the-price", DeadeyeCostPolicyTests.TheShotsIncrementSetsThePrice),
            Case("deadeye-cost.arming-is-free-and-happens-once", DeadeyeCostPolicyTests.ArmingIsFreeAndHappensOnce),
            Case("deadeye-cost.true-grit-still-needs-one-grit", DeadeyeCostPolicyTests.TrueGritStillNeedsOneGrit),
            Case("deadeye-cost.one-grit-does-not-buy-a-far-shot", DeadeyeCostPolicyTests.OneGritDoesNotBuyAFarShot),
            Case("deadeye-cost.steady-aim-lowers-the-price", DeadeyeCostPolicyTests.SteadyAimLowersThePrice),
            Case("deadeye-cost.preview-names-defense-and-price", DeadeyeCostPolicyTests.PreviewNamesDefenseAndPrice),
            Case("sword-and-pistol.one-snap-shot", SwordAndPistolTests.OneSnapShot),
            Case("sword-and-pistol.one-reaction", SwordAndPistolTests.OneReaction),
            Case("sword-and-pistol.covered-shots", SwordAndPistolTests.CoveredShots),
            Case("sword-and-pistol.foe-by-foe", SwordAndPistolTests.FoeByFoe),
            Case("graveslinger.preparation-limits", GraveslingerTests.PreparationLimits),
            Case("graveslinger.records-and-expiry", GraveslingerTests.RecordsAndExpiry),
            Case("graveslinger.reload-supply", GraveslingerTests.ReloadSupply),
            Case("graveslinger.later-levels", GraveslingerTests.LaterLevels),
            Case("graveslinger.awareness", GraveslingerTests.Awareness),
            Case("graveslinger.wiring", GraveslingerTests.Wiring),
            Case("signature-deed.catalog-holds-the-paid-deeds", SignatureDeedTests.CatalogHoldsThePaidDeeds),
            Case("signature-deed.one-point-buys-two-uses", SignatureDeedTests.OnePointBuysTwoUses),
            Case("signature-deed.true-grit-first", SignatureDeedTests.TrueGritFirst),
            Case("signature-deed.cheat-death-leaves-one", SignatureDeedTests.CheatDeathLeavesOne),
            Case("signature-deed.deadeye-at-fifty-feet", SignatureDeedTests.DeadeyeAtFiftyFeet),
            Case("signature-deed.taken-once", SignatureDeedTests.TakenOnce),
            Case("signature-deed.round-ends-at-own-turn", SignatureDeedTests.RoundEndsAtOwnTurn),
            Case("signature-deed.every-payment-uses-the-one-price", SignatureDeedTests.EveryPaymentUsesTheOnePrice),
            Case("deadeye-cost.paid-deadeye-keeps-its-two-increments", DeadeyeCostPolicyTests.PaidDeadeyeKeepsItsTwoIncrements),
            Case("deadeye-rearm.classifies-exact-instance-and-lifetime", DeadeyeRearmObservationTests.ClassifiesExactInstanceAndLifetime),
            Case("deadeye-rearm.distinguishes-state-count-and-missing-lifetime", DeadeyeRearmObservationTests.DistinguishesStateCountAndMissingLifetime),
            Case("deadeye-rearm.distinguishes-delivery-refusal-and-inconclusive-order", DeadeyeRearmObservationTests.DistinguishesDeliveryRefusalAndInconclusiveOrder),
            Case("deadeye-rearm.requires-explicit-attribution-beyond-effective-increment", DeadeyeRearmObservationTests.RequiresExplicitAttributionBeyondEffectiveIncrement),
            Case("deadeye-rearm.requires-replacement-before-original-expiry", DeadeyeRearmObservationTests.RequiresReplacementBeforeOriginalExpiry),
            Case("firearm-range.sweeps-every-boundary-of-every-type", FirearmRangeBandPolicyTests.SweepsEveryBoundaryOfEveryType),
            Case("firearm-range.subtracts-each-radius-once", FirearmRangeBandPolicyTests.SubtractsEachRadiusOnce),
            Case("firearm-range.steady-aim-lengthens-one-shots-increment", FirearmRangeBandPolicyTests.SteadyAimLengthensOneShotsIncrement),
            Case("firearm-range.replaces-the-weapons-own-range-in-the-start-radius", FirearmRangeBandPolicyTests.ReplacesTheWeaponsOwnRangeInTheStartRadius),
            Case("firearm-range.each-hand-reaches-with-its-own-weapon", FirearmRangeBandPolicyTests.EachHandReachesWithItsOwnWeapon),
            Case("firearm-range.other-weapons-keep-their-range", FirearmRangeBandPolicyTests.OtherWeaponsKeepTheirRange),
            Case("firearm-range.text-names-the-distance-increment-and-penalty", FirearmRangeBandPolicyTests.TextNamesTheDistanceIncrementAndPenalty),
            Case("deadeye.arming-needs-grit", DeadeyeInsufficientGritFailsAtomic),
            Case("deadeye.context-fail-closed", DeadeyeContextFailsClosed),
            Case("deadeye.blunderbuss-and-invalid-distance", DeadeyeBlunderbussOrdinaryRangeAndInvalidDistance),
            Case("deadeye.invalid-input", DeadeyeInvalidInputRejected),
            Case("dodge.move-exact", GunslingerDodgeMoveExact),
            Case("dodge.prone-exact", GunslingerDodgeProneExact),
            Case("dodge.ranged-only", GunslingerDodgeRequiresRangedTrigger),
            Case("dodge.armor-exact", GunslingerDodgeArmorExact),
            Case("dodge.load-exact", GunslingerDodgeLoadExact),
            Case("dodge.insufficient-atomic", GunslingerDodgeInsufficientAtomic),
            Case("dodge.invalid-input", GunslingerDodgeInvalidInput),
            Case("dodge.already-prone", GunslingerDodgeAlreadyProneRejected),
            Case("quick-clear.standard-exact", QuickClearStandardExact),
            Case("quick-clear.move-exact", QuickClearMoveExact),
            Case("quick-clear.grit-required", QuickClearGritRequired),
            Case("quick-clear.context-fail-closed", QuickClearContextFailsClosed),
            Case("quick-clear.invalid-input", QuickClearInvalidInput),
            Case("nimble.exact-levels", NimbleExactLevels),
            Case("nimble-between-levels", NimbleBetweenLevels),
            Case("nimble-armor-gate", NimbleArmorGate),
            Case("nimble-dexterity-loss", NimbleDexterityLoss),
            Case("nimble-invalid-input", NimbleInvalidInput),
            Case("initiative.positive-grit", GunslingerInitiativePositiveGrit),
            Case("initiative.zero-grit", GunslingerInitiativeZeroGrit),
            Case("initiative.invalid-input", GunslingerInitiativeInvalidInput),
            Case("bonus-feats.exact-levels", BonusFeatsExactLevels),
            Case("bonus-feats.non-levels", BonusFeatsRejectOtherLevels),
            Case("bonus-feats.invalid-levels", BonusFeatsRejectInvalidLevels),
            Case("firearm-crossbow.fighter-group", FirearmCrossbowIsolationTests.EveryFirearmTypeLeavesTheCrossbowGroup),
            Case("firearm-crossbow.category-feats", FirearmCrossbowIsolationTests.CrossbowCategoryFeatsSkipFirearms),
            Case("firearm-crossbow.only-firearms-excluded", FirearmCrossbowIsolationTests.OnlyFirearmsAreExcluded),
            Case("firearm-crossbow.call-of-the-wild-rules", FirearmCrossbowIsolationTests.CallOfTheWildCategoryRulesSkipFirearms),
            Case("firearm-crossbow.any-ranged-weapon", FirearmCrossbowIsolationTests.ZephyrsGiftStillCoversFirearms),
            Case("firearm-followup.point-blank-master", FirearmFollowUpTests.PointBlankMasterCoversTheChosenFirearmOnly),
            Case("firearm-followup.point-blank-master-menu", FirearmFollowUpTests.PointBlankMasterOffersTheWeaponFocusFirearms),
            Case("firearm-followup.point-blank-master-opens", FirearmFollowUpTests.PointBlankMasterOpensForAFirearmSpecialist),
            Case("firearm-followup.ranged-study", FirearmFollowUpTests.RangedStudyGainsOneAlternative),
            Case("firearm-followup.snap-shot-gates", FirearmFollowUpTests.SnapShotRefusesBeforeTheOpportunityIsCounted),
            Case("firearm-followup.snap-shot-reload-order", FirearmFollowUpTests.AReactionReloadsInOrder),
            Case("firearm-followup.extra-discovery", FirearmFollowUpTests.ExtraDiscoveryIsTheExactFeat),
            Case("firearm-followup.holy-halving", FirearmFollowUpTests.HolyHalvingIsShown),
            Case("firearm-followup.damage-explanation", FirearmFollowUpTests.TheBonusOnlyExplainsTheAmount),
            Case("firearm-followup.group-labels", FirearmFollowUpTests.WeaponFocusPlusLabelsSkipFirearmsOnly),
            Case("firearm-followup.inventory-handgun", FirearmFollowUpTests.StoredHandgunsStayHiddenInTheInventory),
            Case("firearm-followup.reload-line", FirearmFollowUpTests.AReloadDrawsNoTargetLine),
            Case("gun-training.exact-levels", GunTrainingExactLevels),
            Case("gun-training.damage-kind", GunTrainingDamageKind),
            Case("gun-training.damage-modifiers", GunTrainingDamageModifiers),
            Case("gun-training.misfire", GunTrainingMisfirePolicy),
            Case("gun-training.invalid", GunTrainingInvalidInputs),
            Case("gun-training.empty-pick-completes", GunslingerDeedFixTests.GunTrainingEmptyPickCompletesTheLevel),
            Case("gun-training.presentation-states-the-policy", GunslingerDeedFixTests.GunTrainingPresentationStatesThePolicy),
            Case("up-close-verdict.correct-cases-pass", UpCloseAndDeadlyCaseVerdictTests.CorrectCasesPass),
            Case("up-close-verdict.failed-consumption-fails-only-consumption", UpCloseAndDeadlyCaseVerdictTests.FailedConsumptionFailsOnlyConsumption),
            Case("up-close-verdict.wrong-damage-fails-only-damage", UpCloseAndDeadlyCaseVerdictTests.WrongDamageFailsOnlyDamage),
            Case("up-close-verdict.observed-miss-is-not-a-hit", UpCloseAndDeadlyCaseVerdictTests.ObservedMissIsNotAHit),
            Case("up-close-verdict.exact-half-of-the-recorded-roll", UpCloseAndDeadlyCaseVerdictTests.ExactHalfOfTheRecordedRoll),
            Case("up-close-verdict.consumption-inside-delivery", UpCloseAndDeadlyCaseVerdictTests.ConsumptionNeedsRemovalInsideDelivery),
            Case("up-close-verdict.cancellation-admitted-and-interrupted", UpCloseAndDeadlyCaseVerdictTests.CancellationNeedsAnAdmittedInterruptedOrder),
            Case("up-close-verdict.retention-needs-positive-evidence", UpCloseAndDeadlyCaseVerdictTests.RetentionNeedsPositiveEvidence),
            Case("up-close-verdict.unarmed-needs-actual-absence", UpCloseAndDeadlyCaseVerdictTests.UnarmedNeedsAnActualAbsence),
            Case("up-close-verdict.recovery-separated-from-charge", UpCloseAndDeadlyCaseVerdictTests.RecoveryIsSeparatedFromTheCharge),
            Case("up-close-verdict.missing-observations-fail", UpCloseAndDeadlyCaseVerdictTests.MissingObservationsFail),
            Case("dead-shot.bab-cadence", DeadShotBabCadence),
            Case("dead-shot.preconditions", DeadShotPreconditionsAtomic),
            Case("dead-shot.hit-dice", DeadShotHitAndDiceAggregation),
            Case("dead-shot.misfire", DeadShotMisfireAggregation),
            Case("dead-shot.critical", DeadShotCriticalAggregation),
            Case("dead-shot.threat-rule", GunslingerDeedFixTests.DeadShotThreatRule),
            Case("dead-shot.confirmation-rule", GunslingerDeedFixTests.DeadShotConfirmationRule),
            Case("dead-shot.confirmation-natural-rolls", GunslingerDeedFixTests.DeadShotNaturalConfirmationRolls),
            Case("dead-shot.confirmation-blocks", GunslingerDeedFixTests.DeadShotConfirmationBlocks),
            Case("dead-shot.lane-keeps-every-check", GunslingerDeedFixTests.DeadShotLaneKeepsEveryConfirmationCheck),
            Case("dead-shot.confirmation-wiring", GunslingerDeedFixTests.DeadShotConfirmationWiring),
            Case("dead-shot.invalid", DeadShotInvalidInputs),
            Case("startling-shot.eligible", StartlingShotEligible),
            Case("startling-shot.preconditions", StartlingShotPreconditionsAtomic),
            Case("startling-shot.invalid", StartlingShotInvalidInputs),
            Case("targeting-head.eligible", TargetingHeadEligible),
            Case("targeting-head.preconditions", TargetingHeadPreconditions),
            Case("targeting-head.hit-rider", TargetingHeadHitRider),
            Case("targeting-head.rider-gates", TargetingHeadRiderGates),
            Case("targeting-head.invalid", TargetingHeadInvalid),
            Case("targeting-torso.threat-range", TargetingTorsoThreatRange),
            Case("targeting-torso.threat-gates", TargetingTorsoThreatGates),
            Case("targeting-torso.threat-invalid", TargetingTorsoThreatInvalid),
            Case("targeting-legs.eligible-rider", TargetingLegsEligibleRider),
            Case("targeting-arms.eligible-rider", TargetingArmsEligibleRider),
            Case("targeting-arms.rider-gates", TargetingArmsRiderGates),
            Case("targeting-legs.rider-gates", TargetingLegsRiderGates),
            Case("targeting-legs.rider-observations", TargetingLegsRiderObservations),
            Case("bleeding-wound.all-choices", BleedingWoundAllChoices),
            Case("bleeding-wound.marker-consumption", BleedingWoundMarkerConsumption),
            Case("bleeding-wound.gates", BleedingWoundGates),
            Case("bleeding-wound.invalid", BleedingWoundInvalid),
            Case("expert-loading.suppresses-broken-misfire", ExpertLoadingSuppressesBrokenMisfire),
            Case("expert-loading.insufficient-grit", ExpertLoadingInsufficientGritFailsClosed),
            Case("expert-loading.exact-gates", ExpertLoadingGatesAreExact),
            Case("expert-loading.invalid", ExpertLoadingInvalidInputFailsClosed),
            Case("lightning-reload.available", LightningReloadAvailableWithoutGritSpend),
            Case("lightning-reload.grit-and-round", LightningReloadRequiresPositiveGritAndRoundAvailability),
            Case("lightning-reload.broken", LightningReloadPreservesEligibleBrokenState),
            Case("lightning-reload.unit-isolation", LightningReloadUnitUseIsIndependent),
            Case("lightning-reload.gates", LightningReloadRejectsStateAndResourceGates),
            Case("lightning-reload.invalid", LightningReloadInvalidInputRejected),
            Case("evasive.positive-grit", EvasivePositiveGritAtLevelFifteen),
            Case("evasive.zero-grit", EvasiveZeroGritRemovesBenefits),
            Case("evasive.level-and-stable", EvasiveLevelGateAndStableState),
            Case("evasive.unit-isolation", EvasiveUnitStateIsIndependent),
            Case("evasive.invalid", EvasiveInvalidInputRejected),
            Case("menacing-shot.eligible", MenacingShotEligibleExactValues),
            Case("menacing-shot.dc", MenacingShotLevelAndWisdomDc),
            Case("menacing-shot.gates", MenacingShotFirearmAndGritGates),
            Case("menacing-shot.radius", MenacingShotLivingRadiusBoundary),
            Case("slingers-luck.saving", SlingersLuckSavingThrowCostAndSecondResult),
            Case("slingers-luck.skill", SlingersLuckSkillCheckCostAndSecondResult),
            Case("slingers-luck.kind-level", SlingersLuckKindAndLevelGates),
            Case("slingers-luck.fixed-cost", SlingersLuckGritGatesAreFixed),
            Case("slingers-luck.marker-duplicate", SlingersLuckMarkerAndDuplicateGates),
            Case("slingers-luck.invalid", SlingersLuckInvalidInputRejected),
            Case("cheat-death.lethal", CheatDeathLethalApplies),
            Case("cheat-death.all-grit", CheatDeathAllGritCosts),
            Case("cheat-death.positive-hp", CheatDeathPositiveHitPointsRejected),
            Case("cheat-death.gates", CheatDeathResourceAndLevelGates),
            Case("cheat-death.target-duplicate", CheatDeathTargetAndDuplicateGates),
            Case("cheat-death.invalid", CheatDeathInvalidInputRejected),
            Case("stunning-shot.eligible", StunningShotEligibleHit),
            Case("stunning-shot.miss-immunity", StunningShotMissAndImmunity),
            Case("stunning-shot.gates", StunningShotResourceAndLevelGates),
            Case("stunning-shot.isolation", StunningShotWeaponAndOwnerIsolation),
            Case("stunning-shot.duplicate", StunningShotDuplicateGate),
            Case("stunning-shot.invalid", StunningShotInvalidInput),
            Case("deaths-shot.critical", DeathsShotCritical),
            Case("deaths-shot.noncritical", DeathsShotNoncritical),
            Case("deaths-shot.gates", DeathsShotGates),
            Case("mysterious-stranger.grit", MysteriousStrangerGrit),
            Case("mysterious-stranger.focused-aim", MysteriousStrangerFocusedAim),
            Case("mysterious-stranger.focused-aim-transactions", MysteriousStrangerFocusedAimTransactions),
            Case("mysterious-stranger.focused-aim-save-compatibility", MysteriousStrangerFocusedAimSaveCompatibility),
            Case("mysterious-stranger.lucky", MysteriousStrangerLucky),
            Case("mysterious-stranger.fortune", MysteriousStrangerFortune),
            Case("mysterious-stranger.clipping-shot", MysteriousStrangerClippingShot),
            Case("playtest-reload.base-actions", ReloadActionsBaseProfiles),
            Case("playtest-reload.rapid-actions", ReloadActionsRapidReload),
            Case("playtest-reload.wrong-choice", ReloadActionsWrongChoice),
            Case("playtest-reload.invalid", ReloadActionsInvalid),
            Case("empty-command.single-brain-supply-transitions", AutomaticSingleAttackSupplyTransitions),
            Case("empty-command.loaded-allows", EmptyCommandLoadedAllows),
            Case("empty-command.unloaded-rejects", EmptyCommandUnloadedRejects),
            Case("empty-command.wrecked-rejects", EmptyCommandWreckedRejects),
            Case("empty-command.auto-queues", EmptyCommandAutoQueuesLegalReload),
            Case("empty-command.ambiguous-rejects", EmptyCommandAmbiguousRejects),
            Case("dependent-feats.attack-kind", DependentFeatAttackKind),
            Case("dependent-feats.damage-kind", DependentFeatDamageKind),
            Case("dependent-feats.critical-kind", DependentFeatCriticalKind),
            Case("dependent-feats.wrong-kind", DependentFeatWrongKind),
            Case("dependent-feats.invalid", DependentFeatInvalid),
            Case("firearm-support.exact-public-boundary",
                FirearmFeatIconTests.OfficialSupportBoundaryIsExact),
            Case("firearm-feat-icons.semantic-publication", FirearmFeatIconTests.NativeStylePublicationIsExact),
            Case("firearm-feat-icons.native-monogram-scope", FirearmFeatIconTests.NativeMonogramScopeIsExact),
            Case("scroll-item-icons.composed-assignment", ScrollItemIconTests.ComposedScrollAssignmentIsExact),
            Case("scroll-item-icons.registered-assets", ScrollItemIconTests.ComposedScrollAssetsAreRegistered),
            Case("scroll-item-icons.catalog-contract", ScrollItemIconTests.CatalogAndRuntimeContractStayAligned),
            Case("scroll-item-icons.reference-dump-readonly", ScrollItemIconTests.NativeScrollReferenceDumpStaysReadonly),
            Case("icon-graph.deep-actions", IconGraphSnapshotTests.DeepActionsAreObservedWithoutRecursion),
            Case("icon-graph.cycles-and-shared-nodes", IconGraphSnapshotTests.CyclesAndSharedNodesRetainTheirEdges),
            Case("icon-graph.foreign-boundary", IconGraphSnapshotTests.ForeignBlueprintGraphsAreNeverTraversed),
            Case("icon-graph.node-budget", IconGraphSnapshotTests.NodeBudgetFailsWithAnExactPath),
            Case("icon-census.exact-control-request", IconGraphSnapshotTests.ControlRequiresExactNoSaveRequest),
            Case("icon-graph.changed-targets", IconGraphSnapshotTests.ReferenceAndTopologyChangesInvalidateSnapshot),
            Case("firearm-feat-icons.runtime-visual-evidence", FirearmFeatIconTests.RuntimeVisualEvidenceIsGuardedAndLive),
            Case("native-racial-actions.exact-39-set", NativeRacialActionIconFixtureTests.ExactConsumerSetIsFixed),
            Case("native-racial-actions.race-set-corruption", NativeRacialActionIconFixtureTests.RaceSetCorruptionIsRejected),
            Case("native-racial-actions.modifier-cache-ownership", NativeRacialActionIconFixtureTests.ModifierCacheOwnershipIsExact),
            Case("native-racial-actions.row-classification", NativeRacialActionIconFixtureTests.RowClassificationIsDerived),
            Case("native-racial-actions.request-case-gating", NativeRacialActionIconFixtureTests.RequestCaseIsNarrowlyAllowlisted),
            Case("native-racial-actions.fixture-dispatch", NativeRacialActionIconFixtureTests.FixtureDispatchAndRestorationAreWired),
            Case("native-racial-actions.control-evidence-evaluation", NativeRacialActionIconFixtureTests.ActionEvidenceEvaluationRequiresRenderedControl),
            Case("native-racial-actions.modifier-cache-cleanup-dispatch", NativeRacialActionIconFixtureTests.ModifierCacheCleanupDispatchIsExact),
            Case("native-racial-actions.existing-cache-preservation", NativeRacialActionIconFixtureTests.ExistingCachePreservationIsExact),
            Case("higher-feat-roots.twelve-combination-plan", FirearmHigherFeatRootsTests.ExactTwelveCombinationPlanIsFixed),
            Case("higher-feat-roots.exact-root-identities", FirearmHigherFeatRootsTests.RootIdentitiesAreExact),
            Case("higher-feat-roots.scenario-wiring", FirearmHigherFeatRootsTests.ScenarioWiringIsComplete),
            Case("higher-feat-roots.cancellation-evidence-evaluation", FirearmHigherFeatRootsTests.CancellationEvidenceEvaluationIsExact),
            Case("higher-feat-roots.committed-parameter-evaluation", FirearmHigherFeatRootsTests.CommittedParameterEvaluationRejectsWrapperSubstitution),
            Case("third-playtest.native-parent-only", ThirdPlaytestNativeParentOnly),
            Case("third-playtest.native-icon-guard", ThirdPlaytestNativeIconGuard),
            Case("third-playtest.firearm-parameter-menu", ThirdPlaytestFirearmParameterMenu),
            Case("third-playtest.legacy-wrapper-hidden", ThirdPlaytestLegacyWrapperHidden),
            Case("third-playtest.reload-one-public", ThirdPlaytestReloadOnePublic),
            Case("third-playtest.reload-dynamic-action", ThirdPlaytestReloadDynamicAction),
            Case("third-playtest.dodge-no-prone", ThirdPlaytestDodgeNoProne),
            Case("third-playtest.dodge-one-round-two-ac", ThirdPlaytestDodgeOneRoundTwoAc),
            Case("gunslingers-dodge.one-round-two-ac", GunslingerDodgeExpiryTests.TwoArmorClassForExactlyOneRound),
            Case("gunslingers-dodge.expiry-clocks", GunslingerDodgeExpiryTests.EitherNativeClockEndsIt),
            Case("loader-compat.frame-record.alignment", FrameRecordTests.NamesTheFrameThatWasSlow),
            Case("loader-compat.frame-record.missed", FrameRecordTests.FlagsWhatItMissed),
            Case("loader-compat.long-walk.end-of-window", FrameRecordTests.ATimedWindowKeepsTheFrameThatCrossesItsEnd),
            Case("loader-compat.long-walk.scene-at-its-ends", FrameRecordTests.ATimedWindowReadsTheSceneAtItsOwnEnds),
            Case("loader-compat.long-walk.validity", FrameRecordTests.ALongWalkNeedsEveryFrameBuffAndStep),
            Case("third-playtest.grit-shared-ui", ThirdPlaytestGritSharedUi),
            Case("third-playtest.empty-command-preconstruction", ThirdPlaytestEmptyPreconstruction),
            Case("fourth-playtest.overhaul-maintenance", FourthPlaytestOverhaulMaintenance),
            Case("fourth-playtest.condition-presentation", FourthPlaytestConditionPresentation),
            Case("fifth-playtest.item-visual-model", FifthPlaytestItemVisualModel),
            Case("fifth-playtest.audible-shot-emitter", FifthPlaytestAudibleShotEmitter),
            Case("native-rig.runtime-capability", NativeRigRuntimeCapability),
            Case("native-rig.readiness-fails-closed", NativeRigReadinessFailsClosed),
            Case("native-rig.observer-guarded", NativeRigObserverGuarded),
            Case("native-rig.calibration-session", NativeRigCalibrationSession),
            Case("native-rig.calibration-export", NativeRigCalibrationExport),
            Case("native-rig.animation-allowlist", NativeRigAnimationAllowlist),
            Case("native-rig.calibration-native-refresh", NativeRigCalibrationNativeRefresh),
            Case("native-rig.musket-candidate", NativeRigMusketCandidate),
            Case("native-rig.long-gun-candidates", NativeRigLongGunCandidates),
            Case("native-rig.short-gun-candidates", NativeRigShortGunCandidates),
            Case("native-rig.obsolete-scan-retired", NativeRigObsoleteScanRetired),
            Case("native-rig.holster-hidden-exact", NativeRigHolsterHiddenExact),
            Case("native-rig.visibility-repair", NativeRigVisibilityRepair),
            Case("true-grit.catalog", TrueGritCatalogExact),
            Case("true-grit.catalog-deeds-distinct", TrueGritPairUniqueness),
            Case("true-grit.one-cost", TrueGritOneCostBoundary),
            Case("true-grit.native-check-cost", GunslingerDeedFixTests.TrueGritNativeCheckCost),
            Case("harness.completed-png-read-once", HarnessEvidenceTests.CompletedPngIsReadOnce),
            Case("favored-class.permission-graph-seam-test-only", HarnessEvidenceTests.PermissionGraphSeamIsTestOnly),
            Case("true-grit.two-cost", TrueGritTwoCostReduction),
            Case("true-grit.positive-gate", TrueGritPositiveGateRemoval),
            Case("true-grit.variable-cheat-death", TrueGritVariableAndCheatDeath),
            Case("true-grit.unselected-isolation", TrueGritUnselectedIsolation),
            Case("true-grit.invalid", TrueGritInvalidInput),
            Case("menacing-shot.atomic", MenacingShotRejectionsAreAtomic),
            Case("menacing-shot.invalid", MenacingShotInvalidInputRejected),
            Case("pistol-whip.handedness", PistolWhipHandednessExact),
            Case("pistol-whip.context", PistolWhipContextFailsClosed),
            Case("pistol-whip.insufficient", PistolWhipInsufficientAtomic),
            Case("pistol-whip.invalid-input", PistolWhipInvalidInput),
            Case("stop-bleeding.eligible", StopBleedingEligible),
            Case("stop-bleeding.context", StopBleedingContextFailsClosed),
            Case("stop-bleeding.atomic", StopBleedingRejectionsAtomic),
            Case("stop-bleeding.invalid-input", StopBleedingInvalidInput),
            Case("valid.early-musket", ValidEarlyMusket),
            Case("factory.early-musket-fresh-instances", FactoryEarlyMusketFreshInstances),
            Case("factory.early-musket-canonical-equality", FactoryEarlyMusketCanonicalEquality),
            Case("factory.early-pistol-fresh-instances", FactoryEarlyPistolFreshInstances),
            Case("factory.early-pistol-canonical-equality", FactoryEarlyPistolCanonicalEquality),
            Case("factory.early-blunderbuss-fresh-instances", FactoryEarlyBlunderbussFreshInstances),
            Case("factory.early-blunderbuss-ordinary-range", FactoryEarlyBlunderbussOrdinaryRange),
            Case("factory.early-blunderbuss-fixed-range-accessible", FactoryEarlyBlunderbussFixedRangeAccessible),
            Case("catalog.pistol-exact", CatalogPistolExact),
            Case("catalog.musket-exact", CatalogMusketExact),
            Case("catalog.blunderbuss-exact", CatalogBlunderbussExact),
            Case("catalog.factories-fresh", CatalogFactoriesAreFresh),
            Case("catalog.blunderbuss-dual-mode-fireable", CatalogBlunderbussDualModeFireable),
            Case("catalog.handedness-rejected", CatalogHandednessMismatchRejected),
            Case("catalog.format", CatalogFormattingDeterministic),
            Case("scatter.plan-empty", ScatterPlanEmpty),
            Case("scatter.distance-missing-rejected", ScatterDistanceMissingRejected),
            Case("scatter.distance-exact-conversion", ScatterDistanceExactConversion),
            Case("scatter.distance-pnp-blunderbuss-authority", ScatterDistancePnPBlunderbussAuthority),
            Case("scatter.distance-nonscatter-rejected", ScatterDistanceNonScatterRejected),
            Case("scatter.distance-step-rejected", ScatterDistanceStepRejected),
            Case("scatter.distance-bounds-rejected", ScatterDistanceBoundsRejected),
            Case("scatter.plan-singleton", ScatterPlanSingleton),
            Case("scatter.plan-filter-outside-wielder", ScatterPlanFiltersOutsideAndWielder),
            Case("scatter.plan-dedupe-reference", ScatterPlanDeduplicatesReference),
            Case("scatter.plan-preserve-value-equal", ScatterPlanDoesNotDeduplicateValueEquality),
            Case("scatter.plan-stable-order", ScatterPlanStableOrder),
            Case("scatter.plan-unknown-fails-closed", ScatterPlanUnknownGeometryFailsClosed),
            Case("scatter.plan-null-candidate", ScatterPlanNullCandidateRejected),
            Case("scatter.candidate-value-unit", ScatterCandidateValueUnitRejected),
            Case("scatter.candidate-invalid-distance", ScatterCandidateInvalidDistanceRejected),
            Case("scatter.volley-empty", ScatterVolleyEmpty),
            Case("scatter.volley-separate-rolls", ScatterVolleySeparateRolls),
            Case("scatter.volley-all-misfire", ScatterVolleyAllMisfire),
            Case("scatter.volley-some-misfire", ScatterVolleySomeMisfire),
            Case("scatter.volley-critical-counts", ScatterVolleyCriticalCounts),
            Case("scatter.volley-damage-exclusions", ScatterVolleyDamageExclusions),
            Case("scatter.volley-nonscatter-rejected", ScatterVolleyNonScatterRejected),
            Case("scatter.volley-missing-roll-rejected", ScatterVolleyMissingRollRejected),
            Case("scatter.volley-duplicate-roll-rejected", ScatterVolleyDuplicateRollRejected),
            Case("scatter.volley-unplanned-roll-rejected", ScatterVolleyUnplannedRollRejected),
            Case("scatter.discharge-zero-targets-once", ScatterDischargeZeroTargetsOnce),
            Case("scatter.discharge-one-target-once", ScatterDischargeOneTargetOnce),
            Case("scatter.discharge-many-targets-once", ScatterDischargeManyTargetsOnce),
            Case("scatter.discharge-prerequisite-rejection", ScatterDischargePrerequisiteRejection),
            Case("scatter.discharge-empty", ScatterDischargeEmpty),
            Case("scatter.discharge-wrecked", ScatterDischargeWrecked),
            Case("scatter.discharge-nonscatter-rejected", ScatterDischargeNonScatterRejected),
            Case("scatter.explosion-triple", ScatterExplosionTriple),
            Case("scatter.explosion-partial-misfire-rejected", ScatterExplosionPartialMisfireRejected),
            Case("scatter.explosion-empty-volley-rejected", ScatterExplosionEmptyVolleyRejected),
            Case("scatter.explosion-none", ScatterExplosionNone),
            Case("scatter.explosion-ordinary-single", ScatterExplosionOrdinarySingle),
            Case("scatter.explosion-ordinary-volley-rejected", ScatterExplosionOrdinaryVolleyRejected),
            Case("capacity.reload-empty-to-full", CapacityReloadEmptyToFull),
            Case("capacity.reload-partial-top-up", CapacityReloadPartialTopUp),
            Case("capacity.reload-full-rejected", CapacityReloadFullRejected),
            Case("capacity.reload-insufficient-atomic", CapacityReloadInsufficientAtomic),
            Case("capacity.reload-mixed-ammunition-rejected", CapacityReloadMixedAmmunitionRejected),
            Case("capacity.reload-write-failure-rolls-back", CapacityReloadWriteFailureRollsBackBatch),
            Case("capacity.policy-partial-available", CapacityPolicyPartialAvailable),
            Case("capacity.policy-full-rejected", CapacityPolicyFullRejected),
            Case("advanced.factory-rifle-exact", AdvancedFactoryRifleExact),
            Case("advanced.factory-revolver-exact", AdvancedFactoryRevolverExact),
            Case("advanced.catalog-rifle-exact", AdvancedCatalogRifleExact),
            Case("advanced.catalog-revolver-exact", AdvancedCatalogRevolverExact),
            Case("expanded-summoning.inherited-template.policy-matches-retained-donor-graphs", InheritedTemplatePolicyTests.PolicyMatchesTheRetainedDonorGraphs),
            Case("expanded-summoning.inherited-template.same-creature-differs-by-placement", InheritedTemplatePolicyTests.TheSameCreatureDiffersByPlacement),
            Case("expanded-summoning.inherited-template.correct-graph-passes-redundancy-listed", InheritedTemplatePolicyTests.ACorrectGraphPassesAndRedundancyIsListed),
            Case("expanded-summoning.inherited-template.stale-creature-list-rejected", InheritedTemplatePolicyTests.TheStaleCreatureListIsRejected),
            Case("expanded-summoning.inherited-template.named-false-passes-caught", InheritedTemplatePolicyTests.EveryNamedFalsePassIsCaught),
            Case("expanded-summoning.inherited-template.rule-rejects-missing-identities", InheritedTemplatePolicyTests.TheRuleRejectsMissingIdentities),
            Case("expanded-summoning.inherited-template.production-donor-checked-independently", InheritedTemplatePolicyTests.TheProductionDonorIsCheckedIndependently),
            Case("expanded-summoning.inherited-template.missing-alternate-family-reported", InheritedTemplatePolicyTests.AMissingAlternateFamilyIsReportedPerChild),
            Case("expanded-summoning.inherited-template.donor-receipts-see-mutations", InheritedTemplatePolicyTests.DonorReceiptsSeeMutations),
            Case("expanded-summoning.inherited-template.branches-paired-redundancy-explicit", InheritedTemplatePolicyTests.BranchesArePairedAndRedundancyIsExplicit),
            Case("expanded-summoning.inherited-template.source-debit-exact", InheritedTemplateCastContractTests.SourceDebitIsExact),
            Case("expanded-summoning.inherited-template.quantity-expression-exact", InheritedTemplateCastContractTests.QuantityExpressionIsExact),
            Case("expanded-summoning.inherited-template.duration-exact", InheritedTemplateCastContractTests.DurationIsExact),
            Case("expanded-summoning.inherited-template.template-smite-sets-exact", InheritedTemplateCastContractTests.TemplateAndSmiteSetsAreExact),
            Case("expanded-summoning.inherited-template.extra-alternate-children-rejected", InheritedTemplateCastContractTests.ExtraAlternateChildrenAreRejected),
            Case("expanded-summoning.inherited-template.deliberate-template-independent", InheritedTemplateCastContractTests.DeliberateTemplateIsIndependent),
            Case("expanded-summoning.inherited-template.cast-controlled-quantity", InheritedCastWindowContractTests.ControlledQuantityIsProvedByTheRoll),
            Case("expanded-summoning.inherited-template.cast-class-rank-duration", InheritedCastWindowContractTests.ClassRankDurationIsExact),
            Case("expanded-summoning.inherited-template.cast-donor-window", InheritedCastWindowContractTests.DonorsAreUnchangedAcrossTheCasts),
            Case("expanded-summoning.inherited-template.tier-one-current-catalogs-withhold", InheritedTierOnePublicationTests.CurrentCatalogsWithholdWithExactReplacements),
            Case("expanded-summoning.inherited-template.tier-one-replacement-ambiguity", InheritedTierOnePublicationTests.AmbiguousOrWrongReplacementsAreNeverComplete),
            Case("expanded-summoning.inherited-template.tier-one-exposure-follows-expectation", InheritedTierOnePublicationTests.ExposureFollowsTheExpectation),
            Case("expanded-summoning.inherited-template.tier-one-required-replacement-rows", InheritedTierOnePublicationTests.RequiredReplacementsAreExactRows),
            Case("expanded-summoning.inherited-template.tier-one-component-changes-rejected", InheritedTierOnePublicationTests.ComponentChangesAreRejected),
            Case("expanded-summoning.inherited-template.tier-one-preserved-child-proved", InheritedTierOnePublicationTests.PreservedChildIsProvedEvenWhenWithheld),
            Case("double-barrel-family.stats-match-the-table", DoubleBarrelFamilyTests.StatsMatchTheTable),
            Case("double-barrel-family.every-list-names-its-kinds", DoubleBarrelFamilyTests.EveryListNamesItsKinds),
            Case("double-barrel-family.optional-lists-get-both-kinds", DoubleBarrelFamilyTests.OptionalListsGetBothKinds),
            Case("double-barrel-family.training-exact-or-by-hand", DoubleBarrelFamilyTests.TrainingIsExactOrByHand),
            Case("double-barrel-family.only-an-exhausted-pick", DoubleBarrelFamilyTests.OnlyAnExhaustedPickIsMadeUp),
            Case("fire-both.refused-before-anything-is-spent", FireBothTests.RefusedBeforeAnythingIsSpent),
            Case("fire-both.one-infused-shot-each-round", FireBothTests.OneInfusedShotEachRound),
            Case("fire-both.two-misfires-settle-once", FireBothTests.TwoMisfiresSettleOnce),
            Case("double-barrel-attack.second-infused-round-stays", FireBothTests.ASecondInfusedRoundStaysInItsBarrel),
            Case("double-barrel-shops.follow-the-other-firearms", FireBothTests.ShopsFollowTheOtherFirearms),
            Case("double-barrel-state.tokens-round-trip", DoubleBarrelStateTests.TokensRoundTripAndReleasedOnesStay),
            Case("double-barrel-state.order-and-selection", DoubleBarrelStateTests.OrderAndSelection),
            Case("double-barrel-state.one-shared-condition", DoubleBarrelStateTests.OneSharedCondition),
            Case("double-barrel-state.one-round-per-reload", DoubleBarrelStateTests.OneRoundForOneReload),
            Case("double-barrel-state.unreadable-records-are-kept", DoubleBarrelStateTests.UnreadableRecordsAreKept),
            Case("double-barrel-state.only-early-doubles-hold-two", DoubleBarrelStateTests.OnlyTheEarlyDoublesHoldTwo),
            Case("firearm-capacity.durable-capacity-matches-tokens", FirearmCapacityContainmentTests.DurableCapacityMatchesTheRegisteredTokens),
            Case("firearm-capacity.production-catalog-contained", FirearmCapacityContainmentTests.ProductionCatalogIsContained),
            Case("firearm-capacity.unrepresentable-capacity-refused", FirearmCapacityContainmentTests.UnrepresentableCapacityIsRefused),
            Case("firearm-proficiency-scope.presentations-grant-one-scope", FirearmProficiencyScopeRulesTests.EachPresentationGrantsOneScope),
            Case("firearm-proficiency-scope.obsolete-scopes-reconciled", FirearmProficiencyScopeRulesTests.ObsoleteModScopesAreReconciled),
            Case("firearm-proficiency-scope.legacy-wrapper-keeps-full", FirearmProficiencyScopeRulesTests.LegacyWrapperKeepsFullProficiency),
            Case("advanced.factories-fresh", AdvancedFactoriesFresh),
            Case("capacity.tokens-six-round-complete", CapacityTokensSixRoundComplete),
            Case("capacity.tokens-round-trip", CapacityTokensRoundTrip),
            Case("capacity.tokens-legacy-stable", CapacityTokensLegacyStable),
            Case("capacity.tokens-invalid-capacity", CapacityTokensInvalidCapacity),
            Case("advanced.misfire-normal-preserves-rounds", AdvancedMisfireNormalPreservesRounds),
            Case("advanced.misfire-broken-no-explosion", AdvancedMisfireBrokenNoExplosion),
            Case("capacity.early-broken-misfire-wrecks", CapacityEarlyBrokenMisfireWrecks),
            Case("capacity.vault-six-round-restart", CapacityVaultSixRoundRestart),
            Case("capacity.vault-two-item-isolation", CapacityVaultTwoItemIsolation),
            Case("capacity.repeated-discharge-isolated", CapacityRepeatedDischargeIsolated),
            Case("valid.early-pistol", ValidEarlyPistol),
            Case("valid.early-blunderbuss", ValidEarlyBlunderbuss),
            Case("valid.advanced-pistol", ValidAdvancedPistol),
            Case("valid.advanced-rifle", ValidAdvancedRifle),
            Case("valid.advanced-revolver", ValidAdvancedRevolver),
            Case("equality.firearm-definition", FirearmDefinitionValueEquality),
            Case("equality.reload-profile", ReloadProfileValueEquality),
            Case("equality.different-definition", DifferentDefinitionsAreNotEqual),
            Case("equality.different-misfire-burst", DifferentMisfireBurstDefinitionsAreNotEqual),
            Case("format.deterministic", DeterministicFormatting),
            Case("invalid.unknown-era", InvalidUnknownEra),
            Case("invalid.undefined-era", InvalidUndefinedEra),
            Case("invalid.unknown-kind", InvalidUnknownKind),
            Case("invalid.undefined-kind", InvalidUndefinedKind),
            Case("invalid.capacity-zero", InvalidCapacityZero),
            Case("invalid.capacity-too-large", InvalidCapacityTooLarge),
            Case("invalid.range-too-small", InvalidRangeTooSmall),
            Case("invalid.range-not-five-foot-step", InvalidRangeNotFiveFootStep),
            Case("invalid.range-too-large", InvalidRangeTooLarge),
            Case("invalid.misfire-zero", InvalidMisfireZero),
            Case("invalid.misfire-too-large", InvalidMisfireTooLarge),
            Case("invalid.misfire-burst-too-small", InvalidMisfireBurstTooSmall),
            Case("invalid.misfire-burst-not-five-foot-step", InvalidMisfireBurstNotFiveFootStep),
            Case("invalid.misfire-burst-too-large", InvalidMisfireBurstTooLarge),
            Case("invalid.null-reload", InvalidNullReload),
            Case("invalid.reload-unknown-action", InvalidReloadUnknownAction),
            Case("invalid.reload-undefined-action", InvalidReloadUndefinedAction),
            Case("invalid.reload-zero-rounds", InvalidReloadZeroRounds),
            Case("invalid.reload-too-many-rounds", InvalidReloadTooManyRounds),
            Case("invalid.reload-exceeds-capacity", InvalidReloadExceedsCapacity),
            Case("invalid.scatter-non-blunderbuss", InvalidScatterNonBlunderbuss),
            Case("invalid.blunderbuss-without-scatter", InvalidBlunderbussWithoutScatter),
            Case("invalid.advanced-musket", InvalidAdvancedMusket),
            Case("invalid.advanced-blunderbuss", InvalidAdvancedBlunderbuss),
            Case("invalid.early-rifle", InvalidEarlyRifle),
            Case("invalid.early-revolver", InvalidEarlyRevolver),
            Case("invalid.revolver-capacity-one", InvalidRevolverCapacityOne),
            Case("invalid.early-pistol-wrong-reload", InvalidEarlyPistolWrongReload),
            Case("invalid.early-musket-wrong-reload", InvalidEarlyMusketWrongReload),
            Case("invalid.early-blunderbuss-wrong-reload", InvalidEarlyBlunderbussWrongReload),
            Case("invalid.advanced-wrong-reload", InvalidAdvancedWrongReload),
            Case("ammo.snapshot.valid", AmmunitionSnapshotValid),
            Case("ammo.snapshot.capture", AmmunitionSnapshotCapture),
            Case("ammo.snapshot.value-equality", AmmunitionSnapshotValueEquality),
            Case("ammo.snapshot.format", AmmunitionSnapshotFormat),
            Case("ammo.snapshot.negative-powder", AmmunitionSnapshotNegativePowderRejected),
            Case("ammo.snapshot.negative-ball", AmmunitionSnapshotNegativeBallRejected),
            Case("ammo.snapshot.unknown-component", AmmunitionSnapshotUnknownComponentRejected),
            Case("ammo.snapshot.null-inventory", AmmunitionSnapshotNullInventoryRejected),
            Case("ammo.snapshot.negative-store-count", AmmunitionSnapshotNegativeStoreCountRejected),
            Case("ammo.transaction.success", AmmunitionTransactionSuccess),
            Case("ammo.transaction.multiple-success", AmmunitionTransactionMultipleCounts),
            Case("ammo.transaction.missing-powder", AmmunitionTransactionMissingPowder),
            Case("ammo.transaction.missing-ball", AmmunitionTransactionMissingBall),
            Case("ammo.transaction.empty", AmmunitionTransactionEmpty),
            Case("ammo.transaction.null-inventory", AmmunitionTransactionNullInventoryRejected),
            Case("ammo.transaction.first-remove-failure-rolls-back", AmmunitionTransactionFirstRemoveFailureRollsBack),
            Case("ammo.transaction.second-remove-failure-rolls-back", AmmunitionTransactionSecondRemoveFailureRollsBack),
            Case("ammo.transaction.after-mutation-failure-rolls-back", AmmunitionTransactionAfterMutationFailureRollsBack),
            Case("ammo.transaction.verification-failure-rolls-back", AmmunitionTransactionVerificationFailureRollsBack),
            Case("ammo.transaction.rollback-failure-surfaced", AmmunitionTransactionRollbackFailureSurfaced),
            Case("ammo.result.success-validation", AmmunitionResultSuccessValidation),
            Case("ammo.result.insufficient-validation", AmmunitionResultInsufficientValidation),
            Case("ammo.result.unknown-status", AmmunitionResultUnknownStatusRejected),
            Case("ammo.result.null-snapshots", AmmunitionResultNullSnapshotsRejected),
            Case("ammo.result.format", AmmunitionResultFormat),
            Case("reload.transaction.success", ReloadTransactionSuccess),
            Case("reload.transaction.already-loaded", ReloadTransactionAlreadyLoaded),
            Case("reload.transaction.broken-loads", ReloadTransactionBroken),
            Case("reload.transaction.loaded-broken-already-loaded", ReloadTransactionLoadedBrokenAlreadyLoaded),
            Case("reload.transaction.wrecked", ReloadTransactionWrecked),
            Case("reload.transaction.missing-powder", ReloadTransactionMissingPowder),
            Case("reload.transaction.missing-ball", ReloadTransactionMissingBall),
            Case("reload.transaction.null-state-store", ReloadTransactionNullStateStore),
            Case("reload.transaction.null-inventory", ReloadTransactionNullInventory),
            Case("reload.transaction.null-rules", ReloadTransactionNullRules),
            Case("reload.transaction.null-ammunition", ReloadTransactionNullAmmunition),
            Case("reload.transaction.null-state", ReloadTransactionNullState),
            Case("reload.transaction.incompatible-ammunition", ReloadTransactionIncompatibleAmmunition),
            Case("reload.transaction.state-write-failure-restores-inventory", ReloadTransactionStateWriteFailureRestoresInventory),
            Case("reload.transaction.post-state-mutation-failure-restores-both", ReloadTransactionPostStateMutationFailureRestoresBoth),
            Case("reload.transaction.state-rollback-failure-surfaced", ReloadTransactionStateRollbackFailureSurfaced),
            Case("reload.transaction.inventory-rollback-failure-surfaced", ReloadTransactionInventoryRollbackFailureSurfaced),
            Case("reload.result.success-validation", ReloadResultSuccessValidation),
            Case("reload.result.success-broken-validation", ReloadResultSuccessBrokenValidation),
            Case("reload.result.rejected-validation", ReloadResultRejectedValidation),
            Case("reload.result.unknown-status", ReloadResultUnknownStatus),
            Case("reload.result.null-values", ReloadResultNullValues),
            Case("reload.result.format", ReloadResultFormat),
            Case("gunsmith-kit.snapshot.valid", GunsmithKitSnapshotValid),
            Case("gunsmith-kit.snapshot.capture", GunsmithKitSnapshotCapture),
            Case("gunsmith-kit.snapshot.equality", GunsmithKitSnapshotEquality),
            Case("gunsmith-kit.snapshot.format", GunsmithKitSnapshotFormat),
            Case("gunsmith-kit.snapshot.negative", GunsmithKitSnapshotNegativeRejected),
            Case("gunsmith-kit.snapshot.null-inventory", GunsmithKitSnapshotNullInventoryRejected),
            Case("gunsmith-kit.snapshot.negative-store-count", GunsmithKitSnapshotNegativeStoreCountRejected),
            Case("repair.transaction.success", RepairTransactionSuccess),
            Case("repair.transaction.normal-rejected", RepairTransactionNormalRejected),
            Case("repair.transaction.wrecked-to-normal", RepairTransactionWreckedToNormal),
            Case("repair.transaction.loaded-single-shot-success", RepairTransactionLoadedSingleShotSuccess),
            Case("repair.transaction.loaded-multi-round-success", RepairTransactionLoadedMultiRoundSuccess),
            Case("repair.transaction.missing-kit", RepairTransactionMissingKit),
            Case("repair.transaction.null-state-store", RepairTransactionNullStateStore),
            Case("repair.transaction.null-inventory", RepairTransactionNullInventory),
            Case("repair.transaction.null-state", RepairTransactionNullState),
            Case("repair.transaction.state-write-failure-leaves-inventory", RepairTransactionStateWriteFailureLeavesInventory),
            Case("repair.transaction.post-state-mutation-failure-restores-both", RepairTransactionPostStateMutationFailureRestoresBoth),
            Case("repair.transaction.verification-failure-restores-loaded-state", RepairTransactionVerificationFailureRestoresLoadedState),
            Case("repair.transaction.state-rollback-failure-surfaced", RepairTransactionStateRollbackFailureSurfaced),
            Case("repair.transaction.repeated-cycles-reuse-tool", RepairTransactionRepeatedCyclesReuseTool),
            Case("repair.transaction.external-tool-drift-fails-closed", RepairTransactionExternalToolDriftFailsClosed),
            Case("repair.result.success", RepairResultSuccess),
            Case("repair.result.rejected", RepairResultRejected),
            Case("repair.result.unknown-status", RepairResultUnknownStatus),
            Case("repair.presentation.loaded-permitted", RepairPlayerFacingTextPermitsLoaded),
            Case("repair.runtime-result.success", RepairRuntimeResultSuccess),
            Case("repair.runtime-result.identity-mismatch", RepairRuntimeResultIdentityMismatch),
            Case("repair.runtime-result.revision-mismatch", RepairRuntimeResultRevisionMismatch),
            Case("unified-repair.ability-contract", UnifiedFirearmRepairTests.UnifiedRepairAbilityContract),
            Case("unified-repair.effective-icon", UnifiedFirearmRepairTests.UnifiedRepairEffectiveIconPreserved),
            Case("unified-repair.gunsmithing-grant", UnifiedFirearmRepairTests.UnifiedGunsmithingGrantContract),
            Case("unified-repair.legacy-alias", UnifiedFirearmRepairTests.UnifiedLegacyOverhaulAliasContract),
            Case("unified-repair.vendor-retirement", UnifiedFirearmRepairTests.UnifiedVendorRetirementContract),
            Case("unified-repair.manifest-compatibility", UnifiedFirearmRepairTests.UnifiedManifestCompatibilityContract),
            Case("unified-repair.kit-item-text", UnifiedFirearmRepairTests.UnifiedKitItemTextContract),
            Case("unified-repair.vendor-stock-cleanup", UnifiedFirearmRepairTests.UnifiedVendorStockCleanupContract),
            Case("retired-loot.untouched-reward-removed", RetiredLootReconciliationTests.UntouchedGeneratedRewardIsRemovedOnce),
            Case("retired-loot.claimed-returned-retained", RetiredLootReconciliationTests.ClaimedAndReturnedCopyIsRetained),
            Case("retired-loot.missing-history-retained", RetiredLootReconciliationTests.MissingKnownHistoryRetainsEveryCopy),
            Case("retired-loot.unrelated-items-preserved", RetiredLootReconciliationTests.UnrelatedItemsInTheContainerArePreserved),
            Case("retired-loot.mixed-exact-instance", RetiredLootReconciliationTests.MixedCopiesRemoveOnlyTheExactUntouchedReward),
            Case("retired-loot.claimed-fresh-provenance", RetiredLootReconciliationTests.ClaimedFreshAndProvenanceBoundaries),
            Case("relocated-loot.fresh-lair-body-only", RelocatedLootReconciliationTests.FreshLairIssuesTheForkOnTheBodyOnly),
            Case("relocated-loot.untouched-stays-in-pile", RelocatedLootReconciliationTests.UntouchedForkStaysInTheGeneratedPile),
            Case("relocated-loot.taken-not-duplicated", RelocatedLootReconciliationTests.TakenForkIsNotDuplicatedOnTheBody),
            Case("relocated-loot.pre-placement-lair-one-fork", RelocatedLootReconciliationTests.LairGeneratedBeforeTheHodagPlacementReceivesOneFork),
            Case("relocated-loot.missing-history-no-duplicate", RelocatedLootReconciliationTests.MissingOrUnreadableHistoryNeverDuplicates),
            Case("relocated-loot.record-exact", RelocatedLootReconciliationTests.RelocationRecordIsExact),
            Case("retired-vendor-history.fresh-table-no-retired-stock", RetiredVendorHistoryTests.FreshTablePublishesNoRetiredStock),
            Case("retired-vendor-history.ambiguous-copy-preserved", RetiredVendorHistoryTests.AmbiguousSingleCopyIsPreserved),
            Case("retired-vendor-history.purchased-not-replenished", RetiredVendorHistoryTests.PurchasedOriginalIsNotReplenished),
            Case("retired-vendor-history.multiple-copies-stable", RetiredVendorHistoryTests.MultipleMatchingCopiesArePreservedAcrossRepeats),
            Case("retired-vendor-history.missing-history-preserved", RetiredVendorHistoryTests.MissingHistoryIsPreserved),
            Case("retired-vendor-history.native-outside-pairs-intact", RetiredVendorHistoryTests.NativeReconciliationOutsideRetiredPairsIsIntact),
            Case("retired-vendor-history.partial-publication-excess", RetiredVendorHistoryTests.PartialPublicationLowersOnlyTheExcess),
            Case("retired-vendor-stock.table-absence-zero-rows", RetiredVendorStockPolicyTests.TableAbsenceAcceptsZeroRows),
            Case("retired-vendor-stock.table-absence-one-row-rejected", RetiredVendorStockPolicyTests.TableAbsenceRejectsOneLeftoverRow),
            Case("retired-vendor-stock.table-absence-many-rows-rejected", RetiredVendorStockPolicyTests.TableAbsenceRejectsManyLeftoverRows),
            Case("retired-vendor-stock.table-absence-negative-rejected", RetiredVendorStockPolicyTests.TableAbsenceRejectsNegativeRows),
            Case("retired-vendor-stock.sweep-single-retired-item", RetiredVendorStockPolicyTests.SweepSelectsSingleRetiredItem),
            Case("retired-vendor-stock.sweep-many-retired-items", RetiredVendorStockPolicyTests.SweepSelectsManyRetiredItemsOfBothIdentities),
            Case("retired-vendor-stock.sweep-never-selects-unrelated", RetiredVendorStockPolicyTests.SweepNeverSelectsUnrelatedOrToolStock),
            Case("retired-vendor-stock.sweep-protects-player-inventory", RetiredVendorStockPolicyTests.SweepProtectsPlayerInventoryEvenWithRetiredKits),
            Case("retired-vendor-stock.sweep-clean-stock-selects-nothing", RetiredVendorStockPolicyTests.SweepOnCleanStockSelectsNothing),
            Case("retired-vendor-stock.sweep-null-inputs-rejected", RetiredVendorStockPolicyTests.SweepRejectsNullInputs),
            Case("retired-vendor-stock.sweep-description", RetiredVendorStockPolicyTests.SweepDescriptionNamesVendorAndCounts),
            Case("maintenance.fixture-pass", MaintenanceFixturePass),
            Case("maintenance.overhaul-removed-rejected", MaintenanceRemovedOverhaulStageRejected),
            Case("maintenance.repair-pass", MaintenanceRepairPass),
            Case("maintenance.loop-pass", MaintenanceLoopPass),
            Case("maintenance.second-item-mutation-fails", MaintenanceSecondItemMutationFails),
            Case("maintenance.tool-spending-fails", MaintenanceToolSpendingFails),
            Case("maintenance.fault-delta-fails", MaintenanceFaultDeltaFails),
            Case("maintenance.duplicate-delta-fails", MaintenanceDuplicateDeltaFails),
            Case("maintenance.identity-change-fails", MaintenanceIdentityChangeFails),
            Case("maintenance.session-lifecycle", MaintenanceSessionLifecycle),
            Case("maintenance.report-format", MaintenanceReportFormat),
            Case("discharge.loaded-normal", DischargeLoadedNormal),
            Case("discharge.loaded-broken", DischargeLoadedBroken),
            Case("discharge.multiple-rounds", DischargeMultipleRounds),
            Case("discharge.empty-normal", DischargeEmptyNormal),
            Case("discharge.empty-broken", DischargeEmptyBroken),
            Case("discharge.wrecked", DischargeWrecked),
            Case("discharge.null-state", DischargeNullState),
            Case("discharge.result-fired-validation", DischargeResultFiredValidation),
            Case("discharge.result-empty-validation", DischargeResultEmptyValidation),
            Case("discharge.result-wrecked-validation", DischargeResultWreckedValidation),
            Case("discharge.result-unknown-status", DischargeResultUnknownStatus),
            Case("discharge.result-null-state", DischargeResultNullState),
            Case("discharge.result-format", DischargeResultFormat),
            Case("misfire.natural-one-forces-miss", MisfireNaturalOneForcesMiss),
            Case("misfire.natural-two-forces-miss", MisfireNaturalTwoForcesMiss),
            Case("misfire.above-threshold-preserves-hit", MisfireAboveThresholdPreservesHit),
            Case("misfire.above-threshold-preserves-native-miss", MisfireAboveThresholdPreservesNativeMiss),
            Case("misfire.threshold-twenty", MisfireThresholdTwenty),
            Case("misfire.decision-format", MisfireDecisionFormat),
            Case("misfire-condition.ordinary-normal", MisfireConditionOrdinaryNormalUnchanged),
            Case("misfire-condition.ordinary-broken", MisfireConditionOrdinaryBrokenUnchanged),
            Case("misfire-condition.normal-to-broken", MisfireConditionNormalToBroken),
            Case("misfire-condition.broken-to-wrecked", MisfireConditionBrokenToWrecked),
            Case("misfire-condition.loaded-rejected", MisfireConditionLoadedStateRejected),
            Case("misfire-condition.wrecked-rejected", MisfireConditionWreckedStateRejected),
            Case("misfire-condition.null-decision", MisfireConditionNullDecisionRejected),
            Case("misfire-condition.null-state", MisfireConditionNullStateRejected),
            Case("misfire-condition.format", MisfireConditionFormat),
            Case("misfire-condition.misfire-none-rejected", MisfireConditionMisfireWithoutTransitionRejected),
            Case("misfire-condition.ordinary-transition-rejected", MisfireConditionOrdinaryTransitionRejected),
            Case("misfire-condition.unknown-transition-rejected", MisfireConditionUnknownTransitionRejected),
            Case("explosion.ordinary-normal-none", ExplosionOrdinaryNormalNone),
            Case("explosion.ordinary-broken-none", ExplosionOrdinaryBrokenNone),
            Case("explosion.normal-to-broken-none", ExplosionNormalToBrokenNone),
            Case("explosion.broken-to-wrecked-damages-burst", ExplosionBrokenToWreckedDamagesBurst),
            Case("explosion.reflex-dc-twelve", ExplosionReflexDcTwelve),
            Case("explosion.null-condition", ExplosionNullConditionRejected),
            Case("explosion.format", ExplosionDecisionFormat),
            Case("explosion.decision.broken-to-wrecked-none-rejected", ExplosionBrokenToWreckedNoneRejected),
            Case("explosion.decision.normal-to-broken-burst-rejected", ExplosionNormalToBrokenBurstRejected),
            Case("explosion.decision.unknown-disposition", ExplosionUnknownDispositionRejected),
            Case("explosion-target.candidate-valid", ExplosionTargetCandidateValid),
            Case("explosion-target.candidate-null-unit", ExplosionTargetCandidateNullUnitRejected),
            Case("explosion-target.candidate-value-unit", ExplosionTargetCandidateValueUnitRejected),
            Case("explosion-target.candidate-blank-identity", ExplosionTargetCandidateBlankIdentityRejected),
            Case("explosion-target.candidate-blank-name", ExplosionTargetCandidateBlankNameRejected),
            Case("explosion-target.candidate-negative-distance", ExplosionTargetCandidateNegativeDistanceRejected),
            Case("explosion-target.candidate-nonfinite-distance", ExplosionTargetCandidateNonfiniteDistanceRejected),
            Case("explosion-target.plan-exact-only", ExplosionTargetPlanExactOnly),
            Case("explosion-target.plan-orders-and-wielder-last", ExplosionTargetPlanOrdersAndWielderLast),
            Case("explosion-target.plan-dedupes-exact-wielder", ExplosionTargetPlanDedupesExactWielder),
            Case("explosion-target.plan-dedupes-nearby-reference", ExplosionTargetPlanDedupesNearbyReference),
            Case("explosion-target.plan-stable-tie-order", ExplosionTargetPlanStableTieOrder),
            Case("explosion-target.plan-null-exact", ExplosionTargetPlanNullExactRejected),
            Case("explosion-target.plan-exact-flag-required", ExplosionTargetPlanExactFlagRequired),
            Case("explosion-target.plan-null-nearby", ExplosionTargetPlanNullNearbyRejected),
            Case("explosion-target.plan-null-candidate", ExplosionTargetPlanNullCandidateRejected),
            Case("explosion-target.plan-nearby-exact-flag", ExplosionTargetPlanNearbyExactFlagRejected),
            Case("explosion-target.plan-constructor-wielder-last", ExplosionTargetPlanConstructorRequiresWielderLast),
            Case("explosion-target.result-format", ExplosionTargetResultFormat),
            Case("explosion-target.result-half-flag", ExplosionTargetResultInvalidHalfFlagRejected),
            Case("explosion-target.result-roll", ExplosionTargetResultInvalidRollRejected),
            Case("explosion-target.result-distance", ExplosionTargetResultInvalidDistanceRejected),
            Case("explosion-target.result-negative-hp", ExplosionTargetResultAllowsNegativeHitPoints),
            Case("misfire.invalid-roll-zero", MisfireInvalidRollZero),
            Case("misfire.invalid-roll-twenty-one", MisfireInvalidRollTwentyOne),
            Case("misfire.zero-threshold-natural-one-native-miss", MisfireZeroThresholdNaturalOneNativeMiss),
            Case("misfire.invalid-threshold-twenty-one", MisfireInvalidThresholdTwentyOne),
            Case("forced-roll.empty", ForcedRollQueueEmpty),
            Case("forced-roll.set-consume", ForcedRollQueueSetConsume),
            Case("forced-roll.replace", ForcedRollQueueReplace),
            Case("forced-roll.cancel", ForcedRollQueueCancel),
            Case("forced-roll.cancel-empty", ForcedRollQueueCancelEmpty),
            Case("forced-roll.consume-empty", ForcedRollQueueConsumeEmpty),
            Case("forced-roll.invalid-zero", ForcedRollQueueInvalidZero),
            Case("forced-roll.invalid-twenty-one", ForcedRollQueueInvalidTwentyOne),
            Case("misfire-patch.roll-setter-exact", MisfirePatchRollSetterExact),
            Case("misfire-patch.roll-setter-public", MisfirePatchRollSetterPublicRejected),
            Case("misfire-patch.roll-setter-wrong-entry", MisfirePatchRollSetterWrongEntryRejected),
            Case("misfire-patch.roll-setter-inherited", MisfirePatchRollSetterInheritedRejected),
            Case("misfire-patch.roll-setter-null-method", MisfirePatchRollSetterNullMethodRejected),
            Case("misfire-patch.roll-setter-null-rule-type", MisfirePatchRollSetterNullRuleTypeRejected),
            Case("misfire-patch.roll-setter-null-entry-type", MisfirePatchRollSetterNullEntryTypeRejected),
            Case("misfire-patch.success-exact", MisfirePatchSuccessExact),
            Case("misfire-patch.success-private", MisfirePatchSuccessPrivateRejected),
            Case("misfire-patch.success-wrong-argument", MisfirePatchSuccessWrongArgumentRejected),
            Case("misfire-patch.success-wrong-return", MisfirePatchSuccessWrongReturnRejected),
            Case("misfire-patch.success-static", MisfirePatchSuccessStaticRejected),
            Case("misfire-patch.success-generic", MisfirePatchSuccessGenericRejected),
            Case("misfire-patch.success-inherited", MisfirePatchSuccessInheritedRejected),
            Case("misfire-patch.success-null-method", MisfirePatchSuccessNullMethodRejected),
            Case("misfire-patch.success-null-rule-type", MisfirePatchSuccessNullRuleTypeRejected),
            Case("event-gate.first-and-duplicate", EventGateFirstAndDuplicate),
            Case("event-gate.reference-identity", EventGateReferenceIdentity),
            Case("event-gate.null", EventGateNull),
            Case("event-gate.value-type", EventGateValueType),
            Case("patch-target.exact-contract", PatchTargetExactContract),
            Case("patch-target.null-method", PatchTargetNullMethodRejected),
            Case("patch-target.zero-argument", PatchTargetZeroArgumentRejected),
            Case("patch-target.wrong-context", PatchTargetWrongContextRejected),
            Case("patch-target.multiple-arguments", PatchTargetMultipleArgumentsRejected),
            Case("patch-target.static", PatchTargetStaticRejected),
            Case("patch-target.generic", PatchTargetGenericRejected),
            Case("patch-target.non-void", PatchTargetNonVoidRejected),
            Case("patch-target.null-context", PatchTargetNullContextRejected),
            Case("token-reconcile.none", TokenReconcileNoToken),
            Case("token-reconcile.preserved", TokenReconcilePreserved),
            Case("token-reconcile.restore", TokenReconcileRestore),
            Case("token-reconcile.appeared-conflict", TokenReconcileAppearedConflict),
            Case("token-reconcile.changed-conflict", TokenReconcileChangedConflict),
            Case("token-reconcile.multiple-before-conflict", TokenReconcileMultipleBeforeConflict),
            Case("token-reconcile.multiple-after-conflict", TokenReconcileMultipleAfterConflict),
            Case("token-reconcile.null-before", TokenReconcileNullBefore),
            Case("token-reconcile.blank-token", TokenReconcileBlankToken),
            Case("token-reconcile.format-defensive-copy", TokenReconcileFormatAndDefensiveCopy),
            Case("state.ammunition-id.valid", StateAmmunitionIdValid),
            Case("state.ammunition-id.value-equality", StateAmmunitionIdValueEquality),
            Case("state.ammunition-id.uppercase-rejected", StateAmmunitionIdUppercaseRejected),
            Case("state.ammunition-id.null", StateAmmunitionIdNullRejected),
            Case("state.ammunition-id.empty", StateAmmunitionIdEmptyRejected),
            Case("state.ammunition-id.leading-separator", StateAmmunitionIdLeadingSeparatorRejected),
            Case("state.ammunition-id.whitespace", StateAmmunitionIdWhitespaceRejected),
            Case("state.ammunition-id.too-long", StateAmmunitionIdTooLongRejected),
            Case("state.rules.valid", StateRulesValid),
            Case("state.rules.sorted-copy", StateRulesReturnsSortedCopy),
            Case("state.rules.capacity-zero", StateRulesCapacityZeroRejected),
            Case("state.rules.capacity-too-large", StateRulesCapacityTooLargeRejected),
            Case("state.rules.null-collection", StateRulesNullCollectionRejected),
            Case("state.rules.empty-collection", StateRulesEmptyCollectionRejected),
            Case("state.rules.null-entry", StateRulesNullEntryRejected),
            Case("state.rules.duplicate", StateRulesDuplicateRejected),
            Case("state.empty.canonical", StateEmptyCanonical),
            Case("state.value-equality", StateValueEquality),
            Case("state.format.deterministic", StateFormattingDeterministic),
            Case("state.invalid-schema", StateInvalidSchemaRejected),
            Case("state.invalid-negative-rounds", StateNegativeRoundsRejected),
            Case("state.invalid-loaded-without-ammo", StateLoadedWithoutAmmunitionRejected),
            Case("state.invalid-empty-with-ammo", StateEmptyWithAmmunitionRejected),
            Case("state.invalid-unknown-condition", StateUnknownConditionRejected),
            Case("state.invalid-wrecked-loaded", StateWreckedLoadedRejected),
            Case("state.load.empty", StateLoadEmpty),
            Case("state.load.partial-to-capacity", StateLoadPartialToCapacity),
            Case("state.load.broken", StateLoadBroken),
            Case("state.load.over-capacity", StateLoadOverCapacityRejected),
            Case("state.load.incompatible", StateLoadIncompatibleRejected),
            Case("state.load.mixed", StateLoadMixedRejected),
            Case("state.load.zero-rounds", StateLoadZeroRoundsRejected),
            Case("state.load.null-state", StateLoadNullStateRejected),
            Case("state.load.null-rules", StateLoadNullRulesRejected),
            Case("state.load.invalid-existing-state", StateLoadInvalidExistingStateRejected),
            Case("state.fire.consumes-one", StateFireConsumesOne),
            Case("state.fire.final-clears-ammo", StateFireFinalRoundClearsAmmunition),
            Case("state.fire.broken", StateFireBroken),
            Case("state.fire.empty-rejected", StateFireEmptyRejected),
            Case("state.fire.wrecked-rejected", StateFireWreckedRejected),
            Case("state.misfire.normal-to-broken", StateMisfireNormalToBroken),
            Case("state.misfire.broken-to-wrecked", StateMisfireBrokenToWrecked),
            Case("state.misfire.wrecked-rejected", StateMisfireWreckedRejected),
            Case("state.repair.broken-to-normal", StateRepairBrokenToNormal),
            Case("state.repair.normal-rejected", StateRepairNormalRejected),
            Case("state.repair.wrecked-to-normal", StateRepairWreckedToNormal),
            Case("state.wreck.normal-clears-load", StateWreckNormalClearsLoad),
            Case("state.wreck.idempotent", StateWreckIsIdempotent),
            Case("state.codec.empty-roundtrip", StateCodecEmptyRoundTrip),
            Case("state.codec.loaded-broken-roundtrip", StateCodecLoadedBrokenRoundTrip),
            Case("state.codec.canonical-dto", StateCodecCanonicalDto),
            Case("state.codec.wrong-schema", StateCodecWrongSchemaRejected),
            Case("state.codec.unknown-condition", StateCodecUnknownConditionRejected),
            Case("state.codec.case-sensitive-condition", StateCodecCaseSensitiveCondition),
            Case("state.codec.over-capacity", StateCodecOverCapacityRejected),
            Case("state.codec.incompatible-ammo", StateCodecIncompatibleAmmunitionRejected),
            Case("state.codec.loaded-missing-ammo", StateCodecLoadedMissingAmmunitionRejected),
            Case("state.codec.empty-with-ammo", StateCodecEmptyWithAmmunitionRejected),
            Case("state.codec.wrecked-loaded", StateCodecWreckedLoadedRejected),
            Case("state.codec.null-data", StateCodecNullDataRejected),
            Case("state.codec.null-rules", StateCodecNullRulesRejected),
            Case("token.definition.valid", TokenDefinitionValid),
            Case("token.definition.value-equality", TokenDefinitionValueEquality),
            Case("token.definition.null-state", TokenDefinitionNullStateRejected),
            Case("token.definition.empty-id", TokenDefinitionEmptyIdRejected),
            Case("token.definition.uppercase-id", TokenDefinitionUppercaseIdRejected),
            Case("token.catalog.count", TokenCatalogContainsFourDefinitions),
            Case("token.catalog.order", TokenCatalogDefinitionsAreSorted),
            Case("token.catalog.defensive-copy", TokenCatalogDefinitionsAreDefensiveCopy),
            Case("token.catalog.absence-default", TokenCatalogAbsenceMeansEmptyNormal),
            Case("token.catalog.loaded-normal", TokenCatalogLoadedNormalRoundTrip),
            Case("token.catalog.broken-empty", TokenCatalogBrokenEmptyRoundTrip),
            Case("token.catalog.broken-loaded", TokenCatalogBrokenLoadedRoundTrip),
            Case("token.catalog.wrecked", TokenCatalogWreckedRoundTrip),
            Case("token.catalog.unknown", TokenCatalogUnknownRejected),
            Case("token.catalog.duplicate-payload", TokenCatalogDuplicatePayloadRejected),
            Case("token.catalog.null-payload", TokenCatalogNullPayloadRejected),
            Case("token.catalog.null-entry", TokenCatalogNullEntryRejected),
            Case("token.catalog.encode-null", TokenCatalogEncodeNullRejected),
            Case("token.catalog.unsupported-state", TokenCatalogUnsupportedStateRejected),
            Case("token.catalog.duplicate-id", TokenCatalogDuplicateIdRejected),
            Case("token.catalog.duplicate-state", TokenCatalogDuplicateStateRejected),
            Case("token.catalog.default-token", TokenCatalogDefaultDefinitionRejected),
            Case("token.catalog.require-unknown", TokenCatalogRequireUnknownRejected),
            Case("token.catalog.contains", TokenCatalogContainsKnownOnly),
            Case("repository.reference-comparer.same", RepositoryReferenceComparerSame),
            Case("repository.reference-comparer.distinct-value-equal", RepositoryReferenceComparerDistinctValueEqual),
            Case("repository.unseen-empty", RepositoryUnseenCreatesEmpty),
            Case("repository.same-reference-stable-entry", RepositorySameReferenceStableEntry),
            Case("repository.distinct-equal-separate-entries", RepositoryDistinctEqualSeparateEntries),
            Case("repository.set-isolated", RepositorySetIsIsolated),
            Case("repository.set-increments-revision", RepositorySetIncrementsRevision),
            Case("repository.noop-set-no-revision", RepositoryNoOpSetDoesNotIncrementRevision),
            Case("repository.transition-increments-revision", RepositoryTransitionIncrementsRevision),
            Case("repository.transition-rejected-preserves", RepositoryRejectedTransitionPreservesState),
            Case("repository.transition-null-preserves", RepositoryNullTransitionResultPreservesState),
            Case("repository.try-get-missing-no-create", RepositoryTryGetMissingDoesNotCreate),
            Case("repository.snapshot-immutable", RepositorySnapshotRemainsImmutable),
            Case("repository.remove-existing", RepositoryRemoveExisting),
            Case("repository.remove-missing", RepositoryRemoveMissing),
            Case("repository.remove-readd-new-entry", RepositoryRemoveAndReaddCreatesNewEntry),
            Case("repository.null-key", RepositoryNullKeyRejected),
            Case("repository.value-key", RepositoryValueKeyRejected),
            Case("repository.null-state", RepositoryNullStateRejected),
            Case("repository.null-transition", RepositoryNullTransitionRejected),
            Case("repository.counters", RepositoryCountersAreDeterministic),
            Case("item-state.exact-initializes-empty", ItemStateExactFirearmInitializesEmpty),
            Case("item-state.native-rejected-no-entry", ItemStateNativeWeaponRejectedWithoutEntry),
            Case("item-state.ambiguous-rejected-no-entry", ItemStateAmbiguousWeaponRejectedWithoutEntry),
            Case("item-state.blueprint-rejected-no-entry", ItemStateBlueprintRejectedWithoutEntry),
            Case("item-state.canonical-key", ItemStateUsesCanonicalItemKey),
            Case("item-state.two-firearms-independent", ItemStateTwoFirearmsRemainIndependent),
            Case("item-state.set-metadata", ItemStateSetPreservesMetadata),
            Case("item-state.transition", ItemStateTransitionUsesRepository),
            Case("item-state.get-existing-missing-no-create", ItemStateGetExistingMissingDoesNotCreate),
            Case("item-state.forget", ItemStateForgetRemovesEntry),
            Case("item-state.format-deterministic", ItemStateFormattingIsDeterministic),
            Case("token-repository.unseen-empty", TokenRepositoryUnseenIsEmpty),
            Case("token-repository.set-loaded", TokenRepositorySetLoadedWritesToken),
            Case("token-repository.set-broken", TokenRepositorySetBrokenWritesToken),
            Case("token-repository.reset-clears", TokenRepositoryResetClearsToken),
            Case("token-repository.two-independent", TokenRepositoryTwoItemsRemainIndependent),
            Case("token-repository.value-equal-independent", TokenRepositoryValueEqualItemsRemainIndependent),
            Case("token-repository.revision", TokenRepositoryRevisionIncrements),
            Case("token-repository.noop", TokenRepositoryNoOpDoesNotWrite),
            Case("token-repository.transition", TokenRepositoryTransitionCommits),
            Case("token-repository.transition-rejected", TokenRepositoryRejectedTransitionPreserves),
            Case("token-repository.transition-null", TokenRepositoryNullTransitionPreserves),
            Case("token-repository.try-get-empty", TokenRepositoryTryGetEmptyDoesNotCreate),
            Case("token-repository.try-get-token", TokenRepositoryTryGetPersistedTokenReconstructs),
            Case("token-repository.unknown-token", TokenRepositoryUnknownTokenFailsClosed),
            Case("token-repository.duplicate-token", TokenRepositoryDuplicateTokensFailClosed),
            Case("token-repository.replace-failure", TokenRepositoryReplaceFailurePreserves),
            Case("token-repository.concurrent-change", TokenRepositoryConcurrentChangeFailsClosed),
            Case("token-repository.corrupt-write", TokenRepositoryCorruptWriteDetected),
            Case("token-repository.unsupported-state", TokenRepositoryUnsupportedStatePreserves),
            Case("token-repository.remove-token", TokenRepositoryRemoveClearsToken),
            Case("token-repository.remove-missing", TokenRepositoryRemoveMissingReturnsFalse),
            Case("token-repository.remove-metadata", TokenRepositoryRemoveMetadataReturnsTrue),
            Case("token-repository.snapshot-immutable", TokenRepositorySnapshotRemainsImmutable),
            Case("token-repository.counters", TokenRepositoryCounters),
            Case("token-repository.null-key", TokenRepositoryNullKeyRejected),
            Case("token-repository.value-key", TokenRepositoryValueKeyRejected),
            Case("token-repository.null-state", TokenRepositoryNullStateRejected),
            Case("token-repository.null-transition", TokenRepositoryNullTransitionRejected),
            Case("vault-data.clone-null", VaultDataCloneNull),
            Case("vault-data.clone-independent", VaultDataCloneIsIndependent),
            Case("vault-data.equal", VaultDataEquality),
            Case("vault-data.not-equal", VaultDataInequality),
            Case("vault-data.describe", VaultDataDescription),
            Case("vault-repository.unseen-empty", VaultRepositoryUnseenIsEmpty),
            Case("vault-repository.set-loaded", VaultRepositorySetLoadedWritesRecord),
            Case("vault-repository.reconstruct", VaultRepositoryPersistedRecordReconstructs),
            Case("vault-repository.reset-clears", VaultRepositoryResetClearsRecord),
            Case("vault-repository.two-independent", VaultRepositoryTwoItemsRemainIndependent),
            Case("vault-repository.value-equal-independent", VaultRepositoryValueEqualItemsRemainIndependent),
            Case("vault-repository.revision", VaultRepositoryRevisionIncrements),
            Case("vault-repository.noop", VaultRepositoryNoOpDoesNotWrite),
            Case("vault-repository.transition", VaultRepositoryTransitionCommits),
            Case("vault-repository.transition-rejected", VaultRepositoryRejectedTransitionPreserves),
            Case("vault-repository.transition-null", VaultRepositoryNullTransitionPreserves),
            Case("vault-repository.try-get-empty", VaultRepositoryTryGetEmptyDoesNotCreate),
            Case("vault-repository.corrupt-read", VaultRepositoryCorruptReadFailsClosed),
            Case("vault-repository.replace-failure", VaultRepositoryReplaceFailurePreserves),
            Case("vault-repository.concurrent-change", VaultRepositoryConcurrentChangeFailsClosed),
            Case("vault-repository.corrupt-write", VaultRepositoryCorruptWriteDetected),
            Case("vault-repository.remove-record", VaultRepositoryRemoveClearsRecord),
            Case("vault-repository.remove-missing", VaultRepositoryRemoveMissingReturnsFalse),
            Case("vault-repository.remove-metadata", VaultRepositoryRemoveMetadataReturnsTrue),
            Case("vault-repository.snapshot-immutable", VaultRepositorySnapshotRemainsImmutable),
            Case("vault-repository.counters", VaultRepositoryCounters),
            Case("vault-repository.null-key", VaultRepositoryNullKeyRejected),
            Case("vault-repository.value-key", VaultRepositoryValueKeyRejected),
            Case("vault-repository.null-state", VaultRepositoryNullStateRejected),
            Case("vault-repository.null-transition", VaultRepositoryNullTransitionRejected),
            Case("migration.no-token", MigrationNoTokenDelegates),
            Case("migration.loaded-normal", MigrationLoadedNormal),
            Case("migration.broken-empty", MigrationBrokenEmpty),
            Case("migration.broken-loaded", MigrationBrokenLoaded),
            Case("migration.wrecked", MigrationWrecked),
            Case("migration.same-state-cleanup", MigrationSameStateCleansRedundantToken),
            Case("migration.conflict", MigrationConflictPreservesBoth),
            Case("migration.unknown-token", MigrationUnknownTokenPreservesEvidence),
            Case("migration.duplicate-token", MigrationDuplicateTokenPreservesEvidence),
            Case("migration.vault-write-failure", MigrationVaultWriteFailurePreservesToken),
            Case("migration.token-clear-failure", MigrationTokenClearFailureRollsBackVault),
            Case("migration.rollback-failure", MigrationRollbackFailureIsCounted),
            Case("migration.set-after", MigrationSetAfterMigration),
            Case("migration.transition-after", MigrationTransitionAfterMigration),
            Case("migration.try-get", MigrationTryGetMigrates),
            Case("migration.remove", MigrationRemoveMigratesThenDeletes),
            Case("migration.two-independent", MigrationTwoItemsRemainIndependent),
            Case("migration.value-equal-independent", MigrationValueEqualItemsRemainIndependent),
            Case("migration.no-repeat", MigrationRunsOnlyWhileTokenExists),
            Case("migration.snapshot-format", MigrationSnapshotFormatting),
            Case("migration.null-key", MigrationNullKeyRejected),
            Case("migration.null-state", MigrationNullStateRejected),
            Case("migration.null-transition", MigrationNullTransitionRejected),
            Case("identity.valid", ItemIdentityValid),
            Case("identity.uppercase-canonical", ItemIdentityUppercaseCanonicalized),
            Case("identity.guid-constructor", ItemIdentityGuidConstructor),
            Case("identity.value-equality", ItemIdentityValueEquality),
            Case("identity.inequality", ItemIdentityInequality),
            Case("identity.order", ItemIdentityOrdinalOrder),
            Case("identity.empty", ItemIdentityEmptyRejected),
            Case("identity.compact", ItemIdentityCompactRejected),
            Case("identity.braces", ItemIdentityBracesRejected),
            Case("identity.whitespace", ItemIdentityWhitespaceRejected),
            Case("identity.null", ItemIdentityNullRejected),
            Case("identity.try-create-valid", ItemIdentityTryCreateValid),
            Case("identity.try-create-invalid", ItemIdentityTryCreateInvalid),
            Case("identity.operator-null", ItemIdentityNullOperators),
            Case("identity-vault.write-read", IdentityVaultWriteRead),
            Case("identity-vault.reconstruct-same-id", IdentityVaultReconstructedObjectReadsState),
            Case("identity-vault.different-ids", IdentityVaultDifferentIdsIndependent),
            Case("identity-vault.value-equal-different-ids", IdentityVaultValueEqualItemsDifferentIds),
            Case("identity-vault.value-equal-same-id", IdentityVaultValueEqualItemsSameId),
            Case("identity-vault.reset-removes", IdentityVaultResetRemoves),
            Case("identity-vault.compare-failure", IdentityVaultCompareFailurePreserves),
            Case("identity-vault.remove", IdentityVaultRemove),
            Case("identity-vault.remove-missing", IdentityVaultRemoveMissing),
            Case("identity-vault.provider-reject-read", IdentityVaultProviderRejectsRead),
            Case("identity-vault.provider-reject-write", IdentityVaultProviderRejectsWrite),
            Case("identity-vault.provider-null", IdentityVaultProviderNullIdentity),
            Case("identity-vault.defensive-read", IdentityVaultDefensiveRead),
            Case("identity-vault.defensive-write", IdentityVaultDefensiveWrite),
            Case("identity-vault.count", IdentityVaultCount),
            Case("identity-repository.reconstruct", IdentityRepositoryReconstructs),
            Case("identity-repository.two-independent", IdentityRepositoryTwoIndependent),
            Case("identity-repository.same-id", IdentityRepositorySameIdAcrossObjects),
            Case("identity-repository.noop", IdentityRepositoryNoOp),
            Case("identity-migration.snapshot-format", IdentityMigrationSnapshotFormatting),
            Case("identity-migration.snapshot-properties", IdentityMigrationSnapshotProperties),
            Case("reflection.private-field", ReflectionReadsPrivateField),
            Case("reflection.static-property", ReflectionReadsStaticProperty),
            Case("reflection.first-non-null-member", ReflectionFindsFirstNonNullMember),
            Case("reflection.path", ReflectionReadsPath),
            Case("reflection.enumerate", ReflectionEnumeratesCollection),
            Case("reflection.invoke-exact", ReflectionInvokesExactOverload),
            Case("reflection.invoke-optional-default", ReflectionSuppliesOptionalDefault),
            Case("reflection.invoke-trailing-null", ReflectionSuppliesTrailingNull),
            Case("reflection.invoke-required-bool", ReflectionInvokesRequiredBoolean),
            Case("reflection.invoke-incompatible", ReflectionRejectsIncompatibleMethod),
            Case("range.zero-is-first", RangeZeroIsFirstIncrement),
            Case("range.within-first", RangeWithinFirstIncrement),
            Case("range.exact-boundary", RangeExactBoundaryIsFirstIncrement),
            Case("range.second", RangeSecondIncrement),
            Case("range.multiple", RangeMultipleIncrements),
            Case("range.invalid-negative", RangeRejectsNegativeDistance),
            Case("range.invalid-zero-increment", RangeRejectsZeroIncrement),
            Case("range.invalid-infinite", RangeRejectsInfiniteDistance),
            Case("trace.native-marker-ignored", TraceNativeMarkerIsIgnored),
            Case("trace.ambiguous-marker-ignored", TraceAmbiguousMarkerIsIgnored),
            Case("trace.exact-firearm-starts", TraceExactFirearmStarts),
            Case("trace.child-joins-parent", TraceChildJoinsParent),
            Case("trace.duplicate-callback", TraceDuplicateCallbackIsCounted),
            Case("trace.unrelated-child-ignored", TraceUnrelatedChildIsIgnored),
            Case("trace.weapon-root-completes", TraceWeaponRootCompletes),
            Case("trace.attack-roll-root-completes", TraceAttackRollRootCompletes),
            Case("trace.reset-clears-active", TraceResetClearsActive),
            Case("trace.id-source-must-be-unique", TraceIdSourceMustBeUnique),
            Case("observation.copies-fields", ObservationCopiesFields),
            Case("observation.exact-requires-one-marker", ObservationExactRequiresOneMarker),
            Case("formatter.fields-sorted", FormatterSortsFields),
            Case("formatter.sanitizes-one-line", FormatterSanitizesOneLine),
            Case("formatter.completion-counts-duplicates", FormatterCompletionCountsDuplicates),
            Case("ac.native-ordinary", ArmorClassNativeWeaponUsesOrdinary),
            Case("ac.ambiguous-ordinary", ArmorClassAmbiguousMarkerUsesOrdinary),
            Case("ac.missing-definition", ArmorClassMissingDefinitionUsesOrdinary),
            Case("ac.zero-distance-touch", ArmorClassZeroDistanceUsesTouch),
            Case("ac.close-touch", ArmorClassCloseRangeUsesTouch),
            Case("ac.boundary-touch", ArmorClassBoundaryUsesTouch),
            Case("ac.boundary-float-noise-touch", ArmorClassBoundaryFloatNoiseUsesTouch),
            Case("ac.distant-ordinary", ArmorClassDistantRangeUsesOrdinary),
            Case("ac.deadeye-distant-touch", ArmorClassDeadeyeDistantUsesTouch),
            Case("ac.deadeye-context-preserved", ArmorClassDeadeyePreservesContext),
            Case("ac.cover-preserved", ArmorClassPreservesCoverAdjustment),
            Case("ac.flat-footed-preserved", ArmorClassPreservesFlatFootedAdjustment),
            Case("ac.equal-no-write", ArmorClassEqualValuesRequireNoWrite),
            Case("ac.already-applied", ArmorClassAlreadyAppliedIsSkipped),
            Case("ac.production-boundaries", ArmorClassProductionBoundaries),
            Case("ac.penetration-presentation", ArmorClassPenetrationPresentation),
            Case("ac.blunderbuss-first-increment-touch", ArmorClassBlunderbussFirstIncrementTouch),
            Case("ac.invalid-distance", ArmorClassInvalidDistanceFailsClosed),
            Case("ac.negative-distance", ArmorClassNegativeDistanceFailsClosed),
            Case("ac.infinite-distance", ArmorClassInfiniteDistanceFailsClosed),
            Case("ac.overflow", ArmorClassOverflowFailsClosed),
            Case("ac-access.participants", ArmorClassAccessReadsParticipants),
            Case("ac-access.distance", ArmorClassAccessReadsDistance),
            Case("ac-access.values", ArmorClassAccessReadsValues),
            Case("ac-access.private-property", ArmorClassAccessWritesPrivateProperty),
            Case("ac-access.field", ArmorClassAccessWritesField),
            Case("ac-access.ambiguous-rejected", ArmorClassAccessRejectsAmbiguousTargetAc),
            Case("evidence.catalog-count", EvidenceCatalogCount),
            Case("evidence.catalog-severity-counts", EvidenceCatalogSeverityCounts),
            Case("evidence.catalog-order", EvidenceCatalogOrder),
            Case("evidence.catalog-unique-ids", EvidenceCatalogUniqueIds),
            Case("evidence.catalog-reproduction-ids", EvidenceCatalogReproductionIds),
            Case("evidence.catalog-require-known", EvidenceCatalogRequireKnown),
            Case("evidence.catalog-require-unknown", EvidenceCatalogRequireUnknown),
            Case("evidence.observation-valid", EvidenceObservationValid),
            Case("evidence.observation-invalid-sequence", EvidenceObservationInvalidSequence),
            Case("evidence.observation-unknown-step", EvidenceObservationUnknownStep),
            Case("evidence.observation-nonutc", EvidenceObservationNonUtc),
            Case("evidence.observation-invalid-hash", EvidenceObservationInvalidHash),
            Case("evidence.observation-uppercase-hash", EvidenceObservationUppercaseHash),
            Case("evidence.evaluation-empty", EvidenceEvaluationEmpty),
            Case("evidence.evaluation-critical-fail", EvidenceEvaluationCriticalFail),
            Case("evidence.evaluation-blocked", EvidenceEvaluationBlocked),
            Case("evidence.evaluation-single-pass-incomplete", EvidenceEvaluationSinglePassIncomplete),
            Case("evidence.evaluation-reproduced-go", EvidenceEvaluationReproducedGo),
            Case("evidence.evaluation-high-fail-warning", EvidenceEvaluationHighFailWarning),
            Case("evidence.evaluation-latest-fail", EvidenceEvaluationLatestFail),
            Case("evidence.evaluation-same-run-not-reproduced", EvidenceEvaluationSameRunNotReproduced),
            Case("evidence.evaluation-null-observation", EvidenceEvaluationNullObservation),
            Case("evidence.evaluation-duplicate-sequence", EvidenceEvaluationDuplicateSequence),
            Case("evidence.evaluation-format", EvidenceEvaluationFormat),
            Case("preflight.probe-negative-bootstrap-count", PreflightProbeNegativeBootstrapCount),
            Case("preflight.probe-negative-blueprint-count", PreflightProbeNegativeBlueprintCount),
            Case("preflight.probe-invalid-expected-count", PreflightProbeInvalidExpectedCount),
            Case("preflight.probe-negative-identity-count", PreflightProbeNegativeIdentityCount),
            Case("preflight.check-only-i01-i02", PreflightCheckOnlyI01I02),
            Case("preflight.report-order-required", PreflightReportOrderRequired),
            Case("preflight.report-all-passed", PreflightReportAllPassed),
            Case("preflight.report-require", PreflightReportRequire),
            Case("preflight.evaluate-pass-guid", PreflightEvaluatePassGuid),
            Case("preflight.evaluate-pass-string", PreflightEvaluatePassString),
            Case("preflight.evaluate-bootstrap-blocked", PreflightEvaluateBootstrapBlocked),
            Case("preflight.evaluate-bootstrap-not-initialized", PreflightEvaluateBootstrapNotInitialized),
            Case("preflight.evaluate-bootstrap-duplicate-init", PreflightEvaluateBootstrapDuplicateInitialization),
            Case("preflight.evaluate-bootstrap-count-mismatch", PreflightEvaluateBootstrapCountMismatch),
            Case("preflight.evaluate-identity-blocked", PreflightEvaluateIdentityBlocked),
            Case("preflight.evaluate-identity-missing", PreflightEvaluateIdentityMissing),
            Case("preflight.evaluate-identity-duplicate", PreflightEvaluateIdentityDuplicate),
            Case("preflight.evaluate-identity-unreadable", PreflightEvaluateIdentityUnreadable),
            Case("preflight.evaluate-identity-unsupported-type", PreflightEvaluateIdentityUnsupportedType),
            Case("preflight.format", PreflightFormat),
            Case("generic.reload-normal", GenericReloadNormal),
            Case("generic.reload-broken", GenericReloadBroken),
            Case("generic.reload-wrecked-rejected", GenericReloadWreckedRejected),
            Case("generic.reload-loaded-rejected", GenericReloadLoadedRejected),
            Case("generic.reload-missing-resources", GenericReloadMissingResourcesRejected),
            Case("generic.repair.wrecked-available", GenericRepairWreckedAvailable),
            Case("generic.repair.normal-rejected", GenericRepairNormalRejected),
            Case("generic.repair-broken", GenericRepairBroken),
            Case("generic.repair-loaded-available", GenericRepairLoadedAvailable),
            Case("generic.repair-missing-kit", GenericRepairMissingKitRejected),
            Case("generic.unknown-action", GenericUnknownActionRejected),
            Case("reload-profile.ammunition-identity", ReloadProfileAmmunitionIdentity)
        };

        /// <summary>
        /// The focused-selection filter, read from <c>KMG_TEST_FILTER</c>.
        ///
        /// <para>An environment variable rather than an argument, because any
        /// argument already means "run one of the utilities" and overloading
        /// that would make a mistyped filter silently run something else.
        /// Empty or unset selects everything, which keeps the default
        /// invocation - and therefore the sprint and tranche gates - running
        /// the complete suite exactly as before.</para>
        ///
        /// <para>Terms are separated by semicolons or commas and matched as
        /// case-insensitive substrings of the case name; a case is selected if
        /// any term matches. A filter that selects nothing is a failure rather
        /// than a silent pass, because the usual cause is a typo and the worst
        /// outcome would be an empty run reported as green.</para>
        /// </summary>
        internal static TestCase[] Select(TestCase[] cases, string filter)
        {
            if (cases == null) throw new ArgumentNullException("cases");
            string[] terms = (filter ?? string.Empty)
                .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(value => value.Trim())
                .Where(value => value.Length != 0).ToArray();
            if (terms.Length == 0) return cases;
            return cases.Where(value => terms.Any(term =>
                value.Name.IndexOf(term,
                    StringComparison.OrdinalIgnoreCase) >= 0)).ToArray();
        }

        private static int Main(string[] args)
        {
            bool focused=args!=null && args.Length==2 && args[0]=="--test-prefix";
            if (args != null && args.Length != 0 && !focused)
                return RunUtility(args);
            var prefixSelection=focused ? Cases.Where(c=>args[1].Split(',').Any(p=>c.Name.StartsWith(p,StringComparison.Ordinal))).ToArray() : Cases;
            if(prefixSelection.Length==0) { Console.Error.WriteLine("No matching domain tests."); return 2; }

            string filter = Environment.GetEnvironmentVariable("KMG_TEST_FILTER");
            TestCase[] selected = Select(prefixSelection, filter);
            bool filtered = focused || !ReferenceEquals(selected, Cases);
            if (filtered && selected.Length == 0)
            {
                Console.Error.WriteLine(
                    "KMG_TEST_FILTER matched no test of the " + Cases.Length +
                    " registered: " + filter);
                return 1;
            }

            if (selected.Any(test => test.RequiresNativeIl) && !NativeContractIl.TryLoad(Environment.CurrentDirectory))
                return 3;

            int failures = 0;
            int notApplicable = 0;
            RunSelection.Focused = filtered;
            Console.WriteLine("Kingmaker Gunslinger domain, firearm-state, and combat-rule tests");
            if (filtered)
                Console.WriteLine("KMG_TEST_FILTER=" + filter +
                    "; selected " + selected.Length + " of " + Cases.Length +
                    " registered tests. This is a focused run and is not a gate.");

            var clock = System.Diagnostics.Stopwatch.StartNew();
            foreach (TestCase testCase in selected)
            {
                try
                {
                    testCase.Body();
                    Console.WriteLine("PASS " + testCase.Name);
                }
                catch (NotApplicableException notApplicableCase)
                {
                    notApplicable++;
                    Console.WriteLine("NOT APPLICABLE " + testCase.Name + ": " + notApplicableCase.Message);
                }
                catch (Exception exception)
                {
                    failures++;
                    Console.Error.WriteLine("FAIL " + testCase.Name + ": " + exception);
                }
            }
            clock.Stop();

            Console.WriteLine(
                string.Format(
                    System.Globalization.CultureInfo.InvariantCulture,
                    "Completed {0} tests; failures={1}. Registered {2}; elapsed {3:0.0}s.",
                    selected.Length,
                    failures,
                    Cases.Length,
                    clock.Elapsed.TotalSeconds));
            if (notApplicable != 0)
                Console.WriteLine("Not applicable (no assertion ran; not a pass): " + notApplicable + ".");
            return failures == 0 ? 0 : 1;
        }

        private static int RunUtility(string[] args)
        {
            if (args.Length == 3 && string.Equals(
                args[0],
                "--validate-firearm-artifact",
                StringComparison.Ordinal))
            {
                try
                {
                    FirearmAudioTests.ValidateExternalArtifact(args[1],args[2]);
                    Console.WriteLine(
                        "PASS production firearm manifest and SoundBank artifact validation.");
                    return 0;
                }
                catch (Exception exception)
                {
                    Console.Error.WriteLine(
                        "FAIL production firearm manifest and SoundBank artifact validation: " +
                        exception);
                    return 1;
                }
            }

            if (args.Length == 2 && string.Equals(
                args[0],
                "--emit-summoning-baseline",
                StringComparison.Ordinal))
            {
                try
                {
                    // Sprint 0 evidence: write the frozen structural census the
                    // charter measures every later summoning sprint against.
                    File.WriteAllText(args[1],
                        Summoning.ExpandedSummoningBaselineInventory.Emit());
                    Console.WriteLine(
                        "PASS emitted the Expanded Summoning baseline census to " +
                        args[1] + ".");
                    return 0;
                }
                catch (Exception exception)
                {
                    Console.Error.WriteLine(
                        "FAIL Expanded Summoning baseline census emission: " +
                        exception);
                    return 1;
                }
            }

            if (args.Length == 2 && string.Equals(args[0],
                "--write-better-vendors-catalog", StringComparison.Ordinal))
            {
                File.WriteAllText(args[1],
                    BetterVendorsProgressionTests.WriteCatalogManifestJson(),
                    new System.Text.UTF8Encoding(false));
                Console.WriteLine("Wrote the Better Vendors progression catalog manifest.");
                return 0;
            }

            Console.Error.WriteLine("Unknown domain-test utility arguments.");
            return 2;
        }

        private static string ThirdPlaytestSource(string relative)
        {
            return File.ReadAllText(Path.Combine(Environment.CurrentDirectory,
                relative.Replace('/', Path.DirectorySeparatorChar)));
        }

        private static void MusketMasterStarterSkeleton()
        {
            string archetypeSource = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Blueprints/MusketMasterBlueprints.cs");
            string source = archetypeSource + ThirdPlaytestSource(
                "src/KingmakerGunslinger/Bootstrap/BlueprintBootstrap.cs");
            foreach (string token in new[] {
                "archetype.ReplaceStartingEquipment = true",
                "productionFirearms.Musket.Item",
                "basicAmmunition.BlackPowder",
                "basicAmmunition.LeadBall",
                "gunsmithingSupplies.GunsmithKit",
                "Entry(1, g.Proficiencies, g.Dodge.Feature, g.DeedTiers[0])",
                "Entry(3, g.UtilityShot.Feature)",
                "Entry(5, g.GunTraining.Selection)",
                "Entry(17, g.GunTraining.Selection)",
                "Entry(5, training.Musket)",
                "Entry(17, training.Musket)" })
                Assertions.True(source.Contains(token),
                    "Musket Master skeleton lacks exact token: " + token);
            Assertions.False(archetypeSource.Contains("TestMusket"),
                "Musket Master skeleton references the development Test Musket.");
            Assertions.False(archetypeSource.Contains("HeavyCrossbow"),
                "Musket Master skeleton references the donor Heavy Crossbow.");
            string observerSource = ThirdPlaytestSource(
                "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs");
            foreach (string token in new[] {
                "musket-master-registration",
                "musket-master-starting-items",
                "musket-master-replacement-rows",
                "musket-master-starter-resolver",
                "steady-aim-blueprint-contract",
                "GunslingerStartingFirearmResolver.MatchesConfiguration" })
                Assertions.True(observerSource.Contains(token),
                    "Musket Master runtime observer lacks exact token: " + token);
            int classObserver = observerSource.IndexOf(
                "private RuntimeTestResult RunClassBlueprintContractObservation()",
                StringComparison.Ordinal);
            int creationObserver = observerSource.IndexOf(
                "private RuntimeTestResult RunCharacterCreationContractObservation()",
                StringComparison.Ordinal);
            Assertions.True(classObserver >= 0 && creationObserver > classObserver &&
                observerSource.Substring(classObserver,
                    creationObserver - classObserver).Contains(
                        "AddMusketMasterBlueprintAssertions(assertions)"),
                "Musket Master assertions are not invoked by the exact class observer.");
        }

        private static void PistoleroReplacementSkeleton()
        {
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Blueprints/PistoleroBlueprints.cs");
            foreach (string token in new[] {
                "result.ReplaceStartingEquipment = false",
                "Entry(1, g.Proficiencies, g.Deadeye.Feature, g.DeedTiers[0])",
                "Entry(7, g.StartlingShot.Feature, g.DeedTiers[1])",
                "Entry(11, g.BleedingWound.Feature, g.DeedTiers[2])",
                "Entry(7, g.Deadeye.Feature, tiers[1])",
                "Entry(5, training.Pistol)",
                "Entry(17, training.Pistol)",
                "Pistolero Deeds — Level" })
                Assertions.True(source.Contains(token),
                    "Pistolero skeleton lacks exact token: " + token);
            Assertions.False(source.Contains("ProductionFirearms.Musket"),
                "Pistolero skeleton references the Musket starter.");
            Assertions.False(source.Contains("new BlueprintItem"),
                "Pistolero skeleton manufactures starting equipment.");
            string observer = ThirdPlaytestSource(
                "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs");
            foreach (string token in new[] { "pistolero-registration",
                "pistolero-replacement-rows", "pistolero-starter-resolver",
                "project-archetype-order", "up-close-and-deadly-blueprint-contract",
                "twin-shot-knockdown-blueprint-contract",
                "AddPistoleroBlueprintAssertions(assertions)" })
                Assertions.True(observer.Contains(token),
                    "Pistolero guarded observer lacks token: " + token);
        }

        private static void ThirdPlaytestNativeParentOnly()
        {
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Blueprints/FirearmFeatBlueprints.cs");
            Assertions.True(source.Contains(
                "publication.Publish(set.RapidReload") &&
                !source.Contains("set.RapidReload, set.ExoticWeaponProficiency"),
                "Rapid Reload is not the sole authorized standalone firearm feat.");
            Assertions.False(source.Contains(
                "set.WeaponFocus, set.NativeWeaponFocusWithFirearms"),
                "A hidden Weapon Focus compatibility wrapper is still published at top level.");
        }

        private static void ThirdPlaytestNativeIconGuard()
        {
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Blueprints/ProjectAssetIcons.cs");
            Assertions.True(source.Contains(
                "if (!factName.StartsWith(\"KMG_\", StringComparison.Ordinal)) return;"),
                "Native blueprint icons are not guarded from repainting.");
        }

        private static void ThirdPlaytestFirearmParameterMenu()
        {
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Feats/NativeFirearmFeatIntegration.cs");
            Assertions.True(source.Contains("new FeatureParam(parameter)") &&
                source.Contains("GetFullSelectionItems") &&
                source.Contains("\"ExtractSelectionItems\"") &&
                source.Contains("IEnumerable<IFeatureSelectionItem>") &&
                source.Contains("NativeFirearmParametrizedBonus") &&
                source.Contains("OrderBy(value => value == null ? string.Empty : value.Name") &&
                source.Contains("StringComparer.CurrentCultureIgnoreCase") &&
                source.Contains("return kind.ToString();") &&
                !source.Contains("Advanced Rifle"),
                "Native firearm parameters are not merged alphabetically with the exact firearm labels.");
        }

        private static void ThirdPlaytestLegacyWrapperHidden()
        {
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Blueprints/FirearmFeatBlueprints.cs");
            Assertions.True(source.Contains("wrapper.HideInUI = true") &&
                source.Contains("dependentSelections[family].HideInUI = true"),
                "Legacy feat wrappers are still player-facing.");
        }

        private static void ThirdPlaytestReloadOnePublic()
        {
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Blueprints/ReloadTestMusketAbilityBlueprints.cs");
            Assertions.True(!source.Contains("new AbilityVariants") &&
                source.Contains("CreateDynamic"),
                "Reload still exposes its four implementation variants.");
        }

        private static void ThirdPlaytestReloadDynamicAction()
        {
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Reloading/ReloadAbilityPresentationPatches.cs");
            Assertions.True(source.Contains("get_ActionType") &&
                source.Contains("get_RuntimeActionType") &&
                source.Contains("get_RequireFullRoundAction"),
                "The public reload ability does not expose its real action cost.");
        }

        private static void ThirdPlaytestDodgeNoProne()
        {
            // The live path: the registered ability's native apply-buff
            // action and the buff's own armor-class component.
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Blueprints/GunslingerDodgeBlueprints.cs") +
                ThirdPlaytestSource(
                "src/KingmakerGunslinger/Deeds/GunslingerDodgeArmorClassBonus.cs") +
                ThirdPlaytestSource(
                "src/KingmakerGunslinger/Deeds/DodgeGritResourceLogic.cs");
            Assertions.True(!source.Contains("AddCondition(UnitCondition.Prone") &&
                source.Contains("applyBuff.Buff = armorClassBuff"),
                "Gunslinger's Dodge still applies Prone.");
        }

        private static void ThirdPlaytestDodgeOneRoundTwoAc()
        {
            string blueprints = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Blueprints/GunslingerDodgeBlueprints.cs");
            string modifier = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Deeds/GunslingerDodgeArmorClassBonus.cs");
            Assertions.True(blueprints.Contains("GunslingerDodgeArmorClassBonus") &&
                blueprints.Contains("AbilityCasterHasNoFacts") &&
                blueprints.Contains("AbilityEffectRunAction") &&
                blueprints.Contains("ContextActionApplyBuff") &&
                blueprints.Contains("DurationRate.Rounds") &&
                blueprints.Contains("DiceType.Zero") &&
                blueprints.Contains("DiceCountValue = 0") &&
                blueprints.Contains("BonusValue = 1") &&
                blueprints.Contains("applyBuff.ToCaster = true") &&
                blueprints.Contains("applyBuff.Permanent = false") &&
                blueprints.Contains("applyBuff.IsNotDispelable = true") &&
                blueprints.Contains("applyBuff.AsChild = false") &&
                blueprints.Contains("result.IsClassFeature = false") &&
                blueprints.Contains("ability.ComponentsArray.Length != 3") &&
                !blueprints.Contains(
                    "GunslingerDodgeProneAbilityLogic.Create(marker, armorClassBuff)") &&
                modifier.Contains("internal const int Bonus = 2") &&
                modifier.Contains("ModifierDescriptor.Dodge") &&
                modifier.Contains("Owner.Stats.AC.AddModifier") &&
                modifier.Contains("Owner.Stats.AC.RemoveModifier"),
                "The adapted Dodge bonus is not +2 dodge AC with bounded expiration.");
        }

        private static void ThirdPlaytestGritSharedUi()
        {
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Grit/GritAbilityUiIntegration.cs");
            Assertions.True(source.Contains("AbilityResourceLogic") &&
                source.Contains("RequiredResource = grit") &&
                source.Contains("IsSpendResource = true") &&
                source.Contains("class GritAbilityResourceUiLogic") &&
                source.Contains("public override void Spend"),
                "Paid deeds do not expose the shared native counter without double-spending.");
        }

        private static void ThirdPlaytestEmptyPreconstruction()
        {
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Firing/EmptyFirearmAttackCommandPatch.cs");
            Assertions.True(source.Contains("UnitAttack.CreateAttackCommand") &&
                source.Contains("result = null") && source.Contains("return false") &&
                source.Contains("typeof(UnitUseAbility).GetMethod(\"OnEnded\"") &&
                source.Contains("ReferenceEquals(resolved.Weapon, pending.FirearmWeapon)") &&
                !source.Contains("turn.ActionsStates.Standard.CanUse") &&
                source.Contains("ReferenceEquals(turn.Unit, executor)") &&
                source.Contains("return !isTurnBased || isActorTurn") &&
                source.Contains("executor.Commands.AddToQueue(attack)"),
                "Empty firearm rejection or exact-item native reload continuation is incomplete.");
        }

        private static void FourthPlaytestOverhaulMaintenance()
        {
            string logic = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Recovery/RepairTestMusketAbilityLogic.cs");
            string runtime = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Recovery/RepairTestMusketRuntime.cs");
            string blueprint = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Blueprints/RepairTestMusketAbilityBlueprints.cs");
            string legacy = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Blueprints/OverhaulTestMusketAbilityBlueprints.cs");
            Assertions.True(logic.Contains("DeliverPromptly") &&
                !logic.Contains("WorkDurationSeconds") &&
                !logic.Contains("TimeController.GameTime") &&
                !logic.Contains("yield return null") &&
                logic.Contains("ReferenceEquals(completed.Weapon, start.Weapon)") &&
                runtime.Contains("equipped Broken firearm") &&
                runtime.Contains("IsPartyInCombat") &&
                runtime.Contains("Gunsmith's Kit") &&
                blueprint.Contains("\"Instantaneous\"") &&
                blueprint.Contains("A wrecked firearm needs a full rest"),
                "Repair is not a prompt, exact-item, out-of-combat Broken-only atomic action with a rest-only Wrecked route.");
            Assertions.True(legacy.Contains("Hidden = true") &&
                legacy.Contains("ActionBarAutoFillIgnored = true") &&
                legacy.Contains("RepairTestMusketAbilityLogic.Create") &&
                !legacy.Contains("OverhaulTestMusketAbilityLogic") &&
                !legacy.Contains("Firearm Repair Kit is required"),
                "The legacy Overhaul identity is not a hidden delegate of the unified repair.");
        }

        private static void FourthPlaytestConditionPresentation()
        {
            string normal = FirearmConditionPresentation.Describe(FirearmCondition.Normal);
            string broken = FirearmConditionPresentation.Describe(FirearmCondition.Broken);
            string wrecked = FirearmConditionPresentation.Describe(FirearmCondition.Wrecked);
            Assertions.Equal("Normal", normal,
                "The condition alone cannot establish whether the firearm is loaded.");
            Assertions.True(broken.Contains("Broken") && broken.Contains("increases by 4") &&
                broken.Contains("Quick Clear") && broken.Contains("Repair Firearm"),
                "Broken firearm condition presentation omits mechanical recovery guidance.");
            Assertions.True(wrecked.Contains("Wrecked") && wrecked.Contains("cannot fire or reload") &&
                wrecked.Contains("full rest") && wrecked.Contains("Gunsmithing") &&
                wrecked.Contains("Gunsmith's Kit") && !wrecked.Contains("Repair Firearm") &&
                !wrecked.Contains("minute") && !wrecked.Contains("Overhaul"),
                "A wrecked firearm requires a gunsmith and kit at rest, never field repair.");
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => FirearmConditionPresentation.Describe((FirearmCondition)99),
                "Unknown firearm conditions must fail closed.");
            FirearmDefinition pistol = FirearmDefinitions.CreateEarlyPistol();
            string pistolBroken = FirearmConditionPresentation.Describe(FirearmCondition.Broken, pistol);
            string rifleBroken = FirearmConditionPresentation.Describe(FirearmCondition.Broken, FirearmDefinitions.CreateAdvancedRifle());
            Assertions.True(pistolBroken.Contains("−2") && pistolBroken.Contains("explosion") &&
                !rifleBroken.Contains("−2") && !rifleBroken.Contains("explosion"), "Broken penalties depend on the weapon.");
            foreach (FirearmDefinition early in new[] { FirearmDefinitions.CreateEarlyMusket(), FirearmDefinitions.CreateEarlyBlunderbuss() })
                Assertions.Equal(pistolBroken, FirearmConditionPresentation.Describe(FirearmCondition.Broken, early),
                    early.Kind + ": the Broken text names the same penalties as the pistol's.");
            string normalQualities = FirearmConditionPresentation.DescribeQualities(
                pistol, FirearmState.CreateEmpty());
            foreach (var condition in new[] { FirearmCondition.Normal, FirearmCondition.Broken, FirearmCondition.Wrecked })
            {
                var empty = new FirearmState(FirearmState.CurrentSchemaVersion, 0, null, condition);
                Assertions.False(FirearmConditionPresentation.HasShot(empty), "Never evaluate a shot without a round.");
                Assertions.True(FirearmConditionPresentation.DescribeQualities(pistol, empty)
                    .EndsWith("Base misfire on a natural 1"), "An empty pistol reports its definition only.");
            }
            string brokenQualities = FirearmConditionPresentation.DescribeQualities(
                pistol, FirearmStateMachine.ApplyMisfireDamage(FirearmState.CreateEmpty()));
            var loaded = new FirearmState(FirearmState.CurrentSchemaVersion, 1,
                FirearmStateTokenCatalog.DiagnosticLeadBall, FirearmCondition.Normal);
            Assertions.True(FirearmConditionPresentation.DescribeQualities(pistol, loaded, 0).Contains("Misfire value 0"),
                "zero is a real effective threshold");
            var breath = new FirearmState(FirearmState.CurrentSchemaVersion, 1,
                ReloadAmmunitionProfileCatalog.DragonsBreathCartridge.LoadedAmmunition, FirearmCondition.Normal);
            string dragonPreview = FirearmConditionPresentation.DescribeQualities(
                FirearmDefinitions.CreateEarlyBlunderbuss(), breath);
            Assertions.True(dragonPreview.Contains("either damage die") && !dragonPreview.Contains("Misfire on a natural"),
                "Dragon's Breath has a raw-die rule instead of the ordinary threshold");
            Assertions.True(normalQualities.Contains("Early firearm · One-Handed") &&
                normalQualities.Contains("Capacity 1") &&
                !normalQualities.Contains("· Normal") &&
                !normalQualities.Contains("<null>"),
                "Normal firearm qualities are incomplete.");
            Assertions.True(brokenQualities.EndsWith("Base misfire on a natural 1", StringComparison.Ordinal) &&
                !brokenQualities.Contains("· Broken") && !brokenQualities.Contains("<null>"),
                "A stowed Broken pistol still has a base misfire value of 1.");
            var loadedBroken = new FirearmState(FirearmState.CurrentSchemaVersion, 1,
                FirearmStateTokenCatalog.DiagnosticLeadBall, FirearmCondition.Broken);
            Assertions.True(FirearmConditionPresentation.HasShot(loadedBroken) &&
                FirearmConditionPresentation.DescribeQualities(pistol, loadedBroken).EndsWith("Base misfire on a natural 1"),
                "A loaded but stowed pistol has no wielder-specific modifiers.");
            foreach (bool trained in new[] { true, false })
            {
                int threshold = EffectiveFirearmMisfireValuePolicy.Evaluate(pistol.MisfireValue,
                    loadedBroken.Condition, trained, loadedBroken.LoadedAmmunition, 0);
                string card = FirearmConditionPresentation.DescribeQualities(pistol, loadedBroken, threshold);
                Assertions.True(card.EndsWith(trained ? "Misfire on a natural 1–3" : "Misfire on a natural 1–5"),
                    "Training changes the effective Broken penalty, never the base.");
            }
            Assertions.Throws<ArgumentNullException>(() =>
                FirearmConditionPresentation.DescribeQualities(null,
                    FirearmState.CreateEmpty()),
                "Null firearm definition qualities must fail closed.");
            Assertions.Throws<ArgumentNullException>(() =>
                FirearmConditionPresentation.DescribeQualities(pistol, null),
                "Null firearm state qualities must fail closed.");
            string quickClear = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Deeds/QuickClearAbilityLogic.cs");
            // Pistolero playtest repairs: the owner's exact short banner replaces the long guidance.
            Assertions.True(quickClear.Contains("return \"The firearm to clear must be broken.\";") &&
                !quickClear.Contains("must be Broken by a misfire"),
                "Quick Clear unavailable guidance is not the owner's short banner.");
            string combatLog = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Firearms/FirearmConditionCombatLog.cs");
            string degradationFeedback = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Firearms/FirearmConditionTopNotification.cs");
            string misfire = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Misfires/FirearmMisfireRuntime.cs");
            string deadShot = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Deeds/DeadShotRuntime.cs");
            string scatter = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Scatter/ScatterShotRuntime.cs");
            string quickClearRuntime = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Deeds/QuickClearRuntime.cs");
            string repair = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Recovery/RepairTestMusketRuntime.cs");
            Assertions.True(combatLog.Contains(
                    "NativeCombatLog.Publish(\"firearm\"") &&
                !combatLog.Contains("IWarningNotificationUIHandler") &&
                !combatLog.Contains("HandleWarning") &&
                combatLog.Contains("{0}: {1} ({2}).") &&
                degradationFeedback.Contains("FirearmConditionCombatLog.Publish") &&
                misfire.Contains("PublishAfterCommittedDegradation") &&
                deadShot.Contains("PublishAfterCommittedDegradation") &&
                scatter.Contains("PublishAfterCommittedDegradation") &&
                quickClearRuntime.Contains("FirearmConditionCombatLog.Publish") &&
                repair.Contains("FirearmConditionCombatLog.Publish"),
                "Not every production condition transition publishes one native combat-log notification.");
        }

        private static void FifthPlaytestItemVisualModel()
        {
            string production = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Blueprints/ProductionFirearmBlueprints.cs");
            string observer = ThirdPlaytestSource(
                "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs");
            Assertions.True(production.Contains(
                    "FirearmWeaponPresentation.Apply(clone, spec.Definition,") &&
                production.Contains("FirearmProjectileBlueprints.Register(registry, lightType)") &&
                observer.Contains("itemVisual=\" + itemVisual") &&
                observer.Contains("itemMatch && itemVisual && itemIconDistinct"),
                "Firearm item-level hand-slot visuals can regress to the inherited crossbow model.");
        }

        private static void FifthPlaytestAudibleShotEmitter()
        {
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Audio/FirearmSoundRuntime.cs");
            string assets = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Assets/FirearmAssetRuntime.cs");
            Assertions.True(source.Contains("AkSoundEngine.PostEvent") &&
                source.Contains("AkBankManager.LoadBank") &&
                source.Contains("AK_INVALID_PLAYING_ID") == false &&
                source.Contains("id!=0") &&
                !assets.Contains("AudioSource") && !assets.Contains("AudioClip") &&
                !assets.Contains("PlayOneShot") && !assets.Contains("KMG_FirearmAudio"),
                "Firearm discharge must use native Wwise and retain no Unity playback backend.");
        }

        private static void NativeRigRuntimeCapability()
        {
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Assets/FirearmAssetRuntime.cs");
            Assertions.True(source.Contains("TryPrepareRig") &&
                source.Contains("root-not-identity") &&
                source.Contains("muzzle-not-forward-on-semantic-axis") &&
                source.Contains("support-target-missing") &&
                source.Contains("support-target-implausible") &&
                source.Contains("prefab.AddComponent<EquipmentOffsets>()") &&
                source.Contains("offsets.IkTargetLeftHand = support") &&
                source.Contains("Replace(Capabilities, capabilities)") &&
                source.Contains("HasValidatedPrefab"),
                "Runtime rig preparation must validate each prefab independently and assign exact native left-hand IK before publication.");
        }

        private static void NativeRigReadinessFailsClosed()
        {
            string profile = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Assets/FirearmPresentationProfile.cs");
            Assertions.True(profile.Contains("NativeFallback = 0") &&
                profile.Contains("AutonomousCandidate = 1") &&
                profile.Contains("HumanAccepted = 2") &&
                profile.Contains("FirearmAssetRuntime.HasValidatedPrefab(Kind)") &&
                profile.Contains("FirearmKind.Musket, FirearmPresentationReadiness.AutonomousCandidate") &&
                !profile.Contains("FirearmKind.Musket, FirearmPresentationReadiness.HumanAccepted"),
                "Presentation readiness must require validated capability; Musket is autonomous-candidate only and no weapon may claim human acceptance.");
        }

        private static void NativeRigObserverGuarded()
        {
            string catalog = ThirdPlaytestSource(
                "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestScenarioCatalog.cs");
            string runner = ThirdPlaytestSource(
                "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs");
            string automation = ThirdPlaytestSource(
                "scripts/RuntimeAutomation.Common.ps1");
            Assertions.True(catalog.Contains(
                    "observe-native-firearm-rig-contracts") &&
                runner.Contains("RunNativeFirearmRigContractObservation") &&
                runner.Contains("EquipmentOffsets.IkTargetLeftHand") &&
                runner.Contains("DestroyImmediate(lightInstance)") &&
                runner.Contains("DestroyImmediate(heavyInstance)") &&
                runner.Contains("production-readiness-matches-published-candidates") &&
                automation.Contains("'observe-native-firearm-rig-contracts'") &&
                automation.Contains("ReadinessBehavior = 'mod-load'"),
                "Native donor observation must be allowlisted, save-free, cleanup-owned, and verify the published autonomous candidates.");
        }

        private static void NativeRigCalibrationSession()
        {
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Development/FirearmVisualCalibration.cs");
            Assertions.True(source.Contains("Dictionary<FirearmKind, FirearmCalibrationState> Session") &&
                source.Contains("ExactEquippedFirearmResolver.TryResolve") &&
                source.Contains("FindUnique") && source.Contains("EquipmentOffsets") &&
                source.Contains("ReferenceEquals(offsets.IkTargetLeftHand, support)") &&
                source.Contains("capability.VisualPosition.HasValue") &&
                source.Contains("capability.VisualScale.HasValue") &&
                source.Contains("capability.ButtPosition.HasValue") &&
                source.Contains("butt.localPosition = state.ButtPosition") &&
                source.Contains("ResetAll()"),
                "Calibration must be per-kind, exact-firearm filtered, instance-local, native-IK checked, and resettable.");
        }

        private static void NativeRigCalibrationExport()
        {
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Development/FirearmVisualCalibration.cs");
            Assertions.True(source.Contains("SchemaVersion = 1") &&
                source.Contains("humanAccepted\\\": false") &&
                source.Contains("development\", \"firearm-calibration") &&
                source.Contains("new UTF8Encoding(false)") &&
                source.Contains("IsFinite()"),
                "Calibration export must be deterministic, finite, development-scoped, and never claim human acceptance.");
        }

        private static void NativeRigAnimationAllowlist()
        {
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Development/FirearmVisualCalibration.cs");
            Assertions.True(source.Contains("WeaponAnimationStyle.PiercingOneHanded") &&
                source.Contains("WeaponAnimationStyle.Fencing") &&
                source.Contains("WeaponAnimationStyle.Dagger") &&
                source.Contains("WeaponAnimationStyle.Crossbow") &&
                !source.Contains("ThrownStraight"),
                "The calibration lab must expose only the mission allowlist and exclude ThrownStraight.");
        }

        private static void NativeRigCalibrationNativeRefresh()
        {
            string source = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Development/FirearmVisualCalibration.cs");
            Assertions.True(source.Contains("Dictionary<FirearmKind, GameObject> NativeModels") &&
                source.Contains("NativeModels[kind] = visual.Model") &&
                source.Contains("unit.View.HandsEquipment.UpdateAll()") &&
                source.Contains("native fallback restored") &&
                !source.Contains("NativeModels[kind] = null"),
                "Development toggle must retain and restore the non-null native model through the native hands-equipment refresh.");
        }

        private static void NativeRigMusketCandidate()
        {
            string profile = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Assets/FirearmPresentationProfile.cs");
            string runner = ThirdPlaytestSource(
                "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs");
            Assertions.True(profile.Contains(
                    "FirearmKind.Musket, FirearmPresentationReadiness.AutonomousCandidate") &&
                !profile.Contains("FirearmKind.Musket, FirearmPresentationReadiness.HumanAccepted") &&
                runner.Contains("RunDisposableFirearmVisualRigs") &&
                runner.Contains("id + \"-native-left-hand-ik\"") &&
                runner.Contains("human-visual-gate") &&
                runner.Contains("grip/clipping/scale/pose/animation require human review"),
                "Musket may be an autonomous candidate only with guarded structural IK evidence and an explicit human visual gate.");
        }

        private static void NativeRigLongGunCandidates()
        {
            string profile = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Assets/FirearmPresentationProfile.cs");
            string runner = ThirdPlaytestSource(
                "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs");
            Assertions.True(profile.Contains("FirearmKind.Blunderbuss, FirearmPresentationReadiness.AutonomousCandidate") &&
                profile.Contains("FirearmKind.Rifle, FirearmPresentationReadiness.AutonomousCandidate") &&
                runner.Contains("AppendLongGunRigAssertions(assertions, FirearmKind.Blunderbuss") &&
                runner.Contains("AppendLongGunRigAssertions(assertions, FirearmKind.Rifle") &&
                runner.Contains("ReferenceEquals(offsets.IkTargetLeftHand, support)"),
                "Blunderbuss and Rifle require independent candidate profiles and exact per-instance native IK assertions.");
        }

        private static void NativeRigShortGunCandidates()
        {
            string profile = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Assets/FirearmPresentationProfile.cs");
            string runner = ThirdPlaytestSource(
                "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs");
            Assertions.True(profile.Contains("FirearmKind.Pistol, FirearmPresentationReadiness.AutonomousCandidate") &&
                profile.Contains("FirearmKind.Revolver, FirearmPresentationReadiness.AutonomousCandidate") &&
                profile.Contains("WeaponAnimationStyle.PiercingOneHanded") &&
                runner.Contains("AppendShortGunRigAssertions(assertions, FirearmKind.Pistol") &&
                runner.Contains("AppendShortGunRigAssertions(assertions, FirearmKind.Revolver") &&
                runner.Contains("support == null") && !profile.Contains("ThrownStraight"),
                "Pistol and Revolver require independent no-support rigs and the allowlisted PiercingOneHanded candidate, never ThrownStraight.");
        }

        private static void NativeRigObsoleteScanRetired()
        {
            string retired = System.IO.Path.Combine(Environment.CurrentDirectory,
                "src/KingmakerGunslinger/Assets/FirearmVisualEquipmentHandler.cs");
            string project = ThirdPlaytestSource(
                "src/KingmakerGunslinger/KingmakerGunslinger.csproj");
            Assertions.True(!System.IO.File.Exists(retired) &&
                !project.Contains("FirearmVisualEquipmentHandler"),
                "The whole-character renderer-name scan must remain deleted and uncompiled.");
        }

        private static void NativeRigHolsterHiddenExact()
        {
            string profile = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Assets/FirearmPresentationProfile.cs");
            string presentation = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Blueprints/FirearmWeaponPresentation.cs");
            string lifecycle = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Assets/FirearmHiddenHolsterPatch.cs");
            Assertions.True(profile.Contains("enum FirearmHolsterPolicy") &&
                profile.Contains("NativeFallback = 0") &&
                profile.Contains("Custom = 1") &&
                profile.Contains("Hidden = 2") &&
                profile.Contains("FirearmKind.Musket") &&
                profile.Contains("FirearmHolsterPolicy.Custom, null, false") &&
                profile.Contains("FirearmKind.Rifle") &&
                profile.Split(new[] { "FirearmHolsterPolicy.Custom, null, false" },
                    StringSplitOptions.None).Length - 1 >= 3 &&
                profile.Contains("GetBeltPrefab(Kind)") &&
                presentation.Contains("if (belt != null)") &&
                presentation.Contains("if (profile.HideHolsteredModel)") &&
                presentation.Contains("Set(visual, \"m_WeaponBeltModel\", null)") &&
                presentation.Contains("Set(visual, \"m_WeaponSheathModel\", null)") &&
                presentation.Contains("Materialize(visual, \"m_PossibleAttachSlots\", source.AttachSlots)") &&
                !presentation.Contains("SetEmptyCollection") &&
                !presentation.Contains("Set(visual, \"m_OverrideAttachSlots\", true)") &&
                lifecycle.Contains("method.Name == \"ShowItem\"") &&
                lifecycle.Contains("method.GetParameters()[0].ParameterType == typeof(bool)") &&
                lifecycle.Contains("ref bool isVisible") &&
                lifecycle.Contains("KingmakerFirearmRuntimeItemResolver") &&
                lifecycle.Contains(".Holster == FirearmHolsterPolicy.Hidden") &&
                lifecycle.Contains("slot.IsInHand) return false") &&
                lifecycle.Contains("__instance.IsActiveSet ||") &&
                lifecycle.Contains("isVisible = false") &&
                !lifecycle.Contains("ReattachSheath") &&
                !lifecycle.Contains("DestroySheathModel") &&
                presentation.Contains("Native crossbow") &&
                !presentation.Contains("GetComponentsInChildren<Renderer>") &&
                // Only the slot's own renderer list may be touched; nothing on the character is searched.
                lifecycle.Contains("\"m_VisualModelRenderers\"") &&
                !lifecycle.Contains("GetComponent") && !lifecycle.Contains("FindObject"),
                "Canonical long-gun back models and exact hidden handgun storage must remain isolated without renderer scanning or native donor mutation.");
        }

        private static void NativeRigVisibilityRepair()
        {
            string builder = ThirdPlaytestSource("tools/unity/BuildFirearmBundles.cs");
            string runtime = ThirdPlaytestSource(
                "src/KingmakerGunslinger/Assets/FirearmAssetRuntime.cs");
            string runner = ThirdPlaytestSource(
                "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs");
            Assertions.True(builder.Contains(
                    "PiercingOneHandedHeld(Anchored(Spec(\"Pistol\"") &&
                builder.Contains("WeaponPresentationDonorFrames") &&
                builder.Contains("RetainHighestDetailRenderers(visual, spec)") &&
                builder.Contains("policy=retain-lod0-and-remove-lodgroup") &&
                builder.Contains("KMG_RIG_RENDERER") &&
                builder.Contains("mesh=") && builder.Contains("materials=") &&
                builder.Contains("MakeHeldLongGunMeshesTwoSided") &&
                builder.Contains("policy=opaque-standard-with-reversed-backfaces") &&
                builder.Contains("material.shader = Shader.Find(\"Standard\")") &&
                builder.Contains("vertices=") && builder.Contains("normals=") &&
                builder.Contains("ValidateVisibleScales") &&
                builder.Contains("KMG_RIG_BINDING") &&
                builder.Contains("KMG_RIG_TRANSFORM") &&
                builder.Contains("KMG_RIG_BOUNDS") &&
                builder.Contains("RemoveDuplicatePreviewGeometry") &&
                builder.Contains("retain-unsuffixed-low-poly-assembly") &&
                builder.Contains("\"model.dae\"") &&
                builder.Contains("\"Final2 Sketchfab.fbx\"") &&
                builder.Contains("Pistol equipped Visual must be derived from its semantic basis") &&
                runtime.Contains("lod-group-present") &&
                runtime.Contains("negative-mirrored-zero-or-nonfinite-scale") &&
                runtime.Contains("renderer-disabled-or-inactive") &&
                runtime.Contains("non-opaque-standard-shader") &&
                runner.Contains("DescribeFirearmRenderers") &&
                runner.Contains("-visible-renderers") &&
                runner.Contains("visibleCount=") &&
                runner.Contains("boundsSize=") &&
                runner.Contains("runtime-loaded AssetBundle prefab renderer/material/bounds audit"),
                "Finishing repair must prove source binding, isolate Pistol roll, clean Revolver duplicates, retain LOD0, generate opaque two-sided long-gun geometry, audit hierarchy/bounds, and reject inactive renderers.");
            Assertions.True(builder.Contains(
                    "native-shortspear-held-basis") &&
                builder.Contains("HasSemanticAnchors") &&
                builder.Contains("SourceGripPoint") &&
                builder.Contains("SourceSupportPoint") &&
                builder.Contains("SourceButtPoint") &&
                builder.Contains("SourceMuzzlePoint") &&
                builder.Contains("CanonicalRelativeToGrip") &&
                builder.Contains("TransformAnchoredPoint") &&
                builder.Contains("KMG_RIG_ANCHORS") &&
                builder.Contains("musket-normalized.fbx") &&
                builder.Contains("blunderbuss-normalized.fbx") &&
                builder.Contains("rifle-normalized.fbx") &&
                builder.Contains("Vector3.zero, Vector3.zero, 1f") &&
                builder.Contains("KMG_Back") &&
                builder.Contains("BackMount") &&
                builder.Contains("NativeHeavyCrossbowHeldEuler") &&
                builder.Contains("NativeHeavyCrossbowStoredRendererCenter") &&
                runtime.Contains("TryLoadBackPrefab") &&
                runtime.Contains("identity-root+Visual+BackMount+renderer") &&
                runtime.Contains("semantic-length-or-butt-implausible") &&
                runner.Contains("-semantic-anchors") &&
                runner.Contains("long-gun-relative-semantic-length") &&
                runner.Contains("-canonical-held-frame") &&
                runner.Contains("-independent-back-prefab") &&
                runner.Contains("-piercing-one-handed-held-frame") &&
                runner.Contains("native OH_SpearShortCommon held grip and live-fire-calibrated +Y/+Z donor basis") &&
                runner.Contains("PiercingOneHandedFirearmForward") &&
                runner.Contains("PiercingOneHandedFirearmUp"),
                "Basis-calibrated Pistol or normalized long-gun held/back contract is missing.");
            Assertions.True(!System.IO.File.Exists(System.IO.Path.Combine(
                Environment.CurrentDirectory,
                "tools/unity/KmgDoubleSidedDiffuse.shader")),
                "The runtime-invisible custom held shader must remain retired.");
        }

        private static void FirearmAudioDischargeRouteShape()
        {
            string ordinary=ThirdPlaytestSource("src/KingmakerGunslinger/Misfires/FirearmMisfireRuntime.cs");
            string scatter=ThirdPlaytestSource("src/KingmakerGunslinger/Scatter/ScatterShotRuntime.cs");
            string dead=ThirdPlaytestSource("src/KingmakerGunslinger/Deeds/DeadShotRuntime.cs");
            string startling=ThirdPlaytestSource("src/KingmakerGunslinger/Deeds/StartlingShotRuntime.cs");
            string menacing=ThirdPlaytestSource("src/KingmakerGunslinger/Deeds/MenacingShotAbilityLogic.cs");
            string bleeding=ThirdPlaytestSource("src/KingmakerGunslinger/Deeds/StopBleedingRuntime.cs");
            string runner=ThirdPlaytestSource("src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs");
            Assertions.True(ordinary.Contains("ordinary-attack") && ordinary.Contains("if (!decision.IsMisfire)") &&
                scatter.Contains("scatter-shot") && scatter.Contains("if (volley.AllRollsMisfire)") &&
                dead.Contains("if (!outcome.Misfires)") && dead.Contains("\"dead-shot\"") &&
                startling.Contains("RecordApplied();") && startling.Contains("\"startling-shot\"") &&
                menacing.Contains("completed = true;") && menacing.Contains("\"menacing-shot\"") &&
                bleeding.Contains("RecordApplied();") && bleeding.Contains("\"stop-bleeding\""),
                "A committed physical discharge route is missing its post-commit Wwise notification gate.");
            const string Notification="TryPostCommittedDischarge(";
            Assertions.Equal(1,scatter.Split(new[]{Notification},StringSplitOptions.None).Length-1,
                "Scatter owns more than one committed-discharge notification seam.");
            Assertions.Equal(1,dead.Split(new[]{Notification},StringSplitOptions.None).Length-1,
                "Dead Shot owns more than one committed-discharge notification seam.");
            Assertions.Equal(1,startling.Split(new[]{Notification},StringSplitOptions.None).Length-1,
                "Startling Shot owns more than one committed-discharge notification seam.");
            Assertions.Equal(1,menacing.Split(new[]{Notification},StringSplitOptions.None).Length-1,
                "Menacing Shot owns more than one committed-discharge notification seam.");
            Assertions.Equal(1,bleeding.Split(new[]{Notification},StringSplitOptions.None).Length-1,
                "Stop Bleeding owns more than one committed-discharge notification seam.");
            Assertions.True(
                runner.Contains("production-manifest-runtime-boundary") &&
                runner.Contains("firearm-bank-stage-and-ready") &&
                runner.Contains("ordinary-miss-event-accepted") &&
                runner.Contains("Stats.BaseAttackBonus.BaseValue=-100") &&
                runner.Contains("fixtureBaseAttackBonus=-100") &&
                runner.Contains("rejected-and-uncommitted-attacks-silent") &&
                runner.Contains("native-crossbow-audio-isolation") &&
                runner.Contains("scatter-audio-once-per-volley") &&
                runner.Contains("deed-audio-commit-boundaries") &&
                runner.Contains("GetCommittedDischargeAttempts"),
                "The focused guarded audio scenario lacks a required production boundary.");
        }

        private static TestCase Case(string name, Action body, bool requiresNativeIl = false)
        {
            return new TestCase(name, body, requiresNativeIl);
        }

        private static TestCase Fixture(string name)
        {
            return new TestCase(name, () => { });
        }

        /// <summary>
        /// The focused-selection filter itself. A filter that quietly selected
        /// nothing, or that let a sprint gate run a subset while reporting
        /// green, would be worse than having no filter at all.
        /// </summary>
        private static void FocusedSelectionFilterSelectsWhatItSays()
        {
            // Named through a helper rather than written out, because the
            // repository validators count the registration call literally to
            // know how many tests exist, and these three are fixtures rather
            // than registered tests.
            TestCase[] cases = {
                Fixture("expanded-summoning.sprint14-fire-beetle"),
                Fixture("expanded-summoning.sprint14-ant-worker"),
                Fixture("firearm.reload-profile")
            };
            Assertions.True(ReferenceEquals(Select(cases, null), cases) &&
                ReferenceEquals(Select(cases, string.Empty), cases) &&
                ReferenceEquals(Select(cases, "  ;, "), cases),
                "An absent or empty filter must select every test, so the " +
                "default invocation stays the complete suite.");
            Assertions.Equal(2, Select(cases, "sprint14").Length,
                "A substring must select every case that carries it.");
            Assertions.Equal(1, Select(cases, "SPRINT14-ANT").Length,
                "Matching must ignore case.");
            Assertions.Equal(3, Select(cases, "sprint14;firearm").Length,
                "Terms must combine, separated by a semicolon.");
            Assertions.Equal(3, Select(cases, "sprint14, firearm").Length,
                "Terms must combine, separated by a comma.");
            Assertions.Equal(0, Select(cases, "sprint99").Length,
                "A filter that matches nothing must select nothing, which " +
                "the runner reports as a failure rather than an empty pass.");
        }

        private static ReloadProfile StandardReload(int rounds)
        {
            return new ReloadProfile(ReloadActionType.Standard, true, rounds);
        }

        private static ReloadProfile FullRoundReload(int rounds)
        {
            return new ReloadProfile(ReloadActionType.FullRound, true, rounds);
        }

        private static ReloadProfile MoveReload(int rounds)
        {
            return new ReloadProfile(ReloadActionType.Move, true, rounds);
        }

        private static FirearmDefinition EarlyMusket()
        {
            return FirearmDefinitions.CreateEarlyMusket();
        }

        private static AmmunitionId LeadBall()
        {
            return new AmmunitionId("kmg.ammunition.lead-ball");
        }

        private static AmmunitionId PaperCartridge()
        {
            return new AmmunitionId("kmg.ammunition.paper-cartridge");
        }

        private static AmmunitionId AlchemicalRound()
        {
            return new AmmunitionId("kmg.ammunition.alchemical-round");
        }

        private static FirearmStateRules StateRules(int capacity, params AmmunitionId[] ammunition)
        {
            return new FirearmStateRules(capacity, ammunition);
        }

        private static FirearmState LoadedState(
            int rounds,
            AmmunitionId ammunition,
            FirearmCondition condition)
        {
            return new FirearmState(
                FirearmState.CurrentSchemaVersion,
                rounds,
                ammunition,
                condition);
        }

        private static FirearmStateTokenCatalog TokenCatalog()
        {
            return FirearmStateTokenCatalog.CreateCapacityOneDiagnostic();
        }

        private static FirearmState TokenLoadedNormal()
        {
            return new FirearmState(
                FirearmState.CurrentSchemaVersion,
                1,
                FirearmStateTokenCatalog.DiagnosticLeadBall,
                FirearmCondition.Normal);
        }

        private static FirearmState TokenBrokenEmpty()
        {
            return new FirearmState(
                FirearmState.CurrentSchemaVersion,
                0,
                null,
                FirearmCondition.Broken);
        }

        private static FirearmState TokenBrokenLoaded()
        {
            return new FirearmState(
                FirearmState.CurrentSchemaVersion,
                1,
                FirearmStateTokenCatalog.DiagnosticLeadBall,
                FirearmCondition.Broken);
        }

        private static FirearmState TokenWrecked()
        {
            return new FirearmState(
                FirearmState.CurrentSchemaVersion,
                0,
                null,
                FirearmCondition.Wrecked);
        }

        private static void AssertTransitionError(
            FirearmStateTransitionError expected,
            Action action,
            string message)
        {
            FirearmStateTransitionException exception =
                Assertions.Throws<FirearmStateTransitionException>(action, message);
            Assertions.Equal(expected, exception.Error, message + " Error code mismatch.");
        }

        private static void AmmunitionSnapshotValid()
        {
            var snapshot = new BasicAmmunitionInventorySnapshot(3, 2);
            Assertions.Equal(3, snapshot.BlackPowderCharges, "Powder count mismatch.");
            Assertions.Equal(2, snapshot.LeadBalls, "Lead-ball count mismatch.");
            Assertions.Equal(2, Math.Min(snapshot.BlackPowderCharges, snapshot.LeadBalls), "Complete-load count mismatch.");
            Assertions.True(snapshot.HasOneLoad, "A 3/2 snapshot must contain a complete load.");
        }

        private static void AmmunitionSnapshotCapture()
        {
            var inventory = new FakeBasicAmmunitionInventory(4, 7);
            BasicAmmunitionInventorySnapshot snapshot =
                BasicAmmunitionInventorySnapshot.Capture(inventory);
            Assertions.Equal(4, snapshot.BlackPowderCharges, "Captured powder count mismatch.");
            Assertions.Equal(7, snapshot.LeadBalls, "Captured lead-ball count mismatch.");
        }

        private static void AmmunitionSnapshotValueEquality()
        {
            var first = new BasicAmmunitionInventorySnapshot(4, 7);
            var second = new BasicAmmunitionInventorySnapshot(4, 7);
            var different = new BasicAmmunitionInventorySnapshot(4, 6);
            Assertions.Equal(first, second, "Equal ammunition snapshots must compare equal.");
            Assertions.Equal(first.GetHashCode(), second.GetHashCode(), "Equal snapshots need equal hashes.");
            Assertions.False(first.Equals(different), "Different snapshots must not compare equal.");
        }

        private static void AmmunitionSnapshotFormat()
        {
            Assertions.Equal(
                "blackPowder=5; leadBalls=3; completeLoads=3",
                new BasicAmmunitionInventorySnapshot(5, 3).ToString(),
                "Ammunition snapshot formatting changed.");
        }

        private static void AmmunitionSnapshotNegativePowderRejected()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new BasicAmmunitionInventorySnapshot(-1, 0),
                "Negative powder count must be rejected.");
        }

        private static void AmmunitionSnapshotNegativeBallRejected()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new BasicAmmunitionInventorySnapshot(0, -1),
                "Negative lead-ball count must be rejected.");
        }

        private static void AmmunitionSnapshotUnknownComponentRejected()
        {
            var snapshot = new BasicAmmunitionInventorySnapshot(1, 1);
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => snapshot.Count((BasicAmmunitionComponent)99),
                "Unknown ammunition components must be rejected.");
        }

        private static void AmmunitionSnapshotNullInventoryRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => BasicAmmunitionInventorySnapshot.Capture(null),
                "A null ammunition inventory must be rejected.");
        }

        private static void AmmunitionSnapshotNegativeStoreCountRejected()
        {
            var inventory = new FakeBasicAmmunitionInventory(1, 1)
            {
                ReportNegativePowder = true
            };
            Assertions.Throws<InvalidOperationException>(
                () => BasicAmmunitionInventorySnapshot.Capture(inventory),
                "A runtime inventory returning a negative count must fail closed.");
        }

        private static void AmmunitionTransactionSuccess()
        {
            var inventory = new FakeBasicAmmunitionInventory(1, 1);
            BasicAmmunitionTransactionResult result =
                new BasicAmmunitionTransactionService().TryConsumeOneLoad(inventory);
            Assertions.True(result.Succeeded, "A complete load must be consumed.");
            Assertions.Equal(BasicAmmunitionTransactionStatus.Consumed, result.Status, "Transaction status mismatch.");
            Assertions.Equal(new BasicAmmunitionInventorySnapshot(1, 1), result.Before, "Before snapshot mismatch.");
            Assertions.Equal(new BasicAmmunitionInventorySnapshot(0, 0), result.After, "After snapshot mismatch.");
            Assertions.Equal(0, inventory.Powder, "Powder should be consumed exactly once.");
            Assertions.Equal(0, inventory.Balls, "Lead ball should be consumed exactly once.");
        }

        private static void AmmunitionTransactionMultipleCounts()
        {
            var inventory = new FakeBasicAmmunitionInventory(8, 5);
            BasicAmmunitionTransactionResult result =
                new BasicAmmunitionTransactionService().TryConsumeOneLoad(inventory);
            Assertions.True(result.Succeeded, "A complete load must be consumed from larger stacks.");
            Assertions.Equal(7, inventory.Powder, "Large powder stack decrement mismatch.");
            Assertions.Equal(4, inventory.Balls, "Large lead-ball stack decrement mismatch.");
        }

        private static void AmmunitionTransactionMissingPowder()
        {
            var inventory = new FakeBasicAmmunitionInventory(0, 4);
            BasicAmmunitionTransactionResult result =
                new BasicAmmunitionTransactionService().TryConsumeOneLoad(inventory);
            Assertions.False(result.Succeeded, "Missing powder must reject the transaction.");
            Assertions.Equal(BasicAmmunitionTransactionStatus.InsufficientComponents, result.Status, "Insufficient status mismatch.");
            Assertions.Equal(0, inventory.RemoveCalls, "A rejected transaction must perform no removes.");
            Assertions.Equal(0, inventory.Powder, "Rejected transaction changed powder.");
            Assertions.Equal(4, inventory.Balls, "Rejected transaction changed lead balls.");
        }

        private static void AmmunitionTransactionMissingBall()
        {
            var inventory = new FakeBasicAmmunitionInventory(4, 0);
            BasicAmmunitionTransactionResult result =
                new BasicAmmunitionTransactionService().TryConsumeOneLoad(inventory);
            Assertions.False(result.Succeeded, "Missing lead ball must reject the transaction.");
            Assertions.Equal(0, inventory.RemoveCalls, "A rejected transaction must perform no removes.");
            Assertions.Equal(4, inventory.Powder, "Rejected transaction changed powder.");
            Assertions.Equal(0, inventory.Balls, "Rejected transaction changed lead balls.");
        }

        private static void AmmunitionTransactionEmpty()
        {
            var inventory = new FakeBasicAmmunitionInventory(0, 0);
            BasicAmmunitionTransactionResult result =
                new BasicAmmunitionTransactionService().TryConsumeOneLoad(inventory);
            Assertions.False(result.Succeeded, "An empty inventory must reject the transaction.");
            Assertions.Equal(result.Before, result.After, "Rejected empty transaction must preserve counts.");
        }

        private static void AmmunitionTransactionNullInventoryRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => new BasicAmmunitionTransactionService().TryConsumeOneLoad(null),
                "A null inventory must be rejected.");
        }

        private static void AmmunitionTransactionFirstRemoveFailureRollsBack()
        {
            var inventory = new FakeBasicAmmunitionInventory(3, 3)
            {
                ThrowOnRemoveCall = 1
            };
            BasicAmmunitionTransactionException exception =
                Assertions.Throws<BasicAmmunitionTransactionException>(
                    () => new BasicAmmunitionTransactionService().TryConsumeOneLoad(inventory),
                    "A first-remove failure must be surfaced.");
            Assertions.False(exception.RollbackFailed, "No-op rollback should succeed.");
            Assertions.Equal(3, inventory.Powder, "First-remove failure changed powder.");
            Assertions.Equal(3, inventory.Balls, "First-remove failure changed lead balls.");
        }

        private static void AmmunitionTransactionSecondRemoveFailureRollsBack()
        {
            var inventory = new FakeBasicAmmunitionInventory(3, 3)
            {
                ThrowOnRemoveCall = 2
            };
            BasicAmmunitionTransactionException exception =
                Assertions.Throws<BasicAmmunitionTransactionException>(
                    () => new BasicAmmunitionTransactionService().TryConsumeOneLoad(inventory),
                    "A second-remove failure must be surfaced.");
            Assertions.False(exception.RollbackFailed, "Rollback should restore the first component.");
            Assertions.Equal(3, inventory.Powder, "Rollback did not restore powder.");
            Assertions.Equal(3, inventory.Balls, "Rollback changed lead balls.");
        }

        private static void AmmunitionTransactionAfterMutationFailureRollsBack()
        {
            var inventory = new FakeBasicAmmunitionInventory(3, 3)
            {
                ThrowOnRemoveCall = 2,
                MutateBeforeRemoveFailure = true
            };
            BasicAmmunitionTransactionException exception =
                Assertions.Throws<BasicAmmunitionTransactionException>(
                    () => new BasicAmmunitionTransactionService().TryConsumeOneLoad(inventory),
                    "A post-mutation failure must be surfaced.");
            Assertions.False(exception.RollbackFailed, "Rollback should restore both components.");
            Assertions.Equal(3, inventory.Powder, "Rollback did not restore powder.");
            Assertions.Equal(3, inventory.Balls, "Rollback did not restore lead balls.");
        }

        private static void AmmunitionTransactionVerificationFailureRollsBack()
        {
            var inventory = new FakeBasicAmmunitionInventory(4, 4)
            {
                ExtraPowderRemovedOnFirstRemove = 1
            };
            BasicAmmunitionTransactionException exception =
                Assertions.Throws<BasicAmmunitionTransactionException>(
                    () => new BasicAmmunitionTransactionService().TryConsumeOneLoad(inventory),
                    "An incorrect runtime decrement must fail verification.");
            Assertions.False(exception.RollbackFailed, "Verification rollback should succeed.");
            Assertions.Equal(4, inventory.Powder, "Verification rollback did not restore powder.");
            Assertions.Equal(4, inventory.Balls, "Verification rollback did not restore lead balls.");
        }

        private static void AmmunitionTransactionRollbackFailureSurfaced()
        {
            var inventory = new FakeBasicAmmunitionInventory(2, 2)
            {
                ThrowOnRemoveCall = 2,
                ThrowOnAdd = true
            };
            BasicAmmunitionTransactionException exception =
                Assertions.Throws<BasicAmmunitionTransactionException>(
                    () => new BasicAmmunitionTransactionService().TryConsumeOneLoad(inventory),
                    "A rollback failure must be surfaced distinctly.");
            Assertions.True(exception.RollbackFailed, "Rollback failure flag was not set.");
            Assertions.True(exception.RollbackException != null, "Rollback exception was not retained.");
            Assertions.Equal(1, inventory.Powder, "Synthetic rollback failure should leave the partial mutation observable.");
            Assertions.Equal(2, inventory.Balls, "Synthetic rollback failure changed the unmutated component.");
        }

        private static void AmmunitionResultSuccessValidation()
        {
            var result = new BasicAmmunitionTransactionResult(
                BasicAmmunitionTransactionStatus.Consumed,
                new BasicAmmunitionInventorySnapshot(4, 6),
                new BasicAmmunitionInventorySnapshot(3, 5));
            Assertions.True(result.Succeeded, "Consumed result must report success.");
            Assertions.Throws<ArgumentException>(
                () => new BasicAmmunitionTransactionResult(
                    BasicAmmunitionTransactionStatus.Consumed,
                    new BasicAmmunitionInventorySnapshot(4, 6),
                    new BasicAmmunitionInventorySnapshot(2, 5)),
                "Consumed result must reject an incorrect decrement.");
        }

        private static void AmmunitionResultInsufficientValidation()
        {
            var before = new BasicAmmunitionInventorySnapshot(0, 6);
            var result = new BasicAmmunitionTransactionResult(
                BasicAmmunitionTransactionStatus.InsufficientComponents,
                before,
                before);
            Assertions.False(result.Succeeded, "Insufficient result must report failure.");
            Assertions.Throws<ArgumentException>(
                () => new BasicAmmunitionTransactionResult(
                    BasicAmmunitionTransactionStatus.InsufficientComponents,
                    before,
                    new BasicAmmunitionInventorySnapshot(0, 5)),
                "Insufficient result must reject changed counts.");
        }

        private static void AmmunitionResultUnknownStatusRejected()
        {
            var snapshot = new BasicAmmunitionInventorySnapshot(1, 1);
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new BasicAmmunitionTransactionResult(
                    (BasicAmmunitionTransactionStatus)99,
                    snapshot,
                    snapshot),
                "Unknown transaction status must be rejected.");
        }

        private static void AmmunitionResultNullSnapshotsRejected()
        {
            var snapshot = new BasicAmmunitionInventorySnapshot(1, 1);
            Assertions.Throws<ArgumentNullException>(
                () => new BasicAmmunitionTransactionResult(
                    BasicAmmunitionTransactionStatus.InsufficientComponents,
                    null,
                    snapshot),
                "Null before snapshot must be rejected.");
            Assertions.Throws<ArgumentNullException>(
                () => new BasicAmmunitionTransactionResult(
                    BasicAmmunitionTransactionStatus.InsufficientComponents,
                    snapshot,
                    null),
                "Null after snapshot must be rejected.");
        }

        private static void AmmunitionResultFormat()
        {
            var result = new BasicAmmunitionTransactionResult(
                BasicAmmunitionTransactionStatus.Consumed,
                new BasicAmmunitionInventorySnapshot(2, 3),
                new BasicAmmunitionInventorySnapshot(1, 2));
            Assertions.Equal(
                "status=Consumed; before=[blackPowder=2; leadBalls=3; completeLoads=2]; after=[blackPowder=1; leadBalls=2; completeLoads=1]",
                result.ToString(),
                "Transaction result formatting changed.");
        }

        private static FirearmStateRules BasicMusketStateRules()
        {
            return new FirearmStateRules(
                1,
                new[] { FirearmStateTokenCatalog.DiagnosticLeadBall });
        }

        private static FirearmReloadResult Reload(
            FakeFirearmReloadStateStore stateStore,
            FakeBasicAmmunitionInventory inventory)
        {
            return new FirearmReloadTransactionService().TryReloadOneBasicRound(
                stateStore,
                inventory,
                BasicMusketStateRules(),
                FirearmStateTokenCatalog.DiagnosticLeadBall);
        }

        private static void ReloadTransactionSuccess()
        {
            var stateStore = new FakeFirearmReloadStateStore(FirearmState.CreateEmpty());
            var inventory = new FakeBasicAmmunitionInventory(4, 3);
            FirearmReloadResult result = Reload(stateStore, inventory);
            Assertions.True(result.Succeeded, "A complete basic load must reload an empty Normal firearm.");
            Assertions.Equal(FirearmReloadStatus.Loaded, result.Status, "Reload status mismatch.");
            Assertions.Equal(1, stateStore.State.LoadedRounds, "The exact firearm must contain one round.");
            Assertions.Equal(FirearmStateTokenCatalog.DiagnosticLeadBall, stateStore.State.LoadedAmmunition, "Loaded ammunition mismatch.");
            Assertions.Equal(3, inventory.Powder, "Reload consumed an incorrect powder count.");
            Assertions.Equal(2, inventory.Balls, "Reload consumed an incorrect Lead Ball count.");
            Assertions.Equal(1, stateStore.ReplaceCalls, "Successful reload must write state exactly once.");
        }

        private static void ReloadTransactionAlreadyLoaded()
        {
            FirearmState loaded = FirearmStateMachine.Load(
                FirearmState.CreateEmpty(),
                BasicMusketStateRules(),
                FirearmStateTokenCatalog.DiagnosticLeadBall,
                1);
            var stateStore = new FakeFirearmReloadStateStore(loaded);
            var inventory = new FakeBasicAmmunitionInventory(4, 4);
            FirearmReloadResult result = Reload(stateStore, inventory);
            Assertions.Equal(FirearmReloadStatus.AlreadyLoaded, result.Status, "Already-loaded status mismatch.");
            Assertions.Equal(0, stateStore.ReplaceCalls, "Rejected reload must not write firearm state.");
            Assertions.Equal(0, inventory.RemoveCalls, "Rejected reload must not consume inventory.");
        }

        private static void ReloadTransactionBroken()
        {
            FirearmState broken = FirearmStateMachine.ApplyMisfireDamage(FirearmState.CreateEmpty());
            var stateStore = new FakeFirearmReloadStateStore(broken);
            var inventory = new FakeBasicAmmunitionInventory(2, 2);
            FirearmReloadResult result = Reload(stateStore, inventory);
            Assertions.True(result.Succeeded, "An empty Broken firearm must remain loadable.");
            Assertions.Equal(FirearmReloadStatus.Loaded, result.Status, "Broken reload status mismatch.");
            Assertions.Equal(FirearmCondition.Broken, stateStore.State.Condition, "Reload repaired the Broken firearm unexpectedly.");
            Assertions.Equal(1, stateStore.State.LoadedRounds, "Broken reload did not load exactly one round.");
            Assertions.Equal(FirearmStateTokenCatalog.DiagnosticLeadBall, stateStore.State.LoadedAmmunition, "Broken reload ammunition mismatch.");
            Assertions.Equal(1, inventory.Powder, "Broken reload consumed an incorrect powder count.");
            Assertions.Equal(1, inventory.Balls, "Broken reload consumed an incorrect Lead Ball count.");
            Assertions.Equal(1, stateStore.ReplaceCalls, "Broken reload must write state exactly once.");
        }

        private static void ReloadTransactionLoadedBrokenAlreadyLoaded()
        {
            FirearmState broken = FirearmStateMachine.ApplyMisfireDamage(FirearmState.CreateEmpty());
            FirearmState loadedBroken = FirearmStateMachine.Load(
                broken,
                BasicMusketStateRules(),
                FirearmStateTokenCatalog.DiagnosticLeadBall,
                1);
            var stateStore = new FakeFirearmReloadStateStore(loadedBroken);
            var inventory = new FakeBasicAmmunitionInventory(2, 2);
            FirearmReloadResult result = Reload(stateStore, inventory);
            Assertions.Equal(FirearmReloadStatus.AlreadyLoaded, result.Status, "Loaded Broken firearm status mismatch.");
            Assertions.Equal(loadedBroken, stateStore.State, "Already-loaded Broken rejection changed firearm state.");
            Assertions.Equal(0, stateStore.ReplaceCalls, "Already-loaded Broken firearm must not be written.");
            Assertions.Equal(0, inventory.RemoveCalls, "Already-loaded Broken firearm consumed ammunition.");
        }

        private static void ReloadTransactionWrecked()
        {
            FirearmState wrecked = FirearmStateMachine.Wreck(FirearmState.CreateEmpty());
            var stateStore = new FakeFirearmReloadStateStore(wrecked);
            var inventory = new FakeBasicAmmunitionInventory(2, 2);
            FirearmReloadResult result = Reload(stateStore, inventory);
            Assertions.Equal(FirearmReloadStatus.Wrecked, result.Status, "Wrecked status mismatch.");
            Assertions.Equal(0, inventory.RemoveCalls, "Wrecked rejection consumed ammunition.");
        }

        private static void ReloadTransactionMissingPowder()
        {
            var stateStore = new FakeFirearmReloadStateStore(FirearmState.CreateEmpty());
            var inventory = new FakeBasicAmmunitionInventory(0, 3);
            FirearmReloadResult result = Reload(stateStore, inventory);
            Assertions.Equal(FirearmReloadStatus.InsufficientBlackPowder, result.Status, "Missing-powder status mismatch.");
            Assertions.Equal(0, stateStore.ReplaceCalls, "Missing powder must not write firearm state.");
            Assertions.Equal(0, inventory.RemoveCalls, "Missing powder must not remove inventory.");
        }

        private static void ReloadTransactionMissingBall()
        {
            var stateStore = new FakeFirearmReloadStateStore(FirearmState.CreateEmpty());
            var inventory = new FakeBasicAmmunitionInventory(3, 0);
            FirearmReloadResult result = Reload(stateStore, inventory);
            Assertions.Equal(FirearmReloadStatus.InsufficientLeadBall, result.Status, "Missing-ball status mismatch.");
            Assertions.Equal(0, stateStore.ReplaceCalls, "Missing Lead Ball must not write firearm state.");
            Assertions.Equal(0, inventory.RemoveCalls, "Missing Lead Ball must not remove inventory.");
        }

        private static void ReloadTransactionNullStateStore()
        {
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmReloadTransactionService().TryReloadOneBasicRound(
                    null,
                    new FakeBasicAmmunitionInventory(1, 1),
                    BasicMusketStateRules(),
                    FirearmStateTokenCatalog.DiagnosticLeadBall),
                "A null reload state store must be rejected.");
        }

        private static void ReloadTransactionNullInventory()
        {
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmReloadTransactionService().TryReloadOneBasicRound(
                    new FakeFirearmReloadStateStore(FirearmState.CreateEmpty()),
                    null,
                    BasicMusketStateRules(),
                    FirearmStateTokenCatalog.DiagnosticLeadBall),
                "A null reload inventory must be rejected.");
        }

        private static void ReloadTransactionNullRules()
        {
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmReloadTransactionService().TryReloadOneBasicRound(
                    new FakeFirearmReloadStateStore(FirearmState.CreateEmpty()),
                    new FakeBasicAmmunitionInventory(1, 1),
                    null,
                    FirearmStateTokenCatalog.DiagnosticLeadBall),
                "Null firearm rules must be rejected.");
        }

        private static void ReloadTransactionNullAmmunition()
        {
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmReloadTransactionService().TryReloadOneBasicRound(
                    new FakeFirearmReloadStateStore(FirearmState.CreateEmpty()),
                    new FakeBasicAmmunitionInventory(1, 1),
                    BasicMusketStateRules(),
                    null),
                "Null ammunition identity must be rejected.");
        }

        private static void ReloadTransactionNullState()
        {
            var stateStore = new FakeFirearmReloadStateStore(FirearmState.CreateEmpty())
            {
                ReturnNullOnRead = true
            };
            Assertions.Throws<InvalidOperationException>(
                () => Reload(stateStore, new FakeBasicAmmunitionInventory(1, 1)),
                "A null firearm state must fail closed.");
        }

        private static void ReloadTransactionIncompatibleAmmunition()
        {
            var stateStore = new FakeFirearmReloadStateStore(FirearmState.CreateEmpty());
            var inventory = new FakeBasicAmmunitionInventory(1, 1);
            Assertions.Throws<FirearmStateTransitionException>(
                () => new FirearmReloadTransactionService().TryReloadOneBasicRound(
                    stateStore,
                    inventory,
                    BasicMusketStateRules(),
                    new AmmunitionId("kmg.ammunition.incompatible")),
                "Incompatible ammunition must be rejected before mutation.");
            Assertions.Equal(0, inventory.RemoveCalls, "Incompatible ammunition consumed inventory.");
            Assertions.Equal(0, stateStore.ReplaceCalls, "Incompatible ammunition changed firearm state.");
        }

        private static void ReloadTransactionStateWriteFailureRestoresInventory()
        {
            var stateStore = new FakeFirearmReloadStateStore(FirearmState.CreateEmpty())
            {
                ThrowOnReplaceCall = 1
            };
            var inventory = new FakeBasicAmmunitionInventory(3, 3);
            FirearmReloadTransactionException exception =
                Assertions.Throws<FirearmReloadTransactionException>(
                    () => Reload(stateStore, inventory),
                    "A firearm-state write failure must be surfaced.");
            Assertions.True(exception.RollbackSucceeded, "Inventory rollback should succeed.");
            Assertions.Equal(FirearmState.CreateEmpty(), stateStore.State, "State-write failure changed firearm state.");
            Assertions.Equal(3, inventory.Powder, "State-write failure did not restore powder.");
            Assertions.Equal(3, inventory.Balls, "State-write failure did not restore Lead Balls.");
        }

        private static void ReloadTransactionPostStateMutationFailureRestoresBoth()
        {
            var stateStore = new FakeFirearmReloadStateStore(FirearmState.CreateEmpty())
            {
                ThrowOnReplaceCall = 1,
                MutateBeforeReplaceFailure = true
            };
            var inventory = new FakeBasicAmmunitionInventory(3, 3);
            FirearmReloadTransactionException exception =
                Assertions.Throws<FirearmReloadTransactionException>(
                    () => Reload(stateStore, inventory),
                    "A post-state-mutation failure must be surfaced.");
            Assertions.True(exception.RollbackSucceeded, "Both resources should be restored.");
            Assertions.Equal(FirearmState.CreateEmpty(), stateStore.State, "Firearm rollback failed.");
            Assertions.Equal(3, inventory.Powder, "Powder rollback failed.");
            Assertions.Equal(3, inventory.Balls, "Lead Ball rollback failed.");
            Assertions.Equal(2, stateStore.ReplaceCalls, "The state store should receive write and rollback calls.");
        }

        private static void ReloadTransactionStateRollbackFailureSurfaced()
        {
            var stateStore = new FakeFirearmReloadStateStore(FirearmState.CreateEmpty())
            {
                ThrowOnReplaceCall = 1,
                MutateBeforeReplaceFailure = true,
                ThrowOnSecondReplace = true
            };
            var inventory = new FakeBasicAmmunitionInventory(3, 3);
            FirearmReloadTransactionException exception =
                Assertions.Throws<FirearmReloadTransactionException>(
                    () => Reload(stateStore, inventory),
                    "A state rollback failure must be surfaced.");
            Assertions.True(exception.StateRollbackException != null, "State rollback exception was not retained.");
            Assertions.True(exception.InventoryRollbackException == null, "Inventory should still restore successfully.");
            Assertions.False(exception.RollbackSucceeded, "Rollback success must be false.");
            Assertions.Equal(3, inventory.Powder, "Inventory was not restored despite state rollback failure.");
            Assertions.Equal(3, inventory.Balls, "Inventory was not restored despite state rollback failure.");
        }

        private static void ReloadTransactionInventoryRollbackFailureSurfaced()
        {
            var stateStore = new FakeFirearmReloadStateStore(FirearmState.CreateEmpty())
            {
                ThrowOnReplaceCall = 1
            };
            var inventory = new FakeBasicAmmunitionInventory(3, 3)
            {
                ThrowOnAdd = true
            };
            FirearmReloadTransactionException exception =
                Assertions.Throws<FirearmReloadTransactionException>(
                    () => Reload(stateStore, inventory),
                    "An inventory rollback failure must be surfaced.");
            Assertions.True(exception.InventoryRollbackException != null, "Inventory rollback exception was not retained.");
            Assertions.True(exception.StateRollbackException == null, "Unchanged firearm state should not fail rollback.");
            Assertions.False(exception.RollbackSucceeded, "Rollback success must be false.");
            Assertions.Equal(FirearmState.CreateEmpty(), stateStore.State, "Inventory rollback failure changed firearm state.");
        }

        private static void ReloadResultSuccessValidation()
        {
            FirearmState loaded = FirearmStateMachine.Load(
                FirearmState.CreateEmpty(),
                BasicMusketStateRules(),
                FirearmStateTokenCatalog.DiagnosticLeadBall,
                1);
            var result = new FirearmReloadResult(
                FirearmReloadStatus.Loaded,
                FirearmState.CreateEmpty(),
                loaded,
                new BasicAmmunitionInventorySnapshot(2, 2),
                new BasicAmmunitionInventorySnapshot(1, 1));
            Assertions.True(result.Succeeded, "Loaded result must report success.");
            Assertions.Throws<ArgumentException>(
                () => new FirearmReloadResult(
                    FirearmReloadStatus.Loaded,
                    FirearmState.CreateEmpty(),
                    loaded,
                    new BasicAmmunitionInventorySnapshot(2, 2),
                    new BasicAmmunitionInventorySnapshot(0, 1)),
                "Loaded result must require exact component consumption.");
        }

        private static void ReloadResultSuccessBrokenValidation()
        {
            FirearmState broken = FirearmStateMachine.ApplyMisfireDamage(FirearmState.CreateEmpty());
            FirearmState loadedBroken = FirearmStateMachine.Load(
                broken,
                BasicMusketStateRules(),
                FirearmStateTokenCatalog.DiagnosticLeadBall,
                1);
            var result = new FirearmReloadResult(
                FirearmReloadStatus.Loaded,
                broken,
                loadedBroken,
                new BasicAmmunitionInventorySnapshot(2, 2),
                new BasicAmmunitionInventorySnapshot(1, 1));
            Assertions.True(result.Succeeded, "A condition-preserving Broken reload must report success.");
            Assertions.Equal(FirearmCondition.Broken, result.AfterState.Condition, "Successful Broken reload changed condition.");

            FirearmState loadedNormal = FirearmStateMachine.Load(
                FirearmState.CreateEmpty(),
                BasicMusketStateRules(),
                FirearmStateTokenCatalog.DiagnosticLeadBall,
                1);
            Assertions.Throws<ArgumentException>(
                () => new FirearmReloadResult(
                    FirearmReloadStatus.Loaded,
                    broken,
                    loadedNormal,
                    new BasicAmmunitionInventorySnapshot(2, 2),
                    new BasicAmmunitionInventorySnapshot(1, 1)),
                "A successful Broken reload must not silently repair the firearm.");
        }

        private static void ReloadResultRejectedValidation()
        {
            var inventory = new BasicAmmunitionInventorySnapshot(0, 2);
            var result = new FirearmReloadResult(
                FirearmReloadStatus.InsufficientBlackPowder,
                FirearmState.CreateEmpty(),
                FirearmState.CreateEmpty(),
                inventory,
                inventory);
            Assertions.False(result.Succeeded, "Rejected result must not report success.");
            Assertions.Throws<ArgumentException>(
                () => new FirearmReloadResult(
                    FirearmReloadStatus.InsufficientBlackPowder,
                    FirearmState.CreateEmpty(),
                    FirearmState.CreateEmpty(),
                    inventory,
                    new BasicAmmunitionInventorySnapshot(0, 1)),
                "Rejected result must preserve inventory.");
        }

        private static void ReloadResultUnknownStatus()
        {
            var inventory = new BasicAmmunitionInventorySnapshot(1, 1);
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new FirearmReloadResult(
                    (FirearmReloadStatus)99,
                    FirearmState.CreateEmpty(),
                    FirearmState.CreateEmpty(),
                    inventory,
                    inventory),
                "Unknown reload status must be rejected.");
        }

        private static void ReloadResultNullValues()
        {
            var inventory = new BasicAmmunitionInventorySnapshot(1, 1);
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmReloadResult(
                    FirearmReloadStatus.AlreadyLoaded,
                    null,
                    FirearmState.CreateEmpty(),
                    inventory,
                    inventory),
                "Null before state must be rejected.");
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmReloadResult(
                    FirearmReloadStatus.AlreadyLoaded,
                    FirearmState.CreateEmpty(),
                    FirearmState.CreateEmpty(),
                    null,
                    inventory),
                "Null before inventory must be rejected.");
        }

        private static void ReloadResultFormat()
        {
            FirearmState loaded = FirearmStateMachine.Load(
                FirearmState.CreateEmpty(),
                BasicMusketStateRules(),
                FirearmStateTokenCatalog.DiagnosticLeadBall,
                1);
            string text = new FirearmReloadResult(
                FirearmReloadStatus.Loaded,
                FirearmState.CreateEmpty(),
                loaded,
                new BasicAmmunitionInventorySnapshot(2, 3),
                new BasicAmmunitionInventorySnapshot(1, 2)).ToString();
            Assertions.True(text.Contains("status=Loaded"), "Reload result format lost status.");
            Assertions.True(text.Contains("rounds=1"), "Reload result format lost loaded state.");
            Assertions.True(text.Contains("blackPowder=1"), "Reload result format lost inventory state.");
        }

        private static FirearmState WreckedState()
        {
            return FirearmStateMachine.Wreck(FirearmState.CreateEmpty());
        }

        private static FirearmState BrokenState()
        {
            return FirearmStateMachine.ApplyMisfireDamage(FirearmState.CreateEmpty());
        }

        private static void GunsmithKitSnapshotValid()
        {
            var snapshot = new RepairKitInventorySnapshot(2);
            Assertions.Equal(2, snapshot.RepairKits, "Reusable-tool count mismatch.");
            Assertions.True(snapshot.HasOneKit, "A positive tool count must satisfy the one-tool requirement.");
        }

        private static void GunsmithKitSnapshotCapture()
        {
            var inventory = new FakeRepairKitInventory(3);
            RepairKitInventorySnapshot snapshot = RepairKitInventorySnapshot.Capture(inventory);
            Assertions.Equal(3, snapshot.RepairKits, "Captured reusable-tool count mismatch.");
            Assertions.Equal(1, inventory.CountCalls, "Snapshot capture must read inventory exactly once.");
        }

        private static void GunsmithKitSnapshotEquality()
        {
            var first = new RepairKitInventorySnapshot(4);
            var second = new RepairKitInventorySnapshot(4);
            var different = new RepairKitInventorySnapshot(3);
            Assertions.True(first.Equals(second), "Equal tool snapshots were not value-equal.");
            Assertions.Equal(first.GetHashCode(), second.GetHashCode(), "Equal snapshots must share a hash code.");
            Assertions.False(first.Equals(different), "Different tool snapshots were treated as equal.");
            Assertions.False(first.Equals(null), "A tool snapshot must not equal null.");
        }

        private static void GunsmithKitSnapshotFormat()
        {
            Assertions.Equal(
                "repairKits=5",
                new RepairKitInventorySnapshot(5).ToString(),
                "Reusable-tool snapshot formatting changed.");
        }

        private static void GunsmithKitSnapshotNegativeRejected()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new RepairKitInventorySnapshot(-1),
                "Negative reusable-tool counts must be rejected.");
        }

        private static void GunsmithKitSnapshotNullInventoryRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => RepairKitInventorySnapshot.Capture(null),
                "A null tool inventory must be rejected.");
        }

        private static void GunsmithKitSnapshotNegativeStoreCountRejected()
        {
            var inventory = new FakeRepairKitInventory(0) { ReportNegativeCount = true };
            Assertions.Throws<InvalidOperationException>(
                () => RepairKitInventorySnapshot.Capture(inventory),
                "A negative inventory adapter count must fail closed.");
        }

        private static FirearmItemStateSnapshot OverhaulRuntimeSnapshot(
            long entryId,
            int revision,
            int runtimeReferenceHash,
            FirearmState state)
        {
            var resolved = new ResolvedFirearmItem(
                new object(),
                FirearmDefinitions.CreateEarlyMusket(),
                "Test Musket",
                "runtime",
                "KMG_TestMusket_Item",
                "item-guid",
                "KMG_TestMusket_WeaponType",
                "type-guid");
            var repository = new FirearmStateRepositorySnapshot(
                entryId,
                revision,
                "Synthetic.ItemEntityWeapon",
                runtimeReferenceHash,
                state);
            return new FirearmItemStateSnapshot(resolved, repository);
        }

        private static void FactoryEarlyMusketFreshInstances()
        {
            FirearmDefinition first = FirearmDefinitions.CreateEarlyMusket();
            FirearmDefinition second = FirearmDefinitions.CreateEarlyMusket();
            Assertions.False(ReferenceEquals(first, second), "The canonical factory must return a fresh definition.");
            Assertions.False(ReferenceEquals(first.Reload, second.Reload), "The canonical factory must return a fresh reload profile.");
        }

        private static void FactoryEarlyMusketCanonicalEquality()
        {
            FirearmDefinition expected = new FirearmDefinition(
                FirearmEra.Early,
                FirearmKind.Musket,
                1,
                40,
                2,
                5,
                FullRoundReload(1),
                false);
            Assertions.Equal(expected, FirearmDefinitions.CreateEarlyMusket(), "Canonical early-musket definition changed.");
        }

        private static void FactoryEarlyPistolFreshInstances()
        {
            FirearmDefinition first = FirearmDefinitions.CreateEarlyPistol();
            FirearmDefinition second = FirearmDefinitions.CreateEarlyPistol();
            Assertions.False(ReferenceEquals(first, second),
                "The canonical pistol factory must return a fresh definition.");
            Assertions.False(ReferenceEquals(first.Reload, second.Reload),
                "The canonical pistol factory must return a fresh reload profile.");
        }

        private static void FactoryEarlyPistolCanonicalEquality()
        {
            var expected = new FirearmDefinition(
                FirearmEra.Early,
                FirearmKind.Pistol,
                1,
                20,
                1,
                5,
                StandardReload(1),
                false);
            Assertions.Equal(expected, FirearmDefinitions.CreateEarlyPistol(),
                "Canonical early-pistol definition changed.");
        }

        private static void FactoryEarlyBlunderbussFreshInstances()
        {
            FirearmDefinition first = FirearmDefinitions.CreateEarlyBlunderbuss();
            FirearmDefinition second = FirearmDefinitions.CreateEarlyBlunderbuss();
            Assertions.False(ReferenceEquals(first, second),
                "The canonical blunderbuss factory must return a fresh definition.");
            Assertions.False(ReferenceEquals(first.Reload, second.Reload),
                "The canonical blunderbuss factory must return a fresh reload profile.");
            Assertions.Equal(first, second,
                "Fresh canonical blunderbuss definitions must compare equal.");
        }

        private static void FactoryEarlyBlunderbussOrdinaryRange()
        {
            FirearmDefinition definition = FirearmDefinitions.CreateEarlyBlunderbuss();
            Assertions.Equal(FirearmEra.Early, definition.Era, "Era mismatch.");
            Assertions.Equal(FirearmKind.Blunderbuss, definition.Kind, "Kind mismatch.");
            Assertions.Equal(1, definition.Capacity, "Capacity mismatch.");
            Assertions.True(definition.HasFixedRangeIncrement,
                "The ordinary Blunderbuss bullet mode must expose its 10-foot increment.");
            Assertions.Equal<int?>(10, definition.FixedRangeIncrementFeet,
                "Blunderbuss ordinary range mismatch.");
            Assertions.Equal(2, definition.MisfireValue, "Misfire mismatch.");
            Assertions.Equal(10, definition.MisfireBurstRadiusFeet, "Burst mismatch.");
            Assertions.Equal(ReloadActionType.FullRound, definition.Reload.BaseAction,
                "Reload mismatch.");
            Assertions.True(definition.IsScatter, "Blunderbuss must be scatter.");
            Assertions.Equal(
                "Early Blunderbuss; capacity=1; range=10ft; misfire=1-2; misfireBurst=10ft; reload=(FullRound; freeHand=True; roundsPerAction=1); scatter=True",
                definition.ToString(),
                "Dual-mode Blunderbuss formatting changed.");
        }

        private static void FactoryEarlyBlunderbussFixedRangeAccessible()
        {
            FirearmDefinition definition = FirearmDefinitions.CreateEarlyBlunderbuss();
            Assertions.Equal(10, definition.RangeIncrementFeet,
                "Ordinary Blunderbuss bullet mode must use a 10-foot increment.");
        }

        private static void ValidEarlyMusket()
        {
            FirearmDefinition definition = EarlyMusket();
            Assertions.Equal(FirearmEra.Early, definition.Era, "Era mismatch.");
            Assertions.Equal(FirearmKind.Musket, definition.Kind, "Kind mismatch.");
            Assertions.Equal(1, definition.Capacity, "Capacity mismatch.");
            Assertions.Equal(40, definition.RangeIncrementFeet, "Range mismatch.");
            Assertions.Equal(2, definition.MisfireValue, "Misfire mismatch.");
            Assertions.Equal(5, definition.MisfireBurstRadiusFeet, "Misfire burst radius mismatch.");
            Assertions.Equal(ReloadActionType.FullRound, definition.Reload.BaseAction, "Reload mismatch.");
            Assertions.False(definition.IsScatter, "Musket must not be scatter.");
        }

        private static void ValidEarlyPistol()
        {
            FirearmDefinition definition = new FirearmDefinition(
                FirearmEra.Early,
                FirearmKind.Pistol,
                2,
                20,
                1,
                5,
                StandardReload(1),
                false);
            Assertions.Equal(2, definition.Capacity, "Double-barrel capacity must be preserved.");
        }

        private static void ValidEarlyBlunderbuss()
        {
            FirearmDefinition definition = new FirearmDefinition(
                FirearmEra.Early,
                FirearmKind.Blunderbuss,
                1,
                15,
                2,
                5,
                FullRoundReload(1),
                true);
            Assertions.True(definition.IsScatter, "Blunderbuss must be scatter.");
        }

        private static void ValidAdvancedPistol()
        {
            FirearmDefinition definition = new FirearmDefinition(
                FirearmEra.Advanced,
                FirearmKind.Pistol,
                1,
                30,
                1,
                5,
                MoveReload(1),
                false);
            Assertions.Equal(ReloadActionType.Move, definition.Reload.BaseAction, "Advanced reload mismatch.");
        }

        private static void ValidAdvancedRifle()
        {
            FirearmDefinition definition = new FirearmDefinition(
                FirearmEra.Advanced,
                FirearmKind.Rifle,
                1,
                80,
                1,
                5,
                MoveReload(1),
                false);
            Assertions.Equal(FirearmKind.Rifle, definition.Kind, "Rifle kind mismatch.");
        }

        private static void ValidAdvancedRevolver()
        {
            FirearmDefinition definition = new FirearmDefinition(
                FirearmEra.Advanced,
                FirearmKind.Revolver,
                6,
                20,
                1,
                5,
                MoveReload(1),
                false);
            Assertions.Equal(6, definition.Capacity, "Revolver capacity mismatch.");
        }

        private static void FirearmDefinitionValueEquality()
        {
            FirearmDefinition left = EarlyMusket();
            FirearmDefinition right = EarlyMusket();
            Assertions.True(left.Equals(right), "Equal definitions must compare equal.");
            Assertions.True(left == right, "Equality operator must use value equality.");
            Assertions.False(left != right, "Inequality operator must use value equality.");
            Assertions.Equal(left.GetHashCode(), right.GetHashCode(), "Equal definitions require equal hashes.");
        }

        private static void ReloadProfileValueEquality()
        {
            ReloadProfile left = FullRoundReload(1);
            ReloadProfile right = FullRoundReload(1);
            Assertions.True(left.Equals(right), "Equal reload profiles must compare equal.");
            Assertions.True(left == right, "Reload equality operator mismatch.");
            Assertions.Equal(left.GetHashCode(), right.GetHashCode(), "Equal reload profiles require equal hashes.");
        }

        private static void DifferentDefinitionsAreNotEqual()
        {
            FirearmDefinition musket = EarlyMusket();
            FirearmDefinition pistol = new FirearmDefinition(
                FirearmEra.Early,
                FirearmKind.Pistol,
                1,
                20,
                1,
                5,
                StandardReload(1),
                false);
            Assertions.False(musket.Equals(pistol), "Different definitions must not compare equal.");
            Assertions.True(musket != pistol, "Inequality operator mismatch.");
        }

        private static void DifferentMisfireBurstDefinitionsAreNotEqual()
        {
            FirearmDefinition fiveFeet = EarlyMusket();
            FirearmDefinition tenFeet = NewDefinition(
                FirearmEra.Early,
                FirearmKind.Musket,
                1,
                40,
                2,
                FullRoundReload(1),
                false,
                10);
            Assertions.False(
                fiveFeet.Equals(tenFeet),
                "Definitions with different misfire burst radii compared equal.");
            Assertions.True(
                fiveFeet != tenFeet,
                "Misfire burst radius was omitted from definition inequality.");
        }

        private static void DeterministicFormatting()
        {
            string expected = "Early Musket; capacity=1; range=40ft; misfire=1-2; misfireBurst=5ft; reload=(FullRound; freeHand=True; roundsPerAction=1); scatter=False";
            Assertions.Equal(expected, EarlyMusket().ToString(), "Definition formatting changed.");
        }

        private static void InvalidUnknownEra()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                NewDefinition(FirearmEra.Unknown, FirearmKind.Pistol, 1, 20, 1, StandardReload(1), false),
                "Unknown era must fail.");
        }

        private static void InvalidUndefinedEra()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                NewDefinition((FirearmEra)99, FirearmKind.Pistol, 1, 20, 1, StandardReload(1), false),
                "Undefined era must fail.");
        }

        private static void InvalidUnknownKind()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Unknown, 1, 20, 1, StandardReload(1), false),
                "Unknown kind must fail.");
        }

        private static void InvalidUndefinedKind()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                NewDefinition(FirearmEra.Early, (FirearmKind)99, 1, 20, 1, StandardReload(1), false),
                "Undefined kind must fail.");
        }

        private static void InvalidCapacityZero()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Pistol, 0, 20, 1, StandardReload(1), false),
                "Zero capacity must fail.");
        }

        private static void InvalidCapacityTooLarge()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Pistol, 65, 20, 1, StandardReload(1), false),
                "Oversized capacity must fail.");
        }

        private static void InvalidRangeTooSmall()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Pistol, 1, 0, 1, StandardReload(1), false),
                "Zero range must fail.");
        }

        private static void InvalidRangeNotFiveFootStep()
        {
            Assertions.Throws<ArgumentException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Pistol, 1, 22, 1, StandardReload(1), false),
                "Non-grid range must fail.");
        }

        private static void InvalidRangeTooLarge()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Pistol, 1, 1005, 1, StandardReload(1), false),
                "Oversized range must fail.");
        }

        private static void InvalidMisfireZero()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Pistol, 1, 20, 0, StandardReload(1), false),
                "Zero misfire value must fail.");
        }

        private static void InvalidMisfireTooLarge()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Pistol, 1, 20, 21, StandardReload(1), false),
                "Misfire above d20 must fail.");
        }

        private static void InvalidMisfireBurstTooSmall()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                NewDefinition(
                    FirearmEra.Early,
                    FirearmKind.Pistol,
                    1,
                    20,
                    1,
                    StandardReload(1),
                    false,
                    0),
                "A zero-foot misfire burst radius was accepted.");
        }

        private static void InvalidMisfireBurstNotFiveFootStep()
        {
            Assertions.Throws<ArgumentException>(() =>
                NewDefinition(
                    FirearmEra.Early,
                    FirearmKind.Pistol,
                    1,
                    20,
                    1,
                    StandardReload(1),
                    false,
                    6),
                "A non-grid misfire burst radius was accepted.");
        }

        private static void InvalidMisfireBurstTooLarge()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                NewDefinition(
                    FirearmEra.Early,
                    FirearmKind.Pistol,
                    1,
                    20,
                    1,
                    StandardReload(1),
                    false,
                    105),
                "An oversized misfire burst radius was accepted.");
        }

        private static void InvalidNullReload()
        {
            Assertions.Throws<ArgumentNullException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Pistol, 1, 20, 1, null, false),
                "Null reload must fail.");
        }

        private static void InvalidReloadUnknownAction()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                new ReloadProfile(ReloadActionType.Unknown, true, 1),
                "Unknown reload action must fail.");
        }

        private static void InvalidReloadUndefinedAction()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                new ReloadProfile((ReloadActionType)99, true, 1),
                "Undefined reload action must fail.");
        }

        private static void InvalidReloadZeroRounds()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                new ReloadProfile(ReloadActionType.Standard, true, 0),
                "Zero reload rounds must fail.");
        }

        private static void InvalidReloadTooManyRounds()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                new ReloadProfile(ReloadActionType.Standard, true, 65),
                "Oversized reload batch must fail.");
        }

        private static void InvalidReloadExceedsCapacity()
        {
            Assertions.Throws<ArgumentException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Pistol, 1, 20, 1, StandardReload(2), false),
                "Reload batch above capacity must fail.");
        }

        private static void InvalidScatterNonBlunderbuss()
        {
            Assertions.Throws<ArgumentException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Musket, 1, 40, 2, FullRoundReload(1), true),
                "Scatter musket must fail.");
        }

        private static void InvalidBlunderbussWithoutScatter()
        {
            Assertions.Throws<ArgumentException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Blunderbuss, 1, 15, 2, FullRoundReload(1), false),
                "Non-scatter blunderbuss must fail.");
        }

        private static void InvalidAdvancedMusket()
        {
            Assertions.Throws<ArgumentException>(() =>
                NewDefinition(FirearmEra.Advanced, FirearmKind.Musket, 1, 40, 1, MoveReload(1), false),
                "Advanced musket kind must fail.");
        }

        private static void InvalidAdvancedBlunderbuss()
        {
            Assertions.Throws<ArgumentException>(() =>
                NewDefinition(FirearmEra.Advanced, FirearmKind.Blunderbuss, 1, 15, 1, MoveReload(1), true),
                "Advanced blunderbuss kind must fail.");
        }

        private static void InvalidEarlyRifle()
        {
            Assertions.Throws<ArgumentException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Rifle, 1, 80, 1, FullRoundReload(1), false),
                "Early rifle kind must fail.");
        }

        private static void InvalidEarlyRevolver()
        {
            Assertions.Throws<ArgumentException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Revolver, 6, 20, 1, StandardReload(1), false),
                "Early revolver kind must fail.");
        }

        private static void InvalidRevolverCapacityOne()
        {
            Assertions.Throws<ArgumentException>(() =>
                NewDefinition(FirearmEra.Advanced, FirearmKind.Revolver, 1, 20, 1, MoveReload(1), false),
                "Single-shot revolver must fail.");
        }

        private static void InvalidEarlyPistolWrongReload()
        {
            Assertions.Throws<ArgumentException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Pistol, 1, 20, 1, FullRoundReload(1), false),
                "Early pistol must use a standard base reload.");
        }

        private static void InvalidEarlyMusketWrongReload()
        {
            Assertions.Throws<ArgumentException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Musket, 1, 40, 2, StandardReload(1), false),
                "Early musket must use a full-round base reload.");
        }

        private static void InvalidEarlyBlunderbussWrongReload()
        {
            Assertions.Throws<ArgumentException>(() =>
                NewDefinition(FirearmEra.Early, FirearmKind.Blunderbuss, 1, 15, 2, StandardReload(1), true),
                "Early blunderbuss must use a full-round base reload.");
        }

        private static void InvalidAdvancedWrongReload()
        {
            Assertions.Throws<ArgumentException>(() =>
                NewDefinition(FirearmEra.Advanced, FirearmKind.Rifle, 1, 80, 1, StandardReload(1), false),
                "Advanced firearms must use a move base reload.");
        }

        private static FirearmState LoadedState(
            int rounds,
            FirearmCondition condition)
        {
            return new FirearmState(
                FirearmState.CurrentSchemaVersion,
                rounds,
                LeadBall(),
                condition);
        }

        private static void DischargeLoadedNormal()
        {
            FirearmState before = LoadedState(1, FirearmCondition.Normal);
            FirearmDischargeResult result = new FirearmDischargeService().Evaluate(before);
            Assertions.Equal(FirearmDischargeStatus.Fired, result.Status, "Loaded firearm status mismatch.");
            Assertions.Equal(1, result.RoundsConsumed, "Loaded firearm must consume one round.");
            Assertions.False(result.ShouldForceMiss, "Loaded firearm must not be forced to miss.");
            Assertions.Equal(FirearmState.CreateEmpty(), result.After, "Final loaded round must leave the firearm empty and Normal.");
            Assertions.Equal(before, result.Before, "Discharge result must retain the immutable before-state.");
        }

        private static void DischargeLoadedBroken()
        {
            FirearmState before = LoadedState(1, FirearmCondition.Broken);
            FirearmDischargeResult result = new FirearmDischargeService().Evaluate(before);
            Assertions.Equal(FirearmDischargeStatus.Fired, result.Status, "Loaded Broken firearm status mismatch.");
            Assertions.Equal(FirearmCondition.Broken, result.After.Condition, "Discharge must preserve Broken condition.");
            Assertions.Equal(0, result.After.LoadedRounds, "The Broken firearm's final round was not consumed.");
            Assertions.False(result.ShouldForceMiss, "A loaded Broken firearm may discharge.");
        }

        private static void DischargeMultipleRounds()
        {
            FirearmState before = LoadedState(3, FirearmCondition.Normal);
            FirearmDischargeResult result = new FirearmDischargeService().Evaluate(before);
            Assertions.Equal(2, result.After.LoadedRounds, "One attack roll must consume exactly one of several rounds.");
            Assertions.Equal(before.LoadedAmmunition, result.After.LoadedAmmunition, "Remaining rounds must retain their ammunition identity.");
        }

        private static void DischargeEmptyNormal()
        {
            FirearmState before = FirearmState.CreateEmpty();
            FirearmDischargeResult result = new FirearmDischargeService().Evaluate(before);
            Assertions.Equal(FirearmDischargeStatus.Empty, result.Status, "Empty firearm status mismatch.");
            Assertions.True(result.ShouldForceMiss, "An empty firearm must force a miss.");
            Assertions.Equal(0, result.RoundsConsumed, "An empty firearm cannot consume a round.");
            Assertions.True(ReferenceEquals(before, result.After), "An empty rejection must preserve the exact immutable state object.");
        }

        private static void DischargeEmptyBroken()
        {
            FirearmState before = new FirearmState(
                FirearmState.CurrentSchemaVersion,
                0,
                null,
                FirearmCondition.Broken);
            FirearmDischargeResult result = new FirearmDischargeService().Evaluate(before);
            Assertions.Equal(FirearmDischargeStatus.Empty, result.Status, "Empty Broken firearm status mismatch.");
            Assertions.True(result.ShouldForceMiss, "An empty Broken firearm must force a miss.");
            Assertions.Equal(FirearmCondition.Broken, result.After.Condition, "Empty rejection must preserve Broken condition.");
        }

        private static void DischargeWrecked()
        {
            FirearmState before = new FirearmState(
                FirearmState.CurrentSchemaVersion,
                0,
                null,
                FirearmCondition.Wrecked);
            FirearmDischargeResult result = new FirearmDischargeService().Evaluate(before);
            Assertions.Equal(FirearmDischargeStatus.Wrecked, result.Status, "Wrecked firearm status mismatch.");
            Assertions.True(result.ShouldForceMiss, "A Wrecked firearm must force a miss.");
            Assertions.True(ReferenceEquals(before, result.After), "Wrecked rejection must preserve state.");
        }

        private static void DischargeNullState()
        {
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmDischargeService().Evaluate(null),
                "A null firearm state was accepted for discharge.");
        }

        private static void DischargeResultFiredValidation()
        {
            FirearmState before = LoadedState(1, FirearmCondition.Normal);
            FirearmState after = FirearmStateMachine.Fire(before);
            var valid = new FirearmDischargeResult(
                FirearmDischargeStatus.Fired,
                before,
                after,
                1,
                false);
            Assertions.Equal(after, valid.After, "Valid fired result was not retained.");
            Assertions.Throws<ArgumentException>(
                () => new FirearmDischargeResult(
                    FirearmDischargeStatus.Fired,
                    before,
                    after,
                    0,
                    false),
                "A fired result that consumed no round was accepted.");
            Assertions.Throws<ArgumentException>(
                () => new FirearmDischargeResult(
                    FirearmDischargeStatus.Fired,
                    before,
                    after,
                    1,
                    true),
                "A fired result that also forces a miss was accepted.");
        }

        private static void DischargeResultEmptyValidation()
        {
            FirearmState empty = FirearmState.CreateEmpty();
            var valid = new FirearmDischargeResult(
                FirearmDischargeStatus.Empty,
                empty,
                empty,
                0,
                true);
            Assertions.True(valid.ShouldForceMiss, "Valid empty result did not force a miss.");
            Assertions.Throws<ArgumentException>(
                () => new FirearmDischargeResult(
                    FirearmDischargeStatus.Empty,
                    empty,
                    empty,
                    0,
                    false),
                "An empty result that does not force a miss was accepted.");
        }

        private static void DischargeResultWreckedValidation()
        {
            FirearmState wrecked = new FirearmState(
                FirearmState.CurrentSchemaVersion,
                0,
                null,
                FirearmCondition.Wrecked);
            var valid = new FirearmDischargeResult(
                FirearmDischargeStatus.Wrecked,
                wrecked,
                wrecked,
                0,
                true);
            Assertions.Equal(wrecked, valid.After, "Valid wrecked result was not retained.");
            Assertions.Throws<ArgumentException>(
                () => new FirearmDischargeResult(
                    FirearmDischargeStatus.Wrecked,
                    FirearmState.CreateEmpty(),
                    FirearmState.CreateEmpty(),
                    0,
                    true),
                "A non-wrecked state was accepted as a wrecked result.");
        }

        private static void DischargeResultUnknownStatus()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new FirearmDischargeResult(
                    (FirearmDischargeStatus)999,
                    FirearmState.CreateEmpty(),
                    FirearmState.CreateEmpty(),
                    0,
                    true),
                "An undefined discharge status was accepted.");
        }

        private static void DischargeResultNullState()
        {
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmDischargeResult(
                    FirearmDischargeStatus.Empty,
                    null,
                    FirearmState.CreateEmpty(),
                    0,
                    true),
                "A null discharge before-state was accepted.");
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmDischargeResult(
                    FirearmDischargeStatus.Empty,
                    FirearmState.CreateEmpty(),
                    null,
                    0,
                    true),
                "A null discharge after-state was accepted.");
        }

        private static void DischargeResultFormat()
        {
            FirearmDischargeResult result = new FirearmDischargeService().Evaluate(
                LoadedState(1, FirearmCondition.Normal));
            string text = result.ToString();
            Assertions.True(text.Contains("status=Fired"), "Discharge format omitted status.");
            Assertions.True(text.Contains("roundsConsumed=1"), "Discharge format omitted consumed rounds.");
            Assertions.True(text.Contains("forceMiss=False"), "Discharge format omitted miss decision.");
        }

        private static void MisfireNaturalOneForcesMiss()
        {
            FirearmMisfireDecision decision = new FirearmMisfireService().Evaluate(
                1,
                EarlyMusket().MisfireValue,
                true);
            Assertions.True(decision.IsMisfire, "Natural 1 was not classified as a misfire.");
            Assertions.False(decision.FinalSuccess, "Natural 1 did not force the final result to miss.");
            Assertions.True(decision.NativeSuccess, "The native success input was not retained.");
            Assertions.Equal(1, decision.NaturalRoll, "Natural roll mismatch.");
            Assertions.Equal(2, decision.MisfireValue, "Test Musket misfire threshold mismatch.");
        }

        private static void MisfireNaturalTwoForcesMiss()
        {
            FirearmMisfireDecision decision = new FirearmMisfireService().Evaluate(
                2,
                EarlyMusket().MisfireValue,
                true);
            Assertions.True(decision.IsMisfire, "Natural 2 was not classified as a Test Musket misfire.");
            Assertions.False(decision.FinalSuccess, "Natural 2 did not force the final result to miss.");
        }

        private static void MisfireAboveThresholdPreservesHit()
        {
            FirearmMisfireDecision decision = new FirearmMisfireService().Evaluate(
                3,
                EarlyMusket().MisfireValue,
                true);
            Assertions.False(decision.IsMisfire, "Natural 3 was incorrectly classified as a Test Musket misfire.");
            Assertions.True(decision.FinalSuccess, "A native hit above the misfire threshold was changed.");
        }

        private static void MisfireAboveThresholdPreservesNativeMiss()
        {
            FirearmMisfireDecision decision = new FirearmMisfireService().Evaluate(
                20,
                EarlyMusket().MisfireValue,
                false);
            Assertions.False(decision.IsMisfire, "Natural 20 was incorrectly classified as a Test Musket misfire.");
            Assertions.False(decision.FinalSuccess, "A native miss above the misfire threshold was changed to a hit.");
        }

        private static void MisfireThresholdTwenty()
        {
            FirearmMisfireDecision decision = new FirearmMisfireService().Evaluate(
                20,
                FirearmDefinition.MaximumMisfireValue,
                true);
            Assertions.True(decision.IsMisfire, "The maximum supported misfire threshold did not include natural 20.");
            Assertions.False(decision.FinalSuccess, "A threshold-20 misfire did not force a miss.");
        }

        private static void MisfireDecisionFormat()
        {
            string text = new FirearmMisfireService().Evaluate(2, 2, true).ToString();
            Assertions.Equal(
                "naturalD20=2; misfireRange=1-2; nativeSuccess=True; misfired=True; finalSuccess=False",
                text,
                "Misfire decision format changed.");
        }

        private static void MisfireConditionOrdinaryNormalUnchanged()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(3, 2, true);
            FirearmState state = FirearmState.CreateEmpty();
            FirearmMisfireConditionDecision decision =
                new FirearmMisfireConditionService().Evaluate(roll, state);
            Assertions.Equal(FirearmMisfireConditionTransition.None, decision.Transition, "An ordinary Normal roll changed condition.");
            Assertions.Equal(state, decision.Before, "The ordinary decision lost its input state.");
            Assertions.Equal(state, decision.After, "An ordinary roll mutated the firearm state.");
            Assertions.False(decision.ChangesCondition, "An ordinary roll reported a condition mutation.");
        }

        private static void MisfireConditionOrdinaryBrokenUnchanged()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(20, 2, true);
            FirearmState state = FirearmStateMachine.ApplyMisfireDamage(FirearmState.CreateEmpty());
            FirearmMisfireConditionDecision decision =
                new FirearmMisfireConditionService().Evaluate(roll, state);
            Assertions.Equal(FirearmMisfireConditionTransition.None, decision.Transition, "An ordinary Broken roll changed condition.");
            Assertions.Equal(FirearmCondition.Broken, decision.After.Condition, "An ordinary roll repaired or wrecked the Broken firearm.");
            Assertions.Equal(0, decision.After.LoadedRounds, "An ordinary roll loaded the Broken firearm.");
        }

        private static void MisfireConditionNormalToBroken()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(2, 2, true);
            FirearmMisfireConditionDecision decision =
                new FirearmMisfireConditionService().Evaluate(
                    roll,
                    FirearmState.CreateEmpty());
            Assertions.Equal(FirearmMisfireConditionTransition.NormalToBroken, decision.Transition, "A Normal misfire did not become Broken.");
            Assertions.Equal(FirearmCondition.Normal, decision.Before.Condition, "Normal-to-Broken input condition mismatch.");
            Assertions.Equal(FirearmCondition.Broken, decision.After.Condition, "Normal-to-Broken output condition mismatch.");
            Assertions.Equal(0, decision.After.LoadedRounds, "A Normal misfire restored the discharged round.");
            Assertions.Equal<AmmunitionId>(null, decision.After.LoadedAmmunition, "A Normal misfire retained ammunition in an empty firearm.");
            Assertions.True(decision.ChangesCondition, "A Normal misfire did not report a condition mutation.");
        }

        private static void MisfireConditionBrokenToWrecked()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(1, 2, false);
            FirearmState broken = FirearmStateMachine.ApplyMisfireDamage(FirearmState.CreateEmpty());
            FirearmMisfireConditionDecision decision =
                new FirearmMisfireConditionService().Evaluate(roll, broken);
            Assertions.Equal(FirearmMisfireConditionTransition.BrokenToWrecked, decision.Transition, "A Broken misfire did not become Wrecked.");
            Assertions.Equal(FirearmCondition.Broken, decision.Before.Condition, "Broken-to-Wrecked input condition mismatch.");
            Assertions.Equal(FirearmCondition.Wrecked, decision.After.Condition, "Broken-to-Wrecked output condition mismatch.");
            Assertions.Equal(0, decision.After.LoadedRounds, "A Wrecked firearm retained a discharged round.");
            Assertions.Equal<AmmunitionId>(null, decision.After.LoadedAmmunition, "A Wrecked firearm retained ammunition.");
        }

        private static void MisfireConditionLoadedStateRejected()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(1, 2, true);
            Assertions.Throws<ArgumentException>(
                () => new FirearmMisfireConditionService().Evaluate(
                    roll,
                    LoadedState(1, LeadBall(), FirearmCondition.Normal)),
                "Condition damage accepted a state whose round had not discharged.");
        }

        private static void MisfireConditionWreckedStateRejected()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(1, 2, true);
            Assertions.Throws<ArgumentException>(
                () => new FirearmMisfireConditionService().Evaluate(roll, TokenWrecked()),
                "A Wrecked firearm was accepted as a successfully discharged attack.");
        }

        private static void MisfireConditionNullDecisionRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmMisfireConditionService().Evaluate(null, FirearmState.CreateEmpty()),
                "A null natural-roll decision was accepted.");
        }

        private static void MisfireConditionNullStateRejected()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(1, 2, true);
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmMisfireConditionService().Evaluate(roll, null),
                "A null post-discharge state was accepted.");
        }

        private static void MisfireConditionFormat()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(2, 2, true);
            string text = new FirearmMisfireConditionService()
                .Evaluate(roll, FirearmState.CreateEmpty())
                .ToString();
            Assertions.Equal(
                "conditionTransition=NormalToBroken; conditionBefore=Normal; effectiveCondition=Normal; conditionAfter=Broken; stateBefore=[schema=1; rounds=0; ammunition=<none>; condition=Normal]; stateAfter=[schema=1; rounds=0; ammunition=<none>; condition=Broken]",
                text,
                "Misfire condition decision format changed.");
        }

        private static void MisfireConditionMisfireWithoutTransitionRejected()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(1, 2, true);
            FirearmState state = FirearmState.CreateEmpty();
            Assertions.Throws<ArgumentException>(
                () => new FirearmMisfireConditionDecision(
                    roll,
                    state,
                    state,
                    FirearmMisfireConditionTransition.None),
                "A detected misfire was accepted without condition damage.");
        }

        private static void MisfireConditionOrdinaryTransitionRejected()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(3, 2, true);
            FirearmState before = FirearmState.CreateEmpty();
            FirearmState after = FirearmStateMachine.ApplyMisfireDamage(before);
            Assertions.Throws<ArgumentException>(
                () => new FirearmMisfireConditionDecision(
                    roll,
                    before,
                    after,
                    FirearmMisfireConditionTransition.NormalToBroken),
                "An ordinary roll was accepted with misfire condition damage.");
        }

        private static void MisfireConditionUnknownTransitionRejected()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(3, 2, true);
            FirearmState state = FirearmState.CreateEmpty();
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new FirearmMisfireConditionDecision(
                    roll,
                    state,
                    state,
                    (FirearmMisfireConditionTransition)99),
                "An unknown misfire condition transition was accepted.");
        }

        private static void ExplosionOrdinaryNormalNone()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(3, 2, true);
            FirearmMisfireConditionDecision condition =
                new FirearmMisfireConditionService().Evaluate(
                    roll,
                    FirearmState.CreateEmpty());
            FirearmExplosionDecision decision =
                new FirearmExplosionService().Evaluate(condition);
            Assertions.Equal(FirearmExplosionDisposition.None, decision.Disposition, "An ordinary Normal roll scheduled an explosion.");
            Assertions.False(decision.RequiresBurstDamage, "An ordinary Normal roll required burst damage.");
        }

        private static void ExplosionOrdinaryBrokenNone()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(20, 2, true);
            FirearmState broken = FirearmStateMachine.ApplyMisfireDamage(FirearmState.CreateEmpty());
            FirearmMisfireConditionDecision condition =
                new FirearmMisfireConditionService().Evaluate(roll, broken);
            FirearmExplosionDecision decision =
                new FirearmExplosionService().Evaluate(condition);
            Assertions.Equal(FirearmExplosionDisposition.None, decision.Disposition, "An ordinary Broken roll scheduled an explosion.");
            Assertions.False(decision.RequiresBurstDamage, "An ordinary Broken roll required burst damage.");
        }

        private static void ExplosionNormalToBrokenNone()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(1, 2, true);
            FirearmMisfireConditionDecision condition =
                new FirearmMisfireConditionService().Evaluate(
                    roll,
                    FirearmState.CreateEmpty());
            FirearmExplosionDecision decision =
                new FirearmExplosionService().Evaluate(condition);
            Assertions.Equal(FirearmMisfireConditionTransition.NormalToBroken, condition.Transition, "The fixture did not produce NormalToBroken.");
            Assertions.Equal(FirearmExplosionDisposition.None, decision.Disposition, "A first misfire scheduled an explosion.");
            Assertions.False(decision.RequiresBurstDamage, "A first misfire required burst damage.");
        }

        private static void ExplosionBrokenToWreckedDamagesBurst()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(2, 2, true);
            FirearmState broken = FirearmStateMachine.ApplyMisfireDamage(FirearmState.CreateEmpty());
            FirearmMisfireConditionDecision condition =
                new FirearmMisfireConditionService().Evaluate(roll, broken);
            FirearmExplosionDecision decision =
                new FirearmExplosionService().Evaluate(condition);
            Assertions.Equal(FirearmMisfireConditionTransition.BrokenToWrecked, condition.Transition, "The fixture did not produce BrokenToWrecked.");
            Assertions.Equal(FirearmExplosionDisposition.DamageBurst, decision.Disposition, "A second misfire did not select burst damage.");
            Assertions.True(decision.RequiresBurstDamage, "A second misfire did not require burst damage.");
            Assertions.Equal(FirearmCondition.Wrecked, decision.Condition.After.Condition, "The explosion decision did not retain the Wrecked result.");
            Assertions.Equal(0, decision.Condition.After.LoadedRounds, "The explosion decision restored the discharged round.");
        }

        private static void ExplosionReflexDcTwelve()
        {
            Assertions.Equal(
                12,
                FirearmExplosionService.ReflexSaveDifficultyClass,
                "The bounded second-misfire Reflex save DC changed.");
        }

        private static void ExplosionNullConditionRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmExplosionService().Evaluate(null),
                "A null misfire-condition decision was accepted by explosion policy.");
        }

        private static void ExplosionDecisionFormat()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(1, 2, false);
            FirearmState broken = FirearmStateMachine.ApplyMisfireDamage(FirearmState.CreateEmpty());
            FirearmMisfireConditionDecision condition =
                new FirearmMisfireConditionService().Evaluate(roll, broken);
            string text = new FirearmExplosionService().Evaluate(condition).ToString();
            Assertions.Equal(
                "explosionDisposition=DamageBurst; requiresBurstDamage=True; reflexDC=12; conditionTransition=BrokenToWrecked",
                text,
                "Explosion decision format changed.");
        }

        private static void ExplosionBrokenToWreckedNoneRejected()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(1, 2, true);
            FirearmState broken = FirearmStateMachine.ApplyMisfireDamage(FirearmState.CreateEmpty());
            FirearmMisfireConditionDecision condition =
                new FirearmMisfireConditionService().Evaluate(roll, broken);
            Assertions.Throws<ArgumentException>(
                () => new FirearmExplosionDecision(
                    condition,
                    FirearmExplosionDisposition.None),
                "A BrokenToWrecked second misfire was accepted without burst damage.");
        }

        private static void ExplosionNormalToBrokenBurstRejected()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(1, 2, true);
            FirearmMisfireConditionDecision condition =
                new FirearmMisfireConditionService().Evaluate(
                    roll,
                    FirearmState.CreateEmpty());
            Assertions.Throws<ArgumentException>(
                () => new FirearmExplosionDecision(
                    condition,
                    FirearmExplosionDisposition.DamageBurst),
                "A first NormalToBroken misfire was accepted with explosion damage.");
        }

        private static void ExplosionUnknownDispositionRejected()
        {
            FirearmMisfireDecision roll = new FirearmMisfireService().Evaluate(3, 2, true);
            FirearmMisfireConditionDecision condition =
                new FirearmMisfireConditionService().Evaluate(
                    roll,
                    FirearmState.CreateEmpty());
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new FirearmExplosionDecision(
                    condition,
                    (FirearmExplosionDisposition)99),
                "An unknown explosion disposition was accepted.");
        }

        private static void ExplosionTargetCandidateValid()
        {
            object unit = new object();
            var candidate = new FirearmExplosionTargetCandidate(
                unit,
                " unit-1 ",
                " Ally ",
                1.25f,
                false);
            Assertions.True(
                ReferenceEquals(unit, candidate.Unit),
                "The target candidate lost its exact unit reference.");
            Assertions.Equal(
                "unit-1",
                candidate.StableIdentity,
                "The target identity was not normalized.");
            Assertions.Equal(
                "Ally",
                candidate.DisplayName,
                "The target display name was not normalized.");
            Assertions.Equal(
                1.25f,
                candidate.DistanceMeters,
                "The target distance changed.");
            Assertions.False(
                candidate.IsExactWielder,
                "A nearby candidate became the exact wielder.");
        }

        private static void ExplosionTargetCandidateNullUnitRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmExplosionTargetCandidate(
                    null,
                    "unit-1",
                    "Ally",
                    1f,
                    false),
                "A null explosion target unit was accepted.");
        }

        private static void ExplosionTargetCandidateValueUnitRejected()
        {
            Assertions.Throws<ArgumentException>(
                () => new FirearmExplosionTargetCandidate(
                    42,
                    "unit-1",
                    "Ally",
                    1f,
                    false),
                "A value-type explosion target was accepted.");
        }

        private static void ExplosionTargetCandidateBlankIdentityRejected()
        {
            Assertions.Throws<ArgumentException>(
                () => new FirearmExplosionTargetCandidate(
                    new object(),
                    " ",
                    "Ally",
                    1f,
                    false),
                "A blank stable target identity was accepted.");
        }

        private static void ExplosionTargetCandidateBlankNameRejected()
        {
            Assertions.Throws<ArgumentException>(
                () => new FirearmExplosionTargetCandidate(
                    new object(),
                    "unit-1",
                    " ",
                    1f,
                    false),
                "A blank explosion target display name was accepted.");
        }

        private static void ExplosionTargetCandidateNegativeDistanceRejected()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new FirearmExplosionTargetCandidate(
                    new object(),
                    "unit-1",
                    "Ally",
                    -0.01f,
                    false),
                "A negative explosion target distance was accepted.");
        }

        private static void ExplosionTargetCandidateNonfiniteDistanceRejected()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new FirearmExplosionTargetCandidate(
                    new object(),
                    "unit-1",
                    "Ally",
                    float.NaN,
                    false),
                "A NaN explosion target distance was accepted.");
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new FirearmExplosionTargetCandidate(
                    new object(),
                    "unit-1",
                    "Ally",
                    float.PositiveInfinity,
                    false),
                "An infinite explosion target distance was accepted.");
        }

        private static void ExplosionTargetPlanExactOnly()
        {
            FirearmExplosionTargetCandidate wielder = ExplosionCandidate(
                new object(),
                "wielder",
                "Wielder",
                0f,
                true);
            FirearmExplosionTargetPlan plan =
                new FirearmExplosionTargetPlanService().Build(
                    wielder,
                    new FirearmExplosionTargetCandidate[0]);
            Assertions.Equal(1, plan.TargetCount, "The exact-only plan had the wrong target count.");
            Assertions.Equal(0, plan.ObservedCandidates, "The exact-only plan observed nearby candidates.");
            Assertions.Equal(0, plan.DuplicateCandidates, "The exact-only plan found duplicates.");
            Assertions.True(
                ReferenceEquals(wielder, plan.Targets[0]),
                "The exact-only plan did not retain the exact wielder.");
        }

        private static void ExplosionTargetPlanOrdersAndWielderLast()
        {
            var wielder = ExplosionCandidate(
                new object(),
                "wielder",
                "Wielder",
                0f,
                true);
            var farther = ExplosionCandidate(
                new object(),
                "unit-c",
                "Farther",
                1.5f,
                false);
            var tieB = ExplosionCandidate(
                new object(),
                "unit-b",
                "Tie B",
                0.5f,
                false);
            var tieA = ExplosionCandidate(
                new object(),
                "unit-a",
                "Tie A",
                0.5f,
                false);
            FirearmExplosionTargetPlan plan =
                new FirearmExplosionTargetPlanService().Build(
                    wielder,
                    new[] { farther, tieB, tieA });
            Assertions.Equal(4, plan.TargetCount, "The ordered plan lost a target.");
            Assertions.True(ReferenceEquals(tieA, plan.Targets[0]), "The stable tie order was wrong at index zero.");
            Assertions.True(ReferenceEquals(tieB, plan.Targets[1]), "The stable tie order was wrong at index one.");
            Assertions.True(ReferenceEquals(farther, plan.Targets[2]), "The farther target was not ordered after nearer targets.");
            Assertions.True(ReferenceEquals(wielder, plan.Targets[3]), "The exact wielder was not last.");
        }

        private static void ExplosionTargetPlanDedupesExactWielder()
        {
            object unit = new object();
            var wielder = ExplosionCandidate(
                unit,
                "wielder",
                "Wielder",
                0f,
                true);
            var queryCopy = ExplosionCandidate(
                unit,
                "wielder",
                "Wielder",
                0f,
                false);
            FirearmExplosionTargetPlan plan =
                new FirearmExplosionTargetPlanService().Build(
                    wielder,
                    new[] { queryCopy });
            Assertions.Equal(1, plan.TargetCount, "The query's exact-wielder duplicate was retained.");
            Assertions.Equal(1, plan.ObservedCandidates, "The exact-wielder query candidate was not observed.");
            Assertions.Equal(1, plan.DuplicateCandidates, "The exact-wielder query candidate was not counted as a duplicate.");
        }

        private static void ExplosionTargetPlanDedupesNearbyReference()
        {
            var wielder = ExplosionCandidate(
                new object(),
                "wielder",
                "Wielder",
                0f,
                true);
            object nearbyUnit = new object();
            var first = ExplosionCandidate(
                nearbyUnit,
                "nearby-a",
                "Nearby A",
                1f,
                false);
            var duplicate = ExplosionCandidate(
                nearbyUnit,
                "nearby-b",
                "Nearby B",
                2f,
                false);
            FirearmExplosionTargetPlan plan =
                new FirearmExplosionTargetPlanService().Build(
                    wielder,
                    new[] { first, duplicate });
            Assertions.Equal(2, plan.TargetCount, "The nearby duplicate changed the unique target count.");
            Assertions.Equal(2, plan.ObservedCandidates, "The nearby duplicate was not observed.");
            Assertions.Equal(1, plan.DuplicateCandidates, "The nearby duplicate was not counted.");
            Assertions.True(ReferenceEquals(first, plan.Targets[0]), "The first nearby candidate was not retained.");
        }

        private static void ExplosionTargetPlanStableTieOrder()
        {
            var wielder = ExplosionCandidate(
                new object(),
                "wielder",
                "Wielder",
                0f,
                true);
            var second = ExplosionCandidate(
                new object(),
                "same-id",
                "Zulu",
                1f,
                false);
            var first = ExplosionCandidate(
                new object(),
                "same-id",
                "Alpha",
                1f,
                false);
            FirearmExplosionTargetPlan plan =
                new FirearmExplosionTargetPlanService().Build(
                    wielder,
                    new[] { second, first });
            Assertions.True(ReferenceEquals(first, plan.Targets[0]), "Display name did not break a complete distance/identity tie.");
            Assertions.True(ReferenceEquals(second, plan.Targets[1]), "The stable display-name tie order was wrong.");
        }

        private static void ExplosionTargetPlanNullExactRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmExplosionTargetPlanService().Build(
                    null,
                    new FirearmExplosionTargetCandidate[0]),
                "A null exact wielder was accepted by the target planner.");
        }

        private static void ExplosionTargetPlanExactFlagRequired()
        {
            FirearmExplosionTargetCandidate notWielder = ExplosionCandidate(
                new object(),
                "unit",
                "Unit",
                0f,
                false);
            Assertions.Throws<ArgumentException>(
                () => new FirearmExplosionTargetPlanService().Build(
                    notWielder,
                    new FirearmExplosionTargetCandidate[0]),
                "An unmarked exact wielder was accepted by the target planner.");
        }

        private static void ExplosionTargetPlanNullNearbyRejected()
        {
            FirearmExplosionTargetCandidate wielder = ExplosionCandidate(
                new object(),
                "wielder",
                "Wielder",
                0f,
                true);
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmExplosionTargetPlanService().Build(
                    wielder,
                    null),
                "A null nearby-target sequence was accepted.");
        }

        private static void ExplosionTargetPlanNullCandidateRejected()
        {
            FirearmExplosionTargetCandidate wielder = ExplosionCandidate(
                new object(),
                "wielder",
                "Wielder",
                0f,
                true);
            Assertions.Throws<ArgumentException>(
                () => new FirearmExplosionTargetPlanService().Build(
                    wielder,
                    new FirearmExplosionTargetCandidate[] { null }),
                "A null nearby target candidate was accepted.");
        }

        private static void ExplosionTargetPlanNearbyExactFlagRejected()
        {
            FirearmExplosionTargetCandidate wielder = ExplosionCandidate(
                new object(),
                "wielder",
                "Wielder",
                0f,
                true);
            FirearmExplosionTargetCandidate invalidNearby = ExplosionCandidate(
                new object(),
                "other",
                "Other",
                1f,
                true);
            Assertions.Throws<ArgumentException>(
                () => new FirearmExplosionTargetPlanService().Build(
                    wielder,
                    new[] { invalidNearby }),
                "A nearby candidate claiming exact-wielder status was accepted.");
        }

        private static void ExplosionTargetPlanConstructorRequiresWielderLast()
        {
            FirearmExplosionTargetCandidate wielder = ExplosionCandidate(
                new object(),
                "wielder",
                "Wielder",
                0f,
                true);
            FirearmExplosionTargetCandidate nearby = ExplosionCandidate(
                new object(),
                "nearby",
                "Nearby",
                1f,
                false);
            Assertions.Throws<ArgumentException>(
                () => new FirearmExplosionTargetPlan(
                    new[] { wielder, nearby },
                    1,
                    0),
                "A target plan with the exact wielder before a nearby target was accepted.");
        }

        private static void ExplosionTargetResultFormat()
        {
            var result = new FirearmExplosionTargetResult(
                "Ally",
                "unit-1",
                1.25f,
                false,
                13,
                23,
                true,
                true,
                8,
                8,
                4,
                20,
                16);
            Assertions.Equal(
                "target=Ally; unitId=unit-1; distanceMeters=1.25; exactWielder=False; reflexNaturalD20=13; reflexTotal=23; reflexPassed=True; halfBecauseSavingThrow=True; damageBeforeDifficulty=8; damageWithoutReduction=8; appliedDamage=4; hpBefore=20; hpAfter=16; hpLoss=4",
                result.ToString(),
                "Per-target explosion result formatting changed.");
        }

        private static void ExplosionTargetResultInvalidHalfFlagRejected()
        {
            Assertions.Throws<ArgumentException>(
                () => new FirearmExplosionTargetResult(
                    "Ally",
                    "unit-1",
                    1f,
                    false,
                    10,
                    12,
                    true,
                    false,
                    8,
                    8,
                    4,
                    20,
                    16),
                "A save result inconsistent with the native half-damage flag was accepted.");
        }

        private static void ExplosionTargetResultInvalidRollRejected()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => NewExplosionTargetResult(0, 1f),
                "Natural d20 zero was accepted for target evidence.");
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => NewExplosionTargetResult(21, 1f),
                "Natural d20 twenty-one was accepted for target evidence.");
        }

        private static void ExplosionTargetResultInvalidDistanceRejected()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => NewExplosionTargetResult(10, float.NaN),
                "NaN target-result distance was accepted.");
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => NewExplosionTargetResult(10, -1f),
                "Negative target-result distance was accepted.");
        }

        private static void ExplosionTargetResultAllowsNegativeHitPoints()
        {
            var result = new FirearmExplosionTargetResult(
                "Wielder",
                "unit-1",
                0f,
                true,
                1,
                1,
                false,
                false,
                10,
                10,
                10,
                -1,
                -11);
            Assertions.Equal(-1, result.HitPointsBefore, "Negative pre-damage HP evidence was not retained.");
            Assertions.Equal(-11, result.HitPointsAfter, "Negative post-damage HP evidence was not retained.");
            Assertions.True(result.ToString().Contains("hpLoss=10"), "Negative HP evidence formatted the loss incorrectly.");
        }

        private static void MisfireInvalidRollZero()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new FirearmMisfireService().Evaluate(0, 2, true),
                "Natural d20 zero was accepted.");
        }

        private static void MisfireInvalidRollTwentyOne()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new FirearmMisfireService().Evaluate(21, 2, true),
                "Natural d20 twenty-one was accepted.");
        }

        private static void MisfireZeroThresholdNaturalOneNativeMiss()
        {
            FirearmMisfireDecision nativeMiss =
                new FirearmMisfireService().Evaluate(1, 0, false);
            Assertions.False(nativeMiss.IsMisfire,
                "A zero effective threshold classified natural 1 as a misfire.");
            Assertions.False(nativeMiss.FinalSuccess,
                "A zero threshold converted native natural-1 miss into a hit.");
            Assertions.True(nativeMiss.ToString().Contains("misfireRange=none"),
                "Zero-threshold diagnostics displayed an impossible range.");
        }

        private static void MisfireInvalidThresholdTwentyOne()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new FirearmMisfireService().Evaluate(1, 21, true),
                "Misfire threshold twenty-one was accepted.");
        }

        private static void ForcedRollQueueEmpty()
        {
            var queue = new ForcedNaturalRollQueue();
            Assertions.Equal<int?>(null, queue.Pending, "A new forced-roll queue was not empty.");
        }

        private static void ForcedRollQueueSetConsume()
        {
            var queue = new ForcedNaturalRollQueue();
            Assertions.Equal<int?>(null, queue.Set(2), "The first queued roll unexpectedly replaced a value.");
            Assertions.Equal<int?>(2, queue.Pending, "The queued roll was not visible.");
            int naturalRoll;
            Assertions.True(queue.TryConsume(out naturalRoll), "The queued roll was not consumed.");
            Assertions.Equal(2, naturalRoll, "The consumed roll was incorrect.");
            Assertions.Equal<int?>(null, queue.Pending, "The queue was not empty after consumption.");
        }

        private static void ForcedRollQueueReplace()
        {
            var queue = new ForcedNaturalRollQueue();
            queue.Set(1);
            Assertions.Equal<int?>(1, queue.Set(20), "Replacing a queued roll did not return the previous value.");
            Assertions.Equal<int?>(20, queue.Pending, "The replacement roll was not retained.");
        }

        private static void ForcedRollQueueCancel()
        {
            var queue = new ForcedNaturalRollQueue();
            queue.Set(3);
            Assertions.Equal<int?>(3, queue.Cancel(), "Cancel did not return the queued roll.");
            Assertions.Equal<int?>(null, queue.Pending, "Cancel did not clear the queue.");
        }

        private static void ForcedRollQueueCancelEmpty()
        {
            var queue = new ForcedNaturalRollQueue();
            Assertions.Equal<int?>(null, queue.Cancel(), "Canceling an empty queue returned a value.");
        }

        private static void ForcedRollQueueConsumeEmpty()
        {
            var queue = new ForcedNaturalRollQueue();
            int naturalRoll;
            Assertions.False(queue.TryConsume(out naturalRoll), "An empty queue reported a consumed roll.");
            Assertions.Equal(0, naturalRoll, "An empty queue returned a nonzero sentinel.");
        }

        private static void ForcedRollQueueInvalidZero()
        {
            var queue = new ForcedNaturalRollQueue();
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => queue.Set(0),
                "Forced natural d20 zero was accepted.");
            Assertions.Equal<int?>(null, queue.Pending, "An invalid forced roll mutated the queue.");
        }

        private static void ForcedRollQueueInvalidTwentyOne()
        {
            var queue = new ForcedNaturalRollQueue();
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => queue.Set(21),
                "Forced natural d20 twenty-one was accepted.");
            Assertions.Equal<int?>(null, queue.Pending, "An invalid forced roll mutated the queue.");
        }

        private static void MisfirePatchRollSetterExact()
        {
            MethodInfo method = typeof(ExactMisfireRuleAttackRoll)
                .GetProperty(
                    "Roll",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .GetSetMethod(true);
            Assertions.True(
                FirearmMisfirePatchContract.IsCompatibleRollSetter(
                    method,
                    typeof(ExactMisfireRuleAttackRoll),
                    typeof(FakeRollEntry)),
                "The exact private Roll setter contract was rejected.");
        }

        private static void MisfirePatchRollSetterPublicRejected()
        {
            MethodInfo method = typeof(PublicRollSetterRuleAttackRoll)
                .GetProperty(
                    "Roll",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .GetSetMethod(true);
            Assertions.False(
                FirearmMisfirePatchContract.IsCompatibleRollSetter(
                    method,
                    typeof(PublicRollSetterRuleAttackRoll),
                    typeof(FakeRollEntry)),
                "A public Roll setter was accepted.");
        }

        private static void MisfirePatchRollSetterWrongEntryRejected()
        {
            MethodInfo method = typeof(WrongRollEntrySetterRuleAttackRoll)
                .GetProperty(
                    "Roll",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .GetSetMethod(true);
            Assertions.False(
                FirearmMisfirePatchContract.IsCompatibleRollSetter(
                    method,
                    typeof(WrongRollEntrySetterRuleAttackRoll),
                    typeof(FakeRollEntry)),
                "A Roll setter with the wrong entry type was accepted.");
        }

        private static void MisfirePatchRollSetterInheritedRejected()
        {
            MethodInfo method = typeof(BaseRollSetterRuleAttackRoll)
                .GetProperty(
                    "Roll",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .GetSetMethod(true);
            Assertions.False(
                FirearmMisfirePatchContract.IsCompatibleRollSetter(
                    method,
                    typeof(InheritedRollSetterRuleAttackRoll),
                    typeof(FakeRollEntry)),
                "An inherited Roll setter was accepted for the derived rule type.");
        }

        private static void MisfirePatchRollSetterNullMethodRejected()
        {
            Assertions.False(
                FirearmMisfirePatchContract.IsCompatibleRollSetter(
                    null,
                    typeof(ExactMisfireRuleAttackRoll),
                    typeof(FakeRollEntry)),
                "A null Roll setter was accepted.");
        }

        private static void MisfirePatchRollSetterNullRuleTypeRejected()
        {
            MethodInfo method = typeof(ExactMisfireRuleAttackRoll)
                .GetProperty("Roll")
                .GetSetMethod(true);
            Assertions.Throws<ArgumentNullException>(
                () => FirearmMisfirePatchContract.IsCompatibleRollSetter(
                    method,
                    null,
                    typeof(FakeRollEntry)),
                "A null RuleAttackRoll type was accepted for the Roll setter contract.");
        }

        private static void MisfirePatchRollSetterNullEntryTypeRejected()
        {
            MethodInfo method = typeof(ExactMisfireRuleAttackRoll)
                .GetProperty("Roll")
                .GetSetMethod(true);
            Assertions.Throws<ArgumentNullException>(
                () => FirearmMisfirePatchContract.IsCompatibleRollSetter(
                    method,
                    typeof(ExactMisfireRuleAttackRoll),
                    null),
                "A null RollEntry type was accepted for the Roll setter contract.");
        }

        private static void MisfirePatchSuccessExact()
        {
            MethodInfo method = typeof(ExactMisfireRuleAttackRoll).GetMethod(
                "IsSuccessRoll",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
            Assertions.True(
                FirearmMisfirePatchContract.IsCompatibleSuccessRoll(
                    method,
                    typeof(ExactMisfireRuleAttackRoll)),
                "The exact IsSuccessRoll(int) contract was rejected.");
        }

        private static void MisfirePatchSuccessPrivateRejected()
        {
            MethodInfo method = typeof(PrivateSuccessRuleAttackRoll).GetMethod(
                "IsSuccessRoll",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            Assertions.False(
                FirearmMisfirePatchContract.IsCompatibleSuccessRoll(
                    method,
                    typeof(PrivateSuccessRuleAttackRoll)),
                "A private IsSuccessRoll method was accepted.");
        }

        private static void MisfirePatchSuccessWrongArgumentRejected()
        {
            MethodInfo method = typeof(WrongArgumentSuccessRuleAttackRoll).GetMethod("IsSuccessRoll");
            Assertions.False(
                FirearmMisfirePatchContract.IsCompatibleSuccessRoll(
                    method,
                    typeof(WrongArgumentSuccessRuleAttackRoll)),
                "An IsSuccessRoll method with the wrong argument type was accepted.");
        }

        private static void MisfirePatchSuccessWrongReturnRejected()
        {
            MethodInfo method = typeof(WrongReturnSuccessRuleAttackRoll).GetMethod("IsSuccessRoll");
            Assertions.False(
                FirearmMisfirePatchContract.IsCompatibleSuccessRoll(
                    method,
                    typeof(WrongReturnSuccessRuleAttackRoll)),
                "An IsSuccessRoll method with the wrong return type was accepted.");
        }

        private static void MisfirePatchSuccessStaticRejected()
        {
            MethodInfo method = typeof(StaticSuccessRuleAttackRoll).GetMethod("IsSuccessRoll");
            Assertions.False(
                FirearmMisfirePatchContract.IsCompatibleSuccessRoll(
                    method,
                    typeof(StaticSuccessRuleAttackRoll)),
                "A static IsSuccessRoll method was accepted.");
        }

        private static void MisfirePatchSuccessGenericRejected()
        {
            MethodInfo method = typeof(GenericSuccessRuleAttackRoll).GetMethod("IsSuccessRoll");
            Assertions.False(
                FirearmMisfirePatchContract.IsCompatibleSuccessRoll(
                    method,
                    typeof(GenericSuccessRuleAttackRoll)),
                "A generic IsSuccessRoll method was accepted.");
        }

        private static void MisfirePatchSuccessInheritedRejected()
        {
            MethodInfo method = typeof(BaseSuccessRuleAttackRoll).GetMethod(
                "IsSuccessRoll",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
            Assertions.False(
                FirearmMisfirePatchContract.IsCompatibleSuccessRoll(
                    method,
                    typeof(InheritedSuccessRuleAttackRoll)),
                "An inherited IsSuccessRoll method was accepted for the derived rule type.");
        }

        private static void MisfirePatchSuccessNullMethodRejected()
        {
            Assertions.False(
                FirearmMisfirePatchContract.IsCompatibleSuccessRoll(
                    null,
                    typeof(ExactMisfireRuleAttackRoll)),
                "A null IsSuccessRoll method was accepted.");
        }

        private static void MisfirePatchSuccessNullRuleTypeRejected()
        {
            MethodInfo method = typeof(ExactMisfireRuleAttackRoll).GetMethod("IsSuccessRoll");
            Assertions.Throws<ArgumentNullException>(
                () => FirearmMisfirePatchContract.IsCompatibleSuccessRoll(
                    method,
                    null),
                "A null RuleAttackRoll type was accepted for the IsSuccessRoll contract.");
        }

        private static void EventGateFirstAndDuplicate()
        {
            var gate = new ReferenceEventGate();
            var eventObject = new object();
            Assertions.True(gate.TryMark(eventObject), "First event observation was rejected.");
            Assertions.False(gate.TryMark(eventObject), "Duplicate event observation was accepted.");
        }

        private static void EventGateReferenceIdentity()
        {
            var gate = new ReferenceEventGate();
            var first = new ValueEqualItem(7);
            var second = new ValueEqualItem(7);
            Assertions.True(gate.TryMark(first), "First value-equal event was rejected.");
            Assertions.True(gate.TryMark(second), "Distinct value-equal event was not treated independently.");
        }

        private static void EventGateNull()
        {
            Assertions.Throws<ArgumentNullException>(
                () => new ReferenceEventGate().TryMark(null),
                "A null event identity was accepted.");
        }

        private static void EventGateValueType()
        {
            Assertions.Throws<ArgumentException>(
                () => new ReferenceEventGate().TryMark(42),
                "A boxed value-type event identity was accepted.");
        }

        private static void PatchTargetExactContract()
        {
            Assertions.True(
                RuleEventPatchContract.IsCompatibleOnTrigger(
                    typeof(ExactRuleEvent).GetMethod("OnTrigger"),
                    typeof(FakeRulebookEventContext)),
                "The exact Kingmaker OnTrigger contract was rejected.");
        }

        private static void PatchTargetNullMethodRejected()
        {
            Assertions.False(
                RuleEventPatchContract.IsCompatibleOnTrigger(
                    null,
                    typeof(FakeRulebookEventContext)),
                "A null method was accepted as a patch target.");
        }

        private static void PatchTargetZeroArgumentRejected()
        {
            Assertions.False(
                RuleEventPatchContract.IsCompatibleOnTrigger(
                    typeof(ZeroArgumentRuleEvent).GetMethod("OnTrigger"),
                    typeof(FakeRulebookEventContext)),
                "The obsolete zero-argument OnTrigger shape was accepted.");
        }

        private static void PatchTargetWrongContextRejected()
        {
            Assertions.False(
                RuleEventPatchContract.IsCompatibleOnTrigger(
                    typeof(WrongContextRuleEvent).GetMethod("OnTrigger"),
                    typeof(FakeRulebookEventContext)),
                "An OnTrigger callback with the wrong context type was accepted.");
        }

        private static void PatchTargetMultipleArgumentsRejected()
        {
            Assertions.False(
                RuleEventPatchContract.IsCompatibleOnTrigger(
                    typeof(MultipleArgumentRuleEvent).GetMethod("OnTrigger"),
                    typeof(FakeRulebookEventContext)),
                "A multi-argument OnTrigger callback was accepted.");
        }

        private static void PatchTargetStaticRejected()
        {
            Assertions.False(
                RuleEventPatchContract.IsCompatibleOnTrigger(
                    typeof(StaticRuleEvent).GetMethod("OnTrigger"),
                    typeof(FakeRulebookEventContext)),
                "A static OnTrigger callback was accepted.");
        }

        private static void PatchTargetGenericRejected()
        {
            Assertions.False(
                RuleEventPatchContract.IsCompatibleOnTrigger(
                    typeof(GenericRuleEvent).GetMethod("OnTrigger"),
                    typeof(FakeRulebookEventContext)),
                "A generic OnTrigger callback was accepted.");
        }

        private static void PatchTargetNonVoidRejected()
        {
            Assertions.False(
                RuleEventPatchContract.IsCompatibleOnTrigger(
                    typeof(NonVoidRuleEvent).GetMethod("OnTrigger"),
                    typeof(FakeRulebookEventContext)),
                "A non-void OnTrigger callback was accepted.");
        }

        private static void PatchTargetNullContextRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => RuleEventPatchContract.IsCompatibleOnTrigger(
                    typeof(ExactRuleEvent).GetMethod("OnTrigger"),
                    null),
                "A null rule-event context type was accepted.");
        }

        private static FirearmStateTokenReconciliationService Reconciler()
        {
            return new FirearmStateTokenReconciliationService();
        }

        private static void TokenReconcileNoToken()
        {
            FirearmStateTokenReconciliationDecision result = Reconciler().Evaluate(
                Array.Empty<string>(),
                Array.Empty<string>());
            Assertions.Equal(FirearmStateTokenReconciliationAction.NoToken, result.Action, "No-token action mismatch.");
            Assertions.Equal(null, result.TokenToRestore, "No-token decision requested restoration.");
        }

        private static void TokenReconcilePreserved()
        {
            FirearmStateTokenReconciliationDecision result = Reconciler().Evaluate(
                new[] { "loaded" },
                new[] { "loaded" });
            Assertions.Equal(FirearmStateTokenReconciliationAction.Preserved, result.Action, "Preserved action mismatch.");
            Assertions.Equal(null, result.TokenToRestore, "Preserved token requested restoration.");
        }

        private static void TokenReconcileRestore()
        {
            FirearmStateTokenReconciliationDecision result = Reconciler().Evaluate(
                new[] { "loaded" },
                Array.Empty<string>());
            Assertions.Equal(FirearmStateTokenReconciliationAction.RestoreMissing, result.Action, "Restore action mismatch.");
            Assertions.Equal("loaded", result.TokenToRestore, "Wrong state token selected for restoration.");
        }

        private static void TokenReconcileAppearedConflict()
        {
            FirearmStateTokenReconciliationDecision result = Reconciler().Evaluate(
                Array.Empty<string>(),
                new[] { "loaded" });
            Assertions.Equal(FirearmStateTokenReconciliationAction.Conflict, result.Action, "Appeared-token conflict was not detected.");
            Assertions.Equal(null, result.TokenToRestore, "Conflict must not request restoration.");
        }

        private static void TokenReconcileChangedConflict()
        {
            FirearmStateTokenReconciliationDecision result = Reconciler().Evaluate(
                new[] { "loaded" },
                new[] { "broken" });
            Assertions.Equal(FirearmStateTokenReconciliationAction.Conflict, result.Action, "Changed-token conflict was not detected.");
        }

        private static void TokenReconcileMultipleBeforeConflict()
        {
            FirearmStateTokenReconciliationDecision result = Reconciler().Evaluate(
                new[] { "loaded", "broken" },
                Array.Empty<string>());
            Assertions.Equal(FirearmStateTokenReconciliationAction.Conflict, result.Action, "Multiple before tokens were not rejected.");
        }

        private static void TokenReconcileMultipleAfterConflict()
        {
            FirearmStateTokenReconciliationDecision result = Reconciler().Evaluate(
                new[] { "loaded" },
                new[] { "loaded", "broken" });
            Assertions.Equal(FirearmStateTokenReconciliationAction.Conflict, result.Action, "Multiple after tokens were not rejected.");
        }

        private static void TokenReconcileNullBefore()
        {
            Assertions.Throws<ArgumentNullException>(
                () => Reconciler().Evaluate(null, Array.Empty<string>()),
                "A null before-token collection was accepted.");
        }

        private static void TokenReconcileBlankToken()
        {
            Assertions.Throws<ArgumentException>(
                () => Reconciler().Evaluate(new[] { " " }, Array.Empty<string>()),
                "A blank state-token ID was accepted.");
        }

        private static void TokenReconcileFormatAndDefensiveCopy()
        {
            string[] before = { "loaded" };
            string[] after = Array.Empty<string>();
            FirearmStateTokenReconciliationDecision result = Reconciler().Evaluate(before, after);
            before[0] = "changed-after-construction";
            Assertions.Equal("loaded", result.Before[0], "Decision did not defensively copy before tokens.");
            string text = result.ToString();
            Assertions.True(text.Contains("action=RestoreMissing"), "Reconciliation format omitted action.");
            Assertions.True(text.Contains("restore=loaded"), "Reconciliation format omitted restoration token.");
        }

        private static void StateAmmunitionIdValid()
        {
            AmmunitionId ammunition = new AmmunitionId("kmg.ammunition:lead_ball-1");
            Assertions.Equal("kmg.ammunition:lead_ball-1", ammunition.Value, "Ammunition ID value mismatch.");
            Assertions.Equal(ammunition.Value, ammunition.ToString(), "Ammunition ID formatting mismatch.");
        }

        private static void StateAmmunitionIdValueEquality()
        {
            AmmunitionId left = LeadBall();
            AmmunitionId right = LeadBall();
            Assertions.True(left.Equals(right), "Equal ammunition IDs must compare equal.");
            Assertions.True(left == right, "Ammunition equality operator mismatch.");
            Assertions.False(left != right, "Ammunition inequality operator mismatch.");
            Assertions.Equal(left.GetHashCode(), right.GetHashCode(), "Equal ammunition IDs require equal hashes.");
            Assertions.True(left.CompareTo(PaperCartridge()) < 0, "Ammunition ordering must use ordinal value order.");
        }

        private static void StateAmmunitionIdUppercaseRejected()
        {
            Assertions.Throws<ArgumentException>(() =>
                new AmmunitionId("Kmg.ammunition.lead-ball"),
                "Uppercase ammunition IDs must fail.");
        }

        private static void StateAmmunitionIdNullRejected()
        {
            Assertions.Throws<ArgumentNullException>(() =>
                new AmmunitionId(null),
                "Null ammunition IDs must fail.");
        }

        private static void StateAmmunitionIdEmptyRejected()
        {
            Assertions.Throws<ArgumentException>(() =>
                new AmmunitionId(string.Empty),
                "Empty ammunition IDs must fail.");
        }

        private static void StateAmmunitionIdLeadingSeparatorRejected()
        {
            Assertions.Throws<ArgumentException>(() =>
                new AmmunitionId(".kmg.ammunition.lead-ball"),
                "A leading separator must fail.");
        }

        private static void StateAmmunitionIdWhitespaceRejected()
        {
            Assertions.Throws<ArgumentException>(() =>
                new AmmunitionId("kmg.ammunition lead-ball"),
                "Whitespace in an ammunition ID must fail.");
        }

        private static void StateAmmunitionIdTooLongRejected()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                new AmmunitionId(new string('a', AmmunitionId.MaximumLength + 1)),
                "Oversized ammunition IDs must fail.");
        }

        private static void StateRulesValid()
        {
            FirearmStateRules rules = StateRules(2, LeadBall(), PaperCartridge());
            Assertions.Equal(2, rules.Capacity, "State-rule capacity mismatch.");
            Assertions.Equal(2, rules.CompatibleAmmunitionCount, "State-rule ammunition count mismatch.");
            Assertions.True(rules.IsCompatible(LeadBall()), "Lead ball must be compatible.");
            Assertions.False(rules.IsCompatible(AlchemicalRound()), "Unlisted ammunition must be incompatible.");
            Assertions.False(rules.IsCompatible(null), "Null ammunition must be incompatible.");
        }

        private static void StateRulesReturnsSortedCopy()
        {
            FirearmStateRules rules = StateRules(2, PaperCartridge(), LeadBall());
            AmmunitionId[] first = rules.GetCompatibleAmmunition();
            Assertions.Equal(LeadBall(), first[0], "Compatible ammunition must be sorted.");
            Assertions.Equal(PaperCartridge(), first[1], "Compatible ammunition sort mismatch.");
            first[0] = AlchemicalRound();
            AmmunitionId[] second = rules.GetCompatibleAmmunition();
            Assertions.Equal(LeadBall(), second[0], "Returned ammunition arrays must be defensive copies.");
            Assertions.Equal(
                "capacity=2; compatible=[kmg.ammunition.lead-ball,kmg.ammunition.paper-cartridge]",
                rules.ToString(),
                "State-rule formatting changed.");
        }

        private static void StateRulesCapacityZeroRejected()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                StateRules(0, LeadBall()),
                "Zero state capacity must fail.");
        }

        private static void StateRulesCapacityTooLargeRejected()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                StateRules(FirearmDefinition.MaximumCapacity + 1, LeadBall()),
                "Oversized state capacity must fail.");
        }

        private static void StateRulesNullCollectionRejected()
        {
            Assertions.Throws<ArgumentNullException>(() =>
                new FirearmStateRules(1, null),
                "A null compatibility collection must fail.");
        }

        private static void StateRulesEmptyCollectionRejected()
        {
            Assertions.Throws<ArgumentException>(() =>
                StateRules(1, new AmmunitionId[0]),
                "An empty compatibility collection must fail.");
        }

        private static void StateRulesNullEntryRejected()
        {
            Assertions.Throws<ArgumentException>(() =>
                StateRules(1, LeadBall(), null),
                "A null compatibility entry must fail.");
        }

        private static void StateRulesDuplicateRejected()
        {
            Assertions.Throws<ArgumentException>(() =>
                StateRules(1, LeadBall(), LeadBall()),
                "Duplicate compatibility IDs must fail.");
        }

        private static void StateEmptyCanonical()
        {
            FirearmState state = FirearmState.CreateEmpty();
            Assertions.Equal(FirearmState.CurrentSchemaVersion, state.SchemaVersion, "State schema mismatch.");
            Assertions.Equal(0, state.LoadedRounds, "Empty state round count mismatch.");
            Assertions.Equal<AmmunitionId>(null, state.LoadedAmmunition, "Empty state must not have ammunition.");
            Assertions.Equal(FirearmCondition.Normal, state.Condition, "Empty state condition mismatch.");
            Assertions.True(state.IsEmpty, "Canonical empty state must report empty.");
        }

        private static void StateValueEquality()
        {
            FirearmState left = LoadedState(2, LeadBall(), FirearmCondition.Broken);
            FirearmState right = LoadedState(2, LeadBall(), FirearmCondition.Broken);
            Assertions.True(left.Equals(right), "Equal firearm states must compare equal.");
            Assertions.True(left == right, "Firearm-state equality operator mismatch.");
            Assertions.False(left != right, "Firearm-state inequality operator mismatch.");
            Assertions.Equal(left.GetHashCode(), right.GetHashCode(), "Equal firearm states require equal hashes.");
        }

        private static void StateFormattingDeterministic()
        {
            FirearmState state = LoadedState(1, LeadBall(), FirearmCondition.Broken);
            Assertions.Equal(
                "schema=1; rounds=1; ammunition=kmg.ammunition.lead-ball; condition=Broken",
                state.ToString(),
                "Firearm-state formatting changed.");
        }

        private static void StateInvalidSchemaRejected()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                new FirearmState(2, 0, null, FirearmCondition.Normal),
                "Unsupported state schemas must fail.");
        }

        private static void StateNegativeRoundsRejected()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                new FirearmState(FirearmState.CurrentSchemaVersion, -1, null, FirearmCondition.Normal),
                "Negative loaded rounds must fail.");
        }

        private static void StateLoadedWithoutAmmunitionRejected()
        {
            Assertions.Throws<ArgumentNullException>(() =>
                new FirearmState(FirearmState.CurrentSchemaVersion, 1, null, FirearmCondition.Normal),
                "Loaded state without ammunition must fail.");
        }

        private static void StateEmptyWithAmmunitionRejected()
        {
            Assertions.Throws<ArgumentException>(() =>
                new FirearmState(FirearmState.CurrentSchemaVersion, 0, LeadBall(), FirearmCondition.Normal),
                "Empty state retaining ammunition must fail.");
        }

        private static void StateUnknownConditionRejected()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                new FirearmState(FirearmState.CurrentSchemaVersion, 0, null, FirearmCondition.Unknown),
                "Unknown state condition must fail.");
        }

        private static void StateWreckedLoadedRejected()
        {
            Assertions.Throws<ArgumentException>(() =>
                LoadedState(1, LeadBall(), FirearmCondition.Wrecked),
                "A wrecked firearm cannot remain loaded.");
        }

        private static void StateLoadEmpty()
        {
            FirearmState original = FirearmState.CreateEmpty();
            FirearmState loaded = FirearmStateMachine.Load(original, StateRules(1, LeadBall()), LeadBall(), 1);
            Assertions.True(original.IsEmpty, "Load must not mutate the original state.");
            Assertions.Equal(1, loaded.LoadedRounds, "Load transition round count mismatch.");
            Assertions.Equal(LeadBall(), loaded.LoadedAmmunition, "Load transition ammunition mismatch.");
            Assertions.Equal(FirearmCondition.Normal, loaded.Condition, "Load transition condition changed.");
        }

        private static void StateLoadPartialToCapacity()
        {
            FirearmState original = LoadedState(1, LeadBall(), FirearmCondition.Normal);
            FirearmState loaded = FirearmStateMachine.Load(original, StateRules(3, LeadBall()), LeadBall(), 2);
            Assertions.Equal(1, original.LoadedRounds, "Partial load mutated the original state.");
            Assertions.Equal(3, loaded.LoadedRounds, "Partial load did not reach capacity.");
        }

        private static void StateLoadBroken()
        {
            FirearmState broken = LoadedState(0, null, FirearmCondition.Broken);
            FirearmState loaded = FirearmStateMachine.Load(broken, StateRules(1, LeadBall()), LeadBall(), 1);
            Assertions.Equal(FirearmCondition.Broken, loaded.Condition, "Loading a broken firearm changed condition.");
            Assertions.Equal(1, loaded.LoadedRounds, "Broken firearm did not load.");
        }

        private static void StateLoadOverCapacityRejected()
        {
            FirearmState original = LoadedState(1, LeadBall(), FirearmCondition.Normal);
            AssertTransitionError(
                FirearmStateTransitionError.CapacityExceeded,
                () => FirearmStateMachine.Load(original, StateRules(1, LeadBall()), LeadBall(), 1),
                "Over-capacity load must fail.");
            Assertions.Equal(1, original.LoadedRounds, "Rejected load mutated the original state.");
        }

        private static void StateLoadIncompatibleRejected()
        {
            FirearmState original = FirearmState.CreateEmpty();
            AssertTransitionError(
                FirearmStateTransitionError.IncompatibleAmmunition,
                () => FirearmStateMachine.Load(original, StateRules(1, LeadBall()), PaperCartridge(), 1),
                "Incompatible ammunition must fail.");
            Assertions.True(original.IsEmpty, "Rejected incompatible load mutated the original state.");
        }

        private static void StateLoadMixedRejected()
        {
            FirearmState original = LoadedState(1, LeadBall(), FirearmCondition.Normal);
            AssertTransitionError(
                FirearmStateTransitionError.MixedAmmunition,
                () => FirearmStateMachine.Load(
                    original,
                    StateRules(2, LeadBall(), PaperCartridge()),
                    PaperCartridge(),
                    1),
                "Mixed loaded ammunition must fail.");
            Assertions.Equal(LeadBall(), original.LoadedAmmunition, "Rejected mixed load mutated ammunition.");
        }

        private static void StateLoadZeroRoundsRejected()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                FirearmStateMachine.Load(
                    FirearmState.CreateEmpty(),
                    StateRules(1, LeadBall()),
                    LeadBall(),
                    0),
                "Zero-round load must fail.");
        }

        private static void StateLoadNullStateRejected()
        {
            Assertions.Throws<ArgumentNullException>(() =>
                FirearmStateMachine.Load(null, StateRules(1, LeadBall()), LeadBall(), 1),
                "Null load state must fail.");
        }

        private static void StateLoadNullRulesRejected()
        {
            Assertions.Throws<ArgumentNullException>(() =>
                FirearmStateMachine.Load(FirearmState.CreateEmpty(), null, LeadBall(), 1),
                "Null load rules must fail.");
        }

        private static void StateLoadInvalidExistingStateRejected()
        {
            FirearmState invalidForRules = LoadedState(2, LeadBall(), FirearmCondition.Normal);
            Assertions.Throws<ArgumentException>(() =>
                FirearmStateMachine.Load(invalidForRules, StateRules(1, LeadBall()), LeadBall(), 1),
                "A state already exceeding supplied capacity must fail.");
        }

        private static void StateFireConsumesOne()
        {
            FirearmState original = LoadedState(2, LeadBall(), FirearmCondition.Normal);
            FirearmState fired = FirearmStateMachine.Fire(original);
            Assertions.Equal(2, original.LoadedRounds, "Fire transition mutated original state.");
            Assertions.Equal(1, fired.LoadedRounds, "Fire transition must consume exactly one round.");
            Assertions.Equal(LeadBall(), fired.LoadedAmmunition, "Remaining loaded ammunition was lost.");
        }

        private static void StateFireFinalRoundClearsAmmunition()
        {
            FirearmState fired = FirearmStateMachine.Fire(
                LoadedState(1, LeadBall(), FirearmCondition.Normal));
            Assertions.Equal(0, fired.LoadedRounds, "Final fire transition did not empty firearm.");
            Assertions.Equal<AmmunitionId>(null, fired.LoadedAmmunition, "Final round must clear ammunition identity.");
            Assertions.True(fired.IsEmpty, "Final fire transition must report empty.");
        }

        private static void StateFireBroken()
        {
            FirearmState fired = FirearmStateMachine.Fire(
                LoadedState(1, LeadBall(), FirearmCondition.Broken));
            Assertions.Equal(FirearmCondition.Broken, fired.Condition, "Firing changed broken condition.");
            Assertions.True(fired.IsEmpty, "Broken firearm fire must consume one round.");
        }

        private static void StateFireEmptyRejected()
        {
            AssertTransitionError(
                FirearmStateTransitionError.Empty,
                () => FirearmStateMachine.Fire(FirearmState.CreateEmpty()),
                "Empty firearm fire must fail.");
        }

        private static void StateFireWreckedRejected()
        {
            FirearmState wrecked = LoadedState(0, null, FirearmCondition.Wrecked);
            AssertTransitionError(
                FirearmStateTransitionError.Wrecked,
                () => FirearmStateMachine.Fire(wrecked),
                "Wrecked firearm fire must fail.");
        }

        private static void StateMisfireNormalToBroken()
        {
            FirearmState original = LoadedState(1, LeadBall(), FirearmCondition.Normal);
            FirearmState damaged = FirearmStateMachine.ApplyMisfireDamage(original);
            Assertions.Equal(FirearmCondition.Normal, original.Condition, "Misfire damage mutated original state.");
            Assertions.Equal(FirearmCondition.Broken, damaged.Condition, "Normal firearm did not become broken.");
            Assertions.Equal(1, damaged.LoadedRounds, "Normal-to-broken transition must preserve payload.");
            Assertions.Equal(LeadBall(), damaged.LoadedAmmunition, "Normal-to-broken transition lost ammunition.");
        }

        private static void StateMisfireBrokenToWrecked()
        {
            FirearmState damaged = FirearmStateMachine.ApplyMisfireDamage(
                LoadedState(1, LeadBall(), FirearmCondition.Broken));
            Assertions.Equal(FirearmCondition.Wrecked, damaged.Condition, "Broken firearm did not become wrecked.");
            Assertions.True(damaged.IsEmpty, "Wrecked firearm must be empty.");
            Assertions.Equal<AmmunitionId>(null, damaged.LoadedAmmunition, "Wrecked firearm retained ammunition.");
        }

        private static void StateMisfireWreckedRejected()
        {
            AssertTransitionError(
                FirearmStateTransitionError.Wrecked,
                () => FirearmStateMachine.ApplyMisfireDamage(
                    LoadedState(0, null, FirearmCondition.Wrecked)),
                "Repeated misfire damage on a wrecked firearm must fail.");
        }

        private static void StateRepairBrokenToNormal()
        {
            FirearmState original = LoadedState(1, LeadBall(), FirearmCondition.Broken);
            FirearmState repaired = FirearmStateMachine.Repair(original);
            Assertions.Equal(FirearmCondition.Broken, original.Condition, "Repair mutated original state.");
            Assertions.Equal(FirearmCondition.Normal, repaired.Condition, "Broken firearm did not become normal.");
            Assertions.Equal(1, repaired.LoadedRounds, "Unified repair must preserve surviving loaded rounds.");
            Assertions.Equal(LeadBall(), repaired.LoadedAmmunition,
                "Unified repair must preserve loaded-ammunition identity.");
        }

        private static void StateRepairNormalRejected()
        {
            AssertTransitionError(
                FirearmStateTransitionError.NotBroken,
                () => FirearmStateMachine.Repair(FirearmState.CreateEmpty()),
                "Repairing a normal firearm must fail.");
        }

        private static void StateRepairWreckedToNormal()
        {
            FirearmState original = LoadedState(0, null, FirearmCondition.Wrecked);
            FirearmState repaired = FirearmStateMachine.Repair(original);
            Assertions.Equal(FirearmCondition.Wrecked, original.Condition, "Repair mutated original state.");
            Assertions.Equal(FirearmCondition.Normal, repaired.Condition, "Wrecked firearm did not repair straight to Normal.");
            Assertions.True(repaired.IsEmpty, "A repaired Wrecked firearm must stay empty.");
            Assertions.Equal<AmmunitionId>(null, repaired.LoadedAmmunition,
                "Repair must not manufacture ammunition in a Wrecked firearm.");
        }

        private static void StateWreckNormalClearsLoad()
        {
            FirearmState original = LoadedState(2, LeadBall(), FirearmCondition.Normal);
            FirearmState wrecked = FirearmStateMachine.Wreck(original);
            Assertions.Equal(2, original.LoadedRounds, "Wreck transition mutated original state.");
            Assertions.Equal(FirearmCondition.Wrecked, wrecked.Condition, "Wreck transition condition mismatch.");
            Assertions.True(wrecked.IsEmpty, "Wreck transition must clear loaded rounds.");
        }

        private static void StateWreckIsIdempotent()
        {
            FirearmState original = LoadedState(0, null, FirearmCondition.Wrecked);
            FirearmState result = FirearmStateMachine.Wreck(original);
            Assertions.True(ReferenceEquals(original, result), "Wrecking an already wrecked state should be idempotent.");
        }

        private static void StateCodecEmptyRoundTrip()
        {
            FirearmState state = FirearmState.CreateEmpty();
            FirearmStateData data = FirearmStateCodec.ToData(state);
            FirearmState restored = FirearmStateCodec.FromData(data, StateRules(1, LeadBall()));
            Assertions.Equal(state, restored, "Empty firearm-state round trip mismatch.");
        }

        private static void StateCodecLoadedBrokenRoundTrip()
        {
            FirearmState state = LoadedState(2, LeadBall(), FirearmCondition.Broken);
            FirearmStateData data = FirearmStateCodec.ToData(state);
            FirearmState restored = FirearmStateCodec.FromData(data, StateRules(2, LeadBall()));
            Assertions.Equal(state, restored, "Loaded broken firearm-state round trip mismatch.");
        }

        private static void StateCodecCanonicalDto()
        {
            FirearmStateData data = FirearmStateCodec.ToData(
                LoadedState(1, LeadBall(), FirearmCondition.Broken));
            Assertions.Equal(1, data.SchemaVersion, "DTO schema mismatch.");
            Assertions.Equal(1, data.LoadedRounds, "DTO round count mismatch.");
            Assertions.Equal(LeadBall().Value, data.LoadedAmmunitionId, "DTO ammunition mismatch.");
            Assertions.Equal("broken", data.Condition, "DTO condition token mismatch.");
            Assertions.Equal(
                "{\"schemaVersion\":1,\"loadedRounds\":1,\"loadedAmmunitionId\":\"kmg.ammunition.lead-ball\",\"condition\":\"broken\"}",
                data.ToString(),
                "DTO canonical formatting changed.");
        }

        private static void StateCodecWrongSchemaRejected()
        {
            FirearmStateData data = EmptyStateData();
            data.SchemaVersion = 2;
            Assertions.Throws<NotSupportedException>(() =>
                FirearmStateCodec.FromData(data, StateRules(1, LeadBall())),
                "Unsupported DTO schemas must fail.");
        }

        private static void StateCodecUnknownConditionRejected()
        {
            FirearmStateData data = EmptyStateData();
            data.Condition = "jammed";
            Assertions.Throws<ArgumentException>(() =>
                FirearmStateCodec.FromData(data, StateRules(1, LeadBall())),
                "Unknown DTO condition tokens must fail.");
        }

        private static void StateCodecCaseSensitiveCondition()
        {
            FirearmStateData data = EmptyStateData();
            data.Condition = "Normal";
            Assertions.Throws<ArgumentException>(() =>
                FirearmStateCodec.FromData(data, StateRules(1, LeadBall())),
                "DTO condition tokens must be case-sensitive.");
        }

        private static void StateCodecOverCapacityRejected()
        {
            FirearmStateData data = LoadedStateData(2, LeadBall().Value, "normal");
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                FirearmStateCodec.FromData(data, StateRules(1, LeadBall())),
                "DTO rounds above capacity must fail.");
        }

        private static void StateCodecIncompatibleAmmunitionRejected()
        {
            FirearmStateData data = LoadedStateData(1, PaperCartridge().Value, "normal");
            Assertions.Throws<ArgumentException>(() =>
                FirearmStateCodec.FromData(data, StateRules(1, LeadBall())),
                "Incompatible DTO ammunition must fail.");
        }

        private static void StateCodecLoadedMissingAmmunitionRejected()
        {
            FirearmStateData data = LoadedStateData(1, null, "normal");
            Assertions.Throws<ArgumentNullException>(() =>
                FirearmStateCodec.FromData(data, StateRules(1, LeadBall())),
                "Loaded DTO without ammunition must fail.");
        }

        private static void StateCodecEmptyWithAmmunitionRejected()
        {
            FirearmStateData data = LoadedStateData(0, LeadBall().Value, "normal");
            Assertions.Throws<ArgumentException>(() =>
                FirearmStateCodec.FromData(data, StateRules(1, LeadBall())),
                "Empty DTO retaining ammunition must fail.");
        }

        private static void StateCodecWreckedLoadedRejected()
        {
            FirearmStateData data = LoadedStateData(1, LeadBall().Value, "wrecked");
            Assertions.Throws<ArgumentException>(() =>
                FirearmStateCodec.FromData(data, StateRules(1, LeadBall())),
                "Loaded wrecked DTO must fail.");
        }

        private static void StateCodecNullDataRejected()
        {
            Assertions.Throws<ArgumentNullException>(() =>
                FirearmStateCodec.FromData(null, StateRules(1, LeadBall())),
                "Null state DTO must fail.");
        }

        private static void StateCodecNullRulesRejected()
        {
            Assertions.Throws<ArgumentNullException>(() =>
                FirearmStateCodec.FromData(EmptyStateData(), null),
                "Null DTO rules must fail.");
        }

        private static void TokenDefinitionValid()
        {
            var definition = new FirearmStateTokenDefinition("kmg.state.valid", TokenLoadedNormal());
            Assertions.Equal("kmg.state.valid", definition.TokenId, "Token ID mismatch.");
            Assertions.Equal(TokenLoadedNormal(), definition.State, "Token state mismatch.");
        }

        private static void TokenDefinitionValueEquality()
        {
            var first = new FirearmStateTokenDefinition("kmg.state.valid", TokenLoadedNormal());
            var second = new FirearmStateTokenDefinition("kmg.state.valid", TokenLoadedNormal());
            Assertions.Equal(first, second, "Equal token definitions must compare by value.");
            Assertions.Equal(first.GetHashCode(), second.GetHashCode(), "Equal token definitions need equal hashes.");
        }

        private static void TokenDefinitionNullStateRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmStateTokenDefinition("kmg.state.valid", null),
                "A token definition needs a state.");
        }

        private static void TokenDefinitionEmptyIdRejected()
        {
            Assertions.Throws<ArgumentException>(
                () => new FirearmStateTokenDefinition("", TokenLoadedNormal()),
                "An empty token ID must be rejected.");
        }

        private static void TokenDefinitionUppercaseIdRejected()
        {
            Assertions.Throws<ArgumentException>(
                () => new FirearmStateTokenDefinition("KMG.state.invalid", TokenLoadedNormal()),
                "Uppercase token IDs must be rejected.");
        }

        private static void TokenCatalogContainsFourDefinitions()
        {
            Assertions.Equal(10, TokenCatalog().Definitions.Count,
                "The capacity-one catalog must include four legacy, two paper and four Gun Chemist cartridge states.");
        }

        private static void TokenCatalogDefinitionsAreSorted()
        {
            string[] actual = TokenCatalog().Definitions.Select(value => value.TokenId).ToArray();
            string[] sorted = actual.OrderBy(value => value, StringComparer.Ordinal).ToArray();
            Assertions.Equal(string.Join("|", sorted), string.Join("|", actual), "Token definitions must be deterministic.");
        }

        private static void TokenCatalogDefinitionsAreDefensiveCopy()
        {
            FirearmStateTokenCatalog catalog = TokenCatalog();
            var copy = catalog.Definitions as FirearmStateTokenDefinition[];
            Assertions.True(copy != null, "The test expects an array-backed defensive copy.");
            copy[0] = null;
            Assertions.True(catalog.Definitions[0] != null, "Mutating a returned definitions array changed the catalog.");
        }

        private static void TokenCatalogAbsenceMeansEmptyNormal()
        {
            FirearmStateTokenCatalog catalog = TokenCatalog();
            Assertions.Equal(FirearmState.CreateEmpty(), catalog.Decode(Array.Empty<string>()), "Token absence must be empty/normal.");
            Assertions.Equal(null, catalog.Encode(FirearmState.CreateEmpty()), "Empty/normal must encode as token absence.");
        }

        private static void TokenCatalogLoadedNormalRoundTrip()
        {
            AssertTokenRoundTrip(TokenLoadedNormal(), FirearmStateTokenCatalog.LoadedNormalTokenId);
        }

        private static void TokenCatalogBrokenEmptyRoundTrip()
        {
            AssertTokenRoundTrip(TokenBrokenEmpty(), FirearmStateTokenCatalog.BrokenEmptyTokenId);
        }

        private static void TokenCatalogBrokenLoadedRoundTrip()
        {
            AssertTokenRoundTrip(TokenBrokenLoaded(), FirearmStateTokenCatalog.BrokenLoadedTokenId);
        }

        private static void TokenCatalogWreckedRoundTrip()
        {
            AssertTokenRoundTrip(TokenWrecked(), FirearmStateTokenCatalog.WreckedTokenId);
        }

        private static void AssertTokenRoundTrip(FirearmState state, string tokenId)
        {
            FirearmStateTokenCatalog catalog = TokenCatalog();
            Assertions.Equal(tokenId, catalog.Encode(state), "Encoded token mismatch.");
            Assertions.Equal(state, catalog.Decode(new[] { tokenId }), "Decoded state mismatch.");
        }

        private static void TokenCatalogUnknownRejected()
        {
            Assertions.Throws<NotSupportedException>(
                () => TokenCatalog().Decode(new[] { "kmg.state.v99.future" }),
                "Future tokens must fail closed.");
        }

        private static void TokenCatalogDuplicatePayloadRejected()
        {
            Assertions.Throws<InvalidDataException>(
                () => TokenCatalog().Decode(new[]
                {
                    FirearmStateTokenCatalog.LoadedNormalTokenId,
                    FirearmStateTokenCatalog.BrokenEmptyTokenId
                }),
                "More than one state token must be rejected.");
        }

        private static void TokenCatalogNullPayloadRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => TokenCatalog().Decode(null),
                "A null token collection must be rejected.");
        }

        private static void TokenCatalogNullEntryRejected()
        {
            Assertions.Throws<InvalidDataException>(
                () => TokenCatalog().Decode(new string[] { null }),
                "A null token entry must be rejected.");
        }

        private static void TokenCatalogEncodeNullRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => TokenCatalog().Encode(null),
                "A null state must be rejected.");
        }

        private static void TokenCatalogUnsupportedStateRejected()
        {
            FirearmState unsupported = new FirearmState(
                FirearmState.CurrentSchemaVersion,
                1,
                new AmmunitionId("kmg.ammunition.other"),
                FirearmCondition.Normal);
            Assertions.Throws<NotSupportedException>(
                () => TokenCatalog().Encode(unsupported),
                "An unsupported ammunition state must fail closed.");
        }

        private static void TokenCatalogDuplicateIdRejected()
        {
            Assertions.Throws<ArgumentException>(
                () => new FirearmStateTokenCatalog(new[]
                {
                    new FirearmStateTokenDefinition("kmg.state.same", TokenLoadedNormal()),
                    new FirearmStateTokenDefinition("kmg.state.same", TokenBrokenEmpty())
                }),
                "Duplicate token IDs must be rejected.");
        }

        private static void TokenCatalogDuplicateStateRejected()
        {
            Assertions.Throws<ArgumentException>(
                () => new FirearmStateTokenCatalog(new[]
                {
                    new FirearmStateTokenDefinition("kmg.state.one", TokenLoadedNormal()),
                    new FirearmStateTokenDefinition("kmg.state.two", TokenLoadedNormal())
                }),
                "Duplicate encoded states must be rejected.");
        }

        private static void TokenCatalogDefaultDefinitionRejected()
        {
            Assertions.Throws<ArgumentException>(
                () => new FirearmStateTokenCatalog(new[]
                {
                    new FirearmStateTokenDefinition("kmg.state.default", FirearmState.CreateEmpty())
                }),
                "The default state must remain token absence.");
        }

        private static void TokenCatalogRequireUnknownRejected()
        {
            Assertions.Throws<KeyNotFoundException>(
                () => TokenCatalog().RequireDefinition("kmg.state.missing"),
                "Unknown catalog definitions must be rejected.");
        }

        private static void TokenCatalogContainsKnownOnly()
        {
            FirearmStateTokenCatalog catalog = TokenCatalog();
            Assertions.True(catalog.ContainsToken(FirearmStateTokenCatalog.WreckedTokenId), "Known token missing.");
            Assertions.False(catalog.ContainsToken("kmg.state.future"), "Unknown token accepted.");
            Assertions.False(catalog.ContainsToken(null), "Null token accepted.");
        }

        private static void RepositoryReferenceComparerSame()
        {
            object item = new object();
            var comparer = (IEqualityComparer<object>)ReferenceIdentityComparer.Instance;
            Assertions.True(comparer.Equals(item, item), "The same reference must compare equal.");
            Assertions.Equal(
                comparer.GetHashCode(item),
                comparer.GetHashCode(item),
                "Reference hash must be stable for one live object.");
        }

        private static void RepositoryReferenceComparerDistinctValueEqual()
        {
            object first = new ValueEqualItem(7);
            object second = new ValueEqualItem(7);
            var comparer = (IEqualityComparer<object>)ReferenceIdentityComparer.Instance;
            Assertions.True(first.Equals(second), "Test values must be value-equal.");
            Assertions.False(
                comparer.Equals(first, second),
                "Distinct value-equal references must remain distinct.");
        }

        private static void RepositoryUnseenCreatesEmpty()
        {
            var repository = new WeakFirearmStateRepository();
            FirearmStateRepositorySnapshot snapshot = repository.GetOrCreate(new object());
            Assertions.Equal(FirearmState.CreateEmpty(), snapshot.State, "Unseen item must begin empty/normal.");
            Assertions.Equal(0, snapshot.Revision, "New entry revision must be zero.");
            Assertions.Equal(1L, repository.CreatedEntryCount, "One entry should be created.");
        }

        private static void RepositorySameReferenceStableEntry()
        {
            var repository = new WeakFirearmStateRepository();
            object item = new object();
            FirearmStateRepositorySnapshot first = repository.GetOrCreate(item);
            FirearmStateRepositorySnapshot second = repository.GetOrCreate(item);
            Assertions.Equal(first.EntryId, second.EntryId, "Same item reference must retain entry ID.");
            Assertions.Equal(1L, repository.CreatedEntryCount, "Same reference must not create twice.");
        }

        private static void RepositoryDistinctEqualSeparateEntries()
        {
            var repository = new WeakFirearmStateRepository();
            object first = new ValueEqualItem(9);
            object second = new ValueEqualItem(9);
            FirearmStateRepositorySnapshot firstSnapshot = repository.GetOrCreate(first);
            FirearmStateRepositorySnapshot secondSnapshot = repository.GetOrCreate(second);
            Assertions.True(
                firstSnapshot.EntryId != secondSnapshot.EntryId,
                "Distinct value-equal items must receive separate entries.");
            Assertions.Equal(2L, repository.CreatedEntryCount, "Two exact references should create two entries.");
        }

        private static void RepositorySetIsIsolated()
        {
            var repository = new WeakFirearmStateRepository();
            object first = new object();
            object second = new object();
            repository.GetOrCreate(second);
            FirearmState loaded = LoadedState(1, LeadBall(), FirearmCondition.Normal);
            repository.Set(first, loaded);
            Assertions.Equal(loaded, repository.GetOrCreate(first).State, "First item state mismatch.");
            Assertions.Equal(FirearmState.CreateEmpty(), repository.GetOrCreate(second).State, "Second item leaked state.");
        }

        private static void RepositorySetIncrementsRevision()
        {
            var repository = new WeakFirearmStateRepository();
            object item = new object();
            repository.GetOrCreate(item);
            FirearmStateRepositorySnapshot updated = repository.Set(
                item,
                LoadedState(1, LeadBall(), FirearmCondition.Normal));
            Assertions.Equal(1, updated.Revision, "Changed set must increment revision.");
            Assertions.Equal(1L, repository.MutationCount, "Changed set must increment mutation count.");
        }

        private static void RepositoryNoOpSetDoesNotIncrementRevision()
        {
            var repository = new WeakFirearmStateRepository();
            object item = new object();
            FirearmStateRepositorySnapshot updated = repository.Set(item, FirearmState.CreateEmpty());
            Assertions.Equal(0, updated.Revision, "Equal set must remain revision zero.");
            Assertions.Equal(0L, repository.MutationCount, "Equal set must not count as mutation.");
        }

        private static void RepositoryTransitionIncrementsRevision()
        {
            var repository = new WeakFirearmStateRepository();
            object item = new object();
            FirearmStateRules rules = StateRules(1, LeadBall());
            FirearmStateRepositorySnapshot updated = repository.Transition(
                item,
                state => FirearmStateMachine.Load(state, rules, LeadBall(), 1));
            Assertions.Equal(1, updated.Revision, "Changed transition must increment revision.");
            Assertions.Equal(1, updated.State.LoadedRounds, "Transition must store returned state.");
        }

        private static void RepositoryRejectedTransitionPreservesState()
        {
            var repository = new WeakFirearmStateRepository();
            object item = new object();
            FirearmStateRepositorySnapshot before = repository.GetOrCreate(item);
            Assertions.Throws<FirearmStateTransitionException>(
                () => repository.Transition(item, FirearmStateMachine.Fire),
                "Rejected transition must escape unchanged.");
            FirearmStateRepositorySnapshot after = repository.GetOrCreate(item);
            Assertions.Equal(before.State, after.State, "Rejected transition changed state.");
            Assertions.Equal(before.Revision, after.Revision, "Rejected transition changed revision.");
            Assertions.Equal(0L, repository.MutationCount, "Rejected transition counted as mutation.");
        }

        private static void RepositoryNullTransitionResultPreservesState()
        {
            var repository = new WeakFirearmStateRepository();
            object item = new object();
            FirearmStateRepositorySnapshot before = repository.GetOrCreate(item);
            Assertions.Throws<InvalidOperationException>(
                () => repository.Transition(item, state => null),
                "Null transition result must fail.");
            FirearmStateRepositorySnapshot after = repository.GetOrCreate(item);
            Assertions.Equal(before.State, after.State, "Null transition result changed state.");
            Assertions.Equal(before.Revision, after.Revision, "Null transition result changed revision.");
        }

        private static void RepositoryTryGetMissingDoesNotCreate()
        {
            var repository = new WeakFirearmStateRepository();
            FirearmStateRepositorySnapshot snapshot;
            Assertions.False(repository.TryGet(new object(), out snapshot), "Missing item unexpectedly resolved.");
            Assertions.Equal(null, snapshot, "Missing snapshot must be null.");
            Assertions.Equal(0L, repository.CreatedEntryCount, "TryGet must not create.");
        }

        private static void RepositorySnapshotRemainsImmutable()
        {
            var repository = new WeakFirearmStateRepository();
            object item = new object();
            FirearmStateRepositorySnapshot before = repository.GetOrCreate(item);
            repository.Set(item, LoadedState(1, LeadBall(), FirearmCondition.Normal));
            Assertions.True(before.State.IsEmpty, "Earlier snapshot must remain empty.");
            Assertions.Equal(0, before.Revision, "Earlier snapshot revision must remain unchanged.");
        }

        private static void RepositoryRemoveExisting()
        {
            var repository = new WeakFirearmStateRepository();
            object item = new object();
            repository.GetOrCreate(item);
            Assertions.True(repository.Remove(item), "Existing entry should be removed.");
            FirearmStateRepositorySnapshot snapshot;
            Assertions.False(repository.TryGet(item, out snapshot), "Removed entry should not resolve.");
            Assertions.Equal(1L, repository.RemovalCount, "Removal counter mismatch.");
        }

        private static void RepositoryRemoveMissing()
        {
            var repository = new WeakFirearmStateRepository();
            Assertions.False(repository.Remove(new object()), "Missing entry should not report removal.");
            Assertions.Equal(0L, repository.RemovalCount, "Missing removal must not increment counter.");
        }

        private static void RepositoryRemoveAndReaddCreatesNewEntry()
        {
            var repository = new WeakFirearmStateRepository();
            object item = new object();
            FirearmStateRepositorySnapshot first = repository.Set(
                item,
                LoadedState(1, LeadBall(), FirearmCondition.Normal));
            repository.Remove(item);
            FirearmStateRepositorySnapshot second = repository.GetOrCreate(item);
            Assertions.True(first.EntryId != second.EntryId, "Re-added item must receive a new entry ID.");
            Assertions.Equal(FirearmState.CreateEmpty(), second.State, "Re-added item must return to canonical empty state.");
        }

        private static void RepositoryNullKeyRejected()
        {
            var repository = new WeakFirearmStateRepository();
            Assertions.Throws<ArgumentNullException>(
                () => repository.GetOrCreate(null),
                "Null repository key must fail.");
        }

        private static void RepositoryValueKeyRejected()
        {
            var repository = new WeakFirearmStateRepository();
            Assertions.Throws<ArgumentException>(
                () => repository.GetOrCreate(17),
                "Boxed value repository key must fail.");
        }

        private static void RepositoryNullStateRejected()
        {
            var repository = new WeakFirearmStateRepository();
            Assertions.Throws<ArgumentNullException>(
                () => repository.Set(new object(), null),
                "Null repository state must fail.");
        }

        private static void RepositoryNullTransitionRejected()
        {
            var repository = new WeakFirearmStateRepository();
            Assertions.Throws<ArgumentNullException>(
                () => repository.Transition(new object(), null),
                "Null repository transition must fail.");
        }

        private static void RepositoryCountersAreDeterministic()
        {
            var repository = new WeakFirearmStateRepository();
            object first = new object();
            object second = new object();
            repository.GetOrCreate(first);
            repository.GetOrCreate(second);
            repository.Set(first, LoadedState(1, LeadBall(), FirearmCondition.Normal));
            repository.Set(first, LoadedState(1, LeadBall(), FirearmCondition.Normal));
            repository.Remove(second);
            Assertions.Equal(2L, repository.CreatedEntryCount, "Created-entry count mismatch.");
            Assertions.Equal(1L, repository.MutationCount, "Mutation count mismatch.");
            Assertions.Equal(1L, repository.RemovalCount, "Removal count mismatch.");
        }

        private static void ItemStateExactFirearmInitializesEmpty()
        {
            WeakFirearmStateRepository repository;
            FakeFirearmRuntimeItemResolver resolver;
            FirearmItemStateService service = CreateItemStateService(out repository, out resolver);
            object item = new object();
            resolver.Register(item, item, "musket-a");
            FirearmItemStateSnapshot snapshot = service.GetOrCreate(item);
            Assertions.True(snapshot.Repository.State.IsEmpty, "Exact firearm must initialize empty.");
            Assertions.Equal(1L, repository.CreatedEntryCount, "Exact firearm should create one entry.");
        }

        private static void ItemStateNativeWeaponRejectedWithoutEntry()
        {
            AssertRejectedCandidateDoesNotCreate("native Heavy Crossbow");
        }

        private static void ItemStateAmbiguousWeaponRejectedWithoutEntry()
        {
            AssertRejectedCandidateDoesNotCreate("ambiguous firearm marker count=2");
        }

        private static void ItemStateBlueprintRejectedWithoutEntry()
        {
            AssertRejectedCandidateDoesNotCreate("blueprint is not a runtime item");
        }

        private static void ItemStateUsesCanonicalItemKey()
        {
            WeakFirearmStateRepository repository;
            FakeFirearmRuntimeItemResolver resolver;
            FirearmItemStateService service = CreateItemStateService(out repository, out resolver);
            object wrapper = new object();
            object direct = new object();
            object canonicalItem = new object();
            resolver.Register(wrapper, canonicalItem, "musket-a");
            resolver.Register(direct, canonicalItem, "musket-a");
            FirearmItemStateSnapshot first = service.GetOrCreate(wrapper);
            FirearmItemStateSnapshot second = service.GetOrCreate(direct);
            Assertions.Equal(first.Repository.EntryId, second.Repository.EntryId, "Resolver canonical key was ignored.");
            Assertions.Equal(1L, repository.CreatedEntryCount, "Canonical item should create one entry.");
        }

        private static void ItemStateTwoFirearmsRemainIndependent()
        {
            WeakFirearmStateRepository repository;
            FakeFirearmRuntimeItemResolver resolver;
            FirearmItemStateService service = CreateItemStateService(out repository, out resolver);
            object first = new object();
            object second = new object();
            resolver.Register(first, first, "musket-a");
            resolver.Register(second, second, "musket-b");
            service.Set(first, LoadedState(1, LeadBall(), FirearmCondition.Normal));
            service.Set(second, FirearmStateMachine.ApplyMisfireDamage(FirearmState.CreateEmpty()));
            FirearmItemStateSnapshot firstState = service.GetOrCreate(first);
            FirearmItemStateSnapshot secondState = service.GetOrCreate(second);
            Assertions.True(firstState.Repository.EntryId != secondState.Repository.EntryId, "Distinct firearms shared an entry.");
            Assertions.Equal(1, firstState.Repository.State.LoadedRounds, "First firearm lost load.");
            Assertions.Equal(FirearmCondition.Broken, secondState.Repository.State.Condition, "Second firearm lost damage.");
        }

        private static void ItemStateSetPreservesMetadata()
        {
            WeakFirearmStateRepository repository;
            FakeFirearmRuntimeItemResolver resolver;
            FirearmItemStateService service = CreateItemStateService(out repository, out resolver);
            object item = new object();
            resolver.Register(item, item, "named-musket");
            FirearmItemStateSnapshot snapshot = service.Set(
                item,
                LoadedState(1, LeadBall(), FirearmCondition.Normal));
            Assertions.Equal("named-musket", snapshot.ItemDisplayName, "Display name metadata mismatch.");
            Assertions.Equal("item-blueprint-named-musket", snapshot.ItemBlueprintId, "Blueprint metadata mismatch.");
            Assertions.Equal(EarlyMusket(), snapshot.Definition, "Definition metadata mismatch.");
        }

        private static void ItemStateTransitionUsesRepository()
        {
            WeakFirearmStateRepository repository;
            FakeFirearmRuntimeItemResolver resolver;
            FirearmItemStateService service = CreateItemStateService(out repository, out resolver);
            object item = new object();
            resolver.Register(item, item, "musket-a");
            FirearmItemStateSnapshot snapshot = service.Transition(
                item,
                FirearmStateMachine.ApplyMisfireDamage);
            Assertions.Equal(FirearmCondition.Broken, snapshot.Repository.State.Condition, "Transition result mismatch.");
            Assertions.Equal(1L, repository.MutationCount, "Service transition did not use repository mutation.");
        }

        private static void ItemStateGetExistingMissingDoesNotCreate()
        {
            WeakFirearmStateRepository repository;
            FakeFirearmRuntimeItemResolver resolver;
            FirearmItemStateService service = CreateItemStateService(out repository, out resolver);
            object item = new object();
            resolver.Register(item, item, "musket-a");
            FirearmItemStateSnapshot snapshot;
            string reason;
            Assertions.False(service.TryGetExisting(item, out snapshot, out reason), "Missing existing state unexpectedly resolved.");
            Assertions.Equal(null, snapshot, "Missing existing snapshot must be null.");
            Assertions.True(reason.Contains("no existing firearm-state entry"), "Missing-state reason mismatch.");
            Assertions.Equal(0L, repository.CreatedEntryCount, "TryGetExisting must not create.");
        }

        private static void ItemStateForgetRemovesEntry()
        {
            WeakFirearmStateRepository repository;
            FakeFirearmRuntimeItemResolver resolver;
            FirearmItemStateService service = CreateItemStateService(out repository, out resolver);
            object item = new object();
            resolver.Register(item, item, "musket-a");
            long firstId = service.GetOrCreate(item).Repository.EntryId;
            Assertions.True(service.Forget(item), "Existing firearm entry was not forgotten.");
            long secondId = service.GetOrCreate(item).Repository.EntryId;
            Assertions.True(firstId != secondId, "Forgotten firearm reused its old entry ID.");
        }

        private static void ItemStateFormattingIsDeterministic()
        {
            WeakFirearmStateRepository repository;
            FakeFirearmRuntimeItemResolver resolver;
            FirearmItemStateService service = CreateItemStateService(out repository, out resolver);
            object item = new object();
            resolver.Register(item, item, "musket-a");
            FirearmItemStateSnapshot snapshot = service.GetOrCreate(item);
            string first = snapshot.ToString();
            string second = snapshot.ToString();
            Assertions.Equal(first, second, "Item-state formatting must be deterministic.");
            Assertions.True(first.Contains("kmg-item-000001"), "Repository identity missing from diagnostic format.");
            Assertions.True(first.Contains("rounds=0"), "State missing from diagnostic format.");
        }

        private static void AssertRejectedCandidateDoesNotCreate(string reason)
        {
            WeakFirearmStateRepository repository;
            FakeFirearmRuntimeItemResolver resolver;
            FirearmItemStateService service = CreateItemStateService(out repository, out resolver);
            object candidate = new object();
            resolver.Reject(candidate, reason);
            FirearmItemStateSnapshot snapshot;
            string actualReason;
            Assertions.False(service.TryGetOrCreate(candidate, out snapshot, out actualReason), "Rejected candidate unexpectedly resolved.");
            Assertions.Equal(null, snapshot, "Rejected candidate snapshot must be null.");
            Assertions.Equal(reason, actualReason, "Rejection reason mismatch.");
            Assertions.Equal(0L, repository.CreatedEntryCount, "Rejected candidate created repository state.");
        }

        private static FirearmItemStateService CreateItemStateService(
            out WeakFirearmStateRepository repository,
            out FakeFirearmRuntimeItemResolver resolver)
        {
            repository = new WeakFirearmStateRepository();
            resolver = new FakeFirearmRuntimeItemResolver();
            return new FirearmItemStateService(resolver, repository);
        }

        private static FirearmStateData EmptyStateData()
        {
            return LoadedStateData(0, null, "normal");
        }

        private static FirearmStateData LoadedStateData(
            int rounds,
            string ammunitionId,
            string condition)
        {
            return new FirearmStateData
            {
                SchemaVersion = FirearmState.CurrentSchemaVersion,
                LoadedRounds = rounds,
                LoadedAmmunitionId = ammunitionId,
                Condition = condition
            };
        }

        private static TokenBackedFirearmStateRepository CreateTokenRepository(
            FakeFirearmStateTokenStore store)
        {
            return new TokenBackedFirearmStateRepository(store, TokenCatalog());
        }

        private static void TokenRepositoryUnseenIsEmpty()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            Assertions.Equal(FirearmState.CreateEmpty(), repository.GetOrCreate(new object()).State, "Unseen item was not empty.");
        }

        private static void TokenRepositorySetLoadedWritesToken()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            object item = new object();
            repository.Set(item, TokenLoadedNormal());
            Assertions.Equal(FirearmStateTokenCatalog.LoadedNormalTokenId, store.Single(item), "Loaded token mismatch.");
            Assertions.Equal(TokenLoadedNormal(), repository.GetOrCreate(item).State, "Loaded state did not read back.");
        }

        private static void TokenRepositorySetBrokenWritesToken()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            object item = new object();
            repository.Set(item, TokenBrokenEmpty());
            Assertions.Equal(FirearmStateTokenCatalog.BrokenEmptyTokenId, store.Single(item), "Broken token mismatch.");
        }

        private static void TokenRepositoryResetClearsToken()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            object item = new object();
            repository.Set(item, TokenLoadedNormal());
            repository.Set(item, FirearmState.CreateEmpty());
            Assertions.Equal(0, store.ReadTokenIds(item).Count, "Reset left a token on the item.");
        }

        private static void TokenRepositoryTwoItemsRemainIndependent()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            object first = new object();
            object second = new object();
            repository.Set(first, TokenLoadedNormal());
            repository.Set(second, TokenBrokenEmpty());
            Assertions.Equal(TokenLoadedNormal(), repository.GetOrCreate(first).State, "First item state migrated.");
            Assertions.Equal(TokenBrokenEmpty(), repository.GetOrCreate(second).State, "Second item state migrated.");
        }

        private static void TokenRepositoryValueEqualItemsRemainIndependent()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            object first = new ValueEqualItem(42);
            object second = new ValueEqualItem(42);
            repository.Set(first, TokenLoadedNormal());
            repository.Set(second, TokenBrokenEmpty());
            Assertions.Equal(TokenLoadedNormal(), repository.GetOrCreate(first).State, "Reference identity was not preserved.");
            Assertions.Equal(TokenBrokenEmpty(), repository.GetOrCreate(second).State, "Value-equal item shared state.");
        }

        private static void TokenRepositoryRevisionIncrements()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            object item = new object();
            FirearmStateRepositorySnapshot first = repository.GetOrCreate(item);
            FirearmStateRepositorySnapshot second = repository.Set(item, TokenLoadedNormal());
            Assertions.Equal(first.Revision + 1, second.Revision, "Revision did not increment.");
        }

        private static void TokenRepositoryNoOpDoesNotWrite()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            object item = new object();
            repository.Set(item, FirearmState.CreateEmpty());
            Assertions.Equal(0, store.ReplaceCount, "A no-op state assignment wrote a token.");
            Assertions.Equal(0L, repository.MutationCount, "A no-op assignment incremented mutations.");
        }

        private static void TokenRepositoryTransitionCommits()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            object item = new object();
            FirearmStateRepositorySnapshot snapshot = repository.Transition(item, state => TokenBrokenEmpty());
            Assertions.Equal(TokenBrokenEmpty(), snapshot.State, "Transition did not commit.");
        }

        private static void TokenRepositoryRejectedTransitionPreserves()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            object item = new object();
            repository.Set(item, TokenLoadedNormal());
            Assertions.Throws<InvalidOperationException>(
                () => repository.Transition(item, state => { throw new InvalidOperationException("reject"); }),
                "Rejected transition should escape.");
            Assertions.Equal(TokenLoadedNormal(), repository.GetOrCreate(item).State, "Rejected transition changed the state.");
        }

        private static void TokenRepositoryNullTransitionPreserves()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            object item = new object();
            repository.Set(item, TokenLoadedNormal());
            Assertions.Throws<InvalidOperationException>(
                () => repository.Transition(item, state => null),
                "Null transition must be rejected.");
            Assertions.Equal(TokenLoadedNormal(), repository.GetOrCreate(item).State, "Null transition changed the state.");
        }

        private static void TokenRepositoryTryGetEmptyDoesNotCreate()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            FirearmStateRepositorySnapshot snapshot;
            Assertions.False(repository.TryGet(new object(), out snapshot), "Unseen tokenless item unexpectedly existed.");
            Assertions.Equal(0L, repository.CreatedEntryCount, "TryGet created metadata for a tokenless item.");
        }

        private static void TokenRepositoryTryGetPersistedTokenReconstructs()
        {
            var store = new FakeFirearmStateTokenStore();
            object item = new object();
            store.Seed(item, FirearmStateTokenCatalog.WreckedTokenId);
            var repository = CreateTokenRepository(store);
            FirearmStateRepositorySnapshot snapshot;
            Assertions.True(repository.TryGet(item, out snapshot), "Persisted token was not discovered.");
            Assertions.Equal(TokenWrecked(), snapshot.State, "Persisted token decoded incorrectly.");
        }

        private static void TokenRepositoryUnknownTokenFailsClosed()
        {
            var store = new FakeFirearmStateTokenStore();
            object item = new object();
            store.Seed(item, "kmg.state.v99.future");
            var repository = CreateTokenRepository(store);
            Assertions.Throws<NotSupportedException>(
                () => repository.GetOrCreate(item),
                "Unknown token should fail closed.");
        }

        private static void TokenRepositoryDuplicateTokensFailClosed()
        {
            var store = new FakeFirearmStateTokenStore();
            object item = new object();
            store.Seed(
                item,
                FirearmStateTokenCatalog.LoadedNormalTokenId,
                FirearmStateTokenCatalog.BrokenEmptyTokenId);
            var repository = CreateTokenRepository(store);
            Assertions.Throws<InvalidDataException>(
                () => repository.GetOrCreate(item),
                "Duplicate state tokens should fail closed.");
        }

        private static void TokenRepositoryReplaceFailurePreserves()
        {
            var store = new FakeFirearmStateTokenStore { ThrowOnReplace = true };
            var repository = CreateTokenRepository(store);
            object item = new object();
            Assertions.Throws<InvalidOperationException>(
                () => repository.Set(item, TokenLoadedNormal()),
                "Store failure should escape.");
            Assertions.Equal(0, store.ReadTokenIds(item).Count, "Failed replacement mutated the token set.");
        }

        private static void TokenRepositoryConcurrentChangeFailsClosed()
        {
            var store = new FakeFirearmStateTokenStore();
            object item = new object();
            var repository = CreateTokenRepository(store);
            store.BeforeReplace = candidate => store.Seed(candidate, FirearmStateTokenCatalog.BrokenEmptyTokenId);
            Assertions.Throws<InvalidOperationException>(
                () => repository.Set(item, TokenLoadedNormal()),
                "An unexpected concurrent token change must fail closed.");
            Assertions.Equal(FirearmStateTokenCatalog.BrokenEmptyTokenId, store.Single(item), "Concurrent state was overwritten.");
        }

        private static void TokenRepositoryCorruptWriteDetected()
        {
            var store = new FakeFirearmStateTokenStore { CorruptWrites = true };
            var repository = CreateTokenRepository(store);
            object item = new object();
            Assertions.Throws<NotSupportedException>(
                () => repository.Set(item, TokenLoadedNormal()),
                "A corrupt store write must fail verification.");
        }

        private static void TokenRepositoryUnsupportedStatePreserves()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            object item = new object();
            FirearmState unsupported = new FirearmState(
                FirearmState.CurrentSchemaVersion,
                1,
                new AmmunitionId("kmg.ammunition.other"),
                FirearmCondition.Normal);
            Assertions.Throws<NotSupportedException>(
                () => repository.Set(item, unsupported),
                "Unrepresentable state must be rejected.");
            Assertions.Equal(0, store.ReadTokenIds(item).Count, "Unsupported state mutated the token set.");
        }

        private static void TokenRepositoryRemoveClearsToken()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            object item = new object();
            repository.Set(item, TokenLoadedNormal());
            Assertions.True(repository.Remove(item), "Removing a stateful item should report a change.");
            Assertions.Equal(0, store.ReadTokenIds(item).Count, "Remove did not clear the item token.");
        }

        private static void TokenRepositoryRemoveMissingReturnsFalse()
        {
            var repository = CreateTokenRepository(new FakeFirearmStateTokenStore());
            Assertions.False(repository.Remove(new object()), "Removing an unseen tokenless item should return false.");
        }

        private static void TokenRepositoryRemoveMetadataReturnsTrue()
        {
            var repository = CreateTokenRepository(new FakeFirearmStateTokenStore());
            object item = new object();
            repository.GetOrCreate(item);
            Assertions.True(repository.Remove(item), "Removing existing metadata should report a change.");
        }

        private static void TokenRepositorySnapshotRemainsImmutable()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            object item = new object();
            FirearmStateRepositorySnapshot before = repository.GetOrCreate(item);
            repository.Set(item, TokenLoadedNormal());
            Assertions.Equal(FirearmState.CreateEmpty(), before.State, "Earlier snapshot mutated.");
        }

        private static void TokenRepositoryCounters()
        {
            var store = new FakeFirearmStateTokenStore();
            var repository = CreateTokenRepository(store);
            object item = new object();
            repository.GetOrCreate(item);
            repository.Set(item, TokenLoadedNormal());
            repository.Remove(item);
            Assertions.Equal(1L, repository.CreatedEntryCount, "Created counter mismatch.");
            Assertions.Equal(1L, repository.MutationCount, "Mutation counter mismatch.");
            Assertions.Equal(1L, repository.RemovalCount, "Removal counter mismatch.");
        }

        private static void TokenRepositoryNullKeyRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => CreateTokenRepository(new FakeFirearmStateTokenStore()).GetOrCreate(null),
                "Null item key must be rejected.");
        }

        private static void TokenRepositoryValueKeyRejected()
        {
            Assertions.Throws<ArgumentException>(
                () => CreateTokenRepository(new FakeFirearmStateTokenStore()).GetOrCreate(7),
                "Value-type item key must be rejected.");
        }

        private static void TokenRepositoryNullStateRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => CreateTokenRepository(new FakeFirearmStateTokenStore()).Set(new object(), null),
                "Null state must be rejected.");
        }

        private static void TokenRepositoryNullTransitionRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => CreateTokenRepository(new FakeFirearmStateTokenStore()).Transition(new object(), null),
                "Null transition must be rejected.");
        }

        private static FirearmStateRules DiagnosticStateRules()
        {
            return new FirearmStateRules(
                1,
                new[] { FirearmStateTokenCatalog.DiagnosticLeadBall });
        }

        private static VaultBackedFirearmStateRepository CreateVaultRepository(
            FakeFirearmStateVaultStore store)
        {
            return new VaultBackedFirearmStateRepository(
                store,
                DiagnosticStateRules());
        }

        private static MigratingFirearmStateRepository CreateMigrationRepository(
            out FakeFirearmStateVaultStore vaultStore,
            out FakeFirearmStateTokenStore tokenStore)
        {
            vaultStore = new FakeFirearmStateVaultStore();
            tokenStore = new FakeFirearmStateTokenStore();
            var vaultRepository = CreateVaultRepository(vaultStore);
            return new MigratingFirearmStateRepository(
                vaultRepository,
                vaultStore,
                tokenStore,
                TokenCatalog());
        }

        private static void VaultDataCloneNull()
        {
            Assertions.Equal(
                null,
                FirearmStateDataUtility.Clone(null),
                "A null vault DTO should clone to null.");
        }

        private static void VaultDataCloneIsIndependent()
        {
            FirearmStateData original = LoadedStateData(1, FirearmStateTokenCatalog.DiagnosticLeadBall.Value, "normal");
            FirearmStateData clone = FirearmStateDataUtility.Clone(original);
            clone.Condition = "broken";
            Assertions.Equal("normal", original.Condition, "Mutating a clone changed the original DTO.");
            Assertions.False(ReferenceEquals(original, clone), "DTO clone reused the original reference.");
        }

        private static void VaultDataEquality()
        {
            FirearmStateData left = LoadedStateData(1, FirearmStateTokenCatalog.DiagnosticLeadBall.Value, "broken");
            FirearmStateData right = LoadedStateData(1, FirearmStateTokenCatalog.DiagnosticLeadBall.Value, "broken");
            Assertions.True(FirearmStateDataUtility.AreEqual(left, right), "Equivalent DTOs were not equal.");
            Assertions.True(FirearmStateDataUtility.AreEqual(null, null), "Two absent DTOs were not equal.");
        }

        private static void VaultDataInequality()
        {
            FirearmStateData left = LoadedStateData(1, FirearmStateTokenCatalog.DiagnosticLeadBall.Value, "normal");
            FirearmStateData right = LoadedStateData(0, null, "broken");
            Assertions.False(FirearmStateDataUtility.AreEqual(left, right), "Different DTOs compared equal.");
            Assertions.False(FirearmStateDataUtility.AreEqual(left, null), "A present DTO compared equal to absence.");
        }

        private static void VaultDataDescription()
        {
            string description = FirearmStateDataUtility.Describe(
                LoadedStateData(1, FirearmStateTokenCatalog.DiagnosticLeadBall.Value, "normal"));
            Assertions.True(description.Contains("rounds=1"), "DTO description omitted rounds.");
            Assertions.True(description.Contains("condition=normal"), "DTO description omitted condition.");
            Assertions.Equal("<absent>", FirearmStateDataUtility.Describe(null), "Absent DTO description mismatch.");
        }

        private static void VaultRepositoryUnseenIsEmpty()
        {
            var repository = CreateVaultRepository(new FakeFirearmStateVaultStore());
            Assertions.Equal(FirearmState.CreateEmpty(), repository.GetOrCreate(new object()).State, "Unseen vault item was not empty.");
        }

        private static void VaultRepositorySetLoadedWritesRecord()
        {
            var store = new FakeFirearmStateVaultStore();
            var repository = CreateVaultRepository(store);
            object item = new object();
            repository.Set(item, TokenLoadedNormal());
            FirearmStateData data;
            Assertions.True(store.TryRead(item, out data), "Loaded state did not create a vault record.");
            Assertions.Equal(TokenLoadedNormal(), FirearmStateCodec.FromData(data, DiagnosticStateRules()), "Vault state mismatch.");
        }

        private static void VaultRepositoryPersistedRecordReconstructs()
        {
            var store = new FakeFirearmStateVaultStore();
            object item = new object();
            store.Seed(item, FirearmStateCodec.ToData(TokenBrokenLoaded()));
            var repository = CreateVaultRepository(store);
            Assertions.Equal(TokenBrokenLoaded(), repository.GetOrCreate(item).State, "A persisted vault record did not reconstruct.");
        }

        private static void VaultRepositoryResetClearsRecord()
        {
            var store = new FakeFirearmStateVaultStore();
            var repository = CreateVaultRepository(store);
            object item = new object();
            repository.Set(item, TokenLoadedNormal());
            repository.Set(item, FirearmState.CreateEmpty());
            FirearmStateData ignored;
            Assertions.False(store.TryRead(item, out ignored), "Canonical empty state left a persisted vault record.");
        }

        private static void VaultRepositoryTwoItemsRemainIndependent()
        {
            var store = new FakeFirearmStateVaultStore();
            var repository = CreateVaultRepository(store);
            object first = new object();
            object second = new object();
            repository.Set(first, TokenLoadedNormal());
            repository.Set(second, TokenBrokenEmpty());
            Assertions.Equal(TokenLoadedNormal(), repository.GetOrCreate(first).State, "First vault item changed.");
            Assertions.Equal(TokenBrokenEmpty(), repository.GetOrCreate(second).State, "Second vault item changed.");
        }

        private static void VaultRepositoryValueEqualItemsRemainIndependent()
        {
            var store = new FakeFirearmStateVaultStore();
            var repository = CreateVaultRepository(store);
            object first = new ValueEqualItem(5);
            object second = new ValueEqualItem(5);
            repository.Set(first, TokenLoadedNormal());
            repository.Set(second, TokenBrokenEmpty());
            Assertions.Equal(TokenLoadedNormal(), repository.GetOrCreate(first).State, "Value-equal first item collapsed.");
            Assertions.Equal(TokenBrokenEmpty(), repository.GetOrCreate(second).State, "Value-equal second item collapsed.");
        }

        private static void VaultRepositoryRevisionIncrements()
        {
            var repository = CreateVaultRepository(new FakeFirearmStateVaultStore());
            object item = new object();
            FirearmStateRepositorySnapshot first = repository.GetOrCreate(item);
            FirearmStateRepositorySnapshot second = repository.Set(item, TokenLoadedNormal());
            Assertions.Equal(first.Revision + 1, second.Revision, "Vault revision did not increment.");
        }

        private static void VaultRepositoryNoOpDoesNotWrite()
        {
            var store = new FakeFirearmStateVaultStore();
            var repository = CreateVaultRepository(store);
            object item = new object();
            FirearmStateRepositorySnapshot first = repository.Set(item, TokenLoadedNormal());
            int writes = store.ReplaceCount;
            FirearmStateRepositorySnapshot second = repository.Set(item, TokenLoadedNormal());
            Assertions.Equal(writes, store.ReplaceCount, "No-op state wrote the vault.");
            Assertions.Equal(first.Revision, second.Revision, "No-op state advanced revision.");
        }

        private static void VaultRepositoryTransitionCommits()
        {
            var repository = CreateVaultRepository(new FakeFirearmStateVaultStore());
            object item = new object();
            repository.Set(item, TokenLoadedNormal());
            FirearmStateRepositorySnapshot snapshot = repository.Transition(
                item,
                FirearmStateMachine.ApplyMisfireDamage);
            Assertions.Equal(TokenBrokenLoaded(), snapshot.State, "Vault transition did not commit.");
        }

        private static void VaultRepositoryRejectedTransitionPreserves()
        {
            var repository = CreateVaultRepository(new FakeFirearmStateVaultStore());
            object item = new object();
            repository.Set(item, TokenLoadedNormal());
            Assertions.Throws<FirearmStateTransitionException>(
                () => repository.Transition(item, FirearmStateMachine.Repair),
                "Repairing a normal firearm should be rejected.");
            Assertions.Equal(TokenLoadedNormal(), repository.GetOrCreate(item).State, "Rejected transition changed vault state.");
        }

        private static void VaultRepositoryNullTransitionPreserves()
        {
            var repository = CreateVaultRepository(new FakeFirearmStateVaultStore());
            object item = new object();
            repository.Set(item, TokenLoadedNormal());
            Assertions.Throws<InvalidOperationException>(
                () => repository.Transition(item, state => null),
                "Null transition result was accepted.");
            Assertions.Equal(TokenLoadedNormal(), repository.GetOrCreate(item).State, "Null transition changed state.");
        }

        private static void VaultRepositoryTryGetEmptyDoesNotCreate()
        {
            var repository = CreateVaultRepository(new FakeFirearmStateVaultStore());
            FirearmStateRepositorySnapshot snapshot;
            Assertions.False(repository.TryGet(new object(), out snapshot), "Missing vault item unexpectedly existed.");
            Assertions.Equal(0L, repository.CreatedEntryCount, "TryGet created metadata for a missing item.");
        }

        private static void VaultRepositoryCorruptReadFailsClosed()
        {
            var store = new FakeFirearmStateVaultStore();
            object item = new object();
            FirearmStateData corrupt = LoadedStateData(0, null, "normal");
            corrupt.SchemaVersion = 99;
            store.Seed(item, corrupt);
            var repository = CreateVaultRepository(store);
            Assertions.Throws<NotSupportedException>(
                () => repository.GetOrCreate(item),
                "Unsupported persisted schema did not fail closed.");
        }

        private static void VaultRepositoryReplaceFailurePreserves()
        {
            var store = new FakeFirearmStateVaultStore { ThrowOnReplace = true };
            var repository = CreateVaultRepository(store);
            object item = new object();
            Assertions.Throws<InvalidOperationException>(
                () => repository.Set(item, TokenLoadedNormal()),
                "Synthetic vault replacement failure did not escape.");
            FirearmStateData ignored;
            Assertions.False(store.TryRead(item, out ignored), "Failed replacement changed the vault.");
        }

        private static void VaultRepositoryConcurrentChangeFailsClosed()
        {
            var store = new FakeFirearmStateVaultStore();
            var repository = CreateVaultRepository(store);
            object item = new object();
            store.BeforeReplace = candidate => store.Seed(candidate, FirearmStateCodec.ToData(TokenBrokenEmpty()));
            Assertions.Throws<InvalidOperationException>(
                () => repository.Set(item, TokenLoadedNormal()),
                "Concurrent vault change was overwritten.");
            FirearmStateData data;
            Assertions.True(store.TryRead(item, out data), "Concurrent state disappeared.");
            Assertions.Equal(TokenBrokenEmpty(), FirearmStateCodec.FromData(data, DiagnosticStateRules()), "Concurrent state was changed.");
        }

        private static void VaultRepositoryCorruptWriteDetected()
        {
            var store = new FakeFirearmStateVaultStore { CorruptWrites = true };
            var repository = CreateVaultRepository(store);
            Assertions.Throws<InvalidOperationException>(
                () => repository.Set(new object(), TokenLoadedNormal()),
                "A corrupt vault write was not detected.");
        }

        private static void VaultRepositoryRemoveClearsRecord()
        {
            var store = new FakeFirearmStateVaultStore();
            var repository = CreateVaultRepository(store);
            object item = new object();
            repository.Set(item, TokenLoadedNormal());
            Assertions.True(repository.Remove(item), "Existing vault state was not removed.");
            FirearmStateData ignored;
            Assertions.False(store.TryRead(item, out ignored), "Vault record remained after removal.");
        }

        private static void VaultRepositoryRemoveMissingReturnsFalse()
        {
            Assertions.False(
                CreateVaultRepository(new FakeFirearmStateVaultStore()).Remove(new object()),
                "Removing a missing vault item returned true.");
        }

        private static void VaultRepositoryRemoveMetadataReturnsTrue()
        {
            var repository = CreateVaultRepository(new FakeFirearmStateVaultStore());
            object item = new object();
            repository.GetOrCreate(item);
            Assertions.True(repository.Remove(item), "Process-local vault metadata was not removed.");
        }

        private static void VaultRepositorySnapshotRemainsImmutable()
        {
            var repository = CreateVaultRepository(new FakeFirearmStateVaultStore());
            object item = new object();
            FirearmStateRepositorySnapshot before = repository.GetOrCreate(item);
            repository.Set(item, TokenLoadedNormal());
            Assertions.Equal(FirearmState.CreateEmpty(), before.State, "Earlier vault snapshot changed after mutation.");
        }

        private static void VaultRepositoryCounters()
        {
            var repository = CreateVaultRepository(new FakeFirearmStateVaultStore());
            object item = new object();
            repository.GetOrCreate(item);
            repository.Set(item, TokenLoadedNormal());
            repository.Remove(item);
            Assertions.Equal(1L, repository.CreatedEntryCount, "Vault created counter mismatch.");
            Assertions.Equal(1L, repository.MutationCount, "Vault mutation counter mismatch.");
            Assertions.Equal(1L, repository.RemovalCount, "Vault removal counter mismatch.");
        }

        private static void VaultRepositoryNullKeyRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => CreateVaultRepository(new FakeFirearmStateVaultStore()).GetOrCreate(null),
                "Null vault key was accepted.");
        }

        private static void VaultRepositoryValueKeyRejected()
        {
            Assertions.Throws<ArgumentException>(
                () => CreateVaultRepository(new FakeFirearmStateVaultStore()).GetOrCreate(7),
                "Value-type vault key was accepted.");
        }

        private static void VaultRepositoryNullStateRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => CreateVaultRepository(new FakeFirearmStateVaultStore()).Set(new object(), null),
                "Null vault state was accepted.");
        }

        private static void VaultRepositoryNullTransitionRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => CreateVaultRepository(new FakeFirearmStateVaultStore()).Transition(new object(), null),
                "Null vault transition was accepted.");
        }

        private static void AssertLegacyMigration(FirearmState state, string tokenId)
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            object item = new object();
            tokenStore.Seed(item, tokenId);
            FirearmStateRepositorySnapshot snapshot = repository.GetOrCreate(item);
            Assertions.Equal(state, snapshot.State, "Migrated state mismatch.");
            Assertions.Equal(null, tokenStore.Single(item), "Legacy token remained after migration.");
            FirearmStateData data;
            Assertions.True(vaultStore.TryRead(item, out data), "Migration created no vault record.");
            Assertions.Equal(state, FirearmStateCodec.FromData(data, DiagnosticStateRules()), "Persisted migrated state mismatch.");
            Assertions.Equal(1L, repository.MigrationSnapshot.MigratedItemCount, "Migration counter mismatch.");
        }

        private static void MigrationNoTokenDelegates()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            Assertions.Equal(FirearmState.CreateEmpty(), repository.GetOrCreate(new object()).State, "No-token item did not delegate to empty vault state.");
            Assertions.Equal(0L, repository.MigrationSnapshot.ObservedLegacyTokenCount, "No-token read incremented migration observations.");
        }

        private static void MigrationLoadedNormal()
        {
            AssertLegacyMigration(TokenLoadedNormal(), FirearmStateTokenCatalog.LoadedNormalTokenId);
        }

        private static void MigrationBrokenEmpty()
        {
            AssertLegacyMigration(TokenBrokenEmpty(), FirearmStateTokenCatalog.BrokenEmptyTokenId);
        }

        private static void MigrationBrokenLoaded()
        {
            AssertLegacyMigration(TokenBrokenLoaded(), FirearmStateTokenCatalog.BrokenLoadedTokenId);
        }

        private static void MigrationWrecked()
        {
            AssertLegacyMigration(TokenWrecked(), FirearmStateTokenCatalog.WreckedTokenId);
        }

        private static void MigrationSameStateCleansRedundantToken()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            object item = new object();
            vaultStore.Seed(item, FirearmStateCodec.ToData(TokenBrokenLoaded()));
            tokenStore.Seed(item, FirearmStateTokenCatalog.BrokenLoadedTokenId);
            Assertions.Equal(TokenBrokenLoaded(), repository.GetOrCreate(item).State, "Same-state cleanup changed state.");
            Assertions.Equal(null, tokenStore.Single(item), "Redundant legacy token remained.");
            Assertions.Equal(1L, repository.MigrationSnapshot.RedundantTokenCleanupCount, "Redundant cleanup counter mismatch.");
            Assertions.Equal(0L, repository.MigrationSnapshot.MigratedItemCount, "Same-state cleanup counted as migration.");
        }

        private static void MigrationConflictPreservesBoth()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            object item = new object();
            vaultStore.Seed(item, FirearmStateCodec.ToData(TokenBrokenEmpty()));
            tokenStore.Seed(item, FirearmStateTokenCatalog.LoadedNormalTokenId);
            Assertions.Throws<InvalidOperationException>(
                () => repository.GetOrCreate(item),
                "Conflicting carriers did not fail closed.");
            Assertions.Equal(FirearmStateTokenCatalog.LoadedNormalTokenId, tokenStore.Single(item), "Conflict removed legacy evidence.");
            FirearmStateData data;
            Assertions.True(vaultStore.TryRead(item, out data), "Conflict removed vault evidence.");
            Assertions.Equal(TokenBrokenEmpty(), FirearmStateCodec.FromData(data, DiagnosticStateRules()), "Conflict changed vault evidence.");
            Assertions.Equal(1L, repository.MigrationSnapshot.ConflictCount, "Conflict counter mismatch.");
        }

        private static void MigrationUnknownTokenPreservesEvidence()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            object item = new object();
            tokenStore.Seed(item, "kmg.state.v99.future");
            Assertions.Throws<NotSupportedException>(
                () => repository.GetOrCreate(item),
                "Unknown legacy token was accepted.");
            Assertions.Equal("kmg.state.v99.future", tokenStore.Single(item), "Unknown token evidence was removed.");
            FirearmStateData ignored;
            Assertions.False(vaultStore.TryRead(item, out ignored), "Unknown token created a vault record.");
        }

        private static void MigrationDuplicateTokenPreservesEvidence()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            object item = new object();
            tokenStore.Seed(
                item,
                FirearmStateTokenCatalog.LoadedNormalTokenId,
                FirearmStateTokenCatalog.BrokenEmptyTokenId);
            Assertions.Throws<InvalidDataException>(
                () => repository.GetOrCreate(item),
                "Duplicate legacy tokens were accepted.");
            Assertions.Equal(2, tokenStore.ReadTokenIds(item).Count, "Duplicate token evidence was changed.");
            FirearmStateData ignored;
            Assertions.False(vaultStore.TryRead(item, out ignored), "Duplicate tokens created a vault record.");
        }

        private static void MigrationVaultWriteFailurePreservesToken()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            object item = new object();
            tokenStore.Seed(item, FirearmStateTokenCatalog.LoadedNormalTokenId);
            vaultStore.ThrowOnReplace = true;
            Assertions.Throws<InvalidOperationException>(
                () => repository.GetOrCreate(item),
                "Migration vault-write failure did not escape.");
            Assertions.Equal(FirearmStateTokenCatalog.LoadedNormalTokenId, tokenStore.Single(item), "Vault failure removed legacy token.");
            FirearmStateData ignored;
            Assertions.False(vaultStore.TryRead(item, out ignored), "Failed vault migration left a record.");
        }

        private static void MigrationTokenClearFailureRollsBackVault()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            object item = new object();
            tokenStore.Seed(item, FirearmStateTokenCatalog.LoadedNormalTokenId);
            tokenStore.ThrowOnClear = true;
            Assertions.Throws<InvalidOperationException>(
                () => repository.GetOrCreate(item),
                "Legacy token-clear failure did not escape.");
            Assertions.Equal(FirearmStateTokenCatalog.LoadedNormalTokenId, tokenStore.Single(item), "Failed cleanup lost legacy token.");
            FirearmStateData ignored;
            Assertions.False(vaultStore.TryRead(item, out ignored), "Failed cleanup did not roll back vault write.");
            Assertions.Equal(0L, repository.MigrationSnapshot.RollbackFailureCount, "Successful rollback counted as failure.");
        }

        private static void MigrationRollbackFailureIsCounted()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            object item = new object();
            tokenStore.Seed(item, FirearmStateTokenCatalog.LoadedNormalTokenId);
            tokenStore.ThrowOnClear = true;
            vaultStore.ThrowOnRemove = true;
            Assertions.Throws<InvalidOperationException>(
                () => repository.GetOrCreate(item),
                "Synthetic migration rollback failure did not escape.");
            Assertions.Equal(1L, repository.MigrationSnapshot.RollbackFailureCount, "Rollback failure was not counted.");
            Assertions.Equal(FirearmStateTokenCatalog.LoadedNormalTokenId, tokenStore.Single(item), "Rollback failure lost token evidence.");
            FirearmStateData data;
            Assertions.True(vaultStore.TryRead(item, out data), "Rollback failure unexpectedly removed vault evidence.");
        }

        private static void MigrationSetAfterMigration()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            object item = new object();
            tokenStore.Seed(item, FirearmStateTokenCatalog.BrokenEmptyTokenId);
            FirearmStateRepositorySnapshot snapshot = repository.Set(item, TokenLoadedNormal());
            Assertions.Equal(TokenLoadedNormal(), snapshot.State, "Set after migration failed.");
            Assertions.Equal(null, tokenStore.Single(item), "Set after migration left token.");
        }

        private static void MigrationTransitionAfterMigration()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            object item = new object();
            tokenStore.Seed(item, FirearmStateTokenCatalog.LoadedNormalTokenId);
            FirearmStateRepositorySnapshot snapshot = repository.Transition(
                item,
                FirearmStateMachine.Fire);
            Assertions.Equal(FirearmState.CreateEmpty(), snapshot.State, "Transition after migration failed.");
            FirearmStateData ignored;
            Assertions.False(vaultStore.TryRead(item, out ignored), "Empty result retained vault record.");
        }

        private static void MigrationTryGetMigrates()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            object item = new object();
            tokenStore.Seed(item, FirearmStateTokenCatalog.WreckedTokenId);
            FirearmStateRepositorySnapshot snapshot;
            Assertions.True(repository.TryGet(item, out snapshot), "TryGet did not migrate a legacy token.");
            Assertions.Equal(TokenWrecked(), snapshot.State, "TryGet migration state mismatch.");
        }

        private static void MigrationRemoveMigratesThenDeletes()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            object item = new object();
            tokenStore.Seed(item, FirearmStateTokenCatalog.BrokenEmptyTokenId);
            Assertions.True(repository.Remove(item), "Remove did not delete migrated state.");
            Assertions.Equal(null, tokenStore.Single(item), "Remove left legacy token.");
            FirearmStateData ignored;
            Assertions.False(vaultStore.TryRead(item, out ignored), "Remove left vault record.");
        }

        private static void MigrationTwoItemsRemainIndependent()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            object first = new object();
            object second = new object();
            tokenStore.Seed(first, FirearmStateTokenCatalog.LoadedNormalTokenId);
            tokenStore.Seed(second, FirearmStateTokenCatalog.BrokenEmptyTokenId);
            Assertions.Equal(TokenLoadedNormal(), repository.GetOrCreate(first).State, "First migration state mismatch.");
            Assertions.Equal(TokenBrokenEmpty(), repository.GetOrCreate(second).State, "Second migration state mismatch.");
            Assertions.Equal(2L, repository.MigrationSnapshot.MigratedItemCount, "Independent migration count mismatch.");
        }

        private static void MigrationValueEqualItemsRemainIndependent()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            object first = new ValueEqualItem(8);
            object second = new ValueEqualItem(8);
            tokenStore.Seed(first, FirearmStateTokenCatalog.LoadedNormalTokenId);
            tokenStore.Seed(second, FirearmStateTokenCatalog.WreckedTokenId);
            Assertions.Equal(TokenLoadedNormal(), repository.GetOrCreate(first).State, "Value-equal first migration collapsed.");
            Assertions.Equal(TokenWrecked(), repository.GetOrCreate(second).State, "Value-equal second migration collapsed.");
        }

        private static void MigrationRunsOnlyWhileTokenExists()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            object item = new object();
            tokenStore.Seed(item, FirearmStateTokenCatalog.LoadedNormalTokenId);
            repository.GetOrCreate(item);
            repository.GetOrCreate(item);
            Assertions.Equal(1L, repository.MigrationSnapshot.ObservedLegacyTokenCount, "Migration repeated after token cleanup.");
            Assertions.Equal(1L, repository.MigrationSnapshot.MigratedItemCount, "Migration count repeated.");
        }

        private static void MigrationSnapshotFormatting()
        {
            var snapshot = new FirearmStateMigrationSnapshot(1, 2, 3, 4, 5, 6);
            string text = snapshot.ToString();
            Assertions.True(text.Contains("migrated=2"), "Migration snapshot omitted migrated count.");
            Assertions.True(text.Contains("rollbackFailures=6"), "Migration snapshot omitted rollback failures.");
        }

        private static void MigrationNullKeyRejected()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            Assertions.Throws<ArgumentNullException>(
                () => repository.GetOrCreate(null),
                "Null migration key was accepted.");
        }

        private static void MigrationNullStateRejected()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            Assertions.Throws<ArgumentNullException>(
                () => repository.Set(new object(), null),
                "Null migration state was accepted.");
        }

        private static void MigrationNullTransitionRejected()
        {
            FakeFirearmStateVaultStore vaultStore;
            FakeFirearmStateTokenStore tokenStore;
            MigratingFirearmStateRepository repository = CreateMigrationRepository(out vaultStore, out tokenStore);
            Assertions.Throws<ArgumentNullException>(
                () => repository.Transition(new object(), null),
                "Null migration transition was accepted.");
        }

        private const string ItemIdentityAValue = "11111111-1111-4111-8111-111111111111";
        private const string ItemIdentityBValue = "22222222-2222-4222-8222-222222222222";

        private static FirearmItemId ItemIdentityA()
        {
            return new FirearmItemId(ItemIdentityAValue);
        }

        private static FirearmItemId ItemIdentityB()
        {
            return new FirearmItemId(ItemIdentityBValue);
        }

        private static void ItemIdentityValid()
        {
            FirearmItemId identity = ItemIdentityA();
            Assertions.Equal(ItemIdentityAValue, identity.Value, "Canonical identity mismatch.");
            Assertions.Equal(ItemIdentityAValue, identity.ToString(), "Identity formatting mismatch.");
        }

        private static void ItemIdentityUppercaseCanonicalized()
        {
            FirearmItemId identity = new FirearmItemId(ItemIdentityAValue.ToUpperInvariant());
            Assertions.Equal(ItemIdentityAValue, identity.Value, "Uppercase GUID was not canonicalized.");
        }

        private static void ItemIdentityGuidConstructor()
        {
            Guid value = Guid.Parse(ItemIdentityAValue);
            FirearmItemId identity = new FirearmItemId(value);
            Assertions.Equal(value, identity.GuidValue, "GUID constructor changed the value.");
        }

        private static void ItemIdentityValueEquality()
        {
            FirearmItemId left = ItemIdentityA();
            FirearmItemId right = new FirearmItemId(ItemIdentityAValue.ToUpperInvariant());
            Assertions.True(left == right, "Equal item identities did not compare equal.");
            Assertions.Equal(left.GetHashCode(), right.GetHashCode(), "Equal identities have different hashes.");
        }

        private static void ItemIdentityInequality()
        {
            Assertions.True(ItemIdentityA() != ItemIdentityB(), "Different identities compared equal.");
        }

        private static void ItemIdentityOrdinalOrder()
        {
            Assertions.True(ItemIdentityA().CompareTo(ItemIdentityB()) < 0, "Identity ordering is not deterministic.");
            Assertions.True(ItemIdentityA().CompareTo(null) > 0, "A non-null identity should sort after null.");
        }

        private static void ItemIdentityEmptyRejected()
        {
            Assertions.Throws<ArgumentException>(
                () => new FirearmItemId(Guid.Empty),
                "The empty engine identity must be rejected.");
        }

        private static void ItemIdentityCompactRejected()
        {
            Assertions.Throws<ArgumentException>(
                () => new FirearmItemId("11111111111141118111111111111111"),
                "A compact GUID must not be accepted as the persistence contract.");
        }

        private static void ItemIdentityBracesRejected()
        {
            Assertions.Throws<ArgumentException>(
                () => new FirearmItemId("{" + ItemIdentityAValue + "}"),
                "A braced GUID must not be accepted as the persistence contract.");
        }

        private static void ItemIdentityWhitespaceRejected()
        {
            Assertions.Throws<ArgumentException>(
                () => new FirearmItemId(" " + ItemIdentityAValue),
                "Whitespace around an identity must be rejected.");
        }

        private static void ItemIdentityNullRejected()
        {
            Assertions.Throws<ArgumentNullException>(
                () => new FirearmItemId((string)null),
                "A null identity must be rejected.");
        }

        private static void ItemIdentityTryCreateValid()
        {
            FirearmItemId identity;
            string reason;
            Assertions.True(
                FirearmItemId.TryCreate(ItemIdentityAValue, out identity, out reason),
                "A valid identity should be created.");
            Assertions.Equal(ItemIdentityA(), identity, "TryCreate returned the wrong identity.");
            Assertions.Equal(null, reason, "Successful TryCreate returned a rejection reason.");
        }

        private static void ItemIdentityTryCreateInvalid()
        {
            FirearmItemId identity;
            string reason;
            Assertions.False(
                FirearmItemId.TryCreate("not-an-id", out identity, out reason),
                "An invalid identity should be rejected.");
            Assertions.Equal(null, identity, "Rejected identity was not null.");
            Assertions.True(!string.IsNullOrWhiteSpace(reason), "Rejected identity had no reason.");
        }

        private static void ItemIdentityNullOperators()
        {
            FirearmItemId left = null;
            FirearmItemId right = null;
            Assertions.True(left == right, "Two null identities should compare equal.");
            Assertions.True(ItemIdentityA() != null, "A real identity should not compare equal to null.");
        }

        private static IdentityBackedFirearmStateVaultStore CreateIdentityVault(
            FakeFirearmItemIdentityProvider provider,
            FakeFirearmStateIdentityRecordStore records)
        {
            return new IdentityBackedFirearmStateVaultStore(provider, records);
        }

        private static void IdentityVaultWriteRead()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object item = new object();
            provider.Register(item, ItemIdentityA());
            FirearmStateData loaded = FirearmStateCodec.ToData(TokenLoadedNormal());
            vault.Replace(item, null, loaded);
            FirearmStateData read;
            Assertions.True(vault.TryRead(item, out read), "Identity record was not readable.");
            Assertions.True(FirearmStateDataUtility.AreEqual(loaded, read), "Identity record payload changed.");
        }

        private static void IdentityVaultReconstructedObjectReadsState()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object original = new object();
            object reconstructed = new object();
            provider.Register(original, ItemIdentityA());
            provider.Register(reconstructed, ItemIdentityA());
            vault.Replace(original, null, FirearmStateCodec.ToData(TokenBrokenLoaded()));
            FirearmStateData read;
            Assertions.True(vault.TryRead(reconstructed, out read), "Reconstructed object did not resolve the same record.");
            Assertions.Equal("broken", read.Condition, "Reconstructed object read the wrong state.");
        }

        private static void IdentityVaultDifferentIdsIndependent()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object first = new object();
            object second = new object();
            provider.Register(first, ItemIdentityA());
            provider.Register(second, ItemIdentityB());
            vault.Replace(first, null, FirearmStateCodec.ToData(TokenLoadedNormal()));
            vault.Replace(second, null, FirearmStateCodec.ToData(TokenBrokenEmpty()));
            FirearmStateData firstRead;
            FirearmStateData secondRead;
            vault.TryRead(first, out firstRead);
            vault.TryRead(second, out secondRead);
            Assertions.False(FirearmStateDataUtility.AreEqual(firstRead, secondRead), "Different engine identities shared state.");
        }

        private static void IdentityVaultValueEqualItemsDifferentIds()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object first = new ValueEqualItem(7);
            object second = new ValueEqualItem(7);
            provider.Register(first, ItemIdentityA());
            provider.Register(second, ItemIdentityB());
            vault.Replace(first, null, FirearmStateCodec.ToData(TokenLoadedNormal()));
            FirearmStateData ignored;
            Assertions.False(vault.TryRead(second, out ignored), "Value equality aliased different engine identities.");
        }

        private static void IdentityVaultValueEqualItemsSameId()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object first = new ValueEqualItem(7);
            object reconstructed = new ValueEqualItem(7);
            provider.Register(first, ItemIdentityA());
            provider.Register(reconstructed, ItemIdentityA());
            vault.Replace(first, null, FirearmStateCodec.ToData(TokenLoadedNormal()));
            FirearmStateData read;
            Assertions.True(vault.TryRead(reconstructed, out read), "Same engine identity did not survive object reconstruction.");
        }

        private static void IdentityVaultResetRemoves()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object item = new object();
            provider.Register(item, ItemIdentityA());
            FirearmStateData loaded = FirearmStateCodec.ToData(TokenLoadedNormal());
            vault.Replace(item, null, loaded);
            vault.Replace(item, loaded, null);
            FirearmStateData ignored;
            Assertions.False(vault.TryRead(item, out ignored), "Reset did not remove the identity record.");
        }

        private static void IdentityVaultCompareFailurePreserves()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object item = new object();
            provider.Register(item, ItemIdentityA());
            FirearmStateData loaded = FirearmStateCodec.ToData(TokenLoadedNormal());
            vault.Replace(item, null, loaded);
            Assertions.Throws<InvalidOperationException>(
                () => vault.Replace(item, FirearmStateCodec.ToData(TokenBrokenEmpty()), null),
                "A stale expected value should fail closed.");
            FirearmStateData read;
            vault.TryRead(item, out read);
            Assertions.True(FirearmStateDataUtility.AreEqual(loaded, read), "Compare failure changed persisted state.");
        }

        private static void IdentityVaultRemove()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object item = new object();
            provider.Register(item, ItemIdentityA());
            vault.Replace(item, null, FirearmStateCodec.ToData(TokenLoadedNormal()));
            Assertions.True(vault.Remove(item), "Existing identity record was not removed.");
            Assertions.Equal(0, vault.RecordCount, "Removed identity record still counted.");
        }

        private static void IdentityVaultRemoveMissing()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object item = new object();
            provider.Register(item, ItemIdentityA());
            Assertions.False(vault.Remove(item), "Removing a missing identity record should return false.");
        }

        private static void IdentityVaultProviderRejectsRead()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var vault = CreateIdentityVault(provider, new FakeFirearmStateIdentityRecordStore());
            object item = new object();
            provider.Reject(item, "synthetic identity rejection");
            FirearmStateData ignored;
            Assertions.Throws<InvalidOperationException>(
                () => vault.TryRead(item, out ignored),
                "Identity rejection must not be treated as an empty state.");
        }

        private static void IdentityVaultProviderRejectsWrite()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var vault = CreateIdentityVault(provider, new FakeFirearmStateIdentityRecordStore());
            object item = new object();
            provider.Reject(item, "synthetic identity rejection");
            Assertions.Throws<InvalidOperationException>(
                () => vault.Replace(item, null, FirearmStateCodec.ToData(TokenLoadedNormal())),
                "A rejected identity must not create a record.");
        }

        private static void IdentityVaultProviderNullIdentity()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var vault = CreateIdentityVault(provider, new FakeFirearmStateIdentityRecordStore());
            object item = new object();
            provider.RegisterNull(item);
            FirearmStateData ignored;
            Assertions.Throws<InvalidOperationException>(
                () => vault.TryRead(item, out ignored),
                "A provider success with null identity must fail closed.");
        }

        private static void IdentityVaultDefensiveRead()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object item = new object();
            provider.Register(item, ItemIdentityA());
            vault.Replace(item, null, FirearmStateCodec.ToData(TokenLoadedNormal()));
            FirearmStateData first;
            vault.TryRead(item, out first);
            first.Condition = "wrecked";
            FirearmStateData second;
            vault.TryRead(item, out second);
            Assertions.Equal("normal", second.Condition, "Mutating a read DTO changed stored state.");
        }

        private static void IdentityVaultDefensiveWrite()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object item = new object();
            provider.Register(item, ItemIdentityA());
            FirearmStateData source = FirearmStateCodec.ToData(TokenLoadedNormal());
            vault.Replace(item, null, source);
            source.Condition = "wrecked";
            FirearmStateData read;
            vault.TryRead(item, out read);
            Assertions.Equal("normal", read.Condition, "Mutating a source DTO changed stored state.");
        }

        private static void IdentityVaultCount()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object first = new object();
            object second = new object();
            provider.Register(first, ItemIdentityA());
            provider.Register(second, ItemIdentityB());
            vault.Replace(first, null, FirearmStateCodec.ToData(TokenLoadedNormal()));
            vault.Replace(second, null, FirearmStateCodec.ToData(TokenBrokenEmpty()));
            Assertions.Equal(2, vault.RecordCount, "Identity record count mismatch.");
        }

        private static void IdentityRepositoryReconstructs()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object original = new object();
            object reconstructed = new object();
            provider.Register(original, ItemIdentityA());
            provider.Register(reconstructed, ItemIdentityA());
            var firstRepository = new VaultBackedFirearmStateRepository(vault, DiagnosticStateRules());
            firstRepository.Set(original, TokenBrokenLoaded());
            var afterRestartRepository = new VaultBackedFirearmStateRepository(vault, DiagnosticStateRules());
            FirearmStateRepositorySnapshot snapshot;
            Assertions.True(afterRestartRepository.TryGet(reconstructed, out snapshot), "Reconstructed item did not restore persisted state.");
            Assertions.Equal(TokenBrokenLoaded(), snapshot.State, "Reconstructed repository state mismatch.");
        }

        private static void IdentityRepositoryTwoIndependent()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object first = new object();
            object second = new object();
            provider.Register(first, ItemIdentityA());
            provider.Register(second, ItemIdentityB());
            var repository = new VaultBackedFirearmStateRepository(vault, DiagnosticStateRules());
            repository.Set(first, TokenLoadedNormal());
            repository.Set(second, TokenBrokenEmpty());
            Assertions.Equal(TokenLoadedNormal(), repository.GetOrCreate(first).State, "First identity changed.");
            Assertions.Equal(TokenBrokenEmpty(), repository.GetOrCreate(second).State, "Second identity changed.");
        }

        private static void IdentityRepositorySameIdAcrossObjects()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object first = new object();
            object reconstructed = new object();
            provider.Register(first, ItemIdentityA());
            provider.Register(reconstructed, ItemIdentityA());
            var repository = new VaultBackedFirearmStateRepository(vault, DiagnosticStateRules());
            repository.Set(first, TokenLoadedNormal());
            Assertions.Equal(TokenLoadedNormal(), repository.GetOrCreate(reconstructed).State, "Objects with the same identity did not share durable state.");
        }

        private static void IdentityRepositoryNoOp()
        {
            var provider = new FakeFirearmItemIdentityProvider();
            var records = new FakeFirearmStateIdentityRecordStore();
            var vault = CreateIdentityVault(provider, records);
            object item = new object();
            provider.Register(item, ItemIdentityA());
            var repository = new VaultBackedFirearmStateRepository(vault, DiagnosticStateRules());
            repository.Set(item, TokenLoadedNormal());
            int writes = records.ReplaceCount;
            repository.Set(item, TokenLoadedNormal());
            Assertions.Equal(writes, records.ReplaceCount, "No-op assignment wrote the identity vault again.");
        }

        private static void IdentityMigrationSnapshotFormatting()
        {
            var snapshot = new FirearmStateIdentityMigrationSnapshot(7, 3, 1, 2, 1, 4, 1);
            string text = snapshot.ToString();
            Assertions.True(text.Contains("legacyObserved=7"), "Migration snapshot omitted observed count.");
            Assertions.True(text.Contains("unresolvedPreserved=2"), "Migration snapshot omitted unresolved count.");
            Assertions.True(text.Contains("rollbackFailures=1"), "Migration snapshot omitted rollback count.");
        }

        private static void IdentityMigrationSnapshotProperties()
        {
            var snapshot = new FirearmStateIdentityMigrationSnapshot(7, 3, 1, 2, 1, 4, 1);
            Assertions.Equal(7L, snapshot.ObservedLegacyRecords, "Observed count mismatch.");
            Assertions.Equal(3L, snapshot.MigratedRecords, "Migrated count mismatch.");
            Assertions.Equal(1L, snapshot.RedundantRecordsRemoved, "Redundant count mismatch.");
            Assertions.Equal(2L, snapshot.UnresolvedRecordsPreserved, "Unresolved count mismatch.");
            Assertions.Equal(1L, snapshot.Conflicts, "Conflict count mismatch.");
            Assertions.Equal(4L, snapshot.Failures, "Failure count mismatch.");
            Assertions.Equal(1L, snapshot.RollbackFailures, "Rollback count mismatch.");
        }

        private static void ReflectionReadsPrivateField()
        {
            var source = new ReflectionDerived();
            object value;
            Assertions.True(
                ReflectionAccess.TryGetMember(source, "_hidden", out value),
                "Private inherited field was not resolved.");
            Assertions.Equal("secret", value as string, "Private field value mismatch.");
        }

        private static void ReflectionReadsStaticProperty()
        {
            object value;
            Assertions.True(
                ReflectionAccess.TryGetMember(typeof(ReflectionStatic), "Instance", out value),
                "Static property was not resolved through a Type target.");
            Assertions.Equal("singleton", value as string, "Static property value mismatch.");
        }

        private static void ReflectionFindsFirstNonNullMember()
        {
            var source = new ReflectionNullableMembers();
            object value;
            string member;
            Assertions.True(
                ReflectionAccess.TryGetFirstNonNullMember(
                    source,
                    new[] { "First", "Second" },
                    out value,
                    out member),
                "The first non-null member was not resolved.");
            Assertions.Equal("Second", member, "Wrong non-null member was selected.");
            Assertions.Equal("ready", value as string, "Non-null member value mismatch.");
        }

        private static void ReflectionReadsPath()
        {
            var source = new ReflectionRoot();
            object value;
            Assertions.True(
                ReflectionAccess.TryGetPath(source, "Child.Value", out value),
                "Nested member path was not resolved.");
            Assertions.Equal(17, (int)value, "Nested member value mismatch.");
        }

        private static void ReflectionEnumeratesCollection()
        {
            int count = 0;
            int sum = 0;
            foreach (object value in ReflectionAccess.Enumerate(new[] { 2, 3, 5 }))
            {
                count++;
                sum += (int)value;
            }

            Assertions.Equal(3, count, "Reflection enumeration count mismatch.");
            Assertions.Equal(10, sum, "Reflection enumeration value mismatch.");
        }

        private static void ReflectionInvokesExactOverload()
        {
            var target = new ReflectionMethods();
            object result;
            string method;
            Assertions.True(
                ReflectionAccess.TryInvokeAny(
                    target,
                    new[] { "Apply" },
                    new[] { new object[] { "musket", 2 } },
                    out result,
                    out method),
                "Exact compatible overload was not invoked.");
            Assertions.Equal("musket:2", result as string, "Exact overload result mismatch.");
            Assertions.True(method.EndsWith(".Apply", StringComparison.Ordinal), "Resolved method name mismatch.");
        }

        private static void ReflectionSuppliesOptionalDefault()
        {
            var target = new ReflectionMethods();
            object result;
            string method;
            Assertions.True(
                ReflectionAccess.TryInvokeAny(
                    target,
                    new[] { "Optional" },
                    new[] { new object[] { "powder" } },
                    out result,
                    out method),
                "Method with an optional trailing value was not invoked.");
            Assertions.Equal("powder:4", result as string, "Optional default was not supplied.");
        }

        private static void ReflectionSuppliesTrailingNull()
        {
            var target = new ReflectionMethods();
            object result;
            string method;
            Assertions.True(
                ReflectionAccess.TryInvokeAny(
                    target,
                    new[] { "Contextual" },
                    new[] { new object[] { "shot" } },
                    out result,
                    out method),
                "Method with a nullable trailing context was not invoked.");
            Assertions.Equal("shot:none", result as string, "Trailing null was not supplied.");
        }

        private static void ReflectionInvokesRequiredBoolean()
        {
            var target = new ReflectionMethods();
            object result;
            string method;
            Assertions.True(
                ReflectionAccess.TryInvokeAny(
                    target,
                    new[] { "RequiredFlag" },
                    new[] { new object[] { "musket", false } },
                    out result,
                    out method),
                "Method with a required Boolean argument was not invoked.");
            Assertions.Equal("musket:False", result as string, "Required Boolean result mismatch.");
        }

        private static void ReflectionRejectsIncompatibleMethod()
        {
            var target = new ReflectionMethods();
            object result;
            string method;
            Assertions.False(
                ReflectionAccess.TryInvokeAny(
                    target,
                    new[] { "Apply" },
                    new[] { new object[] { new object(), "wrong" } },
                    out result,
                    out method),
                "An incompatible overload must not be invoked.");
            Assertions.Equal(0, target.InvocationCount, "Incompatible method changed target state.");
        }

        private static void RangeZeroIsFirstIncrement()
        {
            Assertions.Equal(1, FirearmRangeMath.CalculateIncrement(0d, 12d), "Zero distance must be first increment.");
        }

        private static void RangeWithinFirstIncrement()
        {
            Assertions.Equal(1, FirearmRangeMath.CalculateIncrement(11.9d, 12d), "Close distance must be first increment.");
        }

        private static void RangeExactBoundaryIsFirstIncrement()
        {
            Assertions.Equal(1, FirearmRangeMath.CalculateIncrement(12d, 12d), "Exact boundary must remain first increment.");
        }

        private static void RangeSecondIncrement()
        {
            Assertions.Equal(2, FirearmRangeMath.CalculateIncrement(12.001d, 12d), "Distance past the boundary must be second increment.");
        }

        private static void RangeMultipleIncrements()
        {
            Assertions.Equal(4, FirearmRangeMath.CalculateIncrement(36.1d, 12d), "Multiple-increment calculation mismatch.");
        }

        private static void RangeRejectsNegativeDistance()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => FirearmRangeMath.CalculateIncrement(-0.1d, 12d),
                "Negative distance must fail.");
        }

        private static void RangeRejectsZeroIncrement()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => FirearmRangeMath.CalculateIncrement(1d, 0d),
                "Zero increment length must fail.");
        }

        private static void RangeRejectsInfiniteDistance()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => FirearmRangeMath.CalculateIncrement(double.PositiveInfinity, 12d),
                "Infinite distance must fail.");
        }

        private static void TraceNativeMarkerIsIgnored()
        {
            CombatTraceCorrelator correlator = NewCorrelator();
            CombatTraceDecision decision = correlator.Observe(
                Observation(CombatTraceStage.WeaponAttack, CombatTracePhase.Before, 101, null, false, 0),
                false);
            Assertions.False(decision.Accepted, "Marker-free native weapon must not start a trace.");
            Assertions.Equal(0, correlator.ActiveTraceCount, "Ignored native weapon created active state.");
        }

        private static void TraceAmbiguousMarkerIsIgnored()
        {
            CombatTraceCorrelator correlator = NewCorrelator();
            CombatTraceDecision decision = correlator.Observe(
                Observation(CombatTraceStage.WeaponAttack, CombatTracePhase.Before, 102, null, false, 2),
                false);
            Assertions.False(decision.Accepted, "Ambiguous marker count must not start a trace.");
        }

        private static void TraceExactFirearmStarts()
        {
            CombatTraceCorrelator correlator = NewCorrelator();
            CombatTraceDecision decision = correlator.Observe(
                Observation(CombatTraceStage.WeaponAttack, CombatTracePhase.Before, 103, null, true, 1),
                false);
            Assertions.True(decision.Accepted, "Exact firearm observation was not accepted.");
            Assertions.True(decision.Created, "Exact firearm observation did not create a trace.");
            Assertions.Equal(1L, decision.TraceId, "Unexpected first trace ID.");
            Assertions.Equal(1, correlator.ActiveTraceCount, "Trace was not retained as active.");
        }

        private static void TraceChildJoinsParent()
        {
            CombatTraceCorrelator correlator = NewCorrelator();
            CombatTraceDecision root = correlator.Observe(
                Observation(CombatTraceStage.WeaponAttack, CombatTracePhase.Before, 104, null, true, 1),
                false);
            CombatTraceDecision child = correlator.Observe(
                Observation(CombatTraceStage.AttackRoll, CombatTracePhase.Before, 105, 104, false, -1),
                false);
            Assertions.True(child.Accepted, "Nested attack-roll observation did not join its firearm parent.");
            Assertions.False(child.Created, "Nested observation incorrectly created a second trace.");
            Assertions.Equal(root.TraceId, child.TraceId, "Nested observation joined the wrong trace.");
        }

        private static void TraceDuplicateCallbackIsCounted()
        {
            CombatTraceCorrelator correlator = NewCorrelator();
            CombatTraceObservation observation = Observation(
                CombatTraceStage.WeaponAttack,
                CombatTracePhase.Before,
                106,
                null,
                true,
                1);
            CombatTraceDecision first = correlator.Observe(observation, false);
            CombatTraceDecision second = correlator.Observe(observation, false);
            Assertions.Equal(1, first.CallbackOrdinal, "First callback ordinal mismatch.");
            Assertions.Equal(2, second.CallbackOrdinal, "Duplicate callback ordinal mismatch.");
            Assertions.True(second.Record.IsDuplicate, "Duplicate record was not identified.");
        }

        private static void TraceUnrelatedChildIsIgnored()
        {
            CombatTraceCorrelator correlator = NewCorrelator();
            CombatTraceDecision child = correlator.Observe(
                Observation(CombatTraceStage.ArmorClass, CombatTracePhase.Before, 107, 999, false, -1),
                false);
            Assertions.False(child.Accepted, "Unrelated AC event must not create a trace.");
        }

        private static void TraceWeaponRootCompletes()
        {
            CombatTraceCorrelator correlator = NewCorrelator();
            correlator.Observe(
                Observation(CombatTraceStage.WeaponAttack, CombatTracePhase.Before, 108, null, true, 1),
                false);
            CombatTraceDecision completed = correlator.Observe(
                Observation(CombatTraceStage.WeaponAttack, CombatTracePhase.After, 108, null, true, 1),
                true);
            Assertions.True(completed.Completed, "Weapon root did not complete on its after observation.");
            Assertions.Equal(0, correlator.ActiveTraceCount, "Completed trace remained active.");
            Assertions.Equal(2, completed.CompletedTrace.Records.Count, "Completed trace record count mismatch.");
        }

        private static void TraceAttackRollRootCompletes()
        {
            CombatTraceCorrelator correlator = NewCorrelator();
            correlator.Observe(
                Observation(CombatTraceStage.AttackRoll, CombatTracePhase.Before, 109, null, true, 1),
                false);
            CombatTraceDecision completed = correlator.Observe(
                Observation(CombatTraceStage.AttackRoll, CombatTracePhase.After, 109, null, true, 1),
                true);
            Assertions.True(completed.Completed, "Standalone firearm attack-roll trace did not complete.");
            Assertions.Equal(CombatTraceStage.AttackRoll, completed.CompletedTrace.RootStage, "Wrong root stage.");
        }

        private static void TraceResetClearsActive()
        {
            CombatTraceCorrelator correlator = NewCorrelator();
            correlator.Observe(
                Observation(CombatTraceStage.WeaponAttack, CombatTracePhase.Before, 110, null, true, 1),
                false);
            Assertions.Equal(1, correlator.Reset(), "Reset did not report the active trace.");
            Assertions.Equal(0, correlator.ActiveTraceCount, "Reset retained active trace state.");
        }

        private static void TraceIdSourceMustBeUnique()
        {
            CombatTraceCorrelator correlator = new CombatTraceCorrelator(() => 1L);
            correlator.Observe(
                Observation(CombatTraceStage.WeaponAttack, CombatTracePhase.Before, 111, null, true, 1),
                false);
            Assertions.Throws<InvalidOperationException>(
                () => correlator.Observe(
                    Observation(CombatTraceStage.WeaponAttack, CombatTracePhase.Before, 112, null, true, 1),
                    false),
                "Duplicate trace ID must fail closed.");
        }

        private static void ObservationCopiesFields()
        {
            var fields = new Dictionary<string, string> { { "weapon", "musket" } };
            CombatTraceObservation observation = new CombatTraceObservation(
                CombatTraceStage.WeaponAttack,
                CombatTracePhase.Before,
                113,
                null,
                true,
                1,
                fields);
            fields["weapon"] = "mutated";
            Assertions.Equal("musket", observation.Fields["weapon"], "Observation retained mutable source dictionary state.");
        }

        private static void ObservationExactRequiresOneMarker()
        {
            Assertions.Throws<ArgumentException>(
                () => new CombatTraceObservation(
                    CombatTraceStage.WeaponAttack,
                    CombatTracePhase.Before,
                    114,
                    null,
                    true,
                    2,
                    null),
                "Exact firearm observation with two markers must fail.");
        }

        private static void FormatterSortsFields()
        {
            var fields = new Dictionary<string, string>
            {
                { "zeta", "last" },
                { "alpha", "first" }
            };
            CombatTraceRecord record = new CombatTraceRecord(
                new CombatTraceObservation(
                    CombatTraceStage.AttackRoll,
                    CombatTracePhase.Before,
                    115,
                    114,
                    false,
                    -1,
                    fields),
                1);
            string formatted = CombatTraceFormatter.FormatRecord(7L, record);
            Assertions.True(
                formatted.IndexOf("; alpha=first", StringComparison.Ordinal) <
                formatted.IndexOf("; zeta=last", StringComparison.Ordinal),
                "Trace fields were not formatted in ordinal order.");
        }

        private static void FormatterSanitizesOneLine()
        {
            var fields = new Dictionary<string, string>
            {
                { "source", "line1;line2\nline3" }
            };
            CombatTraceRecord record = new CombatTraceRecord(
                new CombatTraceObservation(
                    CombatTraceStage.AttackRoll,
                    CombatTracePhase.After,
                    116,
                    null,
                    false,
                    -1,
                    fields),
                1);
            string formatted = CombatTraceFormatter.FormatRecord(8L, record);
            Assertions.False(formatted.Contains("\n"), "Formatted trace contains a newline.");
            Assertions.True(formatted.Contains("source=line1,line2 line3"), "Trace value sanitization mismatch.");
        }

        private static void FormatterCompletionCountsDuplicates()
        {
            CombatTraceCorrelator correlator = NewCorrelator();
            CombatTraceObservation before = Observation(
                CombatTraceStage.WeaponAttack,
                CombatTracePhase.Before,
                117,
                null,
                true,
                1);
            correlator.Observe(before, false);
            correlator.Observe(before, false);
            CombatTraceDecision completed = correlator.Observe(
                Observation(CombatTraceStage.WeaponAttack, CombatTracePhase.After, 117, null, true, 1),
                true);
            string formatted = CombatTraceFormatter.FormatComplete(completed.CompletedTrace);
            Assertions.Equal(1, completed.CompletedTrace.DuplicateCallbackCount, "Duplicate callback count mismatch.");
            Assertions.True(formatted.Contains("duplicateCallbacks=1"), "Completion formatter omitted duplicate count.");
        }


        private static void ArmorClassNativeWeaponUsesOrdinary()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                false,
                0,
                EarlyMusket(),
                1d,
                20,
                12,
                20,
                false);
            Assertions.False(decision.UsesTouchArmorClass, "A marker-free weapon must use ordinary AC.");
            Assertions.Equal("not-exact-firearm", decision.Reason, "Native-weapon reason mismatch.");
        }

        private static void ArmorClassAmbiguousMarkerUsesOrdinary()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                false,
                2,
                EarlyMusket(),
                1d,
                20,
                12,
                20,
                false);
            Assertions.False(decision.UsesTouchArmorClass, "An ambiguous marker must fail closed.");
        }

        private static void ArmorClassMissingDefinitionUsesOrdinary()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                true,
                1,
                null,
                1d,
                20,
                12,
                20,
                false);
            Assertions.False(decision.UsesTouchArmorClass, "A missing definition must fail closed.");
            Assertions.Equal("missing-firearm-definition", decision.Reason, "Missing-definition reason mismatch.");
        }

        private static void ArmorClassZeroDistanceUsesTouch()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                true,
                1,
                EarlyMusket(),
                0d,
                20,
                12,
                20,
                false);
            Assertions.True(decision.UsesTouchArmorClass, "Zero distance must be inside the first range increment.");
            Assertions.Equal(12, decision.SelectedTargetArmorClass, "Zero-distance selected AC mismatch.");
        }

        private static void ArmorClassCloseRangeUsesTouch()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                true,
                1,
                EarlyMusket(),
                6d,
                20,
                12,
                20,
                false);
            Assertions.True(decision.UsesTouchArmorClass, "A close early-firearm shot must use touch AC.");
            Assertions.True(decision.ShouldWriteTargetArmorClass, "A different touch AC must be written.");
            Assertions.Equal(12, decision.SelectedTargetArmorClass, "Close-range selected AC mismatch.");
            Assertions.Equal(-8, decision.Adjustment, "Close-range AC delta mismatch.");
            Assertions.Equal(1, decision.RangeIncrement, "Close-range increment mismatch.");
        }

        private static void ArmorClassBoundaryUsesTouch()
        {
            double boundary = 40d * FirearmArmorClassService.MetersPerFoot;
            FirearmArmorClassDecision decision = SelectArmorClass(
                true,
                1,
                EarlyMusket(),
                boundary,
                18,
                11,
                18,
                false);
            Assertions.True(decision.UsesTouchArmorClass, "The exact first-increment boundary must use touch AC.");
            Assertions.Equal(1, decision.RangeIncrement, "Boundary increment mismatch.");
        }

        private static void ArmorClassBoundaryFloatNoiseUsesTouch()
        {
            double floatNoise =
                (40d * FirearmArmorClassService.MetersPerFoot) + 0.0000005d;
            FirearmArmorClassDecision decision = SelectArmorClass(
                true,
                1,
                EarlyMusket(),
                floatNoise,
                18,
                11,
                18,
                false);
            Assertions.True(
                decision.UsesTouchArmorClass,
                "Sub-millimeter float noise at the boundary must not move the shot into the second increment.");
            Assertions.Equal(1, decision.RangeIncrement, "Float-noise boundary increment mismatch.");
        }

        private static void ArmorClassDistantRangeUsesOrdinary()
        {
            double outside = (40d * FirearmArmorClassService.MetersPerFoot) + 0.001d;
            FirearmArmorClassDecision decision = SelectArmorClass(
                true,
                1,
                EarlyMusket(),
                outside,
                20,
                12,
                20,
                false);
            Assertions.False(decision.UsesTouchArmorClass, "A shot beyond the first increment must use ordinary AC.");
            Assertions.Equal(2, decision.RangeIncrement, "Distant increment mismatch.");
            Assertions.Equal(20, decision.SelectedTargetArmorClass, "Distant AC must remain unchanged.");
        }

        private static void ArmorClassDeadeyeDistantUsesTouch()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                true, 1, EarlyMusket(),
                (40d * FirearmArmorClassService.MetersPerFoot) + 0.001d,
                20, 12, 20, false, true);
            Assertions.True(decision.UsesTouchArmorClass,
                "Authorized Deadeye did not extend touch AC beyond the first increment.");
            Assertions.Equal(2, decision.RangeIncrement, "Deadeye range increment changed.");
            Assertions.Equal(12, decision.SelectedTargetArmorClass,
                "Deadeye did not select touch AC.");
            Assertions.Equal("touch-ac-deadeye", decision.Reason,
                "Deadeye selection reason changed.");
        }

        private static void ArmorClassDeadeyePreservesContext()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                true, 1, EarlyMusket(),
                (80d * FirearmArmorClassService.MetersPerFoot) + 0.001d,
                20, 12, 24, false, true);
            Assertions.Equal(16, decision.SelectedTargetArmorClass,
                "Deadeye did not preserve the contextual AC delta.");
            Assertions.Equal(-8, decision.Adjustment,
                "Deadeye contextual adjustment changed.");
        }

        private static void ArmorClassPreservesCoverAdjustment()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                true,
                1,
                EarlyMusket(),
                2d,
                20,
                12,
                24,
                false);
            Assertions.Equal(16, decision.SelectedTargetArmorClass, "The +4 contextual cover adjustment was not preserved.");
            Assertions.Equal(-8, decision.Adjustment, "Cover-preservation delta mismatch.");
        }

        private static void ArmorClassPreservesFlatFootedAdjustment()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                true,
                1,
                EarlyMusket(),
                2d,
                20,
                14,
                16,
                false);
            Assertions.Equal(10, decision.SelectedTargetArmorClass, "The contextual flat-footed adjustment was not preserved.");
        }

        private static void ArmorClassEqualValuesRequireNoWrite()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                true,
                1,
                EarlyMusket(),
                2d,
                15,
                15,
                19,
                false);
            Assertions.True(decision.UsesTouchArmorClass, "Touch AC should still be selected when values are equal.");
            Assertions.False(decision.ShouldWriteTargetArmorClass, "Equal ordinary/touch AC must not require a write.");
            Assertions.Equal(19, decision.SelectedTargetArmorClass, "Contextual target AC changed unexpectedly.");
        }

        private static void ArmorClassAlreadyAppliedIsSkipped()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                true,
                1,
                EarlyMusket(),
                2d,
                20,
                12,
                12,
                true);
            Assertions.False(decision.UsesTouchArmorClass, "A stamped AC event must not be adjusted twice.");
            Assertions.Equal("already-applied", decision.Reason, "Duplicate-application reason mismatch.");
        }

        private static void ArmorClassProductionBoundaries()
        {
            ProductionFirearmWeaponSpec[] specs =
            {
                ProductionFirearmCatalog.CreatePistol(),
                ProductionFirearmCatalog.CreateMusket(),
                ProductionFirearmCatalog.CreateBlunderbuss(),
                ProductionFirearmCatalog.CreateAdvancedRifle(),
                ProductionFirearmCatalog.CreateAdvancedRevolver()
            };
            foreach (ProductionFirearmWeaponSpec spec in specs)
            {
                double boundaryFeet = FirearmPenetrationRangePolicy
                    .EffectivePenetrationRangeFeet(spec.Definition, 0);
                double boundaryMeters = boundaryFeet *
                    FirearmArmorClassService.MetersPerFoot;
                FirearmArmorClassDecision inside = SelectArmorClass(true, 1,
                    spec.Definition, boundaryMeters - 0.001d, 20, 12, 20,
                    false);
                FirearmArmorClassDecision exact = SelectArmorClass(true, 1,
                    spec.Definition, boundaryMeters, 20, 12, 20, false);
                FirearmArmorClassDecision outside = SelectArmorClass(true, 1,
                    spec.Definition, boundaryMeters + 0.001d, 20, 12, 20,
                    false);
                Assertions.True(inside.UsesTouchArmorClass,
                    spec.DisplayName + " just-inside boundary did not use touch AC.");
                Assertions.True(exact.UsesTouchArmorClass,
                    spec.DisplayName + " exact boundary did not use touch AC.");
                Assertions.False(outside.UsesTouchArmorClass,
                    spec.DisplayName + " outside boundary did not use normal AC.");
                Assertions.Equal(boundaryFeet,
                    exact.EffectivePenetrationRangeFeet,
                    spec.DisplayName + " penetration distance mismatch.");
            }

            FirearmDefinition musket = FirearmDefinitions.CreateEarlyMusket();
            FirearmArmorClassDecision steadyAim = FirearmArmorClassService.Select(
                new FirearmArmorClassRequest(true, 1, musket,
                    50d * FirearmArmorClassService.MetersPerFoot, 20, 12, 20,
                    false, false, 10));
            Assertions.True(steadyAim.UsesTouchArmorClass,
                "The effective Steady Aim boundary did not use touch AC.");
            Assertions.Equal(50d, steadyAim.EffectivePenetrationRangeFeet,
                "Steady Aim did not extend the effective penetration range.");

            FirearmDefinition rifle = FirearmDefinitions.CreateAdvancedRifle();
            Assertions.Equal(400d, FirearmPenetrationRangePolicy
                .EffectivePenetrationRangeFeet(rifle, 0),
                "Advanced Rifle must penetrate through five 80-foot increments.");
        }

        private static void ArmorClassPenetrationPresentation()
        {
            FirearmDefinition pistol = FirearmDefinitions.CreateEarlyPistol();
            string pistolText = FirearmPenetrationPresentation.Describe(pistol);
            Assertions.True(pistolText.Contains("first range increment") &&
                pistolText.Contains("20 ft.") &&
                pistolText.Contains("touch AC") &&
                pistolText.Contains("normal AC at greater distances"),
                "Pistol penetration help is incomplete.");
            Assertions.True(pistolText.EndsWith(" They reach up to five range increments (100 ft.) and take a –2 penalty on the attack roll for each increment after the first.",
                StringComparison.Ordinal), "Pistol range help is incomplete.");

            string rifleText = FirearmPenetrationPresentation.Describe(
                FirearmDefinitions.CreateAdvancedRifle());
            Assertions.True(rifleText.Contains("first five range increments") &&
                rifleText.Contains("400 ft."),
                "Advanced Rifle penetration help is incomplete.");

            string scatterText = FirearmPenetrationPresentation.Describe(
                FirearmDefinitions.CreateEarlyBlunderbuss());
            Assertions.True(scatterText.Contains("Attacks with a lead ball") &&
                scatterText.Contains("10 ft.") &&
                !scatterText.Contains("Scatter Shot"),
                "Blunderbuss penetration must stay scoped to lead-ball direct fire.");

            string log = FirearmArmorClassPresentation.Format(pistol,
                20d * FirearmArmorClassService.MetersPerFoot, 20d, true,
                "touch-ac-first-range-increment");
            Assertions.True(log.Contains("20 ft.") &&
                log.Contains("Touch AC"),
                "Player-facing firearm AC resolution message is incomplete.");
        }

        private static void ArmorClassBlunderbussFirstIncrementTouch()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                true,
                1,
                FirearmDefinitions.CreateEarlyBlunderbuss(),
                2d,
                20,
                12,
                20,
                false);
            Assertions.True(decision.UsesTouchArmorClass,
                "An ordinary Blunderbuss bullet inside its first increment must use touch AC.");
            Assertions.Equal("touch-ac-first-range-increment", decision.Reason,
                "Blunderbuss first-increment reason mismatch.");
        }

        private static void ArmorClassInvalidDistanceFailsClosed()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                true,
                1,
                EarlyMusket(),
                double.NaN,
                20,
                12,
                20,
                false);
            Assertions.False(decision.UsesTouchArmorClass, "An invalid distance must retain ordinary AC.");
            Assertions.Equal("invalid-range-input", decision.Reason, "Invalid-distance reason mismatch.");
        }

        private static void ArmorClassNegativeDistanceFailsClosed()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                true,
                1,
                EarlyMusket(),
                -0.01d,
                20,
                12,
                20,
                false);
            Assertions.False(decision.UsesTouchArmorClass, "A negative distance must retain ordinary AC.");
            Assertions.Equal("invalid-range-input", decision.Reason, "Negative-distance reason mismatch.");
        }

        private static void ArmorClassInfiniteDistanceFailsClosed()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                true,
                1,
                EarlyMusket(),
                double.PositiveInfinity,
                20,
                12,
                20,
                false);
            Assertions.False(decision.UsesTouchArmorClass, "An infinite distance must retain ordinary AC.");
            Assertions.Equal("invalid-range-input", decision.Reason, "Infinite-distance reason mismatch.");
        }

        private static void ArmorClassOverflowFailsClosed()
        {
            FirearmArmorClassDecision decision = SelectArmorClass(
                true,
                1,
                EarlyMusket(),
                2d,
                int.MinValue,
                int.MaxValue,
                0,
                false);
            Assertions.False(decision.UsesTouchArmorClass, "An overflowing AC delta must fail closed.");
            Assertions.Equal("armor-class-overflow", decision.Reason, "Overflow reason mismatch.");
        }

        private static void ArmorClassAccessReadsParticipants()
        {
            FakeUnit initiator = new FakeUnit(20, 12, 5d);
            FakeUnit target = new FakeUnit(18, 11, 5d);
            var rule = new FakeRuleCalculateAcProperty(initiator, target, 18);
            object actualInitiator;
            object actualTarget;
            Assertions.True(
                KingmakerArmorClassAccess.TryReadParticipants(rule, out actualInitiator, out actualTarget),
                "Participants were not resolved.");
            Assertions.True(ReferenceEquals(initiator, actualInitiator), "Initiator mismatch.");
            Assertions.True(ReferenceEquals(target, actualTarget), "Target mismatch.");
        }

        private static void ArmorClassAccessReadsDistance()
        {
            FakeUnit initiator = new FakeUnit(20, 12, 7.25d);
            FakeUnit target = new FakeUnit(18, 11, 0d);
            double distance;
            Assertions.True(
                KingmakerArmorClassAccess.TryReadDistanceMeters(initiator, target, out distance),
                "DistanceTo was not invoked.");
            Assertions.Equal(7.25d, distance, "Distance mismatch.");
        }

        private static void ArmorClassAccessReadsValues()
        {
            FakeUnit target = new FakeUnit(23, 14, 0d);
            int ordinary;
            int touch;
            Assertions.True(
                KingmakerArmorClassAccess.TryReadTargetArmorClasses(target, out ordinary, out touch),
                "Ordinary and touch AC were not resolved.");
            Assertions.Equal(23, ordinary, "Ordinary AC mismatch.");
            Assertions.Equal(14, touch, "Touch AC mismatch.");
        }

        private static void ArmorClassAccessWritesPrivateProperty()
        {
            FakeUnit unit = new FakeUnit(20, 12, 0d);
            var rule = new FakeRuleCalculateAcProperty(unit, unit, 20);
            int before;
            string member;
            Assertions.True(
                KingmakerArmorClassAccess.TryReadTargetArmorClass(rule, out before, out member),
                "Private-set TargetAC property was not readable.");
            Assertions.Equal(20, before, "Initial property AC mismatch.");
            Assertions.True(
                KingmakerArmorClassAccess.TryWriteTargetArmorClass(rule, 12, out member),
                "Private-set TargetAC property was not writable.");
            Assertions.Equal(12, rule.ReadTargetArmorClass(), "Private-set TargetAC property did not change.");
        }

        private static void ArmorClassAccessWritesField()
        {
            FakeUnit unit = new FakeUnit(20, 12, 0d);
            var rule = new FakeRuleCalculateAcField(unit, unit, 20);
            string member;
            Assertions.True(
                KingmakerArmorClassAccess.TryWriteTargetArmorClass(rule, 12, out member),
                "TargetAC field was not writable.");
            Assertions.Equal(12, rule.TargetAC, "TargetAC field did not change.");
        }

        private static void ArmorClassAccessRejectsAmbiguousTargetAc()
        {
            FakeUnit unit = new FakeUnit(20, 12, 0d);
            var rule = new FakeRuleCalculateAcAmbiguous(unit, unit, 20);
            int value;
            string member;
            Assertions.False(
                KingmakerArmorClassAccess.TryReadTargetArmorClass(rule, out value, out member),
                "Two writable TargetAC candidates must be rejected.");
            Assertions.Equal(20, rule.ReadBaseTargetArmorClass(), "Ambiguous base property changed unexpectedly.");
        }

        private static FirearmArmorClassDecision SelectArmorClass(
            bool isExactFirearm,
            int markerCount,
            FirearmDefinition definition,
            double distanceMeters,
            int ordinaryArmorClass,
            int touchArmorClass,
            int currentTargetArmorClass,
            bool alreadyApplied)
        {
            return SelectArmorClass(isExactFirearm, markerCount, definition,
                distanceMeters, ordinaryArmorClass, touchArmorClass,
                currentTargetArmorClass, alreadyApplied, false);
        }

        private static FirearmArmorClassDecision SelectArmorClass(
            bool isExactFirearm,
            int markerCount,
            FirearmDefinition definition,
            double distanceMeters,
            int ordinaryArmorClass,
            int touchArmorClass,
            int currentTargetArmorClass,
            bool alreadyApplied,
            bool deadeyeAuthorized)
        {
            return FirearmArmorClassService.Select(
                new FirearmArmorClassRequest(
                    isExactFirearm,
                    markerCount,
                    definition,
                    distanceMeters,
                    ordinaryArmorClass,
                    touchArmorClass,
                    currentTargetArmorClass,
                    alreadyApplied,
                    deadeyeAuthorized));
        }

        private static CombatTraceCorrelator NewCorrelator()
        {
            long next = 0L;
            return new CombatTraceCorrelator(() => ++next);
        }

        private static CombatTraceObservation Observation(
            CombatTraceStage stage,
            CombatTracePhase phase,
            int eventIdentity,
            int? parentEventIdentity,
            bool exactFirearm,
            int markerCount)
        {
            return new CombatTraceObservation(
                stage,
                phase,
                eventIdentity,
                parentEventIdentity,
                exactFirearm,
                markerCount,
                new Dictionary<string, string>
                {
                    { "weapon", exactFirearm ? "Test Musket" : "<unavailable>" },
                    { "weaponType", exactFirearm ? "KMG_TestMusket_WeaponType" : "<unavailable>" },
                    { "firearmDefinition", exactFirearm ? EarlyMusket().ToString() : "<unavailable>" }
                });
        }

        private static FirearmDefinition NewDefinition(
            FirearmEra era,
            FirearmKind kind,
            int capacity,
            int range,
            int misfire,
            ReloadProfile reload,
            bool scatter,
            int misfireBurstRadiusFeet = 5)
        {
            return new FirearmDefinition(
                era,
                kind,
                capacity,
                range,
                misfire,
                misfireBurstRadiusFeet,
                reload,
                scatter);
        }

        private static FirearmExplosionTargetCandidate ExplosionCandidate(
            object unit,
            string stableIdentity,
            string displayName,
            float distanceMeters,
            bool isExactWielder)
        {
            return new FirearmExplosionTargetCandidate(
                unit,
                stableIdentity,
                displayName,
                distanceMeters,
                isExactWielder);
        }

        private static FirearmExplosionTargetResult NewExplosionTargetResult(
            int naturalRoll,
            float distanceMeters)
        {
            return new FirearmExplosionTargetResult(
                "Ally",
                "unit-1",
                distanceMeters,
                false,
                naturalRoll,
                12,
                false,
                false,
                8,
                8,
                8,
                20,
                12);
        }

        private class ReflectionBase
        {
            private readonly string _hidden = "secret";

            internal string ReadHiddenForCompiler()
            {
                return _hidden;
            }
        }

        private static void EvidenceCatalogCount()
        {
            Assertions.Equal(35, PersistenceMatrixCatalog.All.Count, "The persistence matrix must contain all 35 rows.");
        }

        private static void EvidenceCatalogSeverityCounts()
        {
            Assertions.Equal(
                30,
                PersistenceMatrixCatalog.All.Count(step => step.Severity == PersistenceEvidenceSeverity.Critical),
                "The persistence matrix must contain 30 Critical rows.");
            Assertions.Equal(
                5,
                PersistenceMatrixCatalog.All.Count(step => step.Severity == PersistenceEvidenceSeverity.High),
                "The persistence matrix must contain 5 High rows.");
        }

        private static void EvidenceCatalogOrder()
        {
            for (int index = 0; index < PersistenceMatrixCatalog.All.Count; index++)
            {
                Assertions.Equal(
                    string.Format(System.Globalization.CultureInfo.InvariantCulture, "I{0:D2}", index + 1),
                    PersistenceMatrixCatalog.All[index].Id,
                    "Persistence-matrix rows must retain deterministic numeric order.");
            }
        }

        private static void EvidenceCatalogUniqueIds()
        {
            Assertions.Equal(
                PersistenceMatrixCatalog.All.Count,
                PersistenceMatrixCatalog.All.Select(step => step.Id).Distinct(StringComparer.Ordinal).Count(),
                "Persistence-matrix row IDs must be unique.");
        }

        private static void EvidenceCatalogReproductionIds()
        {
            string[] expected = { "I03", "I10", "I11", "I13", "I15", "I19", "I23" };
            string[] actual = PersistenceMatrixCatalog.All
                .Where(step => step.RequiresReproduction)
                .Select(step => step.Id)
                .ToArray();
            Assertions.Equal(
                string.Join(",", expected),
                string.Join(",", actual),
                "Only the designated lifecycle rows should require independent reproduction.");
        }

        private static void EvidenceCatalogRequireKnown()
        {
            Assertions.Equal("I01", PersistenceMatrixCatalog.Require(" I01 ").Id, "Known row lookup should trim input.");
        }

        private static void EvidenceCatalogRequireUnknown()
        {
            Assertions.Throws<KeyNotFoundException>(
                () => PersistenceMatrixCatalog.Require("I99"),
                "Unknown persistence-matrix rows must fail closed.");
        }

        private static void EvidenceObservationValid()
        {
            PersistenceEvidenceObservation observation = Evidence("I01", PersistenceEvidenceStatus.Pass, 1, "run-001");
            Assertions.Equal(1L, observation.Sequence, "Observation sequence should be retained.");
            Assertions.Equal("I01", observation.StepId, "Observation row should be retained.");
            Assertions.Equal(PersistenceEvidenceStatus.Pass, observation.Status, "Observation status should be retained.");
        }

        private static void EvidenceObservationInvalidSequence()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => Evidence("I01", PersistenceEvidenceStatus.Pass, 0, "run-001"),
                "Observation sequence zero must be rejected.");
        }

        private static void EvidenceObservationUnknownStep()
        {
            Assertions.Throws<KeyNotFoundException>(
                () => Evidence("I99", PersistenceEvidenceStatus.Pass, 1, "run-001"),
                "Unknown observation rows must be rejected.");
        }

        private static void EvidenceObservationNonUtc()
        {
            Assertions.Throws<ArgumentException>(
                () => new PersistenceEvidenceObservation(
                    1,
                    "I01",
                    PersistenceEvidenceStatus.Pass,
                    "2026-07-13T08:00:00-04:00",
                    "run-001",
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    string.Empty),
                "Evidence timestamps with a nonzero offset must be rejected.");
        }

        private static void EvidenceObservationInvalidHash()
        {
            Assertions.Throws<ArgumentException>(
                () => new PersistenceEvidenceObservation(
                    1,
                    "I01",
                    PersistenceEvidenceStatus.Pass,
                    "2026-07-13T12:00:00Z",
                    "run-001",
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    "not-a-hash",
                    string.Empty),
                "Malformed save hashes must be rejected.");
        }

        private static void EvidenceObservationUppercaseHash()
        {
            string uppercase = new string('A', 64);
            PersistenceEvidenceObservation observation = new PersistenceEvidenceObservation(
                1,
                "I01",
                PersistenceEvidenceStatus.Pass,
                "2026-07-13T12:00:00Z",
                "run-001",
                string.Empty,
                string.Empty,
                string.Empty,
                uppercase,
                uppercase);
            Assertions.Equal(new string('a', 64), observation.SaveBeforeSha256, "Hashes should be canonicalized to lowercase.");
            Assertions.Equal(new string('a', 64), observation.SaveAfterSha256, "Hashes should be canonicalized to lowercase.");
        }

        private static void EvidenceEvaluationEmpty()
        {
            PersistenceEvidenceEvaluation evaluation = PersistenceEvidenceEvaluator.Evaluate(
                Enumerable.Empty<PersistenceEvidenceObservation>());
            Assertions.Equal(PersistenceGateDecision.NoGoIncomplete, evaluation.Decision, "An empty evidence set cannot open the gate.");
            Assertions.Equal(30, evaluation.CriticalIncomplete, "All Critical rows should remain incomplete.");
        }

        private static void EvidenceEvaluationCriticalFail()
        {
            PersistenceEvidenceEvaluation evaluation = PersistenceEvidenceEvaluator.Evaluate(
                new[] { Evidence("I01", PersistenceEvidenceStatus.Fail, 1, "run-001") });
            Assertions.Equal(PersistenceGateDecision.NoGoFailed, evaluation.Decision, "A Critical failure must close the gate as failed.");
            Assertions.Equal(1, evaluation.CriticalFailed, "One Critical failure should be counted.");
        }

        private static void EvidenceEvaluationBlocked()
        {
            PersistenceEvidenceEvaluation evaluation = PersistenceEvidenceEvaluator.Evaluate(
                new[] { Evidence("I01", PersistenceEvidenceStatus.Blocked, 1, "run-001") });
            Assertions.Equal(PersistenceGateDecision.NoGoIncomplete, evaluation.Decision, "A blocked Critical row remains incomplete.");
            Assertions.True(evaluation.BlockingStepIds.Contains("I01"), "The blocked row should be reported as a blocker.");
        }

        private static void EvidenceEvaluationSinglePassIncomplete()
        {
            PersistenceEvidenceEvaluation evaluation = PersistenceEvidenceEvaluator.Evaluate(
                CompleteCriticalEvidence(includeSecondReproductionRun: false, includeHighFailure: false));
            Assertions.Equal(PersistenceGateDecision.NoGoIncomplete, evaluation.Decision, "One pass cannot satisfy reproduction rows.");
            Assertions.Equal(7, evaluation.CriticalIncomplete, "All seven reproduction rows should remain incomplete.");
        }

        private static void EvidenceEvaluationReproducedGo()
        {
            PersistenceEvidenceEvaluation evaluation = PersistenceEvidenceEvaluator.Evaluate(
                CompleteCriticalEvidence(includeSecondReproductionRun: true, includeHighFailure: false));
            Assertions.Equal(PersistenceGateDecision.Go, evaluation.Decision, "All Critical rows plus reproduced rows should open the gate.");
            Assertions.Equal(30, evaluation.CriticalPassed, "All Critical rows should pass.");
        }

        private static void EvidenceEvaluationHighFailWarning()
        {
            PersistenceEvidenceEvaluation evaluation = PersistenceEvidenceEvaluator.Evaluate(
                CompleteCriticalEvidence(includeSecondReproductionRun: true, includeHighFailure: true));
            Assertions.Equal(PersistenceGateDecision.Go, evaluation.Decision, "A High-severity failure should warn without closing the gate.");
            Assertions.Equal(1, evaluation.HighFailed, "The High-severity failure should be counted.");
            Assertions.True(evaluation.Warnings.Any(value => value.StartsWith("I31", StringComparison.Ordinal)), "The High-severity failure should be identified.");
        }

        private static void EvidenceEvaluationLatestFail()
        {
            List<PersistenceEvidenceObservation> observations = CompleteCriticalEvidence(true, false);
            long next = observations.Max(item => item.Sequence) + 1;
            observations.Add(Evidence("I01", PersistenceEvidenceStatus.Fail, next, "run-003"));
            PersistenceEvidenceEvaluation evaluation = PersistenceEvidenceEvaluator.Evaluate(observations);
            Assertions.Equal(PersistenceGateDecision.NoGoFailed, evaluation.Decision, "The latest Critical result should control current status.");
        }

        private static void EvidenceEvaluationSameRunNotReproduced()
        {
            List<PersistenceEvidenceObservation> observations = CompleteCriticalEvidence(false, false);
            long next = observations.Max(item => item.Sequence) + 1;
            foreach (PersistenceMatrixStepDefinition step in PersistenceMatrixCatalog.All.Where(item => item.RequiresReproduction))
            {
                observations.Add(Evidence(step.Id, PersistenceEvidenceStatus.Pass, next++, "run-001"));
            }

            PersistenceEvidenceEvaluation evaluation = PersistenceEvidenceEvaluator.Evaluate(observations);
            Assertions.Equal(PersistenceGateDecision.NoGoIncomplete, evaluation.Decision, "Repeated passes in one run do not satisfy independent reproduction.");
            Assertions.Equal(7, evaluation.CriticalIncomplete, "All reproduction rows should still require another run ID.");
        }

        private static void EvidenceEvaluationNullObservation()
        {
            Assertions.Throws<ArgumentException>(
                () => PersistenceEvidenceEvaluator.Evaluate(new PersistenceEvidenceObservation[] { null }),
                "Null evidence entries must be rejected.");
        }

        private static void EvidenceEvaluationDuplicateSequence()
        {
            Assertions.Throws<InvalidOperationException>(
                () => PersistenceEvidenceEvaluator.Evaluate(new[]
                {
                    Evidence("I01", PersistenceEvidenceStatus.Pass, 1, "run-001"),
                    Evidence("I02", PersistenceEvidenceStatus.Pass, 1, "run-001")
                }),
                "Evidence sequence numbers must be globally unique.");
        }

        private static void EvidenceEvaluationFormat()
        {
            string text = PersistenceEvidenceEvaluator.Evaluate(
                Enumerable.Empty<PersistenceEvidenceObservation>()).ToString();
            Assertions.True(text.Contains("decision=NoGoIncomplete"), "Evaluation formatting should expose the decision.");
            Assertions.True(text.Contains("criticalIncomplete=30"), "Evaluation formatting should expose incomplete Critical rows.");
        }

        private static void PreflightProbeNegativeBootstrapCount()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new PersistenceRuntimePreflightProbeData(
                    true, true, -2, 8, 8, string.Empty,
                    true, 1, true, "System.Guid", string.Empty),
                "Bootstrap counts below the unavailable sentinel must be rejected.");
        }

        private static void PreflightProbeNegativeBlueprintCount()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new PersistenceRuntimePreflightProbeData(
                    true, true, 1, -2, 8, string.Empty,
                    true, 1, true, "System.Guid", string.Empty),
                "Blueprint counts below the unavailable sentinel must be rejected.");
        }

        private static void PreflightProbeInvalidExpectedCount()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new PersistenceRuntimePreflightProbeData(
                    true, true, 1, 8, 0, string.Empty,
                    true, 1, true, "System.Guid", string.Empty),
                "The preflight must require a positive expected blueprint count.");
        }

        private static void PreflightProbeNegativeIdentityCount()
        {
            Assertions.Throws<ArgumentOutOfRangeException>(
                () => new PersistenceRuntimePreflightProbeData(
                    true, true, 1, 8, 8, string.Empty,
                    true, -2, true, "System.Guid", string.Empty),
                "Identity counts below the unavailable sentinel must be rejected.");
        }

        private static void PreflightCheckOnlyI01I02()
        {
            Assertions.Throws<ArgumentException>(
                () => new PersistenceRuntimePreflightCheck(
                    "I03",
                    PersistenceEvidenceStatus.Pass,
                    "not eligible"),
                "Only the trusted I01/I02 checks may bypass manual snapshots.");
        }

        private static void PreflightReportOrderRequired()
        {
            Assertions.Throws<ArgumentException>(
                () => new PersistenceRuntimePreflightReport(new[]
                {
                    new PersistenceRuntimePreflightCheck("I02", PersistenceEvidenceStatus.Pass, "identity"),
                    new PersistenceRuntimePreflightCheck("I01", PersistenceEvidenceStatus.Pass, "bootstrap")
                }),
                "Preflight reports must retain deterministic I01/I02 order.");
        }

        private static void PreflightReportAllPassed()
        {
            PersistenceRuntimePreflightReport report = PersistenceRuntimePreflightEvaluator.Evaluate(
                PreflightProbe());
            Assertions.True(report.AllPassed, "A valid bootstrap and identity contract should pass both checks.");
            Assertions.Equal(2, report.Checks.Count, "The preflight report should contain exactly two checks.");
        }

        private static void PreflightReportRequire()
        {
            PersistenceRuntimePreflightReport report = PersistenceRuntimePreflightEvaluator.Evaluate(
                PreflightProbe());
            Assertions.Equal(PersistenceEvidenceStatus.Pass, report.Require("I01").Status, "I01 should be addressable.");
            Assertions.Throws<KeyNotFoundException>(
                () => report.Require("I03"),
                "Unknown preflight rows must be rejected.");
        }

        private static void PreflightEvaluatePassGuid()
        {
            PersistenceRuntimePreflightReport report = PersistenceRuntimePreflightEvaluator.Evaluate(
                PreflightProbe(identityType: "System.Guid"));
            Assertions.Equal(PersistenceEvidenceStatus.Pass, report.Require("I01").Status, "I01 should pass.");
            Assertions.Equal(PersistenceEvidenceStatus.Pass, report.Require("I02").Status, "Guid UniqueId should pass.");
        }

        private static void PreflightEvaluatePassString()
        {
            PersistenceRuntimePreflightReport report = PersistenceRuntimePreflightEvaluator.Evaluate(
                PreflightProbe(identityType: "System.String"));
            Assertions.Equal(PersistenceEvidenceStatus.Pass, report.Require("I02").Status, "String UniqueId should pass.");
        }

        private static void PreflightEvaluateBootstrapBlocked()
        {
            PersistenceRuntimePreflightReport report = PersistenceRuntimePreflightEvaluator.Evaluate(
                PreflightProbe(
                    bootstrapInspectionSucceeded: false,
                    bootstrapInitializationCount: -1,
                    registeredBlueprintCount: -1));
            Assertions.Equal(PersistenceEvidenceStatus.Blocked, report.Require("I01").Status, "Unavailable bootstrap inspection should block I01.");
        }

        private static void PreflightEvaluateBootstrapNotInitialized()
        {
            PersistenceRuntimePreflightReport report = PersistenceRuntimePreflightEvaluator.Evaluate(
                PreflightProbe(bootstrapInitialized: false));
            Assertions.Equal(PersistenceEvidenceStatus.Fail, report.Require("I01").Status, "A completed inspection with no initialization should fail I01.");
        }

        private static void PreflightEvaluateBootstrapDuplicateInitialization()
        {
            PersistenceRuntimePreflightReport report = PersistenceRuntimePreflightEvaluator.Evaluate(
                PreflightProbe(bootstrapInitializationCount: 2));
            Assertions.Equal(PersistenceEvidenceStatus.Fail, report.Require("I01").Status, "Multiple initializations should fail I01.");
        }

        private static void PreflightEvaluateBootstrapCountMismatch()
        {
            PersistenceRuntimePreflightReport report = PersistenceRuntimePreflightEvaluator.Evaluate(
                PreflightProbe(registeredBlueprintCount: 7));
            Assertions.Equal(PersistenceEvidenceStatus.Fail, report.Require("I01").Status, "A registration-count mismatch should fail I01.");
        }

        private static void PreflightEvaluateIdentityBlocked()
        {
            PersistenceRuntimePreflightReport report = PersistenceRuntimePreflightEvaluator.Evaluate(
                PreflightProbe(identityInspectionSucceeded: false, identityMemberCount: -1));
            Assertions.Equal(PersistenceEvidenceStatus.Blocked, report.Require("I02").Status, "Unavailable identity inspection should block I02.");
        }

        private static void PreflightEvaluateIdentityMissing()
        {
            PersistenceRuntimePreflightReport report = PersistenceRuntimePreflightEvaluator.Evaluate(
                PreflightProbe(identityMemberCount: 0, identityReadable: false, identityType: string.Empty));
            Assertions.Equal(PersistenceEvidenceStatus.Fail, report.Require("I02").Status, "A missing UniqueId should fail I02.");
        }

        private static void PreflightEvaluateIdentityDuplicate()
        {
            PersistenceRuntimePreflightReport report = PersistenceRuntimePreflightEvaluator.Evaluate(
                PreflightProbe(identityMemberCount: 2));
            Assertions.Equal(PersistenceEvidenceStatus.Fail, report.Require("I02").Status, "Duplicate UniqueId members should fail I02.");
        }

        private static void PreflightEvaluateIdentityUnreadable()
        {
            PersistenceRuntimePreflightReport report = PersistenceRuntimePreflightEvaluator.Evaluate(
                PreflightProbe(identityReadable: false));
            Assertions.Equal(PersistenceEvidenceStatus.Fail, report.Require("I02").Status, "An unreadable UniqueId should fail I02.");
        }

        private static void PreflightEvaluateIdentityUnsupportedType()
        {
            PersistenceRuntimePreflightReport report = PersistenceRuntimePreflightEvaluator.Evaluate(
                PreflightProbe(identityType: "System.Int32"));
            Assertions.Equal(PersistenceEvidenceStatus.Fail, report.Require("I02").Status, "An unsupported UniqueId type should fail I02.");
        }

        private static void PreflightFormat()
        {
            string text = PersistenceRuntimePreflightEvaluator.Evaluate(PreflightProbe()).ToString();
            Assertions.True(text.StartsWith("I01=Pass[", StringComparison.Ordinal), "Preflight formatting should begin with I01.");
            Assertions.True(text.Contains(" | I02=Pass["), "Preflight formatting should include I02 second.");
        }

        private static PersistenceRuntimePreflightProbeData PreflightProbe(
            bool bootstrapInspectionSucceeded = true,
            bool bootstrapInitialized = true,
            int bootstrapInitializationCount = 1,
            int registeredBlueprintCount = 8,
            bool identityInspectionSucceeded = true,
            int identityMemberCount = 1,
            bool identityReadable = true,
            string identityType = "System.Guid")
        {
            return new PersistenceRuntimePreflightProbeData(
                bootstrapInspectionSucceeded,
                bootstrapInitialized,
                bootstrapInitializationCount,
                registeredBlueprintCount,
                8,
                "observations=1",
                identityInspectionSucceeded,
                identityMemberCount,
                identityReadable,
                identityType,
                "member=Kingmaker.Items.ItemEntity.UniqueId");
        }

        private static PersistenceEvidenceObservation Evidence(
            string stepId,
            PersistenceEvidenceStatus status,
            long sequence,
            string runId)
        {
            return new PersistenceEvidenceObservation(
                sequence,
                stepId,
                status,
                "2026-07-13T12:00:00Z",
                runId,
                string.Empty,
                "before",
                "after",
                string.Empty,
                string.Empty);
        }

        private static List<PersistenceEvidenceObservation> CompleteCriticalEvidence(
            bool includeSecondReproductionRun,
            bool includeHighFailure)
        {
            var observations = new List<PersistenceEvidenceObservation>();
            long sequence = 1;
            foreach (PersistenceMatrixStepDefinition step in PersistenceMatrixCatalog.All
                .Where(item => item.Severity == PersistenceEvidenceSeverity.Critical))
            {
                observations.Add(Evidence(step.Id, PersistenceEvidenceStatus.Pass, sequence++, "run-001"));
            }

            if (includeSecondReproductionRun)
            {
                foreach (PersistenceMatrixStepDefinition step in PersistenceMatrixCatalog.All.Where(item => item.RequiresReproduction))
                {
                    observations.Add(Evidence(step.Id, PersistenceEvidenceStatus.Pass, sequence++, "run-002"));
                }
            }

            if (includeHighFailure)
            {
                observations.Add(Evidence("I31", PersistenceEvidenceStatus.Fail, sequence, "run-001"));
            }

            return observations;
        }

        private sealed class ReflectionDerived : ReflectionBase
        {
        }

        private static class ReflectionStatic
        {
            internal static string Instance
            {
                get { return "singleton"; }
            }
        }

        private sealed class ReflectionNullableMembers
        {
            internal string First
            {
                get { return null; }
            }

            internal string Second
            {
                get { return "ready"; }
            }
        }

        private sealed class ReflectionRoot
        {
            internal ReflectionRoot()
            {
                Child = new ReflectionChild();
            }

            internal ReflectionChild Child { get; private set; }
        }

        private sealed class ReflectionChild
        {
            internal int Value
            {
                get { return 17; }
            }
        }

        private sealed class ReflectionMethods
        {
            internal int InvocationCount { get; private set; }

            private string Apply(string value, int count)
            {
                InvocationCount++;
                return value + ":" + count;
            }

            private string Optional(string value, int count = 4)
            {
                InvocationCount++;
                return value + ":" + count;
            }

            private string Contextual(string value, object context)
            {
                InvocationCount++;
                return value + ":" + (context == null ? "none" : "set");
            }

            private string RequiredFlag(string value, bool flag)
            {
                InvocationCount++;
                return value + ":" + flag;
            }
        }


        private sealed class FakeUnit
        {
            private readonly double _distanceMeters;

            internal FakeUnit(int ordinaryArmorClass, int touchArmorClass, double distanceMeters)
            {
                Stats = new FakeStats(ordinaryArmorClass, touchArmorClass);
                _distanceMeters = distanceMeters;
            }

            internal FakeStats Stats { get; private set; }

            private double DistanceTo(FakeUnit target)
            {
                if (target == null)
                {
                    throw new ArgumentNullException("target");
                }

                return _distanceMeters;
            }
        }

        private sealed class FakeStats
        {
            internal FakeStats(int ordinaryArmorClass, int touchArmorClass)
            {
                AC = new FakeArmorClass(ordinaryArmorClass, touchArmorClass);
            }

            internal FakeArmorClass AC { get; private set; }
        }

        private sealed class FakeArmorClass
        {
            internal FakeArmorClass(int ordinaryArmorClass, int touchArmorClass)
            {
                ModifiedValue = ordinaryArmorClass;
                Touch = touchArmorClass;
            }

            internal int ModifiedValue { get; private set; }

            internal int Touch { get; private set; }
        }

        private sealed class FakeRuleCalculateAcProperty
        {
            internal FakeRuleCalculateAcProperty(FakeUnit initiator, FakeUnit target, int targetArmorClass)
            {
                Initiator = initiator;
                Target = target;
                TargetAC = targetArmorClass;
            }

            internal FakeUnit Initiator { get; private set; }

            internal FakeUnit Target { get; private set; }

            internal int TargetAC { get; private set; }

            internal int ReadTargetArmorClass()
            {
                return TargetAC;
            }
        }

        private sealed class FakeRuleCalculateAcField
        {
            internal FakeRuleCalculateAcField(FakeUnit initiator, FakeUnit target, int targetArmorClass)
            {
                Initiator = initiator;
                Target = target;
                TargetAC = targetArmorClass;
            }

            internal readonly FakeUnit Initiator;
            internal readonly FakeUnit Target;
            internal int TargetAC;
        }

        private class FakeRuleCalculateAcBase
        {
            internal FakeRuleCalculateAcBase(int targetArmorClass)
            {
                TargetAC = targetArmorClass;
            }

            internal int TargetAC { get; set; }

            internal int ReadBaseTargetArmorClass()
            {
                return TargetAC;
            }
        }

        private sealed class FakeRuleCalculateAcAmbiguous : FakeRuleCalculateAcBase
        {
            internal FakeRuleCalculateAcAmbiguous(FakeUnit initiator, FakeUnit target, int targetArmorClass)
                : base(targetArmorClass)
            {
                Initiator = initiator;
                Target = target;
                TargetAC = targetArmorClass;
            }

            internal FakeUnit Initiator { get; private set; }

            internal FakeUnit Target { get; private set; }

            internal new int TargetAC { get; set; }
        }

        private sealed class FakeFirearmItemIdentityProvider : IFirearmItemIdentityProvider
        {
            private readonly Dictionary<object, FirearmItemId> _identities =
                new Dictionary<object, FirearmItemId>(ReferenceIdentityComparer.Instance);
            private readonly Dictionary<object, string> _rejections =
                new Dictionary<object, string>(ReferenceIdentityComparer.Instance);
            private readonly HashSet<object> _nullIdentities =
                new HashSet<object>(ReferenceIdentityComparer.Instance);

            internal int CallCount { get; private set; }

            internal void Register(object item, FirearmItemId identity)
            {
                _identities[item] = identity;
            }

            internal void RegisterNull(object item)
            {
                _nullIdentities.Add(item);
            }

            internal void Reject(object item, string reason)
            {
                _rejections[item] = reason;
            }

            public bool TryGetIdentity(
                object itemInstance,
                out FirearmItemId identity,
                out string rejectionReason)
            {
                CallCount++;
                if (_nullIdentities.Contains(itemInstance))
                {
                    identity = null;
                    rejectionReason = null;
                    return true;
                }

                if (_identities.TryGetValue(itemInstance, out identity))
                {
                    rejectionReason = null;
                    return true;
                }

                if (!_rejections.TryGetValue(itemInstance, out rejectionReason))
                {
                    rejectionReason = "unregistered synthetic item identity";
                }

                identity = null;
                return false;
            }
        }

        private sealed class FakeFirearmStateIdentityRecordStore : IFirearmStateIdentityRecordStore
        {
            private readonly Dictionary<string, FirearmStateData> _records =
                new Dictionary<string, FirearmStateData>(StringComparer.Ordinal);

            internal int ReplaceCount { get; private set; }

            public int RecordCount
            {
                get { return _records.Count; }
            }

            public bool TryRead(FirearmItemId itemId, out FirearmStateData data)
            {
                FirearmStateData stored;
                if (!_records.TryGetValue(itemId.Value, out stored))
                {
                    data = null;
                    return false;
                }

                data = FirearmStateDataUtility.Clone(stored);
                return true;
            }

            public void Replace(
                FirearmItemId itemId,
                FirearmStateData expectedData,
                FirearmStateData targetData)
            {
                FirearmStateData current;
                _records.TryGetValue(itemId.Value, out current);
                if (!FirearmStateDataUtility.AreEqual(current, expectedData))
                {
                    throw new InvalidOperationException("Expected identity record mismatch.");
                }

                ReplaceCount++;
                if (targetData == null)
                {
                    _records.Remove(itemId.Value);
                }
                else
                {
                    _records[itemId.Value] = FirearmStateDataUtility.Clone(targetData);
                }
            }

            public bool Remove(FirearmItemId itemId)
            {
                return _records.Remove(itemId.Value);
            }
        }

        private sealed class FakeFirearmStateVaultStore : IFirearmStateVaultStore
        {
            private readonly Dictionary<object, FirearmStateData> _records =
                new Dictionary<object, FirearmStateData>(ReferenceIdentityComparer.Instance);

            internal bool ThrowOnReplace { get; set; }

            internal bool ThrowOnRemove { get; set; }

            internal bool CorruptWrites { get; set; }

            internal Action<object> BeforeReplace { get; set; }

            internal int ReplaceCount { get; private set; }

            internal int RemoveCount { get; private set; }

            public int RecordCount
            {
                get { return _records.Count; }
            }

            public bool TryRead(object itemInstance, out FirearmStateData data)
            {
                FirearmStateData stored;
                if (!_records.TryGetValue(itemInstance, out stored))
                {
                    data = null;
                    return false;
                }

                data = FirearmStateDataUtility.Clone(stored);
                return true;
            }

            public void Replace(
                object itemInstance,
                FirearmStateData expectedData,
                FirearmStateData targetData)
            {
                Action<object> before = BeforeReplace;
                BeforeReplace = null;
                if (before != null)
                {
                    before(itemInstance);
                }

                FirearmStateData current;
                _records.TryGetValue(itemInstance, out current);
                if (!FirearmStateDataUtility.AreEqual(current, expectedData))
                {
                    throw new InvalidOperationException("Expected vault data mismatch.");
                }

                ReplaceCount++;
                if (ThrowOnReplace)
                {
                    throw new InvalidOperationException("Synthetic vault replacement failure.");
                }

                if (targetData == null)
                {
                    _records.Remove(itemInstance);
                    return;
                }

                _records[itemInstance] = CorruptWrites
                    ? FirearmStateCodec.ToData(TokenBrokenEmpty())
                    : FirearmStateDataUtility.Clone(targetData);
            }

            public bool Remove(object itemInstance)
            {
                if (ThrowOnRemove)
                {
                    throw new InvalidOperationException("Synthetic vault removal failure.");
                }

                bool removed = _records.Remove(itemInstance);
                if (removed)
                {
                    RemoveCount++;
                }

                return removed;
            }

            internal void Seed(object itemInstance, FirearmStateData data)
            {
                if (data == null)
                {
                    _records.Remove(itemInstance);
                }
                else
                {
                    _records[itemInstance] = FirearmStateDataUtility.Clone(data);
                }
            }
        }

        private sealed class FakeFirearmStateTokenStore : IFirearmStateTokenStore
        {
            private readonly Dictionary<object, List<string>> _tokens =
                new Dictionary<object, List<string>>(ReferenceIdentityComparer.Instance);

            internal bool ThrowOnReplace { get; set; }

            internal bool CorruptWrites { get; set; }

            internal bool ThrowOnClear { get; set; }

            internal Action<object> BeforeReplace { get; set; }

            internal int ReplaceCount { get; private set; }

            internal int ClearCount { get; private set; }

            public IReadOnlyList<string> ReadTokenIds(object itemInstance)
            {
                List<string> values;
                if (!_tokens.TryGetValue(itemInstance, out values))
                {
                    return Array.Empty<string>();
                }

                return values.ToArray();
            }

            public void ReplaceToken(
                object itemInstance,
                string expectedCurrentTokenId,
                string targetTokenId)
            {
                Action<object> before = BeforeReplace;
                BeforeReplace = null;
                if (before != null)
                {
                    before(itemInstance);
                }

                string current = Single(itemInstance);
                if (!string.Equals(current, expectedCurrentTokenId, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("Expected token mismatch.");
                }

                ReplaceCount++;
                if (ThrowOnReplace)
                {
                    throw new InvalidOperationException("Synthetic replacement failure.");
                }

                if (CorruptWrites)
                {
                    Seed(itemInstance, "kmg.state.v99.corrupt");
                    return;
                }

                if (targetTokenId == null)
                {
                    _tokens.Remove(itemInstance);
                }
                else
                {
                    Seed(itemInstance, targetTokenId);
                }
            }

            public bool ClearTokens(object itemInstance)
            {
                if (ThrowOnClear)
                {
                    throw new InvalidOperationException("Synthetic token-clear failure.");
                }

                bool removed = _tokens.Remove(itemInstance);
                if (removed)
                {
                    ClearCount++;
                }

                return removed;
            }

            internal void Seed(object itemInstance, params string[] tokenIds)
            {
                _tokens[itemInstance] = new List<string>(tokenIds ?? Array.Empty<string>());
            }

            internal string Single(object itemInstance)
            {
                IReadOnlyList<string> values = ReadTokenIds(itemInstance);
                if (values.Count == 0)
                {
                    return null;
                }

                if (values.Count != 1)
                {
                    throw new InvalidOperationException("Synthetic store contains multiple tokens.");
                }

                return values[0];
            }
        }

        private sealed class FakeFirearmReloadStateStore : IFirearmReloadStateStore
        {
            private FirearmState _state;

            internal FakeFirearmReloadStateStore(FirearmState state)
            {
                _state = state ?? throw new ArgumentNullException("state");
            }

            internal FirearmState State { get { return _state; } }
            internal int ReadCalls { get; private set; }
            internal int ReplaceCalls { get; private set; }
            internal int ThrowOnReplaceCall { get; set; }
            internal bool MutateBeforeReplaceFailure { get; set; }
            internal bool ThrowOnSecondReplace { get; set; }
            internal bool ReturnNullOnRead { get; set; }

            public FirearmState Read()
            {
                ReadCalls++;
                return ReturnNullOnRead ? null : _state;
            }

            public void Replace(FirearmState expectedCurrent, FirearmState replacement)
            {
                if (expectedCurrent == null)
                {
                    throw new ArgumentNullException("expectedCurrent");
                }

                if (replacement == null)
                {
                    throw new ArgumentNullException("replacement");
                }

                ReplaceCalls++;
                if (_state != expectedCurrent)
                {
                    throw new InvalidOperationException("Synthetic expected-current mismatch.");
                }

                bool shouldThrow = ReplaceCalls == ThrowOnReplaceCall ||
                    (ReplaceCalls == 2 && ThrowOnSecondReplace);
                if (shouldThrow && !MutateBeforeReplaceFailure)
                {
                    throw new InvalidOperationException("Synthetic state-replace failure.");
                }

                _state = replacement;
                if (shouldThrow)
                {
                    throw new InvalidOperationException("Synthetic post-mutation state-replace failure.");
                }
            }
        }

        private sealed class FakeRepairKitInventory : IRepairKitInventory
        {
            private int _kits;

            internal FakeRepairKitInventory(int kits)
            {
                if (kits < 0)
                {
                    throw new ArgumentOutOfRangeException("kits");
                }

                _kits = kits;
            }

            internal int Kits { get { return _kits; } }
            internal int CountCalls { get; private set; }
            internal int AddCalls { get; private set; }
            internal int RemoveCalls { get; private set; }
            internal int ThrowOnRemoveCall { get; set; }
            internal bool MutateBeforeRemoveFailure { get; set; }
            internal bool ThrowOnAdd { get; set; }
            internal bool ReportNegativeCount { get; set; }
            internal int RemoveSilentlyAfterReads { get; set; }

            public int Count()
            {
                CountCalls++;
                if (RemoveSilentlyAfterReads > 0 && CountCalls > RemoveSilentlyAfterReads)
                {
                    _kits = 0;
                }

                return ReportNegativeCount ? -1 : _kits;
            }

            public void Add(int amount)
            {
                ValidateAmount(amount);
                AddCalls++;
                if (ThrowOnAdd)
                {
                    throw new InvalidOperationException("Synthetic repair-kit add failure.");
                }

                checked { _kits += amount; }
            }

            public void Remove(int amount)
            {
                ValidateAmount(amount);
                RemoveCalls++;
                bool shouldThrow = ThrowOnRemoveCall > 0 && RemoveCalls == ThrowOnRemoveCall;
                if (shouldThrow && !MutateBeforeRemoveFailure)
                {
                    throw new InvalidOperationException("Synthetic repair-kit remove failure.");
                }

                if (_kits < amount)
                {
                    throw new InvalidOperationException("Synthetic repair-kit underflow.");
                }

                _kits -= amount;
                if (shouldThrow)
                {
                    throw new InvalidOperationException("Synthetic post-mutation repair-kit remove failure.");
                }
            }

            private static void ValidateAmount(int amount)
            {
                if (amount <= 0)
                {
                    throw new ArgumentOutOfRangeException("amount");
                }
            }
        }

        private sealed class FakeBasicAmmunitionInventory : IBasicAmmunitionInventory
        {
            private int _powder;
            private int _balls;

            internal FakeBasicAmmunitionInventory(int powder, int balls)
            {
                if (powder < 0 || balls < 0)
                {
                    throw new ArgumentOutOfRangeException(
                        "powder",
                        "Synthetic inventory counts must be nonnegative.");
                }

                _powder = powder;
                _balls = balls;
            }

            internal int Powder
            {
                get { return _powder; }
            }

            internal int Balls
            {
                get { return _balls; }
            }

            internal int RemoveCalls { get; private set; }

            internal int AddCalls { get; private set; }

            internal int ThrowOnRemoveCall { get; set; }

            internal bool MutateBeforeRemoveFailure { get; set; }

            internal bool ThrowOnAdd { get; set; }

            internal int ExtraPowderRemovedOnFirstRemove { get; set; }

            internal bool ReportNegativePowder { get; set; }

            public int Count(BasicAmmunitionComponent component)
            {
                switch (component)
                {
                    case BasicAmmunitionComponent.BlackPowderCharge:
                        return ReportNegativePowder ? -1 : _powder;
                    case BasicAmmunitionComponent.LeadBall:
                        return _balls;
                    default:
                        throw new ArgumentOutOfRangeException("component");
                }
            }

            public void Add(BasicAmmunitionComponent component, int amount)
            {
                ValidateAmount(amount);
                AddCalls++;
                if (ThrowOnAdd)
                {
                    throw new InvalidOperationException("Synthetic add failure.");
                }

                switch (component)
                {
                    case BasicAmmunitionComponent.BlackPowderCharge:
                        checked { _powder += amount; }
                        break;
                    case BasicAmmunitionComponent.LeadBall:
                        checked { _balls += amount; }
                        break;
                    default:
                        throw new ArgumentOutOfRangeException("component");
                }
            }

            public void Remove(BasicAmmunitionComponent component, int amount)
            {
                ValidateAmount(amount);
                RemoveCalls++;
                bool shouldThrow = ThrowOnRemoveCall > 0 &&
                    RemoveCalls == ThrowOnRemoveCall;
                if (shouldThrow && !MutateBeforeRemoveFailure)
                {
                    throw new InvalidOperationException("Synthetic remove failure.");
                }

                int actualAmount = amount;
                if (component == BasicAmmunitionComponent.BlackPowderCharge &&
                    RemoveCalls == 1 &&
                    ExtraPowderRemovedOnFirstRemove > 0)
                {
                    actualAmount = checked(actualAmount + ExtraPowderRemovedOnFirstRemove);
                }

                switch (component)
                {
                    case BasicAmmunitionComponent.BlackPowderCharge:
                        if (_powder < actualAmount)
                        {
                            throw new InvalidOperationException("Synthetic powder underflow.");
                        }

                        _powder -= actualAmount;
                        break;
                    case BasicAmmunitionComponent.LeadBall:
                        if (_balls < actualAmount)
                        {
                            throw new InvalidOperationException("Synthetic lead-ball underflow.");
                        }

                        _balls -= actualAmount;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException("component");
                }

                if (shouldThrow)
                {
                    throw new InvalidOperationException("Synthetic post-mutation remove failure.");
                }
            }

            private static void ValidateAmount(int amount)
            {
                if (amount <= 0)
                {
                    throw new ArgumentOutOfRangeException("amount");
                }
            }
        }

        private struct FakeRollEntry
        {
            public int Value { get; set; }
        }

        private class ExactMisfireRuleAttackRoll
        {
            public FakeRollEntry Roll { get; private set; }

            public bool IsSuccessRoll(int d20)
            {
                return d20 >= 10;
            }
        }

        private sealed class PublicRollSetterRuleAttackRoll
        {
            public FakeRollEntry Roll { get; set; }
        }

        private sealed class WrongRollEntrySetterRuleAttackRoll
        {
            public int Roll { get; private set; }
        }

        private class BaseRollSetterRuleAttackRoll
        {
            public FakeRollEntry Roll { get; private set; }
        }

        private sealed class InheritedRollSetterRuleAttackRoll : BaseRollSetterRuleAttackRoll
        {
        }

        private sealed class PrivateSuccessRuleAttackRoll
        {
            private bool IsSuccessRoll(int d20)
            {
                return d20 >= 10;
            }
        }

        private sealed class WrongArgumentSuccessRuleAttackRoll
        {
            public bool IsSuccessRoll(long d20)
            {
                return d20 >= 10L;
            }
        }

        private sealed class WrongReturnSuccessRuleAttackRoll
        {
            public int IsSuccessRoll(int d20)
            {
                return d20;
            }
        }

        private sealed class StaticSuccessRuleAttackRoll
        {
            public static bool IsSuccessRoll(int d20)
            {
                return d20 >= 10;
            }
        }

        private sealed class GenericSuccessRuleAttackRoll
        {
            public bool IsSuccessRoll<T>(int d20)
            {
                return d20 >= 10;
            }
        }

        private class BaseSuccessRuleAttackRoll
        {
            public bool IsSuccessRoll(int d20)
            {
                return d20 >= 10;
            }
        }

        private sealed class InheritedSuccessRuleAttackRoll : BaseSuccessRuleAttackRoll
        {
        }

        private sealed class FakeRulebookEventContext
        {
        }

        private sealed class DifferentRulebookEventContext
        {
        }

        private sealed class ExactRuleEvent
        {
            public void OnTrigger(FakeRulebookEventContext context)
            {
            }
        }

        private sealed class ZeroArgumentRuleEvent
        {
            public void OnTrigger()
            {
            }
        }

        private sealed class WrongContextRuleEvent
        {
            public void OnTrigger(DifferentRulebookEventContext context)
            {
            }
        }

        private sealed class MultipleArgumentRuleEvent
        {
            public void OnTrigger(
                FakeRulebookEventContext context,
                object extra)
            {
            }
        }

        private sealed class StaticRuleEvent
        {
            public static void OnTrigger(FakeRulebookEventContext context)
            {
            }
        }

        private sealed class GenericRuleEvent
        {
            public void OnTrigger<T>(FakeRulebookEventContext context)
            {
            }
        }

        private sealed class NonVoidRuleEvent
        {
            public int OnTrigger(FakeRulebookEventContext context)
            {
                return 0;
            }
        }

        private sealed class ValueEqualItem
        {
            private readonly int _value;

            internal ValueEqualItem(int value)
            {
                _value = value;
            }

            public override bool Equals(object obj)
            {
                ValueEqualItem other = obj as ValueEqualItem;
                return other != null && other._value == _value;
            }

            public override int GetHashCode()
            {
                return _value;
            }
        }

        private sealed class FakeFirearmRuntimeItemResolver : IFirearmRuntimeItemResolver
        {
            private readonly Dictionary<object, ResolvedFirearmItem> _resolved =
                new Dictionary<object, ResolvedFirearmItem>(ReferenceIdentityComparer.Instance);
            private readonly Dictionary<object, string> _rejected =
                new Dictionary<object, string>(ReferenceIdentityComparer.Instance);

            internal void Register(
                object candidate,
                object itemInstance,
                string name)
            {
                _resolved.Add(
                    candidate,
                    new ResolvedFirearmItem(
                        itemInstance,
                        EarlyMusket(),
                        name,
                        "runtime-" + name,
                        "item-blueprint-" + name,
                        "item-blueprint-" + name,
                        "weapon-type-" + name,
                        "weapon-type-id-" + name));
            }

            internal void Reject(object candidate, string reason)
            {
                _rejected.Add(candidate, reason);
            }

            public bool TryResolve(
                object candidate,
                out ResolvedFirearmItem firearm,
                out string rejectionReason)
            {
                if (_resolved.TryGetValue(candidate, out firearm))
                {
                    rejectionReason = null;
                    return true;
                }

                if (!_rejected.TryGetValue(candidate, out rejectionReason))
                {
                    rejectionReason = "unregistered fake candidate";
                }

                firearm = null;
                return false;
            }
        }

        // Internal rather than private so the selection filter above can
        // return an array of them to a test that exercises it.
        internal sealed class TestCase
        {
            internal TestCase(string name, Action body, bool requiresNativeIl = false)
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    throw new ArgumentException("A test name is required.", "name");
                }

                Name = name;
                Body = body ?? throw new ArgumentNullException("body");
                RequiresNativeIl = requiresNativeIl;
            }

            internal string Name { get; private set; }

            internal Action Body { get; private set; }

            internal bool RequiresNativeIl { get; }
        }
    }
}
