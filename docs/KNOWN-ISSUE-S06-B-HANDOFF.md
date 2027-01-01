# Known issue S06-B: the summon census failed because another mod listed a spell

31 December 2026, branch `codex/ki-s06b-template-census`. Disposition: `TEST_FIXED`.

Players are not affected. Only a check of this mod's own summon menus changes.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223), merged into this branch and still current at the check before handoff.
  The work started on `bfa1090a6` (v0.0.222).
- Other open PRs, checked at intake and again before handoff (31 December 2026, 21:24), all drafts: #303 (`664ef57df`), #331 (`7af94fca6`),
  #332 (`fba749676`), #333 (`3080939da`), #335 (`d1e2ee1c5`), #336 (`929f4af60`), #337 (`3a674eddf`), #338 (`621a67207`), #339
  (`2690b8bf7`) and #341 (`d9d8d7d99`). Shared are only registration lines in `Program.cs` (#331, #332, #339, #341).
- Changed: `Summoning/InheritedTemplateCastContracts.cs`, the census scenario, two domain tests and a session file.

## Cause and change

With the laptop's set of mods the census failed for Summon Monster I and Summon Nature's Ally I. ZFavoredClass had put the first spell on
three more class lists, and Tweak or Treat the second on one, after this mod had published its menus. That is legitimate and does not touch
the menu. The census took each of these four entries for damage to the menu.

The census now names what was added. It sets aside exactly one kind of addition: a listing on another class's spell list, after the
published parts, at this spell's own level, for a list that is not named yet. Without such a listing the spell must still hold the very
array that was published; an equal copy fails. With one, every published part must be the same object in the same order. Every other
addition, replacement or changed template still fails.

## Proof

Native scenario `disposable-alternate-summoning-contracts`. [Sanitized record](../evidence/known-issues/s06-b-summon-census.json).

**With and without the two mods, on the corrected census:**

| | Call of the Wild only | Plus ZFavoredClass, Races Unleashed, Tweak or Treat |
|---|---|---|
| Machine, run | Old laptop, `20261231T220216Z` | DATA, `20270101T022135Z` |
| Build | v0.0.222 with this change (`d0e4610db`), DLL `e5835f85…` | v0.0.223 with this change (`209d64d77`), DLL `435d6b31…` |
| Assertions | 23 of 23 | 23 of 23 |
| Entries on further class lists | None | Four: three for Summon Monster I, one for Summon Nature's Ally I |
| This mod's entries in the menus of the two spells | 7 and 9, all that are required | 7 and 9, the same |
| All entries in these menus | 7 and 9 | 8 and 10: one entry of another mod in each |
| Placement records | 5769 | 5769, every record identical |

- Versions: Call of the Wild 1.14.4c-2.1, ZFavoredClass 1.3.1, Races Unleashed 1.0.11 and Tweak or Treat 1.1.0. Tweak or Treat does not load
  without Races Unleashed; a first attempt without it gave no census result and is kept in the record.
- Templates of the **source spell**: Summon Monster I itself applies two native templates, Celestial and Fiendish. Summon Nature's Ally I applies none.
- Templates of the **49 abilities this mod builds from Summon Monster I**: each has to keep the template that was deliberately chosen for it. The census
  found that template in every branch, after whatever comes from the source, and no removal. The 21 ordinary ones still carry the source's native
  applications before it. The 28 for the Monster Tactician, Summoner, Master Summoner and Occultist carry none of them.
- The **36 abilities built from Summon Nature's Ally I** (9 ordinary, 27 for the Naturalist, Feral Hunter and Preservationist) have no template,
  native or chosen. All of this is the same in both profiles, and is read from the abilities' data, not from summoned creatures.
- The one further menu entry of another mod is counted by the census but not named. It is not one of this mod's entries.
- **Observed:** the four entries appear only when these mods are active. **Concluded, not observed in the game:** which of them adds which entry.
  The IDs of three lists occur only in ZFavoredClass's own files, the fourth only in Tweak or Treat's.

**The original failure and the first corrected run, both on the old laptop with its eleven mods:**

| | Baseline, v0.0.217 (`b7b3d5948`), 24 December | First version of this change (`a0f1a0dbe`), 31 December |
|---|---|---|
| Runner job | 51635751543 | 53006689278 |
| Assertions | 22 of 23; the census failed | 23 of 23 |
| Summon Monster I | Four additions instead of one, not named | The menu, and three class lists of ZFavoredClass |
| Summon Nature's Ally I | Two additions instead of one, not named | The menu, and one class list of Tweak or Treat |

- The two census files are the same in v0.0.217 and on `master` today, so the older baseline still stands. It was not repeated.
- **The runner itself reports `unknown` for job 53006689278 and for the laptop run with Call of the Wild only.** Both tests finished, but GitHub
  refused the upload because the account's artifact storage was full. `kmtest` recovered the verdict `pass` from the laptop. Neither was repeated.
- That broken input still fails is shown by two domain tests, not in the game: the same list twice, another spell level, an entry without a
  list, an entry before the menu, a list the spell already names, an entry in place of the menu, a changed template beside an entry; an equal copy
  of the array, and with an entry present a replaced original part, a replaced menu, a missing part and any other extra part.
- Wide gate (`-Filter .`): 0 failures; the count is in the controller's record.

## Restoration

| | The two runs of the table with and without the mods | Job 53006689278 |
|---|---|---|
| Game and mods | Disposable copy; the installation and its mods are unchanged | The mod folder has the same hash as before |
| Saves | Unchanged | Not recorded |
| Registry, which holds the game's settings and the resolution | Same hash before and after | Not recorded |
| Loader settings (`Params.xml`) | Part of the disposable copy | Restored |
| Transaction | Completed | Reported as verified |

What was not recorded for the older job stays unknown. No conclusion here rests on it.

## Limits

- The summon menus themselves are unchanged. The census reads the menus as data; no creature was summoned in this check.
- Rollback: revert this branch. Nothing is saved.
