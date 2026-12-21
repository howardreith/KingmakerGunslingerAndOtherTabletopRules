<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r14-review part=1/1 sha256=be697f3ec0a78d740a9d78465bcc4b12b79ce57b484d59a39e65d8dea4b6e629 -->
### Codex GPT-6.3 Astra — review — round 14 — candidate `3e6fbdbe7a`

**Decision:** `ready_for_owner_review` — The candidate satisfies the effective mission and all four owner amendments. The BT19 citation is corrected. Both supported Mounted Combat releases have matching identity checks and native evidence of independent action costs, successful retries and completion of the original real-time movement order. OWNER AMENDMENT 4 permits the unsuccessful turn-based movement control to remain separately documented without claiming successful travel. The handoff observes that limit. All 36 acceptance identifiers have current dispositions, and the focused gate passed on the exact candidate. No blocking findings remain. Mechanical completion and readiness for visual review are supported within the documented scope. Owner approval and release remain open.

#### Findings

None.

#### Prior finding assessments

- **R13-F1** — `fix_verified` — The current BT19 row at planning/BLACK-TENTACLES-ACCEPTANCE.md:642 now correctly attributes combat end to E08 play.json fightEnds and the mode switch 10 ms before expiry to E04 mode-end.json. The retained observations and the LeaveCombat probe support those distinct claims. This also satisfies the citation correction requested in OWNER AMENDMENT 4.

#### Evidence assessment

- **Inspected:** AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, the mission, OWNER AMENDMENTS 1–4, developer report, transcript guide and prior findings ledger.; The complete 224-file feature inventory and 96,760-line supplied diff, with detailed inspection of the 15-file correction and its affected callers.; planning/BLACK-TENTACLES-ACCEPTANCE.md, planning/BLACK-TENTACLES-DECISIONS.md, docs/BLACK-TENTACLES.md and the committed native evidence, including mounted-22-qualification.json, mounted-23-qualification.json and mounted-tooltip.json.; The bt-fix-17 package identity recorded as ZIP SHA-256 45525abad5872e0448dc2a77a3efb243c969e99888112612896233c773372010 and DLL SHA-256 2dd1090f6f51e45c0e3380bc85d9e61514f96db80e4fab7c4e77a3e626fc638f.; Mounted Combat 0.2.23 recorded ZIP SHA-256 acf28d676ed5d5f06bb0543199c1a0854db51ad5ff864b55dbbfa2266f314150 and DLL SHA-256 acbca5698f029d8c1cf4f84e3867a62407f19d3ed642b177d158b7e8f52a7ae4.; Mounted Combat 0.2.22 recorded ZIP SHA-256 6dd334e045c803670584bf00a793e51450bb9ba6a8fd1cb7b19793003ca7702b and DLL SHA-256 ed7b6b3f407c1b92736be8586dfd2726f2a33d6b91b25e49380bc0625357b074.
- **Executed verification:** Verified the snapshot commit, merge base, mission and amendment digests, feature-diff inventory and correction history. The native producer 11351d71d28a9ac1af7c83eac77295b126d2c3e6 differs from the candidate only in documentation and evidence.; Verified the controller's focused gate receipt and log digest. Invoke-KmgGate.ps1 -Filter black-tentacles passed production compilation and 18 of 18 selected checks in 8.7 seconds on 3e6fbdbe7af0c6f98bf74296ff154af789d88161.; Reconciled E58–E60 with the recorded producer, observer, provider identities and session recipes. All 11 sessions and 16 launches recorded verified restoration, completed leases and unchanged protected saves and installation.; Checked E58b and E59b for horse-paid failure, independent rider attack, subsequent paid success and absence of intervening horse melee. The original real-time movement command completed within 0.039 m on 0.2.23 and 0.038 m on 0.2.22.; Checked the separate movement controls, interruption and replacement cases, independent restraints, mode transitions and fresh-process mounted reload. E58f records a successful retry 6.056 game seconds after the saved failure.; Reconciled the current BT01–BT36 dispositions with retained evidence. Inspected recorded native acquisition, combat, pause, persistence, overlap, dismissal, cleanup and restoration results, plus motion samples, stills and icon identities.
- **Source inspection only:** Reviewed optional adapter admission, private method bindings, dispatch argument selection, the single MountEligible assignment and the selective paired-interruption path. Reviewed stale command rejection, exact pair ownership and absent or unknown provider handling.; Reviewed loader profile selection, package and assembly identity enforcement, negative cases, staging protections and restoration guards.; Reviewed spell publication and collision detection, settings failure reporting, ordinary and firearm attack restrictions, escape scheduling, field lifetime, save reconstruction, dismissal integrations and presentation cleanup alongside their native evidence.
- **Required gaps:** none
- **Limitations:** Review was read-only. Native behavior was assessed from committed structured observations. No build, game or installation workflow was rerun.; The foreground transcript was withheld. The supplementary Build-Local and loader safety-suite results could not be independently confirmed from their complete execution logs. The controller's candidate-bound focused gate was available and verified.; Private packages, proprietary assemblies and external published release assets were unavailable for independent rehashing. Their recorded identities were checked against the runtime guards, intake pins and native observations.; A local Git statistics comparison encountered a blocked lazy fetch for a target-only object. The local path comparison showed two unrelated Teleportation files. The supplied feature diff was available in full.; Successful shared-turn travel remains unverified on both Mounted Combat versions. The untouched pre-spell controls also refused movement with WrongActionState and an unprepared horse allocation.; Earlier motion and image samples retain their documented producer identities. The compatibility correction leaves the relevant presentation implementation and assets unchanged.

