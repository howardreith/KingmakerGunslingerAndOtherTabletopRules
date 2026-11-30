using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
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

                if (!SpawnTarget("combinedArcanistCastTarget", ownedUnits.Count, out UnitEntityData target))
                    continue;
                ownedUnits.Add(target);
                foreach (object step in ObserveCombinedCasting(caster, target, characterClass, row))
                    yield return step;
            }

            if (!observedKeys.OrderBy(key => key, StringComparer.Ordinal).SequenceEqual(expectedKeys))
                problems.Add("loaded Brown-Fur combinations differ: " + string.Join(" | ", observedKeys));
        }

        private IEnumerable<object> ObserveCombinedCasting(UnitEntityData caster, UnitEntityData target,
            BlueprintCharacterClass characterClass, JObject row)
        {
            Spellbook[] books = caster.Descriptor.Spellbooks.ToArray();
            var spontaneous = books.SingleOrDefault(book => book.Blueprint.Spontaneous);
            var preparation = books.SingleOrDefault(book => !book.Blueprint.Spontaneous);
            if (spontaneous == null || preparation == null)
            {
                problems.Add("The selected combination has no unique actual casting and preparation books");
                yield break;
            }

            int classLevel = caster.Descriptor.Progression.GetClassLevel(characterClass);
            var bookRows = new JArray();
            foreach (Spellbook book in books)
            {
                var bookRow = new JObject
                {
                    ["name"] = book.Blueprint.name, ["id"] = book.Blueprint.AssetGuid,
                    ["spontaneous"] = book.Blueprint.Spontaneous, ["fixtureLevelBefore"] = book.CasterLevel
                };
                // Reuse the established detached-caster preparation boundary.
                // The selected archetype and both book identities already exist.
                while (book.CasterLevel < classLevel) book.AddCasterLevel();
                book.UpdateAllSlotsSize(false);
                book.Rest();
                bookRow["fixtureLevelAfter"] = book.CasterLevel;
                bookRows.Add(bookRow);
            }
            row["spellbooks"] = bookRows;

            bool standardBook = ReferenceEquals(spontaneous.Blueprint, C("CastingSpellbook"));
            row["usesExactAcceptedCastingBook"] = standardBook;
            bool hasBullsStrength = spontaneous.Blueprint.SpellList.SpellsByLevel
                .Where(level => level.SpellLevel == 2).SelectMany(level => level.Spells)
                .Any(spell => spell.AssetGuid == BullsStrength);
            row["listsBullsStrengthAtLevelTwo"] = hasBullsStrength;
            if (standardBook && hasBullsStrength)
            {
                BlueprintAbility spell = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(BullsStrength);
                var toggleBlueprint = ((BlueprintActivatableAbility[])B("ScoreActivatables"))[0];
                var toggle = caster.Descriptor.ActivatableAbilities.Enumerable
                    .Single(value => ReferenceEquals(value.Blueprint, toggleBlueprint));
                var cast = new JObject();
                row["powerfulChange"] = cast;
                PrepareCombinationSpell(caster, target, spontaneous, preparation, spell, 2);
                toggle.IsOn = true;
                foreach (object step in RunCombinationSpell(caster, target, new AbilityData(spell, spontaneous), 2, cast))
                    yield return step;
                JObject modifier = Modifiers(target, StatType.Strength, BullsStrength);
                cast["modifier"] = modifier;
                if ((string)cast["commandResult"] != "Success" ||
                    (int?)cast["reservoirBefore"] - (int?)cast["reservoirAfter"] != 1 ||
                    (int)modifier["count"] != 1 || (int)modifier["value"] != 6 ||
                    (string)modifier["descriptor"] != "Enhancement")
                    problems.Add("The selected Powerful Change did not apply one +6 enhancement and debit one point");
                toggle.IsOn = false;
            }
            else if (standardBook)
                problems.Add("The selected enhancement is missing from the canonical book");

            foreach (object step in ObserveCombinedShare(caster, target, spontaneous, preparation, row))
                yield return step;
        }

        private IEnumerable<object> ObserveCombinedShare(UnitEntityData caster, UnitEntityData target,
            Spellbook casting, Spellbook preparation, JObject row)
        {
            var spellChoices = casting.Blueprint.SpellList.SpellsByLevel
                .Where(level => level.SpellLevel > 0 && level.SpellLevel <= 4)
                .SelectMany(level => level.Spells.Where(spell => spell != null &&
                    spell.Range == AbilityRange.Personal && spell.School == SpellSchool.Transmutation)
                    .Select(spell => new { Spell = spell, Level = level.SpellLevel }))
                .OrderBy(choice => choice.Spell.AssetGuid, StringComparer.Ordinal).ToArray();
            var selected = spellChoices.FirstOrDefault(choice => choice.Spell.AssetGuid ==
                "41ceee31b77741e99d3b0990bbe40a2a") // Resinous Skin, accepted Share control
                ?? spellChoices.FirstOrDefault();
            var toggleBlueprint = (BlueprintActivatableAbility)B("ShareTransmutationAbility");
            var toggle = caster.Descriptor.ActivatableAbilities.Enumerable
                .SingleOrDefault(value => ReferenceEquals(value.Blueprint, toggleBlueprint));
            if (toggle == null || selected == null)
            {
                problems.Add("The granted Share toggle or a native listed Personal Transmutation is missing");
                yield break;
            }

            PrepareCombinationSpell(caster, target, casting, preparation, selected.Spell, selected.Level);
            var reservoir = (BlueprintAbilityResource)C("Reservoir");
            int before = caster.Descriptor.Resources.GetResourceAmount(reservoir);
            var ally = new TargetWrapper(target);
            var self = new TargetWrapper(caster);
            toggle.IsOn = false;
            var baseline = new AbilityData(selected.Spell, casting);
            bool baselineAlly = baseline.CanTarget(ally);
            string normalAnchor = baseline.TargetAnchor.ToString();
            toggle.IsOn = true;
            var armed = new AbilityData(selected.Spell, casting);
            bool armedAlly = armed.CanTarget(ally);
            bool armedSelf = armed.CanTarget(self);
            int after = caster.Descriptor.Resources.GetResourceAmount(reservoir);
            row["shareTargeting"] = new JObject
            {
                ["spell"] = selected.Spell.name, ["spellId"] = selected.Spell.AssetGuid,
                ["spellLevel"] = selected.Level, ["registeredToggleOn"] = toggle.IsOn,
                ["unarmedAlly"] = baselineAlly, ["armedAlly"] = armedAlly,
                ["armedSelf"] = armedSelf, ["normalAnchor"] = normalAnchor,
                ["armedAnchor"] = armed.TargetAnchor.ToString(),
                ["reservoirBefore"] = before, ["reservoirAfter"] = after
            };
            if (!toggle.IsOn || baselineAlly || !armedSelf || before != after || !armedAlly)
            {
                problems.Add("The registered Share toggle did not admit the ally without a pre-command debit");
                toggle.IsOn = false;
                yield break;
            }

            var delivery = new JObject();
            row["shareDelivery"] = delivery;
            foreach (object step in RunCombinationSpell(caster, target, armed, selected.Level, delivery))
                yield return step;
            Buff[] effects = target.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(buff =>
                ReferenceEquals(buff.Context?.MaybeCaster, caster) &&
                ReferenceEquals(buff.Context?.SourceAbility, selected.Spell)).ToArray();
            delivery["ownedEffects"] = new JArray(effects.Select(buff => buff.Blueprint.AssetGuid));
            if ((string)delivery["commandResult"] != "Success" ||
                (int?)delivery["reservoirBefore"] - (int?)delivery["reservoirAfter"] != 1 ||
                effects.Length != 1)
                problems.Add("The selected Share cast did not deliver one owned effect and debit one point");
            toggle.IsOn = false;
        }

        private void PrepareCombinationSpell(UnitEntityData caster, UnitEntityData target,
            Spellbook casting, Spellbook preparation, BlueprintAbility spell, int level)
        {
            caster.Commands.InterruptAll(true);
            caster.Position = target.Position + new Vector3(0.6f, 0f, 0f);
            foreach (Spellbook book in new[] { casting, preparation })
            {
                book.Rest();
                if (!book.IsKnown(spell)) book.AddKnown(level, spell, true);
            }
            var reservoir = (BlueprintAbilityResource)C("Reservoir");
            int balance = caster.Descriptor.Resources.GetResourceAmount(reservoir);
            if (balance < 4) caster.Descriptor.Resources.Restore(reservoir, 4 - balance);
        }

        private IEnumerable<object> RunCombinationSpell(UnitEntityData caster, UnitEntityData target,
            AbilityData data, int level, JObject receipt)
        {
            var reservoir = (BlueprintAbilityResource)C("Reservoir");
            var wrapper = new TargetWrapper(target);
            receipt["caster"] = caster.UniqueId;
            receipt["target"] = target.UniqueId;
            receipt["spell"] = data.Blueprint.AssetGuid;
            receipt["reservoirBefore"] = caster.Descriptor.Resources.GetResourceAmount(reservoir);
            receipt["slotsBefore"] = data.Spellbook.GetSpontaneousSlots(level);
            receipt["available"] = data.IsAvailable;
            receipt["targetable"] = data.CanTarget(wrapper);
            if (!data.IsAvailable || !data.CanTarget(wrapper))
            {
                problems.Add("The real spell command was unavailable before dispatch");
                yield break;
            }

            bool paused = Game.Instance.IsPaused;
            caster.Wake(0f);
            bool addedAwake = !Game.Instance.State.AwakeUnits.Contains(caster);
            if (addedAwake) Game.Instance.State.AwakeUnits.Add(caster);
            cleanups.Add(() =>
            {
                if (addedAwake) Game.Instance.State.AwakeUnits.Remove(caster);
                Game.Instance.IsPaused = paused;
            });
            var command = new UnitUseAbility(data, wrapper);
            caster.Commands.Run(command);
            float deadline = Time.realtimeSinceStartup + 12f;
            while (!command.IsFinished && Time.realtimeSinceStartup < deadline)
            {
                Game.Instance.IsPaused = false;
                yield return null;
            }
            Game.Instance.IsPaused = paused;
            receipt["finished"] = command.IsFinished;
            receipt["commandResult"] = command.Result.ToString();
            receipt["reservoirAfter"] = caster.Descriptor.Resources.GetResourceAmount(reservoir);
            receipt["slotsAfter"] = data.Spellbook.GetSpontaneousSlots(level);
            if (!command.IsFinished || command.Result != UnitCommand.ResultType.Success ||
                (int)receipt["slotsBefore"] - (int)receipt["slotsAfter"] != 1)
                problems.Add("The ordinary native command failed to finish with exactly one slot spent");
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
