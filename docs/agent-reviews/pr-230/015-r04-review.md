<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261127192607-f909 key=r04-review part=1/1 sha256=bea1fff0f6236004ac342a13f8aac3c287b2d7e08d45dcbeb87c85300032fda4 -->
### Codex GPT-6.2 Astra — review — round 4 — candidate `445293bbc9`

**Decision:** `changes_required` — The native first turn, CotW prestige-class DCs and separate paladin payments are demonstrated. Seven prior fixes are verified. The checkpoint still has a cleanup path that can falsely report restored isolation, missing contract evidence, and a failure in optional CotW registration that can remove core Turn identities. Several classification and documentation claims also need correction.

Continuation for Claude

Record each completed child-slot outcome before the driver can yield or exit, and stop the driver on a genuine cleanup failure. Contain failures in the optional CotW calculator and extra-payment route so valid core definitions remain resolvable. Exercise those two failure paths on isolated fixtures and preserve the demonstrated DC and payment behavior.

Restore the specific donor, immunity and modifier values identified in R3-F2 using compact, hash-linked observations. Establish the disputed creature identities from creature-specific evidence or mark them provisional. Correct the localized DC formula, the paladin target counts and the historical cleanup inventory. Existing traces and Git objects suffice for the latter two corrections.

Run the focused gate and affected guarded scenarios, recording artifact identities and restoration. Keep the four-source scope established by OWNER AMENDMENT 1. Persistence, remaining gameplay coverage and rendered presentation belong to final review. Any history rewrite requires a separate owner decision.

#### Findings

