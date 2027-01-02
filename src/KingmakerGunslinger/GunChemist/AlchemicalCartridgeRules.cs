using System;
using KingmakerGunslinger.Ammunition;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>The character's selected supply for future reloads (mission section 5). All off means the loose supply.</summary>
    internal enum SelectedCartridgeSupply
    {
        Loose = 0,
        Paper = 1,
        Flare = 2,
        DragonsBreath = 3,
        /// <summary>More than one supply toggle reads on (should be impossible: switching one on switches the others off).
        /// A reload then refuses rather than guessing which supply was meant.</summary>
        Ambiguous = 4,
        /// <summary>The Graveslinger's own Ghostbane Bullets.</summary>
        Ghostbane = 5
    }

    /// <summary>
    /// Pure rules for the two craft-only alchemical cartridges (mission sections 2 and 5): reference values, batch costs,
    /// the crafting refusal order, and the exclusive future-reload supply selection.
    /// </summary>
    internal static class AlchemicalCartridgeRules
    {
        internal const string SharedAllowance = "Each gunsmith can craft one batch per rest across all ammunition recipes.";

        internal static string FailureMessage(Exception failure)
        {
            return failure != null && failure.InnerException is AggregateException
                ? "Alchemical cartridge crafting and compensation both failed. Inventory and gold may have changed."
                : "Alchemical cartridge crafting failed. Check the transaction log for recovery details.";
        }

        internal const int BatchSize = 20;
        internal const int FlareReferenceValue = 10;
        internal const int DragonsBreathReferenceValue = 40;

        /// <summary>10% of the batch's reference value, rounded up: 20 gp for Flare, 80 gp for Dragon's Breath.</summary>
        internal static int BatchCost(int referenceValue)
        {
            return AmmunitionCraftingCostPolicy.ForBatch(referenceValue, BatchSize);
        }

        /// <summary>Null when crafting may proceed; otherwise the player-facing reason, in a fixed order.</summary>
        internal static string CraftRefusal(bool playerControlledPartyMember, bool hasGunsmithing, bool inCombat,
            bool consciousAndAble, bool alreadyCraftedThisRest, bool hasGunsmithKit, bool hasEnoughGold)
        {
            if (!playerControlledPartyMember) return "Only a party member you control can craft.";
            // Current ownership, read again at execution: a crafter who lost Gunsmithing after the order cannot craft.
            if (!hasGunsmithing) return "Requires the Gunsmithing feat.";
            if (inCombat) return "Cannot craft in combat.";
            if (!consciousAndAble) return "Cannot craft now.";
            if (alreadyCraftedThisRest) return "You can craft more ammunition after resting.";
            if (!hasGunsmithKit) return "Need a Gunsmith's Kit.";
            if (!hasEnoughGold) return "Not enough gold.";
            return null;
        }

        internal static SelectedCartridgeSupply Resolve(bool paperOn, bool flareOn, bool dragonsBreathOn, bool ghostbaneOn = false)
        {
            int count = (paperOn ? 1 : 0) + (flareOn ? 1 : 0) + (dragonsBreathOn ? 1 : 0) + (ghostbaneOn ? 1 : 0);
            if (count > 1) return SelectedCartridgeSupply.Ambiguous;
            if (paperOn) return SelectedCartridgeSupply.Paper;
            if (flareOn) return SelectedCartridgeSupply.Flare;
            if (dragonsBreathOn) return SelectedCartridgeSupply.DragonsBreath;
            if (ghostbaneOn) return SelectedCartridgeSupply.Ghostbane;
            return SelectedCartridgeSupply.Loose;
        }

        /// <summary>The reload profile for a selected supply, or null when the selection is ambiguous.</summary>
        internal static ReloadAmmunitionProfile ProfileFor(SelectedCartridgeSupply supply)
        {
            switch (supply)
            {
                case SelectedCartridgeSupply.Loose: return ReloadAmmunitionProfileCatalog.LooseBasic;
                case SelectedCartridgeSupply.Paper: return ReloadAmmunitionProfileCatalog.PaperCartridge;
                case SelectedCartridgeSupply.Flare: return ReloadAmmunitionProfileCatalog.FlareCartridge;
                case SelectedCartridgeSupply.DragonsBreath: return ReloadAmmunitionProfileCatalog.DragonsBreathCartridge;
                case SelectedCartridgeSupply.Ghostbane: return ReloadAmmunitionProfileCatalog.GhostbaneBullet;
                case SelectedCartridgeSupply.Ambiguous: return null;
                default: throw new ArgumentOutOfRangeException("supply");
            }
        }

        /// <summary>Switching one supply on switches the others off (mutual exclusion; all off is the loose supply).</summary>
        internal static bool MustSwitchOff(SelectedCartridgeSupply switchedOn, SelectedCartridgeSupply other)
        {
            return switchedOn != SelectedCartridgeSupply.Loose && switchedOn != SelectedCartridgeSupply.Ambiguous &&
                other != switchedOn && other != SelectedCartridgeSupply.Loose && other != SelectedCartridgeSupply.Ambiguous;
        }
    }
}
