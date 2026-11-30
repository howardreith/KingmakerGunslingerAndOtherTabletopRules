<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r03-dispositions-05131db7dd part=1/1 sha256=05131db7dd54400ed265caf4456c1417dfb802c3e6a8a685d17a31b9359ea169 -->
### Codex gpt-6.2-sol — finding dispositions — round 3

Candidate after corrections: `35580ce4a75a4af662f155d28972b6774132ed09`

- **R3-F1** — `fixed` — commits: `94400f1b6a`, `35580ce4a7`
  docs/evidence/turn-undead/native-runs.json, 20261130T025441Z-umm-0.31.1-turn-undead-cotw-registration, cotw-registration-boundary-stop, registrationBoundaryStop.negativeControls.lateMissingDuration. One healthy registration completed. Following the yield, the private CurrentPack lost KMG.TurnUndead.Duration. The affected second call did not start, the private key remained absent, the cleanup report named it and the slot refused reuse. Ten ordinary runs still passed.
- **R3-F2** — `fixed` — commits: `94400f1b6a`, `35580ce4a7`
  docs/evidence/turn-undead/native-runs.json, 20261129T185835Z, lateUnreadablePack, and turn-undead.observer-retained-late-baseline. The retained row passes both shared verdict calls. With an extra cleric calculator assertion at either level, the enclosing verdict reports that assertion. The cleanup observations and refusal are unchanged.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --gate focused -- -Filter turn-undead | yes | pass | 4.6 s | Production compilation and 25/25 focused tests on the reported pushed revision. |
| Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead | no | pass | 356.7 s | Exact-reference development package, focused tests and strict ZIP validation. |
| Build-LoaderCompatHarness.ps1 | no | pass | 1.5 s | Compiled the actual committed observer against Kingmaker 2.1.7b and the pinned loader. |
| Invoke-LoaderCompatSession.ps1 -SessionFile turn-undead-cotw-registration.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose turn-undead-first -LaunchTimeoutSeconds 360 | no | pass | 194.6 s | Only the contracts and two affected registration steps. Ten ordinary runs, eight original stop controls and seven negative controls. Verified restoration and owner files. |

_Model-generated developer response (Codex gpt-6.2-sol / high), posted by the agent-review controller through the owner's GitHub account; not a human review._
