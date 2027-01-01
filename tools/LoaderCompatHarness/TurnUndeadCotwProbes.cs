using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Localization;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>Substitute channel-engine types; their holders are isolated fixture objects, never live CotW blueprints.</summary>
    internal static class TurnUndeadIsolatedEngine
    {
        public static BlueprintFeature improved_channel;
        public static BlueprintFeature sacred_conduit;
        public static BlueprintBuff consecrate_buff;
        public static BlueprintUnitFact[] channel_resistances;
        public static BlueprintFeature versatile_channeler_positive;
    }

    internal static class TurnUndeadDriftEngine
    {
        // A valid DC holder first (so the adapter mutates a list), then a required member missing: no sacred_conduit.
        public static BlueprintFeature improved_channel;
    }

    internal static class TurnUndeadOptionalNullEngine
    {
        public static BlueprintFeature improved_channel;
        public static BlueprintFeature sacred_conduit;
        public static BlueprintBuff consecrate_buff; // left null: an optional holder CotW did not create
        public static BlueprintUnitFact[] channel_resistances;
    }

    /// <summary>An engine type without a channel registry: the registry reader must report it unreadable.</summary>
    internal static class TurnUndeadMissingRegistryEngine
    {
    }

    internal sealed partial class TurnUndeadProbe
    {
        /// <summary>A test cleanup failure this probe's own Release throws (null: none).</summary>
        private string injectedCleanupFailure;
        /// <summary>The cleanup failure an abandon probe gives its nested first-turn probe (null: none).</summary>
        private string injectedNestedCleanupFailure;

        // ---------------------------------------------------------------- menu placement (independent of child.Parent)

        private sealed class PlacementCase
        {
            internal string Kind;
            internal BlueprintFeature Feature;
            internal BlueprintAbility Harm, Child, Direct, ExtraHarm, ExtraChild;
        }

        /// <summary>Live cases: the source feature and native harm come from the literal expectations, not the product.</summary>
        private List<PlacementCase> LiveCases() => ExpectedSources.Select(e =>
        {
            object source = SourceOf(e.Kind);
            return new PlacementCase
            {
                Kind = e.Kind, Feature = Blueprint<BlueprintFeature>(e.Feature), Harm = Blueprint<BlueprintAbility>(e.NativeHarm),
                Child = (BlueprintAbility)Member(source, "MenuChild"), Direct = (BlueprintAbility)Member(source, "Direct"),
                ExtraHarm = (BlueprintAbility)Member(source, "ExtraHarm"), ExtraChild = (BlueprintAbility)Member(source, "ExtraMenuChild")
            };
        }).ToList();

        private static List<PlacementCase> CasesOf(object anySet) => ((Array)Member(anySet, "Sources")).Cast<object>().Select(source => new PlacementCase
        {
            Kind = Member(Member(source, "Contract"), "Kind").ToString(), Feature = (BlueprintFeature)Member(source, "SourceFeature"),
            Harm = (BlueprintAbility)Member(source, "NativeHarm"), Child = (BlueprintAbility)Member(source, "MenuChild"),
            Direct = (BlueprintAbility)Member(source, "Direct"), ExtraHarm = (BlueprintAbility)Member(source, "ExtraHarm"),
            ExtraChild = (BlueprintAbility)Member(source, "ExtraMenuChild")
        }).ToList();

        /// <summary>
        /// The wrapper a source's Turn child must sit under, resolved from the grant graph: the ability granted by the
        /// source feature whose AbilityVariants contains that source's harm. Null when the profile has no such wrapper.
        /// </summary>
        private static BlueprintAbility ExpectedWrapper(BlueprintFeature feature, BlueprintAbility harm, out int candidates)
        {
            BlueprintAbility[] wrappers = feature.GetComponents<AddFacts>().SelectMany(a => a.Facts ?? new BlueprintUnitFact[0])
                .OfType<BlueprintAbility>().Where(a =>
                {
                    AbilityVariants v = a.GetComponent<AbilityVariants>();
                    return v != null && v.Variants != null && v.Variants.Contains(harm);
                }).Distinct().ToArray();
            candidates = wrappers.Length;
            return wrappers.Length == 1 ? wrappers[0] : null;
        }

        private static List<string> PlacementProblems(List<PlacementCase> cases, JArray observed)
        {
            var issues = new List<string>();
            var allWrappers = new List<BlueprintAbility>();
            foreach (PlacementCase c in cases) { int n; BlueprintAbility w = ExpectedWrapper(c.Feature, c.Harm, out n); if (w != null) allWrappers.Add(w); }
            foreach (PlacementCase c in cases)
            {
                int candidates;
                BlueprintAbility wrapper = ExpectedWrapper(c.Feature, c.Harm, out candidates);
                AbilityVariants variants = wrapper == null ? null : wrapper.GetComponent<AbilityVariants>();
                Func<BlueprintAbility, int> inExpected = child => variants == null ? 0 : variants.Variants.Count(v => v == child);
                Func<BlueprintAbility, int> inOthers = child => allWrappers.Where(w => w != wrapper).Sum(w => w.GetComponent<AbilityVariants>().Variants.Count(v => v == child));
                if (observed != null)
                    observed.Add(new JObject
                    {
                        ["kind"] = c.Kind, ["wrapperCandidates"] = candidates,
                        ["expectedWrapper"] = wrapper == null ? null : wrapper.AssetGuid + ":" + wrapper.name,
                        ["childParent"] = c.Child.Parent == null ? null : c.Child.Parent.AssetGuid + ":" + c.Child.Parent.name,
                        ["childInExpectedWrapper"] = inExpected(c.Child), ["childInOtherWrappers"] = inOthers(c.Child),
                        ["wrapperVariants"] = variants == null ? 0 : variants.Variants.Length, ["directHidden"] = c.Direct.Hidden,
                        ["extraChild"] = c.ExtraChild == null ? null : new JObject
                        {
                            ["parent"] = c.ExtraChild.Parent == null ? null : c.ExtraChild.Parent.AssetGuid, ["inExpectedWrapper"] = inExpected(c.ExtraChild),
                            ["inOtherWrappers"] = inOthers(c.ExtraChild), ["wrapperHasExtraHarm"] = variants != null && variants.Variants.Contains(c.ExtraHarm)
                        }
                    });
                if (candidates > 1) issues.Add(c.Kind + ": " + candidates + " positive-harm wrappers");
                if (wrapper != null)
                {
                    if (c.Child.Parent != wrapper) issues.Add(c.Kind + ": child parent is " + (c.Child.Parent == null ? "none" : c.Child.Parent.name) + ", expected " + wrapper.name);
                    if (inExpected(c.Child) != 1) issues.Add(c.Kind + ": child appears " + inExpected(c.Child) + " times in " + wrapper.name);
                    bool conditional = c.Direct.ComponentsArray.Any(component =>
                        component.GetType().FullName == "KingmakerGunslinger.TurnUndead.TurnUndeadChannelAccess");
                    if (!c.Direct.Hidden && !conditional)
                        issues.Add(c.Kind + ": direct action visible beside the menu child");
                }
                else
                {
                    if (c.Child.Parent != null) issues.Add(c.Kind + ": child has a parent but the profile has no wrapper");
                    if (c.Direct.Hidden) issues.Add(c.Kind + ": direct action hidden without a menu child");
                }
                if (inOthers(c.Child) != 0) issues.Add(c.Kind + ": child appears in another source's wrapper");
                if (c.ExtraChild != null)
                {
                    if (wrapper == null || !variants.Variants.Contains(c.ExtraHarm)) issues.Add(c.Kind + ": extra-channel harm is not in the source wrapper");
                    else
                    {
                        if (c.ExtraChild.Parent != wrapper) issues.Add(c.Kind + ": extra-channel child parent is " + (c.ExtraChild.Parent == null ? "none" : c.ExtraChild.Parent.name));
                        if (inExpected(c.ExtraChild) != 1) issues.Add(c.Kind + ": extra-channel child appears " + inExpected(c.ExtraChild) + " times in " + wrapper.name);
                    }
                    if (inOthers(c.ExtraChild) != 0) issues.Add(c.Kind + ": extra-channel child appears in another source's wrapper");
                }
            }
            return issues;
        }

        // ---------------------------------------------------------------- snapshots

        private sealed class Snapshot
        {
            internal readonly Dictionary<string, object[]> Lists = new Dictionary<string, object[]>();
            internal readonly Dictionary<string, object> Values = new Dictionary<string, object>();
        }

        private static Snapshot Capture(List<PlacementCase> cases, Type engine)
        {
            var snap = new Snapshot();
            foreach (PlacementCase c in cases)
            {
                int n;
                BlueprintAbility wrapper = ExpectedWrapper(c.Feature, c.Harm, out n);
                snap.Values[c.Kind + ".parent"] = c.Child.Parent;
                snap.Values[c.Kind + ".hidden"] = c.Direct.Hidden;
                if (c.ExtraChild != null) snap.Values[c.Kind + ".extraParent"] = c.ExtraChild.Parent;
                if (wrapper != null) snap.Lists[c.Kind + ".variants"] = wrapper.GetComponent<AbilityVariants>().Variants.Cast<object>().ToArray();
            }
            foreach (string field in new[] { "improved_channel", "sacred_conduit", "consecrate_buff" })
            {
                FieldInfo info = engine.GetField(field, Any);
                var holder = info == null ? null : info.GetValue(null) as BlueprintUnitFact;
                if (holder == null) continue;
                int i = 0;
                foreach (BlueprintComponent c in holder.ComponentsArray.Where(c => c != null && c.GetType().Name == "IncreaseSpecifiedSpellsDC"))
                    snap.Lists[field + "." + (i++)] = ((IEnumerable)c.GetType().GetField("spells", Any).GetValue(c)).Cast<object>().ToArray();
            }
            FieldInfo resistances = engine.GetField("channel_resistances", Any);
            foreach (BlueprintUnitFact fact in (resistances == null ? null : resistances.GetValue(null) as IEnumerable<BlueprintUnitFact>) ?? new BlueprintUnitFact[0])
            {
                int i = 0;
                foreach (BlueprintComponent c in fact.ComponentsArray.Where(c => c != null && (c.GetType().Name == "SavingThrowBonusAgainstSpecificSpells" || c.GetType().Name == "ContextSavingThrowBonusAgainstSpecificSpells")))
                    snap.Lists["resistance." + fact.AssetGuid + fact.name + "." + (i++)] = ((IEnumerable)c.GetType().GetField("Spells", Any).GetValue(c)).Cast<object>().ToArray();
            }
            return snap;
        }

        /// <summary>Differences between two snapshots: lists compared by exact element identity and order.</summary>
        private static List<string> Diff(Snapshot a, Snapshot b)
        {
            var diff = new List<string>();
            foreach (string key in a.Values.Keys.Union(b.Values.Keys))
            {
                object x, y; a.Values.TryGetValue(key, out x); b.Values.TryGetValue(key, out y);
                if (!Equals(x, y)) diff.Add(key);
            }
            foreach (string key in a.Lists.Keys.Union(b.Lists.Keys))
            {
                object[] x, y; a.Lists.TryGetValue(key, out x); b.Lists.TryGetValue(key, out y);
                if (x == null || y == null || x.Length != y.Length || x.Where((v, i) => !ReferenceEquals(v, y[i])).Any()) diff.Add(key);
            }
            return diff;
        }

        private static JArray Strings(IEnumerable<string> values) => new JArray(values.Cast<object>().ToArray());

        /// <summary>The failures with one exact occurrence of <paramref name="consumed"/> removed (none when it is null).</summary>
        private static string[] ExceptOnce(IEnumerable<string> failures, string consumed)
        {
            var kept = new List<string>();
            bool skipped = false;
            foreach (string failure in failures)
            {
                if (!skipped && consumed != null && string.Equals(failure, consumed, StringComparison.Ordinal)) { skipped = true; continue; }
                kept.Add(failure);
            }
            return kept.ToArray();
        }

        // ---------------------------------------------------------------- live CotW publication: observed, never mutated

        private Snapshot liveBaseline;
        private Type liveEngine;
        private object liveHandle;
        private int liveUndo;

        private static int UndoCount(object publication) =>
            publication == null ? -1 : ((ICollection)publication.GetType().GetField("_undo", Any).GetValue(publication)).Count;

        private void RecordLiveBaseline(Type engine)
        {
            Type module = ProductProbes.Entry().Assembly.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadModule", true);
            liveEngine = engine;
            liveHandle = module.GetProperty("CotwPublication", Any).GetValue(null, null);
            liveUndo = UndoCount(liveHandle);
            liveBaseline = Capture(LiveCases(), engine);
        }

        /// <summary>
        /// The live graph and the module's publication handle (same object, same undo actions) against the baseline.
        /// The probes never touch the live publication, so any difference is a failed isolation.
        /// </summary>
        private List<string> LiveDifferences()
        {
            var issues = new List<string>();
            if (liveBaseline == null) return issues;
            Type module = ProductProbes.Entry().Assembly.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadModule", true);
            object handle = module.GetProperty("CotwPublication", Any).GetValue(null, null);
            if (!ReferenceEquals(handle, liveHandle)) issues.Add("the module's CotW publication handle changed");
            if (UndoCount(handle) != liveUndo) issues.Add("the module's CotW publication holds " + UndoCount(handle) + " undo actions, expected " + liveUndo);
            issues.AddRange(Diff(liveBaseline, Capture(LiveCases(), liveEngine)).Select(d => "live CotW state changed: " + d));
            return issues;
        }

        private void VerifyLiveCotwUnchanged()
        {
            List<string> issues = LiveDifferences();
            liveBaseline = null;
            if (issues.Count != 0) throw new InvalidOperationException(string.Join("; ", issues.ToArray()));
        }

        // ---------------------------------------------------------------- isolated publication fixture

        private readonly List<UnityEngine.Object> isolatedObjects = new List<UnityEngine.Object>();
        private bool isolatedRolledBack;

        private T Fresh<T>(string name) where T : ScriptableObject
        {
            var value = ScriptableObject.CreateInstance<T>();
            value.name = "KmgTurnUndeadIsolated_" + name;
            isolatedObjects.Add(value);
            return value;
        }

        private BlueprintComponent FreshComponent(Type type, string name)
        {
            var value = (BlueprintComponent)ScriptableObject.CreateInstance(type);
            value.name = "KmgTurnUndeadIsolated_" + name;
            isolatedObjects.Add(value);
            return value;
        }

        /// <summary>
        /// Final fixture release (TurnUndeadObserverRules.ReleaseOwned): every owned object is attempted in its own
        /// boundary and then checked destroyed, whether or not its attempt threw. A surviving object stays owned and is
        /// reported once in this probe's cleanup report (with the exception, if its attempt threw); the rest are still
        /// attempted. The substitute holders are cleared only by the probe that populated them.
        /// </summary>
        private void ReleaseIsolatedFixture()
        {
            // Negative control: a single disposable object has been lost by the time this child's release returns.
            if (registrationExtraLostOnRelease != null)
            {
                try { UnityEngine.Object.DestroyImmediate(registrationExtraLostOnRelease); }
                catch (Exception exception)
                {
                    ObserveRestorationFailure("negative control could not destroy its disposable extra object: " + exception.Message);
                }
            }
            ledger.ReleaseFailures("isolated CotW fixture", TurnUndeadObserverRules.ReleaseOwned(isolatedObjects, Describe, value =>
            {
                if (fixtureDestroyFaults.Contains(value)) throw new InvalidOperationException(ControlledDestroyFailure);
                if (fixtureDestroySkips.Contains(value)) return; // controlled: the attempt returns without destroying its target
                if (value != null) UnityEngine.Object.DestroyImmediate(value);
            }, value => value == null));
        }

        /// <summary>Its own release step: clears the substitute holders, only when this probe populated them.</summary>
        private void ClearIsolatedHolders()
        {
            if (!populatedIsolatedEngines) return;
            foreach (Type engine in IsolatedEngineTypes)
                foreach (FieldInfo field in engine.GetFields(BindingFlags.Static | BindingFlags.Public)) field.SetValue(null, null);
            List<string> left = ForeignHolders();
            if (left.Count != 0) throw new InvalidOperationException("substitute holders still set: " + string.Join(", ", left.ToArray()));
            populatedIsolatedEngines = false;
        }

        private static readonly Type[] IsolatedEngineTypes = { typeof(TurnUndeadIsolatedEngine), typeof(TurnUndeadDriftEngine), typeof(TurnUndeadOptionalNullEngine) };
        private bool populatedIsolatedEngines;

        /// <summary>Substitute holders already set when this probe starts: left by another probe, never owned by this one.</summary>
        private static List<string> ForeignHolders() => IsolatedEngineTypes
            .SelectMany(engine => engine.GetFields(BindingFlags.Static | BindingFlags.Public).Where(field => field.GetValue(null) != null)
                .Select(field => engine.Name + "." + field.Name)).ToList();

        /// <summary>
        /// A private copy of the publication surface: per source a fresh feature granting a fresh wrapper whose variants
        /// hold a fresh harm stand-in, fresh direct and child abilities (the paladin also gets an extra-channel harm and
        /// child), all wrapped in the product's own set types so the product's adapter runs unchanged against it.
        /// </summary>
        private object BuildIsolatedSet(Assembly product)
        {
            Type setType = product.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadBlueprintSet", true);
            Type sourceType = product.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadSourceBlueprints", true);
            const BindingFlags ctor = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Array live = (Array)Member(set, "Sources");
            Array isolated = Array.CreateInstance(sourceType, live.Length);
            for (int i = 0; i < live.Length; i++)
            {
                object contract = Member(live.GetValue(i), "Contract");
                string kind = Member(contract, "Kind").ToString();
                var harm = Fresh<BlueprintAbility>(kind + "_Harm");
                var wrapper = Fresh<BlueprintAbility>(kind + "_Wrapper");
                var variants = (AbilityVariants)FreshComponent(typeof(AbilityVariants), kind + "_Variants");
                variants.Variants = new[] { harm };
                wrapper.ComponentsArray = new BlueprintComponent[] { variants };
                var grant = (AddFacts)FreshComponent(typeof(AddFacts), kind + "_Grant");
                grant.Facts = new BlueprintUnitFact[] { wrapper };
                var feature = Fresh<BlueprintFeature>(kind + "_Feature");
                feature.ComponentsArray = new BlueprintComponent[] { grant };
                object source = Activator.CreateInstance(sourceType, ctor, null,
                    new object[] { contract, feature, harm, Fresh<BlueprintAbility>(kind + "_Direct"), Fresh<BlueprintAbility>(kind + "_Child") }, null);
                if (kind == "Paladin")
                {
                    var extraHarm = Fresh<BlueprintAbility>(kind + "_ExtraHarm");
                    variants.Variants = new[] { harm, extraHarm };
                    sourceType.GetMethod("AttachExtraRoute", Any).Invoke(source, new object[] { extraHarm, extraHarm, Fresh<BlueprintAbility>(kind + "_ExtraChild") });
                }
                isolated.SetValue(source, i);
            }
            return Activator.CreateInstance(setType, ctor, null,
                new object[] { Fresh<BlueprintFeature>("Feat"), Fresh<BlueprintBuff>("Fleeing"), isolated }, null);
        }

        /// <summary>Isolated modifier holders built from the loaded provider's own component types.</summary>
        private void PopulateIsolatedEngines(Type real)
        {
            populatedIsolatedEngines = true;
            var realImproved = (BlueprintUnitFact)real.GetField("improved_channel", Any).GetValue(null);
            Type dcType = realImproved.ComponentsArray.First(c => c != null && c.GetType().Name == "IncreaseSpecifiedSpellsDC").GetType();
            Func<BlueprintUnitFact, string, BlueprintUnitFact> holder = (fact, name) =>
            {
                BlueprintComponent component = FreshComponent(dcType, name + "_Dc");
                dcType.GetField("spells", Any).SetValue(component, new[] { Fresh<BlueprintAbility>(name + "_Listed") });
                fact.ComponentsArray = new[] { component };
                return fact;
            };
            TurnUndeadIsolatedEngine.improved_channel = (BlueprintFeature)holder(Fresh<BlueprintFeature>("ImprovedChannel"), "ImprovedChannel");
            TurnUndeadIsolatedEngine.sacred_conduit = (BlueprintFeature)holder(Fresh<BlueprintFeature>("SacredConduit"), "SacredConduit");
            TurnUndeadIsolatedEngine.consecrate_buff = (BlueprintBuff)holder(Fresh<BlueprintBuff>("Consecrate"), "Consecrate");
            var resistances = new List<BlueprintUnitFact>();
            var native = Fresh<BlueprintFeature>("ResistanceNative");
            var nativeList = (SavingThrowBonusAgainstSpecificSpells)FreshComponent(typeof(SavingThrowBonusAgainstSpecificSpells), "ResistanceNative_List");
            nativeList.Spells = new[] { Fresh<BlueprintAbility>("ResistanceNative_Listed") };
            native.ComponentsArray = new BlueprintComponent[] { nativeList };
            resistances.Add(native);
            Type contextType = ((IEnumerable<BlueprintUnitFact>)real.GetField("channel_resistances", Any).GetValue(null)).SelectMany(f => f.ComponentsArray)
                .Where(c => c != null && c.GetType().Name == "ContextSavingThrowBonusAgainstSpecificSpells").Select(c => c.GetType()).FirstOrDefault();
            if (contextType != null)
            {
                var context = Fresh<BlueprintFeature>("ResistanceContext");
                BlueprintComponent list = FreshComponent(contextType, "ResistanceContext_List");
                contextType.GetField("Spells", Any).SetValue(list, new[] { Fresh<BlueprintAbility>("ResistanceContext_Listed") });
                context.ComponentsArray = new[] { list };
                resistances.Add(context);
            }
            TurnUndeadIsolatedEngine.channel_resistances = resistances.ToArray();
            TurnUndeadDriftEngine.improved_channel = TurnUndeadIsolatedEngine.improved_channel;
            TurnUndeadOptionalNullEngine.improved_channel = TurnUndeadIsolatedEngine.improved_channel;
            TurnUndeadOptionalNullEngine.sacred_conduit = TurnUndeadIsolatedEngine.sacred_conduit;
            TurnUndeadOptionalNullEngine.consecrate_buff = null;
            TurnUndeadOptionalNullEngine.channel_resistances = TurnUndeadIsolatedEngine.channel_resistances;
        }

        // ---------------------------------------------------------------- CotW adapter boundary (isolated fixture)

        private IEnumerable<object> CotwRollback()
        {
            Assembly product = ProductProbes.Entry().Assembly;
            Type module = product.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadModule", true);
            Type adapter = product.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadCotwPublication", true);
            MethodInfo publish = adapter.GetMethod("PublishWithEngine", Any);
            MethodInfo rollback = adapter.GetMethod("Rollback", Any);
            MethodInfo reported = module.GetMethod("PublishCotwWithEngine", Any);
            Assembly cotw = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "CallOfTheWild");
            if (cotw == null || publish == null || rollback == null || reported == null) { problems.Add("CotW or a product seam is unavailable"); yield break; }
            Type real = cotw.GetType("CallOfTheWild.ChannelEnergyEngine", true);
            var steps = new JObject();
            result["cotwRollback"] = steps;
            // Known contamination at entry stops the probe before any mutation: substitute holders another probe left
            // set are reported (they are not this probe's to clear).
            List<string> foreignHolders = ForeignHolders();
            steps["foreignHoldersAtEntry"] = Strings(foreignHolders);
            foreach (string holder in foreignHolders) ObserveRestorationFailure("entry: substitute holder " + holder + " already set, not owned by this probe");
            if (stoppedOnCleanupFailure) { steps["stoppedAfter"] = "entry"; yield break; }

            // The live publication is observed only: its graph and the module's handle must be unchanged at the end.
            RecordLiveBaseline(real);
            if (liveHandle == null) problems.Add("the module holds no live CotW publication");
            List<string> livePlacement = PlacementProblems(LiveCases(), null);
            steps["live"] = new JObject { ["handleUndoActions"] = liveUndo, ["placementProblems"] = Strings(livePlacement) };
            if (livePlacement.Count != 0) problems.Add("live CotW placement failed the checker: " + string.Join("; ", livePlacement.ToArray()));

            object isolated = BuildIsolatedSet(product);
            List<PlacementCase> cases = CasesOf(isolated);
            PopulateIsolatedEngines(real);
            Type engine = typeof(TurnUndeadIsolatedEngine);
            var badVersatile = Fresh<BlueprintFeature>("MalformedVersatile");
            var badVersatileList = (CallOfTheWild.NewMechanics.ContextIncreaseCasterLevelForSelectedSpells)
                FreshComponent(typeof(CallOfTheWild.NewMechanics.ContextIncreaseCasterLevelForSelectedSpells), "MalformedVersatileList");
            badVersatileList.spells = "malformed";
            badVersatile.ComponentsArray = new BlueprintComponent[] { badVersatileList };
            TurnUndeadIsolatedEngine.versatile_channeler_positive = badVersatile;
            Snapshot original = Capture(cases, engine);

            // 1. Publication and rollback on the isolated surface.
            object first = publish.Invoke(null, new object[] { isolated, engine, "isolated" });
            Snapshot published = Capture(cases, engine);
            List<string> publishedChanges = Diff(original, published);
            List<string> placed = PlacementProblems(cases, null);
            rollback.Invoke(first, null);
            if (rollbackLeaveChange)
            {
                // Controlled fault for cotw-rollback-stop: one private menu child keeps a parent after the rollback.
                PlacementCase faulted = cases.Single(c => c.Kind == "Cleric");
                faulted.Child.Parent = faulted.Harm;
            }
            List<string> rollbackDiff = Diff(original, Capture(cases, engine));
            List<string> removed = PlacementProblems(cases, null);
            steps["isolatedPublication"] = new JObject
            {
                ["evidence"] = Strings((IEnumerable<string>)Member(first, "Evidence")), ["changed"] = Strings(publishedChanges),
                ["placementProblems"] = Strings(placed), ["rollbackDifferences"] = Strings(rollbackDiff), ["checkerAfterRemoval"] = Strings(removed),
                ["malformedVersatileList"] = badVersatileList.spells
            };
            if (placed.Count != 0) problems.Add("isolated publication failed the placement checker: " + string.Join("; ", placed.ToArray()));
            if (publishedChanges.Count == 0) problems.Add("the isolated publication changed nothing");

            if (cases.Count(c => removed.Any(r => r.StartsWith(c.Kind + ":"))) != cases.Count) problems.Add("the placement checker accepted removed menu children");
            // The rollback-complete signal and the next publication on this fixture only after the snapshot matches.
            if (PrivateRollbackIncomplete(steps, "isolated publication", rollbackDiff)) yield break;
            isolatedRolledBack = true;
            if (LiveChangedAfter(steps, "isolated publication")) yield break;
            yield return null;

            var ambiguous = cases.Single(value => value.Kind == "Cleric");
            var originalGrant = ambiguous.Feature.ComponentsArray;
            var oldWrapper = ExpectedWrapper(ambiguous.Feature, ambiguous.Harm, out _);
            var originalParent = ambiguous.Harm.Parent;
            var oldVariants = oldWrapper.GetComponent<AbilityVariants>();
            var oldMembers = oldVariants.Variants;
            var newWrapper = Fresh<BlueprintAbility>("ReplacementClericWrapper");
            var newVariants = (AbilityVariants)FreshComponent(typeof(AbilityVariants), "ReplacementClericVariants");
            var newMembers = new[] { ambiguous.Harm };
            newVariants.Variants = newMembers;
            newWrapper.ComponentsArray = new BlueprintComponent[] { newVariants };
            var replacementGrant = (AddFacts)FreshComponent(typeof(AddFacts), "ReplacementClericGrant");
            replacementGrant.Facts = new BlueprintUnitFact[] { newWrapper };
            ambiguous.Feature.ComponentsArray = originalGrant.Concat(new BlueprintComponent[] { replacementGrant }).ToArray();
            var wrapperCases = new JObject();
            steps["replacedWrapper"] = wrapperCases;
            try
            {
                foreach (bool verified in new[] { true, false })
                {
                    ambiguous.Harm.Parent = verified ? newWrapper : null;
                    var before = Capture(cases, engine);
                    object replacement = publish.Invoke(null, new object[] { isolated, engine, "isolated-wrapper" });
                    BlueprintAbility selected;
                    int oldCount, newCount;
                    bool independent;
                    try
                    {
                        selected = ambiguous.Child.Parent;
                        oldCount = oldVariants.Variants.Count(variant => variant == ambiguous.Child);
                        newCount = newVariants.Variants.Count(variant => variant == ambiguous.Child);
                        independent = cases.Where(value => value != ambiguous).All(value => value.Child.Parent != null);
                    }
                    finally { rollback.Invoke(replacement, null); }
                    var differences = Diff(before, Capture(cases, engine));
                    if (!ReferenceEquals(oldVariants.Variants, oldMembers)) differences.Add("old wrapper members");
                    if (!ReferenceEquals(newVariants.Variants, newMembers)) differences.Add("new wrapper members");
                    wrapperCases[verified ? "verified" : "ambiguous"] = new JObject { ["usedFinalParent"] = selected == newWrapper,
                        ["usedDirectFallback"] = selected == null, ["oldRows"] = oldCount, ["newRows"] = newCount,
                        ["independentMenus"] = independent, ["rollback"] = Strings(differences) };
                    if (selected != (verified ? newWrapper : null) || oldCount != 0 || newCount != (verified ? 1 : 0) || !independent)
                        problems.Add("An isolated wrapper ambiguity changed sibling menus or used the wrong parent.");
                    if (PrivateRollbackIncomplete(steps, "replaced wrapper", differences)) yield break;
                }
            }
            finally
            {
                ambiguous.Harm.Parent = originalParent;
                ambiguous.Feature.ComponentsArray = originalGrant;
            }
            if (LiveChangedAfter(steps, "replaced wrapper")) yield break;

            // A healthy donor whose optional extra wrapper entry is missing must not unwind working publication.
            var extra = cases.Single(c => c.Kind == "Paladin");
            var extraVariants = extra.Harm == null ? null : ExpectedWrapper(extra.Feature, extra.Harm, out _)
                ?.GetComponent<AbilityVariants>();
            if (extraVariants == null) { problems.Add("The isolated Paladin wrapper is missing."); yield break; }
            var originalVariants = extraVariants.Variants;
            try
            {
                extraVariants.Variants = originalVariants.Where(variant => variant != extra.ExtraHarm).ToArray();
                Snapshot missingExtra = Capture(cases, engine);
                object placement = publish.Invoke(null, new object[] { isolated, engine, "isolated-missing-extra-variant" });
                try
                {
                    var ordinaryErrors = PlacementProblems(cases, null).Where(error =>
                        !error.Contains("extra-channel harm is not in the source wrapper")).ToArray();
                    var observations = (IEnumerable<string>)Member(placement, "Evidence");
                    var row = new JObject { ["ordinaryPlacementProblems"] = Strings(ordinaryErrors),
                        ["extraPlaced"] = extra.ExtraChild.Parent != null,
                        ["integrations"] = Strings(observations), ["changes"] = Strings(Diff(missingExtra, Capture(cases, engine))) };
                    steps["missingExtraVariant"] = row;
                    if (ordinaryErrors.Length != 0 || (bool)row["extraPlaced"] ||
                        !observations.Any(value => value.StartsWith("improved_channel=", StringComparison.Ordinal)))
                        problems.Add("The malformed extra menu affected healthy ordinary menus or channel bonuses.");
                }
                finally { rollback.Invoke(placement, null); }
                var differences = Diff(missingExtra, Capture(cases, engine));
                steps["missingExtraVariant"]["rollbackDifferences"] = Strings(differences);
                if (PrivateRollbackIncomplete(steps, "missing extra variant", differences)) yield break;
            }
            finally { extraVariants.Variants = originalVariants; }
            if (LiveChangedAfter(steps, "missing extra variant")) yield break;

            // 2. Drift after mutation, through the product's own reporting boundary.
            object outcome = reported.Invoke(null, new object[] { isolated, typeof(TurnUndeadDriftEngine), "isolated-drift-test" });
            List<string> driftDiff = Diff(original, Capture(cases, engine));
            string status = (string)Member(outcome, "StatusText"), warning = (string)Member(outcome, "Warning");
            int visible = (int)Member(outcome, "VisibleDirectActions");
            steps["driftReported"] = new JObject
            {
                ["publication"] = Member(outcome, "Publication") == null ? "none" : "present", ["status"] = status, ["warning"] = warning,
                ["failure"] = (string)Member(outcome, "Failure"), ["visibleDirectActions"] = visible,
                ["directHidden"] = new JArray(cases.Select(c => (object)c.Direct.Hidden).ToArray()), ["differencesFromOriginal"] = Strings(driftDiff)
            };
            if (Member(outcome, "Publication") != null || status == null || !status.StartsWith("cotw=failed"))
                problems.Add("the drift case did not report failed CotW availability: " + status);
            if (warning == null || warning.IndexOf("sacred_conduit", StringComparison.Ordinal) < 0 || warning.IndexOf("reduced compatibility", StringComparison.Ordinal) < 0)
                problems.Add("the reduced-compatibility warning does not name the missing sacred_conduit seam: " + warning);
            if (visible != cases.Count || cases.Any(c => c.Direct.Hidden)) problems.Add("the direct fallback actions are not all visible after the drift");
            if (PrivateRollbackIncomplete(steps, "drift", driftDiff)) yield break;
            if (LiveChangedAfter(steps, "drift")) yield break;
            yield return null;

            // 3. Optional-null holder through the reporting boundary, then an already-populated second publication.
            object optionalOutcome = reported.Invoke(null, new object[] { isolated, typeof(TurnUndeadOptionalNullEngine), "isolated-optional-null-test" });
            object optional = Member(optionalOutcome, "Publication");
            if (optional == null) { problems.Add("the optional-null publication failed: " + Member(optionalOutcome, "Warning")); yield break; }
            Snapshot afterOptional = Capture(cases, engine);
            object second = publish.Invoke(null, new object[] { isolated, typeof(TurnUndeadOptionalNullEngine), "already-populated-test" });
            List<string> secondDiff = Diff(afterOptional, Capture(cases, engine));
            List<string> optionalPlacement = PlacementProblems(cases, null);
            rollback.Invoke(second, null);
            rollback.Invoke(optional, null);
            List<string> optionalDiff = Diff(original, Capture(cases, engine));
            steps["optionalNull"] = new JObject
            {
                ["status"] = (string)Member(optionalOutcome, "StatusText"), ["placementProblems"] = Strings(optionalPlacement),
                ["secondPublicationEvidence"] = Strings((IEnumerable<string>)Member(second, "Evidence")), ["secondPublicationChanged"] = Strings(secondDiff),
                ["rollbackDifferences"] = Strings(optionalDiff)
            };
            if (!((IEnumerable<string>)Member(optional, "Evidence")).Contains("consecrate_buff=absent")) problems.Add("the optional-null holder was not reported absent");
            if (optionalPlacement.Count != 0) problems.Add("optional-null publication placement failed: " + string.Join("; ", optionalPlacement.ToArray()));
            if (secondDiff.Count != 0) problems.Add("an already-populated publication changed state");
            if (PrivateRollbackIncomplete(steps, "optional-null", optionalDiff)) yield break;
            if (LiveChangedAfter(steps, "optional-null")) yield break;

            // 4. Re-publication equals the first; swapped parents fail the checker; rollback restores the original.
            object again = publish.Invoke(null, new object[] { isolated, engine, "isolated-again" });
            List<string> againDiff = Diff(published, Capture(cases, engine));
            PlacementCase cleric = cases.Single(c => c.Kind == "Cleric"), paladin = cases.Single(c => c.Kind == "Paladin");
            BlueprintAbility clericParent = cleric.Child.Parent, paladinParent = paladin.Child.Parent;
            cleric.Child.Parent = paladinParent; paladin.Child.Parent = clericParent;
            List<string> swapped = PlacementProblems(cases, null);
            cleric.Child.Parent = clericParent; paladin.Child.Parent = paladinParent;
            List<string> unswapped = PlacementProblems(cases, null);
            rollback.Invoke(again, null);
            List<string> finalDiff = Diff(original, Capture(cases, engine));
            steps["republication"] = new JObject
            {
                ["differencesFromFirst"] = Strings(againDiff), ["checkerSwapped"] = Strings(swapped), ["checkerUnswapped"] = Strings(unswapped),
                ["finalRollbackDifferences"] = Strings(finalDiff)
            };
            if (againDiff.Count != 0) problems.Add("re-publication differs from the first publication: " + string.Join(", ", againDiff.ToArray()));
            if (!swapped.Any(s => s.StartsWith("Cleric")) || !swapped.Any(s => s.StartsWith("Paladin"))) problems.Add("the placement checker accepted swapped parents");
            if (unswapped.Count != 0) problems.Add("placement after unswapping failed: " + string.Join("; ", unswapped.ToArray()));
            PrivateRollbackIncomplete(steps, "republication", finalDiff);

            // 5. Normal completion: the live graph and the module's working rollback handle are untouched.
            List<string> live = LiveDifferences();
            steps["liveAfter"] = new JObject { ["handleUndoActions"] = UndoCount(module.GetProperty("CotwPublication", Any).GetValue(null, null)), ["differences"] = Strings(live) };
            foreach (string difference in live) ObserveRestorationFailure(difference);
        }

        /// <summary>Controlled fault for cotw-rollback-stop: the first private rollback leaves one menu child's parent set.</summary>
        private bool rollbackLeaveChange;
        internal const string PrivateRollbackPrefix = ": private rollback left changes: ";

        /// <summary>
        /// A stage's private rollback compared with the original snapshot: any difference is recorded (one problem naming
        /// the entries) and stops the probe, so no further publication runs on that fixture. The fixture is still released
        /// whole by Release.
        /// </summary>
        private bool PrivateRollbackIncomplete(JObject steps, string stage, List<string> differences)
        {
            if (differences.Count == 0) return false;
            problems.Add(stage + PrivateRollbackPrefix + string.Join(", ", differences.ToArray()));
            steps["stoppedAfter"] = stage + " (private rollback incomplete)";
            return true;
        }

        /// <summary>
        /// The live publication checked after a stage of the isolated rollback check: any difference is a restoration
        /// failure (one observation each) and stops the probe before the next stage mutates anything.
        /// </summary>
        private bool LiveChangedAfter(JObject steps, string stage)
        {
            List<string> live = LiveDifferences();
            foreach (string difference in live) ObserveRestorationFailure("after " + stage + ": " + difference);
            if (live.Count == 0) return false;
            steps["stoppedAfter"] = stage;
            return true;
        }

        /// <summary>
        /// Interrupts the CotW boundary probe at its first yield (immediately after the isolated rollback) through a
        /// probe slot, and requires a restored verdict, no remaining fixture objects or substitute holders, and an
        /// unchanged live publication.
        /// </summary>
        private IEnumerable<object> CotwRollbackInterrupt()
        {
            Assembly cotw = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "CallOfTheWild");
            if (cotw == null) { problems.Add("CotW is not loaded"); yield break; }
            RecordLiveBaseline(cotw.GetType("CallOfTheWild.ChannelEnergyEngine", true));
            var slot = new ProbeSlot();
            childSlots.Add(slot);
            var child = new TurnUndeadProbe("cotw-rollback");
            const string owner = "cotw-rollback (interrupted)";
            slot.Begin(owner, child);
            ProbeOutcome outcome = null;
            bool interrupted = false;
            int objectsAtInterrupt = 0, polls = 0;
            while (outcome == null && polls++ < 600)
            {
                if (child.isolatedRolledBack)
                {
                    objectsAtInterrupt = child.isolatedObjects.Count;
                    interrupted = true;
                    outcome = slot.Abandon("interrupted immediately after the isolated rollback");
                    break;
                }
                outcome = slot.Poll(owner);
                if (outcome == null) yield return null;
            }
            if (outcome == null) { outcome = slot.Abandon("did not reach the interruption point"); problems.Add("the CotW boundary probe never reached its rollback yield"); }
            RecordSlotOutcome(outcome, "interrupted");
            // Objects the child failed to destroy are adopted, so this probe's Release retries them.
            AdoptSurvivors(child);
            bool holdersCleared = ForeignHolders().Count == 0;
            List<string> live = LiveDifferences();
            result["cotwRollbackInterrupt"] = new JObject
            {
                ["interrupted"] = interrupted, ["polls"] = polls, ["isolatedObjectsAtInterrupt"] = objectsAtInterrupt,
                ["isolatedObjectsRemaining"] = child.isolatedObjects.Count, ["substituteHoldersCleared"] = holdersCleared,
                ["isolationRestored"] = outcome.IsolationRestored, ["cleanupAttempted"] = Strings(outcome.Cleanup.Attempted),
                ["cleanupFailures"] = Strings(outcome.Cleanup.Failures), ["liveDifferences"] = Strings(live)
            };
            if (!interrupted) problems.Add("the CotW boundary probe finished before the interruption: " + outcome.Failure);
            if (!outcome.IsolationRestored) problems.Add("the interrupted CotW boundary probe reported unrestored isolation: " + string.Join("; ", outcome.Cleanup.Failures.ToArray()));
            if (child.isolatedObjects.Count != 0 || !holdersCleared) ObserveRestorationFailure("the interrupted CotW boundary probe left " + child.isolatedObjects.Count + " isolated fixture objects" + (holdersCleared ? "" : " and substitute holders"));
            foreach (string difference in live) ObserveRestorationFailure(difference);
        }

        // ---------------------------------------------------------------- nested cleanup through probe slots

        private sealed class DriverCase
        {
            internal bool Interrupt;
            internal string Inject;
        }

        /// <summary>The abandon-interrupt cases; null runs the standard three.</summary>
        private List<DriverCase> driverCases;
        /// <summary>
        /// Set only while units a closed child spawned are actually still awaiting destruction (an interruption point);
        /// <see cref="pendingDestruction"/> holds their live count at the start of the current frame.
        /// </summary>
        private bool awaitingDestruction;
        private int pendingDestruction;
        private bool stoppedOnCleanupFailure;
        /// <summary>A separate cleanup failure the recording probe's first outer case gives its driver (null: none).</summary>
        private string recordingSeparateFailure;
        /// <summary>Outer recording cases this probe started.</summary>
        private int recordingCasesStarted;
        internal const string SeparateMarker = "separate test cleanup failure (recording stop check)";
        /// <summary>
        /// The recording probe's one expected failure, built in advance: its driver's first case (interrupted, carrying
        /// the distinct marker) forwards the abandon probe's nested injected release step under that case's slot. A driver
        /// ended during its recovery wait forwards that outcome unjudged; a driver that finished judges it.
        /// </summary>
        internal static string ExpectedDistinctFor(bool driverEndedDuringRecovery) => TurnUndeadObserverRules.ChildEntry(
            TurnUndeadObserverRules.WrappedKey(TurnUndeadObserverRules.DriverCaseOwner(true, DistinctMarker, InjectedMarker), driverEndedDuringRecovery ? "interrupted (unjudged)" : "interrupted"),
            TurnUndeadObserverRules.ChildEntry(TurnUndeadObserverRules.NestedMode, TurnUndeadObserverRules.InjectedFailure(DistinctMarker)));
        private const string RecordingFirstOwner = "driver-interrupted-during-deferred-destruction";
        /// <summary>The separate failure as the first outer case's driver reports it, and as the recording probe forwards it.</summary>
        internal static readonly string SeparateInCase = TurnUndeadObserverRules.InjectedFailure(SeparateMarker);
        internal static readonly string SeparateForwarded = TurnUndeadObserverRules.ChildEntry(
            TurnUndeadObserverRules.WrappedKey(RecordingFirstOwner, RecordingFirstOwner), SeparateInCase);
        /// <summary>Controlled residual for the observed-stop check: one restored brain is switched off again after the first case.</summary>
        private bool recordingInjectResidualBrain;
        private UnitEntityData residualBrainUnit;
        /// <summary>Controlled failed release for the registration stop check: one private object is left undestroyed (still owned).</summary>
        private bool registrationWithholdOne;
        private UnityEngine.Object withheldObject;
        private string withheldDescription;
        /// <summary>Controlled input for the registration stop check: one named key absent from one pack of the baseline read.</summary>
        private string registrationBaselineMissingKey;
        internal static string MissingTextKeyObservation(string key, string pack, string stage = "entry") =>
            stage + ": required Turn text key " + key + " missing from localization pack " + pack + ", so registration would write it into the live pack";
        /// <summary>Controlled input for the registration stop check: the live Turn text baseline read as empty.</summary>
        private bool registrationEmptyTextBaseline;
        internal const string MissingKeyControl = "KMG.TurnUndead.Duration";
        internal static string StrayObservation(string kind, string description) =>
            kind + ": Turn object " + description + " left after release outside the registration result";
        internal const string ConflictingKeyControl = "KMG.TurnUndead.Fleeing.Name";
        internal const string ConflictingValueControl = "KmgTurnUndead conflicting control value";
        /// <summary>Controlled inputs for the registration stop check: a conflicting value in one pack's view; one pack read as unreadable.</summary>
        private string registrationConflictingKey, registrationUnreadablePack;
        private string appliedRegistrationTextFault;
        private bool registrationUnreadableBaseline, appliedRegistrationUnreadableBaseline;
        private UnityEngine.Object registrationExtraLostOnRelease;
        private const string CoreFeatNameKey = "KMG.Feat.TurnUndead.Name";
        private const string PaladinExtraNameKey = "KMG.TurnUndead.PaladinExtra.Name";
        private const string RejectedPaladinBaseline = "rejectedPaladinBaseline";
        private const string LateUnreadablePack = "lateUnreadablePack";
        private string registrationCollisionKey, registrationStopCase, registrationLateBaselineFault;
        private const string LateMissingDuration = "lateMissingDuration";
        private const string LateUnreadableReread = "lateUnreadableReread";
        private bool registrationRemoveLateDuration, registrationUnreadableReread;
        private string[] registrationExpectedForwardedFailures;
        internal static string UnreadablePackObservation(string pack, string stage = "entry") =>
            stage + ": localization pack " + pack + " is present but its string dictionary cannot be read, so registration would be refused after allocating objects";
        internal static string ConflictingTextValueObservation(string key, IList<string> packs, string stage = "entry") =>
            stage + ": required Turn text key " + key + " has different values in localization packs " + string.Join(", ", packs.ToArray()) + ", so registration would be refused after allocating objects";
        internal static string ForeignExtraObservation(string description) =>
            "entry: extra-route object " + description + " is not part of the live registration's extra child";
        private const string EmptyTextBaselineDescription = ": the live Turn text baseline is empty or unreadable (0 keys), so a live localization write could not be detected";
        internal const string EmptyTextBaselineObservation = "entry" + EmptyTextBaselineDescription;
        /// <summary>Controlled leak for the registration stop check: one extra calculator instance during the copy check.</summary>
        private bool registrationInjectCalculatorLeak;
        private UnityEngine.Object injectedLeak;
        /// <summary>Controlled residual for abandon-observed-check.</summary>
        private bool abandonInjectResidualBrain;
        /// <summary>Objects whose final release throws on purpose (fixture-release-fault).</summary>
        private readonly HashSet<UnityEngine.Object> fixtureDestroyFaults = new HashSet<UnityEngine.Object>();
        /// <summary>Objects whose final release attempt returns without destroying them, on purpose (fixture-release-fault).</summary>
        private readonly HashSet<UnityEngine.Object> fixtureDestroySkips = new HashSet<UnityEngine.Object>();
        /// <summary>fixture-release-targets: "throwing" (the first target's attempt throws) or "returning" (it returns, target live).</summary>
        private string fixtureFaultKind = "throwing";
        private UnityEngine.Object faultTarget, secondTarget;
        private string faultTargetDescription;
        internal const string ControlledDestroyFailure = "controlled destroy failure (fixture release check)";
        private UnitEntityData[] lastSilenced = new UnitEntityData[0], lastSpawned = new UnitEntityData[0];
        /// <summary>The abandon probe and its nested probe of this driver's latest case (released; their subscriptions are judged).</summary>
        private TurnUndeadProbe lastAbandonProbe, lastNestedProbe;

        /// <summary>
        /// Abandon probes run through the harness's own ProbeSlot: by default interrupted after the nested probe's
        /// first yield (clean, and with an injected nested cleanup failure) and run to normal completion with the
        /// injected failure. A closed child's outcome is merged into this driver's own cleanup record at once, before
        /// any yield, continue or later case. Only the driver's own injected marker is expected; any other cleanup
        /// failure is genuine: it is reported, reaches this driver's isolation verdict, and no further case starts.
        /// The real state (pause flag, brains, rule subscription, spawned units) must be restored in every case; a
        /// nested cleanup failure must reach the slot's outcome as unrestored isolation and refuse the next probe.
        /// </summary>
        private IEnumerable<object> AbandonInterrupt()
        {
            var cases = new JArray();
            result["abandonInterrupt"] = cases;
            List<DriverCase> plans = driverCases ?? new List<DriverCase>
            {
                new DriverCase { Interrupt = true, Inject = null },
                new DriverCase { Interrupt = true, Inject = InjectedMarker },
                new DriverCase { Interrupt = false, Inject = InjectedMarker }
            };
            foreach (DriverCase plan in plans)
            {
                Game.Instance.IsPaused = false;
                var slot = new ProbeSlot();
                childSlots.Add(slot);
                var probe = new TurnUndeadProbe("abandon") { injectedNestedCleanupFailure = plan.Inject, unitWaiter = this };
                string owner = TurnUndeadObserverRules.DriverCaseOwner(plan.Interrupt, plan.Inject, InjectedMarker);
                // Built before the report is read: the one failure this case injects on purpose, exactly as the abandon
                // probe forwards its nested probe's injected release step. Null when this case injects nothing it expects.
                string expectedInjected = plan.Inject == InjectedMarker
                    ? TurnUndeadObserverRules.ChildEntry(TurnUndeadObserverRules.NestedMode, TurnUndeadObserverRules.InjectedFailure(InjectedMarker))
                    : null;
                slot.Begin(owner, probe);
                ProbeOutcome outcome = null;
                TurnUndeadProbe nested = null;
                lastSilenced = new UnitEntityData[0];
                lastSpawned = new UnitEntityData[0];
                bool pausedAtInterrupt = false;
                int polls = 0;
                while (outcome == null && polls++ < 2400)
                {
                    TurnUndeadProbe current = probe.CurrentChild;
                    if (current != null)
                    {
                        nested = current;
                        if (current.silenced.Count > 0) lastSilenced = current.silenced.ToArray();
                        if (current.created.Count > 0) lastSpawned = current.created.ToArray();
                    }
                    if (plan.Interrupt && current != null && current.silenced.Count > 0)
                    {
                        pausedAtInterrupt = Game.Instance.IsPaused;
                        outcome = slot.Abandon("interrupted after the nested probe's first yield");
                        break;
                    }
                    outcome = slot.Poll(owner);
                    if (outcome == null) yield return null;
                }
                if (outcome == null) { outcome = slot.Abandon("timed out"); problems.Add(owner + ": the abandon probe did not finish"); }
                // The closed child's outcome is held from the moment it exists: if this driver ends during the recovery
                // wait below, its Release forwards the whole outcome unjudged. Nothing is consumed before the resulting
                // state (pause, brains, subscription, units) has been checked.
                string how = plan.Interrupt ? "interrupted" : "completed";
                HoldWrapped(outcome, how);
                // The released probes of this case, judged for retained trace handles even if this driver is ended mid-wait.
                lastAbandonProbe = probe;
                lastNestedProbe = nested;
                int observationsBefore = observations;
                // The window in which an earlier driver lost a closed child's outcome: open only while units the
                // closed child spawned are still awaiting destruction (an interrupted child's Release requests it and
                // the engine completes it on a later frame), with their live count published for an observer.
                int frames = 0, pendingAtWindow = lastSpawned.Count(u => u != null && !u.Destroyed);
                while (frames < 30)
                {
                    int pending = lastSpawned.Count(u => u != null && !u.Destroyed);
                    if (pending == 0) break;
                    pendingDestruction = pending;
                    awaitingDestruction = true;
                    frames++;
                    yield return null;
                }
                awaitingDestruction = false;
                pendingDestruction = 0;
                string nextRefusal = null;
                try
                {
                    slot.Begin("after " + owner, new TurnUndeadProbe("contracts"));
                    slot.Terminate("after " + owner, "not run");
                }
                catch (InvalidOperationException e) { nextRefusal = e.Message; }
                // The resulting state, checked before anything is consumed.
                if (nested != null)
                {
                    if (Game.Instance.IsPaused) ObserveRestorationFailure(owner + ": the prior pause flag (false) was not restored");
                    foreach (UnitEntityData u in lastSilenced.Where(u => u != null && !u.Destroyed && !u.IsBrainActive))
                        ObserveRestorationFailure(owner + ": silenced brain of " + u.UniqueId + " not restored");
                    if (nested.subscription != null) ObserveRestorationFailure(owner + ": the nested rule subscription was left open");
                }
                ConfirmUnitRemoval(owner);
                // Recovery from the actual state of every unit and brain this driver waited for, independent of which
                // failures were already reported (an already-reported survivor still means not recovered).
                bool recoveryVerified = nested != null && TurnUndeadObserverRules.RecoveryVerified(!Game.Instance.IsPaused,
                    lastSilenced.Count(u => u != null && !u.Destroyed && !u.IsBrainActive), AnySubscriptionOpen(probe, nested),
                    lastSpawned.Count(u => u != null && !u.Destroyed), observations - observationsBefore);
                // Only the predetermined injected failure is consumed, by exact equality, once, and only after verified
                // recovery; a different origin (such as "release threw"), extra text, a duplicate or any other failure is
                // genuine, is kept and stops the driver.
                string consumedInjected = TurnUndeadObserverRules.ConsumeAfterRecovery(outcome.Cleanup.Failures, expectedInjected, recoveryVerified);
                RecordWrappedOutcome(outcome, how, consumedInjected);
                string[] genuine = ExceptOnce(outcome.Cleanup.Failures, consumedInjected);
                if (genuine.Length != 0)
                {
                    stoppedOnCleanupFailure = true;
                    problems.Add(owner + ": genuine cleanup failure; no further case runs: " + string.Join("; ", genuine));
                }
                var row = new JObject
                {
                    ["case"] = owner, ["polls"] = polls, ["pausedAtInterrupt"] = pausedAtInterrupt,
                    ["recoveryVerified"] = recoveryVerified, ["consumed"] = NullableText(consumedInjected),
                    ["pauseAfterRelease"] = Game.Instance.IsPaused, ["silenced"] = lastSilenced.Length,
                    ["brainsRestored"] = lastSilenced.Count(u => u != null && !u.Destroyed && u.IsBrainActive),
                    ["nestedSubscriptionReleased"] = nested != null && nested.subscription == null,
                    ["spawned"] = lastSpawned.Length, ["pendingDestructionAtWindow"] = pendingAtWindow, ["windowFrames"] = frames,
                    ["brainsStillOff"] = lastSilenced.Count(u => u != null && !u.Destroyed && !u.IsBrainActive),
                    ["spawnedRemaining"] = lastSpawned.Count(u => u != null && !u.Destroyed),
                    ["testFailure"] = outcome.TestFailure, ["isolationRestored"] = outcome.IsolationRestored,
                    ["cleanupFailures"] = Strings(outcome.Cleanup.Failures), ["nextProbeRefusal"] = nextRefusal
                };
                cases.Add(row);
                if (nested == null) problems.Add(owner + ": no nested probe was observed");
                else
                {
                    if (plan.Interrupt && !pausedAtInterrupt) problems.Add(owner + ": the nested probe had not paused the game at the interruption");
                    if (lastSilenced.Length == 0) problems.Add(owner + ": no silenced brains were observed");
                    if (plan.Inject == null && (!outcome.IsolationRestored || nextRefusal != null)) problems.Add(owner + ": a clean release did not restore isolation: " + outcome.Failure);
                    if (plan.Inject != null)
                    {
                        if (outcome.IsolationRestored) problems.Add(owner + ": a failed nested cleanup produced a restored isolation verdict");
                        if (plan.Inject == InjectedMarker && (outcome.Cleanup.Failures.Count != 1 || !string.Equals(outcome.Cleanup.Failures[0], expectedInjected, StringComparison.Ordinal)))
                            problems.Add(owner + ": cleanup failures other than exactly the injected one: " + string.Join("; ", outcome.Cleanup.Failures.ToArray()));
                        if (nextRefusal == null || nextRefusal.IndexOf("isolation was not restored", StringComparison.Ordinal) < 0) problems.Add(owner + ": the next probe was not refused after unrestored isolation");
                        if (!plan.Interrupt && string.IsNullOrEmpty(outcome.TestFailure)) problems.Add(owner + ": the completed abandon check did not report the nested cleanup failure");
                    }
                }
                if (stoppedOnCleanupFailure) yield break;
            }
        }

        /// <summary>
        /// The driver's own recording, checked from outside through a further probe slot. The driver interrupts its
        /// abandon child after the nested probe's first yield, so the child's Release requests destruction of the
        /// units it spawned while they still exist; that child carries a cleanup failure the driver does not expect
        /// (the distinct marker). (1) The driver is interrupted while those units are still awaiting destruction: the
        /// pending count is measured here at the interruption and must be positive; the outer outcome must carry the
        /// distinct failure as unrestored isolation, refuse the next probe, and the units must still be removed.
        /// (2) The driver continues instead, with a second case queued: it must stop before that case, with the same
        /// unrestored verdict. This check expects only the distinct marker; any other cleanup failure in an outer
        /// case is unexpected: it is kept for this probe's own verdict and no further outer case starts.
        /// </summary>
        private IEnumerable<object> AbandonInterruptRecording()
        {
            var cases = new JArray();
            result["abandonInterruptRecording"] = cases;
            bool firstCase = true;
            foreach (bool interrupt in new[] { true, false })
            {
                Game.Instance.IsPaused = false;
                var slot = new ProbeSlot();
                childSlots.Add(slot);
                var driver = new TurnUndeadProbe("abandon-interrupt")
                {
                    driverCases = interrupt
                        ? new List<DriverCase> { new DriverCase { Interrupt = true, Inject = DistinctMarker } }
                        : new List<DriverCase> { new DriverCase { Interrupt = true, Inject = DistinctMarker }, new DriverCase { Interrupt = true, Inject = null } },
                    injectedCleanupFailure = firstCase ? recordingSeparateFailure : null,
                    unitWaiter = this
                };
                firstCase = false;
                string owner = interrupt ? RecordingFirstOwner : "driver-continued-after-failure";
                recordingCasesStarted++;
                slot.Begin(owner, driver);
                ProbeOutcome outcome = null;
                bool interrupted = false;
                int polls = 0, pendingAtInterruption = -1, windowObservations = 0;
                while (outcome == null && polls++ < 2400)
                {
                    outcome = slot.Poll(owner);
                    if (outcome != null) break;
                    // Checked in the same frame the driver yielded: the engine completes a requested unit destruction
                    // about one frame later, so the pending count is read while the driver is suspended in its window.
                    if (interrupt && driver.awaitingDestruction)
                    {
                        windowObservations++;
                        pendingAtInterruption = driver.lastSpawned.Count(u => u != null && !u.Destroyed);
                        if (pendingAtInterruption > 0)
                        {
                            interrupted = true;
                            outcome = slot.Abandon("interrupted after the driver's child slot closed, with " + pendingAtInterruption + " unit(s) awaiting destruction");
                            break;
                        }
                    }
                    yield return null;
                }
                if (outcome == null) { outcome = slot.Abandon("timed out"); problems.Add(owner + ": the driver did not finish"); }
                // Held from the moment it exists (forwarded whole if this probe ends during the wait below); nothing is
                // consumed before the resulting state has been checked.
                HoldWrapped(outcome, owner);
                int observationsBefore = observations;
                UnitEntityData[] silencedUnits = driver.lastSilenced, spawned = driver.lastSpawned;
                int framesUntilRemoved = 0;
                while (framesUntilRemoved < 30 && spawned.Any(u => u != null && !u.Destroyed)) { framesUntilRemoved++; yield return null; }
                if (Game.Instance.IsPaused) ObserveRestorationFailure(owner + ": the prior pause flag (false) was not restored");
                foreach (UnitEntityData u in silencedUnits.Where(u => u != null && !u.Destroyed && !u.IsBrainActive))
                    ObserveRestorationFailure(owner + ": silenced brain of " + u.UniqueId + " not restored");
                ConfirmUnitRemoval(owner);
                bool recoveryVerified = TurnUndeadObserverRules.RecoveryVerified(!Game.Instance.IsPaused,
                    silencedUnits.Count(u => u != null && !u.Destroyed && !u.IsBrainActive), AnySubscriptionOpen(driver, driver.lastAbandonProbe, driver.lastNestedProbe),
                    spawned.Count(u => u != null && !u.Destroyed), observations - observationsBefore);
                // Only the predetermined distinct failure is consumed, by exact equality, once, after verified recovery;
                // anything else (a different origin, extra text, a duplicate, an independent failure) is unexpected, kept,
                // and stops the loop.
                string expectedDistinct = ExpectedDistinctFor(interrupted);
                string consumedDistinct = TurnUndeadObserverRules.ConsumeAfterRecovery(outcome.Cleanup.Failures, expectedDistinct, recoveryVerified);
                RecordWrappedOutcome(outcome, owner, consumedDistinct);
                string[] unexpected = ExceptOnce(outcome.Cleanup.Failures, consumedDistinct);
                if (unexpected.Length != 0)
                {
                    stoppedOnCleanupFailure = true;
                    problems.Add(owner + ": unexpected cleanup failure; no further recording case runs: " + string.Join("; ", unexpected));
                }
                if (recordingInjectResidualBrain && residualBrainUnit == null && TurnUndeadObserverRules.MayInjectControlledFault(recoveryVerified, stoppedOnCleanupFailure))
                {
                    // Controlled residual, applied only after verified recovery: a brain the driver restored is switched
                    // off again; this probe owns its restoration and observes it.
                    residualBrainUnit = silencedUnits.FirstOrDefault(u => u != null && !u.Destroyed && u.IsBrainActive);
                    if (residualBrainUnit != null) { residualBrainUnit.IsBrainActive = false; silenced.Add(residualBrainUnit); }
                    foreach (UnitEntityData u in silencedUnits.Where(u => u != null && !u.Destroyed && !u.IsBrainActive))
                        ObserveRestorationFailure(owner + ": silenced brain of " + u.UniqueId + " not restored");
                }
                string nextRefusal = null;
                try
                {
                    slot.Begin("after " + owner, new TurnUndeadProbe("contracts"));
                    slot.Terminate("after " + owner, "not run");
                }
                catch (InvalidOperationException e) { nextRefusal = e.Message; }
                var driverRows = (JArray)((JObject)driver.Result)["abandonInterrupt"];
                var row = new JObject
                {
                    ["case"] = owner, ["interruptedDuringDeferredDestruction"] = interrupted, ["polls"] = polls,
                    ["recoveryVerified"] = recoveryVerified, ["consumed"] = NullableText(consumedDistinct),
                    ["pendingDestructionAtInterruption"] = pendingAtInterruption, ["windowObservations"] = windowObservations,
                    ["spawned"] = spawned.Length, ["framesUntilRemoved"] = framesUntilRemoved,
                    ["driverCasesStarted"] = driverRows == null ? 0 : driverRows.Count + (interrupted ? 1 : 0),
                    ["driverStoppedOnFailure"] = driver.stoppedOnCleanupFailure,
                    ["testFailure"] = outcome.TestFailure, ["isolationRestored"] = outcome.IsolationRestored,
                    ["cleanupFailures"] = Strings(outcome.Cleanup.Failures), ["unexpectedFailures"] = Strings(unexpected),
                    ["nextProbeRefusal"] = nextRefusal, ["pauseAfterRelease"] = Game.Instance.IsPaused, ["silenced"] = silencedUnits.Length,
                    ["brainsRestored"] = silencedUnits.Count(u => u != null && !u.Destroyed && u.IsBrainActive),
                    ["spawnedRemaining"] = spawned.Count(u => u != null && !u.Destroyed)
                };
                cases.Add(row);
                if (interrupt && (!interrupted || pendingAtInterruption <= 0)) problems.Add(owner + ": the driver was never interrupted with units awaiting destruction (" + windowObservations + " window observations)");
                if (outcome.IsolationRestored) problems.Add(owner + ": a genuine child cleanup failure produced a restored driver verdict");
                if (outcome.Cleanup.Failures.Count(f => string.Equals(f, expectedDistinct, StringComparison.Ordinal)) != 1) problems.Add(owner + ": the distinct cleanup failure did not reach the driver's outcome exactly once");
                if (nextRefusal == null || nextRefusal.IndexOf("isolation was not restored", StringComparison.Ordinal) < 0) problems.Add(owner + ": the next probe was not refused");
                if (!interrupt && (!driver.stoppedOnCleanupFailure || driverRows == null || driverRows.Count != 1)) problems.Add(owner + ": the driver did not stop before its second case");
                if (!interrupt && (outcome.TestFailure == null || outcome.TestFailure.IndexOf("no further case runs", StringComparison.Ordinal) < 0)) problems.Add(owner + ": the driver's verdict does not report the genuine cleanup failure");
                if (silencedUnits.Length == 0 || spawned.Length == 0) problems.Add(owner + ": no silenced brains or spawned units were observed");
                if (stoppedOnCleanupFailure) yield break;
            }
        }

        /// <summary>
        /// The recording probe's own stop rule, checked from outside through a further probe slot: its first outer
        /// case returns the expected distinct marker plus a separate cleanup failure (from that case's driver). Exactly
        /// one outer case may start, the separate failure must survive the recording probe's release into this slot's
        /// outcome as unrestored isolation, and the slot must refuse reuse. This check expects only the separate marker.
        /// </summary>
        private IEnumerable<object> AbandonInterruptRecordingStop()
        {
            Game.Instance.IsPaused = false;
            var slot = new ProbeSlot();
            childSlots.Add(slot);
            var recording = new TurnUndeadProbe("abandon-interrupt-recording") { recordingSeparateFailure = SeparateMarker };
            const string owner = "recording-with-separate-failure";
            slot.Begin(owner, recording);
            ProbeOutcome outcome = null;
            int polls = 0;
            while (outcome == null && polls++ < 4800)
            {
                outcome = slot.Poll(owner);
                if (outcome == null) yield return null;
            }
            if (outcome == null) { outcome = slot.Abandon("timed out"); problems.Add(owner + ": the recording probe did not finish"); }
            HoldWrapped(outcome, owner);
            string nextRefusal = null;
            try
            {
                slot.Begin("after " + owner, new TurnUndeadProbe("contracts"));
                slot.Terminate("after " + owner, "not run");
            }
            catch (InvalidOperationException e) { nextRefusal = e.Message; }
            var rows = (JArray)((JObject)recording.Result)["abandonInterruptRecording"];
            JObject first = rows == null || rows.Count == 0 ? null : (JObject)rows[0];
            // Built in advance: the separate failure as the recording probe forwards its first outer case's driver release.
            string separateFailure = SeparateForwarded;
            string[] other = outcome.Cleanup.Failures.Where(f => !string.Equals(f, separateFailure, StringComparison.Ordinal)).ToArray();
            result["abandonInterruptRecordingStop"] = new JObject
            {
                ["outerCasesStarted"] = recording.recordingCasesStarted, ["outerCaseRows"] = rows == null ? 0 : rows.Count,
                ["stoppedOnCleanupFailure"] = recording.stoppedOnCleanupFailure, ["testFailure"] = outcome.TestFailure,
                ["isolationRestored"] = outcome.IsolationRestored, ["cleanupFailures"] = Strings(outcome.Cleanup.Failures),
                ["nextProbeRefusal"] = nextRefusal, ["pauseAfterRelease"] = Game.Instance.IsPaused, ["firstCase"] = first
            };
            ((JObject)result["abandonInterruptRecordingStop"])["recordingProblems"] = Strings(recording.problems);
            if (other.Length != 0) ((JObject)result["abandonInterruptRecordingStop"])["otherFailures"] = Strings(other);
            // The shared, domain-tested verdict: both first-case failures, exactly the intended stop assertion, only the
            // separate failure in this slot, unrestored isolation, refused reuse, and a pending-unit interruption.
            problems.AddRange(TurnUndeadObserverRules.StopCheckProblems(recording.recordingCasesStarted, rows == null ? 0 : rows.Count,
                recording.stoppedOnCleanupFailure, recording.problems,
                first == null ? new string[0] : first["cleanupFailures"].Select(v => (string)v).ToArray(),
                outcome.Cleanup.Failures, outcome.IsolationRestored, nextRefusal,
                first != null && (bool)first["interruptedDuringDeferredDestruction"], first == null ? -1 : (int)first["pendingDestructionAtInterruption"],
                first == null ? -1 : (int)first["spawnedRemaining"], ExpectedDistinctFor(true), SeparateInCase, SeparateForwarded));
            // The separate failure is consumed only when the whole stop verdict holds; anything else is forwarded.
            string consumed;
            List<string> fault = TurnUndeadObserverRules.ControlledFaultVerdict(owner, outcome.Cleanup.Failures, separateFailure, true, out consumed);
            if (problems.Count != 0) consumed = null;
            problems.AddRange(fault);
            RecordWrappedOutcome(outcome, owner, consumed);
            ((JObject)result["abandonInterruptRecordingStop"])["consumed"] = NullableText(consumed);
            if (Game.Instance.IsPaused) ObserveRestorationFailure("the prior pause flag (false) was not restored");
        }

        /// <summary>
        /// The recording probe's stop rule for a restoration it observes after a release, checked from outside: after its
        /// first outer case a restored brain is switched off again (a controlled residual the recording probe owns). The
        /// probe must record the observation as a restoration failure in its own cleanup report and start no second case;
        /// this slot must report unrestored isolation and refuse reuse, and the probe's Release must still restore the brain.
        /// </summary>
        private IEnumerable<object> AbandonInterruptRecordingObservedStop()
        {
            Game.Instance.IsPaused = false;
            var slot = new ProbeSlot();
            childSlots.Add(slot);
            var recording = new TurnUndeadProbe("abandon-interrupt-recording") { recordingInjectResidualBrain = true };
            const string owner = "recording-with-residual-brain";
            slot.Begin(owner, recording);
            ProbeOutcome outcome = null;
            int polls = 0;
            while (outcome == null && polls++ < 4800)
            {
                outcome = slot.Poll(owner);
                if (outcome == null) yield return null;
            }
            if (outcome == null) { outcome = slot.Abandon("timed out"); problems.Add(owner + ": the recording probe did not finish"); }
            HoldWrapped(outcome, owner);
            string nextRefusal = null;
            try
            {
                slot.Begin("after " + owner, new TurnUndeadProbe("contracts"));
                slot.Terminate("after " + owner, "not run");
            }
            catch (InvalidOperationException e) { nextRefusal = e.Message; }
            var rows = (JArray)((JObject)recording.Result)["abandonInterruptRecording"];
            UnitEntityData residual = recording.residualBrainUnit;
            // The one controlled fault, identified by its unit, consumed only after the unit's brain is verified restored.
            string expected = residual == null ? null : ObservedPrefix + RecordingFirstOwner + ": silenced brain of " + residual.UniqueId + " not restored";
            bool recovered = residual != null && !residual.Destroyed && residual.IsBrainActive;
            if (residual != null && !residual.Destroyed && !residual.IsBrainActive)
            {
                // The child's Release left the brain off: this probe takes over its restoration and reports it.
                silenced.Add(residual);
                ObserveRestorationFailure(owner + ": residual brain of " + residual.UniqueId + " still off after the child's release");
            }
            string consumed;
            List<string> verdict = TurnUndeadObserverRules.ControlledFaultVerdict(owner, outcome.Cleanup.Failures, expected, recovered, out consumed);
            problems.AddRange(verdict);
            RecordWrappedOutcome(outcome, owner, consumed);
            result["abandonInterruptRecordingObservedStop"] = new JObject
            {
                ["outerCasesStarted"] = recording.recordingCasesStarted, ["outerCaseRows"] = rows == null ? 0 : rows.Count,
                ["stoppedOnCleanupFailure"] = recording.stoppedOnCleanupFailure, ["recordingProblems"] = Strings(recording.problems),
                ["residualUnit"] = NullableText(residual == null ? null : residual.UniqueId), ["residualBrainActiveAfterRelease"] = residual != null && !residual.Destroyed && residual.IsBrainActive,
                ["isolationRestored"] = outcome.IsolationRestored, ["cleanupAttempted"] = Strings(outcome.Cleanup.Attempted),
                ["cleanupFailures"] = Strings(outcome.Cleanup.Failures), ["nextProbeRefusal"] = nextRefusal, ["pauseAfterRelease"] = Game.Instance.IsPaused,
                ["expectedFault"] = NullableText(expected), ["consumed"] = NullableText(consumed), ["verdictProblems"] = Strings(verdict)
            };
            if (residual == null) problems.Add("fixture: no restored brain was available for the controlled residual");
            if (recording.recordingCasesStarted != 1 || rows == null || rows.Count != 1) problems.Add("the recording probe started " + recording.recordingCasesStarted + " outer cases after an observed restoration failure, expected exactly one");
            if (!recording.stoppedOnCleanupFailure) problems.Add("the recording probe did not stop on the observed restoration failure");
            if (expected == null || recording.problems.Count != 1 || ObservedPrefix + recording.problems[0] != expected) problems.Add("the recording probe reported other than the controlled residual: " + string.Join(" | ", recording.problems.ToArray()));
            if (outcome.IsolationRestored) problems.Add("this slot reported restored isolation after the observed failure");
            if (nextRefusal == null || nextRefusal.IndexOf("isolation was not restored", StringComparison.Ordinal) < 0) problems.Add("this slot did not refuse reuse after the observed failure");
            if (!outcome.Cleanup.Attempted.Contains("area brains")) problems.Add("the recording probe's Release did not attempt its remaining cleanup");
            if (Game.Instance.IsPaused) ObserveRestorationFailure("the prior pause flag (false) was not restored");
        }

        // ---------------------------------------------------------------- CotW registration failure boundary

        /// <summary>
        /// Drives the product's DC-calculator plan with isolated donors, and the product's complete registration
        /// (TurnUndeadBlueprints.Register, with its final whole-set validation) against a private copy of the blueprint
        /// library whose CotW paladin extra harm is replaced by an isolated donor. The private library holds every live
        /// blueprint except the Turn identities themselves, so registration reuses the real native donors and stable
        /// GUIDs without touching the live library. Each run's objects are owned by this probe from the moment
        /// registration returns, released right after the run, and checked destroyed; donor components stay live.
        /// </summary>
        private IEnumerable<object> CotwRegistrationBoundary()
        {
            Assembly product = ProductProbes.Entry().Assembly;
            Type blueprints = product.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadBlueprints", true);
            Type registryType = product.GetType("KingmakerGunslinger.Blueprints.BlueprintRegistry", true);
            Type manifestType = product.GetType("KingmakerGunslinger.Blueprints.BlueprintManifest", true);
            Type module = product.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadModule", true);
            MethodInfo plan = blueprints.GetMethod("PlanDcCalculator", Any);
            MethodInfo register = blueprints.GetMethod("Register", Any);
            MethodInfo load = manifestType.GetMethod("Load", Any);
            FieldInfo contextField = module.GetField("_context", Any);
            object context = contextField == null ? null : contextField.GetValue(null);
            if (plan == null || register == null || load == null || context == null || !CotwLoaded) { problems.Add("a product registration seam or CotW is unavailable"); yield break; }
            var steps = new JObject();
            result["registrationBoundary"] = steps;
            // Known contamination at entry stops the probe before any mutation: an instance of the fixture's private
            // calculator type that exists before this probe creates its own (left by another probe) is reported, one
            // observation per object, and is not this probe's to destroy.
            UnityEngine.Object[] foreignAtEntry = CalculatorInstances().ToArray();
            steps["entry"] = new JObject { ["calculatorInstances"] = foreignAtEntry.Length, ["foreign"] = Strings(foreignAtEntry.Select(Describe)) };
            foreach (UnityEngine.Object foreign in foreignAtEntry)
                ObserveRestorationFailure(PreexistingCalculatorObservation(Describe(foreign)));
            // The live registration this probe must leave intact, read at entry and checked at entry, after every
            // complete registration and at the end: identities resolvable, DC summary, extra route, Turn text.
            object liveSet = set;
            var liveIdentities = new List<BlueprintScriptableObject> { Feat, Fleeing };
            foreach (object source in (Array)Member(liveSet, "Sources"))
                foreach (string role in new[] { "Direct", "MenuChild", "ExtraMenuChild" })
                {
                    var ability = (BlueprintAbility)Member(source, role);
                    if (ability != null) liveIdentities.Add(ability);
                }
            var liveExtraChild = (BlueprintAbility)Member(SourceOf("Paladin"), "ExtraMenuChild");
            var liveExtraDirect = RouteAction(CotwPaladinExtraHarm, "Direct");
            string extraDirectTextKey = "KMG.TurnUndead." + CotwPaladinExtraHarm + "." + CotwPaladinExtraResource;

            // Observe real pack failures before applying a control to a private view. An actual read failure
            // must go to the cleanup ledger even when it matches the control requested by the wrapper.
            var packInputs = LiveTurnTextInputs();
            var readable = TurnTextPacks(packInputs, out List<string> unreadablePacks);
            var textBefore = TurnTexts(readable);
            List<string> entryPacks = readable.Select(pack => pack.Key).ToList();
            List<string> packs = entryPacks;
            List<string> requiredKeys = RequiredTurnTextKeys(liveSet);
            List<string> baselineFailures = EntryTurnTextFailures(textBefore, packs, unreadablePacks, requiredKeys);
            var view = new Dictionary<string, string>(textBefore, StringComparer.Ordinal);
            if (registrationUnreadableBaseline && baselineFailures.Count == 0 && packs.Contains("CurrentPack"))
            {
                // Plant this fault in the private baseline before trying the wrapper's deliberate unreadable control.
                var privatePacks = TurnTextPacks(UnreadableInput(packInputs, "CurrentPack"), out unreadablePacks);
                view = TurnTexts(privatePacks);
                packs = privatePacks.Select(pack => pack.Key).ToList();
                baselineFailures = EntryTurnTextFailures(view, packs, unreadablePacks, requiredKeys);
                appliedRegistrationUnreadableBaseline = true;
            }
            foreach (string failure in baselineFailures) ObserveRestorationFailure(failure);

            if (baselineFailures.Count == 0)
            {
                if (registrationEmptyTextBaseline)
                {
                    view.Clear();
                    appliedRegistrationTextFault = EmptyTextBaselineObservation;
                }
                else if (registrationBaselineMissingKey != null)
                {
                    string pack = packs.FirstOrDefault(name => view.ContainsKey(name + "/" + registrationBaselineMissingKey));
                    if (pack != null && view.Remove(pack + "/" + registrationBaselineMissingKey))
                        appliedRegistrationTextFault = MissingTextKeyObservation(registrationBaselineMissingKey, pack);
                }
                else if (registrationConflictingKey != null && packs.Count > 1)
                {
                    string key = packs[0] + "/" + registrationConflictingKey;
                    if (view.TryGetValue(key, out string previous) && previous != ConflictingValueControl &&
                        packs.Skip(1).All(pack => view.ContainsKey(pack + "/" + registrationConflictingKey)))
                    {
                        view[key] = ConflictingValueControl;
                        appliedRegistrationTextFault = ConflictingTextValueObservation(registrationConflictingKey, packs);
                    }
                }
                else if (registrationUnreadablePack != null && packs.Contains(registrationUnreadablePack))
                {
                    // The baseline proved this pack readable. Only the private reader input gets a null dictionary.
                    var controlledPacks = TurnTextPacks(UnreadableInput(packInputs, registrationUnreadablePack), out unreadablePacks);
                    view = TurnTexts(controlledPacks);
                    packs = controlledPacks.Select(pack => pack.Key).ToList();
                    appliedRegistrationTextFault = UnreadablePackObservation(registrationUnreadablePack);
                }
            }
            var entry = (JObject)steps["entry"];
            entry["turnTextKeys"] = view.Count;
            entry["requiredTurnTextKeys"] = requiredKeys.Count;
            entry["localizationPacks"] = Strings(packs);
            entry["unreadableLocalizationPacks"] = Strings(unreadablePacks);
            entry["localizationBaselineFailures"] = Strings(baselineFailures);
            entry["appliedLocalizationFault"] = NullableText(appliedRegistrationTextFault);
            if (appliedRegistrationTextFault != null)
                foreach (string failure in EntryTurnTextFailures(view, packs, unreadablePacks, requiredKeys))
                    ObserveRestorationFailure(failure);
            Func<JObject> liveState = () =>
            {
                Dictionary<string, string> textNow = TurnTexts(out List<string> unreadableNow);
                var actions = new JArray();
                foreach (BlueprintScriptableObject identity in liveIdentities)
                    actions.Add(identity.name + "=" + identity.AssetGuid + (ReferenceEquals(ResourcesLibrary.TryGetBlueprint<BlueprintScriptableObject>(identity.AssetGuid), identity) ? "" : " (not resolvable)"));
                return new JObject
                {
                    ["moduleStatus"] = (string)module.GetProperty("Status", Any).GetValue(null, null),
                    ["feat"] = Feat.AssetGuid, ["fleeing"] = Fleeing.AssetGuid,
                    ["dcSummary"] = (string)Member(liveSet, "DcSummary"), ["extraRouteStatus"] = (string)Member(liveSet, "ExtraRouteStatus"),
                    ["turnTextKeys"] = textNow.Count, ["unreadableLocalizationPacks"] = Strings(unreadableNow),
                    ["turnTextChanged"] = Strings(textBefore.Keys.Union(textNow.Keys).Where(k => { string a, b; textBefore.TryGetValue(k, out a); textNow.TryGetValue(k, out b); return a != b; })),
                    ["identities"] = actions
                };
            };
            Action<string, JObject> observeLive = (stage, state) =>
            {
                if (Feat.AssetGuid != "fd2d5083cb294a9396c390e8d39f4efd" || liveIdentities.Count != 11 || state["identities"].Any(a => ((string)a).EndsWith("(not resolvable)")))
                    ObserveRestorationFailure(stage + ": a live Turn identity is not resolvable: " + state["identities"].ToString(Newtonsoft.Json.Formatting.None));
                if ((string)state["dcSummary"] != "cleric:progression,paladin:progression,hospitaler:progression,empyreal:progression" || (string)state["extraRouteStatus"] != "present")
                    ObserveRestorationFailure(stage + ": the live registration changed: " + state["dcSummary"] + "; " + state["extraRouteStatus"]);
                if (stage != "entry")
                    foreach (JToken pack in state["unreadableLocalizationPacks"])
                        ObserveRestorationFailure(stage + ": localization pack " + (string)pack + " became unreadable");
                if (state["turnTextChanged"].Any()) ObserveRestorationFailure(stage + ": live Turn text changed: " + string.Join(", ", state["turnTextChanged"].Select(v => (string)v).ToArray()));
            };
            observeLive("entry", liveState());
            // Extra-route objects at entry must all belong to the live registration's extra child (the child or an object
            // reachable from it); any other was left by another probe: reported, one observation per object.
            List<UnityEngine.Object> extraAtEntry = ExtraRouteObjects();
            var unreadableExtra = new List<string>();
            HashSet<UnityEngine.Object> liveExtraOwned = liveExtraChild == null ? new HashSet<UnityEngine.Object>() : ReachableObjects(liveExtraChild, unreadableExtra);
            // An ownership that cannot be read completely is unknown, so it is treated as unrestored.
            foreach (string unreadable in unreadableExtra) ObserveRestorationFailure("entry: the live extra child's objects could not be read completely: " + unreadable);
            UnityEngine.Object[] foreignExtra = extraAtEntry.Where(o => !liveExtraOwned.Contains(o)).ToArray();
            ((JObject)steps["entry"])["extraRouteObjects"] = extraAtEntry.Count;
            ((JObject)steps["entry"])["extraRouteObjectsOfLiveChild"] = extraAtEntry.Count - foreignExtra.Length;
            foreach (UnityEngine.Object foreign in foreignExtra)
                ObserveRestorationFailure(ForeignExtraObservation(Describe(foreign)));
            // The one entry stop, after every independent read-only check above.
            if (stoppedOnCleanupFailure) { steps["stoppedAfter"] = "entry"; yield break; }
            Func<BlueprintAbility, string, BlueprintAbility> isolatedDonor = (source, name) =>
            {
                BlueprintAbility copy = UnityEngine.Object.Instantiate(source);
                copy.name = "KmgTurnUndeadIsolated_" + name;
                isolatedObjects.Add(copy);
                return copy;
            };
            Func<BlueprintAbility, BlueprintAbility> withSecondDc = donor =>
            {
                var second = (ContextCalculateAbilityParamsBasedOnClass)FreshComponent(typeof(ContextCalculateAbilityParamsBasedOnClass), donor.name + "_SecondDc");
                donor.ComponentsArray = donor.ComponentsArray.Concat(new BlueprintComponent[] { second }).ToArray();
                return donor;
            };
            Func<object, JObject> describePlan = value =>
            {
                string status = (string)Member(value, "Status");
                var create = (Func<BlueprintComponent>)Member(value, "Create");
                BlueprintComponent component = create();
                isolatedObjects.Add(component);
                StatType stat;
                bool fixedStat;
                string[] classes = CalculatorShape(component, out stat, out fixedStat);
                return new JObject { ["status"] = status, ["calculator"] = component.GetType().Name, ["classes"] = new JArray(classes ?? new string[0]), ["stat"] = stat.ToString() };
            };

            // ---- core source calculator plan (cleric): healthy, drifted, strict, and an unrelated calculator with the same simple name
            object clericContract = Member(SourceOf("Cleric"), "Contract");
            var clericHarm = Blueprint<BlueprintAbility>(ExpectedSources[0].NativeHarm);
            var clericClass = Blueprint<BlueprintCharacterClass>(ClericClass);
            JObject healthyCore = describePlan(plan.Invoke(null, new object[] { clericContract, "IsolatedCleric", isolatedDonor(clericHarm, "HealthyCleric"), clericClass, true }));
            JObject driftCore = describePlan(plan.Invoke(null, new object[] { clericContract, "IsolatedCleric", withSecondDc(isolatedDonor(clericHarm, "DriftCleric")), clericClass, true }));
            string strictCore = null;
            try { plan.Invoke(null, new object[] { clericContract, "IsolatedCleric", withSecondDc(isolatedDonor(clericHarm, "StrictCleric")), clericClass, false }); }
            catch (TargetInvocationException e) { strictCore = e.InnerException == null ? e.Message : e.InnerException.Message; }
            // The same simple name is insufficient to identify the installed calculator contract.
            BlueprintAbility copyFailureDonor = isolatedDonor(clericHarm, "CopyFailureCleric");
            var unconfigurable = (BlueprintComponent)FreshComponent(typeof(KmgLoaderCompatHarness.CopyFailure.ContextCalculateAbilityParamsBasedOnClasses), "CopyFailureCleric_Dc");
            copyFailureDonor.ComponentsArray = copyFailureDonor.ComponentsArray.Where(c => !(c is ContextAbilityParamsCalculator)).Concat(new[] { unconfigurable }).ToArray();
            // Before the copy check exactly one instance may exist, this probe's own donor calculator; any other instance
            // is reported (one observation per object) and stops the probe before the copy attempt.
            UnityEngine.Object[] calculatorsBefore = CalculatorInstances().ToArray();
            int unconfigurableBefore = calculatorsBefore.Length;
            UnityEngine.Object[] foreignBefore = calculatorsBefore.Where(value => value != (UnityEngine.Object)unconfigurable).ToArray();
            foreach (UnityEngine.Object foreign in foreignBefore)
                ObserveRestorationFailure("copy configuration: calculator instances " + unconfigurableBefore + " before the copy check, expected 1: " + Describe(foreign) + " is not this probe's donor calculator");
            if (unconfigurableBefore != 1 && foreignBefore.Length == 0)
                ObserveRestorationFailure("copy configuration: calculator instances " + unconfigurableBefore + " before the copy check, expected 1");
            if (stoppedOnCleanupFailure)
            {
                steps["coreCalculator"] = new JObject { ["copyConfigurationFailure"] = new JObject { ["calculatorInstancesBefore"] = unconfigurableBefore, ["copyAttempted"] = false } };
                steps["stoppedAfter"] = "copy configuration (before the copy attempt)";
                yield break;
            }
            JObject copyFailureCore = describePlan(plan.Invoke(null, new object[] { clericContract, "IsolatedCleric", copyFailureDonor, clericClass, true }));
            if (registrationInjectCalculatorLeak)
            {
                // Controlled leak for the registration stop check: one more instance of the calculator type, fixture-owned.
                injectedLeak = FreshComponent(typeof(KmgLoaderCompatHarness.CopyFailure.ContextCalculateAbilityParamsBasedOnClasses), "InjectedCalculatorLeak");
            }
            int unconfigurableAfter = CalculatorInstances().Count();
            copyFailureCore["calculatorInstancesBefore"] = unconfigurableBefore;
            copyFailureCore["calculatorInstancesAfter"] = unconfigurableAfter;
            copyFailureCore["sameNameContractChecked"] = true;
            copyFailureCore["donorCalculatorLive"] = unconfigurable != null;
            steps["coreCalculator"] = new JObject { ["healthy"] = healthyCore, ["drift"] = driftCore, ["strictModeRefusal"] = strictCore, ["copyConfigurationFailure"] = copyFailureCore };
            string[] cotwClasses = new[] { ClericClass }.Concat(CotwProgressionClasses).ToArray();
            if ((string)healthyCore["status"] != "progression" || !healthyCore["classes"].Select(c => (string)c).SequenceEqual(cotwClasses))
                problems.Add("a healthy cleric donor did not keep its CotW channel progression: " + healthyCore.ToString(Newtonsoft.Json.Formatting.None));
            if (!((string)driftCore["status"]).StartsWith("fallback") || (string)driftCore["calculator"] != "ContextCalculateAbilityParamsBasedOnClass" ||
                !driftCore["classes"].Select(c => (string)c).SequenceEqual(new[] { ClericClass }) || (string)driftCore["stat"] != "Charisma")
                problems.Add("a drifted cleric donor did not fall back to the cleric level with a report: " + driftCore.ToString(Newtonsoft.Json.Formatting.None));
            if (strictCore == null || strictCore.IndexOf("2 DC calculators", StringComparison.Ordinal) < 0) problems.Add("the strict plan did not refuse the drifted donor: " + strictCore);
            if (!((string)copyFailureCore["status"]).StartsWith("fallback: unsupported DC calculator ", StringComparison.Ordinal))
                problems.Add("an unrelated calculator with CotW's simple name did not fall back with a report: " + copyFailureCore.ToString(Newtonsoft.Json.Formatting.None));
            if (unconfigurableAfter != unconfigurableBefore) ObserveRestorationFailure("copy configuration: calculator instances " + unconfigurableBefore + " -> " + unconfigurableAfter);
            if (unconfigurable == null) ObserveRestorationFailure("copy configuration: the donor calculator was destroyed");
            if (stoppedOnCleanupFailure) { steps["stoppedAfter"] = "copy configuration"; yield break; }
            yield return null;

            // ---- complete registration in a private library, per isolated extra-harm donor
            var liveExtraHarm = Blueprint<BlueprintAbility>(CotwPaladinExtraHarm);
            var paladinClass = Blueprint<BlueprintCharacterClass>(ExpectedSources[1].ClassGuid);
            var nativeFlight = Blueprint<BlueprintBuff>("1265c0b27ef559c4e980a900dfc68d1e");
            Dictionary<string, BlueprintScriptableObject> liveEntries = ResourcesLibrary.LibraryObject.BlueprintsByAssetId;
            object manifest = load.Invoke(null, new object[] { ProductProbes.Entry().Path });
            object logger = Member(context, "Logger");
            int extraObjectsLive = ExtraRouteObjectCount();
            var runs = new JObject();
            steps["fullRegistration"] = runs;
            var row0 = new JObject();
            steps["donorCalculatorClasses"] = row0;
            int registrationsStarted = 0;
            string[] cases = mode == "provider-fallback-localization" ? new[] {
                "sharedFallbackCollision", "doubleFallbackCollision", "acquiredTextCollision", "malformedShippedPool" } :
                mode == "provider-v8-base-text" ? new[] { "ordinaryBaseDescription", "baseExtraDescription", "clericAcquiredDescription" } :
                (mode == "provider-v10-private" || mode == "provider-v11-private") ? new[] { "healthy", "extraDirectCollision" } :
                mode == "provider-v9-private-edges" ? new[] { "healthy", "changedPool", "brokenOrdinaryPayment", "ordinaryBaseDescription" } :
                new[] { "healthy", "duplicateFx", "virtualPayment", "customWithoutCalculator", "brokenOrdinaryPayment", "singleClassDc", "noDc", "twoDc", "sameNameClass", "reorderedClasses", "archetypeRestriction", "unidentifiedArchetype", "registryCollision", "changedPool", "wrongHealPool", "invalidHealPool", "acquiredTextCollision",
                "extraDirectCollision", "externalChildCollision", "externalDirectCollision", "nullDonorGuid",
                "malformedShippedPool", "baseExtraDescription", "clericAcquiredDescription" };
            foreach (string kind in cases)
            {
                BlueprintAbility donor = isolatedDonor(liveExtraHarm, "Extra_" + kind);
                BlueprintAbility changedExtraHeal = null, independentExtraPoolDonor = null;
                if (kind == "changedPool")
                {
                    changedExtraHeal = isolatedDonor(Blueprint<BlueprintAbility>("f90d7ae6ed8b480cb72a93689bb8d88d"), "Extra_ChangedHeal");
                    var differentPool = Blueprint<BlueprintAbilityResource>(ExpectedSources.Single(source => source.Kind == "Cleric").Resource);
                    independentExtraPoolDonor = isolatedDonor(liveExtraHarm, "Independent_ExtraPool");
                    independentExtraPoolDonor.Parent = null;
                    typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any)
                        .SetValue(independentExtraPoolDonor, "1498781efa3f4edf8245c7278b93bea0");
                    foreach (var extra in new[] { donor, changedExtraHeal })
                    {
                        var original = extra.GetComponent<AbilityResourceLogic>();
                        var payment = UnityEngine.Object.Instantiate(original);
                        payment.name = "KmgTurnUndeadIsolated_Extra_ChangedPool_Payment";
                        payment.RequiredResource = differentPool;
                        isolatedObjects.Add(payment);
                        extra.ComponentsArray = extra.ComponentsArray.Select(value => value == original ? payment : value).ToArray();
                    }
                }
                else if (kind == "virtualPayment" || kind == "customWithoutCalculator" || kind == "acquiredTextCollision")
                {
                    var original = donor.GetComponent<AbilityResourceLogic>();
                    var payment = kind != "customWithoutCalculator" ? (AbilityResourceLogic)ScriptableObject.CreateInstance<FixtureOneUsePayment>() :
                        ScriptableObject.CreateInstance<AbilityResourceLogic>();
                    payment.name = "KmgTurnUndeadIsolated_Extra_" + kind;
                    payment.RequiredResource = original.RequiredResource;
                    payment.IsSpendResource = true;
                    payment.CostIsCustom = kind == "customWithoutCalculator";
                    payment.Amount = payment.CostIsCustom ? 1 : 0;
                    isolatedObjects.Add(payment);
                    donor.ComponentsArray = donor.ComponentsArray.Where(value => value != original &&
                        !(value is IAbilityResourceCostCalculator)).Concat(new BlueprintComponent[] { payment }).ToArray();
                }
                else if (kind == "duplicateFx")
                {
                    Kingmaker.UnitLogic.Abilities.Components.Base.AbilitySpawnFx fx = donor.ComponentsArray.OfType<Kingmaker.UnitLogic.Abilities.Components.Base.AbilitySpawnFx>().First();
                    var second = UnityEngine.Object.Instantiate(fx);
                    second.name = "KmgTurnUndeadIsolated_Extra_duplicateFx_SecondFx";
                    isolatedObjects.Add(second);
                    donor.ComponentsArray = donor.ComponentsArray.Concat(new BlueprintComponent[] { second }).ToArray();
                }
                else if (kind == "singleClassDc" || kind == "noDc")
                {
                    var kept = donor.ComponentsArray.Where(c => !(c is ContextAbilityParamsCalculator)).ToList();
                    if (kind == "singleClassDc")
                    {
                        var single = (ContextCalculateAbilityParamsBasedOnClass)FreshComponent(typeof(ContextCalculateAbilityParamsBasedOnClass), "Extra_singleClassDc_Dc");
                        single.CharacterClass = paladinClass;
                        single.StatType = StatType.Charisma;
                        single.UseKineticistMainStat = false;
                        kept.Add(single);
                    }
                    donor.ComponentsArray = kept.ToArray();
                }
                else if (kind == "twoDc") withSecondDc(donor);
                else if (kind == "sameNameClass" || kind == "reorderedClasses" || kind == "archetypeRestriction" || kind == "unidentifiedArchetype")
                {
                    // A private copy of the donor's CotW calculator (the live component is never touched), then one change.
                    BlueprintComponent live = donor.ComponentsArray.Single(c => c is ContextAbilityParamsCalculator);
                    BlueprintComponent copy = UnityEngine.Object.Instantiate(live);
                    copy.name = "KmgTurnUndeadIsolated_Extra_" + kind + "_Dc";
                    isolatedObjects.Add(copy);
                    FieldInfo classField = copy.GetType().GetField("CharacterClasses", Any);
                    var classes = (BlueprintCharacterClass[])classField.GetValue(copy);
                    if (kind == "sameNameClass")
                    {
                        // A different class identity carrying the genuine Holy Vindicator's asset name.
                        var impostor = Fresh<BlueprintCharacterClass>("SameNameClass");
                        int index = Array.FindIndex(classes, c => c != null && c.AssetGuid == CotwProgressionClasses[0]);
                        impostor.name = classes[index].name;
                        typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any).SetValue(impostor, "kmgturnundeadsamenameclass000001");
                        classes = classes.ToArray();
                        classes[index] = impostor;
                    }
                    else if (kind == "reorderedClasses") classes = classes.Reverse().ToArray();
                    else
                    {
                        // archetypeRestriction: an identified restriction; unidentifiedArchetype: one whose asset GUID is empty.
                        var archetype = Fresh<BlueprintArchetype>(kind == "archetypeRestriction" ? "ArchetypeRestriction" : "UnidentifiedArchetype");
                        typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any).SetValue(archetype, kind == "archetypeRestriction" ? "kmgturnundeadarchetype0000000001" : "");
                        copy.GetType().GetField("archetypes", Any).SetValue(copy, new[] { archetype });
                    }
                    classField.SetValue(copy, classes);
                    donor.ComponentsArray = donor.ComponentsArray.Select(c => ReferenceEquals(c, live) ? copy : c).ToArray();
                    row0[kind] = new JArray(classes.Select(c => (object)(c.name + " " + c.AssetGuid)).ToArray());
                }

                var baseline = new Dictionary<string, BlueprintScriptableObject>(liveEntries);
                foreach (var identity in liveIdentities.Concat(TurnIdentities()).Distinct())
                    if (baseline.TryGetValue(identity.AssetGuid, out var existing) && ReferenceEquals(existing, identity))
                        baseline.Remove(identity.AssetGuid);
                baseline[CotwPaladinExtraHarm] = donor;
                BlueprintAbility brokenOrdinaryDonor = null;
                if (kind == "brokenOrdinaryPayment")
                {
                    var original = Blueprint<BlueprintAbility>(TurnChannelFixture.PaladinDonor);
                    brokenOrdinaryDonor = isolatedDonor(original, "OrdinaryPaladinMissingPayment");
                    brokenOrdinaryDonor.ComponentsArray = brokenOrdinaryDonor.ComponentsArray.Where(value =>
                        !(value is AbilityResourceLogic)).ToArray();
                    baseline[original.AssetGuid] = brokenOrdinaryDonor;
                }
                if (changedExtraHeal != null)
                {
                    baseline[changedExtraHeal.AssetGuid] = changedExtraHeal;
                    baseline[independentExtraPoolDonor.AssetGuid] = independentExtraPoolDonor;
                }
                var idField = typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any);
                BlueprintFeature PrivateGrant(string name, string id, BlueprintAbility acquired)
                {
                    var feature = Fresh<BlueprintFeature>(name);
                    idField.SetValue(feature, id);
                    var grant = (AddFacts)FreshComponent(typeof(AddFacts), name + "_AddFacts");
                    grant.Facts = new BlueprintUnitFact[] { acquired };
                    feature.ComponentsArray = new BlueprintComponent[] { grant };
                    baseline[id] = feature;
                    return feature;
                }
                var extraOnly = default(BlueprintFeature);
                var independentGrant = independentExtraPoolDonor == null ? null :
                    PrivateGrant("IndependentExtraPoolGrant", "42716cb3c27e4d6fb71adbf193fe1a10", independentExtraPoolDonor);
                var ordinaryHarmGrant = brokenOrdinaryDonor == null ? null :
                    PrivateGrant("PrivateOrdinaryHarmOnly", "42716cb3c27e4d6fb71adbf193fe1a11", brokenOrdinaryDonor);
                var ordinaryHealGrant = brokenOrdinaryDonor == null ? null :
                    PrivateGrant("PrivateOrdinaryHealOnly", "42716cb3c27e4d6fb71adbf193fe1a12", Blueprint<BlueprintAbility>("6670f0f21a1d7f04db2b8b115e8e6abf"));
                var secondaryCleric = default(BlueprintFeature);
                var nullDonor = default(BlueprintAbility);
                var privateClericHeal = default(BlueprintAbility);
                var originalCleric = Blueprint<BlueprintAbility>(TurnChannelFixture.ClericHarm);
                var extraOwnerGrant = PrivateGrant("PrivateClonedExtraDonor", "0a4bf46235234f56bc241f1688087d04",
                    donor);
                if (kind == "nullDonorGuid")
                {
                    nullDonor = isolatedDonor(originalCleric, "RejectedNullGuidChannel");
                    idField.SetValue(nullDonor, null);
                    nullDonor.Parent = null;
                    secondaryCleric = PrivateGrant("PrivateSecondaryCleric", "90a90cd59f18483d8d516e455c28c861",
                        originalCleric);
                }
                if (kind == "malformedShippedPool")
                {
                    var broken = isolatedDonor(originalCleric, "MalformedShippedCleric");
                    var payment = UnityEngine.Object.Instantiate(broken.GetComponent<AbilityResourceLogic>());
                    isolatedObjects.Add(payment);
                    var malformedPool = Fresh<BlueprintAbilityResource>("MalformedShippedPool");
                    idField.SetValue(malformedPool, "malformed-stock-payment-pool");
                    payment.RequiredResource = malformedPool;
                    broken.ComponentsArray = broken.ComponentsArray.Select(value =>
                        value is AbilityResourceLogic ? payment : value).ToArray();
                    baseline[broken.AssetGuid] = broken;
                    secondaryCleric = PrivateGrant("RejectedShippedCleric", "90a90cd59f18483d8d516e455c28c861",
                        broken);
                }
                if (kind == "clericAcquiredDescription" || kind == "doubleFallbackCollision")
                {
                    var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.ClericHeal);
                    privateClericHeal = isolatedDonor(heal, "PrivateClericHealTwo");
                    var payment = UnityEngine.Object.Instantiate(heal.GetComponent<AbilityResourceLogic>());
                    isolatedObjects.Add(payment);
                    payment.Amount = 2;
                    privateClericHeal.ComponentsArray = privateClericHeal.ComponentsArray.Select(value =>
                        value is AbilityResourceLogic ? payment : value).ToArray();
                    baseline[heal.AssetGuid] = privateClericHeal;
                    secondaryCleric = PrivateGrant("PrivateClericHealOnly", "90a90cd59f18483d8d516e455c28c861",
                        privateClericHeal);
                }
                bool privateOracle = kind == "acquiredTextCollision" || kind == "externalChildCollision" ||
                    kind == "externalDirectCollision" || kind == "nullDonorGuid" || kind == "malformedShippedPool" ||
                    kind == "baseExtraDescription" || kind == "clericAcquiredDescription" ||
                    kind == "sharedFallbackCollision" || kind == "doubleFallbackCollision" || kind == "ordinaryBaseDescription";
                var wrapperOnly = default(BlueprintFeature);
                var testWrapper = default(BlueprintAbility);
                var occupant = default(BlueprintAbility);
                var externalDirect = RouteAction(OracleHarm, "Direct");
                var externalChild = RouteAction(OracleHarm, "Child");
                const string localGrantId = "f616e66b7aa24f9fb7cab635d6aa6999";
                bool testHealPool = kind == "wrongHealPool" || kind == "invalidHealPool";
                if (testHealPool)
                {
                    string healId = "f90d7ae6ed8b480cb72a93689bb8d88d";
                    var displaced = isolatedDonor(Blueprint<BlueprintAbility>(healId), "Extra_DisplacedHeal");
                    var originalPayment = displaced.GetComponent<AbilityResourceLogic>();
                    var payment = UnityEngine.Object.Instantiate(originalPayment);
                    isolatedObjects.Add(payment);
                    if (kind == "wrongHealPool")
                        payment.RequiredResource = Blueprint<BlueprintAbilityResource>(ExpectedSources[0].Resource);
                    else
                    {
                        var badPool = Fresh<BlueprintAbilityResource>("MalformedExtraHealPool");
                        idField.SetValue(badPool, "malformed-resource-identity");
                        payment.RequiredResource = badPool;
                    }
                    displaced.Parent = null;
                    displaced.ComponentsArray = displaced.ComponentsArray.Select(value => value == originalPayment ? payment : value).ToArray();
                    baseline[healId] = displaced;
                    extraOnly = PrivateGrant("DisplacedExtraHealOnly", localGrantId, displaced);
                }
                if (kind == "registryCollision")
                {
                    occupant = Fresh<BlueprintAbility>("Extra_registryCollision_Placeholder");
                    baseline[liveExtraChild.AssetGuid] = occupant;
                }
                if (kind == "extraDirectCollision")
                {
                    occupant = Fresh<BlueprintAbility>("ExtraDirect_Occupant");
                    baseline[liveExtraDirect.AssetGuid] = occupant;
                    testWrapper = Fresh<BlueprintAbility>("ExtraFixtureWrapper");
                    idField.SetValue(testWrapper, "e6e329b0cb5349398dcbaba30bc74499");
                    baseline.Add(testWrapper.AssetGuid, testWrapper);
                    var variants = (AbilityVariants)FreshComponent(typeof(AbilityVariants), "ExtraFixtureVariants");
                    variants.Variants = new[] { donor };
                    testWrapper.ComponentsArray = new BlueprintComponent[] { variants };
                    donor.Parent = testWrapper;
                    wrapperOnly = PrivateGrant("ExtraWrapperOnly", ExpectedSources[1].Feature, testWrapper);
                    extraOnly = PrivateGrant("ExtraDirectOnly", localGrantId, donor);
                }
                if (privateOracle)
                {
                    baseline.Remove(externalDirect.AssetGuid);
                    baseline.Remove(externalChild.AssetGuid);
                    if (kind == "externalChildCollision" || kind == "externalDirectCollision")
                    {
                        occupant = Fresh<BlueprintAbility>("OracleAction_Occupant");
                        baseline[kind == "externalChildCollision" ? externalChild.AssetGuid : externalDirect.AssetGuid] = occupant;
                    }
                }
                var entries = new Dictionary<string, BlueprintScriptableObject>(baseline);
                var library = Fresh<LibraryScriptableObject>("Library_" + kind);
                typeof(LibraryScriptableObject).GetField("m_AllBlueprints", Any).SetValue(library, new List<BlueprintScriptableObject>());
                SetAutoProperty(library, "BlueprintsByAssetId", entries);
                object registry = Activator.CreateInstance(registryType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new object[] { library, manifest, logger }, null);
                var donorComponents = new HashSet<BlueprintComponent>(donor.ComponentsArray.Concat(liveExtraHarm.ComponentsArray).Concat(nativeFlight.ComponentsArray)
                    .Concat(ExpectedSources.SelectMany(e => Blueprint<BlueprintAbility>(e.NativeHarm).ComponentsArray)).Where(c => c != null));
                if (changedExtraHeal != null) donorComponents.UnionWith(changedExtraHeal.ComponentsArray.Where(c => c != null));

                // Turn-named objects alive before this run: anything new and alive after the run's release that is not in the
                // registration result (for example partial objects a refused factory allocated) is found by this census.
                var turnBefore = new HashSet<UnityEngine.Object>(TurnObjects());
                object isolatedSet = null;
                string thrown = null;
                var row = new JObject { ["donor"] = donor.name };
                bool invoked = false;
                Func<object> invoke = () =>
                {
                    invoked = true;
                    steps["registrationsStarted"] = ++registrationsStarted;
                    if (privateOracle)
                    {
                        const string acquiredStem = "KMG_TurnUndead_PaladinExtra_MenuChild.Acquired";
                        const string extraStem = "KMG.TurnUndead.PaladinExtra";
                        const string foreign = "private description conflict";
                        const string fallback = "KMG.TurnUndead.AcquiredChannel.Description";
                        const string ordinaryBase = "KMG.TurnUndead.Cleric";
                        var current = LocalizationManager.CurrentPack.Strings;
                        var fast = LocalizationManager.CurrentPackFast.Strings;
                        if (kind == "ordinaryBaseDescription")
                        {
                            current.Remove(ordinaryBase + ".Description");
                            current.Remove(ordinaryBase + ".Name");
                            fast.Remove(ordinaryBase + ".Name");
                            fast[ordinaryBase + ".Description"] = foreign;
                        }
                        string conflict = kind == "acquiredTextCollision" ? acquiredStem + ".Description" :
                            kind == "baseExtraDescription" ? extraStem + ".Description" :
                            (kind == "clericAcquiredDescription" || kind == "doubleFallbackCollision") ?
                            TurnChannelFixture.ClericAcquiredConflictKey : null;
                        string vacantName = kind == "baseExtraDescription" ? extraStem + ".Name" :
                            kind == "acquiredTextCollision" ? acquiredStem + ".Name" : null;
                        if (vacantName != null)
                        {
                            current.Remove(vacantName);
                            fast.Remove(vacantName);
                        }
                        if (conflict != null) current[conflict] = fast[conflict] = foreign;
                        bool fallbackCollision = kind == "sharedFallbackCollision" || kind == "doubleFallbackCollision";
                        if (fallbackCollision)
                        {
                            current.Remove(fallback);
                            fast[fallback] = "foreign description in second pack only";
                        }

                        Type route = blueprints.Assembly.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadChannelRoute", true);
                        var oracle = Blueprint<BlueprintFeature>(OracleRevelation);
                        var channel = Blueprint<BlueprintAbility>(OracleHarm);
                        object Declaration(BlueprintFeature source, BlueprintAbility ability)
                        {
                            return Activator.CreateInstance(route, Any, null,
                                new object[] { source, ability, ability.Parent, Array.Empty<BlueprintUnitFact>() }, null);
                        }
                        var declarations = new List<object> { Declaration(oracle, channel) };
                        if (nullDonor != null) declarations.Add(Declaration(secondaryCleric, nullDonor));
                        if (kind == "malformedShippedPool")
                            declarations.Add(Declaration(secondaryCleric, (BlueprintAbility)entries[originalCleric.AssetGuid]));
                        Array registeredPaths = Array.CreateInstance(route, declarations.Count);
                        for (int i = 0; i < declarations.Count; i++) registeredPaths.SetValue(declarations[i], i);
                        object registered = blueprints.GetMethod("RegisterWithProviders", Any).Invoke(null, new object[] { library, registry, registeredPaths });
                        if (conflict != null)
                            row["conditionalTextRolledBack"] = current[conflict] == foreign &&
                                fast[conflict] == foreign && (vacantName == null ||
                                !current.ContainsKey(vacantName) && !fast.ContainsKey(vacantName));
                        if (kind == "clericAcquiredDescription" || fallbackCollision)
                        {
                            var direct = (BlueprintAbility)entries[Direct("Cleric").AssetGuid];
                            row["clericFallback"] = direct.Description;
                        }
                        if (fallbackCollision)
                            row["fallbackRolledBack"] = !current.ContainsKey(fallback) &&
                                fast[fallback] == "foreign description in second pack only";
                        if (kind == "ordinaryBaseDescription")
                        {
                            row["ordinaryTextRolledBack"] = !current.ContainsKey(ordinaryBase + ".Description") &&
                                !current.ContainsKey(ordinaryBase + ".Name") && !fast.ContainsKey(ordinaryBase + ".Name") &&
                                fast[ordinaryBase + ".Description"] == foreign;
                            row["clericFallback"] = ((BlueprintAbility)entries[Direct("Cleric").AssetGuid]).Description;
                        }
                        return registered;
                    }
                    if (kind != "changedPool") return register.Invoke(null, new object[] { library, registry });
                    Type routeType = blueprints.Assembly.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadChannelRoute", true);
                    var representations = new[] { donor, changedExtraHeal, independentExtraPoolDonor };
                    Array routes = Array.CreateInstance(routeType, representations.Length);
                    var paladin = Blueprint<BlueprintFeature>(ExpectedSources[1].Feature);
                    for (int i = 0; i < representations.Length; i++)
                        routes.SetValue(Activator.CreateInstance(routeType, Any, null,
                            new object[] { i < 2 ? paladin : independentGrant, representations[i], representations[i].Parent, Array.Empty<BlueprintUnitFact>() }, null), i);
                    row["registryDonors"] = new JArray(representations.Select(ability => ability.AssetGuid));
                    row["changedPool"] = donor.GetComponent<AbilityResourceLogic>().RequiredResource.AssetGuid;
                    return blueprints.GetMethod("RegisterWithProviders", Any).Invoke(null, new object[] { library, registry, routes });
                };
                // Re-read before every factory call, including the iterations after a frame yield. Check the
                // original baseline before a deliberate collision substitutes its private packs.
                string stage = "before " + kind;
                IEnumerable<KeyValuePair<string, IDictionary<string, string>>> currentInputs = LiveTurnTextInputs();
                IDictionary<string, string> privateCurrent = null;
                if (!stoppedOnCleanupFailure && registrationRemoveLateDuration && kind == "duplicateFx")
                {
                    if (registrationUnreadableReread)
                    {
                        currentInputs = UnreadableInput(currentInputs, "CurrentPack").ToArray();
                        row["privateUnreadableReread"] = true;
                    }
                    // The control only removes the key, from a private copy. The one ordinary check below must find it: a
                    // second check here would keep the control green after the ordinary one was lost. A pack that is gone
                    // or cannot be read by now is a real failure: it is left as read, for that same check to report.
                    var read = currentInputs.ToArray();
                    IDictionary<string, string> current = read.Where(pack => pack.Key == "CurrentPack").Select(pack => pack.Value).FirstOrDefault();
                    if (current != null)
                    {
                        privateCurrent = new Dictionary<string, string>(current, StringComparer.Ordinal);
                        row["privateDurationRemoved"] = privateCurrent.Remove(MissingKeyControl);
                        currentInputs = read.Select(pack => pack.Key == "CurrentPack"
                            ? new KeyValuePair<string, IDictionary<string, string>>(pack.Key, privateCurrent) : pack).ToArray();
                    }
                }
                ObserveRegistrationText(stage, currentInputs, textBefore, entryPacks, requiredKeys);
                try
                {
                    if (!stoppedOnCleanupFailure)
                        isolatedSet = kind == "healthy" && registrationCollisionKey != null
                            ? RegisterWithPrivateLocalization(registrationCollisionKey, invoke, row)
                            : kind == "virtualPayment" || kind == "acquiredTextCollision"
                                ? RegisterWithPrivateLocalization(null, invoke, row, "KMG.TurnUndead.PaladinExtra.Description",
                                    extraDirectTextKey + ".Name", extraDirectTextKey + ".Description")
                            : kind == "brokenOrdinaryPayment"
                                ? RegisterWithPrivateLocalization(null, invoke, row, "KMG.TurnUndead.Paladin.Description")
                            : kind == "malformedShippedPool"
                                ? RegisterWithPrivateLocalization(null, invoke, row, "KMG.TurnUndead.Cleric.Description")
                            : kind == "changedPool" || privateOracle
                                ? RegisterWithPrivateLocalization(null, invoke, row) : invoke();
                }
                catch (TargetInvocationException e) { thrown = (e.InnerException ?? e).GetType().Name + ": " + (e.InnerException ?? e).Message; }
                if (!invoked)
                {
                    if (privateCurrent != null) row["privateDurationStillMissing"] = !privateCurrent.ContainsKey(MissingKeyControl);
                    steps["registrationsStarted"] = registrationsStarted;
                    runs[kind] = row;
                    observeLive(kind, liveState());
                    steps["stoppedAfter"] = "localization baseline";
                    yield break;
                }
                // Everything registration added to the private library belongs to this probe from here (released below,
                // or by Release if the probe is abandoned).
                List<BlueprintScriptableObject> created = entries.Where(pair => { BlueprintScriptableObject b; return !baseline.TryGetValue(pair.Key, out b) || !ReferenceEquals(b, pair.Value); })
                    .Select(pair => pair.Value).ToList();
                List<BlueprintComponent> privateComponents = created.SelectMany(b => b.ComponentsArray ?? new BlueprintComponent[0])
                    .Where(c => c != null && !donorComponents.Contains(c)).Distinct().ToList();
                isolatedObjects.AddRange(privateComponents.Cast<UnityEngine.Object>());
                isolatedObjects.AddRange(created.Cast<UnityEngine.Object>());

                row["thrown"] = thrown;
                row["registered"] = created.Count;
                bool extraChildBuilt = false;
                bool appliedPrivateFeat = false;
                void WithPrivateFeat(UnitEntityData owner, BlueprintFeature feat, Action inspect)
                {
                    Fact applied = owner.Descriptor.AddFact(feat);
                    appliedPrivateFeat = true;
                    try { inspect(); }
                    finally { if (applied != null) owner.Descriptor.RemoveFact(applied); }
                }
                if (isolatedSet != null)
                {
                    row["extraRouteStatus"] = (string)Member(isolatedSet, "ExtraRouteStatus");
                    row["dcSummary"] = (string)Member(isolatedSet, "DcSummary");
                    var feat = (BlueprintFeature)Member(isolatedSet, "Feat");
                    var fleeing = (BlueprintBuff)Member(isolatedSet, "Fleeing");
                    Func<BlueprintScriptableObject, string, string> resolvable = (value, guid) => value == null ? "missing" :
                        value.AssetGuid != guid ? "guid " + value.AssetGuid :
                        entries.TryGetValue(guid, out BlueprintScriptableObject found) && ReferenceEquals(found, value) ? "resolvable" : "not resolvable";
                    row["feat"] = resolvable(feat, Feat.AssetGuid);
                    row["fleeing"] = resolvable(fleeing, Fleeing.AssetGuid);
                    var actions = new JObject();
                    object isolatedPaladin = null;
                    foreach (object source in (Array)Member(isolatedSet, "Sources"))
                    {
                        string sourceKind = Member(Member(source, "Contract"), "Kind").ToString();
                        if (sourceKind == "Paladin") isolatedPaladin = source;
                        foreach (string role in new[] { "Direct", "MenuChild" })
                            actions[sourceKind + "." + role] = resolvable((BlueprintAbility)Member(source, role), ((BlueprintAbility)Member(SourceOf(sourceKind), role)).AssetGuid);
                    }
                    row["coreActions"] = actions;
                    if (kind == "changedPool")
                    {
                        var extraDonors = new[] { donor, changedExtraHeal };
                        var paths = ((IEnumerable)Member(isolatedSet, "Routes")).Cast<object>()
                            .SelectMany(value => new[] { value }.Concat(((IEnumerable)Member(value, "AlternateGrants")).Cast<object>()));
                        var active = paths.Select(path => (BlueprintAbility)Member(path, "Donor")).ToArray();
                        row["genericRoutes"] = new JArray(active.Where(extraDonors.Contains).Select(ability => ability.AssetGuid));
                        row["independentExtraPoolAccepted"] = active.Contains(independentExtraPoolDonor);
                        var independent = paths.FirstOrDefault(path =>
                            (BlueprintAbility)Member(path, "Donor") == independentExtraPoolDonor);
                        var independentAction = independent == null ? null : (BlueprintAbility)Member(independent, "Direct");
                        row["independentGrantBound"] = independentAction != null && feat.ComponentsArray.Any(component =>
                            component.GetType().FullName == "KingmakerGunslinger.TurnUndead.TurnUndeadChannelGrant" &&
                            ReferenceEquals(Member(component, "Action"), independentAction));
                        row["independentPool"] = independentExtraPoolDonor.GetComponent<AbilityResourceLogic>().RequiredResource.AssetGuid;
                    }
                    if (isolatedPaladin != null)
                        row["ordinaryUsable"] = (bool)Member(isolatedPaladin, "HasSpendingContract");
                    if (ordinaryHarmGrant != null)
                    {
                        var direct = (BlueprintAbility)Member(isolatedPaladin, "Direct");
                        var harmOwner = FinalCaster("PrivateHarmWithoutPayment", Alignment.LawfulGood);
                        var healOwner = FinalCaster("PrivateHealthyOrdinaryHeal", Alignment.LawfulGood);
                        harmOwner.Descriptor.AddFact(ordinaryHarmGrant);
                        healOwner.Descriptor.AddFact(ordinaryHealGrant);
                        var requirement = feat.GetComponents<Prerequisite>().Single();
                        row["ordinaryHarmSelectable"] = requirement.Check(null, harmOwner.Descriptor, null);
                        row["ordinaryHealSelectable"] = requirement.Check(null, healOwner.Descriptor, null);
                        WithPrivateFeat(harmOwner, feat, () => row["ordinaryHarmGranted"] = AcquiredDonor(harmOwner, direct) != null);
                        WithPrivateFeat(healOwner, feat, () => row["ordinaryHealGranted"] = AcquiredDonor(healOwner, direct) != null);
                    }
                    var extraChild = isolatedPaladin == null ? null : (BlueprintAbility)Member(isolatedPaladin, "ExtraMenuChild");
                    var extraDirect = entries.TryGetValue(liveExtraDirect.AssetGuid, out var privateExtraDirect)
                        ? privateExtraDirect as BlueprintAbility : null;
                    row["extraDirect"] = extraDirect == null ? JValue.CreateNull() : (JToken)resolvable(extraDirect, liveExtraDirect.AssetGuid);
                    if (testHealPool)
                    {
                        var owner = FinalCaster("PrivateDisplacedExtra", Alignment.LawfulGood);
                        owner.Descriptor.AddFact(extraOnly);
                        row["displacedHealSelectable"] = ((Prerequisite)feat.GetComponents<Prerequisite>().Single())
                            .Check(null, owner.Descriptor, null);
                        if ((bool)row["displacedHealSelectable"] || extraChild == null)
                            problems.Add(kind + ": an invalid heal alias qualified or removed the healthy Extra child.");
                    }
                    if (privateOracle && kind != "externalDirectCollision")
                    {
                        var owner = FinalCaster("PrivateExternalProvider", Alignment.TrueNeutral);
                        owner.Stats.Charisma.BaseValue = 18;
                        owner.Descriptor.AddFact(Blueprint<BlueprintFeature>(OracleRevelation));
                        owner.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>(OraclePool));
                        row["independentOracleDirect"] = entries.TryGetValue(externalDirect.AssetGuid, out var privateDirect) &&
                            privateDirect != externalDirect;
                        row["oracleSelectable"] = feat.GetComponents<Prerequisite>().Single().Check(null, owner.Descriptor, null);
                        WithPrivateFeat(owner, feat, () => row["oracleAvailable"] =
                            privateDirect is BlueprintAbility directAction ?
                                AcquiredDonor(owner, directAction)?.IsAvailableForCast : null);
                        if ((bool?)row["oracleAvailable"] != true || !(bool)row["independentOracleDirect"] || !(bool)row["oracleSelectable"] ||
                            kind == "acquiredTextCollision" && ((bool?)row["conditionalTextRolledBack"] != true || extraChild == null))
                            problems.Add(kind + ": optional failure changed a separate working provider or its pack baseline.");
                        if (kind == "externalChildCollision")
                        {
                            WithPrivateFeat(owner, feat, () =>
                                row["directGranted"] = privateDirect is BlueprintAbility action &&
                                    owner.Descriptor.Abilities.GetAbility(action) != null);
                            row["collisionOccupantPreserved"] = ReferenceEquals(entries[externalChild.AssetGuid], occupant);
                            if (!(bool)row["collisionOccupantPreserved"] || !(bool)row["directGranted"])
                                problems.Add(kind + ": registration lost the real direct grant or original submenu occupant.");
                        }
                    }
                    if (kind == "extraDirectCollision")
                    {
                        var directOwner = FinalCaster("PrivateExtraDirectOwner", Alignment.LawfulGood);
                        directOwner.Descriptor.AddFact(extraOnly);
                        var wrapperOwner = FinalCaster("PrivateExtraWrapperOwner", Alignment.LawfulGood);
                        wrapperOwner.Descriptor.AddFact(wrapperOnly);
                        var route = ((IEnumerable)Member(isolatedSet, "Routes")).Cast<object>()
                            .Single(value => (BlueprintAbility)Member(value, "Child") == extraChild);
                        Type placement = blueprints.Assembly.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadCotwPublication", true);
                        var handle = Activator.CreateInstance(placement, true);
                        placement.GetMethod("TryPlaceMenu", Any).Invoke(handle,
                            new object[] { "paladin-extra", wrapperOnly, donor, extraChild, route, null, testWrapper });
                        try
                        {
                            var prerequisite = feat.GetComponents<Prerequisite>().Single();
                            row["directOnlySelectable"] = prerequisite.Check(null, directOwner.Descriptor, null);
                            row["wrapperOnlySelectable"] = prerequisite.Check(null, wrapperOwner.Descriptor, null);
                            row["publishedChild"] = extraChild.Parent?.AssetGuid;
                            row["fixtureWrapper"] = testWrapper.AssetGuid;
                            row["publishedChildCount"] = testWrapper.GetComponent<AbilityVariants>().Variants.Count(value => value == extraChild);
                            row["collisionOccupantPreserved"] = ReferenceEquals(entries[liveExtraDirect.AssetGuid], occupant);
                            if ((bool)row["directOnlySelectable"] || !(bool)row["wrapperOnlySelectable"] ||
                                !(bool)row["collisionOccupantPreserved"] || extraChild.Parent != testWrapper || (int)row["publishedChildCount"] != 1)
                                problems.Add(kind + ": selection did not respect the only reachable action form.");
                        }
                        finally { placement.GetMethod("Rollback", Any).Invoke(handle, null); }
                        row["privatePlacementRestored"] = extraChild.Parent == null &&
                            testWrapper.GetComponent<AbilityVariants>().Variants.SequenceEqual(new[] { donor });
                        if (!(bool)row["privatePlacementRestored"])
                            problems.Add(kind + ": private wrapper placement did not restore.");
                    }
                    if (kind == "externalDirectCollision")
                    {
                        var owner = FinalCaster("PrivateOracleWrapperOwner", Alignment.TrueNeutral);
                        var oracle = Blueprint<BlueprintFeature>(OracleRevelation);
                        owner.Descriptor.AddFact(oracle);
                        var child = entries[externalChild.AssetGuid] as BlueprintAbility;
                        var oracleDonor = Blueprint<BlueprintAbility>(OracleHarm);
                        var route = ((IEnumerable)Member(isolatedSet, "Routes")).Cast<object>()
                            .Single(value => (BlueprintAbility)Member(value, "Child") == child);
                        Type placement = blueprints.Assembly.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadCotwPublication", true);
                        var handle = Activator.CreateInstance(placement, true);
                        placement.GetMethod("TryPlaceMenu", Any).Invoke(handle,
                            new object[] { "oracle", oracle, oracleDonor, child, route, null, oracleDonor.Parent });
                        try
                        {
                            owner.Descriptor.Resources.Restore(oracleDonor.GetComponent<AbilityResourceLogic>().RequiredResource);
                            row["wrapperOnlySelectable"] = feat.GetComponents<Prerequisite>().Single().Check(null, owner.Descriptor, null);
                            WithPrivateFeat(owner, feat, () => row["wrapperOnlyAvailable"] =
                                AcquiredDonor(owner, child)?.IsAvailableForCast);
                            row["collisionOccupantPreserved"] = ReferenceEquals(entries[externalDirect.AssetGuid], occupant);
                            if (!(bool)row["wrapperOnlySelectable"] || (bool?)row["wrapperOnlyAvailable"] != true ||
                                !(bool)row["collisionOccupantPreserved"])
                                problems.Add(kind + ": the wrapper-only owner could not use its surviving child or the occupant changed.");
                        }
                        finally { placement.GetMethod("Rollback", Any).Invoke(handle, null); }
                    }
                    if (kind == "registryCollision" || kind == "baseExtraDescription")
                    {
                        var owner = FinalCaster("PrivateExtraSurvivingDirect", Alignment.LawfulGood);
                        owner.Descriptor.AddFact(extraOwnerGrant);
                        row["directOnlySelectable"] = feat.GetComponents<Prerequisite>().Single().Check(null, owner.Descriptor, null);
                        WithPrivateFeat(owner, feat, () => row["directGranted"] =
                            extraDirect != null && owner.Descriptor.Abilities.GetAbility(extraDirect) != null);
                        row["collisionOccupantPreserved"] = kind != "registryCollision" ||
                            ReferenceEquals(entries[liveExtraChild.AssetGuid], occupant);
                        if (!(bool)row["directOnlySelectable"] || !(bool)row["directGranted"] ||
                            !(bool)row["collisionOccupantPreserved"] ||
                            (kind == "baseExtraDescription" && (bool?)row["conditionalTextRolledBack"] != true))
                            problems.Add(kind + ": the surviving direct grant, private pack or occupant failed.");
                    }
                    if (kind == "nullDonorGuid" || kind == "malformedShippedPool")
                    {
                        var owner = FinalCaster("PrivateClericAdmission", Alignment.TrueNeutral);
                        owner.Descriptor.AddFact(secondaryCleric);
                        row["clericSelectable"] = feat.GetComponents<Prerequisite>().Single().Check(null, owner.Descriptor, null);
                        WithPrivateFeat(owner, feat, () => row["clericDirectGranted"] = owner.Descriptor.Abilities.GetAbility(
                            (BlueprintAbility)entries[Direct("Cleric").AssetGuid]) != null);
                        row["rejectedDonorBound"] = ((IEnumerable)Member(isolatedSet, "Routes")).Cast<object>()
                            .SelectMany(value => new[] { value }.Concat(((IEnumerable)Member(value, "AlternateGrants")).Cast<object>()))
                            .Any(path => (BlueprintAbility)Member(path, "Donor") ==
                                (kind == "nullDonorGuid" ? nullDonor : entries[originalCleric.AssetGuid]));
                        bool healthy = kind == "nullDonorGuid";
                        if ((bool)row["clericSelectable"] != healthy || (bool)row["clericDirectGranted"] != healthy ||
                            (bool)row["rejectedDonorBound"] || ResolvedRegistrationActions(row).Count() != 8)
                            problems.Add(kind + ": a rejected declaration revived or suppressed an independent stock grant.");
                    }
                    if (kind == "customWithoutCalculator")
                    {
                        var owner = FinalCaster("PrivateRejectedExtraHarm", Alignment.LawfulGood);
                        owner.Descriptor.AddFact(extraOwnerGrant);
                        row["rejectedHarmSelectable"] = feat.GetComponents<Prerequisite>().Single().Check(null, owner.Descriptor, null);
                        row["rejectedHarmBound"] = ((IEnumerable)Member(isolatedSet, "Routes")).Cast<object>()
                            .SelectMany(value => new[] { value }.Concat(((IEnumerable)Member(value, "AlternateGrants")).Cast<object>()))
                            .Any(path => (BlueprintAbility)Member(path, "Donor") == donor);
                        WithPrivateFeat(owner, feat, () => row["rejectedHarmGranted"] =
                            extraDirect != null && owner.Descriptor.Abilities.GetAbility(extraDirect) != null);
                    }
                    if (kind == "clericAcquiredDescription" &&
                        ((bool?)row["conditionalTextRolledBack"] != true ||
                            ((string)row["clericFallback"])?.Contains("channel's own pool") != true))
                        problems.Add(kind + ": the acquired collision changed another pack entry or left fixed text.");
                    if (kind == "sharedFallbackCollision" && ((bool?)row["fallbackRolledBack"] != true ||
                        ((string)row["clericFallback"])?.Contains("1 use of channel positive energy") != true))
                        problems.Add(kind + ": an unused fallback changed a pack or the ordinary tooltip.");
                    if (kind == "doubleFallbackCollision" && ((bool?)row["fallbackRolledBack"] != true ||
                        (bool?)row["conditionalTextRolledBack"] != true ||
                        ((string)row["clericFallback"])?.Contains("uses required by the acquired channel this action uses") != true))
                        problems.Add(kind + ": the fallback conflict leaked into a pack or left the wrong price.");
                    if (kind == "ordinaryBaseDescription" && ((bool?)row["ordinaryTextRolledBack"] != true ||
                        ((string)row["clericFallback"])?.Contains("1 use of channel positive energy") != true ||
                        (bool?)row["oracleAvailable"] != true || ResolvedRegistrationActions(row).Count() != 8))
                        problems.Add(kind + ": the ordinary fallback affected a foreign value, a released form or Oracle.");
                    // JValue.CreateNull: a null string assigned to a JObject becomes a String-typed token, not Null.
                    extraChildBuilt = extraChild != null;
                    row["extraChild"] = extraChild == null ? JValue.CreateNull() : (JToken)resolvable(extraChild, liveExtraChild.AssetGuid);
                    if (extraChild != null && isolatedPaladin != null)
                    {
                        StatType stat;
                        bool fixedStat;
                        var paladinDirect = (BlueprintAbility)Member(isolatedPaladin, "Direct");
                        row["effectNames"] = new JArray(extraChild.GetComponents<Kingmaker.UnitLogic.Abilities.Components.Base.AbilitySpawnFx>()
                            .Select(effect => effect.name));
                        row["nominalPayment"] = extraChild.GetComponent<AbilityResourceLogic>().Amount;
                        row["extraChildClasses"] = new JArray(CalculatorShape(extraChild.ComponentsArray.FirstOrDefault(c => c is ContextAbilityParamsCalculator), out stat, out fixedStat) ?? new string[0]);
                        row["paladinRouteClasses"] = new JArray(CalculatorShape(paladinDirect.ComponentsArray.FirstOrDefault(c => c is ContextAbilityParamsCalculator), out stat, out fixedStat) ?? new string[0]);
                    }
                }

                // The units cloned feat components while observing actual grants. Wait for
                // the native disposal tick before checking the private object's ledger.
                if (appliedPrivateFeat) yield return null;

                // Release this run: unregister, destroy every private object, then verify with retained references.
                string rollback = null;
                try { registryType.GetMethod("RollbackAll", Any).Invoke(registry, null); }
                catch (TargetInvocationException e) { rollback = (e.InnerException ?? e).Message; }
                // The run's own release (TurnUndeadObserverRules.ReleaseOwned): every private object attempted in its own
                // boundary and checked destroyed afterwards; each survivor is one observation naming the object (with the
                // exception if its attempt threw) and stays owned by the fixture for Release.
                var runObjects = privateComponents.Cast<UnityEngine.Object>().Concat(created.Cast<UnityEngine.Object>()).ToList();
                List<string> releaseFailures = TurnUndeadObserverRules.ReleaseOwned(runObjects, value => "private object " + Describe(value), value =>
                {
                    if (registrationWithholdOne && ReferenceEquals(withheldObject, null) && value is BlueprintComponent && !value.name.StartsWith("$KMG_TurnUndead_PaladinExtra", StringComparison.Ordinal))
                    {
                        withheldObject = value; // controlled: the attempt returns without destroying its target (still owned by the fixture)
                        withheldDescription = Describe(value);
                        return;
                    }
                    if (value != null) UnityEngine.Object.DestroyImmediate(value);
                }, value => value == null);
                isolatedObjects.RemoveAll(value => value == null);
                int privateLive = privateComponents.Count(c => c != null) + created.Count(b => b != null);
                int donorLost = donorComponents.Count(c => c == null);
                int extraObjectsAfter = ExtraRouteObjectCount();
                row["privateObjects"] = privateComponents.Count + created.Count;
                row["privateObjectsLiveAfterRelease"] = privateLive;
                row["donorComponents"] = donorComponents.Count;
                row["donorComponentsDestroyed"] = donorLost;
                row["entriesLeftAfterRollback"] = entries.Count - baseline.Count;
                row["rollbackFailure"] = rollback;
                row["liveExtraDirectUnchanged"] = liveEntries.TryGetValue(liveExtraDirect.AssetGuid, out var unchangedExtraDirect) &&
                    ReferenceEquals(unchangedExtraDirect, liveExtraDirect);
                if ((bool?)row["liveExtraDirectUnchanged"] != true)
                    ObserveRestorationFailure(kind + ": the live Extra direct action was not preserved.");

                row["releaseFailures"] = Strings(releaseFailures);
                row["extraRouteObjectsLive"] = new JArray(extraObjectsLive, extraObjectsAfter);
                runs[kind] = row;

                string status = (string)row["extraRouteStatus"];
                string localizationCollision = kind == "baseExtraDescription" ? null :
                    TurnUndeadObserverRules.RegistrationLocalizationCollision(kind, thrown, status);
                if (localizationCollision != null)
                {
                    ObserveRestorationFailure(localizationCollision);
                    steps["registrationsAtLocalizationCollision"] = registrationsStarted;
                }
                bool coreIntact = TurnUndeadObserverRules.RegistrationCoreIntact((string)row["feat"], (string)row["fleeing"],
                    ResolvedRegistrationActions(row), (string)row["dcSummary"]);
                if (thrown != null)
                {
                    if (localizationCollision == null) problems.Add(kind + ": complete registration threw: " + thrown);
                }
                else if (!coreIntact && kind != "brokenOrdinaryPayment" && kind != "malformedShippedPool") problems.Add(kind + ": the core feat, flight buff, actions or progression failed: " + row.ToString(Newtonsoft.Json.Formatting.None));
                if (kind == "healthy" && localizationCollision == null && (status != "present" || (string)row["extraChild"] != "resolvable" ||
                    !row["extraChildClasses"].Select(c => (string)c).SequenceEqual(row["paladinRouteClasses"].Select(c => (string)c)) ||
                    !row["extraChildClasses"].Select(c => (string)c).SequenceEqual(new[] { ExpectedSources[1].ClassGuid }.Concat(CotwProgressionClasses))))
                    problems.Add("healthy: the extra route was not registered with the paladin route's progression: " + row.ToString(Newtonsoft.Json.Formatting.None));
                Func<string, bool> refused = needle => status != null && status.StartsWith("drift") && status.IndexOf(needle, StringComparison.Ordinal) >= 0 && !extraChildBuilt;
                if (kind == "duplicateFx" && (status != "present" || (string)row["extraChild"] != "resolvable" ||
                    row["effectNames"]?.Values<string>().Distinct().Count() != 2))
                    problems.Add("duplicateFx: both compatible spawn effects did not survive with distinct names: " + status);
                if (kind == "virtualPayment" && (status != "present" || (string)row["extraChild"] != "resolvable" ||
                    (string)row["extraDirect"] != "resolvable" || (int?)row["nominalPayment"] != 0))
                    problems.Add("virtualPayment: an admitted zero-nominal payment lost the released route: " + status);
                if (kind == "customWithoutCalculator" && (!refused("no supported spending contract") ||
                    (bool?)row["rejectedHarmSelectable"] != false || (bool?)row["rejectedHarmGranted"] != false ||
                    (bool?)row["rejectedHarmBound"] != false))
                    problems.Add("customWithoutCalculator: a rejected payment reached released binding: " + status);
                if (kind == "brokenOrdinaryPayment" && (status != "present" || (string)row["extraChild"] != "resolvable" ||
                    (string)row["extraDirect"] != "resolvable" || (bool?)row["ordinaryHarmSelectable"] != false ||
                    (bool?)row["ordinaryHarmGranted"] != false || (bool?)row["ordinaryHealSelectable"] != true ||
                    (bool?)row["ordinaryHealGranted"] != true ||
                    ResolvedRegistrationActions(row).Count() != 8))
                    problems.Add("brokenOrdinaryPayment: the independent released Extra child or native definitions failed: " + status);
                if ((kind == "singleClassDc" || kind == "noDc" || kind == "sameNameClass" || kind == "archetypeRestriction") && !refused("DC progression"))
                    problems.Add(kind + ": the extra route was not refused for a different DC progression: " + status);
                if (kind == "unidentifiedArchetype" &&
                    !refused("unsupported DC calculator CallOfTheWild.NewMechanics.ContextCalculateAbilityParamsBasedOnClasses"))
                    problems.Add(kind + ": admission accepted a calculator whose archetype has no stable identity: " + status);
                if (kind == "reorderedClasses" && (status != "present" || (string)row["extraChild"] != "resolvable" ||
                    !row["extraChildClasses"].Select(c => (string)c).OrderBy(c => c, StringComparer.Ordinal).SequenceEqual(row["paladinRouteClasses"].Select(c => (string)c).OrderBy(c => c, StringComparer.Ordinal)) ||
                    row["extraChildClasses"].Select(c => (string)c).SequenceEqual(row["paladinRouteClasses"].Select(c => (string)c))))
                    problems.Add("reorderedClasses: the same three classes in another order did not keep an equivalent progression: " + row.ToString(Newtonsoft.Json.Formatting.None));
                if (kind == "twoDc" && !refused("2 DC calculators")) problems.Add("twoDc: the drifted extra donor was not refused: " + status);
                if (kind == "registryCollision" && !refused("collision")) problems.Add("registryCollision: the registry failure was not contained: " + status);
                if (kind == "changedPool" && (!refused("on the extra pool") ||
                    !(row["genericRoutes"] is JArray generic) || generic.HasValues ||
                    (bool?)row["independentExtraPoolAccepted"] != true || (bool?)row["independentGrantBound"] != true))
                    problems.Add("changedPool: a refused Extra Channel donor escaped into the generic routes: " + row.ToString(Newtonsoft.Json.Formatting.None));
                // Each restoration term is its own observation (one per object), so a controlled fault on one identified
                // object can never stand for, or hide, another.
                foreach (string failure in releaseFailures) ObserveRestorationFailure(kind + ": " + failure);
                if (donorLost != 0) ObserveRestorationFailure(kind + ": " + donorLost + " donor component(s) destroyed");
                if (rollback != null) ObserveRestorationFailure(kind + ": rollback failed: " + rollback);
                if (entries.Count != baseline.Count) ObserveRestorationFailure(kind + ": " + (entries.Count - baseline.Count) + " private library entries left after rollback");
                if (extraObjectsAfter != extraObjectsLive) ObserveRestorationFailure(kind + ": extra-route objects " + extraObjectsLive + " -> " + extraObjectsAfter + " (a constructed child or component escaped)");
                var inResult = new HashSet<UnityEngine.Object>(privateComponents.Cast<UnityEngine.Object>().Concat(created.Cast<UnityEngine.Object>()));
                UnityEngine.Object[] strays = TurnObjects().Where(o => !turnBefore.Contains(o) && !inResult.Contains(o)).ToArray();
                row["turnObjectsOutsideResult"] = Strings(strays.Select(Describe));
                foreach (UnityEngine.Object stray in strays)
                {
                    // Adopted, so this probe's Release destroys it, and reported by identity.
                    if (!isolatedObjects.Contains(stray)) isolatedObjects.Add(stray);
                    ObserveRestorationFailure(StrayObservation(kind, Describe(stray)));
                }
                // The live checks run for every run, including one whose registration threw, before the one stop.
                observeLive(kind, liveState());
                if (stoppedOnCleanupFailure) { steps["stoppedAfter"] = kind; yield break; }
                if (thrown != null) { steps["stoppedAfter"] = kind + " (registration threw)"; yield break; }
                yield return null;
            }

            // ---- the live registration and its text stay intact (also checked at entry and after every run)
            JObject finalState = liveState();
            steps["liveRegistration"] = finalState;
            observeLive("end", finalState);
        }

        /// <summary>
        /// The registration boundary's stop rule, checked from outside through further probe slots, once per controlled
        /// fault: (1) the first complete registration leaves one identified private object undestroyed (its release attempt
        /// returns without destroying it); (2) the copy check observes one extra calculator instance (1 -> 2); (3) an
        /// instance of the calculator type, owned by this wrapper, already exists when the probe starts (2 -> 2 at the
        /// copy check). Each time the probe must record that observation in its own cleanup report and stop (no further
        /// registration; for the leak none at all; for the pre-existing instance no copy check either, and that instance
        /// left alive for its owner). This wrapper consumes only that exact observation, and only after verifying the
        /// recovery (destroyed by the probe's Release; the pre-existing instance kept by the probe and destroyed here);
        /// every other failure is forwarded to its own cleanup report. Each slot must report unrestored isolation and
        /// refuse reuse.
        /// </summary>
        private IEnumerable<object> CotwRegistrationBoundaryStop()
        {
            var cases = new JObject();
            result["registrationBoundaryStop"] = cases;
            if (LateCollisionBaselineCase(registrationStopCase))
            {
                foreach (object wait in CotwRegistrationNegativeControls(cases, new[] { registrationStopCase }, true)) yield return wait;
                yield break;
            }
            foreach (string kind in registrationStopCase == null
                ? new[] { "withheldObject", "calculatorLeak", "preexistingCalculator", "emptyTextBaseline", "missingTextKey",
                    "unreadablePack", "conflictingTextValue", "preexistingWithForeignExtra" }
                : new[] { registrationStopCase })
            {
                // preexistingCalculator: this wrapper owns one instance of the child's private calculator type, created
                // before the child starts; the child must report it at entry, start nothing, and leave it to its owner.
                bool paired = kind == "preexistingWithForeignExtra" || kind == "lostForeignExtra";
                UnityEngine.Object preexisting = kind == "preexistingCalculator" || paired
                    ? FreshComponent(typeof(KmgLoaderCompatHarness.CopyFailure.ContextCalculateAbilityParamsBasedOnClasses), "PreexistingCalculator")
                    : null;
                string preexistingDescription = preexisting == null ? null : Describe(preexisting);
                // preexistingWithForeignExtra: a second, independent object this wrapper owns, named like an extra-route
                // object but not part of the live extra child; the child must report both, not only the first.
                UnityEngine.Object foreignExtra = null;
                if (paired)
                {
                    foreignExtra = Fresh<BlueprintAbility>("ForeignExtraControl");
                    foreignExtra.name = "$KMG_TurnUndead_PaladinExtra_ForeignControl";
                }
                string foreignExtraDescription = foreignExtra == null ? null : Describe(foreignExtra);
                var slot = new ProbeSlot();
                childSlots.Add(slot);
                var child = new TurnUndeadProbe("cotw-registration-boundary")
                {
                    registrationWithholdOne = kind == "withheldObject", registrationInjectCalculatorLeak = kind == "calculatorLeak",
                    registrationEmptyTextBaseline = kind == "emptyTextBaseline",
                    registrationBaselineMissingKey = kind == "missingTextKey" ? MissingKeyControl : null,
                    registrationUnreadablePack = kind == "unreadablePack" || kind == "baselineUnreadablePack" ? "CurrentPack" : null,
                    registrationUnreadableBaseline = kind == "baselineUnreadablePack",
                    registrationExtraLostOnRelease = kind == "lostForeignExtra" ? foreignExtra : null,
                    registrationConflictingKey = kind == "conflictingTextValue" ? ConflictingKeyControl : null
                };
                bool textControl = child.registrationEmptyTextBaseline || child.registrationBaselineMissingKey != null ||
                    child.registrationUnreadablePack != null || child.registrationConflictingKey != null;
                var textBeforeChild = textControl ? TurnTexts() : null;
                string owner = "registration-" + kind;
                if (registrationStopCase != null)
                {
                    string[] namedFaults = kind == "baselineUnreadablePack"
                        ? new[] { UnreadablePackObservation("CurrentPack") }
                        : new[] { PreexistingCalculatorObservation(preexistingDescription), ForeignExtraObservation(foreignExtraDescription) };
                    string wrappedKey = TurnUndeadObserverRules.WrappedKey(owner, owner);
                    registrationExpectedForwardedFailures = namedFaults.Select(fault =>
                        TurnUndeadObserverRules.ChildEntry(wrappedKey, ObservedPrefix + fault)).ToArray();
                }
                slot.Begin(owner, child);
                ProbeOutcome outcome = null;
                int polls = 0;
                while (outcome == null && polls++ < 2400)
                {
                    outcome = slot.Poll(owner);
                    if (outcome == null) yield return null;
                }
                if (outcome == null) { outcome = slot.Abandon("timed out"); problems.Add(owner + ": the registration probe did not finish"); }
                HoldWrapped(outcome, owner);
                string nextRefusal = RegistrationSlotRefusal(slot, owner);
                JObject steps = (JObject)((JObject)child.Result)["registrationBoundary"];
                var runs = steps == null ? null : steps["fullRegistration"] as JObject;
                UnityEngine.Object target = kind == "withheldObject" ? child.withheldObject : kind == "calculatorLeak" ? child.injectedLeak : preexisting;
                bool targetSet = !ReferenceEquals(target, null);
                bool recovered;
                bool keptByChild = false;
                bool? liveTextUnchanged = null, calculatorLive = null, suppliedExtraLive = null, ownedObjectsCleared = null;
                if (textControl)
                {
                    // Consume only a fault the child actually applied to an independently checked baseline.
                    targetSet = child.appliedRegistrationTextFault != null;
                    var textAfterChild = TurnTexts(out List<string> unreadableAfterChild);
                    liveTextUnchanged = unreadableAfterChild.Count == 0 && textBeforeChild.Count == textAfterChild.Count &&
                        textBeforeChild.All(pair => textAfterChild.TryGetValue(pair.Key, out string value) && value == pair.Value);
                    recovered = targetSet && liveTextUnchanged == true &&
                        runs == null && (string)steps?["stoppedAfter"] == "entry" && steps["coreCalculator"] == null;
                }
                else if (kind == "preexistingCalculator" || paired)
                {
                    // Not the child's to destroy: each must still be alive after the child's release; their owner (this
                    // wrapper) then destroys them, which is the recovery.
                    bool extraSupplied = !ReferenceEquals(foreignExtra, null);
                    calculatorLive = target != null;
                    suppliedExtraLive = extraSupplied ? (bool?)(foreignExtra != null) : null;
                    keptByChild = targetSet && calculatorLive == true && !child.isolatedObjects.Contains(target) &&
                        (!extraSupplied || (suppliedExtraLive == true && !child.isolatedObjects.Contains(foreignExtra)));
                    if (target != null) UnityEngine.Object.DestroyImmediate(target);
                    if (foreignExtra != null) UnityEngine.Object.DestroyImmediate(foreignExtra);
                    isolatedObjects.RemoveAll(value => value == null);
                    ownedObjectsCleared = target == null && foreignExtra == null;
                    recovered = keptByChild && ownedObjectsCleared == true;
                }
                else
                {
                    recovered = targetSet && target == null; // destroyed by the child's Release
                    if (targetSet && target != null)
                    {
                        // The child's Release did not destroy it: adopt it so this probe's Release retries, and report it.
                        isolatedObjects.Add(target);
                        ObserveRestorationFailure(owner + ": " + Describe(target) + " live after the child's release");
                    }
                }
                AdoptSurvivors(child);
                string expected = kind == "withheldObject"
                    ? (child.withheldDescription == null ? null : ObservedPrefix + "healthy: " + TurnUndeadObserverRules.NotReleased("private object " + child.withheldDescription, null))
                    : kind == "calculatorLeak" ? ObservedPrefix + "copy configuration: calculator instances 1 -> 2"
                    : textControl ? (targetSet ? ObservedPrefix + child.appliedRegistrationTextFault : null)
                    : ObservedPrefix + PreexistingCalculatorObservation(preexistingDescription);
                var expectedFaults = new List<string> { expected };
                if (paired) expectedFaults.Add(ObservedPrefix + ForeignExtraObservation(foreignExtraDescription));
                List<string> consumedFaults;
                List<string> verdict = TurnUndeadObserverRules.ControlledFaultsVerdict(owner, outcome.Cleanup.Failures, expectedFaults, recovered, out consumedFaults);
                problems.AddRange(verdict);
                RecordWrappedOutcomeAll(outcome, owner, consumedFaults);
                string consumed = consumedFaults.Count == 0 ? null : string.Join(" | ", consumedFaults.ToArray());
                cases[kind] = new JObject
                {
                    ["registrationRuns"] = runs == null ? 0 : runs.Count, ["stoppedAfter"] = steps == null ? null : steps["stoppedAfter"],
                    ["target"] = NullableText(kind == "withheldObject" ? child.withheldDescription : kind == "preexistingCalculator" ? preexistingDescription : kind == "emptyTextBaseline" ? "live Turn text baseline (read as empty)" : kind == "missingTextKey" ? "live Turn text baseline (read without " + MissingKeyControl + ")" :
                        kind == "unreadablePack" ? "CurrentPack read as unreadable" : kind == "conflictingTextValue" ? "live Turn text baseline (read with a conflicting " + ConflictingKeyControl + ")" :
                        kind == "preexistingWithForeignExtra" ? preexistingDescription + " and " + foreignExtraDescription : targetSet ? "injected calculator instance" : null),
                    ["targetApplied"] = targetSet, ["targetRecovered"] = recovered, ["keptByChild"] = keptByChild,
                    ["localizationBaselineFailures"] = steps?["entry"]?["localizationBaselineFailures"],
                    ["privateUnreadableBaselineApplied"] = child.appliedRegistrationUnreadableBaseline,
                    ["liveTextUnchanged"] = liveTextUnchanged, ["calculatorLiveAfterChild"] = calculatorLive,
                    ["suppliedExtraLiveAfterChild"] = suppliedExtraLive, ["ownedObjectsCleared"] = ownedObjectsCleared,
                    ["calculatorInstancesAtChildEntry"] = steps == null || steps["entry"] == null ? JValue.CreateNull() : steps["entry"]["calculatorInstances"],
                    ["expectedFault"] = NullableText(expected), ["expectedFaults"] = Strings(expectedFaults), ["consumed"] = NullableText(consumed),
                    ["verdictProblems"] = Strings(verdict), ["childProblems"] = Strings(child.problems), ["isolationRestored"] = outcome.IsolationRestored,
                    ["cleanupAttempted"] = Strings(outcome.Cleanup.Attempted), ["cleanupFailures"] = Strings(outcome.Cleanup.Failures),
                    ["nextProbeRefusal"] = nextRefusal
                };
                if (!targetSet) problems.Add(owner + ": fixture: the controlled fault was not applied");
                if (kind == "withheldObject" && (runs == null || runs.Count != 1 || (string)steps["stoppedAfter"] != "healthy"))
                    problems.Add(owner + ": " + (runs == null ? 0 : runs.Count) + " registrations ran after the failed release, expected exactly one (healthy)");
                if (kind == "calculatorLeak" && (runs != null || steps == null || (string)steps["stoppedAfter"] != "copy configuration"))
                    problems.Add(owner + ": a complete registration started after the observed calculator leak");
                if ((kind == "preexistingCalculator" || paired) && (runs != null || steps == null || (string)steps["stoppedAfter"] != "entry" || steps["coreCalculator"] != null))
                    problems.Add(owner + ": the registration probe did not stop at entry, before any copy check or complete registration");
                if ((kind == "preexistingCalculator" || paired) && !keptByChild) problems.Add(owner + ": the child destroyed or adopted an instance it did not own");
                if (textControl && (runs != null || steps == null || (string)steps["stoppedAfter"] != "entry" || steps["coreCalculator"] != null))
                    problems.Add(owner + ": the registration probe did not stop at entry, before any plan call or registration");
                if (expectedFaults.Any(f => f == null) || child.problems.Count != expectedFaults.Count || child.problems.Any(p => !expectedFaults.Contains(ObservedPrefix + p)))
                    problems.Add(owner + ": the registration probe reported other than the controlled faults: " + string.Join(" | ", child.problems.ToArray()));
                if (outcome.IsolationRestored) problems.Add(owner + ": the slot reported restored isolation after the controlled fault");
                if (nextRefusal == null || nextRefusal.IndexOf("isolation was not restored", StringComparison.Ordinal) < 0) problems.Add(owner + ": the slot did not refuse reuse");
                if (!outcome.Cleanup.Attempted.Contains("isolated CotW fixture")) problems.Add(owner + ": the probe's Release did not attempt its fixture cleanup");
                if (verdict.Count != 0) yield break; // a forwarded independent failure: no further case
            }
            if (registrationStopCase == null && problems.Count == 0)
            {
                var negativeCases = new JObject();
                cases["negativeControls"] = negativeCases;
                string[] casesToCheck = { "baselineUnreadablePack", "lostForeignExtra", "coreTextCollision", "paladinExtraTextCollision",
                    RejectedPaladinBaseline, LateUnreadablePack, LateMissingDuration, LateUnreadableReread };
                foreach (object wait in CotwRegistrationNegativeControls(negativeCases, casesToCheck, false)) yield return wait;
            }
        }

        private static string RegistrationSlotRefusal(ProbeSlot slot, string owner)
        {
            try
            {
                slot.Begin("after " + owner, new TurnUndeadProbe("contracts"));
                slot.Terminate("after " + owner, "not run");
                return null;
            }
            catch (InvalidOperationException e) { return e.Message; }
        }

        // Run the actual probe and wrapper in guarded slots. These faults are deliberate only at this enclosing test
        // boundary. The tested slots must forward them and refuse reuse as they would for an unexpected failure.
        private IEnumerable<object> CotwRegistrationNegativeControls(JObject cases, string[] casesToCheck, bool forwardBaselineFailure)
        {
            foreach (string kind in casesToCheck)
            {
                bool baselineCase = LateCollisionBaselineCase(kind);
                bool unreadableReread = kind == LateUnreadableReread, missingDuration = kind == LateMissingDuration || unreadableReread;
                string key = kind == "coreTextCollision" ? CoreFeatNameKey
                    : kind == "paladinExtraTextCollision" || baselineCase ? PaladinExtraNameKey : null;
                bool wrapped = (key == null && !missingDuration) || (baselineCase && !forwardBaselineFailure);
                var child = new TurnUndeadProbe(wrapped ? "cotw-registration-boundary-stop" : "cotw-registration-boundary")
                {
                    registrationStopCase = wrapped ? kind : null,
                    registrationCollisionKey = wrapped ? null : key,
                    registrationLateBaselineFault = baselineCase && forwardBaselineFailure ? kind : null,
                    registrationRemoveLateDuration = missingDuration,
                    registrationUnreadableReread = unreadableReread
                };
                var slot = new ProbeSlot();
                childSlots.Add(slot);
                string owner = "negative-registration-" + kind;
                slot.Begin(owner, child);
                ProbeOutcome outcome = null;
                int polls = 0;
                while (outcome == null && polls++ < 2400)
                {
                    outcome = slot.Poll(owner);
                    if (outcome == null) yield return null;
                }
                if (outcome == null) { outcome = slot.Abandon("timed out"); problems.Add(owner + ": the probe did not finish"); }
                HoldWrapped(outcome, owner);
                string refusal = RegistrationSlotRefusal(slot, owner);
                var childResult = (JObject)child.Result;
                bool verified;
                string[] expected;
                var evidence = new JObject();
                IReadOnlyList<string> independent = new string[0];
                string[] plannedBaseline = !baselineCase ? new string[0] : kind == LateUnreadablePack
                    ? new[] { BaselinePackFailure("CurrentPack", key, "unreadable") }
                    : new[] { BaselinePackFailure("CurrentPack", key, "rejected"), BaselinePackFailure("CurrentPackFast", key, "rejected") };
                if (baselineCase && !forwardBaselineFailure)
                {
                    JToken row = childResult["registrationBoundaryStop"]?[kind];
                    evidence["wrapper"] = row;
                    string wrappedKey = TurnUndeadObserverRules.WrappedKey(owner, owner);
                    expected = plannedBaseline.Select(fault => TurnUndeadObserverRules.ChildEntry(wrappedKey, ObservedPrefix + fault)).ToArray();
                    independent = TurnUndeadObserverRules.LateBaselineTestFailures(owner, child.problems, plannedBaseline,
                        ExpectedRegistrationCollision(key), true);
                    verified = row != null && (int?)row["registrationsStarted"] == 0 &&
                        (string)row["stoppedAfter"] == "localization baseline" &&
                        (bool?)row["registration"]?["privateBaselineFaultApplied"] == true &&
                        row["registration"]?["privateCollisionKey"] == null && !row["consumed"].Any() &&
                        (bool?)row["isolationRestored"] == false && ((string)row["nextProbeRefusal"])?.Contains("isolation was not restored") == true;
                }
                else if (missingDuration)
                {
                    // The pack itself being unreadable is reported as such, never as the key that the control wanted to remove.
                    string observation = unreadableReread ? UnreadablePackObservation("CurrentPack", "before duplicateFx")
                        : MissingTextKeyObservation(MissingKeyControl, "CurrentPack", "before duplicateFx");
                    expected = new[] { ObservedPrefix + observation };
                    var boundary = childResult["registrationBoundary"];
                    var rows = boundary?["fullRegistration"];
                    var row = rows?["duplicateFx"];
                    evidence["registration"] = row;
                    evidence["registrationsStarted"] = boundary?["registrationsStarted"];
                    evidence["stoppedAfter"] = boundary?["stoppedAfter"];
                    verified = (int?)boundary?["registrationsStarted"] == 1 && (string)boundary?["stoppedAfter"] == "localization baseline" &&
                        (string)rows?["healthy"]?["extraRouteStatus"] == "present" &&
                        (unreadableReread ? (bool?)row?["privateUnreadableReread"] == true && row["privateDurationRemoved"] == null &&
                            row["privateDurationStillMissing"] == null
                        : (bool?)row?["privateDurationRemoved"] == true && (bool?)row?["privateDurationStillMissing"] == true);
                    independent = TurnUndeadObserverRules.IndependentRegistrationTestFailures(child.problems, new[] { observation });
                }
                else if (key == null)
                {
                    JToken row = childResult["registrationBoundaryStop"]?[kind];
                    evidence["wrapper"] = row;
                    expected = child.registrationExpectedForwardedFailures;
                    bool forwarded = row != null && (int?)row["registrationRuns"] == 0 && (string)row["stoppedAfter"] == "entry" &&
                        row["consumed"]?.Type == JTokenType.Null && (bool?)row["isolationRestored"] == false &&
                        (bool?)row["targetRecovered"] == false && row["cleanupAttempted"].Values<string>().Contains("isolated CotW fixture");
                    verified = forwarded && (kind == "baselineUnreadablePack"
                        ? (bool?)row["privateUnreadableBaselineApplied"] == true && (bool?)row["targetApplied"] == false &&
                            (bool?)row["liveTextUnchanged"] == true
                        : (bool?)row["calculatorLiveAfterChild"] == true && (bool?)row["suppliedExtraLiveAfterChild"] == false &&
                            (bool?)row["keptByChild"] == false && (bool?)row["ownedObjectsCleared"] == true);
                }
                else
                {
                    string failure = "InvalidOperationException: Localization key collision for '" + key + "'.";
                    bool core = kind == "coreTextCollision";
                    expected = new[] { ExpectedRegistrationCollision(key) };
                    JToken boundary = childResult["registrationBoundary"];
                    JToken row = boundary?["fullRegistration"]?["healthy"];
                    int? started = (int?)boundary?["registrationsStarted"];
                    int? atDetection = (int?)boundary?["registrationsAtLocalizationCollision"];
                    evidence["registration"] = row;
                    evidence["registrationsStarted"] = started;
                    evidence["registrationsAfterCollision"] = started - atDetection;
                    evidence["stoppedAfter"] = boundary?["stoppedAfter"];
                    verified = row != null && started == 1 && atDetection == 1 && (string)boundary["stoppedAfter"] == "healthy" &&
                        (string)row["privateCollisionKey"] == key && (bool?)row["privatePacksRestored"] == true &&
                        row["privateCollisionPacks"].Values<string>().SequenceEqual(new[] { "CurrentPack", "CurrentPackFast" }) &&
                        (int?)row["privateObjectsLiveAfterRelease"] == 0 && !row["turnObjectsOutsideResult"].Any() &&
                        (core ? (string)row["thrown"] == failure && row["extraRouteStatus"] == null
                            : (string)row["thrown"] == null && (string)row["extraRouteStatus"] == "drift: " + failure);
                    independent = forwardBaselineFailure
                        ? TurnUndeadObserverRules.LateBaselineTestFailures(owner, child.problems, plannedBaseline, expected[0], false)
                        : TurnUndeadObserverRules.RegistrationCollisionTestFailures(child.problems,
                            new[] { expected[0].Substring(ObservedPrefix.Length) }, !core && verified, (string)row?["feat"],
                            (string)row?["fleeing"], ResolvedRegistrationActions(row), (string)row?["dcSummary"]);
                }
                problems.AddRange(independent);
                AdoptSurvivors(child);
                verified = verified && child.isolatedObjects.Count == 0 && !outcome.IsolationRestored &&
                    outcome.Cleanup.Attempted.Contains("isolated CotW fixture") &&
                    refusal != null && refusal.IndexOf("isolation was not restored", StringComparison.Ordinal) >= 0;
                var verdict = TurnUndeadObserverRules.ControlledFaultsVerdict(owner, outcome.Cleanup.Failures,
                    expected, verified, out List<string> consumed);
                problems.AddRange(verdict);
                RecordWrappedOutcomeAll(outcome, owner, consumed);
                evidence["expectedCleanupFailures"] = Strings(expected ?? new string[0]);
                evidence["cleanupFailures"] = Strings(outcome.Cleanup.Failures);
                evidence["testFailure"] = NullableText(outcome.TestFailure);
                evidence["independentTestFailures"] = Strings(independent);
                evidence["isolationRestored"] = outcome.IsolationRestored;
                evidence["nextProbeRefusal"] = refusal;
                evidence["verified"] = verified;
                evidence["consumed"] = Strings(consumed);
                cases[kind] = evidence;
                if (verdict.Count != 0 || independent.Count != 0) yield break;
            }
        }

        /// <summary>
        /// The standalone abandon check's own restoration observations, checked from outside: after its child's release a
        /// restored brain is switched off again (a controlled residual on an identified unit, owned by the abandon probe).
        /// The observation must reach the abandon probe's cleanup report, its slot must report unrestored isolation and
        /// refuse reuse, and its Release must restore the brain. Only that exact observation is consumed, after that check.
        /// </summary>
        private IEnumerable<object> AbandonObservedCheck()
        {
            Game.Instance.IsPaused = false;
            var slot = new ProbeSlot();
            childSlots.Add(slot);
            var child = new TurnUndeadProbe("abandon") { abandonInjectResidualBrain = true };
            const string owner = "abandon-with-residual-brain";
            slot.Begin(owner, child);
            ProbeOutcome outcome = null;
            int polls = 0;
            while (outcome == null && polls++ < 2400)
            {
                outcome = slot.Poll(owner);
                if (outcome == null) yield return null;
            }
            if (outcome == null) { outcome = slot.Abandon("timed out"); problems.Add(owner + ": the abandon probe did not finish"); }
            HoldWrapped(outcome, owner);
            string nextRefusal = null;
            try
            {
                slot.Begin("after " + owner, new TurnUndeadProbe("contracts"));
                slot.Terminate("after " + owner, "not run");
            }
            catch (InvalidOperationException e) { nextRefusal = e.Message; }
            UnitEntityData residual = child.residualBrainUnit;
            string expected = residual == null ? null : ObservedPrefix + "abandon: silenced brain of " + residual.UniqueId + " not restored";
            bool recovered = residual != null && !residual.Destroyed && residual.IsBrainActive;
            if (residual != null && !residual.Destroyed && !residual.IsBrainActive)
            {
                // The child's Release left the brain off: this probe takes over its restoration and reports it.
                silenced.Add(residual);
                ObserveRestorationFailure(owner + ": residual brain of " + residual.UniqueId + " still off after the child's release");
            }
            string consumed;
            List<string> verdict = TurnUndeadObserverRules.ControlledFaultVerdict(owner, outcome.Cleanup.Failures, expected, recovered, out consumed);
            problems.AddRange(verdict);
            RecordWrappedOutcome(outcome, owner, consumed);
            result["abandonObservedCheck"] = new JObject
            {
                ["residualUnit"] = NullableText(residual == null ? null : residual.UniqueId), ["residualBrainActiveAfterRelease"] = recovered,
                ["childProblems"] = Strings(child.problems), ["isolationRestored"] = outcome.IsolationRestored,
                ["cleanupAttempted"] = Strings(outcome.Cleanup.Attempted), ["cleanupFailures"] = Strings(outcome.Cleanup.Failures),
                ["nextProbeRefusal"] = nextRefusal, ["expectedFault"] = NullableText(expected), ["consumed"] = NullableText(consumed), ["verdictProblems"] = Strings(verdict),
                ["pauseAfterRelease"] = Game.Instance.IsPaused
            };
            if (residual == null) problems.Add("fixture: no restored brain was available for the controlled residual");
            if (expected == null || child.problems.Count != 1 || ObservedPrefix + child.problems[0] != expected)
                problems.Add("the abandon probe reported other than the controlled residual: " + string.Join(" | ", child.problems.ToArray()));
            if (outcome.IsolationRestored) problems.Add("the abandon probe's slot reported restored isolation with a residual brain");
            if (nextRefusal == null || nextRefusal.IndexOf("isolation was not restored", StringComparison.Ordinal) < 0) problems.Add("the abandon probe's slot did not refuse reuse");
            if (!outcome.Cleanup.Attempted.Contains("area brains")) problems.Add("the abandon probe's Release did not attempt its remaining cleanup");
            if (Game.Instance.IsPaused) ObserveRestorationFailure("the prior pause flag (false) was not restored");
        }

        /// <summary>Two owned fixture objects; the first one's final release attempt throws, or returns leaving it live, on purpose.</summary>
        private IEnumerable<object> FixtureReleaseTargets()
        {
            faultTarget = Fresh<BlueprintAbility>("ReleaseFaultFirst");
            secondTarget = Fresh<BlueprintAbility>("ReleaseFaultSecond");
            faultTargetDescription = Describe(faultTarget);
            if (fixtureFaultKind == "returning") fixtureDestroySkips.Add(faultTarget); else fixtureDestroyFaults.Add(faultTarget);
            result["faultKind"] = fixtureFaultKind;
            result["targets"] = new JArray(Describe(faultTarget), Describe(secondTarget));
            yield break;
        }

        /// <summary>
        /// The final fixture release, checked from outside, once per controlled fault: a child owns two objects and the
        /// first one's release attempt (1) throws, or (2) returns without an exception while the object stays live. Either
        /// way the second must still be attempted (destroyed), the first must stay owned and alive, exactly one failure
        /// naming the first object (with the exception, when one was thrown) must reach the child's cleanup report, and
        /// its slot must refuse reuse. This wrapper then recovers the first object itself, and only then consumes that one
        /// exact failure; anything else is forwarded and stops the cases.
        /// </summary>
        private IEnumerable<object> FixtureReleaseFault()
        {
            var cases = new JObject();
            result["fixtureReleaseFault"] = cases;
            foreach (string kind in new[] { "throwing", "returning" })
            {
                bool clean = true;
                foreach (object step in FixtureReleaseCase(kind, cases, value => clean = value)) yield return step;
                if (!clean) yield break;
            }
        }

        private IEnumerable<object> FixtureReleaseCase(string kind, JObject cases, Action<bool> verdictClean)
        {
            var slot = new ProbeSlot();
            childSlots.Add(slot);
            var child = new TurnUndeadProbe("fixture-release-targets") { fixtureFaultKind = kind };
            string owner = kind == "throwing" ? "fixture-release-with-throwing-destroy" : "fixture-release-with-returning-destroy";
            slot.Begin(owner, child);
            ProbeOutcome outcome = null;
            int polls = 0;
            while (outcome == null && polls++ < 600)
            {
                outcome = slot.Poll(owner);
                if (outcome == null) yield return null;
            }
            if (outcome == null) { outcome = slot.Abandon("timed out"); problems.Add(owner + ": the child did not finish"); }
            HoldWrapped(outcome, owner);
            string nextRefusal = null;
            try
            {
                slot.Begin("after " + owner, new TurnUndeadProbe("contracts"));
                slot.Terminate("after " + owner, "not run");
            }
            catch (InvalidOperationException e) { nextRefusal = e.Message; }
            UnityEngine.Object first = child.faultTarget, second = child.secondTarget;
            bool secondAttempted = !ReferenceEquals(second, null) && second == null;
            bool firstRetained = first != null && child.isolatedObjects.Contains(first);
            // This wrapper takes over the first object and destroys it; that is the recovery the verdict requires.
            if (first != null) { isolatedObjects.Add(first); UnityEngine.Object.DestroyImmediate(first); isolatedObjects.RemoveAll(value => value == null); }
            AdoptSurvivors(child);
            bool recovered = secondAttempted && firstRetained && !ReferenceEquals(first, null) && first == null;
            // Built in advance from the identified object: one entry carrying both facts (still live, and the exception
            // when the attempt threw).
            string expected = child.faultTargetDescription == null ? null : "isolated CotW fixture: " + TurnUndeadObserverRules.NotReleased(child.faultTargetDescription,
                kind == "throwing" ? "InvalidOperationException: " + ControlledDestroyFailure : null);
            string consumed;
            List<string> verdict = TurnUndeadObserverRules.ControlledFaultVerdict(owner, outcome.Cleanup.Failures, expected, recovered, out consumed);
            problems.AddRange(verdict);
            RecordWrappedOutcome(outcome, owner, consumed);
            cases[kind] = new JObject
            {
                ["targets"] = ((JObject)child.Result)["targets"], ["faultKind"] = ((JObject)child.Result)["faultKind"], ["secondAttempted"] = secondAttempted,
                ["firstRetainedByOwner"] = firstRetained, ["firstRecoveredByWrapper"] = recovered, ["isolationRestored"] = outcome.IsolationRestored,
                ["cleanupAttempted"] = Strings(outcome.Cleanup.Attempted), ["cleanupFailures"] = Strings(outcome.Cleanup.Failures),
                ["nextProbeRefusal"] = nextRefusal, ["expectedFault"] = NullableText(expected), ["consumed"] = NullableText(consumed), ["verdictProblems"] = Strings(verdict)
            };
            if (!secondAttempted) problems.Add(owner + ": the second owned object was not destroyed after the first one's failed attempt");
            if (!firstRetained) problems.Add(owner + ": the object whose release failed left its owner");
            if (outcome.IsolationRestored) problems.Add(owner + ": the slot reported restored isolation after a failed release");
            if (nextRefusal == null || nextRefusal.IndexOf("isolation was not restored", StringComparison.Ordinal) < 0) problems.Add(owner + ": the slot did not refuse reuse after a failed release");
            verdictClean(verdict.Count == 0);
        }

        /// <summary>
        /// Every object a child's release left alive (still in the child's ownership list) is taken over by this probe,
        /// so its own Release attempts it again; the child's report already names each one.
        /// </summary>
        private void AdoptSurvivors(TurnUndeadProbe child)
        {
            foreach (UnityEngine.Object survivor in child.isolatedObjects.Where(value => value != null).ToArray())
                if (!isolatedObjects.Contains(survivor)) isolatedObjects.Add(survivor);
        }

        /// <summary>Live instances of the fixture's private calculator type (only the copy-configuration check creates them).</summary>
        private static IEnumerable<UnityEngine.Object> CalculatorInstances() =>
            UnityEngine.Resources.FindObjectsOfTypeAll<KmgLoaderCompatHarness.CopyFailure.ContextCalculateAbilityParamsBasedOnClasses>().Cast<UnityEngine.Object>();

        /// <summary>The observation for one calculator instance present before the registration probe created anything.</summary>
        internal static string PreexistingCalculatorObservation(string description) =>
            "entry: calculator instance " + description + " already present, not owned by this probe (expected none before this probe creates its donor calculator)";

        /// <summary>
        /// A top-level probe ended while its spawned unit still exists, checked from outside: a first-turn probe is
        /// terminated directly through its slot at its first yield, with one live spawned unit and nothing waiting for
        /// it. Its Release requests the unit's destruction but cannot see it completed, so it must report the unit by
        /// identity and the slot must refuse reuse (no restored verdict while the unit may exist). This wrapper then takes
        /// responsibility, waits to see the unit removed, and only then consumes that one exact entry.
        /// </summary>
        private IEnumerable<object> UnitReleaseCheck()
        {
            Game.Instance.IsPaused = false;
            var slot = new ProbeSlot();
            childSlots.Add(slot);
            var child = new TurnUndeadProbe(TurnUndeadObserverRules.NestedMode); // no unit waiter
            const string owner = "first-turn-terminated-with-live-unit";
            slot.Begin(owner, child);
            ProbeOutcome outcome = null;
            UnitEntityData[] units = new UnitEntityData[0];
            int polls = 0;
            while (outcome == null && polls++ < 600)
            {
                if (child.silenced.Count > 0 && child.created.Count > 0 && Game.Instance.IsPaused)
                {
                    units = child.created.Where(u => u != null && !u.Destroyed).ToArray();
                    outcome = slot.Terminate(owner, "terminated directly at its first yield with a live spawned unit");
                    break;
                }
                outcome = slot.Poll(owner);
                if (outcome == null) yield return null;
            }
            if (outcome == null) { outcome = slot.Abandon("did not reach the interruption point"); problems.Add(owner + ": the first-turn probe never reached its first yield"); }
            HoldWrapped(outcome, owner);
            int liveAtRelease = units.Count(u => !u.Destroyed);
            string nextRefusal = null;
            try
            {
                slot.Begin("after " + owner, new TurnUndeadProbe("contracts"));
                slot.Terminate("after " + owner, "not run");
            }
            catch (InvalidOperationException e) { nextRefusal = e.Message; }
            // This wrapper takes responsibility for the unit and waits to see it removed (the recovery).
            AdoptPendingUnits(units);
            int frames = 0;
            while (frames < 30 && units.Any(u => !u.Destroyed))
            {
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                frames++;
                yield return null;
            }
            ConfirmUnitRemoval(owner);
            bool recovered = units.Length == 1 && units.All(u => u.Destroyed);
            string expected = units.Length == 1 ? "disposable units: " + TurnUndeadObserverRules.UnitRemovalUnconfirmed(units[0].UniqueId) : null;
            string consumed;
            List<string> verdict = TurnUndeadObserverRules.ControlledFaultVerdict(owner, outcome.Cleanup.Failures, expected, recovered, out consumed);
            problems.AddRange(verdict);
            RecordWrappedOutcome(outcome, owner, consumed);
            result["unitReleaseCheck"] = new JObject
            {
                ["units"] = new JArray(units.Select(u => (object)u.UniqueId).ToArray()), ["liveAtRelease"] = liveAtRelease,
                ["isolationRestored"] = outcome.IsolationRestored, ["cleanupAttempted"] = Strings(outcome.Cleanup.Attempted),
                ["cleanupFailures"] = Strings(outcome.Cleanup.Failures), ["nextProbeRefusal"] = nextRefusal,
                ["framesUntilRemoved"] = frames, ["removedAfterWait"] = recovered,
                ["expectedFault"] = NullableText(expected), ["consumed"] = NullableText(consumed), ["verdictProblems"] = Strings(verdict)
            };
            if (units.Length != 1) problems.Add("fixture: expected one live spawned unit at the first yield, found " + units.Length);
            if (liveAtRelease != units.Length) problems.Add(owner + ": the unit was already gone at release, so the check proves nothing");
            if (outcome.IsolationRestored) problems.Add(owner + ": the slot reported restored isolation while the spawned unit still existed");
            if (nextRefusal == null || nextRefusal.IndexOf("isolation was not restored", StringComparison.Ordinal) < 0) problems.Add(owner + ": the slot did not refuse reuse");
            if (Game.Instance.IsPaused) ObserveRestorationFailure(owner + ": the prior pause flag (false) was not restored");
        }

        /// <summary>
        /// The rollback probe's stage rule, checked from outside: its first private rollback is made to leave one menu
        /// child's parent set (a controlled fault). The probe must record exactly that difference, run no further
        /// publication on the fixture (no drift stage) and never signal rollback completion; its Release still releases
        /// the whole fixture, so isolation is restored; the live publication is unchanged.
        /// </summary>
        private IEnumerable<object> CotwRollbackStop()
        {
            Assembly cotw = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "CallOfTheWild");
            if (cotw == null) { problems.Add("CotW is not loaded"); yield break; }
            RecordLiveBaseline(cotw.GetType("CallOfTheWild.ChannelEnergyEngine", true));
            var slot = new ProbeSlot();
            childSlots.Add(slot);
            var child = new TurnUndeadProbe("cotw-rollback") { rollbackLeaveChange = true };
            const string owner = "cotw-rollback-with-incomplete-private-rollback";
            slot.Begin(owner, child);
            ProbeOutcome outcome = null;
            bool signalled = false;
            int polls = 0;
            while (outcome == null && polls++ < 600)
            {
                outcome = slot.Poll(owner);
                if (child.isolatedRolledBack) signalled = true;
                if (outcome == null) yield return null;
            }
            if (outcome == null) { outcome = slot.Abandon("timed out"); problems.Add(owner + ": the rollback probe did not finish"); }
            HoldWrapped(outcome, owner);
            RecordWrappedOutcome(outcome, owner, null);
            AdoptSurvivors(child);
            JObject steps = (JObject)((JObject)child.Result)["cotwRollback"];
            string expectedProblem = "isolated publication" + PrivateRollbackPrefix + "Cleric.parent";
            List<string> live = LiveDifferences();
            result["cotwRollbackStop"] = new JObject
            {
                ["childProblems"] = Strings(child.problems), ["stoppedAfter"] = steps == null ? null : steps["stoppedAfter"],
                ["driftStageRan"] = steps != null && steps["driftReported"] != null, ["rollbackCompleteSignalled"] = signalled || child.isolatedRolledBack,
                ["isolationRestored"] = outcome.IsolationRestored, ["cleanupFailures"] = Strings(outcome.Cleanup.Failures),
                ["isolatedObjectsRemaining"] = child.isolatedObjects.Count, ["substituteHoldersCleared"] = ForeignHolders().Count == 0,
                ["liveDifferences"] = Strings(live)
            };
            if (child.problems.Count != 1 || child.problems[0] != expectedProblem) problems.Add(owner + ": the rollback probe reported other than the one controlled difference: " + string.Join(" | ", child.problems.ToArray()));
            if (steps == null || (string)steps["stoppedAfter"] != "isolated publication (private rollback incomplete)") problems.Add(owner + ": the rollback probe did not stop at the incomplete private rollback");
            if (steps != null && steps["driftReported"] != null) problems.Add(owner + ": a further publication ran on the fixture after the incomplete rollback");
            if (signalled || child.isolatedRolledBack) problems.Add(owner + ": rollback completion was signalled although the snapshot did not match");
            if (!outcome.IsolationRestored) problems.Add(owner + ": the private fixture was not released whole: " + string.Join("; ", outcome.Cleanup.Failures.ToArray()));
            if (child.isolatedObjects.Count != 0 || ForeignHolders().Count != 0) ObserveRestorationFailure(owner + ": the rollback probe left " + child.isolatedObjects.Count + " fixture objects or substitute holders");
            foreach (string difference in live) ObserveRestorationFailure(difference);
        }

        /// <summary>The live packs registration writes to, each present pack once by identity.</summary>
        private static List<KeyValuePair<string, IDictionary<string, string>>> LiveTurnTextInputs()
        {
            var inputs = new List<KeyValuePair<string, IDictionary<string, string>>>();
            var seen = new List<LocalizationPack>();
            foreach (string name in new[] { "CurrentPack", "CurrentPackFast" })
            {
                FieldInfo field = typeof(LocalizationManager).GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                var pack = field == null ? null : field.GetValue(null) as LocalizationPack;
                if (pack == null || seen.Any(value => ReferenceEquals(value, pack))) continue;
                seen.Add(pack);
                inputs.Add(new KeyValuePair<string, IDictionary<string, string>>(name, pack.Strings));
            }
            return inputs;
        }

        private static IEnumerable<KeyValuePair<string, IDictionary<string, string>>> UnreadableInput(
            IEnumerable<KeyValuePair<string, IDictionary<string, string>>> inputs, string name) =>
            inputs.Select(pack => pack.Key == name ? new KeyValuePair<string, IDictionary<string, string>>(name, null) : pack);

        private static IEnumerable<string> ResolvedRegistrationActions(JToken row) =>
            (row?["coreActions"] as JObject)?.Properties().Select(prop => (string)prop.Value);

        private static bool LateCollisionBaselineCase(string kind) => kind == RejectedPaladinBaseline || kind == LateUnreadablePack;

        private static string ExpectedRegistrationCollision(string key) => ObservedPrefix +
            (key == CoreFeatNameKey ? "healthy: core registration localization collision: "
                : "healthy: paladin extra-route localization collision: drift: ") +
            "InvalidOperationException: Localization key collision for '" + key + "'.";

        private void ObserveRegistrationText(string stage, IEnumerable<KeyValuePair<string, IDictionary<string, string>>> inputs,
            IDictionary<string, string> original, IList<string> originalPacks, IList<string> requiredKeys)
        {
            var readable = TurnTextPacks(inputs, out List<string> unreadable);
            List<string> names = readable.Select(pack => pack.Key).ToList();
            Dictionary<string, string> now = TurnTexts(readable);
            foreach (string failure in EntryTurnTextFailures(now, names, unreadable, requiredKeys, stage))
                ObserveRestorationFailure(failure);
            foreach (string pack in originalPacks.Except(names).Except(unreadable))
                ObserveRestorationFailure(stage + ": the original localization pack " + pack + " is absent");
            foreach (string pack in names.Except(originalPacks))
                ObserveRestorationFailure(stage + ": an unexpected localization pack " + pack + " is present");
            foreach (var originalEntry in original)
                if (now.TryGetValue(originalEntry.Key, out string value) && value != originalEntry.Value)
                    ObserveRestorationFailure(stage + ": original Turn text changed at " + originalEntry.Key);
        }

        private static string BaselinePackFailure(string pack, string key, string reason) =>
            "healthy: localization baseline " + pack + " is " + reason + " for " + key;

        private bool ValidCorrectionBaseline(string key, string accepted, IDictionary<string, string> current, IDictionary<string, string> fast)
        {
            bool valid = true;
            foreach (var pack in new[] { new KeyValuePair<string, IDictionary<string, string>>("CurrentPack", current),
                new KeyValuePair<string, IDictionary<string, string>>("CurrentPackFast", fast) })
            {
                if (pack.Value != null && pack.Value.TryGetValue(key, out string value) && value == accepted) continue;
                ObserveRestorationFailure(BaselinePackFailure(pack.Key, key, pack.Value == null ? "unreadable" : "rejected"));
                valid = false;
            }
            return valid;
        }

        // The original packs and dictionaries are never edited. The private copies are visible only during this
        // synchronous invocation of the actual factory on the private blueprint library.
        private object RegisterWithPrivateLocalization(string key, Func<object> invoke, JObject evidence,
            params string[] rebuiltKeys)
        {
            LocalizationPack current = LocalizationManager.CurrentPack, fast = LocalizationManager.CurrentPackFast;
            // The central feat name is required. The separate Extra action key exercises the optional route boundary.
            // Both keys carry the plain "Turn Undead" title.
            const string accepted = "Turn Undead";
            if (key != null && !ValidCorrectionBaseline(key, accepted, current?.Strings, fast?.Strings)) return null;
            if (current?.Strings == null || fast?.Strings == null || ReferenceEquals(current, fast))
            {
                ObserveRestorationFailure("The private registration baseline requires two distinct readable localization packs.");
                return null;
            }
            if (key != null && registrationLateBaselineFault != null)
            {
                // Simulate drift after entry using private inputs only. The live packs and their references stay intact.
                var rejected = new Dictionary<string, string> { [key] = "Turn Undead (Paladin)" };
                var currentInput = registrationLateBaselineFault == LateUnreadablePack ? null : rejected;
                var fastInput = registrationLateBaselineFault == LateUnreadablePack ? fast.Strings : rejected;
                evidence["privateBaselineFaultApplied"] = true;
                if (!ValidCorrectionBaseline(key, accepted, currentInput, fastInput)) return null;
            }
            var currentCopy = new LocalizationPack { Locale = current.Locale, Source = current.Source,
                Strings = new Dictionary<string, string>(current.Strings, current.Strings.Comparer) };
            var fastCopy = new LocalizationPack { Locale = fast.Locale, Source = fast.Source,
                Strings = new Dictionary<string, string>(fast.Strings, fast.Strings.Comparer) };
            // A private candidate may legitimately generate different text for the exact changed contract.
            foreach (string rebuiltKey in rebuiltKeys)
            {
                currentCopy.Strings.Remove(rebuiltKey);
                fastCopy.Strings.Remove(rebuiltKey);
            }
            if (rebuiltKeys.Length != 0) evidence["rebuiltPrivateText"] = new JArray(rebuiltKeys);
            if (key != null)
            {
                currentCopy.Strings[key] = fastCopy.Strings[key] = ConflictingValueControl;
                evidence["privateCollisionKey"] = key;
                evidence["privateCollisionPacks"] = new JArray("CurrentPack", "CurrentPackFast");
            }
            try
            {
                LocalizationManager.CurrentPack = currentCopy;
                LocalizationManager.CurrentPackFast = fastCopy;
                return invoke();
            }
            finally
            {
                LocalizationManager.CurrentPack = current;
                LocalizationManager.CurrentPackFast = fast;
                if (key == null)
                    evidence["privateNewTextKeys"] = new JArray(currentCopy.Strings.Keys.Except(current.Strings.Keys)
                        .OrderBy(value => value, StringComparer.Ordinal));
                bool restored = ReferenceEquals(LocalizationManager.CurrentPack, current) &&
                    ReferenceEquals(LocalizationManager.CurrentPackFast, fast) &&
                    (key == null ||
                        current.Strings.TryGetValue(key, out string restoredCurrent) && restoredCurrent == accepted &&
                        fast.Strings.TryGetValue(key, out string restoredFast) && restoredFast == accepted);
                evidence["privatePacksRestored"] = restored;
                if (!restored) ObserveRestorationFailure("The live localization packs were not restored after private registration.");
            }
        }

        /// <summary>Reads live or private pack inputs. A present pack with no string dictionary is unreadable.</summary>
        private static List<KeyValuePair<string, IDictionary<string, string>>> TurnTextPacks(
            IEnumerable<KeyValuePair<string, IDictionary<string, string>>> inputs, out List<string> unreadable)
        {
            var readable = new List<KeyValuePair<string, IDictionary<string, string>>>();
            unreadable = new List<string>();
            foreach (var pack in inputs)
            {
                if (pack.Value == null) unreadable.Add(pack.Key);
                else readable.Add(pack);
            }
            return readable;
        }

        private static Dictionary<string, string> TurnTexts() => TurnTexts(out _);

        private static Dictionary<string, string> TurnTexts(out List<string> unreadable) =>
            TurnTexts(TurnTextPacks(LiveTurnTextInputs(), out unreadable));

        /// <summary>The localization strings of every Turn key, keyed "pack/key".</summary>
        private static Dictionary<string, string> TurnTexts(IEnumerable<KeyValuePair<string, IDictionary<string, string>>> packs)
        {
            var texts = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pack in packs)
                foreach (var pair in pack.Value)
                    if (pair.Key.StartsWith("KMG.TurnUndead.", StringComparison.Ordinal) || pair.Key.StartsWith("KMG.Feat.TurnUndead.", StringComparison.Ordinal))
                        texts[pack.Key + "/" + pair.Key] = pair.Value;
            return texts;
        }

        /// <summary>Registration requires every key in each pack, with matching values across packs.</summary>
        private static List<string> EntryTurnTextFailures(IDictionary<string, string> texts, IList<string> packs,
            IEnumerable<string> unreadable, IEnumerable<string> requiredKeys, string stage = "entry")
        {
            var failures = unreadable.Select(pack => UnreadablePackObservation(pack, stage)).ToList();
            if (texts.Count == 0)
            {
                failures.Add(stage + EmptyTextBaselineDescription);
                return failures;
            }
            foreach (string key in requiredKeys)
            {
                var values = new HashSet<string>(StringComparer.Ordinal);
                foreach (string pack in packs)
                {
                    if (texts.TryGetValue(pack + "/" + key, out string value))
                    {
                        if (string.IsNullOrEmpty(value))
                            failures.Add(stage + ": required Turn text key " + key + " has no value in localization pack " + pack);
                        else values.Add(value);
                    }
                    else failures.Add(MissingTextKeyObservation(key, pack, stage));
                }
                if (values.Count > 1) failures.Add(ConflictingTextValueObservation(key, packs, stage));
            }
            return failures;
        }

        /// <summary>Live Turn-named objects (the names every Turn blueprint and component the product builds carries).</summary>
        private static List<UnityEngine.Object> TurnObjects() => UnityEngine.Resources.FindObjectsOfTypeAll<ScriptableObject>()
            .Where(o => o != null && (o.name.StartsWith("KMG_TurnUndead", StringComparison.Ordinal) || o.name.StartsWith("$KMG_TurnUndead", StringComparison.Ordinal)))
            .Cast<UnityEngine.Object>().ToList();

        /// <summary>
        /// The Turn text keys registration creates (TurnUndeadBlueprints: flight, feat, duration and saving-throw text, and
        /// a name and description per action route: each source's display name, plus PaladinExtra when the extra route is
        /// registered).
        /// </summary>
        private static List<string> RequiredTurnTextKeys(object liveSet)
        {
            var keys = new List<string> { "KMG.TurnUndead.Fleeing.Name", "KMG.TurnUndead.Fleeing.Description", "KMG.Feat.TurnUndead.Name",
                "KMG.Feat.TurnUndead.Description", "KMG.TurnUndead.Duration", "KMG.TurnUndead.SavingThrow" };
            var routes = new List<string>();
            foreach (object source in (Array)Member(liveSet, "Sources"))
            {
                routes.Add((string)Member(Member(source, "Contract"), "DisplayName"));
                if (Member(source, "ExtraMenuChild") != null) routes.Add("PaladinExtra");
            }
            foreach (string route in routes) { keys.Add("KMG.TurnUndead." + route + ".Name"); keys.Add("KMG.TurnUndead." + route + ".Description"); }
            return keys;
        }

        /// <summary>Live Unity objects that a constructed extra-route child owns or is (by its product names).</summary>
        private static List<UnityEngine.Object> ExtraRouteObjects() => UnityEngine.Resources.FindObjectsOfTypeAll<ScriptableObject>()
            .Where(o => o != null && (o.name.StartsWith("KMG_TurnUndead_PaladinExtra", StringComparison.Ordinal) || o.name.StartsWith("$KMG_TurnUndead_PaladinExtra", StringComparison.Ordinal)))
            .Cast<UnityEngine.Object>().ToList();

        private static int ExtraRouteObjectCount() => ExtraRouteObjects().Count;

        private sealed class ByReference : IEqualityComparer<object>
        {
            public new bool Equals(object x, object y) => ReferenceEquals(x, y);
            public int GetHashCode(object value) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(value);
        }

        /// <summary>
        /// The ScriptableObjects reachable from <paramref name="root"/> through its serialized fields (components, the
        /// elements and arrays inside them), without descending into other blueprints: the objects that belong to it.
        /// </summary>
        private static HashSet<UnityEngine.Object> ReachableObjects(UnityEngine.Object root, List<string> unreadable)
        {
            var reachable = new HashSet<UnityEngine.Object>();
            var visited = new HashSet<object>(new ByReference());
            var pending = new Stack<KeyValuePair<object, int>>();
            pending.Push(new KeyValuePair<object, int>(root, 0));
            while (pending.Count > 0)
            {
                KeyValuePair<object, int> next = pending.Pop();
                object value = next.Key;
                if (value == null || next.Value > 24) continue;
                Type type = value.GetType();
                if (type.IsPrimitive || type.IsEnum || value is string || value is decimal || value is Delegate || value is Type || value is MemberInfo) continue;
                if (!type.IsValueType && !visited.Add(value)) continue;
                var unityObject = value as UnityEngine.Object;
                if (!ReferenceEquals(unityObject, null))
                {
                    if (unityObject == null || !(unityObject is ScriptableObject)) continue;
                    reachable.Add(unityObject);
                    if (unityObject is BlueprintScriptableObject && !ReferenceEquals(unityObject, root)) continue;
                }
                if (value is IEnumerable)
                {
                    try
                    {
                        foreach (object item in (IEnumerable)value) pending.Push(new KeyValuePair<object, int>(item, next.Value + 1));
                    }
                    catch (Exception exception) { unreadable.Add(type.Name + ": " + exception.GetType().Name); }
                    continue;
                }
                if (ReferenceEquals(unityObject, null) && type.Namespace != null && type.Namespace.StartsWith("System", StringComparison.Ordinal)) continue;
                for (Type current = type; current != null && current != typeof(object) && current != typeof(UnityEngine.Object); current = current.BaseType)
                    foreach (FieldInfo field in current.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        object fieldValue;
                        try { fieldValue = field.GetValue(value); }
                        catch (Exception) { continue; }
                        pending.Push(new KeyValuePair<object, int>(fieldValue, next.Value + 1));
                    }
            }
            return reachable;
        }

        private static void SetAutoProperty(object instance, string name, object value)
        {
            PropertyInfo property = instance.GetType().GetProperty(name, Any);
            MethodInfo setter = property == null ? null : property.GetSetMethod(true);
            if (setter != null) { setter.Invoke(instance, new[] { value }); return; }
            FieldInfo backing = instance.GetType().GetField("<" + name + ">k__BackingField", Any);
            if (backing == null) throw new MissingMemberException(instance.GetType().FullName, name);
            backing.SetValue(instance, value);
        }

        // ---------------------------------------------------------------- CotW gameplay: progression DC and paladin payment

        private sealed class ProbeCastResult
        {
            internal bool Available;
            internal string Problem;
            internal UnitUseAbility Command;
        }

        private UnitEntityData CotwCaster(string label, Vector3 at)
        {
            UnitEntityData unit = SpawnFriendly(label, at);
            unit.Descriptor.Stats.Charisma.BaseValue = 16;
            return unit;
        }

        /// <summary>A menu child cast the way the variant menu does: converted from the caster's wrapper ability.</summary>
        private ProbeCastResult CastVariant(UnitEntityData caster, BlueprintAbility child, out int seq)
        {
            Ability wrapperFact = child.Parent == null ? null : caster.Descriptor.Abilities.GetAbility(child.Parent);
            seq = Seq;
            if (wrapperFact == null) return new ProbeCastResult { Problem = "the caster has no " + (child.Parent == null ? "parent wrapper" : child.Parent.name) + " for " + child.name };
            var data = new AbilityData(new AbilityData(wrapperFact), child);
            var cast = new ProbeCastResult { Available = data.IsAvailableForCast };
            if (!cast.Available) return cast;
            var command = new UnitUseAbility(data, new TargetWrapper(caster));
            command.IgnoreCooldown(null);
            caster.Commands.InterruptAll(true);
            caster.Commands.Run(command);
            cast.Command = command;
            return cast;
        }

        private static bool VariantAvailable(UnitEntityData unit, BlueprintAbility child)
        {
            Ability wrapperFact = child.Parent == null ? null : unit.Descriptor.Abilities.GetAbility(child.Parent);
            return wrapperFact != null && new AbilityData(new AbilityData(wrapperFact), child).IsAvailableForCast;
        }

        /// <summary>Every tracked unit that rolled a save against this cast's source ability since <paramref name="seq"/>.</summary>
        private JArray Recipients(int seq) => new JArray(trace.Events
            .Where(e => (int)e["seq"] > seq && (string)e["what"] == "save" && (string)e["sourceAbility"] == turnSource)
            .Select(e => (object)new JObject { ["unit"] = e["unit"], ["dc"] = e["dc"], ["passed"] = e["passed"], ["natural"] = e["natural"] }).ToArray());

        private static IEnumerable<object> WaitFor(ProbeCastResult cast)
        {
            if (cast.Command == null) yield break;
            foreach (object step in Settle(0.0, 30f, () => cast.Command.IsFinished && (cast.Command.ExecutionProcess == null || cast.Command.ExecutionProcess.IsEnded))) yield return step;
        }

        /// <summary>
        /// CotW profile gameplay through the Turn menu children: (1) the DC follows the channel's CotW progression,
        /// counting Holy Vindicator levels but not fighter levels; (2) the paladin's two payment routes each spend only
        /// their own pool at their own cost, and the extra-channel route is unavailable without extra-channel uses.
        /// Disclosed fixture: Holy Vindicator levels added directly (prerequisites are not the subject), alignment set
        /// lawful good, Extra Channel (Paladin) added as a fact, pools restored to their maximum, lowered Will totals.
        /// </summary>
        private IEnumerable<object> CotwGameplay()
        {
            Assembly cotw = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "CallOfTheWild");
            if (cotw == null) { problems.Add("CotW is not loaded"); yield break; }
            SilenceArea();
            Game.Instance.IsPaused = true;
            var clericClass = Blueprint<BlueprintCharacterClass>(ClericClass);
            var holyVindicator = Blueprint<BlueprintCharacterClass>(CotwProgressionClasses[0]);
            var channel = Blueprint<BlueprintFeature>(ChannelPositive);

            // ---- DC progression
            BlueprintAbility clericChild = (BlueprintAbility)Member(SourceOf("Cleric"), "MenuChild");
            turnSource = clericChild.AssetGuid;
            var progression = new JArray();
            result["dcProgression"] = progression;
            foreach (bool vindicator in new[] { true, false })
            {
                float side = vindicator ? 6f : -6f;
                UnitEntityData caster = CotwCaster(vindicator ? "VindicatorCleric" : "FighterCleric", Spot(0f, side));
                Level(caster, clericClass, 5);
                if (!caster.Descriptor.HasFact(channel)) caster.Descriptor.AddFact(channel);
                if (vindicator)
                {
                    caster.Descriptor.Progression.AddClassLevel(holyVindicator);
                    caster.Descriptor.Progression.AddClassLevel(holyVindicator);
                }
                else Level(caster, Blueprint<BlueprintCharacterClass>(FighterClass), 2);
                caster.Descriptor.AddFact(Feat);
                UnitEntityData skeleton = SpawnNative(Skeleton, "skeleton", Spot(2.5f, side));
                skeleton.Stats.SaveWill.BaseValue = -100;
                yield return null;
                int clericLevel = caster.Descriptor.Progression.GetClassLevel(clericClass);
                int vindicatorLevel = caster.Descriptor.Progression.GetClassLevel(holyVindicator);
                int expectedDc = 10 + (clericLevel + vindicatorLevel) / 2 + caster.Stats.Charisma.Bonus;
                int seq;
                ProbeCastResult cast = CastVariant(caster, clericChild, out seq);
                foreach (object step in WaitFor(cast)) yield return step;
                string label = vindicator ? "cleric 5 / Holy Vindicator 2" : "cleric 5 / fighter 2";
                var row = new JObject
                {
                    ["build"] = label, ["clericLevel"] = clericLevel, ["holyVindicatorLevel"] = vindicatorLevel,
                    ["characterLevel"] = caster.Descriptor.Progression.CharacterLevel, ["charismaBonus"] = caster.Stats.Charisma.Bonus,
                    ["expectedDc"] = expectedDc, ["available"] = cast.Available, ["castProblem"] = cast.Problem, ["saves"] = Saves(skeleton, seq),
                    ["recipients"] = Recipients(seq)
                };
                progression.Add(row);
                if (vindicator && vindicatorLevel != 2) problems.Add("fixture: the Holy Vindicator levels were not added");
                if (cast.Problem != null || !cast.Available) { problems.Add(label + ": the cleric Turn menu child could not be cast: " + (cast.Problem ?? "unavailable")); continue; }
                row["outcome"] = Judge(label + ": skeleton", skeleton, true, seq, expectedDc);
            }

            // ---- Paladin payment routes
            object paladinSource = SourceOf("Paladin");
            var paladinChild = (BlueprintAbility)Member(paladinSource, "MenuChild");
            var extraChild = (BlueprintAbility)Member(paladinSource, "ExtraMenuChild");
            if (extraChild == null) { problems.Add("the CotW paladin extra-channel child is not registered"); yield break; }
            FieldInfo extraFeatField = SafeTypes(cotw).Select(t => t.GetField("paladin_channel_extra", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)).FirstOrDefault(f => f != null);
            var extraFeat = extraFeatField == null ? null : extraFeatField.GetValue(null) as BlueprintFeature;
            if (extraFeat == null) { problems.Add("CotW's Extra Channel (Paladin) feat was not found"); yield break; }
            var layOnHands = Blueprint<BlueprintAbilityResource>("9dedf41d995ff4446a181f143c3db98c");
            var extraPool = Blueprint<BlueprintAbilityResource>(CotwPaladinExtraResource);
            var paladinClass = Blueprint<BlueprintCharacterClass>("bfa11238e7ae3544bbeb4d0b92e897ec");
            var paladinChannel = Blueprint<BlueprintFeature>("cb6d55dda5ab906459d18a435994a760");
            var payment = new JObject();
            result["paladinPayment"] = payment;
            UnitEntityData withExtra = null, withoutExtra = null;
            foreach (bool extra in new[] { true, false })
            {
                UnitEntityData paladin = CotwCaster(extra ? "ExtraPaladin" : "PlainPaladin", Spot(-4f, extra ? 3f : -3f));
                paladin.Descriptor.Alignment.Set(Alignment.LawfulGood);
                Level(paladin, paladinClass, 4);
                if (!paladin.Descriptor.HasFact(paladinChannel)) paladin.Descriptor.AddFact(paladinChannel);
                paladin.Descriptor.AddFact(Feat);
                if (extra) paladin.Descriptor.AddFact(extraFeat);
                yield return null;
                paladin.Descriptor.Resources.Restore(layOnHands);
                if (paladin.Descriptor.Resources.ContainsResource(extraPool)) paladin.Descriptor.Resources.Restore(extraPool);
                if (extra) withExtra = paladin; else withoutExtra = paladin;
            }
            payment["setup"] = new JObject
            {
                ["paladinLevel"] = withExtra.Descriptor.Progression.GetClassLevel(paladinClass), ["alignment"] = withExtra.Descriptor.Alignment.Value.ToString(),
                ["layOnHands"] = withExtra.Descriptor.Resources.GetResourceAmount(layOnHands), ["extraPool"] = withExtra.Descriptor.Resources.GetResourceAmount(extraPool),
                ["wrapper"] = paladinChild.Parent == null ? null : paladinChild.Parent.AssetGuid + ":" + paladinChild.Parent.name,
                ["extraChildParent"] = extraChild.Parent == null ? null : extraChild.Parent.AssetGuid,
                ["withoutFeat"] = new JObject
                {
                    ["extraPool"] = withoutExtra.Descriptor.Resources.GetResourceAmount(extraPool), ["layOnHands"] = withoutExtra.Descriptor.Resources.GetResourceAmount(layOnHands),
                    ["extraChildAvailable"] = VariantAvailable(withoutExtra, extraChild), ["layOnHandsChildAvailable"] = VariantAvailable(withoutExtra, paladinChild)
                }
            };
            if (extraChild.Parent == null || extraChild.Parent != paladinChild.Parent) problems.Add("the extra-channel child is not under the paladin channel wrapper");
            if (withExtra.Descriptor.Resources.GetResourceAmount(extraPool) < 1) problems.Add("fixture: the Extra Channel (Paladin) feat gave no extra-channel uses");
            if (VariantAvailable(withoutExtra, extraChild)) problems.Add("the extra-channel Turn child is castable without extra-channel uses");
            if (!VariantAvailable(withoutExtra, paladinChild)) problems.Add("the lay on hands Turn child is not castable for a paladin with lay on hands uses");
            int dc = 10 + withExtra.Descriptor.Progression.GetClassLevel(paladinClass) / 2 + withExtra.Stats.Charisma.Bonus;
            foreach (BlueprintAbility child in new[] { extraChild, paladinChild })
            {
                bool viaExtra = child == extraChild;
                turnSource = child.AssetGuid;
                UnitEntityData skeleton = SpawnNative(Skeleton, "skeleton", Spot(-1.5f, viaExtra ? 4.5f : 1.5f));
                skeleton.Stats.SaveWill.BaseValue = -100;
                yield return null;
                int layBefore = withExtra.Descriptor.Resources.GetResourceAmount(layOnHands), extraBefore = withExtra.Descriptor.Resources.GetResourceAmount(extraPool);
                int seq;
                ProbeCastResult cast = CastVariant(withExtra, child, out seq);
                foreach (object step in WaitFor(cast)) yield return step;
                int layAfter = withExtra.Descriptor.Resources.GetResourceAmount(layOnHands), extraAfter = withExtra.Descriptor.Resources.GetResourceAmount(extraPool);
                string label = viaExtra ? "extra-channel route" : "lay on hands route";
                var row = new JObject
                {
                    ["available"] = cast.Available, ["castProblem"] = cast.Problem, ["layOnHands"] = new JArray(layBefore, layAfter),
                    ["extraPool"] = new JArray(extraBefore, extraAfter), ["expectedDc"] = dc, ["saves"] = Saves(skeleton, seq),
                    ["recipients"] = Recipients(seq), ["effectCheckedOn"] = skeleton.UniqueId
                };
                payment[viaExtra ? "extraRoute" : "layOnHandsRoute"] = row;
                if (cast.Problem != null || !cast.Available) { problems.Add(label + ": not castable: " + (cast.Problem ?? "unavailable")); continue; }
                if (viaExtra && (extraAfter != extraBefore - 1 || layAfter != layBefore)) problems.Add(label + " spent lay on hands " + layBefore + "->" + layAfter + " and extra " + extraBefore + "->" + extraAfter + ", expected one extra use only");
                if (!viaExtra && (layAfter != layBefore - 2 || extraAfter != extraBefore)) problems.Add(label + " spent lay on hands " + layBefore + "->" + layAfter + " and extra " + extraBefore + "->" + extraAfter + ", expected two lay on hands uses only");
                row["outcome"] = Judge(label + ": skeleton", skeleton, true, seq, dc);
            }
        }

        private static IEnumerable<Type> SafeTypes(Assembly assembly)
        {
            try { return assembly.GetTypes(); }
            catch (ReflectionTypeLoadException e) { return e.Types.Where(t => t != null); }
        }
    }
}

namespace CallOfTheWild.NewMechanics
{
    // Substitute for the optional publication probe. It has the provider's expected type name
    // and an incompatible list field. It is never part of a loaded provider's blueprints.
    public sealed class ContextIncreaseCasterLevelForSelectedSpells : BlueprintComponent
    {
        public string spells;
    }
}

namespace KmgLoaderCompatHarness.CopyFailure
{
    /// <summary>
    /// Named like Call of the Wild's multi-class DC calculator, but an unrelated type with an incomplete
    /// contract. The isolated probe verifies that it is rejected without cloning it.
    /// </summary>
    public sealed class ContextCalculateAbilityParamsBasedOnClasses : ContextAbilityParamsCalculator
    {
        public BlueprintCharacterClass[] CharacterClasses = new BlueprintCharacterClass[0];

        public override Kingmaker.UnitLogic.Abilities.AbilityParams Calculate(Kingmaker.UnitLogic.Mechanics.MechanicsContext context)
        {
            return null;
        }
    }
}
