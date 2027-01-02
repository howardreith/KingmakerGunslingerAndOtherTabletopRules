# Armed Deadeye shots can start from two range increments away

Status: merged through #307 and released in v0.0.217.

A player reported that, in turn-based combat, a pistol shooter 23 ft from an enemy walked into the pistol's 20 ft range before firing, with Deadeye armed as well as without it. The report is reproduced on master `c8171700f` and repaired. Deadeye's cost and duration are unchanged ([cost policy](GUNSLINGER-DEADEYE-COST-POLICY.md)).

## Cause

`UnitAttack.GetApproachRadius` returns both units' radii plus the weapon's native range, which is 20 ft for a pistol. The attack command reads it when it is created and when it checks its target. The turn-based preview, the drawn path, the click check, the approach and the start of the attack all use the result. Deadeye was first consulted when the attack was rolled, so the walk had already been ordered.

23 ft can mean two things. Measured between centers, it is 19.72 ft between the edges of two units with 0.5 m radii. That is inside the native reach, and nobody walks in either version. Measured edge to edge, it is beyond the reach, and the old build walks.

## Rule now in force

While the armed state is live, the next direct attack with an early firearm may start up to two printed increments away, edge to edge: pistol 40 ft, musket 80 ft, blunderbuss 20 ft. The printed increment and the touch AC rule are unchanged.

- **Penalty:** the shot takes −2 to hit once, if it is beyond the first increment and only the longer reach made it possible. Kingmaker applies no range penalty of its own.
- **One shot:** if only the armed shot can reach the target, the order is a single attack. Full attacks within normal range are unchanged.
- **Unchanged:** unarmed attacks, scatter cones, shots made by abilities such as Targeting and Dead Shot, charges, advanced firearms, other weapons and other shooters.
- **Consequence to know:** just beyond the normal range, an armed click no longer takes a 5-foot step and then a full attack. It fires one shot from where the shooter stands. The player can still step first. Measured edge to edge with a pistol, this applies at 23 ft but not at 27 ft, where an unarmed click also gives only one shot (see the review batch below).

The code is in `Deeds/DeadeyeReachPolicy.cs` (the rule) and `Deeds/DeadeyeReachRuntime.cs` (the engine patches). Ability, feature and buff texts were updated together under their existing keys. No blueprint IDs, saved data or shared weapon ranges changed.

**Owner decision, 2026-12-23:** the single-shot trade-off is accepted. While armed, a click on a target that only the armed shot can reach fires one shot in place, including where an unarmed click would step and full attack.

## Turn-based ticks and a stale reach (code reading)

Read from the IL of the 2.1.7b `Assembly-CSharp.dll` (MVID `07fa1e4d-8618-41b3-9b8d-faa17d3b26f7`), not observed in play:

- `TickCommandTurnBased` is not a separate route. `UnitActionController.TickCommand` calls it as its first step (IL_0002) and returns if it answers false. Nothing else calls it, and only `TickOnUnit` calls `TickCommand`. The `RevalidateBeforeStart` prefix is on `TickCommand`, so it runs before that gate on every turn-based tick. No second patch is needed.
- For an attack order in the unit's command list, `TickCommand` is also the only place where it approaches its target or starts. A lost armed state is therefore measured again before either can happen. Two abilities handle an attack themselves. `AbilityDeliverAttackWithWeapon` creates, measures and starts it back to back, so nothing can lapse in between. The charge ability runs its own approach, where the armed reach is switched off.
- An ordinary order does not reach the next turn: `TurnController.End` and `Prepare` both interrupt the unit's commands. The exception is a unit's surprise-round turn, where both leave them alone. An order given before that turn can enter it, but still passes through the guarded tick, and the unit's next normal turn interrupts it.
- Without the guard, a turn-based order would be lost rather than fired from too far away. An attack measures its reach again in its first tick after starting (`UnitAttack.OnTick`, `UpdateTarget`). If the target is out of range, it switches to another enemy in reach or is interrupted. Real time is looser: that check still accepts a target up to 5 ft beyond the normal reach, so there an unguarded shot could be fired from that far.
- The guard prevents a wrong start; it does not rescue a turn-based order that is already walking. When such a walk ends short of the new reach, the engine finishes the order without a shot.

## Native observations

