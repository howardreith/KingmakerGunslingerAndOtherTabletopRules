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
mod's developer session describes them as the boss's own spell (display name "Magic Circle against Good") and a legacy
placeholder that can never be cast; neither is entered on any spell list and no player character can learn either.

With the publication withdrawn, every reported symptom follows from two checks:

| Player control | Identity the game inspects | Decision that fails |
| --- | --- | --- |
| Inventory tooltip | the scroll's ability (the alignment child), `UIUtilityItem.IsItemAbilityInSpellListOfUnit` → `BlueprintAbility.IsInSpellListOfUnit` → `IsInSpellList` for each class book's list | the list no longer holds the grouped spell and the mod's `IsInSpellList` postfix stands down without a live publication, so the wizard "needs Use Magic Device" and has no ranks: "Can't be used by this character" |
| Inventory right-click Use | `ItemEntity.GetBestAvailableUser` (same list check), then `TryUseFromInventory` adds the touch delivery ability with the scroll as source item and asks `AbilityData.IsAvailable` | `MagicCircleCasterChecker` refuses every caster while the publication is absent; nothing reaches `RuleCastSpell`, so no Use Magic Device roll is ever made |
| Belt quick slot | the scroll's ability fact on the wielder, `MechanicActionBarSlotItem.IsNotAvailable` → `AbilityData.IsAvailable` | the same caster check; the slot is disabled |
| Prepared spell | the grouped spell's chosen variant | the same caster check: "Magic Circle spells are disabled in the current startup configuration." |

The trained rogue and the Oracle fail at the caster check too, which is why Use Magic Device did not help. The wizard's
book still showed the grouped spell because known spells persist; the session's own class list no longer offered it.

The guard has matched by name since Magic Circle first shipped (v0.0.134). The Magic Circle sources are identical in
v0.0.205 and v0.0.206.

## The change

`MagicCircleFinalLiveReconciler` now treats a named ability of another mod as a duplicate only where a player would be
offered both: the ability is an entry, a variant of an entry, or the child of a variant parent on a class spell list
that carries one of this mod's grouped spells. The check runs before and after the optional class lists are reconciled.
`MagicCircleForeignContent` holds the rule as engine-free code. Spell-list components on the foreign ability are not
consulted, because a copy of a native spell keeps its donor's components without being entered on any list.

Named abilities that are offered nowhere are logged once as `[magic-circle][foreign-named.not-competing]` and Magic
Circle stays published. A competing class-list spell still produces `duplicate.final-live` and the same withdrawal as
before. Scroll blueprints, identities, vendor stock, scribing, list publication, the `IsInSpellList` postfix, the caster
check and module gating are untouched. [MAGIC-CIRCLE-SPELLS.md](MAGIC-CIRCLE-SPELLS.md) now states the rule.

## Native evidence

Loader-compat sessions in the disposable game copy (Kingmaker 2.1.7b) on a byte copy of the owner's UMM 0.33.0
profile unless noted. Raw evidence stays under `runtime-evidence/loader-compat/` in the lab.

