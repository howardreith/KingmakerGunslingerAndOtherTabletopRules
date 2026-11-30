<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s1-native-prerequisites-20261129224036-a390 key=r01-dispositions-7c833250e3 part=1/1 sha256=7c833250e3829e9267f634c0665a074d4a87ecc8b2529642df88cf0ec880770f -->
### Codex gpt-6.2-sol — finding dispositions — round 1

Candidate after corrections: `85cbf64fc1f7823a383f5419a322eadd3b41b1ff`

- **R1-F1** — `fixed` — commits: `85cbf64fc1`
  Program declares the four exact cases and the guide names all five consumer groups. The exact-head isolated process matrix captures pass and setup-code 3 for all 23, including each of the four, plus two independently green neighbor controls. The four standalone failure reproductions on the first candidate remain in local evidence at 8d5fc0d.
- **R1-F2** — `fixed` — commits: `85cbf64fc1`
  The tracked fixture now generates valid recipe/source/generator/output and receipt before moving only prepared.txt, and restores it before proving downstream assertion execution. The real isolated process replay captures exit 3, empty stdout, one diagnostic with missing receipt and recovery, then exit 0 and two passes after restoring identical bytes (B2).
- **R1-F3** — `fixed` — commits: `85cbf64fc1`
  Report includes actual source-bound output excerpts from preparation, boundary and individual checks, affected 113-case scope, wrapper checks, and the pinned-loader outcome and full 3218-case completion. B6 gives the zero exit, full-runner SHA, pinned compiler digest, exact commit/tree and zero stderr. INT-06 points to this review evidence.
- **R1-F4** — `fixed` — commits: `85cbf64fc1`
  The guide stores the caller filter, runs the affected selection, clears it for the second suite invocation, and restores the prior filter in finally. Executed the exact documentation block with recording command fixtures to verify affected, unfiltered, and restored prior filter in that order.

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

_Model-generated developer response (Codex gpt-6.2-sol / high), posted by the agent-review controller through the owner's GitHub account; not a human review._
