# Gun Chemist E3: native cartridge-resolution evidence

Session `gun-chemist-cartridge-resolution` (probe `tools/LoaderCompatHarness/GunChemistCartridgeResolutionProbe.cs`),
`owner-0.33.0`, the KMG-only game copy, fixture `KMCS_AFTER_NORMAL_012_MODONLY.zks`, one launch.

| Session | Candidate | Package SHA-256 | Verdict | Notes |
|---|---|---|---|---|
| 20261214T000935Z | e3-c1 `8378b14ec` | — | FAIL | Initialization failed closed: the validator expected 12 removal levels, but the plan has 13. The plan is now a tested domain object. |
| 20261214T002754Z | e3-c2 `fcea2a5aa` | `c4e667f65cabb891d2f9f62329461efa681d4aaf06c23e666bb8981012397b28` | **PASS** | Below. The DLL is `fa0d45b1…`. |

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
