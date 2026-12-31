<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229074158-0958 key=r01-dispositions-def3a13fdb part=1/1 sha256=def3a13fdb7f12259c6f218deb45a00e81d0171a0a8017ef5e68587a464c6b2e -->
### Claude — finding dispositions — round 1

Candidate after corrections: `2c4c2844ed8f421dc6a26327b466de500e2979d4`

- **R1-F1** — `fixed` — commits: `3d250e7fd4`, `2f611d74a4`, `006789945b`
  The rows ask ConsoleRowChoice.MayStay with the complete search in every Update (WorldMapPointConsoleSpellActionRuntime.cs:270); TeleportationConfirmationSurface.cs is byte-identical to v0.0.221. ConsoleRowChoiceTests.cs:62-71 requires withdrawal after one update for the own and a second view, clock stopped or running. Device switch, replaced model, same-frame choice, untouched dialogs and ordinary choices are still tested.
- **R1-F2** — `fixed` — commits: `2f611d74a4`, `ab9016bff2`
  BlackTentaclesHandEditsProbe.cs:75 gives the ability a Standard price; 123-129 read both cooldowns every frame from the order on; 136-146 run the allowed control and require its charge. ActionDebitWatch is engine-free: LoaderCompatProbeLifecycleTests.cs:141 injects a standard and a move charge that are gone at the last look and fail Free, and an unchanged balance passes. Native execution stays deferred.
- **R1-F3** — `fixed` — commits: `3d250e7fd4`, `2c4973c233`
  FlightAttackLog.Admit gates the count, geometry, sting entry and captures, and Reached ends the wait and gives the final verdict (SummonSameTurnActivationScenario.cs:1623, 1881, 2620). StrikeCourseTests.cs:149 runs other attacks before and between two stings through that decision, a missing first pose, a stale pose of a nested sting, and the stirge unchanged.
- **R1-F4** — `fixed` — commits: `2f611d74a4`
  LongWalkRules.Planned keeps every name; WorkCostProbe.cs:305 builds the plan from the eight names, not from what was found. FrameRecordTests.cs:58-69 removes one blueprint for all six walkers and gets an invalid walk. The eight names were each found once in the game's own asset file.
- **R1-F5** — `fixed` — commits: `2f611d74a4`
  DeedLifecycleProbe.Release ends the suspended script first (DeedLifecycleProbes.cs:629), which covers FirearmIdentity, TentacleNested, TentacleHandEdits and every other script of this runner. LoaderCompatProbeLifecycleTests.cs:115 suspends a nested script holding supplies, a brain and a subscription and ends it by timeout, by a throwing predicate, with a release that fails, and after finishing: all is given back once, and a failed release refuses the next probe.
- **R1-F6** — `fixed` — commits: `2f611d74a4`, `2c4c2844ed`
  Handoff row T15 now says that the runner lifted the pause and that work during a pause is not shown; the historical verdict stays. VisualOwnershipProbe.cs:141-163 keeps the pause, counts the looks made while paused and fails if any was not.
- **R1-F7** — `fixed` — commits: `3d250e7fd4`
  Stated as a limit at TentacleEncounter.StillPresent and in the handoff. No engine or mod content that casts a field from this damage is known; v0.0.221 has the same limit.
- **R1-F8** — `fixed` — commits: `2c4c2844ed`
  The two Acadamae bullets are one, naming finite and endless chains separately; the nested-pass bullet names the inherited double check.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229074158-0958 --gate focused -- -Filter . | yes | pass | 153.8 s | On this candidate: production compilation and 3,603 of the 3,607 registered domain tests (the filter leaves out four): 0 failed, 1 not applicable. Not native qualification. |
| complete domain suite (KingmakerGunslinger.DomainTests.exe) at ab9016bff | no | pass | 157.7 s | 3,607 registered, 3,605 passed, 0 failed, 2 not applicable. Later commits change documents only. An earlier run at 2f611d74a failed two source-text tests, corrected in 2c4973c23. |
| scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1 | no | pass | under 1 min | 289 passed, 0 failed, 138 of 138 required scenarios; offline fixtures only. Run at ab9016bff. |
| scripts/compatibility/loader-compat/Test-MountedContract.ps1 -ProductDll <local compile of ab9016bff> | no | pass | under 1 min | 7 of 7 Mounted Combat releases; members only, not behaviour. |
| scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 | no | pass | under 1 min | The changed probes compile. None has run in the game. |
| python -I -B tools/validate_icon_catalog.py | no | pass | under 1 min | Catalog, identities and protected bytes. Run at ab9016bff. |
| DATA validation block of the mission (ownership-checks, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate and others) | no | not_run | 0 s | Conditional on the owner's approval in the mission; not given. Listed as deferred in the handoff. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
