<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r14-dispositions-92208d6c67 part=1/1 sha256=92208d6c67485db72bc4e517dbee100b8bba0c0a689348fb431c5cb8a61bb81a -->
### Claude — finding dispositions — round 14

Candidate after corrections: `3ca3a381cbbd4e9347cc25d5816e96932398624c`

- **R14-F1** — `fixed` — commits: `3ca3a381cb`
  The receipt of 20261231T122838Z from its own session summary: evidence/tabletop-performance/timing-bt-fix-328-20261231.json:692 to evidence/tabletop-performance/timing-bt-fix-328-20261231.json:712. In words: docs/TABLETOP-PERFORMANCE-HANDOFF.md:681. No outcome was unknown.
- **R14-F2** — `fixed` — commits: `3ca3a381cb`
  Only the picture is claimed, and the missing roll and damage are stated: docs/TABLETOP-PERFORMANCE-HANDOFF.md:638. Verdict: docs/TABLETOP-PERFORMANCE-HANDOFF.md:16. The interval is start to start of the commands, from the stings lists in evidence/tabletop-performance/bt-fix-328-open-cases-20261231.json.
- **R14-F3** — `fixed` — commits: `3ca3a381cb`
  Ownership slowdown: docs/TABLETOP-PERFORMANCE-HANDOFF.md:679. Menu, both missing mods and the limit of the comparison: docs/TABLETOP-PERFORMANCE-HANDOFF.md:641 and evidence/tabletop-performance/bt-fix-328-open-cases-20261231.json:2810. Files changed after the package: docs/TABLETOP-PERFORMANCE-HANDOFF.md:47.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | 3.2 s | focused gate at this commit, filter loader-compat: builds the mod and the domain tests with their linked harness helpers. Not the complete harness or suite. |
| Invoke-LoaderCompatSession.ps1 -SessionFile sessions/long-walk.json, six launches A B B A A B, released v0.0.222 and bt-fix-328 | no | pass | 07:34 to 08:01 | All six launches valid; one scene, one machine. An earlier launch ended without figures because of a harness mistake and is not used. |
| Invoke-LoaderCompatSession.ps1 with sessions/performance-*.json, the existing recipes of the open cases and menu-without-races-unleashed.json on bt-fix-328 | no | fail | 158 min of launches | Most sessions pass. The failing ones are listed with their checks in bt-fix-328-open-cases-20261231.json and explained in the handoff; none is counted as a pass. |
| Invoke-LoaderCompatSession.ps1 with sessions/control-*.json, performance-menu-wasp, performance-looks and performance-coats on the released v0.0.222 | no | fail | 35 min of launches | Controls: the same checks fail in v0.0.222. Coats pass on both. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
