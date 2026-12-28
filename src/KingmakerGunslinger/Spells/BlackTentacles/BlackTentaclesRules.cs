using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    internal enum TentacleEscapeMethod { CombatManeuver, Mobility }

    /// <summary>
    /// Finds what another mod's assembly has to offer, by name and by shape. The version, the module and the bytes are never
    /// asked: a release that still has these members works, and one that does not says which member is gone or different.
    /// </summary>
    internal static class ProviderMembers
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        /// <param name="value">The type every value must fit.</param>
        internal static PropertyInfo Property(Type owner, string name, Type value)
        {
            var found = owner.GetProperty(name, Any);
            if (found == null || !found.CanRead) throw new MissingMemberException(owner.FullName, name);
            if (!value.IsAssignableFrom(found.PropertyType)) throw Different(owner, name, found.PropertyType);
            return found;
        }

        internal static MethodInfo Method(Type owner, string name, Type result, params Type[] arguments)
        {
            var found = owner.GetMethod(name, Any, null, arguments, null);
            if (found == null) throw new MissingMethodException(owner.FullName, name);
            if (result != null && found.ReturnType != result) throw Different(owner, name, found.ReturnType);
            return found;
        }

        internal static FieldInfo Field(Type owner, string name, Type value)
        {
            var found = owner.GetField(name, Any);
            if (found == null) throw new MissingFieldException(owner.FullName, name);
            if (found.FieldType != value) throw Different(owner, name, found.FieldType);
            return found;
        }

        private static Exception Different(Type owner, string name, Type type)
        {
            return new NotSupportedException(owner.FullName + "." + name + " is now " + type.FullName + ".");
        }
    }

    /// <summary>Identities outlive a UI poll but never a change of pair, grant, or mode.</summary>
    internal sealed class TentacleMountGrant
    {
        internal readonly object Owner, Participant, Turn;
        private readonly long _generation, _sequence;

        internal TentacleMountGrant(object owner, long generation, object turn, object participant, long sequence)
        {
            Owner = owner;
            _generation = generation;
            Turn = turn;
            Participant = participant;
            _sequence = sequence;
        }

        internal bool Matches(object owner, long generation, bool turns, object turn, object participant, long sequence)
        {
            if (owner == null || !ReferenceEquals(owner, Owner) || generation != _generation) return false;
            if (!turns) return Turn == null && Participant == null;
            return turn != null && participant != null && ReferenceEquals(turn, Turn) &&
                ReferenceEquals(participant, Participant) && sequence == _sequence;
        }
    }

    /// <summary>A pair in the saddle travels as one: it stays while a field holds either of the two.</summary>
    internal static class TentaclePairTravel
    {
        /// <summary>
        /// Whether a turn-based ground order can be refused with nothing cancelled. Only for this pair, only when a hold is the
        /// reason, and only if Mounted Combat itself is about to refuse. A fallen mount may still stand up.
        /// </summary>
        internal static bool RefusedBeforeCancel(bool pairedTurns, bool exactPair, bool mountHeld, bool riderHeld, System.Func<bool> mayMove)
        {
            return pairedTurns && exactPair && (mountHeld || riderHeld) && !mayMove();
        }
    }

    /// <summary>One attack of a planned command, as far as a held creature's hands are concerned.</summary>
    internal struct HeldAttack
    {
        internal bool NeedsBothHands, MainHand, OffHandWeapon;
    }

    /// <summary>One of a caster's own fields that contains the point the caster aims at.</summary>
    internal sealed class DismissalCandidate
    {
        internal string Id;
        internal double X, Z, Distance;
        internal long Deadline;
        /// <summary>Set on the chosen one: its place among the fields that share this spot, and how many they are.</summary>
        internal int Place, Sharing;
    }

    /// <summary>A part of the screen. Both directions run from 0 to 1, upwards and to the right.</summary>
    internal struct ScreenBox
    {
        internal double Left, Right, Bottom, Top;
    }

    /// <summary>
    /// The spell's arithmetic (mission Section 4). "Caster level" is always the effective level captured by the cast.
    /// No engine types: the domain tests compile this file.
    /// </summary>
    internal static class BlackTentaclesRules
    {
        internal const int SpellLevel = 4;
        internal const int RadiusFeet = 20;
        internal const int RoundSeconds = 6;
        internal const int DamageDiceSides = 6;
        internal const int DamageBonus = 4;
        internal const int DexterityPenalty = -4;
        internal const int AttackPenalty = -2;
        internal const int InvisibleDefenseBonus = 2;

        /// <summary>Caster level as base attack, +4 for Strength and +1 for size.</summary>
        internal static int CatchBonus(int casterLevel) { return casterLevel + 5; }

        /// <summary>The +5 for a creature this field already holds. It never enters the two defenses below.</summary>
        internal static int MaintainBonus(int casterLevel) { return CatchBonus(casterLevel) + 5; }

        internal static int EscapeDefense(int casterLevel) { return 10 + CatchBonus(casterLevel); }

        internal static int ConcentrationDifficulty(int casterLevel, int attemptedSpellLevel)
        {
            return 10 + CatchBonus(casterLevel) + attemptedSpellLevel;
        }

        /// <summary>A maneuver check is an attack roll: a natural 1 fails, a natural 20 succeeds, equality succeeds.</summary>
        internal static bool ManeuverSucceeds(int natural, int bonus, int defense)
        {
            if (natural <= 1) return false;
            if (natural >= 20) return true;
            return natural + bonus >= defense;
        }

        internal static int ManeuverFaces(int bonus, int defense)
        {
            int faces = 0;
            for (int natural = 1; natural <= 20; natural++)
                if (ManeuverSucceeds(natural, bonus, defense)) faces++;
            return faces;
        }

        /// <summary>A skill check has no automatic results: only the total counts, even on a natural 1.</summary>
        internal static int SkillFaces(int bonus, int difficulty)
        {
            int faces = 21 - (difficulty - bonus);
            return faces < 0 ? 0 : faces > 20 ? 20 : faces;
        }

        /// <summary>
        /// Winning faces of a native skill check once every effect on that check has spoken: its final bonus, a bonus the
        /// engine adds only when it turns a failure into a success, taking 10 when that succeeds, and a fixed outcome.
        /// </summary>
        internal static int SkillFaces(int bonus, int successBonus, bool takesTen, bool? fixedOutcome, int difficulty)
        {
            if (fixedOutcome.HasValue) return fixedOutcome.Value ? 20 : 0;
            if (takesTen && 10 + bonus >= difficulty) return 20;
            return System.Math.Max(SkillFaces(bonus, difficulty), SkillFaces(bonus + successBonus, difficulty));
        }

        /// <summary>
        /// The attacks a held creature can still make: nothing that takes both hands, and no second weapon beside the main
        /// hand's. Natural attacks and a lone off-hand weapon need one limb each and stay.
        /// </summary>
        internal static List<int> OneHandedAttacks(IReadOnlyList<HeldAttack> attacks)
        {
            bool main = attacks.Any(attack => attack.MainHand && !attack.NeedsBothHands);
            return Enumerable.Range(0, attacks.Count)
                .Where(i => !attacks[i].NeedsBothHands && !(main && attacks[i].OffHandWeapon)).ToList();
        }

        // The completed part still establishes which hand is primary, even when only the off hand remains.
        internal static int NextHeldAttack(IReadOnlyList<HeldAttack> attacks, int firstUnstarted)
        {
            foreach (int index in OneHandedAttacks(attacks))
                if (index >= firstUnstarted) return index;
            return -1;
        }

        // The caller has already checked the exact Dismiss Spell ability. Only these two implementations
        // have the ground selection and RunAction behavior that this spell knows how to share.
        internal static bool RecognizesDismissal(string action, string parent)
        {
            const string original = "CallOfTheWild.DismissSpells.ContextActionDismissSpell";
            return action == original || action == "CowWithHatsCustomSpellsMod.ExpandedContextActionDismissSpell" && parent == original;
        }

        /// <summary>Centres this close together cannot be told apart by pointing.</summary>
        internal const double SamePlaceMeters = 0.5;

        /// <summary>
        /// The field a dismissal ends: the nearest centre. Fields on practically the same spot share the ground around it like
        /// slices of a cake, in the order in which they end, so moving the pointer around the centre reaches each of them.
        /// Null when the point lies in none of the caster's fields.
        /// </summary>
        internal static DismissalCandidate ChooseDismissal(IEnumerable<DismissalCandidate> containing, double pointX, double pointZ)
        {
            List<DismissalCandidate> all = containing.OrderBy(value => value.Distance).ThenBy(value => value.Id, System.StringComparer.Ordinal).ToList();
            if (all.Count == 0) return null;
            DismissalCandidate nearest = all[0];
            List<DismissalCandidate> here = all.Where(value => (value.X - nearest.X) * (value.X - nearest.X) + (value.Z - nearest.Z) * (value.Z - nearest.Z) <= SamePlaceMeters * SamePlaceMeters)
                .OrderBy(value => value.Deadline).ThenBy(value => value.Id, System.StringComparer.Ordinal).ToList();
            // One common centre for the whole group, so that the slices do not move with the pointer.
            double turn = here.Count == 1 ? 0 : (System.Math.Atan2(pointZ - here.Average(value => value.Z), pointX - here.Average(value => value.X)) / (2 * System.Math.PI) + 1) % 1;
            int slice = System.Math.Min(here.Count - 1, (int)(turn * here.Count));
            here[slice].Place = slice + 1;
            here[slice].Sharing = here.Count;
            return here[slice];
        }

        /// <summary>
        /// The lower edge of a label that no nameplate covers: its own place if that is free, otherwise the next free one above.
        /// Where a crowd leaves none within reach it stays at its own place.
        /// </summary>
        internal static double FreeHeight(ScreenBox label, IEnumerable<ScreenBox> nameplates, double limit)
        {
            double height = label.Top - label.Bottom, bottom = label.Bottom;
            foreach (ScreenBox plate in nameplates.Where(value => value.Left < label.Right && value.Right > label.Left).OrderBy(value => value.Bottom))
                if (plate.Top > bottom && plate.Bottom < bottom + height) bottom = plate.Top;
            return bottom + height <= limit ? bottom : label.Bottom;
        }

        /// <summary>The method with more winning faces. The combat maneuver wins a tie. Consumes no dice.</summary>
        internal static TentacleEscapeMethod ChooseEscape(int maneuverFaces, int mobilityFaces)
        {
            return mobilityFaces > maneuverFaces ? TentacleEscapeMethod.Mobility : TentacleEscapeMethod.CombatManeuver;
        }
    }
}
