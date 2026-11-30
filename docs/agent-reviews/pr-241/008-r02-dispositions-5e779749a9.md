<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-new10-brown-fur-20261130140918-35e2 key=r02-dispositions-5e779749a9 part=1/1 sha256=5e779749a9c6d6deede2435f85aa305c9359b5bc50083c8474f4373dff03382f -->
### Codex gpt-6.2-sol — finding dispositions — round 2

Candidate after corrections: `01aef81848a87acbaf8efb75254422ead1725ee4`

- **R1-F3** — `fixed` — commits: `8067ac6cb9`, `01aef81848`
  Compare additions and removals separately for each exact pinned constituent, feature and boundary before combining. The observed level-four exploit removal comes solely from Brown-Fur, with Spell Specialist signature addition. A second level-four claimant fails. The observed Consume Spells 1/1 replacement and one rank-one native fact qualify. Independently require exactly one fact of rank one for each chosen option; duplicate and coalesced higher-rank controls fail.
- **R2-F1** — `fixed` — commits: `8067ac6cb9`, `01aef81848`
  The ordinary command returns first, then the fixture reads the actual Share activatable, before cleanup. The three source-bound rows record it OFF alongside each owned buff, exact slot use and one reservoir point.
- **R2-F2** — `fixed` — commits: `8067ac6cb9`, `01aef81848`
  Both Unlettered rows require the established Reduce Person route; refusal occurs if the required direct comparison is missing. The canonical pair explicitly requires Strength with +4/+6 Enhancement, and both replacement pairs require Dexterity with +2/+2 Size. Same-delta wrong magnitude or descriptor and missing replacement evidence fail the focused control.
- **R2-F3** — `fixed` — commits: `8067ac6cb9`, `01aef81848`
  Use the recorded Eruptive Pustules asset GUID in the native spell choice preference. Both completed Unlettered preparations contain that exact chosen asset.
- **R2-F4** — `fixed` — commits: `8067ac6cb9`, `01aef81848`
  The three original source-bound graphs are retained separately. The new projection reads the game JSON as Unicode and stores numeric minSpellLevel=1 and maxSpellLevel=4, checked at export for all three.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --enrollment kmg-codex-tabletop-followup-s3-new10-brown-fur-20261130140918-35e2 --gate focused -- -Filter brown-fur | yes | pass | 3.0s | 101 selected cases and production compilation. Includes the amended competing claimant, chosen fact/rank, exact modifier and omitted-witness controls. Receipt SHA-256 e5287d7b5acde0a74598f13f02e1d3f8a8d2fd2091cc8c3f074d599903d364a2. |
| Invoke-LoaderCompatSession.ps1 -SessionFile tabletop-s3-brown-fur-combinations.json -CandidateDevelopmentPurpose tabletop-s3-selected-native -LoaderProfile umm-0.31.1 with the strict original product, exact candidate harness and pinned disposable fixture | yes | pass | 144s launch | 20261130T195907Z-umm-0.31.1-tabletop-s3-brown-fur-combinations. Exact three Share final states and all owned grants, selected rank/level boundaries and three Powerful Change pairs on the two actual books. All guarded restoration checks passed. |

_Model-generated developer response (Codex gpt-6.2-sol / high), posted by the agent-review controller through the owner's GitHub account; not a human review._
