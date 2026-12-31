# Known issue S06-B: the summon census failed because another mod listed a spell

31 December 2026, branch `codex/ki-s06b-template-census`. Disposition: `TEST_FIXED`.

Players are not affected. Only a check of this mod's own summon menus changes.

## Scope

- Base: `master` at `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222), still current at the check before handoff.
- Other open PRs, checked at intake and again before handoff (31 December 2026, 12:52): #303 (`664ef57df`), #329 (`dd2989d62`), #331 (`f562201c1`), #332 (`b59b8352e`) and #333 (`3080939da`), all drafts. Shared with them are only registration lines: `Program.cs` (#329, #331, #332).
- Changed: `Summoning/InheritedTemplateCastContracts.cs`, the census scenario and a domain test.

## Cause and change

With the laptop's set of mods the census failed for Summon Monster I and Summon Nature's Ally I. ZFavoredClass had put the first spell on
three more class lists, and Tweak or Treat the second on one, after this mod had published its menus. That is legitimate and does not touch
the menu. The census took each of these four entries for damage to the menu.

The census now names what was added. It sets aside exactly one kind of addition: a listing on another class's spell list, after the
published parts, at this spell's own level, for a list that is not named yet. Every other addition, replacement or changed template still
fails.

## Proof

Native scenario `disposable-alternate-summoning-contracts`, both times on the old laptop. [Sanitized record](../evidence/known-issues/s06-b-summon-census.json).

| | Baseline, v0.0.217 (`b7b3d5948`), 24 December | This branch (`a0f1a0dbe`), 31 December |
|---|---|---|
| Runner job | 51635751543 | 53006689278 |
| Assertions | 22 of 23; the census failed | 23 of 23 |
| Summon Monster I | Four additions instead of one, not named | The menu, and three class lists of ZFavoredClass |
| Summon Nature's Ally I | Two additions instead of one, not named | The menu, and one class list of Tweak or Treat |
| The other 46 of 48 recorded spells | Unchanged | Unchanged |

- The two census files are the same in v0.0.217 and v0.0.222, so the older baseline also stands for the current release. It was not repeated.
- **The runner itself reports `unknown` for job 53006689278.** The test finished, but GitHub refused the upload because the account's artifact
  storage was full. `kmtest` recovered the verdict `pass` from the laptop. The job was not repeated.
- The laptop's mod folder and loader settings were restored exactly.
- That broken input still fails is shown by the domain test, not in the game: the same list twice, another spell level, an entry without a
  list, an entry before the menu, a list the spell already names, an entry in place of the menu, and a changed template beside an entry.
- Wide gate (`-Filter .`): 3555 of 3559 registered tests, 0 failures.

## Limits

- The summon menus themselves are unchanged. The census reads the menus as data; no creature was summoned in this check.
- Rollback: revert this branch. Nothing is saved.
