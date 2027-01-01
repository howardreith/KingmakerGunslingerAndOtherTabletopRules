<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229074158-0958 key=r02-dispositions-e387f637a7 part=1/1 sha256=e387f637a739e721fbbb4c022645672d51030a855d53b1d8a85eecd62097c939 -->
### Claude — finding dispositions — round 2

Candidate after corrections: `ff18027fe8d0a3110aa86352c5da608e0b37c04f`

- **R1-F5** — `fixed` — commits: `a3a48a4cfd`
  ProbeLifecycle.cs:85-138: Hold keeps a failed release in its owner, and ReleaseAll reports it. DeedLifecycleProbes.cs runs ReleaseAll after the suspended script is ended. LoaderCompatProbeLifecycleTests.cs:136-166 polls a script through ProbeSlot to a timeout, a throwing predicate, its natural end and a fault in its body, each with nothing, the subscription, the supplies or both stuck: every release is tried once, the fault stays the test failure, the reasons survive, isolation is false, Decide gives StopLaunch and the next Begin is refused; the clean ends advance.
- **R2-F1** — `fixed` — commits: `a3a48a4cfd`
  FirearmIdentityProbe.cs:127 holds both witnesses before the first is spawned; DeedLifecycleProbes.cs:776-790 removes them and requires that they are registered nowhere; line 651 builds the generic releases with the run-time check; line 768 lists a spawned unit before anything can refuse it. LoaderCompatProbeLifecycleTests.cs:168-241 covers a half-made pair, a fault before the first step, abandonment while queued and in the area, a later fault and the natural end, each also with a removal that throws, one that leaves the unit registered and registrations that cannot be read. The four pistol cases and their checks are unchanged.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| scripts/Invoke-KmgGate.ps1 -Level Focused -Filter loader-compat-probe | yes | pass | 3.7 s | This candidate: production compilation and the 10 harness lifecycle tests. The same gate with -Filter . passed on ac0cdd592 in 189.6 s (3,604 tests, 0 failed, 1 not applicable); since then only the handoff changed. Not native qualification. |
| complete domain suite (KingmakerGunslinger.DomainTests.exe) at a3a48a4cf | no | pass | 127.2 s | 3,608 registered, 3,606 passed, 0 failed, 2 not applicable. Later commits change documents only. |
| scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1 | no | pass | under 1 min | 289 passed, 0 failed, 138 of 138 required scenarios; offline fixtures only. Run at a3a48a4cf. |
| scripts/compatibility/loader-compat/Test-MountedContract.ps1 -ProductDll <local compile of ab9016bff> | no | pass | under 1 min | 7 of 7 Mounted Combat releases; members only, not behaviour. |
| scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 | no | pass | under 1 min | The changed probes compile. None has run in the game. |
| python -I -B tools/validate_icon_catalog.py | no | pass | under 1 min | Catalog, identities and protected bytes. Run at ab9016bff. |
| DATA validation block of the mission (ownership-checks, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate and others) | no | not_run | 0 s | Conditional on the owner's approval in the mission; not given. Listed as deferred in the handoff. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
