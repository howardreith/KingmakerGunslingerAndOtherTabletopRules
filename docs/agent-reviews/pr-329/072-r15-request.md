<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r15-request part=1/1 sha256=2f57db55d2d8905a6df0e46f4ee843a70897a3f6ca04d363d895e788fb179e60 -->
### Claude — review request — round 15 — candidate `3ca3a381cb`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-performance-20261229103430-76d3-r15-d4ec58` |
| Checkpoint | `final` (final) |
| Candidate H | `3ca3a381cbbd4e9347cc25d5816e96932398624c` |
| Target B (`master`) | `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` |
| Merge base M | `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` |
| Mission | `tabletop-performance-review-3-mission` sha256 `f4df816228` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | revision 3, sha256 `f9b3e37e71a40807c1521d4ede512dc91ad0e4058e22ab052968b3c619145c83` |
| Developer observed | foreground session `7a52d4bc-7a55-4a59-85c0-4141da822d2e`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Prepared under owner amendments revision 3 sha256 f9b3e37e71a40807c1521d4ede512dc91ad0e4058e22ab052968b3c619145c83. Correction of round 14, records only: no source, test, tool or script changed since 8057ebb92. R14-F1: the existing session record of the discarded launch 122838Z is added (232 s, harness 9e84ba3c, transaction completed, settings read back equal to the backup, 95 saves and the installation unchanged, no recovery); its frames stay excluded. R14-F2: the statement about hits and damage is withdrawn, because the record holds no roll or damage of the second sting; the interval is now given between the recorded command starts. R14-F3: the ownership slowdown has a likely, not a proven cause; the menu comparison names both mods that were missing and separates it from what the code suggests; the handoff says which files changed after the package was built. Self-review: searched handoff, evidence notes, README and PR text for the same claims and corrected each. All figures, passes and failures are unchanged; checked by script for the timing file. Limits as in round 14.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | 3.2 s | focused gate at this commit, filter loader-compat: builds the mod and the domain tests with their linked harness helpers. Not the complete harness or suite. |
| Invoke-LoaderCompatSession.ps1 -SessionFile sessions/long-walk.json, six launches A B B A A B, released v0.0.222 and bt-fix-328 | no | pass | 07:34 to 08:01 | All six launches valid; one scene, one machine. An earlier launch ended without figures because of a harness mistake and is not used. |
| Invoke-LoaderCompatSession.ps1 with sessions/performance-*.json, the existing recipes of the open cases and menu-without-races-unleashed.json on bt-fix-328 | no | fail | 158 min of launches | Most sessions pass. The failing ones are listed with their checks in bt-fix-328-open-cases-20261231.json and explained in the handoff; none is counted as a pass. |
| Invoke-LoaderCompatSession.ps1 with sessions/control-*.json, performance-menu-wasp, performance-looks and performance-coats on the released v0.0.222 | no | fail | 35 min of launches | Controls: the same checks fail in v0.0.222. Coats pass on both. |

**Evidence delta (new since the previous review):**
- `source` docs/TABLETOP-PERFORMANCE-HANDOFF.md:681 (R14-F1) — length, harness and completed transaction in the handoff
- `source` docs/TABLETOP-PERFORMANCE-HANDOFF.md:638 (R14-F2) — picture only; no hit or damage claimed
- `source` docs/TABLETOP-PERFORMANCE-HANDOFF.md:679 (R14-F3) — a likely cause, not a proven one
- `source` docs/TABLETOP-PERFORMANCE-HANDOFF.md:641 (R14-F3) — two mods differ; code and comparison kept apart
- `source` evidence/tabletop-performance/bt-fix-328-open-cases-20261231.json:2810 (R14-F3) — the same limit beside the session
- `source` docs/TABLETOP-PERFORMANCE-HANDOFF.md:47 (R14-F3) — what changed after the frozen package

**Evidence delta (cited before (not new)):**
- `source` evidence/tabletop-performance/timing-bt-fix-328-20261231.json:692 (R14-F1) — receipt of the discarded launch: identity, harness, length, restoration, transaction

**Evidence references:**
- prepared under owner amendments revision 3 sha256 f9b3e37e71a40807c1521d4ede512dc91ad0e4058e22ab052968b3c619145c83
- docs/TABLETOP-PERFORMANCE-HANDOFF.md
- evidence/tabletop-performance/README.md
- evidence/tabletop-performance/bt-fix-328-open-cases-20261231.json
- evidence/tabletop-performance/timing-bt-fix-328-20261231.json
- evidence/tabletop-performance/bt-fix-328-20261231.json

**Prior findings to assess:** `R14-F1`, `R14-F2`, `R14-F3`

**Owner amendments to the mission — revision 3, captured-source sha256 `f9b3e37e71a40807c1521d4ede512dc91ad0e4058e22ab052968b3c619145c83`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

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

----- BEGIN OWNER AMENDMENT 3 (captured 2026-12-31T20:19:44Z; message sha256 75e9b757f11f7c44b39e1864c45d61503f8be7b37e668dbfa566ccebaa7d92b6) -----
# Owner instruction of 2026-12-31, after round 13

The owner's message, verbatim:

> Yes, run the matched timing when DATA is free and finish whatever tests you need to for this project to be complete

It lifts the earlier limit "keep Spellstrike, the held rider, protected spell and elemental tests, UI and visual checks, and matched timing open" for tests in the disposable game copy. It does not approve a merge, a version change, a release, a permanent installation or changes to human saves.

Standing instruction of the owner for this pull request: "As you develop, can you also perform self-reviews and use the Codex workflow to review as well before you send the review to me?"
----- END OWNER AMENDMENT 3 -----
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
