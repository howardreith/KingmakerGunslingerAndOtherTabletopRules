<!-- agent-review:v1 enrollment=kmg-codex-kmg-localized-compatibility-20261228121313-f22e key=r01-request part=1/1 sha256=0be02c26b688c5ad2b0439c72cad3e26840852583b3cf4c56d12e668ceec584f -->
### Claude — review request — round 1 — candidate `521979dc64`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-kmg-localized-compatibility-20261228121313-f22e-r01-e7ea57` |
| Checkpoint | `final` (final) |
| Candidate H | `521979dc6460a7857bb9c24aeb9717f80115fb0d` |
| Target B (`master`) | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Merge base M | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Mission | `localized-compatibility-mission` sha256 `09266cccc1` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `78abd8fa-1dbb-43d8-9294-f6738f867334`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Four compatibility decisions for other builds of Call of the Wild 1.14.4c and Favored Class 1.3.1, each on its own evidence about the code it depends on. docs/LOCALIZED-COMPATIBILITY.md is the record: decisions, pair table, changed-file table, cases A01 to A14, limits and an unsent reply. docs/evidence/localized-compat holds the sanitized rows, copied by extract.py from the guarded sessions' own records, with product, harness and provider hashes, times, failures and restoration for every session. The product source has not changed since d8b5db809; the packaged candidates used in the game are of d8b5db809 and 59c8d492c (git diff between them and HEAD over src, blueprints and assets is empty). The harness compiles deterministically: the sources of d8b5db809, 59c8d492c and HEAD give exactly the harness hashes a2fe1d5d, 7386792b and 3a2075eb in sessions.json. The two passed rage power sessions ran harness 7dc26389, which HEAD reproduces exactly when one expected count in the unrelated publication probe is set back from 48 to 47. LIMITS: the reported Chinese DLLs are not here, so A14 is NOT RUN and nothing is claimed about them; "rebuilt" files are controlled rebuilds made here. A13 is PARTIAL: the action bar slot was called directly in the game, with no controller, mouse or page change. Nothing was merged, released, installed permanently or sent to the reporter.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-kmg-localized-compatibility-20261228121313-f22e --gate focused -- -Filter . | yes | pass | 156.6 s | On the candidate commit: production compilation and the focused gate with filter ".", which selects nearly all registered domain tests (3,544 run of 3,548 registered: 3,543 passed, 1 not applicable because Windows refused a symbolic link, 0 failed). It is not the complete domain suite, and no native or release qualification. |
| scripts/Test-ProviderContracts.ps1 and scripts/Test-CotwSpontaneousSlotCompatibility.ps1 against 16 file combinations | no | pass | see offline.json | 16 of 16, run outside the game against the packaged DLL of 59c8d492c. Rows with file hashes, expectations and times: docs/evidence/localized-compat/offline.json. |
| guarded loader-compat session 20261228T181116Z-umm-0.32.4-localized-compat-original | no | fail | 709 s in the game | DATA, disposable copy. first candidate; three checks asked for more than the feature promises. Launches: 01-decisions FAIL, 02-observe-favored-class-contract PASS, 03-disposable-favored-class-grit PASS, 04-disposable-favored-class-mostly-human FAIL, 05-observe-urban-barbarian-rage-inventory FAIL, 06-observe-favored-class-host-defects PASS. Product 5cef8b1271cb, DLL 695ebd76db5e6f54, harness c2a9467bcbfb48be. Restoration confirmed. |
| guarded loader-compat session 20261228T182518Z-umm-0.32.4-localized-compat-diag | no | fail | 116 s in the game | DATA, disposable copy. diagnosis of the first check. Launches: 01-decisions FAIL. Product 5cef8b1271cb, DLL 695ebd76db5e6f54, harness a2fe1d5d7fbe7cf8. Restoration confirmed. |
| guarded loader-compat session 20261228T182748Z-umm-0.32.4-localized-compat-release-control | no | fail | 215 s in the game | DATA, disposable copy. control: the released 0.0.221 fails the same two product checks with the original files. Launches: 01-disposable-favored-class-mostly-human FAIL, 02-observe-urban-barbarian-rage-inventory FAIL. Product e722fdd9e8c4, DLL 9bdb33ce58c320e0, harness a2fe1d5d7fbe7cf8. Restoration confirmed. |
| guarded loader-compat session 20261228T185349Z-umm-0.32.4-localized-compat-original | no | pass | 902 s in the game | DATA, disposable copy. original / original. Launches: 01-decisions PASS, 02-observe-favored-class-contract PASS, 03-disposable-favored-class-grit PASS, 04-disposable-favored-class-mostly-human PASS, 05-observe-urban-barbarian-rage-inventory PASS, 06-observe-favored-class-host-defects PASS. Product d8b5db8098b1, DLL 9930e0a4cbaf3f47, harness a2fe1d5d7fbe7cf8. Restoration confirmed. |
| guarded loader-compat session 20261228T190924Z-umm-0.32.4-localized-compat-equivalent | no | pass | 698 s in the game | DATA, disposable copy. rebuilt / rebuilt. Launches: 01-decisions PASS, 02-observe-favored-class-contract PASS, 03-disposable-favored-class-grit PASS, 04-disposable-favored-class-mostly-human PASS, 05-observe-urban-barbarian-rage-inventory PASS. Product d8b5db8098b1, DLL 9930e0a4cbaf3f47, harness a2fe1d5d7fbe7cf8. Restoration confirmed. |
| guarded loader-compat session 20261228T204806Z-umm-0.32.4-localized-compat-rewards-saved | no | pass | 300 s in the game | DATA, disposable copy. rewards saved and loaded with the original pair. Launches: 01-setup PASS, 02-check PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T205324Z-umm-0.32.4-localized-compat-rewards-refused | no | pass | 247 s in the game | DATA, disposable copy. the same save with a refused Favored Class. Launches: 01-refused PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T205804Z-umm-0.32.4-localized-compat-rewards-restored | no | pass | 203 s in the game | DATA, disposable copy. the same save with the rebuilt pair. Launches: 01-restored PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T211528Z-umm-0.32.4-localized-compat-gameplay | no | pass | 220 s in the game | DATA, disposable copy. original / original, an elemental reward and Urban Barbarian in play. Launches: 01-disposable-favored-class-elemental-core PASS, 02-disposable-urban-barbarian-focused PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T211927Z-umm-0.32.4-localized-compat-race | no | pass | 108 s in the game | DATA, disposable copy. Favored Class race check reversed. Launches: 01-decisions PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T212138Z-umm-0.32.4-localized-compat-seed | no | fail | 108 s in the game | DATA, disposable copy. Favored Class menu identity changed; wrong expectation in the session. Launches: 01-decisions FAIL. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T212347Z-umm-0.32.4-localized-compat-predicate | no | pass | 120 s in the game | DATA, disposable copy. Favored Class combination rule changed. Launches: 01-decisions PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T212612Z-umm-0.32.4-localized-compat-helpers | no | fail | 77 s in the game | DATA, disposable copy. Call of the Wild rank helper changed; the file broke more than intended. Launches: 01-decisions FAIL. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T212754Z-umm-0.32.4-localized-compat-slot-fixed | no | pass | 111 s in the game | DATA, disposable copy. Call of the Wild with the action bar fault already corrected. Launches: 01-decisions PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T214222Z-umm-0.32.4-gun-chemist-stack-publication | no | fail | 154 s in the game | DATA, disposable copy. rebuilt / rebuilt, publication; one outdated case. Launches: 01-publication FAIL. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T214555Z-umm-0.32.4-gun-chemist-stack-levels | no | pass | 168 s in the game | DATA, disposable copy. rebuilt / rebuilt, Toxicant / Gun Chemist levels. Launches: 01-levels PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T214919Z-umm-0.32.4-gun-chemist-stack-persistence | no | pass | 753 s in the game | DATA, disposable copy. rebuilt / rebuilt, Toxicant / Gun Chemist saves, retraining, module off and on. Launches: 01-setup PASS, 02-check PASS, 03-disable-gunslinger PASS, 04-module-off PASS, 05-enable-gunslinger PASS, 06-restored PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T220224Z-umm-0.32.4-localized-compat-seed | no | pass | 174 s in the game | DATA, disposable copy. menu identity changed, with the corrected expectation. Launches: 01-decisions PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T220601Z-umm-0.32.4-localized-compat-helpers | no | pass | 152 s in the game | DATA, disposable copy. rank check, slot helper and Rage check changed, callers unchanged. Launches: 01-decisions PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T220925Z-umm-0.32.4-localized-compat-equivalent | no | fail | 839 s in the game | DATA, disposable copy. original / rebuilt; the first launch crashed in UnityPlayer.dll before the mod loaded, when the remote desktop reconnected. Launches: 01-decisions FAIL, 02-observe-favored-class-contract PASS, 03-disposable-favored-class-grit PASS, 04-disposable-favored-class-mostly-human PASS, 05-observe-urban-barbarian-rage-inventory PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T223642Z-umm-0.32.4-localized-compat-equivalent | no | pass | 639 s in the game | DATA, disposable copy. rebuilt / original. Launches: 01-decisions PASS, 02-observe-favored-class-contract PASS, 03-disposable-favored-class-grit PASS, 04-disposable-favored-class-mostly-human PASS, 05-observe-urban-barbarian-rage-inventory PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T225406Z-umm-0.32.4-localized-compat-rage-powers | no | fail | 154 s in the game | DATA, disposable copy. rage powers, original pair; the fixture never entered combat, so no Rage started. Launches: 01-rage-powers FAIL. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 5fd8fffe04380498. Restoration confirmed. |
| guarded loader-compat session 20261228T225708Z-umm-0.32.4-localized-compat-rage-powers | no | fail | 153 s in the game | DATA, disposable copy. rage powers, rebuilt pair; the same fixture fault. Launches: 01-rage-powers FAIL. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 5fd8fffe04380498. Restoration confirmed. |
| guarded loader-compat session 20261228T230016Z-umm-0.32.4-gun-chemist-stack-publication | no | fail | 164 s in the game | DATA, disposable copy. publication, rebuilt pair; all 48 cases passed, the test expected 47. Launches: 01-publication FAIL. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 5fd8fffe04380498. Restoration confirmed. |
| guarded loader-compat session 20261228T230334Z-umm-0.32.4-gun-chemist-stack-publication | no | fail | 166 s in the game | DATA, disposable copy. publication, original pair; the same. Launches: 01-publication FAIL. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 5fd8fffe04380498. Restoration confirmed. |
| guarded loader-compat session 20261228T230651Z-umm-0.32.4-localized-compat-equivalent | no | pass | 144 s in the game | DATA, disposable copy. original / rebuilt, the one crashed launch repeated once. Launches: 01-decisions PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7386792b29ec94c1. Restoration confirmed. |
| guarded loader-compat session 20261228T230952Z-umm-0.32.4-localized-compat-rage-powers | no | pass | 157 s in the game | DATA, disposable copy. rage powers, original pair. Launches: 01-rage-powers PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7dc263898ddc2324. Restoration confirmed. |
| guarded loader-compat session 20261228T231257Z-umm-0.32.4-localized-compat-rage-powers | no | pass | 155 s in the game | DATA, disposable copy. rage powers, rebuilt pair. Launches: 01-rage-powers PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 7dc263898ddc2324. Restoration confirmed. |
| guarded loader-compat session 20261228T231609Z-umm-0.32.4-gun-chemist-stack-publication | no | pass | 166 s in the game | DATA, disposable copy. publication, rebuilt pair. Launches: 01-publication PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 3a2075eb78ef87cf. Restoration confirmed. |
| guarded loader-compat session 20261228T231929Z-umm-0.32.4-gun-chemist-stack-publication | no | pass | 174 s in the game | DATA, disposable copy. publication, original pair. Launches: 01-publication PASS. Product 59c8d492c8e0, DLL b2615caf225dc464, harness 3a2075eb78ef87cf. Restoration confirmed. |

**Evidence references:**
- docs/LOCALIZED-COMPATIBILITY.md
- docs/missions/LOCALIZED-COMPATIBILITY-MISSION.md
- docs/evidence/localized-compat/sessions.json
- docs/evidence/localized-compat/cases.json
- docs/evidence/localized-compat/offline.json
- docs/evidence/localized-compat/extract.py
- CHANGELOG.md
- src/KingmakerGunslinger/Compatibility/ResolvedMethodText.cs
- src/KingmakerGunslinger/Compatibility/ProviderContract.cs
- src/KingmakerGunslinger/Compatibility/ProviderBuild.cs
- src/KingmakerGunslinger/GunChemist/ToxicantStackRules.cs
- tests/ProviderContractProbe.cs
- tests/CotwSpontaneousSlotProbe.cs
- tools/LoaderCompatHarness/LocalizedCompatibilityProbe.cs

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
