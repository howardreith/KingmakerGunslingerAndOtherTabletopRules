# Known issue S03-A: Heirloom Katana lost 4 to hit in two hands with Arms and Armor

31 December 2026, branch `codex/ki-s03a-katana-two-hands`. Disposition: `FIXED`.

**For players:** with the mod Arms and Armor installed, a character whose only katana training is Heirloom Weapon no longer loses 4 on
attacks with the katana in two hands.

## Scope

- Base: `master` at `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` (v0.0.223), merged into this branch and still current at the check before handoff.
  The work started on `bfa1090a6` (v0.0.222).
- Other open PRs, checked at intake and again before handoff (31 December 2026, 21:24), all drafts: #303 (`664ef57df`), #331 (`7af94fca6`),
  #332 (`fba749676`), #333 (`3080939da`), #334 (`209d64d77`), #335 (`d1e2ee1c5`), #337 (`3a674eddf`), #338 (`621a67207`), #339
  (`2690b8bf7`) and #341 (`d9d8d7d99`). Shared are only registration lines: the project file (#331, #332, #335, #339, #341), `Main.cs`
  (#341) and `DeedLifecycleProbes.cs` (#303, #331, #339). #331 changes other parts of the eastern weapons: names and named effects.
- Changed: `Compatibility/EasternWeaponArmsArmorPenalty.cs` (new), one line in `Main.cs`, a probe and three session files.

## Cause and change

Arms and Armor has its own penalty for untrained use. For a weapon like the katana it spares the two-handed grip only for one particular
feature, *Martial Weapon Proficiency*. Heirloom Weapon covers that grip as well, but was not recognized.

| Attack with a katana | Before | Now |
|---|---|---|
| Two hands, trained through Heirloom Weapon | -4 | 0 |
| One hand, without exotic training | -4 | -4, once |
| Untrained wielder | -4 | -4, once |
| Any other weapon | Arms and Armor's rule | Unchanged |

This mod only passes over Arms and Armor's penalty for exactly those attacks. It adds no bonus, feat or proficiency. Without Arms and Armor
nothing is patched. It binds by name and signature, not by version, so another build of Arms and Armor with the same names and signature is
patched as well. The results below cover only the tested copy, 1.0.10.

## Proof

Four sessions on DATA (Windows 10), each in its own disposable game copy, loader 0.31.1. The number is what an attack roll loses because of
missing training. It compares the same wizard, weapon and enemy with and without the exact exotic proficiency.

| Katana, wizard with Heirloom Weapon | 0.0.223 with Arms and Armor | Repaired, with Arms and Armor | Repaired, three mods together | Repaired, without Arms and Armor |
|---|---|---|---|---|
| Two hands | **4** | 0 | 0 | 0 |
| One hand (a dagger in the other) | 4 | 4 | 4 | 4 |
| Back to two hands | **4** | 0 | 0 | 0 |
| Other weapon set and back | **4** | 0 | 0 | 0 |
| Saved and loaded in a new game process | Not reached | 0 | 0 | 0 |
| Session | `20270101T020633Z`, fail as expected | `20270101T020814Z`, pass | `20270101T021221Z`, pass | `20270101T021824Z`, pass |

The three mods are Call of the Wild 1.14.4c-2.1, ZFavoredClass 1.3.1 (both as installed on DATA) and Arms and Armor 1.0.10. Arms and Armor is
not installed on DATA: the tested copy was built here from its published source (GitHub `bfennema/KingmakerArmsArmor`, commit `7868fe4`), DLL
SHA-256 `52a21342…`.

**Where each number comes from.** Every attack roll is taken apart into its sources. Nothing was left unexplained in any row.

| Attack | 0.0.223 | Repaired |
|---|---|---|
| The attack order the game itself carried out | -4 from Arms and Armor's "Non-Proficiency Penalty", +2 flanking: -2 | +2 flanking, no penalty: +2 |
| Two hands, rule calculation | -4 from the same source | No modifier |
| One hand | -4 from the same source, -4 two-weapon fighting | The same |

The probe judges Arms and Armor's part on its own, not the total. On 0.0.223 it therefore failed the ordered attack although flanking had raised
the total.

**Arms and Armor's real option**, "Equip weapons without weapon proficiency (-4 to hit)". It is on by default. The test switched it off in that mod's own settings
object, saved it with that mod's own save function, and started the game again:

| | Option on (default) | Option off | Arms and Armor absent |
|---|---|---|---|
| The mod's penalty feature on the wizard | Yes | No | No |
| An untrained wizard may equip the katana | Yes | No | No |
| The heirloom's wielder may equip it | Yes | Yes | Yes |
| Heirloom katana in two hands | 0 | 0 | 0 |
| Greatsword, untrained | 4 | 0 | 0 |
| Wakizashi, nodachi, branched spear, untrained | 4 | 4 | 4 |

- **Weapon set.** The probe reads the active set and the weapon in hand at each step: set 1 with the katana, set 2 with a dagger, set 1 with the
  same katana. A change that did not happen would fail. The numbers in the row "Other weapon set and back" were taken after that.
- **Neighbors**, the same before and after the repair: an untrained wizard loses 4 once, with either grip. Martial Weapon Proficiency loses 0 in two
  hands and 4 in one. Exact exotic proficiency loses 0.
- **Builds:** released 0.0.223 (package `a621840a…`, DLL `87b5de45…`); repaired package `9ce0786a…`, DLL `24df7abf…`, made from `929f4af60`.
  Later commits change only documents and this record. The test harness is DLL `6dd73427…`; built again from the source in that commit it is
  the same file.
- **Restoration**, observed after every session: the owner's saves and mod installation are unchanged, the game's registry settings have the same
  hash as before (this includes the resolution), the transaction is completed.
- All values: [evidence](../evidence/known-issues/s03-a-katana-grip.json). Wide gate (`-Filter .`): 0 failures; the count is in the controller's
  record.

## Limits

- The attack rolls come from the game's own rule calculation, one from a real attack order. The wizard, the enemy and the weapons are made for the
  test, and the training is given directly, not chosen on the level-up screen.
- With the option off, weapons the wizard may not equip were put in the hand by the test, only to measure them. No player can reach those rows.
- Rollback: revert this branch. Nothing is saved.
