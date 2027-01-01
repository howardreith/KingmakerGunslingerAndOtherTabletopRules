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
    /// The armed-range probe must leave the game as it found it however it ends. This script runs that probe three times
    /// through the runner's own slot with one injected fault each, compares the game with the state read before it, and
    /// then runs one ordinary case to show that the next case still works.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string CleanupCase = "armed-blocked-sight", InjectedStall = "the injected stall";

        private string InjectedFault
        {
            get { string value; return ids.TryGetValue("fault", out value) ? value : null; }
        }

        /// <summary>Records the game's state at the injected point, so a comparison afterwards cannot pass on an untouched game.</summary>
        private bool FaultHere(string fault)
        {
            if (InjectedFault != fault) return false;
            Record["stateAtFault"] = CleanupState();
            // The game adds a unit to its own list only while it is not paused, so the probe's units are named by the probe.
            Record["spawnedAtFault"] = new JArray(spawned.Select(unit => (object)unit.UniqueId).ToArray());
            return true;
        }

        private IEnumerator<object> DeadeyeCleanup()
        {
            // The probe turns this mode on. It has to be off before, or that change could not be seen on a machine that plays in turns.
            var mode = SettingsRoot.Instance.EnableTurnBasedMode;
            bool machineMode = mode.CurrentValue;
            Record["turnBasedSettingOfThisMachine"] = machineMode;
            mode.CurrentValue = false;
            Game.Instance.TurnBasedCombatController.Activate();
            try { foreach (object wait in DeadeyeCleanupFaults()) yield return wait; }
            finally
            {
                mode.CurrentValue = machineMode;
                Game.Instance.TurnBasedCombatController.Activate();
            }
        }

        private IEnumerable<object> DeadeyeCleanupFaults()
        {
            Game.Instance.IsPaused = true;
            for (int frame = 0; frame < 30; frame++) yield return null;
            // Guests of this area walk out by themselves while its scene plays. Watched first with no probe in the game, so that
            // their leaving is not taken for something a probe did.
            var area = new Dictionary<string, UnitEntityData>();
            foreach (UnitEntityData unit in Game.Instance.State.Units.Where(unit => unit != null)) area[unit.UniqueId] = unit;
            Game.Instance.IsPaused = false;
            float watched = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < watched + 90f && Gone(area).Length == 0) yield return null;
            Game.Instance.IsPaused = true;
            for (int frame = 0; frame < 30; frame++) yield return null;
            Record["leftWithNoProbe"] = new JObject { ["seconds"] = Math.Round(Time.realtimeSinceStartup - watched, 1), ["units"] = Named(area, Gone(area)) };
            bool leaveByThemselves = Gone(area).Length != 0;
            JObject before = CleanupState();
            Record["stateBefore"] = before;
            var rows = new JObject();
            Record["faults"] = rows;
            foreach (string fault in new[] { "setup", "mid-step", "timeout", "none" })
            {
              // The game's turn display sometimes gets stuck before the actor's turn. Then the probe ends by itself without reaching
              // the fault. That ending has to be clean as well, and the fault is tried again.
              for (int attempt = 1; ; attempt++)
              {
                var row = new JObject();
                rows[attempt == 1 ? fault : fault + " #" + attempt] = row;
                var values = new Dictionary<string, string>(ids) { ["mode"] = "cleanup", ["fault"] = fault };
                var inner = new DeedLifecycleProbe(evidenceDirectory, "deadeye-cleanup-" + fault, "deadeyeArmedRange", values);
                var slot = new ProbeSlot();
                slot.Begin(fault, inner);
                ProbeOutcome outcome = null;
                float deadline = Time.realtimeSinceStartup + 150f;
                while (outcome == null)
                {
                    outcome = slot.Poll(fault);
                    // The runner ends a step that has run out of time in exactly this way.
                    if (outcome == null && inner.pending != null && inner.pendingName == InjectedStall) outcome = slot.Terminate(fault, "injected step timeout");
                    if (outcome == null && Time.realtimeSinceStartup > deadline) outcome = slot.Terminate(fault, "the probe did not reach its fault in 150 s");
                    if (outcome == null) yield return null;
                }
                // Let the game run for a moment: a unit that was still waiting to join would only show itself now.
                Game.Instance.IsPaused = false;
                for (float ran = 0f; ran < 1f; ran += Time.unscaledDeltaTime) yield return null;
                Game.Instance.IsPaused = true;
                for (int frame = 0; frame < 30; frame++) yield return null;
                JObject after = CleanupState(), dirty = inner.Record["stateAtFault"] as JObject;
                row["endedBecause"] = FirstLine(outcome.TestFailure);
                row["releaseFailures"] = new JArray(outcome.Cleanup.Failures.Cast<object>().ToArray());
                string[] added = (inner.Record["spawnedAtFault"] as JArray ?? new JArray()).Select(id => (string)id).ToArray();
                row["spawnedAtFault"] = new JArray(added.Cast<object>().ToArray());
                row["changedAtFault"] = dirty == null ? null : new JArray(CleanupDifferences(before, dirty).Cast<object>().ToArray());
                string[] left = CleanupDifferences(before, after).ToArray();
                row["leftBehind"] = new JArray(left.Cast<object>().ToArray());
                string[] gone = Ids(before, "unitIds").Except(Ids(after, "unitIds")).ToArray();
                row["areaUnitsGone"] = Named(area, gone);
                if (gone.Length != 0 && !leaveByThemselves) findings.Add(fault + ": units of the area are gone, and none left with no probe in the game");
                if (gone.Any(id => !area.ContainsKey(id) || area[id].Descriptor.State.IsDead)) findings.Add(fault + ": a unit of the area died");
                row["cases"] = inner.Record["cases"];
                if (left.Length != 0) findings.Add(fault + ": left behind " + string.Join(", ", left));
                if (outcome.Cleanup.Failures.Count != 0) findings.Add(fault + ": a release failed");
                row["turnDisplayStuck"] = dirty == null && (outcome.TestFailure ?? string.Empty).IndexOf("never got a usable turn", StringComparison.Ordinal) >= 0;
                if ((bool)row["turnDisplayStuck"] && attempt < 3) continue;
                if (fault == "none")
                {
                    JToken measured = inner.Record["cases"]?[CleanupCase];
                    if (!string.IsNullOrEmpty(outcome.TestFailure)) findings.Add("the case after the faults failed: " + FirstLine(outcome.TestFailure));
                    if (measured?["sightRestored"]?.Value<bool>() != true || measured["lineOfSightBlocked"]?.Value<bool>() != true)
                        findings.Add("the case after the faults did not measure its blocked line of sight");
                    break;
                }
                string expected = fault == "timeout" ? "injected step timeout" : "injected " + fault + " failure";
                if ((outcome.TestFailure ?? string.Empty).IndexOf(expected, StringComparison.Ordinal) < 0)
                    findings.Add(fault + ": the probe did not end at its fault");
                // A fault that changed nothing proves nothing about the cleanup.
                foreach (string kind in fault == "setup" ? new[] { "units", "silenced" } : new[] { "units", "silenced", "subscriptions", "sightSegments", "turnBasedSetting" })
                    if (dirty == null || (kind == "units" ? !added.Except(Ids(before, "unitIds")).Any() : JToken.DeepEquals(before[kind], dirty[kind]))) findings.Add(fault + ": " + kind + " had not changed when the fault was injected");
                break;
              }
            }
        }

        private static string FirstLine(string text) => string.IsNullOrEmpty(text) ? text : text.Split('\r', '\n')[0];

        private static IEnumerable<string> CleanupDifferences(JObject before, JObject after)
        {
            // Units are compared by what is new; units of the area that left are judged by the caller.
            foreach (string id in Ids(after, "unitIds").Except(Ids(before, "unitIds"))) yield return "new unit " + id;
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
            return before.Properties().Where(property => property.Name != "units" && property.Name != "unitIds" && property.Name != "silenced" &&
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
                ["silenced"] = new JArray(units.Where(unit => !unit.IsBrainActive).Select(unit => unit.UniqueId).OrderBy(id => id, StringComparer.Ordinal).Cast<object>().ToArray()),
                ["subscriptions"] = GlobalSubscriptions(),
                ["sightSegments"] = SightSegments(),
                ["turnBasedSetting"] = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue,
                ["turnBasedCombat"] = CombatController.IsInTurnBasedCombat(),
                ["partyInCombat"] = Game.Instance.Player.IsInCombat,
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
