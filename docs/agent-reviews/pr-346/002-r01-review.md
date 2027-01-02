<!-- agent-review:v1 enrollment=kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a key=r01-review part=1/1 sha256=9cc9d88091d22e6150d0f3e650b57b8f0a73137cd50201faf12238ab491f1e03 -->
### Codex GPT-6.3 Astra — review — round 1 — candidate `0fc893e415`

**Decision:** `changes_required` — The clean run establishes that the game can leave the longsword inactive after loading a saved form. The evidence does not establish the complete comparison required for S02-A. The only completed TRE run predates the final fixture and updated product, the no-save attack was omitted, and 40 state comparisons contradict the handoff's equality claim.

Continuation for Claude

Preserve the demonstrated shared failure and the existing failure records. Complete the observations of item identity, weapon-dependent modifiers and command availability, capture the form-ending transitions and confirm the no-save result with an actual attack. Validate the product-omission guard, then run the affected paired sessions with the corrected observer and current product through the authorized guarded routes. Reconcile the recorded differences and update the handoff with the actual scope and evidence. Keep unresolved additional TRE effects open. Stay within S02-A, use uncrafted stock and isolated saves, and make no global equipment repair, release or changes to excluded work.

#### Findings

**R1-F1** · P1 · required_gap · blocks readiness — The evidence omits command availability and contradicts the claimed complete agreement
- Location: `tools/LoaderCompatHarness/SavedFormProbe.cs:305`; acceptance: S02-A
- Basis: `requirement` — mission,exit:1,exit:3; origin: first_review (The first review compared every recorded field against the mission's command and modifier requirements.)
- Consequence: The comparison cannot distinguish an ordinary extra TRE grant from a lost or disabled command, or identify an additional weapon-dependent bonus loss. The blanket equality and closure statements exceed the evidence.
- Evidence: SavedFormProbe.cs:303-305. Compare evidence/known-issues/s02-a-saved-form-weapon.json:291-316 with 1784-1809 and the subsequent state rows. The eight recorded attack results do match. The older WeaponBonusSavedFormProbe records named modifiers and off-hand selection state separately.
- Trigger: Compare the TRE and game-only actors after the first form ends, then follow those same actors through the save, reload and recovery.
- Expected: Record the relevant available commands and modifiers at each edge, distinguish their identities and state, and explain any TRE-specific changes separately from the shared empty-hand failure.
- Actual: Observe records counts of abilities, toggles and facts, plus aggregate AdditionalAttackBonus and AdditionalDamage values. It records neither command identities nor availability or toggle state. Both aggregate modifiers are zero throughout. The handoff says all 56 observations agree, but the TRE run has 20 facts and three toggles versus 19 and two without TRE in 40 of 48 state rows, starting at the no-save form end and including the unchanged character.
- Why it blocks / does not: Separating any extra TRE loss is an explicit obligation once the clean game reproduces the failure. The current observations cannot support that disposition.
- Requested correction: Capture the relevant command and toggle identities, availability and selection state, and identifiable weapon-dependent modifier contributions or their confirmed absence. Reconcile the extra fact and toggle against the unchanged actor. Use the existing uncrafted TRE controls where needed to distinguish the known bonus and off-hand effects. Correct the handoff's equality and S02-B conclusions to reflect what is established.
- Requested evidence: Paired native rows showing command and modifier changes before, during and after the form, after loading and after the set switch, with a field-level comparison explaining the differing facts and toggles and any remaining unverified TRE effects.

**R1-F2** · P1 · evidence_gap · blocks readiness — The product-present comparison predates the final fixture and updated master
- Location: `docs/KNOWN-ISSUE-S02-A-HANDOFF.md:50`; acceptance: S02-A
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (The supplied run identities and commit history establish the mismatch in the original submission.)
- Consequence: The clean run proves an upstream failure is possible, but the current TRE build could add a different failure or change the attack outcome without appearing in this comparison.
- Evidence: The evidence identifies distinct harness trees at lines 5276-5285. The e7d1a7953..HEAD diff adds Translocate before each attack and changes production equipment resolution and native command admission, including ExactEquippedFirearmResolver and EmptyFirearmAttackCommandPatch.
- Trigger: Evaluate the current 0.0.223 product with the final attacker positioning after loading and ending a saved transformation.
- Expected: Use the final affected fixture and current product for the TRE side of the comparison, with the clean counterpart bound to the same observation design.
- Actual: The only complete TRE session ran on OLD LAPTOP with 0.0.222 at e7d1a7953. The probe subsequently changed attacker placement, and master 0.0.223 was merged. The completed DATA session at a2078b545 deliberately removed TRE before launch. The handoff explicitly says the TRE session was not repeated.
- Why it blocks / does not: The mission explicitly requires rechecking affected behavior after the base lands and rerunning an affected route after observer or fixture changes.
- Requested correction: After batching the probe corrections, repeat the affected paired native comparison on the updated source. Keep the older runs identified as historical evidence. Match the relevant inputs and account for any unavoidable machine or loader differences.
- Requested evidence: Fresh paired launch records identifying source, product and harness hashes, fixture, machine and loader, active mods, saved actors, attacks and verified transaction restoration. Documentation-only commits may retain the correctly bound evidence.

**R1-F3** · P2 · required_gap · blocks readiness — The no-save control never attacks and the earlier form-ending edges are missed
- Location: `tools/LoaderCompatHarness/SavedFormProbe.cs:175`; acceptance: S02-A
- Basis: `requirement` — mission,exit:1,exit:3; origin: first_review (The first review traced each requested branch from form removal through its first recorded attack.)
- Consequence: A no-save actor can pass the getter check while its actual attack uses another weapon. A transient loss or recovery immediately after direct removal or dispel can disappear before the common observation. The boosted dispel can be mistaken for a legal player-cast comparison.
- Evidence: SavedFormProbe.cs:169-181, 194-200 and 259-274. The handoff's no-save row explicitly says 'Not ordered'. The JSON contains nextAttack only for continue and loaded, and reports the intervening expiry waits.
- Trigger: End the initial unsaved form, or follow the removed and dispelled actors while the timed actor still has most of its duration remaining.
- Expected: Observe each form-ending transition when it occurs and confirm the no-save, save-and-continue and fresh-load outcomes with actual attacks. Label synthetic and forced conditions accurately.
- Actual: Setup calls Kept after the no-save form ends and immediately reapplies the form without an attack. EndForms also performs the dispel and direct removal before waiting for the third actor's expiry. The first post-removal observation comes after approximately 6 or 38–40 game seconds plus 30 frames. The handoff describes a game dispel without disclosing the injected +100 bonus.
- Why it blocks / does not: The mission requires the next actual attack to confirm the comparison and observations at each edge. Genuine expiry is useful evidence, but it does not fill the missing no-save attack or earlier removal observations.
- Requested correction: Add an actual no-save attack control before another transformation intervenes, using a separate disposable branch if needed to preserve save eligibility. Capture direct removal and dispel outcomes before waiting for expiry, retain the later settled observation, and disclose the boosted synthetic dispel. Preserve the genuine expiry comparison.
- Requested evidence: Native attack events for the no-save actors and control in both profiles, immediate post-removal observations showing which forms ended, recorded expiry timing, and accurate descriptions of the synthetic setup and dispel check.

**R1-F4** · P2 · required_gap · blocks readiness — The item-instance field describes a cached sword instead of the live slot occupant
- Location: `tools/LoaderCompatHarness/SavedFormProbe.cs:301`; acceptance: S02-A
- Basis: `requirement` — mission,exit:1; origin: first_review (The first review traced the source of the recorded item-instance field and the handoff's identity claim.)
- Consequence: The records show the expected blueprint and net inventory count, but cannot demonstrate which instance occupies the physical slot at every edge or support the unrestricted assertion that nothing was lost or doubled.
- Evidence: SavedFormProbe.cs:191, 277-282 and 289-312. For example the DATA expiry actor's reported hash changes from f5817000 to dccb0000 across processes. The repository documents the lack of persistent ItemEntity.UniqueId in docs/WIN10-AUTONOMOUS-RUNTIME-TESTING.md:687-689.
- Trigger: Observe a physical slot while the effective hand is polymorphed or empty, particularly across a save or fresh load of four identical longswords.
- Expected: Observe the actual occupants of both physical slots on each edge and compare them with the tracked weapon within each process. Bound cross-process claims to a valid saved identity witness.
- Actual: swordInstance hashes the cached swords[pair.Key] captured by Remember at the start of a stage. Slot records only the current blueprint name and flags. Remember adopts the slot's current contents again after saving or loading. An identical replacement can therefore leave the reported cached instance unchanged within a stage or be silently adopted at the next one.
- Why it blocks / does not: Item-instance evidence is explicitly required to distinguish an inactive hand from a missing, exchanged or recreated item.
- Requested correction: Record the live slot occupants and their reference relationships to the tracked sword and attack weapon. Preserve a suitable saved owner, set, slot and item-property receipt, or use a disclosed fixture-only discriminator if exact cross-save copy identity is claimed. Label process-local hashes and narrow the handoff's claim to the available proof.
- Requested evidence: Rows demonstrating the live physical item and reference comparisons during the form, at removal, after saving and after recovery, plus a cross-process comparison that states its identity limits without assuming a persistent engine item GUID.

**R1-F5** · P2 · defect · blocks readiness — The shared product-omission option admits existing mod-dependent fixtures
- Location: `scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1:253`; acceptance: S02-A
- Basis: `protected_guarantee` — instruction:AGENTS.md,instruction:docs/VALIDATION-POLICY.md; origin: first_review (The new shared product-omission branch was examined against existing save-backed callers and the required safety-check policy.)
- Consequence: A misconfigured comparison can load a mod-dependent fixture without its required product before any post-launch identity check runs. Isolation protects the owner's original files, but it does not make that comparison authorized or valid.
- Evidence: Invoke-LoaderCompatSession.ps1:253-270 accepts arbitrary fixtureSaves and only checks for a product property. HarnessRunner.cs:124-158 loads the supplied save before executing harness steps. Existing turn-undead-provider-round-twenty-two-writer.json illustrates a harness-only mod-dependent fixture. The supplied positive runs do not exercise refusal of such inputs.
- Trigger: Select withoutProduct on a harness-only recipe whose input save requires TRE, or supply a string-valued false flag when generating a session.
- Expected: Product omission must be an explicit boolean opt-in for an authorized product-independent fixture or save-free route. Ambiguous inputs and product-dependent saves must be refused before loading.
- Actual: The shared runner enables product removal for any ordinary harness-only session with a truthy withoutProduct value. It rejects product scenario blocks but does not establish that the incoming fixture was created without TRE. A nonempty JSON string such as "false" also enables removal. Existing harness-only recipes accept saves containing TRE state. No focused negative checks of this new mode are supplied.
- Why it blocks / does not: The mission forbids stripping a mod from an existing save. The new omission mode needs a fail-closed boundary for its authorized clean fixtures and focused negative verification.
- Requested correction: Constrain the omission route to inputs established as safe without the product, including its own newly written saves. Reject ambiguous flag values and incompatible recipes before launch. Preserve normal product-required behavior and the existing transaction protections.
- Requested evidence: Focused offline positive and negative checks covering the authorized clean recipe, an omitted or false flag, a malformed flag, a product-dependent fixture or product scenario, and rejection of unexpected product identity. Retain the guarded clean-session observations.

**R1-F6** · P2 · evidence_gap · blocks readiness — The ownership and failed-run records are incomplete
- Location: `docs/KNOWN-ISSUE-S02-A-HANDOFF.md:48`; acceptance: S02-A
- Basis: `required_evidence` — mission,exit:2,exit:3; origin: first_review (The first review reconciled the handoff's ownership and execution claims with the supplied records and repository history.)
- Consequence: The reviewer cannot reconcile the required intake ownership check or verify the blanket restoration claim for the three omitted failures, including the failures that motivated the new guard.
- Evidence: docs/KNOWN-ISSUE-S02-A-HANDOFF.md:11-15 and 46-57. Git history shows intake based on bfa1090a6 and #329 landing at be08c193b before the updated base. The four supplied runs have restoration records, while the foreground transcript is withheld.
- Trigger: Audit the change from the intake base to 0.0.223 and reconcile the handoff's claim of restoration after every session.
- Expected: Report the intake and handoff ownership snapshots separately, account for the landed excluded work, and identify the material failed sessions and their actual restoration outcomes.
- Actual: The handoff gives one combined PR list for intake and handoff despite the intervening #329 merge, and omits #329 from its ownership accounting. It also mentions three earlier failed DATA sessions, including two contaminated comparisons, without their run identities, commands, durations or corresponding restoration evidence. The evidence file contains only the other four sessions.
- Why it blocks / does not: The mission explicitly requires the two ownership inventories, retention of failures and verifiable restoration reporting even for failed runs.
- Requested correction: Complete the ownership and run ledger from existing records, including the actual guarded commands or equivalent reproducible arguments, run identities and restoration outcomes. If an older record is unavailable, identify the missing evidence and qualify the corresponding claim. Keep private logs and saves out of the repository.
- Requested evidence: A reconciled intake and handoff record showing #329's transition and relevant overlap, plus sanitized references or structured summaries for the three earlier DATA failures and any unresolved restoration status.

#### Evidence assessment

- **Inspected:** All 6,034 lines of the supplied feature diff, including the mission, handoff, session definitions, runner changes, new probe and structured evidence.; AGENTS.md, validation policy, review workflow, known-issue history, loader compatibility and relevant runtime persistence documentation, developer report, transcript guide, gate receipt and log, and empty prior-findings ledger.; Prior saved-form and polymorph probes, DeedLifecycleProbe dispatch and attack helpers, DualPistolSelection, ExactEquippedFirearmResolver, EmptyFirearmAttackCommandPatch and the intervening master changes.; Loader harness build, startup, request handling, profile isolation, loader identity, save and fresh-load handling, probe lifecycle, package admission, staging, transaction completion and offline safety checks.
- **Executed verification:** Verified the snapshot HEAD, merge ancestry, eight-file change set, mission SHA-256 and controller gate log SHA-256. The feature diff's complete evidence JSON matches the snapshot.; The controller receipt confirms the focused gate at 0fc893e415da320c74f4628aa6f1da3e38f0f433 with an unchanged worktree, exit 0 in 311.3 seconds. Production compiled. The log contains 3,626 PASS results, zero failures and one not-applicable symbolic-link test among 3,627 selected tests.; Compared every supplied native state and attack row. The two complete sessions have 48 state rows and eight attack rows apiece. All eight attack records agree. After excluding process-specific identities, eight state rows agree and 40 differ in facts and toggles.; The committed native records show DATA game-only run 20270101T134055Z and OLD LAPTOP TRE run 53066174826 completed both launches. Both show inactive original slots on fresh load for the three transformed actors, subsequent WeaponEmptyHand 1d3 attacks, and a StandardLongsword 1d8 attack by the unchanged actor.; Inspected the retained OLD LAPTOP failures 53064368295 and 53086969362. The former timed out awaiting the control attack and the latter had no second-launch result. All four detailed sessions record successful restoration, equal registry hashes and unchanged owner saves and installation.; Verified that the recorded DATA harness tree at a2078b545 matches HEAD. The TRE run's e7d1a7953 harness and production trees differ from HEAD.
- **Source inspection only:** The launcher stages an admitted product in the disposable copy, removes it for the new mode, checks loader identity after each process and retains the existing transaction finalizer.; The probe uses native timed expiry, an explicitly boosted RuleDispelMagic call and direct Buff.Remove. The attack observer collects RuleAttackWithWeapon events from issued UnitAttack commands.; No production gameplay, blueprint, version, release or global equipment-repair changes appear in M..H.
- **Required gaps:** A current paired native comparison after the fixture and master changes.; End-of-form observations and actual attacks for the no-save control.; Actual slot-item identity, command availability and attributable modifier observations sufficient to separate any additional TRE loss.; Focused negative verification of the new product-omission route and complete handoff provenance.
- **Limitations:** Read-only review. I did not build, launch Kingmaker, access either lab, inspect private saves or use the network.; The controller withheld the foreground transcript. The native assessment uses the committed structured observations and recorded hashes. The original per-launch logs, harness binaries, transaction journals and three earlier DATA failure records were unavailable.; The native runs used different machines and loader versions. The old laptop's incomplete game-only run provides useful corroboration for the older TRE run but cannot establish behavior on the updated product.; The focused gate does not compile or execute the standalone loader harness or prove native behavior. Full release qualification was outside this checkpoint.

#### Summary

- **Delivered behavior:** The candidate adds a game-only comparison option, two disposable sessions and a native longsword probe. The observations support a shared inactive-slot failure after fresh loading, with recovery of the effective weapon after a set switch. No gameplay repair was introduced.
- **Scope reviewed:** Reviewed all eight changed files and all supplied native observations. Adjacent paths included the old six-character saved-form and polymorph probes, off-hand selection and weapon-bonus handling, equipment resolution, attack admission, harness construction and dispatch, probe cleanup, loader identity, admission and staging, profile isolation, save creation and fresh-load selection, transaction restoration and the updated master changes.
- **Pending later-phase work:** none
- **Unresolved questions:** Which fact and toggle account for the 40 differing state rows, and do any weapon-dependent commands or bonuses suffer an additional TRE-specific loss?; Does the updated product reproduce the same observations with the final fixture?; What do the retained records establish about the three earlier DATA failures and their restoration?
- **Remaining owner review:** Decide whether to authorize any broader equipment repair after the attribution evidence is complete. Merge and release remain owner decisions.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2d1b7-b0c0-7070-8e96-d1ca1eedb907`, duration 588.9s, response sha256 `89f99f6de27ec1010e2b998d6ea51d12e49fb0f9fabcc4476d788c582546533f`, request `kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a-r01-697554`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "0fc893e415da320c74f4628aa6f1da3e38f0f433",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The clean run establishes that the game can leave the longsword inactive after loading a saved form. The evidence does not establish the complete comparison required for S02-A. The only completed TRE run predates the final fixture and updated product, the no-save attack was omitted, and 40 state comparisons contradict the handoff's equality claim.\n\nContinuation for Claude\n\nPreserve the demonstrated shared failure and the existing failure records. Complete the observations of item identity, weapon-dependent modifiers and command availability, capture the form-ending transitions and confirm the no-save result with an actual attack. Validate the product-omission guard, then run the affected paired sessions with the corrected observer and current product through the authorized guarded routes. Reconcile the recorded differences and update the handoff with the actual scope and evidence. Keep unresolved additional TRE effects open. Stay within S02-A, use uncrafted stock and isolated saves, and make no global equipment repair, release or changes to excluded work.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the snapshot HEAD, merge ancestry, eight-file change set, mission SHA-256 and controller gate log SHA-256. The feature diff's complete evidence JSON matches the snapshot.",
      "The controller receipt confirms the focused gate at 0fc893e415da320c74f4628aa6f1da3e38f0f433 with an unchanged worktree, exit 0 in 311.3 seconds. Production compiled. The log contains 3,626 PASS results, zero failures and one not-applicable symbolic-link test among 3,627 selected tests.",
      "Compared every supplied native state and attack row. The two complete sessions have 48 state rows and eight attack rows apiece. All eight attack records agree. After excluding process-specific identities, eight state rows agree and 40 differ in facts and toggles.",
      "The committed native records show DATA game-only run 20270101T134055Z and OLD LAPTOP TRE run 53066174826 completed both launches. Both show inactive original slots on fresh load for the three transformed actors, subsequent WeaponEmptyHand 1d3 attacks, and a StandardLongsword 1d8 attack by the unchanged actor.",
      "Inspected the retained OLD LAPTOP failures 53064368295 and 53086969362. The former timed out awaiting the control attack and the latter had no second-launch result. All four detailed sessions record successful restoration, equal registry hashes and unchanged owner saves and installation.",
      "Verified that the recorded DATA harness tree at a2078b545 matches HEAD. The TRE run's e7d1a7953 harness and production trees differ from HEAD."
    ],
    "inspected": [
      "All 6,034 lines of the supplied feature diff, including the mission, handoff, session definitions, runner changes, new probe and structured evidence.",
      "AGENTS.md, validation policy, review workflow, known-issue history, loader compatibility and relevant runtime persistence documentation, developer report, transcript guide, gate receipt and log, and empty prior-findings ledger.",
      "Prior saved-form and polymorph probes, DeedLifecycleProbe dispatch and attack helpers, DualPistolSelection, ExactEquippedFirearmResolver, EmptyFirearmAttackCommandPatch and the intervening master changes.",
      "Loader harness build, startup, request handling, profile isolation, loader identity, save and fresh-load handling, probe lifecycle, package admission, staging, transaction completion and offline safety checks."
    ],
    "limitations": [
      "Read-only review. I did not build, launch Kingmaker, access either lab, inspect private saves or use the network.",
      "The controller withheld the foreground transcript. The native assessment uses the committed structured observations and recorded hashes. The original per-launch logs, harness binaries, transaction journals and three earlier DATA failure records were unavailable.",
      "The native runs used different machines and loader versions. The old laptop's incomplete game-only run provides useful corroboration for the older TRE run but cannot establish behavior on the updated product.",
      "The focused gate does not compile or execute the standalone loader harness or prove native behavior. Full release qualification was outside this checkpoint."
    ],
    "required_gaps": [
      "A current paired native comparison after the fixture and master changes.",
      "End-of-form observations and actual attacks for the no-save control.",
      "Actual slot-item identity, command availability and attributable modifier observations sufficient to separate any additional TRE loss.",
      "Focused negative verification of the new product-omission route and complete handoff provenance."
    ],
    "source_inspection_only": [
      "The launcher stages an admitted product in the disposable copy, removes it for the new mode, checks loader identity after each process and retains the existing transaction finalizer.",
      "The probe uses native timed expiry, an explicitly boosted RuleDispelMagic call and direct Buff.Remove. The attack observer collects RuleAttackWithWeapon events from issued UnitAttack commands.",
      "No production gameplay, blueprint, version, release or global equipment-repair changes appear in M..H."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "S02-A"
      ],
      "actual": "Observe records counts of abilities, toggles and facts, plus aggregate AdditionalAttackBonus and AdditionalDamage values. It records neither command identities nor availability or toggle state. Both aggregate modifiers are zero throughout. The handoff says all 56 observations agree, but the TRE run has 20 facts and three toggles versus 19 and two without TRE in 40 of 48 state rows, starting at the no-save form end and including the unchanged character.",
      "basis": {
        "consequence": "The comparison cannot distinguish an ordinary extra TRE grant from a lost or disabled command, or identify an additional weapon-dependent bonus loss. The blanket equality and closure statements exceed the evidence.",
        "evidence": "SavedFormProbe.cs:303-305. Compare evidence/known-issues/s02-a-saved-form-weapon.json:291-316 with 1784-1809 and the subsequent state rows. The eight recorded attack results do match. The older WeaponBonusSavedFormProbe records named modifiers and off-hand selection state separately.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review compared every recorded field against the mission's command and modifier requirements.",
        "reference": "mission,exit:1,exit:3",
        "related_to": []
      },
      "blocking_rationale": "Separating any extra TRE loss is an explicit obligation once the clean game reproduces the failure. The current observations cannot support that disposition.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Record the relevant available commands and modifiers at each edge, distinguish their identities and state, and explain any TRE-specific changes separately from the shared empty-hand failure.",
      "id": "R1-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/SavedFormProbe.cs",
        "line": 305
      },
      "priority": "P1",
      "requested_correction": "Capture the relevant command and toggle identities, availability and selection state, and identifiable weapon-dependent modifier contributions or their confirmed absence. Reconcile the extra fact and toggle against the unchanged actor. Use the existing uncrafted TRE controls where needed to distinguish the known bonus and off-hand effects. Correct the handoff's equality and S02-B conclusions to reflect what is established.",
      "requested_evidence": "Paired native rows showing command and modifier changes before, during and after the form, after loading and after the set switch, with a field-level comparison explaining the differing facts and toggles and any remaining unverified TRE effects.",
      "title": "The evidence omits command availability and contradicts the claimed complete agreement",
      "trigger": "Compare the TRE and game-only actors after the first form ends, then follow those same actors through the save, reload and recovery."
    },
    {
      "acceptance_ids": [
        "S02-A"
      ],
      "actual": "The only complete TRE session ran on OLD LAPTOP with 0.0.222 at e7d1a7953. The probe subsequently changed attacker placement, and master 0.0.223 was merged. The completed DATA session at a2078b545 deliberately removed TRE before launch. The handoff explicitly says the TRE session was not repeated.",
      "basis": {
        "consequence": "The clean run proves an upstream failure is possible, but the current TRE build could add a different failure or change the attack outcome without appearing in this comparison.",
        "evidence": "The evidence identifies distinct harness trees at lines 5276-5285. The e7d1a7953..HEAD diff adds Translocate before each attack and changes production equipment resolution and native command admission, including ExactEquippedFirearmResolver and EmptyFirearmAttackCommandPatch.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The supplied run identities and commit history establish the mismatch in the original submission.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires rechecking affected behavior after the base lands and rerunning an affected route after observer or fixture changes.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Use the final affected fixture and current product for the TRE side of the comparison, with the clean counterpart bound to the same observation design.",
      "id": "R1-F2",
      "location": {
        "file": "docs/KNOWN-ISSUE-S02-A-HANDOFF.md",
        "line": 50
      },
      "priority": "P1",
      "requested_correction": "After batching the probe corrections, repeat the affected paired native comparison on the updated source. Keep the older runs identified as historical evidence. Match the relevant inputs and account for any unavoidable machine or loader differences.",
      "requested_evidence": "Fresh paired launch records identifying source, product and harness hashes, fixture, machine and loader, active mods, saved actors, attacks and verified transaction restoration. Documentation-only commits may retain the correctly bound evidence.",
      "title": "The product-present comparison predates the final fixture and updated master",
      "trigger": "Evaluate the current 0.0.223 product with the final attacker positioning after loading and ending a saved transformation."
    },
    {
      "acceptance_ids": [
        "S02-A"
      ],
      "actual": "Setup calls Kept after the no-save form ends and immediately reapplies the form without an attack. EndForms also performs the dispel and direct removal before waiting for the third actor's expiry. The first post-removal observation comes after approximately 6 or 38\u201340 game seconds plus 30 frames. The handoff describes a game dispel without disclosing the injected +100 bonus.",
      "basis": {
        "consequence": "A no-save actor can pass the getter check while its actual attack uses another weapon. A transient loss or recovery immediately after direct removal or dispel can disappear before the common observation. The boosted dispel can be mistaken for a legal player-cast comparison.",
        "evidence": "SavedFormProbe.cs:169-181, 194-200 and 259-274. The handoff's no-save row explicitly says 'Not ordered'. The JSON contains nextAttack only for continue and loaded, and reports the intervening expiry waits.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review traced each requested branch from form removal through its first recorded attack.",
        "reference": "mission,exit:1,exit:3",
        "related_to": []
      },
      "blocking_rationale": "The mission requires the next actual attack to confirm the comparison and observations at each edge. Genuine expiry is useful evidence, but it does not fill the missing no-save attack or earlier removal observations.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Observe each form-ending transition when it occurs and confirm the no-save, save-and-continue and fresh-load outcomes with actual attacks. Label synthetic and forced conditions accurately.",
      "id": "R1-F3",
      "location": {
        "file": "tools/LoaderCompatHarness/SavedFormProbe.cs",
        "line": 175
      },
      "priority": "P2",
      "requested_correction": "Add an actual no-save attack control before another transformation intervenes, using a separate disposable branch if needed to preserve save eligibility. Capture direct removal and dispel outcomes before waiting for expiry, retain the later settled observation, and disclose the boosted synthetic dispel. Preserve the genuine expiry comparison.",
      "requested_evidence": "Native attack events for the no-save actors and control in both profiles, immediate post-removal observations showing which forms ended, recorded expiry timing, and accurate descriptions of the synthetic setup and dispel check.",
      "title": "The no-save control never attacks and the earlier form-ending edges are missed",
      "trigger": "End the initial unsaved form, or follow the removed and dispelled actors while the timed actor still has most of its duration remaining."
    },
    {
      "acceptance_ids": [
        "S02-A"
      ],
      "actual": "swordInstance hashes the cached swords[pair.Key] captured by Remember at the start of a stage. Slot records only the current blueprint name and flags. Remember adopts the slot's current contents again after saving or loading. An identical replacement can therefore leave the reported cached instance unchanged within a stage or be silently adopted at the next one.",
      "basis": {
        "consequence": "The records show the expected blueprint and net inventory count, but cannot demonstrate which instance occupies the physical slot at every edge or support the unrestricted assertion that nothing was lost or doubled.",
        "evidence": "SavedFormProbe.cs:191, 277-282 and 289-312. For example the DATA expiry actor's reported hash changes from f5817000 to dccb0000 across processes. The repository documents the lack of persistent ItemEntity.UniqueId in docs/WIN10-AUTONOMOUS-RUNTIME-TESTING.md:687-689.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review traced the source of the recorded item-instance field and the handoff's identity claim.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Item-instance evidence is explicitly required to distinguish an inactive hand from a missing, exchanged or recreated item.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Observe the actual occupants of both physical slots on each edge and compare them with the tracked weapon within each process. Bound cross-process claims to a valid saved identity witness.",
      "id": "R1-F4",
      "location": {
        "file": "tools/LoaderCompatHarness/SavedFormProbe.cs",
        "line": 301
      },
      "priority": "P2",
      "requested_correction": "Record the live slot occupants and their reference relationships to the tracked sword and attack weapon. Preserve a suitable saved owner, set, slot and item-property receipt, or use a disclosed fixture-only discriminator if exact cross-save copy identity is claimed. Label process-local hashes and narrow the handoff's claim to the available proof.",
      "requested_evidence": "Rows demonstrating the live physical item and reference comparisons during the form, at removal, after saving and after recovery, plus a cross-process comparison that states its identity limits without assuming a persistent engine item GUID.",
      "title": "The item-instance field describes a cached sword instead of the live slot occupant",
      "trigger": "Observe a physical slot while the effective hand is polymorphed or empty, particularly across a save or fresh load of four identical longswords."
    },
    {
      "acceptance_ids": [
        "S02-A"
      ],
      "actual": "The shared runner enables product removal for any ordinary harness-only session with a truthy withoutProduct value. It rejects product scenario blocks but does not establish that the incoming fixture was created without TRE. A nonempty JSON string such as \"false\" also enables removal. Existing harness-only recipes accept saves containing TRE state. No focused negative checks of this new mode are supplied.",
      "basis": {
        "consequence": "A misconfigured comparison can load a mod-dependent fixture without its required product before any post-launch identity check runs. Isolation protects the owner's original files, but it does not make that comparison authorized or valid.",
        "evidence": "Invoke-LoaderCompatSession.ps1:253-270 accepts arbitrary fixtureSaves and only checks for a product property. HarnessRunner.cs:124-158 loads the supplied save before executing harness steps. Existing turn-undead-provider-round-twenty-two-writer.json illustrates a harness-only mod-dependent fixture. The supplied positive runs do not exercise refusal of such inputs.",
        "kind": "protected_guarantee",
        "origin": "first_review",
        "origin_rationale": "The new shared product-omission branch was examined against existing save-backed callers and the required safety-check policy.",
        "reference": "instruction:AGENTS.md,instruction:docs/VALIDATION-POLICY.md",
        "related_to": []
      },
      "blocking_rationale": "The mission forbids stripping a mod from an existing save. The new omission mode needs a fail-closed boundary for its authorized clean fixtures and focused negative verification.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Product omission must be an explicit boolean opt-in for an authorized product-independent fixture or save-free route. Ambiguous inputs and product-dependent saves must be refused before loading.",
      "id": "R1-F5",
      "location": {
        "file": "scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1",
        "line": 253
      },
      "priority": "P2",
      "requested_correction": "Constrain the omission route to inputs established as safe without the product, including its own newly written saves. Reject ambiguous flag values and incompatible recipes before launch. Preserve normal product-required behavior and the existing transaction protections.",
      "requested_evidence": "Focused offline positive and negative checks covering the authorized clean recipe, an omitted or false flag, a malformed flag, a product-dependent fixture or product scenario, and rejection of unexpected product identity. Retain the guarded clean-session observations.",
      "title": "The shared product-omission option admits existing mod-dependent fixtures",
      "trigger": "Select withoutProduct on a harness-only recipe whose input save requires TRE, or supply a string-valued false flag when generating a session."
    },
    {
      "acceptance_ids": [
        "S02-A"
      ],
      "actual": "The handoff gives one combined PR list for intake and handoff despite the intervening #329 merge, and omits #329 from its ownership accounting. It also mentions three earlier failed DATA sessions, including two contaminated comparisons, without their run identities, commands, durations or corresponding restoration evidence. The evidence file contains only the other four sessions.",
      "basis": {
        "consequence": "The reviewer cannot reconcile the required intake ownership check or verify the blanket restoration claim for the three omitted failures, including the failures that motivated the new guard.",
        "evidence": "docs/KNOWN-ISSUE-S02-A-HANDOFF.md:11-15 and 46-57. Git history shows intake based on bfa1090a6 and #329 landing at be08c193b before the updated base. The four supplied runs have restoration records, while the foreground transcript is withheld.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The first review reconciled the handoff's ownership and execution claims with the supplied records and repository history.",
        "reference": "mission,exit:2,exit:3",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires the two ownership inventories, retention of failures and verifiable restoration reporting even for failed runs.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Report the intake and handoff ownership snapshots separately, account for the landed excluded work, and identify the material failed sessions and their actual restoration outcomes.",
      "id": "R1-F6",
      "location": {
        "file": "docs/KNOWN-ISSUE-S02-A-HANDOFF.md",
        "line": 48
      },
      "priority": "P2",
      "requested_correction": "Complete the ownership and run ledger from existing records, including the actual guarded commands or equivalent reproducible arguments, run identities and restoration outcomes. If an older record is unavailable, identify the missing evidence and qualify the corresponding claim. Keep private logs and saves out of the repository.",
      "requested_evidence": "A reconciled intake and handoff record showing #329's transition and relevant overlap, plus sanitized references or structured summaries for the three earlier DATA failures and any unresolved restoration status.",
      "title": "The ownership and failed-run records are incomplete",
      "trigger": "Audit the change from the intake base to 0.0.223 and reconcile the handoff's claim of restoration after every session."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a-r01-697554",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate adds a game-only comparison option, two disposable sessions and a native longsword probe. The observations support a shared inactive-slot failure after fresh loading, with recovery of the effective weapon after a set switch. No gameplay repair was introduced.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Decide whether to authorize any broader equipment repair after the attribution evidence is complete. Merge and release remain owner decisions."
    ],
    "scope_reviewed": "Reviewed all eight changed files and all supplied native observations. Adjacent paths included the old six-character saved-form and polymorph probes, off-hand selection and weapon-bonus handling, equipment resolution, attack admission, harness construction and dispatch, probe cleanup, loader identity, admission and staging, profile isolation, save creation and fresh-load selection, transaction restoration and the updated master changes.",
    "unresolved_questions": [
      "Which fact and toggle account for the 40 differing state rows, and do any weapon-dependent commands or bonuses suffer an additional TRE-specific loss?",
      "Does the updated product reproduce the same observations with the final fixture?",
      "What do the retained records establish about the three earlier DATA failures and their restoration?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
