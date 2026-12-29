using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KingmakerGunslinger.FavoredClass;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>One standalone member of the pair as the live library and selector show it.</summary>
    internal sealed class StackMember
    {
        internal string Id, Name, ParentId;

        /// <summary>Rows of the Alchemist selector that are this exact object, and the first such row.</summary>
        internal int Listed, Index;

        /// <summary>It carries no combination marker.</summary>
        internal bool Standalone;

        /// <summary>Metadata a pair cannot combine (spellbook, skills, attack, saves and so on).</summary>
        internal string[] Unsupported = new string[0];

        /// <summary>Every removal, repeated rows included, as "level:feature GUID".</summary>
        internal string[] Removals = new string[0];

        /// <summary>Every addition, in the same form.</summary>
        internal string[] Additions = new string[0];

        /// <summary>The additions the pair relies on.</summary>
        internal string[] Grants = new string[0];
    }

    /// <summary>What already claims the pair's permanent identity.</summary>
    internal sealed class StackClaims
    {
        internal bool IdentityOccupied, IdentityEquivalent, LookupOccupied, LookupSame;

        /// <summary>Why the registered row could not be read on screen, or null. Never part of its identity.</summary>
        internal string TextProblem;

        /// <summary>Selector rows that are the registered object.</summary>
        internal int OwnRows;

        /// <summary>Other rows with the pair's GUID, internal name or exact member set.</summary>
        internal int RivalRows;

        /// <summary>Anything else that claims the pair outside the selector: in the host's map or either library list.</summary>
        internal int RivalClaims;
    }

    internal enum StackPlan { Create, Reuse, Conflict }

    /// <summary>
    /// The one supported pair, Toxicant (Call of the Wild) with Gun Chemist, joined by Favored Class. The rules here are
    /// game-independent. The removal lists are written out separately from the blueprints that produce them, so a changed
    /// trade on either side is noticed instead of being combined.
    /// </summary>
    internal static class ToxicantStackRules
    {
        internal const string PairSymbol = "KMG.GunChemist.Toxicant.Archetype";
        internal const string PairGuid = "31dd614828d00b851922618cbfb7c02d";
        internal const string ToxicantGuid = "ad9d36a0e5d7499498c6cc59f43b3afe";
        internal const string ToxicantName = "ToxicantArchetype";
        internal const string GunChemistGuid = "9c4057e8cd07421181e4add54b8cfad3";
        internal const string GunChemistName = "KMG_GunChemist_Archetype";
        internal const string PairName = ToxicantName + GunChemistName;
        internal const string AlchemistGuid = "0937bec61c0dabc468428f496580c721";
        internal const string NameSeparator = " / ";

        /// <summary>The Alchemist's own Discovery selection.</summary>
        internal const string DiscoveryGuid = "cd86c437488386f438dcc9ae727ea2a6";

        /// <summary>More than the coordinator's own first update and every look the host is granted.</summary>
        internal const int MaximumPendingUpdates = Compatibility.LiveProvider.StartUpdates + FavoredClassHostWait.LibraryUpdates + 6;

        internal const string Description =
            "A toxicant gun chemist infuses ammunition with alchemical ordnance and produces a toxin that can be applied to a weapon or delivered by touch. You still prepare extracts. Toxic Secretion replaces mutagen, and alchemical ordnance replaces bombs. Poison and ordnance have separate daily uses.";

        private const string Mutagen = "cee8f65448ce71c4b8b8ca13751dd8ea";
        private const string PersistentMutagen = "75ba281feb2b96547a3bfb12ecaff052";
        private const string ThrowAnything = "65c538dcfd91930489ad3ab18ad9204b";
        private const string Bombs = "c59b2f256f5a70a4d896568658315b7d";
        private const string PoisonResistance = "c9022272c87bd66429176ce5c597989c";
        private const string PoisonImmunity = "202af59b918143a4ab7c33d72c8eb6d5";
        private const string ToxicSecretion = "ad791400d83d45529b4f572f5ea5c185";
        private const string PoisonImprovement = "a18ef0e245904e1a8bd52c6a990a3abb";
        private const string PoisonMoveAction = "60e0030d30a64d9f8e624d09767594d3";
        private const string PoisonSwiftAction = "998474cb9c20449ba4230c799201b386";

        internal static string Removal(int level, string feature)
        {
            return level.ToString(CultureInfo.InvariantCulture) + ":" + feature;
        }

        internal static string[] ToxicantTrade()
        {
            return new[] { Removal(1, Mutagen), Removal(14, PersistentMutagen) };
        }

        /// <summary>What Call of the Wild's Toxicant gives in return.</summary>
        internal static string[] ToxicantGrants()
        {
            return new[] { Removal(1, ToxicSecretion), Removal(3, PoisonMoveAction), Removal(6, PoisonSwiftAction) }
                .Concat(Enumerable.Range(1, 6).Select(step => Removal(3 * step, PoisonImprovement))).ToArray();
        }

        internal static string[] GunChemistTrade()
        {
            return new[] { Removal(1, ThrowAnything) }
                .Concat(Enumerable.Range(0, 10).Select(step => Removal(1 + 2 * step, Bombs)))
                .Concat(new[] { 2, 5, 8 }.Select(level => Removal(level, PoisonResistance)))
                .Concat(new[] { Removal(10, PoisonImmunity) }).ToArray();
        }

        /// <summary>Whether this is the real standalone archetype. Saves need no more than this.</summary>
        internal static string IdentityProblem(StackMember member, string id, string name)
        {
            if (member == null) return name + "-missing";
            if (member.Id != id || member.Name != name) return name + "-identity";
            if (member.ParentId != AlchemistGuid) return name + "-parent";
            return member.Standalone ? null : name + "-not-standalone";
        }

        /// <summary>
        /// Why the pair may not be offered, or null. <paramref name="classRows"/> is the live class progression: the engine
        /// skips a removal that finds nothing to remove, so each trade must still be there to give up. Never overrides the
        /// host's own refusal.
        /// </summary>
        internal static string OfferProblem(StackMember toxicant, StackMember gunChemist, string[] classRows)
        {
            foreach (StackMember member in new[] { toxicant, gunChemist })
            {
                if (member.Listed != 1) return member.Name + "-rows=" + member.Listed;
                if (member.Unsupported.Length != 0)
                    return member.Name + "-unsupported=" + string.Join(",", member.Unsupported);
            }
            if (toxicant.Index >= gunChemist.Index) return "member-order";
            // Before the exact trades, so that a shared cost is reported as one.
            string[] shared = toxicant.Removals.Intersect(gunChemist.Removals, StringComparer.Ordinal).ToArray();
            if (shared.Length != 0) return "shared-removal=" + string.Join(",", shared);
            if (!SameRows(toxicant.Removals, ToxicantTrade())) return toxicant.Name + "-trade";
            if (!SameRows(gunChemist.Removals, GunChemistTrade())) return gunChemist.Name + "-trade";
            // Another mod may add something unrelated. It may not repeat a reviewed grant or hand a traded feature back.
            string[] traded = toxicant.Removals.Concat(gunChemist.Removals).ToArray();
            foreach (StackMember member in new[] { toxicant, gunChemist })
            {
                string[] reviewed = member.Grants.Concat(traded).Select(Feature).ToArray();
                if (member.Grants.Length == 0 || !SameRows(member.Additions.Where(row => reviewed.Contains(Feature(row))), member.Grants))
                    return member.Name + "-grants";
            }
            // A removal takes one copy, so a second one would stay.
            string[] off = traded.Where(row => classRows.Count(value => value == row) != 1).ToArray();
            return off.Length == 0 ? null : "class-progression-differs=" + string.Join(",", off);
        }

        private static string Feature(string row)
        {
            return row.Substring(row.IndexOf(':') + 1);
        }

        /// <summary>
        /// The host adds its combinations one by one and swallows a failure, so one combination does not prove that it
        /// finished. Every two standalone rows it saw and accepts must have theirs. <paramref name="singles"/> are the rows
        /// before the first combination, without the Gun Chemist, which comes later. This covers the Alchemist. The host
        /// leaves no sign that a later class also finished, and the Alchemist's rows do not depend on one.
        /// </summary>
        internal static bool HostFinished<T>(IList<T> singles, Func<T, T, bool> accepts, Func<T, T, bool> combined)
        {
            for (int first = 0; first < singles.Count; first++)
                for (int second = first + 1; second < singles.Count; second++)
                    if (accepts(singles[first], singles[second]) && !combined(singles[first], singles[second])) return false;
            return true;
        }

        /// <summary>Waits for the Favored Class coordinator, but not forever.</summary>
        internal static bool KeepWaiting(bool coordinatorFinished, int waited)
        {
            return !coordinatorFinished && waited < MaximumPendingUpdates;
        }

        /// <summary>
        /// One update of the combination: it waits for the coordinator, and then looks at the host itself, because the
        /// coordinator may have stopped for a reason that does not concern the combination. It has only the looks that the
        /// coordinator left, so a host that the coordinator gave up on is not waited for a second time.
        /// </summary>
        internal static bool StillPending(bool coordinatorFinished, ref int waited, FavoredClassHostWait wait, Func<FavoredClassHostDecision> look)
        {
            if (KeepWaiting(coordinatorFinished, waited))
            {
                waited++;
                return true;
            }
            FavoredClassHostDecision decision = look();
            return decision != null && wait.Again(decision);
        }

        /// <summary>Order does not matter, but a repeated row counts.</summary>
        private static bool SameRows(IEnumerable<string> actual, IEnumerable<string> expected)
        {
            return actual.OrderBy(value => value, StringComparer.Ordinal).SequenceEqual(
                expected.OrderBy(value => value, StringComparer.Ordinal), StringComparer.Ordinal);
        }

        /// <summary>
        /// Any language and any length will do, but a player must have something to read, and it must not present the row as
        /// one of its two members. <paramref name="members"/> holds their names and descriptions.
        /// </summary>
        internal static string TextProblem(string name, string description, params string[] members)
        {
            return string.IsNullOrWhiteSpace(name) ? "pair-name-missing" :
                string.IsNullOrWhiteSpace(description) ? "pair-description-missing" :
                members.Contains(name) ? "pair-name-of-a-member" :
                members.Contains(description) ? "pair-description-of-a-member" : null;
        }

        /// <summary>
        /// Reuses only a complete row in the state this call wants. Anything partial, reversed or foreign is a conflict and
        /// is left exactly as it was found.
        /// </summary>
        internal static StackPlan Plan(StackClaims claims, bool offer, out string reason)
        {
            reason = claims.RivalRows != 0 ? "selector-conflict" :
                claims.IdentityOccupied && !claims.IdentityEquivalent ? "identity-occupied" :
                claims.IdentityOccupied && claims.TextProblem != null ? claims.TextProblem :
                claims.LookupOccupied && !claims.LookupSame ? "host-lookup-occupied" :
                claims.RivalClaims != 0 ? "rival-claim" : null;
            if (reason != null) return StackPlan.Conflict;
            if (!claims.IdentityOccupied) return StackPlan.Create;
            if (claims.OwnRows == (offer ? 1 : 0) && claims.LookupSame == offer) return StackPlan.Reuse;
            reason = "stale-entry";
            return StackPlan.Conflict;
        }

        /// <summary>
        /// The row where the host's depth-first walk would have added <paramref name="key"/>. Each entry of
        /// <paramref name="rows"/> holds the member positions of a verified combination, or null for any other row.
        /// </summary>
        internal static int InsertAt(IList<int[]> rows, int[] key)
        {
            int next = rows.Count;
            for (int index = 0; index < rows.Count; index++)
            {
                if (rows[index] == null) continue;
                if (Compare(rows[index], key) > 0) return index;
                next = index + 1;
            }
            return next;
        }

        private static int Compare(int[] left, int[] right)
        {
            for (int index = 0; index < left.Length && index < right.Length; index++)
                if (left[index] != right[index]) return left[index].CompareTo(right[index]);
            return left.Length.CompareTo(right.Length);
        }
    }
}
