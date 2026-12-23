# Armed Deadeye shots can start from two range increments away

Status: in review, not merged and not released. Branch `codex/deadeye-armed-range`.

A player reported that, in turn-based combat, a pistol shooter 23 ft from an enemy walked into the pistol's 20 ft range before firing, with Deadeye armed as well as without it. The report is reproduced on master `c8171700f` and repaired. Deadeye's cost and duration are unchanged ([cost policy](GUNSLINGER-DEADEYE-COST-POLICY.md)).

## Cause

`UnitAttack.GetApproachRadius` returns both units' radii plus the weapon's native range, which is 20 ft for a pistol. The attack command reads it when it is created and when it checks its target. The turn-based preview, the drawn path, the click check, the approach and the start of the attack all use the result. Deadeye was first consulted when the attack was rolled, so the walk had already been ordered.

23 ft can mean two things. Measured between centers, it is 19.72 ft between the edges of two units with 0.5 m radii. That is inside the native reach, and nobody walks in either version. Measured edge to edge, it is beyond the reach, and the old build walks.

## Rule now in force

While the armed state is live, the next direct attack with an early firearm may start up to two printed increments away, edge to edge: pistol 40 ft, musket 80 ft, blunderbuss 20 ft. The printed increment and the touch AC rule are unchanged.

- **Penalty:** the shot takes −2 to hit once, if it is beyond the first increment and only the longer reach made it possible. Kingmaker applies no range penalty of its own.
- **One shot:** if only the armed shot can reach the target, the order is a single attack. Full attacks within normal range are unchanged.
- **Unchanged:** unarmed attacks, scatter cones, shots made by abilities such as Targeting and Dead Shot, charges, advanced firearms, other weapons and other shooters.
- **Consequence to know:** at about 20 to 27 ft, an armed click no longer takes a 5-foot step and then a full attack. It fires one shot from where the shooter stands. The player can still step first.

The code is in `Deeds/DeadeyeReachPolicy.cs` (the rule) and `Deeds/DeadeyeReachRuntime.cs` (the engine patches). Ability, feature and buff texts were updated together under their existing keys. No blueprint IDs, saved data or shared weapon ranges changed.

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

## Checked by code and domain tests only

- Six `deadeye-reach` domain tests cover the rule itself, not the engine patches. The native trials cover those.
- Retargeting, a weapon swap, a delayed reload or a reused command is measured again before the attack starts and after each shot. Expiry before an order was observed; expiry during a pending order was not.
- The real-time allowance of 5 ft for an attack already under way keeps such a shot free of the penalty.
- Cancelling an order before the shot leaves the armed state in place, because only the attack roll uses it up. Only hovering was observed.
- The range ring around the shooter is redrawn for the armed reach.
- Targeting, Dead Shot and advanced firearms keep their range. The blunderbuss reach was measured, but no direct blunderbuss shot was fired. Two pistols with the first one empty, and a weapon with an invalid marker, were only reviewed in code.
- Play alongside other gameplay mods, such as Call of the Wild or ProperFlanking2, was not tested.
- True Grit and Steady Aim have passing domain tests. Their overlap with the longer reach was not played.

## Commands, identities and restoration

- Focused gate: `scripts/Invoke-KmgGate.ps1 -Filter 'deadeye;steady-aim;true-grit;dual-pistols;firearm-order;full-attack-reload;firearm-descriptions;lightning-reload;reload.;paper-reload;ac.'` selected 159 of 3,488 tests, 0 failures, production compiled, at `8eeb4cf77`. The complete suite was not run, as the validation policy defers it.
- Package: `scripts/Build-Local.ps1 -DevelopmentPurpose deadeye-armed-range`, 96 selected tests, 0 failures.
- Native sessions: `scripts/compatibility/loader-compat/sessions/deadeye-armed-range-baseline.json` and `-repaired.json` through `Invoke-LoaderCompatSession.ps1`, loader UMM 0.31.1, fixture `KMCS_AFTER_NORMAL_012_MODONLY.zks`, SHA-256 `0be64b3f58a0e0bea1b4951f0f6d145e27fd72e6da566acbf5b0b4aff8eda249`. Gunslinger and the harness were the only active mods.

| | Before | After |
|---|---|---|
| Producing commit | `c8171700f4cd1fb744dcc7be669ff62bf6c83848` | `37eec1abba53da5fdab97b52609ed64228be4eec` (includes master `8341747ea`) |
| Package SHA-256 | `2e099ff0627b797c5b5b328e0a4e4dbfd9b0c5509195d812abb3db3b364e87ea` | `1bb8e872b2eb77b4b2a832eb3e8c6c23bfe859ad65972ae46bde3ceae6c7ca21` |
| DLL SHA-256 | `82ff46bb8ca163a0b5af5d9ef04cde5c6f861ad44173737e1bcc42a5a8f5c026` | `35f5ff1e90e05a5544e6a414319e1531338d669006ccd58d4837097003ee78f3` |
| Harness commit and SHA-256 | `1c328a8e2`, `997953f0fdd6b8e24c6b10f0ae0680da209b0b96d587d648ff0efa939704efa0` | `8eeb4cf77`, `554b20305ac48c1cfee865d2eb4831500e299c784d0791f9cec55e042165577e` |
| Session | `20261223T065940Z`, PASS, 395 s (records only, no repaired expectations) | `20261223T071955Z`, PASS, 380 s |

Both sessions completed their transaction, restored the game's settings and verified the installed game and all 95 of the owner's save files. Commits after `37eec1abb` change only the harness and this record.

Three earlier sessions on candidate `14a2fb2c5` failed: two on probe errors and one on a probe timeout. A fourth passed before the review tightened the probe's judgements. One further launch was refused at admission before any game started.
