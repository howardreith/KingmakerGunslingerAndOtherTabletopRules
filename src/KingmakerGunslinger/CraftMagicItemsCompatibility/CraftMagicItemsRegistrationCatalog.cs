using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using KingmakerGunslinger.Acquisition;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.ElvenBranchedSpear;
using KingmakerGunslinger.EasternWeapons;
using KingmakerGunslinger.FeatureModules;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.WeaponIdentity;

namespace KingmakerGunslinger.CraftMagicItemsCompatibility
{
    internal sealed class CraftMagicItemsWeaponRegistration
    {
        internal CraftMagicItemsWeaponRegistration(BlueprintItemWeapon item,
            CraftMagicItemsCatalogEntry policy)
        {
            Item = item ?? throw new ArgumentNullException("item");
            Policy = policy ?? throw new ArgumentNullException("policy");
            if (!string.Equals(item.AssetGuid, policy.Identity,
                    StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "Weapon registration identity does not match its blueprint.");
        }

        internal BlueprintItemWeapon Item { get; private set; }
        internal CraftMagicItemsCatalogEntry Policy { get; private set; }
    }

    internal sealed class CraftMagicItemsAmmunitionRegistration
    {
        internal CraftMagicItemsAmmunitionRegistration(BlueprintItem item,
            CraftMagicItemsAmmunitionRecipePlan plan)
        {
            Item = item ?? throw new ArgumentNullException("item");
            Plan = plan ?? throw new ArgumentNullException("plan");
            if (!string.Equals(item.AssetGuid, plan.Identity,
                    StringComparison.Ordinal) || item.Cost != plan.UnitCost)
                throw new InvalidOperationException(
                    "Ammunition recipe identity or unit cost changed.");
        }

        internal BlueprintItem Item { get; private set; }
        internal CraftMagicItemsAmmunitionRecipePlan Plan { get; private set; }
    }

    internal sealed class CraftMagicItemsRegistrationCatalog
    {
        private CraftMagicItemsRegistrationCatalog(
            CraftMagicItemsWeaponRegistration[] weapons,
            CraftMagicItemsCatalogDecision decision,
            CraftMagicItemsAmmunitionRegistration[] ammunition,
            BlueprintWeaponEnchantment reliable,
            BlueprintWeaponEnchantment seeking,
            CraftMagicItemsModuleState modules)
        {
            Weapons = weapons;
            Decision = decision;
            Ammunition = ammunition;
            Reliable = reliable;
            Seeking = seeking;
            Modules = modules;
            Named = weapons.Where(value => value.Policy.Role ==
                    CraftMagicItemsCatalogRole.NamedUpgradeOnly)
                .ToDictionary(value => value.Item.AssetGuid, value =>
                    value.Item, StringComparer.Ordinal);
            NamedKeys = Named.Select(value => new KeyValuePair<string,
                string>(value.Key, BlueprintItemAccess.DescriptionKey(
                    value.Value))).ToArray();
        }

        /// <summary>Every named weapon by its identity.</summary>
        internal Dictionary<string, BlueprintItemWeapon> Named
        { get; private set; }

        /// <summary>The identity and description key of each of them.
        /// </summary>
        private KeyValuePair<string, string>[] NamedKeys { get; set; }

        internal CraftMagicItemsWeaponRegistration[] Weapons
        { get; private set; }
        internal CraftMagicItemsCatalogDecision Decision { get; private set; }
        internal CraftMagicItemsAmmunitionRegistration[] Ammunition
        { get; private set; }
        internal BlueprintWeaponEnchantment Reliable { get; private set; }
        internal BlueprintWeaponEnchantment Seeking { get; private set; }
        internal CraftMagicItemsModuleState Modules { get; private set; }

