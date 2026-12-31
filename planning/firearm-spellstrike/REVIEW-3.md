# Review 3 | Isolated combat fixture | 2026-12-20

**Open. No live result.** The [Review 2 diagnostic](REVIEW-2.md) is unchanged.
The [fixture changes](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/compare/21f655eb9fcda33b54f54a4f0f5a38f610876ad1...0259cf80684c753da6d1f33bbc20f4893ecd8602)
live in the separate loader harness and its scripts. They have compiled and
passed offline request checks. Native setup, action timing, projectile delivery
and cleanup still require observation.

## Windows stop

The read-only check below took 0.63 s. The game was no longer running.
`Assert-KmgProcessOwner` reached `Get-KmgProcessOwner` at
`scripts/RuntimeAutomation.Common.ps1:3507 char:20`. Windows returned
`Get-CimInstance : Access denied` with `HRESULT 0x80041003`. The retry
outside the sandbox returned `Failed to create unified exec process: Access is denied. (os error 5)`.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command '$ErrorActionPreference = [System.Management.Automation.ActionPreference]::Stop; . ./scripts/RuntimeHarness.Common.ps1; . ./scripts/RuntimeAutomation.Common.ps1; Assert-KmgSteamAppId 640820; Assert-KmgUnelevated; Assert-KmgNotRunning; $null = Assert-KmgSteamExecutable $script:KmgSteamExecutable; Assert-KmgProcessOwner -ProcessId (Get-Process -Name steam).Id -ExpectedOwner ([Security.Principal.WindowsIdentity]::GetCurrent().Name) -Label Steam; Write-Output Owner-verified'
```

Steam ownership is unverified. No session, lease, save read, staging, launch
or restoration occurred. The isolated loader's Cloud check was not reached
in this attempt. The [earlier Windows record](REVIEW-1.md#windows-stop)
remains historical.

## What the fixture can test

The owner authorized only an isolated copy of `KMCS_AFTER_NORMAL_012_MODONLY.zks`
for this experiment. The [session](../../scripts/compatibility/loader-compat/sessions/firearm-spellstrike.json)
uses the existing loader lab's disposable profile, owner-0.33.0 loader and
Call of the Wild as its only other gameplay mod. It requests no save writes.
[Admission](../../tools/LoaderCompatHarness/HarnessRunner.cs) checks the
isolated path, run, provider step, allowed selection and
[recorded fixture SHA-256](../../docs/GUNSLINGER-SPRINT6-A2-BROWN-FUR-PERSISTENCE.md)
before loading. A missing DLC entitlement stops the load. The fixture hash
is a required input, not a claim that the file was available this session.

The [probe](../../tools/LoaderCompatHarness/SpellstrikeDeliveryProbe.cs)
uses two disposable actors and the native turn controller. It provisions
class mechanics for **Mysterious Stranger 1 / Eldritch Archer 19 without
Eldritch Scion**. The reporter's stacking provider is unknown. This is a
control build. Do not generalize it to the reported archetype stack.

- Fixture choices are DEX 18, INT 20, CHA 16, Rapid Reload (pistol), automatic
  reload and Paper Cartridges. The witness uses the actual Magus spellbook.
  The fixture supplies the prepared spell and refreshes that book between
  attempts. It checks the granted toggles and the native eligibility gate.
- A walkable lane separates the pair from bystanders. The stationary hostile
  dummy gets 5,000 extra HP. Both actors inherit the harness's immortality
  guard. The target must survive well above zero. Inspect the defense and
  component evidence independently. Natural rolls are neither seeded nor forced.
- A separate setup turn precedes each shot. The probe issues a single
  `UnitAttack` for A and a `UnitUseAbility` for the spells. It leaves the
  resulting attack sequence to the engine. It may wait through up to three
  attempts per comparison for a noncritical first hit. A broken gun,
  missing spell slot, unexpected combatant, missing shot or timeout can stop
  the probe earlier. Preserve the failing attempt before narrowing the case.
- Check the recorded cleanup list on every exit. The probe registers cleanup
  with the harness slot for success, timeout and error. The session still
  requires the outer lease and verified restoration of current intake.

## Resume from a normal authorized Windows session

1. Recheck Steam App ID 640820 and the owner probe above. Require the
   repository's Cloud, idle-host, loader, entitlement, save, installation,
   lock and restoration checks. Stop on any mismatch or unexpected UI.
2. Use the reviewed tree and the [development candidate procedure](../../docs/VALIDATION-POLICY.md).
   Only the following **plan** ran (0.27 s). A live run needs the validated
   candidate and matching receipt produced without `-PlanOnly`. The old
   diagnostic DLL and local review ZIP cannot serve as a runtime package.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Build-Local.ps1 -DevelopmentPurpose firearm-spellstrike -DevelopmentTestFilter 'trace.,discharge.,misfire.,paper-reload.,paper-full-attack.,paper-misfire.,gun-chemist.flare-outcomes' -PlanOnly
```

