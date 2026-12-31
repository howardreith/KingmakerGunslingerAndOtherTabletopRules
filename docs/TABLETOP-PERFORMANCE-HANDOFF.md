# Tabletop performance: handoff

The mission covers 27 cases in groups A to G. The work is on `codex/tabletop-performance`. It began at v0.0.221 (`e722fdd9e`) and
contains master v0.0.222 (`bfa1090a6`) since 2026-12-30. On 2026-12-31 the owner approved it for merge and release: PR #329 is merged as `be08c193b` and goes out as v0.0.223.
Open points are in `TABLETOP-PERFORMANCE-FOLLOW-UPS.md`. The rest of this record was written before the merge.

## Verdict

**Fewer pauses.** In a matched walk of 120 s on an idle machine, the released v0.0.222 stopped three times for about 0.2 s in each of three launches, `bt-fix-328` twice in each of three. The time between two
pauses went from 34 to 38 s to 51 to 53 s. Every pause came with a memory collection of the game, and the game's managed heap grew half as fast. **The frame rate did not change measurably.** One scene, six launches: see "Timing".

The mod's hooks took 43 to 44% less time in the scene measured with `bt-fix-325`; they were already a small part of a frame. Pauses of about 0.2 s remain, only less often.

Four reviews of PR #329 found open points in the code, the checks and this record. The "Corrections" sections list what was corrected. The protection for the
installed game has been tested offline only, see "After the fourth review".
Results are kept with the build they were measured on. **The mod as it is on this branch now, with v0.0.222, is `bt-fix-328`.** On 2026-12-31 it was timed against the released v0.0.222 (see "Timing"), and
its cases ran in the disposable game copy. **No fault was found that this branch causes.** One older fault of the picture was found, in v0.0.222 too: in real time a wasp's second sting can stop about 0.7 m short of its target on the screen; whether that attack hits was not recorded. Some launches failed because of the
test itself. All of them, with their controls, are under "Tests"; the last column of the case table has what only offline tests show. Owner acceptance is open, also for the look of the changed animations.

## Packages

`bt-fix-325` is the build of the timing and of the first game sessions. It does not contain the corrections.

| | Baseline | Candidate |
| --- | --- | --- |
| Name | published v0.0.221 | `bt-fix-325` |
| Commit | v0.0.221 | `0abd1df95873e8561a25b8b14699e8a495fa3132` |
| Package SHA-256 | `804449a182f48b623ce90f54869a9a9f237c4b34081f391091e285ed9a2a3f85` | `2e34badc7411af6f6dfd0f6417a8417863b26859a83c3b5bd07c2d5a01000781` |
| DLL SHA-256 | `9bdb33ce58c320e0246d282248b4d7d0ac6e174750d33ec95067dfca191a6df8` | `62667a16e9cc92f34cd9662c17f9ed8fef0a7ca18a74c758cc66c22b2b914d69` |
| DLL MVID | `ca4543e5-b4db-477f-b984-a864b76e4d35` | `b28e29e0-15f2-4b5b-8daf-73a91b85d040` |
| DLL size | 23,209,984 bytes | 23,228,416 bytes |

<!-- candidate -->
`bt-fix-326` contains the corrections of the first round. It was made from `961d30a9689549d5e887915f4c65b96882c9b3f1`. The commits of the second round change the
mod and the test harness again, so no result of `bt-fix-326` counts for the present head.

`bt-fix-327` contains the corrections of the second round. It was made once, from the reviewed commit `d11cb3c0e090506410e2c4a0116b7767283ff756`. No file of the mod
changed after it until v0.0.222 was merged. The harness had changed before (`508f3c37e`, `796a56d7e`), so its hash belongs to these runs only.

| | `bt-fix-326` | `bt-fix-327` |
| --- | --- | --- |
| Package SHA-256 | `c22441f62752a9017c35391c1c1b5b9cb030cf8c4cf65ae94e6774a00a7cdce3` | `f51b17d1855be409f2b00d05f1cc1fc53ae1f4622181882ac6d77e96617de40a` |
| DLL SHA-256 | `175d8a72ab4d06de7121d716a92b01045e162924432d2971bf1077d6fd87b304` | `5c8ece818262a263c634d0674f2082fdd59176fabba0e5b8e23542c6d78f0b49` |
| DLL MVID | `f259d7f3-0071-4947-afb5-825260a425eb` | `3b51594a-23b4-4adb-95ac-fb68ec78779e` |
| DLL size | 23,240,192 bytes | 23,241,728 bytes |
| Test harness SHA-256 | `fbe62cd36443c69fccb6a252e58a29037ee61d3a387676c35dfabc497fb3e706` | `ab736eee8e3ecdadbbe8bfd2958e6bb516ad594d19e158a79a57d31fceac0e63` |

`bt-fix-328` contains v0.0.222 and everything else on this branch. It was made once, from `082af19da1796399941871242cda277e038bd21b`; no file of the mod changed after it. Later commits change records, session recipes, the list of released packages (`6cb3cb639`) and, for the timing, the test harness (`062ac5670`). Its worktree is kept.

| | `bt-fix-328` |
| --- | --- |
| Package | `KingmakerGunslinger-0.0.222-development-bt-fix-328-082af19da179.zip`, 75,683,690 bytes |
| Package SHA-256 | `37bbf6b897d88bb50515924919de5e5870be302839e4dd31ff3f65635bb206af` |
| DLL SHA-256 | `73836aab4d14f5fea065aeaf097d88a9f80594258c6e443b55abe717493ce342` |
| DLL MVID | `3f778f0e-3302-4849-b6df-1bac1e79c8d2` |
| DLL size | 23,327,744 bytes |
| Test harness SHA-256 | `9e84ba3c9343483beebb5a766f52cc264af1c976c9bb8c7b4db348dca822ab5b` |
<!-- /candidate -->

## What changed

"Source" means counted by reading the code. "Test" means asserted in a domain test. Neither is a time measured in the game.

| Finding | Before | After | Basis | Commits |
| --- | --- | --- | --- | --- |
| X1 no field, shared turn | area walk for each question | leaves at once without a field | test | `0185aeb18` `16baec282` |
| X2 tick and cast checks | arrays built again for each question | one selection per change of the area set | test | `0185aeb18` |
| T1 Bodyguard | feat and marker read for every unit in the world | only for units close enough | source | `0c3c924a1` |
| T2 weapon classification | member search by reflection for each event | native events read directly | source | `0a64d4476` `4cb3fde1d` `8c0eef2c8` |
| T3 reach | a 65-character key per range query | none | test | `e51983a87` |
| T4 deed markers | allocating buff scans | indexed scans | source | `0a64d4476` |
| T5 full attacks | lists for every attacker | none without a firearm | test | `2dc03c5b2` `8c0eef2c8` |
| T6 reload price | 3, 6 and 2 evaluations (preview, planning, Lightning) | 1, 2 and 1 | source | `2c9477f67` |
| T6 Snap Shot foes | held by their wielder until another threat | held weakly | test | `5ae12052b` |
| T7 Acadamae | 3 or more chain reads, 2 for others | 1, and 0 for others; an endless chain is refused | test | `88a461478` `62822e9db` `996c308be` |
| T8 Brown-Fur | 7 toggle passes, up to 14 marker searches | 1 each; ordinary abilities leave at once | source | `55712bbd4` `62822e9db` `09ab72b25` |
| T9 active field | new lists each pass; a pass inside the damage checked a creature twice | lists reused; one check for each round | test | `d0bcd143b` `754b65097` `d560efec3` |
| T10 visible tentacles | slot searches | direct slots | test | `d0bcd143b` |
| T11 registration | up to 12 manifest reads (13 with v0.0.222), about 8,079 log lines | 1 and 0 | source, read also test | `a6a36de92` `ecdd82ef3` `a4996ac76` |
| T12 mesh import | 31,141,320 bytes of scratch arrays | 0 | test | `1c036c9e8` |
| T13 wasp | 2 bakes and 2 new vertex arrays per active frame | 1 bake, 1 copy into a list that is kept | source | `cf411699c` `f18364fae` |
| T14 gesture and rim | 2 to 3 checks per frame; rim colour could pass to another creature | 1; looked up again for each creature | source, rim test | `0aa0307bc` `de5012ab1` `90747a89b` |
| T15 textures | about 1,250 material sweeps over three named slots | 82, over every texture slot | simulation | `3b1879d09` `0c695abf0` `c10c9c06b` |
| T16 menu | 31 record checks, 6 forced layouts | 1 and 4 | source | `04a74f711` |
| T17 map spells | visits parsed per row, 3 map walks | 0 and 2 | source | `4a0a21a37` |
| T18 shot view | 2 muzzle searches per shot | 1 | source | `51689723f` |
| T19 concealment | several passes over all buffs | one pass at most | test, 3,906 sequences | `3cdea0505` |
| T20 auras | lists each turn | none without an owner | source | `3cdea0505` |
| T21 fascination and AI | a unit array per creature and tick | one shared array | source | `01aaafe8e` |
| T22 Favored Class settings | a DLL hash per GUI event, 11 library walks | 0 and 1 | source | `a6a36de92` |
| T23 idle services | an empty list and a boxed scope per tick | 0 | source | `f267f658f` |

Left alone on purpose:

- T1: no lasting index of protectors. The engine raises no event when a save is loaded, so an index could be out of date.
- T17: spell rows are still composed each frame. No signal says that stock or destination changed.
- T18: no recurring audio stall was found.
- T23: alignment is still polled. Roster events would need new hooks.
- T15: `InfernalWallNavmesh35`. T12: `UrbanBarbarianAllocationIcons` (59 readbacks when first used).

## What a player or reader of the log could notice

