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

@@EVIDENCE@@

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
