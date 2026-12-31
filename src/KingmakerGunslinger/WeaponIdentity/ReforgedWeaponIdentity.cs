using System;

namespace KingmakerGunslinger.WeaponIdentity
{
    /// <summary>
    /// Recognizes a named weapon that a crafting mod reforged into another type. The reforged item is a copy of the plain
    /// new type, so its identity no longer begins with the named weapon. The crafting mod's own identity format carries the
    /// description key of the source item, and every later change keeps it. That exact key is the only link that is read:
    /// a player can type any name, but not that key.
    /// </summary>
    internal static class ReforgedWeaponIdentity
    {
        internal const string KeyPrefix = "KMG.CraftMagicItems.Reforged.";
        private const string Suffix = "#CraftMagicItems(";
        private const string Field = ",descriptionId=";
        // The crafting mod ends a typed name with this mark and never allows it inside one.
        private const char NameEnd = '\u2714';

        internal static string KeyFor(string canonicalGuid)
        {
            if (!IsBlueprintGuid(canonicalGuid))
                throw new ArgumentException("A 32-digit blueprint identity is required.", "canonicalGuid");
            return KeyPrefix + canonicalGuid;
        }

        /// <summary>The description key in a crafted identity, or null.</summary>
        internal static string ReadKey(string craftedGuid)
        {
            if (craftedGuid == null || craftedGuid.IndexOf(Suffix, StringComparison.Ordinal) != 32 ||
                !IsBlueprintGuid(craftedGuid.Substring(0, 32)) || craftedGuid[craftedGuid.Length - 1] != ')') return null;
            int name = craftedGuid.IndexOf(",name=", StringComparison.Ordinal);
            int nameEnd = craftedGuid.LastIndexOf(NameEnd);
            if (name >= 0 && nameEnd < name) return null;
            int start = craftedGuid.IndexOf(Field, Math.Max(32, nameEnd), StringComparison.Ordinal);
            if (start < 0) return null;
            start += Field.Length;
            int end = craftedGuid.IndexOf(',', start);
            if (end < 0) end = craftedGuid.Length - 1;
            return end > start ? craftedGuid.Substring(start, end - start) : null;
        }

        /// <summary>
        /// The original description key is accepted too: the crafting mod wrote it when this mod did not yet take part.
        /// </summary>
        internal static bool IsReforgedFrom(string canonicalGuid, string canonicalDescriptionKey, string craftedGuid)
        {
            string key = ReadKey(craftedGuid);
            return key != null && IsBlueprintGuid(canonicalGuid) &&
                (string.Equals(key, KeyPrefix + canonicalGuid, StringComparison.Ordinal) ||
                    string.Equals(key, canonicalDescriptionKey, StringComparison.Ordinal));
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
