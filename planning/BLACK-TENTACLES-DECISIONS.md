# Black Tentacles · implementation decisions

Working record for the mission in [BLACK-TENTACLES-MISSION.md](BLACK-TENTACLES-MISSION.md). The mission is the contract.
Each decision names its basis: **source** (decompiled 2.1.7b), **domain** (repository tests), **native** (observed in the
game) or **owner choice**. "Planned" marks work of Phases 2-4 that has not been built.

| Context | Observed value |
|---|---|
| Branch, PR, base | `codex/black-tentacles`, draft PR #301, `origin/master` 54e396dac (v0.0.215) |
| Review | Enrollment `kmg-codex-black-tentacles-20261217221020-1171`, plan `black-tentacles`, checkpoint `phase-0-1` |
| Game and loader | Kingmaker 2.1.7b, pinned UMM 0.31.1 with Harmony12 1.2.0.1 references |
| Collisions | No symbol, key or file for this spell at the base commit; the review workflow guide mentions the mission. No competing spell in the sixteen installed mods (search scope below). No earlier branch, PR or enrollment for this spell. The GUIDs were checked against all 8,013 ledger rows; registration refuses a GUID already in the library |
| Ledger | Five rows appended after row 8,013: Spell, Area, Held, Terrain, BreakFree |

## Where each part lives

| File in `Spells/BlackTentacles/` | Responsibility |
|---|---|
| `BlackTentaclesRules.cs` | Arithmetic and the escape choice. No engine types |
| `TentacleField.cs` | One cast's whole saved state, read and written through a string-to-integer store |
| `TentacleEncounter.cs` | The one pass that schedules, governs and resolves every field. No engine types |
| `BlackTentaclesRuntime.cs` | Native adapter and the three Harmony patches |
| `BlackTentaclesComponents.cs`, `BlackTentaclesBlueprints.cs`, `BlackTentaclesModule.cs` | Cast, restraint, Break Free, blueprints and late registration |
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
  field ended on its deadline. In both recordings that measured it, the engine moved the caster's second turn later while the field
  waited (by 1.667 s and 2.517 s; the trace does not show why). Each time the last prediction matched the turn's start exactly (0 ticks)
  and the round opened on the turn, because every tick reads the prediction afresh (also in `turn-anchor`).
- **Native, the last moment.** With the seventh round waiting for a turn due 10 ms before the deadline, turn-based mode was switched off
  in the game. The round opened at that moment, and the next step of the clock ended 24 ms after the deadline with no attack. Other
  transitions, delays and pause are Phase 2 observations.
- **Restoration (domain: `restore`).** An area object this process has not ticked, but which has already rolled, was restored.
  Windows missed while it was unloaded are skipped with no attack, and the current one gets one fresh die. Nothing happens on
  an ordinary load, where no game time has passed. Native save, load and unload evidence is Phase 3 work.

### Checks

- One native d20 per cast and round, rolled by the encounter and compared with each creature's own CMD.
- **CMD (source).** `RuleCalculateCMD` is the native rule, so feats and buffs that answer it apply. It also treats a target that
  has not noticed the rule's initiator as flat-footed, which would cost a caster's own allies their Dexterity. A prefix on
  `RuleCheckTargetFlatFooted` limits the test, for this rule instance only, to the creature's own state: helpless, stunned,
  denied Dexterity, or still waiting for its first turn of a fight.
- **Why not `RuleCombatManeuver` (source).** It rolls its own d20 per target. On a target immune to maneuvers it returns early
  and then reports `0 + 0 >= 0` as a success. Immunity is tested before any comparison here.
- Invisibility while held adds the +2 to CMD on later maintenance checks.

### Damage

- The engine has four damage types: Physical, Energy, Force and Direct. `DirectDamage` is its untyped magic. It goes through
  `RuleDealDamage` with the original caster, the spell and the area as source. Physical damage reduction does not apply to it.
  Empower multiplies dice and bonus, Maximize fixes the die. A physical-DR control is planned for Phase 2.

### Restraint

