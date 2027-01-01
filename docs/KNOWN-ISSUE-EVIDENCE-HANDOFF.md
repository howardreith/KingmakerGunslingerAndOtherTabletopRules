# Known issues: cases that were only observed, and questions for the owner

1 January 2027, branch `codex/ki-evidence-probes`. The mod itself is unchanged. This branch adds tests for the game-copy lab, one
evidence file and the list of owner questions, [KNOWN-ISSUE-OWNER-DECISIONS.md](KNOWN-ISSUE-OWNER-DECISIONS.md).

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223), merged into this branch; intake was at `bfa1090a6` (v0.0.222).
- **Excluded**, and left alone: #303 (Eldritch Archer Ranged Spellstrike) and #331 (CMI Supplement). Open pull requests, checked at intake and again on 1 January 2027, 08:27
  (all drafts; `master` unchanged at `2b7528ee5`): #303 (`664ef57df`), #331 (`6cbb4ec00`), #332 (`fba749676`), #333 (`3080939da`), #334 (`302c69a37`),
  #335 (`d1e2ee1c5`), #336 (`396b45f2c`), #337 (`3a674eddf`), #338 (`ffc9a392a`), #339 (`231374760`), #341 (`d9d8d7d99`), #342 (`393deb3e3`),
  #343 (`27d0d4379`), #344 (`fa1ddca94`). Only the harness's list of scripts, `DeedLifecycleProbes.cs`, is shared (#303, #331, #336, #339, #342, #343, #344).
- S10-D (Oread Treacherous Earth) started here and found a fault in the mod. It moved to its own branch, `codex/ki-s10d-treacherous-earth-floors`.

## Results

| Case | Disposition | What was seen |
| --- | --- | --- |
| S04-B, full attack in real time after the first kill | `VERIFIED` for the order itself; `OPEN` for the next automatic attacks | A surviving target gets all three attacks (after 0.9, 2.9 and 4.9 s). If the target dies at the first hit, the order makes no second attack, with or without a second enemy in reach. It is the same when the target dies during the reload. A longbow does the same, so this is the game's own behavior and not the mod's. |
| S07-A, Impatience after a save | `EXTERNAL` for the mechanism; the original worm fight was not repeated | Shown on two bandits with no summon, spell or swallow: the first save removes the newest copy of the game's own buff (122 to 121) while the clock stands still. A second save in the same pause removes none. Waiting without a save removes none. The next fight adds one again. In the game's code, a save turns every unit off for a moment; `AddBuffOnCombatStart.OnTurnOff` then removes the buff that it added last. |
| S07-C, portraits of Movanic Deva and Axiomite | `VERIFIED` for the end of a summon in turn-based combat | Each showed only its own portrait up to the frame in which it left the initiative list, two turns apart. So did a tiger, the control. Afterwards neither list nor area had them. |
| S07-D, allies rolling saves against mephit breaths | `VERIFIED` | All ten breaths: an ally in the cone rolls one Reflex save (DC 12), and takes no damage and no condition. An enemy in the cone rolls one save and is hurt by all ten. The Ooze Mephit's breath does nothing when the save succeeds, as its description says; the third breath, after a failed save, did 2 damage and sickened. An ally outside rolls nothing. The roll is visible in the log and has no effect. |
| S10-B, Fighter's firearm training on the level-up screen | `VERIFIED` for levels 5 and 9; rest `OPEN` | At level 5 the screen offers "Weapon Training (Firearms)" beside the eleven other groups; choosing it gives rank 1. At level 9 the same screen raises it to rank 2. |
| S10-C, Toxicant / Gun Chemist above level 1 | `VERIFIED` for the steps below | Retrained at level 8 from Alchemist into the pair, out again, into a plain Gun Chemist at level 7, and back into the pair up to level 10. See below. |
| S03-C, S05-A, S05-C, S08-D, S08-E | `DECISION` | Measured again on v0.0.223; the numbers are in the owner document. |
| S08-B, S08-C, S09-A, S09-B, S09-D | `DECISION` | Not measured again. The owner document names the earlier records for each. |
| S12-A | `DECISION` | Four pictures or groups of pictures for the owner to look at. |
| S12-B | Nothing to do | No new complaint or picture was given. |

**S10-C in numbers.** Level 8 pair: 13 ordnance and 13 toxin uses, which is level plus Intelligence; level 10 pair: 15 and 15. An infused
reload takes one ordnance and no toxin; coating a weapon takes one toxin and no ordnance. At level 6 the pair chose a discovery, a toxin
improvement and a Repeat Fire feat. The pair has no Mutagen, and the three discoveries that need one are closed to it. They are open to the Alchemist and to
the plain Gun Chemist. After saving and loading in a new process the character still had 14 of 15 in both pools, and every tracked
feature once.

## Runs

All on DATA (Windows 10), in a disposable copy of the game, loader 0.31.1, with the released v0.0.223 package
(`a621840ab437066658766e8871b6a779a025556f0101f3af5fe3a6d35c697d63`). In all of them only this mod was active, except for S10-C, which also needs
Call of the Wild and Favored Class.

| Session | Run | Result |
| --- | --- | --- |
| `known-issues-evidence` | `20270101T023811Z` | `firearms` pass, 315 s; breaths and Impatience **fail**, 121 s; portraits pass, 177 s |
| `known-issues-impatience` | `20270101T031618Z` | pass, 93 s |
| `known-issues-characters` | `20270101T024854Z` | Fighter's part passed; the session **failed** in the Oread part, which is now S10-D |
| `known-issues-toxicant-retraining` | `20270101T025205Z` | both launches pass, 118 and 109 s |
| `known-issues-breaths` | `20270101T132442Z` | pass, 127 s |

- The failure in the first session is the test's. It expected one copy of Impatience, but the game adds one at every initiative roll and stacks them. The
  breaths in the same launch met every check of theirs. The corrected test counts copies and rolls and is the second run.
- The breaths ran again because the first run did not record whether each save succeeded, and one breath had left no damage. The new test records it and repeats a breath
  up to eight times until the enemy is hurt. Only the Ooze Mephit's needed more than one.
- Real in these runs: the attacks, deeds, breaths, saves, the level-up screen, retraining, saving and loading. Chosen by the tests: characters,
  positions, some dice, the death of the target in S04-B, and the nearby end of the summons in S07-C, set with the game's own call for the end of a buff.
  Creatures do not act by themselves during the tests.
- The test mods of these runs were rebuilt from their commits, `132fed1a3`, `e87efbd9d` and `2011bcff1`, and are byte for byte the ones that ran. The
  receipts are in the evidence file. The test mod has not changed since `2011bcff1`.
- After every session the saves and mod installation of the machine were unchanged and its registry settings had the same hash.
- All values: [evidence](../evidence/known-issues/observation-cases.json). Preparation details of the retraining were left out of it, and it says so there.
- Wide gate (`-Filter .`): the count is in the controller's record.

## Limits

- S04-B: characters could not act on their own in the test, so attacks that the game starts after the order was over remain unseen. In the Quick
  Clear case the target had died before Quick Clear could be followed by an attack; that part shows nothing.
- S07-A: the recorded worm fight was not run again, and it also had Dominate Person in it. What is shown is that the same buff disappears without the worm
  or this mod's spells.
- S07-C: dismissal by hand is covered by the earlier portrait record. Not seen: real-time combat.
- S10-B: levels 13 and 17, the bonus on attack and damage, saving, the switched-off module and controller input were not looked at.
- S10-C: the dwarf reward and builds without the other mods were not looked at.
- Rollback: revert this branch. It contains no change to the mod.
