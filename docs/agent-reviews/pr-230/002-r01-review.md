<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261127192607-f909 key=r01-review part=1/1 sha256=9e7dc689270d10611deae9ca054f3b2518463653cb03cc9b516b49d13e4e3b68 -->
### Codex GPT-6.2 Astra — review — round 1 — candidate `727339c626`

**Decision:** `changes_required` — The focused gate passed, and the reported native run used a commit whose only subsequent change was documentation. The review inputs establish neither the native save, flight and resource debit nor the transaction’s restoration. The implementation also excludes an eligible undead caster and can leave saved Turn Undead identities unregistered.

## Continuation for Claude

Recover the existing machine-generated first-turn, identity and restoration records. Supply a reviewable extract of the installed engine and channel contracts, including the selected CotW profile’s source coverage. Correct the targeting, registration lifecycle, module configuration, compatibility failure handling and probe cleanup described in the findings. Exercise the production paths affected by those corrections and narrow the acceptance index to what was measured.

Preserve the allocated GUIDs, supplied artwork, native channel consumers and protected saves. Use the required focused gate on the corrected commit. If product or probe inputs change, run the affected first-turn fixture through the existing guard and retain its restoration receipt. Documentation-only corrections can use the original immutable records. Full source-by-source gameplay, persistence, turn-based combat and native UI qualification belong to the final checkpoint.

#### Findings

**R1-F1** · P1 · evidence_gap · blocks readiness — The first native turn and its restoration lack execution evidence
- Location: `docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md:130`; acceptance: TU-08, TU-17, TU-36
- Trigger: Verify the reported first-turn PASS and restored_confirmed disposition.
- Expected: The recorded cast can be traced from the admitted package and loaded DLL through a target’s Will save, Frightened state and movement to a completed transaction.
- Actual: The only controller-supplied execution artifacts are the focused gate log and receipt. The implementation record gives a run ID, hashes, a reported 6-to-5 debit and movement distances, but points to a machine-local directory. The review inputs contain neither the native observations nor the restoration outcome.
- Why it blocks / does not: One demonstrated native victim, the correct expenditure and completed restoration are explicit intermediate exit conditions.
- Requested correction: Provide a sanitized machine-generated extract from the retained session and harness results. Include restoration outcomes for the earlier admitted attempts as well. Keep private raw logs and saves in the lab.
- Requested evidence: For 20261128T100756Z-umm-0.31.1-turn-undead-first, include producer commit, package and loaded DLL hashes, fixture and observer identities, cast result, before/after pool, target-specific save and movement records, probe cleanup, transaction/lease completion, settings restoration and owner install/save integrity. Preserve source-record hashes.

**R1-F2** · P1 · evidence_gap · blocks readiness — The installed channel contracts are not traceable to the inspected values
- Location: `docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md:36`; acceptance: TU-02, TU-03, TU-22, TU-23, TU-27, TU-32
- Trigger: Use the source table to bind Turn Undead to the four native sources and the selected CotW profile.
- Expected: The source and compatibility tables distinguish observed 2.1.7b and installed CotW contracts from historical leads and unresolved questions.
- Actual: The record identifies the engine and CotW DLLs, but its source table cites historical leads, hard-coded catalog tests and pending observations. ValidateNativeSource checks the base resource and cost, standard action, and presence of burst and alignment components. ValidateNativeFlight checks the icon. These checks do not establish the grant graph, burst filters, source DC overrides, immunity exception or modifier-list matching. The table also omits the disposition of CotW-only positive-channel providers in the selected profile.
- Why it blocks / does not: Verified contracts and an explicit supported-source boundary are due at this checkpoint. An assembly hash identifies the file but does not establish the values read from it.
- Requested correction: Attach a compact, reproducible inspection extract and tie the relevant table rows to it. Identify the selected profile’s additional positive-channel grants and their supported or unsupported status. Extra provider implementation is unnecessary merely to document that boundary.
- Requested evidence: Hash-bound method or field observations for the DC and save-reason routes, plus selected blueprint values for the donor, four source grants, resources and costs, radius and target filters, immunity/resistance lists and wrapper membership. Distinguish reference inspection from in-game execution.