- Acadamae: a refusal is logged once per caster, spell and reason, up to 64.
- Bodyguard: `candidate.skipped` is logged only with the combat trace or diagnostics on.
- Start-up: `registry.registered` lines need `-kmgRegistryLedger`.
- Attacks without a firearm no longer count as a "duplicate" discharge in the diagnostics.
- A pooled rim effect no longer carries one creature's colour to another.
- Black Tentacles: if the damage to one creature starts another pass of the spell, the creatures behind it are checked once for that round. v0.0.221 checks them
  twice, and catches one again that has left the field in between. This is a rules fix. No shipped content is known to cause either.
- Acadamae Graduate: an ability whose chain of conversions has more than 32 steps, or never ends, is refused the shortened casting and is cast in a full round.
  v0.0.221 judged a long chain that does end by its first 32 steps, and stood still on one that never ends. Neither kind is known to exist in shipped content.
- Gamepad: choosing a teleport row while a dialog covers it, or after the view or the device has changed, leaves the destination window as it is and only removes
  the rows. v0.0.221 closed the window first and noticed the dialog afterwards; no spell was charged.

## Corrections after the first review

| Point raised | Outcome |
| --- | --- |
| X1 lookup outside the guard | confirmed; the lookup runs inside the mark and the handler (`16baec282`) |
| T9 nested pass | confirmed, also in v0.0.221; fixed and asserted by order (`d560efec3`) |
| T7 chains without an end | confirmed past 32 links; refused before any question (`996c308be`) |
| T15 texture held through another property | confirmed; every texture property counts (`c10c9c06b`) |
| T14 rim colour or its absence kept for the next creature | confirmed (`de5012ab1`); the colour written into a pooled effect was a second way (`90747a89b`) |
| T13 strike targets after interruption, detachment or disabling | confirmed; released, and bones are counted again every ten frames (`f18364fae`) |
| T13 a sting that could not be measured | confirmed; every sting is an entry and the first two decide (`f18364fae`) |
| T6 foes kept after leaving an area | confirmed; held weakly (`5ae12052b`). Growth without limit was not shown |
| Hand use after an edit in place | confirmed; an order about to act always reads anew (`ad6012268`) |
| Popups that are covered, second or replaced | confirmed; the full search also runs twice a second (`ad6012268`) |
| Bodyguard checked only with recording on | confirmed; seven situations now also run as in play (`ad6012268`) |
| Dodge test pinned source text | confirmed; replaced by behaviour (`ad6012268`) |
| Firearm reads compared with themselves | confirmed; compared with the item of the event and the v0.0.221 lookup (`d1985d15b`) |
| Memory and collection wording, counts, recipes | corrected here and in `evidence/tabletop-performance/README.md` |

An independent review of these corrections found no rule defect. Its two small visual findings and three weak checks are repaired in `90747a89b`.

## Corrections after the second review

T9 and T7 were first shown by tests that failed on `555ce4d6b`. For X2, that commit's own test asserted the old answer, and the product used it. The others were
confirmed by reading the code; their tests exercise the repaired decision, not the native screens or poses.

| Point raised | Outcome |
| --- | --- |
| X2 an old answer cancels a legal order | confirmed; the ability is read anew for every question, only fixed facts about component types are kept (`7caf29d57`). v0.0.221 read loading anew each time but kept the answer about weapon attacks for good |
| T9 a creature that has left is caught again | confirmed, inherited: the v0.0.221 order does the same, and the test asserts that too. After a pass inside a pass, the outer one asks again who is there (`bf1f58479`) |
| T7 another object of the slot's spell | confirmed, inherited; that object's own chain has to end too before its level is asked for or it is bound (`ddf2ee0c5`) |
| T7 the same walk in `CanSpend` | ruled out: the game compares two spells link by link, so the checked, finite chain ends the comparison |
| T17 rows under a second dialog, and a choice in the same frame | confirmed. Half a second of selectable rows came from this branch; every update looks through all dialog views again, as v0.0.221 does. That small saving is given up. Closing the destination first is inherited; a choice now checks device, view, dialogs and the scroll's reader before it closes anything (`80c81ed26`, `b65f6363a`, `3d250e7fd`) |
| Pistols: one of two loaded pistols would have been enough | confirmed in the check, not in the result: the kept record of `114405Z` reads (1,1), (1,0), (0,1), (1,1) shots, every round paid, one sword strike (`evidence/tabletop-performance/pistols-20261229T114405Z.json`). The check now demands exactly that, and a rolled sword attack (`e920f8556`) |
| Wasp: a measurement could serve another attack | confirmed; the pose remembers its attack, and only that sting is measured with it. Only stings are counted, waited for and pictured. Every pose chooses the target's body anew at the hit (`957c6c782`, `3d250e7fd`) |
| Long walk valid with a frame missing | confirmed; `complete`, all eight planned buffs on all six walkers at both ends, and their real movement are required (`e920f8556`, `2f611d74a`) |
| Old window reader | labelled legacy; it refuses the new columns (`e920f8556`) |

Known and left as in v0.0.221: a creature that damage moves out of the field, without a further pass, is still judged by where it stood when the pass began. The
teleport rows for mouse and keyboard still hide their panel before the confirmation checks for a dialog; no charge follows from it.

**Self-review of this round.** An independent reviewer read the first six commits against v0.0.221 and the decompiled engine. It found one real fault, in the new
native probe: the game keeps an ability's own checks after the first question, so the reload's check would have outlived its removal and the probe would have
failed for the wrong reason (`d532a5d1c`). It also found that a scroll whose reader becomes uncertain in the frame of the press still closed the destination
(`b65f6363a`). Three limits stay, all on purpose:

- A creature that cannot be placed at the moment is not checked by an overtaken pass. That is how every ordinary pass treats it too; it keeps its hold.
- A refusal is free while the ability is offered, waits, or starts. The engine asks about interruption in the same tick just before the action. Only an edit within
  that one tick would reach the last check, and there the engine books the action, as in v0.0.221.
- An overtaken pass knows the fields that it began with. If the damage itself cast a new, stronger field, a creature caught by it in the inner pass could still be
  checked for the older one. v0.0.221 has the same limit, and nothing is known to cast a field there.

**Codex review, round 1** (candidate `1332a1275`): six points, all confirmed and corrected.

| Point | Correction |
| --- | --- |
| Rows could stay under a second dialog when the interface's clock runs | the complete search in every update (`3d250e7fd`) |
| The hand-edit probe ordered a free action and looked at the cooldowns too late | it orders a standard action, reads the cooldowns in every frame, and pays the same order once as a control (`2f611d74a`, `ab9016bff`) |
| Other attacks advanced the wasp scenario | see the wasp row above (`3d250e7fd`) |
| A walk without one of the planned buffs could be valid | a buff that is not found stays in the plan, so no walker has it. All eight exist in the game's files (`2f611d74a`) |
| A probe script stopped while waiting kept what it had taken | ending a probe now ends its script too, with its own line in the cleanup report; a failure there stops the launch (`2f611d74a`). Not complete: see round 2 |
| The texture check was said to have run paused | it had not: the runner lifted the pause before the first look. The table says so now, and the check keeps its pause from now on (`2f611d74a`) |

**Codex review, round 2** (candidate `2c4c2844e`): the other corrections were confirmed. Two points about the test harness, both confirmed and corrected in `a3a48a4cf`.
The mod itself did not change.

| Point | Correction |
| --- | --- |
| Something that a script could not give back while it ran out, or while a fault ended it, was not in the cleanup report, so the next check could start | what the new checks take for a while is now held by the probe's owner. A failed release is kept, reported beside the fault, tried once, and stops the launch |
| A pistol check that was broken off left its two test units registered in the game | they are held from the first spawn on. A unit still waiting to be created is taken out of the queue, one in the area is removed by the game's own pass, and both must then be registered nowhere, or the launch stops. The general clean-up leaves them alone. The rim check and the two walks do the same |

Limits: broken-off checks are tested without the game, with stand-ins for its queue and its area; in the game only the ordinary ends have run (`bt-fix-327`). Older checks of the harness still use plain `finally`
blocks, and the units that they leave are still only disposed.

## Corrections after the third review

The third review found no fault in the mod and named two follow-ups in the test harness. Both are corrected in `508f3c37e`, after the runs of `bt-fix-327`.

| Point | Correction |
| --- | --- |
| Pistol check: a fault while the other creatures are quieted could leave some without their AI, and the next check could start | the way back is held before the first creature is touched, each creature is listed before anything is done to it, and each is woken on its own. A failure stops the launch. The older checks that quiet creatures get the same. In the run of `bt-fix-327` this fault did not occur: all 25 creatures were quieted, and the clean-up had no failure |
| Long walk: the sample at the end of the measured time was refused, and with it a long frame that ran across the end | the first sample at or after the end is taken, once, and the record gives the time that was really measured. A 200 ms frame across the end and an ordinary end are tested. No long walk has run yet |

**Codex review of this round** (candidate `0a608b57f`): both corrections were confirmed, nothing in the mod was questioned. Four required points about this record:

| Point | Correction |
| --- | --- |
| The committed values showed only parts of two of the five runs | `bt-fix-327-20261229.json` now has every step, its clean-up result and the observations of all five |
| Restoration was only asserted | `bt-fix-327-receipts-20261229.json` has the receipts. Reading them showed that "installation unchanged" was too much: see "Restoration" below |
| Other mods were named incompletely | the same file has every mod of every run with version and full hash, the recipes and the commands |
| Time was not cumulative and left out the checks after the block | see "Time" below |

Its second look confirmed the first and the last point and asked for two more things about the Acadamae run: the difference between the game settings before and after it, and proof that
Call of the Wild was active. Both are answered from the same records, below and in the receipts. It also found the wrong mod manager version for that run; corrected.