        internal BlueprintItemWeapon[] FirearmCreationBases
        { get { return Resolve(Decision.FirearmCreationBases); } }
        internal BlueprintItemWeapon[] FirearmRecognitionBases
        { get { return Resolve(Decision.FirearmRecognitionBases); } }
        internal BlueprintItemWeapon[] MartialCreationBases
        { get { return Resolve(Decision.MartialBases); } }
        internal BlueprintItemWeapon[] ExoticCreationBases
        { get { return Resolve(Decision.ExoticBases); } }
        internal BlueprintItemWeapon[] NamedUpgradeOnly
        { get { return Resolve(Decision.NamedUpgradeOnly); } }
        internal BlueprintItemWeapon[] AuthoredGenericTargets
        { get { return Resolve(Decision.AuthoredTargets); } }

        internal BlueprintItemWeapon[] CustomFamilyRecognitionBases
        {
            get { return Resolve(Decision.CustomFamilyRecognitionBases); }
        }

        internal static CraftMagicItemsRegistrationCatalog Create(
            FeatureModuleConfiguration active)
        {
            if (active == null) throw new ArgumentNullException("active");
            ProductionFirearmBlueprintCatalog firearms =
                BlueprintBootstrap.ProductionFirearms;
            MagicFirearmBlueprintCatalog magic = BlueprintBootstrap.MagicFirearms;
            EasternWeaponBlueprintSet eastern = BlueprintBootstrap.EasternWeapons;
            ElvenBranchedSpearBlueprintSet spear =
                BlueprintBootstrap.ElvenBranchedSpears;
            BasicAmmunitionBlueprintSet ammunition =
                BlueprintBootstrap.BasicAmmunition;
            if (firearms == null || magic == null || eastern == null ||
                eastern.Named == null || spear == null || spear.Named == null ||
                ammunition == null || magic.Reliable == null || magic.Seeking == null)
                throw new InvalidOperationException(
                    "The finalized Gunslinger blueprint catalogs are incomplete.");

            var modules = new CraftMagicItemsModuleState(active.Gunslinger,
                active.EasternWeapons, active.ElvenBranchedSpears);
            var registrations = new List<CraftMagicItemsWeaponRegistration>();
            foreach (ProductionFirearmBlueprintEntry value in firearms.Entries)
            {
                int markerCount = MarkerCount(value.Item);
                bool unavailable = value.Item.ComponentsArray.OfType<
                    UnavailableProductionFirearmRestriction>().Any();
                bool authorized = value.Spec.IsPlayerFireable &&
                    markerCount == 1;
                CraftMagicItemsCatalogRole role = unavailable || !authorized
                    ? CraftMagicItemsCatalogRole.Unavailable
                    : value.Spec.AcquisitionRole ==
                        ProductionFirearmAcquisitionRole
                            .OrdinaryCampaignCraftingBase
                        ? CraftMagicItemsCatalogRole.CanonicalCreationBase
                        : CraftMagicItemsCatalogRole
                            .LegacyRecognitionOnly;
                Add(registrations, value.Item,
                    CraftMagicItemsCatalogFamily.Firearm,
                    role,
                    CraftMagicItemsOwningModule.Gunslinger, authorized,
                    unavailable);
            }
            foreach (MagicFirearmBlueprintEntry value in magic.GenericEntries)
                Add(registrations, value.Item,
                    CraftMagicItemsCatalogFamily.Firearm,
                    CraftMagicItemsCatalogRole.AuthoredGenericTarget,
                    CraftMagicItemsOwningModule.Gunslinger, true, false);
            foreach (MagicFirearmBlueprintEntry value in magic.NamedEntries)
                Add(registrations, value.Item,
                    CraftMagicItemsCatalogFamily.Firearm,
                    CraftMagicItemsCatalogRole.NamedUpgradeOnly,
                    CraftMagicItemsOwningModule.Gunslinger, true, false);

            foreach (EasternWeaponBlueprintEntry value in eastern.Entries)
            {
                CraftMagicItemsCatalogFamily family = Family(value.Spec.Family);
                Add(registrations, value.Item, family,
                    value.Spec.Kind == EasternWeaponGenericKind.Mundane
                        ? CraftMagicItemsCatalogRole.CanonicalCreationBase
                        : CraftMagicItemsCatalogRole.AuthoredGenericTarget,
                    CraftMagicItemsOwningModule.EasternWeapons, true, false);
            }
            foreach (EasternWeaponNamedBlueprintEntry value in
                eastern.Named.Entries)
                Add(registrations, value.Item, Family(value.Spec.Family),
                    CraftMagicItemsCatalogRole.NamedUpgradeOnly,
                    CraftMagicItemsOwningModule.EasternWeapons, true, false);

            foreach (ElvenBranchedSpearBlueprintEntry value in spear.Entries)
                Add(registrations, value.Item,
                    CraftMagicItemsCatalogFamily.ElvenBranchedSpear,
                    value.Spec.Kind == ElvenBranchedSpearItemKind.Mundane
                        ? CraftMagicItemsCatalogRole.CanonicalCreationBase
                        : CraftMagicItemsCatalogRole.AuthoredGenericTarget,
                    CraftMagicItemsOwningModule.ElvenBranchedSpears, true,
                    false);
            foreach (NamedSpearBlueprintEntry value in spear.Named.Entries)
                Add(registrations, value.Item,
                    CraftMagicItemsCatalogFamily.ElvenBranchedSpear,
                    CraftMagicItemsCatalogRole.NamedUpgradeOnly,
                    CraftMagicItemsOwningModule.ElvenBranchedSpears, true,
                    false);

            CraftMagicItemsCatalogDecision decision =
                CraftMagicItemsCompatibilityPolicy.BuildCatalog(
                    registrations.Select(value => value.Policy), modules);
            CraftMagicItemsAmmunitionRegistration[] ammunitionPlans =
                modules.Gunslinger ? new[]
                {
                    Ammo(ammunition.BlackPowder),
                    Ammo(ammunition.LeadBall),
                    Ammo(ammunition.PaperCartridge)
                } : new CraftMagicItemsAmmunitionRegistration[0];
            var result = new CraftMagicItemsRegistrationCatalog(
                registrations.ToArray(), decision, ammunitionPlans,
                magic.Reliable, magic.Seeking, modules);
            result.Validate();
            return result;
        }

