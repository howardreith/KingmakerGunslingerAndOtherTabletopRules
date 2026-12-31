# Review 4 | Spellstrike trial corrections | 2026-12-20

**Open. No native result.** The [three-file change](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/compare/aebc10f5db202ab08678b683500e45751ac8fa30...0186508e6f5f99b623e2f924f177b51986819126)
affects only the isolated loader fixture and its tests. No gameplay,
observer, reader, session admission or save changes were made in this revision.

## Windows stop

The read-only preflight took 0.78 s. `Assert-KmgNotRunning` stopped it at
`scripts/RuntimeHarness.Common.ps1:10 char:9` with
`Pathfinder: Kingmaker is running (PID(s): 59640).` Exit code 1.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command '$ErrorActionPreference = [System.Management.Automation.ActionPreference]::Stop; . ./scripts/RuntimeHarness.Common.ps1; . ./scripts/RuntimeAutomation.Common.ps1; Assert-KmgSteamAppId 640820; Assert-KmgUnelevated; Assert-KmgNotRunning; $null = Assert-KmgSteamExecutable $script:KmgSteamExecutable; Assert-KmgProcessOwner -ProcessId (Get-Process -Name steam).Id -ExpectedOwner ([Security.Principal.WindowsIdentity]::GetCurrent().Name) -Label Steam; Write-Output Owner-verified'
```

The existing process was left untouched. The [previous Steam ownership failure](REVIEW-3.md#windows-stop)
was not retested past this guard. No Cloud check, lease, fixture access,
candidate staging, game launch or restoration took place. A–D and both
conditional follow-ups remain unrun.

## What changed

- **F4.** [LevelArcher](../../tools/LoaderCompatHarness/SpellstrikeDeliveryProbe.cs)
  now calls `ApplySpellbook` between class mechanics and commit on each
  Magus level. The separate Mysterious Stranger level stays unchanged.
  Each commit checks the actual book's caster level. The probe refreshes
  slot capacity, prepares Snowball and Scorching Ray and checks the prepared
  book identity, CL 19 and spendability of both slots before combat. It
  checks which previously available first- and second-level slots were
  spent, by reference, after each attempt.
- **F5.** [SpellstrikeTurns](../../tools/LoaderCompatHarness/SpellstrikeAttempt.cs)
  accepts idle Preparing and Acting turns. UI waits, active commands and
  queued commands block action. Only the archer, target and known party
  may participate. Each turn is claimed once by reference. The probe
  rechecks the current unit and turn before driving or ending it. A
  pre-action interruption stops the comparison without issuing a retry.
- **F6.** `SpellstrikeAttempt` retains the actor's matching `RuleCastSpell`
  and checks the target, process context and **first weapon roll** after
  dispatch. It waits for the process to end, the command and queue to
  drain and the actor's active and newly queued projectiles to clear.
  A needs no cast. The probe keeps separate projectile and damage IDs even
  when rays share a roll. A missing cast or process stays pending through
  the 60-second limit. Failed, interrupted, duplicate or unbound casts
  leave `captureComplete` false. No attempt-level final HP or trial
  advancement follows a delivery timeout.

The local Kingmaker 2.1.7b reference confirms the book actions in
`ApplySpellbook.Apply` (0087, 0145), slot resizing in `Spellbook.Rest`
(0002), the idle Preparing path in `TurnController.Tick` (010F–0141),
the queued attack in `UnitUseAbility.OnAction` (0170) and the post-dispatch
roll assignment in `RuleAttackWithWeapon.LaunchProjectile` (00FA–010B).
`ProjectileController.AddProjectile` can add to `m_NewProjectiles`
(003C–0042) during an update. An empty public collection alone is insufficient.

## First guarded run

Resume only from a normal idle Windows session. Follow the
[isolated session procedure](REVIEW-3.md#resume-from-a-normal-authorized-windows-session)
with the **current** harness below, validated candidate and current intake.
Preserve Steam ownership, Cloud, installation, DLC, save, lease and exact
restoration checks. Use only the authorized copy of
`KMCS_AFTER_NORMAL_012_MODONLY.zks` with Call of the Wild. This is the
unstacked Mysterious Stranger 1 / Eldritch Archer 19 control. The reported
Eldritch Scion stacking provider is unknown.

1. Verify `casterLevel`, `prepared`, `canSpendFirst` and `canSpendSecond`.
   Inspect `turns` for party handoff and distinct setup and firing turns.
   A needs one weapon roll and its own projectile per attempt, no slot
   spend and positive physical damage on a controlled hit.
2. Follow [A–D acceptance](STATUS.md#resume-with-a-controlled-hit-and-retain-spell-combat-for-acceptance).
   Verify `slotsBefore`, `selected`, `slotsAfter`, `casts`, `projectiles`
   and `damageEvents` alongside the native trace. D requires physical
   damage and matching HP loss on the first spell-carrying pistol attack
   plus a separate Snowball event with its own HP loss. Capture completion
   cannot establish either damage result. Account for later attacks and
   withheld shots separately.
3. If D alone fails, repeat C with Spell Combat on. If D works, check
   Scorching Ray separately and account for each projectile, including
   misses. Review errors, cleanup and restoration even on an incomplete run.

## Offline evidence

The harness compiled in 10.54 s with the five existing warnings in Barbed Crab,
Turn Undead and Gun Chemist files. The [focused script](../../scripts/compatibility/loader-compat/Test-SpellstrikeFixture.ps1)
passed **79/79** checks in 1.07 s. These include 23 admission checks,
16 book and slot checks, 13 turn checks and 27 command, projectile and
delivery checks. It inspects the compiled level-up call order and exercises
the fixture with inert managed objects, including a 20-poll inter-ray gap.
It cannot demonstrate a real level-up, turn handoff, cast, hit or HP change.

During development an overly strict IL assertion missed the descriptor
getter before commit, then PowerShell passed an untyped projectile array.
The script now checks the relevant actions in sequence and uses typed
arrays. A preliminary 75-check pass preceded the final single-shot checks
and verification of the serialized ray records. Only the final run is
counted here. The diagnostic sources matched the earlier code, so no
product rebuild or broad regression run was performed.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 -SourceDir tools/LoaderCompatHarness -OutputDir artifacts/review4-8aea9d2ef -LoaderReferenceDir artifacts/references/loader
Copy-Item -LiteralPath tools/LoaderCompatHarness/Info.json -Destination artifacts/review4-8aea9d2ef
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Test-SpellstrikeFixture.ps1 -HarnessDir artifacts/review4-8aea9d2ef
git diff --exit-code 07860b64a HEAD -- src scripts/Read-SpellstrikeDelivery.ps1 scripts/Test-SpellstrikeDelivery.ps1
git diff --abbrev=9 --output=../firearm-spellstrike-213-review4-fixture.patch 22a1d617361197c55c04b4650c9cb5b9b41f182c e527c5504002eebead7b61cc95c8f8fccffecdbe
```

