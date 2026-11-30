<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r05-request part=1/1 sha256=3143713aa6420cbd39d739b40953c5c5261ffd094b733c5f5bfe910522a52457 -->
### Codex gpt-6.2-sol — review request — round 5 — candidate `906fc208e3`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-turn-undead-20261129123832-cc13-r05-815448` |
| Checkpoint | `final` (final) |
| Candidate H | `906fc208e31a42acced56c37e1d54448aa399a08` |
| Target B (`master`) | `da200b9e3f791678c42586ed2c11e0e9882dd121` |
| Merge base M | `52755b617c79328a972ae5b74bc05784422e332d` |
| Mission | `turn-undead` sha256 `922db1ff5d` |
| Workflow | `5b0107bfee` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground Codex thread `01a2282e-7ddc-7c41-829c-fdfb62fe351a`, CLI 0.172.0, models ['gpt-6.2-sol'], effort ['high'], sandbox ['workspace-write'], approvals ['on-request'] (CLI-recorded) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 1 of 25 |

**Scope:** The complete Turn Undead feature, both supplied icons, supported channel integration, acceptance evidence, and reviewable handoff.

**Exit conditions:**
- Every required main-mission acceptance item passes with appropriate evidence. Any required FAIL, BLOCKED, or NOT RUN item prevents ready_for_owner_review; reporting it accurately supports a blocked handoff, not feature completion. Optional deferrals do not hide missing required behavior.
- Native observations cover intended channel-source costs and DCs, friendly and hostile undead targeting, intelligent/mindless repeat saves, actual fleeing and expiry, both combat modes, save/load, protections and channel resistance, and user-visible feat/submenu/icon presentation.
- The supplied art is integrated with stable identities, correct runtime formatting, source provenance, and visible in-game evidence; subjective owner approval remains distinct.
- Required focused gates, accepted review dispositions, exact candidate provenance, and runtime restoration satisfy the controller's current handoff rules.
- The final PR stays draft; no merge, tag, release publication, normal-play installation replacement, or controller bypass is performed.

**Developer summary:**

Final native qualification covers the four channel sources, normal general feat selection, real-time and turn-based commands, actual targeting and saves, existing channel and wizard consumers, persisted ownership and hotbar, module transitions, native respec, and the rendered feat and action icons. The exact narrowed encounter was rerun in both profiles after correcting the observer to sample Will before a successful recovery removes Frightened. The previous full runtime results and failed observer verdict retain their recorded artifact identities. Self-review compared the published product and art trees, inspected the actual level-up and action screenshots, replayed the retained natural-20 calculation, matched the save/load identity and duration, and verified every game-copy restoration receipt.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --gate focused -- -Filter turn-undead | yes | pass | 4.3 s | Production compilation and 25/25 focused cases on this exact pushed review head. |
| Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead | no | pass | 298.5 s | Exact-reference compilation, focused tests, and strict standalone development package validation. No release. |
| Guarded vanilla loader-compat, full fixture group | no | fail | 606.8 s | Original encounter observer read post-recovery Will, although the retained natural-20 roll gives +4 resistance. All other native vanilla launches passed, including respec screen cleanup, and the transaction restored. |
| Guarded CotW loader-compat, full fixture group | no | pass | 161.4 s | Exact installed CotW profile, inventory, submenu, wizard, modifiers, affinity and positive channel controls. Original producer is recorded. |
| Retained natural-20 calculation | yes | pass | Source-record replay | Observed total -76 minus natural 20 minus pre-recovery Will -100 equals +4, with DC 16 and unchanged channel pool. The original failed verdict stays in the evidence. |
| Guarded vanilla and CotW recovery-only encounters, 20261130T045808Z-umm-0.31.1-turn-undead-final-vanilla-recovery and 20261130T045952Z-umm-0.31.1-turn-undead-final-cotw-recovery | yes | pass | 87 s vanilla; 127 s CotW, native launch durations | Both affected encounters ran on the corrected producer. Each restored settings and verified the owner installation and saves. |

**Evidence references:**
- docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md, Final checkpoint validation and final acceptance index
- docs/evidence/turn-undead/final-native-observations.json
- docs/evidence/turn-undead/native-runs.json and the two native contract extracts, retained original producers
- gate-focused-906fc208e31a-d88e49a1250-a9321f014ea-20261130T050311872575Z.json with SHA-256 e57dc05a9dc84ffb7ebc2d649109bd3389c2e174705a771fd676a1dafd981c5b
- History map SHA-256 cc4ec215089c50cfcef4845206260ef9ad8aa7f7ba4d9bd92b6ceed30ee30bfa
- Native UI, fixture, lease, observer and package identities in the final evidence record

**Prior findings to assess:** `R4-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex gpt-6.2-sol developer. Automated request; not a human review._
