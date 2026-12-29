using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using KingmakerGunslinger.Compatibility;

namespace KingmakerGunslinger.RuntimeTesting
{
    internal sealed class RuntimeTestRequest
    {
        internal const int CurrentSchemaVersion = 1;
        internal const string CommandLineFlag = "-kmgRuntimeTestRequest";
        internal const string EvidenceRoot = @"C:\Dev\KingmakerGunslingerLab\runtime-evidence";

        [JsonProperty("schemaVersion", Required = Required.Always)]
        public int SchemaVersion { get; set; }
        [JsonProperty("enabled", Required = Required.Always)]
        public bool Enabled { get; set; }
        [JsonProperty("runId", Required = Required.Always)]
        public string RunId { get; set; }
        [JsonProperty("scenario", Required = Required.Always)]
        public string Scenario { get; set; }
        [JsonProperty("expectedModVersion", Required = Required.Always)]
        public string ExpectedModVersion { get; set; }
        [JsonProperty("evidenceDirectory", Required = Required.Always)]
        public string EvidenceDirectory { get; set; }
        [JsonProperty("timeoutSeconds", Required = Required.Always)]
        public int TimeoutSeconds { get; set; }
        [JsonProperty("startupTimeoutSeconds", Required = Required.Always)]
        public int StartupTimeoutSeconds { get; set; }
        [JsonProperty("catalogTimeoutSeconds", Required = Required.Default)]
        public int CatalogTimeoutSeconds { get; set; }
        [JsonProperty("selectionTimeoutSeconds", Required = Required.Default)]
        public int SelectionTimeoutSeconds { get; set; }
        [JsonProperty("completionTimeoutSeconds", Required = Required.Default)]
        public int CompletionTimeoutSeconds { get; set; }
        [JsonProperty("mainMenuTimeoutSeconds", Required = Required.Default)]
        public int MainMenuTimeoutSeconds { get; set; }
        [JsonProperty("actionResolutionTimeoutSeconds", Required = Required.Default)]
        public int ActionResolutionTimeoutSeconds { get; set; }
        [JsonProperty("actionInvocationTimeoutSeconds", Required = Required.Default)]
        public int ActionInvocationTimeoutSeconds { get; set; }
        [JsonProperty("descriptorResolutionTimeoutSeconds", Required = Required.Default)]
        public int DescriptorResolutionTimeoutSeconds { get; set; }
        [JsonProperty("loadEntryTimeoutSeconds", Required = Required.Default)]
        public int LoadEntryTimeoutSeconds { get; set; }
        [JsonProperty("fingerprintTimeoutSeconds", Required = Required.Default)]
        public int FingerprintTimeoutSeconds { get; set; }
        [JsonProperty("exitAfterCompletion", Required = Required.Always)]
        public bool ExitAfterCompletion { get; set; }
        [JsonProperty("parameters", Required = Required.Always)]
        public JObject Parameters { get; set; }
    }

    internal sealed class RuntimeTestRequestDecision
    {
        internal RuntimeTestRequestDecision(
            bool accepted,
            string reasonCode,
            string safeRequestName,
            RuntimeTestRequest request,
            string failedStage = "",
            string requestedScenario = "")
        {
            Accepted = accepted;
            ReasonCode = reasonCode ?? string.Empty;
            SafeRequestName = safeRequestName ?? string.Empty;
            Request = request;
            FailedStage = failedStage ?? string.Empty;
            RequestedScenario = requestedScenario ?? string.Empty;
        }

        internal bool Accepted { get; private set; }
        internal string ReasonCode { get; private set; }
        internal string SafeRequestName { get; private set; }
        internal RuntimeTestRequest Request { get; private set; }
        internal string FailedStage { get; private set; }
        internal string RequestedScenario { get; private set; }
    }

    internal static class RuntimeTestRequestParser
    {
        internal static bool IsElementalOffCreatorScope(RuntimeTestRequest request)
        {
            return request != null && request.Scenario == RuntimeTestScenarioCatalog.DisposableElementalCharacterCreationBaseline &&
                request.Parameters != null && request.Parameters.Count == 1 &&
                request.Parameters["creatorCase"]?.Type == JTokenType.String && (string)request.Parameters["creatorCase"] == "module-off";
        }

        internal static bool IsCompletionSceneScope(RuntimeTestRequest request)
        {
            return request != null && (request.Scenario == RuntimeTestScenarioCatalog.ElementalRaceModuleDisabledPersistence ||
                request.Scenario == RuntimeTestScenarioCatalog.ElementalRaceModuleRestoredPersistence) &&
                request.Parameters?["qualificationTrait"]?.Type == Newtonsoft.Json.Linq.JTokenType.String &&
                (string)request.Parameters["qualificationTrait"] == "NereidFascination" &&
                request.Parameters?["qualificationEffect"]?.Type == Newtonsoft.Json.Linq.JTokenType.String &&
                (string)request.Parameters["qualificationEffect"] == "TreacherousEarth" &&
                request.Parameters?["qualificationOperation"]?.Type == Newtonsoft.Json.Linq.JTokenType.String &&
                (string)request.Parameters["qualificationOperation"] == "scene-roundtrip";
        }

        internal static string Sprint22ReviewPhase(RuntimeTestRequest request)
        {
            if (request == null || request.Scenario != RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningSprint22NativeReview ||
                request.Parameters == null || request.Parameters.Count != 1 ||
                request.Parameters["reviewPhase"]?.Type != JTokenType.String)
                return null;
            string phase = (string)request.Parameters["reviewPhase"];
            return phase == "rtwp-foundation" ||
                phase == "turn-based-control" ? phase : null;
        }

        internal static string Sprint23ReviewPhase(RuntimeTestRequest request)
        {
            if (request == null || request.Scenario != RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningSprint23NativeReview ||
                request.Parameters == null || request.Parameters.Count != 1 ||
                request.Parameters["reviewPhase"]?.Type != JTokenType.String)
                return null;
            string phase = (string)request.Parameters["reviewPhase"];
            return phase == "rtwp-foundation" ||
                phase == "turn-based-control" ||
                phase == "charge-rounding-rtwp" ||
                phase == "charge-rounding-turn-based" ? phase : null;
        }

        internal static string Sprint24ReviewPhase(RuntimeTestRequest request)
        {
            if (request == null || request.Scenario != RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningSprint24NativeReview ||
                request.Parameters == null || request.Parameters.Count != 1 ||
                request.Parameters["reviewPhase"]?.Type != JTokenType.String)
                return null;
            string phase = (string)request.Parameters["reviewPhase"];
            return phase == "rtwp-foundation" ||
                phase == "rtwp-deinonychus" ||
                phase == "turn-based-deinonychus" ||
                phase == "rtwp-tyrannosaurus" ||
                phase == "turn-based-tyrannosaurus" ||
                phase == "visual-lifecycle" ||
                phase == "shared-controls" ? phase : null;
        }

        internal static string Sprint25ReviewPhase(RuntimeTestRequest request)
        {
            if (request == null || request.Scenario != RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningSprint25NativeReview ||
                request.Parameters == null || request.Parameters.Count != 1 ||
                request.Parameters["reviewPhase"]?.Type != JTokenType.String)
                return null;
            string phase = (string)request.Parameters["reviewPhase"];
            return ExpandedSummoningNativeProfilePolicy.Sprint25Phase(phase) ? phase : null;
        }
        internal static string Sprint28ReviewPhase(RuntimeTestRequest request)
        {
            if (request == null || request.Scenario != RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint28NativeReview ||
                request.Parameters == null || request.Parameters.Count != 1 ||
                request.Parameters["reviewPhase"]?.Type != JTokenType.String) return null;
            string phase = (string)request.Parameters["reviewPhase"];
            return ExpandedSummoningNativeProfilePolicy.Sprint28Phase(phase) ? phase : null;
        }
        internal static string Sprint29ReviewPhase(RuntimeTestRequest request)
        {
            if (request == null || request.Scenario != RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint29NativeReview ||
                request.Parameters == null || request.Parameters.Count != 1 ||
                request.Parameters["reviewPhase"]?.Type != JTokenType.String) return null;
            string phase = (string)request.Parameters["reviewPhase"];
            return ExpandedSummoningNativeProfilePolicy.Sprint29Phase(phase) ? phase : null;
        }
        internal static string Sprint32ReviewPhase(RuntimeTestRequest request)
        {
            if (request == null || request.Scenario != RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint32NativeReview ||
                request.Parameters == null ||
                request.Parameters["reviewPhase"]?.Type != JTokenType.String) return null;
            string phase = (string)request.Parameters["reviewPhase"];
            if (!ExpandedSummoningNativeProfilePolicy.Sprint32Phase(phase)) return null;
            return request.Parameters.Count == 1 || KytonCleanupControl(request, phase) != null ? phase : null;
        }

