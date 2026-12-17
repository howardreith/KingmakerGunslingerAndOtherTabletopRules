using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.ResourceLinks;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerGunslinger.Blueprints;
using UnityEngine;

namespace KingmakerGunslinger.ElementalRaces
{
    internal static class ElementalFeatBlueprintFactory
    {
        private const string SmallWaterElementalSummonAbilityGuid =
            "107788f47c4481f4db6da06498b28270";
        private const string SmallWaterElementalUnitGuid =
            "56372b0a2749c224392a5ee74105c534";
        private const BindingFlags PrivateInstance = BindingFlags.Instance |
            BindingFlags.NonPublic;

        internal static ElementalFeatBlueprintSet Register(
            LibraryScriptableObject library, BlueprintRegistry registry,
            ElementalRaceBlueprintSet races)
        {
            if (library == null) throw new ArgumentNullException("library");
            if (registry == null) throw new ArgumentNullException("registry");
            if (races == null) throw new ArgumentNullException("races");
            Sprite icon = races.Ifrit.SlaAbility.Icon;
            if (icon == null)
                throw new InvalidOperationException(
                    "Elemental feat publication requires a qualified native icon.");

            var registered = new List<BlueprintScriptableObject>();
            BlueprintBuff strikeBuff = Add(registered, registry.Register<
                BlueprintBuff>(ElementalRaceIdentityCatalog.ElementalStrikeBuff,
                    () => CreateBuff(ElementalRaceIdentityCatalog
                        .ElementalStrikeBuff, "Elemental Strike",
                        "Your weapon hits deal 1 extra point of energy damage, plus 1 per five character levels (maximum 5). Ifrits deal fire damage, oreads acid, sylphs electricity and undines cold.", icon)));
            ConfigureElementalStrike(strikeBuff, races);
            BlueprintAbility strikeAbility = Add(registered, registry.Register<
                BlueprintAbility>(ElementalRaceIdentityCatalog
                    .ElementalStrikeAbility, () => CreateBuffAbility(
                        ElementalRaceIdentityCatalog.ElementalStrikeAbility,
                        "Elemental Strike", Description(
                            ElementalFeatId.ElementalStrike),
                        UnitCommand.CommandType.Swift, strikeBuff, icon)));

            BlueprintWeaponEnchantment scorchingEnchantment = Add(registered,
                registry.Register<BlueprintWeaponEnchantment>(
                    ElementalRaceIdentityCatalog.ScorchingWeaponsEnchantment,
                    CreateEnchantment));
            BlueprintBuff scorchingBuff = Add(registered, registry.Register<
                BlueprintBuff>(ElementalRaceIdentityCatalog.ScorchingWeaponsBuff,
                    () => CreateBuff(ElementalRaceIdentityCatalog
                        .ScorchingWeaponsBuff, "Scorching Weapons",
                        "The metal weapons you heated deal 1 extra point of fire damage on a hit, or 1d6 with Inner Flame. This benefit does not stack with other fire damage on the attack.", icon)));
            BlueprintAbility scorchingAbility = Add(registered,
                registry.Register<BlueprintAbility>(
                    ElementalRaceIdentityCatalog.ScorchingWeaponsAbility,
                    () => CreateAbility(ElementalRaceIdentityCatalog
                        .ScorchingWeaponsAbility, "Scorching Weapons",
                        Description(ElementalFeatId.ScorchingWeapons),
                        UnitCommand.CommandType.Swift, AbilityType.Extraordinary,
                        AbilityRange.Personal, icon)));

            BlueprintBuff auraBuff = Add(registered, registry.Register<
                BlueprintBuff>(ElementalRaceIdentityCatalog.BlazingAuraBuff,
                    () => CreateBuff(ElementalRaceIdentityCatalog
                        .BlazingAuraBuff, "Blazing Aura",
                        "For 1 round, each other conscious creature, friend or foe, that begins its turn within 5 feet of you takes 1d6 fire damage.", icon)));
            BlueprintAbility auraAbility = Add(registered, registry.Register<
                BlueprintAbility>(ElementalRaceIdentityCatalog.BlazingAuraAbility,
                    () => CreateBuffAbility(ElementalRaceIdentityCatalog
                        .BlazingAuraAbility, "Blazing Aura", Description(
                            ElementalFeatId.BlazingAura),
                        UnitCommand.CommandType.Free, auraBuff, icon)));
            BlueprintBuff wingsBuff = Add(registered, registry.Register<
                BlueprintBuff>(ElementalRaceIdentityCatalog.WingsOfAirBuff,
                    () => CreateWingsBuff(icon)));

            BlueprintAbility hydraulicBullRush = Add(registered,
                registry.Register<BlueprintAbility>(ElementalRaceIdentityCatalog
                    .HydraulicBullRushAbility, () => CreateHydraulicVariant(
                        ElementalRaceIdentityCatalog.HydraulicBullRushAbility,
                        "Hydraulic Maneuver — Bull Rush", icon)));
            BlueprintAbility hydraulicDisarm = Add(registered,
                registry.Register<BlueprintAbility>(ElementalRaceIdentityCatalog
                    .HydraulicDisarmAbility, () => CreateHydraulicVariant(
                        ElementalRaceIdentityCatalog.HydraulicDisarmAbility,
                        "Hydraulic Maneuver — Disarm", icon)));
            BlueprintAbility hydraulicTrip = Add(registered,
                registry.Register<BlueprintAbility>(ElementalRaceIdentityCatalog
                    .HydraulicTripAbility, () => CreateHydraulicVariant(
                        ElementalRaceIdentityCatalog.HydraulicTripAbility,
                        "Hydraulic Maneuver — Trip", icon)));
            BlueprintAbility hydraulicDirtyTrick = Add(registered,
                registry.Register<BlueprintAbility>(ElementalRaceIdentityCatalog
                    .HydraulicDirtyTrickBlindAbility,
                    () => CreateHydraulicVariant(ElementalRaceIdentityCatalog
                        .HydraulicDirtyTrickBlindAbility,
                        "Hydraulic Maneuver — Dirty Trick (Blind)", icon)));
            BlueprintAbility[] variants = { hydraulicBullRush, hydraulicDisarm,
                hydraulicTrip, hydraulicDirtyTrick };
            BlueprintAbility hydraulicParent = Add(registered,
                registry.Register<BlueprintAbility>(ElementalRaceIdentityCatalog
                    .HydraulicManeuverAbility, () => CreateVariantParent(
                        ElementalRaceIdentityCatalog.HydraulicManeuverAbility,
                        "Hydraulic Maneuver", Description(
                            ElementalFeatId.HydraulicManeuver), variants, icon)));
            foreach (BlueprintAbility variant in variants)
                variant.Parent = hydraulicParent;

            BlueprintAbility tritonPortal = Add(registered,
                registry.Register<BlueprintAbility>(ElementalRaceIdentityCatalog
                    .TritonPortalAbility, () => CreatePointAbility(
                        ElementalRaceIdentityCatalog.TritonPortalAbility,
                        "Triton Portal", Description(
                            ElementalFeatId.TritonPortal),
                        UnitCommand.CommandType.Standard, icon)));
            tritonPortal.SetIsFullRoundAction(true);

            var facts = new Dictionary<ElementalFeatId, BlueprintUnitFact>
            {
                { ElementalFeatId.ElementalStrike, strikeAbility },
                { ElementalFeatId.ScorchingWeapons, scorchingAbility },
                { ElementalFeatId.BlazingAura, auraAbility },
                { ElementalFeatId.HydraulicManeuver, hydraulicParent },
                { ElementalFeatId.TritonPortal, tritonPortal }
            };
            var features = new Dictionary<ElementalFeatId, BlueprintFeature>();
            foreach (ElementalFeatDefinition definition in
                ElementalFeatPolicy.Ordered())
            {
                BlueprintUnitFact granted;
                facts.TryGetValue(definition.Id, out granted);
                BlueprintFeature feature = Add(registered, registry.Register<
                    BlueprintFeature>(FeatureSymbol(definition.Id), () =>
                        CreateFeature(definition, races, features, granted,
                            FeatureIcon(definition, races, icon))));
                features.Add(definition.Id, feature);
            }
            ConfigureWingsFeature(features[ElementalFeatId.WingsOfAir],
                wingsBuff);
            ConfigureTransientFeature(
                features[ElementalFeatId.ElementalStrike], false);
            ConfigureScorchingWeapons(
                features[ElementalFeatId.ScorchingWeapons],
                features[ElementalFeatId.InnerFlame], scorchingAbility,
                scorchingBuff, scorchingEnchantment, races.Ifrit.Race);
            ConfigureBlazingAura(auraAbility, auraBuff, scorchingBuff,
                races.Ifrit.Race);
            ConfigureFiresight(features[ElementalFeatId.Firesight]);
            ConfigureAiryStep(features[ElementalFeatId.AiryStep],
                features[ElementalFeatId.WingsOfAir]);
            ConfigureInnerBreath(features[ElementalFeatId.InnerBreath]);
            ConfigureHydraulicManeuver(
                features[ElementalFeatId.HydraulicManeuver], variants,
                races.Undine);
            ConfigureTritonPortal(library,
                features[ElementalFeatId.TritonPortal], tritonPortal,
                races.Undine);
            ElementalFeatTransientRuntime.Configure(
                features[ElementalFeatId.ElementalStrike],
                features[ElementalFeatId.ScorchingWeapons], strikeAbility,
                scorchingAbility, strikeBuff, scorchingBuff,
                scorchingEnchantment, races);

            if (scorchingEnchantment.ComponentsArray == null ||
                registered.Count != ElementalRaceIdentityCatalog
                    .FeatIdentityCount)
                throw new InvalidOperationException(
                    "Elemental feat subsidiary registration drifted.");
            foreach (BlueprintScriptableObject blueprint in registered)
                ElementalComponentIdentity.Prepare(blueprint);
            return new ElementalFeatBlueprintSet(features, registered);
        }