- One buff per hold, tied to its field by `SourceAreaEffectId`. The engine itself removes buffs whose source area is gone. Native
  components supply: cannot move, no attacks of opportunity, -4 Dexterity, -2 attack. The -2 also reaches every maneuver, so
  the hold returns it for grapples. It does not use the native Entangled or grapple parts, so neither the summon load reset nor
  the native grapple controller ever touches it.
- Difficult terrain is a separate buff per field with the Ground descriptor. The hold deliberately does not carry that descriptor.
- **Planned, Phase 2:** the two-hand restriction, and one grapple concentration check. The concentration check will run beside the
  native one in `UnitUseAbility`, so an independent Entangled check is kept and this hold never borrows Entangled's DC.

### Break Free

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
  spent exactly the standard action. After the success the creature walked 1.6 m with its remaining movement, still inside the
  field, with no new attack. The engine placed the ability in the action bar by itself.
- **Range.** Touch, not Personal. The engine offers its single auto-use slot to Personal abilities, and using it would replace the
  player's own choice. Real time has a separate opt-in switch instead.

### Player control, enemies and dismissal (built in Phase 2; native proof in E05)

- **Attempts without actions.** Outside combat the engine charges no actions, so Break Free would be free to repeat. There each creature
  gets one attempt per six seconds of game time. In combat only the action cost decides (domain: `attempts-without-actions`).
- **Enemy use.** A creature that can't move already has every action with an out-of-reach target rejected
  (`BlueprintAiAction.IsTargetValid`, through `AiMovementForbidden`). Seam: after `AiBrainController.SelectAction`. A held creature the
  player does not command, with no command running or queued, uses the same Break Free command if it has the action. Any useful action
  the brain finds comes first. The brain's attack action reads as unavailable when the hands could make no attack.
- **Real time.** `Keep Breaking Free` is a switch granted only with the hold. It is off at first and goes with the hold, so each new hold
  asks again. It waits for any order the player gave, except walking or an attack on something out of reach, which the hold makes
  impossible. Such an unreachable attack order is replaced by the escape. It never touches the engine's auto-use slot and does nothing
  in turn-based combat.
- **Dismissal.** The caster has one status while any of its fields lasts. It shows when the last one ends and grants
  `Dismiss Black Tentacles`: a standard action that provokes nothing.
  - *Selection.* It is aimed at a point. The caster's own fields that contain the point are candidates, and the nearest centre is taken.
    Fields whose centres lie within half a metre of each other cannot be told apart by pointing, so the one that ends first is taken,
    and aiming again reaches the next (domain: `dismissal-choice`).
  - *Binding.* The order remembers the field it was aimed at. If that field ends first, the order fails and no other field is touched.
  - *Clarity.* Highlighting the candidate with its remaining time is still to be built, with the edge marking.
  - *Limits.* Only fields whose saved caster reference is this caster are considered. Range is the engine's medium range. The engine has
    no separate rule for spoken dismissal, so a caster whose spellcasting is forbidden (`SpellCastingForbidden`) can't dismiss.

### Hands and concentration (built in Phase 2; native proof in E05)

- **Two hands.** Attacks with two-handed and double weapons are left out of a held creature's attack list, and so is a second weapon
  beside the main one, with its penalty (domain: `held-hands`). A one-handed weapon held in both hands is used in one, as the engine
  already does for spell combat. Natural attacks need one limb each and stay. If nothing is left, the command stops before its first
  attack and the log says why. Bows and crossbows follow the engine's own two-handed flag.
- **Concentration.** One extra check per cast, beside the engine's own for other reasons, at 10 + (caster level + 5) + the attempted
  spell's level. It is the engine's `RuleCheckConcentration`, so its bonuses, log and displays apply. A failure loses the spell as any
  failed check does. It covers spells, spell-like abilities and scrolls. Wands, potions, worn items and delivering a held charge are not
  casting. If the engine's own check has already failed, no second one is made.

### Immunity and Freedom of Movement

- The native buffs, read in the game, grant immunity to being held in place and to difficult terrain, plus a component that fails every
  maneuver against the bearer. All of these count as unholdable, and so does general maneuver immunity. Phase 2 checks swarm and
  incorporeal creatures.
- A hold already in place ends automatically at the next paid escape, or at the next maintenance. The engine does not remove this
  spell's hold when Freedom of Movement arrives, because the hold is this mod's own buff. Phase 2 verifies that.

