using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Loot;
using KingmakerGunslinger.Acquisition;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Firearms
{
    /// <summary>
    /// The shops that sell the double-barreled firearms: one of each at Oleg's, one of each and of each +1 at the capital
    /// blacksmith, and the same at the Honest Guy of the standalone Beneath the Stolen Lands. The Honest Guy of the campaign
    /// keeps the short list the owner chose. The higher bonuses come with Better Vendors, like those of every other firearm.
    /// The rows are added before any save is loaded. A merchant who already has stock in a save gets them through the game's own
    /// comparison of known items, once, so buying one never brings it back.
    /// </summary>
    internal static class DoubleBarreledStock
    {
        internal const int Copies = 1;
        internal static string Status { get; private set; } = "pending";

        private sealed class Change
        {
            internal BlueprintSharedVendorTable Table;
            internal BlueprintComponent[] Before;
        }

        /// <summary>The symbols offered at one table, in order.</summary>
        internal static string[] Offer(string tableGuid)
        {
            if (tableGuid == OlegFirearmVendorBlueprints.TableGuid) return DoubleBarreledCatalog.EarlyStock;
            return tableGuid == CapitalVendorBlueprints.TableGuid || tableGuid == BeneathStolenLandsVendorBlueprints.StandaloneHonestGuyTableGuid
                ? DoubleBarreledCatalog.LaterStock : new string[0];
        }

        /// <summary>All tables or none. With the Gunslinger module off every row of these firearms is taken out.</summary>
        internal static void Publish(LibraryScriptableObject library, DoubleBarreledFamily[] families, bool offered, ModLogger logger)
        {
            var items = new Dictionary<string, BlueprintItem>(StringComparer.Ordinal);
            foreach (DoubleBarreledFamily family in families)
            {
                items.Add(DoubleBarreledCatalog.ItemSymbol(family.Kind), family.Weapon.Item);
                foreach (ProgressionWeaponBlueprintEntry magic in family.Magic) items.Add(magic.Spec.Symbol, magic.Item);
            }
            BlueprintItem[] owned = items.Values.ToArray();
            var changed = new List<Change>();
            var report = new List<string>();
            try
            {
                foreach (KeyValuePair<string, string> target in new[] {
                    new KeyValuePair<string, string>(OlegFirearmVendorBlueprints.TableGuid, OlegFirearmVendorBlueprints.ExpectedTableName),
                    new KeyValuePair<string, string>(CapitalVendorBlueprints.TableGuid, CapitalVendorBlueprints.ExpectedTableName),
                    new KeyValuePair<string, string>(BeneathStolenLandsVendorBlueprints.StandaloneHonestGuyTableGuid, BeneathStolenLandsVendorBlueprints.ExpectedNames[0]) })
                {
                    BlueprintScriptableObject found;
                    if (!library.BlueprintsByAssetId.TryGetValue(target.Key, out found) &&
                        target.Key == BeneathStolenLandsVendorBlueprints.StandaloneHonestGuyTableGuid)
                    {
                        report.Add(target.Value + "=not installed");
                        continue;
                    }
                    BlueprintSharedVendorTable table = found as BlueprintSharedVendorTable;
                    if (table == null || table.name != target.Value)
                        throw new InvalidOperationException("The vendor table " + target.Value + " is not the expected one.");
                    BlueprintItem[] stock = offered ? Offer(target.Key).Select(symbol => items[symbol]).ToArray() : new BlueprintItem[0];
                    BlueprintComponent[] before = table.ComponentsArray ?? Array.Empty<BlueprintComponent>();
                    VendorCatalogPublication<BlueprintComponent> publication = VendorCatalogPublication<BlueprintComponent>.NormalizeOwned(before, owned, stock,
                        stock.Select(item => Copies).ToArray(), row => CapitalVendorBlueprints.ReadItem(row as LootItemsPackFixed),
                        row => CapitalVendorBlueprints.ReadCount((LootItemsPackFixed)row), (item, count) =>
                        {
                            LootItemsPackFixed row = CapitalVendorBlueprints.CreateFixedEntry(item, count);
                            row.name = "$KMG_DoubleBarreledStock_" + item.name;
                            return row;
                        });
                    report.Add(target.Value + "=" + stock.Length);
                    if (!publication.Changed) continue;
                    changed.Add(new Change { Table = table, Before = before });
                    table.ComponentsArray = publication.Published;
                }
                Status = "ready: " + string.Join(", ", report.ToArray());
                logger.Info("acquisition", "double-barreled-stock.published", Status);
            }
            catch (Exception exception)
            {
                foreach (Change change in changed) change.Table.ComponentsArray = change.Before;
                Status = "failed: " + exception.GetType().Name;
                logger.Failure("acquisition", "double-barreled-stock.failed",
                    "No shop sells double-barreled firearms. Those already owned work, and every other stock is unchanged.", exception);
            }
        }
    }
}
