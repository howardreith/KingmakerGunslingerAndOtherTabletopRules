using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private const string PositivePermission = "8c769102f3996684fb6e09a2c4e7e5b9";
        private const string NegativeChannel = "3adb2c906e031ee41a01bfc1d5fb7eea";
        private const string ClericChannelSelection = "d332c1748445e8f4f9e92763123e31bd";
        private const string ChannelMarker = "93f062bc0bf70e84ebae436e325e30e8";

        private IEnumerable<object> FinalSources()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            result["acquisition"] = rows;
            var clericClass = Blueprint<BlueprintCharacterClass>(ClericClass);
            var fighterClass = Blueprint<BlueprintCharacterClass>(FighterClass);
            SourceExpectation ordinary = ExpectedSources.Single(s => s.Kind == "Paladin");
            var paladinClass = Blueprint<BlueprintCharacterClass>(ordinary.ClassGuid);
            var casters = new Dictionary<string, UnitEntityData>();
            UnitEntityData cleric = FinalCaster("PositiveCleric", Alignment.TrueNeutral);
            FinalLevel(cleric, clericClass, 2, channel: true);
            UnitEntityData matched = FinalCaster("MatchedPositiveCleric", Alignment.TrueNeutral);
            FinalLevel(matched, clericClass, 2, channel: true);
            var acquisitionPool = Blueprint<BlueprintAbilityResource>(ChannelResource);
            foreach (var candidate in new[] { cleric, matched })
            {
                candidate.Descriptor.Resources.Restore(acquisitionPool);
                candidate.Descriptor.Resources.Spend(acquisitionPool, 1);
            }
            JObject learned = FinalLevel(cleric, clericClass, 1, learn: true);
            JObject control = FinalLevel(matched, clericClass, 1, expectSelectable: true);
            rows["positiveCleric"] = learned;
            rows["matchedPositiveCleric"] = control;
            if ((int)learned["clericPoolBefore"] <= 0 || (int)learned["clericPoolBefore"] >= (int)learned["clericMaximumBefore"] ||
                new[] { "clericPoolBefore", "clericPoolAfter", "clericMaximumBefore", "clericMaximumAfter" }
                    .Any(key => !JToken.DeepEquals(learned[key], control[key])) || control["directGrants"].Count() != 0)
                problems.Add("learning Turn Undead did not preserve the partly spent pool relative to the matched native level-up");
            casters.Add("Cleric", cleric);

            UnitEntityData negative = FinalCaster("NegativeCleric", Alignment.NeutralEvil);
            FinalLevel(negative, clericClass, 2, channel: false);
            rows["negativeCleric"] = FinalLevel(negative, clericClass, 1);
            UnitEntityData permission = FinalCaster("PermissionOnly", Alignment.TrueNeutral);
            Level(permission, fighterClass, 2);
            rows["nonChannel"] = FinalLevel(permission, fighterClass, 1, inspectOnly: true);
            permission.Descriptor.AddFact(Blueprint<BlueprintUnitFact>(PositivePermission));
            permission.Descriptor.AddFact(Blueprint<BlueprintUnitFact>(ChannelMarker));
            rows["permissionOnly"] = FinalLevel(permission, fighterClass, 1);

            foreach (SourceExpectation source in ExpectedSources.Where(s => s.Kind != "Cleric"))
            {
                var characterClass = Blueprint<BlueprintCharacterClass>(source.ClassGuid);
                UnitEntityData caster = FinalCaster(source.Kind, source.LawfulGood ? Alignment.LawfulGood : Alignment.TrueNeutral);
                int grantLevel = source.Kind == "Empyreal" ? 9 : 4;
                BlueprintArchetype archetype = source.Kind == "Hospitaler" ? Blueprint<BlueprintArchetype>("fcdb27e1a6cef834ea1d7fab7c6e2b61") :
                    source.Kind == "Empyreal" ? Blueprint<BlueprintArchetype>("aa00d945f7cf6c34c909a29a25f2df38") : null;
                int preGrantLevel = grantLevel == 9 ? 7 : 3;
                int featLevel = grantLevel == 9 ? 11 : 5;
                FinalLevel(caster, characterClass, preGrantLevel - 1, archetype: archetype);
                rows[source.Kind + "Before"] = FinalLevel(caster, characterClass, 1, inspectOnly: true);
                if (source.Kind == "Empyreal")
                {
                    FinalLevel(caster, characterClass, 2);
                    rows["EmpyrealChannelGrant"] = FinalLevel(caster, characterClass, 1,
                        progressionGrant: Blueprint<BlueprintFeature>(source.Feature));
                    Level(caster, characterClass, 1);
                }
                else FinalLevel(caster, characterClass, featLevel - preGrantLevel);
                rows[source.Kind] = FinalLevel(caster, characterClass, 1, learn: true);
                casters.Add(source.Kind, caster);
            }

            // The positive cleric's paladin progression adds a second real source to the same feat.
            cleric.Descriptor.Alignment.Set(Alignment.LawfulGood);
            FinalLevel(cleric, paladinClass, 4);
            var casts = new JObject();
            result["casts"] = casts;
            yield return null;
            UnitEntityData first = SpawnNative(Skeleton, "firstSaveControl", Spot(2.5f, -1f));
            UnitEntityData second = SpawnNative(Skeleton, "secondSaveControl", Spot(2.5f, 1f));
            first.Stats.SaveWill.BaseValue = 100;
            second.Stats.SaveWill.BaseValue = 100;
            foreach (UnitEntityData target in new[] { first, second }) target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            foreach (SourceExpectation source in ExpectedSources)
                foreach (object step in FinalSourceCast(casters[source.Kind], source, new[] { first, second }, casts, source.Kind))
                    yield return step;

            foreach (object step in Settle(6.5, 20f, () => true)) yield return step;
            foreach (object step in FinalSourceCast(cleric, ordinary, new[] { first, second }, casts, "ClericPaladin"))
                yield return step;
            foreach (object step in Settle(6.5, 20f, () => true)) yield return step;

            var clericPool = Blueprint<BlueprintAbilityResource>(ChannelResource);
            var paladinPool = Blueprint<BlueprintAbilityResource>(ordinary.Resource);
            cleric.Descriptor.Resources.Spend(clericPool, cleric.Descriptor.Resources.GetResourceAmount(clericPool));
            var exhausted = new AbilityData(Direct("Cleric"), cleric.Descriptor);
            var alternate = ActionData(cleric, ordinary.Kind);
            result["exhaustion"] = new JObject
            {
                ["clericPool"] = cleric.Descriptor.Resources.GetResourceAmount(clericPool),
                ["paladinPool"] = cleric.Descriptor.Resources.GetResourceAmount(paladinPool),
                ["clericAvailable"] = exhausted.IsAvailableForCast,
                ["paladinAvailable"] = alternate != null && alternate.IsAvailableForCast
            };
            if (exhausted.IsAvailableForCast || alternate == null || !alternate.IsAvailableForCast)
                problems.Add("multiclass exhaustion did not leave only the independently funded paladin route available");

            // The disposable plain paladin still has a pool but falls outside the native alignment requirement.
            UnitEntityData paladin = casters[ordinary.Kind];
            var alignedAction = ActionData(paladin, ordinary.Kind);
            int remaining = paladin.Descriptor.Resources.GetResourceAmount(paladinPool);
            var controllable = Game.Instance.Player.ControllableCharacters;
            bool added = !controllable.Contains(paladin);
            if (added) controllable.Add(paladin);
            bool hadAlignedCast;
            bool allowedOutsideAlignment;
            try
            {
                hadAlignedCast = alignedAction != null && alignedAction.IsAvailableForCast;
                paladin.Descriptor.Alignment.Set(Alignment.NeutralGood);
                allowedOutsideAlignment = alignedAction != null && alignedAction.IsAvailableForCast;
            }
            finally { if (added) controllable.Remove(paladin); }
            result["paladinRestriction"] = new JObject
            {
                ["uses"] = remaining, ["alignment"] = paladin.Descriptor.Alignment.Value.ToString(),
                ["availableBeforeAlignmentLoss"] = hadAlignedCast, ["availableAfterAlignmentLoss"] = allowedOutsideAlignment
            };
            if (remaining < ordinary.Cost || !hadAlignedCast || allowedOutsideAlignment)
                problems.Add("paladin restriction was not observed with enough lay on hands uses");

            bool allSaved = casts.Properties().Any(cast => cast.Value["saves"].Count() == 2 &&
                cast.Value["saves"].All(saves => saves.Count() == 1 && (bool)saves[0]["passed"]));
            result["allTargetsSavedOnValidCast"] = allSaved;
            if (!allSaved) problems.Add("no valid two-target cast observed both genuine Will saves succeeding");
            first.Destroy();
            second.Destroy();
            foreach (object step in Settle(0, 12, () => first.Destroyed && second.Destroyed)) yield return step;
            var undead = Blueprint<BlueprintUnitFact>(UndeadType);
            bool empty = !GameHelper.GetTargetsAround(cleric.EyePosition, 30.Feet(), true, false)
                .Any(unit => unit.Descriptor.HasFact(undead));
            result["emptyBurstConfirmed"] = empty;
            if (!empty) problems.Add("the standalone empty burst was not actually empty of undead");
            else foreach (object step in FinalSourceCast(cleric, ordinary, new UnitEntityData[0], casts, "emptyBurst"))
                yield return step;
        }

        private IEnumerable<object> FinalWizard()
        {
            const string wizardClass = "ba34257984f4c41408ce1dc2004e342e";
            var wizard = Blueprint<BlueprintCharacterClass>(wizardClass);
            var wizardPower = Blueprint<BlueprintAbility>("71b8898b1d26d654b9a3eeac87e3e2f8");
            var necromancy = Blueprint<BlueprintFeature>("927707dce06627d4f880c90b5575125f");
            var wizardPool = Blueprint<BlueprintAbilityResource>("16394ff73175b5745957750040a2c99e");
            var clericPool = Blueprint<BlueprintAbilityResource>(ChannelResource);
            var caster = FinalCaster("Necromancer", Alignment.TrueNeutral);
            Game.Instance.IsPaused = true;
            SilenceArea();
            caster.Stats.Intelligence.BaseValue = 18;
            Level(caster, wizard, 2);
            // This fixture supplies the school's exact native feature. It proves separate consumers and pools.
            if (!caster.Descriptor.HasFact(necromancy)) caster.Descriptor.AddFact(necromancy);
            var rows = new JObject();
            result["wizard"] = rows;
            rows["pureWizardSelection"] = FinalLevel(caster, wizard, 1, inspectOnly: true);
            var target = SpawnNative(Skeleton, "wizardControl", Spot(2, 1));
            target.Stats.SaveWill.BaseValue = 100;
            var power = caster.Descriptor.Abilities.GetAbility(wizardPower);
            if (power == null) { problems.Add("native necromancer feature granted no native Turn Undead"); yield break; }
            var data = new AbilityData(power);
            rows["wizardBeforeMulticlass"] = data.Blueprint.AssetGuid;
            rows["wizardPreviewBefore"] = data.CalculateParams().DC;
            rows["wizardPoolBefore"] = caster.Descriptor.Resources.GetResourceAmount(wizardPool);
            if (!data.IsAvailableForCast) { problems.Add("native wizard Turn is unavailable"); yield break; }
            turnSource = wizardPower.AssetGuid;
            int seq = Seq;
            var native = new UnitUseAbility(data, new TargetWrapper(caster));
            caster.Commands.Run(native);
            foreach (object step in WaitFor(new ProbeCastResult { Command = native })) yield return step;
            rows["nativeSaves"] = Saves(target, seq);
            rows["wizardPoolAfterNative"] = caster.Descriptor.Resources.GetResourceAmount(wizardPool);
            if (Saves(target, seq).Count != 1 || (int)rows["wizardPoolBefore"] - (int)rows["wizardPoolAfterNative"] != 1 ||
                native.Result.ToString() != "Success") problems.Add("native wizard cast did not retain its save and one-use payment");
            foreach (object step in Settle(6.5, 20, () => true)) yield return step;

            Level(caster, Blueprint<BlueprintCharacterClass>(ClericClass), 3);
            if (!caster.Descriptor.HasFact(Blueprint<BlueprintFeature>(ChannelPositive)))
                caster.Descriptor.AddFact(Blueprint<BlueprintFeature>(ChannelPositive));
            caster.Descriptor.AddFact(Feat);
            rows["sameWizardFactAfterFeat"] = ReferenceEquals(power, caster.Descriptor.Abilities.GetAbility(wizardPower));
            rows["wizardPoolBeforeCleric"] = caster.Descriptor.Resources.GetResourceAmount(wizardPool);
            var source = ExpectedSources.Single(s => s.Kind == "Cleric");
            foreach (object step in FinalSourceCast(caster, source, new[] { target }, rows, "clericCast")) yield return step;
            rows["wizardPoolAfterCleric"] = caster.Descriptor.Resources.GetResourceAmount(wizardPool);
            rows["clericPool"] = caster.Descriptor.Resources.GetResourceAmount(clericPool);
            if (!(bool)rows["sameWizardFactAfterFeat"] || (int)rows["wizardPoolAfterCleric"] != (int)rows["wizardPoolBeforeCleric"])
                problems.Add("a cleric Turn affected the wizard's action or resource pool");
        }

        private UnitEntityData FinalCaster(string label, Alignment alignment)
        {
            UnitEntityData unit = SpawnFriendly(label, origin);
            unit.Descriptor.Alignment.Set(alignment);
            unit.Stats.Charisma.BaseValue = 16;
            unit.Stats.Wisdom.BaseValue = 20;
            return unit;
        }

        private JObject FinalLevel(UnitEntityData unit, BlueprintCharacterClass characterClass, int count,
            BlueprintArchetype archetype = null, bool? channel = null, bool learn = false, bool inspectOnly = false, bool expectSelectable = false, BlueprintFeature progressionGrant = null)
        {
            JObject row = null;
            for (int level = 0; level < count; level++)
            {
                var mode = unit.Descriptor.Progression.CharacterLevel == 0
                    ? LevelUpState.CharBuildMode.CharGen : LevelUpState.CharBuildMode.LevelUp;
                LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null, mode);
                try
                {
                    if (!controller.SelectClass(characterClass, false) ||
                        (archetype != null && level == 0 && !controller.AddArchetype(archetype)))
                        throw new InvalidOperationException("could not prepare level-up for " + unit.Blueprint.name);
                    controller.ApplyClassMechanics();
                    if (channel.HasValue && level == 0)
                        SelectClericChannel(controller, channel.Value);

                    string progressionSelection = progressionGrant == null ? null : SelectProgressionGrant(controller, progressionGrant);
                    FeatureSelectionState selection = controller.State.Selections.FirstOrDefault(s => !s.Selected &&
                        (s.Selection as BlueprintScriptableObject)?.AssetGuid == BasicFeatSelection);
                    var items = selection == null ? new IFeatureSelectionItem[0] : selection.Selection
                        .ExtractSelectionItems(controller.Unit, controller.Preview).Where(i => i != null && i.Feature == Feat).ToArray();
                    bool selectable = items.Length == 1 && selection.Selection.CanSelect(controller.Preview, controller.State, selection, items[0]);
                    bool selected = learn && selectable && controller.SelectFeature(selection, items[0]);
                    bool matchedFeat = false;
                    if (expectSelectable && selection != null)
                    {
                        var toughness = Blueprint<BlueprintFeature>("d09b20029e9abfe4480b356c92095623");
                        var matchedItem = selection.Selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                            .SingleOrDefault(item => item != null && item.Feature == toughness);
                        matchedFeat = matchedItem != null && selection.Selection.CanSelect(controller.Preview, controller.State, selection, matchedItem) &&
                            controller.SelectFeature(selection, matchedItem);
                        if (!matchedFeat) problems.Add("the matched native level-up could not select Toughness");
                    }
                    if ((learn || inspectOnly || count == 1 && progressionGrant == null) && (selection == null || selectable != (learn || expectSelectable) || learn && !selected))
                        problems.Add(unit.Blueprint.name + ": unexpected Turn Undead result in general feat selection at level " +
                            (unit.Descriptor.Progression.CharacterLevel + 1));
                    var resource = Blueprint<BlueprintAbilityResource>(ChannelResource);
                    int before = unit.Descriptor.Resources.GetResourceAmount(resource);
                    int maximumBefore = resource.GetMaxAmount(unit.Descriptor);
                    if (!inspectOnly)
                        typeof(LevelUpController).GetMethod("ApplyLevelup", Any).Invoke(controller, new object[] { unit.Descriptor });
                    row = new JObject
                    {
                        ["class"] = characterClass.AssetGuid, ["classLevel"] = unit.Descriptor.Progression.GetClassLevel(characterClass),
                        ["generalSelection"] = selection != null, ["featItems"] = items.Length, ["selectable"] = selectable,
                        ["selected"] = selected, ["matchedToughnessSelected"] = matchedFeat, ["hasFeat"] = unit.Descriptor.HasFact(Feat),
                        ["alignment"] = unit.Descriptor.Alignment.Value.ToString(),
                        ["sources"] = Strings(ExpectedSources.Where(s => unit.Descriptor.HasFact(Blueprint<BlueprintFeature>(s.Feature))).Select(s => s.Kind)),
                        ["directGrants"] = Strings(ExpectedSources.Where(s => unit.Descriptor.Abilities.GetAbility(Direct(s.Kind)) != null).Select(s => s.Kind)),
                        ["clericPoolBefore"] = before,
                        ["clericPoolAfter"] = unit.Descriptor.Resources.GetResourceAmount(resource),
                        ["clericMaximumBefore"] = maximumBefore,
                        ["clericMaximumAfter"] = resource.GetMaxAmount(unit.Descriptor),
                        ["positivePermission"] = unit.Descriptor.HasFact(Blueprint<BlueprintUnitFact>(PositivePermission)),
                        ["channelMarker"] = unit.Descriptor.HasFact(Blueprint<BlueprintUnitFact>(ChannelMarker)),
                        ["negativeChannel"] = unit.Descriptor.HasFact(Blueprint<BlueprintFeature>(NegativeChannel))
                    };
                    if (progressionGrant != null)
                    {
                        row["progressionGrant"] = progressionGrant.AssetGuid;
                        row["progressionSelection"] = progressionSelection;
                        row["progressionFactPresent"] = unit.Descriptor.HasFact(progressionGrant);
                        if (!(bool)row["progressionFactPresent"])
                            problems.Add("the native progression did not grant " + progressionGrant.name);
                    }
                    if (learn && (!unit.Descriptor.HasFact(Feat) || row["directGrants"].Count() != 1))
                        problems.Add(unit.Blueprint.name + ": applying the selected feat did not create exactly one source action");
                }
                finally { controller.Cancel(); }
            }
            return row;
        }

        private static string SelectProgressionGrant(LevelUpController controller, BlueprintFeature feature)
        {
            if (controller.Preview.Progression.Features.HasFact(feature)) return "automatic";
            // CotW bloodline mutations give the standard Empyreal channel as an explicit choice at this level.
            foreach (var state in controller.State.Selections.Where(state => !state.Selected).ToArray())
            {
                var choice = state.Selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                    .SingleOrDefault(item => item != null && item.Feature == feature);
                if (choice != null && state.Selection.CanSelect(controller.Preview, controller.State, state, choice) &&
                    controller.SelectFeature(state, choice))
                    return ((BlueprintScriptableObject)state.Selection).AssetGuid;
            }
            return null;
        }

        private static void SelectClericChannel(LevelUpController controller, bool positive)
        {
            // The general feat under test is selected later. Choose a native deity and channel at level 1.
            foreach (FeatureSelectionState state in controller.State.Selections.ToArray())
            {
                if (state.Selected || !(state.Selection is BlueprintScriptableObject selection) ||
                    selection.name.IndexOf("Deity", StringComparison.OrdinalIgnoreCase) < 0) continue;
                IFeatureSelectionItem deity = state.Selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                    .Where(i => i != null && i.Feature != null && state.Selection.CanSelect(controller.Preview, controller.State, state, i))
                    .OrderBy(i => i.Feature.name.IndexOf("Pharasma", StringComparison.OrdinalIgnoreCase) >= 0 ? 0 : 1)
                    .ThenBy(i => i.Feature.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
                if (deity != null) controller.SelectFeature(state, deity);
            }
            foreach (FeatureSelectionState state in controller.State.Selections.ToArray())
            {
                if (state.Selected || (state.Selection as BlueprintScriptableObject)?.AssetGuid != ClericChannelSelection) continue;
                IFeatureSelectionItem choice = state.Selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                    .FirstOrDefault(i => i?.Feature?.AssetGuid == (positive ? ChannelPositive : NegativeChannel));
                if (choice == null) continue;
                if (state.Selection.CanSelect(controller.Preview, controller.State, state, choice) && controller.SelectFeature(state, choice)) return;
            }
            throw new InvalidOperationException("the native level-up controller offered no selectable " + (positive ? "positive" : "negative") + " channel");
        }

        private AbilityData ActionData(UnitEntityData caster, string kind)
        {
            var variant = (BlueprintAbility)Member(SourceOf(kind), "MenuChild");
            BlueprintAbility parent = variant.Parent;
            if (parent != null)
            {
                Ability wrapper = caster.Descriptor.Abilities.GetAbility(parent);
                return wrapper == null ? null : new AbilityData(new AbilityData(wrapper), variant);
            }
            Ability direct = caster.Descriptor.Abilities.GetAbility(Direct(kind));
            return direct == null ? null : new AbilityData(direct);
        }

        private IEnumerable<object> FinalSourceCast(UnitEntityData caster, SourceExpectation source,
            UnitEntityData[] targets, JObject rows, string label)
        {
            AbilityData action = ActionData(caster, source.Kind);
            if (action == null || !action.IsAvailableForCast)
            {
                problems.Add(label + ": no available granted Turn action");
                yield break;
            }
            var pools = ExpectedSources.ToDictionary(s => s.Kind, s => Blueprint<BlueprintAbilityResource>(s.Resource));
            var before = new JObject(pools.Select(p => new JProperty(p.Key, caster.Descriptor.Resources.GetResourceAmount(p.Value))));
            int level = caster.Descriptor.Progression.GetClassLevel(Blueprint<BlueprintCharacterClass>(source.ClassGuid));
            int stat = source.Stat == StatType.Wisdom ? caster.Stats.Wisdom.Bonus : caster.Stats.Charisma.Bonus;
            int dc = 10 + level / 2 + stat;
            int seq = Seq;
            turnSource = action.Blueprint.AssetGuid;
            var command = new UnitUseAbility(action, new TargetWrapper(caster));
            caster.Commands.Run(command);
            foreach (object step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
            var after = new JObject(pools.Select(p => new JProperty(p.Key, caster.Descriptor.Resources.GetResourceAmount(p.Value))));
            var saves = new JArray(targets.Select(target => (object)Saves(target, seq)).ToArray());
            rows[label] = new JObject
            {
                ["action"] = turnSource, ["sourceLevel"] = level, ["abilityStat"] = source.Stat.ToString(),
                ["statBonus"] = stat, ["expectedDc"] = dc, ["commandResult"] = command.Result.ToString(),
                ["finished"] = command.IsFinished, ["ignoreCooldown"] = command.IsIgnoreCooldown,
                ["resourceBefore"] = before, ["resourceAfter"] = after, ["saves"] = saves
            };
            foreach (string kind in pools.Keys)
                if ((int)before[kind] - (int)after[kind] != (kind == source.Kind ? source.Cost : 0))
                    problems.Add(label + ": unexpected resource change in " + kind);
            foreach (UnitEntityData target in targets)
            {
                Judge(label, target, true, seq, dc);
                Buff effect = FleeingOn(target);
                if (effect != null) target.Descriptor.Buffs.RemoveFact(effect);
            }
            if (!command.IsFinished || command.IsIgnoreCooldown || command.Result.ToString() != "Success")
                problems.Add(label + ": native command completion with normal cooldown was not observed");
        }

        private IEnumerable<object> FinalCensus()
        {
            var product = ProductProbes.Entry().Assembly;
            Type policy = product.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadClassificationPolicy", true);
            Type input = product.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadUnitRecord", true);
            var classify = policy.GetMethod("Classify", Any);
            var markerGuids = new HashSet<string>((IEnumerable<string>)policy.GetProperty("IntelligentFactGuids", Any).GetValue(null, null));
            var identities = new JArray();
            result["identities"] = identities;
            foreach (BlueprintUnit unit in ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintUnit>()
                .OrderBy(u => u.AssetGuid, StringComparer.Ordinal))
            {
                var facts = new HashSet<BlueprintUnitFact>();
                CollectUnitFacts(unit, facts);
                if (!facts.Any(f => f.AssetGuid == UndeadType)) continue;
                string[] markers = facts.Select(f => f.AssetGuid).Where(markerGuids.Contains).OrderBy(g => g, StringComparer.Ordinal).ToArray();
                object record = Activator.CreateInstance(input, Any, null, new object[] { unit.AssetGuid, unit.Type?.AssetGuid, markers }, null);
                object decision = classify.Invoke(null, new[] { record });
                identities.Add(new JObject
                {
                    ["guid"] = unit.AssetGuid, ["name"] = unit.name, ["type"] = unit.Type?.AssetGuid,
                    ["typeName"] = unit.Type?.name, ["brain"] = unit.Brain?.name,
                    ["markers"] = Strings(markers), ["mind"] = Member(decision, "Mind").ToString(),
                    ["rule"] = (string)Member(decision, "Rule"), ["ownerReview"] = (bool)Member(decision, "OwnerReview")
                });
            }
            if (identities.Count == 0 || !identities.Any(r => (string)r["guid"] == Skeleton) ||
                !identities.Any(r => (string)r["guid"] == ZombieLord))
                problems.Add("installed blueprint census missed established undead controls");
            yield break;
        }

        private static void CollectUnitFacts(BlueprintUnit unit, HashSet<BlueprintUnitFact> facts)
        {
            var added = new Stack<BlueprintUnitFact>();
            void Include(IEnumerable<BlueprintUnitFact> source)
            {
                if (source != null) foreach (BlueprintUnitFact fact in source) added.Push(fact);
            }

            Include(unit.AddFacts);
            Include(unit.Race?.Features);
            var removed = new HashSet<BlueprintUnitFact>();
            foreach (BlueprintUnitTemplate template in unit.AdditionalTemplates ?? new BlueprintUnitTemplate[0])
            {
                if (template == null) continue;
                Include(template.AddFacts);
                if (template.RemoveFacts != null) removed.UnionWith(template.RemoveFacts);
            }
            var unitAndTemplates = new BlueprintScriptableObject[] { unit }.Concat(
                (unit.AdditionalTemplates ?? new BlueprintUnitTemplate[0]).Where(template => template != null));
            void IncludeClassFacts(BlueprintScriptableObject blueprint)
            {
                foreach (AddClassLevels classLevels in blueprint.GetComponents<AddClassLevels>())
                {
                    if (classLevels.DoNotApplyAutomatically || classLevels.CharacterClass == null) continue;
                    int levels = classLevels.Levels;
                    var archetypes = classLevels.Archetypes ?? new BlueprintArchetype[0];
                    var excluded = new HashSet<BlueprintFeatureBase>(archetypes.Where(a => a != null)
                        .SelectMany(a => a.RemoveFeatures ?? new LevelEntry[0]).Where(e => e.Level <= levels).SelectMany(e => e.Features));
                    Include(classLevels.CharacterClass.Progression?.LevelEntries.Where(e => e.Level <= levels)
                        .SelectMany(e => e.Features).Where(f => !excluded.Contains(f)));
                    Include(archetypes.Where(a => a != null).SelectMany(a => a.AddFeatures ?? new LevelEntry[0])
                        .Where(e => e.Level <= levels).SelectMany(e => e.Features));
                    Include((classLevels.Selections ?? new SelectionEntry[0]).Where(entry => entry != null && entry.Features != null)
                        .SelectMany(entry => entry.Features));
                }
            }

            foreach (BlueprintScriptableObject blueprint in unitAndTemplates) IncludeClassFacts(blueprint);
            while (added.Count > 0)
            {
                BlueprintUnitFact fact = added.Pop();
                if (fact == null || removed.Contains(fact) || !facts.Add(fact)) continue;
                IncludeClassFacts(fact);
                foreach (var grant in fact.ComponentsArray.OfType<Kingmaker.UnitLogic.FactLogic.AddFacts>())
                    Include(grant.Facts);
            }
        }
    }
}
