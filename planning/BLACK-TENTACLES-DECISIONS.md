# Black Tentacles · implementation decisions

Working record for the mission in [BLACK-TENTACLES-MISSION.md](BLACK-TENTACLES-MISSION.md). The mission is the contract.
Each decision names its basis: **source** (decompiled 2.1.7b), **domain** (repository tests), **native** (observed in the
game) or **owner choice**. "Planned" marks work of Phases 2-4 that has not been built.

| Context | Observed value |
|---|---|
| Branch, PR, base | `codex/black-tentacles`, draft PR #301, `origin/master` 54e396dac (v0.0.215) |
| Review | Enrollment `kmg-codex-black-tentacles-20261217221020-1171`, plan `black-tentacles`, checkpoint `phase-0-1` |
| Game and loader | Kingmaker 2.1.7b, pinned UMM 0.31.1 with Harmony12 1.2.0.1 references |
| Collisions | No `tentacle` symbol, key, file or text in the source, ledger, docs or tools at the base commit. No earlier branch, PR or enrollment for this spell. The GUIDs were checked against all 8,013 ledger rows; registration refuses a GUID already in the library |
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

- Without initiative a round opens every six seconds of game time. In the turn order it opens on the first tick of the caster's
  turn, before the caster can act. Game time stands still during a turn, so a turn cannot open two rounds. Native: the proof's
  rounds opened on the caster's turns, then every six seconds after the fight ended, seven in all, and the field ended on its
  deadline.
- **Translation rule (domain: `turn-anchor`).** The next due time is always a game time. Entering turn-based combat part-way
  through an interval waits for the first caster turn at or after it. Leaving continues the interval from the last round. If a
  caster in the order gets no turn for one whole extra round, the game-time schedule opens it.
- A field has as many opportunities as its duration in rounds, counting the cast: seven at CL 7 (domain: `duration`). Delaying
  the caster's turn can cost an opportunity, as it would at the table. It never adds one.
- **Restoration (domain: `restore`).** An area object this process has not ticked, but which has already rolled, was restored.
  Rounds missed while it was unloaded are skipped with no attack, and the current round gets one fresh die. Nothing happens on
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
- **Choice.** Winning faces are counted for the live grapple CMB and for Mobility, including the outsider profile adjustment. Only
  the better one rolls; CMB wins a tie. The skill check ignores the difficulty setting's DC change, because the printed defense is
  a fixed CMD.
- **Native.** Two attempts were issued by the action-bar slot's click handler. A natural 2 failed and a natural 20 succeeded. Each
  spent exactly the standard action. After the success the creature walked 1.6 m with its remaining movement, still inside the
  field, with no new attack. The engine placed the ability in the action bar by itself.
- **Limit.** A bonus that an effect adds only while a Mobility check is being rolled is applied to the roll but is not seen by the
  choice. Reading it would mean raising a rule event twice.
- **Range.** Touch, not Personal. The engine offers its single auto-use slot to Personal abilities, and using it would replace the
  player's own choice. **Planned, Phase 2:** a separate opt-in toggle for real time, and enemy use.

### Other Section 5 choices (planned)

| Topic | Decision |
|---|---|
| Enemy use | A held creature whose attack cannot reach its chosen target issues the same Break Free command from the point where the AI creates that attack (`BlueprintAiAttack.CreateCommand`). Other useful actions keep their own scores |
| Dismissal | One temporary ability for the caster, aimed at a point inside one of the caster's own fields, with the chosen field highlighted |
| Freedom of Movement | The native buffs (read in the game) grant immunity to being held in place and to difficult terrain, and a component that fails every maneuver against the bearer. All of these count as unholdable. A hold already in place then ends automatically at the next paid escape or the next maintenance. The engine does not remove this spell's hold when the buff arrives, because the hold is its own buff; Phase 2 verifies that |
| Other immunity | General maneuver immunity and any native component that makes grapples fail, which is how the game marks such creatures. Swarm and incorporeal cases are verified in Phase 2 |
| Ground | Same storey when nearly level or joined by a walkable slope; line of effect from the centre. The engine's line of effect does not bend around corners as a PF1 spread can |
| Flight | A read-only, optional query of the installed Flight mod. A creature that is truly airborne counts as outside, so landing is an entry |
| Settings, lists, scroll, vendors | Phase 3. The spell is registered but nothing offers it |

## Art route

The shape is original geometry from this repository's code: a centre line per limb, a tube around it and a skin painted in code.
Nothing was imported. Native Entangle art was not used as the main shape, because the project's own prototype already reads as
tentacles. The searching limbs stand in loose clumps with lanes between them. A successful grab raises three separate limbs that
close around the legs, base first. A maintained round squeezes them. An escape loosens the tips first and then sinks them.
A free limb leans away from any creature near it, and sinks when its root would stand underfoot, so a missed creature never looks
held. The first native capture showed exactly that fault, with a tall limb across the creature the spell had missed.

Open art items: Entangle's icon is a temporary stand-in on every blueprint and cannot ship. Native audio, edge marking, frame cost,
and checks on light floors, slopes and stairs are Phase 3.

## Material deviations and open decisions

None proposed so far.

## Candidates and evidence

Candidates are built in a separate, clean producer worktree at the commit they name. Changes to the probe alone rerun an unchanged
candidate. The evidence index is in [BLACK-TENTACLES-ACCEPTANCE.md](BLACK-TENTACLES-ACCEPTANCE.md).

## Resume point

Phases 0 and 1 are complete and submitted as checkpoint `phase-0-1`. Next: Phase 2, starting with the two-hand restriction, the
grapple concentration check, enemy use and the real-time toggle, then dismissal. No lock or transaction is retained.