**R1-F3** · P2 · defect · blocks readiness — The burst exempts an undead caster from the initial save
- Location: `src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs:260`; acceptance: TU-14, TU-16, TU-17
- Trigger: A character with UndeadType and a qualifying positive channel uses Turn Undead.
- Expected: An undead caster inside the burst follows the same initial-save rule as other undead, subject to a specifically supported selection rule.
- Actual: Every action adds ContextConditionIsCaster with Not = true. An undead channeler therefore receives no initial save. The record says the native burst includes its caster and describes Frightened as flight from remembered enemies, so the stated justification does not require excluding the caster from the save.
- Why it blocks / does not: This changes the target rule on the implemented first-turn path. The mission specifies all eligible undead and supplies no unconditional caster exemption.
- Requested correction: Remove the unconditional caster exclusion and preserve the verified 30-foot, all-undead delivery semantics. Apply only selection exceptions supported by the actual source contract.
- Requested evidence: A focused check of the resulting target path showing that a true undead caster qualifies and a living caster does not. Identify the effective radius and faction filter on the constructed ability.

**R1-F4** · P1 · defect · blocks readiness — Saved identities depend on startup timing and publication success
- Location: `src/KingmakerGunslinger/TurnUndead/TurnUndeadModule.cs:81`; acceptance: TU-25, TU-29, TU-30, TU-34
- Trigger: Core initialization completes after the frame cutoff, or feat publication fails after registration succeeds.
- Expected: Validated save-referenced definitions register when the library becomes ready. Offering the feat and extending foreign lists have their own failure boundary.
- Actual: After 601 updates with core bootstrap still pending, Finish permanently detaches the module. Later successful bootstrap cannot register any of the ten identities. There is a second route to the same outcome: after the private definitions validate, a shared publication failure, such as a rejected BasicFeatSelection array, reaches registry.RollbackAll at line 167.
- Why it blocks / does not: A valid learned feat, active effect or pinned action can become unresolvable because startup was slow or a selection surface could not accept a new entry.
- Requested correction: Use the actual library-ready or terminal-failure state for registration. Separate successful private registration from later publication so a failed offer can roll back its changes while preserving valid saved identities.
- Requested evidence: A focused lifecycle check covering readiness after more than 600 updates and a publication failure after valid registration. Verify singular resolvable identities and restoration of the affected foreign surface.

**R1-F5** · P2 · defect · blocks readiness — The all-off module profile still offers Turn Undead
- Location: `src/KingmakerGunslinger/FeatureModules/FeatureModuleSettingsState.cs:46`; acceptance: TU-11, TU-30, TU-34
- Trigger: Generate an all-off profile through the repository’s module catalog and load its settings.
- Expected: The dedicated feat setting participates in the module configuration used by the UI, saved settings and explicitly generated profiles. A legacy file can still receive the documented default.
- Actual: Turn Undead is stored outside FeatureModuleConfiguration and the guarded module catalog. Invoke-KingmakerCompatibilityProfile.ps1 writes an all-off configuration containing the thirteen catalogued keys. ReadDefaultOn then treats the omitted turn-undead key as true, and the module publishes the feat in that profile.
- Why it blocks / does not: The established all-off configuration now produces a player-visible feat while its active module inventory reports all modules disabled.
- Requested correction: Carry Turn Undead through the dedicated-module configuration and profile-writing path. Preserve existing keys and distinguish a legacy missing key from an explicitly requested all-off profile.
- Requested evidence: Focused configuration tests for legacy defaults, an explicit Turn Undead OFF round trip and the actual generated all-off settings. A runtime matrix campaign is unnecessary for this correction.

**R1-F6** · P2 · defect · blocks readiness — CotW contract drift can be reported as successful integration
- Location: `src/KingmakerGunslinger/TurnUndead/TurnUndeadCotwPublication.cs:131`; acceptance: TU-22, TU-27, TU-32, TU-34
- Trigger: An active CotW channel engine has a missing member, changed field type or holder without its expected modifier component.
- Expected: An active provider distinguishes an intentionally disabled optional feature, an already-complete list and an incompatible required member or component.
- Actual: AppendDcBonus treats a missing or wrongly typed field exactly like an existing optional field with a null value. A non-null holder with no matching component records +0. AppendResistances similarly accepts a missing collection. Publish then retains the menu mutations and returns Availability = present even when a required modifier seam was lost.
- Why it blocks / does not: The implemented compatibility design can silently omit legitimate bonuses or resistance while presenting a working Turn submenu. This contradicts its documented drift handling.
- Requested correction: Validate the reflected member and component shapes separately from optional values. Route an incompatible required seam through the documented rollback or report a precise degraded state that identifies the missing behavior.
- Requested evidence: Focused adapter cases for a valid optional-null holder, a missing required field or component, and an already-populated list. Show the resulting status, child visibility and preservation of existing entries.

