# Known issue S02-A: weapon in hand after leaving a saved form

1 January 2027, branch `codex/ki-s02a-saved-form-weapon`. Disposition: `EXTERNAL` (the base game).

**For players:** if you load a save that was made while a character was in another form, that character comes out of the form with empty hands
and attacks unarmed. The game does this without this mod as well. Switch to another weapon set and back, and the weapon is in hand again.
*Use Off-Hand Pistol* has to be switched on again after that, as after any change of weapon sets. This branch changes no gameplay.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223), merged into this branch; intake was at `bfa1090a6` (v0.0.222).
- **Excluded**, and left alone: #303 (Eldritch Archer Ranged Spellstrike) and #331 (CMI Supplement).
- **Ownership at intake** (31 December 2026, `master` at `bfa1090a6`): the open drafts were #303, #329 and #331. #329 (performance) has landed since, as
  v0.0.223. It changed two files of this branch: one accepted version number in
  `Invoke-LoaderCompatSession.ps1`, and some lines of `Test-LoaderCompatSafety.ps1`. Both changes are merged here, and neither concerns weapons or forms.
- **Ownership at handoff** (1 January 2027, 23:59, `master` at `2b7528ee5`): the open drafts of others were #303 (`664ef57df`), #331 (`f494b4a9a`), #341 (`ed3ec0500`), #349 (`7416204a1`, Broken
  penalties for early firearms), #350 (`6c89e3fb9`, starting firearm choice), #351 to #353 (`7ac18dae5`, `181a2a196`, `3bf2910d3`, double-barreled firearms), #354 (`af082c09d`, range increments and Deadeye) and #355 (`ef83a1dd7`, Signature Deed); the drafts of this mission were #332 to #339, #342 to #345, #347 and #348.
  Shared files, all of them test tools: `HarnessRunner.cs` with #303 and #341; `Invoke-LoaderCompatSession.ps1`, `LoaderCompat.Common.ps1` and
  `Test-LoaderCompatSafety.ps1` with #331 and #341. #341 (Stolen Lands Fixes)
  concerns that mod's load order, Daze and options; its code and documents do not touch forms or weapon slots.
- Changed: a probe that uses only the game's own types, a session option that leaves this mod out of the game copy, its offline tests, and two session files. No gameplay.

## Cause

Two sessions run the same steps, without this mod and with it, on the same machine, with the same build of the mod and the same test mod. Three characters with an
ordinary longsword take one of the game's own forms. One leaves it when it expires, one by a dispel, one by direct removal. A fourth never changes form.

| | Own weapon slots while the form lasts | In hand in the same frame in which the form ends, and until the attack | Next attack | After switching weapon sets and back |
|---|---|---|---|---|
| Never saved | Active | Own longsword | Own longsword, 1d8 | Own longsword |
| Saved, then played on | Active | Own longsword | Own longsword, 1d8 | Own longsword |
| Saved, then loaded | **Inactive** | **Empty hand** | **Empty hand, 1d3** | Own longsword again |
| The fourth character, in all three cases | Active | Own longsword | Own longsword, 1d8 | Own longsword |

This holds without the mod and with it, and for all three ways to leave the form. Dispel and removal were read in the same frame and three frames later, expiry in the frame in which it was seen.
The slots are already inactive right after loading. In a loaded form the form's own weapon, a masterwork warhammer, also lacks its +1 on attack; that too is the same without the mod.

**What differs with the mod.** Of 108 readings, 44 are equal in every field. The other 64 differ in exactly two entries: the mod gives every character, the unchanged one
included, its feature for the alignment of summoned creatures and the toggle that belongs to it, switched off (`KMG_ExpandedSummoning_AlignmentMode_Feature`, `KMG_ExpandedSummoning_FiendishMode_Toggle`).
Slots, weapons, named modifiers, buffs, abilities and the other toggles are the same. The 12 attacks are the same as well: weapon, attack bonus, damage dice. Unit IDs and object numbers differ
between any two games and were left out of the comparison.

**What only this mod can lose.** These characters carry nothing of this mod. Its own weapon bonuses and *Use Off-Hand Pistol* depend on the weapon in hand, so they are off for as long as
the hand is empty. A third session shows it with this mod's own content (`weapon-bonus-saved-form-alone`, DATA `20270102T005855Z`, pass, 101 and 106 s, same test mod,
package and starting save; it records and does not judge). After loading, when the form ends, the maneuver bonus of the heirloom katana and the heirloom spear, the +2 of Wayfarer's Oath
and the +1 AC of Falling Petal are gone, and *Use Off-Hand Pistol* is no longer offered. In the game that wrote that save and simply played on, without loading it, all of them are there. This control has no game that never saved; only the longsword sessions have one. After switching weapon sets and back
all bonuses return at full value. The pistol option is then offered again but switched off; in the game that played on, the same switch of weapon sets turns it off as well.
So no bonus is lost for good, and the cause is the same empty hand.

The sword never leaves its own slot. The test marks each sword before the save, and after the load the same mark is in the same slot, once. Only the slot is switched off.

## Proof

Three launches each: the first forms, saves and plays on; the second is a new game process that loads that save; the third starts again and never saves.

| Session | Run on DATA | Result |
|---|---|---|
| `saved-form-longsword-game-only`, without the mod | `20270101T174935Z` | pass: 163, 122 and 139 s |
| `saved-form-longsword-alone`, with the mod | `20270101T175709Z` | pass: 177, 170 and 173 s |

