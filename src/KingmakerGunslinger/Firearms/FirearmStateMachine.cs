using System;
using System.Globalization;

namespace KingmakerGunslinger.Firearms
{
    /// <summary>
    /// Pure deterministic transitions for one firearm state. Every operation
    /// either returns a new state or throws without modifying its input.
    /// </summary>
    internal static class FirearmStateMachine
    {
        internal static FirearmState Load(
            FirearmState state,
            FirearmStateRules rules,
            AmmunitionId ammunition,
            int rounds)
        {
            RequireState(state);
            RequireRules(rules);
            if (ammunition == null)
            {
                throw new ArgumentNullException("ammunition");
            }

            if (rounds <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    "rounds",
                    rounds,
                    "A load transition requires at least one round.");
            }

            ValidateStateAgainstRules(state, rules);
            if (state.Condition == FirearmCondition.Wrecked)
            {
                throw Rejected(FirearmStateTransitionError.Wrecked, "A wrecked firearm cannot be loaded.");
            }

            if (!rules.IsCompatible(ammunition))
            {
                throw Rejected(
                    FirearmStateTransitionError.IncompatibleAmmunition,
                    "The selected ammunition is not compatible with this firearm.");
            }

            if (!rules.SeparateBarrels && !state.IsEmpty && state.LoadedAmmunition != ammunition)
            {
                throw Rejected(
                    FirearmStateTransitionError.MixedAmmunition,
                    "A firearm cannot mix ammunition IDs in one loaded state.");
            }

            int total;
            try
            {
                total = checked(state.LoadedRounds + rounds);
            }
            catch (OverflowException)
            {
                throw Rejected(
                    FirearmStateTransitionError.CapacityExceeded,
                    "The load transition exceeds firearm capacity.");
            }

            if (total > rules.Capacity)
            {
                throw Rejected(
                    FirearmStateTransitionError.CapacityExceeded,
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "The load transition would produce {0} rounds for capacity {1}.",
                        total,
                        rules.Capacity));
            }

            if (rules.SeparateBarrels)
            {
                FirearmBarrels barrels = state.Barrels;
                for (int round = 0; round < rounds; round++)
                    barrels = barrels == null ? new FirearmBarrels(ammunition, null, 0) : barrels.Load(ammunition);
                return FirearmState.WithBarrels(barrels, state.Condition);
            }

            return new FirearmState(
                FirearmState.CurrentSchemaVersion,
                total,
                ammunition,
                state.Condition);
        }

        internal static FirearmState Fire(FirearmState state)
        {
            RequireState(state);
            if (state.Condition == FirearmCondition.Wrecked)
            {
                throw Rejected(FirearmStateTransitionError.Wrecked, "A wrecked firearm cannot fire.");
            }

            if (state.IsEmpty)
            {
                throw Rejected(FirearmStateTransitionError.Empty, "An empty firearm cannot fire.");
            }

            if (state.Barrels != null) return FirearmState.WithBarrels(state.Barrels.AfterShot(), state.Condition);

            int remaining = state.LoadedRounds - 1;
            return new FirearmState(
                FirearmState.CurrentSchemaVersion,
                remaining,
                remaining == 0 ? null : state.LoadedAmmunition,
                state.Condition);
        }

        internal static FirearmState ApplyMisfireDamage(FirearmState state)
        {
            RequireState(state);
            if (state.Condition == FirearmCondition.Normal)
            {
                return state.WithCondition(FirearmCondition.Broken);
            }

            if (state.Condition == FirearmCondition.Broken)
            {
                return new FirearmState(
                    FirearmState.CurrentSchemaVersion,
                    0,
                    null,
                    FirearmCondition.Wrecked);
            }

            throw Rejected(
                FirearmStateTransitionError.Wrecked,
                "A wrecked firearm cannot receive another misfire-damage transition.");
        }

        /// <summary>
        /// Unified maintenance transition: both Broken and Wrecked firearms return
        /// to Normal in one step. Surviving loaded ammunition is preserved exactly;
        /// a Wrecked firearm (which is always empty) stays empty.
        /// </summary>
        internal static FirearmState Repair(FirearmState state)
        {
            RequireState(state);
            if (state.Condition == FirearmCondition.Normal)
            {
                throw Rejected(
                    FirearmStateTransitionError.NotBroken,
                    "Only a Broken or Wrecked firearm can be repaired.");
            }

            return state.WithCondition(FirearmCondition.Normal);
        }

        /// <summary>Makes the other loaded barrel fire next. No round moves or changes.</summary>
        internal static FirearmState SelectBarrel(FirearmState state, int barrel)
        {
            RequireState(state);
            if (state.Barrels == null || !state.Barrels.HasChoice)
                throw new InvalidOperationException("There is only a choice while both barrels are loaded.");
            return FirearmState.WithBarrels(state.Barrels.Select(barrel), state.Condition);
        }

        internal static FirearmState Wreck(FirearmState state)
        {
            RequireState(state);
            if (state.Condition == FirearmCondition.Wrecked)
            {
                return state;
            }

            return new FirearmState(
                FirearmState.CurrentSchemaVersion,
                0,
                null,
                FirearmCondition.Wrecked);
        }

        private static void RequireState(FirearmState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException("state");
            }
        }

        private static void RequireRules(FirearmStateRules rules)
        {
            if (rules == null)
            {
                throw new ArgumentNullException("rules");
            }
        }

        private static void ValidateStateAgainstRules(FirearmState state, FirearmStateRules rules)
        {
            if (state.LoadedRounds > rules.Capacity)
            {
                throw new ArgumentException(
                    "The supplied state already exceeds the supplied firearm capacity.",
                    "state");
            }

            if (!state.IsEmpty && (state.Barrels != null) != rules.SeparateBarrels)
            {
                throw new ArgumentException(
                    "The supplied state does not have the barrels of this firearm.",
                    "state");
            }

            if (state.Barrels != null && ((state.Barrels.First != null && !rules.IsCompatible(state.Barrels.First)) ||
                (state.Barrels.Second != null && !rules.IsCompatible(state.Barrels.Second))))
            {
                throw new ArgumentException(
                    "A barrel holds ammunition that is incompatible with this firearm.",
                    "state");
            }

            if (!state.IsEmpty && !rules.IsCompatible(state.LoadedAmmunition))
            {
                throw new ArgumentException(
                    "The supplied state contains ammunition that is incompatible with the supplied rules.",
                    "state");
            }
        }

        private static FirearmStateTransitionException Rejected(
            FirearmStateTransitionError error,
            string message)
        {
            return new FirearmStateTransitionException(error, message);
        }
    }
}
