<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-mounted-0230-20261226151449-1540 key=r02-request part=1/1 sha256=71e156dff5946e195c5ea6033e22826c7ed9d61b1214f9006277efeb91930064 -->
### Claude — review request — round 2 — candidate `7e4ab949ea`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-black-tentacles-mounted-0230-20261226151449-1540-r02-5fe2de` |
| Checkpoint | `final` (final) |
| Candidate H | `7e4ab949ea886a647ed595fae1702f11ae36a951` |
| Target B (`master`) | `8b2d8e8bcb3e38464b0f453113057171f49ef1bc` |
| Merge base M | `8b2d8e8bcb3e38464b0f453113057171f49ef1bc` |
| Mission | `black-tentacles-mounted-mission` sha256 `489ececcdd` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `f5b64ada-516a-4b06-97b7-7fcfdd6a04b1`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 2 of docs/missions/BLACK-TENTACLES-MOUNTED-MISSION.md; all eight findings are answered below. Product change since round 1 is 95543e3ee: an ordered attack survives a click that a hold refuses, and each answer requires Mounted Combat's current owner generation. On the old build isolated orders move the held pair 2.00 m (direct), 1.94 m (click), 2.96 m (towards the edge), 1.20 m (free step), 4.53 m (approach), 4.51 m (charge) and about 2 m in real time; on the repaired build 0.000 m in every hold of every session, with no price. Paid horse escape and a 4 m walk to its goal in the same activation, in an encounter that is in turns from the start. SELF-REVIEW: re-read MountedEscape.cs for fail-closed behavior (a missing member or partial install leaves all hooks inert; an exception answers as Mounted Combat would and is reported once), for state (none is kept about a pair) and for scope (text of the report, turns, live field, exact pair). Corrected on the way: contaminated distances of the first comparison are withdrawn, the mount-selected claim is withdrawn, and the observer's own errors are listed with the runs they spoilt. REMAINING LIMITS: 0.3.0 never run; 0.2.22, 0.2.23 and 0.2.30 not run with this repair; no stock mount such as the Bear, no save while only the rider is held, no other mods beside. planning/BLACK-TENTACLES-ACCEPTANCE.md is the record.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-black-tentacles-mounted-0230-20261226151449-1540 --gate focused -- -Filter black-tentacles | yes | pass | 25.2 s | Production compilation and the related domain tests on the candidate. Not native qualification. |
| scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1 -ListChecks | yes | pass | see receipt | Receipt in evidence/black-tentacles-mounted/safety-receipt.txt. |
| scripts/compatibility/loader-compat/Test-MountedContract.ps1 -ProductDll <DLL of bt-fix-322> | yes | pass | see receipt | All five releases, offline. 0.3.0 was never run in a game. |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-fix-322 (12c37dea8) | yes | pass | about 6 min | Package ddf735706796..., DLL 932f6c473e6d..., strict package validation. Later commits change only the observer, records and notes. Never a release. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted-held (run 20261226T232312Z) | yes | pass | 5 launches, about 11 min | The decisive run on the repaired build. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted-held (run 20261226T225243Z) on the OLD build 0ae830a8d407 | no | fail | 5 launches, about 11 min | The reproduction. It is meant to fail and does; arrival passes. It also shows one gap of the verdict on free steps, closed in 41d8ebc5a. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted-edges (run 20261226T231550Z) | yes | pass | 112+92+90 s | Delayed case to arrival, spent action, mode switch with a second pair. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted-controls (run 20261226T220927Z) | yes | pass | 113+93+83 s | Both held with both release orders, rider only, unmounted companion. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted, -ordinary and -real (run 20261226T222644Z, 232109Z, 223109Z) | yes | pass | 117 / 96 / 112 s | Queued walk through failure and retry; free riding in turns; real-time attacks and Auto choice. |
| Six runs that failed on the observer alone, kept as records | no | fail | see records | 20261226T212459Z, 215803Z, 221440Z, 222122Z, 222905Z, 230412Z; reasons in the acceptance notes. No held pair moved on the repaired build in any of them. |

**Evidence delta (new since the previous review):**
- `source` evidence/black-tentacles-mounted/runs/20261226T232312Z-mounted-held.json:4491-4608 (R1-F1) — Pending attack ids before the refused pointer click, the same id among those that struck, no second attack order, nothing paid for movement. attackThenHelper, freeAttackThenWalk and clickOverEscape are siblings.
- `source` evidence/black-tentacles-mounted/runs/20261226T232312Z-mounted-held.json:6095-6376 (R1-F2) — The two paid horse attempts with turn, activation and budgets. beforeAnyEnemy, arrivalAfterEscape and the renewed budgets of round 3 (states) are in the same launch.
- `source` evidence/black-tentacles-mounted/runs/20261226T225243Z-mounted-held.json:2476-2635 (R1-F3) — An isolated attempt on the old build: live rider grip, free horse, no orders, nothing spent, then 1.937 m. heldHelper, heldEdge, heldMountSelected and heldStep are siblings there and in the corrected run.
- `source` evidence/black-tentacles-mounted/runs/20261226T232312Z-mounted-held.json:8198-8321 (R1-F4) — Every hold from the grip event to release for the walk under way, the fresh order and the waiting order: first and last frame, farthest travel of both bodies, accounts, walk identity.
- `source` evidence/black-tentacles-mounted/runs/20261226T232312Z-mounted-held.json:6474-6794 (R1-F5) — Original order, goal, end, activation, pair, movement time against price, and the spoilt copies with the reason for each rejection.
- `source` evidence/black-tentacles-mounted/contract-receipt.txt (R1-F6) — The product DLL of the tested package resolves every bound member, the generation check and the report text in all five pinned releases. Loaded identities and hooks on DATA: "binding" in each launch.
- `source` evidence/black-tentacles-mounted/safety-receipt.txt (R1-F7) — Captured suite: commit, script hashes, 268 named checks, 126 of 126 required scenarios, duration and exit code.
- `source` planning/BLACK-TENTACLES-ACCEPTANCE.md:221-246 (R1-F8) — Corrected case-to-session mapping, withdrawn distances and the limits of the historical statements.

**Evidence references:**
- planning/BLACK-TENTACLES-ACCEPTANCE.md
- planning/BLACK-TENTACLES-DECISIONS.md
- docs/BLACK-TENTACLES.md
- CHANGELOG.md (Unreleased)
- evidence/black-tentacles-mounted/runs/
- evidence/black-tentacles-mounted/safety-receipt.txt
- evidence/black-tentacles-mounted/contract-receipt.txt
- tools/LoaderCompatHarness/BlackTentaclesHoldWatch.cs
- tools/LoaderCompatHarness/BlackTentaclesMountedTravelProbe.cs

**Prior findings to assess:** `R1-F1`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`, `R1-F7`, `R1-F8`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
