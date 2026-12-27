<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-mounted-0230-20261226151449-1540 key=r01-request part=1/1 sha256=d56c6dde7753e585010871ebeaa0ce8c5953361dbac242e7c0c04bb57e312f19 -->
### Claude — review request — round 1 — candidate `a01df4d1be`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-black-tentacles-mounted-0230-20261226151449-1540-r01-baa3cc` |
| Checkpoint | `final` (final) |
| Candidate H | `a01df4d1bead6ddc53de85ba029a88296e7a3f61` |
| Target B (`master`) | `8b2d8e8bcb3e38464b0f453113057171f49ef1bc` |
| Merge base M | `8b2d8e8bcb3e38464b0f453113057171f49ef1bc` |
| Mission | `black-tentacles-mounted-mission` sha256 `489ececcdd` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `f5b64ada-516a-4b06-97b7-7fcfdd6a04b1`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

docs/missions/BLACK-TENTACLES-MOUNTED-MISSION.md is implemented on PR #321. Reproduced on the uncorrected source 0ae830a8d407 (session 20261226T193724Z): with only the rider held, the free horse carried the pair 2.000 m on a walk (direct helper and real pointer click alike), 3.385 m out of the field with the hold lost for free, 1.149 m as a free step, 4.564 m on an attack approach and 4.560 m on a mounted charge that struck. Correction in MountedEscape.cs, KMG only: (1) a postfix on UnitState.CanMove answers no for the exact active mount of a rider that a live field holds, which is what Mounted Combat's turn admission, approach, first step, charge and the engine's movement tick all ask of the mount; it writes no condition, hold, cost or order; (2) a prefix on Mounted Combat's GroundOrderFacts.CancelPairCommands skips the cancellation when that order is about to be refused because of a hold. Same session on the corrected build bt-fix-322 (20261226T194530Z): 0.000 m, no debit, no lost grip and no forced escape in every held case, while the free controls still walk, approach and charge. Same-turn arrival after a paid horse escape is proven to native Success at 4.000 m. The five exact release identities are unchanged from the PR's first part; the public Mounted Combat 0.3.1 binary is unchanged. planning/BLACK-TENTACLES-ACCEPTANCE.md is the record, planning/BLACK-TENTACLES-DECISIONS.md the reasoning.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-black-tentacles-mounted-0230-20261226151449-1540 --gate focused -- -Filter black-tentacles | yes | pass | 26.1 s | On a01df4d1bead6ddc53de85ba029a88296e7a3f61: production compilation and the 18 related domain tests. Not native qualification. |
| scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1 | yes | pass | under 1 minute | 268 of 268, required scenarios 126 of 126, on bec133b98; the later commit adds only records and a note. Offline fixtures, including refusal of changed, unknown and mixed provider identities. |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-fix-322 -DevelopmentTestFilter black-tentacles;loader.production-dll | yes | pass | 307 s | Package 49a27ad5... of d50c0629a, DLL b1be1685..., 19 tests, strict package validation. After d50c0629a only the observer, planning notes, the mission file and records changed. A development candidate, never a release. |
| Invoke-LoaderCompatSession.ps1 -SessionFile sessions/black-tentacles-mounted-held.json -LoaderProfile umm-0.31.1 -TentacleMountedVersion 0.3.1 (before, producer 0ae830a8d407) | no | fail | 141+110+85+130 s | Run 20261226T193724Z. This is the reproduction on the old, uncorrected build, not a check of the candidate: it is meant to fail and does. The arrival launch passes on this build too. |
| Invoke-LoaderCompatSession.ps1 -SessionFile sessions/black-tentacles-mounted-held.json -LoaderProfile umm-0.31.1 -TentacleMountedVersion 0.3.1 | yes | pass | 126+105+95+131 s | Run 20261226T194530Z: N1, N2, S1, S2, E1, R1, dismount and matched free controls. |
| Invoke-LoaderCompatSession.ps1 -SessionFile sessions/black-tentacles-mounted-controls.json -LoaderProfile umm-0.31.1 -TentacleMountedVersion 0.3.1 | yes | pass | 110+92+86 s | Run 20261226T195327Z: both held with both release orders, rider only, unmounted companion. |
| Invoke-LoaderCompatSession.ps1 -SessionFile sessions/black-tentacles-mounted-edges.json -LoaderProfile umm-0.31.1 -TentacleMountedVersion 0.3.1 | yes | pass | 113+95+88 s | Run 20261226T195835Z: delayed case to arrival, dispel before acting, spent action, mode switch with a second pair. |
| sessions black-tentacles-mounted, -mounted-ordinary, -mounted-real, -mounted-delay, same loader and provider | yes | pass | 120 / 101 / 107 / 112 s | Runs 20261226T200402Z, 200621Z, 200823Z, 201031Z. |
| Invoke-LoaderCompatSession.ps1 -SessionFile sessions/black-tentacles-mounted-held.json -LoaderProfile umm-0.31.1 -TentacleMountedVersion 0.3.1 (two earlier runs of the corrected build) | no | fail | 142+111+93+93 s and 128+106+96+89 s | Runs 20261226T181323Z and 185145Z. The walks and arrival passed; the failures were mistakes of the observer, listed in the acceptance notes and repaired before the decisive run. |

**Evidence references:**
- planning/BLACK-TENTACLES-ACCEPTANCE.md
- planning/BLACK-TENTACLES-DECISIONS.md
- docs/BLACK-TENTACLES.md
- CHANGELOG.md (Unreleased)
- evidence/black-tentacles-mounted/runs/
- src/KingmakerGunslinger/Spells/BlackTentacles/MountedEscape.cs
- tools/LoaderCompatHarness/BlackTentaclesMountedTravelProbe.cs
- scripts/compatibility/loader-compat/sessions/black-tentacles-mounted-held.json
- focused#ab7802940e

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