        private static T Add<T>(ICollection<BlueprintScriptableObject> all,
            T value) where T : BlueprintScriptableObject
        {
            all.Add(value);
            return value;
        }

        private static BlueprintFeature CreateFeature(
            ElementalFeatDefinition definition, ElementalRaceBlueprintSet races,
            IDictionary<ElementalFeatId, BlueprintFeature> prior,
            BlueprintUnitFact granted, Sprite icon)
        {
            var result = ScriptableObject.CreateInstance<BlueprintFeature>();
            result.name = InternalName(FeatureSymbol(definition.Id));
            result.Ranks = 1;
            result.IsClassFeature = false;
            result.HideInUI = false;
            result.Groups = definition.IsCombat
                ? new[] { FeatureGroup.Feat, FeatureGroup.CombatFeat }
                : new[] { FeatureGroup.Feat };
            var components = new List<BlueprintComponent>();
            BlueprintRace[] allowed = definition.AllowedRaces.Select(value =>
                Race(races, value)).ToArray();
            foreach (BlueprintRace race in allowed)
                components.Add(FeaturePrerequisite(race, allowed.Length == 1
                    ? Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite
                        .GroupType.All
                    : Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite
                        .GroupType.Any));
            foreach (ElementalFeatId prerequisite in definition.RequiredFeats)
                components.Add(FeaturePrerequisite(prior[prerequisite],
                    Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite
                        .GroupType.All));
            if (definition.MinimumCharacterLevel > 0)
            {
                var level = ScriptableObject.CreateInstance<
                    PrerequisiteCharacterLevel>();
                level.Level = definition.MinimumCharacterLevel;
                level.Group = Kingmaker.Blueprints.Classes.Prerequisites
                    .Prerequisite.GroupType.All;
                components.Add(level);
            }
            if (definition.RequiresHydraulicPush)
                components.Add(FeaturePrerequisite(races.Undine.SlaFeature,
                    Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite
                        .GroupType.All));
            if (granted != null)
            {
                var add = ScriptableObject.CreateInstance<AddFacts>();
                add.Facts = new[] { granted };
                add.DoNotRestoreMissingFacts = false;
                components.Add(add);
            }
            result.ComponentsArray = components.ToArray();
            BlueprintUnitFactAccess.Resolve().Configure(result,
                LocalizationService.Create("KMG.ElementalRaces.Feats." +
                    definition.Id + ".Name", definition.Name),
                LocalizationService.Create("KMG.ElementalRaces.Feats." +
                    definition.Id + ".Description", Description(definition.Id)),
                icon);
            return result;
        }

