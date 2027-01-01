<!-- agent-review:v1 enrollment=kmg-codex-ki-s06b-template-census-20261231125446-bb8d key=r01-dispositions-5d90399d03 part=1/1 sha256=5d90399d0361a6f24483714d71e64a15ced4e939a6591d7191683ac8be427a56 -->
### Claude — finding dispositions — round 1

Candidate after corrections: `5c9d3dca98e68789ae6f36f76d9a0c2d4a71a3c0`

- **R1-F1** — `fixed` — commits: `d0e4610db7`
  src/KingmakerGunslinger/Summoning/InheritedTemplateCastContracts.cs:528-535 restricts the fallback to a nonempty qualifying addition and compares the published parts by reference; tests/KingmakerGunslinger.DomainTests/InheritedTierOnePublicationTests.cs:349-374 exercises that same method, including an equal copy with no added listing. The corrected census passed 23 of 23 natively in both profiles.
- **R1-F2** — `fixed` — commits: `bd09cac4f`, `5c9d3dca98`
  docs/KNOWN-ISSUE-S06-B-HANDOFF.md:31-47 and evidence/known-issues/s06-b-summon-census.json:740-1049: with Call of the Wild only the four entries are gone, with the two providers they are back, and all 5769 placement records are identical; evidence/known-issues/s06-b-summon-census.json:248-281 names machine, build and active mods. Ownership of each entry is marked as concluded from the mods' own files, not observed in the game. The original failure and the recovered verdict stay in the record.
- **R1-F3** — `fixed` — commits: `5c9d3dca98`
  docs/KNOWN-ISSUE-S06-B-HANDOFF.md:66-76: both current runs record the completed transaction, unchanged owner saves and installation, and equal registry hashes (this holds the game settings and the resolution); Params.xml belongs to the disposable copy. For job 53006689278 saves and registry were not recorded and stay unknown.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s06b-template-census-20261231125446-bb8d --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session inherited-template-census, commit d0e4610db, old laptop (20261231T220216Z) | no | pass | one launch | 23 of 23 with Call of the Wild only. Recovered verdict; the runner itself says unknown because GitHub refused the upload. |
| loader-compat session summon-class-lists, commit 209d64d77, DATA (20270101T022135Z) | no | pass | 111 s | 23 of 23 with the two providers. Later commits change the handoff and the record only. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
