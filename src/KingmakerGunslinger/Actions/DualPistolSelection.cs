using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerGunslinger.Actions
{
    /// <summary>
    /// The player's choice of pistol for explicit firearm actions while holding two pistols. A unit holding two supported
    /// early pistols has the "Use Off-Hand Pistol" toggle: on, reloading, Quick Clear, Repair Firearm, Lightning Reload and
    /// the single-firearm deeds act on the off-hand pistol; off, on the main-hand pistol (maintenance actions fall back to
    /// the off-hand pistol when only it needs the action). The toggle is granted while two pistols are held and removed
    /// otherwise; it never changes attacks, which use both pistols.
    /// </summary>
    internal static class DualPistolSelection
    {
        internal const string MarkerSymbol = "KMG.DualPistols.OffHandSelectionMarker";
        internal const string AbilitySymbol = "KMG.DualPistols.UseOffHandPistol";
        internal const string DisplayName = "Use Off-Hand Pistol";
        internal const string Description =
            "Use your off-hand pistol for Reload Firearm, Quick Clear, Repair Firearm, Lightning Reload and single-shot deeds. Switching is free.\n\nWith this off, you favor your main hand. If only the other pistol needs reloading, clearing or repair, you use that one. Normal attacks and automatic reloads still use both pistols as needed.";
        private const string IconDonorGuid = "ac8aaf29054f5b74eb18f2af950e752d"; // native Two-Weapon Fighting

        private static readonly object Gate = new object();
        private static ModContext _context;
        private static bool _installed, _completed;
        private static string _status = "pending";
        private static Handler _handler;

        internal static BlueprintBuff Marker { get; private set; }
        internal static BlueprintActivatableAbility Ability { get; private set; }
        internal static string Status { get { lock (Gate) return _status; } }

        internal static void Install(ModContext context)
        {
            if (context == null) return;
            lock (Gate)
            {
                _context = context;
                if (_installed) return;
                _installed = true;
            }
            context.ModEntry.OnUpdate += OnUpdate;
        }

        /// <summary>True when the unit's explicit firearm actions should use its off-hand pistol.</summary>
        internal static bool PrefersOffHand(UnitDescriptor unit)
        {
            BlueprintBuff marker = Marker;
            return unit != null && marker != null && unit.Buffs.RawFacts.Any(fact => ReferenceEquals(fact.Blueprint, marker));
        }

        private static void OnUpdate(UnityModManager.ModEntry entry, float delta)
        {
            ModContext context;
            lock (Gate)
            {
                if (_completed) return;
                context = _context;
            }
            if (context == null || !BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            string status;
            try
            {
                status = BlueprintBootstrap.IsFailed ? "blocked: core blueprint initialization failed"
                    : Initialize(context, BlueprintBootstrap.Library);
            }
            catch (Exception exception)
            {
                status = "failed: " + exception.GetType().Name;
                context.Logger.Failure("firearms", "dual-selection.initialize-failed",
                    "The off-hand pistol choice could not start; explicit actions use the main-hand pistol.", exception);
            }
            lock (Gate)
            {
                _completed = true;
                _status = status;
            }
            context.ModEntry.OnUpdate -= OnUpdate;
        }

        private static string Initialize(ModContext context, LibraryScriptableObject library)
        {
            string modDirectory = Path.GetDirectoryName(context.Assembly.Location);
            var registry = new BlueprintRegistry(library, BlueprintManifestGeneration.Shared.For(library, modDirectory), context.Logger);
            BlueprintScriptableObject donor;
            Sprite icon = library.BlueprintsByAssetId.TryGetValue(IconDonorGuid, out donor) && donor is BlueprintUnitFact
                ? ((BlueprintUnitFact)donor).Icon : null;
            BlueprintBuff marker;
            BlueprintActivatableAbility ability;
            try
            {
                marker = registry.Register<BlueprintBuff>(MarkerSymbol, CreateMarker);
                ability = registry.Register<BlueprintActivatableAbility>(AbilitySymbol, () => CreateAbility(marker, icon));
            }
            catch
            {
                registry.RollbackAll();
                throw;
            }
            OwnedIconAssignments.ApplyLate(registry, AbilitySymbol);
            Marker = marker;
            Ability = ability;
            DualPistolActionBinding.InstallArmedComponents();
            _handler = new Handler();
            EventBus.Subscribe(_handler);
            context.Logger.Info("firearms", "dual-selection.ready", "ability=" + ability.AssetGuid + ";marker=" + marker.AssetGuid);
            return "ready";
        }

        private static BlueprintBuff CreateMarker()
        {
            var marker = ScriptableObject.CreateInstance<BlueprintBuff>();
            marker.name = "KMG_DualPistols_OffHandSelection_MarkerBuff";
            BlueprintUnitFactAccess.Resolve().Configure(marker,
                LocalizationService.Create("KMG.DualPistols.OffHandSelection.Marker.Name", DisplayName),
                LocalizationService.Create("KMG.DualPistols.OffHandSelection.Marker.Description", Description),
                null);
            marker.ComponentsArray = Array.Empty<BlueprintComponent>();
            marker.FxOnStart = new PrefabLink();
            marker.FxOnRemove = new PrefabLink();
            marker.ResourceAssetIds = Array.Empty<string>();
            FieldInfo flags = typeof(BlueprintBuff).GetField("m_Flags",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (flags == null || !flags.FieldType.IsEnum)
                throw new MissingFieldException(typeof(BlueprintBuff).FullName, "m_Flags");
            flags.SetValue(marker, Enum.Parse(flags.FieldType, "HiddenInUi"));
            return marker;
        }

        private static BlueprintActivatableAbility CreateAbility(BlueprintBuff marker, Sprite icon)
        {
            var ability = ScriptableObject.CreateInstance<BlueprintActivatableAbility>();
            ability.name = "KMG_DualPistols_UseOffHandPistol_ActivatableAbility";
            BlueprintUnitFactAccess.Resolve().Configure(ability,
                LocalizationService.Create("KMG.DualPistols.OffHandSelection.Name", DisplayName),
                LocalizationService.Create("KMG.DualPistols.OffHandSelection.Description", Description),
                icon);
            ability.Buff = marker;
            ability.Group = ActivatableAbilityGroup.None;
            ability.WeightInGroup = 1;
            ability.IsOnByDefault = false;
            ability.ActivationType = AbilityActivationType.Immediately;
            ability.DeactivateIfCombatEnded = false;
            ability.DeactivateAfterFirstRound = false;
            // The choice changes at once in both directions (it costs no action): switched off in combat, the marker is
            // removed immediately rather than lasting to the end of the round, so actions given afterwards use the main hand.
            ability.DeactivateImmediately = true;
            ability.DeactivateIfOwnerDisabled = false;
            ability.DeactivateIfOwnerUnconscious = false;
            ability.OnlyInCombat = false;
            ability.ActionBarAutoFillIgnored = false;
            ability.ComponentsArray = Array.Empty<BlueprintComponent>();
            ability.ResourceAssetIds = Array.Empty<string>();
            return ability;
        }

        /// <summary>
        /// Grants the toggle while the unit holds two supported early pistols, and removes it otherwise. A polymorph only
        /// sets the pistols aside, so the toggle and the player's setting wait unchanged until the form ends.
        /// </summary>
        internal static void Refresh(UnitDescriptor unit)
        {
            BlueprintActivatableAbility ability = Ability;
            if (unit == null || ability == null) return;
            try
            {
                if (unit.Body != null && unit.Body.IsPolymorphed) return;
                bool dual = ExactEquippedFirearmResolver.IsDualEarlyPistols(unit);
                ActivatableAbility fact = unit.ActivatableAbilities.RawFacts
                    .OfType<ActivatableAbility>().FirstOrDefault(value => ReferenceEquals(value.Blueprint, ability));
                if (dual && fact == null) unit.AddFact(ability);
                else if (!dual && fact != null)
                {
                    fact.IsOn = false;
                    unit.RemoveFact(fact);
                }
            }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context))
                    context.Logger.Failure("firearms", "dual-selection.refresh-failed",
                        "The off-hand pistol choice could not be updated for this unit.", exception);
            }
        }

        private sealed class Handler : IUnitEquipmentHandler, IUnitActiveEquipmentSetHandler, IUnitBuffHandler, IAreaLoadingStagesHandler
        {
            public void HandleEquipmentSlotUpdated(ItemSlot slot, ItemEntity previousItem)
            {
                if (slot is HandSlot) Refresh(slot.Owner);
            }

            public void HandleUnitChangeActiveEquipmentSet(UnitDescriptor unit)
            {
                Refresh(unit);
            }

            public void HandleBuffDidAdded(Buff buff) { }

            // Equipment changes during a form are not followed, and a form can end without any equipment event.
            public void HandleBuffDidRemoved(Buff buff)
            {
                if (buff != null && buff.Blueprint != null && buff.Blueprint.ComponentsArray.Any(component => component is Polymorph))
                    Refresh(buff.Owner);
            }

            public void OnAreaScenesLoaded() { }

            public void OnAreaLoadingComplete()
            {
                Game game = Game.Instance;
                if (game == null || game.Player == null) return;
                foreach (UnitEntityData unit in game.Player.AllCharacters) Refresh(unit.Descriptor);
            }

        }
    }
}
