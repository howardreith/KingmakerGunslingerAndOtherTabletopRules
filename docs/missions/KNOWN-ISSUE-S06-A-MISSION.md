# Known issue S06-A

Howie assigned this epic on 31 December 2026: "Using our usual review cycle and maybe following a pattern of one PR per issue, could you please work through Tabletop-Known-Issues-Claude.zip and Tabletop-Known-Issues-Remediation-Epic.md?"

This branch covers S06-A only. The other cases of the epic have their own branches. It ends at owner review: no merge, release or version change.

## S06 · Verify summon learning and menu contents

Resolve the controller learning discrepancy and two failed laptop checks without masking an intentional skill or spell choice.

**Entry.** Start with the published learning contract. Treat controller rendering and returned rows as different observations. Use real, separately opened views. Limit new work to content or observer discrepancies independent of #329’s publication, popup and scaling checks.

### S06-A · NEW-11 · original Summon Elemental row

**Investigate.** Use `def06-console.json`, `disposable-expanded-summoning-cleanup2-native-review`, phase `elementals-console`. The old probe rendered revealed mode and switched state in memory for one call. Open two real Wizard `ExtraSelected` phases, initially hidden and initially revealed. Compare controller to mouse/keyboard and module off. Trace `StandaloneElementalDiscoveryPatch` and `StandaloneElementalPresentationPolicy.FilterLearningRows` exit, budget and row IDs through actual selection.

With filtering active, a safely removable, unknown, unselected original should disappear. Preserve known and pending choices, mandatory and extra pick budgets, domain exceptions, learned/prepared slots and a legal completion. Revealed mode shows one ordinary row without a header. Off uses native behavior. If only the seam was wrong, repair that observer and retain the real render check.

**Evidence and code**
[NEW-11](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/TABLETOP-S6-CLOSEOUT.md#L64-L68) · [Presentation contract](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/planning/hide-original-summon-elemental/STATUS.md#L32-L70) · [Console observer](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonCleanup2ConsoleLearning.cs#L391-L412) · [Laptop failures](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/SUMMON-PORTRAITS-HANDOFF.md#L173-L180)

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