        internal static string KytonCleanupControl(RuntimeTestRequest request, string phase)
        {
            if (request == null || request.Scenario != RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint32NativeReview ||
                request.Parameters?["cleanupControl"]?.Type != JTokenType.String) return null;
            string control = (string)request.Parameters["cleanupControl"];
            return ExpandedSummoningNativeProfilePolicy.KytonCleanupControlAllowed(
                phase, control, request.ExitAfterCompletion, request.Parameters.Count) ? control : null;
        }
        internal static string Sprints30And31ReviewPhase(RuntimeTestRequest request)
        {
            if (request == null || request.Scenario != RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprints30And31NativeReview ||
                request.Parameters == null || request.Parameters.Count != 1 ||
                request.Parameters["reviewPhase"]?.Type != JTokenType.String) return null;
            string phase = (string)request.Parameters["reviewPhase"];
            return ExpandedSummoningNativeProfilePolicy.Sprints30And31Phase(phase) ? phase : null;
        }
        internal static bool Sprints30And31DispelUi(RuntimeTestRequest request)
        {
            return request != null &&
                request.Parameters?["saveName"]?.Type == JTokenType.String &&
                request.Parameters?["creatures"]?.Type == JTokenType.String &&
                request.Parameters?["reviewCase"]?.Type == JTokenType.String &&
                ExpandedSummoningNativeProfilePolicy.Sprints30And31DispelUi(
                    request.ExitAfterCompletion, request.Scenario, request.Parameters.Count,
                    (string)request.Parameters["saveName"], (string)request.Parameters["creatures"],
                    (string)request.Parameters["reviewCase"]);
        }
        internal static string Cleanup2ReviewPhase(RuntimeTestRequest request)
        {
            if (request == null || request.Scenario != RuntimeTestScenarioCatalog.DisposableExpandedSummoningCleanup2NativeReview ||
                request.Parameters == null || request.Parameters.Count != 1 ||
                request.Parameters["reviewPhase"]?.Type != JTokenType.String) return null;
            string phase = (string)request.Parameters["reviewPhase"];
            return ExpandedSummoningNativeProfilePolicy.Cleanup2Phase(phase) ? phase : null;
        }
        internal static string Sprint27ReviewPhase(RuntimeTestRequest request)
        {
            if(request==null || request.Scenario!=RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint27NativeReview || request.Parameters==null || request.Parameters.Count!=1 || request.Parameters["reviewPhase"]?.Type!=JTokenType.String)return null;
            string phase=(string)request.Parameters["reviewPhase"];
            return ExpandedSummoningNativeProfilePolicy.Sprint27Phase(phase) ? phase : null;
        }
        internal static string Sprint26ReviewPhase(RuntimeTestRequest request)
        {
            if (request == null || request.Scenario != RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningSprint26NativeReview ||
                request.Parameters == null || request.Parameters.Count != 1 ||
                request.Parameters["reviewPhase"]?.Type != JTokenType.String)
                return null;
            string phase = (string)request.Parameters["reviewPhase"];
            return ExpandedSummoningNativeProfilePolicy.Sprint26Phase(phase) ? phase : null;
        }

        private static readonly string[] AllowedMembers =
        {
            "schemaVersion", "enabled", "runId", "scenario",
            "expectedModVersion", "evidenceDirectory", "timeoutSeconds",
            "startupTimeoutSeconds", "exitAfterCompletion", "parameters"
            , "catalogTimeoutSeconds", "selectionTimeoutSeconds",
            "completionTimeoutSeconds", "mainMenuTimeoutSeconds",
            "actionResolutionTimeoutSeconds", "actionInvocationTimeoutSeconds",
            "descriptorResolutionTimeoutSeconds", "loadEntryTimeoutSeconds",
            "fingerprintTimeoutSeconds"
        };

        internal static RuntimeTestRequestDecision TryActivate(
            string[] arguments,
            string loadedModVersion)
        {
            string requestPath;
            string commandReason;
            if (!TryGetRequestPath(arguments, out requestPath, out commandReason))
            {
                return Reject(commandReason, null);
            }

            string safeName = SafeFileName(requestPath);
            try
            {
                if (!Path.IsPathRooted(requestPath))
                {
                    return Reject("request-path-not-absolute", requestPath);
                }
                if (!File.Exists(requestPath))
                {
                    return Reject("request-file-missing", requestPath);
                }

                string json = File.ReadAllText(requestPath);
                EnsureNoDuplicateProperties(json);
                JObject document = JObject.Parse(json);
                string requestedScenario = document.Value<string>("scenario") ?? string.Empty;
                RejectUnknownMembers(document);
                var serializer = JsonSerializer.Create(new JsonSerializerSettings
                {
                    MissingMemberHandling = MissingMemberHandling.Error
                });
                RuntimeTestRequest request = document.ToObject<RuntimeTestRequest>(serializer);
                string validation = Validate(request, loadedModVersion);
                if (validation != null)
                {
                    return new RuntimeTestRequestDecision(false, validation, safeName,
                        null, FailedStage(validation), requestedScenario);
                }
                return new RuntimeTestRequestDecision(true, "accepted", safeName, request,
                    string.Empty, requestedScenario);
            }
            catch (JsonException)
            {
                return new RuntimeTestRequestDecision(false, "invalid-json", safeName, null);
            }
            catch (IOException)
            {
                return new RuntimeTestRequestDecision(false, "request-read-failed", safeName, null);
            }
            catch (UnauthorizedAccessException)
            {
                return new RuntimeTestRequestDecision(false, "request-read-failed", safeName, null);
            }
            catch (ArgumentException)
            {
                return new RuntimeTestRequestDecision(false, "request-invalid", safeName, null);
            }
            catch (Exception)
            {
                return new RuntimeTestRequestDecision(false, "request-invalid", safeName, null);
            }
        }

        internal static bool TryGetRequestPath(
            string[] arguments,
            out string requestPath,
            out string reason)
        {
            requestPath = null;
            reason = "flag-absent";
            if (arguments == null)
            {
                return false;
            }

            int match = -1;
            for (int index = 0; index < arguments.Length; index++)
            {
                if (!string.Equals(
                    arguments[index],
                    RuntimeTestRequest.CommandLineFlag,
                    StringComparison.Ordinal))
                {
                    continue;
                }
                if (match >= 0)
                {
                    reason = "duplicate-flag";
                    return false;
                }
                match = index;
            }
            if (match < 0)
            {
                return false;
            }
            if (match + 1 >= arguments.Length ||
                string.IsNullOrWhiteSpace(arguments[match + 1]))
            {
                reason = "request-path-missing";
                return false;
            }
            requestPath = arguments[match + 1];
            reason = null;
            return true;
        }

