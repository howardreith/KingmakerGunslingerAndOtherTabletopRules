# Black Tentacles · implementation decisions

Working record for the [mission](BLACK-TENTACLES-MISSION.md) and its owner amendments. The playtest decisions below
supersede the earlier real-time default, airborne exclusion and treatment of ridden mounts.
Each decision names its basis: **source** (decompiled 2.1.7b), **domain** (repository tests), **native** (observed in the
game) or **owner choice**. What the game showed is in [BLACK-TENTACLES-ACCEPTANCE.md](BLACK-TENTACLES-ACCEPTANCE.md), including the [mounted follow-up](BLACK-TENTACLES-ACCEPTANCE.md#mounted-combat-compatibility).

| Context | Observed value |
|---|---|
| Branch, PR, base | `codex/black-tentacles`, draft PR #301, merge base 54e396dac (v0.0.215), target `master` at 76f508d95 when reopened |
| Review | Enrollment `kmg-codex-black-tentacles-20261217221020-1171`, plan `black-tentacles`. `phase-0-1` passed in round 5; now `final` |
| Game and loader | Kingmaker 2.1.7b, pinned UMM 0.31.1 with Harmony12 1.2.0.1 references |
| Collisions | No symbol, key or file for this spell at the base commit; the review workflow guide mentions the mission. No competing spell in the sixteen installed mods (search scope below). No earlier branch, PR or enrollment for this spell. The GUIDs were checked against all 8,013 ledger rows; registration refuses a GUID already in the library |
| Ledger | Ten rows appended after row 8,013: Spell, Area, Held, Terrain, BreakFree, KeepStruggling.Buff, KeepStruggling, Dismiss, Control, Scroll |

## Where each part lives

| File in `Spells/BlackTentacles/` | Responsibility |
|---|---|
| `BlackTentaclesRules.cs` | Arithmetic, the escape choice and identity of a paired activation. No engine types |
| `MountedEscape.cs` | Optional Mounted Combat binding, automatic attack priority and admission of the mount's own escape |
| `TentacleField.cs` | One cast's whole saved state, read and written through a string-to-integer store |
| `TentacleEncounter.cs` | The one pass that schedules, governs and resolves every field. No engine types |
| `BlackTentaclesRuntime.cs` | Native adapter, the per-frame pass and its clock patches |
| `BlackTentaclesControl.cs` | Concentration, hands, escapes without a click, enemies, dismissal |
| `BlackTentaclesAccess.cs` | The startup gate, spell lists, scroll, supplier stock, another mod's version |
| `BlackTentaclesGround.cs`, `BlackTentaclesRuntime.cs` | Storeys, walls, floors and terrain immunity |
| `BlackTentaclesPresence.cs` | The field's edge, the aimed dismissal's mark and time, the two sounds |
| `BlackTentaclesComponents.cs`, `BlackTentaclesBlueprints.cs`, `BlackTentaclesModule.cs` | Cast, restraint, Escape Grapple, blueprints and late registration |
| `TentaclePose.cs`, `TentacleMeshBuilder.cs`, `BlackTentaclesView.cs` | Original motion, mesh and view. They read rules state only |

## Findings and decisions

### Area and lifetime

- **Owner (source).** `EntityDataBase.FreeformData` is a serialized `Dictionary<string, int>` on every native entity, including
  `AreaEffectEntityData`. The field keeps its caster level, cast time, deadline, next due time, round, die, residents and hold
  generations there. An empty area, a dead caster or a missing view cannot lose them. No new save type, registry or victim-owned
  timer is needed. Native fields already keep position, duration, context and the caster reference.
- **Engine ending (source).** `EndEffectIfNecessary` ends a spell area when its caster is finally dead or gone. A prefix skips
  it for this exact blueprint only, as Magic Circle does. The deadline and an explicit end still apply.
- **Expiry (source, domain).** The engine ends an area only when time is strictly past its duration. The encounter ends the
  field when time reaches the deadline, before it opens a round or accepts an entry.

### One pass after all areas

- **Seam (source).** `AreaEffectsController.Tick` updates each area in turn. A postfix on that method runs the encounter once,
  after every area. The pass reads membership for all fields before it decides anything, so the order in which the engine
  delivered entries cannot matter (domain: `overlap-order`, both orders).
- **Entry (source).** The engine's own enter and exit callbacks are not used. They repeat on load and fire on unload. The field
  records its residents and compares them with actual positions on each pass.
- **Order.** Endings, departures, new rounds, then at most one check per creature by its governing field.

### Clock

- **Windows.** A field has as many opportunities as rounds of duration, counting the cast: seven at CL 7. Opportunity *n* owns the
  six seconds that begin *6n* seconds after the cast. The windows never move.
- **Translation rule.** Without initiative, an opportunity opens as its window begins. In the turn order it opens on the first tick
  of the caster's turn, before the caster can act, as long as that turn still falls inside the window, even in its last millisecond.
  Once the turn can no longer come in time, the opportunity opens at once on game time. A turn that begins up to a quarter second
  before its window opens it too. Only a turn gets that allowance. One turn opens at most one opportunity.
- **No tolerance at the window's end.** The turn's start is computed as `CombatController.TickTime` computes it: the fight's elapsed
  time plus `GetTimeToNextTurn`, as one float sum, in whole milliseconds. Cooldowns tick before areas, and the engine shortens the last
  step to end on the turn, so the last prediction is the turn's own game time. It is compared exactly and afresh on every tick.
- **A held opportunity cannot be lost.** It counts on the clock stopping at the caster's turn. That turn can be lost or moved between
  two area ticks, for example when the fight or turn-based mode ends. Nothing would then stop the clock, and one step could pass the
  deadline. So the field records that it is holding an opportunity, and `TentacleEncounter.BeforeTimeAdvances` looks again just before
  game time moves. If the turn can no longer come in time, the ordinary pass runs there and then, at the time the opportunity was
  still due. It opens nothing that is not being held. Seams: a prefix on `TimeController.Tick`, which runs first in every unpaused
  frame, before the areas, and moves time in both modes; and on `Game.AdvanceGameTime`, which skips time.
- **Casters who get no turn.** The engine passes over a surprised creature in the surprise round, and an ally the player cannot see
  (`CombatController.ChooseNextUnit`). Their fields use game time for as long as that lasts.
- **End.** The field ends when game time reaches the deadline, never earlier. A turn that begins just before the deadline gets no
  eighth opportunity.
- **Consequences (domain: `turn-anchor`).** Delaying, entering or leaving turn-based mode, and losing a place in the order move an
  opportunity inside its window. They never lose or add one. The test drives 3,024 combinations of delay, drift, mode change and
  frame length through the deadline, in milliseconds, with the change falling during a step of the clock or between ticks, plus the
  reviews' counterexamples. It requires seven openings, one die each, the state that opened each one and the end at the deadline. Game
  time may open a waiting caster's round only when no turn is left in that window. Each opportunity keeps its own window, so when a
  fight ends just after a late opening, the next one can follow closely on game time.
- Game time stands still during a turn, so a turn cannot open two rounds.
- **Native.** In the proof, rounds opened on the caster's turns and then every six seconds after the fight. There were seven, and the
  field ended on its deadline. In two earlier recordings the engine moved the caster's second turn later while the field
  waited (by 1.667 s and 2.517 s; the trace does not show why). Each time the last prediction matched the turn's start exactly (0 ticks)
  and the round opened on the turn, because every tick reads the prediction afresh (also in `turn-anchor`).
- **Native, the last moment.** With the seventh round waiting for a turn due 10 ms before the deadline, turn-based mode was switched off
  in the game. The round opened at that moment, and the next step of the clock ended 23 ms after the deadline with no attack. Other
  transitions, delays and pause are in E05 and E08.
- **Restoration (domain: `restore`).** An area object this process has not ticked, but which has already rolled, was restored.
  Windows missed while it was unloaded are skipped with no attack, and the current one gets one fresh die. Nothing happens on
  an ordinary load, where no game time has passed. Native saves, loads and journeys: E06.

### Checks

- One native d20 per cast and round, rolled by the encounter and compared with each creature's own CMD.
- **CMD (source).** `RuleCalculateCMD` is the native rule, so feats and buffs that answer it apply. It also treats a target that
  has not noticed the rule's initiator as flat-footed, which would cost a caster's own allies their Dexterity. A prefix on
  `RuleCheckTargetFlatFooted` limits the test, for this rule instance only, to the creature's own state: helpless, stunned,
  denied Dexterity, or still waiting for its first turn of a fight.
- **Why not `RuleCombatManeuver` (source).** It rolls its own d20 per target. On a target immune to maneuvers it returns early
  and then reports `0 + 0 >= 0` as a success. Immunity is tested before any comparison here.
- Invisibility while held adds the +2 to CMD on later maintenance checks.

### Attribution

- The attacker of every check and every damage event is the creature that cast the field. The engine forgets a creature that is destroyed, so
  the field keeps its own reference while the process runs, and nothing changes hands when the caster is removed from the game.
- **Native reconstruction (E06).** After `Destroy()` removed the CL 7 wizard from the area and cross-scene roster, the field
  made one further pulse before a legal save. The saved context retains the original creature as its owner. In a fresh
  process the caster resolved outside the roster with the same ID. It initially lacked combat state, so `Attacker` calls
  `PostLoad` before the first rule that needs it. No replacement unit is created.
- The written field and clock-held load agreed on round 1, die 12, next pulse at 43,244.508 s and deadline at
  43,274.508 s. In [E06](../docs/evidence/black-tentacles/persistence.json), `casterLost.ruleEvents` pairs the initiators
  observed at `RuleCalculateCMD.OnTrigger` and `RuleDealDamage.OnTrigger`. All 29 pairs matched the original wizard.
  Those events include entries as well as the five scheduled pulses. At 43,239.059 s a bystander entered on the retained die.
  The first new die came at 43,244.510 s. The field ended 20 ms after its deadline.
- E12 also clears the reference in the same process to test the cached caster. If neither the context nor the cache has
  any caster, the field logs the loss and ends. That defensive branch was not observed on a legal save.

### Damage

- The engine has four damage types: Physical, Energy, Force and Direct. `DirectDamage` is its untyped magic. It goes through
  `RuleDealDamage` with the original caster, the spell and the area as source. Physical damage reduction does not apply to it.
  Empower multiplies dice and bonus, Maximize fixes the die (E05 for damage reduction, E07 for both metamagics).

### Restraint

- One buff per hold, tied to its field by `SourceAreaEffectId`. The engine itself removes buffs whose source area is gone. Native
  components supply: cannot move, no attacks of opportunity, -4 Dexterity, -2 attack. The -2 also reaches every maneuver, so
  the hold returns it for grapples. It does not use the native Entangled or grapple parts, so neither the summon load reset nor
  the native grapple controller ever touches it.
- Difficult terrain is a separate buff per field with the Ground descriptor. The hold deliberately does not carry that descriptor.

### Escape Grapple

- **The number.** The text of the hold and of Escape Grapple shows what the creature has to reach now, read from the field that holds it, so it
  changes with a takeover (a suffix on `Buff.Description`, and on the ability's text while its own tooltip is built).

- The held buff grants a standard-action ability that targets only its user. The engine charges a command at the moment it acts and
  interrupts an unacted one for free when its target becomes invalid (source: `UnitActionController`, `UnitUseAbility.OnTick`).
  The ability is valid only while a real hold exists, so a command whose hold ends during the wind-up costs and rolls nothing.
- **Generation.** Each hold grants a new ability fact and has a new generation number. Ending a hold cancels its unacted commands,
  running or queued. A command that still arrives with an older fact is ignored.
- **Choice.** Winning faces are counted for the live grapple CMB and for Mobility. Only the better method rolls; CMB wins a tie.
  - The CMB comes from a full `RuleCalculateCMB`, which rolls nothing.
  - Native and project effects change a skill check as it is announced: they add bonuses, a success-only bonus, taking 10 or a fixed
    outcome. So a scratch `RuleSkillCheck` is announced, read and closed. It never reaches the step that rolls, logs or spends. The
    real check then runs once if Mobility is chosen.
  - *Handlers read:* all of 2.1.7b's, this project's, and the five in the installed Call of the Wild. At the announcement they only add to
    the check or remember it. Call of the Wild's bonus-dice effect remembers it and acts on a later d20 only inside that same check, so a
    grapple roll, which has its own event, never triggers it.
  - *Not knowable in advance:* rerolls, and bonus dice an effect adds after seeing the d20. They apply to the real check and are not
    part of the comparison.
  - The outsider profile adjustment is part of both the scratch and the real check, once each.
  - Every modifier known before the roll is compared, so the mission's two-variant fallback is not needed. A foreign effect that spends
    something at the announcement would spend it on the scratch check too. None was found in the sources above.
  - The skill check ignores the difficulty setting's DC change, because the printed defense is a fixed CMD.
- **Native.** Two attempts were issued by the action-bar slot's click handler. A natural 2 failed and a natural 20 succeeded. Each
  spent exactly the standard action. After the success the creature walked 1.607 m (E01) with its remaining movement, still inside the
  field, with no new attack. The engine placed the ability in the action bar by itself.
- **On the action bar every time.** The engine places an ability on the bar only once per character and remembers it in the save, so after the
  first escape the command would have been missing from the bar at the next hold. Right before the commands are granted, the bar is told to
  forget that it placed them, unless a slot still shows them. This covers Escape Grapple, its switch and the spell's own dismissal. With the
  game's automatic filling of slots off, nothing is placed, as for every ability.
- **Range.** Touch, not Personal. The engine offers its single auto-use slot to Personal abilities, and using it would replace the
  player's own choice. The separate real-time switch starts on at each new hold. The saved keys remain `BreakFree` and `KeepStruggling`.

### Player control, enemies and dismissal (E05)

- **Attempts without actions.** Outside combat the engine charges no actions, so Escape Grapple would be free to repeat. There each creature
  gets one attempt per six seconds of game time. In combat only the action cost decides (domain: `attempts-without-actions`). The moment is
  kept with the creature, as two integers the game saves with every creature, and is removed once it is over. Kept with the field, as at first,
  a takeover, a dispel or a new cast within six seconds would have given a further free attempt (progress review, 2026-12-18).
- **Enemy use.** A creature that can't move already has every action with an out-of-reach target rejected
  (`BlueprintAiAction.IsTargetValid`, through `AiMovementForbidden`). Seam: after `AiBrainController.SelectAction`. A held creature the
  player does not command, with no command running or queued, uses the same Escape Grapple command if it has the action. Any useful action
  the brain finds comes first. The brain's attack action reads as unavailable when the hands could make no attack.
- **Real time, revised after owner playtest.** The command is now `Escape Grapple`. Its switch, `Escape Grapple (Auto)`, starts
  on with each new hold. A player can opt out for that hold. It waits for any order the player gave, except walking or an attack on something out of reach, which the hold makes
  impossible. Such an unreachable attack order is replaced by the escape. It never touches the engine's auto-use slot and does nothing
  in turn-based combat.
- **Dismissal.** The caster has one status while any of its fields lasts. It shows when the last one ends.
  With a compatible shared command the caster uses Dismiss Spell. Otherwise the status grants
  `Dismiss Black Tentacles`, a standard action that provokes nothing.
  - *Selection.* It is aimed at a point. The caster's own fields that contain the point are candidates, and the nearest centre is taken.
    Fields whose centres lie within half a metre of each other cannot be told apart that way. They share the ground around their common
    centre like slices of a cake, in the order in which they end, so moving the pointer around the centre lights up each of them, with
    "1 of 2 here" (domain: `dismissal-choice`; native: both chosen first in turn, with either command).
  - *Binding.* The order remembers the field it was aimed at. If that field ends first, the order fails and no other field is touched.
  - *Clarity.* The field that would end is the only one marked, with its remaining seconds (E07).
  - *Limits.* Only fields whose saved caster reference is this caster are considered. Range is the engine's medium range. The engine has
    no separate rule for spoken dismissal, so a caster whose spellcasting is forbidden (`SpellCastingForbidden`) can't dismiss.

- **Beside Call of the Wild (owner decision, 2026-12-18, E10 and subsequent playtest).** The shared `Dismiss Spell`
  (1.14.4c-2.1, ability `5b21f6f7...`) already ends timed areas of its user. Detection checks the precise blueprint and action.
  Each caster who actually has that command uses it. If the blueprint exists but the caster lacks the grant,
  the control buff manages a temporary `Dismiss Black Tentacles` until the shared command arrives or the last field ends.
  - *What stays that mod's.* Which area is taken, the cost and the range. It refuses a point where a creature stands, and where several timed
    areas of the caster overlap it takes the first in the engine's list, whichever spell made it.
  - *What this spell adds.* If that first area is one of these fields, the caster picks among all of them here as with the spell's own
    command, and a prefix on that command's one action ends exactly the marked one. Every other use runs that mod's own code. Should the
    prefix not fit another version, that mod takes whichever
    comes first in the engine's list (freed places in it are used again, so not always the older) and the mark says so. An order aimed at a field that ends first fails at no
    cost and takes nothing else. That command also chooses anew when it acts, so an order aimed at another spell could end a field under it
    once its own target has run out. Such an order is void, at no cost: nobody chose that field.
  - *Saves.* A save from a game without Call of the Wild can hold the spell's own command. It is taken away on the first pass, and given back
    the other way around.
- **Owner playtest follow-up.** CowWithHat's Custom Spells 1.4.8b can replace the action on the same ability with
  `ExpandedContextActionDismissSpell`. It handles domination and delegates ground targeting to the original action.
  Recognize that specific override with the original base type. [E40](BLACK-TENTACLES-ACCEPTANCE.md#cowwithhat-and-call-of-the-wild)
  used the actual override built from unmodified upstream source with domination dismissal enabled. The caster
  received one shared command. Both dismissals of creatures over a field preserved the field.
- **Without a compatible action**, the spell's own command stays, with the icon of Dismiss Spell, which is the game's Dispel Magic icon.
- **Terrain refusals.** The terrain buff has a Ground descriptor independent of the grapple. Check live protection before
  applying the buff. Limit an otherwise unexplained rejection to one attempt per field, resident and round until departure.
  A refusal never changes the grapple check. E39a measured zero attempts on 20 creatures protected only by
  Ground. E40 recorded no terrain messages or application attempts for Oakenhide.

### Hands and concentration (E05)

- **Abilities that strike (source).** Some abilities attack with the weapon in hand without the engine's attack command: this project's Scatter
  Shot, the Dragon's Breath cone, Targeting, Dead Shot, Pistol-Whip, Startling Shot, Menacing Shot and Stop Bleeding, and the game's and Call of
  the Wild's own melee actions. With a
  two-handed or double weapon they read as unavailable while the creature is held, with the reason. An order given before the hold ends in
  `UnitUseAbility.ShouldBeInterrupted`, which the engine asks right before it advances a command, so nothing is paid, fired or spent. Deeds that
  only prepare the next ordinary attack are left alone; that attack is checked itself. Clearing or repairing a gun neither fires nor loads it and
  stays allowed. The native E12 controls exercise availability and execution, including an order overtaken by a hold.
- **Dragon’s Breath (E12).** Free, the blunderbuss spent its cartridge, recorded a 2.88 s standard cooldown at sampling,
  fired one cone and dealt 9 to the watched target. Held or caught while queued, it retained the same cartridge with zero
  cooldown, grit, cones and gunner damage. The queued command was available before the hold and had neither started nor acted.
  The fixture uses a plain cartridge without an infusion. In `CartridgeResolutionRuntime.Execute`, transitioning the
  loaded round precedes `CommitConeShot` and the cone counter increments immediately after it, including on misfire.
  The unchanged load and zero discharges therefore exclude a committed ordnance shot. There is no direct measurement
  of an infused allowance in this fixture. Stop Bleeding with a musket was refused. The loaded pistol controls remained legal.
- **Loading** any of this project's guns takes one hand for the gun and one for the round, also for a pistol and also as a free action. So a held
  creature can fire what is loaded and can't reload (owner review, 2026-12-18; PF1 firearm rules and this project's dual-pistol guide). Every way
  of loading asks `FirearmReloadHands` first and again right before it commits: Reload Firearm, auto-use, the reload inside a full attack, Gun
  Twirling's free holster and Lightning Reload. The hold is asked there before the ordinary hand rule. A refused reload spends no round, grit,
  ordnance or allowance, and shots already fired stay fired. Standing in the field without being held changes nothing.
- **The same gate** ends an Escape Grapple given against an earlier hold and a dismissal whose field has ended, also for nothing.
- **When Escape Grapple commits.** It has no animation, so the engine starts it, lets it act and charges it within one step of its command controller
  (`UnitActionController.TickCommand`): no frame and no game time lies between. The only moment in between is the notice that the command has
  started. An effect that ends the field inside that notice would have left an order that did nothing and was still charged. The gate is asked
  once more there, so such an order ends before it acts, rolls or costs anything (E13: the steps in real time and in turns, each with a valid
  order and one whose field is dispelled at that moment). Both interrupted orders kept the standard action. Both valid orders
  rolled 2 + 6 against 22 and paid once despite failing the escape. The native dispel was injected during the start notification.
  A player has no separate frame to intervene.

- **Two hands.** Attacks with two-handed and double weapons are left out of a held creature's attack list, and so is a second weapon
  beside the main one, with its penalty (domain: `held-hands`). A one-handed weapon held in both hands is used in one, as the engine
  already does for spell combat. Natural attacks need one limb each and stay. If nothing is left, the command stops before its first
  attack and the log says why. Bows and crossbows follow the engine's own two-handed flag.
- **A grab during a full attack.** The engine builds the list at command start. `TryStartNextAttack` later takes each
  swing from that list. A grab on `bt-fix-8` left the next greatsword or second-weapon strike intact. On the paired
  strike the normal two-weapon penalty disappeared. The hold now applies at each new swing. We use the whole list
  to tell a lone off hand from a second weapon, then search only the unstarted slots. With no legal attack left the
  engine interrupts the order. Otherwise it retains the original index, animation, iterative penalty and time of the
  next legal strike. A started swing finishes under the live −2 modifier, including the normal two-weapon penalty
  if the off hand was already swinging. The first action still pays for the order. No new command or roll is issued.
- **Dual pistols.** Round 9 identified a second hand selection inside the same attack start. After a grab, the
  first off-hand shot is skipped. The next primary pistol is empty and the hold prevents reloading it. Firearm
  preparation can then advance to the still-loaded second pistol. Each change of slot during preparation now
  checks the hold before handling or firing. A forbidden slot is skipped. A legal later attack waits for its
  scheduled start. The change leaves the shot in progress and the engine's original payment alone.
- **Concentration.** One extra check per cast, beside the engine's own for other reasons, at 10 + (caster level + 5) + the attempted
  spell's level. It is the engine's `RuleCheckConcentration`, so its bonuses, log and displays apply. A failure loses the spell as any
  failed check does. It covers spells, spell-like abilities and scrolls. Wands, potions, worn items and delivering a held charge are not
  casting. If the engine's own check has already failed, no second one is made.

### Immunity and Freedom of Movement

- The native buffs, read in the game, grant immunity to being held in place and to difficult terrain, plus a component that fails every
  maneuver against the bearer. All of these count as unholdable, and so does general maneuver immunity. Swarm and incorporeal rules are
  features, not effects, so all three collections of a creature are read (E05).
- A hold already in place ends automatically at the next paid escape, or at the next maintenance. The engine does not remove this
  spell's hold when Freedom of Movement arrives, because the hold is this mod's own buff (E05).

### Ground and flight

- **Footprint.** The engine's cylinder plus body radius, line of effect from the centre, and the same storey: nearly level, or joined by a
  walkable slope that `ElementalTreacherousGroundRuntime` can trace. A PF1 spread can bend around a corner; the engine's line cannot.
- **Flight after the owner playtest.** Treat abstract flight as low enough to reach. All creatures inside the footprint face
  the normal check against their own CMD, subject to actual grapple protection. Freedom of Movement still works.
  Active Wings of Air already protects against difficult terrain and the Ground descriptor
  ([flight contract](../docs/research/AERIAL-OBSERVER-FLIGHT-CONTRACT.md)). Other creatures can have either protection
  independently. Do not identify flight by a model, movement animation, jump height, wings feature or terrain immunity.
- **The ground.** Condition immunity removes an existing terrain contribution even if the creature stands still. Before adding a
  missing contribution, check the terrain buff's descriptor with the existing immunity helper. An unexpected rejection gets at most
  one attempt per resident, field and field round in a running session. Exit resets that limit. The field keeps its membership, die,
  next attack and existing hold through a flight change. The combat log distinguishes a miss from immunity to the grapple.
- **Who is told (source).** The engine's notice that an area spell was aimed at a creature drives hostility and stealth. It goes to exactly the
  creatures the tentacles can reach, also those they then miss, by the same test as the field itself (`BlackTentaclesRuntime.Reaches`).
- **Preview.** The aiming circle, the field and its edge have one radius, and a creature counts when its body touches the circle. The circle does
  not know walls or storeys: that is the engine's preview for every area spell. The field's own edge is drawn only as high as its floor needs.
- **Flight evidence.** The earlier E08 and E12 results describe the former rule. [E39a](BLACK-TENTACLES-ACCEPTANCE.md#terrain-and-reach)
  records an ordinary catch and maintenance with active Wings, and protection from Freedom of Movement. Its direct
  suppression flag invalidated later terrain observations. E39b used native suppression and timed Feather Step
  expiry. Both restored the slow without changing the field radius.
  Revisit altitude and optional Kingmaker Flight compatibility after that mod ships. No altitude query or test stand-in remains.

### Mounted units

- **Owner decision.** An actively ridden mount in a Black Tentacles hold automatically uses its own
  available standard action to attempt Escape Grapple each turn, in place of its automatic melee attack. In real time use
  the same native action budget. The rider's action, queued orders and repeat switch stay independent. When the pairing
  ends, normal companion behavior resumes. An unmounted companion does not inherit the mounted rule.
- **Membership.** One field die, independent defenses, damage, maintenance and releases. A successful escape frees only its actor.
  [E35–E37](BLACK-TENTACLES-ACCEPTANCE.md#whose-action-was-spent) cover both release orders. Neither grab unseated the rider.
- **Integration.** [Mounted Combat 0.2.22](https://github.com/howardreith/KingmakerMountedCombat/blob/v0.2.22/docs/CURRENT-SUPPORT.md#L98-L112)
  uses a shared activation. The mount has its own budget and no separate initiative turn. E35 verifies that its escape can
  be the pair's first action with no rider input, even with a melee target 1.5 m away and automatic end of turn enabled.
- **Binding (source).** The adapter asks Mounted Combat for the members it uses, by name and type, all of them before the first
  patch. It never asks for a version, a module ID or a file hash. Howie decided this on 27 December 2026: the earlier list of
  accepted builds switched the escape off at every harmless update, 0.3.2 being the first. If a member is missing or has another
  type, nothing is patched and the log names it. A release that keeps every member but changes what one of them does is not
  noticed; that is the accepted price. The six tested releases (0.2.22 to 0.3.2) are pinned in the test tools only.
  Ownership comes from the controller for each actor and the exact live relationship. A pet link by itself confers nothing.
- **Admission (source).** The field can offer one native self-targeted standard command. In turns, the rider has to own the
  current activation and its prepared partner has to be addressable. Both KMC command gates recognize that exact
  pending object, including during Preparing. The general command ownership predicate stays unchanged because
  it also determines which movement orders survive. Pair and activation identities, field, hold, ability and command
  are checked again before acting. The game charges the action. KMG never writes a rider or mount cooldown.
- **Melee (source).** The stock attack planner leaves the held horse out of its next strike choice. A committed attack
  finishes normally. The adapter leaves rider eligibility, selection and existing orders to the game and KMC.
- **Travel.** In E37, selecting the held rider and ordering a move or a charge moved neither body. The free horse still
  attacked in place. The reverse test followed the rider's own paid escape and cannot isolate the reason charge failed.
  [E48](BLACK-TENTACLES-ACCEPTANCE.md#ground-orders-after-escape) and E53b compare the same 2 m order
  against both displayed movement allowances. Even before a spell, KMC refused it with an unprepared
  movement allocation. The rider's CanMove alone does not explain that refusal. We could verify
  actual movement after escape in real time. We could not demonstrate it during the shared turn.
  [E58 and E59](BLACK-TENTACLES-ACCEPTANCE.md#shared-turn-movement-remains-unverified) repeat that comparison
  with both releases and record each actor's budget and CanMove flag.
- **Pending ground order.** A real-time ground click can leave the horse with a player-issued Move
  it cannot start while held. Waiting for that move starved the next escape in E48h. By default
  Kingmaker 2.1.7b clears Move when admitting Standard. For the tracked escape beside that exact
  blocked move, use the native Run path with the queue preserved and paired interruption disabled.
  The rider's original order can then finish after release, as observed in
  [E51b](BLACK-TENTACLES-ACCEPTANCE.md#escape-with-a-ground-order-pending) and independently of the
  turn-based movement result in [E58b and E59b](BLACK-TENTACLES-ACCEPTANCE.md#action-and-order-ownership).
  Dismounting and attack selection remain Mounted Combat responsibilities.
- **Held rider (source).** The published rule is that neither may be held when the pair rides away. Mounted Combat sends the
  rider's travel through the mount and asks only whether the mount can move. The versions we ran before 0.3.1 (0.2.22, 0.2.23
  and 0.2.30) refused every move in turns, which hid the gap. 0.3.0 has the same source there and was never run. With 0.3.1 a free mount walked off with its held rider. The engine's movement tick, KMC's turn admission,
  attack approach, first step and charge all read `UnitState.CanMove` of the mount. A held mount answers no there, so the
  exact mount of a rider that a live field holds now gives the same answer. Nothing is written: no condition, second hold,
  cooldown, order or preparation. Dismounted, unridden and foreign pairs, an expired or left field, and scripted scenes keep the
  engine's own answer. Teleports and forced displacement never ask. The free mount still attacks in place, because KMC treats a
  mount that cannot move as able to strike from where it stands.
- **Refused clicks (source).** In turns KMC cancels the pair's commands before it asks whether the pair can move. For the exact
  pair with a hold on either body, and only if KMC is about to refuse, that cancellation is skipped. A fallen mount may still
  stand up. In real time the order waits on the mount, as it already did for a held mount.
  After the click KMC's `OnMoveRequested` reports it once more and ends an ordered attack through `CancelSelectedInput`. For the same
  pair, and again only if KMC's own `CanMovePairedMount` refuses, that is skipped too, so the very same attack commands go on and
  nothing is ordered again. `CancelSelectedInput` also serves Stop, Hold and items; its reason text tells them apart, and
  `Test-MountedContract.ps1` finds that text in exactly one place of each tested release. With other words a refused click would end the attack again. A click that a free pair obeys, and any
  click in real time, where the order waits, still replace the attack.
- **Which pair (source).** Nothing about a pair is stored for these answers. Each time the living owner is looked up from both
  bodies, must be in the state `Mounted`, and must be what KMC's `IsCurrentPairOwner` calls the active owner of the present
  generation. The same check now guards the escape, which also keeps its grant's own generation and activation.

### Overlapping fields

- Higher captured caster level governs, then the later cast, then the ordinal order of the native area identity. All three are saved, so
  the order survives a load (`TentacleField.Precedence`).
- The pass collects every field that contains a creature before any check. Entering several at once makes one check, by the governing
  field. Weaker fields keep their own die, round and deadline, but never check, hold or damage that creature.
- A newly governing cast or a true entry makes an ordinary catch without the +5. Success moves the hold; failure releases the old one.
- When the governing field ends, its hold ends. A remaining field acts only at its own next opportunity or a true entry.
- Domain: `overlap-order` in both delivery orders, and `overlap-takeover` with success and failure. Native evidence includes E07, E08 for two casters and E13.
  In E13 the stronger cast rolled 5 against CMD 56 on an ordinary catch. The weaker hold ended and neither field dealt
  damage to that subject. In the expiry control the three earlier hits preceded the 43,332.478 s deadline. Release occurred
  at 43,332.504 s, with no check or damage. The survivor was due at 43,333.231 s and caught at 43,333.237 s.

### Startup, settings and publication (E05, E06, E09, E10 and the owner correction)

| Step | Path and choice |
|---|---|
| Registration | Built. `Main.cs` installs `BlackTentaclesModule`; on the first update after the bootstrap it registers the identities in every setting. Any failure rolls back this module's own registry only. The pinned `BlueprintBootstrap.cs` is untouched |
| Setting | Key `black-tentacles`, read with `ReadDefaultOn` in `FeatureModuleSettingsStore`, with separate active and pending values in `FeatureModuleSettingsState` and a switch in `FeatureModuleUi`, as Turn Undead does. A missing key means on, so no schema change is needed |
| New access | One gate, read once at startup. Off means no list entries, no scribing, no saved-market migration, and a caster check on the spell that refuses new casts from books and scrolls |
| Existing casts | `BlackTentaclesRuntime` ticks, releases, ends and draws fields whatever the setting. Escape Grapple and dismissal have no module check. A cast that is live at an off restart therefore keeps its deadline and every way out |
| Spell lists | `BlackTentaclesAccess.PublishLists`: the Sorcerer/Wizard and Magus lists at level 4, the matching school copies of the Wizard list, and the features that let a character choose an extra spell. Each entry is remembered; a failure takes back exactly those |
| Optional lists | Call of the Wild 1.14.4c-2.1, bound by exact book and list identity: Bloodrager, Psychic, Spiritualist, Summoner and Witch, all at 4. Its Summoner has the unchained progression (Haste at 3, Dimension Door at 4). Arcanist archetypes inherit. A book that does not match is left alone and logged |
| Equivalent spell | Look for the exact name, a point spell, creation of a field and a grapple action or an applied condition that blocks movement or entangles. Checking or removing a buff, or a suggestive type name, provides no evidence of applying it. Require a real path from the character screens through a spell list, offered variant or granted ability. Withdraw new casts and publication only for a match, leaving references and existing fields intact. Log other namesakes. Unknown mod components can leave two spells side by side. |
| Conditional grants | Starting at player classes, archetypes, races and feats, follow positive grants to a fixed point. A prerequisite can be discovered after the component that tests it. Its absence from this walk cannot prove a negative condition, so negated tests alone do not trigger withdrawal. This is a reachability check, not a full character builder. |
| Startup failures | Both a blocked core and failed registration terminate loading before publication. Settings shows the failure and points to the log even if access is still pending. A controlled test supplies those two inputs to the same compiled formatter that the panel uses. It does not break a running game installation. |
| Identity collision | `BlueprintRegistry` refuses a GUID that is already in the library and the module rolls back. It never replaces a foreign object |
| Scroll stock | The stock row stays defined in every setting, as `MagicCircleScrollVendors` does, so the engine's purchase memory stays valid. The supplier is the project's arcane one, five scrolls. A batch seen on the counter is remembered in the save in every setting, so one bought while the spell was off does not come back. A market from before the spell gets one grant, only while the spell is on, and never a refill |

**Collision search.** At the base commit, a case-insensitive search for `tentacle` over this repository's C# source, ledger, docs, tools and
art sources found only the review workflow guide. No branch, worktree, PR or enrollment for this spell existed. The DLLs of the
sixteen mods in the normal installation, Call of the Wild 1.14.4c-2.1 included, hold one use of the word: "tentacles" in Call of the
Wild's description of Strong Jaw, which is no competing spell. The same search finds that mod's Freezing Sphere, so it can see spell names.
Text built at run time and other mods are not covered, so the startup check above is needed. E09 found two grapple rules, damage and a hold in the cast of the working imitation.
It suppressed access via a class list, an offered variant, a class feature and an archetype. The inert namesake suppressed
nothing on those same four routes. A point spell laying a Grease area was tested on the class list alone and left access open.
The predicate recognizes a field with grapple or restraining components. It does not establish exact rules parity for arbitrary mod code.

## Art route

The shape is original geometry from this repository's code: a centre line per limb, a tube around it and a skin painted in code.
Nothing was imported. Native Entangle art was not used as the main shape, because the project's own prototype already reads as
tentacles. The searching limbs stand in loose clumps with lanes between them. A successful grab raises three separate limbs that
close around the legs, base first. A maintained round squeezes them. An escape loosens the tips first and then sinks them.
A free limb leans away from any creature near it, and sinks when its root would stand underfoot, so a missed creature never looks
held. The first native capture showed exactly that fault, with a tall limb across the creature the spell had missed.

**Skin.** Near black with a grey-violet edge light. In one moonlit palace room the final films still showed it bright blue, after a
change of paint had hardly helped. Test launches swapped one cause at a time: no glow, no reflections, a matte skin and the game's own
creature shader all stayed blue, and switching the room's baked light probes off turned it black. That room's probes are about ten times as
strong as the hall's and four times as blue as red. So a field reads the light where it stands (`TentaclePose.RoomLight`), takes the color
out of clearly blue light and caps its strength. Warm, neutral and ordinary light is left to the engine, so the hall and the slope look as
before (domain: the pose case; native: E07, E08, E09).

**Coils.** Every held creature is shown held. The mesh starts with room for sixteen and doubles when a crowd needs more. After every pass the
picture is compared with the holds themselves, so a restraint that another effect removed, or a creature that is gone, does not leave a coil.
A picture built in a paused game shows its closed coils at once.

**Edge.** The game's own area-target decal, faint while the field lasts and bright on the field a dismissal would end, with the seconds
that remain. It follows slopes and stairs. The game draws names, health bars and orders over everything in the world, so the mark moves up
until none of them covers it (`BlackTentaclesRules.FreeHeight`; domain: `dismissal-choice`; native: E12, measured against the nameplates the
game really drew). Where a crowd leaves no free place on the screen it stays at the field's centre.

**Sound.** Two native events from the effects bank: `Vinetrap` when the ground opens and `Hits_Mud_Med` when something is caught, at most
once per half second. A restored field is silent. Nobody has judged them by ear yet; that is the owner's to do.

**Cost.** The first version spent about 3 ms per field and frame on drawing. Curves along a limb are now tables, the mesh is written with
plain arithmetic (the same rotation, checked to 14 digits), searching limbs take turns above forty frames a second, and an off-screen
field is not drawn at all.

**Icons.** The owner supplied them on 2026-12-18 and chose which to use: the spell painting, its scroll and the generic break-grapple emblem
([decision](../docs/evidence/black-tentacles/ICON-OWNER-DECISION.md)). Escape Grapple (Auto) uses the repeat emblem of the same pack. The status of
a held creature has the pack's painting of bound legs, so that it can't be confused with the ground and the caster's own status, which can
last after an escape. The owner approved it for now and may later replace it with a generic grappled condition. The sources are kept byte for
byte, and the catalog lists every consumer.

### Reading the scroll

In E06 the party member carried one identified scroll in belt slot 1 and a stack of two in inventory.
The game saves acquisition time, so the fixture gave the two stacks distinct times before the first save.
Their blueprint, time marks, counts, charges and bindings matched after loading with the setting off, after the
refused actions and after saving again and restarting with the setting on. Belt use then consumed the single
scroll and copying left one in inventory. E08 simulated depletion by removing items. E14 made purchases.

The inventory's *Use* casts on the character whose sheet is open and cannot aim. The game offers it for every scroll and answers with its
error sound, at no cost, when the spell needs a spot on the ground. This scroll behaves the same way and is read from the belt.
If the open character can't read it, the game nominates a companion who can, and that companion reads it on the open character for one scroll
(`ItemEntity.GetBestAvailableUser`). A native aimed scroll is the control for both cases.

## Material deviations and open decisions

None of the printed numbers was changed. These adaptations are visible to a player:

| Printed spell | Here | Why |
|---|---|---|
| Escape Artist | Mobility, as everywhere in Kingmaker | The game has no Escape Artist |
| The player picks the escape check | The better of grapple and Mobility is used | Same price; picking the worse one is never useful |
| Dismissal by speaking | A standard action aimed at the field; forbidden only where spellcasting is | The game has no separate rule for speech |
| Attack "at the beginning of your turn" | The same in turns; every six seconds without them | Real time has no turns |
| A spread bends around corners | The game's straight line from the center | Engine limit |
| Scroll read from the pack | From a belt slot | The game can't aim from the inventory |

**For the owner to decide:**

1. **Look and motion**, from the films. **Sound**, by ear in the game.
2. Any residual gameplay limitations after the mounted tests. Altitude work is deferred until Kingmaker Flight ships.

**Later, outside this mission:** the owner would like general grappling rules, perhaps with one generic grappled condition. This spell's hold is
one buff (`KMG.Spells.BlackTentacles.Held`) with its own identity, and Escape Grapple already has a generic emblem, so such a condition could take
over the name, the icon and the shared penalties without changing saved holds.

## Candidates and evidence

The [acceptance record](BLACK-TENTACLES-ACCEPTANCE.md#owner-corrections) distinguishes the round 8 package
`bt-fix-8` (13 passing sessions, 64 launches and four retained failures through round 8) from the later failed
reproduction on that package, the interim stack penalty failure on `bt-fix-9` and the three targeted sessions on `bt-fix-10` at `feb54c03fe74`. The latter
cover seven fresh processes, including the twelve-mod stack. The earlier footage remains bound to `bt-fix-8`.

[Dual pistols after a grab](BLACK-TENTACLES-ACCEPTANCE.md#dual-pistols-after-a-grab) records the failed setup and reproduction on
`bt-fix-10`, then seven fresh launches on `bt-fix-11` at `eeae70b0fe00`. A stationary shooter paid once and fired one round
when caught after the first shot. The loaded secondary never started. In the wind-up control the already-started
secondary discharged and retained its two-weapon penalty. Dexterity fell by four, accounting for two more points
of ranged accuracy beyond the direct attack penalty.

Call of the Wild 1.14.4c-2.1 makes its two-weapon adjustment inside a priority-800 Harmony prefix. A later
check cannot undo a modifier already applied. The hold now decides first whether the native calculation
should run. Free attacks and an off hand already in motion still receive the normal calculation. E18
shows the incorrect extra penalty on the paired primary. E19 records its resolution on the same mod set.

### Choosing one usable hand

A [fresh full attack](BLACK-TENTACLES-ACCEPTANCE.md#fresh-orders-during-a-hold) gets a new choice of hand.
The full-attack patches now plan dual pistols first, withhold prohibited shots next, and only then choose a
one-handed weapon. The final single-firearm action check still runs last. This lets a loaded secondary
fire when the main pistol is empty and reloading is impossible. Its usual off-hand penalty applies. A sword
beside a prohibited pistol owes no two-weapon penalty. The existing shot-withholding check now runs before
Call of the Wild can apply one. This check is confined to the acting command with withheld shots.

Once the command has started, the entire stored sequence still counts when deciding whether a later
strike would add a second weapon. Neither the start guard nor the check inside pistol preparation changed.
E26 records the old fresh refusals. E27 and E28 compare real payments, starts, rules and chamber changes
under the same grab. E29 covers the adjacent controls.

The penalty belongs to the command's actual hand selection. If a hold ends during a shot, the live
attack and Dexterity modifiers expire. The second weapon stays out of that command. E30 showed
that the preliminary dual-pistol plan could still charge for it. A weak association now identifies the
primary weapon retained on that command and clears on every list rebuild. The exemption after
release requires the exact command, weapon and current attack rule. It cannot pass to a later
order or a nested attack using a different rule.

In 2.1.7b, `UnitAttack.TriggerAttackRule` sets `LastAttackRule` before triggering it, and
`UnitCommands.Attack` reads the standard command slot. `Rulebook.AssignSource` uses the weapon
rule itself as the reason. In the ordinary chain through `RuleAttackRoll`, `RuleCalculateAttackBonus`
and its inner rule, `RuleReason.Copy` preserves that reference. A different explicit reason or fact can
take precedence. E31 and E32 check these references in the actual bonus calculation.

## Player summary

Black Tentacles is a 4th-level spell for Wizards, Sorcerers and Magi, and with Call of the Wild for Arcanists, Bloodragers, Psychics, Spiritualists, Summoners and Witches. It fills a 20-foot-radius circle with
grabbing tentacles that hold and crush everyone inside, friends included. Held creatures can fight with one hand, cast with a concentration
check, or spend their action to break free. The caster can dismiss a field, and a scroll is sold by the arcane supplier. It can be switched
off in the mod's settings. The full guide is [docs/BLACK-TENTACLES.md](../docs/BLACK-TENTACLES.md).

## Resume point

Round 8 verified the seven remaining repairs. The owner's follow-up is recorded above. The two round 8
documentation notes were verified in round 9. Round 10 verified R9-F1. E26a–E33 cover the subsequent R10-F1 correction.
Round 11 accepted the earlier correction. Two owner amendments then changed the gameplay contract.
Start with the [current dispositions](BLACK-TENTACLES-ACCEPTANCE.md#coverage-after-the-owner-playtest)
and [Section 12 handoff](BLACK-TENTACLES-ACCEPTANCE.md#current-handoff-under-section-12).
E34–E48 cover `bt-fix-14` and the blocked ground order. E49–E56 verify the correction on `bt-fix-15`.
E57 addresses the fallback wording on `bt-fix-16`. The round 12 follow-up retains the shared-turn travel
limitation and separates mechanical completion from the owner's visual review.
Round 13 accepted that scope and archived it at `3b9cc0651`. The next amendment adds
[the two-release comparison](BLACK-TENTACLES-ACCEPTANCE.md#mounted-combat-compatibility) on `bt-fix-17`.
R13-F1 now points to E08 for combat end and E04 for the near-expiry mode switch.
See the controller's latest verdict and archive
on [draft #301](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/301).
The owner retains presentation and release decisions.
