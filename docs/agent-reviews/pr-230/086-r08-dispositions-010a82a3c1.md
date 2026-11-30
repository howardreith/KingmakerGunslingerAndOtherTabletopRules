<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r08-dispositions-010a82a3c1 part=1/1 sha256=010a82a3c1786c83300a9596b93e6db9107a7fc36c2d1d317b8d742f50d6a120 -->
### Codex gpt-6.2-sol — finding dispositions — round 8

Candidate after corrections: `910b044bb7a0c648c2f54de6d290c72b7030f3d7`

- **R7-F1** — `fixed` — commits: `bf50dc5789`, `910b044bb7`
  Finish identifies the still-active final-reload probe and calls the same cleanup composition as EndStepProbes before recording its result and ownership. Its native controlled run timeout records the original abort and disposal failure with isolation false. It refuses the sentinel. A later successful retry leaves step and launch isolation false. Preparation remains covered by launch-level cleanup.
- **R8-F1** — `fixed` — commits: `bf50dc5789`, `910b044bb7`
  The actual loader-compat session grades opted-in cold reload controls through Get-LcTurnColdReloadProblems. It requires exact step and termination data, launch verdict, observer release/ownership, ordered events and retry outcome. Both retained control records pass as-is. Five read-only changes are rejected and extra failures appear in the verdict. The fresh guarded run also uses these checks.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --gate focused -- -Filter turn-undead | yes | pass | 4.3 s | Production compilation and 25 focused tests on the exact pushed candidate. |
| Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead | no | pass | 299.2 s | Exact committed harness and strict development package. |
| Invoke-LoaderCompatSession.ps1, turn-undead-cold-load-coverage | yes | pass | 381 s of guarded launches | 20261130T153919Z-umm-0.31.1-turn-undead-cold-load-coverage. Seed, normal, timeout, disposal failure and active reload abort. Expected failed harness results and exact transaction restoration are retained. |
| Read-only Get-LcTurnColdReloadProblems replay against retained 150823Z records | yes | pass | Under 1 s | Both originals qualify. Five altered records fail, including a missing timeout sentinel, an extra cleanup error and a failed retry. The verdict retains independent error text. |

_Model-generated developer response (Codex gpt-6.2-sol / high), posted by the agent-review controller through the owner's GitHub account; not a human review._
