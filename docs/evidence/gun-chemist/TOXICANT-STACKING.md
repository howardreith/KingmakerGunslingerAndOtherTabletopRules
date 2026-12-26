# Toxicant / Gun Chemist: verification · 25–26 December 2026

Product 0.0.218 plus branch `codex/gun-chemist-toxicant-stack`, from master `57ab042b6`. Merged as `f688fa45b` (#322) and
released in 0.0.219 with only the version changed. What the pair does and why it is
the only one: [archetype stacking](../../GUN-CHEMIST-ARCHETYPE-STACKING.md).

## Inputs

| Input | Identity |
| --- | --- |
| Final product source | `86c1927c5`. Later commits change only tests, harness, sessions and documents. |
| First product source, tested on DATA | `77c15e31b`, ZIP `9862788ac58a46af242bb6d771cf386e0bc9d48b114817f3899604c6ddf950b0`, DLL `f86150fc0fbc1688f3caa58ddf8800460e421935fcffc05980fe309fa1f6b906` |
| Final package built on DATA | ZIP `550bd861f0a8fb170942a447ac547f9b61a349045c6a5d0f136f7554462db8fd`, DLL `a6241b9652aa1972ae140b275255395459811c5c23f032e66f9470bf280859fe` |
| Kingmaker | 2.1.7b |
| Call of the Wild | 1.14.4c-2.1, `4ebf8e1e…b26915` |
| Favored Class | 1.3.1, `dcd3adf9…aac26c` |
| Tweak or Treat, Races Unleashed, Craft Magic Items | 1.1.0, 1.0.11, 2.1.0 |
| Loader | DATA `umm-0.31.1`, OLD LAPTOP `umm-0.32.4` |

The laptop builds its own package from the tested commit, so its hashes differ from DATA's. Every session used the
disposable game copy. Each verified the installed game, mods, saves and settings afterwards.

## The archetype list, before and after

Compared with the unmodified `57ab042b6` by the mission's `check_gun_chemist_stack.py`, which passed for all five.

| Profile | Rows before | Rows after | Change |
| --- | ---: | ---: | --- |
| Call of the Wild + Favored Class | 15 | 16 | The pair, last, after Chirurgeon / Toxicant |
| The same + Tweak or Treat, Craft Magic Items, Races Unleashed | 17 | 18 | The pair, last, after Beastmorph / Mindchemist |
| Call of the Wild without Favored Class | 7 | 7 | None |
| Neither mod | 4 | 4 | None |
| Gunslinger module off | 14 | 14 | None. The pair's identity stays registered for saves. |

The lists before the change were read on DATA from the unmodified master build with the same mod versions.

![The pair selected during character creation](toxicant-stacking/creation-pair-description.jpg)

![The pair selected during retraining, on DATA. The pointer's tooltip covers part of the screen.](toxicant-stacking/retraining-pair-description.jpg)

![The end of the list during retraining](toxicant-stacking/retraining-pair-neighbors.jpg)

## Final product, OLD LAPTOP

Each session is under `runtime-evidence/loader-compat` on that machine. Its ID ends with the session name.

| Session | Commit | Result |
| --- | --- | --- |
| `20261226T054622Z` publication | `0c1905771` | PASS, 47 of 47 cases |
| `20261226T060649Z` presentation | `0c1905771` | PASS, creation and retraining |
| `20261226T064601Z` poison and shots | `45fd865ac` | PASS |
| `20261226T065635Z` list with every mod | `45fd865ac` | PASS, 18 rows |
| `20261226T070030Z` list with the two mods | `45fd865ac` | PASS, 16 rows |
| `20261226T070422Z` levels 1–20 | `45fd865ac` | PASS |
| `20261226T070820Z` saves, module off and on | `45fd865ac` | PASS, 6 game starts |
| `20261226T073244Z` existing Gun Chemist combat tests, run on the pair | `45fd865ac` | PASS, 4 game starts |
| `20261226T090306Z` creation, Intelligence, multiclassing, retraining | `cc30ffb37` | PASS |
| `20261226T092608Z` Repeat Fire, saved, module off and on | `cc30ffb37` | PASS, 6 game starts |
| `20261226T100206Z` publication rollback | `cc30ffb37` | PASS |
| `20261226T101933Z` list without either mod | `cc30ffb37` | PASS, 4 rows, pair withheld |
| `20261226T103041Z` list without Favored Class | `cc30ffb37` | PASS, 7 rows, pair withheld |
| `20261226T103425Z` presentation with every mod | `cc30ffb37` | PASS, creation and retraining |
| `20261226T104809Z` discoveries without Tweak or Treat and Races Unleashed | `cc30ffb37` | PASS |
| `20261226T110656Z` discoveries with every mod | `cc30ffb37` | PASS |

The discovery checks include the Ifrit and Bonus Bombs options.

Package hashes, ZIP and DLL:

| Commit | ZIP | DLL |
| --- | --- | --- |
| `0c1905771` | `06a9f5c22b60f9dcd34b3505d5b3c074539a1f354ba96e20f69e6ed527ae97d9` | `1b246a5dfd9b59eb6c6bd9cc08c0b8cb11b7e78476443aa2f566c0e76f06b55c` |
| `45fd865ac` | `7fde2a8d513bca559dbe5fc9299d9aee3f623d191ceb897b7c01a5f3a1669344` | `1ef7da32dd091e5d3504b06c035d3426420417675332778e4325c281839370e1` |
| `cc30ffb37` | `1b4e84f465a9c161e15ce705b336e00bff01c6b2da7867de1cf362c1723a6faf` | `7c6d9f9490e4364a4192ad7654afa889fa52a543b7bab408682b47e8975dc294` |

## Final product, DATA

The package built from `86c1927c5`, with the older loader.

| Session | Result |
| --- | --- |
| `20261226T092757Z` publication | PASS, 47 of 47 cases |
| `20261226T093024Z` presentation | PASS, creation and retraining |
| `20261226T093323Z` list with the two mods | PASS, 16 rows |
| `20261226T093543Z` saves, module off and on | PASS, 6 game starts |

All five lists in the table above were compared on the final product on the laptop. The first and the last were also
compared on DATA.

## Publication

A first pass adds one row. A second finds the same row and adds nothing. The other cases break one thing at a time: a
missing, reversed, nested, malformed or foreign claim on the identity, name or members; changed trades; missing
Toxicant grants; a host that stopped halfway; a refusal in either direction; and a failure while writing. Each time the
pair is withheld or rolled back, and every archetype, combination and library entry is as it was.

These cases run inside the game on deliberately altered data. They do not come from a player's installation.

## Levels

- Creation can be cancelled at level 1 and leaves no class level behind.
- Levels 1–20 through the game's own level-up. At every level the class features had the expected ranks. No bombs,
  Mutagen, Throw Anything, Poison Resistance or Poison Immunity.
- The base Alchemist, Toxicant, Gun Chemist and Grenadier / Toxicant also kept their expected features.
- **Level 6 offers three choices:** Repeat Fire, a discovery and a poison improvement. All three were made.
- One starter kit, given once.

## Poison and shots

Level 8, Intelligence 18. Both pools hold 12 and a rest refills both.

| Attack | Poison uses | Ordnance on hit | Poison on target |
| --- | ---: | --- | --- |
| Uncoated ordinary shot | 0 | None | None |
| Coated bow | 1 | None | 1, DC 18 |
| Coated pistol, ordinary round | 1 | None | 1, DC 18 |
| Uncoated infused shot | 0 | 1 delivery | None |
| Coated infused shot | 1 | 1 delivery | 1 |
| Coated infused miss | 1 | None | None. The coating is lost. |
| Coated Exploding shot | 1 | Splash and direct damage | 1, on the target |
| Full attack, two infused shots, one coating | 1 | 2 deliveries | 1, from the first hit |
| Touch | 1 | None | 1 |

- Coating a weapon is a Standard action at level 1 and a Swift action by level 7. Touch is a Standard action. Neither spends an ordnance use.
- A plain Toxicant gave the same results with the bow, pistol and touch.
- Ability Focus raises the poison's DC to 20.

These are Call of the Wild's own poison rules. The Gunslinger module changes none of them.

## Saves and retraining

- **Saves.** The pair at levels 1 and 7, and a plain Gun Chemist and a Grenadier / Toxicant at level 7, were saved. Each
  came back from a fresh game start with its archetypes, pools and choices. The level 7 pair also kept its coated,
  loaded and infused pistol, then took level 8. With the Gunslinger module off, the level 7 characters loaded unchanged.
- **Retraining.** A level 1 character retrained into the pair, away and back through the game's own retraining. A
  cancelled attempt changed nothing. Leaving removes the features and ends
  that character's active infusions; another character's stay. Coming back gives no second starter kit and no second
  crafting allowance before a rest.
- **Multiclassing** with Gunslinger works in either order.

## Failed sessions

| Session | Cause |
| --- | --- |
| `20261226T055111Z` poison, laptop | The laptop had turn-based mode on, so the script never finished. The scripts now turn it off. |
| `20261226T065245Z` lifecycle and `20261226T072422Z` repeat fire, laptop | The older scripts could not finish Call of the Wild's level 1 choices. They stopped before testing the pair. |
| `005136Z`, `005412Z`, `005622Z`, `020132Z`, `022544Z`, `030524Z`, DATA | Script faults found while writing the tests. |
| `034037Z`, `034347Z` presentation, with the two mods and with every mod, DATA | The new row was not scrolled into view. |
| `032153Z` comparison, DATA | Two older scripts have outdated expectations. The pair and the plain Gun Chemist gave identical findings. |

## First product build, DATA

On `77c15e31b`, before the review corrections and with the older loader. All passed: the list in all four mod setups,
publication (27 cases), levels, saves, combat tests, publication rollback and three discovery checks. The later corrections
tighten the checks before publication and do not change what the pair is or grants.

## Other checks

- Complete domain suite: 3,525 cases, no failures. One symbolic-link case does not apply on this machine.
- `Build-Local.ps1` for `86c1927c5`: passed.
- `check_gun_chemist_stack.py --self-test`: passed.
- Four read-only Codex reviews. The first three found real defects in the checks and in keeping saved identities. All
  were corrected. The fourth found no blocking or important issue.

Every session left the installed game, mods, saves and settings as they were, and confirmed it.

## Not tested

- Retraining a character above level 1.
- Loading a save of the pair with Call of the Wild or Favored Class removed. Only the warning's rules are tested.
- Favored Class's dwarf favored-class bonus that depends on Mutagen.
- Whether Favored Class also finished the classes after Alchemist. It leaves no sign of that.
