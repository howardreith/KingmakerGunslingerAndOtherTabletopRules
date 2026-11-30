# Steady Aim on rifle and direct blunderbuss attacks

The accepted [musket repair](GUNSLINGER-STEADY-AIM-RANGE.md) established that Steady Aim reads a real musket roll, adds 10 ft to the increment and is consumed by a qualifying hit or miss. NEW-06 left the rifle and direct blunderbuss routes open. This observation uses the registered Steady Aim ability from native Musket Master level-up and real `UnitAttack` orders with the production items. Every row has one attributable, non-misfire roll. The blunderbuss used a direct lead ball and the harness issued no cone or scatter command.

The fixture used RTWP with a fresh level-one Medium actor and Medium hostile in each row. The harness disabled autonomous orders, kept the target in place, set the detached shooter's BAB to 100, supplied one diagnostic lead ball and controlled the d20. Native AC ordinarily differed by eight through the target's natural armor. The rifle miss control added 500 deflection AC, which applied to both ordinary and touch AC. The exact state and whether any Steady Aim state remained were sampled after the native command finished and before the harness interrupted or disposed of the actor.

| Route | Center / edge at resolution | Base / bonus | Roll and AC selected | Steady Aim state |
|---|---:|---:|---|---|
| Advanced rifle, unarmed | 83.00 / 79.72 ft | 80 / 0 ft | Hit, touch 10 | Absent |
| Advanced rifle, armed | 83.00 / 79.72 ft | 80 / +10 ft | Hit, touch 10 | Exact state removed during this roll |
| Advanced rifle, armed miss | 83.00 / 79.72 ft | 80 / +10 ft | Miss, touch 510 | Exact state removed during this roll |
| Blunderbuss, unarmed inside | 8.00 / 4.72 ft | 10 / 0 ft | Hit, touch 10 | Absent |
| Blunderbuss, unarmed outside | 13.00 / 9.72 ft | 10 / 0 ft | Hit, ordinary 18 | Absent |
| Blunderbuss, armed direct shot | 13.00 / 9.72 ft | 10 / +10 ft | Hit, touch 10 | Exact state removed during this roll |
| Blunderbuss, zero grit activation refusal | 13.00 / 9.72 ft | 10 / 0 ft | Hit, ordinary 18 | No state before or after the failed activation or shot |
| One-handed pistol, armed control | 15.00 / 11.72 ft | 20 / 0 ft | Hit, touch 10 | Same state retained through the roll and command |

Stocked actors had 5 grit before and after successful Steady Aim delivery and each subsequent shot. Steady Aim became unavailable while its state was armed. In the zero-grit control the registered command entered the queue and returned `Fail` without starting delivery, arming or changing grit. The next blunderbuss roll still resolved against ordinary AC. The armed and unarmed rifle shots all selected touch AC at the same 83 ft center distance. The range bonus changed from zero to 10 ft when armed and the exact watched state was removed, including on the verified miss. The unarmed blunderbuss at 13 ft reached at an edge distance below 10 ft and resolved against ordinary AC. The armed repeat at the same positions selected touch AC. These observations inform NEW-07.

The selected rifle and direct blunderbuss ability routes now have native evidence under NEW-06. Other weapon deliveries, True Grit, ordinary action cooldowns, turn-based combat, save/load and other buff families remain outside this qualification. The [current register](../planning/GUNSLINGER-REMEDIATION-STATUS.md) tracks remaining decisions.

## Reproduction and identities

Build the development package at `b4c00028a4358ade09fdc0b3dc73d0216113c6eb` with `scripts/Build-Local.ps1 -DevelopmentPurpose tabletop-s2-firearm-observations -DevelopmentTestFilter 'deadeye,archetype-steady-aim'` and the supported local reference bundle. Build the harness at `e4c12580be75adcee11eb9393796660ee1c7e4a5` with `scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1` using the disposable game's `Kingmaker_Data/Managed` and the producer's pinned `artifacts/references/loader`. Include the harness's `Info.json` next to the DLL.

Run `scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1` from the producer worktree with the frozen ZIP, `-CandidateDevelopmentPurpose tabletop-s2-firearm-observations -LoaderProfile umm-0.31.1`, the built harness and the observer worktree's `scripts/compatibility/loader-compat/sessions/tabletop-s2-steady-aim-firearm-routes.json`. The runner copies the `KMCS_AFTER_NORMAL_012_MODONLY.zks` fixture into its disposable profile.

- Package SHA-256 `5d88ffd521c4a312f9df7711260f41de57f3a1e550eb50a0e126b30bf6757ffe`. Product DLL SHA-256 `45716cd6502d5d23d18addecd075f23333637d113b9a63ba64bc61ed43397112`, MVID `33ca6a29-18ef-4691-b8ee-ada69e297642`.
- Harness DLL SHA-256 `9b92c8cbf0b1a31e8e8ce3763798a3fb197bd996545d663bf878a4272d20fac4`. Fixture SHA-256 `0be64b3f58a0e0bea1b4951f0f6d145e27fd72e6da566acbf5b0b4aff8eda249`. The launch log identifies Kingmaker 2.1.7b. The disposable assembly matches the supported reference at SHA-256 `3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb`. The runner reported the Gunslinger product and harness as the active mods.
- Session `20261130T133306Z-umm-0.31.1-tabletop-s2-steady-aim-firearm-routes` passed in 116 seconds, with probe isolation, verified registry readback, all 95 protected owner save files and owner installation integrity. The original session remains failed for stale removal evidence on two unarmed rows. Its lease, registry verification, owner-file verification and cleanup status are preserved in the evidence record.
- The session entry point refused `tabletop-s2-wrong-purpose` for this ZIP with exit 1 before acquiring a lease, creating a journal or launching a game. The earlier paired positive check used the same package, harness and guard with the correct purpose and passed. The attached record identifies that pair separately from the later completed-command run and includes the producer guard's offline check summary.

[Latest native state snapshots, both admission cases and original record digests](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/438491a5dba25baa2c652ba6b3e910bcb1d181e4/docs/evidence/tabletop-followup-s2/steady-aim-command-completion.json) · [Earlier exact route record](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/fa4b14f5d84c10e7f22cfc80656ded28aa927e50/docs/evidence/tabletop-followup-s2/steady-aim-exact-routes.json)
