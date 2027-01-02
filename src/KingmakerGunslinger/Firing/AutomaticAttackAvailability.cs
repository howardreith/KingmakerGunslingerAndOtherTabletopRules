using System;
using System.Runtime.CompilerServices;
using System.Threading;
using Harmony12;
using Kingmaker.Controllers.Brain;
using Kingmaker.Controllers.Brain.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;
using UnityEngine;

namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// Kingmaker adapter for <see cref="AutomaticAttackPolicy"/>: the native brain asks every action whether it is
    /// available (BlueprintAiAction.IsAvailable, before scoring and before any command is built). The native attack
    /// action answers no for a character whose attack order would be refused whole, so the brain never constructs it.
    /// A qualified shooter can run out of supplies without changing equipment. Check actual
    /// feasibility while preserving the existing other-attack and dual-item paths.
    /// </summary>
    [HarmonyPatch(typeof(BlueprintAiAction), "IsAvailable", new[] { typeof(DecisionContext) })]
    internal static class AutomaticAttackAvailability
    {
        private sealed class Answer
        {
            internal bool Known, Unavailable, ClassGrit, HandsEnabled;
            internal ItemEntity Primary, Secondary;
            internal int Limbs;
            internal double Evaluated;
        }

        // The native attack action is not a public type.
        private static readonly Type AttackAction = typeof(BlueprintAiAction).Assembly
            .GetType("Kingmaker.Controllers.Brain.Blueprints.BlueprintAiAttack", true);
        private static readonly ConditionalWeakTable<UnitEntityData, Answer> Answers =
            new ConditionalWeakTable<UnitEntityData, Answer>();
        private static long _evaluations, _withheld, _changes;

        /// <summary>Times the full decision was computed (not the remembered answer).</summary>
        internal static long Evaluations { get { return Interlocked.Read(ref _evaluations); } }
        /// <summary>Times the brain was told the attack action is unavailable.</summary>
        internal static long Withheld { get { return Interlocked.Read(ref _withheld); } }
        /// <summary>Reported changes of answer (each writes one log line).</summary>
        internal static long Changes { get { return Interlocked.Read(ref _changes); } }

        private static void Postfix(BlueprintAiAction __instance, DecisionContext context, ref bool __result)
        {
            if (!__result || context == null || !AttackAction.IsInstanceOfType(__instance)) return;
            try
            {
                if (Unavailable(context.Unit) || Deeds.DeadeyeIntentRuntime.HoldsAutomaticAttack(context.Unit))
                {
                    Interlocked.Increment(ref _withheld);
                    __result = false;
                }
            }
            catch (Exception exception)
            {
                // The construction and attack-list refusals still stand behind this question.
                ModContext mod;
                if (ModContext.TryGet(out mod))
                    mod.Logger.Failure("firearms", "automatic-attack.availability-failed",
                        "The automatic attack's availability could not be decided; the attack is refused when it is built.",
                        exception);
            }
        }

        internal static bool Unavailable(UnitEntityData unit)
        {
            if (unit == null || unit.Descriptor == null || unit.Body == null || !unit.IsPlayerFaction) return false;
            // Without a held firearm the rule does not apply and nothing is remembered.
            if (FirearmUseEligibility.HeldFirearm(unit) == null) return false;
            bool preview = NativeFirearmAttackOrder.SimulatingInput;
            Answer answer = preview ? new Answer() : Answers.GetOrCreateValue(unit);
            string diagnostic = null;
            // Firing authority (class grit or the Gun Chemist grant); a respec that removes it is seen at once.
            bool classGrit = FirearmUseEligibility.HasFiringAuthority(unit.Descriptor);
            ItemEntity primary = unit.Body.PrimaryHand == null ? null : unit.Body.PrimaryHand.MaybeItem;
            ItemEntity secondary = unit.Body.SecondaryHand == null ? null : unit.Body.SecondaryHand.MaybeItem;
            int limbs = unit.Body.AdditionalLimbs == null ? 0 : unit.Body.AdditionalLimbs.Count;
            bool hands = unit.Body.HandsAreEnabled;
            // Only class refusals on a single item are stable across questions. The same
            // qualified wielder can fire, run dry, and receive supplies without swapping items.
            bool dual = ExactEquippedFirearmResolver.IsDualEarlyPistols(unit.Descriptor);
            bool changed = dual || classGrit || answer.ClassGrit != classGrit || !ReferenceEquals(answer.Primary, primary) ||
                !ReferenceEquals(answer.Secondary, secondary) || answer.Limbs != limbs || answer.HandsEnabled != hands;
            double now = Time.realtimeSinceStartup;
            if (!AutomaticAttackPolicy.MustReevaluate(answer.Known, changed, now, answer.Evaluated)) return answer.Unavailable;

            Interlocked.Increment(ref _evaluations);
            string reason;
            bool unavailable = FirearmUseEligibility.RefusesOrder(unit, out reason, out bool roundLimit);
            if (unavailable)
            {
                diagnostic = reason;
                reason = FirearmAttackPreview.T(AutomaticAttackPolicy.OrderRefusal(classGrit,
                    classGrit && !roundLimit));
            }
            else if (dual) unavailable = !DualFirearmAttackRuntime.MayConstructAttack(unit, null, out reason, out roundLimit);
            ExactEquippedFirearmContext single;
            string ignored;
            if (!unavailable && !dual && classGrit &&
                ExactEquippedFirearmResolver.TryResolve(unit.Descriptor, out single, out ignored))
            {
                var disposition = EmptyFirearmAttackCommandPatch.SingleDecision(unit, single, false);
                unavailable = !AutomaticAttackPolicy.SuppliesCommand(disposition);
                if (unavailable)
                {
                    diagnostic = disposition.ToString();
                    reason = single.Firearm.ItemDisplayName + ": " +
                        FirearmAttackPreview.T(AutomaticAttackPolicy.Refusal(disposition));
                }
            }
            bool report = AutomaticAttackPolicy.ReportsChange(answer.Known, answer.Unavailable, unavailable);
            answer.Known = true;
            answer.Unavailable = unavailable;
            answer.ClassGrit = classGrit;
            answer.Primary = primary;
            answer.Secondary = secondary;
            answer.Limbs = limbs;
            answer.HandsEnabled = hands;
            answer.Evaluated = now;
            if (report && !preview)
            {
                Interlocked.Increment(ref _changes);
                ModContext mod;
                if (ModContext.TryGet(out mod))
                    mod.Logger.Info("firearms", "automatic-attack." + (unavailable ? "unavailable" : "available"),
                        "unit=" + unit.CharacterName + ";classGrit=" + classGrit + ";" +
                        (unavailable ? "code=" + diagnostic + ";" + reason : "the attack action is available again"));
                // The player is told once per change why the character stands idle (the usual warning interval applies).
                if (unavailable) FirearmUseEligibility.Refused(unit, "automatic-attack", reason, false, roundLimit);
            }
            return unavailable;
        }
    }
}
