using System;
using System.Linq;

namespace KingmakerGunslinger.UrbanBarbarian
{
    internal enum UrbanCotwSurface
    {
        Absent,
        Supported,
        Unknown,
        Ambiguous
    }

    internal sealed class UrbanCotwCompatibilityDecision
    {
        internal UrbanCotwCompatibilityDecision(UrbanCotwSurface surface,
            bool coreAvailable, bool interoperabilityQualified, string diagnostic)
        {
            Surface = surface;
            CoreAvailable = coreAvailable;
            InteroperabilityQualified = interoperabilityQualified;
            Diagnostic = diagnostic;
        }

        internal UrbanCotwSurface Surface { get; private set; }
        internal bool CoreAvailable { get; private set; }
        internal bool InteroperabilityQualified { get; private set; }
        internal string Diagnostic { get; private set; }

        internal string CoreStatus
        { get { return "Available  native Barbarian feature; Call of the Wild is optional"; } }

        internal string InteroperabilityStatus
        {
            get
            {
                if (Surface == UrbanCotwSurface.Absent)
                    return "Call of the Wild is optional for Urban Barbarian.";
                return InteroperabilityQualified ?
                    "Urban Barbarian works with Call of the Wild’s rage abilities." :
                    "Urban Barbarian is available. Compatibility with this build of Call of the Wild hasn’t been verified.";
            }
        }
    }

    internal static class UrbanCotwCompatibilityPolicy
    {
        internal static UrbanCotwCompatibilityDecision Evaluate(
            UrbanCotwSurface surface, bool exactNativeLifecycleRetained,
            bool markerRetained, bool duplicateBehavior,
            string failedStructuralCheck = "unspecified-structural-check")
        {
            if (surface == UrbanCotwSurface.Absent)
                return new UrbanCotwCompatibilityDecision(surface, true, false,
                    "Call of the Wild absent; interoperability not applicable.");
            bool qualified = surface == UrbanCotwSurface.Supported &&
                exactNativeLifecycleRetained && markerRetained && !duplicateBehavior;
            string diagnostic = qualified ?
                "Finalized native Rage lifecycle and marker are retained; no adapter required." :
                "Compatibility with this build of Call of the Wild is not verified. Check '" +
                    failedStructuralCheck +
                    "' did not pass; Urban core remains available.";
            return new UrbanCotwCompatibilityDecision(surface, true, qualified,
                diagnostic);
        }
    }

    /// <summary>
    /// What a rebuilt Call of the Wild left on the finished native Rage and our copy of it. Everything here is read; none
    /// of it is changed.
    /// </summary>
    internal sealed class UrbanRageGraph
    {
        internal string[] NativeTypes = new string[0], UrbanTypes = new string[0];

        /// <summary>
        /// Steps that give a buff, as "what they ask>buff": facts of the raging character ("!" when it must lack one),
        /// "caster-only" and "once" (not while the buff is already there). A different way of giving it is added in
        /// parentheses. The first list is for the start of Rage and the second for each round of it.
        /// </summary>
        internal string[] NativePowers = new string[0], NativeRoundPowers = new string[0];

        /// <summary>The buffs that ending Rage takes away again.</summary>
        internal string[] NativeEndings = new string[0];

        /// <summary>Buffs named by any step that is neither of these, as "list:action>buff".</summary>
        internal string[] Strays = new string[0];

        /// <summary>What each of Call of the Wild's entries lets count as Rage, or why it is not the library's own fact.</summary>
        internal string[] Routes = new string[0];

        /// <summary>Why the code that reads those entries is not the reviewed one, or null.</summary>
        internal string RoutingProblem;

        /// <summary>Our copy runs the very same action objects in the same order.</summary>
        internal bool SameActions;
        internal long NativeDescriptor, UrbanDescriptor;
    }

    /// <summary>
    /// The reviewed Rage layout, as the finished game has it with the reference Call of the Wild, which rewrites the game's
    /// own steps so that a rage can be shared with allies.
    /// </summary>
    internal static class UrbanRageGraphPolicy
    {
        internal const string RouteType = "CallOfTheWild.NewMechanics.FeatureReplacement";
        internal const string ActionsType = "Kingmaker.UnitLogic.Mechanics.Components.AddFactContextActions";
        internal const string DescriptorType = "Kingmaker.Blueprints.Classes.Spells.SpellDescriptorComponent";
        internal const string ScoreType = "KingmakerGunslinger.UrbanBarbarian.ControlledRageAbilityScoreBonus";

