using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Designers.Mechanics.EquipmentEnchants;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Designers.Mechanics.WeaponEnchants;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Diagnostics;
using TurnBased.Controllers;

namespace KingmakerGunslinger.Graveslinger
{
    /// <summary>What the Graveslinger's features do to a target, always about one exact shot.</summary>
    internal static class GraveslingerCombat
    {
        internal static bool IsUndead(UnitEntityData unit)
        {
            return unit != null && GraveslingerBlueprints.Undead != null && unit.Descriptor.HasFact(GraveslingerBlueprints.Undead);
        }

        /// <summary>The subtype, or anything else that gives a creature the incorporeal defense.</summary>
        internal static bool IsIncorporeal(UnitEntityData unit)
        {
            if (unit == null) return false;
            if (GraveslingerBlueprints.Incorporeal != null && unit.Descriptor.HasFact(GraveslingerBlueprints.Incorporeal)) return true;
            return unit.Descriptor.Progression.Features.Enumerable.Any(fact => fact.Active && HasDefense(fact.Blueprint)) ||
                unit.Buffs.Enumerable.Any(fact => fact.Active && HasDefense(fact.Blueprint));
        }

        private static bool HasDefense(BlueprintScriptableObject blueprint)
        {
            return blueprint != null && blueprint.ComponentsArray != null && blueprint.ComponentsArray.Any(value => value is AddIncorporealDamageDivisor);
        }

        private static bool Has(UnitEntityData unit, BlueprintFeature feature)
        {
            return unit != null && feature != null && unit.Descriptor.HasFact(feature);
        }

        /// <summary>After a live hit has dealt its damage: the anchor and, on a confirmed critical hit, the stagger.</summary>
        internal static void AfterResolve(RuleAttackWithWeaponResolve resolve)
        {
            RuleAttackWithWeapon attack = resolve == null ? null : resolve.AttackWithWeapon;
            if (!GhostbaneRuntime.IsGhostbane(attack) || attack.AttackRoll == null) return;
            UnitEntityData shooter = attack.Initiator, target = attack.Target;
            bool hit = attack.AttackRoll.IsHit, undead = IsUndead(target), alive = target != null && !target.Descriptor.State.IsDead;
            if (GraveslingerPolicy.Anchors(true, hit, Has(shooter, GraveslingerBlueprints.Anchor), undead && IsIncorporeal(target), alive))
            {
                var save = new RuleSavingThrow(target, SavingThrowType.Will,
                    GhostbaneRules.AnchorDc(GraveslingerBlueprints.Level(shooter.Descriptor), shooter.Stats.Wisdom.Bonus)) { Reason = attack };
                Rulebook.Trigger(save);
                if (!save.IsPassed) Apply(shooter, target, GraveslingerBlueprints.Anchored, GhostbaneRules.AnchorRounds);
            }
            if (GraveslingerPolicy.Staggers(true, hit, attack.AttackRoll.IsCriticalConfirmed, Has(shooter, GraveslingerBlueprints.Stagger), undead, alive))
                Apply(shooter, target, GraveslingerBlueprints.Staggered, GhostbaneRules.StaggerRounds);
        }

        private static void Apply(UnitEntityData shooter, UnitEntityData target, BlueprintBuff buff, int rounds)
        {
            target.Descriptor.AddBuff(buff, shooter, new Rounds(rounds).Seconds);
        }

        /// <summary>Whether Undead Hunter counts for this exact attack.</summary>
        internal static bool AddsBane(RulebookEvent shot, UnitEntityData shooter, UnitEntityData target, ItemEntityWeapon weapon)
        {
            if (!GhostbaneRuntime.IsGhostbane(shot) || weapon == null) return false;
            return GraveslingerPolicy.AddsBane(true, Has(shooter, GraveslingerBlueprints.Hunter), IsUndead(target), IsBane(weapon, shooter, target),
                weapon.Enchantments.Any(value => value.Blueprint.ComponentsArray != null && value.Blueprint.ComponentsArray.Any(component => component is SuppressBane)));
        }

