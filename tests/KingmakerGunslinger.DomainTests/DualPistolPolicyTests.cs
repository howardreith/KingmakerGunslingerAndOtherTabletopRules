using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Firing;
using KingmakerGunslinger.QuickDraw;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.DomainTests
{
    internal static partial class Program
    {
        private const PlannedAttackHand P = PlannedAttackHand.Primary;
        private const PlannedAttackHand S = PlannedAttackHand.Secondary;

        private static HandResources Loaded(int rounds) { return new HandResources(rounds, true, false, false); }

        private static HandResources FreeReloads(int rounds) { return new HandResources(rounds, true, true, false); }

        private static HandResources Lightning(int rounds) { return new HandResources(rounds, true, false, true); }

        private static HandResources Unusable() { return new HandResources(1, false, true, true); }

        private const int Plenty = 50;

        private static int[] Affordable(DualFirearmAttackPlan plan)
        {
            return plan.Kept.Where((index, i) => plan.Sources[i] != PlannedShotSource.Contingent).ToArray();
        }

        // Native order at BAB +11 with Greater TWF: P0 S0 P5 S5 P10 S10 (Rapid Shot/haste add primary main attacks).
        private static readonly PlannedAttackHand[] GreaterTwfOrder = { P, S, P, S, P, S };

        private static void AttainableFollowUps()
        {
            var order = new[] { P, P };
            // Owner log 10207 and 10225. A miss still consumes the chamber.
            foreach (bool live in new[] { false, true })
            {
                var move = DualFirearmAttackPlanPolicy.PlanFullAttack(order, Loaded(1), Unusable(), 11, false, default(KingmakerGunslinger.Firing.OrdnanceBudget));
                Assertions.Equal(1, move.AvailableCount, "Move reload limits the ordinary and live opener " + live);
                Assertions.Equal(2, DualFirearmAttackPlanPolicy.PlanFullAttack(order, FreeReloads(1),
                    Unusable(), 1, false, default(KingmakerGunslinger.Firing.OrdnanceBudget)).AvailableCount, "one paid inline reload");
            }
            foreach (bool fast in new[] { false, true })
                Assertions.Equal(fast ? 2 : 1, DualFirearmAttackPlanPolicy.PlanFullAttack(
                    new[] { S, P }, Loaded(1), Loaded(1), 0, false, new OrdnanceBudget(true, true, false, fast, false, 0, 0)).AvailableCount,
                    "two paid chambers require repeat permission");
            var reached = DualFirearmAttackPlanPolicy.PlanFullAttack(GreaterTwfOrder,
                FreeReloads(1), FreeReloads(1), 1, false, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.Equal(3, reached.AvailableCount, "contingent attacks are not promised");
            Assertions.Equal(2, DualFirearmAttackPlanPolicy.PlanFullAttack(new[] { P, S, P },
                Lightning(0), Lightning(1), Plenty, true, default(KingmakerGunslinger.Firing.OrdnanceBudget)).AvailableCount, "one Lightning across both hands");
            Assertions.Equal(1, DualFirearmAttackPlanPolicy.PlanFullAttack(new[] { P, S, P },
                Unusable(), Loaded(1), Plenty, true, default(KingmakerGunslinger.Firing.OrdnanceBudget)).AvailableCount, "the other loaded hand survives");
        }

        private static void DualPlanKeepsEveryAttackWhenBothPistolsCanFire()
        {
            DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.PlanFullAttack(GreaterTwfOrder, FreeReloads(1), FreeReloads(1), Plenty, false, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.True(plan.Kept.SequenceEqual(new[] { 0, 1, 2, 3, 4, 5 }),
                "With legal free reloads on both pistols every natively planned attack stays: " + string.Join(",", plan.Kept));
            Assertions.True(plan.OffHandAttackClaimed, "Kept attacks on both hands claim the off-hand attack.");
            Assertions.True(plan.Sources.SequenceEqual(new[] { PlannedShotSource.Loaded, PlannedShotSource.Loaded,
                PlannedShotSource.FreeReload, PlannedShotSource.FreeReload, PlannedShotSource.FreeReload, PlannedShotSource.FreeReload }),
                "Each pistol's chamber supplies its first shot, free reloads the rest.");
        }

        private static void DualPlanLimitsEachPistolToItsOwnRounds()
        {
            DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.PlanFullAttack(GreaterTwfOrder, Loaded(1), Loaded(1), Plenty, false, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.True(plan.Kept.SequenceEqual(new[] { 0, 1 }),
                "Two preloaded pistols without free reloads make exactly their first shots: " + string.Join(",", plan.Kept));
            Assertions.True(plan.OffHandAttackClaimed, "Both first shots claim the off-hand attack.");
        }

        private static void DualPlanNeverTransfersAnEmptyPistolsAttacks()
        {
            // Primary loaded with a free reload, off hand empty with none: the off hand's three attacks are lost; the
            // primary keeps only its own three, and nothing moves across.
            DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.PlanFullAttack(GreaterTwfOrder, FreeReloads(1), Loaded(0), Plenty, false, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.True(plan.Kept.SequenceEqual(new[] { 0, 2, 4 }),
                "Only the primary's own scheduled attacks stay: " + string.Join(",", plan.Kept));
            Assertions.False(plan.OffHandAttackClaimed,
                "A full attack without an off-hand attack claims no two-weapon fighting (no TWF penalty).");
        }

        private static void DualPlanOffHandOnlyKeepsItsScheduledAttacks()
        {
            DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.PlanFullAttack(GreaterTwfOrder, Loaded(0), FreeReloads(1), Plenty, false, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.True(plan.Kept.SequenceEqual(new[] { 1, 3, 5 }),
                "With the primary unable to fire, the off-hand pistol keeps every scheduled attack it can supply, with its " +
                "native hand and penalties: " + string.Join(",", plan.Kept));
            Assertions.True(plan.OffHandAttackClaimed, "Kept off-hand attacks keep the declared two-weapon claim.");
        }

        private static void DualPlanSharesFiniteAmmunition()
        {
            // Both pistols empty, both with a legal free reload, one cartridge left: one shot, not two.
            DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.PlanFullAttack(GreaterTwfOrder, FreeReloads(0), FreeReloads(0), 1, false, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.True(Affordable(plan).SequenceEqual(new[] { 0 }),
                "One shared cartridge supplies one scheduled attack: " + string.Join(",", Affordable(plan)));
            Assertions.False(plan.OffHandAttackClaimed, "An unaffordable off-hand attack claims no two-weapon penalty.");
            Assertions.True(plan.Kept.SequenceEqual(new[] { 0, 2, 4 }),
                "Later main-hand slots stay contingent; without an off-hand claim no off-hand slot is kept: " + string.Join(",", plan.Kept));
            DualFirearmAttackPlan two = DualFirearmAttackPlanPolicy.PlanFullAttack(GreaterTwfOrder, FreeReloads(1), FreeReloads(1), 2, false, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.True(Affordable(two).SequenceEqual(new[] { 0, 1, 2, 3 }),
                "Two loaded chambers plus two shared reloads supply four attacks in schedule order: " + string.Join(",", Affordable(two)));
            Assertions.True(two.Kept.SequenceEqual(new[] { 0, 1, 2, 3, 4, 5 }),
                "The rest stay contingent, so an unspent reservation can still supply a later legal slot.");
        }

        private static void DualPlanLightningForTheSlotThatNeedsIt()
        {
            // Primary loaded (no free reload), off hand empty, the shared Lightning Reload eligible for either pistol:
            // it goes to the off hand's first scheduled attack, once.
            HandResources primary = new HandResources(1, true, false, true);
            HandResources secondary = new HandResources(0, true, false, true);
            DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.PlanFullAttack(GreaterTwfOrder, primary, secondary, Plenty, true, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.True(Affordable(plan).SequenceEqual(new[] { 0, 1 }),
                "The primary's chamber, then the off hand via the one Lightning Reload: " + string.Join(",", Affordable(plan)));
            Assertions.Equal<PlannedAttackHand?>(S, plan.LightningHand, "Lightning Reload is planned for the off-hand pistol.");
            Assertions.Equal(PlannedShotSource.LightningReload, plan.Sources[1], "The off hand's shot is Lightning-supplied.");
            DualFirearmAttackPlan none = DualFirearmAttackPlanPolicy.PlanFullAttack(GreaterTwfOrder, Lightning(0), Lightning(0), 0, true, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.False(none.HasAttack, "Lightning Reload still needs ammunition.");
        }

        private static void DualPlanRefusesWhenNeitherPistolCanFire()
        {
            DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.PlanFullAttack(GreaterTwfOrder, Loaded(0), Loaded(0), Plenty, false, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.False(plan.HasAttack, "Neither pistol can fire, so the command makes no attack.");
            Assertions.Equal<PlannedAttackHand?>(null,
                DualFirearmAttackPlanPolicy.SelectSingleAttack(Loaded(0), Loaded(0), Plenty, false, default(KingmakerGunslinger.Firing.OrdnanceBudget)), "No single attack either.");
            Assertions.False(DualFirearmAttackPlanPolicy.PlanFullAttack(GreaterTwfOrder, Unusable(), Unusable(), Plenty, true, default(KingmakerGunslinger.Firing.OrdnanceBudget)).HasAttack,
                "Wrecked or held-back pistols make no attack whatever their resources.");
        }

        private static void DualPlanKeepsOtherLimbsAndOrder()
        {
            var hands = new List<PlannedAttackHand> { P, S, P, PlannedAttackHand.Other };
            DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, Loaded(1), Loaded(1), Plenty, false, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.True(plan.Kept.SequenceEqual(new[] { 0, 1, 3 }),
                "Additional limbs are never filtered and native order is kept: " + string.Join(",", plan.Kept));

            // Neither pistol can fire (both empty, one with only a contingent reload route): the pistol slots go, but the
            // native attack that uses neither pistol keeps its place.
            DualFirearmAttackPlan unusable = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, FreeReloads(0), Loaded(0), 0, false, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.True(unusable.HasAttack && unusable.Kept.SequenceEqual(new[] { 3 }) &&
                unusable.Sources.SequenceEqual(new[] { PlannedShotSource.Other }),
                "An independent limb attack survives two pistols that cannot fire: " + string.Join(",", unusable.Kept));
            DualFirearmAttackPlan wrecked = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, Unusable(), Unusable(), Plenty, true, default(KingmakerGunslinger.Firing.OrdnanceBudget));
            Assertions.True(wrecked.Kept.SequenceEqual(new[] { 3 }) && !wrecked.OffHandAttackClaimed,
                "Two unusable pistols leave only the limb attack, with no off-hand claim.");
        }

        private static void DualSingleAttackPrefersAPistolThatCanFire()
        {
            Assertions.Equal<PlannedAttackHand?>(P, DualFirearmAttackPlanPolicy.SelectSingleAttack(Loaded(1), Loaded(1), Plenty, false, default(KingmakerGunslinger.Firing.OrdnanceBudget)),
                "A single attack uses the primary pistol when it can fire.");
            Assertions.Equal<PlannedAttackHand?>(S, DualFirearmAttackPlanPolicy.SelectSingleAttack(Loaded(0), Loaded(1), Plenty, false, default(KingmakerGunslinger.Firing.OrdnanceBudget)),
                "A single attack uses the loaded off-hand pistol when the primary cannot fire.");
            Assertions.Equal<PlannedAttackHand?>(S, DualFirearmAttackPlanPolicy.SelectSingleAttack(Loaded(0), Lightning(0), Plenty, true, default(KingmakerGunslinger.Firing.OrdnanceBudget)),
                "A single attack can use the shared free Lightning Reload for the off-hand pistol.");
            Assertions.Equal<PlannedAttackHand?>(null, DualFirearmAttackPlanPolicy.SelectSingleAttack(FreeReloads(0), FreeReloads(0), 0, false, default(KingmakerGunslinger.Firing.OrdnanceBudget)),
                "Free reloads need ammunition.");
        }

        private static void DualCapacityFromState()
        {
            Assertions.False(Unusable().CanShoot(Plenty, true), "A Wrecked or held-back pistol makes no shot.");
            Assertions.True(Loaded(1).CanShoot(0, false), "A loaded pistol makes one without ammunition.");
            Assertions.False(Loaded(0).CanShoot(Plenty, false), "An empty pistol without a free reload makes none.");
            Assertions.True(FreeReloads(0).CanShoot(1, false), "A legal free reload with ammunition supplies a shot.");
            bool rejected = false;
            try { new HandResources(-1, true, false, false); }
            catch (ArgumentOutOfRangeException) { rejected = true; }
            Assertions.True(rejected, "Negative rounds are rejected.");
        }

        private static void DualContinuationDecisions()
        {
            Assertions.Equal(DualFirearmContinuation.Fire,
                DualFirearmContinuationPolicy.Decide(false, false, false, true, false), "Loaded fires.");
            Assertions.Equal(DualFirearmContinuation.ReloadThenFire,
                DualFirearmContinuationPolicy.Decide(false, false, false, false, true), "Empty with a legal free reload reloads.");
            Assertions.Equal(DualFirearmContinuation.Skip,
                DualFirearmContinuationPolicy.Decide(false, false, false, false, false), "Empty without one skips its attack.");
            Assertions.Equal(DualFirearmContinuation.Skip,
                DualFirearmContinuationPolicy.Decide(true, false, false, true, true), "A misfire this command ends that pistol's sequence.");
            Assertions.Equal(DualFirearmContinuation.Skip,
                DualFirearmContinuationPolicy.Decide(false, true, false, true, true), "Wrecked never fires.");
            Assertions.Equal(DualFirearmContinuation.Skip,
                DualFirearmContinuationPolicy.Decide(false, false, true, true, true), "A held-back pistol needs a new order.");
        }

        private static void ReloadHandRuleSeparatesSpeedFromHands()
        {
            Assertions.Equal(ReloadHandDecision.FreeHand,
                FirearmReloadHandPolicy.Evaluate(false, OtherHandOccupant.Empty, false, false), "An empty hand loads.");
            Assertions.Equal(ReloadHandDecision.FreeHand,
                FirearmReloadHandPolicy.Evaluate(false, OtherHandOccupant.Buckler, false, false), "A buckler hand stays usable.");
            Assertions.Equal(ReloadHandDecision.FreeHand,
                FirearmReloadHandPolicy.Evaluate(true, OtherHandOccupant.Empty, false, false), "A long gun loads with its own hands.");
            foreach (OtherHandOccupant occupied in new[] { OtherHandOccupant.Shield, OtherHandOccupant.Weapon })
                Assertions.Equal(ReloadHandDecision.Blocked,
                    FirearmReloadHandPolicy.Evaluate(false, occupied, true, true), "Occupied by " + occupied + " blocks loading.");
            Assertions.Equal(ReloadHandDecision.Blocked,
                FirearmReloadHandPolicy.Evaluate(false, OtherHandOccupant.OneHandedFirearm, false, true),
                "Two held pistols block loading without a free holster (Quick Draw alone is not enough).");
            Assertions.Equal(ReloadHandDecision.Blocked,
                FirearmReloadHandPolicy.Evaluate(false, OtherHandOccupant.OneHandedFirearm, true, false),
                "A free holster without a free draw does not make the sequence free.");
            Assertions.Equal(ReloadHandDecision.FreeHolsterAndDraw,
                FirearmReloadHandPolicy.Evaluate(false, OtherHandOccupant.OneHandedFirearm, true, true),
                "Gun Twirling's free holster with Quick Draw frees the loading hand.");
        }

        private static readonly HandItemKind[] NoHands = { HandItemKind.None, HandItemKind.None };

        private static void QuickDrawProviderModes()
        {
            Assertions.Equal(QuickDrawProviderMode.FallbackPublished, QuickDrawPolicy.DecideProvider(false, false),
                "Without the provider identity the fallback is published.");
            Assertions.Equal(QuickDrawProviderMode.ProviderCanonical, QuickDrawPolicy.DecideProvider(true, true),
                "A verified provider stays canonical.");
            Assertions.Equal(QuickDrawProviderMode.ProviderUnverified, QuickDrawPolicy.DecideProvider(true, false),
                "A provider identity with unverified behavior is neither replaced nor credited.");
        }

        private static void QuickDrawDrawIsFreeStowIsNot()
        {
            Assertions.True(QuickDrawPolicy.IsFreeEquipmentChange(true, false, NoHands,
                new[] { HandItemKind.Weapon, HandItemKind.OneHandedFirearm }), "Drawing weapons into empty hands is free.");
            Assertions.False(QuickDrawPolicy.IsFreeEquipmentChange(false, true, NoHands,
                new[] { HandItemKind.Weapon, HandItemKind.None }), "Without Quick Draw drawing keeps its native cost.");
            Assertions.False(QuickDrawPolicy.IsFreeEquipmentChange(true, false,
                new[] { HandItemKind.Weapon, HandItemKind.None }, new[] { HandItemKind.Weapon, HandItemKind.None }),
                "A set switch that puts a weapon away is not free with Quick Draw alone.");
            Assertions.False(QuickDrawPolicy.IsFreeEquipmentChange(true, false, NoHands,
                new[] { HandItemKind.Shield, HandItemKind.None }), "Donning a shield is not free.");
            Assertions.False(QuickDrawPolicy.IsFreeEquipmentChange(true, true,
                new[] { HandItemKind.Shield, HandItemKind.None }, NoHands), "Putting a shield away is not free.");
            Assertions.False(QuickDrawPolicy.IsFreeEquipmentChange(true, true, NoHands,
                new[] { HandItemKind.OtherItem, HandItemKind.None }), "Other retrieval is not free.");
        }

        private static void QuickDrawCycleNeedsGunTwirlingForFreeHolster()
        {
            // Dual pistols -> one pistol and a free hand -> reload -> dual pistols, with Quick Draw alone: putting the
            // pistol away costs its native action; drawing it back is free.
            Assertions.False(QuickDrawPolicy.IsFreeEquipmentChange(true, false,
                new[] { HandItemKind.OneHandedFirearm }, new[] { HandItemKind.None }),
                "Quick Draw alone does not make holstering a pistol free.");
            Assertions.True(QuickDrawPolicy.IsFreeEquipmentChange(true, false,
                new[] { HandItemKind.None }, new[] { HandItemKind.OneHandedFirearm }),
                "Quick Draw makes drawing the pistol back free.");
            Assertions.True(QuickDrawPolicy.IsFreeEquipmentChange(true, true,
                new[] { HandItemKind.OneHandedFirearm }, new[] { HandItemKind.None }),
                "Gun Twirling's free holster (with Quick Draw and grit) makes holstering a one-handed firearm free.");
            Assertions.False(QuickDrawPolicy.IsFreeEquipmentChange(true, true,
                new[] { HandItemKind.Weapon }, new[] { HandItemKind.None }),
                "Gun Twirling covers one-handed firearms only.");
        }
    
        private static void QuickDrawSheathingProvokes()
        {
            Assertions.True(QuickDrawPolicy.StowProvokes(true, false, false), "Sheathing a sword, crossbow or pistol provokes.");
            Assertions.False(QuickDrawPolicy.StowProvokes(false, false, true), "Removing a shield is a shield action.");
            Assertions.False(QuickDrawPolicy.StowProvokes(true, true, false), "Natural or empty-hand weapons are not sheathed.");
            Assertions.False(QuickDrawPolicy.StowProvokes(false, false, false), "An empty hand stows nothing.");
        }
    }
}
