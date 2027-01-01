# Known issue S01-B: the Paper Cartridge full-attack test judged an order that never started

31 December 2026, branch `codex/ki-s01b-paper-cartridge-attack`. Disposition: `TEST_FIXED`.

Players are not affected. Only tests change; no gameplay changes.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223), merged into this branch; intake was at `bfa1090a6` (v0.0.222).
- Other open PRs, checked at intake and again before handoff (31 December 2026, 21:35), all drafts: #303 (`664ef57df`), #331 (`7af94fca6`),
  #332 (`fba749676`), #333 (`3080939da`), #334 (`5c9d3dca9`), #335 (`d1e2ee1c5`), #336 (`94993e0d7`), #337 (`3a674eddf`), #338 (`9b469f109`),
  #339 (`2690b8bf7`) and #341 (`d9d8d7d99`). Shared with them are only
  registration lines: `RuntimeTestRunner.cs` (#332) and `DeedLifecycleProbes.cs` (#303, #331, #336, #339).
- Changed: the guarded scenario `disposable-paper-cartridge-full-attack`, a new game-copy probe and two session files.

## Cause and change

The scenario built an attack order by hand, never started it, and expected two reloads. Since automatic reloads are bound to their order, the
game refuses such an order, and rightly so.

| | Before | Now |
|---|---|---|
| Order that never starts | Had to reload twice | Has to be refused, with nothing loaded or spent |
| Auto-use off, no cartridges | Had to end the attack | Must not even ask for a reload |
| Successful reloads | Never seen on a real order | One full-attack order that the engine runs: fire, reload, fire, reload, fire |

## Proof

| Session `paper-cartridge-full-attack` | Machine, run | The guarded scenario | The real order |
|---|---|---|---|
| Released 0.0.222 with its own scenario | DATA, `20261231T204600Z` | **Fails**: expects two reloads, sees none | See below |
| This branch on v0.0.223 (`2e4d807d5`) | DATA, `20270101T023103Z` | 5 of 5 | Pass, six cases |
| This branch on v0.0.222 (`8ef035be5`) | Old laptop, run 53049236013 | 5 of 5 | Pass, six cases |
| First version, turn-based mode on | Old laptop, run 52984629072 | Fails | **Fails**: the order never starts |

For run 53049236013 the runner itself says `unknown`, because GitHub refused the upload; the verdict `pass` was recovered from the laptop.

The real order, in real time, with one early pistol, a free hand, Rapid Reload, ten paper cartridges and loose powder and balls beside them:

| Case | Shots | Reloads in between | Cartridges | Why it ends |
|---|---|---|---|---|
| Ten cartridges | 3 | 2 | 10 to 8 | All three planned attacks are done |
| Auto-use switched off | 1 | 0 | 10 to 10 | No reload is asked for |
| One cartridge | 2 | 1 | 1 to 0 | No cartridge left; the loose powder and balls are not used |
| The second shot misfires | 2 | 1 | 10 to 9 | The pistol is broken |
| The first shot kills the enemy | 1 | 0 | 10 to 10 | No target left |
| The player cancels after the first shot | 1 | 0 | 10 to 10 | The order is interrupted |

On released 0.0.222 the first five of these cases had the same result. In the sixth the first version of the test cancelled too late, so three
shots were fired; the test now cancels right after the first shot.

- Every shot came from the same pistol and hand at the same target. Every reload was free, used the free hand and belonged to the order. Powder
  and balls stayed at five.
- **The broken input fails:** on the laptop, whose game has turn-based mode on, the same live test was first started without switching that mode
  off. The order never started, and the test failed (run 52984629072, step timeout) instead of passing. It now chooses real time itself.
- The attack rolls are set by the test (19, and a 1 for the misfire). The character, the pistol and the enemy are made for the test. The order,
  shots, reloads and misfire are the game's and the mod's own.
- The test mod was rebuilt from the committed source and is byte for byte the one that ran on DATA. The receipt is in the evidence file. For the
  laptop, which compiles it itself, only the recorded hash is known.
- Restoration after every session, observed: the saves and mod installation of the machine are unchanged and its registry settings have the same
  hash. The sessions used a disposable copy of the game.
- All values: [evidence](../evidence/known-issues/s01-b-paper-cartridge-attack.json).
- Wide gate (`-Filter .`): 0 failures; the count is in the controller's record.

## Limits

- Turn-based fights were not compared here.
- The reload timing and pauses belong to #329, which is released in v0.0.223; the live order was run on that version.
- Rollback: revert this branch. Nothing is saved.
