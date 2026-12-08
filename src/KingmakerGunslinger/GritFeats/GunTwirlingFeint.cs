using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Feats;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.TurnUndead;
using Newtonsoft.Json;
using TurnBased.Controllers;

namespace KingmakerGunslinger.GritFeats
{
    /// <summary>
    /// Gun Twirling's caster requirement: a wielded one-handed firearm whose kind the caster has Weapon Focus in. The
    /// feint needs no loaded chamber, fires nothing and consumes no ammunition.
    /// </summary>
    public sealed class GunTwirlingFirearmRequirement : BlueprintComponent, IAbilityCasterChecker
    {
        public BlueprintParametrizedFeature WeaponFocus;

        public bool CorrectCaster(UnitEntityData caster)
        {
            return FocusedFirearm(caster, WeaponFocus) != null;
        }

        public string GetReason()
        {
            return "Requires a wielded one-handed firearm of a type you have Weapon Focus in.";
        }

        internal static ItemEntityWeapon FocusedFirearm(UnitEntityData caster, BlueprintParametrizedFeature weaponFocus)
        {
            if (caster == null || caster.Body == null || weaponFocus == null) return null;
            foreach (ItemEntityWeapon weapon in new[] { caster.Body.PrimaryHand.MaybeWeapon, caster.Body.SecondaryHand.MaybeWeapon })
            {
                FirearmKind kind;
                if (weapon == null || weapon.Blueprint == null || weapon.Blueprint.IsTwoHanded ||
                    !NativeFirearmFeatIntegration.TryWeaponKind(weapon, out kind)) continue;
                bool focused = caster.Descriptor.Progression.Features.Enumerable.Any(feature =>
                {
                    FirearmKind focusKind;
                    return ReferenceEquals(feature.Blueprint, weaponFocus) && feature.Param != null &&
                        NativeFirearmFeatIntegration.TryKind(feature.Param, out focusKind) && focusKind == kind;
                });
                if (focused) return weapon;
            }
            return null;
        }
    }

    /// <summary>
    /// Gun Twirling's target requirement, decided before the attempt is committed (so an invalid target spends no
    /// grit): a living enemy that can be feinted (it has Intelligence and is not classified mindless) and that can see
    /// the performer by the engine's own sight rules (conscious, not blind, line of sight, the performer not hidden in
    /// stealth from its group, an invisible performer only with See Invisibility or True Seeing).
    /// </summary>
    public sealed class GunTwirlingFeintTargetRequirement : BlueprintComponent, IAbilityTargetChecker
    {
        public bool CanTarget(UnitEntityData caster, TargetWrapper target)
        {
            UnitEntityData unit = target == null ? null : target.Unit;
            if (caster == null || unit == null || unit == caster || unit.Descriptor.State.IsDead) return false;
            if (!GritFeatPolicy.CanBeFeinted(unit.Descriptor.Stats.Intelligence.ModifiedValue,
                FeintCreatureMind.IsMindless(unit))) return false;
            return CanSee(unit, caster);
        }

        /// <summary>Whether the observer can see the performer (UnitMemoryController's sight rules, per unit).</summary>
        internal static bool CanSee(UnitEntityData observer, UnitEntityData performer)
        {
            if (observer == null || performer == null) return false;
            UnitState state = observer.Descriptor.State;
            return GritFeatPolicy.TargetCanSeePerformer(state.IsConscious, state.HasCondition(UnitCondition.Blindness),
                observer.HasLOS(performer), observer.Group != null && performer.InStealthFor(observer.Group),
                performer.Descriptor.State.HasCondition(UnitCondition.Invisible), observer.Descriptor.IsSeeInvisibility);
        }
    }

    /// <summary>
    /// Whether a creature is mindless for feinting. Kingmaker does not encode tabletop mindlessness: many mindless
    /// creatures carry a positive Intelligence. Undead use the project's reviewed intelligent/mindless classification
    /// (TurnUndeadClassificationPolicy, by exact identity); creatures with native vermin racial Hit Dice are vermin,
    /// which are mindless by type. Anything else follows its Intelligence score.
    /// </summary>
    internal static class FeintCreatureMind
    {
        /// <summary>Native VerminClass (racial Hit Dice of vermin), the identity ExpandedSummoningNaturalBuilder uses.</summary>
        internal const string VerminClassGuid = "d1a15612d1a96334d94edf5f1d3b8d29";

