using System.Collections.Generic;

namespace KingmakerGunslinger.WeaponIdentity
{
    /// <summary>
    /// Decides whether a weapon still has the named ability that asks. A crafting mod upgrades a weapon by copying its
    /// blueprint under a new identity, so the copy is never the canonical object. The copy keeps the ability's own source:
    /// the exact enchantment, or the exact fact the item grants to its wielder. Names, GUID text and weapon families are
    /// never consulted, and a copy whose source was removed no longer has the ability.
    /// </summary>
    internal static class NamedWeaponSourcePolicy
    {
        internal static bool Carries(object observed, object canonical, object source, IEnumerable<object> observedSources)
        {
            if (observed == null || canonical == null) return false;
            if (ReferenceEquals(observed, canonical)) return true;
            if (source == null || observedSources == null) return false;
            foreach (object candidate in observedSources)
                if (ReferenceEquals(candidate, source)) return true;
            return false;
        }
    }
}