The probe `magicCircleScroll` (`tools/LoaderCompatHarness/MagicCircleScrollProbe.cs`) uses ordinary party members: the
engine's persistent-party unit, a character-creation doll, the level-up controller with real spell and skill choices.
Nobody is a cheater and nobody is handed an alignment child. It reads the inventory tooltip sentence
(`UIUtilityTexts.GetCanDoText` for the inventory's character), evaluates the stash slot's right-click menu through the
menu's own entries and conditions and invokes the "Use" entry's own callback, and for the belt puts the scroll in the
reader's quick slot, clicks the action bar's quick-items group slot and clicks the bearer with the selected ability
while time runs. Every `RuleCastSpell` is recorded with its Use Magic Device check.

Two launch conditions stand in for other mods (`MagicCircleConditions.cs`): `foreignStoryCircleAbilities` registers the
two logged identities with their names, ability type Spell and display name "Magic Circle against Good", on no spell
list; `foreignClassListCircleSpell` enters a "Magic Circle against Evil" at level 3 of the native Wizard list. They are
stand-ins, not Waking Rune's code. Unlike the originals the story stand-ins keep a native donor's spell-list
components, which is the stricter case.

### Before: v0.0.206 source (`90947fde6`, candidate `mc-base`, package `01fef82b…e331`, DLL `2d20db0e…ccfc`)

| Session | Result |
| --- | --- |
| `20261209T231557Z-owner-0.33.0-magic-circle-scroll` | PASS. Without the other mod's abilities the released build works: wizard, rogue and fighter cases as expected. |
| `20261209T231858Z-…-magic-circle-scroll-cotw` | PASS, with Call of the Wild; the Oracle reads through its own list. |
| `20261209T232536Z-…-magic-circle-scroll-owner-stack` | PASS, with the owner's twelve shared mods. The first attempt (`20261209T232403Z`) ended after 15 s when the game could not load `steam_api64.dll`; it produced no harness result and is kept as a failed launch. |
| `20261209T233049Z-umm-0.31.1-magic-circle-scroll` | PASS on the UMM 0.31.1 profile. |
| `20261210T002836Z-…-magic-circle-scroll-named-story-abilities` (final probe, `dc9f9c612`) | **FAIL, the report reproduced** (13 findings; an earlier probe revision failed the same way in `20261209T233942Z`). The log holds the player's `duplicate.final-live` line with the same two identities. Publication not live. Wizard: the Wizard list does not offer the grouped spell at level 5; tooltip "Can't be used by this character"; belt slot disabled with "Magic Circle spells are disabled in the current startup configuration."; prepared variant unavailable with the same reason; inventory Use changes nothing. Rogue (5 ranks, +11): tooltip "Can be used with skill check.", Use is offered, and both routes end before any cast rule: no Use Magic Device roll. The native control scroll (Protection from Arrows, Communal) is read normally by the same wizard from inventory and belt. The paladin's Evil and Chaos scrolls read "Can't be used by this character" and Copy to Spellbook is not offered. |

The four PASS rows ran earlier revisions of the probe (commits `e32679bff` to `333780184`).

### After: product commit `333780184` (candidate `mc-fix1`, package `fb15a7a4…af85`, DLL `20cf3ee2…5465`)

Product and test sources are unchanged between `333780184` and the branch head.

| Session | Probe commit | Result |
| --- | --- | --- |
| `20261210T002541Z-…-magic-circle-scroll-named-story-abilities` | `dc9f9c612` | PASS under the same condition that fails above, all cases below; the log holds `foreign-named.not-competing` with the two identities and no `duplicate.final-live`. (`20261209T235855Z` passed with the earlier probe.) |
| `20261210T001324Z-…-magic-circle-scroll` | `dc9f9c612` | PASS, all cases below. |
| `20261210T001555Z-…-magic-circle-scroll-cotw` | `dc9f9c612` | PASS, all cases below plus the Oracle. |
| `20261210T000842Z-…-magic-circle-scroll-competing-class-spell` | `333780184` | PASS: `duplicate.final-live` logged, publication withdrawn, no spell list carries the grouped spell, the scroll's spell no longer counts as on the Wizard list. |
| `20261210T001020Z-…-magic-circle-scroll-owner-stack` | `333780184` | PASS with the owner's twelve shared mods (wizard, rogue, fighter, Oracle). |

Cases in the passing sessions:

- **Wizard** (Human, neutral good, Intelligence 25, Wizard 5, no Use Magic Device ranks; the grouped spell chosen at
  level 5 from the Wizard list; no alignment child known). Prepared cast against Evil on a willing ally from one
  level-3 slot: circle at her caster level. Evil scroll from the inventory: tooltip "Can be used by this character.",
  Use offered, she is the reader, no Use Magic Device roll, Magic Circle against Evil on her at caster level 5 with
  3000 s left, one scroll spent, spell slots unchanged. Evil scroll from the belt onto the fighter: the same outcome on
  the fighter. Good (inventory), Law (belt) and Chaos (inventory) likewise, each with its own named circle.
- **Rogue** (Rogue 5, Charisma 16, 5 ranks, +11; no spellbook). Tooltip "Can be used with skill check." Each use rolls
  Use Magic Device against DC 23. A failed roll creates no circle and keeps the scroll; the probe repeats until a roll
  passes, then requires the circle at caster level 5 for 3000 s and one scroll spent. In `20261210T001324Z` the Law
  scroll from the inventory and the Evil scroll from the belt were both read this way.
- **Fighter**, the negative control (no list, no ranks, no other qualified reader in the party at that point): tooltip
  "Can't be used by this character", Use not offered, belt slot disabled, nothing spent.
- **Oracle** (Call of the Wild, Oracle 5, no ranks): Evil from the inventory and Chaos from the belt through the Oracle
  list, no roll.
- **Scribing**: a second wizard's "Copy to Spellbook" entry on a Good scroll adds the grouped spell, no alignment
  child, for one scroll; a Law scroll then offers no copy.
- **Paladin** (lawful good, no ranks): Evil and Chaos tooltips "Can be used by this character.", Good and Law "Can't be
  used by this character"; Chaos is read from the inventory through the Paladin list; Good on the belt is disabled
  ("Not in spell list").

## Checks

| Check | Result |
| --- | --- |
| `scripts/Invoke-KmgGate.ps1 -Filter 'magic-circle'` | PASS, 12 tests including the four `magic-circle.foreign-*` cases |
| `Build-Local -DevelopmentPurpose mc-fix1 -DevelopmentTestFilter 'magic-circle;ledger;manifest'` at `333780184` | PASS, 50 tests, strict package validation of the development candidate |
| Native sessions | as listed above; every completed session ended with the game copy's transaction completed and the owner's files verified |

One further session start was refused at the runner's preflight because another lab's Kingmaker process was running;
nothing was acquired and nothing needed restoring.

## Limits and what is not verified

- Waking Rune itself is not installed in the game copy. The reproduction uses stand-ins with the logged identities and
  the shape its developer session described. The player's save was not loaded.
- The probe drives the desktop controls through their own objects and callbacks (menu entries and conditions, the
  action bar slot, the selected-ability click). It does not move the mouse, and it reads the tooltip sentence from the
  function the tooltip uses rather than from a rendered tooltip. In the automated window the quick-items group is
  refilled by the probe with the game's own refill call before its slot is clicked (recorded per case). The controller
  (console) inventory is not exercised.
- All loadable fixtures sit in the prologue throne room (out of combat, not the capital), not an outdoor adventuring
  area.
- Module-OFF behavior, saved vendor stock and scroll identities are unchanged by construction (the change is confined
  to the first-update guard) and were not rerun natively. The product's `disposable-magic-circle-*` working-save
  scenarios were not rerun; they need copies of the owner's automation saves.
- A wizard who learned the grouped spell while the guard was tripping every session cannot exist; the report's wizard
  learned it before the other mod's abilities were present. After the repair her book entry, her prepared spell and
  the scrolls work again without any save change, as the probe's carried-over book entry indicates but does not prove
  for her save.
- The Shield Other and Word of Recall reconcilers have similar name-based duplicate checks (they also read
  descriptions). The player's log shows no such line for them, and they are not changed here.
- With a genuinely competing class-list spell, this mod's scrolls remain visible and inert with the generic native
  tooltip. That presentation is unchanged.
