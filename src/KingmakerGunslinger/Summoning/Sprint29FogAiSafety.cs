using System;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Brain;
using Kingmaker.Controllers.Brain.Blueprints.Considerations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.Utility;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// A choice filter for Cloud's real all-creature fog. It changes no area
    /// effect or immunity: the native spell still obscures any creature that
    /// enters it. An uncertain target, nearby ally, or existing owner area
    /// makes the AI choose its ordinary attack instead.
    /// </summary>
    public sealed class Sprint29FogAiSafety : Consideration
    {
        public BlueprintUnit OwningBlueprint;
        public BlueprintAbilityAreaEffect FogArea;
        public bool CenterOnCaster;

        public override float Score(DecisionContext context)
        {
            UnitEntityData actor = context == null ? null : context.Unit;
            UnitEntityData target = context == null || context.Target == null ?
                null : context.Target.Unit;
            if (actor == null || actor.Blueprint == null ||
                !ReferenceEquals(actor.Blueprint, OwningBlueprint) ||
                Game.Instance == null || Game.Instance.State == null ||
                Game.Instance.State.Units == null ||
                Game.Instance.State.AreaEffects == null || FogArea == null)
                return 0f;
            // Area ownership, not a global fog switch: a sibling or a
            // different caster may maintain an independent area.
            foreach (AreaEffectEntityData area in Game.Instance.State.AreaEffects.All)
                if (area != null && ReferenceEquals(area.Blueprint, FogArea) &&
                    area.Context != null &&
                    ReferenceEquals(area.Context.MaybeCaster, actor))
                    return 0f;
            if (CenterOnCaster)
            {
                // Self mist is useful against an approaching distant foe;
                // hiding the immediate melee target would waste the turn.
                float near = new Feet(20).Meters, far = new Feet(120).Meters;
                bool distantEnemy = false;
                foreach (UnitEntityData unit in Game.Instance.State.Units.All)
                {
                    if (unit == null || unit.Destroyed) continue;
                    float distance = actor.DistanceTo(unit);
                    if (!(distance > near && distance <= far) || !actor.IsEnemy(unit)) continue;
                    distantEnemy = true;
                    break;
                }
                if (!distantEnemy) return 0f;
            }
            else if (target == null || !actor.IsEnemy(target))
                return 0f;
            var center = CenterOnCaster ? actor.Position : target.Position;
            float radius = new Feet(20).Meters;
            foreach (UnitEntityData unit in Game.Instance.State.Units.All)
                if (unit != null && !unit.Destroyed && !ReferenceEquals(unit, actor) &&
                    (unit.Position - center).magnitude <= radius + unit.Corpulence &&
                    !actor.IsEnemy(unit)) return 0f;
            return 1f;
        }
    }

    /// <summary>Eligibility for Dretch's two finite SLAs. It never changes the
    /// native effect, saving throw, resource, or another actor's state.</summary>
    public sealed class DretchSpellAiEligibility : Consideration
    {
        public BlueprintUnit OwningBlueprint;
        public Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility Ability;
        public int MaximumHitDice;
        public override float Score(DecisionContext context)
        {
            var actor = context?.Unit; var target = context?.Target?.Unit;
            if (actor == null || target == null || !ReferenceEquals(actor.Blueprint, OwningBlueprint) ||
                Ability == null || !actor.IsEnemy(target) || target.Destroyed || target.Descriptor.State.IsDead ||
                MaximumHitDice > 0 && target.Descriptor.Progression.CharacterLevel > MaximumHitDice) return 0f;
            var granted = actor.Descriptor.Abilities.GetAbility(Ability);
            if (granted == null || !new Kingmaker.UnitLogic.Abilities.AbilityData(granted).IsAvailable) return 0f;
            var effect = new Kingmaker.UnitLogic.Mechanics.MechanicsContext(actor, actor.Descriptor,
                Ability, null, new TargetWrapper(target));
            var immunity = target.Get<Kingmaker.UnitLogic.Parts.UnitPartSpellResistance>();
            return immunity != null && immunity.IsImmune(effect) ? 0f : 1f;
        }
    }
}
