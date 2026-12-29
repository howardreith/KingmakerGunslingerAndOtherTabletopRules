# Other builds of Call of the Wild and Favored Class

**Status:** in review, not released. Mission: [missions/LOCALIZED-COMPATIBILITY-MISSION.md](missions/LOCALIZED-COMPATIBILITY-MISSION.md).

A player with translated copies of Call of the Wild 1.14.4c and Favored Class 1.3.1 sent log lines in which this mod refuses both
files. Up to 0.0.221 four features each accepted one exact file, so a translated or rebuilt DLL counted as unknown even when its
code was the same. That is what the source of 0.0.221 says; the player's files are not here, so their game was not reproduced.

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

**First, the running mod.** Each of the two mods must be loaded exactly once, switched on, started without an error, and its file
must be readable. No other installed mod, whatever its name, may own the same assembly. `Compatibility/LiveProvider.cs` answers
that for all four decisions, for the original files too. A mod that is installed and has not started yet is waited for, up to 60
updates of the game. Then the feature is refused for good. Every other refusal is final at once.

The rewards, Mostly Human and the combined archetype share one count of these looks. The combined archetype looks after the others,
with what they left over. So it does not give up while they still wait, and it does not wait again after they gave up. The action
bar and the Rage check do not use Favored Class. Each waits for Call of the Wild by itself, for the same number of updates. While a
mod has not started, a look only reads the mod manager's list. It inspects nothing in the files.

**Then its code.** `Compatibility/ResolvedMethodText.cs` writes what a loaded method does, with names in place of the numbers a compiler
assigns: members, branch targets and compiler-made closures. Two builds of the same source give the same text. Every string
counts, except at a few named places that only show text to the player. `Compatibility/ProviderContract.cs` holds the digests
of 84 reviewed methods in 13 named requirements. They were taken from the original files and are part of this mod; nothing is
learned from the file being judged.

- **The method must really be used.** Where Call of the Wild or Favored Class hooks the game, the reviewed method must be the one
  that Harmony runs, once, for its own mod, in the right role and order (`Compatibility/EffectiveHook.cs`).
- **The finished objects count too.** Favored Class must work on the game's current library, with its own classes and menus in it.
  The last object that its loading makes must be the library's own under its known identity; every feature needs that. What only
  the rewards read declines only the rewards when it is missing, doubled or cannot be read.
- **Refusals** name the requirement, for example `Core.load`, and the build. They are written once, as a warning, and never
  contain a path on the player's computer. A missing optional mod is only information.
- **Registered is not repaired.** Another mod may change the action bar prefix after our correction. The correction then steps
  aside but stays registered with Harmony. `CotwSpontaneousSlotCompatibility.Registered` says whether it is on the prefix now, and
  `Repair` whether it works: only `effective` means repaired. It also asks whether the game still runs that prefix. The log says once
  when the repair stops being applied and once when it is applied again, each with the build and the reason.
- **There is no switch** to trust an unknown build, and no list of accepted translations.
- **Limits.** A build whose code was changed is refused for the features that use that code, even if the change is harmless.
  Display text can only differ at the reviewed places.

## Rage

The status looks at the finished Rage in the game, not at the file. It checks the native components, the game's rage powers with
what each step asks and how it gives the power (at the start, each round and at the end), the four other rages that Call of the
Wild lets count as Rage, and that Controlled Rage runs the same actions. A second step that gives, repeats or removes one of
these powers is a conflict. The layout is the one the original pair has in the game: Call of
the Wild rewrites the game's own steps so that a rage can be shared with allies. Powers that Call of the Wild adds are not judged.

## Evidence

All game checks ran on DATA in the disposable copy of the game, none on the laptop. "Rebuilt" means a file that we rebuilt from
the installed mod: new hash, new internal numbering and compiler names, some display text replaced by Chinese, same behavior.

The decisive rows are in [evidence/localized-compat](evidence/localized-compat): `sessions.json` lists every session in order,
failed ones too, with the exact files, the module ids that the running game reported, times and whether the machine was restored;
`cases.json` holds the rows behind the tables below, with the game build and the settings of both mods; `offline.json` holds the
probes outside the game. `extract.py` copied them from the sessions' own records.

### Pairs of files

