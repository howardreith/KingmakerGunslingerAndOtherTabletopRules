using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Misfires;
using KingmakerGunslinger.GunChemist;
using KingmakerGunslinger.Gunsmithing;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>Gun Chemist effort 4a: Gunsmith (Clear Misfire), the shared starter, Repeat Fire (mission section 3).</summary>
    internal static class GunChemistClassFeatureTests
    {
        internal static void ClearMisfireDecisions()
        {
            Assertions.Equal(ClearMisfireStatus.Allowed, ClearMisfirePolicy.Decide(true, true, FirearmCondition.Broken, 1),
                "a misfire-Broken item with a use");
            Assertions.Equal(ClearMisfireStatus.NotBroken, ClearMisfirePolicy.Decide(true, true, FirearmCondition.Normal, 5),
                "a Normal item (including an ownership penalty that only looks Broken) is refused");
            Assertions.Equal(ClearMisfireStatus.Wrecked, ClearMisfirePolicy.Decide(true, true, FirearmCondition.Wrecked, 5),
                "Wrecked is refused");
            Assertions.Equal(ClearMisfireStatus.NoOrdnance, ClearMisfirePolicy.Decide(true, true, FirearmCondition.Broken, 0),
                "no use left");
            Assertions.Equal(ClearMisfireStatus.NoFirearm, ClearMisfirePolicy.Decide(true, false, FirearmCondition.Broken, 3),
                "no exact wielded item");
            Assertions.Equal(ClearMisfireStatus.NotGunChemist, ClearMisfirePolicy.Decide(false, true, FirearmCondition.Broken, 3),
                "not a Gun Chemist");
            Assertions.Equal(1, ClearMisfirePolicy.OrdnanceCost, "one use");
            Assertions.Equal("The firearm to clear must be broken by a misfire.",
                ClearMisfirePolicy.Reason(ClearMisfireStatus.NotBroken), "player-facing reason");
        }

        /// <summary>Review F8: a first-time 0-to-N respec into Gun Chemist reaches the grant or the receipt reconciliation;
        /// existing receipts (with the original starter absent or transferred) still stop a second starter.</summary>
        internal static void FirstQualifyingTransitionsAndReceipts()
        {
            // A detached copy has no prior grant history. Losing the host's receipts
            // would authorize a second kit when the original starter is no longer held.
            var old = new System.Collections.Generic.List<string> { "hero", "companion" };
            var legacy = new BatteredFirearmOwnershipRecord(new FirearmItemId("4f5dad69-2824-43bb-8871-cdb1c46882d1"),
                new OriginatingUnitId("legacyOwner"));
            var history = new StarterRespecHistory(new[] { legacy }, old);
            old.Clear();
            var exit = history.Merge(new StarterRespecHistory(new BatteredFirearmOwnershipRecord[0], old));
            var merged = history.Merge(exit.Merge(new StarterRespecHistory(new[] { legacy },
                new[] { "companion", "newActor" })));
            Assertions.True(merged.Receipts.Length == 3 && System.Array.IndexOf(merged.Receipts, "newActor") >= 0 &&
                System.Array.IndexOf(merged.Receipts, "companion") >= 0 && merged.Records.Length == 1 &&
                merged.Records[0].OwnerId == "legacyOwner", "retain distinct party receipts and old owners across retries");
            Assertions.Equal(StartingFirearmGrantDisposition.None,
                StartingFirearmGrantPolicy.Decide(true, true, true, System.Array.IndexOf(merged.Receipts, "hero") >= 0, 0).Disposition,
                "a committed exit followed by return from zero levels and no starter cannot grant again");
            Assertions.Equal(StartingFirearmGrantDisposition.Grant,
                StartingFirearmGrantPolicy.Decide(true, true, true, System.Array.IndexOf(merged.Receipts, "firstTime") >= 0, 0).Disposition,
                "a real first entitlement remains available");
            Assertions.True(StarterQualificationPolicy.IsFirstQualifyingTransition(0, 1, false), "Gunslinger 0 to 1");
            Assertions.True(!StarterQualificationPolicy.IsFirstQualifyingTransition(0, 8, false),
                "a plain Gunslinger keeps its first-level rule");
            Assertions.True(StarterQualificationPolicy.IsFirstQualifyingTransition(0, 8, true),
                "first-time respec into a level-8 Gun Chemist");
            Assertions.True(StarterQualificationPolicy.IsFirstQualifyingTransition(0, 1, true), "fresh Gun Chemist creation");
            Assertions.True(!StarterQualificationPolicy.IsFirstQualifyingTransition(1, 2, true) &&
                !StarterQualificationPolicy.IsFirstQualifyingTransition(3, 8, true), "a later qualifying level never grants");
            Assertions.True(!StarterQualificationPolicy.IsFirstQualifyingTransition(0, 0, true), "no qualifying level");
            // Gunslinger first, then Gun Chemist: the Alchemist level arrives with a qualifying level already held.
            Assertions.True(!StarterQualificationPolicy.IsFirstQualifyingTransition(
                StarterQualificationPolicy.QualifyingLevel(1, false, 0), StarterQualificationPolicy.QualifyingLevel(1, true, 1), true),
                "Gunslinger then Gun Chemist grants nothing more");
            // Gun Chemist first, then Gunslinger.
            Assertions.True(!StarterQualificationPolicy.IsFirstQualifyingTransition(
                StarterQualificationPolicy.QualifyingLevel(0, true, 3), StarterQualificationPolicy.QualifyingLevel(1, true, 3), true),
                "Gun Chemist then Gunslinger grants nothing more");
            Assertions.Equal(StartingFirearmGrantDisposition.Grant,
                StartingFirearmGrantPolicy.Decide(true, true, true, false, 0).Disposition, "first transition, no receipt");
            Assertions.Equal(StartingFirearmGrantDisposition.ReconcileReceipt,
                StartingFirearmGrantPolicy.Decide(true, true, true, false, 1).Disposition,
                "respec with the owner-bound starter still carried: reconcile the receipt");
            Assertions.Equal(StartingFirearmGrantDisposition.None,
                StartingFirearmGrantPolicy.Decide(true, true, true, true, 0).Disposition,
                "an existing receipt with the original starter absent or transferred: nothing");
            Assertions.Equal(StartingFirearmGrantDisposition.None,
                StartingFirearmGrantPolicy.Decide(true, true, false, false, 0).Disposition, "not a first transition");
            Assertions.Equal(StartingFirearmGrantDisposition.None,
                StartingFirearmGrantPolicy.Decide(true, true, 0, 2, false, 0).Disposition,
                "the level-based form keeps the Gunslinger first-level rule");
            Assertions.Equal(StartingFirearmGrantDisposition.Grant,
                StartingFirearmGrantPolicy.Decide(true, true, 0, 1, false, 0).Disposition, "Gunslinger 0 to 1 unchanged");
        }

        internal static void StarterIsSharedOncePerCharacter()
        {
            Assertions.Equal(1, StarterQualificationPolicy.QualifyingLevel(0, true, 1), "first Gun Chemist level qualifies");
            Assertions.Equal(1, StarterQualificationPolicy.QualifyingLevel(1, false, 0), "first Gunslinger level qualifies");
            Assertions.Equal(0, StarterQualificationPolicy.QualifyingLevel(0, false, 5), "a plain Alchemist never qualifies");
            Assertions.Equal(2, StarterQualificationPolicy.QualifyingLevel(1, true, 1), "both classes count together");
            // Through the real grant policy: only the 0 -> 1 qualifying transition grants, and a receipt stops a repeat.
            Assertions.Equal(StartingFirearmGrantDisposition.Grant, StartingFirearmGrantPolicy.Decide(true, true,
                StarterQualificationPolicy.QualifyingLevel(0, false, 0), StarterQualificationPolicy.QualifyingLevel(0, true, 1),
                false, 0).Disposition, "a new Gun Chemist receives the starter");
            Assertions.Equal(StartingFirearmGrantDisposition.None, StartingFirearmGrantPolicy.Decide(true, true,
                StarterQualificationPolicy.QualifyingLevel(1, false, 0), StarterQualificationPolicy.QualifyingLevel(1, true, 1),
                true, 1).Disposition, "a Gunslinger who adds Gun Chemist gets no second starter");
            Assertions.Equal(StartingFirearmGrantDisposition.None, StartingFirearmGrantPolicy.Decide(true, true,
                StarterQualificationPolicy.QualifyingLevel(0, true, 1), StarterQualificationPolicy.QualifyingLevel(1, true, 1),
                true, 1).Disposition, "a Gun Chemist who adds Gunslinger gets no second starter");
        }

        internal static void LiveOrdnanceMisfireAdjustments()
        {
            Assertions.Equal(0, OrdnanceMisfirePolicy.Adjustment(false, false, false, 2), "ordinary shot: unchanged");
            Assertions.Equal(4, OrdnanceMisfirePolicy.Adjustment(true, false, false, 1), "non-chemist live ordnance: +4");
            Assertions.Equal(0, OrdnanceMisfirePolicy.Adjustment(true, true, false, 1), "a second Gun Chemist avoids it");
            Assertions.Equal(-2, OrdnanceMisfirePolicy.Adjustment(true, true, true, 1),
                "Chemical Stability removes the cartridge's +1 and subtracts one more");
            AmmunitionId paper = ReloadAmmunitionProfileCatalog.PaperCartridge.LoadedAmmunition;
            // Pistol misfire 1 with Paper (+1): 2 ordinarily; Chemical Stability gives 0 (never below zero).
            Assertions.Equal(0, EffectiveFirearmMisfireValuePolicy.Evaluate(1, FirearmCondition.Normal, false, paper, 0, 0,
                FirearmKind.Pistol, OrdnanceMisfirePolicy.Adjustment(true, true, true, 1)), "natural zero threshold");
            // A transferred non-chemist: 2 + 4 = 6.
            Assertions.Equal(6, EffectiveFirearmMisfireValuePolicy.Evaluate(1, FirearmCondition.Normal, false, paper, 0, 0,
                FirearmKind.Pistol, OrdnanceMisfirePolicy.Adjustment(true, false, false, 1)), "transfer +4");
            // Base 3 with Paper and Chemical Stability gives 2; a favored-class 1 keeps its own floor of 1.
            Assertions.Equal(1, EffectiveFirearmMisfireValuePolicy.Evaluate(3, FirearmCondition.Normal, false, paper, 0, 1,
                FirearmKind.Pistol, OrdnanceMisfirePolicy.Adjustment(true, true, true, 1)), "favored floor preserved");
            // An existing zero is never raised by the favored-class floor.
            Assertions.Equal(0, EffectiveFirearmMisfireValuePolicy.Evaluate(1, FirearmCondition.Normal, false, paper, 0, 1,
                FirearmKind.Pistol, OrdnanceMisfirePolicy.Adjustment(true, true, true, 1)), "zero not raised");
            Assertions.True(OrdnanceMisfirePolicy.AddsExplosionContribution(true, false, true), "transfer explosion adds ordnance");
            Assertions.False(OrdnanceMisfirePolicy.AddsExplosionContribution(true, true, true), "a Gun Chemist adds none");
            Assertions.False(OrdnanceMisfirePolicy.AddsExplosionContribution(false, false, true), "no live ordnance, none");
        }

        internal static void ExplodingBulletAndStarredModifiers()
        {
            Assertions.Equal(OrdnanceModifierCodes.Unmodified, StarredModifierPolicy.Applied(), "nothing armed: unmodified");
            Assertions.Equal(OrdnanceModifierCodes.ExplodingBullet,
                StarredModifierPolicy.Applied(OrdnanceModifierCodes.ExplodingBullet), "one starred modifier applies");
            Assertions.Equal(OrdnanceModifierCodes.Unmodified, StarredModifierPolicy.Applied(1, 2),
                "two armed starred modifiers apply none");
            Assertions.True(ExplodingBulletRules.Splashes(OrdnanceModifierCodes.ExplodingBullet, true), "direct hit splashes");
            Assertions.False(ExplodingBulletRules.Splashes(OrdnanceModifierCodes.ExplodingBullet, false), "a miss does not");
            Assertions.False(ExplodingBulletRules.Splashes(OrdnanceModifierCodes.Unmodified, true), "unmodified does not");
            Assertions.False(ExplodingBulletRules.IsRecipient(true, 0.0), "the primary target takes no extra splash");
            Assertions.True(ExplodingBulletRules.IsRecipient(false, 1.5), "within 5 feet edge to edge");
            Assertions.False(ExplodingBulletRules.IsRecipient(false, 1.6), "beyond 5 feet");
            // GC08: level 8, Intelligence 18: adjacent creatures take 8, or 4 on a Reflex success.
            int minimum = OrdnanceRules.MinimumDamage(8, 4);
            Assertions.Equal(8, ExplodingBulletRules.SplashDamage(minimum, false), "8 on a failed save");
            Assertions.Equal(4, ExplodingBulletRules.SplashDamage(minimum, true), "4 on a success");
            Assertions.Equal(4, ExplodingBulletRules.MinimumAlchemistLevel, "level 4 discovery");
        }

        internal static void RepeatFireIsNeverEmpty()
        {
            Assertions.False(RepeatFirePolicy.CombatFeatOffered(0), "no Rapid Reload yet: the type choice only");
            Assertions.True(RepeatFirePolicy.CombatFeatOffered(1), "holding Rapid Reload opens the combat feat");
            for (int held = 0; held <= 3; held++)
                Assertions.True(RepeatFirePolicy.NeverEmpty(3, held), "never empty with " + held + " of 3 types held");
        }

        /// <summary>Review F17: an item restriction denies its own pistol only; the other pistol's attacks stay planned.</summary>
        internal static void ItemRestrictionLeavesTheOtherPistol()
        {
            Assertions.False(KingmakerGunslinger.Firing.FirearmUsePolicy.DeniesEveryHeldFirearm(true, new[] { true, false }),
                "a live infused primary over the round allowance does not deny an ordinary secondary");
            Assertions.False(KingmakerGunslinger.Firing.FirearmUsePolicy.DeniesEveryHeldFirearm(true, new[] { false, true }),
                "exchanged hands: the ordinary primary stays");
            Assertions.True(KingmakerGunslinger.Firing.FirearmUsePolicy.DeniesEveryHeldFirearm(true, new[] { true, true }),
                "both items restricted: the order has no shot");
            Assertions.False(KingmakerGunslinger.Firing.FirearmUsePolicy.DeniesEveryHeldFirearm(true, new[] { false, false }),
                "both ordinary");
            Assertions.True(KingmakerGunslinger.Firing.FirearmUsePolicy.DeniesEveryHeldFirearm(false, new[] { false, false }),
                "no firing authority denies both pistols");
            Assertions.False(KingmakerGunslinger.Firing.FirearmUsePolicy.DeniesEveryHeldFirearm(false, new bool[0]),
                "no firearm held");
            var kept = KingmakerGunslinger.Firing.FirearmUsePolicy.KeptUnwithheld(new[] { true, false, true });
            Assertions.Equal(1, kept.Count, "only the unrestricted shot is kept");
            Assertions.Equal(1, kept[0], "in its original position");

            // The planner: a restricted pistol is not usable (its round stays loaded); the other hand's attacks stay.
            var hands = new[] { KingmakerGunslinger.Firing.PlannedAttackHand.Primary,
                KingmakerGunslinger.Firing.PlannedAttackHand.Secondary };
            var restricted = new KingmakerGunslinger.Firing.HandResources(1, false, false, false);
            var ordinary = new KingmakerGunslinger.Firing.HandResources(1, true, false, false);
            var plan = KingmakerGunslinger.Firing.DualFirearmAttackPlanPolicy.PlanFullAttack(hands, restricted, ordinary, 0, false, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.Equal(1, plan.Kept.Count, "restricted primary: one attack kept");
            Assertions.Equal(1, plan.Kept[0], "the off-hand attack, not a new attack");
            Assertions.True(plan.OffHandAttackClaimed, "the off-hand attack is the native off-hand attack");
            plan = KingmakerGunslinger.Firing.DualFirearmAttackPlanPolicy.PlanFullAttack(hands, ordinary, restricted, 0, false, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.Equal(1, plan.Kept.Count, "restricted secondary: one attack kept");
            Assertions.Equal(0, plan.Kept[0], "the main-hand attack");
            Assertions.False(plan.OffHandAttackClaimed, "no off-hand attack is claimed");
            plan = KingmakerGunslinger.Firing.DualFirearmAttackPlanPolicy.PlanFullAttack(hands, restricted, restricted, 0, false, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.False(plan.HasAttack, "both restricted: nothing to plan");
            Assertions.Equal(KingmakerGunslinger.Firing.PlannedAttackHand.Secondary,
                KingmakerGunslinger.Firing.DualFirearmAttackPlanPolicy.SelectSingleAttack(restricted, ordinary, 0, false, default(KingmakerGunslinger.Firing.OrdnanceBudget)),
                "a single attack uses the ordinary pistol");
            Assertions.False(KingmakerGunslinger.Firing.DualFirearmAttackPlanPolicy.SelectSingleAttack(restricted, restricted, 0, false, default(KingmakerGunslinger.Firing.OrdnanceBudget))
                .HasValue, "no single attack with both restricted");
        }

        /// <summary>Mission section 4: a creator respecced out of Gun Chemist invalidates its layers; an absent one does not.</summary>
        internal static void CreatorRespecInvalidatesLayers()
        {
            Assertions.True(OrdnanceCreatorPolicy.LayerStaysValid(true, true), "a creator who is still a Gun Chemist");
            Assertions.False(OrdnanceCreatorPolicy.LayerStaysValid(true, false), "a creator respecced out of Gun Chemist");
            Assertions.True(OrdnanceCreatorPolicy.LayerStaysValid(false, false),
                "a creator not found (temporarily absent or unknown) keeps the layer");
        }
    }
}
