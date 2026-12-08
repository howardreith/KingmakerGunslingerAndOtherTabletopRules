using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.QuickDraw
{
    internal enum QuickDrawProviderMode
    {
        /// <summary>A verified external provider (Proper Flanking 2) supplies the canonical Quick Draw.</summary>
        ProviderCanonical = 1,
        /// <summary>No provider: this mod's own general Quick Draw is published.</summary>
        FallbackPublished = 2,
        /// <summary>
        /// The provider's identity exists but its behavior does not match the verified adapter. Neither feat is
        /// published or credited: an unknown implementation needs its own explicit adapter.
        /// </summary>
        ProviderUnverified = 3
    }

    /// <summary>What occupies one hand before or after an equipment change.</summary>
    internal enum HandItemKind
    {
        None = 0,
        Weapon = 1,
        OneHandedFirearm = 2,
        Shield = 3,
        /// <summary>Anything else held in a hand (not a weapon or shield).</summary>
        OtherItem = 4
    }

    /// <summary>
    /// Pure Quick Draw rules. Quick Draw makes drawing a weapon free. It does not make sheathing, donning a shield or
    /// other retrieval free. Gun Twirling's passive benefit (with Quick Draw and at least 1 grit) makes holstering a
    /// one-handed firearm free. A native equipment change (a weapon-set switch, or a weapon moved into or out of an
    /// active hand) is free only when every part of it is free; otherwise the native cost applies (a move action, or
    /// the standard action when the move action is spent).
    /// </summary>
    internal static class QuickDrawPolicy
    {
        internal static QuickDrawProviderMode DecideProvider(bool providerIdentityPresent, bool providerBehaviorVerified)
        {
            if (!providerIdentityPresent) return QuickDrawProviderMode.FallbackPublished;
            return providerBehaviorVerified ? QuickDrawProviderMode.ProviderCanonical : QuickDrawProviderMode.ProviderUnverified;
        }

        internal static bool IsFreeEquipmentChange(
            bool quickDraw,
            bool freeFirearmHolster,
            IEnumerable<HandItemKind> stowed,
            IEnumerable<HandItemKind> drawn)
        {
            if (stowed == null) throw new ArgumentNullException("stowed");
            if (drawn == null) throw new ArgumentNullException("drawn");
            if (!quickDraw) return false;
            foreach (HandItemKind item in stowed)
            {
                if (item == HandItemKind.None) continue;
                if (item == HandItemKind.OneHandedFirearm && freeFirearmHolster) continue;
                return false;
            }

            foreach (HandItemKind item in drawn)
            {
                if (item == HandItemKind.None || item == HandItemKind.Weapon || item == HandItemKind.OneHandedFirearm)
                    continue;
                return false;
            }

            return true;
        }
    
        /// <summary>
        /// Ordinary sheathing provokes an attack of opportunity, whatever its action cost; drawing does not. A shield is a
        /// shield action, and natural or empty-hand weapons are not sheathed.
        /// </summary>
        internal static bool StowProvokes(bool isWeapon, bool naturalOrUnarmed, bool isShield)
        {
            return isWeapon && !naturalOrUnarmed && !isShield;
        }
    }
}
