using System;
using KingmakerGunslinger.Deeds;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Rules;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// The armed Deadeye start range: two printed increments between the units' edges, and one -2 for the shot that only
    /// this reach allows. Command construction, preview, movement and consumption are native behaviour and are observed
    /// by the loader-compat deadeye-armed-range probe.
    /// </summary>
    internal static class DeadeyeReachPolicyTests
    {
        private const double Foot = 0.3048d;
        // Two Medium units: 0.5 m each.
        private const double Radii = 1d;

        private static DeadeyeReachRequest Request(FirearmDefinition definition)
        {
            return new DeadeyeReachRequest
            {
                MayFire = true, CanDischarge = true, Definition = definition, Condition = FirearmCondition.Normal
            };
        }

        private static double Native(FirearmDefinition definition) { return Radii + definition.RangeIncrementFeet * Foot; }

        private static double Armed(FirearmDefinition definition)
        {
            float range = (float)(definition.RangeIncrementFeet * Foot);
            return DeadeyeReachPolicy.ApproachRadius((float)Radii + range, range,
                (float)(DeadeyeReachPolicy.ArmedFeet(definition) * Foot));
        }

        internal static void TwoPrintedIncrementsEdgeToEdge()
        {
            foreach (FirearmDefinition definition in new[] { FirearmDefinitions.CreateEarlyPistol(),
                FirearmDefinitions.CreateEarlyMusket(), FirearmDefinitions.CreateEarlyBlunderbuss() })
            {
                int feet = definition.Kind == FirearmKind.Pistol ? 40 : definition.Kind == FirearmKind.Musket ? 80 : 20;
                Assertions.Equal(feet, DeadeyeReachPolicy.ArmedFeet(definition), definition.Kind + " armed reach in feet.");
                Assertions.True(Math.Abs(Armed(definition) - (Radii + feet * Foot)) < 0.0001d,
                    definition.Kind + " keeps both unit radii outside the armed reach.");
                Assertions.True(DeadeyeReachPolicy.Extends(Request(definition)), definition.Kind + " is extended.");
            }
        }

        internal static void KeepsAGreaterNativeReach()
        {
            Assertions.True(DeadeyeReachPolicy.ApproachRadius(20f, 19f, 12f) == 20f,
                "A longer native reach is never shortened.");
            // A native bonus on top of the printed range is replaced, not added to the armed reach.
            Assertions.True(Math.Abs(DeadeyeReachPolicy.ApproachRadius(9f, 8f, 12f) - 13f) < 0.0001f,
                "The armed reach replaces the weapon's native range.");
        }

        internal static void BoundariesUseTheEdgeGap()
        {
            FirearmDefinition pistol = FirearmDefinitions.CreateEarlyPistol();
            Func<double, double, bool> starts = (feet, radius) => !DeadeyeReachPolicy.Beyond(Radii + feet * Foot, radius);
            Assertions.True(starts(20d, Native(pistol)), "20 ft edge gap is inside the native reach.");
            Assertions.False(starts(20.5d, Native(pistol)), "20.5 ft edge gap is beyond the native reach.");
            Assertions.True(starts(30d, Armed(pistol)), "30 ft edge gap is inside the armed reach.");
            Assertions.True(starts(40d, Armed(pistol)), "40 ft edge gap is the armed limit.");
            Assertions.False(starts(40.5d, Armed(pistol)), "Beyond 40 ft the native approach applies.");
        }

        internal static void PenalizesOnlyTheShotTheReachEnables()
        {
            double native = Native(FirearmDefinitions.CreateEarlyPistol());
            double at30 = Radii + 30d * Foot;
            Assertions.Equal(-2, DeadeyeReachPolicy.Penalty(true, true, at30, native), "The enabled 30 ft shot takes -2.");
            // 23 ft between centers is 19.7 ft between edges: the native reach already allowed it, unarmed or armed.
            Assertions.Equal(0, DeadeyeReachPolicy.Penalty(true, true, 23d * Foot, native),
                "A shot inside the native reach takes no penalty although its center is beyond 20 ft.");
            Assertions.Equal(-2, DeadeyeReachPolicy.Penalty(true, true, Radii + 40d * Foot, native),
                "The unit radii add no further range band at the limit.");
            Assertions.Equal(0, DeadeyeReachPolicy.Penalty(false, true, at30, native), "A shot by an ability is not changed.");
            Assertions.Equal(0, DeadeyeReachPolicy.Penalty(true, false, at30, native),
                "A shot inside the effective first increment takes no penalty.");
        }

        internal static void SteadyAimChangesThePenaltyBandOnly()
        {
            FirearmDefinition pistol = FirearmDefinitions.CreateEarlyPistol();
            Assertions.Equal(40, DeadeyeReachPolicy.ArmedFeet(pistol), "Steady Aim does not lengthen the armed reach.");
            double distance = 30d * Foot;
            var service = new DeadeyeService();
            DeadeyeDecision plain = service.Evaluate(new DeadeyeRequest(true, true, 1, pistol, distance, 0));
            DeadeyeDecision steady = service.Evaluate(new DeadeyeRequest(true, true, 1, pistol, distance, 10));
            Assertions.Equal(-2, DeadeyeReachPolicy.Penalty(true, plain.UsesTouchArmorClass, distance, Native(pistol)),
                "30 ft is the second increment without Steady Aim.");
            Assertions.Equal(0, DeadeyeReachPolicy.Penalty(true, steady.UsesTouchArmorClass, distance, Native(pistol)),
                "Steady Aim makes 30 ft the first increment of this roll, so there is no range penalty.");
        }

        internal static void ExcludesOtherWeaponsAndUnfireableShots()
        {
            FirearmDefinition pistol = FirearmDefinitions.CreateEarlyPistol();
            Assertions.False(DeadeyeReachPolicy.Extends(null), "No request.");
            Assertions.False(DeadeyeReachPolicy.Extends(Request(null)), "A crossbow or an unresolved item has no definition.");
            Assertions.False(DeadeyeReachPolicy.Extends(Request(FirearmDefinitions.CreateAdvancedRifle())), "Advanced rifle.");
            Assertions.False(DeadeyeReachPolicy.Extends(Request(FirearmDefinitions.CreateAdvancedRevolver())), "Advanced revolver.");
            foreach (Action<DeadeyeReachRequest> change in new Action<DeadeyeReachRequest>[] {
                r => r.MayFire = false, r => r.CanDischarge = false, r => r.IsRestricted = true, r => r.IsCharge = true,
                r => r.Condition = FirearmCondition.Wrecked, r => r.Condition = FirearmCondition.Unknown })
            {
                DeadeyeReachRequest request = Request(pistol);
                change(request);
                Assertions.False(DeadeyeReachPolicy.Extends(request), "An unfireable shot keeps the native reach.");
            }
            DeadeyeReachRequest broken = Request(pistol);
            broken.Condition = FirearmCondition.Broken;
            Assertions.True(DeadeyeReachPolicy.Extends(broken), "A broken firearm still fires.");
        }
    }
}
