# Black Tentacles · acceptance record

Outcomes are defined in Section 10 of the [mission](BLACK-TENTACLES-MISSION.md). A row is **passed** only when every branch it needs has
been observed; "D1 only" names a branch that rests on the domain tests alone. The
evidence column says where each claim comes from, and the last column what it does not cover.

## Mounted Combat compatibility

Round 13 accepted `82a8229b4` and archived it at `3b9cc0651`. The next owner amendment adds
the official Mounted Combat 0.2.23 release alongside 0.2.22. E58–E60 are new observations on
`bt-fix-17`. This change leaves spell rules, AI, flight and presentation assets alone.

### Build and admission

* Producer and observer source `11351d71d28a9ac1af7c83eac77295b126d2c3e6` on v0.0.215. Development only.
* ZIP `45525abad5872e0448dc2a77a3efb243c969e99888112612896233c773372010`
* DLL `2dd1090f6f51e45c0e3380bc85d9e61514f96db80e4fab7c4e77a3e626fc638f`, MVID `eb84150b-8ae4-451a-b151-0f8604f8d67e`
* Receipt `f53b0f8df8852192b4a475ad3ec6e00d37cc3a5eff95ec56b04f84cbdaec88e1`
* Reference digest (16 inputs) `9f2bcd6fcb029d23b0b35a22bcf691993088acbc36b6f4b6f9404543832ccbc4`
* Harness DLL `3484cedb62a5b7213ad5e7c8232384dc60f287e2c10a89f332686bb9350e708a`

`Build-Local.ps1 -DevelopmentPurpose bt-fix-17 -DevelopmentTestFilter "black-tentacles;loader.production-dll"`
took 435.9 s. The 18 domain checks passed. The loader check ran separately against the compiler
output and passed. Strict standalone validation and a separate comparison of the compiler, ZIP, receipt
and references passed. The loader safety suite initially stopped on four outdated coverage names.
The required list now checks both releases explicitly. `Invoke-LoaderCompatSession.ps1 -SafetyTests`
then passed all 239 checks in 7.9 s, including 106 required scenarios.

Each provider was the published `KingmakerMountedCombat-<version>-release-diagnostic.zip`.
Compared both asset digests with GitHub, checked the two entries and their lengths and hashes against
the respective manifests, then read the module IDs from the DLLs. Each guarded session checked the
manifest, provider tree, staged and loaded identities. Both loader logs identified the expected release
and MVID. Both assemblies report 0.1.0.0, so their assembly version alone cannot select the adapter.

