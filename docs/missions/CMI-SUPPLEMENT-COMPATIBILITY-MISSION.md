# Mission · Craft Magic Items Supplement compatibility

**Mr. Bard’s Tabletop Rules Expansion (TRE) · Pathfinder Kingmaker 2.1.7b**  
Revised December 31, 2026 · Supersedes the December 2 brief · Implementation assignment for one draft PR

## What players should be able to do

Install TRE with the regular [Craft Magic Items Supplement 2.0][files], make ammunition, craft a pistol, upgrade a favorite named weapon, change its appearance and reforge eligible equipment. The right item must come back with the right abilities, owner, ammunition and condition, even after saving and quitting. Keep original Craft Magic Items (CMI) 2.1.0 working as a separate option. TRE must still work without either provider.

**Start by answering the player’s request on unchanged TRE.** Check the [Supplement discussion][posts] and any supplied report for the exact build and steps. If the request identifies a build, log, failed action or load order, reproduce that first in an authorized fixture. Otherwise use the short test below. Treat this as a compatibility request. The available reports do not establish a specific player failure.

1. Start regular Supplement with its dependencies. Confirm which DLL loaded and verify that TRE’s crafting integration activated. Open mundane crafting, switch between ordinary equipment and Firearm Ammunition, craft Paper Cartridges and make a Pistol. Check the inventory and gold.
2. Upgrade a loaded Pistol beside a second Pistol with a different load. Upgrade Boughkeeper and land an attack of opportunity. Compare the actual AC change with an unmodified Boughkeeper. Record the first failing operation.
3. Use one legal appearance change and one legal reforge, then save, quit, restart and use the results. If startup blocks the sequence, test Supplement with the same dependencies and TRE absent. Resume at the first affected step after a fix.

Reuse these observations in the acceptance record. Fix reproduced conflicts in TRE. Add regression coverage for paths that already work. A successful startup, hidden menu entry or gracefully disabled bridge cannot qualify the target.

## What changed since December 2

The inspected [master][base] and [v0.0.222 release][release] matched at `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f`. The CMI bridge, observers and compatibility tests are unchanged from v0.0.199. The [surrounding gameplay changed][changes] substantially. The previous C01–C22 identifiers are retained. C23–C27 cover the additional cases. These are source findings and test requirements. The Supplement binary has yet to be qualified.

| Finding | Consequence for this mission |
| --- | --- |
| Two pistols can now be equipped. Original CMI can [look up a missing project input by blueprint][substitute]. | Trace the individual weapon through selection, payment, replacement, equipping and firing. Force the missing-input case. |
| TRE’s [upgrade transfer][transfer] handles the firearm state token and battered owner. [Alchemical Ordnance][carrier] uses a separate temporary enchantment. | Track the paid infusion and its original expiry independently from the base round. Exercise both instant and timed work. |
| [Boughkeeper][bough] still compares the equipped blueprint with the original. The [Eastern weapon checks][eastern] also remain. Recent grip and polymorph repairs affect both families. | Promote Boughkeeper from a neighboring control to a required fifth weapon. Prove each bonus actually changes gameplay. |
| Current [catalog tests][catalogtests] distinguish the Advanced Rifle and Revolver. Some [live filters][filters] check only a firearm marker. Older installation text groups both weapons together. | Test the final item selection, recipe and reforge paths. Correct the player guidance. |
| Fighter training, crossbow exclusions and Call of the Wild interactions changed. The recent [localized compatibility work][localized] covered different features. | Test the final physical weapon with those rules. Establish the Supplement’s own contracts before changing detection. |

## 1 · Establish the builds and the evidence

