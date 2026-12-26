# Review 6 | One ordinary pistol hit, interrupted command | 2026-12-20 EST

**A remains incomplete.** The pistol fired once with both toggles off.
The target lost exactly 7 HP to the queued physical event. The initiating
`UnitAttack` acted and ended with `Interrupt`. The guard stopped the comparison
without a retry. There was no cast, so this run cannot establish whether
Spellstrike delivers both packets. B, C, D and both conditional controls
remain unrun. Keep the report open and the gameplay code unchanged.

## Native evidence

Session `20261221T003525Z-owner-0.33.0-firearm-spellstrike` used the
[retained producer and launch command](REVIEW-5.md#resume-from-the-validated-producer).
Kingmaker 2.1.7b ran for 138 s on UMM 0.33.0.0. The only active mods were
Tabletop Expansion 0.0.213, Call of the Wild 1.14.4c-2.1 and
KmgLoaderCompatHarness 0.1.0. This was the unstacked Mysterious Stranger 1 /
Eldritch Archer 19 control. There was no Eldritch Scion stacking provider.

- The prepared Magus book `5d8d04e76dff6c5439de99af0d57be63` reached CL 19.
  Snowball and Scorching Ray were spendable and remained available.
  The party yielded. Neither the unknown-unit nor the readiness guard fired.
- Turn 8 in round 2 loaded the empty pistol. Paper Cartridges went from
  32 to 31. Turn 11 in round 3 began in Preparing with both actions available.
  The pistol was Normal with one Paper round. Rapid Reload, automatic reload
  and Paper mode were enabled. The off hand was empty.
- Actor 1 fired item 3 (`KMG_EarlyPistol_Item`,
  `a303d71d244640959827e9464df5a867`) at target 2 from 5.18 m, inside
  the first 20 ft. The natural 9 plus 19 against AC 10 was a noncritical
  hit. No forced hit, misfire, deflection, immunity, halving, damage
  reduction, temporary HP or second damage source appeared.

The eight delivery payloads matched in order between the UMM and player
logs. The IDs below belong only to capture `854208a443ed408b9ecf1f2f1e6b7871`.

| UMM lines | Event | Observation |
| --- | --- | --- |
| 9103, 9111 | Attack 12 and roll 13 | First and only planned attack. No pending spell. Discharge `ordinary/1/0`. |
| 9115 | Launch | Projectile 14 carried resolve 15 and queued damage 16. |
| 9116–9117 | Impact and resolve entry | Original target, roll 13 and damage 16 retained. Native deflection returned false. |
| 9118–9119 | Damage 16 before and after | Same projectile and resolve. One physical component, 7 raw and 7 final. HP 5,000 → 4,993. |
| 9120 | Resolve exit | HP remained 4,993. |

The prior harness threw before writing `firstAttack`, `rolls` or attempt-level
`hpAfter`. I matched the sole attempt's projectile 14, roll 13 and damage
event 16 to the launch record to identify attack 12. The independent watched
roll and damage lists each had one entry. The latter reported 1d8+0, a 7,
and 7 HP applied. The [trace reader](../../scripts/Read-SpellstrikeDelivery.ps1)
returned `Applied`, one weapon application and no spell events in 0.48 s.
Reconcile the packet and HP delta separately from command success.

```powershell
# From the producer checkout with $launch pointing at this session's 01-spellstrike directory
./scripts/Read-SpellstrikeDelivery.ps1 -Path "$launch/umm-log.txt" -AttackId 12 -ExpectedMvid 397a5f2a-1f0a-4a55-bd4b-4fad6dc25559
```

The session failed in 155.67 s including orchestration, exit 1, with
`Incomplete delivery or wrong slot change for A (command-failed).`
The attempt recorded `slotChangeCorrect=true`, `acted=true`,
`command=Interrupt` and `captureComplete=false`. The order of interruption
relative to projectile impact and the caller of the interruption are unknown.

Both UI null references recurred in the player log. `BugReportCanvas.OnEnable`
appeared before combat (5382–5383). `SelectionManager.MultiSelect` via
`SelectAll` in `CombatController.HandleCombatEnd` followed the cleanup marker
(14174–14179). Neither identifies the interrupt caller. No spell execution
exception was observed. No spell was attempted.

## Guard and restoration

The read-only package and harness checks took 0.51 s. The sandbox denied
`Get-CimInstance` at `RuntimeAutomation.Common.ps1:3507` with `0x80041003`.
The normal unelevated Windows check passed in 0.71 s and was repeated before
launch. The same checkout, package, receipt, game and mod identities were
checked again. The guarded runner verified Steam ownership and Cloud.

```powershell
. ./scripts/RuntimeHarness.Common.ps1
. ./scripts/RuntimeAutomation.Common.ps1
Assert-KmgSteamAppId 640820
Assert-KmgUnelevated
Assert-KmgNotRunning
$null = Assert-KmgSteamExecutable $script:KmgSteamExecutable
Assert-KmgProcessOwner -ProcessId (Get-Process -Name steam).Id -ExpectedOwner ([Security.Principal.WindowsIdentity]::GetCurrent().Name) -Label Steam
```

- Only the authorized disposable copy of `KMCS_AFTER_NORMAL_012_MODONLY.zks`
  was loaded. The source matched before and after, and the staged hash agreed
  with `0be64b3f58a0e0bea1b4951f0f6d145e27fd72e6da566acbf5b0b4aff8eda249`.
- All 24 numbered bystander releases were accounted for with zero cleanup
  failures. Isolation was restored. The registry readback hash equaled its
  backup. The owner's saves and installation were verified unchanged.
- The transaction completed. The lease ended without recovery required.
  The game, shared and loader locks and journal were clear at handoff.
  These restoration results do not change the failed scenario verdict.

| Live inputs and private evidence | Identity or SHA-256 |
| --- | --- |
| Local producer | `53c1528f1a8e4fa33f565609a6d2b00fe14a8016` |
| Matching GitHub code | `8b1b5d08f7501d42066adc27caffb0367b673073` |
| Candidate ZIP | `77efa0a3d01105c7a9b14d43a193184330a8099f528504ae56d64051e6a59173` |
| Candidate and loaded DLL | `7d9f26fefb9a333c6e838fcc8ad7528fee041364f0de97293c3352ffbfd88c96` |
| Loaded diagnostic MVID | `397a5f2a-1f0a-4a55-bd4b-4fad6dc25559` |
| Loaded harness DLL | `1de72cb8cd8568afab63360f886baca6013c63c27e5612c61e665d7634261983` |
| Loaded harness MVID | `0532f5e5-13ed-4dd4-86ec-60dbfdc8dbcc` |
| Loaded Call of the Wild | `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915` |
| harness-result.json | `9c2d7cb2fecf2599f2f4276adb408b4d14d7c943376cd4b68559ce7c53773706` |
| loader-identity.json | `4d9fc9b893236db25e94a6d1b47a2b3127a84fbf148e41d48c19290ba96c43f3` |
| player-log.txt | `2f85d4ae75f12a7686134c3cf203fdb86a39c3e63f8f0fd09f60f37319a73b52` |
| umm-log.txt | `b38320670adc1565da29c3b50f7d75863851d214273a2098db4994c1c600128a` |
| session-summary.json | `8e5797dd1b708c5429944c7060cb4bc658e06c5be6265e33dca68cf8309e16c4` |

## Why an acted command can end with Interrupt

I checked the 2.1.7b engine methods in the installed assembly. The following
is a possible path. The session did not capture which path actually ran.

1. `UnitAttack.OnAction` fires the rule, increments the attack index and
   clears the started flag (006C–0081). It can return Success on the last
   attack (00A4). `UnitCommand.Tick` stores that result, sets `IsActed` and
   raises the act event (0175–0192). It can wait for the animation before
   calling `OnEnded` (01BC–01DB).
2. A later tick calls `OnTick` at 008F, before that completion check.
   When another attack would be due, `UnitAttack.OnTick` can call
   `TryStartNextAttack(false)` and interrupt on failure (0073–0096).
   `get_PlannedAttack` returns null at the end of the plan (000E–001F).
3. `UnitCommand.Interrupt` can overwrite an unfinished command's result
   with Interrupt and invoke `OnEnded` without clearing `IsActed` (0000–001A).

The [dual-pistol ledger](../../docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md)
records a related four-shot control under scarce ammunition (R1-F2, s5f).
That comparison used different equipment and cannot identify this caller.

## Revised harness, offline only

[SpellstrikeAttempt](../../tools/LoaderCompatHarness/SpellstrikeAttempt.cs)
now binds the issued command once for polling and command callbacks. It
takes separate snapshots at action and end, including result, elapsed time,
animation state, attack index and plan size where available, and the number
of completed damage callbacks. The end callback may run after animation
release. Compare the action snapshot before drawing conclusions about timing.

On interruption the harness looks for `UnitCommand.Interrupt` during synchronous
end dispatch and records only its adjacent engine caller and IL offset.
A missing frame, an unavailable offset or an observation error leaves that
detail unknown. No stack or file paths are serialized. The
[probe](../../tools/LoaderCompatHarness/SpellstrikeDeliveryProbe.cs) retains
observed roll and attack IDs before rejecting a failed command. It still
requires success before accepting a first shot or advancing. For spells,
the issued command is the initiating ability. Its snapshots cannot identify
the end of a separately queued attack or replace the cast and delivery checks.

The final harness build took 8.44 s with five existing warnings in unrelated
probes. The [fixture suite](../../scripts/compatibility/loader-compat/Test-SpellstrikeFixture.ps1)
passed 90/90 in 0.73 s. The six new checks use inert engine objects to test
command identity, independent snapshots, attack count, interruption,
missing caller evidence and rejection of an acted but failed command.
These checks invoke the handlers directly. They do not exercise Unity event
dispatch, Mono stack visibility or live attack timing. No product code,
reader, save admission or session request changed. The product test suite
and native session were not rerun on this revision.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 -SourceDir tools/LoaderCompatHarness -OutputDir artifacts/review6-a635bf3fc -LoaderReferenceDir artifacts/references/loader
Copy-Item -LiteralPath tools/LoaderCompatHarness/Info.json -Destination artifacts/review6-a635bf3fc
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Test-SpellstrikeFixture.ps1 -HarnessDir artifacts/review6-a635bf3fc
```

| Revised harness | Identity or SHA-256 |
| --- | --- |
| Local code commit | `66afecf1dc74afbb6efc8156675decf6a58fdfdf` |
| GitHub code commit | `7256c1b341884542a55ca862d8423bf01acb662b` |
| Shared tree | `a635bf3fce645edbc1dd24d35b8994a185bc170b` |
| Harness source tree | `12829c6212e0e68160723ed1b005d071808f4321` |
| Fixture diff against Review 5, nine-character Git abbreviations | `4233d692a98900e98f3455294910604fc5bb689bc7acaa5b4fba1ece4440b51c` |
| Harness DLL | `db4e5b31006721ebd569afc8781cce64a4ec77de3b1bf0c3e6807b5e38a165e0` |
| Harness MVID | `20acbc78-2561-4760-824c-dffb874874f7` |
| fixture.log | `217f1c75d9203eb5eaf3e7f807ddb7d0a291bcd612e8f50495176194e18bed12` |
| build.log | `54ef8cccda167ec7eefe6d9e410fa2684ff1349b9671960f06cf5c463de73901` |

## Next guarded session

The shared lab was handed back after verified restoration. No new product
package was built during the other lab's reservation. The harness and script
are material package inputs. Use the local branch
`codex/firearm-spellstrike-213-r6-candidate` at the code commit above
for a new validated development package once the lab is idle. Use the
[focused build command](REVIEW-5.md#commands-and-artifact-identities)
and the same isolated session request with the new package and
`-HarnessDir artifacts/review6-a635bf3fc`. Confirm the new receipt, loaded identities
and fresh capture ID. Repeat all [Windows and Steam checks](REVIEW-3.md#resume-from-a-normal-authorized-windows-session)
and verify the numbered releases, lease, registry, installation and saves on exit.

Start at A. Compare `commandEvents` against the observed roll and damage
records. An interruption still ends this comparison. If A completes cleanly,
continue [B–D and conditional controls](STATUS.md#resume-with-a-controlled-hit-and-retain-spell-combat-for-acceptance).
D requires positive physical damage with matching HP loss on the first
spell-carrying pistol shot and a distinct Snowball event with its own HP
loss. A later hit cannot substitute. Check every ray if D works, or repeat
the crossbow control with both toggles if D alone fails.
