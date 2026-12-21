# Black Tentacles for Pathfinder Kingmaker

**Implementation mission · Revision 2 · December 17, 2026**  
**Project**  Mr. Bard’s Tabletop Rules Expansion · `KingmakerGunslinger` · Kingmaker 2.1.7b  
**Developer**  Claude Code in the owner’s interactive session on DATA  
**Destination**  One draft PR against `master`, through the existing `black-tentacles` plan

This file is the complete mission for a new enrollment. It replaces the November 20 brief for that purpose. Its section numbers, five phases and 36 acceptance IDs match the existing review plan. The companion materials are implementation aids. Claude can execute the assignment with this file and the two repositories alone.

## 1. Mission

Implement the non-mythic Pathfinder First Edition spell **Black Tentacles**. At ordinary camera distance, players should see a patch of reaching black tendrils, see exactly who is held, and understand what they can still do. A strong creature can fight its way out. A nimble one can slip free. A trapped caster can risk a spell. Allies who walk in risk the same attack as enemies.

Deliver normal acquisition, casting, a working area, a paid escape command, enemy behavior, caster dismissal, legible animation, icon art and durable state in turn-based and real-time-with-pause combat. Show the result in game. Prioritize the three uncertainties early — convincing motion, an area that rolls once for many creatures, and a command that actually consumes the right action.

**First review target.** Show one cast, at least two creatures with different defenses sharing a die, one visibly caught victim, a real standard-action escape and a visible release. A native trace must explain the result and a short clip must show it. Use a controlled disposable fixture if needed. Normal spellbook publication and full persistence come later.

## 2. Worktree, review and scope of authority

