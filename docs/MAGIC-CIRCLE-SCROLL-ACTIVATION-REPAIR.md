# Magic Circle scroll activation repair

Status: **merged as `14fad54ac` (PR #274) and released in v0.0.207**
([release notes](RELEASE-NOTES-0.0.207.md)). The text below is the development record as reviewed. Branch
`codex/magic-circle-scroll-activation`, based on master `90947fde6` (v0.0.206). Mission:
[missions/MAGIC-CIRCLE-SCROLL-ACTIVATION-MISSION.md](missions/MAGIC-CIRCLE-SCROLL-ACTIVATION-MISSION.md).

## The report

A level-5 wizard whose book shows Magic Circle against Alignment holds a Scroll of Magic Circle against Evil that reads
"Can't be used by this character". She cannot read it from the shared inventory or her belt. An Oracle and a rogue
trained in Use Magic Device could not use it either.

## Root cause

The player's session log (Kingmaker 2.1.7b, Unity Mod Manager 0.33.0, this mod 0.0.205, thirty other mods including
Call of the Wild 1.14.4c-2.1 and Kingmaker Waking Rune 0.12.4; the log stays in the lab, SHA-256 `25a1de7d…5a15`)
holds this line from the mod's first-update reconciliation:

```
[ERROR][magic-circle][duplicate.final-live] Foreign Magic Circle content retained; new Magic Circle publication disabled:
bb1260811998ec02b9d6003258c34896:KWR_VandianaMagicCircleSpell,7946d5acca7ba466a2492a131a8bd96c:KWR_A4Prepared_MagicCircleAgainstGood
```

`MagicCircleFinalLiveReconciler` treated every other mod's ability whose blueprint or display name contains
"Magic Circle against/from" as a competing Magic Circle and withdrew the whole publication
(`BlueprintBootstrap.DisableMagicCirclePublication`). The two abilities belong to Waking Rune's boss encounter. That
mod's developer session describes them as follows. `KWR_VandianaMagicCircleSpell` is the boss's own spell, a copy of the
game's Protection from Good (display name "Magic Circle against Good", components replaced). The other is a legacy
placeholder that can never be cast. Neither is entered on any spell list and no player character can learn either.

With the publication withdrawn, every reported symptom follows from two checks:

| Player control | Identity the game inspects | Decision that fails |
| --- | --- | --- |
| Inventory tooltip | the scroll's ability (the alignment child), `UIUtilityItem.IsItemAbilityInSpellListOfUnit` → `BlueprintAbility.IsInSpellListOfUnit` → `IsInSpellList` for each class book's list | the list no longer holds the grouped spell and the mod's `IsInSpellList` postfix stands down without a live publication, so the wizard "needs Use Magic Device" and has no ranks: "Can't be used by this character" |
| Inventory right-click Use | `ItemEntity.GetBestAvailableUser` (same list check, then the best Use Magic Device user in the party), then `TryUseFromInventory` adds the touch delivery ability with the scroll as source item and asks `AbilityData.IsAvailable` | `MagicCircleCasterChecker` refuses every caster while the publication is absent; nothing reaches `RuleCastSpell`, so no Use Magic Device roll is ever made |
| Belt quick slot | the scroll's ability fact on the wielder, `MechanicActionBarSlotItem.IsNotAvailable` → `AbilityData.IsAvailable` | the same caster check; the slot is disabled |
| Prepared spell | the grouped spell's chosen variant | the same caster check: "Magic Circle spells are disabled in the current startup configuration." |

The trained rogue and the Oracle fail at the caster check too, which is why Use Magic Device did not help. The wizard's
book still showed the grouped spell because known spells persist; the session's own class list no longer offered it.

The guard has matched by name since Magic Circle first shipped (v0.0.134). The Magic Circle sources are identical in
v0.0.205 and v0.0.206.

## The change

The released guard stays as it is: any other mod's ability named like Magic Circle withdraws this mod's Magic Circle.
`MagicCircleFinalLiveReconciler` now passes over exactly two abilities, listed in `MagicCircleForeignContent`: the two
Waking Rune encounter abilities above, matched by identity and blueprint name together. With them present the mod logs
`[magic-circle][known-encounter-content.ignored]` once and Magic Circle stays published.

