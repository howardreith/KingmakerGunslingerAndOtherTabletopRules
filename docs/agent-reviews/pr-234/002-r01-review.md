<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s1-register-20261129215442-3664 key=r01-review part=1/1 sha256=363a84b50a4af9f6b6d51b4fb985c56c96ef09bbc2706e4f35adb2a28e06c244 -->
### Codex GPT-6.2 Astra — review — round 1 — candidate `ddb5bf2654`

**Decision:** `changes_required` — The register has the required inventory counts and the focused gate passed. Several rows give readers the wrong release, diagnosis, owner decision, or scope of native verification. The REP-01 follow-up and two inherited DEF-01 residuals are missing.

## Continuation for Codex

Correct the affected register rows against the cited release, investigation, and owner records. Preserve the accepted repairs and identify the remaining evidence questions precisely. Supply a reviewable comparison against the original epic for the aliases and BUFF assignments, then repeat the required documentation checks and focused gate on the corrected commit. This child covers documentation and its verification. Product repairs, game sessions, provider acquisition, and the published-byte smoke belong to separately selected work.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — RISK-03 assigns both persistence repairs to the wrong release
- Location: `planning/GUNSLINGER-REMEDIATION-STATUS.md:52`; acceptance: A2, A3
- Trigger: Look up the earliest release containing the Controlled Rage and Brown-Fur repairs.
- Expected: The first containing release for both persistence repairs is v0.0.195.
- Actual: RISK-03 names v0.0.194 for A1 and A2. PR #198 and PR #200 both merged after that tag. The Sprint 6 disposition and v0.0.195 release notes identify both repairs in v0.0.195.
- Why it blocks / does not: A reader using the register to select a version for malformed-save handling would choose a release that lacks both repairs.
- Requested correction: Correct RISK-03's release. In the verification entries, distinguish the A1/A2 development runs from the published v0.0.195 checks that actually ran for RISK-02 and LIM-01.
- Requested evidence: Show tag containment for 1c6d038c8 and 5d3bcdfea and cite the v0.0.195 publication record for the two public-package sessions.

**R1-F2** · P1 · required_gap · blocks readiness — REP-01 omits the reporter's v0.0.193 follow-up and v0.0.194 repair
- Location: `planning/GUNSLINGER-REMEDIATION-STATUS.md:28`; acceptance: A2, A3, A5
- Trigger: Trace the empty Summon Monster I report after the first spear and tooltip release.
- Expected: The register preserves PR #195's accepted donor-profile and tooltip scope and links the subsequent, separately released compatibility repair.
- Actual: REP-01 stops at PR #195 and makes recurrence a future intake condition. The reporter already confirmed that tooltips worked in v0.0.193 while Summon Monster I still lacked choices. PR #199 repaired the evidenced Bag of Tricks No Item Weight interaction, and its public v0.0.194 session passed 6/6.
- Why it blocks / does not: The current incident history omits the follow-up that explains why updating to v0.0.193 could leave one reported symptom in place.
- Requested correction: Give the additional weight-getter finding a stable additive ID linked from REP-01. Record its trigger, merge, first release, and bounded verification. Preserve the uncertainty about the original 43-mod installation.
- Requested evidence: Use section 2 of planning/BAG-OF-TRICKS-NO-ITEM-WEIGHT-MISSION.md, PR #199 at 8f36604fb6, and the v0.0.194 section of docs/BUILD-AND-RELEASE.md.

**R1-F3** · P2 · defect · blocks readiness — REP-02 describes a diagnostic correction as a change to damage consumption
- Location: `planning/GUNSLINGER-REMEDIATION-STATUS.md:29`; acceptance: A2, A3
- Trigger: Determine what PR #179 changed when the intermittent critical assertion was investigated.
- Expected: REP-02 is classified as a corrected diagnostic, with the observed deed behavior and the remaining real-route gaps recorded separately.
- Actual: The row says “Released repair” and “Reworked damage-consumption contract.” The accepted investigation attributes the split to uncontrolled attack outcomes and an invalid hit-point-loss comparison. PR #179 changed the diagnostic and its fixture. Gameplay stayed the same.
- Why it blocks / does not: The register would make a diagnostic correction part of the deed's gameplay change history.
- Requested correction: Name the faulty comparison, classify the change as a diagnostic correction, and qualify v0.0.192 as the first release containing that diagnostic.
- Requested evidence: Match the row to “The repair (diagnostic only)” in docs/GUNSLINGER-UP-CLOSE-AND-DEADLY-DAMAGE.md and the S4 T2 closure entry.

