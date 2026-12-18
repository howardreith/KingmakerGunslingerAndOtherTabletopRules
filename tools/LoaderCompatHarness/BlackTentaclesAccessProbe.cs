using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Loot;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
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
    }
}
