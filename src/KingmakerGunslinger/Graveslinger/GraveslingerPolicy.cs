namespace KingmakerGunslinger.Graveslinger
{
    /// <summary>How much of a damage part reaches a creature.</summary>
    internal enum AnchoredShare { Native, Half, Full }

    /// <summary>The decisions behind the Graveslinger's level 4, 7, 11 and 15 features, without any game type.</summary>
    internal static class GraveslingerPolicy
    {
        internal const int AwarenessLevel = 4, AnchorLevel = 7, HunterLevel = 11, StaggerLevel = 15;

        /// <summary>
        /// A semicorporeal target takes half from nonmagical attacks, and everything from magic weapons, spells, spell-like and
        /// supernatural abilities. Ghost touch is settled by the game itself and stays as it is.
        /// </summary>
        /// <param name="magicWeapon">The damage comes from an attack with a weapon that counts as magic.</param>
        /// <param name="magicAbility">It comes from a spell, a spell-like or a supernatural ability.</param>
        /// <param name="nonmagicalAttack">It comes from a weapon or an extraordinary ability.</param>
        internal static AnchoredShare Share(bool ghostTouch, bool physical, bool magicWeapon, bool magicAbility, bool nonmagicalAttack)
        {
            if (ghostTouch) return AnchoredShare.Native;
            if (magicWeapon || magicAbility) return AnchoredShare.Full;
            // Fire or acid that no attack or ability delivers is an effect, not a nonmagical attack.
            return physical || nonmagicalAttack ? AnchoredShare.Half : AnchoredShare.Full;
        }

        /// <summary>The character takes part in a surprise round that incorporeal undead begin.</summary>
        internal static bool ActsInSurprise(bool hasFeature, int grit, bool surpriseRound, bool alreadyActs, bool incorporealUndeadBegins)
        {
            return hasFeature && grit >= 1 && surpriseRound && !alreadyActs && incorporealUndeadBegins;
        }

        internal static bool Anchors(bool liveGhostbane, bool hit, bool hasFeature, bool incorporealUndead, bool alive)
        {
            return liveGhostbane && hit && hasFeature && incorporealUndead && alive;
        }

        internal static bool Staggers(bool liveGhostbane, bool hit, bool criticalConfirmed, bool hasFeature, bool undead, bool alive)
        {
            return liveGhostbane && hit && criticalConfirmed && hasFeature && undead && alive;
        }

        /// <summary>Bane counts once. A weapon that is already bane for this target keeps its own.</summary>
        internal static bool AddsBane(bool liveGhostbane, bool hasFeature, bool undead, bool weaponIsBaneForTarget, bool baneSuppressed)
        {
            return liveGhostbane && hasFeature && undead && !weaponIsBaneForTarget && !baneSuppressed;
        }
    }
}
