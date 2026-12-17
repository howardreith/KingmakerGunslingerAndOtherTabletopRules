using System;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Spells.Teleportation;
using UnityEngine;

namespace KingmakerGunslinger.Blueprints
{
    internal sealed class TeleportationScrollBlueprintSet
    {
        internal TeleportationScrollBlueprintSet(BlueprintItemEquipmentUsable teleport,
            BlueprintItemEquipmentUsable greater, BlueprintItemEquipmentUsable recall)
        { Teleport = teleport; GreaterTeleport = greater; WordOfRecall = recall; }
        internal BlueprintItemEquipmentUsable Teleport { get; private set; }
        internal BlueprintItemEquipmentUsable GreaterTeleport { get; private set; }
        internal BlueprintItemEquipmentUsable WordOfRecall { get; private set; }
    }

    // Real native scroll items pointing at the canonical strategic spell
    // abilities (never duplicate scroll-only spells). Verified base-game fallbacks
    // keep optional-mod templates optional; cost/caster-level pairs match the approved
    // design values, so native merchant pricing stays consistent.
    internal static class TeleportationScrollBlueprints
    {
        internal const int IdentityCount = 3;
        internal const string TeleportSymbol = "KMG.Spells.Teleport.Scroll";
        internal const string GreaterTeleportSymbol = "KMG.Spells.GreaterTeleport.Scroll";
        internal const string WordOfRecallSymbol = "KMG.Spells.WordOfRecall.Scroll";
        // Observed installed-profile templates: 1125/CL9, 2275/CL13, 1650/CL11.
        // The latter two are CotW scrolls, so retain their existing presentation
        // when present and use verified base-game equivalents only when absent.
        internal const string TeleportDonorId = "02086fbbda266ed4b8e9124abe5abd75";
        internal const string GreaterTeleportDonorId = "0033529da3b90bd226232e1962ca34ba";
        internal const string WordOfRecallDonorId = "00843bddf42908953a0d77e7155c20f0";
        internal const string GreaterTeleportNativeDonorId = "013c0f5972c1b794b869b284ba426542"; // Summon Greater Earth Elemental
        internal const string WordOfRecallNativeDonorId = "0437d7a2ea4b01542907c4d5fb12c4da"; // Elemental Body III (Fire)

        internal static TeleportationScrollBlueprintSet Register(LibraryScriptableObject library,
            BlueprintRegistry registry, TeleportationSpellBlueprintSet spells)
        {
            if (spells == null) throw new ArgumentNullException("spells");
            var teleport = registry.Register<BlueprintItemEquipmentUsable>(TeleportSymbol, () => Create(library,
                TeleportDonorId, "Teleport", spells.Teleport, cost: 1125, casterLevel: 9, spellLevel: 5,
                "On the world map, select a place you’ve reached overland and choose “Use Scroll of Teleport”. Familiar places are safer. You may arrive elsewhere, and each mishap deals 1d10 damage to every living traveler before you roll again."));
            var greater = registry.Register<BlueprintItemEquipmentUsable>(GreaterTeleportSymbol, () => Create(library,
                GreaterTeleportDonorId, "GreaterTeleport", spells.GreaterTeleport, cost: 2275, casterLevel: 13, spellLevel: 7,
                "On the world map, select a place you’ve reached overland and choose “Use Scroll of Greater Teleport”. The spell takes your party there instantly and without error.", fallbackDonorId: GreaterTeleportNativeDonorId));
            var recall = registry.Register<BlueprintItemEquipmentUsable>(WordOfRecallSymbol, () => Create(library,
                WordOfRecallDonorId, "WordOfRecall", spells.WordOfRecall, cost: 1650, casterLevel: 11, spellLevel: 6,
                "On the world map, select Oleg’s Trading Post until you establish your capital, then select your capital instead. Choose “Use Scroll of Word of Recall” to return the party there instantly.", fallbackDonorId: WordOfRecallNativeDonorId));
            Validate(teleport, spells.Teleport);
            Validate(greater, spells.GreaterTeleport);
            Validate(recall, spells.WordOfRecall);
            var result = new TeleportationScrollBlueprintSet(teleport, greater, recall);
            if (new[] { teleport.AssetGuid, greater.AssetGuid, recall.AssetGuid }.Distinct(StringComparer.Ordinal).Count() != IdentityCount)
                throw new InvalidOperationException("Strategic scroll identities must be distinct.");
            return result;
        }

