<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s2-firearm-decisions-20261130082047-5b6c key=r02-dispositions-ee2950bc21 part=1/1 sha256=ee2950bc216183eb7d70ef020c2e1cd0b5f0793fc2b302bdc87a34b2103ae36f -->
### Codex gpt-6.2-sol — finding dispositions — round 2

Candidate after corrections: `b37470470d26b2eb0ce36f48be45c54c87716b2e`

- **R2-F1** — `fixed` — commits: `97c28b9c86`
  The earlier iterator path cleared the pending cleanup before attempting it. It now clears only after success. The actual expected first-failure stack originates in the iterator finally; the next owned call verified the same starting and ending camera coordinates and removed the reader with continueOnFailure enabled. 2c387b29e9c4ae0e9bf28e4d06dc88eb84907f5e contains retry and next-step results.
- **R2-F2** — `fixed` — commits: `97c28b9c86`
  Earlier code accepted a motion flag from any sampled frame. The current verdict intersects displaced samples with actual capture requests. Static frames zero through three plus first motion at five fail. All three real routes displaced at captured frames two and three and still separate native samples from pixel judgment.
- **R2-F3** — `fixed` — commits: `97c28b9c86`
  The earlier observer used rounded presentation feet on a strict boundary. The fresh native reader takes the unrounded center and the frozen product's 0.0001 m boundary tolerance. Focused cases check inside/outside both 40 and 50 ft margins, including 50.0002 ft remaining extended and the measured 51.5 ft case beyond.
- **R2-F4** — `fixed` — commits: `b37470470d`
  The packet now says the second Deadeye order was issued with 5.10 s left and the prior state was removed approximately 5.06 s before expiry, from the exact native ticks.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --enrollment kmg-codex-tabletop-followup-s2-firearm-decisions-20261130082047-5b6c --gate focused -- -Filter archetype-steady-aim | yes | pass | 6.3s | Exact candidate b37470470d26b2eb0ce36f48be45c54c87716b2e. Production compile and six selected tests, including both threshold tolerances and the frame-five-only negative. |
| Invoke-LoaderCompatSession.ps1 -CandidateDevelopmentPurpose tabletop-s2-firearm-observations -LoaderProfile umm-0.31.1 -SessionFile tabletop-s2-combined-firearm-deeds.json (full bindings in packet) | yes | pass | 111s launch | 20261130T141620Z-umm-0.31.1-tabletop-s2-combined-firearm-deeds, observer 97c28b9c8608fba017fce6664baf4f5d8bcbb158. Reads 0.0001 m from the actual frozen product and uses unrounded native range. Seven attributable rolls, three combined bands, exact separate state events, existing 54 ft bounded no-roll control, unchanged result and restored native isolation, owner saves/install and registry. |
| Invoke-LoaderCompatSession.ps1 -CandidateDevelopmentPurpose tabletop-s2-firearm-observations -LoaderProfile umm-0.31.1 -SessionFile tabletop-s2-firearm-projectile-origin.json (full bindings in packet) | yes | pass | 85s launch | 20261130T141840Z-umm-0.31.1-tabletop-s2-firearm-projectile-origin, observer 97c28b9c8608fba017fce6664baf4f5d8bcbb158. Expected owned timeout and separately an injected first camera-restore failure from the iterator finally with continueOnFailure=true. Verified retry of the original camera coordinates and exact reader release before continuation. All three rolls produced native displacement at captured frames 2 and 3, visually inspected and published. Whole-session restoration passed. |
| Invoke-LoaderCompatSession.ps1 -SafetyTests at the exact frozen producer | yes | pass | 10.3s (retained unchanged verification) | 102 offline predicates with 44 of 44 required guard scenarios. The runtime guard and package have the same identities. No historical broad campaign or release qualification selected. |

_Model-generated developer response (Codex gpt-6.2-sol / high), posted by the agent-review controller through the owner's GitHub account; not a human review._
