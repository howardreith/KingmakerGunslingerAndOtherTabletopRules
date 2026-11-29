<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261127192607-f909 key=r02-review part=1/1 sha256=ecaaf019b40ac750d32f15372283a952106e36c064fd23a87183eec3f6d98d95 -->
### Codex GPT-6.2 Astra — review — round 2 — candidate `e054c90f43`

**Decision:** `changes_required` — The first native turn is established. The cleric spent one channel use, the skeleton failed a DC 15 Will save and fled, and all seven admitted transactions recorded restoration. The checkpoint still has gaps in the installed contract evidence, module configuration, and observer failure handling.

## Continuation for Claude

Complete the installed donor, immunity and source-modifier records, and reconcile the extra paladin entry with the CotW coverage table. Carry the independent Turn Undead setting through generated profiles. Exercise CotW rollback after a menu change, make the contract check detect a missing or misplaced child, and make the abandonment check release its nested probe on every exit. Correct the fixture provenance and narrow the tooltip and transformed-variant claims to what was observed.

Keep the successful cast and earlier failures tied to their producing artifacts. Use retained records for documentation corrections, run the focused gate on the corrected head, and obtain guarded observations for changed native probe paths with restoration receipts. Alternate-source gameplay, persistence, both combat modes and native icon presentation remain final-checkpoint work.

#### Findings

**R1-F2** · P1 · evidence_gap · blocks readiness — Original donor and modifier contracts remain partly unverified
- Location: `tools/LoaderCompatHarness/TurnUndeadContractProbes.cs:169`; acceptance: TU-02, TU-03, TU-22, TU-23, TU-27, TU-32
- Trigger: Use the contract extracts to justify the undead immunity exception, source DC overrides or selected CotW coverage.
- Expected: The source table and immunity design identify the relevant values on the installed original blueprints and distinguish qualifying source features from individual channel variants.
- Actual: The extracts establish source grants, costs, burst radii and constructed calculators. For FrightenedUndead they read only donor stacking. The recorded descriptors come from the owned buff. They omit the native turning donor's effect graph, the UndeadImmunities descriptors, the Empyreal grant's ReplaceAbilityDC targets and statistic, and the original resistance entries and bypass. The CotW table also says 16 of 20 entries are unsupported, while the extract labels 15 unsupported and five supported because PaladinChannelEnergyHarmUndeadExtra shares the paladin grant.
- Why it blocks / does not: The checkpoint requires evidence of the original immunity and source-binding contracts. The constructed Turn components establish what the mod built. They cannot establish the original values used to justify that design.
- Requested correction: Complete the compact installed contract extract and cite its actual fields in the table. Separate the four qualifying features from the twenty CotW action entries and state what the extra paladin entry means for the implemented resource binding.
- Requested evidence: Hash-bound original donor condition, save and descriptor fields, undead immunity and resistance entries or exemptions, and Empyreal override targets and statistic. Include the applicable CotW calculator or modifier fields used by the design. Gameplay proof for the other classes can follow at final review.

**R1-F5** · P2 · defect · blocks readiness — Generated profiles still couple Turn Undead to unrelated modules
- Location: `scripts/FeatureModuleCatalog.ps1:123`; acceptance: TU-11, TU-30, TU-34
- Trigger: Generate a profile with another module enabled and Turn Undead disabled, or with only Turn Undead enabled.
- Expected: An explicitly generated profile can select Turn Undead independently while legacy settings without the key retain their documented default.
- Actual: The all-off case is corrected. Both profile writers now derive turn-undead from the OR of thirteen unrelated module values. A Gunslinger-only profile enables Turn Undead, while a Turn-Undead-only profile cannot be expressed. The compatibility runner's thirteen-key guard rejects an explicit additional choice.
- Why it blocks / does not: The guarded profile writer cannot reproduce valid settings that the player can select and save. This leaves the requested dedicated-module integration incomplete.
- Requested correction: Carry the independent value through the module configuration, profile validation and both writers. Preserve existing caller compatibility and the corrected all-off behavior.
- Requested evidence: Focused generator-to-loader cases for all-off, Turn Undead alone, and another module enabled with Turn Undead explicitly off, alongside the existing legacy-file round trip. In-memory profile checks suffice.