        private static PrerequisiteFeature FeaturePrerequisite(
            BlueprintFeature feature,
            Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite.GroupType
                group)
        {
            var result = ScriptableObject.CreateInstance<PrerequisiteFeature>();
            result.Feature = feature;
            result.Group = group;
            return result;
        }

        private static BlueprintAbility CreateBuffAbility(string symbol,
            string name, string description, UnitCommand.CommandType action,
            BlueprintBuff buff, Sprite icon)
        {
            BlueprintAbility result = CreateAbility(symbol, name, description,
                action, AbilityType.Extraordinary, AbilityRange.Personal, icon);
            var apply = ScriptableObject.CreateInstance<ContextActionApplyBuff>();
            apply.Buff = buff;
            apply.DurationValue = new ContextDurationValue
            {
                Rate = DurationRate.Rounds,
                DiceType = Kingmaker.RuleSystem.DiceType.Zero,
                DiceCountValue = 0,
                BonusValue = 1
            };
            apply.IsFromSpell = false;
            apply.IsNotDispelable = true;
            apply.ToCaster = true;
            var effect = ScriptableObject.CreateInstance<AbilityEffectRunAction>();
            effect.Actions = new ActionList { Actions = new GameAction[] { apply } };
            result.ComponentsArray = new BlueprintComponent[] { effect };
            return result;
        }

        private static BlueprintAbility CreateHydraulicVariant(string symbol,
            string name, Sprite icon)
        {
            BlueprintAbility result = CreateAbility(symbol, name,
                "Spend your one use of Hydraulic Push per rest to attempt " +
                    (symbol == ElementalRaceIdentityCatalog.HydraulicBullRushAbility ? "a bull rush" :
                     symbol == ElementalRaceIdentityCatalog.HydraulicDisarmAbility ? "a disarm" :
                     symbol == ElementalRaceIdentityCatalog.HydraulicTripAbility ? "a trip" : "a dirty trick to blind the target") +
                    " against an enemy at close range. Your CMB equals your character level plus the highest of your Intelligence, Wisdom and Charisma modifiers. Spell resistance applies.",
                UnitCommand.CommandType.Standard, AbilityType.SpellLike,
                AbilityRange.Close, icon);
            result.CanTargetSelf = false;
            result.CanTargetEnemies = true;
            result.EffectOnAlly = AbilityEffectOnUnit.None;
            result.EffectOnEnemy = AbilityEffectOnUnit.Harmful;
            result.SpellResistance = true;
            return result;
        }

        private static BlueprintAbility CreateVariantParent(string symbol,
            string name, string description, BlueprintAbility[] variants,
            Sprite icon)
        {
            BlueprintAbility result = CreateAbility(symbol, name, description,
                UnitCommand.CommandType.Standard, AbilityType.SpellLike,
                AbilityRange.Close, icon);
            var component = ScriptableObject.CreateInstance<AbilityVariants>();
            component.Variants = (BlueprintAbility[])variants.Clone();
            result.ComponentsArray = new BlueprintComponent[] { component };
            return result;
        }

