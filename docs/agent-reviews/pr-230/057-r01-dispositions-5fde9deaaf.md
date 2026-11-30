<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r01-dispositions-5fde9deaaf part=1/1 sha256=5fde9deaaf7c015a1e630c363426322ac2a395d5c202144ff258e94ca74b1e63 -->
### Codex gpt-6.2-sol — finding dispositions — round 1

Candidate after corrections: `5d91bdbaa2c3502c379d3f3c437c9f1ef2828a8f`

- **R1-F1** — `fixed` — commits: `47068d6caa`, `5d91bdbaa2`
  docs/evidence/turn-undead/native-runs.json, run 20261129T183325Z-umm-0.31.1-turn-undead-cotw-registration, cotw-registration-boundary-stop, negativeControls. coreTextCollision records KMG.TurnUndead.Cleric.Name rejected in a real factory exception, one registration started, zero after detection, zero strays and an outer slot refusal.
- **R1-F2** — `fixed` — commits: `47068d6caa`, `5d91bdbaa2`
  docs/evidence/turn-undead/native-runs.json, run 20261129T183325Z-umm-0.31.1-turn-undead-cotw-registration, cotw-registration-boundary-stop, negativeControls. baselineUnreadablePack records the private baseline becoming unreadable before the requested control. The control was not applied, zero registrations started, and the enclosing cleanup report contains the exact CurrentPack failure. The enclosing slot refused reuse; the eight original cases were retained.
- **R1-F3** — `fixed` — commits: `47068d6caa`, `5d91bdbaa2`
  docs/evidence/turn-undead/native-runs.json, run 20261129T183325Z-umm-0.31.1-turn-undead-cotw-registration, cotw-registration-boundary-stop, negativeControls. lostForeignExtra records the calculator alive and supplied extra destroyed just after child release. The wrapper cleared the calculator and forwarded both exact failures. The enclosing slot refused reuse. preexistingWithForeignExtra still shows successful preservation.
- **R1-F4** — `fixed` — commits: `47068d6caa`, `5d91bdbaa2`
  docs/evidence/turn-undead/native-runs.json, run 20261129T183325Z-umm-0.31.1-turn-undead-cotw-registration, cotw-registration-boundary-stop, negativeControls. paladinExtraTextCollision uses two private copies with identical rejected KMG.TurnUndead.PaladinExtra.Name. The real fallback preserved the core registration and reported the named collision, stopped the loop, restored the original packs, and refused the enclosing slot. Healthy and blueprint GUID collision controls still passed.
- **R1-F5** — `fixed` — commits: `47068d6caa`
  docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md labels the predecessor as historical and records the current enrollment and prior archive.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --gate focused -- -Filter turn-undead | yes | pass | 5.8 s | Controller-bound production compilation and 23/23 focused tests on the reported committed candidate. |
| Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead | no | pass | 482.6 s | Exact development package, focused tests and strict package validation at producer 47068d6caac5687dbed9d04e6de3f01a64a260d8. |
| Build-LoaderCompatHarness.ps1 | no | pass | 2.3 s | Compiled the producer's harness against installed Kingmaker 2.1.7b and pinned UMM 0.31.1 / Harmony12. |
| Invoke-LoaderCompatSession.ps1 -SessionFile turn-undead-cotw-contracts.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose turn-undead-first | no | fail | 931.5 s | A full launch timed out before in-process identity or any probe. Its original FAIL and verified restoration are retained. |
| Invoke-LoaderCompatSession.ps1 -SessionFile turn-undead-cotw-registration.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose turn-undead-first -LaunchTimeoutSeconds 210 | no | fail | 211.9 s | Startup used 151.2 seconds of the 150 second harness budget, so the fixture load timed out before the first probe. Verified restoration; original FAIL retained. |
| Invoke-LoaderCompatSession.ps1 -SessionFile turn-undead-cotw-registration.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose turn-undead-first -LaunchTimeoutSeconds 360 | no | pass | 198.4 s | Three narrowed guarded steps, ten ordinary registrations, eight original stop controls and four new negative controls. Registry and protected files verified at restoration. Earlier vanilla evidence remains separately bound to its source. |

_Model-generated developer response (Codex gpt-6.2-sol / high), posted by the agent-review controller through the owner's GitHub account; not a human review._
