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
            return true;
        }

        private IEnumerator<object> DeadeyeCleanup()
        {
            Game.Instance.IsPaused = true;
            for (int frame = 0; frame < 30; frame++) yield return null;
            JObject before = CleanupState();
            Record["stateBefore"] = before;
            var rows = new JObject();
            Record["faults"] = rows;
            foreach (string fault in new[] { "setup", "mid-step", "timeout", "none" })
            {
                var row = new JObject();
                rows[fault] = row;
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
                Game.Instance.IsPaused = true;
                for (int frame = 0; frame < 30; frame++) yield return null;
                JObject after = CleanupState(), dirty = inner.Record["stateAtFault"] as JObject;
                row["endedBecause"] = FirstLine(outcome.TestFailure);
                row["releaseFailures"] = new JArray(outcome.Cleanup.Failures.Cast<object>().ToArray());
                row["changedAtFault"] = dirty == null ? null : new JArray(CleanupDifferences(before, dirty).Cast<object>().ToArray());
                string[] left = CleanupDifferences(before, after).ToArray();
                row["leftBehind"] = new JArray(left.Cast<object>().ToArray());
                row["cases"] = inner.Record["cases"];
                if (left.Length != 0) findings.Add(fault + ": left behind " + string.Join(", ", left));
                if (outcome.Cleanup.Failures.Count != 0) findings.Add(fault + ": a release failed");
                if (fault == "none")
                {
                    JToken measured = inner.Record["cases"]?[CleanupCase];
                    if (!string.IsNullOrEmpty(outcome.TestFailure)) findings.Add("the case after the faults failed: " + FirstLine(outcome.TestFailure));
                    if (measured?["sightRestored"]?.Value<bool>() != true || measured["lineOfSightBlocked"]?.Value<bool>() != true)
                        findings.Add("the case after the faults did not measure its blocked line of sight");
                    continue;
                }
                string expected = fault == "timeout" ? "injected step timeout" : "injected " + fault + " failure";
                if ((outcome.TestFailure ?? string.Empty).IndexOf(expected, StringComparison.Ordinal) < 0)
                    findings.Add(fault + ": the probe did not end at its fault");
                // A fault that changed nothing proves nothing about the cleanup.
                foreach (string kind in fault == "setup" ? new[] { "units", "silenced" } : new[] { "units", "silenced", "subscriptions", "sightSegments", "turnBasedSetting" })
                    if (dirty == null || JToken.DeepEquals(before[kind], dirty[kind])) findings.Add(fault + ": " + kind + " had not changed when the fault was injected");
            }
        }

        private static string FirstLine(string text) => string.IsNullOrEmpty(text) ? text : text.Split('\r', '\n')[0];

        private static IEnumerable<string> CleanupDifferences(JObject before, JObject after)
        {
            return before.Properties().Where(property => !JToken.DeepEquals(property.Value, after[property.Name]))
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