Its third look (candidate `f0c9967c1`) confirmed both and asked for one more thing, in the script for runs in the installed game:

| Point | Correction |
| --- | --- |
| `Invoke-KingmakerCompatibilityProfile.ps1` admits the runs this branch added, but does not protect `Params.xml` and the game's settings | these five now need both: the two Bodyguard runs, the two Brown-Fur runs and Nereid. Both are copied before the game starts and put back after the game has closed, before the mods, so that a fault there does not hold them up. Each is read back; if one is not as before, the run gives no result and the copy stays. The code is in `OwnerConfiguration.Common.ps1` and uses the existing protection of `Params.xml` |

The self-review of that correction found a fault of mine: `192ad0d34` had changed the block that writes the module settings, and `Test-FeatureModuleCompatibilityParameters.ps1` no longer
passed. The block is again as in v0.0.221, and the control with the feats off uses the shared generator. The runs admitted before this branch, Acadamae among them, still have no such protection.

Its fourth look (candidate `debc65f1e`) found four faults in that correction, all confirmed:

| Point | Correction |
| --- | --- |
| A run named in another letter case was accepted and started without the protection | names are exact, also in letter case; anything else is refused before the script does anything. That holds for every run of this script |
| The new test left its stand-in for `Get-Process` behind, so later checks in the same window would not have seen a running game | **not closed by the corrections of these rounds.** Putting the caller's command back could make a caller's temporary stand-in permanent (fifth look), a process of its own could be bypassed with a stray argument (sixth look), and a stand-in in the script's own scope stays when the caller's scope is kept (seventh look). See "After the fourth review" |
| With another `-StateRoot` the copies were made before the shared lock was looked at | the script refuses another root at its start |
| This document recommended `bt-fix-327` at `d11cb3c0e` for the open runs; the script there has no protection | see "Resume here": these runs wait |

One optional point, corrected in `796a56d7e`: the long walk reads buffs and scene in the first and the last measured sample, not when the walk around them is over.

## After the fourth review

The owner approved one correction of the last open Codex point, up to 600 s of offline checks on an idle DATA, and one more Codex review. Mission: `docs/missions/TABLETOP-PERFORMANCE-REVIEW-4-MISSION.md`.

**The correction.** `Invoke-Command -NoNewScope` runs a script in the scope of its caller. `Test-OwnerConfigurationProtection.ps1` then left its stand-in for `Get-Process` there, and later checks in
that scope did not see a running game. The whole test now runs in a child scope that it opens itself. It has no script-wide or global names, dot-sources nothing, and declares no parameter,
because a declared one is written into the caller too. The scripts that protect the installed game are unchanged.

**Results on DATA**, 2026-12-29 at 13:57 local time, Windows PowerShell 5.1, no game running. The processor was between 8 and 40% busy; one suite of another session was still running.

- `Test-OwnerConfigurationProtection.ps1` passes its 49 checks.
- `Test-OwnerConfigurationFixtureCleanup.ps1` passes 49 checks, 18 more than before. New: a caller that keeps its scope runs the script's own block twice, normally and with the injected failure,
  once with the original command and once with a stand-in of its own over a global one. Before that scope ends, the test confirms how the script ended, that the caller's process check is the same,
  that the real guard refuses the controlled game where the original command is used, and that variables, preferences, functions, folder, temporary folders and registry keys are as before. The one
  exception are functions that PowerShell loads itself from its modules.
- On the previous code (`3f65e5889`) the same test fails at "the caller still resolves its own process check", after an ordinary end. The injected failure
  cannot be asked for there in this form: the declared switch refuses the argument. In a temporary copy where only that parameter's declaration was changed to accept it, and the failure ran first,
  the test fails at the same check after the failure.

| Offline check in this pass | Seconds | |
| --- | --- | --- |
| trial of PowerShell's scope rules on small scripts | 5 | estimated |
| protection test | 9.3 | measured |
| clean-up test, stopped twice at a check of its own that was too strict (it counted a function PowerShell had loaded) | 8.5 + 7.8 | measured |
| clean-up test, complete | 42.3 | measured |
| clean-up test on the previous code: as it is, twice, then with the failure first, refused and in the changed copy | 8.0 + 8.0 + 1.9 + 4.5 | measured |

Together 95 s of the 600 s approved, before the required gate. That gate (`focused`, filter `loader-compat`) comes after this text is committed: its result, the tested commit and the verdict of the
one Codex review are in the text of PR #329. The gate builds the mod and the domain tests, which include some helper files of the test harness, and runs the domain tests that match the filter. It does not
build the complete harness, and it does not run the two script tests above. The harness itself was last built separately, with its own script, for the corrections of the third round. With these checks the total is about 2697 s.

The eighth Codex look (`81f0376b3`) confirmed this correction and asked for three more: the two risks that the fourth review had found in the scripts for the installed game, and the description of the
gate above, which had said that it builds the harness.

**The two risks, corrected.** The owner approved this pass with up to 600 s more of offline checks and one more Codex review.

- *A change in between could be lost.* The copies were made under one lease and the profile then took its own lock; a change by someone else in that gap would have been written over, also after a failed
  entry. Now nothing is copied before the profile holds its lock. Both copies are made under that lock, directly before the first start of the game, and put back under the same lock. An entry that fails or
  is refused has no copy and writes nothing; if copying itself fails, nothing is written either. The second attempt to put things back is also made under that lock, no longer after it.
- *A failed restoration could become the next starting point.* A receipt for the game's settings is now pending from before the game starts until the values have been read back as copied, as the one for
  `Params.xml` already was. While it is pending, the next protected run is refused (at `1f9f58f8f` not always before staging, see below). `Restore-OwnerGameSettings.ps1` recovers the settings under the shared lock. It leaves them
  alone if they are neither the copy nor what the run is known to have left behind, unless it is told to overwrite newer values.
- A protected run together with one of the summoning reviews that restore the game's settings from a copy of their own is refused.

What remains: from the call of the launcher on, the run owns both. A change by hand in the seconds before the game itself is up, or while it runs, cannot be told from the game's own and is put back.
The summoning reviews from before this branch still make their copy before they take the lock; they are unchanged. No run in the installed game has used the protection yet.

**Results on DATA**, 2026-12-29 from 15:18 local time, Windows PowerShell 5.1, no game running, the other sessions' suites paused:

- `Test-OwnerConfigurationProtection.ps1` passes 82 checks, 33 more than before. It runs the real scripts in a temporary folder with a registry key of its own. New: someone changes `Params.xml` and the
  settings while the profile is being entered, and the entry then succeeds, fails, meets another owner's lock, or cannot make its copy; in all four the newer values stay. Windows itself refuses every write
  to the test's key while it can still be read: `Params.xml` and the mods come back, the run gives no result, the next run is refused while writes fail and also when they work again, recovery respects
  another owner's lock and later changes, puts back the kinds of value tried there (plain English text only), and only then is a run admitted again.
- `Test-OwnerConfigurationFixtureCleanup.ps1` passes its 49 checks.
- The same new test beside the previous scripts (`81f0376b3`), told to go on after a failed check, shows both faults: older values are written over newer ones after an entry that succeeds, fails or cannot
  make its copy, and the next run is not refused, neither while writes fail nor afterwards.
- The tests of the shared scripts still pass: `Test-UmmParamsProtection.ps1` (85 checks), the module settings (8,260), the Suggestion profile (14), the summoning profiles, and 142 domain tests of files that
  read the runner.

| Offline check in this pass (those in one row ran at the same time) | Seconds, measured |
| --- | --- |
| protection test, previous scripts, and the four tests of the shared scripts; the first two stopped at a mistake of the new test | 17.2 |
| protection test and previous scripts, three more times until the new test itself was right; one of them was wasted, because an edit had not been applied | 12.5 + 11.8 + 13.0 |
| protection test, complete, and once more after its line endings were put right | 10.8 + 10.0 |
| clean-up test, complete | 58.1 |
| domain tests of files that read the runner | 4.9 |

Together 138 s of the 600 s approved, before the required gate (5.9 s the last time). With the gate at `81f0376b3` the total of all rounds is about 2842 s. The result of the gate and of the ninth Codex look are in the text of PR #329.

**After the ninth look.** It confirmed those three corrections at `1f9f58f8f` and found two more faults (R9-F1, R9-F2). The owner asked for the work to go on until everything is fixed.

- *The check could be overtaken.* The runner looked for pending receipts before the profile held its lock. Another wrapper could back up `Params.xml` in between, give its short lease back and still have its receipt
  pending. The later check then refused the game start, but the mods had been swapped by then, and the other wrapper could have copied the swapped ones as the owner's. The question is now asked by the
  profile's own transaction, once it holds the lock and before it moves or writes anything; if it is refused, the lock is given back. The earlier check without the lock is gone. The question is asked again right
  before the copies are made, as before.
- *The records were not exact for every value.* The recovery read its files in the wrong text encoding, so settings with other than English characters could not be recovered. Texts were compared by the rules of a
  language, which take the two spellings of an accented letter for the same. An empty settings key was recorded in one form and read in another. Now files are read as they are written; copy, file and every later
  reading are compared by the hash of one text form, with names in the order of their characters; the receipt records the hash that was really read. Before the game starts, the copy is read back the way the
  recovery would read it. A value without such a form (half a character, a number wider than its kind, an unknown kind) refuses the run before anything is staged. The receipts of `Params.xml` are read in the
  right encoding too.
- The reader and writer that the summoning reviews use are unchanged: copies of theirs on disk depend on the order they were made in. The protection has its own.