        private static string Validate(RuntimeTestRequest request, string loadedVersion)
        {
            if (request == null || request.SchemaVersion != RuntimeTestRequest.CurrentSchemaVersion)
                return "schema-version-invalid";
            if (!request.Enabled) return "request-disabled";
            if (!IsValidRunId(request.RunId)) return "run-id-invalid";
            if (!RuntimeTestScenarioCatalog.IsAllowed(request.Scenario))
                return "scenario-not-allowed";
            if (string.IsNullOrWhiteSpace(loadedVersion) ||
                !string.Equals(request.ExpectedModVersion, loadedVersion, StringComparison.Ordinal))
                return "mod-version-mismatch";
            if (request.TimeoutSeconds < 5 || request.TimeoutSeconds > 1800)
                return "timeout-invalid";
            if (request.StartupTimeoutSeconds < 5 || request.StartupTimeoutSeconds > 600)
                return "startup-timeout-invalid";
            if ((request.Scenario == RuntimeTestScenarioCatalog.DisposableMagicCircleProfile ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableMagicCircleTerrain) && !request.ExitAfterCompletion)
                return "magic-circle-profile-exit-required";
            if (request.Scenario == RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningNativeProfile &&
                (!request.ExitAfterCompletion || (request.Parameters?.Count ?? 0) != 0))
                return "summoning-native-profile-empty-parameters-and-exit-required";
            if (request.Scenario == RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningSprint22NativeReview &&
                (!request.ExitAfterCompletion || Sprint22ReviewPhase(request) == null))
                return "sprint22-native-review-phase-and-exit-required";
            if (request.Scenario == RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningSprint23NativeReview &&
                (!request.ExitAfterCompletion || Sprint23ReviewPhase(request) == null))
                return "sprint23-native-review-phase-and-exit-required";
            if (request.Scenario == RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningSprint24NativeReview &&
                (!request.ExitAfterCompletion || Sprint24ReviewPhase(request) == null))
                return "sprint24-native-review-phase-and-exit-required";
            if (request.Scenario == RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningSprint25NativeReview &&
                (!request.ExitAfterCompletion || Sprint25ReviewPhase(request) == null))
                return "sprint25-native-review-phase-and-exit-required";
            if(request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint27NativeReview && (!request.ExitAfterCompletion || Sprint27ReviewPhase(request)==null))return "sprint27-native-review-phase-and-exit-required";
            if(request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint28NativeReview && (!request.ExitAfterCompletion || Sprint28ReviewPhase(request)==null))return "sprint28-native-review-phase-and-exit-required";
            if(request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint29NativeReview && (!request.ExitAfterCompletion || Sprint29ReviewPhase(request)==null))return "sprint29-native-review-phase-and-exit-required";
            if(request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint32NativeReview && (!request.ExitAfterCompletion || Sprint32ReviewPhase(request)==null))return "sprint32-native-review-phase-and-exit-required";
            if(request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprints30And31NativeReview && (!request.ExitAfterCompletion || Sprints30And31ReviewPhase(request)==null))return "sprints30-31-native-review-phase-and-exit-required";
            if(request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningCleanup2NativeReview && (!request.ExitAfterCompletion || Cleanup2ReviewPhase(request)==null))return "cleanup2-native-review-phase-and-exit-required";
            if (request.Scenario == RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningSprint26NativeReview &&
                (!request.ExitAfterCompletion || Sprint26ReviewPhase(request) == null))
                return "sprint26-native-review-phase-and-exit-required";
            if (request.Scenario == RuntimeTestScenarioCatalog.ObserveWhiteoutWeather && !request.ExitAfterCompletion)
                return "whiteout-observation-exit-required";
            // Refused here, before any save is loaded.
            string dodgeRejection = GunslingerDodgeScenarioAdmission.Rejection(
                request.Scenario, request.ExitAfterCompletion);
            if (dodgeRejection != null) return dodgeRejection;
            // The outer-abort drill is its own request and is refused here
            // unless it is exactly that. An admitted drill carries one more
            // parameter than the save name, which the save-name rule below
            // still requires.
            JToken abortDrill = request.Parameters == null ? null :
                request.Parameters[MotionOuterAbortDrill.Parameter];
            string abortDrillRejection = MotionOuterAbortDrill.Rejection(
                request.Scenario == RuntimeTestScenarioCatalog.WeaponPresentationMotionEvidence ||
                request.Scenario == RuntimeTestScenarioCatalog.WeaponPresentationHandgunMotionEvidence ||
                request.Scenario == RuntimeTestScenarioCatalog.WeaponPresentationSpearMotionEvidence ||
                request.Scenario == RuntimeTestScenarioCatalog.WeaponPresentationEasternMotionEvidence,
                abortDrill != null,
                abortDrill != null && abortDrill.Type == JTokenType.String
                    ? (string)abortDrill : null,
                request.Parameters == null ? 0 : request.Parameters.Count,
                request.ExitAfterCompletion);
            if (abortDrillRejection != null) return abortDrillRejection;
            if ((request.Scenario == RuntimeTestScenarioCatalog.ObservePublishedElementalCharacterTraits ||
                request.Scenario == RuntimeTestScenarioCatalog.ObserveUnpublishedRaceTraitFoundations || request.Scenario == RuntimeTestScenarioCatalog.ObservePublishedElementalCharacterTraits) && !request.ExitAfterCompletion)
                return "race-trait-foundation-exit-required";
            if (request.Scenario == RuntimeTestScenarioCatalog.ObserveUnpublishedAerialObserverFoundation && !request.ExitAfterCompletion)
                return "aerial-observer-foundation-exit-required";
            if (request.Scenario == RuntimeTestScenarioCatalog.ObserveWhiteoutDisposableWeatherFixture && !request.ExitAfterCompletion)
                return "whiteout-disposable-exit-required";
            if (request.Scenario == RuntimeTestScenarioCatalog.ObserveUnpublishedWhiteoutFoundation && !request.ExitAfterCompletion)
                return "whiteout-foundation-exit-required";
            if (!SerpentineFinalReviewPolicy.ValidExit(request.Scenario, request.ExitAfterCompletion))
                return "snake-final-review-exit-required";
            bool workingSmoke = request.Scenario ==
                RuntimeTestScenarioCatalog.WorkingSaveSmoke ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveElementalCharacterCreation ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveCreatorVisualLifecycle ||
                (RuntimeTestScenarioCatalog.IsElementalCreatorRegressionScenario(request.Scenario) &&
                    !RuntimeTestScenarioCatalog.IsNereidProfileScenario(request.Scenario)) ||
                RuntimeTestScenarioCatalog.IsMidgameWorkingScenario(request.Scenario) ||
                request.Scenario == RuntimeTestScenarioCatalog
                    .GunslingerOutfitCandidateRender ||
                request.Scenario == RuntimeTestScenarioCatalog
                    .GunslingerOutfitFinalistRaceMatrix ||
                request.Scenario == RuntimeTestScenarioCatalog
                    .GunslingerOutfitProductionCompatibility ||
                request.Scenario == RuntimeTestScenarioCatalog
                    .ElementalRaceClassEquipment ||
                request.Scenario == RuntimeTestScenarioCatalog
                    .GunslingerOutfitProductionMotion ||
                request.Scenario == RuntimeTestScenarioCatalog
                    .ElementalRaceMotion ||
                RuntimeTestScenarioCatalog
                    .IsGunslingerOutfitProductionPersistenceScenario(
                        request.Scenario) ||
                RuntimeTestScenarioCatalog
                    .IsElementalRacePersistenceScenario(
                        request.Scenario) ||
                request.Scenario == RuntimeTestScenarioCatalog.WeaponPresentationEvidence ||
                request.Scenario == RuntimeTestScenarioCatalog.WeaponPresentationMotionEvidence ||
                request.Scenario == RuntimeTestScenarioCatalog.WeaponPresentationHandgunMotionEvidence ||
                request.Scenario == RuntimeTestScenarioCatalog.WeaponPresentationSpearMotionEvidence ||
                request.Scenario == RuntimeTestScenarioCatalog.WeaponPresentationEasternMotionEvidence ||
                request.Scenario == RuntimeTestScenarioCatalog.WeaponPresentationTransitionMotionEvidence ||
                request.Scenario == RuntimeTestScenarioCatalog.WeaponPresentationReloadEvidence ||
                request.Scenario == RuntimeTestScenarioCatalog.WeaponPresentationBodyMatrixEvidence ||
                request.Scenario ==
                    RuntimeTestScenarioCatalog.P0AffectedFocusedAimSaveLoad ||
                request.Scenario == RuntimeTestScenarioCatalog
                    .WorkingSaveUnifiedRepairAlias ||
                request.Scenario == RuntimeTestScenarioCatalog
                    .DisposableInHarmsWayHumanRepro ||
                request.Scenario == RuntimeTestScenarioCatalog
                    .DisposableInHarmsWayOffTurnEconomy ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoning ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningPlayerPath ||
                request.Scenario == RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningProjectedMenu ||
                request.Scenario == RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningPteranodonFaultDrill ||
                RuntimeTestScenarioCatalog.IsSummonSameTurnWorkingSaveScenario(
                    request.Scenario) ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningVisualContracts ||
                RuntimeTestScenarioCatalog.IsExpandedSummoningRulesScenario(request.Scenario) ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningVisualLifecycle ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableMagicCircleEvil ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableMagicCircleUi ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableMagicCircleTerrain ||
                request.Scenario == RuntimeTestScenarioCatalog.ObservePublishedElementalCharacterTraits ||
                request.Scenario == RuntimeTestScenarioCatalog.ObserveUnpublishedRaceTraitFoundations ||
                request.Scenario == RuntimeTestScenarioCatalog.ObserveUnpublishedWhiteoutFoundation ||
                request.Scenario == RuntimeTestScenarioCatalog.ObserveWhiteoutDisposableWeatherFixture ||
                request.Scenario == RuntimeTestScenarioCatalog.ObserveUnpublishedAerialObserverFoundation ||
                request.Scenario == WeaponFindabilitySaveContract.Scenario ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveWeaponRecovery ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveWeaponFindabilityScenes ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveWeaponRoute ||
                request.Scenario == RuntimeTestScenarioCatalog.ObserveWhiteoutWeather ||
                RuntimeTestScenarioCatalog.IsMagicCirclePersistence(request.Scenario) ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableBrownFurNativeCast ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableAlternateSummoningNatural ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableGunslingerDodge ||
                request.Scenario == RuntimeTestScenarioCatalog.ObserveTeleportationWorldMap ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationCoexistence ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationCoexistenceGamepad ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationPersistence ||
                request.Scenario == FcbPersistenceIdentity.Scenario ||
                request.Scenario == ElementalCharacterTraitSaveContract.Scenario ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationFamiliarity ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveFavoredClassVisualCensus ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveFavoredClassLifecycle ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationResources ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationCasting ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationInteraction ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationTravelers ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationGamepad ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationSpellbookUi ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationLevelUp ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationDestinations ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationArrows ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationSpecialist ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationSpecialistCache ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationScrolls ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationDisabled ||
                request.Scenario == RuntimeTestScenarioCatalog.DisposableTeleportationContext ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveFatiguePrepare ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveFatigueVerifyCleanup ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveFatigueVerifyAbsent ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveBrownFurPrepare ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveBrownFurVerifyCleanup ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveBrownFurOffVerifyCleanup ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveExpandedSummoningPrepare ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveExpandedSummoningVerifyCleanup ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveExpandedSummoningVerifyAbsent ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveExpandedSummoningCreatureReview ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveElvenBranchedSpearPrepare ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveElvenBranchedSpearVerifyCleanup ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveElvenBranchedSpearVerifyAbsent ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveEasternWeaponsPrepare ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveEasternWeaponsVerifyCleanup ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveEasternWeaponsVerifyAbsent ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveCraftMagicItemsPrepare ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveCraftMagicItemsVerifyCleanup ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveShieldOtherPrepare ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveShieldOtherVerifyCleanup ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveUrbanBarbarianPrepare ||
                request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveUrbanBarbarianOffVerifyCleanup ||
                request.Scenario == RuntimeTestScenarioCatalog.GenericFirearmActions ||
                request.Scenario == RuntimeTestScenarioCatalog.ProductionFirearmCatalog ||
                request.Scenario == RuntimeTestScenarioCatalog.AdvancedCapacity ||
                request.Scenario == RuntimeTestScenarioCatalog.GunslingerStartingItems ||
                request.Scenario == RuntimeTestScenarioCatalog.MusketMasterMechanicsAndStarter;
            bool workingEntryObservation = request.Scenario ==
                RuntimeTestScenarioCatalog.ObserveWorkingSaveEntryAction ||
                request.Scenario == RuntimeTestScenarioCatalog.ObserveWorkingSaveSelectionLoadAction ||
                request.Scenario == RuntimeTestScenarioCatalog.ObserveWorkingSaveReceiverBoundAction;
            bool catalogScenario = request.Scenario ==
                RuntimeTestScenarioCatalog.ObserveSaveCatalogAndSelection ||
                request.Scenario == RuntimeTestScenarioCatalog.ObserveSaveCatalogProvider ||
                request.Scenario == RuntimeTestScenarioCatalog.ObserveLoadGameButtonAction ||
                workingSmoke || workingEntryObservation;
            if (catalogScenario && (request.CatalogTimeoutSeconds < 5 ||
                request.CatalogTimeoutSeconds > 1800))
                return "catalog-timeout-invalid";
            bool selectionScenario = request.Scenario ==
                RuntimeTestScenarioCatalog.ObserveSaveCatalogAndSelection ||
                workingSmoke || workingEntryObservation;
            if (selectionScenario && (request.SelectionTimeoutSeconds < 5 ||
                request.SelectionTimeoutSeconds > 1800))
                return "selection-timeout-invalid";
            if (selectionScenario && (request.CompletionTimeoutSeconds < 5 ||
                request.CompletionTimeoutSeconds > 1800))
                return "completion-timeout-invalid";
            if (!selectionScenario && (request.SelectionTimeoutSeconds != 0 ||
                request.CompletionTimeoutSeconds != 0))
                return "scenario-timeouts-not-allowed";
            if (!catalogScenario && request.CatalogTimeoutSeconds != 0)
                return "scenario-timeouts-not-allowed";
            if (workingSmoke || workingEntryObservation)
            {
                if (!ValidStageTimeout(request.MainMenuTimeoutSeconds) ||
                    !ValidStageTimeout(request.ActionResolutionTimeoutSeconds) ||
                    !ValidStageTimeout(request.ActionInvocationTimeoutSeconds) ||
                    !ValidStageTimeout(request.DescriptorResolutionTimeoutSeconds) ||
                    !ValidStageTimeout(request.LoadEntryTimeoutSeconds) ||
                    !ValidStageTimeout(request.FingerprintTimeoutSeconds))
                    return "scenario-timeout-invalid";
                if ((request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveWeaponRecovery ||
                    request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveWeaponFindabilityScenes) && !request.ExitAfterCompletion)
                    return "weapon-fixture-automatic-exit-required";
                bool weaponRoute = request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveWeaponRoute;
                if (weaponRoute && (!request.ExitAfterCompletion || request.Parameters?["weaponKey"]?.Type != JTokenType.String ||
                    string.IsNullOrWhiteSpace((string)request.Parameters["weaponKey"]))) return "weapon-route-key-required";
                bool weaponSave = request.Scenario == WeaponFindabilitySaveContract.Scenario;
                if (weaponSave && (!request.ExitAfterCompletion || !WeaponFindabilitySavePlan.ValidParameters(request.Parameters)))
                    return "weapon-save-plan-parameters-invalid";
                bool traitSave = request.Scenario == ElementalCharacterTraitSaveContract.Scenario;
                if (traitSave && (!request.ExitAfterCompletion || !ElementalCharacterTraitSavePlan.ValidParameters(request.Parameters)))
                    return "trait-save-plan-parameters-invalid";
                bool persistence = request.Scenario == TeleportPersistenceIdentity.Scenario;
                if (persistence && (!request.ExitAfterCompletion || !TeleportPersistencePlan.ValidParameters(request.Parameters)))
                    return "persistence-plan-parameters-invalid";
                bool fcbPersistence = request.Scenario == FcbPersistenceIdentity.Scenario;
                if (fcbPersistence && (!request.ExitAfterCompletion || !FcbPersistencePlan.ValidParameters(request.Parameters)))
                    return "fcb-persistence-plan-parameters-invalid";
                bool deferredMarkers = request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveElementalDeferredMarkers;
                if (deferredMarkers && (request.Parameters?["fixtureCase"]?.Type != JTokenType.String ||
                    ((string)request.Parameters["fixtureCase"] != "public117" && (string)request.Parameters["fixtureCase"] != "deferred117") ||
                    !request.ExitAfterCompletion)) return "deferred-marker-case-not-allowed";
                bool creatorRegression = RuntimeTestScenarioCatalog.IsElementalCreatorRegressionScenario(request.Scenario);
                bool nativeActionCase = request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveElementalCharacterCreationRegression &&
                    request.Parameters != null &&
                    request.Parameters.Property(NativeRacialActionIconRules.RequestCaseParameter) != null;
                bool visualLifecycle = request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveCreatorVisualLifecycle;
                bool nereidPersistence = request.Parameters?["qualificationTrait"]?.Type == JTokenType.String &&
                    RuntimeTestScenarioCatalog.IsNereidPersistenceScope(request.Scenario,
                        (string)request.Parameters["qualificationTrait"]);
                if (nereidPersistence && !request.ExitAfterCompletion) return "nereid-qualification-case-not-allowed";
                bool treacherousEffect = nereidPersistence && request.Parameters?["qualificationEffect"]?.Type == JTokenType.String &&
                    (string)request.Parameters["qualificationEffect"] == "TreacherousEarth";
                bool sceneRoundtrip = IsCompletionSceneScope(request);
                bool creatureReview = request.Scenario ==
                    RuntimeTestScenarioCatalog.WorkingSaveExpandedSummoningCreatureReview;
                bool representativePlayerPaths = request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningPlayerPath &&
                    request.Parameters?.Property(ExpandedSummoningPlayerPathReviewScope.Parameter) != null;
                if (representativePlayerPaths && (!request.ExitAfterCompletion ||
                    request.Parameters[ExpandedSummoningPlayerPathReviewScope.Parameter].Type != JTokenType.String ||
                    (string)request.Parameters[ExpandedSummoningPlayerPathReviewScope.Parameter] != ExpandedSummoningPlayerPathReviewScope.Representative))
                    return "summoning-player-path-scope-invalid";
                bool targetedSummonPersistence = (request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveExpandedSummoningPrepare ||
                    request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveExpandedSummoningVerifyCleanup ||
                    request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveExpandedSummoningVerifyAbsent) &&
                    request.Parameters?["persistenceScope"] != null;
                // The admitted scopes are the policy's own list plus the two
                // that predate it. This used to be a hand-maintained chain of
                // eighteen inequalities, which is precisely the duplicate the
                // policy's single list exists to retire: the Sprint 38 scope
                // was declared, dispatched, admitted by both PowerShell
                // gates and still rejected HERE, in the game, after a launch -
                // "summoning-persistence-scope-invalid" with no hook
                // installed and no save touched. The policy's reflection test
                // already requires every declared scope to reach its list, so
                // asking that list is what makes this gate correct by
                // construction rather than by remembering.
                string persistenceScope = targetedSummonPersistence
                    ? (string)request.Parameters["persistenceScope"] : null;
                if (targetedSummonPersistence && (!request.ExitAfterCompletion ||
                    request.Parameters["persistenceScope"].Type != JTokenType.String ||
                    !(persistenceScope == "crocodilians" ||
                      persistenceScope == SerpentinePersistenceReviewPolicy.Scope ||
                      persistenceScope == SpiderSummonerPersistencePolicy.Scope ||
                      ExpandedSummoningRosterPersistencePolicy
                          .IsRosterPersistenceScope(persistenceScope))))
                    return "summoning-persistence-scope-invalid";
                bool spiderCheckpoint = request.Parameters?.Property(SpiderSummonerPersistencePolicy.CheckpointParameter) != null;
                if (spiderCheckpoint && (!targetedSummonPersistence ||
                    request.Parameters[SpiderSummonerPersistencePolicy.CheckpointParameter].Type != JTokenType.String ||
                    !SpiderSummonerPersistencePolicy.Admits(request.Scenario, persistenceScope, true,
                        (string)request.Parameters[SpiderSummonerPersistencePolicy.CheckpointParameter])))
                    return "spider-checkpoint-invalid";
                bool suggestionTransition = request.Parameters?.Property("suggestionTransition") != null;
                if (suggestionTransition && (!targetedSummonPersistence ||
                    (string)request.Parameters["persistenceScope"] != ExpandedSummoningRosterPersistencePolicy.FeyCelestialScope ||
                    request.Parameters["suggestionTransition"].Type != JTokenType.String ||
                    !ExpandedSummoningRosterPersistencePolicy.Sprint32SuggestionTransition((string)request.Parameters["suggestionTransition"])))
                    return "sprint32-suggestion-transition-invalid";
                // The ordinary native-control case joins the two same-turn
                // cases here: it is the unquickened Full-Round route, and a
                // creature too far up the ladder to be quickened has nowhere
                // else to prove its ordinary turn-based behaviour.
                bool flightActivation = (request.Scenario ==
                    RuntimeTestScenarioCatalog.SummonSameTurnActivation ||
                    request.Scenario == RuntimeTestScenarioCatalog
                        .SummonSameTurnRtwpControl ||
                    request.Scenario == RuntimeTestScenarioCatalog
                        .SummonSameTurnNativeControl) &&
                    request.Parameters?["flightCreature"]?.Type ==
                        JTokenType.String;
                // A closed list, and the name is historical: the first
                // creatures to need their own same-turn activation case flew,
                // and Sprint 12 and Sprint 13 added ground creatures to it
                // rather than open the parameter to the whole roster.
                if (flightActivation &&
                    !new[] { "eagle", "dire-bat", "giant-wasp", "stirge",
                        "dire-rat", "wolverine", "shadow-mastiff" }.Contains(
                        (string)request.Parameters["flightCreature"]))
                    return "flight-activation-creature-invalid";
                // Repair R2 LIFE-01: matched Acadamae and ordinary readiness
                // controls for the four reported creatures, plus one native
                // surprise entry, a closed scope (SummonReadinessAdmissionPolicy).
                bool readinessAcadamae = request.Scenario ==
                    RuntimeTestScenarioCatalog.SummonSameTurnAcadamae;
                bool readinessNativeControl = request.Scenario ==
                    RuntimeTestScenarioCatalog.SummonSameTurnNativeControl;
                bool readinessCreature = (readinessAcadamae ||
                    readinessNativeControl) &&
                    request.Parameters?["readinessCreature"]?.Type ==
                        JTokenType.String;
                bool combatEntryPresent = request.Parameters?["combatEntry"] != null;
                bool surpriseEntry = readinessCreature && combatEntryPresent;
                if (readinessAcadamae || readinessNativeControl)
                {
                    string readinessRefusal = SummonReadinessAdmissionPolicy.Refusal(
                        readinessAcadamae, readinessNativeControl, readinessCreature,
                        readinessCreature ? (string)request.Parameters["readinessCreature"] : null,
                        combatEntryPresent,
                        request.Parameters?["combatEntry"]?.Type == JTokenType.String ?
                            (string)request.Parameters["combatEntry"] : null);
                    if (readinessRefusal != null) return readinessRefusal;
                }
                if (creatureReview && (!request.ExitAfterCompletion ||
                    request.Parameters?["creatures"]?.Type != JTokenType.String ||
                    string.IsNullOrWhiteSpace((string)request.Parameters["creatures"])))
                    return "creature-review-creatures-required";
                bool dispelUi = creatureReview && request.Parameters?["reviewCase"] != null;
                if (dispelUi && !Sprints30And31DispelUi(request))
                    return "sprints30-31-dispel-ui-scope-invalid";
                bool crowdReview = creatureReview &&
                    request.Parameters?["quantity"] != null;
                if (crowdReview &&
                    (request.Parameters["quantity"].Type != JTokenType.String ||
                    (string)request.Parameters["quantity"] != "OneD4PlusOne"))
                    return "creature-review-quantity-invalid";
                bool antStance = creatureReview && request.Parameters?["antFootContact"] != null;
                if (antStance && (dispelUi || crowdReview ||
                    !VisualRefinementReviewPolicy.AdmitsAntStance(request.ExitAfterCompletion,
                        (string)request.Parameters["creatures"], request.Parameters["antFootContact"].Type == JTokenType.Boolean
                            ? (bool?)request.Parameters["antFootContact"] : null)))
                    return "creature-review-ant-stance-invalid";
                bool circleBound = MagicCirclePreparationBinding.RequiresBinding(request.Scenario);
                if (circleBound && (!request.ExitAfterCompletion || request.Parameters?["preparationBinding"]?.Type != JTokenType.String ||
                    !MagicCirclePreparationBinding.Valid((string)request.Parameters["preparationBinding"], request.ExpectedModVersion)))
                    return "magic-circle-preparation-binding-required";
                if (request.Parameters == null || request.Parameters.Count != (abortDrill != null ? MotionOuterAbortDrill.RequestParameterCount : circleBound ? 2 : suggestionTransition || spiderCheckpoint || persistence || fcbPersistence || traitSave || weaponSave ? 3 : nativeActionCase ? 5 : request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveNereidRespec ? 5 : creatorRegression || sceneRoundtrip || visualLifecycle ? 4 : surpriseEntry || treacherousEffect || crowdReview || dispelUi || antStance ? 3 : readinessCreature || nereidPersistence || deferredMarkers || targetedSummonPersistence || creatureReview || flightActivation || weaponRoute || representativePlayerPaths ? 2 : 1) ||
                    request.Parameters.Property("saveName") == null ||
                    request.Parameters["saveName"].Type != JTokenType.String)
                    return "save-name-required";
                if (nativeActionCase && ((string)request.Parameters[NativeRacialActionIconRules.RequestCaseParameter] != NativeRacialActionIconRules.RequestCaseValue ||
                    (string)request.Parameters["class"] != "Fighter" ||
                    (string)request.Parameters["allocation"] != "point-buy" ||
                    !request.ExitAfterCompletion))
                    return "native-action-case-not-allowed";
                if ((creatorRegression || visualLifecycle) && (request.Parameters["race"]?.Type != JTokenType.String ||
                    request.Parameters["class"]?.Type != JTokenType.String ||
                    request.Parameters["allocation"]?.Type != JTokenType.String ||
                    !ElementalCharacterCreationRegressionPlan.IsAllowedCase((string)request.Parameters["race"],
                        (string)request.Parameters["class"], (string)request.Parameters["allocation"])))
                    return "character-creation-case-not-allowed";
                if (visualLifecycle && !request.ExitAfterCompletion)
                    return "creator-visual-lifecycle-exit-required";
                if (RuntimeTestScenarioCatalog.IsElementalNativeRespecScenario(request.Scenario) &&
                    !ElementalCharacterCreationRegressionPlan.IsAllowedRespecCase((string)request.Parameters["race"],
                        (string)request.Parameters["class"], (string)request.Parameters["allocation"]))
                    return "native-respec-case-not-allowed";
                if (RuntimeTestScenarioCatalog.IsNereidQualificationScenario(request.Scenario) &&
                    ((string)request.Parameters["race"] != "Undine" ||
                     (string)request.Parameters["class"] != "Fighter" ||
                     (string)request.Parameters["allocation"] != "point-buy" || !request.ExitAfterCompletion))
                    return "nereid-qualification-case-not-allowed";
                if (request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveNereidRespec &&
                    (request.Parameters["sex"]?.Type != JTokenType.String ||
                     !ElementalCharacterCreationRegressionPlan.IsAllowedNereidRespecSex((string)request.Parameters["sex"])))
                    return "nereid-respec-sex-not-allowed";
                string saveName = (string)request.Parameters["saveName"];
                string expectedSaveName = request.Scenario ==
                    RuntimeTestScenarioCatalog.P0AffectedFocusedAimSaveLoad
                        ? RuntimeTestScenarioCatalog.P0AffectedFocusedAimSaveName
                        : request.Scenario == RuntimeTestScenarioCatalog
                            .DisposableInHarmsWayHumanRepro ||
                          request.Scenario == RuntimeTestScenarioCatalog
                            .DisposableInHarmsWayOffTurnEconomy
                            ? RuntimeTestScenarioCatalog
                                .InHarmsWayHumanReproSaveName
                        : ManualSaveLoadObservation.WorkingSave;
                if (!persistence && !fcbPersistence && !traitSave && !weaponSave && !string.Equals(saveName, expectedSaveName,
                    StringComparison.Ordinal))
                    return string.Equals(saveName, ManualSaveLoadObservation.BaselineSave,
                        StringComparison.Ordinal)
                        ? "baseline-save-forbidden" : "save-name-not-allowed";
            }
            else if (RuntimeTestScenarioCatalog.IsNereidProfileScenario(request.Scenario))
            {
                if (request.MainMenuTimeoutSeconds != 0 || request.ActionResolutionTimeoutSeconds != 0 ||
                    request.ActionInvocationTimeoutSeconds != 0 || request.DescriptorResolutionTimeoutSeconds != 0 ||
                    request.LoadEntryTimeoutSeconds != 0 || request.FingerprintTimeoutSeconds != 0)
                    return "scenario-timeouts-not-allowed";
                bool respec = request.Scenario == RuntimeTestScenarioCatalog.DisposableNereidRespec;
                if (!request.ExitAfterCompletion || request.Parameters == null || request.Parameters.Count != (respec ? 4 : 3) ||
                    request.Parameters["race"]?.Type != JTokenType.String || (string)request.Parameters["race"] != "Undine" ||
                    request.Parameters["class"]?.Type != JTokenType.String || (string)request.Parameters["class"] != "Fighter" ||
                    request.Parameters["allocation"]?.Type != JTokenType.String || (string)request.Parameters["allocation"] != "point-buy" ||
                    (respec && (request.Parameters["sex"]?.Type != JTokenType.String ||
                        !ElementalCharacterCreationRegressionPlan.IsAllowedNereidRespecSex((string)request.Parameters["sex"]))))
                    return "nereid-profile-case-not-allowed";
            }
            else if (request.Scenario == RuntimeTestScenarioCatalog.DisposableElementalCharacterCreationCase)
            {
                if (request.MainMenuTimeoutSeconds != 0 || request.ActionResolutionTimeoutSeconds != 0 ||
                    request.ActionInvocationTimeoutSeconds != 0 || request.DescriptorResolutionTimeoutSeconds != 0 ||
                    request.LoadEntryTimeoutSeconds != 0 || request.FingerprintTimeoutSeconds != 0)
                    return "scenario-timeouts-not-allowed";
                if (request.Parameters == null || request.Parameters.Count != 3 ||
                    request.Parameters["race"]?.Type != JTokenType.String ||
                    request.Parameters["class"]?.Type != JTokenType.String ||
                    request.Parameters["allocation"]?.Type != JTokenType.String ||
                    !new[] { "Ifrit", "Oread", "Sylph", "Undine" }.Contains((string)request.Parameters["race"]) ||
                    !new[] { "Fighter", "Gunslinger" }.Contains((string)request.Parameters["class"]) ||
                    !new[] { "point-buy", "roll" }.Contains((string)request.Parameters["allocation"]))
                    return "character-creation-case-not-allowed";
            }
            else if (request.Scenario == RuntimeTestScenarioCatalog
                .DisposableExpandedSummoningSprint22NativeReview)
            {
                if (request.MainMenuTimeoutSeconds != 0 ||
                    request.ActionResolutionTimeoutSeconds != 0 ||
                    request.ActionInvocationTimeoutSeconds != 0 ||
                    request.DescriptorResolutionTimeoutSeconds != 0 ||
                    request.LoadEntryTimeoutSeconds != 0 ||
                    request.FingerprintTimeoutSeconds != 0)
                    return "scenario-timeouts-not-allowed";
                if (Sprint22ReviewPhase(request) == null)
                    return "sprint22-native-review-phase-invalid";
            }
            else if (request.Scenario == RuntimeTestScenarioCatalog
                .DisposableExpandedSummoningSprint23NativeReview)
            {
                if (request.MainMenuTimeoutSeconds != 0 ||
                    request.ActionResolutionTimeoutSeconds != 0 ||
                    request.ActionInvocationTimeoutSeconds != 0 ||
                    request.DescriptorResolutionTimeoutSeconds != 0 ||
                    request.LoadEntryTimeoutSeconds != 0 ||
                    request.FingerprintTimeoutSeconds != 0)
                    return "scenario-timeouts-not-allowed";
                if (Sprint23ReviewPhase(request) == null)
                    return "sprint23-native-review-phase-invalid";
            }
            else if (request.Scenario == RuntimeTestScenarioCatalog
                .DisposableExpandedSummoningSprint24NativeReview)
            {
                if (request.MainMenuTimeoutSeconds != 0 ||
                    request.ActionResolutionTimeoutSeconds != 0 ||
                    request.ActionInvocationTimeoutSeconds != 0 ||
                    request.DescriptorResolutionTimeoutSeconds != 0 ||
                    request.LoadEntryTimeoutSeconds != 0 ||
                    request.FingerprintTimeoutSeconds != 0)
                    return "scenario-timeouts-not-allowed";
                if (Sprint24ReviewPhase(request) == null)
                    return "sprint24-native-review-phase-invalid";
            }
            else if (request.Scenario == RuntimeTestScenarioCatalog
                .DisposableExpandedSummoningSprint25NativeReview)
            {
                if (request.MainMenuTimeoutSeconds != 0 ||
                    request.ActionResolutionTimeoutSeconds != 0 ||
                    request.ActionInvocationTimeoutSeconds != 0 ||
                    request.DescriptorResolutionTimeoutSeconds != 0 ||
                    request.LoadEntryTimeoutSeconds != 0 ||
                    request.FingerprintTimeoutSeconds != 0)
                    return "scenario-timeouts-not-allowed";
                if (Sprint25ReviewPhase(request) == null)
                    return "sprint25-native-review-phase-invalid";
            }            else if (request.Scenario == RuntimeTestScenarioCatalog
                .DisposableExpandedSummoningSprint26NativeReview)
            {
                if (request.MainMenuTimeoutSeconds != 0 ||
                    request.ActionResolutionTimeoutSeconds != 0 ||
                    request.ActionInvocationTimeoutSeconds != 0 ||
                    request.DescriptorResolutionTimeoutSeconds != 0 ||
                    request.LoadEntryTimeoutSeconds != 0 ||
                    request.FingerprintTimeoutSeconds != 0)
                    return "scenario-timeouts-not-allowed";
                if (Sprint26ReviewPhase(request) == null)
                    return "sprint26-native-review-phase-invalid";
            }
            else if(request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint27NativeReview ||
                    request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint28NativeReview ||
                    request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint29NativeReview ||
                    request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint32NativeReview ||
                    request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprints30And31NativeReview ||
                    request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningCleanup2NativeReview)
            {
                if(request.MainMenuTimeoutSeconds!=0 || request.ActionResolutionTimeoutSeconds!=0 || request.ActionInvocationTimeoutSeconds!=0 || request.DescriptorResolutionTimeoutSeconds!=0 || request.LoadEntryTimeoutSeconds!=0 || request.FingerprintTimeoutSeconds!=0)return "scenario-timeouts-not-allowed";
                if(request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint27NativeReview && Sprint27ReviewPhase(request)==null)return "sprint27-native-review-phase-invalid";
                if(request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint28NativeReview && Sprint28ReviewPhase(request)==null)return "sprint28-native-review-phase-invalid";
                if(request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint29NativeReview && Sprint29ReviewPhase(request)==null)return "sprint29-native-review-phase-invalid";
                if(request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint32NativeReview && Sprint32ReviewPhase(request)==null)return "sprint32-native-review-phase-invalid";
                if(request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprints30And31NativeReview && Sprints30And31ReviewPhase(request)==null)return "sprints30-31-native-review-phase-invalid";
                if(request.Scenario==RuntimeTestScenarioCatalog.DisposableExpandedSummoningCleanup2NativeReview && Cleanup2ReviewPhase(request)==null)return "cleanup2-native-review-phase-invalid";
            }
            else if (request.Scenario ==
                RuntimeTestScenarioCatalog.ObserveOptionalModCompatibility)
            {
                if (request.MainMenuTimeoutSeconds != 0 ||
                    request.ActionResolutionTimeoutSeconds != 0 ||
                    request.ActionInvocationTimeoutSeconds != 0 ||
                    request.DescriptorResolutionTimeoutSeconds != 0 ||
                    request.LoadEntryTimeoutSeconds != 0 ||
                    request.FingerprintTimeoutSeconds != 0)
                    return "scenario-timeouts-not-allowed";
                if (request.Parameters == null || request.Parameters.Count != 1 ||
                    request.Parameters.Property("profileId") == null ||
                    request.Parameters["profileId"].Type != JTokenType.String ||
                    !OptionalModCompatibilityObserver.IsAllowedProfile(
                        (string)request.Parameters["profileId"]))
                    return "compatibility-profile-not-allowed";
            }
            else if (request.Scenario ==
                RuntimeTestScenarioCatalog.ObserveExpandedSummoningModuleBoundary)
            {
                if (request.MainMenuTimeoutSeconds != 0 ||
                    request.ActionResolutionTimeoutSeconds != 0 ||
                    request.ActionInvocationTimeoutSeconds != 0 ||
                    request.DescriptorResolutionTimeoutSeconds != 0 ||
                    request.LoadEntryTimeoutSeconds != 0 ||
                    request.FingerprintTimeoutSeconds != 0)
                    return "scenario-timeouts-not-allowed";
                if (request.Parameters == null || request.Parameters.Count != 1 ||
                    request.Parameters.Property("expandedSummoning") == null ||
                    request.Parameters["expandedSummoning"].Type != JTokenType.Boolean)
                    return "expanded-summoning-module-boundary-parameters-invalid";
            }
            else if (request.Scenario ==
                RuntimeTestScenarioCatalog.ObserveFeatureModuleSettings)
            {
                if (request.MainMenuTimeoutSeconds != 0 ||
                    request.ActionResolutionTimeoutSeconds != 0 ||
                    request.ActionInvocationTimeoutSeconds != 0 ||
                    request.DescriptorResolutionTimeoutSeconds != 0 ||
                    request.LoadEntryTimeoutSeconds != 0 ||
                    request.FingerprintTimeoutSeconds != 0)
                    return "scenario-timeouts-not-allowed";
                bool diagnosticRecovery = request.Parameters != null &&
                    request.Parameters.Property("sprint40DiagnosticRecovery") != null;
                // GS-AUD-0007 staged acceptance adds an all-or-nothing trio of
                // migration expectations. All three or none: a partial set would
                // silently observe less than the caller asked for.
                bool stagedMigration = request.Parameters != null &&
                    (request.Parameters.Property("expectedSettingsSource") != null ||
                     request.Parameters.Property("expectedMigrationWriteFailed") != null ||
                     request.Parameters.Property("expectedRecovered") != null);
                if (stagedMigration && (
                        request.Parameters.Property("expectedSettingsSource") == null ||
                        request.Parameters["expectedSettingsSource"].Type != JTokenType.String ||
                        string.IsNullOrWhiteSpace(
                            (string)request.Parameters["expectedSettingsSource"]) ||
                        request.Parameters.Property("expectedMigrationWriteFailed") == null ||
                        request.Parameters["expectedMigrationWriteFailed"].Type !=
                            JTokenType.Boolean ||
                        request.Parameters.Property("expectedRecovered") == null ||
                        request.Parameters["expectedRecovered"].Type != JTokenType.Boolean))
                    return "feature-module-staged-migration-parameters-invalid";
                if (request.Parameters == null ||
                    request.Parameters.Count != (diagnosticRecovery ? 14 : 13) +
                        (stagedMigration ? 3 : 0) ||
                    (diagnosticRecovery &&
                        (request.Parameters["sprint40DiagnosticRecovery"].Type !=
                            JTokenType.Boolean ||
                         !(bool)request.Parameters["sprint40DiagnosticRecovery"])) ||
                    request.Parameters.Property("gunslinger") == null ||
                    request.Parameters["gunslinger"].Type != JTokenType.Boolean ||
                    request.Parameters.Property("acadamaeGraduate") == null ||
                    request.Parameters["acadamaeGraduate"].Type != JTokenType.Boolean ||
                    request.Parameters.Property("shieldOther") == null ||
                    request.Parameters["shieldOther"].Type != JTokenType.Boolean ||
                    request.Parameters.Property("expandedSummoning") == null ||
                    request.Parameters["expandedSummoning"].Type != JTokenType.Boolean ||
                    request.Parameters.Property("elvenBranchedSpears") == null ||
                    request.Parameters["elvenBranchedSpears"].Type !=
                        JTokenType.Boolean ||
                    request.Parameters.Property("easternWeapons") == null ||
                    request.Parameters["easternWeapons"].Type != JTokenType.Boolean ||
                    request.Parameters.Property("brownFurTransmuter") == null ||
                    request.Parameters["brownFurTransmuter"].Type !=
                        JTokenType.Boolean ||
                    request.Parameters.Property("urbanBarbarian") == null ||
                    request.Parameters["urbanBarbarian"].Type !=
                        JTokenType.Boolean ||
                    request.Parameters.Property("bodyguardFeats") == null ||
                    request.Parameters["bodyguardFeats"].Type !=
                        JTokenType.Boolean ||
                    request.Parameters.Property(
                        "protectionFromAlignmentControlImmunity") == null ||
                    request.Parameters[
                        "protectionFromAlignmentControlImmunity"].Type !=
                        JTokenType.Boolean ||
                    request.Parameters.Property("elementalRaces") == null ||
                    request.Parameters["elementalRaces"].Type !=
                        JTokenType.Boolean ||
                    request.Parameters.Property("teleportationSpells") == null ||
                    request.Parameters["teleportationSpells"].Type != JTokenType.Boolean ||
                    request.Parameters.Property("magicCircleSpells") == null ||
                    request.Parameters["magicCircleSpells"].Type != JTokenType.Boolean)
                    return "module-states-required";
            }
            else if (request.Scenario == RuntimeTestScenarioCatalog
                .ObserveKmgCompatibilityAssetAttribution)
            {
                if (request.MainMenuTimeoutSeconds != 0 ||
                    request.ActionResolutionTimeoutSeconds != 0 ||
                    request.ActionInvocationTimeoutSeconds != 0 ||
                    request.DescriptorResolutionTimeoutSeconds != 0 ||
                    request.LoadEntryTimeoutSeconds != 0 ||
                    request.FingerprintTimeoutSeconds != 0)
                    return "scenario-timeouts-not-allowed";
                if (request.Parameters == null || request.Parameters.Count != 1 ||
                    request.Parameters.Property("assetConfiguration") == null ||
                    request.Parameters["assetConfiguration"].Type !=
                        JTokenType.String)
                    return "asset-configuration-required";
                CompatibilityAssetAttributionPlan plan;
                if (!CompatibilityAssetAttributionPlan.TryResolve(
                    (string)request.Parameters["assetConfiguration"], out plan))
                    return "asset-configuration-not-allowed";
            }
            else
            {
                if (request.MainMenuTimeoutSeconds != 0 ||
                    request.ActionResolutionTimeoutSeconds != 0 ||
                    request.ActionInvocationTimeoutSeconds != 0 ||
                    request.DescriptorResolutionTimeoutSeconds != 0 ||
                    request.LoadEntryTimeoutSeconds != 0 ||
                    request.FingerprintTimeoutSeconds != 0)
                    return "scenario-timeouts-not-allowed";
                bool elementalOffCreator = IsElementalOffCreatorScope(request);
                if (elementalOffCreator && !request.ExitAfterCompletion) return "elemental-off-creator-exit-required";
                bool iconControl = IconCensusControlPolicy.IsControl(request.Scenario, request.ExitAfterCompletion, request.Parameters);
                if (!elementalOffCreator && !iconControl && !DeclaredProviderPolicy.IsDeclaration(request.Scenario, request.Parameters) && (request.Parameters == null || request.Parameters.Count != 0))
                    return "parameters-not-allowed";
            }

            string evidence;
            try
            {
                evidence = Path.GetFullPath(request.EvidenceDirectory).TrimEnd('\\');
            }
            catch
            {
                return "evidence-path-invalid";
            }
            string root = Path.GetFullPath(RuntimeTestRequest.EvidenceRoot).TrimEnd('\\');
            if (!evidence.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase))
                return "evidence-path-outside-root";
            if (!Directory.Exists(evidence))
                return "evidence-directory-missing";
            if (ContainsReparsePoint(evidence, root))
                return "evidence-path-reparse-point";
            if (File.Exists(Path.Combine(evidence, "runtime-result.json")) ||
                File.Exists(Path.Combine(root, ".kmg-run-" + request.RunId)))
                return "run-id-duplicate";

