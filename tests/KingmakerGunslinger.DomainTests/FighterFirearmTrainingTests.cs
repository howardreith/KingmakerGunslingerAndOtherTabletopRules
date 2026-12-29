using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingmakerGunslinger.BodyguardFeats;
using KingmakerGunslinger.Feats;
using KingmakerGunslinger.Firearms;
using Newtonsoft.Json.Linq;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>Weapon Training (Firearms): which weapons it covers, the one rank, and publication in both selections.</summary>
    internal static class FighterFirearmTrainingTests
    {
        internal static void OnlyShotsFromSupportedFirearms()
        {
            foreach (FirearmKind kind in Enum.GetValues(typeof(FirearmKind)))
            {
                bool supported = kind == FirearmKind.Pistol || kind == FirearmKind.Musket || kind == FirearmKind.Blunderbuss;
                Assertions.Equal(supported, FirearmWeaponGroupPolicy.Covers(true, false, kind, true, false), kind + " fired");
                Assertions.False(FirearmWeaponGroupPolicy.Covers(false, false, kind, true, false), kind + " without its exact marker");
                Assertions.False(FirearmWeaponGroupPolicy.Covers(true, true, kind, true, false), kind + " of the development Test Musket");
                Assertions.False(FirearmWeaponGroupPolicy.Covers(true, false, kind, false, false), kind + " that is no ranged weapon");
                Assertions.False(FirearmWeaponGroupPolicy.Covers(true, false, kind, true, true), kind + " swung as a club");
            }
        }

        internal static void EachWeaponHasItsOwnRank()
        {
            // A crossbow, a nodachi or any other weapon keeps what the game and other mods found.
            foreach (int found in new[] { 0, 1, 4, 6 })
                Assertions.Equal(found, FirearmWeaponGroupPolicy.Rank(false, false, found, 3, 2), "another weapon");
            // Unequal ranks, so taking the wrong group's rank cannot pass.
            Assertions.Equal(3, FirearmWeaponGroupPolicy.Rank(true, true, 0, 3, 0), "a rank the game does not find");
            Assertions.Equal(1, FirearmWeaponGroupPolicy.Rank(true, true, 5, 1, 0), "a crossbow rank found through the category");
            Assertions.Equal(0, FirearmWeaponGroupPolicy.Rank(true, true, 5, 0, 0), "crossbow training alone");
            Assertions.Equal(2, FirearmWeaponGroupPolicy.Rank(true, false, 5, 3, 2), "a club keeps two-handed training only");
            Assertions.Equal(0, FirearmWeaponGroupPolicy.Rank(true, false, 5, 3, 0), "a club without it, or the Test Musket, has none");
            Assertions.Equal(0, FirearmWeaponGroupPolicy.Rank(true, false, 0, 3, 2), "nothing is added to a club");
            // Asking twice, as two patches do, changes nothing.
            foreach (bool covered in new[] { true, false })
            {
                int once = FirearmWeaponGroupPolicy.Rank(true, covered, 5, 3, 2);
                Assertions.Equal(once, FirearmWeaponGroupPolicy.Rank(true, covered, once, 3, 2), "the second answer");
            }
        }

        private sealed class Choice { internal string Id; }

        private static void Publish(Choice[][] lists, Choice addition, Action<int> beforeWrite)
        {
            BodyguardFeatPublicationTransaction<Choice>.Publish(new[] {
                new BodyguardPublicationSurface<Choice>("new", () => lists[0], value => lists[0] = value),
                new BodyguardPublicationSurface<Choice>("advance", () => lists[1], value => lists[1] = value) },
                new[] { addition }, value => value.Id, value => value.Id, beforeWrite);
        }

        internal static void PublicationIsBothOrNeither()
        {
            Choice axes = new Choice { Id = "axes" }, bows = new Choice { Id = "bows" }, other = new Choice { Id = "advanced" },
                own = new Choice { Id = "own" };
            Choice[] first = { other, axes, bows }, second = { axes, bows };
            var lists = new[] { first, second };
            foreach (int failure in new[] { 0, 1 })
            {
                bool threw = false;
                try { Publish(lists, own, index => { if (index == failure) throw new InvalidOperationException("fault"); }); }
                catch (InvalidOperationException) { threw = true; }
                Assertions.True(threw && ReferenceEquals(lists[0], first) && ReferenceEquals(lists[1], second), "a failure at list " + failure);
            }
            Publish(lists, own, null);
            Assertions.True(lists[0].SequenceEqual(new[] { other, axes, bows, own }) && lists[1].SequenceEqual(new[] { axes, bows, own }),
                "added once after the existing choices");
            Publish(lists, own, null);
            Assertions.Equal(1, lists[0].Count(value => value.Id == "own"), "a repeated publication");
            Assertions.Equal(1, lists[1].Count(value => value.Id == "own"), "a repeated publication");
            Choice[] before = lists[0];
            bool refused = false;
            try { Publish(lists, new Choice { Id = "own" }, null); } catch (InvalidOperationException) { refused = true; }
            Assertions.True(refused && ReferenceEquals(lists[0], before), "another object under the same identity is refused");
        }

        /// <summary>
        /// The game's own two rules: a new group must be one the character lacks, a raised one must be one the character has.
        /// With the module off a Fighter whose only group is Firearms must still be able to raise it, before any new group.
        /// </summary>
        internal static void ModuleOffKeepsTheAdvance()
        {
            Choice own = new Choice { Id = "own" }, axes = new Choice { Id = "axes" };
            foreach (bool moduleOn in new[] { true, false })
            {
                var lists = new Dictionary<string, Choice[]> { ["new"] = new[] { axes }, ["raise"] = new[] { axes } };
                BodyguardFeatPublicationTransaction<Choice>.Publish(FirearmWeaponGroupPolicy.Selections(moduleOn, "new", "raise").Select(name =>
                    new BodyguardPublicationSurface<Choice>(name, () => lists[name], value => lists[name] = value)).ToArray(),
                    new[] { own }, value => value.Id, value => value.Id, null);
                Func<string, Choice[], string> open = (name, has) => string.Join(",", lists[name].Where(value => has.Contains(value) == (name == "raise")).Select(value => value.Id));
                Assertions.Equal("own", open("raise", new[] { own }), "raising the only group, module on: " + moduleOn);
                Assertions.Equal("axes", open("raise", new[] { axes }), "an untrained character raises only what they have, module on: " + moduleOn);
                Assertions.Equal(moduleOn ? "axes,own" : "axes", open("new", new Choice[0]), "a new choice, module on: " + moduleOn);
            }
        }

        internal static void IdentityIsPermanent()
        {
            JObject[] rows = JObject.Parse(File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "blueprints", "blueprints.json")))
                ["entries"].Children<JObject>().ToArray();
            JObject own = rows.Single(row => (string)row["symbol"] == "KMG.Feats.FighterWeaponTrainingFirearms");
            Assertions.Equal("f47b94d0eb924f21a4c536e584739edf", (string)own["guid"], "the released identity");
            Assertions.Equal("active", (string)own["status"], "status");
        }
    }
}
