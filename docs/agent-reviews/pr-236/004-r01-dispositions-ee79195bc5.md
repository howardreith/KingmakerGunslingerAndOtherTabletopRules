<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s2-deadeye-20261130074838-a5e9 key=r01-dispositions-ee79195bc5 part=1/1 sha256=ee79195bc5b289bb254960063a8a0b8bf8d97710eab6993225322280a0f81224 -->
### Codex gpt-6.2-sol — finding dispositions — round 1

Candidate after corrections: `318d045c0e28cc60d106154668cb75b9d0c6dfe5`

- **R1-F1** — `fixed` — commits: `1a86be7ab2`
  Explicit Deliver/Refuse/Inconclusive regression cases include unfinished interruption, Success lacking delivery and Fail with ended delivery. The native successful and zero-grit refusal rows corroborate the classification.
- **R1-F2** — `fixed` — commits: `1a86be7ab2`
  Buff.EndTime.Ticks is sampled before and after both second orders. Regression covers exact equality, forward or backward one tick, new identity, duplication and unknown deadline.
- **R1-F3** — `fixed` — commits: `1a86be7ab2`
  The identifiable native roll must be beyond the observed effective increment and carry the Deadeye message. Tests reject a 43 ft / 40+10 shot with ordinary range attribution and a distant shot with no reason.
- **R1-F4** — `fixed` — commits: `318d045c0e`
  The handoff links the accepted native cost-policy evidence and the historical buff-link armed availability, assigning the second execution specifically to the sprint.
- **R1-F5** — `fixed` — commits: `318d045c0e`
  The handoff and native fixture setup disclose BAB 100, controlled d20, the target AC split and one round. The recorded final attack bonus is 104.
- **R1-F6** — `fixed` — commits: `318d045c0e`
  The handoff includes the fully bound build, harness and guarded launch commands and names the game-copy Managed path, reference and loader inputs, admitted ZIP, fixture and DLL reference identities.
- **R1-F7** — `fixed` — commits: `1a86be7ab2`
  An empty second-state result preserves the observations and reports the missing live state before attempting the dependent shot.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --enrollment kmg-codex-tabletop-followup-s2-deadeye-20261130074838-a5e9 --gate focused -- -Filter deadeye | yes | pass | 4.9s | Exact candidate 318d045c0e28cc60d106154668cb75b9d0c6dfe5, production compilation and 17 selected domain assertions including the four observer cases. |
| Invoke-LoaderCompatSession.ps1 -CandidateDevelopmentPurpose tabletop-s2-firearm-observations -LoaderProfile umm-0.31.1 -SessionFile tabletop-s2-deadeye-rearming.json (all argument bindings in the handoff) | yes | pass | 83s launch | Session 20261130T130620Z-umm-0.31.1-tabletop-s2-deadeye-rearming with reader 1a86be7ab244cccb3a78368af251348d93b489ca, unchanged admitted product b4c00028a4358ade09fdc0b3dc73d0216113c6eb and matching fixture/loader. Registry readback, 95 protected owner save files, the owner installation and probe isolation verified. RTWP detached fixture with BAB 100, cooldown adjustment and controlled natural roll. Only the handoff document changed from the measured reader source to the candidate. |

_Model-generated developer response (Codex gpt-6.2-sol / high), posted by the agent-review controller through the owner's GitHub account; not a human review._
