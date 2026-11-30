<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261127192607-f909 key=r03-request part=1/1 sha256=fcbae267d196f5dec6ddc01bf0f9fdf0a166a167633e408529876514d47406e8 -->
### Claude Opus — review request — round 3 — candidate `4683099d71`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-turn-undead-20261127192607-f909-r03-f9f1a9` |
| Checkpoint | `native-contract-and-first-turn` (intermediate) |
| Candidate H | `4683099d7122d63d1e7130a29e112b06bc67ba66` |
| Target B (`master`) | `52755b617c79328a972ae5b74bc05784422e332d` |
| Merge base M | `52755b617c79328a972ae5b74bc05784422e332d` |
| Mission | `turn-undead` sha256 `ed5226780d` |
| Workflow | `6d613defe7` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `1fd92a7c-752f-420d-afe7-c3c3cb3641b6`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 3 of 5 |

**Scope:** Verified native contracts, explicit intelligent/mindless classification approach, channel/resource and submenu integration design, and a small working Turn Undead path with one native victim and the intended resource expenditure.

**Exit conditions:**
- The exact engine/reference and installed-mod identities, relevant blueprint contracts, original resource costs, DC calculation route, and immunity/resistance seams are recorded with evidence.
- The design preserves the mission's tabletop rules and explicitly identifies native panic adaptation and any remaining ambiguity; no Command Undead functionality or unrelated framework work is included.
- A private feature ability and effect demonstrate one meaningful native save/flee path with resource accounting in an authorized disposable fixture; later acceptance cases remain clearly pending.
- The planned icon destinations and action-submenu strategy use the supplied assets and preserve existing channel consumers and saved identities.
- Focused validation is meaningful and nonzero; runtime transactions are restored. This intermediate decision is not final feature completion.

**Developer summary:**

Round-2 corrections. The completed contracts extract also exposed a design error that I corrected in the product: every installed native harm channel branches on the caster's Selective Channel fact (enemy undead only with it; every undead otherwise; the save inside each branch), while the record had claimed no native selective rule existed. Turn now mirrors that structure exactly (fact read from the installed donor, registration refuses on drift, effect-level save Unknown so excluded allies roll nothing), and a native selective step shows both behaviors. Other corrections: an independent turnUndead value through profile validation and both writers with generator-to-loader fixtures (R1-F5); the production CotW adapter driven through its failure boundary with substitute engines and exact snapshots (R1-F6); untruncated in-game dumps of the donors, turning donor, undead immunities, Empyreal override, channel resistance and CotW DC/resistance holders, with the qualifying features separated from CotW's channel entries and the paladin extra-channel entry explained (R1-F2); historical fixture provenance and separated tooltip/preview/rolled values (R1-F7); nested-probe release on every exit with an interruption check (R2-F1); a menu-placement checker resolved from the grant graph and shown to reject removed and swapped children (R2-F2); and the fixture digest labelled (R2-F3). Native runs on candidate e06386e19 (product identical to 29d08f7d1; later commits are records only): vanilla 20261128T115645Z PASS (contracts, first turn, undead caster, selective, abandon, abandon-interrupt) and CotW 20261128T115425Z PASS (contracts, cotw-rollback), both restored with owner integrity verified. One intermediate attempt (115155Z) is retained as fixture-inconclusive: the zombie lord rolled a natural 20 on a repeat save, which correctly ended its effect. Owner decisions recorded, not implemented: whether CotW's 13 other positive-channel features or the paladin extra-channel pool should fuel Turn. Final-checkpoint work remains pending as listed in the acceptance index.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-turn-undead-20261127192607-f909 --gate focused -- -Filter turn-undead | yes | pass | 2.8 s | Controller focused gate on 4683099d7: production compilation (including the new Validate of the selective effect structure) plus 8 turn-undead domain tests, incl. settings-key loading the generated-profile fixtures. Engine-free. |
| powershell.exe -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/turn-undead-first.json -LoaderProfile umm-0.31.1 -CandidateZip <e06386e19d7d development candidate> -CandidateDevelopmentPurpose turn-undead-first -HarnessDir <harness from tools/LoaderCompatHarness at e06386e19> | yes | pass | 142 s (run 20261128T115645Z) | Vanilla UMM 0.31.1 disposable copy; steps contracts, first-turn, undead-caster, selective, abandon, abandon-interrupt; real time, cleric source. Restored: transaction succeeded, registry verified, owner integrity verified. The preceding run 115155Z on the same candidate failed only on a natural-20 repeat save (fixture-inconclusive) and is retained. |
| powershell.exe -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/turn-undead-cotw-contracts.json -LoaderProfile umm-0.31.1 -CandidateZip <same> -CandidateDevelopmentPurpose turn-undead-first -HarnessDir <same> | yes | pass | 100 s (run 20261128T115425Z) | Call of the Wild 1.14.4c alone; contracts and cotw-rollback (production adapter failure boundary with substitute engines). No CotW gameplay, DC or resistance save observation yet. |
| powershell.exe -File scripts/compatibility/Test-FeatureModuleCompatibilityParameters.ps1 | yes | pass | about 6 s | 8240 checks: all-off default, explicit turnUndead on/off overriding it in both writers, non-Boolean refused, generator output equal to the three generated-profile fixtures that the C# loader test loads. |
| powershell.exe -File scripts/Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead -ReferenceBundleDir <pinned bundle> -LoaderReferenceDir <loader references> | yes | pass | about 5 min (e06386e19) | Development candidate (never a release): repository validation incl. changed profile scripts, focused tests, strict package validation. Package 6e692d4e119658866b5e4aaf0d74c19deb9533ebb01dd9a1072b5f19b1b25f4f, DLL a2c0f2191815cad61964ca4500a95ccd545c32338c42dd9d136ca5bec10636ab. |

**Evidence references:**
- docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md
- docs/evidence/turn-undead/native-runs.json
- docs/evidence/turn-undead/contracts-vanilla.json
- docs/evidence/turn-undead/contracts-cotw.json
- docs/evidence/turn-undead/extract_native_evidence.py
- src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs
- src/KingmakerGunslinger/TurnUndead/TurnUndeadCotwPublication.cs
- src/KingmakerGunslinger/TurnUndead/TurnUndeadSourceCatalog.cs
- tools/LoaderCompatHarness/TurnUndeadProbes.cs
- tools/LoaderCompatHarness/TurnUndeadContractProbes.cs
- tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs
- scripts/compatibility/loader-compat/sessions/turn-undead-first.json
- scripts/compatibility/loader-compat/sessions/turn-undead-cotw-contracts.json
- scripts/FeatureModuleCatalog.ps1
- scripts/Invoke-FeatureModuleRuntimeMatrix.ps1
- scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1
- scripts/compatibility/Test-FeatureModuleCompatibilityParameters.ps1
- tests/fixtures/turn-undead/generated-profiles/all-off.json
- tests/fixtures/turn-undead/native-undead-classification.json
- tests/KingmakerGunslinger.DomainTests/TurnUndeadPolicyTests.cs

**Prior findings to assess:** `R1-F2`, `R1-F5`, `R1-F6`, `R1-F7`, `R2-F1`, `R2-F2`, `R2-F3`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude Opus developer. Automated request; not a human review._
