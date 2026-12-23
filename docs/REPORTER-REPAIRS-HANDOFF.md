# Reporter repairs: handoff

Six reported problems, each with its own pull request, merged together through #315 and released in v0.0.217.

| Repair | Pull request | Commit | State |
| --- | --- | --- | --- |
| 1. Reload before Ranged Spellstrike | #312 | `0d48d0d20` | Confirmed in the game |
| 2. Crossbow Training on firearms | #309 | `dfe6d326a` | Confirmed in the game |
| 3. Katana and wakizashi grip | #313 | `f1909bc4d` | Confirmed in the game |
| 4. Heirloom Weapon (Nodachi) | #310 | `b403919db` | Confirmed in the game |
| 5. Weapon Focus Plus groups | #311 | `656639980` | Confirmed in the game |
| 6. Gun Chemist bomb feat and gear | #314 | `622abf668` | Confirmed in the game |

The combined branch also carries the game tests, the changelog and the
[archetype stacking assessment](GUN-CHEMIST-ARCHETYPE-STACKING.md).

## What was tested

| | Baseline | Candidate |
| --- | --- | --- |
| Commit | `c8171700f` | `cc1c7de65` |
| Development purpose | `reporter-baseline` | `reporter-repairs-7` |
| Package SHA-256 | `40896fac17f02ca95137f822373fad10cfb2375fc4f5fdc24816d05b7c948fa7` | `6ff4923d34ca7bc30600122e6229e0f3c16145292c3f6295be0fafb7a2433b5c` |
| DLL SHA-256 | `8a2b5aab2c319899d0edce82cc3a3887b474ad4679aae3eb350d62ba292b05eb` | `843d74a42728fbb10f9797a7438d81ac591768ab74b798a487ac2f2739343dbc` |

- Focused tests on the candidate: 213 run, 0 failures.
- All 3507 registered tests: 0 failures, run at `06eb29399`. Its product code is the same as the candidate's. Two runs of
  the focused gate covered them, 3503 (95.5 s) and the remaining four. The repository checks passed too.
- With `master` at `b2cfce6a8` merged in, which adds #307 (Deadeye armed range): the mod and the test harness compile, and
  all 3513 registered tests pass, run at `6b405c033`. The game sessions below ran on `reporter-repairs-7`, which was built
  before #307. No game session has run on the combination.
- Game: Kingmaker 2.1.7b with Unity Mod Manager 0.32.4, in the disposable copy.
- Mods: Call of the Wild 1.14.4c-2.1, Favored Class 1.3.1, Tweak or Treat 1.1.0, Arms and Armor 1.0.10, Weapon Focus
  Plus 1.1.0. The last two were compiled from their public source, because the released files were not available.
- "Earlier" is package `reporter-repairs-5` (commit `019606bb9`, SHA-256
  `43196434354957d7e9de92db0eb307e618854dea3d29a79ebd494698457246e4`). Repairs 2, 4, 5 and 6 are identical in both packages.
- The later spellstrike and proficiency runs used the same package with a newer test harness.
- The three test faults on the first night were in the test scripts and were corrected. The affected parts passed when repeated.

| Session | Package | Launch times | Result |
| --- | --- | --- | --- |
| core-baseline | baseline | 490, 103, 199, 128, 128 s | Problems 1, 2, 4 and 6 reproduced |
| providers-baseline | baseline | 113, 130 s | Problems 2, 3 and 5 reproduced |
| proficiency-baseline | baseline | 105 s | Double penalty reproduced |
| core-candidate | earlier | 508, 104, 199, 128, 129 s | 2 and 4 pass; one fault in 1 found; test fault in 6 |
| providers-candidate | earlier | 115, 130 s | 2, 3 and 5 pass |
| alone-candidate | earlier | 169, 73, 98 s | 2 and 3 pass without other mods; test fault in 6 |
| spellstrike-candidate | final | 613 s | 1 passes |
| reach-candidate | final | 341 s | Shocking Grasp and crossbow rolls recorded |
| ordnance-candidate | final | 202 s | 6 passes with Call of the Wild |
| save-candidate | final | 89, 96, 71, 168 s | 3 and 6 pass without other mods; one test fault after loading |
| saveload-candidate | final | 88, 94 s | 3 and 6 pass through a save and a load |
| proficiency-candidate | final | 107 s | Single penalty with Arms and Armor |
| spellstrike-candidate, second run | final | 639 s | Marked failed: the test expected two shots, the game's full attack has three |
| spellstrike-candidate, third run | final | 615 s | 1 passes, with the expected number corrected |
| proficiency-candidate, second run | final | 116 s | Unchanged, one row added (see 3) |

Every session restored the disposable copy and the owner's files, and checked both.

## 1. Reload before Ranged Spellstrike

- **Baseline:** reproduced. The spell-carrying attack was made with the empty gun, always missed, and spent the slot. This
  happened with Snowball and Scorching Ray, in real time and in turn-based combat.
- **Change:** the normal reload runs first and the same spell follows once. If the gun can't be loaded, the cast is refused
  before the slot is spent.
- **Focused:** 54 tests, 0 failures.
- **In the game:** one reload, one round per shot, one slot and spell damage on the first shot's roll. A real miss and a
  misfire cost the slot. Automatic reload off and no ammunition cost nothing. Stop, a move order, a weapon change and the
  target's death during the reload each kept the slot. The first game run of this repair found one more fault, a refusal
  just after drawing the gun; it is fixed and tested.
- **Spell Combat:** the trials in core-baseline, core-candidate, the first spellstrike-candidate and reach-candidate ran
  with Spell Combat and Spellstrike both on, in real time and turn-based. The script did not set or record Spell Combat
  then. Two things show it: the character starts with both on, recorded in the second run before anything touched them, and
  casts in every one of those sessions were followed by a full attack, which the game allows only with Spell Combat on.
