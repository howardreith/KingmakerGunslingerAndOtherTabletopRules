<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r13-request part=1/1 sha256=3e8aab4f0267cc8a676126c5c2cd04263dde8da0765eb5610a2f742619396241 -->
### Claude — review request — round 13 — candidate `ae3a7963c8`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-performance-20261229103430-76d3-r13-eda4e5` |
| Checkpoint | `final` (final) |
| Candidate H | `ae3a7963c8c4660c31e6e05318c15668453cc47d` |
| Target B (`master`) | `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` |
| Merge base M | `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` |
| Mission | `tabletop-performance-review-3-mission` sha256 `f4df816228` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | revision 2, sha256 `cdff8fbfbfeb0216f87355a282bbcbd5dc86570d3350731fc0068e7b2ccf9a43` |
| Developer observed | foreground session `7a52d4bc-7a55-4a59-85c0-4141da822d2e`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Prepared under owner amendments revision 2 sha256 cdff8fbfbfeb0216f87355a282bbcbd5dc86570d3350731fc0068e7b2ccf9a43. Records only since round 12: no file under src, tests, tools or scripts changed after 6f705f459. The owner approved one DATA block for the merged mod. One package, bt-fix-328, was built from 082af19da (clean worktree, kept) with the approved filter; every term selected tests (16, 5, 5, 2, 8, 4; 40 run, 0 failed). Four sessions ran once each, in the approved order, in the disposable game copy, and all passed: fighter-firearms-cotw (5 steps), ownership-checks (4), firearm-followup-cartridge-switch-candidate (9 cases), localized-compat-publication (54 cases each in English and Chinese). 1,490 s of 18,000 s. Two starts before the first session were refused before anything was acquired (preparation mistakes, recorded). Restoration: four transactions completed, settings read back equal to their backup, 95 saves and 1,070 installation files unchanged. Self-review: every value was compared with the older committed records by script, not by its pass verdict; the case table has a column for this build, and 'Open now' treats a pass of an older build as open. One observation is recorded: fewer frames and slower material passes in one session, by the same code, so it is attributed to the machine as an indication, not a finding, and left for the matched timing. Limits: no installed game, no laptop, no timing; Spellstrike, held rider, protected spell and elemental runs, UI and visual checks remain open.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | 3.1 s | focused gate at this commit, filter loader-compat: builds the mod and the domain tests with their linked harness helpers. Not the complete harness or suite. |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-fix-328 with the owner's filter | no | pass | 349 s | One development package at 082af19da; 40 selected tests, 0 failed. The complete suite was not repeated; it passed on the same source before. |
| Test-LoaderCompatSafety; Build-LoaderCompatHarness | no | pass | 13 s + 15 s | 302 checks; the harness that all four sessions used, SHA-256 9e84ba3c9343... |
| Invoke-LoaderCompatSession.ps1 -SessionFile sessions/fighter-firearms-cotw.json -LoaderProfile umm-0.32.4 -CandidateZip <bt-fix-328> -CandidateDevelopmentPurpose bt-fix-328 -HarnessDir <harness> -LaunchTimeoutSeconds 900 | no | pass | 316 s | Five step verdicts done, no findings; values equal to the committed records of the v0.0.222 work. On DATA, disposable game copy, package built from 082af19da. |
| Invoke-LoaderCompatSession.ps1 -SessionFile sessions/ownership-checks.json -LoaderProfile umm-0.31.1 -CandidateZip <bt-fix-328> -CandidateDevelopmentPurpose bt-fix-328 -HarnessDir <harness> -LaunchTimeoutSeconds 900 | no | pass | 160 s | Four steps; creatures stand still in the nested pass; no look at the screen. On DATA, disposable game copy, package built from 082af19da. |
| Invoke-LoaderCompatSession.ps1 -SessionFile sessions/firearm-followup-cartridge-switch-candidate.json -LoaderProfile umm-0.31.1 -CandidateZip <bt-fix-328> -CandidateDevelopmentPurpose bt-fix-328 -HarnessDir <harness> -LaunchTimeoutSeconds 900 | no | pass | 165 s | Nine cases, every recorded value equal to bt-fix-327. On DATA, disposable game copy, package built from 082af19da. |
| Invoke-LoaderCompatSession.ps1 -SessionFile sessions/localized-compat-publication.json -LoaderProfile umm-0.32.4 -CandidateZip <bt-fix-328> -CandidateDevelopmentPurpose bt-fix-328 -HarnessDir <harness> -LaunchTimeoutSeconds 900 | no | pass | 297 s | Two launches, English and Chinese, original provider files; 54 cases each. On DATA, disposable game copy, package built from 082af19da. |

**Evidence references:**
- prepared under owner amendments revision 2 sha256 cdff8fbfbfeb0216f87355a282bbcbd5dc86570d3350731fc0068e7b2ccf9a43
- docs/TABLETOP-PERFORMANCE-HANDOFF.md
- evidence/tabletop-performance/README.md
- evidence/tabletop-performance/bt-fix-328-20261231.json
- evidence/tabletop-performance/bt-fix-328-receipts-20261231.json
- evidence/tabletop-performance/bt-fix-327-20261229.json
- docs/evidence/fighter-firearms/cases.json
- docs/evidence/localized-compat/cases.json

**Owner amendments to the mission — revision 2, captured-source sha256 `cdff8fbfbfeb0216f87355a282bbcbd5dc86570d3350731fc0068e7b2ccf9a43`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

