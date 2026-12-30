<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r07-request part=1/1 sha256=7f1dcd3c5d229d7ce4221fa19f3688cf726c0f580feba22b19c44fd796023dcf -->
### Claude — review request — round 7 — candidate `3f65e5889f`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-performance-20261229103430-76d3-r07-002072` |
| Checkpoint | `final` (final) |
| Candidate H | `3f65e5889fe5be2c4036c5815614bf27d3c86931` |
| Target B (`master`) | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Merge base M | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Mission | `tabletop-performance-review-3-mission` sha256 `f4df816228` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `7a52d4bc-7a55-4a59-85c0-4141da822d2e`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Correction of R4-F1 at its root: the substitute is a function in the fixture's own script scope. It is never global, so there is nothing to put back; the worker process and its parameter are gone. Dot-sourcing is refused, and a separate Boolean does not bind. Only the two test scripts and the record changed. Self-review: searched both files for any remaining global definition; the fixture has none, and the only one in the cleanup test is its controlled observer. No game, no build, no write to the installed game, its registry key or its backups. Another session's suites loaded the processor fully during these tests, so their durations are longer than usual.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | under 10 s | 16 of 3,611 registered domain tests, the ones of the test harness: 0 failed. Not the complete suite. |
| scripts/compatibility/Test-OwnerConfigurationProtection.ps1 | no | pass | 221 s on a fully loaded processor (14 s before) | 49 checks. Real runner, Mods transaction, leases and Params.xml receipts in a temporary folder with a registry key of its own; build checks, deployment and game are stand-ins. Not a native run. |
| scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1 | no | pass | 208 s on a fully loaded processor | 31 checks in one shared host. Normal end and injected failure with the original command, with a global observer, and from a caller with a local substitute over either. `& $fixture -InjectFailure $true`, `& $fixture $true`, `& $fixture 1` and dot-sourcing: refused, and the original command or the observer resolves afterwards. |
| these tests on copies, each with one rule taken out | no | pass | under 1 min | Every one is noticed: six at 66d36ee08, four at 40e3715ee, three now: a global substitute, no refusal of dot-sourcing, a fixture that sees a game. |
| scripts/compatibility/Test-FeatureModuleCompatibilityParameters.ps1; Test-SuggestionProfileSelection.ps1; Test-ExpandedSummoningCompatibilityProfiles.ps1; Test-KingmakerCompatibilityProfile.ps1; scripts/Test-UmmParamsProtection.ps1 | no | pass | under 1 min | Four other script tests of the area fail as they do on e722fdd9e; the handoff names them. |
| domain tests of the files that read the runner | no | pass | 6 s | 142 of 3,611 registered, 0 failed. |
| complete domain suite at the present head | no | not_run | 0 s | The validation time of this round was used up. The last complete run was at a3a48a4cf: 3,608 registered, 3,606 passed, 0 failed, 2 not applicable. The mod source is the same. |
| DATA block on bt-fix-327: ownership-checks, disposable-acadamae-graduate, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate | no | pass | 1,836 s with the build | Source d11cb3c0e, harness ab736eee; not the harness of the present head. 36 s over the limit; about 800 s over (another session loaded the processor) with the later checks. Ifrit, advanced Ifrit, Sylph and Nereid were not started. No timing. |

**Repair diagnosis for R4-F1**
- underlying blocker — The fixture replaced Get-Process in the global scope, which belongs to the session of whoever runs it. Every repair then depended on something undoing or avoiding that replacement on every path.
- why repairs failed — First: the removal by 'function:global:' did nothing and gave no error. Second: saving and putting back read the function visible to the caller, so a caller-local substitute was written globally. Third: the global replacement stayed and was only moved to a worker process, whose own parameter could be filled by a stray positional argument in the caller's session. Each repair closed one path to the replacement and left the replacement.
- required property — No path through the fixture, whether it ends normally, fails, refuses or is called in an unusual way, may change which Get-Process the calling session resolves once the call has returned.
- changed approach — Nothing global is replaced any more. The substitute is a function in the fixture's own script scope: the runner and its helpers are called from there and resolve it dynamically, and it ceases to exist with the script. No saving, no putting back, no worker mode, no extra parameter. The one call form that shares the caller's scope, dot-sourcing, is refused before the function is defined. Nearest neighbours checked: a separate Boolean after the switch and alone, a number, dot-sourcing with and without the switch, each from the session's scope and from a caller with a local substitute, over the original command and over a global observer.
- new evidence — Test-OwnerConfigurationFixtureCleanup.ps1 at this commit: 31 checks pass in one shared host. With only the substitute changed back to global it fails at 'the original command is there after a failure'; with only the dot-sourcing refusal taken out it fails at 'dot-sourced is refused'. See scripts/compatibility/Test-OwnerConfigurationProtection.ps1:31, scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:42, scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:67. The runner still uses the scope-local substitute: a fixture that reports a game makes the protection refuse, and all 49 protection checks pass.

**Evidence delta (new since the previous review):**
- `source` scripts/compatibility/Test-OwnerConfigurationProtection.ps1:31 (R4-F1) — no global definition is left in the fixture
- `source` scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:42 (R4-F1) — the requested separate-Boolean calls, with a safe refusal
- `source` scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:67 (R4-F1) — the controlled running game is detected after each of them, also from a caller with a local substitute

**Evidence references:**
- docs/TABLETOP-PERFORMANCE-HANDOFF.md
- docs/missions/TABLETOP-PERFORMANCE-REVIEW-3-MISSION.md
- evidence/tabletop-performance/README.md
- evidence/tabletop-performance/bt-fix-327-20261229.json
- evidence/tabletop-performance/bt-fix-327-receipts-20261229.json
- scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1
- scripts/compatibility/OwnerConfiguration.Common.ps1
- scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1
- scripts/compatibility/Test-OwnerConfigurationProtection.ps1
- tests/KingmakerGunslinger.DomainTests/FrameRecordTests.cs
- tests/KingmakerGunslinger.DomainTests/LoaderCompatProbeLifecycleTests.cs
- tools/LoaderCompatHarness/DualPistolQuickDrawProbe.cs
- tools/LoaderCompatHarness/FirearmIdentityProbe.cs
- tools/LoaderCompatHarness/FrameRecord.cs
- tools/LoaderCompatHarness/ProbeLifecycle.cs
- tools/LoaderCompatHarness/WorkCostProbe.cs

**Prior findings to assess:** `R4-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