**R2-F1** · P2 · defect · blocks readiness — The interruption driver can lose a completed child's cleanup failure
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:576`; acceptance: TU-36
- Trigger: A child slot finishes with a genuine cleanup failure and the containing abandon-interrupt probe ends during the deferred-destruction wait.
- Expected: A completed child's cleanup outcome belongs to the driver immediately. Any unexpected cleanup failure reaches the final isolation verdict and stops further cases.
- Actual: ProbeSlot clears its active probe when it returns an outcome. AbandonInterrupt can then yield at line 576 while waiting for unit destruction. It records the outcome only at line 609, after another possible early continue. The driver's Release visits only active slots. An interruption in that interval loses a genuine cleanup failure. On normal continuation the driver can also open a fresh slot for the next case after observing that failure.
- Why it blocks / does not: The outer harness can report restored isolation or run another case after a child has reported failed cleanup.
- Requested correction: Merge the outcome before any yield, early continue or subsequent case. Distinguish the expected injected marker from every other failure at that point.
- Requested evidence: Interrupt the driver after its child slot closes and while destruction is deferred. Carry a distinct test cleanup failure through to the outer ProbeOutcome, show isolationRestored=false, and show that the next case cannot start. Retain the existing clean and expected-injection cases.

**R3-F2** · P1 · required_gap · blocks readiness — Compaction removed contract values needed to verify immunity and DC claims
- Location: `tools/LoaderCompatHarness/TurnUndeadContractProbes.cs:409`; acceptance: TU-02, TU-21, TU-22, TU-23, TU-36
- Trigger: Read the regenerated contract extracts to verify the installed donor and modifier values.
- Expected: The compact export retains the values needed to explain the native turning exception and applicable modifiers in each supported profile.
- Actual: The conditional DC counts are now present. Other required values disappeared during compaction. Both extracts record immunity masks as SpellDescriptorWrapper, CotW records all three BonusDC values as ContextValue, and the wizard donor records an effect-level Will save with an empty saves array but no failed-save application. The implementation table quotes exact values. The earlier retained records also show different immunity masks and bypass facts for vanilla and CotW.
- Why it blocks / does not: The current contract files cannot substantiate the donor, immunity and modifier claims cited by the implementation record.
- Requested correction: Project the descriptor masks and bypass identities, the wizard donor's failed-save buff and duration, and the relevant ContextValue fields for DC and resistance. Update the contract table to distinguish vanilla's UndeadType donor predicate and immunity facts from CotW's negative-energy-affinity predicate and modified immunities.
- Requested evidence: Compact, source-hash-linked values for both profiles in the standalone and combined evidence. Fields recovered from retained runs can cite their original producer and run. Preserve the zero conditional-adjustment counts, list hashes, failures and restoration records.

**R4-F1** · P1 · defect · blocks readiness — An optional paladin calculator failure rolls back core Turn identities
- Location: `src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs:223`; acceptance: TU-03, TU-27, TU-30, TU-32, TU-34
- Trigger: CotW's extra-channel donor passes the initial route checks but its DC calculator fails validation.
- Expected: Failure of the optional extra route is reported while the valid core Turn definitions and supported source actions remain available.
- Actual: RegisterPaladinExtra checks the extra donor's payment and targeting before calling CreateAbility. If that donor alone has two DC calculators, CreateDcCalculator throws during shared registration. TurnUndeadModule then calls registry.RollbackAll before PublishCotw can report reduced compatibility. The feat and flight buff are removed and registration of the four native sources cannot complete.
- Why it blocks / does not: A failure confined to the alternate paladin payment route can make unrelated learned feats, active effects and pinned actions unresolvable.
- Requested correction: Contain optional calculator validation and route construction within the appropriate compatibility failure boundary. Preserve the verified progression on healthy donors and identify the specific unavailable route on drift.
- Requested evidence: Use an isolated extra donor with valid payment and targeting but an unsupported calculator shape. Verify the reduced-compatibility report, the core feat and buff GUIDs, and the four native source actions after registration.

**R4-F2** · P2 · evidence_gap · blocks readiness — Five mindless classifications are marked resolved on encounter references alone
- Location: `src/KingmakerGunslinger/TurnUndead/TurnUndeadClassificationPolicy.cs:163`; acceptance: TU-04, TU-19
- Trigger: A Bloody Bones Beast or one of the four dread zombie cyclops priests fails its initial Turn save.
- Expected: Each resolved classification has creature-specific evidence for its repeat-save rule. A genuinely unresolved Kingmaker adaptation remains visible.
- Actual: The installed extract locates the Bloody Bones Beast in BlueprintRoot and DungeonDLC3 and shows references between the dread zombie cyclops priest and its variants. Those records identify encounters and relationships. They contain no evidence equating the beast with the mindless bloody-skeleton template or establishing that the spellcasting dread zombie priests follow the ordinary zombie rule. All five now have OwnerReview=false, and the test asserts the same assumption.
- Why it blocks / does not: These classifications suppress intelligent recovery and are presented as resolved. OWNER AMENDMENT 1 calls for evidence of both creature identity and intended rules.
- Requested correction: Connect the named creatures to a specific creature or template rule using evidence beyond their broad unit type. Where that connection remains uncertain, restore provisional status in the policy, fixture and record. Preserve the separately supported Animate Dead identification.
- Requested evidence: A short identity-to-rule citation for each disputed group, or an explicit provisional decision with the remaining ambiguity. The full installed census belongs to final review.

**R4-F3** · P2 · defect · blocks readiness — The action text places prestige-class levels outside the half-level calculation
- Location: `src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs:328`; acceptance: TU-03, TU-21, TU-28
- Trigger: A CotW channeler uses the action description to calculate the DC with qualifying prestige levels.
- Expected: The text explains that the game sums the qualifying class levels, halves that total rounded down, then adds the source statistic and applicable bonuses.
- Actual: The action says to add half the cleric level, then adds “plus levels in classes that advance this channel.” Applied literally to cleric 5 / Holy Vindicator 2 with Charisma +3, that gives DC 17. The recorded cast rolled DC 16.
- Why it blocks / does not: Players using the newly supported prestige progression receive an incorrect calculation from the action description.
- Requested correction: Group all qualifying levels under the one-half factor in the localized action text, preserving the source-specific statistic and localization keys.
- Requested evidence: Check the revised text against the existing DC 16 Holy Vindicator and DC 15 fighter observations. Rendered UI can follow at final review.

**R4-F4** · P2 · required_gap · blocks readiness — TU-08 undercounts the targets in both paladin casts
- Location: `docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md:323`; acceptance: TU-08, TU-36
- Trigger: Use the acceptance index to plan the remaining paladin expenditure checks.
- Expected: The ledger distinguishes the number of tracked units that saved from the number individually checked for an effect.
- Actual: TU-08 says each paladin cast had one target. In 141137Z, the extra-channel action produced initial saves on two distinct tracked units at game time 43237.10. The Lay on Hands action produced three at 43239.24. Each per-route detail row selects one newly spawned skeleton for the effect check.
- Why it blocks / does not: The acceptance index gives the wrong encounter counts and schedules a repeat of resource evidence already present.
- Requested correction: Record the observed recipient counts and single debit for each paladin route. Qualify the per-target effect coverage separately.
- Requested evidence: Reconcile TU-08 against cotw-gameplay.turnSaves and paladinPayment from 141137Z. The retained run suffices.

**R4-F5** · P2 · required_gap · blocks readiness — The historical cleanup inventory omits a dump-bearing commit
- Location: `docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md:226`; acceptance: TU-01, TU-36
- Trigger: Use the documented commit list to identify historical copies for owner review.
- Expected: The plan distinguishes commits that introduced dump-bearing blobs from later commits whose trees still contain them.
- Actual: The plan lists three commits whose trees contain dumps. Git shows that 29d08f7d1 contains the same three evidence blobs as 39012ab43, including native-runs.json blob b7129c4504faff36735071e0ee19f03c69d6b97a.
- Why it blocks / does not: The owner-requested cleanup plan omits a known reachable copy from the inventory used to scope a possible rewrite.
- Requested correction: Correct the inventory to include 29d08f7d1 and identify the inherited blobs. Keep execution of the historical cleanup subject to the owner's separate decision.
- Requested evidence: A read-only tree/blob comparison for the affected ancestry and an updated plan.

#### Prior finding assessments

- **R1-F6** — `fix_verified` — The isolated drift case now goes through the same PublishCotw boundary used at startup. Run 141137Z recorded the missing sacred_conduit field, one reduced-compatibility warning, cotw=failed, all four direct actions visible, and zero graph differences in that case.
- **R1-F7** — `fix_verified` — The cited rows now leave rendered tooltip behavior pending, distinguish preview DC 16 from rolled DC 15, assign 15 restored brains to 105226Z and 14 to 115645Z, and separate the 13-second movement sample from the 61.88-second effect lifetime. TU-33 limits its claim to registry abilities and their parents.
- **R2-F1** — `fix_rejected` — Normal child release now propagates failure, as the completed-injected case in 140857Z demonstrates. The driver still loses a closed slot's outcome if interrupted before RecordSlotOutcome. The retained cases let the driver finish that interval.
- **R3-F1** — `fix_verified` — Rollback, re-publication and parent swapping use isolated objects. Run 141137Z preserved the live publication handle, its 20 undo actions and the graph. Interruption immediately after the isolated rollback cleared the tracked fixture and reported restored isolation.
- **R3-F2** — `fix_rejected` — The recursive dumps were removed, the failed runs and restoration records were retained, and both profiles now show zero conditional DC adjustments. The requested preservation of donor, immunity and modifier evidence is incomplete because the projection discards the values identified in R3-F2.
- **R3-F3** — `fix_verified` — TurnUndead is last in the parameter block. The independent in-memory check confirmed the original positional bindings, case-insensitive on/off/default behavior and rejection of an invalid value.
- **R3-F4** — `fix_verified` — The feat and action descriptions now explain allied-undead inclusion by default and enemy-only targeting with Selective Channel. The two 140857Z cases confirm that the ally rolled only without Selective Channel.
- **R3-F5** — `fix_verified` — The probes judge application from the recorded save and identify a missing desired outcome as incomplete coverage. The focused gate passed the success, failure, exclusion and erroneous-effect cases, and re-evaluated the natural-20 recovery from 115155Z while preserving its original FAIL verdict.
- **R3-F6** — `fix_verified` — Run 141137Z recorded nine expected identities, a readable 533-entry registry and all five supported plain entries. The duplicate substitution produced separate missing and duplicate errors. The missing-registry control returned unreadable. The check does not pin the registry's total size.

#### Evidence assessment

- **Inspected:** Controller inputs, OWNER AMENDMENT 1, all nine pending findings, repository review and validation instructions, mission appendices, feature diff and correction commits.; Production blueprint registration, CotW publication and rollback, source calculators, payment routes, localization, classification, saved flight state, settings and icon consumers.; ProbeSlot and the Turn probe drivers, observer rules and tests, session definitions, evidence readers, both profile extracts, the 18 retained run records and the historical Git trees cited by the cleanup plan.
- **Executed verification:** The controller receipt at H records production compilation and 12 of 12 turn-undead tests passing in 2.8 seconds with an unchanged worktree.; Verified HEAD, the mission and amendment hashes, and the diff from native producer fb504c2af273f98498251a9f0724d274b58ed9f6 to H. Only the implementation record, evidence extractor and JSON extracts changed after the native runs.; Guarded runs 20261128T140857Z and 20261128T141137Z recorded PASS on package a1292998095a2cf23d5b5cb84b00ab069402d492e19ce67a92c09082e444fb5b, loaded DLL 7bb6ba510b94fd3a3b3f5b48df261f9a46a027e68a1691a7bd7d4a0b9b10944d and harness eb7080c5af6ad5bfd9edc8c233b35c8e17ac3cd872cdbc4f799b7c6934ddc800. Both record completed transactions, verified registry restoration and verified owner integrity.; Compared both standalone contract extracts with their entries in native-runs.json. The contract bodies and source-record hashes match. All four native harm donors show two saves with zero conditional DC increases in each profile.; Independently exercised the matrix parameter block and conversion functions in memory. The old positional call bound timeout 120 and its combination correctly. Nine on/off/default spellings produced the expected values for all-off and mixed profiles, and yes was rejected.; Compared the manifest prefix against master. All 7,935 existing identities retained their symbol, GUID, type and status. Eleven Turn identities were appended. Checked the two runtime icon hashes and their ten catalog bindings.
- **Source inspection only:** The cleanup-interruption and optional-calculator failure paths were traced in source. The retained runs exercised different fault cases.; The classification reader establishes installed blueprint references. Creature-specific tabletop identity and the intended recovery rule require additional support for the disputed units.; The localized DC wording was read from the blueprint builder. Rendered tooltips and icon presentation remain final-checkpoint observations.
- **Required gaps:** Propagate unexpected child cleanup failures across interruption of the driver itself.; Preserve core identities when the optional CotW route has an unsupported calculator.; Restore the compact profile-specific contract values and substantiate or qualify the five creature classifications.; Correct the action DC text, TU-08 target counts and historical cleanup inventory.
- **Limitations:** The controller withheld the foreground tool transcript. Native findings use the committed structured extracts and their provenance. The raw lab records and game installation were outside this review.; The shell disabled direct execution of the full PowerShell parameter-test script. The focused in-memory binding and conversion cases ran independently. The reported 8,260-check run, auxiliary icon suite and unfiltered domain-suite result have no separate controller receipt in the supplied inputs.

#### Summary

- **Delivered behavior:** A real-time cleric cast spent one channel use, rolled DC 15, and drove the failed skeleton away from the caster. Its effect ended 61.88 seconds after the cast. The intelligent zombie lord recovered on a successful repeat save. CotW casts distinguished Holy Vindicator progression from fighter levels, and the two paladin children spent only their selected pools.
- **Scope reviewed:** The intermediate native-contract-and-first-turn checkpoint under OWNER AMENDMENT 1, covering the four native sources, CotW progression and paladin alternate payment, the first native turn, observer reliability, evidence retention and restoration.
- **Pending later-phase work:** Normal feat acquisition, Hospitaler and Empyreal gameplay, independent multiclass source choice, depletion and remaining action-cost cases.; Native DC-bonus and resistance outcomes, specific protections, overlap, turn-based behavior and the remaining installed classification inventory.; Mid-effect save/load, module toggles, respec, pinned actions and wizard regression coverage.; Rendered submenu, tooltip, feat and action icons, followed by final acceptance and owner-review handoff.
- **Unresolved questions:** Which creature-specific rules establish the Bloody Bones Beast and dread zombie cyclops priests' intelligent-only recovery behavior?
- **Remaining owner review:** Subjective acceptance of the two icons and their in-game presentation.; Any intentional adaptation for genuinely unresolved creatures, including the documented Skeleton Mage and Lonely Warrior defaults.; Whether to authorize historical cleanup after reviewing the corrected inventory and commit-mapping plan.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 1, sha256 `c9e60c152320918c204e40110c75fc839ac4ae95df971188435eca7cb2828de9`.

Codex CLI `0.170.0`, thread `01a22284-d67e-75f2-a695-752d92118814`, duration 1148.4s, response sha256 `31e26e149c6ff54b10ff426d7774a24942227f14a3645d551089169a3e19fc62`, request `kmg-codex-turn-undead-20261127192607-f909-r04-4ca10a`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "445293bbc9faba87176cd04a3833d3f945ad1bfb",
  "checkpoint_id": "native-contract-and-first-turn",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The native first turn, CotW prestige-class DCs and separate paladin payments are demonstrated. Seven prior fixes are verified. The checkpoint still has a cleanup path that can falsely report restored isolation, missing contract evidence, and a failure in optional CotW registration that can remove core Turn identities. Several classification and documentation claims also need correction.\n\nContinuation for Claude\n\nRecord each completed child-slot outcome before the driver can yield or exit, and stop the driver on a genuine cleanup failure. Contain failures in the optional CotW calculator and extra-payment route so valid core definitions remain resolvable. Exercise those two failure paths on isolated fixtures and preserve the demonstrated DC and payment behavior.\n\nRestore the specific donor, immunity and modifier values identified in R3-F2 using compact, hash-linked observations. Establish the disputed creature identities from creature-specific evidence or mark them provisional. Correct the localized DC formula, the paladin target counts and the historical cleanup inventory. Existing traces and Git objects suffice for the latter two corrections.\n\nRun the focused gate and affected guarded scenarios, recording artifact identities and restoration. Keep the four-source scope established by OWNER AMENDMENT 1. Persistence, remaining gameplay coverage and rendered presentation belong to final review. Any history rewrite requires a separate owner decision.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt at H records production compilation and 12 of 12 turn-undead tests passing in 2.8 seconds with an unchanged worktree.",
      "Verified HEAD, the mission and amendment hashes, and the diff from native producer fb504c2af273f98498251a9f0724d274b58ed9f6 to H. Only the implementation record, evidence extractor and JSON extracts changed after the native runs.",
      "Guarded runs 20261128T140857Z and 20261128T141137Z recorded PASS on package a1292998095a2cf23d5b5cb84b00ab069402d492e19ce67a92c09082e444fb5b, loaded DLL 7bb6ba510b94fd3a3b3f5b48df261f9a46a027e68a1691a7bd7d4a0b9b10944d and harness eb7080c5af6ad5bfd9edc8c233b35c8e17ac3cd872cdbc4f799b7c6934ddc800. Both record completed transactions, verified registry restoration and verified owner integrity.",
      "Compared both standalone contract extracts with their entries in native-runs.json. The contract bodies and source-record hashes match. All four native harm donors show two saves with zero conditional DC increases in each profile.",
      "Independently exercised the matrix parameter block and conversion functions in memory. The old positional call bound timeout 120 and its combination correctly. Nine on/off/default spellings produced the expected values for all-off and mixed profiles, and yes was rejected.",
      "Compared the manifest prefix against master. All 7,935 existing identities retained their symbol, GUID, type and status. Eleven Turn identities were appended. Checked the two runtime icon hashes and their ten catalog bindings."
    ],
    "inspected": [
      "Controller inputs, OWNER AMENDMENT 1, all nine pending findings, repository review and validation instructions, mission appendices, feature diff and correction commits.",
      "Production blueprint registration, CotW publication and rollback, source calculators, payment routes, localization, classification, saved flight state, settings and icon consumers.",
      "ProbeSlot and the Turn probe drivers, observer rules and tests, session definitions, evidence readers, both profile extracts, the 18 retained run records and the historical Git trees cited by the cleanup plan."
    ],
    "limitations": [
      "The controller withheld the foreground tool transcript. Native findings use the committed structured extracts and their provenance. The raw lab records and game installation were outside this review.",
      "The shell disabled direct execution of the full PowerShell parameter-test script. The focused in-memory binding and conversion cases ran independently. The reported 8,260-check run, auxiliary icon suite and unfiltered domain-suite result have no separate controller receipt in the supplied inputs."
    ],
    "required_gaps": [
      "Propagate unexpected child cleanup failures across interruption of the driver itself.",
      "Preserve core identities when the optional CotW route has an unsupported calculator.",
      "Restore the compact profile-specific contract values and substantiate or qualify the five creature classifications.",
      "Correct the action DC text, TU-08 target counts and historical cleanup inventory."
    ],
    "source_inspection_only": [
      "The cleanup-interruption and optional-calculator failure paths were traced in source. The retained runs exercised different fault cases.",
      "The classification reader establishes installed blueprint references. Creature-specific tabletop identity and the intended recovery rule require additional support for the disputed units.",
      "The localized DC wording was read from the blueprint builder. Rendered tooltips and icon presentation remain final-checkpoint observations."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "ProbeSlot clears its active probe when it returns an outcome. AbandonInterrupt can then yield at line 576 while waiting for unit destruction. It records the outcome only at line 609, after another possible early continue. The driver's Release visits only active slots. An interruption in that interval loses a genuine cleanup failure. On normal continuation the driver can also open a fresh slot for the next case after observing that failure.",
      "blocking_rationale": "The outer harness can report restored isolation or run another case after a child has reported failed cleanup.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A completed child's cleanup outcome belongs to the driver immediately. Any unexpected cleanup failure reaches the final isolation verdict and stops further cases.",
      "id": "R2-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 576
      },
      "priority": "P2",
      "requested_correction": "Merge the outcome before any yield, early continue or subsequent case. Distinguish the expected injected marker from every other failure at that point.",
      "requested_evidence": "Interrupt the driver after its child slot closes and while destruction is deferred. Carry a distinct test cleanup failure through to the outer ProbeOutcome, show isolationRestored=false, and show that the next case cannot start. Retain the existing clean and expected-injection cases.",
      "title": "The interruption driver can lose a completed child's cleanup failure",
      "trigger": "A child slot finishes with a genuine cleanup failure and the containing abandon-interrupt probe ends during the deferred-destruction wait."
    },
    {
      "acceptance_ids": [
        "TU-02",
        "TU-21",
        "TU-22",
        "TU-23",
        "TU-36"
      ],
      "actual": "The conditional DC counts are now present. Other required values disappeared during compaction. Both extracts record immunity masks as SpellDescriptorWrapper, CotW records all three BonusDC values as ContextValue, and the wizard donor records an effect-level Will save with an empty saves array but no failed-save application. The implementation table quotes exact values. The earlier retained records also show different immunity masks and bypass facts for vanilla and CotW.",
      "blocking_rationale": "The current contract files cannot substantiate the donor, immunity and modifier claims cited by the implementation record.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The compact export retains the values needed to explain the native turning exception and applicable modifiers in each supported profile.",
      "id": "R3-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadContractProbes.cs",
        "line": 409
      },
      "priority": "P1",
      "requested_correction": "Project the descriptor masks and bypass identities, the wizard donor's failed-save buff and duration, and the relevant ContextValue fields for DC and resistance. Update the contract table to distinguish vanilla's UndeadType donor predicate and immunity facts from CotW's negative-energy-affinity predicate and modified immunities.",
      "requested_evidence": "Compact, source-hash-linked values for both profiles in the standalone and combined evidence. Fields recovered from retained runs can cite their original producer and run. Preserve the zero conditional-adjustment counts, list hashes, failures and restoration records.",
      "title": "Compaction removed contract values needed to verify immunity and DC claims",
      "trigger": "Read the regenerated contract extracts to verify the installed donor and modifier values."
    },
    {
      "acceptance_ids": [
        "TU-03",
        "TU-27",
        "TU-30",
        "TU-32",
        "TU-34"
      ],
      "actual": "RegisterPaladinExtra checks the extra donor's payment and targeting before calling CreateAbility. If that donor alone has two DC calculators, CreateDcCalculator throws during shared registration. TurnUndeadModule then calls registry.RollbackAll before PublishCotw can report reduced compatibility. The feat and flight buff are removed and registration of the four native sources cannot complete.",
      "blocking_rationale": "A failure confined to the alternate paladin payment route can make unrelated learned feats, active effects and pinned actions unresolvable.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Failure of the optional extra route is reported while the valid core Turn definitions and supported source actions remain available.",
      "id": "R4-F1",
      "location": {
        "file": "src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs",
        "line": 223
      },
      "priority": "P1",
      "requested_correction": "Contain optional calculator validation and route construction within the appropriate compatibility failure boundary. Preserve the verified progression on healthy donors and identify the specific unavailable route on drift.",
      "requested_evidence": "Use an isolated extra donor with valid payment and targeting but an unsupported calculator shape. Verify the reduced-compatibility report, the core feat and buff GUIDs, and the four native source actions after registration.",
      "title": "An optional paladin calculator failure rolls back core Turn identities",
      "trigger": "CotW's extra-channel donor passes the initial route checks but its DC calculator fails validation."
    },
    {
      "acceptance_ids": [
        "TU-04",
        "TU-19"
      ],
      "actual": "The installed extract locates the Bloody Bones Beast in BlueprintRoot and DungeonDLC3 and shows references between the dread zombie cyclops priest and its variants. Those records identify encounters and relationships. They contain no evidence equating the beast with the mindless bloody-skeleton template or establishing that the spellcasting dread zombie priests follow the ordinary zombie rule. All five now have OwnerReview=false, and the test asserts the same assumption.",
      "blocking_rationale": "These classifications suppress intelligent recovery and are presented as resolved. OWNER AMENDMENT 1 calls for evidence of both creature identity and intended rules.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each resolved classification has creature-specific evidence for its repeat-save rule. A genuinely unresolved Kingmaker adaptation remains visible.",
      "id": "R4-F2",
      "location": {
        "file": "src/KingmakerGunslinger/TurnUndead/TurnUndeadClassificationPolicy.cs",
        "line": 163
      },
      "priority": "P2",
      "requested_correction": "Connect the named creatures to a specific creature or template rule using evidence beyond their broad unit type. Where that connection remains uncertain, restore provisional status in the policy, fixture and record. Preserve the separately supported Animate Dead identification.",
      "requested_evidence": "A short identity-to-rule citation for each disputed group, or an explicit provisional decision with the remaining ambiguity. The full installed census belongs to final review.",
      "title": "Five mindless classifications are marked resolved on encounter references alone",
      "trigger": "A Bloody Bones Beast or one of the four dread zombie cyclops priests fails its initial Turn save."
    },
    {
      "acceptance_ids": [
        "TU-03",
        "TU-21",
        "TU-28"
      ],
      "actual": "The action says to add half the cleric level, then adds \u201cplus levels in classes that advance this channel.\u201d Applied literally to cleric 5 / Holy Vindicator 2 with Charisma +3, that gives DC 17. The recorded cast rolled DC 16.",
      "blocking_rationale": "Players using the newly supported prestige progression receive an incorrect calculation from the action description.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The text explains that the game sums the qualifying class levels, halves that total rounded down, then adds the source statistic and applicable bonuses.",
      "id": "R4-F3",
      "location": {
        "file": "src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs",
        "line": 328
      },
      "priority": "P2",
      "requested_correction": "Group all qualifying levels under the one-half factor in the localized action text, preserving the source-specific statistic and localization keys.",
      "requested_evidence": "Check the revised text against the existing DC 16 Holy Vindicator and DC 15 fighter observations. Rendered UI can follow at final review.",
      "title": "The action text places prestige-class levels outside the half-level calculation",
      "trigger": "A CotW channeler uses the action description to calculate the DC with qualifying prestige levels."
    },
    {
      "acceptance_ids": [
        "TU-08",
        "TU-36"
      ],
      "actual": "TU-08 says each paladin cast had one target. In 141137Z, the extra-channel action produced initial saves on two distinct tracked units at game time 43237.10. The Lay on Hands action produced three at 43239.24. Each per-route detail row selects one newly spawned skeleton for the effect check.",
      "blocking_rationale": "The acceptance index gives the wrong encounter counts and schedules a repeat of resource evidence already present.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The ledger distinguishes the number of tracked units that saved from the number individually checked for an effect.",
      "id": "R4-F4",
      "location": {
        "file": "docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md",
        "line": 323
      },
      "priority": "P2",
      "requested_correction": "Record the observed recipient counts and single debit for each paladin route. Qualify the per-target effect coverage separately.",
      "requested_evidence": "Reconcile TU-08 against cotw-gameplay.turnSaves and paladinPayment from 141137Z. The retained run suffices.",
      "title": "TU-08 undercounts the targets in both paladin casts",
      "trigger": "Use the acceptance index to plan the remaining paladin expenditure checks."
    },
    {
      "acceptance_ids": [
        "TU-01",
        "TU-36"
      ],
      "actual": "The plan lists three commits whose trees contain dumps. Git shows that 29d08f7d1 contains the same three evidence blobs as 39012ab43, including native-runs.json blob b7129c4504faff36735071e0ee19f03c69d6b97a.",
      "blocking_rationale": "The owner-requested cleanup plan omits a known reachable copy from the inventory used to scope a possible rewrite.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The plan distinguishes commits that introduced dump-bearing blobs from later commits whose trees still contain them.",
      "id": "R4-F5",
      "location": {
        "file": "docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md",
        "line": 226
      },
      "priority": "P2",
      "requested_correction": "Correct the inventory to include 29d08f7d1 and identify the inherited blobs. Keep execution of the historical cleanup subject to the owner's separate decision.",
      "requested_evidence": "A read-only tree/blob comparison for the affected ancestry and an updated plan.",
      "title": "The historical cleanup inventory omits a dump-bearing commit",
      "trigger": "Use the documented commit list to identify historical copies for owner review."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F6",
      "rationale": "The isolated drift case now goes through the same PublishCotw boundary used at startup. Run 141137Z recorded the missing sacred_conduit field, one reduced-compatibility warning, cotw=failed, all four direct actions visible, and zero graph differences in that case."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F7",
      "rationale": "The cited rows now leave rendered tooltip behavior pending, distinguish preview DC 16 from rolled DC 15, assign 15 restored brains to 105226Z and 14 to 115645Z, and separate the 13-second movement sample from the 61.88-second effect lifetime. TU-33 limits its claim to registry abilities and their parents."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F1",
      "rationale": "Normal child release now propagates failure, as the completed-injected case in 140857Z demonstrates. The driver still loses a closed slot's outcome if interrupted before RecordSlotOutcome. The retained cases let the driver finish that interval."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F1",
      "rationale": "Rollback, re-publication and parent swapping use isolated objects. Run 141137Z preserved the live publication handle, its 20 undo actions and the graph. Interruption immediately after the isolated rollback cleared the tracked fixture and reported restored isolation."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R3-F2",
      "rationale": "The recursive dumps were removed, the failed runs and restoration records were retained, and both profiles now show zero conditional DC adjustments. The requested preservation of donor, immunity and modifier evidence is incomplete because the projection discards the values identified in R3-F2."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F3",
      "rationale": "TurnUndead is last in the parameter block. The independent in-memory check confirmed the original positional bindings, case-insensitive on/off/default behavior and rejection of an invalid value."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F4",
      "rationale": "The feat and action descriptions now explain allied-undead inclusion by default and enemy-only targeting with Selective Channel. The two 140857Z cases confirm that the ally rolled only without Selective Channel."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F5",
      "rationale": "The probes judge application from the recorded save and identify a missing desired outcome as incomplete coverage. The focused gate passed the success, failure, exclusion and erroneous-effect cases, and re-evaluated the natural-20 recovery from 115155Z while preserving its original FAIL verdict."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F6",
      "rationale": "Run 141137Z recorded nine expected identities, a readable 533-entry registry and all five supported plain entries. The duplicate substitution produced separate missing and duplicate errors. The missing-registry control returned unreadable. The check does not pin the registry's total size."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261127192607-f909-r04-4ca10a",
  "round": 4,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "A real-time cleric cast spent one channel use, rolled DC 15, and drove the failed skeleton away from the caster. Its effect ended 61.88 seconds after the cast. The intelligent zombie lord recovered on a successful repeat save. CotW casts distinguished Holy Vindicator progression from fighter levels, and the two paladin children spent only their selected pools.",
    "pending_later_phase_work": [
      "Normal feat acquisition, Hospitaler and Empyreal gameplay, independent multiclass source choice, depletion and remaining action-cost cases.",
      "Native DC-bonus and resistance outcomes, specific protections, overlap, turn-based behavior and the remaining installed classification inventory.",
      "Mid-effect save/load, module toggles, respec, pinned actions and wizard regression coverage.",
      "Rendered submenu, tooltip, feat and action icons, followed by final acceptance and owner-review handoff."
    ],
    "remaining_owner_review": [
      "Subjective acceptance of the two icons and their in-game presentation.",
      "Any intentional adaptation for genuinely unresolved creatures, including the documented Skeleton Mage and Lonely Warrior defaults.",
      "Whether to authorize historical cleanup after reviewing the corrected inventory and commit-mapping plan."
    ],
    "scope_reviewed": "The intermediate native-contract-and-first-turn checkpoint under OWNER AMENDMENT 1, covering the four native sources, CotW progression and paladin alternate payment, the first native turn, observer reliability, evidence retention and restoration.",
    "unresolved_questions": [
      "Which creature-specific rules establish the Bloody Bones Beast and dread zombie cyclops priests' intelligent-only recovery behavior?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
