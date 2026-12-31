# Known issue S12-C: the Turn Undead control did not go through the ordinary check

31 December 2026, branch `codex/ki-s12c-turn-undead-control`. Disposition: `TEST_FIXED`.

Players are not affected. Only a test and the names in the icon catalog change; no icon changes.

## Scope

- Base: `master` at `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222), still current at the check before handoff.
- Other open PRs, checked at intake and again before handoff (31 December 2026, 17:06): #303 (`664ef57df`), #329 (`4ac9ac9a1`),
  #331 (`2f49abfd6`), #332 (`fba749676`), #333 (`3080939da`), #334 (`d0e4610db`) and #335 (`7895ce014`), all drafts. #329 changes other entries of `icon-catalog.json`.
- Changed: `TurnUndeadCotwProbes.cs`, a session file, 19 names in the icon catalog and a note in the implementation record.

## Cause and change

| | Before | Now |
|---|---|---|
| Control for a missing text key | Called the check directly | Only removes the key from a private copy. The one ordinary check before each registration has to find it |
| Names in the icon catalog | Some differed from the title shown in the game | Match the shown titles |

If the ordinary check is lost, the later registrations now start and the control fails. That was run, see below.

## Proof

- DATA (Windows 10), session `turn-undead-registration-control`, run `20261231T211812Z`: pass. Released 0.0.222 (package `8c575edd…`) with
  Call of the Wild 1.14.4c-2.1, in a disposable game copy, loader 0.31.1, with the corrected control.
- The first registration, with nothing altered, completes. Before the second one the control removes one text key from a private copy, made for
  the test. The ordinary check finds the missing key, and the second registration does not start (one registration started, not two).
- **The broken input fails:** run `20261231T222500Z`, the same session with a copy of the test from which that one ordinary check was removed. Nothing
  finds the missing key, 24 registrations start instead of one, and the control `lateMissingDuration` fails. This copy is not in the branch.
- Restoration after every session, observed: the owner's saves and mod installation are unchanged, the game's registry settings are restored
  (this includes the resolution), the transaction is completed. The sessions used a disposable copy of the game, not the installation you play.
- All values: `evidence/known-issues/s12-c-registration-control.json`.
- `validate_icon_catalog.py`: pass.
- Wide gate (`-Filter .`): 3554 of 3558 registered tests, 0 failures.

## Limits

- Pictures, identities and texts in the game are unchanged.
- Rollback: revert this branch. Nothing is saved.
