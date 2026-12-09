using System.Linq;
using KingmakerGunslinger.Spells.MagicCircle;

namespace KingmakerGunslinger.DomainTests
{
    // The startup guard that switches our Magic Circle off beside another mod's
    // Magic Circle. A player's installation lost every Magic Circle spell and
    // scroll because another mod registered two story abilities with the name;
    // these cases pin what counts as a competing spell.
    internal static class MagicCircleForeignContentTests
    {
        private sealed class Entry { internal Entry Parent; internal Entry[] Variants; }
        private static readonly Entry OurFamily = new Entry(), Fireball = new Entry();

        private static Entry[] Competing(Entry[] named, params Entry[] offeredBesideOurs)
        { return MagicCircleForeignContent.Competing(named, offeredBesideOurs, value => value.Parent, value => value.Variants); }

        internal static void NamedStoryAbilitiesDoNotCompete()
        {
            // The reported shape: two abilities named like a circle, entered on no class spell list.
            var story = new Entry(); var prepared = new Entry();
            Assertions.True(Competing(new[] { story, prepared }, OurFamily, Fireball).Length == 0,
                "Abilities that only carry the name are not competing spells.");
            // A variant parent that is itself on no list gives its children no standing either.
            var unlistedParent = new Entry(); var child = new Entry { Parent = unlistedParent };
            unlistedParent.Variants = new[] { child };
            Assertions.True(Competing(new[] { child }, OurFamily, Fireball).Length == 0,
                "A variant of an unlisted parent is not offered to players.");
            Assertions.True(Competing(new Entry[0], OurFamily).Length == 0 && Competing(new[] { story }).Length == 0,
                "No named ability, or no list carrying ours, means nothing competes.");
        }

        internal static void ClassListSpellsBesideOursCompete()
        {
            var listed = new Entry();
            Assertions.True(Competing(new[] { listed }, OurFamily, listed).SequenceEqual(new[] { listed }),
                "A named spell entered on a list that carries ours competes.");
            // A grouped foreign spell: the list holds the parent, the named abilities are its variants.
            var parent = new Entry(); var evil = new Entry { Parent = parent }; var good = new Entry();
            parent.Variants = new[] { evil, good };
            Assertions.True(Competing(new[] { evil }, OurFamily, parent).SequenceEqual(new[] { evil }),
                "A named variant competes through its listed parent.");
            Assertions.True(Competing(new[] { good }, OurFamily, parent).SequenceEqual(new[] { good }),
                "A named variant competes through the listed entry's variants even without a parent link.");
            var story = new Entry();
            Assertions.True(Competing(new[] { story, listed }, OurFamily, listed).SequenceEqual(new[] { listed }),
                "Only the offered ability is reported; the story ability beside it is not.");
        }

        internal static void ListsWithoutOursAreNotConsulted()
        {
            // The caller passes only the entries of lists that carry one of our grouped spells, so a named spell
            // on some other list is absent from them and cannot switch ours off.
            var elsewhere = new Entry();
            Assertions.True(Competing(new[] { elsewhere }, OurFamily, Fireball).Length == 0,
                "A named spell that shares no list with ours does not compete.");
            Assertions.True(MagicCircleForeignContent.Competing<Entry>(null, new[] { OurFamily }, value => value.Parent, value => value.Variants).Length == 0 &&
                MagicCircleForeignContent.Competing(new[] { elsewhere }, null, value => value.Parent, value => value.Variants).Length == 0 &&
                MagicCircleForeignContent.Competing(new[] { elsewhere }, new[] { elsewhere }, null, value => value.Variants).Length == 0 &&
                MagicCircleForeignContent.Competing(new[] { elsewhere }, new[] { elsewhere }, value => value.Parent, null).Length == 0,
                "Missing inputs report nothing.");
            Assertions.True(Competing(new Entry[] { null, elsewhere }, null, elsewhere).SequenceEqual(new[] { elsewhere }),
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
