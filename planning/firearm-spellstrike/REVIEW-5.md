# Review 5 | First native setup and isolation follow-up | 2026-12-20 EST

**Open. No shot observed.** One guarded game session reached a prepared
archer and a loaded pistol. It stopped before A's firing turn. No weapon
or spell damage comparison is possible. The revised fixture has passed
offline checks only. No gameplay or damage handling changed.

## First guarded session

Session `20261221T000218Z-owner-0.33.0-firearm-spellstrike` ran for 122 s in Kingmaker
(145.46 s including orchestration). It failed in the wait for A's firing
turn. The session's active mods were Tabletop Expansion 0.0.213,
Call of the Wild 1.14.4c-2.1 and KmgLoaderCompatHarness 0.1.0 on UMM 0.33.0.0.
The disposable Mysterious Stranger 1 / Eldritch Archer 19 had no Eldritch
Scion stacking provider. The fixture hash matched
`0be64b3f58a0e0bea1b4951f0f6d145e27fd72e6da566acbf5b0b4aff8eda249`.

| Native observation | Evidence |
| --- | --- |
| Prepared Magus book | `5d8d04e76dff6c5439de99af0d57be63`, CL 19 |
| First and second levels | Snowball and Scorching Ray both at index 0, available and spendable |
| Party handoff | Round 1 turn 5 passed a Preparing anchor. Round 2 turn 7 passed the Acting dummy. Turn 8 reached the Preparing archer. |
| A setup | Reload succeeded. Paper Cartridges went from 32 to 31. The pistol went from empty to one Paper round in Normal condition. |
| Stop | `Unexpected combatant or changed turn during isolation.` No firing turn, attack roll, projectile, damage event or delivery trace was recorded. |

The old check threw before recording the rejected turn. It cannot identify
a specific unit or prove a bystander entered combat. The player log also
reported null references in `BugReportCanvas.OnEnable` and the combat-end
`SelectionManager.MultiSelect` callback. Neither was a spell execution.
There was no cast. The probe reported no cleanup failures. Registry readback
matched intake, owner saves and installation were unchanged and the lease
completed without recovery.

## Narrower fixture

The [harness change](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/compare/610db2407079a5391b0dabc4f7edaf8ff3e46a65...8b1b5d08f7501d42066adc27caffb0367b673073)
records the turn, unit, blueprint, bystander membership, active command
and queue count before rejecting an unknown participant. A changed turn
has its own error. The guard still refuses to pass an unknown unit.

In Kingmaker 2.1.7b, `UnitCombatJoinController.TickUnit` checks
`IsIgnoredByCombat` both for the joining unit (IL 0026–0032) and each
member of its group (00D3–00E1). In the disposable scene only, the probe
temporarily sets this flag on existing non-party bystanders with a view.
It excludes both witnesses and refuses a bystander already in combat.
It leaves existing holds alone, releases its own hold on each exit and
reports missing or extra holds. No bystander command is cancelled.

The revised harness compiled in 6.70 s with the five prior warnings.
All 84 offline checks passed in 0.82 s, including the original 79 and
the following five using native managed `CountableFlag` instances.

```text
PASS Bystander excluded from native combat joins
PASS Leave existing combat hold untouched
PASS Bystander flag restored
PASS Report changed hold and preserve foreign retain
PASS Do not release a lost hold
```

## Validation history