**R1-F6** · P2 · evidence_gap · blocks readiness — CotW rollback has no observed failure-path result
- Location: `tests/KingmakerGunslinger.DomainTests/TurnUndeadPolicyTests.cs:114`; acceptance: TU-22, TU-27, TU-32, TU-34
- Trigger: A required CotW modifier component is missing after the adapter has placed a menu child.
- Expected: A focused adapter case demonstrates the degraded status and the resulting child, direct-action visibility and modifier lists after a failure.
- Actual: Production now rejects the reported member and component mismatches. The focused test passes booleans to Classify and tests AppendMissing on an object array. It never takes the adapter through reflection, menu mutation and rollback. Removing the rollback call would leave that test and the successful CotW run green.
- Why it blocks / does not: The requested evidence for preserving existing channel entries and restoring the direct action after provider drift is still missing.
- Requested correction: Exercise the production adapter's failure boundary with a missing required member or component after an earlier menu or list mutation. Retain coverage for a valid optional-null holder and an already-populated list.
- Requested evidence: Show the resulting availability, child parent and membership, direct visibility, and preservation of the original entries and order. A focused adapter fixture is sufficient.

**R1-F7** · P2 · required_gap · blocks readiness — Classification provenance and two acceptance claims exceed the measurements
- Location: `tests/fixtures/turn-undead/native-undead-classification.json:3`; acceptance: TU-04, TU-21, TU-28, TU-33
- Trigger: Read the classification fixture or use the implementation record to determine which UI and CotW cases have been observed.
- Expected: The fixture identifies its historical provenance, and the ledger credits only the blueprint fields, channel entries and native events actually observed.
- Actual: The classification fixture still says a 2.1.7b census rechecked its 139 rows. The record correctly marks that census pending. It also says the tooltip exposes no number, although the probe reads LocalizedSavingThrow and the preview API. TU-33 infers absence of transformed variants from a query that explicitly filters them out.
- Why it blocks / does not: These statements credit checks that the retained observers did not perform. Later acceptance cases must be identifiable as pending.
- Requested correction: Label the inventory as historical 2.1.4 data. Record the localized save text, preview DC 16 and rolled DC 15 separately. Limit the CotW observation to the twenty plain positive-harm entries and leave rendered tooltip and transformed-variant checks pending.
- Requested evidence: A corrected fixture header and evidence index consistent with the existing extracts. These record corrections require no additional gameplay observation.

**R2-F1** · P2 · defect · blocks readiness — Interrupting the abandon check can strand its nested probe
- Location: `tools/LoaderCompatHarness/TurnUndeadContractProbes.cs:351`; acceptance: TU-36
- Trigger: The harness stops or times out the outer abandon step while the nested first-turn probe is suspended.
- Expected: The outer step owns the nested probe until cleanup is complete and propagates any nested cleanup failure into its isolation verdict.
- Actual: Abandon holds the nested first-turn probe only in an iterator local. After nested.Poll silences units, subscribes its trace and spawns a unit, the outer method yields before nested.Release. Terminating the outer step there releases only the outer probe. Even on normal continuation, a nested cleanup failure becomes a test problem without reaching the outer CleanupReport.
- Why it blocks / does not: The new interruption check can itself leave live fixture state behind while ProbeSlot records isolationRestored as true.
- Requested correction: Make the nested probe reachable from outer Release on every exit. Release it before restoring the outer pause state and incorporate its cleanup failures into the outer report.
- Requested evidence: Interrupt the outer abandon step after the nested probe's first yield. Verify pause, brains, subscription and spawned-unit cleanup, and show that a failed nested cleanup prevents a restored-isolation verdict.

