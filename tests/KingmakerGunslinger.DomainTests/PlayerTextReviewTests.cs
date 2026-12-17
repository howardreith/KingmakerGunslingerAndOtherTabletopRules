using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.BodyguardFeats;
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
