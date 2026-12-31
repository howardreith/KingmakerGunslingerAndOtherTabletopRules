using System.Reflection;
using Harmony12;
using KingmakerGunslinger.Firing;
using KingmakerGunslinger.Rules;
using KingmakerGunslinger.Misfires;
using KingmakerGunslinger.Grit;
using KingmakerGunslinger.Deeds;
using KingmakerGunslinger.BodyguardFeats;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.Controllers.Projectiles;
using Kingmaker.Controllers.Combat;
using Kingmaker.Utility;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Blueprints;
using System;

namespace KingmakerGunslinger.Diagnostics
{
    /// <summary>
    /// Shared rule-event patch surface. Weapon-attack observations remain read-only.
    /// Attack-roll callbacks maintain the short-lived firearm context, and the AC
    /// postfix applies the Sprint 9 range-limited touch-AC selection before the
    /// optional trace captures the final TargetAC value.
    /// </summary>
    [HarmonyPatch]
    internal static class RuleAttackWithWeaponTracePatch
    {
        private const string TargetTypeName =
            "Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon";
        private static MethodBase _target;

        private static bool Prepare()
        {
            return RuleEventPatchTarget.TryResolve(
                TargetTypeName,
                "weapon-attack tracing",
                out _target);
        }

        private static MethodBase TargetMethod()
        {
            return _target;
        }

        private static void Prefix(object __instance)
        {
            CombatTraceRuntime.Before(CombatTraceStage.WeaponAttack, __instance);
            SpellstrikeDeliveryTrace.Observe("weapon.before", __instance);
        }

        private static void Postfix(object __instance)
        {
            CombatTraceRuntime.After(CombatTraceStage.WeaponAttack, __instance);
            SpellstrikeDeliveryTrace.Observe("weapon.after", __instance);
        }

    }

    [HarmonyPatch]
    internal static class RuleAttackRollFirearmPatch
    {
        private const string TargetTypeName =
            "Kingmaker.RuleSystem.Rules.RuleAttackRoll";
        private static MethodBase _target;

        private static bool Prepare()
        {
            return RuleEventPatchTarget.TryResolve(
                TargetTypeName,
                "firearm attack context and tracing",
                out _target);
        }

        private static MethodBase TargetMethod()
        {
            return _target;
        }

        private static void Prefix(object __instance)
        {
            BodyguardRuntime.BeforeAttackRoll(__instance as RuleAttackRoll);
            TargetingTorsoRuntime.ConfigureAttackRoll(
                __instance as RuleAttackRoll);
            DeadShotRuntime.ConfigureDelivery(
                __instance as RuleAttackRoll);
            FirearmDischargeRuntime.BeforeAttackRoll(__instance);
            // After the discharge step, which decides whether this roll is a
            // shot; before Deadeye and the AC frame, which read its range.
            Archetypes.SteadyAimRuntime.BeforeAttackRoll(
                __instance as RuleAttackRoll);
            DeadeyeRuntime.BeforeAttackRoll(
                __instance as RuleAttackRoll);
            FirearmArmorClassRuntime.BeforeAttackRoll(__instance);
            // After the AC frame, so the confirmation sees touch AC.
            DeadShotRuntime.ConfirmDelivery(
                __instance as RuleAttackRoll);
            CombatTraceRuntime.Before(CombatTraceStage.AttackRoll, __instance);
        }

        private static void Postfix(object __instance)
        {
            try
            {
                BodyguardRuntime.AfterAttackRoll(__instance as RuleAttackRoll);
                BleedingWoundRuntime.AfterAttack(
                    __instance as RuleAttackRoll);
                FirearmGritRecoveryRuntime.AfterAttackRoll(
                    __instance as RuleAttackRoll);
                CombatTraceRuntime.After(CombatTraceStage.AttackRoll, __instance);
                SpellstrikeDeliveryTrace.Observe("roll.after", __instance);
            }
            finally
            {
                try
                {
                    FirearmArmorClassRuntime.AfterAttackRoll(__instance);
                }
                finally
                {
                    FirearmMisfireRuntime.FinishAttack(
                        __instance as RuleAttackRoll);
                }
            }
        }

    }

    [HarmonyPatch]
    internal static class RuleDealDamageGritRecoveryPatch
    {
        private const string TargetTypeName =
            "Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage";
        private static MethodBase _target;

        private static bool Prepare()
        {
            return RuleEventPatchTarget.TryResolve(
                TargetTypeName,
                "firearm killing-blow grit recovery",
                out _target);
        }

        private static MethodBase TargetMethod()
        {
            return _target;
        }