        // The weapon's own bane, asked with the game's own conditions.
        private static bool IsBane(ItemEntityWeapon weapon, UnitEntityData shooter, UnitEntityData target)
        {
            foreach (ItemEnchantment enchantment in weapon.Enchantments)
                foreach (BlueprintComponent component in enchantment.Blueprint.ComponentsArray ?? new BlueprintComponent[0])
                {
                    var bonus = component as WeaponConditionalEnhancementBonus;
                    var dice = component as WeaponConditionalDamageDice;
                    if ((bonus == null || !bonus.IsBane) && (dice == null || !dice.IsBane)) continue;
                    ConditionsChecker conditions = bonus != null ? bonus.Conditions : dice.Conditions;
                    bool wielder = bonus != null ? bonus.CheckWielder : dice.CheckWielder;
                    if (conditions == null) return true;
                    if (enchantment.Context == null) continue;
                    using (enchantment.Context.GetDataScope(wielder ? shooter : target))
                        if (conditions.Check(null)) return true;
                }
            return false;
        }

        /// <summary>The damage of a semicorporeal target in place of the incorporeal defense. Other defenses still come after it.</summary>
        internal static bool Settle(RuleCalculateDamage rule)
        {
            if (rule == null || rule.Target == null || GraveslingerBlueprints.Anchored == null ||
                Deeds.BuffScan.First(rule.Target.Buffs, GraveslingerBlueprints.Anchored) == null) return false;
            DamageBundle bundle = rule.DamageBundle;
            AbilityData ability = rule.ParentRule == null || rule.ParentRule.Reason == null ? null : rule.ParentRule.Reason.Ability;
            bool magicWeapon = bundle.OfType<PhysicalDamage>().Any(value => value.EnchantmentTotal > 0);
            bool magicAbility = ability != null && bundle.Weapon == null && (ability.Blueprint.Type == AbilityType.Spell ||
                ability.Blueprint.Type == AbilityType.SpellLike || ability.Blueprint.Type == AbilityType.Supernatural);
            bool nonmagicalAttack = bundle.Weapon != null || ability != null && ability.Blueprint.Type == AbilityType.Extraordinary;
            foreach (BaseDamage damage in bundle)
            {
                // Energy that a weapon adds is the magic of that weapon, whatever its own bonus is.
                bool physical = damage is PhysicalDamage, energyOnWeapon = damage is EnergyDamage && bundle.Weapon != null;
                switch (GraveslingerPolicy.Share((damage.Reality & DamageRealityType.Ghost) != 0, physical, magicWeapon || energyOnWeapon, magicAbility, nonmagicalAttack))
                {
                    case AnchoredShare.Half: damage.Half = true; break;
                }
            }
            return true;
        }
    }

    /// <summary>
    /// A live Ghostbane shot counts as ghost touch against incorporeal undead. From level 11 it is also bane against undead. Both are
    /// put on this shot's damage as the game's own enchantments do it, before damage is worked out.
    /// </summary>
    internal sealed class GhostbaneShotLogic : RuleInitiatorLogicComponent<RulePrepareDamage>, IInitiatorRulebookHandler<RuleCalculateAttackBonus>
    {
        public override void OnEventAboutToTrigger(RulePrepareDamage evt)
        {
            RuleAttackRoll roll = evt.ParentRule.AttackRoll;
            RuleAttackWithWeapon attack = roll == null ? null : roll.RuleAttackWithWeapon;
            BaseDamage weapon = evt.DamageBundle.WeaponDamage;
            if (weapon == null || !GhostbaneRuntime.IsGhostbane(attack) || !ReferenceEquals(evt.DamageBundle.Weapon, attack.Weapon)) return;
            if (GraveslingerCombat.IsUndead(evt.Target) && GraveslingerCombat.IsIncorporeal(evt.Target)) weapon.Reality |= DamageRealityType.Ghost;
            if (!GraveslingerCombat.AddsBane(attack, evt.Initiator, evt.Target, attack.Weapon)) return;
            weapon.AddBonus(GhostbaneRules.BaneEnhancement);
            var physical = weapon as PhysicalDamage;
            if (physical != null)
            {
                physical.Enchantment += GhostbaneRules.BaneEnhancement;
                physical.EnchantmentTotal += GhostbaneRules.BaneEnhancement;
            }
            // The extra dice are the same bullet: same kind, same magic, same reality. Like the game's own bane dice, a critical hit does not multiply them.
            BaseDamage bane = weapon.CreateTypeDescription().GetDamageDescriptor(new DiceFormula(2, DiceType.D6), 0).CreateDamage();
            bane.Reality = weapon.Reality;
            var extra = bane as PhysicalDamage;
            if (physical != null && extra != null)
            {
                extra.Enchantment = physical.Enchantment;
                extra.EnchantmentTotal = physical.EnchantmentTotal;
            }
            evt.DamageBundle.Add(bane);
        }

        public override void OnEventDidTrigger(RulePrepareDamage evt) { }