### Ground and flight

- **Footprint.** The engine's cylinder plus body radius, line of effect from the centre, and the same storey: nearly level, or joined by a
  walkable slope that `ElementalTreacherousGroundRuntime` can trace. A PF1 spread can bend around a corner; the engine's line cannot.
- **Airborne.** The 2.1.7b conditions have no flying state, and this project's own record
  (`docs/research/AERIAL-OBSERVER-FLIGHT-CONTRACT.md`) found no native carrier. Wings, hover art and immunity to difficult terrain
  therefore prove nothing. Grounded Feather Step subjects can be grabbed.
- **Kingmaker Flight (source, 0.1.3, c04dd78).** `KingmakerFlight.Native.FlightApi.OwnedAltitude(UnitEntityData)` is public and static and
  returns `float?`: the altitude of a unit the mod holds airborne, or null. Its `GroundHazards` list names only the Grease area, so this
  field's native cylinder would include a flyer.
- **Choice.** Bind that one method by reflection once, if the assembly is present with that exact signature, and never write to it. An
  altitude above zero means outside, so takeoff is a departure and landing is an entry, even with no horizontal movement. If the mod or
  the method is missing, or the call fails, the ordinary rule applies.
- **Availability.** Flight is not in the normal installation. Its lab has a 0.1.3 release build. Nothing has been run together yet.

### Mounted units

- **Membership (source, Mounted Combat 0.2.15, fb743911).** Rider and mount stay two ordinary units, each with its own position, body
  radius and statistics. The field already treats every unit separately: two checks, two CMDs, two holds, two damage events. No pair
  lookup is needed, and a repeated callback cannot add a check, because callbacks are not used.
- **Movement ownership.** The mount owns the pair's movement. `PairedActivationLifecycle.CanMovePairedMount` refuses an order given through
  the rider when the mount's `State.CanMove` is false, so a held mount stops the pair.
- **Known gap.** That check does not read the rider. A held rider on a free mount can therefore be carried. The field sees the rider's real
  position: carried out, the rider has departed and is released; carried within the field, the rider stays held. This mod will not force a
  dismount, restrain the mount for the rider or change Mounted Combat.
- **Costs.** Break Free is the held unit's own command, so the engine charges the actor that uses it.
- **Availability.** Mounted Combat is not in the normal installation. Phase 3 tries its supported build in the disposable copy if it can be
  staged; otherwise this stays an untested integration, named as such.

### Overlapping fields

- Higher captured caster level governs, then the later cast, then the ordinal order of the native area identity. All three are saved, so
  the order survives a load (`TentacleField.Precedence`).
- The pass collects every field that contains a creature before any check. Entering several at once makes one check, by the governing
  field. Weaker fields keep their own die, round and deadline, but never check, hold or damage that creature.
- A newly governing cast or a true entry makes an ordinary catch without the +5. Success moves the hold; failure releases the old one.
- When the governing field ends, its hold ends. A remaining field acts only at its own next opportunity or a true entry.
- Domain: `overlap-order` in both delivery orders, and `overlap-takeover` with success and failure. Native overlap is Phase 3.

### Startup, settings and publication (planned for Phase 3)