        private static void Prefix(object __instance)
        {
            RuleDealDamage damage = __instance as RuleDealDamage;
            if (damage != null)
                BodyguardRuntime.ObserveNativeDelivery(damage.AttackRoll,
                    damage.Target, "rule-deal-damage-prefix");
            Scatter.ScatterVolleyRuntime.SuppressPrecisionDamage(damage);
            SpellstrikeDeliveryTrace.Observe("damage.before", __instance);
        }

        private static void Postfix(object __instance)
        {
            RuleDealDamage damage = __instance as RuleDealDamage;
            if (damage != null)
                BodyguardRuntime.ObserveNativeDelivery(damage.AttackRoll,
                    damage.Target, "rule-deal-damage-postfix");
            SpellstrikeDeliveryTrace.Observe("damage.after", __instance);
        }
    }

    [HarmonyPatch(typeof(Kingmaker.RuleSystem.Rules.RuleAttackWithWeaponResolve),
        "OnTrigger")]
    internal static class RuleAttackWithWeaponResolveGritRecoveryPatch
    {
        private static void Prefix(
            Kingmaker.RuleSystem.Rules.RuleAttackWithWeaponResolve __instance)
        {
            RuleAttackWithWeapon attack = __instance == null ? null :
                __instance.AttackWithWeapon;
            BodyguardRuntime.ObserveNativeDelivery(attack == null ? null :
                attack.AttackRoll, __instance == null ? null :
                __instance.Target, "weapon-resolve-prefix");
            try
            {
                // A Flare hit's normal attack damage is halved once, before it is dealt.
                GunChemist.CartridgeResolutionRuntime.BeforeResolve(__instance);
            }
            catch (Exception exception)
            {
                Bootstrap.ModContext context;
                if (Bootstrap.ModContext.TryGet(out context))
                    context.Logger.Failure("gun-chemist", "flare.halving-failed",
                        "A Flare hit could not be halved; the weapon damage stands.", exception);
            }
            FirearmGritRecoveryRuntime.BeforeWeaponResolve(__instance);
            SpellstrikeDeliveryTrace.Observe("resolve.before", __instance);
        }

        private static void Postfix(
            Kingmaker.RuleSystem.Rules.RuleAttackWithWeaponResolve __instance)
        {
            SpellstrikeDeliveryTrace.Observe("resolve.after", __instance);
            RuleAttackWithWeapon attack = __instance == null ? null :
                __instance.AttackWithWeapon;
            BodyguardRuntime.ObserveNativeDelivery(attack == null ? null :
                attack.AttackRoll, __instance == null ? null :
                __instance.Target, "weapon-resolve-postfix");
            try
            {
                // An armed Up Close and Deadly is dealt after the shot's weapon damage, before the killing blow is judged.
                Archetypes.UpCloseAndDeadlyDelivery.AfterResolve(__instance);
            }
            catch (Exception exception)
            {
                Bootstrap.ModContext context;
                if (Bootstrap.ModContext.TryGet(out context))
                    context.Logger.Failure("up-close-and-deadly", "delivery.failed",
                        "Up Close and Deadly failed closed when its shot resolved.", exception);
            }
            try
            {
                // The shot's own alchemical ordnance snapshot is delivered after its weapon damage, then a Flare's
                // conditions and burst.
                GunChemist.GunChemistRuntime.AfterResolve(__instance);
                GunChemist.CartridgeResolutionRuntime.AfterResolve(__instance);
            }
            catch (Exception exception)
            {
                Bootstrap.ModContext context;
                if (Bootstrap.ModContext.TryGet(out context))
                    context.Logger.Failure("gun-chemist", "delivery.failed",
                        "Alchemical ordnance failed closed when its shot resolved.", exception);
            }
            FirearmGritRecoveryRuntime.AfterWeaponResolve(__instance);
        }
    }

    [HarmonyPatch]
    internal static class RuleCalculateAcFirearmPatch
    {
        private const string TargetTypeName =
            "Kingmaker.RuleSystem.Rules.RuleCalculateAC";
        private static MethodBase _target;

        private static bool Prepare()
        {
            return RuleEventPatchTarget.TryResolve(
                TargetTypeName,
                "range-limited firearm touch AC and tracing",
                out _target);
        }

        private static MethodBase TargetMethod()
        {
            return _target;
        }

        private static void Prefix(object __instance)
        {
            CombatTraceRuntime.Before(CombatTraceStage.ArmorClass, __instance);
        }

        private static void Postfix(object __instance)
        {
            FirearmArmorClassRuntime.AfterCalculateArmorClass(__instance);
            BodyguardRuntime.AfterCalculateArmorClass(
                __instance as RuleCalculateAC);
            CombatTraceRuntime.After(CombatTraceStage.ArmorClass, __instance);
        }
    }