A level-one Gunslinger with a loaded production pistol faced a stationary hostile with ordinary AC 18 and touch AC 10. Each turn-based attack trial used the registered Deadeye free action on the shooter's own turn, the turn's hover prediction, and the game's click handler. The harness set the pointer's target; nobody moved a physical mouse. Within a trial only the d20 was fixed. No cooldown was cleared and no attack was forced.

The fixture gave the target extra armor and hit points, held it still, turned off both units' AI, and refilled ammunition and grit between trials. The iterative, charge and real-time rows used base attack bonus 6. The iterative rows also used Rapid Reload, paper cartridges and automatic reload. The charge rows ran the game's charge ability. The start-reach and other-shooter rows only measured a command and fired nothing.

| Turn-based trial | Before (master `c8171700f`) | After |
|---|---|---|
| 23 ft between centers, unarmed | No movement, AC 18, +5 | Same |
| 23 ft between centers, armed | No movement, AC 10, +5 | Same |
| 23 ft edge to edge, unarmed | Walks 3.03 ft, AC 18, +5 | Same |
| 23 ft edge to edge, armed | **Walks 3.03 ft**, AC 10, +5 | **No movement**, AC 10, +3 |
| 30 ft edge to edge, unarmed | Walks 10.32 ft, AC 18, +5 | Walks 10.34 ft, AC 18, +5 |
| 30 ft edge to edge, armed with the last grit | **Walks 10.16 ft**, AC 10, +5 | **No movement**, AC 10, +3 |

The combat log gives the unarmed shot at 23 ft between centers as "Normal AC (23 ft.)", so the distance a player sees is measured between centers. The native approach radius for the armed pistol is 7.096 m before and 13.192 m after. In every row the hover preview predicted correctly whether the shooter would walk. The armed 30 ft shot spent the standard action, kept the move action, fired one round and used up the armed state. The recorded roll was the command's own `LastAttackRule` roll, and the combat log credited touch AC to Deadeye.

| Other trials after the repair | Result |
|---|---|
| Next order from 30 ft, Deadeye used up | Walks 10.33 ft, as unarmed |
| Order from 30 ft after Deadeye expired | Walks 10.33 ft, as unarmed |
| Hover only, armed | Grit and armed state unchanged |
| 15 ft armed | No movement, no penalty |
| 39.9 ft armed, forced miss | No movement, −2, armed state used up |
| 45 ft armed | Walks 5.09 ft to the 40 ft reach, one shot, −2 |
| 30 ft armed with sight blocked | Predicts and makes a walk of 11.87 ft, no shot through the obstruction |
| Musket at 60 ft armed | No movement, −2 |
| Two pistols at 30 ft / pistol and shortsword at 30 ft | One shot, −2; the second pistol keeps its round |
| Two pistols at 15 ft and 18 ft / two iterative attacks at 15 ft | Full attack preserved, no Deadeye penalty |
| Native charge from 35 ft, armed and unarmed | Nearly the same run (15.33 ft unarmed, 15.22 ft armed), same attack bonus, no penalty |
| Real time, 30 ft armed / unarmed | No movement, −2 / walks 10.91 ft |
| Start reach while armed | Pistol 40, musket 80, blunderbuss 20, two pistols 40; empty pistol 20, wrecked pistol 20, crossbow 50 ft |
| Another gunslinger's pistol / this shooter's scatter cone | 20 ft / 15 ft, both unchanged |

The −2 was judged on the whole attack bonus against a matched shot as well as on its own entry.

Limits of these observations: the fixture room has no obstruction on a lane this long, so the blocked line was one temporary segment in the engine's own sight geometry, removed after the trial. In the baseline session, three later rows (blocked sight and both iterative rows) still held the previous trial's shortsword and are not used here. The baseline's second order started at 19.98 ft, where the first had walked to, so it is not a matched trial. The probe now prevents this; the engine refuses to remove a held item during another unit's turn. Turn-based attack orders end with the engine result `Interrupt` in both versions, after their attacks are made.

## Review batch, 2026-12-23: native observations on the final build

Session `20261223T162935Z` ran the whole repaired session again on the final build, `2d0483e39`, with the new trials below. It passed with no findings. Every earlier trial gave the same result, with walking distances within 0.4 ft of the first run. The tables above keep the numbers from the first run.

**The longer reach ends with the armed state (real time).** The order was given from 62 ft edge to edge with 0.88 s of Deadeye left.

