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

## Sessions that did not pass

| Session | Why |
| --- | --- |
| `002508Z slf-baseline-second` | Fault of the observer on 0.0.223. Repeated as `002841Z`. |
| `034114Z slf-first` | Two parts: the queue and turn-based scripts were wrong, and the save with the Stolen Lands Fixes marker does not load (its own defect). The other steps passed. |
| `040752Z slf-only-save` | The same save defect without this mod: the proof that it is not ours. |
| `041343Z slf-second`, `042741Z slf-first-rest` | The queue script expected a fixed order of arrival. Repeated as `073548Z` and `073801Z`. |
| `072436Z slf-options-only`, `072650Z slf-options-first` | The test creature had no race, and a wait used a clock that stands still on turns. Repeated as `072943Z` and `073222Z`. |
| `135142Z slf-mechanics-first`, `141605Z slf-options-second` | The Create Undead cast was not tied to the spellbook, so the game cancelled it. Repeated as `143059Z`. The other steps passed. |
| `140925Z slf-spellstrike` | The time limit of 360 s was too short: 14 of 27 trials were done, none with a finding. To be repeated. |
| `142051Z slf-options-absent` | The control without Stolen Lands Fixes. Its findings are the base game's own "within 0 ft." tooltips and those of this mod's Bulette Leap. |

All dates are 2027-01-01, UTC.