The [game repository at 54e396dac](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/commit/54e396dacf00e4b44f5467d3422986e95f9eebab) showed version 0.0.215 and 8,013 released blueprint identities. The [controller at 41fc7b7cd](https://github.com/howardreith/development-process/commit/41fc7b7cd80d90d9ab213a699a5de9dc06cdcf06) already contains the Black Tentacles plan. These are research snapshots. Resolve the current base, actual installed tools and local work before touching the feature.

1. Read `AGENTS.md`, `docs/VALIDATION-POLICY.md`, `docs/AGENT-REVIEW-WORKFLOW.md` and applicable local instructions. Read the maintained controller guide, its Kingmaker Gunslinger configuration and its Black Tentacles plan. Follow the current owner instructions, repository protections and actual enrollment. The old prepared example shows headless operation. This assignment uses foreground Claude.
2. Check local worktrees, outstanding changes, branches, draft PRs and controller claims. Preserve in-progress work. For a genuinely fresh start use current `origin/master`, a separate worktree and `codex/black-tentacles` or a free `codex/*` equivalent. Check for existing spell content, key and GUID collisions and relevant mod interactions. An old mission file by itself does not establish an enrollment.
3. For a new enrollment, put this exact file at `planning/BLACK-TENTACLES-MISSION.md`. Check the project and installed reviewer, commit the mission, push through the prescribed wrapper and enroll that file once using `--project kingmaker-gunslinger --developer claude --mode foreground --plan black-tentacles`. The controller creates or binds the draft and pins the mission. Keep the original file stable. If an existing enrollment pins a different contract, preserve it and use the supported owner amendment or transfer process as applicable. Never substitute a different file under its hash.
4. Continue through the two checkpoints in Section 9. Perform the work, self-review, commit, push, verify and submit the report from this session. Claude addresses independent findings directly. The controller owns workflow comments and the archive. Leave `docs/agent-reviews/` to it. Keep one developer per worktree. No second developer via `run`.
5. Leave merging, human review requests, release changes, tagging, publishing, deployment to the owner’s normal installation and changing another project to the owner. A required native observation that is unavailable stays open. Continue any work the current checkpoint permits without inventing an approval stop.

## 3. Product boundaries and project integration

Build one spell inside this mod. Keep qualification, scheduling and dice decisions testable separately from Kingmaker commands, rule events, saved facts and Unity views. Fit the existing C# style, explicit project includes, localization, test registration and version-aware tooling. No new package dependency is expected.

Use a small `Spells/BlackTentacles/` implementation if consistent with the current checkout. Trace registration through `Bootstrap/BlueprintBootstrap.cs`. Append only the required identities to `blueprints/blueprints.json`, preserving the released prefix, schema and existing keys. Include the actual spell, area, visible effects, controls, scroll and any necessary internal facts. Keep registration, publication and rollback distinct. A failed addition must leave unrelated list entries, components, stock and registrations untouched.

Use a default-on, restart-applied `black-tentacles` setting if the key remains available. Compare `FeatureModules/FeatureModuleSettingsStore.cs`, `FeatureModuleSettingsState.cs`, `FeatureModuleUi.cs` and the Turn Undead optional-key pattern with `FeatureModuleConfiguration.cs` and `FeatureModulePublicationPlan.cs`. Choose the smallest normal implementation that controls all new access. Preserve pending versus active settings, existing values, defaults, future-schema handling and saved identities. Do not bump a schema solely on the assumption every new key needs it.

Exclude general grapple, flight, mounted-combat, pathfinding and animation rewrites. Leave other spells, the summons’ accepted load-reset policy, campaigns and unrelated class progressions alone. No mythic version, other tentacle spells, physical limb simulation, targetable tentacle creatures, imported Wrath assets or required optional mods.

## 4. Pathfinder rules contract

[Black Tentacles](https://aonprd.com/SpellDisplay.aspx?ItemName=Black%20Tentacles), [Grapple](https://aonprd.com/Rules.aspx?ID=191), [Grappled](https://legacy.aonprd.com/coreRulebook/glossary.html#grappled) and [Escape Artist](https://aonprd.com/Skills.aspx?ItemName=Escape%20Artist) establish the baseline. Section 5 resolves the game-specific choices. CL means the effective caster level captured at the instant of this cast. CMB is combat maneuver bonus and CMD is combat maneuver defense.

| Property | Behavior |
|---|---|
| School and base access | Conjuration (creation), level 4 on Sorcerer/Wizard and Magus |
| Cast | One standard action, Medium range, point on the ground. Use normal verbal and somatic rules and the game convention for a costless material component. |
| Extent | 20-foot radius (6.096 m), spread, difficult terrain for the field’s lifetime |
| Duration | One round per CL, dismissible, independent of later caster actions |
| Targets | All eligible creatures, including allies, summons and the caster. No saving throw or spell resistance. |
| Catch | One shared d20 + CL + 5, compared with each target’s current applicable CMD. Equality succeeds. |
| Maintain | Same shared die, +5 more only against a creature already held by that instance. No second general maintenance bonus. |
| Escape | Victim’s grapple CMB or the adapted skill check against CL + 15. The maintenance bonus never raises this defense. |
| Damage | One 1d6 + 4 damage event on each successful catch or maintenance. Failed maintenance ends that hold without damage. |
| Restrictions | Tentacle attacks never provoke. Normal spellcasting rules still apply to the initial cast. No pin, reposition, reversal or attacking the tentacles. The field is dispellable. |

At **CL 7**, use **+12 to catch, +17 to maintain, CMD 22 to escape**. A held creature casting a third-level spell makes a **DC 25** concentration check. The +5 for holding a victim never enters that DC. Changes to the caster’s personal attack bonus, Strength, grapple feats, Spell Focus or ordinary spell DC cannot change these figures. A spell-level change alone is distinct from an actual CL increase.

For a maneuver, apply real immunity and automatic failure first. For an otherwise valid ordinary check a natural 1 fails and a natural 20 succeeds. No critical damage. The native rule can return apparent success on an immune target from untouched zero values. Inspect `SummonManeuverChecks.Succeeded` in `Summoning/ExpandedSummoningSpecialCombatComponents.cs`. Keep those safeguards without running an ordinary independent maneuver roll per victim. An existing hold alone must never force maintenance success.

A grappled creature cannot move, use two hands for an action or make attacks of opportunity. Apply −4 Dexterity and −2 to attacks and combat maneuver checks, exempting maneuvers to grapple or escape a grapple from that −2. Let changed Dexterity affect live defenses and skill values once. One-handed attacks and legal spells remain available. A spell or spell-like ability requires one grapple concentration check at `10 + (CL + 5) + attempted spell level` with normal consequences on failure. Preserve independent reasons to check concentration. Avoid duplicate checks from an Entangled donor. Becoming invisible while held grants the applicable +2 circumstance CMD against the hold, with no release or extra concealment escape. Hiding alone never breaks an existing hold.

Use the normal attributed spell-damage pipeline. The spell specifies no physical damage type, so use typeless magic consistent with the [Paizo damage-reduction FAQ](https://paizo.com/paizo/faq/v5748nruor1fm). Demonstrate that physical DR does not reduce it. Verify actual damage modifiers, immunities and event attribution. Do not assign force, negative energy or bludgeoning by convenience, edit HP directly or inherit weapon procs. The shared die is the maneuver d20. Resolve damage through the normal spell pipeline for each success.

## 5. Kingmaker adaptations and decisions

These defaults make the work executable. Document each in `planning/BLACK-TENTACLES-DECISIONS.md` with the observed engine behavior, chosen implementation and any remaining gap. Preserve the gameplay outcome when changing an implementation detail. Identify any material rule change for owner review.

### 5.1 Break Free

Grant a visible, temporary, self-targeted **Break Free** command while this spell holds the creature. Show the standard-action cost, the actual defense and how the check is chosen. A completed attempt costs exactly one standard action on success or failure, provokes no attack of opportunity and consumes no spell slot. A success removes this spell’s hold and leaves any remaining movement available subject to terrain and other restraints. Failure keeps the hold. Keep the control until the relevant hold ends. Remove stale grants and queued retries safely.

Choose between grapple CMB and Mobility, Kingmaker’s substitute for Escape Artist. Use the greater probability of success at resolution, with CMB winning a tie. For an ordinary d20, count the winning faces using each method’s live final modifier. Maneuvers have the natural 1 and 20 rule. Skills succeed on a total at least equal to the DC, including on a 1 if the modifier suffices. At DC 22, CMB +0 beats Mobility +1 by one winning face, and Mobility +21 beats CMB +22 by one. Calculate without consuming dice. Roll the selected check once and log the method, roll, total, defense and outcome. Respect legitimate check effects. If reliable preselection proves impossible, use two explicit, equally priced variants and document why. Never roll both and choose the result.

Inspect `ContextActionRemoveStirge` and `Summoning/OutsiderEscapeArtist.cs`. Remove Stirge is retained legacy content targeting a creature. Here the defender is a spell with fixed CMD. Preserve the outsider profile adjustment once in both the comparison and actual Mobility check where applicable. Do not invent an Athletics fallback, borrow the spellcaster’s CMD or introduce an invisible combatant.

Bind the command to the current hold generation. Before commitment, revalidate the same actor, hold and action budget. Rejected, canceled-before-start or stale commands roll nothing and cost nothing. Once committed, settle the action only once. A queued escape against an earlier hold cannot escape a new one. Test double-clicks, mode switches, explicit orders racing autocast and dispel during wind-up.

### 5.2 Control and AI

In turn-based combat the player chooses whether to escape. In real time offer opt-in autocast or an equivalent narrow control using the same paid command. Honor explicit legal attack or spell orders. Stop retries when the hold ends. Do not clear or overwrite unrelated autocast choices.

An enemy with a useful legal action may take it. A held melee enemy unable to reach its intended target should try Break Free when it has the action and no better legal option. Prevent endless movement orders and free retry loops. Show an actual AI-issued attempt and its budget. A probe directly invoking the action establishes its mechanics only.

### 5.3 Dismissal and counterplay

Expose the supported native dismissal control or a temporary **Dismiss Black Tentacles** ability. Select one of this caster’s active fields, including when the caster owns two overlapping fields. Make the choice unambiguous, for example by highlighting the field and showing time remaining. Never dismiss another caster’s field. Spend a standard action with no attack of opportunity and no spell slot. Honor the [dismissal range and verbal requirements](https://legacy.aonprd.com/coreRulebook/magic.html) or document a specific native limitation. Remove the temporary control after the last owned field ends.

[Freedom of Movement](https://aonprd.com/SpellDisplay.aspx?ItemName=Freedom%20of%20Movement) already active prevents acquisition and the movement penalty. Granted during a hold, it makes the next paid escape automatically succeed without rolling. Otherwise the next maintenance fails and releases the creature. Distinguish this policy from native immediate condition removal. If the game removes the effect earlier, prove and disclose the discrepancy before claiming fidelity. Do not charge for a hold already gone.

Honor actual grapple or maneuver immunity, including applicable [incorporeal](https://legacy.aonprd.com/bestiary/universalMonsterRules.html) and [swarm](https://legacy.aonprd.com/bestiary/creatureTypes.html#swarm-subtype) cases. An invalid grapple deals no damage. Avoid donor immunities for poison, mind-affecting effects, paralysis, plants or undead. Do not import a Trip or monster Grab size cap. Check separately whether terrain impedes the subject.

### 5.4 Ground, Flight and mounted units

Use Kingmaker’s Medium targeting range, normal preview and supported ground/obstruction checks. Compare the true footprint with the preview, including body radius, a corner, a sealed wall and stacked floors. PF1 [spread](https://aonprd.com/Rules.aspx?ID=228) can bend around a corner. Record where the engine differs. Prevent hits through sealed geometry without adding a universal pathfinding system.

This mission treats the field as a floor hazard. A creature established as truly airborne is outside its reach. Wings, hover art, a jump, elevation, or immunity to difficult terrain alone prove no such thing. A grounded Feather Step subject can ignore the movement cost and still be grabbed. Resolve immunity to actual Ground effects independently. Check the active Wings of Air precedent in `docs/research/AERIAL-OBSERVER-FLIGHT-CONTRACT.md`.

When Kingmaker Flight is present, inspect its installed public contract. The surveyed build exposes `KingmakerFlight.Native.FlightApi.OwnedAltitude(UnitEntityData)` and its hazard list covers Grease. A native cylinder can still include airborne units. Prefer a guarded, read-only optional query if needed. Reconcile landing and legitimate departure even without horizontal displacement. Treat a real landing inside as entry once. A missing provider must leave ordinary Kingmaker behavior intact. Never grant voluntary takeoff through a movement lock or mutate another mod’s controller. This is an explicit reach adaptation, with no invented tabletop height threshold.

For Mounted Combat, use actual unit membership and independent defenses and costs. Assess rider and mount separately. Respect mount-owned movement and the actor who actually spends an action. Check movement through the rider selection, not just flags on the mount. Prevent duplicate hits from proxy callbacks and document any case where paired movement can transport a held actor. Avoid forcing dismount or editing Mounted Combat. Use supported installed builds where available. An absent optional integration gets a precise untested note.

### 5.5 Overlapping fields

Follow one effective Black Tentacles restraint and penalty set per creature. As a bounded interpretation of [combining magical effects](https://legacy.aonprd.com/coreRulebook/magic.html#combining-magic-effects), the highest captured CL governs, then newest cast, then a stable instance key for simultaneous ties. Preserve that order through load. The rule applies to the same and different casters. Each instance retains its own deadline, die and schedule.

For a single movement or landing into multiple fields, determine the entire eligible set before resolving the arrival. A callback from a weaker field arriving first must never buy it an extra attack. Only the governing instance can catch, maintain or damage that creature. Suppressed copies own no hidden holds. A new governing cast or genuine entry makes its ordinary catch check without inheriting the former +5. On success replace ownership atomically. On failure release the superseded hold. Loss or expiry of the governing source clears its hold. A remaining copy must wait for its own next valid pulse or true entry. Selection alone never grants a roll, damage or a replacement hold. Resolve all departures before choosing the replacement. An escape removes the current restraint while the field and terrain remain. Never remove or suppress unrelated Web, summon holds or other conditions.

### 5.6 Startup, saved references and compatibility

**Revision from November.** Follow the current [Magic Circle startup convention](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/docs/MAGIC-CIRCLE-SPELLS.md). Turning content off at restart closes new spell access, casting, scroll activation, scribing and saved-market migration. Retain registered identities and canonical stock definitions so stored references and purchases remain valid. Preserve an already active cast through its original deadline, including terrain, checks, escape, dismissal, dispel and cleanup. Block new casting separately from servicing an existing cast. Re-enabling must never duplicate a spell or revive an ended field. Full mod removal is outside scope.

Reconcile final live content without disabling a player spell merely because an NPC action or VFX has a similar name. Use exact identities and actual publication paths, including variants, direct grants and lists. A verified equivalent player spell should cause this module’s new publication and use to stand aside for that session, with an actionable diagnostic and old references retained. For ambiguous evidence, record the observed identities and avoid destructive withdrawal on a name alone. A true GUID collision is a registration conflict. Fail the affected transaction safely before replacing any foreign object.

## 6. Scheduling, ownership and persistence

### Area as the source of truth

Start with `ElementalRaces/ElementalTreacherousFactory.cs`, `ElementalTreacherousMechanics.cs` and `ElementalTreacherousGroundRuntime.cs` under `src/KingmakerGunslinger/`. They show a fixed cylinder, `AreaEffectsController.Spawn`, real enter/move/exit callbacks and a terrain buff matched by exact blueprint plus `SourceAreaEffectId == area.UniqueId`. Keep this spell’s area stationary, independent of a living caster or any victim. The donor’s Touch, supernatural, racial-marker and caster-liveness checks do not transfer. Keep terrain contributions separate from the held effect. Where multiple sources overlap, releasing one must not remove another source’s terrain.

Use one logical scheduling authority per cast. Verify native callback order before adding a fallback. Never store live mutable cast state on a blueprint shared by all casts. Record a stable cast identity, original caster reference, location, captured CL, metamagic and effect context, original deadline, next due time or turn, logical round, cached d20, necessary membership transitions and current hold ownership. Validate how instance IDs behave through reconstruction. Attach state to an appropriate serializable owner, including when the area is empty or the caster is gone. Never depend on a victim buff, scene object or process-only dictionary to keep the field alive.

| Event | Required transition |
|---|---|
| Cast | Initialize one shared roll and resolve each initial occupant once. Spawn enumeration and entry callbacks must agree. |
| Start of next caster turn | Advance once. Generate one fresh d20 for the area. Compare current occupants using catch or maintenance as appropriate. |
| Real entry | Use this logical round’s cached die. This includes the first arrival in a field cast empty. True exit then reentry in the same round is a new attack with the same die. |
| Repeated callback, UI refresh, visual rebuild, escape or restore | No new entry, roll, damage or immediate reacquisition. An escaped creature still inside can be caught again at the next scheduled pulse. |
| Each successful resolution | Commit one hold transition and one damage event. Guard against reentrant death, dispel or removal during damage. A dead victim cannot retain a hold. |
| Exit, death or removal of victim | Remove only that victim’s relevant contributions. Respect legal external relocation. Views or scene detachments alone do not establish a real exit. |
| Deadline reached, dismiss or successful dispel | End that cast before any coincident pulse or entry. No bonus damage on expiry. Repeated cleanup is harmless. |

In real time use six seconds of running game time per ordinary round. In turn-based combat anchor subsequent pulses to the start of the caster’s turn. A CL 7 unextended field with no entry events has the initial resolution plus six subsequent opportunities, never an eighth at expiry. Preserve progress across pause, combat end, delayed turns and mode switches. Record one tested rule for translating the remaining interval. Caster unconsciousness, death or loss of initiative cannot cancel or duplicate the field. Use the remaining game-time schedule if its initiative anchor disappears. Retain original attribution without making a recipient the replacement caster.

### Save and load are separate events

Read `docs/GUNSLINGER-SPRINT6-C2A-SAVE-SUSPENSION.md`. Saving can turn area and unit facts off and on. A permitted save must preserve the live field before the player ever reloads. On actual reload, the summon system deliberately clears its own holds. Keep Black Tentacles outside that cleanup policy. Verify the exact summon sweep and coexistence. Never loosen it globally.

`TurnUndead/TurnUndeadFleeingState.cs` demonstrates stable named component fields, primitive `[JsonProperty]` data and guarded initialization. `Spells/MagicCircle/MagicCircleAreaLifetime.cs` demonstrates original caster references, successful area dispel and temporary `ForceEnd`. Investigate both. Neither proves automatic serialization of a new area’s cached die. Prefer native persistence where it works. Verify the specific storage mechanism, including an empty field, before scaling it up.

Take a legal save with a real live hold, check immediately after saving, inspect the written state with the approved reader, then load in a fresh process. Compare actor and cast identity, hold, timing, cached roll, HP, available actions and unrelated state before normal time advances. Show a legitimate post-load entry using the retained die, then one new pulse. Repeat the relevant boundary with an escaped resident. No free escape, reroll, reset, catch-up burst or replayed cast. Never bypass the game’s combat save prohibition. A genuine scene unload may use the same teardown callbacks as removal. Distinguish temporary reconstruction, elapsed game time, expiration and permanent dispel. A return cannot replay missed attacks or resurrect an ended cast.

## 7. Visual and audio direction

**Lead with a small original 3D prototype.** Use fixed roots, a broad base, a tapered curved silhouette and a tip that hooks inward. A sparse ambient field reaches and curls at different speeds. A separate, more assertive pair of tendrils sweeps around the lower body only after a confirmed catch. A successful maintenance briefly tightens the wrap. A miss never looks like a hold. Successful escape, failed maintenance, departure and field termination visibly release the creature. A failed Break Free attempt leaves the wrap intact. Keep the ambient field alive when one creature escapes.

Study `Summoning/SalamanderHumanVisualAttachment.cs`, `SalamanderTailGait.cs` and `SalamanderTailTrail.cs` for mesh or bone ownership, same-storey floor sampling, pause and blending. Keep the base planted while the tip moves like a searching limb. Do not port the walking trail or attack clip. A game-native Kingmaker Entangle or Sickening Entanglement component may supply emergence, dust or a useful animated shape after inspection. Accept it as the main shape only if it reads as tentacles at normal zoom. If it still looks like vines, use the original geometry. No mandatory side-by-side build.

Anchor roots to the correct floor and scale the grasp from observed body bounds without editing skeletons or forcing poses. Use near-black bodies with legible reflected color along the curved surface. Preserve selection circles, portraits, hit numbers, hover, click-through and enemy silhouettes. Avoid a black disk, smoke blanket, synchronized waving or height that masks creatures. Keep visual radius and gameplay preview consistent. Use suitably restrained native audio for cast, contact and release where available. Inspect `Summoning/SummonAbilityCastCue.cs` for cue ownership. Avoid audio per ambient limb or replay on restoration.

Views read rules state. They cannot roll dice, own gameplay timing, block navigation, intercept targeting or create units. Keep cosmetic variation out of Unity’s shared gameplay RNG. Cache geometry, ground samples and materials where practical. Release owned resources and subscriptions without changing shared assets. On view recreation rebuild the current pose without a fresh catch. Check normal and paused frames, repeated removal and one busy encounter. Record the actual performance comparison and object counts.

Read `docs/ICON-ART-GUIDE.md`, `docs/art/ICON-REFERENCE-INDEX.md` and `assets-source/original-icons/icon-catalog.json` before creating art. Examine the indexed images. Give the new spell an original painted identity. Inspect the scroll separately, the held status, Break Free and any selectable dismissal control. Distinct actions need distinguishable silhouettes. Reuse exact native semantic art only where the guide permits. Follow current source, export, catalog and provenance rules. If an authorized painting tool is unavailable, prepare a production brief and keep the art item open while continuing independent work. An empty portrait slot or unrelated donor icon cannot pass.

## 8. Spell access, scrolls and player text

- Publish one canonical learnable spell to the shared Sorcerer/Wizard list and to Magus at level 4. Preserve specialist inclusion/exclusion and refresh relevant materialized lists and selection caches. Exercise wizard preparation, spontaneous selection, Magus access and ordinary targeting. No grouped variant family is needed for this one spell.
- Keep optional mods optional. For supported lists present in the candidate use real class, archetype and book ownership. Arcanist, Bloodrager, Psychic, Spiritualist and Witch use level 4. Original Summoner uses level 3, Unchained Summoner level 4. Inspect inherited lists before adding anything. Record which optional integrations were actually exercised.
- Add one single-use, copyable arcane scroll. The [wizard scroll baseline](https://legacy.aonprd.com/coreRulebook/magicItems/scrolls.html) is spell level 4, CL 7, 700 gp before price adjustments. Verify a corresponding game donor. Preserve authored weight and copy/use semantics. Replace donor associations cleanly. Use the established arcane supplier and finite-stock convention, including visits before upgrade, saved-market migration and purchase memory. No duplicate rows or refill on reopen, reload or a settings cycle.
- Test inventory Use and the visible belt slot, scribing, on-list use, an off-list trained Use Magic Device reader and an ineligible reader. A failed skill attempt must retain the scroll. A completed initial cast consumes one slot or charge. Entry, maintenance, escape and dismissal cost no further spell resource. Verify a scroll cast uses its own CL. Follow `docs/MAGIC-CIRCLE-SCROLL-ACTIVATION-REPAIR.md` and `tools/LoaderCompatHarness/MagicCircleScrollProbe.cs` for real controls and negative cases. Do not copy Magic Circle’s named exceptions, group logic, supplier set or DC.
- Support applicable metamagic through normal handling. Extend changes lifetime, Quicken changes the cast action, Reach uses the game’s range conversion, Maximize makes base damage 10, and Empower includes the +4. Keep the maneuver die and fixed defense independent. Heighten alone does not boost CL. Verify a true CL change. No built-in friendly-fire exemption. Respect existing supported interactions without building a new optional metamagic system.
- Match the current player-text standard in `docs/RELEASE-NOTES-0.0.214.md`. Put consequences, timing and costs first. Explain friendly fire, difficult terrain, the escape defense, spellcasting risk and remaining choices in the appropriate spell, status and action tooltips. Explain overlap, Freedom of Movement and reach adaptations in player documentation. Use concise combat feedback for actual checks. Keep internal IDs, config keys, fixture vocabulary and repeated refusal diagnostics out of on-screen text. Avoid a banner on every pulse.

## 9. Phases and review checkpoints

| Phase | Work and exit evidence |
|---|---|
| **0 · Establish the contracts** | Verify actual 2.1.7b references, Harmony12/UMM, callback order, spell and maneuver rules, action cost, save ownership and UI. Search for collisions and map the current module, list and ledger paths. Write `planning/BLACK-TENTACLES-DECISIONS.md` with Section 5 choices, exact native seams, scheduling and persistence design, risks and unresolved limits. |
| **1 · Make one cast work** | Register a real focused filter. Prove the area-owned shared check and paid self-target escape through native commands, and capture the moving field plus one grab and release in the same candidate. Explain the art route and show verified restoration. Keep debug access confined to the fixture. |
| **2 · Finish ordinary combat** | Implement the rules, controls, AI, both modes, counters, feedback and safe ownership. Exercise catch, maintenance, escape success and failure and control alternatives. |
| **3 · Finish the product** | Complete save/load and scene lifetime, overlaps, optional compatibility, settings, ordinary spellbook and scroll routes, metamagic, icon and visual polish. Create the acceptance record and fix observed gaps. |
| **4 · Prepare owner review** | Inspect the complete change, verify affected behavior, compare actual visible results and package the owner evidence. Finish the acceptance record and Section 12 handoff on one coherent candidate. |

**Intermediate checkpoint `phase-0-1`.** After Phases 0 and 1 submit the design, candidate-specific motion, structured area and action evidence, restoration and required `focused` receipt. Later phases are pending at this point. A drawing or isolated renderer cannot replace the in-game proof. The controller’s `checkpoint_passed` advances to Phase 2 without an extra owner sign-off. Complete Phases 2–4 before sending the `final` checkpoint, also with `focused`. Stay on the same PR and enrollment.

## 10. Acceptance matrix

Maintain `planning/BLACK-TENTACLES-ACCEPTANCE.md`. Keep the original 36 IDs. Record **passed**, **failed**, **blocked** or **not run** per ID, with evidence, producer and limitations. The rows define outcomes, not a quota of tests or game launches. One meaningful scenario can cover many rows. Do not mark a row passed when a required branch has only an assumption behind it.

| ID | Scenario | Observable result |
|---|---|---|
| BT01 | Arithmetic and caster modifiers | CL 7 yields +12, +17 and 22. Unrelated caster stats do not leak. Actual CL changes scale correctly. |
| BT02 | Shared roll and independent casts | One die per cast and logical round across mixed CMD, mixed catch and maintenance and late arrival. Another cast owns its own die. |
| BT03 | Catch and maintenance | Success, failure and release each follow Section 4. Natural 1 and 20 work. No permanent success from immobilization. |
| BT04 | Spawn and entry | Initial enumeration and duplicate callbacks resolve once. An initially empty field handles its first entrant. |
| BT05 | Escape and reentry | Escape while inside triggers no attack. Genuine reentry uses the cached die. A later pulse can recatch. |
| BT06 | Friendly fire and attribution | Caster, ally, enemy and summon face the same rule. Source ownership alone never grapples the caster. |
| BT07 | Defenses | Current applicable CMD governs, genuine immunities win over natural 20, and there is no save, SR or tentacle-provoked attack. |
| BT08 | Damage | One attributed event per success, none for failure. Observe base range, physical DR control, no weapon multiplication and lethal cleanup. |
| BT09 | Restrictions | Observe actual Dexterity, attack and maneuver effects, invisibility, movement, two-hand refusal, legal one-hand action and no attacks of opportunity. |
| BT10 | Concentration | Spell and spell-like checks use the attempted level and base CMB. Observe success and failure without duplicate donor checks. |
| BT11 | Paid escape | Native success and failure each spend exactly one standard action without provoking. Success preserves otherwise available movement. |
| BT12 | Check choice | CMB, Mobility, extremes, tie and relevant outsider adjustment agree with actual resolution. Only one method rolls. |
| BT13 | Cancellation and spam | Rejected, stale or canceled-before-start commands do not roll or pay. Repeated requests and automation cannot double-resolve. |
| BT14 | Turn-based control | No forced expenditure. Player can choose a legal attack, spell or escape. Observe the resulting action budget. |
| BT15 | Real time and enemy AI | Opt-in escape respects player orders. An actual held enemy attempts a paid escape when it needs to move. |
| BT16 | Freedom of Movement | Pre-existing and mid-hold protection follow Section 5. No phantom charge or immediate reacquisition. |
| BT17 | Immunity and size | Swarm, incorporeal and actual maneuver immunities work. Check a large eligible target and an unrelated immunity. |
| BT18 | Terrain and membership | Verify radius, movement cost separately from grab, preview, obstruction, floor alignment and relevant grounded/airborne controls. |
| BT19 | Combat modes, pause and transitions | One clock survives pause, mode switches and combat end. No duplicate or lost scheduled event at a boundary. |
| BT20 | Caster unavailable | Unconsciousness and death preserve the deadline, attacks and attribution. No substitute caster. |
| BT21 | Same and different caster overlap | Reverse simultaneous entry callback order and observe one governing attack. Check ties, suppression, takeover success and failure, escape, expiry and dispel without hidden holds. |
| BT22 | Other restraints | Clearing this spell leaves Web and monster holds intact. Clearing those effects does not release this spell. |
| BT23 | Save and fresh load | A legal save preserves the live hold. Written and restored state retain time and die. An escaped resident stays free until a legitimate event. |
| BT24 | Unload and return | No replay or reset. An unexpired field resumes correctly. An expired or dispelled one stays gone. |
| BT25 | Dispel and dismissal | Verify failed and successful dispel and caster UI dismissal of one chosen owned field at the stated cost. Other fields survive. |
| BT26 | Relocation and removal | Actual departure, permitted teleport, death during damage and unit removal clean only their own state. |
| BT27 | Expiry and cleanup | Expiry wins a coincident event. Repeated teardown leaves no control, penalty, movement lock, listener, view or owned resource. |
| BT28 | Settings and saves | ON → OFF → ON across restarts preserves existing references, active-cast behavior and stock while gating new use. |
| BT29 | Ordinary acquisition | Wizard, Sorcerer and Magus acquisition and casting work through supported UI. Verify a specialist restriction. |
| BT30 | Scrolls, vendors and optional lists | Confirm scribing, inventory, belt, UMD controls, CL, charge and purchase memory. Exercise relevant list ownership and collision cases. |
| BT31 | Metamagic | Supported changes to duration, action, range and damage are isolated. Maximizing leaves the grapple die variable. |
| BT32 | Player information | Preview, action text, icons, status and log match observed costs, choices, rules and results at gameplay size. |
| BT33 | Motion and transitions | In-game motion distinguishes search, catch, tighten, release and whole-field ending. A missed target never appears bound. |
| BT34 | Visual readability | Different body sizes, light and dark terrain, stairs and slopes preserve visibility, selection and targeting. |
| BT35 | Isolation and performance | Compare a busy scene and repeated teardown. No shared mutation, gameplay RNG drift, uncontrolled growth or misleading performance claim. |
| BT36 | Compatibility and restoration | Show targeted neighbor checks, supported optional-stack coverage and limits, and verified restoration for each native transaction. |

## 11. Validation and safe use of DATA

### Focused work

Follow `docs/VALIDATION-POLICY.md`. The ordinary validation target is 15 minutes and its ceiling is 30 minutes per pass, allowing necessary safe completion and restoration. These are not limits on implementation time. Give each run a concrete question. After a failure, keep the evidence and narrow the next run. Avoid blanket campaigns and repeated unchanged launches. Broaden for a specific shared dependency or unresolved regression. Never abandon a transaction to meet the clock.

Register behavior tests under a usable `black-tentacles` filter in the current domain harness. Use real cooperating code and controlled inputs at the dice or time boundary. Assert recorded outcomes, commands, costs, damage, saved state and UI access. Include appropriate adjacent checks when shared behavior changes. Empty selections, tests of source strings and calling the implementation twice to manufacture an expectation provide no proof.

For both reviews run the controller’s required `focused` gate on the committed, wrapper-pushed candidate. The configured gate accepts one named filter. If neighboring tests need other filters, record narrow supplementary runs separately. A local gate does not produce the controller receipt. A build does not establish engine behavior.

### Private native candidate

Read `docs/DEVELOPMENT-CANDIDATES.md`, `scripts/Build-Local.ps1`, `scripts/DevelopmentCandidate.Common.ps1` and `tools/validate_development_candidate.py`. Resolve the actual current version and baseline tag from the worktree. Keep the published metadata, static record and release validators intact. Build an unchanged producer once per required candidate using a named development purpose and selected tests. Carry the same purpose, package hash, DLL hash, reference identity and development receipt to the guarded consumer. Changing product or compiled observer code creates a new binary. A documentation-only successor can reference a documented earlier producer. If a new run needs that clean producer worktree, use it and its original receipt without overwriting any recorded artifact. Never re-label results from an old DLL.

### Native observations

Use the maintained disposable-copy route when it supports the scenario. Read `scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1` and `LoaderCompat.Common.ps1` in that directory, the relevant `docs/WIN10-AUTONOMOUS-RUNTIME-TESTING.md` sections, applicable save procedure and current profile examples. Construct only the bounded scenarios needed for this feature. Use actual controls or issued commands for player-action claims and observe the resulting native events. Keep injected setup visibly distinct from ordinary player access. Human-only procedures do not authorize scripted input. If a missing probe is the blocker, extend the existing harness narrowly under its normal guards.

**Share the machine with Cavalier.** Separate worktrees permit offline work in parallel. Every Kingmaker transaction needs a free native window. Respect the running game, sibling locks, loader-copy lock, leases, journals, Steam App ID 640820 and applicable Steam Cloud proof. Do not change Cloud settings, seize another lab’s lock, kill a foreign process or stage over an active game. When busy, continue independent offline work and retry only after a real opening. No dependency on completion of Flight or Cavalier.

Keep `KMG_AUTOMATION_BASELINE` immutable. Use only an authorized disposable save or fixture. Keep the owner’s normal installation and saves protected. Verify captured intake, registry restoration, protected file hashes, launch outcome and lease completion separately. On unexpected UI, version ambiguity, login, entitlement, Cloud conflict or a retained `RecoveryRequired` state, stop affected native operations and preserve the evidence and locks for the documented recovery route. Never call a successful gameplay assertion a clean transaction when restoration failed.

## 12. Handoff and completion

Use a concise decision record and acceptance report at the exact paths in Sections 5 and 10. Link the active resume pointer if the checkout uses one. Keep the working record current, including blockers and the next safe action. Do not rewrite historic results.

For each checkpoint inspect the relevant diff, correct concrete problems and log the scope of self-review. Use the installed `developer-report.v1.schema.json`. Include real results, costs, evidence references and restoration status. Address all pending findings and report evidence changes or repair diagnoses when the controller requires them. If blocked, state the precise remaining condition and continue the independent work available within that checkpoint. Never silently downgrade the plan, extend review limits or mark a missing native result passed.

At final handoff provide the draft PR URL, branch, base, reviewed commit and archive head, tested producer identities, package/receipt references, actual commands and durations, coverage and limits, and all BT dispositions. Include a short player summary, adaptations, optional-mod versions actually exercised, any material deviations and outstanding owner choices. Supply accessible, candidate-bound in-game motion plus representative stills and icons, with a short viewing guide. Keep raw evidence, saves, credentials, proprietary assets and assemblies, and generated game packages out of git. Use publishable references in the PR. Give private local paths only in the private handoff. Preserve provenance for original art and any permitted reuse.

When the independent result is `ready_for_owner_review`, finalize without further edits. Verify `status --remote` reports `AWAITING_OWNER_REVIEW` and `handoff_current: true`. Report a stale or failed handoff accurately. Distinguish each conclusion.

- **Mechanically complete** means the required gameplay, control, acquisition, lifetime and persistence claims have appropriate evidence and no unresolved required defect.
- **Ready for visual review** means the owner can inspect actual in-game motion and the affected UI from identified bytes. Visual acceptance remains the owner’s decision.
- **Ready for development review** means the draft, independent review, evidence and limitations are current and inspectable.
- **Released** requires a separate owner-directed release. This mission ends at owner review.

## 13. Source map

Consult the current checkout first. The links below preserve the research snapshot and explain the decisions. Paths beginning with source directory names in this brief are relative to `src/KingmakerGunslinger/`.

| Question | Starting points |
|---|---|
| How is review run? | [Controller guide][guide] · [exact plan][plan] · [project configuration][config] · [game integration][workflow] · [validation policy][policy] |
| How do we own a ground field? | [Treacherous Earth][earth] · [fixed-area persistence scenario][earthsave] · [Magic Circle lifetime][circle] · [Turn Undead state][turn] |
| What can go wrong with holds? | [Maneuver and Stirge implementations][maneuver] · [outsider adaptation][outsider] · [save suspension][suspension] · [deliberate summon reset][reset] |
| How should access work? | [Magic Circle scroll repair][repair] · [list publication][lists] · [module settings][modules] · [player text standard][words] |
| How do we judge motion and native evidence? | [Salamander rig][rig] · [motion and visibility examples][art] · [busy-scene and cleanup precedent][busy] · [icon guide][icons] · [isolated runner][runner] |
| How do neighboring mods behave? | [Flight area contract][flight] · [altitude API][api] · [current hazard list at the surveyed commit][hazards] · [Mounted Combat support][mounted] |
| Which tabletop details need cross-checks? | [Combat][combat] · [Magic][magic] · [Empower][empower] · [Maximize][maximize] · [Selective Spell][selective] and the rule links in Sections 4–5 and 8 |
| Are there Wrath precedents? | [Making Friends, Black Tentacles][making] and [Homebrew Warlock, Chilling Tentacles][warlock] show area and material approaches. Check licensing for any actual code reuse. Their identifiers, prefabs, APIs and rules shortcuts do not establish Kingmaker behavior. |

[guide]: https://github.com/howardreith/development-process/blob/41fc7b7cd80d90d9ab213a699a5de9dc06cdcf06/agent_review/README.md#foreground-development-the-default-for-interactive-work
[plan]: https://github.com/howardreith/development-process/blob/41fc7b7cd80d90d9ab213a699a5de9dc06cdcf06/agent_review/plans/black-tentacles.json
[config]: https://github.com/howardreith/development-process/blob/41fc7b7cd80d90d9ab213a699a5de9dc06cdcf06/agent_review/projects/kingmaker-gunslinger.json
[workflow]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/docs/AGENT-REVIEW-WORKFLOW.md
[policy]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/docs/VALIDATION-POLICY.md
[earth]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousMechanics.cs
[earthsave]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/src/KingmakerGunslinger/RuntimeTesting/ElementalTreacherousPersistenceScenario.cs
[circle]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/src/KingmakerGunslinger/Spells/MagicCircle/MagicCircleAreaLifetime.cs
[turn]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/src/KingmakerGunslinger/TurnUndead/TurnUndeadFleeingState.cs
[maneuver]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/src/KingmakerGunslinger/Summoning/ExpandedSummoningSpecialCombatComponents.cs
[outsider]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/src/KingmakerGunslinger/Summoning/OutsiderEscapeArtist.cs
[suspension]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/docs/GUNSLINGER-SPRINT6-C2A-SAVE-SUSPENSION.md
[reset]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/src/KingmakerGunslinger/Summoning/SummonGrappleLinkState.cs
[repair]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/docs/MAGIC-CIRCLE-SCROLL-ACTIVATION-REPAIR.md
[lists]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/src/KingmakerGunslinger/Blueprints/MagicCircleSpellListPublication.cs
[modules]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/src/KingmakerGunslinger/FeatureModules/FeatureModuleSettingsStore.cs
[words]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/docs/RELEASE-NOTES-0.0.214.md
[rig]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/src/KingmakerGunslinger/Summoning/SalamanderHumanVisualAttachment.cs
[art]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/docs/TABLETOP-S5-FINAL-OWNER-PACKET.md
[busy]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/docs/TABLETOP-S6-FINAL-OWNER-PACKET.md
[icons]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/docs/ICON-ART-GUIDE.md
[runner]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/54e396dacf00e4b44f5467d3422986e95f9eebab/scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1
[flight]: https://github.com/howardreith/KingmakerFlight/blob/e510e5aabf12e87f4b6c9b4be1fef13314236ee5/docs/NATIVE-CONTRACT.md
[api]: https://github.com/howardreith/KingmakerFlight/blob/e510e5aabf12e87f4b6c9b4be1fef13314236ee5/src/KingmakerFlight/Native/FlightApi.cs
[hazards]: https://github.com/howardreith/KingmakerFlight/blob/e510e5aabf12e87f4b6c9b4be1fef13314236ee5/src/KingmakerFlight/Core/GroundHazards.cs
[mounted]: https://github.com/howardreith/KingmakerMountedCombat/blob/7ae2de1ed2be9b9c4aaf2281677909ffc67f009e/docs/CURRENT-SUPPORT.md
[combat]: https://legacy.aonprd.com/coreRulebook/combat.html
[magic]: https://legacy.aonprd.com/coreRulebook/magic.html
[empower]: https://aonprd.com/FeatDisplay.aspx?ItemName=Empower%20Spell
[maximize]: https://aonprd.com/FeatDisplay.aspx?ItemName=Maximize%20Spell
[selective]: https://aonprd.com/FeatDisplay.aspx?ItemName=Selective%20Spell
[making]: https://github.com/Balkoth-dev/WOTR_MAKING_FRIENDS/blob/6af0ce02fe90c3bd8d3d53db9e3ecae6f34793db/Spells/SpellBlackTentacles.cs
[warlock]: https://github.com/microsoftenator2022/HomebrewWarlock/blob/d6ad75205efc40ebcf7b7877cd8482bcfa436466/HomebrewWarlock/Features/Invocations/Greater/ChillingTentacles.cs