    // Diagnostic branch only. OnHit returns before the weapon resolve when
    // this succeeds. Having the defender's feature alone proves nothing.
    [HarmonyPatch(typeof(Projectile), "TryDeflectArrow")]
    internal static class SpellstrikeDeflectionTracePatch
    {
        private static void Postfix(Projectile __instance, bool __result)
        {
            if (!CombatTraceSettings.Enabled || __instance == null) return;
            var resolve = __instance.OnHitTrigger as RuleAttackWithWeaponResolve;
            if (resolve != null)
                SpellstrikeDeliveryTrace.Observe("weapon.impact", resolve, __instance, __result);
        }
    }

    // Temporary, opt-in observations for the Eldritch Archer investigation.
    // A spell and a weapon packet can share a roll. Match the exact damage
    // event attached to the weapon projectile, never just its roll or target.
    internal static class SpellstrikeDeliveryTrace
    {
        private static readonly string Capture = Guid.NewGuid().ToString("N");
        private static readonly FieldInfo LastDeflection = typeof(UnitCombatState).GetField(
            "m_LastDeflectArrowTime", BindingFlags.Instance | BindingFlags.NonPublic);
        private static long _next;

        private sealed class Identity
        {
            internal readonly long Value = System.Threading.Interlocked.Increment(ref _next);
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, Identity> Ids =
            new System.Runtime.CompilerServices.ConditionalWeakTable<object, Identity>();

        private static long Id(object value)
        {
            return value == null ? 0L : Ids.GetValue(value, key => new Identity()).Value;
        }

        // Spell damage can inherit the exact same DamageBundle.Weapon as the
        // shot. Preserve projectile and packet identities even in that case.
        private static string DescribeDamage(RuleDealDamage packet)
        {
            var trigger = packet.Projectile?.OnHitTrigger as RuleAttackWithWeaponResolve;
            string detail = ";bundleItem=" + Id(packet.DamageBundle?.Weapon) +
                ";packetProjectile=" + Id(packet.Projectile) +
                ";packetResolve=" + Id(trigger) +
                ";matchesTrigger=" + (trigger == null ? "-" : ReferenceEquals(trigger.Damage, packet).ToString()) +
                ";fake=" + packet.IsFake + ";calculated=" + (packet.Calculate != null) +
                ";withoutReduction=" + packet.DamageWithoutReduction +
                ";beforeDifficulty=" + packet.DamageBeforeDifficulty + ";final=" + packet.Damage +
                ";ignoreReduction=" + packet.IgnoreDamageReduction;
            if (packet.ResultDamage == null) return detail;

            int index = 0;
            foreach (var value in packet.ResultDamage)
            {
                var part = value.Source;
                detail += ";part" + index++ + "=" + part.Type +
                    (part is EnergyDamage energy ? ",energy:" + energy.EnergyType : "") +
                    ",raw:" + value.ValueWithoutReduction + ",reduction:" + value.Reduction +
                    ",immune:" + part.Immune + ",half:" + part.Half +
                    ",afterReduction:" + value.FinalValue;
            }
            return detail;
        }

