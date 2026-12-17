using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// Repair R3 UI-05/UI-06: tooltip rows for the owned trample and overrun
    /// actions. Both are cloned from the native overrun ability, whose
    /// Duration/Saving Throw strings ("Trample" and the maneuver description)
    /// were inherited verbatim. The native tooltip omits a row whose text is
    /// empty and prints "&lt;null&gt;" for a missing string, so inapplicable rows
    /// are the empty string. Action cost is not a duration, and an overrun's
    /// combat maneuver check is not a saving throw.
    /// </summary>
    internal static class SummonActionTooltipPolicy
    {
        internal static string AstralSpellDescription(string suffix)
        {
            const string prefix = "At will, the astral deva can ";
            const string level = " Caster level 13.";
            switch (suffix)
            {
                case "Aid": return prefix + "give an ally 1d8+10 temporary hit points and a +1 morale bonus on attack rolls and saves against fear." + level;
                case "DispelMagic": return prefix + "try to end one ongoing spell on a creature with a caster level check." + level;
                case "HolyAura": return prefix + "give allies a +4 deflection bonus to AC, a +4 resistance bonus on saves and spell resistance 25 against evil spells and spells cast by evil creatures. Evil creatures that strike a warded ally in melee risk blindness (Fortitude negates)." + level;
                case "HolyWord": return prefix + "speak a holy word. Non-good creatures in the area, including allies, can be deafened, blinded, paralyzed or killed depending on their Hit Dice. A Will save can lessen the effects. Spell resistance applies." + level;
                case "Invisibility": return prefix + "turn invisible. Attacking ends the spell. The deva can cast this spell only on itself." + level;
                case "RemoveCurse": return prefix + "attempt a caster level check against each curse affecting a creature. Success ends that curse." + level;
                case "RemoveDisease": return prefix + "attempt a caster level check against each disease affecting a creature. Success cures that disease." + level;
                case "RemoveFear": return prefix + "suppress fear in allies and grant a +4 morale bonus on saves against fear." + level;
                default: return prefix + "cast this spell." + level;
            }
        }

        internal static string LimitedSpellDescription(string title)
        {
            switch (title)
            {
                case "Call Lightning": return "Call down a bolt of lightning. Each later bolt costs a standard action and uses a remaining bolt. A Reflex save halves the electricity damage.";
                case "Chain Lightning": return "Strike one enemy with lightning that arcs to nearby enemies. Each target takes 15d6 electricity damage. A Reflex save halves the damage. Spell resistance applies.";
                case "Heal": return "Restore 130 hit points to a living creature and cure many conditions. Against undead, the spell deals positive energy damage instead (Will half).";
                case "Blade Barrier": return "Create a wall of whirling blades. Creatures passing through it, including allies, take 13d6 damage. A Reflex save halves the damage.";
                case "Cure Light Wounds": return "Restore 1d8+5 hit points to a living creature or deal that much positive energy damage to an undead creature (Will half).";
                case "See Invisibility": return "The deva can see invisible creatures as though they were visible.";
                case "Charm Person": return "Charm one humanoid for up to 7 hours without spending a bard spell slot. A Will save negates the effect and spell resistance applies. The charm ends if the lillend disappears or if she or an apparent ally threatens the target.";
                case "Fear": return "Frighten creatures in a cone. A successful Will save leaves them shaken instead. Spell resistance applies.";
                case "Cause Fear": return "Frighten one living creature with 5 or fewer Hit Dice for 1d4 rounds. A successful Will save leaves it shaken for 1 round. Spell resistance applies.";
                case "Stinking Cloud": return "Fill an area with noxious fumes. Living creatures in the cloud, including allies, must succeed at a Fortitude save or become nauseated.";
                default: return title + ".";
            }
        }

        internal static string PixieTraits(bool hasDance)
        {
            return "The pixie has DR 10/cold iron and spell resistance 15. It carries 16 sleep arrows. A hit deals no damage but puts the target to sleep unless it succeeds at a DC 15 Will save." +
                (hasDance ? " It can also cast Irresistible Dance once per summoning." : "");
        }

        internal static string ProtectiveAura(bool recipient, bool control)
        {
            if (recipient)
                return "While within 20 feet of the deva, you gain a +4 deflection bonus to AC and a +4 resistance bonus on saves against evil creatures. Spells and spell-like abilities of 3rd level or lower cast from outside the aura cannot affect you." +
                    (control ? " Evil creatures cannot charm, dominate or otherwise take control of you. Existing control continues." : "");
            return "All creatures within 20 feet, even enemies, gain a +4 deflection bonus to AC and a +4 resistance bonus on saves against evil creatures. Spells and spell-like abilities of 3rd level or lower cast from outside the aura cannot affect those inside." +
                (control ? " Those inside are also protected against new mental control by evil creatures. Existing control continues." : "");
        }

        /// <summary>Both actions are instantaneous movements: no Duration row.</summary>
        internal const string InstantaneousDuration = "";

        /// <summary>Overrun resolves by a combat maneuver check: no save row.</summary>
        internal const string OverrunSavingThrow = "";

        /// <summary>
        /// The implemented trample contract: a target that can make a legal
        /// attack of opportunity makes it instead of saving; otherwise Reflex
        /// halves. Stampede raises the DC by 2 only while it is active.
        /// </summary>
        internal static string TrampleSavingThrow(int dc, bool stampede)
        {
            if (dc <= 0) throw new ArgumentOutOfRangeException("dc");
            return "Reflex DC " + dc + " half" +
                (stampede ? " (DC " + (dc + 2) + " during Stampede)" : "") +
                "; none for a target that makes its attack of opportunity instead";
        }

        /// <summary>
        /// VIS-03: the exact owned movement actions (nine Tramples and the
        /// Brachiosaurus Overrun). They target a point with
        /// <c>AbilityRange.DoubleMove</c>, which has no native range string, so
        /// the native target row fell back to its custom-range wording around
        /// <c>GetRange()</c>, which is 0 ft for DoubleMove ("within 0 ft.
        /// feet"). With no spell component their school is None, which the
        /// native fact header prints as "None".
        /// </summary>
        internal static readonly ReadOnlyCollection<string> MovementTargetAbilityGuids =
            new ReadOnlyCollection<string>(new[]
            {
                "e58bb2d887ad435eaaa220c1c4528211", // Aurochs Trample
                "48d90c0f49c54e84a463b006e507e322", // Bison Trample
                "0f12c70e9b264ae484fb720d0c6845aa", // Woolly Rhinoceros Trample
                "e4421da48c564c4f8553c4538a5ae0c4", // Giant Stag Beetle Trample
                "20c83d35a8234c9fb35e8f174d19e6ba", // Triceratops Trample
                "309ec3dedcf04c15b3011933f5eafef4", // Brachiosaurus Trample
                "a7c34e1d9b5f4a02ae6d8c71f3b02594", // Elephant Trample
                "a1f52aace5124004b76e2351c7023566", // Mastodon Trample
                "c55343b590f54f0ea18fd258c92dfcd5", // Gorgon Trample
                "b41f7d2a6c8e40539af1c2d5e7b30486", // Brachiosaurus Overrun
            });

        private static readonly HashSet<string> MovementTargets =
            new HashSet<string>(MovementTargetAbilityGuids, StringComparer.Ordinal);

        /// <summary>
        /// The native DoubleMove legality distance is
        /// <c>CombatSpeedMps * 6</c>, and <c>Speed.Mps</c> is the speed in
        /// metres divided by three: twice the creature's current speed (plus
        /// the native body radii). The wording states that without a number,
        /// because the target row is built from the blueprint, not the unit.
        /// </summary>
        internal const string MovementTargetRange = "within twice this creature's speed";

        /// <summary>
        /// Only an exact owned movement action that still targets a point at
        /// DoubleMove range is presented this way; anything else, including
        /// the native overrun it was cloned from, keeps its native text.
        /// </summary>
        internal static bool PresentsMovementTarget(string assetGuid, bool doubleMoveRange,
            bool canTargetPoint)
        {
            return assetGuid != null && doubleMoveRange && canTargetPoint &&
                MovementTargets.Contains(assetGuid);
        }

        /// <summary>
        /// The native target row with its own localized "Target point" prefix
        /// and line ending, and the movement range instead of "0 ft. feet".
        /// </summary>
        internal static string MovementTarget(string targetPoint, string range)
        {
            if (string.IsNullOrEmpty(targetPoint)) throw new ArgumentException("targetPoint");
            if (string.IsNullOrEmpty(range)) throw new ArgumentException("range");
            return targetPoint + " " + range + ".\n";
        }
    }
}