        internal static bool IsMindless(UnitEntityData unit)
        {
            if (unit == null) return false;
            bool undead = unit.Descriptor.IsUndead;
            bool undeadMindless = undead && TurnUndeadClassificationPolicy.Classify(TurnUndeadUnitAdapter.Read(unit)).Mind ==
                TurnUndeadMind.Mindless;
            bool vermin = unit.Descriptor.Progression.Classes.Any(data => data != null && data.CharacterClass != null &&
                data.Level > 0 && data.CharacterClass.AssetGuid == VerminClassGuid);
            return GritFeatPolicy.ClassifiedMindless(undead, undeadMindless, vermin);
        }
    }

    /// <summary>
    /// The feint attempt. The grit is spent by the ability's resource logic when the attempt is performed, success or
    /// failure. The check is Bluff (Kingmaker's CheckBluff, derived from Persuasion) against the target's feint
    /// difficulty. A success applies the strict feint effect; a separately owned Greater Feint also applies its own
    /// effect.
    /// </summary>
    public sealed class GunTwirlingFeintLogic : AbilityApplyEffect
    {
        public BlueprintBuff FeintTarget;
        public BlueprintUnitFact GreaterFeintFact;
        public BlueprintBuff GreaterFeintBuff;

        public override void Apply(AbilityExecutionContext context, TargetWrapper target)
        {
            UnitEntityData caster = context == null ? null : context.MaybeCaster;
            UnitEntityData unit = target == null ? null : target.Unit;
            if (caster == null || unit == null || FeintTarget == null) return;
            bool trained = unit.Descriptor.Stats.SkillPerception.BaseValue > 0;
            bool mindless = FeintCreatureMind.IsMindless(unit);
            int? dc = GritFeatPolicy.FeintDifficulty(
                unit.Descriptor.Stats.BaseAttackBonus.ModifiedValue,
                unit.Descriptor.Stats.Wisdom.Bonus,
                unit.Descriptor.Stats.SkillPerception.ModifiedValue,
                trained,
                unit.Descriptor.Stats.Intelligence.ModifiedValue,
                IsHumanoid(unit),
                mindless);
            if (!dc.HasValue) return;
            RuleSkillCheck check = context.TriggerRule(new RuleSkillCheck(caster, StatType.CheckBluff, dc.Value)
            {
                ShowAnyway = true
            });
            Log("feint.check", "dc=" + dc.Value + ";passed=" + check.IsPassed + ";perceptionTrained=" + trained +
                ";targetType=" + (unit.Blueprint.Type == null ? "none" : unit.Blueprint.Type.name));
            if (!check.IsPassed) return;
            // One feint per performer on this target: the performer's earlier one is refreshed, others' are kept.
            foreach (Buff existing in unit.Descriptor.Buffs.Enumerable.Where(buff => buff.Blueprint == FeintTarget).ToList())
                if (GritFeatPolicy.NewFeintReplacesExisting(existing.Context != null && existing.Context.MaybeCaster == caster))
                    existing.Remove();
            bool turnBased = CombatController.IsInTurnBasedCombat();
            double seconds = turnBased ? GritFeatPolicy.FeintTurnBasedBackstopSeconds :
                GritFeatPolicy.FeintRealTimeSeconds(!GunTwirlingFeintAction.IsMove(context.Ability),
                    caster.CombatState.Cooldown.StandardAction);
            unit.Descriptor.AddBuff(FeintTarget, context, TimeSpan.FromSeconds(seconds));
            Log("feint.applied", "turnBased=" + turnBased + ";backstopSeconds=" + seconds);
            // Greater Feint (provider): also denied its Dexterity bonus until the start of the performer's next turn.
            if (GreaterFeintFact != null && GreaterFeintBuff != null && caster.Descriptor.HasFact(GreaterFeintFact))
                unit.Descriptor.AddBuff(GreaterFeintBuff, context, new Rounds(1).Seconds);
        }

        /// <summary>
        /// The creature's rules classification, as the engine's own "person" contract (Hold Person, Charm Person) reads
        /// it: a creature is humanoid unless it carries one of the eleven native creature-type facts that contract
        /// excludes (the list ElementalNereidFactory.NativeExcludedTypes already reuses). The unit-type blueprint's name is bestiary grouping (Goblin, Kobold, ...), not a rules type, and
        /// is not consulted. Player characters and companions carry no type fact and are humanoid.
        /// </summary>
        internal static bool IsHumanoid(UnitEntityData unit)
        {
            if (unit == null || unit.Descriptor == null) return false;
            foreach (BlueprintUnitFact type in NonHumanoidTypes())
                if (unit.Descriptor.HasFact(type)) return false;
            return true;
        }

