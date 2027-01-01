# Known issue S02-A: weapon in hand after leaving a saved form

1 January 2027, branch `codex/ki-s02a-saved-form-weapon`. Disposition: `EXTERNAL` (the base game).

**For players:** if you load a save that was made while a character was in another form, that character comes out of the form with empty hands
and attacks unarmed. The game does this without this mod as well. Switch to another weapon set and back, and the weapon is in hand again.
*Use Off-Hand Pistol* may have to be switched on again after that. This branch changes no gameplay.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223), merged into this branch; intake was at `bfa1090a6` (v0.0.222).
- **Excluded**, and left alone: #303 (Eldritch Archer Ranged Spellstrike) and #331 (CMI Supplement). Open pull requests, checked at intake and again on 1 January 2027, 08:46
  (all drafts; `master` unchanged at `2b7528ee5`): #303 (`664ef57df`), #331 (`6cbb4ec00`), #332 (`fba749676`), #333 (`3080939da`), #334 (`302c69a37`),
  #335 (`d1e2ee1c5`), #336 (`396b45f2c`), #337 (`3a674eddf`), #338 (`ffc9a392a`), #339 (`231374760`), #341 (`d9d8d7d99`), #342 (`393deb3e3`),
  #343 (`27d0d4379`), #344 (`fa1ddca94`). Shared files: `Invoke-LoaderCompatSession.ps1` (#331, #341) and `HarnessRunner.cs` (#303, #341), other lines of them.
- Changed: a probe that uses only the game's own types, a session option that leaves this mod out of the game copy, and two session files.

## Cause

The earlier evidence pointed at the game but was always taken with this mod installed. The new pair of sessions runs the same steps without
and with the mod. Three party members with an ordinary longsword take one of the game's own forms and leave it by expiry, by dispelling and by
direct removal. A fourth never changes form.

| When the form ends | Own weapon slots | Next attack, without the mod | Next attack, with the mod |
|---|---|---|---|
| Without a save | Active | Not ordered | Not ordered |
| After saving and playing on | Active | Own longsword, 1d8 | Own longsword, 1d8 |
| After loading that save | **Inactive** | **Empty hand, 1d3** | **Empty hand, 1d3** |
| The fourth character, always | Active | Own longsword, 1d8 | Own longsword, 1d8 |
| After switching weapon sets and back | Active again | Longsword in hand | Longsword in hand |

All 56 recorded states and attacks are the same with and without the mod. The three ways to leave the form gave the same result. The slots are already inactive right after loading, while the form still lasts. The
sword itself is still in its slot, and nothing is lost or doubled: the party has four longswords throughout.

## Proof

Two launches each: the first forms, saves and plays on; the second is a new game process that loads that save. Disposable game copies, Windows 10.

| Session | Machine and run | Loader | Result |
|---|---|---|---|
| `saved-form-longsword-game-only`, without the mod | DATA, `20270101T134055Z` | 0.31.1 | pass, 130 s and 115 s |
| `saved-form-longsword-alone`, with the mod (0.0.222) | Old laptop, 53066174826 | 0.32.4 | pass, 161 s and 143 s |
| Without the mod, earlier | Old laptop, 53064368295 | 0.32.4 | **fail**: in the first launch the fourth character never reached the enemy; the second passed |
| Without the mod, repeated | Old laptop, 53086969362 | 0.32.4 | **fail**: the first launch passed; the second game froze at its start and gave no result |

- The two incomplete runs agree with the other two in everything that they recorded. After the first one the test got a place of its own for each attacker.
  The freeze came before any test step; its cause is unknown.
- Three older runs on DATA also failed on the test and are not used. Two of them were meant to run without the mod but had it loaded, so the session now
  fails in that case.
- The session with the mod used 0.0.222 and was not repeated on 0.0.223. The session without the mod decides the cause, and that one has no version of the mod in it.

- Without the mod, the game reported only the test mod as active, and the session fails if this mod is loaded anyway.
- The characters, the enemy and the form's caster are made for the test. The form is the game's own, one that brings its own warhammer. The form that runs out does so on the
  game's clock; the two others are ended by the game's own dispel and removal calls.
- The test mods were rebuilt from the committed source: byte for byte the same on DATA; the laptop has a newer compiler, and decompiled only the lines listed in the evidence differ.
- Restoration after every session, observed: the saves and mod installation of the machine are unchanged and its registry settings have the same
  hash.
- All values: [evidence](../evidence/known-issues/s02-a-saved-form-weapon.json). Wide gate (`-Filter .`): 0 failures; the count is in the controller's record.

## Limits

- Tested with one of the game's forms and a one-handed longsword. Firearms in a saved form keep the workaround above.
- S02-B, a repair in this mod, only opens if the two sessions differ. They do not.
- Rollback: revert this branch. Nothing is saved.