#### Summary

- **Delivered behavior:** Black Tentacles is mechanically complete within the amended scope and ready for owner visual review. The evidence supports ordinary spell and scroll access, field checks and damage, paid Escape Grapple actions, persistence, overlap, dismissal and cleanup. Both qualified Mounted Combat releases preserve separate rider and mount budgets and complete the queued real-time move after escape. The candidate remains unreleased.
- **Scope reviewed:** Reviewed Phases 0–4 and the Section 12 handoff against BT01–BT36 and OWNER AMENDMENTS 1–4. Adjacent paths included spell-list publication, scroll and vendor access, settings, attack sequences and firearm actions, AI and player escape choices, flight and terrain, field scheduling and overlap, save/load, local and shared dismissal, mounted command admission and interruption, loader compatibility, transactional restoration and presentation evidence.
- **Pending later-phase work:** none
- **Unresolved questions:** Why does Mounted Combat refuse the reachable turn-based movement order even on an untouched shared turn? The recorded controls establish the refusal on both releases and leave successful post-escape travel unverified. They do not establish its cause.
- **Remaining owner review:** Judge in-game motion, visual readability, icons, action-bar presentation and sound.; Decide whether to accept the documented shared-turn movement limitation and proceed with merge or release through the separate owner-controlled process.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 4, sha256 `4482ee9c28ef4940fe86e318788f65c7c215190abe529035ad429356f41c5baa`.