| Item | Identity |
| --- | --- |
| Local code commit | `e527c5504002eebead7b61cc95c8f8fccffecdbe` |
| GitHub code commit | `0186508e6f5f99b623e2f924f177b51986819126` |
| Shared tree built and tested | `8aea9d2ef9e8b074062be5d320670ebeadea5294` |
| Harness source tree | `2d8871461fd357c12290f921b45fa7a6dbe91357` |
| SpellstrikeDeliveryProbe.cs blob | `14555a4bec2eb4171819459b96f54761551ff238` |
| SpellstrikeAttempt.cs blob | `9993da6abda0fb2b45e9ffc81e9398dd6a77783f` |
| Test-SpellstrikeFixture.ps1 blob | `c166e987c922fa078b5dc2c91ffd496ad2f0a1c1` |
| Unchanged session blob | `98fece8f655528fb05884129d2495c514ffeeaff` |
| Fixture diff SHA-256 against Review 3 | `9f4c8909df8936b4580228460c3c1be4aab9afca7b518e771240c0b4abaed0e5` |
| Harness DLL SHA-256 | `0ec29aad1f8f4a2191f0bee5eac37ccdaa4ca9fd6607630da80309e7cc60f6b9` |
| Harness MVID | `ee624525-7bba-468f-a9d2-808511aaf13a` |
| Local fixture.log SHA-256 | `7090937c6d94090c959d62f8829aea4b57e9256e2298f4e0368cab1f3c867c44` |
| Local build.log SHA-256 | `54ef8cccda167ec7eefe6d9e410fa2684ff1349b9671960f06cf5c463de73901` |
| Assembly-CSharp.dll SHA-256 | `3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb` |
| CallOfTheWild.dll SHA-256 | `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915` |