        internal static bool IsFirearm(BlueprintItemWeapon weapon)
        { return MarkerCount(weapon) == 1; }

        /// <summary>A firearm an owner may upgrade: the exact type of a
        /// recognized base. Unavailable weapons also carry the marker.</summary>
        internal bool IsUpgradeableFirearm(BlueprintItemWeapon weapon)
        { return IsFirearmOf(weapon, FirearmRecognitionBases); }

        /// <summary>A firearm that may come from crafting as a new item.
        /// </summary>
        internal bool IsCreatableFirearm(BlueprintItemWeapon weapon)
        {
            return IsFirearmOf(weapon, FirearmCreationBases) &&
                !IsNamedUpgradeOnly(weapon);
        }

        private static bool IsFirearmOf(BlueprintItemWeapon weapon,
            IEnumerable<BlueprintItemWeapon> bases)
        {
            return weapon != null && CraftMagicItemsProjectPolicy
                .IsFirearmOfType(MarkerCount(weapon), weapon.Type,
                    bases.Select(value => (object)value.Type));
        }

        internal bool IsNamedUpgradeOnly(BlueprintItemWeapon weapon)
        {
            return NamedAncestor(weapon) != null;
        }

        /// <summary>The named weapon this one is, or was made from. Weapons of
        /// a switched-off module count too: they stay owned.</summary>
        internal BlueprintItemWeapon NamedAncestor(BlueprintItemWeapon weapon)
        {
            string guid = weapon == null ? null :
                ReforgedWeaponIdentity.Ancestor(weapon.AssetGuid, NamedKeys);
            return guid == null ? null : Named[guid];
        }

        /// <summary>The named weapon behind a reforged identity, or null.
        /// </summary>
        internal BlueprintItemWeapon ReforgedFrom(string craftedGuid)
        {
            string root, key;
            if (!ReforgedWeaponIdentity.TryRead(craftedGuid, out root,
                    out key) || key == null) return null;
            string guid = ReforgedWeaponIdentity.Ancestor(craftedGuid,
                NamedKeys);
            return guid == null || guid == root ? null : Named[guid];
        }

