<!-- agent-review:v1 enrollment=kmg-codex-ki-s08a-probe-cleanup-20261231214230-9904 key=r01-request part=1/1 sha256=b561c4f833c8159a264fe7a3471eca993112ae0c695c001a3321aa94530b051e -->
### Claude — review request — round 1 — candidate `0c7f7e6192`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-ki-s08a-probe-cleanup-20261231214230-9904-r01-bb6d91` |
| Checkpoint | `final` (final) |
| Candidate H | `0c7f7e61929c41564d20a9839e17fb4bf906715c` |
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

Known issue S08-A. Disposition TEST_FIXED; only the test harness changes. The armed-Deadeye probe now gives back what it changed when its setup fails, when a step throws and when a step runs out of time: creatures' behavior, spawned creatures, subscriptions, the temporary sight segment and the turn-based setting. #329 had already repaired the iterator part in v0.0.223; this branch builds on it and adds the setup boundary and the removal of spawned units. A new control injects the three faults, compares the game before and after, and then runs the ordinary case. It fails with the old cleanup and passes with the repair on released 0.0.223. Self-review: I read the whole diff, its callers and every native observation. Disclosure: the old run got stuck before its timeout fault, so that gap is confirmed as closed but was not reproduced; the laptop run failed through two faults of the control itself, which are corrected, and was not repeated there. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s08a-probe-cleanup-20261231214230-9904 --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session deadeye-probe-cleanup, DATA, 20270101T023509Z, harness a39e4456e, released 0.0.223 | no | pass | 145 to 215 s | Three faults and one ordinary case. Later commits change documents and the record only. |
| loader-compat session deadeye-probe-cleanup, DATA, 20261231T203837Z, old cleanup, released 0.0.222 | no | fail | 145 to 215 s | Shows two of the three gaps. |
| loader-compat session deadeye-probe-cleanup, old laptop, run 53058654593 | no | fail | 145 to 215 s | Nothing left behind; two faults of the control itself, since corrected. |

**Evidence references:**
- docs/KNOWN-ISSUE-S08-A-HANDOFF.md
- docs/missions/KNOWN-ISSUE-S08-A-MISSION.md
- evidence/known-issues/s08-a-probe-cleanup.json
- docs/DEADEYE-ARMED-RANGE.md
- tools/LoaderCompatHarness/DeadeyeCleanupProbe.cs
- tools/LoaderCompatHarness/DeadeyeArmedRangeProbe.cs
- tools/LoaderCompatHarness/DeedLifecycleProbes.cs
- scripts/compatibility/loader-compat/sessions/deadeye-probe-cleanup.json

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
