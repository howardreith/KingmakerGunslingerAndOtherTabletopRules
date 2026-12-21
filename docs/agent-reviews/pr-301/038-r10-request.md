<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r10-request part=1/1 sha256=ab5c687d034d3891fda5cb90bfcbe3b11371ea570f0fd7ab9abd385746be5b34 -->
### Codex — review request — round 10 — candidate `1b2ee12d6b`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-black-tentacles-20261217221020-1171-r10-da0771` |
| Checkpoint | `final` (final) |
| Candidate H | `1b2ee12d6b4d1ea34548103a22c2cf26b83d0536` |
| Target B (`master`) | `76f508d95698958a72307d164fdcd967b9be5b43` |
| Merge base M | `54e396dacf00e4b44f5467d3422986e95f9eebab` |
| Mission | `black-tentacles` sha256 `dff397d3f3` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | revision 1, sha256 `8a280181af59a43751b9de700ca05d3728ffabff0ef470ea256f9ff433f8bd91` |
| Developer observed | foreground Codex thread `01a293f2-9f3a-7c01-bda4-532e9d90c482`, CLI 0.179.0, models ['gpt-6.3-astra'], effort ['xhigh'], sandbox ['workspace-write'], approvals ['on-request'] (CLI-recorded) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 5 of 5 |

**Scope:** The complete mission (Phases 0-4) and the Section 12 handoff on one coherent draft-PR candidate.

**Exit conditions:**
- BT01-BT36 are each marked passed, failed, blocked or not run in planning/BLACK-TENTACLES-ACCEPTANCE.md, with evidence appropriate to each claim; required failures are not hidden among optional deferrals.
- Native evidence supports ordinary spell access, both combat modes with pause, the paid Break Free escape, persistence across save/load, overlap, dismissal, cleanup and restoration claims.
- Candidate-bound in-game motion and image samples are available for the owner's visual review (BT33-BT35); a static screenshot alone is insufficient.
- Focused test/native results record scope, commands, durations and limits; evidence is tied to source and binary identity.
- The handoff states separately whether the feature is mechanically complete and ready for visual review; it never claims release.

**Developer summary:**

I reproduced R9-F1 on the round 9 package and corrected the selection inside dual-pistol preparation. I checked the engine timing, both start prefixes, preparation loop, look-ahead, reload eligibility, actual weapon events, action payment and hand identities. After an unavailable shot, the next slot now checks the hold before any reload or start. Each rejected slot advances once. A later legal strike returns to the native tick for its own time. Free and committed attacks keep their previous paths. The only production delta from round 9 is in DualFirearmAttackRuntime. The hand-selection domain tests include a trailing natural attack. That particular mixed plan has no native test.
E22a stopped because the request lacked the class ID. E22 used corrected manifests. The main shot paid at 0.6676 s, the grab succeeded at 0.7337 s, and the last off-hand strike still started at 3.0334 s and fired at 3.6436 s. I retained this failure, including the observer's erroneous assumption that held pistol accuracy fell by only two. The engine also uses Dexterity. The final observer measures both penalties with the same commands, grants, release timing, forced natural 10 and ammunition checks. No actual start, grab or payment is forced.
E23 and E24 repeat the three pistol and eight sword comparisons standalone and with the twelve owner mods. The free plan fired main/off/main/off and reloaded twice. Caught between shots, the shooter paid once and fired once. Both spares and the secondary chamber were intact throughout. A committed secondary finished at +4 with Dexterity 14, the direct -2 and full dual penalty. The sword pair retained its later +5 primary. E25 repeats held, reload, turn, publication and settings cases. I matched the compiler, packaged and loaded identities, each manifest and launch, and verified all five leases and restoration records. Only evidence and planning changed after the tested producer. Prior records and the pinned mission remain intact. No fresh films or full-suite run. Audio, visual judgment, real Flight and Mounted Combat coverage and any release remain outside this mechanical handoff.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment kmg-codex-black-tentacles-20261217221020-1171 --gate focused -- -Filter black-tentacles | yes | pass | 5.8 s | Production compilation and 17/17 focused tests on 1b2ee12d6b4d1ea34548103a22c2cf26b83d0536. gate-focused-1b2ee12d6b4d-d88e49a1250-aab7802940e-20261220T214819456065Z.json |
| powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Invoke-KmgGate.ps1 -Filter black-tentacles;dual-pistols;full-attack-reload | no | fail | 22.6 s | Sandbox denied compiler output access to the existing intermediate DLL (CS2012). No tests ran. Kept the log. |
| powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Invoke-KmgGate.ps1 -Filter black-tentacles;dual-pistols;full-attack-reload | no | pass | 29.5 s | Approved offline retry with unchanged rights and scope. Production compiled, 50/50 Black Tentacles, dual pistol and reload checks passed. Includes the four-shot and trailing natural attack slot calculations. |
| scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 -SourceDir tools/LoaderCompatHarness -OutputDir <harness> -LoaderReferenceDir <pinned loader> | no | pass | 8.73 s | Observer add1c2c0c3d281b52a3d09324abba42aa1d21264 with attack starts, rules, both chambers and skipped slots. Existing unrelated warnings. |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-fix-11 -DevelopmentTestFilter "black-tentacles;loader.production-dll" -ReferenceBundleDir <private references> -LoaderReferenceDir <pinned loader> | no | pass | 304.9 s | Clean producer eeae70b0fe00d5563a0786ab30d2aa639374f7af, v0.0.215. Development validator, 17 selected spell tests, separate pinned loader test on the compiled DLL and package validation. No release qualification. |
| scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 -SourceDir tools/LoaderCompatHarness -OutputDir <harness> -LoaderReferenceDir <pinned loader> | no | pass | 7.4 s | Observer eeae70b0fe00d5563a0786ab30d2aa639374f7af additionally measures the ranged Dexterity modifier. No changes to orders, setup, roll inputs, grab timing, chamber checks or identified failure. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-pistols.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-10 -HarnessDir <harness> | no | fail | 157.5 s | E22. Original bt-fix-10, fresh timed comparison. Traced the last off-hand slot after skipping the empty primary. Two extra observer failures came from omitting the ranged Dexterity penalty. Checked identities, registry readback, unchanged installation and 95 saves, completed lease. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-pistols.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-11 -HarnessDir <harness> | no | pass | 150.8 s | E23. Standalone, full four-shot plan, grab after first shot, committed off-hand wind-up and all eight sword controls. Checked identities, registry readback, unchanged installation and 95 saves, completed lease. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-pistols-stack.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-11 -HarnessDir <harness> | no | pass | 226.2 s | E24. Same weapon comparisons with the twelve owner mods and a separate check of publication on that installation. Checked identities, registry readback, unchanged installation and 95 saves, completed lease. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-recheck.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-11 -HarnessDir <harness> | no | pass | 622.5 s | E25. Adjacent held hands, firearm orders, reload, turn-based cases and owner publication controls. Checked identities, registry readback, unchanged installation and 95 saves, completed lease. |
| scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 -SourceDir tools/LoaderCompatHarness -OutputDir <first harness> -LoaderReferenceDir <pinned loader> | no | pass | 9.96 s | First observer 9c0b2fe48bf86f2404612eafa0e90de15c414ae4 compiled, the subsequent request lacked required inputs. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-strikes.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-10 -HarnessDir <first harness> | no | fail | 132.3 s | E22a. The request lacked class and grit identities. No pistol result. Verified restoration and retained evidence. Added explicit pistol manifests and a scene with both prerequisites. |

