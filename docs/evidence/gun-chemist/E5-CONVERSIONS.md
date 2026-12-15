# Gun Chemist E5: native conversions evidence

Session `gun-chemist-conversions` (probe `tools/LoaderCompatHarness/GunChemistConversionsProbe.cs`),
`owner-0.33.0`, the KMG-only game copy, fixture `KMCS_AFTER_NORMAL_012_MODONLY.zks`, one launch.

| Session | Candidate | Package SHA-256 | Verdict | Notes |
|---|---|---|---|---|
| 20261214T011130Z | e5-c1 `2b11469da` (source `edba56d3d`) | `6f7a5361…` | FAIL | Start failed closed: the native bomb abilities were requested with the wrong exact type. Fixed in `24325fda0`. |
| 20261214T015322Z | e5-c2 `2b11469da` | — | FAIL (probe) | Force, Holy, Dispelling and Blinding delivered as designed. The first converted shot missed (the combat-start attack), and the pool ran out after five infusions, so later reloads were ordinary. Fixture fixed. |
| 20261214T020316Z | e5-c3 `2f2d47997` | `e6060211d853b040d6b07de6f72d05baee556383eeadac1695f1cec150cb8b76` | **PASS** | Below. The DLL is `e325b126…`. |

## e5-c3 observations

The witness is a real level-12 Gun Chemist (Intelligence 18: 6d6+4, DC 20) with every converted discovery and native
Precise Bomb. The pool is refilled before each case (fixture).

- **Published.** 9 families and 12 toggles, all in the native Discovery selection and hidden when unavailable. Each
  carries the native name and icon: Acid Bomb, Force Bombs, Holy Bombs, Dispelling Bombs, Blinding Bombs, Tanglefoot
  Bombs, Choking Bomb, Cursed Bomb, Explosive Bombs.
- **Exclusivity.** Switching Force on switched Acid off.
- **One infused shot per conversion, each at a fresh target, a round apart.** Each delivered exactly once.

  | Case | Delivery and rider | Target |
  |---|---|---|
  | Acid | 21+4 = **25 acid**; AcidBombBuff for 1 round | buff present |
  | Force | 15+4 = **19 force** (d4 dice); failed Reflex save | **prone** |
  | Holy | (21+4)/2 = **12 holy** to a neutral target; stagger not applicable (not evil) | |
  | Dispelling | **no packet** (total 0); targeted dispel tried no candidate (the dummy has no spell effect) | |
  | Blinding | 19 fire | BlindnessBuff for 10 rounds |
  | Tanglefoot | 24 fire | TanglefootBuff (Entangled) and TanglefootBombBuff for 10 rounds |
  | Choking | **no packet**; the target **saved** | nausea not observed in this run |
  | Cursed Bomb (Weakness) | 23 fire, on the retry after a first-attempt miss | BestowCurseWeaknessBuff, permanent |
  | Explosive | 23 fire | ExplosiveBombBuff, permanent |

- **Precise Bomb with Exploding Bullet.** The shooter stood next to the target and was **excluded**; the adjacent
  hostile creature failed Reflex and took **10** (the minimum, 6+4).

Not covered natively here, and scheduled with GC08 acceptance in E7:
- Choking's nausea taking hold
- a successful dispel
- Holy against an evil target
- the scatter and Dragon's Breath splash riders
- a real swarm
- the Ifrit leaf in a level-up (the start-up log shows both leaves excluded: `ifritBombDamageExcluded=2`)

## Review corrections (F1-F4, F13) and corrected observer

| Session | Candidate | Package SHA-256 | Verdict | Notes |
|---|---|---|---|---|
| 20261214T033017Z | e5-c4 `65226bf87` + merges | `951f283c…` | FAIL (observer) | Three cases never fired: spread target spots were unreachable within the window, and the next reloads found the pistol still loaded. Force and Holy-evil saved, so their riders were unproven. |
| 20261214T040155Z | e5-c5 (F13 `2f8b17805` + observer) | `f06062c2…` | FAIL (observer) | Every conversion case passed with its rider applied. The Precise shot ran out of ammunition, and the cone also reached a fixture ally that Precise Bomb correctly excluded, which broke an exact count. |
| 20261214T041220Z | e5-c6 `61e15c9f2` | `5f657eed19d0a79bc310e70d607e3d756b4c8a9910885654f7187bdb2b0778e3` | **PASS** | Below. The DLL is `ff52e9ab…`. |

Observations (e5-c6), level-12 Gun Chemist (6d6+4, DC 20).

- **Setup.** One fixed target spot per case. Targets have saving-throw abilities of 1, so only a natural 20 saves, and
  a case is retried after a save or a shot that did not fire.
  - Force took two attempts and Tanglefoot three. The cause was not recorded: the shot helper overwrites the retry
    note.
  - Every rider below was observed applied.
- **Exclusivity.** Force switched Acid off. Dispelling stayed armed with Force; Acid switched Dispelling off, and
  Dispelling switched Acid off.

| Case | Delivery | Observed on the target |
|---|---|---|
| Acid | 24 acid | AcidBombBuff (delayed die) |
| Force | 25 force (d4) | prone |
| Holy, evil target | 24 holy (full) | Staggered |
| Holy, good target | 0 | not staggered |
| Dispelling, three effects (caster levels 12, 7, 3) | no packet (exchanged); one d20 = 12, check 24 | exactly the caster level 12 effect removed, the others kept |
| Dispelling, own effect (F13) | no packet; d20 = 6, check 18 | the chemist's own effect at caster level 25 removed automatically, the foreign one at 26 kept |
| Dispelling with Blinding | no packet; dispel removed the caster level 1 effect | BlindnessBuff |
| Blinding | 23 fire | BlindnessBuff |
| Tanglefoot | 24 fire | TanglefootBuff and TanglefootBombBuff |
| Choking | no packet | ChokingBombBuff (6 rounds) |
| Cursed Bomb (Weakness) | 25 fire | BestowCurseWeaknessBuff |
| Explosive | 23 fire | ExplosiveBombBuff |
| Exploding Bullet with Precise Bomb | 25 fire direct | the shooter excluded; the adjacent hostile creature took 10 |

- **Holy Dragon's Breath with Precise Bomb (F1).**
  - The evil creature took 22 (cartridge 12 plus 10 holy ordnance).
  - The good creature took 6 (saved cartridge, no ordnance).
  - The ally took 6 (cartridge only; Precise Bomb excluded it from the ordnance).

This E5 candidate did not exercise the native swarm, CotW discovery graph or scatter splash riders. The later integrated cases and their exact candidate identities are in the [acceptance ledger](ACCEPTANCE.md).
