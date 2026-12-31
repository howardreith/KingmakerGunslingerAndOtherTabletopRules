# Known issue S06-C: the menu size test counted rows its character is not offered

31 December 2026, branch `codex/ki-s06c-projected-menu-rows`. Disposition: `TEST_FIXED`.

Players are not affected. Only a test changes.

## Scope

- Base: `master` at `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222), still current at the check before handoff.
- Other open PRs, checked at intake and again before handoff (31 December 2026, 17:06): #303 (`664ef57df`), #329 (`4ac9ac9a1`),
  #331 (`2f49abfd6`), #332 (`fba749676`), #333 (`3080939da`), #334 (`d0e4610db`) and #335 (`7895ce014`), all drafts. None changes the files of this branch.
- Overlap with #329: it owns the general menu testing. It met the same failure, found the same numbers on released 0.0.222 (its run `185902Z`),
  states that its branch did not cause it, and leaves the outdated test for a separate change. This is that change; nothing else about the
  menus is touched here.
- Changed: `RuntimeTesting/ExpandedSummoningProjectedMenuFixture.cs`, and a game-copy session that runs it.

## Cause and change

The test fills the largest summon menu up to its projected size. With Races Unleashed installed, that menu holds four spider rows for a
Spider Summoner, and Races Unleashed hides them from everyone else. So 116 of 120 and 106 of 110 entries were drawn, and the test failed.

It now builds the list from the rows that its character is offered, names the others, and fails if any hidden row is not a spider row. The
expected sizes are unchanged.

So that the check cannot pass by accident, it also takes one ordinary row of each menu and shows that it would be reported if it were hidden.

## Proof

| Run | Test | Summon Monster | Nature's Ally | Result |
|---|---|---|---|---|
| OLD LAPTOP, 51640276261 (released 0.0.217) | Before | 116 of 120 | 106 of 110 | Fail |
| DATA, `20261231T220511Z` | Corrected | 120 of 120 | 110 of 110 | Pass |

- In the DATA run the Fighter is offered 116 of 120 rows of the largest Summon Monster menu, and 107 of 111 of the largest Nature's Ally menu. The
  eight others are named: the crab spider, giant black widow, giant tarantula and ogre spider in each menu.
- Control in the same run: the Storm Giant and Trumpet Archon rows are reported if they are treated as hidden.
- DATA run: disposable copy of the game, the mods that Howie has installed (Races Unleashed 1.0.11 among them), loader 0.33.0, package `2c576f23…`,
  DLL `61046daa…`, made from `c4d54582a`. The later commits change only documents and the record.
- The laptop run is an earlier one. Its restoration is only partly verified: the registry and the resolution were not recorded.
- Restoration of the DATA run, recorded before and after in the same transaction: the game settings in the registry, including the resolution, have the same
  hash; the 95 saves and the installed game are unchanged.
- All values: `evidence/known-issues/s06-c-projected-menus.json`.
- Wide gate (`-Filter .`): 3554 of 3558 registered tests, 0 failures.

## Limits

- The summon menus themselves are unchanged.
- The menu is not opened as a Spider Summoner here, so the four spider rows are named but not drawn.
- Rollback: revert this branch. Nothing is saved.
