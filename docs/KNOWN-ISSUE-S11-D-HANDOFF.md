# Known issue S11-D: a refused teleport click closed the destination window

2 January 2027, branch `codex/ki-s11d-destination-window`. Two separate dispositions:

- **The mod's defect: `FIXED`.** Seen failing on the released order and passing with the repair, in the game.
- **Restoration of the test laptop: `OPEN` for one setting**, `KingdomDifficulty`. The runner does not put it back. Recommendation to Howie: leave it. See [Restoration](#restoration).

**For players:** on the world map, if another message opens at the very moment you click a teleport spell, the destination window now stays open.
Until now it closed, and you had to choose the place again. Neither version cast or spent anything.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223).
- **Ownership at intake** (31 December 2026, `master` at `bfa1090a6`): the open drafts were #303, #329 and #331. #329 has landed since, as v0.0.223; this branch starts from it.
- **Ownership at handoff** (2 January 2027, 04:16, `master` at `2b7528ee5`): the open drafts of others were #303 (Eldritch Archer Ranged Spellstrike, `664ef57df`), #331 (CMI Supplement, `47551c7f5`), #341
  (Stolen Lands Fixes, `ed3ec0500`) and #349 to #358 (Gunslinger expansion); the drafts of this mission were #332 to #339 and #342 to #348. None of them changes a file of this branch.
- The case waited for #329, which owned the gamepad rows. It is released in v0.0.223, and its report says that the mouse and keyboard rows still close
  first. No open PR works on them. The gamepad rows are not changed here.
- Changed: `WorldMapPointSpellActionRuntime.cs` and the guarded scenario `disposable-teleportation-interaction`.

## Cause and change

A click on a row first closed the destination window and only then looked for another open dialog. Now everything that can refuse the spell
is asked first, as the gamepad rows already do. Under another dialog only the spell rows go, which they do at the next update anyway.

## Proof

Both on the old laptop, as the guarded scenario `disposable-teleportation-interaction`, 49 checks each:

- **released order**, `230ead4e6`, kmtest run 53271371333: fails, 2 of 49 checks, only "window stays under an unrelated message" for both spells;
- **with the repair**, `281916ee5`, run 53259781686: pass.

The scenario opens an unrelated message of the game and presses the row in the same frame, before any update can take the rows away.
It does so for Greater Teleport, which is cast at once, and for Teleport, which asks first.

| Spell | Check | Released order | With the repair |
| --- | --- | --- | --- |
| Greater Teleport (cast at once) | click under another message: cast, other message undisturbed, rows left | `cast=False;blockedResult=No;rowsRemaining=0` | `cast=False;blockedResult=No;rowsRemaining=0` |
| Greater Teleport (cast at once) | window still open under the message, and after it | `underDialog=False;afterDialog=False` | `underDialog=True;afterDialog=True` |
| Greater Teleport (cast at once) | choosing the place again: same row offered, confirmation asked | `offered=True;confirmation=False` | `offered=True;confirmation=False` |
| Teleport (asks first) | click under another message: cast, other message undisturbed, rows left | `cast=False;blockedResult=No;rowsRemaining=0` | `cast=False;blockedResult=No;rowsRemaining=0` |
| Teleport (asks first) | window still open under the message, and after it | `underDialog=False;afterDialog=False` | `underDialog=True;afterDialog=True` |
| Teleport (asks first) | choosing the place again: same row offered, confirmation asked | `offered=True;confirmation=True` | `offered=True;confirmation=True` |

- **Selecting again:** after the message is closed, choosing the destination again shows the same row, and Teleport asks for its confirmation.
- The press is the button's own click event, called by the test. The window, the message and the rows are the game's and the mod's own. A player
  needs the same frame for this, so it is rare.
- The rest of the scenario (travel, casting, confirmation, changed sources) is unchanged and passes in the same run.
- All values: [evidence](../evidence/known-issues/s11-d-destination-window.json).
- Wide gate (`-Filter .`): 0 failures; the count is in the controller's record. No domain test was added: the order depends on the game's own window
  and dialog, which that suite does not have.

An earlier attempt to run the scenario in a copy of the game (kmtest run 53251239416) ended as `infrastructure-failed`: the laptop has no automation save for game copies. The game did not start, and the run
put everything back. It proves nothing about this case and was not repeated; its session file was withdrawn.

## Restoration

The laptop's saves and settings were read before and after each run, and never written.

- **The same after both runs:** all 118 saves by SHA-256, the mod folder (138 files) and the loader's settings.
- **Not put back:** of the game's 84 registry values, Unity's session count and session number in both runs, and **`KingdomDifficulty`, 1 before the run with the repair and 3 after it**. The value changed while
  that run's game was running. In the second run it was 3 before and after, and 1 for about a minute in between.
- The guarded runner keeps the mods and the loader's settings, not the game's registry. This is a gap of the runner, not of this change, which writes no setting. S10-D's handoff describes the same value:
  3 before its runs and 1 after them. So it now has the older of the two values again.
- **Decision for Howie:** leave it (recommended) or set it back to 1. In the game's code it is the settings screen's copy of the kingdom mode, which the screen fills again whenever it is set up.

## Limits

- Real mouse input was not used.
- Rollback: revert this branch. Nothing is saved.
