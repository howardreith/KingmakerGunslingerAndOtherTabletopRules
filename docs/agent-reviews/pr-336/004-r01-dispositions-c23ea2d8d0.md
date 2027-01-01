<!-- agent-review:v1 enrollment=kmg-codex-ki-s03a-katana-two-hands-20261231170940-fbee key=r01-dispositions-c23ea2d8d0 part=1/1 sha256=c23ea2d8d0011b420d54b8ca6629c54f14f0a77e7c14c9a38be11e160be73ecc -->
### Claude — finding dispositions — round 1

Candidate after corrections: `94993e0d7d128954d0c02ec4755ff6f9cdf29a24`

- **R1-F1** — `fixed` — commits: `e7bf4e0de`, `94993e0d7d`
  tools/LoaderCompatHarness/KatanaGripProbe.cs:303-324 exercises the real setting in a disposable game copy, across a restart; docs/KNOWN-ISSUE-S03-A-HANDOFF.md:63-73 compares default on, off and absent, with legal equip eligibility. Weapons the wizard may not equip are marked as placed by the test.
- **R1-F2** — `fixed` — commits: `e7bf4e0de`, `94993e0d7d`
  docs/KNOWN-ISSUE-S03-A-HANDOFF.md:52-60 gives the sources of the baseline and repaired ordered attack (Arms and Armor's -4 beside +2 flanking; then only the flanking) and of the one-handed roll (-4 provider, -4 two-weapon fighting); nothing is unexplained. tools/LoaderCompatHarness/KatanaGripProbe.cs:268-272 judges the provider's part alone.
- **R1-F3** — `fixed` — commits: `e7bf4e0de`, `94993e0d7d`
  tools/LoaderCompatHarness/KatanaGripProbe.cs:197 asserts index and held item before, during and after; evidence/known-issues/s03-a-katana-grip.json:907 records them. The following grip measurements use the restored katana.
- **R1-F4** — `fixed` — commits: `e7bf4e0de`, `94993e0d7d`
  The source-text test and its registration are gone (tests/KingmakerGunslinger.DomainTests/EasternWeaponFoundationTests.cs:937; git diff origin/master...HEAD -- tests is empty). The behavioral probe (scripts/compatibility/loader-compat/sessions/katana-grip-arms-armor.json:2) fails on released 0.0.223 (evidence/known-issues/s03-a-katana-grip.json:97) and passes with the repair, including trained and untrained controls.
- **R1-F5** — `fixed` — commits: `94993e0d7d`
  docs/KNOWN-ISSUE-S03-A-HANDOFF.md:31-32 states it.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s03a-katana-two-hands-20261231170940-fbee --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session katana-grip-arms-armor, DATA (20270101T020633Z) | no | fail | 60 to 125 s per launch | Released 0.0.223: fails as expected and shows the defect. |
| loader-compat session katana-grip-arms-armor, DATA (20270101T020814Z) | no | pass | 60 to 125 s per launch | Repaired build of 929f4af60: 3 of 3 launches. Later commits change documents and the record only. |
| loader-compat session katana-grip-owner-stack, DATA (20270101T021221Z) | no | pass | 60 to 125 s per launch | The same with Call of the Wild and ZFavoredClass: 3 of 3 launches. |
| loader-compat session katana-grip-alone, DATA (20270101T021824Z) | no | pass | 60 to 125 s per launch | The same build without Arms and Armor: 2 of 2 launches. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