Two broader rules were tried during review and dropped. Deciding from spell lists, features or parent links whether a
player can learn an arbitrary named ability misclassified cases in both directions (a copied spell keeps its donor's
listed parent; a feature can grant a spell directly without any list; an encounter's feature can name a private list),
and the boss's spell is itself named by one blueprint, her AI cast action, so "nothing refers to it" does not describe
it either. No such inference is kept: a spell on any list, a choice of a grouped spell, a spell a feature grants
directly and an ability on an encounter's private list all keep the released outcome.

Consequence: if Waking Rune renames either blueprint, changes its identity or adds another ability named like Magic
Circle, or another mod has similar encounter content, the guard withdraws Magic Circle again until this list is
extended. Whether the guard should recognize non-player content in general is left as an owner decision.

Scroll blueprints, identities, vendor stock, scribing, list publication, the `IsInSpellList` postfix, the caster check
and module gating are untouched. [MAGIC-CIRCLE-SPELLS.md](MAGIC-CIRCLE-SPELLS.md) states the rule and now describes
grouped learning, scroll reading and scribing.

## Native evidence

Loader-compat sessions in the disposable game copy (Kingmaker 2.1.7b) on a byte copy of the owner's UMM 0.33.0
profile. Raw evidence stays under `runtime-evidence/loader-compat/` in the lab.

### The probe

`magicCircleScroll` (`tools/LoaderCompatHarness/MagicCircleScrollProbe.cs`) uses ordinary party members: the engine's
persistent-party unit, a character-creation doll, the level-up controller with real spell and skill choices. Nobody is
a cheater and nobody is handed an alignment child.

- **Inventory.** The reader is the inventory's character. The scroll's stash slot receives its own right-click
  (`ContextMenuData.OnPointerUp`). The buttons of the menu that opens are read as the menu built them, and Use (or Copy
  to Spellbook) receives a pointer click only when the menu shows that button enabled; otherwise nothing is clicked.
  The tooltip sentence is `UIUtilityTexts.GetCanDoText` for that character.
- **Belt.** The reader is selected with the selection event, the scroll goes into a quick slot, and the game fills the
  action bar's quick-items group. A closed group is opened only by a pointer click that its own active, interactable
  header button receives. The group's own active slot bound to that reader and scroll receives the pointer click, and
  the bearer is then clicked through `Game.SelectedAbilityHandler` while time runs. Nothing fills the group, opens it
  another way or clicks a slot model.
- **Verdicts.** Each case requires, as separate named checks: the inventory character or selected reader; the tooltip
  sentence; the offered action; the reader the game nominates; the item-sourced `RuleCastSpell` by that reader and its
  Use Magic Device check; the scroll's named circle on the intended bearer at caster level 5 with 3000 s left; one scroll
  spent; unchanged spell slots. The rules for refusals and for the belt controls are engine-free
  (`ScrollProbeVerdicts.cs`, domain tests `magic-circle.scroll-probe-*`): an absent Use or Copy counts only on a menu
  that opened; a refused belt slot must be shown disabled, receive the click and leave no ability selected. After the
  first scroll is copied the second scroll's slot is looked up again, and its menu counts only while that slot is
  bound to that scroll at the click and when the menu is read.
- **Existing actors.** Other units' brains are switched off for the run and nothing else: no command of theirs is
  interrupted. Every existing actor's active command slots and queue are read, apart, before the probe changes
  anything. An actor whose movement slot is free then receives two witness moves to where it stands, each entered as
  a queue entry by the engine's own queue insertion (`AddToQueue` would run it at once and clear the queue). The first
  stands for an existing queued action while the second is set up. Active slots and queue order are compared after
  each setup and after the brains are switched off (`ScrollProbeVerdicts.CommandsPreserved`). The witnesses are then
  withdrawn while the game is still paused, so they never run, and the actor's commands are compared exactly with
  intake at that paused boundary (`WitnessesWithdrawn`). After game time has resumed the only requirement is that no
  witness is held and none ever started (`WitnessesNeverRan`): the actor is then free to run commands of its own, and
  its commands and displacement are recorded, not judged. The control scroll is single-target (no area or
  communal spell). Around its cast every other actor's buffs are compared by instance, caster and absolute expiry
  (`BuffChanges`): a new buff from a probe character, or an earlier buff replaced, removed or re-timed, fails the
  control, and the retained party member must be exactly unchanged. What the scene's actors change by themselves is
  listed apart.
- **Cleanup.** `ReleaseMagicCircleScroll` runs from the probe's `Release`, however the step ends. It detaches the cast
  observer, ends each aura a probe character made and gives it the engine's own tick, removes effects the probe's
  characters left on surviving actors, and dismisses each companion through `Player.DismissCompanion` followed by the
  engine's destruction pass. That is the companions' only disposal: they are never entered in the probe's generic
  list of spawned units. It then removes the items, switches the brains back on, withdraws any witness command still
  held, and compares the party, remote, former-companion and cross-scene rosters with their intake identities.
  Surviving actors' buffs are read before any of this cleanup and again after it. The actors read are those of the
  run's intake and those of the snapshot taken before a control cast that was dispatched but whose own check never
  ran (`ActorsJudgedAtRelease`), so an actor that entered the scene after intake is judged against that snapshot; a
  surviving actor with a baseline that was not read is a fault of its own (`ReleaseIsolationFaults`). Each baseline
  is judged by recorded caster (`ReleaseBuffFaults`): an effect a probe character cast earlier is the probe's to
  remove and must be gone after cleanup; an effect from any other caster must still be there with its instance,
  caster and expiry. The buffs the probe's casts apply are registered before any cast is dispatched. The menu and
  the service window are closed before the pointer mode is cleared, and it is cleared on the engine's default
  pointer controller, because `Game.ClickEventsController` is null while the inventory is open. Any fault, including
  a change to an existing actor's effects that cannot be given back, goes to the release report that decides whether
  isolation was restored.

Launch conditions stand in for other mods (`MagicCircleConditions.cs`; not Waking Rune's code):

| Condition | Stand-in | Expected |
| --- | --- | --- |
| `foreignStoryCircleAbilities` | the two logged identities and blueprint names, ability type Spell, display name "Magic Circle against Good", on no spell list; the first is a copy of Protection from Good that keeps the donor's listed variant parent, the second keeps a native donor's spell-list components | stays published |
| `foreignClassListCircleSpell=WizardClass` | "Magic Circle against Evil" entered at level 3 of the Wizard class's list | withdrawn |
| `foreignClassListCircleSpell=BardClass` | the same on the Bard class's list, which carries none of our spells | withdrawn |
| `foreignFeatureListCircleSpell` | the same on a list no class book uses and a feature teaches from (a domain's list) | withdrawn |
| `foreignClassListCircleVariant=WizardClass` | a grouped spell "Warding Circles" on the Wizard list whose variants are named like Magic Circle; one variant has no parent link | withdrawn |
| `foreignDirectGrantCircleSpell` | "Magic Circle against Evil" on no spell list, granted by a general feat through the native `AddKnownSpell` component | withdrawn |
| `foreignPrivateListCircleAbility` | an ability named "Magic Circle against Law" on a spell list that no class book or feature names, beside a copy of the Wizard list's level-3 entries | withdrawn |

### Before: v0.0.206 source (`90947fde6`, candidate `mc-base`, package `01fef82b…e331`, DLL `2d20db0e…ccfc`)

| Session | Result |
| --- | --- |
| `20261210T054150Z-owner-0.33.0-magic-circle-scroll-named-story-abilities` | **FAIL, the report reproduced** (13 findings). The log holds the player's `duplicate.final-live` line, word for word, with the same two identities. Publication not live. Wizard: the Wizard list does not offer the grouped spell at level 5 (her book entry is then written as learned earlier); tooltip "Can't be used by this character"; her menu still shows Use enabled because the game nominates the trained rogue, and its click reaches no cast rule; her belt slot is shown disabled ("Magic Circle spells are disabled in the current startup configuration.") and its click starts nothing; her prepared variant is unavailable with the same reason. Rogue (5 ranks, +11): tooltip "Can be used with skill check.", Use shown and clicked, belt slot disabled; no cast rule and no Use Magic Device roll on either route. Fighter: refused as expected. Paladin: Evil and Chaos read "Can't be used by this character". Scribe: no copy button. The control scroll is read normally by the same wizard from inventory and belt. |
| `20261209T231557Z-…-magic-circle-scroll`, `20261209T231858Z-…-magic-circle-scroll-cotw`, `20261209T232536Z-…-magic-circle-scroll-owner-stack`, `20261209T233049Z-umm-0.31.1-magic-circle-scroll` | PASS with the first probe revision (`e32679bff`): without the other mod's abilities the released build reads the scrolls, alone, with Call of the Wild, with the owner's twelve shared mods, and on the UMM 0.31.1 profile. |

### After: product commit `6b80b5592` (candidate `mc-fix3`, package `d70b0b2f…f48f`, DLL `23a324a7…da4f`)

Product sources are unchanged between `6b80b5592` and the branch head; later commits change only the probe, its
verdict rules and their domain tests, the session definitions and records. Every session below, and the failing one above, ran the probe of
`35c9f0f42`.

| Session | Result |
| --- | --- |
| `20261210T051936Z-…-magic-circle-scroll-named-story-abilities` | PASS under the condition that fails above, all reader cases. Log: `known-encounter-content.ignored` with the two identities, no `duplicate.final-live`. |
| `20261210T052848Z-…-magic-circle-scroll-named-story-abilities-owner-stack` | PASS: the same condition with the owner's twelve shared mods (Call of the Wild among them), all reader cases and the required Oracle; `known-encounter-content.ignored`, no `duplicate.final-live`. The nearest available stand-in for the affected installation. |
| `20261210T051422Z-…-magic-circle-scroll` | PASS, all reader cases; the Oracle is not required and not loaded. |
| `20261210T052220Z-…-magic-circle-scroll-cotw` | PASS, all reader cases; the Oracle is required and reads Evil (inventory) and Chaos (belt). |
| `20261210T052546Z-…-magic-circle-scroll-owner-stack` | PASS with the owner's twelve shared mods, Oracle required. |
| `20261210T053248Z-…-magic-circle-scroll-competing-class-spell` | PASS: Wizard-list spell; `duplicate.final-live` names it, publication withdrawn, no list carries the grouped spell, the scroll's spell no longer counts as on the Wizard list. |
| `20261210T053416Z-…-magic-circle-scroll-competing-other-class-list` | PASS: Bard-list spell (no shared list with ours); the same withdrawal. |
| `20261210T053546Z-…-magic-circle-scroll-competing-feature-list` | PASS: spell on `StrengthDomainSpellList`, which no class book uses and `StrengthDomainProgression` teaches from; the same withdrawal. |
| `20261210T053715Z-…-magic-circle-scroll-competing-exposed-variant` | PASS: `duplicate.final-live` names the two variants exposed by the listed grouped spell (one without a parent link); the same withdrawal. |
| `20261210T053846Z-…-magic-circle-scroll-competing-direct-grant` | PASS: the spell is on no spell list and a general feat grants it through `AddKnownSpell`; `duplicate.final-live` names it; the same withdrawal. |
| `20261210T054018Z-…-magic-circle-scroll-competing-private-list` | PASS: the ability on an encounter's private list is not one of the two identities; `duplicate.final-live` names it; the same withdrawal from every list the product published to. The other mod's own list keeps its copy of the Wizard entries (one list, counted apart). |
| `20261210T051701Z-…-magic-circle-scroll-interrupted` | PASS: the script held a cast observer, 25 silenced brains, a party member and a scroll when the step timed out (the expected failure, isolation restored); the residue step found no observer, no silenced brain, no probe character in the scene or the cross-scene state, no scroll, no open inventory, no selected ability, and the party, remote, former-companion and cross-scene rosters equal to intake. |

In every session above, and in the failing one, the release report shows no fault and the four rosters equal to their
intake identities. Those sessions ran before the third review's probe corrections: their companions were disposed a
second time by the generic unit release after the engine had destroyed them, their witness move was run at once
rather than queued, and their buff comparison was by blueprint only. The four sessions below repeat the affected
cases on the corrected probe; the guard and casting results above are unaffected by those corrections.

### Corrected probe (`561c1ef1e`), same candidate

| Session | Result |
| --- | --- |
| `20261210T163311Z-…-magic-circle-scroll` | PASS, all reader cases, five companions. |
| `20261210T164010Z-…-magic-circle-scroll-named-story-abilities-owner-stack` | PASS, all reader cases and the required Oracle, six companions; `known-encounter-content.ignored`. |
| `20261210T163549Z-…-magic-circle-scroll-interrupted` | PASS: step timeout with one companion and a scroll held, then the residue step. |
| `20261210T163826Z-…-magic-circle-scroll-competing-class-spell` | PASS: withdrawal; the script ends at the guard. |

What these four record:

- **One disposal path.** The termination record's cleanup list holds the scroll release and no generic unit release
  (the earlier owner-stack run listed six). The release reports each companion dismissed and none in the generic
  list, no fault, and the four rosters equal to intake, after normal completion and after the timeout; the residue
  step finds the same.
- **Commands.** The witness actor (the scene's Linzi) had all four active slots free, the movement slot included, and
  an empty queue. After the first witness its queue held that move alone, after the second both in order, and after
  the brains were switched off the same two; its active slots stayed free and no other actor's commands changed.
  Both witnesses were then withdrawn while the game was still paused: active slots and queue as at intake, neither
  witness held. After half a second of game time the actor held the same, had moved 0.0 m, and neither witness had
  started. At release both read "withdrawn at setup before game time advanced; never ran".
- **Second scroll.** After the Good scroll was copied the Law scroll's slot was looked up again; it was bound to the
  Law scroll at the click and when the opened menu was read, and that menu held Equip, Use, Drop and Info and no copy
  entry.
- **Control cast.** The control's buffs were registered for release before the first dispatch (Protection from
  Spells' two buffs; Cloak of Winds' one). Compared by instance, caster and expiry, no other actor gained, lost or
  had re-timed any buff through the control cast, and the retained party member (the fixture's main character) kept
  its buffs exactly. Release read the surviving actors before cleanup and after it and found nothing of the probe's
  against intake; no control cast was pending.

Sessions `20261210T062428Z`, `20261210T062658Z`, `20261210T160117Z` and `20261210T160534Z` ran the previous probe
revision (`482747937`) and passed; there the witnesses stayed queued and ran when time resumed, which the fourth
review rejected.

### Fifth-review probe corrections (`6b2e484c6`), same candidate

The fifth review accepted the witness lifetime and left three points about the probe: release skipped a surviving
actor first seen in a pending control cast's snapshot; the check after game time resumed would reject an actor's own
movement; and removing an effect of an earlier probe cast was reported as a loss. The owner extended the review to
seven rounds for these, with the product change and the `mc-fix3` package unchanged. All five sessions below loaded
that package and the harness built from `6b2e484c6` (SHA-256 `ccaa9a23…daa3`).

| Session | Result |
| --- | --- |
| `20261210T182218Z-…-magic-circle-scroll-interrupted-control` | PASS: the step timed out with a control cast pending (the expected failure, isolation restored); the residue step's eight pending-control requirements hold. |
| `20261210T182530Z-…-magic-circle-scroll-interrupted` | PASS: step timeout with one companion and a scroll held, before any cast; then the residue step. |
| `20261210T182812Z-…-magic-circle-scroll` | PASS, all reader cases, five companions. |
| `20261210T183155Z-…-magic-circle-scroll-named-story-abilities-owner-stack` | PASS, all reader cases and the required Oracle, six companions; `known-encounter-content.ignored`. |
| `20261210T183707Z-…-magic-circle-scroll-competing-class-spell` | PASS: withdrawal; the script ends at the guard. |

What these record:

- **Interrupted with a control cast pending** (`magic-circle-scroll-interrupted-control`, new). Before the click the
  script spawned an ally that was not in the run's intake, gave it an effect of its own of a blueprint the control
  applies (`ProtectionFromSpellsBuffSpell`, itself as caster), and put the circle's recipient buff with the probe's
  fighter as caster on that ally and on the retained party member. The wizard then read the Scroll of Protection from
  Spells from her inventory: Use clicked, one item-sourced cast rule, both of its buffs on her, 27 actors in the
  snapshot, its own check not run. The step's timeout ended the script there. Release ran with the control pending,
  read 27 actors before cleanup and judged the 26 that survive (the fighter is the probe's own), among them the late
  ally, which has no intake baseline. It found the two earlier probe effects before cleanup, removed them, reported
  no fault, and left the four rosters equal to intake. The residue step requires each of these from what the hold and
  the release recorded, so a step that times out before the control is dispatched fails the session. It also found
  no observer, silenced brain, probe character, scroll, open inventory or selected ability.
- **Two release defects this state exposed.** The first attempts of that session failed on the release path itself,
  which the earlier interruption session never reached because it times out before any window is opened.
  `20261210T181439Z` (probe `91ae2e821`): the buff judgement reported nothing, but clearing the pointer mode threw a
  `NullReferenceException`; with the inventory open the game is in its full-screen mode and
  `Game.ClickEventsController` is null. Release now closes the menu and the window first and clears the mode on
  `Game.DefaultPointerController`. `20261210T181827Z` (probe `12ffd74fe`): release reported no fault, and the residue
  step then read the inventory page while the window's closing animation was still running. Release now fails if the
  service window is still shown after it was told to close, and the residue step reads the page once that animation
  has ended (0.43 s here) or after five seconds at most.
- **Ownership in the full sessions.** At the end of both reader sessions the retained party member carried Aura of
  Courage from the probe's paladin. Release saw it before cleanup, removed it and reported no fault against intake.
- **Commands.** As in the previous four sessions the witness actor had free slots and an empty queue at intake, both
  witnesses were withdrawn while paused with slots and queue as at intake, and after half a second of game time
  neither was held or had started. The actor had no command of its own, so its slots stayed free and it moved 0.0 m;
  those two observations are no longer part of the verdict.

### Sixth-review fixture correction (`454b0bb5d`), same candidate

The sixth review verified the three corrections above and found a defect in the new fixture. Its late ally was
disposed by the probe's generic unit release, and in Kingmaker 2.1.7b a unit that is only disposed loses its view but
stays in its scene and in the unit registry. One frame after the companions were dismissed, the party's
companion-removed callbacks called the engine's select-all, which reads the view of every directly controllable unit
in the registry, and it threw twice (`SelectionManager.MultiSelect`, player log of `20261210T182218Z`). The residue
step looked for probe units by their custom name and the ally had none.

The late ally now has one cleanup owner, the scroll script's release, from the moment it is spawned, and is never
entered in the generic list. After the buff comparison release destroys it and runs the engine's destruction pass
(or, if it is still in the creation queue, takes it out of the queue and disposes it), then requires that its
identity is registered nowhere: not in the unit registry, the area's scene entities, the cross-scene state or the
creation queue. The ally is named "Scroll Late Ally", so the residue step's scan sees it too. The residue step of
both interruption sessions now also requires that no controllable unit is registered without a view and that the
engine's select-all completes.

| Session (harness SHA-256 `e2138854…0591`) | Result |
| --- | --- |
| `20261210T195028Z-…-magic-circle-scroll-interrupted-control` | PASS: timeout with the control cast pending; ten pending-control requirements hold. |
| `20261210T195347Z-…-magic-circle-scroll-interrupted` | PASS: timeout before any cast, then the residue step. |
| `20261210T195616Z-…-magic-circle-scroll` | PASS, all reader cases, five companions. |

In `20261210T195028Z` the ally `18864c75-…-4b2b` was in the unit registry and the area's scene entities when the
snapshot was taken, carried its own Protection from Spells buff and the earlier probe effect, and was not in the
intake. Release ran with the control pending, judged it among 26 surviving actors, reported no fault, then removed it
through `UnitEntityData.Destroy` and the destruction pass and found the same identity registered nowhere. The residue
step found it registered nowhere, no controllable unit without a view, select-all completed with the main character
selected, and the rosters equal to intake. The player logs of all three sessions hold no `SelectionManager.MultiSelect`
exception; each ended with the transaction completed and the owner's files verified.

The same review's optional note (R6-F2) is not taken up: the residue step accepts the hold as dispatched when Use was
clicked and the reader gained a buff of her own, without matching the recorded cast rule's source item and the
control's buff. The recorded runs hold that rule and both buffs. Tightening it is left to the owner's prioritisation.

Cases in the passing reader sessions:

- **Wizard** (Human, neutral good, Intelligence 25, Wizard 5, no Use Magic Device ranks; the grouped spell chosen at
  level 5 from the Wizard list; no alignment child known). Prepared cast against Evil on a willing ally from one
  level-3 slot: circle at her caster level. Evil scroll from the inventory: tooltip "Can be used by this character.",
  the menu shows Use enabled, she is the nominated reader, the item-sourced cast is hers with no Use Magic Device roll,
  Magic Circle against Evil on her at caster level 5 with 3000 s left, one scroll spent, spell slots unchanged. Evil
  scroll from the belt onto the fighter: the group shows her slot enabled, its click starts target selection, the same
  outcome on the fighter. Good (inventory), Law (belt) and Chaos (inventory) likewise, each with its own named circle.
- **Rogue** (Rogue 5, Charisma 16, 5 ranks, +11; no spellbook), the Evil scroll from inventory and belt. Tooltip "Can be
  used with skill check." Each use rolls Use Magic Device against DC 23. A failed roll creates no circle and keeps the
  scroll; the probe repeats until a roll passes, then requires the circle at caster level 5 for 3000 s and one scroll
  spent. The rolls of each session are in its evidence.
- **Fighter**, the negative control (no list, no ranks, no other qualified reader in the party at that point): tooltip
  "Can't be used by this character", the menu shows no Use and nothing is clicked, the belt slot is shown disabled and
  its click starts nothing, nothing is spent.
- **Oracle** (Call of the Wild, Oracle 5, no ranks; required in the two sessions that stage that mod): Evil from the
  inventory and Chaos from the belt through the Oracle list, no roll.
- **Scribing**: a second wizard's menu shows "Copy to Spellbook (her name)"; its click adds the grouped spell, no
  alignment child, for one scroll; a Law scroll's menu then shows no copy button.
- **Paladin** (lawful good, no ranks): Evil and Chaos tooltips "Can be used by this character.", Good and Law "Can't be
  used by this character"; Chaos is read from the inventory through the Paladin list; Good on the belt is shown
  disabled ("Not in spell list").
- **Control**: a single-target wizard-list touch scroll that is not ours and leaves a buff, read by the same wizard
  from inventory and belt: the game's Scroll of Protection from Spells, or Call of the Wild's Scroll of Cloak of Winds
  where that mod is staged.

## Checks

| Check | Result |
| --- | --- |
| `scripts/Invoke-KmgGate.ps1 -Filter 'magic-circle'` and `-Filter 'loader-compat-probe'` | PASS: 22 Magic Circle tests (three `magic-circle.foreign-*`, eleven `magic-circle.scroll-probe-*`) and 6 probe-lifecycle tests; the developer report cites the runs on the submitted commit |
| `Build-Local -DevelopmentPurpose mc-fix3 -DevelopmentTestFilter 'magic-circle;ledger;manifest'` at `6b80b5592` | PASS, 53 tests, strict package validation of the development candidate |
| Native sessions | as listed above; every completed session ended with the game copy's transaction completed and the owner's files verified |

Earlier sessions of this branch (earlier probe revisions and the two broader forms of the guard, candidates `mc-fix1`
at `333780184` and `mc-fix2` at `3dc645d58`) are superseded by the tables above and remain in the lab's evidence, as do this round's runs on earlier probe
revisions: three failed on probe defects that the runs themselves exposed (a control scroll that leaves no buff, an
ended aura left in the cross-scene state, and the other mod's own list copy counted as ours) and the rest passed. One
session start was refused at the
runner's preflight because another lab's Kingmaker process was running; nothing was acquired. One launch of the
owner-stack session on the unchanged build ended after 15 s when the game could not load `steam_api64.dll`; its rerun
passed.

## Limits and what is not verified

- Waking Rune itself is not installed in the game copy. The reproduction uses stand-ins with the logged identities and
  the shape its developer session described. The player's save was not loaded.
- The probe sends the right-click to the slot's menu component and pointer clicks to the menu buttons, the group header
  and the action-bar slot through Unity's event system; it does not move the mouse or hit-test the screen. The click
  on the bearer goes to the selected-ability click handler with the bearer's view. The tooltip sentence is read from
  the function the tooltip uses, not from a rendered tooltip. The prepared cast selects the variant directly rather
  than through the action bar's variant fly-out. The controller (console) inventory is not exercised.
- All loadable fixtures sit in the prologue throne room (out of combat, not the capital), not an outdoor adventuring
  area.
- The exception covers two identities of one version line of one mod. It does nothing for other encounter content
  named like Magic Circle; such content still withdraws Magic Circle (the released behavior).
- Module-OFF behavior, saved vendor stock and scroll identities are unchanged by construction (the change is confined
  to the first-update guard) and were not rerun natively. The product's `disposable-magic-circle-*` working-save
  scenarios were not rerun; they need copies of the owner's automation saves.
- The report's wizard learned the grouped spell before the other mod's abilities were present. After the repair her
  book entry, her prepared spell and the scrolls work again without any save change; the probe's carried-over book
  entry on the unrepaired build indicates this but does not prove it for her save.
- The Shield Other and Word of Recall reconcilers have similar name-based duplicate checks (they also read
  descriptions). The player's log shows no such line for them, and they are not changed here.
- With a genuinely competing player spell, this mod's scrolls remain visible and inert with the generic native
  tooltip. That presentation is unchanged.
- That a cleanup fault stops the launch is the harness's existing release contract (`loader-compat-probe.*` domain
  tests); the interruption session shows the release path itself, not an induced cleanup fault. The verdict rules for
  an unopened menu and an unreachable belt header are shown by domain tests, not by an induced native failure.
- The witness commands are the probe's own addition to one existing actor: two moves to where it already stands,
  withdrawn before game time advances. No actor of the fixture had a queued command of its own at intake, so the
  existing queued action that survives a witness setup is the first witness, and an actor's own move starting or
  finishing after time resumes is shown by a domain test (`magic-circle.scroll-probe-resumed-own-move`), not
  natively. That a setup which clears a queue, a witness left queued behind an actor's own move, a replaced or
  re-timed buff (also after an interrupted control cast) or a rebound stash widget fails is shown by domain tests of
  the rules the probe calls, not induced natively.
- In the pending-control session the earlier probe effect is the circle's recipient buff applied directly with the
  probe's fighter as its caster, not left behind by a cast, and the late ally is a copy of the default player
  character spawned into the area. The control cast touches only its reader, so nothing replaces or
  re-times the late ally's own effect natively. That a replacement, an extension, a lost ally-owned original, a
  probe effect left after cleanup or an unread surviving actor fails is shown by domain tests of the rules release
  calls (`magic-circle.scroll-probe-release-late-actor`, `-release-ownership`).
- The late ally's teardown has two paths. The recorded run took the one for an ally already in the scene (destroyed,
  then the engine's destruction pass). The other, for an ally still waiting in the creation queue when the script
  ends, uses the harness's existing helper and was not exercised natively.
- A circle's recipients and aura on actors that outlive the probe are removed at release; the scene's actors were not
  compared for anything but commands and buffs.