        private static BlueprintItemEquipmentUsable Create(LibraryScriptableObject library, string donorId,
            string key, BlueprintAbility spell, int cost, int casterLevel, int spellLevel, string description, string fallbackDonorId = null)
        {
            // Absence alone permits fallback. A present but incompatible template
            // still fails exact type/economics/component validation below.
            if (fallbackDonorId != null && library != null && library.BlueprintsByAssetId != null &&
                !library.BlueprintsByAssetId.ContainsKey(donorId)) donorId = fallbackDonorId;
            var donor = BlueprintLibraryLookup.RequireExact<BlueprintItemEquipmentUsable>(library, donorId,
                "native scroll donor " + key);
            if (donor.Cost != cost || donor.CasterLevel != casterLevel)
                throw new InvalidOperationException("Native scroll donor cost/caster-level contract differs: " + key);
            if (ModContext.TryGet(out var context)) context.Logger.Info("teleportation-spells", "scroll.template",
                "spell=" + key + ";source=" + donor.AssetGuid + ";fallback=" + (donorId == fallbackDonorId));
            var scroll = BlueprintCloneService.Clone(donor, "KMG_ScrollOf" + key);
            // Stackable native scroll presentation; the donor's icon, weight and
            // unidentified labels are already the correct native scroll texts.
            BlueprintItemAccess.Resolve().Configure(scroll,
                LocalizationService.Create("KMG.Teleportation.Scroll." + key + ".Name",
                    "Scroll of " + key.Replace("GreaterTeleport", "Greater Teleport").Replace("WordOfRecall", "Word of Recall")),
                LocalizationService.Create("KMG.Teleportation.Scroll." + key + ".Description", description),
                LocalizationService.Create("KMG.Teleportation.Scroll." + key + ".Flavor", string.Empty),
                // The donor's authored m_Weight, never its effective getter,
                // which reads zero under a global weight override.
                cost, AuthoredItemWeight.Stored(donor));
            scroll.CasterLevel = casterLevel;
            scroll.SpellLevel = spellLevel;
            scroll.Ability = spell;
            // Exact native scroll activation semantics: one charge, consumed on
            // a successful activation, never restored by rest, and a UMD check
            // for readers whose class lists lack the spell.
            scroll.SpendCharges = true;
            scroll.Charges = 1;
            scroll.RestoreChargesOnRest = false;
            // RequireUMDIfCasterHasNoSpellInSpellList is derived from the item
            // type; a genuine scroll (Type == Scroll) always requires UMD from
            // readers whose class lists lack the spell.
            if (scroll.Type != UsableItemType.Scroll)
                throw new InvalidOperationException("Native scroll donor item type differs: " + key);
            // The scroll/copy learning association must resolve to the same
            // canonical strategic spell, never a scroll-only duplicate.
            // The clone shares the donor's serialized component instances; mutating
            // the inherited CopyScroll would corrupt the donor's own teaching
            // target. Replace it with a project-owned isolated instance.
            var components = scroll.ComponentsArray.ToList();
            var inherited = components.OfType<Kingmaker.Blueprints.Items.Components.CopyScroll>().ToArray();
            if (inherited.Length != 1)
                throw new InvalidOperationException("Native scroll CopyScroll contract differs: " + key);
            foreach (var component in inherited) components.Remove(component);
            components.Add(new Kingmaker.Blueprints.Items.Components.CopyScroll { CustomSpell = spell });
            scroll.ComponentsArray = components.ToArray();
            return scroll;
        }

        private static void Validate(BlueprintItemEquipmentUsable scroll, BlueprintAbility spell)
        {
            if (scroll.Ability == null || scroll.Ability != spell)
                throw new InvalidOperationException("Strategic scroll does not reference its canonical spell ability.");
            var copy = scroll.ComponentsArray.OfType<Kingmaker.Blueprints.Items.Components.CopyScroll>().SingleOrDefault();
            if (copy == null || copy.CustomSpell != scroll.Ability)
                throw new InvalidOperationException("Strategic scroll copy learning does not reference the canonical spell.");
            if (scroll.Cost <= 0 || scroll.CasterLevel <= 0 || scroll.SpellLevel <= 0)
                throw new InvalidOperationException("Strategic scroll economics are incomplete.");
        }
    }
}
