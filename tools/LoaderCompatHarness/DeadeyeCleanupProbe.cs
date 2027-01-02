using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.SettingsUI;
using Kingmaker.Visual.FogOfWar;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// The armed-range probe must leave the game as it found it however it ends. Each fault is a step of its own that the harness's
    /// runner starts, times and ends like any other; a second step then compares the game with the state read before the first
    /// fault. Nothing here starts or ends a probe itself. Last comes one ordinary case, to show that the next step still works.
    /// A launch whose release is made to fail has to stop there, so it is compared while that release is still being reported.
    /// A comparison that finds something left behind, or that does not finish, counts as a failed release of its own step: isolation
    /// is not restored then, and the runner starts no further step, whatever the session says about going on after a failure.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string CleanupCase = "armed-blocked-sight";

        /// <summary>What the steps of one launch hand on to each other.</summary>
        private static class DeadeyeWatch
        {
            /// <summary>The game with a probe running, and the game after that probe was released. The first has the probe's own subscription.</summary>
            internal static JObject Running, Released;
            internal static Dictionary<string, UnitEntityData> Area;
            internal static bool LeaveByThemselves;
            internal static string Fault;
            internal static JObject AtFault;
            internal static string[] Spawned;
        }

        /// <summary>What this step's comparisons found left behind, and how many of them came to their end.</summary>
        private readonly List<string> residue = new List<string>();
        private int compared;

        private string InjectedFault
        {
            get { string value; return ids.TryGetValue("fault", out value) ? value : null; }
        }

        private bool FaultOnly { get { return InjectedFault != null && InjectedFault != "none"; } }

        private bool ReleaseMustFail { get { return InjectedFault != null && InjectedFault.StartsWith("release-", StringComparison.Ordinal); } }

        /// <summary>Records the game's state at the injected point, so a comparison afterwards cannot pass on an untouched game.</summary>
        private bool FaultHere(string fault)
        {
            if (InjectedFault != fault) return false;
            DeadeyeWatch.Fault = fault;
            DeadeyeWatch.AtFault = CleanupState();
            // The game adds a unit to its own list only while it is not paused, so the probe's units are named by the probe.
            DeadeyeWatch.Spawned = spawned.Select(unit => unit.UniqueId).ToArray();
            Record["stateAtFault"] = DeadeyeWatch.AtFault;
            Record["spawnedAtFault"] = Named(DeadeyeWatch.Spawned);
            Record["spawnedRegisteredAtFault"] = Registered(DeadeyeWatch.Spawned);
            return true;
        }

        private IEnumerator<object> DeadeyeCleanupBefore()
        {
            Game.Instance.IsPaused = true;
            for (int frame = 0; frame < 30; frame++) yield return null;
            // Guests of this area walk out by themselves while its scene plays. Watched first with no fault in the game, so that
            // their leaving is not taken for something a probe did.
            var area = new Dictionary<string, UnitEntityData>();
            foreach (UnitEntityData unit in Game.Instance.State.Units.Where(unit => unit != null)) area[unit.UniqueId] = unit;
            Game.Instance.IsPaused = false;
            float watched = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < watched + 90f && Gone(area).Length == 0) yield return null;
            Game.Instance.IsPaused = true;
            for (int frame = 0; frame < 30; frame++) yield return null;
            Record["leftWithNoProbe"] = new JObject { ["seconds"] = Math.Round(Time.realtimeSinceStartup - watched, 1), ["units"] = Named(area, Gone(area)) };
            JObject before = CleanupState();

            // The comparison has to see a unit that the game has not added yet: while it is paused, a new one only waits in its queue.
            string waiting;
            string[] seen, knownIn, listedUnits;
            using (HoldNewUnits("the waiting witness"))
            {
                waiting = SpawnFriendly("CleanupWaiting", Near(3f, 0f)).UniqueId;
                knownIn = Registrations(waiting).ToArray();
                listedUnits = Game.Instance.State.Units.Where(unit => unit != null).Select(unit => unit.UniqueId).ToArray();
                seen = CleanupDifferences(before, CleanupState()).ToArray();
            }
            string[] afterwards = CleanupDifferences(before, CleanupState()).ToArray();
            Record["waitingWitness"] = new JObject { ["id"] = waiting, ["registeredIn"] = Named(knownIn), ["inTheGamesUnitList"] = listedUnits.Contains(waiting),
                ["comparisonSays"] = Named(seen), ["comparisonSaysAfterRemoval"] = Named(afterwards), ["registeredAfterRemoval"] = Named(Registrations(waiting).ToArray()) };
            Expect(knownIn.Contains("the entity-creation queue") && !listedUnits.Contains(waiting), "the witness was not waiting to be created");
            Expect(seen.Any(text => text == "waiting to be created " + waiting), "the comparison does not see a unit that waits to be created");
            if (afterwards.Length != 0 || Registrations(waiting).Count != 0) LeftBehind("the waiting witness was not removed");

            DeadeyeWatch.Area = area;
            DeadeyeWatch.LeaveByThemselves = Gone(area).Length != 0;
            DeadeyeWatch.Running = before;
            Record["stateBefore"] = before;
        }

        private IEnumerator<object> DeadeyeCleanupAfter()
        {
            string fault = Id("after"), unreadable;
            if (ids.TryGetValue("unreadable", out unreadable)) throw new InvalidOperationException("the comparison is made unreadable by the test");
            if (DeadeyeWatch.Running == null) throw new InvalidOperationException("the state before the faults was not read in this launch");
            // First as the runner left it, then after the game has run for a moment: a unit that still waited would join only then.
            JudgeDeadeyeCleanup(fault, DeadeyeWatch.Running, "atOnce");
            Game.Instance.IsPaused = false;
            for (float ran = 0f; ran < 1f; ran += Time.unscaledDeltaTime) yield return null;
            Game.Instance.IsPaused = true;
            for (int frame = 0; frame < 30; frame++) yield return null;
            JudgeDeadeyeCleanup(fault, DeadeyeWatch.Running, "afterOneSecond");
            DeadeyeWatch.Fault = null;
            DeadeyeWatch.AtFault = null;
            DeadeyeWatch.Spawned = null;
        }

        private void LeftBehind(string text)
        {
            findings.Add(text);
            residue.Add(text);
        }

        /// <summary>Compares the game with the state before the faults. Also fails if the fault was not reached or had changed nothing.</summary>
        private bool JudgeDeadeyeCleanup(string fault, JObject before, string when)
        {
            int known = findings.Count;
            JObject after = CleanupState(), dirty = DeadeyeWatch.AtFault;
            string[] added = DeadeyeWatch.Spawned ?? new string[0], left = CleanupDifferences(before, after).ToArray();
            string[] registered = added.Where(id => Registrations(id).Count != 0).ToArray();
            string[] gone = Ids(before, "unitIds").Except(Ids(after, "unitIds")).ToArray();
            Record[when] = new JObject
            {
                ["leftBehind"] = Named(left), ["spawnedAtFault"] = Named(added), ["spawnedStillRegistered"] = Registered(registered),
                ["areaUnitsGone"] = Named(DeadeyeWatch.Area, gone), ["state"] = after,
                ["changedAtFault"] = dirty == null ? null : Named(CleanupDifferences(DeadeyeWatch.Running, dirty).ToArray())
            };
            if (left.Length != 0) LeftBehind(fault + ": left behind " + string.Join(", ", left));
            if (registered.Length != 0) LeftBehind(fault + ": spawned units are still registered: " + string.Join(", ", registered));
            if (gone.Length != 0 && !DeadeyeWatch.LeaveByThemselves) LeftBehind(fault + ": units of the area are gone, and none left with no probe in the game");
            if (gone.Any(id => !DeadeyeWatch.Area.ContainsKey(id) || DeadeyeWatch.Area[id].Descriptor.State.IsDead)) LeftBehind(fault + ": a unit of the area died");
            compared++;
            if (fault == "none")
            {
                if (DeadeyeWatch.Fault != null) findings.Add("an earlier fault was not judged");
                return findings.Count == known;
            }
            if (dirty == null || DeadeyeWatch.Fault != fault) { findings.Add(fault + ": the probe did not reach its fault"); return false; }
            // A fault that changed nothing proves nothing about the cleanup. The setting shows a change only on a machine that plays in real time.
            var kinds = new List<string> { "silenced" };
            if (fault != "setup") kinds.AddRange(new[] { "subscriptions", "sightSegments", "turnBasedCombat" });
            if (fault != "setup" && !(bool)before["turnBasedSetting"]) kinds.Add("turnBasedSetting");
            foreach (string kind in kinds) if (JToken.DeepEquals(DeadeyeWatch.Running[kind], dirty[kind])) findings.Add(fault + ": " + kind + " had not changed when the fault was injected");
            if (added.Length != 2 || added.Intersect(Ids(before, "unitIds")).Any()) findings.Add(fault + ": the probe had not spawned its two units when the fault was injected");
            return findings.Count == known;
        }

        /// <summary>
        /// Called when everything was released. What a comparison step found left behind, or could not find out, joins its report, so the
        /// runner goes no further. A launch in which a release failed has to stop as well, so no later step can look: that comparison is
        /// made here and joins the report of that failure.
        /// </summary>
        private void NoteDeadeyeRelease(CleanupReport report)
        {
            if (script == "deadeyeCleanupBefore" || script == "deadeyeCleanupAfter")
                foreach (string text in residue.Distinct()) report.Failures.Add("control: " + text);
            if (script == "deadeyeCleanupAfter" && compared < 2) report.Failures.Add("control: the comparison did not finish");
            if (script == "deadeyeCleanupBefore") DeadeyeWatch.Released = CleanupState();
            if (script != "deadeyeArmedRange" || !ReleaseMustFail) return;
            if (DeadeyeWatch.Released == null) { report.Failures.Add("control: the state before the fault was not read in this launch"); return; }
            int known = findings.Count;
            bool clean = JudgeDeadeyeCleanup(InjectedFault, DeadeyeWatch.Released, "afterFailedRelease");
            report.Failures.Add("control: " + (clean ? "everything else was given back" : string.Join("; ", findings.Skip(known).ToArray())));
        }

        private static JArray Named(IEnumerable<string> texts) => new JArray(texts.Cast<object>().ToArray());

        private static JObject Registered(IEnumerable<string> ids)
        {
            var rows = new JObject();
            foreach (string id in ids) rows[id] = Named(Registrations(id));
            return rows;
        }

        private static IEnumerable<string> CleanupDifferences(JObject before, JObject after)
        {
            // Units are compared by what is new; units of the area that left are judged by the caller.
            foreach (string id in Ids(after, "unitIds").Except(Ids(before, "unitIds"))) yield return "new unit " + id;
            foreach (string id in Ids(after, "waiting").Except(Ids(before, "waiting"))) yield return "waiting to be created " + id;
            foreach (string id in Ids(after, "silenced").Except(Ids(before, "silenced"))) yield return "silenced " + id;
            foreach (string text in OtherDifferences(before, after)) yield return text;
        }

        private static string[] Ids(JObject state, string kind) => state[kind].Select(id => (string)id).ToArray();

        private static string[] Gone(Dictionary<string, UnitEntityData> area)
        {
            var present = new HashSet<string>(Game.Instance.State.Units.Where(unit => unit != null).Select(unit => unit.UniqueId));
            return area.Keys.Where(id => !present.Contains(id)).ToArray();
        }

        private static JArray Named(Dictionary<string, UnitEntityData> area, IEnumerable<string> ids)
        {
            return new JArray(ids.Select(id => (object)(id + " " + (area.ContainsKey(id) ? area[id].Blueprint.name +
                (area[id].Descriptor.State.IsDead ? " dead" : " alive") : "not of the area"))).ToArray());
        }

        private static IEnumerable<string> OtherDifferences(JObject before, JObject after)
        {
            return before.Properties().Where(property => property.Name != "units" && property.Name != "unitIds" && property.Name != "silenced" && property.Name != "waiting" &&
                !JToken.DeepEquals(property.Value, after[property.Name]))
                .Select(property => property.Name + " " + property.Value.ToString(Newtonsoft.Json.Formatting.None) + " -> " +
                    (after[property.Name] ?? "absent").ToString(Newtonsoft.Json.Formatting.None));
        }

        /// <summary>Everything the armed-range probe changes in the running game and must give back.</summary>
        private static JObject CleanupState()
        {
            UnitEntityData[] units = Game.Instance.State.Units.Where(unit => unit != null).ToArray();
            var state = new JObject
            {
                ["units"] = units.Length,
                ["unitIds"] = new JArray(units.Select(unit => unit.UniqueId).OrderBy(id => id, StringComparer.Ordinal).Cast<object>().ToArray()),
                ["waiting"] = Named(Game.Instance.EntityCreator.CreationQueue.Where(entry => entry.Entity != null).Select(entry => entry.Entity.UniqueId)),
                ["silenced"] = new JArray(units.Where(unit => !unit.IsBrainActive).Select(unit => unit.UniqueId).OrderBy(id => id, StringComparer.Ordinal).Cast<object>().ToArray()),
                ["subscriptions"] = GlobalSubscriptions(),
                ["sightSegments"] = SightSegments(),
                ["turnBasedSetting"] = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue,
                ["turnBasedCombat"] = CombatController.IsInTurnBasedCombat(),
                ["partyInCombat"] = Game.Instance.Player.IsInCombat,
                ["ammunition"] = new AmmunitionScope().Counts(),
                ["forcedRollWaiting"] = ProductStatic("KingmakerGunslinger.Misfires.FirearmMisfireRuntime", "PendingForcedNaturalRoll") != null,
                ["paused"] = Game.Instance.IsPaused
            };
            return state;
        }

        private static object Private(object instance, string name)
        {
            FieldInfo field = instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException(instance.GetType().FullName, name);
            return field.GetValue(instance);
        }

        /// <summary>Live global event subscribers from this harness, by type. The game's own come and go with its windows.</summary>
        private static JObject GlobalSubscriptions()
        {
            var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            var listeners = (IDictionary)Private(Private(EventBus.GlobalSubscribers, "m_Listeners"), "m_Dictionary");
            foreach (object list in listeners.Values)
                foreach (object subscriber in (IEnumerable)Private(list, "List"))
                {
                    if (subscriber == null || subscriber.GetType().Assembly != typeof(DeedLifecycleProbe).Assembly) continue;
                    int count;
                    counts.TryGetValue(subscriber.GetType().Name, out count);
                    counts[subscriber.GetType().Name] = count + 1;
                }
            var result = new JObject();
            foreach (KeyValuePair<string, int> pair in counts) result[pair.Key] = pair.Value;
            return result;
        }

        private static int SightSegments()
        {
            return ((Array)Private(LineOfSightGeometry.Instance, "m_Cells")).Cast<object>().Where(cell => cell != null)
                .Sum(cell => ((ICollection)Private(cell, "Lines")).Count);
        }
    }
}
