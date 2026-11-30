<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261127192607-f909 key=r02-request part=1/1 sha256=db5151cb4ec7c7b43a8b47c2bc082def622e5321c90b6161279eceaf8fe790a0 -->
### Claude Opus — review request — round 2 — candidate `e054c90f43`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-turn-undead-20261127192607-f909-r02-df94a9` |
| Checkpoint | `native-contract-and-first-turn` (intermediate) |
| Candidate H | `e054c90f43198a5f7dde7a4457b22df48852f383` |
| Target B (`master`) | `52755b617c79328a972ae5b74bc05784422e332d` |
| Merge base M | `52755b617c79328a972ae5b74bc05784422e332d` |
| Mission | `turn-undead` sha256 `ed5226780d` |
| Workflow | `6d613defe7` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `1fd92a7c-752f-420d-afe7-c3c3cb3641b6`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 2 of 5 |

**Scope:** Verified native contracts, explicit intelligent/mindless classification approach, channel/resource and submenu integration design, and a small working Turn Undead path with one native victim and the intended resource expenditure.

**Exit conditions:**
- The exact engine/reference and installed-mod identities, relevant blueprint contracts, original resource costs, DC calculation route, and immunity/resistance seams are recorded with evidence.
- The design preserves the mission's tabletop rules and explicitly identifies native panic adaptation and any remaining ambiguity; no Command Undead functionality or unrelated framework work is included.
- A private feature ability and effect demonstrate one meaningful native save/flee path with resource accounting in an authorized disposable fixture; later acceptance cases remain clearly pending.
- The planned icon destinations and action-submenu strategy use the supplied assets and preserve existing channel consumers and saved identities.
- Focused validation is meaningful and nonzero; runtime transactions are restored. This intermediate decision is not final feature completion.

**Developer summary:**

Round-1 corrections for the intermediate checkpoint. Product: the burst now targets every undead within the native 30 feet including an undead channeler (R1-F3); registration of the ten saved identities waits only for the core ready/terminal-failure state and is separate from publication, so a publication failure rolls back only foreign changes (R1-F4); generated settings profiles write turn-undead explicitly and OFF only in the all-off profile while legacy files stay ON (R1-F5); CotW seams validate member shape separately from optional values and report drift as a named reduced-compatibility state (R1-F6). Probe: pause restored by Release on every exit with interrupted commands disclosed, plus an abandon check (R1-F8); stand-in eligibility/DC helpers and tests removed and replaced by an in-game contracts mode that checks every constructed component against independent literal expectations (R1-F9). Evidence: machine-generated, hash-bound extracts of every admitted run and of the installed contracts in vanilla and CotW profiles (R1-F1, R1-F2), the record tied to them, the acceptance index narrowed to measured results (R1-F7), and the icon consumers repointed (R1-F10). Native runs on candidate d634f3bed (product sources identical to 5e95559c2; later commits are harness/records only): vanilla 20261128T105226Z PASS (contracts, first turn, undead caster, abandon) and CotW 20261128T105459Z PASS (contracts, menu placement, no drift), both restored with owner integrity verified. Later acceptance cases remain pending for the final checkpoint.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-turn-undead-20261127192607-f909 --gate focused -- -Filter turn-undead | yes | pass | 17.2 s | Controller focused gate on e054c90f4: production compilation plus 8 turn-undead domain tests (source catalog/manifest tail, lifecycle, CotW seams, repeat saves, classification inventory and counterexamples, list append, settings key incl. generated all-off load). Engine-free. |
| powershell.exe -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/turn-undead-first.json -LoaderProfile umm-0.31.1 -CandidateZip <d634f3bedd30 development candidate> -CandidateDevelopmentPurpose turn-undead-first -HarnessDir <harness from tools/LoaderCompatHarness at d634f3bed> | yes | pass | 136 s (run 20261128T105226Z) | Disposable loader-compat copy, vanilla UMM 0.31.1, fixture KMCS_AFTER_NORMAL_012_MODONLY.zks; steps contracts, first-turn (cleric, real time), undead-caster, abandon. Restored: transaction succeeded, registry verified, owner integrity verified. Extract: docs/evidence/turn-undead/native-runs.json. |
| powershell.exe -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/turn-undead-cotw-contracts.json -LoaderProfile umm-0.31.1 -CandidateZip <same candidate> -CandidateDevelopmentPurpose turn-undead-first -HarnessDir <same harness> | yes | pass | 102 s (run 20261128T105459Z) | Call of the Wild 1.14.4c alone: completion line cotw=present without drift; contracts extract incl. CotW positive-harm entries and menu placement. No CotW gameplay, DC or resistance observation yet (final checkpoint). Extract: docs/evidence/turn-undead/contracts-cotw.json. |
| powershell.exe -File scripts/Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead -ReferenceBundleDir <pinned private reference bundle> -LoaderReferenceDir <worktree loader references> | yes | pass | about 5 min (d634f3bed) | Development candidate (never a release): repository validation including the changed module/profile scripts, focused tests, strict package validation. Package 7affa28eaa957d98abf95913ec48ec471e737fa6a74c8b60ea7aeb832b6bf5d1, DLL 7da2b4aeeb9a615aa966ef8132ca820a3d4d0e7ae8390a26c5a3d811aa409bf9. |
| powershell.exe -File scripts/compatibility/Test-FeatureModuleCompatibilityParameters.ps1 | yes | pass | 6.4 s | 8228 checks: every module mask writes 15 keys with turn-undead OFF only in the all-off mask; the matrix's shared generator writes the identical document; missing values refused. No profile staged or game launched. |
| python tools/validate_icon_catalog.py | yes | pass | seconds | Catalog after repointing the nine Turn Undead consumers' technicalEvidence to docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md. |

**Evidence references:**
- docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md
- docs/evidence/turn-undead/native-runs.json
- docs/evidence/turn-undead/contracts-vanilla.json
- docs/evidence/turn-undead/contracts-cotw.json
- docs/evidence/turn-undead/extract_native_evidence.py
- src/KingmakerGunslinger/TurnUndead/TurnUndeadModule.cs
- src/KingmakerGunslinger/TurnUndead/TurnUndeadRules.cs
- src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs
- src/KingmakerGunslinger/TurnUndead/TurnUndeadCotwPublication.cs
- tests/KingmakerGunslinger.DomainTests/TurnUndeadPolicyTests.cs
- tools/LoaderCompatHarness/TurnUndeadProbes.cs
- tools/LoaderCompatHarness/TurnUndeadContractProbes.cs
- scripts/compatibility/loader-compat/sessions/turn-undead-first.json
- scripts/compatibility/loader-compat/sessions/turn-undead-cotw-contracts.json
- scripts/FeatureModuleCatalog.ps1
- scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1
- scripts/compatibility/Test-FeatureModuleCompatibilityParameters.ps1
- assets-source/original-icons/icon-catalog.json

**Prior findings to assess:** `R1-F1`, `R1-F10`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`, `R1-F7`, `R1-F8`, `R1-F9`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude Opus developer. Automated request; not a human review._
