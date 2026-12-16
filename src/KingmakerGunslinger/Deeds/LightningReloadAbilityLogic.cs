using System;
using Kingmaker.Items;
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
                // A command keeps the pistol it was created for (two pistols).
                return ability != null && ability.Caster != null &&
                    LightningReloadRuntime.Evaluate(ability.Caster, Actions.DualPistolActionBinding.BoundTo(ability),
                        BlackPowder, LeadBall, UsedMarker, false).Decision.IsAvailable;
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
            Kingmaker.Items.ItemEntityWeapon item = LightningReloadPresentation.PricedItem(context.Ability)
                ?? Actions.DualPistolActionBinding.BoundTo(context.Ability);
            if (item == null)
            {
                LightningReloadAvailability chosen = LightningReloadRuntime.Evaluate(caster, null, BlackPowder, LeadBall, UsedMarker, false);
                item = chosen.Firearm == null ? null : chosen.Firearm.Weapon;
            }
            // A command whose action or ammunition profile changed since it was priced is refused before anything is
            // offered: the holster's reaction is not provoked for a reload that would be refused.
            string priceDetail = null;
            if (!Firing.EmptyFirearmAttackCommandPatch.MayDeliver(context, item) ||
                !LightningReloadPresentation.MatchesPrice(context.Ability,
                LightningReloadRuntime.Evaluate(caster, item, BlackPowder, LeadBall, UsedMarker, false), out priceDetail))
            {
                Log("lightning.price-changed", priceDetail + ";stage=before-holster;The command's action or ammunition changed; nothing was provoked and Lightning Reload was not committed.");
                Firing.EmptyFirearmAttackCommandPatch.DeliveryEnded(context, null, false);
                yield return new AbilityDeliveryTarget(target);
                yield break;
            }
            // Its reload does not provoke; freeing the loading hand with Gun Twirling's holster does, and that
            // reaction resolves before the marker and ammunition commit.
            FirearmHandlingTicket ticket = null;
            // The handling performed before the wait: the hand decision and the exact item the free holster puts away.
            ReloadHandling performed = null;
            if (item != null)
            {
                ItemEntity other;
                ReloadHandDecision decision = ReloadTestMusketRuntime.HandsNow(caster, item, out other);
                performed = new ReloadHandling(decision, other);
                if (decision == ReloadHandDecision.FreeHolsterAndDraw)
                    ticket = FirearmHandlingProvocation.Provoke(caster.Unit, FirearmHandlingAction.Holster, null);
            }
            if (ticket != null)
            {
                // Outer guard only: the provocation's own safety bound ends an unresolved reaction first (TimedOut, which
                // never authorizes).
                double guard = Now() + 45.0;
                while (!ticket.Resolved && Now() < guard && CanAct(context)) yield return null;
            }
            priceDetail = null;
            ItemEntity otherNow = null;
            ReloadHandDecision handsNow = item == null ? ReloadHandDecision.FreeHand : ReloadTestMusketRuntime.HandsNow(caster, item, out otherNow);
            if (item != null && ReloadHandling.Changed(performed, handsNow, otherNow))
                // The hands now need handling this reload did not perform (another item in the holstered hand, or a weapon
                // drawn into the loading hand): nothing is committed, the round's allowance and ammunition are untouched.
                Log("lightning.handling-changed", "evaluatedHand=" + (performed == null ? "none" : performed.Decision.ToString()) +
                    ";liveHand=" + handsNow + ";otherHandItemChanged=" + (performed != null && !ReferenceEquals(performed.OtherHandItem, otherNow)) +
                    ";Lightning Reload was not committed.");
            else if (ticket != null && !ticket.Authorizes)
                Log("lightning.handling-unresolved", "The holster reaction did not resolve; Lightning Reload was not committed.");
            else if (!CanAct(context) || !Firing.EmptyFirearmAttackCommandPatch.MayDeliver(context, item))
                Log("lightning.handling-interrupted", "The caster could not act after the holster reaction; Lightning Reload was not committed.");
            else if (!LightningReloadPresentation.MatchesPrice(context.Ability,
                LightningReloadRuntime.Evaluate(caster, item, BlackPowder, LeadBall, UsedMarker, false), out priceDetail))
                // Refused before the round's allowance or any ammunition is spent: the command was priced at a different
                // action or ammunition profile than delivery would now commit.
                Log("lightning.price-changed", priceDetail + ";stage=after-holster;The command's action or ammunition changed; Lightning Reload was not committed.");
            else if (item == null)
                LightningReloadRuntime.Execute(caster, context, BlackPowder, LeadBall, UsedMarker);
            else
                LightningReloadRuntime.Execute(caster, item, context, BlackPowder, LeadBall, UsedMarker, false);
            Firing.EmptyFirearmAttackCommandPatch.DeliveryEnded(context, null, false);
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context)
        { Firing.EmptyFirearmAttackCommandPatch.DeliveryEnded(context, null, false); }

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
