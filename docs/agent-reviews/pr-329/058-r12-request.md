<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r12-request part=1/1 sha256=a5ef5fd9d6d5c5bc81ac55d021b35a7ed34f96c0351dfea2f11b17218d738dd0 -->
### Claude — review request — round 12 — candidate `6f705f459c`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-performance-20261229103430-76d3-r12-3d82fa` |
| Checkpoint | `final` (final) |
| Candidate H | `6f705f459ca777b90ce0d2333ff17f641251d094` |
| Target B (`master`) | `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` |
| Merge base M | `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` |
| Mission | `tabletop-performance-review-3-mission` sha256 `f4df816228` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | revision 1, sha256 `396bfec0a886cb7bdeed5b32ced9fe99f643b4ce3e2d7a1e523bf194968f3fde` |
| Developer observed | foreground session `7a52d4bc-7a55-4a59-85c0-4141da822d2e`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Prepared under owner amendments revision 1 sha256 396bfec0a886cb7bdeed5b32ced9fe99f643b4ce3e2d7a1e523bf194968f3fde. Master v0.0.222 (bfa1090a6) is merged in cd17504c5. Only CHANGELOG.md and DeedLifecycleProbes.cs conflicted; the merge differs from git's automatic result in those two files alone. The probe's end keeps this branch's release of units that are still owned, and master's Unqueue before Dispose. a4996ac76: master's new FighterFirearmTraining loaded the manifest from disk again; it uses the shared one, as the other modules do (T11). 9bbdcbe10 is the record. Self-review: compared files changed by both sides, new manifest readers, hooks and update handlers of master, users of types that either side changed, 489 names the harness looks up in the mod as text (one missing, already so in v0.0.221), and that no test case or project entry of either side is lost. Limits: offline only, no game, no package, no timing; no earlier run in the game counts for the merged mod. Correction of R11-F1, documentation only: the case table no longer equates bt-fix-327 with this branch. Self-review: the whole handoff and the evidence readme were searched for the same assumption; the column heads, the open column, the older offline list, the risks and the resume note were corrected too. Recorded results are unchanged.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | 6.5 s | focused gate at this commit, filter loader-compat: builds the mod and the domain tests with their linked harness helpers. Not the complete harness or suite. |
| scripts/test-domain.ps1, complete suite | no | pass | 179.8 s | 3,631 registered, 0 failed, 1 of them not applicable (symbolic links). Run on the merged tree before it was committed; the sources of the mod, tests and harness are those of this commit too (only the handoff changed since), and the DLL has the same SHA-256 (c0acacb1bcd8...) as the one the gate built at 9bbdcbe10. |
| Build-LoaderCompatHarness; Test-ProviderContracts -Reference; Test-CotwSpontaneousSlotCompatibility; Test-MountedContract; Test-LoaderCompatSafety; validate_icon_catalog.py | no | pass | at most 19.5 s each, in parallel | Complete harness compiles; 174 action bar checks; 7 Mounted Combat releases; 302 safety checks. Run on the merged tree before it was committed; the sources of the mod, tests and harness are those of this commit too (only the handoff changed since), and the DLL has the same SHA-256 (c0acacb1bcd8...) as the one the gate built at 9bbdcbe10. |
| Test-OwnerConfigurationProtection, Test-UmmParamsProtection, Test-Sprint22InstalledStack, Test-ExpandedSummoningRuntimeOrchestration, Test-SummonOverhaulOffAdmission, Test-KingmakerCompatibilityProfile, Test-ExpandedSummoningCompatibilityProfiles, Test-FeatureModuleCompatibilityParameters, Test-OwnerConfigurationFixtureCleanup | no | pass | 26.6 s in parallel; clean-up test 134.4 s | 101, 85, 57, 311, -, -, -, 8,260 and 49 checks. Run on the merged tree before it was committed; the sources of the mod, tests and harness are those of this commit too (only the handoff changed since), and the DLL has the same SHA-256 (c0acacb1bcd8...) as the one the gate built at 9bbdcbe10. |
| Test-RuntimeScenarioPreflight, Test-CompatibilityManifestRoundTrip | no | pass | 16 s and 5 s | Second attempt. The first failed because another test wrote into the watched artifacts folder, and because of a wrong path. Run on the merged tree before it was committed; the sources of the mod, tests and harness are those of this commit too (only the handoff changed since), and the DLL has the same SHA-256 (c0acacb1bcd8...) as the one the gate built at 9bbdcbe10. |
| scripts/validate-repository.ps1 -DevelopmentPurpose bt-fix-merge222 | no | pass | 467 s | Development wrapper at a4996ac76, without a package. The release validator of v0.0.222 refuses this branch by design. |

**Evidence delta (new since the previous review):**
- `source` docs/TABLETOP-PERFORMANCE-HANDOFF.md:366 (R11-F1) — no build in the table is the merged mod
- `source` docs/TABLETOP-PERFORMANCE-HANDOFF.md:374 (R11-F1) — columns named by their time
- `source` docs/TABLETOP-PERFORMANCE-HANDOFF.md:661 (R11-F1) — earlier passes are open again for the merged mod

**Evidence references:**
- prepared under owner amendments revision 1 sha256 396bfec0a886cb7bdeed5b32ced9fe99f643b4ce3e2d7a1e523bf194968f3fde
- docs/TABLETOP-PERFORMANCE-HANDOFF.md
- docs/missions/TABLETOP-PERFORMANCE-REVIEW-3-MISSION.md
- docs/missions/TABLETOP-PERFORMANCE-REVIEW-4-MISSION.md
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
- scripts/compatibility/Restore-OwnerGameSettings.ps1
- scripts/UmmParams.Common.ps1
- scripts/compatibility/Enter-KingmakerCompatibilityProfile.ps1
- scripts/compatibility/CompatibilityProfile.Common.ps1
- CHANGELOG.md
- src/KingmakerGunslinger/Feats/FighterFirearmTraining.cs
- src/KingmakerGunslinger/Blueprints/BlueprintManifestGeneration.cs
- tools/LoaderCompatHarness/DeedLifecycleProbes.cs

**Prior findings to assess:** `R11-F1`

**Owner amendments to the mission — revision 1, captured-source sha256 `396bfec0a886cb7bdeed5b32ced9fe99f643b4ce3e2d7a1e523bf194968f3fde`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

```text
# Owner amendments to the mission

Cumulative record kept by the agent-review controller. Each owner message below was applied by the owner through `resume --amend-mission` and is preserved verbatim, in order, between its labeled marker lines. Later amendments supersede conflicting earlier requirements; requirements they do not change still apply.

----- BEGIN OWNER AMENDMENT 1 (captured 2026-12-31T04:58:10Z; message sha256 b33e7d92d02e236071fa4bf4163804c1effb4e0915d176e9db5f8628f90e5c85) -----
# Owner instruction of 2026-12-30, after round 10

The question put to the owner: "Shall I merge the current master into the PR #329 branch, resolve the conflicts in `CHANGELOG.md` and `DeedLifecycleProbes.cs`, and run the offline build and checks, leaving the PR as a draft?"

The owner's answer: "Yes, merge master, resolve the conflicts and run the checks. Take whatever time you need."

Standing instruction of the owner for this pull request: "As you develop, can you also perform self-reviews and use the Codex workflow to review as well before you send the review to me?"
----- END OWNER AMENDMENT 1 -----
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
