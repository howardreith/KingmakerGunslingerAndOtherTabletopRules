# Corrections from the c8 review

Session times below are UTC on 15 December 2026. The product identifier stays 0.0.208. Every observation refers to its named candidate. The owner packet's run register gives each producer, observer, launch and original outcome. The archived failures remain failures even where a narrower observation is usable.

## F19 · Scatter Shot authority · E4

In c8 the cone could consume the item before the first per-roll check, including an empty plan with no roll. No unauthorized damage is claimed. ScatterShotRuntime now applies the shared firing policy in availability and immediately before discharge. The ability reason and DualPistolActionBinding carry the denial into the queued pre-action check. The player-faction rule retains the NPC exception.

c10 054211 covers an ordinary load and a transferred live load in both empty and occupied cones. All four refusals reported the missing authority, made zero rolls, dealt zero damage and kept the stock, use count, allowance and load. Removing authority after issue left both orders unacted at zero standard cooldown. The qualified Gunslinger and empty-pool Gun Chemist each took a legal action. That session failed independently in the later Dead Shot controls. c11 062213 independently passed all eight cases, with the shot controls below.

## F20 and F21 · Fast Ordnance · E6

The reload path used to charge before the repeat check. The preloaded path compared only command and target identity. Now both paths ask whether the same sequence still permits another infusion. Original consciousness belongs to the executing sequence even with the automatic mode off. The loss rule distinguishes an already-unconscious target from a new loss. The four before/after combinations are covered in the sequence tests.

- c10 061004 spentOrdinary produced two ordinary attacks with zero new costs, chains or withheld shots. The arm ended and the prior allowance remained. With a free allowance, an ordinary first shot led to one paid infusion. The live-first case delivered twice with one paid reload. A separately paid preload stayed intact when already restricted.
- Both conscious controls delivered twice. With the toggle off and on, the shooter alone brought the one-hit target down. Each trace shows one live discharge, one withheld repeat, no new spending, one sequence boundary and one second item still loaded. Its deadline stayed at 433268180000 and 433377200000 game ticks respectively. Replacement closed the sequence and kept deadline 433486730000. A withheld engine roll is counted separately from an actual discharge.
- c9 051349 and c10 053904 failed the combined test. Neutral prologue characters could reach the target before the shooter even with other party brains disabled. The isolated observer excluded the 25 nearby external actors in this unsaved fixture and required the damage source on every relevant packet. The same c10 binary passed without changing the verdict of either earlier run.

## F22 · Dead Shot · E4

The old catch restored grit and the base item after fallible probes, leaving the layer and allowance consumed. DeadShotRuntime now prepares the probes and delivery first, then commits the snapshot, live debit and marker once. After commitment a delivery exception cannot trigger a refund.

In c10 054211 the controlled second probe exception left the original record and deadline 432612390000, one round, three grit, 11 creator uses and no prior marker. The retry reached the commitment point and triggered after the expiry tick. The observer sampled before projectile resolution and advanced time without letting the active buff list tick. c11 062213 kept the same deadline of 432590850000 ticks through the fault. The retry committed before expiry and triggered at 432600850000. Deliveries were zero on immediate return and one after the projectile landed. Grit fell from three to two. Fresh miss and misfire cases each spent once and delivered zero ordnance. The injected post-delivery exception left the successful hit, debit and allowance intact.

## F23 · Disabled publication · E4 and E5

Registration used to add choices before the feature switch. OfferDiscoveries now publishes the owned identities conditionally in both discovery arrays. Unrelated entries retain order and multiplicity. Registration and saved facts remain available. c11 062442 retained Chemical Stability on the saved level-9 chemist. The next discovery preview offered Exploding Bullet once when on and zero times when off. The enable step expected an already active setting and failed before the click. The 064308 correction used the same observer and isolated Manual. After the actual settings click and restart it verified re-publication. The only difference in the loaded archive was the native header load count 3 → 4. Both arrays had each of the 12 identities once, zero times, then once. The selectable Gun Chemist subset was 10 → 0 → 10. The order of all 26 foreign entries and the ordinary Alchemist’s 18 selectable IDs was identical.

