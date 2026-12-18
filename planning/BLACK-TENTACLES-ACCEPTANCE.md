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
| E03 | Every session so far | 20 sessions, 14 passed and 6 failed | [Restoration](../docs/evidence/black-tentacles/restoration.json): registry read back equal to its backup, owner saves and installation unchanged, transaction succeeded and lease completed, for each one. Digests bind each row to the runner's records |
| E04 | Same candidate and harness | Session `black-tentacles-mode-end`, `20261218T063901Z-umm-0.31.1-black-tentacles-mode-end`, 133 s: PASS | [Record](../docs/evidence/black-tentacles/mode-end.json). Turn-based mode was switched off 10 ms before the deadline while the seventh round waited for the caster's turn. It opened at that moment; the next step of the clock ended 24 ms after the deadline with no attack. The caster's cooldown was set to place that turn. One transition; the others are Phase 2 |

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
| BT05 | Escape and reentry | not run | D1. E01: no attack after escaping inside; a later pulse caught again | Reentry in the same round in the game |
| BT06 | Friendly fire and attribution | not run | E01: the ally and bystanders were treated like the foe; damage named the wizard | Caster inside the field; summon |
| BT07 | Defenses | not run | D1. E01: current CMD, no save or resistance roll | Immune creature and natural 20 in the game |
| BT08 | Damage | not run | E01: one event per success, none on failure | Physical DR control, range, lethal case |
| BT09 | Restrictions | not run | E01: no movement, -4 Dexterity, -2 attack, no opportunity attacks, all restored on release | Two-hand rule built; native proof pending |
| BT10 | Concentration | not run | D1 for the difficulty | Built; native proof pending |
| BT11 | Paid escape | not run | E01: failure and success each spent one standard action; movement remained | Adjacent enemy to show no provocation |
| BT12 | Check choice | not run | D1 | Mobility route and outsider adjustment in the game |
| BT13 | Cancellation and spam | not run | - | Built, not yet exercised in the game |
| BT14 | Turn-based control | not run | E01: nothing was spent until the player used the ability | Alternatives while held |
| BT15 | Real time and enemy AI | not run | - | Built; native proof pending |
| BT16 | Freedom of Movement | not run | E01 read the native buff components | Not exercised |
| BT17 | Immunity and size | not run | D1 | Not exercised in the game |
| BT18 | Terrain and membership | not run | E01: terrain applied and removed with the field | Boundary, walls, storeys, flight |
| BT19 | Combat modes, pause and transitions | not run | D1. E01: turn-based to real time kept one clock. E04: real time to turn-based, then turn-based off 10 ms before the deadline, lost no round | Pause, delay, and the other transitions in the game |
| BT20 | Caster unavailable | not run | - | Built, not exercised |
| BT21 | Same and different caster overlap | not run | D1, both delivery orders | Not exercised in the game |
| BT22 | Other restraints | not run | - | Not exercised |
| BT23 | Save and fresh load | not run | D1 for the restored state only | Phase 3 |
| BT24 | Unload and return | not run | D1 for skipped rounds only | Phase 3 |
| BT25 | Dispel and dismissal | not run | D1 for the choice of field | Dismissal built; native proof pending. Dispel not exercised |
| BT26 | Relocation and removal | not run | E01: 2 scripted relocations released only the creatures moved | Walking out, death |
| BT27 | Expiry and cleanup | not run | D1. E01: ended 3 ms after the deadline; no hold, terrain, control or view remained | Coincident pulse and repeated casts in the game |
| BT28 | Settings and saves | not run | - | Phase 3 |
| BT29 | Ordinary acquisition | not run | - | Phase 3 |
| BT30 | Scrolls, vendors and optional lists | not run | - | Phase 3 |
| BT31 | Metamagic | not run | - | Phase 3 |
| BT32 | Player information | not run | E01 footage: action bar, status and log | Icons are stand-ins |
| BT33 | Motion and transitions | not run | E01 footage: search, catch, tighten, release and ending | Owner review; final candidate |
| BT34 | Visual readability | not run | E01 footage: one dim stone floor | Other floors, slopes, body sizes |
| BT35 | Isolation and performance | not run | - | Phase 3 |
| BT36 | Compatibility and restoration | not run | E01: restoration verified | Neighbours and optional mods |

## Owner handoff

Mechanical completion, visual review, optional integrations and release qualification are all pending.
