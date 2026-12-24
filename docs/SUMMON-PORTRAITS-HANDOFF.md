# Summon portraits: handoff

Branch `codex/summon-portraits`, from `b7b3d5948` (v0.0.217). Not merged, released, tagged or installed into the player's
game. **Visual approval of the artwork is pending the owner**; no check below grants it.

- **Reviewed source:** `26178f0f3`. Later commits change only this file.
- **Review:** self-review in rounds by a fresh reviewer at each milestone, as the owner asked. The agent-review controller was
  not used and holds no enrollment for this work.
- **Pull request:** #318, a draft for the owner.
- **Evidence:** the DATA sessions are in the lab's `runtime-evidence/loader-compat`, the laptop sessions in
  `private/summon-portraits/laptop-evidence`, each in a folder that starts with the time stamp used below.

## What was wrong

| Problem | Confirmed cause | Kind |
|---|---|---|
| Deva, Movanic showed a helmet | The native unit has no picture of its own. The initiative tracker asks `Unit.Portrait`, gets nothing and shows the stock enemy icon for the creature's challenge rating (`GetEnemyPicture`), `EquipIcon_Head`. Seen in the unfixed game. | Defect |
| Axiomite showed a Mite | The native summon's blueprint carries the Mite's portrait. Seen in the unfixed game. | Defect |
| Nalfeshnee lacked consumer records | The authoring manifest listed no consumers for its picture; it has two. The game was not affected. | Record defect |
| 27 paintings, 20 frames | Art review: hard to recognise at tracker size, or cut by the shared centre column. | Art preference |

## What changed

- **Tracker** (`SummonTrackerPortraitPolicy.cs`, `SummonTrackerPortraitPatch.cs`, `ExpandedSummoningPortraitBuilder.cs`):
  two display-only postfixes, on the tracker view model's `Portrait` getter and on `InitiativeTrackerPortraitZone.SetUnit`.
  They act only while Expanded Summoning is on, for a unit with no portrait set on it, whose summon buff names one of this
  mod's own entries (Movanic 2 spell + 8 class, Axiomite 3 + 12), and only while the game's own picture is the missing or
  Mite one. No blueprint, save, unit setting or shared picture is written.
- **Art:** 27 PNGs replaced from the supplied paintings through the existing exporter. The other 121 are byte-identical.
- **Frames:** 20 creatures have their own left edge in `SummonPortraitPolicy.LeftEdges`. For six of them only the frame changed:
  Bulette 25, Crocodile 4, Deinonychus 23, Dire Rat 28, Monitor Lizard 3, Pteranodon 7. All others keep 15.
- **Records:** Nalfeshnee's two consumers in the authoring manifest, the new hashes in both icon manifests, and the 11 protected pins of `icon-catalog.json` with a reason each: Owlbear, Shambling
  Mound, Giant Flytrap, Purple Worm, Dust, Ice, Magma, Ooze, Salt and Steam Mephit, Tiger.
- **Test tools:** the `summonPortraits` observer and four `summon-portraits-*` sessions. The session launcher's Steam Cloud
  check now also accepts the account-wide off switch, only where the game has no setting of its own.

### Changed pictures

SHA-256, first 16 digits; full values are in the manifests. The left edge is in pixels of the 128-pixel picture.

