# Known issue S05-B: Reload Firearm said "Free" whatever it cost

31 December 2026, branch `codex/ki-s05b-reload-price-text`. Disposition: `FIXED`.

**For players:** the casting time in the description of Reload Firearm now shows what your reload costs, or *Unavailable* if nothing can be
reloaded. Only this text changes.

## Scope

- Base: `master` at `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222), still current at the check before handoff.
- Other open PRs, checked at intake and again before handoff (31 December 2026, 17:36), all drafts: #303 (`664ef57df`), #329 (`4ac9ac9a1`),
  #331 (`2f49abfd6`), #332 (`fba749676`), #333 (`3080939da`), #334 (`d0e4610db`), #335 (`848e0c7b8`), #336 (`e7bf4e0de`), #337 (`9160270ea`).
- Shared with them are the project file and `DeedLifecycleProbes.cs` (registration lines). #329 also changes the attack preview, whose word
  *Unavailable* is used here. None of them changes the casting-time text.
- Changed: `Reloading/ReloadCastingTimeText.cs` (new), one sentence of the Gun Chemist guide, a probe and a session file.

## Cause and change

The game prints the ability's fixed action, *Free*, on the character sheet. On the action bar it fell back to the same word while no reload was
possible, and it left out that a reload takes a full round. The line now shows the price the game would charge at that moment.

## Proof

DATA (Windows 10), session `reload-price-text`, in a disposable copy of the game with only this mod, loader 0.31.1. Each case opened the game's own
description window from the character sheet and from the action bar.

| Case | Released 0.0.222: sheet / action bar | Repaired: both | The ordered reload then took |
|---|---|---|---|
| Pistol | Free / Standard | Standard action | Standard action |
| Musket | Free / Standard | Full round | Standard action, as a full-round command |
| Pistol, Rapid Reload | Free / Move | Move action | Move action |
| Pistol, Rapid Reload, paper cartridge | Free / Free | Free action | No standard action, see Limits |
| Loaded pistol | Free / Free | Unavailable | - |
| No ammunition | Free / Free | Unavailable | - |
| Two loaded pistols | Free / Free | Unavailable | - |
| One of two pistols empty, no hand free | Free / Free | Unavailable | - |
| The same with Gun Twirling and Quick Draw | not run | Free action | No standard action, see Limits |

- Released, run `20261231T211324Z` (package `8c575edd…`): fail. Repaired, run `20261231T222900Z` (package `655da158…`, DLL `a79ededa…`): pass.
- The repaired package was made from `d5da9edad`. The mod's source files have not changed since.
- In each payable case the hand that would be loaded shows the same price in its own **Next reload** line, and exactly one load was spent.
- The price stays visible while an earlier action still runs down.
- Another ability (Deadeye) keeps the game's own line.
- Two earlier runs of the repaired package failed because of the test and are kept in the evidence: `20261231T211549Z` and `20261231T221534Z`. The texts
  were right in both. The test had expected that a free action takes no time in a real-time fight, and in the first run its two-pistol cases
  lacked an expected text.
- Restoration after every session, observed: the owner's saves and mod installation are unchanged, and the registry settings, including the
  resolution, have the same hash. The sessions used a disposable copy, not the installation you play.
- All values: `evidence/known-issues/s05-b-reload-price-text.json`.

## Limits

- In a real-time fight the game itself lets every free action take three seconds of the move action. Only in turns is it free of charge. That is
  the game's rule, on the released version as well, and stays.
- Prices, eligibility and all other abilities are unchanged. A view without a character keeps the game's text.
- The comparison was made in English and in a real-time fight. The words are the game's own action names and this mod's existing *Unavailable*.
- Rollback: revert this branch. Nothing is saved.
