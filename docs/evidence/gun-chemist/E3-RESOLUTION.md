# Gun Chemist E3: native cartridge-resolution evidence

Session `gun-chemist-cartridge-resolution` (probe `tools/LoaderCompatHarness/GunChemistCartridgeResolutionProbe.cs`),
`owner-0.33.0`, the KMG-only game copy, fixture `KMCS_AFTER_NORMAL_012_MODONLY.zks`, one launch.

| Session | Candidate | Package SHA-256 | Verdict | Notes |
|---|---|---|---|---|
| 20261214T000935Z | e3-c1 `8378b14ec` | — | FAIL | Initialization failed closed: the validator expected 12 removal levels, but the plan has 13. The plan is now a tested domain object. |
| 20261214T002754Z | e3-c2 `fcea2a5aa` | `c4e667f65cabb891d2f9f62329461efa681d4aaf06c23e666bb8981012397b28` | **PASS** | Below. The DLL is `fa0d45b1…`. |
| 20261214T025512Z | e3-c3 `3db821ffe` | `c258103b…` | FAIL (observer) | The cone's applied total covered five creatures (including fixture companions); only two dummies were measured. |
| 20261214T031132Z | e3-c4 `170378aa7` | `ab016e9a…` | FAIL (observer) | Fixture companions' damage taken did not match their applied amounts (38 of 40, likely absorbed protections). The comparison is now restricted to the controlled dummies. |
| 20261214T034422Z | e3-c5 `dee347438` | `50f0dc634cf60c8d4b0251d80d1c3a4bb01c0d2e767fb0d518f795065122beac` | **PASS** | Flare and Dragon's Breath as before. The two dummies' damage taken (10 + 10) equals their applied amounts (20). The DLL is `0109f1d8…`. |

## Review F7: turn-based Dragon's Breath (`gun-chemist-dragons-breath-turn-based`)

| Session | Candidate | Package SHA-256 | Verdict | Notes |
|---|---|---|---|---|
| 20261214T025729Z | e3-c3 `3db821ffe` | `c258103b…` | FAIL (observer) | The refusal held. The earlier load's infusion then legitimately expired across turns, so the fired cone carried none. The cancellation came through native availability, not the logged queued-order hook. |
| 20261214T031315Z | e3-c4 `170378aa7` | `ab016e9a359749193a38d3cdcb531fb6f883318d011813fe5813522d5f5b6d05` | **PASS** (first-attempt success path only) | Below; the first firing attempt succeeded, so this run does not prove misfire recovery. The DLL is `d010848c…`. |
| 20261214T145452Z | e3-c6 `85ea1d2d5` (review F12 observer) | `319aa7e3bdd2e367b05b232b8f041f5e5b932140be2e48ec24eb84b033e90e91` | **PASS** | Misfire recovery: two seeded misfires, then a seeded success (below). The DLL is `9da7326d…`. |

Observations (e3-c4), real turn-based combat, a level-8 Gun Chemist (Intelligence 14):

- **Round 2, round allowance already used.**
  - The ability's availability providers refused.
  - The real order ended with `Interrupt` and did not act.
  - The turn kept its standard action, and the Blunderbuss kept its Dragon's Breath load and **Present** infusion.
  - No cone resolved, and the execution backstop was not reached.
- **Round 3, fresh infused load.** The first genuine attempt fired, so no misfire retry was needed.
  - The order acted, the standard action was spent, the load was expended and the infusion consumed.
  - Faces 6 and 4 gave a cartridge packet of 12 at DC 18, plus 6 ordnance to each creature.
  - The two dummies' damage taken (18 + 18) equals the resolution's applied amounts (36).


## e3-c2 observations

The witness is a real level-8 Gun Chemist (native level-up with the archetype), Intelligence 14.

- **Savant.** Three Cartridge Savant ranks (levels 2, 5 and 8), no Poison Resistance or Poison Immunity, cartridge DC
  **18**.
- **Flare** (pistol, product reload with Use Flare on, forced natural 19 hit, the first attempt fired):
  - The base hit was halved **exactly once**.
  - Resolution `flare;dc=18`: the direct target was **Blinded**; each creature within 20 feet saved once, and was
    Dazzled on a failure or unaffected on a success. A creature 12 metres away was untouched.
  - The burst also reached the fixture's nearby companions. They are creatures in the area, which is tabletop-correct.
- **Cone refusals.** Scatter Shot with a Flare load is refused ("A Flare Cartridge can only be fired at a single
  target."), and the load is kept.
- **Dragon's Breath ordinary shot.** It is refused ("Fire a Dragon's Breath Cartridge with the Dragon's Breath
  action.").
- **Dragon's Breath, seeded shared faces 3 and 5.**
  - Savant +2, packet 10, DC 18, five creatures in the cone, one Reflex save each.
  - Each took 10, except one fixture "Adventurer" that took 0. That unit's protection was not examined.
  - The round was expended once.
- **Dragon's Breath, seeded faces 1 and 5.** A misfire: no damage to anyone, the round expended, and the Blunderbuss
  became **Broken** (the existing condition pipeline). No explosion applies from Normal.

Not covered natively here: an infused cone's minimum ordnance, a Broken-to-Wrecked explosion from a die misfire, the
upper Savant breakpoints and the cap (covered by domain tests), immunity cases, and an empty cone.

Observations (e3-c6, review F12), real turn-based combat. The fixture refilled the pool to 10 after levelling. Each
fresh reload attached an infusion: uses went 9, then 8, then 7 before each load, and every load was Present.

| Turn | Planned faces | Classification | Observed |
|---|---|---|---|
| Round 2 | none | refused | Allowance used; the order was interrupted and did not act. The standard action, the load and the infusion were kept. |
| Round 3 | 1 + 4 | misfire | Committed discharge counted (+1) and the misfire counted (+1). The order acted and the standard action was spent. Load 0, infusion consumed, Blunderbuss **Broken**, no cone damage. |
| Round 4 | 3 + 1 | misfire | The same outcomes after the fixture restored the Blunderbuss to Normal and loaded it fresh. |
| Round 5 | 6 + 4 | success | Infused cone, packet 12 at DC 18, plus 6 ordnance each. The two dummies' damage taken (18 + 18) equals the resolution's applied 36. |

The dice were seeded by a harness-only prefix as Dragon's Breath execution began; the product's counters and rules
are unchanged.
