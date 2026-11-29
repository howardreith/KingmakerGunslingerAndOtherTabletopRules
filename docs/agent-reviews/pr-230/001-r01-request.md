<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261127192607-f909 key=r01-request part=1/1 sha256=237fed269fb53ce1c24fb879ad8c97b7f955235d3ce9cc2cef6b4b64cd35cea7 -->
### Claude Opus — review request — round 1 — candidate `727339c626`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-turn-undead-20261127192607-f909-r01-fd200e` |
| Checkpoint | `native-contract-and-first-turn` (intermediate) |
| Candidate H | `727339c6264a5a90506c5a1357061408f95e7fbf` |
| Target B (`master`) | `52755b617c79328a972ae5b74bc05784422e332d` |
| Merge base M | `52755b617c79328a972ae5b74bc05784422e332d` |
| Mission | `turn-undead` sha256 `ed5226780d` |
| Workflow | `6d613defe7` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `1fd92a7c-752f-420d-afe7-c3c3cb3641b6`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 1 of 5 |

**Scope:** Verified native contracts, explicit intelligent/mindless classification approach, channel/resource and submenu integration design, and a small working Turn Undead path with one native victim and the intended resource expenditure.

**Exit conditions:**
- The exact engine/reference and installed-mod identities, relevant blueprint contracts, original resource costs, DC calculation route, and immunity/resistance seams are recorded with evidence.
- The design preserves the mission's tabletop rules and explicitly identifies native panic adaptation and any remaining ambiguity; no Command Undead functionality or unrelated framework work is included.
- A private feature ability and effect demonstrate one meaningful native save/flee path with resource accounting in an authorized disposable fixture; later acceptance cases remain clearly pending.
- The planned icon destinations and action-submenu strategy use the supplied assets and preserve existing channel consumers and saved identities.
- Focused validation is meaningful and nonzero; runtime transactions are restored. This intermediate decision is not final feature completion.

**Developer summary:**

Intermediate checkpoint for Turn Undead (general feat; Turn Undead only, no Command Undead). Contracts were read from the installed 2.1.7b Assembly-CSharp (3b6450ff...) and the installed Call of the Wild 1.14.4c (4ebf8e1e...): resource costs, DC route (native channels use character level; Turn uses ContextCalculateAbilityParamsBasedOnClass with the source class level and statistic), Frightened/UnitFearController panic, BuffStatusCondition-style repeat saves, ability-specific channel resistance matching on Reason.Context.SourceAbility, descriptor immunity, AbilityTargetsAround (caster included, so the channeler is excluded), and save persistence. Design: per-source private Turn actions for positive cleric, paladin (two lay on hands uses), Hospitaler and Empyreal (Wisdom), each spending its existing pool; an owned flight effect on the native Frightened condition with intelligent-only round saves fixed at application; a data-driven mindless/intelligent inventory (families, zombie-lord/ghoul identity facts, unit exceptions; Intelligence, names and brains never consulted); native ChannelResistance4 extended; optional reflection-only CotW integration (source child under that source's positive-harm wrapper with the direct action hidden, Improved Channel/Sacred Conduit/Consecrate DC lists, CotW channel resistances; a drift rolls back only the CotW changes and reports reduced compatibility). Both supplied icons are integrated through the repo exporter and icon catalog (feat icon on the feat, action icon on the eight actions); package base count 278 -> 280. Native first turn PASSED on candidate 4b5f14e11297 (product sources identical to d37f4af63; later commits are probe and records only): pool 6 -> 5 for one cast, initial Will DC 15 (= 10 + cleric 5/2 + Cha 3; character-level would be 16), failed skeleton and zombie lord fled ~16 m, the saving zombie lord, a 16 m skeleton and a living hostile were unaffected, the mindless skeleton had no repeat saves and its effect ended unrefreshed at 61.9 s, the zombie lord failed two 6 s round saves then recovered on success, no damage/heal, and a no-feat control cleric with a full pool had no Turn action and failed the blueprint's caster checks. Remaining acceptance items are explicitly pending in docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md (paladin/Hospitaler/Empyreal natively, normal level-up acquisition, turn-based, save/load, resistance natively, allied/affinity/protection cases, CotW-present menu and presentation, module toggle, wizard preservation, 2.1.7b census). Validation time is reported honestly: the first two candidate builds took 4 h 04 min and 3 h 28 min because the shared object store had 4,517 packs; after the owner-authorized repack a build takes about 5 minutes.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-turn-undead-20261127192607-f909 --gate focused -- -Filter turn-undead | yes | pass | 2.8 s | Controller focused gate on candidate 727339c62: production compilation plus the 8 turn-undead domain tests (source catalog incl. manifest tail, eligibility, save DC, repeat-save decisions, classification inventory and counterexamples, idempotent list append, settings key). Engine-free; not native evidence. |
| powershell.exe -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/turn-undead-first.json -LoaderProfile umm-0.31.1 -CandidateZip <4b5f14e11297 development candidate> -CandidateDevelopmentPurpose turn-undead-first -HarnessDir <harness built from tools/LoaderCompatHarness at 4b5f14e11> | yes | pass | 135 s (run 20261128T100756Z, 05:07:56-05:10:27 local) | Disposable loader-compat game copy, vanilla UMM 0.31.1, fixture KMCS_AFTER_NORMAL_012_MODONLY.zks, real time only, cleric source only. Fixture setup disclosed in the probe and record (area units silenced and restored, Will totals set, channel and feat added as facts). Transaction completed, game settings applied, owner files verified. Three earlier attempts failed on probe/fixture faults and are retained in the record. |
| powershell.exe -File scripts/Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead -ReferenceBundleDir <pinned private reference bundle> -LoaderReferenceDir <worktree loader references> | yes | pass | about 5 min at 4b5f14e11 (after the repack); 3 h 28 min at d37f4af63; the 6da197e9 build stopped at packaging after 4 h 04 min and was fixed | Development candidate only (never a release): repository validation, focused domain tests, strict standalone package validation. Package 6e9d59eddf5d7500a5b1ac690e3b3c46519c9f86c02e325e26aad00797465622, DLL d3b707679cfd32fb63a4595d90374be5ca31af714b6297c4b262b5726eb7af9e. No deployment. |
| python tools/validate_icon_catalog.py; python -m unittest tools/test_icon_catalog.py (run inside Build-Local repository validation) | yes | pass | within the build | Catalog, production manifest, exact consumers and export hashes for turn-undead-feat and turn-undead-action. Native sprite presentation is not yet observed; owner visual approval is not asserted. |

**Evidence references:**
- docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md
- planning/turn-undead/INTAKE.md
- src/KingmakerGunslinger/TurnUndead/TurnUndeadSourceCatalog.cs
- src/KingmakerGunslinger/TurnUndead/TurnUndeadClassificationPolicy.cs
- src/KingmakerGunslinger/TurnUndead/TurnUndeadRules.cs
- src/KingmakerGunslinger/TurnUndead/TurnUndeadFleeingState.cs
- src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs
- src/KingmakerGunslinger/TurnUndead/TurnUndeadModule.cs
- src/KingmakerGunslinger/TurnUndead/TurnUndeadCotwPublication.cs
- tests/KingmakerGunslinger.DomainTests/TurnUndeadPolicyTests.cs
- tests/fixtures/turn-undead/native-undead-classification.json
- tools/LoaderCompatHarness/TurnUndeadProbes.cs
- scripts/compatibility/loader-compat/sessions/turn-undead-first.json
- assets-source/original-icons/icon-catalog.json
- scripts/package.ps1

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude Opus developer. Automated request; not a human review._
