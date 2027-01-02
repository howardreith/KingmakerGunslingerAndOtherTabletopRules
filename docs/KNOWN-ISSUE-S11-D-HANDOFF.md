# Known issue S11-D: a refused teleport click closed the destination window

2 January 2027, branch `codex/ki-s11d-destination-window`. Two separate dispositions:

- **The mod's defect: `FIXED`.** Seen failing on the released order and passing with the repair, in the game, with matched inputs and a fully protected test computer.
- **The setting that an earlier run left changed on the test laptop: accepted by the owner.** See [Earlier runs](#earlier-runs-and-the-laptops-setting).

**For players:** on the world map, if another message opens at the very moment you click a teleport spell, the destination window now stays open.
Until now it closed, and you had to choose the place again. Neither version cast or spent anything.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223).
- **Ownership at intake** (31 December 2026, `master` at `bfa1090a6`): the open drafts were #303, #329 and #331. #329 has landed since, as v0.0.223; this branch starts from it.
- **Ownership at handoff** (2 January 2027, 09:25, `master` still at `2b7528ee5`): the open drafts of others were #303 (Eldritch Archer Ranged Spellstrike, `664ef57df`), #331 (CMI Supplement, `c37c7b796`), #341
  (Stolen Lands Fixes, `ed3ec0500`) and #349 to #358 (Gunslinger expansion); the other drafts of this mission were #332 to #339 and #342 to #348. None of them changes a file of this branch.
- The case waited for #329, which owned the gamepad rows. It is released in v0.0.223, and its report says that the mouse and keyboard rows still close
  first. No open PR works on them. The gamepad rows are not changed here.
- Changed: `WorldMapPointSpellActionRuntime.cs` (one check of three lines), the guarded scenario `disposable-teleportation-interaction` and a session that runs it in a copy of the game.

## Cause and change

A click on a row first closed the destination window and only then looked for another open dialog. Now it looks for that dialog first. If there is one, only the spell rows go, which they do at the
next update anyway, and the window stays.

Nothing else about the click changes. In particular, a scroll whose reader can no longer be ranked at the moment of the click still goes on to its own explanation, as in v0.0.223. The first version of
this branch had one more check, which dropped that explanation. The review found it and it is gone.

## Proof in the game

Both on the old laptop, in a copy of the game: session `s11d-teleport`, which runs the scenario `disposable-teleportation-interaction` with 49 checks.

- **v0.0.223's order**, `d83a19930`, kmtest run 53304066136 (227 s): **fails** 2 of 49 checks, only "window stays under an unrelated message" for both spells. The commit has the same test and session and differs only by the
  three lines of the repair.
- **This branch**, `29233953c`, run 53298030415 (237 s): **passes**.

The scenario opens an unrelated message of the game and presses the row in the same frame, before any update can take the rows away.
It does so for Greater Teleport, which is cast at once, and for Teleport, which asks first.

| Spell | Check | v0.0.223 order | This branch |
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

**The same inputs in both runs:**

- **Save:** `KMG_AUTOMATION_WORKING`, SHA-256 `650BC9768CF46D41…`, the same before and after. Nothing is saved during the scenario.
- **Game and mods:** 2.1.7b, loader umm-0.32.4, 9 active mods with the same versions and hashes: the release test set, the test mod and this mod, which is the only one that differs.
- **Destination:** Location_CH04Crossing40 (`b78220bfcf6d25145a808aa1f1f7eee8`), chosen from `5a69648758f7d0d49afbe2a4ef61225e`.
- **Greater Teleport:** Hedwirg's sorcerer book (`b3db3766a4b605040b366265e2af0e50`), 7 uses of level 7.
- **Teleport:** the same character's wizard book (`5a38c9ac8607890409fcb8f6342da6f4`), 2 prepared.
- **Spent:** nothing. The full list of spells and uses in all three caster books of the test (these two and the other caster's) has the same hash before the click, at the click, under the message, after it and at the end, in both runs.
- **The mod that ran:** the hash of the loaded DLL is the hash of the DLL built from each commit (`f518598b11e77ee3…` and `b11a1a6c7e2f8972…`).

All values: [evidence](../evidence/known-issues/s11-d-destination-window.json).

Wide gate (`-Filter .`): 0 failures; the count is in the controller's record. No domain test was added: the order depends on the game's own window
and dialog, which that suite does not have.

## Restoration

Both runs of the proof used a copy of the game with its own saves and settings. The runner checked the laptop afterwards, in each run:

- all 118 of its own saves unchanged by SHA-256;
- its own installed mods, loader (with `Params.xml`), game program and game code unchanged, file by file;
- the game's registry settings put back and read again: the same hash before and after (`2fe50d8bd5adeb97…` and `2fe50d8bd5adeb97…`). This includes the resolution and `KingdomDifficulty`.

## Earlier runs, and the laptop's setting

Round 1 rested on two guarded runs on the laptop's own installation, and both results stand: kmtest run 53271371333 (`230ead4e6`, released order) failed 2 of 49 checks, only "window stays under an
unrelated message" for both spells; run 53259781686 (`281916ee5`, first version of the repair) passed all 49.

- **The mod folder came back in both.** The fingerprint before the run and the one after restoring are the same, `A6FCDD54…4FAA`, 138 files. The differing value in the round 1 evidence (`liveAfter`) was taken
  after the scenario and before restoring, with the test build still in place. All 118 saves and the loader's settings were the same too.
- **The registry did not.** That runner does not keep it. `KingdomDifficulty` was 1 before run 53259781686 and 3 after it, and Unity's session count and session number moved on in both runs.
- **Owner decision, 2 January 2027.** Asked whether it is OK to leave the laptop's `KingdomDifficulty` at 3, and whether two automation saves may be copied there for a protected route, Howie answered: "Yes do
  whatever you need to". So the value stays as it is, and nothing was written to the laptop's registry by hand. Unity's two session values count starts of the game; they are disclosed and were not put back.
- The runs in [Proof](#proof-in-the-game) use the protected route instead. The two saves were copied into the laptop's fixture folder without replacing anything, and the copies have the hashes of their sources.

An earlier attempt at the protected route (kmtest run 53251239416) ended as `infrastructure-failed`, because those two saves were not there yet. The game did not start, and the run put everything back. It proves
nothing about this case.

## Limits

- Real mouse input was not used.
- Rollback: revert this branch. Nothing is saved.