            request.EvidenceDirectory = evidence;
            return null;
        }

        private static bool ValidStageTimeout(int seconds)
        {
            return seconds >= 5 && seconds <= 1800;
        }

        private static bool ContainsReparsePoint(string path, string root)
        {
            var current = new DirectoryInfo(path);
            while (current != null)
            {
                if ((current.Attributes & FileAttributes.ReparsePoint) != 0)
                    return true;
                if (current.FullName.TrimEnd('\\').Equals(
                    root, StringComparison.OrdinalIgnoreCase))
                    return false;
                current = current.Parent;
            }
            return true;
        }

        private static bool IsValidRunId(string runId)
        {
            if (string.IsNullOrWhiteSpace(runId) || runId.Length > 100)
                return false;
            foreach (char character in runId)
            {
                bool valid = character >= 'a' && character <= 'z' ||
                    character >= 'A' && character <= 'Z' ||
                    character >= '0' && character <= '9' ||
                    character == '.' || character == '_' || character == '-';
                if (!valid) return false;
            }
            return true;
        }

        private static void RejectUnknownMembers(JObject document)
        {
            var allowed = new HashSet<string>(AllowedMembers, StringComparer.Ordinal);
            foreach (JProperty property in document.Properties())
            {
                if (!allowed.Contains(property.Name))
                    throw new JsonSerializationException("Unknown request member.");
            }
        }

