# Steady Aim on rifle and direct blunderbuss attacks

The accepted [musket repair](GUNSLINGER-STEADY-AIM-RANGE.md) established that Steady Aim reads a real musket roll, adds 10 ft to the increment and is consumed by a qualifying hit or miss. NEW-06 left the rifle and direct blunderbuss routes open. This observation uses the registered Steady Aim ability from native Musket Master level-up and real `UnitAttack` orders with the production items. Every row has one attributable, non-misfire roll. The blunderbuss used a direct lead ball and the harness issued no cone or scatter command.

The fixture used RTWP with a fresh level-one Medium actor and Medium hostile in each row. The harness disabled autonomous orders, kept the target in place, supplied one diagnostic lead ball and controlled the d20. Native AC ordinarily differed by eight through the target's natural armor. The rifle miss control added 500 deflection AC, which applied to both ordinary and touch AC.

| Route | Center / edge at resolution | Base / bonus | Roll and AC selected | Steady Aim state |
|---|---:|---:|---|---|
| Advanced rifle, unarmed | 83.00 / 79.72 ft | 80 / 0 ft | Hit, touch 10 | Absent |
| Advanced rifle, armed | 83.00 / 79.72 ft | 80 / +10 ft | Hit, touch 10 | Exact state removed during this roll |
| Advanced rifle, armed miss | 83.00 / 79.72 ft | 80 / +10 ft | Miss, touch 510 | Exact state removed during this roll |
| Blunderbuss, unarmed inside | 8.00 / 4.72 ft | 10 / 0 ft | Hit, touch 10 | Absent |
| Blunderbuss, unarmed outside | 13.00 / 9.72 ft | 10 / 0 ft | Hit, ordinary 18 | Absent |
| Blunderbuss, armed direct shot | 13.00 / 9.72 ft | 10 / +10 ft | Hit, touch 10 | Exact state removed during this roll |
| One-handed pistol, armed control | 15.00 / 11.72 ft | 20 / 0 ft | Hit, touch 10 | Same state retained through the roll and command |

Each requested activation was available, the native ability completed delivery, and the state became unavailable to use again while armed. Grit stayed at 5 through activation and the attack in every row. Advanced rifle penetration selected touch AC on both sides of the 80 ft increment comparison, so the native roll's range context and exact state removal establish the benefit and consumption there. The unarmed blunderbuss shot at 13 ft reached the target at an edge distance below 10 ft, yet resolved against ordinary AC at a center distance above 10 ft. The armed repeat at those positions selected touch AC. These results inform NEW-07 without changing the convention.

The selected rifle and direct blunderbuss ability routes now have native evidence under NEW-06. Other weapon deliveries, True Grit, ordinary action cooldowns, turn-based combat, save/load and other buff families remain outside this qualification. The [current register](../planning/GUNSLINGER-REMEDIATION-STATUS.md) tracks remaining decisions.

## Reproduction and identities

Build the development package at `b4c00028a4358ade09fdc0b3dc73d0216113c6eb` with `scripts/Build-Local.ps1 -DevelopmentPurpose tabletop-s2-firearm-observations -DevelopmentTestFilter 'deadeye,archetype-steady-aim'` and the supported local reference bundle. Build the harness at `687887c637b4a1a6f69a725388599a30258dbb01` with `scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1` using the disposable game's managed references and pinned loader references. Include the harness's `Info.json` next to the DLL.

Run `scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1` from the producer worktree with the frozen ZIP, `-CandidateDevelopmentPurpose tabletop-s2-firearm-observations -LoaderProfile umm-0.31.1`, the built harness and the observer worktree's `scripts/compatibility/loader-compat/sessions/tabletop-s2-steady-aim-firearm-routes.json`. The runner copies the `KMCS_AFTER_NORMAL_012_MODONLY.zks` fixture into its disposable profile.

- Package SHA-256 `5d88ffd521c4a312f9df7711260f41de57f3a1e550eb50a0e126b30bf6757ffe`. Product DLL SHA-256 `45716cd6502d5d23d18addecd075f23333637d113b9a63ba64bc61ed43397112`, MVID `33ca6a29-18ef-4691-b8ee-ada69e297642`.
- Harness DLL SHA-256 `8ae7735e1261f54a2f43bdba5f6b7d8edc81b3a73be3b1554599a5085b77f2e2`. Fixture SHA-256 `0be64b3f58a0e0bea1b4951f0f6d145e27fd72e6da566acbf5b0b4aff8eda249`. The runner reported only the Gunslinger product and the harness as active mods.
- Session `20261130T124924Z-umm-0.31.1-tabletop-s2-steady-aim-firearm-routes` passed in 105 seconds. The guard verified probe isolation, registry readback, all 95 protected owner save files and owner installation integrity. The initial run remains failed. It exposed a stale previous removal event in two unarmed records, which the observer now resets per comparison.

[Immutable route observations and original record digests](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/92d44688a1b85d8da1d5cda7455040d6ae029c02/docs/evidence/tabletop-followup-s2/steady-aim-firearm-routes.json)
