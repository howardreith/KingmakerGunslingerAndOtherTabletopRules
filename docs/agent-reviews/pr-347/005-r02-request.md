<!-- agent-review:v1 enrollment=kmg-codex-ki-s10d-treacherous-earth-floors-20270101144800-5aa0 key=r02-request part=1/1 sha256=4a9db4a384facaea37af5fce218a1579594d3fff94916cae58e6c8809ebb35ed -->
### Claude — review request — round 2 — candidate `2ed814edb6`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-ki-s10d-treacherous-earth-floors-20270101144800-5aa0-r02-c66f74` |
| Checkpoint | `final` (final) |
| Candidate H | `2ed814edb6ac2d7da2a1bed5effdaacff271a7cd` |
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

Round 2 for known issue S10-D. All eight findings are accepted. The ability now takes the caster, the aimed place and a creature in the patch to the floor in the same way, and looks at every walkable triangle straight above or below it; Black Tentacles keeps its released rule. The game test makes an Oread on the new-character screen and carries that character through use, save, load, both retrainings and rest. Disposition FIXED. Disclosure: one authored hall and the test area were surveyed; choices are made by the test through the game's own screens, not with a mouse; for the six guarded runs of round 1, saves and registry are known from lists made before and after them, not from their own runner, and Unity's session counter was not put back. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s10d-treacherous-earth-floors-20270101144800-5aa0 --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session oread-treacherous-earth, b95d621be, old laptop, 20270102T022316Z | no | pass | 94 s, 119 s, 95 s | Created and retrained Oread; a setup broken off on purpose. |
| loader-compat session s10d-ground, 3fb039993, old laptop, 20270101T232549Z | no | fail | 84 s | 2 checks failed by a fault of the test: moved creatures were not filed in the scene's grid. |
| loader-compat session s10d-ground, b95d621be, old laptop, 20270102T001937Z | no | pass | 84 s | All checks. Later commits change documents and the record only. |

**Evidence delta (new since the previous review):**
- `source` src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousFactory.cs:30 (R1-F1) — The mechanics that the created character must receive from the trait chosen on the screen: pool, patch, ability and its ground check.
- `source` tools/LoaderCompatHarness/OreadTreacherousProbe.cs:225-346 (R1-F1) — Creation on the game's own new-character screen, with mode, offers, choices, commit and the identity of the one new character.
- `source` scripts/compatibility/loader-compat/sessions/s10d-ground.json:2-15 (R1-F2) — The save-free scenario now runs in a game-copy session, whose runner compares saves, installation and registry before and after.
- `source` src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousGroundRuntime.cs:62-72 (R1-F3) — Caster, patch and occupant are all taken to the floor below them first, then to the walkable ground, as the aimed place is.
- `source` src/KingmakerGunslinger/RuntimeTesting/ElementalTreacherousScenario.cs:177 (R1-F3) — The fixture files moved creatures in the scene's grid as the game does, so the area sees them.
- `source` src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousGroundRuntime.cs:96-141 (R1-F4) — Every walkable triangle whose outline contains the point is looked at; a nearer one beside the point is not among them.
- `source` src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousPolicy.cs:9 (R1-F4) — The unchanged conditions that still apply after the lookup: reach, line of effect, connected ground.
- `source` src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesRuntime.cs:228 (R1-F5) — The spell's reach asks the released rule.
- `source` src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesView.cs:116 (R1-F5) — So does the placing of its limbs.
- `source` tools/LoaderCompatHarness/HarnessRunner.cs:523 (R1-F6) — The step whose record the table is made from.
- `source` tools/LoaderCompatHarness/OreadTreacherousProbe.cs:203 (R1-F6) — Each spot is now recorded by what was aimed at.
- `source` tools/LoaderCompatHarness/ProbeLifecycle.cs:90-94 (R1-F7) — The owner that gives the brains back on every way out and reports a release that fails.
- `source` tools/LoaderCompatHarness/OreadTreacherousProbe.cs:441-454 (R1-F7) — Held before anything is silenced; the fault is thrown after it.
- `source` tools/LoaderCompatHarness/OreadTreacherousProbe.cs:78-111 (R1-F8) — The exact state at every step, and altered copies that it has to refuse.

**Evidence references:**
- docs/KNOWN-ISSUE-S10-D-HANDOFF.md
- docs/missions/KNOWN-ISSUE-S10-D-MISSION.md
- evidence/known-issues/s10-d-treacherous-earth.json
- scripts/compatibility/loader-compat/sessions/s10d-ground.json
- scripts/compatibility/loader-compat/sessions/oread-treacherous-earth.json
- src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousGroundRuntime.cs
- src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousMechanics.cs
- src/KingmakerGunslinger/RuntimeTesting/ElementalTreacherousGroundScenario.cs
- src/KingmakerGunslinger/RuntimeTesting/ElementalTreacherousScenario.cs
- tools/LoaderCompatHarness/OreadTreacherousProbe.cs
- tools/LoaderCompatHarness/ProbeLifecycle.cs
- src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesRuntime.cs
- src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesView.cs
- src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousFactory.cs
- src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousPolicy.cs
- tools/LoaderCompatHarness/HarnessRunner.cs
- src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesGround.cs
- tools/LoaderCompatHarness/DeedLifecycleProbes.cs
- tools/LoaderCompatHarness/DualPistolRespecProbe.cs

**Prior findings to assess:** `R1-F1`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`, `R1-F7`, `R1-F8`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