| Creature | Old PNG | New PNG | Left edge |
|---|---|---|---:|
| Ape | `a232e33fb6d1e491` | `94582fb39aba798f` | 15 |
| Dire Ape | `92ae297cd83269ff` | `ea39747f5572d6f4` | 20 |
| Dire Crocodile | `77a7395a6fe17e15` | `e1ef38f060dfd3e5` | 2 |
| Dust Mephit | `805eba6909b5ab08` | `485f3012dffa0663` | 15 |
| Fire Beetle | `8cf768ad12c58ad8` | `37d5c649ead1ea6d` | 18 |
| Giant Ant (Drone) | `61c529722f74f148` | `b0b5149a65dde16e` | 6 |
| Giant Ant (Soldier) | `7a8c26c35d1dd639` | `3cfd3351e426a980` | 5 |
| Giant Ant (Worker) | `2d37bc50cd2fcb19` | `177a44274616794a` | 26 |
| Giant Crab | `f5d2496f8b9bb100` | `1f07b840e7b0cf57` | 15 |
| Giant Flytrap | `ac8efbf7cc54e781` | `0683621dc2f37224` | 15 |
| Giant Scorpion | `91f309af50d8a523` | `7584e0d7cc7dc498` | 15 |
| Giant Stag Beetle | `4e8ff343aefdd5f8` | `7cd7fe95783f4cb0` | 9 |
| Girallon | `beac44a33d67a741` | `3cf8f72cf61ff727` | 15 |
| Glabrezu | `f69dee9fc9bbd733` | `791337a3636b80ba` | 15 |
| Ice Mephit | `075d04d41a82300a` | `ecfb598f3e118e50` | 10 |
| Magma Mephit | `b9bf70f00c90ca5f` | `84228696f0a08ebc` | 21 |
| Nalfeshnee | `e7dbde2cf744d56b` | `e79d6f2926c8e336` | 15 |
| Ooze Mephit | `05b85958c8cf4693` | `3c3d10051fcf72b2` | 9 |
| Owlbear | `3b43da63e97f4f57` | `a7eb5b610e790376` | 19 |
| Purple Worm | `cb235f3f9fbb4e86` | `190907bf65ea3a3b` | 15 |
| Salt Mephit | `06dd69fadd0baf90` | `b92a6fab714ce837` | 19 |
| Shadow Mastiff | `0448be750969434b` | `febf4c6f2d34ac7f` | 15 |
| Shambling Mound | `ada7978d2a31da03` | `f4dd51bfe69e8ba2` | 15 |
| Steam Mephit | `10df7e50b2650cc6` | `05f0bd25c3f1e627` | 15 |
| Tiger | `0c2c7447cf4c8559` | `291b987ce2703817` | 20 |
| Vrock | `80ba028c4405dfd2` | `26c8430ccfad568f` | 9 |
| Xill | `eb8673752c7e26c9` | `0a0015b8e7d9a45d` | 15 |

## Native creatures

"Shows" is the sprite read from the visible tracker slot bound to that exact unit, waiting and on its own turn. One exception:
in the unfixed game Movanic Deva was read on its own turn only; its waiting helmets are in the screenshot of that run.

| Creature | Shows in the unfixed game (`145850Z`) | Action | Shows now | Evidence now |
|---|---|---|---|---|
| Movanic Deva | `EquipIcon_Head` | Fixed for this mod's entries | `KMG_SummonPortrait_movanic-deva` | `170440Z`, `175021Z`, `180516Z` |
| Axiomite | `Mite` | Fixed for this mod's entries | `KMG_SummonPortrait_axiomite` | `170440Z`, `175021Z`, `180516Z` |
| Soul Eater, Frost Giant, Redcap, Bogeyman, Thanadaemon, Mite, Manticore, Nereid | Their own portraits | Kept | Unchanged | `170440Z`, `175021Z` |
| Hamadryad | `Dryad` | Kept: a working native portrait | Unchanged; owner may want to look | `170440Z`, `175021Z` |
| Astral Deva, Trumpet Archon | Not run | Kept: this mod's existing portraits | `KMG_SummonPortrait_astral-deva`, `KMG_SummonPortrait_trumpet-archon` | `175021Z` |
| Races Unleashed spiders: Giant Crab Spider, Giant Black Widow, Ogre Spider, Giant Tarantula | Not run | Kept: no defect found | `GiantSpider`, the same for all four; owner may want to look | `184705Z` |

Controls that must not change, and did not: the game's own Summon Monster VIII and its scroll (helmet), the original Axiomite
summon (Mite), plain copies of both creatures, a portrait chosen for the unit, Summon Elemental and Triton Portal.

## Limits

- The fix recognises a summon by its summon buff. If the tracker redraws after the buff ends and before the creature leaves,
  the game's own picture shows. This was seen in one test session (`153001Z`), on two Movanic Devas: one whose summon had
  already ended when turn-based mode opened, and one dismissed in combat that the test's Immortality held in place. Once the
  test let it leave, a dismissed Movanic Deva went from its own picture straight to gone (`170440Z`, `175021Z`).
