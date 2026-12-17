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
            ImmediateModeGui.Label("Restart Kingmaker to apply module changes. Exceptions are marked below.");
            bool gunslinger = ImmediateModeGui.Toggle(_state.Pending.Gunslinger,
                "Gunslinger");
            bool acadamae = ImmediateModeGui.Toggle(_state.Pending.AcadamaeGraduate,
                "Acadamae Graduate and Cord of Stubborn Resolve");
            bool shieldOther = ImmediateModeGui.Toggle(_state.Pending.ShieldOther,
                "Shield Other");
            bool expandedSummoning = ImmediateModeGui.Toggle(
                _state.Pending.ExpandedSummoning, "Expanded Summoning");
            bool showOriginalSummonElemental = ImmediateModeGui.Toggle(
                _state.ShowOriginalSummonElemental,
                "    Show original Summon Elemental spells (reopen the spell list to refresh)");
            if (showOriginalSummonElemental != _state.ShowOriginalSummonElemental)
            {
                _state.SetShowOriginalSummonElemental(showOriginalSummonElemental);
                OriginalSummonElementalVisibility.Show = showOriginalSummonElemental;
            }
            bool elvenBranchedSpears = ImmediateModeGui.Toggle(
                _state.Pending.ElvenBranchedSpears, "Elven Branched Spears");
            bool easternWeapons = ImmediateModeGui.Toggle(
                _state.Pending.EasternWeapons, "Eastern Weapons");
            bool brownFurTransmuter = ImmediateModeGui.Toggle(
                _state.Pending.BrownFurTransmuter,
                "Brown-Fur Transmuter requires Call of the Wild");
            bool urbanBarbarian = ImmediateModeGui.Toggle(
                _state.Pending.UrbanBarbarian, "Urban Barbarian");
            bool bodyguardFeats = ImmediateModeGui.Toggle(
                _state.Pending.BodyguardFeats,
                "Bodyguard, In Harm’s Way and Helpful");
            bool protectionFromAlignmentControlImmunity = ImmediateModeGui.Toggle(
                _state.Pending.ProtectionFromAlignmentControlImmunity,
                "Protection from Alignment: control immunity");
            bool elementalRaces = ImmediateModeGui.Toggle(
                _state.Pending.ElementalRaces,
                "Elemental Races: Ifrit, Oread, Sylph, and Undine");
            bool teleportationSpells = ImmediateModeGui.Toggle(
                _state.Pending.TeleportationSpells, "World-Map Teleportation Spells");
            bool magicCircleSpells = ImmediateModeGui.Toggle(
                _state.Pending.MagicCircleSpells, "Magic Circle Spells");
            _state.SetPendingTurnUndead(ImmediateModeGui.Toggle(
                _state.PendingTurnUndead, "Turn Undead feat"));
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
                "Turn Undead is " + (turnStatus == "published" ? "on" : "off") +
                " now and will be " + (_state.PendingTurnUndead ? "on" : "off") + " after restarting.");
            ImmediateModeGui.Label("Craft Magic Items compatibility: " +
                CraftMagicItemsCompatibilityStatusRegistry.Current.Display);
            ImmediateModeGui.Label("Changes to elemental character traits take effect immediately.");
            ImmediateModeGui.Label("Active now: " + _state.Active);
            ImmediateModeGui.Label("Saved for next restart: " + _state.Pending);
            if (_state.RestartRequired)
                ImmediateModeGui.Label("Restart Kingmaker to apply your saved changes.");
            ImmediateModeGui.Space(10f);
            DevelopmentUi.Draw(entry);
        }

        private static void Save(UnityModManager.ModEntry entry)
        { FeatureModuleSettingsStore.Save(_state); }
    }
}
