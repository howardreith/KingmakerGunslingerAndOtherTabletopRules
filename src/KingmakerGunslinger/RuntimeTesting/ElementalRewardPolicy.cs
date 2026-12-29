using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace KingmakerGunslinger.RuntimeTesting
{
    /// <summary>
    /// What the elemental observer must have measured before it may say PASS. It reads the recorded rows alone, so a run that
    /// was interrupted has problems here, whatever else it did or did not report.
    /// </summary>
    internal static class ElementalRewardPolicy
    {
        internal const int MenuCases = 10;

        private sealed class Progression
        {
            internal string Name, Defense, Uses;
            internal int Investments, Divisor;
        }

        private static readonly Progression[] All =
        {
            new Progression { Name = "undineMonk", Investments = 6, Divisor = 3, Defense = "grappleCmdDelta", Uses = "stunningUsesDelta" },
            new Progression { Name = "oreadFighter", Investments = 3, Divisor = 1, Defense = "bullRushCmdDelta" }
        };

        /// <summary>Every investment, in order, with the one choice that is due, one committed rank and what the rank is worth.</summary>
        internal static string[] ProgressionProblems(JToken progressions)
        {
            var problems = new List<string>();
            foreach (Progression one in All)
            {
                JToken[] steps = Steps(progressions, one.Name);
                if (steps.Length != one.Investments) problems.Add(one.Name + ": " + steps.Length + " of " + one.Investments + " investments observed");
                for (int index = 0; index < steps.Length; index++)
                {
                    int investment = index + 1;
                    string at = one.Name + "#" + investment + " ";
                    Require(problems, at, steps[index], "investment", investment);
                    string due = investment % one.Divisor == 0 ? "full" : "partial";
                    JToken selectable = Value(steps[index], "selectable");
                    if (selectable == null || selectable.Type != JTokenType.String || (string)selectable != due)
                        problems.Add(at + "selectable=" + Text(selectable) + " expected " + due);
                    Require(problems, at, steps[index], "committed", 1);
                    Require(problems, at, steps[index], one.Defense, investment);
                    if (one.Uses != null) Require(problems, at, steps[index], one.Uses, investment / one.Divisor);
                }
            }
            return problems.ToArray();
        }

        /// <summary>Every menu that was to be opened has an answer. Whether the answer is right is the observer's own check.</summary>
        internal static string[] MenuProblems(JToken menus)
        {
            var rows = menus as JArray;
            int answered = rows == null ? 0 : rows.Count(row => Value(row, "offered") is JArray);
            return answered == MenuCases && rows.Count == MenuCases ? new string[0] : new[] { answered + " of " + MenuCases + " menus observed" };
        }

        /// <summary>One short row per investment.</summary>
        internal static string Rows(JToken progressions)
        {
            string[] rows = All.SelectMany(one => Steps(progressions, one.Name).Select(step => one.Name + "#" + Text(Value(step, "investment")) +
                ":selectable=" + Text(Value(step, "selectable")) + ";committed=" + Text(Value(step, "committed")) +
                ";" + one.Defense + "=" + Text(Value(step, one.Defense)) +
                (one.Uses == null ? string.Empty : ";" + one.Uses + "=" + Text(Value(step, one.Uses)) + ";full/partial=" + Text(Value(step, "ranks"))))).ToArray();
            return rows.Length == 0 ? "not observed" : string.Join(" | ", rows);
        }

        private static JToken[] Steps(JToken progressions, string name)
        {
            var steps = Value(Value(progressions, name), "investments") as JArray;
            return steps == null ? new JToken[0] : steps.ToArray();
        }

        private static JToken Value(JToken token, string name)
        {
            var row = token as JObject;
            return row == null ? null : row[name];
        }

        private static void Require(ICollection<string> problems, string at, JToken step, string name, int expected)
        {
            JToken value = Value(step, name);
            if (value == null || value.Type != JTokenType.Integer || (int)value != expected)
                problems.Add(at + name + "=" + Text(value) + " expected " + expected);
        }

        private static string Text(JToken value)
        {
            return value == null || value.Type == JTokenType.Null ? "not observed" : value.ToString();
        }
    }
}
