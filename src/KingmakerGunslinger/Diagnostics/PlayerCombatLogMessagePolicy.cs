using System;
using System.Text.RegularExpressions;

namespace KingmakerGunslinger.Diagnostics
{
    internal interface IPlayerCombatLogSink
    {
        void Add(string message);
    }

    internal sealed class PlayerCombatLogPublicationService
    {
        private readonly IPlayerCombatLogSink _sink;

        internal PlayerCombatLogPublicationService(IPlayerCombatLogSink sink)
        {
            _sink = sink ?? throw new ArgumentNullException("sink");
        }

        internal bool Publish(string message, Action<Exception> onFailure)
        {
            try
            {
                _sink.Add(PlayerCombatLogMessagePolicy.RequireValid(message));
                return true;
            }
            catch (Exception exception)
            {
                if (onFailure != null) onFailure(exception);
                return false;
            }
        }

        /// <summary>
        /// Publishes a line that carries display names. The authored wording is validated; the names (characters,
        /// creatures, items) are the player's or the game's own text and are published as they are shown elsewhere.
        /// </summary>
        internal bool Publish(PlayerCombatLogLine line, Action<Exception> onFailure)
        {
            try
            {
                _sink.Add(PlayerCombatLogMessagePolicy.RequireValid(line));
                return true;
            }
            catch (Exception exception)
            {
                if (onFailure != null) onFailure(exception);
                return false;
            }
        }
    }

    /// <summary>
    /// A combat-log line made of authored wording and display names. The wording is a format string with numbered
    /// placeholders; the names fill them. A name is never checked against the wording rules (a character may be called
    /// Trace), and the line always fits the log: names that would push it past the limit are shortened.
    /// </summary>
    internal sealed class PlayerCombatLogLine
    {
        /// <summary>The shortest a shortened name becomes, its three-dot ending included.</summary>
        internal const int ShortestName = 8;
        private const string Shortened = "...";

        private readonly string _wording;
        private readonly string[] _names;

        private PlayerCombatLogLine(string wording, string[] names)
        {
            _wording = wording;
            _names = names;
        }

        /// <summary>The authored wording with its placeholders emptied: the part the wording rules apply to.</summary>
        internal string AuthoredText { get { return string.Format(_wording, Blanks(_names.Length)); } }

        /// <summary>The names as published (shortened when the line needed it).</summary>
        internal string[] Names { get { return (string[])_names.Clone(); } }

        internal string Text { get { return string.Format(_wording, (object[])_names); } }

        public override string ToString() { return Text; }

        internal static PlayerCombatLogLine Compose(string wording, params string[] names)
        {
            if (string.IsNullOrEmpty(wording)) throw new ArgumentException("The authored wording is required.", "wording");
            var clean = new string[names == null ? 0 : names.Length];
            for (int index = 0; index < clean.Length; index++) clean[index] = Clean(names[index]);
            int authored = string.Format(wording, Blanks(clean.Length)).Length;
            int budget = PlayerCombatLogMessagePolicy.HardMaximumLength - authored;
            while (Total(clean) > budget)
            {
                int longest = 0;
                for (int index = 1; index < clean.Length; index++)
                    if (clean[index].Length > clean[longest].Length) longest = index;
                if (clean.Length == 0 || clean[longest].Length <= ShortestName) break;
                int length = Math.Max(ShortestName, clean[longest].Length - (Total(clean) - budget));
                clean[longest] = clean[longest].Substring(0, length - Shortened.Length).TrimEnd() + Shortened;
            }
            return new PlayerCombatLogLine(wording, clean);
        }

        private static object[] Blanks(int count)
        {
            var blanks = new object[count];
            for (int index = 0; index < count; index++) blanks[index] = string.Empty;
            return blanks;
        }

        private static int Total(string[] names)
        {
            int total = 0;
            foreach (string name in names) total += name.Length;
            return total;
        }

        /// <summary>One line of text: line breaks and other control characters in a name become spaces.</summary>
        private static string Clean(string name)
        {
            if (string.IsNullOrEmpty(name)) return string.Empty;
            var text = new System.Text.StringBuilder(name.Length);
            foreach (char character in name) text.Append(char.IsControl(character) ? ' ' : character);
            return text.ToString().Trim();
        }
    }

    internal static class PlayerCombatLogMessagePolicy
    {
        internal const int PreferredMaximumLength = 100;
        internal const int HardMaximumLength = 160;

        private static readonly Regex InternalGuid = new Regex(
            "(?i)(?:[0-9a-f]{32}|[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})",
            RegexOptions.CultureInvariant);

        private static readonly string[] InternalWords =
        {
            "diagnostic", "trace", "runtime", "constructor", "blueprint",
            "unity mod manager", "umm:"
        };

        internal static string RequireValid(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                throw new ArgumentException(
                    "A player combat-log message is required.", "message");
            string value = message.Trim();
            if (!string.Equals(value, message, StringComparison.Ordinal))
                throw new ArgumentException(
                    "A player combat-log message must already be trimmed.",
                    "message");
            if (value.Length > HardMaximumLength)
                throw new ArgumentException(
                    "A player combat-log message is too long.", "message");
            if (InternalGuid.IsMatch(value))
                throw new ArgumentException(
                    "A player combat-log message contains an internal identity.",
                    "message");
            foreach (string word in InternalWords)
                if (value.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
                    throw new ArgumentException(
                        "A player combat-log message contains internal terminology.",
                        "message");
            if (value.IndexOf(';') >= 0 && value.IndexOf('=') >= 0)
                throw new ArgumentException(
                    "A player combat-log message contains structured diagnostics.",
                    "message");
            return value;
        }

        /// <summary>
        /// A line with display names: the wording rules (internal identities, internal terminology, structured
        /// diagnostics) apply to the authored wording only, and the length limit to the whole published line.
        /// </summary>
        internal static string RequireValid(PlayerCombatLogLine line)
        {
            if (line == null) throw new ArgumentNullException("line");
            string authored = line.AuthoredText.Trim();
            if (authored.Length == 0)
                throw new ArgumentException("A player combat-log message is required.", "line");
            RequireValid(authored);
            string value = line.Text;
            if (!string.Equals(value.Trim(), value, StringComparison.Ordinal))
                throw new ArgumentException("A player combat-log message must already be trimmed.", "line");
            if (value.Length > HardMaximumLength)
                throw new ArgumentException("A player combat-log message is too long.", "line");
            return value;
        }

        internal static bool IsPreferredLength(string message)
        {
            return RequireValid(message).Length <= PreferredMaximumLength;
        }
    }
}
