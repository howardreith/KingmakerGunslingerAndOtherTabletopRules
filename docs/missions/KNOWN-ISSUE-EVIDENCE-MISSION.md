# Known issues: evidence without a change to the mod

Howie assigned this epic on 31 December 2026: "Using our usual review cycle and maybe following a pattern of one PR per issue, could you please work through Tabletop-Known-Issues-Claude.zip and Tabletop-Known-Issues-Remediation-Epic.md?"

These cases ask for an observation or an owner ruling, not for a repair, so they share one branch: test probes, sessions, sanitized results and the list of rulings. The mod itself does not change. Any repair gets its own branch. It ends at owner review: no merge, release or version change.

### S03-C · D6 · Pistol-Whip enhancement

**Decision.** A +1 pistol previously added zero to the attack roll. Compare otherwise identical mundane, +1 and higher-enhancement weapons using a real registered deed, an unforced roll and a noncritical hit. Capture source weapon, scoped attack bonus, damage and Trip separately. Inspect `PistolWhipRuntime.cs`, `PistolWhipAttackScope.cs` and `ObserveFavoredClassPistolWhip`. Confirm favored bonuses G05/G20 independently.

Propose that the selected weapon’s enhancement apply once to attack and damage. Only implement the approved parts. If approved, compare a musket and either legal pistol hand. Verify no spill into unrelated rolls or Trip, no Trip on miss, unchanged ordinary and True Grit costs, and no ammunition debit. Preserve existing damage if already correct.

### S04-B · Real-time full attack after the first kill

**Verify.** Observe normal animation in real time with pause (RTWP). Kill the first target with later attacks available and a second enemy in reach. Compare a surviving target, no alternative, an ally killing during reload, the next automatic cycle and the sequence after Quick Clear. Record command ID, attack index, target, ammunition, timing and order ownership. Treat a firearm already Broken on load requiring a fresh click as a separate documented limit. Fix only a reproduced TRE interruption. No broad retargeting change.

### S05-A · Weapon Focus and Point-Blank Master labels

**Decision.** Check character sheet, selection and tooltip for Pistol, another firearm and an ordinary weapon. Record whether Point-Blank Master actually repeats. Recommend “Weapon Focus (Pistol)” when the parameter is already wrapped. If selected, change only the affected display path. Verify a localized string, a plain parameter and a legitimate parenthesized name. Preserve the feat, stacking, search and save identity. Avoid a global string replacement.

### S05-C · DEF-01 and T109 · grit required versus spent

**Decision.** Capture the counter, requirement, enabled state, delivery, grit before/after and resulting state for Steady Aim, standard Quick Clear, Utility Shot, Startling Shot, Lightning Reload and a spending control such as Deadeye. Exercise 0, 1 and sufficient grit. At level 20 compare Steady Aim with and without the applicable True Grit choice at zero using a real command. Compare a multi-grit cost and any discount. A counter in units of one need not be a number of available casts.

Recommend a counter for spenders and clear requirement text for nonspenders. Retain the current recipient set pending a decision. If selected, change the specific recipient mapping and copy, preserving eligibility, actual debit and the existing recipient scan. The 118 checks in the old review are historical context.

### S07-A · VER-02 · Impatience disappears after a save

**Investigate.** Use `tabletop-s3-swallow-d2-quickened.json` with the worm’s normal AI and Quickened Dominate Person. Record the victim’s self-owned `ImpatienceTickingBuff` identity, caster, remaining duration and removal reason before dispatch, on paused save completion and after continuing. Match elapsed time with no-save and unrelated-unit controls. Track an independent buff, Dominate, payload and reciprocal hold. Separate natural expiry and native ownership changes from TRE cleanup. Protect unrelated buffs and the continuing-session payload. Keep the intentional reset of the hold on a fresh load.

### S07-C · Movanic Deva and Axiomite portraits

**Verify.** Follow natural expiry across a turn change and ordinary dismissal without artificial immortality. Check initiative and portrait ownership frame by frame until removal. If a live row actually falls back to helmet or Mite, scope a fix to that summon’s remaining tracker lifetime. Preserve another mod’s portrait and an unrelated native creature. Require no lingering cache or extension of the summon’s life.

