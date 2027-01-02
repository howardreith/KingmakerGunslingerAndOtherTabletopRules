namespace KingmakerGunslinger.Firearms
{
    /// <summary>The fixed facts of the two double-barreled firearms: identities, table values and texts.</summary>
    internal static class DoubleBarreledCatalog
    {
        internal static readonly FirearmKind[] Kinds = { FirearmKind.DoubleBarreledPistol, FirearmKind.DoubleBarreledMusket };

        /// <summary>What Oleg sells: one plain firearm of each kind.</summary>
        internal static readonly string[] EarlyStock = { ItemSymbol(Kinds[0]), ItemSymbol(Kinds[1]) };
        /// <summary>What the capital blacksmith and the standalone Honest Guy sell: one plain and one +1 of each kind.</summary>
        internal static readonly string[] LaterStock = { ItemSymbol(Kinds[0]), ItemSymbol(Kinds[1]), PlusOneSymbol(Kinds[0]), PlusOneSymbol(Kinds[1]) };

        internal static string WeaponTypeSymbol(FirearmKind kind) { return "KMG.Firearms." + kind + "WeaponType"; }
        internal static string ItemSymbol(FirearmKind kind) { return "KMG.Firearms." + kind + "Item"; }
        internal static string PlusOneSymbol(FirearmKind kind) { return "KMG.Firearms." + kind + "Plus1Item"; }
        internal static string TrainingSymbol(FirearmKind kind) { return "KMG.Classes.GunTraining" + kind; }
        internal static string FocusSymbol(FirearmKind kind) { return "KMG.Feats.WeaponFocus" + kind; }
        internal static string RapidReloadSymbol(FirearmKind kind) { return "KMG.Feats.RapidReload" + kind; }

        /// <summary>The early firearm table: damage for a Medium wielder, ×4, hands, price and weight.</summary>
        internal static ProductionFirearmWeaponSpec Spec(FirearmKind kind)
        {
            return kind == FirearmKind.DoubleBarreledPistol
                ? new ProductionFirearmWeaponSpec("double-barreled-pistol", "Double-Barreled Pistol", FirearmDefinitions.CreateDoubleBarreledPistol(),
                    1, 8, 4, false, 1750, 5f, true, ProductionFirearmAcquisitionRole.OrdinaryCampaignCraftingBase)
                : new ProductionFirearmWeaponSpec("double-barreled-musket", "Double-Barreled Musket", FirearmDefinitions.CreateDoubleBarreledMusket(),
                    1, 12, 4, true, 2500, 11f, true, ProductionFirearmAcquisitionRole.OrdinaryCampaignCraftingBase);
        }

        internal const string TrainingText =
            "Choose one type of firearm (pistol, musket, blunderbuss, double-barreled pistol or double-barreled musket). Add your Dexterity modifier to damage with that type. If the weapon breaks, its misfire value increases by 2 instead of 4. You can choose each type only once.\n\n" +
            "You choose at levels 5, 9, 13 and 17. A Mysterious Stranger chooses at levels 9, 13 and 17. Pistolero and Musket Master replace it with Pistol Training or Musket Training at levels 5, 9, 13 and 17.";

        internal const string RapidReloadText =
            "Choose a firearm type you are proficient with. Reloading the chosen weapon takes a move action for a pistol or double-barreled pistol, or a standard action for a musket, blunderbuss or double-barreled musket. Each reload fills one barrel.";
    }
}
