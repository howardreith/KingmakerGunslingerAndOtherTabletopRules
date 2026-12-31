# Known issue S06-C: the old laptop failures of the summon menu test

31 December 2026, branch `codex/ki-s06c-projected-menu-rows`. Disposition: `EXCLUDED` (belongs to PR #329).

**This branch changes no code and no test.** It holds only this record and its evidence. It can be closed without merging.

## Scope

- Base: `master` at `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222), still current at the check before handoff (17:32).
- Other open PRs, checked at intake and again before handoff (31 December 2026, 17:32): #303 (`664ef57df`), #329 (`4ac9ac9a1`), #331, #332, #333,
  #334, #335, #336, all drafts.
- The case: read the two archived laptop failures and look for a difference of their own. The current test of this menu belongs to #329.

## What the two old runs show

| | Portrait build `730a325e7` | Release 0.0.217 `b7b3d5948` |
|---|---|---|
| OLD LAPTOP run | 51632177013 | 51640276261 |
| Summon Monster rows drawn | 116 of 120 | 116 of 120 |
| Nature's Ally rows drawn | 106 of 110 | 106 of 110 |
| Published summon rows / spider rows | 1179 / 38 | 1179 / 38 |
| The two other assertions | Pass | Pass |

- **Observed:** both builds failed the same assertion with the same numbers. The portrait work caused no difference in this test.
- **Not recorded:** which rows were missing. Neither archive names them by identity, provider, route, quantity or level.
- So the archives show **no difference of their own**. Nothing here justifies isolating a single summon choice.

## Why it is excluded

PR #329, at `4ac9ac9a1`, met the same failure on released 0.0.222 (its run `185902Z`): 116 of 120 and 106 of 110. It states that its branch did not
cause it and leaves the test for a separate change. The epic assigns the current test of this menu to #329.

An earlier state of this branch corrected the test. That change is removed again. It remains in the history, `ec283fc49`, `1ace9cf56` and `c4d54582a`,
in case #329 wants it.

## Measured on the way

DATA, run `20261231T220511Z`, with the corrected test, in a disposable copy of the game with the mods Howie has installed (Races Unleashed 1.0.11 among
them): all 120 and 110 entries were drawn. The test's Fighter is not offered four spider rows in each menu (crab spider, giant black widow, giant
tarantula, ogre spider). Races Unleashed offers them only to a Spider Summoner.

That these four rows were also the missing ones in the old laptop runs is a conclusion from the equal numbers, not an observation.

Restoration: the DATA run recorded the same registry hash before and after (this includes the resolution), and unchanged saves and installed game. For
the two laptop runs restoration is only partly verified, because the registry and the resolution were not recorded.

All values: `evidence/known-issues/s06-c-projected-menus.json`.

## Reopen when

- #329 is merged or closed and the test still fails on `master`; or
- a run names a missing row that is not one of the four spider rows.

Rollback: nothing to roll back.