### S07-D · Mephit allies rolling saves

**Verify.** Compare ally, enemy and creatures outside the cone. Record real Reflex events, allied damage, conditions, save-triggered effects and visible log. If log noise is the only effect, keep mechanics unchanged pending a presentation choice. If a friendly rider fires, isolate the specific breath target filter and prove hostile saves and effects still occur. Avoid global log suppression.

### S08-B · NEW-05 · repeated Deadeye activation

**Decision.** A second activation can spend grit to refresh six seconds. Recommend making it unavailable while armed. If approved, check double-click, queued duplicate, last point, zero grit, expiry and a new activation. A refusal must keep the original instance, expiry deadline and budget while time elapses normally. A later valid activation must still work. Preserve the ordinary one-grit price and earned exceptions.

### S08-C · NEW-07 · edge versus center distance

**Decision.** Log actual center distance, both unit radii, edge distance, movement, increment, attack penalty and AC chosen. Use musket center distances 38, 42 and 51.5 ft including the Huge/Colossal comparison, plus a 13 ft direct blunderbuss shot and a pistol boundary. Compare below, on and above each affected threshold. The current reach uses edges while normal penetration uses centers. Recommend edge distance for penetration and both deeds, with the large-target advantage disclosed.

Preserve the v0.0.217 armed direct reaches of 40/80/20 ft edge-to-edge for early pistol/musket/blunderbuss. Beyond normal reach where the extension enables the shot, preserve one shot in place and −2 once. Keep normal full attacks, scatter, charge, special actions, advanced firearms and unrelated shooters unchanged. No shared weapon range edits.

### S08-D · NEW-08 · both deeds consume on the same shot

**Decision.** At the S08-C positions compare Steady Aim and Deadeye, neither, each alone and both arming orders, with ordinary and True Grit use. Add an edge distance of 60 ft for the musket so Deadeye can add penetration beyond Steady Aim. Record any approach movement. Check loss of Steady Aim’s +10 ft if Deadeye spends the last required grit and no extra debit at the roll. Record when each buff vanishes, actual touch AC, debit and a second shot. Recommend retaining single-shot consumption of both and explaining redundant penetration. Do not silently refund grit, extend a timer or change the flat price.

### S08-E · Broken firearm families

**Decision.** Record a normal, Broken, repaired and Wrecked example for each supported family. Compare to-hit, damage, misfire range, legal attack and reload. Early pistols have a −2 attack/damage adjustment while other families may only have the higher misfire chance. Keep the current split until Howie names the desired families. If changed, require the penalty once, normal recovery, preserved misfire behavior and no usable Wrecked weapon. No new firearm family.

### S09-A · Magic Circle withdrawal and old scrolls

**Decision.** Separate the two exact Waking Rune encounter exemptions from a real competing player spell, a similarly named encounter ability and no competitor. Inspect publication, learnability, castability and pre-existing scrolls after reload. Check both identity and blueprint name. Preserve the two narrow exceptions. No heuristic based on spell lists or parent links alone.

Recommend a clear explanation on unusable TRE scrolls that identifies withdrawal where known. Preserve the item, avoid duplicate spells and reject an invalid cast without consuming the scroll. A broader exemption needs a verified conflicting ability and explicit rule. Preserve the genuine competing provider and stay out of general Magic Circle feature work.

### S09-B · NEW-10 · Brown-Fur Powerful Change

**Decision.** Use the existing three-combination evidence until a ruling changes eligibility. Leave #329’s repeat comparisons there. If approved, compare canonical Bull’s Strength with Reduce Person from the replacement book for Unlettered/Brown-Fur and Unlettered/Spell Specialist/Brown-Fur. Record originating book, granted spell, ability-stat delta, duration and resource use. Compare a normal eligible cast and an unrelated book. Preserve all three published combinations and the known levels 1–9 progression. If Howie admits replacement-book spells, restrict the bonus to the chosen source and apply once. Align the combination test and reservoir debit assertions with that ruling, checking one versus zero in the current evidence. Avoid rewriting progression to fix a cast.