3. Build the harness as below. Use the repository's
   [isolated session runner](../../scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1)
   with the linked session file, `-LoaderProfile owner-0.33.0`,
   `-CandidateDevelopmentPurpose firearm-spellstrike`, the admitted candidate
   ZIP, the matching harness directory with its Info.json and the approved
   fixture directory. Keep automatic exit. Do not substitute a standalone
   launch, a personal save or the manual observation scenario.
4. Retain the session summary and installation and restoration receipts,
   candidate and deployed DLL hashes, MVID, loader identities, fixture hash,
   `01-spellstrike/harness/harness-result.json` and `01-spellstrike/umm-log.txt`.
   Verify the process capture ID and DLL MVID before using the [reader](../../scripts/Read-SpellstrikeDelivery.ps1)
   with each recorded `firstAttack` and follow-up attack ID. Keep all
   missing or contradictory evidence unresolved.
5. A successful harness run only supplies observations for the
   [A through D comparison](STATUS.md#resume-with-a-controlled-hit-and-retain-spell-combat-for-acceptance).
   Inspect D's **first** spell-carrying event for positive physical damage,
   no immunity, the corresponding HP loss and distinct Snowball damage
   with its own HP delta. Check all subsequent rolls, ammunition and
   reloads. The before/after counters are process-wide. They can flag a
   gap but cannot identify an individual withheld shot by themselves.
6. The default `comparison` is `controls`. Only after reviewing D, use the
   same guarded session with that single selection changed in a local
   session copy. If only D failed, use `crossbowCombat`. If D worked, use
   `scorchingRay`. Both use a fresh copy and newly created actors with
   the same setup. Verify the spell-specific trace and account for later
   rays separately.

## Offline evidence

The full loader harness compiled in 7.32 s with five warnings in unchanged
Barbed Crab, Turn Undead and Gun Chemist files. The first offline attempt
stopped after one check (0.51 s) because PowerShell had not loaded the game
reference. Loading it explicitly in the test script fixed the dependency.
The final 23 checks passed in 0.49 s using the same compiled harness.
They exercise the request and hash predicates with synthetic inputs, without
opening a save or starting the game. No product rebuild, broad suite or
release qualification ran.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 -SourceDir tools/LoaderCompatHarness -OutputDir artifacts/review3-1bc106f9c -LoaderReferenceDir artifacts/references/loader
Copy-Item -LiteralPath tools/LoaderCompatHarness/Info.json -Destination artifacts/review3-1bc106f9c
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Test-SpellstrikeFixture.ps1 -HarnessDir artifacts/review3-1bc106f9c
git diff --exit-code 07860b64a HEAD -- src scripts/Read-SpellstrikeDelivery.ps1 scripts/Test-SpellstrikeDelivery.ps1
```

| Item | Identity |
| --- | --- |
| Local harness compile commit | `1bc106f9c54d02c7361c4f84a8efdbf2d2543175` |
| Harness source tree at compile and test | `ce43b645d7516ff9b1ef11f32a592889759828c2` |
| Local final test commit | `23cd216368dff18e3c1f224825d0715e883faeba` |
| GitHub fixture commit | `0259cf80684c753da6d1f33bbc20f4893ecd8602` |
| Shared fixture checkpoint tree | `ce2674622c101fa86d2f345781fdd34b14cb2903` |
| Harness DLL SHA-256 | `566674121b7d9dff32a11a8a02eedcf38bed29ddac2d663ab567f8e031eb9220` |
| Harness MVID | `a8f4b3aa-041a-4383-9b5d-85302bd00e34` |
| Session blob | `98fece8f655528fb05884129d2495c514ffeeaff` |
| Test script blob | `1d184c6c0c6b0f8e16bdcff0d85988603cb7d96f` |
| Fixture diff SHA-256 from local `9186bc03e` | `c4eb567031eba9cb5e11d68e316b77d45912afa684c692db7ed62a1e9d47037d` |

### Request check results

```text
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
```
