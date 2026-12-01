<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-ver02-swallow-20261130141628-342d key=r01-request part=1/1 sha256=4ef1ecafaa04e92001ee7b3bbfb4c2190b3f4e9df9447a0cd32e0692c27c3212 -->
### Codex gpt-6.2-sol — review request — round 1 — candidate `d561106dd9`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-followup-s3-ver02-swallow-20261130141628-342d-r01-0b3be3` |
| Checkpoint | `final` (final) |
| Candidate H | `d561106dd9420c0d8b7acec3e4259ea0e263fa7a` |
| Target B (`master`) | `5adab6011f3f185ce0435d094d7fb70a2a0bac8c` |
| Merge base M | `5adab6011f3f185ce0435d094d7fb70a2a0bac8c` |
| Mission | `ver02-swallow` sha256 `057b1afec9` |
| Workflow | `c768f06dc7` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground Codex thread `01a22830-3e44-7321-9058-8dce221151a0`, CLI 0.172.0, models ['gpt-6.2-sol'], effort ['high'], sandbox ['workspace-write'], approvals ['on-request'] (CLI-recorded) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Review allowance | Shared foreground sprint `tabletop-followup-20261128-s3` |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Demonstrated one real RTWP D2 reachability route. The Purple Worm established a native hold, an independent Wizard completed a real Quickened Dominate Person action and the worm maintained the hold into an owned swallow. Native admission allowed a real paused save out of combat. Reciprocal ownership, the exact owned payload instance and an independent control buff survived that save. Product behavior stayed intact. The G5 fixture remains a separate requirement.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --enrollment kmg-codex-tabletop-followup-s3-ver02-swallow-20261130141628-342d --gate focused -- -Filter swallow | yes | pass | 23.0s | 3 passing domain cases and production compilation at the submitted source. Exact focused log SHA-256 2233914728df3cab79bac8cc5bc953baa9ea4da078d8b15531ad3a495e1170b5. |
| Invoke-LoaderCompatSession.ps1 -SessionFile tabletop-s3-swallow-d2-quickened.json -CandidateDevelopmentPurpose tabletop-s3-selected-native -LoaderProfile umm-0.31.1 with admitted launch product, exact pinned harness, and one named disposable fixture | yes | pass | 87s launch | 20261130T190841Z-umm-0.31.1-tabletop-s3-swallow-d2-quickened. Actual ability, relationship, native save and continuing state. Verified transaction, registry, installation, 95 owner saves and harness cleanup. No fresh-load/reset or G5 claim. |

**Child acceptance evidence**
- D1 — Read and cited prior save and reset records. Session/evidence selected native D2 reachability and preservation. Product logic stays unchanged.
- D2 — Verified product-only fixture and exact profile/package/loader/harness identities. No G5 qualification claimed.
- D3 — Ordinary native bite, grapple and maintain and real prepared Quickened command in the admitted controlled RTWP fixture. No direct construction of the principal relationship.
- D4 — Tracked exact holder/target IDs, native combat-save refusal then admission, live save transition, owned original payload and foreign buff equality, and disposal of observer and disposable units, along with exact guarded restoration.
- D5 — The selected invariant passed. Recorded earlier interrupted/setup/unsuccessful casts separately, with no established current product defect. G5 still needs its named fixture contract.

**Developer self-review**
Read prior suspension, inside-death, permitted-save and reset-on-reload records and inspected the selected complete fixture/runner/cleanup diff. Checked addressed spell caster, real command and slot debit, reciprocal IDs, before/after original buff and unrelated payload references, native save admission, no game-clock advance, transactional restoration and the earlier failed routes. Preserved the difference between initial fixture setup and principal actions. The first Quickened success left the target hostile; added an exact passive SR and saving-throw trace and used its actually observed results without controlling the dice. The selected save branch and intentional fresh-load reset remain separately evidenced.

**Evidence references:**
- https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/d561106dd9420c0d8b7acec3e4259ea0e263fa7a/docs/evidence/tabletop-followup-s3/swallow-d2.json
- Exact observed harness source d53371b0474f8c65e6d5df737455384dbfd06c2e, SHA-256 851aff8813fb335a82fc4af96386460d4954c507b9ed43aa23f0b6f2faf92943. Final diff after run adds evidence/docs and fixes one prose-only observer step description. The structured caster was the independent Wizard throughout.
- Exact development package, loaded product DLL and MVID, Kingmaker 2.1.7b, UMM 0.31.1, profile and fixture digests and separate earlier attempts are recorded in the linked evidence.

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex gpt-6.2-sol developer. Automated request; not a human review._
