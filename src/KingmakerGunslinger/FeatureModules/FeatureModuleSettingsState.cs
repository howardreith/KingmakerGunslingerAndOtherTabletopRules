using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.FeatureModules
{
    internal static class FeatureModuleLabels
    {
        internal const string Gunslinger = "Gunslinger";
        internal const string AcadamaeGraduate = "Acadamae Graduate and Cord of Stubborn Resolve";
        internal const string ShieldOther = "Shield Other";
        internal const string ExpandedSummoning = "Expanded Summoning";
        internal const string ElvenBranchedSpears = "Elven Branched Spears";
        internal const string EasternWeapons = "Eastern Weapons";
        internal const string BrownFurTransmuter = "Brown-Fur Transmuter";
        internal const string UrbanBarbarian = "Urban Barbarian";
        internal const string BodyguardFeats = "Bodyguard, In Harm’s Way and Helpful";
        internal const string ProtectionFromAlignmentControlImmunity = "Protection from Alignment control immunity";
        internal const string ElementalRaces = "Elemental Races";
        internal const string TeleportationSpells = "World-Map Teleportation Spells";
        internal const string MagicCircleSpells = "Magic Circle Spells";
        internal const string TurnUndead = "Turn Undead feat";
        internal const string BlackTentacles = "Black Tentacles spell";
    }

    internal sealed class FeatureModuleSettingsState
    {
        internal FeatureModuleSettingsState(FeatureModuleConfiguration active,
            string path, string source, bool recovered,
            bool showOriginalSummonElemental = false, bool turnUndead = true, bool blackTentacles = true)
        {
            ActiveBlackTentacles = blackTentacles;
            PendingBlackTentacles = blackTentacles;
            ShowOriginalSummonElemental = showOriginalSummonElemental;
            ActiveTurnUndead = turnUndead;
            PendingTurnUndead = turnUndead;
            Active = active ?? throw new ArgumentNullException("active");
            Pending = new FeatureModuleConfiguration(active.Gunslinger,
                active.AcadamaeGraduate, active.ShieldOther,
                active.ExpandedSummoning, active.ElvenBranchedSpears,
                active.EasternWeapons, active.BrownFurTransmuter,
                active.UrbanBarbarian, active.BodyguardFeats,
                active.ProtectionFromAlignmentControlImmunity,
                active.ElementalRaces, active.TeleportationSpells, active.MagicCircleSpells);
            Path = path ?? string.Empty;
            Source = source ?? string.Empty;
            Recovered = recovered;
            MarkSaved();
        }

        internal event Action ElementalCharacterTraitsChanged;
        internal FeatureModuleConfiguration Active { get; private set; }
        internal FeatureModuleConfiguration Pending { get; private set; }
        internal string Path { get; private set; }
        internal string Source { get; private set; }
        internal bool Recovered { get; private set; }
        /// <summary>
        /// True when this state came from a valid settings file whose schema
        /// migration could not be WRITTEN back. The parsed values are still in
        /// effect and the original file is unchanged; only persistence failed.
        /// This is deliberately distinct from <see cref="Recovered"/>, which
        /// means the file was malformed and defaults were substituted.
        /// </summary>
        internal bool MigrationWriteFailed { get; private set; }

        internal void MarkMigrationWriteFailed() { MigrationWriteFailed = true; }
        internal bool RestartRequired
        { get { return !Active.Equals(Pending) || ActiveTurnUndead != PendingTurnUndead || ActiveBlackTentacles != PendingBlackTentacles; } }

        // Turn Undead feat offer. An optional default-ON key outside the guarded
        // thirteen-module runtime matrix: a missing key means ON, earlier
        // releases ignore it, and it needs no schema migration. Like a module,
        // the process keeps its startup value; a change applies after restart.
        internal bool ActiveTurnUndead { get; private set; }
        internal bool PendingTurnUndead { get; private set; }

        internal void SetPendingTurnUndead(bool value) { PendingTurnUndead = value; }

        // The Black Tentacles spell, stored and applied exactly like the Turn Undead key above.
        internal bool ActiveBlackTentacles { get; private set; }
        internal bool PendingBlackTentacles { get; private set; }

        internal void SetPendingBlackTentacles(bool value) { PendingBlackTentacles = value; }

        // Presentation option, not a feature module: no restart; close and
        // reopen the spell list to apply. Persisted on save and never part of
        // restart decisions.
        internal bool ShowOriginalSummonElemental { get; private set; }

        internal void SetShowOriginalSummonElemental(bool value)
        { ShowOriginalSummonElemental = value; }

        // Pending is replaced, never mutated. A failed disk write must leave
        // the last successfully saved configuration visible to the player.
        private FeatureModuleConfiguration _saved;
        private bool _savedTurnUndead;
        private bool _savedBlackTentacles;
        private bool _savedOriginalSpells;

        internal void MarkSaved()
        {
            _saved = Pending;
            _savedTurnUndead = PendingTurnUndead;
            _savedBlackTentacles = PendingBlackTentacles;
            _savedOriginalSpells = ShowOriginalSummonElemental;
        }

        private static string OnOff(bool enabled) { return enabled ? "on" : "off"; }

        private static void AddChange(List<string> rows, string name, bool active, bool saved, bool pending)
        {
            if (active == saved && saved == pending) return;
            string current = name + " — " + OnOff(active) + " now, ";
            if (pending == saved)
                rows.Add(current + OnOff(saved) + " after restart.");
            else if (pending == active)
                rows.Add(current + OnOff(saved) + " after restart unless you save this change.");
            else
                rows.Add(current + OnOff(pending) + " after restart if saved.");
        }

        internal IEnumerable<string> RestartChanges()
        {
            var rows = new List<string>();
            AddChange(rows, FeatureModuleLabels.Gunslinger, Active.Gunslinger, _saved.Gunslinger, Pending.Gunslinger);
            AddChange(rows, FeatureModuleLabels.AcadamaeGraduate, Active.AcadamaeGraduate, _saved.AcadamaeGraduate, Pending.AcadamaeGraduate);
            AddChange(rows, FeatureModuleLabels.ShieldOther, Active.ShieldOther, _saved.ShieldOther, Pending.ShieldOther);
            AddChange(rows, FeatureModuleLabels.ExpandedSummoning, Active.ExpandedSummoning, _saved.ExpandedSummoning, Pending.ExpandedSummoning);
            AddChange(rows, FeatureModuleLabels.ElvenBranchedSpears, Active.ElvenBranchedSpears, _saved.ElvenBranchedSpears, Pending.ElvenBranchedSpears);
            AddChange(rows, FeatureModuleLabels.EasternWeapons, Active.EasternWeapons, _saved.EasternWeapons, Pending.EasternWeapons);
            AddChange(rows, FeatureModuleLabels.BrownFurTransmuter, Active.BrownFurTransmuter, _saved.BrownFurTransmuter, Pending.BrownFurTransmuter);
            AddChange(rows, FeatureModuleLabels.UrbanBarbarian, Active.UrbanBarbarian, _saved.UrbanBarbarian, Pending.UrbanBarbarian);
            AddChange(rows, FeatureModuleLabels.BodyguardFeats, Active.BodyguardFeats, _saved.BodyguardFeats, Pending.BodyguardFeats);
            AddChange(rows, FeatureModuleLabels.ProtectionFromAlignmentControlImmunity, Active.ProtectionFromAlignmentControlImmunity, _saved.ProtectionFromAlignmentControlImmunity, Pending.ProtectionFromAlignmentControlImmunity);
            AddChange(rows, FeatureModuleLabels.ElementalRaces, Active.ElementalRaces, _saved.ElementalRaces, Pending.ElementalRaces);
            AddChange(rows, FeatureModuleLabels.TeleportationSpells, Active.TeleportationSpells, _saved.TeleportationSpells, Pending.TeleportationSpells);
            AddChange(rows, FeatureModuleLabels.MagicCircleSpells, Active.MagicCircleSpells, _saved.MagicCircleSpells, Pending.MagicCircleSpells);
            AddChange(rows, FeatureModuleLabels.TurnUndead, ActiveTurnUndead, _savedTurnUndead, PendingTurnUndead);
            AddChange(rows, FeatureModuleLabels.BlackTentacles, ActiveBlackTentacles, _savedBlackTentacles, PendingBlackTentacles);
            return rows;
        }

        internal string SpellVisibilityStatus(bool replacementActive)
        {
            string status;
            if (!replacementActive)
                status = Active.ExpandedSummoning
                    ? "Original Summon Elemental spells remain visible while the replacement is unavailable."
                    : "Original Summon Elemental spells remain visible while Expanded Summoning is off.";
            else
                status = "Original Summon Elemental spells are " +
                    (Summoning.StandaloneElementalPresentationPolicy.OriginalRowsHidden(
                        ShowOriginalSummonElemental, replacementActive) ? "hidden" : "shown") +
                    " when you reopen the spell list.";
            return status + (ShowOriginalSummonElemental == _savedOriginalSpells ? "" : " This change is unsaved.");
        }

        internal void SetPending(bool gunslinger, bool acadamaeGraduate,
            bool shieldOther, bool expandedSummoning, bool elvenBranchedSpears,
            bool easternWeapons, bool brownFurTransmuter, bool urbanBarbarian,
            bool bodyguardFeats, bool protectionFromAlignmentControlImmunity,
            bool elementalRaces, bool teleportationSpells, bool magicCircleSpells = true)
        {
            bool traitsChanged=Pending.ElementalRaces!=elementalRaces;
            Pending = new FeatureModuleConfiguration(gunslinger, acadamaeGraduate,
                shieldOther, expandedSummoning, elvenBranchedSpears, easternWeapons,
                brownFurTransmuter, urbanBarbarian, bodyguardFeats,
                protectionFromAlignmentControlImmunity, elementalRaces, teleportationSpells, magicCircleSpells);
            if(traitsChanged) ElementalCharacterTraitsChanged?.Invoke();
        }
    }
}
