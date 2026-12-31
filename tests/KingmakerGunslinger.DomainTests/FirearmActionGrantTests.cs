using System;
using System.IO;
using System.Linq;
using KingmakerGunslinger.RuntimeTesting;
using Newtonsoft.Json.Linq;
using Verdict = KingmakerGunslinger.RuntimeTesting.FirearmActionGrantVerdict;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>The check that each firearm proficiency gives its holder exactly the specified actions, once each.</summary>
    internal static class FirearmActionGrantTests
    {
        private static readonly string[] Trio = { Verdict.ReloadFirearm, Verdict.ScatterShot, Verdict.UsePaperCartridges };

        private static LiveFirearmAction[] Live(string source, params string[] ids)
        {
            return ids.Select(id => new LiveFirearmAction(id, source)).ToArray();
        }

        private static string Judge(string proficiency, bool cartridges, string[] granted, params LiveFirearmAction[] live)
        {
            return string.Join(",", Verdict.Problems(proficiency, cartridges, cartridges, new[] { granted }, live));
        }

        internal static void EachProficiencyOwesItsOwnActions()
        {
            string[] alchemical = { Verdict.UseFlareCartridges, Verdict.UseDragonsBreathCartridges, Verdict.DragonsBreathCone };
            string[] oneHanded = { Verdict.ReloadFirearm, Verdict.UsePaperCartridges };
            foreach (string proficiency in new[] { Verdict.Full, Verdict.TwoHanded })
            {
                Assertions.Equal("", Judge(proficiency, false, Trio, Live(proficiency, Trio)), "the original three");
                string[] six = Trio.Concat(alchemical).ToArray();
                Assertions.Equal("", Judge(proficiency, true, six, Live(proficiency, six)), "with alchemical cartridges");
                Assertions.True(Judge(proficiency, true, Trio, Live(proficiency, Trio)).Length != 0, "three actions are not enough with cartridges");
                Assertions.True(Judge(proficiency, false, six, Live(proficiency, six)).Length != 0, "six actions are too many without them");
            }
            string[] flare = oneHanded.Concat(new[] { Verdict.UseFlareCartridges }).ToArray();
            Assertions.Equal("", Judge(Verdict.OneHanded, false, oneHanded, Live(Verdict.OneHanded, oneHanded)), "one-handed");
            Assertions.Equal("", Judge(Verdict.OneHanded, true, flare, Live(Verdict.OneHanded, flare)), "one-handed gains only the flare");
            bool refused = false;
            try { Verdict.Expected("unknown", true); } catch (ArgumentException) { refused = true; }
            Assertions.True(refused, "an unknown proficiency has no specification");
        }

        internal static void EveryFaultIsNamed()
        {
            string full = Verdict.Full, scatter = Verdict.ScatterShot, stranger = "13626eb6f20248b5934172c3270d167f";
            string[] substituted = { Verdict.ReloadFirearm, stranger, Verdict.UsePaperCartridges };
            string[] rest = { Verdict.ReloadFirearm, Verdict.UsePaperCartridges };
            Assertions.Equal("live-0:" + scatter, Judge(full, false, Trio, Live(full, rest)), "missing on the unit");
            Assertions.Equal("grant-names-0:" + scatter, Judge(full, false, rest, Live(full, Trio)), "missing from the grant");
            Assertions.Equal("grant-names-0:" + scatter + ",live-0:" + scatter + ",grant-unexpected:" + stranger + ",live-unexpected:" + stranger,
                Judge(full, false, substituted, Live(full, substituted)), "another action in its place, same count");
            Assertions.Equal("live-2:" + scatter, Judge(full, false, Trio, Live(full, Trio.Concat(new[] { scatter }).ToArray())), "held twice");
            Assertions.Equal("grant-names-2:" + scatter, Judge(full, false, Trio.Concat(new[] { scatter }).ToArray(), Live(full, Trio)), "granted twice");
            Assertions.Equal("source-none:" + scatter, Judge(full, false, Trio, Live(full, rest).Concat(new[] {
                new LiveFirearmAction(scatter) }).ToArray()), "held from elsewhere");
            Assertions.Equal("source-" + full + "+" + Verdict.TwoHanded + ":" + scatter, Judge(full, false, Trio, Live(full, rest).Concat(new[] {
                new LiveFirearmAction(scatter, full, Verdict.TwoHanded) }).ToArray()), "claimed by two grants");
            Assertions.Equal("", Judge(full, false, Trio, Live(full, Trio).Concat(Live("another feature", stranger)).ToArray()), "unrelated abilities are left alone");
        }

        internal static void CartridgesThatFailedToRegisterCannotPass()
        {
            foreach (string proficiency in new[] { Verdict.Full, Verdict.OneHanded, Verdict.TwoHanded })
            {
                string[] base_ = Verdict.Expected(proficiency, false), all = Verdict.Expected(proficiency, true);
                string rolledBack = string.Join(",", Verdict.Problems(proficiency, true, false, new[] { base_ }, Live(proficiency, base_)));
                Assertions.True(rolledBack.StartsWith("cartridges-not-registered,", StringComparison.Ordinal) &&
                    rolledBack.Contains("live-0:" + Verdict.UseFlareCartridges), "original actions without the cartridges: " + rolledBack);
                Assertions.Equal("cartridges-not-registered", string.Join(",", Verdict.Problems(proficiency, true, false, new[] { all },
                    Live(proficiency, all))), "registration unresolved although the actions are there");
                Assertions.Equal(0, Verdict.Problems(proficiency, true, true, new[] { all }, Live(proficiency, all)).Length, "registered");
                Assertions.Equal(0, Verdict.Problems(proficiency, false, false, new[] { base_ }, Live(proficiency, base_)).Length,
                    "a profile stated to have no cartridges");
                Assertions.Equal("cartridges-unexpected", string.Join(",", Verdict.Problems(proficiency, false, true, new[] { base_ },
                    Live(proficiency, base_))), "cartridges in a profile stated to have none");
            }
        }

        internal static void AGrantIsOneComponent()
        {
            string full = Verdict.Full;
            string[] all = Verdict.Expected(full, true);
            LiveFirearmAction[] live = Live(full, all);
            Assertions.Equal(0, Verdict.Problems(full, true, true, new[] { all }, live).Length, "one component");
            Assertions.Equal("grant-components-2", string.Join(",", Verdict.Problems(full, true, true,
                new[] { all.Take(3).ToArray(), all.Skip(3).ToArray() }, live)), "the same actions split over two components");
            Assertions.Equal("grant-components-2", string.Join(",", Verdict.Problems(full, true, true,
                new[] { all, new string[0] }, live)), "an extra empty component");
            Assertions.True(Verdict.Problems(full, true, true, new string[0][], live).Contains("grant-components-0"), "no component");
        }

        internal static void SpecifiedIdsAreTheReleasedOnes()
        {
            JObject ledger = JObject.Parse(File.ReadAllText(Path.Combine("blueprints", "blueprints.json")));
            var released = ledger.Descendants().OfType<JObject>().Where(row => row["symbol"] != null && row["guid"] != null)
                .GroupBy(row => (string)row["symbol"]).ToDictionary(rows => rows.Key, rows => (string)rows.First()["guid"]);
            Assertions.Equal(released["KMG.Firearms.FirearmProficiency"], Verdict.Full, "full proficiency");
            Assertions.Equal(released["KMG.Firearms.OneHandedFirearmProficiency"], Verdict.OneHanded, "one-handed proficiency");
            Assertions.Equal(released["KMG.Firearms.TwoHandedFirearmProficiency"], Verdict.TwoHanded, "two-handed proficiency");
            Assertions.Equal(released["KMG.Test.ReloadAbility"], Verdict.ReloadFirearm, "Reload Firearm");
            Assertions.Equal(released["KMG.Firearms.ScatterShotAbility"], Verdict.ScatterShot, "Scatter Shot");
            Assertions.Equal(released["KMG.Ammunition.UsePaperCartridges"], Verdict.UsePaperCartridges, "Use Paper Cartridges");
            Assertions.Equal(released["KMG.GunChemist.UseFlareCartridges"], Verdict.UseFlareCartridges, "Use Flare Cartridges");
            Assertions.Equal(released["KMG.GunChemist.UseDragonsBreathCartridges"], Verdict.UseDragonsBreathCartridges, "Use Dragon's Breath Cartridges");
            Assertions.Equal(released["KMG.GunChemist.DragonsBreathCone"], Verdict.DragonsBreathCone, "Dragon's Breath");
        }
    }
}