        private static BlueprintAbility CreatePointAbility(string symbol,
            string name, string description, UnitCommand.CommandType action,
            Sprite icon)
        {
            BlueprintAbility result = CreateAbility(symbol, name, description,
                action, AbilityType.SpellLike, AbilityRange.Close, icon);
            result.CanTargetSelf = false;
            result.CanTargetPoint = true;
            result.EffectOnAlly = AbilityEffectOnUnit.None;
            return result;
        }

        private static BlueprintAbility CreateAbility(string symbol,
            string name, string description, UnitCommand.CommandType action,
            AbilityType type, AbilityRange range, Sprite icon)
        {
            var result = ScriptableObject.CreateInstance<BlueprintAbility>();
            result.name = InternalName(symbol);
            result.Type = type;
            result.Parent = null;
            result.Hidden = false;
            result.ActionBarAutoFillIgnored = false;
            result.Range = range;
            result.CanTargetSelf = true;
            result.CanTargetFriends = false;
            result.CanTargetEnemies = false;
            result.CanTargetPoint = false;
            result.SpellResistance = false;
            result.NeedEquipWeapons = false;
            result.EffectOnAlly = AbilityEffectOnUnit.Helpful;
            result.EffectOnEnemy = AbilityEffectOnUnit.None;
            result.ActionType = action;
            result.Animation = UnitAnimationActionCastSpell.CastAnimationStyle
                .Immediate;
            result.MaterialComponent = new BlueprintAbility
                .MaterialComponentData();
            result.ResourceAssetIds = Array.Empty<string>();
            result.ComponentsArray = Array.Empty<BlueprintComponent>();
            result.LocalizedDuration = LocalizationService.Create(
                symbol == ElementalRaceIdentityCatalog.HydraulicManeuverAbility
                    ? "KMG.ElementalRaces.Feats.HydraulicManeuver.Duration" : "KMG.ElementalRaces.Feats.Duration",
                symbol == ElementalRaceIdentityCatalog.HydraulicManeuverAbility ? "Instantaneous" : "1 round");
            result.LocalizedSavingThrow = LocalizationService.Create(
                "KMG.ElementalRaces.Feats.SavingThrow", "None");
            BlueprintUnitFactAccess.Resolve().Configure(result,
                LocalizationService.Create(symbol + ".Name", name),
                LocalizationService.Create(symbol + ".Description",
                    description), icon);
            return result;
        }

        private static BlueprintBuff CreateBuff(string symbol, string name,
            string description, Sprite icon)
        {
            var result = ScriptableObject.CreateInstance<BlueprintBuff>();
            result.name = InternalName(symbol);
            result.IsClassFeature = false;
            result.Stacking = StackingType.Replace;
            result.ComponentsArray = Array.Empty<BlueprintComponent>();
            result.FxOnStart = new PrefabLink();
            result.FxOnRemove = new PrefabLink();
            result.ResourceAssetIds = Array.Empty<string>();
            BlueprintUnitFactAccess.Resolve().Configure(result,
                LocalizationService.Create(symbol + ".Name", name),
                LocalizationService.Create(symbol + ".Description",
                    description), icon);
            return result;
        }

        private static void ConfigureElementalStrike(BlueprintBuff buff,
            ElementalRaceBlueprintSet races)
        {
            if (buff == null || races == null)
                throw new ArgumentNullException();
            var damage = ScriptableObject.CreateInstance<
                ElementalStrikeDamage>();
            damage.Ifrit = races.Ifrit.Race;
            damage.Oread = races.Oread.Race;
            damage.Sylph = races.Sylph.Race;
            damage.Undine = races.Undine.Race;
            var persistence = ScriptableObject.CreateInstance<
                ElementalStrikeTransientBuffController>();
            buff.ComponentsArray = new BlueprintComponent[]
                { damage, persistence };
        }

        private static void ConfigureTransientFeature(BlueprintFeature feature,
            bool scorchingWeapons)
        {
            if (feature == null) throw new ArgumentNullException("feature");
            var controller = ScriptableObject.CreateInstance<
                ElementalFeatTransientFeatureController>();
            controller.ScorchingWeapons = scorchingWeapons;
            feature.ComponentsArray = (feature.ComponentsArray ??
                Array.Empty<BlueprintComponent>()).Where(value =>
                    !(value is ElementalFeatTransientFeatureController))
                .Concat(new BlueprintComponent[] { controller }).ToArray();
        }

        private static BlueprintBuff CreateWingsBuff(Sprite icon)
        {
            BlueprintBuff result = CreateBuff(ElementalRaceIdentityCatalog
                .WingsOfAirBuff, "Wings of Air",
                "While wearing light armor or no armor, you gain a +3 dodge bonus to AC against melee attacks and ignore difficult terrain and ground effects.", icon);
            var armorClass = ScriptableObject.CreateInstance<
                ACBonusAgainstAttacks>();
            armorClass.AgainstMeleeOnly = true;
            armorClass.AgainstRangedOnly = false;
            armorClass.ArmorClassBonus = 3;
            armorClass.CheckArmorCategory = false;
            armorClass.Descriptor = ModifierDescriptor.Dodge;
            armorClass.NoShield = false;
            armorClass.NotArmorCategory = Array.Empty<
                ArmorProficiencyGroup>();
            armorClass.NotTouch = false;
            armorClass.OnlyAttacksOfOpportunity = false;

            var terrain = ScriptableObject.CreateInstance<
                AddConditionImmunity>();
            terrain.Condition = UnitCondition.DifficultTerrain;
            var ground = ScriptableObject.CreateInstance<
                BuffDescriptorImmunity>();
            ground.CheckFact = false;
            ground.Descriptor = SpellDescriptor.Ground;
            ground.FactToCheck = null;
            ground.IgnoreFeature = null;
            result.ComponentsArray = new BlueprintComponent[]
            {
                armorClass,
                terrain,
                ground
            };
            return result;
        }

