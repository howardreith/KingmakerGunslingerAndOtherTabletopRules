using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerGunslinger.Compatibility
{
    /// <summary>One project weapon category, the Weapon Focus Plus group it belongs to, and a native weapon that must
    /// already be in that group.</summary>
    internal sealed class WeaponFocusPlusEntry
    {
        internal WeaponFocusPlusEntry(string category, string group, string anchor, string weapon)
        {
            Category = category;
            Group = group;
            Anchor = anchor;
            Weapon = weapon;
        }

        internal string Category { get; private set; }
        internal string Group { get; private set; }
        internal string Anchor { get; private set; }
        internal string Weapon { get; private set; }
    }

    /// <summary>
    /// Which entries may be added to Weapon Focus Plus's in-memory group map. An entry the player already mapped is theirs
    /// and stays; an entry whose group is missing or was rearranged is skipped rather than guessed. Firearms are never
    /// listed: their crossbow category is only an engine adapter (ADR-0004).
    /// </summary>
    internal static class WeaponFocusPlusGroupPolicy
    {
        internal static readonly WeaponFocusPlusEntry Spear =
            new WeaponFocusPlusEntry("4934983", "Spears", "Longspear", "Elven Branched Spear");
        internal static readonly WeaponFocusPlusEntry[] Eastern =
        {
            new WeaponFocusPlusEntry("4934984", "Light Blades", "Kukri", "Wakizashi"),
            new WeaponFocusPlusEntry("4934985", "Heavy Blades", "Longsword", "Katana"),
            new WeaponFocusPlusEntry("4934986", "Heavy Blades", "Greatsword", "Nodachi")
        };

        internal static WeaponFocusPlusEntry[] Enabled(bool elvenBranchedSpears, bool easternWeapons)
        {
            return (elvenBranchedSpears ? new[] { Spear } : new WeaponFocusPlusEntry[0])
                .Concat(easternWeapons ? Eastern : new WeaponFocusPlusEntry[0]).ToArray();
        }

        /// <summary>Adds what is safe and returns it. Every other entry gets one reason in <paramref name="skipped"/>.</summary>
        internal static WeaponFocusPlusEntry[] Add(IDictionary<string, string> groups, IEnumerable<WeaponFocusPlusEntry> entries,
            ICollection<string> skipped)
        {
            if (groups == null) throw new ArgumentNullException("groups");
            if (entries == null) throw new ArgumentNullException("entries");
            var added = new List<WeaponFocusPlusEntry>();
            foreach (WeaponFocusPlusEntry entry in entries)
            {
                string existing, anchor;
                if (groups.TryGetValue(entry.Category, out existing))
                {
                    if (existing != entry.Group) skipped.Add(entry.Weapon + "=kept-player-group");
                    continue;
                }
                if (!groups.TryGetValue(entry.Anchor, out anchor) || anchor != entry.Group)
                {
                    skipped.Add(entry.Weapon + "=" + entry.Group + "-group-missing-or-changed");
                    continue;
                }
                groups.Add(entry.Category, entry.Group);
                added.Add(entry);
            }
            return added.ToArray();
        }

        /// <summary>
        /// Whether one of the character's copies of a feat applies to the wielded weapon, when several of them cover it.
        /// Before these weapons had a group, a player could take the same feat for one of them and for another weapon of that
        /// group; it still counts once. An added weapon takes the copy for exactly that weapon, else one for a weapon the
        /// game itself has. On a native weapon only the added weapons' copies give way, so what Weapon Focus Plus does with
        /// native weapons alone never changes.
        /// </summary>
        internal static bool Applies(IList<string> covering, int copy, string weapon, ICollection<string> added)
        {
            if (covering == null || copy < 0 || covering.Count < 2) return true;
            if (!added.Contains(weapon) && !added.Contains(covering[copy])) return true;
            int applying = covering.IndexOf(weapon);
            for (int index = 0; applying < 0 && index < covering.Count; index++)
                if (!added.Contains(covering[index])) applying = index;
            return copy == Math.Max(applying, 0);
        }

        /// <summary>Takes back exactly the additions that still hold the value this mod wrote.</summary>
        internal static void Remove(IDictionary<string, string> groups, IEnumerable<WeaponFocusPlusEntry> added)
        {
            foreach (WeaponFocusPlusEntry entry in added)
            {
                string current;
                if (groups.TryGetValue(entry.Category, out current) && current == entry.Group) groups.Remove(entry.Category);
            }
        }
    }
}