**R1-F7** · P2 · required_gap · blocks readiness — Several acceptance claims exceed what the first-turn observer measures
- Location: `docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md:159`; acceptance: TU-04, TU-13, TU-14, TU-19, TU-24
- Trigger: Use the first-turn result and the historical classification fixture to assign acceptance statuses.
- Expected: The index credits each observed subcase and identifies the limits of the probe and the 2.1.4 classification inventory.
- Actual: The probe calls IgnoreCooldown(null) and never reads standard-action expenditure. It samples near targets and a far control, reads the pool for the last time immediately after casting, and records no before/after allegiance. The index nevertheless credits real-time action spending, the boundary, no recovery debit and unchanged allegiance. The classification fixture also says a 2.1.7b census rechecked its rows while the implementation record says that census is pending.
- Why it blocks / does not: Even a recovered first-turn trace cannot establish fields the observer never recorded. The checkpoint requires later cases to remain clearly pending.
- Requested correction: Narrow the ledger entries to the measurements present and correct the fixture’s provenance. Keep standard-action spending, precise boundary behavior, post-recovery resource accounting, allegiance and the full installed census pending unless separate evidence establishes them.
- Requested evidence: An index tied to specific retained observations, with historical fixture data clearly labeled. Updating those statuses suffices at this intermediate checkpoint.

**R1-F8** · P2 · defect · blocks readiness — Abandoning the first-turn probe can falsely report restored isolation
- Location: `tools/LoaderCompatHarness/TurnUndeadProbes.cs:94`; acceptance: TU-36
- Trigger: The harness terminates the step while FirstTurn or Settle is suspended at a yield.
- Expected: Every termination path restores the state the probe claims to own, or accurately reports that the disposable process must end.
- Actual: The original pause state is restored only in the iterator’s finally block. On timeout or abandonment ProbeSlot calls Release, which never disposes the suspended iterator or restores the pause flag. Cleanup can report isolationRestored while the disposable game remains in the probe’s pause state. Release also reactivates brains after InterruptAll(true) without restoring their interrupted commands.
- Why it blocks / does not: The new observer can issue a successful step-isolation receipt after leaving in-process state changed. The outer installation and save restoration is a separate transaction.
- Requested correction: Make pause restoration part of Release on every exit. Preserve pre-existing command state where restoration is claimed, or explicitly contain that irreversible fixture setup to a disposable launch and report its cleanup scope accurately.
- Requested evidence: A focused interruption check while the probe is suspended with the pause flag changed, showing the prior value restored and an accurate cleanup verdict.

**R1-F9** · P2 · required_gap · blocks readiness — The focused eligibility and DC tests bypass the production paths
- Location: `tests/KingmakerGunslinger.DomainTests/TurnUndeadPolicyTests.cs:76`; acceptance: TU-03, TU-06, TU-21
- Trigger: Change the actual feat prerequisite or the statistic assigned to its native DC calculator.
- Expected: Focused eligibility and DC checks exercise decisions consumed by the registered feat and executable ability.
- Actual: turn-undead.eligibility calls TurnUndeadSourceCatalog.Owned and turn-undead.save-dc calls TurnUndeadRules.SaveDc. Their only callers are tests. Gameplay constructs prerequisite and grant components and delegates the DC to ContextCalculateAbilityParamsBasedOnClass. Incorrect wiring in either production path leaves both tests green.
- Why it blocks / does not: The focused validation is nonzero, but these two advertised checks test parallel implementations of central checkpoint decisions.
- Requested correction: Replace the test-only stand-ins with checks of the production binding or constructed components. Retain native DC calculation and use the actual save trace for the resolved numerical result.
- Requested evidence: Show that the focused checks would detect the wrong qualifying fact or calculator class/statistic on the constructed path. Keep ordinary level-up and alternate-source gameplay coverage for the final checkpoint.

**R1-F10** · P3 · optional_polish · non-blocking — The new icon consumers link to the former record location
- Location: `assets-source/original-icons/icon-catalog.json:12961`; acceptance: TU-35
- Trigger: Follow technicalEvidence from a Turn Undead icon consumer.
- Expected: The catalog’s technical-evidence links resolve to the current implementation record.
- Actual: All nine new catalog consumers and the source-catalog comment still point to planning/turn-undead/IMPLEMENTATION-RECORD.md. The record moved to docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md.
- Why it blocks / does not: The actual record, masters, exports and consumer mappings are available and independently identifiable.
- Requested correction: Update the nine evidence references and the source-catalog comment to the current path.
- Requested evidence: A read-only path check for the updated references.

#### Evidence assessment

