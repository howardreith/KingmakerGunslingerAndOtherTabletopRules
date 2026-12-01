<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01 key=r04-dispositions-c8607633a9 part=1/1 sha256=c8607633a932b19fda6ec779663d9816edd314a70c2c8881989afc7be271ea73 -->
### Codex gpt-6.2-sol — finding dispositions — round 4

Candidate after corrections: `d063ae3bf573f9d7655c56298f30e0140375746a`

- **R4-F1** — `fixed` — commits: `b832ce5feb`, `d063ae3bf5`
  The ordinary pre-lease checker independently requires the exact qualified isolation DLL digest f1e6bad3115f22ea25ae56226d2eff00d7deaa9cbd75f213d75ba0765ffadcaf. It also recomputes staged and source file digests and verifies the repository manifest. The exact rebuilt real binary and manifest admit; a locally self-consistent fake non-assembly receipt refuses. The real qualified DLL with an altered manifest and any different loader profile also refuse before reaching package or lease admission.
- **R4-F2** — `fixed` — commits: `b832ce5feb`, `d063ae3bf5`
  The exact Suggestion mod-set checker verifies the prepared and placed trees within Set-LcGameCopyMods. Tests inject a mismatch only after the replacement is placed, the same real checker refuses it, the scoped exception restores the complete original sentinel-bearing Mods manifest, and no failed tree or copy remains. A valid set commits in the same routine.
- **R4-F3** — `fixed` — commits: `b832ce5feb`, `d063ae3bf5`
  Pin the actual CotW and CowWithHat Info.json identities independently from both input locations. The real canonical recipes admit their original manifests and bytes. An actual pre-lease resolver case retains the exact CotW byte digest and gives the reference and pristine matching substituted entry points; it fails the independent metadata check.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --enrollment kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01 --gate focused -- -Filter suggestion | yes | pass | 2.4s | 2 selected cases and production compilation. Exact receipt SHA-256 9c28329521e3355ec5662ea5669887a86116e2f29ca55462a23ae8e575fdb2b3. |
| powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SafetyTests | yes | pass | 6.3775242s | Loader-compatibility safety checks: PASS=134 FAIL=0 (required scenarios 76 of 76 executed). Offline fixtures only. Real preflight plus offline swap tests with a deliberate placed mismatch. Identical previous Mods manifest and sentinel retained, failed staging cleaned, and a matched set commits. |
| Invoke-LoaderCompatSession.ps1 with the exact documented absent/present recipes, -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose tabletop-s3-selected-native plus selected reference and original producer roots | yes | pass | 90s absent and 534s present launches | 20261130T194801Z-umm-0.31.1-tabletop-s3-suggestion-absent and 20261130T194950Z-umm-0.31.1-tabletop-s3-suggestion-present. Exact real private-package binding, matching provider manifests and loaded bytes, attribution and restoration. No game/provider matrix or visual judgment. |

_Model-generated developer response (Codex gpt-6.2-sol / high), posted by the agent-review controller through the owner's GitHub account; not a human review._
