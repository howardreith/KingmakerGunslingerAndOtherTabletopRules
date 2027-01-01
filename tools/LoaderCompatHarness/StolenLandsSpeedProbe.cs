using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// R9: an Armored Hulk of each race from first level, out of combat, where the game lets armour be changed. Every row names
    /// the armour that is really worn, the load, and each thing that adds to or takes from the speed.
    /// </summary>
    internal sealed partial class StolenLandsDazeProbe
    {
        private const string Human = "0a5d473ead98b0646b94495af250fdc4", Dwarf = "c4faf439f0e70bd40b5e36ee80d06be7", SlowAndSteady = "786588ad1694e61498e77321d4b07157",
            Swiftness = "f95f4f3a10917114c82bcbebc4d0fd36", ImprovedSwiftness = "0db9a2b013e8fc6409611c2a16ae56bc";

        private IEnumerator<object> SpeedScript()
        {
            Record["facts"] = facts;
            var wearers = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("speed.human.", Human), new KeyValuePair<string, string>("speed.dwarf.", Dwarf) };
            if (HasProduct) wearers.Add(new KeyValuePair<string, string>("te.speed.oread.", Oread));
            foreach (bool on in Provided ? new[] { true, false } : new[] { true })
            {
                Option("FixArmoredHulkSwiftness", on);
                foreach (var wearer in wearers)
                {
                    string name = (on ? string.Empty : "off.") + wearer.Key;
                    UnitEntityData unit = Fresh(new Vector3(-2f, 0f, -2f));
                    unit.Descriptor.Stats.Strength.BaseValue = 20;
                    var race = Find<BlueprintRace>(wearer.Value);
                    LevelAs(unit, Find<BlueprintCharacterClass>(BarbarianClass), 1, 1, "ArmoredHulkArchetype", race);
                    yield return Until("the wearer", () => unit.IsInState && unit.View != null, 30);
                    yield return GameSeconds(0.5);
                    Fact(name + "race", unit.Descriptor.Progression.Race?.name + ", slow and steady " + unit.Descriptor.HasFact(Find<BlueprintUnitFact>(SlowAndSteady)) + ", immune to armour " + (bool)unit.Descriptor.State.Features.ImmuneToArmorSpeedPenalty);
                    string bare = Speed(unit);
                    Fact(name + "01.noArmour", bare);
                    yield return Wears(unit, ArmorProficiencyGroup.Medium, name);
                    Fact(name + "02.mediumOn", Speed(unit));
                    LevelAs(unit, Find<BlueprintCharacterClass>(BarbarianClass), 2, 4, null, null);
                    Fact(name + "03.swiftnessGainedInMedium", Speed(unit));
                    LevelAs(unit, Find<BlueprintCharacterClass>(BarbarianClass), 5, 5, null, null);
                    Fact(name + "04.improvedGainedInMedium", Speed(unit));
                    yield return Wears(unit, ArmorProficiencyGroup.Heavy, name);
                    Fact(name + "05.changedToHeavy", Speed(unit));
                    yield return Wears(unit, null, name);
                    Fact(name + "06.takenOff", Speed(unit));
                    yield return Wears(unit, ArmorProficiencyGroup.Heavy, name);
                    Fact(name + "07.heavyOnWithPowers", Speed(unit));
                    yield return Wears(unit, ArmorProficiencyGroup.Medium, name);
                    Fact(name + "08.changedToMedium", Speed(unit));
                    Kingmaker.Blueprints.Facts.Fact improved = unit.Descriptor.Progression.Features.GetFact(Find<BlueprintFeature>(ImprovedSwiftness)), swift = unit.Descriptor.Progression.Features.GetFact(Find<BlueprintFeature>(Swiftness));
                    Expect(improved != null && swift != null, new JObject { ["as"] = "movement", ["pair"] = name }, "the class did not give both powers");
                    if (improved != null) unit.Descriptor.RemoveFact(improved);
                    Fact(name + "09.improvedLost", Speed(unit));
                    if (swift != null) unit.Descriptor.RemoveFact(swift);
                    Fact(name + "10.bothLost", Speed(unit));
                    yield return Wears(unit, null, name);
                    string end = Speed(unit);
                    Fact(name + "11.noArmourAgain", end);
                    Expect(end == bare, new JObject { ["as"] = "movement", ["pair"] = name }, "the speed without armour was " + bare + " and is now " + end);
                    spawned.Remove(unit);
                    Remove(unit);
                }
            }
            Option("FixArmoredHulkSwiftness", true);
        }

        private object Wears(UnitEntityData unit, ArmorProficiencyGroup? group, string name)
        {
            unit.CombatState.LeaveCombat();
            if (group == null) unit.Body.Armor.RemoveItem();
            else unit.Body.Armor.InsertItem(new ItemEntityArmor(Armour(group.Value)));
            ItemEntityArmor worn = unit.Body.Armor.MaybeArmor;
            Expect(group == null ? worn == null : worn != null && worn.Blueprint.ProficiencyGroup == group.Value, new JObject { ["as"] = "movement", ["pair"] = name }, "the armour was not changed to " + (group?.ToString() ?? "none"));
            return GameSeconds(0.3);
        }

        private static string Speed(UnitEntityData unit)
        {
            var speed = unit.Stats.Speed;
            return speed.ModifiedValue + " ft., wearing " + (unit.Body.Armor.MaybeArmor?.Blueprint.name ?? "nothing") + ", load " + EncumbranceHelper.GetEncumbrance(unit.Descriptor) + ", base " + speed.BaseValue + ", changed by " +
                (speed.Modifiers.Any() ? string.Join(", ", speed.Modifiers.Select(one => one.ModValue.ToString("+0;-0") + " " + (one.Source?.Blueprint.name ?? one.ItemSource?.Blueprint.name ?? one.SourceComponent ?? "unnamed")).OrderBy(text => text, StringComparer.Ordinal).ToArray()) : "nothing");
        }
    }
}