### S09-D · Gun Chemist · two generic DC effects

**Decision.** Compare a normal bomb with uncrafted Alchemical Ordnance under `TrueMagusDCEffectBuff` (+2), `RodOfFiredVengenceBuff` (+3), neither and applicable stacking controls. Verify each live effect first. Decide their eligibility separately. If approved, use the creator’s effective DC at infusion once, including the existing Ring of Circumstances +1, and preserve it across removal, lending, save and restart. Capture a real splash save and an applicable secondary save. Keep toxin DC independent. The Utility Belt and Extra Bombs remain bomb-only.

### S10-B · Fighter firearm training on screen

**Verify.** Use a supported profile even if S10-A is blocked. Check the visible group choice and rank increase at real level-up, the level 5/9/13/17 schedule, save/reload and module-off treatment of existing versus new choices. Verify +1 per rank to eligible attack and weapon damage and additive Gun Training with a legal shooter. No free proficiency or firing authority. Check the action bar in both input modes on a supported build. Cross-reference the glove result from S03.

### S10-C · Toxicant / Gun Chemist above level 1

**Verify.** With both required providers present, retrain into and out of the pair past level 6 and at a later level. Inspect the level-6 choices, toxin and ordnance counts and independent consumption, absent Mutagen and the dwarf reward’s actual prerequisite. Check a plain Gun Chemist and an eligible Mutagen control. Save and restart with both installed. For absent-provider behavior use fresh selection fixtures only. Keep removal from an existing dependent save unsupported. Do not manufacture a migration.

### S10-D · Oread Treacherous Earth and race identity

**Verify.** Create an Oread in the native player flow, choose Treacherous Earth, save/restart, retrain out and back. Verify replacement traits, available uses, action cost, actual terrain effect, restored controls and no duplicate grant. Check exact race prerequisites against a real Aasimar. Record a dialogue issue only with a specific failing route. Retain the shared visual race ID. Avoid global identity changes.

### S12-A · NEW-04 and VIS-09 · owner review

**Review.** Prepare an actual-size comparison of Deadeye Armed, Falling Petal and the four Bleeding Wound icons (HP and three ability targets). Show Lillend’s wing contour, the Bearded Devil’s glaive in motion and Kyton’s face separately. Indicate the source build and identify old images. Only Howie can approve the aesthetics. Leave working art intact unless a specific change is requested. For authorized icon edits first read `docs/ICON-ART-GUIDE.md`, `docs/art/ICON-REFERENCE-INDEX.md` and `assets-source/original-icons/icon-catalog.json`. Protect provenance and shared consumers.

## Work already assigned