        private static void ConfigureWingsFeature(BlueprintFeature feature,
            BlueprintBuff buff)
        {
            if (feature == null || buff == null)
                throw new ArgumentNullException();
            var controller = ScriptableObject.CreateInstance<
                ElementalWingsOfAirController>();
            controller.FlightBuff = buff;
            feature.ComponentsArray = (feature.ComponentsArray ??
                Array.Empty<BlueprintComponent>()).Where(value =>
                    !(value is ElementalWingsOfAirController)).Concat(
                        new BlueprintComponent[] { controller }).ToArray();
        }

        private static void ConfigureScorchingWeapons(
            BlueprintFeature scorchingFeature, BlueprintFeature innerFlame,
            BlueprintAbility ability, BlueprintBuff marker,
            BlueprintWeaponEnchantment enchantment, BlueprintRace ifrit)
        {
            if (scorchingFeature == null || innerFlame == null ||
                ability == null || marker == null || enchantment == null ||
                ifrit == null) throw new ArgumentNullException();

            var saveBonus = ScriptableObject.CreateInstance<
                ElementalScorchingWeaponsSaveBonus>();
            saveBonus.InnerFlame = innerFlame;
            scorchingFeature.ComponentsArray = (scorchingFeature
                .ComponentsArray ?? Array.Empty<BlueprintComponent>())
                .Where(value => !(value is
                    ElementalScorchingWeaponsSaveBonus))
                .Concat(new BlueprintComponent[] { saveBonus }).ToArray();
            ConfigureTransientFeature(scorchingFeature, true);
            var persistence = ScriptableObject.CreateInstance<
                ElementalScorchingTransientBuffController>();
            marker.ComponentsArray = (marker.ComponentsArray ??
                Array.Empty<BlueprintComponent>()).Where(value =>
                    !(value is ElementalScorchingTransientBuffController))
                .Concat(new BlueprintComponent[] { persistence }).ToArray();

            var delivery = ScriptableObject.CreateInstance<
                ElementalScorchingWeaponsAbilityLogic>();
            delivery.Ifrit = ifrit;
            delivery.Marker = marker;
            delivery.WeaponEnchantment = enchantment;
            ability.ComponentsArray = new BlueprintComponent[] { delivery };

            var damage = ScriptableObject.CreateInstance<
                ElementalScorchingWeaponsDamage>();
            damage.InnerFlame = innerFlame;
            enchantment.ComponentsArray = new BlueprintComponent[] { damage };
        }

        private static void ConfigureBlazingAura(BlueprintAbility ability,
            BlueprintBuff aura, BlueprintBuff scorchingMarker,
            BlueprintRace ifrit)
        {
            if (ability == null || aura == null || scorchingMarker == null ||
                ifrit == null) throw new ArgumentNullException();
            var delivery = ScriptableObject.CreateInstance<
                ElementalBlazingAuraAbilityLogic>();
            delivery.Ifrit = ifrit;
            delivery.ScorchingWeaponsMarker = scorchingMarker;
            delivery.Aura = aura;
            ability.ComponentsArray = new BlueprintComponent[] { delivery };
        }

        private static void ConfigureFiresight(BlueprintFeature feature)
        {
            if (feature == null) throw new ArgumentNullException("feature");
            var dazzled = ScriptableObject.CreateInstance<
                AddConditionImmunity>();
            dazzled.Condition = UnitCondition.Dazzled;
            feature.ComponentsArray = (feature.ComponentsArray ??
                Array.Empty<BlueprintComponent>()).Where(value =>
                    !(value is AddConditionImmunity &&
                      ((AddConditionImmunity)value).Condition ==
                        UnitCondition.Dazzled)).Concat(
                            new BlueprintComponent[] { dazzled }).ToArray();
        }

        private static void ConfigureAiryStep(BlueprintFeature feature,
            BlueprintFeature wingsOfAir)
        {
            if (feature == null || wingsOfAir == null)
                throw new ArgumentNullException();
            var saveBonus = ScriptableObject.CreateInstance<
                ElementalAiryStepSaveBonus>();
            saveBonus.WingsOfAir = wingsOfAir;
            feature.ComponentsArray = (feature.ComponentsArray ??
                Array.Empty<BlueprintComponent>()).Where(value =>
                    !(value is ElementalAiryStepSaveBonus)).Concat(
                        new BlueprintComponent[] { saveBonus }).ToArray();
        }

        private static void ConfigureInnerBreath(BlueprintFeature feature)
        {
            if (feature == null) throw new ArgumentNullException("feature");
            var immunity = ScriptableObject.CreateInstance<
                ElementalInnerBreathImmunity>();
            feature.ComponentsArray = (feature.ComponentsArray ??
                Array.Empty<BlueprintComponent>()).Where(value =>
                    !(value is ElementalInnerBreathImmunity)).Concat(
                            new BlueprintComponent[] { immunity }).ToArray();
        }

