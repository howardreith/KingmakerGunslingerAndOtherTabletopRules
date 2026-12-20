# Firearms and Eldritch Archer Ranged Spellstrike

**Open on 2026-12-20.** No in-game result yet. We have no evidence that
Call of the Wild cancels the pistol shot. Keep the original damage path.
Adding damage on spell impact could pay twice or bypass a legitimate defense.

## What the investigation established

The control has to follow the **weapon damage event**. Even the item in the
expanded log can be ambiguous. On 2.1.7b, `ContextActionDealDamage.DealHitPointsDamage`
(IL 0120–0186) copies the attack roll's weapon into the spell damage bundle
when that roll is available. `DamageLogMessage.GetData` (0190–01B5) prefers
the bundle's weapon name. A spell and shot can therefore share both a roll
and an item while dealing damage in different events. One attack line or a
pistol tooltip cannot establish what reached the target's HP.

I checked the following paths in the installed assemblies and 0.0.213 source.

- `UnitUseAbility.Init` checks Eldritch Archer, Spellstrike and eligibility.
  `OnAction` checks the first weapon's ranged flag, stores the spell and
  queues `UnitAttack` (010C–0170). The separate Spell Combat check also
  uses the ranged flag. The [pistol](../../src/KingmakerGunslinger/Blueprints/ProductionFirearmBlueprints.cs)
  derives from the light crossbow and uses one cloned bolt. A Mysterious
  Stranger's alternate grit qualifies. A full attack limited to one shot
  retains its first attack in `FirearmAttackPreview.StandardWhenLimited`.
- CotW's `RuleAttackWithWeapon_LaunchProjectiles_Patch.Prefix` calls native
  `LaunchProjectile(projectile, true)` before the extra bow shot check
  (0020–005A). The native hit path constructs the weapon packet and attaches
  its resolve before dispatching the spell (0000–006D, 00C2–0127).
  `AbilityDeliverProjectile.<Deliver>d__22.MoveNext` reuses a supplied roll
  (035D–03B3). A shared miss is expected. This does not prove eligibility
  on the reported archetype stack.
- `ProjectileHitController.Tick` calls `OnHit` for a projectile that hit
  this frame. `Projectile.OnHit` can return at 00AB on successful deflection
  before the callback and saved trigger. `UnitCombatState.TryDeflectArrow`
  checks the weapon flag, hit, non-natural weapon, feature, cooldown and
  awareness. Clearing the deflection visual does not suppress the check.
  The spell projectile has a separate delivery.
- `RuleAttackWithWeaponResolve.OnTrigger` (000B–0027) rechecks the current
  roll and dispatches the saved damage object. The projectile also holds
  an earlier result snapshot. `RuleDealDamage.OnTrigger` can return before
  calculation for an untargetable target, a protected NPC or an empty real
  bundle. It separately handles immunity, difficulty, temporary HP and HP
  application. A zero final total alone cannot identify DR.

## Focused evidence

[Offline check](../../scripts/Test-SpellstrikeDelivery.ps1) passed 19/19 in
0.65 s using the final diagnostic DLL. The test supplies the donor's ranged
attack type, basic pistol dice, stat output, a noncritical hit and a second
cold packet on the same roll. It runs the actual weapon gates, rule
constructors, weapon damage factory, KMG discharge decision, cartridge
callbacks, CotW's already-eligible postfix, packet formatter and Kingmaker
damage arithmetic. No Unity actors, active Harmony patches, natural rolls,
turn controller, spell cast, projectile flight or HP application were exercised.

- The supplied ranged 1d8 weapon passed the Magus ranged check and had
  `HasNoDamage=False`. A melee zero-dice control failed both gates.
- Paper, loose and Flare each consumed one round without forcing a miss.
  Paper and loose preserved full damage. Only the Flare control set `Half`.
- The trace separated the physical and cold packets sharing an item and
  roll. Substituting the wrong packet on the same projectile failed the
  reference check. A missing packet or a roll changed to a miss returned
  before dispatch. The test induces that change solely as a negative control.
- For **effective** physical reduction after any bypasses, the game's
  `DamageValue.FinalValue` gave the following results for an unmodified
  noncritical 1d8. The independently supplied cold value remained 12.

| Effective DR | Damage for faces 1 through 8 | Fully absorbed |
| --- | --- | --- |
| 0 | 1, 2, 3, 4, 5, 6, 7, 8 | 0/8 |
| 5 | 0, 0, 0, 0, 0, 1, 2, 3 | 5/8 |
| 10 | 0, 0, 0, 0, 0, 0, 0, 0 | 8/8 |

No target, actual bonuses, mitigation, deflection or stacking provider
were identified for the report. These controls cannot assign its cause.

## Resume at the first controlled hit

**Runtime blocked before staging.** The guarded Steam 640820 path could
not verify the Steam user's Windows identity (`Assert-KmgProcessOwner`,
CIM 0x80041003). The isolated loader lab's read-only `Assert-LcPreflight`
could not see the Steam registry key to establish Cloud state. Windows
refused the outside-sandbox retries with error 5. No game launch, deployment,
save access, registry change or runtime lease acquisition occurred. No
existing request in this tag drives the four Spellstrike cases.

