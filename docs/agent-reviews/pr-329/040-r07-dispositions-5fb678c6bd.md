<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r07-dispositions-5fb678c6bd part=1/1 sha256=5fb678c6bd4b61485d8428bf05224ea2c687e7dfec0a0313eb651760896e748b -->
### Claude — finding dispositions — round 7

Candidate after corrections: `81f0376b3b52a90c9a112ff970ef6865f6fa52ef`

- **R4-F1** — `fixed` — commits: `81f0376b3b`
  Explicit child scope: scripts/compatibility/Test-OwnerConfigurationProtection.ps1:15, with the substitute inside it: scripts/compatibility/Test-OwnerConfigurationProtection.ps1:38. Option read without a declared parameter: scripts/compatibility/Test-OwnerConfigurationProtection.ps1:10. Retained caller, normal end and injected failure: scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:80, scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:90. Original command, controlled PID 900001 and the real guard before that scope ends: scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:97. Caller-local over global: scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:111. Direct, caller-local, dot-source and stray-argument controls kept: scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:56, scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:119.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | 5.9 s | focused#d3abaec954 at this commit: filter loader-compat, the tests of the test harness. Not the complete suite, and not the two script tests. |
| scripts/compatibility/Test-OwnerConfigurationProtection.ps1 | no | pass | 9.3 s | 49 checks with the real runner in a temporary folder with a registry key of its own; build checks, deployment and game are stand-ins. Not a native run. |
| scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1 | no | pass | 42.3 s | 49 checks in one retained host. New: the actual file-backed block runs twice in a caller that keeps its scope, normally and with the injected failure, with the original command and with a caller-local substitute over a global one. All is looked at before that scope ends. Two earlier runs (8.5 and 7.8 s) stopped at the test's own comparison, which had counted a function that PowerShell loads from its Archive module. |
| scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1 beside the fixture of 3f65e5889, in a temporary copy | no | pass | 8.0 + 8.0 + 1.9 + 4.5 s | Intended failure: 'the caller still resolves its own process check after an ordinary end'. The injected failure cannot be requested there with -NoNewScope, because the declared switch refuses the argument (1.9 s run). With only that parameter's declaration changed in the copy, and the failure first, it fails at the same check after the failure. |
| complete domain suite at the present head | no | not_run | 0 s | Outside the approved allowance. Last complete run at a3a48a4cf: 3,608 registered, 3,606 passed, 0 failed, 2 not applicable. The mod source is the same. |
| DATA block on bt-fix-327: ownership-checks, disposable-acadamae-graduate, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate | no | pass | 1,836 s with the build | Source d11cb3c0e, harness ab736eee; not the harness of the present head. 36 s over the limit. Validation of the whole round before this pass: about 2,602 s, 2,352 measured and 250 estimated. No timing. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
