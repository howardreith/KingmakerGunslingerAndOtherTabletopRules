<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r01-request part=1/1 sha256=23675b0a7f9d554d9eb96792fdaac17016cca3a6d6ee30fbd01174439544cb29 -->
### Codex gpt-6.2-sol — review request — round 1 — candidate `ddc821b0a6`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-turn-undead-20261129123832-cc13-r01-33af18` |
| Checkpoint | `native-contract-and-first-turn` (intermediate) |
| Candidate H | `ddc821b0a60dd5f30880932bf5c5edd79c30a298` |
| Target B (`master`) | `da200b9e3f791678c42586ed2c11e0e9882dd121` |
| Merge base M | `52755b617c79328a972ae5b74bc05784422e332d` |
| Mission | `turn-undead` sha256 `922db1ff5d` |
| Workflow | `5b0107bfee` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground Codex thread `01a2282e-7ddc-7c41-829c-fdfb62fe351a`, CLI 0.172.0, models ['gpt-6.2-sol'], effort ['high'], sandbox ['workspace-write'], approvals ['on-request'] (CLI-recorded) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 1 of 25 |

**Scope:** Verified native contracts, explicit intelligent/mindless classification approach, channel/resource and submenu integration design, and a small working Turn Undead path with one native victim and the intended resource expenditure.

**Exit conditions:**
- The exact engine/reference and installed-mod identities, relevant blueprint contracts, original resource costs, DC calculation route, and immunity/resistance seams are recorded with evidence.
- The design preserves the mission's tabletop rules and explicitly identifies native panic adaptation and any remaining ambiguity; no Command Undead functionality or unrelated framework work is included.
- A private feature ability and effect demonstrate one meaningful native save/flee path with resource accounting in an authorized disposable fixture; later acceptance cases remain clearly pending.
- The planned icon destinations and action-submenu strategy use the supplied assets and preserve existing channel consumers and saved identities.
- Focused validation is meaningful and nonzero; runtime transactions are restored. This intermediate decision is not final feature completion.

**Developer summary:**

First Codex checkpoint on the same draft PR after the owner-authorized transfer. The earlier 12 rounds are archived in docs/agent-reviews/pr-230. This review covers the inherited intermediate checkpoint and the four items identified in the continuation mission. R11-F1: the retained calculator-plus-foreign-object row reaches ControlledFaultsVerdict, RecordWrappedAll, the outer CleanupReport and a refused next ProbeSlot when only the calculator is expected. R11-F2: the observer reports actual localization baseline faults before the private controls. The unreadable control substitutes a private reader input, and the wrapper checks that a real mutation of the private view occurred, that the child stopped at entry, and that live text stayed intact before consuming the exact fault. R12-F1: the wrapper distinguishes an omitted object from a destroyed Unity reference and checks that both required objects are alive and unadopted after child release. R12-F2: the observer forwards the optional paladin localization-collision diagnostic to the cleanup ledger and stops before the next registration. A focused replay exercises that diagnostic and an isolated blueprint GUID collision remains contained. The self-review traced each observation through the verdict, ledger, cleanup report and slot reuse guard. It verified the component ownership checks, compared all earlier native projections, and confirmed the archive commit changes review records only. The product implementation and first-turn gameplay evidence retain their original provenance. Final acceptance and the scheduled evidence-history cleanup remain later work.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --gate focused -- -Filter turn-undead | yes | pass | 23.1 s | Production compilation and 23/23 focused tests passed on the reviewed SHA. Initial shell attempt could not resolve Get-FileHash. The retry supplied the system PowerShell module path. |
| Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead | no | pass | 5 min 10 s | Exact-reference development package on producer dad02402d44e; 23/23 focused tests and strict package validation. |
| Build-LoaderCompatHarness.ps1 | no | pass | 1.6 s | Harness compiled from the same producer against installed Kingmaker 2.1.7b and the pinned UMM 0.31.1 / Harmony12. |
| Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/turn-undead-cotw-contracts.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose turn-undead-first | no | pass | 2 min 58 s | Seven guarded game-copy steps passed. Ten registration runs and eight controlled stop cases verified. Registry, installation files and saves verified at restoration. The paladin localization diagnostic was exercised via focused replay. |

**Evidence references:**
- Prior review and findings: docs/agent-reviews/pr-230/051-r12-review.md and 052-r12-review-envelope.json
- prepared under owner amendments revision 3 sha256 453e20da8ba8e2bec66063d3d7054e251c27ad9713653f465e2f5c71ba0e9e1e (carried verbatim in the successor mission)
- docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md, Current observer corrections (round-12 findings)
- docs/evidence/turn-undead/native-runs.json: 20261129T165727Z (current CotW), 20261129T031618Z (mixed row replay), 20261129T031853Z (preserved vanilla evidence)
- Controller focused gate log SHA-256 b89f6d215f7eecf7d7ad9fd4611c72a6041782e790c5807914f1b60b8fd6010a

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex gpt-6.2-sol developer. Automated request; not a human review._
