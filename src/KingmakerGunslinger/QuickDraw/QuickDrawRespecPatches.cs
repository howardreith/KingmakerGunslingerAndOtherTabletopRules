using System;
using System.Linq;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Mechanics;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.QuickDraw
{
    /// <summary>
    /// A saved holder of the project's fallback Quick Draw is granted the provider's Quick Draw fact by the fallback
    /// (provider equivalence). The native respec (Player.RespecCompanion) carries over every feature that has no
    /// progression, class, race or item source and is not a class feature, which includes a fact granted by another
    /// feature; that granted copy would then outlive the fallback in a rebuild that does not take Quick Draw. While a respec
    /// of such a holder prepares its carry-over, the granted provider fact is not carried; a rebuild that takes either
    /// Quick Draw again is granted it afresh. Nothing else the respec carries is touched.
    /// </summary>
    internal static class QuickDrawRespecCarryOver
    {
        /// <summary>
        /// The carry-over being prepared: the provider fact not to carry, the respecced unit's identity (the rebuilt unit
        /// shares it), the old descriptor (never the target) and the frame the respec started in. The native respec adds
        /// every carried fact synchronously in that call, so the scope applies only within that frame: if the respec exits
        /// with an exception, no later grant is affected.
        /// </summary>
        private sealed class Scope
        {
            internal BlueprintUnitFact Provider;
            internal string UniqueId;
            internal UnitDescriptor Old;
            internal int Frame;
        }

        [ThreadStatic] private static Scope _scope;

        internal static void Begin(UnitEntityData unit)
        {
            _scope = HoldsGrantedProvider(unit) ? new Scope { Provider = QuickDrawRuntime.Provider, UniqueId = unit.UniqueId,
                Old = unit.Descriptor, Frame = UnityEngine.Time.frameCount } : null;
        }

        internal static void End() { _scope = null; }

        /// <summary>
        /// Whether this grant is the migrated character's carried-over provider copy: the provider fact, added during the
        /// respec's own frame to the rebuilt unit (same identity, a different descriptor than the old one).
        /// </summary>
        internal static bool Skips(UnitDescriptor target, BlueprintUnitFact fact)
        {
            Scope scope = _scope;
            if (scope == null || fact == null || !ReferenceEquals(fact, scope.Provider)) return false;
            if (scope.Frame != UnityEngine.Time.frameCount) { _scope = null; return false; }
            if (target == null || ReferenceEquals(target, scope.Old) || target.Unit == null ||
                !string.Equals(target.Unit.UniqueId, scope.UniqueId, StringComparison.Ordinal)) return false;
            // Only the respec's own carry-over: the native respec must still be running on this call stack. An exception
            // that unwound it ends the scope, so a later grant, even to the replacement unit in the same frame, is kept.
            if (!InsideRespec()) { _scope = null; return false; }
            return true;
        }

        private static bool InsideRespec()
        {
            var trace = new System.Diagnostics.StackTrace(false);
            for (int i = 0; i < trace.FrameCount; i++)
            {
                System.Reflection.MethodBase method = trace.GetFrame(i).GetMethod();
                if (method != null && method.Name != null && method.Name.IndexOf("RespecCompanion", StringComparison.Ordinal) >= 0)
                    return true;
            }
            return false;
        }

        internal static bool HoldsGrantedProvider(UnitEntityData unit)
        {
            var fallback = QuickDrawRuntime.Fallback;
            var provider = QuickDrawRuntime.Provider;
            return unit != null && unit.Descriptor != null && fallback != null && provider != null &&
                !ReferenceEquals(fallback, provider) && unit.Descriptor.HasFact(fallback) && unit.Descriptor.HasFact(provider);
        }

        internal static void Log(string eventName, string detail)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Info("quick-draw", eventName, detail);
        }
    }

    [HarmonyPatch(typeof(Player), "RespecCompanion")]
    internal static class QuickDrawRespecScopePatch
    {
        private static void Prefix(UnitEntityData unit)
        {
            try { QuickDrawRespecCarryOver.Begin(unit); }
            catch (Exception) { QuickDrawRespecCarryOver.End(); }
        }

        private static void Postfix() { QuickDrawRespecCarryOver.End(); }
    }

    // UnitHelper has a generic AddFact<TFact> with the same parameters; the attribute form would be ambiguous (and an
    // ambiguous match fails the whole patch installation), so the exact non-generic method is selected here.
    [HarmonyPatch]
    internal static class QuickDrawRespecRestorePatch
    {
        private static System.Reflection.MethodBase TargetMethod()
        {
            System.Reflection.MethodInfo target = typeof(UnitHelper).GetMethods(System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.Static)
                .SingleOrDefault(m => m.Name == "AddFact" && !m.IsGenericMethodDefinition &&
                    m.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(UnitDescriptor),
                        typeof(BlueprintUnitFact), typeof(MechanicsContext), typeof(Kingmaker.Blueprints.Classes.Selection.FeatureParam) }));
            if (target == null) throw new MissingMethodException("UnitHelper.AddFact (non-generic) was unavailable.");
            return target;
        }

        private static bool Prefix(UnitDescriptor __0, BlueprintUnitFact __1, ref Kingmaker.Blueprints.Facts.Fact __result)
        {
            if (!QuickDrawRespecCarryOver.Skips(__0, __1)) return true;
            __result = null;
            QuickDrawRespecCarryOver.Log("quick-draw.respec-carry-over-skipped", "fact=" + __1.name + ";unit=" + __0.CharacterName);
            return false;
        }
    }
}
