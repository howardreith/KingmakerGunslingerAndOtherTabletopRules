<!-- agent-review:v1 enrollment=kmg-codex-v217-firearm-followup-20261226012448-27bf key=r01-review part=1/2 sha256=7f7bbbb7996c0c476e5052482b50ca33a6198133d4bf5bc6f27619adaf19d021 -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 1 — candidate `607c0826a2`

**Decision:** `changes_required` — The focused gate passed, and the candidate contains substantive repairs for all eight issues. Snap Shot still has incorrect reload eligibility, resource accounting and command revalidation. Several required native comparisons are missing or can pass without establishing the claimed outcome. The available evidence does not support declaring all eight repairs confirmed.

Continuation for Claude
Keep the reaction work separable. Bind each firearm opportunity to its qualifying trigger, weapon and target, preserve the existing free-reload and infusion rules, and prevent hostile reloads from consuming party ammunition. Check the optional integrations against their actual active contracts and confine the prediction-line correction to its owner. Strengthen the affected probes and provide reviewable, sanitized observations tied to the tested package and harness versions, including restoration results. Reuse immutable evidence where it contains the necessary observations and rerun affected scenarios when the observer or product changes. Correct the handoff and add the unsent reporter reply. Keep the existing belt and grouping policies, use focused validation within the repository limits, and leave merge, release and reporter contact to Howie.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — Snap Shot loses the qualifying trigger and command identity
- Location: `src/KingmakerGunslinger/Compatibility/CotwFirearmSnapShot.cs:234`; acceptance: —
- Basis: `requirement` — mission,exit:1; origin: first_review (The first review traced the new reaction through dispatch, initialization, handling waits and discharge.)
- Consequence: A forced or stale request can reach opportunity accounting without a qualifying firearm threat. A queued swap or changed target can redirect the reaction, and a reload can consume supplies after the original attack has become invalid.
- Evidence: CotwFirearmSnapShot.cs lines 47-52, 204-239 and 249-335 separate the threat check from authorization and capture identity late. The documented forced and disengagement routes in docs/ELVEN-BRANCHED-SPEAR-IMPLEMENTATION-EVIDENCE.md lines 112-126 and the existing AttackReload.Valid checks show why those distinctions matter.
- Trigger: A forced opportunity bypasses the ordinary engagement query, or the active weapon, available target or cartridge selection changes between provocation and discharge.
- Expected: Authorize only a qualifying Snap Shot trigger and retain its exact item, hand, target and relevant reload state through the command. Preserve legitimate disengagement and independent melee reactions.
- Actual: BeforeOpportunity ignores target and accepts any otherwise usable main-hand firearm when no melee hand takes priority. Reach and sight are checked only in the separate provider threat query. Reaction captures the weapon on the first running Tick, after dispatch, and never stores the original target. Valid checks the current target for life and presence but omits its identity, continued attackability, matching Focus and the original supply. BeforeAction also lets an untracked command proceed.
- Why it blocks / does not: The mission explicitly requires rejection before opportunity debit, preservation of the valid movement trigger and revalidation of the original shot.
- Requested correction: Correlate the qualifying trigger with the exact opportunity command before it can substitute another weapon or target. Validate provider eligibility, trigger position and sight appropriately for each dispatch route. Recheck identity, attackability, condition, authority, Focus and supplies after handling and before discharge.
- Requested evidence: Show forced out-of-reach, blocked-sight and stale-provider requests refused without debit, a valid disengagement firing once, and swaps before the first tick and during handling, target loss or replacement, and supply changes producing no redirected shot or uncommitted expenditure.

