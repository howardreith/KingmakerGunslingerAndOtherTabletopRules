<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-new10-brown-fur-20261130140918-35e2 key=r01-dispositions-e8ad082bd5 part=1/1 sha256=e8ad082bd58956da86221ff5d3d974d2054a0c5c508fd26784223446a89877b9 -->
### Codex gpt-6.2-sol — finding dispositions — round 1

Candidate after corrections: `ea9200b28592955f0ebbe145759def6fa92109bc`

- **R1-F1** — `fixed` — commits: `19db5684a5`, `ea9200b285`
  Native completion and real controller choices precede ApplyLevelup. The retained failed control showed open spell choices on every level-one visit when only normal slots were tried. Actual extra-spell slot discovery and no-open-requirement checks complete all 27 real visits. Before the casting-fixture seed, the selected spells are recorded on the correct preparation book and both naturally leveled books are distinguished.
- **R1-F2** — `fixed` — commits: `19db5684a5`, `ea9200b285`
  Exact book identities verified and listed spell graph checked. Both Unlettered cast books use an ordinary and armed Reduce Person. Each keeps +2 Size Dexterity, no additional reservoir debit and a level-one slot, and the toggle stays armed. Canonical Bull's Strength control gives +4/+6 enhancement and one reservoir debit only when armed. The separate owner policy question is recorded.
- **R1-F3** — `fixed` — commits: `19db5684a5`, `ea9200b285`
  Pinned base/constituent boundaries are independently required. Raw add/remove contributions, native source, chosen feature IDs, fact count and rank are surfaced. Coalesced duplicate contributions and native rank two both fail the focused check.
- **R1-F4** — `fixed` — commits: `19db5684a5`, `ea9200b285`
  Both loaded UMM entries are required active, enabled and otherwise healthy, with exact mod version and DLL SHA-256. Native CotW fingerprint gives balance mode and settings bytes. Offline wrong versions and digests are rejected.
- **R1-F5** — `fixed` — commits: `19db5684a5`, `ea9200b285`
  Historical GUID table is an independent exact comparison in addition to the computed XOR. Every native selector ID must satisfy both.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --enrollment kmg-codex-tabletop-followup-s3-new10-brown-fur-20261130140918-35e2 --gate focused -- -Filter brown-fur | yes | pass | 5.2s | 101 selected cases and production compile. Includes exact provider digest/version and coalesced duplicate contribution/rank controls. Receipt SHA-256 47ed051ac5115c90e484c1ca34d4a4655ef505916c40dccda1e87da7c60dedae. |
| Invoke-LoaderCompatSession.ps1 -SessionFile tabletop-s3-brown-fur-combinations.json -CandidateDevelopmentPurpose tabletop-s3-selected-native -LoaderProfile umm-0.31.1 with the original strict package, complete observed harness and named disposable fixture | yes | pass | 142s launch | 20261130T193257Z-umm-0.31.1-tabletop-s3-brown-fur-combinations. Exact 27 completed visits and 9 commands, named provider stack and CotW settings fingerprint, guarded restoration. Later levels and alternate spells/stacks remain open. |

_Model-generated developer response (Codex gpt-6.2-sol / high), posted by the agent-review controller through the owner's GitHub account; not a human review._
