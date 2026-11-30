<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s1-native-prerequisites-20261129224036-a390 key=r03-request part=1/1 sha256=f9452794f8dece0fa2819b8070d548267c2837962597c76bd274d0ef08ba3cd2 -->
### Codex gpt-6.2-sol — review request — round 3 — candidate `1cf310c163`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-followup-s1-native-prerequisites-20261129224036-a390-r03-c75eef` |
| Checkpoint | `final` (final) |
| Candidate H | `1cf310c16378646a9ce8f71df19f51778aa5fac2` |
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

Completes INT-06. The existing Case syntax preserves source-based registration readers. A separately addressable Git object contains captured command records for the new exact committed source, including the complete suite, preparation, per-case isolation and wrapper checks.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| scripts/Prepare-NativeContractIl.ps1 -AssemblyPath 'C:/Program Files (x86)/Steam/steamapps/common/Pathfinder Kingmaker/Kingmaker_Data/Managed/Assembly-CSharp.dll' | yes | pass | 5.5 s | Assembly-CSharp 0.0.0.0 from installed Kingmaker 2.1.7b, MVID 07FA1E4D-8618-41B3-9B8D-FAA17D3B26F7, SHA-256 3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb. Windows SDK x86 .NET Framework Ildasm 4.7.3062.0, SHA-256 9ea80aa19dfe1dfe3ba3d222a334ce4cceffebf7242e1321d5c64398d48246a6, options /text /utf8 /nobar /out=Assembly-CSharp.il. Verified normalized UTF-8 output is 103590070 bytes, SHA-256 a462f864b25e07cde980e5c3ca1187276453d80da5467828252290aedaabcfcb. |
| agent_review.py verify --enrollment kmg-codex-tabletop-followup-s1-native-prerequisites-20261129224036-a390 --gate focused -- -Filter whiteout-native | yes | pass | 7.3 s | Exact committed candidate; production compilation and 55/55 Whiteout contract and foundation cases. Fourteen depend on IL. Static and offline. |
| KMG_TEST_FILTER=bodyguard-runtime,fiery-foundation,aerial-foundation,whiteout-native followed by scripts/test-domain.ps1 -SkipRepositoryValidation | yes | pass | 2.7 s | 113/113 across the affected groups with real verified IL, including all 23 declared consumers. |
| scripts/Test-NativeContractIl.ps1 | yes | pass | 4.5 s | 22 real preparation/admission boundary checks using a controlled temporary fixture and the compiled runner. Synthetic IL intentionally fails the contract assertion after successful admission. |
| Domain runner --test-prefix <case> for each of 23 IL consumers, before and after holding prepared.txt, plus two independent controls and mixed selection | yes | pass | 17.4 s | Each consumer alone passes on real prepared IL and each alone refuses missing receipt with setup code 3, before any case output. The retained receipt is restored and admits the same mixed selection. |
| Compare launch and candidate registrations with the existing source-reader expression and ordered case delegates | yes | pass | 0.6 s | All 3218 names, delegates and registry order preserved. The source-reader with the Case word boundary now sees all 3218 entries, including 23 native declarations. |
| scripts/Test-KmgGate.ps1 | yes | pass | 2.1 s | Filter selection/restoration and existing development wrapper orchestration fixtures passed, including its 13 wrapper checks. |
| scripts/test-domain.ps1 -SkipRepositoryValidation -ProductionDll <compiler output> -ProductionDllSha256 734ef13ec5d7192283eda93ee0338d8bb25028d1b8a518fb162c10f78d8d8739 -RunnerLogPath full.stdout | yes | pass | 96.2 s | Unfiltered registered suite at exact source 1cf310c16378646a9ce8f71df19f51778aa5fac2. Completed 3218 tests; failures=0. Registered 3218; elapsed 93.7s. PASS loader.production-dll-references-pinned-loader. Raw runner stderr empty. Windows offline domain and static checks. |
| scripts/Test-LoaderCaseSelection.ps1 -ReportPath loader-selection.json | yes | pass | 95.9 s | 7/7 existing loader-selection regressions, including missing/changed-DLL refusals, unbound and deferred reporting and restoration checks. |