- **Inspected:** The enrolled mission and appendices, repository review and validation policies, feature diff, commit history, developer report, transcript notice, gate evidence and empty prior-findings ledger.; The source catalog, blueprint construction, classification inventory, flight state, settings, publication and CotW adapter, including their bootstrap, profile-writer and rollback callers.; The disposable session definition, first-turn probe, probe termination path, session reporting and restoration fields, icon catalog, bindings and package changes.
- **Executed verification:** The controller receipt and matching log confirm production compilation and 8 of 8 selected turn-undead tests passed at 727339c6264a5a90506c5a1357061408f95e7fbf in 2.8 seconds. Compilation verified UMM 0.31.1.0 and Harmony12 1.2.0.1 references.; Git comparison confirmed that only docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md changed between the reported native candidate 4b5f14e11297986cdef24814f9d9f81974d82763 and the review commit.; Read-only comparison confirmed that all 7,935 existing manifest entries retain their symbol, GUID, type and status in order. The candidate appends ten entries and contains no duplicate GUIDs.; All 17 mission-packet checksums matched. Both production masters match the supplied originals. Both runtime PNGs match the production exports. Their headers confirm 64×64 RGBA for the feat and 128×128 RGBA for the action.
- **Source inspection only:** The cleric action uses the existing channel resource, a class-based parameter calculator, a native Will save and an owned Frightened buff. The probe issues UnitUseAbility and records distances and save reasons.; The classification policy uses stable unit, type and fact identities. The fixture contains 139 historical records, including the ordinary skeleton, ordinary zombie and intelligent zombie-lord counterexamples.; The menu design allocates a separate direct action and child per source. The art catalog assigns the emblem to one feat and the painting to eight abilities.
- **Required gaps:** Candidate-bound native event, movement, resource and restoration records for the admitted fixture.; Reviewable installed-reference and blueprint observations supporting the source, immunity, resistance and menu design.; Corrections for all-undead targeting, durable registration, module configuration, CotW drift detection and interrupted-probe cleanup, with focused evidence.; Acceptance labels that distinguish measured behavior from historical data, unobserved behavior and tests of unused helpers.
- **Limitations:** The foreground transcript was withheld. The supplied machine evidence covers the focused gate. The first-turn harness result, session summary, lease completion and targeted installed-contract inspection output are absent from the snapshot.; The reviewer used read-only inspection. Native gameplay, packaging commands, installed-mod behavior and visual presentation have no independent execution result from this review.; The developer records two earlier development builds lasting 4 h 04 min and 3 h 28 min. Those timings and the reported subsequent packaging pass are developer-recorded history.

#### Summary

