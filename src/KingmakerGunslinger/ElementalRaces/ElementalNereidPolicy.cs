using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.ElementalRaces
{
    internal enum ElementalNereidResponse { Unseen = 0, Affected = 1, Resisted = 2, Interrupted = 3 }
    internal enum ElementalNereidEntry { Ignore, Save, ApplyRemaining }

    internal static class ElementalNereidPolicy
    {
        internal const int RadiusFeet = 20;
        internal static int HalfLevel(int totalLevel) { return Math.Max(0, totalLevel) / 2; }
        internal static int DurationRounds(int totalLevel) { return Math.Max(1, HalfLevel(totalLevel)); }
        internal static int DifficultyClass(int totalLevel, int currentCharismaModifier)
        { return 10 + HalfLevel(totalLevel) + currentCharismaModifier; }

        internal static ElementalNereidEntry Enter(ElementalNereidResponse response, bool eligible, bool unexpired)
        {
            if (!eligible || !unexpired) return ElementalNereidEntry.Ignore;
            switch (response)
            {
                case ElementalNereidResponse.Unseen: return ElementalNereidEntry.Save;
                case ElementalNereidResponse.Affected: return ElementalNereidEntry.ApplyRemaining;
                default: return ElementalNereidEntry.Ignore;
            }
        }

        internal static Dictionary<string, int> RestoreResponses(IEnumerable<KeyValuePair<string, int>> saved)
        {
            if (saved == null) throw new ArgumentNullException("saved");
            var result = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var entry in saved)
            {
                if (string.IsNullOrWhiteSpace(entry.Key) || result.ContainsKey(entry.Key))
                    throw new ArgumentException("Owned Nereid responses require unique, nonempty unit identities.", "saved");
                // Preserve future unknown values: Enter ignores them, instead of
                // granting a fresh save or turning them into an affected target.
                result.Add(entry.Key, entry.Value);
            }
            return result;
        }

        internal const string Description = "Once per rest, as a standard action, surround yourself with an aura with a 20-foot radius for 1 round per two character levels (minimum 1). Other humanoids within the aura and line of effect, including allies, must make a Will save (DC 10 + half your character level + your Charisma modifier) or become fascinated while inside it. They cannot act and take −4 on Perception checks.\n\nLeaving and returning grants no new save. A hostile approach the creature notices allows another save. An obvious threat or an ally’s Shake Free action ends the fascination for that creature.";
    }
}
