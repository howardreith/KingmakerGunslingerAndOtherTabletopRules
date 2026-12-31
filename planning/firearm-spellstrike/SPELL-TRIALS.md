# Firearms and Ranged Spellstrike | Native spell trials

**The reported loss of pistol damage was not reproduced in this unstacked
configuration.** Both first shots were noncritical hits. Each pistol's
queued damage event applied once. Each spell applied separately on the same
roll before any subsequent shot. There is no evidence here for supplemental
damage or a gameplay patch.

| Spell | Pistol | Spell damage | HP after first shot and spell | Weapon command |
| --- | ---: | ---: | ---: | --- |
| Scorching Ray | 5 physical | 21 + 26 + 22 fire | 5,000 → 4,926 | Interrupted after all damage |
| Snowball | 1 physical | 29 cold | 5,000 → 4,970 | Succeeded |

## Tested configuration

- Kingmaker 2.1.7b, UMM 0.33.0.0, Tabletop Expansion 0.0.213 with
  delivery diagnostics, Call of the Wild 1.14.4c-2.1 and the isolated
  loader harness. No other mods were active.
- Mysterious Stranger 1 / Eldritch Archer 19, prepared Magus book at
  caster level 19. Turn-based combat, Ranged Spellstrike and Ranged Spell
  Combat enabled. Each run spent only its selected slot.
- Early pistol `a303d71d244640959827e9464df5a867`, empty off hand, Rapid
  Reload and automatic Paper reload. Each setup consumed one of 32 Paper
  Cartridges, leaving a Normal pistol with one round. Both first attacks
  discharged that round without a misfire.
- A fresh instance of the same 5,000 HP target at 5.18 m, inside the
  pistol's 20 ft range increment. The target checks and event details
  showed no deflection, mitigation, immunity, halving, temporary HP or
  unrelated damage. Neither first roll was forced.
- One observation per spell. The reporter's Eldritch Scion stacking
  provider and original enemy were not part of these runs. No missing
  damage occurred to trigger crossbow, ammunition or toggle controls.

For each spell the first attack ID in the weapon command matched the
first roll's weapon rule. The cast context and its execution process
agreed on the shared roll. The reader identified the queued event by the
weapon projectile and resolve. The spell events had their own projectiles
and the selected spell's ability ID. We checked each component, final
amount and HP change against the independent watched damage list. The
later attacks had no pending spell and are excluded from the first-hit totals.

## Scorching Ray

Session `20261221T021727Z-owner-0.33.0-firearm-spellstrike`,
capture `e48c5af02a704b5d8af5c84c6751aa31`. The game ran for 146 s
(167.35 s with orchestration). Player and UMM logs agreed on all 38 delivery
records. UMM lines 9103–9189 cover the sequence.

The archer spent only the selected level 2 slot. Ability command 39 succeeded.
Cast 41 ended with its execution process bound to context 42 and roll 14.
Weapon command 40 recorded attack 13 first and 34 last. The first roll was
a natural 16 plus 17 against AC 10. Projectile 15 carried resolve 16 and
queued event 17. Each ray had a distinct projectile and damage event on
the same roll. All three matched the pending Scorching Ray ability
`cdb106d53c65bbc4086183d54c3b97c7`.

| Source | Attack / roll | Projectile | Damage event | Applied | Target HP |
| --- | --- | ---: | ---: | ---: | --- |
| First pistol shot | 13 / 14 | 15 | 17 | 5 physical | 5,000 → 4,995 |
| Ray 1 | 13 / 14 | 19 | 18 | 21 fire | 4,995 → 4,974 |
| Ray 2 | 13 / 14 | 21 | 20 | 26 fire | 4,974 → 4,948 |
| Ray 3 | 13 / 14 | 23 | 22 | 22 fire | 4,948 → 4,926 |
| Later pistol | 24 / 25 | 26 | 28 | 7 physical | 4,926 → 4,919 |
| Later pistol | 29 / 30 | 31 | 33 | 3 physical | 4,919 → 4,916 |
| Later pistol | 34 / 35 | 36 | 38 | 2 physical | 4,916 → 4,914 |

The first attack and spell accounted for **74 HP** before any subsequent
bullet. The later shots accounted for another 12 HP. The fourth action
returned Success. The weapon ended with Interrupt at index 4 of 4 after
seven damage callbacks. The harness retained `weapon-command-failed` and
`captureComplete=false`. This preserves the failed command verdict. Three
automatic reloads preceded the later attacks. The session exited 1.

## Snowball

Session `20261221T022946Z-owner-0.33.0-firearm-spellstrike`,
capture `e23e6ed800cc4370a6ad9d78f4abd148`. The game ran for 124 s
(153.30 s with orchestration). Player and UMM logs agreed on all 24
delivery records. UMM lines 9103–9162 cover the sequence.

