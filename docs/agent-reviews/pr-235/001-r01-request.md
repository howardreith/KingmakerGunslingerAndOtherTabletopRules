<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s1-native-prerequisites-20261129224036-a390 key=r01-request part=1/1 sha256=cc7af5e199f47c955e9564f19037b82edce16c5f99dfbe85cbc5abdbc0b0c205 -->
### Codex gpt-6.2-sol — review request — round 1 — candidate `8d5fc0dc27`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-followup-s1-native-prerequisites-20261129224036-a390-r01-47ecc5` |
| Checkpoint | `final` (final) |
| Candidate H | `8d5fc0dc27ee2ebc39a7beead7bd1f7b1454dd7a` |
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

Completes the INT-06 prerequisite at a supported stacked review boundary. The repository-owned preparation command, selected-case admission, original contract assertions, exact pinned-loader behavior, and the current register agree.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| scripts/Prepare-NativeContractIl.ps1 -AssemblyPath 'C:/Program Files (x86)/Steam/steamapps/common/Pathfinder Kingmaker/Kingmaker_Data/Managed/Assembly-CSharp.dll' | yes | pass | 4.8 s | Assembly-CSharp 0.0.0.0 from installed Kingmaker 2.1.7b, MVID 07FA1E4D-8618-41B3-9B8D-FAA17D3B26F7, SHA-256 3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb. Windows SDK x86 .NET Framework Ildasm 4.7.3062.0, SHA-256 9ea80aa19dfe1dfe3ba3d222a334ce4cceffebf7242e1321d5c64398d48246a6, options /text /utf8 /nobar /out=Assembly-CSharp.il. Verified normalized UTF-8 output is 103590070 bytes, SHA-256 a462f864b25e07cde980e5c3ca1187276453d80da5467828252290aedaabcfcb. |
| agent_review.py verify --enrollment kmg-codex-tabletop-followup-s1-native-prerequisites-20261129224036-a390 --gate focused -- -Filter whiteout-native-contract | yes | pass | 25.0 s | Exact committed candidate; production compilation and 15/15 selected cases including 13 IL-dependent Whiteout assertions. Static and offline. |
| KMG_TEST_FILTER=bodyguard-runtime,fiery-foundation,whiteout-native-contract; scripts/test-domain.ps1 -SkipRepositoryValidation | yes | pass | 2.7 s | 45/45 across the three affected groups with real verified IL, including all 19 declared consumers. |
| scripts/Test-NativeContractIl.ps1 | yes | pass | 3.8 s | 16 real preparation/admission boundary checks using a controlled temporary fixture and the compiled runner. Synthetic IL intentionally fails the contract assertion after successful admission. |
| scripts/Test-KmgGate.ps1 | yes | pass | 2.2 s | Filter selection/restoration and existing development wrapper orchestration fixtures passed, including its 13 wrapper checks. |
| scripts/test-domain.ps1 -SkipRepositoryValidation -ProductionDll <compiler output> -ProductionDllSha256 734ef13ec5d7192283eda93ee0338d8bb25028d1b8a518fb162c10f78d8d8739 -RunnerLogPath full.stdout | yes | pass | 89.4 s | Unfiltered registered suite at exact source 8d5fc0dc27ee2ebc39a7beead7bd1f7b1454dd7a. Completed 3218 tests; failures=0. Registered 3218; elapsed 86.5s. PASS loader.production-dll-references-pinned-loader. Raw runner stderr empty. Windows offline domain and static checks. |
| scripts/Test-LoaderCaseSelection.ps1 -ReportPath loader-selection.json | yes | pass | 86.1 s | 7/7 existing loader-selection regressions, including missing/changed-DLL refusals, unbound and deferred reporting and restoration checks. |