| Favored Class | Call of the Wild | Rewards | Toxicant / Gun Chemist | Urban Barbarian status | Action bar | Checked in |
| --- | --- | --- | --- | --- | --- | --- |
| original | original | on (exact file) | offered | supported | repaired | game and offline |
| rebuilt | rebuilt | on (same behavior) | offered | supported | repaired | game and offline |
| original | rebuilt | on (same behavior) | offered | supported | repaired | game and offline |
| rebuilt | original | on (same behavior) | offered | supported | repaired | game and offline |
| **reported Chinese files** | **either** | **not run** | **not run** | **not run** | **not run** | **nobody here has them** |

Each session names the pair it expects before the game starts, and the files that the game loaded are compared with it. A run
that names the wrong pair fails; that was tried.

### Files with one thing changed on purpose

| Change | Rewards | Mostly Human | Toxicant / Gun Chemist | Urban Barbarian status | Action bar |
| --- | --- | --- | --- | --- | --- |
| Favored Class race check reversed | off, `PrerequisiteRace.Check` | off | offered | supported | repaired |
| Favored Class combination rule changed | on | on | off, `canCombineArchetypes` | supported | repaired |
| Favored Class menu identity changed; Call of the Wild itself then rejects it and Favored Class stops halfway through loading | off, `Core.load` | off, unfinished host | off, unfinished host | supported | repaired |
| Call of the Wild rank check, slot helper and Rage check changed, callers unchanged | off, `PrerequisiteFeatureFullRank.Check` | on | offered | not verified; Urban Barbarian works | left alone |
| Call of the Wild with the action bar fault already corrected | on | on | offered | supported | left alone, `already-correct` |
| The same, with the slot helper changed too | on | on | offered | supported | left alone, `unverified-conversion` |

### One live object changed at a time

41 cases in the running game, with the original and with the rebuilt pair: a mod that is off, not started, installed twice or also
owned by a second mod; a missing, moved, doubled or re-owned hook; a stale or missing library; another object in place of the last
one that Favored Class makes; a replaced class, menu, row or shared bonus; a reward table that cannot be read or has a malformed
key; and eight changes to Rage. Each gave the refusal it should, for the features it concerns, and everything was put back. A mod
that failed to start, or whose file cannot be read, was tested outside the game.

### A mod that starts late

Five starts of the game with the original pair, in which the mod manager reported a mod as not started when this mod first looked.
The test held that back at the game's library load, after the mod had really started. The later steps are this mod's own.

| Start | Looks | Rewards published | Combined archetype | Favored Class's own class tables |
| --- | --- | --- | --- | --- |
| Favored Class at the last look | 61 | once | registered once, one row | unchanged |
| Call of the Wild five looks late | 6 | once | registered once, one row | unchanged |
| Favored Class three looks late, Call of the Wild 40 | 41 | once | registered once, one row | unchanged |
| Favored Class never | 61, then final | not | not offered, same reason | unchanged |
| Favored Class also owned by a second mod | 1 | not | not offered, same reason | unchanged |

The combined archetype added one look and its registration one more, in every start. After the decisions, nobody looked at Favored
Class again over 200 more frames, and no callback was left. A test outside the game runs the same waiting code of both on the same
updates in both orders, also with a start just after the last look, which nobody uses any more.

### Cases

