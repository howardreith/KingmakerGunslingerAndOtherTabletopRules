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