## F24 · Late startup failure · E1 through E7

The original registry rollback covered new objects but left changes to existing grants, prerequisites, lists and runtime references. RegistrationJournal records the original references before mutation and reverses writes in reverse order before registry rollback. Strict icon checks, configuration and publication run inside the transaction. The pure test also exercises rollback errors.

The first c10 attempt at 054444 installed its observer after initialization and failed to prove recovery. In 060836, installation during harness Load preceded the product update. The nested initializer threw after publication with all pointers configured and five grants present. It restored the original registry of 85,718 entries, lists, runtime pointers and three original grants. None of 4,601 feature component arrays or 1,250 grant arrays retained changes. The normal retry produced five distinct grants and exactly one Chemical Stability choice.

## F25 · Fractional duration · E1

A reload at 100.9000001 seconds used to lose the fraction before the minimum or Intelligence duration was applied. Version 2 stores fractional ticks in the ten-slot record. A v1 load keeps the saved absolute deadline. Domain checks cover 112.9000001 and 124.9000001 seconds at the previous tick, boundary and following tick. The native enchantment, inventory preview and discharge read the same deadline. c11 063251 kept the layer live at 433204339999 ticks, expired at 433204340000 and expired one tick later, without consuming the loaded round. Its naturally expired 12-second control ran from 43252.437 to 43264.437. The turn-based record at 063525 ran from 43230.855 to 43242.855 with the same native deadline. At 062442 the paused clock moved zero ticks. Saved item deadlines 434111470000 and 433811470000 survived restart. The out-of-combat fixture used the product allowance routine before saving. Its end tick 433571470000 stayed identical across cold restart at 433533140000 ticks. The marker was never refreshed.

## F26 · Companion brain · E4

The diagnostic ran before the fix. A restriction-only answer was cached while construction saw no possible order. With the same two item references, c9 051117 offered all 424 queries over 212 frames and all 268 queries over 134 frames in the reverse order. The factory rejected 212 and 134 attempts. That diagnostic PASS reproduces the defect.

AutomaticAttackAvailability now consults DualFirearmAttackRuntime.MayConstructAttack on each relevant dual query. In c10 053710, the 276 and 180 blocked queries produced zero offers, factory attempts, null results and attack rolls. Both cooldowns stayed zero. The same hands recovered once at 6.714 seconds after natural allowance expiry, or at 3.733 seconds after restoring an ordinary load. c11 064816 kept an ordinary attack available in each hand order while the other item was restricted. Each plan rolled once with just the ordinary hand, spent zero uses and retained the existing allowance.

## F27 · Player feedback · E2, E4 and E5

- The weapon tooltip used to show only base and condition. For a known wielder the read-only preview uses the effective policy, including live status. Unheld context is labelled Base Misfire. Dragon’s Breath describes the separate raw-die rule. c11 065121 recorded the equipped threshold at 1 ordinary, 0 live with Chemical Stability, 1 expired, Base Misfire 1 stowed and 5 on the live transfer. The loaded Dragon’s Breath view showed its separate natural 1 on either damage die. The feature, kit and each of four recipe views contained the same one-batch-per-rest text once.
- The dispel log now carries removal, failed check, no eligible effect or unavailable attempt, with Blinding reported separately. It no longer substitutes an ordinary zero-damage formula. c10 054743 recorded an actual creator-owned removal and a visible line. Its paired attempt used the empty second set and did not deliver. c11 063802 displayed the standalone removal and the paired Blinding result. Both recorded zero log faults. The 063251 immune hit separately displayed 0 fire damage (4d6+4).
- The feature, kit and four localized action descriptions now share the per-crafter rule. Only the two relevant Model D pins changed. Supply text moved from `9cb1f57472ae9929034f7d6c65b06c1a77b78ea6c26fc1794c9edb9087f9104d` to `deca169cce18be33b35721241936289fce680057b60699c454890085c98ebd37`. Craft text moved from `8bf13115aca5c9fb064dc79be6861b57348e42b43b2ef87508f9f5ea5278c650` to `63131178fd869cb9e0f57223eb2f459ce82bf088dd85a49a05f643481ce0cf63`. The shared starter grant pin is unchanged.

