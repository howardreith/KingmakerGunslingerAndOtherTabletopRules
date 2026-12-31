<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r11-dispositions-da41afe405 part=1/1 sha256=da41afe405a8ac8a805d9e67f6c2171be8a0aaa8c7d41086542a11862cc25e9b -->
### Claude — finding dispositions — round 11

Candidate after corrections: `6f705f459ca777b90ce0d2333ff17f641251d094`

- **R11-F1** — `fixed` — commits: `6f705f459c`
  The equivalence claim is gone and the builds are named as older than the merge: docs/TABLETOP-PERFORMANCE-HANDOFF.md:366. Column heads: docs/TABLETOP-PERFORMANCE-HANDOFF.md:374. The open column is defined as what was open before the merge, and every case is stated to be open in the game for the merged mod: docs/TABLETOP-PERFORMANCE-HANDOFF.md:366. Older offline list: docs/TABLETOP-PERFORMANCE-HANDOFF.md:408. Native results tied to d11cb3c0e: docs/TABLETOP-PERFORMANCE-HANDOFF.md:496. Verdict: docs/TABLETOP-PERFORMANCE-HANDOFF.md:14. Resume: docs/TABLETOP-PERFORMANCE-HANDOFF.md:661. Result cells and receipts are unchanged.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | 6.5 s | focused gate at this commit, filter loader-compat: builds the mod and the domain tests with their linked harness helpers. Not the complete harness or suite. |
| scripts/test-domain.ps1, complete suite | no | pass | 179.8 s | 3,631 registered, 0 failed, 1 of them not applicable (symbolic links). Run on the merged tree before it was committed; the sources of the mod, tests and harness are those of this commit too (only the handoff changed since), and the DLL has the same SHA-256 (c0acacb1bcd8...) as the one the gate built at 9bbdcbe10. |
| Build-LoaderCompatHarness; Test-ProviderContracts -Reference; Test-CotwSpontaneousSlotCompatibility; Test-MountedContract; Test-LoaderCompatSafety; validate_icon_catalog.py | no | pass | at most 19.5 s each, in parallel | Complete harness compiles; 174 action bar checks; 7 Mounted Combat releases; 302 safety checks. Run on the merged tree before it was committed; the sources of the mod, tests and harness are those of this commit too (only the handoff changed since), and the DLL has the same SHA-256 (c0acacb1bcd8...) as the one the gate built at 9bbdcbe10. |
| Test-OwnerConfigurationProtection, Test-UmmParamsProtection, Test-Sprint22InstalledStack, Test-ExpandedSummoningRuntimeOrchestration, Test-SummonOverhaulOffAdmission, Test-KingmakerCompatibilityProfile, Test-ExpandedSummoningCompatibilityProfiles, Test-FeatureModuleCompatibilityParameters, Test-OwnerConfigurationFixtureCleanup | no | pass | 26.6 s in parallel; clean-up test 134.4 s | 101, 85, 57, 311, -, -, -, 8,260 and 49 checks. Run on the merged tree before it was committed; the sources of the mod, tests and harness are those of this commit too (only the handoff changed since), and the DLL has the same SHA-256 (c0acacb1bcd8...) as the one the gate built at 9bbdcbe10. |
| Test-RuntimeScenarioPreflight, Test-CompatibilityManifestRoundTrip | no | pass | 16 s and 5 s | Second attempt. The first failed because another test wrote into the watched artifacts folder, and because of a wrong path. Run on the merged tree before it was committed; the sources of the mod, tests and harness are those of this commit too (only the handoff changed since), and the DLL has the same SHA-256 (c0acacb1bcd8...) as the one the gate built at 9bbdcbe10. |
| scripts/validate-repository.ps1 -DevelopmentPurpose bt-fix-merge222 | no | pass | 467 s | Development wrapper at a4996ac76, without a package. The release validator of v0.0.222 refuses this branch by design. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
