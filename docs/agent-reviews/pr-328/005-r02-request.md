<!-- agent-review:v1 enrollment=kmg-codex-kmg-fighter-firearms-20261228121500-3658 key=r02-request part=1/1 sha256=3128535d91f16624d4e4f475f410d6b1effae299006d10248fbf07d04a529c60 -->
### Claude — review request — round 2 — candidate `9c5ee6c20a`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-kmg-fighter-firearms-20261228121500-3658-r02-bdf485` |
| Checkpoint | `final` (final) |
| Candidate H | `9c5ee6c20a27448e1458cc073f49f5bd0856b798` |
| Target B (`master`) | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Merge base M | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Mission | `fighter-firearms-training-mission` sha256 `9b3f85f17f` |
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

Second round for Weapon Training (Firearms). The product change is the exclusion of the Test Musket; everything else is stronger evidence. Product files last changed in 7d45a5084, which was packaged and run in the game on DATA; later commits change test code and documentation only. The test code of each passed session is in this branch's history and compiles to the harness file that sessions.json names. Known limits: levels were taken through the native level-up controller by test code, not by hand; no person has judged the presentation; ranks rise as in Kingmaker. The Bombardier's Utility Belt is unchanged. Nothing was merged, released, installed permanently or sent to the reporter.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-kmg-fighter-firearms-20261228121500-3658 --gate focused -- -Filter . | yes | pass | 161.8 s | On 9c5ee6c20: production compilation and 3538 of 3542 registered domain tests, 0 failures (focused gate; the filter selects every test whose name has a dot). Evidence reference focused#24b3817b65. Not the complete release suite and not native qualification. |
| loader-compat session 20261228T233146Z-umm-0.32.4-fighter-firearms-core | no | fail | 644 s in the game | DATA, disposable game copy. new attack comparison; three test faults. Launches: 01-core FAIL. Product DLL 00ae8457764c, harness 29f150cc46d0. |
| loader-compat session 20261229T000433Z-umm-0.32.4-fighter-firearms-core | no | fail | 358 s in the game | DATA, disposable game copy. test fault: the flaming property was put on before the gun was equipped, and the game removes it then. Launches: 01-core FAIL. Product DLL 00ae8457764c, harness 68113000d76b. |
| loader-compat session 20261229T001837Z-umm-0.32.4-fighter-firearms-core | no | pass | 300 s in the game | DATA, disposable game copy. choice, bonuses, gloves and attacks. Launches: 01-core PASS. Product DLL 00ae8457764c, harness 8297ea04b83d. |
| loader-compat session 20261229T002429Z-umm-0.32.4-fighter-firearms-cotw | no | pass | 343 s in the game | DATA, disposable game copy. the same with Call of the Wild. Launches: 01-cotw PASS. Product DLL 00ae8457764c, harness 8297ea04b83d. |
| loader-compat session 20261229T003047Z-umm-0.32.4-fighter-firearms-baseline-cotw | no | pass | 165 s in the game | DATA, disposable game copy. released 0.0.221 with Call of the Wild: choices only. Launches: 01-baseline-cotw PASS. Product DLL 9bdb33ce58c3, harness 8297ea04b83d. |
| loader-compat session 20261229T003412Z-umm-0.32.4-fighter-firearms-persistence | no | pass | 570 s in the game | DATA, disposable game copy. saves, retraining, module off and on. Launches: 01-setup PASS, 02-check PASS, 03-disable-gunslinger PASS, 04-module-off PASS, 05-enable-gunslinger PASS, 06-module-on-again PASS. Product DLL 00ae8457764c, harness 8297ea04b83d. |
| loader-compat session 20261229T004420Z-umm-0.32.4-firearm-followup-regression-candidate | no | fail | 1242 s in the game | DATA, disposable game copy. earlier repairs; in one shot of the first launch a companion hit the same target with a fire blast, and the test counted that save too. Launches: 01-ordnance-belt FAIL, 02-spellstrike PASS, 03-modifiers PASS, 04-presentation PASS. Product DLL 00ae8457764c, harness 8297ea04b83d. |
| loader-compat session 20261229T011358Z-umm-0.32.4-firearm-followup-belt-candidate | no | pass | 253 s in the game | DATA, disposable game copy. that launch again, with the test counting only the shooter's own saves. Launches: 01-ordnance-belt PASS. Product DLL 00ae8457764c, harness 089f3202fec6. |
| loader-compat session 20261229T011838Z-umm-0.32.4-firearm-followup-reactions-candidate | no | fail | 369 s in the game | DATA, disposable game copy. Point-Blank Master and Snap Shot; the single control shot with a crossbow rolled a natural 1. Launches: 01-master-snap-shot FAIL. Product DLL 00ae8457764c, harness 089f3202fec6. |
| loader-compat session 20261229T013919Z-umm-0.32.4-firearm-followup-reactions-candidate | no | pass | 393 s in the game | DATA, disposable game copy. the same, with a compared shot repeated after a natural 1. Launches: 01-master-snap-shot PASS. Product DLL 00ae8457764c, harness f698755eafb2. |
| loader-compat session 20261229T014621Z-umm-0.32.4-fighter-firearms-earlier-setup | no | pass | 95 s in the game | DATA, disposable game copy. the released 0.0.221 saves a Crossbow Fighter. Launches: 01-setup PASS. Product DLL 9bdb33ce58c3, harness f698755eafb2. |
| loader-compat session 20261229T014823Z-umm-0.32.4-fighter-firearms-earlier-check | no | pass | 94 s in the game | DATA, disposable game copy. this branch loads that save. Launches: 01-earlier PASS. Product DLL 00ae8457764c, harness f698755eafb2. |

