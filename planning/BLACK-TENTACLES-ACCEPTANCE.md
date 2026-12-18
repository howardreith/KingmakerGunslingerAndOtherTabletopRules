# Black Tentacles · acceptance record

Outcomes are defined in Section 10 of the [mission](BLACK-TENTACLES-MISSION.md). A row is **passed** only when every branch it needs has
been observed, so at the first checkpoint all 36 are still **not run**. The evidence column shows what already exists.

## Candidate and evidence index

| Field | Value |
|---|---|
| PR, branch, base, checkpoint | #301, `codex/black-tentacles`, 54e396dac, `phase-0-1` |
| Tested product commit | `ff1e1bc3c` |
| Harness commit | `b8ae3a71b` (probe source only; DLL `721e76a17045540d64b3171e369c680ce6ef55e68bee2b7890efad59530ad4c9`) |
| Package and DLL SHA-256 | `68298c3f22095c06ff4759489bb02f14a091f1956c11629fc6da8dd859cac1cf` / `970b9ca9946a826b224727d77eb9b20c65cb840c93806e9475ed35e160620931` |
| Package purpose | `bt-proof-5` (development candidate, never a release) |
| Later commits | Records under `planning/` and `docs/evidence/` only |
| Game and mods | Kingmaker 2.1.7b, UMM 0.31.1, this mod and the test harness only |

| Key | Producer and environment | Command or scene, duration and result | Proof, restoration and limits |
|---|---|---|---|
| D1 | `ff1e1bc3c`, domain tests | `Invoke-KmgGate.ps1 -Filter black-tentacles`: 12 of 12 passed | Real encounter and rules code with scripted dice and time. Proves no engine behavior |
| E01 | `ff1e1bc3c`, disposable game copy | Session `black-tentacles-first-proof`, `20261218T042657Z-umm-0.31.1-black-tentacles-first-proof`, 154 s: PASS | [Trace and restoration](../docs/evidence/black-tentacles/first-proof.json), [fight](../docs/evidence/black-tentacles/first-proof.webm), [field's end](../docs/evidence/black-tentacles/first-proof-field-end.webm). Seeded dice and high hit points; see `fixture` in the trace |

Earlier native runs, kept as records: 033831Z failed at registration (a component-naming helper that accepts only Elemental
blueprints; fixed). 034654Z and 035531Z failed because the fixture's wizard had no prepared slot. 035730Z completed every step but the
probe miscounted tightened rounds, and a tutorial window covered its footage. 040317Z and 041334Z passed on earlier candidates, and
042257Z on this one. The last run repeats 042257Z with every creature's position recorded, because some held bystanders had been
released as departed. The positions explain it: the prologue's own script moved each of them at once to the same point 11.2 m beyond the
edge. No held creature walked.

## Viewing guide

In `first-proof.webm` the wizard at the right casts. The ranger in the middle is caught and the foe in the pale robe is missed by the
same roll. The ranger's first Break Free fails and the coil stays. The next round tightens it. The second Break Free succeeds, the
coil opens and sinks, and the ranger steps away inside the field. The fight then ends on the round boundary, and the new round's roll
catches the ranger again, which is a legitimate new attack. `first-proof-field-end.webm` shows the whole field retracting.

## Coverage

| ID | Scenario | Status | Evidence so far | Remaining |
|---|---|---|---|---|
| BT01 | Arithmetic and caster modifiers | not run | D1. E01 used +12 and +17 at CL 7 | A second caster level and unrelated caster stats in the game |
| BT02 | Shared roll and independent casts | not run | D1. E01: one die per round across mixed defenses, mixed catch and maintenance, and later arrivals | Two casts at once in the game |
| BT03 | Catch and maintenance | not run | D1. E01: catch, miss, maintenance and release by each route | Immobilized victim |
| BT04 | Spawn and entry | not run | D1. E01: initial occupants once each | An empty cast in the game |
| BT05 | Escape and reentry | not run | D1. E01: no attack after escaping inside; a later pulse caught again | Reentry in the same round in the game |
| BT06 | Friendly fire and attribution | not run | E01: the ally and bystanders were treated like the foe; damage named the wizard | Caster inside the field; summon |
| BT07 | Defenses | not run | D1. E01: current CMD, no save or resistance roll | Immune creature and natural 20 in the game |
| BT08 | Damage | not run | E01: one event per success, none on failure | Physical DR control, range, lethal case |
| BT09 | Restrictions | not run | E01: no movement, -4 Dexterity, -2 attack, no opportunity attacks, all restored on release | Two-hand rule not built |
| BT10 | Concentration | not run | - | Not built |
| BT11 | Paid escape | not run | E01: failure and success each spent one standard action; movement remained | Adjacent enemy to show no provocation |
| BT12 | Check choice | not run | D1 | Mobility route and outsider adjustment in the game |
| BT13 | Cancellation and spam | not run | - | Built, not yet exercised in the game |
| BT14 | Turn-based control | not run | E01: nothing was spent until the player used the ability | Alternatives while held |
| BT15 | Real time and enemy AI | not run | - | Not built |
| BT16 | Freedom of Movement | not run | E01 read the native buff components | Not exercised |
| BT17 | Immunity and size | not run | D1 | Not exercised in the game |
| BT18 | Terrain and membership | not run | E01: terrain applied and removed with the field | Boundary, walls, storeys, flight |
| BT19 | Combat modes, pause and transitions | not run | D1. E01: turn-based to real time kept one clock | Pause, and real time to turn-based |
| BT20 | Caster unavailable | not run | - | Built, not exercised |
| BT21 | Same and different caster overlap | not run | D1, both orders | Not exercised in the game |
| BT22 | Other restraints | not run | - | Not exercised |
| BT23 | Save and fresh load | not run | D1 for the restored state only | Phase 3 |
| BT24 | Unload and return | not run | D1 for skipped rounds only | Phase 3 |
| BT25 | Dispel and dismissal | not run | - | Dismissal not built |
| BT26 | Relocation and removal | not run | E01: four scripted relocations each released that creature only | Walking out, death |
| BT27 | Expiry and cleanup | not run | D1. E01: ended on the deadline; no hold, terrain, control or view remained | Coincident pulse and repeated casts in the game |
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