        /// <summary>The attack bonus is asked inside the attack roll it belongs to. Asked outside one, there is no shot yet.</summary>
        public void OnEventAboutToTrigger(RuleCalculateAttackBonus evt)
        {
            RulebookEventContext context = Rulebook.CurrentContext;
            RuleAttackRoll roll = context == null ? null : context.AllEvents.OfType<RuleAttackRoll>().LastOrDefault();
            if (roll == null || !ReferenceEquals(roll.Initiator, evt.Initiator) || !ReferenceEquals(roll.Target, evt.Target) || !ReferenceEquals(roll.Weapon, evt.Weapon)) return;
            if (GraveslingerCombat.AddsBane((RulebookEvent)roll.RuleAttackWithWeapon ?? roll, evt.Initiator, evt.Target, evt.Weapon))
                evt.AddBonus(GhostbaneRules.BaneEnhancement, Fact);
        }

        public void OnEventDidTrigger(RuleCalculateAttackBonus evt) { }
    }

    /// <summary>
    /// While a creature is semicorporeal, its own incorporeal defense steps back and its damage is settled here. The defense itself is
    /// never removed, so it is whole again when the effect ends, in whatever way that happens.
    /// </summary>
    [HarmonyPatch(typeof(AddIncorporealDamageDivisor), "OnEventAboutToTrigger", new[] { typeof(RuleCalculateDamage) })]
    internal static class EctoplasmicAnchorDefensePatch
    {
        private static bool Prefix(RuleCalculateDamage __0)
        {
            try { return !GraveslingerCombat.Settle(__0); }
            catch (Exception exception)
            {
                GhostbanePreparation.Fault("anchor.damage-failed", "The target's own incorporeal defense is used.", exception);
                return true;
            }
        }
    }

    /// <summary>
    /// Supernatural Awareness. The game has a surprise round only in turn-based combat: whoever rolls initiative in it and did not begin
    /// it loses the round. A Graveslinger with grit is put among the ones who began it when incorporeal undead are among them. The game
    /// then gives them the one action of a surprise round. Any other ambush is left alone.
    /// </summary>
    [HarmonyPatch(typeof(CombatController), "HandleUnitRollsInitiative")]
    internal static class SupernaturalAwarenessPatch
    {
        private static readonly FieldInfo Surprise = Field(typeof(CombatController), "m_HasSurpriseRound"), Units = Field(typeof(CombatController), "m_Units");
        private static readonly Type Info = typeof(CombatController).GetNestedType("TBUnitInfo", BindingFlags.Public | BindingFlags.NonPublic);
        private static readonly FieldInfo Unit = Field(Info, "Unit"), Surprising = Field(Info, "Surprising");

        internal static void VerifyContract()
        {
            if (Surprise == null || Units == null || Unit == null || Surprising == null)
                throw new MissingFieldException("The native surprise round changed.");
        }

        private static void Prefix(CombatController __instance, RuleInitiativeRoll __0)
        {
            try
            {
                UnitEntityData unit = __0 == null ? null : __0.Initiator;
                if (unit == null || GraveslingerBlueprints.Awareness == null || !CombatController.IsInTurnBasedCombat() ||
                    !unit.Descriptor.HasFact(GraveslingerBlueprints.Awareness)) return;
                object own = null;
                bool begins = false;
                foreach (object value in (IEnumerable)Units.GetValue(__instance))
                {
                    var other = (UnitEntityData)Unit.GetValue(value);
                    if (ReferenceEquals(other, unit)) own = value;
                    else if (other != null && (bool)Surprising.GetValue(value) && other.IsEnemy(unit) &&
                        GraveslingerCombat.IsUndead(other) && GraveslingerCombat.IsIncorporeal(other)) begins = true;
                }
                if (own == null || !GraveslingerPolicy.ActsInSurprise(true, unit.Descriptor.Resources.GetResourceAmount(BlueprintBootstrap.GunslingerClass.Grit.Resource),
                        (bool)Surprise.GetValue(__instance) && __instance.RoundNumber == 0, (bool)Surprising.GetValue(own), begins)) return;
                Surprising.SetValue(own, true);
                NativeCombatLog.Publish("graveslinger", "awareness-log.failed", unit.CharacterName + " senses the dead and can act in the surprise round.",
                    "The character acts in the surprise round.");
            }
            catch (Exception exception) { GhostbanePreparation.Fault("awareness.failed", "The surprise round goes on without Supernatural Awareness.", exception); }
        }

        private static FieldInfo Field(Type type, string name)
        {
            return type == null ? null : type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        }
    }
}
