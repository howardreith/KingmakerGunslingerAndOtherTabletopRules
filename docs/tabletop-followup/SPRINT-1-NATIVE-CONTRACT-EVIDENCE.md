# Sprint 1 native-contract execution record

Tabletop follow-up PR #235. Commands ran on the clean source below. This record reproduces selected captured output and includes the complete local log digests. Installation and worktree path prefixes are abbreviated.

- Candidate 1cf310c16378646a9ce8f71df19f51778aa5fac2
- Tree 1e4cc4b0227bbb37f0ef34e88c37763ff670cf8f
- Register source daf0be31c1961a1d2d2db9caa63a814e2477d257
- Assembly-CSharp.dll from authorized Kingmaker 2.1.7b, assembly version 0.0.0.0, MVID 07FA1E4D-8618-41B3-9B8D-FAA17D3B26F7, SHA-256 3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb
- Microsoft Windows SDK x86 Ildasm 4.7.3062.0, SHA-256 9ea80aa19dfe1dfe3ba3d222a334ce4cceffebf7242e1321d5c64398d48246a6, options /text /utf8 /nobar /out=Assembly-CSharp.il
- Normalized UTF-8 IL 103590070 bytes, SHA-256 a462f864b25e07cde980e5c3ca1187276453d80da5467828252290aedaabcfcb
- Production compiler DLL SHA-256 734ef13ec5d7192283eda93ee0338d8bb25028d1b8a518fb162c10f78d8d8739
- Domain executable SHA-256 b91d26ad4d2876f391c3493c5e0c312504b114bc792efee707eb2642b6cbaea5

## Preparation with installed references

Start 2026-11-30T04:18:26.7243414Z, exit 0, duration 5.5 s.
Captured command log SHA-256 f827f348d20df9182a2d98716bb6b5b0e7b74517af6448520f1d7c0e2a647ddd.

