<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r14-request part=1/1 sha256=54159aed5c2338cbc5bb5b3b4480faa186526b535bd6cb8a3997cd1d4d44561e -->
### Codex — review request — round 14 — candidate `3e6fbdbe7a`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-black-tentacles-20261217221020-1171-r14-07d58b` |
| Checkpoint | `final` (final) |
| Candidate H | `3e6fbdbe7af0c6f98bf74296ff154af789d88161` |
| Target B (`master`) | `76f508d95698958a72307d164fdcd967b9be5b43` |
| Merge base M | `54e396dacf00e4b44f5467d3422986e95f9eebab` |
| Mission | `black-tentacles` sha256 `dff397d3f3` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | revision 4, sha256 `4482ee9c28ef4940fe86e318788f65c7c215190abe529035ad429356f41c5baa` |
| Developer observed | foreground Codex thread `01a293f2-9f3a-7c01-bda4-532e9d90c482`, CLI 0.179.0, models ['gpt-6.3-astra'], effort ['xhigh'], sandbox ['workspace-write'], approvals ['on-request'] (CLI-recorded) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 9 of 15 |

**Scope:** The complete mission (Phases 0-4) and the Section 12 handoff on one coherent draft-PR candidate.

**Exit conditions:**
- BT01-BT36 are each marked passed, failed, blocked or not run in planning/BLACK-TENTACLES-ACCEPTANCE.md, with evidence appropriate to each claim; required failures are not hidden among optional deferrals.
- Native evidence supports ordinary spell access, both combat modes with pause, the paid Break Free escape, persistence across save/load, overlap, dismissal, cleanup and restoration claims.
- Candidate-bound in-game motion and image samples are available for the owner's visual review (BT33-BT35); a static screenshot alone is insufficient.
- Focused test/native results record scope, commands, durations and limits; evidence is tied to source and binary identity.
- The handoff states separately whether the feature is mechanically complete and ready for visual review; it never claims release.

**Developer summary:**

Black Tentacles · Mounted Combat qualification

Tested the official 0.2.23 and 0.2.22 release diagnostics on the same bt-fix-17 candidate. The adapter checks the matching module ID and DLL hash and logs the actual release. The disposable profiles verify the selected build through loading. Unknown, mixed and missing identities were tested offline. E60 also verified the standalone tooltip in game, including the requested movement wording and live target numbers. No changes to flight, spell mechanics, AI, art, version or other projects.

On each release a held horse next to an enemy spent its own standard with no rider order. It failed 6 vs 22, the rider attacked independently and the horse paid for success 25 vs 22 on the next activation without intervening melee. The real-time regression runs independently of the turn movement decision. The same rider-issued 2 m order survived both payments and finished within 0.04 m on each build. Additional 0.2.23 controls covered separate holds, a companion on foot, interruption, a committed attack, mode changes, another pair and a cold exploration reload. All 11 sessions and 16 launches completed with verified restoration.

Successful movement during the shared turn remains unverified. Even a fresh pre-spell 2 m click within both budgets was refused on both releases. The horse allocation was unprepared with WrongActionState. After the rider cast on the same terrain, neither the no-hold control nor the paid escape produced movement. The horse CanMove flag differed. This does not establish the cause. No artificial movement grants. See E58a/d and E59a/d for the controls and E58b and E59b for the independent positive real-time results.

