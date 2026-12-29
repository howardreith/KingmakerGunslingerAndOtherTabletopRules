# Tabletop performance: handoff

The mission covers 27 cases in groups A to G. The work is on `codex/tabletop-performance`, based on v0.0.221 (`e722fdd9e`). It stops at a draft PR:
no merge, version change, tag or release.

## Verdict

In ordinary play the mod now creates about half as much short-lived memory and spends about 43% less time in its own hooks. **The frame rate did not change
measurably** on the test PC: the hooks were already a small part of a frame. The single pauses of about 0.2 seconds, when the game clears memory, are still there. There
were 7 instead of 9 in the test, which is too few to call an improvement.

Ready for owner review. Some findings have not been exercised in a running game; they are listed under "Not tested in the game".

## Packages

| | Baseline | Candidate |
| --- | --- | --- |
| Name | published v0.0.221 | `bt-fix-325` |
| Commit | v0.0.221 | `0abd1df95873e8561a25b8b14699e8a495fa3132` |
| Package SHA-256 | `804449a182f48b623ce90f54869a9a9f237c4b34081f391091e285ed9a2a3f85` | `2e34badc7411af6f6dfd0f6417a8417863b26859a83c3b5bd07c2d5a01000781` |
| DLL SHA-256 | `9bdb33ce58c320e0246d282248b4d7d0ac6e174750d33ec95067dfca191a6df8` | `62667a16e9cc92f34cd9662c17f9ed8fef0a7ca18a74c758cc66c22b2b914d69` |
| DLL MVID | `ca4543e5-b4db-477f-b984-a864b76e4d35` | `b28e29e0-15f2-4b5b-8daf-73a91b85d040` |
| DLL size | 23,209,984 bytes | 23,228,416 bytes |

Commits after the candidate change only tests, the test harness and documents.

## What changed

"Source" means counted by reading the code. "Test" means asserted in a domain test. Neither is a time measured in the game.

| Finding | Before | After | Basis | Commits |
| --- | --- | --- | --- | --- |
| X1 no field, shared turn | area walk for each question | leaves at once without a field | test | `0185aeb18` |
| X2 tick and cast checks | arrays built again for each question | one selection per change of the area set | test | `0185aeb18` |
| T1 Bodyguard | feat and marker read for every unit in the world | only for units close enough | source | `0c3c924a1` |
| T2 weapon classification | member search by reflection for each event | native events read directly | source | `0a64d4476` `4cb3fde1d` `8c0eef2c8` |
| T3 reach | a 65-character key per range query | none | test | `e51983a87` |
| T4 deed markers | allocating buff scans | indexed scans | source | `0a64d4476` |
| T5 full attacks | lists for every attacker | none without a firearm | test | `2dc03c5b2` `8c0eef2c8` |
| T6 reload price | 3, 6 and 2 evaluations (preview, planning, Lightning) | 1, 2 and 1 | source | `2c9477f67` |
| T7 Acadamae | 3 or more chain reads, 2 for others | 1, and 0 for others | source | `88a461478` `62822e9db` |
| T8 Brown-Fur | 7 toggle passes, up to 14 marker searches | 1 each; ordinary abilities leave at once | source | `55712bbd4` `62822e9db` `09ab72b25` |
| T9 active field | new lists each pass | lists reused | test | `d0bcd143b` `754b65097` |
| T10 visible tentacles | slot searches | direct slots | test | `d0bcd143b` |
| T11 registration | up to 12 manifest reads, about 8,079 log lines | 1 and 0 | source, read also test | `a6a36de92` `ecdd82ef3` |
| T12 mesh import | 31,141,320 bytes of scratch arrays | 0 | test | `1c036c9e8` |
| T13 wasp | 2 bakes, 2 vertex copies per active frame | 1 and 0 | source | `cf411699c` |
| T14 gesture and rim | 2 to 3 checks per frame | 1 | source | `0aa0307bc` |
| T15 textures | about 1,250 material sweeps | 82 | simulation | `3b1879d09` `0c695abf0` |
| T16 menu | 31 record checks, 6 forced layouts | 1 and 4 | source | `04a74f711` |
| T17 map spells | visits parsed per row, 3 map walks | 0 and 2 | source | `4a0a21a37` |
| T18 shot view | 2 muzzle searches per shot | 1 | source | `51689723f` |
| T19 concealment | several passes over all buffs | one pass at most | test, 3,906 sequences | `3cdea0505` |
| T20 auras | lists each turn | none without an owner | source | `3cdea0505` |
| T21 fascination and AI | a unit array per creature and tick | one shared array | source | `01aaafe8e` |
| T22 Favored Class settings | a DLL hash per GUI event, 11 library walks | 0 and 1 | source | `a6a36de92` |
| T23 idle services | an empty list and a boxed scope per tick | 0 | source | `f267f658f` |

Left alone on purpose:

