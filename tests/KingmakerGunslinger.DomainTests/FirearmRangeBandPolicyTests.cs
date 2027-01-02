using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Deeds;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Rules;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// Five range increments for direct fire, measured between the units' edges. Commands, movement, sight, previews and automatic
    /// attacks are native behaviour and are observed in the game.
    /// </summary>
    internal static class FirearmRangeBandPolicyTests
    {
        private const double Foot = 0.3048d;
        private const double Radius = 0.5d;

        private static readonly Dictionary<FirearmKind, int> Increments = new Dictionary<FirearmKind, int>
        {
            { FirearmKind.Pistol, 20 }, { FirearmKind.DoubleBarreledPistol, 20 }, { FirearmKind.Musket, 40 },
            { FirearmKind.DoubleBarreledMusket, 40 }, { FirearmKind.Blunderbuss, 10 }
        };

        private static FirearmDefinition Definition(FirearmKind kind)
        {
            switch (kind)
            {
                case FirearmKind.Pistol: return FirearmDefinitions.CreateEarlyPistol();
                case FirearmKind.Musket: return FirearmDefinitions.CreateEarlyMusket();
                case FirearmKind.Blunderbuss: return FirearmDefinitions.CreateEarlyBlunderbuss();
                case FirearmKind.DoubleBarreledPistol: return FirearmDefinitions.CreateDoubleBarreledPistol();
                case FirearmKind.DoubleBarreledMusket: return FirearmDefinitions.CreateDoubleBarreledMusket();
                default: throw new ArgumentOutOfRangeException("kind");
            }
        }

        private static FirearmRangeBand At(FirearmDefinition definition, double edgeFeet, int bonus = 0, double first = Radius, double second = Radius)
        {
            return FirearmRangeBandPolicy.Measure(definition, bonus, first + second + edgeFeet * Foot, first, second);
        }

        /// <summary>GS06-A: just below, at and just above every boundary, for all five types.</summary>
        internal static void SweepsEveryBoundaryOfEveryType()
        {
            foreach (KeyValuePair<FirearmKind, int> row in Increments)
            {
                FirearmDefinition definition = Definition(row.Key);
                Assertions.True(FirearmRangeBandPolicy.Applies(definition), row.Key + " uses the five increments.");
                for (int number = 1; number <= 5; number++)
                    foreach (double offset in new[] { -0.01d, 0d, 0.01d })
                    {
                        double feet = number * row.Value + offset;
                        FirearmRangeBand band = At(definition, feet);
                        int expected = offset > 0d ? number + 1 : number;
                        string name = row.Key + " at " + feet + " ft";
                        Assertions.Equal(expected, band.Number, name + ": increment.");
                        Assertions.Equal(-2 * (expected - 1), band.AttackPenalty, name + ": penalty.");
                        Assertions.Equal(expected <= 5, band.InRange, name + ": in range.");
                        bool starts = FirearmRangeBandPolicy.Reaches(FirearmRangeBandPolicy.ReachMeters(definition, 0), feet * Foot);
                        Assertions.Equal(band.InRange, starts, name + ": the order starts exactly where the shot is in range.");
                        FirearmArmorClassDecision defense = FirearmArmorClassService.Select(new FirearmArmorClassRequest(
                            true, 1, definition, band.EdgeMeters, 20, 12, 20, false, false, 0));
                        Assertions.Equal(expected == 1, defense.UsesTouchArmorClass, name + ": defense.");
                        Assertions.Equal(expected, defense.RangeIncrement, name + ": the defense uses the same increment.");
                    }
            }
        }

        /// <summary>GS06-B: each radius counts once, whatever the sizes.</summary>
        internal static void SubtractsEachRadiusOnce()
        {
            // Two Medium units (0.5 m each) stand 3.28 ft closer edge to edge than center to center.
            Func<FirearmKind, double, FirearmRangeBand> center = (kind, feet) =>
                FirearmRangeBandPolicy.Measure(Definition(kind), 0, feet * Foot, Radius, Radius);
            Assertions.Equal(1, center(FirearmKind.Pistol, 23d).Number, "Pistol, 23 ft between centers.");
            Assertions.Equal(1, center(FirearmKind.Musket, 38d).Number, "Musket, 38 ft between centers.");
            Assertions.Equal(1, center(FirearmKind.Musket, 42d).Number, "Musket, 42 ft between centers.");
            Assertions.Equal(2, center(FirearmKind.Musket, 51.5d).Number, "Musket, 51.5 ft between centers.");
            Assertions.Equal(1, center(FirearmKind.Blunderbuss, 13d).Number, "Blunderbuss, 13 ft between centers.");
            foreach (double target in new[] { 0.5d, 1.2d, 2.4d })
            {
                FirearmRangeBand band = At(Definition(FirearmKind.Pistol), 20d, 0, Radius, target);
                Assertions.Equal(1, band.Number, "A 20 ft gap is the first increment for a target radius of " + target + " m.");
                Assertions.True(Math.Abs(band.EdgeFeet - 20d) < 0.0001d && Math.Abs(band.CenterMeters - (20d * Foot + Radius + target)) < 0.0001d,
                    "Both distances are kept.");
            }
            Assertions.Equal(1, FirearmRangeBandPolicy.Measure(Definition(FirearmKind.Pistol), 0, 0.4d, Radius, Radius).Number,
                "Overlapping units have no gap.");
        }

        /// <summary>GS06-D: the aimed shot has a 50 ft increment, and the next one 40 ft again.</summary>
        internal static void SteadyAimLengthensOneShotsIncrement()
        {
            FirearmDefinition musket = Definition(FirearmKind.Musket);
            Assertions.Equal(1, At(musket, 45d, 10).Number, "45 ft, aimed.");
            Assertions.Equal(2, At(musket, 45d).Number, "45 ft, the next shot.");
            Assertions.Equal(2, At(musket, 60d, 10).Number, "60 ft, aimed.");
            Assertions.Equal(-2, At(musket, 60d, 10).AttackPenalty, "60 ft, aimed penalty.");
            Assertions.Equal(5, At(musket, 250d, 10).Number, "250 ft, aimed.");
            Assertions.False(At(musket, 250d).InRange, "250 ft is out of range without the aim.");
            Assertions.True(Math.Abs(FirearmRangeBandPolicy.ReachMeters(musket, 10) - 250d * Foot) < 0.0001d, "The aimed shot reaches 250 ft.");
        }

        internal static void ReplacesTheWeaponsOwnRangeInTheStartRadius()
        {
            float native = (float)(2d * Radius + 20d * Foot), range = (float)(20d * Foot), reach = (float)(100d * Foot);
            Assertions.True(Math.Abs(FirearmRangeBandPolicy.ApproachRadius(native, range, reach) - (2d * Radius + 100d * Foot)) < 0.0001d,
                "The start radius keeps both unit radii once.");
            // A radius that became shorter: a paid Deadeye shot, or an effect that ran out.
            Assertions.True(FirearmRangeBandPolicy.ApproachRadius(native, range, (float)(5d * Foot)) < native, "A shorter reach is used as it is.");
        }

        internal static void EachHandReachesWithItsOwnWeapon()
        {
            Func<double, double[], string> kept = (feet, reaches) =>
                string.Join(",", FirearmRangeBandPolicy.Reaching(reaches.Select(reach => reach * Foot).ToList(), feet * Foot));
            // Pistol, shortsword, pistol again.
            Assertions.Equal("0,2", kept(50d, new[] { 100d, 5d, 100d }), "The sword can't strike at 50 ft and doesn't end the order.");
            Assertions.Equal("0,1,2", kept(4d, new[] { 100d, 5d, 100d }), "Everything reaches up close.");
            Assertions.Equal("0", kept(50d, new[] { 100d, 5d }), "One shot remains.");
            Assertions.Equal("0", kept(230d, new[] { 250d, 200d }), "Only the aimed shot reaches.");
            Assertions.Equal("0,1", kept(150d, new[] { 100d, 5d }), "Nothing reaches: the unit has to move first.");
            Assertions.Equal("0,1", kept(50d, new[] { 5d, 100d }), "The first attack decides where the order starts.");
        }

        internal static void OtherWeaponsKeepTheirRange()
        {
            Assertions.False(FirearmRangeBandPolicy.Applies(null), "A bow, a crossbow or an unresolved item has no definition.");
            Assertions.False(FirearmRangeBandPolicy.Applies(FirearmDefinitions.CreateAdvancedRifle()), "Advanced rifle.");
            Assertions.False(FirearmRangeBandPolicy.Applies(FirearmDefinitions.CreateAdvancedRevolver()), "Advanced revolver.");
        }

        internal static void TextNamesTheDistanceIncrementAndPenalty()
        {
            FirearmDefinition pistol = Definition(FirearmKind.Pistol);
            Assertions.Equal("18 ft., range increment 1", FirearmRangeText.Shot(At(pistol, 18d)), "First increment.");
            Assertions.Equal("47 ft., range increment 3, –4", FirearmRangeText.Shot(At(pistol, 47d)), "Third increment.");
            Assertions.Equal("20.01 ft., range increment 2, –2", FirearmRangeText.Shot(At(pistol, 20.01d)),
                "A distance just past the boundary isn't shown as 20 ft.");
            Assertions.Equal("The target is out of range. This firearm reaches 100 feet.", FirearmRangeText.OutOfRange(At(pistol, 101d)), "Refusal.");
            Assertions.Equal("Firearm: Touch AC (18 ft., range increment 1).", FirearmArmorClassPresentation.Format(pistol, 18d * Foot, 20d, true,
                "touch-ac-first-range-increment", At(pistol, 18d)), "Near shot.");
            Assertions.Equal("Firearm: Normal AC (47 ft., range increment 3, –4).", FirearmArmorClassPresentation.Format(pistol, 47d * Foot, 20d, false,
                "outside-firearm-penetration-range", At(pistol, 47d)), "Far shot.");
            Assertions.Equal("Firearm: Touch AC with Deadeye (30 ft., range increment 2, –2).", FirearmArmorClassPresentation.Format(pistol, 30d * Foot,
                20d, true, "touch-ac-deadeye", At(pistol, 30d)), "Deadeye.");
            Assertions.Equal("Firearm: Touch AC (8 ft.).", FirearmArmorClassPresentation.Format(pistol, 8d * Foot, 20d, true,
                "touch-ac-first-range-increment"), "A cone has no range increment to report.");
        }
    }
}
