using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;

namespace KingmakerGunslinger.Compatibility
{
    /// <summary>
    /// Whether a reviewed provider method is what the game really runs. A method body or a patch attribute says what a
    /// build intends; only the registration on the native method says what is in effect.
    /// </summary>
    internal static class EffectiveHook
    {
        /// <summary>
        /// Null when <paramref name="reviewed"/> is registered on <paramref name="target"/> exactly once, in that role and
        /// under its own mod's name, and nothing else of its class is. Other mods' patches have no say.
        /// </summary>
        internal static string Problem(HarmonyInstance harmony, MethodBase target, MethodInfo reviewed, bool prefix, string owner)
        {
            if (harmony == null || target == null || reviewed == null) return "hook-unreadable";
            Patches patches = On(harmony, target);
            if (patches == null) return "hook-not-installed";
            Patch[] own = patches.Prefixes.Concat(patches.Postfixes).Concat(patches.Transpilers).Where(value => value.patch != null &&
                value.patch.DeclaringType == reviewed.DeclaringType).ToArray();
            if (own.Length == 0) return "hook-not-installed";
            if (own.Length != 1) return "hook-count=" + own.Length;
            if (!Same(own[0].patch, reviewed)) return "hook-is-another-method";
            if ((prefix ? patches.Prefixes : patches.Postfixes).All(value => !Same(value.patch, reviewed))) return "hook-role";
            return own[0].owner == owner ? null : "hook-owner=" + own[0].owner;
        }

        /// <summary>Null when the reviewed postfix runs after every postfix of <paramref name="earlierOwner"/>.</summary>
        internal static string OrderProblem(HarmonyInstance harmony, MethodBase target, MethodInfo reviewed, string earlierOwner)
        {
            Patches patches = On(harmony, target);
            Patch own = patches == null ? null : patches.Postfixes.FirstOrDefault(value => Same(value.patch, reviewed));
            if (own == null) return "hook-not-installed";
            Patch[] earlier = patches.Postfixes.Where(value => value.owner == earlierOwner).ToArray();
            return earlier.Length == 0 ? "no-hook-of-" + earlierOwner :
                earlier.All(value => Precedes(value, own)) ? null : "runs-before-" + earlierOwner;
        }

        /// <summary>The patches of a method, or null. The newer loaders' Harmony facade throws for a method nobody patched.</summary>
        internal static Patches On(HarmonyInstance harmony, MethodBase target)
        {
            return harmony.GetPatchedMethods().Contains(target) ? harmony.GetPatchInfo(target) : null;
        }

        /// <summary>Harmony's own order: the named constraints, then the priority, then the registration.</summary>
        internal static bool Precedes(Patch left, Patch right)
        {
            if (Names(left.before, right.owner) || Names(right.after, left.owner)) return true;
            if (Names(right.before, left.owner) || Names(left.after, right.owner)) return false;
            return left.priority != right.priority ? left.priority > right.priority : left.index < right.index;
        }

        private static bool Names(IEnumerable<string> list, string owner) { return list != null && list.Contains(owner); }

        private static bool Same(MethodBase left, MethodBase right)
        {
            return left != null && right != null && (left == right || left.Module == right.Module && left.MetadataToken == right.MetadataToken);
        }
    }
}
