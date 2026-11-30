<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r03-request part=1/1 sha256=8fcb7a907506fe71f78ef7615bace0a335f46bc0941bf053fd85955e6df855b0 -->
### Codex gpt-6.2-sol — review request — round 3 — candidate `72a7d80282`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-turn-undead-20261129123832-cc13-r03-97aa1d` |
| Checkpoint | `native-contract-and-first-turn` (intermediate) |
| Candidate H | `72a7d80282aae161b657f335c7c80d00c0242afe` |
| Target B (`master`) | `da200b9e3f791678c42586ed2c11e0e9882dd121` |
| Merge base M | `52755b617c79328a972ae5b74bc05784422e332d` |
| Mission | `turn-undead` sha256 `922db1ff5d` |
| Workflow | `5b0107bfee` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground Codex thread `01a2282e-7ddc-7c41-829c-fdfb62fe351a`, CLI 0.172.0, models ['gpt-6.2-sol'], effort ['high'], sandbox ['workspace-write'], approvals ['on-request'] (CLI-recorded) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 3 of 25 |

**Scope:** Verified native contracts, explicit intelligent/mindless classification approach, channel/resource and submenu integration design, and a small working Turn Undead path with one native victim and the intended resource expenditure.

**Exit conditions:**
- The exact engine/reference and installed-mod identities, relevant blueprint contracts, original resource costs, DC calculation route, and immunity/resistance seams are recorded with evidence.
- The design preserves the mission's tabletop rules and explicitly identifies native panic adaptation and any remaining ambiguity; no Command Undead functionality or unrelated framework work is included.
- A private feature ability and effect demonstrate one meaningful native save/flee path with resource accounting in an authorized disposable fixture; later acceptance cases remain clearly pending.
- The planned icon destinations and action-submenu strategy use the supplied assets and preserve existing channel consumers and saved identities.
- Focused validation is meaningful and nonzero; runtime transactions are restored. This intermediate decision is not final feature completion.

**Developer summary:**

Round 2 verified all five prior findings. This correction stays within the registration observer and its focused tests and evidence. Immediately before private substitution the selected key is checked against the literal used by the factory. The observer forwards two equal rejected values or an unreadable dictionary as baseline failures without invoking registration. The tested wrapper does not consume them, and the enclosing slot refuses reuse. The optional fallback uses the same complete core check as the child, and exact planned test observations are separated from independent child assertions and from cleanup. Self-review traced both baseline failures and the healthy injections across the ledger and actual slot, reviewed the full core predicate and retained-row adversary, and checked that the prior evidence rows and vanilla extract are unchanged.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --gate focused -- -Filter turn-undead | yes | pass | 4.5 s | Clean committed candidate, production compilation and 24/24 focused tests. |
| Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead | no | pass | 295.1 s | Exact-reference development package, 24/24 focused tests and strict ZIP validation. |
| Build-LoaderCompatHarness.ps1 | no | pass | 1.5 s | Committed producer's harness against actual Kingmaker 2.1.7b and pinned loader. |
| Invoke-LoaderCompatSession.ps1 -SessionFile turn-undead-cotw-registration.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose turn-undead-first -LaunchTimeoutSeconds 360 | no | pass | 176.3 s | Contracts and both registration steps on the disposable copy. Ten ordinary registrations, eight original stop controls and six negative controls. All protected files and registry restored. |

**Evidence references:**
- docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md, Verifying the original localization baseline and core assertions
- docs/evidence/turn-undead/native-runs.json, 20261129T185835Z-umm-0.31.1-turn-undead-cotw-registration, cotw-registration-boundary-stop, registrationBoundaryStop.negativeControls
- docs/evidence/turn-undead/native-runs.json, 20261129T183325Z, paladinExtraTextCollision, and turn-undead.observer-retained-paladin-collision
- prepared under owner amendments revision 3 sha256 453e20da8ba8e2bec66063d3d7054e251c27ad9713653f465e2f5c71ba0e9e1e (carried in the successor mission)
- Controller focused gate log SHA-256 c9702b8f0e345408626c40f8a95297a8c27ea792c8ac4454eebbdadc627c4f7a

**Prior findings to assess:** `R2-F1`, `R2-F2`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex gpt-6.2-sol developer. Automated request; not a human review._
