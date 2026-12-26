# Third guarded session | A interrupted after damage | 2026-12-20 EST

**A remains incomplete.** The archer hit once with the pistol. The weapon
event dealt 2 physical damage and the target went from 5,000 to 4,998 HP.
The issued command went from Success at action to Interrupt at end.
The guard stopped without issuing another command. No spell was cast.
The [F7 correction](REVIEW-7.md) was loaded, but its checks on a spell's
separate weapon command still have only managed coverage.

## Command 16

The act and end snapshots belong to the same directly issued `UnitAttack`.
These times are the command's `TimeSinceStart` in seconds.

| Callback | Seconds | Result | Acted | Finished | Animation finished | Index / count | Completed damage callbacks |
| --- | ---: | --- | --- | --- | --- | --- | ---: |
| Act | 0.5938918 | Success | Yes | No | No | 1 / 1 | 0 |
| End | 1.01656747 | Interrupt | Yes | Yes | No | 1 / 1 | 1 |

The end callback recorded `Kingmaker.UnitLogic.Commands.UnitAttack.OnTick`
as the caller of `UnitCommand.Interrupt` with IL offset **0**. This offset
does not locate either interrupt call. The action snapshot already shows
an unfinished animation. The end snapshot can follow animation release.
One matching damage callback completed between the two snapshots.
The [previous 7 HP hit](REVIEW-6.md#native-evidence) had no such snapshots.
This run cannot establish that earlier interruption's caller.

## Shot and HP

The isolated 2.1.7b session used Tabletop Expansion 0.0.213, Call of the
Wild 1.14.4c-2.1 and the diagnostic harness on UMM 0.33.0.0. This control
used Mysterious Stranger 1 / Eldritch Archer 19 without Eldritch Scion.
The prepared Magus book was CL 19. Both Snowball and Scorching Ray were
spendable. Neither was spent. Both combat toggles were off.

Turn 7 loaded one Paper Cartridge in the Normal pistol, taking inventory
from 32 to 31. Rapid Reload, automatic reload and Paper mode were enabled.
On turn 10 in round 3 the archer had standard and move actions available.
Range was 5.18 m, inside 20 ft. Pistol `a303d71d244640959827e9464df5a867`
rolled a natural 8 plus 19 against AC 10. The noncritical hit discharged
one round without misfire.

Session `20261221T013959Z-owner-0.33.0-firearm-spellstrike` recorded capture
`27238a6eff0d40c180d342b6422354f4`. All eight delivery records agreed in
the UMM and player logs. IDs apply only to this capture.

| UMM lines | Evidence |
| --- | --- |
| 9103, 9111 | Attack 11, roll 12. Single planned attack. No pending spell. |
| 9115–9117 | Weapon projectile 13 carried resolve 14 and damage 15. Same target, no deflection. |
| 9118–9119 | Damage 15 applied once, 1d8+0 rolled 2. Physical raw and final 2. No reduction, immunity, halving or temporary HP. |
| 9120 | Resolve exited with 4,998 HP. No other damage source appeared. |

The attempt's roll, projectile and damage IDs agreed with the launch
and impact. The watched damage list showed the same 2 HP loss. The
[reader](../../scripts/Read-SpellstrikeDelivery.ps1) returned `Applied`,
one weapon application and zero spells in 0.52 s. The harness recorded
`slotChangeCorrect=true`, `delivery=command-failed`, `captureComplete=false`.
The same UI null references recurred in `BugReportCanvas.OnEnable` before
combat (player log 5382–5383) and `SelectionManager.MultiSelect` during
cleanup (14176–14179). No spell execution or delivery observer error appeared.

## Build and settlement

Used the clean [Review 7 code revision and harness](REVIEW-7.md#focused-verification)
from `codex/firearm-spellstrike-213-r7-candidate`. The [focused development
build](REVIEW-5.md#commands-and-artifact-identities) took 336.34 s.
All 46 selected tests passed and strict package validation passed.
The normal Windows ownership and idle checks passed in 1.72 s and were
repeated before launch. The runner verified Cloud and loaded identities.
The following commands used the new candidate and this session's evidence.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/firearm-spellstrike.json -LoaderProfile owner-0.33.0 -CandidateZip artifacts/development-candidates/firearm-spellstrike/e6b0b270a43a/KingmakerGunslinger-0.0.213-development-firearm-spellstrike-e6b0b270a43a.zip -CandidateDevelopmentPurpose firearm-spellstrike -HarnessDir artifacts/review7-a2dd3b179
# $launch is this session's 01-spellstrike directory
./scripts/Read-SpellstrikeDelivery.ps1 -Path "$launch/umm-log.txt" -AttackId 11 -ExpectedMvid 3b6d7355-e107-4db2-8596-a0c2c695f96c
```

The runner exited 1 in 163.92 s including 145 s in game with
`Incomplete delivery or wrong slot change for A (command-failed).`
The transaction completed. The disposable copy and original fixture
`KMCS_AFTER_NORMAL_012_MODONLY.zks` matched the approved hash. All 24
numbered releases were verified with no cleanup failures. Isolation
was restored. The registry readback matched the backup and the owner's
installation and saves were unchanged. The lease completed without recovery.
The game exited and both locks and the journal were clear at handoff.

| Artifact | Identity or SHA-256 |
| --- | --- |
| Local producer | `e6b0b270a43a5cc682a327d26dc652c86319fa34` |
| Matching GitHub revision | `bed49827903c25882b86e90d7eadb759e87cedf5` |
| ZIP | `681a5060bdd2bd5aecf13ef3ecc8c48852411b560d82144174b1e5f73413beb2` |
| Development receipt | `7206c3e7b8b23f531621162de170eaa11505d8e31f520bdcf7939e07582df609` |
| Candidate and loaded DLL | `14f3a9eade7519a54bd1fc6c7594696eadd915dca6e83dab7748b26d6f26488c` |
| Loaded diagnostic MVID | `3b6d7355-e107-4db2-8596-a0c2c695f96c` |
| Harness DLL | `3dc278cbc4d2cc22ad96aaa637f4a3934704233a586452bebf066fafd0702c7e` |
| Loaded harness MVID | `1c572818-e302-4e93-b4c7-579c0858c9bd` |
| Build log | `2d6a740339ab883bc9f1628be1bae6728c007c3381a54e0cb35d95db10614572` |
| harness-result.json | `d695d8b11c87c8a05b97df5e0264139e748aebf378bff601d53ade51dc038260` |
| loader-identity.json | `74474d343be1097867dbeacf7a5189cc521a45512b40cdb2c24f603e6177319a` |
| player-log.txt | `198ac0d33c9eec37057a63fbaf47188c9e332dd1a25a98a96404b4f7ff72edf5` |
| umm-log.txt | `9ad98ebdab283e3f5c30556149d8adac4a16a394661f1b57065380240fef93e3` |
| session-summary.json | `3d069ee42700611c3ea9f68816b4b8b499e33596e1cab58706a302e76e2f37be` |

## Remaining question

Which `OnTick` branch interrupted command 16? On 2.1.7b the call at 0096
follows a failed `TryStartNextAttack(false)`. An exhausted plan returns
null from `get_PlannedAttack` at 001F–0034 and the start check can then
return false at 000B–000C. The second interrupt at 00D0 requires a planned
attack and failed `UpdateTarget`. The recorded 1/1 index at both callbacks
supports the exhausted-plan explanation. Neither callback observed the
branch itself. Neither log contains the return values of those two methods.

The narrow next diagnostic is to observe those return values and the
planned hand, index and count immediately before interruption on the same
command. Preserve the stop rule. Do not pay supplemental damage or treat
a later ordinary shot as evidence of Spellstrike delivery. The [remaining
trials](STATUS.md#resume-with-a-controlled-hit-and-retain-spell-combat-for-acceptance)
still require a clean A.
