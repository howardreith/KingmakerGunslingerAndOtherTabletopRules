using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Compatibility;

namespace KingmakerGunslinger.UrbanBarbarian
{
    internal static class UrbanCotwCompatibilityRuntime
    {
        internal static void Reconcile(LibraryScriptableObject library, BlueprintBuff nativeRage,
            BlueprintBuff urbanRage)
        {
            ModContext current;
            OptionalProvider.WhenStarted(ModContext.TryGet(out current) ? current.ModEntry : null, ProviderBuild.CallOfTheWild,
                provider => Reconcile(provider, library, nativeRage, urbanRage));
        }

        private static void Reconcile(LiveProvider provider, LibraryScriptableObject library, BlueprintBuff nativeRage,
            BlueprintBuff urbanRage)
        {
            UrbanCotwCompatibilityDecision decision;
            string build = provider.Build == null ? null : provider.Build.ToString();
            try
            {
                if (provider.State == LiveProviderState.Absent || provider.State == LiveProviderState.Disabled)
                    decision = UrbanCotwCompatibilityPolicy.Evaluate(
                        UrbanCotwSurface.Absent, true, true, false);
                else if (!provider.IsReady)
                    decision = UrbanCotwCompatibilityPolicy.Evaluate(
                        provider.State == LiveProviderState.Ambiguous ? UrbanCotwSurface.Ambiguous : UrbanCotwSurface.Unknown,
                        false, false, false, "cotw-" + provider.Problem);
                else
                    decision = EvaluatePresent(library, provider.Assembly, nativeRage, urbanRage);
            }
            catch (Exception exception)
            {
                decision = UrbanCotwCompatibilityPolicy.Evaluate(
                    UrbanCotwSurface.Unknown, false, false, false,
                    "runtime-inspection-exception=" +
                    exception.GetType().FullName);
            }
            UrbanCotwCompatibilityStatusRegistry.Update(decision);
            ModContext context;
            if (ModContext.TryGet(out context))
            {
                string message = decision.Diagnostic + (build == null ? string.Empty : " cotw=" + build);
                if (decision.Surface == UrbanCotwSurface.Absent || decision.InteroperabilityQualified)
                    context.Logger.Info("urban-barbarian", "cotw.status", message);
                else context.Logger.Warning("urban-barbarian", "cotw.status", message);
            }
        }

        private static UrbanCotwCompatibilityDecision EvaluatePresent(
            LibraryScriptableObject library, Assembly cotw, BlueprintBuff nativeRage, BlueprintBuff urbanRage)
        {
            ProviderBuild build = ProviderBuild.Of(cotw);
            if (build.ModuleVersionId != ProviderBuild.CallOfTheWildModuleVersionId ||
                build.Sha256 != ProviderBuild.CallOfTheWildSha256)
            {
                // Another build of Call of the Wild says nothing yet about Rage, so look at Rage itself.
                string failed = UrbanRageGraphPolicy.FailedCheck(Read(library, cotw, nativeRage, urbanRage));
                return UrbanCotwCompatibilityPolicy.Evaluate(failed == null ? UrbanCotwSurface.Supported :
                    UrbanCotwSurface.Unknown, failed == null, failed == null, false, failed);
            }

            string[] nativeTypes = Types(nativeRage);
            string[] urbanTypes = Types(urbanRage);
            bool nativeLifecycle = nativeTypes.Length == 16 &&
                nativeTypes.Skip(12).All(value => string.Equals(value,
                    "CallOfTheWild.NewMechanics.FeatureReplacement",
                    StringComparison.Ordinal));
            bool marker = urbanTypes.Count(value => string.Equals(value,
                    "Kingmaker.UnitLogic.Mechanics.Components.AddFactContextActions",
                    StringComparison.Ordinal)) == 1 &&
                urbanTypes.Count(value => string.Equals(value,
                    "Kingmaker.Blueprints.Classes.Spells.SpellDescriptorComponent",
                    StringComparison.Ordinal)) == 1;
            bool duplicate = urbanTypes.Any(value => value.StartsWith(
                "CallOfTheWild.", StringComparison.Ordinal));
            string routing = RoutingProblem(cotw);
            return UrbanCotwCompatibilityPolicy.Evaluate(
                nativeLifecycle && marker && !duplicate && routing == null ?
                    UrbanCotwSurface.Supported : UrbanCotwSurface.Unknown,
                nativeLifecycle, marker, duplicate,
                !nativeLifecycle ? "finalized-native-rage-tail" :
                    !marker ? "urban-rage-marker" : duplicate ? "duplicate-cotw-behavior" : "cotw-rage-routing=" + routing);
        }

