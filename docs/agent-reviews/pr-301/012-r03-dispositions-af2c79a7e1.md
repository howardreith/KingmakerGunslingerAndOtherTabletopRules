<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r03-dispositions-af2c79a7e1 part=1/1 sha256=af2c79a7e1e9ee46587fd8d6cf1d2b2d94140f2f60fb4dec4bc417dd87b1db5e -->
### Claude — finding dispositions — round 3

Candidate after corrections: `bb09035ab0c4e232ee1ff49518e34b43c9fb1aa6`

- **R2-F1** — `fixed` — commits: `93a0da0e9`, `bb09035ab`
  The cutoff has no tolerance: a waiting opportunity opens on game time only when the turn's start is at or beyond the window's end. BlackTentaclesRuntime.CasterTurn computes that start as CombatController.TickTime does (one float sum since the fight began, whole milliseconds), after the cooldowns have ticked, and it is read afresh on every tick. The quarter second remains for an acting turn only. Expired is now only the original deadline, and a turn just before it opens no eighth opportunity. black-tentacles.turn-anchor runs in milliseconds and checks each opening's state and the actual end. Turns 100, 10, 9, 5, 2 and 1 ms before each window's end (your 11.995 sequence is the 5 ms case) give 0w and then those six turns. A turn exactly at the end gives 0w,6w,12t... Early, lost and moved turns, and 1,008 combinations of delay, drift, mode change and frame length, give seven openings and end at 42 s. In the native trace, the caster-turn row shows the last prediction equal to the turn's start (0 ticks).
- **R3-F1** — `fixed` — commits: `93a0da0e9`
  The early-timeout launch no longer expects a failing residue step. It declares the stage it expects (refused), and ResidueVerdict lists the stage and each leftover as separate findings; any finding fails the step. interruption.json: the early launch has no reached marker, no findings and passes. Under 'controls', the same verdict is applied to that clean observation with one value changed: injury, brain, actor, hook, recorder, field or fight. Each gives exactly its own finding, in the early launch too, so a missing marker can no longer hide a leftover. The other launches also show that a missing marker fails them. Cleanup failures still go through OwnedResources to the isolation verdict.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --gate focused -- -Filter black-tentacles | yes | pass | under 5 s (incremental compile) | Production compile and 12 of 12 domain tests on the candidate. |
| python agent_review.py verify --gate focused -- -Filter black-tentacles.turn-anchor | no | pass | under 5 s | The timing case alone, on the candidate. |
| Built domain-test executable over all 3,475 registered tests in eight parallel KMG_TEST_FILTER groups | no | pass | about 60 s | On the candidate's sources: 3,473 passed; ledger-symbolic-link not applicable on this host; loader.production-dll-references-pinned-loader needs the build environment and passed in the candidate build. |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-proof-8 -DevelopmentTestFilter "black-tentacles;loader.production-dll" | no | pass | 385 s | Development candidate at 93a0da0e9. Package 2a5c7b4313847daac963bf6392fcf0c81d9e16b201fdf7bf2d23ecf0390e77f0. Not a release. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-first-proof (20261218T061157Z) | no | pass | 152 s launch | Disposable copy, this mod and the harness only. Fixture limits are in first-proof.json. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-interrupted (20261218T060513Z) | no | pass | 405 s session, four launches | Three drills and one early-timeout control. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