## GC01 · Legacy entitlement discovered during review · E4

The genuine 0.0.204 Manual from the disposable 20261207T145845Z respec trade fixture has SHA-256 `e7dc187284c73c686f090a3218f09d18eac62a6257010c70dbda759db3d35358`. It contains the prior owner receipt, Gunsmithing and the original battered item, with neither new recipe saved. Both recipes appeared exactly once before leveling. The original item was actually removed.

At 054612 the first observer called a class-specific resolver after leaving the class. The corrected 060707 observer inspected the original item and all owner-bound items directly. The same owner committed Fighter and Gun Chemist once each. The main character lost the party receipt carrier at exit. Re-entry wrongly granted a second starter, a kit, 20 powder and 20 balls. E4 now snapshots the existing host’s party history before respec and merges it into the committed host before evaluating a new grant. No new serialized identifiers or ownership pins were needed. c11 061848 passed with the identical input and observer. Both commits called back once. Both retained the same owner, the original receipt and zero bound starters, grants or stock deltas. Each recipe appeared exactly once on re-entry. The current-save 062019 lifecycle also passed all three callbacks, the spent allowance and the real rest control.

## GC08 · Damage and saves by identity

The older assertion admitted an absent Large target and a generic save in a string. c10 054743 required exact identities, but it sampled splash before the projectiles landed. An offline read of the immutable event stream matched 32 designated recipients, 24 base damage events, 22 splash events and 13 saves across eight plans. It used exact shooter and target identifiers and separated attack-roll packets. It cannot supply missing active buff counts at settlement. c11 063802 independently checked the same 32 recipients after impact, including the designated hit saving while the miss failed, every Large unit and each ally inside the plan. Each rider count matched its own save. Precise left the ally’s base hit intact with no splash. Without Precise the ally received 7 base plus 10 splash, failed one save and was dazzled once. The separate Idiocy save succeeded, leaving the session marked FAIL against an uncontrolled failed-save expectation. The 065332 observer recorded the actual Will save on each of six deliveries. The four different failed saves applied precisely their respective curses. A fifth produced the retained Feeble Body choice. A successful Idiocy save applied none.


## Finding and test index

The first column names the concern and the second names a discriminating check. Native probes run in the disposable game profile. Domain checks use the prefix `gun-chemist.`.

| Concern | Evidence to inspect |
|---|---|
| F19 | Shot boundaries probe, cone refusal and legal controls. The queue loses authority after issue. |
| F20 | Infuse-full-attack rules and the spentOrdinary trace in combined attacks. Both ordinary attacks must execute. |
| F21 | Sequence-boundary cases with all four initial and final consciousness combinations. Combined attacks records both preloads, source, deadline and any withheld repeat. |
| F22 | Shot boundaries, the injected probe failure and the failure after delivery. A miss and a misfire only spend at commitment. |
| F23 | Persistence and re-enable, each with a saved owned fact, both native lists and the actual next-level choice. |
| F24 | Publication-rollback domain test and the early startup hook. Compare existing arrays and pointers after the late exception, then retry. |
| F25 | Fractional-deadline and record-codec tests plus clock, cold persistence, turn mode and the in-flight delivery. |
| F26 | Blocked-brain diagnostic and corrected runs in both orders, followed by available-brain with an ordinary load. |
| F27 | Live-ordnance-misfire, single-roll-targeted-dispel, craft fault outcomes, rendered views and the paired and immune combat logs. |
| GC01 and GC02 | The pinned .204 save before and after the same pair of respecs, plus comparison of single and double compensation faults in the original crafting rows. |
| GC05 and GC06 | The two paid hand-specific attachments and the three exact-item swarm hits with natural expiry. |
| GC08 and GC11 | Per-recipient comparison after settlement and recursive inspection of all comparison rows in each named profile. |
