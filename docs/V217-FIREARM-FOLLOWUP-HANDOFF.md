# v0.0.217 firearm follow-up: handoff

Eight reported problems, all repaired on `codex/v217-firearm-followup` (draft PR #320, based on v0.0.218). Not merged, not
released.

| Repair | Commit | State |
| --- | --- | --- |
| 1. Point-Blank Master for firearms | `d8eb8b3cf`, `be9aab705`, `66981740b` | Confirmed in the game |
| 2. Ranged Study | `d8eb8b3cf` | Confirmed in the game |
| 3. Extra Discovery | `d4a9b817a` | Confirmed in the game |
| 4. Ordnance damage in the combat log | `a635e7818` | Confirmed in the game |
| 5. Weapon Focus Plus labels | `d5fdd07ce` | Confirmed in the game |
| 6. Stored pistol beside the inventory character | `5c1660315` | Confirmed in the game |
| 7. Snap Shot with firearms | `2bcb442b1` | Confirmed in the game |
| 8. Dashed line that stays | `d8eb8b3cf`, `be9aab705` | Confirmed in the game |

The message of `d8eb8b3cf` names only Point-Blank Master. It also holds repairs 2 and 8. Repair 7 has the highest risk; its
product change is one commit and can be taken out on its own.

## What was tested

| | Baseline | Candidate |
| --- | --- | --- |
| Commit | `57ab042b6` | `66981740b` |
| Development purpose | `followup-baseline` | `followup-3` |
| Package SHA-256 | `c6a3275ca52fe3fbd24bf983ea0f63c995f6df41eb645601199b32d7161e963b` | `8e808da7932c38c55db8ffd5c67c7e35511591fbc294f3c21345e4b367d775c5` |
| DLL SHA-256 | `ec9fd0e9beb798f30bf7ee28661dd54f7ccce9badd7461ea8f27db31afe09d02` | `69d0159e7849598ad9ea8b6c330712e154a9e152439549172578656fbbeada90` |

- Focused tests in the candidate build: 172 of 3529 run, 0 failures.
- All 3529 registered tests run in the review gate, about 95 s, 0 failures. An earlier run of them found one older test that
  checked the wording of a file changed by repair 6; it now checks the rule itself. The repository checks were not run.
- Later commits change only the test harness, its session files and documents, not the mod.
- "Earlier" is package `followup-2` (commit `85bc6d0e1`, SHA-256
  `8bbf5269bf9a5fdabddfa743be8076cfc9de3ab4fbbe74458b800ca9ac9efbb2`). The only product change after it is the last part of
  repair 1.
- Every session ran on DATA, in the disposable game copy: Kingmaker 2.1.7b, Unity Mod Manager 0.32.4.
- Optional mods: Call of the Wild 1.14.4c-2.1, Favored Class 1.3.1, Tweak or Treat 1.1.0, Races Unleashed 1.0.11, and Arms
  and Armor 1.0.10 and Weapon Focus Plus 1.1.0. The last two were compiled from their public source. The reporter's own translated
  builds were not available.

| Session | Package | Launch times | Result |
| --- | --- | --- | --- |
| alone-baseline | baseline | 111, 105, 83 s | Test faults; the stored pistol (6) reproduced |
| providers-baseline | baseline | 166, 853, 859 s | 2, 3 and 5 reproduced; the other two launches ran out of time |
| alone-baseline, second run | baseline | 136, 181, 83 s | 1, 4, 6 and the self-line of 8 reproduced |
| alone-baseline, third run | baseline | 188, 540 s | The line that stays (8) reproduced; second launch stalled in a test |
| alone-candidate | earlier | 169, 185, 87, 152 s | 4, 6 and 8 as intended; wrong expectations in the test |
| providers-candidate | earlier | 175, 118, 273 s | 2 and 3 pass; test faults in 5 and 7 |
| alone-candidate, second run | earlier | 157, 196, 115, 165 s | Found the gap in repair 1 |
| providers-candidate, second run | earlier | 184, 124, 230 s | 3 and 5 pass, also in Chinese; test faults in 2 and 7 |
| alone-candidate, third run | final | 169, 195, 112, 162 s | 1, 4, 5, 6 and 8 pass; one test fault in 1 |
| providers-candidate, third run | final | 193, 158, 341 s | 2, 3 and 5 pass; 7 passes in real time |
| regression-candidate | final | 857, 754 s | Weapon groups, grips and Heirlooms pass; two scripts stalled when run after others in one game |
| deadeye-candidate | final | 463 s | Passes |
| reactions-candidate | final | 407 s | 1 passes with the optional mods; 7 passes in real time, turn-based partly |
| turn-based-candidate | final | 160 s | 7 passes turn-based |
| regression-candidate, second run | final | 210, 629, 116, 135 s | Passes, one script per launch |

Every session restored the disposable copy and the owner's files, and checked both. Marked failures were read one by one; each
is explained above or below.

## 1. Point-Blank Master for firearms

- **Baseline:** reproduced. The feat has no firearm choice. It had none in the version before v0.0.217 either; v0.0.217 only
  stopped the crossbow choice from covering firearms.
- **Change:** the game's own feat offers the pistol, musket and blunderbuss. The matching Weapon Specialization is needed. Only
  the shot stops provoking.
- **In the game:** each firearm can be taken with its own Specialization and not with another one. A mastered pistol, musket,
  blunderbuss and off-hand pistol provoked nothing; the wrong mastery provoked once. Crossbows behave as before. Reloading
  still provoked once, and the shot after it did not. The same with the optional mods. It survives a save and a load.
- **Found on the way:** the feat also asks for Weapon Specialization with "a ranged weapon", which the game never grants to a
  firearm. A fighter without a bow or crossbow Specialization could still not open it. Fixed in `66981740b`: the reported
  build can now take it, on the same level as the Specialization or later, exactly as a crossbow user can.
- **Remaining:** routes that skip prerequisites, such as an archer's bonus feats from other mods, were not run.

## 2. Ranged Study

- **Baseline:** reproduced. Refused with Weapon Focus in any firearm, accepted with a bow or crossbow.
- **Change:** Weapon Focus with a firearm is one more accepted alternative. The feat is otherwise unchanged.
- **In the game:** accepted with each firearm, refused with a longsword or no focus. The studied bonus (+3), the 2d6 strike and
  what the strike uses up are the same for a firearm and a longbow.

## 3. Extra Discovery

- **Baseline:** reproduced. Ordinary Discovery offers all eleven Gun Chemist discoveries, Extra Discovery none.
- **Change:** Extra Discovery offers the same eleven at the same levels, once each. It leaves out the bomb discoveries that
  Alchemical Ordnance replaces. An ordinary Alchemist's list is unchanged.
- **In the game:** offered and refused correctly at levels 5, 7, 9, 11 and 13. Force ordnance taken this way worked after a
  save and a load.
- **Remaining:** none known.

## 4. Ordnance damage in the combat log

- **Baseline:** reproduced: `7d4 = 27`. The damage was right and the formula left out the bonus.
- **Change:** the log shows the whole formula, for example `7d4+10 = 28 Force`. Damage is unchanged.
- **In the game:** a positive, a zero and a negative bonus, resistance, immunity, holy damage halved against a neutral target,
  splash, and the separate 12 of the Explosion Ring. Every line matched the hit points lost, in English and Chinese.
- The game itself writes a negative bonus as `7d6–-2`. That is its own style for every ability.

## 5. Weapon Focus Plus labels

- **Baseline:** reproduced. All three firearms were labelled "Crossbows".
- **Change:** firearms show no group. Katana, wakizashi, nodachi and elven branched spear show theirs.
- **In the game:** all three label formats and a renamed group, in English and Chinese. Without the mod nothing changes.
- Firearms sharing no group is intended. [A separate proposal](FIREARMS-TRAINING-GROUP-PROPOSAL.md) covers a training group.

## 6. Stored pistol beside the inventory character

- **Baseline:** reproduced in every weapon set, after reopening and after a load.
- **Change:** a pistol in a set that is not selected is hidden on the inventory character.
- **In the game:** stored pistols hidden, the selected one shown, musket and longsword unchanged, also after a load.
- **Evidence:** `evidence/v217-firearm-followup/inventory-stored-pistol.png`, before and after.

## 7. Snap Shot with firearms (Call of the Wild)

- **Baseline:** reproduced. Weapon Focus with a firearm never helped. Weapon Focus with a crossbow wrongly made a pistol react.
- **Change:** the matching Weapon Focus counts. The main-hand firearm threatens when it could really fire: loaded, or empty
  with automatic reloading on, cartridges at hand and a free reload. One reaction fires one shot. If the reload provokes, those
  attacks come first. A firearm that cannot fire does not use up the opportunity.
- **In the game, real time:** each firearm with matching and other focus; empty with automatic reloading off, with a reload that
  costs an action, without cartridges, and with a free reload; wrecked; Combat Reflexes; a sword in the other hand; the reach of
  Improved and the damage of Greater Snap Shot; Deadeye adds no reach; an enemy that shoots or walks away; two opponents who both
  have the feat. Crossbows react as before.
- **In the game, turn-based:** a loaded pistol, an empty one with a free reload, an empty one that must not react, and a sword as
  the control. Each reacted, or did not, exactly as in real time.
- **Limits by design:** main hand only; no reload that must holster the other pistol first; Lightning Reload is not used.
- **Remaining:** not run in the game: a blocked reload hand, an infused round, a Broken firearm, changing weapons while a
  reaction waits.

## 8. Dashed line that stays

- **Baseline:** reproduced. Pointing an empty pistol with automatic reloading at an enemy drew a line from the shooter to
  itself. If the enemy died and the fight ended during that order, the line stayed, standing and walking.
- **Change:** no line is drawn to the shooter itself while the click would reload.
- **In the game:** the line is gone in that sequence. The ordinary line to the enemy still appears for a loaded pistol, armed
  Deadeye and a crossbow, and ends with the fight.

## Checked and left alone

- **Bombardier's Utility Belt:** gives an Alchemist four more bombs a day (8 to 12) and a Gun Chemist no more uses of Alchemical
  Ordnance (8 stays 8). It was left out on purpose in v0.0.217. Whether it should count is Howie's decision.
- **Bomb gear:** Ability Focus and Bombthrower's Gloves +2 DC each, Acerbic Ring one die, Explosion Ring 12 force once.
- **Deadeye:** arming costs one grit and no action. The longer shot spends the standard action and leaves the move action.
- **Ranged Spellstrike with an empty gun:** Snowball, Scorching Ray and Reach Shocking Grasp, in real time, and Snowball
  turn-based.
- **Grips and weapon groups:** katana and wakizashi, all Heirlooms, Crossbow Training and shared Weapon Focus as in v0.0.217.