- **Delivered behavior:** The candidate defines a general feat, four source-specific direct actions, four menu children and an owned flight effect. It binds the supplied artwork to the intended consumers and implements identity-based intelligent recovery. The developer reports a cleric cast at DC 15, one channel use spent and actual undead movement. That native result awaits the underlying execution record.
- **Scope reviewed:** Draft PR #230 at the native-contract-and-first-turn intermediate checkpoint, against the enrolled Turn Undead mission and its acceptance matrix.
- **Pending later-phase work:** Normal level-up acquisition, negative and permission-only controls, alternate native sources, multiple pools, depletion and empty-area attempts.; Turn-based action spending, precise range and ally/affinity cases, resistance and DC modifiers, independent protections, overlap, expiration and mid-effect save/load.; Installed classification coverage, native CotW menu execution, hotbar persistence, module toggle/respec, wizard preservation and both real icon presentations.; Final candidate evidence, independent final review and controller handoff for owner review.
- **Unresolved questions:** Which retained native and restoration records substantiate the reported first turn and the earlier admitted attempts?; Which additional positive-channel providers are present in the selected CotW profile, and what does the inspected source graph establish about their coverage?; The earlier 26-second expiry coincided with damage to the skeleton. The current record leaves the cause of early removal unresolved for ordinary combat.
- **Remaining owner review:** Subjective acceptance of the feat and action artwork in the actual game UI.; Any genuine classification ambiguity left after checking the identified spellcasting or named undead and the summoned skeleton against their source records.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.170.0`, thread `01a221a4-adf1-7b81-b83a-dbf5b0a1422d`, duration 893.4s, response sha256 `4e64ba968c1da1858fdb62b9eb88d15e4ac76ca0532aaf4becd9c8ad9d4a10b8`, request `kmg-codex-turn-undead-20261127192607-f909-r01-fd200e`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "727339c6264a5a90506c5a1357061408f95e7fbf",
  "checkpoint_id": "native-contract-and-first-turn",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The focused gate passed, and the reported native run used a commit whose only subsequent change was documentation. The review inputs establish neither the native save, flight and resource debit nor the transaction\u2019s restoration. The implementation also excludes an eligible undead caster and can leave saved Turn Undead identities unregistered.\n\n## Continuation for Claude\n\nRecover the existing machine-generated first-turn, identity and restoration records. Supply a reviewable extract of the installed engine and channel contracts, including the selected CotW profile\u2019s source coverage. Correct the targeting, registration lifecycle, module configuration, compatibility failure handling and probe cleanup described in the findings. Exercise the production paths affected by those corrections and narrow the acceptance index to what was measured.\n\nPreserve the allocated GUIDs, supplied artwork, native channel consumers and protected saves. Use the required focused gate on the corrected commit. If product or probe inputs change, run the affected first-turn fixture through the existing guard and retain its restoration receipt. Documentation-only corrections can use the original immutable records. Full source-by-source gameplay, persistence, turn-based combat and native UI qualification belong to the final checkpoint.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt and matching log confirm production compilation and 8 of 8 selected turn-undead tests passed at 727339c6264a5a90506c5a1357061408f95e7fbf in 2.8 seconds. Compilation verified UMM 0.31.1.0 and Harmony12 1.2.0.1 references.",
      "Git comparison confirmed that only docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md changed between the reported native candidate 4b5f14e11297986cdef24814f9d9f81974d82763 and the review commit.",
      "Read-only comparison confirmed that all 7,935 existing manifest entries retain their symbol, GUID, type and status in order. The candidate appends ten entries and contains no duplicate GUIDs.",
      "All 17 mission-packet checksums matched. Both production masters match the supplied originals. Both runtime PNGs match the production exports. Their headers confirm 64\u00d764 RGBA for the feat and 128\u00d7128 RGBA for the action."
    ],
    "inspected": [
      "The enrolled mission and appendices, repository review and validation policies, feature diff, commit history, developer report, transcript notice, gate evidence and empty prior-findings ledger.",
      "The source catalog, blueprint construction, classification inventory, flight state, settings, publication and CotW adapter, including their bootstrap, profile-writer and rollback callers.",
      "The disposable session definition, first-turn probe, probe termination path, session reporting and restoration fields, icon catalog, bindings and package changes."
    ],
    "limitations": [
      "The foreground transcript was withheld. The supplied machine evidence covers the focused gate. The first-turn harness result, session summary, lease completion and targeted installed-contract inspection output are absent from the snapshot.",
      "The reviewer used read-only inspection. Native gameplay, packaging commands, installed-mod behavior and visual presentation have no independent execution result from this review.",
      "The developer records two earlier development builds lasting 4 h 04 min and 3 h 28 min. Those timings and the reported subsequent packaging pass are developer-recorded history."
    ],
    "required_gaps": [
      "Candidate-bound native event, movement, resource and restoration records for the admitted fixture.",
      "Reviewable installed-reference and blueprint observations supporting the source, immunity, resistance and menu design.",
      "Corrections for all-undead targeting, durable registration, module configuration, CotW drift detection and interrupted-probe cleanup, with focused evidence.",
      "Acceptance labels that distinguish measured behavior from historical data, unobserved behavior and tests of unused helpers."
    ],
    "source_inspection_only": [
      "The cleric action uses the existing channel resource, a class-based parameter calculator, a native Will save and an owned Frightened buff. The probe issues UnitUseAbility and records distances and save reasons.",
      "The classification policy uses stable unit, type and fact identities. The fixture contains 139 historical records, including the ordinary skeleton, ordinary zombie and intelligent zombie-lord counterexamples.",
      "The menu design allocates a separate direct action and child per source. The art catalog assigns the emblem to one feat and the painting to eight abilities."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-08",
        "TU-17",
        "TU-36"
      ],
      "actual": "The only controller-supplied execution artifacts are the focused gate log and receipt. The implementation record gives a run ID, hashes, a reported 6-to-5 debit and movement distances, but points to a machine-local directory. The review inputs contain neither the native observations nor the restoration outcome.",
      "blocking_rationale": "One demonstrated native victim, the correct expenditure and completed restoration are explicit intermediate exit conditions.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The recorded cast can be traced from the admitted package and loaded DLL through a target\u2019s Will save, Frightened state and movement to a completed transaction.",
      "id": "R1-F1",
      "location": {
        "file": "docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md",
        "line": 130
      },
      "priority": "P1",
      "requested_correction": "Provide a sanitized machine-generated extract from the retained session and harness results. Include restoration outcomes for the earlier admitted attempts as well. Keep private raw logs and saves in the lab.",
      "requested_evidence": "For 20261128T100756Z-umm-0.31.1-turn-undead-first, include producer commit, package and loaded DLL hashes, fixture and observer identities, cast result, before/after pool, target-specific save and movement records, probe cleanup, transaction/lease completion, settings restoration and owner install/save integrity. Preserve source-record hashes.",
      "title": "The first native turn and its restoration lack execution evidence",
      "trigger": "Verify the reported first-turn PASS and restored_confirmed disposition."
    },
    {
      "acceptance_ids": [
        "TU-02",
        "TU-03",
        "TU-22",
        "TU-23",
        "TU-27",
        "TU-32"
      ],
      "actual": "The record identifies the engine and CotW DLLs, but its source table cites historical leads, hard-coded catalog tests and pending observations. ValidateNativeSource checks the base resource and cost, standard action, and presence of burst and alignment components. ValidateNativeFlight checks the icon. These checks do not establish the grant graph, burst filters, source DC overrides, immunity exception or modifier-list matching. The table also omits the disposition of CotW-only positive-channel providers in the selected profile.",
      "blocking_rationale": "Verified contracts and an explicit supported-source boundary are due at this checkpoint. An assembly hash identifies the file but does not establish the values read from it.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The source and compatibility tables distinguish observed 2.1.7b and installed CotW contracts from historical leads and unresolved questions.",
      "id": "R1-F2",
      "location": {
        "file": "docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md",
        "line": 36
      },
      "priority": "P1",
      "requested_correction": "Attach a compact, reproducible inspection extract and tie the relevant table rows to it. Identify the selected profile\u2019s additional positive-channel grants and their supported or unsupported status. Extra provider implementation is unnecessary merely to document that boundary.",
      "requested_evidence": "Hash-bound method or field observations for the DC and save-reason routes, plus selected blueprint values for the donor, four source grants, resources and costs, radius and target filters, immunity/resistance lists and wrapper membership. Distinguish reference inspection from in-game execution.",
      "title": "The installed channel contracts are not traceable to the inspected values",
      "trigger": "Use the source table to bind Turn Undead to the four native sources and the selected CotW profile."
    },
    {
      "acceptance_ids": [
        "TU-14",
        "TU-16",
        "TU-17"
      ],
      "actual": "Every action adds ContextConditionIsCaster with Not = true. An undead channeler therefore receives no initial save. The record says the native burst includes its caster and describes Frightened as flight from remembered enemies, so the stated justification does not require excluding the caster from the save.",
      "blocking_rationale": "This changes the target rule on the implemented first-turn path. The mission specifies all eligible undead and supplies no unconditional caster exemption.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An undead caster inside the burst follows the same initial-save rule as other undead, subject to a specifically supported selection rule.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs",
        "line": 260
      },
      "priority": "P2",
      "requested_correction": "Remove the unconditional caster exclusion and preserve the verified 30-foot, all-undead delivery semantics. Apply only selection exceptions supported by the actual source contract.",
      "requested_evidence": "A focused check of the resulting target path showing that a true undead caster qualifies and a living caster does not. Identify the effective radius and faction filter on the constructed ability.",
      "title": "The burst exempts an undead caster from the initial save",
      "trigger": "A character with UndeadType and a qualifying positive channel uses Turn Undead."
    },
    {
      "acceptance_ids": [
        "TU-25",
        "TU-29",
        "TU-30",
        "TU-34"
      ],
      "actual": "After 601 updates with core bootstrap still pending, Finish permanently detaches the module. Later successful bootstrap cannot register any of the ten identities. There is a second route to the same outcome: after the private definitions validate, a shared publication failure, such as a rejected BasicFeatSelection array, reaches registry.RollbackAll at line 167.",
      "blocking_rationale": "A valid learned feat, active effect or pinned action can become unresolvable because startup was slow or a selection surface could not accept a new entry.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Validated save-referenced definitions register when the library becomes ready. Offering the feat and extending foreign lists have their own failure boundary.",
      "id": "R1-F4",
      "location": {
        "file": "src/KingmakerGunslinger/TurnUndead/TurnUndeadModule.cs",
        "line": 81
      },
      "priority": "P1",
      "requested_correction": "Use the actual library-ready or terminal-failure state for registration. Separate successful private registration from later publication so a failed offer can roll back its changes while preserving valid saved identities.",
      "requested_evidence": "A focused lifecycle check covering readiness after more than 600 updates and a publication failure after valid registration. Verify singular resolvable identities and restoration of the affected foreign surface.",
      "title": "Saved identities depend on startup timing and publication success",
      "trigger": "Core initialization completes after the frame cutoff, or feat publication fails after registration succeeds."
    },
    {
      "acceptance_ids": [
        "TU-11",
        "TU-30",
        "TU-34"
      ],
      "actual": "Turn Undead is stored outside FeatureModuleConfiguration and the guarded module catalog. Invoke-KingmakerCompatibilityProfile.ps1 writes an all-off configuration containing the thirteen catalogued keys. ReadDefaultOn then treats the omitted turn-undead key as true, and the module publishes the feat in that profile.",
      "blocking_rationale": "The established all-off configuration now produces a player-visible feat while its active module inventory reports all modules disabled.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The dedicated feat setting participates in the module configuration used by the UI, saved settings and explicitly generated profiles. A legacy file can still receive the documented default.",
      "id": "R1-F5",
      "location": {
        "file": "src/KingmakerGunslinger/FeatureModules/FeatureModuleSettingsState.cs",
        "line": 46
      },
      "priority": "P2",
      "requested_correction": "Carry Turn Undead through the dedicated-module configuration and profile-writing path. Preserve existing keys and distinguish a legacy missing key from an explicitly requested all-off profile.",
      "requested_evidence": "Focused configuration tests for legacy defaults, an explicit Turn Undead OFF round trip and the actual generated all-off settings. A runtime matrix campaign is unnecessary for this correction.",
      "title": "The all-off module profile still offers Turn Undead",
      "trigger": "Generate an all-off profile through the repository\u2019s module catalog and load its settings."
    },
    {
      "acceptance_ids": [
        "TU-22",
        "TU-27",
        "TU-32",
        "TU-34"
      ],
      "actual": "AppendDcBonus treats a missing or wrongly typed field exactly like an existing optional field with a null value. A non-null holder with no matching component records +0. AppendResistances similarly accepts a missing collection. Publish then retains the menu mutations and returns Availability = present even when a required modifier seam was lost.",
      "blocking_rationale": "The implemented compatibility design can silently omit legitimate bonuses or resistance while presenting a working Turn submenu. This contradicts its documented drift handling.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An active provider distinguishes an intentionally disabled optional feature, an already-complete list and an incompatible required member or component.",
      "id": "R1-F6",
      "location": {
        "file": "src/KingmakerGunslinger/TurnUndead/TurnUndeadCotwPublication.cs",
        "line": 131
      },
      "priority": "P2",
      "requested_correction": "Validate the reflected member and component shapes separately from optional values. Route an incompatible required seam through the documented rollback or report a precise degraded state that identifies the missing behavior.",
      "requested_evidence": "Focused adapter cases for a valid optional-null holder, a missing required field or component, and an already-populated list. Show the resulting status, child visibility and preservation of existing entries.",
      "title": "CotW contract drift can be reported as successful integration",
      "trigger": "An active CotW channel engine has a missing member, changed field type or holder without its expected modifier component."
    },
    {
      "acceptance_ids": [
        "TU-04",
        "TU-13",
        "TU-14",
        "TU-19",
        "TU-24"
      ],
      "actual": "The probe calls IgnoreCooldown(null) and never reads standard-action expenditure. It samples near targets and a far control, reads the pool for the last time immediately after casting, and records no before/after allegiance. The index nevertheless credits real-time action spending, the boundary, no recovery debit and unchanged allegiance. The classification fixture also says a 2.1.7b census rechecked its rows while the implementation record says that census is pending.",
      "blocking_rationale": "Even a recovered first-turn trace cannot establish fields the observer never recorded. The checkpoint requires later cases to remain clearly pending.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The index credits each observed subcase and identifies the limits of the probe and the 2.1.4 classification inventory.",
      "id": "R1-F7",
      "location": {
        "file": "docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md",
        "line": 159
      },
      "priority": "P2",
      "requested_correction": "Narrow the ledger entries to the measurements present and correct the fixture\u2019s provenance. Keep standard-action spending, precise boundary behavior, post-recovery resource accounting, allegiance and the full installed census pending unless separate evidence establishes them.",
      "requested_evidence": "An index tied to specific retained observations, with historical fixture data clearly labeled. Updating those statuses suffices at this intermediate checkpoint.",
      "title": "Several acceptance claims exceed what the first-turn observer measures",
      "trigger": "Use the first-turn result and the historical classification fixture to assign acceptance statuses."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "The original pause state is restored only in the iterator\u2019s finally block. On timeout or abandonment ProbeSlot calls Release, which never disposes the suspended iterator or restores the pause flag. Cleanup can report isolationRestored while the disposable game remains in the probe\u2019s pause state. Release also reactivates brains after InterruptAll(true) without restoring their interrupted commands.",
      "blocking_rationale": "The new observer can issue a successful step-isolation receipt after leaving in-process state changed. The outer installation and save restoration is a separate transaction.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Every termination path restores the state the probe claims to own, or accurately reports that the disposable process must end.",
      "id": "R1-F8",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadProbes.cs",
        "line": 94
      },
      "priority": "P2",
      "requested_correction": "Make pause restoration part of Release on every exit. Preserve pre-existing command state where restoration is claimed, or explicitly contain that irreversible fixture setup to a disposable launch and report its cleanup scope accurately.",
      "requested_evidence": "A focused interruption check while the probe is suspended with the pause flag changed, showing the prior value restored and an accurate cleanup verdict.",
      "title": "Abandoning the first-turn probe can falsely report restored isolation",
      "trigger": "The harness terminates the step while FirstTurn or Settle is suspended at a yield."
    },
    {
      "acceptance_ids": [
        "TU-03",
        "TU-06",
        "TU-21"
      ],
      "actual": "turn-undead.eligibility calls TurnUndeadSourceCatalog.Owned and turn-undead.save-dc calls TurnUndeadRules.SaveDc. Their only callers are tests. Gameplay constructs prerequisite and grant components and delegates the DC to ContextCalculateAbilityParamsBasedOnClass. Incorrect wiring in either production path leaves both tests green.",
      "blocking_rationale": "The focused validation is nonzero, but these two advertised checks test parallel implementations of central checkpoint decisions.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Focused eligibility and DC checks exercise decisions consumed by the registered feat and executable ability.",
      "id": "R1-F9",
      "location": {
        "file": "tests/KingmakerGunslinger.DomainTests/TurnUndeadPolicyTests.cs",
        "line": 76
      },
      "priority": "P2",
      "requested_correction": "Replace the test-only stand-ins with checks of the production binding or constructed components. Retain native DC calculation and use the actual save trace for the resolved numerical result.",
      "requested_evidence": "Show that the focused checks would detect the wrong qualifying fact or calculator class/statistic on the constructed path. Keep ordinary level-up and alternate-source gameplay coverage for the final checkpoint.",
      "title": "The focused eligibility and DC tests bypass the production paths",
      "trigger": "Change the actual feat prerequisite or the statistic assigned to its native DC calculator."
    },
    {
      "acceptance_ids": [
        "TU-35"
      ],
      "actual": "All nine new catalog consumers and the source-catalog comment still point to planning/turn-undead/IMPLEMENTATION-RECORD.md. The record moved to docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md.",
      "blocking_rationale": "The actual record, masters, exports and consumer mappings are available and independently identifiable.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The catalog\u2019s technical-evidence links resolve to the current implementation record.",
      "id": "R1-F10",
      "location": {
        "file": "assets-source/original-icons/icon-catalog.json",
        "line": 12961
      },
      "priority": "P3",
      "requested_correction": "Update the nine evidence references and the source-catalog comment to the current path.",
      "requested_evidence": "A read-only path check for the updated references.",
      "title": "The new icon consumers link to the former record location",
      "trigger": "Follow technicalEvidence from a Turn Undead icon consumer."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-turn-undead-20261127192607-f909-r01-fd200e",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate defines a general feat, four source-specific direct actions, four menu children and an owned flight effect. It binds the supplied artwork to the intended consumers and implements identity-based intelligent recovery. The developer reports a cleric cast at DC 15, one channel use spent and actual undead movement. That native result awaits the underlying execution record.",
    "pending_later_phase_work": [
      "Normal level-up acquisition, negative and permission-only controls, alternate native sources, multiple pools, depletion and empty-area attempts.",
      "Turn-based action spending, precise range and ally/affinity cases, resistance and DC modifiers, independent protections, overlap, expiration and mid-effect save/load.",
      "Installed classification coverage, native CotW menu execution, hotbar persistence, module toggle/respec, wizard preservation and both real icon presentations.",
      "Final candidate evidence, independent final review and controller handoff for owner review."
    ],
    "remaining_owner_review": [
      "Subjective acceptance of the feat and action artwork in the actual game UI.",
      "Any genuine classification ambiguity left after checking the identified spellcasting or named undead and the summoned skeleton against their source records."
    ],
    "scope_reviewed": "Draft PR #230 at the native-contract-and-first-turn intermediate checkpoint, against the enrolled Turn Undead mission and its acceptance matrix.",
    "unresolved_questions": [
      "Which retained native and restoration records substantiate the reported first turn and the earlier admitted attempts?",
      "Which additional positive-channel providers are present in the selected CotW profile, and what does the inspected source graph establish about their coverage?",
      "The earlier 26-second expiry coincided with damage to the skeleton. The current record leaves the cause of early removal unresolved for ordinary combat."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
