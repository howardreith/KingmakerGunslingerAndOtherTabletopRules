using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using static KmgLoaderCompatHarness.BrownFurCombinationIdentity;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class BrownFurProbe
    {
        private IEnumerable<object> FavoredClassCombinations()
        {
            foreach (object step in AwaitBrownFur()) yield return step;
            if (!ResolveBrownFur() || !VerifyCombinationProviders()) yield break;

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

            string[] expectedKeys = WrapperIds.Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray();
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
                if (!WrapperIds.TryGetValue(key, out string stableId) || stableId != combined.AssetGuid ||
                    (string)row["expectedGuid"] != combined.AssetGuid ||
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
                    .Concat(WitnessFeatureIds.Select(id => ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(id)))
                    .Distinct().ToArray();
                if (tracked.Any(feature => feature == null))
                {
                    problems.Add("A pinned progression witness feature did not resolve");
                    continue;
                }
                var expectedGrants = new List<BlueprintFeatureBase>();
                Type native = product.GetType("KingmakerGunslinger.RuntimeTesting.FavoredClassLevelUpHarness", true);
                var configure = native.GetMethod("Configure", Any);
                var selectFavored = native.GetMethod("ChooseFavoredClass", Any);
                var fill = native.GetMethod("FillOthers", Any);
                var confirm = native.GetMethod("Confirm", Any);
                BlueprintRace race = Game.Instance.Player.MainCharacter.Value.Descriptor.Progression.Race;
                bool complete = true;
                for (int level = 1; level <= 9; level++)
                {
                    var constituentEntries = parts.Select(part => new
                    {
                        Source = part,
                        Adds = FeaturesAt(part.AddFeatures, level).ToArray(),
                        Removes = FeaturesAt(part.RemoveFeatures, level).ToArray()
                    }).ToArray();
                    foreach (var contributor in constituentEntries)
                        foreach (string id in WitnessFeatureIds)
                            if (!ConstituentEntriesMatch(contributor.Source.name, id, level,
                                contributor.Adds.Count(feature => feature.AssetGuid == id),
                                contributor.Removes.Count(feature => feature.AssetGuid == id)))
                                problems.Add(combined.name + " level " + level + ": " + contributor.Source.name +
                                    " contributions differ for pinned feature " + id);
                    var removed = constituentEntries.SelectMany(entry => entry.Removes).ToArray();
                    var added = constituentEntries.SelectMany(entry => entry.Adds).ToArray();
                    var levelGrants = FeaturesAt(characterClass.Progression.LevelEntries, level)
                        .Where(feature => !removed.Contains(feature)).Concat(added).ToArray();
                    LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(
                        caster.Descriptor, false, null, null, LevelUpState.CharBuildMode.LevelUp);
                    var selections = new JArray();
                    var visit = new JObject { ["level"] = level, ["trackedSelections"] = selections };
                    checkpoints.Add(visit);
                    try
                    {
                        configure.Invoke(null, new object[] { controller, caster.Descriptor, race,
                            characterClass, "KMG combination witness", combined });
                        if (level == 1)
                            selectFavored.Invoke(null, new object[] { controller, characterClass, visit });
                        CompleteCombinationChoices(controller, fill, visit);
                        foreach (BlueprintFeatureSelection selection in tracked.OfType<BlueprintFeatureSelection>())
                        {
                            int contributionCount = levelGrants.Count(grant => ReferenceEquals(grant, selection));
                            int expectedCount = ExpectedSelectionCount(key, selection.AssetGuid, level) ?? contributionCount;
                            FeatureSelectionState[] observed = controller.State.Selections.Where(state =>
                                ReferenceEquals(state.Selection, selection)).ToArray();
                            if (expectedCount != 0 || observed.Length != 0 || ExpectedSelectionCount(key, selection.AssetGuid, level).HasValue)
                                selections.Add(new JObject
                                {
                                    ["name"] = selection.name, ["id"] = selection.AssetGuid,
                                    ["expectedCount"] = expectedCount, ["contributionCount"] = contributionCount,
                                    ["stateCount"] = observed.Length,
                                    ["nativeSources"] = new JArray(observed.Select(state => state.Source?.AssetGuid)),
                                    ["chosen"] = new JArray(observed.Select(state => state.SelectedItem?.Feature?.AssetGuid))
                                });
                            if (expectedCount != observed.Length || expectedCount != contributionCount ||
                                observed.Any(state => state.SelectedItem?.Feature == null))
                                problems.Add(combined.name + " level " + level + ": " + selection.name +
                                    " did not resolve its " + expectedCount + " expected contribution(s)");
                        }
                        complete = (bool)confirm.Invoke(null, new object[] { controller, caster.Descriptor, visit });
                        if (!complete)
                        {
                            problems.Add(combined.name + " native level " + level + " is incomplete");
                            break;
                        }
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

                    expectedGrants.AddRange(levelGrants);
                    var facts = new JArray();
                    foreach (BlueprintFeatureBase feature in tracked)
                    {
                        Feature[] actual = caster.Descriptor.Progression.Features.Enumerable
                            .Where(fact => ReferenceEquals(fact.Blueprint, feature)).ToArray();
                        int rank = actual.Sum(fact => fact.Rank);
                        bool selection = feature is BlueprintFeatureSelection;
                        int contributions = expectedGrants.Count(grant => ReferenceEquals(grant, feature));
                        facts.Add(new JObject
                        {
                            ["guid"] = feature.AssetGuid, ["name"] = feature.name,
                            ["contributingEntries"] = contributions, ["factCount"] = actual.Length,
                            ["rank"] = rank, ["selection"] = selection,
                            ["nativeSources"] = new JArray(actual.Select(fact => fact.Source?.AssetGuid))
                        });
                        if ((!selection && (actual.Length != (contributions > 0 ? 1 : 0) || rank != contributions)) ||
                            (feature.AssetGuid == ConsumeSpells && !OneConsumeSpells(contributions, actual.Length, rank)))
                            problems.Add(combined.name + " level " + level + ": " + feature.name +
                                " has " + actual.Length + " facts/rank " + rank + " from " + contributions + " expected entries");
                    }
                    var chosenFacts = new JArray();
                    foreach (string id in selections.SelectMany(selection => selection["chosen"]).Values<string>()
                        .Where(value => value != null))
                    {
                        Feature[] selected = caster.Descriptor.Progression.Features.Enumerable
                            .Where(fact => fact.Blueprint.AssetGuid == id).ToArray();
                        chosenFacts.Add(new JObject { ["id"] = id, ["resultingCount"] = selected.Length,
                            ["nativeRanks"] = new JArray(selected.Select(fact => fact.Rank)),
                            ["nativeSources"] = new JArray(selected.Select(fact => fact.Source?.AssetGuid)) });
                        if (!ChoiceMatches(selected.Length, selected.Sum(fact => fact.Rank)))
                            problems.Add(combined.name + " did not grant exactly one rank of chosen feature " + id +
                                " at level " + level);
                    }
                    visit["appliedLevel"] = classData.Level;
                    visit["appliedArchetypes"] = new JArray(installed);
                    visit["added"] = new JArray(added.Select(feature => feature.AssetGuid));
                    visit["removed"] = new JArray(removed.Select(feature => feature.AssetGuid));
                    visit["constituentEntries"] = new JArray(constituentEntries.Select(entry => new JObject
                    {
                        ["source"] = entry.Source.AssetGuid,
                        ["added"] = new JArray(entry.Adds.Select(feature => feature.AssetGuid)),
                        ["removed"] = new JArray(entry.Removes.Select(feature => feature.AssetGuid))
                    }));
                    visit["facts"] = facts;
                    visit["chosenFacts"] = chosenFacts;
                    visit["naturalBooks"] = NaturalBooks(caster);
                }

                if (!complete || !SpawnTarget("combinedArcanistCastTarget", ownedUnits.Count, out UnitEntityData target))
                    continue;
                ownedUnits.Add(target);
                foreach (object step in ObserveCombinedCasting(caster, target, characterClass, key, row))
                    yield return step;
                foreach (object step in ObserveToggleRepair(caster, row)) yield return step;
            }

            if (!observedKeys.OrderBy(key => key, StringComparer.Ordinal).SequenceEqual(expectedKeys))
                problems.Add("loaded Brown-Fur combinations differ: " + string.Join(" | ", observedKeys));
        }

        /// <summary>
        /// The engine takes the marker away when its owner is downed and leaves the toggle lit. Showing any ability of that owner has to
        /// put the toggle out before the player relies on it. The marker is removed here directly, and the ability is an unrelated one.
        /// </summary>
        private IEnumerable<object> ObserveToggleRepair(UnitEntityData caster, JObject row)
        {
            const string magicMissile = "4ac47ddb9fa1eaf43a1b6809980cfbd2";
            intentRuntime.GetMethod("Clear", Any).Invoke(null, new[] { caster.Descriptor, blueprints });
            var toggle = (ActivatableAbility)intentRuntime.GetMethod("Find", Any).Invoke(null,
                new object[] { caster.Descriptor, ((BlueprintActivatableAbility[])B("ScoreActivatables"))[0] });
            var marker = ((BlueprintBuff[])B("ScoreBuffs"))[0];
            var spell = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(magicMissile);
            if (toggle == null || marker == null || spell == null) { problems.Add("the toggle repair fixture is unavailable"); yield break; }
            var shown = new AbilityData(spell, caster.Descriptor.Spellbooks.Single(book => book.Blueprint.Spontaneous));
            toggle.IsOn = true;
            yield return null;
            yield return null;
            var observed = new JObject { ["litWithMarker"] = toggle.IsOn && caster.Descriptor.HasFact(marker) };
            row["toggleRepair"] = observed;
            var anchor = shown.TargetAnchor;
            observed["litAfterShowing"] = toggle.IsOn;
            caster.Descriptor.RemoveFact(marker);
            observed["litWithoutMarker"] = toggle.IsOn && !caster.Descriptor.HasFact(marker);
            yield return null;
            yield return null;
            anchor = shown.TargetAnchor;
            observed["anchor"] = anchor.ToString();
            observed["litAfterRepair"] = toggle.IsOn;
            if (!(bool)observed["litWithMarker"] || !(bool)observed["litAfterShowing"] || !(bool)observed["litWithoutMarker"] || toggle.IsOn)
                problems.Add("a Powerful Change toggle without its marker: " + observed.ToString(Formatting.None));
            intentRuntime.GetMethod("Clear", Any).Invoke(null, new[] { caster.Descriptor, blueprints });
        }

        private bool VerifyCombinationProviders()
        {
            var expected = new[] { Cotw, FavoredClass };
            var loaded = (JArray)LoaderIdentity.Capture()["modEntries"];
            var receipt = new JArray();
            result["providerIdentity"] = receipt;
            bool matched = true;
            foreach (string id in expected)
            {
                JObject[] entries = loaded.OfType<JObject>().Where(value => (string)value["id"] == id).ToArray();
                JObject entry = entries.Length == 1 ? entries[0] : null;
                string version = (string)entry?["version"];
                string digest = (string)entry?["assembly"]?["sha256"];
                bool active = (bool?)entry?["active"] == true && (bool?)entry?["loaded"] == true &&
                    (bool?)entry?["enabled"] == true && (bool?)entry?["errorOnLoading"] == false;
                bool matches = ProviderMatches(id, version, digest, active);
                receipt.Add(new JObject { ["id"] = id, ["version"] = version, ["sha256"] = digest,
                    ["mvid"] = (string)entry?["assembly"]?["mvid"], ["activeAndLoaded"] = active,
                    ["matchingEntries"] = entries.Length, ["matchesPinnedProvider"] = matches });
                matched &= matches;
            }
            object fingerprint = C("Fingerprint");
            string ReadFingerprint(string property) => (string)fingerprint.GetType().GetProperty(property, Any)
                .GetValue(fingerprint, null);
            string settings = ReadFingerprint("SettingsSha256");
            string balance = ReadFingerprint("BalanceFixesSetting");
            result["cotwFingerprint"] = new JObject { ["settingsSha256"] = settings,
                ["balanceFixes"] = balance, ["contract"] = fingerprint.ToString() };
            if (!matched || string.IsNullOrEmpty(settings) || balance != bool.TrueString)
                problems.Add("The loaded Brown-Fur combination stack does not match the pinned balance-fixes profile");
            return matched && !string.IsNullOrEmpty(settings) && balance == bool.TrueString;
        }

        private void CompleteCombinationChoices(LevelUpController controller, MethodInfo fill, JObject visit)
        {
            var spellChoices = new JArray();
            visit["chosenSpells"] = spellChoices;
            for (int pass = 0; pass < 3 && !controller.State.IsComplete(); pass++)
            {
                // The established detached chargen filler handles requirements other than learned spells.
                visit["choicePreparation"] = (JObject)fill.Invoke(null, new object[] { controller, null });
                for (int choice = 0; choice < 48; choice++)
                    if (!ChooseCombinationSpell(controller, spellChoices)) break;
            }
            visit["spellAllowance"] = new JArray(controller.State.SpellSelections.Select(selection => new JObject
            {
                ["book"] = selection.Spellbook.AssetGuid, ["list"] = selection.SpellList.AssetGuid,
                ["extraMaxLevel"] = selection.ExtraMaxLevel,
                ["extra"] = new JArray((selection.ExtraSelected ?? Array.Empty<BlueprintAbility>()).Select(spell => spell?.AssetGuid)),
                ["normal"] = new JArray(selection.LevelCount.Select((slots, level) => slots == null ? null :
                    new JObject { ["level"] = level,
                        ["slots"] = new JArray(slots.SpellSelections.Select(spell => spell?.AssetGuid)) }).Where(row => row != null))
            }));
        }

        internal static bool ChooseCombinationSpell(LevelUpController controller, JArray choices)
        {
            foreach (var selection in controller.State.SpellSelections.ToArray())
            {
                Spellbook book = controller.Preview.GetSpellbook(selection.Spellbook);
                for (int level = selection.LevelCount.Length - 1; level >= 0; level--)
                {
                    BlueprintAbility[] normal = selection.LevelCount[level]?.SpellSelections ?? Array.Empty<BlueprintAbility>();
                    int index = Array.FindIndex(normal, value => value == null);
                    bool extra = false;
                    if (index < 0 && selection.ExtraSelected != null && level <= selection.ExtraMaxLevel &&
                        normal.Length < selection.ExtraSelected.Length)
                    {
                        index = Array.FindIndex(selection.ExtraSelected, normal.Length, value => value == null);
                        extra = index >= 0;
                    }
                    if (index < 0 || !selection.CanSpendSlot(level, index)) continue;
                    foreach (BlueprintAbility spell in selection.SpellList.GetSpells(level)
                        .Where(value => value != null && !book.IsKnown(value))
                        .OrderBy(value => SpellChoicePriority(value)).ThenBy(value => value.AssetGuid, StringComparer.Ordinal))
                    {
                        if (!controller.SelectSpell(selection.Spellbook, selection.SpellList, level, spell, index)) continue;
                        choices.Add(new JObject { ["spell"] = spell.AssetGuid, ["name"] = spell.name,
                            ["book"] = selection.Spellbook.AssetGuid, ["level"] = level, ["index"] = index,
                            ["allowance"] = extra ? "extra" : "normal" });
                        return true;
                    }
                }
            }
            return false;
        }

        private static JArray NaturalBooks(UnitEntityData caster)
        {
            return new JArray(caster.Descriptor.Spellbooks.Select(book => new JObject
            {
                ["id"] = book.Blueprint.AssetGuid, ["casterLevel"] = book.CasterLevel,
                ["known"] = new JArray(book.GetAllKnownSpells().OrderBy(value => value.Blueprint.AssetGuid)
                    .Select(value => new JObject { ["spell"] = value.Blueprint.AssetGuid, ["level"] = value.SpellLevel }))
            }));
        }

        private static int SpellChoicePriority(BlueprintAbility spell)
        {
            if (spell.AssetGuid == BullsStrengthSpell || spell.AssetGuid == EruptivePustulesSpell ||
                spell.AssetGuid == ReducePersonSpell ||
                spell.AssetGuid == "41ceee31b77741e99d3b0990bbe40a2a") return 0;
            return spell.School == SpellSchool.Transmutation ? 1 : 2;
        }

        private IEnumerable<object> ObserveCombinedCasting(UnitEntityData caster, UnitEntityData target,
            BlueprintCharacterClass characterClass, string key, JObject row)
        {
            Spellbook[] books = caster.Descriptor.Spellbooks.ToArray();
            var spontaneous = books.SingleOrDefault(book => book.Blueprint.Spontaneous);
            var preparation = books.SingleOrDefault(book => !book.Blueprint.Spontaneous);
            if (spontaneous == null || preparation == null)
            {
                problems.Add("The selected combination has no unique actual casting and preparation books");
                yield break;
            }
            bool standardBook = key == Specialist;
            string expectedSpontaneous = standardBook ?
                ((BlueprintSpellbook)C("CastingSpellbook")).AssetGuid : UnletteredCastingBook;
            string expectedPreparation = standardBook ?
                ((BlueprintSpellbook)C("MemorizationSpellbook")).AssetGuid : UnletteredPreparationBook;
            if (spontaneous.Blueprint.AssetGuid != expectedSpontaneous ||
                preparation.Blueprint.AssetGuid != expectedPreparation)
            {
                problems.Add("The actual book pair does not match the constituent casting contract");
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

            row["usesExactAcceptedCastingBook"] = standardBook;
            foreach (object step in ObserveCombinedPowerfulChange(caster, target, spontaneous, preparation, standardBook, row))
                yield return step;
            foreach (object step in ObserveCombinedShare(caster, target, spontaneous, preparation, row))
                yield return step;
        }

        private IEnumerable<object> ObserveCombinedPowerfulChange(UnitEntityData caster, UnitEntityData target,
            Spellbook casting, Spellbook preparation, bool canonical, JObject row)
        {
            // Ask the existing graph inventory to read the selected live book. This detached contract
            // is solely an inspection input. It is never published or used to grant cast eligibility.
            object selectedContract = Activator.CreateInstance(contract.GetType(), true);
            contract.GetType().GetProperty("CastingSpellbook", Any).SetValue(selectedContract, casting.Blueprint, null);
            Type inventoryType = product.GetType("KingmakerGunslinger.BrownFur.BrownFurTransmutationInventory", true);
            var inventory = JObject.FromObject(inventoryType.GetMethod("Observe", Any)
                .Invoke(null, new[] { selectedContract }));
            var transmutations = (JArray)inventory["records"];
            var carriers = transmutations.OfType<JObject>().Where(record =>
                record["spellLevels"].Values<int>().Any(level => level > 0 && level <= 4) &&
                record["abilityScoreBonuses"].HasValues).ToArray();
            row["powerfulChangeInventory"] = new JObject
            {
                ["castingBook"] = casting.Blueprint.AssetGuid,
                ["minSpellLevel"] = 1, ["maxSpellLevel"] = 4,
                ["rootTransmutations"] = (int)inventory["rootSpellCount"],
                ["checkedRowsAtSelectedLevels"] = transmutations.Count(record =>
                    record["spellLevels"].Values<int>().Any(level => level > 0 && level <= 4)),
                ["positiveBonusCarriers"] = new JArray(carriers.Select(record => new JObject
                {
                    ["spell"] = (string)record["canonicalSpellGuid"], ["name"] = (string)record["blueprintName"],
                    ["levels"] = record["spellLevels"].DeepClone(), ["parent"] = (string)record["parentGuid"],
                    ["carriers"] = record["abilityBonusCarrierFamilies"].DeepClone(), ["range"] = (string)record["range"]
                }))
            };
            string comparisonSpell = canonical ? BullsStrengthSpell : ReducePersonSpell;
            var candidate = carriers.Where(record => string.IsNullOrEmpty((string)record["parentGuid"]) &&
                    !record["variantGuids"].HasValues &&
                    (string)record["canonicalSpellGuid"] == comparisonSpell)
                .OrderBy(record => record["spellLevels"].Values<int>().Min())
                .ThenBy(record => (string)record["canonicalSpellGuid"], StringComparer.Ordinal)
                .Select(record => new
                {
                    Spell = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>((string)record["canonicalSpellGuid"]),
                    Level = record["spellLevels"].Values<int>().First(level => level > 0 && level <= 4)
                })
                .FirstOrDefault(choice => choice.Spell != null && (choice.Spell.CanTargetFriends || choice.Spell.CanTargetSelf));
            if (candidate == null)
            {
                problems.Add("The selected book lost its pinned direct Powerful Change comparison " + comparisonSpell);
                yield break;
            }

            BlueprintAbility spell = candidate.Spell;
            int spellLevel = candidate.Level;
            var cast = new JObject { ["book"] = casting.Blueprint.AssetGuid, ["spell"] = spell.AssetGuid,
                ["level"] = spellLevel, ["name"] = spell.name, ["knownBeforePreparation"] = casting.IsKnown(spell) };
            row["powerfulChange"] = cast;
            UnitEntityData recipient = spell.Range == AbilityRange.Personal || !spell.CanTargetFriends ? caster : target;
            PrepareCombinationSpell(caster, target, casting, preparation, spell, spellLevel);
            var ordinary = new JObject();
            cast["ordinary"] = ordinary;
            foreach (object step in RunCombinationSpell(caster, recipient, new AbilityData(spell, casting), spellLevel, ordinary))
                yield return step;

            StatType[] scores = { StatType.Strength, StatType.Dexterity, StatType.Constitution,
                StatType.Intelligence, StatType.Wisdom, StatType.Charisma };
            int score = Array.FindIndex(scores, value => (int)Modifiers(recipient, value, spell.AssetGuid)["value"] > 0);
            if (score < 0)
            {
                problems.Add("The ordinary comparison cast did not produce a positive ability-score modifier");
                yield break;
            }
            JObject normalModifier = Modifiers(recipient, scores[score], spell.AssetGuid);
            ordinary["modifier"] = normalModifier;
            cast["armedScore"] = scores[score].ToString();
            foreach (Buff buff in recipient.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(effect =>
                ReferenceEquals(effect.Context?.MaybeCaster, caster) &&
                ReferenceEquals(effect.Context?.SourceAbility, spell)).ToArray())
                buff.Remove();

            PrepareCombinationSpell(caster, target, casting, preparation, spell, spellLevel);
            var toggleBlueprint = ((BlueprintActivatableAbility[])B("ScoreActivatables"))[score];
            var toggle = caster.Descriptor.ActivatableAbilities.Enumerable
                .Single(value => ReferenceEquals(value.Blueprint, toggleBlueprint));
            toggle.IsOn = true;
            var armed = new JObject { ["toggleBeforeCommand"] = toggle.IsOn };
            cast["armed"] = armed;
            foreach (object step in RunCombinationSpell(caster, recipient, new AbilityData(spell, casting), spellLevel, armed))
                yield return step;
            JObject armedModifier = Modifiers(recipient, scores[score], spell.AssetGuid);
            armed["modifier"] = armedModifier;
            armed["toggleAfterCommand"] = toggle.IsOn;
            if (!(bool)armed["toggleBeforeCommand"] ||
                (int?)ordinary["reservoirBefore"] - (int?)ordinary["reservoirAfter"] != 0 ||
                (int?)armed["reservoirBefore"] - (int?)armed["reservoirAfter"] != (canonical ? 1 : 0) ||
                (int)ordinary["modifier"]["count"] != 1 || (int)armedModifier["count"] != 1 ||
                !PowerfulChangeMatches(canonical, spell.AssetGuid, scores[score].ToString(),
                    (int)normalModifier["value"], (int)armedModifier["value"],
                    (string)normalModifier["descriptor"], (string)armedModifier["descriptor"]) ||
                toggle.IsOn == canonical)
                problems.Add("Powerful Change did not match the current exact-spellbook effect and debit contract");
            toggle.IsOn = false;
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
            string armedAnchor = armed.TargetAnchor.ToString();
            row["shareTargeting"] = new JObject
            {
                ["spell"] = selected.Spell.name, ["spellId"] = selected.Spell.AssetGuid,
                ["spellLevel"] = selected.Level, ["registeredToggleOn"] = toggle.IsOn,
                ["unarmedAlly"] = baselineAlly, ["armedAlly"] = armedAlly,
                ["armedSelf"] = armedSelf, ["normalAnchor"] = normalAnchor,
                ["armedAnchor"] = armedAnchor,
                ["reservoirBefore"] = before, ["reservoirAfter"] = after
            };
            if (!ShareTargetingMatches(normalAnchor, armedAnchor, toggle.IsOn, baselineAlly, armedAlly,
                armedSelf, before == after))
            {
                problems.Add("The registered Share toggle did not admit the ally without a pre-command debit");
                toggle.IsOn = false;
                yield break;
            }

            var delivery = new JObject();
            row["shareDelivery"] = delivery;
            foreach (object step in RunCombinationSpell(caster, target, armed, selected.Level, delivery))
                yield return step;
            delivery["toggleAfterCommand"] = toggle.IsOn;
            Buff[] ReadEffects(UnitEntityData unit) => unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(buff =>
                ReferenceEquals(buff.Context?.MaybeCaster, caster) &&
                ReferenceEquals(buff.Context?.SourceAbility, selected.Spell)).ToArray();
            Buff[] effects = ReadEffects(target);
            Buff[] casterEffects = ReadEffects(caster);
            delivery["ownedEffects"] = new JArray(effects.Select(buff => buff.Blueprint.AssetGuid));
            delivery["casterEffects"] = new JArray(casterEffects.Select(buff => buff.Blueprint.AssetGuid));
            delivery["allyEffectCount"] = effects.Length;
            delivery["casterEffectCount"] = casterEffects.Length;
            if ((string)delivery["commandResult"] != "Success" ||
                (int?)delivery["reservoirBefore"] - (int?)delivery["reservoirAfter"] != 1 ||
                !ShareRecipientMatches(effects.Length, casterEffects.Length) || toggle.IsOn)
                problems.Add("The selected Share cast did not deliver one owned effect, debit one point and clear the toggle");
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
