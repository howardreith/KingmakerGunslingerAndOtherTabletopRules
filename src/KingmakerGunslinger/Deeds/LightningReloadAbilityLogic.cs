using System;
using System.Collections.Generic;
using Kingmaker.Blueprints.Items;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.Utility;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.Deeds
{
    [Serializable]
    public sealed class LightningReloadAbilityLogic : AbilityCustomLogic,
        IAbilityAvailabilityProvider
    {
        public BlueprintItem BlackPowder;
        public BlueprintItem LeadBall;
        public BlueprintBuff UsedMarker;

        public bool IsAvailableFor(AbilityData ability)
        {
            try
            {
                return ability != null && ability.Caster != null &&
                    LightningReloadRuntime.Evaluate(ability.Caster,
                        BlackPowder, LeadBall, UsedMarker).Decision.IsAvailable;
            }
            catch { return false; }
        }

        public string GetReason()
        {
            return "Requires positive grit, an unloaded non-Wrecked equipped firearm, the ammunition selected by Use Paper Cartridges, and no Lightning Reload use this round. Paper mode never falls back to loose ammunition.";
        }

        public override IEnumerator<AbilityDeliveryTarget> Deliver(
            AbilityExecutionContext context, TargetWrapper target)
        {
            if (context == null || context.Caster == null)
                throw new InvalidOperationException(
                    "Lightning Reload delivery has no caster.");
            UnitDescriptor caster = context.Caster.Descriptor;
            // The pistol chosen when the command was created (two pistols), else the one Lightning Reload selects now.
            Kingmaker.Items.ItemEntityWeapon item = Actions.DualPistolActionBinding.BoundTo(context.Ability);
            if (item == null)
            {
                LightningReloadAvailability chosen = LightningReloadRuntime.Evaluate(caster, null, BlackPowder, LeadBall, UsedMarker, false);
                item = chosen.Firearm == null ? null : chosen.Firearm.Weapon;
            }
            // Its reload does not provoke; freeing the loading hand with Gun Twirling's holster does, and that
            // reaction resolves before the marker and ammunition commit.
            FirearmHandlingTicket ticket = null;
            if (item != null)
            {
                ReloadTestMusketAvailability hands = ReloadTestMusketRuntime.EvaluateItem(caster, item, BlackPowder, LeadBall);
                if (hands.IsAvailable && hands.HandDecision == ReloadHandDecision.FreeHolsterAndDraw)
                    ticket = FirearmHandlingProvocation.Provoke(caster.Unit, FirearmHandlingAction.Holster, null);
            }
            if (ticket != null)
            {
                double deadline = Now() + 6.0;
                while (!ticket.Resolved && Now() < deadline && CanAct(context)) yield return null;
            }
            if (ticket != null && !ticket.Resolved)
                Log("lightning.handling-unresolved", "The holster reaction did not resolve; Lightning Reload was not committed.");
            else if (!CanAct(context))
                Log("lightning.handling-interrupted", "The caster could not act after the holster reaction; Lightning Reload was not committed.");
            else if (item == null)
                LightningReloadRuntime.Execute(caster, context, BlackPowder, LeadBall, UsedMarker);
            else
                LightningReloadRuntime.Execute(caster, item, context, BlackPowder, LeadBall, UsedMarker, false);
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }

        private static double Now()
        {
            var game = Kingmaker.Game.Instance;
            return game == null || game.TimeController == null ? 0 : game.TimeController.GameTime.TotalSeconds;
        }

        private static bool CanAct(AbilityExecutionContext context)
        {
            var unit = context == null ? null : context.Caster;
            return unit != null && unit.Descriptor != null && !unit.Descriptor.State.IsDead && unit.Descriptor.State.CanAct;
        }

        private static void Log(string eventName, string detail)
        {
            KingmakerGunslinger.Bootstrap.ModContext mod;
            if (KingmakerGunslinger.Bootstrap.ModContext.TryGet(out mod)) mod.Logger.Info("deeds", eventName, detail);
        }
    }
}
