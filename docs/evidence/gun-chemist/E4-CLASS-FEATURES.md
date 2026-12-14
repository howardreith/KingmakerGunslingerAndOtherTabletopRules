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