| Case | Result | What was seen |
| --- | --- | --- |
| A01 Reported refusals | **PARTIAL**, offline | The reported hashes were put into the new decision code: without evidence about the code, both reported reasons appear in the reported order. The old version was not run with such files, and the four features' refusals in it are read from its source |
| A02, A03 Same or changed behavior | PASS | 11 file pairs offline against the real files, the four pairs and six changed files in the game, and the 41 live cases above |
| A04 Rewards | PASS | With the original and the rebuilt pair: a Gunslinger's grit, no double choice, Mostly Human scope. The Undine Monk's reward after each of six investments: exactly one of the two choices can be taken and one rank is committed; the defence against grapples rises by 1 every time, the Stunning Fist uses stay the same after the second and rise by 1 after the third. The check says PASS only when every one of these was measured: with no bonus menu for the Monk, made on purpose, it fails and shows what is missing |
| A05 Saves | PASS | Rewards saved with the original pair, loaded with a refused file (ranks kept, bonus 0) and with a rebuilt pair (each bonus once). The separate path for missing mods is unchanged and covered by the domain suite only |
| A06 Combined archetype | PASS | Rebuilt pair. One combined entry in creation and retraining, a cancelled creation leaves nothing. Twenty levels with every rank right; two choices of poison at 6. At level 8 with Intelligence 18 both pools hold 12: a poison touch spends 1 poison and no ordnance, an infused shot 1 ordnance and no poison. Saves, retraining, and the Gunslinger module off and on |
| A07 Independent decisions | PASS | The tables above. Interrupted registration and conflicting claims: 54 cases in the game with each pair, each leaving nothing behind, with the hooks of the other mods as they were |
| A08 Translated names | PASS | The same registration cases in an English and in a Chinese game. A short Chinese name and description are accepted; the same text on a conflicting identity, no text, or one member's own text are refused. The creator shows the entry in both languages. This mod's own text is English in both |
| A09 Rage | PASS | The finished Rage passes with all four pairs. 32 powers, one by one, in ordinary and in Controlled Rage: each is present during both and gone after both. A number that changes was measured for 3 of them, and it is the same in both rages; for the others only their presence was seen. Urban Barbarian in play passes |
| A10, A11, A12 Action bar repair | PASS, offline | The real installer against the original, a rebuilt, two corrected and six altered files, another game build, a mod loaded twice and an unreadable file. `offline.json` has for each the command, the files that were loaded, and the change as measured in the loaded file without this mod's help. Asked twice before Call of the Wild has started, it installs once and leaves nothing waiting |
| A12 Later conflict | PASS, offline | With the original and the rebuilt file, twice in a row: repaired; another mod changes the prefix, the repair is reported as inactive and no corrected read is left; the change goes, the repair is in effect again with exactly one transpiler, and the old reason is gone. One report of each in the log, also over further rebuilds. With the correction taken off, or the prefix taken off the game's method, the repair is reported as not in effect. Before and after, an eligible conversion gives the right spell, source, spellbook and caster, and no spell slot is spent |
| A10 Refresh without conversions | PASS, in the game | A real sorcerer's slot whose spell converts into nothing, refreshed five times: 0 options each time, no exception. This does not show that a conversion works |
| A10 Eligible conversion | PASS, in the game | The same slot once the character may convert the spell: one option with the right spell, source, spellbook and caster, three times; no spell slot spent; 0 options once the right is taken away. The right was given by the test through the game's own spellbook list |
| A13 Action bar by hand | **PARTIAL** | The slot was called directly. No controller, no mouse or keyboard, no change of page or party member |
| A14 Reported files | **NOT RUN** | They are not here. The checks above say nothing about them |

- **Builds.** Three candidates. The elemental reward was seen with the last one, commit `2ce3bd85b`; that change only concerns the check
  itself. The pairs, the changed files, the late start and the registration were seen with commit `f836cfb68`. The creator pictures, the levels, pools and saves of the combined archetype,
  the rage powers, the saved rewards and the wrongly declared pair were seen with commit `539a3763d` and not run again. What those
  test did not change. The decisions and the registration that run before it did, and those were checked again as above. `sessions.json` names the commit of every session. Sessions of earlier candidates are listed as
  superseded and support nothing in the tables.
- **Failed sessions** are in the list with their reasons. Two faults were in the product during this
  work: one wrong row of the expected Rage, and a request check that kept two of the checks from starting with a rebuilt pair. The
  others were faults of the tests, one crash of the game before this mod loaded, and one launch that stayed in the game's own
  configuration window. Two sessions fail on purpose: one names the wrong pair, and one has
  no bonus menu for the Monk.
- **Older checks.** Two of the product's own checks (Mostly Human and rage inventory) also failed on the released 0.0.221 with
  the original files. They asked for more than the feature promises and were narrowed.

## Testing another build

`Invoke-LoaderCompatSession.ps1 -ControlledProviderRoot <folder>` puts rebuilt mods into the disposable copy of the game. The
folder holds `Mods/<name>` for every mod of the session and `controlled-providers.json` with the hashes. The files are made on
this machine from the installed mods, never taken from elsewhere, and stay outside this repository. The script refuses the folder
if anything differs from the installed mods apart from the listed DLLs. It exists only for development candidates: the runner
for a released version has no such option, which is why 0.0.221 was not run with rebuilt files.

`scripts/Test-ProviderContracts.ps1` and `scripts/Test-CotwSpontaneousSlotCompatibility.ps1` ask the same questions without
the game.

## Three different things

- **The reported Chinese files: not checked.** Nobody here has them, so whether they qualify is unknown. The first start with
  them writes the answer for each feature to the log.
- **Rebuilt files: checked.** We made them from the installed mods. They show that a new hash with the same behavior is accepted.
- **The game in Chinese: checked** for the registration and the creator, with the original and the rebuilt files. That is the
  game's own language setting and says nothing about translated mods.

## Not checked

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