**R1-F2** · P1 · required_gap · blocks readiness — Legal limited and dual-pistol free reloads are excluded
- Location: `src/KingmakerGunslinger/Compatibility/CotwFirearmSnapShot.cs:164`; acceptance: —
- Basis: `requirement` — mission,exit:1,exit:3; origin: first_review (Compared the new reload predicate with the existing supported free plans and the mission's explicit limited-use and holster rules.)
- Consequence: A character with a legal free reaction reload loses threat and the opportunity to fire. The supported once-per-round and dual-pistol cases remain unimplemented.
- Evidence: CotwFirearmSnapShot.cs lines 159-168, DualFirearmAttackRuntime.FreeLightning lines 404-420, LightningReloadRuntime.ResolveAction lines 226-234 and FirearmReloadHandPolicy lines 21-25 and 46-51. The handoff acknowledges the exclusions at line 126.
- Trigger: The ordinary reload costs an action but Lightning Reload is available for free, or the loading hand can legally be freed by holstering the other pistol.
- Expected: An empty firearm may react when auto-use is enabled and an ordinary or limited free reload is actually legal, including a legal free holster and draw. Paid actions remain unavailable out of turn.
- Actual: FreeReload accepts only the ordinary plan's Free action and explicitly rejects FreeHolsterAndDraw. It never considers the existing free Lightning Reload route. The handoff classifies both exclusions as design decisions.
- Why it blocks / does not: The mission requires legal free reloads with resource and handling checks. No owner amendment excludes these plans.
- Requested correction: Use the established free-plan eligibility and transaction rules, including the shared Lightning allowance, hand requirements, independent holster and reload reactions, exemptions and interruption checks. If a sequence cannot be demonstrated safely, isolate and report it as an open limitation under the mission's fallback.
- Requested evidence: Exercise a free paper reload, a loose-ammunition free Lightning reload with available and exhausted allowance, a Swift-only refusal, a legal Gun Twirling and Quick Draw pair, a blocked hand and interruptions at each handling stage. Record ammo, allowance, reaction and action deltas.

**R1-F3** · P1 · defect · blocks readiness — Reaction reloads bypass Gun Chemist infusion purchases
- Location: `src/KingmakerGunslinger/Compatibility/CotwFirearmSnapShot.cs:290`; acceptance: —
- Basis: `requirement` — mission,exit:1; origin: first_review (Tracing the overload to the established infusion policy exposed the incorrect classification.)
- Consequence: An armed Gun Chemist can receive a plain reaction round without the selected infusion, its cost or its effect. The path can also accept a shot that would be withheld if the selected reload bought a live round.
- Evidence: CotwFirearmSnapShot.cs lines 181-185 and 290-291, ReloadTestMusketRuntime.cs lines 312-324 and 352-354, FastOrdnanceRules.cs lines 172-188, and GunChemistRuntime.cs lines 149-173 and 187-219. docs/GUN-CHEMIST.md lines 3-20 specifies selected automatic reload purchases.
- Trigger: A Gun Chemist with an empty pistol, a free automatic reload and an armed infusion preference receives a provocation.
- Expected: A selected automatic reaction reload follows the existing infusion purchase window and daily pool. A reaction gains no additional live discharge allowance.
- Actual: The four-argument Commit overload assigns ReloadOccasion.Background. InfuseFullAttackPolicy.ShouldBuy returns false for that occasion. CanReact checks only an infusion already on the item and does not forecast the selected reload's purchase or resulting live-shot allowance.
- Why it blocks / does not: This changes normal selected automatic reload behavior and bypasses required resource accounting.
- Requested correction: Forecast the selected reload's infusion and discharge eligibility without mutation, revalidate after handling, and commit with the appropriate selected-reload classification. Preserve existing paid rounds and the separate purchase and discharge limits.
- Requested evidence: Show armed and unarmed reactions, both active infusion modes, an already-paid round, an exhausted live allowance, an exhausted pool and an interrupted reload. Record the attachment, use count, purchase marker, discharge marker and completed shot.

**R1-F4** · P1 · defect · blocks readiness — An opposing firearm user can reload from party inventory
- Location: `src/KingmakerGunslinger/Compatibility/CotwFirearmSnapShot.cs:162`; acceptance: —
- Basis: `requirement` — mission,exit:1; origin: first_review (The required opposing-user case exposes a new caller of a player-inventory reload transaction.)
- Consequence: An empty hostile firearm can qualify based on cartridges owned by the party and remove those cartridges when it reloads.
- Evidence: CotwFirearmSnapShot.cs lines 159-168 and 290-291, FirearmUsePolicy.cs lines 34-37, ReloadTestMusketRuntime.cs lines 327-329 and 385-394, and FirearmSnapShotProbe.cs lines 395-407. KingmakerReloadAmmunitionInventory.Remove debits the supplied collection.
- Trigger: An opposing Snap Shot user with automatic reload selected has an empty gun and a free paper reload while the party has cartridges.
- Expected: A reaction can use only ammunition legitimately available to its wielder. Loaded hostile firearms retain their ordinary reaction behavior.
- Actual: The new reaction path permits a non-player unit with Reload Firearm selected to call EvaluateItem and Commit. Both resolve the shared player inventory regardless of the caster. The opposed-user fixture equips and selects automatic reload for the hostile unit.
- Why it blocks / does not: Correct ammunition ownership is part of the required reaction costs and matters directly in the opposing-user scenario.
- Requested correction: Bind assessment and commit to a valid ammunition source for the reacting unit. Refuse an empty hostile reaction when no supported source exists, without using the party inventory.
- Requested evidence: Repeat opposing provocations after the hostile pistol empties, with party cartridges present and absent. Show unchanged party stock for the hostile reload and the correct individual chamber and opportunity deltas.

**R1-F5** · P2 · required_gap · blocks readiness — Optional integrations accept insufficiently verified provider contracts
- Location: `src/KingmakerGunslinger/Compatibility/CotwFirearmFocusCompatibility.cs:85`; acceptance: —
- Basis: `requirement` — mission,exit:1; origin: first_review (Examined optional registration, equivalent integrations, prerequisite bypasses and failure paths against the mission's compatibility rules.)
- Consequence: An inactive or structurally changed provider can be modified and reported ready. An unrelated Focus group can be widened, an equivalent alternative duplicated, or a discovery parent that bypasses its child requirements extended.
- Evidence: CotwFirearmFocusCompatibility.cs lines 53-58 and 70-93, CotwFirearmSnapShot.cs lines 83-112 and 204-216, WeaponFocusPlusCompatibility.cs lines 59-80 and 113-145, and GunChemistBlueprints.cs lines 511-524. The new source-text tests check only the presence of these partial predicates.
- Trigger: A provider remains loaded while disabled, another integration has already supplied firearm qualification, or a provider revision changes the relevant prerequisite group or selection behavior.
- Expected: Modify only active, unambiguous provider features with the verified prerequisite and runtime contracts. Preserve translated names, compatible existing integrations and unrelated provider behavior.
- Actual: The CotW adapters accept a loaded assembly and static feature field, then accept any WeaponCategory Focus prerequisite in Group.Any. They do not establish that it is the intended ranged group or that the required neighboring gates remain present. Equivalent detection recognizes only the new component type. The WFP label adapter also relies on loaded assembly and method shape. ExtraDiscovery accepts any reference to native Discovery, including an optional gate, without checking whether the parent ignores prerequisites.
- Why it blocks / does not: The mission requires identity and structural validation, inactive-provider isolation, preservation of other prerequisites and safe handling of equivalent integrations.
- Requested correction: Validate the active provider and registered feature identities, intended ranged Focus alternatives and surrounding gates before mutation. Recognize equivalent integrations or refuse ambiguity. Verify Extra Discovery's mandatory parent requirement and enforcement of child prerequisites. Keep partial installation reversible and report the specific incompatibility.
- Requested evidence: Provide positive translated-provider controls and negative disabled, altered-group, missing-gate and prerequisite-bypassing parent controls. Show repeated application and preexisting equivalent integration leave one effective alternative and that refusal leaves affected arrays and patches unchanged.

**R1-F6** · P2 · defect · blocks readiness — The reload prediction prefix does not check the decal owner
- Location: `src/KingmakerGunslinger/Firing/ReloadPredictionLinePatch.cs:23`; acceptance: —
- Basis: `requirement` — mission,exit:1; origin: first_review (Reviewed the scope of the new prediction prefix and the separate native event observer.)
- Consequence: A self-reload prediction delivered to another character's decal can clear that character's legitimate attack line before the original handler performs its own filtering.
- Evidence: ReloadPredictionLinePatch.cs lines 20-32 and the global ICombatUpdateActionPredictions listener in FirearmFollowUpProbe.cs lines 1042-1058. The probe's LineOf method already identifies the decal's owning Unit at line 1022.
- Trigger: A self-targeted Reload Firearm prediction reaches a CharacterUIDecal belonging to a different unit.
- Expected: Only the requesting shooter's own erroneous self-reload visual is suppressed. Other receivers retain their native behavior.
- Actual: ReloadPredictionLinePatch checks that the command targets its executor but never checks that the receiving CharacterUIDecal belongs to that executor. It calls Hide and skips the native handler on every matching receiver. The probe observes only the shooter's decal, so another unit's valid line is unprotected by the check.
- Why it blocks / does not: The mission explicitly protects unrelated lines and valid orders.
- Requested correction: Restrict the suppression to the matching decal owner and preserve the native path for unrelated receivers. Verify the actual event delivery and lifecycle on the installed game.
- Requested evidence: Record two distinct decal owners with a legitimate line and a self-reload prediction. Show the intended line disappears only for the reloading character and the unrelated line and order survive.

**R1-F7** · P1 · evidence_gap · blocks readiness — The Snap Shot probe can pass incorrect reaction accounting
- Location: `tools/LoaderCompatHarness/FirearmSnapShotProbe.cs:439`; acceptance: —
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (Compared each native verdict with the mission's reaction matrix and examined conditions that would misleadingly pass.)
- Consequence: A missing answering reaction, duplicated shot, free discharge, swapped identical pistol or unsupported resource path can pass the submitted scenario.
- Evidence: FirearmSnapShotProbe.cs lines 114-130, 263-270, 340-362 and 425-440. ReporterRepairsProbe.cs lines 85-99 records nullable attack rolls separately. The handoff acknowledges unrun cases at lines 127-128. The domain Snap Shot test scans only source substrings.
- Trigger: A reaction command produces an attack event without a completed shot, or the opposed sequence resolves with zero answering shots or multiple shots for one trigger.
- Expected: Natural and forced cases establish the precise trigger, completed roll, exact item, chamber, inventory, budget, action usage and handling sequence for each participant.
- Actual: The opposed-user verdict accepts one to three shooter rolls and zero to three opposing rolls from one provocation. It records remaining budgets and ammunition without asserting their deltas. Other cases count RuleAttackWithWeapon events even when AttackRoll is null, compare blueprint names instead of item instances and record chamber state without checking consumption. The suite omits several required negative and interruption cases.
- Why it blocks / does not: This is the highest-risk mechanical change. The currently reported passes cannot establish exactly-once behavior or the required refusals.
- Requested correction: Assert per-provocation results for both users and independently verify completed rolls and conservation of rounds and actions. Add behavioral cases for miss, misfire, Broken, prohibited cartridges, lost authority, blocked hand, infusion limits, interrupted changes and the supported free plans. Verify the complete provider prerequisites and Improved and Greater against a comparable bow.
- Requested evidence: Supply structured real-time and turn-based positive and blocked observations, including the opposed provoking reload, Combat Reflexes reevaluation, exact costs and completed attack rolls. Demonstrate that a duplicate or missing opposing shot fails the verdict.

**R1-F8** · P2 · evidence_gap · blocks readiness — Point-Blank Master persistence is tested with directly granted facts
- Location: `tools/LoaderCompatHarness/FirearmFollowUpProbe.cs:349`; acceptance: —
- Basis: `required_evidence` — mission,exit:1; origin: first_review (Followed the candidate's controller, combat and save fixtures to determine whether the same legal selection was exercised.)
- Consequence: A broken legal selection or persistence path can be masked by injected facts. The distinction between firing immunity, scatter and independently provoking free handling remains unproven.
- Evidence: FirearmFollowUpProbe.cs lines 169-220, 240-252, 304-314 and 342-362. The handoff also identifies untested prerequisite-skipping paths at line 74.
- Trigger: The level-up selection fails to persist correctly or the ordinary and special selection paths disagree, while direct fact injection continues to work.
- Expected: The legal committed controller choice survives a fresh process and protects only the matching direct shot. Other prerequisite routes and handling retain their own rules.
- Actual: The controller commits a pistol selection on Builder. The cold-load fixture creates a different level-one witness and directly grants Focus, Specialization and mastery. The same-level comparison accepts two failed selections. The shot matrix has no scatter dispatch or free-reload case, and the selection controls omit Focus-only and scoped proficiency combinations.
- Why it blocks / does not: The mission requires a legal controller selection carried through cold load and the specified negative and dispatch controls.
- Requested correction: Save and cold-load the legally selected build. Require successful positive selections, check preview and cancellation across the published kinds and relevant selection contexts, and add Focus-only, scoped proficiency, scatter and independently provoking free-reload controls.
- Requested evidence: Show controller selections and stored native parameters before and after cold load, refusal controls, and actual opportunity reasons and budget deltas for direct, off-hand, scatter, crossbow and reload-plus-shot cases.

**R1-F9** · P2 · evidence_gap · blocks readiness — Ranged Study checks do not establish the damage and consumption claims
- Location: `tools/LoaderCompatHarness/FirearmFollowUpProbe.cs:525`; acceptance: —
- Basis: `required_evidence` — mission,exit:1; origin: first_review (Compared the provider-effect assertions with the requested matched combat and strike controls.)
- Consequence: Shared missing effects, duplicate damage, an incorrect strike amount or a missing consumption can pass and be summarized as the correct +3 and 2d6 behavior.
- Evidence: FirearmFollowUpProbe.cs lines 466-475 and 525-534. The near and far musket cases have no matching plain musket controls, and the slash between Studied Combat and Studied Strike is not established by packet counts.
- Trigger: Both weapons lose their Studied Strike effect or retain their mark, or the packet count is correct while the bonus is wrong.
- Expected: A firearm-only qualifying Investigator receives the provider's studied attack and damage bonuses, and Studied Strike resolves and consumes its mark exactly as the provider specifies.
- Actual: The Ranged Study verdict compares near pistol and bow attack bonuses, counts damage packets and compares mark-consumption booleans. Equal false values satisfy the consumption checks. It does not require a particular strike amount, exactly one consumption, or matched musket and bow attack and damage deltas at each range.
- Why it blocks / does not: The mission requires observed provider mechanics and a separate accounting of any shared discrepancy.
- Requested correction: Compare studied and unstudied attacks and damage for matched musket and bow cases inside and outside 30 feet. Identify the strike packet and consumed mark and verify a subsequent shot cannot consume it again. Include the exclusion and provider-absent controls.
- Requested evidence: Provide measured attack deltas, damage components, mark transitions and follow-up shots for each range, plus selection refusal without the qualifying gates. Report any common CotW discrepancy separately.

**R1-F10** · P2 · evidence_gap · blocks readiness — Extra Discovery qualification omits part of the roster and required controls
- Location: `tools/LoaderCompatHarness/FirearmFollowUpProbe.cs:586`; acceptance: —
- Basis: `required_evidence` — mission,exit:1,exit:3; origin: first_review (Compared the actual registration set, level-up matrix, cold-load assertion and provider sessions with section 3.)
- Consequence: A missing discovery, a level-four or level-twelve gate error, a mismatch between the two lists, an illegal grant or duplicate converted effect can escape the verdict. The handoff's eleven-choice claim is also inaccurate.
- Evidence: GunChemistBlueprints.cs lines 491-501 publishes the live set. FirearmFollowUpProbe.cs lines 542-545, 586-629 and 648-678 omit the stated checks. The candidate sessions do not schedule the absent-provider branch of the discovery probe.
- Trigger: Chemical Stability is missing, an unavailable discovery is granted early, or a converted round delivers twice after loading.
- Expected: Extra Discovery and ordinary Discovery offer the same legal live choices at matched levels and state, with one Cursed choice, no prohibited grant and exactly one converted effect after loading.
- Actual: The probe builds an eleven-entry roster that omits Chemical Stability, while production publishes three unique discoveries and nine conversion families. It begins at level five and commits the first extra choice at nine. It never asserts the Cursed boundary, compares only AllFeatures counts at startup and accepts the presence of the string ForceDamage after loading.
- Why it blocks / does not: The roster, early legal feat choice, level boundaries, grant safeguards and post-load effect are explicit acceptance requirements.
- Requested correction: Use the full live roster, compare both parent arrays and effective selectable choices, take an early legal extra feat and a different later one, and exercise level boundaries including below four and Cursed at twelve. Check duplicate and prohibited grants, resource pools, ordinary and alternate archetypes, and absence of the provider.
- Requested evidence: Provide startup identities and both lists, matched legal-choice results at the required boundaries, two committed feat choices, refused invalid grants, and a cold-load shot with one conversion delivery and the expected resource delta.

**R1-F11** · P1 · evidence_gap · blocks readiness — The damage probe derives expected damage from the result under test
- Location: `tools/LoaderCompatHarness/FirearmFollowUpProbe.cs:823`; acceptance: —
- Basis: `required_evidence` — mission,exit:1; origin: first_review (Traced the arithmetic from the original dice through the changed damage packet and the native-check oracle.)
- Consequence: A doubled Intelligence bonus or incorrect pre-rolled total can produce mutually consistent detail and HP values and still pass. The central claim that the display changed without changing damage remains unverified.
- Evidence: FirearmFollowUpProbe.cs lines 694-697, 757 and 813-830, GunChemistFirstProofProbe.cs line 174, and OrdnanceConversionRuntime.cs lines 115-153. Production now supplies PreRolledValue, AddBonus and half flags together.
- Trigger: The engine applies a bonus or halving twice, or the calculated total is wrong while the combat log and HP reflect that same wrong total.
- Expected: The independently established 7d4 subtotal of 19 and +10 produce one native 29-force packet. The ring supplies a separate 12 only when applicable.
- Actual: JudgeLines uses the observed packet's ValueWithoutReduction as the expected display amount and as the basis for expected HP loss. FireHeld queues a natural attack roll of 19, while the conversion rolls its damage dice separately. The verdict never reconciles the raw dice subtotal, summary and delivery.applied. The force case also always equips the ring.
- Why it blocks / does not: Independent native arithmetic is the decisive evidence for this engine-facing change.
- Requested correction: Control or independently observe the damage dice, compute the expected result from the infusion snapshot, and compare the detail, summary, delivery, ring event and HP change. Verify the same invariant through the shared direct, splash, Holy and transferred damage paths.
- Requested evidence: Show the 19 + 10 example with and without the ring, ordinary fire with positive, zero and negative modifiers, mitigation and half-damage controls, and unchanged critical, ownership and daily-use behavior. Include the available English and Chinese detail.

**R1-F12** · P2 · evidence_gap · blocks readiness — WFP qualification misses the blunderbuss and actual display surfaces
- Location: `tools/LoaderCompatHarness/FirearmFollowUpProbe.cs:879`; acceptance: —
- Basis: `required_evidence` — mission,exit:1; origin: first_review (Followed the changed item and category writers into WFP's label and modifier controls.)
- Consequence: A missing or duplicated Eastern group, a wrong visible feat/card label, or a blunderbuss inheriting crossbow bonuses can all survive the current checks.
- Evidence: FirearmFollowUpProbe.cs lines 864-917, ReporterRepairsProbe.cs lines 701-755 and the provider and regression session definitions. The latter's presentation launch selects enGB only.
- Trigger: The item and feat settings differ, an Eastern map entry is lost, or the blunderbuss alone receives a crossbow modifier.
- Expected: All three firearms retain their own type and exact bonuses. Real crossbows retain their benefits. Eastern names and effective groups appear once in the configured location.
- Actual: The label probe sets both WFP formats to the same value, reads a weapon category's localized text as the feat label, and never checks the rendered card. Eastern checks are skipped if a mapping is missing and use Contains without checking duplicates. The existing modifier probe still tests only pistol and musket. The absent settings branch records values without assertions and there is no disabled-provider comparison.
- Why it blocks / does not: The mission specifically adds the blunderbuss, independent settings, disabled mode and actual rendered presentation to the earlier coverage.
- Requested correction: Exercise actual feat labels and rendered inventory cards with independent format settings, absent and disabled providers, translated UI and an edited effective map. Require expected Eastern mappings and exactly one label. Extend the modifier matrix to the blunderbuss and preserve the Eastern and translated selection controls.
- Requested evidence: Show final writer order, subtype, hand-use, actual feat and card output, plus measured attack and damage deltas for the three guns and real crossbows with Training, Gloves and Focus. Include Eastern pairing with both feat copies and relevant English and Chinese presentation controls.

**R1-F13** · P2 · evidence_gap · blocks readiness — Stored-pistol evidence covers only a settled inventory layout
- Location: `tools/LoaderCompatHarness/FirearmFollowUpProbe.cs:960`; acceptance: —
- Basis: `required_evidence` — mission,exit:1; origin: first_review (Compared the visual evidence and test setup to both reported layouts, including the adjacent world and blade refresh paths.)
- Consequence: Both reported blade layouts, transient or stale equipment instances, world visibility and missing selected models can remain incorrect while the supplied image and verdict pass.
- Evidence: FirearmFollowUpProbe.cs lines 922-953 and 956-1015. The committed image demonstrates one musket-selected inventory comparison. ReporterRepairsProbe's separate katana grip fixture does not exercise inactive pistol storage.
- Trigger: A stale held prefab appears during the first refresh, after changing the third slot, or only in the world model.
- Expected: Inactive pistols remain hidden in both reported layouts while selected previews, drawn weapons, blade grip, effects and legitimate long-gun storage remain visible.
- Actual: The fixture uses a fixed four-set arrangement with a musket in set II and dual pistols in set III. It samples only the inventory doll after waiting, skips missing VisibleItem and model rows and never alters the third slot. It records no world-model or first-refresh sequence.
- Why it blocks / does not: The inventory and world comparisons and both reported layouts are required for the storage repair.
- Requested correction: Exercise the two-set and three-set blade layouts, change the third slot, switch back, reopen and cold-load. Track the expected slots in the world and doll through the first refresh and settled state, including item identity, parent, presentation flags and renderer visibility.
- Requested evidence: Provide corresponding before-and-after views and structured slot observations for both layouts, dual pistols, the selected model and musket and blunderbuss storage. Missing expected models must fail the observation.

**R1-F14** · P2 · evidence_gap · blocks readiness — The dashed-line verdict can pass without executing the intended order
- Location: `tools/LoaderCompatHarness/FirearmFollowUpProbe.cs:1186`; acceptance: —
- Basis: `required_evidence` — mission,exit:1; origin: first_review (Compared the new visual observer and the reused Deadeye scenario with the requested owner and lifecycle investigation.)
- Consequence: The test can report a clean idle character when the intended reload or attack never started, and it cannot establish that valid targeting lines survive until the correct lifecycle boundary.
- Evidence: FirearmFollowUpProbe.cs lines 1112-1167 and 1171-1225. The separate Deadeye fixture covers reach and actions but does not observe IntentionLine disposal.
- Trigger: The click is rejected, the turn becomes unusable, or the command ends before a predicted self-reload is established.
- Expected: Demonstrate the faulty self-line and its disposal against accepted orders and corresponding legitimate visual controls, or report the precise remaining observation.
- Actual: The dashed-line observer covers hover distances and a target-death sequence. Its manual case merely disables automatic reload. It records click acceptance, turn availability, orders and target death without requiring them, then forces combat exit. It does not compare an actual manual reload, click followed by Stop, and a completed legitimate order through line disposal.
- Why it blocks / does not: The mission permits a bounded investigation if a trigger is unproven. The candidate instead reports a confirmed lifecycle repair without the required controls.
- Requested correction: Require the expected turn, click, order, target and combat transitions. Add an actual manual reload, accepted click followed by Stop or movement and a completed shot, correlating command and visual state. Preserve the bounded-investigation option where evidence remains inconclusive.
- Requested evidence: Provide a short baseline and candidate sequence with actor, endpoints, command, target, queue, mode and disposal, including a legitimate targeting line and the idle and moving states. Include the Deadeye action ledger.

**R1-F15** · P1 · evidence_gap · blocks readiness — Native execution and restoration claims lack reviewable result records
- Location: `docs/V217-FIREARM-FOLLOWUP-HANDOFF.md:59`; acceptance: —
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (Reconciled the accessible execution records against the handoff and the exact candidate source history.)
- Consequence: The reviewer cannot establish which native observations actually ran against which product and observer, distinguish failed or incomplete runs from successful reruns, or confirm restoration. This affects the claimed regression controls as well as the eight repairs.
- Evidence: The transcript notice, .agent-review-inputs/evidence contents, developer-report.json validation records, and docs/V217-FIREARM-FOLLOWUP-HANDOFF.md lines 3-59. Harness revisions follow the reported product build and the report acknowledges two inferred failure causes.
- Trigger: The final checkpoint relies on the reported provider, alone, reaction, turn-based, Deadeye and regression sessions to establish gameplay and safe restoration.
- Expected: The consolidated review provides inspectable structured results bound to their original package, observer, fixture and environment, with failed runs and cleanup outcomes preserved.
- Actual: The handoff declares all eight issues confirmed and all sessions restored. The supplied transcript explicitly withholds the session log. The accessible controller evidence covers the focused gate only. The session JSON files are requests, and the native outcome and restoration records referenced in the report are outside the supplied evidence.
- Why it blocks / does not: The owner requires isolated native testing, verified restoration and evidence appropriate to each claim. The focused gate alone cannot establish these outcomes.
- Requested correction: Make sanitized native verdict extracts or equivalent reviewable evidence available through the permitted workflow. Identify session and observer versions, product identity, provider settings and relevant contracts, decisive measurements, failed and replacement outcomes, and restoration checks. Keep private logs, saves and assemblies out of Git. Re-evaluate existing immutable observations where permitted.
- Requested evidence: Supply traceable native results for the affected cases and targeted regression controls, including gear, Deadeye, empty-firearm Spellstrike, grips and selections, plus package validation and verified installation and save restoration for the reported DATA sessions.

**R1-F16** · P2 · required_gap · blocks readiness — The handoff overstates validation and omits the reporter draft
- Location: `docs/V217-FIREARM-FOLLOWUP-HANDOFF.md:30`; acceptance: —
- Basis: `requirement` — mission,exit:2,exit:3; origin: first_review (Checked the final delivery against the authoritative receipt, the production roster and all requested communication items.)
- Consequence: Howie receives overstated coverage and an incomplete requested deliverable. The current Unreleased wording also promises empty-gun reaction behavior more broadly than the implementation supports.
- Evidence: The focused log selection and completion lines and its blueprints.ledger-symbolic-link result, handoff lines 3-15, 29-31, 85-90 and 114-146, and CHANGELOG.md's Unreleased Snap Shot entry. The separate training proposal is present.
- Trigger: The consolidated review and draft communication are used for the owner's final assessment.
- Expected: The handoff accurately distinguishes registered, selected, passed and inapplicable tests, native and source-only results, limitations and owner decisions, and includes the requested unsent response.
- Actual: The handoff and developer report say all 3,529 registered tests ran. The gate selected 3,525 and one was inapplicable. The handoff reports eleven discoveries, labels the omitted reaction plans as design decisions, and concludes with regression notes without the required brief unsent reporter reply.
- Why it blocks / does not: Honest validation accounting, separation of unresolved work and the unsent reply are explicit final-checkpoint conditions.
- Requested correction: Correct the counts and roster, align completion and Unreleased claims with verified behavior, retain unresolved and inferred outcomes explicitly, and include the brief unsent reply covering confirmed improvements, outstanding issues, the belt, fighter training and independent WFP sharing. Use named focused filters for subsequent corrections.
- Requested evidence: Provide the updated handoff and Unreleased text reconciled to the applicable receipts and observations, together with the unsent reporter draft. No reporter contact or release is required.

#### Evidence assessment

- **Inspected:** AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, the enrolled mission, developer report, transcript notice, gate evidence and empty prior-findings ledger.; The complete 4,769-line feature diff, changed files, relevant adjacent implementations, new domain tests, loader harness and eight follow-up session definitions.; The handoff, Unreleased notes, separate training-group proposal and inventory image.; The reported final native product commit 66981740b1d9241f4cb1b465ab4aff0cfdd58f32 has no subsequent src changes through H. Later changes include harness and session revisions. The Snap Shot product change is isolated in 2bcb442b1c4deaed61c977d12c16a7a00268af02.
- **Executed verification:** Confirmed HEAD, the mission SHA-256, the feature history, the product-source comparison from 66981740b to H, and a clean git diff --check against 57ab042b.; Verified the controller receipt focused#24b3817b65 and its matching log SHA-256 d0b3483c98e3c6721f29fef709171911b507d94b063fccdad42420ad47e39b1e. The gate ran on H in 93.1 seconds with exit code 0 and an unchanged worktree.; The recorded gate compiled Release production code with pinned UnityModManager 0.31.1.0 and Harmony12 1.2.0.1 references. Its '.' filter selected and completed 3,525 of 3,529 registered tests, with 3,524 passes, zero failures and one inapplicable symbolic-link test. All eleven new firearm-followup cases and native-rig.holster-hidden-exact passed.; Inspected the committed before-and-after inventory image. It shows the projecting stored handguns disappearing with the musket selected.
- **Source inspection only:** Point-Blank Master uses the native root, firearm parameters and ranged attack-roll flag. The alternative prerequisite retains the original ranged check. Ranged Study and Snap Shot add provider prerequisites.; Extra Discovery publication uses the shared discovery objects and independently journals Features and AllFeatures. Existing discovery leaf prerequisites and native bomb exclusions remain present.; Ordnance packets retain pre-rolled totals and add display metadata. The actual engine interaction requires independent native arithmetic evidence.; The holster test adjustment is justified in intent. The patch reads the exact slot's m_VisualModelRenderers and avoids avatar-wide scans. The revised test remains a source-text check and cannot establish visibility through equipment refreshes.; Ten of the eleven new domain tests inspect implementation text. The Holy halving test executes the damage policy. The native harness source describes additional comparisons whose execution could not be independently confirmed.
- **Required gaps:** Correct Snap Shot dispatch, interruption handling, free-plan selection, ammunition ownership and Gun Chemist accounting.; Verify optional-provider compatibility and ownership of the prediction visual.; Complete the required behavioral comparisons for feats, discoveries, ordnance, WFP, stored pistols, reactions and the dashed line.; Supply reviewable native observations and restoration outcomes, correct the validation and completion claims, and include the unsent reporter reply.
- **Limitations:** This review used the read-only snapshot. I ran no builds, native tests, installation workflows or network operations.; The developer reports native runs on DATA using disposable Kingmaker 2.1.7b with UMM 0.32.4. The foreground transcript is withheld and the supplied evidence directory contains only the focused gate receipt and log. The native verdicts, package validation, runtime observations and restoration receipts referenced outside the snapshot were unavailable.; The reported followup-3 package SHA-256 is 8e808da7932c38c55db8ffd5c67c7e35511591fbc294f3c21345e4b367d775c5 and DLL SHA-256 is 69d0159e7849598ad9ea8b6c330712e154a9e152439549172578656fbbeada90. I could verify source continuity, but could not independently bind those bytes to the claimed native sessions.; The reporter's save, original installed mod configuration and translated provider builds were unavailable. The handoff identifies WFP and Arms and Armor as public-source builds.

#### Summary

- **Delivered behavior:** The candidate adds firearm Point-Blank Master choices, CotW Focus alternatives and reaction handling, Extra Discovery publication, ordnance packet descriptions, WFP label interception, slot-scoped pistol hiding and a reload prediction patch. It includes a separate training proposal, Unreleased notes, guarded scenarios and a passing focused compilation and domain gate. The inventory image supports one visible improvement. Full native acceptance remains unestablished.
- **Scope reviewed:** Reviewed the complete feature diff against all eight mission sections and delivery rules. Adjacent paths included native firearm parameter publication, proficiency and crossbow isolation, provider registration and rollback, movement and forced opportunities, exact equipped-item resolution, attack reload binding, Lightning Reload, dual-pistol hand policy, handling tickets, ammunition transactions, Gun Chemist purchase and discharge budgets, discovery prerequisites and exclusions, direct and splash damage, WFP modifiers, equipment refresh, Deadeye predictions, Spellstrike and the existing reporter regression probes.
- **Pending later-phase work:** none
- **Unresolved questions:** The failed Point-Blank Master reload step and stalled turn-based foe orders have inferred causes in the developer report. Their original observations and replacement results were unavailable for independent assessment.; The mission permits an explicitly isolated open limitation if safe free-reload sequencing cannot be demonstrated. The current handoff presents the excluded plans as settled design decisions without an owner amendment.
- **Remaining owner review:** Visual acceptance of the corrected models and presentation once the required comparisons are available.; Whether the Bombardier's Utility Belt should ever affect Alchemical Ordnance.; Whether to pursue a separate selectable Firearms fighter training group and, independently, optional WFP feat sharing.; Merge and release decisions.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2b1d8-0a13-7961-9229-f507572f36f0`, duration 964.9s, response sha256 `59125fb91b33b676b5e6c8d810752d8c1316c599c1ab03e4c1fff0c235287f5f`, request `kmg-codex-v217-firearm-followup-20261226012448-27bf-r01-20278c`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "607c0826a25d70ff4d242f488cfda1c8a7834941",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The focused gate passed, and the candidate contains substantive repairs for all eight issues. Snap Shot still has incorrect reload eligibility, resource accounting and command revalidation. Several required native comparisons are missing or can pass without establishing the claimed outcome. The available evidence does not support declaring all eight repairs confirmed.\n\nContinuation for Claude\nKeep the reaction work separable. Bind each firearm opportunity to its qualifying trigger, weapon and target, preserve the existing free-reload and infusion rules, and prevent hostile reloads from consuming party ammunition. Check the optional integrations against their actual active contracts and confine the prediction-line correction to its owner. Strengthen the affected probes and provide reviewable, sanitized observations tied to the tested package and harness versions, including restoration results. Reuse immutable evidence where it contains the necessary observations and rerun affected scenarios when the observer or product changes. Correct the handoff and add the unsent reporter reply. Keep the existing belt and grouping policies, use focused validation within the repository limits, and leave merge, release and reporter contact to Howie.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed HEAD, the mission SHA-256, the feature history, the product-source comparison from 66981740b to H, and a clean git diff --check against 57ab042b.",
      "Verified the controller receipt focused#24b3817b65 and its matching log SHA-256 d0b3483c98e3c6721f29fef709171911b507d94b063fccdad42420ad47e39b1e. The gate ran on H in 93.1 seconds with exit code 0 and an unchanged worktree.",
      "The recorded gate compiled Release production code with pinned UnityModManager 0.31.1.0 and Harmony12 1.2.0.1 references. Its '.' filter selected and completed 3,525 of 3,529 registered tests, with 3,524 passes, zero failures and one inapplicable symbolic-link test. All eleven new firearm-followup cases and native-rig.holster-hidden-exact passed.",
      "Inspected the committed before-and-after inventory image. It shows the projecting stored handguns disappearing with the musket selected."
    ],
    "inspected": [
      "AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, the enrolled mission, developer report, transcript notice, gate evidence and empty prior-findings ledger.",
      "The complete 4,769-line feature diff, changed files, relevant adjacent implementations, new domain tests, loader harness and eight follow-up session definitions.",
      "The handoff, Unreleased notes, separate training-group proposal and inventory image.",
      "The reported final native product commit 66981740b1d9241f4cb1b465ab4aff0cfdd58f32 has no subsequent src changes through H. Later changes include harness and session revisions. The Snap Shot product change is isolated in 2bcb442b1c4deaed61c977d12c16a7a00268af02."
    ],
    "limitations": [
      "This review used the read-only snapshot. I ran no builds, native tests, installation workflows or network operations.",
      "The developer reports native runs on DATA using disposable Kingmaker 2.1.7b with UMM 0.32.4. The foreground transcript is withheld and the supplied evidence directory contains only the focused gate receipt and log. The native verdicts, package validation, runtime observations and restoration receipts referenced outside the snapshot were unavailable.",
      "The reported followup-3 package SHA-256 is 8e808da7932c38c55db8ffd5c67c7e35511591fbc294f3c21345e4b367d775c5 and DLL SHA-256 is 69d0159e7849598ad9ea8b6c330712e154a9e152439549172578656fbbeada90. I could verify source continuity, but could not independently bind those bytes to the claimed native sessions.",
      "The reporter's save, original installed mod configuration and translated provider builds were unavailable. The handoff identifies WFP and Arms and Armor as public-source builds."
    ],
    "required_gaps": [
      "Correct Snap Shot dispatch, interruption handling, free-plan selection, ammunition ownership and Gun Chemist accounting.",
      "Verify optional-provider compatibility and ownership of the prediction visual.",
      "Complete the required behavioral comparisons for feats, discoveries, ordnance, WFP, stored pistols, reactions and the dashed line.",
      "Supply reviewable native observations and restoration outcomes, correct the validation and completion claims, and include the unsent reporter reply."
    ],
    "source_inspection_only": [
      "Point-Blank Master uses the native root, firearm parameters and ranged attack-roll flag. The alternative prerequisite retains the original ranged check. Ranged Study and Snap Shot add provider prerequisites.",
      "Extra Discovery publication uses the shared discovery objects and independently journals Features and AllFeatures. Existing discovery leaf prerequisites and native bomb exclusions remain present.",
      "Ordnance packets retain pre-rolled totals and add display metadata. The actual engine interaction requires independent native arithmetic evidence.",
      "The holster test adjustment is justified in intent. The patch reads the exact slot's m_VisualModelRenderers and avoids avatar-wide scans. The revised test remains a source-text check and cannot establish visibility through equipment refreshes.",
      "Ten of the eleven new domain tests inspect implementation text. The Holy halving test executes the damage policy. The native harness source describes additional comparisons whose execution could not be independently confirmed."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "BeforeOpportunity ignores target and accepts any otherwise usable main-hand firearm when no melee hand takes priority. Reach and sight are checked only in the separate provider threat query. Reaction captures the weapon on the first running Tick, after dispatch, and never stores the original target. Valid checks the current target for life and presence but omits its identity, continued attackability, matching Focus and the original supply. BeforeAction also lets an untracked command proceed.",
      "basis": {
        "consequence": "A forced or stale request can reach opportunity accounting without a qualifying firearm threat. A queued swap or changed target can redirect the reaction, and a reload can consume supplies after the original attack has become invalid.",
        "evidence": "CotwFirearmSnapShot.cs lines 47-52, 204-239 and 249-335 separate the threat check from authorization and capture identity late. The documented forced and disengagement routes in docs/ELVEN-BRANCHED-SPEAR-IMPLEMENTATION-EVIDENCE.md lines 112-126 and the existing AttackReload.Valid checks show why those distinctions matter.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review traced the new reaction through dispatch, initialization, handling waits and discharge.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires rejection before opportunity debit, preservation of the valid movement trigger and revalidation of the original shot.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Authorize only a qualifying Snap Shot trigger and retain its exact item, hand, target and relevant reload state through the command. Preserve legitimate disengagement and independent melee reactions.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerGunslinger/Compatibility/CotwFirearmSnapShot.cs",
        "line": 234
      },
      "priority": "P1",
      "requested_correction": "Correlate the qualifying trigger with the exact opportunity command before it can substitute another weapon or target. Validate provider eligibility, trigger position and sight appropriately for each dispatch route. Recheck identity, attackability, condition, authority, Focus and supplies after handling and before discharge.",
      "requested_evidence": "Show forced out-of-reach, blocked-sight and stale-provider requests refused without debit, a valid disengagement firing once, and swaps before the first tick and during handling, target loss or replacement, and supply changes producing no redirected shot or uncommitted expenditure.",
      "title": "Snap Shot loses the qualifying trigger and command identity",
      "trigger": "A forced opportunity bypasses the ordinary engagement query, or the active weapon, available target or cartridge selection changes between provocation and discharge."
    },
    {
      "acceptance_ids": [],
      "actual": "FreeReload accepts only the ordinary plan's Free action and explicitly rejects FreeHolsterAndDraw. It never considers the existing free Lightning Reload route. The handoff classifies both exclusions as design decisions.",
      "basis": {
        "consequence": "A character with a legal free reaction reload loses threat and the opportunity to fire. The supported once-per-round and dual-pistol cases remain unimplemented.",
        "evidence": "CotwFirearmSnapShot.cs lines 159-168, DualFirearmAttackRuntime.FreeLightning lines 404-420, LightningReloadRuntime.ResolveAction lines 226-234 and FirearmReloadHandPolicy lines 21-25 and 46-51. The handoff acknowledges the exclusions at line 126.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "Compared the new reload predicate with the existing supported free plans and the mission's explicit limited-use and holster rules.",
        "reference": "mission,exit:1,exit:3",
        "related_to": []
      },
      "blocking_rationale": "The mission requires legal free reloads with resource and handling checks. No owner amendment excludes these plans.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "An empty firearm may react when auto-use is enabled and an ordinary or limited free reload is actually legal, including a legal free holster and draw. Paid actions remain unavailable out of turn.",
      "id": "R1-F2",
      "location": {
        "file": "src/KingmakerGunslinger/Compatibility/CotwFirearmSnapShot.cs",
        "line": 164
      },
      "priority": "P1",
      "requested_correction": "Use the established free-plan eligibility and transaction rules, including the shared Lightning allowance, hand requirements, independent holster and reload reactions, exemptions and interruption checks. If a sequence cannot be demonstrated safely, isolate and report it as an open limitation under the mission's fallback.",
      "requested_evidence": "Exercise a free paper reload, a loose-ammunition free Lightning reload with available and exhausted allowance, a Swift-only refusal, a legal Gun Twirling and Quick Draw pair, a blocked hand and interruptions at each handling stage. Record ammo, allowance, reaction and action deltas.",
      "title": "Legal limited and dual-pistol free reloads are excluded",
      "trigger": "The ordinary reload costs an action but Lightning Reload is available for free, or the loading hand can legally be freed by holstering the other pistol."
    },
    {
      "acceptance_ids": [],
      "actual": "The four-argument Commit overload assigns ReloadOccasion.Background. InfuseFullAttackPolicy.ShouldBuy returns false for that occasion. CanReact checks only an infusion already on the item and does not forecast the selected reload's purchase or resulting live-shot allowance.",
      "basis": {
        "consequence": "An armed Gun Chemist can receive a plain reaction round without the selected infusion, its cost or its effect. The path can also accept a shot that would be withheld if the selected reload bought a live round.",
        "evidence": "CotwFirearmSnapShot.cs lines 181-185 and 290-291, ReloadTestMusketRuntime.cs lines 312-324 and 352-354, FastOrdnanceRules.cs lines 172-188, and GunChemistRuntime.cs lines 149-173 and 187-219. docs/GUN-CHEMIST.md lines 3-20 specifies selected automatic reload purchases.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "Tracing the overload to the established infusion policy exposed the incorrect classification.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "This changes normal selected automatic reload behavior and bypasses required resource accounting.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A selected automatic reaction reload follows the existing infusion purchase window and daily pool. A reaction gains no additional live discharge allowance.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerGunslinger/Compatibility/CotwFirearmSnapShot.cs",
        "line": 290
      },
      "priority": "P1",
      "requested_correction": "Forecast the selected reload's infusion and discharge eligibility without mutation, revalidate after handling, and commit with the appropriate selected-reload classification. Preserve existing paid rounds and the separate purchase and discharge limits.",
      "requested_evidence": "Show armed and unarmed reactions, both active infusion modes, an already-paid round, an exhausted live allowance, an exhausted pool and an interrupted reload. Record the attachment, use count, purchase marker, discharge marker and completed shot.",
      "title": "Reaction reloads bypass Gun Chemist infusion purchases",
      "trigger": "A Gun Chemist with an empty pistol, a free automatic reload and an armed infusion preference receives a provocation."
    },
    {
      "acceptance_ids": [],
      "actual": "The new reaction path permits a non-player unit with Reload Firearm selected to call EvaluateItem and Commit. Both resolve the shared player inventory regardless of the caster. The opposed-user fixture equips and selects automatic reload for the hostile unit.",
      "basis": {
        "consequence": "An empty hostile firearm can qualify based on cartridges owned by the party and remove those cartridges when it reloads.",
        "evidence": "CotwFirearmSnapShot.cs lines 159-168 and 290-291, FirearmUsePolicy.cs lines 34-37, ReloadTestMusketRuntime.cs lines 327-329 and 385-394, and FirearmSnapShotProbe.cs lines 395-407. KingmakerReloadAmmunitionInventory.Remove debits the supplied collection.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The required opposing-user case exposes a new caller of a player-inventory reload transaction.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Correct ammunition ownership is part of the required reaction costs and matters directly in the opposing-user scenario.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A reaction can use only ammunition legitimately available to its wielder. Loaded hostile firearms retain their ordinary reaction behavior.",
 

---

<!-- agent-review:v1 enrollment=kmg-codex-v217-firearm-followup-20261226012448-27bf key=r01-review part=2/2 sha256=e249e004fe1f4af7ab8aaf76c039c4e763f6125d7c0cb2d38c7ed63e285075e4 -->
_Part 2 of 2._

     "id": "R1-F4",
      "location": {
        "file": "src/KingmakerGunslinger/Compatibility/CotwFirearmSnapShot.cs",
        "line": 162
      },
      "priority": "P1",
      "requested_correction": "Bind assessment and commit to a valid ammunition source for the reacting unit. Refuse an empty hostile reaction when no supported source exists, without using the party inventory.",
      "requested_evidence": "Repeat opposing provocations after the hostile pistol empties, with party cartridges present and absent. Show unchanged party stock for the hostile reload and the correct individual chamber and opportunity deltas.",
      "title": "An opposing firearm user can reload from party inventory",
      "trigger": "An opposing Snap Shot user with automatic reload selected has an empty gun and a free paper reload while the party has cartridges."
    },
    {
      "acceptance_ids": [],
      "actual": "The CotW adapters accept a loaded assembly and static feature field, then accept any WeaponCategory Focus prerequisite in Group.Any. They do not establish that it is the intended ranged group or that the required neighboring gates remain present. Equivalent detection recognizes only the new component type. The WFP label adapter also relies on loaded assembly and method shape. ExtraDiscovery accepts any reference to native Discovery, including an optional gate, without checking whether the parent ignores prerequisites.",
      "basis": {
        "consequence": "An inactive or structurally changed provider can be modified and reported ready. An unrelated Focus group can be widened, an equivalent alternative duplicated, or a discovery parent that bypasses its child requirements extended.",
        "evidence": "CotwFirearmFocusCompatibility.cs lines 53-58 and 70-93, CotwFirearmSnapShot.cs lines 83-112 and 204-216, WeaponFocusPlusCompatibility.cs lines 59-80 and 113-145, and GunChemistBlueprints.cs lines 511-524. The new source-text tests check only the presence of these partial predicates.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "Examined optional registration, equivalent integrations, prerequisite bypasses and failure paths against the mission's compatibility rules.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission requires identity and structural validation, inactive-provider isolation, preservation of other prerequisites and safe handling of equivalent integrations.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Modify only active, unambiguous provider features with the verified prerequisite and runtime contracts. Preserve translated names, compatible existing integrations and unrelated provider behavior.",
      "id": "R1-F5",
      "location": {
        "file": "src/KingmakerGunslinger/Compatibility/CotwFirearmFocusCompatibility.cs",
        "line": 85
      },
      "priority": "P2",
      "requested_correction": "Validate the active provider and registered feature identities, intended ranged Focus alternatives and surrounding gates before mutation. Recognize equivalent integrations or refuse ambiguity. Verify Extra Discovery's mandatory parent requirement and enforcement of child prerequisites. Keep partial installation reversible and report the specific incompatibility.",
      "requested_evidence": "Provide positive translated-provider controls and negative disabled, altered-group, missing-gate and prerequisite-bypassing parent controls. Show repeated application and preexisting equivalent integration leave one effective alternative and that refusal leaves affected arrays and patches unchanged.",
      "title": "Optional integrations accept insufficiently verified provider contracts",
      "trigger": "A provider remains loaded while disabled, another integration has already supplied firearm qualification, or a provider revision changes the relevant prerequisite group or selection behavior."
    },
    {
      "acceptance_ids": [],
      "actual": "ReloadPredictionLinePatch checks that the command targets its executor but never checks that the receiving CharacterUIDecal belongs to that executor. It calls Hide and skips the native handler on every matching receiver. The probe observes only the shooter's decal, so another unit's valid line is unprotected by the check.",
      "basis": {
        "consequence": "A self-reload prediction delivered to another character's decal can clear that character's legitimate attack line before the original handler performs its own filtering.",
        "evidence": "ReloadPredictionLinePatch.cs lines 20-32 and the global ICombatUpdateActionPredictions listener in FirearmFollowUpProbe.cs lines 1042-1058. The probe's LineOf method already identifies the decal's owning Unit at line 1022.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "Reviewed the scope of the new prediction prefix and the separate native event observer.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly protects unrelated lines and valid orders.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Only the requesting shooter's own erroneous self-reload visual is suppressed. Other receivers retain their native behavior.",
      "id": "R1-F6",
      "location": {
        "file": "src/KingmakerGunslinger/Firing/ReloadPredictionLinePatch.cs",
        "line": 23
      },
      "priority": "P2",
      "requested_correction": "Restrict the suppression to the matching decal owner and preserve the native path for unrelated receivers. Verify the actual event delivery and lifecycle on the installed game.",
      "requested_evidence": "Record two distinct decal owners with a legitimate line and a self-reload prediction. Show the intended line disappears only for the reloading character and the unrelated line and order survive.",
      "title": "The reload prediction prefix does not check the decal owner",
      "trigger": "A self-targeted Reload Firearm prediction reaches a CharacterUIDecal belonging to a different unit."
    },
    {
      "acceptance_ids": [],
      "actual": "The opposed-user verdict accepts one to three shooter rolls and zero to three opposing rolls from one provocation. It records remaining budgets and ammunition without asserting their deltas. Other cases count RuleAttackWithWeapon events even when AttackRoll is null, compare blueprint names instead of item instances and record chamber state without checking consumption. The suite omits several required negative and interruption cases.",
      "basis": {
        "consequence": "A missing answering reaction, duplicated shot, free discharge, swapped identical pistol or unsupported resource path can pass the submitted scenario.",
        "evidence": "FirearmSnapShotProbe.cs lines 114-130, 263-270, 340-362 and 425-440. ReporterRepairsProbe.cs lines 85-99 records nullable attack rolls separately. The handoff acknowledges unrun cases at lines 127-128. The domain Snap Shot test scans only source substrings.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "Compared each native verdict with the mission's reaction matrix and examined conditions that would misleadingly pass.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "This is the highest-risk mechanical change. The currently reported passes cannot establish exactly-once behavior or the required refusals.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Natural and forced cases establish the precise trigger, completed roll, exact item, chamber, inventory, budget, action usage and handling sequence for each participant.",
      "id": "R1-F7",
      "location": {
        "file": "tools/LoaderCompatHarness/FirearmSnapShotProbe.cs",
        "line": 439
      },
      "priority": "P1",
      "requested_correction": "Assert per-provocation results for both users and independently verify completed rolls and conservation of rounds and actions. Add behavioral cases for miss, misfire, Broken, prohibited cartridges, lost authority, blocked hand, infusion limits, interrupted changes and the supported free plans. Verify the complete provider prerequisites and Improved and Greater against a comparable bow.",
      "requested_evidence": "Supply structured real-time and turn-based positive and blocked observations, including the opposed provoking reload, Combat Reflexes reevaluation, exact costs and completed attack rolls. Demonstrate that a duplicate or missing opposing shot fails the verdict.",
      "title": "The Snap Shot probe can pass incorrect reaction accounting",
      "trigger": "A reaction command produces an attack event without a completed shot, or the opposed sequence resolves with zero answering shots or multiple shots for one trigger."
    },
    {
      "acceptance_ids": [],
      "actual": "The controller commits a pistol selection on Builder. The cold-load fixture creates a different level-one witness and directly grants Focus, Specialization and mastery. The same-level comparison accepts two failed selections. The shot matrix has no scatter dispatch or free-reload case, and the selection controls omit Focus-only and scoped proficiency combinations.",
      "basis": {
        "consequence": "A broken legal selection or persistence path can be masked by injected facts. The distinction between firing immunity, scatter and independently provoking free handling remains unproven.",
        "evidence": "FirearmFollowUpProbe.cs lines 169-220, 240-252, 304-314 and 342-362. The handoff also identifies untested prerequisite-skipping paths at line 74.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "Followed the candidate's controller, combat and save fixtures to determine whether the same legal selection was exercised.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission requires a legal controller selection carried through cold load and the specified negative and dispatch controls.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The legal committed controller choice survives a fresh process and protects only the matching direct shot. Other prerequisite routes and handling retain their own rules.",
      "id": "R1-F8",
      "location": {
        "file": "tools/LoaderCompatHarness/FirearmFollowUpProbe.cs",
        "line": 349
      },
      "priority": "P2",
      "requested_correction": "Save and cold-load the legally selected build. Require successful positive selections, check preview and cancellation across the published kinds and relevant selection contexts, and add Focus-only, scoped proficiency, scatter and independently provoking free-reload controls.",
      "requested_evidence": "Show controller selections and stored native parameters before and after cold load, refusal controls, and actual opportunity reasons and budget deltas for direct, off-hand, scatter, crossbow and reload-plus-shot cases.",
      "title": "Point-Blank Master persistence is tested with directly granted facts",
      "trigger": "The level-up selection fails to persist correctly or the ordinary and special selection paths disagree, while direct fact injection continues to work."
    },
    {
      "acceptance_ids": [],
      "actual": "The Ranged Study verdict compares near pistol and bow attack bonuses, counts damage packets and compares mark-consumption booleans. Equal false values satisfy the consumption checks. It does not require a particular strike amount, exactly one consumption, or matched musket and bow attack and damage deltas at each range.",
      "basis": {
        "consequence": "Shared missing effects, duplicate damage, an incorrect strike amount or a missing consumption can pass and be summarized as the correct +3 and 2d6 behavior.",
        "evidence": "FirearmFollowUpProbe.cs lines 466-475 and 525-534. The near and far musket cases have no matching plain musket controls, and the slash between Studied Combat and Studied Strike is not established by packet counts.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "Compared the provider-effect assertions with the requested matched combat and strike controls.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission requires observed provider mechanics and a separate accounting of any shared discrepancy.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A firearm-only qualifying Investigator receives the provider's studied attack and damage bonuses, and Studied Strike resolves and consumes its mark exactly as the provider specifies.",
      "id": "R1-F9",
      "location": {
        "file": "tools/LoaderCompatHarness/FirearmFollowUpProbe.cs",
        "line": 525
      },
      "priority": "P2",
      "requested_correction": "Compare studied and unstudied attacks and damage for matched musket and bow cases inside and outside 30 feet. Identify the strike packet and consumed mark and verify a subsequent shot cannot consume it again. Include the exclusion and provider-absent controls.",
      "requested_evidence": "Provide measured attack deltas, damage components, mark transitions and follow-up shots for each range, plus selection refusal without the qualifying gates. Report any common CotW discrepancy separately.",
      "title": "Ranged Study checks do not establish the damage and consumption claims",
      "trigger": "Both weapons lose their Studied Strike effect or retain their mark, or the packet count is correct while the bonus is wrong."
    },
    {
      "acceptance_ids": [],
      "actual": "The probe builds an eleven-entry roster that omits Chemical Stability, while production publishes three unique discoveries and nine conversion families. It begins at level five and commits the first extra choice at nine. It never asserts the Cursed boundary, compares only AllFeatures counts at startup and accepts the presence of the string ForceDamage after loading.",
      "basis": {
        "consequence": "A missing discovery, a level-four or level-twelve gate error, a mismatch between the two lists, an illegal grant or duplicate converted effect can escape the verdict. The handoff's eleven-choice claim is also inaccurate.",
        "evidence": "GunChemistBlueprints.cs lines 491-501 publishes the live set. FirearmFollowUpProbe.cs lines 542-545, 586-629 and 648-678 omit the stated checks. The candidate sessions do not schedule the absent-provider branch of the discovery probe.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "Compared the actual registration set, level-up matrix, cold-load assertion and provider sessions with section 3.",
        "reference": "mission,exit:1,exit:3",
        "related_to": []
      },
      "blocking_rationale": "The roster, early legal feat choice, level boundaries, grant safeguards and post-load effect are explicit acceptance requirements.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Extra Discovery and ordinary Discovery offer the same legal live choices at matched levels and state, with one Cursed choice, no prohibited grant and exactly one converted effect after loading.",
      "id": "R1-F10",
      "location": {
        "file": "tools/LoaderCompatHarness/FirearmFollowUpProbe.cs",
        "line": 586
      },
      "priority": "P2",
      "requested_correction": "Use the full live roster, compare both parent arrays and effective selectable choices, take an early legal extra feat and a different later one, and exercise level boundaries including below four and Cursed at twelve. Check duplicate and prohibited grants, resource pools, ordinary and alternate archetypes, and absence of the provider.",
      "requested_evidence": "Provide startup identities and both lists, matched legal-choice results at the required boundaries, two committed feat choices, refused invalid grants, and a cold-load shot with one conversion delivery and the expected resource delta.",
      "title": "Extra Discovery qualification omits part of the roster and required controls",
      "trigger": "Chemical Stability is missing, an unavailable discovery is granted early, or a converted round delivers twice after loading."
    },
    {
      "acceptance_ids": [],
      "actual": "JudgeLines uses the observed packet's ValueWithoutReduction as the expected display amount and as the basis for expected HP loss. FireHeld queues a natural attack roll of 19, while the conversion rolls its damage dice separately. The verdict never reconciles the raw dice subtotal, summary and delivery.applied. The force case also always equips the ring.",
      "basis": {
        "consequence": "A doubled Intelligence bonus or incorrect pre-rolled total can produce mutually consistent detail and HP values and still pass. The central claim that the display changed without changing damage remains unverified.",
        "evidence": "FirearmFollowUpProbe.cs lines 694-697, 757 and 813-830, GunChemistFirstProofProbe.cs line 174, and OrdnanceConversionRuntime.cs lines 115-153. Production now supplies PreRolledValue, AddBonus and half flags together.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "Traced the arithmetic from the original dice through the changed damage packet and the native-check oracle.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Independent native arithmetic is the decisive evidence for this engine-facing change.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The independently established 7d4 subtotal of 19 and +10 produce one native 29-force packet. The ring supplies a separate 12 only when applicable.",
      "id": "R1-F11",
      "location": {
        "file": "tools/LoaderCompatHarness/FirearmFollowUpProbe.cs",
        "line": 823
      },
      "priority": "P1",
      "requested_correction": "Control or independently observe the damage dice, compute the expected result from the infusion snapshot, and compare the detail, summary, delivery, ring event and HP change. Verify the same invariant through the shared direct, splash, Holy and transferred damage paths.",
      "requested_evidence": "Show the 19 + 10 example with and without the ring, ordinary fire with positive, zero and negative modifiers, mitigation and half-damage controls, and unchanged critical, ownership and daily-use behavior. Include the available English and Chinese detail.",
      "title": "The damage probe derives expected damage from the result under test",
      "trigger": "The engine applies a bonus or halving twice, or the calculated total is wrong while the combat log and HP reflect that same wrong total."
    },
    {
      "acceptance_ids": [],
      "actual": "The label probe sets both WFP formats to the same value, reads a weapon category's localized text as the feat label, and never checks the rendered card. Eastern checks are skipped if a mapping is missing and use Contains without checking duplicates. The existing modifier probe still tests only pistol and musket. The absent settings branch records values without assertions and there is no disabled-provider comparison.",
      "basis": {
        "consequence": "A missing or duplicated Eastern group, a wrong visible feat/card label, or a blunderbuss inheriting crossbow bonuses can all survive the current checks.",
        "evidence": "FirearmFollowUpProbe.cs lines 864-917, ReporterRepairsProbe.cs lines 701-755 and the provider and regression session definitions. The latter's presentation launch selects enGB only.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "Followed the changed item and category writers into WFP's label and modifier controls.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission specifically adds the blunderbuss, independent settings, disabled mode and actual rendered presentation to the earlier coverage.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "All three firearms retain their own type and exact bonuses. Real crossbows retain their benefits. Eastern names and effective groups appear once in the configured location.",
      "id": "R1-F12",
      "location": {
        "file": "tools/LoaderCompatHarness/FirearmFollowUpProbe.cs",
        "line": 879
      },
      "priority": "P2",
      "requested_correction": "Exercise actual feat labels and rendered inventory cards with independent format settings, absent and disabled providers, translated UI and an edited effective map. Require expected Eastern mappings and exactly one label. Extend the modifier matrix to the blunderbuss and preserve the Eastern and translated selection controls.",
      "requested_evidence": "Show final writer order, subtype, hand-use, actual feat and card output, plus measured attack and damage deltas for the three guns and real crossbows with Training, Gloves and Focus. Include Eastern pairing with both feat copies and relevant English and Chinese presentation controls.",
      "title": "WFP qualification misses the blunderbuss and actual display surfaces",
      "trigger": "The item and feat settings differ, an Eastern map entry is lost, or the blunderbuss alone receives a crossbow modifier."
    },
    {
      "acceptance_ids": [],
      "actual": "The fixture uses a fixed four-set arrangement with a musket in set II and dual pistols in set III. It samples only the inventory doll after waiting, skips missing VisibleItem and model rows and never alters the third slot. It records no world-model or first-refresh sequence.",
      "basis": {
        "consequence": "Both reported blade layouts, transient or stale equipment instances, world visibility and missing selected models can remain incorrect while the supplied image and verdict pass.",
        "evidence": "FirearmFollowUpProbe.cs lines 922-953 and 956-1015. The committed image demonstrates one musket-selected inventory comparison. ReporterRepairsProbe's separate katana grip fixture does not exercise inactive pistol storage.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "Compared the visual evidence and test setup to both reported layouts, including the adjacent world and blade refresh paths.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The inventory and world comparisons and both reported layouts are required for the storage repair.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Inactive pistols remain hidden in both reported layouts while selected previews, drawn weapons, blade grip, effects and legitimate long-gun storage remain visible.",
      "id": "R1-F13",
      "location": {
        "file": "tools/LoaderCompatHarness/FirearmFollowUpProbe.cs",
        "line": 960
      },
      "priority": "P2",
      "requested_correction": "Exercise the two-set and three-set blade layouts, change the third slot, switch back, reopen and cold-load. Track the expected slots in the world and doll through the first refresh and settled state, including item identity, parent, presentation flags and renderer visibility.",
      "requested_evidence": "Provide corresponding before-and-after views and structured slot observations for both layouts, dual pistols, the selected model and musket and blunderbuss storage. Missing expected models must fail the observation.",
      "title": "Stored-pistol evidence covers only a settled inventory layout",
      "trigger": "A stale held prefab appears during the first refresh, after changing the third slot, or only in the world model."
    },
    {
      "acceptance_ids": [],
      "actual": "The dashed-line observer covers hover distances and a target-death sequence. Its manual case merely disables automatic reload. It records click acceptance, turn availability, orders and target death without requiring them, then forces combat exit. It does not compare an actual manual reload, click followed by Stop, and a completed legitimate order through line disposal.",
      "basis": {
        "consequence": "The test can report a clean idle character when the intended reload or attack never started, and it cannot establish that valid targeting lines survive until the correct lifecycle boundary.",
        "evidence": "FirearmFollowUpProbe.cs lines 1112-1167 and 1171-1225. The separate Deadeye fixture covers reach and actions but does not observe IntentionLine disposal.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "Compared the new visual observer and the reused Deadeye scenario with the requested owner and lifecycle investigation.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission permits a bounded investigation if a trigger is unproven. The candidate instead reports a confirmed lifecycle repair without the required controls.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Demonstrate the faulty self-line and its disposal against accepted orders and corresponding legitimate visual controls, or report the precise remaining observation.",
      "id": "R1-F14",
      "location": {
        "file": "tools/LoaderCompatHarness/FirearmFollowUpProbe.cs",
        "line": 1186
      },
      "priority": "P2",
      "requested_correction": "Require the expected turn, click, order, target and combat transitions. Add an actual manual reload, accepted click followed by Stop or movement and a completed shot, correlating command and visual state. Preserve the bounded-investigation option where evidence remains inconclusive.",
      "requested_evidence": "Provide a short baseline and candidate sequence with actor, endpoints, command, target, queue, mode and disposal, including a legitimate targeting line and the idle and moving states. Include the Deadeye action ledger.",
      "title": "The dashed-line verdict can pass without executing the intended order",
      "trigger": "The click is rejected, the turn becomes unusable, or the command ends before a predicted self-reload is established."
    },
    {
      "acceptance_ids": [],
      "actual": "The handoff declares all eight issues confirmed and all sessions restored. The supplied transcript explicitly withholds the session log. The accessible controller evidence covers the focused gate only. The session JSON files are requests, and the native outcome and restoration records referenced in the report are outside the supplied evidence.",
      "basis": {
        "consequence": "The reviewer cannot establish which native observations actually ran against which product and observer, distinguish failed or incomplete runs from successful reruns, or confirm restoration. This affects the claimed regression controls as well as the eight repairs.",
        "evidence": "The transcript notice, .agent-review-inputs/evidence contents, developer-report.json validation records, and docs/V217-FIREARM-FOLLOWUP-HANDOFF.md lines 3-59. Harness revisions follow the reported product build and the report acknowledges two inferred failure causes.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "Reconciled the accessible execution records against the handoff and the exact candidate source history.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The owner requires isolated native testing, verified restoration and evidence appropriate to each claim. The focused gate alone cannot establish these outcomes.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The consolidated review provides inspectable structured results bound to their original package, observer, fixture and environment, with failed runs and cleanup outcomes preserved.",
      "id": "R1-F15",
      "location": {
        "file": "docs/V217-FIREARM-FOLLOWUP-HANDOFF.md",
        "line": 59
      },
      "priority": "P1",
      "requested_correction": "Make sanitized native verdict extracts or equivalent reviewable evidence available through the permitted workflow. Identify session and observer versions, product identity, provider settings and relevant contracts, decisive measurements, failed and replacement outcomes, and restoration checks. Keep private logs, saves and assemblies out of Git. Re-evaluate existing immutable observations where permitted.",
      "requested_evidence": "Supply traceable native results for the affected cases and targeted regression controls, including gear, Deadeye, empty-firearm Spellstrike, grips and selections, plus package validation and verified installation and save restoration for the reported DATA sessions.",
      "title": "Native execution and restoration claims lack reviewable result records",
      "trigger": "The final checkpoint relies on the reported provider, alone, reaction, turn-based, Deadeye and regression sessions to establish gameplay and safe restoration."
    },
    {
      "acceptance_ids": [],
      "actual": "The handoff and developer report say all 3,529 registered tests ran. The gate selected 3,525 and one was inapplicable. The handoff reports eleven discoveries, labels the omitted reaction plans as design decisions, and concludes with regression notes without the required brief unsent reporter reply.",
      "basis": {
        "consequence": "Howie receives overstated coverage and an incomplete requested deliverable. The current Unreleased wording also promises empty-gun reaction behavior more broadly than the implementation supports.",
        "evidence": "The focused log selection and completion lines and its blueprints.ledger-symbolic-link result, handoff lines 3-15, 29-31, 85-90 and 114-146, and CHANGELOG.md's Unreleased Snap Shot entry. The separate training proposal is present.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "Checked the final delivery against the authoritative receipt, the production roster and all requested communication items.",
        "reference": "mission,exit:2,exit:3",
        "related_to": []
      },
      "blocking_rationale": "Honest validation accounting, separation of unresolved work and the unsent reply are explicit final-checkpoint conditions.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The handoff accurately distinguishes registered, selected, passed and inapplicable tests, native and source-only results, limitations and owner decisions, and includes the requested unsent response.",
      "id": "R1-F16",
      "location": {
        "file": "docs/V217-FIREARM-FOLLOWUP-HANDOFF.md",
        "line": 30
      },
      "priority": "P2",
      "requested_correction": "Correct the counts and roster, align completion and Unreleased claims with verified behavior, retain unresolved and inferred outcomes explicitly, and include the brief unsent reply covering confirmed improvements, outstanding issues, the belt, fighter training and independent WFP sharing. Use named focused filters for subsequent corrections.",
      "requested_evidence": "Provide the updated handoff and Unreleased text reconciled to the applicable receipts and observations, together with the unsent reporter draft. No reporter contact or release is required.",
      "title": "The handoff overstates validation and omits the reporter draft",
      "trigger": "The consolidated review and draft communication are used for the owner's final assessment."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-v217-firearm-followup-20261226012448-27bf-r01-20278c",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate adds firearm Point-Blank Master choices, CotW Focus alternatives and reaction handling, Extra Discovery publication, ordnance packet descriptions, WFP label interception, slot-scoped pistol hiding and a reload prediction patch. It includes a separate training proposal, Unreleased notes, guarded scenarios and a passing focused compilation and domain gate. The inventory image supports one visible improvement. Full native acceptance remains unestablished.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Visual acceptance of the corrected models and presentation once the required comparisons are available.",
      "Whether the Bombardier's Utility Belt should ever affect Alchemical Ordnance.",
      "Whether to pursue a separate selectable Firearms fighter training group and, independently, optional WFP feat sharing.",
      "Merge and release decisions."
    ],
    "scope_reviewed": "Reviewed the complete feature diff against all eight mission sections and delivery rules. Adjacent paths included native firearm parameter publication, proficiency and crossbow isolation, provider registration and rollback, movement and forced opportunities, exact equipped-item resolution, attack reload binding, Lightning Reload, dual-pistol hand policy, handling tickets, ammunition transactions, Gun Chemist purchase and discharge budgets, discovery prerequisites and exclusions, direct and splash damage, WFP modifiers, equipment refresh, Deadeye predictions, Spellstrike and the existing reporter regression probes.",
    "unresolved_questions": [
      "The failed Point-Blank Master reload step and stalled turn-based foe orders have inferred causes in the developer report. Their original observations and replacement results were unavailable for independent assessment.",
      "The mission permits an explicitly isolated open limitation if safe free-reload sequencing cannot be demonstrated. The current handoff presents the excluded plans as settled design decisions without an owner amendment."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
