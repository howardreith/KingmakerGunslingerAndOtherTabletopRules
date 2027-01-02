<!-- agent-review:v1 enrollment=kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a key=r04-request part=1/1 sha256=ccdc96496f14a55cd851f56f72314035d81033c9d3d8bf098601b0a605cdd838 -->
### Claude — review request — round 4 — candidate `4fd8a58f5c`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a-r04-d7584f` |
| Checkpoint | `final` (final) |
| Candidate H | `4fd8a58f5c043b2d8d3753454807c672a74b0b0d` |
| Target B (`master`) | `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` |
| Merge base M | `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` |
| Mission | `known-issue-s02-a-mission` sha256 `b28e0b5644` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `ec693ee5-de92-41fa-972f-ce1b51fd95d3`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 4 for known issue S02-A. The one open finding is accepted. A reader without the product now gets a save only if exactly that label was written by a confirmed launch whose save step really completed: labels may not repeat in another case, and no step may be expected to fail. Both of your examples are offline checks. The session without the product was run again on the old laptop with this runner and passed. Disposition EXTERNAL is unchanged; no gameplay change. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| powershell -File scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1 | no | pass | about 18 s | 367 passed, 0 failed, 167 of 167 required scenarios. |
| loader-compat session saved-form-longsword-game-only, old laptop, 20270102T045155Z | no | pass | 123 s, 114 s, 119 s | With the final runner. |
| loader-compat session saved-form-longsword-game-only, DATA, 20270101T174935Z | no | pass | 163 s, 122 s, 139 s | Round 2 run, unchanged. |
| loader-compat session saved-form-longsword-alone, DATA, 20270101T175709Z | no | pass | 177 s, 170 s, 173 s | Round 2 run, unchanged. With this mod. |
| loader-compat session weapon-bonus-saved-form-alone, DATA, 20270102T005855Z | no | pass | 101 s, 106 s | Round 2 run, unchanged. |

**Repair diagnosis for R1-F5**
- underlying blocker — The guard decided that a save was clean from facts about a launch (which mods were active, a passed report, a fresh file), not from one proven link between the requested label, the launch that wrote it and the completed save step.
- why repairs failed — Round 2 listed the requests and mods that were not allowed, but did not ask whether the writer was really clean. Round 3 added a receipt from the writer, but kept it in a PowerShell table, which ignores case, while the admission check compared case. It also read Done as completed, although the test mod writes Done for a step that failed as expected (tools/LoaderCompatHarness/HarnessRunner.cs, expectFailure). Each time we tested the example that had been named, not the rule behind it.
- required property — A launch without the product loads $written:<label> only if the last launch that was to write this label, in any case, ran with the test mod alone, had no problem, and reported exactly one save step of exactly that label that really completed; and the file is unchanged. In every other case the launch does not start.
- changed approach — One label identity everywhere: admission refuses labels that repeat in any case, receipts are kept in an ordinal table, and the lookup compares exactly whatever table it is given. Every attempt to write a label first takes away earlier receipts of it in any case, so a failed writer cannot leave an older one usable. A completed save is now read from the fields failure and expectedFailure, which must both be present and empty, and a session without the product may not use expectFailure on any step at all. The neighbours were looked at too: fixture saves, labels with other characters, several files of one label, a label that the same launch only writes later, steps not on the list, and ordinary sessions, which keep their old lookup.
- new evidence — The two examples were given to the functions of both versions in Windows PowerShell 5.1, with real files in an empty folder. At 109f490e2: clean control released; second writer KMGFORM1 without identity, reader asks KMGFORM1: released Manual_1_kmgform1.zks; fresh file with Done and an expected timeout: released Manual_2_kmgform2.zks. At 5730476a1: clean control released; both examples withheld, and a reader that asks kmgform1 after the failed second writer is withheld as well. The same cases are in Test-LoaderCompatSafety.ps1 (omission-receipt-of-another-case-withheld, omission-expected-save-timeout-withheld, omission-save-told-to-fail-withheld, omission-save-without-outcome-withheld, omission-clean-writer-confirmed-again). The session without the product then passed in the game with this runner (job 53244765758).

**Evidence delta (new since the previous review):**
- `source` tools/LoaderCompatHarness/HarnessRequest.cs:60 (R1-F5) — The step option behind your second path. A session without the product may no longer use it on any step.
- `source` scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:725 (R1-F5) — The list of confirmed saves now compares labels exactly; PowerShell's own table was the cause of the first path.

**Evidence references:**
- docs/KNOWN-ISSUE-S02-A-HANDOFF.md
- docs/missions/KNOWN-ISSUE-S02-A-MISSION.md
- evidence/known-issues/s02-a-saved-form-weapon.json
- scripts/compatibility/loader-compat/LoaderCompat.Common.ps1
- scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1
- scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1
- tools/LoaderCompatHarness/HarnessRequest.cs
- tools/LoaderCompatHarness/HarnessRunner.cs

**Prior findings to assess:** `R1-F5`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