What remains, besides the limits above: a value is what the registry functions of Windows return for it, so stray bytes behind a damaged text value are not seen. Selections without the protection do not look for
pending receipts, as in v0.0.221. On 2026-12-29 the game's real settings key held 57 binary values and 9 numbers, nothing that would be refused (kinds only were read, nothing written).

**Results on DATA**, 2026-12-29 from 23:13 local time, Windows PowerShell 5.1, no game running, other sessions at work (processor up to 85% busy):

- `Test-OwnerConfigurationProtection.ps1` passes 101 checks, 19 more than before. New: a second wrapper with a real lease leaves a real pending receipt in the gap, once for `Params.xml` and once for the settings alone.
  The run is refused, nothing has been moved or deployed, no game started, and the other receipt, its copy and the configuration are unchanged. Also new: the two spellings of one word while writing is refused, and
  its recovery; values and a name of the game's that must go; an empty key, after a pass and after a failure; refusal of values without an exact form. All settings in the test now include other than English
  characters, and the test compares by the bytes of names and values.
- The same test beside the previous scripts (`1f9f58f8f`), told to go on after a failed check: the mods are swapped in both cases of the second wrapper, the other spelling is taken for the recorded one, and the empty
  key and the second spelling of a name are not put back.
- `Test-OwnerConfigurationFixtureCleanup.ps1` passes its 49 checks.
- Tests of the shared scripts: `Test-UmmParamsProtection.ps1` (85), `Test-KingmakerCompatibilityProfile.ps1`, `Test-CompatibilityManifestRoundTrip.ps1`, `Test-Sprint22InstalledStack.ps1` (57),
  `Test-ExpandedSummoningRuntimeOrchestration.ps1` (311, needs `-ScriptRoot`), `Test-RuntimeScenarioPreflight.ps1` (1,205), `Test-SummonOverhaulOffAdmission.ps1`, the module settings (8,260), the Suggestion
  profile (14) and the summoning profiles pass, and 1,234 domain tests of files that read the runner.
- Not usable in this worktree, with the previous scripts just the same: `Test-CompatibilityCandidateReuse.ps1` (its fixture lacks a function) and `Test-SummonCleanup2ColdCurrentStack.ps1` (refuses the reference
  receipt). `Test-Sprint32SuggestionOverlay.ps1` needs a package and references and was not run.

| Offline check in this pass (those in one row ran at the same time) | Seconds, measured |
| --- | --- |
| protection test | 24.3 |
| previous scripts, with seven tests of shared scripts | 20.5 |
| previous scripts again, with six tests of shared scripts; the two unusable ones once more beside the previous scripts | 20.3 + about 4 |
| clean-up test, before the reader of the summoning reviews was put back | 214.2 |
| protection test on the final scripts, with four tests of shared scripts; orchestration test | 25.3 + 2.1 |
| clean-up test on the final scripts | 155.3 |
| domain tests of files that read the runner | 46.2 |

Together about 512 s, and about 3357 s for all rounds, before the required gate. The result of the gate and of the tenth Codex look are in the text of PR #329.

The protected list has the two Bodyguard runs, the two Brown-Fur runs and Nereid. Both Ifrit runs, Sylph and Acadamae are outside it, also with a new package.

## After merging v0.0.222

The owner asked for master to be merged into this branch, the conflicts to be resolved and the offline build and checks to be run. Master was `bfa1090a6`, with #327 (translated versions of Call of
the Wild and Favored Class) and #328 (Weapon Training (Firearms)). The merge is `cd17504c5`. Apart from the two files with conflicts it is exactly what git makes by itself:

- `CHANGELOG.md`: the unreleased notes of this branch stand above the entry of 0.0.222.
- `tools/LoaderCompatHarness/DeedLifecycleProbes.cs`, the end of a test: this branch releases only creatures that the test still owns, and master takes a creature that the engine has not added yet out of the
  engine's queue before it is disposed. Both are kept.

**One addition, `a4996ac76`.** The new module for Weapon Training (Firearms) read and checked the blueprint manifest once more after startup, which this branch had ended for all other modules (T11). It now uses
the shared one: the same library, folder and file. The feature, its identity and its rules are unchanged.

Both sides were also compared where git sees no conflict. All type and member names that the test harness looks up in the mod as text exist, except one that was already missing in v0.0.221. No test case and no
listed file of either side is lost: 3,538 cases in v0.0.221, 73 from this branch and 20 from v0.0.222 make the 3,631 registered now.

**Not carried over.** Runs and timings of the builds before the merge do not count for the merged mod; its own runs are those of `bt-fix-328`. v0.0.222 adds a hook on the game's weapon training rank and work at
startup, for which this branch has no measurement.

**Results on DATA**, 2026-12-30 from 23:42 local time, no game started, no package made:

| Offline check (those in one row ran at the same time) | Result | Seconds, measured |
| --- | --- | --- |
| build of the mod | passed | 30.5 |
| complete domain suite | 3,631 registered, 0 failed, 1 of them not applicable (symbolic links are not permitted here) | 179.8 |
| with it: complete test harness; contracts of the installed Call of the Wild and Favored Class; action bar repair (174); Mounted Combat contract (7 releases); safety of the test sessions (302); icon catalog | passed | at most 19.5 each |
| protection of the installed game's settings (101), `Params.xml` (85), Sprint 22 stack (57), summoning orchestration (311), OFF admission, compatibility profile, summoning profiles, module settings (8,260) | passed | 26.6 |
| runtime scenario preflight (1,205), compatibility manifest | passed, second attempt | 16 + 5 |
| clean-up test of the protection (49) | passed | 134.4 |
| repository wrapper for a development candidate, without a package | passed | 467 |

The preflight and the manifest test failed at the first attempt, because they were started wrongly: the preflight watches the `artifacts` folder, where another test was writing at that moment, and the manifest
test was given a wrong path. The release validator of v0.0.222 refuses this branch, as it must: it accepts only the released sources. A package of this branch is therefore a development candidate, as before.

The three script tests named above as not usable in this worktree were not run again.

## Cases

"Pass" is a result of exactly the build in the column head. **Only `bt-fix-328` is the mod as it is on this branch now.** The three others are from before v0.0.222 was merged; a pass there does not close a case.

- `bt-fix-327` was built from `d11cb3c0e`. Since then the mod has changed through the merge `cd17504c5` and `a4996ac76`.
- Offline column: the numbers of tests in each area were counted before the merge. On the merged mod the complete suite passed as a whole (3,631 registered, 0 failed, 1 not applicable); it was not counted again by area.
- Last column: what is open in the game for the mod as it is now. "Again" means that an older build passed it.
- Weapon Training (Firearms) and the registration of Toxicant / Gun Chemist came with v0.0.222 and are no case of this mission. They passed with `bt-fix-328` too.

