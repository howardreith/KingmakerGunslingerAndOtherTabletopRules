using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Class.LevelUp;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        private const string RepeatNew = "GC Repeat New", RepeatPrior = "GC Repeat Prior";
        private const string DiscoveryId = "cd86c437488386f438dcc9ae727ea2a6";

        private static int RepeatCount(UnitEntityData unit, string id)
        {
            return unit.Descriptor.Progression.Features.Enumerable.Count(f => f.Blueprint.AssetGuid == id);
        }

        private static string RepeatPick(LevelUpController controller, string selection, string wanted,
            JObject row, string key, bool parameter = false)
        {
            var detail = new JObject { ["selection"] = selection, ["wanted"] = wanted };
            row[key] = detail;
            var state = controller.State.Selections.Single(s => !s.Selected &&
                (s.Selection as BlueprintScriptableObject)?.AssetGuid == selection);
            var items = state.Selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                .Where(i => i.Feature != null).ToArray();
            var legal = items.Where(i => state.Selection.CanSelect(controller.Preview, controller.State, state, i)).ToArray();
            detail["offered"] = new JArray(items.Select(i => i.Feature.name));
            detail["legal"] = new JArray(legal.Select(i => i.Feature.name));
            detail["legalIds"] = new JArray(legal.Select(i => i.Feature.AssetGuid));
            var choice = legal.FirstOrDefault(i => wanted != null ? i.Feature.AssetGuid == wanted :
                parameter ? i.Param?.WeaponCategory != null :
                !(i.Feature is BlueprintFeatureSelection) && !i.Feature.name.StartsWith("KMG_", StringComparison.Ordinal) &&
                i.Param?.Blueprint == null);
            if (choice == null) throw new InvalidOperationException("No legal choice for " + key);
            detail["selected"] = choice.Feature.AssetGuid;
            detail["name"] = choice.Feature.name;
            detail["parameter"] = choice.Param?.WeaponCategory?.ToString();
            detail["parameterId"] = choice.Param?.Blueprint?.AssetGuid;
            detail["accepted"] = controller.SelectFeature(state, choice);
            if (!(bool)detail["accepted"]) throw new InvalidOperationException("Selection refused for " + key);
            return choice.Feature.AssetGuid;
        }

        private static void RepeatFinish(LevelUpController c, JObject row)
        {
            var fill = new JObject();
            row["completion"] = fill;
            CompleteRespec(c, fill, null);
            row["complete"] = c.State.IsComplete();
            if (!(bool)row["complete"]) throw new InvalidOperationException("Unfinished mandatory level-up");
            c.Commit();
            row["committed"] = true;
        }

        private IEnumerator<object> GunChemistRepeatFire(string phase)
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var repeat = (BlueprintFeatureSelection)Member(set, "RepeatFire");
            var alternative = (BlueprintFeatureSelection)Member(set, "RepeatFireCombatFeat");
            var rapid = repeat.AllFeatures.Where(b => b != alternative).Select(b => b.AssetGuid).ToArray();
            var rows = new JObject { ["phase"] = phase, ["published"] = alchemist.Archetypes.Contains(archetype),
                ["rapidIds"] = new JArray(rapid), ["combatId"] = alternative.AssetGuid };
            Record["repeatFire"] = rows;
            bool enabled = phase != "off";
            Expect((bool)rows["published"] == enabled, "archetype publication");
            foreach (bool prior in new[] { false, true })
            {
                string name = prior ? RepeatPrior : RepeatNew;
                var row = new JObject();
                rows[prior ? "prior" : "new"] = row;
                if (phase == "setup")
                {
                    var fresh = PersistentWitness(Near(3f, prior ? 2f : 0f));
                    fresh.IsBrainActive = false;
                    var levels = new JArray();
                    row["levels"] = levels;
                    // Use the same native CharGen and committed early levels as the existing lifecycle control.
                    for (int level = 1; level <= 5; level++)
                    {
                        var evidence = new JObject();
                        levels.Add(evidence);
                        Pick[] picks = prior && level == 5 ? new[] { new Pick(BasicFeatSelection, RapidReloadSelection),
                            new Pick(RapidReloadSelection, RapidReloadPistolChoice) } : new Pick[0];
                        LevelWith(fresh, alchemist, level, picks, evidence, false, level == 1 ? archetype : null);
                        if (level == 1) fresh.Descriptor.Stats.Intelligence.BaseValue = 18;
                        Expect((int)evidence["classLevelAfter"] == level && (bool)evidence["nativeLevelUpComplete"] &&
                            evidence["picks"].All(x => (bool)x["offered"] && (bool)x["selected"]), "setup level " + level);
                    }
                    fresh.Descriptor.CustomName = name;
                    row["intake"] = DescribeChemist(fresh);
                    row["pistol"] = RepeatCount(fresh, RapidReloadPistolChoice);
                    Expect((int)row["intake"]["alchemistLevel"] == 5 && (int)row["pistol"] == (prior ? 1 : 0),
                        "invalid saved level-five witness");
                    continue;
                }
                var actor = NamedUnit(name);
                if (actor == null) throw new InvalidOperationException("Missing saved " + name);
                row["before"] = DescribeChemist(actor);
                row["rapidBefore"] = rapid.Sum(id => RepeatCount(actor, id));
                Expect((int)row["before"]["alchemistLevel"] == 5 && (bool)row["before"]["isGunChemist"] &&
                    (int)row["rapidBefore"] == (prior ? 1 : 0) && RepeatCount(actor, RapidReloadPistolChoice) == (prior ? 1 : 0),
                    "saved prior selection did not hydrate");
                var controller = LevelUpController.StartWithoutAssigningStaticInstance(actor.Descriptor, false, null, null,
                    LevelUpState.CharBuildMode.LevelUp);
                try
                {
                    if (!controller.SelectClass(alchemist, false)) throw new InvalidOperationException("Level 6 refused");
                    controller.ApplyClassMechanics();
                    row["open"] = new JArray(controller.State.Selections.Select(s => (s.Selection as BlueprintScriptableObject)?.name));
                    string choice = RepeatPick(controller, repeat.AssetGuid,
                        prior ? alternative.AssetGuid : RapidReloadPistolChoice, row, "mandatory");
                    row["obligatory"] = repeat.Obligatory;
                    Expect(repeat.Obligatory, "Repeat Fire is no longer a required choice");
                    var options = row["mandatory"]["legalIds"].Values<string>().ToArray();
                    Expect(options.Contains(alternative.AssetGuid) == prior && options.Contains(RapidReloadPistolChoice) != prior &&
                        options.Any(id => rapid.Contains(id)) && options.Distinct().Count() == options.Length,
                        "Repeat Fire holder prerequisite, duplicate kind or empty branch");
                    if (prior)
                    {
                        RepeatPick(controller, alternative.AssetGuid, WeaponFocusParametrized, row, "alternative");
                        choice = RepeatPick(controller, WeaponFocusParametrized, null, row, "parameter", true);
                    }
                    string discovery = RepeatPick(controller, DiscoveryId, null, row, "discovery");
                    row["beforeChoice"] = RepeatCount(actor, choice);
                    row["beforeDiscovery"] = RepeatCount(actor, discovery);
                    RepeatFinish(controller, row);
                    row["after"] = DescribeChemist(actor);
                    row["choiceCount"] = RepeatCount(actor, choice);
                    row["discoveryCount"] = RepeatCount(actor, discovery);
                    row["rapidAfter"] = rapid.Sum(id => RepeatCount(actor, id));
                    if (prior)
                    {
                        row["actualParam"] = actor.Descriptor.Progression.Features.Enumerable
                            .Single(f => f.Blueprint.AssetGuid == choice).Param?.WeaponCategory?.ToString();
                        Expect((string)row["actualParam"] != null && (string)row["actualParam"] == (string)row["parameter"]["parameter"],
                            "combat feat parameter changed at commitment");
                    }
                    Expect((int)row["after"]["alchemistLevel"] == 6 && (bool)row["after"]["isGunChemist"] &&
                        (int)row["beforeChoice"] == 0 && (int)row["beforeDiscovery"] == 0 &&
                        (int)row["choiceCount"] == 1 && (int)row["discoveryCount"] == 1 &&
                        (int)row["rapidAfter"] == 1 && RepeatCount(actor, RapidReloadPistolChoice) == 1,
                        "actual level six missing or duplicated a chosen feature");
                }
                finally { if (row["committed"] == null) controller.Cancel(); }
            }
            if (phase != "setup")
            {
                var other = SpawnFriendly("OrdinarySix", Near(-2f, 2f));
                try
                {
                    Level(other, alchemist, null, 5);
                    var converted = new HashSet<BlueprintFeature>(((IDictionary)Member(set, "ConversionFeatures")).Values.Cast<BlueprintFeature>());
                    var preview = OfferedAtNextLevel(other, alchemist, converted);
                    rows["ordinary"] = preview;
                    var open = (JObject)preview["selections"];
                    Expect(!open.Properties().Any(p => p.Name.StartsWith(repeat.name)) &&
                        open.Properties().Any(p => p.Name.StartsWith("DiscoverySelection") && p.Value["selectableIds"].Any()),
                        "unrelated character lost discovery or gained Repeat Fire");
                    var basic = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(BasicFeatSelection);
                    // A fresh general feat chooser has no access to the class-only benefit in either state.
                    var control = SpawnFriendly("OrdinaryFive", Near(-3f, 3f));
                    try
                    {
                        Level(control, alchemist, null, 4);
                        var feat = OfferedAtNextLevel(control, alchemist, converted);
                        rows["ordinaryFeat"] = feat;
                        var catalog = ((JObject)feat["selections"]).Properties()
                            .Single(p => p.Name.StartsWith(basic.name + "#", StringComparison.Ordinal))
                            .Value["offeredIds"].Values<string>().ToArray();
                        Expect(catalog.Count(id => id == RapidReloadSelection) == (enabled ? 1 : 0) &&
                            !catalog.Contains(repeat.AssetGuid) && !catalog.Contains(alternative.AssetGuid) &&
                            !catalog.Any(id => rapid.Contains(id)), "ordinary level-five feat publication");
                    }
                    finally { RemoveWitness(control); }
                    var publicRapid = basic.AllFeatures.Count(f => f.AssetGuid == RapidReloadSelection);
                    rows["publicRapid"] = publicRapid;
                    Expect(publicRapid == (enabled ? 1 : 0) && !basic.AllFeatures.Contains(repeat) &&
                        !basic.AllFeatures.Contains(alternative), "mandatory selector leaked into unrelated feat catalog");
                    if (!enabled)
                        Expect(!open.Properties().SelectMany(p => p.Value["offeredIds"].Values<string>()).Any(id =>
                            converted.Any(f => f.AssetGuid == id) || id == repeat.AssetGuid || rapid.Contains(id)),
                            "disabled choices offered to an unrelated Alchemist");
                }
                finally { RemoveWitness(other); }
            }
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.2);
        }
    }
}
