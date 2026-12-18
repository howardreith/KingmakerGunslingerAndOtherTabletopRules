# Fix firearm refusal logging for issue #272

Open one draft PR against `master` in [KingmakerGunslingerAndOtherTabletopRules](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules) to fix [#272](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/issues/272). A refusal on one route must never reset another route’s timer or report its suppressed repeats. Leave gameplay and on-screen warnings unchanged.

The two proposed patches are based on [v0.0.214, commit 1e8488a79](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/commit/1e8488a793d6531af890e90d754465fc6585a8e6). Both applied in order to matching GitHub blobs and passed `git diff --check`. Compilation and domain tests are still pending. The instructions below also work without the patches if you implement the changes directly.

## 1. Prepare the worktree

Read `AGENTS.md` and `docs/VALIDATION-POLICY.md`. Verify #272 is still open and the shared log state still exists. Use a clean, dedicated worktree based on current `origin/master`, on a new branch such as `codex/272-refusal-log-by-route`. Preserve existing work. Keep the packet outside the worktree and set `$packet` to its extracted directory. Run the commands below from the worktree root in PowerShell. If the base has changed, inspect the differences and adapt the small changes by hand as needed.

## 2. Reproduce the failure

The first patch extracts the current single-route bookkeeping into `FirearmRefusalLog` in `FirearmUsePolicy.cs`, already compiled into production and the domain tests. It connects that code to `FirearmUseEligibility.Refused` and extends `FirearmShotIsRestrictedPerShot` in `PistoleroRepairsTests.cs`. The test drives the same stateful code used by the game.

```powershell
$first = Join-Path $packet '01-reproduce-272.patch'
git apply --check $first
if ($LASTEXITCODE -ne 0) { throw 'Inspect patch 1 against the current source.' }
git apply $first
if ($LASTEXITCODE -ne 0) { throw 'Patch 1 did not apply.' }
.\scripts\Invoke-KmgGate.ps1 -Filter 'pistolero-repairs.firearm-shot-restricted-per-shot'
```

Expect compilation to succeed and the assertion at 11 seconds to fail. The first controller line incorrectly inherits one attack repeat. Save the actual failure. A build error, zero selected tests or a different failure does not demonstrate #272. Keep this intermediate state local.

## 3. Fix and verify

The second patch gives each character a dictionary keyed by the exact route with ordinal comparison. Each route stores a timestamp and a 64-bit suppressed count. Only a logged line resets its route’s count. Reuse the three-second interval and backwards-clock handling from `ShouldWarn`.

```powershell
$second = Join-Path $packet '02-fix-272.patch'
git apply --check $second
if ($LASTEXITCODE -ne 0) { throw 'Inspect patch 2 against the reproduced state.' }
git apply $second
if ($LASTEXITCODE -ne 0) { throw 'Patch 2 did not apply.' }
git diff --check
if ($LASTEXITCODE -ne 0) { throw 'Resolve whitespace findings.' }
.\scripts\Invoke-KmgGate.ps1 -Filter 'pistolero-repairs'
```

Require production compilation and a passing focused run that includes the original failing test. The pinned base registers ten tests under this filter. Verify actual selection and counts.

| Seconds | Character | Route | Expected diagnostic |
|---|---|---|---|
| 10 | 1 | attack-construction | Log without a repeat field |
| 10.5 | 1 | attack-construction | Suppress |
| 11 | 1 | controller-attack | Log without a repeat field |
| 11.5 | 1 | attack-construction | Suppress |
| 12 | 1 | controller-attack | Suppress |
| 12 | 2 | attack-construction | Log without a repeat field |
| 13 | 1 | attack-construction | Log with `repeatsNotLogged=2` |
| 14 | 1 | controller-attack | Log with `repeatsNotLogged=1` |
| 16 | 1 | attack-construction | Log without a repeat field |
| 1 after clock rewind | 1 | attack-construction | Log without a repeat field |

Review the final diff for these invariants.

- Retain per-character weak ownership, unthrottled null-unit logging, the existing event name and fields, and the distinction between total refusals and logged refusals.
- Keep one banner timer per character across all routes. Preview and round-limit refusals stay silent on screen. A suppressed log entry must still reach the banner decision.
- Leave AI, firing eligibility, actions, ammunition, saves, dependencies, version files and release checks unchanged.

## 4. Deliver the draft

Commit the combined fix and regression test together. Push from the dedicated worktree using the repository’s prescribed command.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File C:/Dev/KingmakerGunslingerLab/codex-policy/Push-KingmakerGunslinger.ps1
```

Open a draft PR titled **Throttle firearm refusal logs independently per character and route**. Include `Fixes #272`, the observed failure, passing test count, commands, durations, commit SHA and deferred checks. Report the PR URL. Leave the issue open for merge. No game launch, installation, merge or release is requested.
