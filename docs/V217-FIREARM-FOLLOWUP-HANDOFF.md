# v0.0.217 firearm follow-up: handoff

Nine reported problems: the eight of the first report and, added later by Howie, the Ring of Circumstances. Each has a repair on
`codex/v217-firearm-followup` (PR #320). Released in 0.0.220, together with Mounted Combat and Black Tentacles (PR #321). What was measured and
what was not is in each section.

| Repair | Commits | State |
| --- | --- | --- |
| 1. Point-Blank Master for firearms | `d8eb8b3cf`, `be9aab705`, `66981740b` | Confirmed in the game |
| 2. Ranged Study | `d8eb8b3cf`, `d87f1cdd6` | Confirmed in the game |
| 3. Extra Discovery | `d4a9b817a`, `136ccf3ba`, `ba85644d2` | Confirmed in the game |
| 4. Ordnance damage in the combat log | `a635e7818` | Confirmed in the game |
| 5. Weapon Focus Plus labels | `d5fdd07ce`, `136ccf3ba` | Confirmed in the game |
| 6. Stored pistol beside the inventory character | `5c1660315` | Confirmed in the game |
| 7. Snap Shot with firearms | `2bcb442b1`, `d87f1cdd6`, `e55a45e59`, `ba85644d2`, `a532bade1` | Confirmed in the game, with the limits below |
| 8. Dashed line that stays | `d8eb8b3cf`, `be9aab705`, `136ccf3ba` | Confirmed in the game |
| 9. Ring of Circumstances with ordnance | `30943a008` | Confirmed in the game |

The message of `d8eb8b3cf` names only Point-Blank Master. It also holds repairs 2 and 8. Repair 7 has the highest risk. Its code
is in `CotwFirearmSnapShot.cs` and `ReactionReloadPolicy.cs`, with small additions in `LightningReloadRuntime.cs` and
`GunChemistRuntime.cs`, so it can be taken out on its own.

v0.0.219 was released during this work and is merged into the branch. Only `CHANGELOG.md` conflicted: its 0.0.219 entry is unchanged, and
everything pending was under one Unreleased heading. On that base, as `followup-8`, repairs 3, 7 and 9 and the turn-based and two-opponent
cases were run. Repairs 2, 4, 5, 6 and 8 were last run on v0.0.218; their own code did not change.

**Follow-up to the review of 26 December.** Howie's review found two things:

1. *Snap Shot could provoke for a reload that it then gave up.* The mod compared the cartridge choice only when it loaded. Reproduced on
   `followup-7` (`040710Z`), repaired in `a532bade1`, and run again on `followup-8` (`041758Z`). Section 7 has the numbers.
2. *The Extra Discovery test refused the new Toxicant / Gun Chemist.* A fault of the test, not of the mod. The combination is now a positive case
   (section 3).

## What was tested

| Package | Commit | Contents | Package SHA-256 | Mod DLL SHA-256 |
| --- | --- | --- | --- | --- |
| **`followup-8`** | `a532bade1` | all nine repairs with v0.0.219, the current mod code | `0233648bc0152fd0050401471773c6126c943c2e21c76b1034ee12f1c9774e29` | `865d772a28407433c35c08834b2f83aec1f590102b201505cb16df15003e31ac` |
| `followup-7` | `ba3e3a259` | all nine repairs on v0.0.218, before `a532bade1` | `a62f4a3657b1dc7c12dee4e4b2f50fc451f00fb12602af4c26104d84262b1f2c` | `37c455e2e8d0cb7465e95013507580234b2dc7bbe1c7e148541732e2d76d9991` |
| `followup-6` | `dd2dd32eb` | all nine repairs, before `ba85644d2` | `62603f33bdeb9f0eb4c6f3c66a14fbbb4a507768515025bcc414cf10f77d9e70` | `25d32aa3185b9d3f1f5cd71273f29d91c2f3265ab47ed46eed9909c8e7fec600` |
| `followup-5` | `3439df831` | the first eight repairs | `ef34053e5565dfe5b3871f0b60a0eecbe306b0a521454823674ed5cec651218a` | `73d0eedf987aa726c0114b08f13af18868149cc8bbb5793da5eddc103e8c6501` |
| `followup-baseline` | `57ab042b6` | v0.0.218, before any repair | `c6a3275ca52fe3fbd24bf983ea0f63c995f6df41eb645601199b32d7161e963b` | `ec9fd0e9beb798f30bf7ee28661dd54f7ccce9badd7461ea8f27db31afe09d02` |
| `followup-merged` | `12c6d3daf`, a local trial merge that was not pushed | `dd2dd32eb` with v0.0.219 | `b67c3d56f2a67b6c3094560cf71d78058d3b81d96da0990ff2a8184bafb1bbc0` | `6ad757e8f6385891d31fadcd85601755ac7cb34a6efcfcc7482a1deaa380b9a1` |

The ring repair is the only mod change between `followup-5` and `followup-6`. Between `followup-6` and `followup-7` there are two, both in
`ba85644d2`: an enemy that only drops out of sight no longer draws a firearm's Snap Shot, and Extra Discovery needs Tweak or Treat switched on
and unchanged in identity. `followup-8` adds v0.0.219 and `a532bade1`. Earlier candidates appear in the run records.

- Offline tests before v0.0.219 was merged: 3531 were registered. The complete run on commit `6e4f8cd2f` selected 3527: 3526 passed and one does not apply to this
  machine; the other 4 are selected only by name. It took 80 s. After that commit the mod code changed only in `ba85644d2`, whose
  84 Gun Chemist tests passed. The next complete run, on `483b8743c`, failed one test outside that filter: it still looked for the
  Snap Shot code in its form before `ba85644d2`. The test was brought up to date; the mod code was not changed. With v0.0.219
  and the cartridge repair the complete run passed; 3538 are registered. It is repeated on the reviewed commit; its result is in the review record. The repository checks
  were not run.
- Every session in the table ran on DATA, in the disposable game copy: Kingmaker 2.1.7b, Unity Mod Manager 0.32.4.
- Optional mods: Call of the Wild 1.14.4c-2.1, Favored Class 1.3.1, Tweak or Treat 1.1.0, Races Unleashed 1.0.11, and Arms and
  Armor 1.0.10 and Weapon Focus Plus 1.1.0. The last two were compiled from their public source. The reporter's own translated
  builds were not available.
- "In the game" below means measured in a running game. What was only read in code or tested offline is marked so.

The decisive runs of 26 December 2026. Times are UTC and are the start of the record's name.

| Run | Package | Covers | Result | Seconds |
| --- | --- | --- | --- | --- |
| `155632Z` snap bounds | `followup-5` | 7: refusals, interruptions, reloads, Gun Chemist; provider checks | pass | 225 + 159 |
| `140229Z` reactions | `followup-5` | 1 and 7 in real time, two opponents | pass | 371 |
| `140909Z` turn-based | `followup-5` | 7 turn-based | pass | 192 |
| `141248Z` alone | `followup-5` | 1, 3, 4, 6 and 8 without other mods, with a save and a fresh load | pass | 190 + 417 + 151 + 220 |
| `160315Z` lines | `followup-5` | 1 (reload inside a full attack) and 4 in Chinese | pass | 139 + 211 |
| | | 8: the line states | failed on mistakes in the test | 89 |
| `161052Z` providers | `followup-5` | 7 with Call of the Wild | pass | 260 |
| | | 2, 3 and 5 | failed only on the item cards, a mistake in the test | 217 + 120 |
| `162117Z` regression | `followup-5` | bomb gear, belt, Spellstrike, groups, grips | pass | 208 + 610 + 108 + 128 |
| `163914Z` Deadeye | `followup-5` | Deadeye reach, costs and predictions | pass | 483 |
| `164736Z` damage | `followup-baseline` | 4 before the repair: `7d4 = 29` for 19 on the dice and +10 | pass | 213 |
| `182655Z` lines | `followup-6` | 8: the line states; 1 and 4 again | pass | 85 + 144 + 213 |
| `183435Z` providers | `followup-6` | 2, 3, 5 and 7, with the cards read as drawn | pass | 217 + 118 + 250 |
| `214317Z` ring | `followup-baseline` | 9 before the repair | pass, the fault shows | 147 |
| `213630Z` ring | `followup-6` | 9, with a save and a fresh load | pass | 200 + 88 + 95 |
| `214607Z` ring | `followup-merged` | 9 with v0.0.219, a Toxicant who is also a Gun Chemist, and Call of the Wild | pass | 232 |
| `215021Z` ring | `followup-6` | 9 with Call of the Wild; its second launch repeats 4 | pass | 232 + 200 |

The next runs were made after 8 p.m. local time, so their names begin with `20261227`.

| Run | Package | Covers | Result | Seconds |
| --- | --- | --- | --- | --- |
| `010137Z` layouts | `followup-baseline` | 6 and 8 before the repair, from start to end | pass, both faults show | 104 + 266 |
| `010805Z`, `015012Z`, `020438Z` layouts | `followup-7` | 6 and 8, the same steps, with the line states in the first launch; 6 again after a fresh load | failed: one walk, see below; the rest passed | 499, 497, 496 |
| `021510Z` line walk | `followup-baseline` | that walk before the repairs, recorded and not judged | the character does not walk either | 123 |
| `021735Z` line walk | `followup-7` | the same launch | failed in the same way | 118 |
| `011658Z` snap bounds | `followup-7` | 7 and the provider checks | failed on two mistakes in the test | 253 + 158 |
| `012406Z` providers | `followup-7` | 2, 3, 5 and 7, with drawn cards in two languages | pass | 244 + 142 + 249 |
| `013511Z` lines | `followup-7` | 8: the line states; 1 and 4 again | pass | 87 + 146 + 210 |
| `014257Z` snap bounds | `followup-7` | 7: 38 cases, among them an enemy out of sight and a lost right to fire; Gun Chemist; provider checks | pass | 251 + 159 |
| `022014Z` layouts | `followup-7` | 6 and 8, the same steps as `010137Z`; 6 again after a fresh load | pass | 108 + 268 + 110 |

Runs for the follow-up to the review, on DATA like the others:

| Run | Package | Covers | Result | Seconds |
| --- | --- | --- | --- | --- |
| `040710Z` cartridge switch | `followup-7` | 7: other cartridges chosen, before that repair | failed as expected in four cases, and on one mistake in the test | 149 |
| `041758Z` cartridge switch | `followup-8` | the same nine cases | pass | 145 |
| `042045Z` Toxicant / Gun Chemist | `followup-8` | nothing: Tweak or Treat did not load, because the recipe left out Races Unleashed | failed | 107 + 109 |
| `042458Z` Toxicant / Gun Chemist | `followup-8` | 3 and 9 with Call of the Wild, Favored Class and Tweak or Treat; save and fresh load | pass | 119 + 125 + 231 |
| `043314Z` snap bounds | `followup-8` | 7: 38 cases; Gun Chemist, now with a switch before an infused reload; provider checks | pass | 252 + 166 |
| `044043Z` turn-based | `followup-8` | 7 turn-based: a free reload, a loaded pistol, an empty one that must not react, a sword | pass | 154 |
| `044338Z` reactions | `followup-8` | 1 and 7 in real time and turn-based, two opponents with the feat | pass | 326 |
| `045155Z` ring | `followup-8` | 9 without other mods, with a save and a fresh load | the table passes; the fresh load failed on a companion's save, see below | 203 + 90 + 95 |
| `045937Z` ring | `followup-8` | the same, with the companions quiet while shots are judged | pass | 201 + 88 + 114 |

In `045155Z` the three saved rounds were rolled against 29 as they should be, but the last target also rolled a save at DC 13. That save is in the record of
`213630Z` too, just after a shot. Every save now names its source: it comes from Kanerah's Burning Infusion. The companions of that room had joined the fight.

**A failure that is not explained.** With the reported line and the line states in one launch, the character of the second scene does not walk after
the test has ended that fight by force. Its order, its path and its wish to move are there, and the game is neither paused nor waiting. The build
before the repairs behaves the same (`021510Z`), so the repairs did not cause it. It was not seen when the line states run in their own launch
(`013511Z`), or after a fight that ends by itself (`010137Z` and the layout runs). The two scenes now have separate launches. Two earlier
explanations, a paused game and an occupied place, were tested and are wrong.

An earlier pass of the item cards (5) is withdrawn: it had read text outside the card. `183435Z` replaces it. Six earlier ring
sessions failed on mistakes in the test.

`134457Z` failed in 7. The test's wall appeared after the enemy had come within reach, and the pistol shot at an enemy that had only
disappeared from view. At the time the test was changed to raise the wall first. The shot itself was a real gap, and `ba85644d2` closes it.

The laptop ran the lines session once, on `3439df831`: run `51955673258`, `test-failed`, 0 of 3 launches. In the line states the
test's opponent stayed, so the fight never ended; no line was drawn in any state. The other two launches timed out after 600 s, for
a reason not found. The corrected session then passed on DATA. No result here rests on the laptop.

Every run, failed ones included, has a record in `evidence/v217-firearm-followup/runs/`: package and mod hashes, verdict and
failure text of each step, and what was restored. The decisive runs also hold their measurements. Local paths and account data
are removed. Each session put back the game copy, the settings and the owner's files, and checked them.

## 1. Point-Blank Master for firearms

- **Baseline:** reproduced. The feat has no firearm choice. It had none in the version before v0.0.217 either; v0.0.217 only
  stopped the crossbow choice from covering firearms.
- **Change:** the game's own feat offers the pistol, musket and blunderbuss. The matching Weapon Specialization is needed. Only
  the shot stops provoking.
- **In the game:** a Fighter took Focus, Specialization and mastery in the level-up screen's own controller, was saved, and still
  had the pistol choice after a fresh start. Focus alone, or Specialization with another firearm, is refused. A cancelled
  level-up leaves nothing behind.
- **In the game:** a mastered pistol, musket, blunderbuss (also its scatter shot) and off-hand pistol provoked nothing; the wrong
  mastery provoked once. A full attack of two shots with a free reload between them provoked three times without the feat and once with it: the reload
  still provokes. Crossbows behave as before.
- **Found on the way:** the feat also asks for Weapon Specialization with "a ranged weapon", which the game never grants to a
  firearm. A fighter without a bow or crossbow Specialization could still not open it. Fixed in `66981740b`.
- **Remaining:** routes that skip prerequisites, such as an archer's bonus feats from other mods, were not run.
- **Name on the character sheet, not changed:** the game writes a firearm's feat as "Weapon Focus (Weapon Focus (Pistol))". This is older than
  this work. By the game's code Point-Blank Master gets the same form. Shortening it would touch released names.

## 2. Ranged Study

- **Baseline:** reproduced. Refused with Weapon Focus in any firearm, accepted with a bow or crossbow.
- **Change:** Weapon Focus with a firearm is one more accepted alternative. The feat is otherwise unchanged.
- **In the game:** accepted with each firearm, refused with a longsword or no focus. Musket and longbow, near and far, with and
  without a studied target: the same bonus to hit and damage, one 2d6 strike, and the target's mark used up once. The shot
  after it has neither.
- Beyond 30 feet Call of the Wild gives a bow the same bonuses. Firearms follow that rule; it was not changed.

## 3. Extra Discovery

- **Baseline:** reproduced. Ordinary Discovery offers all twelve Gun Chemist discoveries, Extra Discovery none.
- **Change:** Extra Discovery offers the same twelve at the same levels, once each. It leaves out the bomb discoveries that
  Alchemical Ordnance replaces. An ordinary Alchemist's list is unchanged.
- **In the game:** both lists were asked in the same level-up at levels 2 to 12 and always agreed. One taken in the first is refused in the
  second. No other alchemist archetype is offered them. Force ordnance taken this way worked once per use after a save and a
  load.
- **Only with Tweak or Treat switched on.** If that mod is missing or switched off, or its feat has another identity, both lists stay as they are.
  The three states were run on copies of the lists in the running game, and the offer itself with the mod switched on.
- **Toxicant / Gun Chemist (v0.0.219):** the combined row exists once and holds both members. At levels 2 to 12 its two lists agree in the same way, a
  discovery is not offered twice, and the native bombs are left out. Force was taken through Extra Discovery in a general feat slot at level 9. After
  a save and a fresh start it was delivered once. Toxicant alone, an ordinary Alchemist and every other archetype are offered none.
- **Remaining:** none known.

## 4. Ordnance damage in the combat log

- **Baseline:** reproduced: `7d4 = 29` for 19 on the dice and +10 (`164736Z`). The first run showed `7d4 = 27` (`073143Z`, its second launch;
  the record here holds only its verdict). The damage was right and the formula left out the bonus.
- **Change:** the log shows the whole formula, for example `7d4+10 = 29 Force`. Damage is unchanged.
- **In the game,** with dice fixed in advance: 19 on the dice and +10 gave one line of 29, and the Explosion Ring its own 12. Also
  a zero and a negative bonus, resistance, immunity, a critical hit, holy damage against a neutral target, splash, a lent
  pistol, Dead Shot and a pistol that explodes. Every line matched the hit points lost, in English and Chinese.
- The game itself writes a negative bonus as `7d6–-2`. That is its own style for every ability.

## 5. Weapon Focus Plus labels

- **Baseline:** reproduced. All three firearms were labelled "Crossbows".
- **Change:** firearms show no group. Katana, wakizashi, nodachi and elven branched spear show theirs.
- **In the game,** in English and Chinese: the texts of items, item cards, the feat list and the character sheet in all nine combinations of the two label
  settings, read from the values that the game fills in.
- **In the game, on the cards as drawn:** pistol, musket, blunderbuss, light crossbow and wakizashi, with the group on the hands line, on the type line,
  and on the type line with a group renamed by the player. Each text is recorded with its place. The firearms show no group anywhere; the
  crossbow and the wakizashi show theirs once, in the expected place. A renamed group was not checked in the feat list.
- **In the game, Weapon Focus Plus loaded but switched off:** the test switched the mod off and ran our setup again, as at the start of the game. None of our weapons
  is then in its groups, and firearms keep their own text. Switched on and set up again, everything is back.
- Pistol, musket and blunderbuss keep their exact bonuses, and crossbows keep
  their shared group. Without the mod nothing changes.
- Firearms sharing no group is intended. [A separate proposal](FIREARMS-TRAINING-GROUP-PROPOSAL.md) covers a training group.

## 6. Stored pistol beside the inventory character

- **Baseline:** reproduced with the reported layout, a pistol in set I and two blades in set II, with and without a third set. With
  the blades selected, the inventory character still shows the stored pistol. In the world the same stored pistol is not drawn.
- **Change:** a pistol in a set that is not selected is hidden on the inventory character.
- **In the game,** on both builds with the same steps, watched from the first frame in which the opening inventory has its character: I to II and
  back, a third set changed to a sword, a pistol and a greatsword, quick returns and reopening; on the new build also after a save and a fresh load. Stored pistols stay
  hidden and the selected one shows. Two pistols, muskets, blunderbusses and blades are as before.
- **In the game, in the world:** with weapons drawn, a selected pistol, a pair of pistols and the blades are in the hands and visible.
  The game hides a stored weapon only after its animation, so a pistol can still be seen for a moment when sets are switched quickly.
- A stored musket and a stored blunderbuss share one place on the back, so the game shows only one of them. That is its own rule.
- **Evidence:** `evidence/v217-firearm-followup/stored-pistol-reported-layout.png` shows the reported layout: the inventory character with the blades
  selected before and after, then the drawn pistol in the world before and after. `inventory-stored-pistol.png` is an older pair with another layout.

## 7. Snap Shot with firearms (Call of the Wild)

- **Baseline:** reproduced. Weapon Focus with a firearm never helped. Weapon Focus with a crossbow wrongly made a pistol react.
- **Change:** the matching Weapon Focus counts. The main-hand firearm threatens when it could really fire: loaded, or empty
  with automatic reloading on, cartridges at hand and a reload that is free. A free holster and Lightning Reload count. One
  reaction fires one shot, bound to the firearm, enemy and cartridges it started with. If the reload provokes, those attacks come first. A firearm
  that cannot fire when the enemy provokes does not react and does not use up the opportunity. A reaction that has started and is
  then interrupted does use it up, without a shot.
- **In the game, real time:** each firearm with matching and other focus; empty with automatic reloading off, with a reload that
  costs an action, without cartridges, with a free reload, with a free holster and with Lightning Reload (once a round); a full other hand; Broken, wrecked, a misfire and a
  miss; Combat Reflexes; a sword in the other hand; the reach of Improved and the damage of Greater Snap Shot; an enemy that shoots
  or walks away.
- **In the game, interrupted:** the firearm swapped for an identical one, the other hand filled, the cartridge choice or automatic
  reloading changed, the shooter stunned, the feat lost, the enemy gone or dead: before the reaction starts, while the
  reload's own attacks are pending, and right after the reload. No shot, no second reload. When the interruption came after
  the reaction had started, its opportunity was spent.
- **In the game, other cartridges chosen:** paper changed for flares, both in stock and each a free reload by itself, with an enemy that answers every step.
  An empty gun is now only handled while the first choice stands; a round already loaded is still fired. Nothing was paid: no cartridge,
  flare, infusion or Lightning Reload, no action, no shot and no command left over.

  | Changed | Enemy attacks before | Enemy attacks now |
  | --- | --- | --- |
  | after the reaction is ordered, one pistol | 1 | 0 |
  | the same, two pistols and a free holster | 2 | 0 |
  | two pistols, while the holster is being answered | 2 | 1 |
  | after it is ordered, loose powder with Lightning Reload | 1 | 0 |
  | not changed, two pistols: one reload, one shot | 2 | 2 |

- **In the game, Gun Chemist:** the reaction's reload pays for an infusion as every automatic reload does, and an infused shot is
  still one a round.
- **In the game, an enemy that only drops out of sight:** the game treats this as leaving. A firearm holds its shot, because the enemy has not moved, and keeps its
  opportunity. The same bow with Call of the Wild's feat does shoot. An enemy that really walks out of reach is shot by both. This
  difference is ours and on purpose.
- **In the game, without the right to fire:** if the Gunslinger's grit feature is lost, the firearm does not react, although Snap Shot and Weapon Focus remain. An empty
  grit pool is no obstacle.
- **In the game, two opponents with the feat:** one provocation gives each at most one shot, and both fall quiet.
  `evidence/v217-firearm-followup/check_opposed_shots.py` applies the same rule to the record and to copies with an extra, missing or
  unpaid shot; it rejects every copy (`check-opposed-shots.txt`).
- **In the game, turn-based:** a loaded pistol, an empty one with a free reload, an empty one that must not react, and a sword as
  the control. Each reacted, or did not, as in real time.
- **Limits:**
  - Only the main hand reacts.
  - Only the party can reload during a reaction, because its cartridges are the party's. An enemy reacts with a loaded firearm only.
  - A character stunned after the reaction was ordered, but before it starts, takes the shot once it can act again. The
    game does the same with a bow.
  - The fixture has no wall between two near points. The test put one into the game's own line-of-sight answer.

## 8. Dashed line that stays

- **Baseline:** reproduced and followed from start to end. Pointing an empty pistol with automatic reloading at an enemy drew an upright line from the shooter to
  itself. The enemy died while the reload was ordered, and the fight ended by itself. The line stayed after the character had no order left, while it stood, and
  while it walked 3 m.
- **Change:** no line is drawn to the shooter itself while the click would reload. Only that character's own line is concerned.
- **In the game:** the line is gone in that sequence. The ordinary line to the enemy still appears for a loaded pistol, armed Deadeye and a
  crossbow, and ends with the shot or the fight. No line stays after a reload by hand, or after an order that is stopped at once.
- When one character reloads, the game also clears a second character's line. It does the same when the first character attacks, so
  this is the game's own behaviour and not part of the repair.
- The reporter saw it "occasionally", with an unknown trigger. This is the one cause found; another cannot be ruled out.

## 9. Ring of Circumstances with Alchemical Ordnance

- **Cause:** the ring's Spell DC option switches on the buff `f7de309109e6ef24bbab17dce8fd547d`. Its one component is
  `IncreaseSpellSchoolDC` with no school and +1, so it raises the DC of every ability. A thrown bomb is an ability and gains it.
  An infused round read only the bonuses that name bombs.
- **Change:** the creator's switched-on option counts once when the round is infused, by the item's own amount. A missing,
  differently built or suppressed buff adds nothing, and one that also names bombs is not counted twice. Nothing is added when the round is fired.
- **In the game,** a level 8 creator with Intelligence 18. The DC is the one the target actually rolled against:

  | Creator's gear when the round is infused | Thrown bomb | Round before | Round after |
  | --- | --- | --- | --- |
  | no ring, ring with the option off, or its armor option | 18 | 18 | 18 |
  | Spell DC option | 19 | 18 | 19 |
  | Spell DC option, its buff suppressed | 18 | 18 | 18 |
  | the other bomb gear | 22 | 22 | 22 |
  | the other bomb gear and Spell DC | 23 | 22 | 23 |
  | Intelligence option (Intelligence 20) | 19 | 19 | 19 |
  | Intelligence and Spell DC | 20 | 19 | 20 |

- **In the game:** splash saves rise from 18 to 19. A round keeps the DC it was infused with: on then off fires at 19, off then on at
  18. Lent to someone whose own ring is on, it still has its creator's DC, 19 or 18.
- **In the game:** infused at 29 with the ring and the bomb gear on, by a creator with Intelligence 30. After a save and a fresh start, force,
  exploding and lent rounds were still 29.
- **With v0.0.219** (`214607Z`, and `042458Z` with all three mods): every row of the table, the splash and the later switches gave the same numbers for a Toxicant who is also a Gun Chemist. The repair does
  not touch the Toxicant's toxin. The toxin's own DC was not measured.
- **Using the ring:** an option can only be switched on while the ring has its daily use, and a ring that was just added has none until
  the next rest. That is the ring's own rule.
- **Toxicant / Gun Chemist, saved and loaded:** at level 12 with Intelligence 18 the target rolled against 20 with the option off and 21 with it on. The toxin
  pool stayed at 5. Using the toxin then took one of its own uses and none of the ordnance.
- **Remaining:** the saves that deliver poison or other riders were not each measured. They read the same stored DC.
- **Not included:** two other effects of the game are built the same way: the buffs `TrueMagusDCEffectBuff` (+2) and `RodOfFiredVengenceBuff`
  (+3). By the game's code they raise bombs too. Ordnance does not read them.

## Checked and left alone

- **Bombardier's Utility Belt:** gives an Alchemist four more bombs a day (8 to 12) and a Gun Chemist no more uses of Alchemical
  Ordnance (8 stays 8). It was left out on purpose in v0.0.217. Whether it should count is Howie's decision.
- **Bomb gear:** Ability Focus and Bombthrower's Gloves +2 DC each, Acerbic Ring one die, Explosion Ring 12 force once.
- **Deadeye:** arming costs one grit and no action. The longer shot spends the standard action and leaves the move action.
- **Ranged Spellstrike with an empty gun:** Snowball, Scorching Ray and Reach Shocking Grasp, in real time, and Snowball
  turn-based.
- **Grips and weapon groups:** katana and wakizashi, all Heirlooms, Crossbow Training and shared Weapon Focus as in v0.0.217.
- **Other mods switched off:** a mod that is loaded but switched off, missing, or built differently is left alone, and a change
  that fails halfway is taken back.

## Decisions for Howie

1. Should the bomb belt add uses of Alchemical Ordnance? Today it does not.
2. Should firearms get a Fighter training group? See the proposal. Today they have none.
3. Should the doubled feat names be shortened?
4. Should ordnance also gain the two other effects that raise the DC of every ability (section 9)?

## Reply to the reporter (draft, not sent)

> Thanks for the careful notes. We could reproduce each of the nine issues, and we have a repair for each. They are in version 0.0.220. For the
> dashed line, see the question below.
>
> **Feats:** Point-Blank Master can be taken with Weapon Specialization in a pistol, musket or blunderbuss. The shot stops provoking; reloading
> still does. Weapon Focus with a firearm now counts for Ranged Study and Snap Shot. On your question about loaded and unloaded
> guns: a loaded gun threatens. An empty one threatens only if automatic reloading is on and that reload is free for you. If the
> reload provokes, the enemy goes first. If you switch cartridges before the gun is loaded, the shot is called off.
>
> **Gun Chemist:** The Extra Discovery feat from Tweak or Treat lists the ordnance discoveries at their usual levels, and the combat log shows the whole
> formula, such as 7d4+10 = 29.
>
> **Display:** firearms no longer say "Crossbows" with Weapon Focus Plus, and the eastern weapons show their group. A pistol in a weapon set that is not selected no longer floats beside
> the character in the inventory. For the dashed line we reproduced one cause: aiming an empty gun at an enemy with automatic reloading
> on. We don't know whether that is what you ran into. If you still see the line after the update, please tell us what you were targeting and whether the gun was empty.
>
> **Ring of Circumstances:** its Spell DC option now raises the save DC of infused rounds by 1, as it does for bombs. The option has
> to be on when you infuse the round; switching it later changes the next round, not the loaded one.
>
> **The bomb belt:** it's intentional for now. The belt adds bombs, and Alchemical Ordnance has its own daily uses. We're
> considering whether it should count.
>
> **Firearm groups:** these are two separate things. Weapon Focus Plus shares a feat across a weapon group; firearms stay out of
> that on purpose, so Weapon Focus (Pistol) covers pistols only. A Fighter training group for firearms is a different question,
> and it's still open.