**R2-F2** · P2 · defect · blocks readiness — The CotW contract check accepts a missing or misplaced menu child
- Location: `tools/LoaderCompatHarness/TurnUndeadContractProbes.cs:288`; acceptance: TU-27, TU-32, TU-34
- Trigger: A supported CotW source has its harm wrapper, but the Turn child has no parent or belongs to another source's wrapper.
- Expected: For a source whose installed grant supplies a suitable harm wrapper, the check requires the child exactly once under that source's wrapper and the direct action hidden.
- Actual: DescribeCotw only adds a placement problem when child.Parent is non-null. A missing child passes. A child placed once in another source's wrapper also passes if the direct action is hidden. The session log check requires only cotw=present. The four retained rows happen to show the correct parents.
- Why it blocks / does not: The contract check can return PASS for the specific integration failure it is intended to detect on the selected profile.
- Requested correction: Resolve the expected wrapper from the observed native harm and source grant independently of the Turn child's Parent. Compare parent, membership and direct visibility against that result, with a separate direct-action case for profiles lacking a suitable wrapper.
- Requested evidence: Show that the four observed placements pass and that removing a child or swapping two sources' parents fails the check. This can be demonstrated with a focused reader over the retained contract data.

**R2-F3** · P3 · optional_polish · non-blocking — Clarify which fixture bytes the extract hashes
- Location: `docs/evidence/turn-undead/extract_native_evidence.py:108`; acceptance: TU-36
- Trigger: Regenerate evidence for an older run after the source fixture has changed.
- Expected: A fixture digest states whether it identifies the source file at extraction time or the copy staged for a particular run.
- Actual: The extractor hashes one file supplied through fixture-dir when generating the report and places that digest above all seven runs. Re-extracting after that file changes would change the historical fixture attribution while every session and harness record hash stayed the same.
- Why it blocks / does not: The session definitions identify the named fixture and the recorded source digest matches its previously documented identity. The first-turn observations and transaction outcomes remain usable.
- Requested correction: Label the digest as the reference fixture hash at extraction, or derive a per-run digest from each retained staged copy.
- Requested evidence: The field name or accompanying provenance identifies the file actually hashed.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — The retained extracts now connect the admitted package and loaded DLL to the cast, target saves, movement, cleanup and restoration. They cover both the requested 100756Z run and its corrected successor, with restoration receipts for the earlier failures.
- **R1-F10** — `fix_verified` — All nine catalog consumers and the source-catalog comment now reference the existing docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md. The former path is absent from the affected tree.
- **R1-F2** — `fix_rejected` — The grant graphs, costs, radii, method identities and current wrapper placements are traceable. The original immunity, turning-donor and DC-override fields are still missing, and the CotW coverage count disagrees with the extract.
- **R1-F3** — `fix_verified` — The constructed 30-foot Any burst checks UndeadType alone. The undead cleric rolled exactly one DC 15 Will save against its own cast. The living caster and living control recorded no Turn saves.
- **R1-F4** — `fix_verified` — Startup waits for core readiness or terminal failure without an update cap. Registration and publication have separate rollback paths. The passing lifecycle test exercised delayed readiness and a publication failure that retained all ten identities.
- **R1-F5** — `fix_rejected` — The all-off reproduction and legacy default are corrected. The requested independent configuration path remains missing because both profile writers infer the feat setting from the other thirteen modules.
- **R1-F6** — `fix_rejected` — Source inspection confirms improved field and component checks. The requested adapter-level evidence for status, visibility and restoration after drift is absent. The retained CotW run exercises successful publication.
- **R1-F7** — `fix_rejected` — TU-13, TU-14, TU-19 and TU-24 now state their measurement limits. The classification fixture still claims a completed census, and the tooltip and transformed-variant claims exceed the available observations.
- **R1-F8** — `fix_verified` — First-turn Release now restores pause and records interrupted commands. The observed direct release of the suspended first-turn probe restored the prior pause, all 15 brains and its spawned unit. R2-F1 concerns interruption of the newly added outer test.
- **R1-F9** — `fix_verified` — The test-only eligibility and DC helpers were removed. The native contract probe compares the constructed prerequisite, grants and eight ability calculators against independent expectations. The actual cleric save trace resolves DC 15.

#### Evidence assessment