        /// <summary>Not a type of this mod, or one that may come from
        /// crafting as a new item: its module is on and it has a creation
        /// base.</summary>
        internal bool IsCreatableType(BlueprintItemWeapon weapon)
        {
            return IsFirearm(weapon) ? IsCreatableFirearm(weapon) :
                !IsOwnType(weapon) || MartialCreationBases.Concat(
                    ExoticCreationBases).Any(value => ReferenceEquals(
                        value.Type, weapon.Type));
        }

        /// <summary>A weapon type that this mod adds.</summary>
        internal bool IsOwnType(BlueprintItemWeapon weapon)
        {
            return weapon != null && weapon.Type != null && Weapons.Any(
                value => ReferenceEquals(value.Item.Type, weapon.Type));
        }

        private BlueprintItemWeapon[] Resolve(
            IEnumerable<CraftMagicItemsCatalogEntry> entries)
        {
            Dictionary<string, BlueprintItemWeapon> byIdentity = Weapons
                .ToDictionary(value => value.Policy.Identity,
                    value => value.Item, StringComparer.Ordinal);
            return entries.Select(value => byIdentity[value.Identity]).ToArray();
        }

        private void Validate()
        {
            if (Reliable.EnchantmentCost !=
                    CraftMagicItemsCompatibilityPolicy
                        .ReliableEquivalentBonus ||
                Weapons.GroupBy(value => value.Item.AssetGuid,
                    StringComparer.Ordinal).Any(group => group.Count() != 1) ||
                FirearmCreationBases.Any(value => !IsFirearm(value)) ||
                FirearmRecognitionBases.Any(value => !IsFirearm(value)) ||
                FirearmCreationBases.Any(value => !FirearmRecognitionBases
                    .Contains(value)) ||
                NamedUpgradeOnly.Any(value => Decision.AllCreationBases.Any(
                    candidate => string.Equals(candidate.Identity,
                        value.AssetGuid, StringComparison.Ordinal))) ||
                Ammunition.Any(value => value.Plan.Count !=
                    CraftMagicItemsCompatibilityPolicy.AmmunitionBatchCount))
                throw new InvalidOperationException(
                    "The finalized CMI compatibility catalog is malformed.");
        }

        private static void Add(
            ICollection<CraftMagicItemsWeaponRegistration> target,
            BlueprintItemWeapon item, CraftMagicItemsCatalogFamily family,
            CraftMagicItemsCatalogRole role,
            CraftMagicItemsOwningModule module, bool authorized,
            bool unavailable)
        {
            target.Add(new CraftMagicItemsWeaponRegistration(item,
                new CraftMagicItemsCatalogEntry(item.AssetGuid, item.Name,
                    family, role, module, authorized, unavailable)));
        }

        private static CraftMagicItemsAmmunitionRegistration Ammo(
            BlueprintItem item)
        {
            return new CraftMagicItemsAmmunitionRegistration(item,
                new CraftMagicItemsAmmunitionRecipePlan(item.AssetGuid,
                    item.Name, item.Cost,
                    CraftMagicItemsCompatibilityPolicy.AmmunitionBatchCount));
        }

        private static CraftMagicItemsCatalogFamily Family(
            EasternWeaponFamily family)
        {
            return family == EasternWeaponFamily.Wakizashi
                ? CraftMagicItemsCatalogFamily.Wakizashi
                : family == EasternWeaponFamily.Katana
                ? CraftMagicItemsCatalogFamily.Katana
                : CraftMagicItemsCatalogFamily.Nodachi;
        }

        private static int MarkerCount(BlueprintItemWeapon weapon)
        {
            return weapon == null || weapon.Type == null ||
                weapon.Type.ComponentsArray == null ? 0 :
                weapon.Type.ComponentsArray.OfType<
                    FirearmDefinitionComponent>().Count();
        }
    }
}
