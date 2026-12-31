# Known issue S11-C: Word of Recall from real Cleric and Druid books

31 December 2026, branch `codex/ki-s11c-divine-recall`. Disposition: `VERIFIED` for the Cleric's and the Druid's Word of Recall, `BLOCKED` for the Hassuf fallback.

Players are not affected. Only a test is added; no gameplay changes.

## Scope

- Base: `master` at `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222), still current at the check before handoff.
- Other open PRs, all drafts, checked at intake and again before handoff on 31 December 2026, 17:06: #303 (`664ef57df`), #329 (`4ac9ac9a1`),
  #331 (`2f49abfd6`), #332 (`fba749676`), #333 (`3080939da`), #334 (`d0e4610db`).
  Shared is only one registration line in the project file (#329, #331, #332).
- Changed: one new part of the guarded scenario `disposable-teleportation-casting`, and a game-copy session that runs it.

## Cause and change

The scenario already cast Word of Recall from a Cleric's book, but could teach the Cleric the spell itself. It had no Druid and no refused
Recall. The new part gives each class a new book that has to know the spell from its own class list.

| | Cleric | Druid |
|---|---|---|
| Spell level | 6 | 8 |
| Before the capital is founded | To Oleg's Trading Post, one slot | The same |
| With the capital | To the capital, one slot | The same |
| Away from the return point | Not offered | The same |
| Return point changes after the offer | Nothing cast, nothing spent | The same |

## Proof

- **The run that counts:** DATA (Windows 10), session `divine-recall-casting`, run `20261231T220238Z`: pass, 62 of 62 checks, 8 of them new. It
  ran in a disposable copy of the game with disposable copies of the automation saves, the mods that Howie has installed, and loader 0.33.0.
- Observed for both classes: the spell is known at the class's level only (6 and 8); no Recall is offered away from the return point; when
  the return point changes after the offer, nothing is cast and the slot stays; both casts end at the right place, and the one prepared
  slot is used.
- Tested build: package `a5628248…`, DLL `d51dcdc9…`, made from `7895ce014`. The later commits change only documents and the record.
- Restoration of that run, recorded before and after in the same transaction:

  | Protected state | Result |
  |---|---|
  | Game settings in the registry, including the resolution | Same hash before and after (`cde8c4b8…`) |
  | Saves of the installed game (95 files) | Unchanged |
  | Installed game, its mods and the loader | Unchanged |

- **Earlier run on OLD LAPTOP** (HOWARD-LAPTOP), run 53023608481 at `3ad9a5482`: the same 62 checks passed. The test service says `unknown`,
  because GitHub refused the upload; `pass` is the verdict recovered from the laptop. Its restoration is only **partly verified**: this mod's
  folder, the loader settings and the saves are the same as before, but the registry and the resolution were not recorded. That run is kept as a
  second observation and is not used as proof of restoration.
- All values of both runs: `evidence/known-issues/s11-c-divine-recall.json`.
- Wide gate (`-Filter .`): 3554 of 3558 registered tests, 0 failures.

## How the test sets this up

- It loads the working save `KMG_AUTOMATION_WORKING` and never writes a save.
- The casters are made for the test: a party member gets 30 in the casting abilities and a new class book with 20 caster levels. The book has
  to know the spell from its own class list; the test does not teach it. This is not a level-up of a real Cleric or Druid.
- The destination is selected on the real world map panel, and the spell is cast by calling the real button's own click handler. No mouse or
  gamepad input is tested.
- The kingdom and its capital are a temporary state in memory. Books, abilities and kingdom are put back at the end (observed).

## Limits

- **Hassuf as the replacement merchant: `BLOCKED`.** It only applies if Zarcie's content is missing, and here it is always present. Deleting it
  would only simulate the case. It needs an admitted installation without that content.
- Rollback: revert this branch. Nothing is saved.
