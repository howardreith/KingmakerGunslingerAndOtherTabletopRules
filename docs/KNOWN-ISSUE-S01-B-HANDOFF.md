# Known issue S01-B: the Paper Cartridge full-attack test judged an order that never started

1 January 2027, branch `codex/ki-s01b-paper-cartridge-attack`. Disposition: `TEST_FIXED`. Corrected after review rounds 1 and 2.

Players are not affected. Only tests change; no gameplay changes.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223), merged into this branch; intake was at `bfa1090a6` (v0.0.222).
- **Excluded**, and left alone: #303 (Eldritch Archer Ranged Spellstrike) and #331 (CMI Supplement).
- **Ownership at intake** (31 December 2026): the open drafts were #303, #329 and #331. #329 has landed since, as v0.0.223.
- **Ownership at handoff** (1 January 2027, 21:23, `master` at `2b7528ee5`): the open drafts of others were #303 (`664ef57df`), #331 (`3e0ad71f6`), #341 (`ed3ec0500`), #349 (`3ee542346`, Broken
  penalties for early firearms) and #350 (`4c18edf56`, starting firearm choice); the drafts of this mission were #332 to #339 and #343 to #348. None of them repairs this test.
- Shared files, in which each adds its own lines: the harness's list of scripts (`DeedLifecycleProbes.cs`) with #303, #331, #336, #339, #341, #343, #344, #345, #347, #349 and #350;
  the project's file list with #331, #332, #335, #336, #339, #341 and #350; the test list (`Program.cs`) with #331, #332, #334, #339, #341, #349 and #350;
  `RuntimeTestRunner.cs` with #332 and #350, in other scenarios; `DualPistolRound2Probe.cs` with #345.
- Changed: the guarded scenario `disposable-paper-cartridge-full-attack`, a game-copy probe and two session files.

## Cause and change

The scenario built an attack order by hand, never started it, and expected two reloads. Since automatic reloads are bound to their order, the
game refuses such an order, and rightly so.

| | Before | Now |
|---|---|---|
| Order that never starts | Had to reload twice | Has to be refused for that reason, with nothing loaded or spent |
| Auto-use off, no cartridges | Had to end the attack | Must not even ask for a reload |
| Successful reloads | Never seen on a real order | One full-attack order that the engine runs: fire, reload, fire, reload, fire |

## Proof: the refusal

For both reloads of the unstarted order the scenario now reads the evaluated plan, the demand itself and the answer of the commit:

| | Both reloads | With an exception thrown inside the commit |
|---|---|---|
| Evaluated plan | Free action, pistol in the main hand, the other hand is free, one paper cartridge | The same |
| Demand | Of this order, not valid | The same |
| Failed conditions | The order was not started, the target is not hostile, the shooter may not fire | The same |
| Hands changed, order cancelled, reaction asked | No, no, no | The same |
| Ammunition and pistol before and after the commit | The same | Not read afterwards by the commit reader; the scenario compares them around the whole order |
| Answer of the commit | `HandlingNotPerformed` | None |
| Counted as the expected refusal | Yes | **No** |

The order ends in the same way in both columns. Only the demand and the answer tell a refusal from a fault, so an unrelated failure can no longer pass.
The condition "not started" is the one the old test overlooked. The two others come from the hand-built fixture:

- **Target not hostile.** Shooter and target are two copies of the same default player character.
- **Shooter may not fire.** In the player's faction only a character with the Gunslinger's grit or the Gun Chemist's Alchemical Ordnance may fire a firearm
  (`FirearmUsePolicy`). The fixture gives its shooter proficiency and Rapid Reload, but no class. Who gave the order plays no part. Being allowed to reload is a
  separate question: the plan itself was available.

## Proof: one paid full attack

The real order, in real time, with one early pistol, a free hand, Rapid Reload, ten paper cartridges and loose powder and balls beside them:

| Case | Shots | Reloads in between | Cartridges | Why it ends |
|---|---|---|---|---|
| Ten cartridges | 3 | 2 | 10 to 8 | All three planned attacks are done |
| Auto-use switched off | 1 | 0 | 10 to 10 | No reload is asked for |
| One cartridge | 2 | 1 | 1 to 0 | No cartridge left; the loose powder and balls are not used |
| The second shot misfires (the test sets the roll to 1) | 2 | 1 | 10 to 9 | The pistol is broken |
| The target dies after the first attack roll (**forced by the test**, which sets lethal damage; the shot itself would not have killed it) | 1 | 0 | 10 to 10 | No target left |
| The order is cancelled after the first shot (**by the test's script**, not by a player's input) | 1 | 0 | 10 to 10 | The order is interrupted |

- **One order.** In the first case the three shots are attacks 1, 2 and 3 of the one order, each once. Both reloads carry that order and the attack they
  were made for.
