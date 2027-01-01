# Known issue S08-A: a failed armed-Deadeye probe left things behind in the game

31 December 2026, branch `codex/ki-s08a-probe-cleanup`. Disposition: `TEST_FIXED`.

Players are not affected. Only the test harness changes.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223), merged into this branch; intake was at `bfa1090a6` (v0.0.222).
- Other open PRs, checked at intake and again before handoff (31 December 2026, 21:38), all drafts: #303 (`664ef57df`), #331 (`7af94fca6`),
  #332 (`fba749676`), #333 (`3080939da`), #334 (`71a543ddd`), #335 (`d1e2ee1c5`), #336 (`94993e0d7`), #337 (`3a674eddf`), #338 (`9b469f109`),
  #339 (`2690b8bf7`), #341 (`d9d8d7d99`) and #342 (`7b0c00d75`). Shared are only registration lines in `DeedLifecycleProbes.cs` (#303,
  #331, #336, #339, #342).
- v0.0.223 (#329) already repaired one of the three gaps: a script that is stopped at a wait now ends first. This branch uses that repair and
  adds the other two.
- Changed: `DeadeyeArmedRangeProbe.cs`, the shared probe cleanup in `DeedLifecycleProbes.cs`, a new control probe, its session file and the record in
  `DEADEYE-ARMED-RANGE.md`.

## Cause and change

| Left behind after a failure | Now |
|---|---|
| Creatures without their behavior, if the setup itself failed | Read before anything changes, restored however the probe ends |
| A temporary wall, the turn-based setting and a subscription, if a step ran out of time | The probe's own cleanup runs then too (repaired in v0.0.223, checked here) |
| Spawned creatures that stay in the game's list | Removed in the same way as after a success |

## Proof

The session `deadeye-probe-cleanup` starts the real armed-Deadeye probe four times: with a failed setup, with an error in mid-step, with a step that
runs out of time, and without a fault. Before and after each it compares the game's creatures, which of them have no behavior, the harness's
subscriptions, the temporary wall, the turn-based setting, the fight and the pause.

| | Old cleanup, released 0.0.222 | This branch, released 0.0.223 |
|---|---|---|
| Run on DATA | `20261231T203837Z`: fails as expected | `20270101T023509Z`: pass |
| Failed setup | 25 creatures stay without behavior | Nothing left |
| Error in mid-step | The same, and two spawned creatures stay | Nothing left |
| Step runs out of time | Four spawned creatures stay by then. The fault itself was not reached | Nothing left |
| The ordinary case afterwards | Fails: the turn never comes | Passes |

- **The faults had changed something.** At the moment of the error and of the timeout, the repaired run records two new creatures, 24 without behavior, one
  wall, turn-based mode on, a fight and two further subscriptions; at the failed setup, two spawned creatures, 24 without behavior and one further
  subscription. A fault that changes nothing fails the control.
- **Not shown by the old run:** the wall, the setting and the subscription that stay after a timeout. The old probe got stuck before that fault. That
  gap is known from the code, was repaired by #329, and is only confirmed as closed here.
- Some guests of this area walk out by themselves. The control first watches the area with no probe; one left within seven seconds. Later
  others left, alive. It names them and accepts only that: a dead one, or a new one that stays, fails.
- **Old laptop, run 53058654593** (`test-failed`): nothing was left behind there either, but the control had two faults of its own. Turn-based mode is
  on by default on that machine, so switching it on showed no change; and the turn display got stuck before the timeout. The control now
  starts with that mode off and repeats a stuck fault up to three times. The corrected control was not repeated on the laptop.
- Two earlier versions of the control failed on DATA for reasons of their own. They are in the record too.
- The test harness of the passing run is DLL `e2d3f498…`. Built again from commit `a39e4456e` it is the same file.
- Restoration after every session, observed: the saves and mod installation of the machine are unchanged, its registry settings have the same hash as
  before (this includes the resolution), the transaction is completed. The sessions used disposable copies of the game.
- All values: [evidence](../evidence/known-issues/s08-a-probe-cleanup.json). Wide gate (`-Filter .`): 0 failures; the count is in the controller's record.

## Limits

- Earlier results of the probe stand: none of the gaps occurred in those runs.
- The comparison covers what this probe changes. It is not a check of the whole game state.
- Rollback: revert this branch. Nothing is saved.