Self-review covered the full amendment diff, actual private pair and command methods, second dispatch argument and single MountEligible assignment, both native interrupt sites, optional failure paths, test routing, negative cases, movement branches, commands and payment traces. I corrected the stale required coverage names, separated the queued regression, checked the guide and current dispositions against each producer and fixed the BT19 citation. Reconciled receipts and all 16 launches including the 95 protected saves per session. Earlier evidence and the round 13 archive remain intact. Ready for development review within these limits. Owner presentation and sound review and all release decisions remain open.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment kmg-codex-black-tentacles-20261217221020-1171 --gate focused -- -Filter black-tentacles | yes | pass | 8.7 s | Production compilation and 18/18 focused checks on 3e6fbdbe7af0c6f98bf74296ff154af789d88161. gate-focused-3e6fbdbe7af0-d88e49a1250-aab7802940e-20261221T114046847011Z.json |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-fix-17 -DevelopmentTestFilter "black-tentacles;loader.production-dll" | yes | pass | 435.9 s | 18/18 focused checks. The deferred pinned loader test passed against the compiled output. Strict standalone validation. Producer 11351d71d28a9ac1af7c83eac77295b126d2c3e6. |
| Invoke-LoaderCompatSession.ps1 -SafetyTests | yes | pass | 7.9 s | 239 offline guards, including 106 required scenarios. The first run stopped on stale scenario names. Corrected the coverage list for both releases and reran successfully. |
| Invoke-LoaderCompatSession.ps1 -SessionFile black-tentacles-mounted-ordinary.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose bt-fix-17 -LaunchTimeoutSeconds 360 -TentacleMountedVersion 0.2.23 | yes | pass | 190.3 s | E58a · ordinary 150 s. Verified loaded release, payment records and restoration. Shared-turn travel remains unverified. |
| Invoke-LoaderCompatSession.ps1 -SessionFile black-tentacles-mounted.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose bt-fix-17 -LaunchTimeoutSeconds 360 -TentacleMountedVersion 0.2.23 | yes | pass | 187.0 s | E58b · turn 148 s. Verified loaded release, payment records and restoration. Shared-turn travel remains unverified. |
| Invoke-LoaderCompatSession.ps1 -SessionFile black-tentacles-mounted-controls.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose bt-fix-17 -LaunchTimeoutSeconds 360 -TentacleMountedVersion 0.2.23 | yes | pass | 459.3 s | E58c · both 144 s, rider 142 s, unmounted 132 s. Verified loaded release, payment records and restoration. Shared-turn travel remains unverified. |
| Invoke-LoaderCompatSession.ps1 -SessionFile black-tentacles-mounted-edges.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose bt-fix-17 -LaunchTimeoutSeconds 360 -TentacleMountedVersion 0.2.23 | yes | pass | 348.4 s | E58d · delay 121 s, spent 104 s, switch 90 s. Verified loaded release, payment records and restoration. Shared-turn travel remains unverified. |
| Invoke-LoaderCompatSession.ps1 -SessionFile black-tentacles-mounted-real.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose bt-fix-17 -LaunchTimeoutSeconds 360 -TentacleMountedVersion 0.2.23 | yes | pass | 135.8 s | E58e · real 114 s. Verified loaded release, payment records and restoration. Shared-turn travel remains unverified. |
| Invoke-LoaderCompatSession.ps1 -SessionFile black-tentacles-mounted-persistence.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose bt-fix-17 -LaunchTimeoutSeconds 480 -TentacleMountedVersion 0.2.23 | yes | pass | 199.4 s | E58f · 01-save 90 s, 02-fresh-load 85 s. Verified loaded release, payment records and restoration. Shared-turn travel remains unverified. |
| Invoke-LoaderCompatSession.ps1 -SessionFile black-tentacles-mounted-ordinary.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose bt-fix-17 -LaunchTimeoutSeconds 360 -TentacleMountedVersion 0.2.22 | yes | pass | 119.8 s | E59a · ordinary 98 s. Verified loaded release, payment records and restoration. Shared-turn travel remains unverified. |
| Invoke-LoaderCompatSession.ps1 -SessionFile black-tentacles-mounted.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose bt-fix-17 -LaunchTimeoutSeconds 360 -TentacleMountedVersion 0.2.22 | yes | pass | 150.4 s | E59b · turn 127 s. Verified loaded release, payment records and restoration. Shared-turn travel remains unverified. |
| Invoke-LoaderCompatSession.ps1 -SessionFile black-tentacles-mounted-real.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose bt-fix-17 -LaunchTimeoutSeconds 360 -TentacleMountedVersion 0.2.22 | yes | pass | 140.0 s | E59c · real 115 s. Verified loaded release, payment records and restoration. Shared-turn travel remains unverified. |
| Invoke-LoaderCompatSession.ps1 -SessionFile black-tentacles-mounted-delay.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose bt-fix-17 -LaunchTimeoutSeconds 360 -TentacleMountedVersion 0.2.22 | yes | pass | 154.0 s | E59d · delay 131 s. Verified loaded release, payment records and restoration. Shared-turn travel remains unverified. |
| Invoke-LoaderCompatSession.ps1 -SessionFile black-tentacles-number-proof.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose bt-fix-17 -LaunchTimeoutSeconds 360 | yes | pass | 138.3 s | E60. Unchanged corrections.numbers alone, 115 s in game. No Mounted Combat. Live tooltip, status and check at 22 then 24 with a separate target at 22. Restored. |

