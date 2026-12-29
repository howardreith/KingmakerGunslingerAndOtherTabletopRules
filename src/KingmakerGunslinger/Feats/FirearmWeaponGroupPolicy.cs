using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Feats
{
    /// <summary>
    /// Which weapons the Fighter's firearms group covers, and the weapon training rank of any firearm. The game's own list
    /// of groups is fixed, so the firearm itself decides. "No group" never means firearms.
    /// </summary>
    internal static class FirearmWeaponGroupPolicy
    {
        /// <summary>
        /// A real shot from one of the three supported kinds. A firearm swung as a club is no firearm attack, and the
        /// development Test Musket, although a firearm in every other way, is no weapon of the group.
        /// </summary>
        internal static bool Covers(bool exactMarker, bool developmentItem, FirearmKind kind, bool ranged, bool meleeStandIn)
        {
            return exactMarker && !developmentItem && ranged && !meleeStandIn &&
                (kind == FirearmKind.Pistol || kind == FirearmKind.Musket || kind == FirearmKind.Blunderbuss);
        }

        /// <summary>
        /// The native selections that hold the group. A disabled module hides new choices and takes nothing from a character,
        /// so only the choice of a new group depends on it, not the raising of a group already chosen.
        /// </summary>
        internal static string[] Selections(bool moduleOn, string newGroup, string raiseGroup)
        {
            return moduleOn ? new[] { newGroup, raiseGroup } : new[] { raiseGroup };
        }

        /// <summary>
        /// The rank in place of what the game and other mods found through the crossbow category. A covered firearm has its
        /// own group's rank. A two-handed firearm swung as a club keeps two-handed training, and any other firearm has none.
        /// </summary>
        internal static int Rank(bool firearm, bool covered, int found, int firearmsRank, int twoHandedMeleeRank)
        {
            return !firearm ? found : covered ? firearmsRank : found == 0 ? 0 : twoHandedMeleeRank;
        }
    }
}
