<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r04-dispositions-d0331918f4 part=1/1 sha256=d0331918f433604935f323d2c22ba0d5fd44725f94fb7dbf88a82a822c3e96c6 -->
### Claude — finding dispositions — round 4

Candidate after corrections: `a00f98bedf06d8a3722135eaa117a78374a1c232`

- **R4-F1** — `fixed` — commits: `3ae3ede93`, `a00f98bed`
  The exception is gone from the decision record. The field records that it is holding an opportunity (TentacleField.Withheld). TentacleEncounter.BeforeTimeAdvances looks again just before game time moves: if a held opportunity's turn can no longer come in time, the ordinary Step runs there, at the time it was still due. It opens nothing that is not held, and a field at its deadline is skipped. Seams: prefixes on TimeController.Tick, which runs before the areas in every unpaused frame and moves time in both modes, and on Game.AdvanceGameTime. The exact waiting comparison, the deadline and the single Step are unchanged. black-tentacles.turn-anchor has your paired timelines at 33 ms: uninterrupted 0w,11.995t,17.995t,23.995t,29.995t,35.995t,41.995t; interrupted the same up to 35.995t, then 41.968, and the field ends at 42.001 with no attack. A last turn moved past the deadline also keeps seven. 3,024 combinations, with the order ending during a clock step or between ticks, keep seven openings in their own windows. In the game (mode-end.json), with the seventh round waiting for a turn due 10 ms before the deadline, turn-based mode was switched off: the seventh die fell at 43278.899, the next clock step ended 24 ms after the deadline of 43278.909, and no attack came at or after it.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --gate focused -- -Filter black-tentacles | yes | pass | 7.3 s | Production compile and 12 of 12 domain tests on the candidate. |
| python agent_review.py verify --gate focused -- -Filter black-tentacles.turn-anchor | no | pass | 6.9 s | The timing case alone, on the candidate. |
| Built domain-test executable over all 3,475 registered tests in eight parallel KMG_TEST_FILTER groups | no | pass | about 60 s | On the 3ae3ede93 sources: 3,473 passed; ledger-symbolic-link not applicable on this host; loader.production-dll-references-pinned-loader needs the build environment and passed in the candidate build. |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-proof-9 -DevelopmentTestFilter "black-tentacles;loader.production-dll" | no | pass | 361 s | Development candidate at 3ae3ede93. Package 3eda4317e0919fbb7bc8a7a0f4d27159867177873e913dcee3f6bf8875088e3d. Not a release. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-mode-end (20261218T063901Z) | no | pass | 133 s launch | Disposable copy, this mod and the harness only. One transition; the caster's cooldown is set by the fixture. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-first-proof (20261218T064819Z) | no | pass | 160 s launch | Disposable copy, this mod and the harness only. Fixture limits are in first-proof.json. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-interrupted (20261218T064157Z) | no | pass | 362 s, four launches | Three drills and one early-timeout control. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
