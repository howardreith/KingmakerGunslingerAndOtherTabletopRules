using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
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
        private const string SorcererClass = "b3a505fb61437dc4097f43c3f8f9a4cf", MagicMissile = "4ac47ddb9fa1eaf43a1b6809980cfbd2", ConversionSpell = "5590652e1c2225c4ca30c4a699ab3649";

        private IEnumerator<object> LocalizedCompatibility()
        {
            Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies();
            Assembly host = loaded.Single(value => value.GetName().Name == "ZFavoredClass"), cotw = loaded.Single(value => value.GetName().Name == "CallOfTheWild");
            // The game and the settings these answers belong to.
            Record["game"] = new JObject { ["version"] = Application.version, ["assembly"] = LoaderIdentity.Describe(typeof(Game).Assembly) };
            ((JObject)Record["game"]["assembly"]).Remove("location");
            var settings = new JObject();
            Record["providerSettings"] = settings;
            foreach (Assembly provider in new[] { host, cotw })
            {
                string path = UnityModManagerNet.UnityModManager.modEntries.Single(value => value.Assembly == provider).Path;
                foreach (string file in System.IO.Directory.GetFiles(path, "*ettings.json"))
                    settings[provider.GetName().Name + "/" + System.IO.Path.GetFileName(file)] = JToken.Parse(System.IO.File.ReadAllText(file));
            }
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

            // Registered and in effect are two things: only the product's own answer about the last rebuild counts as repaired.
            const string Slot = "KingmakerGunslinger.Compatibility.CotwSpontaneousSlotCompatibility";
            bool registered = ProductStatic(Slot, "_patched") != null;
            string repair = (string)ProductStatic(Slot, "Repair");
            Record["slotRegistered"] = registered;
            Record["slotRepair"] = repair;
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
            Expect(registered == (Id("slot") == "repaired") && repair == (registered ? "effective" : "not-installed"), "action bar repair: " + repair);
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

        private const string BarbarianRage = "df6a2cce8e3a9bd4592fb1968b83f730", BarbarianRageRounds = "24353fcf8096ea54684a72bf58dedbc9";

        /// <summary>
        /// The powers that the finished Rage gives to whoever knows them, on an ordinary barbarian and on an Urban Barbarian:
        /// each must start with the real Rage toggle, change the same numbers by the same amount, and go when Rage ends.
        /// </summary>
        private IEnumerator<object> LocalizedRagePowers()
        {
            Game.Instance.IsPaused = true;
            object set = ProductStatic(Bootstrap, "UrbanBarbarian");
            var barbarian = (BlueprintCharacterClass)Member(set, "BarbarianClass");
            var urban = (BlueprintArchetype)Member(set, "Archetype");
            BlueprintBuff[] rages = { (BlueprintBuff)Member(set, "NativeRageBuff"), (BlueprintBuff)Member(set, "RageBuff") };
            var units = new UnitEntityData[2];
            for (int i = 0; i < 2; i++)
            {
                units[i] = StarterCompanion(Near(2f + 2f * i, 0f));
                units[i].IsBrainActive = false;
                Level(units[i], barbarian, i == 0 ? null : urban, 4);
            }
            yield return null;

            var list = new JArray();
            Record["powers"] = list;
            int working = 0;
            var steps = ((BlueprintComponent[])Member(rages[0], "ComponentsArray")).Single(value => value.GetType().Name == "AddFactContextActions");
            foreach (object step in (Array)Member(Member(steps, "Activated"), "Actions"))
            {
                if (step.GetType().Name != "Conditional") continue;
                object[] conditions = ((Array)Member(Member(step, "ConditionsChecker"), "Conditions")).Cast<object>().ToArray();
                object[] known = conditions.Where(value => value.GetType().Name == "ContextConditionCasterHasFact").ToArray();
                if (known.Length != 1 || (bool)Member(known[0], "Not")) continue;
                var power = Member(known[0], "Fact") as BlueprintFeature;
                BlueprintBuff[] given = ((Array)Member(Member(step, "IfTrue"), "Actions")).Cast<object>()
                    .Where(value => value.GetType().Name == "ContextActionApplyBuff").Select(value => (BlueprintBuff)Member(value, "Buff")).ToArray();
                if (power == null || given.Length != 1) continue;
                var row = new JObject { ["power"] = power.name, ["buff"] = given[0].name };
                list.Add(row);
                var changes = new string[2];
                bool good = true;
                for (int i = 0; i < 2; i++)
                {
                    UnitEntityData unit = units[i];
                    JObject without = Rage(unit, rages[i], given[0]);
                    var fact = unit.Descriptor.AddFact(power);
                    JObject with = Rage(unit, rages[i], given[0]);
                    if (fact != null) unit.Descriptor.RemoveFact(fact);
                    var before = (JObject)without["stats"]; var after = (JObject)with["stats"];
                    changes[i] = string.Join(",", before.Properties().Where(value => (int)value.Value != (int)after[value.Name])
                        .Select(value => value.Name + ((int)after[value.Name] - (int)value.Value).ToString("+0;-0")).ToArray());
                    row[i == 0 ? "ordinaryRage" : "controlledRage"] = new JObject { ["learned"] = fact != null, ["changes"] = changes[i],
                        ["rage"] = with["rage"], ["during"] = with["during"], ["after"] = with["after"], ["withoutPower"] = without["during"] };
                    good &= fact != null && (bool)with["rage"] && (bool)with["during"] && !(bool)with["after"] && !(bool)without["during"];
                }
                bool same = changes[0] == changes[1];
                row["same"] = good && same;
                Expect(good && same, "a rage power under Controlled Rage: " + row.ToString(Newtonsoft.Json.Formatting.None));
                if (good && same && changes[0].Length > 0) working++;
                yield return null;
            }
            Record["powersThatChangeANumber"] = working;
            Expect(list.Count > 0 && working > 0, "powers compared " + list.Count + ", with a changed number " + working);
        }

        /// <summary>One use of the real Rage toggle: what the unit has and measures during it, and whether the power's buff outlives it.</summary>
        private static JObject Rage(UnitEntityData unit, BlueprintBuff rage, BlueprintBuff given)
        {
            var rounds = Asset<BlueprintAbilityResource>(BarbarianRageRounds);
            unit.Descriptor.Resources.Restore(rounds);
            Buff[] before = unit.Descriptor.Buffs.RawFacts.OfType<Buff>().ToArray();
            ActivatableAbility toggle = unit.Descriptor.ActivatableAbilities.Enumerable.Single(value => value.Blueprint.AssetGuid == BarbarianRage);
            // This toggle only starts in combat.
            unit.CombatState.JoinCombat();
            toggle.IsOn = true;
            toggle.TryStart();
            var row = new JObject { ["rage"] = unit.Descriptor.HasFact(rage), ["during"] = unit.Descriptor.HasFact(given), ["stats"] = Numbers(unit) };
            toggle.IsOn = false;
            toggle.Stop(true);
            row["after"] = unit.Descriptor.HasFact(rage) || unit.Descriptor.HasFact(given);
            unit.CombatState.LeaveCombat();
            // Fatigue would keep the next Rage from starting.
            foreach (Buff added in unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(value => !before.Contains(value)).ToArray()) added.Remove();
            return row;
        }

        private static JObject Numbers(UnitEntityData unit)
        {
            var row = new JObject();
            foreach (StatType type in Enum.GetValues(typeof(StatType)).Cast<StatType>().Distinct())
            {
                ModifiableValue value = unit.Descriptor.Stats.GetStat(type);
                if (value != null) row[type.ToString()] = value.ModifiedValue;
            }
            return row;
        }

        /// <summary>A real sorcerer's spell in the action-bar slot that Call of the Wild's prefix answers for.</summary>
        private void UseSpontaneousSlot()
        {
            UnitEntityData unit = SpawnFriendly("Slot", Near(3f, 0f));
            Spellbook book = unit.Descriptor.DemandSpellbook(Asset<BlueprintCharacterClass>(SorcererClass).Spellbook);
            // Without the Charisma for it the character would have no spell slots, and none could be seen to be kept.
            unit.Descriptor.Stats.Charisma.BaseValue = 18;
            book.AddCasterLevel();
            var spell = Asset<BlueprintAbility>(MagicMissile);
            book.AddKnown(1, spell);
            AbilityData known = book.GetKnownSpells(1).Single(value => value.Blueprint == spell);
            var slot = new MechanicActionBarSlotSpontaneusSpell { Spell = known, Unit = unit };
            var counts = new JArray();
            for (int i = 0; i < 5; i++) counts.Add(slot.GetConvertedAbilityData().Count);
            // A repeated refresh of a spell that converts into nothing: safe, but no proof that a conversion works.
            Record["slotRefreshWithoutConversion"] = counts;
            Record["slotSpellKept"] = ReferenceEquals(slot.Spell, known);
            Expect((bool)Record["slotSpellKept"] && counts.Values<int>().All(value => value == 0), "a spontaneous spell without conversions in the action bar");

            // The same spell once the character may convert it, in the way the game's own class feature allows it.
            var into = Asset<BlueprintAbility>(ConversionSpell);
            var list = new BlueprintAbility[10];
            list[1] = into;
            book.Rest();
            int slots = book.GetSpontaneousSlots(1);
            book.AddSpellConversionList(list);
            var eligible = new JArray();
            for (int i = 0; i < 3; i++)
                eligible.Add(new JArray(slot.GetConvertedAbilityData().Select(value => new JObject { ["spell"] = value.Blueprint.name, ["is"] = value.Blueprint == into,
                    ["source"] = ReferenceEquals(value.ConvertedFrom, known), ["caster"] = ReferenceEquals(value.Caster, unit.Descriptor), ["spellbook"] = ReferenceEquals(value.Spellbook, book) })));
            book.RemoveSpellConversionList(list);
            int after = slot.GetConvertedAbilityData().Count, slotsAfter = book.GetSpontaneousSlots(1);
            Record["slotEligibleConversion"] = new JObject { ["options"] = eligible, ["afterTheRightIsGone"] = after, ["slotsBefore"] = slots, ["slotsAfter"] = slotsAfter };
            Expect(eligible.All(options => options.Count() == 1 && options[0].Children<JProperty>().Where(value => value.Name != "spell").All(value => (bool)value.Value)) &&
                after == 0 && slots > 0 && slotsAfter == slots, "an eligible spontaneous conversion in the action bar");
        }
    }
}
