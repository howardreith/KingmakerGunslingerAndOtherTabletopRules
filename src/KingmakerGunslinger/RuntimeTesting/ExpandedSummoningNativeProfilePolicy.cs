using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.RuntimeTesting
{
    // Admission to a save-free first-level fixture must never replace a
    // campaign, import a save or leave its game process open.
    public static class ExpandedSummoningNativeProfilePolicy
    {
        internal const string Sprint39OverhaulIndoorPhase = "summon-overhaul-indoor";
        // Visual closeout: static interior mixed group, close-ups, hover picks and a confined move.
        internal const string Sprint39VisualCloseoutPhase = "summon-visual-closeout";
        internal const string TabletopS4KytonInteriorPhase = "tabletop-s4-kyton-interior";
        internal const string TabletopS4KytonOutdoorPhase = "tabletop-s4-kyton-outdoor";
        internal const string TabletopS4KytonDaylightIdlePhase = "tabletop-s4-kyton-daylight-idle";
        internal const string TabletopS4KytonMansionDialog = "92fb2c819ba16a24eaa73351e9708523";
        // Tabletop follow-up Sprint 5, VIS-07: Salamander, Viper and Constrictor
        // locomotion in the bright outdoor Default fixture (the Sprint39 name is
        // only the guarded declaration pattern).
        internal const string Sprint39TabletopFiveLocomotionPhase = "tabletop-s5-locomotion";
        // Tabletop follow-up Sprint 5, VIS-08: Vrock wings, Kyton chains and selected flyer families in the bright outdoor Default fixture (the Sprint39 name is only the guarded declaration pattern).
        internal const string Sprint39TabletopFiveFlyersPhase = "tabletop-s5-flyers";
        // Tabletop follow-up Sprint 5, VIS-10: Babau readability in the dim mansion interior (the Sprint39 name is only the guarded declaration pattern).
        internal const string Sprint39TabletopFiveBabauDimPhase = "tabletop-s5-babau-dim";
        // ... and its bright outdoor Default control.
        internal const string Sprint39TabletopFiveBabauBrightPhase = "tabletop-s5-babau-bright";
        // Tabletop follow-up Sprint 5, VIS-10: crowd hover and targeting beside a Huge demon in the bright outdoor Default fixture (the Sprint39 name is only the guarded declaration pattern).
        internal const string Sprint39TabletopFiveCrowdHoverPhase = "tabletop-s5-crowd-hover";
        // Repair R1 (owner manual playtest): one save-free static-interior
        // observation of the five release cuts on fresh summons, the live
        // publication surface and the load fixer on an induced pre-R1 state.
        // The Sprint39 name is only the guarded declaration pattern.
        internal const string Sprint39PlaytestCutsPhase = "summon-playtest-r1-cuts";
        internal const string Sprint39PlaytestFearPhase = "summon-playtest-r2-fear";
        internal const string Sprint39PlaytestUiPhase = "summon-playtest-r3-ui";
        internal const string Sprint39PlaytestMephitPhase = "summon-playtest-r4-mephit";
        internal const string Sprint39PlaytestMephitFinishPhase = "summon-playtest-r4-finish";
        internal const string Sprint39PlaytestSpellsPhase = "summon-playtest-r5-spells";
        internal const string Sprint39PlaytestPresentationPhase = "summon-playtest-r6-presentation";
        // Repair R7: the three revised models, bright outdoors and in the static interior.
        internal const string Sprint39PlaytestModelsPhase = "summon-playtest-r7-models";
        internal const string Sprint39PlaytestModelsInteriorPhase = "summon-playtest-r7-models-interior";
        // Sprint 7 (S7 T1-T7): Ghaele lifetime, revised models with turns,
        // owned movement-action windows and the impact cue, dust breath and
        // listening samples. Outdoor phases use the native Default fixture.
        internal const string Sprint39S7GhaelePhase = "summon-s7-ghaele";
        internal const string Sprint39S7GhaeleInteriorPhase = "summon-s7-ghaele-interior";
        internal const string Sprint39S7ModelsPhase = "summon-s7-models";
        internal const string Sprint39S7ModelsInteriorPhase = "summon-s7-models-interior";
        internal const string Sprint39S7UiPhase = "summon-s7-ui";
        internal const string Sprint39S7EffectsPhase = "summon-s7-effects";
        // Sprint 7 recovery C3 (R1-F12): the effects phase's mechanics-only selection (no frame capture, native-look comparison
        // or listening samples), for the recovery's native qualification.
        internal const string Sprint39S7EffectsMechanicsPhase = "summon-s7-effects-mechanics";
        internal static bool Sprint7Phase(string phase)
        { return phase == Sprint39S7GhaelePhase || phase == Sprint39S7GhaeleInteriorPhase || phase == Sprint39S7ModelsPhase ||
            phase == Sprint39S7ModelsInteriorPhase || phase == Sprint39S7UiPhase || phase == Sprint39S7EffectsPhase || phase == Sprint39S7EffectsMechanicsPhase; }
        internal static bool Sprint7OutdoorPhase(string phase)
        { return phase == Sprint39S7GhaelePhase || phase == Sprint39S7ModelsPhase || phase == Sprint39S7UiPhase || phase == Sprint39S7EffectsPhase ||
            phase == Sprint39S7EffectsMechanicsPhase; }
        // Alphabetical summon menus: save-free census and real popup rows.
        internal const string Sprint39AlphabeticalMenusPhase = "summon-alphabetical-menus";
        // Cleric alignment: save-free census, real menus and native casts.
        internal const string Sprint39ClericAlignmentPhase = "summon-cleric-alignment";
        // S5 T5 / POL-06: the cleric phase's own setup and cleanup with only its
        // POL-06 cells, so unrelated earlier popups cannot stop them.
        internal const string Sprint39CotwConversionPhase = "summon-pol06-cotw";
        // S5 T6 / RISK-06: the Mastodon's Trample route census and a normal
        // published summon in native real-time and turn-based combat.
        internal const string Sprint39TrampleAiPhase = "summon-risk06-trample-ai";
        // Owner corrections of 2026-11-10: quantity-first menus, no summon
        // Sunder, "Azata, Lillend". Save-free census, real popups, one fresh
        // Storm Giant attack and induced legacy cleanup.
        internal const string Sprint39MenuOrderSunderPhase = "summon-menu-order-sunder";
        // Races Unleashed Spider Summoner completion: real web hit and escape,
        // summoning feats with actual poison saves, and the module-off control.
        internal const string Sprint39SpiderWebPhase = "spider-web";
        internal const string Sprint39SpiderMechanicsPhase = "spider-mechanics";
        internal const string Sprint39SpiderModuleOffPhase = "spider-module-off";
        internal const string Sprint39SpiderRoutesPhase = "spider-routes";
        internal const string Sprint39OverhaulDaylightPhase = "summon-overhaul-daylight";
        internal const string Sprint39OverhaulMotionPhase = "summon-overhaul-motion";
        internal const string Sprint39OverhaulOffPhase = "summon-overhaul-off";
        internal const string Sprint39OverhaulWallPhase = "summon-overhaul-wall";
        internal const string Sprint39WallPlacementPreflightPhase = "summon-wall-placement-preflight";
        // Sprint 4 summon reach: a read-only census of every catalog unit's
        // weapons and native threat probes of representative summons.
        internal const string Sprint39OverhaulReachPhase = "summon-reach-sprint4";
        internal static bool WallFixturePhase(string phase)
        { return phase == Sprint39OverhaulWallPhase || WallPlacementPreflightPhase(phase); }
        internal static bool WallPlacementPreflightPhase(string phase)
        { return phase == Sprint39WallPlacementPreflightPhase; }
        internal const string Sprint32InfernalHealingPhase = "sprint34-infernal-healing";
        internal const string Sprint32InfernalAiPhase = "sprint34-infernal-ai";
        internal const string Sprint32InfernalEffectsPhase = "sprint34-infernal-effects";
        internal const string Sprint32InfernalLifetimePhase = "sprint34-infernal-lifetime";
        internal const string Sprint32InfernalCombatPhase = "sprint34-infernal-combat";
        internal const string Sprint32InfernalRoutesPhase = "sprint34-infernal-routes";
        internal const string Sprint32InfernalMechanicsPhase = "sprint34-infernal-mechanics";
        internal const string Sprint32InfernalBodiesPhase = "sprint34-infernal-bodies";
        internal const string TabletopS4GlaiveNativeGripPhase = "tabletop-s4-glaive-native-grip";
        internal const string TabletopS4GlaiveCorrectedPhase = "tabletop-s4-glaive-corrected";
        internal static bool TabletopS4GlaivePhase(string phase)
        {
            return phase == TabletopS4GlaiveNativeGripPhase || phase == TabletopS4GlaiveCorrectedPhase;
        }
        internal const string Sprint32InfernalEarlyPhase = "sprint34-infernal-early";
        internal const string Sprint35InfernalEarlyPhase = "sprint35-infernal-early";
        internal const string Sprint35InfernalBarbedPhase = "sprint35-infernal-barbed";
        internal const string Sprint35InfernalBarbedCombatPhase = "sprint35-infernal-barbed-combat";
        internal const string Sprint35InfernalBonePhase = "sprint35-infernal-bone";
        internal const string Sprint35InfernalPublicPhase = "sprint35-infernal-public";
        internal const string Sprint36InfernalCorePhase = "sprint36-infernal-core";
        internal const string Sprint36InfernalCombatPhase = "sprint36-infernal-combat";
        internal const string Sprint36InfernalTurnsPhase = "sprint36-infernal-turns";
        internal const string Sprint36InfernalPublicPhase = "sprint36-infernal-public";
        internal const string Sprint37VrockCorePhase = "sprint37-vrock-core";
        internal const string Sprint37VrockSporesPhase = "sprint37-vrock-spores";
        internal const string Sprint37VrockGeometryPhase = "sprint37-vrock-geometry";
        internal const string Sprint37VrockScreechPhase = "sprint37-vrock-screech";
        internal const string Sprint37VrockTurnsPhase = "sprint37-vrock-turns";
        internal const string Sprint37VrockAiPhase = "sprint37-vrock-ai";
        internal const string Sprint37VrockPublicPhase = "sprint37-vrock-public";
        // Every mandatory Sprint 37 mechanics row in one guarded
        // transaction. A release output is built once per commit by
        // design, so separate invocations cannot share one release
        // candidate; this phase is how all rows bind to the same bytes,
        // with one snapshot and one restoration.
        internal const string Sprint37VrockReleasePhase = "sprint37-vrock-release";
        internal const string Sprint38GlabrezuCorePhase = "sprint38-glabrezu-core";
        internal const string Sprint38GlabrezuRendPhase = "sprint38-glabrezu-rend";
        internal const string Sprint38GlabrezuStunPhase = "sprint38-glabrezu-stun";
        internal const string Sprint38GlabrezuSpellsPhase = "sprint38-glabrezu-spells";
        internal const string Sprint38GlabrezuAiPhase = "sprint38-glabrezu-ai";
        internal const string Sprint38GlabrezuPublicPhase = "sprint38-glabrezu-public";
        // Sprint 39. Four phases rather than the Glabrezu's six: this
        // creature has no rend and no separate stun, so its core, its one
        // delayed signature ability, its anti-caster spells and its public
        // route are the whole surface.
        internal const string Sprint40IceDevilEarlyPhase = "sprint40-ice-devil-early";
        internal const string Sprint40IceDevilCombatPhase = "sprint40-ice-devil-combat";
        internal const string Sprint40IceDevilEffectsPhase = "sprint40-ice-devil-effects";
        internal const string Sprint40NalfeshneeRangePhase = "sprint40-nalfeshnee-range";
        internal const string Sprint40IceDevilWallsPhase = "sprint40-ice-devil-walls";
        internal const string Sprint40IceDevilSlowPhase = "sprint40-ice-devil-slow";
        internal const string Sprint40IceDevilPresentationPhase = "sprint40-ice-devil-presentation";
        internal const string Sprint40IceDevilPublicPhase = "sprint40-ice-devil-public";
        internal const string Sprint40IceDevilAiPhase = "sprint40-ice-devil-ai";
        internal const string Sprint40IceDevilSlowTurnPhase = "sprint40-ice-devil-slow-turn";
        internal const string Sprint39NalfeshneeCorePhase = "sprint39-nalfeshnee-core";
        internal const string Sprint39NalfeshneeNimbusPhase = "sprint39-nalfeshnee-nimbus";
        // The second combat mode is its own phase, as every released
        // turns review is. One pass per process keeps the installed
        // turn-based combat mod out of a scene it has never been asked
        // to order, which is what the first combined attempt created.
        internal const string Sprint39NalfeshneeTurnsPhase = "sprint39-nalfeshnee-turns";
        internal const string Sprint39NalfeshneeSpellsPhase = "sprint39-nalfeshnee-spells";
        // The two places this sprint reaches outside its own creature:
        // the native heal action graph every consumer of heal walks, and
        // the authoritative demon set the released Vrock also reads.
        internal const string Sprint39NalfeshneeIntegrationPhase = "sprint39-nalfeshnee-integration";
        internal const string Sprint39NalfeshneePublicPhase = "sprint39-nalfeshnee-public";
        internal const string Sprint39NalfeshneeReleasePhase = "sprint39-nalfeshnee-release";
        // The same reasoning as Sprint 37's release phase: a release output
        // is built once per commit, so separate invocations cannot share one
        // candidate. Every mandatory Sprint 38 mechanics row binds to the
        // same bytes here, under one snapshot and one restoration.
        internal const string Sprint38GlabrezuReleasePhase = "sprint38-glabrezu-release";
        internal const string Sprint32ShadowDrainPhase = "sprint33-drain-observe";
        internal const string Sprint32ShadowPreservationPhase = "sprint33-preservation";
        internal const string Sprint32StalkerPurgePhase = "sprint33-stalker-purge";
        internal const string Sprint32ShadowMotionPhase = "sprint33-shadow-motion";
        internal const string Sprint32ShadowOutsidersPhase = "sprint33-shadow-outsiders";
        internal const string Sprint32SatyrControlPhase = "satyr-control";
        internal const string Sprint32LillendSupportPhase = "lillend-support";
        internal const string Sprint32SatyrTurnPhase = "satyr-turn";
        internal const string Sprint32SatyrAtWillPhase = "satyr-atwill";
        internal const string Sprint32SatyrAtWillTurnPhase = "satyr-atwill-turn";
        internal const string Sprint32LillendTurnPhase = "lillend-turn";
        internal const string Sprint32SuggestionPhase = "optional-suggestion";
        internal const string Sprint32SuggestionTerminalsPhase = "suggestion-terminals";
        internal const string Sprint32SatyrRoutesPhase = "satyr-routes";
        internal const string Sprint32LillendRoutesPhase = "lillend-routes";
        internal const string Sprint32LifecyclePhase = "support-lifecycle";
        internal const string Sprint32DruidInputPhase = "druid-input";
        internal const string Sprint32WizardInputPhase = "wizard-input";
        internal const string Sprint32SorcererInputPhase = "sorcerer-input";
        internal const string Sprint32PerformancePhase = "lillend-performance";
        internal const string Sprint32HoldPhase = "lillend-hold";
        internal const string Sprint32HoldTurnPhase = "lillend-hold-turn";
        internal const string Sprint32ControlsPhase = "lillend-controls";
        internal const string Sprint32ControlsTurnPhase = "lillend-controls-turn";
        internal const string Sprint32GrabPhase = "lillend-grab";
        internal const string Sprint32PresentationPhase = "technical-presentation";
        internal const string Sprint32CantripPhase = "lillend-cantrips";
        internal const string Sprint32FascinatePhase = "lillend-fascinate";
        internal const string Sprint32BardicSuggestionPhase = "lillend-bardic-suggestion";
        internal static bool Sprint40Phase(string phase)
        { return phase == Sprint40IceDevilEarlyPhase ||
            phase == Sprint40IceDevilCombatPhase ||
            phase == Sprint40IceDevilEffectsPhase ||
            phase == Sprint40NalfeshneeRangePhase ||
            phase == Sprint40IceDevilWallsPhase ||
            phase == Sprint40IceDevilSlowPhase ||
            phase == Sprint40IceDevilPresentationPhase ||
            phase == Sprint40IceDevilPublicPhase ||
            phase == Sprint40IceDevilAiPhase ||
            phase == Sprint40IceDevilSlowTurnPhase; }
        /// <summary>
        /// The Sprint 32 review phases admitted to native screen capture
        /// (NativeIconScreenEvidence.Supports consumes this decision): the three
        /// input phases and the listed UI phases, each only as the exact single
        /// parameter of the exact Sprint 32 review scenario.
        /// </summary>
        internal static bool Sprint32ScreenCapturePhase(string phase)
        {
            return Sprint32NativeInputPhase(phase) || phase == Sprint32PresentationPhase || phase == Sprint39PlaytestUiPhase ||
                phase == Sprint39PlaytestMephitPhase || phase == Sprint39PlaytestMephitFinishPhase || phase == Sprint39PlaytestSpellsPhase ||
                phase == Sprint39AlphabeticalMenusPhase || phase == Sprint39ClericAlignmentPhase || phase == Sprint39CotwConversionPhase ||
                phase == Sprint39MenuOrderSunderPhase || phase == Sprint39S7UiPhase;
        }

        internal static bool Sprint32ScreenCaptureAdmitted(string scenario, int parameterCount, string phase)
        {
            return scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint32NativeReview &&
                parameterCount == 1 && Sprint32ScreenCapturePhase(phase);
        }

        internal static bool Sprint32NativeInputPhase(string phase)
        { return phase == Sprint32DruidInputPhase || phase == Sprint32WizardInputPhase || phase == Sprint32SorcererInputPhase; }
        internal static bool Sprint32NativeDefaultPhase(string phase)
        { return Sprint40Phase(phase) || WallFixturePhase(phase) || phase == TabletopS4KytonOutdoorPhase || phase == TabletopS4KytonDaylightIdlePhase || phase == Sprint39OverhaulReachPhase || phase == Sprint39OverhaulDaylightPhase || phase == Sprint39OverhaulMotionPhase || phase == Sprint39OverhaulOffPhase || phase == Sprint32InfernalBodiesPhase || phase == Sprint32ShadowMotionPhase || Sprint32NativeInputPhase(phase) || phase == Sprint32PerformancePhase ||
            phase == Sprint32FascinatePhase || phase == Sprint32BardicSuggestionPhase || phase == Sprint32GrabPhase || phase == Sprint32PresentationPhase || phase == Sprint32SuggestionTerminalsPhase ||
            // Repair R3: actual HUD/description screens need the established
            // non-narrative Oleg outdoor fixture, not the mansion storybook.
            phase == Sprint39PlaytestUiPhase ||
            // Repair R4: the mephit breath/flash casts and their screens use
            // the same non-narrative outdoor fixture.
            phase == Sprint39PlaytestMephitPhase || phase == Sprint39PlaytestMephitFinishPhase ||
            // Repair R5: provider spells, trample, Charge and their screens.
            phase == Sprint39PlaytestSpellsPhase ||
            // Repair R6: motion, effects and audio cues.
            phase == Sprint39PlaytestPresentationPhase ||
            // Repair R7: revised models in the bright outdoor fixture.
            phase == Sprint39PlaytestModelsPhase ||
            phase == Sprint39AlphabeticalMenusPhase ||
            phase == Sprint39ClericAlignmentPhase || phase == Sprint39CotwConversionPhase ||
            phase == Sprint39TrampleAiPhase ||
            phase == Sprint39MenuOrderSunderPhase || Sprint7OutdoorPhase(phase) || TabletopS4GlaivePhase(phase) ||
            phase == Sprint39TabletopFiveLocomotionPhase ||
            phase == Sprint39TabletopFiveFlyersPhase ||
            phase == Sprint39TabletopFiveBabauBrightPhase ||
            phase == Sprint39TabletopFiveCrowdHoverPhase; }
        // Repair R3 observer: a capture surface is owned only in the exact
        // native Default scope, without narrative, with no unrelated native
        // modal (desktop DialogMessageBox.IsShown), and on its exact surface.
        internal static bool SummonPlaytestR3SurfaceOwned(bool nativeDefault, bool narrativeFree, bool unrelatedModal, bool exactSurface)
        { return nativeDefault && narrativeFree && !unrelatedModal && exactSurface; }
        internal static bool Sprint32NativeDefaultOutdoor(string scenario, string phase)
        { return scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint32NativeReview && Sprint32NativeDefaultPhase(phase); }
        internal static bool Sprint32Phase(string phase)
        { return Sprint40Phase(phase) || phase == Sprint32InfernalHealingPhase || phase == Sprint32InfernalAiPhase || phase == Sprint32InfernalEffectsPhase || phase == Sprint32InfernalLifetimePhase || phase == Sprint32InfernalCombatPhase || phase == Sprint32InfernalRoutesPhase || phase == Sprint32InfernalMechanicsPhase || phase == Sprint32InfernalEarlyPhase || phase == Sprint35InfernalEarlyPhase || phase == Sprint35InfernalBarbedPhase || phase == Sprint35InfernalBarbedCombatPhase || phase == Sprint35InfernalBonePhase || phase == Sprint35InfernalPublicPhase || phase == Sprint36InfernalCorePhase || phase == Sprint36InfernalCombatPhase || phase == Sprint36InfernalTurnsPhase || phase == Sprint36InfernalPublicPhase || phase == Sprint37VrockCorePhase || phase == Sprint37VrockSporesPhase || phase == Sprint37VrockGeometryPhase || phase == Sprint37VrockScreechPhase || phase == Sprint37VrockTurnsPhase || phase == Sprint37VrockAiPhase || phase == Sprint37VrockPublicPhase || phase == Sprint37VrockReleasePhase || phase == Sprint38GlabrezuCorePhase || phase == Sprint38GlabrezuRendPhase || phase == Sprint38GlabrezuStunPhase || phase == Sprint38GlabrezuSpellsPhase || phase == Sprint38GlabrezuAiPhase || phase == Sprint38GlabrezuPublicPhase || phase == Sprint38GlabrezuReleasePhase || phase == Sprint39NalfeshneeCorePhase || phase == Sprint39NalfeshneeNimbusPhase || phase == Sprint39NalfeshneeTurnsPhase || phase == Sprint39NalfeshneeSpellsPhase || phase == Sprint39NalfeshneeIntegrationPhase || phase == Sprint39NalfeshneePublicPhase || phase == Sprint39NalfeshneeReleasePhase || phase == Sprint32ShadowDrainPhase || phase == Sprint32ShadowPreservationPhase || phase == Sprint32StalkerPurgePhase || phase == Sprint32ShadowOutsidersPhase || phase == Sprint32SatyrControlPhase || phase == Sprint32LillendSupportPhase ||
            phase == TabletopS4KytonInteriorPhase || phase == Sprint39TabletopFiveBabauDimPhase || phase == Sprint39OverhaulIndoorPhase || phase == Sprint39VisualCloseoutPhase || phase == Sprint39PlaytestModelsPhase || phase == Sprint39AlphabeticalMenusPhase || phase == Sprint39ClericAlignmentPhase || phase == Sprint39CotwConversionPhase || phase == Sprint39TrampleAiPhase || phase == Sprint39MenuOrderSunderPhase || phase == Sprint39SpiderWebPhase || phase == Sprint39SpiderMechanicsPhase || phase == Sprint39SpiderModuleOffPhase || phase == Sprint39SpiderRoutesPhase || phase == Sprint39PlaytestModelsInteriorPhase || phase == Sprint39PlaytestPresentationPhase || phase == Sprint39PlaytestCutsPhase || phase == Sprint39PlaytestFearPhase || phase == Sprint39PlaytestUiPhase || phase == Sprint39PlaytestMephitPhase || phase == Sprint39PlaytestMephitFinishPhase || phase == Sprint39PlaytestSpellsPhase || phase == Sprint32SatyrTurnPhase || phase == Sprint32LillendTurnPhase || phase == Sprint32SuggestionPhase ||
            phase == Sprint32SatyrRoutesPhase || phase == Sprint32LillendRoutesPhase || phase == Sprint32LifecyclePhase ||
            phase == Sprint32CantripPhase || phase == Sprint32HoldPhase || phase == Sprint32HoldTurnPhase ||
            phase == Sprint32ControlsPhase || phase == Sprint32ControlsTurnPhase ||
            phase == Sprint32SatyrAtWillPhase ||
            phase == Sprint32SatyrAtWillTurnPhase || Sprint32NativeDefaultPhase(phase) || Sprint7Phase(phase); }
        internal const string OutsiderBodyPhase = "outsider-bodies";
        internal const string SourceLifecyclePhase = "source-lifecycle";
        internal const string DefenseConsumersPhase = "defense-consumers";
        internal const string DretchMeleePhase = "dretch-melee";
        internal const string DretchMeleeAiPhase = "dretch-melee-ai";
        internal const string HoundSinglePhase = "hound-single";
        internal const string HoundAiPhase = "hound-ai";
        internal const string HoundTurnPhase = "hound-turn";
        internal const string HoundDisarmPhase = "hound-disarm";
        internal const string SharedCirclesPhase = "shared-circles";
        internal const string ArchonBoundariesPhase = "archon-boundaries";
        internal const string PublicRoutesPhase = "public-routes";
        internal const string LanternRayPhase = "lantern-rays";
        internal const string LanternBodyPhase = "lantern-body";
        internal const string AstralCorePhase = "astral-core";
        internal const string AstralHammerPhase = "astral-hammer";
        internal const string AstralBladePhase = "astral-blade";
        internal const string AstralSupportPhase = "astral-support";
        internal const string AstralAtWillPhase = "astral-atwill";
        internal const string AstralSmitePhase = "astral-smite";
        internal const string AstralDispelPhase = "astral-dispel";
        internal const string TrumpetDispelPhase = "trumpet-dispel";
        internal const string TrumpetBlastPhase = "trumpet-blast";
        internal const string TrumpetBlastAiPhase = "trumpet-blast-ai";
        internal const string TrumpetBlastAiSafePhase = "trumpet-blast-ai-safe";
        internal const string DispelUiCase = "sprints30-31-dispel-ui";
        internal const string DispelUiCreatures = "trumpet-archon,astral-deva";
        // Fixed supported subcases; requests cannot supply code or ordering.
        internal static string[] OutsiderBodySequence
        { get { return new[] { "lemure", "dretch" }; } }

        internal static bool Sprint25Phase(string phase)
        {
            return phase == "rtwp-foundation" || phase == "turn-based-commands" ||
                phase == "rtwp-ai" || phase == "routes" || phase == "visual-lifecycle" ||
                phase == "overrun" || phase == "great-cleave";
        }
        internal static bool Cleanup2Phase(string phase)
        { return phase == "giant-lineup" || phase == "giants-off" || phase == "menus" || phase == "elementals" || phase == "bodies" || phase == "cloth-probe" || phase == "ettin-lifecycle" || phase == "ettin-commands" || phase == "elementals-presentation" || phase == "elementals-console" || phase == "elementals-sources" || phase == "elementals-pin" || phase == "elementals-learning" || phase == "elementals-off" || phase == "menu-adapters" || phase == "scale-prototype" || phase == "tooltips" || phase == "crab-attack" || phase == "production-attacks" || phase == "gorgon-presentation" || phase == "recovery-bodies" || phase == "creature-commands" || phase == "alternate-console" || phase == "shared-controls"; }
        internal static bool Sprint28Phase(string phase)
        {
            return phase == "profiles" || phase == "modes" ||
                phase == "commands" || phase == "turns" || phase == "ownership" ||
                phase == "disarm" || phase == "catch" || phase == "ai" ||
                phase == "ai-turns" || phase == "cleave" || phase == "routes";
        }
        internal static bool Sprints30And31Phase(string phase)
        { return phase == "final-integration" || phase == "boundary-lemure" || phase == "boundary-dretch" || phase == "boundary-hound-archon" || phase == "boundary-lantern-archon" || phase == "boundary-astral-deva" || phase == "boundary-trumpet-archon" || phase == "celestial-cleave" || phase == PublicRoutesPhase || phase == ArchonBoundariesPhase || phase == HoundDisarmPhase || phase == SharedCirclesPhase || phase == HoundSinglePhase || phase == HoundAiPhase || phase == HoundTurnPhase || phase == DretchMeleePhase || phase == DretchMeleeAiPhase || phase == DefenseConsumersPhase || phase == SourceLifecyclePhase || phase == RuntimeTestScenarioCatalog.Sprints30And31OutsiderBodyPhase || phase == RuntimeTestScenarioCatalog.Sprints30And31LanternRayPhase || phase == RuntimeTestScenarioCatalog.Sprints30And31LanternBodyPhase || phase == RuntimeTestScenarioCatalog.Sprints30And31AstralCorePhase || phase == RuntimeTestScenarioCatalog.Sprints30And31AstralHammerPhase || phase == RuntimeTestScenarioCatalog.Sprints30And31AstralBladePhase || phase == RuntimeTestScenarioCatalog.Sprints30And31AstralSupportPhase || phase == RuntimeTestScenarioCatalog.Sprints30And31AstralAtWillPhase || phase == RuntimeTestScenarioCatalog.Sprints30And31AstralSmitePhase || phase == RuntimeTestScenarioCatalog.Sprints30And31AstralDispelPhase || phase == RuntimeTestScenarioCatalog.Sprints30And31TrumpetDispelPhase || phase == "bootstrap" || phase == "lemure-core" || phase == "lemure-full" || phase == "lemure-ai" || phase == "dretch-cloud" || phase == "dretch-ai" || phase == "dretch-ai-ally" || phase == "archon-core" || phase == "archon-hound" || phase == "hound-armed" || phase == "hound-natural" || phase == "trumpet-book" || phase == "trumpet-book-turn" || phase == "trumpet-caster" || phase == TrumpetBlastPhase || phase == TrumpetBlastAiPhase || phase == TrumpetBlastAiSafePhase; }
        internal static bool Sprints30And31Outdoor(string scenario, string phase)
        {
            return scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprints30And31NativeReview &&
                phase == TrumpetBlastAiSafePhase;
        }
        internal static bool Sprints30And31DispelUi(bool automaticExit,
            string scenario, int parameterCount, string saveName,
            string creatures, string reviewCase)
        {
            return automaticExit && parameterCount == 3 &&
                scenario == RuntimeTestScenarioCatalog.WorkingSaveExpandedSummoningCreatureReview &&
                saveName == "KMG_AUTOMATION_WORKING" &&
                creatures == RuntimeTestScenarioCatalog.Sprints30And31DispelUiCreatures &&
                reviewCase == RuntimeTestScenarioCatalog.Sprints30And31DispelUiCase;
        }
        // Exact presentation diagnostics observed alongside a successful
        // native Working load. All native load/JSON/identity predicates still
        // apply; other errors, exceptions, traces and overflow remain blocking.
        public static bool WorkingUiPresentationDiagnostic(bool error,
            string message, string trace)
        {
            if (!error || !string.IsNullOrEmpty(trace)) return false;
            return message == @"The AssetBundle 'StreamingAssets\Bundles\common_assets' can't be loaded because another AssetBundle with the same files is already loaded." ||
                message == @"The AssetBundle 'StreamingAssets\Bundles\equipment_bundle' can't be loaded because another AssetBundle with the same files is already loaded." ||
                message == "FogOfWarStaticMaskHolder bounds is not completely placed inside in LocationMaskRenderer bounds [JamandisMansion_Mechanics]";
        }
        internal static bool Sprint29Phase(string phase)
        { return phase == "profiles" || phase == "modes" ||
            phase == "commands" || phase == "turns" ||
            phase == "cloud-magic" || phase == "storm-magic" ||
            phase == "ai" || phase == "ai-turns" ||
            phase == "items" || phase == "disarm" ||
            phase == "awesome" || phase == "awesome-turn" ||
            phase == "catch" || phase == "cleave" ||
            phase == "vital" || phase == "vital-turn" ||
            phase == "routes"; }
        internal static bool Sprint27Phase(string phase)
        {
            return phase == "rtwp-foundation" || phase == "pounce-rtwp" ||
                phase == "pounce-turn-based" || phase == "turn-based-abort" || phase == "turn-based-target-loss" || phase == "rtwp-ai" || phase == "charge-boundaries" || phase == "visual-lifecycle" || phase == "routes" ||
                phase == "outdoor-locomotion" || phase == "shared-controls" || phase == "expiry-boundary" || phase == "qualification-combat" || phase == "qualification-presentation";
        }
        internal static bool Sprint26Phase(string phase)
        {
            return phase == "rtwp-foundation" ||
                phase == "turn-based-commands" ||
                phase == "gorgon-breath-rtwp" ||
                phase == "gorgon-breath-turn-based" ||
                phase == "bulette-leap-rtwp" ||
                phase == "bulette-leap-turn-based" ||
                phase == "rtwp-ai" ||
                phase == "routes" ||
                phase == "visual-lifecycle";
        }

        public static bool BiteArmorControl(bool biteWeapon, bool firstHit,
            bool secondHit, bool dismantled, bool exactArmorUnchanged)
        {
            // Sprint 21 requires both claws. Two bites are a negative control.
            return biteWeapon && firstHit && secondHit && !dismantled && exactArmorUnchanged;
        }
        public static bool ContactAttemptExposed(bool grappleAttempt, bool nativeHoldPrevented,
            bool reaction, bool exactDc, bool exactSource)
        {
            // AutoFailure skips native maneuver execution. Its uninitialized
            // Success getter can still report 0 >= 0; that is not a held grapple.
            return grappleAttempt && nativeHoldPrevented && reaction && exactDc && exactSource;
        }
        public static bool OneOutcomePerEligibleView(int observed, int eligible, int attached,
            int outcomesBefore, int outcomesAfter)
        {
            // The shared observation ring is bounded at 256. Refuse saturation
            // rather than treating its count as a monotonic event counter.
            return eligible > 0 && observed == eligible && attached == eligible &&
                outcomesBefore >= 0 && outcomesAfter < 256;
        }
        public static bool ReadyForWorldLoad(bool entryCallback, bool registeredBaseScene, bool nativeLoadingOwnsEntry)
        {
            return entryCallback && registeredBaseScene && nativeLoadingOwnsEntry;
        }
        public static bool StartupComplete(int nativeStarters, bool progressPresent, bool progressActive)
        {
            // Native GameStarter hides this object only at its startup epilogue.
            return nativeStarters == 1 && progressPresent && !progressActive;
        }
        public static bool ReadyForMechanics(bool baseMechanicsLoaded, bool exactArea,
            bool loadedAreaState, bool mainCharacter, bool partyWithHoldingState)
        {
            return baseMechanicsLoaded && exactArea && loadedAreaState && mainCharacter && partyWithHoldingState;
        }
        public static bool SaveFreeParameterScope(string scenario,
            int parameters, string reviewPhase, string kytonCleanupControl = null)
        {
            if (kytonCleanupControl != null)
                return scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint32NativeReview &&
                    KytonCleanupControlAllowed(reviewPhase, kytonCleanupControl, true, parameters);
            if (scenario == RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningNativeProfile ||
                scenario == RuntimeTestScenarioCatalog
                    .DisposableAlternateSummoningPlayerPaths ||
                scenario == RuntimeTestScenarioCatalog
                    .DisposableInheritedTemplateCasts)
                return parameters == 0 && reviewPhase == null;
            if (scenario == RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningSprint22NativeReview)
                return parameters == 1 && (reviewPhase ==
                    "rtwp-foundation" || reviewPhase ==
                    "turn-based-control");
            if (scenario == RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningSprint23NativeReview)
                return parameters == 1 && (reviewPhase ==
                    "rtwp-foundation" || reviewPhase ==
                    "turn-based-control" || reviewPhase ==
                    "charge-rounding-rtwp" || reviewPhase ==
                    "charge-rounding-turn-based");
            if (scenario == RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningSprint24NativeReview)
                return parameters == 1 && (reviewPhase ==
                    "rtwp-foundation" || reviewPhase ==
                    "rtwp-deinonychus" || reviewPhase ==
                    "turn-based-deinonychus" || reviewPhase ==
                    "rtwp-tyrannosaurus" || reviewPhase ==
                    "turn-based-tyrannosaurus" || reviewPhase ==
                    "visual-lifecycle" || reviewPhase ==
                    "shared-controls");
            if (scenario == RuntimeTestScenarioCatalog
                    .DisposableExpandedSummoningSprint25NativeReview)
                return parameters == 1 && Sprint25Phase(reviewPhase);
            if (scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint26NativeReview)
                return parameters == 1 && Sprint26Phase(reviewPhase);
            if (scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint27NativeReview)
                return parameters == 1 && Sprint27Phase(reviewPhase);
            if (scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint28NativeReview)
                return parameters == 1 && Sprint28Phase(reviewPhase);
            if (scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint29NativeReview)
                return parameters == 1 && Sprint29Phase(reviewPhase);
            if (scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint32NativeReview)
                return parameters == 1 && Sprint32Phase(reviewPhase);
            if (scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprints30And31NativeReview)
                return parameters == 1 && Sprints30And31Phase(reviewPhase);
            if (scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningCleanup2NativeReview)
                return parameters == 1 && Cleanup2Phase(reviewPhase);
            return false;
        }
        public static bool CanStart(bool automaticExit, string scenario,
            int parameters, string reviewPhase,
            int worldUnits, int partyCharacters, int crossSceneEntities,
            bool loadedArea, bool mainCharacter, bool importSave,
            bool pendingNewGameUnit, bool idleSubscribedMenu, string kytonCleanupControl = null)
        {
            return automaticExit && SaveFreeParameterScope(scenario,
                parameters, reviewPhase, kytonCleanupControl) && worldUnits == 0 &&
                partyCharacters == 0 && crossSceneEntities == 0 && !loadedArea &&
                !mainCharacter && !importSave && !pendingNewGameUnit && idleSubscribedMenu;
        }

        internal static IEnumerable<int> AdvanceOwnedKytonDaylight(Func<bool> ownsMode, IEnumerable<int> actions)
        {
            using (var steps = actions.GetEnumerator())
            {
                while (true)
                {
                    if (!ownsMode())
                        throw new InvalidOperationException("Kyton daylight native Default ownership changed.");
                    if (!steps.MoveNext()) yield break;
                    yield return steps.Current;
                }
            }
        }

        internal static bool IsKytonComparison(string phase)
        {
            return phase == TabletopS4KytonInteriorPhase || phase == TabletopS4KytonOutdoorPhase ||
                phase == TabletopS4KytonDaylightIdlePhase;
        }

        internal static bool KytonNarrativeAdmitted(string phase, bool controllerPresent, string liveDialog, bool overlayAbsent)
        {
            if (!controllerPresent) return false;
            if (phase == TabletopS4KytonInteriorPhase) return liveDialog == TabletopS4KytonMansionDialog;
            return (phase == TabletopS4KytonOutdoorPhase || phase == TabletopS4KytonDaylightIdlePhase) &&
                liveDialog == null && overlayAbsent;
        }

        internal static bool KytonInputAdmitted(bool exactHandler, bool selectionPresent, bool unrelatedModalShown)
            => exactHandler && !selectionPresent && !unrelatedModalShown;

        internal static bool TickFixtureDestroyer(Func<bool> ownsWorld, Action tick)
        {
            if (!ownsWorld()) return false;
            tick();
            return true;
        }

        internal static int RemoveOwnedCreation<T>(IList<T> queue, object actor, object scene,
            Func<T, object> entity, Func<T, object> target)
        {
            int removed = 0;
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                if (!ReferenceEquals(entity(queue[i]), actor) || !ReferenceEquals(target(queue[i]), scene)) continue;
                queue.RemoveAt(i);
                removed++;
            }
            return removed;
        }

        internal static bool UsesKytonFixtureTeardown(string phase)
        {
            return IsKytonComparison(phase) || phase == Sprint32InfernalBodiesPhase ||
                phase == Sprint39OverhaulMotionPhase;
        }

        internal static bool KytonCleanupControlAllowed(string phase, string control, bool exitAfterCompletion, int parameterCount)
        {
            return exitAfterCompletion && parameterCount == 2 &&
                (phase == TabletopS4KytonOutdoorPhase &&
                 (control == "queued-target" || control == "motion-replacement" || control == "first-area-replacement" ||
                    control == "first-area-outdoor-empty-dialog" || control == "first-area-outdoor-default" ||
                    control == "delayed-dispatch-replacement" || control == "entry-menu-abort" ||
                    control == "entry-poll-expiry" || control == "entry-handoff-deadline" ||
                    control == "entry-menu-replacement" || control == "entry-finalization-write-failure" ||
                    control == "entry-waiter-expiry" || control == "entry-terminal-marker-failure" ||
                    control == "entry-late-receipt-write-failure" || control == "entry-summary-write-failure" ||
                    control == "entry-before-loader-registration-expiry" || control == "entry-occupied-summary" ||
                    control == "entry-matched-paused" || control == "queued-target-input" || control == "queued-target-dispose-input") ||
                 phase == TabletopS4KytonDaylightIdlePhase &&
                 (control == "iterator-same-world" || control == "iterator-replacement" || control == "residual-ownership" ||
                    control == "iterator-mode-replacement" || control == "iterator-modal-recovery" ||
                    control == "iterator-targeting-recovery" || control == "iterator-narrative-recovery" ||
                    control == "iterator-narrative-setup-fault" || control == "iterator-narrative-progress-fault" ||
                    control == "iterator-control-setting-input" || control == "iterator-presentation-placement-grid" ||
                    control == "iterator-narrative-lost-surface") ||
                 phase == TabletopS4KytonInteriorPhase &&
                 (control == "matched-clock-main-replacement" || control == "matched-clock-mode-replacement" ||
                    control == "matched-clock-input-replacement" || control == "matched-clock-same-world" || control == "iterator-interior-input" ||
                    control == "first-area-interior-dialog") ||
                 phase == Sprint32InfernalBodiesPhase && (control == "shared-residual-ownership" ||
                    control == "shared-setup-replacement" || control == "shared-advance-replacement" || control == "shared-lease-contact" ||
                    control == "shared-mode-contact" || control == "shared-two-actor-retirement" || control == "shared-combat-input") ||
                 phase == Sprint39OverhaulMotionPhase &&
                    (control == "overhaul-residual-ownership" || control == "overhaul-unwind-replacement" ||
                     control == "overhaul-interlease-replacement" || control == "overhaul-interlease-mode" ||
                     control == "overhaul-interlease-input" || control == "overhaul-first-pulse-input" ||
                     control == "overhaul-interlease-same-context" || control == "overhaul-startup-input" ||
                     control == "overhaul-active-lease-input" || control == "overhaul-early-input-return" ||
                     control == "overhaul-startup-narrative" || control == "overhaul-caster-queue-input" ||
                     control == "overhaul-settings-input" || control == "overhaul-pushed-modal" ||
                     control == "overhaul-startup-expiry" || control == "overhaul-phase-activation-input" ||
                     control == "overhaul-settings-early-input" || control == "overhaul-lease-modal-intake" ||
                     control == "overhaul-lease-pop-input" || control == "overhaul-lease-push-input" ||
                     control == "overhaul-lease-push-hand-equipment" || control == "overhaul-idle-dialog-intake" ||
                     control == "overhaul-residual-callback" || control == "overhaul-cast-input" ||
                     control == "overhaul-residual-census" || control == "overhaul-residual-setup-fault" ||
                     control == "overhaul-residual-resume" || control == "overhaul-residual-deferred-fault" ||
                     control == "overhaul-synchronous-census" || control == "overhaul-residual-queue" ||
                     control == "overhaul-placement-input" || control == "overhaul-late-queue" || control == "overhaul-final-census" ||
                     control == "overhaul-residual-acquisition-input" || control == "overhaul-recovery-write-fault" ||
                     control == "overhaul-lease-push-throws" || control == "overhaul-independent-retirement-takeover" ||
                     control == "overhaul-terminal-dialog-input"));
        }

        internal sealed class KytonComparisonOwnership
        {
            private readonly string _phase;
            private readonly Func<string, bool> _fixtureCurrent;
            internal string Interruption { get; private set; }

            internal KytonComparisonOwnership(string phase, Func<string, bool> fixtureCurrent)
            {
                _phase = phase;
                _fixtureCurrent = fixtureCurrent;
            }

            internal bool Current(string boundary)
            {
                if (Interruption != null) return false;
                bool ownsFixture = false;
                try
                {
                    ownsFixture = _fixtureCurrent(boundary);
                    return ownsFixture;
                }
                finally { if (!ownsFixture) Interruption = boundary; }
            }

            // Restore captured state only in the original live context. This check
            // does not clear a prior refusal or re-admit the request's observer.
            internal bool ContextCurrentForRecovery() => _fixtureCurrent("settlement context");

            internal void Require(string boundary)
            {
                if (!Current(boundary)) throw new InvalidOperationException(
                    _phase + " lost its exact native fixture mode at " + Interruption + ".");
            }

            internal T BeginSetup<T>(Func<T> setup)
            {
                Require("fixture setup");
                return setup();
            }

            internal bool Step(Action advanceClock, Func<bool> observe)
            {
                Require("before clock");
                advanceClock();
                Require("before observer");
                bool continues = observe();
                Require("after observer");
                return continues;
            }

            internal bool AllowNativeDefault(string boundary, Func<bool> ownsNativeDefault)
            {
                if (!Current(boundary + " fixture")) return false;
                bool ownsDefault = false;
                try
                {
                    ownsDefault = ownsNativeDefault();
                    return ownsDefault;
                }
                finally { if (!ownsDefault) Interruption = boundary + " native Default"; }
            }
        }

        internal static bool RestoreFixtureClock<T>(T owner, Func<T> current, TimeSpan intake,
            Func<T, TimeSpan> read, Action<T, TimeSpan> write, Action releaseHooks) where T : class
        {
            bool restored = false;
            try
            {
                if (ReferenceEquals(owner, current()))
                {
                    write(owner, intake);
                    restored = read(owner) == intake;
                }
            }
            finally { releaseHooks(); }
            return restored && ReferenceEquals(owner, current());
        }

        internal static T CompleteFixtureSetup<T>(Func<T> setup, Action releasePartial)
        {
            try { return setup(); }
            catch (Exception setupError)
            {
                try { releasePartial(); }
                catch (Exception cleanupError)
                {
                    throw new AggregateException("Partial fixture construction and cleanup failed.", setupError, cleanupError);
                }
                throw;
            }
        }
    }
}
