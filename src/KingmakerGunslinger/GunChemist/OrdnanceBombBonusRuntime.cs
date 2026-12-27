using System;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using UnityEngine;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// Ordnance is not a thrown bomb, so the native bomb effects never reach it. This reads the applicable ones from the
    /// creator when a round is infused. Effects that need a real throw (attack bonuses with bombs) or that change the daily
    /// bomb count are deliberately not read; see docs/GUN-CHEMIST-BOMB-GEAR.md.
    /// </summary>
    internal static class OrdnanceBombBonusRuntime
    {
        internal const string AbilityFocusBombsGuid = "f864101ab0cdb4b418c7d62d2b24eee5";
        /// <summary>Acerbic Ring: raises the wearer's bombs by one die.</summary>
        internal const string AcerbicRingFeatureGuid = "094b291d04fdde84b963b07400c0df80";
        /// <summary>Explosion Ring: its own damage packet when a bomb hits.</summary>
        internal const string ExplosionRingFeatureGuid = "9583bd98ef0b65a448ac79c5ec273db8";

        /// <summary>
        /// Ring of Circumstances, the buff of its Spell DC option. It raises the DC of every ability, so thrown bombs gain
        /// it although it never mentions them.
        /// </summary>
        internal const string CircumstancesDcBuffGuid = "f7de309109e6ef24bbab17dce8fd547d";

        private sealed class Sources
        {
            internal BlueprintBuff CircumstancesDc;
            internal BlueprintFeature AcerbicRing;
            internal BlueprintFeature ExplosionRing;
            internal int ExplosionDamage;
            internal DamageTypeDescription ExplosionType;
        }

        private static Sources _sources;

        internal static void Configure(LibraryScriptableObject library, GunChemistBlueprintSet set, bool publish,
            RegistrationJournal changes)
        {
            if (library == null) throw new ArgumentNullException("library");
            // These are extras: a missing or changed one is left out and logged, and never stops the archetype.
            var sources = new Sources
            {
                AcerbicRing = Find(library, AcerbicRingFeatureGuid),
                ExplosionRing = Find(library, ExplosionRingFeatureGuid),
                CircumstancesDc = FindBuff(library, CircumstancesDcBuffGuid)
            };
            // The ring's amount and damage type stay the item's own; a changed ring simply adds nothing.
            BlueprintComponent[] ring = sources.ExplosionRing == null ? null : sources.ExplosionRing.ComponentsArray;
            ContextActionDealDamage[] packets = (ring ?? Array.Empty<BlueprintComponent>())
                .OfType<AddInitiatorAttackWithWeaponTrigger>()
                .Where(value => value.OnlyHit && value.Action != null && value.Action.Actions != null)
                .SelectMany(value => value.Action.Actions).OfType<ContextActionDealDamage>().ToArray();
            if (packets.Length == 1 && packets[0].Value != null && packets[0].Value.BonusValue != null &&
                packets[0].DamageType != null && !packets[0].Value.BonusValue.IsValueRank)
            {
                sources.ExplosionDamage = Math.Max(0, packets[0].Value.BonusValue.Value);
                sources.ExplosionType = packets[0].DamageType;
            }
            string focus = !publish ? "not-published" : OpenAbilityFocus(library, set);
            changes.Assign(_sources, value => _sources = value, sources);
            GunChemistRuntime.Log("bomb-bonuses.ready", "abilityFocus=" + focus + ";acerbicRing=" +
                (sources.AcerbicRing != null) + ";explosionRing=" +
                sources.ExplosionDamage + ";explosionType=" +
                (sources.ExplosionType == null ? "none" : sources.ExplosionType.Type.ToString()) + ";circumstancesDc=" +
                AllAbilitiesDc(sources.CircumstancesDc));
        }

        /// <summary>
        /// Ability Focus (Bombs) asks for any one of the bomb features. Alchemical Ordnance becomes another of them.
        /// </summary>
        private static string OpenAbilityFocus(LibraryScriptableObject library, GunChemistBlueprintSet set)
        {
            BlueprintFeature focus = Find(library, AbilityFocusBombsGuid);
            if (focus == null) return "absent";
            BlueprintComponent[] components = focus.ComponentsArray ?? Array.Empty<BlueprintComponent>();
            PrerequisiteFeature[] any = components.OfType<PrerequisiteFeature>()
                .Where(value => value.Group == Prerequisite.GroupType.Any).ToArray();
            if (any.Any(value => ReferenceEquals(value.Feature, set.Ordnance))) return "already-open";
            if (any.Length == 0 || components.OfType<PrerequisiteFeature>().Any(value => value.Group != Prerequisite.GroupType.Any))
                return "changed-prerequisites";
            var ordnance = ScriptableObject.CreateInstance<PrerequisiteFeature>();
            ordnance.name = "$KMG_GunChemist_AbilityFocusBombs_Ordnance";
            ordnance.Feature = set.Ordnance;
            ordnance.Group = Prerequisite.GroupType.Any;
            set.Registration.Assign(focus.ComponentsArray, value => focus.ComponentsArray = value,
                components.Concat(new BlueprintComponent[] { ordnance }).ToArray());
            return "open";
        }

        private static BlueprintFeature Find(LibraryScriptableObject library, string guid)
        {
            BlueprintScriptableObject found;
            return library.BlueprintsByAssetId.TryGetValue(guid, out found) ? found as BlueprintFeature : null;
        }

        private static BlueprintBuff FindBuff(LibraryScriptableObject library, string guid)
        {
            BlueprintScriptableObject found;
            return library.BlueprintsByAssetId.TryGetValue(guid, out found) ? found as BlueprintBuff : null;
        }

        /// <summary>The bonus stays the item's own; a missing or differently built buff adds nothing.</summary>
        private static int AllAbilitiesDc(BlueprintBuff buff)
        {
            BlueprintComponent[] components = buff == null ? null : buff.ComponentsArray;
            if (components == null) return 0;
            return OrdnanceBombBonuses.AllAbilitiesDc(components.OfType<IncreaseSpellSchoolDC>()
                    .Where(value => value.School == SpellSchool.None).Select(value => value.BonusDC).ToArray(),
                components.OfType<IncreaseSpellDescriptorDC>().Any(value => value.Descriptor.HasAnyFlag(SpellDescriptor.Bomb)));
        }

        /// <summary>The creator's current bomb bonuses, each effect counted as often as the game itself would apply it.</summary>
        internal static OrdnanceBombBonuses Capture(UnitDescriptor creator)
        {
            Sources sources = _sources;
            if (creator == null || creator.Progression == null || sources == null) return OrdnanceBombBonuses.None;
            // Three separate places: learned features, buffs, and what items grant (AddUnitFeatureEquipment uses Logic).
            FactCollection[] held = { creator.Progression.Features, creator.Buffs, creator.Logic };
            return OrdnanceBombBonuses.FromTotals(held.Sum(facts => Sum(facts)) + Circumstances(creator, sources.CircumstancesDc),
                held.Sum(facts => Count(facts, sources.AcerbicRing)),
                held.Sum(facts => Count(facts, sources.ExplosionRing)) * sources.ExplosionDamage);
        }

        /// <summary>Only while the option is switched on: wearing the ring is not enough. One buff counts once.</summary>
        private static int Circumstances(UnitDescriptor creator, BlueprintBuff buff)
        {
            return buff != null && creator.Buffs != null && creator.Buffs.Enumerable.Any(value => value.Active &&
                !value.IsSuppressed && ReferenceEquals(value.Blueprint, buff)) ? AllAbilitiesDc(buff) : 0;
        }

        private static int Count(FactCollection facts, BlueprintFeature granted)
        {
            return facts == null || granted == null ? 0 : facts.Enumerable.Count(value =>
                value.Active && ReferenceEquals(value.Blueprint, granted));
        }

        private static int Sum(FactCollection facts)
        {
            return facts == null ? 0 : facts.Enumerable.Where(fact => fact.Active)
                .SelectMany(fact => fact.SelectComponents<IncreaseSpellDescriptorDC>())
                .Where(value => value.Descriptor.HasAnyFlag(SpellDescriptor.Bomb)).Sum(value => value.BonusDC);
        }

        /// <summary>The Explosion Ring's packet on a direct hit that dealt ordnance damage. Returns the damage applied.</summary>
        internal static int DeliverDirect(UnitEntityData wielder, UnitEntityData target, OrdnanceInfusionRecord record)
        {
            Sources sources = _sources;
            if (record == null || record.Bonuses.DirectDamage <= 0 || wielder == null || target == null) return 0;
            BaseDamage packet = sources != null && sources.ExplosionType != null
                ? sources.ExplosionType.CreateDamage(new DiceFormula(0, DiceType.D6), 0)
                : new ForceDamage(new DiceFormula(0, DiceType.D6));
            OrdnanceConversionRuntime.Explain(packet, record.Bonuses.DirectDamage, false, record.Bonuses.DirectDamage);
            return Rulebook.Trigger(new RuleDealDamage(wielder, target, new DamageBundle(packet)) { Modifier = 1f }).Damage;
        }
    }
}
