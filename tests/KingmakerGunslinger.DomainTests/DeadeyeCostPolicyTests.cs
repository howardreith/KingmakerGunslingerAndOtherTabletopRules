using System.Linq;
using KingmakerGunslinger.Deeds;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Rules;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// Deadeye is armed for nothing and priced when the shot is made: 1 grit for each range increment after the first, less True
    /// Grit. Orders, payment, cancelling and expiry are native behaviour and are observed in the game.
    /// </summary>
    internal static class DeadeyeCostPolicyTests
    {
        private const double Foot = 0.3048d;
        private static readonly FirearmDefinition Pistol = FirearmDefinitions.CreateEarlyPistol();
        private static readonly FirearmDefinition Musket = FirearmDefinitions.CreateEarlyMusket();

        private static FirearmRangeBand At(FirearmDefinition definition, double edgeFeet, int bonus = 0)
        {
            return FirearmRangeBandPolicy.Measure(definition, bonus, 1d + edgeFeet * Foot, 0.5d, 0.5d);
        }

        private static DeadeyeShotQuote Quote(FirearmDefinition definition, double edgeFeet, int grit, bool trueGrit = false, int bonus = 0)
        {
            return DeadeyeCostPolicy.Quote(At(definition, edgeFeet, bonus), grit, trueGrit);
        }

        /// <summary>GS07-A.</summary>
        internal static void TheShotsIncrementSetsThePrice()
        {
            foreach (var row in new[]
            {
                new { Definition = Pistol, Feet = 20d, Cost = 0 }, new { Definition = Pistol, Feet = 20.01d, Cost = 1 },
                new { Definition = Pistol, Feet = 40d, Cost = 1 }, new { Definition = Pistol, Feet = 50d, Cost = 2 },
                new { Definition = Pistol, Feet = 80d, Cost = 3 }, new { Definition = Pistol, Feet = 100d, Cost = 4 },
                new { Definition = Musket, Feet = 40d, Cost = 0 }, new { Definition = Musket, Feet = 200d, Cost = 4 }
            })
            {
                string name = row.Definition.Kind + " at " + row.Feet + " ft";
                DeadeyeShotQuote quote = Quote(row.Definition, row.Feet, 10);
                Assertions.Equal(row.Cost, quote.Cost.EffectiveCost, name + ": grit.");
                Assertions.True(quote.Affordable, name + ": affordable.");
                Assertions.Equal(row.Cost == 0 ? 0 : row.Cost - 1, Quote(row.Definition, row.Feet, 10, true).Cost.EffectiveCost, name + ": True Grit.");
                Assertions.Equal(row.Cost == 0, Quote(row.Definition, row.Feet, 0).Affordable, name + ": without grit.");
                Assertions.Equal(row.Cost == 0 || row.Cost <= 2, Quote(row.Definition, row.Feet, 2).Affordable, name + ": with 2 grit.");
            }
            // The same shot, unpaid and paid: -4 against normal or touch AC.
            FirearmRangeBand far = At(Pistol, 50d);
            Assertions.Equal(-4, far.AttackPenalty, "50 ft penalty.");
            foreach (bool deadeye in new[] { false, true })
                Assertions.Equal(deadeye, FirearmArmorClassService.Select(new FirearmArmorClassRequest(true, 1, Pistol, far.EdgeMeters,
                    20, 12, 20, false, deadeye, 0)).UsesTouchArmorClass, "50 ft defense.");
        }

        internal static void ArmingIsFreeAndHappensOnce()
        {
            Assertions.False(DeadeyeCostPolicy.MayArm(0, false), "No grit refuses arming, also with True Grit.");
            Assertions.True(DeadeyeCostPolicy.MayArm(1, false), "One grit arms.");
            Assertions.False(DeadeyeCostPolicy.MayArm(5, true), "An armed Deadeye can't be armed again.");
        }

        /// <summary>A price that True Grit lowers to 0 still asks for some grit, as for every deed.</summary>
        internal static void TrueGritStillNeedsOneGrit()
        {
            Assertions.False(Quote(Pistol, 30d, 0, true).Affordable, "No grit.");
            Assertions.Equal(1, Quote(Pistol, 30d, 0, true).Needed, "Needed.");
            Assertions.True(Quote(Pistol, 30d, 1, true).Affordable && Quote(Pistol, 30d, 1, true).Cost.EffectiveCost == 0, "One grit.");
        }

        /// <summary>GS07-B: a target beyond the last increment is priced there, before the shooter walks.</summary>
        internal static void OneGritDoesNotBuyAFarShot()
        {
            DeadeyeShotQuote near = Quote(Pistol, 50d, 1), far = Quote(Pistol, 150d, 3);
            Assertions.False(near.Affordable, "50 ft with 1 grit.");
            Assertions.Equal("Deadeye needs 2 grit for this shot (range increment 3). You have 1. Cancel Deadeye to attack without it.",
                DeadeyeText.Refusal(near), "Refusal.");
            Assertions.True(!far.Affordable && far.AfterMoving && far.Increment == 5 && far.Needed == 4, "150 ft is priced at 100 ft.");
            Assertions.True(Quote(Pistol, 150d, 4).Affordable, "4 grit buys it.");
        }

        /// <summary>GS07-D: the aimed shot's own increment sets the price.</summary>
        internal static void SteadyAimLowersThePrice()
        {
            Assertions.Equal(0, Quote(Musket, 45d, 1, false, 10).Cost.EffectiveCost, "45 ft, aimed.");
            Assertions.Equal(1, Quote(Musket, 45d, 1).Cost.EffectiveCost, "45 ft.");
            Assertions.True(Quote(Musket, 60d, 1, false, 10).Affordable, "60 ft, aimed, with the last grit.");
            Assertions.Equal(1, Quote(Musket, 60d, 1, false, 10).Cost.EffectiveCost, "60 ft, aimed.");
        }

        internal static void PreviewNamesDefenseAndPrice()
        {
            Assertions.Equal("50 ft., range increment 3, –4\nNormal AC", DeadeyeText.Preview(At(Pistol, 50d), null, false), "Ordinary far shot.");
            Assertions.Equal("15 ft., range increment 1\nTouch AC", DeadeyeText.Preview(At(Pistol, 15d), null, false), "Ordinary near shot.");
            Assertions.Equal("50 ft., range increment 3, –4\nTouch AC with Deadeye, 2 grit",
                DeadeyeText.Preview(At(Pistol, 50d), Quote(Pistol, 50d, 2), false), "Deadeye.");
            Assertions.Equal("50 ft., range increment 3, –4\nTouch AC with Deadeye, 1 grit",
                DeadeyeText.Preview(At(Pistol, 50d), Quote(Pistol, 50d, 2, true), false), "True Grit.");
            Assertions.Equal("15 ft., range increment 1\nTouch AC, Deadeye costs 0 grit",
                DeadeyeText.Preview(At(Pistol, 15d), Quote(Pistol, 15d, 2), false), "Nothing to pay.");
            Assertions.Equal("50 ft., range increment 3, –4\nDeadeye needs 2 grit. You have 1.",
                DeadeyeText.Preview(At(Pistol, 50d), Quote(Pistol, 50d, 1), false), "Too little grit.");
            Assertions.Equal("120 ft., out of range (100 ft.)", DeadeyeText.Preview(At(Pistol, 120d), null, false), "Out of range.");
            Assertions.Equal("120 ft., out of range (100 ft.)\nTouch AC with Deadeye, 4 grit after moving closer",
                DeadeyeText.Preview(At(Pistol, 120d), Quote(Pistol, 120d, 5), false), "Out of range, armed.");
            Assertions.Equal("30 ft., range increment 2, –2\nTouch AC with Deadeye (already paid)",
                DeadeyeText.Preview(At(Pistol, 30d), null, true), "Older save.");
            Assertions.Equal("50 ft., range increment 3, –4\nNormal AC", DeadeyeText.Preview(At(Pistol, 50d), null, true), "Older save, too far.");
        }

        /// <summary>GS07-F: a Deadeye that was paid for when it was armed covers two increments and never five.</summary>
        internal static void PaidDeadeyeKeepsItsTwoIncrements()
        {
            var service = new DeadeyeService();
            var expected = new[] { DeadeyeStatus.WithinFirstIncrement, DeadeyeStatus.Eligible, DeadeyeStatus.BeyondPaidReach, DeadeyeStatus.BeyondPaidReach };
            Assertions.Equal(string.Join(",", expected), string.Join(",", new[] { 20d, 40d, 40.01d, 100d }.Select(feet =>
                service.Evaluate(new DeadeyeRequest(true, true, 1, Pistol, feet * Foot)).Status)), "Statuses.");
        }
    }
}
