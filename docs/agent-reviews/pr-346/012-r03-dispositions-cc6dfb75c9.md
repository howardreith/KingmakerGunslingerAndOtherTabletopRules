<!-- agent-review:v1 enrollment=kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a key=r03-dispositions-cc6dfb75c9 part=1/1 sha256=cc6dfb75c9db32339fec1ec77ad53822543f2954f4e13cbe241fbe5923b7a445 -->
### Claude — finding dispositions — round 3

Candidate after corrections: `4fd8a58f5c043b2d8d3753454807c672a74b0b0d`

- **R1-F5** — `fixed` — commits: `4fd8a58f5c`
  Accepted, both paths; each is now closed twice, before anything is acquired and again when the save is released. (1) Labels: a second label that equals an earlier one in any case is refused at admission (scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:717). scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:725: the list is exact, the lookup compares exactly whatever table it is given (scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:758-767), and a launch that was to write a label takes away an earlier confirmation of it in any case, even if it is not confirmed itself (scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:750-754, called at scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1:467). A file whose name differs in case confirms nothing (scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:730-743). (2) Expected failure: tools/LoaderCompatHarness/HarnessRequest.cs:60 (scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:707). When a save is released its step must also be the only one of that label, be Done, and have the fields failure and expectedFailure present and empty (scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:730-743). Your two examples are checks: scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1:119-135, a confirmed writer of kmgform1 followed by a writer of KMGFORM1 without identity, neither label is released, and neither is it with identity; scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1:112-118, a fresh matching file with a passed report whose Done step records an expected timeout, and a report without that field. The same file with a completed save is still released, and is released again after a new clean writer. Admission: scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1:77-83. A real run through the changed runner on the old laptop, 20270102T045155Z, passed: the second launch loaded the save of the confirmed first (evidence/known-issues/s02-a-saved-form-weapon.json:18281). Ordinary sessions and restoration are unchanged.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| powershell -File scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1 | no | pass | about 18 s | 367 passed, 0 failed, 167 of 167 required scenarios. |
| loader-compat session saved-form-longsword-game-only, old laptop, 20270102T045155Z | no | pass | 123 s, 114 s, 119 s | With the final runner. |
| loader-compat session saved-form-longsword-game-only, DATA, 20270101T174935Z | no | pass | 163 s, 122 s, 139 s | Round 2 run, unchanged. |
| loader-compat session saved-form-longsword-alone, DATA, 20270101T175709Z | no | pass | 177 s, 170 s, 173 s | Round 2 run, unchanged. With this mod. |
| loader-compat session weapon-bonus-saved-form-alone, DATA, 20270102T005855Z | no | pass | 101 s, 106 s | Round 2 run, unchanged. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
