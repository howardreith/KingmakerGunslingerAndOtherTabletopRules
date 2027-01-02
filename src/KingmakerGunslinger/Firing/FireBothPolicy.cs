using System;

namespace KingmakerGunslinger.Firing
{
    internal enum FireBothRefusal
    {
        None = 0,
        NoFirearm = 1,
        OneBarrel = 2,
        Wrecked = 3,
        NotLoaded = 4,
        NoPermission = 5,
        Cartridge = 6,
        TwoInfusions = 7,
        InfusionSpent = 8,
        /// <summary>The firearm broke: only an order given by the player fires it again.</summary>
        HeldAfterMisfire = 9
    }

    /// <summary>
    /// Fire Both Barrels: one standard action, one target, two attacks at −4 each. Everything is decided before either round
    /// leaves. Nothing is spent when it is refused, and nothing takes a round back once it is accepted.
    /// </summary>
    internal static class FireBothPolicy
    {
        internal const int AttackPenalty = 4;

        internal static FireBothRefusal Evaluate(bool firearm, bool twoBarrels, bool mayFire, bool wrecked, int rounds,
            bool coneCartridge, int liveInfusions, bool infusedShotSpent, bool automatic, bool held)
        {
            if (rounds < 0 || rounds > 2) throw new ArgumentOutOfRangeException("rounds");
            if (liveInfusions < 0 || liveInfusions > 2) throw new ArgumentOutOfRangeException("liveInfusions");
            if (!firearm) return FireBothRefusal.NoFirearm;
            if (!twoBarrels) return FireBothRefusal.OneBarrel;
            if (!mayFire) return FireBothRefusal.NoPermission;
            if (wrecked) return FireBothRefusal.Wrecked;
            if (rounds != 2) return FireBothRefusal.NotLoaded;
            if (coneCartridge) return FireBothRefusal.Cartridge;
            if (automatic && held) return FireBothRefusal.HeldAfterMisfire;
            // One infused shot a round is the limit, and both rounds leave together.
            if (liveInfusions == 2) return FireBothRefusal.TwoInfusions;
            return liveInfusions == 1 && infusedShotSpent ? FireBothRefusal.InfusionSpent : FireBothRefusal.None;
        }

        internal static string Reason(FireBothRefusal refusal)
        {
            switch (refusal)
            {
                case FireBothRefusal.None: return null;
                case FireBothRefusal.NotLoaded: return "Load both barrels first.";
                case FireBothRefusal.Wrecked: return "This firearm is Wrecked.";
                case FireBothRefusal.NoPermission: return "This character can't fire firearms.";
                case FireBothRefusal.Cartridge: return "A loaded cartridge can't be fired this way.";
                case FireBothRefusal.TwoInfusions: return "Both rounds are infused. Only one infused shot can be fired each round.";
                case FireBothRefusal.InfusionSpent: return "An infused shot was already fired this round.";
                case FireBothRefusal.HeldAfterMisfire: return "The firearm is broken. Order the attack yourself.";
                default: return "Choose a double-barreled firearm.";
            }
        }
    }

    /// <summary>
    /// The misfires of two shots that left together. Each shot first uses whatever prevents its own misfire. What remains changes
    /// the firearm once: a sound one breaks, a broken one explodes, however many of the two misfired.
    /// </summary>
    internal sealed class SharedMisfire
    {
        private Action _first;

        internal int Count { get; private set; }
        internal bool Settled { get; private set; }

        internal void Add(Action settle)
        {
            if (settle == null) throw new ArgumentNullException("settle");
            if (Settled) throw new InvalidOperationException("The misfires of these shots were already settled.");
            if (_first == null) _first = settle;
            Count++;
        }

        /// <summary>Applies the one consequence, if any. Later calls do nothing.</summary>
        internal bool Settle()
        {
            if (Settled) return false;
            Settled = true;
            if (_first == null) return false;
            _first();
            return true;
        }
    }
}
