using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Gunsmithing;
using KingmakerGunslinger.Misfires;
using KingmakerGunslinger.BodyguardFeats;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Diagnostics;
using KingmakerGunslinger.Firing;
using KingmakerGunslinger.RuntimeTesting;

namespace KingmakerGunslinger.DomainTests
{
    internal static class PlayerTextReviewTests
    {
        internal static void Requirements()
        {
            const string repair = "Use a Gunsmith’s Kit to repair a broken firearm. A wrecked firearm needs a full rest with a gunsmith and a kit.";
            Assertions.True(PlayerTextChecks.Repair(repair), "Read both remedies.");
            Assertions.True(PlayerTextChecks.Repair(repair.Replace("’", "'").ToUpperInvariant()), "Ignore case and apostrophe style.");
            Assertions.False(PlayerTextChecks.Repair(repair.Replace("full rest", "short rest")), "Require the full rest.");
            const string wizard = "1st-level specialist wizard or higher. Conjuration cannot be an opposition school.";
            Assertions.True(PlayerTextChecks.Acadamae(wizard), "Read both restrictions.");
            Assertions.False(PlayerTextChecks.Acadamae(wizard.Split('.')[0]), "Require the opposition restriction.");
            Assertions.False(PlayerTextChecks.Acadamae(wizard.Replace("specialist ", "")), "Require specialization.");
            Assertions.Equal("Equip a blunderbuss to use Scatter Shot.",
                FirearmUsePolicy.ScatterWarning("Equip exactly one marked firearm."), "Translate the wrong weapon.");
            foreach (string reason in new[] { "Load your blunderbuss first.", "The equipped Blunderbuss is Wrecked.",
                "Use the Dragon’s Breath action.", "A flare requires a single target." })
                Assertions.Equal(reason, FirearmUsePolicy.ScatterWarning(reason), "Keep the specific warning.");
        }

        internal static void BorrowedCards()
        {
            var pistol = FirearmDefinitions.CreateEarlyPistol();
            foreach (bool loaded in new[] { false, true })
            foreach (var physical in new[] { FirearmCondition.Normal, FirearmCondition.Broken })
            {
                var state = new FirearmState(FirearmState.CurrentSchemaVersion, loaded ? 1 : 0,
                    loaded ? FirearmStateTokenCatalog.DiagnosticLeadBall : null, physical);
                string header = FirearmConditionPresentation.Describe(physical, pistol);
                string inventory = FirearmConditionPresentation.DescribeQualities(pistol, state);
                Assertions.True(inventory.EndsWith("Base misfire on a natural 1", StringComparison.Ordinal) &&
                    !inventory.Contains(physical.ToString()), "Only the header names the physical condition.");
                Assertions.Equal(physical == FirearmCondition.Broken, header.Contains("Quick Clear"),
                    "Only physical damage calls for repair.");
                foreach (bool owner in new[] { true, false })
                {
                    var condition = BatteredFirearmUsePolicy.Evaluate(true, owner, physical, 0).EffectiveCondition;
                    int? risk = loaded && condition != FirearmCondition.Wrecked
                        ? (int?)EffectiveFirearmMisfireValuePolicy.Evaluate(pistol.MisfireValue, condition, false,
                            state.LoadedAmmunition, 0) : null;
                    string card = FirearmConditionPresentation.DescribeQualities(pistol, state, risk, condition);
                    Assertions.Equal(!owner && physical == FirearmCondition.Normal,
                        card.Contains("This firearm counts as Broken for this wielder."), "Explain a borrowed pistol.");
                    Assertions.Equal(!owner && physical == FirearmCondition.Broken,
                        card.Contains("This wielder cannot fire it."), "A physically broken borrowed pistol is unusable.");
                    Assertions.Equal(loaded && condition == FirearmCondition.Broken,
                        card.Contains("Misfire on a natural 1–5"), "The untrained penalty follows effective condition.");
                    Assertions.Equal(!risk.HasValue, card.Contains("Base misfire"), "Only usable loads have live risk.");
                    Assertions.False(card.Contains("Quick Clear"), "A change of wielder is not damage.");
                }
                Assertions.Equal(inventory, FirearmConditionPresentation.DescribeQualities(pistol, state),
                    "Stowing removes the wielder's penalty.");
                Assertions.True(state.Condition == physical && state.LoadedRounds == (loaded ? 1 : 0),
                    "Reading the card does not change the gun.");
            }
        }

