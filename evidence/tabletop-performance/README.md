# Timing evidence of 2026-12-29

All measured on DATA in the disposable game copy: Kingmaker 2.1.7b, Unity Mod Manager 0.31.1, 1280x720, fixed camera. Raw logs stay in the lab.
These results belong to the two packages below and to no later build.

| | v0.0.221 | `bt-fix-325` |
| --- | --- | --- |
| Commit | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` | `0abd1df95873e8561a25b8b14699e8a495fa3132` |
| Package SHA-256 | `804449a182f48b623ce90f54869a9a9f237c4b34081f391091e285ed9a2a3f85` | `2e34badc7411af6f6dfd0f6417a8417863b26859a83c3b5bd07c2d5a01000781` |
| DLL SHA-256 | `9bdb33ce58c320e0246d282248b4d7d0ac6e174750d33ec95067dfca191a6df8` | `62667a16e9cc92f34cd9662c17f9ed8fef0a7ca18a74c758cc66c22b2b914d69` |
| DLL MVID | `ca4543e5-b4db-477f-b984-a864b76e4d35` | `b28e29e0-15f2-4b5b-8daf-73a91b85d040` |

Harness DLL in all ten launches: SHA-256 `ce8f815b525c4518206644dd83b661c56237902710bbeca874be31fd41444c72`, built from the sources at `2ca383fe4`.

## Files

- `windows-20261229.csv`: 48 windows (6 launches of 8), written by `scripts/compatibility/loader-compat/Read-WorkCostWindows.py`. Use this one for slow frames.
  That script reads only these old files (three columns, eight windows) and refuses newer ones, which carry their own summary in `harness-result.json`.
- `matched-timing.txt`: median [lowest..highest] per figure, v0.0.221 first. `managedBytesPerFrame` is the heap change described below.
- `frames-summary.csv`: the first summary. It counts a collection only in the same sample as the slow frame, which missed one (see below).

- `bt-fix-327-20261229.json`: not timing. The five runs of `bt-fix-327`: every step, its clean-up result and what was observed, unchanged values.
- `bt-fix-327-receipts-20261229.json`: the restoration receipts of these runs, the mods that each one loaded, the commands, and the time ledger.
- `bt-fix-328-20261231.json`: not timing. The four sessions of `bt-fix-328`, the first build with v0.0.222: every step, its clean-up result and what was observed.
- `bt-fix-328-receipts-20261231.json`: the restoration receipts of these sessions, the mods and loaders of each, the commands, and the time ledger.
- `timing-bt-fix-328-20261231.json`: the matched timing of the released v0.0.222 and `bt-fix-328`: figures, all six launches, identities, scene and buffs. Its packages and harness are named in the file, not in the table above.
- `bt-fix-328-open-cases-20261231.json`: not timing. The 34 sessions that ran the open cases of `bt-fix-328` and their controls with v0.0.222, failed launches included: checks, what was observed where one failed, mods, restoration.
- `pistols-20261229T114405Z.json`: not timing. The recorded shots of each hand on `bt-fix-326`, an unchanged extract.

## Recipes

`scripts/compatibility/loader-compat/sessions/work-cost-trial.json`, in the order A B B A A B (`091938Z` to `093931Z`), a fresh process each. Six firearm
users: three times standing for 8 s and then walking a fixed route (20 to 23 s), then two real-time fights of 15 s at one target. Hook times come from two
further windows with a timer around every hook. This is an exploratory load, not a typical party.

`sessions/tentacle-load-cost.json`, in the order B A A B (`094333Z` to `095106Z`): none, one and three Black Tentacles fields in view.

## What the figures mean

- **Hook time** is the sum of the durations of the mod's Harmony hooks. A hook that causes another watched hook contains its time, so a sum can count work
  twice, and it is not the mod's whole processor use. The mod has 484 hooks in both builds. All 484 were watched; none was refused and none had an
  unreadable target. The timers cost something too, on both sides, and are part of the figures.
- **Heap change** is the sum of the increases in the whole game's managed heap from sample to sample. Decreases and intervals with a collection are left out.
  It is not an allocation counter, it is not limited to the mod, and it does not say what was short-lived. Six launches do not explain its difference.
- **Frame time** covers everything the game does. A frame was marked with a collection when the collection counter changed in its sample. The counter is read
  at the end of a frame, so the collection of a long frame can show one sample earlier; that happened once (candidate, third launch, a 191 ms frame while
  standing). Overlap does not show what caused a slow frame.
- **`BlackTentaclesView.LateUpdate`** is processor time and includes both the pose and handing the mesh to Unity. Graphics card time was not measured.
- A **direct call** of the restraint question (`call us hold question`) does not include the movement hook of a mounted rider, so it says nothing about what
  a mounted party saves.
- No interval in the 48 windows went unsampled and no buffer overflowed. These old frame files number the samples, not the engine's frames; the harness has
  recorded engine frame numbers since `d1985d15b`.
