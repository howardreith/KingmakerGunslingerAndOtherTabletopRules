# Known issue S04-A: an order given while the firearm is being drawn was lost

1 January 2027, branch `codex/ki-s04a-order-after-drawing`. Disposition: `FIXED`. Corrected after review rounds 1 and 2.

**For players:** in real time, click an enemy right after switching to an empty firearm, and the character now waits until the weapon is
drawn, reloads and shoots. Until now the click was refused as "unloaded" and lost.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223), merged into this branch; intake was at `bfa1090a6` (v0.0.222).
- **Excluded**, and left alone: #303 (Eldritch Archer Ranged Spellstrike) and #331 (CMI Supplement).
- **Ownership at intake** (31 December 2026, `master` at `bfa1090a6`): the open drafts of others were #303, #329 and #331.
- **Ownership at handoff** (1 January 2027, 13:04, `master` at `2b7528ee5`), all drafts: #303 (`664ef57df`), #331 (`fe2e47635`), #332 (`fba749676`),
  #333 (`3080939da`), #334 (`302c69a37`), #335 (`d1e2ee1c5`), #336 (`396b45f2c`), #337 (`3a674eddf`), #338 (`ffc9a392a`), #339 (`d5cde7baa`), #341 (`1e6770589`),
  #342 (`fa979def4`), #343 (`1ce572dd1`), #345 (`5b98de28b`), #346 (`6984736b8`).
  Only the harness's list of scripts, `DeedLifecycleProbes.cs`, is shared (#303, #331, #336, #339, #341, #342, #343, #345).
- #329, released in v0.0.223, added an early return to the same file for units without a firearm. It does not touch this change; both are in the
  tested build.
- Changed: `Firing/EmptyFirearmAttackCommandPatch.cs`, one method in `Firing/NativeFirearmAttackOrder.cs`, a probe and three session files.

## Cause and change

Drawing a weapon costs a move action that runs down over a few seconds in real time. During that time the game offers no reload that costs
a move action, so the order looked impossible and was dropped.

Now the reload is queued for a player's own order. The game already holds a queued action until its time has run down, so nothing gets
faster or cheaper. Ammunition, weapon, target and the automatic-reload setting are checked again when the reload starts.

Putting the firearm away before its reload has started ends the player's order for good. Review found two gaps here. In the first version, putting it away and
drawing it again brought the old attack back. The second version (`fa1ddca94`) still missed a click in the same frame as the weapon change, because the game charges
for the draw only just after it. Now it no longer matters whether the character already had to wait at the click. Other equipment changes, automatic attacks and
turn-based orders are not touched. An order that waits in the game's queue behind another action is ended too; that follows from the code and was not tried in the game.

## Proof

Session `order-after-drawing` on DATA (Windows 10), in a disposable copy of the game with only this mod, loader 0.31.1:

| | Released 0.0.223 | First version (`6a8dd675b`), test of round 2 | Second version (`fa1ddca94`) | This branch (`10e9a1bff`) |
|---|---|---|---|---|
| Run | `20270101T015418Z`, 356 s: **fails** | `20270101T132716Z`, 390 s: **fails** in one case, put away and drawn again | `20270101T133417Z`, 372 s: pass, without the new case. With the new case alone: `20270101T171304Z`, 130 s: **fails** there | `20270101T172526Z`, 424 s: pass, all cases |

A Gunslinger with an empty early pistol and Rapid Reload, so that a reload costs a move action. "Time left" is what the draw still blocks at the
click. Seconds are counted from the click in game time.

| Case | Time left | Released 0.0.223 | This branch |
|---|---|---|---|
| Click in the same frame as the weapon change | Not charged yet | Shot after 6.5 s | The same |
| Just drawn | 2.5 s | **No reload, no shot** | Reload starts after 2.5 s, shot after 5.8 s |
| Partway | 1.2 s | **No reload, no shot** | Reload starts after 1.2 s, shot after 4.6 s |
| Draw over | 0 | Shot after 3.4 s | The same |
| Two clicks on the enemy | 2.5 s | **No shot** | One reload, one shot |
| Click on one enemy, then on another | 2.5 s | **No shot** | One reload, one shot, at the second enemy |
| Pistol already loaded | 2.5 s | Shot after 0.6 s | The same |
| Quick Draw, from an empty hand | 0 | Shot after 3.4 s | The same |
| No ammunition; automatic reload off | 2.5 s | Refused | The same |
| Then: stop, target dies, ammunition gone, other weapon, automatic reload off | 2.5 s | Nothing was waiting | The waiting order ends; nothing is reloaded, spent or shot |
| Put away and drawn again within the wait, no new click | 2.5 s | Not run | The order ends when the pistol is put away; nothing is reloaded, spent or shot. A new click then reloads and shoots once |
| The same, but the click came in the same frame as the weapon change | Not charged yet | Not run | As above |
| Turn-based, move action used for the draw | | The standard action pays for the reload; no shot is left | The same |
| Turn-based, no action left | | Not comparable, see below | Refused |

- **The same-frame click, in the second version:** the reload was waiting, with 2.8 s of the draw left, when the pistol was put away. It stayed in place, started
  after 6.1 s and led to a shot after 9.4 s without a new click. On this branch the same reload ends when the pistol is put away.
- **Put away and drawn again, in the first version:** the old order stayed in place, reloaded after 7.1 s and shot after 8.9 s without a new click.
- **Cost:** each reload uses one powder and one ball, each shot the one loaded round. The click starts nothing before the draw has run down, and the
  reload still costs its move action.
- The time of the draw is not written into the code. The order waits for the game's own move-action counter, whatever it is.
- The test calls the game's own handler for a click on an enemy. It also chooses the dice, stops the order, kills the target, removes the
  ammunition and changes the weapon. In the last turn-based case it marks the standard action as used. The draw, the waiting, the reload and the shot
  are the game's and the mod's.
- The released version was tested with an almost identical test mod: its last turn-based case used up the standard action one second earlier, and the turn
  ended before the click. So that one case is not a valid comparison there (it is one of the reported failures), and the same happened in an earlier run of this branch
  (`20270101T020039Z`, otherwise passing). Three older runs, on v0.0.222, failed on faults of the test itself and are not used.
- The test now also checks that the click left one waiting reload and when that reload starts, not only when the powder is gone.
- **The test gives everything back, also when it is ended from outside.** Session `order-after-drawing-cleanup`, run `20270101T173329Z`: pass. In the first launch
  the harness's own time limit ends a case that waits in turn-based combat with changed ammunition; the next step finds nothing left. In the second, giving back the turn-based mode is made to fail;
  everything else is given back, the harness reports "could not all be released" and starts no further step.
- The same test on the laptop (run 53095879520, `fa1ddca94`) proves nothing: the game's Escape menu was open and the fight stood still. What opened it is unknown.
- The test mods of the runs in the evidence were rebuilt from the committed source and are byte for byte the ones that ran. The receipts are in the evidence file.
- Restoration after every session, observed: the saves and mod installation of the machine are unchanged, and its registry settings have the same hash.
- All values: [evidence](../evidence/known-issues/s04-a-order-after-drawing.json).
- Wide gate (`-Filter .`): 0 failures; the count is in the controller's record. No domain test was added: the rule depends on the game's own cooldown
  and commands, which that suite does not have.

## Limits

- Tried with an early pistol. Muskets and the blunderbuss use the same code.
- Unchanged: turn-based orders, automatic attacks, reloads that cost another action, and orders while an attack is still running.
- Rollback: revert this branch. Nothing is saved.