```text
# Owner amendments to the mission

Cumulative record kept by the agent-review controller. Each owner message below was applied by the owner through `resume --amend-mission` and is preserved verbatim, in order, between its labeled marker lines. Later amendments supersede conflicting earlier requirements; requirements they do not change still apply.

----- BEGIN OWNER AMENDMENT 1 (captured 2026-12-31T04:58:10Z; message sha256 b33e7d92d02e236071fa4bf4163804c1effb4e0915d176e9db5f8628f90e5c85) -----
# Owner instruction of 2026-12-30, after round 10

The question put to the owner: "Shall I merge the current master into the PR #329 branch, resolve the conflicts in `CHANGELOG.md` and `DeedLifecycleProbes.cs`, and run the offline build and checks, leaving the PR as a draft?"

The owner's answer: "Yes, merge master, resolve the conflicts and run the checks. Take whatever time you need."

Standing instruction of the owner for this pull request: "As you develop, can you also perform self-reviews and use the Codex workflow to review as well before you send the review to me?"
----- END OWNER AMENDMENT 1 -----

----- BEGIN OWNER AMENDMENT 2 (captured 2026-12-31T05:50:38Z; message sha256 8ed840d28aa3aadeaa7d25ec1e1bba945c43bac692455404a4b781bb1fef21aa) -----
# Owner instruction of 2026-12-31, after round 12

The owner sent the following proposed reply together with this message: "It says approve 30 minutes. I approve 300 minutes. Take the time you need to finish this off but try to be efficient. Thank you."

The approved text, verbatim (300 minutes take the place of 30):

I approve **one additional DATA block of up to 30 minutes** for [PR #329](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/329). Coordinate with both Mounted Combat sessions. Recheck reservations and wait for the previous session to finish restoration. Count the build, harness, safety checks, launches and required validation together. Report remaining time after each transaction. Never begin a run that is unlikely to fit or cut short cleanup.

Use a clean worktree at `082af19da1796399941871242cda277e038bd21b`. If the code has changed, identify the difference before relying on this approval. Build one local development package with the existing private references and a fresh numeric purpose such as `bt-fix-328` if available. Preserve that worktree and reuse the verified package and matching harness. The numeric purpose keeps the [mounted follow-up](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/082af19da1796399941871242cda277e038bd21b/scripts/compatibility/loader-compat/BlackTentaclesProfile.Intake.ps1#L24) available later.

Use [Build-Local.ps1](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/082af19da1796399941871242cda277e038bd21b/scripts/Build-Local.ps1#L181) with a relevant development filter. The full domain suite has already run on this source. One suitable filter is `loader-compat;fighter-firearms.;blueprints.manifest-generation;firearm-followup.snap-shot;gun-chemist.stacking-;localized-compat.`. Confirm every term selected tests. Run the loader safety checks and use only the [guarded disposable-copy runner](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/082af19da1796399941871242cda277e038bd21b/scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1#L14) with the existing fixtures and current verified baselines.

| Order | Session and loader | Evidence to retain |
|---|---|---|
| 1 | [Fighter with Call of the Wild](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/082af19da1796399941871242cda277e038bd21b/scripts/compatibility/loader-compat/sessions/fighter-firearms-cotw.json#L1) · UMM 0.32.4 | Training selection, ranks, bonuses, Gloves of Dueling, completed shots and ordnance. Check all five step verdicts. |
| 2 | [Ownership checks](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/082af19da1796399941871242cda277e038bd21b/scripts/compatibility/loader-compat/sessions/ownership-checks.json#L1) · UMM 0.31.1 | Each pistol pays correctly, nested tentacles and hand edits behave correctly, visual resources are released. |
| 3 | [Cartridge switch](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/082af19da1796399941871242cda277e038bd21b/scripts/compatibility/loader-compat/sessions/firearm-followup-cartridge-switch-candidate.json#L1) · UMM 0.31.1 | All nine Snap Shot cases, including the unchanged controls. |
| 4 | [Toxicant / Gun Chemist registration](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/082af19da1796399941871242cda277e038bd21b/scripts/compatibility/loader-compat/sessions/localized-compat-publication.json#L1) · UMM 0.32.4 | Only with at least eight minutes left and enough room for both launches and cleanup. Use the ordinary Call of the Wild and Favored Class files in English and Chinese. |

Check the actual pace against the prior [Fighter](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/082af19da1796399941871242cda277e038bd21b/docs/evidence/fighter-firearms/sessions.json#L790) and [two-language](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/082af19da1796399941871242cda277e038bd21b/docs/evidence/localized-compat/sessions.json#L1940) launch times. Those figures exclude some session overhead. Do not substitute another scenario or retry automatically. On failure, uncertain results or loss of ownership, follow the runner’s safety procedure, retain the evidence and stop. Never clear another session’s lock or bypass a pending recovery.

Report source, package and DLL hashes, MVID, harness and provider identities, per-step results, elapsed time and restoration receipts for the registry, installation and saves. Separate skipped checks from failures. Keep historical timings on `bt-fix-325` and gameplay results on their original packages.

No installed-game test, laptop run, code changes, merge into master, version bump or release in this block. Keep Spellstrike, the held rider, protected spell and elemental tests, UI and visual checks, and matched timing open. For a future performance comparison use released v0.0.222 against this frozen candidate with identical measurement conditions.

Standing instruction of the owner for this pull request: "As you develop, can you also perform self-reviews and use the Codex workflow to review as well before you send the review to me?"
----- END OWNER AMENDMENT 2 -----
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
