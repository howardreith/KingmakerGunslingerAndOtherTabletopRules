# Black Tentacles · acceptance record

Outcomes are defined in Section 10 of the [mission](BLACK-TENTACLES-MISSION.md). A row is **passed** only when every branch it needs has
been observed, so at the first checkpoint all 36 are still **not run**. The evidence column shows what already exists.

## Candidate and evidence index

| Field | Value |
|---|---|
| PR, branch, base, checkpoint | #301, `codex/black-tentacles`, 54e396dac, `phase-0-1` |
| Tested product commit | `3ae3ede93` |
| Harness commit | `3ae3ede93` (DLL `ae769588a0a16be541e109919d16dce26929585823e457da0985ea92da5648f5`) |
| Package and DLL SHA-256 | `3eda4317e0919fbb7bc8a7a0f4d27159867177873e913dcee3f6bf8875088e3d` / `bd75ef44745ac9fcb3af73e758985a76611100a3f19f03bf909464faf8e95c7e` |
| Package purpose | `bt-proof-9` (development candidate, never a release) |
| Later commits | Domain tests, and records under `planning/` and `docs/evidence/`, only |
| Game and mods | Kingmaker 2.1.7b, UMM 0.31.1, this mod and the test harness only |

| Key | Producer and environment | Command or scene, duration and result | Proof, restoration and limits |
|---|---|---|---|
| D1 | `3ae3ede93`, domain tests | `Invoke-KmgGate.ps1 -Filter black-tentacles`: 12 of 12 passed | Real encounter and rules code with scripted dice and time. Proves no engine behavior |
| E01 | `3ae3ede93`, disposable game copy | Session `black-tentacles-first-proof`, `20261218T064819Z-umm-0.31.1-black-tentacles-first-proof`, 160 s: PASS | [Trace](../docs/evidence/black-tentacles/first-proof.json), [fight](../docs/evidence/black-tentacles/first-proof.webm), [field's end](../docs/evidence/black-tentacles/first-proof-field-end.webm). Every check lists its die and the creature's CMD. Seeded dice and high hit points; see `fixture` in the trace |
| E02 | Same candidate and harness | Session `black-tentacles-interrupted`, `20261218T064157Z-umm-0.31.1-black-tentacles-interrupted`, 4 launches, 362 s: PASS | [Record](../docs/evidence/black-tentacles/interruption.json). A timeout while recording, a fault in a pending condition and a fault after three hooks. Each drill records what it held when it ended, then a second step finds nothing left and the main character's capacity and injury as found. In the last launch a timeout before recording starts is found to have missed that stage. In every launch, a changed health value or any other leftover put into the clean observation fails the same verdict |
| E03 | Every session so far | 26 sessions, 16 passed and 10 failed | [Restoration](../docs/evidence/black-tentacles/restoration.json): registry read back equal to its backup, owner saves and installation unchanged, transaction succeeded and lease completed, for each one. Digests bind each row to the runner's records |
| E04 | Same candidate and harness | Session `black-tentacles-mode-end`, `20261218T063901Z-umm-0.31.1-black-tentacles-mode-end`, 133 s: PASS | [Record](../docs/evidence/black-tentacles/mode-end.json). Turn-based mode was switched off 10 ms before the deadline while the seventh round waited for the caster's turn. It opened at that moment; the next step of the clock ended 24 ms after the deadline with no attack. The caster's cooldown was set to place that turn. One transition; the others are Phase 2 |
| E05 | `d70872091`, disposable game copy; harness `d70872091` | Session `black-tentacles-combat`, `20261218T081330Z-umm-0.31.1-black-tentacles-combat`, 6 launches, 755 s: PASS | [Record](../docs/evidence/black-tentacles/combat.json). One scene per launch: hands and concentration, automatic escapes, dismissal, defenses, timing, access. See `fixture` in the record |
| E06 | `d70872091`, disposable game copy; harness `23f32d43a` | Session `black-tentacles-persistence`, `20261218T082944Z-umm-0.31.1-black-tentacles-persistence`, 7 launches, 631 s: PASS | [Record](../docs/evidence/black-tentacles/persistence.json). One save, four fresh loads, two journeys, the setting off and on |

The failed sessions, kept as records:

- 033831Z: registration failed, because a component-naming helper accepts only Elemental blueprints. Fixed.
- 034654Z, 035531Z: the fixture's wizard had no prepared slot.
- 035730Z: every step completed, but the probe miscounted tightened rounds and a tutorial window covered the footage.
- 045248Z: the new residue step found leftovers. The fixture's actors were disposed without leaving the engine's lists, so the next
  fight in that launch stalled. The probe now removes them the engine's way. The step also counted brains instead of comparing them.
- 045933Z: the shared fixture could not create a second hostile in one launch. Each drill now has its own launch.

Held bystanders are sometimes released as departed. The recorded positions explain it: the prologue's own script moves each of them at
once to the same point 11.2 m beyond the edge. No held creature walked. The script also removes some bystanders from the area, held or
not, so a hold on one of those ends with no release event in the trace.

## Viewing guide

In `first-proof.webm` the wizard at the right casts. The ranger in the middle is caught and the foe in the pale robe is missed by the
same roll. The ranger's first Break Free fails and the coil stays. The next round tightens it. The second Break Free succeeds, the
coil opens and sinks, and the ranger steps away inside the field. The next round then catches the ranger again,
which is a new attack; the trace gives its time and die. `first-proof-field-end.webm` shows the whole field letting go and retracting.

## Coverage

| ID | Scenario | Status | Evidence so far | Remaining |
|---|---|---|---|---|
| BT01 | Arithmetic and caster modifiers | not run | D1. E01 used +12 and +17 at CL 7 | A second caster level and unrelated caster stats in the game |
| BT02 | Shared roll and independent casts | not run | D1. E01: 7 dice for 7 rounds, shared by 35 checks over creatures with CMD 6 to 40 | Two casts at once in the game |
| BT03 | Catch and maintenance | not run | D1 covers every branch. E01: 8 catches, 7 misses, 20 maintained; no maintenance failed, so that branch is D1 only. Releases seen: Departed 2, Escaped 1, FieldEnded 4 | Immobilized victim |
| BT04 | Spawn and entry | not run | D1. E01: initial occupants once each | An empty cast in the game |
| BT05 | Escape and reentry | passed | D1. E01: no attack after escaping inside; a later pulse caught again. E05: walking out and back in one round was one new attack with the same die | - |
| BT06 | Friendly fire and attribution | not run | E01: the ally and bystanders were treated like the foe; damage named the wizard. E05: the wizard was caught by its own field | Summon |
| BT07 | Defenses | passed | D1. E01: current CMD, no save or resistance roll. E05: a natural 20 did nothing to a swarm, an incorporeal creature or Freedom of Movement | No separate observation of provocation by the tentacles; they have no attack that could provoke |
| BT08 | Damage | not run | E01: one event per success, none on failure. E05: damage reduction that stopped a physical blow did not touch the tentacles; a fatal squeeze was one event and released the body | Range over many events |
| BT09 | Restrictions | passed | E01: no movement, -4 Dexterity, -2 attack, no opportunity attacks, all restored on release. E05: one-handed attacks work, a second weapon is left out, a greatsword is refused at no cost and works again afterwards | Invisibility bonus: source only |
| BT10 | Concentration | not run | D1. E05: one check each at DC 25 (third level) and 23 (first level); failure by one lost the spell, success cast it; the engine's own check for damage stayed separate; none when free | Spell-like ability and scroll |
| BT11 | Paid escape | not run | E01: failure and success each spent one standard action; movement remained | Adjacent enemy to show no provocation |
| BT12 | Check choice | not run | D1 | Mobility route and outsider adjustment in the game |
| BT13 | Cancellation and spam | passed | D1. E05: a cancelled order rolled and cost nothing; two clicks were one paid attempt; a dismissal whose field ended first cost nothing and ended no other | - |
| BT14 | Turn-based control | not run | E01: nothing was spent until the player used the ability | Alternatives while held |
| BT15 | Real time and enemy AI | passed | E05: the switch is off at first, waited for the player's attack, paid once per round and stopped when free. A bandit's own brain paid for one attempt in real time and in turns | One enemy type |
| BT16 | Freedom of Movement | passed | D1. E05: active before, it stopped a natural 20 and the slow ground; gained during a hold it changed nothing at once, made the next paid escape certain without a roll, and the next round let go without damage | The engine does not remove the hold by itself |
| BT17 | Immunity and size | passed | D1. E05: rat swarm and an incorporeal giant not held by a natural 20; a Large troll was | Unrelated immunities: undead, cold and trip immunity on the giant played no part |
| BT18 | Terrain and membership | not run | E01: terrain applied and removed with the field | Boundary, walls, storeys, flight |
| BT19 | Combat modes, pause and transitions | not run | D1. E01, E04: both mode changes kept one clock, also 10 ms before the deadline. E05: nothing moved during eight paused seconds; three delayed turns gave seven rounds in their windows | Combat ending with a round held |
| BT20 | Caster unavailable | passed | E05: the caster fell unconscious and then died; rounds, name, hold and deadline were unchanged | - |
| BT21 | Same and different caster overlap | not run | D1, both delivery orders | Not exercised in the game |
| BT22 | Other restraints | passed | E05: escaping left a native web in place, and removing the web left the tentacles' hold | Monster holds: separate effects by construction |
| BT23 | Save and fresh load | passed | D1. E06: the save changed nothing in the running game. A fresh process had the same field, time, die, hold, hit points and controls. An entry met the saved die, the escaped creature stayed free until the next round, and the field ended on its own deadline | Combat saves are the engine's own refusal |
| BT24 | Unload and return | passed | D1. E06: a real journey and return brought no attack and no die; the field went on. After 60 skipped seconds it was gone with everything it had given | - |
| BT25 | Dispel and dismissal | passed | D1. E05: a failed native dispel changed nothing, a successful one ended everything; the caster ended the nearer of two fields for one standard action without provoking | Highlighting the chosen field is not built |
| BT26 | Relocation and removal | not run | E01: scripted relocations released only the creatures moved. E05: walking out and a death cleaned only their own state | Teleport and removal from the area |
| BT27 | Expiry and cleanup | not run | D1. E01: ended 3 ms after the deadline; no hold, terrain, control or view remained | Coincident pulse and repeated casts in the game |
| BT28 | Settings and saves | passed | D1. E06: switched off in the settings panel and restarted, no list offers the spell and new casts are refused, while the saved field finished normally and the stock row stayed. On again: each list has it once | The supplier's saved stock is BT30 |
| BT29 | Ordinary acquisition | not run | E05: Wizard, Sorcerer, Magus and every matching school list carry it once at level 4; lists that exclude conjuration do not | Learning and casting through the ordinary screens |
| BT30 | Scrolls, vendors and optional lists | not run | E05: scroll at level 4, caster level 7, 700 gp, one supplier row | Everything a player does with it |
| BT31 | Metamagic | not run | - | Phase 3 |
| BT32 | Player information | not run | E01 footage: action bar, status and log | Icons are stand-ins |
| BT33 | Motion and transitions | not run | E01 footage: search, catch, tighten, release and ending | Owner review; final candidate |
| BT34 | Visual readability | not run | E01 footage: one dim stone floor | Other floors, slopes, body sizes |
| BT35 | Isolation and performance | not run | - | Phase 3 |
| BT36 | Compatibility and restoration | not run | E01: restoration verified | Neighbours and optional mods |

## Owner handoff

Mechanical completion, visual review, optional integrations and release qualification are all pending.
