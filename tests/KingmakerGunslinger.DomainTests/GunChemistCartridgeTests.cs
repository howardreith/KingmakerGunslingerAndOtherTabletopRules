using System;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.GunChemist;
using KingmakerGunslinger.Misfires;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>Gun Chemist effort 2: the two craft-only alchemical cartridges (mission sections 2 and 5).</summary>
    internal static class GunChemistCartridgeTests
    {
        internal static void ProfilesAreExact()
        {
            ReloadAmmunitionProfile flare = ReloadAmmunitionProfileCatalog.FlareCartridge;
            ReloadAmmunitionProfile dragon = ReloadAmmunitionProfileCatalog.DragonsBreathCartridge;
            Assertions.Equal("kmg.ammunition.flare-cartridge", flare.LoadedAmmunition.Value, "flare loaded identity");
            Assertions.Equal("kmg.ammunition.dragons-breath-cartridge", dragon.LoadedAmmunition.Value, "dragon identity");
            Assertions.Equal(ReloadAmmunitionSourceKind.FlareCartridge, flare.SourceKind, "flare source");
            Assertions.Equal(ReloadAmmunitionSourceKind.DragonsBreathCartridge, dragon.SourceKind, "dragon source");
            Assertions.Equal(1, flare.ReloadStepReduction, "flare one-step reload benefit");
            Assertions.Equal(1, dragon.ReloadStepReduction, "dragon one-step reload benefit");
            Assertions.True(flare.IsAlchemicalCartridge && dragon.IsAlchemicalCartridge, "both are alchemical cartridges");
            Assertions.False(ReloadAmmunitionProfileCatalog.PaperCartridge.IsAlchemicalCartridge, "paper is not");
            ReloadAmmunitionProfile resolved;
            Assertions.True(ReloadAmmunitionProfileCatalog.TryResolve(flare.LoadedAmmunition, out resolved) &&
                ReferenceEquals(resolved, flare), "flare resolves by its loaded identity");
            Assertions.True(ReloadAmmunitionProfileCatalog.TryResolve(dragon.LoadedAmmunition, out resolved) &&
                ReferenceEquals(resolved, dragon), "dragon resolves by its loaded identity");
        }

        internal static void CompatibilityIsDefinitionDriven()
        {
            ReloadAmmunitionProfile flare = ReloadAmmunitionProfileCatalog.FlareCartridge;
            ReloadAmmunitionProfile dragon = ReloadAmmunitionProfileCatalog.DragonsBreathCartridge;
            Assertions.True(flare.IsCompatible(FirearmDefinitions.CreateEarlyPistol()), "flare pistol");
            Assertions.True(flare.IsCompatible(FirearmDefinitions.CreateEarlyMusket()), "flare musket");
            Assertions.True(flare.IsCompatible(FirearmDefinitions.CreateEarlyBlunderbuss()), "flare blunderbuss");
            Assertions.False(flare.IsCompatible(FirearmDefinitions.CreateAdvancedRifle()), "no advanced flare");
            Assertions.True(dragon.IsCompatible(FirearmDefinitions.CreateEarlyBlunderbuss()), "dragon blunderbuss");
            Assertions.False(dragon.IsCompatible(FirearmDefinitions.CreateEarlyPistol()), "no dragon pistol");
            Assertions.False(dragon.IsCompatible(FirearmDefinitions.CreateEarlyMusket()), "no dragon musket");
            FirearmStateRules pistol = FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol());
            FirearmStateRules blunderbuss = FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyBlunderbuss());
            Assertions.True(pistol.IsCompatible(flare.LoadedAmmunition), "pistol state accepts flare");
            Assertions.False(pistol.IsCompatible(dragon.LoadedAmmunition), "pistol state refuses dragon");
            Assertions.True(blunderbuss.IsCompatible(dragon.LoadedAmmunition), "blunderbuss state accepts dragon");
        }

        internal static void MisfireAdjustmentIsPerKindAndReplacesPaper()
        {
            ReloadAmmunitionProfile flare = ReloadAmmunitionProfileCatalog.FlareCartridge;
            Assertions.Equal(2, flare.MisfireModifierFor(FirearmKind.Pistol), "flare +2 on a pistol");
            Assertions.Equal(2, flare.MisfireModifierFor(FirearmKind.Musket), "flare +2 on a musket");
            Assertions.Equal(1, flare.MisfireModifierFor(FirearmKind.Blunderbuss), "flare +1 on a blunderbuss");
            Assertions.Equal(0, ReloadAmmunitionProfileCatalog.DragonsBreathCartridge.MisfireModifierFor(
                FirearmKind.Blunderbuss), "dragon's breath has no threshold adjustment (its own two-die test)");
            int pistolFlare = EffectiveFirearmMisfireValuePolicy.Evaluate(1, FirearmCondition.Normal, false,
                flare.LoadedAmmunition, 0, 0, FirearmKind.Pistol);
            int blunderbussFlare = EffectiveFirearmMisfireValuePolicy.Evaluate(1, FirearmCondition.Normal, false,
                flare.LoadedAmmunition, 0, 0, FirearmKind.Blunderbuss);
            int pistolPaper = EffectiveFirearmMisfireValuePolicy.Evaluate(1, FirearmCondition.Normal, false,
                ReloadAmmunitionProfileCatalog.PaperCartridge.LoadedAmmunition, 0, 0, FirearmKind.Pistol);
            Assertions.Equal(3, pistolFlare, "pistol misfire 1 with flare is 3 (replaces paper, does not stack)");
            Assertions.Equal(2, blunderbussFlare, "blunderbuss misfire 1 with flare is 2");
            Assertions.Equal(2, pistolPaper, "paper unchanged at +1");
            Assertions.Equal(3, EffectiveFirearmMisfireValuePolicy.Evaluate(1, FirearmCondition.Normal, false,
                flare.LoadedAmmunition, 0, 0), "the kind-less overload uses the base +2");
        }

        internal static void CraftingCostsAndRefusals()
        {
            var failure = new InvalidOperationException("add");
            var both = new InvalidOperationException("compensation", new AggregateException(failure, new Exception("undo")));
            Assertions.True(AlchemicalCartridgeRules.FailureMessage(both).Contains("compensation both failed"),
                "a second exception must warn about incomplete compensation");
            Assertions.False(AlchemicalCartridgeRules.FailureMessage(failure).Contains("rolled back"),
                "no unconditional recovery claim");
            foreach (string text in new[] { "Each crafter", "one batch per rest", "basic ammunition", "Paper Cartridges",
                "Flare Cartridges", "Dragon's Breath Cartridges" })
                Assertions.True(AlchemicalCartridgeRules.SharedAllowance.Contains(text), "shared recipe text " + text);

            Assertions.Equal(20, AlchemicalCartridgeRules.BatchCost(AlchemicalCartridgeRules.FlareReferenceValue),
                "20 flare at 10 gp: 20 gp");
            Assertions.Equal(80, AlchemicalCartridgeRules.BatchCost(AlchemicalCartridgeRules.DragonsBreathReferenceValue),
                "20 dragon's breath at 40 gp: 80 gp");
            Assertions.Equal(80, 100 - AlchemicalCartridgeRules.BatchCost(AlchemicalCartridgeRules.FlareReferenceValue),
                "GC02: starting at 100 gp, Flare leaves 80 gp");
            Assertions.True(AlchemicalCartridgeRules.CraftRefusal(true, true, false, true, false, true, true) == null, "allowed");
            Assertions.Equal("Only a party member you control can craft.",
                AlchemicalCartridgeRules.CraftRefusal(false, true, false, true, false, true, true), "NPC or AI refused first");
            Assertions.Equal("Requires the Gunsmithing feat.",
                AlchemicalCartridgeRules.CraftRefusal(true, false, false, true, false, true, true),
                "a crafter who lost Gunsmithing is refused before anything is debited");
            Assertions.Equal("Cannot craft in combat.",
                AlchemicalCartridgeRules.CraftRefusal(true, true, true, true, false, true, true), "combat");
            Assertions.Equal("Cannot craft now.",
                AlchemicalCartridgeRules.CraftRefusal(true, true, false, false, false, true, true), "unconscious or unable");
            Assertions.Equal("Already crafted this rest.",
                AlchemicalCartridgeRules.CraftRefusal(true, true, false, true, true, true, true), "one batch per rest, shared");
            Assertions.Equal("Need a Gunsmith's Kit.",
                AlchemicalCartridgeRules.CraftRefusal(true, true, false, true, false, false, true), "kit");
            Assertions.Equal("Not enough gold.",
                AlchemicalCartridgeRules.CraftRefusal(true, true, false, true, false, true, false), "gold");
        }

        internal static void SupplySelectionIsExclusive()
        {
            Assertions.Equal(SelectedCartridgeSupply.Loose, AlchemicalCartridgeRules.Resolve(false, false, false), "all off");
            Assertions.Equal(SelectedCartridgeSupply.Paper, AlchemicalCartridgeRules.Resolve(true, false, false), "paper");
            Assertions.Equal(SelectedCartridgeSupply.Flare, AlchemicalCartridgeRules.Resolve(false, true, false), "flare");
            Assertions.Equal(SelectedCartridgeSupply.DragonsBreath, AlchemicalCartridgeRules.Resolve(false, false, true),
                "dragon's breath");
            Assertions.Equal(SelectedCartridgeSupply.Ambiguous, AlchemicalCartridgeRules.Resolve(true, true, false),
                "two on is ambiguous, never a guess");
            Assertions.True(AlchemicalCartridgeRules.ProfileFor(SelectedCartridgeSupply.Ambiguous) == null,
                "an ambiguous selection names no profile");
            Assertions.True(ReferenceEquals(ReloadAmmunitionProfileCatalog.LooseBasic,
                AlchemicalCartridgeRules.ProfileFor(SelectedCartridgeSupply.Loose)), "loose profile");
            Assertions.True(AlchemicalCartridgeRules.MustSwitchOff(SelectedCartridgeSupply.Flare, SelectedCartridgeSupply.Paper),
                "flare on switches paper off");
            Assertions.True(AlchemicalCartridgeRules.MustSwitchOff(SelectedCartridgeSupply.Paper,
                SelectedCartridgeSupply.DragonsBreath), "paper on switches dragon's breath off");
            Assertions.False(AlchemicalCartridgeRules.MustSwitchOff(SelectedCartridgeSupply.Flare, SelectedCartridgeSupply.Flare),
                "never itself");
        }

        internal static void FlareReloadDebitsOnlyFlare()
        {
            var inventory = new Inventory(5, 5, 5, 3, 2);
            var store = new StateStore(FirearmState.CreateEmpty());
            FirearmReloadResult result = new FirearmReloadTransactionService().TryReloadRounds(store, inventory,
                FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol()),
                ReloadAmmunitionProfileCatalog.FlareCartridge, 1);
            Assertions.True(result.Succeeded, "flare reload");
            Assertions.Equal(ReloadAmmunitionProfileCatalog.FlareCartridge.LoadedAmmunition,
                result.AfterState.LoadedAmmunition, "loaded flare identity");
            Assertions.Equal(2, inventory.Count(ReloadInventoryComponent.FlareCartridge), "one flare consumed");
            Assertions.Equal(5, inventory.Count(ReloadInventoryComponent.PaperCartridge), "no paper debit");
            Assertions.Equal(5, inventory.Count(ReloadInventoryComponent.LeadBall), "no loose debit");
            Assertions.Equal(2, inventory.Count(ReloadInventoryComponent.DragonsBreathCartridge), "no dragon debit");
        }

        internal static void DragonsBreathReloadDebitsOnlyDragonsBreath()
        {
            var inventory = new Inventory(5, 5, 5, 3, 2);
            var store = new StateStore(FirearmState.CreateEmpty());
            FirearmReloadResult result = new FirearmReloadTransactionService().TryReloadRounds(store, inventory,
                FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyBlunderbuss()),
                ReloadAmmunitionProfileCatalog.DragonsBreathCartridge, 1);
            Assertions.True(result.Succeeded, "dragon reload");
            Assertions.Equal(1, inventory.Count(ReloadInventoryComponent.DragonsBreathCartridge), "one consumed");
            Assertions.Equal(3, inventory.Count(ReloadInventoryComponent.FlareCartridge), "flare untouched");
        }

        internal static void MissingCartridgeNeverFallsBack()
        {
            var inventory = new Inventory(9, 9, 9, 0, 0);
            var store = new StateStore(FirearmState.CreateEmpty());
            FirearmReloadResult flare = new FirearmReloadTransactionService().TryReloadRounds(store, inventory,
                FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol()),
                ReloadAmmunitionProfileCatalog.FlareCartridge, 1);
            Assertions.Equal(FirearmReloadStatus.InsufficientFlareCartridge, flare.Status, "no flare: refused");
            FirearmReloadResult dragon = new FirearmReloadTransactionService().TryReloadRounds(store, inventory,
                FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyBlunderbuss()),
                ReloadAmmunitionProfileCatalog.DragonsBreathCartridge, 1);
            Assertions.Equal(FirearmReloadStatus.InsufficientDragonsBreathCartridge, dragon.Status, "no dragon: refused");
            Assertions.Equal(FirearmState.CreateEmpty(), store.Read(), "nothing loaded");
            Assertions.Equal(9, inventory.Count(ReloadInventoryComponent.PaperCartridge), "no paper substituted");
            Assertions.Equal(9, inventory.Count(ReloadInventoryComponent.LeadBall), "no loose substituted");
            Assertions.Throws<FirearmStateTransitionException>(() => new FirearmReloadTransactionService().TryReloadRounds(
                store, new Inventory(1, 1, 1, 1, 1), FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol()),
                ReloadAmmunitionProfileCatalog.DragonsBreathCartridge, 1), "dragon's breath into a pistol is incompatible");
        }

        internal static void FailedStateWriteRestoresCartridge()
        {
            var inventory = new Inventory(0, 0, 0, 4, 0);
            var store = new StateStore(FirearmState.CreateEmpty()) { ThrowAfterWrite = true };
            FirearmReloadTransactionException failure = Assertions.Throws<FirearmReloadTransactionException>(() =>
                new FirearmReloadTransactionService().TryReloadRounds(store, inventory,
                    FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyMusket()),
                    ReloadAmmunitionProfileCatalog.FlareCartridge, 1), "late failure surfaces");
            Assertions.True(failure.RollbackSucceeded, "rollback verified");
            Assertions.Equal(4, inventory.Count(ReloadInventoryComponent.FlareCartridge), "flare restored");
            Assertions.Equal(FirearmState.CreateEmpty(), store.Read(), "state restored");
        }

        internal static void TokensRoundTripNormalAndBroken()
        {
            FirearmStateTokenCatalog catalog = FirearmStateTokenCatalog.CreateCapacityOneDiagnostic();
            Check(catalog, ReloadAmmunitionProfileCatalog.FlareCartridge, FirearmCondition.Normal,
                FirearmStateTokenCatalog.FlareLoadedNormalTokenId);
            Check(catalog, ReloadAmmunitionProfileCatalog.FlareCartridge, FirearmCondition.Broken,
                FirearmStateTokenCatalog.FlareBrokenLoadedTokenId);
            Check(catalog, ReloadAmmunitionProfileCatalog.DragonsBreathCartridge, FirearmCondition.Normal,
                FirearmStateTokenCatalog.DragonsBreathLoadedNormalTokenId);
            Check(catalog, ReloadAmmunitionProfileCatalog.DragonsBreathCartridge, FirearmCondition.Broken,
                FirearmStateTokenCatalog.DragonsBreathBrokenLoadedTokenId);
            Assertions.Equal("kmg.state.v1.loaded-normal.paper-cartridge",
                FirearmStateTokenCatalog.PaperLoadedNormalTokenId, "old paper token unchanged");
        }

        private static void Check(FirearmStateTokenCatalog catalog, ReloadAmmunitionProfile profile,
            FirearmCondition condition, string tokenId)
        {
            var state = new FirearmState(FirearmState.CurrentSchemaVersion, 1, profile.LoadedAmmunition, condition);
            Assertions.Equal(tokenId, catalog.Encode(state), "encode " + tokenId);
            Assertions.Equal(state, catalog.Decode(new[] { tokenId }), "decode " + tokenId);
        }

        private sealed class Inventory : IReloadAmmunitionInventory
        {
            private readonly int[] _counts = new int[6];
            internal Inventory(int powder, int balls, int paper, int flare, int dragonsBreath)
            { _counts[1] = powder; _counts[2] = balls; _counts[3] = paper; _counts[4] = flare; _counts[5] = dragonsBreath; }
            public int Count(ReloadInventoryComponent component) { return _counts[(int)component]; }
            public void Add(ReloadInventoryComponent component, int amount) { _counts[(int)component] += amount; }
            public void Remove(ReloadInventoryComponent component, int amount)
            { if (_counts[(int)component] < amount) throw new InvalidOperationException(); _counts[(int)component] -= amount; }
        }

        private sealed class StateStore : IFirearmReloadStateStore
        {
            private FirearmState _state;
            internal StateStore(FirearmState state) { _state = state; }
            internal bool ThrowAfterWrite { get; set; }
            public FirearmState Read() { return _state; }
            public void Replace(FirearmState expectedCurrent, FirearmState replacement)
            {
                if (_state != expectedCurrent) throw new InvalidOperationException("stale state");
                _state = replacement;
                if (ThrowAfterWrite) { ThrowAfterWrite = false; throw new InvalidOperationException("synthetic"); }
            }
        }
    }
}