        internal const string EndingType = "CallOfTheWild.NewMechanics.ContextActionRemoveBuffFromCaster";

        /// <summary>SpellDescriptor.TemporaryHP, which the finished Rage carries.</summary>
        internal const long RageDescriptor = 0x4000000000L;

        internal static readonly string[] NativeTypes =
        {
            "Kingmaker.Designers.Mechanics.Buffs.TemporaryHitPointsPerLevel",
            "Kingmaker.Designers.Mechanics.Buffs.BuffParticleEffectPlay",
            ActionsType,
            "Kingmaker.UnitLogic.Mechanics.Components.ContextRankConfig",
            "Kingmaker.UnitLogic.FactLogic.AddContextStatBonus",
            "Kingmaker.UnitLogic.FactLogic.AddContextStatBonus",
            "Kingmaker.UnitLogic.Mechanics.Components.ContextCalculateSharedValue",
            "Kingmaker.UnitLogic.Buffs.Components.WeaponAttackTypeDamageBonus",
            "Kingmaker.UnitLogic.FactLogic.ForbidSpellCasting",
            DescriptorType,
            "Kingmaker.Designers.Mechanics.Facts.WeaponGroupDamageBonus",
            "Kingmaker.Designers.Mechanics.Facts.AttackTypeAttackBonus"
        };

        internal static readonly string[] UrbanTypes =
        {
            "Kingmaker.Designers.Mechanics.Buffs.BuffParticleEffectPlay",
            ActionsType,
            "Kingmaker.UnitLogic.Mechanics.Components.ContextRankConfig",
            "Kingmaker.UnitLogic.Mechanics.Components.ContextCalculateSharedValue",
            "Kingmaker.UnitLogic.FactLogic.ForbidSpellCasting",
            DescriptorType,
            ScoreType
        };

        /// <summary>The game's own rage powers: what a step asks, and the buff Rage then gives.</summary>
        internal static readonly string[] NativePowers =
        {
            "c52e4fdad5df5d047b7ab077a9907937+caster-only+once>a8a733d2605c66548b652f312ea4dbf3", // Reckless Stance
            "c52e4fdad5df5d047b7ab077a9907937+4b3fb3c9473a00f4fa526f4bd3fc8b7a+caster-only+once>9a8a16f5734eec7439c5c77000316742", // Inspire Ferocity
            "25954b1652bebc2409f9cb9d5728bceb+once>a67b51a8074ae47438280be0a87b01b6", // Animal Fury
            "7df32d4e9bd2cdc48b0f69b03a57754a+once>7e4ff6b5cafd256469292b8568dc49cb", // Swift Foot
            "c6ceaa9bb284fae4c908658a05aa5f4d+once>21ff8159995fe194b81d89b1c83f33a3", // Internal Fortitude
            "16649b2e80602eb48bbeaad77f9f365f+caster-only+once>c6271b3183c48d54b8defd272bea0665", // Lethal Stance
            "d99dfc9238a8a6646b32be09057c1729+!602d2684add008b4ba748af95c3f8b2e+once>2a6c90325aab9a841ab3c86f046b54f5", // Lesser Beast Totem
            "c085888db293f2741b881cc989a2ab14+once>ec7db4946877f73439c4ee661f645452", // Beast Totem
            "602d2684add008b4ba748af95c3f8b2e+once>80ab616e15509f341bc4b42c2c480499", // Greater Beast Totem
            "2f59c85adec695b418a66242f2ba08b8+once>7f043b6980cdcbe42b52f0837a0e7361", // Fearless Rage
            "fd0fb6aef4000a443bdc45363410e377+caster-only+once>3858dd3e9a94f0b41abdc58387d68ccf", // Guarded Stance
            // Call of the Wild's Lesser Atavism Totem gives Animal Fury's bite to someone without that power.
            "!25954b1652bebc2409f9cb9d5728bceb+ecbb5b8b2c354ee89949f8f163982ef7+once>a67b51a8074ae47438280be0a87b01b6(not-dispelable)"
        };

