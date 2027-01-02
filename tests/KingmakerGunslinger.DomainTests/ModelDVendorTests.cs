using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using KingmakerGunslinger.Acquisition;
using KingmakerGunslinger.FeatureModules;

namespace KingmakerGunslinger.DomainTests
{
    internal static class ModelDVendorTests
    {
        private sealed class Item { internal readonly string Name; internal Item(string name) { Name = name; } }
        private sealed class Row
        {
            internal readonly Item Item; internal readonly int Count;
            internal Row(Item item, int count) { Item = item; Count = count; }
        }
        private static VendorCatalogPublication<Row> Normalize(Row[] rows, Item[] owned,
            Item[] wanted, int[] counts, Func<Item, int, Row> factory = null)
        {
            return VendorCatalogPublication<Row>.NormalizeOwned(rows, owned, wanted, counts,
                row => row.Item, row => row.Count, factory ?? ((item, count) => new Row(item, count)));
        }
        internal static void PreviousStockShape()
        {
            var old = new Item("mundane"); var wanted = new Item("plus1");
            var native = new Row(new Item("native"), 8);
            var rows = new[] { native, new Row(old, 1), new Row(wanted, 17) };
            var tx = Normalize(rows, new[] { old, wanted }, new[] { wanted }, new[] { 1 });
            Assertions.Equal(2, tx.Published.Length, "Retired stock removed.");
            Assertions.True(ReferenceEquals(native, tx.Published[0]), "Native identity/order.");
            Assertions.Equal(1, tx.Published[1].Count, "Requested stock count.");
            Assertions.Equal(3, rows.Length, "Input snapshot unchanged.");
        }
        internal static void ExactIdentityPreservesForeignNames()
        {
            var owned = new Item("Pistol"); var foreign = new Row(new Item("Pistol"), 41);
            var tx = Normalize(new[] { foreign }, new[] { owned }, new[] { owned }, new[] { 1 });
            Assertions.True(ReferenceEquals(foreign, tx.Published[0]), "Display-name collision is foreign.");
            Assertions.Equal(41, foreign.Count, "Foreign quantity.");
        }
        internal static void NativeNonItemComponentsSurvive()
        {
            var owned = new Item("ammo"); var native = new Row(null, 0);
            var tx = Normalize(new[] { native }, new[] { owned }, new[] { owned }, new[] { 50 });
            Assertions.True(ReferenceEquals(native, tx.Published[0]), "Native metadata row survives.");
        }
        internal static void DuplicateOwnedRowsCollapse()
        {
            var item = new Item("ammo");
            var tx = Normalize(new[] { new Row(item, 50), new Row(item, 50) },
                new[] { item }, new[] { item }, new[] { 50 });
            Assertions.Equal(1, tx.Published.Length, "Duplicate paths normalize to one row.");
        }
        internal static void IncorrectQuantityIsRepaired()
        {
            var item = new Item("ammo");
            var tx = Normalize(new[] { new Row(item, 1) }, new[] { item }, new[] { item }, new[] { 200 });
            Assertions.Equal(200, tx.Published.Single().Count, "Capital quantity repaired.");
        }
        internal static void ModuleDisabledRemovesOnlyOwned()
        {
            var item = new Item("ammo"); var foreign = new Row(new Item("foreign"), 23);
            var tx = Normalize(new[] { new Row(item, 50), foreign }, new[] { item }, new Item[0], new int[0]);
            Assertions.True(tx.Published.Length == 1 && ReferenceEquals(foreign, tx.Published[0]), "Disabled cleanup.");
        }
        internal static void EnableDisableEnable()
        {
            var item = new Item("ammo"); var native = new Row(new Item("native"), 3);
            var first = Normalize(new[] { native }, new[] { item }, new[] { item }, new[] { 50 });
            var off = Normalize(first.Published, new[] { item }, new Item[0], new int[0]);
            var next = Normalize(off.Published, new[] { item }, new[] { item }, new[] { 50 });
            Assertions.Equal(2, next.Published.Length, "No duplicate after reenable.");
            Assertions.True(ReferenceEquals(native, next.Published[0]), "Native survives every phase.");
        }
        internal static void RepeatedInitializationPreservesReferences()
        {
            var item = new Item("ammo"); var row = new Row(item, 50);
            var tx = Normalize(new[] { row }, new[] { item }, new[] { item }, new[] { 50 });
            Assertions.False(tx.Changed, "Exact table is not rewritten.");
            Assertions.True(ReferenceEquals(row, tx.Published[0]), "Exact row reference retained.");
        }
        internal static void RollbackRestoresPreviousShape()
        {
            var item = new Item("ammo"); var row = new Row(item, 9);
            var tx = Normalize(new[] { row }, new[] { item }, new[] { item }, new[] { 50 });
            Assertions.True(ReferenceEquals(row, tx.Rollback().Single()), "Original wrong-count row restored exactly.");
            Assertions.Throws<InvalidOperationException>(() => tx.Rollback(), "Rollback cannot be replayed.");
        }
        internal static void PublicationArraysAreDefensive()
        {
            var item = new Item("ammo"); var tx = Normalize(new Row[0], new[] { item }, new[] { item }, new[] { 50 });
            tx.Published[0] = null;
            Assertions.True(tx.Published[0] != null, "Caller cannot corrupt stored transaction.");
        }
        internal static void NullCatalogFailsClosed()
        {
            var item = new Item("ammo");
            Assertions.Throws<InvalidOperationException>(() => Normalize(new Row[] { null }, new[] { item }, new[] { item }, new[] { 50 }), "Null row conflict.");
        }
        internal static void DuplicateReferenceFailsClosed()
        {
            var item = new Item("ammo"); var row = new Row(item, 50);
            Assertions.Throws<InvalidOperationException>(() => Normalize(new[] { row, row }, new[] { item }, new[] { item }, new[] { 50 }), "Aliased component conflict.");
        }
        internal static void DesiredIdentityMustBeUniqueAndOwned()
        {
            var item = new Item("ammo"); var other = new Item("foreign");
            Assertions.Throws<InvalidOperationException>(() => Normalize(new Row[0], new[] { item }, new[] { item, item }, new[] { 1, 1 }), "Duplicate desired item.");
            Assertions.Throws<InvalidOperationException>(() => Normalize(new Row[0], new[] { item }, new[] { other }, new[] { 1 }), "Foreign desired item.");
        }
        internal static void InvalidCountsFailClosed()
        {
            var item = new Item("ammo");
            foreach (int count in new[] { 0, -1 })
                Assertions.Throws<InvalidOperationException>(() => Normalize(new Row[0], new[] { item }, new[] { item }, new[] { count }), "Nonpositive count.");
            Assertions.Throws<InvalidOperationException>(() => Normalize(new Row[0], new[] { item }, new[] { item }, new int[0]), "Count length mismatch.");
        }
        internal static void FactoryRoundtripFailsBeforePublication()
        {
            var item = new Item("ammo"); var row = new Row(new Item("native"), 5); var rows = new[] { row };
            Assertions.Throws<InvalidOperationException>(() => Normalize(rows, new[] { item }, new[] { item }, new[] { 50 }, (i, c) => new Row(i, 1)), "Bad native factory.");
            Assertions.True(rows.Length == 1 && ReferenceEquals(row, rows[0]), "No partial mutation.");
        }
        internal static void FactoryExceptionLeavesInputUntouched()
        {
            var item = new Item("ammo"); var row = new Row(new Item("native"), 5); var rows = new[] { row };
            Assertions.Throws<InvalidOperationException>(() => Normalize(rows, new[] { item }, new[] { item }, new[] { 50 }, (i, c) => { throw new InvalidOperationException("injected"); }), "Factory fault.");
            Assertions.True(ReferenceEquals(row, rows.Single()), "No mutation on factory fault.");
        }
        internal static void OlegExactFiveContract()
        {
            string source = Source("Blueprints/OlegFirearmVendorBlueprints.cs");
            string stock = Slice(source, "BlueprintItem[] stocked =", "BlueprintItem[] items =");
            foreach (string item in new[] { "firearms.Pistol.Item", "firearms.Musket.Item", "firearms.Blunderbuss.Item", "ammunition.BlackPowder", "ammunition.LeadBall" })
                Assertions.Equal(1, stock.Split(new[] { item }, StringSplitOptions.None).Length - 1, "Singular Oleg row: " + item);
            foreach (string excluded in new[] { "PaperCartridge", "GunsmithKit", "magicFirearms", "Plus1", "Progression", "Named" })
                Assertions.False(stock.Contains(excluded), "Oleg excluded stock: " + excluded);
            Assertions.True(source.Contains("1, 1, 1, AmmunitionCount, AmmunitionCount") && source.Contains("AmmunitionCount = 50"), "Oleg quantities.");
        }
        internal static void CapitalExactSevenAndRegionalRetirement()
        {
            string source = Source("Blueprints/CapitalVendorBlueprints.cs");
            string stock = Slice(source, "BlueprintItem[] gunslingerItems =", "int[] gunslingerCounts =");
            Assertions.Equal(3, stock.Split(new[] { "Plus1Symbol" }, StringSplitOptions.None).Length - 1, "Three +1 firearms.");
            foreach (string excluded in new[] { "firearms.Pistol", "firearms.Musket", "firearms.Blunderbuss", "easternWeapons", "elvenBranchedSpears" })
                Assertions.False(stock.Contains(excluded), "Capital excluded stock: " + excluded);
            foreach (string owned in new[] { ".Concat(easternWeapons.Entries", ".Concat(elvenBranchedSpears.Entries" })
                Assertions.True(source.Contains(owned), "Retired generic identities cleaned even with module off.");
            Assertions.True(source.Contains("AmmunitionCount = 200"), "Capital ammo count.");
        }
        internal static void BokkenExactThreeNoKit()
        {
            string source = Source("Blueprints/BokkenFirearmSupplyVendorBlueprints.cs");
            string stock = Slice(source, "BlueprintItem[] stocked =", "BlueprintItem[] items =");
            Assertions.Equal(3, stock.Split(new[] { "ammunition." }, StringSplitOptions.None).Length - 1, "Three ammunition rows.");
            Assertions.False(stock.Contains("Kit") || stock.Contains("firearms"), "No kit/firearms.");
            Assertions.True(source.Contains("AmmunitionCount = 100") && Slice(source, "BlueprintItem[] owned =", "BlueprintItem[] stocked =").Contains("supplies.GunsmithKit"), "Retired kit remains owned.");
        }
        internal static void ModuleCombinationsAndIndependentOleg()
        {
            for (int flags = 0; flags < 8; flags++)
            {
                bool guns = (flags & 1) != 0, east = (flags & 2) != 0, spear = (flags & 4) != 0;
                var config = new FeatureModuleConfiguration(guns, false, false, false, spear, east, false, false, false, false, false, false, false);
                var plan = new FeatureModulePublicationPlan(config);
                Assertions.Equal(guns, plan.CapitalGunslingerStock, "Independent firearm gate.");
                Assertions.Equal(east, plan.EasternWeaponCommerce, "Eastern gate.");
                Assertions.Equal(spear, plan.ElvenBranchedSpearCommerce, "Spear gate.");
            }
            string boot = Source("Bootstrap/BlueprintBootstrap.cs");
            string oleg = Slice(boot, "OlegFirearmVendorBlueprints.Publish(", "bokkenSupplyPublication =");
            Assertions.True(oleg.Contains("publicationPlan.CapitalGunslingerStock"), "Oleg uses independent Gunslinger gate.");
            Assertions.False(oleg.Contains("EasternWeaponCommerce") || oleg.Contains("ElvenBranchedSpearCommerce"), "No foreign module dependency.");
        }
        // Byte-normalized baseline contracts supplement the native table runtime
        // observations; they are not presented as gameplay or tooltip evidence.
        internal static void RegionalEasternAndNamedLootUnchanged()
        {
            // Owner-authorized refresh (2026-11-23, v0.0.195 release): Sprint 6 D1 (LIM-01, 634a6efdd3) deliberately
            // rewrote only comments in this file; vendor data unchanged.
            // Owner-requested refresh (2026-12-13): the campaign Tenebrous Depths Honest Guy stocks no Eastern weapons.
            AssertHash(Slice(Source("Blueprints/EasternWeaponCampaignBlueprints.cs"), "private static readonly EasternVendorSpec[] Vendors", "private static readonly EasternLootSpec[] Loot"), "fd3f3e6c988d44d121fd98168e7f19d8f218dd934eaa2dea74f821ac4202f0f7", "Eastern merchant contracts");
        }
        internal static void RegionalSpearsAndNamedLootUnchanged()
        {
            // Owner-authorized refresh (2026-11-23, v0.0.195 release): Sprint 6 D1 (LIM-01, 634a6efdd3) deliberately
            // rewrote only comments in this file; vendor data unchanged.
            // Owner-requested refresh (2026-12-10): Moonlit Fork moved from the Hodag Lair greatclub pile to the
            // adventurer's body, with its former-source record; vendor data unchanged.
            // Owner-requested refresh (2026-12-13): the campaign Tenebrous Depths Honest Guy keeps only the +1 cold
            // iron branched spear.
            AssertHash(Source("Blueprints/ElvenBranchedSpearCampaignBlueprints.cs"), "7e84d9fbf29046efede43544b2141411856640a5683962bb7ee1fcc51282d409", "Blueprints/ElvenBranchedSpearCampaignBlueprints.cs");
        }
        // Owner acquisition decision (2026-11-12). Domain tests cannot load the
        // Kingmaker vendor types, so this pins the spec data. The registered-table
        // behavior (zero owned rows, stale-row cleanup, idempotence and native
        // known-item reconciliation) is observed by observe-model-d-vendors.
        internal static void RegionalTradersPublishNoAuthoredMelee()
        {
            string eastern = Source("Blueprints/EasternWeaponCampaignBlueprints.cs");
            string spear = Source("Blueprints/ElvenBranchedSpearCampaignBlueprints.cs");
            foreach (string[] target in new[] {
                new[] { "f072a8f6889b5f345b7f4e7c74cb3e4c", "DireNarlmarchesVillageVendorTable" },
                new[] { "e5ab1fccf37c55f41a20a80c6ba6a460", "PitaxTownVendorTable" } })
            {
                Assertions.True(Flat(Spec(eastern, "new EasternVendorSpec(\"" + target[0] + "\"", "new EasternVendorSpec("))
                    .Contains("\"" + target[1] + "\",newEasternWeaponGenericKind[0],newEasternWeaponNamedKind[0],false,"),
                    "Eastern cleanup target lost its exact identity or regained stock: " + target[1]);
                Assertions.True(Flat(Spec(spear, "new VendorSpec(\"" + target[0] + "\"", "new VendorSpec("))
                    .Contains("\"" + target[1] + "\",newElvenBranchedSpearItemKind[0],null)"),
                    "Spear cleanup target lost its exact identity or regained stock: " + target[1]);
            }
            Assertions.True(Flat(Spec(eastern, "new EasternVendorSpec(\"f720440559fc00949900bfa1575196ac\"", "new EasternVendorSpec("))
                .Contains("\"C11_OlegVendorTable\",EarlyGenericKinds(),"), "Oleg keeps ordinary/masterwork Eastern stock.");
            Assertions.True(Spec(eastern, ".StandaloneHonestGuyTableGuid", "new EasternVendorSpec(").Contains("AllGenericKinds()"),
                "Standalone Honest Guy keeps every generic Eastern weapon.");
            Assertions.True(Spec(spear, ".StandaloneHonestGuyTableGuid", "new VendorSpec(").Contains("AllFoundationKinds()"),
                "Standalone Honest Guy keeps every generic spear.");
            // Owner request (2026-12-13): the campaign Tenebrous Depths Honest Guy stocks
            // no Eastern weapon and only the +1 cold iron branched spear.
            Assertions.True(Flat(Spec(eastern, ".CampaignHonestGuyTableGuid", "new EasternVendorSpec("))
                .Contains("ExpectedNames[2],newEasternWeaponGenericKind[0],newEasternWeaponNamedKind[0],true,"),
                "Campaign Honest Guy regained Eastern stock.");
            Assertions.True(Flat(Spec(spear, ".CampaignHonestGuyTableGuid", "new VendorSpec("))
                .Contains("ExpectedNames[2],new[]{ElvenBranchedSpearItemKind.PlusOneColdIron},null,true,"),
                "Campaign Honest Guy spear stock is not exactly the +1 cold iron spear.");
        }
        private static string Spec(string source, string start, string next)
        {
            int a = source.IndexOf(start, StringComparison.Ordinal);
            Assertions.True(a >= 0, "Vendor spec not found: " + start);
            int b = source.IndexOf(next, a + 1, StringComparison.Ordinal);
            Assertions.True(b > a, "Vendor spec end not found: " + start);
            return source.Substring(a, b - a);
        }
        private static string Flat(string value)
        { return new string(value.Where(c => !char.IsWhiteSpace(c)).ToArray()); }
        internal static void BtslUnchanged()
        {
            // Owner-requested refresh (2026-12-13): the campaign Tenebrous Depths Honest Guy keeps only the +1 Blunderbuss.
            AssertHash(Source("Blueprints/BeneathStolenLandsVendorBlueprints.cs"), "acee7d509fad5ddbead8daa5782158f5d610ddd239f785609b4fed8fa3d94396", "Blueprints/BeneathStolenLandsVendorBlueprints.cs");
        }
        internal static void BetterVendorsCatalogScheduleAndLedgerUnchanged()
        {
            AssertHash(Source("Acquisition/BetterVendors/BetterVendorsCompatibilityCoordinator.cs"), "8c8c04a6af738f82ecc959be9aecc971c1133236c73fd1927684b5e5aee08ab3", "Acquisition/BetterVendors/BetterVendorsCompatibilityCoordinator.cs");
            AssertHash(Source("Acquisition/BetterVendors/BetterVendorsContract.cs"), "073400a9fe1a7e66d9abac00fface3c1dddb603cb7c33257aa255c32d8510277", "Acquisition/BetterVendors/BetterVendorsContract.cs");
            AssertHash(Source("Acquisition/BetterVendors/BetterVendorsGrantPlanner.cs"), "31b065130f25db61efd1a4fbd8980628ba142ebcfab8646ae0052024a743d3e4", "Acquisition/BetterVendors/BetterVendorsGrantPlanner.cs");
            AssertHash(Source("Acquisition/BetterVendors/BetterVendorsIntegrationStatus.cs"), "01f2b569d2cf762a4aa6fa680f0ad23a830e21e92dd21be2e67709f8aa1355e6", "Acquisition/BetterVendors/BetterVendorsIntegrationStatus.cs");
            AssertHash(Source("Acquisition/BetterVendors/BetterVendorsProgressionSchedule.cs"), "448c2276f793fc2a354c56247ee5cf1b7019875ba62107ebcfe30ba6e73375cb", "Acquisition/BetterVendors/BetterVendorsProgressionSchedule.cs");
            AssertHash(Source("Acquisition/BetterVendors/BetterVendorsStockPass.cs"), "3b55cf34db699fb0d20596420a62d4cc0d53d2df701e526bae25cf8a23daef2b", "Acquisition/BetterVendors/BetterVendorsStockPass.cs");
            AssertHash(Source("Acquisition/BetterVendors/BetterVendorsStockRuntime.cs"), "7b6459fc023d53f7c794f8aecd99962fde9eb940a60008b546240c1325046bbb", "Acquisition/BetterVendors/BetterVendorsStockRuntime.cs");
            AssertHash(Source("Acquisition/BetterVendors/UnitPartBetterVendorsProgressionGrants.cs"), "6c2936212b2d760adc1a79be23d32b1479d808b667436fb4e8803cd5f81dff17", "Acquisition/BetterVendors/UnitPartBetterVendorsProgressionGrants.cs");
        }
        internal static void SalesmanNamedLootAndStarterUnchanged()
        {
            AssertHash(Source("Blueprints/SkeletalSalesmanBlueprints.cs"), "6af87ceb9f6b3b7300311a66d177b1aec69157ac291910d2545a2d2102169cdd", "Blueprints/SkeletalSalesmanBlueprints.cs");
            WeaponFindabilityTests.EveryActiveTargetIsExcludedFromOwnCleanup();
            // Owner-authorized refresh (2026-12-14, Gun Chemist mission section 3, owner and Pro review of PR #284): the
            // starter transaction is shared by the Gunslinger and the Gun Chemist. The level-up and respec transition
            // counts the first qualifying level (Gunslinger level + Gun Chemist Alchemist level), a first-time 0-to-N
            // respec into Gun Chemist reaches the grant or receipt reconciliation (review F8), and a pure level-1 Gun
            // Chemist is observed on the committed-creation path without suppressing its class's native items. The common
            // inventory, ownership and receipt implementation is unchanged. Behavioral regression:
            // gun-chemist.starter-shared-once, gun-chemist.starter-first-qualifying-transition and the
            // gun-chemist-class-features native starter checks.
            // Refreshed 2027-01-01 for the choice of a starting firearm. The owner's Gunslinger expansion brief (sprint GS02)
            // names this transaction as the place to change. Two read-only questions were added (has this character had the
            // starter; is it being handed out now), and a failed grant also takes the chosen feature back. Inventory, ownership
            // and receipt code is unchanged. Listed for the owner's acceptance in the review record.
            AssertHash(Source("Gunsmithing/GunslingerStartingFirearmGrantTransaction.cs"), "aaa0ac1ab6304b9eb036816ed18974d39a3c9f159641a48223ea3dfce9161076", "Gunsmithing/GunslingerStartingFirearmGrantTransaction.cs");
        }
        internal static void ItemIdentityEconomicsEnchantmentsAndCraftingUnchanged()
        {
            // Owner-authorized refresh (2026-11-20, v0.0.192 release): RISK-01 / S4 T5
            // (0c0a211e62) deliberately added the legacy Advanced Revolver containment to this file.
            // Owner-authorized refresh (2026-11-22, v0.0.194 release): PR #199 deliberately reads authored
            // (stored) item weight instead of the Bag of Tricks-patched Weight getters in this file and in the
            // MagicFirearm, BasicAmmunition, EasternWeapon and ElvenBranchedSpear pins below.
            // PR #295 rewrote only description and flavor strings in the seven firearm, ammunition,
            // gunsmithing and weapon files below (reviewed as player text). Identity and economics are unchanged.
            // GS04, 2027-01-01 (owner's brief for the Gunslinger expansion): one added method registers the double-barreled pistol
            // and musket, and their description is added. The five released firearms are built by the same unchanged code.
            // Listed for the owner's acceptance in the review record.
            AssertHash(Source("Blueprints/ProductionFirearmBlueprints.cs"), "a735ae6de52d4f5a3964ad3445d4a2ea7a1fdaf45b5a7e96c7d4bd98dee048e8", "Blueprints/ProductionFirearmBlueprints.cs");
            AssertHash(Source("Blueprints/MagicFirearmBlueprints.cs"), "e5f99006a20e81a0e93d371bb5c5747f4677f8867a026d198581e709299b87c4", "Blueprints/MagicFirearmBlueprints.cs");
            AssertHash(Source("Blueprints/BasicAmmunitionBlueprints.cs"), "501401eeef5d44447a5886a781125dee93c58df80d37ad4753c2049e52224438", "Blueprints/BasicAmmunitionBlueprints.cs");
            // Gun Chemist E2 updates only localized four-recipe descriptions in these two pinned sources.
            AssertHash(Source("Blueprints/GunsmithingSupplyBlueprints.cs"), "bc1a53838a0111c3ad97b40c225e69c1b5304fcf9d64d77af338b6412d12eb74", "Blueprints/GunsmithingSupplyBlueprints.cs");
            AssertHash(Source("Blueprints/GunsmithingCraftingBlueprints.cs"), "3ff48d6e03a048eb8f381d35f578afd3b26b94a9d17fedb50e940069e753913a", "Blueprints/GunsmithingCraftingBlueprints.cs");
            AssertHash(Source("Blueprints/EasternWeaponBlueprints.cs"), "197fb470e6477108b7fce3e68be0aa52a490aac0f9dbd8bbe5c0291ccfc9860b", "Blueprints/EasternWeaponBlueprints.cs");
            // Owner-authorized refresh (2026-11-22, v0.0.193 release): PR #195 deliberately configures the owned
            // spear's profile explicitly and validates its effective values in this file.
            AssertHash(Source("Blueprints/ElvenBranchedSpearBlueprints.cs"), "fb2e1f754e58b9198493fbabc83abcf13cfefbfdc916decc5380c06860e6877a", "Blueprints/ElvenBranchedSpearBlueprints.cs");
        }
        private static void AssertHash(string source, string expected, string path)
        {
            using (var sha = SHA256.Create())
                Assertions.Equal(expected, BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(source.Replace("\r\n", "\n")))).Replace("-", "").ToLowerInvariant(), "Protected baseline contract: " + path);
        }
        private static string Source(string path)
        { return File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "src", "KingmakerGunslinger", path)).Replace("\r\n", "\n"); }
        private static string Slice(string source, string start, string end)
        { int a = source.IndexOf(start, StringComparison.Ordinal); int b = source.IndexOf(end, a, StringComparison.Ordinal); return source.Substring(a, b - a); }
    }
}
