<!-- agent-review:v1 enrollment=kmg-codex-v217-firearm-followup-20261226012448-27bf key=r02-review part=1/2 sha256=f440c49101a35ee2608c21c025107d30d64520bb9e52f2221c5a2fe7dcc29367 -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 2 — candidate `6e4f8cd2fd`

**Decision:** `changes_required` — Nine prior findings are resolved. Seven remain open, including a demonstrated Snap Shot failure, incomplete optional-provider protection and missing required native observations. The candidate also introduces an additional gameplay change outside the enrolled mission.

## Continuation for Claude

Address the remaining findings against the enrolled eight-issue mission. Preserve the verified repairs and their existing evidence. Investigate the sight-loss reaction recorded at 134457Z using the same transition and a comparable provider control. The later initially obstructed case does not resolve that failure. Complete the disabled-provider checks, firing-authority and interruption controls, the reported pistol layouts and the dashed-line lifecycle comparison. Reconcile the handoff and reporter draft with the observations actually retained. Keep the Ring of Circumstances gameplay change separate unless the controller records an owner amendment covering it.

Use focused checks and the smallest affected guarded native scenarios. Existing immutable observations can be reused where they contain the necessary measurements. Preserve failed results, package and observer identities, restoration evidence and the distinction between DATA and OLD LAPTOP. No release qualification, merge or reporter contact is requested.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — A recent positive threat can still authorize a shot after sight is lost
- Location: `src/KingmakerGunslinger/Compatibility/CotwFirearmSnapShot.cs:368`; acceptance: —
- Basis: `requirement` — mission,exit:1,evidence:source:evidence/v217-firearm-followup/runs/20261226T155632Z-snap-bounds-candidate.json:293-2173; origin: new_evidence (The retained failed run exposes the unresolved trigger distinction from R1-F1. The replacement observation establishes only the initially obstructed case.)
- Consequence: Loss of sight can produce a firearm reaction from stale engagement information without establishing the qualifying movement required by the mission.
- Evidence: CotwFirearmSnapShot.cs lines 288–385 retain the previous positive threat and treat Disengage as departure. DATA 134457Z lines 483–565 record threatensWithoutWall=true, threatens=false and a completed opportunity hit. The 3439df831 harness inserted the wall after engagement and cleared the sight cache without ordering movement. DATA 155632Z lines 481–494 use the same product DLL with the changed wall setup and record no shot.
- Trigger: A previously threatened foe becomes obscured while still in place, causing the engagement controller to disengage it before the remembered threat expires.
- Expected: A firearm reaction requires a qualifying threat and provocation. Preserve the valid last threatened position when a foe actually departs, and distinguish that from a stationary loss of sight.
- Actual: BeforeDisengage marks every disengagement as leaving. LastThreat accepts the last positive answer for 0.5 game seconds without recording the trigger position or invalidating a subsequent negative sight answer. The earlier wall test recorded an opportunity hit, five damage and a chamber change from one to zero after sight was blocked. The explicit request made later was refused. The replacement test puts the obstruction in place before engagement begins.
- Why it blocks / does not: The mission explicitly requires legitimate movement triggers, sight preservation and rejection of stale opportunities. The previous failing transition remains unexplained on the reviewed product.
- Requested correction: Resolve the sight-loss transition at the dispatch boundary. Preserve the repaired item, hand and target binding and valid walk-away behavior. If this transition is intended provider behavior, establish that with a matched native control and explain the qualifying trigger.
- Requested evidence: Retain unobstructed-to-obstructed and initially obstructed cases with positions, engagement transition, dispatch source, opportunity budget measured before the transition, completed rolls and chamber deltas. Compare a provider bow and an actual walk out of reach.

**R1-F5** · P2 · required_gap · blocks readiness — Extra Discovery still lacks active-provider and identity checks
- Location: `src/KingmakerGunslinger/GunChemist/GunChemistBlueprints.cs:512`; acceptance: —
- Basis: `requirement` — mission,exit:1,evidence:source:evidence/v217-firearm-followup/runs/20261226T155632Z-snap-bounds-candidate.json:91-248; origin: new_evidence (The new negative controls and repaired resolver establish which parts of R1-F5 were corrected and which provider identity checks are still absent.)
- Consequence: A disabled provider's retained selection or a different selection registered under that key can receive Gun Chemist choices and filtering despite the provider being outside the supported contract.
- Evidence: GunChemistBlueprints.cs lines 497–526 and GunChemistDiscoveryView.cs line 18 use the resolved object directly. FirearmFollowUpStatesProbe.cs lines 547–569 disable only Call of the Wild. Its Extra Discovery controls at lines 599–646 cover parent structure without testing a disabled owner or mismatched asset GUID. The DATA contract record lists those same controls.
- Trigger: The library contains a structurally compatible Extra Discovery object while Tweak or Treat is disabled, or the expected key resolves to a different blueprint.
- Expected: Only a verified active provider's ordinary Extra Discovery parent receives the additional choices and filtering. An absent, disabled or ambiguous integration remains untouched.
- Actual: ExtraDiscovery accepts a selection found under the expected dictionary key when its lists and mandatory parent have the expected shape. It never establishes that Tweak or Treat is active or that the returned blueprint has the expected own asset identity. OfferDiscoveries then publishes into both arrays and adds that selection to the discovery filter. The switched-off fixture exercises Call of the Wild only.
- Why it blocks / does not: The ground rules require inactive or incompatible optional integrations to leave other features unchanged. Equivalent parents must be verified before publication and selection filtering.
- Requested correction: Validate the active provider or an explicitly verified equivalent and the selection's registered identity before returning it. Retain the new mandatory-parent and child-prerequisite checks. Refuse incompatibility without changing either list or the filter set.
- Requested evidence: Exercise a loaded but disabled Tweak or Treat with the parent still present and a selection with a mismatched own GUID under the expected key. Show unchanged arrays and filter membership on refusal, alongside the active translated and repeated-registration controls.

**R1-F7** · P1 · evidence_gap · blocks readiness — Snap Shot qualification still omits firing-authority loss and handling-stage target loss
- Location: `tools/LoaderCompatHarness/FirearmSnapShotCasesProbe.cs:36`; acceptance: —
- Basis: `required_evidence` — mission,exit:1,exit:2,evidence:source:evidence/v217-firearm-followup/runs/20261226T155632Z-snap-bounds-candidate.json:293-2173; origin: new_evidence (The new ledger substantially resolves the accounting defects. Inspection of its retained case matrix shows the remaining explicitly required eligibility and interruption controls.)
- Consequence: The suite can pass without proving refusal when class firing authority disappears, preservation of the target during an interrupted reload, or the absence of Swift expenditure on the limited reload route.
- Evidence: FirearmSnapShotCasesProbe.cs lines 29–79 and 123–133 define the complete mutations. FirearmSnapShotProbe.cs line 115 constructs authorized actors, and lines 361 and 465–475 measure two action cooldowns. DATA 155632Z records the corresponding cases. The names feat-lost-before and ordered-feat-lost refer to the provider feat.
- Trigger: A player retains the firearm, Focus and Snap Shot after losing class firing authority, or the provoking target disappears while the reload's answering reaction is outstanding.
- Expected: Establish native refusal for loss of firing authority independently of Snap Shot and Focus ownership, and establish resource and target safety throughout reload handling.
- Actual: The lost-feat cases remove Snap Shot itself. All player reactors are constructed as Gunslingers or Gun Chemists. Target disappearance and death are exercised before the first tick, while the reload-answer cases change the weapon, hand, supply, automatic setting or ability to act. The action ledger samples standard and move cooldowns only.
- Why it blocks / does not: The Snap Shot native-case table specifically requires protection against lost authority and target loss during reload. The free-reload policy also prohibits spending a Swift action out of turn.
- Requested correction: Add the missing authority and pending-reload target-loss cases to the repaired behavioral ledger. Include Swift action state for the limited free reload and its refusal controls. Keep the precise per-user roll and conservation assertions.
- Requested evidence: Show an otherwise qualifying player reactor without class Grit or permanent Alchemical Ordnance, with a zero-current-grit authorized control. Record the result when the provoker is lost during the reload answer. Include chamber, stock, opportunity, action and completed-roll deltas without redirection or premature payment.

