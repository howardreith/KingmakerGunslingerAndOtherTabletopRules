# Known issue S10-D: an Oread could not use Treacherous Earth in some places

1 January 2027, branch `codex/ki-s10d-treacherous-earth-floors`. Disposition: `FIXED`.

**For players:** in some areas an Oread could not aim Treacherous Earth at the floor at all. Now it works there.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223).
- **Excluded**, and left alone: #303 (Eldritch Archer Ranged Spellstrike) and #331 (CMI Supplement).
- **Ownership at intake** (31 December 2026, `master` at `bfa1090a6`): the open drafts were #303, #329 and #331. #329 (performance) has landed since, as v0.0.223; this branch starts from it.
- **Ownership at handoff** (1 January 2027, 14:45, `master` at `2b7528ee5`), all drafts: #303 (`664ef57df`), #331 (`3e5641c3b`), #332 (`fba749676`), #333 (`3080939da`), #334 (`302c69a37`),
  #335 (`d1e2ee1c5`), #336 (`396b45f2c`), #337 (`3a674eddf`), #338 (`ffc9a392a`), #339 (`d5cde7baa`), #341 (`0f93455a2`), #342 (`fa979def4`), #343 (`1ce572dd1`), #344 (`663ac2438`),
  #345 (`5b98de28b`), #346 (`6984736b8`). Nine of them share one file with this branch, the test tool's list of scripts (`DeedLifecycleProbes.cs`). None changes the mod files changed here.
- Changed: `ElementalTreacherousGroundRuntime.cs`, one line of `ElementalTreacherousMechanics.cs`, one new method in `BlackTentaclesGround.cs`, the guarded scenario
  `disposable-elemental-treacherous-earth`, and a game-copy probe with its session.
- The race's identity, its traits, the visual race and the use per day are unchanged.

## Cause and change

The game keeps a simplified map of walkable triangles beside the real floor. The ability demanded that the aimed point lie within 10 cm of those
triangles. Creatures and clicks rest on the real floor, which in the tested hall is up to 0.8 m above or below them.

| | Before | Now |
|---|---|---|
| Walkable triangle | Within 0.1 m of the aimed point | Straight above or below it, at most 1 m away |
| Real floor | Not asked | At most 0.5 m below the aimed point, or 0.1 m above it |
| Reach and line of effect | To the triangle | To the aimed point |
| The patch | On the triangle | On that floor |

The half metre is for creatures. After a save is loaded, some hover up to 0.4 m above the floor until they move, and a click on a creature aims at its place.
One metre is less than the height of a storey. Points higher in the air, below the floor or beside the walkable ground are still refused, and so is ground that
is not connected to the Oread's.

## Proof

**Baseline, released 0.0.223**, DATA, session run `20270101T031814Z`, in the throne room hall of the test save: of 504 floor points around seven places,
**none** was accepted. Of 25 creatures standing there, the ability's ground rule accepted the place of 3.

**This branch** (`814d3d0dd`), old laptop, session `oread-treacherous-earth`, run 53184268806 (`20270101T193748Z`): both launches pass, 101 s and 95 s. The same hall, save and survey:

| | Released | This branch |
|---|---:|---:|
| Floor points that could be aimed at, of 504 | 0 | 494; the other 10 are out of its reach of 1.61 m |
| Places of creatures taken for ground, of 25 | 3 | 25 |

**Guarded scenario `disposable-elemental-treacherous-earth`**, laptop:

| Version | Checks | Failed | What failed |
|---|---:|---:|---|
| Released 0.0.223 (`2b7528ee5`, run 53113969303) | 68 | 3 | The game reports "Can't add ability's resource twice" in three test areas |
| First version of this repair (`091196b71`, run 53107125271) | 69 | 7 | The same 3, and 4 that refused real ground |
| The corrected ray and test (`7d07ce5c8`, run 53123607257) | 69 | 1 | The fourth of those 4: a spot below the floor was accepted |
| The corrected test (`ed62c4035`, run 53134450374) | 69 | 0 | |
| With creatures that hover (`feff16a29`, run 53164609291) | 70 | 1 | A spot 0.11 m below the test's floor was accepted; see below |
| **This branch (`814d3d0dd`, run 53175286337)** | 71 | **0** | |

- Three of those 4 had one cause in the repair: its ray for the floor started 3 m up and stopped at an upper storey that shares its collider with the floor
  below. The ray now starts only 0.1 m above the aimed point. The fourth was the test's: at that place the main menu
  has a surface of its own, named BLACK, 0.52 m below the test's floor. The rule rightly took it for a floor. The test now takes only places where nothing else
  lies at an aimed height, and names what it left out (that surface, at two places).
- The last failure came with the rule for hovering creatures: a point below the test's floor can now belong to a surface up to half a metre lower. BLACK lies under that
  spot's neighbours at just that distance. The run did not record what was hit at the spot itself. The check now uses a place without another surface, and there
  0.09 m below the floor is accepted and 0.11 m is not.
- The 3 on the released version are the test's own: the chosen trait grants its provider by itself, and the test added a second copy. It now adds one only
  if the trait did not.

**Earlier runs of that session.** Run 53129509553 (`7d07ce5c8`) and 53140430374 (`ed62c4035`) passed; they did not yet demand every place of a creature. Run 53151724375 (`d82547315`) did and
failed: a fighter stood 0.37 m above the floor right after loading, and that place and 24 spots on the fighter were refused. That led to the half metre above.

| A real Oread in this session | Seen |
|---|---|
| Use of the ability | One standard action, one patch on the aimed floor, daily use 1 to 0, no second use offered |
| Ground | Difficult terrain for the character inside the patch, none for the one outside |
| After saving and loading in a new process | Still 0 uses, the same one patch |
| Retrained into the trait without it | The ability and its patch are gone, Stone Fist is back with its use |
| Retrained back | The ability once, still 0 uses; 1 after a rest |

- **Race and retraining:** the same character was retrained into an Aasimar and then into an Oread. The Angel Wings feat, which asks for an Aasimar, is open to the Aasimar and closed to the Oread;
  Elemental Strike, which asks for an Oread, is the other way round. The Oread uses the Aasimar as its visual race, and that does not open it.
- Retraining is the game's own; the choices are made by the test through the level-up controller. The use is a real order with the real
  ability. The save was written and loaded in a new process.
- Restoration, observed: after the sessions, the saves and mod installation of the machine were unchanged and its registry settings had the same hash. After the guarded runs,
  the mod folder had the same hash as before and the loader settings were restored; that runner does not record saves and registry for this scenario.
- All values: [evidence](../evidence/known-issues/s10-d-treacherous-earth.json).
- Wide gate (`-Filter .`): 0 failures; the count is in the controller's record. The rule reads the game's triangles and colliders, which the domain suite does
  not have; the guarded scenario covers it with triangles moved 0.6 m up and down (accepted) and 1.4 m (refused).

## Limits

- Seen in one authored hall and in the guarded test area. Other areas were not surveyed.
- Black Tentacles asks the same helper whether two points share one surface. That answer can now also be yes where the triangles lie up to 1 m
  off the floor.
- Rollback: revert this branch. Nothing new is saved.