| Moment | Start reach held by the order | Armed | Walked |
|---|---|---|---|
| Order given | 40 ft (13.192 m) | Yes | 0 ft |
| Deadeye expires | 40 ft | No | 8.76 ft |
| Next reading, 0.03 s later | 20 ft (7.096 m) | No | 9.07 ft |
| Roll starts | 20 ft | No | 42.55 ft, now 19.98 ft from the target |

The shot used ordinary AC 18 at the full +10, with no Deadeye entry.

**Later attacks in the same order get the normal reach back.** In both rows the reach was 40 ft as the first roll started. It was 20 ft right after that attack, before the game's own next range check, and 20 ft at the second roll.

| Trial | First roll | Right after it | Second roll |
|---|---|---|---|
| Two pistols, 18 ft armed | 40 ft | 20 ft | 20 ft |
| Two iterative attacks, 15 ft armed | 40 ft | 20 ft | 20 ft |

**Range ring.** The turn's own update showed the ring around the same shooter. The probe moved the pointer off the target and read the settled size.

| State | Ring diameter | Reach from the shooter's edge |
|---|---|---|
| Unarmed | 13.192 m | 20 ft |
| Armed | 25.384 m | 40 ft |
| After the shot | 13.192 m | 20 ft |

**What the single shot replaces.** The shooter has two iterative attacks and a pistol. The unarmed rows were recorded without an expectation. They stand in for the old armed movement, because unarmed behaviour is unchanged.

| Edge to edge (between centers) | Click | Full attack offered by the preview | Walked | Rolls | Action cost |
|---|---|---|---|---|---|
| 23 ft (26.28 ft) | Unarmed | Yes | 3.03 ft | 2, full attack | The turn was over afterwards |
| 23 ft (26.28 ft) | Armed | No | 0 ft | 1, touch AC, −2 | Standard action; move action left |
| 27 ft (30.28 ft) | Unarmed | No | 7.27 ft | 1, single attack | The turn was over afterwards |
| 29 ft (32.28 ft) | Unarmed | No | 9.37 ft | 1, single attack | The turn was over afterwards |

The preview column is the turn's own full-attack mode, which decides whether the cursor shows a number of attacks. The game's separate estimate of attacks in a full attack was 2 in the unarmed rows and 1 in the armed row.

So the unarmed click does step and full attack at 23 ft edge to edge, and no longer does at 27 ft. The band starts just beyond 20 ft edge to edge (23.3 ft between centers) and ends somewhere between 23 and 27 ft (26.3 and 30.3 ft). From the code, the game's 5-foot step covers up to 7.5 ft of path, which would put the end near 27.5 ft in a straight line. At 27 ft the drawn path was 7.57 ft, just too long.

**Also played**

| Trial | Result |
|---|---|
| Direct blunderbuss shot from 18 ft, armed (normal reach 10 ft) | No movement, touch AC, −2, one round fired |
| Armed order from 50 ft, stopped with the game's stop order after 1.24 ft | No shot; the same armed state, the grit and the round were all kept |

## Checked by code and domain tests only

- Six `deadeye-reach` domain tests cover the rule itself, not the engine patches. The native trials cover those.
- Retargeting, a weapon swap, a delayed reload or a reused command is measured again before the attack starts and after each shot. Only expiry and the reach after a shot were observed.
- If planning the single shot fails, the order gets its full-attack flag back together with its full list. If a unit has no view, nothing is measured and the start is not judged. Neither failure was provoked in play.
- The real-time allowance of 5 ft for an attack already under way keeps such a shot free of the penalty.
- Targeting, Dead Shot and advanced firearms keep their range. Two pistols with the first one empty, and a weapon with an invalid marker, were only reviewed in code.
- Play alongside other gameplay mods, such as Call of the Wild or ProperFlanking2, was not tested.
- True Grit and Steady Aim have passing domain tests. Their overlap with the longer reach was not played.

## Repaired gaps in the test harness

