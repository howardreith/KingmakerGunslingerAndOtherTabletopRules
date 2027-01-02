# Known issue S06-A: the gamepad level-up listed the original Summon Elemental although it is hidden

1 January 2027, branch `codex/ki-s06a-console-original-elemental`. Disposition: `FIXED`.

**For players with a gamepad:** the spell page at level-up now hides the original Summon Elemental, as the option says, also after you have
chosen a class, skills or feats. Before, it came back.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223), merged into this branch; intake was at `bfa1090a6` (v0.0.222).
- **Excluded**, and left alone: #303 (Eldritch Archer Ranged Spellstrike) and #331 (CMI Supplement).
- **Ownership at intake** (31 December 2026, `master` at `bfa1090a6`): the open drafts were #303, #329 and #331. #329 (performance) has landed since, as v0.0.223.
- **Ownership at handoff** (1 January 2027, 17:14, `master` at `2b7528ee5`), all drafts: #303 (`664ef57df`), #331 (`edcae03f4`), #332 (`fba749676`), #333 (`3080939da`), #334 (`302c69a37`), #335 (`d1e2ee1c5`),
  #336 (`396b45f2c`), #337 (`3a674eddf`), #338 (`ffc9a392a`), #339 (`d5cde7baa`), #341 (`ed3ec0500`), #342 (`fa979def4`),
  #343 (`1ce572dd1`), #344 (`663ac2438`), #345 (`5b98de28b`), #346 (`6984736b8`), #347 (`3fb039993`). None of them changes the files of this branch.
- Changed: `Summoning/StandaloneElementalDiscoveryPatch.cs`, the gamepad and desktop review scenarios and their session file.

## Cause and change

The page keeps the preview spellbook it was created with, while each later choice gives the level-up a new preview. The filter wanted both to
be the same object, so it stopped working after the first choice. It now compares the kind of spellbook.

The gamepad review used to check this on a list it had asked for itself. It now opens the real page with the option off and on.

## Proof

Old laptop (HOWARD-LAPTOP), session `def06-console`: a disposable game copy with only this mod and the test tool, loader 0.32.4, five launches. The character is a test Wizard of level 2 who
levels up on the real page; no save is loaded, and nothing is committed.

| Page | What the real level-up page lists |
|---|---|
| Gamepad, option off (the default) | 57 spells, the original not among them; two other spells fill both free picks and complete the page |
| Gamepad, option on | The same other spells as with the option off, and the original once, without a header; it can be chosen and given back |
| Mouse and keyboard, option off | 57 spells, the original not among them |
| Mouse and keyboard, option on | 58 spells, the original once; it can be chosen, replaced and cancelled |
| Gamepad, Expanded Summoning module off | 58 spells, the original once: the game's own list |
| Mouse and keyboard, module off | 58 spells, the original once: the game's own list |

- **Before:** the released filter with the same test, commit `4418396a1`: run 53192167667, **fails** in the first launch. The gamepad page with the option off lists 58 spells, the original once. The other four launches pass (125, 107, 80, 113, 97 s).
- **After:** commit `502d8f655`: run 53202259101, all five launches **pass** (128, 104, 83, 111, 97 s).
- The same filter also passed all five launches in run 53158000867 (`1dcabad0b`; 130, 104, 79, 112 and 99 s). That run did not open the mouse-and-keyboard page with the option off.
- Two earlier runs ended as "unknown" in kmtest, because their upload was lost; the results were recovered from the laptop. Run 53017176483 (`b72e8ee81`, one launch) failed before the level-up page: the test
  expected the old wording of a refusal. The first full run (53053989698, `81ad9b118`, recovered: 4 of 5 launches) stopped in the last launch. The replacement of the spell was
  right there. The test still asked for an option that it leaves untouched while the module is off. Only that condition was corrected.
- Restoration after the three sessions in the evidence, observed: the saves and mod installation of the machine are unchanged and its registry settings
  have the same hash.
- All values: `evidence/known-issues/s06-a-console-original-elemental.json`.
- Wide gate (`-Filter .`): 0 failures; the count is in the controller's record.

## Limits

- No new domain test: the fault only exists on the game's own page, which the review scenario opens. What the filter keeps (known and chosen spells, other kinds of spellbook, both free
  picks) is unchanged and has its domain tests in `Cleanup2ElementalPresentationTests.cs`; on the real page only a spell chosen with the option on was seen.
- Rollback: revert this branch. Nothing is saved.