**R1-F4** · P2 · defect · blocks readiness — NEW-11 treats the released controller-learning policy as undecided
- Location: `planning/GUNSLINGER-REMEDIATION-STATUS.md:117`; acceptance: A2, A4, A5
- Trigger: Use NEW-11 to decide whether the default-hidden assertion reflects owner intent.
- Expected: The owner column records the existing visibility decision. The open question is why this particular hidden-list call returned one original row.
- Actual: NEW-11 marks current policy pending and assigns verification of owner intent to Sprint 3. The November 12 decision and v0.0.184 release already specify default hiding on recognized learning routes and ordinary rows when revealed. The withdrawn disclosure was the header. The filtering code also has explicit preservation conditions.
- Why it blocks / does not: The proposed next action reopens a settled choice and gives a future investigator the wrong basis for judging the failing assertion.
- Requested correction: Cite the owner decision and redirect diagnostic intake to the filtering condition and fixture expectation. Preserve both matched failures and the distinction between the rendered revealed list and the hidden seam call.
- Requested evidence: Compare planning/hide-original-summon-elemental/STATUS.md under “Scope and owner decisions,” docs/RELEASE-NOTES-0.0.184.md, and StandaloneElementalDiscovery.FilterLearningSpells with the cited observer predicate.

**R1-F5** · P2 · required_gap · blocks readiness — DEF-01 drops two explicitly retained follow-ups
- Location: `planning/GUNSLINGER-REMEDIATION-STATUS.md:17`; acceptance: A4, A5
- Trigger: Follow the current register from the accepted grit UI recipient repair to its remaining issues.
- Expected: The accepted startup repair stays closed while its conditional description risk and separate UI policy question remain traceable.
- Actual: The DEF-01 row closes the recipient repair and points to REP-01. It drops the three hidden helpers whose description getter can still throw under null resolution and the unresolved indicator policy for deeds that require grit without spending it. The linked buff investigation explicitly carries both forward. REP-01 concerns a different startup report.
- Why it blocks / does not: Two inherited issues lose their current disposition, owner or workstream, and reopening condition.
- Requested correction: Restore both follow-ups with linked dispositions and conditional next actions. Distinguish the controlled null-getter evidence from an observed failure in another consumer. Keep the grit indicator choice with the owner and correct the reporter cross-reference.
- Requested evidence: Trace the entries to the closing paragraph of docs/GUNSLINGER-EFFECT-FREE-BUFF-LINKS.md, the limits in docs/GUNSLINGER-GRIT-UI-RECIPIENT-REPAIR.md, and the corresponding KNOWN-ISSUES.md entries.

**R1-F6** · P2 · required_gap · blocks readiness — VER-02 omits the accepted swallow-preservation repair
- Location: `planning/GUNSLINGER-REMEDIATION-STATUS.md:100`; acceptance: A2, A3, A4, A5
- Trigger: Determine which save-time effects v0.0.195 repaired and which need an additional fixture.
- Expected: VER-02 distinguishes the C2a hold repair, both C3a repairs, and the remaining fixture questions.
- Actual: VER-02 credits C2a for hold preservation and C3a for inside-death cleanup. The accepted C3a D2 outcome is missing. A permitted save preserved an active swallow or engulf and continued its damage schedule in a constructed fixture. Ordinary reachability remained unresolved, and a fresh load intentionally reset the relationship.
- Why it blocks / does not: The row loses a released persistence repair and the evidence boundary needed to select future lifecycle work.
- Requested correction: Add the C3a D2 outcome and its constructed-fixture limit. Keep ordinary D2 reachability distinct from the G5 party-exit question. For G5, identify the required disposable, product-only-loadable save with an unrestricted, unscripted exit to another local area.
- Requested evidence: Use section 8 of docs/GUNSLINGER-SPRINT6-C3A-SWALLOW-ENGULF.md, the v0.0.195 release notes, and section 6 of the C2 multilink terminal-cleanup record.

**R1-F7** · P2 · required_gap · blocks readiness — REP-04 loses an expressly retained Sprint 7 limitation
- Location: `planning/GUNSLINGER-REMEDIATION-STATUS.md:31`; acceptance: A3, A4
- Trigger: Use the Ghaele row to determine which lighting conditions were verified on released bytes.
- Expected: The current disposition distinguishes released interior observations, candidate outdoor evidence, and the unexecuted released outdoor case.
- Actual: REP-04 retains the unattributed October incident but omits the released outdoor/bright case. Its next action allows only recovery of the October evidence or a current reproduction. Sprint 7 owner amendment 2 explicitly retained the outdoor/bright limitation because the released package lacked an admitted fixture for it.
- Why it blocks / does not: A reader cannot recover the owner's accepted verification boundary from the primary row.
- Requested correction: Restore the lighting and package boundary, its owner decision, and the condition for revisiting it if a suitable released-package fixture becomes available and the work is selected.
- Requested evidence: Cite the amendment 2 disposition and “Released-baseline boundary” in section 4.1 of docs/GUNSLINGER-SPRINT7-RECORD.md.

