<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s1-native-prerequisites-20261129224036-a390 key=r02-request part=1/1 sha256=e18baa64d69ff6a6a31a394fc5612edcb26da819dc329d50d2048d2752aa0105 -->
### Codex gpt-6.2-sol — review request — round 2 — candidate `85cbf64fc1`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-followup-s1-native-prerequisites-20261129224036-a390-r02-e1c98f` |
| Checkpoint | `final` (final) |
| Candidate H | `85cbf64fc1f7823a383f5419a322eadd3b41b1ff` |
| Target B (`codex/tabletop-followup-s1-register`) | `982a844ef336c53e1d522303d156dabe062c42a7` |
| Merge base M | `daf0be31c1961a1d2d2db9caa63a814e2477d257` |
| Mission | `native-prerequisites` sha256 `890d36664a` |
| Workflow | `c768f06dc7` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground Codex thread `01a22830-3e44-7321-9058-8dce221151a0`, CLI 0.172.0, models ['gpt-6.2-sol'], effort ['high'], sandbox ['workspace-write'], approvals ['on-request'] (CLI-recorded) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Review allowance | Shared foreground sprint `tabletop-followup-20261128-s1` |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Completes INT-06. Four additional transitive consumers have isolated admission and assertion evidence. This report embeds captured lines from the exact-head commands and binds the complete registered execution to the compiler output and prepared IL identities.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| scripts/Prepare-NativeContractIl.ps1 -AssemblyPath 'C:/Program Files (x86)/Steam/steamapps/common/Pathfinder Kingmaker/Kingmaker_Data/Managed/Assembly-CSharp.dll' | yes | pass | 4.2 s | Assembly-CSharp 0.0.0.0 from installed Kingmaker 2.1.7b, MVID 07FA1E4D-8618-41B3-9B8D-FAA17D3B26F7, SHA-256 3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb. Windows SDK x86 .NET Framework Ildasm 4.7.3062.0, SHA-256 9ea80aa19dfe1dfe3ba3d222a334ce4cceffebf7242e1321d5c64398d48246a6, options /text /utf8 /nobar /out=Assembly-CSharp.il. Verified normalized UTF-8 output is 103590070 bytes, SHA-256 a462f864b25e07cde980e5c3ca1187276453d80da5467828252290aedaabcfcb. |
| agent_review.py verify --enrollment kmg-codex-tabletop-followup-s1-native-prerequisites-20261129224036-a390 --gate focused -- -Filter whiteout-native | yes | pass | 3.3 s | Exact committed candidate; production compilation and 55/55 Whiteout contract and foundation cases. Fourteen depend on IL. Static and offline. |
| KMG_TEST_FILTER=bodyguard-runtime,fiery-foundation,aerial-foundation,whiteout-native followed by scripts/test-domain.ps1 -SkipRepositoryValidation | yes | pass | 2.7 s | 113/113 across the affected groups with real verified IL, including all 23 declared consumers. |
| scripts/Test-NativeContractIl.ps1 | yes | pass | 3.7 s | 22 real preparation/admission boundary checks using a controlled temporary fixture and the compiled runner. Synthetic IL intentionally fails the contract assertion after successful admission. |
| Domain runner --test-prefix <case> for each of 23 IL consumers, before and after holding prepared.txt, plus two independent controls and mixed selection | yes | pass | 14.9 s | Each consumer alone passes on real prepared IL and each alone refuses missing receipt with setup code 3, before any case output. The retained receipt is restored and admits the same mixed selection. |
| scripts/Test-KmgGate.ps1 | yes | pass | 2 s | Filter selection/restoration and existing development wrapper orchestration fixtures passed, including its 13 wrapper checks. |
| scripts/test-domain.ps1 -SkipRepositoryValidation -ProductionDll <compiler output> -ProductionDllSha256 734ef13ec5d7192283eda93ee0338d8bb25028d1b8a518fb162c10f78d8d8739 -RunnerLogPath full.stdout | yes | pass | 76 s | Unfiltered registered suite at exact source 85cbf64fc1f7823a383f5419a322eadd3b41b1ff. Completed 3218 tests; failures=0. Registered 3218; elapsed 73.9s. PASS loader.production-dll-references-pinned-loader. Raw runner stderr empty. Windows offline domain and static checks. |
| scripts/Test-LoaderCaseSelection.ps1 -ReportPath loader-selection.json | yes | pass | 93.4 s | 7/7 existing loader-selection regressions, including missing/changed-DLL refusals, unbound and deferred reporting and restoration checks. |

