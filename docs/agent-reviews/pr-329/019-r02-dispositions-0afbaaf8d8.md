<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r02-dispositions-0afbaaf8d8 part=1/1 sha256=0afbaaf8d864972c4a007f660974339a37ebd24b02e5f890b49bf42853214a0a -->
### Claude — finding dispositions — round 2

Candidate after corrections: `f0c9967c1c9e31789568b13572c3b6a41132b56e`

- **R1-F2** — `fixed` — commits: `f0c9967c1c`
  Comparison of the two exports, values named, session number left out: evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:87; the restoration verdict is limited to what the route checks: docs/TABLETOP-PERFORMANCE-HANDOFF.md:330; the earlier runs: evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:252, docs/TABLETOP-PERFORMANCE-HANDOFF.md:291
- **R1-F3** — `fixed` — commits: `f0c9967c1c`
  Launch log lines with the SHA-256 of the log: evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:540; hooks: evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:548; loader 0.33.0 for this run only: evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:499, docs/TABLETOP-PERFORMANCE-HANDOFF.md:313

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | under 10 s | 16 of 3,611 registered domain tests, the ones of the test harness: 0 failed. Not the complete suite. |
| trial changes against the three new tests | no | pass | under 1 min | Taking out each correction makes the matching test fail. Restored afterwards. |
| scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 | no | pass | under 1 min | The changed harness compiles. It has not run in the game. |
| complete domain suite at the present head | no | not_run | 0 s | The validation time of this round was used up. The last complete run was at a3a48a4cf: 3,608 registered, 3,606 passed, 0 failed, 2 not applicable. The mod source is the same. |
| DATA block on bt-fix-327: ownership-checks, disposable-acadamae-graduate, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate | no | pass | 1,836 s with the build | Source d11cb3c0e, harness ab736eee; not the harness of the present head. 36 s over the limit; about 96 s over with the later checks. Ifrit, advanced Ifrit, Sylph and Nereid were not started. No timing. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
