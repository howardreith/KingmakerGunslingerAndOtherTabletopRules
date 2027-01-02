# Known issue S08-A: a failed armed-Deadeye probe left things behind in the game

1 January 2027, branch `codex/ki-s08a-probe-cleanup`. Disposition: `TEST_FIXED`. Corrected after review rounds 1 and 2.

Players are not affected. Only the test harness changes.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223), merged into this branch; intake was at `bfa1090a6` (v0.0.222).
- **Excluded**, and left alone: #303 (Eldritch Archer Ranged Spellstrike) and #331 (CMI Supplement).
- **Ownership at intake** (31 December 2026): the open drafts were #303, #329 and #331. #329 has landed since, as v0.0.223.
- **Ownership at handoff** (1 January 2027, 21:26, `master` at `2b7528ee5`): the open drafts of others were #303 (`664ef57df`), #331 (`3e0ad71f6`), #341 (`ed3ec0500`), #349 (`fbd26cbd3`), #350
  (`b65958930`) and #351 (`d56f29362`); the drafts of this mission were #332 to #339, #342 and #344 to #348.
- Shared file: the harness's list of scripts and shared cleanup (`DeedLifecycleProbes.cs`) with #303, #331, #336, #339, #341, #342, #344, #345, #347, #349 and #350. None of them changes
  how this probe is ended.
- v0.0.223 (#329) already repaired one of the three gaps: a script that is stopped at a wait now ends first. This branch uses that repair and
  adds the other two.
- Changed: `DeadeyeArmedRangeProbe.cs`, the shared probe cleanup in `DeedLifecycleProbes.cs`, the control `DeadeyeCleanupProbe.cs`, its session file and the
  record in `DEADEYE-ARMED-RANGE.md`.

## Cause and change

| Left behind after a failure | Now |
|---|---|
| Creatures without their behavior, if the setup itself failed | Read before anything changes, restored however the probe ends |
| A temporary wall, the turn-based setting and a subscription, if a step ran out of time | Released by the probe's owner, also then (the iterator repair came with v0.0.223) |
| Spawned creatures that stay in the game's list | Removed in the same way as after a success |
| One release that fails could hide or skip the others | Each release stands alone; a failed one is reported and the launch stops |

## Proof

The session `deadeye-probe-cleanup` no longer runs one probe inside another. Every fault is a step of its own that the harness's runner starts, times and
ends. The step after it compares the game with the state before the faults: creatures, which of them have no behavior, creatures that
only wait to be created, subscriptions, the temporary wall, the turn-based setting, the fight and the pause.

DATA, run `20270102T010309Z`, released mod 0.0.223, loader 0.31.1, test mod of commit `1ce572dd1`: **pass**, all five launches (199, 104, 103, 104 and 99 s).

**First launch.** Each time the next step compares twice: at once, and after the game has run for another second.

| How the probe ends | In the game at that moment | Found by both comparisons |
|---|---|---|
| Its setup fails | 24 creatures without behavior, 2 new ones in the queue | Nothing left, both new ones registered nowhere |
| An error in mid-step | 26 without behavior, 2 new ones, the wall, the subscription, turn-based mode, a fight | Nothing left |
| The runner's time limit | 24 without behavior, 2 new ones, the wall, the subscription, turn-based mode, a fight | Nothing left |
| It succeeds, as an ordinary case after the three faults | - | Nothing left |

**Four launches that have to stop.** The harness has to fail in each, and the session checks with which message and that the next step did not run.

| What goes wrong | Who finds it, and when | Result |
|---|---|---|
| The probe succeeds, and one release fails | One comparison while the probe is being ended, none later | Everything else given back; "not restored" |
| An error in mid-step, and one release fails | The same | The same, and the error is still the first thing reported |
| A release forgets one creature and reports nothing | The next step, twice | The forgotten creature is named both times; "not restored", although that step may go on after an ordinary failure |
| The comparison itself cannot be made | The next step | "The comparison did not finish"; "not restored" |

- **The time limit is the runner's.** The step has 45 seconds and waits at its stall point; the runner reports `step timeout after 45s` and ends the probe. The
  comparison also demands that the stall point was reached, so an earlier, unrelated timeout fails.
- **Creatures in the queue.** While the game is paused, a new creature only waits to be created and is missing from the game's list. The first step puts
  one there on purpose: the comparison must name it, and must be clean after its removal. The creatures of each fault are then looked up by their identity.
- **A release that fails.** In two launches the release of the turn-based mode is made to fail, once after an ordinary end and once after an error. Each time
  the other releases still run, the first error is kept, the failure is reported, and the runner does not start the next step.
- **A comparison that finds something.** It counts as a failed release of its own step, and so does one that does not finish. An ordinary wrong result of a test does not:
  there the launch goes on and fails at its end.
- Some guests of this area walk out by themselves; one did while no probe ran, and four more by the end. The first step watches the area with no probe.
  The comparison names those who leave and accepts only that: a dead one, or a new one that stays, fails.
- The test mod was rebuilt from the committed source and is byte for byte the one that ran; the receipt is in the evidence.
- Restoration after every session, observed: the saves and mod installation of the machine are unchanged, its registry settings have the same hash as
  before (this includes the resolution), the transaction is completed. The sessions used disposable copies of the game.
- All values: [evidence](../evidence/known-issues/s08-a-probe-cleanup.json). Wide gate (`-Filter .`): 0 failures; the count is in the controller's record.

## Earlier runs

Round 2 (DATA, `20270101T131805Z`, test mod of `1c4a0f3a3`, 187, 93 and 92 s) passed with the first three launches. Its comparison did not yet stop a launch that it found unclean.

The runs below are older. They ran one probe inside another and ended the inner one directly at its stall point. So they show the cleanup of the probe, and not the runner's own timeout.

| | Old cleanup, released 0.0.222 | First control, released 0.0.223 |
|---|---|---|
| Run on DATA | `20261231T203837Z`: fails as expected | `20270101T023509Z`: pass |
| Failed setup | 25 creatures stay without behavior | Nothing left |
| Error in mid-step | The same, and two spawned creatures stay | Nothing left |
| Step runs out of time | Four spawned creatures stay by then. The fault itself was not reached | Nothing left |
| The ordinary case afterwards | Fails: the turn never comes | Passes |

- The wall, the setting and the subscription that stay after a timeout were not seen in the old run, which got stuck before that fault. That gap is known from the code.
- Old laptop, run 53058654593 (`test-failed`): two faults of the first control itself. Turn-based mode is on by default there, and the turn display got stuck.
- Two still earlier versions of the control failed on DATA for reasons of their own. All are in the record.

## Limits

- **The historical range sessions.** Their measurements stand. Their three successful runs did not time out or fail, so the first two gaps cannot have had an effect there. But each
  of them also disposed one more shooter in the old way at its end, and nobody checked that it was removed. It was the last thing before the game
  process ended. `DEADEYE-ARMED-RANGE.md` now says so.
- The comparison covers what this probe changes. It is not a check of the whole game state.
- Rollback: revert this branch. Nothing is saved.