<!-- cases -->
| Finding | Case | Offline, before the merge | In the game, `bt-fix-325` | In the game, `bt-fix-326` | In the game, `bt-fix-327` | In the game, `bt-fix-328` | Open now |
| --- | --- | --- | --- | --- | --- | --- | --- |
| X1 | No-field movement | black-tentacles 35 pass, with a lookup that fails and one that asks again | direct call only, 0.099 to 0.030 us; says nothing about mounted movement | not run | not run | pass with Mounted Combat 0.3.6: a mounted party without a grapple moves as ordered | none known |
| X1 | Shared turn | same 35; Mounted Combat members 7 of 7 releases | mounted-held passes with Mounted Combat 0.3.2 | partly: with Mounted Combat 0.3.6 a held mount stays put, the pair delays, and moves after a paid escape | pass with Mounted Combat 0.3.6: a held rider kept the free horse in place, 0.0 m in five scenes in turns and three in real time; afterwards its order went on | pass with Mounted Combat 0.3.6: a held rider, in turns and in real time; a held mount stays put, the pair delays, and moves after a paid escape | none known |
| X2 | Tick and cast checks | black-tentacles 35 pass; an ability edited in place is judged as it is now, both ways | boundaries and play pass | one paired scene passes with fields cast, broken off and renewed | pass: loading and a nested strike, each made legal and impossible in place; the refused order cost nothing, the allowed one a standard action | pass: loading and a nested strike, each made legal and impossible in place; play and boundaries, four launches each | none known |
| T1 | Bodyguard | bodyguard 31 pass | not run | pass, 29 checks, seven situations also as in play; with the feats off, 6 checks pass | not run | pass: 29 checks with the feats on, the module switched off in its panel, 6 checks after the restart | none known |
| T7 | Acadamae | acadamae 19 pass, with chains that never end, also behind a slot | timing only | pass with Call of the Wild, 20 checks | pass with Call of the Wild, 20 checks of ordinary prepared casting and its slots | pass with Call of the Wild, 20 checks | chains that never end are tested offline only |
| T8 | Brown-Fur | brown-fur 102 pass | combinations with Call of the Wild pass | pass with Call of the Wild: intent 9, sharing 7 checks | not run | pass with Call of the Wild: intent 9, sharing 7 checks, combinations | none known |
| T19 | Concealment | elemental 219 pass | not run | not run | not run | pass: Ifrit 12, Sylph 18 checks | none known |
| T20 | Auras | elemental 219 pass | not run | not run | not run | pass: advanced Ifrit, 14 checks | none known |
| T21 | Fascination and AI | elemental 219, expanded-summoning 743 pass | not run | not run | not run | pass: Nereid, 152 checks | none known |
| T2 | Weapon classification | firearm and marker tests pass | both reads agree on real shots, but the check used the same patch path | pass: 17 events and 6 shots with two pistols of one kind, also with a sword strike inside a shot; exact counts re-read from the record | pass: 17 events; shots and payment for (1,1), (1,0), (0,1), (1,1) and one sword strike inside a shot; nine cases of cartridges changed late | pass: 17 events; shots and payment for (1,1), (1,0), (0,1), (1,1) and one sword strike inside a shot; nine cases of cartridges changed late; the reload matrix | none known |
| T3 | Reach | summon-reach4 10 pass | timing only | not run | not run | pass with Proper Flanking 2 at the second run, 41 checks. The first run failed at one creature that the test had placed badly, see "Tests" | none known |
| T4 | Buff-sensitive hooks | dodge 26 pass, now by behaviour | timing only | not run | not run | pass: Dodge in play, 12 checks | none known |
| T5 | Full attacks | pistolero 14, dual-pistols 27 pass | reload matrix and dual pistols pass | not run | pass: Spellstrike, 27 trials and a full attack in turns; cartridge switch, nine cases | pass: Spellstrike, the reload matrix, cartridge switch with nine cases, dual pistols | none known |
| T6 | Inventory and reactions | full-attack-reload 6, lightning 8, snap-shot 4 pass | reload matrix passes; leaving an area not run | not run | not run | pass: reload matrix | leaving an area without another threat, only tested offline |
| T18 | Projectile and audio | muzzle 11, audio 12 pass | dual pistols pass; no sound change | not run | not run | pass: dual pistols at the second start; at the first the game hung before any mod loaded | none known; no sound was judged by ear |
| T23 | Idle services | mephit 3 pass | not run | not run | not run | no scenario of its own | only tested offline |
| T9 | Active field | pass tests 7: nested order, re-entry, leaving, unknown membership | play and boundaries pass | pass: a pass inside the damage checks each creature once | pass: a pass inside the damage checks each creature once, with creatures that stand still | pass: a pass inside the damage checks each creature once, with creatures that stand still; play and boundaries | leaving the field during the damage, only tested offline |
| T10 | Visible tentacles | black-tentacles 35 pass | play passes | not run | not run | pass: play, four launches | graphics card time was never measured |
| T11 | Registration | blueprints 11 pass, 1 not applicable here | starts and registers | starts and registers in every run | starts and registers in every run | starts and registers in all five launches, also in Chinese | none known |
| T22 | Favored Class options | trait 90, save 42, aid 12 pass | not run | not run | not run | pass: settings window opened twice, menus 8, host state 7, retraining 8 checks; traits withdrawn, returned and switched off, 38 checks | a failed publication that is rolled back, only tested offline |
| T16 | Menu | menu 33, cleric 20, cleanup 55 pass; a second or replaced popup is seen | publication passes | not run | not run | pass: publication 58 on and 58 off, menus 43, descriptions 21, gamepad 48 checks, all 120 and 110 entries without Races Unleashed and Tweak or Treat. Older test faults: see "Tests" | what the two checks that stop early would look at next: converted rows after the horse of the Feral Hunter, the elemental menu with a gamepad after a refused spell; menus at another interface size than 1920 x 1080, for which there is no test |
| T17 | Map spells | teleportation 146 pass, with dialogs, a changed device and a choice in the same frame | not run | not run | not run | pass: casting 54, interaction 44, gamepad 51 checks | none known |
| T12 | Asset import | summon-assets 8, icon 33 pass | loads in every session | loads in every run | loads in every run | loads in all five launches | none known |
| T13 | Wasp | wasp 8, strike-pose 5 pass, each measurement tied to its sting, other attacks ignored | not run | target part passes: let go at the end, new bones seen after 10 frames; no sting played | target part passes; no sting played | in turns pass, 11 checks. In real time a late second sting stops 0.71 to 0.84 m short; v0.0.222 does the same | two stings in one frame, only tested offline; the older fault |
| T14 | Gesture and rim | cleanup 55, rim 3 pass | not run | rim part passes: no colour passes on, also with one pooled effect | rim part passes | rim part passes; four mephits pass; crab and brachiosaurus attacks and the rim light look like those of v0.0.222 | the owner's look; the check of the brachiosaurus attack was not reached, only its pictures |
| T15 | Texture lifetime | giant 8, summon-assets 8 pass | not run | pass: 40 at once, past the deadline, across an area change. Retired while paused too, but the runner then lifted the pause: work during a pause is not shown | pass, also with a pause that lasted: the game was paused at each of 33 looks; it was not read between them | pass, also paused at each of 10 looks and across an area change; six giants look like those of v0.0.222 | the owner's look; no dismissed giant was photographed |
| T15 | Other graphics | summon-assets 8 pass | not run | not run | not run | pass: coats of the tiger and the cheetah, 16 checks with the mephits; they look like those of v0.0.222. Materials and textures of nine tinted or coated summons are all released after three rounds | the owner's look |
<!-- /cases -->

## Tests

<!-- offline -->
### Offline, on DATA, before v0.0.222 was merged

The results of the merged mod are in "After merging v0.0.222". Those below keep the commits named with them.

- Complete suite at `a3a48a4cf`: 3,608 registered, 3,606 passed, 0 failed, 2 not applicable (127 s). Not applicable: a
  symbolic link, which Windows does not permit here, and a check that needs the output of a filtered build.
- Loader-compatibility safety: 289 passed, 0 failed, all 138 required scenarios.
- Mounted Combat members, read from a local compile of `ab9016bff` (the mod itself last changed in `3d250e7fd`): 7 of 7 releases pass (0.2.22, 0.2.23, 0.2.30, 0.3.0, 0.3.1, 0.3.2, 0.3.6). They prove the
  binding, not the behaviour.
- Icon catalog check: pass. The test harness compiles against that same source.
- Focused validation of the second round took about 34 minutes: about 24 for its own runs (partly estimated) and 10 for the gates that each Codex review requires.
  That is about four more than the ordinary limit of 30. The last of these gates, after a change to this document only, ran the harness tests alone; the one before it,
  on the same source, ran 3,604 tests without a failure. No package was built and no game was started in it.
- After the third review only the harness tests ran: 15 at `508f3c37e`, 16 at `796a56d7e` (3,611 registered). All pass, and each new test fails when its correction is taken
  out. The complete suite has not run on these two commits; the mod is the same as in the complete run above.
- After the third Codex review, scripts only: `Test-OwnerConfigurationProtection.ps1` passed 49 checks and its clean-up test 31 at `3f65e5889`. It runs the real script in a temporary folder with a registry key of its own; the
  build checks, the deployment and the game are stand-ins. Covered: a normal end for all five runs, a failed run, `Params.xml`, settings or mods that cannot be put back, and refusals before
  staging. Each deliberate break of a rule is noticed. The module settings test passes again (8,260 checks), as do 142 domain tests of files that read this script, and
  `Test-UmmParamsProtection.ps1` (85). No run in the installed game has used the protection yet.
- Four other script tests of this area fail, in the same way as on v0.0.221, and were left alone: `Test-CompatibilityCandidateReuse`, `Test-Sprint22InstalledStack`,
  `Test-OptionalModCompatibilityObserver` and `Test-KingmakerCompatibilityProfileResolution` (needs a built package). `Test-KingmakerCompatibilityProfile` fails while any Kingmaker runs, as
  another session's did; without one in sight it passes.
<!-- /offline -->

### In the game, `bt-fix-325`, all on DATA

In the disposable game copy (Kingmaker 2.1.7b, Unity Mod Manager 0.31.1):

| Session | Result | Length |
| --- | --- | --- |
| `061847Z` work-cost-trial | pass; both event reads agree on real shots | 241 s |
| `062248Z` tabletop-s3-brown-fur-combinations | FAIL in the new test step (no such spellbook on that combination), not in the mod | 147 s |
| `062516Z` pistolero-reload-matrix | pass | 187 s |
| `062823Z` dual-pistols-production | pass | 139 s |
| `063126Z` tabletop-s3-brown-fur-combinations, step corrected in `2ca383fe4` | pass, three combinations | 165 s |
| `072404Z` black-tentacles-play | pass, 4 launches | 492 s |
| `073231Z` black-tentacles-boundaries | pass, 4 launches | 576 s |
| `081518Z` black-tentacles-mounted-held with Mounted Combat 0.3.2 | pass, 5 launches | 721 s |
| `095337Z` summoning-publication-boundary with Races Unleashed | pass, 4 launches | 261 s |
| `091938Z` to `093931Z` work-cost-trial, 3 each of v0.0.221 and `bt-fix-325` | pass, 6 launches | 235 to 240 s each |
| `094333Z` to `095106Z` tentacle-load-cost, 2 each | pass, 4 launches | 144 to 156 s each |

After each of these the transaction completed, the game settings were put back and the owner files were verified.

OLD LAPTOP: complete suite 3,577 passed, 1 failed, 2 not applicable (run 52464086353). The failed test looked for replaced source text; it now tests behaviour. The
game part of that run is `unknown`: no game was started. The laptop was not used again.

<!-- live -->
### In the game, `bt-fix-326`, all on DATA on 2026-12-29

| Run | What it checked | Result | Length |
| --- | --- | --- | --- |
| `20261229T114405Z` ownership-checks, disposable game copy | weapon of each attack event, a tentacle pass inside another, textures, strike targets, rim light | pass | 158 s |
| `20261229T114737Z` disposable-bodyguard-feats | 29 checks, seven of them on the path of ordinary play | pass | 142 s |
| `20261229T114957Z` disposable-bodyguard-feats-disabled | control with the feats off, 6 checks | pass | 138 s |
| `20261229T115223Z` disposable-acadamae-graduate, Call of the Wild | 20 checks | pass | 194 s |
| `20261229T115536Z` and `20261229T115704Z` disposable-brown-fur-player-intent and -share-targeting, Call of the Wild | 9 and 7 checks | pass | 279 s |
| `20261229T120952Z` black-tentacles-mounted-delay with Mounted Combat 0.3.6, disposable game copy | a held mount, delaying the turn, a second field, a paid escape and moving on | pass | 158 s |

