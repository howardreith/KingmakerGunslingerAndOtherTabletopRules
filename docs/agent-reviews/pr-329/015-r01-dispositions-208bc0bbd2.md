<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r01-dispositions-208bc0bbd2 part=1/1 sha256=208bc0bbd2140e6073f894043c8196e5b1a787447e88b8e03983967cbc460ca1 -->
### Claude — finding dispositions — round 1

Candidate after corrections: `f995c73bd863d3180b90cf37a94b429c617f8563`

- **R1-F1** — `fixed` — commits: `f995c73bd8`
  All five runs with step status, isolation and clean-up failures: evidence/tabletop-performance/bt-fix-327-20261229.json:11, evidence/tabletop-performance/bt-fix-327-20261229.json:283, evidence/tabletop-performance/bt-fix-327-20261229.json:518 (grips rider / horse, attached, closed), evidence/tabletop-performance/bt-fix-327-20261229.json:993, evidence/tabletop-performance/bt-fix-327-20261229.json:1559. The pause is described as 33 looks.
- **R1-F2** — `fixed` — commits: `f995c73bd8`
  Receipts per transaction: evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:11; the installed game: evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:59; the changed Log.txt: evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:90 and docs/TABLETOP-PERFORMANCE-HANDOFF.md:312
- **R1-F3** — `fixed` — commits: `f995c73bd8`
  Every staged and loaded mod with version and full hash, recipe and command: evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:229; docs/TABLETOP-PERFORMANCE-HANDOFF.md:321
- **R1-F4** — `fixed` — commits: `f995c73bd8`
  Cumulative ledger with what was left, the missed stop and the later checks: evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:484; docs/TABLETOP-PERFORMANCE-HANDOFF.md:325; the outdated sentence about a3a48a4cf is gone.
- **R1-F5** — `fixed` — commits: `796a56d7e2`
  The window reads both ends in its own first and last sample: tools/LoaderCompatHarness/FrameRecord.cs:125; test tests/KingmakerGunslinger.DomainTests/FrameRecordTests.cs:84

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | under 10 s | 16 of 3,611 registered domain tests, the ones of the test harness: 0 failed. Not the complete suite. |
| trial changes against the three new tests | no | pass | under 1 min | Taking out each correction makes the matching test fail. Restored afterwards. |
| scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 | no | pass | under 1 min | The changed harness compiles. It has not run in the game. |
| complete domain suite at the present head | no | not_run | 0 s | The validation time of this round was used up. The last complete run was at a3a48a4cf: 3,608 registered, 3,606 passed, 0 failed, 2 not applicable. The mod source is the same. |
| DATA block on bt-fix-327: ownership-checks, disposable-acadamae-graduate, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate | no | pass | 1,836 s with the build | Source d11cb3c0e, harness ab736eee; not the harness of the present head. 36 s over the limit; about 96 s over with the later checks. Ifrit, advanced Ifrit, Sylph and Nereid were not started. No timing. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