**R1-F8** · P2 · defect · blocks readiness — DEF-05 counts assertions as casts
- Location: `planning/GUNSLINGER-REMEDIATION-STATUS.md:21`; acceptance: A2, A3
- Trigger: Read the verification column to estimate how many summon cases were exercised.
- Expected: The register states the number of assertions and cases using the units in the producing record.
- Actual: DEF-05 reports “15/15 casts.” Session 20261119T201938Z passed 15 assertions across nine cases, including a cancellation that summoned nothing.
- Why it blocks / does not: The row overstates the number of native casts used to qualify the repair.
- Requested correction: Describe the census and the nine-case cast session separately, with 15/15 as the assertion result.
- Requested evidence: Check the session summary at docs/EXPANDED-SUMMONING-INHERITED-TEMPLATES.md line 888.

**R1-F9** · P2 · defect · blocks readiness — POL-06 omits the equal-preparation exception
- Location: `planning/GUNSLINGER-REMEDIATION-STATUS.md:44`; acceptance: A2, A3
- Trigger: Open a conversion popup when the caster has two equal prepared copies.
- Expected: The row promises one debit of an equal preparation in the correct book and states when the exact source slot was verified.
- Actual: POL-06 says the projection “debits the prepared slot once.” Exact debit of the slot whose popup was opened was established only with one equal prepared copy. With two equal preparations, the native spend was observed to take the other slot.
- Why it blocks / does not: The summary implies a slot-identity guarantee that an accepted native case contradicts.
- Requested correction: Restore the unique-copy qualification and the accepted native behavior for equal preparations.
- Requested evidence: Use “The debit contract, as established” in docs/EXPANDED-SUMMONING-COTW-CONVERSION-SEMANTICS.md, including session 20261120T030023Z.

**R1-F10** · P2 · required_gap · blocks readiness — RISK-07 conflates missing current evidence with historical provider coverage
- Location: `planning/GUNSLINGER-REMEDIATION-STATUS.md:56`; acceptance: A2, A3, A4
- Trigger: Plan the conditional provider-present Suggestion investigation.
- Expected: The current effect-link read remains blocked, with its missing input identified and earlier lifecycle evidence attributed to its own artifacts.
- Actual: RISK-07 groups the provider-present final-blueprint read and lifecycle as uninspected and requests a provider “with exact version.” Sprint 32 recorded provider-present casts and lifecycle observations on earlier artifacts. The repository profile already identifies CowWithHat 1.4.5 and its Call of the Wild dependency.
- Why it blocks / does not: The wording discards applicable historical evidence and leaves intake to rediscover the supported provider pair.
- Requested correction: Scope the missing observation to the current final links and any selected follow-up on that candidate. Link the pinned gunslinger-cowwithhat-suggestion profile and briefly identify the historical coverage.
- Requested evidence: Compare compatibility/profiles.json, the RISK-07 section of the effect-link record, and the provider-transition evidence in planning/SPRINT32-STATUS.md.

**R1-F11** · P2 · required_gap · blocks readiness — The BUFF table loses route-specific evidence limits
- Location: `planning/GUNSLINGER-REMEDIATION-STATUS.md:134`; acceptance: A1, A3
- Trigger: Use the child table to select a real-trigger or expiry case for follow-up.
- Expected: Individual child entries distinguish baseline direct application, real-trigger coverage, and elapsed-time coverage.
- Actual: BUFF-10 omits that the published v0.0.191 baseline used direct application and never ran Steady Aim's real trigger. The later consumption failure and musket repair were observed on development builds. The spear child rows also list direct timed application without crediting the separate combat scenario that exercised the five named effects through their triggers.
- Why it blocks / does not: The child table obscures which activation and timing comparisons already exist, affecting the selection of remaining cases.
- Requested correction: Identify BUFF-10's baseline and development routes explicitly. Credit the named-spear combat checks while retaining the missing post-trigger expiry and reuse cases.
- Requested evidence: Compare the four baseline exceptions in docs/GUNSLINGER-EFFECT-FREE-BUFF-LINKS.md with the separate combatScenario and timedBuffs entries in reports/boughkeeper-buff-icon/NATIVE-UI-CHECK.json.

