using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerGunslinger.RuntimeTesting
{
    /// <summary>One live action on a unit, and the features whose AddFacts component applied that exact fact.</summary>
    internal sealed class LiveFirearmAction
    {
        internal readonly string Id;
        internal readonly string[] Sources;

        internal LiveFirearmAction(string id, params string[] sources)
        {
            Id = id;
            Sources = sources ?? new string[0];
        }
    }

    /// <summary>
    /// The actions each firearm proficiency owes its holder, written down here by permanent blueprint ID and never read
    /// from the grant under test. A unit passes when the grant names exactly these and each is live once, from that grant.
    /// </summary>
    internal static class FirearmActionGrantVerdict
    {
        internal const string Full = "5148f69223044799800b65732b6cabea";
        internal const string OneHanded = "1c6f66f734f64535a7de50030023a0dd";
        internal const string TwoHanded = "cbf3d4e79b6144b9b76480d8b242d37c";

        internal const string ReloadFirearm = "19e24b74331f437282077ce58e739d0f";
        internal const string ScatterShot = "3bf6d00c24d94d32a69c1f700a6eeb36";
        internal const string UsePaperCartridges = "b0f16e90dc4e48929e111a7d56b62e5d";
        internal const string UseFlareCartridges = "3b60fba35ef64d409a9dcccb6cfee963";
        internal const string UseDragonsBreathCartridges = "d1be309f91f74f28beca4375b4fb610c";
        internal const string DragonsBreathCone = "555d7c13b79644fb9f953be34b9fc36d";

        /// <summary>The cartridges argument is the profile under test, never what happened to register.</summary>
        internal static string[] Expected(string proficiency, bool alchemicalCartridges)
        {
            bool oneHanded = proficiency == OneHanded;
            if (!oneHanded && proficiency != Full && proficiency != TwoHanded)
                throw new ArgumentException("Not a firearm proficiency: " + proficiency, "proficiency");
            var ids = new List<string> { ReloadFirearm, UsePaperCartridges };
            if (!oneHanded) ids.Add(ScatterShot);
            if (alchemicalCartridges)
            {
                ids.Add(UseFlareCartridges);
                if (!oneHanded) ids.AddRange(new[] { UseDragonsBreathCartridges, DragonsBreathCone });
            }
            return ids.ToArray();
        }

        /// <summary>
        /// Every difference from the specification. Empty means exact. The grant is given as its AddFacts components, of which
        /// a proficiency has one; cartridges that should have registered and did not are a difference of their own.
        /// </summary>
        internal static string[] Problems(string proficiency, bool alchemicalCartridges, bool cartridgesRegistered,
            IEnumerable<string[]> grantComponents, IEnumerable<LiveFirearmAction> live)
        {
            string[] expected = Expected(proficiency, alchemicalCartridges);
            string[][] components = (grantComponents ?? new string[0][]).ToArray();
            string[] grant = components.SelectMany(value => value ?? new string[0]).ToArray();
            LiveFirearmAction[] actions = (live ?? new LiveFirearmAction[0]).ToArray();
            var problems = new List<string>();
            if (cartridgesRegistered != alchemicalCartridges)
                problems.Add(alchemicalCartridges ? "cartridges-not-registered" : "cartridges-unexpected");
            if (components.Length != 1) problems.Add("grant-components-" + components.Length);
            foreach (string id in expected)
            {
                int named = grant.Count(value => value == id);
                if (named != 1) problems.Add("grant-names-" + named + ":" + id);
                LiveFirearmAction[] held = actions.Where(value => value.Id == id).ToArray();
                if (held.Length != 1) problems.Add("live-" + held.Length + ":" + id);
                foreach (LiveFirearmAction action in held)
                    if (action.Sources.Length != 1 || action.Sources[0] != proficiency)
                        problems.Add("source-" + (action.Sources.Length == 0 ? "none" : string.Join("+", action.Sources)) + ":" + id);
            }
            foreach (string id in grant.Where(value => !expected.Contains(value)).Distinct())
                problems.Add("grant-unexpected:" + id);
            foreach (LiveFirearmAction action in actions.Where(value => value.Sources.Contains(proficiency) && !expected.Contains(value.Id)))
                problems.Add("live-unexpected:" + action.Id);
            return problems.ToArray();
        }
    }
}