- **Inspected:** The fixed mission and appendices, repository instructions, validation policy, workflow, full feature diff, correction commits, developer report, transcript notice and prior findings ledger.; Turn Undead registration, source and target binding, flight state, classification, module settings and profile writers, CotW publication and rollback, and focused tests.; The two session definitions, harness lifecycle, contract and first-turn probes, evidence extractor, both contract extracts, all seven native run records, and the implementation record.
- **Executed verification:** The controller receipt and matching log confirm production compilation and 8 of 8 selected turn-undead tests passing at e054c90f43198a5f7dde7a4457b22df48852f383 in 17.2 seconds.; Vanilla run 20261128T105226Z records a successful UnitUseAbility, pool 6 to 5, target-specific DC 15 Will saves, and skeleton movement from 2.30 to 20.80 metres. The skeleton had zero repeat saves and its effect ended 61.91 seconds after casting. The intelligent zombie lord recovered on a successful repeat save.; CotW run 20261128T105459Z records four source-specific wrapper memberships with the corresponding direct actions hidden. Both qualifying runs loaded DLL 7da2b4aeeb9a615aa966ef8132ca820a3d4d0e7ae8390a26c5a3d811aa409bf9 from package 7affa28eaa957d98abf95913ec48ec471e737fa6a74c8b60ea7aeb832b6bf5d1. Only documentation and evidence changed between producer d634f3bedd305e8161dc25e9c0133cf6e6a94ea8 and H.; All seven admitted runs record completed ownership, successful transactions, matching restored-registry and backup hashes, and unchanged owner installation and saves. Four earlier scenario failures remain visible.; Read-only checks confirmed the mission and gate-log hashes, the nine corrected icon evidence links, byte-identical supplied and production art masters, and matching production and runtime exports.
- **Source inspection only:** The two-phase registration and publication failure boundary was traced in production code. The focused lifecycle test exercises that policy with injected registration and publication operations.; The method hashes identify installed method bodies. The English descriptions beside them are supplied by the probe. The native records independently show the initial and repeat save reasons for the observed cleric cast.; Generated-profile behavior, the outer abandonment failure path, and the CotW observer's missing-parent branch were assessed from source.
- **Required gaps:** Trace the original donor, immunity, resistance and source-specific DC values to installed data, and reconcile CotW entry coverage.; Preserve an independent Turn Undead choice in generated module profiles.; Demonstrate CotW adapter rollback, reject incorrect wrapper placement, and propagate nested-probe cleanup outcomes.; Correct the classification fixture provenance and the acceptance claims that exceed the observer's measurements.
- **Limitations:** The foreground shell transcript was withheld. Native results were assessed from the retained machine-generated extracts and their source-record hashes. The raw lab records were outside the snapshot.; Restricted PowerShell prevented an independent rerun of the standalone compatibility-parameter check at its dot-source step. The reported 8,228-check run has no separate execution receipt in the supplied inputs.; The fixture SHA-256 was measured from the source fixture at extraction time. The session definitions identify the save loaded by name.

#### Summary

