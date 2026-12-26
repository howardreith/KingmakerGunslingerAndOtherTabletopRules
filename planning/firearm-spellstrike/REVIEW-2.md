# Review 2 | Redirected misses | 2026-12-20

**F3 reproduced and corrected. The gameplay report remains open.** All
three redirected results now classify as `Miss` with zero weapon applications
and zero spell events in the managed fixture. This correction affects the
diagnostic trace and reader only. It gives no cause for lost damage on a hit.

## Reproduction

The previous fixture kept the unit as the projectile target throughout.
With the [previous DLL and reader](REVIEW-1.md#revision-and-evidence),
I supplied a point-only `MissTarget` before launch and assigned that same
wrapper to `Target` after the launch callback. Each of `Miss`, `DodgeAC`
and `Concealment` raised `Unbound launch or impact.` The reproduction
took 0.93 s. All three impacts had `sameTarget=False` with the correct
original unit on the resolve. The old trace lacks the new reference check.

I verified the following instructions in the hash-checked 2.1.7b assembly.

| Method | IL | Observation |
| --- | --- | --- |
| `RuleAttackWithWeapon.LaunchProjectile` | 006F-00A9 | Launches with a null damage packet and calls `CalculateMissTarget`. |
| `RuleAttackWithWeaponResolve..ctor` | 0000-001B | Retains the attack's original target. |
| `Projectile.CalculateMissTarget` | 0226-0232 | Stores a new `TargetWrapper(Vector3, float)` with no unit. |
| `Projectile.Tick` | 0024-006A | Results 3, 4 and 8 assign `MissTarget` to `Target` on the first tick. |
| `Projectile.OnHit` | 00A4, 00D1-00F9 | Runs the deflection check before dispatching the saved trigger. |

The [observer](../../src/KingmakerGunslinger/Diagnostics/CombatTracePatches.cs)
records `ownMissPoint` only at impact. It requires a non-null miss wrapper
with no unit, `IsUnit=False` and reference equality with the projectile's
current target. The [reader](../../scripts/Read-SpellstrikeDelivery.ps1)
requires this flag and `sameTarget=False` for those three results. All
other results require the original unit. The roll and projectile snapshot
must agree. The attack, actor, original target, roll, projectile and resolve
identities stay bound through the callbacks. A miss requires zero queued
damage, a matching empty resolve, no deflection and no damage callbacks.

## Corrected build

The [F3 code diff](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/compare/962922eff67e397948ceb7f954009f01299b63e2...eca3419aa6bfe0969b67592d8323488d4d35044a)
covers the observer, reader and [managed fixture](../../scripts/Test-SpellstrikeDelivery.ps1).
The GitHub app created its own commit with the same Git tree as the local
build. All three files were present at compile time and stayed unchanged
for the managed checks and file replay.

| Evidence | Identity |
| --- | --- |
| Local build commit | `07860b64acd111472efc886b635407d2adfa6c25` |
| GitHub code commit | `eca3419aa6bfe0969b67592d8323488d4d35044a` |
| Shared code checkpoint tree | `400a8915524d11975df7253c80fc545fd2a18273` |
| Observer blob | `758d77d11f9a3926b3c0cd69ee318aa19ae9dce0` |
| Reader blob | `509ed13637974270f3a7136d35c17b0817206d97` |
| Managed tests blob | `ae4b5358deeed6eebeefafcd936b664c8542fcc3` |
| KMG diagnostic DLL SHA-256 | `2e49ea07fa955e27d76d5574bba0797e6c190985302dc2f8f90e93157a3559a9` |
| DLL MVID | `f48d2bfa-5e28-4728-9fe2-776c3ae3698c` |
| F3 patch SHA-256 from local `2abb0caf1` | `245ef12bde92505c392a2d41d3b609374bd270d6df9290e40dccdc3566610eee` |
| Code diff SHA-256 against `v0.0.213` | `2e6cfdc71b789fad71af933ed9ed3359568b7857d30dd5c8a048db44619cfc1e` |
| Synthetic log SHA-256, UTF-8 with BOM and CRLF | `6417184ded68ece658ab179d05cc6554867f8b9c76f38cd168c4da0b9ecf09e9` |

The build used pinned UMM 0.31.1 and Harmony12 1.2.0.1. The managed test
matched the installed game, CotW 1.14.4c-2.1 and Harmony12 reference hashes.
The commands below use Windows PowerShell in the reviewed checkout.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Invoke-KmgGate.ps1 -Filter 'trace.,discharge.,misfire.,paper-reload.,paper-full-attack.,paper-misfire.,gun-chemist.flare-outcomes' -TimingPath artifacts/review2-07860b64a/timing.jsonl
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Test-SpellstrikeDelivery.ps1 -ShowSynthetic
git diff --check v0.0.213 HEAD
```

## Results

Production compiled in 18.0 s. The focused tests passed 46/46 in 0.5 s.
The managed tests passed 55/55 in 1.10 s. The file reader replayed 12/12
shots in 0.27 s from one saved synthetic log. These are the same supplied
cases used by the managed tests. They do not exercise Unity flight, natural
rolls, native deflection, live HP changes or Spell Combat scheduling.

| Attack | Roll and projectile | Original unit at impact | Own miss point | Resolve | Outcome | Weapon / spell events |
| --- | --- | --- | --- | --- | --- | --- |
| 63 | ArmorAC | Yes | No | 66 | Miss | 0 / 0 |
| 67 | Miss | No | Yes | 70 | Miss | 0 / 0 |
| 71 | DodgeAC | No | Yes | 74 | Miss | 0 / 0 |
| 75 | Concealment | No | Yes | 78 | Miss | 0 / 0 |

The three redirects supply both toggles on the first attack. The remaining
replays covered an ordinary hit, both toggles, active and expired cooldown,
true deflection, full DR, immunity and temporary HP. On supplied shot 14,
projectile 16 queued event 18 through resolve 17. Event 18 showed 6 physical
damage and HP 88 to 82. Snowball event 19 on projectile 20 showed 12 cold
damage and HP 100 to 88. These values check attribution only.

To replay the saved synthetic log, point `-Path` at the extracted file.
The reader needs no game assemblies. New captures require their own verified
DLL MVID and attack IDs. Pair old logs with the matching historical reader.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Read-SpellstrikeDelivery.ps1 -Path ./synthetic.log -AttackId 67 -ExpectedMvid f48d2bfa-5e28-4728-9fe2-776c3ae3698c
```

### Individual results

I compared the new PASS lines with the [previous records](REVIEW-1.md#individual-results).
The same 46 named focused tests and 39 managed checks passed again. The
single prior `Shared miss counts no application` check was replaced with
the following 16 results. The positive shot assertion now also checks the
first flag, queued event ID and physical component.

```text
PASS Miss uses its own point and applies no weapon or spell damage
PASS DodgeAC uses its own point and applies no weapon or spell damage
PASS Concealment uses its own point and applies no weapon or spell damage
PASS ArmorAC retains the unit despite a stored miss point
PASS Reject both with forcePoint
PASS Reject both with otherUnit
PASS Reject ArmorAC with forcePoint
PASS Reject Miss with otherUnit
PASS Reject Miss with otherPoint
PASS Reject Miss with unitAsPoint
PASS Reject Miss with nullPoint
PASS Reject Miss with wrongResult
PASS Reject deflected miss
PASS Reject queued damage on a miss
PASS Reject damage on a miss
PASS Reject changed original unit on a miss
```

The unrelated-point case uses identical coordinates in a second wrapper.
The wrong-result case changes only the projectile to `DodgeAC` after a
`Miss` launch. Each new rejection test checks its specific failure reason.

No broad test suite, release qualification, game session or deployment ran.
The [controlled trials](STATUS.md#resume-with-a-controlled-hit-and-retain-spell-combat-for-acceptance)
still require an authorized isolated fixture and the guarded runtime checks.
