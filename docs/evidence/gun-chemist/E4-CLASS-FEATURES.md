# Gun Chemist E4: native class-features evidence

Session `gun-chemist-class-features` (probe `tools/LoaderCompatHarness/GunChemistClassFeaturesProbe.cs`),
`owner-0.33.0`, the KMG-only game copy, fixture `KMCS_AFTER_NORMAL_012_MODONLY.zks`, one launch.

| Session | Candidate | Package SHA-256 | Verdict |
|---|---|---|---|
| 20261214T003528Z | e4-c1 `d173904af` | `c4722189c0557d332a7ea657147cdf5c097d839b8f963693c8956af48c1b8813` | **PASS** (DLL `7076549d…`) |

## Observations

- **Progression.** Gunsmith is at level 1 and Repeat Fire at level 6. Repeat Fire offers Rapid Reload (Pistol, Musket,
  Blunderbuss) plus the combat-feat option. Chemical Stability and Exploding Bullet are in the native Discovery
  selection.
- **The witness.** A real level-8 Gun Chemist, Intelligence 18: no Throw Anything, no Bombs, no class grit, but it may
  fire, and it has Gunsmithing.
  - The pool read **5** (12 maximum). After the one-time fill at level 1, level-ups raise the maximum without refilling
    until rest, which is the engine's normal resource behaviour (Grit behaves the same). This is recorded as observed,
    not as a defect.
- **Clear Misfire.**
  - It refused a Normal pistol (`NotBroken`).
  - For an infused pistol whose actual state was set Broken with its round loaded, it returned `Allowed` and spent
    **one** use. Afterwards the pistol is Normal, still loaded, and the infusion layer is **Present**.
- **Exploding Bullet.**
  - Armed at the infused reload, it is recorded in the infusion (`modifier=1`, 4d6, DC 18).
  - The direct hit dealt 16 fire (rolled 12 + 4).
  - Every other creature adjacent to the target (four, including two nearby fixture companions) failed Reflex and took
    **8** (GC08), and the distant creature took nothing.
  - The probe's own HP-delta column is unreliable (the target dummies' padding hit points were still settling, which
    gave negative deltas). The product's delivery record above is the authoritative source for the amounts.
- **One live shot per round.** After that live shot, the other infused pistol's shot is refused before any action
  ("… already fired an infused shot this round."), and its layer stays **Present**.

Not covered natively here:
- the starter grant through real character creation (the harness levels without the level-up commit path)
- Repeat Fire's combat-feat branch
- Chemical Stability's threshold
- the transferred non-chemist +4 and explosion contribution
- Scatter and Dead Shot ordnance delivery

These are covered by domain tests and scheduled with GC01/GC06/GC07.

## Review corrections (F5, F6, F8, F10, F11)

| Session | Candidate | Package SHA-256 | Verdict | Notes |
|---|---|---|---|---|
| 20261214T032052Z (`gun-chemist-class-features`) | e4-c2 `bccd36730` | `0af8b3a7ddba96689e383fea54a589051491ce1e1d1aa672de1e4452c867204a` | **PASS** | F10: the exact `Execute(UnitDescriptor)` overload. Clear Misfire refused a Normal pistol and cleared the infused Broken one for 1 use. Exploding Bullet: the direct hit and every adjacent creature took damage, nothing beyond 5 feet (damage taken 34, 25, 28, 0). The DLL is `f6261bc6…`. |
| 20261214T032232Z (`gun-chemist-review-e4`) | e4-c2 | as above | FAIL (observer) | Starter, Clear Misfire orders, Dead Shot and Dragon's Breath passed. The scatter volley did not misfire on every roll: the forced roll is verified against the native d20, which must be seeded per attack. |
| 20261214T035137Z (`gun-chemist-review-e4`) | e4-c3 `c92d0ee40` (observer) | `6dffea9a00eccdfc297a74be8a8f8efe714fdb0509f2d4323f1b51e14d40cd8e` | **PASS** | Below. The DLL is `11bc1579…`. |

Observations (e4-c3):

- **Starter (F8)**, through the product's transaction on real party companions:
  - **Fresh pure Gun Chemist creation.** It was observed on the committed-creation path; the Alchemist's native items were not suppressed. It granted exactly one starter.
  - **First-time 0-to-8 respec.** Exactly one grant.
  - **Existing receipt, original starter absent or transferred.** No grant in either case.
  - **Gunslinger then Gun Chemist, and Gun Chemist then Gunslinger.** One grant each. The later native Gunslinger starter was suppressed by the receipt.
- **Clear Misfire orders (F6).** A real order was queued while paused:
  - **Selector change after the order.** The order acted on the bound main-hand pistol, now Normal; the off-hand pistol stayed Broken; 1 use was spent.
  - **Identical replacement.** The order ended with `Interrupt` and did not act. 0 uses were spent, and both the replacement and the original pistol stayed Broken.
- **Transferred-infusion explosions (F5).** A non-chemist Gunslinger fired a chemist's infused firearm through a Broken-to-Wrecked misfire. Contributions per affected creature:

  | Route | Contributions |
  |---|---|
  | Dead Shot | 4 of 4 |
  | Scatter Shot | 12 of 12 (F11: the runtime's exact 12-target plan, with both witnesses included and 12 seeded rolls of 1) |
  | Dragon's Breath | 8 of 8 |
  | Uninfused explosion (control) | 0 of 4 |
  | Infused Normal-to-Broken misfire (control) | 0, and no explosion |

**Review F14 re-evaluation of the retained e4-c3 rows** (no rerun). The original observer checked only the controls'
zero counters; a caught firing error was stored without failing. The revised assertions were applied to the immutable
`harness-result.json` of session 20261214T035137Z:

| Row | Error | Rounds | Condition | Infusion | Explosion targets | Contributions |
|---|---|---|---|---|---|---|
| Dead Shot | none | 1 → 0 | Broken → Wrecked | Present → Absent | 4 | 4 |
| Scatter Shot | none | 1 → 0 | Broken → Wrecked | Present → Absent | 12 | 12 |
| Dragon's Breath | none | 1 → 0 | Broken → Wrecked | Present → Absent | 8 | 8 |
| Uninfused control | none | 1 → 0 | Broken → Wrecked | none | 4 | 0 |
| Infused non-explosive control | none | 1 → 0 | Normal → Broken | Present → Absent (consumed) | 0 | 0 |

The original verdict was PASS, and the re-evaluated verdict is also **PASS**: both controls demonstrably discharged.
The observer now enforces these checks for future runs.

Still pending acceptance: actual native creation and respec lifecycle (the observer calls the transaction directly), and
a native swarm creature.
