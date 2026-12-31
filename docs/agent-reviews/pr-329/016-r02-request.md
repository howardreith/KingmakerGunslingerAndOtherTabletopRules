<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r02-request part=1/1 sha256=decc2b2dd47a8f1a26ecadda813918fe2f11914b1815914b1d09c45f299e666d -->
### Claude — review request — round 2 — candidate `f995c73bd8`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-performance-20261229103430-76d3-r02-c09e06` |
| Checkpoint | `final` (final) |
| Candidate H | `f995c73bd863d3180b90cf37a94b429c617f8563` |
| Target B (`master`) | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Merge base M | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Mission | `tabletop-performance-review-3-mission` sha256 `f4df816228` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `7a52d4bc-7a55-4a59-85c0-4141da822d2e`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Correction of the four required points and the optional one of round 1. Observations of all five runs, restoration receipts, identities and the time ledger were projected by script from the existing private records, each with the SHA-256 of its source; no game was started and no package built. Reading the receipts corrected one of my claims: the Acadamae run in the installed game left Unity Mod Manager's Log.txt longer; saves, Mods folder, sound bank and settings are equal. 796a56d7e (harness and tests only) reads the long walk's buffs and scene at the ends of the measured time. Self-review: compared both files with their sources, scanned them for personal paths and account numbers, reread the changed document. No file under src changed since d11cb3c0e.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | under 10 s | 16 of 3,611 registered domain tests, the ones of the test harness: 0 failed. Not the complete suite. |
| trial changes against the three new tests | no | pass | under 1 min | Taking out each correction makes the matching test fail. Restored afterwards. |
| scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 | no | pass | under 1 min | The changed harness compiles. It has not run in the game. |
| complete domain suite at the present head | no | not_run | 0 s | The validation time of this round was used up. The last complete run was at a3a48a4cf: 3,608 registered, 3,606 passed, 0 failed, 2 not applicable. The mod source is the same. |
| DATA block on bt-fix-327: ownership-checks, disposable-acadamae-graduate, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate | no | pass | 1,836 s with the build | Source d11cb3c0e, harness ab736eee; not the harness of the present head. 36 s over the limit; about 96 s over with the later checks. Ifrit, advanced Ifrit, Sylph and Nereid were not started. No timing. |

**Evidence delta (new since the previous review):**
- `source` evidence/tabletop-performance/bt-fix-327-20261229.json:283 (R1-F1) — 20 named checks with status, and what was observed of slots, success and failure
- `source` evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:11 (R1-F2) — completion, settings read-back and the comparison of saves and installation per run
- `source` evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:229 (R1-F3) — full identities and commands per run
- `source` evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:484 (R1-F4) — cumulative seconds from the build on, including later checks
- `source` tests/KingmakerGunslinger.DomainTests/FrameRecordTests.cs:84 (R1-F5) — a value that changes after the window closed is not taken

**Evidence delta (cited before (not new)):**
- `source` evidence/tabletop-performance/bt-fix-327-20261229.json:518 (R1-F1) — each hold with grips, attachment and the reason it closed

**Evidence references:**
- docs/TABLETOP-PERFORMANCE-HANDOFF.md
- docs/missions/TABLETOP-PERFORMANCE-REVIEW-3-MISSION.md
- evidence/tabletop-performance/README.md
- evidence/tabletop-performance/bt-fix-327-20261229.json
- tools/LoaderCompatHarness/ProbeLifecycle.cs
- tools/LoaderCompatHarness/DualPistolQuickDrawProbe.cs
- tools/LoaderCompatHarness/FirearmIdentityProbe.cs
- tools/LoaderCompatHarness/FrameRecord.cs
- tools/LoaderCompatHarness/WorkCostProbe.cs
- tests/KingmakerGunslinger.DomainTests/FrameRecordTests.cs
- tests/KingmakerGunslinger.DomainTests/LoaderCompatProbeLifecycleTests.cs
- evidence/tabletop-performance/bt-fix-327-receipts-20261229.json

**Prior findings to assess:** `R1-F1`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
