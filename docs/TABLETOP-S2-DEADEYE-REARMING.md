# Deadeye rearming through the registered ability

The earlier [Deadeye qualification](SPRINT-36-DEADEYE-QUALIFICATION.md) established flat one-grit arming, qualifying hits and misses, cancellation, and unused expiry. This observation adds the already-armed activation and the following native attack for NEW-05 and the Deadeye portion of NEW-06. The [current disposition register](../planning/GUNSLINGER-REMEDIATION-STATUS.md) tracks the other ability routes and owner decisions.

## Native observations

The game granted Deadeye to a detached, level-one Gunslinger. The harness issued the registered ability with `UnitUseAbility`, then issued a real `UnitAttack` with the production musket. It matched the recorded roll to that command's own attack rule. The disposable fixture used RTWP, a stationary high-HP hostile with an ordinary/touch AC split, one diagnostic lead ball per shot and a controlled natural 19. Action cooldowns were cleared between orders to isolate deed eligibility. The test establishes the registered action and attack on this fixture. Turn-based order admission, ordinary combat cooldowns, other firearms, save/load and True Grit remain outside this observation.

| Action | Availability and result | Grit | Exact armed state |
|---|---|---|---|
| First Deadeye | Available, command succeeded and delivery ended | 5 → 4 | Instance 1 added for 6.00 game seconds. |
| Second Deadeye while armed | Available, command succeeded and delivery ended | 4 → 3 | Instance 1 had 5.07 s left. The engine removed it, added instance 2 for 6.00 s, and moved the deadline about 0.97 s later. One state remained. |
| Subsequent musket shot | At 43.07 ft on a 40 ft musket, the command's one non-misfire hit used touch AC 10 in place of ordinary AC 18. The combat log attributed touch AC to Deadeye. | 3 → 3 | Instance 2 was present when the roll began and removed by the end of that roll. |
| Activate with one grit, then order Deadeye at zero grit | First command delivered. The second order was unavailable and returned `Fail` without delivery. Its native `IsActed` flag was nevertheless true. | 1 → 0 → 0 | Instance 3 remained with its original deadline and expired after 6.03 s without a refund. |

An accepted second activation currently buys a fresh one-round window for one grit. It does not stock a second shot. The data support the rearming decision separately from the accepted flat-one-grit policy.

## Reproduction and identities

1. Build the frozen product from `b4c00028a4358ade09fdc0b3dc73d0216113c6eb` with `scripts/Build-Local.ps1 -DevelopmentPurpose tabletop-s2-firearm-observations -DevelopmentTestFilter 'deadeye,archetype-steady-aim'` and the supported local reference bundle.
2. Build the harness from observer commit `24644b4104435ad023b89075df3cd550fbc83ccc` with `scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1`, using the disposable game's managed references and pinned loader references. Include the harness's `Info.json` next to its DLL.
3. From the unchanged package producer worktree, invoke `scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1` with `-CandidateDevelopmentPurpose tabletop-s2-firearm-observations -LoaderProfile umm-0.31.1` and the frozen package, harness directory and `scripts/compatibility/loader-compat/sessions/tabletop-s2-deadeye-rearming.json` from the observer worktree. The guarded runner uses the designated disposable copy and the `KMCS_AFTER_NORMAL_012_MODONLY.zks` fixture.

- Package SHA-256 `5d88ffd521c4a312f9df7711260f41de57f3a1e550eb50a0e126b30bf6757ffe`. Product DLL SHA-256 `45716cd6502d5d23d18addecd075f23333637d113b9a63ba64bc61ed43397112`, MVID `33ca6a29-18ef-4691-b8ee-ada69e297642`.
- Harness DLL SHA-256 `34900ebb8b5caaceb31eedfc91289c41a701c3a09211cb2ccee82c0176c531b1`. Fixture SHA-256 `0be64b3f58a0e0bea1b4951f0f6d145e27fd72e6da566acbf5b0b4aff8eda249`. The runner reported only the Gunslinger product and the harness as active mods.
- Session `20261130T124123Z-umm-0.31.1-tabletop-s2-deadeye-rearming` passed in 89 seconds. The probe restored isolation and the transaction verified the registry readback, all 95 owner save files and owner installation integrity. The older observing attempt is recorded as failed because it treated the refusal's `IsActed` flag as completed delivery.

[Immutable observation and original record digests](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/88076d88983b567db483a78ba0af38d4a792e3c2/docs/evidence/tabletop-followup-s2/deadeye-rearming.json)