**R1-F12** · P2 · evidence_gap · blocks readiness — WFP's disabled state and alternative rendered label location remain unverified
- Location: `tools/LoaderCompatHarness/FirearmFollowUpProbe.cs:1316`; acceptance: —
- Basis: `required_evidence` — mission,exit:1,evidence:source:evidence/v217-firearm-followup/runs/20261226T183435Z-providers-candidate.json:3906-6005; origin: new_evidence (The new rendered-card and translated observations repair much of R1-F12 but reveal the remaining disabled-provider and actual-surface coverage gap.)
- Consequence: A disabled-provider regression or an incorrect rendered hand-use label can pass. The recorded output cannot support the claim that every format and edited group was verified on the drawn card and feat surfaces.
- Evidence: FirearmFollowUpProbe.cs lines 1271–1328 distinguish absent settings, the format loop, the custom read and the single rendered-card call. Lines 1353 and 1393–1398 show the rendered sample and text collection. DATA 183435Z has one drawnCards object per locale, with comparison shield and flail text included. The disabled-provider test in the contracts probe switches Call of the Wild only.
- Trigger: WFP is installed but switched off, or an active configuration moves the group onto the hand-use line or uses an edited group map.
- Expected: Verify absent and disabled WFP independently, with actual rendered output for the supported label locations and effective-map behavior accurately identified.
- Actual: The probe has an absent-settings branch and nine active format combinations. It never exercises a loaded disabled WFP. The nine combinations read tooltip data. The actual RenderedCards call occurs once per locale after both formats have been set to 1 and the custom group has been restored. The renamed-map case reads item values only. CardTexts also deduplicates text and includes comparison equipment.
- Why it blocks / does not: The mission explicitly requires disabled WFP, the alternative label locations and inspection of rendered inventory output. The handoff currently claims broader evidence than the harness produces.
- Requested correction: Exercise the loaded-disabled state and capture the affected rendered label locations, including the hand-use mode. Attribute the displayed text to the tested item and retain occurrence information. Verify or narrow the custom-map and cross-format presentation claims.
- Requested evidence: Supply disabled-provider results and representative drawn subtype and hand-use cards with the expected firearm, real crossbow and Eastern controls. Retain the independent settings matrix, translated UI and measured modifier results already supplied.

**R1-F13** · P2 · evidence_gap · blocks readiness — Stored-pistol observations miss the reported layouts and drawn-world control
- Location: `tools/LoaderCompatHarness/FirearmFollowUpStatesProbe.cs:75`; acceptance: —
- Basis: `required_evidence` — mission,exit:1,evidence:source:evidence/v217-firearm-followup/runs/20261226T141248Z-alone-candidate.json:5110-8407; origin: new_evidence (The expanded observations answer several parts of R1-F13, but their actual layouts and world states leave the reported scenario and drawn-model guarantee unresolved.)
- Consequence: The test can miss the reported set-specific or first-refresh failure and cannot show that hiding a stored pistol preserves the drawn world model.
- Evidence: FirearmFollowUpStatesProbe.cs lines 39–52, 73–80 and 154–200 define the layouts and sampling. The original fixture is at FirearmFollowUpProbe.cs line 1441. DATA 141248Z records the expanded settled stages and the cold load. Its selected inventory pistols have visible renderers, while the selected world examples remain stored.
- Trigger: A player switches from a pistol in I to blades in II, opens the inventory during refresh, changes the third set or draws the selected pistol in the world.
- Expected: Reproduce pistol in set I with blades selected in II, with and without the additional set. Observe the first refresh and settled inventory and world states, including an actually drawn firearm.
- Actual: The new two- and three-set fixtures put a Longsword in I and a Pistol in II. The older fixture puts a pistol in I and a musket in II. Opening inventory waits more than 2.5 seconds before the new sampler starts. StoredSlots records the visual slot instead of the parent transform and omits the doll-room flag. In the retained world observations, all ten selected-pistol rows have inHand=false and zero enabled renderers.
- Why it blocks / does not: The mission explicitly requires both reported layouts, first-refresh comparison, selected and drawn visibility and matching views. These are the behaviors at risk in the renderer change.
- Requested correction: Use the reported set ordering and blade arrangement. Start observing before the refresh, require the expected doll and item models, and record actual parent, room, hand, identity and renderer state. Include a drawn-world control and matching before-and-after views.
- Requested evidence: Provide structured observations for I to II to I, the changed third slot, reopening and cold load, with visible selected blades and a drawn pistol, hidden inactive pistols and preserved dual-pistol and long-gun controls.

