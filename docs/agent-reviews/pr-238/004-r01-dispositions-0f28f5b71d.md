<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s2-firearm-decisions-20261130082047-5b6c key=r01-dispositions-0f28f5b71d part=1/1 sha256=0f28f5b71d3b1da20755c8aff3f1d61d30a609d847119ccc8c89bbe7f63c35e8 -->
### Codex gpt-6.2-sol — finding dispositions — round 1

Candidate after corrections: `9440629854f3cda1f821e154b052313b38ba7bf1`

- **R1-F1** — `fixed` — commits: `9440629854`
  NEW-09 and the register cite the released BeforeLaunch suppression patch, enabled Arrow/Trail native data and separate crossbow control. The packet compares suppression, retaining the visible palm launch and a deliberate muzzle-bound visible shot, leaving the live suppression cause open.
- **R1-F2** — `fixed` — commits: `848e090cf0`
  Recollected the three combined bands with two exact Buff references tracked from each own activation through roll start and removal. Same-instance presence, absence and removal counts/sequences are in the immutable lifecycle receipt.
- **R1-F3** — `fixed` — commits: `9440629854`
  DEF-01 explicitly compares funded armed Steady Aim availability at five grit with Deadeye's actual second command at four and the one-grit count interpretation. The five-to-four combined route is distinct from the accepted prior loss-of-grit control.
- **R1-F4** — `fixed` — commits: `848e090cf0`
  Camera restoration is registered before moving it, as a separate owned cleanup action from reader release. Real six-second harness timeout restored the previous measured camera position and removed the actual Harmony owner before the next probe.
- **R1-F5** — `fixed` — commits: `848e090cf0`
  Complete evidence needs motion plus distinct native samples and captures at frames zero through three. Focused tests reject creation-only, missing capture, and static views. Observed hidden motion could qualify technically; visible appearance is reviewed separately.
- **R1-F6** — `fixed` — commits: `848e090cf0`
  Designated comparisons now require the actual center distance from the resolved roll to land in the intended range band. The 42-ft request resolving inside 40 is rejected by the focused predicate case. The bounded no-roll row has its own disposition.
- **R1-F7** — `fixed` — commits: `9440629854`
  The packet explains Steady Aim's roll-time range bonus and the projected consequence of measuring edge distance. Both selected 42 ft and 51.5 ft center-distance cases would be within the 40 ft base increment by measured edge.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --enrollment kmg-codex-tabletop-followup-s2-firearm-decisions-20261130082047-5b6c --gate focused -- -Filter archetype-steady-aim | yes | pass | 4.7s | Exact candidate 9440629854f3cda1f821e154b052313b38ba7bf1. Production compilation and six selected domain checks including missing extended-band and creation-frame-only counterexamples. |
| Invoke-LoaderCompatSession.ps1 -CandidateDevelopmentPurpose tabletop-s2-firearm-observations -LoaderProfile umm-0.31.1 -SessionFile tabletop-s2-combined-firearm-deeds.json (full bindings in packet) | yes | pass | 107s launch | 20261130T134750Z-umm-0.31.1-tabletop-s2-combined-firearm-deeds, exact reader 848e090cf0d386314f3ee7140be1f15eb7a47e09. Seven command-owned rolls and one bounded queued no-roll control. Exact separate instance lifetimes and real AC/geometry/grit. Probe isolation, verified registry readback and the protected save/install files matched intake. |
| Invoke-LoaderCompatSession.ps1 -CandidateDevelopmentPurpose tabletop-s2-firearm-observations -LoaderProfile umm-0.31.1 -SessionFile tabletop-s2-firearm-projectile-origin.json (full bindings in packet) | yes | pass | 85s launch | 20261130T134956Z-umm-0.31.1-tabletop-s2-firearm-projectile-origin, exact reader 848e090cf0d386314f3ee7140be1f15eb7a47e09. Expected 6 s timeout after camera moved and a Harmony reader attached. Owned termination restored measured camera position and removed the exact postfix before the next step. Three attributable moving views with actual frame captures and independent visual inspection. Verified whole-session restoration. Earlier flight recordings and raw hashes remain separate. |
| Invoke-LoaderCompatSession.ps1 -SafetyTests at frozen producer | yes | pass | 10.3s (earlier unchanged guard) | 102 checks, all 44 required scenario fixtures. The current code uses the same guarded admission and transactional restoration; its producer proof and positive/negative admission inputs are retained. |

_Model-generated developer response (Codex gpt-6.2-sol / high), posted by the agent-review controller through the owner's GitHub account; not a human review._
