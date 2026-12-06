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

        private static HandFireCapacity Shots(int shots) { return new HandFireCapacity(shots); }

        private static HandFireCapacity Unlimited() { return new HandFireCapacity(HandFireCapacity.Unlimited); }

        // Native order at BAB +11 with Greater TWF: P0 S0 P5 S5 P10 S10 (Rapid Shot/haste add primary main attacks).
        private static readonly PlannedAttackHand[] GreaterTwfOrder = { P, S, P, S, P, S };

        private static void DualPlanKeepsEveryAttackWhenBothPistolsCanFire()
        {
            DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.FilterFullAttack(GreaterTwfOrder, Unlimited(), Unlimited());
            Assertions.True(plan.Kept.SequenceEqual(new[] { 0, 1, 2, 3, 4, 5 }),
                "With legal free reloads on both pistols every natively planned attack stays: " + string.Join(",", plan.Kept));
            Assertions.True(plan.OffHandAttackClaimed, "Kept attacks on both hands claim the off-hand attack.");
        }

        private static void DualPlanLimitsEachPistolToItsOwnRounds()
        {
            DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.FilterFullAttack(GreaterTwfOrder, Shots(1), Shots(1));
            Assertions.True(plan.Kept.SequenceEqual(new[] { 0, 1 }),
                "Two preloaded pistols without free reloads make exactly their first shots: " + string.Join(",", plan.Kept));
            Assertions.True(plan.OffHandAttackClaimed, "Both first shots claim the off-hand attack.");
        }

        private static void DualPlanNeverTransfersAnEmptyPistolsAttacks()
        {
            // Primary loaded with a free reload, off hand empty with none: the off hand's three attacks are lost; the
            // primary keeps only its own three, and nothing moves across.
            DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.FilterFullAttack(GreaterTwfOrder, Unlimited(), Shots(0));
            Assertions.True(plan.Kept.SequenceEqual(new[] { 0, 2, 4 }),
                "Only the primary's own scheduled attacks stay: " + string.Join(",", plan.Kept));
            Assertions.False(plan.OffHandAttackClaimed,
                "A full attack without an off-hand attack claims no two-weapon fighting (no TWF penalty).");
        }

        private static void DualPlanOffHandOnlyBecomesItsSingleAttack()
        {
            DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.FilterFullAttack(GreaterTwfOrder, Shots(0), Unlimited());
            Assertions.True(plan.Kept.SequenceEqual(new[] { 1 }),
                "With the primary unable to fire, the off-hand pistol keeps only its first (feat-independent) attack: " +
                string.Join(",", plan.Kept));
            Assertions.False(plan.OffHandAttackClaimed, "A lone off-hand attack is not a two-weapon attack.");
        }

        private static void DualPlanRefusesWhenNeitherPistolCanFire()
        {
            DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.FilterFullAttack(GreaterTwfOrder, Shots(0), Shots(0));
            Assertions.False(plan.HasAttack, "Neither pistol can fire, so the command makes no attack.");
            Assertions.Equal<PlannedAttackHand?>(null,
                DualFirearmAttackPlanPolicy.SelectSingleAttack(Shots(0), Shots(0)), "No single attack either.");
        }

        private static void DualPlanKeepsOtherLimbsAndOrder()
        {
            var hands = new List<PlannedAttackHand> { P, S, P, PlannedAttackHand.Other };
            DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.FilterFullAttack(hands, Shots(1), Shots(1));
            Assertions.True(plan.Kept.SequenceEqual(new[] { 0, 1, 3 }),
                "Additional limbs are never filtered and native order is kept: " + string.Join(",", plan.Kept));
        }

        private static void DualSingleAttackPrefersAPistolThatCanFire()
        {
            Assertions.Equal<PlannedAttackHand?>(P, DualFirearmAttackPlanPolicy.SelectSingleAttack(Shots(1), Shots(1)),
                "A single attack uses the primary pistol when it can fire.");
            Assertions.Equal<PlannedAttackHand?>(S, DualFirearmAttackPlanPolicy.SelectSingleAttack(Shots(0), Shots(1)),
                "A single attack uses the loaded off-hand pistol when the primary cannot fire.");
        }

        private static void DualCapacityFromState()
        {
            Assertions.Equal(0, HandFireCapacity.From(1, false, true).Shots, "A Wrecked or held-back pistol makes no shot.");
            Assertions.Equal(1, HandFireCapacity.From(1, true, false).Shots, "A loaded pistol without free reloads makes one.");
            Assertions.Equal(0, HandFireCapacity.From(0, true, false).Shots, "An empty pistol without a free reload makes none.");
            Assertions.Equal(HandFireCapacity.Unlimited, HandFireCapacity.From(0, true, true).Shots,
                "A legal free reload is re-checked before each attack.");
            bool rejected = false;
            try { HandFireCapacity.From(-1, true, false); }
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
    }
}
