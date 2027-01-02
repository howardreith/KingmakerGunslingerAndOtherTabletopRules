# Known issue S10-D: an Oread could not use Treacherous Earth in some places

1 January 2027, branch `codex/ki-s10d-treacherous-earth-floors`, PR #347, round 3. Two separate dispositions:

- The defect of the mod: `FIXED`. Every claim about it rests on runs in a copy of the game whose restoration is confirmed.
- Restoration of the old laptop after the six earlier guarded runs of round 1: `OPEN`. Registry values differ and cannot be attributed. **It needs Howie's decision**, see [Restoration](#restoration).

**For players:** in some areas an Oread could not aim Treacherous Earth at the floor at all. Now it works there.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223).
- **Excluded**, and left alone: #303 (Eldritch Archer Ranged Spellstrike) and #331 (CMI Supplement).
- **Ownership at intake** (31 December 2026, `master` at `bfa1090a6`): the open drafts were #303, #329 and #331. #329 (performance) has landed since, as v0.0.223; this branch starts from it.
- **Ownership at handoff** (1 January 2027, 22:55, `master` at `2b7528ee5`): the open drafts of others were #303 (Eldritch Archer Ranged Spellstrike), #331 (CMI Supplement), #341 (Stolen Lands Fixes),
  #349 (Broken penalties), #350 (starting firearm), #351 to #353 (double-barreled firearms); the drafts of this mission were #332 to #339, #342 to #346 and #348. None of them changes Treacherous Earth.
  Shared file: the harness's list of scripts (`DeedLifecycleProbes.cs`), in which each adds its own lines, with #303, #331, #336, #339, #341 to #345, #349, #350, #352 and #353.
- Changed: `ElementalTreacherousGroundRuntime.cs`, the places in `ElementalTreacherousMechanics.cs` that ask it, the guarded scenario
  `disposable-elemental-treacherous-earth`, and a game-copy probe with two sessions.
- **Black Tentacles is as released.** `BlackTentaclesGround.cs` is the file of `master`, and the two methods it asks (`TryGround`, `SamePatchGround`) are unchanged.
- The race's identity, its traits, the visual race and the use per day are unchanged.

## Cause and change

The game keeps a simplified map of walkable triangles beside the real floor. The ability demanded that the aimed point lie within 10 cm of those
triangles. Creatures and clicks rest on the real floor, which in the tested hall is up to 0.8 m above or below them.

| | Before | Now |
|---|---|---|
| Walkable triangle | Within 0.1 m of the aimed point | Straight above or below the floor, at most 1 m away |
| Real floor | Not asked | At most 0.5 m below the aimed point, or 0.1 m above it |
| The caster, and a creature in the patch | Within 0.1 m of a triangle | The floor below them, found in the same way; where an area has no floor there, the old rule |
| Reach and line of effect | From the caster's place to the triangle | From the caster's place to the floor under the aimed point |
| The patch | On the triangle | On that floor |

- The half metre is for creatures. After a save is loaded, some hover up to 0.45 m above the floor until they move, and a click on a creature aims at its place.
- One metre is less than the height of a storey. Points higher in the air, below the floor or beside the walkable ground are still refused, and so is ground that
  is not connected to the Oread's.
- "Straight above or below" is asked of every triangle whose outline, seen from above, contains the point. A triangle beside the point can no longer stand in the way, even if it is nearer.

## Proof in the game

### The hall

**Released 0.0.223**, DATA, session run `20270101T031814Z`, throne room hall of the test save. Seven standing places with 72 rays each; every ray ended on a collider, and that very point was aimed at: **0 of 504** accepted.

**This branch** (`b95d621be`, the same mod code as now), old laptop, session `oread-treacherous-earth`, run 53231182976 (`20270102T022316Z`), the same hall and save. Seven standing places with 72 rays each, once for each Oread. Accepted, of all:

