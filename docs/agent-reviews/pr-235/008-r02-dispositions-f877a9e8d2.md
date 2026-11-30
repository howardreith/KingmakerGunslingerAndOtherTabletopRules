<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s1-native-prerequisites-20261129224036-a390 key=r02-dispositions-f877a9e8d2 part=1/1 sha256=f877a9e8d213750ad9e4c3df354c236086f94fae7358d5defee6ad0c4b62f468 -->
### Codex gpt-6.2-sol — finding dispositions — round 2

Candidate after corrections: `1cf310c16378646a9ce8f71df19f51778aa5fac2`

- **R1-F3** — `fixed` — commits: `1cf310c163`
  INT-06 links the command record. Read the exact source-bound execution captures directly with git show 2d572cc5bcab8cdbb54ab6696c518782523ed1fb:docs/tabletop-followup/SPRINT-1-NATIVE-CONTRACT-EVIDENCE.md from this Git worktree. The record gives independent preparation, admission, generator-failure, selected, wrapper and complete 3218-case runs at 1cf310c16378646a9ce8f71df19f51778aa5fac2, with arguments, input and log digests, pinned-loader PASS and exit status. Link: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/2d572cc5bcab8cdbb54ab6696c518782523ed1fb/docs/tabletop-followup/SPRINT-1-NATIVE-CONTRACT-EVIDENCE.md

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

_Model-generated developer response (Codex gpt-6.2-sol / high), posted by the agent-review controller through the owner's GitHub account; not a human review._
