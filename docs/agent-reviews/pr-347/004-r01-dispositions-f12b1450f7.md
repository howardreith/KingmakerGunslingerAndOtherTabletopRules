<!-- agent-review:v1 enrollment=kmg-codex-ki-s10d-treacherous-earth-floors-20270101144800-5aa0 key=r01-dispositions-f12b1450f7 part=1/1 sha256=f12b1450f75ebd96b1fdb1c6e8eaff7768617c58c22e2aa891ddb6473d7d7e9f -->
### Claude — finding dispositions — round 1

Candidate after corrections: `2ed814edb6ac2d7da2a1bed5effdaacff271a7cd`

- **R1-F1** — `fixed` — commits: `2ed814edb6`
  tools/LoaderCompatHarness/OreadTreacherousProbe.cs:225-346; src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousFactory.cs:30. Accepted. The Oread of the lifecycle is now made in mode CharGen on the new-character screen, with Treacherous Earth picked from what the screen offers, and the same character is used, saved, loaded in a new process, retrained out and back, and rested. The retrained Oread and the real Aasimar stay as the comparison. Values: evidence/known-issues/s10-d-treacherous-earth.json, run round2, and the table in docs/KNOWN-ISSUE-S10-D-HANDOFF.md.
- **R1-F2** — `fixed` — commits: `2ed814edb6`
  scripts/compatibility/loader-compat/sessions/s10d-ground.json:2-15. Accepted. Records from that time were found for most of it: game-copy sessions on the same machine listed every save and installation file with its hash, and the registry, before and after each of the six guarded runs. All 118 saves and the resolution values are unchanged; of the installation only the loader's log differs; the few registry values that changed are named, and that they were not put back (docs/KNOWN-ISSUE-S10-D-HANDOFF.md:125; evidence/known-issues/s10-d-treacherous-earth.json, windowsAroundGuardedRuns). Every run that this round relies on, its failed one included, ran in a game copy with those comparisons: evidence/known-issues/s10-d-treacherous-earth.json, runs round2, round2Ground and round2GroundFirst.
- **R1-F3** — `fixed` — commits: `2ed814edb6`
  src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousGroundRuntime.cs:62-72; src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousMechanics.cs:117; src/KingmakerGunslinger/RuntimeTesting/ElementalTreacherousScenario.cs:177. Accepted. The guarded fixture combines lowered triangles with a hovering caster and a hovering creature: src/KingmakerGunslinger/RuntimeTesting/ElementalTreacherousGroundScenario.cs:293-330. It shows eligibility, the patch on the floor, difficult terrain, immunity with Wings of Air, and no effect on a hovering creature of another floor. The probe asks the conditions in the order of the product: tools/LoaderCompatHarness/OreadTreacherousProbe.cs:165-179.
- **R1-F4** — `fixed` — commits: `2ed814edb6`
  src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousGroundRuntime.cs:96-141; src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousPolicy.cs:9. Accepted. Your landing is a case now, from the landing and across the gap, with a place past the edge and an offset slope beside a seam: src/KingmakerGunslinger/RuntimeTesting/ElementalTreacherousGroundScenario.cs:338-376.
- **R1-F5** — `fixed` — commits: `2ed814edb6`
  src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesRuntime.cs:228; src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesView.cs:116; src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousGroundRuntime.cs:150-154. Accepted. Black Tentacles' file is that of master, and the two methods it asks are unchanged. A connected slope and two storeys, with triangles on the floor and raised, show its released answers beside this ability's: src/KingmakerGunslinger/RuntimeTesting/ElementalTreacherousGroundScenario.cs:378.
- **R1-F6** — `fixed` — commits: `2ed814edb6`
  tools/LoaderCompatHarness/OreadTreacherousProbe.cs:203; tools/LoaderCompatHarness/HarnessRunner.cs:523; docs/KNOWN-ISSUE-S10-D-HANDOFF.md:46. Accepted. The table separates places on the floor, the caster's own place and other creatures' places, and the handoff says that the released survey aimed at the point a ray hit, so only the floor row can be compared (docs/KNOWN-ISSUE-S10-D-HANDOFF.md:54). The endpoint of reach and line of effect and the action type are corrected too.
- **R1-F7** — `fixed` — commits: `2ed814edb6`
  tools/LoaderCompatHarness/ProbeLifecycle.cs:90-94; tools/LoaderCompatHarness/OreadTreacherousProbe.cs:441-454. Accepted. One launch breaks the setup off after silencing; the next step finds every creature acting again and the probe's own one gone (tools/LoaderCompatHarness/OreadTreacherousProbe.cs:462-477). The setup that is saved no longer continues after a failure.
- **R1-F8** — `fixed` — commits: `2ed814edb6`
  tools/LoaderCompatHarness/OreadTreacherousProbe.cs:78-111; tools/LoaderCompatHarness/OreadTreacherousProbe.cs:424. Taken up as well: pools, Stone Fist, patches and both race prerequisites are compared exactly.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s10d-treacherous-earth-floors-20270101144800-5aa0 --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session oread-treacherous-earth, b95d621be, old laptop, 20270102T022316Z | no | pass | 94 s, 119 s, 95 s | Created and retrained Oread; a setup broken off on purpose. |
| loader-compat session s10d-ground, 3fb039993, old laptop, 20270101T232549Z | no | fail | 84 s | 2 checks failed by a fault of the test: moved creatures were not filed in the scene's grid. |
| loader-compat session s10d-ground, b95d621be, old laptop, 20270102T001937Z | no | pass | 84 s | All checks. Later commits change documents and the record only. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
