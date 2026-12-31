using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Diagnostics;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Grit
{
    /// <summary>
    /// Binds the exact firearm critical and killing-blow clauses to native rule
    /// events. Weak reference-identity contexts make each clause apply at most
    /// once per attack/target without retaining completed combat events.
    /// </summary>
    internal static class FirearmGritRecoveryRuntime
    {
        private static readonly object ContextGate = new object();
        private static readonly ConditionalWeakTable<RuleAttackRoll, AttackRecoveryContext>
            AttackContexts =
                new ConditionalWeakTable<RuleAttackRoll, AttackRecoveryContext>();
        private static readonly GritRecoveryService Service = new GritRecoveryService();

        internal static void AfterAttackRoll(RuleAttackRoll attackRoll)
        {
            if (Deeds.DeadShotRuntime.IsProbe(attackRoll)) return;
            if (attackRoll == null)
                return;

            try
            {
                // Grit comes from firearm shots only; no other attack is remembered.
                if (!FirearmMarkerLookup.ReadFromRuleEvent(attackRoll).IsExactFirearm)
                {
                    FirearmGritRecoveryRuntimeDiagnostics.RecordIgnored(
                        GritRecoveryEventKind.ConfirmedCritical,
                        GritRecoveryStatus.NotQualifyingOutcome);
                    return;
                }
                AttackRecoveryContext context = GetAttackContext(attackRoll);
                if (!context.TryMarkCritical())
                {
                    FirearmGritRecoveryRuntimeDiagnostics.RecordDuplicate(
                        GritRecoveryEventKind.ConfirmedCritical);
                    return;
                }

                EvaluateAndRestore(attackRoll, attackRoll.Target,
                    GritRecoveryEventKind.ConfirmedCritical,
                    attackRoll.IsCriticalConfirmed,
                    attackRoll.Target != null && attackRoll.Target.IsInCombat,
                    attackRoll.Target != null && attackRoll.Target.Descriptor != null &&
                        attackRoll.Target.Descriptor.State != null &&
                        attackRoll.Target.Descriptor.State.IsHelpless,
                    CharacterLevel(attackRoll.Target));
            }
            catch (Exception exception)
            {
                FirearmGritRecoveryRuntimeDiagnostics.RecordFault(
                    GritRecoveryEventKind.ConfirmedCritical, exception);
                LogFault("critical-recovery.failed", exception);
            }
        }

        /// <summary>
        /// The resolve prefix: the target as it stands when this shot lands, before any of its damage (the native ranged
        /// attack applies its weapon damage here, and an armed Up Close and Deadly follows it in the postfix).
        /// </summary>
        internal static void BeforeWeaponResolve(RuleAttackWithWeaponResolve resolve)
        {
            if (resolve == null || resolve.AttackRoll == null) return;
            try
            {
                UnitEntityData target = resolve.Target;
                if (target == null || target.Descriptor == null) return;
                // Without a snapshot the postfix records the hit as not qualifying, which is all it does for other weapons.
                if (!FirearmMarkerLookup.ReadFromRuleEvent(resolve.AttackRoll).IsExactFirearm) return;
                lock (ContextGate)
                {
                    PreHit.Remove(resolve);
                    PreHit.Add(resolve, new PreHitState
                    {
                        Target = target,
                        HitPoints = target.HPLeft,
                        InCombat = target.IsInCombat,
                        ShooterInCombat = resolve.Initiator != null && resolve.Initiator.IsInCombat,
                        Helpless = target.Descriptor.State != null && target.Descriptor.State.IsHelpless,
                        Level = CharacterLevel(target)
                    });
                }
            }
            catch (Exception exception)
            {
                LogFault("killing-blow-snapshot.failed", exception);
            }
        }

        /// <summary>
        /// The resolve postfix, after the weapon damage and any armed Up Close and Deadly packet: a killing blow when this
        /// shot took its target from above 0 hit points to 0 or below, whichever packet crossed. Eligibility (in combat,
        /// not helpless, level) is the target's state before the hit. Awarded at most once per shot and target.
        /// </summary>
        internal static void AfterWeaponResolve(RuleAttackWithWeaponResolve resolve)
        {
            if (resolve == null || resolve.AttackRoll == null) return;

            try
            {
                RuleAttackRoll attackRoll = resolve.AttackRoll;
                UnitEntityData target = resolve.Target;
                RuleDealDamage damage = resolve.Damage;
                PreHitState before;
                lock (ContextGate)
                {
                    if (!PreHit.TryGetValue(resolve, out before)) before = null;
                    else PreHit.Remove(resolve);
                }
                if (target == null || before == null || !ReferenceEquals(before.Target, target) ||
                    !ReferenceEquals(target, attackRoll.Target) ||
                    (damage != null && !ReferenceEquals(damage.AttackRoll, attackRoll)) ||
                    !FirearmMarkerLookup.ReadFromRuleEvent(attackRoll).IsExactFirearm)
                {
                    FirearmGritRecoveryRuntimeDiagnostics.RecordIgnored(
                        GritRecoveryEventKind.KillingBlow,
                        GritRecoveryStatus.NotQualifyingOutcome);
                    return;
                }

                bool killingBlow = GritRecoveryPolicy.ShotCrossedToZero(before.HitPoints, target.HPLeft);
                if (!killingBlow)
                {
                    FirearmGritRecoveryRuntimeDiagnostics.RecordIgnored(
                        GritRecoveryEventKind.KillingBlow,
                        GritRecoveryStatus.NotQualifyingOutcome);
                    return;
                }
                AttackRecoveryContext context = GetAttackContext(attackRoll);
                if (!context.TryMarkKillingBlow(target))
                {
                    FirearmGritRecoveryRuntimeDiagnostics.RecordDuplicate(
                        GritRecoveryEventKind.KillingBlow);
                    return;
                }
                EvaluateAndRestore(attackRoll, target,
                    GritRecoveryEventKind.KillingBlow, true,
                    before.InCombat, before.Helpless, before.Level,
                    "shooterInCombatBefore=" + before.ShooterInCombat + ";hpBefore=" + before.HitPoints + ";hpAfter=" + target.HPLeft + ";hit=" + attackRoll.IsHit,
                    before.ShooterInCombat);
            }
            catch (Exception exception)
            {
                FirearmGritRecoveryRuntimeDiagnostics.RecordFault(
                    GritRecoveryEventKind.KillingBlow, exception);
                LogFault("killing-blow-recovery.failed", exception);
            }
        }

        private static void EvaluateAndRestore(RuleAttackRoll attackRoll,
            UnitEntityData target, GritRecoveryEventKind kind,
            bool qualifyingOutcome, bool targetWasInCombat,
            bool targetWasHelpless, int targetCharacterLevel, string detail = null,
            bool? shooterWasInCombat = null)
        {
            UnitEntityData initiator = attackRoll.Initiator;
            GunslingerClassBlueprintSet blueprints = BlueprintBootstrap.GunslingerClass;
            if (blueprints != null && initiator != null &&
                Deeds.BuffScan.First(initiator.Descriptor.Buffs,
                    blueprints.DeathsShot.ArmedMarker) != null)
            {
                FirearmGritRecoveryRuntimeDiagnostics.RecordIgnored(kind,
                    GritRecoveryStatus.NotQualifyingOutcome);
                return;
            }
            bool exactFirearm = FirearmMarkerLookup.ReadFromRuleEvent(attackRoll)
                .IsExactFirearm;
            int characterLevel = CharacterLevel(initiator);
            // Grit is regained only by an owner of the class grit feature (Gunslinger or Mysterious Stranger grit).
            bool hasGunslinger = blueprints != null && initiator != null &&
                GritOwnership.HasClassGrit(initiator.Descriptor);

            if (!hasGunslinger || characterLevel <= 0)
            {
                FirearmGritRecoveryRuntimeDiagnostics.RecordIgnored(
                    kind, GritRecoveryStatus.NotQualifyingOutcome);
                return;
            }

            GritRecoveryDecision decision = Service.Evaluate(
                new GritRecoveryRequest(kind, qualifyingOutcome, exactFirearm,
                    shooterWasInCombat ?? initiator.IsInCombat, target != null && target.Descriptor != null,
                    targetWasHelpless || !targetWasInCombat,
                    Math.Max(0, targetCharacterLevel), characterLevel));
            if (!decision.ShouldRestore)
            {
                FirearmGritRecoveryRuntimeDiagnostics.RecordIgnored(
                    kind, decision.Status);
                return;
            }

            int before = initiator.Descriptor.Resources.GetResourceAmount(
                blueprints.Grit.Resource);
            initiator.Descriptor.Resources.Restore(blueprints.Grit.Resource, 1);
            int after = initiator.Descriptor.Resources.GetResourceAmount(
                blueprints.Grit.Resource);
            FirearmGritRecoveryRuntimeDiagnostics.RecordApplied(kind, before, after);
            int maximum = blueprints.Grit.Resource.GetMaxAmount(initiator.Descriptor);
            ModContext mod;
            if (ModContext.TryGet(out mod))
                mod.Logger.Info("grit", "recovery.immediate",
                    "callback=" + kind + ";before=" + before + ";after=" + after + ";max=" + maximum +
                    ";shooter=" + initiator.CharacterName + ";shooterId=" + initiator.UniqueId +
                    ";target=" + (target == null ? "<null>" : target.CharacterName) +
                    ";targetId=" + (target == null ? "<null>" : target.UniqueId) +
                    ";targetLevel=" + targetCharacterLevel + ";shooterLevel=" + characterLevel +
                    (detail == null ? "" : ";" + detail) + ";eventSequence=" +
                    FirearmGritRecoveryRuntimeDiagnostics.LastAppliedSequence);
            // A full pool regains nothing: no player line claims a point that was not added.
            if (after > before) Diagnostics.NativeCombatLog.Publish("grit", "recovery-log.failed",
                Rules.UpCloseAndDeadlyPresentation.Award(initiator.CharacterName,
                    target == null ? null : target.CharacterName,
                    kind == GritRecoveryEventKind.KillingBlow, before, after, maximum),
                "Grit was regained, but its combat-log line failed.");
        }

        private static int CharacterLevel(UnitEntityData unit)
        {
            return unit == null || unit.Descriptor == null ||
                unit.Descriptor.Progression == null
                ? 0
                : unit.Descriptor.Progression.CharacterLevel;
        }

        private static AttackRecoveryContext GetAttackContext(
            RuleAttackRoll attackRoll)
        {
            lock (ContextGate)
            {
                AttackRecoveryContext context;
                if (!AttackContexts.TryGetValue(attackRoll, out context))
                {
                    context = new AttackRecoveryContext();
                    AttackContexts.Add(attackRoll, context);
                }
                return context;
            }
        }

        private static void LogFault(string eventName, Exception exception)
        {
            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Failure("grit", eventName,
                    "Firearm grit recovery failed closed.", exception);
        }

        private sealed class PreHitState
        {
            internal UnitEntityData Target;
            internal int HitPoints;
            internal bool InCombat;
            internal bool ShooterInCombat;
            internal bool Helpless;
            internal int Level;
        }

        private static readonly ConditionalWeakTable<RuleAttackWithWeaponResolve, PreHitState> PreHit =
            new ConditionalWeakTable<RuleAttackWithWeaponResolve, PreHitState>();

        private sealed class AttackRecoveryContext
        {
            private readonly HashSet<UnitEntityData> _killingBlowTargets =
                new HashSet<UnitEntityData>(ReferenceComparer.Instance);
            private bool _criticalMarked;

            internal bool TryMarkCritical()
            {
                lock (this)
                {
                    if (_criticalMarked) return false;
                    _criticalMarked = true;
                    return true;
                }
            }

            internal bool TryMarkKillingBlow(UnitEntityData target)
            {
                if (target == null) return false;
                lock (this) { return _killingBlowTargets.Add(target); }
            }
        }

        private sealed class ReferenceComparer : IEqualityComparer<UnitEntityData>
        {
            internal static readonly ReferenceComparer Instance =
                new ReferenceComparer();
            public bool Equals(UnitEntityData left, UnitEntityData right)
            {
                return ReferenceEquals(left, right);
            }
            public int GetHashCode(UnitEntityData value)
            {
                return RuntimeHelpers.GetHashCode(value);
            }
        }
    }
}