| Open draft at planning time | Excluded from every sprint |
|---|---|
| [#303](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/303) · [664ef57d](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/commit/664ef57df374f956c5dddf8a745c8c8c9cb296b4) | Eldritch Archer Ranged Spellstrike, missing pistol damage, spell delivery and interrupts, Scion/target reproduction, the diagnostic helper conflict. Ordinary attacks in S04 use no spell. |
| [#329](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/329) · [dd2989d6](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/commit/dd2989d62acac82b1aa9d95c8faa71117eac5980) | All X1–X2 and T1–T23 performance work and qualification, including timing, pauses, launcher protection, generic menu, map, reload and Brown-Fur comparisons, nested Black Tentacles passes, cached weapon permissions, pooled lighting, long or cyclic Acadamae conversions and gamepad teleport modal behavior. |
| [#331](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/331) · [f8c0bbc5](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/commit/f8c0bbc5a8de2f788340b8d73d990d8e983e9628) | Craft Magic Items and Supplement integration and qualification, including provider changes, crafted copies and upgrades, special bonuses, identity, infusion, project persistence, payment and recovery, appearance, legacy migration and catalog exclusions. Use ordinary, uncrafted stock throughout. |

**Recheck ownership twice.** At intake and before handoff, record current `master`, list every open PR including drafts, and inspect relevant changes and scope notes. Match on behavior. If another PR owns part of a case, record the PR, head and overlap as `EXCLUDED` and continue the rest. If it merged, check the landed behavior before editing. Closure without merge alone does not add its work to this epic. Keep the three exclusions above unless Howie explicitly reassigns them.

Shared files can still contain independent fixes. Check the intersecting functions, especially `DeedLifecycleProbes.cs`, firing and reload hooks, equipment checks, menus and Gun Chemist. Start from current `master` without importing a draft. Avoid parallel edits to a shared hook. If a change is inseparable, park only that change with the exact dependency. Recheck affected behavior on the updated base when it lands.

## Claude’s execution contract

[AGENTS.md](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/AGENTS.md) · [VALIDATION-POLICY.md](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/docs/VALIDATION-POLICY.md) · [AGENT-REVIEW-WORKFLOW.md](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/docs/AGENT-REVIEW-WORKFLOW.md) · [WIN10-AUTONOMOUS-RUNTIME-TESTING.md](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/docs/WIN10-AUTONOMOUS-RUNTIME-TESTING.md)

1. **Scope.** Read the current copies of the first three files above before selecting checks. Follow the applicable save, runtime and compatibility procedures. TRE here means Tabletop Expansion, called KingmakerGunslinger or KMG in this repository. Use the existing architecture, blueprint GUIDs, released keys, save compatibility and localization conventions. Check engine assumptions against Kingmaker 2.1.7b and the installed Harmony12/UMM references. Prefer integration tests with real objects and observable outcomes. Reuse project tools and avoid new dependencies.
2. **One assignment at a time.** The plan grants no new permissions. On an authorized development run use a dedicated `codex/*` worktree off current `master`, or continue its assigned worktree. Preserve other work. Put only the selected mission and approved decisions in the mission commit. The operator uses the current `kingmaker-gunslinger` procedure, normally `--plan single` for an executable change. If already enrolled, use that enrollment. One controller and developer per worktree. The controller owns review posts and `docs/agent-reviews/`. Never act as your own independent reviewer.
3. **Establish cause first.** Check for a later fix. Reproduce a suspected baseline failure once with matched inputs and a passing neighbor. Record intended behavior, actual behavior, first divergence and actor/object identities. Distinguish a faulty test, observer, environment, upstream game/mod, owner choice and TRE defect. Repair the responsible layer only. Never relax a guard to pass a fixture. If unresolved, leave the product alone and give the smallest discriminating next check. Avoid repeat runs with identical inputs.
4. **Validation.** A planning sprint does not select a broad gate. Use the enrollment’s `verify` on the committed candidate with `--gate focused -- -Filter <name>` and a real, nonempty matching filter discovered in the current tests. Reject zero tests. Outside enrollment use the documented focused entry point. Compile affected production code and test the failure plus actual neighbors. Pure documentation uses relevant text/link checks under policy. All enrolled checkpoints still require their configured gate. Plan for 15 minutes of ordinary validation, ceiling 30, always finish safe restoration. Split oversized work at a coherent checkpoint. Do not run a release campaign.
5. **Native proof.** Use only authorized guarded lab routes, Steam 640820, required locks, leases and transactional staging. Snapshot the current install, Mods, saves, settings, resolution, registry state and `Params.xml`. Do not select a runner that cannot protect them. Validate and reuse the unchanged candidate, then verify exact restoration even after failure. Only a named disposable copy or explicitly authorized isolated fixture may change. Protect `KMG_AUTOMATION_BASELINE`, all human installs and saves. Never remove a required provider from a live save. Stop unsafe work on ambiguity, missing entitlement, login, cloud conflict, store prompt or unexpected UI. Human-only observation never authorizes automation. Do not interrupt an active transaction.
6. **Evidence.** Capture native events, deltas and saved identities for mechanics, rendered views for appearance. Label synthetic calls and forced outcomes. Match source, DLL/package hash, harness, reader, fixture, profile and machine. Retain failures. Rescore unchanged raw data only when a reader-only correction has all inputs. Keep both verdicts. Rerun the affected route after an observer or fixture change. A compiled diagnostic changes binary identity. Do not commit saves, private logs, packages or third-party assemblies.
7. **Handoff.** Make small separable changes. Use the repository’s guarded `Push-KingmakerGunslinger.ps1` workflow for authorized checkpoints. Hand off for independent review, answer concrete findings and report actual status. Leave the draft for Howie after review. Do not merge, release, tag, bump versions, deploy to players, request human reviewers or edit frozen records. If no implementation is justified, return the evidence and disposition without a filler PR.

**Decision rule.** Recommendations below are proposals. Use a documented ruling if one exists, citing its source. Otherwise preserve behavior, gather the specified evidence and record `DECISION` for the disputed change. A blocked input, owner choice or external cause affects only its own case.

## How to report a sprint

For each case, name the repro, baseline, candidate and result. Record every materially different subcase separately if outcomes differ. The least complete required assertion controls the parent. A case marked **Investigate** can earn a fix only after attribution. **Verify** calls for direct evidence. **Decision** permits characterization while a rule is unsettled. **Conditional** needs its stated input. **Review** is a documentation or visual check.

| Disposition | Evidence required |
|---|---|
| `FIXED` | Reproduced TRE failure, minimal repair and regression test, passing affected native comparison and controls, restoration verified. Identify the candidate. Shipping is separate. |
| `TEST_FIXED` | Demonstrate the test fault and that correct behavior passes while the specific broken input fails. Identify the layer and any unverified gameplay. |
| `VERIFIED` | The named current route and controls passed unchanged. Bound the conclusion to that route. |
| `OPEN` or `NOT_REPRODUCED` | Record the remaining failure, missing proof or precise conditions tried. A green build cannot close an unobserved player report. |
| `BLOCKED`, `DECISION`, `EXTERNAL` or `EXCLUDED` | Give the exact missing input, owner choice, upstream comparison or PR and head. Name the trigger for resuming. |

Start each case at `NOT_RUN`. Report scope, branch, base and reviewed head, changed files, commands, durations, matched pass/fail counts, artifact identities, native evidence and restoration, known limitations, rollback and next action. Distinguish code ready for review from gameplay verified and released. Never mark a missing observation green. If rollback is needed, isolate the responsible change and describe the revert and check. Preserve user data and history.

## Evidence and history outside the sprint backlog

These items do not block independent work. Record any new evidence separately and check whether an active PR already owns it. Never substitute a modern fixture for an original historical incident.

| Register | Subject | When this changes | Source |
|---|---|---|---|
| REP-05 | Tenebrous Depths stalls | Require the original Akasa Quick_6.zks and Quick_5.zks, matched hashes, three recorded runs, stack, loader and DLC per the linked register. Check affected and control through the first after-load callback. Both historically stalled. Do not infer a marker cause. | [Inputs and hashes](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/TABLETOP-S6-CLOSEOUT.md#L59) |
| REP-06 | Area load restoring buffs | Require the 2,680,892-byte output_log.txt with Buff.SpawnParticleEffect and OnAreaLoaded, previous log or crash folder, save, package hash and machine. The visual-effects explanation was withdrawn. Treat any new repro separately. | [Original incident](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/TABLETOP-S6-CLOSEOUT.md#L60) |
| LIM-02 | Accepted old summon state | Only reopen on a qualifying pre-fix Earth Elemental, Griffon or Bebelith save with writing version, hashes and actor ID. Verify AI, Charge entries or inert marker before mutation. Keep expiration behavior and the harmless persistent marker. No automatic migration. | [Admission criteria](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/TABLETOP-S6-CLOSEOUT.md#L61) |
| REP-04 | Ghaele appearance | Require the original October evidence or matched present-day surface loss or lifetime failure. Released bright-outdoor coverage requires a suitable fixture. Current art review is S12-B. | [Evidence limits](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/TABLETOP-S6-CLOSEOUT.md#L76-L79) |
| REP-01 / NEW-12 | Original 43-mod install | Require the original stack, save and logs or a complete current reproduction of rollback or Summon Monster I loss. Prior smaller profiles and tooltip recovery retain their actual scope. | [Prior result](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/TABLETOP-S6-CLOSEOUT.md#L76-L79) |
| Fields | Black Tentacles edge cases | A target moved by damage with no second pass may be judged at the earlier position. A stronger field created during damage is hypothetical. Require a real trigger and distinct impact after the active PR settles. No speculative field rewrite. | [Explicit limits](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/dd2989d62acac82b1aa9d95c8faa71117eac5980/docs/TABLETOP-PERFORMANCE-HANDOFF.md#L150-L162) |
| Archive | v0.0.198 download | The historical package smoke check was missed. Later evidence belongs to later packages. Preserve the gap without assigning a retroactive release campaign. | [Later package](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/TABLETOP-S6-CLOSEOUT.md#L105-L112) |
| NEW-09 | Firearm bolt | Already repaired in v0.0.205. Retain suppression and muzzle flash as controls only if a subsequent change touches that path. | [Released repair](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/RELEASE-NOTES-0.0.205.md#L40-L54) |

### Deliberate boundaries

- **Released repairs.** Keep the closed Wrecked-hand, alternate attack and automatic-play repairs, prior deed/buff fixes, Dire Bat, spider compatibility and the v0.0.220–222 additions closed. Reopen only for a distinct current regression. [Issue history](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/issues?q=is%3Aissue%20is%3Aclosed) · [v0.0.220](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/RELEASE-NOTES-0.0.220.md#L3-L28) · [v0.0.221](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/RELEASE-NOTES-0.0.221.md#L3-L7) · [v0.0.222](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/RELEASE-NOTES-0.0.222.md#L3-L28) · [Register](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/planning/GUNSLINGER-REMEDIATION-STATUS.md)
- **Weapons and stores.** Preserve Advanced Weapon Training and Mastery eligibility limits, main-hand Snap Shot, Katana Focus’s exotic prerequisite, legacy stock and accepted presentation. New Eastern weapon traits, vendor materials, working revolvers, dual revolvers, Bandolier and Shadowshooting belong to new feature work. [Eligibility](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/FIGHTER-FIREARMS-TRAINING.md#L25-L29) · [Eastern weapons](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/KNOWN-ISSUES.md#L358-L368) · [Variants](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/BETTER-VENDORS-COMPATIBILITY.md#L200-L208) · [Other equipment](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/PISTOLERO-PLAYTEST-REPAIRS.md#L549-L557)
- **Spells and creatures.** No altitude or general grapple system, extra Magic Circle rules, nine deferred summoning integrations, new menu designs, Stirge reinstatement, Vrock additions, giant skills, shadow models or accepted clipping/rig changes. No action on the old audio callback absent an audible failure. [Altitude](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/planning/BLACK-TENTACLES-ACCEPTANCE.md#L776-L778) · [Circles](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/MAGIC-CIRCLE-SPELLS.md#L104-L127) · [Integrations](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/ALTERNATE-SUMMONING-SOURCES.md#L231-L239) · [Creature matrix](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/planning/EXPANDED-SUMMONING-FIDELITY-MATRIX.md) · [Presentation](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/KNOWN-ISSUES.md#L27-L39)
- **Classes and races.** Defer the separate Favored Class rewards, new racial options, retroactive animal-companion class changes and extra companion selectors. Keep later shipped racial options available. [Rewards](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/FAVORED-CLASS-COVERAGE.md#L116-L142) · [Races](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/ELEMENTAL-RACES-EXPANSION-HANDOFF.md#L142-L156) · [Later releases](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/CHANGELOG.md#L1180-L1186) · [Old builds](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/CHANGELOG.md#L344-L353)

## Final deliverable

At epic closeout prepare a table for Howie with the symptom, verdict, affected versions, player workaround, proof, reviewed change and outstanding decision for each unresolved player-facing item. Separately count test-only repairs, verified behavior, excluded work, upstream causes, missing inputs and decisions. Identify the current merged base and distinguish any pending drafts. Use “fully remediated” only when all confirmed in-scope product defects have passed their affected native routes on the stated build. Release authorization remains separate.
