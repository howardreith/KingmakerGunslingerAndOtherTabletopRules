# Known issue S08-A: a failed armed-Deadeye probe left things behind in the game

1 January 2027, branch `codex/ki-s08a-probe-cleanup`. Disposition: `TEST_FIXED`. Corrected after review round 1.

Players are not affected. Only the test harness changes.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223), merged into this branch; intake was at `bfa1090a6` (v0.0.222).
- **Excluded**, and left alone: #303 (Eldritch Archer Ranged Spellstrike) and #331 (CMI Supplement). Open pull requests, second check on 1 January 2027, 08:25 (all drafts;
  `master` unchanged at `2b7528ee5`): #303 (`664ef57df`), #331 (`6cbb4ec00`), #332 (`fba749676`), #333 (`3080939da`), #334 (`302c69a37`), #335 (`d1e2ee1c5`),
  #336 (`396b45f2c`), #337 (`3a674eddf`), #338 (`ffc9a392a`), #339 (`231374760`), #341 (`d9d8d7d99`), #342 (`393deb3e3`), #344 (`fa1ddca94`).
- Shared file: the harness's list of scripts and shared cleanup (`DeedLifecycleProbes.cs`) with #303, #331, #336, #339, #342 and #344. None of them changes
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

DATA, run `20270101T131805Z`, released mod 0.0.223, loader 0.31.1, test mod of commit `1c4a0f3a3`: **pass**, all three launches (187, 93 and 92 s). In the second and
third the harness has to fail, and the session checks with which message.

| How the probe ends | In the game at that moment | At once afterwards, and one second later |
|---|---|---|
| Its setup fails | 24 creatures without behavior, 2 new ones in the queue | Nothing left, both new ones registered nowhere |
| An error in mid-step | 26 without behavior, 2 new ones, the wall, the subscription, turn-based mode, a fight | Nothing left |
| The runner's time limit | 24 without behavior, 2 new ones, the wall, the subscription, turn-based mode, a fight | Nothing left |
| It succeeds, as an ordinary case after the three faults | - | Nothing left |
| It succeeds, one release fails (own launch) | 26 without behavior, 2 new ones, the wall, the subscription, turn-based mode, a fight | Everything else given back; "not restored"; the next step did not run |
| An error in mid-step, one release fails (own launch) | The same | The same, and the error is still the first thing reported |

- **The time limit is the runner's.** The step has 45 seconds and waits at its stall point; the runner reports `step timeout after 45s` and ends the probe. The
  comparison also demands that the stall point was reached, so an earlier, unrelated timeout fails.
- **Creatures in the queue.** While the game is paused, a new creature only waits to be created and is missing from the game's list. The first step puts
  one there on purpose: the comparison must name it, and must be clean after its removal. The creatures of each fault are then looked up by their identity.
- **A release that fails.** In two launches the release of the turn-based mode is made to fail, once after an ordinary end and once after an error. Each time
  the other releases still run, the first error is kept, the failure is reported, and the runner does not start the next step.
- Some guests of this area walk out by themselves; one did while no probe ran, and four more by the end. The first step watches the area with no probe.
  The comparison names those who leave and accepts only that: a dead one, or a new one that stays, fails.
- The test mod was rebuilt from the committed source and is byte for byte the one that ran; the receipt is in the evidence.
- Restoration after every session, observed: the saves and mod installation of the machine are unchanged, its registry settings have the same hash as
  before (this includes the resolution), the transaction is completed. The sessions used disposable copies of the game.
- All values: [evidence](../evidence/known-issues/s08-a-probe-cleanup.json). Wide gate (`-Filter .`): 0 failures; the count is in the controller's record.

## Earlier runs, with the first control

They ran one probe inside another and ended the inner one directly at its stall point. So they show the cleanup of the probe, and not the runner's own timeout.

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