        private static void ConfigureHydraulicManeuver(
            BlueprintFeature feature, BlueprintAbility[] variants,
            ElementalRaceBlueprints undine)
        {
            if (feature == null || variants == null || variants.Length != 4 ||
                variants.Any(value => value == null) || undine == null)
                throw new ArgumentNullException();
            CombatManeuver[] maneuvers =
            {
                CombatManeuver.BullRush,
                CombatManeuver.Disarm,
                CombatManeuver.Trip,
                CombatManeuver.DirtyTrickBlind
            };
            for (int index = 0; index < variants.Length; index++)
            {
                BlueprintAbility ability = variants[index];
                var spell = ScriptableObject.CreateInstance<SpellComponent>();
                spell.School = SpellSchool.Evocation;
                var maneuver = ScriptableObject.CreateInstance<
                    ContextActionCombatManeuver>();
                maneuver.Type = maneuvers[index];
                maneuver.ReplaceStat = true;
                maneuver.UseCasterLevelAsBaseAttack = true;
                maneuver.UseBestMentalStat = true;
                maneuver.OnSuccess = new ActionList
                {
                    Actions = Array.Empty<GameAction>()
                };
                var commit = ScriptableObject.CreateInstance<
                    ElementalHydraulicResourceCommit>();
                commit.Resource = undine.SlaResource;
                var effect = ScriptableObject.CreateInstance<
                    AbilityEffectRunAction>();
                effect.SavingThrowType = SavingThrowType.Unknown;
                effect.Actions = new ActionList
                {
                    Actions = new GameAction[] { commit, maneuver }
                };
                ElementalHydraulicSharedResourceAvailability availability =
                    SharedHydraulicAvailability(undine);
                ability.ComponentsArray = new BlueprintComponent[]
                {
                    spell,
                    ElementalRaceAbilityFactory.ResourceCost(
                        undine.SlaResource, true),
                    availability,
                    effect
                };
                ability.LocalizedDuration = LocalizationService.Create(
                    "KMG.ElementalRaces.Feats.HydraulicManeuver.Duration",
                    "Instantaneous");
                ability.LocalizedSavingThrow = LocalizationService.Create(
                    "KMG.ElementalRaces.Feats.HydraulicManeuver.SavingThrow",
                    "None");
            }
            var parameters = ScriptableObject.CreateInstance<
                ElementalRacialSpellLikeParameters>();
            parameters.Ability = variants[0].Parent;
            parameters.Stat = StatType.Charisma;
            parameters.SpellLevel = 1;
            feature.ComponentsArray = (feature.ComponentsArray ??
                Array.Empty<BlueprintComponent>()).Where(value =>
                    !(value is ElementalRacialSpellLikeParameters)).Concat(
                        new BlueprintComponent[] { parameters }).ToArray();

            bool exact = variants.Select((ability, index) => new
            {
                Ability = ability,
                Index = index
            }).All(entry =>
                entry.Ability.ComponentsArray.OfType<SpellComponent>()
                    .Single().School == SpellSchool.Evocation &&
                entry.Ability.ComponentsArray.OfType<AbilityResourceLogic>()
                    .Single().IsSpendResource &&
                ReferenceEquals(entry.Ability.ComponentsArray.OfType<
                    AbilityResourceLogic>().Single().RequiredResource,
                    undine.SlaResource) &&
                entry.Ability.ComponentsArray.OfType<
                    ElementalHydraulicSharedResourceAvailability>().Count() ==
                    1 &&
                entry.Ability.ComponentsArray.OfType<
                    AbilityEffectRunAction>().Single().Actions.Actions
                    .OfType<ContextActionCombatManeuver>().Single().Type ==
                    maneuvers[entry.Index]);
            if (!exact || !ReferenceEquals(parameters.Ability,
                    variants[0].Parent))
                throw new InvalidOperationException(
                    "Hydraulic Maneuver graph failed deterministic validation.");
        }

