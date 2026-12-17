using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Designers.Mechanics.Facts;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Blueprints
{
    internal static class MagicFirearmBlueprints
    {
        internal const string PistolPlus1Symbol = "KMG.Firearms.PistolPlus1Item";
        internal const string MusketPlus1Symbol = "KMG.Firearms.MusketPlus1Item";
        internal const string BlunderbussPlus1Symbol = "KMG.Firearms.BlunderbussPlus1Item";
        internal const string DuelistsRebuttalSymbol = "KMG.Firearms.DuelistsRebuttalItem";
        internal const string RiverKingsMeasureSymbol = "KMG.Firearms.RiverKingsMeasureItem";
        internal const string IrovettisOvationSymbol = "KMG.Firearms.IrovettisOvationItem";
        internal const string TheLastWordSymbol = "KMG.Firearms.TheLastWordItem";
        internal const string WatchAtWorldsEndSymbol = "KMG.Firearms.WatchAtTheWorldsEndItem";

        internal const string Enhancement1Guid = "d42fc23b92c640846ac137dc26e000d4";
        internal const string Enhancement2Guid = "eb2faccc4c9487d43b3575d7e77ff3f5";
        internal const string Enhancement4Guid = "783d7d496da6ac44f9511011fc5f1979";
        internal const string Enhancement5Guid = "bdba267e951851449af552aa9f9e3992";
        internal const string FeyBaneGuid = "b6948040cdb601242884744a543050d4";
        private const BindingFlags Fields = BindingFlags.Instance |
            BindingFlags.Public | BindingFlags.NonPublic;

        internal static MagicFirearmBlueprintCatalog Register(
            LibraryScriptableObject library, BlueprintRegistry registry,
            ProductionFirearmBlueprintCatalog firearms,
            BlueprintWeaponEnchantment reliable,
            BlueprintWeaponEnchantment seeking, ModLogger logger)
        {
            if (library == null || registry == null || firearms == null ||
                reliable == null || seeking == null || logger == null)
                throw new ArgumentNullException("Magic firearm registration inputs are incomplete.");
            BlueprintWeaponEnchantment plus1 = Native(library, Enhancement1Guid, "+1");
            BlueprintWeaponEnchantment plus2 = Native(library, Enhancement2Guid, "+2");
            BlueprintWeaponEnchantment plus3 = Native(library,
                MidgameFirearmCatalog.EnhancementThreeGuid, "+3");
            WeaponEnhancementBonus[] plus3Components = plus3.ComponentsArray
                .OfType<WeaponEnhancementBonus>().ToArray();
            if (plus3.name != "Enhancement3" || plus3.EnchantmentCost != 3 ||
                plus3Components.Length != 1 || plus3Components[0].EnhancementBonus != 3 ||
                plus3Components[0].Stack)
                throw new InvalidOperationException("Native +3 enhancement identity/component mismatch.");
            BlueprintWeaponEnchantment plus4 = Native(library, Enhancement4Guid, "+4");
            BlueprintWeaponEnchantment plus5 = Native(library, Enhancement5Guid, "+5");
            BlueprintWeaponEnchantment feyBane = Native(library, FeyBaneGuid, "Fey Bane");

            MagicFirearmItemSpec[] specs =
            {
                new MagicFirearmItemSpec(PistolPlus1Symbol, "KMG_PistolPlus1_Item",
                    "Pistol +1", FirearmKind.Pistol, 3300, 1, false,
                    string.Empty, "", plus1),
                new MagicFirearmItemSpec(MusketPlus1Symbol, "KMG_MusketPlus1_Item",
                    "Musket +1", FirearmKind.Musket, 3800, 1, false,
                    string.Empty, "", plus1),
                new MagicFirearmItemSpec(BlunderbussPlus1Symbol, "KMG_BlunderbussPlus1_Item",
                    "Blunderbuss +1", FirearmKind.Blunderbuss, 4300, 1, false,
                    string.Empty, "", plus1),
                new MagicFirearmItemSpec(DuelistsRebuttalSymbol, "KMG_DuelistsRebuttal_Item",
                    "Duelist's Rebuttal", FirearmKind.Pistol, 19300, 3, true,
                    FirearmEnchantmentItemText.Reliable,
                    "Fashioned for a foreign duelist who considered a drawn sword an unnecessarily long reply.", plus2, reliable),
                new MagicFirearmItemSpec(RiverKingsMeasureSymbol, "KMG_RiverKingsMeasure_Item",
                    "The River King's Measure", FirearmKind.Musket, 51800, 5, true,
                    FirearmEnchantmentItemText.Reliable,
                    "Irovetti commissioned the weapon to prove that everything within sight was already within his reach.", plus4, reliable),
                new MagicFirearmItemSpec(IrovettisOvationSymbol, "KMG_IrovettisOvation_Item",
                    "Irovetti's Ovation", FirearmKind.Blunderbuss, 52300, 5, true,
                    FirearmEnchantmentItemText.Reliable,
                    "The king demanded applause after every performance. This was the instrument used when the audience proved reluctant.", plus4, reliable),
                new MagicFirearmItemSpec(TheLastWordSymbol, "KMG_TheLastWord_Item",
                    "The Last Word", FirearmKind.Pistol, 99300, 7, true,
                    FirearmEnchantmentItemText.Reliable + " " + FirearmEnchantmentItemText.Seeking,
                    "A weapon made for the end of negotiations—and found at the end of a kingdom.", plus5, reliable, seeking),
                new MagicFirearmItemSpec(WatchAtWorldsEndSymbol, "KMG_WatchAtWorldsEnd_Item",
                    "Watch at the World's End", FirearmKind.Musket, 99800, 7, true,
                    FirearmEnchantmentItemText.Reliable,
                    "Its first bearer kept vigil at a place where the world grew thin. The watch ended. The weapon remained.", plus5, reliable, feyBane)
            };
            // Append: preserve every existing catalog position and identity.
            specs = specs.Concat(MidgameFirearmCatalog.Entries.Select(spec =>
                new MagicFirearmItemSpec(spec.Symbol, spec.InternalName, spec.DisplayName,
                    spec.Kind, spec.Cost, MidgameFirearmCatalog.EquivalentBonus, true,
                    spec.Description, spec.Flavor, spec.Reliable ?
                        new[] { plus3, reliable } : new[] { plus3, seeking }))).ToArray();
            var entries = new List<MagicFirearmBlueprintEntry>();
            foreach (MagicFirearmItemSpec spec in specs)
            {
                ProductionFirearmBlueprintEntry family = Family(firearms, spec.Kind);
                BlueprintItemWeapon item = RegisterItem(registry, spec, family);
                entries.Add(new MagicFirearmBlueprintEntry(spec, item, family));
            }
            var result = new MagicFirearmBlueprintCatalog(entries.ToArray(), reliable, seeking);
            Validate(result);
            logger.Info("firearms", "magic-catalog.ready",
                "Registered Reliable plus ten isolated early-firearm magic item blueprints using exact canonical family types and native magic properties.");
            return result;
        }

        internal static void Validate(MagicFirearmBlueprintCatalog catalog)
        {
            if (catalog == null || catalog.Entries.Length != 10 ||
                catalog.Entries.Select(value => value.Item).Distinct().Count() != 10)
                throw new InvalidOperationException("Magic firearm catalog identity/count mismatch.");
            foreach (MagicFirearmBlueprintEntry entry in catalog.Entries)
                ValidateItem(entry.Item, entry.Spec, entry.Family);
        }

        /// <summary>
        /// Registers one magic firearm variant by cloning its exact canonical
        /// family item, so the family weapon type, firearm definition, item
        /// components and presentation fallback are inherited unchanged. Only
        /// text, price and the complete static enchantment package differ.
        /// </summary>
        internal static BlueprintItemWeapon RegisterItem(
            BlueprintRegistry registry, MagicFirearmItemSpec spec,
            ProductionFirearmBlueprintEntry family)
        {
            if (registry == null || spec == null || family == null)
                throw new ArgumentNullException(
                    "Magic firearm item registration inputs are incomplete.");
            BlueprintItemWeapon source = family.Item;
            BlueprintWeaponEnchantment[] sourceEnchantments = GetEnchantments(source);
            BlueprintItemWeapon item = registry.Register<BlueprintItemWeapon>(spec.Symbol,
                delegate
                {
                    BlueprintItemWeapon clone = BlueprintCloneService.Clone(source,
                        spec.InternalName);
                    BlueprintItemAccess.Resolve().ConfigureWeapon(clone,
                        LocalizationService.Create(spec.Symbol + ".Name", spec.DisplayName),
                        LocalizationService.Create(spec.Symbol + ".Description",
                            DescriptionFor(spec, family.Spec.Definition)),
                        LocalizationService.Create(spec.Symbol + ".Flavor", spec.Flavor),
                        // The family's authoritative catalog weight, never the
                        // source's effective getter: a global weight override
                        // (Bag of Tricks' No Item Weight) reads zero there, and
                        // copying it would leave this item's authored data
                        // wrong once the override is turned off.
                        spec.Cost, family.Spec.WeightPounds);
                    SetEnchantments(clone, spec.Enchantments.ToArray());
                    FirearmWeaponPresentation.ApplyItemVariant(clone,
                        spec.Symbol, spec.Kind);
                    return clone;
                });
            if (!ReferenceEquals(GetWeaponType(item), family.WeaponType))
                throw new InvalidOperationException(spec.DisplayName + " changed canonical family weapon type.");
            if (!ReferenceEquals(GetEnchantments(source), sourceEnchantments))
                throw new InvalidOperationException(spec.DisplayName + " mutated its canonical source enchantment array.");
            return item;
        }

        internal static void ValidateItem(BlueprintItemWeapon item,
            MagicFirearmItemSpec spec, ProductionFirearmBlueprintEntry family)
        {
            BlueprintWeaponEnchantment[] actual = GetEnchantments(item);
            if (actual.Length != spec.Enchantments.Length ||
                actual.Distinct().Count() != actual.Length ||
                !actual.SequenceEqual(spec.Enchantments) ||
                !ReferenceEquals(GetWeaponType(item), family.WeaponType) ||
                item.Cost != spec.Cost ||
                // Authored weights against the catalog, so two effective
                // getters that both read zero cannot hide a wrong stored value.
                !AuthoredItemWeight.StoredEquals(item, family.Spec.WeightPounds) ||
                !AuthoredItemWeight.StoredEquals(family.Item, family.Spec.WeightPounds) ||
                BlueprintItemAccess.Resolve().Capture(item).IsStackable ||
                spec.Kind == FirearmKind.Rifle ||
                spec.Kind == FirearmKind.Revolver ||
                !FirearmWeaponPresentation
                    .HasApprovedItemVariantOrFamilyFallback(item,
                        spec.Symbol, spec.Kind))
                throw new InvalidOperationException("Magic firearm contract mismatch: " + spec.DisplayName);
        }

        internal static ProductionFirearmBlueprintEntry RequireFamily(
            ProductionFirearmBlueprintCatalog catalog, FirearmKind kind)
        {
            if (catalog == null) throw new ArgumentNullException("catalog");
            return Family(catalog, kind);
        }

        internal static BlueprintWeaponEnchantment[] ReadEnchantments(
            BlueprintItemWeapon item)
        {
            return GetEnchantments(item);
        }

        internal static BlueprintWeaponType ReadWeaponType(BlueprintItemWeapon item)
        {
            return GetWeaponType(item);
        }

        private static string DescriptionFor(MagicFirearmItemSpec spec,
            FirearmDefinition definition)
        {
            string penetration = FirearmPenetrationPresentation.Describe(
                definition);
            if (definition.Kind == FirearmKind.Blunderbuss)
                penetration = "With Scatter Shot, this blunderbuss fires pellets in a 15-foot cone. " + penetration;
            return string.IsNullOrWhiteSpace(spec.Description) ? penetration :
                spec.Description + " " + penetration;
        }

        private static BlueprintWeaponEnchantment Native(LibraryScriptableObject library,
            string guid, string role)
        {
            BlueprintWeaponEnchantment value = BlueprintLibraryLookup.RequireExact<BlueprintWeaponEnchantment>(
                library, guid, "native " + role + " weapon enchantment");
            if (value.EnchantmentCost <= 0)
                throw new InvalidOperationException("Native " + role + " enchantment has invalid cost metadata.");
            return value;
        }

        private static ProductionFirearmBlueprintEntry Family(
            ProductionFirearmBlueprintCatalog catalog, FirearmKind kind)
        {
            if (kind == FirearmKind.Pistol) return catalog.Pistol;
            if (kind == FirearmKind.Musket) return catalog.Musket;
            if (kind == FirearmKind.Blunderbuss) return catalog.Blunderbuss;
            throw new ArgumentOutOfRangeException("kind");
        }

        private static BlueprintWeaponType GetWeaponType(BlueprintItemWeapon item)
        {
            FieldInfo field = typeof(BlueprintItemWeapon).GetField("m_Type", Fields);
            if (field == null) throw new MissingFieldException(typeof(BlueprintItemWeapon).FullName, "m_Type");
            return field.GetValue(item) as BlueprintWeaponType;
        }

        private static BlueprintWeaponEnchantment[] GetEnchantments(BlueprintItemWeapon item)
        {
            FieldInfo field = typeof(BlueprintItemWeapon).GetField("m_Enchantments", Fields);
            if (field == null || field.FieldType != typeof(BlueprintWeaponEnchantment[]))
                throw new MissingFieldException(typeof(BlueprintItemWeapon).FullName, "m_Enchantments");
            return (BlueprintWeaponEnchantment[])field.GetValue(item) ??
                new BlueprintWeaponEnchantment[0];
        }

        private static void SetEnchantments(BlueprintItemWeapon item,
            BlueprintWeaponEnchantment[] enchantments)
        {
            FieldInfo field = typeof(BlueprintItemWeapon).GetField("m_Enchantments", Fields);
            if (field == null || field.FieldType != typeof(BlueprintWeaponEnchantment[]))
                throw new MissingFieldException(typeof(BlueprintItemWeapon).FullName, "m_Enchantments");
            field.SetValue(item, enchantments == null ?
                new BlueprintWeaponEnchantment[0] : enchantments.ToArray());
            if (!GetEnchantments(item).SequenceEqual(enchantments))
                throw new InvalidOperationException("Static enchantment assignment did not verify.");
        }
    }

    internal sealed class MagicFirearmItemSpec
    {
        internal MagicFirearmItemSpec(string symbol, string internalName,
            string displayName, FirearmKind kind, int cost, int equivalentBonus,
            bool isNamedCampaignUnique, string description, string flavor,
            params BlueprintWeaponEnchantment[] enchantments)
        {
            Symbol = symbol; InternalName = internalName; DisplayName = displayName;
            Kind = kind; Cost = cost; EquivalentBonus = equivalentBonus;
            IsNamedCampaignUnique = isNamedCampaignUnique;
            Description = description; Flavor = flavor;
            Enchantments = enchantments == null ? new BlueprintWeaponEnchantment[0] :
                enchantments.ToArray();
        }
        internal string Symbol { get; private set; }
        internal string InternalName { get; private set; }
        internal string DisplayName { get; private set; }
        internal FirearmKind Kind { get; private set; }
        internal int Cost { get; private set; }
        internal int EquivalentBonus { get; private set; }
        internal bool IsNamedCampaignUnique { get; private set; }
        internal string Description { get; private set; }
        internal string Flavor { get; private set; }
        internal BlueprintWeaponEnchantment[] Enchantments { get; private set; }
    }

    internal sealed class MagicFirearmBlueprintEntry
    {
        internal MagicFirearmBlueprintEntry(MagicFirearmItemSpec spec,
            BlueprintItemWeapon item, ProductionFirearmBlueprintEntry family)
        { Spec = spec; Item = item; Family = family; }
        internal MagicFirearmItemSpec Spec { get; private set; }
        internal BlueprintItemWeapon Item { get; private set; }
        internal ProductionFirearmBlueprintEntry Family { get; private set; }
    }

    internal sealed class MagicFirearmBlueprintCatalog
    {
        internal MagicFirearmBlueprintCatalog(MagicFirearmBlueprintEntry[] entries,
            BlueprintWeaponEnchantment reliable, BlueprintWeaponEnchantment seeking)
        { Entries = entries; Reliable = reliable; Seeking = seeking; }
        internal MagicFirearmBlueprintEntry[] Entries { get; private set; }
        internal BlueprintWeaponEnchantment Reliable { get; private set; }
        internal BlueprintWeaponEnchantment Seeking { get; private set; }
        internal MagicFirearmBlueprintEntry[] GenericEntries
        { get { return Entries.Where(value => !value.Spec.IsNamedCampaignUnique).ToArray(); } }
        internal MagicFirearmBlueprintEntry[] NamedEntries
        { get { return Entries.Where(value => value.Spec.IsNamedCampaignUnique).ToArray(); } }
        internal MagicFirearmBlueprintEntry Require(string symbol)
        {
            return Entries.Single(value => value.Spec.Symbol == symbol);
        }
    }
}