| What was aimed at | Retrained Oread | Created Oread |
|---|---:|---:|
| A place on the floor | 305 of 305 | 315 of 315 |
| The caster's own place | 145 of 145 | 134 of 134 |
| Another creature's place | 47 of 54 | 49 of 55 |

Every refused place is out of reach. The rule also takes the place of every creature in the hall for ground: 26 of 26 and 24 of 24; the highest hovered 0.45 m above the floor.

The two surveys are not the same sample. The released one aimed at the point where the ray ended, also on a creature's body. The one of this branch aims as the game's pointer does: a ray that ends
on a body aims at the place where that creature stands. Only the rows "a place on the floor" can be compared with the released number.

### The Oread

| One Oread from creation to rest | Seen |
|---|---|
| Creation | On the game's new-character screen, mode `CharGen`, level 1. The Oread is among the offered races, Treacherous Earth among the 2 choices of its racial spell. The screen's own commit made one character |
| Use | One patch, exactly where the floor was touched; daily use 1 to 0; no second use offered. Difficult terrain for the character inside the patch, none for the one outside |
| Saved and loaded in a new process | The same character, 0 uses, and the same patch: ID `bee2ed95…`, made by this Oread, at (21.51, 1.41, -1.45), before and after. No other patch in the area |
| Retrained into the trait without it | The ability, its use and that patch are gone, no patch is left in the area; Stone Fist is there with 1 use |
| Retrained back | The ability once, still 0 uses, no patch; no Stone Fist |
| After a rest | 1 use |

- A second Oread, retrained from the save's fighter through an Aasimar, used the ability in the same way. Loaded again it had 0 uses.
- The action type in this session is "Standard". That the use takes the standard action in combat is measured in the test area below, not here.
- Race: Angel Wings, which asks for an Aasimar, is open to the real Aasimar and closed to both Oreads. Elemental Strike, which asks for an Oread, is the other way round.
- Each step compares the whole state with what is expected. The comparison itself was given 6 altered copies, each with one wrong value (synthetic), and refused every one.
- **Clean-up after a failure:** in the first launch the setup was broken off on purpose, right after it had silenced 25 creatures and placed one of its own. Afterwards all 25 that had
  acted by themselves did so again, and the placed one was gone. A failed setup now ends the launch before the step that saves.

### The test area of triangles

`disposable-elemental-treacherous-earth` builds floors and triangles that can be moved apart.

Run 53218038336 (`20270102T001937Z`, `b95d621be`), old laptop, session `s10d-ground`: all 80 checks pass. New in round 2:

| Case | Seen |
|---|---|
| Caster 0.45 m above the floor, triangles 0.6 m or more below it | The floor can be aimed at, and so can a place 0.45 m up; 0.55 m up is refused. The patch lies on the floor |
| A creature 0.45 m above that patch | Inside, with difficult terrain |
| The same creature with Wings of Air | Inside, without difficult terrain |
| A creature 0.45 m above the upper floor, patch on the lower one | No difficult terrain |
| Hovering caster at a gap | Reaches its own floor, not the separate landing and not the floor below |
| Landing whose triangles lie 0.6 m up, platform 0.55 m beside the point | Accepted from the landing, refused across the gap |
| Floor just past the edge of its triangles | Refused |
| Slope joined to a flat floor, triangles 0.6 m up | Both sides of the seam accepted; a place under the slope refused |
| Black Tentacles' own question for the two ends of that slope, and for two storeys | Same storey / not, with triangles on the floor; not / not, with triangles 0.6 m up: the released rule. Treacherous Earth answers yes / no both times |

All runs of this scenario, old laptop:

| Version | Run | Checks | Failed |
|---|---|---:|---:|
| Released 0.0.223 | 53113969303 | 68 | 3 |
| First version of the repair | 53107125271 | 69 | 7 |
| Ray and test corrected | 53123607257 | 69 | 1 |
| Test corrected | 53134450374 | 69 | 0 |
| Hovering creatures, `feff16a29` | 53164609291 | 70 | 1 |
| Round 1, `814d3d0dd` | 53175286337 | 71 | 0 |
| Round 2, `3fb039993` | 53211049352 | 80 | 2 |
| This branch, `b95d621be` | 53218038336 | 80 | 0 |

