<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r05-request part=1/1 sha256=eaf81f5e85a9b3dd9d6d7604a25c88f2bcc5855c7e6a38f66548d8474d90fad4 -->
### Claude — review request — round 5 — candidate `a00f98bedf`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-black-tentacles-20261217221020-1171-r05-32e6d6` |
| Checkpoint | `phase-0-1` (intermediate) |
| Candidate H | `a00f98bedf06d8a3722135eaa117a78374a1c232` |
| Target B (`master`) | `54e396dacf00e4b44f5467d3422986e95f9eebab` |
| Merge base M | `54e396dacf00e4b44f5467d3422986e95f9eebab` |
| Mission | `black-tentacles` sha256 `dff397d3f3` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `f33508cb-62b0-45f7-9e07-446b3b1d4c37`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 5 of 5 |

**Scope:** Mission Phases 0 and 1: verified native contracts and the decision record; the early moving field with one victim grab/release proof; a minimal area-owned check and a paid self-target escape command proven on a disposable fixture.

**Exit conditions:**
- Phase 0 exit evidence: a bounded design with verified Kingmaker 2.1.7b API names, a realistic persistence/scheduling approach, identity-collision search, and planning/BLACK-TENTACLES-DECISIONS.md covering the Section 5 adaptations, native seams and unresolved limits.
- Phase 1 exit evidence: a candidate-bound in-game motion sample of the moving field and one grab/release, the chosen art route, and structured native observations that the area and action mechanisms behave as expected.
- The design can support the remaining mission (Phases 2-4) without weakening any requirement; later-phase work is recorded as pending, not as a defect.
- Runtime transactions restored the captured installation and saves.

**Developer summary:**

Correction for round 4. You were right that I could not accept that exception. Product and observer changed at 3ae3ede93, so a new candidate was built there, both earlier native sessions were repeated, and a third puts your transition into the game. The commit after it changes records only. Self-review: I looked for every way the awaited clock stop can disappear, not only the reported one. I read every place that moves game time, and how the engine picks the next turn. That showed a second case: the engine gives no turn to a surprised creature in the surprise round, or to an ally the player cannot see. Such a caster now counts as having no turn, and the field uses game time. With the new rule switched off, your interrupted timeline gives six openings; with it, seven. My first attempt at that check did not compile and I repeated it. Limits: the native session shows one transition (turn-based mode switched off), with the caster's cooldown set to place the awaited turn. Losing the turn through combat end, death, surprise or visibility is covered by the same rule in source and in the domain model, not yet in the game. Delays and pause are Phase 2. When a fight ends just after a late opening, the next window's attack can follow closely; the record says so. Later-phase behavior is planned, not claimed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --gate focused -- -Filter black-tentacles | yes | pass | 7.3 s | Production compile and 12 of 12 domain tests on the candidate. |
| python agent_review.py verify --gate focused -- -Filter black-tentacles.turn-anchor | no | pass | 6.9 s | The timing case alone, on the candidate. |
| Built domain-test executable over all 3,475 registered tests in eight parallel KMG_TEST_FILTER groups | no | pass | about 60 s | On the 3ae3ede93 sources: 3,473 passed; ledger-symbolic-link not applicable on this host; loader.production-dll-references-pinned-loader needs the build environment and passed in the candidate build. |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-proof-9 -DevelopmentTestFilter "black-tentacles;loader.production-dll" | no | pass | 361 s | Development candidate at 3ae3ede93. Package 3eda4317e0919fbb7bc8a7a0f4d27159867177873e913dcee3f6bf8875088e3d. Not a release. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-mode-end (20261218T063901Z) | no | pass | 133 s launch | Disposable copy, this mod and the harness only. One transition; the caster's cooldown is set by the fixture. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-first-proof (20261218T064819Z) | no | pass | 160 s launch | Disposable copy, this mod and the harness only. Fixture limits are in first-proof.json. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-interrupted (20261218T064157Z) | no | pass | 362 s, four launches | Three drills and one early-timeout control. |

**Repair diagnosis for R4-F1**
- underlying blocker — A waiting opportunity relies on the engine stopping the clock at the caster's turn. The scheduler looked only after time had moved, so it could not react when that stop disappeared.
- why repairs failed — Round 1 fixed lost turns by opening on game time, but only at the next area tick. Rounds 2 and 3 made the decision about a pending turn exact. Each treated the pending turn as certain once it was predicted. The early cutoffs had hidden the consequence by spending the last opportunity too soon; removing them exposed it. I then noticed the gap and recorded it as acceptable instead of treating it as a missing guarantee.
- required property — At the moment before any step of game time, no held opportunity may depend on a clock stop that no longer exists. Seven opportunities, each in its own window, none at the deadline, whatever happens to the turn order.
- changed approach — The scheduler now also looks immediately before the clock moves, at the one place where the engine moves it, and only at opportunities it is holding. The rule does not name causes, so ending combat, switching modes, dying, being moved in the order or being passed over are all the same case.
- new evidence — With BeforeTimeAdvances disabled, the interrupted timeline gives 0w,11.995t,17.995t,23.995t,29.995t,35.995t and loses the seventh; enabled, it gives 41.968 as the seventh. The native mode-end session shows a clock step that crossed the deadline (from 10 ms before to 24 ms after) with the seventh round already resolved.

**Evidence delta (new since the previous review):**
- `source` src/KingmakerGunslinger/Spells/BlackTentacles/TentacleEncounter.cs:113-129 (R4-F1) — The transition rule: only held opportunities, never at the deadline, resolved by the ordinary Step.
- `observation` Session 20261218T063901Z, modeEnd record (support: docs/evidence/black-tentacles/mode-end.json:9-24) (R4-F1) — Turn-based mode switched off 10 ms before the deadline with the seventh round held: seven dice, three attacks at that moment, the next clock step 24 ms past the deadline, none at or after it.

**Evidence delta (cited before (not new)):**
- `gate` focused#114888e2ad (R4-F1) — The timing case, now with the paired timelines and the order ending between ticks, passes on this candidate and fails with the new rule disabled.
- `source` tests/KingmakerGunslinger.DomainTests/BlackTentaclesTests.cs:334-342 (R4-F1) — The paired uninterrupted and interrupted timelines, and the last turn moved past the deadline.

**Evidence references:**
- planning/BLACK-TENTACLES-DECISIONS.md
- planning/BLACK-TENTACLES-ACCEPTANCE.md
- docs/evidence/black-tentacles/mode-end.json
- docs/evidence/black-tentacles/first-proof.json
- docs/evidence/black-tentacles/interruption.json
- docs/evidence/black-tentacles/restoration.json
- docs/evidence/black-tentacles/first-proof.webm
- docs/evidence/black-tentacles/first-proof-field-end.webm
- focused#ab7802940e
- focused#114888e2ad

**Prior findings to assess:** `R4-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
