# Known issue S04-A: an order given while the firearm is being drawn was lost

31 December 2026, branch `codex/ki-s04a-order-after-drawing`. Disposition: `FIXED`.

**For players:** in real time, click an enemy right after switching to an empty firearm, and the character now waits until the weapon is
drawn, reloads and shoots. Until now the click was refused as "unloaded" and lost.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223), merged into this branch; intake was at `bfa1090a6` (v0.0.222).
- Other open PRs, checked at intake and again before handoff (31 December 2026, 22:06), all drafts: #303 (`664ef57df`), #331 (`7af94fca6`),
  #332 (`fba749676`), #333 (`3080939da`), #334 (`71a543ddd`), #335 (`d1e2ee1c5`), #336 (`94993e0d7`), #337 (`3a674eddf`), #338 (`9b469f109`),
  #339 (`2690b8bf7`), #341 (`d9d8d7d99`), #342 (`19bc426a1`) and #343 (`1c4a0f3a3`). Shared with them are only
  registration lines in `DeedLifecycleProbes.cs` (#303, #331, #336, #339, #342, #343).
- #329, released in v0.0.223, added an early return to the same file for units without a firearm. It does not touch this change; both are in the
  tested build.
- Changed: `Firing/EmptyFirearmAttackCommandPatch.cs`, a probe and a session file.

## Cause and change

Drawing a weapon costs a move action that runs down over a few seconds in real time. During that time the game offers no reload that costs
a move action, so the order looked impossible and was dropped.

Now the reload is queued for a player's own order. The game already holds a queued action until its time has run down, so nothing gets
faster or cheaper. Ammunition, weapon, target and the automatic-reload setting are checked again when the reload starts.

## Proof

Session `order-after-drawing` on DATA (Windows 10), in a disposable copy of the game with only this mod, loader 0.31.1:

| | Released 0.0.223 | This branch (`6a8dd675b`) |
|---|---|---|
| Run | `20270101T015418Z`, 356 s: **fails** | `20270101T025927Z`, 340 s: pass |

A Gunslinger with an empty early pistol and Rapid Reload, so that a reload costs a move action. "Time left" is what the draw still blocks at the
click. Seconds are counted from the click in game time.

| Case | Time left | Released 0.0.223 | This branch |
|---|---|---|---|
| Click in the same frame as the weapon change | Not charged yet | Shot after 6.5 s | The same |
| Just drawn | 2.5 s | **No reload, no shot** | Reload after 4.1 s, shot after 5.8 s |
| Partway | 1.2 s | **No reload, no shot** | Reload after 2.8 s, shot after 4.6 s |
| Draw over | 0 | Shot after 3.4 s | The same |
| Two clicks on the enemy | 2.5 s | **No shot** | One reload, one shot |
| Click on one enemy, then on another | 2.5 s | **No shot** | One reload, one shot, at the second enemy |
| Pistol already loaded | 2.5 s | Shot after 0.6 s | The same |
| Quick Draw, from an empty hand | 0 | Shot after 3.4 s | The same |
| No ammunition; automatic reload off | 2.5 s | Refused | The same |
| Then: stop, target dies, ammunition gone, other weapon, automatic reload off | 2.5 s | Nothing was waiting | The waiting order ends; nothing is reloaded, spent or shot |
| Turn-based, move action used for the draw | | The standard action pays for the reload; no shot is left | The same |
| Turn-based, no action left | | Not comparable, see below | Refused |

- **Cost:** each reload uses one powder and one ball, each shot the one loaded round. The click starts nothing before the draw has run down, and the
  reload still costs its move action.
- The time of the draw is not written into the code. The order waits for the game's own move-action counter, whatever it is.
- The test calls the game's own handler for a click on an enemy. It also chooses the dice, stops the order, kills the target, removes the
  ammunition and changes the weapon. In the last turn-based case it marks the standard action as used. The draw, the waiting, the reload and the shot
  are the game's and the mod's.
- The released version was tested with an almost identical test mod: its last turn-based case used up the standard action one second earlier, and the turn
  ended before the click. So that one case is not a valid comparison there (it is one of the reported failures), and the same happened in an earlier run of this branch
  (`20270101T020039Z`, otherwise passing). Three older runs, on v0.0.222, failed on faults of the test itself and are not used.
- Both test mods were rebuilt from the committed source and are byte for byte the ones that ran. The receipts are in the evidence file.
- Restoration after every session, observed: the saves and mod installation of the machine are unchanged, and its registry settings have the same hash.
- All values: [evidence](../evidence/known-issues/s04-a-order-after-drawing.json).
- Wide gate (`-Filter .`): 0 failures; the count is in the controller's record. No domain test was added: the rule depends on the game's own cooldown
  and commands, which that suite does not have.

## Limits

- Tried with an early pistol. Muskets and the blunderbuss use the same code.
- Unchanged: turn-based orders, automatic attacks, reloads that cost another action, and orders while an attack is still running.
- Rollback: revert this branch. Nothing is saved.