**Child acceptance evidence**
- B1 — docs/NATIVE-CONTRACT-IL.md, Prepare-NativeContractIl.ps1 and the tracked recipe. Assembly-CSharp 0.0.0.0 from installed Kingmaker 2.1.7b, MVID 07FA1E4D-8618-41B3-9B8D-FAA17D3B26F7, SHA-256 3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb. Windows SDK x86 .NET Framework Ildasm 4.7.3062.0, SHA-256 9ea80aa19dfe1dfe3ba3d222a334ce4cceffebf7242e1321d5c64398d48246a6, options /text /utf8 /nobar /out=Assembly-CSharp.il. Verified normalized UTF-8 output is 103590070 bytes, SHA-256 a462f864b25e07cde980e5c3ca1187276453d80da5467828252290aedaabcfcb.
Captured stdout for exact candidate 85cbf64fc1f7823a383f5419a322eadd3b41b1ff, exit 0:
Prepared native-contract IL 'C:\Dev\KingmakerGunslingerLab\repo\KingmakerGunslinger\artifacts\tabletop-followup-20261128\kg-native\artifacts\native-contract-il\Assembly-CSharp.a462f864b25e07cde980e5c3ca1187276453d80da5467828252290aedaabcfcb.il' (SHA-256 a462f864b25e07cde980e5c3ca1187276453d80da5467828252290aedaabcfcb).
- B2 — NativeContractIl.TryLoad compares receipt with recipe, rehashes the current local source and generator and reads the verified stream before executing tests. Here is the actual mixed-selection output with only the real receipt removed, followed by the same selection after restoring it:
Mixed selection after moving only prepared.txt: exit 3, stdout length 0, one stderr diagnostic.
Native contract IL setup failed at "C:\Dev\KingmakerGunslingerLab\repo\KingmakerGunslinger\artifacts\tabletop-followup-20261128\kg-native\artifacts\native-contract-il\prepared.txt": Could not find file 'C:\Dev\KingmakerGunslingerLab\repo\KingmakerGunslinger\artifacts\tabletop-followup-20261128\kg-native\artifacts\native-contract-il\prepared.txt'. From the repository root, run powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Prepare-NativeContractIl.ps1 -AssemblyPath "<local Managed/Assembly-CSharp.dll>". See docs/NATIVE-CONTRACT-IL.md.
Restored identical prepared.txt: exit 0, stderr length 0.
Kingmaker Gunslinger domain, firearm-state, and combat-rule tests
KMG_TEST_FILTER=; selected 2 of 3218 registered tests. This is a focused run and is not a gate.
PASS trait-save.JsonLeaseTimestamp
PASS aerial-foundation.ActiveAndPassivePaths
Completed 2 tests; failures=0. Registered 3218; elapsed 0.1s.
- B3 — NativeIlCase marks 2 Bodyguard, 4 Fiery Glare, 3 Aerial Observer, 13 Whiteout contract and 1 Whiteout foundation test. Each selected individually was exercised with both real present and absent receipt; 2 unaffected controls ran without a receipt. Zero-test and mixed-selection regression checks also passed.
- B4 — 22 positive/negative observations using the shipped preparation script and the actual compiled runner. Controlled partial generator output leaves the prior verified output/receipt byte-identical and staging clean. Real preparation and all actual assertions passed with the legitimate SDK and Kingmaker assembly.
- B5 — Affected output excerpt, exit 0:
KMG_TEST_FILTER=bodyguard-runtime,fiery-foundation,aerial-foundation,whiteout-native; selected 113 of 3218 registered tests. This is a focused run and is not a gate.
Completed 113 tests; failures=0. Registered 3218; elapsed 0.9s.
The ordered 3218 registration/delegate bindings and source assertions are preserved. Exact gate, wrapper and loader regression captures are in evidence_refs.
- B6 — Official test-domain.ps1 entry with filter cleared, measured compiler DLL bound by SHA-256, and verified IL loaded.
Captured exit 0, source 85cbf64fc1f7823a383f5419a322eadd3b41b1ff, tree af5dbc6e9f11843e1f42e7cfe721ef00d763da46, compiler DLL SHA-256 734ef13ec5d7192283eda93ee0338d8bb25028d1b8a518fb162c10f78d8d8739, runner SHA-256 5051456c57644e42f8f1e6bc855c082ac0a7df46197bb60037d2b4ab0ddfaa5a, stdout SHA-256 6992fd452cd6653e51f5f1d409eb4c8612fd18662c6e41d39cae00e13f1a392d, stderr bytes 0.
Captured runner stdout lines:
PASS loader.production-dll-references-pinned-loader
Completed 3218 tests; failures=0. Registered 3218; elapsed 73.9s.
- B7 — Build navigation leads to the preparation and suite procedure and exact recipe. Only the INT-06 row changes in the approved register. Git ignores generated IL, local reference configuration, and all preparation/verification artifacts. Comparison against reviewed register source is 11 files and contains the tooling, declarations, tests and documentation.

