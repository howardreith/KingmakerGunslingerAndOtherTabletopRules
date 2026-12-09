using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Diagnostics;
using KingmakerGunslinger.Rules;

namespace KingmakerGunslinger.Archetypes
{
    /// <summary>
    /// Delivers an armed Up Close and Deadly when its shot resolves. The attack roll decides the deed and consumes the
    /// armed state (UpCloseAndDeadlyAttackHandler); the native ranged attack applies its weapon damage later, when the
    /// projectile lands (RuleAttackWithWeaponResolve, decompiled 2.1.7b). The deed's precision packet follows the weapon
    /// damage there, so the player sees the pistol hit and then the deed, and the shot's killing blow is judged once over
    /// both (FirearmGritRecoveryRuntime). The 1 grit is paid on delivery.
    ///
    /// <para>The packet carries no weapon and names the Up Close and Deadly ability as its reason, so the native damage
    /// tooltip shows "Damage source: Up Close and Deadly"; a hit's dice are marked precision, a graze's pre-rolled dice
    /// are marked half (the native tooltip shows the roll and "/ 2"). A combat-log line names the actor, the target, the
    /// shot, the grit spent and the applied amount.</para>
    /// </summary>
    internal static class UpCloseAndDeadlyDelivery
    {
        private sealed class Pending
        {
            internal UnitDescriptor Owner;
            internal BlueprintAbilityResource Grit;
            internal int Dice;
            internal bool Hit;
        }

        private static readonly object Gate = new object();
        private static readonly ConditionalWeakTable<RuleAttackWithWeapon, Pending> Scheduled =
            new ConditionalWeakTable<RuleAttackWithWeapon, Pending>();

        internal static void Schedule(RuleAttackWithWeapon attack, UnitDescriptor owner, BlueprintAbilityResource grit,
            UpCloseAndDeadlyDecision decision)
        {
            if (attack == null || owner == null || grit == null || decision == null || !decision.ApplyDamage) return;
            lock (Gate)
            {
                Scheduled.Remove(attack);
                Scheduled.Add(attack, new Pending { Owner = owner, Grit = grit, Dice = decision.Dice, Hit = decision.Modifier >= 1f });
            }
        }

        /// <summary>The resolve postfix: the shot's weapon damage (if it hit) has been applied.</summary>
        internal static void AfterResolve(RuleAttackWithWeaponResolve resolve)
        {
            RuleAttackWithWeapon attack = resolve == null ? null : resolve.AttackWithWeapon;
            if (attack == null) return;
            Pending pending;
            lock (Gate)
            {
                if (!Scheduled.TryGetValue(attack, out pending)) return;
                Scheduled.Remove(attack);
            }
            UnitDescriptor owner = pending.Owner;
            UnitEntityData target = resolve.Target ?? attack.Target;
            ModContext context;
            ModContext.TryGet(out context);
            int before = owner.Resources.GetResourceAmount(pending.Grit);
            if (before < UpCloseAndDeadlyPolicy.FixedGritCost)
            {
                if (context != null)
                    context.Logger.Info("up-close-and-deadly", "delivery.insufficient-grit",
                        "The armed shot resolved without 1 grit; nothing was dealt. grit=" + before);
                return;
            }
            owner.Resources.Spend(pending.Grit, UpCloseAndDeadlyPolicy.FixedGritCost);
            int after = owner.Resources.GetResourceAmount(pending.Grit);
            RuleDealDamage damage;
            int rolled;
            try
            {
                BaseDamage packet;
                if (pending.Hit)
                {
                    packet = new PhysicalDamage(new DiceFormula(pending.Dice, DiceType.D6), PhysicalDamageForm.Piercing);
                    packet.Precision = true;
                    rolled = -1;
                }
                else
                {
                    var drawn = new int[pending.Dice];
                    rolled = 0;
                    for (int index = 0; index < pending.Dice; index++)
                    {
                        drawn[index] = RulebookEvent.Dice.D6;
                        rolled += drawn[index];
                    }
                    UpCloseAndDeadlyDeliveryRecords.RecordMissRoll(attack, owner.Unit == null ? null : owner.Unit.UniqueId, drawn);
                    if (rolled / 2 == 0)
                    {
                        // Half of a roll of 1 rounds down to 0. Native damage keeps a minimum of 1 for every packet,
                        // halved or not (native runs 20261209T040128Z and 20261209T065115Z: 1 applied), so a zero graze
                        // deals no packet; the grit is still spent and the log line shows the roll and its 0 half.
                        packet = null;
                    }
                    else
                    {
                        // The graze keeps its released damage kind (direct); the roll is shown, then halved natively
                        // (rounded down: native 8 -> 4, 7 -> 3).
                        packet = new DirectDamage(new DiceFormula(pending.Dice, DiceType.D6), 0);
                        packet.PreRolledValue = rolled;
                        packet.Half = true;
                    }
                    if (packet != null) packet.Precision = true;
                }
                if (packet == null) damage = null;
                else
                {
                    // The packet is itself the deed's precision damage (marked Precision for the tooltip). It must not set
                    // DisablePrecisionDamage: native damage calculation drops precision chunks under that flag, which
                    // removes this packet (native run 20261209T031409Z). It carries no attack roll, so native sneak
                    // attack cannot attach a second precision source to it; the weapon packet keeps its own sneak attack.
                    damage = new RuleDealDamage(attack.Initiator, target, new DamageBundle(packet)) { Modifier = 1f };
                    Fact reason = ReasonFact(owner);
                    if (reason != null) damage.Reason = new RuleReason(reason);
                    Rulebook.Trigger(damage);
                }
            }
            catch
            {
                owner.Resources.Restore(pending.Grit, UpCloseAndDeadlyPolicy.FixedGritCost);
                throw;
            }
            int value = damage == null ? 0 : damage.ResultDamage == null ? damage.Damage : damage.ResultDamage.Sum(v => v.ValueWithoutReduction);
            int applied = damage == null ? 0 : damage.Damage;
            if (rolled < 0) rolled = damage == null || damage.ResultDamage == null ? value : damage.ResultDamage.Sum(v => v.RolledValue);
            Diagnostics.PlayerCombatLogLine message = UpCloseAndDeadlyPresentation.Delivery(owner.CharacterName,
                target == null ? null : target.CharacterName, attack.Weapon == null ? null : attack.Weapon.Name,
                pending.Hit, pending.Dice, rolled, value, applied, before, after);
            NativeCombatLog.Publish("up-close-and-deadly", "delivery-log.failed", message,
                "Up Close and Deadly was delivered, but its combat-log line failed.");
            if (context != null)
                context.Logger.Info("up-close-and-deadly", "delivery.applied", "hit=" + pending.Hit + ";dice=" + pending.Dice +
                    ";rolled=" + rolled + ";value=" + value + ";applied=" + applied + ";gritBefore=" + before +
                    ";gritAfter=" + after + ";targetHpAfter=" + (target == null ? 0 : target.HPLeft));
        }

        private static Fact ReasonFact(UnitDescriptor owner)
        {
            var pistolero = BlueprintBootstrap.GunslingerClass == null ? null : BlueprintBootstrap.GunslingerClass.Pistolero;
            if (pistolero == null) return null;
            return (Fact)owner.Abilities.RawFacts.FirstOrDefault(fact => ReferenceEquals(fact.Blueprint, pistolero.UpCloseAbility)) ??
                owner.Progression.Features.Enumerable.FirstOrDefault(fact => ReferenceEquals(fact.Blueprint, pistolero.UpCloseAndDeadly));
        }
    }
}
