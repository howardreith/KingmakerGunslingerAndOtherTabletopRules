using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Classes
{
    /// <summary>
    /// Whether a character lost a Gun Training pick because all three firearm types of earlier versions were already trained.
    /// Everything comes from the recorded picks; anything that does not add up gives no answer and changes nothing.
    /// </summary>
    internal static class GunTrainingMakeUpPolicy
    {
        internal const string Symbol = "KMG.Classes.GunTrainingMakeUp";
        internal static string ChoiceSymbol(FirearmKind kind) { return Symbol + kind; }

        /// <param name="offeredLevels">The class levels at which this character's class and archetype offer the choice.</param>
        /// <param name="picks">The recorded picks: class level and firearm kind, or null for a pick that is no known kind.</param>
        /// <param name="trained">The kinds the character is trained in.</param>
        /// <returns>The level whose pick was lost, or null.</returns>
        internal static int? LostLevel(int classLevel, IEnumerable<int> offeredLevels, IEnumerable<KeyValuePair<int, FirearmKind?>> picks,
            IEnumerable<FirearmKind> trained)
        {
            int[] reached = offeredLevels.Where(level => level <= classLevel).OrderBy(level => level).ToArray();
            KeyValuePair<int, FirearmKind?>[] recorded = picks.ToArray();
            FirearmKind[] known = trained.ToArray();
            if (reached.Length != reached.Distinct().Count() || recorded.Any(pick => !pick.Value.HasValue || !reached.Contains(pick.Key)) ||
                recorded.Select(pick => pick.Key).Distinct().Count() != recorded.Length) return null;
            FirearmKind[] chosen = recorded.Select(pick => pick.Value.Value).ToArray();
            if (chosen.Distinct().Count() != chosen.Length || !new HashSet<FirearmKind>(chosen).SetEquals(known)) return null;
            // Lost to exhaustion: exactly the last pick is missing, and nothing was left to choose when it came.
            if (reached.Length != recorded.Length + 1 || recorded.Any(pick => pick.Key == reached[reached.Length - 1]) ||
                !OfficialFirearmSupport.Kinds.All(chosen.Contains) || chosen.Any(EarlyFirearmFamily.IsDoubleBarreled)) return null;
            return reached[reached.Length - 1];
        }
    }
}