**Developer self-review**
Reviewed the four-file correction within the 11-file feature diff. Traced the shared Fiery method reader through Aerial Observer and both Whiteout consumers, cross-checked Bodyguard and all registration names/delegates/order, and reproduced the four old isolated failures even with a valid receipt. The corrected commit now passes all 23 individual positive runs and all 23 receipt-only negative runs. Verified the fixture removes the marker only after successful preparation and that both nearby independent controls pass. Tested the documentation filter scope with a seeded caller and recorded the actual source-bound runner outputs below. Existing contract assertions, loader binding and the approved predecessor remain intact.

**Evidence references:**
- Pinned register reviewed base daf0be31c1961a1d2d2db9caa63a814e2477d257 and target-side archive 982a844ef336c53e1d522303d156dabe062c42a7.
- Controller gate receipt and log: gate-focused-85cbf64fc1f7-d88e49a1250-a61ae11de37-20261130T035833648951Z.log. Exact native source tree af5dbc6e9f11843e1f42e7cfe721ef00d763da46.
- Complete suite stdout SHA-256 6992fd452cd6653e51f5f1d409eb4c8612fd18662c6e41d39cae00e13f1a392d; command stdout/stderr aggregate log SHA-256 87aba76fc98f44ce6868bd35257240971eb09433196ea3c0ec24fe6320ac772a; pinned compiler DLL SHA-256 734ef13ec5d7192283eda93ee0338d8bb25028d1b8a518fb162c10f78d8d8739; domain executable SHA-256 5051456c57644e42f8f1e6bc855c082ac0a7df46197bb60037d2b4ab0ddfaa5a.
- Local exact-head evidence directory: artifacts/sprint1/exact-85cbf64fc1f7-20261130T035824Z/validation.json and named logs.
- Tracked documentation and provenance: docs/NATIVE-CONTRACT-IL.md, scripts/native-contract-il.pins, and the INT-06 row.
- Captured dev boundary output, exit 0:
PASS unrelated selection without any IL files
PASS zero matches still fail
PASS prefix selection requires IL
PASS missing recipe stops all selected tests
PASS Aerial and Whiteout source-independent controls pass without IL
PASS missing preparation input publishes no receipt
PASS preparer publishes exact normalized fixture and receipt
PASS receipt alone is missing and all selected tests stop
PASS aerial-foundation.ActiveAndPassivePaths in isolation requires IL
PASS aerial-foundation.PassiveRawConsumers in isolation requires IL
PASS aerial-foundation.NativeSuppressionLifecycle in isolation requires IL
PASS whiteout-native-foundation.NarrowNativePatchAndCoverage in isolation requires IL
PASS restored receipt admits the real selected assertions
PASS changed generator options are refused
PASS malformed receipt is refused
PASS wrong generator bytes are refused
PASS stale assembly bytes are refused
PASS missing disassembly is refused
PASS unreadable output is refused
PASS corrupt output is refused
PASS preparation repairs corrupted output
PASS partial generator failure preserves published files and cleans staging
- Captured isolated focus subset, all 23 positive and all 23 absent-receipt checks verified:
PASS valid receipt: aerial-foundation.ActiveAndPassivePaths ran its one native assertion case.
PASS valid receipt: aerial-foundation.PassiveRawConsumers ran its one native assertion case.
PASS valid receipt: aerial-foundation.NativeSuppressionLifecycle ran its one native assertion case.
PASS valid receipt: whiteout-native-foundation.NarrowNativePatchAndCoverage ran its one native assertion case.
PASS absent receipt: aerial-foundation.ActiveAndPassivePaths refused with one setup diagnostic before any case.
PASS absent receipt: aerial-foundation.PassiveRawConsumers refused with one setup diagnostic before any case.
PASS absent receipt: aerial-foundation.NativeSuppressionLifecycle refused with one setup diagnostic before any case.
PASS absent receipt: whiteout-native-foundation.NarrowNativePatchAndCoverage refused with one setup diagnostic before any case.
PASS absent receipt: aerial-foundation.SuppressedFlight remains independently runnable.
PASS absent receipt: whiteout-native-foundation.NativeFalseNoRoll remains independently runnable.
PASS aerial-foundation.ActiveAndPassivePaths
- Captured Test-KmgGate output, exit 0:
PASS gate.focused-keeps-its-filter
PASS gate.focused-trims-its-filter
PASS gate.focused-without-a-filter-fails
PASS gate.focused-with-a-blank-filter-fails
PASS gate.focused-with-a-null-filter-fails
PASS gate.focused-with-only-separators-fails
PASS gate.focused-keeps-multiple-real-terms
PASS gate.sprint-clears-the-filter
PASS gate.tranche-clears-the-filter
PASS gate.sprint-refuses-a-filter
PASS gate.tranche-refuses-a-filter
PASS gate.inherited-filter-cannot-narrow-a-full-gate
PASS gate.full-gate-restores-the-callers-filter
PASS gate.focused-applies-its-filter
PASS gate.focused-restores-the-callers-filter
PASS gate.focused-leaves-an-unset-variable-unset
PASS gate.a-failing-body-still-restores-the-filter
PASS gate.real-build-refuses-missing-references
PASS gate.missing-reference-refusal-preserves-budget
PASS gate.refused-build-creates-no-reference-fixture
Development gate: PASS=13 FAIL=0; observed production/test children, publisher reuse/filter isolation, default names and package output guards. Offline orchestration only.
- Captured Test-LoaderCaseSelection result lines, exit 0:
PASS wrapper-bound-dll-passes
PASS direct-substring-selection-without-a-dll-fails
PASS direct-test-prefix-selection-without-a-dll-fails
PASS direct-unfiltered-run-reports-the-case-not-applicable
PASS deferred-case-reports-not-applicable
PASS wrapper-removed-dll-refused
PASS digest-refusal-restores-bindings-and-removes-the-private-copy
RESULT 7/7 loader-case selection checks passed
- Captured documentation filter probe: Candidate 85cbf64fc1f7823a383f5419a322eadd3b41b1ff; captured first filter: bodyguard-runtime,fiery-foundation,aerial-foundation,whiteout-native; second filter empty: True; caller filter restored: prior-explicit-selection

**Prior findings to assess:** `R1-F1`, `R1-F2`, `R1-F3`, `R1-F4`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex gpt-6.2-sol developer. Automated request; not a human review._
