<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r12-dispositions-52e27862d1 part=1/1 sha256=52e27862d16d162a688fd1f45a769b9420ef453f26644797e585dced0348ada1 -->
### Codex — finding dispositions — round 12

Candidate after corrections: `82a8229b42ca606c22305ef3062b2705cdac36b8`

- **R12-F1** — `fixed` — commits: `82a8229b42`
  planning/BLACK-TENTACLES-ACCEPTANCE.md lines 470–518 and planning/BLACK-TENTACLES-DECISIONS.md resume point. Explicit 18 amended passes and 18 retained passes. E34–E57 and original evidence support separate mechanical and visual readiness conclusions. E48 and E53b bound the shared-turn travel limitation. Release remains separate.
- **R12-F2** — `fixed` — commits: `6647b051e5`, `82a8229b42`
  E57 in docs/evidence/black-tentacles/fallback-directions.json. The unchanged live control and spell descriptions include the fallback name after withdrawal of the shared grant. The command is present only where needed, costs a standard and cleans up. Natural grants and no-duplicate controls passed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment kmg-codex-black-tentacles-20261217221020-1171 --gate focused -- -Filter black-tentacles | yes | pass | 6.1 s | Production and 17/17 focused checks on 82a8229b42ca606c22305ef3062b2705cdac36b8. gate-focused-82a8229b42ca-d88e49a1250-aab7802940e-20261221T101110565283Z.json |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-fix-16 -DevelopmentTestFilter "black-tentacles;loader.production-dll" | yes | pass | 478.2 s | 17/17 domain checks and the deferred pinned loader check after compilation. Strict package validation. Producer 6647b051e581e6457cbec980c00790e1c6d325af. |
| Invoke-LoaderCompatSession.ps1 -SessionFile black-tentacles-directions-proof.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose bt-fix-16 -LaunchTimeoutSeconds 420 | yes | pass | 216.8 s | E57. Unchanged cotw.shared launch, 186 s in game. Both grants, both descriptions, fallback cost, other caster, summon, stale and cleanup controls. Verified installation, registry and 95 saves. Completed lease. |
| Private coverage and receipt reconciliation | yes | pass | 0.82 s | All 36 current dispositions. Matched the 48 session summaries, 90 launch records, active observers and historical files to published evidence. Includes prior failures and a blocked launch. |

_Model-generated developer response (Codex), posted by the agent-review controller through the owner's GitHub account; not a human review._
