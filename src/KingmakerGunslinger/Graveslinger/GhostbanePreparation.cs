using System;
using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints.Items;
using Kingmaker.Controllers.Rest;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameModes;
using Kingmaker.Items;
using Kingmaker.UI;
using Kingmaker.UI.Common;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.Utility;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Diagnostics;

namespace KingmakerGunslinger.Graveslinger
{
    /// <summary>
    /// Turns the party's Lead Balls into Ghostbane Bullets: ten minutes of game time outside combat, once between two rests. The
    /// player sees how many and what stays before anything is spent. It has an allowance of its own, apart from Gunsmithing and
    /// alchemical ordnance, and it needs no powder, which the reload takes as for any other bullet.
    /// </summary>
    internal static class GhostbanePreparation
    {
        private static BlueprintItem LeadBall { get { return BlueprintBootstrap.BasicAmmunition.LeadBall; } }

        internal static int DailyLimit(UnitDescriptor unit)
        {
            return GhostbaneRules.DailyLimit(GraveslingerBlueprints.Level(unit), unit.Stats.Wisdom.Bonus);
        }

        /// <summary>Null when this character can prepare bullets now, otherwise what the player reads.</summary>
        internal static string Refusal(UnitDescriptor unit)
        {
            Game game = Game.Instance;
            Player player = game == null ? null : game.Player;
            if (unit == null || unit.Unit == null || player == null || player.Inventory == null) return "Cannot prepare bullets now.";
            GameModeType mode = game.CurrentMode;
            return GhostbaneRules.Refusal(player.Party.Contains(unit.Unit) && unit.Unit.IsDirectlyControllable, GhostbaneRuntime.HasDeed(unit),
                player.IsInCombat || unit.Unit.IsInCombat, unit.State.IsConscious && unit.State.CanAct,
                mode == GameModeType.Default || mode == GameModeType.Pause, unit.HasFact(GraveslingerBlueprints.Prepared), player.Inventory.Count(LeadBall));
        }

        internal static void Ask(UnitDescriptor unit)
        {
            if (Refusal(unit) != null) return;
            int lead = Game.Instance.Player.Inventory.Count(LeadBall);
            UIUtility.ShowMessageBox(GhostbaneRules.Question(unit.CharacterName, GhostbaneRules.BatchSize(DailyLimit(unit), lead), lead),
                DialogMessageBoxBase.BoxType.Dialog, button =>
                {
                    if (button != DialogMessageBoxBase.BoxButton.Yes) return;
                    try
                    {
                        string refusal = Refusal(unit);
                        if (refusal == null) Complete(unit);
                        else UIUtility.SendWarning(refusal);
                    }
                    catch (Exception exception) { Fault("preparation.failed", "No bullets were prepared, and nothing was spent.", exception); }
                });
        }

        /// <summary>Converts the bullets and uses the preparation, both or neither. Then the ten minutes pass.</summary>
        internal static int Complete(UnitDescriptor unit)
        {
            string refusal = Refusal(unit);
            if (refusal != null) throw new InvalidOperationException(refusal);
            ItemsCollection inventory = Game.Instance.Player.Inventory;
            int lead = inventory.Count(LeadBall), batch = GhostbaneRules.BatchSize(DailyLimit(unit), lead);
            TimeSpan duration = TimeSpan.FromMinutes(GhostbaneRules.PreparationMinutes);
            GhostbaneRecord record = GhostbaneRecord.Prepared(unit.Unit.UniqueId, GhostbaneRuntime.Now + duration.Ticks);
            int own = Same(inventory, record);
            try
            {
                inventory.Remove(LeadBall, batch);
                GhostbaneStock.Add(inventory, record, batch);
                if (inventory.Count(LeadBall) != lead - batch || Same(inventory, record) != own + batch)
                    throw new InvalidOperationException("The bullets were not converted exactly.");
                if (unit.AddFact(GraveslingerBlueprints.Prepared) == null)
                    throw new InvalidOperationException("The preparation was not recorded.");
            }
            catch
            {
                int added = Same(inventory, record) - own;
                foreach (ItemEntity stack in inventory.Items.Where(GhostbaneStock.Is).Where(value => record.Equals(GhostbaneMark.Stack.Read(value))).ToArray())
                {
                    if (added < 1) break;
                    int count = Math.Min(added, stack.Count);
                    inventory.Remove(stack, count);
                    added -= count;
                }
                int missing = lead - inventory.Count(LeadBall);
                if (missing > 0) inventory.Add(LeadBall, missing);
                throw;
            }
            Game.Instance.AdvanceGameTime(duration);
            NativeCombatLog.Publish("graveslinger", "preparation-log.failed", unit.CharacterName + " prepares " +
                (batch == 1 ? "a Ghostbane Bullet" : batch + " Ghostbane Bullets") + " in ten minutes. They last 24 hours.", "The bullets were prepared.");
            return batch;
        }

        private static int Same(ItemsCollection inventory, GhostbaneRecord record)
        {
            return inventory.Items.Where(GhostbaneStock.Is).Where(stack => record.Equals(GhostbaneMark.Stack.Read(stack))).Sum(stack => stack.Count);
        }

        internal static void Fault(string name, string message, Exception exception)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Failure("graveslinger", name, message, exception);
        }
    }

    [Serializable]
    public sealed class PrepareGhostbaneLogic : AbilityCustomLogic, IAbilityAvailabilityProvider
    {
        [NonSerialized] private string _reason;

        public bool IsAvailableFor(AbilityData ability)
        {
            _reason = GhostbanePreparation.Refusal(ability == null ? null : ability.Caster);
            return _reason == null;
        }

        public string GetReason() { return _reason ?? "Cannot prepare bullets now."; }

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            if (context != null && context.Caster != null) GhostbanePreparation.Ask(context.Caster.Descriptor);
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }
    }

    /// <summary>The preparation comes back with the same rest as every other daily use.</summary>
    [HarmonyPatch(typeof(RestController), "ApplyRest")]
    internal static class GhostbaneRestPatch
    {
        private static void Postfix(UnitDescriptor unit)
        {
            if (unit != null && GraveslingerBlueprints.Prepared != null && unit.HasFact(GraveslingerBlueprints.Prepared))
                unit.RemoveFact(GraveslingerBlueprints.Prepared);
        }
    }

    /// <summary>
    /// Retraining rebuilds the character, and the day's preparation stays used. Whoever no longer has Ghostbane Shot afterwards
    /// has no prepared bullets either.
    /// </summary>
    [HarmonyPatch(typeof(Player), "RespecCompanion", new[] { typeof(UnitEntityData), typeof(Action) })]
    internal static class GhostbaneRespecPatch
    {
        private static void Prefix(UnitEntityData unit, ref Action successCallback)
        {
            if (unit == null || GraveslingerBlueprints.Prepared == null) return;
            bool prepared = unit.Descriptor.HasFact(GraveslingerBlueprints.Prepared), had = GhostbaneRuntime.HasDeed(unit.Descriptor);
            if (!prepared && !had) return;
            Action continuation = successCallback;
            successCallback = () =>
            {
                try
                {
                    if (prepared && !unit.Descriptor.HasFact(GraveslingerBlueprints.Prepared)) unit.Descriptor.AddFact(GraveslingerBlueprints.Prepared);
                    if (had && !GhostbaneRuntime.HasDeed(unit.Descriptor)) GhostbaneStock.Forfeit(unit);
                }
                catch (Exception exception) { GhostbanePreparation.Fault("respec.failed", "The prepared bullets of a retrained character were not settled.", exception); }
                finally { if (continuation != null) continuation(); }
            };
        }
    }
}
