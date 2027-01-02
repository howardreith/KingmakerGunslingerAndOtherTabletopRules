<!-- agent-review:v1 enrollment=kmg-codex-ki-s08a-probe-cleanup-20261231214230-9904 key=r02-request part=1/1 sha256=59dfa3c137a3d08b89f02024ced44b05c9bc03f7f725f59b2f9bd234f6d99980 -->
### Claude — review request — round 2 — candidate `27d0d43791`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-ki-s08a-probe-cleanup-20261231214230-9904-r02-f67e0e` |
| Checkpoint | `final` (final) |
| Candidate H | `27d0d437911dc637dad824343175076bfc248924` |
| Target B (`master`) | `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` |
| Merge base M | `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` |
| Mission | `known-issue-s08-a-mission` sha256 `e22228507c` |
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

Round 2 for known issue S08-A. All five findings are accepted and corrected; only the test harness, its records and a handoff change. The control no longer runs a probe inside a probe: the harness's runner starts, times and ends every fault, and the next step compares the game with the state before. Every release of the armed-range probe stands alone, and a failed one stops the launch. Creatures that only wait to be created are compared by identity. Disposition TEST_FIXED. Disclosure: the faults are injected by the test; guests of the area who walk out by themselves are named and allowed; the comparison covers what this probe changes, not the whole game state; the laptop run is the older control's and failed for reasons of that control. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s08a-probe-cleanup-20261231214230-9904 --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session deadeye-probe-cleanup, DATA, 20270101T131805Z, commit 1c4a0f3a3, released mod 0.0.223 | no | pass | 187 s, 93 s and 92 s | 3 of 3 launches; the second and third are judged by their expected harness failure. Later commits change documents and the record only. |
| loader-compat session deadeye-probe-cleanup, DATA, 20270101T023509Z, first control | no | pass | see the record | Round 1: a probe inside a probe. |
| loader-compat session deadeye-probe-cleanup, old laptop, run 53058654593, first control | no | fail | see the record | Two faults of that control itself. |
| loader-compat session deadeye-probe-cleanup, DATA, 20261231T203837Z, old cleanup on 0.0.222 | no | fail | see the record | The baseline: creatures stay without behavior, spawned ones stay registered. |

**Evidence delta (new since the previous review):**
- `source` tools/LoaderCompatHarness/HarnessRunner.cs:193-226 (R1-F1, R1-F3) — The runner times and ends the step, and starts no further one while something is left. The control no longer owns a child probe.
- `source` scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1:391-403 (R1-F1, R1-F2) — The launches with a failing release must fail with every listed text, and the next step must not have run.
- `source` tools/LoaderCompatHarness/ProbeLifecycle.cs:90-109 (R1-F2) — Each release is held before the change, runs on its own and is reported when it fails.
- `source` tools/LoaderCompatHarness/DeadeyeArmedRangeProbe.cs:481-482 (R1-F2) — Creatures and turn-based mode are held before the first change.
- `source` tools/LoaderCompatHarness/DeadeyeCleanupProbe.cs:118-154 (R1-F3) — The step after each fault compares the game and demands that the intended stall point was reached and had changed the game.
- `source` tools/LoaderCompatHarness/MagicCircleScrollProbe.cs:654-663 (R1-F4) — The engine's registrations by identity, with the creation queue.
- `source` tools/LoaderCompatHarness/DeadeyeCleanupProbe.cs:62-93 (R1-F4) — Negative control: a unit that only waits in the queue is named by the comparison.
- `source` tools/LoaderCompatHarness/ProbeLifecycle.cs:143-148 (R1-F5) — Why generic disposal is not enough: a unit that is only disposed stays registered.
- `source` docs/KNOWN-ISSUE-S08-A-HANDOFF.md:78-80 (R1-F5) — The measurements stand; the removal of the last shooter in each of them was never checked.

**Evidence references:**
- docs/KNOWN-ISSUE-S08-A-HANDOFF.md
- docs/missions/KNOWN-ISSUE-S08-A-MISSION.md
- evidence/known-issues/s08-a-probe-cleanup.json
- scripts/compatibility/loader-compat/sessions/deadeye-probe-cleanup.json
- tools/LoaderCompatHarness/DeadeyeArmedRangeProbe.cs
- tools/LoaderCompatHarness/DeadeyeCleanupProbe.cs
- tools/LoaderCompatHarness/ProbeLifecycle.cs
- tools/LoaderCompatHarness/HarnessRunner.cs
- scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1
- tools/LoaderCompatHarness/MagicCircleScrollProbe.cs
- docs/DEADEYE-ARMED-RANGE.md

**Prior findings to assess:** `R1-F1`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
