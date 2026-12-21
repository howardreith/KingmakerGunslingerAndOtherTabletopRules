using System;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerGunslinger.Blueprints;
using UnityEngine;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    internal sealed class BlackTentaclesBlueprintSet
    {
        internal BlueprintAbility Spell, BreakFree, Dismiss;
        internal BlueprintActivatableAbility KeepStruggling;
        internal BlueprintAbilityAreaEffect Area;
        internal BlueprintBuff Held, Terrain, StruggleMode, Control;
        internal Kingmaker.Blueprints.Items.Equipment.BlueprintItemEquipmentUsable Scroll;
    }

    internal static class BlackTentaclesBlueprints
    {
        internal const string Prefix = "KMG.Spells.BlackTentacles.";
        // Dispel Magic, whose icon Call of the Wild gives its "Dismiss Spell". The same command should look the same without that mod.
        internal const string DismissalIconSpell = "92681f181b507b34ea87018e8f7a528a";

        internal static BlackTentaclesBlueprintSet Register(LibraryScriptableObject library, BlueprintRegistry registry)
        {
            Sprite icon = ProjectAssetIcons.RequireIcon("black-tentacles");
            Sprite dismissal = BlueprintLibraryLookup.RequireExact<BlueprintAbility>(library, DismissalIconSpell, "native Dispel Magic").Icon;
            BlackTentaclesControl.FindSharedDismissal(library);
            // Call of the Wild's general command, where it exists, or this spell's own.
            bool shared = BlackTentaclesControl.SharedDismissal != null;
            string command = shared ? "Dismiss Spell" : "Dismiss Black Tentacles";
            // The provider can be present while this caster lacks its grant.
            string fallback = shared ? " If you don't have Dismiss Spell, use Dismiss Black Tentacles." : "";
            var set = new BlackTentaclesBlueprintSet();
            set.Terrain = registry.Register(Prefix + "Terrain", () => Buff("Terrain", "Black Tentacles - Difficult Terrain",
                "Writhing tentacles cover this ground. Moving through it costs twice as much.", icon,
                Ground(), Condition(UnitCondition.DifficultTerrain)));
            set.BreakFree = registry.Register(Prefix + "BreakFree", () => CreateBreakFree(icon));
            set.StruggleMode = registry.Register(Prefix + "KeepStruggling.Buff", () =>
            {
                BlueprintBuff marker = Buff("KeepStruggling.Buff", "Escape Grapple (Auto)", "Uses Escape Grapple in real time.", icon);
                BlueprintUnitFactAccess.HideBuffInUi(marker);
                return marker;
            });
            set.KeepStruggling = registry.Register(Prefix + "KeepStruggling", () => CreateKeepStruggling(icon, set.StruggleMode));
            set.Dismiss = registry.Register(Prefix + "Dismiss", () => CreateDismiss(dismissal));
            set.Control = registry.Register(Prefix + "Control", () => Buff("Control", "Black Tentacles",
                "Your Black Tentacles are still out. This shows when the last of them ends. Use " + command + " to end one sooner." + fallback,
                icon, shared ? (BlueprintComponent)Component<BlackTentaclesFallback>() : Grant(set.Dismiss)));
            set.Held = registry.Register(Prefix + "Held", () => Buff("Held", "Held by Black Tentacles",
                "You can't move, use two-handed weapons, reload a firearm, fight with two weapons or make attacks of opportunity. Casting a spell takes a " +
                "concentration check (DC 15 + the tentacles' caster level + the spell's level). You take -4 Dexterity and -2 on attack rolls and on combat " +
                "maneuvers other than grapples. The tentacles squeeze again at the start of each of their caster's turns. " +
                "Use Escape Grapple to try to break free.", icon,
                Condition(UnitCondition.CantMove), Condition(UnitCondition.DisableAttacksOfOpportunity),
                Stat(StatType.Dexterity, BlackTentaclesRules.DexterityPenalty),
                Stat(StatType.AdditionalAttackBonus, BlackTentaclesRules.AttackPenalty),
                Component<BlackTentaclesHold>(), Grant(set.BreakFree, set.KeepStruggling)));
            set.Area = registry.Register(Prefix + "Area", CreateArea);
            set.Spell = registry.Register(Prefix + "Spell", () => CreateSpell(icon, set.Area, command, fallback));
            set.Scroll = registry.Register(Prefix + "Scroll", () => BlackTentaclesAccess.CreateScroll(library, set.Spell, icon));
            return set;
        }

        private static BlueprintAbilityAreaEffect CreateArea()
        {
            var area = ScriptableObject.CreateInstance<BlueprintAbilityAreaEffect>();
            area.name = Name("Area");
            area.Shape = AreaEffectShape.Cylinder;
            area.Size = BlackTentaclesRules.RadiusFeet.Feet();
            area.AffectEnemies = true;
            area.AggroEnemies = true;
            area.AffectDead = false;
            area.IgnoreSleepingUnits = false;
            area.SpellResistance = false;
            area.Fx = new PrefabLink();
            area.ComponentsArray = Array.Empty<BlueprintComponent>();
            return area;
        }

        private static BlueprintAbility CreateSpell(Sprite icon, BlueprintAbilityAreaEffect area, string dismissal, string fallback)
        {
            BlueprintAbility spell = Ability("Spell", AbilityType.Spell, AbilityRange.Medium);
            spell.CanTargetPoint = true;
            spell.CanTargetSelf = spell.CanTargetFriends = spell.CanTargetEnemies = false;
            spell.EffectOnAlly = AbilityEffectOnUnit.Harmful;
            spell.EffectOnEnemy = AbilityEffectOnUnit.Harmful;
            spell.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Point;
            spell.AvailableMetamagic = Metamagic.Extend | Metamagic.Quicken | Metamagic.Reach | Metamagic.Maximize |
                Metamagic.Empower | Metamagic.Heighten;
            spell.LocalizedDuration = LocalizationService.Create(Prefix + "Spell.Duration", "1 round/level");
            spell.LocalizedSavingThrow = LocalizationService.Create(Prefix + "Spell.SavingThrow", "None");
            var school = Component<SpellComponent>();
            school.School = SpellSchool.Conjuration;
            var radius = Component<AbilityAoERadius>();
            SetField(radius, "m_Radius", BlackTentaclesRules.RadiusFeet.Feet());
            SetField(radius, "m_TargetType", Kingmaker.UnitLogic.Abilities.Components.TargetType.Any);
            var spawn = ScriptableObject.CreateInstance<BlackTentaclesSpawn>();
            spawn.Area = area;
            spell.ComponentsArray = new BlueprintComponent[] { school, radius, Component<BlackTentaclesAccessChecker>(), Run(spawn) };
            return Describe(spell, "Spell", "Black Tentacles",
                "Black tentacles fill a 20-foot radius with difficult terrain. They try to grapple every creature in the area, " +
                "including your allies, when you cast the spell, at the start of each of your turns and whenever a creature enters.\n" +
                "Flying creatures ignore the difficult terrain but can still be grabbed. " +
                "One d20 + your caster level + 5 is compared with each creature's Combat Maneuver Defense, with another +5 against a " +
                "creature already held. Each success deals 1d6 + 4 damage and holds the creature in place. A held creature can spend " +
                "a standard action to break free with a grapple or Mobility check of at least 15 + your caster level. It can be grabbed " +
                "again if it stays. You can end the spell early with " + dismissal + "." + fallback, icon);
        }

        private static BlueprintAbility CreateBreakFree(Sprite icon)
        {
            // Touch range with only the caster as target acts at once on the caster. Personal range would also offer the
            // engine's auto-use slot and could displace a player's chosen one.
            BlueprintAbility ability = Ability("BreakFree", AbilityType.Special, AbilityRange.Touch);
            ability.CanTargetSelf = true;
            ability.CanTargetPoint = ability.CanTargetFriends = ability.CanTargetEnemies = false;
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Immediate;
            ability.LocalizedDuration = LocalizationService.Create(Prefix + "BreakFree.Duration", "");
            ability.LocalizedSavingThrow = LocalizationService.Create(Prefix + "BreakFree.SavingThrow", "");
            ability.ComponentsArray = new BlueprintComponent[] {
                Component<BlackTentaclesHeldChecker>(), Run(ScriptableObject.CreateInstance<BlackTentaclesBreakFree>()) };
            return Describe(ability, "BreakFree", "Escape Grapple",
                "Spend a standard action to try to break a grapple. Against Black Tentacles, you need at least 15 + the spell's caster level on a grapple " +
                "check or a Mobility check, whichever gives you the better chance. Success frees you from this grapple. " +
                "The ground remains difficult terrain. While riding, you and your mount must both be free before you can ride away.", icon);
        }

        private static BlueprintActivatableAbility CreateKeepStruggling(Sprite icon, BlueprintBuff mode)
        {
            var toggle = ScriptableObject.CreateInstance<BlueprintActivatableAbility>();
            toggle.name = Name("KeepStruggling");
            toggle.Buff = mode;
            toggle.Group = ActivatableAbilityGroup.None;
            toggle.WeightInGroup = 1;
            // A newly granted switch starts on. The player can turn it off for this hold. Only the real-time
            // scheduler uses it, and it never occupies the player's autocast slot.
            toggle.IsOnByDefault = true;
            toggle.ActivationType = AbilityActivationType.Immediately;
            toggle.DeactivateImmediately = true;
            toggle.ComponentsArray = Array.Empty<BlueprintComponent>();
            toggle.ResourceAssetIds = Array.Empty<string>();
            return Describe(toggle, "KeepStruggling", "Escape Grapple (Auto)",
                "In real time, try to escape whenever you have a standard action. Your attack and spell orders come first. " +
                "This starts on each time you are grabbed. Turn it off to save your action. In turn-based combat you choose every attempt.", icon);
        }

        private static BlueprintAbility CreateDismiss(Sprite icon)
        {
            BlueprintAbility ability = Ability("Dismiss", AbilityType.Special, AbilityRange.Medium);
            ability.CanTargetPoint = true;
            ability.CanTargetSelf = ability.CanTargetFriends = ability.CanTargetEnemies = false;
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Point;
            ability.LocalizedDuration = LocalizationService.Create(Prefix + "Dismiss.Duration", "");
            ability.LocalizedSavingThrow = LocalizationService.Create(Prefix + "Dismiss.SavingThrow", "");
            ability.ComponentsArray = new BlueprintComponent[] {
                Component<BlackTentaclesDismissChecker>(), Run(ScriptableObject.CreateInstance<BlackTentaclesDismiss>()) };
            return Describe(ability, "Dismiss", "Dismiss Black Tentacles",
                "Spend a standard action to end one of your Black Tentacles. Point at the one you want gone. Where several overlap, the one " +
                "whose center is nearest is chosen. Where several lie on the same spot, move the pointer around their center to go through them. " +
                "The chosen one lights up and shows its time. You must be able to speak.", icon);
        }

        private static BlueprintAbility Ability(string key, AbilityType type, AbilityRange range)
        {
            var ability = ScriptableObject.CreateInstance<BlueprintAbility>();
            ability.name = Name(key);
            ability.Type = type;
            ability.Range = range;
            ability.ActionType = UnitCommand.CommandType.Standard;
            ability.SetIsFullRoundAction(false);
            ability.SpellResistance = false;
            ability.NeedEquipWeapons = false;
            ability.MaterialComponent = new BlueprintAbility.MaterialComponentData();
            ability.ResourceAssetIds = Array.Empty<string>();
            return ability;
        }

        private static BlueprintBuff Buff(string key, string title, string text, Sprite icon, params BlueprintComponent[] components)
        {
            var buff = ScriptableObject.CreateInstance<BlueprintBuff>();
            buff.name = Name(key);
            // One instance per field; the source area's identity tells them apart.
            buff.Stacking = StackingType.Stack;
            BlueprintUnitFactAccess.UseEmptyBuffEffects(buff);
            buff.ComponentsArray = components;
            return Describe(buff, key, title, text, icon);
        }

        private static T Describe<T>(T blueprint, string key, string title, string text, Sprite icon)
            where T : Kingmaker.Blueprints.Facts.BlueprintUnitFact
        {
            BlueprintUnitFactAccess.Resolve().Configure(blueprint, LocalizationService.Create(Prefix + key + ".Name", title),
                LocalizationService.Create(Prefix + key + ".Description", text), icon);
            // Saved buffs find their components by name, so each one needs a stable, distinct name.
            for (int i = 0; i < blueprint.ComponentsArray.Length; i++)
                blueprint.ComponentsArray[i].name = "$KMG_BlackTentacles_" + key + "_" + i + "_" + blueprint.ComponentsArray[i].GetType().Name;
            return blueprint;
        }

        private static AbilityEffectRunAction Run(GameAction action)
        {
            var effect = Component<AbilityEffectRunAction>();
            effect.Actions = new ActionList { Actions = new[] { action } };
            return effect;
        }

        private static AddFacts Grant(params Kingmaker.Blueprints.Facts.BlueprintUnitFact[] facts)
        {
            var grant = Component<AddFacts>();
            grant.Facts = facts;
            return grant;
        }

        private static AddCondition Condition(UnitCondition condition)
        {
            var value = Component<AddCondition>();
            value.Condition = condition;
            return value;
        }

        private static AddStatBonus Stat(StatType stat, int amount)
        {
            var value = Component<AddStatBonus>();
            value.Stat = stat;
            value.Value = amount;
            value.Descriptor = ModifierDescriptor.UntypedStackable;
            return value;
        }

        // Only the terrain is a Ground effect. The held state must not inherit that descriptor, or a creature immune to
        // difficult ground would also be immune to the grapple.
        private static SpellDescriptorComponent Ground()
        {
            var value = Component<SpellDescriptorComponent>();
            value.Descriptor = SpellDescriptor.Ground;
            return value;
        }

        private static T Component<T>() where T : BlueprintComponent { return ScriptableObject.CreateInstance<T>(); }

        private static string Name(string key) { return (Prefix + key).Replace('.', '_'); }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException(target.GetType().FullName, name);
            field.SetValue(target, value);
        }
    }
}