**R1-F12** · P2 · evidence_gap · blocks readiness — The original-appendix comparison has no reviewable evidence
- Location: `planning/GUNSLINGER-REMEDIATION-STATUS.md:70`; acceptance: A1, A6
- Trigger: Verify the claimed original mappings beyond the count and spelling of the IDs.
- Expected: The final review can verify the alias and child mappings against the identified original source.
- Actual: The source DOCX is identified by digest. The developer report claims an external check-register.py comparison, but the supplied transcript points only to the feature-settings gate. The snapshot supports row counts, uniqueness, and many individual mappings. It lacks the original appendix extract or recorded comparison needed to verify every alias and BUFF assignment.
- Why it blocks / does not: A complete set of numbered rows can still contain a misassigned alias or child. The required source-backed comparison cannot be confirmed from the review packet.
- Requested correction: Supply concise comparison evidence with the corrected candidate through the review workflow.
- Requested evidence: Provide the candidate and epic identities plus actual comparison output for the expected and actual ID-to-alias and BUFF-to-identity mappings, or a small inspectable source extract sufficient to repeat it.

#### Evidence assessment

- **Inspected:** The governing child mission, developer report, supplied evidence, empty prior-findings ledger, repository instructions, and full feature diff.; The launch register and KNOWN-ISSUES.md, release notes and publication records through v0.0.198, and the accepted Sprint 4 through Sprint 7 records.; The relevant settings and console-learning source, buff coverage ledgers, provider profile, reporter follow-up, and individual diagnostic and lifecycle records.
- **Executed verification:** The controller receipt and matching SHA-256 log confirm the focused feature-settings gate on ddb5bf26549e48974b4521a89bbe784f1457a00d. Production compiled and all 14 selected tests passed in a 60.5-second gate.; Independently confirmed the candidate and parent, the two-file diff, and a clean git diff --check.; Counted one row for each of the 50 expected primary IDs, 11 additive IDs, and 22 BUFF IDs. Resolved all 101 reference definitions against local Git objects and checked the cited headings and source-line targets.; Compared the merge and release entries against local tag targets and master history. Both RISK-03 merges first occur in v0.0.195. PR #199 first occurs in v0.0.194.
- **Source inspection only:** POL-03's refusal message and the placement of the successful-load diagnostic were checked in FeatureModuleSettingsStore and ModContext. The focused tests cover rejection and migration-write preservation.; Gameplay, native UI, persistence, and published-package behavior described in the findings derive from the named producing records. The v0.0.198 published-byte native smoke remains unexecuted.
- **Required gaps:** Correct the release and diagnosis discrepancies, restore omitted findings and accepted evidence limits, and distinguish existing owner policy from open diagnostic questions.; Provide candidate-bound evidence for the comparison of original aliases and child identities with Appendices A and B.
- **Limitations:** The foreground transcript supplies the focused-gate receipt. The original epic DOCX and the reported check-register.py comparison output are outside the supplied review materials.; Native sessions and owner observations were assessed from their historical records. This review used read-only snapshot checks.

#### Summary

