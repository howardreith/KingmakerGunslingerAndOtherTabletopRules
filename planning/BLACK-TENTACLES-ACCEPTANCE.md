# Black Tentacles · acceptance record

Outcomes are defined in Section 10 of the [mission](BLACK-TENTACLES-MISSION.md). A row is **passed** only when every branch it needs has
been observed; "D1 only" names a branch that rests on the domain tests alone. The
evidence column says where each claim comes from, and the last column what it does not cover.

## Candidate and evidence index

| Field | Value |
|---|---|
| PR, branch, base, checkpoint | #301, `codex/black-tentacles`, 54e396dac, `final` |
| Tested product commit | `ab2a0f6db` |
| Harness commits | `ab2a0f6db` (DLL `585f8384cbe5c04e8cd003a1b914faf8ea87f38aaf7a512b5ff55ecb265fe90b`) for E01, E04 and E07 to E10; `115395e79` (DLL `f8589c1387b0b5ccffcc81f2a9d9e39323c11991a69f1ccdaea7eb5c6fc8bf82`), whose only change lets the cleanup check of E02 wait for the tentacles to sink, for E02, E05, E06 and E11 |
| Package and DLL SHA-256 | `9b65f7bb8a012c2ab54d12380db5259f72e849fd2e1fb1419029a7cd785a9b88` / `2d2ff81fb3a94f97e7b7c2a30f9000c9c44d0c5a8711b8096be7ea743f013d18` |
| Package purpose | `bt-final-4` (development candidate, never a release) |
| Later commits | Records under `planning/`, `docs/BLACK-TENTACLES.md` and `docs/evidence/`, and the second harness commit |
| Game and mods | Kingmaker 2.1.7b, UMM 0.31.1, this mod and the test harness only, except E10 and E11 |