Both ran one after the other with the same test mod (`bacb159d…`), package (`309211c9…`, built from `6984736b8`), starting save and loader 0.31.1. Without the mod, the game reported only the test mod as active.
The test mod was rebuilt from the committed source and is byte for byte the one that ran.

- The dispel has a bonus of 100 so that its check cannot fail. It shows what a successful dispel does, not how likely one is.
- The game gives an item no lasting identity. The mark is the time at which the item was obtained, which the game saves with it; the test sets a different one for each sword. Object
  numbers in the evidence hold within one game process only.
- The characters, the enemy and the caster of the form are made for the test. The form is the game's own and brings its own warhammer. The attacks are real
  orders; the sets are switched with the game's own setting.

**How the three sessions on DATA were started** (folders shortened; the package is the development build of `6984736b8` for the purpose `ki-s02a-saved-form`):

```
scripts/Build-Local.ps1 -DevelopmentPurpose ki-s02a-saved-form -DevelopmentTestFilter firearm -ReferenceBundleDir <references> -LoaderReferenceDir <loader references>
scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile sessions/<session>.json -LoaderProfile umm-0.31.1
  -CandidateZip <that package> -CandidateDevelopmentPurpose ki-s02a-saved-form -HarnessDir <the built test mod, bacb159d…>
```

The purpose is part of the package's admission: the runner refuses a development package without the one it was built for. The fixture folder and the launch timeout (900 s) were the defaults.

**Leaving the mod out.** With `withoutProduct`, a save must never be loaded without a mod that it needs. So before anything is acquired:

- `withoutProduct` has to be `true` or `false`; anything else is refused. With `true`, the session may name no other mods and no product scenario, and may use only steps that use the game's own types.
- The game gets no other argument than a language. It takes the last request that it is given, so a second one could have named another save.
- No step may be one that is expected to fail. The test mod reports such a step as done, so a save that timed out would look finished.
- No two saves may have the same label, also not in another case: Windows does not tell `KMGFORM1` from `kmgform1` in a file name.
- A starting save has to be listed with its SHA-256. The one listed save, `KMCS_AFTER_NORMAL_012_MODONLY.zks`, contains none of the 8,035 identifiers in the mod's manifest.

While the session runs:

- A launch passes only if the test mod was the one active mod. Any other mod, or a missing report, fails it.
- A save that the session wrote is loaded only if its writer is confirmed: that launch had no problem, only the test mod was active, its own report says that the save was completed
  and names no failure, expected or not, and the file is still the same by SHA-256. The label has to match exactly. A later launch that was to write the same label in any case takes the
  earlier confirmation away, even if it is not confirmed itself. Otherwise the next launch does not start, even if the file is there.

52 named offline checks cover this, among them a confirmed writer followed by an unconfirmed one whose label differs only in case, and a fresh file with a passed report whose save had timed out as expected. The check of the writer was also given the records of four real runs on DATA. It releases the save of the two that ran without the mod and
withholds the save of the two in which the mod had been loaded by mistake (`20261231T205003Z`, `20261231T221027Z`); those two readers would not start any more. With the final runner the session without the mod was run once more on the old laptop (job 53244765758, `20270102T045155Z`): pass, 123 s, 114 s, 119 s; its second launch loaded the save of the first, whose writer was confirmed.
In round 2, before these checks, the three sessions above passed with the language as their only argument, and every one of their launches reported the right mods. The option takes the mod out of the disposable game copy and never touches an existing player save.

**Earlier runs, kept as they were.** None of them decides anything above.

| Session | Machine and run | Package offered | Result | Why |
|---|---|---|---|---|
| without the mod | DATA `20261231T205003Z` | 0.0.222 | fail, 152 and 142 s | The enemy was never added to the area. This mod was loaded although it should not have been. |
| with the mod | DATA `20261231T205521Z` | 0.0.222 | fail, 158 and 151 s | The same enemy fault |
| without the mod | DATA `20261231T221027Z` | 0.0.222 | fail, 143 and 131 s | A character made no attack. This mod was loaded although it should not have been. |
| without the mod | laptop, 53064368295 | 0.0.222 | fail, 154 and 117 s | One attacker never reached the enemy; the second launch passed |
| with the mod | laptop, 53066174826 | 0.0.222 | pass, 161 and 143 s | |
| without the mod | laptop, 53086969362 | 0.0.223, built from `a2078b545` | fail, 901 s in the second launch | The first launch passed; the second game froze at its start, before any test step. Cause unknown. |
| without the mod | DATA `20270101T134055Z` | 0.0.223, built from `a2078b545` | pass, 130 and 115 s | |

"Package offered" is the package that the session admitted. A session without the mod leaves it out of the game; where that failed, the last column says so. The four runs with 0.0.222 or 0.0.223 from
`e7d1a7953` and `a2078b545` used development builds (purpose `laptop-test` on the laptop, `ki-s02a-saved-form` on DATA); the three DATA runs of 31 December used the local build of the release 0.0.222. The laptop runs were submitted
with `kmtest submit "Tabletop Game Copy" <commit> <session>`; its runner builds the package and the test mod from that commit.

After each of them the registry settings, the player's saves and the installed mods of the machine were as before. Since the two runs with the mod loaded by mistake, a session fails if that happens.

- All values: [evidence](../evidence/known-issues/s02-a-saved-form-weapon.json). Wide gate (`-Filter .`): 0 failures; the count is in the controller's record.

## Limits

- Tested with one of the game's forms and a one-handed longsword. Firearms in a saved form keep the workaround above.
- S02-B, a repair in this mod, only opens if this mod causes a difference in the weapon, the slots or the attack. It causes none.
- Rollback: revert this branch. Nothing is saved.
