using System.Collections.Generic;

namespace KingmakerGunslinger.Firing
{
    /// <summary>What an attack order does for a character who holds a firearm.</summary>
    internal enum FirearmOrderUse
    {
        /// <summary>The character may fire, or holds no firearm: the order is built as usual.</summary>
        Allow = 1,
        /// <summary>The order would consist only of shots the character may not fire: it is refused whole.</summary>
        RefuseOrder = 2,
        /// <summary>The order has an attack that is not a shot: it is built, and each firearm shot in it is withheld.</summary>
        WithholdShots = 3
    }

    /// <summary>
    /// The owner's access rule for player firearm use (2026-12-09): a character in the player's party fires this
    /// mod's firearms only while it owns the grit class feature (a Gunslinger level, including the Mysterious
    /// Stranger's alternate grit) or, since the Gun Chemist mission (2026-12-13), the Gun Chemist's permanent
    /// Alchemical Ordnance class feature. Either counts with zero grit points or zero ordnance uses left; neither
    /// grants grit, deeds or grit-based feat eligibility. Proficiency from any source, a feat, an item or a leftover
    /// grit pool does not grant use on its own. Carrying, equipping, trading and reloading stay
    /// available, so loot and inventory keep working. Characters outside the party are not restricted.
    /// </summary>
    internal static class FirearmUsePolicy
    {
        internal const string Requirement =
            "firing a firearm requires the grit class feature (a Gunslinger level) or the Gun Chemist's Alchemical Ordnance";

        /// <summary>Real seconds between repeated warnings for the same character (automatic attacks retry often).</summary>
        internal const double WarningIntervalSeconds = 3d;

        /// <param name="hasFiringAuthority">See <see cref="HasFiringAuthority"/>.</param>
        internal static bool MayFire(bool playerParty, bool hasFiringAuthority)
        {
            return !playerParty || hasFiringAuthority;
        }

        /// <summary>
        /// Ordinary firing permission: the grit class feature, or the Gun Chemist's permanent class grant. This is
        /// separate from every actual grit benefit (deeds, recovery, grit feats), which keep asking for class grit alone.
        /// </summary>
        internal static bool HasFiringAuthority(bool hasClassGrit, bool hasGunChemistGrant)
        {
            return hasClassGrit || hasGunChemistGrant;
        }

        /// <summary>
        /// The restriction is on the shot, not on holding the firearm: a character who may not fire still attacks with
        /// a sword, a natural weapon or any other weapon the same order would use.
        /// </summary>
        internal static FirearmOrderUse EvaluateOrder(bool holdsFirearm, bool mayFire, bool hasOtherAttack)
        {
            if (!holdsFirearm || mayFire) return FirearmOrderUse.Allow;
            return hasOtherAttack ? FirearmOrderUse.WithholdShots : FirearmOrderUse.RefuseOrder;
        }

        /// <summary>
        /// Firearm order tracking (the accepted order, the held-back sequence after a misfire, the Wrecked check)
        /// protects commands that fire. A character who may not fire has every shot withheld, so its attack commands
        /// are not bound to the held firearm: a Wrecked or held-back pistol in the other hand cannot cancel the sword.
        /// </summary>
        internal static bool BindsFirearmOrder(bool mayFire)
        {
            return mayFire;
        }

        /// <summary>
        /// The planned attacks a character who may not fire keeps, by position: every attack that is not a firearm
        /// shot, in its original order.
        /// </summary>
        internal static List<int> KeptAttacks(IList<bool> attackFiresFirearm, bool mayFire)
        {
            var kept = new List<int>();
            if (attackFiresFirearm == null) return kept;
            for (int index = 0; index < attackFiresFirearm.Count; index++)
                if (mayFire || !attackFiresFirearm[index]) kept.Add(index);
            return kept;
        }

        /// <summary>
        /// The two-weapon penalty is the price of attacking with both hands. When a shot was withheld and the attacks
        /// that remain all come from one hand, they do not pay it.
        /// </summary>
        internal static bool WithholdsTwoWeaponPenalty(bool shotWithheld, bool mainHandAttackRemains, bool offHandAttackRemains)
        {
            return shotWithheld && !(mainHandAttackRemains && offHandAttackRemains);
        }

        internal static string DeniedMessage(string characterName, string firearmName)
        {
            return (string.IsNullOrEmpty(characterName) ? "This character" : characterName) + " cannot fire " +
                (string.IsNullOrEmpty(firearmName) ? "a firearm" : firearmName) + ": " + Requirement + ".";
        }

        /// <summary>
        /// A refusal that repeats for the same character on the same route within the warning interval is counted, not
        /// logged again: the next logged line carries how many were not written.
        /// </summary>
        internal static bool ShouldLog(double now, double? lastLogged, bool sameRoute)
        {
            return !sameRoute || ShouldWarn(now, lastLogged);
        }

        internal static bool ShouldWarn(double now, double? lastWarned)
        {
            return !lastWarned.HasValue || now < lastWarned.Value || now - lastWarned.Value >= WarningIntervalSeconds;
        }
    }
}