        private static void ConfigureTritonPortal(
            LibraryScriptableObject library, BlueprintFeature feature,
            BlueprintAbility ability, ElementalRaceBlueprints undine)
        {
            if (library == null || feature == null || ability == null ||
                undine == null) throw new ArgumentNullException();
            BlueprintAbility donor = BlueprintLibraryLookup.RequireExact<
                BlueprintAbility>(library,
                    SmallWaterElementalSummonAbilityGuid,
                    "native Small Water Elemental donor for Triton Portal");
            BlueprintComponent[] donorComponents = donor.ComponentsArray ??
                Array.Empty<BlueprintComponent>();
            SpellComponent donorSpell = donorComponents.OfType<
                SpellComponent>().Single();
            SpellDescriptorComponent donorDescriptor = donorComponents.OfType<
                SpellDescriptorComponent>().Single();
            AbilityEffectRunAction donorEffect = donorComponents.OfType<
                AbilityEffectRunAction>().Single();
            ContextRankConfig donorRank = donorComponents.OfType<
                ContextRankConfig>().Single();
            SpellComponent spell = (SpellComponent)
                ElementalUndineNativeComponentClone.Clone(donorSpell);
            SpellDescriptorComponent descriptor = (SpellDescriptorComponent)
                ElementalUndineNativeComponentClone.Clone(donorDescriptor);
            AbilityEffectRunAction effect = (AbilityEffectRunAction)
                ElementalUndineNativeComponentClone.Clone(donorEffect);
            ContextRankConfig rank = (ContextRankConfig)
                ElementalUndineNativeComponentClone.Clone(donorRank);
            ContextActionSpawnMonster spawn = effect.Actions.Actions.OfType<
                ContextActionSpawnMonster>().Single();
            spawn.CountValue = new ContextDiceValue
            {
                DiceType = Kingmaker.RuleSystem.DiceType.D3,
                DiceCountValue = 1,
                BonusValue = 0
            };
            var commit = ScriptableObject.CreateInstance<
                ElementalHydraulicResourceCommit>();
            commit.Resource = undine.SlaResource;
            effect.Actions = new ActionList
            {
                Actions = new GameAction[] { commit, spawn }
            };
            ElementalHydraulicSharedResourceAvailability availability =
                SharedHydraulicAvailability(undine);
            var targetChecker = ScriptableObject.CreateInstance<
                ElementalTritonPortalGroundTargetChecker>();
            ability.ComponentsArray = new BlueprintComponent[]
            {
                spell,
                descriptor,
                rank,
                ElementalRaceAbilityFactory.ResourceCost(
                    undine.SlaResource, true),
                availability,
                targetChecker,
                effect
            };
            ability.LocalizedDuration = LocalizationService.Create(
                "KMG.ElementalRaces.Feats.TritonPortal.Duration",
                "1 round per character level");
            ability.LocalizedSavingThrow = LocalizationService.Create(
                "KMG.ElementalRaces.Feats.TritonPortal.SavingThrow", "None");

            var parameters = ScriptableObject.CreateInstance<
                ElementalRacialSpellLikeParameters>();
            parameters.Ability = ability;
            parameters.Stat = StatType.Charisma;
            parameters.SpellLevel = 3;
            feature.ComponentsArray = (feature.ComponentsArray ??
                Array.Empty<BlueprintComponent>()).Where(value =>
                    !(value is ElementalRacialSpellLikeParameters)).Concat(
                        new BlueprintComponent[] { parameters }).ToArray();

            if (ReferenceEquals(spell, donorSpell) ||
                ReferenceEquals(descriptor, donorDescriptor) ||
                ReferenceEquals(effect, donorEffect) ||
                ReferenceEquals(rank, donorRank) ||
                ReferenceEquals(spawn, donorEffect.Actions.Actions.OfType<
                    ContextActionSpawnMonster>().Single()) ||
                spawn.Blueprint == null || !string.Equals(
                    spawn.Blueprint.AssetGuid, SmallWaterElementalUnitGuid,
                    StringComparison.Ordinal) ||
                spawn.CountValue.DiceType !=
                    Kingmaker.RuleSystem.DiceType.D3 ||
                spawn.DurationValue.Rate != DurationRate.Rounds ||
                spawn.DoNotLinkToCaster || spawn.IsDirectlyControllable ||
                ability.ComponentsArray.OfType<
                    ElementalTritonPortalGroundTargetChecker>().Count() != 1 ||
                !ReferenceEquals(parameters.Ability, ability))
                throw new InvalidOperationException(
                    "Triton Portal native summon graph failed deterministic validation.");
        }

        private static ElementalHydraulicSharedResourceAvailability
            SharedHydraulicAvailability(ElementalRaceBlueprints undine)
        {
            var result = ScriptableObject.CreateInstance<
                ElementalHydraulicSharedResourceAvailability>();
            result.Undine = undine.Race;
            result.HydraulicPushFeature = undine.SlaFeature;
            result.HydraulicPushAbility = undine.SlaAbility;
            result.Resource = undine.SlaResource;
            return result;
        }

        private static BlueprintWeaponEnchantment CreateEnchantment()
        {
            var result = ScriptableObject.CreateInstance<
                BlueprintWeaponEnchantment>();
            result.name = InternalName(ElementalRaceIdentityCatalog
                .ScorchingWeaponsEnchantment);
            result.ComponentsArray = Array.Empty<BlueprintComponent>();
            SetEnchantment(result, "m_EnchantName", LocalizationService.Create(
                "KMG.ElementalRaces.Feats.ScorchingWeapons.Enchantment.Name",
                "Scorching Weapons"));
            SetEnchantment(result, "m_Description", LocalizationService.Create(
                "KMG.ElementalRaces.Feats.ScorchingWeapons.Enchantment.Description",
                "This weapon glows red-hot. Your hits deal 1 extra point of fire damage, or 1d6 with Inner Flame, unless the attack already deals fire damage."));
            SetEnchantment(result, "m_EnchantmentCost", 0);
            return result;
        }

        private static void SetEnchantment(BlueprintItemEnchantment target,
            string name, object value)
        {
            FieldInfo field = typeof(BlueprintItemEnchantment).GetField(name,
                PrivateInstance);
            if (field == null || (value != null &&
                    !field.FieldType.IsInstanceOfType(value)))
                throw new MissingFieldException(
                    typeof(BlueprintItemEnchantment).FullName, name);
            field.SetValue(target, value);
        }

