# Other builds of Call of the Wild and Favored Class

**Status:** in review, not released. Mission: [missions/LOCALIZED-COMPATIBILITY-MISSION.md](missions/LOCALIZED-COMPATIBILITY-MISSION.md).

A player with a translated copy of Call of the Wild 1.14.4c and Favored Class 1.3.1 lost four features. Up to 0.0.221 each of
them accepted one exact file, so a translated or rebuilt DLL counted as unknown even when its code was the same.

## The four decisions

Each is taken on its own. A problem with one no longer turns off the others.

| Feature | What must be right in another build |
| --- | --- |
| Favored class rewards | Favored Class's race and rank checks, its bonus builders and its loading code, and the finished menus in the game |
| Mostly Human for Favored Class | Its race check only |
| Toxicant / Gun Chemist | Its list of combinations, its compatibility rule and its hook, and the finished Alchemist rows |
| Urban Barbarian status | The finished Rage in the game, and Call of the Wild's own Rage check. This is a status text only; Urban Barbarian always works |
| Action bar repair | The one faulty prefix, and what it calls |

The original pair of files is recognized by its hash as before and takes the same path as before. For any other file, a new
hash proves nothing in either direction: the code decides.

## How a build is judged

`Compatibility/ResolvedMethodText.cs` writes what a loaded method does, with names in place of the numbers a compiler
assigns: members, branch targets and compiler-made closures. Two builds of the same source give the same text. Every string
counts, except at a few named places that only show text to the player. `Compatibility/ProviderContract.cs` holds the digests
of 84 reviewed methods in 13 named requirements. They were taken from the original files and are part of this mod; nothing is
learned from the file being judged.

- **Refusals** name the requirement, for example `Core.load`, and the build. They are written once, as a warning, and never
  contain a path on the player's computer. A missing optional mod is only information.
- **There is no switch** to trust an unknown build, and no list of accepted translations.
- **Limits.** A build whose code was changed is refused for the features that use that code, even if the change is harmless.
  Display text can only differ at the reviewed places.

## Rage

The status looks at the finished Rage in the game, not at the file. It checks the native components, the game's eleven rage
powers with what each step asks, the powers that ending Rage takes away again, the four other rages that Call of the Wild lets
count as Rage, and that Controlled Rage runs the same actions. The layout is the one the original pair has in the game: Call of
the Wild rewrites the game's own steps so that a rage can be shared with allies. Powers that Call of the Wild adds are not judged.

## Evidence

All game checks ran on DATA in the disposable copy of the game, none on the laptop. "Rebuilt" means a file that we rebuilt from
the installed mod: new hash, new internal numbering and compiler names, some display text replaced by Chinese, same behavior.

The decisive rows are in [evidence/localized-compat](evidence/localized-compat): `sessions.json` lists every session in order,
failed ones too, with the exact files, times and whether the machine was restored; `cases.json` holds the rows behind the
tables below; `offline.json` holds the probes outside the game. `extract.py` copied them from the sessions' own records.

### Pairs of files

| Favored Class | Call of the Wild | Rewards | Toxicant / Gun Chemist | Urban Barbarian status | Action bar | Checked in |
| --- | --- | --- | --- | --- | --- | --- |
| original | original | on (exact file) | offered | supported | repaired | game and offline |
| rebuilt | rebuilt | on (same behavior) | offered | supported | repaired | game and offline |
| original | rebuilt | on (same behavior) | offered | supported | repaired | game and offline |
| rebuilt | original | on (same behavior) | offered | supported | repaired | game and offline |
| **reported Chinese files** | **either** | **not run** | **not run** | **not run** | **not run** | **nobody here has them** |

### Files with one thing changed on purpose

| Change | Rewards | Mostly Human | Toxicant / Gun Chemist | Urban Barbarian status | Action bar |
| --- | --- | --- | --- | --- | --- |
| Favored Class race check reversed | off, `PrerequisiteRace.Check` | off | offered | supported | repaired |
| Favored Class combination rule changed | on | on | off, `canCombineArchetypes` | supported | repaired |
| Favored Class menu identity changed; Call of the Wild itself then rejects it and Favored Class stops halfway through loading | off, `Core.load` | off, unfinished host | off, unfinished host | supported | repaired |
| Call of the Wild rank check, slot helper and Rage check changed, callers unchanged | off, `PrerequisiteFeatureFullRank.Check` | on | offered | not verified; Urban Barbarian works | left alone |
| Call of the Wild with the action bar fault already corrected | on | on | offered | supported | left alone, `already-correct` |