**Child acceptance evidence**
- B1 — docs/NATIVE-CONTRACT-IL.md, Prepare-NativeContractIl.ps1 and the tracked recipe. Exact-head preparation in the new native worktree succeeded. Assembly-CSharp 0.0.0.0 from installed Kingmaker 2.1.7b, MVID 07FA1E4D-8618-41B3-9B8D-FAA17D3B26F7, SHA-256 3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb. Windows SDK x86 .NET Framework Ildasm 4.7.3062.0, SHA-256 9ea80aa19dfe1dfe3ba3d222a334ce4cceffebf7242e1321d5c64398d48246a6, options /text /utf8 /nobar /out=Assembly-CSharp.il. Verified normalized UTF-8 output is 103590070 bytes, SHA-256 a462f864b25e07cde980e5c3ca1187276453d80da5467828252290aedaabcfcb. Two investigative probes differed only in the process-specific image-base comment before normalization.
- B2 — NativeContractIl.TryLoad compares the receipt with the recipe, rehashes the current local source and generator, and reads the output from the verified stream. Program returns setup exit 3 before any test body. The temporary executable verifies missing, unreadable, stale, incorrect and malformed inputs with a single stderr line and no stdout.
- B3 — Only Case registrations that read the dump are marked NativeIlCase: 2 Bodyguard, 4 Fiery Glare and 13 Whiteout. Existing filter and prefix selection still reject zero matches. An unrelated case passes without an IL receipt and the mixed selection stops before its first case.
- B4 — 16 positive/negative observations using the shipped preparation script and the actual compiled runner. Controlled partial generator output leaves the prior verified output/receipt byte-identical and staging clean. Real preparation and all actual assertions passed with the legitimate SDK and Kingmaker assembly.
- B5 — 45 affected consumer-group tests, focused wrapper orchestration, and 7/7 pinned-loader selection regressions passed. The ordered 3218 registration/delegate bindings, all product contract assertions, wrapper production-DLL binding and loader pins are unchanged.
- B6 — Completed 3218 tests; failures=0. Registered 3218; elapsed 86.5s. Source 8d5fc0dc27ee2ebc39a7beead7bd1f7b1454dd7a, official test-domain.ps1 entry with inherited filter cleared, measured compiler DLL bound by SHA-256, and known IL bytes loaded. PASS loader.production-dll-references-pinned-loader. Raw full-runner stdout SHA-256 707500e52839dd5f3d71954f26c626af3f3963832e215ad7cb48708e359fcca0.
- B7 — Build navigation leads to the preparation and suite procedure and exact recipe. Only the INT-06 row changes in the approved register. Git ignores generated IL, local reference configuration, and all preparation/verification artifacts. Comparison against reviewed register source is 11 files and contains the tooling, declarations, tests and documentation.

**Developer self-review**
Reviewed every file in the 11-file feature diff against B1-B7. Traced both Bodyguard readers and the Fiery Glare reader through all Whiteout callers. Compared all 3218 registered names, delegates and order with launch master. Reviewed output hashing, path and receipt checks, the one pre-execution setup failure, staging/atomic publish order and recovery with prior valid data. The corrective self-check moved the unrelated fixture case before the IL consumer so it proves no selected cases run on setup failure. Verified both documentation links, the exact production binding, and the narrow INT-06 disposition. The checkout passed git diff --check, and the evidence supports an offline assembly/harness claim.

**Evidence references:**
- Pinned register reviewed base daf0be31c1961a1d2d2db9caa63a814e2477d257 and target-side archive 982a844ef336c53e1d522303d156dabe062c42a7.
- Controller gate receipt and log: gate-focused-8d5fc0dc27ee-d88e49a1250-adbeae95bd7-20261130T034124469975Z.log. Exact native source tree 7b7c0abaa75dc5c37d74ebb552282b4fa75b0f3b.
- Complete suite stdout SHA-256 707500e52839dd5f3d71954f26c626af3f3963832e215ad7cb48708e359fcca0; command stdout/stderr aggregate log SHA-256 9d9ec6bf81000c11cb56843d318dbeb8e30c94d132422c6731fdda9cab6a223b; pinned compiler DLL SHA-256 734ef13ec5d7192283eda93ee0338d8bb25028d1b8a518fb162c10f78d8d8739; domain executable SHA-256 8653314640f1d12cf6abd0ace413a51c43ffe12bd62afa68d157ea3f229700a9.
- Local exact-head evidence directory: artifacts/sprint1/exact-8d5fc0dc27ee-20261130T034053Z/validation.json and named logs.
- Tracked documentation and provenance: docs/NATIVE-CONTRACT-IL.md, scripts/native-contract-il.pins, and the INT-06 row.
- Preparation/admission result: PASS unrelated selection without any IL files; PASS zero matches still fail; PASS prefix selection requires IL; PASS missing receipt stops all selected tests; PASS missing preparation input publishes no receipt; PASS preparer publishes exact normalized fixture and receipt; PASS admitted fixture runs real selected assertions; PASS changed generator options are refused; PASS malformed receipt is refused; PASS wrong generator bytes are refused; PASS stale assembly bytes are refused; PASS missing disassembly is refused; PASS unreadable output is refused; PASS corrupt output is refused; PASS preparation repairs corrupted output; PASS partial generator failure preserves published files and cleans staging

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex gpt-6.2-sol developer. Automated request; not a human review._
