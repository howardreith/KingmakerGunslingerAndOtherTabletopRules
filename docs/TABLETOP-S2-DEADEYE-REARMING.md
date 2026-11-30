# Deadeye rearming through the registered ability

The earlier [Deadeye cost qualification](GUNSLINGER-DEADEYE-COST-POLICY.md) established flat one-grit arming, qualifying hits and misses, cancellation, and unused expiry. The [buff-link qualification](GUNSLINGER-EFFECT-FREE-BUFF-LINKS.md) recorded that Deadeye remained available while already armed. This observation adds the missing second execution and following native attack for NEW-05 and the Deadeye portion of NEW-06. The [current disposition register](../planning/GUNSLINGER-REMEDIATION-STATUS.md) tracks the other ability routes and owner decisions.

## Native observations

The game granted Deadeye to a detached, level-one Gunslinger. The harness issued the registered ability with `UnitUseAbility`, then issued a real `UnitAttack` with the production musket. It matched the recorded roll to that command's own attack rule and required the Deadeye-specific AC reason beyond the effective increment. The disposable fixture used RTWP, base attack bonus set to 100, a stationary high-HP hostile with an ordinary/touch AC split, one diagnostic lead ball per shot and a controlled natural 19. Action cooldowns were cleared between orders to isolate deed eligibility. The test establishes the registered action and attack on this fixture. Turn-based order admission, ordinary combat cooldowns, other firearms, save/load and True Grit remain outside this observation.

| Action | Availability and result | Grit | Exact armed state |
|---|---|---|---|
| First Deadeye | Available, command succeeded and delivery ended | 5 → 4 | Instance 1 added for 6.00 game seconds. |
| Second Deadeye while armed | Available, command succeeded and delivery ended | 4 → 3 | Instance 1 had 5.10 s left. The engine removed it and added instance 2 in tick 432323110000, 5.064 game seconds before the original deadline at tick 432373750000. The new deadline was tick 432383110000. |
| Subsequent musket shot | At 43.08 ft on a 40 ft musket with zero range bonus, the command's one non-misfire hit used touch AC 10 in place of ordinary AC 18. The log on that roll attributed touch AC to Deadeye. | 3 → 3 | Instance 2 was present when the roll began and removed by the end of that roll. |
| Activate with one grit, then order Deadeye at zero grit | First command delivered. The second order was unavailable and returned `Fail` with no delivery process. Its native `IsActed` flag was true. | 1 → 0 → 0 | Instance 3 retained its exact native deadline and expired after 6.02 s without a refund. |

An accepted second activation currently buys a fresh one-round window for one grit. The second command leaves one armed instance for the next eligible shot. The probe requires exact removal and addition on the same game tick before expiry. Separate pre-expiry ticks are inconclusive because an earlier removal can leave the actor unarmed by delivery. An event at the expiry tick is also inconclusive. The data support the rearming decision separately from the accepted flat-one-grit policy.

## Reproduction and identities

Use the unchanged package producer worktree at `b4c00028a4358ade09fdc0b3dc73d0216113c6eb` for the product build and package admission. Set `$producer` to that worktree, `$observer` to the harness worktree at `0ca64bf80ea461e8a89814722e91a410fd8720e7`, `$bundle` to the supported reference bundle root with its `Managed` subdirectory and manifest, and `$harness` to a separate build output directory. Set `$candidate` to the produced development ZIP whose digest is recorded below.

```powershell
$managed = 'C:/Dev/KingmakerGunslingerLab/game-copies/loader-compat/Kingmaker_Data/Managed'
$fixtures = 'C:/Dev/KingmakerSkipCinematicLab/fixtures'
$loader = "$producer/artifacts/references/loader"
$scripts = 'scripts/compatibility/loader-compat'
$purpose = 'tabletop-s2-firearm-observations'

& "$producer/scripts/Build-Local.ps1" -DevelopmentPurpose $purpose `
    -DevelopmentTestFilter 'deadeye,archetype-steady-aim' -ReferenceBundleDir $bundle
& "$observer/$scripts/Build-LoaderCompatHarness.ps1" `
    -SourceDir "$observer/tools/LoaderCompatHarness" -OutputDir $harness `
    -LoaderReferenceDir $loader -ManagedDir $managed
Copy-Item "$observer/tools/LoaderCompatHarness/Info.json" "$harness/Info.json"

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$producer/$scripts/Invoke-LoaderCompatSession.ps1" `
    -SessionFile "$observer/$scripts/sessions/tabletop-s2-deadeye-rearming.json" `
    -LoaderProfile umm-0.31.1 -CandidateZip $candidate -CandidateDevelopmentPurpose $purpose `
    -HarnessDir $harness -FixtureDir $fixtures
```

The guarded runner uses its default designated disposable copy and the session's `KMCS_AFTER_NORMAL_012_MODONLY.zks` fixture. Its package and harness receipts below identify the exact bytes used.

- Package SHA-256 `5d88ffd521c4a312f9df7711260f41de57f3a1e550eb50a0e126b30bf6757ffe`. Product DLL SHA-256 `45716cd6502d5d23d18addecd075f23333637d113b9a63ba64bc61ed43397112`, MVID `33ca6a29-18ef-4691-b8ee-ada69e297642`.
- Harness DLL SHA-256 `c3bb8837e4452d9ffc5ec7718fdc019a56092c75ec692f6a76f6aacb7ea81ab4`. Fixture SHA-256 `0be64b3f58a0e0bea1b4951f0f6d145e27fd72e6da566acbf5b0b4aff8eda249`. The runner reported the Gunslinger product and the harness as its two active mods.
- Session `20261130T134021Z-umm-0.31.1-tabletop-s2-deadeye-rearming` passed in 85 seconds. The probe restored isolation and the transaction verified the registry readback, all 95 owner save files and owner installation integrity. The earlier receipts preserve the previous successful observations and the initial failed reader. [Earlier delivery order](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/0409dbe14cbff7d49489710edf4f1e9b5c8e0e63/docs/evidence/tabletop-followup-s2/deadeye-rearming-delivery-order.json) · [Initial observations and record digests](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/88076d88983b567db483a78ba0af38d4a792e3c2/docs/evidence/tabletop-followup-s2/deadeye-rearming.json)

[Immutable same-tick replacement and exact raw record digests](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/25bf4fac894468125b53b30493e1b00b44ee982a/docs/evidence/tabletop-followup-s2/deadeye-rearming-same-tick.json)
