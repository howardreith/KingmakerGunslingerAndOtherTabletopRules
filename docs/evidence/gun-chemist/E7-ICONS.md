# Gun Chemist E7: native icon evidence

Session `gun-chemist-icons` (probe `tools/LoaderCompatHarness/GunChemistIconsProbe.cs`), `owner-0.33.0`, the KMG-only
game copy, one launch.

| Session | Candidate | Package SHA-256 | Verdict |
|---|---|---|---|
| 20261214T160319Z | e7-c1 `1277526d8` | `45c7d514ee67d33bf4da453accd8d56ee37d600b1079f628b7b1105c4255b8d7` | **PASS** (DLL `054fafb2…`) |

Observations: the paintings are **correctly bound in the running game**. Their appearance in the actual UI surfaces is
not yet captured; see "Not covered here".

- **Sprites.** All **19 of 19** exact Gun Chemist consumers carry the very sprite object that `ProjectAssetIcons` caches
  for their key, at 128 x 128. The late `OwnedIconAssignments.ApplyGunChemist` binding therefore replaced every interim
  donor sprite.
- **Installed files.** Each of the ten installed `assets/icons/<key>.png` files has exactly the canonical export's
  SHA-256, as recorded in the production manifest.

The initial cache check established the bindings. Integrated c7 session 20261215T021133Z then recorded 21 actual 1920 × 1080 destination views, including the archetype tooltip, progression, discovery selection, availability states, selected infusion and supply controls, parchment item comparisons and a legal loaded cone preview. Cancelling the preview kept the exact load. The native archetype row and tooltip present selection chrome, text and statistics. The supplied portrait stays archived. Howie retains visual review. [Integrated acceptance ledger](ACCEPTANCE.md)
