using System;
using System.IO;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerGunslinger.Deeds
{
    /// <summary>
    /// Deadeye's armed state with nothing paid yet, and the action that ends it. The older armed state keeps its own identity
    /// (DeadeyeBlueprints.ArmedBuffSymbol) and means "1 grit was paid when it was armed", so a save tells the two apart. Registered
    /// once on the first update, before any save is loaded. If this fails, Deadeye can't be armed and nothing else changes.
    /// </summary>
    internal static class DeadeyeIntent
    {
        internal const string BuffSymbol = "KMG.Deeds.DeadeyeIntentBuff";
        internal const string CancelSymbol = "KMG.Deeds.DeadeyeCancelAbility";
        private const string Phase = "deadeye";
        private static ModContext _context;
        private static bool _attempted;

        internal static string Status { get; private set; } = "pending";
        internal static bool Ready { get { return Status == "ready"; } }
        internal static BlueprintBuff Buff { get; private set; }
        internal static BlueprintAbility Cancel { get; private set; }

        internal static void Install(ModContext context)
        {
            if (context == null || _context != null) return;
            _context = context;
            context.ModEntry.OnUpdate += OnUpdate;
        }

        private static void OnUpdate(UnityModManager.ModEntry entry, float delta)
        {
            if (_attempted || !BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            _attempted = true;
            _context.ModEntry.OnUpdate -= OnUpdate;
            if (BlueprintBootstrap.IsFailed)
            {
                Status = "blocked: core blueprint initialization failed";
                return;
            }
            try
            {
                LibraryScriptableObject library = BlueprintBootstrap.Library;
                var registry = new BlueprintRegistry(library,
                    BlueprintManifestGeneration.Shared.For(library, Path.GetDirectoryName(_context.Assembly.Location)), _context.Logger);
                try
                {
                    ContextActionApplyBuff arm = BlueprintBootstrap.Deadeye.Ability.ComponentsArray.OfType<AbilityEffectRunAction>().Single()
                        .Actions.Actions.OfType<ContextActionApplyBuff>().Single();
                    var end = new ContextActionRemoveBuff();
                    BlueprintAbility cancel = registry.Register(CancelSymbol, () => CreateCancel(end));
                    BlueprintBuff buff = registry.Register(BuffSymbol, () => CreateBuff(cancel));
                    OwnedIconAssignments.ApplyLate(registry, CancelSymbol);
                    end.Buff = buff;
                    arm.Buff = buff;
                    Buff = buff;
                    Cancel = cancel;
                }
                catch
                {
                    registry.RollbackAll();
                    throw;
                }
                Status = "ready";
                _context.Logger.Info(Phase, "initialize.complete", Status);
            }
            catch (Exception exception)
            {
                Status = "failed: " + exception.GetType().Name;
                _context.Logger.Failure(Phase, "initialize.failed", "Deadeye can't be armed. Everything else is unchanged.", exception);
            }
        }

        private static BlueprintBuff CreateBuff(BlueprintAbility cancel)
        {
            var buff = ScriptableObject.CreateInstance<BlueprintBuff>();
            buff.name = "KMG_Deadeye_Intent_Buff";
            BlueprintUnitFactAccess.UseEmptyBuffEffects(buff);
            buff.IsClassFeature = true;
            // A second application, however it was queued, leaves the first one and its remaining time alone.
            buff.Stacking = StackingType.Ignore;
            var grant = ScriptableObject.CreateInstance<AddFacts>();
            grant.name = "$KMG_Deadeye_GrantCancel";
            grant.Facts = new BlueprintUnitFact[] { cancel };
            buff.ComponentsArray = new BlueprintComponent[] { grant };
            BlueprintUnitFactAccess.Resolve().Configure(buff,
                LocalizationService.Create("KMG.Deadeye.Intent.Name", "Deadeye"),
                LocalizationService.Create("KMG.Deadeye.Intent.Description",
                    "Your next shot with an early firearm within 1 round targets touch AC at any range. When you fire, it costs 1 grit for each " +
                    "range increment after the first."),
                BlueprintBootstrap.Deadeye.Ability.Icon);
            return buff;
        }

        private static BlueprintAbility CreateCancel(ContextActionRemoveBuff end)
        {
            var ability = ScriptableObject.CreateInstance<BlueprintAbility>();
            ability.name = "KMG_Deadeye_Cancel_Ability";
            BlueprintUnitFactAccess.Resolve().Configure(ability,
                LocalizationService.Create("KMG.Deadeye.Cancel.Name", "Cancel Deadeye"),
                LocalizationService.Create("KMG.Deadeye.Cancel.Description",
                    "As a free action, end Deadeye. This costs no grit. Your next shot is an ordinary one."),
                BlueprintBootstrap.Deadeye.Ability.Icon);
            ability.Type = AbilityType.Extraordinary;
            ability.Range = AbilityRange.Personal;
            ability.CanTargetSelf = true;
            ability.CanTargetPoint = ability.CanTargetEnemies = ability.CanTargetFriends = false;
            ability.SpellResistance = false;
            ability.ActionType = UnitCommand.CommandType.Free;
            ability.NeedEquipWeapons = false;
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Immediate;
            ability.ActionBarAutoFillIgnored = false;
            ability.ResourceAssetIds = Array.Empty<string>();
            ability.LocalizedDuration = LocalizationService.Create("KMG.Deadeye.Cancel.Duration", "Instantaneous");
            ability.LocalizedSavingThrow = LocalizationService.Create("KMG.Deadeye.Cancel.Save", "None");
            var effect = ScriptableObject.CreateInstance<AbilityEffectRunAction>();
            effect.name = "$KMG_Deadeye_Cancel";
            effect.Actions = new ActionList { Actions = new GameAction[] { end } };
            ability.ComponentsArray = new BlueprintComponent[] { effect };
            return ability;
        }
    }
}
