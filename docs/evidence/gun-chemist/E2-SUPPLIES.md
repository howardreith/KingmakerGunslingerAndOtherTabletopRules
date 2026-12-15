# Gun Chemist E2: native supplies evidence

Session `gun-chemist-supplies` (probe `tools/LoaderCompatHarness/GunChemistSuppliesProbe.cs`), loader profile
`owner-0.33.0`, the KMG-only disposable game copy, fixture `KMCS_AFTER_NORMAL_012_MODONLY.zks`, two fresh processes.
Raw evidence stays in the lab under `runtime-evidence/loader-compat/<session id>/`.

| Session | Candidate | Package SHA-256 | Verdict | Notes |
|---|---|---|---|---|
| 20261213T230252Z | e2-c1 `65a273246` | — | FAIL | The Gun Chemist initialization failed closed: the selector marker buffs had empty fact text. Fixed. |
| 20261213T231423Z | e2-c2 `4479e5c9e` | — | FAIL | Initialization failed closed again: the recipe cost read the runtime set before it was published. Fixed. |
| 20261214T000313Z | e2-c3 `3e5936800` | — | FAIL (probe) | The census's only two references were the two recipes naming their outputs, and the live-stock read used a missing field. The probe was corrected. |
| 20261214T001916Z | e2-c4 `e5ce97624` | `8ec32d6dcfc80543ddf066bcc49e43e26d2f7cba81447e94a56329761f2e6b98` | **PASS** | Below. The DLL is `794a18eb…`. |
| 20261214T024435Z | e2-c5 `822fb4b10` (review F9) | `c0c94864efceb48c32f75ed7a994a77392aeaf7a200379fca645c0764a4005d6` | **PASS** | All checks above again, plus F9 (below). The DLL is `696fc7fe…`. |

## e2-c4 observations

The crafter is the fixture's main character (a conscious, controllable party member), given Gunsmithing and Firearm
Proficiency.

- **Grants.** Both recipes and both selectors are granted.
- **Crafting.**
  - From 100 gp, Craft Flare Cartridges leaves **80 gp and +20 Flare**, and the crafted-this-rest marker is present.
  - The same crafter's Craft Dragon's Breath Cartridges is refused ("Already crafted this rest."). Money stays 80 and no
    Dragon's Breath is created.
  - A non-party character with Gunsmithing is refused ("Only a party member you control can craft.").
- **Selling.** Offering a Flare stack to the vendor's sell list is refused (no sell-list entry, sell price 0). The Paper
  control enters the sell list, and the sell list is empty afterwards.
- **Census.** No component of any of the 85,741 loaded blueprints references either cartridge, apart from the two
  recipes themselves. The live shared-vendor stock was readable but held 0 generated tables in this fixture (no vendor
  visited), so it shows nothing about stocked tables.
- **Reloads.**
  - With Use Flare Cartridges on, a pistol reload loads `kmg.ammunition.flare-cartridge` and debits 1 Flare.
  - Switching Use Dragon's Breath Cartridges on switches Flare off; the selected supply is Dragon's Breath.
  - Dragon's Breath into an empty pistol is refused as incompatible, and nothing is spent.
  - A blunderbuss reload loads `kmg.ammunition.dragons-breath-cartridge` and debits 1.
- **Fresh process (the written save).** Money 80, Flare 19, Dragon's Breath 2, the crafted-this-rest marker, the
  Dragon's Breath selector, and both loaded identities all persist.

Not covered natively here: a second party crafter's separate allowance, rest restoring the allowance, combat and
missing-kit refusals, fault injection after the debit, and stocked vendor tables after a restock. Domain tests cover
the refusal order and the transaction; the rest is scheduled with GC02/GC03.

## e2-c5 observations (review F9)

With Gunsmithing removed from the crafter, Craft Flare Cartridges executed directly was refused ("Requires the
Gunsmithing feat."). Money stayed at 100 gp, Flare at +0, and the Gunsmith's Kit was kept; no crafted-this-rest marker
was set. With Gunsmithing restored, the same recipe again cost exactly 20 gp for 20 Flare.