**Evidence references:**
- prepared by the developer assigned by foreground transfer e3cc71f48e4047cbb05c01e3fa703150
- prepared under owner amendments revision 4 sha256 4482ee9c28ef4940fe86e318788f65c7c215190abe529035ad429356f41c5baa
- bt-fix-17 producer 11351d71d28a9ac1af7c83eac77295b126d2c3e6, ZIP SHA-256 45525abad5872e0448dc2a77a3efb243c969e99888112612896233c773372010, DLL 2dd1090f6f51e45c0e3380bc85d9e61514f96db80e4fab7c4e77a3e626fc638f, receipt f53b0f8df8852192b4a475ad3ec6e00d37cc3a5eff95ec56b04f84cbdaec88e1
- docs/evidence/black-tentacles/mounted-22-qualification.json
- Mounted Combat 0.2.22 ZIP SHA-256 6dd334e045c803670584bf00a793e51450bb9ba6a8fd1cb7b19793003ca7702b, DLL ed7b6b3f407c1b92736be8586dfd2726f2a33d6b91b25e49380bc0625357b074, MVID 9b0077eb-746e-4079-a63f-c25a2e83e425
- docs/evidence/black-tentacles/mounted-23-qualification.json
- Mounted Combat 0.2.23 ZIP SHA-256 acf28d676ed5d5f06bb0543199c1a0854db51ad5ff864b55dbbfa2266f314150, DLL acbca5698f029d8c1cf4f84e3867a62407f19d3ed642b177d158b7e8f52a7ae4, MVID 7448bb59-0547-44f0-97bd-6337f4724192
- docs/evidence/black-tentacles/mounted-tooltip.json
- planning/BLACK-TENTACLES-ACCEPTANCE.md (E58–E60, movement comparison, BT19 and Section 12)
- planning/BLACK-TENTACLES-DECISIONS.md (binding and resume point)
- docs/BLACK-TENTACLES.md

**Prior findings to assess:** `R13-F1`

**Owner amendments to the mission — revision 4, captured-source sha256 `4482ee9c28ef4940fe86e318788f65c7c215190abe529035ad429356f41c5baa`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