* [0.2.23](https://github.com/howardreith/KingmakerMountedCombat/releases/tag/v0.2.23) at `dd0bdbddc5c3d12d9524bfd6459a19d3b9120107`
  * ZIP `acf28d676ed5d5f06bb0543199c1a0854db51ad5ff864b55dbbfa2266f314150`
  * Published manifest `9d60e1f1f586ac41febd28500ab75e0da5c36b5d6f152a503f500b2a8354497f`
  * DLL `acbca5698f029d8c1cf4f84e3867a62407f19d3ed642b177d158b7e8f52a7ae4`
  * MVID `7448bb59-0547-44f0-97bd-6337f4724192`
* [0.2.22](https://github.com/howardreith/KingmakerMountedCombat/releases/tag/v0.2.22) at `0ba201ed853a758df6bd1e934948e0b2cef68e43`
  * ZIP `6dd334e045c803670584bf00a793e51450bb9ba6a8fd1cb7b19793003ca7702b`
  * Published manifest `738ba67ad64265507cbbd7f5eed016a894c7435bb1b02c09cebe9ac1bc063474`
  * DLL `ed7b6b3f407c1b92736be8586dfd2726f2a33d6b91b25e49380bc0625357b074`
  * MVID `9b0077eb-746e-4079-a63f-c25a2e83e425`

Matching disassemblies on both releases covered the unit overloads of `Owner` and `CombatFor`,
exact membership, state, rider, mount, pair generation, participant, activation sequence, partner,
`CanAddressActor`, `NativeActorEligibleForCommand`, `AdmitExactMountCommand` and `PlanStockDispatch`.
The last is an instance method with rider then mount. The single Boolean `MountEligible` store
is at IL_0363. On Kingmaker 2.1.7b the three-argument `UnitCommands.Run` calls the ordinary interrupt
at IL_00e4 for the previous command and IL_0203 for admission. The former stays intact. At the latter
only the tracked self-cast next to its own blocked move keeps the paired slot. The normal overload
passes true to `InterruptAndRemoveCommand(type, interruptPaired)`. Unknown or mixed module and DLL
identities fail closed before the optional hooks. Negative cases were offline.

### Native sessions by release

[0.2.23 records](../docs/evidence/black-tentacles/mounted-23-qualification.json) ·
[0.2.22 records](../docs/evidence/black-tentacles/mounted-22-qualification.json) ·
[Standalone tooltip](../docs/evidence/black-tentacles/mounted-tooltip.json)

Each row used the same product and observer. For E58 and E59, run the `black-tentacles-mounted` recipe with
`Invoke-LoaderCompatSession.ps1 -LoaderProfile umm-0.31.1 -CandidateDevelopmentPurpose bt-fix-17`,
the verified candidate ZIP and harness, and `-TentacleMountedVersion` as shown. The paired payment
and queued-order row uses the unsuffixed recipe. Other suffixes are `-ordinary`, `-controls`, `-edges`,
`-real`, `-persistence` and `-delay`. Omitting the version preserves the original 0.2.22 route.
E60 uses the numbers launch alone from `black-tentacles-corrections`, with no provider argument.
Launch timeout was 360 s, or 480 s for persistence.
The timings in the last column include staging and restoration.

| ID | KMC | Launches and elapsed time | Session |
|---|---|---|---|
| E58a | 0.2.23 | ordinary 150 s | 190.3 s |
| E58b | 0.2.23 | turn 148 s | 187.0 s |
| E58c | 0.2.23 | both 144 s, rider 142 s, unmounted 132 s | 459.3 s |
| E58d | 0.2.23 | delay 121 s, spent 104 s, switch 90 s | 348.4 s |
| E58e | 0.2.23 | real 114 s | 135.8 s |
| E58f | 0.2.23 | 01-save 90 s, 02-fresh-load 85 s | 199.4 s |
| E59a | 0.2.22 | ordinary 98 s | 119.8 s |
| E59b | 0.2.22 | turn 127 s | 150.4 s |
| E59c | 0.2.22 | real 115 s | 140.0 s |
| E59d | 0.2.22 | delay 131 s | 154.0 s |
| E60 | absent | numbers 115 s | 138.3 s |

### Action and order ownership

On an isolated fixture, the harness supplied the horse, pair, nearby enemy and spell conditions.
Controlled rolls distinguish failure and success. Commands, membership, cooldowns, swings and
movement were observed in game. In E58b and E59b the enemy stood 1.5 m away. With no rider order,
the horse spent its standard first (6 vs 22), leaving the rider free to attack. On the next eligible
shared activation the horse paid again (25 vs 22). It never substituted a melee swing. Each payment
moved only its own standard cooldown to six seconds.

The same scenario then switched directly to real time, independent of any turn-based travel decision.
After recapture the selected rider issued one reachable 2 m ground order. The identical move remained
on the horse through a paid failure and retry, approached its original destination and ended in native
success. Frame numbers are local to each process. Retry is the interval between real-time payments.

| ID | Horse failure | Rider attack | Horse success | Retry in seconds | Distance left in m |
|---|---|---|---|---|---|
| E58b | 4663 | 4740 | 5006 | 6.010 | 0.039 |
| E59b | 4655 | 4732 | 4890 | 5.997 | 0.038 |

E58e and E59c also began in real time. Across two fields each horse failed, retried successfully,
and paid for all four attempts while rider attacks continued. Horse melee returned after release.
E58c checked both actors held, rider-only restraint and an unmounted companion. Each held actor
had to escape separately. In one trial the horse escaped first. In another, it failed and stayed
held after the rider escaped. The free horse could attack in place. The unmounted companion
kept its standard action.

E58d and E59d interrupted the command on start with Dispel Magic. It ended before acting, with no
new check or cost. The same shared turn later allowed a paid escape from a new field. E58d also
checked a committed mount attack, deferral to a fresh action, a second pair, pause, mode change
and dismount. No refunded or duplicate escape was observed. E58f saved in exploration after failure.
A fresh process loaded the same pair, field, grip, attempt and deadline. The retry succeeded after
6.056 game seconds. This checks the exploration clock. Combat payment is established separately.

### Shared-turn movement remains unverified

The rider alone was selected. A 2 m stock ground click on the navigation mesh fit both displayed
ranges. The first click preceded any spell or hold. Both terrain trials followed a rider cast
of Magic Missile. A forced miss kept both actors free in the control and the horse retained its
standard. In the escape case the harness briefly applied `CantAct` as the new field arrived.
Once able to act, the horse spent its standard getting free. The recorded ranges and CanMove flags are rider / horse.
Distance travelled in the last column is horse / rider.

| Situation | ID | Range in m | CanMove | Travel in m |
|---|---|---|---|---|
| 0.2.23 fresh | E58a | 6.096 / 15.240 | true / true | 0.000 / 0.000 |
| 0.2.23 rider cast, neither caught | E58a | 3.048 / 7.620 | false / true | 0.000 / 0.000 |
| 0.2.23 rider cast, horse escaped | E58d | 3.048 / 7.620 | false / false | 0.000 / 0.000 |
| 0.2.22 fresh | E59a | 6.096 / 15.240 | true / true | 0.000 / 0.000 |
| 0.2.22 rider cast, neither caught | E59a | 3.048 / 7.620 | false / true | 0.000 / 0.000 |
| 0.2.22 rider cast, horse escaped | E59d | 3.048 / 7.620 | false / false | 0.000 / 0.000 |

**With Mounted Combat 0.3.1 the pair moves (26 December 2026, DATA, build `0ae830a8d407`).** The probe stops
watching once both bodies have moved 0.6 m, so the shorter distances below are walks still under way.

| Situation | Session | Launch | Travel in m |
|---|---|---|---|
| fresh turn | `20261226T154029Z` | `ordinary` | 2.000 / 2.186 |
| rider cast, neither caught | `20261226T154029Z` | `ordinary` | 0.678 / 0.694, under way |
| rider cast, horse escaped and paid | `20261226T154322Z` | `delay` | 0.676 / 0.897, under way |
| only the rider caught | `20261226T154850Z` | `rider` | 2.000 / 2.186, **the check fails** |

The last row failed as intended: the check expects a pair whose rider is caught to stay where it is. The versions run before
it (0.2.22, 0.2.23 and 0.2.30) did keep it there, but only because they refused every move in turns. 0.3.0 was never run. The owner's follow-up
mission keeps the published rule: the pair cannot ride while either of the two is held. The next section has the repair.

### The pair stays while the rider is held (26 December 2026)

DATA, separate game copy, Kingmaker 2.1.7b, UMM 0.31.1, the public Mounted Combat 0.3.1 (module `7b8bf518-9cc0-43b3-b0a3-401e90d6895d`,
DLL `a5d97f37...`) and the observer, no other mod. "Before" is the source of `0ae830a8d407` built again.

| Build | Producer | ZIP SHA-256 | DLL SHA-256 |
|---|---|---|---|
| before | `0ae830a8d407` | `022225ecf46f8b1efc3db3dc980a97dcec30e2241b8c9c9750b7943d40bd9d07` | `96e80d868f783b78c4901fb248a28733e23f2282c478a4e42eb4effd37fcc046` |
| first repair, superseded | `d50c0629a36c` | `49a27ad5acc8424d6e18f1b05ccda6db4d197817defab7cd9d607268cee60833` | `b1be16859b7082874648750e604b47787ac942517b7c937810422e8115b5cf15` |
| **after** | `12c37dea8642` | `ddf735706796a7467db0f8da9a022b98e26a3a9b232a361662109f960720f89f` | `932f6c473e6dcc705397162ff6b1bf202ab91ea25388615949d2616424ce45e3` |

The final build adds two things to the first repair: an ordered attack survives a refused click, and the pair's present generation is
checked for every answer. Commits after `12c37dea8` change only the observer, records and notes.

**Before and after.** Same session file and the same observer (`4cf2426b...` of `16b179ba2`): before `20261227T002357Z`, after `20261227T003618Z`.
Only the rider is held and the horse is free. Every order has a hold and a turn of its own, with nothing spent and no other order. Before each
one everybody is put back to the same places, looking the same way, so that a walk that went wrong cannot change the next. Each record holds the
start, the goal, the selection, the reach of both and whether the game took the click. The figures are the farthest the
horse got while the rider was in the grip, in metres.

| Order in the rider's hold | Before | After |
|---|---|---|
| walk 2 m, the harness's direct call | 2.000 | 0.000 |
| walk 2 m, a click through the game's own pointer | 2.000 | 0.000 |
| walk 7.2 m, towards the edge of the field, 45 frames watched | 2.794 | 0.000 |
| free step, 1.2 m | 1.200 | 0.000 |
| walk on the next turn of the same hold | 2.000 | 0.000 |
| direct walk over an ordered attack | 2.000, the attack is lost | 0.000, the same attack strikes |
| attack on an enemy 6.5 m away | 4.492 | 0.000 |
| mounted charge at an enemy 6.5 m away | 4.533 | 0.000, not offered |
| real time, already walking when the rider is caught | 2.139 | 0.000 |
| real time, a fresh order | 1.952 | 0.000 |
| real time, an order waiting for the spell to end | 1.951 | 0.000 |

Two clicks were never ordered by the game, on either build: the 2 m click with the mount selected, and the 2 m click over an attack that is
already ordered. The turn controller ignores them (`IgnoreClick`), so they say nothing about the repair. The pair stayed at 0.000 m, and in
the second case the ordered attack struck in place. The row for a walk over an ordered attack is the harness's direct call, which the game does take.

The controls with both free, in the same launches and from the same places: 2 m before any spell and 2 m through a field that had missed both arrived in the
same turn, the second at twice the price (0.396 and 0.800 s of movement); a 1.2 m free step arrived and cost nothing; an obeyed walk did replace an
ordered attack; and after the rider's own paid escape, in a hold and a turn of its own, the same horse rode 7.2 m out of the field. The approach
and the charge of a free pair reached the enemy and struck; for these two orders the pair was immune to difficult ground, held or free, so that only the hold differs.

How the observer judges:

- **The whole hold.** A watch runs in every frame from the grip event itself to the release. It keeps the farthest travel of both bodies,
  the rider's place on the horse, the pair, and every movement account of both. A rider that turns with its horse on the spot moves up to
  0.86 m around it and stays on its place in the saddle; that is no travel. When a walking horse is caught the rider settles
  by about 0.12 m in the saddle. The move action that a full attack costs and the one
  that the engine writes at End Turn are counted apart from a price for movement.
- **A walk counts only if** the horse's own first `UnitMoveTo` ends in success at the unchanged goal, in the same turn, activation and
  pair generation, still attached, and the horse alone paid exactly the time moved. For a free step the time must count as a step and cost nothing.
  In each run the same verdict is asked about copies of the walk, each spoilt in one way: refused, replaced, interrupted, another goal,
  short of it, part of the way, apart, another pair, the next turn, another mode, the rider paid, unpaid, overcharged and a refunded
  standard action. It has to reject every one. This was asked of the free walk before the spell (15 copies), the free walk through the field (15),
  the free step (17), the ride out of the field after the release (15) and the ride after the paid escape (16). It was not asked of the walk that
  replaces an attack or of the walks in real time.
- **What was loaded.** Each launch records version, module ID and hash of both loaded mods and the active hooks on every method of the binding.

Also seen after the repair:

- In turns a refused order costs nothing, changes no grip and starts no escape. An ordered attack and the rider's own escape go on as the very same commands.
- The free horse strikes in place while its rider is held: one strike by the horse, one by the rider, no travel.
- Real time: the order that was under way, a fresh one, and one that waited until the spell ended were each the same command object from the click to its
  success. The free horse never tried to escape.
- The real-time launch takes the pair apart and joins it again before the fight. Everything there happened in pair generation 3, not in the generation 2 first seen.
- Both held (`20261226T220927Z`, launch `both`): first the horse got free and the rider stayed held, then, in a new field, the rider
  got free and the horse stayed held. The pair moved 0.000 m after either first release. Each paid for its own attempts.
- Once the held rider is off its back the free horse walks alone and the rider stays held. In this room the game puts a dismounted
  rider on the roof, 17.6 m up, which is outside the field. The fixture set the rider back on the floor before this check.

**Riding on after a paid escape, to the end of the walk.** Launch `arrival` of the same two sessions. Turn-based mode is on before any enemy exists and stays on; there is no
delay, no injected condition and no change of mode. The horse fails once and pays, and succeeds on its next turn and pays. Then one
click by the rider: the horse's own `UnitMoveTo` ended in success after 4.000 m, 0.027 m from the goal, inside the field, in the same
activation, still attached. Only the horse paid a move (1.560 s of game time), its standard action stayed spent, and the rider paid
nothing. On the next turn both had all their actions again. This is farther than the free step of 2.29 m. It does not depend on the repair: `arrival` passes on the old build too.

| Session with the final build | Launches | Observer | Result |
|---|---|---|---|
| `20261227T003618Z` | held, attack in place, arrival, real time, approach and charge | `16b179ba2` | pass |
| `20261226T232312Z` | held, attack in place, arrival, real time, approach and charge | `41d8ebc5a` | pass |
| `20261226T231550Z` | delayed to arrival, spent action, mode switch with a second pair | `41d8ebc5a` | pass |
| `20261226T232109Z` | riding in turns before the spell and through the field | `41d8ebc5a` | pass |
| `20261226T220927Z` | both held, only the rider held, unmounted companion | `740ff12ae` | pass |
| `20261226T222644Z` | escape in turns with an enemy in reach, then in real time the queued walk through a failed and a successful escape | `8b5029a97` | pass |
| `20261226T223109Z` | real time: attacks in place and the rider's Auto choice | `8b5029a97` | pass |

"Observer" is the commit whose harness made the run. The later harness commits changed only how a price is told from the end of a turn,
how a free step is recognized, one list of hooks and,
for the comparison, the place and direction from which every attempt starts.

**Runs that do not count, and what they still show.** All are kept in `evidence/black-tentacles-mounted/runs/`.

- `20261226T181323Z`, `20261226T185145Z`, `20261226T193724Z` and `20261226T194530Z` ran the old scene, in which several orders shared one turn. On the old build each walk
  used up movement and changed the ground for the next. Only the first order there, the 2 m walk, was independent. The 3.385 m reported for
  the edge and the selected mount and the 1.149 m "free step" were not: the mount-selected attempt began without any hold, and the step was an ordinary paid
  walk. The isolated attempts above replace them. The `arrival` launch of those runs joined the fight in real time and then switched to turns.
- `20261226T225243Z` (old build) and `20261226T232312Z` (repaired) are the first comparison with a hold and a turn for each order. The places were not
  restored between orders. On the old build each walk therefore began where the one before it had ended: the ignored click over an attack was
  followed by the attack's own approach of 1.513 m, and the ride after the release began with movement already spent. The approach of 4.527 m was watched past the
  release: 3.805 m of it were in the grip. The first order of each launch, and every 0.000 m of the repaired build, stand.
- `20261226T235817Z` (old build) and `20261227T001043Z` (repaired) restored the places but not the way the horse looks. The rider sits beside the horse's
  centre, so the observer's own check of the rider's reach failed in the attack launch. The orders and verdicts
  are those of the table. Distances cut off by the release or by the 45 frames differ by up to 0.51 m from run to run.
- `20261226T195327Z` to `20261226T201031Z` passed on the first repair with the old observer. The queued walk through a failed and a successful escape is in
  `20261226T200402Z`; `20261226T200823Z` shows attacks in place and the rider's Auto choice.
- With the new observer `20261226T212459Z`, `20261226T215803Z`, `20261226T230412Z`, `20261226T222122Z` and `20261226T222905Z` failed on the observer alone: it took
  a rider turning with its horse for travel, End Turn and a change of mode for a price, and a legal free step for a charged walk, it tried to join the pair again during a fight, which Mounted Combat refuses, and it accepted one spoilt copy. `20261226T221440Z` on the
  old build stopped before its first scene. None of them showed a held pair moving on the repaired build.

Every session used a disposable profile and fixture save on DATA. Each reported the game settings restored and the owner's files verified.

**Offline.** `evidence/black-tentacles-mounted/` holds the receipts of the loader safety suite and of `Test-MountedContract.ps1`. The latter resolves every member that the
product asks of Mounted Combat against the pinned DLLs of all five releases, each in its own process.

**Not tested:** Mounted Combat 0.3.0 was never run, its pair is recognized offline only. The versions 0.2.22, 0.2.23 and 0.2.30 were not
run with this repair. A stock mount such as the Bear, a save made while only the rider is held, and other mods beside these two
were not tested either.

### What E58 and E59 left open

The following describes the E58 and E59 table above, with Mounted Combat 0.2.23 and 0.2.22. It does not describe 0.3.1.

Every click in the E58 and E59 table returned `WrongActionState` with the horse allocation's `Prepared` false and
no movement time spent. Both actors still had a move action. They did move in real time on the
same ground. The horse's CanMove differed between the two terrain trials, so the post-escape
state merits separate observation. Even the fresh turn with both flags true had the same refusal.
The failed baseline leaves travel after escape unverified. These tests cannot attribute the refusal
to a grapple. The harness granted no movement. The cause of the missing preparation remains open.

### Standalone wording and restoration

E60 used the unmodified `corrections.numbers` launch alone, with no optional provider. It opened
the actual action-bar tooltip. The ending explains that both actors must be free and the ground
remains difficult terrain. The held status, tooltip and attempts agreed at 22 and then 24 after
a stronger field took over. Two simultaneous targets retained their own numbers.

All 11 guarded sessions and 16 launches passed their stated observations. The failed positive
movement control remains a separate limit. Each transaction used a disposable profile, a verified
Steam 640820 Cloud setting and fresh preflight. Each restored the registry with readback, verified
the installation and 95 protected saves, and completed its matching lease without recovery. The
observer builds, preflight refusals before launch, logs, timings and receipts are retained privately.
No release qualification or new visual approval is claimed.

## Owner playtest follow-up

Round 11 accepted the source archived at `b0225caa5`. The subsequent
[Alpha 1](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.215-black-tentacles-alpha.1)
used `bt-fix-13`. Keep those results with that build. Two further owner messages changed the real-time default,
flight and mounted behavior and called for a working shared dismissal with CowWithHat. The earlier off-by-default
switch in E05 and airborne exclusion in E08 and E12 are historical. No altitude or Kingmaker Flight integration is planned here.

### Development build after playtest

Kingmaker 2.1.7b, UMM 0.31.1 and Harmony12. The focused `black-tentacles` gate compiled production in 20.6 s
and ran 17 domain tests in 6 s. `Build-Local.ps1 -DevelopmentPurpose bt-fix-14 -DevelopmentTestFilter 'black-tentacles;loader.production-dll'`
used pinned game and loader references and took 360.5 s. The selected log records 18 selections out of 3,480,
zero failures and one loader check deferred until compilation. That check passed on the exact compiler output.
Package validation and the runtime identity records independently
bind the DLL to its producer. The harness runs separately from the package.

| bt-fix-14 | Identity |
|---|---|
| Producer | `e5d91adaee866ce54454105b60d852ed192426ab` |
| ZIP SHA-256 | `324daf943a37ca9df80a4dd4d39640f639527b8a16e43344bf572ef7b7ef9569` |
| DLL SHA-256 | `a2fc81886314a4f2da22764a80223ae904523a39c701118ff60e726a3fbc02d7` |
| Development receipt SHA-256 | `a9e470783b774e55cc97beb5a43bd7f09508a1a09b5d32ee3552a0f12900a876` |

### Forming the pair

The isolated profile loads the released [Mounted Combat 0.2.22 diagnostic](https://github.com/howardreith/KingmakerMountedCombat/releases/tag/v0.2.22).
Paired activation and the movement experiment were enabled. The optional paired command scheduler and legacy unified turn were off.
Only KMG, KMC and the observer were active. Both runs used fresh processes and completed restoration. Steam Cloud was
disabled for App 640820, all 95 protected saves and the installation were unchanged, registry verification passed
and each lease completed without recovery.

| Record | Observer | Process / including restoration | Result |
|---|---|---|---|
| [E34a](../docs/evidence/black-tentacles/mounted-admission.json) | `e5d91adae` | 83 / 104.6 s | FAIL. The nearby hostile had opened combat. KMC refused the exploration mount request. |
| [E34b](../docs/evidence/black-tentacles/mounted-turn-wait.json) | `9c85c8f3f` | 147 / 172.5 s | FAIL. Mounting before spawning the foe succeeded. No usable wizard turn arrived before timeout. |

E34b confirmed an attached horse with both brains active and a hostile 1.5 m away. Neither run reached a grapple.
The next observer joined the entire combat roster before activating turns and recorded transitions including the UI wait.

### Whose action was spent

These runs reused `bt-fix-14` and the paired profile above. The KMC DLL SHA-256 was
`ed7b6b3f407c1b92736be8586dfd2726f2a33d6b91b25e49380bc0625357b074`.
The guarded loader sessions used fresh processes for each scene. The times include restoration in the last column.
Every session here and in E39a completed with verified registry restoration, unchanged installation and 95 protected
saves, Steam Cloud disabled and no recovery required. The standalone profile loaded KMG and the observer alone.

| Record | Observer | Processes in order | Session |
|---|---|---|---|
| [E35](../docs/evidence/black-tentacles/mounted-first-action.json) | `b92e1176e` | Idle rider 103 s PASS | 124.3 s |
| [E36](../docs/evidence/black-tentacles/mounted-real-time.json) | `962bc3b1f` | Real time 107 s PASS | 127 s |
| [E37](../docs/evidence/black-tentacles/mounted-independent.json) | `962bc3b1f` | Both 103 s, rider 87 s, unmounted 87 s PASS | 293.9 s |
| [E38a](../docs/evidence/black-tentacles/mounted-delay-refusal.json) | `962bc3b1f` | Delay 91 s FAIL, committed swing 90 s PASS, switch 84 s PASS | 282.5 s |
| [E38b](../docs/evidence/black-tentacles/mounted-setup-controls.json) | `ba496071f` | Delay 82 s FAIL, committed swing 93 s PASS, second pair 75 s FAIL | 267 s |
| [E38c](../docs/evidence/black-tentacles/mounted-first-round.json) | `e3375cbfe` | Delay 86 s FAIL, committed swing 93 s and second pair 89 s PASS | 284.8 s |
| [E38d](../docs/evidence/black-tentacles/mounted-initial-waits.json) | `87de02367` | Delay 87 s FAIL, committed swing 91 s and second pair 89 s PASS | 283.8 s |
| [E38e](../docs/evidence/black-tentacles/mounted-join.json) | `780475850` | Delay 105 s FAIL, committed swing 95 s and second pair 88 s PASS | 305.2 s |
| [E38f](../docs/evidence/black-tentacles/mounted-delay.json) | `f38e3afc5` | Delay 119 s FAIL, committed swing 96 s and second pair 88 s PASS | 318.9 s |
| [E38g](../docs/evidence/black-tentacles/mounted-ground-order.json) | `b2ea7190c` | Delay 120 s FAIL, committed swing 97 s and second pair 87 s PASS | 321.3 s |

The records give each actor a role and each field and command a local number. Column names follow the launch rows.
The two budget arrays give standard and move cooldowns in seconds, grip generation, ordinary strikes, prior escape
payments and the actor's movement, action and switch states. Each resolved check is matched to the same actor and grip,
one self-command, one act and one native payment. The command result says whether the ability ran.
The separate `Success` value says whether the roll beat the defense. The fixtures chose the dice and adjusted CMD to
isolate each combination of grips. The mount kept its own brain and received no escape order from the observer.

- **E35.** A single 10 caught the horse and missed the rider. On shared activations 1 and 2 the rider was still in
  Preparing when the horse rolled 1 then 20 against 22. Each time only the horse went from zero to six seconds.
  No mount strike occurred. Auto-end was on. After the failure the rider made a separate paid sword attack.
  Only the horse faced maintenance on the next field roll. It then escaped the same grip.
- **E36.** The two fields each produced a failed then successful horse escape. The intervals were 5.989, 6.003 and
  6.003 game seconds. The rider paid for four strikes while the horse contended with the fields, including a second
  grip with the rider's switch off. The horse resumed melee when free. Both paid for a strike after the fields ended.
  On the first click KMC accepted the target before the grip but the rider's command slot was still empty.
  The horse had zero standard cooldown and could not yet act in combat. On the second click, order 5 was already
  in the rider's slot at frame 6128. That exact attack survived the grip at 6130, started at 6225 and paid at 6330.
  The horse had 4.46 seconds left on its standard cooldown at the grab. It began its own escape at 6724.
- **E37.** In one field the horse escaped and the rider still had to pay to escape. In the next the rider escaped while
  the horse stayed caught. Rider-selected movement and charge moved neither body with either partner held. With
  the horse held, the rider had already paid, limiting that charge control. A free horse attacked beside a held
  rider. The same kind of horse, caught as an unmounted companion, took no forced action on its ordinary turn.
- **E38a.** The delay request came after the horse's standard slot held an unstarted command. KMC requires both
  slots clear. The command then acted and paid in that same frame (5221). No delay was demonstrated. A later
  dispel at command start canceled that attempt before act, roll or cost. The rider paid for Magic Missile. The
  newly caught horse waited while unable to act, then paid once out of its own remaining budget. In the second
  process a swing already in progress finished and cost a standard action. Two fields still produced just one
  escape on the next activation. In the third process a pause and a switch to real time gave no extra attempt,
  and a manual dismount left the grip on the horse.
- **E38b.** With the two command slots clear, KMC allowed delay. The wizard and enemy had already acted.
  The next enemy turn was six seconds away and the round had no time left. The observer declined to use that
  target. The committed swing passed again. Separately the second rider could not mount because KMC could
  not reserve the adjacent transform slot. Both failed setups stopped before the field was cast.
- **E38c–e.** A temporary party container gave the second rider a real neighboring slot. The second pair
  stayed mounted through the first pair's dismount. Neither of its actors received an escape order, lost
  a slot or paid for the other horse. All committed swings passed. Delay still failed before the cast.
  In E38c neither of two rounds had enough time remaining. In E38d the encounter began in real time.
  [KMC postpones the pair's next grant](https://github.com/howardreith/KingmakerMountedCombat/blob/v0.2.22/src/KingmakerMountedCombat/Integration/PairedActivationLifecycle.cs#L668-L674)
  for six seconds on adoption. In E38e the fixture set the party combat flag before the normal join
  event and waited in round zero without a turn.
- **E38f.** Letting the engine announce combat gave a full first round. The rider delayed past the wizard,
  who cast during the delay. No escape order preceded resumption. The same grant resumed in Preparing.
  The horse paid once and failed. On the second grant a dispel at command start interrupted the new
  order without act or cost. The rider paid for Magic Missile. A new field caught the horse, which waited
  while unable to act and then paid once to escape. Both had a move left, but the 1.8 m ground order
  produced no observed movement. This failed the positive travel control.
- **E38g.** Exact single rider selection and a 4 m click on the navigation mesh still moved neither
  actor. No movement command appeared. After escape the rider turn reported CanMove false and
  2.286 m remaining. The request exceeded that figure. Neither this sample nor E38f isolates a cause.

### Terrain and reach

[E39a](../docs/evidence/black-tentacles/flight-flag.json) used standalone `962bc3b1f` for reach (107 s, **FAIL**),
remainder (136 s, PASS) and crowd (121 s, PASS). The session took 380.1 s including restoration.

With Wings of Air active a natural 20 caught the fighter for 8 damage with no save or terrain attempt. Losing and
regaining Wings changed only the ground effect. The same grip survived. The unchanged deadline produced one
ordinary maintenance check 2 ms after it fell due, a 15 for 9 damage. With Freedom of Movement a 20 did no damage
and established no hold.

Three later assertions failed. The fixture wrote `Buff.IsSuppressed` directly. In 2.1.7b that setter stores a flag
and `Buff.Deactivate` skips a flagged buff. The native suppression service deactivates the buff first. No terrain
application reached the fighter during the purported suppression, after Feather Step was removed or at the edge.
The last assertion conflated terrain with membership. Preview, ability, field and decal all measured **6.096 m**.
The fighter's body radius was 0.5 m. At 15 cm inside the boundary the field checked, grabbed and damaged the
fighter, then released on departure. The fresh remainder process independently showed terrain 15 cm inside and
none 15 cm outside. The failed sequence requires a fresh native suppression and timed expiry check.

The crowd included 20 creatures protected by the Ground descriptor alone. They received zero terrain attempts,
with two positive controls. The 200-frame sample averaged 0.5223 ms in the field tick and 2.5815 ms across the
three measured methods. All views and meshes were gone at the end. This measures the whole tick, including
the immunity query. It does not isolate the query's cost.

[E39b](../docs/evidence/black-tentacles/flight-reach.json) repeated reach alone with the native suppression service
and observer `ba496071f` (116 s, 134.1 s with restoration, **PASS**). Suppressed Wings permitted one ground
application. Feather Step prevented all attempts until natural expiry. At the first observation 28 ms after its
deadline the buff was gone. The slow returned once without another grapple. All four radii measured 6.096 m.
At −0.15 m the field recorded membership, one check, a grip and one terrain application. At +0.15 m all were
absent. The active Wings hold still received its maintenance roll within 20 ms of the original deadline.
The walls and upper floor blocked the attack while the open controls were caught. No product change separated
E39a and E39b.

### CowWithHat and Call of the Wild

[E40](../docs/evidence/black-tentacles/expanded-dismissal.json) used `bt-fix-14` with `ba496071f`.
The observer DLL SHA-256 for E38b, E39b and E40 was
`58ba13cd6d4e5616ea1db6675142016cdb384580374ff63495d75e7ff652c506`.
These three sessions completed with verified registry restoration, 95 unchanged protected saves, unchanged
installation and no recovery required. E40 loaded only KMG, its observer and the following providers.

| Provider | DLL SHA-256 |
|---|---|
| Call of the Wild 1.14.4c-2.1 | `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915` |
| CowWithHat 1.4.8b | `371dac8f68b1d02e2a6976510d607c785896a8a707f4ecae7c90e0768268a70e` |

CowWithHat was built privately from [unmodified upstream source](https://github.com/MangledMouse/KingmakerCustomSpellsMod/tree/d26793c14957db6fe947986730f4143b5a84a818)
with its original settings and `domination_dismissal` enabled. The owner's distributed DLL was unavailable.
The loaded override was `CowWithHatsCustomSpellsMod.ExpandedContextActionDismissSpell`. Four fresh processes
passed in 594.5 s including restoration.

- **Oakenhide, 118 s.** The first name-based fixture selected `ManticoreLairBoss`, a poisonous Manticore-like
  treant with Airborne and difficult terrain immunity. The native Combat channel recorded three misses on 1
  and a grab on 20 against CMD 39, with 9 damage and no save. Both trips across the boundary kept speed 60
  and maximum agent speed 3.048. The boss had zero terrain attempts or terrain messages. A grounded actor
  in the same field got one application. This control cannot identify the creature in the owner's three screens.
- **Shared dismissal, 163 s.** Both the wizard and party member had the shared ability naturally. A leftover
  local command disappeared. A marked field ended for one standard action. Stale field and expired Grease
  orders cost nothing and left their neighbors alone. Another caster could not dismiss the wizard's field.
  After the last dismissal no field, hold, terrain or control status remained. One view was still visible at the
  30-frame sample during the sinking animation. Subsequent cleanup waited for zero open views. The provider
  separately dismissed a summoned wolf and removed a caster-owned Domination buff. Each command cost a
  standard action and left the field underneath intact.
- **Action bar, 112 s.** One Dismiss Spell, one Escape Grapple and one Escape Grapple (Auto). No Dismiss
  Black Tentacles. The bound legs disappeared on release while the ground effect remained.
- **Coincident fields, 180 s.** Pointer selection reached both fields at identical centers. Choosing either first
  ended exactly that field for one standard and no prepared slot. Each time the other field survived.

### A regular Manticore and enemy orders

| Record | Observer | Fresh processes | Including restoration |
|---|---|---|---|
| [E41a](../docs/evidence/black-tentacles/monster-first.json) | `e3375cbfe` | Regular 88 s and ranged 92 s FAIL | 197.5 s |
| [E41b](../docs/evidence/black-tentacles/monster-choices.json) | `87de02367` | Regular 89 s and ranged 95 s PASS | 200.5 s |
| [E41c](../docs/evidence/black-tentacles/manticore-airborne.json) | `87de02367` | Regular with Call of the Wild 118 s PASS | 135.8 s |

E41a assumed the hostile `CR5_ManticoreStandard` had Airborne. In the standalone game this creature
(`da807351572c540478b703957d863e68`) lacked both Airborne and terrain immunity. It received the slow
twice in two entries. E41b tested the actual traits, including the positive slow, and E41c added only
Call of the Wild to the standalone profile. The creature then had Airborne and immunity to difficult terrain.

| Crossing | Outside / inside agent speed | Ground applications | Terrain log lines |
|---|---|---|---|
| E41b, grounded | 3.048 / 1.524 | Two, one on each entry | 0 |
| E41c, airborne | 3.048 / 3.048 | 0 | 0 |

Both missed on 1, then caught on 20 against CMD 23 for 9 damage with no save. Both included a grounded
positive control. Neither this blueprint nor Oakenhide identifies the subjects of the three playtest screens.

E41a's bandit chose escape in both modes with a 20 ft blowgun and a target initially 7.4 m away.
With a 30 ft bola and target 4.2 m away, the same enemy brain made a paid ranged attack in each mode
and no escape attempt in E41b. E43b shows the separate falchion control.

### Real-time defaults, player orders and persistence

| Record | Observer | Fresh processes | Including restoration |
|---|---|---|---|
| [E42](../docs/evidence/black-tentacles/escape-load.json) | `ba496071f` | Save 84 s and cold load 112 s PASS | 212.5 s |
| [E43a](../docs/evidence/black-tentacles/automatic-first.json) | `ba496071f` | Automatic 124 s FAIL, choices 138 s, orders 185 s and retry 89 s PASS | 552.8 s |
| [E43b](../docs/evidence/black-tentacles/automatic-corrected.json) | `87de02367` | Automatic 127 s PASS | 144.1 s |

E42 reloaded one captive with automatic escape off and one with it on. The choice, grip and retry state
survived without an early attempt. The next field roll arrived 7 ms after its saved deadline.

In E43a combat preparation cleared the seeded cooldown. The actor had a standard action on frame 4064
and tried to escape on frame 4065, before the opt-out click. E43b arranged the unavailable budget **after**
combat preparation. The new grip had the switch on. Turning it off prevented attempts. A legal ordered
attack struck first. On resuming automatic attempts, failure and success were 6.030 game seconds apart.
A fresh untouched grip on frame 4992 produced one resolved failure and one payment on frame 4993
(standard cooldown 0 to 5.967 s). An enemy with a falchion started an escape attempt through its own brain in each mode.

In the other E43a processes the switch stayed armed in turns with zero automatic charges. The fighter
struck and paid before the attack ended with Interrupt. The wizard spent a standard and a prepared slot.
A real-time spell also went first and left autocast intact. Stale commands after dispel, a new grip or a
change of mode produced no roll or payment. The retry intervals with the switch on and with 233 clicks outside combat
were 6.042 and 6.032 game seconds.

### Field behavior and the visible escape number

[E44](../docs/evidence/black-tentacles/owner-field.json) used standalone `ba496071f`. Defenses (204 s),
timing (175 s) and overlap (90 s) passed in 484.6 s including restoration. Freedom of Movement prevented
a grip, enabled a guaranteed paid escape from an existing grip and prevented damage at maintenance.
The swarm and incorporeal controls took no damage. A troll was grabbed for 10. Reentry made a second
check with the same 3. Pause produced no events or clock movement. Cancellation cost nothing.
A double click produced one attempt. After takeover the level 9 field alone maintained the grip.
Ending it left one ground effect and no immediate grip. Level 7 checked on its own round.

[E45a](../docs/evidence/black-tentacles/number-first.json) used standalone `ba496071f` (212.3 s).
The slope passed in 90 s with an ally caught 0.83 m higher on the same floor. The number check
failed in 106 s. The status and actual rolls used 22 and 24 but the observer still searched for a
sentence removed from the ability description. No tooltip number was recorded.

[E45b](../docs/evidence/black-tentacles/number-current.json) repeated just the number check with
standalone `c41485d73` (106 s, 122.2 s with restoration, PASS). The rendered Escape Grapple tooltip,
Held status and resolved action agreed on 22, then 24. With both values in use at once the selected
ally's tooltip still showed its own 22. Three successive holds each provided one copy of each action
and removed them on cleanup.

All sessions E38c–g and E41–45 used the same development ZIP, with the observer identified in each
record. Each lease completed, including the failed checks. Steam Cloud was disabled, the installation
and 95 protected saves were unchanged and registry readback verified without recovery.

### Performance and access

[E46](../docs/evidence/black-tentacles/load-access.json) used standalone `ba496071f`. Load (130 s)
and access (71 s) passed in 217.8 s including restoration. Across 300 frames per sample and 27 units,
the measured methods averaged 0.0105, 1.0563 and 3.2421 ms per frame for zero, one and three fields.
These are timings on one machine. There were no live views, meshes, materials or field objects after
three or eight casts. The same two textures remained. The view left the game dice untouched.
The level 4 scroll had one charge, caster level 7 and a price of 700. The Conjuration list had one
entry at level 4. This check covers availability. Earlier scroll purchase and learning retain their
original evidence.

### Mounted persistence

[E47a](../docs/evidence/black-tentacles/mounted-save-setup.json) used `62c210d04`. The wizard
could not prepare the spell (75 s FAIL). No save was created. The runner blocked the dependent launch
and restored in 91.8 s total. [E47b](../docs/evidence/black-tentacles/mounted-save.json) used
`7209b196e` and brought the spellbook up to the required level. Save and cold load each passed in
79 s (174.6 s total). In exploration a rider and KMC horse were caught in the area. Only the horse was
held. It automatically failed an escape on 1. The game allowed a save. The second process loaded that
specific save with its clock initially held. The actor identities, field, grip, attempt timestamp and
next pulse matched exactly. KMC restored the pair itself. One retry succeeded 6.035 game seconds after
the failure. Outside combat the check is throttled by elapsed game time. The command's price callback
left the standard cooldown at zero.

### Ground orders after escape

| Record | Observer | Fresh process | Total |
|---|---|---|---|
| [E48a](../docs/evidence/black-tentacles/mounted-ordinary.json) | `62c210d04` | Ordinary 97 s FAIL | 114.1 s |
| [E48b](../docs/evidence/black-tentacles/mounted-after-spell.json) | `62c210d04` | Delayed 119 s FAIL | 136.9 s |
| [E48c](../docs/evidence/black-tentacles/mounted-idle-order.json) | `7209b196e` | Idle rider 104 s FAIL | 121 s |
| [E48d](../docs/evidence/black-tentacles/mounted-opening.json) | `1e84aba23` | Ordinary 92 s PASS | 109.2 s |
| [E48e](../docs/evidence/black-tentacles/mounted-travel.json) | `1e84aba23` | Delayed 111 s PASS | 128.1 s |
| [E48f](../docs/evidence/black-tentacles/mounted-regrab.json) | `1e84aba23` | Recapture 108 s FAIL | 125 s |
| [E48g](../docs/evidence/black-tentacles/mounted-clock.json) | `2e56d4952` | Rider clock 99 s FAIL | 116.2 s |
| [E48h](../docs/evidence/black-tentacles/mounted-stall.json) | `baa6eafa0` | Pending order 107 s FAIL | 123.7 s |

In E48a and E48b the rider cast Magic Missile and the pair stood on difficult terrain. The same rider-selected 2 m
order on the navigation mesh was within the displayed native ranges (rider 2.286 m, horse 7.62 m).
Neither body moved. KMC returned `WrongActionState` and said the mount had no movement available
in this paired activation. In E48a a natural 1 missed both actors and the horse still had its standard.
In E48b the horse paid to escape and the rider had spent a standard too. The refusal thus occurred
even without a grapple. The engine's rider turn reports CanMove false after the rider has acted.
The separate KMC decision also checks its own movement allocation. The range alone cannot establish
that a mounted ground order will be accepted.

E48c repeated with a free rider who had issued no order on the new turn. The rider had 3.048 m
left and CanMove was true. KMC still refused. In E48d even an untouched shared activation before
the first spell had the same refusal. The mount's allocation showed Prepared false and zero time
used. [CanMovePairedMount](https://github.com/howardreith/KingmakerMountedCombat/blob/v0.2.22/src/KingmakerMountedCombat/Integration/PairedActivationLifecycle.cs#L132-L148)
requires granted movement. An unprepared allocation cannot supply it. We have no proof of why
the fixture had that allocation or of successful movement in turns after escape.

E48d and E48e checked the refusal and required positive travel in the same field in real time.
Both used the same rider selection and reachable 2 m ground target. The horse and rider moved
0.669 and 0.890 m by the first sample in E48d and 0.683 and 0.903 m in E48e. In E48e the delayed
mount also waited for the resumed turn and paid once on failure. Dispel at frame 4825 interrupted
its next command before it acted. The rider paid for Magic Missile at 4887. The horse waited while
unable to act and paid once on recovery in a new field.

E48f had a different outcome. After the second turn's paid escape the next pulse was due when the
game returned to real time. The same field caught the horse again at frame 4609, before the move at
4624. The order stayed pending. At 4925 the horse could act and had both its standard and Escape
Grapple available. No new escape had occurred. E48g caught a mistaken assumption about the rider's
cooldown on the mode switch. E48h compared the clock across the actual click (5.5 s on both sides).
The same player-issued move was still unstarted 9.872 game seconds later, with the horse ready but
held. The mount scheduler waited for an order that required the hold to end. This is a product
failure on `bt-fix-14`. Neither the movement rules nor the conditions for being in the field changed.

### Escape with a ground order pending

Only `MountedEscape.cs` changed in production after E48h. The focused `black-tentacles` check compiled
production in 17.2 s and ran 17 domain tests in 3.7 s. `Build-Local.ps1 -DevelopmentPurpose bt-fix-15 -DevelopmentTestFilter 'black-tentacles;loader.production-dll'` took 307 s. The 18 selections included
one loader check deferred until the DLL existed. All 17 domain tests and the later loader check passed.
The compiler, package and development receipt agreed. The same 16 reference hashes were verified.

| bt-fix-15 | Identity |
|---|---|
| Producer | `feaccbf12309a2a2ff454db7e9cdd2dc86683ed2` |
| ZIP SHA-256 | `50f6b853c886a06d6d97dddc4f2f3e19ae6e6b53893e7ce00adc3778b00231bb` |
| DLL SHA-256 | `6292edaa425ceb2140c6aef8da553dc25ca82b7cdf0f99ef4cc64e07117585cd` |
| DLL MVID | `b57095f0-d390-46ae-a500-8110c43afac9` |
| Development receipt SHA-256 | `1abd06cb9977b3cb7ec4f049a3c73ad038c4f636ef4343c90288792727be6c1f` |
| Observer from `baa6eafa0`, SHA-256 | `831dbe8a8f24dc9e34c631b330631f5f6dad3fa5e3dd6e6bdf08505d2063600d` |
| Observer from `4255eb0c3`, SHA-256 | `6fcda853d78388869735d1aed5025b3b592b97ceb874a962b2a8f203a4d0e1bd` |
| Observer from `5b6e37ac7`, SHA-256 | `f1188a458abcb6415b03465061de93a49a362ed6d8ece200b98e0627edc281e0` |
| Observer from `61390d422`, SHA-256 | `07384805146e54720f47714269b235bf3d6eb638f71dd799d3ef0570e2922b6e` |

[E49a](../docs/evidence/black-tentacles/mounted-approach.json) repeated E48h on the new build
with the same observer (111 s FAIL, 128.4 s total). In turns the horse paid twice with no rider input
needed, and the rider paid for its own attack between them. Back in real time, the original rider-issued
move survived a further paid failure and success 6.028 s apart. The horse moved 0.645 m and the rider
1.581 m. The observer incorrectly required IsStarted during approach.

[E49b](../docs/evidence/black-tentacles/mounted-arrival.json) checked the actual command result with
`4255eb0c3` (117 s FAIL, 134.2 s total). The original move succeeded at frame 5226 within 0.028 m of
its destination. The next field check caught the horse again on that very frame. The observer expected a
free horse after arrival. The fresh grip left both rider and mount payments intact.

[E49c](../docs/evidence/black-tentacles/mounted-startup.json) staged `5b6e37ac7` to isolate arrival
with a miss on the following field roll. Startup timed out (361 s FAIL, 377.4 s total). The runner
stopped its process and restored the transaction. No in-process identity or gameplay result was recovered.

[E50](../docs/evidence/black-tentacles/mounted-real-orders.json) used the same observer in real time
(106 s PASS, 122.6 s total). The rider's queued actions and switch remained independent. The horse paid
four times across two fields, 5.987, 6.031 and 6.037 game seconds apart. Each failure kept its grip,
each success removed it and ordinary mount melee resumed.

[E51a](../docs/evidence/black-tentacles/mounted-deadline.json) returned to the single shared-turn
fixture (101 s FAIL, 117.9 s total). The caster's next check was due at 43245.338 game seconds.
At the 43243.779 click the horse was free. [E51b](../docs/evidence/black-tentacles/mounted-pending.json)
used `61390d422` and waited for the actual new hold before clicking (113 s PASS, 129.5 s total).
It required the same location, the same field, a fresh grip and no intervening payment. The fixture
reserved a natural 1 for any field roll after the fourth payment to isolate arrival.

* In turns the horse paid on frames 4250 and 4477. A 1 failed and a 20 freed it. The rider's
  standard remained available at both payments. The rider attacked between them.
* The field caught the horse again at frame 4561. At 4577 the rider sent it 2 m. The horse had
  6 s standard cooldown and could not yet act in combat. The rider had 5.46 s before and after the click.
* On the first observed eligible frame (4845) the horse paid and failed. The original move remained
  pending. On 5030 the horse paid again and succeeded, 6.005 game seconds later. At each payment the
  horse's standard cooldown rose from zero to 5.97 s and the rider's stayed zero. No mount melee intervened.
* The same player-issued move completed successfully on frame 5057, 0.048 m from its target.
  This verifies real-time movement after escape. The restriction on interpreting movement in turns
  under [E48](#ground-orders-after-escape) still applies.

### Mounted controls on the corrected build

These controls use the same `61390d422` observer and released KMC diagnostic as E51b.

* [E52](../docs/evidence/black-tentacles/mounted-choices.json) passed both-held (110 s),
  rider-only (91 s) and unmounted (84 s) in 301.7 s. In the first case the horse freed itself before
  the rider. On a later cast the horse failed and the rider freed only the rider. Each of the four
  payments set only the acting creature's standard cooldown to six seconds. When only the rider was
  held the horse struck in place. Unmounted, the companion made no forced attempt on its own turn.
* [E53a](../docs/evidence/black-tentacles/mounted-interruption.json) passed delay (112 s), a
  committed strike (88 s) and a mode switch (87 s) in 304 s. Dispel interrupted an escape at frame
  4860 without a check or payment. The rider paid at 4923. The horse waited through inability to act
  and paid once on recovery. An existing attack still finished and cost its action. Pause and a change
  of mode produced no extra try. The other pair kept its commands and budgets. A 2 m ground order after
  escape again met an unprepared movement allocation in turns. Real-time movement reached 0.677 m
  for the horse and 0.897 m for the rider by the first sample.
* [E53b](../docs/evidence/black-tentacles/mounted-no-hold.json) repeated the no-hold comparison
  (92 s PASS, 108.8 s total). Before any spell the displayed rider and horse allowances were 6.096 and
  15.24 m, CanMove was true on the rider's turn and KMC's movement allocation was unprepared. After
  the miss and rider cast the allowances were 2.286 and 7.62 m and CanMove was false. Both 2 m orders
  drew the same `WrongActionState` and neither actor moved. In real time they moved 0.636 m (horse)
  and 0.860 m (rider) by the first sample. Neither actor attempted escape.
* [E54](../docs/evidence/black-tentacles/mounted-reload.json) saved in exploration (79 s) and loaded
  in a fresh process (78 s), both PASS in 173.6 s. KMC restored the pair. The hold, field, attempt
  timestamp and deadline survived. The next successful escape followed the failure by 6.027 game seconds.

### Local and shared dismissal on the corrected build

The `61390d422` observer checked the active providers, the command paid for and the surviving fields.

* [E55](../docs/evidence/black-tentacles/standalone-dismissal.json) ran KMG alone with the observer.
  Dismissal (103 s), coincident centers (144 s) and icons (82 s) passed in 345.3 s. Two fields shared
  one local control. The caster could choose either. A stale order ended with Interrupt at zero
  standard cooldown. The other field survived. The bar showed one Dismiss Black Tentacles.
* [E56](../docs/evidence/black-tentacles/plain-dismissal.json) added only Call of the Wild 1.14.4c-2.1.
  Shared dismissal (163 s), coincident centers (180 s) and icons (114 s) passed in 473.3 s.
  The caster had the provider's Dismiss Spell and no duplicate. The summon control removed the
  creature and left the field alive. Removing the shared grant for the missing-grant control offered
  the local command with the same control status. It cost a standard, left the other caster alone
  and cleaned up. Both stacks had one Escape Grapple and one Escape Grapple (Auto). Either of
  two fields at one center could be selected first at the cost of one standard and no prepared spell.

Across E34–E56 the runner recorded 47 distinct transactions and leases. The 35 sessions on
`bt-fix-14` had 45 passing launches, 22 failures and one blocked dependent launch. The 12 sessions on
`bt-fix-15` had 17 passes and four failures, preserved in E49 and E51a. Every transaction completed
with Steam Cloud disabled, unchanged installation and 95 protected saves, verified registry readback
and no recovery required. The offline loader safety check passed 229 assertions in 7.3 s, including
96 of 96 required scenarios. These are focused development checks. Full release qualification,
the general roster and the complete module matrix were deferred.

### Fallback instructions after round 12

The missing-grant control in E56 kept the original status and gave the caster Dismiss Black Tentacles.
The old instructions still named only Dismiss Spell. The one production change from `bt-fix-15` adds
a conditional fallback sentence to the spell and status where the shared provider exists. The grant,
targeting, cost and cleanup logic are unchanged.

The focused `black-tentacles` check compiled production in 18.3 s and ran 17 tests in 3.7 s.
`Build-Local.ps1 -DevelopmentPurpose bt-fix-16 -DevelopmentTestFilter 'black-tentacles;loader.production-dll'`
took 478.2 s. All 17 domain tests passed. The pinned loader check passed after compilation.
Strict validation and independent rehashing confirmed the package, DLL and 16 references.

| bt-fix-16 | Identity |
|---|---|
| Producer and observer source | `6647b051e581e6457cbec980c00790e1c6d325af` |
| ZIP SHA-256 | `4aae06cdd6830cad448e96acffec1f2d28c580f2974ee3fc81951ee46451b0a2` |
| DLL SHA-256 | `14fa91af74b9fa9fbd5a730f83d0df798bd37f34b298d74eb8c1a5bf1da66c45` |
| DLL MVID | `60dee209-b391-494f-add3-50813a5ae63e` |
| Development receipt SHA-256 | `deb80a85717ee6ca8935a429640ff65cbc5b96425b0cc0fd4557bbf4280d2206` |
| Observer SHA-256 | `7432bec7e7d90f24a3df4afc822020e31f6f93e63ec5a01621161456903adcc5` |

[E57](../docs/evidence/black-tentacles/fallback-directions.json) repeated only the `cotw.shared` launch on
Kingmaker 2.1.7b with UMM 0.31.1 and Call of the Wild 1.14.4c-2.1 (186 s PASS, 216.8 s total).
The wizard and party member each received Dismiss Spell. The wizard had no duplicate. After withdrawal
of the wizard's grant, the available ability was **Dismiss Black Tentacles**. The same status remained
and both it and the spell said “If you don't have Dismiss Spell, use Dismiss Black Tentacles.”
The other caster kept the shared command. The fallback succeeded, charged the caster and cleaned up.
The summon, targeting and stale-order controls also passed. Steam Cloud was disabled. Restoration verified
the registry, installation and 95 protected saves. The lease completed without recovery.

This brings the follow-up to 48 restored sessions and 90 launch records (63 passes, 26 failures and
one blocked dependent launch). The optional-provider and paired checks retain their own build identities.
No broad retest or release qualification was performed for the text correction.

### Coverage after the owner playtest

These are the current Section 10 dispositions. The 18 rows below supersede the corresponding
[round 11 conclusions](#coverage-through-round-11). They retain the earlier evidence for unchanged
behavior. The other 18 identifiers carry forward as **passed** with the same limits and evidence
listed there. Those are BT01–BT08, BT10, BT20, BT22, BT24, BT28–BT31 and BT33–BT34.

E34–E48 use `bt-fix-14` (`e5d91adae`). The only production change for `bt-fix-15`
(`feaccbf12`, E49–E56) was in the optional Mounted Combat integration. The follow-up in E57
changed only shared dismissal instructions in production. Failed attempts stay with the builds
and observers that produced them. E58–E60 use `bt-fix-17` (`11351d71d`). A pass applies to the behavior and limits in that row.

| ID | Status | Current evidence | Limits |
|---|---|---|---|
| BT09 | passed | E43a–b and E44 retain legal attacks, spells and the paid alternative. E37, E52 and E58c cover rider selection, movement and charge during holds. E31–E33 retain the fresh-order and dual-pistol checks. | Earlier firearm evidence retains its own builds. The paired adapter does not change attack modifiers. |
| BT11 | passed | E01 and E08 show payment without provoking and remaining movement. E50, E51b, E58b/e and E59b/c tie each automatic horse success and failure to one horse standard, preserving the rider's actions. | E48 and E53b could not demonstrate travel during an unprepared shared turn. E58–E59 repeat the turn refusal and real-time arrival on both releases. |
| BT12 | passed | The earlier method, tie and outsider checks still apply. E45b and E60 confirm the live DC. E51b records both bonuses, the winning method and one roll per payment. | No change to method selection. |
| BT13 | passed | E43a, E44, E53a, E58d and E59d cover stale orders, repeat clicks, interruption and replacement. | A later scheduled recapture is a new grip. |
| BT14 | passed | E43a leaves the player's turn manual with the switch armed. E51b, E58b and E59b show two paid horse actions on separate shared turns with the rider free. E52 and E58c cover independent choices. | The automatic exception requires the exact ridden pair. |
| BT15 | passed | E43b first grip starts on. E43a–b cover opting out, player orders and the retry clock. E41b proves paid enemy ranged attacks. E50, E51b, E58e and E59c cover mounted retries. | The stranded enemy control records an attempt. E05 retains the earlier paid enemy escape result. |
| BT16 | passed | E39 and E44 cover Freedom of Movement before and during a hold, including a paid guaranteed escape and protected maintenance. | Gaining protection alone does not spend an action. |
| BT17 | passed | E44 covers immunity and size. E39–41 show flight alone does not prevent checks or damage. | Undead retain the earlier source-only qualification. |
| BT18 | passed | E39–41 verify reach independently of the slow, repeated crossings, movement speeds and terrain logs. | Original monster unknown. Altitude and Kingmaker Flight deferred. |
| BT19 | passed | E43a, E44, E51b, E53a and E58d cover pause, mode changes, the caster's clock and another pair. E04 covers the mode switch 10 ms before expiry. E08 (`play.json`, `fightEnds`) covers combat end. | No duplicate payment observed on the switch. |
| BT21 | passed | E44 shows takeover and the surviving field's next roll. E40 and E56 cover exactly coincident centers. | Tie ordering retains the domain result. |
| BT23 | passed | E42 verifies both repeat choices through a fresh load. E47b, E54 and E58f cover a ridden horse in exploration. | Combat saves retain the game's own refusal. |
| BT25 | passed | E40 and E55–57 cover local and shared actions, cancellation, wrong caster and cleanup. E53a, E58d and E59d observe dispel before payment. | Provider behavior depends on the loaded action and the caster's grant. |
| BT26 | passed | E39 and E44 verify exit and reentry. E01, E05, E08 and E13 retain relocation, death, removal and permitted teleport. | No movement redesign. |
| BT27 | passed | E40, E44 and E46 verify cleanup after dismissal, takeover and repeated casts. E01 and E04 retain expiry timing. | Coincident pulse ordering retains the domain result. |
| BT32 | passed | E40, E45b, E55–57 and E60 check the bar, instructions, live DC and buttons. | Appearance and sound remain for the owner. |
| BT35 | passed | E39 and E46 record timings and cleanup in crowded fields. | One machine. |
| BT36 | passed | E40–42 and E49–60 cover standalone, plain Call of the Wild, CowWithHat and Mounted Combat separately. The earlier neighbor checks retain their stated builds. | No combined three-provider claim. CowWithHat used a private build of unchanged upstream source. |

### Current handoff under Section 12

On [draft PR #301](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/301),
`codex/black-tentacles` targets `master`. The level 4 spell and scroll create one field with independent
checks against each creature. Flight avoids the slow. A held rider still chooses in turns. The ridden
mount automatically spends its own standard to escape. In real time, Escape Grapple (Auto) starts on
and gives legal player orders priority. See the [player guide](../docs/BLACK-TENTACLES.md) and the
[decisions](BLACK-TENTACLES-DECISIONS.md) for the adaptations and supported providers.

| Question | Current developer assessment |
|---|---|
| Mechanically complete | **Yes, within the documented scope.** The 36 current dispositions above combine earlier acquisition, lifetime and persistence checks with E34–E60. E51b, E52, E53, E58 and E59 verify independent budgets. E54 and E58f verify mounted reload. E40 and E55–E57 cover the three dismissal paths. No required gameplay defect remains open in this assessment. |
| What remains uncertain about travel | Successful travel during the fixture's shared turn is **unverified**. KMC also refused the reachable order on an untouched turn before the spell (E53b, E58a, E59a). E51b, E58b and E59b prove that the exact player order can finish in real time. The limitation does not invalidate the paid escape or justify changing KMC movement. |
| Ready for visual review | **Yes.** The [viewing guide](#viewing-guide) identifies the E40 action bar, earlier motion, stills and icons with their own producers. The revised dismissal instructions are recorded in E57. The owner still judges appearance, readability and sound in game. |
| Ready for development review | **Yes.** The draft, evidence and limits are available for review. Independent acceptance of this correction is a separate controller decision. Round 13 covered the preceding scope. The compatibility amendment requires fresh review. The controller's latest verdict and archive on the draft are authoritative for independent acceptance, reviewed commit, target and archive head. |
| Released | **No.** Alpha 1 used the previous `bt-fix-13`. The amended builds are private development candidates. No new tag, version, merge, release or permanent installation. |

## Fresh orders during a hold

Round 10 verified R9-F1 on `1b2ee12d6` and reopened BT09 and BT36. E26 reproduced both fresh-order
refusals on `bt-fix-11`. With the same observer, E27 and E28 show that the next full attack can use the
only legal hand. A release during wind-up exposed one more penalty error in E30. E31–E33
verify the final correction on `bt-fix-13`, including the earlier paid-sequence controls.

| Record | Session | Fresh processes | Including restoration | Result |
|---|---|---|---|---|
| [E26a](../docs/evidence/black-tentacles/fresh-setup.json) | `20261220T222205Z-umm-0.31.1-black-tentacles-pistols` | pistols 141 s | 159.6 s | FAIL |
| [E26](../docs/evidence/black-tentacles/fresh-baseline.json) | `20261220T222731Z-umm-0.31.1-black-tentacles-pistols` | pistols 149 s | 169.1 s | FAIL |
| [E27](../docs/evidence/black-tentacles/fresh-orders.json) | `20261220T223714Z-umm-0.31.1-black-tentacles-pistols` | pistols 153 s | 174.5 s | PASS |
| [E28](../docs/evidence/black-tentacles/fresh-owner-stack.json) | `20261220T224034Z-umm-0.31.1-black-tentacles-pistols-stack` | pistols 151 s, access 77 s | 246.6 s | PASS |
| [E29](../docs/evidence/black-tentacles/fresh-neighbors.json) | `20261220T224502Z-umm-0.31.1-black-tentacles-recheck` | collision 206 s, hands 100 s, attacks 159 s, choices 141 s | 625.4 s | PASS |
| [E30](../docs/evidence/black-tentacles/fresh-release-baseline.json) | `20261220T225614Z-umm-0.31.1-black-tentacles-pistols` | pistols 153 s | 171.0 s | FAIL |
| [E31](../docs/evidence/black-tentacles/fresh-final.json) | `20261220T231605Z-umm-0.31.1-black-tentacles-pistols` | pistols 161 s | 185.3 s | PASS |
| [E32](../docs/evidence/black-tentacles/fresh-final-stack.json) | `20261220T231933Z-umm-0.31.1-black-tentacles-pistols-stack` | pistols 179 s, access 86 s | 288.6 s | PASS |
| [E33](../docs/evidence/black-tentacles/fresh-final-neighbors.json) | `20261220T232444Z-umm-0.31.1-black-tentacles-recheck` | collision 222 s, hands 120 s, attacks 178 s, choices 143 s | 687.5 s | PASS |

All nine transactions verified Steam Cloud disabled for App 640820, the registry against its backup,
unchanged installation and 95 protected saves, and completed leases with no recovery pending. The linked
records bind each session to its loaded DLL, observer, request manifest, results, summary and lease.
E28 and E32 repeat the timing checks with all twelve owner mods including Call of the Wild, then check the spell
lists. E29 and E33 repeat collision, existing hold, reload, queued ability and turn-based checks.

In E33 the separate free, empty single-pistol control clicked once, reloaded, then consumed one
paper cartridge and misfired on an unforced 2 (range 1–2). The pistol broke and the sequence ended.
E29 consumed two cartridges. Both showed the required free reload. The held empty pistol clicked
once without reloading in both sessions. See E33's `freeEmptyObservation` for the log digest and line numbers.

### A new order after payment

The test leaves the wizard's field up after the [grab between shots](#four-scheduled-shots). With automatic
reload still enabled and two spare paper cartridges, the shooter waits out the remaining action cost.
The next attack uses the regular command factory. Both cooldowns are zero. The same hold, guns,
position and conscious target persist with no intervening release or reload. The separate sword
test uses a party member without class grit or firing authority, a loaded main pistol and an off-hand
longsword. Both actors stay in reach. Times are game seconds. Payment gives elapsed time plus
remaining standard cooldown. The wait uses the game clock, which can differ slightly from the action timer.
Both action timers had reached zero at issue even in E28. Order and hold hashes are local to each actor and process. E26 reused
one hash across the two actors' unrelated wind-ups. Actor and order together identify each trace.

| Case | Paid order | Hold | Remaining / waited | Fresh order | Start | Weapon rule | Payment |
|---|---|---|---|---|---|---|---|
| E26 | -2044334080 | 1646494592 | 2.9692 / 2.9780 | 772379648 | refused | none | none |
| E26 sword | independent | -1754866816 | ready | -53393664 | refused | none | none |
| E27 | -1760606464 | -1657666688 | 2.9668 / 2.9710 | 1904401408 | off at 0.0000 | +4 at 0.6118 | 0.6118 + 5.3882 |
| E27 sword | independent | -558385664 | ready | -1170800640 | off at 0.0000 | +10 at 0.8179 | 0.8179 + 5.1821 |
| E28 | 1088656384 | -1047484160 | 2.9885 / 2.9880 | 522764800 | off at 0.0000 | +4 at 0.6666 | 0.6666 + 5.3334 |
| E28 sword | independent | 594072704 | ready | -1051775488 | off at 0.0000 | +10 at 0.7990 | 0.7990 + 5.2010 |
| E31 | -258013952 | 809705984 | 2.9997 / 3.0340 | -505223680 | off at 0.0000 | +4 at 0.6555 | 0.6555 + 5.3445 |
| E31 sword | independent | 2141362944 | ready | 1655762944 | off at 0.0000 | +10 at 0.7792 | 0.7792 + 5.2208 |
| E32 | 515052544 | -1738300928 | 2.9957 / 3.0000 | -1784161280 | off at 0.0000 | +4 at 0.6027 | 0.6027 + 5.3973 |
| E32 sword | independent | -627268224 | ready | -530010624 | off at 0.0000 | +10 at 0.7791 | 0.7791 + 5.2209 |

- **Pistols.** Empty main, loaded off hand. E26 kept two empty main slots and stopped with 0/1 rounds.
  E27, E28, E31 and E32 each fired the off hand once, ending at 0/0. The free comparison disables automatic reload
  so only that pistol is available. Its +8 becomes +4 when held. Base attack +7, Dexterity +2 (down from
  +4), Weapon Focus +1, off-hand penalty −4 and the hold's −2 give +4. With both loaded and already held,
  the main hand alone fired at +8 without a second-weapon penalty, ending at 0/1.
- **Sword.** E26 refused the sword too. E27, E28, E31 and E32 kept the sword's one attack and the pistol's round.
  Base attack +7 and Strength +5 give +12 free and +10 held. The forbidden pistol adds no penalty.
  Both fresh held orders paid once on the weapon rule, with no empty clicks, reloads or spare ammunition spent.
- **Existing sequence.** On each corrected run, free shots rolled at +8/+8/+3/+3 with two reloads.
  Caught after the paid main shot, the shooter skipped the later empty main and the still-loaded
  secondary. Caught in the off-hand wind-up, the shooter finished the second shot at +4 and paid
  no second time. The eight greatsword, paired and lone sword timelines also matched.
- **Earlier failure.** E26a showed both refusals but the free sword had 2.46 s of switch cooldown remaining.
  Both pistol wind-up rolls were four points below expectation. That trace lacks the target-dependent
  modifier breakdown, so the cause is unresolved. E26–E28 and E30–E32 wait for the switch, add Precise Shot to
  isolate melee engagement and record the rule's target modifiers. The observed shooting-into-melee,
  flanking, secondary and concealment adjustments are zero. Pistol rolls use the diagnostic natural 10.

### Field ends between animation and roll

Self-review found that a full attack begun under an existing hold could lose the off-hand shot
yet pay for it when the field ended during the main shot. The diagnostic ends that field one or
more frames after the first animation starts. Release and roll times are seconds on the game clock
from the start event. Payment uses the command’s own elapsed timer, which can differ by a frame.
Each command began with both pistols loaded. Only the main pistol started and discharged. The off
hand stayed loaded and all spare ammunition remained.

| Record | Order | Released | Rolled | Two-weapon modifier | Actual bonus | Payment |
|---|---|---|---|---|---|---|
| E30 | 841248768 | 0.0770 | 0.6260 | -4 | +8 | 0.6465 + 5.3535 |
| E31 | 1541856256 | 0.0620 | 0.6550 | 0 | +12 | 0.6843 + 5.3157 |
| E32 | -2044939520 | 0.0300 | 0.6040 | 0 | +12 | 0.6252 + 5.3748 |

The live hold modifiers expired in all three cases. Dexterity returned to 18 and the direct −2
was gone. E30 still charged −4 for the missing second weapon. In E31 and E32, +7 base attack,
+4 Dexterity and +1 Weapon Focus gave +12. The inner bonus rule identified the same weapon
and the same attack as the active command's `LastAttackRule`. The earlier grab-between-shots
case and the committed off-hand wind-up retained their original timing, modifiers and costs.

### Build and scope for R10-F1

| Item | Identification |
|---|---|
| Before | E26a and E26 use the E23 package and receipt below. E26a observer `a050181e77306b694ab7b1df350c939a63d42e5d`, SHA-256 `289494eb5f8f5b586afad8c0c7230b4c9c2286cddc98cdbad1ca0649b5ee8239` |
| First correction | E27–E30 use `32a0fae73ac97c72c16abf41091bb9ab0e54e451`. Production changes are confined to `BlackTentaclesControl.cs` and `FirearmShotWithholding.cs`. Earlier films and stills remain bound to `bt-fix-8` |
| Package | `KingmakerGunslinger-0.0.215-development-bt-fix-12-32a0fae73ac9.zip`, SHA-256 `5a723be3f31910a0dfec48cdbf55f4d6e73fee6ef72013f57fa7f5500a78f6a2` |
| Mod DLL | SHA-256 `832caae61145920c0153103338976746b1947fe905df21558f10863b363e4a15`, MVID `0fcb18d8-3d6e-4fab-befa-a9c420f6b3a9` |
| Receipt | SHA-256 `b4b93f4ae21d6d4b42052c8adc7556fc16ec91b01958b1fee8d6f55a4dc5a245`, 16 inputs with reference digest `9f2bcd6fcb029d23b0b35a22bcf691993088acbc36b6f4b6f9404543832ccbc4` |
| First observers | E26–E29 at `24fcf5efb23fa21aeb79edcb95943427ccef352b`, SHA-256 `6e6fee2d2c25cf265f3abbe37d51ffd847e5676d84271f082504fa95d780c9c2`. Harness builds took 7.47 s, 10.2 s (failed, missing extension import) and 11.58 s. Only the first and third produced observers used here |
| Offline | `scripts/Invoke-KmgGate.ps1 -Filter "black-tentacles;dual-pistols;full-attack-reload;pistolero-repairs.firearm-shot-restricted-per-shot"`. First 50/51 in 23.6 s. Restored the original explicit attack-start registration checked by the per-shot test. Production and 51/51 passed in 30.0 s |
| Development | Same build and runner commands below with purpose `bt-fix-12`, the listed session manifests and isolated output. Validation, 17 spell tests, exact compilation, separate loader test and packaging took 313.5 s. No release qualification |
| Release control | E30 adds the early field end to the same `bt-fix-12` scenario. Observer `e6680f86962707c8ef8bda88c43181ca3cc9d287`, SHA-256 `fafe6dbe0338713c64838775f45732076b506a38ae7ce0908f338594b0140dfd` (8.54 s) |
| Final | E31–E33 use `d02de876c4629f7d64221c92c374d1bafc7fd659` with `BlackTentaclesControl.cs` corrected in `3481ba0f69e7eab58a01696c45660b52e5a652af`. Observer at the producer commit, SHA-256 `cef752a1c84f436841f3fa9bdd85ef756d013ab021a261f4491ba5382524511a` (8.28 s). The only observer change from E30 checks the actual command, rule and weapon references |
| Final package | `KingmakerGunslinger-0.0.215-development-bt-fix-13-d02de876c462.zip`, SHA-256 `69c2491292453ce43b9b429649065a23345e5bd2dba32fc8b15f1dbf953ada19` |
| Final mod DLL | SHA-256 `ea49028e680e402cc5ec1413dd17a990b73befedf880df63781968116547df04`, MVID `f4796abc-c4f2-4046-ad81-ceff6832ff1d` |
| Final receipt | SHA-256 `f94285f89ee2e1a34de01324e74c1b92c8a007334096bd98a1d4ff2e72e9a023`, same 16 reference inputs. The same 51-case development gate passed in 22.2 s and the scoped build for `bt-fix-13` in 340.5 s |

## Dual pistols after a grab

Round 9 verified the two round 8 notes and requested changes on `eabd1bb4e`. **R9-F1 reopened BT09 and BT36.**
E22 confirms that the last off-hand slot could still fire after a grab. E23 and E24 close that path on
`bt-fix-11`, standalone and with the twelve owner mods. E25 repeats the adjacent controls. E01–E21 and
the nine silent films retain their original build identities. The [viewing guide](#viewing-guide) covers the films and stills.

| Item | Identification |
|---|---|
| Producer for E23–E25 | `eeae70b0fe00d5563a0786ab30d2aa639374f7af`. Only `DualFirearmAttackRuntime.cs` changed in production since E19–E21. The correction is in `49f74b9e0`. Two subsequent commits supplied fixture inputs and corrected an observer expectation. |
| Development package | `KingmakerGunslinger-0.0.215-development-bt-fix-11-eeae70b0fe00.zip`, SHA-256 `081067982ade414259342c7259046b8fbd993c1ed6e5864820073f6ac5c4bde3` |
| Mod DLL | SHA-256 `c8d8c9b317fac7612284c7154cda82f0333296108042d202f635f9be08eeccad`, MVID `05968530-8a1a-4b0d-a251-a90ca71bfc19` |
| Receipt | SHA-256 `fe6787b8f5024df9e25ab4cf5b158fc52fc1a795f42fc1737f25e7b8cb1e8883`. All 16 reference inputs match the digest recorded below. |
| Observer | E23–E25 at the producer commit, SHA-256 `71f506dbef4306bcc6e36caa759de53a905172df0fb0892e666efa0c123df33a`. The earlier observers are identified in E22a and E22. |
| Focused development gate | `scripts/Invoke-KmgGate.ps1 -Filter "black-tentacles;dual-pistols;full-attack-reload"`. Sandbox access to the intermediate DLL failed after 22.6 s. The approved retry compiled production and passed 50/50 in 29.5 s. Three new assertions cover the four slots and a possible later natural attack. |
| Build and runner | Commands below with purpose `bt-fix-11`, the named session manifests and isolated output directories. The development validator, 17 spell tests, exact build, separate pinned loader check and packaging passed in 304.9 s. Harness compilation took 9.96 s, 8.73 s and 7.40 s respectively. |

| Key | Session | Fresh processes | Command including restoration | Result |
|---|---|---|---|---|
| [E22a](../docs/evidence/black-tentacles/pistol-setup.json) | `20261220T211616Z-umm-0.31.1-black-tentacles-strikes` | strikes 115 s | 132.3 s | FAIL |
| [E22](../docs/evidence/black-tentacles/pistol-baseline.json) | `20261220T211951Z-umm-0.31.1-black-tentacles-pistols` | pistols 139 s | 157.5 s | FAIL |
| [E23](../docs/evidence/black-tentacles/pistols.json) | `20261220T212922Z-umm-0.31.1-black-tentacles-pistols` | pistols 134 s | 150.8 s | PASS |
| [E24](../docs/evidence/black-tentacles/pistols-owner-stack.json) | `20261220T213208Z-umm-0.31.1-black-tentacles-pistols-stack` | pistols 142 s, access 67 s | 226.2 s | PASS |
| [E25](../docs/evidence/black-tentacles/pistol-neighbors.json) | `20261220T213612Z-umm-0.31.1-black-tentacles-recheck` | collision 202 s, hands 102 s, attacks 161 s, choices 139 s | 622.5 s | PASS |

E22a and E22 ran against the existing `bt-fix-10` package from the [owner correction records](#owner-corrections). E22a stopped during setup because the original
sword manifest supplied no class identifier. It establishes no pistol result. The new manifests name both
the Gunslinger class and grit resource. E22 records the actual failure and two erroneous modifier complaints
discussed below. Both failures remain failures. All five transactions verified Steam Cloud disabled, registry
readback, unchanged installation and 95 protected saves, and completed leases without pending recovery.

### Four scheduled shots

A stationary level-one Gunslinger received a base attack value of 7, Dexterity 18, Two-Weapon Fighting, Improved
Two-Weapon Fighting, Gun Twirling, Quick Draw and Rapid Reload (pistol). Each pistol started with one
lead ball. Two spare paper cartridges and automatic reloading made four attacks legal. Each real-time
`UnitAttack` built its own plan. The diagnostic natural 10 and matching seed kept misfires out of this comparison.
The wizard used the same timed spell release as the sword controls. The target stayed conscious and in range.
The observed attacker never moved, the hold persisted, and no command paid twice.

Times are seconds from the start of that command. Numbers after the hand identify zero-based slots.
Weapon events are actual `RuleAttackWithWeapon` results with the attack bonus in parentheses.
The final chambers are main/off. The free controls spent both cartridges. The held cases spent neither.

| Case | Command | Animation starts | Payment | Grab | Weapon events | Chambers | Reloads |
|---|---:|---|---:|---:|---|---:|---:|
| E22 free | 1063017472 | main 0 at 0.0000, off 1 at 1.5225, main 2 at 3.0221, off 3 at 4.5233 | 0.6586 | Free | main 0 at 0.6586 (+8), off 1 at 2.1241 (+8), main 2 at 3.6215 (+3), off 3 at 5.1555 (+3) | 0/0 | 2 |
| E22 between | -139028224 | main 0 at 0.0000, off 3 at 3.0334 | 0.6676 | 0.7337 | main 0 at 0.6676 (+8), off 3 at 3.6436 (-1) | 0/0 | 0 |
| E22 windup | -1023141632 | main 0 at 0.0000, off 1 at 1.5021 | 0.6695 | 1.6031 | main 0 at 0.6695 (+8), off 1 at 2.1015 (+4) | 0/0 | 0 |
| E23 free | -1747728640 | main 0 at 0.0000, off 1 at 1.5263, main 2 at 3.0242, off 3 at 4.5244 | 0.6916 | Free | main 0 at 0.6916 (+8), off 1 at 2.1254 (+8), main 2 at 3.6251 (+3), off 3 at 5.1594 (+3) | 0/0 | 2 |
| E23 between | 759660544 | main 0 at 0.0000 | 0.6998 | 0.7991 | main 0 at 0.6998 (+8) | 0/1 | 0 |
| E23 windup | 342091264 | main 0 at 0.0000, off 1 at 1.5005 | 0.6671 | 1.5809 | main 0 at 0.6671 (+8), off 1 at 2.1352 (+4) | 0/0 | 0 |
| E24 free | 751208960 | main 0 at 0.0000, off 1 at 1.5044, main 2 at 3.0304, off 3 at 4.5256 | 0.6853 | Free | main 0 at 0.6853 (+8), off 1 at 2.1271 (+8), main 2 at 3.6846 (+3), off 3 at 5.1486 (+3) | 0/0 | 2 |
| E24 between | -282683136 | main 0 at 0.0000 | 0.6858 | 0.7794 | main 0 at 0.6858 (+8) | 0/1 | 0 |
| E24 windup | 1812086016 | main 0 at 0.0000, off 1 at 1.5260 | 0.6849 | 1.6197 | main 0 at 0.6849 (+8), off 1 at 2.1495 (+4) | 0/0 | 0 |

- **E22.** After the first shot, the hold skipped off-hand slot 1. At 3.0334 s the empty primary in slot 2
  could not reload. Firearm preparation advanced to slot 3, started the loaded secondary immediately and
  discharged it at 3.6436 s. The trace records two starts and two discharges on one paid command.
- **E23 and E24.** During preparation, each change of hand now goes through the live restriction before any
  reload or animation. A legal later slot waits for its own time. After the first shot and grab, the order skipped
  both the empty primary in slot 2 and the secondary in slot 3 at 3.0326 s in E23 and 3.0216 s in E24.
  The secondary stayed loaded throughout both orders.
- **Committed shot.** The E22 observer expected only the direct −2 attack adjustment for a held shooter.
  A pistol uses Dexterity too. E23 and E24 measure the drop from 18 to 14 and the bonus from +4 to +2.
  A secondary that starts before the grab finishes at +4 instead of +8, keeping the same −4 two-weapon
  penalty. Only the Dexterity readings and expected modifier calculation changed in the observer after E22.
- **Neighbors.** E23 and E24 each repeat the eight sword controls. The later paired primary still rolls at +5
  in its original slot, and a committed off-hand sword at +8. E24 includes Call of the Wild and the installed spell
  lists. E25 checks held hands, firearm orders and reloads, turn-based behavior, publication and the settings text.
  The trailing natural limb after two skipped pistol slots is a domain check only.

## Owner corrections

Round 8 accepted `3576d480b` and archived it at `d9aec3aa8`. The owner then asked about ordinary attacks in progress,
two spell conflicts, settings and the two wording corrections. **E15 reproduced a defect on the old build.**
E16–E18 test the first repairs on `bt-fix-9`. E18 found an additional penalty from Call of the Wild.
**E19–E21 cover the sword, publication, settings and adjacent controls on `bt-fix-10`.** E01–E14 still describe their original bytes. Unchanged areas such as saved scroll
consumption and field persistence rely on that earlier evidence. No films or prior receipts were replaced.

| Item | Identification |
|---|---|
| Round 9 product for E19–E21 | `feb54c03fe741723e62e76c66cbe18da27073a62` |
| Harness for E16–E21 | `5f95546ff6bf77c58c2f3a2e6a858de9ec82d413`, SHA-256 `13f514c289d839720e608d326ab1d6b23107e79d9a8d7a7daf348fe785b82aa1`. No harness, fixture, native assertions or manifest changes between the two builds |
| E16–E18 interim product | `5f95546ff6bf77c58c2f3a2e6a858de9ec82d413`, package `KingmakerGunslinger-0.0.215-development-bt-fix-9-5f95546ff6bf.zip`, SHA-256 `451da622b27412fb71c4ca7d13f6bbc18c6d133fbd4eb35f322335b02e3ed953`. DLL SHA-256 `727bc30469b56067050b9047a7f1315443a7bf756100c24e2c59e65a9c3f8879`, MVID `7876332d-7701-49b4-acf5-0dc31d7bfdc1`. Receipt SHA-256 `543acfbe1ff5c14bf130e1e46dc8b7e26e4f13ed4b3f8c63f28cae1d74f52cf1` |
| Development package | `KingmakerGunslinger-0.0.215-development-bt-fix-10-feb54c03fe74.zip`, SHA-256 `0677d04bed6d91b21367d881094d4d558a4e91e2ace7b2b9bc94ff428f818276` |
| Mod DLL | SHA-256 `ee63d867159692ea58baed6345ba6f65cafbce03d0c952cc762a60fa4d63beb6`, MVID `999fe235-72cf-4dab-be8a-a0cdaf8ef31c` |
| Adjacent development receipt | SHA-256 `27e37da1a5f0c6f88f15d31df6cef13e28945b63724de0125637294983725489`. All 16 inputs match the round 8 digest `9f2bcd6fcb029d23b0b35a22bcf691993088acbc36b6f4b6f9404543832ccbc4` |
| E15 only | `bt-fix-8` from the index below. New harness `3cc2fd34f`, SHA-256 `980cbce3e470a319457ba80a6127bf0a5971aa8aede87bb97638b33028eb58f8` |
| Development checks | `scripts/Invoke-KmgGate.ps1 -Filter black-tentacles` compiled production and passed 17/17 in 22.4 s. `scripts/test-domain.ps1 -SkipRepositoryValidation` with `KMG_TEST_FILTER=dual-pistols.plan;full-attack-reload` passed 14/14 in 0.73 s. The controller's submission gate is separate. |
| Build | Same build command as below, changing the purpose to `bt-fix-9` and `bt-fix-10` in separate detached worktrees. The initial preflight for 9 stopped after 6.4 s before the mod was compiled because the ignored game paths were absent. Supplied the same local paths and pinned references. Validation, 17 selected spell tests, exact compilation, the separately bound loader test and packaging passed in 305.4 s and 316.0 s respectively. |
| Runner | Same harness and session commands as below, each session's manifest and its own development purpose. Harness compiles took 7.32 s for E15 and 6.88 s for E16–E21. All ran in disposable copies on Kingmaker 2.1.7b and UMM 0.31.1. E18 and E19 also staged the same twelve owner mods. Their records list the versions. |

| Key | Session | Fresh processes | Command including restoration | Result |
|---|---|---|---|---|
| [E15](../docs/evidence/black-tentacles/strike-baseline.json) | `20261220T195317Z-umm-0.31.1-black-tentacles-strikes` | strikes 129 s | 148.2 s | FAIL |
| [E16](../docs/evidence/black-tentacles/strikes.json) | `20261220T200704Z-umm-0.31.1-black-tentacles-strikes` | strikes 101 s | 118.2 s | PASS |
| [E17](../docs/evidence/black-tentacles/publication-recheck.json) | `20261220T200916Z-umm-0.31.1-black-tentacles-recheck` | collision 201 s, hands 102 s, attacks 154 s, choices 104 s | 578.8 s | PASS |
| [E18](../docs/evidence/black-tentacles/strikes-owner-stack-failure.json) | `20261220T201912Z-umm-0.31.1-black-tentacles-recheck-stack` | strikes 131 s, access 79 s | 231.5 s | FAIL |
| [E19](../docs/evidence/black-tentacles/strikes-owner-stack.json) | `20261220T202945Z-umm-0.31.1-black-tentacles-recheck-stack` | strikes 120 s, access 68 s | 207.9 s | PASS |
| [E20](../docs/evidence/black-tentacles/strikes-final.json) | `20261220T203332Z-umm-0.31.1-black-tentacles-strikes` | strikes 115 s | 132.0 s | PASS |
| [E21](../docs/evidence/black-tentacles/publication-final.json) | `20261220T203558Z-umm-0.31.1-black-tentacles-recheck` | collision 202 s, hands 103 s, attacks 158 s, choices 139 s | 620.1 s | PASS |

Command durations are measured from the creation and last write of each private command log. The records include the
manifest, compiled harness, launch identity and observation digests. Each transaction separately verified Steam Cloud
disabled, registry backup and readback equality, unchanged installation and 95 protected saves, and a completed
matching lease without recovery. These seven transactions are additional to the 141 through E03. The original failure and both stack and standalone outcomes are retained.

### BT09 in real time

The fixture gives the stationary fighter base attack bonus 7, increases the foe's hit points and sets opposing CMD
modifiers so the fighter is held and its target resists. The fighter issues one ordinary `UnitAttack`. A separate wizard releases
the prepared spell through `RuleCastSpell` on the chosen frame. This controls timing without injecting a grab,
a weapon hit or a command cost. The engine determines the full attack, rolls and damage. Each timeline groups
the native start, successful grab, `RuleAttackWithWeapon` and cooldown events under the same order ID.
The fighter never moved, the target stayed conscious and in reach, and no observed hold lapsed before completion.

- **E15.** The first greatsword strike resolved at 0.8211 s. A grab at 0.8895 s still allowed a start at 3.0150 s and a
  second strike at 3.7914 s. The pair's grab at 0.8676 s allowed an off-hand start at 2.0031 s. Its weapon roll lost
  the dual penalty. The wind-up cases also failed. The first observer compared a later greatsword modifier to an
  already-held first strike in that wind-up case. Its extra modifier complaint was a test error. The illegal second
  start and rule are directly recorded. E16 checks modifiers against the matching free strike and distinguishes a
  waiting slot from an animation that actually started.
- **E16.** Free controls made two greatsword strikes, three paired strikes and two longsword strikes. After the
  greatsword's first hit or miss at 0.9965 s, the grab at 1.0922 s led to refusal at 3.0013 s. The paired attack
  paid at 0.8094 s and was caught at 0.9028 s. The off hand never started. The second primary kept its 4 s slot
  (4.0178 s) and rolled at +5 with −5 iterative and −2 held. The single longsword likewise kept both attacks,
  with its later bonus falling from +7 to +5. Each order paid once at the first strike, setting the remaining
  standard cooldown to six seconds less time elapsed.
- **Wind-up.** A greatsword already swinging on a grab at 0.1246 s resolved at 0.8100 s with +10. Its next swing
  was refused. The off hand started at 2.0239 s, was caught at 2.1180 s and resolved at 2.8033 s at +8,
  retaining its −2 two-weapon and −2 hold modifiers. No case replaced the original command.

### The second penalty with Call of the Wild

E18 repeated the same timing controls with the owner's mods. The off hand stayed out after the grab, but the later
primary rolled at +3 instead of +5 in both paired cases. The native bonus sources still included −2 from
`TwoWeaponFightingBasicMechanics`. Spell access passed in its separate process. The failure remains in the record.

The installed Call of the Wild assembly matches the staged SHA-256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`.
Its Harmony 1.2 prefix on `TwoWeaponFightingAttackPenalty.OnEventAboutToTrigger` runs at priority 800 and
applies a modifier itself. E19 uses the same stack and observer with only the Black Tentacles penalty check
ordered before that replacement. Both later primary rolls now show +5. A committed off-hand strike still
receives the native two-weapon penalty and rolls at +8. The same eight checks passed standalone in E20.
The records group all start and weapon events under their order. Times above are from E15–E16.
A `waiting` entry is a deferred slot, with no matching active animation or weapon rule.

### Round 9 build timings

Times are seconds after command start. Each row represents one full attack, with the first strike starting at zero.
A weapon event records an attack even on a miss. The free controls had the same attack bonuses in E19 and E20.
They were +12 then +7 for a single weapon and +10, +10, +5 for the pair.

| Scene | Order ID | First weapon and only payment | Successful grab | Later starts and weapon events |
|---|---:|---:|---:|---|
| E19 greatsword | −442859520 | 0.9650 | 1.0457 | Refused at 3.0009 |
| E19 pair | −855370752 | 0.7996 | 0.8671 | Skips off hand. Primary starts 4.0029, rolls +5 at 4.8010 |
| E19 longsword | −1290991104 | 0.9896 | 1.0594 | Primary starts 3.0230, rolls +5 at 3.9606 |
| E20 greatsword | −2108307712 | 1.0004 | 1.1045 | Refused at 3.0224 |
| E20 pair | −2092143872 | 0.8007 | 0.8666 | Skips off hand. Primary starts 4.0332, rolls +5 at 4.8334 |
| E20 longsword | 1767203072 | 0.7981 | 0.8661 | Primary starts 3.0004, rolls +5 at 3.7654 |

In E19 the first greatsword wind-up was caught at 0.1337 s. It resolved at +10 at 0.9657 s and the second
was refused. In the paired wind-up the off hand started at 2.0314 s before the grab at 2.0982 s. Its +8 attack
occurred at 2.7993 s. The next primary started at 4.0311 s and rolled at +5. The E19 access control also
found 13 lists with a single level-four entry each, including all five Call of the Wild additions.

### Publication and settings

E17 and E21 exercise the same foreign spell with two pairs of changes. Removing a movement-blocking buff leaves the
player spell available. Applying that same buff suppresses publication. A conditional grant gated by a creature-only
fact leaves casting available. Making that fact obtainable through the player feature suppresses it. Both positive and
negative cases preserve the saved spell reference and active field. The existing inert, Grease, list, variant,
class, archetype and rollback controls also ran. The fixture calls the settings formatter in the loaded product
with synthetic blocked and failed startup inputs while publication remains pending. Both point to the mod log.
Live publication states exercise the same formatter. The test checks the displayed text without damaging the installation.

## Round 8 candidate and evidence index

| Field | Value |
|---|---|
| PR, branch, base, checkpoint | #301, `codex/black-tentacles`, 54e396dac, `final` |
| Tested product commit | `daeca8a7bf821f913e8f661bc92aaebc64bdffd3` |
| Harness commits | `daeca8a7b` (DLL `85747d98ca90577b08dd9e5bb35158d90867be53a29e6e5221abb79f9983eec6`); `4e8b87193` (DLL `6d20500fd0c8d9acbf500561f05a528ea674235f8387de3006e365b613ea3e5b`); `18a94c16d` (DLL `fbf0d34ef300c801de26b6860ec07a693a15280d440881ad897be5ee7d940da2`). Each row names the one it used; a later one only corrects scenes of the test harness |
| Package and DLL SHA-256 | `9c8cabf02f0b502391ce11cba206c0a70c8ea6bf66a0e0d306e05abd259df4d1` / `e1b5cd1157c76ab1e647690a13b40baf3cdb1170d8152342e2ff883b1442432a` |
| Package purpose | `bt-fix-8` (development candidate, never a release) |
| DLL MVID | `275aac9f-e286-49fb-922e-6dea46510a82` |
| Changes through round 8 | Changes to the harness, offline tests and records only after `daeca8a7b`. Production code for that round last changed at `dbb3eda97`. The original manifests match the frozen producer. |
| Development receipt | `bt-fix-8/daeca8a7bf82`, kept with the private package; SHA-256 `2856e54283b62f06e664d70ec64ab0bc09755df116f1de2a4cbfd2ff99b9071d` |
| Private build references | 14 files of the installed game (`Assembly-CSharp.dll` `3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb`) and the pinned `UnityModManager.dll` and `0Harmony12.dll`. The receipt lists each digest; lines of "digest, two spaces, path", sorted by path, together have SHA-256 `9f2bcd6fcb029d23b0b35a22bcf691993088acbc36b6f4b6f9404543832ccbc4` |
| Build command | `scripts/Build-Local.ps1 -DevelopmentPurpose bt-fix-8 -DevelopmentTestFilter "black-tentacles;loader.production-dll" -ReferenceBundleDir <private references> -LoaderReferenceDir <pinned loader>` |
| Session command | `scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/<session>.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness>` |
| Harness command | `scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 -SourceDir tools/LoaderCompatHarness -OutputDir <harness> -LoaderReferenceDir <pinned loader>` |
| Game and mods | Kingmaker 2.1.7b, UMM 0.31.1, this mod and the test harness only. E10 adds Call of the Wild 1.14.4c-2.1. E11 adds the owner's twelve: BagOfTricks 1.16.4, BetterVendors 2.0.8, CallOfTheWild 1.14.4c-2.1, CheatMenu 1.2.3, CraftMagicItems 2.1.0, EddicKingmakerRespec 1.0, KingmakerBugfixes 1.3.3, ProperFlanking2 1.2.3-2.1, RacesUnleashed 1.0.11, SkipIntro 1.3.1, TweakOrTreat 1.1.0, ZFavoredClass 1.3.1 |

| Key | Producer and environment | Command or scene, duration and result | Proof, restoration and limits |
|---|---|---|---|
| D1 | `daeca8a7b`, domain tests | `Build-Local.ps1` selection below included all 17 Black Tentacles tests | 16 behavioral tests and one source classification check at build time. This scan supplies no native proof. The current overlap subset passed 3/3 in 4.03 s with `KMG_TEST_FILTER=black-tentacles.overlap` and `scripts/test-domain.ps1 -SkipRepositoryValidation`. |
| D2 | `dbb3eda97` sources, the whole domain suite | Eight overlapping `KMG_TEST_FILTER` groups. 3,480 distinct cases in 3,872 executions, 143.5 s summed runner time | 3,478 passed. `blueprints.ledger-symbolic-link` does not apply on this PC. `loader.production-dll-references-pinned-loader` **failed**, because this way of running gives it no DLL to inspect. That is an exception of the run, not a pass |
| D3 | `daeca8a7b`, build of the candidate | The build command above, 477 s | 17 of its 18 selected tests passed in the first run. The 18th, `loader.production-dll-references-pinned-loader`, was put off there and then run by the same build on its exact DLL: passed |
| E01 | `daeca8a7b`, disposable game copy; harness `18a94c16d` | Session `black-tentacles-first-proof`, `20261219T113954Z-umm-0.31.1-black-tentacles-first-proof`, 182 s: PASS | [Trace](../docs/evidence/black-tentacles/first-proof.json), [fight](../docs/evidence/black-tentacles/first-proof.webm), [field's end](../docs/evidence/black-tentacles/first-proof-field-end.webm). Every check lists its die and the creature's CMD. Seeded dice and high hit points; see `fixture` in the trace |
| E02 | Same candidate; harness `18a94c16d` | Session `black-tentacles-interrupted`, `20261219T125115Z-umm-0.31.1-black-tentacles-interrupted`, 4 launches, 357 s: PASS | [Record](../docs/evidence/black-tentacles/interruption.json). A timeout while recording, a fault in a pending condition and a fault after three hooks. Each drill records what it held when it ended, then a second step finds nothing left and the main character's capacity and injury as found. In the last launch a timeout before recording starts is found to have missed that stage. In every launch, a changed health value or any other leftover put into the clean observation fails the same verdict |
| E04 | Same candidate; harness `18a94c16d` | Session `black-tentacles-mode-end`, `20261219T125729Z-umm-0.31.1-black-tentacles-mode-end`, 125 s: PASS | [Record](../docs/evidence/black-tentacles/mode-end.json). Turn-based mode was switched off 10 ms before the deadline while the seventh round waited for the caster's turn. It opened at that moment; the next step of the clock ended 23 ms after the deadline with no attack. The caster's cooldown was set to place that turn. One transition; the others are in E05 and E08 |
| E05 | `daeca8a7b`, disposable game copy; harness `18a94c16d` | Session `black-tentacles-combat`, `20261219T114321Z-umm-0.31.1-black-tentacles-combat`, 6 launches, 844 s: PASS | [Record](../docs/evidence/black-tentacles/combat.json). One scene per launch: hands and concentration, automatic escapes, dismissal, defenses, timing, access. See `fixture` in the record |
| E06 | `daeca8a7b`, disposable game copy; harness `18a94c16d` | Session `black-tentacles-persistence`, `20261219T090128Z-umm-0.31.1-black-tentacles-persistence`, 14 launches, 1527 s: PASS | [Record](../docs/evidence/black-tentacles/persistence.json). Four legal saves, 11 fresh loads. Includes journeys, dispel, the empty field, saved scrolls through OFF and ON, and a field saved after its caster was destroyed |
| E07 | Same candidate; harness `18a94c16d` | Session `black-tentacles-fields`, `20261219T115748Z-umm-0.31.1-black-tentacles-fields`, 4 launches, 522 s: PASS | [Record](../docs/evidence/black-tentacles/fields.json). Two fields at levels 7 and 9 on one spot, six metamagics against the plain spell, the dismissal highlight ([film](../docs/evidence/black-tentacles/dismiss-highlight.webm)), and the icons in the player's action bar ([film](../docs/evidence/black-tentacles/action-bar.webm)) |
| E08 | Same candidate; harness `18a94c16d` | Session `black-tentacles-play`, `20261219T122031Z-umm-0.31.1-black-tentacles-play`, 4 launches, 570 s: PASS | [Record](../docs/evidence/black-tentacles/play.json). Learning, scrolls and simulated stock depletion, with purchases tested in E14. Also an outdoor slope with small, large and huge bodies ([film](../docs/evidence/black-tentacles/outdoor-slope.webm)); cost and repetition; single rules left over from the other scenes |
| E09 | Same candidate; harness `4e8b87193` | Session `black-tentacles-choices`, `20261219T085307Z-umm-0.31.1-black-tentacles-choices`, 3 launches, 473 s: PASS | [Record](../docs/evidence/black-tentacles/choices.json). Walking speed, invisibility, an outsider's escape, choices in turns, two caster levels; indoor steps ([film](../docs/evidence/black-tentacles/indoor-steps.webm)); in-memory imitations of another spell, and a publication that breaks halfway |
| E10 | Same candidate; harness `18a94c16d` | Session `black-tentacles-cotw`, `20261219T120653Z-umm-0.31.1-black-tentacles-cotw`, 5 launches, 794 s: PASS | [Record](../docs/evidence/black-tentacles/cotw.json). With Call of the Wild: five more lists, learning, scrolls and the supplier; that mod's own Dismiss Spell instead of a command of this spell; the icons |
| E11 | Same candidate; harness `18a94c16d` | Session `black-tentacles-owner-stack`, `20261219T123023Z-umm-0.31.1-black-tentacles-owner-stack`, 4 launches, 532 s: PASS | [Record](../docs/evidence/black-tentacles/owner-stack.json). With BagOfTricks, BetterVendors, CallOfTheWild, CheatMenu, CraftMagicItems, EddicKingmakerRespec, KingmakerBugfixes, ProperFlanking2, RacesUnleashed, SkipIntro, TweakOrTreat, ZFavoredClass: hands and concentration, automatic escapes, lists, learning and scrolls |
| E12 | Same candidate; harness `18a94c16d` | Session `black-tentacles-corrections`, `20261219T112741Z-umm-0.31.1-black-tentacles-corrections`, 5 launches, 711 s: PASS | [Record](../docs/evidence/black-tentacles/corrections.json). Shots, reloads and Gun Twirling, held and free; two fields on exactly one spot, each chosen first; a crowd of 25 in one field ([film](../docs/evidence/black-tentacles/crowd.webm)) and a caster who is gone; the number to beat and the action bar; flight, walls, storeys and the edge |
| E13 | Same candidate; harness `daeca8a7b` | Session `black-tentacles-boundaries`, `20261219T080334Z-umm-0.31.1-black-tentacles-boundaries`, 4 launches, 650 s: PASS | [Record](../docs/evidence/black-tentacles/boundaries.json). Orders overtaken by a dispel, a new hold, a takeover or a change of mode; a monster's grapple, a teleport and what remains of two fields; one protection at a time and an opportunity attack as a control; one free try per six seconds across a takeover and a new cast |
| E14 | Same candidate; harness `18a94c16d` | Session `black-tentacles-market`, `20261219T123942Z-umm-0.31.1-black-tentacles-market`, 9 launches, 673 s: PASS | [Record](../docs/evidence/black-tentacles/market.json). The supplier in nine fresh processes, seven visits and two that only switch the setting: two bought, then the other three, then nothing more; a first visit and a purchase while the spell is off, switched on again; a market from before the spell |
| E03 | Every session so far | 141 sessions, 99 passed and 42 failed | [Restoration](../docs/evidence/black-tentacles/restoration.json): registry read back equal to its backup, owner saves and installation unchanged, transaction succeeded and lease completed, for each one. Digests bind each row to the runner's records |

### How to read the evidence

The 13 passing sessions on `bt-fix-8` contain 64 launches. The E rows sum the runner's per-launch seconds (7,960 s).
Timed session commands, including setup and restoration, took 8,267 s in total. In E01, E02, E04 through E14 order
they took 206, 374, 142, 867, 1,552, 545, 592, 499, 818, 559, 734, 686 and 693 seconds.
Each session ran separately under its own lease. The queue checked log text. Each timed child also recorded exit 0.
The previous `bt-fix-7` set of 62 launches belongs to [round 7](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/301#issuecomment-7861459636).

For each of the 17 attempts on this build through round 8 I matched the launch labels and requested harness steps to the manifests.
I checked the compiled and packaged DLLs, all 16 reference files, the admitted producer and each running game's
loader identity, including the harness digest. E02 required the expected faults and clean second observations.
All attempts, including the four failures, had equal registry backup and readback bytes, an unchanged owner installation
and 95 unchanged saves. Their matching leases completed without recovery. E03 includes earlier builds too.

The [controller](../docs/AGENT-REVIEW-WORKFLOW.md) records the submitted commit, focused receipt and review result separately.
Its required command is `python agent_review.py verify --enrollment kmg-codex-black-tentacles-20261217221020-1171 --gate focused -- -Filter black-tentacles`.
The offline test change replaces a source-text scan with an expiry regression. E12 supplies the firearm behavior.
I reviewed the changed delivery and command paths, list traversal, caster recovery, persistence, field transitions,
native results and films. I corrected the counts, scope of the collision and stock controls, attribution detail,
film cuts and captions. No game rerun or replacement package was needed.

The failed sessions, kept as records:

- 033831Z: registration failed, because a component-naming helper accepts only Elemental blueprints. Fixed.
- 034654Z, 035531Z: the fixture's wizard had no prepared slot.
- 035730Z: every step completed, but the probe miscounted tightened rounds and a tutorial window covered the footage.
- 045248Z: the new residue step found leftovers. The fixture's actors were disposed without leaving the engine's lists, so the next
  fight in that launch stalled. The probe now removes them the engine's way. The step also counted brains instead of comparing them.
- 045933Z: the shared fixture could not create a second hostile in one launch. Each drill now has its own launch.
- 071522Z: the probe asked for an ambiguous engine method.
- 071937Z: **spell:** an order to use a greatsword became a punch with the empty off hand. Also a wandering fixture wizard and a miscounted turn.
- 073320Z, 075134Z: **spell:** swarms and incorporeal creatures were grappled, because their traits were looked up in the wrong collection.
  Also two fixture faults, the pause measurement and a victim that was already dead.
- 084902Z: the probe counted the prologue's protected characters as wrong damage and aimed the highlight badly.
- 090302Z, 091130Z: the probe expected a scroll to be read from the inventory. No aimed scroll can be; see the decision record.
- 091752Z: **spell:** three fields cost more than five milliseconds a frame. Drawing is now about four times cheaper. Also a probe fault.
- 094633Z: **spell:** a party member taken out of play kept its hold. Also a wrong expected difficulty in the probe.
- 110307Z: the field's own later dice were left to chance and a 1 let the wizard go, so there was rightly no check to count.
- 111838Z: the victim of the fatal squeeze was not dead below zero. The game gives these bandits a random race, and this run did not
  record it. With half-orc ferocity given on purpose, E05 shows the same picture: awake below zero, still held, let go at death.
- 121009Z: a squeeze fell into a cast and the engine's own check for damage, left to chance, lost the spell first. The grapple check is
  rightly not asked for then. Staged scenes now fix every die they do not study; E01 and E06 keep free dice.
- 122708Z: the imitated spell meant to have only a name was copied from a variant of a listed spell and kept that link. The spell rightly
  stood aside. The imitation now starts without a parent.
- 140555Z: no field was marked for dismissal. The game writes its pointer from the real mouse in every frame, and the real
  mouse stood elsewhere. Earlier passes of this scene had only followed that mouse and could not tell which field was marked. The scene now
  holds the aim and names the marked field.
- 151303Z (final candidate): the check after an interrupted script found a view still open. It had waited 60 frames, which were 0.7 seconds
  this time and about two seconds in all 26 runs before, while the tentacles of an ended field sink for a second and a half. The check now
  waits for them, with a limit.
- 162001Z (final candidate): two of the four launches with the owner's mods quit after eight seconds, because the game could not load its own
  Steam library, before this spell was set up. The file was intact, and the launches before and after loaded it. The cause is unknown. The
  session was repeated whole.

After the first final review, on corrected candidates (PR 301 trial review and later):

- 175608Z (`f134495fc`): **spell:** the tooltip on the action bar did not show the number to beat, because the game builds it from another text
  than the description window. Fixed at `69b97972e`. Also test faults: an empty weapon's click counted as a shot, a field used in the frame of
  its cast, and a wrong expectation about a caster who is removed.
- 184701Z (`69b97972e`): the fixture wizard walked through its own first field before casting the second.
- 190538Z (`69b97972e`): **spell:** from a character's second hold on, Break Free and its switch were missing from the action bar, because the game
  places an ability there only once and remembers it in the save. The spell's own dismissal had the same fault. Fixed at `b949980da`.
- 191541Z (`69b97972e`): test faults. The stand-in monster threatened with nothing, so the engine ended its grapple at once; the Dimension Door
  used takes the party along; an action was marked as spent without being spent; a fighter's spell failed its concentration check even on a
  natural 20. An order dropped by the engine at the change to turns had also passed without showing a paid attempt.
- 192222Z (`69b97972e`): test faults. With a fighter's sheet open the game lets a companion read the scroll, for every aimed scroll. And the
  engine's list had put the new field ahead of the Grease, so the order meant for the Grease was aimed at the tentacles, as the mark showed.
- 193350Z (`69b97972e`): three saves did not load. The test's seller was saved with a blueprint that only that process knew.
- 202215Z (`69b97972e`): the same stand-in monster fault in the save's fixture.
- 205051Z (`2432b92f5`): test faults. The engine drops an order that waits while the game changes to turns, so there was nothing to pay; a weaker
  field had no rounds left to take over with; and an enemy stood out of its own reach. The scene now gives a new order, waits and stands closer.
- 211432Z (`2432b92f5`): test fault. The summoned crocodile stood out of reach of its own bite, so there was no second grapple to save.
- 215219Z (`e015d26b6`): test faults. The reader of the written save expected another form of the game's list and skipped the file that holds the
  area's creatures, so it found no field. The same file, read correctly, holds the field and all four holds.
- 230126Z (`e015d26b6`): test fault. The scene still expected the older choice between two fields on one spot and ended the other one, so the
  order was rightly carried out.
- 233329Z (`e015d26b6`): test fault. A scene asked for a method by a name that two methods have since the correction of F2.
- 234314Z (`e015d26b6`): one launch with the owner's mods quit after 19 seconds, while the game was starting and before this mod's scene; the
  log ends at the same place as in 162001Z. The cause is unknown. Also a test fault: the charge of a bandit on the fighter was counted as a
  reading of the scroll, which was neither offered nor spent. The session was repeated whole.
- 20261219T000206Z (`e015d26b6`): test fault. Without an enemy near, the game ended the captive's fight during its escape, with the spell switched
  off, so the attempt was free as it should be outside combat, and the scene had expected a paid one. The scene now keeps the fight going.
- 20261219T004516Z (`e015d26b6`): test fault. One of the hall's own people walked into the field that the scene needs empty. Everyone is now sent
  away first.

With the scenes corrected, each scene had passed in one of these runs on `e015d26b6` (`bt-fix-6`). Its films then showed two faults of the **spell**'s own signs: the
nameplate of a creature at the field's centre covered the time on the mark for dismissing, and the held status did not say that no gun can be
reloaded. Both are corrected at `1eb3f6992`, and everything was built and repeated once more.

- 20261219T024622Z (`2441bc200`): test fault, the one of 20261219T000206Z again. The game's timer ended the fight in the very frame in which the escape
  was done, before the scene could read its price. The scene now holds that timer. The session was repeated whole.

The second final review (round 7) then found two faults of the **spell**: a held gunslinger could fire the Dragon's Breath cone, and an empty
spell of the same name, offered by another mod, could switch this one off. The check that followed found the same gap in Stop Bleeding. These,
the price of an order overtaken as it starts and the caster of a loaded field are corrected at `dbb3eda97`, and everything was built and
repeated once more.

- 20261219T075156Z (`daeca8a7b`): test fault. The scene asked for the list of cartridges under a wrong name and stopped before the first held shot.
- 20261219T081501Z (`daeca8a7b`): test fault. The field of the imitated other mod was not in the game's own list of blueprints, so the game could not
  create it and the imitation did nothing. The positive cast control failed. No collision claim depends on that attempt.
- 20261219T082344Z (`daeca8a7b`): test fault, in every launch that loads the first save. The fixture wizard's belt binding changed
  from slot 0 to −1 across the load. The three downstream loads of bt2, bt3 and bt4 were blocked because their writers failed.
  The replacement fixture uses the main party character's belt. The failure remains recorded.
- 20261219T084027Z (`daeca8a7b`): test fault. The order for the cone that the hold overtook fired nothing and cost nothing, but the damage that the tentacles
  did to the same target was counted as the cone's. The corrected observer filters on the gunner and reads the hold after acquisition.
  The four failed session commands above took 698, 524, 986 and 760 s respectively (queue timers).

Sessions up to 142237Z ran on earlier candidates. Two of those had passed every scene: `28909ce72`, and `8980e524c` after it. The second still
showed bright blue tentacles in one moonlit room, so the skin's light was corrected at `5c05a9790`. That candidate's run was stopped between two
sessions when the owner chose the icons and the dismissal rule. Everything was then built and repeated once more.
The three sessions named `skin` (133658Z, 133935Z, 134505Z) looked for the cause of the blue and the right strength, with a throwaway version of
the test harness that swapped materials and light. They are no evidence for the final candidate.

Held bystanders are sometimes released as departed. The recorded positions explain it: the prologue's own script moves each of them at
once to the same point 11.2 m beyond the edge. No held creature walked. The script also removes some bystanders from the area, held or
not, so a hold on one of those ends with no release event in the trace.

## Viewing guide

Open the [playtest action bar](../docs/evidence/black-tentacles/expanded-action-bar.webm) from E40 at
1920 × 1080. The 4.4-second clip is silent at 30 fps. At 0.9 s look at slots 6–9 for the single shared
dismissal, spell and two escape icons. The belt opens over the field. By 3.4 s the log names Escape Grapple,
the escape buttons are gone and the ground effect remains. This scene uses a manual escape.
This is the CowWithHat run on `bt-fix-14`. E55 and E56 verify the standalone and plain Call of the Wild
buttons on `bt-fix-15`. The structured controls establish the default and the action cost. For the mounted
case see [E51b](#escape-with-a-ground-order-pending) for the held order, both actors' budgets and arrival.

The older recordings use the original escape labels. They cannot demonstrate the new switch default, revised flight
rule, mounted actions or CowWithHat compatibility. Sound and visual judgments remain with the owner.

Start with the [ten stills](../docs/evidence/black-tentacles/stills.jpg). The clips below are silent, 1280 × 720 at
30 fps. All nine clips and the stills come from the `bt-fix-8` sessions in the round 8 index. The correction keeps
the palette, motion and icon artwork. Check repeat at playing size and listen to the sounds in game.
Timings use playback seconds. The first few frames of some scenes
show the previous camera position. The two same-spot clips omit the opening tutorial panel.

| Clip | What to look for |
|---|---|
| [First fight](../docs/evidence/black-tentacles/first-proof.webm) · E01 | At 2.1 s the wizard casts. The ally on the carpet is caught while the high-CMD foe is missed. The first Break Free fails at about 5 s. Watch the coils tighten at 12 s, then open after the second attempt at 16 s. The ally steps 1.607 m inside the field. At 21.73 s the film cuts forward to expiry. |
| [Ending alone](../docs/evidence/black-tentacles/first-proof-field-end.webm) · E01 | The same field has caught the ally again. Watch the release and the field sink. |
| [Slope](../docs/evidence/black-tentacles/outdoor-slope.webm) · E08 and [stairs](../docs/evidence/black-tentacles/indoor-steps.webm) · E09 | Compare a bright outdoor cast around 2 s with the moonlit steps around 7 s. Check whether the dark coils remain legible against the floor and different-sized creatures. |
| [Crowd](../docs/evidence/black-tentacles/crowd.webm) · E12 | 25 creatures held together. The clip is 1.37 s long. Still 05 shows the center. |
| [Action bar](../docs/evidence/black-tentacles/action-bar.webm) · E07 | Compare the bound legs beside the portrait and the two escape emblems at 1 s with the belt and remaining ground status at 3.5 s. |
| [Nearby fields](../docs/evidence/black-tentacles/dismiss-highlight.webm) · E07 | At 10–12 s the highlighted circle and seconds change as the caster aims. |
| [Same spot](../docs/evidence/black-tentacles/dismiss-one-spot.webm) · E12 and [Dismiss Spell](../docs/evidence/black-tentacles/dismiss-spell.webm) · E10 | Compare the standalone and Call of the Wild controls. Watch “1 of 2 here” switch to “2 of 2 here” in the first two seconds. The structured records cover both dismissal orders. |

For an owner playtest, use the [player guide](../docs/BLACK-TENTACLES.md). Try the level 4 spell with an ally
and enemy in range. Compare the escape DC before and after a stronger cast. In real time the repeat switch starts on.
Listen for the opening and contact sounds in game. Visual and audio approval remain with the owner.

## Coverage through round 11

The first final review (round 6, findings R6-F1 to R6-F15) had reopened 27 of these rows. The second (round 7) confirmed eight of those
corrections and reopened BT06, BT08, BT09, BT13, BT20, BT21, BT27, BT28, BT30 and BT36. Round 9 reopened BT09 and BT36 for the dual-pistol case. Round 10 reopened the same rows for fresh orders. The evidence for each repair is listed below.
The session descriptions and records identify the fixture setup. The last column names what still rests on a domain test, on source or on a stand-in.

| ID | Scenario | Status | Evidence so far | Remaining |
|---|---|---|---|---|
| BT01 | Arithmetic and caster modifiers | passed | D1. E09: +12, +17 and 22 at caster level 7, +14, +19 and 24 at 9, with the wizard at +30 Strength and +20 to maneuvers | - |
| BT02 | Shared roll and independent casts | passed | D1. E01: 7 dice for 7 rounds, shared by 33 checks over creatures with CMD 6 to 40. E07: two casts on one spot each rolled their own die | - |
| BT03 | Catch and maintenance | passed | E01 recorded 7 catches, 7 misses and 19 successful maintenance checks. Three departures, one escape and two field-end releases were logged. E05 shows release after Freedom of Movement. E08 shows a natural 1 losing the hold. E13 distinguishes immunity from an ordinary natural 20. D1 exercises both natural extremes. | - |
| BT04 | Spawn and entry | passed | D1. E01: initial occupants once each. E08: an empty cast kept its die of 13 for the first entrant | Duplicate callbacks: none are used |
| BT05 | Escape and reentry | passed | D1. E01: no attack after escaping inside; a later pulse caught again. E05: walking out and back in one round was one new attack with the same die | - |
| BT06 | Friendly fire and attribution | passed | E01: the ally and bystanders were treated like the foe; damage named the wizard. E05: the wizard was caught by its own field. E08: a summoned wolf was held and hurt like anyone. E12: behind a corner, behind a sealed wall and on a floor above, a creature inside the engine's own cylinder was neither told of the spell nor attacked; one that was missed was told. With the caster gone, also after a load, nobody else was named as the attacker (E12, E06) | - |
| BT07 | Defenses | passed | D1. E01: current CMD, no save or resistance roll. E05: a natural 20 did nothing to a swarm, an incorporeal creature or Freedom of Movement. E13: no save and no resistance check against the tentacles, while a Fireball asked the same creature for both; two rounds of tentacles drew no blow from an armed enemy, the held ally's own throw did | - |
| BT08 | Damage | passed | E01 recorded 26 damage events for 26 successes across 33 checks. E05 shows physical DR blocking a control blow and letting this damage through, plus lethal cleanup and survival below zero. The nonzero, non-metamagic sample from E01, E02, E04–E09 and E11 contains all values from 5 through 10. E12 and E06 track rule initiators through caster loss. | The prologue protects its own characters; their events read 0 and are not counted |
| BT09 | Restrictions | passed | E01: no movement, -4 Dexterity, -2 attack, no opportunity attacks, all restored on release. E05: one-handed attacks work, a second weapon is left out, a greatsword is refused at no cost and works again afterwards. E09: invisibility gave +2 to the held creature and nothing to the free one. E12: held, Scatter Shot, the Dragon's Breath cone, a targeted musket shot and Stop Bleeding with a musket were refused at no cost, the first two also when ordered before the hold, and a loaded pistol fired its one round; no gun was reloaded, with Rapid Reload, Lightning Reload or Gun Twirling, while the same gunslinger did so when free or merely standing inside. E13: -2 on Trip, Bull Rush and Disarm, none on Grapple. E15 reproduced stale attacks. E18 exposed the extra stack penalty. E19 and E20 verify timed grabs, modifiers and single payment. E21 covers existing holds, firearm orders, reloads and turn-based controls. E22 reproduces the last off-hand pistol shot. E23 and E24 preserve the other round after a grab, with free four-shot and committed wind-up controls. E25 repeats the adjacent checks. E26 reproduces the fresh refusals. E27 and E28 preserve the only usable hand on a new paid order under the same hold, with the expected penalties. E29 repeats the neighbors. E30 exposed a penalty after release. E31 and E32 verify the correct lone primary bonus after release and repeat the earlier orders. E33 verifies neighbors. | E12 uses an uninfused cartridge. No separate infusion pool was measured. The held commands never reach the ordnance commit path (see decisions). |
| BT10 | Concentration | passed | D1. E05: one check each at DC 25 (third level) and 23 (first level); failure by one lost the spell, success cast it; the engine's own check for damage stayed separate; none when free. E08: a first-level scroll against 23 and a spell-like ability of effective level 3 against 25, one check each; a potion, none | - |
| BT11 | Paid escape | passed | E01: failure and success each spent one standard action; movement remained. E08: beside an armed enemy the escape drew no blow and waiting cost nothing. E12: tooltip and status showed 22 and 24 before anything was paid, the numbers the attempts then used; two creatures held at once read their own | - |
| BT12 | Check choice | passed | D1: the two printed examples, the tie and three more pairs. E08: Mobility +25 was chosen and succeeded on a natural 1. E09: a dretch's own Escape Artist counted once in the comparison and once in the roll. One roll each time. E13: at equal bonuses one maneuver was rolled and no Mobility check | - |
| BT13 | Cancellation and spam | passed | E05 covers cancellation and double clicks. E13 shows a real dispel inside the start notification in both modes. The same command and hold generation reach Interrupt without acting, rolling or paying. Each valid control rolls once and pays once. Recapture, takeover, mode switches and stale dismissal are separate controls. | - |
| BT14 | Turn-based control | passed | E01: nothing was spent until the player used the ability. E09: in turns a held fighter struck and a held wizard cast; each paid its standard action, kept its move and stayed held; nobody struggled unasked. E13: with the standard action spent, the button was inactive and a click did nothing | - |
| BT15 | Real time and enemy AI | passed | E05: the switch is off at first, waited for the player's attack, paid once per round and stopped when free. A bandit's own brain paid for one attempt in real time and in turns. E13: with the switch on, the player's spell went first, then one attempt, and the chosen auto-use stayed. Outside combat the next free try came 6.05 s after the last by the switch and 6.06 s by clicking, whichever field held | One enemy type |
| BT16 | Freedom of Movement | passed | D1. E05: active before, it stopped a natural 20 and the slow ground; gained during a hold it changed nothing at once, made the next paid escape certain without a roll, and the next round let go without damage | The engine does not remove the hold by itself |
| BT17 | Immunity and size | passed | E05 excludes a rat swarm and incorporeal giant even on a natural 20, and catches a Large troll. E13 distinguishes acid immunity, VerminImmunities (MindAffecting, Compulsion and Charm), Trip immunity and spell resistance from maneuver immunity. Only the last prevents the grab. | Undead: source only |
| BT18 | Terrain and membership | passed | E01: terrain applied and removed with the field. E08: the edge lies at the radius plus the body, to 15 cm; nothing behind a wall; in the air neither held nor slowed, one attack on landing. E09: 1.02 m/s inside, 2.03 outside. Films: on a slope and on steps. E12: Wings of Air kept a creature out; losing them was one entry on the round's die; suppressed wings and Feather Step did not protect from the grab. Aiming circle, field and drawn edge have the same radius | Kingmaker Flight is a stand-in with that mod's public method. The upper floor was put up for the test; no such place is in reach |
| BT19 | Combat modes, pause and transitions | passed | D1. E01, E04: both mode changes kept one clock, also 10 ms before the deadline. E05: nothing moved during eight paused seconds; three delayed turns gave seven rounds in their windows. E08: the fight ended with a round held; it opened at that moment | - |
| BT20 | Caster unavailable | passed | E05 covers unconsciousness and death. E12 covers removal and induced reference loss in one process. E06 destroys the caster, observes one pulse, saves, then loads in a fresh process. The field retains the original ID outside the game roster. All 29 CMD checks and 29 damage rules name that ID across five remaining pulses and entries. The field ends 20 ms after its saved deadline. | - |
| BT21 | Same and different caster overlap | passed | D1 varies order, ties and expiry. E07 shows a successful takeover. E08 uses different casters. In E13 the stronger cast misses once without a maintenance bonus or damage. Both terrain effects remain. At governing expiry three earlier hits are separate from zero checks and hits at expiry. Terrain goes from two sources to one. The survivor catches 6 ms after its own due time. Escape and dispel are separate cases. | Ties: D1 only |
| BT22 | Other restraints | passed | E05: escaping left a native web in place, and removing the web left the tentacles' hold. E13: escaping the tentacles left a monster's grapple, and its end left the tentacles' hold. E06: this mod's reset of summoned grapples on loading left it too | - |
| BT23 | Save and fresh load | passed | D1 and E06. Saving leaves the live field intact. Eight clock-held loads compare written and live fields and holds. Three full actor comparisons also retain hit points, budgets and retry time, except the separate summon grapple reset. An escaped resident waits for the next pulse. The empty field retains its die on entry. | Combat saves are the engine's own refusal |
| BT24 | Unload and return | passed | D1. E06: a real journey and return brought no attack and no die; the field went on. After 60 skipped seconds it was gone with everything it had given. E06: a field dispelled before the journey did not come back | - |
| BT25 | Dispel and dismissal | passed | D1. E05: a failed native dispel changed nothing, a successful one ended everything; the caster ended the nearer of two fields for one standard action without provoking. E07: pointing at each of two fields marked that one alone. E10, with Call of the Wild: no command of this spell; Dismiss Spell ended exactly the marked field and its ground, for one standard action, and the last one left no hold, ground or status; an order whose field had ended cost nothing and took no other; another spell's area still went by the same command; another caster could not. E12: of two fields on exactly the same spot, each was chosen first in its own setup, without and with Call of the Wild (E10), for one standard action and no spell; the other stayed. E10: an order for a Grease that ended first was void and left the tentacles above it, and the other way around | Dismiss Spell refuses a spot where a creature stands; that mod's rule |
| BT26 | Relocation and removal | passed | E01 shows three bystanders relocated 11.194 m beyond the edge. E05 covers walking out and lethal damage, E08 removal from play and E13 Dimension Door. E12 also releases the coil when another effect removes the restraint. | - |
| BT27 | Expiry and cleanup | passed | D1. E01: ended 21 ms after the deadline; no hold, terrain, control or view remained. E04: no attack at or after the deadline. E08: after three and eight casts no mesh, material, object or view was left. E12: after a crowd nothing was left. E13: from the deadline of the governing field of two on, no check and no damage until the other field's own next round | Coincident pulse: D1 |
| BT28 | Settings and saves | passed | E06 follows the prepared spell, party belt slot 1 and inventory stack of two by saved acquisition marks from bt1 through the OFF save bt3. OFF blocks new casting and copying at zero cost while the existing hold can be escaped and dismissed. After ON the prepared spell uses one slot, the belt scroll casts once and copying leaves one inventory scroll. E09 retains references and a live hold during suppression. E21 checks the settings text when startup ends before publication. | The supplier's saved stock is BT30 |
| BT29 | Ordinary acquisition | passed | E05: Wizard, Sorcerer, Magus and every matching school list carry it once at level 4; lists that exclude conjuration do not. E08: Wizard, Sorcerer and Magus chose it in the game's level-up, prepared or knew it, and cast it for one slot through the game's own selection and ground click | - |
| BT30 | Scrolls, vendors and optional lists | passed | E05 confirms level 4, CL 7 and 700 gp. E08 tests copying, belt casting, UMD success and failure, and simulated stock removal. E08 and E10 compare companion use with a native aimed scroll and a fighter alone. E10 adds five lists. E09 leaves publication open for inert namesakes on all four routes and a Grease field on a class list. The working imitation in E09 suppresses access through a list, offered variant, class grant or archetype grant. Partial publication rolls back. E14 buys two then three, verifies no refill, buys while OFF, and tests migration and unrelated goods. E21 distinguishes removal from application and unmet from obtainable prerequisites. E19 checks installed lists. | Use from the inventory can't aim, as for every such scroll |
| BT31 | Metamagic | passed | E07: Extend 14 rounds, Maximize always 10, Empower one and a half times, Quicken a swift action, Reach farther, Heighten no change; the grapple die stayed free each time | Metamagic put on the spell by the fixture |
| BT32 | Player information | passed | E01, E07 and E08: preview, action bar, status, log and texts match the rules; the aimed field alone is marked with its time. E07, E10: all nine objects carry exactly the [icons the owner chose](../docs/evidence/black-tentacles/ICON-OWNER-DECISION.md); the action bar shows the two escapes with different emblems, and a dismissal of this spell only without Call of the Wild. Film: the action bar. E12: fields on one spot are marked "1 of 2 here" and "2 of 2 here" with their time, and none of the names, icons and bars the game drew over the creatures covered the mark, with one standing at the centre. Break Free, its switch and the dismissal returned to the action bar at each of three holds. E07, E10: the bound legs show only while held, the ground's picture stays after an escape | - |
| BT33 | Motion and transitions | passed | E01 shows distinct searching, grasping, tightening, release and ending, with the missed opponent unwrapped. E12 matches 25 holds to coils, shows all ten replacements and rebuilds 66 coil limbs for 22 holds during pause without new events. | The owner's own visual review |
| BT34 | Visual readability | passed | Films: a dim hall, a bright slope (1.8 m within the field) with small, large and huge bodies, and indoor steps (0.8 m). E12: a crowded field | The owner's own visual review |
| BT35 | Isolation and performance | passed | E08 measured 0.019, 1.249 and 4.0 ms per frame with zero, one and three fields among 27 creatures. After both three and eight casts, two reusable textures remained cached and counts of meshes, materials, objects and views returned to zero. The drawing check found no change to gameplay RNG. E12 measured 3.137 ms with 25 held. | One machine. Figures are the spell's own work only |
| BT36 | Compatibility and restoration | passed | E10 adds Call of the Wild alone. E11 runs the twelve listed mods. E12 checks firearm neighbors and E09 checks alternate publication. E03 covers restoration through round 8. E15–E21 and E22a–E25 include the subsequent restored failures and passes. E23–E25 cover seven launches on the corrected build including the twelve-mod stack. E19 and E24 repeat timed attacks and list checks with the installed mod set. E26a–E29 add two restored failures and seven passing launches on the R10-F1 correction, including the twelve-mod stack. E30 adds a restored failure and E31–E33 seven passing launches on the final package. | Kingmaker Flight and Mounted Combat were not run together with it |

## Historical handoff before playtest

| Conclusion | State |
|---|---|
| Mechanically complete | Developer assessment is yes within the stated limits. E31–E33 verify the correction after the E30 finding. Earlier evidence retains its original builds |
| Ready for visual review | Yes. Motion, lighting, icons and UI are ready for the owner. Sound needs an in-game listen |
| Independently reviewed | Round 10 requested the fresh-order correction on `1b2ee12d6`. See the [controller verdict on draft #301](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/301) for the latest reviewed source and archive |
| Released | No. No version, tag or installation was made |
