namespace KingmakerGunslinger.Feats
{
    /// <summary>What one hand holds for Sword and Pistol.</summary>
    internal enum SwordAndPistolHand
    {
        /// <summary>Nothing, an unarmed strike, a natural weapon, a bow or a thrown weapon.</summary>
        Other = 0,
        MeleeWeapon = 1,
        /// <summary>A firearm or a crossbow.</summary>
        Shooting = 2
    }

    /// <summary>
    /// Pure Sword and Pistol rules. A shot is covered only while its wielder fights with two weapons: a full attack with a
    /// firearm or crossbow in one hand and a melee weapon in the other, which is when the game applies its two-weapon
    /// penalties. Covered shots still provoke, but only from foes that the melee weapon does not threaten.
    /// </summary>
    internal static class SwordAndPistolPolicy
    {
        internal static bool Covers(bool feat, bool fullAttack, bool reaction, SwordAndPistolHand firing, SwordAndPistolHand other, bool eitherInTwoHands)
        {
            return feat && fullAttack && !reaction && !eitherInTwoHands &&
                firing == SwordAndPistolHand.Shooting && other == SwordAndPistolHand.MeleeWeapon;
        }

        /// <summary>Whether the melee weapon threatens this foe now. Another way to threaten it does not count.</summary>
        internal static bool Threatens(bool canAct, bool inReachAndSight, bool totalConcealment)
        {
            return canAct && inReachAndSight && !totalConcealment;
        }
    }
}
