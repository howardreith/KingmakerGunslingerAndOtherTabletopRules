# Known issue S11-C: Word of Recall from real Cleric and Druid books

31 December 2026, branch `codex/ki-s11c-divine-recall`. Disposition: `VERIFIED` for the Cleric's and the Druid's Word of Recall, `BLOCKED` for the Hassuf fallback.

Players are not affected. Only a test is added; no gameplay changes.

## Scope

- Base: `master` at `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222), still current at the check before handoff.
- Other open PRs, all drafts, checked at intake and again before handoff on 31 December 2026, 15:03: #303 (`664ef57df`), #329
  (`060c038e0`), #331 (`1ffe92869`), #332 (`fba749676`), #333 (`3080939da`) and #334 (`d0e4610db`). Shared is only one registration line
  in the project file (#329, #331, #332).
- Changed: one new part of the guarded scenario `disposable-teleportation-casting`.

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

- OLD LAPTOP (HOWARD-LAPTOP), guarded scenario `disposable-teleportation-casting` at `3ad9a5482`, run 53023608481. The later commits of
  this branch change only documents. **Two verdicts:** the test service says `unknown`, because GitHub refused the upload; the verdict
  recovered from the laptop is `pass`, 62 of 62 checks, 8 of them new. All values: `evidence/known-issues/s11-c-divine-recall.json`.
- Observed for both classes: the spell is known at the class's level only (6 and 8); no Recall is offered away from the return point; when
  the return point changes after the offer, nothing is cast and the slot stays; both casts end at the right place, and the one prepared
  slot is used.
- Tested build: made from `3ad9a5482` on the laptop. The built, the deployed and the loaded `KingmakerGunslinger.dll` have the same SHA-256
  (`86021c2f…`), the package is `a0769afb…`. Twelve mods were enabled in the loader's settings; the evidence file lists them.
- Restoration, **partly verified:**

  | Protected state | Result |
  |---|---|
  | This mod's folder | Same as before the run (138 files, same hash) |
  | Loader settings (`Params.xml`) | Same hash before and after |
  | Saves | Unchanged; the scenario saw no save being written |
  | Game settings in the registry, screen resolution | **Not recorded**, so not verified |
  | Loader version, versions of the other mods | **Not recorded** in this run |

- Wide gate (`-Filter .`): 3554 of 3558 registered tests, 0 failures.

## How the test sets this up

- It loads the working save `KMG_AUTOMATION_WORKING` and never writes a save.
- The casters are made for the test: a party member gets 30 in the casting abilities and a new class book with 20 caster levels. The book has
  to know the spell from its own class list; the test does not teach it. This is not a level-up of a real Cleric or Druid.
- The destination is selected on the real world map panel, and the spell is cast by calling the real button's own click handler. No mouse or
  gamepad input is tested.
- The kingdom and its capital are a temporary state in memory. Books, abilities and kingdom are put back at the end (observed).

## Limits

- **Qualification gap:** exact restoration of the laptop is not proven for the registry and the resolution. The guarded laptop runner does not
  record them, and a later look at the machine would not prove it. To close the gap, that runner has to record both before and after a run,
  and the scenario has to run once more then. The launcher's own protection belongs to #329 and is not touched here.

- **Hassuf as the replacement merchant: `BLOCKED`.** It only applies if Zarcie's content is missing, and here it is always present. Deleting it
  would only simulate the case. It needs an admitted installation without that content.
- Rollback: revert this branch. Nothing is saved.