- T1: no lasting index of protectors. The engine raises no event when a save is loaded, so an index could be out of date.
- T17: spell rows are still composed each frame. No signal says that stock or destination changed.
- T18: no recurring audio stall was found.
- T23: alignment is still polled. Roster events would need new hooks.
- T15: `InfernalWallNavmesh35`. T12: `UrbanBarbarianAllocationIcons` (59 readbacks when first used).

## What a player or reader of the log could notice

- Acadamae: a refusal is logged once per caster, spell and reason, up to 64.
- Bodyguard: `candidate.skipped` is logged only with the combat trace or diagnostics on.
- Start-up: `registry.registered` lines need `-kmgRegistryLedger`.
- Attacks without a firearm no longer count as a "duplicate" discharge in the diagnostics.
- A pooled rim effect is no longer recoloured for another creature.

## Tests

Offline, on the candidate commit:

- 1,810 selected domain tests passed, 0 failed (3,580 registered; 26 s). `blueprints.ledger-symbolic-link` was not run: Windows on DATA does not grant
  the permission, and a filtered build refuses the skip.
- Mounted Combat member checks: 0.2.22, 0.2.23, 0.2.30, 0.3.0, 0.3.1 and 0.3.2 pass. They prove the binding, not the behaviour.
- Loader-compatibility safety: 274 passed, 0 failed.
- Complete suite, first on OLD LAPTOP at the candidate commit (run 52464086353): 3,577 passed, **1 failed**, 2 not applicable.
  `third-playtest.dodge-one-round-two-ac` still looked for the text `GetBuff` in the Dodge expiry guard, which T4 had replaced. The engine's `GetBuff` and the
  replacement read the same live list in the same order, so the test was brought up to date and the mod was not changed. The selected tests had
  not included it.
- Complete suite on DATA after that correction: 3,578 passed, 0 failed, 2 not applicable (80 s).

In the game, all on DATA, in the disposable game copy (Kingmaker 2.1.7b, Unity Mod Manager 0.31.1):

| Session | Result | Length |
| --- | --- | --- |
| `061847Z` work-cost-trial | pass; both event reads agree on real shots | 241 s |
| `062248Z` tabletop-s3-brown-fur-combinations | FAIL in the new test step (no such spellbook on that combination), not in the mod | 147 s |
| `062516Z` pistolero-reload-matrix | pass | 187 s |
| `062823Z` dual-pistols-production | pass | 139 s |
| `063126Z` tabletop-s3-brown-fur-combinations, step corrected in `2ca383fe4` | pass, three combinations | 165 s |
| `072404Z` black-tentacles-play | pass, 4 launches | 492 s |
| `073231Z` black-tentacles-boundaries | pass, 4 launches | 576 s |
| `081518Z` black-tentacles-mounted-held with Mounted Combat 0.3.2 | pass, 5 launches | 721 s |
| `095337Z` summoning-publication-boundary with Races Unleashed | pass, 4 launches | 261 s |
| `091938Z` to `093931Z` work-cost-trial, 3 each of v0.0.221 and the candidate | pass, 6 launches | 235 to 240 s each |
| `094333Z` to `095106Z` tentacle-load-cost, 2 each | pass, 4 launches | 144 to 156 s each |

After each of these the transaction completed, the game settings were put back and the owner files were verified.

OLD LAPTOP: run 52464086353 (Bodyguard, Acadamae, Brown-Fur) is `unknown`, and no game was started. Its log says `infrastructure-failed`: the package
build stopped at the failed test above. Uploading the evidence failed as well, because GitHub's artifact storage is full. It was not submitted again. The second
chain (Ifrit, Sylph, Nereid, teleport casting) was not submitted.

Not tested in the game: Bodyguard (T1), Acadamae casting (T7), Brown-Fur player intent and share scenarios (T8), Ifrit, Sylph and Nereid feats (T19, T20, T21),
Favored Class settings (T22), menus by mouse, keyboard, gamepad and scaled UI (T16), map spells (T17), wasp, gesture and rim (T13, T14) and dismissing
several giants (T15). Nobody has looked at the visual changes in the game yet.

Not covered by a domain test: the shared price in `PlanningSequence`, the projectile pool shortcut, `ModalCoversRows`, `StrikeTargetRenderer`, the
gesture `_enabledCount`, the removed layout passes, the registry failure line and switch, and the trait "Changed" logic.

## Timing

Measured on DATA on 2026-12-29, 04:19 to 04:53. The two packages took turns, one fresh process each, with the same harness, scene, fixed camera and 1280x720, on a quiet
PC (2 to 10% load before each launch, 20% before the first). Six firearm users stand, walk a fixed route and shoot at one target. Values are the median and, in brackets, the lowest and
highest window. Raw summaries are in `evidence/tabletop-performance/`.

