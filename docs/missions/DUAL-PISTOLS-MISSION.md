# Mission: Tabletop-faithful dual pistols for Kingmaker

Repository: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules
Target runtime: Pathfinder: Kingmaker 2.1.7b; Unity Mod Manager 0.33.0.
Deliverable: Implement and verify the complete feature in reviewable draft PRs, following the repository's instructions.

## Start here — December 6, 2026

Claude, execute this mission in the repository above. Fetch the current default branch and check for a worktree, branch, PR or controller enrollment already assigned to this mission. Resume it if present. Otherwise prepare a dedicated `codex/*` review branch and worktree from current `origin/master`. Record the actual starting SHA and review overlapping changes.

Follow the worktree’s [AGENTS.md](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/92f3e0180050f8d7b08a844adff6865056444ff1/AGENTS.md), [validation policy](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/92f3e0180050f8d7b08a844adff6865056444ff1/docs/VALIDATION-POLICY.md) and [agent review workflow](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/92f3e0180050f8d7b08a844adff6865056444ff1/docs/AGENT-REVIEW-WORKFLOW.md). For a new enrollment, copy this entire file into the worktree as the mission, commit it, check the installed `kingmaker-gunslinger` project, and use the documented guarded push and enrollment procedure. The six sprints below are implementation milestones within the mission. Use the installed ordinary mission plan and its focused gate. Follow the controller’s worktree ownership and handoff rules. Complete the outstanding implementation, tests, native evidence and independent review, ending at the owner’s draft-PR review checkpoint.

 Use the [maintained controller guide](https://github.com/howardreith/development-process/blob/main/agent_review/README.md) for enrollment mode. In the interactive Claude session, enroll with `--mode foreground`; this session develops and submits the checkpoints. The older headless example in the repo guide applies to an explicitly unattended run.

On December 6, [master at `92f3e01800`](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/commit/92f3e0180050f8d7b08a844adff6865056444ff1) contained [v0.0.204](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.204). [PR #173](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/173) had merged. At this head, the equipped-firearm resolver still rejects two marked guns and the full-attack reload hook still checks consecutive weapon identity. The November SHA below identifies historical observations.

**First native test.** Read [the Sprint 2 firearm decision packet](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/92f3e0180050f8d7b08a844adff6865056444ff1/docs/TABLETOP-S2-FIREARM-DECISIONS.md#new-09--projectile-origin), [the closeout record](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/92f3e0180050f8d7b08a844adff6865056444ff1/docs/TABLETOP-S6-CLOSEOUT.md) and the [projectile probe](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/92f3e0180050f8d7b08a844adff6865056444ff1/tools/LoaderCompatHarness/FirearmProjectileOriginProbe.cs). One earlier single-pistol shot visibly emitted a crossbow-style bolt from `Locator_PalmFX_Left`, 1.81 m from the muzzle in that capture. The closeout carried the presentation decision forward. Reuse the existing probe and establish what actually happens on each hand with two pistols at a normal gameplay camera angle.

**Working visual default.** Follow any newer owner decision about projectile presentation. In its absence, use the previously documented intent to suppress the inherited firearm bolt. Bind visible discharge cues to the firing pistol. If the mechanical projectile is hidden, verify its renderer and trail stay hidden in flight and that hit/miss and impact events still belong to that shot. Record its actual engine origin. If the chosen projectile is visible, demonstrate that it leaves the emitting muzzle. Use a native crossbow as the visible comparison. Report this presentation decision and supply footage for owner review.

**Shared native testing.** Use the repository’s guarded runtime lease, disposable fixture and restore procedure. If the lane is occupied, advance independent implementation or offline checks and resume the native checks when available. Use focused checks during development and the feature’s broader acceptance matrix on the integrated candidate.

## Objective and scope

Make two ordinary early pistols work correctly and look convincing in both turn-based and real-time combat. Support the published feat-based path to sustained fire, correct action costs, independent weapon state, existing firearm features, and compatibility with another mod's Quick Draw.

Include every existing mundane, masterwork, enchanted, and named weapon that actually belongs to the supported early-pistol family. Determine membership from the firearm definition, not names or visual ancestry. Do not introduce new pistol types to expand this task.

Explicit exclusions: dual revolvers, Beneficial Bandolier, Shadowshooting, magical ammunition/reload substitutes, extra arms, tail or juggling builds, and new firearm families. Preserve existing behavior for excluded weapons where shared infrastructure changes. Quick Draw is the deliberate exception to firearm-only scope: it must work for all supported weapon types.

Complete the necessary feat chain, including full published benefits. Reuse native or compatible existing features instead of publishing duplicates. This does not authorize adding every optional firearm, ranged, or two-weapon feat.

Work through the sprints continuously. Maintain one concise acceptance ledger; do not stop after a plan or ask for approval after routine implementation steps. If a native facility is unavailable, complete the independent work and report the specific unverified requirements honestly. An offline pass does not satisfy a native requirement.

Follow existing project style and use existing dependencies. Keep mechanics in focused production services/components and patches narrowly concerned with integration. Leave draft PRs with no reviewer requests. Do not merge, release, bump a release version, or modify the user's live installation or saves as part of this mission. Use the project's authorized disposable native fixtures for game validation.

## Starting evidence: revalidate against the working base

These observations were established at KMG commit a7c34718f424c823c470128875ad8d28d2664d05. They are investigation leads, not instructions to overwrite newer work:

- Actions/ExactEquippedFirearmResolver.cs scans both hands but rejects two marked firearm instances as ambiguous.
- Reloading/ReloadTestMusketRuntime.cs uses that resolver and already evaluates an exact item's loaded ammunition, condition, and reload plan.
- Firing/FreeActionFullAttackReloadPatch.cs can read previous and planned attack weapons but calls the single-firearm resolver.
- Reloading/FullAttackAutoReloadPolicy.cs handles continuation only when the consecutive weapons are the same instance.
- Assets/FirearmPresentationProfile.cs selects PiercingOneHanded for handguns and hides their custom holstered world models.
- PR #173 corrected the named-pistol marker observer. Check its result alongside the subsequent projectile observations above. Actual shot attribution and visibility still need a production test with two hands.

The paths above are under src/KingmakerGunslinger. Review current HEAD, relevant open work, and the authorized integration base. Preserve accepted fixes and unrelated work; do not merge an unrelated draft stack merely to obtain convenient code.

Proper Flanking 2 evidence, inspected at Holic75/KingmakerProperFlanking commit eed6fe0a7e414bb4f6e1fa11aa8d83c8fcac89a7:

- ProperFlanking20/NewFeats.cs creates QuickDrawFeature with GUID ca0ac04222414763abd00f25c83e0e83, BAB +1, and ordinary/combat feat publication.
- ProperFlanking20/QuickDraw.cs maintains UnitPartQuickDraw and intercepts equipment-slot/set updates through ChangeEquipmentWithoutAnimation.
- Its description promises free weapon-set switching. Its runtime has no firearm-only restriction.
- Confirm the installed provider version, actual initialization order, and native action effects before designing the adapter.

Source links are collected at the end.

## Binding rules contract

### A. Attack legality and progression

Two loaded pistols can be held and fired without Gun Twirling, Quick Draw, Rapid Reload, or Two-Weapon Fighting. These feats address handling, speed, or penalties; they are not equipment permissions.

For ordinary one-handed pistols, the extra two-weapon attack entails -6 primary/-10 off hand without Two-Weapon Fighting, or -4/-4 with it. Do not inherit light-weapon treatment from cloned crossbows or animation style. Merely holding two guns does not impose those penalties on an ordinary single attack that does not claim a bonus two-weapon attack.

A full attack supplies primary iteratives plus one off-hand attack. Improved Two-Weapon Fighting adds the second off-hand attack at -5; Greater adds the third at -10. Preserve the correct feat prerequisites and native exceptions such as legitimately granted combat-style feats.

Rapid Shot adds one attack overall and -2 to all attacks. Haste adds one eligible attack overall, subject to its nonstacking rules. Neither grants one attack per gun. Manyshot remains bow-only. Use actual native attack planning where correct; do not manufacture an off-hand shot after every primary shot.

During automated dual-pistol handling, preserve each scheduled attack's hand, item, and penalties. Temporarily putting a gun away must not regenerate the attack budget, promote off-hand attacks, or transfer unavailable attacks to the other pistol. Real player equipment changes must revalidate or cancel affected queued actions; do not invent a tabletop prohibition on lawful weapon changes. This also does not prohibit selecting a held pistol for an ordinary single attack.

### B. Loading and action economy

For a standard early pistol, use this matrix:

| Ammunition and capability | Ordinary reload action |
|---|---|
| Loose powder and ball | Standard |
| Loose powder and ball plus matching Rapid Reload | Move |
| Paper cartridge | Move |
| Paper cartridge plus matching Rapid Reload | Free |

Reload speed and hand availability are separate conditions. Both occupied hands block ordinary manual loading unless the character actually frees one or has another already-supported, verified exception. A reload's action reduction never invents a hand.

Paper cartridges retain their +1 misfire adjustment. Keep their loaded identity until the round is fired; changing the preferred ammunition mode cannot transform a loaded round.

Draw, holster, reload, and fire have distinct costs and provoking rules. Ordinary drawing does not provoke; ordinary sheathing and reloading do. Gun Twirling changes holstering's action cost, not its provoking rules. A free action does not automatically suppress an attack of opportunity. Resolve each real opportunity with the enemy's actual budget and applicable exceptions.

Preserve ordinary paid reloads when a hand is available. A slower reload must not be performed inside a continuing full attack for free. If the player must put away a weapon first, expose or perform that action with its actual cost; do not silently waive it.

### C. Quick Draw: one general feature with provider compatibility

Quick Draw is a combat feat requiring BAB +1. It makes ordinary weapon drawing free, hidden-weapon drawing a move action, and supports drawing successive thrown weapons at the normal full-attack rate. It does not make sheathing, shield donning, arbitrary inventory retrieval, or drawing potions, scrolls, wands, and alchemical items free.

Apply this to all supported weapons: melee, two-handed, bows, crossbows, thrown weapons where supported, and firearms. If Kingmaker has no hidden-weapon state or a particular throwing system, document that representational limitation without creating an unrelated subsystem.

Provider requirements:

1. When a verified external provider supplies Quick Draw, reuse its existing blueprint identity, ownership, feat references, and compatible behavior. Proper Flanking 2 is the required supported provider.
2. If no provider supplies it after relevant initialization completes, publish our own general Quick Draw with a stable owned identity.
3. Do not create a competing visible feat, take over a foreign GUID, require the provider to be installed, or infer feature ownership from the provider being loaded.
4. Resolve providers by verified identities and behavior, not localized display-name matching. Additional discovered providers need explicit adapters; do not claim universal compatibility with unknown implementations.
5. Decide provider availability at the correct initialization boundary. An early missing-GUID check must not race a later provider publication.
6. Avoid duplicate action discounts or competing animation bypasses. Use a narrowly scoped adapter; do not remove unrelated Harmony patches.
7. Existing characters with the provider's Quick Draw must qualify immediately. Preserve any saved fallback identity needed for deserialization if a provider is subsequently added, while exposing only one selectable/effective feature. A saved fallback owner must remain a functional Quick Draw holder: reconcile ownership or equivalence so the actual runtime, Gun Twirling, and applicable provider-owned prerequisites/progression recognize the character without a second feat expenditure or doubled benefit. Document supported transitions; this mission does not promise safe removal of every other feature supplied by another mod.
8. Check save/load, level-up previews, respec, feature removal, and reapplication for stale capability or UnitPart ownership.

Important compatibility correction: free drawing is not unrestricted free weapon-set switching. Inspect native 2.1.7b equipment commands and reconcile drawing, stowing, and swapping. Preserve the provider's canonical feat and all-weapon applicability, but narrowly correct a set-switch path that silently grants free stowing.

Acceptance must include dual pistols -> one pistol/free hand -> reload -> dual pistols through manual set/inventory changes. Quick Draw alone must not make that whole sequence free by hiding the stow cost. Gun Twirling supplies its separate conditional firearm-holster benefit. Document any resulting change to Proper Flanking's broader switching approximation.

### D. Gun Twirling: implement the complete feat

Gun Twirling is a grit feat. Acquisition requires Weapon Focus, Dazzling Display, and either the grit class feature or Amateur Gunslinger. Do not add Quick Draw, positive current grit, or a pistol-specific Weapon Focus choice as acquisition prerequisites. Publish it in ordinary selection and eligible Gunslinger bonus selections, which accept grit feats.

Implement both independent benefits:

- Active: spend 1 grit to feint using a wielded one-handed firearm of a type covered by Weapon Focus, against a target within 30 feet that can see the performer.
- Passive: with Quick Draw and at least 1 remaining grit, holster a one-handed firearm for free. This spends no grit and does not separately require Weapon Focus in that firearm.

The passive benefit can justify automated holster/reload/draw handling, but it does not reduce loading time. Recheck live eligibility when each relevant action occurs.

Feint must function even when Quick Draw is absent. Use ordinary feint semantics: standard action, normal Bluff defense and creature/intelligence rules, and applicable existing improvements. Translate missing tabletop skills through a documented native mapping. Audit any optional Call of the Wild/Proper Flanking feint implementation before reusing it.

Use the strict interpretation supported by the core feint rules and Paizo FAQ: conducting a feint with a firearm does not by itself extend the successful feint benefit to ranged attacks. Do not apply a generic flat-footed buff to every attack or every attacker. Integrate a separately owned, applicable feat's effect according to that feat. Do not require external feint mods or import their entire feat catalog.

A performed feint attempt spends its grit even on a failed check. Invalid targeting before commitment does not spend it. The ability does not fire a bullet, require a loaded chamber without a rule saying so, consume ammunition, or generate a firing event.

### E. Complete the prerequisite graph

Inventory and reuse existing native/mod features first. Implement missing features and repair the relevant integrations:

| Feature | Required treatment |
|---|---|
| Firearm proficiency | Reuse the correct existing proficiency and nonproficiency behavior. |
| Weapon Focus | Correct firearm-type choice, proficiency/BAB requirements, and +1 on either matching pistol. |
| Dazzling Display | Functional with a qualifying wielded pistol; preserve its actual ability, costs, checks, and range. Do not require a melee weapon merely because of implementation ancestry. |
| Rapid Reload | Match the selected firearm type; apply once to the correct pistol's reload. |
| Two-Weapon Fighting | Preserve Dex 15 and normal legal alternative grants. |
| Improved Two-Weapon Fighting | Preserve Dex 17, TWF, BAB +6 and legal alternative grants. |
| Greater Two-Weapon Fighting | Preserve Dex 19, Improved TWF, TWF, BAB +11 and legal alternative grants. |
| Quick Draw / Gun Twirling | Implement the complete contracts above with stable identities and no duplicates. |
| Amateur Gunslinger | Support the published alternate entry to Gun Twirling if no compatible implementation exists. |
| Extra Grit | Support the Amateur-to-grit-class exchange and correct existing/new feat behavior if absent. |

Amateur Gunslinger is available without levels in a class granting grit. It grants one chosen first-level deed, starts the day with one grit, permits normal regain up to Wisdom modifier (minimum one), and allows the published optional exchange for Extra Grit when gaining a grit class. Do not grant every deed or reuse a class reset-to-maximum component unchanged.

Extra Grit adds two daily starting grit and two maximum grit. Its repeatability depends on possessing Gunslinger levels. Reuse the established grit economy; avoid parallel, incompatible pools and duplicate restoration. Make the optional exchange an intentional player choice.

Verify existing Point-Blank Shot, Precise Shot, Rapid Shot, Deadly Aim, Weapon Focus dependents, and relevant class abilities against each firing item. This is integration work, not a mandate to recreate the game's feat catalog.

### F. Per-item firearm behavior and existing deeds

Use actual weapon instances, including two copies of the same blueprint. Preserve loaded rounds/ammunition, enchantments, condition, and persistent identity separately.

Loading consumes inventory ammunition once. Firing expends that gun's loaded round once, including the appropriate misfire result. No reload, animation event, cancellation, or repeated callback may duplicate or refund a completed effect.

Apply early-firearm touch AC only within the applicable effective first range increment, then normal AC/range rules. Deadly Aim retains the firearm exception. Gun Training adds its proper Dexterity bonus to either eligible gun; do not halve it through the off-hand Strength rule.

Broken and wrecked are different. Apply the actual rules for attack/damage, misfire, and subsequent shots; do not automatically equate a broken gun with an unusable gun. One firearm's misfire must not corrupt the other. Continue legally available scheduled attacks without reallocating a failed gun's attacks.

Audit existing relevant deeds using the selected gun. In particular:

- Quick Clear acts on one currently wielded firearm whose broken condition came from a misfire. It does not reload or repair unrelated damage. Its standard-action version requires at least 1 grit without spending it; spending 1 grit permits the move-action version.
- Lightning Reload acts once per round on one barrel, with its actual action reduction and nonprovoking exception. Do not grant it once per pistol or treat it as removal of the hand requirement.
- Spending the last grit can remove subsequent free-holster permission. Regaining grit can restore it. Already-loaded pistols remain usable at zero grit.
- Pistolero Twin Shot Knockdown counts qualifying hits, not distinct guns; two hits from one pistol may qualify.

Preserve legitimate existing deed discounts and exceptions. Do not apply deed-only discounts to a feat merely because both use grit.

## Sprint 1 — Baseline, rules mapping, and visual prototype

Establish the real base and produce a short inventory of existing feats, providers, action hooks, state owners, and visual paths. Confirm exact native draw/stow/set-change, attack scheduling, and projectile-launch behavior. Record any necessary engine mappings before implementing them.

Reproduce the reported appearance with two supported pistols in a disposable fixture. If the original player's build is unavailable, label the reproduction accordingly.

Build an early native visual prototype with distinguishable right/left weapons. Demonstrate grip, forward aim, independent firing, actual projectile origin, muzzle effects, sound, and target turning. Inspect primary versus secondary animation selection and any two-handed support-hand IK assumptions.

A development harness may isolate the visual experiment, but it must be clearly identified and cannot serve as proof of production attack mechanics. Prefer existing assets/native animation facilities where they achieve the result. If animation work is required, define it concretely.

Exit: documented feasible visual approach, observed defects, native evidence, and a compact rules/provider map. A static mesh view or synthetic marker-only pass is insufficient. Continue independent work if a native blocker exists, but retain the blocker.

## Sprint 2 — General Quick Draw and compatibility

Implement the provider/fallback contract and the actual draw/stow distinction for all weapon categories.

Preserve Proper Flanking's existing GUID and saved holders when present. Verify actual turn-based action budgets and real-time timing, not only disappearance of an animation. Ensure the inventory doll follows its own safe refresh path.

Add targeted integration coverage for provider-present, provider-absent, initialization order, persisted ownership, removal/respec, and the weapon-set reload bypass. Avoid source-code-string tests masquerading as behavior checks.

Exit: one selectable/effective general Quick Draw in each supported configuration, correct ownership and costs, and no external-mod dependency.

## Sprint 3 — Complete feats and grit/feint integration

Implement both Gun Twirling benefits, stable publication, prerequisites, descriptions, icons, and selection eligibility. Complete any missing Amateur Gunslinger/Extra Grit route and the relevant existing feat integrations.

Make the active feint usable and test its payment, range, visibility, valid weapon, check, duration/consumption, and attack-type restrictions. Interoperate with existing feint improvements without copying an incompatible generic flat-footed effect.

Test ordinary feat and Gunslinger bonus selection, class progression, cancelled level-up previews, respec, and saved characters. Native feature ownership must drive eligibility.

Exit: the complete feat route is obtainable and functional through normal character building; no prerequisite-only stubs or hidden automatic feat grants.

## Sprint 4 — Two independent guns, loading, and full attacks

Extend existing firearm resolution to accept the intended item from the attack/action context. For explicit reload, clear, or repair actions, expose an unambiguous target using the project's existing UI patterns. Preserve the simple one-firearm workflow.

Reuse the existing state and reload services. Do not build two parallel firearm systems or silently default all actions to the primary hand.

Integrate legal reload handling into the native full attack. Honor the existing Reload Firearm auto-use setting and the player's selected ammunition mode. With auto-use off, a loaded other hand can still take its scheduled shot. With it on, automatically perform eligible free handling, preserving actions, opportunities, ammunition, grit, and each planned weapon. A visual abstraction must not erase mechanical costs.

Make slow/manual reloads usable with their correct costs. Distinguish temporary presentation holstering from persistent inventory ownership. Handle grit changes, death/incapacitation, cancellation, target loss, and interrupted reloads at their actual commitment boundaries.

Exit: genuine primary/off-hand attack allocation, exact ammunition accounting, independent conditions, correct penalties, and legal continuation/termination in both combat modes.

## Sprint 5 — Finish visuals and player-facing behavior

Finish the production animation path using the actual combat implementation from Sprint 4. Verify the real firing hand drives the weapon pose, discharge effects and audio. Trace the actual gameplay projectile and its result. Apply the presentation choice above and inspect the first visible frames of each hand's shot at normal gameplay speed.

Cover every supported early-pistol visual and the character skeleton/body-size families the mod already supports, including relevant small rigs and body variants. Validate repeated shots, movement, target turns, idle, draw/put-away transitions, inventory presentation, and equipment changes.

Automated handling need not show elaborate gun juggling. It must remain visually coherent, maintain legal semantics, and never show an empty/unusable pistol falsely firing. Explain reload availability clearly in the existing controls: which pistol, action cost, and any missing hand, ammunition, or enabling capability.

Exit: convincing actual dual-pistol gameplay with usable controls and no regression to established single-weapon presentation. Correctness logs alone cannot close a visual defect.

## Sprint 6 — Native qualification, persistence, and delivery

Use focused integration tests through production components and real state. Use native combat for scheduling, costs, opportunities, animation, and cross-mod behavior. Mock only genuinely external boundaries when necessary.

Run the acceptance cases below in the relevant provider profiles and both combat modes. Avoid a blind Cartesian product: select cases covering each risk, and broaden only when a result exposes a concrete issue. Record the exact build, provider versions/settings, fixture, and evidence for each result.

Use at least one legitimate level-up build for the full route. Clearly label synthetic high-level test fixtures; they are useful for attack arithmetic but do not prove the feat route is obtainable.

Update the relevant user documentation and descriptions. Explain the build requirements and Quick Draw compatibility behavior. Leave reviewable draft PRs and a concise final report. Unperformed native checks remain unverified, not passed.

## Required acceptance cases

### Feature and provider behavior

1. With Proper Flanking 2: its existing Quick Draw identity remains canonical, existing holders work, and no duplicate choice/effect appears.
2. Without that provider: our general Quick Draw loads and is selectable without optional external assemblies.
3. Supported initialization orders and settings produce the same effective feature; an early absence check cannot create a collision.
4. Drawing non-firearm weapons benefits correctly. Ordinary sheathing, excluded item retrieval, and shield actions retain their own costs.
5. Manual set/inventory cycling cannot obtain a free hand and restore dual pistols for free with Quick Draw alone.
6. Save/load and respec preserve or remove Quick Draw correctly; supported fallback-to-provider transitions preserve actual drawing behavior and prerequisite recognition without a second feat expenditure or duplicated effective benefit.
7. Gun Twirling can be taken and its feint used without Quick Draw; its passive handling requires Quick Draw and remaining grit.
8. The Amateur route grants only the selected deed, correct daily starting grit, regain/cap, and an intentional Extra Grit exchange.

### Combat and reload behavior

9. Two preloaded pistols work without handling feats. A normal single shot does not incur TWF penalties simply because another pistol is held.
10. Actual bonus TWF attacks use the -6/-10 or -4/-4 baseline, with correct iterative penalties.
11. As a calculation fixture at BAB +11, with adequate ammunition and legal reloads: ordinary TWF permits three primary plus one off-hand attack; Improved raises the off-hand count to two; Greater raises it to three. Rapid Shot adds one attack overall; haste adds one eligible attack overall. Check exact bonuses as well as counts.
12. Movement/standard attacks, Rapid Shot, haste/speed stacking, and Manyshot do not generate unauthorized shots or extra actions.
13. All four ordinary reload-matrix cases have their correct native costs. Free loading with both hands occupied still requires legal handling.
14. Full feat route plus ammunition sustains the legal sequence. Removing Quick Draw, Gun Twirling, ammunition, or the applicable free-reload capability changes behavior at the correct boundary.
15. Ordinary hand-available reloads remain usable; explicit reload/clear/repair selects the intended gun.
16. One loaded/one empty, one broken/one healthy, and one wrecked/one healthy behave independently. A usable pistol keeps its own legal attacks; no attack budget transfers.
17. Two identical-blueprint pistols retain different loaded ammunition and conditions through attacks, swaps, and save/load.
18. Different enchantments, training eligibility, touch-range modifiers, and damage effects apply to the gun that actually fires.
19. Paper cartridges and misfires use the loaded round's identity. Inventory consumption, chamber consumption, and condition changes occur exactly once.
20. Ordinary firing/loading/holstering opportunities are resolved correctly, including a foe able to take multiple AoOs and any actual nonprovoking exception.
21. Quick Clear and Lightning Reload select one gun and preserve their distinct costs/limits. Lightning Reload's once-per-round allowance is shared across both pistols.
22. Spending the last grit mid-sequence blocks later handling that needs it; loaded shots remain usable. A qualifying grit regain can enable a later legal reload.
23. Twin Shot Knockdown can qualify from two hits with one pistol or with two; other relevant firearm features use correct event/item identity.

### Feint, visuals, and lifecycle

24. Gun Twirling feint validates focused one-handed firearm, the 30-foot boundary, visibility, and valid target; a performed failed check still spends grit.
25. Feint consumes no bullet and grants no automatic shot. Its default benefit is correctly limited to the eligible melee follow-up; separately owned improvements retain their specific effects.
26. Native footage demonstrates each pistol's aim, grip, firing motion, visible discharge and audio across the supported rig/visual coverage. Pair each hand's footage with command-attributed launch and renderer evidence using the December presentation criteria.
27. Target death, actor incapacity/death, movement, cancellation, equipment changes, and area transitions leave no duplicated shot, lost item, leaked handling state, or stuck command.
28. Existing-save load, respec, and mode transitions preserve per-item state and live feat ownership.
29. Single pistol, existing single revolver, long firearms, bows/crossbows, and ordinary melee/TWF behavior receive focused regression checks appropriate to the changed shared paths.

## Completion report

Report:

- Branch/base/head and draft PR links.
- What changed and the resulting player behavior.
- Feat inventory: reused, adapted, newly implemented; canonical identities and provider versions.
- Quick Draw's draw/stow/set-switch mapping and the compatibility adjustment.
- Rules-to-engine mappings, including the strict Gun Twirling feint interpretation.
- Acceptance results with actual evidence, clearly separating native observations, offline verification, and unverified items.
- Remaining defects or limitations, and reproduction steps for anything unresolved.

Do not claim the feature is complete because the build passes, both meshes appear, or an eligibility helper returns true. Completion requires a normally built character firing and legally reloading two independent pistols, convincing presentation, and the specified general Quick Draw compatibility.

## Sources

Primary Pathfinder rules:
- Firearms: https://legacy.aonprd.com/ultimateCombat/combat/firearms.html
- Core combat, action table, TWF, and feint: https://legacy.aonprd.com/coreRuleBook/combat.html
- Pistol: https://aonprd.com/EquipmentWeaponsDisplay.aspx?ItemName=Pistol
- Quick Draw: https://aonprd.com/FeatDisplay.aspx?ItemName=Quick%20Draw
- Gun Twirling: https://aonprd.com/FeatDisplay.aspx?ItemName=Gun%20Twirling
- Rapid Reload: https://aonprd.com/FeatDisplay.aspx?ItemName=Rapid%20Reload
- Paper cartridges: https://aonprd.com/EquipmentWeaponsDisplay.aspx?ItemName=Alchemical%20cartridge%20(paper,%20bullet%20or%20pellet)
- Weapon Focus / Dazzling Display: https://aonprd.com/FeatDisplay.aspx?ItemName=Weapon%20Focus and https://aonprd.com/FeatDisplay.aspx?ItemName=Dazzling%20Display
- TWF progression: https://aonprd.com/FeatDisplay.aspx?ItemName=Two-Weapon%20Fighting ; https://aonprd.com/FeatDisplay.aspx?ItemName=Improved%20Two-Weapon%20Fighting ; https://aonprd.com/FeatDisplay.aspx?ItemName=Greater%20Two-Weapon%20Fighting
- Amateur Gunslinger / Extra Grit: https://aonprd.com/FeatDisplay.aspx?ItemName=Amateur%20Gunslinger and https://aonprd.com/FeatDisplay.aspx?ItemName=Extra%20Grit
- Gunslinger / deeds: https://aonprd.com/ClassDisplay.aspx?ItemName=Gunslinger and https://aonprd.com/GunslingerDeeds.aspx
- Pistolero: https://aonprd.com/ArchetypeDisplay.aspx?FixedName=Gunslinger%20Pistolero
- Paizo FAQ, Greater Feint: https://paizo.com/paizo/faq/v5748nruor1fm?a=v5748eaic9qda
- Rapid Shot / Deadly Aim / Manyshot: https://aonprd.com/FeatDisplay.aspx?ItemName=Rapid%20Shot ; https://aonprd.com/FeatDisplay.aspx?ItemName=Deadly%20Aim ; https://aonprd.com/FeatDisplay.aspx?ItemName=Manyshot
- Haste: https://aonprd.com/SpellDisplay.aspx?ItemName=Haste

Implementation evidence:
- Historical November KMG baseline tree: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/tree/a7c34718f424c823c470128875ad8d28d2664d05/src/KingmakerGunslinger
- Proper Flanking Quick Draw publication: https://github.com/Holic75/KingmakerProperFlanking/blob/eed6fe0a7e414bb4f6e1fa11aa8d83c8fcac89a7/ProperFlanking20/NewFeats.cs
- Proper Flanking Quick Draw runtime: https://github.com/Holic75/KingmakerProperFlanking/blob/eed6fe0a7e414bb4f6e1fa11aa8d83c8fcac89a7/ProperFlanking20/QuickDraw.cs