The first and the last row ran in the disposable copy. The others ran in the installed game through `Invoke-KingmakerCompatibilityProfile.ps1`, which puts the installation back. Receipts:
`compat-20261229T114643Z-8fbf27623173`, `compat-20261229T114905Z-37b8cb869817`, `compat-20261229T115123Z-d1f67a6d6696`, `compat-20261229T115437Z-e009c6c3ac0c`, each
"Restored" and verified. All files of the installed mod had the same hashes after the last run as before the first.

**These runs did not leave everything as it was.** Found only later, by comparing the lists and settings of the game-copy runs before and after them; the count of game starts rose by five,
which are these five. This route did not cover the following then:

- The resolution of the installed game changed from 1920 x 1080 to 1920 x 1200. Why was not examined.
- `Params.xml` of Unity Mod Manager kept only the entries of the two mods that were staged (3,243 to 845 bytes). The lost entries of 15 mods say no more than "enabled, no hotkey", which
  should make no difference. An identical copy of the earlier file exists.
- `Log.txt` of Unity Mod Manager and two counters of the engine, as at every start.

The 95 saves, all mods and the other 62 settings are equal.

On 2026-12-29 at 16:23 UTC both were found as before, without anything done by this work: the resolution reads 1920 x 1080, and `Params.xml` has all its entries again and differs from the
earlier copy only in the time of the last update check. A Mounted Combat run of another session in the installed game came in between (reported by that session: the mod manager added the missing
entries at its start). This one look does not show who put them back, nor how they are later.

The pair of the last row: Tabletop DLL `175d8a72ab4d06de…`, Mounted Combat 0.3.6 DLL `bbf72e7097b6da15…` (MVID `43003765-1454-41ad-b25b-5bcdef6d2ec3`). In that scene
the mount was held, not the rider, so it does not show that a held rider keeps a free mount in place.

One look over 3,834 loaded materials took 1.3 ms (median of 20, highest 4.0 ms). It happens only for a moment after a giant has gone.

**Time.** The validation ceiling is 30 minutes in all. Building took 598 s and the runs 1,069 s, 28 minutes together; a first start of the runner failed during the build
and cost about 20 s. What is still open in the table did not fit, and no new budget was opened.
<!-- /live -->

### In the game, `bt-fix-327`, all on DATA on 2026-12-29

These results belong to the mod of `d11cb3c0e`, without v0.0.222.

One block of 30 minutes, approved by the owner. Kingmaker 2.1.7b. Four runs used the game copy with Unity Mod Manager 0.31.1; the Acadamae run used the installed game with
its own Unity Mod Manager 0.33.0.

| Run | What it checked | Result | Length |
| --- | --- | --- | --- |
| build, then the harness | the package once, from `d11cb3c0e` | done | 452 + 17 s |
| `20261229T150655Z` ownership-checks | pistols, a tentacle pass inside another, abilities edited in place, textures, strike targets, rim light; 4 steps | pass | 165 s |
| `20261229T151028Z` disposable-acadamae-graduate, Call of the Wild | 20 checks | pass | 151 s |
| `20261229T151211Z` black-tentacles-mounted-guard, Mounted Combat 0.3.6 | a held rider on a free horse, in turns and in real time; 2 launches | pass | 279 s |
| `20261229T151651Z` firearm-followup-cartridge-switch-candidate | nine cases with another cartridge chosen late | pass | 159 s |
| `20261229T151929Z` reporter-repairs-spellstrike-candidate | 27 trials and a full attack in turns | pass | 612 s |

No failure and no unknown result. No step reported a failed clean-up. The values are in `evidence/tabletop-performance/bt-fix-327-20261229.json`.

**Restoration.** Receipts: `evidence/tabletop-performance/bt-fix-327-receipts-20261229.json`.

- The four runs in the game copy: transaction completed, no recovery needed, game settings read back and equal to their backup, 95 owner saves and 1,070 files of the
  installation unchanged.
- The Acadamae run used the installed game. Its transaction is restored and verified: Mods folder, sound bank and the settings of Call of the Wild and of this mod. It checks neither
  the saves nor the game's own settings. The lists that the runs before and after it took show 95 equal saves and **one changed file: `Log.txt` of Unity Mod Manager**, 183,170 bytes before and
  205,877 after. The mod manager writes it anew at every start of the game. This route does not put it back, and there is no copy of the earlier one. No other listed file differs.
- The game's own settings in the registry, before and after that run: 64 of 66 values are equal. **Two differ:** the engine's count of game starts, one higher, and its session number.
  The engine writes both at every start. No setting that a player chooses changed. They were not put back.
- Checked once more later that day: all 1,057 files under `Mods` are as before the run.

**Identities.** The same file lists, for every run, each mod that was staged and that the game loaded, with version and full hash, the recipe and the command. For the Acadamae run the launch log shows
Call of the Wild active and its hooks beside the ones of this mod. Mounted Combat 0.3.6 in the mounted run; Call of the Wild 1.14.4c-2.1 in the Acadamae run; Call of the Wild, Races Unleashed 1.0.11, Tweak or Treat 1.1.0 and Favored Class 1.3.1 in the last two, and Weapon
Focus Plus 1.1.0 in the cartridge run.

**Time.** The clock ran from the start of the build. Every part includes its restoration.

| After | Seconds | Cumulative | Left of 1,800 |
| --- | --- | --- | --- |
| build | 452 | 452 | 1,348 |
| harness | 17 | 469 | 1,331 |
| ownership-checks | 165 | 635 | 1,165 |
| Acadamae Graduate | 151 | 786 | 1,014 |
| mounted-guard | 279 | 1,065 | 735 |
| cartridge-switch | 159 | 1,224 | 576 |
| Spellstrike | 612 | 1,836 | 36 over |

**The Spellstrike run should not have been started.** 576 s were left; it was planned with 300 s, although `docs/REPORTER-REPAIRS-HANDOFF.md` records 613 to 639 s for it. It was not cut
off, so that it could restore everything. Of the 36 s, about 7 were that restoration and 29 still the check. Ifrit, advanced Ifrit, Sylph and Nereid were not started.

Checks after the block, for the harness corrections and the required gates: 28 + 3.6 + 3.3 + 25 + 8.7 s, an **interim subtotal of about 1,905 s**, all measured. After it, until the fourth review:

| Part | Seconds | |
| --- | --- | --- |
| six required gates | 5.0 + 19.3 + 8.2 + 5.4 + 5.9 + 11.2 | measured |
| script tests, corrections after the third, fourth and fifth Codex look | 100 + 150 | estimated |
| script tests after the sixth look, once cut off and once complete, while another session used the whole processor | 171 + 221 | measured |

**Total before the fourth review: about 2,602 s (43 min 22 s)**, 2,352 measured and 250 estimated, about 800 s over the limit. No game was started and no package built after the block.
The seven Codex reviews took 741, 437, 344, 528, 430, 364 and 788 s; they are not part of this. The fourth review's own allowance is counted there.

### In the game, `bt-fix-328`, first four sessions, all on DATA on 2026-12-31

These results belong to the mod as it is on this branch now, with v0.0.222. One block of up to 300 minutes, approved by the owner. Kingmaker 2.1.7b, only the disposable game copy. The installed game was not
started and the laptop was not used.

| Session | What it checked | Result | Length |
| --- | --- | --- | --- |
| `20261231T053059Z` fighter-firearms-cotw, Unity Mod Manager 0.32.4, Call of the Wild | Weapon Training (Firearms): choice and ranks, bonuses, Gloves of Dueling, completed shots, ordnance; 5 steps | pass | 316 s |
| `20261231T053629Z` ownership-checks, 0.31.1 | pistols, a tentacle pass inside another, abilities edited in place, textures, strike targets, rim light; 4 steps | pass | 160 s |
| `20261231T053914Z` firearm-followup-cartridge-switch-candidate, 0.31.1 | Snap Shot, nine cases with another cartridge chosen late or kept | pass | 165 s |
| `20261231T054207Z` localized-compat-publication, 0.32.4, original Call of the Wild and Favored Class | registration of Toxicant / Gun Chemist, 54 cases each in English and in Chinese; 2 launches | pass | 297 s |

No failure, no unknown result, no failed clean-up, nothing repeated. The values are in `evidence/tabletop-performance/bt-fix-328-20261231.json`. Compared with older records:

- Fighter: ranks, both lists of choices, bonuses, all stages with the gloves, character sheets and the verdicts of all shot comparisons are those of the work on v0.0.222 in `docs/evidence/fighter-firearms/cases.json`.
- Pistols, the pass inside a pass, strike targets and rim light: as with `bt-fix-327`. All nine cartridge cases are equal to it in every recorded value.
- Registration: all 54 cases in both languages as in `docs/evidence/localized-compat/cases.json`. Unmodified files with the game in Chinese were used, not translated versions of the two mods.

**One difference, not in a result.** The ownership run drew about a quarter as many frames as with `bt-fix-327` in the same scenes (81 instead of 298 during one order), and one pass over the loaded materials took
4.2 ms instead of 1.1 ms (median of 20). The code of that pass is the same in both builds. This points to a slower machine at that time, not to the merge; another session was working on DATA too. It is no
measurement of the mod. The matched walk of the same day shows no slower mod in that scene: see "Timing".

**Restoration.** Receipts: `evidence/tabletop-performance/bt-fix-328-receipts-20261231.json`. All four transactions completed, no recovery was needed, and the game settings read back equal to their backup. 95 owner saves
and 1,070 listed files of the installation are unchanged; the lists before each session are the same. The same file has the identities of all mods, loaders and commands.