        internal static readonly string[] NativeEndings =
        {
            "a8a733d2605c66548b652f312ea4dbf3", "9a8a16f5734eec7439c5c77000316742",
            "c6271b3183c48d54b8defd272bea0665", "3858dd3e9a94f0b41abdc58387d68ccf"
        };

        /// <summary>
        /// Call of the Wild lets Bloodrage and its Urban Bloodrager's three rages count as Rage, in this order.
        /// </summary>
        internal static readonly string[] Routes =
        {
            "30e6b21b6baa49669b33adf46806fdfa", "0ffae7df4361457794a5b382ef7ce32c",
            "11f9497d3a414ee1b4af910e1c285952", "fbc46d182c1e4e44befd24799c87b96e"
        };

        /// <summary>
        /// The first check that does not pass, or null. Call of the Wild may add powers of its own to the native steps;
        /// those are not judged here.
        /// </summary>
        internal static string FailedCheck(UrbanRageGraph graph)
        {
            if (graph == null) return "rage-graph-missing";
            if (!graph.NativeTypes.Take(NativeTypes.Length).SequenceEqual(NativeTypes)) return "native-rage-components";
            if (!graph.NativeTypes.Skip(NativeTypes.Length).SequenceEqual(Routes.Select(value => RouteType)))
                return "finalized-native-rage-tail";
            if (!graph.Routes.SequenceEqual(Routes)) return "cotw-rage-routes=" + string.Join(",", graph.Routes);
            if (graph.RoutingProblem != null) return "cotw-rage-routing=" + graph.RoutingProblem;
            string[] kept = NativePowers.Select(Buff).ToArray();
            string missing = Missing(graph.NativePowers, NativePowers, kept) ?? Missing(graph.NativeRoundPowers, NativePowers, kept) ??
                Missing(graph.NativeEndings, NativeEndings, kept);
            if (missing != null) return "native-rage-action=" + missing;
            string stray = graph.Strays.FirstOrDefault(value => kept.Contains(Buff(value)));
            if (stray != null) return "native-rage-conflict=" + stray;
            if ((graph.NativeDescriptor & RageDescriptor) == 0) return "native-rage-descriptor=" + graph.NativeDescriptor;
            if (graph.UrbanTypes.Any(value => value.StartsWith("CallOfTheWild.", StringComparison.Ordinal)))
                return "duplicate-cotw-behavior";
            if (!graph.UrbanTypes.SequenceEqual(UrbanTypes)) return "urban-rage-components";
            if (!graph.SameActions) return "urban-rage-actions";
            return graph.UrbanDescriptor == graph.NativeDescriptor ? null : "urban-rage-descriptor=" + graph.UrbanDescriptor;
        }

        /// <summary>
        /// The first step that is wrong among those that concern the buffs of the game's own rage powers: absent, repeated,
        /// asking or giving otherwise, or out of order. Steps for any other buff are not looked at.
        /// </summary>
        private static string Missing(string[] actual, string[] expected, string[] kept)
        {
            string[] found = actual.Where(value => kept.Contains(Buff(value))).ToArray();
            return found.SequenceEqual(expected) ? null : found.FirstOrDefault(value => !expected.Contains(value)) ??
                expected.FirstOrDefault(value => found.Count(other => other == value) != 1) ?? "order";
        }

        /// <summary>The GUID a step is about, without how it is given or that its object is not the library's own.</summary>
        private static string Buff(string step)
        {
            string buff = step.Substring(step.IndexOf('>') + 1);
            return buff.Length > 32 ? buff.Substring(0, 32) : buff;
        }
    }

    internal static class UrbanCotwCompatibilityStatusRegistry
    {
        private static readonly object Sync = new object();
        private static UrbanCotwCompatibilityDecision _current =
            UrbanCotwCompatibilityPolicy.Evaluate(UrbanCotwSurface.Absent,
                true, true, false);

        internal static UrbanCotwCompatibilityDecision Current
        { get { lock (Sync) return _current; } }

        internal static void Update(UrbanCotwCompatibilityDecision decision)
        {
            if (decision == null) return;
            lock (Sync) _current = decision;
        }
    }
}
