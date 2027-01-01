# Known issues: rulings for the owner

Ten questions from the known-issues epic that only the owner can settle. Nothing here changes how the mod behaves. Each row says what the
mod does today (v0.0.223, `2b7528ee5`), what else it could do, who would notice, and what we recommend.

"Measured before" means an earlier recorded native run. The last section has what was measured on v0.0.223 for this document.

## The table

| ID | Question | Today | Alternatives | Who notices | Recommendation |
| --- | --- | --- | --- | --- | --- |
| S03-C (D6) | Does Pistol-Whip use the pistol's enhancement bonus on the attack roll? | No. A +1 pistol adds 0 to the attack roll. | Add the bonus once to attack and once to damage, as the tabletop rule does. | Gunslingers with a +1 or better firearm. They would hit more often with the deed. | Add it, once each. No effect on Trip, grit or ammunition. |
| S05-A | Should doubled feat names be shortened? | On the character sheet, each of the seven weapon feats with a firearm names a feat twice, such as "Point-Blank Master (Weapon Focus (Pistol))". The selection list is right. | Show "Point-Blank Master (Pistol)". | Anyone who opens the feat on the character sheet. | Shorten that one display path. The feat, its bonus and saved data stay as they are. |
| S05-C (DEF-01, T109) | What should the number on a deed's button count? | It divides grit into single points. Steady Aim shows it although it only needs 1 grit and spends none. Quick Clear, Utility Shot, Startling Shot and Lightning Reload also only need grit, and show no number. | (a) Leave it. (b) Show the number only on deeds that spend grit, and state the requirement in words on the others. (c) A separate "needs 1 grit" sign. | Every Gunslinger, on the action bar. | (b). |
| S08-B (NEW-05) | May Deadeye be armed again while it is armed? | Yes. It costs 1 grit and starts a new six seconds. | (a) Leave it. (b) Unavailable until the shot or the end of the six seconds. (c) Available and free. | Players who double-click lose a grit point today. Players who refresh on purpose would lose that option. | (b). A refused press must leave the first one, its end time and the grit untouched. |
| S08-C (NEW-07) | Is firearm range measured from edge to edge or from center to center? | Both: edges decide whether you can shoot, centers decide whether the shot targets touch AC. | (a) Leave it. (b) Edges for touch AC and both deeds too. (c) Centers for everything. | Shots near the end of the first increment, above all at large creatures. | (b), knowing that large targets become easier to reach with touch AC. The armed reach of 40/80/20 ft (v0.0.217) stays. |
| S08-D (NEW-08) | Should Steady Aim and Deadeye both be used up by one shot? | Yes, even if Deadeye adds nothing to that shot. That is so at 42 ft with a musket; at 63 ft between centers each adds something. | (a) Leave it. (b) Keep Deadeye armed when it was not needed. (c) Refund it. | Players who use both at once. | (a), and say in the deed text that the two overlap. |
| S08-E | Which Broken firearms take −2 on attack and damage? | Early pistols only. The musket and the other families only misfire more often. | Name further families. | Users of those firearms after a misfire. | No change until the owner names the families. |
| S09-A | What happens to our Magic Circle scrolls when another mod's Magic Circle takes over? | Our spell is withdrawn. The scrolls stay in the bag, cannot be used, and only show the game's general message. | (a) Leave it. (b) Say on the scroll why it cannot be used. (c) Treat more encounter spells of other mods as harmless. | Players with such a mod who own one of our scrolls. | (b). For (c), only by name and identity, one proven case at a time, as with the two Waking Rune spells. |
| S09-B (NEW-10) | Does Powerful Change improve a spell from a replacement spellbook? | No. Bull's Strength from the class's own book is improved; Reduce Person from the replacement book is not, and takes nothing from the reservoir for it. | Admit spells from the replacement book. | Unlettered Arcanist with Brown-Fur Transmuter, alone or with Spell Specialist. | No preference on the rule. If admitted: once, for the chosen book only. |
| S09-D | Do two more effects that raise bomb DCs also raise Alchemical Ordnance? | No. `TrueMagusDCEffectBuff` (+2) and `RodOfFiredVengenceBuff` (+3) raise bombs but not ordnance. The Ring of Circumstances (+1) already counts. | Admit one, both or neither. | Gun Chemists with one of these effects. | Decide each on its own. If admitted, count it once, when the ordnance is made. |

## Pictures to approve (S12-A)

Only the owner can approve these. All pictures are unscaled game captures. The art in v0.0.223 is the art on the right-hand side of each
picture; no file of these icons or models has changed since. v0.0.223 loads some models in a new way; nobody has looked at these four again since then. Older pictures: `matched-native-walk.png` and `matched-native-strike.png` show the
Bearded Devil before the last change to its carry (`154aeda89`). Nothing needs to be redrawn unless the owner asks for it.

