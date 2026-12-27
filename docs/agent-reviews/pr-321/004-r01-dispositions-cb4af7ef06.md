<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-mounted-0230-20261226151449-1540 key=r01-dispositions-cb4af7ef06 part=1/1 sha256=cb4af7ef06525e57fa54999933bf52ab1b683a4fce45198e3e15576beca84f97 -->
### Claude — finding dispositions — round 1

Candidate after corrections: `7e4ab949ea886a647ed595fae1702f11ae36a951`

- **R1-F1** — `fixed` — commits: `95543e3ee4`, `583b70f6fc`
  Fixed in the adapter without replay. A second prefix, KeepRefusedAttack on Mounted Combat's CancelSelectedInput, skips only the call whose reason is the ground-order report, only in turns, and only when Mounted Combat's own CanMovePairedMount refuses because of a hold; Stop, Hold, items, accepted orders and real time are untouched. Native, launch held-attack of run 20261226T232312Z: an ordered attack survives a direct walk and a real pointer click as the same command object, the click costs nothing, then exactly that object and the horse's follow-up strike once each in place. A stationary attack without any click is a separate case (heldStrike), and freeAttackThenWalk shows that an obeyed click still replaces an attack. The old build loses the attack and walks 2 m (run 20261226T225243Z).
- **R1-F2** — `fixed` — commits: `583b70f6fc`
  mounted-arrival now switches turn-based mode on before any enemy exists (beforeAnyEnemy: setting on, nobody in combat, no foe) and joins with alreadyInTurns; every observation of the encounter and the setting afterwards are checked. No Delay, incapacity or mode switch. The record keeps the two paid attempts, the walk to Success in the granting activation, and round 3 with all budgets renewed (run 20261226T232312Z, launch arrival). The old notes on the starting mode are corrected.
- **R1-F3** — `fixed` — commits: `583b70f6fc`, `740ff12ae7`, `7e4ab949ea`
  Every compared order now has a hold and a paired activation of its own; Afresh requires the live rider grip, a free horse, no commands, unspent accounts and the wanted selection before the order. No budget is written. The step control uses the player's step input, is read from the horse's own allocation and must be counted as a step. Isolated results replace the contaminated ones; the acceptance notes name them. One earlier claim is withdrawn: a ground click with the mount selected gives no order in turns, on either build.
- **R1-F4** — `fixed` — commits: `583b70f6fc`, `740ff12ae7`, `92765bb60c`
  HoldWatch runs every frame from the grip event to release, dismount or end of scene: farthest travel of both bodies, the rider's place on the horse, attachment, generation, walk identity, both Move cooldowns and MoveUsed, TimeMoved, TimeStepped, TimeForced. Travel and payment are separate verdicts, and it serves every mounted scene, not only the new ones. The Move cost of a full attack and the value that End Turn or a mode change writes are listed apart.
- **R1-F5** — `fixed` — commits: `583b70f6fc`, `5b9723a84b`, `bf26042703`, `41d8ebc5a2`
  FreeTravel no longer accepts a refusal or real time. TravelFaults judges the walk captured at dispatch: Success, immutable goal, same turn, activation and generation, attached throughout, never replaced, horse-only payment equal to the time moved, that time equal to way divided by speed, no Standard refund, within the allowance. Each passing walk's verdict is then asked about 15 or 16 spoilt copies and must reject all; one copy it wrongly accepted for free steps led to 41d8ebc5a.
- **R1-F6** — `fixed` — commits: `95543e3ee4`, `583b70f6fc`, `12c37dea86`
  Each launch records version, MVID and SHA-256 of both loaded mods and the active hooks on the seven bound methods. Owner(), which every hook uses, additionally asks Mounted Combat's IsCurrentPairOwner(PairOwner) about owner record and generation; launch held-real dismounts and remounts the same two before the fight and shows the rule in generation 3 instead of 2. evidence/black-tentacles-mounted/contract-receipt.txt: Test-MountedContract.ps1 runs the product's own Identify and Bind against the pinned DLLs of all five releases in separate processes.
- **R1-F7** — `fixed` — commits: `7e4ab949ea`
  evidence/black-tentacles-mounted/safety-receipt.txt holds the captured output with every named check, the commit, script hashes, duration and exit code.
- **R1-F8** — `fixed` — commits: `12c37dea86`, `7e4ab949ea`
  The queued walk is attributed to 20261226T200402Z (and 20261226T222644Z on the final build), attacks in place and Auto to 200823Z (223109Z). Historical statements are limited to 0.2.22, 0.2.23 and 0.2.30, which were run; 0.3.0 is described from its source only. Guide, decisions and acceptance notes agree.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-black-tentacles-mounted-0230-20261226151449-1540 --gate focused -- -Filter black-tentacles | yes | pass | 25.2 s | Production compilation and the related domain tests on the candidate. Not native qualification. |
| scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1 -ListChecks | yes | pass | see receipt | Receipt in evidence/black-tentacles-mounted/safety-receipt.txt. |
| scripts/compatibility/loader-compat/Test-MountedContract.ps1 -ProductDll <DLL of bt-fix-322> | yes | pass | see receipt | All five releases, offline. 0.3.0 was never run in a game. |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-fix-322 (12c37dea8) | yes | pass | about 6 min | Package ddf735706796..., DLL 932f6c473e6d..., strict package validation. Later commits change only the observer, records and notes. Never a release. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted-held (run 20261226T232312Z) | yes | pass | 5 launches, about 11 min | The decisive run on the repaired build. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted-held (run 20261226T225243Z) on the OLD build 0ae830a8d407 | no | fail | 5 launches, about 11 min | The reproduction. It is meant to fail and does; arrival passes. It also shows one gap of the verdict on free steps, closed in 41d8ebc5a. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted-edges (run 20261226T231550Z) | yes | pass | 112+92+90 s | Delayed case to arrival, spent action, mode switch with a second pair. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted-controls (run 20261226T220927Z) | yes | pass | 113+93+83 s | Both held with both release orders, rider only, unmounted companion. |
| Invoke-LoaderCompatSession.ps1, UMM 0.31.1, Mounted Combat 0.3.1, session black-tentacles-mounted, -ordinary and -real (run 20261226T222644Z, 232109Z, 223109Z) | yes | pass | 117 / 96 / 112 s | Queued walk through failure and retry; free riding in turns; real-time attacks and Auto choice. |
| Six runs that failed on the observer alone, kept as records | no | fail | see records | 20261226T212459Z, 215803Z, 221440Z, 222122Z, 222905Z, 230412Z; reasons in the acceptance notes. No held pair moved on the repaired build in any of them. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
