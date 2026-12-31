using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.WeaponIdentity
{
    /// <summary>
    /// Finds the named weapon behind a crafted item. An upgraded item keeps the identity of its original at the front. A
    /// reforged one is a copy of the plain new type, so its identity begins with that type, and only the description key of
    /// the source item still names the original. The crafting mod writes both into one fixed format and every later change
    /// keeps them. Only a complete identity in that format counts: a player can type any name, but not such a key.
    /// </summary>
    internal static class ReforgedWeaponIdentity
    {
        internal const string KeyPrefix = "KMG.CraftMagicItems.Reforged.";
        private const string Start = "#CraftMagicItems(enchantments=(";
        // The crafting mod ends a typed name with this mark and never allows it inside one.
        private const char NameEnd = '\u2714';
        // The mod writes each field at most once and always in this order.
        private static readonly string[] Fields = { "remove", "name", "ability", "activatableAbility", "charges", "weight",
            "material", "visual", "animation", "priceAdjust", "CL", "SL", "perDay", "nameId", "descriptionId", "secondEnd" };

        internal static string KeyFor(string canonicalGuid)
        {
            if (!IsBlueprintGuid(canonicalGuid))
                throw new ArgumentException("A 32-digit blueprint identity is required.", "canonicalGuid");
            return KeyPrefix + canonicalGuid;
        }

        /// <summary>Splits a complete crafted identity into the item it began as and its description key, which may be null.
        /// Anything that is cut short, repeated or out of order is refused.</summary>
        internal static bool TryRead(string craftedGuid, out string root, out string descriptionKey)
        {
            root = descriptionKey = null;
            if (craftedGuid == null || craftedGuid.Length <= 32 + Start.Length ||
                string.CompareOrdinal(craftedGuid, 32, Start, 0, Start.Length) != 0 ||
                !IsBlueprintGuid(craftedGuid.Substring(0, 32))) return false;
            int at = EndOfValue(craftedGuid, 32 + Start.Length);
            if (at < 0 || craftedGuid[at] != ')') return false;
            at++;
            string key = null;
            int last = -1;
            while (at < craftedGuid.Length && craftedGuid[at] == ',')
            {
                int equals = craftedGuid.IndexOf('=', at);
                int field = equals < 0 ? -1 : Array.IndexOf(Fields, craftedGuid.Substring(at + 1, equals - at - 1));
                if (field <= last) return false;
                last = field;
                bool typed = Fields[field] == "name";
                int end = typed ? craftedGuid.IndexOf(NameEnd, equals) : EndOfValue(craftedGuid, equals + 1);
                if (end <= equals + 1) return false;
                if (Fields[field] == "descriptionId")
                {
                    key = craftedGuid.Substring(equals + 1, end - equals - 1);
                    if (key.IndexOf('(') >= 0) return false;
                }
                at = typed ? end + 1 : end;
            }
            if (at != craftedGuid.Length - 1 || craftedGuid[at] != ')') return false;
            root = craftedGuid.Substring(0, 32);
            descriptionKey = key;
            return true;
        }

        /// <summary>
        /// The one named weapon this item is, or was made from. The pairs are the identity and the original description key of
        /// every named weapon; the crafting mod wrote that original key when this mod did not yet take part. An identity that
        /// points at two of them, or at one that is not listed, names none.
        /// </summary>
        internal static string Ancestor(string observedGuid, IEnumerable<KeyValuePair<string, string>> named)
        {
            if (string.IsNullOrWhiteSpace(observedGuid) || named == null) return null;
            string root, key;
            if (!TryRead(observedGuid, out root, out key)) root = observedGuid;
            string found = null;
            bool keyListed = false;
            foreach (KeyValuePair<string, string> value in named)
            {
                if (string.IsNullOrWhiteSpace(value.Key)) continue;
                bool byKey = key != null && (string.Equals(key, KeyPrefix + value.Key, StringComparison.Ordinal) ||
                    string.Equals(key, value.Value, StringComparison.Ordinal));
                keyListed |= byKey;
                if (!byKey && !string.Equals(root, value.Key, StringComparison.Ordinal)) continue;
                if (found != null && !string.Equals(found, value.Key, StringComparison.Ordinal)) return null;
                found = value.Key;
            }
            return key != null && !keyListed && key.StartsWith(KeyPrefix, StringComparison.Ordinal) ? null : found;
        }

        // The end of a value: a comma between fields or the bracket that closes the level around it. Its own brackets and
        // whatever they hold belong to it.
        private static int EndOfValue(string text, int start)
        {
            int depth = 0;
            for (int at = start; at < text.Length; at++)
            {
                char value = text[at];
                if (value == '(') depth++;
                else if (depth == 0 && (value == ')' || value == ',')) return at;
                else if (value == ')') depth--;
            }
            return -1;
        }

        private static bool IsBlueprintGuid(string value)
        {
            if (value == null || value.Length != 32) return false;
            foreach (char digit in value)
                if ((digit < '0' || digit > '9') && (digit < 'a' || digit > 'f')) return false;
            return true;
        }
    }
}