Three cleanup gaps affected the probe in the sessions below. None affects the product. No script failed or timed out in the three sessions of the table, so the first two gaps cannot have had an effect there. They could have in the three earlier sessions that failed; nobody checked, and each was a game process of its own. The third is different: the shooter of the last scope rows (`ReachSecond`) was still disposed in the old way at the end of every one of them, also after a success. It came last and the game process ended right after it, so no measured row followed it; but those sessions did not check that everything was removed. The second was repaired in v0.0.223 (PR #329), the other two later under known issue S08-A.

- The fixture's units were silenced before the probe's outer `try` began, so an exception in the setup left them without a brain. They are now read before anything changes and restored however the script ends.
- If a step timed out, the harness did not dispose the probe's iterator, so its `finally` blocks did not run. The temporary sight segment, the turn-based setting and the event subscription stayed until the game process ended. Releasing a probe now disposes its script first. This holds for every script of this probe class.
- Units still spawned at that point were only disposed, which leaves them in the engine's list. They are now removed the way the probe removes them when it succeeds.

The session `deadeye-probe-cleanup` makes the setup fail, throws in mid-step and lets the runner's own time limit end a waiting step. After each, the next step compares the game with the state before the faults, including units that only wait to be created. Then one ordinary case runs. Two further launches make one release fail, after an ordinary end and after an error: the other releases must still run and the launch must stop.

Every session runs in a disposable game copy and process, and the session transaction restores the game's settings either way.

## Commands, identities and restoration

- Focused gate: `scripts/Invoke-KmgGate.ps1 -Filter 'deadeye;steady-aim;true-grit;dual-pistols;firearm-order;full-attack-reload;firearm-descriptions;lightning-reload;reload.;paper-reload;ac.'` selected 159 of 3,488 tests, 0 failures, production compiled, at `8eeb4cf77` and again on the final product source (`509595e93`). The complete suite was not run, as the validation policy defers it.
- Package: `scripts/Build-Local.ps1 -DevelopmentPurpose deadeye-armed-range`, 96 selected tests, 0 failures.
- Native sessions: `scripts/compatibility/loader-compat/sessions/deadeye-armed-range-baseline.json` and `-repaired.json` through `Invoke-LoaderCompatSession.ps1`, loader UMM 0.31.1, fixture `KMCS_AFTER_NORMAL_012_MODONLY.zks`, SHA-256 `0be64b3f58a0e0bea1b4951f0f6d145e27fd72e6da566acbf5b0b4aff8eda249`. Gunslinger and the harness were the only active mods.

| | Before | After, first run | After, final build |
|---|---|---|---|
| Producing commit | `c8171700f4cd1fb744dcc7be669ff62bf6c83848` | `37eec1abba53da5fdab97b52609ed64228be4eec` (includes master `8341747ea`) | `2d0483e3906d7d915e975ed3d6511d0ecb6e4a1d` (includes master `8341747ea`) |
| Package SHA-256 | `2e099ff0627b797c5b5b328e0a4e4dbfd9b0c5509195d812abb3db3b364e87ea` | `1bb8e872b2eb77b4b2a832eb3e8c6c23bfe859ad65972ae46bde3ceae6c7ca21` | `7891705c2bbd903a96ad8b38504f191bb8718155a87704c4ef3f3c78dab7ff56` |
| DLL SHA-256 | `82ff46bb8ca163a0b5af5d9ef04cde5c6f861ad44173737e1bcc42a5a8f5c026` | `35f5ff1e90e05a5544e6a414319e1531338d669006ccd58d4837097003ee78f3` | `03a143ece32ed9df8d728924f859add6c692884993073a7980a41cf897e065c1` |
| Harness commit and SHA-256 | `1c328a8e2`, `997953f0fdd6b8e24c6b10f0ae0680da209b0b96d587d648ff0efa939704efa0` | `8eeb4cf77`, `554b20305ac48c1cfee865d2eb4831500e299c784d0791f9cec55e042165577e` | `2d0483e39`, `24fcd24f822a4dffb98a915b3800833dded39f5fb1c268cfb00dbd79c1828cca` |
| Session | `20261223T065940Z`, PASS, 395 s (records only, no repaired expectations) | `20261223T071955Z`, PASS, 380 s | `20261223T162935Z`, PASS, 464 s |

All three sessions completed their transaction, restored the game's settings and verified the installed game and the owner's save files. The baseline was not run again. Commits after `2d0483e39` change only this record.

Three earlier sessions on candidate `14a2fb2c5` failed: two on probe errors and one on a probe timeout. A fourth passed before the review tightened the probe's judgements. One further launch was refused at admission before any game started.
