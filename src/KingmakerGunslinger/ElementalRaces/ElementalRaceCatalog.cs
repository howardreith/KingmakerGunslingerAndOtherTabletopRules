using System;
using System.Collections.Generic;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums.Damage;

namespace KingmakerGunslinger.ElementalRaces
{
    internal static class ElementalRaceCatalog
    {
        internal const int RaceCount = 4;

        internal static IReadOnlyList<ElementalRaceDefinition> Ordered()
        {
            var result = new[]
            {
                new ElementalRaceDefinition(ElementalRaceKind.Ifrit, "Ifrit",
                    "The fire of the elemental planes runs in an ifrit’s veins. Quick to act and quick to anger, ifrits often charm their way out of trouble.\n\nIfrits have Keen Senses and fire resistance 5. The General Ifrit heritage grants +2 Dexterity, +2 Charisma, −2 Wisdom, +1 to the save DC of fire spells cast from your spellbook and Burning Hands once per rest.",
                    ElementalRaceIdentityCatalog.IfritRace,
                    ElementalRaceIdentityCatalog.IfritResistance,
                    ElementalRaceIdentityCatalog.IfritAffinity,
                    ElementalRaceIdentityCatalog.IfritSlaFeature,
                    ElementalRaceIdentityCatalog.IfritSlaResource,
                    ElementalRaceIdentityCatalog.IfritSlaAbility,
                    "Burning Hands", "Once per rest, send flames from your fingertips in a 15-foot cone. Creatures in the cone take 1d4 fire damage per character level, up to 5d4. A Reflex save halves the damage (DC 11 + your Charisma modifier).",
                    ElementalRaceIdentityCatalog.BurningHandsGuid, 1,
                    DamageEnergyType.Fire, SpellDescriptor.Fire, false,
                    new ElementalStatAdjustment(StatType.Dexterity, 2),
                    new ElementalStatAdjustment(StatType.Charisma, 2),
                    new ElementalStatAdjustment(StatType.Wisdom, -2)),
                new ElementalRaceDefinition(ElementalRaceKind.Oread, "Oread",
                    "Oreads bear the marks of the Plane of Earth in skin like polished stone or eyes that gleam like gemstones.\n\nOreads have Keen Senses and acid resistance 5. Their speed is 20 feet, even in heavy armor or under a heavy load. The General Oread heritage grants +2 Strength, +2 Wisdom, −2 Charisma, +1 to the save DC of acid spells cast from your spellbook and Stone Fist once per rest.",
                    ElementalRaceIdentityCatalog.OreadRace,
                    ElementalRaceIdentityCatalog.OreadResistance,
                    ElementalRaceIdentityCatalog.OreadAffinity,
                    ElementalRaceIdentityCatalog.OreadSlaFeature,
                    ElementalRaceIdentityCatalog.OreadSlaResource,
                    ElementalRaceIdentityCatalog.OreadSlaAbility,
                    "Stone Fist", "Once per rest, turn your hands to stone for 1 minute per character level. Your unarmed strikes deal 1d6 bludgeoning damage (1d4 if Small) and do not provoke attacks of opportunity.",
                    ElementalRaceIdentityCatalog.StoneFistGuid, 1,
                    DamageEnergyType.Acid, SpellDescriptor.Acid, true,
                    new ElementalStatAdjustment(StatType.Strength, 2),
                    new ElementalStatAdjustment(StatType.Wisdom, 2),
                    new ElementalStatAdjustment(StatType.Charisma, -2)),
                new ElementalRaceDefinition(ElementalRaceKind.Sylph, "Sylph",
                    "A faint breeze sometimes follows a sylph even in a sealed room, a sign of their kinship with the Plane of Air.\n\nSylphs have Keen Senses and electricity resistance 5. The General Sylph heritage grants +2 Dexterity, +2 Intelligence, −2 Constitution, +1 to the save DC of electricity spells cast from your spellbook and Feather Step once per rest.",
                    ElementalRaceIdentityCatalog.SylphRace,
                    ElementalRaceIdentityCatalog.SylphResistance,
                    ElementalRaceIdentityCatalog.SylphAffinity,
                    ElementalRaceIdentityCatalog.SylphSlaFeature,
                    ElementalRaceIdentityCatalog.SylphSlaResource,
                    ElementalRaceIdentityCatalog.SylphSlaAbility,
                    "Feather Step", "Once per rest, let one friendly creature move through difficult terrain without slowing down for 10 minutes per character level.",
                    ElementalRaceIdentityCatalog.FeatherStepGuid, 1,
                    DamageEnergyType.Electricity,
                    SpellDescriptor.Electricity, false,
                    new ElementalStatAdjustment(StatType.Dexterity, 2),
                    new ElementalStatAdjustment(StatType.Intelligence, 2),
                    new ElementalStatAdjustment(StatType.Constitution, -2)),
                new ElementalRaceDefinition(ElementalRaceKind.Undine, "Undine",
                    "The colors of rivers and seas shimmer in an undine’s skin, a legacy of the Plane of Water.\n\nUndines have Keen Senses and cold resistance 5. The General Undine heritage grants +2 Dexterity, +2 Wisdom, −2 Strength, +1 to the save DC of cold spells cast from your spellbook and Hydraulic Push once per rest.",
                    ElementalRaceIdentityCatalog.UndineRace,
                    ElementalRaceIdentityCatalog.UndineResistance,
                    ElementalRaceIdentityCatalog.UndineAffinity,
                    ElementalRaceIdentityCatalog.UndineSlaFeature,
                    ElementalRaceIdentityCatalog.UndineSlaResource,
                    ElementalRaceIdentityCatalog.UndineSlaAbility,
                    "Hydraulic Push", "Once per rest, blast an enemy with water to attempt a bull rush at close range. Your combat maneuver bonus equals your character level plus the highest of your Intelligence, Wisdom and Charisma modifiers. Spell resistance applies, but there is no saving throw.",
                    null, 1, DamageEnergyType.Cold,
                    SpellDescriptor.Cold, false,
                    new ElementalStatAdjustment(StatType.Dexterity, 2),
                    new ElementalStatAdjustment(StatType.Wisdom, 2),
                    new ElementalStatAdjustment(StatType.Strength, -2))
            };
            if (result.Length != RaceCount)
                throw new InvalidOperationException("Elemental race catalog count drifted.");
            return result;
        }
    }
}
