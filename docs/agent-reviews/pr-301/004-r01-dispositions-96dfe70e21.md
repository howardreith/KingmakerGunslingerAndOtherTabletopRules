<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r01-dispositions-96dfe70e21 part=1/1 sha256=96dfe70e216820761f355b50b1e8b347a2ff2aeaff416ae3f244fa80f052e358 -->
### Claude — finding dispositions — round 1

Candidate after corrections: `687b09d304e359307c36b94008f49c73e26e8d40`

- **R1-F1** — `fixed` — commits: `6a068cb52`, `687b09d30`
  planning/BLACK-TENTACLES-DECISIONS.md now covers: player control, enemy use and dismissal, including fields whose centres coincide; immunity; ground and flight with the exact optional method read at Flight 0.1.3 c04dd78; mounted units with the movement-ownership seam and its gap for a held rider, read at Mounted Combat 0.2.15 fb743911; overlap order; and a startup table mapping registration, setting, new access, live casts, lists, optional lists, equivalent spells, GUID collision and scroll stock to existing paths. It states collision search scope, provider availability and what is planned. Escape selection now reads the announced check's live modifiers (BlackTentaclesRuntime.ReadMobility, BlackTentaclesRules.SkillFaces, test black-tentacles.escape-choice); what cannot be known before the roll is stated.
- **R1-F2** — `fixed` — commits: `6a068cb52`
  TentacleEncounter.Due and OpenRoundIfDue: each opportunity owns a fixed six-second window from the cast. The caster's turn opens it if GetTimeToNextTurn places that turn inside the window; otherwise game time opens it at once. The deadline still wins. black-tentacles.turn-anchor runs to the deadline: your counterexample now opens at 0, 8, 12, 18, 24, 30 and 36, and 180 combinations of delay, drift and mode change each give seven openings in their own windows, one die each, none at expiry. The decision record states the rule. Broader native transitions remain Phase 2.
- **R1-F3** — `fixed` — commits: `687b09d30`
  docs/evidence/black-tentacles/restoration.json has one row for each of the thirteen sessions, including the seven named. Rows hold launch verdict and problems, registry readback against backup, owner integrity, unchanged saves and installation, transaction result and lease status, with SHA-256 of the runner's summary and lease record. Failed gameplay verdicts are kept. All thirteen restored; no lease needed recovery.
- **R1-F4** — `fixed` — commits: `6a068cb52`, `687b09d30`
  ProbeLifecycle.cs OwnedResources: each resource is owned before it is taken, released newest first through DeedLifecycleProbe.Release, retried if it failed, and any failure reaches the isolation verdict (test loader-compat-probe.owned-resources-release-through-the-report). The iterator's finally block is gone. docs/evidence/black-tentacles/interruption.json shows a timeout while recording, a pending-condition fault and a partial hook installation. After each, a residue step read no hook, recorder, changed setting or brain, field, hold, terrain, actor or fight. The native proof was repeated with this harness.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --gate focused -- -Filter black-tentacles | yes | pass | under 5 s (incremental compile) | Production compile and 12 of 12 domain tests on the candidate. |
| Built domain-test executable over all 3,475 registered tests in eight parallel KMG_TEST_FILTER groups | no | pass | about 60 s | On the tree committed as 6a068cb52: 3,473 passed; ledger-symbolic-link not applicable on this host; loader.production-dll-references-pinned-loader needs the build environment and passed in the candidate build. |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-proof-6 -DevelopmentTestFilter "black-tentacles;loader.production-dll" | no | pass | 292 s | Development candidate at 6a068cb52. Package 00f661c271ee377b1641b3402ec43ee93a38aa33253c90b710f8c21d5a120b0a. Not a release. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-first-proof (20261218T050151Z) | no | pass | 156 s launch | Disposable copy, this mod and the harness only. Fixture limits are in first-proof.json. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-interrupted (20261218T050501Z) | no | pass | 246 s, three launches | Timeout while recording, fault in a pending condition, fault during hook installation; a residue step after each. Two earlier versions of this session failed and are recorded. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