<details>
<summary>Individual offline results</summary>

```text
Harness SHA256 0EC29AAD1F8F4A2191F0BEE5EAC37CCDAA4CA9FD6607630DA80309E7CC60F6B9
PASS One mod-only copy, CotW and only the initial comparison by default
PASS Controls
PASS Crossbow follow-up
PASS Ray follow-up
PASS Wrong fixture
PASS Baseline
PASS Working
PASS Missing fixture
PASS Unrelated save path
PASS Wrong profile
PASS Wrong run
PASS Unrelated evidence
PASS Missing provider check
PASS Unknown selection
PASS Additional parameter
PASS Additional step
PASS Additional condition
PASS Save request
PASS Continue on failure
PASS Failure designated success
PASS Exit disabled
PASS Recorded fixture hash
PASS Wrong fixture hash
PASS Compiled Magus level applies spellbook between class mechanics and commit
PASS CL 19 with first and second levels prepared
PASS Underleveled book
PASS Spontaneous book
PASS Different book
PASS No first-level slot
PASS No second-level slot
PASS Ordinary attack spends nothing
PASS Unspent selected slot
PASS Spent second-level slot
PASS Ray spends its selected slot
PASS Wrong spell spent
PASS Unexpected spend on ordinary shot
PASS Double spend
PASS Snowball spends its selected slot
PASS Selected slot disappeared
PASS Unknown unit cannot pass
PASS UI blocks pass
PASS Active command blocks pass
PASS Queue blocks pass
PASS Pass idle Preparing party member
PASS Never pass twice
PASS UI blocks archer
PASS Queue blocks archer
PASS Active command blocks archer
PASS Drive idle Preparing archer
PASS Acting transition cannot reissue
PASS Ignore noninteractive state
PASS Drive fresh Acting archer
PASS Command still running
PASS Pre-action interruption terminates incomplete
PASS No reissue on interrupted turn
PASS Post-action interruption terminates incomplete
PASS A needs no cast
PASS A without a projectile is insufficient
PASS A has exactly its own projectile
PASS A rejects a different roll
PASS Active command prevents completion
PASS Weapon attack still queued
PASS Idle spell command without cast stays incomplete
PASS Other spell is not the selected cast
PASS Other caster cannot satisfy capture
PASS Failed cast is explicit
PASS Missing execution process stays incomplete
PASS First ray in flight
PASS Twenty empty polls between rays cannot close the attempt
PASS New projectile outside public list prevents completion
PASS A rejects extra projectiles
PASS Two distinct ray records with one roll and no duplicate impacts
PASS Queued follow-up after process end
PASS Active follow-up after process end
PASS Later attack cannot replace first
PASS Wrong target rejected
PASS Different process context rejected
PASS Bound ended cast, no commands, queue or projectiles
PASS Multiple matching casts rejected
79 offline checks passed. No save access or native trials.
```

</details>