Use current `master` of [howardreith/KingmakerGunslingerAndOtherTabletopRules][repo]. Recheck releases, recent fixes and active work before editing. [PR #329][pr329] was open during review and touches shared runtime and equipment paths. Check what actually merged. Preserve unrelated changes.

| Profile | Contents and purpose |
| --- | --- |
| S · required | TRE + regular Supplement 2.0, Nexus 374 file 2984, September 29, 2026. Include [Call of the Wild as listed by the author][description] and its required dependencies. |
| O · required | TRE + [original CMI][original] 2.1.0. Identify the exact distribution tested. Verify shared crafting, item behavior and old-save continuity. |
| T · required | TRE without a crafting provider. Check native behavior, absence of integration side effects and normal use of the unmodified items. |
| X · separately reported | Supplement 1.2.1 Test Copy, file 2995, October 3. The author labels its startup guard and Call of the Wild bypass untested. If available, characterize these separately, including the claimed no-CotW path. |

Run S and O separately. Supplement replaces original CMI. Never install both to satisfy a detector. Use a provider-only baseline for attribution when needed. Keep the test copy, data-only older releases, translations and local rebuilds distinct from S. If a later regular build appears, identify it and explain the target change before attributing any results to it.

### Verify the complete distribution

The [published manifest][manifest] for regular 2.0 lists 20 files. These are reference values for intake. The DLL filename alone reveals neither its UMM identity nor the behavior of its code.

| Artifact | Bytes | SHA-256 |
| --- | ---: | --- |
| Original archive | 167830 | `3d1343ffa8d3cea653fdb8f8f2a4992141514e3f348621400910826f171abdb9` |
| `CraftMagicItemsSupplement/CraftMagicItems.dll` | 248832 | `9e11c57215ea2cd027b6983e00ff6506b4f135b8699f1e08a548f2e110f01d9f` |
| `CraftMagicItemsSupplement/Info.json` | 361 | `ed2285895c75cae3d40cfb231dce84319b58a330680347f28158f0fd5d878b80` |

Use an authorized local distribution or download. Compare the archive and extracted tree, including the item types, recipe files and localization. Record repackaging separately. For O the [historical qualification][oldreport] used a source build at `72f87523d0a116f5dfc92c91893d4955fa1eb303` with DLL SHA-256 `4ae2da61470350b31beef162717a604c9ccd322f66193917944ea4a9596e392d`. Keep its evidence tied to those bytes.

Record the game, [TRE identity][identity] (`KingmakerGunslinger`), commit and package/DLL hashes, UMM, Harmony, provider version, dependency versions, settings, modules and load order. Compare the staged provider to the unique active entry and the assembly actually loaded, including path, SHA-256, MVID and entry type. Reject mismatches in the test harness. Keep hashes as evidence of the tested build. Runtime compatibility decisions should check the behavior TRE depends on.

If the primary distribution is missing, continue original-CMI reproductions, shared repairs, tests and documentation. Mark S evidence blocked, name the precise missing input and leave the support claim open.

## 2 · Trace the real crafting operations

Before choosing a patch, make one short table for create, upgrade, Transmute Appearance, Reforge, timed completion and cancellation. Record the selected item, copied blueprint or reused entity, retained facts, generated ID, point of payment, project reference, replacement and save path. Inspect the fork independently. The original source supplies test cases for comparison.

- **Discovery and startup.** The [current probe][probe] expects UMM and assembly name `CraftMagicItems`, `CraftMagicItems.Main` and private members. The [mundane renderer check][ui] also requires two matching selector string loads, a particular branch and a footer. Capture the first failed check on S. If it already passes, reuse it. Where behavior differs, add a small explicit adapter or a narrowly validated equivalent. Preserve evidence that the intended branch and locals are unique.
- **Lifecycle.** Account for either initialization order, late publication and repeated reconciliation. Verify one registration of each category, recipe, index and hook. Leave other mods’ entries intact during rollback. Keep the provider in charge of its selector, normal equipment, feat publication and settings. Never cycle its UMM toggle. Avoid work on every frame.
- **Failure handling.** Identify absent, disabled, ambiguous, incompatible and partially initialized providers accurately. Decline unsafe operations before spending anything. Preserve unrelated TRE gameplay and independently safe features. Log the affected operation and reason once, with enough build information for a useful report. Do not claim support for any refused required operation.
- **Actual UI.** Exercise the first click, selection changes, crafting and return to ordinary recipes in the real provider UI. A reflection call or synthetic fixture can show why a contract failed. Confirm that the player can reach the working path.

## 3 · Protect the selected item and the transaction

Original CMI [takes payment before crafting or queueing][payment], [replaces the source item][replace] and [removes a completed project after a void call][completion]. TRE’s [prefix][prefix] can suppress that call on a transfer error. A late return alone therefore cannot guarantee a safe transaction. Trace the actual fork before applying the same diagnosis.

### Two identical pistols

1. Create A and B from the same blueprint. Give them distinguishable legal loads and record their individual identities, hands, condition and owner context. Use a battered example where legal. Select A. Keep B equipped or in the stash.
2. Complete an instant change and a timed upgrade. Change the active hand between selection and completion. Confirm only A was replaced, its result occupies the right location, and B keeps its original state. Swap hands, fire and reload each legally. Exercise off-hand selection and one broken or wrecked condition without accidental repair.
3. In a separate disposable run, remove or move A out of reach while its project is pending. Leave B available. Save and restart. Verify that B cannot satisfy the project simply because its blueprint matches. Follow a legitimate move of A when identity is provable. Otherwise keep the project safely pending or cancellable with the correct resources. Check that restoring A cannot complete it twice.
4. Test preview, cancellation, insufficient resources, an invalid result and a failure at the actual mutation boundary. Check gold, materials, counts, project state, equipment and messages against the provider’s ordinary terms. A failed operation must never consume an unrelated item, silently discard paid work or report false success.

Scope any guard to TRE-affected items. Preserve supported native references, including bonded ownership where the operation touches it. If a provider already moved state, verify equivalence and preserve it once. Reject contradictory tokens or owners safely. Keep the original battered owner, use restrictions and sale valuation through transfers to another character.

### Paid Gun Chemist rounds

Track the base round, [firearm condition][lifecycle], battered origin and [infusion record][record] separately. The [lifetime rules][gunchemist] use six-second rounds, with a minimum of two rounds. Pause for the live control and advance game time for the expired control. Test a plain load, a live paid Flare load and a Dragon’s Breath load in a Blunderbuss. Cover the shared replacement path in O and S, plus each distinct fork commit path.

| Event | Required result |
| --- | --- |
| Instant upgrade or compatible appearance change before expiry | Exactly one valid infusion on the selected result. Preserve creator, level, Intelligence, dice, DC, modifier, riders, captured [bomb gear][gear], original times and expiry. No extra use, round, refund or reset of the wielder’s allowance. |
| Gear or wielder changes, then a fresh load of the save | Keep the creator’s snapshot. Apply the actual wielder’s current firing and misfire rules. Observe a real discharge and the effect being consumed once. A miss or misfire spends it according to the existing rules. |
| Time passes during a project | Compare completion with the original game-time deadline. Account for any independent rest effects in the matched control. At or after expiry, preserve the underlying cartridge and condition, with no revived infusion. An already expired layer cannot become permanent. |
| State changes while queued | Revalidate the exact item and current state at commit. Never recreate a round spent since preview. If the provider locks queued weapons, verify the lock. Otherwise test a real state change. |
| Incompatible conversion or ambiguous state | Show the precise reason before charging. Use the existing safe unload or maintenance route when warranted. Prove a valid retry succeeds. Preserve the other hand and all independent items. |

Read released record formats, including older loads without gear bonuses. Preserve the real context and deadline across reload. Avoid exposing state, origin or infusion markers as recipes, transferable permanent properties, priced enchantments or blank tooltip rows. Preserve legitimate foreign enchantments. Extend the [tooltip observation][tooltip] to cover the [third hidden marker][hidden].

## 4 · Preserve the abilities of modified weapons

[Original CMI clones blueprints][clone]. The [Eastern bindings][bindings] and [spear binding][spearbindings] retain canonical objects. Several effects compare the active blueprint directly to one of them. First reproduce the effect on an unmodified item, then on a real generated copy. Separate a missing equipped fact from a fact that still runs but fails its identity check. Repair the actual cause wherever it recurs in this scope.

Distinguish the exact item that attacked, the source of a retained named ability, and the final weapon’s physical type. Keep exact attacker and item checks. Use durable, verified ancestry or an effect-specific binding. Never match by displayed name, broad GUID prefix or weapon family. Avoid rebinding shared facts, editing canonical definitions or rewriting the provider’s generated IDs.

| ID | Item | Observe on the actual modified item |
| --- | --- | --- |
| C05 | Wayfarer’s Oath | +2 competence to initiative while wielded. Check stacking and the inactive set. |
| C06 | Falling Petal | A confirmed critical hit grants +1 dodge AC for one round while wielded. Check a noncritical hit, unequip and expiration. |
| C07 | Moonlit Crossing | +1 dodge AC in one hand and +2 weapon damage with this blade in two hands. Switch grips without retaining the wrong benefit. |
| C08 | Mountain-Sunder | One [extra eligible Cleave target][cleave] without extending Greater Cleave. Separately prove 1d6 force damage on a qualifying Power Attack hit, at most once per round. |
| C23 | Boughkeeper | A hit on an attack of opportunity grants +1 dodge AC while wielded until the start of the next turn. Check ordinary hit, miss, unequip and expiration. |

For each row, compare canonical, O upgrade, S upgrade and S appearance change after upgrade. Use a shared fixture for repeated modifications and fresh-process reload. Exercise an applicable named reforge. Record stat or rule-event deltas for every effect, including both effects on C07 and C08. Confirm that an untouched sibling, the original, two independent modified copies and their source definitions cannot change each other. Include Unfixed Form and an unrelated spear as controls.

Exercise a weapon-set switch and a normal polymorph round trip with a persistent equipped bonus. Check suppression and immediate restoration where the canonical item qualifies. Respect elapsed durations. Compare the [documented mid-form reload limitation][changes] to its matched baseline if encountered. For katana, check the one-handed grip with a Wakizashi, two-handed martial use and the single −4 one-handed penalty without the required proficiency. Preserve existing Heirloom bonuses where present.

## 5 · Match the current catalog and rules

Check the [production catalog][registration], [category and price rules][spending], [live item filters][filters] and the final constructed result. A single firearm marker can exist on an [unavailable weapon][production]. Verify selection, direct recipe resolution, generated item construction and eligible reforge destinations.

| Content | Required boundary |
| --- | --- |
| Pistol, Musket, Blunderbuss | The only new firearm bases. Preserve mundane DC 18, ordinary upgrades and correct recognition of legal variants. |
| [Advanced Rifle and Advanced Revolver][rifle] | Keep both released save identities. Owned Rifle remains recognized for legal upgrades. Revolver is unavailable. Neither may be created or obtained as a reforge destination. |
| Eastern weapons and Elven Branched Spear | Nodachi uses Martial. Wakizashi, Katana and Elven Branched Spear use Exotic. Use the provider’s ordinary Arms and Armor upgrade path. Keep crafting categories separate from wielding proficiency. |
| Named, legacy and disabled content | Named campaign weapons require existing ownership. Prevent new acquisition through creation, matching, appearance donors or reforge templates. Do not republish retired stock or disable old-save resolution. Check each owning module independently. |
| Provider ammunition | Exactly three 20-unit batches. Black Powder Charges cost 20 gp, Lead Balls 2 gp and Paper Cartridges 24 gp under normal settings. Verify DC 15, timed target 5, prerequisites, output and restoration of pricing settings on success, cancel and failure. Complete at least one real timed batch. Keep prior project normalization narrowly scoped. |
| [Native Gunsmithing][ammo] | Its combined powder/ball, Paper, Flare and Dragon’s Breath recipes still share one batch per crafter per rest. The last two stay exclusive to native crafting. No provider recipes, resale or new stock for those two. A loaded Flare works in all three early guns. Dragon’s Breath requires the Blunderbuss cone action. |

**Enchantments.** Exercise an ordinary enchantment and an applicable Supplement-added recipe. Prove Reliable uses the canonical +1 equivalent, caster level 8 and one point of misfire reduction. Check pricing under the provider’s actual rules. Prevent Reliable on an ineligible final result, including a lookalike or ambiguous marker. Test Seeking on a real concealment roll with the exact weapon. Check that repeated operations cannot stack duplicate effects.

**Combat.** Use one modified firearm to [verify Fighter training][fighter] at +1 attack and weapon damage per rank, stacking with Gun Training. Check Gloves of Dueling on one representative. Training grants neither proficiency nor permission to fire. Require class grit or Alchemical Ordnance. Keep extra damage from infusions, poison and cartridges separate. Use a real crossbow as the negative control. With the supported Call of the Wild profile, compare a loaded main-hand Snap Shot with a crossbow-only focus control. Use the combined Toxicant/Gun Chemist or other optional mods only when installed and relevant to a changed path.

## 6 · Apply the right rules to each operation

Record which combinations the real provider offers. Exercise at least one meaningful positive case for each required operation. Keep valid paths available.

| Operation | Decision and proof |
| --- | --- |
| Upgrade | Preserve physical type, equipped facts, named abilities, per-item state, price rules and ownership. Change only the intended properties. |
| Transmute Appearance | For one firearm and one custom melee weapon use legal same-slot donors. Show the visible result in inventory, equipped and during an attack. No duplicated model, involuntary visual reset or donor mechanics. Verify again after restart. |
| Reforge | Follow the destination for type, handedness, reach, proficiency, base damage, training, ammunition, capacity and firing rules. Keep compatible abilities and the source’s legitimate named history. Check the plain destination price. Preview incompatible effects accurately before confirmation and compare actual output. |
| Firearm conversions, where offered | Cover gun to gun and gun to nongun in both directions as offered. Prevent a free shot, impossible cartridge, accidental repair, lingering gun mechanics on a melee result or laundering battered ownership by converting back. Use a narrow precondition for an unrepresentable load. Preserve the paid round until a legal resolution. Record a genuine cross-family balance decision for owner review if needed. |
| Refund, isolated characterization | On a disposable S fixture only, compare the author’s bulk-removal behavior across equipment, stash and inventory against a control. Check payouts, stale references and unrelated items. Do not change the provider’s intentional refund policy. Confirm recovery history survives. Never run this on a human save or use it for migration. |

### Saves and unique ownership

- Run upgrade → appearance change → eligible reforge → upgrade where legal. Save completed items and a pending timed project. Quit fully, reload, inspect inventory, equipped hands and stash, then finish the project through ordinary time progression. Repeat relevant mechanical checks. Preserve released GUIDs, keys, old projects and same-provider saves. Check a disabled content module with its provider retained.
- [Campaign recovery][recovery] currently recognizes the canonical GUID and a `#CraftMagicItems` suffix convention. Validate real nested and reforged identities. A legitimately owned copy must prevent a second grant. Malformed or unrelated identities confer no abilities. Preserve progress, location, inspection and one-time ledger rules. A recorded recovery stays recorded after removal. Keep [Moonlit Fork’s Hodag Lair history][relocation] independent of recovery and prevent duplicate loot on revisit.
- On a disposable copy, assess switching O → S with an existing modified weapon and pending project. Record which references load, work and complete. Keep same-provider support distinct from cross-provider migration. Document any limitation and a backup path. Avoid deleting items, promising safe provider removal or undertaking a universal foreign-save converter.

## 7 · Acceptance and execution

Keep one evidence table with a row per ID. For each row record the profile, expected behavior, observation, test or receipt, candidate and status. Use `PASS`, `FAIL`, `PARTIAL`, `BLOCKED` or `NOT RUN`. A particular conversion may be inapplicable only if the provider demonstrably never offers it. Record that evidence. A disabled adapter cannot excuse a missing core operation.

| ID | Minimum evidence to close the row |
| --- | --- |
| C01 | Exact distribution, staged files, unique loaded provider and dependency record for each claimed build. |
| C02 | S activates, publishes its final catalog and completes the real menu sequence. |
| C03 | O remains functional and T retains its ordinary behavior. |
| C04 | Early, late and repeated registration, safe disabled and ambiguous cases, failed initialization and cleanup. |
| C05 | Wayfarer’s Oath initiative delta on the copies specified in section 4. |
| C06 | Falling Petal trigger, AC, duration and loss of benefit. |
| C07 | Moonlit Crossing grip switch, AC and damage. |
| C08 | Mountain-Sunder extra target and independent force-damage limit. |
| C09 | Distinct copies, source isolation, inactive sets, ordinary weapons, stacking and polymorph controls. |
| C10 | Correct creation and upgrade lists, final eligibility, named restrictions and distinct legacy boundaries. |
| C11 | All three CMI batches, actual charges, timing, old-project normalization and settings restoration. |
| C12 | Ordinary and Supplement recipes, Reliable pricing and misfire, Seeking and invalid destinations. |
| C13 | Actual load, fire, reload, misfire, condition, repair and battered-owner valuation before and after replacement. |
| C14 | Visible and persistent Transmute on a gun and a melee weapon with unchanged mechanics. |
| C15 | Destination table, compatible named reforge, eligible gun conversions, correct preview and declined invalid case. |
| C16 | Exact debit and result once, cancellation and real failure cleanup, with no false completion. |
| C17 | Same-provider old save, nested changes, pending project and completed items survive a full restart. |
| C18 | Modified ownership suppresses duplicate recovery in every location. Verify ledger, unrelated negatives and separate relocation history. |
| C19 | Dependencies, disabled modules and ordinary weapon, shield or armor, and spell-item controls. |
| C20 | Disposable O → S switching result, refund characterization and separate X status. Record any untested secondary build explicitly. |
| C21 | Focused checks and review match the product commit, harness, artifacts and evidence. |
| C22 | Restoration verified, no outstanding leases, independent review complete and remote owner handoff current. |
| C23 | Boughkeeper opportunity hit, AC, expiry and negative controls across the same copies as C05–C08. |
| C24 | Identical pistols retain distinct identities across hand changes and a missing project source. No substitution or lost payment. |
| C25 | Flare and Dragon’s Breath retain their correct loads and firing restrictions. Their recipes remain native-only. |
| C26 | Live, expired and older infusions, captured bonuses, creator, single spend, actual discharge and clean tooltip. |
| C27 | Training and firing rights follow the final weapon. Crossbow exclusions, katana use and the representative CotW interaction remain correct. |

**Keep the work focused.** Group tests by shared behavior. One saved collection can cover all five named weapons. The same pair of pistols can cover selection, ownership, timing and loaded state. Exercise a legal scroll, wand or potion for one TRE spell, such as Black Tentacles if offered, plus one ordinary spell item. Do not add recipes to satisfy a control. If a mundane shield or other ordinary case fails, compare it once against the same provider without TRE before assigning the defect. Avoid a full mod-stack matrix.

### Development and verification

1. Read [AGENTS.md][agents], the [validation policy][validation], [repository review instructions][workflow], installed [controller guide][controller], [project configuration][project] and current runtime/save procedures before mutation. Use the existing enrollment if present. Otherwise use the authorized single-plan workflow with a dedicated `codex/*` worktree from the current target. Follow the installed configuration for development, independent review and stop conditions. Protect existing work and frozen evidence.
2. Commit the brief under `docs/missions/CMI-SUPPLEMENT-COMPATIBILITY-MISSION.md` or its current equivalent. Declare the expected results before testing. Match the existing C# conventions, explicit project includes and actual Harmony12/UMM interfaces. Keep crafting optional. Reuse production behavior and real items in tests. Stub only genuinely external boundaries. Avoid new dependencies, text-matching tests and duplication of game rules in observers.
3. Inspect the full diff and fix concrete issues before independent review. Compile affected production code. Use the enrollment’s `verify … --gate focused -- -Filter craft-magic-items` on the committed candidate. This [existing group][tests] has 15 cases at the inspected revision. Add behavior coverage and confirm nonzero selections. Run separate narrow filters such as `eastern-weapons.named`, `elven-branched-spear.named`, `gun-chemist` and `fighter-firearms` only for affected neighbors. Use one supported filter per invocation. The policy sets a 15-minute planning target and 30-minute ordinary validation ceiling, excluding necessary safe completion and restoration. Report remaining checks if they cannot fit.
4. Follow [guarded runtime procedures][runtime] for native evidence. Use App ID 640820, authorized isolated fixtures, current package validation, leases and transactional restoration. Protect `KMG_AUTOMATION_BASELINE`, other jobs, human saves and the actual installation. Stop affected runtime work on identity, authorization or restoration ambiguity. Preserve the evidence and recovery state. Build unchanged product bytes once. Rerun affected observations when product, observer or fixture changes. Use screenshots for appearance and native events for mechanics.
5. Start with the existing [CMI scenario][scenario] and [Gun Chemist control][gcscenario]. The [controlled DLL replacement path][staging] assumes an otherwise identical mod tree. Use an authorized profile with the complete distribution for S. If needed, extend guarded intake narrowly with positive and negative tests. Never overwrite the pristine tree, rename the fork to impersonate O or substitute only its DLL. The [runner’s provider check][runner] omits CMI and [CraftOps][ops] selects the first assembly by name. Verify the exact loaded provider for both profiles. The [older persistence wrapper][wrapper] defaults to 0.0.126. Inspect its deployment behavior and supply the real candidate explicitly.
6. Use the repository’s guarded push procedure and controller-owned draft PR, receipts and review records. Resolve accepted findings in coherent batches. Recheck the failing path and its closest controls. Respect enforced stops. Keep the same review history. Confirm `ready_for_owner_review`, successful `finalize` and `status --remote` showing `AWAITING_OWNER_REVIEW` with `handoff_current` true, or the installed equivalent.

### Delivery

Return a single reviewable draft PR with focused changes, a concise evidence record, updated [installation guidance][install], [README][readme], active status and an accurate Unreleased note. Explain which distribution to install, dependencies, what can be crafted, transformation limits and switching evidence. Correct stale advanced-firearm guidance without rewriting historical results.

Report the PR, base, product and reviewed commits, archive head, actual provider identities, candidate hashes, commands, counts, durations, findings, deferred cases and restoration. Distinguish source analysis, fixture tests, DLL inspection and native gameplay. An incomplete checkpoint must identify each outstanding ID and the smallest remaining check. Claim compatibility only for builds and operations that passed.

Stop at owner review. No merge, release, version bump, public post, reporter contact, permanent installation change, third-party DLL modification or controller change. Keep private evidence, binaries, proprietary references, raw logs, saves, credentials and local settings out of Git and the distributed package.

[files]: https://www.nexusmods.com/pathfinderkingmaker/mods/374?tab=files
[posts]: https://www.nexusmods.com/pathfinderkingmaker/mods/374?tab=posts
[base]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/tree/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f
[release]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.222
[changes]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/CHANGELOG.md#L1-L123
[substitute]: https://github.com/bfennema/OwlcatKingmakerModCraftMagicItems/blob/72f87523d0a116f5dfc92c91893d4955fa1eb303/CraftMagicItems/Main.cs#L3671-L3687
[transfer]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/CraftMagicItemsCompatibility/CraftMagicItemsReflectionBridge.cs#L672-L699
[carrier]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/GunChemist/GunChemistRuntime.cs#L990-L1056
[bough]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/ElvenBranchedSpear/ElvenBranchedSpearNamedEffects.cs#L309-L328
[eastern]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/EasternWeapons/EasternWeaponNamedEffects.cs#L181-L229
[catalogtests]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/tests/KingmakerGunslinger.DomainTests/CraftMagicItemsCompatibilityTests.cs#L312-L333
[filters]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/CraftMagicItemsCompatibility/CraftMagicItemsReflectionBridge.cs#L602-L669
[localized]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/docs/missions/LOCALIZED-COMPATIBILITY-MISSION.md
[repo]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules
[pr329]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/329
[description]: https://www.nexusmods.com/pathfinderkingmaker/mods/374?tab=description
[original]: https://www.nexusmods.com/pathfinderkingmaker/mods/54
[manifest]: https://mod-file-manifests.nexusmods.com/b1/b5/33/b1b533df-d4e9-4c04-b1b1-17e401d4778d
[oldreport]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/docs/CRAFT-MAGIC-ITEMS-COMPATIBILITY-REPORT.md#L68-L76
[identity]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/Info.json
[probe]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/CraftMagicItemsCompatibility/CraftMagicItemsContractProbe.cs#L169-L196
[ui]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/CraftMagicItemsCompatibility/CraftMagicItemsMundaneUiContract.cs#L160-L275
[payment]: https://github.com/bfennema/OwlcatKingmakerModCraftMagicItems/blob/72f87523d0a116f5dfc92c91893d4955fa1eb303/CraftMagicItems/Main.cs#L2623-L2650
[replace]: https://github.com/bfennema/OwlcatKingmakerModCraftMagicItems/blob/72f87523d0a116f5dfc92c91893d4955fa1eb303/CraftMagicItems/Main.cs#L2302-L2335
[completion]: https://github.com/bfennema/OwlcatKingmakerModCraftMagicItems/blob/72f87523d0a116f5dfc92c91893d4955fa1eb303/CraftMagicItems/Main.cs#L3839-L3854
[prefix]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/CraftMagicItemsCompatibility/CraftMagicItemsOptionalExtensionCoordinator.cs#L466-L483
[lifecycle]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/docs/FIREARM-ITEM-LIFECYCLE-AND-RECOVERY.md
[record]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/GunChemist/OrdnanceInfusionRecord.cs#L5-L110
[gunchemist]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/docs/GUN-CHEMIST-PLAYER-GUIDE.md#L104-L118
[gear]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/docs/GUN-CHEMIST-BOMB-GEAR.md
[tooltip]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/RuntimeTesting/CraftMagicItemsTooltipInspection.cs#L88-L141
[hidden]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/Firearms/FirearmInternalEnchantmentPresentation.cs#L27-L50
[clone]: https://github.com/bfennema/OwlcatKingmakerModCraftMagicItems/blob/72f87523d0a116f5dfc92c91893d4955fa1eb303/CraftMagicItems/CustomBlueprintBuilder.cs#L82-L90
[bindings]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/Blueprints/EasternWeaponNamedBlueprints.cs
[spearbindings]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/Blueprints/ElvenBranchedSpearNamedBlueprints.cs#L110-L116
[cleave]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/EasternWeapons/EasternWeaponNamedEffects.cs#L323-L349
[registration]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/CraftMagicItemsCompatibility/CraftMagicItemsRegistrationCatalog.cs#L113-L203
[spending]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/CraftMagicItemsCompatibility/CraftMagicItemsCompatibilityPolicy.cs#L233-L281
[production]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/Blueprints/ProductionFirearmBlueprints.cs#L224-L298
[rifle]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/Firearms/ProductionFirearmCatalog.cs#L59-L72
[ammo]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/docs/GUNSMITHING-AMMUNITION-ADAPTATION.md
[fighter]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/docs/FIGHTER-FIREARMS-TRAINING.md
[recovery]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/Acquisition/CampaignWeaponRecoveryPolicy.cs
[relocation]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/src/KingmakerGunslinger/Acquisition/RelocatedLootReconciliationPolicy.cs#L33-L68
[agents]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/AGENTS.md
[validation]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/docs/VALIDATION-POLICY.md
[workflow]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/docs/AGENT-REVIEW-WORKFLOW.md
[controller]: https://github.com/howardreith/development-process/blob/6c7cbc01b8648a1f444d7002862844b31e62b4f6/agent_review/README.md
[project]: https://github.com/howardreith/development-process/blob/6c7cbc01b8648a1f444d7002862844b31e62b4f6/agent_review/projects/kingmaker-gunslinger.json
[tests]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/tests/KingmakerGunslinger.DomainTests/Program.cs#L589-L603
[runtime]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/docs/WIN10-AUTONOMOUS-RUNTIME-TESTING.md
[scenario]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/scripts/compatibility/loader-compat/sessions/cmi-bugfixes.json
[gcscenario]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/scripts/compatibility/loader-compat/sessions/gun-chemist-shop-cotw-cmi.json
[staging]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/scripts/compatibility/loader-compat/LoaderCompat.Common.ps1#L413-L456
[runner]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1#L348-L370
[ops]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/tools/LoaderCompatHarness/CraftOps.cs
[wrapper]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/scripts/Invoke-CraftMagicItemsWorkingSavePersistence.ps1#L1-L15
[install]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/INSTALLATION-COMPATIBILITY.md#L575-L629
[readme]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/bfa1090a6518b9b006ddb6ea8ab914bfd60a026f/README.md#L552-L569