        internal static void CartridgeCards()
        {
            var gun = FirearmDefinitions.CreateEarlyBlunderbuss();
            var load = new FirearmState(FirearmState.CurrentSchemaVersion, 1,
                ReloadAmmunitionProfileCatalog.DragonsBreathCartridge.LoadedAmmunition, FirearmCondition.Normal);
            foreach (FirearmCondition? held in new FirearmCondition?[] { FirearmCondition.Normal, null, FirearmCondition.Normal })
            {
                string card = FirearmConditionPresentation.DescribeQualities(gun, load, null, held);
                Assertions.True(card.Contains("Dragon’s Breath misfires on a natural 1 on either damage die.") &&
                    !card.Contains("1–2"), "The die rule belongs to the loaded cartridge even without a wielder.");
            }
            string empty = FirearmConditionPresentation.DescribeQualities(gun, FirearmState.CreateEmpty());
            Assertions.True(!empty.Contains("damage die") && empty.Contains("Base misfire on a natural 1–2"),
                "Unloading restores the ordinary definition.");
        }

        internal static void RepairAndTraining()
        {
            var wrecked = new FirearmState(FirearmState.CurrentSchemaVersion, 0, null, FirearmCondition.Wrecked);
            var decision = FirearmActionPolicy.Evaluate(FirearmActionKind.Repair,
                FirearmDefinitions.CreateEarlyPistol(), wrecked, true);
            Assertions.False(decision.IsAvailable, "Wrecked firearms require rest.");
            Assertions.Equal(PlayerTextChecks.WreckedRepair, decision.Reason, "Read the actual rejection.");
            foreach (string missing in new[] { "a gunsmith and ", " and a Gunsmith's Kit" })
                Assertions.False(decision.Reason.Replace(missing, "") == PlayerTextChecks.WreckedRepair,
                    "Both the gunsmith and kit must appear.");
            const string training = "Choose one type of firearm (pistol, musket or blunderbuss). " +
                "You can choose each type only once. You choose at levels 5, 9, 13 and 17. " +
                "Once you know all three types, the fourth choice grants no additional bonus. " +
                "A Mysterious Stranger chooses at levels 9, 13 and 17. Pistolero and Musket Master " +
                "replace it with Pistol Training or Musket Training at levels 5, 9, 13 and 17.";
            Assertions.True(PlayerTextChecks.GunTraining(training), "Read types, limits and schedules.");
            foreach (string missing in new[] { "musket or ", "only once", "no additional ", "9, ", "Pistol Training" })
                Assertions.False(PlayerTextChecks.GunTraining(training.Replace(missing, "")), "Reject incomplete Gun Training.");
        }

        internal static void AidAndCooldown()
        {
            foreach (string name in new[] { "Trace", "Trace" + new string('x', 200) })
            {
                var sink = new Sink();
                var service = new PlayerCombatLogPublicationService(sink);
                Assertions.True(service.Publish(BodyguardLogText.Attempt(name, "Ally", "Enemy", 1, 4, false, 0), null),
                    "A display name must not trigger the diagnostic filter.");
                string failure = sink.Entries.Single();
                Assertions.True(failure.StartsWith("Bodyguard: Trace", StringComparison.Ordinal) &&
                    failure.EndsWith("1 + 4 = 5 vs AC 10 - failed.", StringComparison.Ordinal), "Failed aid reaches the sink.");
                sink.Entries.Clear();
                Assertions.True(service.Publish(BodyguardLogText.Attempt(name, "Ally", "Enemy", 18, 4, true, 2), null),
                    "Publish ordinary successful aid.");
                Assertions.True(sink.Entries.Single().EndsWith("success (+2 AC).", StringComparison.Ordinal),
                    "A successful aid entry preserves the contribution.");
                sink.Entries.Clear();
                Assertions.True(service.Publish(BodyguardLogText.ImmediateUnavailable(name, "swift-cooldown-active"), null),
                    "Publish an unavailable immediate action.");
                string refusal = sink.Entries.Single();
                Assertions.True(refusal.StartsWith("In Harm’s Way — Trace", StringComparison.Ordinal) &&
                    refusal.EndsWith("must wait for a swift action.", StringComparison.Ordinal), "The swift cooldown is explicit.");
            }
        }