- **Delivered behavior:** The two-document change establishes current navigation, contains all 50 primary rows, and distinguishes the POL-03 refusal from its missing recovery diagnostic. It preserves the five Sprint 7 acceptances, the v0.0.198 release, and the separate unexecuted published-byte smoke.
- **Scope reviewed:** Final child A register reconciliation against A1–A6 at the fixed candidate. Child B's native-prerequisite implementation is independently scoped.
- **Pending later-phase work:** none
- **Unresolved questions:** The filtering condition responsible for the NEW-11 hidden row remains unclassified.; The historical incident inputs and selected legacy or provider fixtures remain open on the conditions recorded for their respective product workstreams.
- **Remaining owner review:** After correction and independent review, judge the register and decide whether to merge draft PR #234.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22a67-0050-7780-a24a-407231b0074d`, duration 973.1s, response sha256 `1b942a01de559ee282d96385529083572c477449f023a35a09f0204e20f1e7c1`, request `kmg-codex-tabletop-followup-s1-register-20261129215442-3664-r01-76ceb6`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "ddb5bf26549e48974b4521a89bbe784f1457a00d",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The register has the required inventory counts and the focused gate passed. Several rows give readers the wrong release, diagnosis, owner decision, or scope of native verification. The REP-01 follow-up and two inherited DEF-01 residuals are missing.\n\n## Continuation for Codex\n\nCorrect the affected register rows against the cited release, investigation, and owner records. Preserve the accepted repairs and identify the remaining evidence questions precisely. Supply a reviewable comparison against the original epic for the aliases and BUFF assignments, then repeat the required documentation checks and focused gate on the corrected commit. This child covers documentation and its verification. Product repairs, game sessions, provider acquisition, and the published-byte smoke belong to separately selected work.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt and matching SHA-256 log confirm the focused feature-settings gate on ddb5bf26549e48974b4521a89bbe784f1457a00d. Production compiled and all 14 selected tests passed in a 60.5-second gate.",
      "Independently confirmed the candidate and parent, the two-file diff, and a clean git diff --check.",
      "Counted one row for each of the 50 expected primary IDs, 11 additive IDs, and 22 BUFF IDs. Resolved all 101 reference definitions against local Git objects and checked the cited headings and source-line targets.",
      "Compared the merge and release entries against local tag targets and master history. Both RISK-03 merges first occur in v0.0.195. PR #199 first occurs in v0.0.194."
    ],
    "inspected": [
      "The governing child mission, developer report, supplied evidence, empty prior-findings ledger, repository instructions, and full feature diff.",
      "The launch register and KNOWN-ISSUES.md, release notes and publication records through v0.0.198, and the accepted Sprint 4 through Sprint 7 records.",
      "The relevant settings and console-learning source, buff coverage ledgers, provider profile, reporter follow-up, and individual diagnostic and lifecycle records."
    ],
    "limitations": [
      "The foreground transcript supplies the focused-gate receipt. The original epic DOCX and the reported check-register.py comparison output are outside the supplied review materials.",
      "Native sessions and owner observations were assessed from their historical records. This review used read-only snapshot checks."
    ],
    "required_gaps": [
      "Correct the release and diagnosis discrepancies, restore omitted findings and accepted evidence limits, and distinguish existing owner policy from open diagnostic questions.",
      "Provide candidate-bound evidence for the comparison of original aliases and child identities with Appendices A and B."
    ],
    "source_inspection_only": [
      "POL-03's refusal message and the placement of the successful-load diagnostic were checked in FeatureModuleSettingsStore and ModContext. The focused tests cover rejection and migration-write preservation.",
      "Gameplay, native UI, persistence, and published-package behavior described in the findings derive from the named producing records. The v0.0.198 published-byte native smoke remains unexecuted."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "A2",
        "A3"
      ],
      "actual": "RISK-03 names v0.0.194 for A1 and A2. PR #198 and PR #200 both merged after that tag. The Sprint 6 disposition and v0.0.195 release notes identify both repairs in v0.0.195.",
      "blocking_rationale": "A reader using the register to select a version for malformed-save handling would choose a release that lacks both repairs.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The first containing release for both persistence repairs is v0.0.195.",
      "id": "R1-F1",
      "location": {
        "file": "planning/GUNSLINGER-REMEDIATION-STATUS.md",
        "line": 52
      },
      "priority": "P1",
      "requested_correction": "Correct RISK-03's release. In the verification entries, distinguish the A1/A2 development runs from the published v0.0.195 checks that actually ran for RISK-02 and LIM-01.",
      "requested_evidence": "Show tag containment for 1c6d038c8 and 5d3bcdfea and cite the v0.0.195 publication record for the two public-package sessions.",
      "title": "RISK-03 assigns both persistence repairs to the wrong release",
      "trigger": "Look up the earliest release containing the Controlled Rage and Brown-Fur repairs."
    },
    {
      "acceptance_ids": [
        "A2",
        "A3",
        "A5"
      ],
      "actual": "REP-01 stops at PR #195 and makes recurrence a future intake condition. The reporter already confirmed that tooltips worked in v0.0.193 while Summon Monster I still lacked choices. PR #199 repaired the evidenced Bag of Tricks No Item Weight interaction, and its public v0.0.194 session passed 6/6.",
      "blocking_rationale": "The current incident history omits the follow-up that explains why updating to v0.0.193 could leave one reported symptom in place.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The register preserves PR #195's accepted donor-profile and tooltip scope and links the subsequent, separately released compatibility repair.",
      "id": "R1-F2",
      "location": {
        "file": "planning/GUNSLINGER-REMEDIATION-STATUS.md",
        "line": 28
      },
      "priority": "P1",
      "requested_correction": "Give the additional weight-getter finding a stable additive ID linked from REP-01. Record its trigger, merge, first release, and bounded verification. Preserve the uncertainty about the original 43-mod installation.",
      "requested_evidence": "Use section 2 of planning/BAG-OF-TRICKS-NO-ITEM-WEIGHT-MISSION.md, PR #199 at 8f36604fb6, and the v0.0.194 section of docs/BUILD-AND-RELEASE.md.",
      "title": "REP-01 omits the reporter's v0.0.193 follow-up and v0.0.194 repair",
      "trigger": "Trace the empty Summon Monster I report after the first spear and tooltip release."
    },
    {
      "acceptance_ids": [
        "A2",
        "A3"
      ],
      "actual": "The row says \u201cReleased repair\u201d and \u201cReworked damage-consumption contract.\u201d The accepted investigation attributes the split to uncontrolled attack outcomes and an invalid hit-point-loss comparison. PR #179 changed the diagnostic and its fixture. Gameplay stayed the same.",
      "blocking_rationale": "The register would make a diagnostic correction part of the deed's gameplay change history.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "REP-02 is classified as a corrected diagnostic, with the observed deed behavior and the remaining real-route gaps recorded separately.",
      "id": "R1-F3",
      "location": {
        "file": "planning/GUNSLINGER-REMEDIATION-STATUS.md",
        "line": 29
      },
      "priority": "P2",
      "requested_correction": "Name the faulty comparison, classify the change as a diagnostic correction, and qualify v0.0.192 as the first release containing that diagnostic.",
      "requested_evidence": "Match the row to \u201cThe repair (diagnostic only)\u201d in docs/GUNSLINGER-UP-CLOSE-AND-DEADLY-DAMAGE.md and the S4 T2 closure entry.",
      "title": "REP-02 describes a diagnostic correction as a change to damage consumption",
      "trigger": "Determine what PR #179 changed when the intermittent critical assertion was investigated."
    },
    {
      "acceptance_ids": [
        "A2",
        "A4",
        "A5"
      ],
      "actual": "NEW-11 marks current policy pending and assigns verification of owner intent to Sprint 3. The November 12 decision and v0.0.184 release already specify default hiding on recognized learning routes and ordinary rows when revealed. The withdrawn disclosure was the header. The filtering code also has explicit preservation conditions.",
      "blocking_rationale": "The proposed next action reopens a settled choice and gives a future investigator the wrong basis for judging the failing assertion.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The owner column records the existing visibility decision. The open question is why this particular hidden-list call returned one original row.",
      "id": "R1-F4",
      "location": {
        "file": "planning/GUNSLINGER-REMEDIATION-STATUS.md",
        "line": 117
      },
      "priority": "P2",
      "requested_correction": "Cite the owner decision and redirect diagnostic intake to the filtering condition and fixture expectation. Preserve both matched failures and the distinction between the rendered revealed list and the hidden seam call.",
      "requested_evidence": "Compare planning/hide-original-summon-elemental/STATUS.md under \u201cScope and owner decisions,\u201d docs/RELEASE-NOTES-0.0.184.md, and StandaloneElementalDiscovery.FilterLearningSpells with the cited observer predicate.",
      "title": "NEW-11 treats the released controller-learning policy as undecided",
      "trigger": "Use NEW-11 to decide whether the default-hidden assertion reflects owner intent."
    },
    {
      "acceptance_ids": [
        "A4",
        "A5"
      ],
      "actual": "The DEF-01 row closes the recipient repair and points to REP-01. It drops the three hidden helpers whose description getter can still throw under null resolution and the unresolved indicator policy for deeds that require grit without spending it. The linked buff investigation explicitly carries both forward. REP-01 concerns a different startup report.",
      "blocking_rationale": "Two inherited issues lose their current disposition, owner or workstream, and reopening condition.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The accepted startup repair stays closed while its conditional description risk and separate UI policy question remain traceable.",
      "id": "R1-F5",
      "location": {
        "file": "planning/GUNSLINGER-REMEDIATION-STATUS.md",
        "line": 17
      },
      "priority": "P2",
      "requested_correction": "Restore both follow-ups with linked dispositions and conditional next actions. Distinguish the controlled null-getter evidence from an observed failure in another consumer. Keep the grit indicator choice with the owner and correct the reporter cross-reference.",
      "requested_evidence": "Trace the entries to the closing paragraph of docs/GUNSLINGER-EFFECT-FREE-BUFF-LINKS.md, the limits in docs/GUNSLINGER-GRIT-UI-RECIPIENT-REPAIR.md, and the corresponding KNOWN-ISSUES.md entries.",
      "title": "DEF-01 drops two explicitly retained follow-ups",
      "trigger": "Follow the current register from the accepted grit UI recipient repair to its remaining issues."
    },
    {
      "acceptance_ids": [
        "A2",
        "A3",
        "A4",
        "A5"
      ],
      "actual": "VER-02 credits C2a for hold preservation and C3a for inside-death cleanup. The accepted C3a D2 outcome is missing. A permitted save preserved an active swallow or engulf and continued its damage schedule in a constructed fixture. Ordinary reachability remained unresolved, and a fresh load intentionally reset the relationship.",
      "blocking_rationale": "The row loses a released persistence repair and the evidence boundary needed to select future lifecycle work.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "VER-02 distinguishes the C2a hold repair, both C3a repairs, and the remaining fixture questions.",
      "id": "R1-F6",
      "location": {
        "file": "planning/GUNSLINGER-REMEDIATION-STATUS.md",
        "line": 100
      },
      "priority": "P2",
      "requested_correction": "Add the C3a D2 outcome and its constructed-fixture limit. Keep ordinary D2 reachability distinct from the G5 party-exit question. For G5, identify the required disposable, product-only-loadable save with an unrestricted, unscripted exit to another local area.",
      "requested_evidence": "Use section 8 of docs/GUNSLINGER-SPRINT6-C3A-SWALLOW-ENGULF.md, the v0.0.195 release notes, and section 6 of the C2 multilink terminal-cleanup record.",
      "title": "VER-02 omits the accepted swallow-preservation repair",
      "trigger": "Determine which save-time effects v0.0.195 repaired and which need an additional fixture."
    },
    {
      "acceptance_ids": [
        "A3",
        "A4"
      ],
      "actual": "REP-04 retains the unattributed October incident but omits the released outdoor/bright case. Its next action allows only recovery of the October evidence or a current reproduction. Sprint 7 owner amendment 2 explicitly retained the outdoor/bright limitation because the released package lacked an admitted fixture for it.",
      "blocking_rationale": "A reader cannot recover the owner's accepted verification boundary from the primary row.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The current disposition distinguishes released interior observations, candidate outdoor evidence, and the unexecuted released outdoor case.",
      "id": "R1-F7",
      "location": {
        "file": "planning/GUNSLINGER-REMEDIATION-STATUS.md",
        "line": 31
      },
      "priority": "P2",
      "requested_correction": "Restore the lighting and package boundary, its owner decision, and the condition for revisiting it if a suitable released-package fixture becomes available and the work is selected.",
      "requested_evidence": "Cite the amendment 2 disposition and \u201cReleased-baseline boundary\u201d in section 4.1 of docs/GUNSLINGER-SPRINT7-RECORD.md.",
      "title": "REP-04 loses an expressly retained Sprint 7 limitation",
      "trigger": "Use the Ghaele row to determine which lighting conditions were verified on released bytes."
    },
    {
      "acceptance_ids": [
        "A2",
        "A3"
      ],
      "actual": "DEF-05 reports \u201c15/15 casts.\u201d Session 20261119T201938Z passed 15 assertions across nine cases, including a cancellation that summoned nothing.",
      "blocking_rationale": "The row overstates the number of native casts used to qualify the repair.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The register states the number of assertions and cases using the units in the producing record.",
      "id": "R1-F8",
      "location": {
        "file": "planning/GUNSLINGER-REMEDIATION-STATUS.md",
        "line": 21
      },
      "priority": "P2",
      "requested_correction": "Describe the census and the nine-case cast session separately, with 15/15 as the assertion result.",
      "requested_evidence": "Check the session summary at docs/EXPANDED-SUMMONING-INHERITED-TEMPLATES.md line 888.",
      "title": "DEF-05 counts assertions as casts",
      "trigger": "Read the verification column to estimate how many summon cases were exercised."
    },
    {
      "acceptance_ids": [
        "A2",
        "A3"
      ],
      "actual": "POL-06 says the projection \u201cdebits the prepared slot once.\u201d Exact debit of the slot whose popup was opened was established only with one equal prepared copy. With two equal preparations, the native spend was observed to take the other slot.",
      "blocking_rationale": "The summary implies a slot-identity guarantee that an accepted native case contradicts.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The row promises one debit of an equal preparation in the correct book and states when the exact source slot was verified.",
      "id": "R1-F9",
      "location": {
        "file": "planning/GUNSLINGER-REMEDIATION-STATUS.md",
        "line": 44
      },
      "priority": "P2",
      "requested_correction": "Restore the unique-copy qualification and the accepted native behavior for equal preparations.",
      "requested_evidence": "Use \u201cThe debit contract, as established\u201d in docs/EXPANDED-SUMMONING-COTW-CONVERSION-SEMANTICS.md, including session 20261120T030023Z.",
      "title": "POL-06 omits the equal-preparation exception",
      "trigger": "Open a conversion popup when the caster has two equal prepared copies."
    },
    {
      "acceptance_ids": [
        "A2",
        "A3",
        "A4"
      ],
      "actual": "RISK-07 groups the provider-present final-blueprint read and lifecycle as uninspected and requests a provider \u201cwith exact version.\u201d Sprint 32 recorded provider-present casts and lifecycle observations on earlier artifacts. The repository profile already identifies CowWithHat 1.4.5 and its Call of the Wild dependency.",
      "blocking_rationale": "The wording discards applicable historical evidence and leaves intake to rediscover the supported provider pair.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The current effect-link read remains blocked, with its missing input identified and earlier lifecycle evidence attributed to its own artifacts.",
      "id": "R1-F10",
      "location": {
        "file": "planning/GUNSLINGER-REMEDIATION-STATUS.md",
        "line": 56
      },
      "priority": "P2",
      "requested_correction": "Scope the missing observation to the current final links and any selected follow-up on that candidate. Link the pinned gunslinger-cowwithhat-suggestion profile and briefly identify the historical coverage.",
      "requested_evidence": "Compare compatibility/profiles.json, the RISK-07 section of the effect-link record, and the provider-transition evidence in planning/SPRINT32-STATUS.md.",
      "title": "RISK-07 conflates missing current evidence with historical provider coverage",
      "trigger": "Plan the conditional provider-present Suggestion investigation."
    },
    {
      "acceptance_ids": [
        "A1",
        "A3"
      ],
      "actual": "BUFF-10 omits that the published v0.0.191 baseline used direct application and never ran Steady Aim's real trigger. The later consumption failure and musket repair were observed on development builds. The spear child rows also list direct timed application without crediting the separate combat scenario that exercised the five named effects through their triggers.",
      "blocking_rationale": "The child table obscures which activation and timing comparisons already exist, affecting the selection of remaining cases.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Individual child entries distinguish baseline direct application, real-trigger coverage, and elapsed-time coverage.",
      "id": "R1-F11",
      "location": {
        "file": "planning/GUNSLINGER-REMEDIATION-STATUS.md",
        "line": 134
      },
      "priority": "P2",
      "requested_correction": "Identify BUFF-10's baseline and development routes explicitly. Credit the named-spear combat checks while retaining the missing post-trigger expiry and reuse cases.",
      "requested_evidence": "Compare the four baseline exceptions in docs/GUNSLINGER-EFFECT-FREE-BUFF-LINKS.md with the separate combatScenario and timedBuffs entries in reports/boughkeeper-buff-icon/NATIVE-UI-CHECK.json.",
      "title": "The BUFF table loses route-specific evidence limits",
      "trigger": "Use the child table to select a real-trigger or expiry case for follow-up."
    },
    {
      "acceptance_ids": [
        "A1",
        "A6"
      ],
      "actual": "The source DOCX is identified by digest. The developer report claims an external check-register.py comparison, but the supplied transcript points only to the feature-settings gate. The snapshot supports row counts, uniqueness, and many individual mappings. It lacks the original appendix extract or recorded comparison needed to verify every alias and BUFF assignment.",
      "blocking_rationale": "A complete set of numbered rows can still contain a misassigned alias or child. The required source-backed comparison cannot be confirmed from the review packet.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The final review can verify the alias and child mappings against the identified original source.",
      "id": "R1-F12",
      "location": {
        "file": "planning/GUNSLINGER-REMEDIATION-STATUS.md",
        "line": 70
      },
      "priority": "P2",
      "requested_correction": "Supply concise comparison evidence with the corrected candidate through the review workflow.",
      "requested_evidence": "Provide the candidate and epic identities plus actual comparison output for the expected and actual ID-to-alias and BUFF-to-identity mappings, or a small inspectable source extract sufficient to repeat it.",
      "title": "The original-appendix comparison has no reviewable evidence",
      "trigger": "Verify the claimed original mappings beyond the count and spelling of the IDs."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-tabletop-followup-s1-register-20261129215442-3664-r01-76ceb6",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The two-document change establishes current navigation, contains all 50 primary rows, and distinguishes the POL-03 refusal from its missing recovery diagnostic. It preserves the five Sprint 7 acceptances, the v0.0.198 release, and the separate unexecuted published-byte smoke.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "After correction and independent review, judge the register and decide whether to merge draft PR #234."
    ],
    "scope_reviewed": "Final child A register reconciliation against A1\u2013A6 at the fixed candidate. Child B's native-prerequisite implementation is independently scoped.",
    "unresolved_questions": [
      "The filtering condition responsible for the NEW-11 hidden row remains unclassified.",
      "The historical incident inputs and selected legacy or provider fixtures remain open on the conditions recorded for their respective product workstreams."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