        private static BlueprintUnitFact[] _nonHumanoidTypes;

        private static BlueprintUnitFact[] NonHumanoidTypes()
        {
            if (_nonHumanoidTypes != null) return _nonHumanoidTypes;
            var resolved = new List<BlueprintUnitFact>();
            foreach (string guid in KingmakerGunslinger.ElementalRaces.ElementalNereidFactory.NativeExcludedTypes)
            {
                var fact = ResourcesLibrary.TryGetBlueprint<BlueprintUnitFact>(guid);
                if (fact == null)
                    throw new InvalidOperationException("The native creature-type fact " + guid + " was unavailable.");
                resolved.Add(fact);
            }
            _nonHumanoidTypes = resolved.ToArray();
            return _nonHumanoidTypes;
        }

        private static void Log(string eventName, string detail)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Info("gun-twirling", eventName, detail);
        }
    }

    /// <summary>
    /// The strict feint effect on the target: denied its Dexterity bonus against the performer's next melee attack (or
    /// next ranged attack too when the performer has a separately owned Ranged Feint), until that attack or the end of
    /// the performer's next turn. Each performer's success is its own buff instance (StackingType.Stack, the performer is
    /// the instance's context caster), so feints by several performers coexist; only an applicable attack by that
    /// performer consumes its instance, so a pistol shot without Ranged Feint does not waste the feint. No other attacker
    /// benefits. Turn-based expiry follows the performer's turns (GritFeatPolicy.FeintExpires) within a two-round
    /// backstop; real time uses the duration set at application (the rest of the performer's round plus one round).
    /// </summary>
    public sealed class GunTwirlingFeintEffect : BuffLogic, ITargetRulebookHandler<RuleCheckTargetFlatFooted>,
        ITargetRulebookHandler<RuleAttackWithWeapon>, ITargetRulebookSubscriber, ITurnBasedModeHandler
    {
        public BlueprintUnitFact RangedFeintFact;

        [JsonProperty]
        private int m_PerformerTurnsStarted;

        private UnitEntityData Performer
        {
            get { return Context == null ? null : Context.MaybeCaster; }
        }

        private bool Applies(UnitEntityData attacker, ItemEntityWeapon weapon)
        {
            UnitEntityData performer = Performer;
            bool ranged = performer != null && RangedFeintFact != null && performer.Descriptor.HasFact(RangedFeintFact);
            return weapon != null && GritFeatPolicy.FeintApplies(attacker != null && attacker == performer,
                weapon.Blueprint.IsMelee, ranged);
        }

        public void OnEventAboutToTrigger(RuleCheckTargetFlatFooted evt)
        {
            RuleAttackRoll roll = Rulebook.CurrentContext.AllEvents.LastOfType<RuleAttackRoll>();
            if (roll != null && Applies(evt.Initiator, roll.Weapon)) evt.ForceFlatFooted = true;
        }

        public void OnEventDidTrigger(RuleCheckTargetFlatFooted evt)
        {
        }

        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt)
        {
        }

        public void OnEventDidTrigger(RuleAttackWithWeapon evt)
        {
            if (evt != null && Applies(evt.Initiator, evt.Weapon)) Buff.Remove();
        }

        public void HandleTurnStarted(UnitEntityData unit)
        {
            UnitEntityData performer = Performer;
            if (Buff == null || unit == null || performer == null || !CombatController.IsInTurnBasedCombat()) return;
            var signal = unit == performer ? GritFeatPolicy.FeintTurnSignal.PerformerTurnStarted :
                GritFeatPolicy.FeintTurnSignal.OtherTurnStarted;
            if (GritFeatPolicy.FeintExpires(ref m_PerformerTurnsStarted, signal)) Buff.Remove();
        }

        public void HandleSurpriseRoundStarted()
        {
        }

        public void HandleRoundStarted(int round)
        {
        }

        public void HandleUnitControlChanged(UnitEntityData unit)
        {
        }

        public void HandleUnitNotSurprised(UnitEntityData unit, RuleSkillCheck perceptionCheck)
        {
        }
    }
}
