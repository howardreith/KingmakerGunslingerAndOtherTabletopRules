<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r04-request part=1/1 sha256=20a57d674b2cb93c7891613c86b9f5cc6e8cc5080f40653f51b3f0b9aec63610 -->
### Codex gpt-6.2-sol — review request — round 4 — candidate `35580ce4a7`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-turn-undead-20261129123832-cc13-r04-00a260` |
| Checkpoint | `native-contract-and-first-turn` (intermediate) |
| Candidate H | `35580ce4a75a4af662f155d28972b6774132ed09` |
| Target B (`master`) | `da200b9e3f791678c42586ed2c11e0e9882dd121` |
| Merge base M | `52755b617c79328a972ae5b74bc05784422e332d` |
| Mission | `turn-undead` sha256 `922db1ff5d` |
| Workflow | `5b0107bfee` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground Codex thread `01a2282e-7ddc-7c41-829c-fdfb62fe351a`, CLI 0.172.0, models ['gpt-6.2-sol'], effort ['high'], sandbox ['workspace-write'], approvals ['on-request'] (CLI-recorded) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 4 of 25 |

**Scope:** Verified native contracts, explicit intelligent/mindless classification approach, channel/resource and submenu integration design, and a small working Turn Undead path with one native victim and the intended resource expenditure.

**Exit conditions:**
- The exact engine/reference and installed-mod identities, relevant blueprint contracts, original resource costs, DC calculation route, and immunity/resistance seams are recorded with evidence.
- The design preserves the mission's tabletop rules and explicitly identifies native panic adaptation and any remaining ambiguity; no Command Undead functionality or unrelated framework work is included.
- A private feature ability and effect demonstrate one meaningful native save/flee path with resource accounting in an authorized disposable fixture; later acceptance cases remain clearly pending.
- The planned icon destinations and action-submenu strategy use the supplied assets and preserve existing channel consumers and saved identities.
- Focused validation is meaningful and nonzero; runtime transactions are restored. This intermediate decision is not final feature completion.

**Developer summary:**

The ordinary registration path now rereads the original localization baseline immediately before each invocation, including subsequent iterations after a frame yield. The check runs before intentional private substitution. Both levels of the existing late-baseline wrapper preserve independent assertions, discounting only predetermined diagnostics at each boundary and keeping cleanup independent. This batch adds no wrapper layer. Self-review traced the healthy and failing registration paths and both assertion boundaries, verified the exact runtime identities and restoration, and compared the earlier native projections and vanilla extract for equality. The first-turn result retains its original producer and final acceptance remains at the scheduled checkpoint.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --gate focused -- -Filter turn-undead | yes | pass | 4.6 s | Production compilation and 25/25 focused tests on the reported pushed revision. |
| Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead | no | pass | 356.7 s | Exact-reference development package, focused tests and strict ZIP validation. |
| Build-LoaderCompatHarness.ps1 | no | pass | 1.5 s | Compiled the actual committed observer against Kingmaker 2.1.7b and the pinned loader. |
| Invoke-LoaderCompatSession.ps1 -SessionFile turn-undead-cotw-registration.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose turn-undead-first -LaunchTimeoutSeconds 360 | no | pass | 194.6 s | Only the contracts and two affected registration steps. Ten ordinary runs, eight original stop controls and seven negative controls. Verified restoration and owner files. |

**Evidence references:**
- docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md, Checking registration inputs after frame yields
- docs/evidence/turn-undead/native-runs.json, 20261130T025441Z-umm-0.31.1-turn-undead-cotw-registration, cotw-registration-boundary-stop, registrationBoundaryStop.negativeControls.lateMissingDuration
- docs/evidence/turn-undead/native-runs.json, 20261129T185835Z, lateUnreadablePack, and turn-undead.observer-retained-late-baseline
- prepared under owner amendments revision 3 sha256 453e20da8ba8e2bec66063d3d7054e251c27ad9713653f465e2f5c71ba0e9e1e (carried in the successor mission)
- Controller focused gate log SHA-256 e8c3e5cd9e40f7d4830b298f36c8d88379ea231219ab5e88fc1db8ba94469d33

**Prior findings to assess:** `R3-F1`, `R3-F2`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex gpt-6.2-sol developer. Automated request; not a human review._
