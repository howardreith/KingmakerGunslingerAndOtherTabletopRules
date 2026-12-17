<!-- agent-review:v1 enrollment=kmg-codex-272-refusal-log-by-route-20261217182958-119e key=r01-request part=1/1 sha256=71b3df3807821a23ac029abd1f451c06c8d979f580ca119ee8f7544982f845e9 -->
### Claude — review request — round 1 — candidate `e898d91796`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-272-refusal-log-by-route-20261217182958-119e-r01-defb0c` |
| Checkpoint | `final` (final) |
| Candidate H | `e898d917965e46119dd7297fff8e98e56aef56ef` |
| Target B (`master`) | `1e8488a793d6531af890e90d754465fc6585a8e6` |
| Merge base M | `1e8488a793d6531af890e90d754465fc6585a8e6` |
| Mission | `issue-272-refusal-log-mission` sha256 `89da02feaf` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `70056896-4d6d-429c-a58b-3430f1aa4758`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 1 of 5 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Fixes #272. FirearmUseEligibility.Refused kept one LoggedRoute, last-logged time and suppressed count per character, so alternating routes bypassed the interval and one route's suppressed repeats were reported on another route's line. Following the owner packet, the bookkeeping moves into FirearmRefusalLog (FirearmUsePolicy.cs, compiled into production and the domain tests): a per-character Dictionary keyed by the exact route (StringComparer.Ordinal), each route holding a nullable last-logged time and a long suppressed count; only an emitted line clears its own route's count; the interval and backwards-clock rule are FirearmUsePolicy.ShouldWarn; the route-blind ShouldLog is removed. Refused keeps the ConditionalWeakTable per-character ownership, unthrottled null-unit logging, the use.denied-no-grit event and fields, the Denied/LoggedRefusals distinction, one banner clock per character across routes, and lets a suppressed log entry reach the banner decision (preview and round-limit stay silent). Reproduction: with patch 1 only (extraction + extended test on the old single-route rule) the focused gate compiled production, selected 1 of 3462 tests and failed with 'The controller must not inherit the attack route's repeat.' (the 11 s row); after patch 2 the pistolero-repairs filter passes 10/10. Self-review: read the full diff, every Refused caller (routes are fixed literals or a literal prefix plus full-attack/single-attack, so each dictionary is bounded at about 12 entries), the harness consumers of LoggedRefusals (PistoleroBrainProbe, GunChemistOrderControls: the new rule emits a subset of the old rule's lines, so their caps cannot newly fail), and source-text tests of the changed files. Corrections beyond the packet: the Refused comment now states the per-route rule; the packet's test edit had dropped the check that Refused uses the tested log, so the source contract now requires clock.Log.TryLog(route, now, out repeats) together with repeatsNotLogged= (replacing the removed ShouldLog wiring check). Process note: the first controller verify on e898d9179 was launched from PowerShell 7 and failed in 0.6 s before compiling (Get-FileHash not found in the gate's Windows PowerShell child, an inherited module-path problem); rerun from Bash it passed. Limits: engine-free domain evidence only; no repository wrapper, exact-reference Release build, package validation or native/in-game observation was run (none requested; no gameplay change).

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment kmg-codex-272-refusal-log-by-route-20261217182958-119e --gate focused -- -Filter pistolero-repairs | yes | pass | 2.5 s (incremental build; a cold local run of the same gate took 19.7 s) | Production compilation and 10 of 3462 domain tests (pistolero-repairs.*), including firearm-shot-restricted-per-shot and firearm-use-requires-class-grit (ShouldWarn). Receipt focused#4d03ace612. Engine-free. |
| scripts/Invoke-KmgGate.ps1 -Filter 'pistolero-repairs.firearm-shot-restricted-per-shot' with patch 1 only (old single-route bookkeeping) | no | fail | 22 s | Fails by design: reproduces #272. Production compiled; 1 of 3462 selected; FAIL 'The controller must not inherit the attack route's repeat.' Local state only, not committed. |
| scripts/test-domain.ps1 -SkipRepositoryValidation (complete domain suite, worktree content identical to e898d9179) | no | pass | 74 s | 3462 of 3462 pass. Repository-wrapper validation skipped; native-contract IL and bodyguard IL inputs copied from worktrees/publish-master. |

**Evidence references:**
- src/KingmakerGunslinger/Firing/FirearmUsePolicy.cs
- src/KingmakerGunslinger/Firing/FirearmUseEligibility.cs
- tests/KingmakerGunslinger.DomainTests/PistoleroRepairsTests.cs
- docs/missions/ISSUE-272-REFUSAL-LOG-MISSION.md
- docs/PISTOLERO-PLAYTEST-REPAIRS.md (Bounded logging everywhere: per-route rule the code now matches)
- https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/issues/272
- Lab-local logs: C:/Dev/KingmakerGunslingerLab/private/issue-272/repro-gate-patch1.log (FAIL before), fix-gate-pistolero-repairs-refined.log, complete-domain-suite.log

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