        private static BlueprintRace Race(ElementalRaceBlueprintSet set,
            ElementalHeritageRace race)
        {
            switch (race)
            {
                case ElementalHeritageRace.Ifrit: return set.Ifrit.Race;
                case ElementalHeritageRace.Oread: return set.Oread.Race;
                case ElementalHeritageRace.Sylph: return set.Sylph.Race;
                case ElementalHeritageRace.Undine: return set.Undine.Race;
                default: throw new ArgumentOutOfRangeException("race");
            }
        }

        private static Sprite FeatureIcon(ElementalFeatDefinition definition,
            ElementalRaceBlueprintSet races, Sprite fallback)
        {
            ElementalHeritageRace race = definition.AllowedRaces[0];
            Sprite result = Race(races, race) == null ? null :
                (race == ElementalHeritageRace.Ifrit ? races.Ifrit.SlaAbility.Icon :
                race == ElementalHeritageRace.Oread ? races.Oread.SlaAbility.Icon :
                race == ElementalHeritageRace.Sylph ? races.Sylph.SlaAbility.Icon :
                races.Undine.SlaAbility.Icon);
            return result ?? fallback;
        }

        private static string FeatureSymbol(ElementalFeatId id)
        {
            switch (id)
            {
                case ElementalFeatId.ElementalStrike: return ElementalRaceIdentityCatalog.ElementalStrikeFeat;
                case ElementalFeatId.ScorchingWeapons: return ElementalRaceIdentityCatalog.ScorchingWeaponsFeat;
                case ElementalFeatId.InnerFlame: return ElementalRaceIdentityCatalog.InnerFlameFeat;
                case ElementalFeatId.BlazingAura: return ElementalRaceIdentityCatalog.BlazingAuraFeat;
                case ElementalFeatId.Firesight: return ElementalRaceIdentityCatalog.FiresightFeat;
                case ElementalFeatId.AiryStep: return ElementalRaceIdentityCatalog.AiryStepFeat;
                case ElementalFeatId.WingsOfAir: return ElementalRaceIdentityCatalog.WingsOfAirFeat;
                case ElementalFeatId.CloudGazer: return ElementalRaceIdentityCatalog.CloudGazerFeat;
                case ElementalFeatId.InnerBreath: return ElementalRaceIdentityCatalog.InnerBreathFeat;
                case ElementalFeatId.HydraulicManeuver: return ElementalRaceIdentityCatalog.HydraulicManeuverFeat;
                case ElementalFeatId.TritonPortal: return ElementalRaceIdentityCatalog.TritonPortalFeat;
                default: throw new ArgumentOutOfRangeException("id");
            }
        }

        private static string Description(ElementalFeatId id)
        {
            switch (id)
            {
                case ElementalFeatId.ElementalStrike:
                    return "As a swift action, imbue your weapons with elemental power for 1 round. Each weapon hit deals 1 extra point of damage, increasing by 1 at character levels 5, 10, 15 and 20. Ifrits deal fire damage, oreads acid, sylphs electricity and undines cold.";
                case ElementalFeatId.ScorchingWeapons:
                    return "You gain a +2 racial bonus on saves against fire attacks and spells with the fire or light descriptor. As a swift action, heat up to two manufactured metal weapons you hold for 1 round. Each hit deals 1 extra point of fire damage unless it already deals fire damage.";
                case ElementalFeatId.InnerFlame:
                    return "Scorching Weapons now grants a +4 racial bonus on saves against fire attacks and spells with the fire or light descriptor. The weapons you heat deal 1d6 extra fire damage on a hit instead of 1 point.";
                case ElementalFeatId.BlazingAura:
                    return "While Scorching Weapons is active, you can radiate heat for 1 round as a free action on your turn. Each other conscious creature, friend or foe, that begins its turn within 5 feet of you takes 1d6 fire damage.";
                case ElementalFeatId.Firesight:
                    return "Your eyes are accustomed to the glare of fire. You are immune to the dazzled condition.";
                case ElementalFeatId.AiryStep:
                    return "You gain a +2 racial bonus on saving throws against air and electricity effects, including attacks that deal electricity damage.";
                case ElementalFeatId.WingsOfAir:
                    return "Your Airy Step bonus increases to +4. In light armor or no armor, you soar above the ground, gaining a +3 dodge bonus to AC against melee attacks and immunity to difficult terrain and ground effects.";
                case ElementalFeatId.CloudGazer:
                    return "You can see through Obscuring Mist. If the mist is the only thing concealing your target, your attacks ignore its miss chance.";
                case ElementalFeatId.InnerBreath:
                    return "You can go without breathing. Poisonous swamp gas cannot harm you, but Cloudkill and Stinking Cloud still can.";
                case ElementalFeatId.HydraulicManeuver:
                    return "When you use your racial Hydraulic Push, you can attempt a bull rush, disarm, trip or dirty trick to blind your target. All four maneuvers share your one use of Hydraulic Push per rest.";
                case ElementalFeatId.TritonPortal:
                    return "As a full-round action, spend your one use of Hydraulic Push per rest to summon 1d3 Small Water Elementals. They remain for 1 round per character level.";
                default: throw new ArgumentOutOfRangeException("id");
            }
        }

        private static string InternalName(string symbol)
        {
            return symbol.Replace('.', '_');
        }
    }
}