        // Keep Unity name lookup and reading live vital stats outside the
        // formatter. All callback identities come from the actual rule graph.
        private static string DescribeEvent(string phase, Kingmaker.RuleSystem.RulebookTargetEvent evt,
            UnitPartMagus magus, int hp, int temporaryHp, bool deflectFeature, Projectile impact,
            bool deflected, TimeSpan now, Func<BlueprintScriptableObject, string> label)
        {
            var attack = evt as RuleAttackWithWeapon;
            var resolve = evt as RuleAttackWithWeaponResolve;
            var packet = evt as RuleDealDamage;
            var roll = evt as RuleAttackRoll;
            if (resolve != null) attack = resolve.AttackWithWeapon;
            if (packet != null) roll = packet.AttackRoll;
            if (attack != null) roll = attack.AttackRoll;
            if (attack == null && roll != null) attack = roll.RuleAttackWithWeapon;

            // Attack.Projectile can point at a later launch. At impact
            // use the actual instance that just tested deflection.
            var projectile = impact ?? attack?.Projectile;
            var queued = projectile == null ? null : projectile.OnHitTrigger as RuleAttackWithWeaponResolve;
            var pending = magus == null ? null : magus.EldritchArcherSpell;
            var rollWeapon = roll?.WeaponStats?.Weapon;
            var item = attack?.Weapon ?? rollWeapon;
            var target = evt.Target;
            string detail = "phase=" + phase + ";event=" + Id(evt) +
                ";capture=" + Capture + ";mvid=" + typeof(SpellstrikeDeliveryTrace).Module.ModuleVersionId +
                ";actor=" + Id(evt.Initiator) + ";target=" + Id(target) +
                ";archer=" + (magus != null && magus.EldritchArcher) +
                ";strike=" + (magus?.Spellstrike?.Active.ToString() ?? "-") +
                ";combat=" + (magus?.SpellCombat?.Active.ToString() ?? "-") +
                ";pending=" + label(pending?.Blueprint) + ";pendingGuid=" + (pending?.Blueprint?.AssetGuid ?? "-") +
                ";attack=" + Id(attack) + ";item=" + Id(item) +
                ";weapon=" + label(item?.Blueprint) + ";weaponGuid=" + (item?.Blueprint?.AssetGuid ?? "-") +
                ";rollItem=" + Id(rollWeapon) + ";autoMiss=" + (roll?.AutoMiss.ToString() ?? "-") +
                ";discharge=" + (FirearmAttackPreview.Committed(roll) ?? "-") +
                ";roll=" + Id(roll) + ";hit=" + (roll == null ? "-" : roll.IsHit.ToString()) +
                ";result=" + (roll?.Result.ToString() ?? "-") +
                ";hp=" + hp + ";temp=" + temporaryHp;
            if (attack != null)
                detail += ";index=" + attack.AttackNumber + ";planned=" + attack.AttacksCount +
                    ";first=" + attack.IsFirstAttack +
                    ";full=" + attack.IsFullAttack +
                    ";noDamage=" + (item == null ? "-" : item.Blueprint.HasNoDamage.ToString()) +
                    ";projectileResult=" + (projectile?.AttackResult.ToString() ?? "-") +
                    ";weaponProjectile=" + Id(projectile) + ";queuedResolve=" + Id(queued) +
                    ";queuedDamage=" + Id(queued == null ? null : queued.Damage) +
                    ";deflectFeature=" + deflectFeature;
            if (impact != null)
            {
                // A successful native call just wrote its cooldown. Only inspect
                // the current window after a false result, never call it again.
                string cooldown = "-";
                bool sameTarget = ReferenceEquals(impact.Target?.Unit, target);
                // Tick can replace the original unit wrapper with this exact
                // projectile's miss point. TargetWrapper overloads equality.
                var missTarget = impact.MissTarget;
                bool ownMissPoint = !ReferenceEquals(missTarget, null) &&
                    ReferenceEquals(impact.Target, missTarget) && !missTarget.IsUnit &&
                    ReferenceEquals(missTarget.Unit, null);
                if (!deflected && deflectFeature && sameTarget && target.CombatState != null &&
                    LastDeflection?.FieldType == typeof(TimeSpan))
                {
                    var last = (TimeSpan)LastDeflection.GetValue(target.CombatState);
                    cooldown = (now - last < 1.Rounds().Seconds).ToString();
                }
                detail += ";deflected=" + deflected + ";cooldown=" + cooldown +
                    ";fromWeapon=" + impact.IsFromWeapon + ";sameTarget=" + sameTarget +
                    ";ownMissPoint=" + ownMissPoint + ";impactRoll=" + Id(impact.AttackRoll);
            }
            if (resolve != null)
                detail += ";resolveDamage=" + Id(resolve.Damage);
            if (packet != null)
            {
                var source = packet.SourceAbility ?? packet.Reason?.Context?.SourceAbility;
                detail += ";source=" + label(source) + ";sourceGuid=" + (source?.AssetGuid ?? "-");
                detail += DescribeDamage(packet);
            }
            return detail;
        }

        private static string BlueprintLabel(BlueprintScriptableObject blueprint)
        {
            return blueprint == null ? "-" : blueprint.name.Replace(';', '_');
        }

        internal static void Observe(string phase, object ruleEvent,
            Projectile impact = null, bool deflected = false)
        {
            if (!CombatTraceSettings.Enabled) return;
            try
            {
                var evt = ruleEvent as Kingmaker.RuleSystem.RulebookTargetEvent;
                if (evt == null || evt.Initiator == null || evt.Target == null) return;
                var magus = evt.Initiator.Get<Kingmaker.UnitLogic.Parts.UnitPartMagus>();
                if (magus == null && !FirearmMarkerLookup.ReadFromRuleEvent(evt).IsExactFirearm) return;
                Bootstrap.ModContext context;
                if (!Bootstrap.ModContext.TryGet(out context)) return;

                var target = evt.Target;
                string detail = DescribeEvent(phase, evt, magus, target.HPLeft,
                    target.Stats.TemporaryHitPoints.ModifiedValue, target.Descriptor.State.Features.DeflectArrows,
                    impact, deflected, impact == null ? default(TimeSpan) : Kingmaker.Game.Instance.TimeController.GameTime,
                    BlueprintLabel);
                context.Logger.Info("combat", "spellstrike.delivery", detail);
            }
            catch (Exception exception)
            {
                try
                {
                    Bootstrap.ModContext context;
                    if (Bootstrap.ModContext.TryGet(out context))
                        context.Logger.Failure("combat", "spellstrike.observer-failed", phase, exception);
                }
                catch (Exception) { /* Diagnostics must never interrupt a shot. */ }
            }
        }
    }
}
