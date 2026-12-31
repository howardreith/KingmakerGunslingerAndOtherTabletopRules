using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerGunslinger.GunChemist;

namespace KingmakerGunslinger.RuntimeTesting
{
    internal sealed partial class RuntimeTestRunner
    {
        /// <summary>The unit's live abilities and toggles, each with the features that applied that exact fact.</summary>
        private static LiveFirearmAction[] LiveFirearmActions(UnitDescriptor descriptor)
        {
            var applied = descriptor.Progression.Features.Enumerable.SelectMany(feature => feature.Components
                .OfType<AddFacts>().SelectMany(component =>
                    (ReadExactMember(component, "m_AppliedFacts") as IEnumerable<Fact> ?? Enumerable.Empty<Fact>())
                        .Select(fact => new { Fact = fact, Source = feature.Blueprint.AssetGuid }))).ToArray();
            return descriptor.Abilities.Enumerable.Cast<Fact>().Concat(descriptor.ActivatableAbilities.Enumerable)
                .Select(fact => new LiveFirearmAction(fact.Blueprint.AssetGuid, applied
                    .Where(value => ReferenceEquals(value.Fact, fact)).Select(value => value.Source).ToArray())).ToArray();
        }

        private static string DescribeActions(LiveFirearmAction[] actions)
        {
            return actions == null ? "not-read" : "[" + string.Join(",", actions.OrderBy(action => action.Id, StringComparer.Ordinal)
                .Select(action => action.Id + "<" + string.Join("+", action.Sources))) + "]";
        }

        private static string[] FirearmActionProblems(UnitDescriptor descriptor, BlueprintFeature proficiency)
        {
            return FirearmActionGrantVerdict.Problems(proficiency.AssetGuid, AlchemicalCartridgeRuntime.Blueprints != null,
                proficiency.ComponentsArray.OfType<AddFacts>().SelectMany(value => value.Facts ?? new BlueprintUnitFact[0])
                    .Select(value => value.AssetGuid), LiveFirearmActions(descriptor));
        }

        /// <summary>What a new unit's actions lack when it is given only this proficiency.</summary>
        private static string[] FreshHolderProblems(BlueprintFeature proficiency)
        {
            UnitEntityData unit = new Kingmaker.UI.LevelUp.ChargenUnit(Kingmaker.Blueprints.Root.BlueprintRoot.Instance.DefaultPlayerCharacter).Unit;
            try
            {
                if (unit.Descriptor.AddFact(proficiency) == null) return new[] { "not-added:" + proficiency.AssetGuid };
                return FirearmActionProblems(unit.Descriptor, proficiency);
            }
            finally { unit.Dispose(); }
        }

        /// <summary>
        /// Shows on the live unit that the check can fail: one action missing, another in its place (same count), and the
        /// action back but not from the grant. The unit is disposable and is discarded by the caller.
        /// </summary>
        private static bool BrokenFirearmActionsAreReported(UnitDescriptor descriptor, BlueprintFeature proficiency)
        {
            string id = FirearmActionGrantVerdict.ReloadFirearm;
            Fact reload = descriptor.Abilities.Enumerable.Single(value => value.Blueprint.AssetGuid == id);
            var blueprint = (BlueprintUnitFact)reload.Blueprint;
            int count = descriptor.Abilities.Enumerable.Count();
            descriptor.Abilities.RemoveFact(reload);
            bool missing = FirearmActionProblems(descriptor, proficiency).SequenceEqual(new[] { "live-0:" + id });
            Fact other = descriptor.AddFact(Bootstrap.BlueprintBootstrap.GunslingerClass.LightningReload.Ability);
            bool substituted = descriptor.Abilities.Enumerable.Count() == count &&
                FirearmActionProblems(descriptor, proficiency).SequenceEqual(new[] { "live-0:" + id });
            descriptor.Abilities.RemoveFact(other);
            descriptor.AddFact(blueprint);
            bool foreignSource = FirearmActionProblems(descriptor, proficiency).SequenceEqual(new[] { "source-none:" + id });
            descriptor.AddFact(blueprint);
            bool duplicated = FirearmActionProblems(descriptor, proficiency).Contains("live-2:" + id);
            return missing && substituted && foreignSource && duplicated;
        }
    }
}
