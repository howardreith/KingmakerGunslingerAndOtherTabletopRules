using System.Linq;
using KingmakerGunslinger.Spells.MagicCircle;

namespace KingmakerGunslinger.DomainTests
{
    // The startup guard that switches our Magic Circle off beside another mod's
    // Magic Circle. A player's installation lost every Magic Circle spell and
    // scroll because another mod registered two story abilities with the name;
    // these cases pin what counts as a competing player spell.
    internal static class MagicCircleForeignContentTests
    {
        private sealed class Entry { internal Entry Parent; internal Entry[] Variants; }
        private static readonly Entry Fireball = new Entry();

        // The second argument stands for every entry of the spell lists that players use.
        private static Entry[] Competing(Entry[] named, params Entry[] offeredToPlayers)
        { return MagicCircleForeignContent.Competing(named, offeredToPlayers, value => value.Variants); }

        internal static void NamedStoryAbilitiesDoNotCompete()
        {
            // The reported shape: two abilities named like a circle, entered on no spell list.
            var story = new Entry(); var prepared = new Entry();
            Assertions.True(Competing(new[] { story, prepared }, Fireball).Length == 0,
                "Abilities that only carry the name are not competing spells.");
            Assertions.True(Competing(new Entry[0], Fireball).Length == 0 && Competing(new[] { story }).Length == 0,
                "No named ability, or no player list, means nothing competes.");
        }

        internal static void CopiedParentLinkDoesNotCompete()
        {
            // A copy of a listed spell's variant keeps the donor's parent link, but the parent does not offer the copy.
            var listedParent = new Entry(); var nativeChild = new Entry { Parent = listedParent };
            listedParent.Variants = new[] { nativeChild };
            var copy = new Entry { Parent = listedParent };
            Assertions.True(Competing(new[] { copy }, listedParent, Fireball).Length == 0,
                "A parent link alone does not make a copy a choice of that parent.");
            // A variant parent that is itself on no list gives its children no standing either.
            var unlistedParent = new Entry(); var child = new Entry { Parent = unlistedParent };
            unlistedParent.Variants = new[] { child };
            Assertions.True(Competing(new[] { child }, Fireball).Length == 0,
                "A variant of an unlisted parent is not offered to players.");
        }

        internal static void SpellsOfferedToPlayersCompete()
        {
            // Any list that players use counts, whether or not it also carries our spells: the caller passes the
            // entries of every such list and nothing about ours.
            var listed = new Entry();
            Assertions.True(Competing(new[] { listed }, Fireball, listed).SequenceEqual(new[] { listed }),
                "A named spell entered on a player list competes.");
            // A grouped foreign spell: the list holds the parent, the named abilities are the variants it exposes.
            var parent = new Entry(); var evil = new Entry { Parent = parent }; var good = new Entry();
            parent.Variants = new[] { evil, good };
            Assertions.True(Competing(new[] { evil, good }, Fireball, parent).SequenceEqual(new[] { evil, good }),
                "Named variants compete through the listed entry that exposes them, with or without a parent link.");
            var story = new Entry();
            Assertions.True(Competing(new[] { story, listed }, listed).SequenceEqual(new[] { listed }),
                "Only the offered ability is reported; the story ability beside it is not.");
        }

        internal static void MissingInputsReportNothing()
        {
            var listed = new Entry();
            Assertions.True(MagicCircleForeignContent.Competing<Entry>(null, new[] { listed }, value => value.Variants).Length == 0 &&
                MagicCircleForeignContent.Competing(new[] { listed }, null, value => value.Variants).Length == 0 &&
                MagicCircleForeignContent.Competing(new[] { listed }, new[] { listed }, null).Length == 0,
                "Missing inputs report nothing.");
            Assertions.True(Competing(new Entry[] { null, listed }, null, listed).SequenceEqual(new[] { listed }),
                "Null entries are skipped.");
        }

        internal static void NameRuleIsUnchanged()
        {
            Assertions.True(MagicCircleForeignContent.NamedLikeCircle("KWR_A4Prepared_MagicCircleAgainstGood", "anything") &&
                MagicCircleForeignContent.NamedLikeCircle("KWR_VandianaMagicCircleSpell", "Magic Circle against Good") &&
                MagicCircleForeignContent.NamedLikeCircle("Other_Spell", "Magic Circle From Chaos") &&
                MagicCircleForeignContent.NamedLikeCircle(null, "magic_circle against evil"),
                "Blueprint or display names containing the circle's name are candidates.");
            Assertions.True(!MagicCircleForeignContent.NamedLikeCircle("KWR_VandianaMagicCircleSpell", "Warding Ring") &&
                !MagicCircleForeignContent.NamedLikeCircle("ProtectionFromEvil", "Protection from Evil") &&
                !MagicCircleForeignContent.NamedLikeCircle(null, null),
                "Other names are not candidates.");
        }
    }
}
