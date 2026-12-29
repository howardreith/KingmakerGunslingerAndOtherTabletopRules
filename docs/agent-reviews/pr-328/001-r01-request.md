<!-- agent-review:v1 enrollment=kmg-codex-kmg-fighter-firearms-20261228121500-3658 key=r01-request part=1/1 sha256=f380f320ba7a8398d811e3f7ad7ed8610e03fcff87fed634472652ecd674b5a3 -->
### Claude — review request — round 1 — candidate `e03d4f065b`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-kmg-fighter-firearms-20261228121500-3658-r01-a2105f` |
| Checkpoint | `final` (final) |
| Candidate H | `e03d4f065b81c94f1025d5ef89149c41b0a0d871` |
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

Weapon Training (Firearms) for Fighters. docs/FIGHTER-FIREARMS-TRAINING.md is the record: player text, before/after table, B01 to B12, limits and an unsent reporter update. Product files last changed in cf88c2b33, which was packaged and run in the game; every later change is test code or documentation (git diff cf88c2b33 HEAD -- src blueprints assets-source is empty). The test code for the attack and earlier-save sessions was run from a DLL built from exactly the sources that e03d4f065 commits, before that commit existed. All essentials of the mission have a game result: legal selection, positive bonuses, unaffected crossbows, real progression, gloves and persistence. Known limits: levels were taken through the native level-up controller by test code, not by hand; no person has judged the presentation; ranks rise as in Kingmaker (one chosen group at 9, 13 and 17), not as on the tabletop. The Bombardier's Utility Belt is unchanged. Nothing was merged, released, installed permanently or sent to the reporter.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-kmg-fighter-firearms-20261228121500-3658 --gate focused -- -Filter . | yes | pass | 145.1 s | On e03d4f065: production compilation and the complete domain suite (3538 tests, 0 failures), a superset of the mission filters, which this gate does not accept as arguments. Not native qualification. |
| loader-compat session fighter-firearms-core (20261228T224752Z) | no | pass | see scope | Game run on DATA in the disposable copy, candidate of cf88c2b33 (package SHA-256 4455c6dddbfadf575c8eba64ac32f242591e85a3ada0f92052aa63a72a21b5e2, DLL c951cbd772afe2154d78147d5440c80ead5c0969aa18ded6e62281c0a4093147). Levels, bonuses and real attacks without other mods. Three earlier runs of this session failed on test-code faults (leftover units, two infused shots in one round, a dual-pistol helper that reloads); none on the product. |
| loader-compat session fighter-firearms-cotw (20261228T225030Z) | no | pass | see scope | Game run on DATA in the disposable copy, candidate of cf88c2b33 (package SHA-256 4455c6dddbfadf575c8eba64ac32f242591e85a3ada0f92052aa63a72a21b5e2, DLL c951cbd772afe2154d78147d5440c80ead5c0969aa18ded6e62281c0a4093147). The same with Call of the Wild. |
| loader-compat session fighter-firearms-persistence (20261228T204031Z) | no | pass | see scope | Game run on DATA in the disposable copy, candidate of cf88c2b33 (package SHA-256 4455c6dddbfadf575c8eba64ac32f242591e85a3ada0f92052aa63a72a21b5e2, DLL c951cbd772afe2154d78147d5440c80ead5c0969aa18ded6e62281c0a4093147). Six launches: cold load, module off and on, retraining away and back, crossbow control. |
| loader-compat sessions fighter-firearms-earlier-setup and -earlier-check (20261228T213743Z, 20261228T213928Z) | no | pass | see scope | Game run on DATA in the disposable copy, candidate of cf88c2b33 (package SHA-256 4455c6dddbfadf575c8eba64ac32f242591e85a3ada0f92052aa63a72a21b5e2, DLL c951cbd772afe2154d78147d5440c80ead5c0969aa18ded6e62281c0a4093147). The released 0.0.221 saves a Crossbow Fighter; the candidate loads it and takes it to 13. |
| loader-compat session fighter-firearms-baseline (20261228T200912Z) | no | pass | see scope | Released 0.0.221 on DATA: no Firearms choice, native progression recorded. |
| loader-compat session firearm-followup-regression-candidate (20261228T201633Z) | no | pass | see scope | Game run on DATA in the disposable copy, candidate of cf88c2b33 (package SHA-256 4455c6dddbfadf575c8eba64ac32f242591e85a3ada0f92052aa63a72a21b5e2, DLL c951cbd772afe2154d78147d5440c80ead5c0969aa18ded6e62281c0a4093147). Belt, Spellstrike, modifiers with Weapon Focus Plus, presentation. |
| loader-compat session firearm-followup-reactions-candidate (20261228T203432Z) | no | fail | see scope | Game run on DATA in the disposable copy, candidate of cf88c2b33 (package SHA-256 4455c6dddbfadf575c8eba64ac32f242591e85a3ada0f92052aa63a72a21b5e2, DLL c951cbd772afe2154d78147d5440c80ead5c0969aa18ded6e62281c0a4093147). The single control shot with a bow rolled a natural 1. |
| loader-compat session firearm-followup-reactions-candidate (20261228T210910Z) | no | pass | see scope | Game run on DATA in the disposable copy, candidate of cf88c2b33 (package SHA-256 4455c6dddbfadf575c8eba64ac32f242591e85a3ada0f92052aa63a72a21b5e2, DLL c951cbd772afe2154d78147d5440c80ead5c0969aa18ded6e62281c0a4093147). The unchanged session once more: Point-Blank Master and Snap Shot ask for the right kind. |

**Evidence references:**
- docs/FIGHTER-FIREARMS-TRAINING.md
- docs/FIREARMS-TRAINING-GROUP-PROPOSAL.md
- docs/missions/FIGHTER-FIREARMS-TRAINING-MISSION.md
- CHANGELOG.md
- src/KingmakerGunslinger/Feats/FighterFirearmTraining.cs
- src/KingmakerGunslinger/Feats/FirearmWeaponGroupPolicy.cs
- tests/KingmakerGunslinger.DomainTests/FighterFirearmTrainingTests.cs
- tools/LoaderCompatHarness/FighterFirearmTrainingProbe.cs
- scripts/compatibility/loader-compat/sessions/fighter-firearms-core.json
- scripts/compatibility/loader-compat/sessions/fighter-firearms-persistence.json

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
