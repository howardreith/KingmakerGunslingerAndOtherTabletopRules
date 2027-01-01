# Known issue S05-B: Reload Firearm said "Free" whatever it cost

1 January 2027, branch `codex/ki-s05b-reload-price-text`. Disposition: `FIXED`. Corrected after review round 1.

**For players:** the casting time in the description of Reload Firearm now shows what your reload costs, or *Unavailable* if nothing can be
reloaded. In a turn-based fight, a reload you can no longer pay for this turn reads, for example, *Standard action · Unavailable*. Only this
text changes.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223), merged into this branch; intake was at `bfa1090a6` (v0.0.222).
- Other open PRs, checked at intake and again before handoff (1 January 2027, 08:18, `master` unchanged at `2b7528ee5`), all drafts: #303 (`664ef57df`), #331 (`6cbb4ec00`), #332 (`fba749676`),
  #333 (`3080939da`), #334 (`302c69a37`), #335 (`d1e2ee1c5`), #336 (`396b45f2c`), #337 (`3a674eddf`), #338 (`ffc9a392a`), #341 (`d9d8d7d99`), #342 (`393deb3e3`),
  #343 (`1c4a0f3a3`), #344 (`fa1ddca94`). **Excluded**, and left alone: #303 and #331.
- Shared with them, each adding its own lines: the harness's list of scripts (`DeedLifecycleProbes.cs`: #303, #331, #336, #342, #343, #344), the two project
  files (#331, #332, #335, #336, #341, #342) and the domain suite's list (`Program.cs`: #331, #332, #334, #341, #342). None of them changes the casting-time text.
- Changed: `Reloading/ReloadCastingTimeText.cs` and `Reloading/ReloadTurnBudgetPolicy.cs` (both new), a domain test, one sentence of the Gun
  Chemist guide, a probe and a session file.

## Cause and change

The game prints the ability's fixed action, *Free*, on the character sheet. On the action bar it fell back to the same word while no reload was
possible, and it left out that a reload takes a full round. The line now shows the price the game would charge at that moment.

Whether the character can still pay follows the game's own rule for the action-bar button (`MechanicActionBarSlot.CanUseByActionType`): only in
the character's own turn, and only with that action left. In real time the price stands alone, because there an order waits for a running action.

## Proof

Both runs on DATA (Windows 10), session `reload-price-text`, in a disposable copy of the game with only this mod, loader 0.31.1. The test reads
the text through the real controls: the tooltip of the action-bar button, and the tooltip and description window of the entry on the character sheet.
On the action bar the game offers no description window. Then it clicks that same button and follows the command the click created, with that command's own action type, full-round mark and pistol.

| Version | Run | Package | Result |
|---|---|---|---|
| Released 0.0.223 | `20270101T131301Z` | `a621840a…`, DLL `87b5de45…` | **Fails**, 279 s, in every case where the texts below differ |
| This change | `20270101T130743Z` | `914cc681…`, DLL `c8e1fd6f…` | **Pass**, 290 s |

- The package was made from `e369e6b74`. Later commits change the test mod, the documents and the evidence, not the mod.
- Five earlier runs of this round failed because of the test and are listed in the evidence: it looked for a description window that the action bar does
  not have, did not wait for the character's turn, and let the game end the turn by itself. That last one is an option of the game; the test
  switches it off for the fight and puts it back.
- The four runs of round 1 are kept there as well.

### Real time

| Case | Released: sheet / button | Repaired: sheet / button | What the click ordered |
|---|---|---|---|
| Pistol | Free action / Standard action | Standard action / Standard action | Standard action |
| Pistol, another action still runs | - / Standard action | - / Standard action | Standard action |
| Musket | Free action / Standard action | Full round / Full round | Standard action, full round |
| Loaded pistol | Free action / Free action | Unavailable / Unavailable | No command |
| No ammunition | Free action / Free action | Unavailable / Unavailable | No command |
| Two loaded pistols | - / Free action | - / Unavailable | No command |
| Off hand empty | Free action / Free action | Unavailable / Unavailable | No command |
| Main hand empty | - / Free action | - / Unavailable | No command |
| Main hand empty, Gun Twirling | - / Standard action | - / Standard action | Standard action |
| Off hand empty, Gun Twirling | Free action / Standard action | Standard action / Standard action | Standard action |
| Pistol, Rapid Reload | Free action / Move action | Move action / Move action | Move action |
| Main hand empty, Rapid Reload | - / Move action | - / Move action | Move action |
| Off hand empty, Rapid Reload | - / Move action | - / Move action | Move action |
| Main hand wrecked, off hand empty | - / Move action | - / Move action | Move action |
| Off hand wrecked, main hand empty | - / Move action | - / Move action | Move action |
| Pistol, paper cartridge | Free action / Free action | Free action / Free action | Free action |
| Main hand empty, paper cartridge | - / Free action | - / Free action | Free action |
| Off hand empty, paper cartridge | - / Free action | - / Free action | Free action |
| Both hands empty, paper cartridge | - / Free action | - / Free action | Free action |

A dash means that the sheet was not read in that case. With two pistols the price is the one of the hand that is loaded, and the loaded hand was the
expected one each time.

### Real turns

| Case | Actions left | Released | Repaired | What the click ordered |
|---|---|---|---|---|
| Pistol, fresh turn | All | Standard action | Standard action | Standard action |
| Pistol, action spent | Move, free | Standard action | Standard action · Unavailable | No command, the button is off |
| Pistol, Rapid Reload, move action left | Move, free | Move action | Move action | Move action |
| Pistol, Rapid Reload, both spent | Free | Move action | Move action · Unavailable | No command, the button is off |
| Pistol, Rapid Reload, paper cartridge, both spent | Free | Free action | Free action | Free action, no other action spent |
| Musket, fresh turn | All | Standard action | Full round | Standard action, full round; no move action left |
| Musket, action spent | Free | Standard action | Full round · Unavailable | No command, the button is off |

- Each payable case compares the shown price with the action type of the executed command, its full-round mark and the ammunition it used.
- **A wrong price would be noticed:** five copies of the record, altered by the test, were all refused: a move action shown as free, a free
  order beside a shown move action, a move order that took nothing, a standard action shown as a full round, and the other hand's pistol. The released
  version's own musket, shown as a standard action and ordered as a full round, was refused too.
- Another ability (Deadeye) keeps the game's own line.
- The case list and its expectations were rewritten after the change, so these baseline and candidate runs both came after it. The first
  comparison, in round 1, was also recorded after the change was committed. That deviates from the mission, which asks for the baseline first.
- Set up by the test: the character and their levels, feats, pistols and ammunition, and the opponent. The texts, the click, the command and the
  actions spent are the game's.
- The test mod was rebuilt from the committed source and is byte for byte the one that ran. The receipt is in the evidence file.
- Restoration after every session, observed: the owner's saves and mod installation are unchanged, and the registry settings, including the
  resolution, have the same hash. The sessions used a disposable copy, not the installation you play.
- All values: `evidence/known-issues/s05-b-reload-price-text.json`.
- Domain test `reload-price.actions-left` covers the rule for the actions left. Wide gate (`-Filter .`): 0 failures; the count is in the controller's record.

## Two hands with different prices

Two ordinary pistols that can both be reloaded always cost the same. The price follows from the pistol's base action, which is the same for both
(`FirearmDefinition.ValidateReloadAction`), and from Rapid Reload and the chosen ammunition, which belong to the character and not to a hand
(`ReloadTestMusketRuntime.EvaluateContext`); only early pistols can be used as a pair (`ExactEquippedFirearmResolver.TryResolveDualEarlyPistols`).
Compared instead: each hand empty in turn at the same price, and an empty pistol beside a wrecked one.

The line *Next reload* of a hand is a forecast: it also shows a price for a loaded pistol.

## Limits

- In a real-time fight the game itself lets every free action take three seconds of the move action. Only in turns is it free of charge. That is
  the game's rule, on the released version as well, and stays.
- Prices, eligibility and all other abilities are unchanged. A view without a character keeps the game's text.
- The comparison was made in English. The words are the game's own action names and this mod's existing *Unavailable*.
- Rollback: revert this branch. Nothing is saved.