        private static string[] Types(BlueprintBuff buff)
        {
            return (buff == null || buff.ComponentsArray == null ?
                new BlueprintComponent[0] : buff.ComponentsArray)
                .Select(value => value == null ? "<null>" :
                    value.GetType().FullName).ToArray();
        }

        private static UrbanRageGraph Read(LibraryScriptableObject library, Assembly cotw, BlueprintBuff nativeRage, BlueprintBuff urbanRage)
        {
            AddFactContextActions native = Single<AddFactContextActions>(nativeRage), urban = Single<AddFactContextActions>(urbanRage);
            SpellDescriptorComponent nativeDescriptor = Single<SpellDescriptorComponent>(nativeRage),
                urbanDescriptor = Single<SpellDescriptorComponent>(urbanRage);
            return new UrbanRageGraph
            {
                NativeTypes = Types(nativeRage), UrbanTypes = Types(urbanRage),
                NativePowers = Steps(native == null ? null : native.Activated, value => Power(library, value)),
                NativeRoundPowers = Steps(native == null ? null : native.NewRound, value => Power(library, value)),
                NativeEndings = Steps(native == null ? null : native.Deactivated, value => Ending(library, cotw, value)),
                Strays = native == null ? new string[0] : Strays("start", native.Activated, value => Power(library, value) != null)
                    .Concat(Strays("round", native.NewRound, value => Power(library, value) != null))
                    .Concat(Strays("end", native.Deactivated, value => Ending(library, cotw, value) != null)).ToArray(),
                Routes = (nativeRage == null ? new BlueprintComponent[0] : nativeRage.ComponentsArray ?? new BlueprintComponent[0])
                    .Where(value => value != null && value.GetType().FullName == UrbanRageGraphPolicy.RouteType)
                    .Select(value => Route(library, cotw, value)).ToArray(),
                RoutingProblem = RoutingProblem(cotw),
                SameActions = native != null && urban != null && Actions(native.Activated).SequenceEqual(Actions(urban.Activated)) &&
                    Actions(native.Deactivated).SequenceEqual(Actions(urban.Deactivated)) &&
                    Actions(native.NewRound).SequenceEqual(Actions(urban.NewRound)),
                NativeDescriptor = nativeDescriptor == null ? 0 : (long)nativeDescriptor.Descriptor.Value,
                UrbanDescriptor = urbanDescriptor == null ? 0 : (long)urbanDescriptor.Descriptor.Value
            };
        }

        private static T Single<T>(BlueprintBuff buff) where T : BlueprintComponent
        {
            T[] found = buff == null || buff.ComponentsArray == null ? new T[0] : buff.ComponentsArray.OfType<T>().ToArray();
            return found.Length == 1 ? found[0] : null;
        }

        private static IEnumerable<GameAction> Actions(ActionList list)
        {
            return list == null || list.Actions == null ? new GameAction[0] : list.Actions;
        }

        private static string[] Steps(ActionList list, Func<GameAction, string> read)
        {
            return Actions(list).Select(read).Where(value => value != null).ToArray();
        }

        /// <summary>Every buff that a step of another kind gives, takes away or names, however deep, as "list:action>buff".</summary>
        private static IEnumerable<string> Strays(string list, ActionList steps, Func<GameAction, bool> known)
        {
            return Actions(steps).Where(value => !known(value)).SelectMany(value => Named(value, new HashSet<object>()))
                .Select(value => list + ":" + value);
        }

        /// <summary>The buffs an action or the actions inside it refer to. What a condition asks about changes nothing.</summary>
        private static IEnumerable<string> Named(object value, HashSet<object> seen)
        {
            if (value == null || value is Condition || value is ConditionsChecker || value is BlueprintScriptableObject ||
                !seen.Add(value)) return new string[0];
            var found = new List<string>();
            for (Type type = value.GetType(); type != null && type != typeof(object) && type != typeof(UnityEngine.Object); type = type.BaseType)
                foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (field.FieldType.IsPrimitive || field.FieldType.IsEnum || field.FieldType == typeof(string)) continue;
                    object inner = field.GetValue(value);
                    var many = inner as System.Collections.IEnumerable;
                    foreach (object one in many == null ? new[] { inner } : many.Cast<object>())
                    {
                        var buff = one as BlueprintBuff;
                        if (buff != null) found.Add(value.GetType().Name + ">" + buff.AssetGuid);
                        else if (one is GameAction || one is ActionList) found.AddRange(Named(one, seen));
                    }
                }
            return found;
        }