- The 2 failures of `3fb039993` are the test's: it put creatures in their places without filing them in the scene's grid, where an area looks for creatures. The game files
  every creature there on each movement tick. The patch 13 m from the middle therefore never saw the creature in it. The test files them now; the mod's rule was not changed for it.

- Of the 4 that the first version refused, three had one cause in the repair: its ray for the floor started 3 m up and stopped at an upper storey that shares its collider with the floor
  below. The ray now starts only 0.1 m above the aimed point. The fourth was the test's: at that place the main menu
  has a surface of its own, named BLACK, 0.52 m below the test's floor. The rule rightly took it for a floor. The test now takes only places where nothing else
  lies at an aimed height, and names what it left out.
- The failure of `feff16a29` came with the rule for hovering creatures: a point below the test's floor can now belong to a surface up to half a metre lower. BLACK lies under that
  spot's neighbours at just that distance. The run did not record what was hit at the spot itself.
- The 3 on the released version are the test's own: the chosen trait grants its provider by itself, and the test added a second copy.

**The Oread's session in round 3**, run 53239139405 (`20270102T034745Z`, `2fe1fc291`): pass, 105 s, 117 s, 94 s. Only its observer changed: it now records the patch's ID, maker and place before saving and after loading. The table "The Oread" is
from this run where it speaks of the patch; all its other rows were seen in both runs.

**Earlier runs of the Oread's session.** Run 53129509553 (`7d07ce5c8`) and 53140430374 (`ed62c4035`) passed; they did not yet demand every place of a creature. Run 53151724375 (`d82547315`) did and
failed: a fighter stood 0.37 m above the floor right after loading, and that place and 24 spots on the fighter were refused. That led to the half metre above. Run 53184268806 (`814d3d0dd`) passed; its Oread was made by
retraining only, and its table in round 1 mixed the kinds of aimed places.

## Restoration

**Confirmed, for every run that this repair relies on.** The Oread session and the `s10d-ground` session of rounds 2 and 3, and the failed `s10d-ground` run before them, played in a copy of the
game. Afterwards the 118 saves and the mod installation of the machine were unchanged, and its registry settings had the same hash as before.

**Not confirmed: the six guarded runs of round 1** (old laptop, in the table of the test area). Their runner recorded the mod folder (same hash as before) and the loader settings (restored), but not
saves, registry and resolution. No record of that time can settle the rest. The lists that other game-copy sessions wrote before and after each of them show (evidence, `windowsAroundGuardedRuns`):

- the same: the hashes of all 118 saves, the four values for resolution and window mode, and 914 of 915 files of the installation, all but the mod loader's own log;
- **different, and not put back:** of the game's 84 registry values, Unity's session count and session number each time, and across the first run `KingdomDifficulty`, from 3 to 1;
- a test of another project ran in that first window too, so nothing tells which of the two changed `KingdomDifficulty`;
- a change that was undone within such a window would not show.

**Decision for Howie:** `KingdomDifficulty` on the old laptop, 1 now and 3 before. In the game's code it is the settings screen's copy of `KingdomManagementMode`, which stayed the same; the screen fills
it again whenever it is set up. Recommendation: leave it. If you want 3 back, it is one setting on that machine; nobody has written to its registry for this.
The guarded scenario runs in a game copy from now on, so the gap cannot come back.

All values: [evidence](../evidence/known-issues/s10-d-treacherous-earth.json).

Wide gate (`-Filter .`): 0 failures; the count is in the controller's record. The rule reads the game's triangles and colliders, which the domain suite does not have.

## Limits

- Seen in one authored hall and in the test area. Other areas were not surveyed.
- Choices on the new-character screen and in retraining are made by the test through the game's own screen and level-up controller, not with a mouse. The new character joins the party
  with the calls that the game uses for an imported companion.
- Rollback: revert this branch. Nothing new is saved.
