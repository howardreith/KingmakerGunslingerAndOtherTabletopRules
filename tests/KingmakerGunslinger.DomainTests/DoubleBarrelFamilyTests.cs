using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingmakerGunslinger.Audio;
using KingmakerGunslinger.Classes;
using KingmakerGunslinger.Feats;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>GS04: the two double-barreled firearms as distinct kinds in every rule, and the veteran's lost Gun Training pick.</summary>
    internal static class DoubleBarrelFamilyTests
    {
        private const FirearmKind Pistol = FirearmKind.DoubleBarreledPistol, Musket = FirearmKind.DoubleBarreledMusket;

        internal static void StatsMatchTheTable()
        {
            ProductionFirearmWeaponSpec pistol = DoubleBarreledCatalog.Spec(Pistol), musket = DoubleBarreledCatalog.Spec(Musket);
            Assertions.Equal("1d8 x4 1h 1750 5 20 2 5 2", Line(pistol), "double-barreled pistol");
            Assertions.Equal("1d12 x4 2h 2500 11 40 3 5 2", Line(musket), "double-barreled musket");
            Assertions.Equal(Line(ProductionFirearmCatalog.CreatePistol()).Split(' ')[0], "1d8", "The pistol keeps its damage.");
        }

        private static string Line(ProductionFirearmWeaponSpec spec)
        {
            return string.Join(" ", new[] { spec.DamageDiceCount + "d" + spec.DamageDieSides, "x" + spec.CriticalMultiplier, spec.IsTwoHanded ? "2h" : "1h",
                spec.CostGold.ToString(), spec.WeightPounds.ToString("0"), spec.Definition.RangeIncrementFeet.ToString(), spec.Definition.MisfireValue.ToString(),
                spec.Definition.MisfireBurstRadiusFeet.ToString(), spec.Definition.Capacity.ToString() });
        }

        internal static void EveryListNamesItsKinds()
        {
            Assertions.True(EarlyFirearmFamily.Playable.SequenceEqual(new[] { FirearmKind.Pistol, FirearmKind.Musket, FirearmKind.Blunderbuss, Pistol, Musket }), "Five playable kinds.");
            Assertions.True(OfficialFirearmSupport.Kinds.Length == 3 && OfficialFirearmSupport.RecognizedKinds.Length == 5 &&
                !OfficialFirearmSupport.RecognizedKinds.Any(EarlyFirearmFamily.IsDoubleBarreled), "The released lists, which hold positions, must not grow.");
            foreach (FirearmKind kind in Enum.GetValues(typeof(FirearmKind)))
            {
                bool playable = EarlyFirearmFamily.Playable.Contains(kind);
                string letter;
                Assertions.Equal(playable, EarlyFirearmFamily.IsPlayable(kind), "playable: " + kind);
                Assertions.Equal(playable, FirearmNativeMonogramPolicy.TryLetter(kind, true, false, out letter), "monogram: " + kind);
                Assertions.Equal(playable, FirearmWeaponGroupPolicy.Covers(true, false, kind, true, false), "Fighter group: " + kind);
                if (kind == FirearmKind.Unknown) continue;
                Assertions.True(GunTrainingPolicy.IsRecognizedKind(kind) && FirearmSoundEventCatalog.TryResolve(kind, out letter), "known kind: " + kind);
            }
            Assertions.True(!FirearmWeaponGroupPolicy.Covers(true, false, Pistol, false, true), "A firearm swung as a club is no firearm attack.");
            Assertions.True(FirearmHandednessPolicy.Matches(Pistol, FirearmHandedness.OneHanded) && FirearmHandednessPolicy.Matches(Musket, FirearmHandedness.TwoHanded), "hands");
            Assertions.Equal("double-barreled pistols", EarlyFirearmFamily.Plural(Pistol), "plural");
            Assertions.Equal("blunderbusses", EarlyFirearmFamily.Plural(FirearmKind.Blunderbuss), "plural");
            string[] symbols = DoubleBarreledCatalog.Kinds.SelectMany(kind => new[] { DoubleBarreledCatalog.WeaponTypeSymbol(kind), DoubleBarreledCatalog.ItemSymbol(kind),
                DoubleBarreledCatalog.TrainingSymbol(kind), DoubleBarreledCatalog.FocusSymbol(kind), DoubleBarreledCatalog.RapidReloadSymbol(kind), GunTrainingMakeUpPolicy.ChoiceSymbol(kind) })
                .Concat(new[] { GunTrainingMakeUpPolicy.Symbol }).ToArray();
            string manifest = File.ReadAllText(Path.Combine("blueprints", "blueprints.json"));
            foreach (string symbol in symbols) Assertions.True(manifest.Contains("\"symbol\": \"" + symbol + "\""), "The ledger misses " + symbol);
        }

        internal static void OptionalListsGetBothKinds()
        {
            string manifest = File.ReadAllText(Path.Combine("blueprints", "blueprints.json"));
            var leaves = FavoredClass.FavoredClassLeafCatalog.DoubleBarreledLeaves();
            Assertions.True(leaves.Count == 4 && leaves.Select(leaf => leaf.TargetKey).Distinct().SequenceEqual(DoubleBarreledCatalog.Kinds.Select(kind => kind.ToString())),
                "One partial and one full counter for each double-barreled firearm, under the name that the misfire rule looks up.");
            Assertions.True(!FavoredClass.FavoredClassLeafCatalog.TargetKeys(FavoredClass.FavoredClassCatalog.EffectMisfire).Any(key => key.StartsWith("Double")),
                "The released counters, whose identities are one exact block, must not grow.");
            foreach (var leaf in leaves)
            {
                Assertions.True(manifest.Contains("\"symbol\": \"" + leaf.Symbol + "\""), "The ledger misses " + leaf.Symbol);
                Assertions.True(leaf.Name.Contains("Misfire: Double-Barreled") && leaf.Description.Contains("misfire value of double-barreled") &&
                    leaf.Description.Contains("Each firearm type keeps its own separate count."), "The text names its own firearm: " + leaf.Symbol);
            }
            foreach (FirearmKind kind in DoubleBarreledCatalog.Kinds)
                Assertions.True(manifest.Contains("\"symbol\": \"KMG.DoubleBarreled.MartialPerformance." + kind + "\""), "The ledger misses Martial Performance for " + kind);
        }

        internal static void TrainingIsExactOrByHand()
        {
            Assertions.Equal(4, GunTrainingPolicy.DamageBonus(Pistol, Pistol, 4), "exact training");
            Assertions.Equal(0, GunTrainingPolicy.DamageBonus(FirearmKind.Pistol, Pistol, 4), "Training with the pistol does not cover the double-barreled pistol.");
            Assertions.Equal(0, GunTrainingPolicy.DamageBonus(Pistol, FirearmKind.Pistol, 4), "Nor the other way round.");
            Assertions.Equal(6, FirearmTrainingPolicy.Evaluate(Pistol, 4, true, 3, 0).DamageBonus, "Only the better of exact and ranked training counts.");
            Assertions.Equal(5, FirearmTrainingPolicy.Evaluate(Musket, 4, false, 0, 2).DamageBonus, "Musket Training covers every two-handed firearm.");
            Assertions.True(!FirearmTrainingPolicy.Evaluate(Musket, 4, false, 4, 0).Eligible, "Pistol Training covers no two-handed firearm.");
            foreach (string required in new[] { "double-barreled pistol or double-barreled musket", "each type only once", "increases by 2 instead of 4",
                "levels 5, 9, 13 and 17", "A Mysterious Stranger chooses at levels 9, 13 and 17",
                "Pistolero and Musket Master replace it with Pistol Training or Musket Training at levels 5, 9, 13 and 17." })
                Assertions.True(DoubleBarreledCatalog.TrainingText.Contains(required), "The Gun Training description must state: " + required);
            Assertions.True(!DoubleBarreledCatalog.TrainingText.Contains("no additional bonus"), "With five types no choice is wasted.");
        }

        internal static void OnlyAnExhaustedPickIsMadeUp()
        {
            int[] all = { 5, 9, 13, 17 }, stranger = { 9, 13, 17 };
            FirearmKind[] old = { FirearmKind.Pistol, FirearmKind.Musket, FirearmKind.Blunderbuss };
            Assertions.Equal((int?)17, Lost(17, all, Picks(old), old), "A level 17 veteran lost the fourth pick.");
            Assertions.Equal((int?)17, Lost(20, all, Picks(old.Reverse().ToArray()), old), "A level 20 veteran lost it as well, in any order.");
            foreach (FirearmKind added in new[] { Pistol, Musket })
            {
                FirearmKind[] full = old.Concat(new[] { added }).ToArray();
                Assertions.Equal(null, Lost(20, all, Picks(full), full), "A character with four picks gets no fifth.");
            }
            Assertions.Equal(null, Lost(16, all, Picks(old), old), "Nothing is lost before level 17.");
            Assertions.Equal(null, Lost(20, stranger, Picks(stranger, old), old), "A Mysterious Stranger used all three picks.");
            Assertions.Equal(null, Lost(20, new int[0], Picks(new FirearmKind[0]), new FirearmKind[0]), "Pistolero and Musket Master have no such pick.");
            Assertions.Equal(null, Lost(20, all, Picks(old.Take(2).ToArray()), old.Take(2)), "A pick that was still possible is not exhaustion.");
            var legacy = new[] { FirearmKind.Pistol, FirearmKind.Musket, FirearmKind.Rifle };
            Assertions.Equal(null, Lost(20, all, Picks(legacy), legacy), "The fourth pick still had a type to offer.");
            // Records that do not add up.
            Assertions.Equal(null, Lost(20, all, Picks(old), old.Take(2)), "A recorded pick the character does not have.");
            Assertions.Equal(null, Lost(20, all, Picks(old), old.Concat(new[] { Pistol })), "Training no pick explains.");
            Assertions.Equal(null, Lost(20, all, Picks(old).Concat(new[] { new KeyValuePair<int, FirearmKind?>(17, null) }), old), "An unknown pick.");
            Assertions.Equal(null, Lost(20, all, Picks(new[] { 5, 9, 11 }, old), old), "A pick at a level that offers none.");
            Assertions.Equal(null, Lost(20, all, Picks(new[] { 9, 13, 17 }, old), old), "The missing pick is not the last one.");
        }

        private static int? Lost(int level, int[] offered, IEnumerable<KeyValuePair<int, FirearmKind?>> picks, IEnumerable<FirearmKind> trained)
        {
            return GunTrainingMakeUpPolicy.LostLevel(level, offered, picks, trained);
        }

        private static IEnumerable<KeyValuePair<int, FirearmKind?>> Picks(FirearmKind[] kinds) { return Picks(new[] { 5, 9, 13, 17 }, kinds); }

        private static IEnumerable<KeyValuePair<int, FirearmKind?>> Picks(int[] levels, FirearmKind[] kinds)
        {
            return kinds.Select((kind, index) => new KeyValuePair<int, FirearmKind?>(levels[index], kind));
        }
    }
}
