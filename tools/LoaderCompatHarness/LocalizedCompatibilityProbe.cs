using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// The four Favored Class and Call of the Wild decisions as the finished game holds them. The session names the
    /// expected answer of each; the probe reads the product's own state and changes nothing in it.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string SorcererClass = "b3a505fb61437dc4097f43c3f8f9a4cf", MagicMissile = "4ac47ddb9fa1eaf43a1b6809980cfbd2";

        private IEnumerator<object> LocalizedCompatibility()
        {
            Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies();
            Assembly host = loaded.Single(value => value.GetName().Name == "ZFavoredClass"), cotw = loaded.Single(value => value.GetName().Name == "CallOfTheWild");
            // Every reviewed method, read by the game's own runtime.
            Type contractType = Product("KingmakerGunslinger.Compatibility.ProviderContract");
            object contract = contractType.GetMethod("Of", Any).Invoke(null, new object[] { host, cotw });
            var problems = new JObject();
            foreach (FieldInfo field in contractType.GetFields(Any).Where(value => value.IsLiteral && value.FieldType == typeof(string)))
            {
                var name = (string)field.GetRawConstantValue();
                // A null string would become a value of its own here, so a met requirement is written out.
                problems[name] = (string)contractType.GetMethod("Problem", Any).Invoke(contract, new object[] { name }) ?? "met";
            }
            Record["requirements"] = problems;
            string unmet = string.Join(",", problems.Properties().Where(value => (string)value.Value != "met").Select(value => value.Name)
                .OrderBy(value => value, StringComparer.Ordinal));
            Record["unmet"] = unmet;

            object handles = ProductStatic("KingmakerGunslinger.FavoredClass.FavoredClassIntegrationCoordinator", "Host");
            object rewards = Member(handles, "Decision"), race = Member(handles, "RaceDecision");
            Record["rewards"] = rewards.ToString();
            Record["race"] = race.ToString();
            Record["favoredClassStatus"] = ProductStatic("KingmakerGunslinger.FavoredClass.FavoredClassIntegrationStatusRegistry", "Current").ToString();
            object bridge = ProductStatic("KingmakerGunslinger.FavoredClass.Hooks.FavoredClassHostRaceBridge", "Scope");
            Record["mostlyHumanPrerequisites"] = bridge == null ? 0 : (int)Member(bridge, "Total");
            string stack = (string)ProductStatic(StackType, "Status");
            Record["stack"] = stack;
            int rows = Asset<BlueprintCharacterClass>(AlchemistClassGuid).Archetypes.Count(value => value.AssetGuid == ToxicantPairGuid);
            Record["stackRows"] = rows;

            object urban = ProductStatic("KingmakerGunslinger.UrbanBarbarian.UrbanCotwCompatibilityStatusRegistry", "Current");
            Record["urban"] = Member(urban, "Surface").ToString();
            Record["urbanDiagnostic"] = (string)Member(urban, "Diagnostic");
            Record["urbanText"] = (string)Member(urban, "InteroperabilityStatus");
            DescribeRage(cotw);

            var prefix = ProductStatic("KingmakerGunslinger.Compatibility.CotwSpontaneousSlotCompatibility", "_patched") as MethodBase;
            Record["slotInstalled"] = prefix != null;
            if (Id("slot") != "refused") UseSpontaneousSlot();

            bool reference = Id("build") == "reference";
            string expectedUnmet = Id("unmet") == "none" ? string.Empty : Id("unmet");
            Expect(unmet == expectedUnmet, "requirements not met: " + unmet);
            string[] identity = { Id("rewards"), Id("race") };
            object[] decisions = { rewards, race };
            for (int index = 0; index < 2; index++)
            {
                string state = Member(decisions[index], "State").ToString(), detail = (string)Member(decisions[index], "Detail") ?? string.Empty;
                Expect(state == identity[index], "favored class route " + index + ": " + decisions[index]);
                if (state == "Ready") Expect(detail.StartsWith("equivalent-build", StringComparison.Ordinal) == !reference, "route " + index + " names its build: " + detail);
            }
            Expect((int)Record["mostlyHumanPrerequisites"] > 0 == (Id("race") == "Ready"), "Mostly Human access");
            Expect((stack == "offered") == (Id("stack") == "offered") && rows == (Id("stack") == "offered" ? 1 : 0), "combined archetype: " + stack + ", rows " + rows);
            Expect((string)Record["urban"] == Id("urban"), "Urban Barbarian: " + Record["urbanDiagnostic"]);
            Expect((prefix != null) == (Id("slot") == "repaired"), "action bar repair installed: " + (prefix != null));
            yield break;
        }

        /// <summary>The finished native Rage and ours, and the general check's answer, also where the reference check decided.</summary>
        private void DescribeRage(Assembly cotw)
        {
            object library = ProductStatic(Bootstrap, "Library"), set = ProductStatic(Bootstrap, "UrbanBarbarian");
            object graph = Product("KingmakerGunslinger.UrbanBarbarian.UrbanCotwCompatibilityRuntime").GetMethod("Read", Any)
                .Invoke(null, new[] { library, cotw, Member(set, "NativeRageBuff"), Member(set, "RageBuff") });
            var row = new JObject();
            foreach (FieldInfo field in graph.GetType().GetFields(Any).Where(value => !value.IsStatic))
            {
                object value = field.GetValue(graph);
                row[field.Name] = value == null ? null : JToken.FromObject(value);
            }
            var failed = (string)Product("KingmakerGunslinger.UrbanBarbarian.UrbanRageGraphPolicy").GetMethod("FailedCheck", Any).Invoke(null, new[] { graph });
            row["failedCheck"] = failed;
            var buff = (BlueprintScriptableObject)Member(set, "NativeRageBuff");
            object steps = ((BlueprintComponent[])Member(buff, "ComponentsArray")).Single(value => value.GetType().Name == "AddFactContextActions");
            row["steps"] = new JObject { ["buff"] = buff.AssetGuid, ["Activated"] = Steps(Member(steps, "Activated")),
                ["Deactivated"] = Steps(Member(steps, "Deactivated")), ["NewRound"] = Steps(Member(steps, "NewRound")) };
            Record["rage"] = row;
            Expect((failed == null) == (Id("urban") == "Supported"), "the finished Rage graph: " + failed);
        }

        /// <summary>A native action list as it stands: each step's type, what it names, and the lists inside it.</summary>
        private static JArray Steps(object list)
        {
            var row = new JArray();
            var actions = list == null ? null : Member(list, "Actions") as Array;
            if (actions == null) return row;
            foreach (object action in actions)
            {
                if (action == null) { row.Add("null"); continue; }
                var step = new JObject { ["type"] = action.GetType().FullName };
                foreach (FieldInfo field in action.GetType().GetFields(Any).Where(value => !value.IsStatic))
                {
                    object value = field.GetValue(action);
                    if (value is BlueprintScriptableObject) step[field.Name] = ((BlueprintScriptableObject)value).AssetGuid;
                    else if (value != null && value.GetType().Name == "ActionList") step[field.Name] = Steps(value);
                    else if (value != null && value.GetType().Name == "ConditionsChecker")
                        step[field.Name] = new JArray(((Array)Member(value, "Conditions")).Cast<object>().Select(condition => condition.GetType().Name + ":" +
                            string.Join(",", condition.GetType().GetFields(Any).Where(inner => !inner.IsStatic).Select(inner => inner.GetValue(condition))
                                .OfType<BlueprintScriptableObject>().Select(fact => fact.AssetGuid).ToArray())));
                }
                row.Add(step);
            }
            return row;
        }

        private const string RewardName = "KMG Saved Rewards";
        private static readonly string[] RewardEffects = { "gunslinger.grit", "gunslinger.initiative-deed" };

        private static object RewardPair(string effect)
        {
            object leaves = ProductStatic(Bootstrap, "FavoredClassLeaves");
            return leaves.GetType().GetMethod("Pair", Any).Invoke(leaves, new object[] { effect, null });
        }

        /// <summary>
        /// A legal Gunslinger 4 with four investments in each of two rewards: one finished step and three parts of the next.
        /// The product's own scenarios take such rewards through real level-ups; here only what a save keeps is in question.
        /// </summary>
        private IEnumerator<object> LocalizedRewardSetup()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData unit = StarterCompanion(Near(2f, 0f));
            unit.IsBrainActive = false;
            unit.Descriptor.CustomName = RewardName;
            Level(unit, Blueprint<BlueprintCharacterClass>("class"), null, 4);
            foreach (string effect in RewardEffects)
            {
                object pair = RewardPair(effect);
                AddFeat(unit, ((BlueprintFeature)Member(pair, "Full")).AssetGuid);
                Feature part = AddFeat(unit, ((BlueprintFeature)Member(pair, "Partial")).AssetGuid);
                while (part.GetRank() < 3) part.AddRank();
            }
            JudgeRewards(unit, true);
            yield return null;
        }

        private IEnumerator<object> LocalizedRewardCheck()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData unit = NamedCharacter(RewardName);
            if (unit == null) { findings.Add(RewardName + " did not load"); yield break; }
            JudgeRewards(unit, Id("rewards") == "active");
        }

        /// <summary>The ranks are always there. Each finished step counts once with a supported host, and not at all without one.</summary>
        private void JudgeRewards(UnitEntityData unit, bool active)
        {
            object handles = ProductStatic("KingmakerGunslinger.FavoredClass.FavoredClassIntegrationCoordinator", "Host");
            Record["decision"] = handles == null ? null : Member(handles, "Decision").ToString();
            Record["integration"] = ProductStatic("KingmakerGunslinger.FavoredClass.FavoredClassIntegrationStatusRegistry", "Current").ToString();
            var grit = Blueprint<BlueprintAbilityResource>("grit");
            var rewards = new JObject();
            Record["rewards"] = rewards;
            Func<int> initiative = () => (int)Product("KingmakerGunslinger.FavoredClass.Mechanics.FavoredClassEarnedSteps").GetMethod("InitiativeBonus", Any)
                .Invoke(null, new object[] { unit.Descriptor });
            int gritWith = grit.GetMaxAmount(unit.Descriptor), initiativeWith = initiative();
            foreach (string effect in RewardEffects)
            {
                object pair = RewardPair(effect);
                var full = (BlueprintFeature)Member(pair, "Full");
                int steps = unit.Descriptor.Progression.Features.GetRank(full), parts = unit.Descriptor.Progression.Features.GetRank((BlueprintFeature)Member(pair, "Partial"));
                rewards[effect] = new JObject { ["full"] = steps, ["partial"] = parts };
                Expect(steps == 1 && parts == 3, effect + ": ranks " + steps + "/" + parts);
                // The bonus is what goes away with the finished step.
                unit.Descriptor.RemoveFact(full);
            }
            int gritGain = gritWith - grit.GetMaxAmount(unit.Descriptor), initiativeGain = initiativeWith - initiative();
            foreach (string effect in RewardEffects) AddFeat(unit, ((BlueprintFeature)Member(RewardPair(effect), "Full")).AssetGuid);
            Record["gains"] = new JObject { ["grit"] = gritGain, ["initiative"] = initiativeGain, ["gritMaximum"] = gritWith };
            Expect(gritGain == (active ? 1 : 0) && initiativeGain == (active ? 1 : 0), "gains " + Record["gains"].ToString(Newtonsoft.Json.Formatting.None) + " although active=" + active);
            Expect(((string)Record["integration"]).Contains("Published") == active, "integration " + Record["integration"]);
        }

        /// <summary>A real sorcerer's spell in the action-bar slot that Call of the Wild's prefix answers for.</summary>
        private void UseSpontaneousSlot()
        {
            UnitEntityData unit = SpawnFriendly("Slot", Near(3f, 0f));
            Spellbook book = unit.Descriptor.DemandSpellbook(Asset<BlueprintCharacterClass>(SorcererClass).Spellbook);
            book.AddCasterLevel();
            var spell = Asset<BlueprintAbility>(MagicMissile);
            book.AddKnown(1, spell);
            AbilityData known = book.GetKnownSpells(1).Single(value => value.Blueprint == spell);
            var slot = new MechanicActionBarSlotSpontaneusSpell { Spell = known, Unit = unit };
            var counts = new JArray();
            for (int i = 0; i < 5; i++) counts.Add(slot.GetConvertedAbilityData().Count);
            Record["slotConversions"] = counts;
            Record["slotSpellKept"] = ReferenceEquals(slot.Spell, known);
            Expect((bool)Record["slotSpellKept"] && counts.Values<int>().Distinct().Count() == 1, "a spontaneous spell in the action bar");
        }
    }
}
