# Review 1 evidence | 2026-12-20

**Open. No native captures.** The [controlled trials](STATUS.md#resume-with-a-controlled-hit-and-retain-spell-combat-for-acceptance)
remain unrun. This checkpoint tests whether the observer can distinguish
outcomes when given known inputs. It cannot establish what happened to the
reporter's pistol round.

## Windows stop

The read-only guard stopped after 0.35 s at `Assert-KmgNotRunning`,
`scripts/RuntimeHarness.Common.ps1:10 char:9`. The error was
`Pathfinder: Kingmaker is running (PID(s): 49872).`

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command '$ErrorActionPreference = [System.Management.Automation.ActionPreference]::Stop; . ./scripts/RuntimeHarness.Common.ps1; . ./scripts/RuntimeAutomation.Common.ps1; Assert-KmgSteamAppId 640820; Assert-KmgUnelevated; Assert-KmgNotRunning; $null = Assert-KmgSteamExecutable $script:KmgSteamExecutable; Assert-KmgProcessOwner -ProcessId (Get-Process -Name steam).Id -ExpectedOwner ([Security.Principal.WindowsIdentity]::GetCurrent().Name) -Label Steam; Write-Output Owner-verified'
```

No interaction with the running process, lease, staging, save access, Cloud
change, launch or restoration took place. Steam ownership was not reached.
The earlier owner probe failed at `Get-CimInstance` with access denied
(`0x80041003`). The earlier isolated loader check below could not see
`HKCU:\Software\Valve\Steam`. Windows refused the outside-sandbox retries
with `Access is denied. (os error 5)`.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command '. ./scripts/compatibility/loader-compat/LoaderCompat.Common.ps1; Assert-LcPreflight; Write-Output Preflight-OK'
```

Resume only in a normal authorized session after the game exits. Recheck
Steam 640820, owner, entitlements, Cloud and save isolation. Require the
guarded request, lease, validated candidate, current installation snapshot
and exact restoration in [the runtime procedure](../../docs/WIN10-AUTONOMOUS-RUNTIME-TESTING.md).
A dedicated isolated fixture is still needed. Leave the baseline and all
human saves untouched. A preflight pass alone cannot authorize UI input.

## Revision and evidence

The [code checkpoint](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/commit/cacf481210e77130547565b84313205f4d4d3bdc)
and local `27898b61188a3fd6b1e717f0c33d2aa681ce5493` have identical Git
trees. GitHub created separate commits with the owner's approval after
the guarded push could not connect to GitHub on 443 and Windows denied
the retry with error 5. Documentation follows the code checkpoint.

| Item | Identity |
| --- | --- |
| Reported base | `v0.0.213` at `cdae2395c1c4fb3c1322236f2b85f0255492efe9` |
| Production compilation and focused tests | `644dbc918219107ab0c94dbc45d433e199753894` |
| Same source tree at build and final reader run, `git rev-parse HEAD:src` | `9722bd06968655fec1c899de8737ed2cf18e4596` |
| Compiled [observer](../../src/KingmakerGunslinger/Diagnostics/CombatTracePatches.cs) blob | `192bec3d33de7b57440449d84e145804ced293fb` |
| Diagnostic KMG DLL SHA-256 | `f2f952385a271a480d9c7556792dac206127c0af420980dfb1ae7d2854602a1d` |
| DLL MVID | `71031df6-4bf7-4955-ab73-7f565088d901` |
| [Managed tests](../../scripts/Test-SpellstrikeDelivery.ps1) blob | `8530318540bf3fd0a1cc8563fb447cb2d9edf3e4` |
| [Reader](../../scripts/Read-SpellstrikeDelivery.ps1) blob | `19d4e9a82758c141c51caeb94495d8715eaa848d` |
| Local and GitHub code checkpoint tree | `a012d37007c843a420124923c8fea43cebe3f8e6` |
| Code diff SHA-256, `git diff v0.0.213 27898b611 -- scripts src` | `b71897941e079fdedffa5f68755bf1dd975ed919065a46841940a107492dc737` |
| Synthetic log SHA-256, UTF-8 with BOM and CRLF | `86c9ccf312d10549a70ce1c3ea39b94106169e5bcba816693b0a1780140c8587` |

The focused build used the pinned UMM 0.31.1 and Harmony12 1.2.0.1.
The managed run checks the installed game, CotW and Harmony12 hashes before
loading. Kingmaker 2.1.7b MVID was `07fa1e4d-8618-41b3-9b8d-faa17d3b26f7`
and CotW 1.14.4c-2.1 MVID was `8caab254-aacf-4811-8093-44b9184e6e53`.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Invoke-KmgGate.ps1 -Filter 'trace.,discharge.,misfire.,paper-reload.,paper-full-attack.,paper-misfire.,gun-chemist.flare-outcomes' -TimingPath artifacts/review1-644dbc918/timing.jsonl
git diff --exit-code 644dbc918 27898b611 -- src
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Test-SpellstrikeDelivery.ps1 -ShowSynthetic
git diff --check v0.0.213
```

Compilation took 20.8 s and the focused run passed 46/46 in 0.6 s. The
first managed attempt stopped after 18 checks in 0.75 s. A void reflection
call added an empty line to a sample. The fixture now discards that return.
After reader and test changes only, 40/40 passed in 1.32 s using the same
hash-verified DLL. No broad suite, packaging or release qualification ran.

## What the nine synthetic shots exercise

The tests use actual rule objects and the compiled formatter. They supply
actor state, roll outcomes, discharge receipts, impact results, callback
order, HP, timestamps and illustrative blueprint IDs. They neither execute
the native deflection check nor install Harmony. There is no natural roll,
automatic reload, live spell cast or HP application in these samples.

The same saved log replayed through the file reader in 0.39 s. For example,
in synthetic attack 14 the spell on projectile 20 produced event 19
(cold 12, HP 100 to 88). Weapon projectile 16 queued resolve 17 and damage
18. Only event 18 was counted for that weapon (physical 6, HP 88 to 82).
Both had roll 15 and item 1. Either impact can arrive first.

| Synthetic attack | Input | Weapon events | Weapon final | Spell events |
| --- | --- | --- | --- | --- |
| 7 | Ordinary | 1 | 6 | 0 |
| 14 | Both toggles | 1 | 6 | 1 |
| 21 | Feature, false result, two seconds elapsed | 1 | 6 | 1 |
| 28 | Feature, false result, six seconds elapsed | 1 | 6 | 1 |
| 35 | True deflection | 0 | No resolve | 1 |
| 42 | 6 physical against effective DR 10 | 1 | 0 | 1 |
| 49 | Physical immunity | 1 | 0 | 1 |
| 56 | Shared miss | 0 | No hit | 0 |
| 60 | Spell consumed 3 temporary HP and 9 HP | 1 | 6 | 1 |

For the saved synthetic log, run from the reviewed checkout with the log path
adjusted to the extracted handoff.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Read-SpellstrikeDelivery.ps1 -Path ./synthetic.log -AttackId 14 -ExpectedMvid 71031df6-4bf7-4955-ab73-7f565088d901
```

For a future native trial, retain the candidate source tree, package and
installed DLL hashes, MVID, unedited capture and its hash, process capture ID
and per-attack receipts together. Use the **verified installed** DLL's MVID
and actual attack ID. The reader joins one attack at a time and rejects
mixed captures, observer faults and incomplete evidence. Review the raw
lines on any error. Missing evidence does not establish zero damage.
The reader cannot establish eligibility, identify an attack never scheduled,
or approve a trial. Check [the trial criteria](STATUS.md) independently.

The impact postfix consumes the Boolean by value. It never calls the native
check again. Only a false result with the feature and matching target permits
a read of the cooldown window. The comparison mirrors
`UnitCombatState.TryDeflectArrow` IL 0038-0057. Cooldown reports state,
not a proven reason for every false result. A true result changes the
timestamp and skips weapon resolve. For a resolved zero, the reader only
attributes DR to one unhalved, nonimmune physical component with sufficient
effective reduction and matching totals. Other zeros require inspection.

## Individual results

The earlier [published tree](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/commit/d5e34c8dbfe5199f2ab977e73c7b608ca753df53)
matches local `fe22de5a08f9163233a5b2a8f7a9955993e71183` at tree
`594c681565731134fe5e0c6ab33a5aa1cc507d53`. Its verified local bundle
lists only `refs/heads/codex/firearm-spellstrike-213` at that commit and
requires `cdae2395c1c4fb3c1322236f2b85f0255492efe9`. The initial
enhanced build was `378c9b400` as recorded in [the initial run](STATUS.md#initial-reproduction-record).

These are the individual PASS lines extracted from the two pairs of logs.
Both focused outputs matched line for line. The first 19 managed results
also matched. The two runs retain their separate build and timing records.

### Focused results on each build

```text
PASS paper-reload.action-matrix
PASS paper-reload.no-fallback
PASS paper-reload.atomic-sources
PASS paper-reload.transaction-success
PASS paper-reload.state-failure-rollback
PASS paper-reload.mixed-identity-rejected
PASS paper-full-attack.reload-branches
PASS paper-misfire.authoritative-order
PASS paper-misfire.central-consumers
PASS gun-chemist.flare-outcomes
PASS discharge.loaded-normal
PASS discharge.loaded-broken
PASS discharge.multiple-rounds
PASS discharge.empty-normal
PASS discharge.empty-broken
PASS discharge.wrecked
PASS discharge.null-state
PASS discharge.result-fired-validation
PASS discharge.result-empty-validation
PASS discharge.result-wrecked-validation
PASS discharge.result-unknown-status
PASS discharge.result-null-state
PASS discharge.result-format
PASS misfire.natural-one-forces-miss
PASS misfire.natural-two-forces-miss
PASS misfire.above-threshold-preserves-hit
PASS misfire.above-threshold-preserves-native-miss
PASS misfire.threshold-twenty
PASS misfire.decision-format
PASS misfire.invalid-roll-zero
PASS misfire.invalid-roll-twenty-one
PASS misfire.zero-threshold-natural-one-native-miss
PASS misfire.invalid-threshold-twenty-one
PASS state.misfire.normal-to-broken
PASS state.misfire.broken-to-wrecked
PASS state.misfire.wrecked-rejected
PASS trace.native-marker-ignored
PASS trace.ambiguous-marker-ignored
PASS trace.exact-firearm-starts
PASS trace.child-joins-parent
PASS trace.duplicate-callback
PASS trace.unrelated-child-ignored
PASS trace.weapon-root-completes
PASS trace.attack-roll-root-completes
PASS trace.reset-clears-active
PASS trace.id-source-must-be-unique
```

### Managed results on each build

```text
PASS Deflection postfix observes the Boolean by value
PASS Tracing starts off
PASS CotW preserves an already eligible spell
PASS Basic pistol catalog supplies 1d8
PASS Melee and zero dice fail the two weapon gates
PASS Ranged donor with pistol dice passes both weapon gates
PASS PaperCartridge consumes one round without forcing a miss
PASS PaperCartridge retains the packet, Half=False
PASS LooseBasic consumes one round without forcing a miss
PASS LooseBasic retains the packet, Half=False
PASS FlareCartridge consumes one round without forcing a miss
PASS FlareCartridge retains the packet, Half=True
PASS Same item and roll, distinct packets and projectiles
PASS Wrong packet on the same projectile fails identity check
PASS DR 0 gives 1,2,3,4,5,6,7,8, separate cold value stays 12
PASS DR 5 gives 0,0,0,0,0,1,2,3, separate cold value stays 12
PASS DR 10 gives 0,0,0,0,0,0,0,0, separate cold value stays 12
PASS Immunity stays distinguishable from reduction
PASS Missing packet or changed hit stops resolution even with a stored projectile hit
```

### Additional managed results on the Review 1 DLL

```text
PASS One ordinary application
PASS Separate physical and cold callbacks with both toggles supplied
PASS True deflection has no weapon resolve or zero-damage application
PASS Feature on cooldown is distinct from deflection, exact round expires
PASS DR consumes a resolved physical packet
PASS Immune zero is not classified as DR
PASS Shared miss counts no application
PASS HP and temporary HP retained on each event
PASS Neighboring attack cannot add another application
PASS Reject duplicated weapon application
PASS Reject missing impact
PASS Reject mismatched resolve damage
PASS Reject unrelated spell
PASS Reject unexplained HP delta
PASS Reject missing temporary HP
PASS Reject unbound packet projectile
PASS Reject repeated spell projectile with another event ID
PASS Reject swapped impact
PASS Reject deflected weapon that also resolves
PASS Reject different DLL
PASS Reject observer fault
```