- Ambiguous routes: none. `menu-routes` matches every published route to its audited creature, in both directions.
- If another mod changes only the Mite's portrait, Axiomite is left alone.
- Natural expiry, for example at a turn change, was not run; dismissal was.
- **Class gap:** of the 20 class entries for the two fixed creatures, two were cast: the Monster Tactician's Movanic Deva at
  tier 8 and Axiomite at tier 6. No Summoner, Master Summoner or Occultist entry was, and neither was Axiomite from Summon
  Monster VIII. The same code serves them all, but only the `tracker-fallback` test covers the ones not cast. A plain
  test caster cast every entry; what each class can select in play is not claimed here.
- The tracker's guard for a summon buff that names one creature on a different unit was tested in code, never in the game.
- For the spiders, one original and one generated entry per species was cast, not every quantity. Races Unleashed was 1.0.11.
- The tests lengthen a summon that would end within a minute, because the plain caster has no class levels. This affects the
  Monster Tactician entries only, so their real duration is not shown.
- A preserved class cast and a unit with a custom image file as portrait were checked by code and policy tests, not in play.
- Shambling Mound looks pale in the turn-order captures, probably the game's hover highlight. The picture bound to its slot
  is the correct one.

## Test results

DATA is the owner's main PC and the laptop is HOWARD-LAPTOP. Each portrait session starts several fresh games from a separate
copy of the game, with only this mod and the test tool (plus Races Unleashed for the spiders), on Unity Mod Manager 0.32.4.
After every session below, the owner's saves and installed game were verified unchanged.

- **native:** the two fixed creatures, the other native creatures, and the controls listed above, including a dismissal.
- **lifecycle:** repeated, 1d3, Celestial and Fiendish summons; a dismissal; then a save, a load in a new process, and the
  same save with Expanded Summoning switched off. Every picture was right after the load. With the module off, the game's own
  helmet and Mite return, as intended.
- **art:** all 33 creatures with a new painting or frame, each read in the tracker while waiting and on its own turn.
- **spiders:** the optional Races Unleashed spiders.

| Session | Machine | Commit | Result | Launches, seconds |
|---|---|---|---|---|
| `20261224T145850Z` native, **unfixed game** | DATA | `14bb3b2be` | FAIL | 188 F, 172, 153 |
| `20261224T153001Z` native | DATA | `05d9a1b35` | FAIL | 126 F, 97, 102, 117 |
| `20261224T170440Z` native | DATA | `05d9a1b35` | **PASS** | 162, 123, 133, 149 |
| `20261224T171437Z` lifecycle | DATA | `05d9a1b35` | FAIL | 191 F, 83, 95, 94 |
| `20261224T175021Z` native, run 51634923902 | Laptop | `51293837b` | **PASS** | 202, 133, 121, 130 |
| `20261224T180516Z` lifecycle, run 51639657236 | Laptop | `51293837b` | **PASS** | 197, 101, 127, 118 |
| `20261224T182224Z` art, run 51642216743 | Laptop | `51293837b` | **PASS** | 135, 137, 137 |
| `20261224T183052Z` spiders, run 51644210012 | Laptop | `51293837b` | FAIL | 98 F |
| `20261224T184705Z` spiders, run 51645232903 | Laptop | `26178f0f3` | **PASS** | 136 |

F marks the launch that failed. Why each one failed:

- **Unfixed game:** the helmet, as expected. Two test faults as well: the Monster Tactician entry could not be cast, and no
  waiting slot was read.
- **`153001Z`, on the product candidate:** the Monster Tactician's Movanic Deva showed the helmet, and a dismissed one stayed in
  its slot and showed the helmet too. Both came from the test. The plain caster has no class levels, so the Tactician's summon
  lasted zero seconds and had already lost its summon buff, and the test's Immortality kept creatures from leaving. With the
  test corrected, the same product build passed in `170440Z`.