Codex CLI `0.179.0`, thread `01a29868-a2de-7571-9f04-64af9b60e0fe`, duration 526.8s, response sha256 `1ea93676c7dc9e642cdf477c96ba0539f5ce9505ab9f2ce09ba9e74e69f14d3e`, request `kmg-codex-black-tentacles-20261217221020-1171-r14-07d58b`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "3e6fbdbe7af0c6f98bf74296ff154af789d88161",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "ready_for_owner_review",
  "decision_rationale": "The candidate satisfies the effective mission and all four owner amendments. The BT19 citation is corrected. Both supported Mounted Combat releases have matching identity checks and native evidence of independent action costs, successful retries and completion of the original real-time movement order. OWNER AMENDMENT 4 permits the unsuccessful turn-based movement control to remain separately documented without claiming successful travel. The handoff observes that limit. All 36 acceptance identifiers have current dispositions, and the focused gate passed on the exact candidate. No blocking findings remain. Mechanical completion and readiness for visual review are supported within the documented scope. Owner approval and release remain open.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the snapshot commit, merge base, mission and amendment digests, feature-diff inventory and correction history. The native producer 11351d71d28a9ac1af7c83eac77295b126d2c3e6 differs from the candidate only in documentation and evidence.",
      "Verified the controller's focused gate receipt and log digest. Invoke-KmgGate.ps1 -Filter black-tentacles passed production compilation and 18 of 18 selected checks in 8.7 seconds on 3e6fbdbe7af0c6f98bf74296ff154af789d88161.",
      "Reconciled E58\u2013E60 with the recorded producer, observer, provider identities and session recipes. All 11 sessions and 16 launches recorded verified restoration, completed leases and unchanged protected saves and installation.",
      "Checked E58b and E59b for horse-paid failure, independent rider attack, subsequent paid success and absence of intervening horse melee. The original real-time movement command completed within 0.039 m on 0.2.23 and 0.038 m on 0.2.22.",
      "Checked the separate movement controls, interruption and replacement cases, independent restraints, mode transitions and fresh-process mounted reload. E58f records a successful retry 6.056 game seconds after the saved failure.",
      "Reconciled the current BT01\u2013BT36 dispositions with retained evidence. Inspected recorded native acquisition, combat, pause, persistence, overlap, dismissal, cleanup and restoration results, plus motion samples, stills and icon identities."
    ],
    "inspected": [
      "AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, the mission, OWNER AMENDMENTS 1\u20134, developer report, transcript guide and prior findings ledger.",
      "The complete 224-file feature inventory and 96,760-line supplied diff, with detailed inspection of the 15-file correction and its affected callers.",
      "planning/BLACK-TENTACLES-ACCEPTANCE.md, planning/BLACK-TENTACLES-DECISIONS.md, docs/BLACK-TENTACLES.md and the committed native evidence, including mounted-22-qualification.json, mounted-23-qualification.json and mounted-tooltip.json.",
      "The bt-fix-17 package identity recorded as ZIP SHA-256 45525abad5872e0448dc2a77a3efb243c969e99888112612896233c773372010 and DLL SHA-256 2dd1090f6f51e45c0e3380bc85d9e61514f96db80e4fab7c4e77a3e626fc638f.",
      "Mounted Combat 0.2.23 recorded ZIP SHA-256 acf28d676ed5d5f06bb0543199c1a0854db51ad5ff864b55dbbfa2266f314150 and DLL SHA-256 acbca5698f029d8c1cf4f84e3867a62407f19d3ed642b177d158b7e8f52a7ae4.",
      "Mounted Combat 0.2.22 recorded ZIP SHA-256 6dd334e045c803670584bf00a793e51450bb9ba6a8fd1cb7b19793003ca7702b and DLL SHA-256 ed7b6b3f407c1b92736be8586dfd2726f2a33d6b91b25e49380bc0625357b074."
    ],
    "limitations": [
      "Review was read-only. Native behavior was assessed from committed structured observations. No build, game or installation workflow was rerun.",
      "The foreground transcript was withheld. The supplementary Build-Local and loader safety-suite results could not be independently confirmed from their complete execution logs. The controller's candidate-bound focused gate was available and verified.",
      "Private packages, proprietary assemblies and external published release assets were unavailable for independent rehashing. Their recorded identities were checked against the runtime guards, intake pins and native observations.",
      "A local Git statistics comparison encountered a blocked lazy fetch for a target-only object. The local path comparison showed two unrelated Teleportation files. The supplied feature diff was available in full.",
      "Successful shared-turn travel remains unverified on both Mounted Combat versions. The untouched pre-spell controls also refused movement with WrongActionState and an unprepared horse allocation.",
      "Earlier motion and image samples retain their documented producer identities. The compatibility correction leaves the relevant presentation implementation and assets unchanged."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "Reviewed optional adapter admission, private method bindings, dispatch argument selection, the single MountEligible assignment and the selective paired-interruption path. Reviewed stale command rejection, exact pair ownership and absent or unknown provider handling.",
      "Reviewed loader profile selection, package and assembly identity enforcement, negative cases, staging protections and restoration guards.",
      "Reviewed spell publication and collision detection, settings failure reporting, ordinary and firearm attack restrictions, escape scheduling, field lifetime, save reconstruction, dismissal integrations and presentation cleanup alongside their native evidence."
    ]
  },
  "findings": [],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R13-F1",
      "rationale": "The current BT19 row at planning/BLACK-TENTACLES-ACCEPTANCE.md:642 now correctly attributes combat end to E08 play.json fightEnds and the mode switch 10 ms before expiry to E04 mode-end.json. The retained observations and the LeaveCombat probe support those distinct claims. This also satisfies the citation correction requested in OWNER AMENDMENT 4."
    }
  ],
  "request_id": "kmg-codex-black-tentacles-20261217221020-1171-r14-07d58b",
  "round": 14,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "Black Tentacles is mechanically complete within the amended scope and ready for owner visual review. The evidence supports ordinary spell and scroll access, field checks and damage, paid Escape Grapple actions, persistence, overlap, dismissal and cleanup. Both qualified Mounted Combat releases preserve separate rider and mount budgets and complete the queued real-time move after escape. The candidate remains unreleased.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge in-game motion, visual readability, icons, action-bar presentation and sound.",
      "Decide whether to accept the documented shared-turn movement limitation and proceed with merge or release through the separate owner-controlled process."
    ],
    "scope_reviewed": "Reviewed Phases 0\u20134 and the Section 12 handoff against BT01\u2013BT36 and OWNER AMENDMENTS 1\u20134. Adjacent paths included spell-list publication, scroll and vendor access, settings, attack sequences and firearm actions, AI and player escape choices, flight and terrain, field scheduling and overlap, save/load, local and shared dismissal, mounted command admission and interruption, loader compatibility, transactional restoration and presentation evidence.",
    "unresolved_questions": [
      "Why does Mounted Combat refuse the reachable turn-based movement order even on an untouched shared turn? The recorded controls establish the refusal on both releases and leave successful post-escape travel unverified. They do not establish its cause."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
