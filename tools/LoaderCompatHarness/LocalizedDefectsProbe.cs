using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityModManagerNet;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// The product's own readers against live provider state that is wrong in one way at a time: the host's maps, its library,
    /// its start hook, a provider that is off, and the finished Rage. Each case puts back exactly what it changed.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string FavoredClassNamespace = "KingmakerGunslinger.FavoredClass.";

        private IEnumerator<object> LocalizedLiveDefects()
        {
            var rows = new JArray();
            Record["cases"] = rows;
            HostDefects(rows);
            RageDefects(rows);
            Record["count"] = rows.Count;
            string[] wrong = rows.Where(row => (bool?)row["passed"] != true).Select(row => (string)row["case"]).ToArray();
            Expect(rows.Count == 41 && wrong.Length == 0, rows.Count + " live defects, wrong: " + string.Join(", ", wrong));
            yield break;
        }

        private void HostDefects(JArray rows)
        {
            bool reference = Id("build") == "reference";
            object context = ProductContext();
            string gunslinger = Id("class");
            MethodInfo resolve = Product(FavoredClassNamespace + "FavoredClassHostAdapter").GetMethod("Resolve", Any),
                resolveStack = Product(FavoredClassNamespace + "FavoredClassHostAdapter").GetMethod("ResolveStack", Any);
            Func<string> read = () =>
            {
                object host = resolve.Invoke(null, new[] { context, gunslinger });
                Func<string, string> reason = name => Member(Member(host, name), "State") + ":" + Member(Member(host, name), "Reason");
                object stack = Member(resolveStack.Invoke(null, new[] { context }), "Decision");
                return string.Join("|", new[] { reason("Decision"), reason("GunslingerDecision"), reason("RaceDecision"), Member(stack, "State") + ":" + Member(stack, "Reason") });
            };
            string ready = read();
            Record["ready"] = ready;
            string[] settled = ready.Split('|');
            Expect(settled.All(value => value.StartsWith("Ready", StringComparison.Ordinal)), "the settled host: " + ready);
            // Expected answers for bonuses, our own class, Mostly Human access and combined archetype. Null: as settled.
            Action<string, string[], Action, Action> check = (name, expected, arrange, restore) =>
            {
                string wanted = string.Join("|", expected.Select((value, index) => value ?? settled[index]).ToArray());
                var row = new JObject { ["case"] = name, ["expected"] = wanted };
                rows.Add(row);
                try { arrange(); row["found"] = read(); }
                catch (Exception exception) { row["found"] = exception.ToString(); }
                finally { restore(); }
                row["after"] = read();
                row["passed"] = (string)row["found"] == wanted && (string)row["after"] == ready;
            };
            Assembly favored = AppDomain.CurrentDomain.GetAssemblies().Single(value => value.GetName().Name == "ZFavoredClass");
            Type core = favored.GetType("ZFavoredClass.Core", true), main = favored.GetType("ZFavoredClass.Main", true);
            Func<Type, string, object> get = (owner, name) => owner.GetField(name, Any).GetValue(null);
            Action<Type, string, object> set = (owner, name, value) => owner.GetField(name, Any).SetValue(null, value);
            var progressions = (IDictionary)get(core, "class_guid_progression_map");
            var selections = (IDictionary)get(core, "class_guid_bonus_selection_map");
            var progression = (BlueprintProgression)progressions[gunslinger];
            var selection = (BlueprintFeatureSelection)selections[gunslinger];
            string incomplete = "IncompleteInitialization:", missing = "GunslingerMissing:";

            // Our own class: only our own class.
            check("our class not scanned", new[] { null, missing + "gunslinger-not-scanned", null, null },
                () => { progressions.Remove(gunslinger); selections.Remove(gunslinger); },
                () => { progressions[gunslinger] = progression; selections[gunslinger] = selection; });
            BlueprintProgression progressionTwin = UnityEngine.Object.Instantiate(progression);
            BlueprintFeatureSelection selectionTwin = UnityEngine.Object.Instantiate(selection);
            check("our class progression replaced by an equal object", new[] { null, missing + "gunslinger-row-replaced", null, null },
                () => progressions[gunslinger] = progressionTwin, () => progressions[gunslinger] = progression);
            check("our bonus menu replaced by an equal object", new[] { null, missing + "gunslinger-row-replaced", null, null },
                () => selections[gunslinger] = selectionTwin, () => selections[gunslinger] = selection);
            LevelEntry[] levels = progression.LevelEntries;
            check("one of our levels twice and one missing", new[] { null, missing + "gunslinger-progression-shape", null, null },
                () => progression.LevelEntries = levels.Take(19).Concat(levels.Take(1)).ToArray(), () => progression.LevelEntries = levels);
            check("two bonuses at one of our levels", new[] { null, missing + "gunslinger-progression-shape", null, null },
                () => progression.LevelEntries = levels.Take(19).Concat(new[] { new LevelEntry { Level = levels[19].Level,
                    Features = levels[19].Features.Concat(new BlueprintFeatureBase[] { selection }).ToList() } }).ToArray(), () => progression.LevelEntries = levels);
            var choice = (BlueprintFeatureSelection)get(core, "favored_class_selection");
            BlueprintFeature[] offered = choice.AllFeatures;
            check("our class not offered", new[] { null, missing + "gunslinger-progression-not-offered", null, null },
                () => choice.AllFeatures = offered.Where(value => value != progression).ToArray(), () => choice.AllFeatures = offered);
            BlueprintFeature[] leaves = selection.AllFeatures;
            object hitPoint = Member(get(core, "favored_hp"), "full");
            check("our menu without the hit point", new[] { null, incomplete + "generic-rewards-missing", null, null },
                () => selection.AllFeatures = leaves.Where(value => !ReferenceEquals(value, hitPoint)).ToArray(), () => selection.AllFeatures = leaves);

            // The host's other objects. The reference files are taken at their word there; another build is not.
            string graph = reference ? null : incomplete + "unverified-graph";
            string other = progressions.Keys.Cast<string>().First(value => value != gunslinger);
            object otherMenu = selections[other];
            BlueprintFeatureSelection otherTwin = UnityEngine.Object.Instantiate((BlueprintFeatureSelection)otherMenu);
            check("another class's menu replaced", new[] { graph, graph, null, null }, () => selections[other] = otherTwin, () => selections[other] = otherMenu);
            check("another class without a menu", new[] { graph, graph, null, null }, () => selections.Remove(other), () => selections[other] = otherMenu);
            int ranks = ((BlueprintFeature)hitPoint).Ranks;
            check("the hit point with one rank", new[] { graph, graph, null, null }, () => ((BlueprintFeature)hitPoint).Ranks = 1, () => ((BlueprintFeature)hitPoint).Ranks = ranks);

            object skills = get(core, "favored_skill");
            FieldInfo whole = skills.GetType().GetField("full", Any);
            object wholeSkill = whole.GetValue(skills);
            check("the part of a skill rank in place of the whole one", new[] { graph, graph, null, null }, () => whole.SetValue(skills, Member(skills, "partial")), () => whole.SetValue(skills, wholeSkill));

            // Whether the host has finished, and on which library.
            check("no favored class choice", new[] { incomplete + "favored-class-selection-missing", incomplete + "favored-class-selection-missing", null, null },
                () => set(core, "favored_class_selection", null), () => set(core, "favored_class_selection", choice));
            object last = get(core, "prestigious_spellcaster");
            check("the host's load did not finish", Enumerable.Repeat(incomplete + "core-load-incomplete", 4).ToArray(),
                () => set(core, "prestigious_spellcaster", null), () => set(core, "prestigious_spellcaster", last));
            string notLive = incomplete + "completion-object-not-live";
            check("another registered choice in place of the host's last one", Enumerable.Repeat(notLive, 4).ToArray(),
                () => set(core, "prestigious_spellcaster", choice), () => set(core, "prestigious_spellcaster", last));
            BlueprintFeatureSelection lastTwin = UnityEngine.Object.Instantiate((BlueprintFeatureSelection)last);
            Record["twinHasTheGuid"] = lastTwin.AssetGuid == ((BlueprintFeatureSelection)last).AssetGuid;
            Expect((bool)Record["twinHasTheGuid"], "the copy of the host's last choice has another GUID");
            check("the host's last choice as an equal object outside the library", Enumerable.Repeat(notLive, 4).ToArray(),
                () => set(core, "prestigious_spellcaster", lastTwin), () => set(core, "prestigious_spellcaster", last));
            const string malformed = "zz23456789abcdef0123456789abcdef";
            check("a class map key that is no identity", new[] { graph, graph, null, null },
                () => { progressions[malformed] = progression; selections[malformed] = selection; },
                () => { progressions.Remove(malformed); selections.Remove(malformed); });
            object library = get(main, "library");
            var stale = ScriptableObject.CreateInstance<LibraryScriptableObject>();
            check("the host on another library", Enumerable.Repeat(incomplete + "library-not-live", 4).ToArray(), () => set(main, "library", stale), () => set(main, "library", library));
            check("the host without a library", Enumerable.Repeat(incomplete + "library-unassigned", 4).ToArray(), () => set(main, "library", null), () => set(main, "library", library));

            // What only our bonuses read: they are declined, and the race check and the combinations stay.
            HarmonyInstance reader = HarmonyInstance.Create("KmgLoaderCompatHarness.Reader");
            Type adapter = Product(FavoredClassNamespace + "FavoredClassHostAdapter");
            foreach (var step in new[] { Tuple.Create("MissingStatic", "UnsupportedBinary:required-member", "when it is checked"),
                Tuple.Create("ReadStatic", incomplete + "unreadable-rewards", "when it is read again") })
            {
                MethodInfo target = adapter.GetMethod(step.Item1, Any), fault = typeof(DeedLifecycleProbe).GetMethod("AmbiguousBonusMap", Any);
                check("the bonus map is ambiguous " + step.Item3, new[] { step.Item2, step.Item2, null, null },
                    () => reader.Patch(target, new HarmonyMethod(fault)), () => reader.Unpatch(target, fault));
            }

            // The host's start: only our bonuses rest on it here, for the others look at what it left.
            HarmonyInstance harmony = HarmonyInstance.Create("KmgLoaderCompatHarness.Defects");
            MethodInfo load = typeof(LibraryScriptableObject).GetMethod("LoadDictionary", Any, null, Type.EmptyTypes, null);
            Patch[] prefixes = harmony.GetPatchInfo(load).Prefixes.ToArray(), postfixes = harmony.GetPatchInfo(load).Postfixes.ToArray();
            JArray hooked = HookState(harmony, load);
            Record["loadHooks"] = hooked;
            Patch start = postfixes.Single(value => value.patch.DeclaringType.Assembly == favored);
            string unhooked = "UnsupportedBinary:unverified-hook:Main.LoadDictionary.Postfix";
            Action rehook = () => SetHooks(harmony, load, prefixes, postfixes);
            check("the host's start not registered", new[] { unhooked, unhooked, null, null }, () => harmony.Unpatch(load, start.patch), rehook);
            check("the host's start under another owner", new[] { unhooked, unhooked, null, null }, () =>
            {
                harmony.Unpatch(load, start.patch);
                harmony.Patch(load, null, new HarmonyMethod((MethodInfo)start.patch) { after = start.after });
            }, rehook);
            check("the host's start registered twice", new[] { unhooked, unhooked, null, null },
                () => HarmonyInstance.Create(start.owner).Patch(load, null, new HarmonyMethod((MethodInfo)start.patch)), rehook);
            check("the host's start before Call of the Wild's", new[] { unhooked, unhooked, null, null }, () =>
            {
                harmony.Unpatch(load, start.patch);
                HarmonyInstance.Create(start.owner).Patch(load, null, new HarmonyMethod((MethodInfo)start.patch) { before = new[] { "CallOfTheWild" } });
            }, rehook);
            Record["loadHooksRestored"] = JToken.DeepEquals(hooked, HookState(harmony, load));
            Expect((bool)Record["loadHooksRestored"], "the hooks of the game's load");

            // Files in memory whose mod is switched off are not a provider.
            foreach (string id in new[] { "CallOfTheWild", "ZFavoredClass" })
            {
                UnityModManager.ModEntry entry = UnityModManager.modEntries.Single(value => value.Info.Id == id);
                bool enabled = entry.Enabled;
                check(id + " switched off", Enumerable.Repeat(id == "ZFavoredClass" ? "Disabled:disabled" : "UnsupportedBinary:dependency-disabled", 4).ToArray(),
                    () => entry.Enabled = false, () => entry.Enabled = enabled);
                check(id + " installed twice", Enumerable.Repeat("UnsupportedBinary:provider-binding", 4).ToArray(),
                    () => UnityModManager.modEntries.Add(entry), () => UnityModManager.modEntries.RemoveAt(UnityModManager.modEntries.Count - 1));
                check(id + " owned by a second mod as well", Enumerable.Repeat("UnsupportedBinary:provider-binding", 4).ToArray(),
                    () => UnityModManager.modEntries.Add(LocalizedStartFixture.SecondOwner(entry.Assembly)), () => UnityModManager.modEntries.RemoveAt(UnityModManager.modEntries.Count - 1));
                FieldInfo started = typeof(UnityModManager.ModEntry).GetField("mStarted", Any), active = typeof(UnityModManager.ModEntry).GetField("mActive", Any);
                check(id + " not started yet", Enumerable.Repeat(id == "ZFavoredClass" ? incomplete + "not-started" : "UnsupportedBinary:dependency-not-started", 4).ToArray(),
                    () => { started.SetValue(entry, false); active.SetValue(entry, false); }, () => { started.SetValue(entry, true); active.SetValue(entry, true); });
            }

            // A Mostly Human access that cannot be attached says so and leaves nothing half done.
            var bridge = new JObject { ["case"] = "the race check cannot be attached" };
            rows.Add(bridge);
            object live = ProductStatic(FavoredClassNamespace + "FavoredClassIntegrationCoordinator", "Host");
            MethodInfo prepare = Product(FavoredClassNamespace + "FavoredClassIntegrationCoordinator").GetMethod("PrepareAncestryBridge", Any);
            FieldInfo raceType = live.GetType().GetField("<PrerequisiteRaceType>k__BackingField", Any);
            object type = raceType.GetValue(live);
            Func<int> tracked = () => (int)ProductStatic(FavoredClassNamespace + "Hooks.FavoredClassHostRaceBridge", "TrackedCount");
            int before = tracked();
            try { raceType.SetValue(live, null); bridge["attached"] = (bool)prepare.Invoke(null, new[] { context, live }); bridge["tracked"] = tracked(); }
            finally { raceType.SetValue(live, type); }
            bridge["again"] = (bool)prepare.Invoke(null, new[] { context, live });
            bridge["passed"] = !(bool)bridge["attached"] && (int)bridge["tracked"] == 0 && (bool)bridge["again"] && tracked() == before && before > 0;
        }

        /// <summary>The finished Rage with one step changed, read by the general check on every build.</summary>
        private void RageDefects(JArray rows)
        {
            object library = ProductStatic(Bootstrap, "Library"), set = ProductStatic(Bootstrap, "UrbanBarbarian");
            var rage = (BlueprintBuff)Member(set, "NativeRageBuff");
            Assembly cotw = AppDomain.CurrentDomain.GetAssemblies().Single(value => value.GetName().Name == "CallOfTheWild");
            MethodInfo read = Product("KingmakerGunslinger.UrbanBarbarian.UrbanCotwCompatibilityRuntime").GetMethod("Read", Any),
                judge = Product("KingmakerGunslinger.UrbanBarbarian.UrbanRageGraphPolicy").GetMethod("FailedCheck", Any);
            Func<string> verdict = () => (string)judge.Invoke(null, new[] { read.Invoke(null, new[] { library, cotw, rage, Member(set, "RageBuff") }) }) ?? "met";
            AddFactContextActions steps = rage.ComponentsArray.OfType<AddFactContextActions>().Single();
            GameAction[] start = steps.Activated.Actions, end = steps.Deactivated.Actions, round = steps.NewRound.Actions;
            var powers = (string[])ProductStatic("KingmakerGunslinger.UrbanBarbarian.UrbanRageGraphPolicy", "NativePowers");
            string guarded = powers[0].Substring(powers[0].IndexOf('>') + 1);
            Func<GameAction, ContextActionApplyBuff> giver = value => value is Conditional ?
                ((Conditional)value).IfTrue.Actions.OfType<ContextActionApplyBuff>().SingleOrDefault(one => one.Buff != null && one.Buff.AssetGuid == guarded) : null;
            var expected = (Conditional)start.First(value => giver(value) != null);
            ContextActionApplyBuff gives = giver(expected);
            var protectedBuff = gives.Buff;
            BlueprintBuff unrelated = start.OfType<Conditional>().SelectMany(value => value.IfTrue.Actions).OfType<ContextActionApplyBuff>().Select(value => value.Buff)
                .First(value => value != null && !powers.Any(power => power.EndsWith(value.AssetGuid, StringComparison.Ordinal)));
            Func<BlueprintBuff, ContextActionApplyBuff> give = buff =>
            {
                var action = (ContextActionApplyBuff)UnityEngine.Object.Instantiate(gives);
                action.Buff = buff;
                return action;
            };
            Func<BlueprintBuff, ContextActionRemoveBuff> take = buff =>
            {
                var action = ScriptableObject.CreateInstance<ContextActionRemoveBuff>();
                action.Buff = buff;
                return action;
            };
            Func<GameAction, Conditional> wrap = inner =>
            {
                var outer = (Conditional)UnityEngine.Object.Instantiate(expected);
                outer.IfTrue = new ActionList { Actions = new GameAction[0] };
                outer.IfFalse = new ActionList { Actions = new[] { inner } };
                return outer;
            };
            Record["protectedPower"] = protectedBuff.name;
            Record["unrelatedPower"] = unrelated.name;
            Action<string, string, Action, Action> check = (name, wanted, arrange, restore) =>
            {
                var row = new JObject { ["case"] = "Rage: " + name, ["expected"] = wanted };
                rows.Add(row);
                try { arrange(); row["found"] = verdict(); }
                catch (Exception exception) { row["found"] = exception.ToString(); }
                finally { restore(); }
                row["after"] = verdict();
                row["passed"] = ((string)row["found"]).StartsWith(wanted, StringComparison.Ordinal) && (wanted == "met") == ((string)row["found"] == "met") && (string)row["after"] == "met";
            };
            Action whole = () => { steps.Activated.Actions = start; steps.Deactivated.Actions = end; steps.NewRound.Actions = round; };
            const string conflict = "native-rage-conflict=", action2 = "native-rage-action=";
            check("another step gives a guarded buff at once", conflict + "start:", () => steps.Activated.Actions = start.Concat(new GameAction[] { give(protectedBuff) }).ToArray(), whole);
            check("a nested step takes a guarded buff away", conflict + "round:", () => steps.NewRound.Actions = round.Concat(new GameAction[] { wrap(take(protectedBuff)) }).ToArray(), whole);
            check("the end of Rage gives a guarded buff", conflict + "end:", () => steps.Deactivated.Actions = end.Concat(new GameAction[] { give(protectedBuff) }).ToArray(), whole);
            check("the reviewed step twice", action2, () => steps.Activated.Actions = start.Concat(new GameAction[] { expected }).ToArray(), whole);
            check("the reviewed step only at the start", action2, () => steps.NewRound.Actions = round.Where(value => giver(value) == null).ToArray(), whole);
            check("a guarded buff that outlives Rage", action2, () => gives.AsChild = !gives.AsChild, () => gives.AsChild = !gives.AsChild);
            AddFactContextActions controlled = ((BlueprintBuff)Member(set, "RageBuff")).ComponentsArray.OfType<AddFactContextActions>().Single();
            GameAction[] controlledStart = controlled.Activated.Actions;
            GameAction[] longer = start.Concat(new GameAction[] { give(unrelated) }).ToArray();
            check("a new power that both rages give", "met", () => steps.Activated.Actions = controlled.Activated.Actions = longer,
                () => { whole(); controlled.Activated.Actions = controlledStart; });
            check("a new power that Controlled Rage lacks", "urban-rage-actions", () => steps.Activated.Actions = longer, whole);
            Expect(ReferenceEquals(steps.Activated.Actions, start) && ReferenceEquals(steps.Deactivated.Actions, end) && ReferenceEquals(steps.NewRound.Actions, round), "Rage was not put back");
        }

        private static bool AmbiguousBonusMap(string name)
        {
            if (name == "class_guid_bonus_selection_map") throw new AmbiguousMatchException("harness");
            return true;
        }

        private static object ProductContext()
        {
            Type type = Product("KingmakerGunslinger.Bootstrap.ModContext");
            var arguments = new object[] { null };
            if (!(bool)type.GetMethod("TryGet", Any).Invoke(null, arguments)) throw new InvalidOperationException("the product context is missing");
            return arguments[0];
        }
    }
}