**Time**, from the start of the build, with everything in between:

| After | Seconds | Cumulative | Left of 18,000 |
| --- | --- | --- | --- |
| build (349 s); harness (15 s) and the safety checks of the sessions (302, 13 s) beside it | | 399 | 17,601 |
| fighter-firearms-cotw | 316 | 841 | 17,159 |
| ownership-checks | 160 | 1,015 | 16,985 |
| cartridge-switch | 165 | 1,185 | 16,815 |
| localized-compat-publication | 297 | 1,490 | 16,510 |

Pace against the earlier launches, without the overhead of the sessions: Fighter 284 s (before: 311), registration 140 s in English and 138 s in Chinese (193 and 178), ownership 141 s (138). Launch lengths are for
planning only; they do not measure the mod.

Before the first session two starts were refused before anything was acquired, both by mistakes in the preparation: two archives where the start script expected one, and `Info.json`, an unchanged file of the same
commit, missing beside the harness. The development filter selected 40 tests, all six terms at least two; none failed.

### In the game, `bt-fix-328`, the open cases, all on DATA on 2026-12-31

The owner asked for the matched timing and for the tests still needed. After the timing, the cases that only an older build had passed, or none, ran with the same package. Kingmaker 2.1.7b, Unity Mod Manager 0.31.1, only the
disposable game copy; the laptop was not used and the installed game was not started. Product scenarios are the mod's own tests, started in the game by their own request. Everything, failed launches too, is in
`evidence/tabletop-performance/bt-fix-328-open-cases-20261231.json`; the recipes are `sessions/performance-*.json` and `sessions/control-*.json`.

| Session | What it checked | Result |
| --- | --- | --- |
| `120231Z` | pistolero reload matrix | pass |
| `120606Z`, `151159Z` | dual pistols | the first launch hung before any mod was loaded; the second passed |
| `122146Z`, `163239Z`, `163536Z`, Mounted Combat 0.3.6 | Black Tentacles: held rider in turns and in real time; held mount, delay and paid escape; ordinary movement without a grapple | pass |
| `151522Z` | Ifrit 12, advanced Ifrit 14, Sylph 18, Nereid 152 checks | pass |
| `152151Z` | Bodyguard: 29 checks, switched off in its panel, 6 checks after a restart | pass |
| `152649Z`, `154028Z`, Call of the Wild and Proper Flanking 2 | reach of the summoned creatures | first run: the check of the Hezrou failed, and with it the two overall rows, see below; second run: all 41 pass |
| `154448Z`, `163817Z`, Call of the Wild | Acadamae 20, Brown-Fur intent 9, sharing 7, combinations | pass |
| `155147Z`, `160141Z` | Favored Class settings window, menus, host state, retraining; traits withdrawn, returned, switched off, foreign entries | pass |
| `160435Z` | map spells: casting 54, interaction 44, gamepad 51 checks | pass |
| `165700Z`, `170703Z` | Black Tentacles play and boundaries, four launches each | pass |
| `171822Z` | Spellstrike | pass |
| `172934Z` | registration of the summons, 58 checks each with the module on and off | pass |
| `161532Z`, `165020Z` | wasp in turns 11 checks; Dodge 12; wasp in real time; summon menu | turns and Dodge pass; the wasp in real time and the menu fail, see below |
| `181901Z` | summon menu without Races Unleashed and Tweak or Treat | pass, 120 and 110 entries |
| `182158Z` | summon menus 43, descriptions 21 checks; elemental menu with a gamepad | the first two pass; the third fails, see below |
| `182907Z`, `191721Z`, Call of the Wild and others | converted summon rows; the same menu with a gamepad, 48 checks | gamepad passes; the rows stop after 147 passed checks in both runs, see below |
| `183634Z` | pictures: six giants; nine summoned bodies; attacks of the crab and the brachiosaurus | giants pass; the other two fail in v0.0.222 too, see below |
| `192144Z` | pictures: coats of the tiger and the cheetah, rim light of four mephits, 16 checks | pass |
| `201620Z` | nine tinted or coated summons cast and removed three times: every material, texture and controller of theirs is gone afterwards, also after a failed attachment | pass |

**What failed, and whether this branch causes it.** The released v0.0.222 ran as a control with the same recipes.

- **Wasp in real time: not from this branch.** The second sting, an attack of opportunity, often does not reach its target on the screen: the stinger stops 0.71 to 0.84 m short in four of four launches, 0.25 m is allowed. v0.0.222 misses in the
  same way in three of four launches (0.60 to 0.72 m). In the fourth it met; there the second command started 0.95 s after the first, in all others 1.9 to 5.7 s after it. That an unfinished first strike helps is an explanation from the code, not measured.
  These are measurements of the picture only: the record does not say whether the second attack hit or what damage it did. It is an older fault of the picture and worth a change of its own.
- **Summon menu, 116 of 120 and 106 of 110 entries: not from this branch.** v0.0.222 gives the same numbers in both launches of the control `185902Z`. In `181901Z`, without Races Unleashed, all 120 and 110 are there. That run differs in two mods: Tweak or Treat was
  installed but did not load either, so the comparison alone does not say which of the two matters. The code points to Races Unleashed: the mod knows four spider rows that it shows only to its spider summoner, and the check counts all rows.
  Two earlier control launches (`162529Z`, `164316Z`) ended before the menu: Windows did not find `steam_api64.dll`. The file was unharmed; the cause is unknown.
- **Elemental menu with a gamepad: the check is out of date.** It looks for the word "exhausted" in the refusal of a spent spell. The sentence was reworded on 2026-12-17 (`c3a2235bb`) to "That prepared spell is no longer available". The refusal itself was right: nothing cast,
  nothing spent, the other source still offered. v0.0.222 fails at the same check (`192915Z`). What the check would have looked at afterwards was not reached.
- **Converted summon rows: not from this branch.** v0.0.222 stops at the same place with the same 147 checks passed (`193207Z`). The tooltip of the game's own Demoralize action was open, and the check accepts only tooltips that it opened itself. Presumably the pointer rested on the action bar;
  the rows after that one, the horse of the Feral Hunter, were not reached.
- **Attack of the crab, and three of nine bodies: not from this branch.** v0.0.222 fails in `184729Z` at the same checks for the same reasons. The attack check finds the crab's meshes different after an attack with the gesture switched off, although the recorded attack, its cost and the rules around it
  are as expected; this ends its run, so the brachiosaurus was not reached there. Two bodies (crab, stag beetle) did not walk at all, presumably for lack of room, and the brachiosaurus record is incomplete. The ordinary attacks of all nine bodies were photographed on both builds, the crab and the brachiosaurus included.
- **Reach, first run.** A Hezrou stood 1.55 m from its target, well within its reach, but on higher ground, and the game's own question also asks for a free line of sight. The test had placed it there after seven rejected places. That this was the reason is a deduction; the second
  run passed.

**Pictures.** The giants, the bodies, the attacks of the crab and the brachiosaurus, the coats of the tiger and the cheetah and the rim light of the dust, magma, ooze and steam mephits were compared side by side between v0.0.222 and `bt-fix-328`, by sample: the line-up, one of nine views of each body, the stills of the attacks, and coats and mephits standing and, for the coats, attacking. No difference in shape, colour or size was seen; moments and hits differ by chance. Whether they look right is for the owner to say.

**Restoration.** In every session all owner saves and the installation are unchanged and the game settings were put back. No recovery was needed.

## Timing

### The released v0.0.222 against `bt-fix-328`, 2026-12-31

Measured on DATA from 07:34 to 08:01, no other work on the machine (0.7 to 4.6% busy before each launch). Recipe `sessions/long-walk.json`, disposable game copy, Kingmaker 2.1.7b, Unity Mod Manager 0.31.1, 1280x720 without
a frame cap: six firearm users with the same eight buffs walk a fixed route; 30 s of warm-up, then 120 s without any other instrument. A fresh process each, in the order A B B A A B. All six launches are valid: every frame
sampled, the same buffs on every walker at both ends, the same scene, the same harness file. Values are the median and, in brackets, the lowest and highest of three launches; all of them are in
`evidence/tabletop-performance/timing-bt-fix-328-20261231.json`.

| | v0.0.222 | `bt-fix-328` | Reading |
| --- | --- | --- | --- |
| Pauses over 33 ms in 120 s | 3 [3..3] | 2 [2..2] | one fewer in every launch |
| Seconds between two pauses | 33.6 to 37.9 | 51.5 to 52.6 | no overlap |
| Longest frame, ms | 194 [192..201] | 206 [194..212] | a pause is not shorter |
| Growth of the managed heap, MB in 120 s | 273 [273..278] | 141 [139..142] | about half |
| Median frame, ms | 7.45 [7.32..7.46] | 7.32 [7.28..7.37] | ranges overlap |
| 95th percentile, ms | 8.99 [8.94..9.02] | 9.12 [8.85..9.17] | ranges overlap |
| 99th percentile, ms | 11.13 [10.97..11.23] | 11.13 [10.85..11.24] | equal |

Every frame over 33 ms was one of these pauses, and each had a memory collection in its own or the previous sample. The two sides differ only in the mod, so the slower growth of the heap comes from it, directly or through what it makes
the game do. The figure is a sum of increases between samples, not an allocation counter. How much rarer the pauses are in other scenes, with other mods or a larger party was not measured.

In this walk `bt-fix-328` is not slower than v0.0.222. The ownership run that drew fewer frames has other scenes and was not repeated on an idle machine; a busy machine remains the likely explanation for it, not a proven one.

A launch of v0.0.222 before these six (`122838Z`, 232 s, harness `9e84ba3c`) ended without figures: the harness could not write its own summary. That was a mistake in the harness (`062ac5670`); all six launches use the corrected one, and nothing of the first is used. Its transaction completed like the others: saves and installation unchanged, game settings read back equal to their backup.

