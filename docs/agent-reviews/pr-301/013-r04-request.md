<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r04-request part=1/1 sha256=60c30cb55c93beb01ebe4d1829cc6940d39a108bc275c0ba315429f60316348c -->
### Claude — review request — round 4 — candidate `bb09035ab0`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-black-tentacles-20261217221020-1171-r04-6283cd` |
| Checkpoint | `phase-0-1` (intermediate) |
| Candidate H | `bb09035ab0c4e232ee1ff49518e34b43c9fb1aa6` |
| Target B (`master`) | `54e396dacf00e4b44f5467d3422986e95f9eebab` |
| Merge base M | `54e396dacf00e4b44f5467d3422986e95f9eebab` |
| Mission | `black-tentacles` sha256 `dff397d3f3` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `f33508cb-62b0-45f7-9e07-446b3b1d4c37`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 4 of 5 |

**Scope:** Mission Phases 0 and 1: verified native contracts and the decision record; the early moving field with one victim grab/release proof; a minimal area-owned check and a paid self-target escape command proven on a disposable fixture.

**Exit conditions:**
- Phase 0 exit evidence: a bounded design with verified Kingmaker 2.1.7b API names, a realistic persistence/scheduling approach, identity-collision search, and planning/BLACK-TENTACLES-DECISIONS.md covering the Section 5 adaptations, native seams and unresolved limits.
- Phase 1 exit evidence: a candidate-bound in-game motion sample of the moving field and one grab/release, the chosen art route, and structured native observations that the area and action mechanisms behave as expected.
- The design can support the remaining mission (Phases 2-4) without weakening any requirement; later-phase work is recorded as pending, not as a defect.
- Runtime transactions restored the captured installation and saves.

**Developer summary:**

Corrections for round 3. Product and observer changed at 93a0da0e9, so a new candidate was built there and both native sessions repeated. The commit after it changes domain tests and records only. Self-review: instead of another allowance I checked how the engine computes a turn's start and reproduced that arithmetic, so the window's end is compared exactly. I put the 10 ms cutoff and the early end back one at a time; the millisecond model fails on each. Reading the new recording I found the engine had moved the caster's waiting turn by 1.667 s; the round still opened on that turn. I added that case to the model and recorded that the cause is unknown. Limits: late turns, delays and mode changes are tested in the domain model only. One gap is accepted and written down: leaving the turn order in the last frame before the deadline, with the seventh opportunity still waiting, loses it, because the deadline wins. Later-phase behavior is planned, not claimed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --gate focused -- -Filter black-tentacles | yes | pass | under 5 s (incremental compile) | Production compile and 12 of 12 domain tests on the candidate. |
| python agent_review.py verify --gate focused -- -Filter black-tentacles.turn-anchor | no | pass | under 5 s | The timing case alone, on the candidate. |
| Built domain-test executable over all 3,475 registered tests in eight parallel KMG_TEST_FILTER groups | no | pass | about 60 s | On the candidate's sources: 3,473 passed; ledger-symbolic-link not applicable on this host; loader.production-dll-references-pinned-loader needs the build environment and passed in the candidate build. |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-proof-8 -DevelopmentTestFilter "black-tentacles;loader.production-dll" | no | pass | 385 s | Development candidate at 93a0da0e9. Package 2a5c7b4313847daac963bf6392fcf0c81d9e16b201fdf7bf2d23ecf0390e77f0. Not a release. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-first-proof (20261218T061157Z) | no | pass | 152 s launch | Disposable copy, this mod and the harness only. Fixture limits are in first-proof.json. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-interrupted (20261218T060513Z) | no | pass | 405 s session, four launches | Three drills and one early-timeout control. |

**Repair diagnosis for R2-F1**
- underlying blocker — The scheduler had to decide, while a turn was still pending, whether that turn would begin inside the window, and it decided from an approximate turn time.
- why repairs failed — The round 1 repair used one 250 ms allowance both for an early turn and for giving up on a late one. The round 2 repair shortened the second use to 10 ms. Both treated the inexact prediction as a given and only chose how much error to absorb. An allowance at that boundary always moves the attack forward for turns inside it. The tests ran in tenths of a second, so neither could show the remaining interval.
- required property — A waiting opportunity opens on game time exactly when the turn's start is at or beyond the window's end. Otherwise it opens on the turn. There are always seven openings, and the field ends at the original deadline.
- changed approach — The approximation is removed instead of bounded. The adapter reproduces the arithmetic of CombatController.TickTime, so the predicted start is the game time the engine will show, and the boundary is compared with no tolerance on every tick. The early end before the deadline is gone too. The model now runs in milliseconds and stops time on turns as the engine does.
- new evidence — With the 10 ms cutoff put back, black-tentacles.turn-anchor fails at 11.99 (0w,6w,11.99t...); with the early end put back, it fails because the field ends at 41900 ms. Without either it passes (focused#114888e2ad), including turns 1 ms before each window's end. The new native caster-turn row reads ticksAfterLastPrediction 0.

**Repair diagnosis for R3-F1**
- underlying blocker — The interruption checks proved their claim through a single pass or fail that mixed several facts: how far the drill got, and whether anything was left.
- why repairs failed — The round 1 repair accepted any timeout, so an early one could pass. The round 2 repair added the reached marker, but its control accepted any failure containing one phrase. A leftover reported beside that phrase was accepted with it. Each time the new check was itself judged by a text match on a combined message.
- required property — The stage reached and each kind of leftover are separate findings. Any finding fails the step, whatever the launch expects of the stage. Cleanup failures stay fatal on their own.
- changed approach — One function lists every finding from a recorded observation, and the launch declares the stage it expects. No residue step uses an expected failure any more. The same function is applied in each launch to the clean observation with one value changed, so its power to reject is shown instead of assumed.
- new evidence — interruption.json, launch 04: the marker is absent and the step passes with an empty findings list, while each of the seven changed copies of that same observation, the health change included, returns exactly one finding.

**Evidence delta (new since the previous review):**
- `gate` focused#114888e2ad (R2-F1) — The timing case passes on this candidate at millisecond resolution. It fails with either former rule put back.
- `source` tests/KingmakerGunslinger.DomainTests/BlackTentaclesTests.cs:303-310 (R2-F1) — Turns 100 to 1 ms before each window's end, and exactly at it, with the state of every opening and the end time checked.
- `observation` Session 20261218T061157Z, caster-turn row (support: docs/evidence/black-tentacles/first-proof.json:449-454) (R2-F1) — In the game, the caster's second turn began 0 ticks after the last prediction, although the engine had moved it by 1.667 s during the wait.
- `observation` Session 20261218T060513Z, launch 04 controls (support: docs/evidence/black-tentacles/interruption.json:321-413) (R3-F1) — An early timeout with clean residue passes. The same observation with a changed health snapshot or any other single leftover gives one finding and fails.
- `source` tools/LoaderCompatHarness/BlackTentaclesProbe.cs:360-390 (R3-F1) — ResidueVerdict reports the stage and each leftover as separate findings.

**Evidence references:**
- planning/BLACK-TENTACLES-DECISIONS.md
- planning/BLACK-TENTACLES-ACCEPTANCE.md
- docs/evidence/black-tentacles/first-proof.json
- docs/evidence/black-tentacles/interruption.json
- docs/evidence/black-tentacles/restoration.json
- docs/evidence/black-tentacles/first-proof.webm
- docs/evidence/black-tentacles/first-proof-field-end.webm
- focused#ab7802940e
- focused#114888e2ad

**Prior findings to assess:** `R2-F1`, `R3-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