- **Both states:** the later spellstrike runs set both toggles in every trial and record them. Real time covers Spell
  Combat on and off, with a loaded and an empty gun. The turn-based empty cast has both on.

| Snowball trial, third run | Spell Combat | Shots and rounds | Reloads ordered | Slots | Result |
| --- | --- | --- | --- | --- | --- |
| Loaded gun | on | 3 of 3 | 0 | 1 | Pass |
| Empty gun | on | 3 of 3 | 1 | 1 | Pass |
| Loaded gun | off | 1 | 0 | 1 | Pass |
| Empty gun | off | 1 | 1 | 1 | Pass |
| Turn-based, empty gun | on | 3 of 3, all in the same turn | 1 | 1 | Pass |

  In all five, the spell's damage used the first shot's roll and no spell was left pending.

- **Three shots:** the character's own full attack is two. The game's Spellstrike effect adds one attack while the
  spell-carrying attack runs. The `master` package and a crossbow also fire three.
- **Remaining:** tested with a prepared Eldritch Archer 7 / Gunslinger 1, not the reporter's save. Not tested in the game:
  an Eldritch Scion's spontaneous slots, a full-round cast in turn-based combat. An ordinary attack order with an empty gun
  can still be refused in the three seconds after drawing it; that is older behaviour and was left alone.

Snowball uses the bullet's attack roll. With Call of the Wild's Reach Spellstrike, Shocking Grasp makes its own, so one can
hit while the other misses. A loaded gun does the same.

## 2. Crossbow Training on firearms

- **Baseline:** reproduced. Guns got +1/+1, and +3/+3 with Gloves of Dueling. Crossbow Weapon Focus and two Call of the
  Wild class features also reached them.
- **Change:** those rules pass over firearms. Point-Blank Master and Weapon Mastery taken for a crossbow therefore no longer
  cover firearms, and neither feat has a firearm choice.
- **Focused:** 30 tests, 0 failures.
- **In the game:** guns get 0 with and without the gloves; both donor crossbows keep +1/+1 and +3/+3. The same with Weapon
  Focus Plus active.
- **Remaining:** Zephyr's Gift (Air Blessing) was checked by reading and tests only.

## 3. Katana and wakizashi grip

- **Baseline:** reproduced with Call of the Wild, with and without Arms and Armor. The world model, the inventory character
  and the preview all kept the two-handed grip.
- **Change:** this mod's katana shows its one-handed grip while the other hand is occupied. The non-proficiency penalty is
  no longer applied twice with Arms and Armor.
- **Focused:** 48 tests, 0 failures.
- **In the game:** one-handed beside a wakizashi in the world, inventory and preview, two-handed when alone or in another set,
  and unchanged by a save and a load. The penalty with Arms and Armor went from -8 to -4.
- **Evidence:** `evidence/reporter-repairs/katana-wakizashi-preview.png`, before and after.
- **Found, not changed:** a character whose only katana training is Heirloom Weapon still gets -4 with a katana in two hands
  while Arms and Armor's default option is on; 0 was expected. Without that mod's penalty it is 0.
- **Remaining:** attacks in the world were checked through the game's animation state. The screenshots of them are unclear.

## 4. Heirloom Weapon (Nodachi)

- **Baseline:** not reproduced by the Chinese language alone. Reproduced with a translated name on Favored Class's Helpful
  trait: `Blocked:favored-class-helpful-presentation`. The reporter runs translated builds of that mod and Call of the Wild.
- **Change:** the trait is recognised by its structure, not its English name. A different structure is still refused and
  rolled back.
- **Focused:** 21 tests, 0 failures.
- **In the game:** Nodachi, Katana and Elven Branched Spear once each in Chinese and English, also with the translated name.
  A trait with two ranks was refused.
- **Remaining:** the reporter's own translated files were not run. Not tested in the game: Favored Class traits switched off.
- The `UnsupportedBinary` warning in the report belongs to the separate favored-class bonus integration. It is unchanged.

## 5. Weapon Focus Plus groups

- **Baseline:** reproduced. None of the four pairings shared Weapon Focus.
- **Change:** the weapons are added to the groups in memory. The other mod's file is never written.
- **Focused:** 21 tests, 0 failures.
- **In the game:** +1 in both directions for all four pairings, +1 when both feats are taken, and nothing from Weapon Focus
  (Longbow). Exact feats without the mod, and Finesse Training with the wakizashi and spear, work.
- **Remaining:** none known.

## 6. Gun Chemist bomb feat and gear

- **Baseline:** reproduced. The feat was unavailable, and neither it nor the items changed a round.
- **Change:** both now apply when the round is infused. The [gear list](GUN-CHEMIST-BOMB-GEAR.md) names what is supported.
- **Focused:** 83 tests, 0 failures.
- **In the game:** DC 18 without bonuses, 20 with the feat or the gloves, 22 with both, still 20 when the gloves came off
  after infusing. Acerbic Ring gave a fifth die, Explosion Ring one packet of 12. Force knockdown, Exploding Bullet and a
  transferred round survived a save and a load, and each was delivered once.
- **Remaining:** Gear's Rule was checked by reading and tests only. A miss and a misfire with bonuses on the round were not run.

## Checks not run

- The release build and the package compatibility matrix. They belong to a release candidate.
- The reporter's own save and translated mod files. The save was only read, and the translated trait name was imitated.
- #303, the earlier diagnostic pull request, was left as it is.

## Merging

All six repairs go into `master` together through #315, as one merge commit. The six separate pull requests are contained
in it. It is not released.
