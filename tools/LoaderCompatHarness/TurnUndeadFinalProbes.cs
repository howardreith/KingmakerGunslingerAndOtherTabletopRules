using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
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
            rows["positiveCleric"] = FinalLevel(cleric, clericClass, 1, learn: true);
            if ((int)rows["positiveCleric"]["clericPoolBefore"] != (int)rows["positiveCleric"]["clericPoolAfter"])
                problems.Add("learning Turn Undead changed the positive cleric's resource pool");
            casters.Add("Cleric", cleric);

            UnitEntityData negative = FinalCaster("NegativeCleric", Alignment.NeutralEvil);
            FinalLevel(negative, clericClass, 2, channel: false);
            rows["negativeCleric"] = FinalLevel(negative, clericClass, 1);
            UnitEntityData permission = FinalCaster("PermissionOnly", Alignment.TrueNeutral);
            Level(permission, fighterClass, 2);
            rows["nonChannel"] = FinalLevel(permission, fighterClass, 1, inspectOnly: true);
            permission.Descriptor.AddFact(Blueprint<BlueprintFeature>(PositivePermission));
            permission.Descriptor.AddFact(Blueprint<BlueprintFeature>(ChannelMarker));
            rows["permissionOnly"] = FinalLevel(permission, fighterClass, 1);

            foreach (SourceExpectation source in ExpectedSources.Where(s => s.Kind != "Cleric"))
            {
                var characterClass = Blueprint<BlueprintCharacterClass>(source.ClassGuid);
                UnitEntityData caster = FinalCaster(source.Kind, source.LawfulGood ? Alignment.LawfulGood : Alignment.TrueNeutral);
                int grantLevel = source.Kind == "Empyreal" ? 9 : 4;
                BlueprintArchetype archetype = source.Kind == "Paladin" ? null : characterClass.Archetypes.Single(a =>
                    a.name.StartsWith(source.Kind, StringComparison.OrdinalIgnoreCase));
                int preGrantLevel = grantLevel == 9 ? 7 : 3;
                int featLevel = grantLevel == 9 ? 11 : 5;
                FinalLevel(caster, characterClass, preGrantLevel - 1, archetype: archetype);
                rows[source.Kind + "Before"] = FinalLevel(caster, characterClass, 1, inspectOnly: true);
                FinalLevel(caster, characterClass, featLevel - preGrantLevel);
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
            BlueprintArchetype archetype = null, bool? channel = null, bool learn = false, bool inspectOnly = false)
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

                    FeatureSelectionState selection = controller.State.Selections.FirstOrDefault(s => !s.Selected &&
                        (s.Selection as BlueprintScriptableObject)?.AssetGuid == BasicFeatSelection);
                    var items = selection == null ? new IFeatureSelectionItem[0] : selection.Selection
                        .ExtractSelectionItems(controller.Unit, controller.Preview).Where(i => i != null && i.Feature == Feat).ToArray();
                    bool selectable = items.Length == 1 && selection.Selection.CanSelect(controller.Preview, controller.State, selection, items[0]);
                    bool selected = learn && selectable && controller.SelectFeature(selection, items[0]);
                    if ((learn || inspectOnly || count == 1) && (selection == null || selectable != learn || learn && !selected))
                        problems.Add(unit.Blueprint.name + ": unexpected Turn Undead result in general feat selection at level " +
                            (unit.Descriptor.Progression.CharacterLevel + 1));
                    int before = unit.Descriptor.Resources.GetResourceAmount(Blueprint<BlueprintAbilityResource>(ChannelResource));
                    if (!inspectOnly)
                        typeof(LevelUpController).GetMethod("ApplyLevelup", Any).Invoke(controller, new object[] { unit.Descriptor });
                    row = new JObject
                    {
                        ["class"] = characterClass.AssetGuid, ["classLevel"] = unit.Descriptor.Progression.GetClassLevel(characterClass),
                        ["generalSelection"] = selection != null, ["featItems"] = items.Length, ["selectable"] = selectable,
                        ["selected"] = selected, ["hasFeat"] = unit.Descriptor.HasFact(Feat),
                        ["alignment"] = unit.Descriptor.Alignment.Value.ToString(),
                        ["sources"] = Strings(ExpectedSources.Where(s => unit.Descriptor.HasFact(Blueprint<BlueprintFeature>(s.Feature))).Select(s => s.Kind)),
                        ["directGrants"] = Strings(ExpectedSources.Where(s => unit.Descriptor.Abilities.GetAbility(Direct(s.Kind)) != null).Select(s => s.Kind)),
                        ["clericPoolBefore"] = before,
                        ["clericPoolAfter"] = unit.Descriptor.Resources.GetResourceAmount(Blueprint<BlueprintAbilityResource>(ChannelResource)),
                        ["positivePermission"] = unit.Descriptor.HasFact(Blueprint<BlueprintFeature>(PositivePermission)),
                        ["channelMarker"] = unit.Descriptor.HasFact(Blueprint<BlueprintFeature>(ChannelMarker))
                    };
                    if (learn && (!unit.Descriptor.HasFact(Feat) || row["directGrants"].Count() != 1))
                        problems.Add(unit.Blueprint.name + ": applying the selected feat did not create exactly one source action");
                }
                finally { controller.Cancel(); }
            }
            return row;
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
                if (state.Selected) continue;
                IFeatureSelectionItem choice = state.Selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                    .FirstOrDefault(i => i != null && i.Feature != null && (positive ? i.Feature.AssetGuid == ChannelPositive :
                        i.Feature.name.StartsWith("ChannelEnergy", StringComparison.Ordinal) &&
                        i.Feature.name.IndexOf("Negative", StringComparison.OrdinalIgnoreCase) >= 0));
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
            var before = JObject.FromObject(pools.ToDictionary(p => p.Key, p => caster.Descriptor.Resources.GetResourceAmount(p.Value)));
            int level = caster.Descriptor.Progression.GetClassLevel(Blueprint<BlueprintCharacterClass>(source.ClassGuid));
            int stat = source.Stat == StatType.Wisdom ? caster.Stats.Wisdom.Bonus : caster.Stats.Charisma.Bonus;
            int dc = 10 + level / 2 + stat;
            int seq = Seq;
            turnSource = action.Blueprint.AssetGuid;
            var command = new UnitUseAbility(action, new TargetWrapper(caster));
            caster.Commands.Run(command);
            foreach (object step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
            var after = JObject.FromObject(pools.ToDictionary(p => p.Key, p => caster.Descriptor.Resources.GetResourceAmount(p.Value)));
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
                Judge(label, target, true, seq, dc);
            if (!command.IsFinished || command.IsIgnoreCooldown)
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
            var added = new Stack<BlueprintUnitFact>(unit.AddFacts ?? new BlueprintUnitFact[0]);
            while (added.Count > 0)
            {
                BlueprintUnitFact fact = added.Pop();
                if (fact == null || !facts.Add(fact)) continue;
                foreach (var grant in fact.ComponentsArray.OfType<Kingmaker.UnitLogic.FactLogic.AddFacts>())
                    foreach (BlueprintUnitFact child in grant.Facts) added.Push(child);
            }
        }
    }
}
