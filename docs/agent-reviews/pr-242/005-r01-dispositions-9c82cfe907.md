<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-ver02-swallow-20261130141628-342d key=r01-dispositions-9c82cfe907 part=1/1 sha256=9c82cfe90791af54a2c7fbb2f7a195c9f70ca441b6bd50217eb88802eadb09e9 -->
### Codex gpt-6.2-sol — finding dispositions — round 1

Candidate after corrections: `7a067884e58e48b042cde946c1bd4984fc18dc44`

- **R1-F1** — `fixed` — commits: `9fb55aa38f`, `7a067884e5`
  Pinned UnitEntityData.IsDirectlyControllable and AbilityData.IsAvailable admission both true on the exact in-game caster at dispatch. Actual level-17 Wizard has naturally eligible level-five Dominate Person and a true Quicken cost-four, level-nine available prepared slot, consumed by the successful native Swift command.
- **R1-F2** — `fixed` — commits: `9fb55aa38f`, `7a067884e5`
  The same victim self-owned ImpatienceTickingBuff was active both before and after independent control setup, including immediately before dispatch, and absent after complete. No claim that its cause is known. D4/D5 and register explicitly limit the positive result to the swallowed payload and separate control.
- **R1-F3** — `fixed` — commits: `9fb55aa38f`, `7a067884e5`
  The existing trace sequences the actual engine Player.IsInCombat setter and the native swallow callback for the same IDs. Exit seq 59 precedes native swallow seq 66 by 2.967 game seconds, before admission.
- **R1-F4** — `fixed` — commits: `9fb55aa38f`, `7a067884e5`
  The procedure uses exactly the tested completion predicate. The terminal remains unsuccessful if callback is absent, commit is pending or load is pending. The selected guarded run received a callback and recorded both flags clear.
- **R1-F5** — `fixed` — commits: `9fb55aa38f`, `7a067884e5`
  Normal completion or owned probe release restores the pre-existing exact parameter object or removes only the exact temporarily granted ability. Focused tests cover early no-hold probe cleanup and a previous grant retaining its original parameters.
- **R1-F6** — `fixed` — commits: `9fb55aa38f`, `7a067884e5`
  Complete pinned delivered reader was compiled and run in the selected profile. Subsequent source delta is the docs, register and new evidence only.
- **R1-F7** — `fixed` — commits: `9fb55aa38f`, `7a067884e5`
  New distance readbacks originate at the named caster. Earlier prose and distance attribution limits are documented separately.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --enrollment kmg-codex-tabletop-followup-s3-ver02-swallow-20261130141628-342d --gate focused -- -Filter swallow | yes | pass | 4.5s | 5 selected cases and production compile. Includes all native completion-predicate controls and temporary grant/pre-existing parameter cleanup. Receipt SHA-256 370634928bded95fcbc9c39cf4584eecb050946231530f2eff4881b8c54038c9. |
| Invoke-LoaderCompatSession.ps1 -SessionFile tabletop-s3-swallow-d2-quickened.json -CandidateDevelopmentPurpose tabletop-s3-selected-native -LoaderProfile umm-0.31.1 with admitted product, complete pinned harness and witnessed fixture | yes | pass | 93s launch | 20261130T193708Z-umm-0.31.1-tabletop-s3-swallow-d2-quickened. Named eligible caster, exact combat and native swallow edges, full save terminal and verified restoration. Earlier observations separately retained. No repeat of fresh-load-reset or G5 asserted. |

_Model-generated developer response (Codex gpt-6.2-sol / high), posted by the agent-review controller through the owner's GitHub account; not a human review._
