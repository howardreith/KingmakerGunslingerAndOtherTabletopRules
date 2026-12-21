<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r01-request part=1/1 sha256=e42a288d2f3f827158efc8cce8e9929ec555bc1ecf4bc8ec369fcfa36c18b75f -->
### Claude — review request — round 1 — candidate `4248f61a19`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-black-tentacles-20261217221020-1171-r01-55d336` |
| Checkpoint | `phase-0-1` (intermediate) |
| Candidate H | `4248f61a19650b6093757da185b63ae75040ec57` |
| Target B (`master`) | `54e396dacf00e4b44f5467d3422986e95f9eebab` |
| Merge base M | `54e396dacf00e4b44f5467d3422986e95f9eebab` |
| Mission | `black-tentacles` sha256 `dff397d3f3` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `f33508cb-62b0-45f7-9e07-446b3b1d4c37`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 1 of 5 |

**Scope:** Mission Phases 0 and 1: verified native contracts and the decision record; the early moving field with one victim grab/release proof; a minimal area-owned check and a paid self-target escape command proven on a disposable fixture.

**Exit conditions:**
- Phase 0 exit evidence: a bounded design with verified Kingmaker 2.1.7b API names, a realistic persistence/scheduling approach, identity-collision search, and planning/BLACK-TENTACLES-DECISIONS.md covering the Section 5 adaptations, native seams and unresolved limits.
- Phase 1 exit evidence: a candidate-bound in-game motion sample of the moving field and one grab/release, the chosen art route, and structured native observations that the area and action mechanisms behave as expected.
- The design can support the remaining mission (Phases 2-4) without weakening any requirement; later-phase work is recorded as pending, not as a defect.
- Runtime transactions restored the captured installation and saves.

**Developer summary:**

Phases 0 and 1. Phase 0: planning/BLACK-TENTACLES-DECISIONS.md records the 2.1.7b seams, the Section 5 choices, scheduling, persistence, collisions and open limits. Phase 1: one stationary native area owns the whole cast state in its serialized FreeformData. One encounter pass runs after every area has ticked; it ends, releases, opens rounds and makes at most one check per creature. The native proof shows a prepared cast, one shared d20 per round over creatures with different CMD, a hold, a failed and a successful paid Break Free from the action-bar slot's click handler, a maintained round, a step after the escape with no new attack, seven rounds and the end on the deadline, with screen footage. The spell is registered but nothing offers it. Later-phase work is listed as planned in the decision record; all 36 BT rows stay 'not run' with partial evidence noted. Self-review: I read the full diff and its callers. Corrected from it: a component-name helper that failed registration; native ManeuverImmunity was not honoured; a failed view would have been rebuilt every tick; a free limb overlapped a missed creature and looked like a hold. I also investigated held bystanders released as departed; recorded positions show the prologue script teleports them to one point outside the field. Limits: the product was tested at ff1e1bc3c; later commits change only the probe, planning and docs. Dice for the first two rounds and both escapes were seeded through the native generator. No player publication, save/load, overlap, AI, real-time toggle, dismissal, concentration or two-hand claim is made. Icons are stand-ins.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --gate focused -- -Filter black-tentacles | yes | pass | 2.6 s (incremental compile) | Production compile and 12 of 12 domain tests on the candidate. Proves no engine behavior. |
| Built domain-test executable over all 3,474 registered tests, split into eight parallel KMG_TEST_FILTER groups | no | pass | about 60 s | Run once on the working tree that became 86fb117a0, before the later Black Tentacles corrections: 3,472 passed, ledger-symbolic-link not applicable on this host, and loader.production-dll-references-pinned-loader needs the build environment, where it passed in every candidate build. Not repeated on the final candidate. |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-proof-5 -DevelopmentTestFilter "black-tentacles;loader.production-dll" | no | pass | 295 s | Development candidate at ff1e1bc3c, 13 tests. Package 68298c3f22095c06ff4759489bb02f14a091f1956c11629fc6da8dd859cac1cf. Not a release. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-first-proof (20261218T042657Z) | no | pass | 154 s launch | Disposable game copy with this mod and the harness only. Turn-based fight, then real time. Fixture limits are stated in docs/evidence/black-tentacles/first-proof.json. |

**Evidence references:**
- planning/BLACK-TENTACLES-DECISIONS.md
- planning/BLACK-TENTACLES-ACCEPTANCE.md
- docs/evidence/black-tentacles/first-proof.json
- docs/evidence/black-tentacles/first-proof.webm
- docs/evidence/black-tentacles/first-proof-field-end.webm
- focused#ab7802940e

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
