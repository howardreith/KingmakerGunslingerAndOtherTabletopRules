<!-- agent-review:v1 enrollment=kmg-codex-ki-s03a-katana-two-hands-20261231170940-fbee key=r02-request part=1/1 sha256=a2df1f4461889d29730bec9ce8c289e4c86071a07ed6c817aa5a22a331bffdc4 -->
### Claude — review request — round 2 — candidate `94993e0d7d`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-ki-s03a-katana-two-hands-20261231170940-fbee-r02-57e4f0` |
| Checkpoint | `final` (final) |
| Candidate H | `94993e0d7d128954d0c02ec4755ff6f9cdf29a24` |
| Target B (`master`) | `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` |
| Merge base M | `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` |
| Mission | `known-issue-s03-a-mission` sha256 `e7edd687cd` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `ec693ee5-de92-41fa-972f-ce1b51fd95d3`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 2 for known issue S03-A. All five findings are accepted; the product repair is unchanged. The probe now switches Arms and Armor's own setting and restarts the game, checks who may legally equip the weapons, takes every roll apart by source including the ordered attack, and asserts each weapon-set change. The source-text test is removed. Released 0.0.223 fails the probe with Arms and Armor's -4 on the ordered attack although flanking raises its total; the repaired build passes eight launches: with Arms and Armor (option on, loaded, option off), with three mods (the same three) and without Arms and Armor (on, loaded). The branch contains master v0.0.223. Disclosure: wizard, enemy and weapons are made for the test and the training is given directly. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s03a-katana-two-hands-20261231170940-fbee --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session katana-grip-arms-armor, DATA (20270101T020633Z) | no | fail | 60 to 125 s per launch | Released 0.0.223: fails as expected and shows the defect. |
| loader-compat session katana-grip-arms-armor, DATA (20270101T020814Z) | no | pass | 60 to 125 s per launch | Repaired build of 929f4af60: 3 of 3 launches. Later commits change documents and the record only. |
| loader-compat session katana-grip-owner-stack, DATA (20270101T021221Z) | no | pass | 60 to 125 s per launch | The same with Call of the Wild and ZFavoredClass: 3 of 3 launches. |
| loader-compat session katana-grip-alone, DATA (20270101T021824Z) | no | pass | 60 to 125 s per launch | The same build without Arms and Armor: 2 of 2 launches. |

**Evidence delta (new since the previous review):**
- `source` tools/LoaderCompatHarness/KatanaGripProbe.cs:303-324 (R1-F1) — The test sets the provider's own setting, saves it with the provider's own function, and a new game process starts with it off; the penalty feature is then gone.
- `source` docs/KNOWN-ISSUE-S03-A-HANDOFF.md:63-73 (R1-F1) — Option on, option off and provider absent: penalty feature, legal equipment and katana and greatsword results.
- `source` docs/KNOWN-ISSUE-S03-A-HANDOFF.md:52-60 (R1-F2) — Baseline and repaired ordered attack by source, and the one-handed roll's two separate -4 parts.
- `source` tools/LoaderCompatHarness/KatanaGripProbe.cs:268-272 (R1-F2) — The provider's part is judged on its own, so flanking cannot hide it; the released run failed here with a total of -2.
- `source` tools/LoaderCompatHarness/KatanaGripProbe.cs:197 (R1-F3) — Active set and held item are asserted at every step; a switch that does nothing fails.
- `source` evidence/known-issues/s03-a-katana-grip.json:907 (R1-F3) — Recorded set indices 0, 1, 0 with the held items.
- `source` tests/KingmakerGunslinger.DomainTests/EasternWeaponFoundationTests.cs:937 (R1-F4) — The source-text case that stood directly before this one is gone; no test reads the repair as text any more.
- `source` scripts/compatibility/loader-compat/sessions/katana-grip-arms-armor.json:2 (R1-F4) — The retained behavioral check: the same session fails on released 0.0.223 and passes on the repaired build.
- `source` docs/KNOWN-ISSUE-S03-A-HANDOFF.md:31-32 (R1-F5) — Another build with the same names and signature is patched as well; results cover 1.0.10 only.

**Evidence delta (cited before (not new)):**
- `source` evidence/known-issues/s03-a-katana-grip.json:97 (R1-F4) — The released run that fails the retained behavioral probe on the unrepaired penalty.

**Evidence references:**
- docs/KNOWN-ISSUE-S03-A-HANDOFF.md
- docs/missions/KNOWN-ISSUE-S03-A-MISSION.md
- evidence/known-issues/s03-a-katana-grip.json
- src/KingmakerGunslinger/Compatibility/EasternWeaponArmsArmorPenalty.cs
- tools/LoaderCompatHarness/KatanaGripProbe.cs

**Prior findings to assess:** `R1-F1`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
