using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.WeaponIdentity
{
    /// <summary>
    /// Finds the named weapon behind a crafted item. An upgraded item keeps the identity of its original at the front. A
    /// reforged one is a copy of the plain new type, so its identity begins with that type, and only the description key of
    /// the source item still names the original. The crafting mod writes both into one fixed format. Its window leaves the
    /// key off when it adds a quality; CraftMagicItemsConversionGuard hands it on there. Only a complete identity counts
    /// whose every value is one the crafting mod itself can write and read: a player can type any name, but not such a key.
    /// </summary>
    internal static class ReforgedWeaponIdentity
    {
        internal const string KeyPrefix = "KMG.CraftMagicItems.Reforged.";
        private const string Prefix = "#CraftMagicItems(";
        private const string Start = Prefix + "enchantments=(";
        // The crafting mod ends a typed name with this mark and never allows it inside one.
        private const char NameEnd = '\u2714';
        // The mod writes each field at most once and always in this order.
        private static readonly string[] Fields = { "remove", "name", "ability", "activatableAbility", "charges", "weight",
            "material", "visual", "animation", "priceAdjust", "CL", "SL", "perDay", "nameId", "descriptionId", "secondEnd" };

        private static readonly string[] Animations = { "null", "None", "Fist", "SlashingOneHanded", "Dagger", "Fencing",
            "PiercingOneHanded", "Shield", "SlashingTwoHanded", "PiercingTwoHanded", "Double", "Bow", "Crossbow", "Sling",
            "Blowgun", "ThrownStraight", "ThrownArc", "TorchOneHanded", "AxeTwoHanded", "MartialArts", "SpecialDevilClaws" };

        internal static string KeyFor(string canonicalGuid)
        {
            if (!IsBlueprintGuid(canonicalGuid))
                throw new ArgumentException("A 32-digit blueprint identity is required.", "canonicalGuid");
            return KeyPrefix + canonicalGuid;
        }

        /// <summary>Splits a complete crafted identity into the item it began as and its description key, which may be null.
        /// Anything that is cut short, repeated, out of order or not of the kind its field holds is refused.</summary>
        internal static bool TryRead(string craftedGuid, out string root, out string descriptionKey)
        {
            root = descriptionKey = null;
            if (craftedGuid == null || craftedGuid.Length <= 32 + Start.Length ||
                string.CompareOrdinal(craftedGuid, 32, Start, 0, Start.Length) != 0 ||
                !IsBlueprintGuid(craftedGuid.Substring(0, 32))) return false;
            int at = EndOfValue(craftedGuid, 32 + Start.Length);
            if (at < 0 || craftedGuid[at] != ')' ||
                !AreIdentities(craftedGuid.Substring(32 + Start.Length, at - 32 - Start.Length), true)) return false;
            at++;
            string key = null;
            bool named = false;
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
                string value = craftedGuid.Substring(equals + 1, end - equals - 1);
                if (!IsValue(Fields[field], value)) return false;
                named |= typed;
                if (Fields[field] == "descriptionId") key = value;
                at = typed ? end + 1 : end;
            }
            if (at != craftedGuid.Length - 1 || craftedGuid[at] != ')') return false;
            // Reforging always hands on the item's name together with its description, and every later change keeps a name. A
            // description alone is not from there and names no original.
            if (!named && key != null)
            {
                if (key.StartsWith(KeyPrefix, StringComparison.Ordinal)) return false;
                key = null;
            }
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

        private static bool IsValue(string field, string value)
        {
            switch (field)
            {
                case "name": return true;
                case "nameId":
                case "descriptionId": return value.IndexOf('(') < 0;
                case "remove": return AreIdentities(value, false);
                case "ability":
                case "activatableAbility": return value == "null" || IsIdentity(value);
                case "secondEnd": return IsIdentity(value);
                case "visual": return value == "null" || IsBlueprintGuid(value);
                case "animation": return Array.IndexOf(Animations, value) >= 0;
                case "material": return value == "ColdIron" || value == "Silver" || value == "Adamantite";
                case "priceAdjust": return IsNumber(value[0] == '-' ? value.Substring(1) : value);
                default: return IsNumber(value);
            }
        }

        private static bool AreIdentities(string list, bool mayBeEmpty)
        {
            if (list.Length == 0) return mayBeEmpty;
            foreach (string value in list.Split(';')) if (!IsIdentity(value)) return false;
            return true;
        }

        // A blueprint of the game or of a mod, or one of them that the crafting mod changed. What it changed is either the
        // format above, a short label, a list of component values or the levels of a spell it holds.
        private static bool IsIdentity(string value)
        {
            if (value.Length < 32 || !IsBlueprintGuid(value.Substring(0, 32).ToLowerInvariant())) return false;
            if (value.Length == 32) return true;
            if (value.Length <= 33 + Prefix.Length ||
                string.CompareOrdinal(value, 32, Prefix, 0, Prefix.Length) != 0) return false;
            string ignored;
            if (string.CompareOrdinal(value, 32, Start, 0, Start.Length) == 0) return TryRead(value, out ignored, out ignored);
            int at = 32 + Prefix.Length;
            int end = EndOfValue(value, at);
            if (end == value.Length - 1 && value[end] == ')' && IsWord(value.Substring(at, end - at))) return true;
            while (end > at)
            {
                int equals = value.IndexOf('=', at, end - at);
                if (equals <= at || equals + 1 >= end) return false;
                string field = value.Substring(at, equals - at), content = value.Substring(equals + 1, end - equals - 1);
                int inner = content.IndexOf('(');
                int close = field.IndexOf(']');
                bool valid = field == "CL" || field == "SL" ? IsNumber(content) :
                    field == "spellId" ? content[0] == '(' && IsIdentity(content.Substring(1, content.Length - 2)) :
                    (field == "nameId" || field == "descriptionId" || close > 10 &&
                        field.StartsWith("Component[", StringComparison.Ordinal) && IsNumber(field.Substring(10, close - 10))) &&
                    (inner < 0 || IsIdentity(content));
                if (!valid) return false;
                if (value[end] == ')') return end == value.Length - 1;
                at = end + 1;
                end = EndOfValue(value, at);
            }
            return false;
        }

        private static bool IsWord(string value)
        {
            foreach (char letter in value) if ((letter < 'a' || letter > 'z') && (letter < 'A' || letter > 'Z')) return false;
            return value.Length != 0;
        }

        private static bool IsNumber(string value)
        {
            int ignored;
            foreach (char digit in value) if (digit < '0' || digit > '9') return false;
            return int.TryParse(value, out ignored); // Not for an empty or a too large one.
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
