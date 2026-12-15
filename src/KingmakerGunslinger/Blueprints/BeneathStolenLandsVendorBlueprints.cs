using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Loot;
using KingmakerGunslinger.Acquisition;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Blueprints
{
    internal sealed class BeneathStolenLandsVendorPublication
    {
        private readonly List<CapitalVendorPublication> _tables;
        internal BeneathStolenLandsVendorPublication(List<CapitalVendorPublication> tables)
        { _tables = tables; }
        internal void Validate() { foreach (var table in _tables) table.Validate(); }
        internal void Rollback() { for (int i = _tables.Count - 1; i >= 0; i--) _tables[i].Rollback(); }
        internal int Count { get { return _tables.Count; } }
        internal bool ContainsExact(BlueprintItem item)
        { return _tables.Any(table => table.ContainsExact(item)); }
        internal int CountPublishedRows(BlueprintItem item)
        {
            return _tables.Sum(table => table.CountPublishedRows(item));
        }
    }

    internal static class BeneathStolenLandsVendorBlueprints
    {
        internal const string StandaloneHonestGuyTableGuid = "a6bae621a7bd96b4fb3c1511cd2f9fac";
        internal const string StandaloneXellirenTableGuid = "08e090bb2038e3d47be56d8752d5dcaf";
        internal const string CampaignHonestGuyTableGuid = "45f027c06962df249b8c014a4b4e95e3";
        internal const string CampaignXellirenTableGuid = "420f1da6c2523f64eba810b9b484f60f";
        internal static readonly string[] TableGuids = {
            StandaloneHonestGuyTableGuid, StandaloneXellirenTableGuid,
            CampaignHonestGuyTableGuid, CampaignXellirenTableGuid };
        internal static readonly string[] ExpectedNames = {
            "RogueLike_NPCVendorTable", "RogueLike_DragonVendorTable",
            "DLC3_VendorFirstTable", "DLC3_VendorSecondTable" };

        internal static bool IsHonestGuyTable(string guid)
        {
            return string.Equals(guid, StandaloneHonestGuyTableGuid,
                    StringComparison.Ordinal) ||
                string.Equals(guid, CampaignHonestGuyTableGuid,
                    StringComparison.Ordinal);
        }

        internal static bool IsCampaignTable(string guid)
        {
            return string.Equals(guid, CampaignHonestGuyTableGuid,
                    StringComparison.Ordinal) ||
                string.Equals(guid, CampaignXellirenTableGuid,
                    StringComparison.Ordinal);
        }

        internal static bool IsXellirenTable(string guid)
        {
            return string.Equals(guid, StandaloneXellirenTableGuid,
                    StringComparison.Ordinal) ||
                string.Equals(guid, CampaignXellirenTableGuid,
                    StringComparison.Ordinal);
        }

        internal static BeneathStolenLandsVendorPublication Publish(
            LibraryScriptableObject library, ProductionFirearmBlueprintCatalog firearms,
            MagicFirearmBlueprintCatalog magicFirearms,
            BasicAmmunitionBlueprintSet ammunition, BlueprintItem repairKit,
            GunsmithingSupplyBlueprintSet supplies, ModLogger logger)
        {
            BlueprintItem[] equipment = { firearms.Pistol.Item, firearms.Musket.Item,
                firearms.Blunderbuss.Item,
                magicFirearms.Require(MagicFirearmBlueprints.PistolPlus1Symbol).Item,
                magicFirearms.Require(MagicFirearmBlueprints.MusketPlus1Symbol).Item,
                magicFirearms.Require(MagicFirearmBlueprints.BlunderbussPlus1Symbol).Item };
            int[] equipmentCounts = { 1, 1, 1, 1, 1, 1 };
            // Owner request (2026-12-13): firearms are out of place in the main
            // campaign, so the campaign Tenebrous Depths Honest Guy keeps only the
            // +1 Blunderbuss. The standalone (roguelike) table keeps the full set.
            // Existing campaign saves are left to native known-item reconciliation
            // (owner decision): with stock history present, each removed row's
            // published quantity (one copy) is subtracted from his saved stock.
            BlueprintItem[] campaignEquipment = {
                magicFirearms.Require(MagicFirearmBlueprints.BlunderbussPlus1Symbol).Item };
            int[] campaignEquipmentCounts = { 1 };
            // The obsolete consumable Firearm Repair Kit and Firearm Overhaul Kit stay
            // in the owned set so previously injected rows are cleaned up, but only the
            // reusable Gunsmith's Kit remains offered.
            BlueprintItem[] support = { ammunition.BlackPowder,
                ammunition.LeadBall, ammunition.PaperCartridge,
                supplies.GunsmithKit };
            int[] supportCounts = { 200, 200, 200, 1 };
            BlueprintItem[] owned = firearms.Entries.Select(value =>
                (BlueprintItem)value.Item).Concat(magicFirearms.Entries.Select(value =>
                    (BlueprintItem)value.Item)).Concat(new BlueprintItem[] {
                        ammunition.BlackPowder, ammunition.LeadBall,
                        ammunition.PaperCartridge, repairKit,
                        supplies.OverhaulKit, supplies.GunsmithKit }).Distinct().ToArray();
            var publications = new List<CapitalVendorPublication>();
            try
            {
                for (int tableIndex = 0; tableIndex < TableGuids.Length; tableIndex++)
                {
                    string guid = TableGuids[tableIndex];
                    bool honestGuy = IsHonestGuyTable(guid);
                    bool campaign = IsCampaignTable(guid);
                    BlueprintItem[] items = honestGuy ? (campaign ? campaignEquipment :
                        equipment) : support;
                    int[] counts = honestGuy ? (campaign ? campaignEquipmentCounts :
                        equipmentCounts) : supportCounts;
                    BlueprintSharedVendorTable table = library.GetAllBlueprints()
                        .OfType<BlueprintSharedVendorTable>().SingleOrDefault(value =>
                            string.Equals(value.AssetGuid, guid, StringComparison.Ordinal));
                    if (table == null)
                    {
                        logger.Info("acquisition", "btsl-vendor.skipped-optional",
                            "SKIPPED_OPTIONAL_TABLE_ABSENT;guid=" + guid);
                        continue;
                    }
                    if (!string.Equals(table.name, ExpectedNames[tableIndex],
                        StringComparison.Ordinal))
                        throw new InvalidOperationException("BTSL vendor GUID resolved to unexpected table: " +
                            guid + "; observed=" + table.name + "; expected=" + ExpectedNames[tableIndex]);
                    BlueprintComponent[] existing = table.ComponentsArray ?? Array.Empty<BlueprintComponent>();
                    bool obsolete = existing.OfType<LootItemsPackFixed>().Any(component =>
                        owned.Contains(CapitalVendorBlueprints.ReadItem(component)) &&
                        !items.Contains(CapitalVendorBlueprints.ReadItem(component)));
                    bool exactCounts = items.Select((item, index) => existing
                        .OfType<LootItemsPackFixed>().Where(component => ReferenceEquals(
                            CapitalVendorBlueprints.ReadItem(component), item)).ToArray())
                        .Select((found, index) => found.Length == 1 &&
                            CapitalVendorBlueprints.ReadCount(found[0]) == counts[index])
                        .All(value => value);
                    CapitalVendorPublication publication;
                    if (!obsolete && exactCounts)
                        publication = CapitalVendorPublication.Unchanged(table, existing, items, counts);
                    else
                    {
                        BlueprintComponent[] retained = existing.Where(component =>
                        {
                            LootItemsPackFixed fixedEntry = component as LootItemsPackFixed;
                            return fixedEntry == null || !owned.Contains(
                                CapitalVendorBlueprints.ReadItem(fixedEntry));
                        }).ToArray();
                        BlueprintComponent[] additions = items.Select((item, index) =>
                            (BlueprintComponent)CapitalVendorBlueprints.CreateFixedEntry(item, counts[index])).ToArray();
                        VendorCatalogPublication<BlueprintComponent> transaction =
                            VendorCatalogPublication<BlueprintComponent>.CreateIntegrated(
                                retained, additions,
                                CapitalVendorBlueprints.ReadVendorSortKey);
                        table.ComponentsArray = transaction.Published;
                        publication = new CapitalVendorPublication(table, transaction,
                            items, counts, true, existing);
                    }
                    publication.Validate(); publications.Add(publication);
                }
                logger.Info("acquisition", "btsl-vendors.published",
                    "Published permanent equipment to Honest Guy (campaign: +1 Blunderbuss only) and support supplies to Xelliren across " +
                    publications.Count + " installed standalone/campaign BTSL vendor tables.");
                return new BeneathStolenLandsVendorPublication(publications);
            }
            catch
            {
                for (int i = publications.Count - 1; i >= 0; i--) publications[i].Rollback();
                throw;
            }
        }
    }
}
