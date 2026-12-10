# Magic Circle scroll activation repair

Status: **development checkpoint for review; not merged, not released.** Branch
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

A named ability of another mod is now a duplicate only when a player character can learn it: a spell list that players
use offers it, as an entry or as a variant that an entry exposes (`MagicCircleForeignContent.Competing`, engine-free).
`MagicCircleFinalLiveReconciler.PlayerSpellLists` gathers those lists from the final library: the spellbook lists of
the selectable classes (`ProgressionRoot.CharacterClasses`) and of their archetypes' replacement books, and every spell
list or spellbook that a feature blueprint or one of its components names (domains, specialist and replacement books,
spell selections, other mods' feature components).

Three things are deliberately not evidence:

- the name alone (the reported case);
- the ability's own variant-parent link: a copy of a native spell keeps its donor's parent, and that parent, which the
  class lists do offer, does not expose the copy;
- spell-list components on the ability, which a copy inherits without being entered on any list.

Whether a list also carries this mod's spells is not consulted. A list that no class book and no feature names, such as
an encounter's private list, does not count. A player spell on any list players use counts, with or without ours
beside it, as in the released guard.

Named abilities that no such list offers are logged once as `[magic-circle][foreign-named.not-competing]` and do not
affect Magic Circle. A competing player spell still produces `duplicate.final-live` and the same withdrawal as before.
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
- **Belt.** The reader is selected with the selection event, the scroll goes into a quick slot, the action bar's
  quick-items group is opened by a pointer click on its header, and the group's own active slot bound to that reader and
  scroll receives the pointer click. The bearer is then clicked through `Game.SelectedAbilityHandler` while time runs.
  Nothing fills the group or clicks a slot model: a group that does not show the slot, or a click that starts no target
  selection, fails the case.
- **Verdicts.** Each case requires, as separate named checks: the inventory character or selected reader; the tooltip
  sentence; the offered action; the reader the game nominates; the item-sourced `RuleCastSpell` by that reader and its
  Use Magic Device check; the scroll's named circle on the intended bearer at caster level 5 with 3000 s left; one scroll
  spent; unchanged spell slots. A refusal requires no offered action, no click (inventory) or a disabled slot whose
  click starts nothing (belt), no cast rule and nothing spent.
- **Cleanup.** Cast observer, party members, items, silenced brains and the opened group are released by
  `ReleaseMagicCircleScroll` from the probe's `Release`, however the step ends; a fault there is reported to the release
  report that decides whether isolation was restored.

Launch conditions stand in for other mods (`MagicCircleConditions.cs`; not Waking Rune's code):

| Condition | Stand-in | Expected |
| --- | --- | --- |
| `foreignStoryCircleAbilities` | the two logged identities, ability type Spell, display name "Magic Circle against Good", on no spell list; the first is a copy of Protection from Good that keeps the donor's listed variant parent (which does not expose it), the second keeps a native donor's spell-list components | stays published |
| `foreignPrivateListCircleAbility` | a spell list named by no class book or feature, holding a copy of the Wizard list's level-3 entries (our grouped spell among them) and an ability named "Magic Circle against Law" | stays published |
| `foreignClassListCircleSpell=WizardClass` | "Magic Circle against Evil" entered at level 3 of the Wizard class's list | withdrawn |
| `foreignClassListCircleSpell=BardClass` | the same on the Bard class's list, which carries none of our spells | withdrawn |
| `foreignFeatureListCircleSpell` | the same on a list no class book uses and a feature teaches from (a domain's list) | withdrawn |
| `foreignClassListCircleVariant=WizardClass` | a grouped spell "Warding Circles" on the Wizard list whose variants are named like Magic Circle; one variant has no parent link | withdrawn |

### Before: v0.0.206 source (`90947fde6`, candidate `mc-base`, package `01fef82b…e331`, DLL `2d20db0e…ccfc`)

| Session | Result |
| --- | --- |
| `20261210T020753Z-owner-0.33.0-magic-circle-scroll-named-story-abilities` | **FAIL, the report reproduced** (13 findings). The log holds the player's `duplicate.final-live` line with the same two identities (and the private-list stand-in). Publication not live. Wizard: the Wizard list does not offer the grouped spell at level 5 (her book entry is then written as learned earlier); tooltip "Can't be used by this character"; her menu still shows Use enabled because the game nominates the trained rogue, and its click reaches no cast rule; her belt slot is shown disabled ("Magic Circle spells are disabled in the current startup configuration.") and its click starts nothing; her prepared variant is unavailable with the same reason. Rogue (5 ranks, +11): tooltip "Can be used with skill check.", Use shown and clicked, belt slot disabled; no cast rule and no Use Magic Device roll on either route. Fighter: refused as expected. Paladin: Evil and Chaos read "Can't be used by this character". Scribe: no copy button. The native control scroll is read normally by the same wizard from inventory and belt. |
| `20261209T231557Z-…-magic-circle-scroll`, `20261209T231858Z-…-magic-circle-scroll-cotw`, `20261209T232536Z-…-magic-circle-scroll-owner-stack`, `20261209T233049Z-umm-0.31.1-magic-circle-scroll` | PASS with the first probe revision (`e32679bff`): without the other mod's abilities the released build reads the scrolls, alone, with Call of the Wild, with the owner's twelve shared mods, and on the UMM 0.31.1 profile. |

### After: product commit `3dc645d58` (candidate `mc-fix2`, package `677b3787…f03b`, DLL `3ff7342c…f0d5`)

Product, test and harness sources are unchanged between `3dc645d58` and the branch head. All sessions ran the probe
of that commit.

| Session | Result |
| --- | --- |
| `20261210T014514Z-…-magic-circle-scroll-named-story-abilities` | PASS under the conditions that fail above (story abilities and private list), all reader cases. Log: `foreign-named.not-competing` with the three identities, no `duplicate.final-live`. The copy's parent, Protection from Alignment, is held by 11 spell lists and does not expose it. |
| `20261210T021854Z-…-magic-circle-scroll-named-story-abilities-owner-stack` | PASS: the same conditions with the owner's twelve shared mods (Call of the Wild among them), all reader cases and the required Oracle; `foreign-named.not-competing`, no `duplicate.final-live`. The nearest available stand-in for the affected installation. |
| `20261210T014830Z-…-magic-circle-scroll` | PASS, all reader cases; the Oracle is not required and not loaded. |
| `20261210T015126Z-…-magic-circle-scroll-cotw` | PASS, all reader cases; the Oracle is required and reads Evil (inventory) and Chaos (belt). |
| `20261210T020514Z-…-magic-circle-scroll-owner-stack` | PASS with the owner's twelve shared mods, Oracle required. |
| `20261210T015551Z-…-magic-circle-scroll-competing-class-spell` | PASS: Wizard-list competitor; `duplicate.final-live` names it, publication withdrawn, no list carries the grouped spell, the scroll's spell no longer counts as on the Wizard list. |
| `20261210T015743Z-…-magic-circle-scroll-competing-other-class-list` | PASS: Bard-list competitor (no shared list with ours); the same withdrawal. |
| `20261210T015924Z-…-magic-circle-scroll-competing-feature-list` | PASS: competitor on `StrengthDomainSpellList`, which no class book uses and `StrengthDomainProgression` teaches from; the same withdrawal. |
| `20261210T020106Z-…-magic-circle-scroll-competing-exposed-variant` | PASS: `duplicate.final-live` names the two variants exposed by the listed grouped spell (one without a parent link); the same withdrawal. |
| `20261210T020242Z-…-magic-circle-scroll-interrupted` | PASS: the script held a cast observer, 25 silenced brains, a party member and a scroll when the step timed out (the expected failure, isolation restored); the residue step found no observer, no silenced brain, no probe party member or scroll, no open inventory, no selected ability. |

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
- **Native control**: Scroll of Protection from Arrows, Communal, read by the same wizard from inventory and belt.

## Checks

| Check | Result |
| --- | --- |
| `scripts/Invoke-KmgGate.ps1 -Filter 'magic-circle'` and `-Filter 'loader-compat-probe'` | PASS: 13 Magic Circle tests (five `magic-circle.foreign-*`) and 6 probe-lifecycle tests; the developer report cites the runs on the submitted commit |
| `Build-Local -DevelopmentPurpose mc-fix2 -DevelopmentTestFilter 'magic-circle;ledger;manifest'` at `3dc645d58` | PASS, 51 tests, strict package validation of the development candidate |
| Native sessions | as listed above; every completed session ended with the game copy's transaction completed and the owner's files verified |

Earlier sessions of this branch (first probe revisions and the first form of the guard, candidate `mc-fix1` at
`333780184`) are superseded by the tables above and remain in the lab's evidence. One session start was refused at the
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
- Which lists players use is decided from class books and from what feature blueprints name. A feature that only an
  encounter character holds still makes its list count, so such a list would still withdraw Magic Circle (the released
  behavior). A list that only abilities, buffs or items name does not count.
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
  tests); the interruption session shows the release path itself, not an induced cleanup fault.
