using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using KingmakerGunslinger.Deeds;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Rules;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// Signature Deed lowers one chosen deed's price by 1, once per round, after True Grit. Level-up, the state for the round, saves
    /// and the payments themselves are native behaviour and are observed in the game.
    /// </summary>
    internal static class SignatureDeedTests
    {
        private static TrueGritDecision Price(int ordinary, int grit, bool trueGrit, bool ready)
        {
            return SignatureDeedPolicy.Apply(new TrueGritService().Evaluate(new TrueGritRequest(grit, ordinary, trueGrit, false)), grit, ready);
        }

        private static void Expect(string name, TrueGritDecision price, bool available, int cost, bool signature)
        {
            Assertions.Equal(available, price.Available, name + ": available.");
            Assertions.Equal(cost, price.EffectiveCost, name + ": grit.");
            Assertions.Equal(signature, price.SignatureApplied, name + ": uses the feat.");
        }

        /// <summary>GS08-B.</summary>
        internal static void CatalogHoldsThePaidDeeds()
        {
            SignatureDeedChoice[] choices = SignatureDeedCatalog.Choices;
            Assertions.Equal(14, choices.Length, "Choices.");
            Assertions.Equal(choices.Length, choices.Select(choice => choice.Key).Distinct(StringComparer.Ordinal).Count(), "Keys.");
            TrueGritDeed[] covered = choices.SelectMany(choice => choice.Deeds).ToArray();
            Assertions.Equal(covered.Length, covered.Distinct().Count(), "No deed is in two choices.");
            TrueGritDeed[] free = { TrueGritDeed.GunslingerInitiative, TrueGritDeed.StopBleeding, TrueGritDeed.StartlingShot,
                TrueGritDeed.LightningReload, TrueGritDeed.Evasive, TrueGritDeed.SteadyAim, TrueGritDeed.FastMusket };
            foreach (TrueGritDeed deed in Enum.GetValues(typeof(TrueGritDeed)))
                Assertions.Equal(!free.Contains(deed), SignatureDeedCatalog.IndexOf(deed) >= 0, deed + ": has a price to lower.");
            int targeting = SignatureDeedCatalog.IndexOf(TrueGritDeed.TargetingArms);
            Assertions.True(new[] { TrueGritDeed.TargetingHead, TrueGritDeed.TargetingTorso, TrueGritDeed.TargetingLegs }
                .All(deed => SignatureDeedCatalog.IndexOf(deed) == targeting), "Targeting is one choice.");
            Assertions.False(choices.Any(choice => choice.DisplayName.Contains("Luck") || choice.DisplayName.Contains("Clipping") ||
                choice.DisplayName.Contains("Up Close")), "Fixed prices stay out.");
            // Quick Clear: the paid option gets cheaper, the free one does not use the feat.
            Expect("Quick Clear, move", Price(1, 1, false, true), true, 0, true);
            Expect("Quick Clear, standard", SignatureDeedPolicy.Apply(new TrueGritService().Evaluate(new TrueGritRequest(1, 0, false, true)), 1, true),
                true, 0, false);
        }

        /// <summary>GS08-C.</summary>
        internal static void OnePointBuysTwoUses()
        {
            TrueGritDecision first = Price(1, 1, false, true);
            Expect("First use", first, true, 0, true);
            Assertions.True(first.RequiresPositiveGrit, "A use lowered to 0 still asks for 1 grit.");
            Expect("Second use", Price(1, 1, false, false), true, 1, false);
            Expect("Third use, empty", Price(1, 0, false, true), false, 1, false);
            Expect("Bleeding Wound, 2 grit", Price(2, 2, false, true), true, 1, true);
            Expect("Bleeding Wound, 1 grit", Price(2, 1, false, true), true, 1, true);
            Expect("Bleeding Wound, 1 grit, used", Price(2, 1, false, false), false, 2, false);
            Expect("Too dear even so", Price(3, 1, false, true), false, 2, true);
            Assertions.Equal("Jo: Signature Deed, Bleeding Wound costs 1 grit instead of 2.",
                SignatureDeedPolicy.LogLine("Jo", "Bleeding Wound", Price(2, 2, false, true)), "Combat log.");
        }

        internal static void TrueGritFirst()
        {
            Expect("True Grit made it free", Price(1, 3, true, true), true, 0, false);
            Expect("Both", Price(2, 3, true, true), true, 0, true);
            Expect("Both, used", Price(2, 3, true, false), true, 1, false);
            Expect("Both, empty", Price(2, 0, true, true), false, 1, false);
        }

        /// <summary>Cheat Death's ordinary price is every point held. Each discount leaves one of them.</summary>
        internal static void CheatDeathLeavesOne()
        {
            foreach (int grit in new[] { 1, 2, 5 })
            {
                Expect("Neither, " + grit, Price(grit, grit, false, false), true, grit, false);
                Expect("Signature, " + grit, Price(grit, grit, false, true), true, grit - 1, true);
                Expect("True Grit, " + grit, Price(grit, grit, true, false), true, grit - 1, false);
                Expect("Both, " + grit, Price(grit, grit, true, true), true, Math.Max(0, grit - 2), grit > 1);
            }
        }

        /// <summary>GS08-D.</summary>
        internal static void DeadeyeAtFiftyFeet()
        {
            FirearmRangeBand far = FirearmRangeBandPolicy.Measure(FirearmDefinitions.CreateEarlyPistol(), 0, 1d + 50d * 0.3048d, 0.5d, 0.5d);
            Expect("Neither", DeadeyeCostPolicy.Quote(far, 2, false, false).Cost, true, 2, false);
            Expect("True Grit", DeadeyeCostPolicy.Quote(far, 2, true, false).Cost, true, 1, false);
            Expect("Signature Deed", DeadeyeCostPolicy.Quote(far, 2, false, true).Cost, true, 1, true);
            Expect("Both", DeadeyeCostPolicy.Quote(far, 1, true, true).Cost, true, 0, true);
            DeadeyeShotQuote empty = DeadeyeCostPolicy.Quote(far, 0, true, true);
            Assertions.False(empty.Affordable, "Both, without grit.");
            FirearmRangeBand near = FirearmRangeBandPolicy.Measure(FirearmDefinitions.CreateEarlyPistol(), 0, 1d + 10d * 0.3048d, 0.5d, 0.5d);
            Expect("First increment", DeadeyeCostPolicy.Quote(near, 3, false, true).Cost, true, 0, false);
        }

        /// <summary>GS08-A, the one-time rule.</summary>
        internal static void TakenOnce()
        {
            Assertions.True(SignatureDeedPolicy.MayTake(false, false), "The first time.");
            Assertions.False(SignatureDeedPolicy.MayTake(true, false), "A second time.");
            Assertions.False(SignatureDeedPolicy.MayTake(false, true), "Twice in one visit.");
            Assertions.Equal(11, SignatureDeedPolicy.RequiredGunslingerLevel, "Gunslinger levels.");
        }

        internal static void RoundEndsAtOwnTurn()
        {
            Assertions.True(SignatureDeedPolicy.TurnStartEndsUse(true, true), "Own turn.");
            Assertions.False(SignatureDeedPolicy.TurnStartEndsUse(true, false), "Another actor's turn.");
            Assertions.False(SignatureDeedPolicy.TurnStartEndsUse(false, true), "Real time runs on six seconds.");
        }

        /// <summary>Each deed that True Grit or Signature Deed can lower is paid through GritPayment, so a use can't miss the feat.</summary>
        internal static void EveryPaymentUsesTheOnePrice()
        {
            string root = FindSource();
            string[] fixedPrice = { "MysteriousStrangerMechanics.cs", "UpCloseAndDeadlyDelivery.cs", "SlingersLuckSavingThrowReroll.cs",
                "SlingersLuckSkillCheckReroll.cs", "GritPayment.cs" };
            var paid = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach (string path in new[] { "Deeds", "Archetypes" }.SelectMany(folder => Directory.GetFiles(Path.Combine(root, folder), "*.cs")))
            {
                string source = File.ReadAllText(path);
                if (!fixedPrice.Contains(Path.GetFileName(path)))
                    Assertions.False(source.Contains("Resources.Spend("), Path.GetFileName(path) + " pays grit past the one price.");
                foreach (Match match in Regex.Matches(source, @"GritPayment\.Pay\([^;]*?TrueGritDeed\.(\w+)", RegexOptions.Singleline))
                    paid.Add(match.Groups[1].Value);
            }
            string missing = string.Join(",", SignatureDeedCatalog.Choices.SelectMany(choice => choice.Deeds).Select(deed => deed.ToString())
                .Where(deed => !paid.Contains(deed)).ToArray());
            Assertions.Equal(string.Empty, missing, "Deeds that are never paid through GritPayment.");
            Assertions.Equal(SignatureDeedCatalog.Choices.Sum(choice => choice.Deeds.Length), paid.Count, "No other deed is paid there.");
        }

        private static string FindSource()
        {
            for (DirectoryInfo folder = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); folder != null; folder = folder.Parent)
            {
                string path = Path.Combine(folder.FullName, "src", "KingmakerGunslinger");
                if (Directory.Exists(path)) return path;
            }
            throw new DirectoryNotFoundException("src/KingmakerGunslinger");
        }
    }
}
