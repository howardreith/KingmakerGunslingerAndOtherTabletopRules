<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r13-request part=1/1 sha256=c32c8dd322ef3540b852dec81be0de6ef8e8e8b4a3f66bb8f39bdbf931fd0ef9 -->
### Codex — review request — round 13 — candidate `82a8229b42`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-black-tentacles-20261217221020-1171-r13-b953d4` |
| Checkpoint | `final` (final) |
| Candidate H | `82a8229b42ca606c22305ef3062b2705cdac36b8` |
| Target B (`master`) | `76f508d95698958a72307d164fdcd967b9be5b43` |
| Merge base M | `54e396dacf00e4b44f5467d3422986e95f9eebab` |
| Mission | `black-tentacles` sha256 `dff397d3f3` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | revision 3, sha256 `4a494680a9de06292583776d69bcc97495f88b0458eaef8bb9e7216345973fa4` |
| Developer observed | foreground Codex thread `01a293f2-9f3a-7c01-bda4-532e9d90c482`, CLI 0.179.0, models ['gpt-6.3-astra'], effort ['xhigh'], sandbox ['workspace-write'], approvals ['on-request'] (CLI-recorded) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 8 of 15 |

**Scope:** The complete mission (Phases 0-4) and the Section 12 handoff on one coherent draft-PR candidate.

**Exit conditions:**
- BT01-BT36 are each marked passed, failed, blocked or not run in planning/BLACK-TENTACLES-ACCEPTANCE.md, with evidence appropriate to each claim; required failures are not hidden among optional deferrals.
- Native evidence supports ordinary spell access, both combat modes with pause, the paid Break Free escape, persistence across save/load, overlap, dismissal, cleanup and restoration claims.
- Candidate-bound in-game motion and image samples are available for the owner's visual review (BT33-BT35); a static screenshot alone is insufficient.
- Focused test/native results record scope, commands, durations and limits; evidence is tied to source and binary identity.
- The handoff states separately whether the feature is mechanically complete and ready for visual review; it never claims release.

**Developer summary:**

Black Tentacles · owner playtest follow-up

Mechanically complete within the documented scope. The current acceptance table gives every amended BT identifier its own disposition and explicitly carries forward the other 18. All 36 pass with the stated limits. E34–E56 cover the gameplay corrections on bt-fix-14 and bt-fix-15, including the exact player order surviving two real-time escape payments. Successful movement in a shared turn remains unverified. The same 2 m order met an unprepared KMC movement allocation before any spell. This limits the travel claim without invalidating the paid mount action.

Ready for owner visual review. See the linked viewing guide for the E40 bar on bt-fix-14 and the older identified films, icons and stills. The owner retains presentation and sound decisions. The current work remains a development draft. Alpha 1 predates these changes. No new release, version or deployment.

Self-review covered both round 12 findings, all six changed files, the actual fallback grant and cleanup path, and every disposition against the retained record. I corrected the omissions in the acceptance record and resume pointer. I also corrected the instructions when the provider exists but the caster lacks Dismiss Spell. E57 uses the exact bt-fix-16 package. Under Call of the Wild the natural grants had no duplicate. With the wizard's grant withdrawn the same control and the spell named Dismiss Black Tentacles, the actual fallback. The other caster was unaffected. Cost and cleanup passed.

Production changed only the shared text since bt-fix-15. The earlier evidence retains its own producer. The optional stacks were tested separately. CowWithHat 1.4.8b used an authorized private build of unchanged upstream d26793c14. The original creature remains unidentified. Kingmaker Flight is deferred.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment kmg-codex-black-tentacles-20261217221020-1171 --gate focused -- -Filter black-tentacles | yes | pass | 6.1 s | Production and 17/17 focused checks on 82a8229b42ca606c22305ef3062b2705cdac36b8. gate-focused-82a8229b42ca-d88e49a1250-aab7802940e-20261221T101110565283Z.json |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-fix-16 -DevelopmentTestFilter "black-tentacles;loader.production-dll" | yes | pass | 478.2 s | 17/17 domain checks and the deferred pinned loader check after compilation. Strict package validation. Producer 6647b051e581e6457cbec980c00790e1c6d325af. |
| Invoke-LoaderCompatSession.ps1 -SessionFile black-tentacles-directions-proof.json -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose bt-fix-16 -LaunchTimeoutSeconds 420 | yes | pass | 216.8 s | E57. Unchanged cotw.shared launch, 186 s in game. Both grants, both descriptions, fallback cost, other caster, summon, stale and cleanup controls. Verified installation, registry and 95 saves. Completed lease. |
| Private coverage and receipt reconciliation | yes | pass | 0.82 s | All 36 current dispositions. Matched the 48 session summaries, 90 launch records, active observers and historical files to published evidence. Includes prior failures and a blocked launch. |

**Evidence references:**
- prepared by the developer assigned by foreground transfer e3cc71f48e4047cbb05c01e3fa703150
- prepared under owner amendments revision 3 sha256 4a494680a9de06292583776d69bcc97495f88b0458eaef8bb9e7216345973fa4
- bt-fix-14 producer e5d91adaee866ce54454105b60d852ed192426ab, ZIP SHA-256 324daf943a37ca9df80a4dd4d39640f639527b8a16e43344bf572ef7b7ef9569, DLL a2fc81886314a4f2da22764a80223ae904523a39c701118ff60e726a3fbc02d7, receipt a9e470783b774e55cc97beb5a43bd7f09508a1a09b5d32ee3552a0f12900a876
- bt-fix-15 producer feaccbf12309a2a2ff454db7e9cdd2dc86683ed2, ZIP SHA-256 50f6b853c886a06d6d97dddc4f2f3e19ae6e6b53893e7ce00adc3778b00231bb, DLL 6292edaa425ceb2140c6aef8da553dc25ca82b7cdf0f99ef4cc64e07117585cd, receipt 1abd06cb9977b3cb7ec4f049a3c73ad038c4f636ef4343c90288792727be6c1f
- bt-fix-16 producer 6647b051e581e6457cbec980c00790e1c6d325af, ZIP SHA-256 4aae06cdd6830cad448e96acffec1f2d28c580f2974ee3fc81951ee46451b0a2, DLL 14fa91af74b9fa9fbd5a730f83d0df798bd37f34b298d74eb8c1a5bf1da66c45, receipt deb80a85717ee6ca8935a429640ff65cbc5b96425b0cc0fd4557bbf4280d2206
- planning/BLACK-TENTACLES-ACCEPTANCE.md (E34–E57, current dispositions, Section 12 handoff and viewing guide)
- planning/BLACK-TENTACLES-DECISIONS.md (Resume point)
- docs/BLACK-TENTACLES.md
- docs/evidence/black-tentacles/fallback-directions.json
- 20261221T100555Z-umm-0.31.1-black-tentacles-directions-proof summary af6afef94e15a3cd6c443d113ea97b85f032738816b92d471d3d51462f09090d lease 86383542650ff540515291dc4f5199210729b88dc52c4a3b42b20c50f851596a
- docs/evidence/black-tentacles/expanded-action-bar.webm (E40)

**Prior findings to assess:** `R12-F1`, `R12-F2`

**Owner amendments to the mission — revision 3, captured-source sha256 `4a494680a9de06292583776d69bcc97495f88b0458eaef8bb9e7216345973fa4`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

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
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex developer. Automated request; not a human review._