```text
# Owner amendments to the mission

Cumulative record kept by the agent-review controller. Each owner message below was applied by the owner through `resume --amend-mission` and is preserved verbatim, in order, between its labeled marker lines. Later amendments supersede conflicting earlier requirements; requirements they do not change still apply.

----- BEGIN OWNER AMENDMENT 1 (captured 2026-12-20T19:49:12Z; message sha256 855edf33a517b65a0d916da817bf649aab890828b337bd3276b1d5bbf4ec1bed) -----
# Black Tentacles · PR #301 · Owner review

20 December 2026 · [Draft pull request](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/301) · [Round 8 verdict](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/d9aec3aa8cb504b72be391eaa75cf652cb84f4ce/docs/agent-reviews/pr-301/029-r08-review.md) · [Controller handoff](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/301#issuecomment-7889360810)

**Recommendation — Proceed with the visual review. Keep the PR in draft until one real-time combat case is settled.** The evidence supports the seven repairs in round 8. An ordinary full attack already in progress when the attacker is grabbed has a different execution path from the queued gun abilities that were tested.

## 1. The pre-merge check

**BT09 · A grab between strikes may leave illegal attacks in the sequence.** Confidence is high in the missing recheck. The outcome in a running game is unconfirmed.

1. Kingmaker [rebuilds the attack list at command start](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/planning/CLEANUP2-CRAB-ATTACK-NOTES.md#L11-L20). That covers a creature grabbed while its order is still waiting. [The current attack then comes from the stored list](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/planning/CLEANUP2-PRODUCTION-ATTACK-GESTURES.md#L194-L208).
2. [The mod filters that list](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesControl.cs#L158-L183) using the hold at creation time. If the attacker is free, there is no refusal on file. [The next swing checks only that saved refusal](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesControl.cs#L510-L547). Meanwhile the two-weapon penalty check consults the live hold. An off-hand strike could survive while its penalty disappears.
3. [A grab applies the status](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesRuntime.cs#L422-L431). [Its conditions](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesBlueprints.cs#L65-L73) prevent movement and attacks of opportunity. I found no matching recheck of a pending ordinary weapon strike. [The combat test](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/tools/LoaderCompatHarness/BlackTentaclesCombatProbe.cs#L260-L306) sets up the hold before ordering an attack and inspects the result afterward. [Dragon’s Breath](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/docs/evidence/black-tentacles/corrections.json#L232-L250) is a separate ability, and the queued example had yet to start when the hold landed.

### Decisive game test

Use a stationary attacker in reach with at least two attacks. Run ordinary full attacks in real time with a greatsword, two weapons, then a single longsword. Compare each with a free control. Have a second caster catch the attacker after the first weapon event and before the next attack starts. Record the same command ID, the first strike, successful grab, later attack starts and actual `RuleAttackWithWeapon` events by hand, in time order. Verify the hold persists and the target remains alive and in reach. A run that misses the timing window proves nothing.

- Preserve the first strike and its cost. While held, expect no further greatsword strikes and no manufactured off-hand strikes alongside the primary weapon. Legal one-handed strikes should still work. Check the actual attack modifiers.
- If the engine already prevents the forbidden strikes, document the mechanism and close the concern. If reproduced, recheck the next strike against the live hold, preserve legal attacks and avoid charging again. Include a grab during wind-up to distinguish an attack already committed from the next unstarted one.
- Keep the [finalized review snapshot](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/planning/BLACK-TENTACLES-MISSION.md#L245-L252) intact. Any production fix needs fresh evidence tied to its own build and review. The archived verdict covers the source below.

## 2. Lower-priority findings

**BT30 · Another mod can cause a false match.** [The equivalence check](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesAccess.cs#L220-L249) follows any referenced buff. A same-name area spell that only *removes* a movement-blocking buff can look like one that applies it. [The grant walk](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesAccess.cs#L332-L352) also follows `AddFeatureIfHasFact` without establishing whether a player can obtain the required fact. That can [disable new publication and casting](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesAccess.cs#L94-L107). These are code-level counterexamples. I found no collision on the recorded player setup. Add both as negative cases beside the [inert and Grease controls](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/tools/LoaderCompatHarness/BlackTentaclesAccessProbe.cs#L261-L279). Require evidence of applying a restraint and a reachable player grant before withdrawing the spell.

**Settings · A failed startup can say “still loading” indefinitely.** [Registration](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesModule.cs#L29-L58) can exit before publication. It records a failure on the module, while the [UI](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/src/KingmakerGunslinger/FeatureModules/FeatureModuleUi.cs#L98-L106) reads only the [access state](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesAccess.cs#L65-L83), initially pending. Display the terminal startup failure with a pointer to the log.

**Documentation · Both round-eight notes are accurate.** [The firearm comment](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesControl.cs#L191-L198) cites a removed test. [BT35](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/planning/BLACK-TENTACLES-ACCEPTANCE.md#L225) overstates cleanup. [Three and eight casts](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/docs/evidence/black-tentacles/play.json#L423-L437) both leave two [reusable textures](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesView.cs#L114-L126), with zero meshes, materials, objects and views. Those counts show no growth. The [round-seven sentence](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/planning/BLACK-TENTACLES-ACCEPTANCE.md#L228-L235) predates the archive. The controller’s final comment gives the current verdict.

## 3. Evidence checked

| Check | Result |
|---|---|
| Version chain | [Tested producer to reviewed source](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/compare/daeca8a7bf821f913e8f661bc92aaebc64bdffd3...3576d480bba40f77c93b107b7615c408b4268b91) changes tests, harness, evidence and planning only. [Reviewed source to PR head](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/compare/3576d480bba40f77c93b107b7615c408b4268b91...d9aec3aa8cb504b72be391eaa75cf652cb84f4ce) adds 30 review records in one commit. The archived verdict matches the posted review. |
| Acceptance and restoration | [36 distinct rows](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/planning/BLACK-TENTACLES-ACCEPTANCE.md#L190-L226) marked passed. All 64 passing launch labels matched their 13 manifests. The [ledger](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/docs/evidence/black-tentacles/restoration.json) contains 17 attempts on the same package, including four failed attempts. All 17 record restored registry, unchanged installation and saves, and completed leases. The full history contains 141 attempts. |
| Combat | [E01](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/docs/evidence/black-tentacles/first-proof.json) has seven field rolls, 33 checks, 26 successes and 26 damage events. [E12](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/docs/evidence/black-tentacles/corrections.json#L74-L250) records a free cone dealing 9 damage and consuming a round. Both held cases keep the cartridge with zero discharge, damage or cooldown. The cartridge was uninfused. |
| Persistence and availability | [E06](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/docs/evidence/black-tentacles/persistence.json) retains the original caster on all 29 post-load pairs of defense and damage events. Disabled scrolls keep their marks, counts and belt slot. Re-enabling allows the belt cast and copying leaves one scroll. [E09](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/docs/evidence/black-tentacles/choices.json) includes a working foreign spell and four inert publication routes. [E14](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/docs/evidence/black-tentacles/market.json) records real purchases. |
| Escaping and dismissal | [E13](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/docs/evidence/black-tentacles/boundaries.json) shows zero checks and the action retained on dispel during startup in both modes. Valid controls roll and pay once. At expiry the surviving field waits for its own ordinary check. [E10](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/docs/evidence/black-tentacles/cotw.json) shows stale Dismiss Spell preserving the tentacles and costing nothing. |
| Test scope | [Round 8](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/d9aec3aa8cb504b72be391eaa75cf652cb84f4ce/docs/agent-reviews/pr-301/029-r08-review.md#L42-L48) records 17/17 focused checks. The [broader run](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/planning/BLACK-TENTACLES-ACCEPTANCE.md#L27-L29) recorded 3,478/3,480, with a platform exception and a DLL check that passed separately during the build. |

I inspected the committed code, records and media. I did not run Kingmaker or the build, rehash the private ZIP or DLL, or inspect the local worktree, private handoff or live controller. The package identities come from the [candidate index](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/planning/BLACK-TENTACLES-ACCEPTANCE.md#L7-L23) and session records.

## 4. Visual judgment

I decoded all nine silent films, matched their Git blob identities, and inspected selected frames and the ten stills. The [daylight slope](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/docs/evidence/black-tentacles/outdoor-slope.webm) is the clearest demonstration of the coils fitting different bodies. The [palace steps](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/docs/evidence/black-tentacles/indoor-steps.webm) retain a dark violet tone. The [dim hall](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/docs/evidence/black-tentacles/first-proof.webm) has the weakest contrast, especially where coils cross the carpet. I would keep the current palette. The missed opponent stays visibly unwrapped.

The [action bar](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/docs/evidence/black-tentacles/action-bar.webm) is the one visual detail worth judging at playing size. The two red escape emblems fit the maneuver family, but the repeat mark is easy to miss. I would keep bound legs for Held and the generic emblem for Break Free. The [shared dismissal](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/docs/evidence/black-tentacles/dismiss-spell.webm) shows the count and time clearly. A general Grappled condition belongs in the later maneuver project.

The [viewing guide](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/planning/BLACK-TENTACLES-ACCEPTANCE.md#L162-L180) gives timestamps. Sound still needs an in-game listen. [Flight used a stand-in and Mounted Combat was absent](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3576d480bba40f77c93b107b7615c408b4268b91/planning/BLACK-TENTACLES-DECISIONS.md#L265-L286). A free mount carrying a held rider is a documented compatibility risk. Neither integration has been validated with its actual installed mod here.
----- END OWNER AMENDMENT 1 -----

----- BEGIN OWNER AMENDMENT 2 (captured 2026-12-21T01:45:08Z; message sha256 bfe10b74707005875ec0bcf3ff98a18726bf2f914f90680c489949d7eedd4d38) -----
Alright gameplay review of Black Tentacles



- Successfully bought scroll from Zarcie. Learned it with Leinna. Properly identified as conjuration spell.
- When "Dismiss Spell" from Call of the Wild is present, we don't need "Dismiss Black Tentacles" as well. Can you hide that icon?
- When we're in real time mode I think trying to escape black tentacles ought to be enabled by default.
- Instead of the icon label being "escape black tentacles" Could it be "escape grapple" so it's more generic?
- We need to think more about mounted combat interaction. Maybe look at the tabletop rules and forums and see how it works there. Because presently so long as either the rider or the mount is grappled the pair is fucked. I'm not sure I necessarily object to that, but I am interested in recommendations.
- There's an apparent spamming of the difficult terrain check for black tentacles when a flying character traverses.
- I can't tell if they're immune to it altogether, the log moves too quickly. Seems like they should not be? The tentacles should still be able to grapple them unless they're flying above (which we can't reasonably implement yet I guess) or they have freedom of movement. Maybe they're making their saves? I can't tell.
- This group of kobolds seems to have a good mix of choosing to break free vs. choosing to use ranged attacks. Whatever logic you've implemented there seems to be pretty solid.
- I've attached the output log for you to peruse.



Overall I think this is extremely successful. Just a few minor issues. Well done!
----- END OWNER AMENDMENT 2 -----

----- BEGIN OWNER AMENDMENT 3 (captured 2026-12-21T01:46:25Z; message sha256 df97a4e79f0b12cc158dae7908ecf055e0b15a7a9243904b6bc89de332f3f169) -----
I don't think we should be worrying about altitude-sensitive black tentacles until the flight mod is actually implemented. When we release it, we can start working on compatibility. For now, I think what matters is we decide whether flight makes you immune to the spell or not. There are good arguments in both camps, but I tend to think not. Immune to the difficult terrain yes, but not to the grappling tentacles. Every abstraction of flight seems to presuppose you're flying close to the ground and you are able to spend an amount of movement equivalent to if you were talking at ground level when you are moving, no Pythagorean formulae or anything. So that implies close to the ground and within reach. If you feel otherwise let me know.

For mounting - in our present implementation you have very limited access to the mount's behavior. The mount automatically melee attacks within range and is otherwise responsible for moving. We don't presently give the player control over the mount to make it perform unusual actions. I think we should just have the mount spent its action every turn escaping the grapple if it is grappled. I think that's probably the best path forward right now.

Please revise the followup accounting for everything shared here. Overwall fantastic work Pro. We're damn close and this is a fantastic new additional spell.
----- END OWNER AMENDMENT 3 -----

----- BEGIN OWNER AMENDMENT 4 (captured 2026-12-21T10:38:03Z; message sha256 e93921bcea5ea4309745973d8d95c88029e5ed3f32a550ea2e1e3aafb7b912c8) -----
## Follow-up for Codex

> Reopen draft PR #301 through its existing review workflow for a focused Mounted Combat compatibility update. Verify the live head and target first. Preserve the round 13 archive and other sessions’ work. Keep the PR draft. No merge, tag, release, version bump or permanent deployment.
>
> Qualify the official 0.2.23 package alongside 0.2.22. Verify each package against its published identities. Check the private pair and command methods, dispatch argument and single write, and the paired interrupt path. Admit only validated builds in runtime and test profiles, report the actual build at startup and preserve safe behavior when Mounted Combat is absent or unknown. Keep unrelated spell, flight and AI behavior unchanged.
>
> Separate the real-time queued-move test from the turn-based refusal branch. On 0.2.23 prove an idle rider, an adjacent enemy, one mount-paid failure followed by a paid success on the next eligible action, no intervening mount melee and an independent rider action. Check rider-only and both-held cases, an unmounted companion, interruption, mode change and save/reload. Show the original queued real-time move finishing after the retry. Run the same core payment and movement checks on 0.2.22. Obtain a successful turn-based movement control before claiming travel after escape. Report any unresolved control separately.
>
> Use the project’s protected game reservation and disposable profiles. Verify restoration for every attempt. Update the player guide, PR scope, movement wording and BT19 citation. Run the focused gate, record evidence by build and submit the change for independent review. Return the exact tested versions, package identities, results and remaining limits. Leave owner approval and release decisions open.
</review> The mounted combat repo has a hotfix merged so use the latest version, but don't get bent out of shape about the version increase. The changes relative to our work should be minimal and hardly relevant. Please address the items in pro's review but move toward a release. This is very nearly done. Excellent work codex.
----- END OWNER AMENDMENT 4 -----
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex developer. Automated request; not a human review._