**Evidence references:**
- prepared by the developer assigned by foreground transfer e3cc71f48e4047cbb05c01e3fa703150
- prepared under owner amendments revision 1 sha256 8a280181af59a43751b9de700ca05d3728ffabff0ef470ea256f9ff433f8bd91
- focused#ab7802940e
- gate-focused-1b2ee12d6b4d-d88e49a1250-aab7802940e-20261220T214819456065Z.json
- gate log SHA-256 15532135c1132d359e065f9e20a32e20704828de6a21c1295bec1fb6819906f3
- planning/BLACK-TENTACLES-ACCEPTANCE.md
- planning/BLACK-TENTACLES-DECISIONS.md
- docs/BLACK-TENTACLES.md
- bt-fix-10 receipt 27e37da1a5f0c6f88f15d31df6cef13e28945b63724de0125637294983725489
- bt-fix-11 receipt fe6787b8f5024df9e25ab4cf5b158fc52fc1a795f42fc1737f25e7b8cb1e8883
- ZIP 081067982ade414259342c7259046b8fbd993c1ed6e5864820073f6ac5c4bde3
- DLL c8d8c9b317fac7612284c7154cda82f0333296108042d202f635f9be08eeccad MVID 05968530-8a1a-4b0d-a251-a90ca71bfc19
- private reference list SHA-256 9f2bcd6fcb029d23b0b35a22bcf691993088acbc36b6f4b6f9404543832ccbc4
- Harness SHA-256 71f506dbef4306bcc6e36caa759de53a905172df0fb0892e666efa0c123df33a
- docs/evidence/black-tentacles/pistol-baseline.json
- 20261220T211951Z-umm-0.31.1-black-tentacles-pistols summary 05bc7dddbce725ae6eef2db7096fd1b455e6376bc16b4561e52e4e1b7033ea99 lease d854132d0be09e3f34e7635e2fddc3fbba8181cee6588b9a171650b74bc2d2f8
- docs/evidence/black-tentacles/pistols.json
- 20261220T212922Z-umm-0.31.1-black-tentacles-pistols summary a8d2e1d013b05bc44a91fe0700e2883b18e77879eda04d2746a9a53e425506a9 lease 977a54446275cfaddec3c8b741b3ad09a2a792a62726d6d210bd7a2758aa6793
- docs/evidence/black-tentacles/pistols-owner-stack.json
- 20261220T213208Z-umm-0.31.1-black-tentacles-pistols-stack summary 68a27c10797828b9bf37e5e479675dc068f627e9b49c0ac9f55c344c7dbc5678 lease da7524b2a0ac61b1306298c921f2c6b52fb0d11d753c2eb14bd6fbd8e026e2f8
- docs/evidence/black-tentacles/pistol-neighbors.json
- 20261220T213612Z-umm-0.31.1-black-tentacles-recheck summary 568234248010f2d01a145fba432b8793195d9b048eff2c688780053a49bc265f lease fed0b2b2b23f7bd83657205dda6419047d73a7047c4c28a049fc1dc110951e2c
- docs/evidence/black-tentacles/pistol-setup.json
- 20261220T211616Z-umm-0.31.1-black-tentacles-strikes summary a6f5ff7c40263a001d40f6f1d12a3a149d209aad3fde3ceafb2c6798498447c8 lease 93356f77a26eee6525ddc1ff832c0ef5d4bff1b9e457063a3dca38cfcd9ec710

**Prior findings to assess:** `R9-F1`

**Owner amendments to the mission — revision 1, captured-source sha256 `8a280181af59a43751b9de700ca05d3728ffabff0ef470ea256f9ff433f8bd91`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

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
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex developer. Automated request; not a human review._