| Key | Producer and environment | Command or scene, duration and result | Proof, restoration and limits |
|---|---|---|---|
| D1 | `ab2a0f6db`, domain tests | `Invoke-KmgGate.ps1 -Filter black-tentacles`: 16 of 16 passed | Real encounter and rules code with scripted dice and time. Proves no engine behavior |
| E01 | `ab2a0f6db`, disposable game copy; harness `ab2a0f6db` | Session `black-tentacles-first-proof`, `20261218T150738Z-umm-0.31.1-black-tentacles-first-proof`, 166 s: PASS | [Trace](../docs/evidence/black-tentacles/first-proof.json), [fight](../docs/evidence/black-tentacles/first-proof.webm), [field's end](../docs/evidence/black-tentacles/first-proof-field-end.webm). Every check lists its die and the creature's CMD. Seeded dice and high hit points; see `fixture` in the trace |
| E02 | Same candidate; harness `115395e79` | Session `black-tentacles-interrupted`, `20261218T152011Z-umm-0.31.1-black-tentacles-interrupted`, 4 launches, 366 s: PASS | [Record](../docs/evidence/black-tentacles/interruption.json). A timeout while recording, a fault in a pending condition and a fault after three hooks. Each drill records what it held when it ended, then a second step finds nothing left and the main character's capacity and injury as found. In the last launch a timeout before recording starts is found to have missed that stage. In every launch, a changed health value or any other leftover put into the clean observation fails the same verdict |
| E04 | Same candidate; harness `ab2a0f6db` | Session `black-tentacles-mode-end`, `20261218T151042Z-umm-0.31.1-black-tentacles-mode-end`, 125 s: PASS | [Record](../docs/evidence/black-tentacles/mode-end.json). Turn-based mode was switched off 10 ms before the deadline while the seventh round waited for the caster's turn. It opened at that moment; the next step of the clock ended 20 ms after the deadline with no attack. The caster's cooldown was set to place that turn. One transition; the others are in E05 and E08 |
| E05 | `ab2a0f6db`, disposable game copy; harness `115395e79` | Session `black-tentacles-combat`, `20261218T153811Z-umm-0.31.1-black-tentacles-combat`, 6 launches, 808 s: PASS | [Record](../docs/evidence/black-tentacles/combat.json). One scene per launch: hands and concentration, automatic escapes, dismissal, defenses, timing, access. See `fixture` in the record |
| E06 | `ab2a0f6db`, disposable game copy; harness `115395e79` | Session `black-tentacles-persistence`, `20261218T152636Z-umm-0.31.1-black-tentacles-persistence`, 7 launches, 676 s: PASS | [Record](../docs/evidence/black-tentacles/persistence.json). One save, four fresh loads, two journeys, the setting off and on |
| E07 | Same candidate; harness `ab2a0f6db` | Session `black-tentacles-fields`, `20261218T144459Z-umm-0.31.1-black-tentacles-fields`, 4 launches, 465 s: PASS | [Record](../docs/evidence/black-tentacles/fields.json). Two fields at levels 7 and 9 on one spot, six metamagics against the plain spell, the dismissal highlight ([film](../docs/evidence/black-tentacles/dismiss-highlight.webm)), and the icons in the player's action bar ([film](../docs/evidence/black-tentacles/action-bar.webm)) |
| E08 | Same candidate; harness `ab2a0f6db` | Session `black-tentacles-play`, `20261218T145912Z-umm-0.31.1-black-tentacles-play`, 4 launches, 488 s: PASS | [Record](../docs/evidence/black-tentacles/play.json). Learning, scrolls and the supplier; an outdoor slope with small, large and huge bodies ([film](../docs/evidence/black-tentacles/outdoor-slope.webm)); cost and repetition; single rules left over from the other scenes |
| E09 | Same candidate; harness `ab2a0f6db` | Session `black-tentacles-choices`, `20261218T145302Z-umm-0.31.1-black-tentacles-choices`, 3 launches, 353 s: PASS | [Record](../docs/evidence/black-tentacles/choices.json). Walking speed, invisibility, an outsider's escape, choices in turns, two caster levels; indoor steps ([film](../docs/evidence/black-tentacles/indoor-steps.webm)); another mod's version of the spell, and a publication that breaks halfway |
| E10 | Same candidate; harness `ab2a0f6db` | Session `black-tentacles-cotw`, `20261218T143640Z-umm-0.31.1-black-tentacles-cotw`, 4 launches, 483 s: PASS | [Record](../docs/evidence/black-tentacles/cotw.json). With Call of the Wild: five more lists, learning, scrolls and the supplier; that mod's own Dismiss Spell instead of a command of this spell; the icons |
| E11 | Same candidate; harness `115395e79` | Session `black-tentacles-owner-stack`, `20261218T162456Z-umm-0.31.1-black-tentacles-owner-stack`, 4 launches, 397 s: PASS | [Record](../docs/evidence/black-tentacles/owner-stack.json). With BagOfTricks, BetterVendors, CallOfTheWild, CheatMenu, CraftMagicItems, EddicKingmakerRespec, KingmakerBugfixes, ProperFlanking2, RacesUnleashed, SkipIntro, TweakOrTreat, ZFavoredClass: hands and concentration, automatic escapes, lists, learning and scrolls |
| E03 | Every session so far | 80 sessions, 58 passed and 22 failed | [Restoration](../docs/evidence/black-tentacles/restoration.json): registry read back equal to its backup, owner saves and installation unchanged, transaction succeeded and lease completed, for each one. Digests bind each row to the runner's records |

The failed sessions, kept as records:

- 033831Z: registration failed, because a component-naming helper accepts only Elemental blueprints. Fixed.
- 034654Z, 035531Z: the fixture's wizard had no prepared slot.
- 035730Z: every step completed, but the probe miscounted tightened rounds and a tutorial window covered the footage.
- 045248Z: the new residue step found leftovers. The fixture's actors were disposed without leaving the engine's lists, so the next
  fight in that launch stalled. The probe now removes them the engine's way. The step also counted brains instead of comparing them.
- 045933Z: the shared fixture could not create a second hostile in one launch. Each drill now has its own launch.
- 071522Z: the probe asked for an ambiguous engine method.
- 071937Z: **spell:** an order to use a greatsword became a punch with the empty off hand. Also a wandering fixture wizard and a miscounted turn.
- 073320Z, 075134Z: **spell:** swarms and incorporeal creatures were grappled, because their traits were looked up in the wrong collection.
  Also two fixture faults, the pause measurement and a victim that was already dead.
- 084902Z: the probe counted the prologue's protected characters as wrong damage and aimed the highlight badly.
- 090302Z, 091130Z: the probe expected a scroll to be read from the inventory. No aimed scroll can be; see the decision record.
- 091752Z: **spell:** three fields cost more than five milliseconds a frame. Drawing is now about four times cheaper. Also a probe fault.
- 094633Z: **spell:** a party member taken out of play kept its hold. Also a wrong expected difficulty in the probe.
- 110307Z: the field's own later dice were left to chance and a 1 let the wizard go, so there was rightly no check to count.
- 111838Z: the victim of the fatal squeeze was not dead below zero. The game gives these bandits a random race, and this run did not
  record it. With half-orc ferocity given on purpose, E05 shows the same picture: awake below zero, still held, let go at death.
- 121009Z: a squeeze fell into a cast and the engine's own check for damage, left to chance, lost the spell first. The grapple check is
  rightly not asked for then. Staged scenes now fix every die they do not study; E01 and E06 keep free dice.
- 122708Z: the imitated spell meant to have only a name was copied from a variant of a listed spell and kept that link. The spell rightly
  stood aside. The imitation now starts without a parent.
- 140555Z: no field was marked for dismissal. The game writes its pointer from the real mouse in every frame, and the real
  mouse stood elsewhere. Earlier passes of this scene had only followed that mouse and could not tell which field was marked. The scene now
  holds the aim and names the marked field.
- 151303Z (final candidate): the check after an interrupted script found a view still open. It had waited 60 frames, which were 0.7 seconds
  this time and about two seconds in all 26 runs before, while the tentacles of an ended field sink for a second and a half. The check now
  waits for them, with a limit.
- 162001Z (final candidate): two of the four launches with the owner's mods quit after eight seconds, because the game could not load its own
  Steam library, before this spell was set up. The file was intact, and the launches before and after loaded it. The cause is unknown. The
  session was repeated whole.

After the first final review, on corrected candidates (PR 301 trial review and later):

- 175608Z (`f134495fc`): **spell:** the tooltip on the action bar did not show the number to beat, because the game builds it from another text
  than the description window. Fixed at `69b97972e`. Also test faults: an empty weapon's click counted as a shot, a field used in the frame of
  its cast, and a wrong expectation about a caster who is removed.
- 184701Z (`69b97972e`): the fixture wizard walked through its own first field before casting the second.
- 190538Z (`69b97972e`): **spell:** from a character's second hold on, Break Free and its switch were missing from the action bar, because the game
  places an ability there only once and remembers it in the save. The spell's own dismissal had the same fault. Fixed at `b949980da`.
- 191541Z (`69b97972e`): test faults. The stand-in monster threatened with nothing, so the engine ended its grapple at once; the Dimension Door
  used takes the party along; an action was marked as spent without being spent; a fighter's spell failed its concentration check even on a
  natural 20. An order dropped by the engine at the change to turns had also passed without showing a paid attempt.
- 192222Z (`69b97972e`): test faults. With a fighter's sheet open the game lets a companion read the scroll, for every aimed scroll. And the
  engine's list had put the new field ahead of the Grease, so the order meant for the Grease was aimed at the tentacles, as the mark showed.
- 193350Z (`69b97972e`): three saves did not load. The test's seller was saved with a blueprint that only that process knew.
- 202215Z (`69b97972e`): the same stand-in monster fault in the save's fixture.
- 205051Z (`2432b92f5`): test faults. The engine drops an order that waits while the game changes to turns, so there was nothing to pay; a weaker
  field had no rounds left to take over with; and an enemy stood out of its own reach. The scene now gives a new order, waits and stands closer.
- 211432Z (`2432b92f5`): test fault. The summoned crocodile stood out of reach of its own bite, so there was no second grapple to save.
- 215219Z (`e015d26b6`): test faults. The reader of the written save expected another form of the game's list and skipped the file that holds the
  area's creatures, so it found no field. The same file, read correctly, holds the field and all four holds.
- 230126Z (`e015d26b6`): test fault. The scene still expected the older choice between two fields on one spot and ended the other one, so the
  order was rightly carried out.
- 233329Z (`e015d26b6`): test fault. A scene asked for a method by a name that two methods have since the correction of F2.
- 234314Z (`e015d26b6`): one launch with the owner's mods quit after 19 seconds, while the game was starting and before this mod's scene; the
  log ends at the same place as in 162001Z. The cause is unknown. Also a test fault: the charge of a bandit on the fighter was counted as a
  reading of the scroll, which was neither offered nor spent. The session was repeated whole.
- 20261219T000206Z (`e015d26b6`): test fault. Without an enemy near, the game ended the captive's fight during its escape, with the spell switched
  off, so the attempt was free as it should be outside combat, and the scene had expected a paid one. The scene now keeps the fight going.
- 20261219T004516Z (`e015d26b6`): test fault. One of the hall's own people walked into the field that the scene needs empty. Everyone is now sent
  away first.

With the scenes corrected, every scene had passed on `e015d26b6` (`bt-fix-6`). Its films then showed two faults of the **spell**'s own signs: the
nameplate of a creature at the field's centre covered the time on the mark for dismissing, and the held status did not say that no gun can be
reloaded. Both are corrected at `1eb3f6992`, and everything was built and repeated once more.

Sessions up to 142237Z ran on earlier candidates. Two of those had passed every scene: `28909ce72`, and `8980e524c` after it. The second still
showed bright blue tentacles in one moonlit room, so the skin's light was corrected at `5c05a9790`. That candidate's run was stopped between two
sessions when the owner chose the icons and the dismissal rule. Everything was then built and repeated once more.
The three sessions named `skin` (133658Z, 133935Z, 134505Z) looked for the cause of the blue and the right strength, with a throwaway version of
the test harness that swapped materials and light. They are no evidence for the final candidate.

Held bystanders are sometimes released as departed. The recorded positions explain it: the prologue's own script moves each of them at
once to the same point 11.2 m beyond the edge. No held creature walked. The script also removes some bystanders from the area, held or
not, so a hold on one of those ends with no release event in the trace.

## Viewing guide

Films from the tested candidate, at normal speed. Tutorial windows are kept out of the picture.

- `stills.jpg`: the hall, the slope, the steps, the marked field, and the action bar without and with Call of the Wild.
- `first-proof.webm`: the wizard at the right casts. The ranger in the middle is caught and the foe in the pale robe is missed by the same
  roll. The ranger's first Break Free fails and the coil stays. The next round tightens it. The second Break Free succeeds, the coil opens
  and sinks, and the ranger steps away inside the field.
- `first-proof-field-end.webm`: the whole field lets go and sinks.
- `outdoor-slope.webm`: a bright slope. A small, a large and a huge creature are held at once; the cast comes after about two seconds.
- `indoor-steps.webm`: the field across stone steps in the palace. The cast comes after about six seconds.
- `action-bar.webm`: the player's own action bar with the spell, both escapes and, without Call of the Wild, the dismissal; then the scroll.
- `dismiss-highlight.webm`: two fields of one wizard. Pointing with Dismiss Black Tentacles lights up one of them and shows its time.

**For the owner to judge:** the motion and the look, and the two sounds (nobody has listened to them yet).

## Coverage

The first final review (round 6) reopened the rows marked **open**; F1 to F15 are its findings. Their evidence column still describes the candidate it
reviewed. A row is passed again only when the corrected candidate has shown the missing behavior in the game.

| ID | Scenario | Status | Evidence so far | Remaining |
|---|---|---|---|---|
| BT01 | Arithmetic and caster modifiers | passed | D1. E09: +12, +17 and 22 at caster level 7, +14, +19 and 24 at 9, with the wizard at +30 Strength and +20 to maneuvers | - |
| BT02 | Shared roll and independent casts | passed | D1. E01: 7 dice for 7 rounds, shared by 33 checks over creatures with CMD 8 to 40. E07: two casts on one spot each rolled their own die | - |
| BT03 | Catch and maintenance | passed | D1 covers every branch. E01: 8 catches, 7 misses, 18 maintained; no maintenance failed, so that branch is D1 only. Releases seen: Departed 4, Escaped 1, FieldEnded 2. All final sessions: 8 lost holds on a natural 1, 18 catches on a natural 20. E08: being unable to move did not save a held creature from being let go by a 1 | - |
| BT04 | Spawn and entry | passed | D1. E01: initial occupants once each. E08: an empty cast kept its die of 13 for the first entrant | Duplicate callbacks: none are used |
| BT05 | Escape and reentry | passed | D1. E01: no attack after escaping inside; a later pulse caught again. E05: walking out and back in one round was one new attack with the same die | - |
| BT06 | Friendly fire and attribution | **open** (F6, F8) | E01: the ally and bystanders were treated like the foe; damage named the wizard. E05: the wizard was caught by its own field. E08: a summoned wolf was held and hurt like anyone | - |
| BT07 | Defenses | **open** (F5, F14) | D1. E01: current CMD, no save or resistance roll. E05: a natural 20 did nothing to a swarm, an incorporeal creature or Freedom of Movement | No separate observation of provocation by the tentacles; they have no attack that could provoke |
| BT08 | Damage | **open** (F8) | E01: one event per success, none on failure. E05: damage reduction that stopped a physical blow did not touch the tentacles; a fatal squeeze was one event and released the body. All final sessions: 266 damage events of 5 to 10, every value seen. A creature that fights on below zero stayed held until it died | The prologue protects its own characters; their events read 0 and are not counted |
| BT09 | Restrictions | **open** (F1, F14) | E01: no movement, -4 Dexterity, -2 attack, no opportunity attacks, all restored on release. E05: one-handed attacks work, a second weapon is left out, a greatsword is refused at no cost and works again afterwards. E09: invisibility gave +2 to the held creature and nothing to the free one | - |
| BT10 | Concentration | passed | D1. E05: one check each at DC 25 (third level) and 23 (first level); failure by one lost the spell, success cast it; the engine's own check for damage stayed separate; none when free. E08: a first-level scroll against 23 and a spell-like ability of effective level 3 against 25, one check each; a potion, none | - |
| BT11 | Paid escape | **open** (F9) | E01: failure and success each spent one standard action; movement remained. E08: beside an armed enemy the escape drew no blow and waiting cost nothing | - |
| BT12 | Check choice | **open** (F12) | D1: the two printed examples, the tie and three more pairs. E08: Mobility +25 was chosen and succeeded on a natural 1. E09: a dretch's own Escape Artist counted once in the comparison and once in the roll. One roll each time | Tie: D1 only |
| BT13 | Cancellation and spam | **open** (F12) | D1. E05: a cancelled order rolled and cost nothing; two clicks were one paid attempt; a dismissal whose field ended first cost nothing and ended no other | - |
| BT14 | Turn-based control | **open** (F12) | E01: nothing was spent until the player used the ability. E09: in turns a held fighter struck and a held wizard cast; each paid its standard action, kept its move and stayed held; nobody struggled unasked | - |
| BT15 | Real time and enemy AI | **open** (F12) | E05: the switch is off at first, waited for the player's attack, paid once per round and stopped when free. A bandit's own brain paid for one attempt in real time and in turns | One enemy type |
| BT16 | Freedom of Movement | passed | D1. E05: active before, it stopped a natural 20 and the slow ground; gained during a hold it changed nothing at once, made the next paid escape certain without a roll, and the next round let go without damage | The engine does not remove the hold by itself |
| BT17 | Immunity and size | **open** (F14) | D1. E05: rat swarm and an incorporeal giant not held by a natural 20; a Large troll was | Unrelated immunities: undead, cold and trip immunity on the giant played no part |
| BT18 | Terrain and membership | **open** (F5, F6) | E01: terrain applied and removed with the field. E08: the edge lies at the radius plus the body, to 15 cm; nothing behind a wall; in the air neither held nor slowed, one attack on landing. E09: 1.02 m/s inside, 2.04 outside. Films: on a slope and on steps | Flight is a stand-in with that mod's public method. Stacked floors follow the storey rule in source; no such place was visited |
| BT19 | Combat modes, pause and transitions | passed | D1. E01, E04: both mode changes kept one clock, also 10 ms before the deadline. E05: nothing moved during eight paused seconds; three delayed turns gave seven rounds in their windows. E08: the fight ended with a round held; it opened at that moment | - |
| BT20 | Caster unavailable | **open** (F8) | E05: the caster fell unconscious and then died; rounds, name, hold and deadline were unchanged | - |
| BT21 | Same and different caster overlap | **open** (F2, F13) | D1: both delivery orders, ties, failed takeover. E07: the stronger field took the hold with one ordinary catch; the weaker did nothing, not even on entry, until the stronger was gone and its own next round came. E08: two casters, the same rule, and each could dismiss only its own | Failed takeover and ties: D1 only |
| BT22 | Other restraints | **open** (F13) | E05: escaping left a native web in place, and removing the web left the tentacles' hold | Monster holds: separate effects by construction |
| BT23 | Save and fresh load | **open** (F11) | D1. E06: the save changed nothing in the running game. A fresh process had the same field, time, die, hold, hit points and controls. An entry met the saved die, the escaped creature stayed free until the next round, and the field ended on its own deadline | Combat saves are the engine's own refusal |
| BT24 | Unload and return | **open** (F11) | D1. E06: a real journey and return brought no attack and no die; the field went on. After 60 skipped seconds it was gone with everything it had given | - |
| BT25 | Dispel and dismissal | **open** (F2) | D1. E05: a failed native dispel changed nothing, a successful one ended everything; the caster ended the nearer of two fields for one standard action without provoking. E07: pointing at each of two fields marked that one alone. E10, with Call of the Wild: no command of this spell; Dismiss Spell ended exactly the marked field and its ground, for one standard action, and the last one left no hold, ground or status; an order whose field had ended cost nothing and took no other; another spell's area still went by the same command; another caster could not | Dismiss Spell refuses a spot where a creature stands; that mod's rule |
| BT26 | Relocation and removal | **open** (F7, F13) | E01: scripted relocations released only the creatures moved. E05: walking out and a death cleaned only their own state. E08: a creature and a party member taken out of play were let go, others were not | Relocation is the script's and the fixture's; no teleport spell was cast |
| BT27 | Expiry and cleanup | **open** (F7) | D1. E01: ended 3 ms after the deadline; no hold, terrain, control or view remained. E04: no attack at or after the deadline. E08: after three and eight casts no mesh, material, object or view was left | Coincident pulse: D1 |
| BT28 | Settings and saves | **open** (F3, F4, F10, F11, F15) | D1. E06: switched off in the settings panel and restarted, no list offers the spell and new casts are refused, while the saved field finished normally and the stock row stayed. On again: each list has it once | The supplier's saved stock is BT30 |
| BT29 | Ordinary acquisition | **open** (F10, F15) | E05: Wizard, Sorcerer, Magus and every matching school list carry it once at level 4; lists that exclude conjuration do not. E08: Wizard, Sorcerer and Magus chose it in the game's level-up, prepared or knew it, and cast it from the action bar for one slot | - |
| BT30 | Scrolls, vendors and optional lists | **open** (F3, F4, F10, F15) | E05: scroll at level 4, caster level 7, 700 gp, one supplier row. E08: copied into a book for one scroll; read from the belt at caster level 7 for one; a rogue needed Use Magic Device, and a failure spent nothing; a fighter could not; five in the supplier's saved stock once, none after buying them. E09: a like-named spell without a route changed nothing; on a class list, as a variant or through a feature this one stood aside; a publication broken halfway left no entry; the field already out went on. E10: five Call of the Wild lists | Use from the inventory can't aim, as for every such scroll |
| BT31 | Metamagic | passed | E07: Extend 14 rounds, Maximize always 10, Empower one and a half times, Quicken a swift action, Reach farther, Heighten no change; the grapple die stayed free each time | Metamagic put on the spell by the fixture |
| BT32 | Player information | **open** (F2, F6, F9, F15) | E01, E07 and E08: preview, action bar, status, log and texts match the rules; the aimed field alone is marked with its time. E07, E10: all nine objects carry exactly the icons listed in [the decision](../docs/evidence/black-tentacles/ICON-OWNER-DECISION.md); the action bar shows the two escapes with different emblems, and a dismissal of this spell only without Call of the Wild. Film: the action bar | The status of a held creature shares the spell's icon |
| BT33 | Motion and transitions | **open** (F7) | Films of E01: search, catch, tighten, release and ending differ; the missed foe is never wrapped | The owner's own visual review |
| BT34 | Visual readability | **open** (F7) | Films: a dim hall, a bright slope (1.8 m within the field) with small, large and huge bodies, and indoor steps (0.8 m) | The owner's own visual review |
| BT35 | Isolation and performance | **open** (F7) | E08: 1.1 ms per frame for one field and 2.9 for three among 27 creatures; nothing left after eight casts; drawing used none of the game's dice | One machine. Figures are the spell's own work only |
| BT36 | Compatibility and restoration | **open** (F1, F4, F13, F15) | E10, E11: Call of the Wild alone and the owner's twelve mods. E03: every session restored | Kingmaker Flight and Mounted Combat were not run together with it |

## Owner handoff

| Conclusion | State |
|---|---|
| Mechanically complete | **No.** The first final review (round 6, findings R6-F1 to R6-F15) found open defects and missing observations; the rows they name are not yet passed again |
| Ready for visual review | Yes, icons included |
| Ready for development review | When the independent review of this candidate says so |
| Released | No |