The archer spent only the selected level 1 slot. Ability command 27
succeeded. Cast 29 ended with its execution process bound to context 30
and roll 12. Weapon command 28 recorded attack 11 first and 23 last.
The first roll was a natural 17 plus 17 against AC 10. Projectile 13
carried resolve 14 and queued event 15. The separate cold event matched
Snowball `9f10909f0be1f5141bf1c102041f93d9`.

| Source | Attack / roll | Projectile | Damage event | Applied | Target HP |
| --- | --- | ---: | ---: | ---: | --- |
| First pistol shot | 11 / 12 | 13 | 15 | 1 physical | 5,000 → 4,999 |
| Snowball | 11 / 12 | 17 | 16 | 29 cold | 4,999 → 4,970 |
| Later pistol | 18 / 19 | 20 | 22 | 1 physical | 4,970 → 4,969 |
| Later pistol misfire | 23 / 24 | 25 | None | 0 | 4,969 unchanged |

The first attack and spell accounted for **30 HP**. Two automatic reloads
reduced the remaining inventory from 31 to 29. On the third shot the
natural 2 fell in the 1–2 misfire range. The pistol changed from Normal
to Broken (UMM line 9153). The miss queued no damage. The fourth planned
attack produced no roll. The weapon command ended successfully with
three damage callbacks, `captureComplete=true` and session exit 0.

## Restoration and limitations

Both transactions completed. The disposable copy of
`KMCS_AFTER_NORMAL_012_MODONLY.zks` matched the approved hash, and the
source fixture hash was verified unchanged after each session. All 24
numbered bystander holds were released in each run. There were no cleanup
failures. Registry readback matched the backup, owner saves and installation
were verified unchanged, and both leases completed without recovery.
The game, locks and recovery journal were clear at each handoff.

Both player logs repeated the earlier UI null references in
`BugReportCanvas.OnEnable` before combat and `SelectionManager.MultiSelect`
during combat cleanup. Neither log showed a spell execution or observer
failure. The Scorching Ray command interruption remains a failed command
even though its damage is fully accounted for.

## Procedure and verification

The owner authorized two independent spell trials. The original ordinary
pistol attempts remain incomplete for command success. Their separate 7
and 2 HP observations are preserved in [Review 6](REVIEW-6.md) and
[Run 3](RUN-3.md). Neither served as a prerequisite or as evidence about
a spell hit. The session runner used a fresh game process and disposable
fixture copy per spell.

The sandbox could not query the Steam process owner (CIM 0x80041003).
The normal Windows launcher initially returned error 5 before process
creation. Launching PowerShell with a file path from the Windows command
shell in the approved normal session allowed the original guard to run.
Steam App ID 640820, unelevated ownership, idle host, Cloud, package
admission, lease and current intake checks remained in place.