- **`171437Z`:** a Monster Tactician cast dismisses the previous Tactician summon, so two of the test's three were gone. Every
  picture still shown was right. The casts now use separate launches.
- **`183052Z`:** the spider entries need a feature that the test caster lacked, so nothing was summoned. The caster now learns it.

**Product identity.** The last product change is `05d9a1b35`; later commits change only tests, sessions, the
launcher's Steam Cloud check, a duplicate-key check in the icon exporter and a comment in the icon validator.

| Build | Package SHA-256 | DLL SHA-256 |
|---|---|---|
| Unfixed, DATA | `d0fd4e848b269670e4bc3b497accc7defcfb69af73b0a67627aaf25d84810ef2` | `85c16d35902431a17186e76829623cfc39ebed0d8724e1d25658fbb8c12fe835` |
| `05d9a1b35`, DATA | `87b39f03e4dd79429d0bd64f14ff24c2154fb0ded789fdd481435eb5dbe24dc7` | `33151f16e972940ef2acbf7524cc34ec8f480f82f3222219f935c11400b4156a` |
| `51293837b`, laptop | `c931d974fa002c19da457f7f51509bc63d0949efff257389ab4ce3f9193dd856` | `9f47fabb3bbf23223b958defea518a466d9a1939228f2ec99d9ca875755166a7` |
| `26178f0f3`, laptop | `e5d7f53c9092e77f5735c7073aa05f631eb563a1c65cda188277748e8390ace4` | `060341c3b0bec19a1f4474cfbe5cc3c3e08126f71f570f135775ec25517e00e3` |

The builds from `05d9a1b35` onward have the same product source. Their hashes differ because the DLL records the commit and
folder it was built from.

**Offline checks**

- Complete domain suite, in the laptop build of `51293837b`: 3,518 tests, 0 failures, 144.2 s.
- Focused gate on `fd8699785`, the final source: production compilation PASS, 3.9 s; 14 tests, 0 failures, 9 s.
  `powershell.exe -File scripts/Invoke-KmgGate.ps1 -Filter 'summon-portraits.;summon-playtest-r3.;expanded-summoning.icon-catalog;expanded-summoning.native-reconciliation;alternate-summoning.menu-composition;summon-spider-summoner.matrix'`
- New domain tests: `summon-portraits.menu-routes`, `.portrait-columns`, `.reviewed-paintings`, `.art-consumers` and
  `.tracker-fallback`. The timing record `artifacts/gate-timings.jsonl` also holds two failed runs at 15:22Z and 15:23Z. They are deliberate: a wrong Vrock frame
  and two swapped pictures, to prove that the tests catch them.
- `python planning/summon-portraits/check_portraits.py --repo . --phase candidate`: PASS, 148 pictures, 1,263 spell routes and
  4,073 class entries; 0 archives skipped; 1.2 s.
- `python tools/validate_icon_catalog.py`: PASS, 7.7 s; `python tools/test_icon_catalog.py`: 42 PASS, 20.7 s.
- `powershell.exe -File tools/New-ExpandedSummoningIcons.ps1 -VerifyOnly`: PASS, 148 pictures, 141 s.
- `powershell.exe -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SafetyTests`: 242 PASS, 12 s.

**Older summoning tests on the laptop.** Each fails one check, on this branch and on the unchanged release alike, so this
branch is not the cause. Another mod installed on the laptop probably is; that is not proven. The laptop's restoration was
verified after all four runs.

| Scenario | This branch (`730a325e7`) | Release (`b7b3d5948`) | Failed check |
|---|---|---|---|
| `disposable-alternate-summoning-contracts` | 51632153889 | 51635751543 | `inherited-template-census-per-placement`, 1 of 23 |
| `disposable-expanded-summoning-projected-menu` | 51632177013 | 51640276261 | `expanded-summoning-projected-menu`, 1 of 3 |

## Waiting for the owner

- Visual approval of the 27 paintings, the 20 frames, and the Movanic Deva and Axiomite portraits. The before-and-after sheets
  are kept outside the repository, in the private `summon-portraits/owner-packet` folder.
- Merge and release.
