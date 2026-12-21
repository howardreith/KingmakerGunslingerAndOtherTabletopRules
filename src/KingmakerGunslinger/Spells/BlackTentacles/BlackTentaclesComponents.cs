using System;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    /// <summary>Places one stationary native area and captures the cast into it.</summary>
    [Serializable]
    public sealed class BlackTentaclesSpawn : ContextAction
    {
        public BlueprintAbilityAreaEffect Area;

        public override string GetCaption() { return "Create the Black Tentacles field"; }

        public override void RunAction()
        {
            int level = Math.Max(1, Context.Params.CasterLevel);
            int rounds = level * (Context.HasMetamagic(Metamagic.Extend) ? 2 : 1);
            long now = Game.Instance.TimeController.GameTime.Ticks;
            AreaEffectEntityData area = AreaEffectsController.Spawn(Context, Area, new TargetWrapper(Target.Point),
                TimeSpan.FromTicks(TentacleField.RoundTicks * rounds));
            BlackTentaclesRuntime.FieldOf(area).Start(level, now, rounds);
            if (AbilityContext == null || area.View == null || area.View.Shape == null) return;
            // The engine's own notice that an area spell was aimed at these creatures (hostility, stealth): everyone the
            // tentacles can reach, including flyers and those they miss. Walls and other storeys still block the spell.
            foreach (UnitEntityData unit in Game.Instance.State.Units)
            {
                if (BlackTentaclesRuntime.Reaches(area, unit) != true) continue;
                UnitEntityData aimedAt = unit;
                EventBus.RaiseEvent(delegate(IApplyAbilityEffectHandler handler)
                {
                    handler.OnTryToApplyAbilityEffect(AbilityContext, aimedAt);
                });
            }
        }
    }

    /// <summary>New casts, from a book or a scroll, need the spell to be available in this session.</summary>
    [Serializable]
    public sealed class BlackTentaclesAccessChecker : BlueprintComponent, IAbilityCasterChecker
    {
        public bool CorrectCaster(UnitEntityData caster) { return BlackTentaclesAccess.Open; }
        public string GetReason() { return BlackTentaclesAccess.ClosedReason; }
    }

    /// <summary>The restraint's own logic. Its penalties are ordinary native components beside it.</summary>
    [Serializable]
    public sealed class BlackTentaclesHold : BuffLogic, IInitiatorRulebookHandler<RuleCalculateCMB>,
        IRulebookHandler<RuleCalculateCMB>, IInitiatorRulebookSubscriber
    {
        public void OnEventAboutToTrigger(RuleCalculateCMB evt)
        {
            // The -2 to attacks reaches every maneuver; grappling and escaping a grapple are exempt.
            if (evt.Type == CombatManeuver.Grapple) evt.AddBonus(-BlackTentaclesRules.AttackPenalty, Fact);
        }

        public void OnEventDidTrigger(RuleCalculateCMB evt) { }

        public override void OnFactDeactivate()
        {
            if (Owner != null) BlackTentaclesRuntime.CancelStruggles(Owner.Unit);
        }
    }

    /// <summary>With a shared dismissal installed, only casters who lack that grant need a local one.</summary>
    [Serializable]
    public sealed class BlackTentaclesFallback : BuffLogic
    {
        public override void OnFactDeactivate()
        {
            var set = BlackTentaclesRuntime.Blueprints;
            if (Owner != null && set != null && Owner.Abilities.GetAbility(set.Dismiss) != null)
                Owner.RemoveFact(set.Dismiss);
        }
    }

    /// <summary>Break Free exists only against a hold that is really there, checked again until the command acts.</summary>
    [Serializable]
    public sealed class BlackTentaclesHeldChecker : BlueprintComponent, IAbilityTargetChecker, IAbilityCasterChecker
    {
        private static bool Held(UnitEntityData unit)
        {
            AreaEffectEntityData area;
            return BlackTentaclesRuntime.HoldOn(unit, out area) != null && BlackTentaclesRuntime.MayStruggle(unit);
        }

        public bool CanTarget(UnitEntityData caster, TargetWrapper target) { return Held(caster); }
        public bool CorrectCaster(UnitEntityData caster) { return Held(caster); }
        public string GetReason() { return "The Black Tentacles are not holding this creature, or it has already tried this round."; }
    }

    [Serializable]
    public sealed class BlackTentaclesBreakFree : ContextAction
    {
        public override string GetCaption() { return "Escape Grapple"; }

        public override void RunAction()
        {
            if (AbilityContext == null || Context.MaybeCaster == null) return;
            BlackTentaclesRuntime.Struggle(Context.MaybeCaster, AbilityContext.Ability.Fact);
        }
    }

    /// <summary>A dismissal is spoken and aimed at ground inside one of the caster's own fields.</summary>
    [Serializable]
    public sealed class BlackTentaclesDismissChecker : BlueprintComponent, IAbilityTargetChecker, IAbilityCasterChecker
    {
        public bool CanTarget(UnitEntityData caster, TargetWrapper target)
        {
            return target != null && BlackTentaclesControl.DismissalAt(caster, target.Point) != null;
        }

        public bool CorrectCaster(UnitEntityData caster)
        {
            return caster != null && !caster.Descriptor.State.SpellCastingForbidden &&
                BlackTentaclesRuntime.ActiveAreas().Any(area => BlackTentaclesControl.Owns(caster, area));
        }

        public string GetReason() { return "You need to be able to speak, and to have Black Tentacles to dismiss."; }
    }

    [Serializable]
    public sealed class BlackTentaclesDismiss : ContextAction
    {
        public override string GetCaption() { return "Dismiss the chosen Black Tentacles"; }

        public override void RunAction()
        {
            if (AbilityContext != null && Context.MaybeCaster != null) BlackTentaclesControl.Dismiss(Context.MaybeCaster, AbilityContext.Ability);
        }
    }
}
