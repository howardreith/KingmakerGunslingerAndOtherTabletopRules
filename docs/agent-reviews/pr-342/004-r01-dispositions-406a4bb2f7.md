<!-- agent-review:v1 enrollment=kmg-codex-ki-s01b-paper-cartridge-attack-20261231213712-84ee key=r01-dispositions-406a4bb2f7 part=1/1 sha256=406a4bb2f70cd181ddef896332bd5238ae2895b3dfadcc0948ad5998f8da3a83 -->
### Claude — finding dispositions — round 1

Candidate after corrections: `c9d85490b61564062f48ef391187ba262e889b7f`

- **R1-F1** — `fixed` — commits: `c9d85490b6`
  src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.PaperReloadRefusal.cs:74-101, src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.PaperReloadRefusal.cs:41-50 and src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs:10413-10429. Observed in both runs of the corrected scenario: both demands of this order invalid, failed conditions order-started, target-hostile and shooter-may-fire, no hand change, cancellation or reaction, answer HandlingNotPerformed. With the injected exception the order ends in the same way, the answer is missing and the verdict is no.
- **R1-F2** — `fixed` — commits: `c9d85490b6`
  tools/LoaderCompatHarness/PaperCartridgeFullAttackProbe.cs:307-357: three shots are attacks 0, 1 and 2 of one order that ended in Success; both reloads carry that order and the next attack; the engine charged one Standard action (0 to 5.43 s), nothing else. tools/LoaderCompatHarness/PaperCartridgeFullAttackProbe.cs:283-304: all eight altered copies are refused. Same verdict in the general session (scripts/compatibility/loader-compat/sessions/alone.json:223).
- **R1-F3** — `fixed` — commits: `c9d85490b6`
  tools/LoaderCompatHarness/DualPistolRound2Probe.cs:58-76. Every resource is held before it is taken and released on its own. tools/LoaderCompatHarness/PaperCartridgeFullAttackProbe.cs:365-425: ten things held at the first shot, all given back; with one release made to fail the others still run and the report says not restored, with that one failure.
- **R1-F4** — `fixed` — commits: `c9d85490b6`
  docs/KNOWN-ISSUE-S01-B-HANDOFF.md:53-54 and docs/KNOWN-ISSUE-S01-B-HANDOFF.md:69-76. The target death is set by the test, which the row now says itself (forcedByTheTest), and so is the cancellation. tools/LoaderCompatHarness/DeedLifecycleProbes.cs:349. This report lists each run with its own machine and times.
- **R1-F5** — `fixed` — commits: `c9d85490b6`
  src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs:15176.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s01b-paper-cartridge-attack-20261231213712-84ee --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session paper-cartridge-full-attack, old laptop, run 53119529062, commit d5f113e7f | no | pass | 149 s and 78 s | 2 of 2 launches on v0.0.223. Later commits change documents and the record only. |
| loader-compat session paper-cartridge-full-attack, DATA, 20270101T032948Z, commit 19bc426a1 | no | fail | 157 s and 77 s | Only the new check of an abandoned order failed; the six cases and the guarded scenario pass. |
| loader-compat session paper-cartridge-full-attack, DATA, 20270101T023103Z, commit 2e4d807d5 | no | pass | 142 s and 76 s | Round 1, 2 of 2 launches on v0.0.223. |
| loader-compat session paper-cartridge-full-attack, old laptop, run 53049236013, commit 8ef035be5 | no | pass | 141 s and 80 s | Round 1 on v0.0.222. Recovered verdict; the runner itself says unknown because GitHub refused the upload. |
| loader-compat session paper-cartridge-full-attack, old laptop, run 52984629072, commit 5406b5950 | no | fail | 707 s and 91 s | The order never started because turn-based mode was on; the test fails as it must. Recovered verdict as well. |
| loader-compat session paper-cartridge-full-attack, DATA, 20261231T204600Z, released 0.0.222 | no | fail | 145 s and 73 s | The reported failure of the unchanged guarded scenario. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