**Evidence delta (new since the previous review):**
- `source` docs/evidence/fighter-firearms/sessions.json:454-699 (R1-F1) — Every session of this candidate and the last ones before it: result, files, seconds and restoration.
- `source` docs/evidence/fighter-firearms/cases.json:1746-1749 (R1-F1) — Belt: daily maximum bombs 8 to 12, ordnance 8 to 8.
- `source` docs/evidence/fighter-firearms/cases.json:495-500 (R1-F2) — The Test Musket has rank 0 and no bonus in every combination; the production and battered muskets have it.
- `source` docs/evidence/fighter-firearms/cases.json:521-569 (R1-F3) — Preview, cancellation and each glove step through native level-ups, Firearms beside Crossbows.
- `source` docs/evidence/fighter-firearms/cases.json:580-1025 (R1-F4) — Matched single shots with rolls, hands, targets, source and packets, normal and critical, and the crossbow control.
- `source` docs/evidence/fighter-firearms/cases.json:1051-1173 (R1-F4) — A pistol in each hand and a cone on the same two targets, matched.
- `source` docs/evidence/fighter-firearms/cases.json:571-579 (R1-F5) — Fighter 5 / Gunslinger 5: proficiency and permission before the second class, ranks and matched numbers per weapon.
- `source` docs/evidence/fighter-firearms/cases.json:1174-1177 (R1-F5) — Fighter 5 / Gun Chemist: the same facts.
- `source` docs/evidence/fighter-firearms/cases.json:1178-1389 (R1-F6) — Infused, flaming and cone shots packet by packet, the ordinary shot at zero ordnance, and the comparison refusing a moved bonus.
- `source` docs/evidence/fighter-firearms/cases.json:1390-1532 (R1-F7) — Released 0.0.221 and this branch with Call of the Wild: lists, prerequisites at 9, club exception.
- `source` docs/evidence/fighter-firearms/cases.json:1533-1567 (R1-F7) — Weapon Focus on five weapons with and without Weapon Focus Plus; Snap Shot per weapon kind.

**Evidence references:**
- docs/FIGHTER-FIREARMS-TRAINING.md
- docs/evidence/fighter-firearms/cases.json
- docs/evidence/fighter-firearms/sessions.json
- docs/evidence/fighter-firearms/extract.py
- docs/FIREARMS-TRAINING-GROUP-PROPOSAL.md
- docs/missions/FIGHTER-FIREARMS-TRAINING-MISSION.md
- CHANGELOG.md
- src/KingmakerGunslinger/Feats/FighterFirearmTraining.cs
- src/KingmakerGunslinger/Feats/FirearmWeaponGroupPolicy.cs
- tests/KingmakerGunslinger.DomainTests/FighterFirearmTrainingTests.cs
- tools/LoaderCompatHarness/FighterFirearmTrainingProbe.cs
- tools/LoaderCompatHarness/FighterFirearmLegalProbe.cs

**Prior findings to assess:** `R1-F1`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`, `R1-F7`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