~~~text
["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "scripts/Prepare-NativeContractIl.ps1", "-AssemblyPath", "<KINGMAKER>/Kingmaker_Data/Managed/Assembly-CSharp.dll"]
Prepared native-contract IL '<worktree>\artifacts\native-contract-il\Assembly-CSharp.a462f864b25e07cde980e5c3ca1187276453d80da5467828252290aedaabcfcb.il' (SHA-256 a462f864b25e07cde980e5c3ca1187276453d80da5467828252290aedaabcfcb).
~~~

## Required focused gate

Start 2026-11-30T04:18:32.4259946Z, exit 0, duration 8.4 s.
Captured command log SHA-256 8ca700056abc76731cbca00fbc4e16f419c30259b1cc2bd2be06388423b952bc.
Controller receipt gate-focused-1cf310c16378-d88e49a1250-a61ae11de37-20261130T041840827845Z.json. Controller log SHA-256 2226c76a1f67b5909797c09d8af33b9d927c5191828d29ed71a8b63f0a169b49.


~~~text
["python.exe", "<workspace-evidence>\\sprint-controller\\versions\\6b3ade72dfc80efe6af0274aa4ccf633ecfb7df8546ddf6d2dab1764bc7cb378\\agent_review.py", "verify", "--enrollment", "kmg-codex-tabletop-followup-s1-native-prerequisites-20261129224036-a390", "--gate", "focused", "--", "-Filter", "whiteout-native"]
=== production compilation ===
KMG_TEST_FILTER=whiteout-native; selected 55 of 3218 registered tests. This is a focused run and is not a gate.
Completed 55 tests; failures=0. Registered 3218; elapsed 0.4s.
Gate level: Focused  (commit 1cf310c16378646a9ce8f71df19f51778aa5fac2)
~~~

## Affected selections

Start 2026-11-30T04:18:40.8938911Z, exit 0, duration 2.7 s.
Captured command log SHA-256 1a8a62ea17dad02a0372bfacd952a602a66d293cbe37978aed727657f4cf1499.

~~~text
["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "scripts/test-domain.ps1", "-SkipRepositoryValidation", "-RunnerLogPath", "<run-evidence>\\affected.stdout"]
KMG_TEST_FILTER=bodyguard-runtime,fiery-foundation,aerial-foundation,whiteout-native; selected 113 of 3218 registered tests. This is a focused run and is not a gate.
PASS aerial-foundation.ActiveAndPassivePaths
PASS aerial-foundation.PassiveRawConsumers
PASS aerial-foundation.NativeSuppressionLifecycle
PASS whiteout-native-foundation.NarrowNativePatchAndCoverage
Completed 113 tests; failures=0. Registered 3218; elapsed 0.9s.
~~~

## Temporary preparation and admission fixture

Start 2026-11-30T04:18:43.6090559Z, exit 0, duration 4.5 s.
Captured command log SHA-256 eb8b6daa96265336abba3aeca70b5f65c43d7b574b6a422f7ba4c69795af6836.

~~~text
["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "scripts/Test-NativeContractIl.ps1"]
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
Native contract IL preparation and admission checks passed.
~~~

## Isolated native consumers and receipt-only refusal

Start 2026-11-30T04:18:48.1180002Z, exit 0, duration 17.4 s.
Captured command log SHA-256 88ff7beb251773ffce60f0ac4dcdaeac8278d60c9ce2c45ca9d2ffb9b84ac325.

~~~text
["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "<workspace-evidence>\\check-native-isolated-selections.ps1"]
PASS valid receipt: fiery-foundation.NativeStatContract ran its one native assertion case.
PASS valid receipt: fiery-foundation.SuccessExactlyTen ran its one native assertion case.
PASS valid receipt: fiery-foundation.FailureRollsNormally ran its one native assertion case.
PASS valid receipt: fiery-foundation.CombatCompatible ran its one native assertion case.
PASS valid receipt: aerial-foundation.ActiveAndPassivePaths ran its one native assertion case.
PASS valid receipt: aerial-foundation.PassiveRawConsumers ran its one native assertion case.
PASS valid receipt: aerial-foundation.NativeSuppressionLifecycle ran its one native assertion case.
PASS valid receipt: whiteout-native-contract.ActualWeatherCarrier ran its one native assertion case.
PASS valid receipt: whiteout-native-contract.ExactThresholds ran its one native assertion case.
PASS valid receipt: whiteout-native-contract.NativeNotificationRoute ran its one native assertion case.
PASS valid receipt: whiteout-native-contract.ControllerIntensitySetter ran its one native assertion case.
PASS valid receipt: whiteout-native-contract.PointIndoorPredicate ran its one native assertion case.
PASS valid receipt: whiteout-native-contract.ExistingConditionHazard ran its one native assertion case.
PASS valid receipt: whiteout-native-contract.SynchronousNotificationContract ran its one native assertion case.
PASS valid receipt: whiteout-native-contract.NoScheduleWriterInNotification ran its one native assertion case.
PASS valid receipt: whiteout-native-contract.NativeAttackStage ran its one native assertion case.
PASS valid receipt: whiteout-native-contract.NativeAttackOrdering ran its one native assertion case.
PASS valid receipt: whiteout-native-contract.CrossAreaStashDisposesOriginals ran its one native assertion case.
PASS valid receipt: whiteout-native-contract.ReloadDeserializesReplacementObjects ran its one native assertion case.
PASS valid receipt: whiteout-native-contract.OriginalFactCollectionsAreDisposed ran its one native assertion case.
PASS valid receipt: whiteout-native-foundation.NarrowNativePatchAndCoverage ran its one native assertion case.
PASS valid receipt: bodyguard-runtime.ac-breakdown ran its one native assertion case.
PASS valid receipt: bodyguard-runtime.immediate-action-assembly ran its one native assertion case.
PASS absent receipt: fiery-foundation.NativeStatContract refused with one setup diagnostic before any case.
PASS absent receipt: fiery-foundation.SuccessExactlyTen refused with one setup diagnostic before any case.
PASS absent receipt: fiery-foundation.FailureRollsNormally refused with one setup diagnostic before any case.
PASS absent receipt: fiery-foundation.CombatCompatible refused with one setup diagnostic before any case.
PASS absent receipt: aerial-foundation.ActiveAndPassivePaths refused with one setup diagnostic before any case.
PASS absent receipt: aerial-foundation.PassiveRawConsumers refused with one setup diagnostic before any case.
PASS absent receipt: aerial-foundation.NativeSuppressionLifecycle refused with one setup diagnostic before any case.
PASS absent receipt: whiteout-native-contract.ActualWeatherCarrier refused with one setup diagnostic before any case.
PASS absent receipt: whiteout-native-contract.ExactThresholds refused with one setup diagnostic before any case.
PASS absent receipt: whiteout-native-contract.NativeNotificationRoute refused with one setup diagnostic before any case.
PASS absent receipt: whiteout-native-contract.ControllerIntensitySetter refused with one setup diagnostic before any case.
PASS absent receipt: whiteout-native-contract.PointIndoorPredicate refused with one setup diagnostic before any case.
PASS absent receipt: whiteout-native-contract.ExistingConditionHazard refused with one setup diagnostic before any case.
PASS absent receipt: whiteout-native-contract.SynchronousNotificationContract refused with one setup diagnostic before any case.
PASS absent receipt: whiteout-native-contract.NoScheduleWriterInNotification refused with one setup diagnostic before any case.
PASS absent receipt: whiteout-native-contract.NativeAttackStage refused with one setup diagnostic before any case.
PASS absent receipt: whiteout-native-contract.NativeAttackOrdering refused with one setup diagnostic before any case.
PASS absent receipt: whiteout-native-contract.CrossAreaStashDisposesOriginals refused with one setup diagnostic before any case.
PASS absent receipt: whiteout-native-contract.ReloadDeserializesReplacementObjects refused with one setup diagnostic before any case.
PASS absent receipt: whiteout-native-contract.OriginalFactCollectionsAreDisposed refused with one setup diagnostic before any case.
PASS absent receipt: whiteout-native-foundation.NarrowNativePatchAndCoverage refused with one setup diagnostic before any case.
PASS absent receipt: bodyguard-runtime.ac-breakdown refused with one setup diagnostic before any case.
PASS absent receipt: bodyguard-runtime.immediate-action-assembly refused with one setup diagnostic before any case.
PASS absent receipt: aerial-foundation.SuppressedFlight remains independently runnable.
PASS absent receipt: whiteout-native-foundation.NativeFalseNoRoll remains independently runnable.
Mixed selection after moving only prepared.txt: exit 3, stdout length 0, one stderr diagnostic.
Native contract IL setup failed at "<worktree>\artifacts\native-contract-il\prepared.txt": Could not find file '<worktree>\artifacts\native-contract-il\prepared.txt'. From the repository root, run powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Prepare-NativeContractIl.ps1 -AssemblyPath "<local Managed/Assembly-CSharp.dll>". See docs/NATIVE-CONTRACT-IL.md.
Restored identical prepared.txt: exit 0, stderr length 0.
Kingmaker Gunslinger domain, firearm-state, and combat-rule tests
KMG_TEST_FILTER=; selected 2 of 3218 registered tests. This is a focused run and is not a gate.
PASS trait-save.JsonLeaseTimestamp
PASS aerial-foundation.ActiveAndPassivePaths
Completed 2 tests; failures=0. Registered 3218; elapsed 0.1s.
~~~

## Registration source readers

Start 2026-11-30T04:19:05.5479811Z, exit 0, duration 0.6 s.
Captured command log SHA-256 e089e95f8628112232a8031a5ec20011f3a2ba6bea866531e1bb95c5f7b5abff.

~~~text
["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "<workspace-evidence>\\check-native-registration-sources.ps1"]
PASS existing source reader matched 3218 registrations in both da200b9e3f791678c42586ed2c11e0e9882dd121 and 1cf310c16378646a9ce8f71df19f51778aa5fac2.
PASS all 3218 names, delegates and order match. There are 23 IL declarations.
FieryGlareFoundationTests 4
AerialObserverFoundationTests 3
WhiteoutNativeContractTests 13
WhiteoutNativeFoundationTests 1
BodyguardRuntimeContractTests 2
~~~

## Documentation filter scope

Start 2026-11-30T04:19:06.1228500Z, exit 0, duration 0.3 s.
Captured command log SHA-256 9b8eb062f866e53303ec0bf723ab645b800cf2cf7466f57b89ba35bf2cfb3588.

~~~text
["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "<workspace-evidence>\\check-documented-native-filter.ps1"]
Candidate 1cf310c16378646a9ce8f71df19f51778aa5fac2; captured first filter: bodyguard-runtime,fiery-foundation,aerial-foundation,whiteout-native; second filter empty: True; caller filter restored: prior-explicit-selection
~~~

## Focused wrapper regressions

Start 2026-11-30T04:19:06.4581414Z, exit 0, duration 2.1 s.
Captured command log SHA-256 743cbf662d67c63df5d5c6360b772a8fd5d6c41f63019d2cf90d9aac68cabf3b.

~~~text
["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "scripts/Test-KmgGate.ps1"]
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
~~~

## Complete registered suite

Start 2026-11-30T04:19:08.5151262Z, exit 0, duration 96.2 s.
Captured command log SHA-256 e16ac621b8c6444a43b5eec55b619ebd18b0831ffb802f3796435c5e63450283.
Filter unset. Full runner stdout SHA-256 926615592710c103d91cc9ce4cdd63b626768e75cb3b8f2e52e21e00992794a5. Runner stderr is empty.


~~~text
["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "scripts/test-domain.ps1", "-SkipRepositoryValidation", "-ProductionDll", "<worktree>\\artifacts\\bin\\Release\\KingmakerGunslinger\\KingmakerGunslinger.dll", "-ProductionDllSha256", "734ef13ec5d7192283eda93ee0338d8bb25028d1b8a518fb162c10f78d8d8739", "-RunnerLogPath", "<run-evidence>\\full.stdout"]
Building dependency-free domain/reflection tests (Release) with <MSBuild>
Running dependency-free domain/reflection tests: <worktree>\artifacts\tests\Release\KingmakerGunslinger.DomainTests\KingmakerGunslinger.DomainTests.exe
PASS loader.production-dll-references-pinned-loader
Completed 3218 tests; failures=0. Registered 3218; elapsed 93.7s.
Dependency-free domain/reflection tests passed.
~~~

## Pinned-loader selection regressions

Start 2026-11-30T04:20:44.7266816Z, exit 0, duration 95.9 s.
Captured command log SHA-256 3385abdb6cc6c6bf247e631c8724a858fd070c3e8c594b78e48d916b00d895d1.

~~~text
["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "scripts/Test-LoaderCaseSelection.ps1", "-ReportPath", "<run-evidence>\\loader-selection.json"]
PASS wrapper-bound-dll-passes
PASS direct-substring-selection-without-a-dll-fails
PASS direct-test-prefix-selection-without-a-dll-fails
PASS direct-unfiltered-run-reports-the-case-not-applicable
PASS deferred-case-reports-not-applicable
PASS wrapper-removed-dll-refused
PASS digest-refusal-restores-bindings-and-removes-the-private-copy
RESULT 7/7 loader-case selection checks passed
~~~

Scope covers offline compilation, static contracts and domain execution. Game, package and release qualification are separate.
