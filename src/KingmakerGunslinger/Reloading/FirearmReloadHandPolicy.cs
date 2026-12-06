using System;

namespace KingmakerGunslinger.Reloading
{
    /// <summary>What the hand other than the reloaded firearm's holds.</summary>
    internal enum OtherHandOccupant
    {
        Empty = 0,
        /// <summary>A buckler leaves the hand usable (core rules), so it does not block loading.</summary>
        Buckler = 1,
        Shield = 2,
        Weapon = 3,
        /// <summary>A one-handed firearm, which Gun Twirling can holster for free.</summary>
        OneHandedFirearm = 4
    }

    internal enum ReloadHandDecision
    {
        /// <summary>A hand is already free.</summary>
        FreeHand = 1,
        /// <summary>
        /// The other one-handed firearm is holstered for free (Gun Twirling with Quick Draw and at least 1 grit),
        /// the reload happens, and the firearm is drawn again for free (Quick Draw). Holstering still provokes.
        /// </summary>
        FreeHolsterAndDraw = 2,
        Blocked = 3
    }

    /// <summary>
    /// Pure hand-availability rule for loading a firearm. Reload speed and hand availability are separate conditions: a
    /// reload's action reduction never invents a hand. A two-handed firearm is loaded with the hands that hold it.
    /// </summary>
    internal static class FirearmReloadHandPolicy
    {
        internal const string BlockedReason =
            "Both hands are occupied. Put one weapon away first to free a hand for reloading.";

        internal static ReloadHandDecision Evaluate(
            bool firearmIsTwoHanded,
            OtherHandOccupant otherHand,
            bool freeHolsterAvailable,
            bool freeDrawAvailable)
        {
            if (!Enum.IsDefined(typeof(OtherHandOccupant), otherHand))
                throw new ArgumentOutOfRangeException("otherHand");
            if (firearmIsTwoHanded) return ReloadHandDecision.FreeHand;
            if (otherHand == OtherHandOccupant.Empty || otherHand == OtherHandOccupant.Buckler)
                return ReloadHandDecision.FreeHand;
            if (otherHand == OtherHandOccupant.OneHandedFirearm && freeHolsterAvailable && freeDrawAvailable)
                return ReloadHandDecision.FreeHolsterAndDraw;
            return ReloadHandDecision.Blocked;
        }
    }
}