- **Delivered behavior:** A private cleric Turn Undead action spends one existing channel use and causes genuine native flight after a failed Will save. The observed mindless skeleton received no repeat save. The intelligent zombie lord saved again and recovered. Four distinct CotW menu children and the two intended icon identities are present in the retained blueprint records.
- **Scope reviewed:** Round 2 of the native-contract-and-first-turn intermediate checkpoint for draft PR #230, including all ten prior findings, their corrections, and directly affected consumers.
- **Pending later-phase work:** Normal feat acquisition, respec and source loss, alternate-source execution, depletion and multiclass pool selection.; Turn-based behavior, action expenditure, boundary and allied targeting, specific immunity and modifier gameplay, overlap, and mid-effect save/load.; Native menu use, pinned-action persistence, empty-resource feedback, both icon presentations, and final acceptance and owner-review handoff.
- **Unresolved questions:** The selected CotW profile's extra paladin channel entry needs an accurate support description.; The installed classification census and the documented exceptional undead classifications remain open for final coverage.
- **Remaining owner review:** Judge the feat emblem and execution artwork at their actual UI sizes once presentation evidence is available.; Resolve any remaining tabletop classification ambiguity for the summoned skeleton and the flagged spellcasting or classed undead.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.170.0`, thread `01a221d1-637d-7371-ace2-82720a7513e5`, duration 875.5s, response sha256 `413f24d63c9731b89253abcea9734c8a5497113f055206f1ca33718a8dfa3b59`, request `kmg-codex-turn-undead-20261127192607-f909-r02-df94a9`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "e054c90f43198a5f7dde7a4457b22df48852f383",
  "checkpoint_id": "native-contract-and-first-turn",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The first native turn is established. The cleric spent one channel use, the skeleton failed a DC 15 Will save and fled, and all seven admitted transactions recorded restoration. The checkpoint still has gaps in the installed contract evidence, module configuration, and observer failure handling.\n\n## Continuation for Claude\n\nComplete the installed donor, immunity and source-modifier records, and reconcile the extra paladin entry with the CotW coverage table. Carry the independent Turn Undead setting through generated profiles. Exercise CotW rollback after a menu change, make the contract check detect a missing or misplaced child, and make the abandonment check release its nested probe on every exit. Correct the fixture provenance and narrow the tooltip and transformed-variant claims to what was observed.\n\nKeep the successful cast and earlier failures tied to their producing artifacts. Use retained records for documentation corrections, run the focused gate on the corrected head, and obtain guarded observations for changed native probe paths with restoration receipts. Alternate-source gameplay, persistence, both combat modes and native icon presentation remain final-checkpoint work.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt and matching log confirm production compilation and 8 of 8 selected turn-undead tests passing at e054c90f43198a5f7dde7a4457b22df48852f383 in 17.2 seconds.",
      "Vanilla run 20261128T105226Z records a successful UnitUseAbility, pool 6 to 5, target-specific DC 15 Will saves, and skeleton movement from 2.30 to 20.80 metres. The skeleton had zero repeat saves and its effect ended 61.91 seconds after casting. The intelligent zombie lord recovered on a successful repeat save.",
      "CotW run 20261128T105459Z records four source-specific wrapper memberships with the corresponding direct actions hidden. Both qualifying runs loaded DLL 7da2b4aeeb9a615aa966ef8132ca820a3d4d0e7ae8390a26c5a3d811aa409bf9 from package 7affa28eaa957d98abf95913ec48ec471e737fa6a74c8b60ea7aeb832b6bf5d1. Only documentation and evidence changed between producer d634f3bedd305e8161dc25e9c0133cf6e6a94ea8 and H.",
      "All seven admitted runs record completed ownership, successful transactions, matching restored-registry and backup hashes, and unchanged owner installation and saves. Four earlier scenario failures remain visible.",
      "Read-only checks confirmed the mission and gate-log hashes, the nine corrected icon evidence links, byte-identical supplied and production art masters, and matching production and runtime exports."
    ],
    "inspected": [
      "The fixed mission and appendices, repository instructions, validation policy, workflow, full feature diff, correction commits, developer report, transcript notice and prior findings ledger.",
      "Turn Undead registration, source and target binding, flight state, classification, module settings and profile writers, CotW publication and rollback, and focused tests.",
      "The two session definitions, harness lifecycle, contract and first-turn probes, evidence extractor, both contract extracts, all seven native run records, and the implementation record."
    ],
    "limitations": [
      "The foreground shell transcript was withheld. Native results were assessed from the retained machine-generated extracts and their source-record hashes. The raw lab records were outside the snapshot.",
      "Restricted PowerShell prevented an independent rerun of the standalone compatibility-parameter check at its dot-source step. The reported 8,228-check run has no separate execution receipt in the supplied inputs.",
      "The fixture SHA-256 was measured from the source fixture at extraction time. The session definitions identify the save loaded by name."
    ],
    "required_gaps": [
      "Trace the original donor, immunity, resistance and source-specific DC values to installed data, and reconcile CotW entry coverage.",
      "Preserve an independent Turn Undead choice in generated module profiles.",
      "Demonstrate CotW adapter rollback, reject incorrect wrapper placement, and propagate nested-probe cleanup outcomes.",
      "Correct the classification fixture provenance and the acceptance claims that exceed the observer's measurements."
    ],
    "source_inspection_only": [
      "The two-phase registration and publication failure boundary was traced in production code. The focused lifecycle test exercises that policy with injected registration and publication operations.",
      "The method hashes identify installed method bodies. The English descriptions beside them are supplied by the probe. The native records independently show the initial and repeat save reasons for the observed cleric cast.",
      "Generated-profile behavior, the outer abandonment failure path, and the CotW observer's missing-parent branch were assessed from source."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-02",
        "TU-03",
        "TU-22",
        "TU-23",
        "TU-27",
        "TU-32"
      ],
      "actual": "The extracts establish source grants, costs, burst radii and constructed calculators. For FrightenedUndead they read only donor stacking. The recorded descriptors come from the owned buff. They omit the native turning donor's effect graph, the UndeadImmunities descriptors, the Empyreal grant's ReplaceAbilityDC targets and statistic, and the original resistance entries and bypass. The CotW table also says 16 of 20 entries are unsupported, while the extract labels 15 unsupported and five supported because PaladinChannelEnergyHarmUndeadExtra shares the paladin grant.",
      "blocking_rationale": "The checkpoint requires evidence of the original immunity and source-binding contracts. The constructed Turn components establish what the mod built. They cannot establish the original values used to justify that design.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The source table and immunity design identify the relevant values on the installed original blueprints and distinguish qualifying source features from individual channel variants.",
      "id": "R1-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadContractProbes.cs",
        "line": 169
      },
      "priority": "P1",
      "requested_correction": "Complete the compact installed contract extract and cite its actual fields in the table. Separate the four qualifying features from the twenty CotW action entries and state what the extra paladin entry means for the implemented resource binding.",
      "requested_evidence": "Hash-bound original donor condition, save and descriptor fields, undead immunity and resistance entries or exemptions, and Empyreal override targets and statistic. Include the applicable CotW calculator or modifier fields used by the design. Gameplay proof for the other classes can follow at final review.",
      "title": "Original donor and modifier contracts remain partly unverified",
      "trigger": "Use the contract extracts to justify the undead immunity exception, source DC overrides or selected CotW coverage."
    },
    {
      "acceptance_ids": [
        "TU-11",
        "TU-30",
        "TU-34"
      ],
      "actual": "The all-off case is corrected. Both profile writers now derive turn-undead from the OR of thirteen unrelated module values. A Gunslinger-only profile enables Turn Undead, while a Turn-Undead-only profile cannot be expressed. The compatibility runner's thirteen-key guard rejects an explicit additional choice.",
      "blocking_rationale": "The guarded profile writer cannot reproduce valid settings that the player can select and save. This leaves the requested dedicated-module integration incomplete.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An explicitly generated profile can select Turn Undead independently while legacy settings without the key retain their documented default.",
      "id": "R1-F5",
      "location": {
        "file": "scripts/FeatureModuleCatalog.ps1",
        "line": 123
      },
      "priority": "P2",
      "requested_correction": "Carry the independent value through the module configuration, profile validation and both writers. Preserve existing caller compatibility and the corrected all-off behavior.",
      "requested_evidence": "Focused generator-to-loader cases for all-off, Turn Undead alone, and another module enabled with Turn Undead explicitly off, alongside the existing legacy-file round trip. In-memory profile checks suffice.",
      "title": "Generated profiles still couple Turn Undead to unrelated modules",
      "trigger": "Generate a profile with another module enabled and Turn Undead disabled, or with only Turn Undead enabled."
    },
    {
      "acceptance_ids": [
        "TU-22",
        "TU-27",
        "TU-32",
        "TU-34"
      ],
      "actual": "Production now rejects the reported member and component mismatches. The focused test passes booleans to Classify and tests AppendMissing on an object array. It never takes the adapter through reflection, menu mutation and rollback. Removing the rollback call would leave that test and the successful CotW run green.",
      "blocking_rationale": "The requested evidence for preserving existing channel entries and restoring the direct action after provider drift is still missing.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A focused adapter case demonstrates the degraded status and the resulting child, direct-action visibility and modifier lists after a failure.",
      "id": "R1-F6",
      "location": {
        "file": "tests/KingmakerGunslinger.DomainTests/TurnUndeadPolicyTests.cs",
        "line": 114
      },
      "priority": "P2",
      "requested_correction": "Exercise the production adapter's failure boundary with a missing required member or component after an earlier menu or list mutation. Retain coverage for a valid optional-null holder and an already-populated list.",
      "requested_evidence": "Show the resulting availability, child parent and membership, direct visibility, and preservation of the original entries and order. A focused adapter fixture is sufficient.",
      "title": "CotW rollback has no observed failure-path result",
      "trigger": "A required CotW modifier component is missing after the adapter has placed a menu child."
    },
    {
      "acceptance_ids": [
        "TU-04",
        "TU-21",
        "TU-28",
        "TU-33"
      ],
      "actual": "The classification fixture still says a 2.1.7b census rechecked its 139 rows. The record correctly marks that census pending. It also says the tooltip exposes no number, although the probe reads LocalizedSavingThrow and the preview API. TU-33 infers absence of transformed variants from a query that explicitly filters them out.",
      "blocking_rationale": "These statements credit checks that the retained observers did not perform. Later acceptance cases must be identifiable as pending.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The fixture identifies its historical provenance, and the ledger credits only the blueprint fields, channel entries and native events actually observed.",
      "id": "R1-F7",
      "location": {
        "file": "tests/fixtures/turn-undead/native-undead-classification.json",
        "line": 3
      },
      "priority": "P2",
      "requested_correction": "Label the inventory as historical 2.1.4 data. Record the localized save text, preview DC 16 and rolled DC 15 separately. Limit the CotW observation to the twenty plain positive-harm entries and leave rendered tooltip and transformed-variant checks pending.",
      "requested_evidence": "A corrected fixture header and evidence index consistent with the existing extracts. These record corrections require no additional gameplay observation.",
      "title": "Classification provenance and two acceptance claims exceed the measurements",
      "trigger": "Read the classification fixture or use the implementation record to determine which UI and CotW cases have been observed."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "Abandon holds the nested first-turn probe only in an iterator local. After nested.Poll silences units, subscribes its trace and spawns a unit, the outer method yields before nested.Release. Terminating the outer step there releases only the outer probe. Even on normal continuation, a nested cleanup failure becomes a test problem without reaching the outer CleanupReport.",
      "blocking_rationale": "The new interruption check can itself leave live fixture state behind while ProbeSlot records isolationRestored as true.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The outer step owns the nested probe until cleanup is complete and propagates any nested cleanup failure into its isolation verdict.",
      "id": "R2-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadContractProbes.cs",
        "line": 351
      },
      "priority": "P2",
      "requested_correction": "Make the nested probe reachable from outer Release on every exit. Release it before restoring the outer pause state and incorporate its cleanup failures into the outer report.",
      "requested_evidence": "Interrupt the outer abandon step after the nested probe's first yield. Verify pause, brains, subscription and spawned-unit cleanup, and show that a failed nested cleanup prevents a restored-isolation verdict.",
      "title": "Interrupting the abandon check can strand its nested probe",
      "trigger": "The harness stops or times out the outer abandon step while the nested first-turn probe is suspended."
    },
    {
      "acceptance_ids": [
        "TU-27",
        "TU-32",
        "TU-34"
      ],
      "actual": "DescribeCotw only adds a placement problem when child.Parent is non-null. A missing child passes. A child placed once in another source's wrapper also passes if the direct action is hidden. The session log check requires only cotw=present. The four retained rows happen to show the correct parents.",
      "blocking_rationale": "The contract check can return PASS for the specific integration failure it is intended to detect on the selected profile.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "For a source whose installed grant supplies a suitable harm wrapper, the check requires the child exactly once under that source's wrapper and the direct action hidden.",
      "id": "R2-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadContractProbes.cs",
        "line": 288
      },
      "priority": "P2",
      "requested_correction": "Resolve the expected wrapper from the observed native harm and source grant independently of the Turn child's Parent. Compare parent, membership and direct visibility against that result, with a separate direct-action case for profiles lacking a suitable wrapper.",
      "requested_evidence": "Show that the four observed placements pass and that removing a child or swapping two sources' parents fails the check. This can be demonstrated with a focused reader over the retained contract data.",
      "title": "The CotW contract check accepts a missing or misplaced menu child",
      "trigger": "A supported CotW source has its harm wrapper, but the Turn child has no parent or belongs to another source's wrapper."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "The extractor hashes one file supplied through fixture-dir when generating the report and places that digest above all seven runs. Re-extracting after that file changes would change the historical fixture attribution while every session and harness record hash stayed the same.",
      "blocking_rationale": "The session definitions identify the named fixture and the recorded source digest matches its previously documented identity. The first-turn observations and transaction outcomes remain usable.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "A fixture digest states whether it identifies the source file at extraction time or the copy staged for a particular run.",
      "id": "R2-F3",
      "location": {
        "file": "docs/evidence/turn-undead/extract_native_evidence.py",
        "line": 108
      },
      "priority": "P3",
      "requested_correction": "Label the digest as the reference fixture hash at extraction, or derive a per-run digest from each retained staged copy.",
      "requested_evidence": "The field name or accompanying provenance identifies the file actually hashed.",
      "title": "Clarify which fixture bytes the extract hashes",
      "trigger": "Regenerate evidence for an older run after the source fixture has changed."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "The retained extracts now connect the admitted package and loaded DLL to the cast, target saves, movement, cleanup and restoration. They cover both the requested 100756Z run and its corrected successor, with restoration receipts for the earlier failures."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F10",
      "rationale": "All nine catalog consumers and the source-catalog comment now reference the existing docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md. The former path is absent from the affected tree."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F2",
      "rationale": "The grant graphs, costs, radii, method identities and current wrapper placements are traceable. The original immunity, turning-donor and DC-override fields are still missing, and the CotW coverage count disagrees with the extract."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The constructed 30-foot Any burst checks UndeadType alone. The undead cleric rolled exactly one DC 15 Will save against its own cast. The living caster and living control recorded no Turn saves."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "Startup waits for core readiness or terminal failure without an update cap. Registration and publication have separate rollback paths. The passing lifecycle test exercised delayed readiness and a publication failure that retained all ten identities."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F5",
      "rationale": "The all-off reproduction and legacy default are corrected. The requested independent configuration path remains missing because both profile writers infer the feat setting from the other thirteen modules."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F6",
      "rationale": "Source inspection confirms improved field and component checks. The requested adapter-level evidence for status, visibility and restoration after drift is absent. The retained CotW run exercises successful publication."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F7",
      "rationale": "TU-13, TU-14, TU-19 and TU-24 now state their measurement limits. The classification fixture still claims a completed census, and the tooltip and transformed-variant claims exceed the available observations."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F8",
      "rationale": "First-turn Release now restores pause and records interrupted commands. The observed direct release of the suspended first-turn probe restored the prior pause, all 15 brains and its spawned unit. R2-F1 concerns interruption of the newly added outer test."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F9",
      "rationale": "The test-only eligibility and DC helpers were removed. The native contract probe compares the constructed prerequisite, grants and eight ability calculators against independent expectations. The actual cleric save trace resolves DC 15."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261127192607-f909-r02-df94a9",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "A private cleric Turn Undead action spends one existing channel use and causes genuine native flight after a failed Will save. The observed mindless skeleton received no repeat save. The intelligent zombie lord saved again and recovered. Four distinct CotW menu children and the two intended icon identities are present in the retained blueprint records.",
    "pending_later_phase_work": [
      "Normal feat acquisition, respec and source loss, alternate-source execution, depletion and multiclass pool selection.",
      "Turn-based behavior, action expenditure, boundary and allied targeting, specific immunity and modifier gameplay, overlap, and mid-effect save/load.",
      "Native menu use, pinned-action persistence, empty-resource feedback, both icon presentations, and final acceptance and owner-review handoff."
    ],
    "remaining_owner_review": [
      "Judge the feat emblem and execution artwork at their actual UI sizes once presentation evidence is available.",
      "Resolve any remaining tabletop classification ambiguity for the summoned skeleton and the flagged spellcasting or classed undead."
    ],
    "scope_reviewed": "Round 2 of the native-contract-and-first-turn intermediate checkpoint for draft PR #230, including all ten prior findings, their corrections, and directly affected consumers.",
    "unresolved_questions": [
      "The selected CotW profile's extra paladin channel entry needs an accurate support description.",
      "The installed classification census and the documented exceptional undead classifications remain open for final coverage."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