Both session files stayed outside the checkout. Each differed from the
[default request](../../scripts/compatibility/loader-compat/sessions/firearm-spellstrike.json)
only in `launches[0].harness.steps[1].invariants.comparison`. The supplied
`scorchingRay` selected D-ray. The only fixture change added `snowball`
to admission and selected the existing D alone. The default request and
all stop rules are unchanged. Use the [Run 3 procedure](RUN-3.md#build-and-settlement)
at each matching producer with its own session file, ZIP and harness.
The [reader](../../scripts/Read-SpellstrikeDelivery.ps1) was run on each
attack ID listed above with that process's UMM log and loaded product MVID.
All IDs are local to one capture.

The [new harness](../../tools/LoaderCompatHarness/SpellstrikeDeliveryProbe.cs)
compiled in 8.58 s with five existing warnings. The
[offline fixture checks](../../scripts/compatibility/loader-compat/Test-SpellstrikeFixture.ps1)
passed 107/107 in 0.93 s, including Snowball admission and the existing
interruption checks. The product source and damage logic were unchanged.
The new harness and script count as material candidate inputs.

The Scorching Ray run reused the [Run 3 candidate](RUN-3.md). The matching
Snowball development build took 436.88 s and passed 46/46 selected tests
and strict package validation. No release qualification was requested.

```powershell
# Snowball producer only. Use the validated private reference directory.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 -SourceDir tools/LoaderCompatHarness -OutputDir artifacts/snowball-1fb4d05d5 -LoaderReferenceDir artifacts/references/loader
Copy-Item -LiteralPath tools/LoaderCompatHarness/Info.json -Destination artifacts/snowball-1fb4d05d5
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Test-SpellstrikeFixture.ps1 -HarnessDir artifacts/snowball-1fb4d05d5
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Build-Local.ps1 -DevelopmentPurpose firearm-spellstrike -DevelopmentTestFilter 'trace.,discharge.,misfire.,paper-reload.,paper-full-attack.,paper-misfire.,gun-chemist.flare-outcomes' -ReferenceBundleDir $referenceBundleDir
# Once per spell, from the matching clean producer with the verified files.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile $sessionFile -LoaderProfile owner-0.33.0 -CandidateZip $candidateZip -CandidateDevelopmentPurpose firearm-spellstrike -HarnessDir $harnessDir
# Once per weapon attack from the corresponding session.
./scripts/Read-SpellstrikeDelivery.ps1 -Path $ummLog -AttackId $attackId -ExpectedMvid $loadedProductMvid
```

## Artifact identities

The Snowball selector required a new harness and candidate. These hashes
identify the private evidence. No save, DLL, package or raw machine log
is committed.

| Artifact | Scorching Ray | Snowball |
| --- | --- | --- |
| Local producer | `e6b0b270a43a5cc682a327d26dc652c86319fa34` | `b2c1497a98196f844e36c6a236de7ac46711a769` |
| Matching GitHub code | `bed49827903c25882b86e90d7eadb759e87cedf5` | `66d3b42e328f36952f6940740106824790e9e0c7` |
| Harness directory | `artifacts/review7-a2dd3b179` | `artifacts/snowball-1fb4d05d5` |
| Session JSON SHA-256 | `055a41c4db0e084698ee1abfd0086ea1bb656fd543dd86f2ccbcf59244641da8` | `a05f2b74c19717681174c7d1e2a9260bd288b9e312c71af06705f301345aa30a` |
| Candidate ZIP SHA-256 | `681a5060bdd2bd5aecf13ef3ecc8c48852411b560d82144174b1e5f73413beb2` | `0d11e56f0b5951e4303abc7f8b5cc47d1c475d99192b94b4ebb9ddd21af6c317` |
| Receipt SHA-256 | `7206c3e7b8b23f531621162de170eaa11505d8e31f520bdcf7939e07582df609` | `6f07260389c9f1ec6b3df1871ca7f6bc3e8a47bcc868deeef005bfcaf5334e67` |
| Loaded product SHA-256 | `14f3a9eade7519a54bd1fc6c7594696eadd915dca6e83dab7748b26d6f26488c` | `752de7f6b9e99d3aa1cce6a976d791e2512714359394f4cca119cf6d47f974c5` |
| Product MVID | `3b6d7355-e107-4db2-8596-a0c2c695f96c` | `d7853d0f-1515-4e67-98aa-e3ef0e8fab4a` |
| Loaded harness SHA-256 | `3dc278cbc4d2cc22ad96aaa637f4a3934704233a586452bebf066fafd0702c7e` | `c6de400ba5214c5e193066499dcfe6fb09b485760ef6bc25ec7b22b01ac42b8b` |
| Harness MVID | `1c572818-e302-4e93-b4c7-579c0858c9bd` | `a7ab1b96-ab8b-4652-88ad-72d3bffd4956` |
| harness-result.json SHA-256 | `16469ff5d672a40ea5593edf0c95882e3f1b115bb13698e5c6794294c6d0f387` | `d95a10edd9c8c98c527f94052097581bb296d145a849b2ab91564b9002d5bce6` |
| loader-identity.json SHA-256 | `e5b3271cac5d8d3e7239892b5c8bec2bfdee901526ae77b8a4417803550ae786` | `6aa0f212a6af7a1be1295ab55011d0873a851a36f68c4ba45eafec7959722f80` |
| umm-log.txt SHA-256 | `19c3f2c7d4a7bfd276bf2ddd77fd5f056b6e0a6e4cd89510abd0ae9fc390eb34` | `59a8c22f5b8fba2400d9f0a1a25a9aff438b41a8ca5919a276115bcad522c5e6` |
| player-log.txt SHA-256 | `1d6d2e721764ee22c427c305d690663996857f92c6010679f44bba3e1370140e` | `684c39ffddfb89cc3b272c0a1a8c2bf1882ba3878cdd26b813a3df951f66afb2` |
| session-summary.json SHA-256 | `86ff3066cd0fa98a818b3ddefd091a428783bb8733a34fd161285d8a6989b074` | `d64f04cf50926fb68dbf94c434c1e6678b3033bc4c2a857100c2f02e38a5a95f` |

The Snowball harness build log SHA-256 is
`54ef8cccda167ec7eefe6d9e410fa2684ff1349b9671960f06cf5c463de73901`.
The 107-check log is
`6fd82f4cf1063e252593bffa940484708227944dd1d0ea77eae1e9be992a5d9d`.
The focused product build log is
`28c9a41bafa32481a0e080adbf551beaedf5b3a53d48a039610a102342466594`.
