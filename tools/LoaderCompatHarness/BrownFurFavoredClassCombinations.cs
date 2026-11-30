using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class BrownFurProbe
    {
        private IEnumerable<object> FavoredClassCombinations()
        {
            foreach (object step in AwaitBrownFur()) yield return step;
            if (!ResolveBrownFur()) yield break;

            var characterClass = (BlueprintCharacterClass)C("ArcanistClass");
            var brownFur = (BlueprintArchetype)B("Archetype");
            var provider = AppDomain.CurrentDomain.GetAssemblies()
                .SingleOrDefault(assembly => assembly.GetName().Name == "ZFavoredClass");
            var marker = provider?.GetType("ZFavoredClass.StackingArchetypes+CombineArchetypes");
            var archetypesField = marker?.GetField("archetypes", Any);
            if (archetypesField == null)
            {
                problems.Add("Favored Class CombineArchetypes contract was not loaded");
                yield break;
            }

            var expectedKeys = new[]
            {
                "SpellSpecialistArcanistArchetype",
                "SpellSpecialistArcanistArchetype,UnletteredArcanistArchetype",
                "UnletteredArcanistArchetype"
            };
            var observedKeys = new List<string>();
            var combinations = new JArray();
            result["combinations"] = combinations;
            var ownedUnits = new List<UnitEntityData>();
            cleanups.Add(() =>
            {
                foreach (UnitEntityData unit in ownedUnits) unit.Dispose();
            });

            foreach (BlueprintArchetype combined in characterClass.Archetypes)
            {
                var component = combined.ComponentsArray.SingleOrDefault(item => item.GetType() == marker);
                if (component == null) continue;

                var parts = (BlueprintArchetype[])archetypesField.GetValue(component);
                if (!parts.Contains(brownFur)) continue;

                string key = string.Join(",", parts.Where(item => item != brownFur)
                    .Select(item => item.name).OrderBy(name => name, StringComparer.Ordinal));
                observedKeys.Add(key);
                var row = new JObject
                {
                    ["name"] = combined.name,
                    ["guid"] = combined.AssetGuid,
                    ["expectedGuid"] = MergeConstituentIds(parts),
                    ["selectorCount"] = characterClass.Archetypes.Count(item => item.AssetGuid == combined.AssetGuid),
                    ["constituents"] = new JArray(parts.Select(item => new JObject
                    {
                        ["name"] = item.name,
                        ["guid"] = item.AssetGuid,
                        ["adds"] = DescribeEntries(item.AddFeatures),
                        ["removes"] = DescribeEntries(item.RemoveFeatures)
                    })),
                    ["combinedAdds"] = DescribeEntries(combined.AddFeatures),
                    ["combinedRemoves"] = DescribeEntries(combined.RemoveFeatures)
                };
                combinations.Add(row);
                if (!expectedKeys.Contains(key) || (string)row["expectedGuid"] != combined.AssetGuid ||
                    (int)row["selectorCount"] != 1 || combined.AddFeatures.Any(entry => entry.Features.Any()) ||
                    combined.RemoveFeatures.Any(entry => entry.Features.Any()))
                {
                    problems.Add("unexpected selector identity or direct grant on " + combined.name);
                    continue;
                }

                UnitEntityData caster = Spawn(new Vector3(2f, 0f, 2f));
                if (caster == null)
                {
                    problems.Add("could not create a disposable Arcanist for " + combined.name);
                    continue;
                }
                ownedUnits.Add(caster);
                caster.Descriptor.Stats.Intelligence.BaseValue = 30;
                row["caster"] = caster.UniqueId;
                var checkpoints = new JArray();
                row["checkpoints"] = checkpoints;

                BlueprintFeatureBase[] tracked = parts.SelectMany(part =>
                    part.AddFeatures.Concat(part.RemoveFeatures)).SelectMany(entry => entry.Features)
                    .Distinct().ToArray();
                var expectedGrants = new HashSet<BlueprintFeatureBase>();
                var apply = typeof(LevelUpController).GetMethod("ApplyLevelup", Any);
                for (int level = 1; level <= 9; level++)
                {
                    var removed = new HashSet<BlueprintFeatureBase>(parts.SelectMany(part =>
                        FeaturesAt(part.RemoveFeatures, level)));
                    var added = parts.SelectMany(part => FeaturesAt(part.AddFeatures, level)).ToArray();
                    var levelGrants = FeaturesAt(characterClass.Progression.LevelEntries, level)
                        .Where(feature => !removed.Contains(feature)).Concat(added).ToArray();
                    LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(
                        caster.Descriptor, false, null, null, level == 1
                            ? LevelUpState.CharBuildMode.CharGen : LevelUpState.CharBuildMode.LevelUp);
                    var selections = new JArray();
                    try
                    {
                        if (!controller.SelectClass(characterClass, false) ||
                            (level == 1 && !controller.AddArchetype(combined)))
                            throw new InvalidOperationException("native level-up selection refused " +
                                combined.name + " at level " + level);
                        controller.ApplyClassMechanics();
                        foreach (BlueprintFeatureSelection selection in tracked.OfType<BlueprintFeatureSelection>())
                        {
                            int expectedCount = levelGrants.Count(grant => ReferenceEquals(grant, selection));
                            int observedCount = controller.State.Selections.Count(state =>
                                ReferenceEquals(state.Selection, selection));
                            if (expectedCount != 0 || observedCount != 0)
                                selections.Add(new JObject
                                {
                                    ["name"] = selection.name, ["id"] = selection.AssetGuid,
                                    ["expectedCount"] = expectedCount, ["stateCount"] = observedCount
                                });
                            if (expectedCount != observedCount)
                                problems.Add(combined.name + " level " + level + ": " + selection.name +
                                    " selection count " + observedCount + ", expected " + expectedCount);
                        }
                        apply.Invoke(controller, new object[] { caster.Descriptor });
                    }
                    finally
                    {
                        controller.Cancel();
                    }

                    var classData = caster.Descriptor.Progression.GetClassData(characterClass);
                    string[] installed = classData.Archetypes.Select(item => item.AssetGuid).ToArray();
                    string[] expectedArchetypes = parts.Concat(new[] { combined })
                        .Select(item => item.AssetGuid).ToArray();
                    if (classData.Level != level || installed.Length != expectedArchetypes.Length ||
                        !new HashSet<string>(installed).SetEquals(expectedArchetypes))
                        problems.Add("native progression did not retain the exact archetypes at level " +
                            level + " for " + combined.name);

                    expectedGrants.UnionWith(levelGrants);
                    var facts = new JArray();
                    foreach (BlueprintFeatureBase feature in tracked)
                    {
                        int count = caster.Descriptor.Progression.Features.Enumerable
                            .Count(fact => ReferenceEquals(fact.Blueprint, feature));
                        bool selection = feature is BlueprintFeatureSelection;
                        bool expected = expectedGrants.Contains(feature);
                        facts.Add(new JObject
                        {
                            ["guid"] = feature.AssetGuid, ["name"] = feature.name,
                            ["expected"] = expected, ["factCount"] = count, ["selection"] = selection
                        });
                        if (count > 1 || (!selection && (count == 1) != expected))
                            problems.Add(combined.name + " level " + level + ": " + feature.name +
                                " fact count " + count + ", expected " + expected);
                    }
                    checkpoints.Add(new JObject
                    {
                        ["level"] = level, ["appliedArchetypes"] = new JArray(installed),
                        ["added"] = new JArray(added.Select(feature => feature.AssetGuid)),
                        ["removed"] = new JArray(removed.Select(feature => feature.AssetGuid)),
                        ["facts"] = facts, ["trackedSelections"] = selections
                    });
                }

                Spellbook[] registeredBooks = caster.Descriptor.Spellbooks.ToArray();
                row["spellbooks"] = new JArray(registeredBooks.Select(book => new JObject
                {
                    ["name"] = book.Blueprint.name, ["id"] = book.Blueprint.AssetGuid,
                    ["spontaneous"] = book.Blueprint.Spontaneous, ["casterLevel"] = book.CasterLevel,
                    ["levelTwoTestSpell"] = book.Blueprint.SpellList?.SpellsByLevel
                        .Where(level => level.SpellLevel == 2).SelectMany(level => level.Spells)
                        .Any(spell => spell.AssetGuid == BullsStrength)
                }));
                Spellbook[] testBooks = registeredBooks.Where(book => book.Blueprint.Spontaneous &&
                    book.Blueprint.SpellList?.SpellsByLevel.Where(level => level.SpellLevel == 2)
                        .SelectMany(level => level.Spells).Any(spell => spell.AssetGuid == BullsStrength) == true)
                    .ToArray();
                if (testBooks.Length != 1)
                {
                    problems.Add("no unique actual casting book offers the selected transmutation for " + combined.name);
                    continue;
                }
                if (!SpawnTarget("combinedArcanistCastTarget", ownedUnits.Count, out UnitEntityData target))
                    continue;
                ownedUnits.Add(target);
                JObject cast = CastAbilityBonus(caster, target, BullsStrength,
                    StatType.Strength, 0, 6, actualCastingBook: testBooks[0]);
                row["powerfulChange"] = cast;
                if ((string)cast["commandResult"] != "Success" ||
                    (int?)cast["reservoirBefore"] - (int?)cast["reservoirAfter"] != 1)
                    problems.Add("the real Powerful Change command or its one-point debit did not qualify: " +
                        combined.name);
                yield return null;
            }

            if (!observedKeys.OrderBy(key => key, StringComparer.Ordinal).SequenceEqual(expectedKeys))
                problems.Add("loaded Brown-Fur combinations differ: " + string.Join(" | ", observedKeys));
        }

        private static string MergeConstituentIds(BlueprintArchetype[] parts)
        {
            // The pinned CotW MergeIds and MergeIdsMultiple XOR the constituent GUIDs.
            return string.Concat(Enumerable.Range(0, 32).Select(index => parts.Aggregate(0,
                (value, part) => value ^ Convert.ToInt32(part.AssetGuid.Substring(index, 1), 16))
                .ToString("x")));
        }

        private static IEnumerable<BlueprintFeatureBase> FeaturesAt(
            IEnumerable<LevelEntry> entries, int level)
        {
            return entries.Where(entry => entry.Level == level).SelectMany(entry => entry.Features);
        }

        private static JArray DescribeEntries(IEnumerable<LevelEntry> entries)
        {
            return new JArray(entries.Select(entry => new JObject
            {
                ["level"] = entry.Level,
                ["features"] = new JArray(entry.Features.Select(feature => new JObject
                {
                    ["name"] = feature.name, ["guid"] = feature.AssetGuid
                }))
            }));
        }
    }
}