**R1-F14** · P2 · evidence_gap · blocks readiness — The claimed dashed-line lifecycle fault lacks a measured baseline
- Location: `tools/LoaderCompatHarness/FirearmFollowUpStatesProbe.cs:388`; acceptance: —
- Basis: `required_evidence` — mission,exit:1,evidence:source:evidence/v217-firearm-followup/runs/20261226T182655Z-lines-candidate.json:514-532; origin: new_evidence (The supplied session extracts establish that R1-F14's prior order controls were improved while the explicitly requested baseline comparison remains unavailable.)
- Consequence: The evidence cannot establish the claimed pre-repair self-line and its visual-only persistence through idle and movement. A successful candidate trace alone cannot identify the original lifecycle fault.
- Evidence: The 071406Z and 073143Z baseline records contain no measured line trace. ReporterRepairsProbe.cs lines 51–56 condition Judge on Candidate. FirearmFollowUpStatesProbe.cs lines 388–407 force the transition. DATA 182655Z lines 514–532 record hidden lines and turnBased=false without the corresponding command lifecycle or movement measurement.
- Trigger: An empty automatic-reload prediction is followed by an accepted order, loss of the target and combat exit, with the actor subsequently idle or moving.
- Expected: Demonstrate the self-targeted line's ownership and persistence before the change and its disposal afterward, or give the precise bounded result and avoid claiming an established cause.
- Actual: The early baseline records report the dashed-line step as Done without its measurements. Baseline Judge does not enforce candidate assertions. The candidate records now include real click, reload, Stop and shot controls, but the fight-end probe explicitly removes the foe and forces combat exit. It labels a later sample walking after issuing a movement command without recording displacement or the remaining queue.
- Why it blocks / does not: The mission authorizes repair of a demonstrated lifecycle fault and provides a bounded-investigation alternative. The current evidence supports neither the categorical reproduction claim nor a completed comparison.
- Requested correction: Recover a sanitized measured baseline from the original immutable observations if available. Otherwise make the smallest matched comparison needed to establish the fault. Correlate the active command, queue, target, combat transition and actual movement. If inconclusive, follow the mission's bounded-investigation path and limit the repair and claims accordingly.
- Requested evidence: Show the pre-repair self-line endpoints and actor from prediction through order disposal, idle and observed movement, with corresponding candidate and legitimate targeting controls. Identify any forced transition and distinguish it from natural disposal.

**R1-F16** · P2 · required_gap · blocks readiness — The revised handoff still overstates native coverage and behavior
- Location: `docs/V217-FIREARM-FOLLOWUP-HANDOFF.md:129`; acceptance: —
- Basis: `requirement` — mission,exit:2,exit:3,evidence:source:docs/V217-FIREARM-FOLLOWUP-HANDOFF.md:26-78,evidence:source:evidence/v217-firearm-followup/runs/20261226T182655Z-lines-candidate.json:175-269; origin: new_evidence (The revised handoff now contains the requested draft and corrected roster, but the newly supplied native outcomes contradict several remaining completion statements.)
- Consequence: The owner and reporter would receive stronger readiness, isolation and accounting claims than the records support.
- Evidence: Handoff lines 3–16, 37–39, 129–131, 146–156 and 232–247. DATA 182655Z records the second line shown before and hidden afterward for both controls. FirearmFollowUpStatesProbe.cs line 287 accepts equal outcomes. DATA 155632Z records spent=1 for ordered-swap, answer-swap and loaded-stunned without a reactor shot. The H receipt establishes 3,526 passes and one inapplicable case.
- Trigger: The owner or reporter relies on the consolidated completion summary to assess the repaired behaviors and outstanding risks.
- Expected: The handoff and unsent reply accurately identify the enrolled issues, passing observations, rejected or interrupted cases, remaining uncertainty and applicable validation counts.
- Actual: The handoff declares nine reported issues repaired. It claims all nine settings combinations and the renamed group were checked on drawn cards and that a firearm which cannot fire does not consume an opportunity. The report says the second character's line survives. Both second-character controls actually end with shown=false, and several interrupted reactions spend one opportunity without a reactor shot. The handoff's offline summary describes an older run and ambiguously counts its inapplicable test.
- Why it blocks / does not: The delivery contract requires truthful separation of measured, inferred, unverified and deferred outcomes. The issue directly affects the final owner-facing and reporter-facing conclusions.
- Requested correction: Reconcile the handoff, Unreleased notes and draft with the supported results. Distinguish initial refusal from a committed reaction interrupted later, native clearing of another decal from actual line survival, and tooltip data from a rendered card. Identify the applicable gate and separate registered, selected, passed and inapplicable counts. Retain the existing belt and independent grouping explanations.
- Requested evidence: Provide the corrected consolidated handoff and unsent response with references to the applicable receipt and native rows. Include an accurate account of the failed wall transition and any unresolved observations. Use named affected filters for subsequent corrections.

**R2-F1** · P2 · required_gap · blocks readiness — The candidate adds an unamended Ring of Circumstances gameplay change
- Location: `src/KingmakerGunslinger/GunChemist/OrdnanceBombBonusRuntime.cs:132`; acceptance: —
- Basis: `requirement` — mission,exit:1,evidence:source:docs/V217-FIREARM-FOLLOWUP-HANDOFF.md:26-78; origin: new_evidence (The additional gameplay repair was introduced during the correction round. The new package comparison and retained observations establish a material change beyond the fixed mission, independently of its technical merits.)
- Consequence: The review candidate changes combat balance and the DC persisted in newly infused rounds outside the assigned repair contract. It also replaces an existing save-control expectation with one that depends on the additional mechanic.
- Evidence: OrdnanceBombBonusRuntime.cs lines 115–141 add Circumstances to Capture. ReporterRepairsProbe.cs lines 1123–1160 and 1323–1329 now equip the ring and require DC 29. The handoff identifies this as the only production difference between followup-5 and followup-6. DATA 214317Z and 213630Z demonstrate the actual DC change. The fixed mission has no Ring of Circumstances requirement or owner amendment.
- Trigger: A Gun Chemist infuses a round while the Ring of Circumstances Spell DC option is active.
- Expected: The reviewed candidate remains within the assigned firearm follow-up scope. Additional save-DC behavior is independently authorized and reviewed before inclusion.
- Actual: The repair adds the Ring of Circumstances Spell DC buff to the creator's captured ordnance bonus, raises actual save DCs and changes the shared reporter save fixture to require the extra point. The report attributes this ninth repair to an owner request, but the controller records no amendment to the eight-issue mission.
- Why it blocks / does not: The fixed work authority covers the enrolled mission and recorded amendments. An unrecorded request in the developer report cannot expand that authority for a gameplay change.
- Requested correction: Separate the additional ring mechanic and its dependent changes from this candidate, preserving the existing reporter save controls, unless the controller supplies an applicable owner amendment. Keep the enrolled gear and damage-display repairs intact.
- Requested evidence: Show the resulting scoped production diff, existing save-control expectations and affected validation, or the controller-recorded amendment authorizing the additional mechanic and evidence against that revised contract.

#### Prior finding assessments

- **R1-F1** — `fix_rejected` — The repair binds the exact command, weapon, hand, target and supply earlier and rejects untracked firearm commands. Swap and interruption controls support those improvements. The same product still has an unresolved stationary sight-loss discharge in DATA 134457Z. The replacement fixture changed the transition.
- **R1-F2** — `fix_verified` — The shared free-plan assessment now includes ordinary, Lightning and dual-pistol holster routes. DATA 155632Z shows one loose-ammunition payment across two Lightning offers, a Swift-only refusal, blocked-hand refusal and two independent answering attacks before one holster-and-reload shot.
- **R1-F3** — `fix_verified` — The reaction forecasts purchase and live-discharge eligibility and commits with AutoUse. The ten infused cases in DATA 155632Z cover both selected modes, no selection, existing payment, exhausted uses, the live allowance and interruption.
- **R1-F4** — `fix_verified` — FindReload refuses non-player-faction inventory use. DATA 140229Z shows the empty hostile refusing with and without party cartridges, an independently loaded hostile firing, and the opposed reload consuming exactly the party reactor's cartridge.
- **R1-F5** — `fix_rejected` — The active CotW and WFP lookup, stronger prerequisite checks, repeated-registration controls and mandatory Extra Discovery parent are improvements. Extra Discovery still accepts a compatible dictionary entry without verifying its active owner or own registered identity.
- **R1-F6** — `fix_verified` — ReloadPredictionLinePatch now requires the exact receiver's Unit to equal the command executor and preserves the native path for other receivers. DATA 182655Z shows matching behavior on the second decal in the attack and reload controls. Both lines clear, so the separate assertion that it survives requires correction under R1-F16.
- **R1-F7** — `fix_rejected` — The exact item, completed-roll, chamber, stock and opposed budget checks are materially stronger. Real-time and turn-based observations, bow comparisons and the corrupted-record checks support them. Lost firing authority, pending-reload target loss and Swift accounting remain unobserved.
- **R1-F8** — `fix_verified` — The legal controller build now persists the pistol parameter 8b39bd79d27048dda58e0a513e529f2c through a fresh process. DATA 141248Z records one shot and zero opportunities with mastery versus one after removal. The additional selection, crossbow, off-hand, scatter and independent free-reload controls address the previous gaps.
- **R1-F9** — `fix_verified` — DATA 183435Z records the qualifying selection and refusal controls. At 20 and 43.1 feet, matched musket and bow observations show +3 attack, +3 damage, one 2d6 strike and mark counts of 1, 0, 0 with no second bonus. The shared provider range behavior is distinguished.
- **R1-F10** — `fix_verified` — The active-provider results include all twelve choices in the ordinary and both extra lists, matched levels 2 through 12, early and later feat choices, exclusion controls and alternate archetypes. The fresh-load shot records uses 16 to 15 to 15, one delivery and one force packet. Provider activation protection remains separately tracked in R1-F5.
- **R1-F11** — `fix_verified` — The controlled damage baseline and replacement observations identify the dice subtotal independently. DATA 164736Z, 141248Z and 182655Z establish the corrected 19 + 10 force detail, separate qualifying ring damage, English and Chinese output, modifier and mitigation cases, and shared damage-path controls.
- **R1-F12** — `fix_rejected` — The three-firearm modifier matrix, real crossbow benefits, Eastern pairings, translated labels and independent active settings are supported. The disabled-provider state is absent and the single rendered format per locale cannot sustain the claimed drawn-card coverage.
- **R1-F13** — `fix_rejected` — The added world and inventory records cover third-set changes, reopening, cold load and long-gun storage. They reverse the reported pistol and blade arrangement, start late on opening and never show a drawn world pistol. Matching views for the required layouts remain missing.
- **R1-F14** — `fix_rejected` — The candidate now exercises accepted orders, a real manual reload, Stop and a completed shot. The early baseline extracts contain no measured self-line sequence, and the final forced-exit observation does not establish actual movement and command disposal. The Deadeye action ledger is supported.
- **R1-F15** — `fix_verified` — The sanitized DATA records make individual sessions, failed checks, tested identities, decisive measurements and restoration results reviewable. The guarded admission path and product comparisons support attribution. Missing case-specific measurements are separately identified above. The failed OLD LAPTOP run is excluded from positive conclusions.
- **R1-F16** — `fix_rejected` — The twelve-choice roster, package table, limitations and unsent reporter reply are present. Unsupported claims remain about line survival, display coverage, opportunity consumption and complete reproduction. The current controller gate count is accurate in the developer report and should be distinguished from the older handoff run.

#### Evidence assessment

- **Inspected:** Controller mission, prior ledger, developer dispositions, transcript guidance, focused receipt and log, AGENTS.md, validation policy and review workflow.; All 106 changed paths, including production integration and runtime changes, domain tests, harness probes, session definitions, sanitized records, stored-pistol image, opposition checker, changelog, handoff and training proposal.; DATA records 134457Z, 140229Z, 140909Z, 141248Z, 155632Z, 162117Z, 163914Z, 164736Z, 182655Z and 183435Z, together with the early baselines, failed replacements and ring sessions.
- **Executed verification:** Confirmed the controller receipt and matching log for H. The 80-second focused gate compiled production code and selected 3,527 of 3,531 registered tests. There were 3,526 passes, zero failures and one inapplicable symbolic-link test. The receipt records an unchanged worktree.; Inspected 47 sanitized DATA session records, including unsuccessful launches, package and mod DLL hashes, harness identities, verdicts and restoration fields. All 47 session summaries report successful transactions, verified settings restoration, unchanged owner saves and unchanged owner installation.; Confirmed recorded DATA results for the legal Point-Blank Master cold load, Study attack and damage comparisons, twelve-discovery roster and converted cold-load shot, controlled damage calculations, and the opposed-user reaction ledger.; Confirmed recorded DATA regression observations for the belt, gear, empty-firearm Spellstrike, weapon modifiers, grip and selection controls, and Deadeye. At 23 feet the iterative Deadeye case records one shot with a -2 source, a spent standard action and an available move action.; Compared the tested product revisions with H. No production source changed after dd2dd32eb. The production difference between 3439df831 and dd2dd32eb consists of the Ring of Circumstances changes. The failing and replacement wall cases used the same product DLL.; Verified the detached HEAD and reviewed the M..H file inventory and diff. The read-only whitespace check reported no errors.
- **Source inspection only:** Reviewed command authorization, opportunity initialization, handling tickets, reload transaction classification, Lightning Reload, firearm eligibility, infusion forecasts and discharge checks.; Reviewed provider lookup and rollback, native feat ownership and selection paths, discovery publication and filtering, damage packet construction, display patch ordering, stored-slot visibility and prediction decal ownership.; Reviewed the guarded session admission and restoration paths and the opposition checker. Its retained output reports rejection of corrupted records.; Several new domain checks inspect source text. I credited native measurements and behavioral checks separately from those structural assertions.
- **Required gaps:** Resolve the recorded Snap Shot discharge after sight is lost without demonstrated qualifying movement.; Validate Extra Discovery's active provider and registered identity before publication and filtering.; Complete the required Snap Shot authority, target-loss and action-accounting observations.; Exercise disabled WFP and distinguish actual drawn cards from tooltip data and edited-map readings.; Recreate the reported inactive-pistol layouts and establish first-refresh and drawn-world behavior.; Provide the measured pre-repair self-line lifecycle or use the mission's bounded-investigation outcome.; Correct unsupported handoff and reporter-draft claims and separate the unamended Ring of Circumstances gameplay change.
- **Limitations:** This was a read-only review. I did not build, launch Kingmaker, access either test machine remotely or execute the submitted test scripts. Native observations come from retained developer session records. The controller independently recorded the focused gate.; The foreground developer transcript is withheld. Separate package-build and strict-validation logs were unavailable. The guarded admission path and recorded package identities were inspectable.; The first 24 DATA records contain launch outcomes and DLL identities without the later detailed measured objects. The OLD LAPTOP failure 51955673258 is described in the handoff without a corresponding sanitized result in this snapshot. No passing conclusion relies on that run.; The reporter's precise translated provider builds and original intermittent line sequence were unavailable. The wall control substitutes the game's sight answer. Special prerequisite-skipping Point-Blank Master routes were not exercised.; The branch is based on 0.0.218. Only the additional ring cases were reported against a trial merge with 0.0.219. This review does not establish qualification on the target tip.

#### Summary

- **Delivered behavior:** The candidate implements substantive firearm feat, discovery, damage-display, weapon-label, stored-model, reaction and target-line repairs. Native DATA evidence supports the legal mastery cold load, matched Study behavior, discovery persistence, controlled damage totals, several free-reload routes, opposed-user accounting and targeted regressions. Nine prior findings are verified. Seven remain open and one additional scope finding blocks readiness.
- **Scope reviewed:** Reviewed the complete firearm follow-up diff against the eight enrolled issues and all sixteen prior findings. Adjacent paths included native feat menus and crossbow isolation, CotW prerequisite and opportunity dispatch, melee priority, dual-pistol handling, Lightning Reload, firing authority and infusion limits, discovery filtering and registration rollback, damage and equipment snapshots, WFP mappings and Eastern modifiers, holster rendering, prediction decals, Deadeye, Spellstrike, grips, heirlooms, guarded package admission and restoration.
- **Pending later-phase work:** none
- **Unresolved questions:** Does the installed provider authorize an opportunity when sight alone disappears without movement, and can the earlier firearm discharge be reconciled with that contract?; Can the original self-line measurements be recovered to establish the precise visual lifecycle and distinguish it from the reporter's unknown intermittent trigger?
- **Remaining owner review:** Visual acceptance of the affected inventory and world presentation after the missing observations are supplied.; The intentional belt exclusion, proposed Firearms fighter training group and independent WFP feat-sharing decision.; Whether to authorize the separate Ring of Circumstances mechanic through the owner amendment process.; Merge and release decisions remain with the owner.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2b4be-ab03-7222-8fd0-3f0756311f52`, duration 948.7s, response sha256 `63e90e8a3e774d3f8af184c3d14c3edeceed7c2258ece2f0297b219877412b6a`, request `kmg-codex-v217-firearm-followup-20261226012448-27bf-r02-0583c6`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "6e4f8cd2fd09084ed8441848266234c5f7ef8074",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Nine prior findings are resolved. Seven remain open, including a demonstrated Snap Shot failure, incomplete optional-provider protection and missing required native observations. The candidate also introduces an additional gameplay change outside the enrolled mission.\n\n## Continuation for Claude\n\nAddress the remaining findings against the enrolled eight-issue mission. Preserve the verified repairs and their existing evidence. Investigate the sight-loss reaction recorded at 134457Z using the same transition and a comparable provider control. The later initially obstructed case does not resolve that failure. Complete the disabled-provider checks, firing-authority and interruption controls, the reported pistol layouts and the dashed-line lifecycle comparison. Reconcile the handoff and reporter draft with the observations actually retained. Keep the Ring of Circumstances gameplay change separate unless the controller records an owner amendment covering it.\n\nUse focused checks and the smallest affected guarded native scenarios. Existing immutable observations can be reused where they contain the necessary measurements. Preserve failed results, package and observer identities, restoration evidence and the distinction between DATA and OLD LAPTOP. No release qualification, merge or reporter contact is requested.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller receipt and matching log for H. The 80-second focused gate compiled production code and selected 3,527 of 3,531 registered tests. There were 3,526 passes, zero failures and one inapplicable symbolic-link test. The receipt records an unchanged worktree.",
      "Inspected 47 sanitized DATA session records, including unsuccessful launches, package and mod DLL hashes, harness identities, verdicts and restoration fields. All 47 session summaries report successful transactions, verified settings restoration, unchanged owner saves and unchanged owner installation.",
      "Confirmed recorded DATA results for the legal Point-Blank Master cold load, Study attack and damage comparisons, twelve-discovery roster and converted cold-load shot, controlled damage calculations, and the opposed-user reaction ledger.",
      "Confirmed recorded DATA regression observations for the belt, gear, empty-firearm Spellstrike, weapon modifiers, grip and selection controls, and Deadeye. At 23 feet the iterative Deadeye case records one shot with a -2 source, a spent standard action and an available move action.",
      "Compared the tested product revisions with H. No production source changed after dd2dd32eb. The production difference between 3439df831 and dd2dd32eb consists of the Ring of Circumstances changes. The failing and replacement wall cases used the same product DLL.",
      "Verified the detached HEAD and reviewed the M..H file inventory and diff. The read-only whitespace check reported no errors."
    ],
    "inspected": [
      "Controller mission, prior ledger, developer dispositions, transcript guidance, focused receipt and log, AGENTS.md, validation policy and review workflow.",
      "All 106 changed paths, including production integration and runtime changes, domain tests, harness probes, session definitions, sanitized records, stored-pistol image, opposition checker, changelog, handoff and training proposal.",
      "DATA records 134457Z, 140229Z, 140909Z, 141248Z, 155632Z, 162117Z, 163914Z, 164736Z, 182655Z and 183435Z, together with the early baselines, failed replacements and ring sessions."
    ],
    "limitations": [
      "This was a read-only review. I did not build, launch Kingmaker, access either test machine remotely or execute the submitted test scripts. Native observations come from retained developer session records. The controller independently recorded the focused gate.",
      "The foreground developer transcript is withheld. Separate package-build and strict-validation logs were unavailable. The guarded admission path and recorded package identities were inspectable.",
      "The first 24 DATA records contain launch outcomes and DLL identities without the later detailed measured objects. The OLD LAPTOP failure 51955673258 is described in the handoff without a corresponding sanitized result in this snapshot. No passing conclusion relies on that run.",
      "The reporter's precise translated provider builds and original intermittent line sequence were unavailable. The wall control substitutes the game's sight answer. Special prerequisite-skipping Point-Blank Master routes were not exercised.",
      "The branch is based on 0.0.218. Only the additional ring cases were reported against a trial merge with 0.0.219. This review does not establish qualification on the target tip."
    ],
    "required_gaps": [
      "Resolve the recorded Snap Shot discharge after sight is lost without demonstrated qualifying movement.",
      "Validate Extra Discovery's active provider and registered identity before publication and filtering.",
      "Complete the required Snap Shot authority, target-loss and action-accounting observations.",
      "Exercise disabled WFP and distinguish actual drawn cards from tooltip data and edited-map readings.",
      "Recreate the reported inactive-pistol layouts and establish first-refresh and drawn-world behavior.",
      "Provide the measured pre-repair self-line lifecycle or use the mission's bounded-investigation outcome.",
      "Correct unsupported handoff and reporter-draft claims and separate the unamended Ring of Circumstances gameplay change."
    ],
    "source_inspection_only": [
      "Reviewed command authorization, opportunity initialization, handling tickets, reload transaction classification, Lightning Reload, firearm eligibility, infusion forecasts and discharge checks.",
      "Reviewed provider lookup and rollback, native feat ownership and selection paths, discovery publication and filtering, damage packet construction, display patch ordering, stored-slot visibility and prediction decal ownership.",
      "Reviewed the guarded session admission and restoration paths and the opposition checker. Its retained output reports rejection of corrupted records.",
      "Several new domain checks inspect source text. I credited native measurements and behavioral checks separately from those structural assertions."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "BeforeDisengage marks every disengagement as leaving. LastThreat accepts the last positive answer for 0.5 game seconds without recording the trigger position or invalidating a subsequent negative sight answer. The earlier wall test recorded an opportunity hit, five damage and a chamber change from one to zero after sight was blocked. The explicit request made later was refused. The replacement test puts the obstruction in place before engagement begins.",
      "basis": {
        "consequence": "Loss of sight can produce a firearm reaction from stale engagement information without establishing the qualifying movement required by the mission.",
        "evidence": "CotwFirearmSnapShot.cs lines 288\u2013385 retain the previous positive threat and treat Disengage as departure. DATA 134457Z lines 483\u2013565 record threatensWithoutWall=true, threatens=false and a completed opportunity hit. The 3439df831 harness inserted the wall after engagement and cleared the sight cache without ordering movement. DATA 155632Z lines 481\u2013494 use the same product DLL with the changed wall setup and record no shot.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The retained failed run exposes the unresolved trigger distinction from R1-F1. The replacement observation establishes only the initially obstructed case.",
        "reference": "mission,exit:1,evidence:source:evidence/v217-firearm-followup/runs/20261226T155632Z-snap-bounds-candidate.json:293-2173",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires legitimate movement triggers, sight preservation and rejection of stale opportunities. The previous failing transition remains unexplained on the reviewed product.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A firearm reaction requires a qualifying threat and provocation. Preserve the valid last threatened position when a foe actually departs, and distinguish that from a stationary loss of sight.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerGunslinger/Compatibility/CotwFirearmSnapShot.cs",
        "line": 368
      },
      "priority": "P1",
      "requested_correction": "Resolve the sight-loss transition at the dispatch boundary. Preserve the repaired item, hand and target binding and valid walk-away behavior. If this transition is intended provider behavior, establish that with a matched native control and explain the qualifying trigger.",
      "requested_evidence": "Retain unobstructed-to-obstructed and initially obstructed cases with positions, engagement transition, dispatch source, opportunity budget measured before the transition, completed rolls and chamber deltas. Compare a provider bow and an actual walk out of reach.",
      "title": "A recent positive threat can still authorize a shot after sight is lost",
      "trigger": "A previously threatened foe becomes obscured while still in place, causing the engagement controller to disengage it before the remembered threat expires."
    },
    {
      "acceptance_ids": [],
      "actual": "ExtraDiscovery accepts a selection found under the expected dictionary key when its lists and mandatory parent have the expected shape. It never establishes that Tweak or Treat is active or that the returned blueprint has the expected own asset identity. OfferDiscoveries then publishes into both arrays and adds that selection to the discovery filter. The switched-off fixture exercises Call of the Wild only.",
      "basis": {
        "consequence": "A disabled provider's retained selection or a different selection registered under that key can receive Gun Chemist choices and filtering despite the provider being outside the supported contract.",
        "evidence": "GunChemistBlueprints.cs lines 497\u2013526 and GunChemistDiscoveryView.cs line 18 use the resolved object directly. FirearmFollowUpStatesProbe.cs lines 547\u2013569 disable only Call of the Wild. Its Extra Discovery controls at lines 599\u2013646 cover parent structure without testing a disabled owner or mismatched asset GUID. The DATA contract record lists those same controls.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new negative controls and repaired resolver establish which parts of R1-F5 were corrected and which provider identity checks are still absent.",
        "reference": "mission,exit:1,evidence:source:evidence/v217-firearm-followup/runs/20261226T155632Z-snap-bounds-candidate.json:91-248",
        "related_to": []
      },
      "blocking_rationale": "The ground rules require inactive or incompatible optional integrations to leave other features unchanged. Equivalent parents must be verified before publication and selection filtering.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Only a verified active provider's ordinary Extra Discovery parent receives the additional choices and filtering. An absent, disabled or ambiguous integration remains untouched.",
      "id": "R1-F5",
      "location": {
        "file": "src/KingmakerGunslinger/GunChemist/GunChemistBlueprints.cs",
        "line": 512
      },
      "priority": "P2",
      "requested_correction": "Validate the active provider or an explicitly verified equivalent and the selection's registered identity before returning it. Retain the new mandatory-parent and child-prerequisite checks. Refuse incompatibility without changing either list or the filter set.",
      "requested_evidence": "Exercise a loaded but disabled Tweak or Treat with the parent still present and a selection with a mismatched own GUID under the expected key. Show unchanged arrays and filter membership on refusal, alongside the active translated and repeated-registration controls.",
      "title": "Extra Discovery still lacks active-provider and identity checks",
      "trigger": "The library contains a structurally compatible Extra Discovery object while Tweak or Treat is disabled, or the expected key resolves to a different blueprint."
    },
    {
      "acceptance_ids": [],
      "actual": "The lost-feat cases remove Snap Shot itself. All player reactors are constructed as Gunslingers or Gun Chemists. Target disappearance and death are exercised before the first tick, while the reload-answer cases change the weapon, hand, supply, automatic setting or ability to act. The action ledger samples standard and move cooldowns only.",
      "basis": {
        "consequence": "The suite can pass without proving refusal when class firing authority disappears, preservation of the target during an interrupted reload, or the absence of Swift expenditure on the limited reload route.",
        "evidence": "FirearmSnapShotCasesProbe.cs lines 29\u201379 and 123\u2013133 define the complete mutations. FirearmSnapShotProbe.cs line 115 constructs authorized actors, and lines 361 and 465\u2013475 measure two action cooldowns. DATA 155632Z records the corresponding cases. The names feat-lost-before and ordered-feat-lost refer to the provider feat.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new ledger substantially resolves the accounting defects. Inspection of its retained case matrix shows the remaining explicitly required eligibility and interruption controls.",
        "reference": "mission,exit:1,exit:2,evidence:source:evidence/v217-firearm-followup/runs/20261226T155632Z-snap-bounds-candidate.json:293-2173",
        "related_to": []
      },
      "blocking_rationale": "The Snap Shot native-case table specifically requires protection against lost authority and target loss during reload. The free-reload policy also prohibits spending a Swift action out of turn.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Establish native refusal for loss of firing authority independently of Snap Shot and Focus ownership, and establish resource and target safety throughout reload handling.",
      "id": "R1-F7",
      "location": {
        "file": "tools/LoaderCompatHarness/FirearmSnapShotCasesProbe.cs",
        "line": 36
      },
      "priority": "P1",
      "requested_correction": "Add the missing authority and pending-reload target-loss cases to the repaired behavioral ledger. Include Swift action state for the limited free reload and its refusal controls. Keep the precise per-user roll and conservation assertions.",
      "requested_evidence": "Show an otherwise qualifying player reactor without class Grit or permanent Alchemical Ordnance, with a zero-current-grit authorized control. Record the result when the provoker is lost during the reload answer. Include chamber, stock, opportunity, action and completed-roll deltas without redirection or premature payment.",
      "title": "Snap Shot qualification still omits firing-authority loss and handling-stage target loss",
      "trigger": "A player retains the firearm, Focus and Snap Shot after losing class firing authority, or the provoking target disappears while the reload's answering reaction is outstanding."
    },
    {
      "acceptance_ids": [],
      "actual": "The probe has an absent-settings branch and nine active format combinations. It never exercises a loaded disabled WFP. The nine combinations read tooltip data. The actual RenderedCards call occurs once per locale after both formats have been set to 1 and the custom group has been restored. The renamed-map case reads item values only. CardTexts also deduplicates text and includes comparison equipment.",
      "basis": {
        "consequence": "A disabled-provider regression or an incorrect rendered hand-use label can pass. The recorded output cannot support the claim that every format and edited group was verified on the drawn card and feat surfaces.",
        "evidence": "FirearmFollowUpProbe.cs lines 1271\u20131328 distinguish absent settings, the format loop, the custom read and the single rendered-card call. Lines 1353 and 1393\u20131398 show the rendered sample and text collection. DATA 183435Z has one drawnCards object per locale, with comparison shield and flail text included. The disabled-provider test in the contracts probe switches Call of the Wild only.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new rendered-card and translated observations repair much of R1-F12 but reveal the remaining disabled-provider and actual-surface coverage gap.",
        "reference": "mission,exit:1,evidence:source:evidence/v217-firearm-followup/runs/20261226T183435Z-providers-candidate.json:3906-6005",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires disabled WFP, the alternative label locations and inspection of rendered inventory output. The handoff currently claims broader evidence than the harness produces.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Verify absent and disabled WFP independently, with actual rendered output for the supported label locations and effective-map behavior accurately identified.",
      "id": "R1-F12",
      "location": {
        "file": "tools/LoaderCompatHarness/FirearmFollowUpProbe.cs",
        "line": 1316
      },
      "priority": "P2",
      "requested_correction": "Exercise the loaded-disabled state and capture the affected rendered label locations, including the hand-use mode. Attribute the displayed text to the tested item and retain occurrence information. Verify or narrow the custom-map and cross-format presentation claims.",
      "requested_evidence": "Supply disabled-provider results and representative drawn subtype and hand-use cards with the expected firearm, real crossbow and Eastern controls. Retain the independent settings matrix, translated UI and measured modifier results already supplied.",
      "title": "WFP's disabled state and alternative rendered label location remain unverified",
      "trigger": "WFP is installed but switched off, or an active configuration moves the group onto the hand-use line or uses an edited group map."
    },
    {
      "acceptance_ids": [],
      "actual": "The new two- and three-set fixtures put a Longsword in I and a Pistol in II. The older fixture puts a pistol in I and a musket in II. Opening inventory waits more than 2.5 seconds before the new sampler starts. StoredSlots records the visual slot instead of the parent transform and omits the doll-room flag. In the retained world observations, all ten selected-pistol rows have inHand=false and zero enabled renderers.",
      "basis": {
        "consequence": "The test can miss the reported set-specific or first-refresh failure and cannot show that hiding a stored pistol preserves the drawn world model.",
        "evidence": "FirearmFollowUpStatesProbe.cs lines 39\u201352, 73\u201380 and 154\u2013200 define the layouts and sampling. The original fixture is at FirearmFollowUpProbe.cs line 1441. DATA 141248Z records the expanded settled stages and the cold load. Its selected inventory pistols have visible renderers, while the selected world examples remain stored.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The expanded observations answer several parts of R1-F13, but their actual layouts and world states leave the reported scenario and drawn-model guarantee unresolved.",
        "reference": "mission,exit:1,evidence:source:evidence/v217-firearm-followup/runs/20261226T141248Z-alone-candidate.json:5110-8407",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires both reported layouts, first-refresh comparison, selected and drawn visibility and matching views. These are the behaviors at risk in the renderer change.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Reproduce pistol in set I with blades selected in II, with and without the additional set. Observe the first refresh and settled inventory and world states, including an actually drawn firearm.",
      "id": "R1-F13",
      "location": {
        "file": "tools/LoaderCompatHarness/FirearmFollowUpStatesProbe.cs",
        "line": 75
      },
      "priority": "P2",
      "requested_correction": "Use the reported set ordering and blade arrangement. Start observing before the refresh, require the expected doll and item models, and record actual parent, room, hand, identity and renderer state. Include a drawn-world control and matching before-and-after views.",
      "requested_evidence": "Provide structured observations for I to II to I, the changed third slot, reopening and cold load, with visible selected blades and a drawn pistol, hidden inactive pistols and preserved dual-pistol and long-gun controls.",
      "title": "Stored-pistol observations miss the reported layouts and drawn-world control",
      "trigger": "A player switches from a pistol in I to blades in II, opens the inventory during refresh, changes the third set or draws the selected pistol in the world."
    },
    {
      "acceptance_ids": [],
      "actual": "The early baseline records report the dashed-line step as Done without its measurements. Baseline Judge does not enforce candidate assertions. The candidate records now include real click, reload, Stop and shot controls, but the fight-end probe explicitly removes the foe and forces combat exit. It labels a later sample walking after issuing a movement command without recording displacement or the remaining queue.",
      "basis": {
        "consequence": "The evidence cannot establish the claimed pre-repair self-line and its visual-only persistence through idle and movement. A successful candidate trace alone cannot identify the original lifecycle fault.",
        "evidence": "The 071406Z and 073143Z baseline records contain no measured line trace. ReporterRepairsProbe.cs lines 51\u201356 condition Judge on Candidate. FirearmFollowUpStatesProbe.cs lines 388\u2013407 force the transition. DATA 182655Z lines 514\u2013532 record hidden lines and turnBased=false without the corresponding command lifecycle or movement measurement.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The supplied session extracts establish that R1-F14's prior order controls were improved while the explicitly requested baseline comparison remains unavailable.",
        "reference": "mission,exit:1,evidence:source:evidence/v217-firearm-followup/runs/20261226T182655Z-lines-candidate.json:514-532",
        "related_to": []
      },
      "blocking_rationale": "The mission authorizes repair of a demonstrated lifecycle fault and provides a bounded-investigation alternative. The current evidence supports neither the categorical reproduction claim nor a completed comparison.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Demonstrate the self-targeted line's ownership and persistence before the change and its disposal afterward, or give the precise bounded result and avoid claiming an established cause.",
      "id": "R1-F14",
      "location": {
        "file": "tools/LoaderCompatHarness/FirearmFollowUpStatesProbe.cs",
        "line": 388


---

<!-- agent-review:v1 enrollment=kmg-codex-v217-firearm-followup-20261226012448-27bf key=r02-review part=2/2 sha256=348af5e6598d167a9d0d2fb82afae6f48e1cabf7cb66a75071526debf279ee38 -->
_Part 2 of 2._

      },
      "priority": "P2",
      "requested_correction": "Recover a sanitized measured baseline from the original immutable observations if available. Otherwise make the smallest matched comparison needed to establish the fault. Correlate the active command, queue, target, combat transition and actual movement. If inconclusive, follow the mission's bounded-investigation path and limit the repair and claims accordingly.",
      "requested_evidence": "Show the pre-repair self-line endpoints and actor from prediction through order disposal, idle and observed movement, with corresponding candidate and legitimate targeting controls. Identify any forced transition and distinguish it from natural disposal.",
      "title": "The claimed dashed-line lifecycle fault lacks a measured baseline",
      "trigger": "An empty automatic-reload prediction is followed by an accepted order, loss of the target and combat exit, with the actor subsequently idle or moving."
    },
    {
      "acceptance_ids": [],
      "actual": "The handoff declares nine reported issues repaired. It claims all nine settings combinations and the renamed group were checked on drawn cards and that a firearm which cannot fire does not consume an opportunity. The report says the second character's line survives. Both second-character controls actually end with shown=false, and several interrupted reactions spend one opportunity without a reactor shot. The handoff's offline summary describes an older run and ambiguously counts its inapplicable test.",
      "basis": {
        "consequence": "The owner and reporter would receive stronger readiness, isolation and accounting claims than the records support.",
        "evidence": "Handoff lines 3\u201316, 37\u201339, 129\u2013131, 146\u2013156 and 232\u2013247. DATA 182655Z records the second line shown before and hidden afterward for both controls. FirearmFollowUpStatesProbe.cs line 287 accepts equal outcomes. DATA 155632Z records spent=1 for ordered-swap, answer-swap and loaded-stunned without a reactor shot. The H receipt establishes 3,526 passes and one inapplicable case.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The revised handoff now contains the requested draft and corrected roster, but the newly supplied native outcomes contradict several remaining completion statements.",
        "reference": "mission,exit:2,exit:3,evidence:source:docs/V217-FIREARM-FOLLOWUP-HANDOFF.md:26-78,evidence:source:evidence/v217-firearm-followup/runs/20261226T182655Z-lines-candidate.json:175-269",
        "related_to": []
      },
      "blocking_rationale": "The delivery contract requires truthful separation of measured, inferred, unverified and deferred outcomes. The issue directly affects the final owner-facing and reporter-facing conclusions.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The handoff and unsent reply accurately identify the enrolled issues, passing observations, rejected or interrupted cases, remaining uncertainty and applicable validation counts.",
      "id": "R1-F16",
      "location": {
        "file": "docs/V217-FIREARM-FOLLOWUP-HANDOFF.md",
        "line": 129
      },
      "priority": "P2",
      "requested_correction": "Reconcile the handoff, Unreleased notes and draft with the supported results. Distinguish initial refusal from a committed reaction interrupted later, native clearing of another decal from actual line survival, and tooltip data from a rendered card. Identify the applicable gate and separate registered, selected, passed and inapplicable counts. Retain the existing belt and independent grouping explanations.",
      "requested_evidence": "Provide the corrected consolidated handoff and unsent response with references to the applicable receipt and native rows. Include an accurate account of the failed wall transition and any unresolved observations. Use named affected filters for subsequent corrections.",
      "title": "The revised handoff still overstates native coverage and behavior",
      "trigger": "The owner or reporter relies on the consolidated completion summary to assess the repaired behaviors and outstanding risks."
    },
    {
      "acceptance_ids": [],
      "actual": "The repair adds the Ring of Circumstances Spell DC buff to the creator's captured ordnance bonus, raises actual save DCs and changes the shared reporter save fixture to require the extra point. The report attributes this ninth repair to an owner request, but the controller records no amendment to the eight-issue mission.",
      "basis": {
        "consequence": "The review candidate changes combat balance and the DC persisted in newly infused rounds outside the assigned repair contract. It also replaces an existing save-control expectation with one that depends on the additional mechanic.",
        "evidence": "OrdnanceBombBonusRuntime.cs lines 115\u2013141 add Circumstances to Capture. ReporterRepairsProbe.cs lines 1123\u20131160 and 1323\u20131329 now equip the ring and require DC 29. The handoff identifies this as the only production difference between followup-5 and followup-6. DATA 214317Z and 213630Z demonstrate the actual DC change. The fixed mission has no Ring of Circumstances requirement or owner amendment.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The additional gameplay repair was introduced during the correction round. The new package comparison and retained observations establish a material change beyond the fixed mission, independently of its technical merits.",
        "reference": "mission,exit:1,evidence:source:docs/V217-FIREARM-FOLLOWUP-HANDOFF.md:26-78",
        "related_to": []
      },
      "blocking_rationale": "The fixed work authority covers the enrolled mission and recorded amendments. An unrecorded request in the developer report cannot expand that authority for a gameplay change.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The reviewed candidate remains within the assigned firearm follow-up scope. Additional save-DC behavior is independently authorized and reviewed before inclusion.",
      "id": "R2-F1",
      "location": {
        "file": "src/KingmakerGunslinger/GunChemist/OrdnanceBombBonusRuntime.cs",
        "line": 132
      },
      "priority": "P2",
      "requested_correction": "Separate the additional ring mechanic and its dependent changes from this candidate, preserving the existing reporter save controls, unless the controller supplies an applicable owner amendment. Keep the enrolled gear and damage-display repairs intact.",
      "requested_evidence": "Show the resulting scoped production diff, existing save-control expectations and affected validation, or the controller-recorded amendment authorizing the additional mechanic and evidence against that revised contract.",
      "title": "The candidate adds an unamended Ring of Circumstances gameplay change",
      "trigger": "A Gun Chemist infuses a round while the Ring of Circumstances Spell DC option is active."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F1",
      "rationale": "The repair binds the exact command, weapon, hand, target and supply earlier and rejects untracked firearm commands. Swap and interruption controls support those improvements. The same product still has an unresolved stationary sight-loss discharge in DATA 134457Z. The replacement fixture changed the transition."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The shared free-plan assessment now includes ordinary, Lightning and dual-pistol holster routes. DATA 155632Z shows one loose-ammunition payment across two Lightning offers, a Swift-only refusal, blocked-hand refusal and two independent answering attacks before one holster-and-reload shot."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The reaction forecasts purchase and live-discharge eligibility and commits with AutoUse. The ten infused cases in DATA 155632Z cover both selected modes, no selection, existing payment, exhausted uses, the live allowance and interruption."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "FindReload refuses non-player-faction inventory use. DATA 140229Z shows the empty hostile refusing with and without party cartridges, an independently loaded hostile firing, and the opposed reload consuming exactly the party reactor's cartridge."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F5",
      "rationale": "The active CotW and WFP lookup, stronger prerequisite checks, repeated-registration controls and mandatory Extra Discovery parent are improvements. Extra Discovery still accepts a compatible dictionary entry without verifying its active owner or own registered identity."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F6",
      "rationale": "ReloadPredictionLinePatch now requires the exact receiver's Unit to equal the command executor and preserves the native path for other receivers. DATA 182655Z shows matching behavior on the second decal in the attack and reload controls. Both lines clear, so the separate assertion that it survives requires correction under R1-F16."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F7",
      "rationale": "The exact item, completed-roll, chamber, stock and opposed budget checks are materially stronger. Real-time and turn-based observations, bow comparisons and the corrupted-record checks support them. Lost firing authority, pending-reload target loss and Swift accounting remain unobserved."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F8",
      "rationale": "The legal controller build now persists the pistol parameter 8b39bd79d27048dda58e0a513e529f2c through a fresh process. DATA 141248Z records one shot and zero opportunities with mastery versus one after removal. The additional selection, crossbow, off-hand, scatter and independent free-reload controls address the previous gaps."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F9",
      "rationale": "DATA 183435Z records the qualifying selection and refusal controls. At 20 and 43.1 feet, matched musket and bow observations show +3 attack, +3 damage, one 2d6 strike and mark counts of 1, 0, 0 with no second bonus. The shared provider range behavior is distinguished."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F10",
      "rationale": "The active-provider results include all twelve choices in the ordinary and both extra lists, matched levels 2 through 12, early and later feat choices, exclusion controls and alternate archetypes. The fresh-load shot records uses 16 to 15 to 15, one delivery and one force packet. Provider activation protection remains separately tracked in R1-F5."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F11",
      "rationale": "The controlled damage baseline and replacement observations identify the dice subtotal independently. DATA 164736Z, 141248Z and 182655Z establish the corrected 19 + 10 force detail, separate qualifying ring damage, English and Chinese output, modifier and mitigation cases, and shared damage-path controls."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F12",
      "rationale": "The three-firearm modifier matrix, real crossbow benefits, Eastern pairings, translated labels and independent active settings are supported. The disabled-provider state is absent and the single rendered format per locale cannot sustain the claimed drawn-card coverage."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F13",
      "rationale": "The added world and inventory records cover third-set changes, reopening, cold load and long-gun storage. They reverse the reported pistol and blade arrangement, start late on opening and never show a drawn world pistol. Matching views for the required layouts remain missing."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F14",
      "rationale": "The candidate now exercises accepted orders, a real manual reload, Stop and a completed shot. The early baseline extracts contain no measured self-line sequence, and the final forced-exit observation does not establish actual movement and command disposal. The Deadeye action ledger is supported."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F15",
      "rationale": "The sanitized DATA records make individual sessions, failed checks, tested identities, decisive measurements and restoration results reviewable. The guarded admission path and product comparisons support attribution. Missing case-specific measurements are separately identified above. The failed OLD LAPTOP run is excluded from positive conclusions."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F16",
      "rationale": "The twelve-choice roster, package table, limitations and unsent reporter reply are present. Unsupported claims remain about line survival, display coverage, opportunity consumption and complete reproduction. The current controller gate count is accurate in the developer report and should be distinguished from the older handoff run."
    }
  ],
  "request_id": "kmg-codex-v217-firearm-followup-20261226012448-27bf-r02-0583c6",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate implements substantive firearm feat, discovery, damage-display, weapon-label, stored-model, reaction and target-line repairs. Native DATA evidence supports the legal mastery cold load, matched Study behavior, discovery persistence, controlled damage totals, several free-reload routes, opposed-user accounting and targeted regressions. Nine prior findings are verified. Seven remain open and one additional scope finding blocks readiness.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Visual acceptance of the affected inventory and world presentation after the missing observations are supplied.",
      "The intentional belt exclusion, proposed Firearms fighter training group and independent WFP feat-sharing decision.",
      "Whether to authorize the separate Ring of Circumstances mechanic through the owner amendment process.",
      "Merge and release decisions remain with the owner."
    ],
    "scope_reviewed": "Reviewed the complete firearm follow-up diff against the eight enrolled issues and all sixteen prior findings. Adjacent paths included native feat menus and crossbow isolation, CotW prerequisite and opportunity dispatch, melee priority, dual-pistol handling, Lightning Reload, firing authority and infusion limits, discovery filtering and registration rollback, damage and equipment snapshots, WFP mappings and Eastern modifiers, holster rendering, prediction decals, Deadeye, Spellstrike, grips, heirlooms, guarded package admission and restoration.",
    "unresolved_questions": [
      "Does the installed provider authorize an opportunity when sight alone disappears without movement, and can the earlier firearm discharge be reconciled with that contract?",
      "Can the original self-line measurements be recovered to establish the precise visual lifecycle and distinguish it from the reporter's unknown intermittent trigger?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