The sandboxed Steam owner query failed with HRESULT `0x80041003`. The
same [owner check](REVIEW-4.md#windows-stop) passed in the normal Windows
session. The loader's `Assert-LcPreflight` passed with Cloud disabled for
640820. The isolated copy's game and Call of the Wild assemblies and the
archived Review 4 harness, MVID, manifest, diff and test log matched the
[reviewed identities](REVIEW-4.md#offline-evidence).

Before producing the first package the default private bundle lacked
`Managed/UniRx.dll` (1.40 s), the Windows Python alias was inaccessible
(1.17 s) and the normal session refused the sandbox-owned checkout
(0.55 s). The 2026-12-17 refreshed bundle matched the install. The build
used the local Python 3.14.7 executable ahead of the alias. The normal
session trusted only that checkout for the invoking process and checked
the exact commit and tree. No global Git setting changed.

The first repository validation stopped at the Sprint 22
`missing-ui-development.zip` predicate (188.56 s). Its isolated test
passed all 57 predicates (2.22 s). The underlying exception was not
retained and the cause is unknown. A PowerShell script-block invocation
then stopped at the first Python test's output (1.10 s). The subsequent
command-line run passed the repository checks, 46 selected tests and strict
package validation (323.13 s). Earlier partial attempts were retained.
No broad domain suite or release qualification was requested.

## Revised package and Windows stop

The first build of the revised fixture stopped after 179.52 s. This time
the exception chain showed why the missing-package assertion failed.
`Assert-KmgNotRunning` at `RuntimeHarness.Common.ps1:10` ran before
the intentional missing-file check in `Invoke-Sprint22InstalledStack.ps1`.
Kingmaker was active in another lab. The test passed with the host idle.
The final build took 361.35 s, passed 46/46 selected tests and passed strict
package validation.

After the lab handoff, the execution service rejected the Windows process
for the revised session and then the read-only guard retry. Both returned
`Failed to create unified exec process: Access is denied. (os error 5)`.
Neither command began. This was before checking Steam ownership again.
There was no second session log, lease, staging or game process. The shared
and loader locks and session journal were absent. The original session
remains the only native observation.

## Resume from the validated producer

Coordinate a free lab slot. Use the original local producer checkout
`artifacts/rs213` at `codex/firearm-spellstrike-213-r5-candidate`
(`53c1528f1a8e4fa33f565609a6d2b00fe14a8016`), with a clean
status and the revised package and harness identities below. The local
review branch subsequently changes files under planning, which the package
validator treats as material. Use the retained producer to reuse its package.
Verify the checkout, current intake and exact fixture hash again. From the
normal unelevated session require all [Steam and isolation checks](REVIEW-3.md#resume-from-a-normal-authorized-windows-session),
including Cloud, DLC, lease, installation, save and restoration checks.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/firearm-spellstrike.json -LoaderProfile owner-0.33.0 -CandidateZip artifacts/development-candidates/firearm-spellstrike/53c1528f1a8e/KingmakerGunslinger-0.0.213-development-firearm-spellstrike-53c1528f1a8e.zip -CandidateDevelopmentPurpose firearm-spellstrike -HarnessDir artifacts/review5-877c1d310
```

Confirm every bystander hold was released. Inspect the actual firing turn
and one weapon projectile for A before interpreting [A–D](STATUS.md#resume-with-a-controlled-hit-and-retain-spell-combat-for-acceptance).
Match the process capture ID, MVID, roll, projectile and queued damage
identities. In D require positive physical damage and the corresponding HP
loss on the first spell-carrying attack and a distinct Snowball event with
its own HP delta. Inspect the player and UMM logs for errors.
`AbilityExecutionProcess.Tick` also sets `IsEnded` on exception at
00F9–0100. A failed execution, incomplete trace or unexplained HP change
leaves the result unresolved even if `captureComplete` is true.

## Commands and artifact identities

Use each row at its own producing commit. The original session used the
[Review 4 harness](REVIEW-4.md#offline-evidence). For the revised harness,
the candidate admission check covers harness and script edits as material
inputs (`scripts/ReferenceProvenance.Common.ps1`). The reviewed product,
trace reader, session request and fixture hash checks are unchanged.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Build-Local.ps1 -DevelopmentPurpose firearm-spellstrike -DevelopmentTestFilter 'trace.,discharge.,misfire.,paper-reload.,paper-full-attack.,paper-misfire.,gun-chemist.flare-outcomes' -ReferenceBundleDir 'C:\Dev\KingmakerGunslingerLab\private\refresh-2026-12-17\extracted\KingmakerGunslinger-private-build-references'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 -SourceDir tools/LoaderCompatHarness -OutputDir artifacts/review5-877c1d310 -LoaderReferenceDir artifacts/references/loader
Copy-Item -LiteralPath tools/LoaderCompatHarness/Info.json -Destination artifacts/review5-877c1d310
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Test-SpellstrikeFixture.ps1 -HarnessDir artifacts/review5-877c1d310
```

For the first run, after the Steam and Cloud checks, the isolated runner used

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/firearm-spellstrike.json -LoaderProfile owner-0.33.0 -CandidateZip artifacts/development-candidates/firearm-spellstrike/edb5fec86c6b/KingmakerGunslinger-0.0.213-development-firearm-spellstrike-edb5fec86c6b.zip -CandidateDevelopmentPurpose firearm-spellstrike -HarnessDir artifacts/review4-8aea9d2ef
```

| First run artifact | Identity |
| --- | --- |
| Local producer | `edb5fec86c6bcd56e4582b7b7d0ae41038b44327` |
| Matching GitHub revision | `610db2407079a5391b0dabc4f7edaf8ff3e46a65` |
| ZIP SHA-256 | `9e50599b2cb459e2b6d428bb716cccc5b01a1d2356e76880ff32865d274b2f6e` |
| Receipt SHA-256 | `3bb11278a9388bbcc4fc78ee3680cd1ab76df8654e324adae3914c5fdb3aaf20` |
| Candidate and loaded DLL SHA-256 | `b541e4ad6ff3f03b2e81063305aeb470f9155a7617c65c9be2aa611ea411393c` |
| Candidate and observed MVID | `fdfe8126-7749-4569-bb55-cafda26f3a36` |
| Capture | `2f2fbc3afa9941ceaf7efb317fcd0319` |
| harness-result.json SHA-256 | `ebe4298f6be8c6e7c40ea936926e23ac10b454ead559ed811fa5b718e8878a94` |
| loader-identity.json SHA-256 | `534d1694fc876ce6cc840a03d662cd2d0f0043008bb295c1953bf15c590f3c5d` |
| player-log.txt SHA-256 | `c235a135492851249b345e81df537958b1101a23390559a54f2b08ea36033848` |
| umm-log.txt SHA-256 | `bc84b072e2c877d6e32b86619cf739d2914f24717e8dfa6d9fce89a46b78753f` |
| session-summary.json SHA-256 | `bde8839528a732c873f5c1e413db5bf1e672c5f464a7d670327bbf5a7e39cebe` |

| Revised fixture artifact | Identity |
| --- | --- |
| Local code commit | `53c1528f1a8e4fa33f565609a6d2b00fe14a8016` |
| GitHub code commit | `8b1b5d08f7501d42066adc27caffb0367b673073` |
| Shared tree | `877c1d310406ecc883c97b3a24208fd62c75a21d` |
| Harness source tree | `271fdf994b325391d2b1632b8066f5a7c8a61f57` |
| Fixture diff SHA-256 against Review 4, nine-character Git abbreviations | `2d8d1f49680351b4701bb4921fd71b9709d5195551b33b346ba33330ca94160a` |
| Harness DLL SHA-256 | `1de72cb8cd8568afab63360f886baca6013c63c27e5612c61e665d7634261983` |
| Harness MVID | `0532f5e5-13ed-4dd4-86ec-60dbfdc8dbcc` |
| fixture.log SHA-256 | `e3036a6c6a3d5aa345d31ea32ec3309981e6d88b09b9eafe4b6cc703855c73ce` |
| build.log SHA-256 | `54ef8cccda167ec7eefe6d9e410fa2684ff1349b9671960f06cf5c463de73901` |
| Revised ZIP SHA-256 | `77efa0a3d01105c7a9b14d43a193184330a8099f528504ae56d64051e6a59173` |
| Revised receipt SHA-256 | `380b68b814527cda667611b19044f03f43700e1de04f5d44d61868eaf8d39e12` |
| Revised DLL SHA-256 | `7d9f26fefb9a333c6e838fcc8ad7528fee041364f0de97293c3352ffbfd88c96` |
| Revised DLL MVID | `397a5f2a-1f0a-4a55-bd4b-4fad6dc25559` |

The DLLs have different embedded producer commits. Only the first was
loaded. Both receipts, binaries and raw session evidence stay local.
