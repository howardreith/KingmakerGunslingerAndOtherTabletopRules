<!-- agent-review:v1 enrollment=kmg-codex-ki-s08a-probe-cleanup-20261231214230-9904 key=r01-dispositions-02e8468c19 part=1/1 sha256=02e8468c19342a5783e09f86d0ed3eaf447bd8b4c4e8bee78d3d4c3647d6403e -->
### Claude — finding dispositions — round 1

Candidate after corrections: `27d0d437911dc637dad824343175076bfc248924`

- **R1-F1** — `fixed` — commits: `27d0d43791`
  tools/LoaderCompatHarness/HarnessRunner.cs:193-226, scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1:391-403. The nested control is gone: each fault is a step that the runner starts, times and ends, and the comparison is the next step. With a failing release the report says not restored and the next step does not run, in two launches.
- **R1-F2** — `fixed` — commits: `27d0d43791`
  tools/LoaderCompatHarness/ProbeLifecycle.cs:90-109, tools/LoaderCompatHarness/DeadeyeArmedRangeProbe.cs:481-482, scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1:391-403. The release of turn-based mode was made to fail after an ordinary end and after an error: everything else was given back, the original error is reported first, then the failed release, isolation is false and the launch stops.
- **R1-F3** — `fixed` — commits: `27d0d43791`
  tools/LoaderCompatHarness/HarnessRunner.cs:193-226, tools/LoaderCompatHarness/DeadeyeCleanupProbe.cs:118-154. The step runs into the runner's own limit ("step timeout after 45s") while it holds 24 silenced creatures, 2 new ones, the wall, the subscription, turn-based mode and a fight. Afterwards nothing is left, and an ordinary case passes in the same launch.
- **R1-F4** — `fixed` — commits: `27d0d43791`
  tools/LoaderCompatHarness/MagicCircleScrollProbe.cs:654-663, tools/LoaderCompatHarness/DeadeyeCleanupProbe.cs:62-93. Both creatures of the failed setup were in the creation queue at the fault and are registered nowhere afterwards, at once and one second later.
- **R1-F5** — `fixed` — commits: `27d0d43791`
  tools/LoaderCompatHarness/ProbeLifecycle.cs:143-148, docs/KNOWN-ISSUE-S08-A-HANDOFF.md:78-80; docs/DEADEYE-ARMED-RANGE.md says the same. The timeout repair is credited to v0.0.223, and the limits of the comparison are stated.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s08a-probe-cleanup-20261231214230-9904 --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session deadeye-probe-cleanup, DATA, 20270101T131805Z, commit 1c4a0f3a3, released mod 0.0.223 | no | pass | 187 s, 93 s and 92 s | 3 of 3 launches; the second and third are judged by their expected harness failure. Later commits change documents and the record only. |
| loader-compat session deadeye-probe-cleanup, DATA, 20270101T023509Z, first control | no | pass | see the record | Round 1: a probe inside a probe. |
| loader-compat session deadeye-probe-cleanup, old laptop, run 53058654593, first control | no | fail | see the record | Two faults of that control itself. |
| loader-compat session deadeye-probe-cleanup, DATA, 20261231T203837Z, old cleanup on 0.0.222 | no | fail | see the record | The baseline: creatures stay without behavior, spawned ones stay registered. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