### v0.0.221 against `bt-fix-325`, 2026-12-29

Measured on DATA on 2026-12-29, 04:19 to 04:53, for v0.0.221 and `bt-fix-325`, without the later corrections. Recipes, identities and the meaning of each
figure are in `evidence/tabletop-performance/README.md`; the 48 windows are in `windows-20261229.csv`. The two packages took turns, one fresh process each, with the
same harness, scene, fixed camera and 1280x720. Six firearm users stand, walk a fixed route and shoot at one target: an exploratory load, not a typical party.
Values are the median and, in brackets, the lowest and highest window.

| | v0.0.221 | `bt-fix-325` | Reading |
| --- | --- | --- | --- |
| Sum of hook durations, walking, ms per frame | 0.129 [0.123..0.132] | 0.073 [0.071..0.076] | 44% less |
| Sum of hook durations, fighting, ms per frame | 0.295 [0.281..0.360] | 0.170 [0.135..0.176] | 43% less |
| Frame, standing, median ms | 7.52 [7.17..7.73] | 7.28 [7.07..7.80] | within the spread |
| Frame, walking, median ms | 7.62 [7.22..8.16] | 7.52 [7.26..8.13] | within the spread |
| Frame, fighting, median ms | 7.62 [7.54..7.68] | 7.52 [7.44..7.58] | 0.1 ms; ranges touch |
| Longest frame, ms | 214 | 194 | not judged |
| Start to main menu, s (5 launches each) | 58.0 [57.7..58.3] | 56.8 [56.7..58.2] | ranges overlap |
| Positive heap changes of the whole game, sum of all windows | 959 MB | 449 MB | see below |

A sum of hook durations can count nested hooks twice. It is not the mod's whole processor use. All 484 hooks were watched in both builds, none was refused, and
the timers' own cost is included.

The heap figure is a sum of increases between samples, without the intervals that contain a collection. It is not an allocation counter and covers the whole
game, so it supports no statement about the mod's share or about short-lived memory.

| Slow frames, v0.0.221 to `bt-fix-325` | Measured time, s | Above 50 ms | Of these with a collection in the same sample | In the same or previous sample |
| --- | --- | --- | --- | --- |
| Standing | 72.0 to 72.4 | 0 to 3 | 0 to 2 | 0 to 3 |
| Walking | 189.7 to 187.6 | 5 to 2 | 5 to 2 | 5 to 2 |
| Fighting | 90.7 to 90.4 | 7 to 5 | 4 to 2 | 4 to 2 |
| Total | 352.5 to 350.4 | 12 to 10 | 9 to 6 | 9 to 7 |

Samples with a collection, over all frames: 9 to 7. Standing got worse in this small sample, walking and fighting better. With this few events that shows no
direction, and overlap does not show a cause.

Largest single changes, microseconds per frame: Acadamae 24.8 to 0.9, Brown-Fur share check 14.5 to 3.1, Dodge expiry 15.0 to 6.2 (all walking), firearm attack
orders 121 to 68 (fight). An attack bonus rule fell from 4.7 to 2.7 us per call; the armor class rule did not change (26.6 and 26.8 us). One hook became slower:
`SummonGiantRockMaximumRange`, 1.4 to 2.1 us per frame in a fight.

Black Tentacles, ms per frame (two launches each):

| Fields | v0.0.221 | `bt-fix-325` | `LateUpdate` alone |
| --- | --- | --- | --- |
| 0 | 0.010 | 0.008 | none |
| 1 | 1.088 | 0.986 | 0.911 to 0.876 |
| 3 | 2.700 | 2.442 | 2.404 to 2.261 |

The rules part fell by about 38%. `BlackTentaclesView.LateUpdate`, the pose and the hand-over of the mesh together, is about 90% of the cost and fell by 4 to 6%. That is
processor time. Graphics card time was not measured.

A direct call of the restraint question fell from 0.099 to 0.030 us. It does not include the movement hook of a mounted rider, so it does not show a saving there.

## Review

Before the draft, three independent reviews (firearms; startup, menus and assets; combat and spells) found one defect to fix: a Brown-Fur toggle stayed lit after its marker was
lost. It is repaired in `09ab72b25`, reviewed again, and confirmed in the game (`063126Z`).

## Risks and overlap

- `BlueprintBootstrap.cs` has one new authorized entry in the icon catalog check (T11).
- v0.0.222 is merged: #327 and #328 in the next entry are part of this branch now, and that entry is a record of the trial before.
<!-- overlap -->
- Other drafts, merged for trial with this branch on 2026-12-29 (`git merge-tree`, nothing taken over): #327 (`f7e7856e7`) and #328 (`5715c625a`) conflict only in
  the "Unreleased" part of `CHANGELOG.md`. #303 (`664ef57df`) merges without a conflict. #327 also changes `ToxicantGunChemistStack.cs`; both edits fit together.
  With all three merged at once, the mod compiles and the complete suite passes: 3,614 registered, 0 failed, 2 not applicable. The test harness compiles with #327 and
  #328, but **not with #303**: `SpellstrikeDeliveryProbe.cs` and `ReporterRepairsProbe.cs` both define `MagusToggle`. That already happens when #303 meets master
  without this branch. The merged results were not run in the game and are not part of this branch.
<!-- /overlap -->
- The last column of the case table lists what no run in the game has shown. Mods and settings other than those named under "Tests" were not tried.
- The protection for the installed game has been tested offline only: see "After the fourth review".
- Mounted Combat 0.3.6 is admitted for tests, pinned to its official release file. 0.3.5 stays refused.
- Pauses of about 190 to 220 ms remain. v0.0.221 has them too.
- Owner acceptance: merge and release approved on 2026-12-31. The open points are in `TABLETOP-PERFORMANCE-FOLLOW-UPS.md`.

## Rollback

Each group of commits was tried with `git revert --no-commit` in a throwaway worktree, newest first. The reverted trees were not built or tested.
This was done before the corrections and before v0.0.222 was merged. To take a finding back now, first take back its correction commits. T11 also needs `a4996ac76` taken back first.

Third round, newest first: the commit that adds `OwnerConfiguration.Common.ps1` (scripts only), `796a56d7e`, `508f3c37e` (harness and tests only).

Second round, newest first: `a3a48a4cf` (harness and tests only, comes off alone), `ab9016bff`, `2c4973c23`, `2f611d74a`, `3d250e7fd` and `006789945` (these five only together: a slip while committing put
the renaming of the row files into the last one, their new content into the fourth and their tests into the third), `b65f6363a`, `d532a5d1c` (harness), `751233487` (session), `e920f8556` (harness), `957c6c782`, `80c81ed26`, `7caf29d57`, `ddf2ee0c5`, `bf1f58479`. They come off in
this order without a conflict and leave the source of `555ce4d6b` (tried with `git merge-tree`, not built). Alone, only `751233487`,
`7caf29d57` and `ddf2ee0c5` come off; the others need the newer commits taken back first.

The nine correction commits of the first round come off without a conflict in this order (tried with `git merge-tree`, not built): `90747a89b`, `ad6012268`, `5ae12052b`, `f18364fae`,
`de5012ab1`, `c10c9c06b`, `996c308be`, `d560efec3`, `16baec282`. Alone, `16baec282`, `5ae12052b` and `f18364fae` conflict in lists of files or test cases, and
`f18364fae` also in `StirgeVisualTouch.cs` (take `90747a89b` back first).

For the first group of commits:

- Clean: T1, T6, T8, T12, T15, T16, T17, T18, T19 with T20, T23, T2 with T4, T11 with T22.
- Conflict only in lists of files or test cases (`.csproj`, `Program.cs`; keep the other findings' lines): T3, T9 with T10, T13, T14, T21, and T7 taken back
  together with T8.
- Conflict in code: X1 with X2 (`BlackTentaclesRuntime.cs`; take T9 and T10 back first) and T5 (`FirearmShotWithholding.cs`; `8c0eef2c8` builds on it and also
  changed the test harness).

Shared commits: `62822e9db` (T7, T8), `0a64d4476` (T2, T4), `a6a36de92` (T11, T22), `3cdea0505` (T19, T20), `0185aeb18` (X1, X2), `d0bcd143b` (T9, T10),
`8c0eef2c8` (T2, T5).

## Resume here

<!-- resume -->
0. Leave the resolution and `Params.xml` of the installed game alone: on 2026-12-29 at 16:23 UTC they read as before (see the runs of `bt-fix-326`); who put them back, and how they are now, is not known. Which script protects the resolution and `Params.xml`:
   the one at the head of this branch, and only for the two Bodyguard runs, the two Brown-Fur runs and Nereid. The one at `d11cb3c0e` protects nothing.
1. Done on 2026-12-31: the owner approved the merge and the release. All cases have run in the game with `bt-fix-328`, except the points in the last column of the case table. Its worktree `bt-fix-328` is kept at the commit it was built from.
2. Older points that this work found and did not change, each worth a change of its own: the wasp's late second sting in real time, and the tests that are out of date or placed badly (elemental menu with a gamepad, number of summon rows beside Races Unleashed,
   crab attack without gesture, crab and stag beetle without room to walk, reach on uneven ground).
3. A look by the owner at the pictures: crab and brachiosaurus attacks, giants, coats, rim light, wasp.
4. Timing of the released v0.0.222 against `bt-fix-328`: done on 2026-12-31, see "Timing". Another scene, other mods or a larger party would need a measurement of their own.
5. If the spell's cost matters: work on `BlackTentaclesView.LateUpdate`, 2.3 ms a frame with three fields.
<!-- /resume -->