| Step | Path and choice |
|---|---|
| Registration | Built. `Main.cs` installs `BlackTentaclesModule`; on the first update after the bootstrap it registers the identities in every setting. Any failure rolls back this module's own registry only. The pinned `BlueprintBootstrap.cs` is untouched |
| Setting | Key `black-tentacles`, read with `ReadDefaultOn` in `FeatureModuleSettingsStore`, with separate active and pending values in `FeatureModuleSettingsState` and a switch in `FeatureModuleUi`, as Turn Undead does. A missing key means on, so no schema change is needed |
| New access | One gate, read once at startup. Off means no list entries, no scribing, no saved-market migration, and a caster check on the spell that refuses new casts from books and scrolls |
| Existing casts | `BlackTentaclesRuntime` ticks, releases, ends and draws fields whatever the setting. Break Free and dismissal have no module check. A cast that is live at an off restart therefore keeps its deadline and every way out |
| Spell lists | A `BlackTentaclesSpellListPublication` on the model of `MagicCircleSpellListPublication`: exact inserted entries, specialist lists and caches refreshed, rollback of only its own insertions. Base lists: Sorcerer/Wizard and Magus, level 4 |
| Optional lists | After other mods have loaded, bound by exact class, book and list identity, as in `MagicCircleFinalLiveReconciler`. Levels are the mission's. Lists that inherit the Wizard list are left alone. Not yet inspected for this spell |
| Equivalent spell | Foreign abilities named like this one are collected, then judged by their routes: a player class or archetype book's list, a variant offered there, or a feature that grants or teaches the spell. A route found means this module withdraws its entries and refuses new casts for the session, keeps old references and live fields, and logs the exact identities. No route found means the names are logged and nothing is withdrawn |
| Identity collision | `BlueprintRegistry` refuses a GUID that is already in the library and the module rolls back. It never replaces a foreign object |
| Scroll stock | The stock row stays defined in every setting, as `MagicCircleScrollVendors` does, so the engine's purchase memory stays valid. The supplier is the project's arcane one. Saved markets get one grant, recorded in the save, never a refill |

**Collision search.** At the base commit, a case-insensitive search for `tentacle` over this repository's C# source, ledger, docs, tools and
art sources found only the review workflow guide. No branch, worktree, PR or enrollment for this spell existed. The DLLs of the
sixteen mods in the normal installation, Call of the Wild 1.14.4c-2.1 included, hold one use of the word: "tentacles" in Call of the
Wild's description of Strong Jaw, which is no competing spell. The same search finds that mod's Freezing Sphere, so it can see spell names.
Text built at run time and other mods are not covered, so the startup check above is still needed.

## Art route

The shape is original geometry from this repository's code: a centre line per limb, a tube around it and a skin painted in code.
Nothing was imported. Native Entangle art was not used as the main shape, because the project's own prototype already reads as
tentacles. The searching limbs stand in loose clumps with lanes between them. A successful grab raises three separate limbs that
close around the legs, base first. A maintained round squeezes them. An escape loosens the tips first and then sinks them.
A free limb leans away from any creature near it, and sinks when its root would stand underfoot, so a missed creature never looks
held. The first native capture showed exactly that fault, with a tall limb across the creature the spell had missed.

**Edge.** The game's own area-target decal, faint while the field lasts and bright on the field a dismissal would end, with the seconds
that remain. It follows slopes and stairs.

**Sound.** Two native events from the effects bank: `Vinetrap` when the ground opens and `Hits_Mud_Med` when something is caught, at most
once per half second. A restored field is silent. Nobody has judged them by ear yet; that is the owner's to do.

**Cost.** The first version spent about 3 ms per field and frame on drawing. Curves along a limb are now tables, the mesh is written with
plain arithmetic (the same rotation, checked to 14 digits), searching limbs take turns above forty frames a second, and an off-screen
field is not drawn at all.

**Icons.** Open. Entangle's icon is a stand-in on every blueprint and cannot ship. See
[BLACK-TENTACLES-ICON-BRIEF.md](BLACK-TENTACLES-ICON-BRIEF.md).

### Reading the scroll

The inventory's *Use* casts on the character whose sheet is open and cannot aim. The game offers it for every scroll and answers with its
error sound, at no cost, when the spell needs a spot on the ground. This scroll behaves the same way and is read from the belt.

## Material deviations and open decisions

None proposed so far.

## Candidates and evidence

Candidates are built in a separate, clean producer worktree at the commit they name. Changes to the probe alone rerun an unchanged
candidate. The evidence index is in [BLACK-TENTACLES-ACCEPTANCE.md](BLACK-TENTACLES-ACCEPTANCE.md).

## Resume point

Checkpoint `phase-0-1` passed in its fifth round. Phase 2 is proven in the game (E05). Phase 3 has the lists, scroll, supplier stock,
startup setting and stand-aside rule. Next: saves, unload and return, native overlap, ordinary learning and scroll use, the setting in
the game, metamagic, then the field's edge and dismissal highlight, sound, icons, readability and frame cost. No lock or transaction is
retained.
