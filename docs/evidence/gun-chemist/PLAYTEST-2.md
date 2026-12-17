# Gun Chemist • Second playtest

[Draft #290](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/290) · [Player guide](../../GUN-CHEMIST-PLAYER-GUIDE.md) · 16 December 2026

**Historical C1 checkpoint.** Use the [PR #290 follow-up](PR290.md) for the replacement package, the old-slot regression, the corrected observers and guarded results.

## Changes under review

* **Automatic use.** The slot selects Reload Firearm. The transaction reads the infusion and discovery selections for each new load. An unrelated background action has no authority to spend. An immediate attack opener still respects the firing allowance. A standalone selected reload can prepare a paid round for later. Inline purchases require the live full attack, its original target, the current mode and existing Fast Ordnance eligibility.
* **Native targeting.** Removed both custom cursor rendering hooks and their refresh state. The ordinary attack estimate and ability tooltip hooks remain. No changes to Dragon’s Breath effects or the ordnance counter.
* **Crafting.** The new menu uses the existing plain tool wallet exported at 128 px. It has no payment components. The four existing action facts remain granted for saved bars. Their variants keep their IDs and badges. Flare and Dragon’s Breath remain player-manufactured only. There is no merchant or treasure addition.

## Starting evidence

On the released game, an armed, fresh player character had automatic Reload Firearm selected with no pending attack order. The brain spent the one set of basic supplies and fired a single ordinary shot. Classification was `Background`, the receipt was `ordinary/1/0` and the pool stayed at **9 → 9**. The intended result is a live receipt and **9 → 8**. This distinguishes selection from a pending enemy order. The original log summary in the packet alone could not identify that distinction.

The 16:27 UTC release session **failed**. The separate two-encounter part stopped before selecting Reload because its fixture used an integer to look up the Acid Bomb feature. The replacement uses the family key for the feature and code 2 for the toggle. The earlier armed shot had completed before this setup error. Original receipt and raw observations remain private. Release observer gp2c was `116c92a15799c354cd9b1742fe1251d858c1a2c878b3eaf8a8699742615c6a9a`.

## Reproducible inputs

| Input | Identity |
| --- | --- |
| Released source | `4c3ca4c170d0e0e9362fc0681ea37f7251fde309` |
| Baseline local-runtime ZIP | `705aa2c56f351a3cfc7cbda2904d0057189dadeef5b7640c40117add73e8b534` |
| Baseline assembly | `a201f6f738e7037ea8ff8ee469782139c41b1cda7dc61cf4f505eb122e51db82` |
| Supplied source patch | `f83d6592a56a677add046c629f314ab319972275c3a4330f41fcbde8011503ea` |
| Candidate source | `0d75fbd760233089561ace4c079c04832c191892` |
| Canonical wallet PNG | `0101f9defa869def07ffe9f981c4dfc0e71ef4f28c7e1938beb1befb720a1f60` |
| gp2f observer source | `553c6f21c5ee109a4a009adabd6ebb46846e0846` |
| gp2f observer DLL | `800aecdf2064f5119ae89c50d772becaf0e4a67fdbf0a9ade763091d0d60c0a0` |

## Local verification

The supplied patch applied cleanly on the release. The scoped GDI+ export added one source, brief, export and runtime image. The manifest retains all 123 earlier records in their original order.

* The first focused gate compiled production but could not resolve the JSON reference in the tests. After pointing the local checkout at the pinned cache, `Invoke-KmgGate.ps1` passed 228 selected tests of 3,445 registered. The scope included Gun Chemist, shared attacks, reloads, supplies, registration and icons.
* `validate_icon_catalog.py` passed. All 40 tests in `test_icon_catalog.py` passed. Visual approval remains with Howie.
* `Build-LoaderCompatHarness.ps1` compiled gp2f. `Test-GunChemistReaders.ps1` passed 537 synthetic controls, including 102 for the new encounter reader. These reject swapped items, missing stock, extra payments, an old modifier, a changed deadline and an unrelated discharge. They do not establish game behavior.

### Frozen build

`gun-chemist-playtest2-c1` is a focused development candidate at 0.0.210. No release qualification was requested. The development receipt records the filter, 228 selected of 3,445 registered, zero failures and no platform exclusions. The observer and evidence changes after the producer are separate from the package.

| Component | SHA-256 |
| --- | --- |
| Candidate ZIP | `9c95798f7b081a6cbb68f0d44137a9ab60acc0f919b6a716ef4eaa9521045203` |
| Assembly | `15871324149d61aceb390aef6366937fc4616bf727a1e39b5745ccdef4cf6b69` |
| Development receipt | `fe7cc97c95f99fb66906c9bcac8c3fca1aa641a85826bfb9dcac1553c5c85eb0` |

* `Build-Local.ps1 -DevelopmentPurpose gun-chemist-playtest2-c1 -DevelopmentTestFilter <receipt filter>` used the pinned Kingmaker 2.1.7b and loader references and took 306 seconds. Integrity checks passed for archive contents, the sole mod DLL, the 8,012 original registry records and the single appended menu `ad3bd5d24e5844d89181eb660efad9c2`. All 15 Gun Chemist PNG hashes match their observer pins.
* `Test-GunChemistPlaytestBindings.ps1` rejected the old custom cursor hook on the release DLL. All nine checks passed on C1, including the absence of both custom hooks, both retained tooltip targets and attack estimates. `Test-GunChemistPlaytestMatrix.ps1` rejected the old incomplete preference matrix. It passed 48 supply and 288 preference cases on C1.
* Inspection of 11 pinned engine methods confirmed that the native right-click handler calls the auto-use toggle. The top-level palette checks hidden abilities. The subgroup enumerates the recipe variants without that filter. Dropping a converted slot goes through `ActionBarIndexSlot.TryToSet` and `UnitUISettings.SetSlot`. Kingmaker's `AddFacts.PostLoad` can refresh missing grants and the maintenance grant enables that behavior. None of this proves saved slot identity or visible layout on a running C1.

## Game verification hold

Only the release reproduction ran. The guarded Steam 640820 session completed in 122 seconds. Its lease closed without recovery required, installation and protected saves matched intake, and registry restoration verified. A different session then retained the shared lab for a settings recovery. The offline build ran during a separately coordinated window, which was returned at settlement. No game launch, install or save change was made with C1.

The first checkpoint used about nine minutes of the ordinary 30-minute active validation ceiling. Development and waiting for the lab are excluded. There is no standing lease. Resume only after independent verification of that recovery, a fresh coordinated window and the normal game, lock, fixture and intake checks. Preserve both original failure details.

| Priority | Prepared guarded check | What remains unobserved on C1 |
| --- | --- | --- |
| 1 | `gun-chemist-selected-automatic` on the release and C1, then the affected mixed-brain controls | One invocation of the game's right-click handler for two fights with each starting mode. Trace a real reload, stock, paid record, expiry, exact discharge and uses. Switch Exploding Bullet to Acid Bomb, keep the selection through combat exit, change the modifier after commitment and turn infusion off before a new commitment. The handler is distinct from physical mouse input. |
| 2 | `gun-chemist-sequence-reloads` and affected hand and player mechanics | Compare normal versus Full Attack, turning it on and off mid-sequence, current discovery on each follow-up, a final use, both hands, interruptions and original-target limits. Compare manual reload and withdrawal. |
| 3 | `gun-chemist-wallet-ui` | The grouped icon, rules UI and palette tooltip steps check 22 sprite consumers, the non-holder and Gunslinger controls, one menu, four visible recipes in order and Reload tooltips. |
| 4 | `gun-chemist-current-slots`, `gun-chemist-pre-wallet-bars` and affected crafting checks | The first route uses native drag/drop handlers and checks payment on a cold shortcut. The second inspects saved slots from a pre-menu disposable fixture before writing any new slots. Confirm one menu, owner, recipe identities, allowance, prices and no merchant supply. The original disposable input SHA-256 is `e984863614089eb83cf943d4e00a5d95031c047508fffe0798f7e44cebc8df95`. |
| 5 | Attended desktop check | Two enemies and loaded, empty and unavailable states. Check the game cursor, absence of the old panel, click-through, costs, quantities, Reload tooltip and ordinary Gunslinger. No pointer automation or forced focus. |

The private packet includes the actual pre-change fixture bars from c26, source `0622b03f814fb873c968162e0a5707b43a4ef24e`, and the five current icon exports. No C1 game screenshots exist yet. Neither gameplay acceptance nor visual approval is claimed.
