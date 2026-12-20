using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Loot;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>Tells of every combat maneuver the game resolves.</summary>
    internal sealed class TentacleGrappleListener : IDisposable, IGlobalRulebookHandler<RuleCombatManeuver>, IRulebookHandler<RuleCombatManeuver>, IGlobalRulebookSubscriber
    {
        private readonly Action<RuleCombatManeuver> seen;
        internal TentacleGrappleListener(Action<RuleCombatManeuver> then) { seen = then; EventBus.Subscribe(this); }
        public void Dispose() { EventBus.Unsubscribe(this); }
        public void OnEventAboutToTrigger(RuleCombatManeuver evt) { }
        public void OnEventDidTrigger(RuleCombatManeuver evt) { seen(evt); }
    }

    internal sealed partial class DeedLifecycleProbe
    {
        private const string TentacleAccess_ = "KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesAccess";

        /// <summary>Where the spell and its scroll really are in this session's finished data. Reads only.</summary>
        private IEnumerator<object> TentacleAccess()
        {
            object set = Product(TentacleRuntime).GetProperty("Blueprints", Any).GetValue(null, null);
            var spell = (BlueprintAbility)Member(set, "Spell");
            var scroll = (BlueprintItemEquipmentUsable)Member(set, "Scroll");
            var row = new JObject { ["open"] = (bool)ProductStatic(TentacleAccess_, "Open"), ["state"] = (string)ProductStatic(TentacleAccess_, "State") };
            Record["access"] = row;
            BlueprintSpellList wizard = ResourcesLibrary.TryGetBlueprint<BlueprintSpellList>("ba0401fdeb4062f40a7aa95b6f07fe89");
            var users = new Dictionary<BlueprintSpellList, List<string>>();
            foreach (BlueprintCharacterClass one in ResourcesLibrary.GetBlueprints<BlueprintCharacterClass>())
                foreach (BlueprintSpellbook book in new[] { one.Spellbook }.Concat((one.Archetypes ?? new BlueprintArchetype[0]).Where(value => value != null).Select(value => value.ReplaceSpellbook)))
                    if (book != null && book.SpellList != null)
                    {
                        if (!users.ContainsKey(book.SpellList)) users[book.SpellList] = new List<string>();
                        if (!users[book.SpellList].Contains(one.name)) users[book.SpellList].Add(one.name);
                    }
            var lists = new JArray();
            foreach (BlueprintSpellList list in ResourcesLibrary.GetBlueprints<BlueprintSpellList>().OrderBy(value => value.name, StringComparer.Ordinal))
            {
                bool school = ReferenceEquals(list.FilteredList, wizard);
                int level = list.SpellsByLevel == null ? 0 : list.SpellsByLevel.Where(value => value != null && value.Spells != null && value.Spells.Contains(spell)).Select(value => value.SpellLevel).FirstOrDefault();
                int copies = list.SpellsByLevel == null ? 0 : list.SpellsByLevel.Where(value => value != null && value.Spells != null).Sum(value => value.Spells.Count(one => ReferenceEquals(one, spell)));
                if (level == 0 && !school) continue;
                lists.Add(new JObject { ["list"] = list.name, ["guid"] = list.AssetGuid, ["level"] = level, ["copies"] = copies, ["classes"] = users.ContainsKey(list) ? string.Join(",", users[list].ToArray()) : null,
                    ["school"] = school ? (list.ExcludeFilterSchool ? "not " : "") + list.FilterSchool + "/" + list.FilterSchool2 : null });
            }
            row["lists"] = lists;
            row["choices"] = new JArray(ResourcesLibrary.GetBlueprints<BlueprintParametrizedFeature>().Where(value => value.BlueprintParameterVariants != null && value.BlueprintParameterVariants.Contains(spell))
                .Select(value => (object)(value.name + " " + value.ParameterType)).ToArray());
            row["scroll"] = new JObject { ["name"] = scroll.Name, ["cost"] = scroll.Cost, ["casterLevel"] = scroll.CasterLevel, ["spellLevel"] = scroll.SpellLevel, ["charges"] = scroll.Charges, ["weight"] = scroll.Weight,
                ["type"] = scroll.Type.ToString(), ["ability"] = ReferenceEquals(scroll.Ability, spell), ["components"] = new JArray(scroll.ComponentsArray.Select(value => (object)value.GetType().Name).ToArray()) };
            row["stock"] = new JArray(ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Items.BlueprintSharedVendorTable>().Where(value => value.ComponentsArray != null && value.ComponentsArray.Any(one => one.name == "$KMG_BlackTentacles_ScrollStock"))
                .Select(value => (object)(value.name + " x" + value.ComponentsArray.Count(one => one.name == "$KMG_BlackTentacles_ScrollStock"))).ToArray());
            bool closed = Id("expect") == "off";
            Func<string, JToken> on = name => lists.FirstOrDefault(value => (string)value["list"] == name);
            if (closed) Expect(!(bool)row["open"] && lists.All(value => (int)value["level"] == 0) && row["stock"].Count() == 1, "the switched-off spell is still offered, or its stock row is gone");
            else
            {
                Expect((bool)row["open"] && lists.All(value => (int)value["copies"] <= 1 && ((int)value["level"] == 4 || (int)value["level"] == 0)), "the spell is missing or listed twice");
                Expect(lists.Any(value => (string)value["guid"] == wizard.AssetGuid && (int)value["level"] == 4) && lists.Any(value => ((string)value["classes"] ?? "").IndexOf("Magus", StringComparison.Ordinal) >= 0 && (int)value["level"] == 4),
                    "Wizard or Magus does not have the spell");
                foreach (JToken value in lists.Where(value => (string)value["school"] != null))
                {
                    string school = (string)value["school"];
                    bool conjuration = school.IndexOf("Conjuration", StringComparison.Ordinal) >= 0, excluded = school.StartsWith("not ", StringComparison.Ordinal);
                    Expect((int)value["level"] == (conjuration != excluded ? 4 : 0), "the school list " + value["list"] + " is wrong");
                }
            }
            Expect((int)row["scroll"]["cost"] == 700 && (int)row["scroll"]["casterLevel"] == 7 && (bool)row["scroll"]["ability"], "the scroll is wrong");
            yield break;
        }

        private static JObject Offered(BlueprintAbility spell)
        {
            return new JObject
            {
                ["state"] = (string)ProductStatic(TentacleAccess_, "State"), ["open"] = (bool)ProductStatic(TentacleAccess_, "Open"),
                ["listEntries"] = ResourcesLibrary.GetBlueprints<BlueprintSpellList>().Where(value => value.SpellsByLevel != null).Sum(value => value.SpellsByLevel.Where(level => level != null && level.Spells != null).Sum(level => level.Spells.Count(one => ReferenceEquals(one, spell)))),
                ["links"] = spell.ComponentsArray.Count(value => value is SpellListComponent),
                ["choices"] = ResourcesLibrary.GetBlueprints<BlueprintParametrizedFeature>().Count(value => value.BlueprintParameterVariants != null && value.BlueprintParameterVariants.Contains(spell)),
                ["stockRows"] = ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Items.BlueprintSharedVendorTable>().Where(value => value.ComponentsArray != null).Sum(value => value.ComponentsArray.Count(one => one.name == "$KMG_BlackTentacles_ScrollStock"))
            };
        }

        /// <summary>
        /// BT30's collisions. An imitation of another mod's spell is put into this process's data, and the product's own
        /// startup publication is run again: with a name only, on a class list, as a variant, through a class feature, and with
        /// a list that breaks halfway. A field cast before all that goes on as usual.
        /// </summary>
        private IEnumerable<object> TentacleCollision(TentacleStage stage)
        {
            var row = new JObject();
            Record["collision"] = row;
            // Feed the exact settings formatter the two terminal startup states, without corrupting a live registry.
            const string module = "KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesModule";
            var label = Product(module).GetMethod("SettingsLabel", Any);
            Func<string, string, string> settings = (startup, state) => (string)label.Invoke(null, new object[] { startup, state });
            var messages = new JObject
            {
                ["initial"] = settings("pending", "pending"),
                ["coreBlocked"] = settings("blocked: core blueprint initialization failed", "pending"),
                ["registrationFailed"] = settings("failed: InvalidOperationException", "pending"),
                ["live"] = settings((string)ProductStatic(module, "Status"), (string)ProductStatic(TentacleAccess_, "State"))
            };
            row["settings"] = messages;
            Expect((string)messages["initial"] == "Black Tentacles is still loading." &&
                (string)messages["coreBlocked"] == "Black Tentacles could not load. See the mod log." &&
                (string)messages["registrationFailed"] == (string)messages["coreBlocked"] &&
                (string)messages["live"] == "Black Tentacles is available in this session.", "incorrect startup status in settings");
            stage.Foe.Stats.AdditionalCMD.BaseValue += 60;
            Type access = Product(TentacleAccess_);
            var library = (LibraryScriptableObject)ProductStatic("KingmakerGunslinger.Bootstrap.BlueprintBootstrap", "Library");
            object set = stage.Runtime.GetProperty("Blueprints", Any).GetValue(null, null);
            var found = new object[] { null };
            Product("KingmakerGunslinger.Bootstrap.ModContext").GetMethod("TryGet", Any).Invoke(null, found);
            Action publish = () =>
            {
                access.GetMethod("Withdraw", Any).Invoke(null, null);
                access.GetMethod("Publish", Any).Invoke(null, new[] { found[0], library, set });
            };
            var checker = (Kingmaker.UnitLogic.Abilities.Components.Base.IAbilityCasterChecker)stage.Spell.ComponentsArray.First(value => value.GetType().Name == "BlackTentaclesAccessChecker");
            BlueprintAbility donor = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("5bdc37e4acfa209408334326076a43bc");
            Func<string, string, BlueprintAbility> imitate = (name, guid) =>
            {
                BlueprintAbility other = UnityEngine.Object.Instantiate(donor);
                other.name = name;
                other.Parent = null; // the donor is itself a variant of a listed spell, which would be a real route
                typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any).SetValue(other, guid);
                return other;
            };
            BlueprintAbility foreign = imitate("BlackTentacles", "00000000000000000000000000b1ac01"), parent = imitate("OtherMod_Shapes", "00000000000000000000000000b1ac02");
            foreign.ComponentsArray = parent.ComponentsArray = new BlueprintComponent[0];
            // What another mod would really write: the spell lays a field of the game's own kind, and the field grapples, crushes and holds.
            BlueprintAbilityAreaEffect nativeField = ResourcesLibrary.GetBlueprints<BlueprintAbilityAreaEffect>().Where(value => value != null && value.Shape == AreaEffectShape.Cylinder && value.name.IndexOf("Grease", StringComparison.Ordinal) >= 0)
                .OrderBy(value => value.AssetGuid, StringComparer.Ordinal).First();
            BlueprintAbilityAreaEffect grabbing = UnityEngine.Object.Instantiate(nativeField);
            grabbing.name = "BlackTentaclesArea";
            typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any).SetValue(grabbing, "00000000000000000000000000b1ac03");
            // A field's view looks its blueprint up by this id, so a field that is really cast has to be in the game's data.
            library.BlueprintsByAssetId[grabbing.AssetGuid] = grabbing;
            BlueprintBuff entangled = ResourcesLibrary.GetBlueprints<BlueprintBuff>().Where(value => value != null && value.ComponentsArray != null && value.ComponentsArray.OfType<AddCondition>().Any(one => one.Condition == UnitCondition.CantMove))
                .OrderBy(value => value.ComponentsArray.Length).ThenBy(value => value.AssetGuid, StringComparer.Ordinal).First();
            Func<Kingmaker.ElementsSystem.GameAction[], Kingmaker.ElementsSystem.ActionList> list = actions => new Kingmaker.ElementsSystem.ActionList { Actions = actions };
            var crush = ScriptableObject.CreateInstance<ContextActionDealDamage>();
            crush.DamageType = new Kingmaker.RuleSystem.Rules.Damage.DamageTypeDescription { Type = Kingmaker.RuleSystem.Rules.Damage.DamageType.Direct };
            crush.Value = new ContextDiceValue { DiceType = DiceType.D6, DiceCountValue = 1, BonusValue = 4 };
            crush.Duration = new ContextDurationValue { DiceCountValue = 0, BonusValue = 0 };
            var hold = ScriptableObject.CreateInstance<ContextActionApplyBuff>();
            hold.Buff = entangled;
            hold.DurationValue = new ContextDurationValue { Rate = DurationRate.Rounds, DiceType = DiceType.Zero, DiceCountValue = 0, BonusValue = 1 };
            var grapple = ScriptableObject.CreateInstance<ContextActionCombatManeuver>();
            grapple.Type = CombatManeuver.Grapple;
            grapple.OnSuccess = list(new Kingmaker.ElementsSystem.GameAction[] { crush, hold });
            var eachRound = ScriptableObject.CreateInstance<Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction>();
            eachRound.UnitEnter = list(new Kingmaker.ElementsSystem.GameAction[] { grapple });
            eachRound.Round = list(new Kingmaker.ElementsSystem.GameAction[] { grapple });
            eachRound.UnitExit = list(new Kingmaker.ElementsSystem.GameAction[0]);
            eachRound.UnitMove = list(new Kingmaker.ElementsSystem.GameAction[0]);
            grabbing.ComponentsArray = new BlueprintComponent[] { eachRound };
            var remove = ScriptableObject.CreateInstance<ContextActionRemoveBuff>();
            remove.Buff = entangled;
            var compareBuffs = ScriptableObject.CreateInstance<Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction>();
            compareBuffs.UnitExit = compareBuffs.UnitMove = compareBuffs.Round = list(new Kingmaker.ElementsSystem.GameAction[0]);
            Func<BlueprintAbilityAreaEffect, BlueprintComponent[]> lays = area =>
            {
                var spawn = ScriptableObject.CreateInstance<ContextActionSpawnAreaEffect>();
                spawn.AreaEffect = area;
                spawn.DurationValue = new ContextDurationValue { Rate = DurationRate.Rounds, DiceType = DiceType.Zero, DiceCountValue = 0, BonusValue = 2 };
                var run = ScriptableObject.CreateInstance<Kingmaker.UnitLogic.Abilities.Components.AbilityEffectRunAction>();
                run.Actions = list(new Kingmaker.ElementsSystem.GameAction[] { spawn });
                return new BlueprintComponent[] { run };
            };
            BlueprintComponent[] genuine = lays(grabbing), slippery = lays(nativeField);
            typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact).GetField("m_DisplayName", Any).SetValue(foreign, typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact).GetField("m_DisplayName", Any).GetValue(stage.Spell));
            BlueprintSpellList wizard = ResourcesLibrary.TryGetBlueprint<BlueprintSpellList>("ba0401fdeb4062f40a7aa95b6f07fe89");
            BlueprintCharacterClass magus = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>("45a4607686d96a1498891b3286121780");
            SpellLevelList fourth = wizard.SpellsByLevel.Single(value => value.SpellLevel == 4), magusFourth = magus.Spellbook.SpellList.SpellsByLevel.Single(value => value.SpellLevel == 4);
            BlueprintFeatureBase feature = ResourcesLibrary.GetBlueprints<BlueprintProgression>().SelectMany(value => value.LevelEntries).SelectMany(value => value.Features).First(value => value is BlueprintFeature && value.ComponentsArray != null);
            // Roads a player really takes: a feature of an offered class, and one that only an archetype gives.
            BlueprintCharacterClass wizardClass = ClassNamed("WizardClass");
            feature = wizardClass.Progression.LevelEntries.SelectMany(value => value.Features).First(value => value is BlueprintFeature && value.ComponentsArray != null);
            BlueprintArchetype archetype = wizardClass.Archetypes.First(value => value != null && value.AddFeatures.Any(entry => entry.Features.Count > 0));
            BlueprintFeatureBase archetypeFeature = archetype.AddFeatures.SelectMany(value => value.Features).First(value => value.ComponentsArray != null);
            // And one they cannot: a feature that only creatures carry.
            var offeredClasses = new HashSet<BlueprintCharacterClass>(Game.Instance.BlueprintRoot.Progression.CharacterClasses);
            BlueprintCharacterClass creatureClass = ResourcesLibrary.GetBlueprints<BlueprintCharacterClass>().Where(value => value != null && !offeredClasses.Contains(value) && value.Progression != null && value.Progression.LevelEntries.Any(entry => entry.Features.Any(one => one.ComponentsArray != null)))
                .OrderBy(value => value.AssetGuid, StringComparer.Ordinal).First();
            BlueprintFeature creatureFeature = UnityEngine.Object.Instantiate((BlueprintFeature)feature);
            creatureFeature.name = "CreatureOnlyPrerequisite";
            typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any).SetValue(creatureFeature, "00000000000000000000000000b1ac04");
            creatureFeature.ComponentsArray = new BlueprintComponent[0];
            LevelEntry creatureLevel = creatureClass.Progression.LevelEntries.First();
            row["roads"] = new JObject { ["classFeature"] = feature.name, ["archetype"] = archetype.name, ["archetypeFeature"] = archetypeFeature.name, ["creatureClass"] = creatureClass.name };
            BlueprintComponent[] featureBefore = feature.ComponentsArray, archetypeFeatureBefore = archetypeFeature.ComponentsArray;
            Func<BlueprintFeatureBase, BlueprintComponent[], BlueprintComponent, bool> give = (one, before_, component) => { one.ComponentsArray = before_.Concat(new[] { component }).ToArray(); return true; };
            Func<BlueprintComponent> grantOf = () => { var grant = ScriptableObject.CreateInstance<Kingmaker.UnitLogic.FactLogic.AddFacts>(); grant.Facts = new Kingmaker.Blueprints.Facts.BlueprintUnitFact[] { foreign }; return grant; };
            var conditional = ScriptableObject.CreateInstance<Kingmaker.Designers.Mechanics.Facts.AddFeatureIfHasFact>();
            conditional.CheckedFact = creatureFeature;
            conditional.Feature = foreign;
            var prerequisite = ScriptableObject.CreateInstance<Kingmaker.UnitLogic.FactLogic.AddFacts>();
            prerequisite.Facts = new Kingmaker.Blueprints.Facts.BlueprintUnitFact[] { creatureFeature };
            row["controls"] = new JObject { ["sameBuff"] = entangled.AssetGuid, ["checkedFact"] = creatureFeature.AssetGuid,
                ["grant"] = foreign.AssetGuid, ["not"] = conditional.Not };
            Action clean = () =>
            {
                fourth.Spells.Remove(foreign);
                fourth.Spells.Remove(parent);
                foreign.Parent = null;
                foreign.name = "BlackTentacles";
                foreign.Type = AbilityType.Spell;
                foreign.ComponentsArray = new BlueprintComponent[0];
                grabbing.ComponentsArray = new BlueprintComponent[] { eachRound };
                typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact).GetField("m_DisplayName", Any).SetValue(foreign, typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact).GetField("m_DisplayName", Any).GetValue(stage.Spell));
                parent.ComponentsArray = new BlueprintComponent[0];
                feature.ComponentsArray = featureBefore;
                archetypeFeature.ComponentsArray = archetypeFeatureBefore;
                creatureLevel.Features.Remove(creatureFeature);
                creatureFeature.ComponentsArray = new BlueprintComponent[0];
                magusFourth.SpellLevel = 4;
                library.BlueprintsByAssetId.Remove(foreign.AssetGuid);
            };
            tentacles.Own("the imitated mod", () =>
            {
                clean();
                publish();
                UnityEngine.Object.Destroy(foreign);
                UnityEngine.Object.Destroy(parent);
                UnityEngine.Object.Destroy(creatureFeature);
                library.BlueprintsByAssetId.Remove(grabbing.AssetGuid);
                UnityEngine.Object.Destroy(grabbing);
            });

            // The imitation is the real thing: cast by the game's own rule, its field grapples, hurts and holds.
            var works = new JObject();
            row["theEquivalentCast"] = works;
            foreign.ComponentsArray = genuine;
            int hurt = stage.Main.Damage, grapples = 0;
            using (new TentacleGrappleListener(rule => { if (rule.Type == CombatManeuver.Grapple && ReferenceEquals(rule.Target, stage.Main)) grapples++; }))
            {
                Ability lent = stage.Caster.Descriptor.AddFact<Ability>(foreign);
                int strength = stage.Caster.Stats.AdditionalCMB.BaseValue;
                stage.Caster.Stats.AdditionalCMB.BaseValue += 60;
                Rulebook.Trigger(new RuleCastSpell(lent.Data, new TargetWrapper(stage.Main.Position)));
                yield return Running("the other mod's own grapple", () => grapples > 0, 15);
                yield return GameFrames(5);
                stage.Caster.Stats.AdditionalCMB.BaseValue = strength;
                works["grapples"] = grapples;
                works["hurt"] = stage.Main.Damage > hurt;
                works["holds"] = stage.Main.Buffs.Enumerable.Any(value => ReferenceEquals(value.Blueprint, entangled)) && !stage.Main.Descriptor.State.CanMove;
                works["itsField"] = Game.Instance.State.AreaEffects.All.Count(area => ReferenceEquals(area.Blueprint, grabbing));
                foreach (AreaEffectEntityData area in Game.Instance.State.AreaEffects.All.Where(area => ReferenceEquals(area.Blueprint, grabbing)).ToArray()) area.ForceEnd();
                foreach (Buff buff in stage.Main.Buffs.Enumerable.Where(value => ReferenceEquals(value.Blueprint, entangled)).ToArray()) buff.Remove();
                stage.Caster.Descriptor.RemoveFact(lent);
                yield return Running("its field's end", () => Game.Instance.State.AreaEffects.All.All(area => !ReferenceEquals(area.Blueprint, grabbing)), 10);
            }
            Expect((int)works["grapples"] > 0 && (bool)works["hurt"] && (bool)works["holds"] && (int)works["itsField"] == 1, "the imitated equivalent does not do what the spell does");
            foreign.ComponentsArray = new BlueprintComponent[0];

            foreach (object wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;
            Expect(OnUnit(stage.Main, stage.Held) != null, "the fixture needs the ally held");
            JObject before = Offered(stage.Spell);
            row["before"] = before;
            Expect((bool)before["open"] && (int)before["listEntries"] > 2 && (int)before["links"] == (int)before["listEntries"] && (int)before["stockRows"] == 1, "the fixture needs the spell on offer");
            var cases = new Dictionary<string, Action>
            {
                // No way to a player, or not this spell: named in the log, and nothing is withdrawn.
                { "nameOnly", () => { foreign.ComponentsArray = genuine; } },
                { "childTheParentDoesNotOffer", () => { foreign.ComponentsArray = genuine; foreign.Parent = parent; fourth.Spells.Add(parent); } },
                { "namedButNotGranted", () => { foreign.ComponentsArray = genuine; var mention = ScriptableObject.CreateInstance<Kingmaker.Designers.Mechanics.Facts.AddCasterLevelForAbility>(); mention.Spell = foreign; give(feature, featureBefore, mention); } },
                { "onlyForCreatures", () => { foreign.ComponentsArray = genuine; creatureFeature.ComponentsArray = new[] { grantOf() }; creatureLevel.Features.Add(creatureFeature); } },
                { "anotherThingOfTheName", () => { foreign.ComponentsArray = genuine; foreign.Type = AbilityType.Special; give(feature, featureBefore, grantOf()); } },
                { "aLongerName", () => { foreign.ComponentsArray = genuine; foreign.name = "BlackTentaclesSlam"; typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact).GetField("m_DisplayName", Any).SetValue(foreign, typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact).GetField("m_DisplayName", Any).GetValue(donor)); fourth.Spells.Add(foreign); } },
                // Really offered to players, but not this spell: an empty blueprint of the name, and one whose field does something else.
                { "inertOnAClassList", () => fourth.Spells.Add(foreign) },
                { "inertAsAnOfferedVariant", () => { foreign.Parent = parent; var empty = ScriptableObject.CreateInstance<Kingmaker.UnitLogic.Abilities.Components.AbilityVariants>(); empty.Variants = new[] { foreign }; parent.ComponentsArray = new BlueprintComponent[] { empty }; fourth.Spells.Add(parent); } },
                { "inertThroughAClassFeature", () => give(feature, featureBefore, grantOf()) },
                { "inertThroughAnArchetype", () => give(archetypeFeature, archetypeFeatureBefore, grantOf()) },
                { "anotherFieldOnAClassList", () => { foreign.ComponentsArray = slippery; fourth.Spells.Add(foreign); } },
                { "removesRestraintOnAClassList", () => {
                    compareBuffs.UnitEnter = list(new Kingmaker.ElementsSystem.GameAction[] { remove });
                    grabbing.ComponentsArray = new BlueprintComponent[] { compareBuffs };
                    foreign.ComponentsArray = genuine; fourth.Spells.Add(foreign);
                } },
                { "requiresCreatureFact", () => {
                    creatureLevel.Features.Add(creatureFeature);
                    foreign.ComponentsArray = genuine; give(feature, featureBefore, conditional);
                } },
                // A real equivalent with a real way to a player.
                { "appliesRestraintOnAClassList", () => {
                    compareBuffs.UnitEnter = list(new Kingmaker.ElementsSystem.GameAction[] { hold });
                    grabbing.ComponentsArray = new BlueprintComponent[] { compareBuffs };
                    foreign.ComponentsArray = genuine; fourth.Spells.Add(foreign);
                } },
                { "requiresGrantedFact", () => {
                    foreign.ComponentsArray = genuine;
                    feature.ComponentsArray = featureBefore.Concat(new BlueprintComponent[] { conditional, prerequisite }).ToArray();
                } },
                { "onAClassList", () => { foreign.ComponentsArray = genuine; fourth.Spells.Add(foreign); } },
                { "asAnOfferedVariant", () => { foreign.ComponentsArray = genuine; foreign.Parent = parent; var variants = ScriptableObject.CreateInstance<Kingmaker.UnitLogic.Abilities.Components.AbilityVariants>(); variants.Variants = new[] { foreign }; parent.ComponentsArray = new BlueprintComponent[] { variants }; fourth.Spells.Add(parent); } },
                { "throughAClassFeature", () => { foreign.ComponentsArray = genuine; give(feature, featureBefore, grantOf()); } },
                { "throughAnArchetype", () => { foreign.ComponentsArray = genuine; give(archetypeFeature, archetypeFeatureBefore, grantOf()); } },
                { "brokenHalfway", () => { library.BlueprintsByAssetId.Remove(foreign.AssetGuid); magusFourth.SpellLevel = 44; } }
            };
            foreach (KeyValuePair<string, Action> one in cases)
            {
                if (stage.Fields.Length == 0 || TentacleRound(stage) >= 5) { publish(); foreach (object wait in Renew(stage)) yield return wait; }
                library.BlueprintsByAssetId[foreign.AssetGuid] = foreign;
                one.Value();
                publish();
                int dice = TraceCount("field-die", null);
                yield return Running("a round of the field already out", () => TraceCount("field-die", null) > dice, 20);
                yield return GameFrames(5);
                JObject seen = Offered(stage.Spell);
                seen["settings"] = settings((string)ProductStatic(module, "Status"), (string)seen["state"]);
                stage.Book.Rest();
                seen["casterMayCast"] = checker.CorrectCaster(stage.Caster);
                seen["reason"] = (bool)seen["casterMayCast"] ? null : checker.GetReason();
                seen["allyStillHeld"] = OnUnit(stage.Main, stage.Held) != null;
                seen["othersSpellUntouched"] = !one.Key.EndsWith("nAClassList", StringComparison.Ordinal) || fourth.Spells.Contains(foreign);
                seen["savedReferenceResolves"] = ReferenceEquals(ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(stage.Spell.AssetGuid), stage.Spell) && stage.Book.IsKnown(stage.Spell);
                row[one.Key] = seen;
                bool stays = new[] { "nameOnly", "childTheParentDoesNotOffer", "namedButNotGranted", "onlyForCreatures", "anotherThingOfTheName", "aLongerName", "inertOnAClassList", "inertAsAnOfferedVariant", "inertThroughAClassFeature", "inertThroughAnArchetype",
                    "anotherFieldOnAClassList", "removesRestraintOnAClassList", "requiresCreatureFact" }.Contains(one.Key);
                string state = stays ? "available" : one.Key == "brokenHalfway" ? "failed" : "stood aside";
                Expect((string)seen["settings"] == (stays ? (string)messages["live"] : state == "failed" ? (string)messages["registrationFailed"] :
                    "Black Tentacles comes from another mod in this session."), one.Key + ": settings disagree with publication");
                Expect((string)seen["state"] == state && (bool)seen["open"] == stays && (bool)seen["casterMayCast"] == stays && (int)seen["listEntries"] == (stays ? (int)before["listEntries"] : 0) &&
                    (int)seen["links"] == (int)seen["listEntries"] && (int)seen["choices"] == (stays ? (int)before["choices"] : 0) && (int)seen["stockRows"] == 1 && (bool)seen["savedReferenceResolves"] && (bool)seen["othersSpellUntouched"], one.Key + ": the spell was offered or withdrawn wrongly");
                Expect((bool)seen["allyStillHeld"] && (stays || ((string)seen["reason"]).IndexOf(state == "failed" ? "could not be set up" : "Another mod", StringComparison.Ordinal) >= 0), one.Key + ": the field already out changed, or the refusal names the wrong cause");
                clean();
            }
            publish();
            JObject after = Offered(stage.Spell);
            row["after"] = after;
            Expect(JToken.DeepEquals(before, after), "the spell did not come back exactly as it was");
        }
    }
}
