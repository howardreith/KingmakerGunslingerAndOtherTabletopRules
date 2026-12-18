using System;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Development;
using KingmakerGunslinger.UrbanBarbarian;
using KingmakerGunslinger.AidAnotherCompatibility;
using KingmakerGunslinger.CraftMagicItemsCompatibility;
using KingmakerGunslinger.Summoning;
using UnityModManagerNet;

namespace KingmakerGunslinger.FeatureModules
{
    internal static class FeatureModuleUi
    {
        private static FeatureModuleSettingsState _state;

        internal static void Attach(UnityModManager.ModEntry entry,
            FeatureModuleSettingsState state)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            _state = state ?? throw new ArgumentNullException("state");
            entry.OnGUI = Draw;
            entry.OnSaveGUI = Save;
        }

        private static void Draw(UnityModManager.ModEntry entry)
        {
            ImmediateModeGui.Label(ContentInitializationStatus.Header(
                entry == null || entry.Info == null ? null : entry.Info.DisplayName,
                entry == null || entry.Info == null ? null : entry.Info.Version));
            ImmediateModeGui.Label(ContentInitializationStatus.Describe(
                BlueprintBootstrap.IsInitialized, BlueprintBootstrap.IsFailed));
            ImmediateModeGui.Label("Save your module changes and restart Kingmaker to apply them. Exceptions are marked below.");
            bool gunslinger = ImmediateModeGui.Toggle(_state.Pending.Gunslinger,
                FeatureModuleLabels.Gunslinger);
            bool acadamae = ImmediateModeGui.Toggle(_state.Pending.AcadamaeGraduate,
                FeatureModuleLabels.AcadamaeGraduate);
            bool shieldOther = ImmediateModeGui.Toggle(_state.Pending.ShieldOther,
                FeatureModuleLabels.ShieldOther);
            bool expandedSummoning = ImmediateModeGui.Toggle(
                _state.Pending.ExpandedSummoning, FeatureModuleLabels.ExpandedSummoning);
            bool showOriginalSummonElemental = ImmediateModeGui.Toggle(
                _state.ShowOriginalSummonElemental,
                "    Show original Summon Elemental spells");
            if (showOriginalSummonElemental != _state.ShowOriginalSummonElemental)
            {
                _state.SetShowOriginalSummonElemental(showOriginalSummonElemental);
                OriginalSummonElementalVisibility.Show = showOriginalSummonElemental;
            }
            bool elvenBranchedSpears = ImmediateModeGui.Toggle(
                _state.Pending.ElvenBranchedSpears, FeatureModuleLabels.ElvenBranchedSpears);
            bool easternWeapons = ImmediateModeGui.Toggle(
                _state.Pending.EasternWeapons, FeatureModuleLabels.EasternWeapons);
            bool brownFurTransmuter = ImmediateModeGui.Toggle(
                _state.Pending.BrownFurTransmuter,
                FeatureModuleLabels.BrownFurTransmuter + " requires Call of the Wild");
            bool urbanBarbarian = ImmediateModeGui.Toggle(
                _state.Pending.UrbanBarbarian, FeatureModuleLabels.UrbanBarbarian);
            bool bodyguardFeats = ImmediateModeGui.Toggle(
                _state.Pending.BodyguardFeats,
                FeatureModuleLabels.BodyguardFeats);
            bool protectionFromAlignmentControlImmunity = ImmediateModeGui.Toggle(
                _state.Pending.ProtectionFromAlignmentControlImmunity,
                FeatureModuleLabels.ProtectionFromAlignmentControlImmunity);
            bool elementalRaces = ImmediateModeGui.Toggle(
                _state.Pending.ElementalRaces,
                FeatureModuleLabels.ElementalRaces + " (Ifrit, Oread, Sylph and Undine)");
            bool teleportationSpells = ImmediateModeGui.Toggle(
                _state.Pending.TeleportationSpells, FeatureModuleLabels.TeleportationSpells);
            bool magicCircleSpells = ImmediateModeGui.Toggle(
                _state.Pending.MagicCircleSpells, FeatureModuleLabels.MagicCircleSpells);
            _state.SetPendingTurnUndead(ImmediateModeGui.Toggle(
                _state.PendingTurnUndead, FeatureModuleLabels.TurnUndead));
            _state.SetPendingBlackTentacles(ImmediateModeGui.Toggle(
                _state.PendingBlackTentacles, FeatureModuleLabels.BlackTentacles));
            _state.SetPending(gunslinger, acadamae, shieldOther, expandedSummoning,
                elvenBranchedSpears, easternWeapons, brownFurTransmuter,
                urbanBarbarian, bodyguardFeats,
                protectionFromAlignmentControlImmunity, elementalRaces, teleportationSpells, magicCircleSpells);
            BrownFurFeatureStatus brownFurStatus =
                BrownFurFeatureStatusRegistry.Current;
            ImmediateModeGui.Label(!_state.Active.BrownFurTransmuter ? "Brown-Fur Transmuter is off in this session." :
                brownFurStatus.Published ? "Brown-Fur Transmuter is available in this session." :
                brownFurStatus.Availability == BrownFurDependencyAvailability.Pending ? "Brown-Fur Transmuter is waiting for Call of the Wild." :
                brownFurStatus.Availability == BrownFurDependencyAvailability.Blocked ? "Brown-Fur Transmuter requires a compatible version of Call of the Wild." :
                brownFurStatus.Availability == BrownFurDependencyAvailability.Unavailable ? "Brown-Fur Transmuter requires Call of the Wild." :
                "Brown-Fur Transmuter is unavailable in this session.");
            UrbanCotwCompatibilityDecision urbanCotw =
                UrbanCotwCompatibilityStatusRegistry.Current;
            ImmediateModeGui.Label(_state.Active.UrbanBarbarian
                ? urbanCotw.InteroperabilityStatus : "Urban Barbarian is off in this session.");
            AidAnotherCompatibilityStatus aidAnother =
                AidAnotherCompatibilityStatusRegistry.Current;
            ImmediateModeGui.Label("Aid Another compatibility: " +
                aidAnother.CotwStatus);
            ImmediateModeGui.Label("Aid Another traits: " +
                aidAnother.FavoredClassStatus);
            ImmediateModeGui.Label(aidAnother.PublicationStatus);
            string turnStatus = TurnUndead.TurnUndeadModule.Status;
            ImmediateModeGui.Label(turnStatus == "pending" ? "Turn Undead is still loading." :
                turnStatus.Contains("failed") ? "Turn Undead could not load. See the mod log." :
                "Turn Undead is " + (turnStatus == "published" ? "available" : "off") + " in this session.");
            string tentacles = Spells.BlackTentacles.BlackTentaclesAccess.State;
            ImmediateModeGui.Label(tentacles == "pending" ? "Black Tentacles is still loading." :
                tentacles == "failed" ? "Black Tentacles could not load. See the mod log." :
                tentacles == "stood aside" ? "Black Tentacles comes from another mod in this session." :
                "Black Tentacles is " + (tentacles == "available" ? "available" : "off") + " in this session.");
            ImmediateModeGui.Label("Craft Magic Items compatibility: " +
                CraftMagicItemsCompatibilityStatusRegistry.Current.Display);
            foreach (string change in _state.RestartChanges())
                ImmediateModeGui.Label(change);
            ImmediateModeGui.Label("Elemental character trait changes take effect immediately.");
            ImmediateModeGui.Label(_state.SpellVisibilityStatus(ElementalSourceChooserRuntime.Active));
            ImmediateModeGui.Space(10f);
            DevelopmentUi.Draw(entry);
        }

        private static void Save(UnityModManager.ModEntry entry)
        { FeatureModuleSettingsStore.Save(_state); }
    }
}
