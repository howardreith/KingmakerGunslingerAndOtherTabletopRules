# Evidence: Stolen Lands Fixes

Mission: [../../missions/SLF-COMPATIBILITY-MISSION.md](../../missions/SLF-COMPATIBILITY-MISSION.md).
Result for players: [../../STOLEN-LANDS-FIXES-COMPATIBILITY.md](../../STOLEN-LANDS-FIXES-COMPATIBILITY.md).

- `ledger.csv`: one row for every case of the mission.
- `sessions.json`: all game sessions in order, failures included: files, load order, times, restoration.
- `daze.json`: the rows of the Daze checks.
- `options.json`: every recorded fact of the other options, each value with the sessions that showed it. A fact with one value is the
  same everywhere. Names with `te.` need this mod.
- `extract.py` writes the three JSON files from the session records, which stay outside the repository.

Session files: `scripts/compatibility/loader-compat/sessions/slf-*.json`. Probes: `tools/LoaderCompatHarness/StolenLands*.cs`. Runner:
`scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1`. All ran on DATA, in the disposable copy of the game, with loader
0.31.1 and, except for the baselines, the file of Stolen Lands Fixes from Nexus. The lab build of the baselines has the same code.

Profiles: T this mod alone, S Stolen Lands Fixes alone, A Stolen Lands Fixes first, B this mod first, F its Daze option off, F-inactive
switched off at start, M this mod's Expanded Summoning off, X with a third mod.

Two builds were tested: `d9d8d7d99` and, after a review of the product code, `1e6770589`. The second build makes the Lillend's Daze
set its own spell resistance and cantrip mark, reports a changed Daze whose immunity has another identity, and reads guards without
conditions. The Daze checks were repeated on it in both load orders (`180854Z`, `181643Z`, `182538Z`, `192748Z`), and the Magus, firearm
and creation checks ran on it. The saves, the profiles with a third mod, the undead and the finished-data checks ran on the first
build. Nothing they test was changed in between.

## Sessions that did not pass

| Session | Why |
| --- | --- |
| `002508Z slf-baseline-second` | Fault of the observer on 0.0.223. Repeated as `002841Z`. |
| `034114Z slf-first` | Two parts: the queue and turn-based scripts were wrong, and the save with the Stolen Lands Fixes marker does not load (its own defect). The other steps passed. |
| `040752Z slf-only-save` | The same save defect without this mod: the proof that it is not ours. |
| `041343Z slf-second`, `042741Z slf-first-rest` | The queue script expected a fixed order of arrival. Repeated as `073548Z` and `073801Z`. |
| `072436Z slf-options-only`, `072650Z slf-options-first` | The test creature had no race, and a wait used a clock that stands still on turns. Repeated as `072943Z` and `073222Z`. |
| `135142Z slf-mechanics-first`, `141605Z slf-options-second` | The Create Undead cast was not tied to the spellbook, so the game cancelled it. Repeated as `143059Z`. The other steps passed. |
| `140925Z slf-spellstrike` | The time limit of 360 s was too short: 14 of 27 trials were done, none with a finding. Repeated as `185516Z`, which passes all 27. |
| `142051Z slf-options-absent` | The control without Stolen Lands Fixes. Its findings are the base game's own "within 0 ft." tooltips and those of this mod's Bulette Leap. |
| `181643Z slf-confirm-first` | Chance: the target rolled a natural 20 against the Lillend's Lullaby, so the check ended before Daze. The other two parts passed. |
| `191531Z slf-confirm-lillend` | Its time limit: the target saved twice, so four casts were needed, and the check's 85 s ended during the fourth. Every recorded value is right. Repeated as `192748Z`. |
| `184218Z slf-own-checks` | One of six parts: the creation check expects an older number of firearm actions. It gives the same values on 0.0.222 without Stolen Lands Fixes and is corrected on the branch `codex/ki-s01a-creation-check`. |

The Magus pairs `183417Z`/`183827Z` and `190649Z`/`191119Z` passed but differed in four facts each. The causes were concentration rolls
left to chance, and orders that the game drops before they begin because the target has just left combat. Both are controlled in the
last pair, `191902Z`/`192337Z`, where all 88 facts are equal. `options.json` holds the values of all six.

All dates are 2027-01-01, UTC.
