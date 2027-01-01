# Known issue S04-A: an order given while the firearm is being drawn was lost

1 January 2027, branch `codex/ki-s04a-order-after-drawing`. Disposition: `FIXED`. Corrected after review round 1.

**For players:** in real time, click an enemy right after switching to an empty firearm, and the character now waits until the weapon is
drawn, reloads and shoots. Until now the click was refused as "unloaded" and lost.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223), merged into this branch; intake was at `bfa1090a6` (v0.0.222).
- **Excluded**, and left alone: #303 (Eldritch Archer Ranged Spellstrike) and #331 (CMI Supplement). Open pull requests, second check on 1 January 2027, 08:51
  (all drafts; `master` unchanged at `2b7528ee5`): #303 (`664ef57df`), #331 (`6cbb4ec00`),
  #332 (`fba749676`), #333 (`3080939da`), #334 (`302c69a37`), #335 (`d1e2ee1c5`), #336 (`396b45f2c`), #337 (`3a674eddf`), #338 (`ffc9a392a`),
  #339 (`231374760`), #341 (`d9d8d7d99`), #342 (`393deb3e3`), #343 (`27d0d4379`).
  Only the harness's list of scripts, `DeedLifecycleProbes.cs`, is shared (#303, #331, #336, #339, #342, #343).
- #329, released in v0.0.223, added an early return to the same file for units without a firearm. It does not touch this change; both are in the
  tested build.
- Changed: `Firing/EmptyFirearmAttackCommandPatch.cs`, one method in `Firing/NativeFirearmAttackOrder.cs`, a probe and two session files.

## Cause and change

Drawing a weapon costs a move action that runs down over a few seconds in real time. During that time the game offers no reload that costs
a move action, so the order looked impossible and was dropped.

Now the reload is queued for a player's own order. The game already holds a queued action until its time has run down, so nothing gets
faster or cheaper. Ammunition, weapon, target and the automatic-reload setting are checked again when the reload starts.

Putting the firearm away while the order waits ends the order for good. In the first version, putting it away and drawing it again brought the old attack back
(found in review). Other equipment changes do not touch the order.

## Proof

Session `order-after-drawing` on DATA (Windows 10), in a disposable copy of the game with only this mod, loader 0.31.1:

| | Released 0.0.223 | First version (`6a8dd675b`), new test | This branch (`fa1ddca94`) |
|---|---|---|---|
| Run | `20270101T015418Z`, 356 s: **fails** | `20270101T132716Z`, 390 s: **fails** in one case, put away and drawn again | `20270101T133417Z`, 372 s: pass |

A Gunslinger with an empty early pistol and Rapid Reload, so that a reload costs a move action. "Time left" is what the draw still blocks at the
click. Seconds are counted from the click in game time.

| Case | Time left | Released 0.0.223 | This branch |
|---|---|---|---|
| Click in the same frame as the weapon change | Not charged yet | Shot after 6.5 s | The same |
| Just drawn | 2.5 s | **No reload, no shot** | Reload starts after 2.5 s, shot after 5.9 s |
| Partway | 1.2 s | **No reload, no shot** | Reload starts after 1.2 s, shot after 4.5 s |
| Draw over | 0 | Shot after 3.4 s | The same |
| Two clicks on the enemy | 2.5 s | **No shot** | One reload, one shot |
| Click on one enemy, then on another | 2.5 s | **No shot** | One reload, one shot, at the second enemy |
| Pistol already loaded | 2.5 s | Shot after 0.6 s | The same |
| Quick Draw, from an empty hand | 0 | Shot after 3.4 s | The same |
| No ammunition; automatic reload off | 2.5 s | Refused | The same |
| Then: stop, target dies, ammunition gone, other weapon, automatic reload off | 2.5 s | Nothing was waiting | The waiting order ends; nothing is reloaded, spent or shot |
| Put away and drawn again within the wait, no new click | 2.5 s | Not run | The order ends when the pistol is put away; nothing is reloaded, spent or shot. A new click then reloads and shoots once |
| Turn-based, move action used for the draw | | The standard action pays for the reload; no shot is left | The same |
| Turn-based, no action left | | Not comparable, see below | Refused |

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
- **The test gives everything back, also when it is ended from outside.** Session `order-after-drawing-cleanup`, run `20270101T134553Z`: pass. In the first launch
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