| What to judge | Picture | Question |
| --- | --- | --- |
| Six buff icons: Deadeye Armed, Falling Petal, and Bleeding Wound for hit points, Strength, Dexterity and Constitution | [`portrait-slots.png`](evidence/tabletop-followup-s4/new04-native-panels/portrait-slots.png) (left: blank squares before v0.0.201) | Can you tell them apart at 1:1 size? |
| Lillend's wings | [`movement.png`](evidence/tabletop-followup-s4/lillend/movement.png), [`casting.png`](evidence/tabletop-followup-s4/lillend/casting.png) | Is the outline of the wings acceptable? |
| Bearded Devil's glaive | [`stock-bound-walk.png`](evidence/tabletop-followup-s4/bearded-devil/stock-bound-walk.png), [`same-frame-strike.png`](evidence/tabletop-followup-s4/bearded-devil/same-frame-strike.png) | Does the raised carry look right while it walks? |
| Kyton's face | [`fixed-daylight.png`](evidence/tabletop-followup-s4/kyton/fixed-daylight.png), [`owned-daylight.png`](evidence/tabletop-followup-s4/kyton/owned-daylight.png) | Can you read the face at normal zoom? |

S12-B has no new complaint or picture, so there is nothing to do yet. Open from earlier records: whether the Boughkeeper icon and the three
spear penalty icons are readable in the 19-pixel slot (`reports/boughkeeper-buff-icon/`), and whether the angle of a lone pistol in the off
hand is acceptable (`docs/PISTOLERO-PLAYTEST-REPAIRS.md`).

## What is already settled

These stay as they are in every alternative above:

- The single shot in place with an armed Deadeye, and its −2 beyond normal reach (owner decision of 2026-12-23).
- Deadeye's price of 1 grit for each activation.
- The Bombardier's Utility Belt and Extra Bombs give no more uses of ordnance.
- The two Waking Rune encounter spells do not withdraw our Magic Circle.

## Where the facts come from

| ID | Source | What it does not show |
| --- | --- | --- |
| S03-C | `FAVORED-CLASS-BLOCKERS.md`, D6 (measured before: `enhancedPistolAttackDelta = 0`) | Bonuses above +1 and the off hand, both measured now; the musket |
| S05-A | `docs/V217-FIREARM-FOLLOWUP-HANDOFF.md`, "Weapon Focus" and decision 3 | That Point-Blank Master and the other feats double as well: measured now |
| S05-C, S08-B, S08-C, S08-D | `docs/TABLETOP-S2-FIREARM-DECISIONS.md` (measured before) | S08-D: the other order and a longer shot, both measured now |
| S08-E | `docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md`, "Broken early pistols" | The other families side by side: measured now |
| S09-A | `docs/MAGIC-CIRCLE-SCROLL-ACTIVATION-REPAIR.md`, `docs/RELEASE-NOTES-0.0.207.md` | Another mod whose spell genuinely competes; none is known here |
| S09-B | `docs/TABLETOP-S3-BROWN-FUR-COMBINATIONS.md` (measured before) | Other spells of the replacement book, and the level-20 ability |
| S09-D | `docs/V217-FIREARM-FOLLOWUP-HANDOFF.md`, section 9 and decision 4 | A native throw with either effect; the two rows come from reading the game's code |

## New measurements on v0.0.223

Session `known-issues-evidence`, launch `firearms`: pass, 315 s on DATA (run `20270101T023811Z`), with the released package and only this mod
active. The actors, distances and forced dice are the test's own; the deeds, attacks and the character sheet are the game's.

| ID | Measured |
| --- | --- |
| S03-C | Pistol-Whip with a +0, +1 and +3 pistol, and with +0 and +1 in the off hand: always attack bonus 3 and damage 1d6+0, although the pistol reports its enhancement of 1 or 3. Each use costs 1 grit and no ammunition. After a hit it tries a Trip with a bonus of 3; after a miss it does not. |
| S05-A | The sheet doubles the name for all seven: Improved Critical, Point-Blank Master, Weapon Focus, Greater Weapon Focus, Weapon Specialization, Greater Weapon Specialization and Weapon Mastery. The selection list says "Pistol". (Weapon Mastery was not on offer there, so its list was not seen.) |
| S05-C | At 0, 1 and 5 grit, Steady Aim's button shows 0, 1 and 5. At 0 it is unavailable. Using it takes no grit. The True Grit choice changes none of this. Quick Clear, Utility Shot and Startling Shot show no number, are unavailable at 0 and take no grit. Deadeye shows the number and takes 1. Lightning Reload also shows no number, but was not usable here because the musket was loaded. |
| S08-D | Musket, 42 ft between centers: Steady Aim alone puts the target within the first increment for touch AC; Deadeye adds nothing. 63.28 ft: Steady Aim lengthens the increment and Deadeye still adds touch AC. In both cases and in either order, one shot uses up both, for 1 grit in all. |
| S08-E | Broken pistol: attack 9 to 7, damage 1d8 to 1d8−2. Broken musket and blunderbuss: no change. The mod has no revolver or rifle to buy. |

Not measured: S08-B, S08-C, S09-A, S09-B and S09-D. Their rows rest on the sources above.