        private static void EnsureNoDuplicateProperties(string json)
        {
            using (var text = new StringReader(json))
            using (var reader = new JsonTextReader(text))
            {
                var scopes = new Stack<HashSet<string>>();
                while (reader.Read())
                {
                    if (reader.TokenType == JsonToken.StartObject)
                        scopes.Push(new HashSet<string>(StringComparer.Ordinal));
                    else if (reader.TokenType == JsonToken.EndObject)
                        scopes.Pop();
                    else if (reader.TokenType == JsonToken.PropertyName)
                    {
                        if (scopes.Count == 0 || !scopes.Peek().Add((string)reader.Value))
                            throw new JsonReaderException("Duplicate JSON property.");
                    }
                }
            }
        }

        private static RuntimeTestRequestDecision Reject(string reason, string path)
        {
            return new RuntimeTestRequestDecision(false, reason, SafeFileName(path), null,
                FailedStage(reason), string.Empty);
        }

        private static string FailedStage(string reason)
        {
            if (reason == "request-file-missing" || reason == "request-read-failed")
                return "request-file-opened";
            if (reason == "invalid-json" || reason == "request-invalid")
                return "request-json-parsed";
            if (reason == "schema-version-invalid")
                return "request-schema-valid";
            if (reason == "mod-version-mismatch")
                return "expected-version-valid";
            if (reason == "scenario-not-allowed")
                return "scenario-allowlisted";
            if (reason == "save-name-required" ||
                reason == "save-name-not-allowed" ||
                reason == "baseline-save-forbidden")
                return "save-name-valid";
            return "request-accepted";
        }

        private static string SafeFileName(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return string.Empty;
            try { return Path.GetFileName(path); }
            catch { return string.Empty; }
        }
    }
}
