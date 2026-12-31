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

        /// <summary>What a proficiency declares and what one unit holds at one moment, copied out so later changes cannot reach it.</summary>
        private sealed class FirearmActionSnapshot
        {
            internal readonly string Stage, Unit;
            internal readonly bool CartridgesRegistered, HoldsProficiency;
            internal readonly string[][] Grant;
            internal readonly LiveFirearmAction[] Live;

            internal FirearmActionSnapshot(string stage, UnitDescriptor descriptor, BlueprintFeature proficiency)
            {
                Stage = stage;
                Unit = descriptor.Unit.UniqueId;
                CartridgesRegistered = AlchemicalCartridgeRuntime.Blueprints != null;
                HoldsProficiency = descriptor.HasFact(proficiency);
                Grant = proficiency.ComponentsArray.OfType<AddFacts>().Select(value => (value.Facts ?? new BlueprintUnitFact[0])
                    .Select(fact => fact == null ? "null" : fact.AssetGuid).ToArray()).ToArray();
                Live = LiveFirearmActions(descriptor);
            }

            internal string[] Problems(string proficiency)
            {
                // Every build with this check registers the cartridge identities, whatever modules are enabled.
                return FirearmActionGrantVerdict.Problems(proficiency, true, CartridgesRegistered, Grant, Live);
            }

            internal bool SameGrant(FirearmActionSnapshot other)
            {
                return Grant.Length == other.Grant.Length && Grant.Zip(other.Grant, (mine, theirs) => mine.SequenceEqual(theirs)).All(value => value);
            }

            internal bool SameLive(FirearmActionSnapshot other)
            {
                return Describe(Live) == Describe(other.Live);
            }

            public override string ToString()
            {
                return Stage + "{unit=" + Unit + ";holdsProficiency=" + HoldsProficiency + ";cartridgesRegistered=" + CartridgesRegistered +
                    ";grant=" + string.Join("|", Grant.Select(value => "(" + string.Join(",", value) + ")")) + ";live=" + Describe(Live) + "}";
            }

            private static string Describe(LiveFirearmAction[] actions)
            {
                return "[" + string.Join(",", actions.OrderBy(action => action.Id, StringComparer.Ordinal)
                    .Select(action => action.Id + "<" + string.Join("+", action.Sources))) + "]";
            }
        }

        private static string[] FirearmActionProblems(UnitDescriptor descriptor, BlueprintFeature proficiency)
        {
            return new FirearmActionSnapshot("now", descriptor, proficiency).Problems(proficiency.AssetGuid);
        }

        /// <summary>
        /// One unit around the native Commit: the grant never changes, none of its actions is live before, and afterwards each is
        /// live once from it, and still is when the starting items are added a second time.
        /// </summary>
        private static bool ActionsArriveWithCommit(IList<FirearmActionSnapshot> stages, BlueprintFeature proficiency)
        {
            if (stages.Count != 4) return false;
            FirearmActionSnapshot start = stages[0], before = stages[1], after = stages[2], repeated = stages[3];
            string[] expected = FirearmActionGrantVerdict.Expected(proficiency.AssetGuid, true);
            return stages.All(value => value.Unit == start.Unit && value.SameGrant(start)) &&
                new[] { start, before }.All(value => !value.HoldsProficiency && !value.Live.Any(action => expected.Contains(action.Id))) &&
                after.HoldsProficiency && after.Problems(proficiency.AssetGuid).Length == 0 && repeated.SameLive(after);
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
        /// Shows that the check can fail, and says what it reports for each fault: on the live unit one action missing, another in
        /// its place (same count), the action back but not from the grant, and held twice; and, on copies of what was recorded for
        /// it, the grant split over two components and the cartridges not registered. The unit is disposable and is discarded.
        /// </summary>
        private static KeyValuePair<string, bool>[] FirearmActionFaults(UnitDescriptor descriptor, BlueprintFeature proficiency,
            FirearmActionSnapshot good)
        {
            var results = new List<KeyValuePair<string, bool>>();
            Action<string, string[], string[]> record = (fault, reported, wanted) => results.Add(new KeyValuePair<string, bool>(
                fault + "=>" + string.Join(",", reported), wanted.All(reported.Contains)));
            string id = FirearmActionGrantVerdict.ReloadFirearm;
            string[] all = good.Grant.SelectMany(value => value).ToArray(), trio = { id, FirearmActionGrantVerdict.ScatterShot,
                FirearmActionGrantVerdict.UsePaperCartridges };
            record("split-grant", FirearmActionGrantVerdict.Problems(proficiency.AssetGuid, true, good.CartridgesRegistered,
                new[] { all.Take(3).ToArray(), all.Skip(3).ToArray() }, good.Live), new[] { "grant-components-2" });
            record("cartridges-failed-to-register", FirearmActionGrantVerdict.Problems(proficiency.AssetGuid, true, false,
                new[] { trio }, good.Live.Where(value => trio.Contains(value.Id))), new[] { "cartridges-not-registered",
                    "live-0:" + FirearmActionGrantVerdict.UseFlareCartridges });
            Fact reload = descriptor.Abilities.Enumerable.Single(value => value.Blueprint.AssetGuid == id);
            var blueprint = (BlueprintUnitFact)reload.Blueprint;
            int count = descriptor.Abilities.Enumerable.Count();
            descriptor.Abilities.RemoveFact(reload);
            record("missing", FirearmActionProblems(descriptor, proficiency), new[] { "live-0:" + id });
            Fact other = descriptor.AddFact(Bootstrap.BlueprintBootstrap.GunslingerClass.LightningReload.Ability);
            record(descriptor.Abilities.Enumerable.Count() == count ? "substituted-same-count" : "substitution-changed-the-count",
                FirearmActionProblems(descriptor, proficiency), new[] { descriptor.Abilities.Enumerable.Count() == count ? "live-0:" + id : "same-count" });
            descriptor.Abilities.RemoveFact(other);
            descriptor.AddFact(blueprint);
            record("foreign-source", FirearmActionProblems(descriptor, proficiency), new[] { "source-none:" + id });
            descriptor.AddFact(blueprint);
            record("duplicated", FirearmActionProblems(descriptor, proficiency), new[] { "live-2:" + id });
            return results.ToArray();
        }
    }
}
