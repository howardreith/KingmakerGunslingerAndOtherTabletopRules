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

Not covered here:
- **Native UI captures.** Action bar, level-up, inventory, tooltip, feature slots, dark and parchment backgrounds,
  disabled state and overlays have not been captured.
- **Owner visual approval.** Status remains HumanReview NOT_PERFORMED_NONBLOCKING.
- **The `gun-chemist` portrait.** Whether the archetype tooltip would show it is unchecked; it is archived only.