- **One payment.** The game charges one standard action for the order when it starts to act (5.4 s of the 6 s are left after 0.6 s), and nothing else. Both
  reloads are free.
- **Altered copies of the record fail:** no payment, a payment without effect, a second payment, one attack made twice and another never, a shot or a reload of another
  order, a reload for the wrong attack, and an order that did not succeed.
- Every shot came from the same pistol and hand at the same target. Every reload used the free hand. Powder and balls stayed at five.

## Runs

`scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1` with the session `paper-cartridge-full-attack`, in a disposable copy of the game with only this mod.
It starts the game five times: for the live order, for the guarded scenario, and for three controls in which the harness has to fail and stop.

| Version | Machine, run | Live order | Guarded scenario | Controls that have to stop |
|---|---|---|---|---|
| Round 3: final test mod (`fa979def4`), **released mod v0.0.223** | DATA, `20270102T011353Z` | Pass, 152 s | **Fails**, 76 s, as reported: this is still the released scenario. It expects two reloads; two were tried, none succeeded | Pass, 181 s, 99 s and 100 s |
| Round 3, this branch (`393deb3e3`), before the third control | Old laptop, run 53145149861 | Pass, 153 s | Pass, 77 s | Pass, 181 s and 94 s |
| Round 2 (`d5f113e7f`) | Old laptop, run 53119529062 | Pass, 149 s | Pass, 78 s | Not yet written |
| This branch (`19bc426a1`) | DATA, `20270101T032948Z` | **Fails**, 157 s: the six cases pass, the new check of an abandoned order had waited until the order was over | Pass, 77 s | - |
| Round 1 (`2e4d807d5`) | DATA, `20270101T023103Z` | Pass, 142 s | Pass, 76 s | - |
| Round 1 on v0.0.222 (`8ef035be5`) | Old laptop, run 53049236013 | Pass, 141 s | Pass, 80 s | - |
| First version, turn-based mode on | Old laptop, run 52984629072 | **Fails**, 707 s: the order never starts | **Fails**, 91 s | - |
| Released 0.0.222 with its own scenario | DATA, `20261231T204600Z` | Fails, 145 s: only its sixth case, which cancelled too late | **Fails**, 73 s: expects two reloads, sees none | - |

- **Two runs carry round 3.** The guarded scenario is compiled into the mod, the other launches into the test mod. The corrected scenario with the evaluated plan passed in run 53145149861. After that
  commit only the test mod and its session changed (`fa979def4`: the third control), no line of the mod or of its tests. The DATA run shows the final test mod and, with the same session, the old scenario's failure.
  As a whole that session therefore counts as failed.
- For run 53049236013 the runner itself says `unknown`, because GitHub refused the upload; the verdict `pass` was recovered from the laptop.
- The laptop's game has turn-based mode on. The first version did not switch it off, and the live test failed there instead of passing. It now chooses real time itself.
- **Leaving the test in the middle of an order.** The live launch runs the script twice more and abandons it after the first shot. At that moment it holds ten
  things: ten cartridges, the attached readers, 17 silenced creatures and more. All were given back. The second time one release was made to fail; everything else was
  still given back, and exactly that one failure was reported.
- **Failures nobody planned.** Three launches check that these reach the harness, that it reports "could not all be released", and that the next step does not run:

| What goes wrong | How it is found |
|---|---|
| The commit reader's release fails while the harness ends the check at its time limit | Reported by the release; everything was given back all the same |
| The same failure together with the planned one | Only the planned one is accepted, the other is reported |
| A release forgets one creature and reports nothing | The check compares the game afterwards: 24 of 25 creatures were awake again, everything else was back |

- The test mods of the laptop runs were built there with a newer compiler than DATA's, so their bytes differ from a build of the same commit here. Decompiled, each
  has the same program text as a build here, except for a few lines that the compilers add themselves (14 of about 153,000); the evidence lists them. The DATA
  builds are byte for byte the ones rebuilt from their commits.
- Restoration after every session, observed: the saves and mod installation of the machine are unchanged and its registry settings have the same
  hash.
- The character, the pistol, the enemy and the dice (19, and a 1 for the misfire) are the test's. The order, shots, reloads, payment and misfire are the
  game's and the mod's own.
- All values: [evidence](../evidence/known-issues/s01-b-paper-cartridge-attack.json).
- Wide gate (`-Filter .`): 0 failures; the count is in the controller's record.

## Limits

- Turn-based fights were not compared here.
- `disposable-paper-cartridge-comprehensive` contains the guarded part only, that is the refusals. Its summary now says so and names the live session.
- The reload timing and pauses belong to #329, which is released in v0.0.223; the live order was run on that version.
- Rollback: revert this branch. Nothing is saved.
