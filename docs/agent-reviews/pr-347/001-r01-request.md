<!-- agent-review:v1 enrollment=kmg-codex-ki-s10d-treacherous-earth-floors-20270101144800-5aa0 key=r01-request part=1/1 sha256=2d05aea2a489848380acc37e18818f82d41b92e191525cc0c5cd44a5425a50cc -->
### Claude — review request — round 1 — candidate `5b50da75ae`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-ki-s10d-treacherous-earth-floors-20270101144800-5aa0-r01-1f9b20` |
| Checkpoint | `final` (final) |
| Candidate H | `5b50da75aef1f774fa394769ba959ee09129496b` |
| Target B (`master`) | `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` |
| Merge base M | `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` |
| Mission | `known-issue-s10-d-mission` sha256 `0422fe0479` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `ec693ee5-de92-41fa-972f-ce1b51fd95d3`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Known issue S10-D. Treacherous Earth demanded that the aimed point lie within 10 cm of the game's simplified walkable triangles, but creatures and clicks rest on the real floor, which in the tested hall is up to 0.8 m away from them; there not one of 504 floor points was accepted. The rule now asks for the real floor under the point and walkable ground straight above or below it within one metre, and puts the patch on that floor. Points higher in the air, below the floor, beside the walkable ground or on ground not connected to the Oread are still refused. Disclosure: one authored hall and the guarded test area were surveyed; retraining choices are made by the test through the level-up controller; Black Tentacles asks the same helper whether two points share a surface. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s10d-treacherous-earth-floors-20270101144800-5aa0 --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session known-issues-characters, DATA, released 0.0.223 | no | fail | 94 s, 92 s | The baseline, an earlier form of the same steps beside another case: no floor point was accepted. |
| loader-compat session oread-treacherous-earth, old laptop, 814d3d0dd | no | pass | 101 s, 95 s | Race, retraining, a real use, save and load in a new process. |
| guarded laptop scenario disposable-elemental-treacherous-earth, released 0.0.223 | no | fail | 836 s | 3 of 68 checks failed, all three the test's own fault. |
| guarded laptop scenario disposable-elemental-treacherous-earth, 814d3d0dd | no | pass | 764 s | All checks, with triangles moved up and down and hovering places. |

**Evidence references:**
- docs/KNOWN-ISSUE-S10-D-HANDOFF.md
- docs/missions/KNOWN-ISSUE-S10-D-MISSION.md
- evidence/known-issues/s10-d-treacherous-earth.json
- scripts/compatibility/loader-compat/sessions/oread-treacherous-earth.json
- src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousGroundRuntime.cs
- src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousMechanics.cs
- src/KingmakerGunslinger/RuntimeTesting/ElementalTreacherousActionScenario.cs
- src/KingmakerGunslinger/RuntimeTesting/ElementalTreacherousGroundScenario.cs
- src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesGround.cs
- tools/LoaderCompatHarness/DeedLifecycleProbes.cs
- tools/LoaderCompatHarness/DualPistolRespecProbe.cs
- tools/LoaderCompatHarness/OreadTreacherousProbe.cs

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
