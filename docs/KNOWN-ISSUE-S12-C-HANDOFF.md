# Known issue S12-C: the Turn Undead control did not go through the ordinary check

31 December 2026, branch `codex/ki-s12c-turn-undead-control`. Disposition: `TEST_FIXED`.

Players are not affected. Only a test and descriptive entries of the icon catalog change. Pictures, GUIDs and the texts in the game stay.

## Scope

- Base: `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222). `master` is now at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223). This branch
  merges with it without a conflict (`git merge-tree`), and the repeated runs below use the released 0.0.223.
- Other open PRs, checked at intake and again before handoff (31 December 2026, 21:29), all drafts: #303 (`664ef57df`), #331 (`7af94fca6`),
  #332 (`fba749676`), #333 (`3080939da`), #334 (`5c9d3dca9`), #335 (`d1e2ee1c5`), #336 (`94993e0d7`), #337 (`3a674eddf`), #339
  (`2690b8bf7`) and #341 (`d9d8d7d99`). None changes a file of this branch.
- Changed: `TurnUndeadCotwProbes.cs`, a session file, the icon catalog and a note in the implementation record.
- Icon catalog, 19 fields: the names of nine actions or menu entries, the reasons of nine entries, and one description of a shared picture. No
  picture, hash, GUID or text in the game changes.

## Cause and change

| | Before | Now |
|---|---|---|
| Control for a missing text key | Called the check directly | Only removes the key from a private copy. The one ordinary check before each registration has to find it |
| A text pack that is itself missing or unreadable at that point | Could be mistaken for the removed key | Left as it was read. The ordinary check reports the real fault |
| Icon catalog | Nine names differ from the title shown in the game; nine reasons and one description repeat them | Match the shown titles |

If the ordinary check is lost, the later registrations now start and the control fails. That was run, see below.

## Proof

Session `turn-undead-registration-control` on DATA (Windows 10), released 0.0.223 (package `a621840a…`) with Call of the Wild 1.14.4c-2.1, each time
in its own disposable game copy, loader 0.31.1. In each control a first registration with nothing altered completes. Then the fault is put into a
private copy made for the test.

| | Corrected test | The same test without the ordinary check |
|---|---|---|
| Run | `20270101T022347Z`: pass | `20270101T022647Z`: fails, as it must |
| One text key removed | The ordinary check names the missing key; no second registration starts | Nothing finds the missing key. 24 registrations start instead of one, and the control fails |
| Text pack unreadable | The ordinary check names the unreadable pack, not a missing key; no second registration starts | Not reached: the test ends at the failure above |
| After the fault | The cleanup passes the real fault on, and the next test step is refused | |
| Test harness, built from `621a67207` | DLL `4d65d5b2…` | One line removed, DLL `003cb223…` |

- **Harness and source.** Both DLLs were built again from commit `621a67207` and are byte for byte the ones that ran. The broken one lacks exactly line
  1826 of `TurnUndeadCotwProbes.cs`, the call of `ObserveRegistrationText`. It is not in the branch. The product is the released package in both runs.
- **A missing pack** takes the same way as an unreadable one: the control then removes nothing and leaves the pack as it was read. Only the unreadable
  one was run.
- The first pair of runs, on released 0.0.222 and before the unreadable case was added, stays in the record with its own harness hashes:
  `20261231T211812Z` passed; `20261231T222500Z`, without the check, failed with 24 registrations started instead of one.
- Restoration after every session, observed: the owner's saves and mod installation are unchanged, the game's registry settings have the same hash
  as before (this includes the resolution), the transaction is completed.
- All values: [evidence](../evidence/known-issues/s12-c-registration-control.json).
- `validate_icon_catalog.py`: pass. Wide gate (`-Filter .`): 0 failures; the count is in the controller's record.

## Limits

- The faults are made by the test in private copies. The game's own text packs are not touched.
- Rollback: revert this branch. Nothing is saved.