**Child acceptance evidence**
- B1 — docs/NATIVE-CONTRACT-IL.md, Prepare-NativeContractIl.ps1 and the tracked recipe. Assembly-CSharp 0.0.0.0 from installed Kingmaker 2.1.7b, MVID 07FA1E4D-8618-41B3-9B8D-FAA17D3B26F7, SHA-256 3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb. Windows SDK x86 .NET Framework Ildasm 4.7.3062.0, SHA-256 9ea80aa19dfe1dfe3ba3d222a334ce4cceffebf7242e1321d5c64398d48246a6, options /text /utf8 /nobar /out=Assembly-CSharp.il. Verified normalized UTF-8 output is 103590070 bytes, SHA-256 a462f864b25e07cde980e5c3ca1187276453d80da5467828252290aedaabcfcb.
Captured stdout for exact candidate 1cf310c16378646a9ce8f71df19f51778aa5fac2, exit 0:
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
- B3 — Existing Case declarations with requiresNativeIl mark 2 Bodyguard, 4 Fiery Glare, 3 Aerial Observer, 13 Whiteout contract and 1 Whiteout foundation test. Each selected individually was exercised with both real present and absent receipt. Two unaffected controls ran without a receipt. Zero-test and mixed-selection regression checks also passed.
- B4 — 22 positive/negative observations using the shipped preparation script and the actual compiled runner. Controlled partial generator output leaves the prior verified output/receipt byte-identical and staging clean. Real preparation and all actual assertions passed with the legitimate SDK and Kingmaker assembly.
- B5 — Affected output excerpt, exit 0:
KMG_TEST_FILTER=bodyguard-runtime,fiery-foundation,aerial-foundation,whiteout-native; selected 113 of 3218 registered tests. This is a focused run and is not a gate.
Completed 113 tests; failures=0. Registered 3218; elapsed 0.9s.
The existing source reader, ordered 3218 registration/delegate bindings and original assertions are preserved. Exact gate, wrapper and loader regression captures are in the separate command record.
- B6 — Official test-domain.ps1 entry with filter cleared, measured compiler DLL bound by SHA-256, and verified IL loaded.
Captured exit 0, source 1cf310c16378646a9ce8f71df19f51778aa5fac2, tree 1e4cc4b0227bbb37f0ef34e88c37763ff670cf8f, compiler DLL SHA-256 734ef13ec5d7192283eda93ee0338d8bb25028d1b8a518fb162c10f78d8d8739, runner SHA-256 b91d26ad4d2876f391c3493c5e0c312504b114bc792efee707eb2642b6cbaea5, stdout SHA-256 926615592710c103d91cc9ce4cdd63b626768e75cb3b8f2e52e21e00992794a5, stderr bytes 0.
Captured runner stdout lines:
PASS loader.production-dll-references-pinned-loader
Completed 3218 tests; failures=0. Registered 3218; elapsed 93.7s.
- B7 — Build navigation leads to the preparation procedure and recipe. Only INT-06 changes in the approved register. Its command record is pinned by the review to 2d572cc5bcab8cdbb54ab6696c518782523ed1fb. Git ignores generated IL, local reference configuration, and raw verification artifacts. The 11-file feature diff covers tooling, declarations, tests and documentation.

**Developer self-review**
Reviewed the Case syntax correction and command-record link in the 11-file native feature diff. The previous case helper retained runtime registrations but hid 23 lines from the existing word-boundary source readers. Compared the actual legacy expression and ordered names and delegates against launch master. Checked the exact fresh preparation, both isolated outcomes for all 23 cases, the pinned-loader result and complete suite. Read the separate evidence object with git show from the candidate worktree and verified its exact source and tree. The prior report-only excerpts could not be opened independently from the review snapshot. The new Git object is reachable without importing an evidence file into the candidate feature diff.

**Evidence references:**
- Inspect the independent Git evidence document from the reviewer worktree using git show 2d572cc5bcab8cdbb54ab6696c518782523ed1fb:docs/tabletop-followup/SPRINT-1-NATIVE-CONTRACT-EVIDENCE.md . Immutable copy: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/2d572cc5bcab8cdbb54ab6696c518782523ed1fb/docs/tabletop-followup/SPRINT-1-NATIVE-CONTRACT-EVIDENCE.md
- Pinned register reviewed base daf0be31c1961a1d2d2db9caa63a814e2477d257 and target-side archive 982a844ef336c53e1d522303d156dabe062c42a7.
- Controller gate receipt and log: gate-focused-1cf310c16378-d88e49a1250-a61ae11de37-20261130T041840827845Z.log. Exact native source tree 1e4cc4b0227bbb37f0ef34e88c37763ff670cf8f.
- Complete suite stdout SHA-256 926615592710c103d91cc9ce4cdd63b626768e75cb3b8f2e52e21e00992794a5; command stdout/stderr aggregate log SHA-256 e16ac621b8c6444a43b5eec55b619ebd18b0831ffb802f3796435c5e63450283; pinned compiler DLL SHA-256 734ef13ec5d7192283eda93ee0338d8bb25028d1b8a518fb162c10f78d8d8739; domain executable SHA-256 b91d26ad4d2876f391c3493c5e0c312504b114bc792efee707eb2642b6cbaea5.
- Local exact-head evidence directory: artifacts/sprint1/exact-1cf310c16378-20261130T041826Z/validation.json and named logs.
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
- Captured documentation filter probe: Candidate 1cf310c16378646a9ce8f71df19f51778aa5fac2; captured first filter: bodyguard-runtime,fiery-foundation,aerial-foundation,whiteout-native; second filter empty: True; caller filter restored: prior-explicit-selection

**Prior findings to assess:** `R1-F3`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex gpt-6.2-sol developer. Automated request; not a human review._