Resume from a session that passes the repository's Steam ownership and
safety checks. Use the [guarded runtime procedure](../../docs/WIN10-AUTONOMOUS-RUNTIME-TESTING.md)
with a dedicated, explicitly authorized isolated fixture and validated
diagnostic candidate. Preserve the lease, current intake and exact restoration.
A [manual load observer](../../docs/SAVE-LOAD-OBSERVATION.md) does not authorize
driving the UI. Never use the baseline or a player's save for this test.

Record the stacking provider and version, active mods, Mysterious Stranger 1 /
Eldritch Archer 19 with Eldritch Scion, turn-based mode, exact weapon,
reload mode, Rapid Reload and Paper load. Use an empty off hand, no other
attackers and the same surviving high-HP enemy at about 15 feet without DR,
cold resistance, temp HP, concealment, images or deflection. Start each
pistol trial loaded and functional. Use ordinary noncritical hits.

| Trial | Weapon and action | Spellstrike | Spell Combat | Native status |
| --- | --- | --- | --- | --- |
| A | One pistol attack | Off | Off | Unrun |
| B | Pistol with standard Snowball | On | Off | Unrun |
| C | Stock light crossbow with standard Snowball | On | Off | Unrun |
| D | Pistol with standard Snowball, first shot separately | On | On | Unrun |

Enable the existing verbose firearm trace for the capture only. Save the
`spellstrike.delivery` lines, discharge receipt, natural roll and before/after
HP through both impacts. IDs are local to a single process. Missing controls,
an observer failure, a truncated capture or contradictory IDs leave the trial
unresolved. Keep adjacent follow-up attacks separate.

1. Identify the first attack via `weapon.before`, toggles and pending spell.
   Check `roll.after`, discharge, `weapon.after`, `result` and `queuedDamage`.
   A spell alone without a queued weapon attack calls for an eligibility check.
2. Match `weaponProjectile` and `queuedResolve` at `weapon.impact`. This
   branch adds one read-only Harmony12 postfix on `Projectile.TryDeflectArrow`.
   A true `deflected` establishes the early exit. The feature alone cannot.
   A missing impact calls for a check of projectile exceptions or interruption.
3. Match `resolve.before` by event ID and `resolveDamage` to the original
   `queuedDamage`. Find that exact ID at `damage.before` and `damage.after`.
   Verify projectile and `matchesTrigger`. Compare `partN` raw amount,
   reduction, immunity and halving against `ignoreReduction`, `calculated`,
   `fake`, final, temp HP and HP delta. `afterReduction` precedes immunity
   and final packet adjustments. Confirm spell damage on its own event.
4. If only B fails relative to C, repeat with loose ammunition. If only D
   fails, separate first-shot damage from reload and follow-up scheduling.
   If both weapons fail, verify spell eligibility on a plain Eldritch Archer
   control. Repeat with Scorching Ray after the Snowball comparison.

## Reproduction record

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Invoke-KmgGate.ps1 -Filter 'trace.,discharge.,misfire.,paper-reload.,paper-full-attack.,paper-misfire.,gun-chemist.flare-outcomes'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Test-SpellstrikeDelivery.ps1
git diff --check v0.0.213
```

Branch `codex/firearm-spellstrike-213` starts at `v0.0.213`,
`cdae2395c1c4fb3c1322236f2b85f0255492efe9`. The initial 0.4 s build
stopped on an unavailable download. Reusing the verified local loader pins
restored the focused workflow. All three successful builds passed 46/46
focused tests each. These are separate builds of the same test selection.

| Diagnostic source | Compile + tests | DLL SHA-256 |
| --- | --- | --- |
| Supplied patch before commit `c3d1cf8da` | 26.0 + 3.3 s | `e4437147e9669f78039aed68bc638affbbe899abb92652351eefee86fe55939c` |
| Impact observer `4f0f31927` | 23.9 + 0.6 s | `62bba8eb59a71ffbd5b36a2ba4a3e15e66879f064e0f31c1981faf0fb936fa09` |
| Final observer `378c9b400859a9e2bcc9c54e549a7ca343236ce0` | 22.8 + 0.6 s | `77f1863ca911aad8a62627ebf1dc48ff2e173d7530d7570b0e368c0a622fe9da` |

The intermediate formatter referenced Unity name lookup and failed outside
Unity with an ECall error. The final version isolates that lookup from the
tested managed formatter. Final DLL MVID `b515a184-267a-43d9-8850-cdadfefc0466`.
The test script is at `0a55d2366`. The supplied patch SHA-256 is
`7d4395edd46a798abfb8a0a0661ebc5c6ad899be5b8967030cf407d65ffed1ad`.
Game 2.1.7b and CotW 1.14.4c-2.1 hashes and MVIDs matched the
[qualified binary identities](../../docs/FAVORED-CLASS-COMPATIBILITY.md).
The build used pinned UMM 0.31.1 and Harmony12 1.2.0.1. Installed UMM
0.33.0 and Harmony12 hashes matched the [loader profile](../../scripts/compatibility/loader-compat/loader-profiles.json).
No package, distribution, full suite, release qualification or gameplay fix.
