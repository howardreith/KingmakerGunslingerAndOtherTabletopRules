# Known issue S03-A: Heirloom Katana lost 4 to hit in two hands with Arms and Armor

31 December 2026, branch `codex/ki-s03a-katana-two-hands`. Disposition: `FIXED`.

**For players:** with the mod Arms and Armor installed, a character whose only katana training is Heirloom Weapon no longer loses 4 on
attacks with the katana in two hands.

## Scope

- Base: `master` at `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222), still current at the check before handoff.
- Other open PRs, checked at intake and again before handoff (31 December 2026, 17:06): #303 (`664ef57df`), #329 (`4ac9ac9a1`),
  #331 (`2f49abfd6`), #332 (`fba749676`), #333 (`3080939da`), #334 (`d0e4610db`) and #335 (`7895ce014`), all drafts. Shared with
  them are only registration lines: the project file (#329, #331, #332, #335), `Program.cs` (#329, #331, #332, #334) and
  `DeedLifecycleProbes.cs` (#303, #329, #331). #331 changes other parts of the eastern weapons: names and named effects.
- Changed: `Compatibility/EasternWeaponArmsArmorPenalty.cs` (new), one line in `Main.cs`, a domain test, a probe and three session files.

## Cause and change

Arms and Armor has its own penalty for untrained use. For a weapon like the katana it spares the two-handed grip only for one particular
feature, *Martial Weapon Proficiency*. Heirloom Weapon and other broad martial training cover that grip as well, but were not recognized.

| Attack with a katana | Before | Now |
|---|---|---|
| Two hands, trained through Heirloom Weapon | -4 | 0 |
| One hand, without exotic training | -4 | -4, once |
| Untrained wielder | -4 | -4, once |
| Any other weapon | Arms and Armor's rule | Unchanged |

This mod only passes over Arms and Armor's penalty for exactly those attacks. It adds no bonus, feat or proficiency, and binds by name and
signature, not by version. Without Arms and Armor, or with a differently built one, nothing is patched.

## Proof

Four sessions on DATA (Windows 10), each in its own disposable game copy, loader 0.31.1. The number is what an attack roll loses because of
missing training. It compares the same wizard, weapon and enemy with and without the exact exotic proficiency.

| Katana, wizard with Heirloom Weapon | 0.0.222 with Arms and Armor | Repaired, with Arms and Armor | Repaired, three mods together | Repaired, without Arms and Armor |
|---|---|---|---|---|
| Two hands | **4** | 0 | 0 | 0 |
| One hand (a dagger in the other) | 4 | 4 | 4 | 4 |
| Back to two hands | **4** | 0 | 0 | 0 |
| Weapon set changed and back | **4** | 0 | 0 | 0 |
| Saved and loaded | Not reached | 0 | 0 | 0 |
| Session | `20261231T212141Z`, fail as expected | `20261231T212340Z`, pass | `20261231T212709Z`, pass | `20261231T213223Z`, pass |

- The three mods are Call of the Wild 1.14.4c-2.1, ZFavoredClass 1.3.1 and Arms and Armor 1.0.10, the versions Howie has installed.
- An attack that the game itself carries out has a total of -2 on 0.0.222 and +2 on the repaired build, with the same flanking bonus.
- Neighbors, the same before and after: an untrained wizard loses 4 once, with either grip. Broad martial training loses 0 in two hands and 4 in
  one. Exact exotic proficiency loses 0. Wakizashi, nodachi and branched spear lose 4. A greatsword loses 4 with Arms and Armor's option on and
  0 with it off, which is that mod's own rule.
- With Arms and Armor's option off, the katana already lost nothing in two hands on 0.0.222; that stays.
- Builds: released 0.0.222 (package `8c575edd…`); repaired package `c0bba2c6…`, DLL `2759a028…`, made from `26ccf0832`. The later commits
  change only the probe and documents.
- Restoration after every session, observed: the owner's saves and mod installation are unchanged, the game's registry settings are restored
  (this includes the resolution), the transaction is completed. The sessions used a disposable copy of the game, not the installation you play.
- All values: `evidence/known-issues/s03-a-katana-grip.json`.
- Wide gate (`-Filter .`): 3555 of 3559 registered tests, 0 failures.

## Limits

- The attack rolls come from the game's own rule calculation, one from a real attack order. The wizard, enemy and weapons are made for the test.
- Arms and Armor's own option to switch the penalty off keeps working.
- Rollback: revert this branch. Nothing is saved.