        /// <summary>What a step asks before it gives one buff, and how it gives it, or null for a step of another kind.</summary>
        private static string Power(LibraryScriptableObject library, GameAction action)
        {
            var step = action as Conditional;
            if (step == null || step.ConditionsChecker == null || step.ConditionsChecker.Conditions == null ||
                step.ConditionsChecker.Operation != Operation.And || Actions(step.IfFalse).Any()) return null;
            GameAction[] given = Actions(step.IfTrue).ToArray();
            var buff = given.Length == 1 ? given[0] as ContextActionApplyBuff : null;
            if (buff == null) return null;
            string[] asked = step.ConditionsChecker.Conditions.Select(value => Asked(library, value, buff.Buff)).ToArray();
            // Call of the Wild adds "not already there" once for every rage that shares these steps; saying it again changes nothing.
            return asked.Length == 0 || asked.Contains(null) ? null :
                string.Join("+", asked.Where(value => value != Once).ToArray()) + (asked.Contains(Once) ? "+" + Once : string.Empty) + ">" +
                Owned(library, buff.Buff) + Applied(buff);
        }

        /// <summary>Nothing for the reviewed way: for as long as Rage lasts, on whoever rages, as part of the rage.</summary>
        private static string Applied(ContextActionApplyBuff step)
        {
            var other = new List<string>();
            if (!step.Permanent) other.Add("timed");
            if (step.UseDurationSeconds) other.Add("seconds");
            if (step.IsFromSpell) other.Add("spell");
            if (step.IsNotDispelable) other.Add("not-dispelable");
            if (step.ToCaster) other.Add("to-caster");
            if (!step.AsChild) other.Add("own-life");
            return other.Count == 0 ? string.Empty : "(" + string.Join(",", other.ToArray()) + ")";
        }

        private const string Once = "once";

        private static string Asked(LibraryScriptableObject library, Condition condition, BlueprintBuff given)
        {
            var held = condition as ContextConditionCasterHasFact;
            if (held != null) return (held.Not ? "!" : string.Empty) + Owned(library, held.Fact);
            var present = condition as ContextConditionHasFact;
            if (present != null) return present.Not && given != null && ReferenceEquals(present.Fact, given) ? Once : null;
            return condition is ContextConditionIsCaster && !condition.Not ? "caster-only" : null;
        }

        /// <summary>The buff an ending step takes away at once, or null for a step of another kind.</summary>
        private static string Ending(LibraryScriptableObject library, Assembly cotw, GameAction action)
        {
            if (action == null || action.GetType().FullName != UrbanRageGraphPolicy.EndingType || action.GetType().Assembly != cotw)
                return null;
            const BindingFlags own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo buff = action.GetType().GetField("Buff", own), delay = action.GetType().GetField("remove_delay_seconds", own);
            return buff == null || delay == null || !0.Equals(delay.GetValue(action)) ? null :
                Owned(library, buff.GetValue(action) as BlueprintBuff);
        }

        private static string Route(LibraryScriptableObject library, Assembly cotw, BlueprintComponent entry)
        {
            FieldInfo field = entry.GetType().GetField("replacement_feature",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return entry.GetType().Assembly != cotw ? "another-assembly" : field == null ? "no-replacement-field" :
                Owned(library, field.GetValue(entry) as BlueprintFact);
        }

        /// <summary>The GUID, marked when the object is not the one a save or another mod would find.</summary>
        private static string Owned(LibraryScriptableObject library, BlueprintScriptableObject blueprint)
        {
            BlueprintScriptableObject known;
            return blueprint == null ? "none" : library != null && blueprint.AssetGuid != null &&
                library.BlueprintsByAssetId.TryGetValue(blueprint.AssetGuid, out known) && ReferenceEquals(known, blueprint) ?
                blueprint.AssetGuid : blueprint.AssetGuid + "-replaced";
        }

        /// <summary>Call of the Wild's own check for those entries must be the reviewed one, and the one in effect.</summary>
        private static string RoutingProblem(Assembly cotw)
        {
            ProviderContract contract = ProviderContract.Of(null, cotw);
            string problem = contract.Problem(ProviderContract.RageRouting) ?? contract.Problem(ProviderContract.RageEnding);
            if (problem != null) return problem;
            ModContext context;
            return ModContext.TryGet(out context) ? EffectiveHook.Problem(context.Harmony,
                typeof(FactCollection).GetMethod("HasFact", new[] { typeof(BlueprintFact) }),
                contract.Reviewed(ProviderContract.RageRouting), false, ProviderBuild.CallOfTheWild) : "hook-unreadable";
        }
    }
}
