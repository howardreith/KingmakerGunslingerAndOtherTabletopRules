<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-mounted-0230-20261226151449-1540 key=r03-request part=1/1 sha256=fe5e16032a5709db8db0c509f047006384a5b7771ab58cfeb5dfb253322cde1a -->
### Claude — review request — round 3 — candidate `1c6ecf38a9`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-black-tentacles-mounted-0230-20261226151449-1540-r03-063378` |
| Checkpoint | `final` (final) |
| Candidate H | `1c6ecf38a9060c4d24b8084c78f109cb822983f6` |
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

Round 3 of docs/missions/BLACK-TENTACLES-MOUNTED-MISSION.md. No product change since round 2; the tested package is still bt-fix-322. The observer now gives every order the same place, direction, activation budget and a new grip, and the old and the repaired build were run again with that one observer. On the old build the held pair moves 2.000 m (direct call), 2.000 m (dispatched click), 2.794 m (towards the edge), 1.200 m (free step), 4.492 m (approach), 4.533 m (charge) and about 2 m in real time while the rider is in the grip; on the repaired build 0.000 m in every hold, with no price, all five launches passing. SELF-REVIEW: re-read MountedEscape.cs for fail-closed behavior (a missing member or partial install leaves all hooks inert; an exception answers as Mounted Combat would and is reported once), for state (none is kept about a pair) and for scope (text of the report, turns, live field, exact pair). Corrected on the way: the horse's direction was missing from the restored start, which only the observer's own reach check showed; those two runs are recorded and classified. REMAINING LIMITS: 0.3.0 never run; 0.2.22, 0.2.23 and 0.2.30 not run with this repair; no stock mount such as the Bear, no save while only the rider is held, no other mods beside. planning/BLACK-TENTACLES-ACCEPTANCE.md is the record.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-black-tentacles-mounted-0230-20261226151449-1540 --gate focused -- -Filter black-tentacles | yes | pass | 5.7 s | 18 tests. Production compilation and the related domain tests on the candidate. Not native qualification. |
| scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1 -ListChecks | yes | pass | see receipt | Receipt in evidence/black-tentacles-mounted/safety-receipt.txt. |
| scripts/compatibility/loader-compat/Test-MountedContract.ps1 -ProductDll <DLL of bt-fix-322> | yes | pass | see receipt | All five releases, offline. 0.3.0 was never run in a game. |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-fix-322 (12c37dea8) | yes | pass | about 6 min | Package ddf735706796..., DLL 932f6c473e6d..., strict package validation. Later commits change only the observer, records and notes. Never a release. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted-held (run 20261227T003618Z) | yes | pass | 165+201+119+99+134 s | The decisive run on the repaired build, observer 16b179ba2. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted-held (run 20261227T002357Z) on the OLD build 0ae830a8d407 | no | fail | 161+211+120+98+130 s | The reproduction with the same observer. It is meant to fail and does; arrival passes. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted-held (run 20261226T235817Z (old build) and 20261227T001043Z), first matched pair | no | fail | about 12 min each | Failed in the attack launch on the observer: the direction of the horse was not restored. Every hold of the repaired build was 0.000 m. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted-edges (run 20261226T231550Z) | yes | pass | 112+92+90 s | Delayed case to arrival, spent action, mode switch with a second pair. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted-controls (run 20261226T220927Z) | yes | pass | 113+93+83 s | Both held with both release orders, rider only, unmounted companion. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted, -ordinary and -real (run 20261226T222644Z, 232109Z, 223109Z) | yes | pass | 117 / 96 / 112 s | Queued walk through failure and retry; free riding in turns; real-time attacks and Auto choice. |
| Six runs that failed on the observer alone, kept as records | no | fail | see records | 20261226T212459Z, 215803Z, 221440Z, 222122Z, 222905Z, 230412Z; reasons in the acceptance notes. No held pair moved on the repaired build in any of them. |

**Evidence delta (new since the previous review):**
- `source` evidence/black-tentacles-mounted/runs/20261227T002357Z-mounted-held.json:5462-5595 (R1-F3) — Old build, directly after an order that had carried the pair 2.000 m away: found shows 0.000 m from the place and direction, both in reach, nothing spent, a new grip; ignored=true, clicked=false; the ordered attack strikes without travel.
- `source` evidence/black-tentacles-mounted/runs/20261227T002357Z-mounted-held.json:2402-2579 (R1-F3) — Old build: start, goal, selection, ignored=false, clicked=true and 2.000 m in the grip. sameRoute in the same launch compares the start and goal of the four 2 m attempts.
- `source` evidence/black-tentacles-mounted/runs/20261227T003618Z-mounted-held.json:2122-2305 (R1-F3) — Repaired build: the same start and goal, the click dispatched as before, 0.000 m, nothing paid.
- `source` evidence/black-tentacles-mounted/runs/20261227T002357Z-mounted-held.json:6017-6377 (R1-F3) — Old build: the ride after the release starts with nothing spent, although the walk of the next-turn attempt had used movement before.
- `source` planning/BLACK-TENTACLES-ACCEPTANCE.md:164-192 (R2-F1) — The replaced table, the grip as its boundary, and the ignored clicks on both builds.
- `source` planning/BLACK-TENTACLES-ACCEPTANCE.md:247-253 (R2-F1) — The earlier comparisons classified: 3.805 m of 4.527 m in the grip, the attack approach of 1.513 m, inherited movement, and what still stands.
- `source` evidence/black-tentacles-mounted/runs/20261227T003618Z-mounted-held.json:1721-1975 (R2-F2) — The free step with its allowance at the click and 17 spoilt copies, longerThanAStep among them.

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

**Prior findings to assess:** `R1-F3`, `R2-F1`, `R2-F2`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