| | v0.0.221 | Candidate | Reading |
| --- | --- | --- | --- |
| Mod hooks while walking, ms per frame | 0.129 [0.123..0.132] | 0.073 [0.071..0.076] | 44% less |
| Mod hooks in a fight, ms per frame | 0.295 [0.281..0.360] | 0.170 [0.135..0.176] | 43% less |
| New memory, standing, bytes per frame | 21,120 [17,880..25,680] | 8,811 [7,609..11,630] | 58% less |
| New memory, walking, bytes per frame | 17,460 [15,190..20,640] | 9,548 [6,633..10,030] | 45% less |
| New memory, fighting, bytes per frame | 26,040 [20,370..41,450] | 13,100 [9,277..17,780] | 50% less |
| New memory in all windows (about 350 s) | 959 MB | 449 MB | 53% less |
| Frame, standing, median ms | 7.52 [7.17..7.73] | 7.28 [7.07..7.80] | within the spread |
| Frame, walking, median ms | 7.62 [7.22..8.16] | 7.52 [7.26..8.13] | within the spread |
| Frame, fighting, median ms | 7.62 [7.54..7.68] | 7.52 [7.44..7.58] | 0.1 ms; ranges touch |
| Collections in all windows | 9 | 7 | too few to judge |
| Frames over 50 ms, of them at a collection | 12, 9 | 10, 6 | too few to judge |
| Longest frame, ms | 214 | 194 | not judged |
| Start to main menu, s (5 launches each) | 58.0 [57.7..58.3] | 56.8 [56.7..58.2] | about 1 s; ranges overlap |

Memory is the whole game's managed growth, not only the mod's. The hook times come from separate windows in which each hook is timed, so they include that
overhead on both sides.

Largest single changes, microseconds per frame: Acadamae 24.8 to 0.9, Brown-Fur share check 14.5 to 3.1, Dodge expiry 15.0 to 6.2 (all walking), firearm attack
orders 121 to 68 (fight). An attack bonus rule fell from 4.7 to 2.7 us per call; the armor class rule did not change (26.6 and 26.8 us). One hook became slower:
`SummonGiantRockMaximumRange`, 1.4 to 2.1 us per frame in a fight.

Black Tentacles, ms per frame (two launches each):

| Fields | v0.0.221 | Candidate | Drawing alone |
| --- | --- | --- | --- |
| 0 | 0.010 | 0.008 | none |
| 1 | 1.088 | 0.986 | 0.911 to 0.876 |
| 3 | 2.700 | 2.442 | 2.404 to 2.261 |

The rules part fell by about 38%, but drawing the tentacles is about 90% of the cost and fell by only 4 to 6%.

## Review

Three independent reviews (firearms; startup, menus and assets; combat and spells) found one defect to fix: a Brown-Fur toggle stayed lit after its marker was
lost. It is repaired in `09ab72b25`, reviewed again, and confirmed in the game (`063126Z`).

## Risks and overlap

- `BlueprintBootstrap.cs` has one new authorized entry in the icon catalog check (T11).
- PR #327 changes `ToxicantGunChemistStack.cs` too. A trial merge of its branch showed no conflict; the merged result was not built.
- Mounted Combat 0.3.5 and 0.3.6 are not admitted by the paired test intake, so they are untested with this candidate.
- Single pauses of about 190 to 220 ms at a garbage collection remain in the candidate. v0.0.221 has them too.
- Owner acceptance: none yet.

## Rollback

Each group of commits was tried with `git revert --no-commit` in a throwaway worktree, newest first. The reverted trees were not built or tested.

- Clean: T1, T6, T8, T12, T15, T16, T17, T18, T19 with T20, T23, T2 with T4, T11 with T22.
- Conflict only in lists of files or test cases (`.csproj`, `Program.cs`; keep the other findings' lines): T3, T9 with T10, T13, T14, T21, and T7 taken back
  together with T8.
- Conflict in code: X1 with X2 (`BlackTentaclesRuntime.cs`; take T9 and T10 back first) and T5 (`FirearmShotWithholding.cs`; `8c0eef2c8` builds on it and also
  changed the test harness).

Shared commits: `62822e9db` (T7, T8), `0a64d4476` (T2, T4), `a6a36de92` (T11, T22), `3cdea0505` (T19, T20), `0185aeb18` (X1, X2), `d0bcd143b` (T9, T10),
`8c0eef2c8` (T2, T5).

## Resume here

1. Owner review of the draft PR, and a look at the visual changes (wasp, crab and brachiosaurus gestures, rim light, giants, menus).
2. Run the two laptop chains on the current head once GitHub accepts evidence again, or run the same scenarios on DATA.
3. If the pauses matter: play both packages for 15 minutes or more each and count collections. That separates "half the memory" from "half the pauses", which this
   test was too short to do.
4. If the spell's cost matters: work on `BlackTentaclesView.LateUpdate`. It is the largest cost measured here, at 2.3 ms a frame with three fields.