### Cases

| Case | Result | What was seen |
| --- | --- | --- |
| A01 Reported refusals | PASS, offline | The hashes from the report: without evidence about the code, both reported reasons still appear, in the reported order. The log lines are reproduced, not the reporter's game |
| A02, A03 Same or changed behavior | PASS, offline | 16 of 16 probes against the real files, and the domain suite. The game asked the same questions again in every session above |
| A04 Rewards | PASS | A Gunslinger's grit and an elemental reward over its fractional steps, no double choice, Mostly Human scope |
| A05 Saves | PASS | Rewards saved with the original pair, loaded with a refused file (ranks kept, bonus 0) and with a rebuilt pair (each bonus once). The separate path for missing mods is unchanged and covered by the domain suite only |
| A06 Combined archetype | PASS | Rebuilt pair. One combined entry in creation and retraining, a cancelled creation leaves nothing. Twenty levels with every rank right; two choices of poison at 6; at level 8 with Intelligence 18 two separate pools of 12, and coating a weapon spends only one poison. The same after a cold load, away and back by retraining, and after switching the Gunslinger module off and on |
| A07 Independent decisions | PASS | The table above, with an unfinished host in the game. Interrupted publication and conflicting claims: 48 cases in the game with the original and the rebuilt pair, each leaving nothing behind |
| A08 Translated names | PASS | In the game, a complete entry with another name is used once and one without a name is refused. Short translated names, and the same text on a conflicting identity: domain suite |
| A09 Rage | PASS | The finished Rage passes all 12 checks with all four pairs. 32 powers, one by one, in ordinary and in Controlled Rage: each works during both and ends with both, with the same change (Beast Totem: +2 AC in both). Urban Barbarian in play passes 15 checks. Rage absent, a wrong condition, duplicates and ambiguity: domain suite |
| A10, A11, A12 Action bar slot | PASS, offline | The real installer against original, rebuilt, corrected and altered files. In the game, one real sorcerer's slot refreshed five times without an exception |
| A13 Action bar by hand | **PARTIAL** | The slot was called directly. No controller, no mouse or keyboard, no change of page or party member |
| A14 Reported files | **NOT RUN** | They are not here. The checks above say nothing about them |

- **Builds.** The game checks used the candidates of commits `d8b5db809` and `59c8d492c`. The product source is the same in
  both and has not changed since. The test code of every passed session is in this branch and compiles to the harness file
  named in `sessions.json`. The rage power test and the last corrections were committed after they ran.
- **Failed sessions.** One launch crashed in the game's own `UnityPlayer.dll` while the remote desktop reconnected; it was
  repeated once. The other failures were faults of the tests, named in `sessions.json`. Two changed
  files at first did more than intended: Call of the Wild itself rejects a changed identity and stops Favored Class halfway.
  One session now expects that, and the other uses a different change.
- **Older checks.** Two of the product's own checks (Mostly Human and rage inventory) also failed on the released 0.0.221 with
  the original files. They asked for more than the feature promises and were narrowed.

## Testing another build

`Invoke-LoaderCompatSession.ps1 -ControlledProviderRoot <folder>` puts rebuilt mods into the disposable copy of the game. The
folder holds `Mods/<name>` for every mod of the session and `controlled-providers.json` with the hashes. The files are made on
this machine from the installed mods, never taken from elsewhere, and stay outside this repository.

`scripts/Test-ProviderContracts.ps1` and `scripts/Test-CotwSpontaneousSlotCompatibility.ps1` ask the same questions without
the game.

## Not checked

- **The reported Chinese files.** Nobody here has them, so whether they qualify is unknown. The first start with them writes
  the answer for each feature to the log.
- **A controller.** The action bar's spontaneous spell slot was used directly in the game, not with a gamepad.

## Draft reply to the reporter (not sent)

> Thank you, the log lines were very useful. The mod accepted only one exact file of Favored Class and of Call of the Wild, so
> your Chinese versions were refused even if only the text differs. The next version checks what the code does instead, and it
> decides about each feature separately.
>
> I don't have your two files, so I can't promise yet that they will pass. Could you send me privately:
> 1. a link to the page where you downloaded the Chinese versions,
> 2. your settings for Call of the Wild and Favored Class,
> 3. the part of the log from starting the game to the main menu?
>
> Please don't send the DLL files or a save. If a feature stays off with the new version, the log now names the reason; that
> line would help most.