        internal static void Scrolls()
        {
            const string nine = "Scroll A · Caster level 9 · Spell level 5";
            const string thirteen = "Scroll B · Caster level 13 · Spell level 5";
            Assertions.True(PlayerTextChecks.ScrollVariants(nine, thirteen), "Read both rows.");
            Assertions.False(PlayerTextChecks.ScrollVariants(thirteen, nine), "Reject swapped buttons.");
            Assertions.False(PlayerTextChecks.ScrollVariants(nine, nine), "Reject duplicate rows.");
            Assertions.False(PlayerTextChecks.ScrollVariants(nine.Replace("9", "90"), thirteen), "Reject a partial number.");
            const string warning = "No one in the party can use the Scroll of Teleport. Nothing was spent.";
            Assertions.True(PlayerTextChecks.NoReader(warning), "Explain why a reader is missing.");
            Assertions.False(PlayerTextChecks.NoReader("Nothing was spent."), "A generic refund is insufficient.");
        }

        internal static void Circles()
        {
            const string ordinary = "+2 deflection bonus to AC and a +2 resistance bonus on saves. ";
            const string protection = "The circle blocks new charms, domination and similar control.";
            foreach (bool enabled in new[] { false, true })
            {
                string text = ordinary + (enabled ? protection : "The circle grants no immunity to mental control.");
                var descriptions = Enumerable.Repeat(text, 20).ToArray();
                Assertions.True(PlayerTextChecks.CircleDescriptions(descriptions, enabled), "Read all surfaces.");
                Assertions.False(PlayerTextChecks.CircleDescriptions(descriptions.Take(19), enabled), "Require twenty surfaces.");
                foreach (string broken in new[] { text.Replace("+2 resistance", "+1 resistance"),
                    text.Replace("+2 deflection", "+1 deflection"), enabled ? ordinary : text + protection })
                {
                    descriptions[19] = broken;
                    Assertions.False(PlayerTextChecks.CircleDescriptions(descriptions, enabled), "Reject one bad surface.");
                }
            }
        }

        private sealed class Sink : IPlayerCombatLogSink
        {
            internal readonly List<string> Entries = new List<string>();
            public void Add(string message) { Entries.Add(message); }
        }

        internal static void Interceptions()
        {
            foreach (bool debt in new[] { false, true })
            foreach (string suffix in new[] { "", new string('x', 180) })
            {
                var sink = new Sink();
                var service = new PlayerCombatLogPublicationService(sink);
                var line = BodyguardLogText.Interception("Sir Aldebrand Ironshield" + suffix,
                    "Merriwether Brightwood" + suffix, "Greater Earth Elemental" + suffix, debt);
                Assertions.True(service.Publish(line, null), "Accept the typed line.");
                string message = sink.Entries.Single();
                Assertions.True(message.Length <= 160 && message.StartsWith("In Harm’s Way — Sir A") &&
                    message.Contains("Great") && message.Contains("attack on Merri"), "One entry keeps the roles.");
                Assertions.Equal(debt, message.Contains("next swift action"), "Only a debt consumes the next swift action.");
                if (suffix.Length == 0)
                    Assertions.Equal("In Harm’s Way — Sir Aldebrand Ironshield " +
                        (debt ? "spends their next swift action to intercept" : "intercepts") +
                        " Greater Earth Elemental’s attack on Merriwether Brightwood.", message, "Names fit without repetition.");
            }
        }
    }
}
