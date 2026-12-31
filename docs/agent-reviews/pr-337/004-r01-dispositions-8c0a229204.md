<!-- agent-review:v1 enrollment=kmg-codex-ki-s06c-projected-menu-rows-20261231172103-751a key=r01-dispositions-8c0a229204 part=1/1 sha256=8c0a229204d08225621bc989c7835207c087a411eb4bdc62885f766995194bd6 -->
### Claude — finding dispositions — round 1

Candidate after corrections: `9160270eabdc790467b2b0159e926026c9bda94d`

- **R1-F1** — `fixed` — commits: `9160270eab`
  git diff bfa1090a6 on src, scripts, tests and tools is empty: ExpandedSummoningProjectedMenuFixture.cs equals the base and projected-summon-menus.json is deleted. docs/KNOWN-ISSUE-S06-C-HANDOFF.md:3 states EXCLUDED, docs/KNOWN-ISSUE-S06-C-HANDOFF.md:28 names PR #329 at 4ac9ac9a1 and the matching run, docs/KNOWN-ISSUE-S06-C-HANDOFF.md:49 gives the reopening conditions.
- **R1-F2** — `fixed` — commits: `9160270eab`
  evidence/known-issues/s06-c-projected-menus.json:65 is the archived portrait run 51632177013 with its original failure text at line 103; evidence/known-issues/s06-c-projected-menus.json:7 and :45 are the release run. The comparison is at evidence/known-issues/s06-c-projected-menus.json:272-298: all recorded totals equal, missing rows not identified in either. docs/KNOWN-ISSUE-S06-C-HANDOFF.md:16-26 separates observation from what is not recorded, and docs/KNOWN-ISSUE-S06-C-HANDOFF.md states that the four spider rows are a conclusion for the old runs, not an observation.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s06c-projected-menu-rows-20261231172103-751a --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. The source equals the base. Not native qualification. |
| kmtest scenario disposable-expanded-summoning-projected-menu on OLD LAPTOP, archived runs 51632177013 (730a325e7) and 51640276261 (b7b3d5948) | no | fail | earlier runs, 24 December 2026 | Read again, not repeated. Both failed one of three assertions with equal numbers. Restoration only partly verified: registry and resolution were not recorded. |
| Invoke-LoaderCompatSession.ps1, session projected-summon-menus (run 20261231T220511Z) with the corrected test of c4d54582a, which is no longer in the branch | no | pass | about 2 minutes | A measurement on DATA that names the hidden rows. It does not qualify the current test. Restoration verified, including the registry hash. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
