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
            "the Gunslinger’s Grit or the Gun Chemist’s Alchemical Ordnance class feature";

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
        /// The order decision across the held firearms (main hand first): a character who may not fire is denied every
        /// firearm; otherwise the order is denied only when every held firearm carries its own item restriction. One
        /// restricted pistol never denies the other (review F17).
        /// </summary>
        internal static bool DeniesEveryHeldFirearm(bool mayFire, IList<bool> itemRestricted)
        {
            if (itemRestricted == null || itemRestricted.Count == 0) return false;
            if (!mayFire) return true;
            for (int index = 0; index < itemRestricted.Count; index++)
                if (!itemRestricted[index]) return false;
            return true;
        }

        /// <summary>
        /// Notes the planned attack at this position. The list is made at the first withheld shot, with the earlier attacks as
        /// kept ones, because nearly every order keeps all of its attacks. Null at the end means that nothing is withheld.
        /// </summary>
        internal static void NoteAttack(ref List<bool> withheld, int index, bool withhold)
        {
            if (withhold && withheld == null) withheld = new List<bool>(new bool[index]);
            if (withheld != null) withheld.Add(withhold);
        }

        /// <summary>
        /// The planned attacks an order keeps, by position: every attack whose firearm shot is not withheld, in its
        /// original order (an attack that is not a shot is never withheld).
        /// </summary>
        internal static List<int> KeptUnwithheld(IList<bool> attackWithheld)
        {
            var kept = new List<int>();
            if (attackWithheld == null) return kept;
            for (int index = 0; index < attackWithheld.Count; index++)
                if (!attackWithheld[index]) kept.Add(index);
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

        internal static string ScatterWarning(string reason)
        {
            return reason == null || reason == "Equip exactly one marked firearm."
                ? "Equip a blunderbuss to use Scatter Shot." : reason;
        }

        internal static string DeniedMessage(string characterName, string firearmName)
        {
            return (string.IsNullOrEmpty(characterName) ? "This character" : characterName) + " needs " +
                Requirement + " to fire " + (string.IsNullOrEmpty(firearmName) ? "a firearm" : firearmName) + ".";
        }

        internal static bool ShowsRefusal(bool preview, bool roundLimit, double now, double? lastWarned)
        {
            return !preview && !roundLimit && ShouldWarn(now, lastWarned);
        }

        internal static bool ShouldWarn(double now, double? lastWarned)
        {
            return !lastWarned.HasValue || now < lastWarned.Value || now - lastWarned.Value >= WarningIntervalSeconds;
        }
    }

    /// <summary>Diagnostic log for one character. The on-screen warning has its own clock.</summary>
    internal sealed class FirearmRefusalLog
    {
        private sealed class RouteClock
        {
            internal double? LastLogged;
            internal long Unlogged;
        }

        private readonly Dictionary<string, RouteClock> _routes =
            new Dictionary<string, RouteClock>(System.StringComparer.Ordinal);
        private readonly RouteClock _unnamed = new RouteClock();

        /// <summary>Only an emitted line consumes the pending repeats for its own route.</summary>
        internal bool TryLog(string route, double now, out long repeats)
        {
            RouteClock clock = _unnamed;
            if (route != null && !_routes.TryGetValue(route, out clock))
            {
                clock = new RouteClock();
                _routes.Add(route, clock);
            }
            repeats = 0;
            if (!FirearmUsePolicy.ShouldWarn(now, clock.LastLogged))
            {
                clock.Unlogged++;
                return false;
            }
            repeats = clock.Unlogged;
            clock.LastLogged = now;
            clock.Unlogged = 0;
            return true;
        }
    }
}
