using System;
using System.Linq;
using Harmony12;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Deeds
{
    internal static class LightningReloadPresentation
    {
        /// <summary>The action and ammunition profile an explicit Lightning Reload command was priced at.</summary>
        private sealed class Price
        {
            internal LightningReloadAction Action;
            internal object Profile;
            internal Kingmaker.Items.ItemEntityWeapon Item;
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<AbilityData, Price> Prices =
            new System.Runtime.CompilerServices.ConditionalWeakTable<AbilityData, Price>();

        internal static void BindPrice(AbilityData ability, LightningReloadAvailability availability)
        {
            if (ability == null || availability == null || !availability.Decision.IsAvailable) return;
            Prices.Remove(ability);
            Prices.Add(ability, new Price
            {
                Item = availability.Firearm.Weapon,
                Action = availability.Decision.Action,
                Profile = availability.ReloadPlan == null ? null : availability.ReloadPlan.Profile
            });
        }

        /// <summary>
        /// Whether delivering this command now would commit the action and ammunition profile it was priced at. A
        /// command with no recorded price (an inline reload) is not checked here.
        /// </summary>
        internal static bool MatchesPrice(AbilityData ability, LightningReloadAvailability now, out string detail)
        {
            detail = null;
            Price price;
            if (ability == null || !Prices.TryGetValue(ability, out price))
                return Firing.EmptyFirearmAttackCommandPatch.Cast(ability) == null;
            object profile = now == null || now.ReloadPlan == null ? null : now.ReloadPlan.Profile;
            bool same = now != null && now.Decision.IsAvailable && now.Decision.Action == price.Action &&
                ReferenceEquals(profile, price.Profile) && ReferenceEquals(now.Firearm?.Weapon, price.Item);
            if (!same)
                detail = "pricedAction=" + price.Action + ";nowAction=" + (now == null ? "none" : now.Decision.Action.ToString()) +
                    ";profileChanged=" + !ReferenceEquals(profile, price.Profile);
            return same;
        }

        internal static Kingmaker.Items.ItemEntityWeapon PricedItem(AbilityData ability)
        {
            Price price;
            return ability != null && Prices.TryGetValue(ability, out price) ? price.Item : null;
        }

        /// <summary>Whether a queued explicit Lightning Reload's recorded price no longer matches what delivery would commit.</summary>
        internal static bool OrderRepriced(AbilityData ability)
        {
            Price price;
            if (ability == null || ability.Caster == null) return false;
            if (!Prices.TryGetValue(ability, out price))
                return BlueprintBootstrap.GunslingerClass != null &&
                    ReferenceEquals(ability.Blueprint, BlueprintBootstrap.GunslingerClass.LightningReload.Ability) &&
                    GunChemist.ReloadCast.MissingQuote(Firing.EmptyFirearmAttackCommandPatch.Cast(ability), null);
            if (GunChemist.ReloadCast.MissingQuote(Firing.EmptyFirearmAttackCommandPatch.Cast(ability), price.Item))
                return true;
            LightningReloadAbilityLogic logic = ability.Blueprint.ComponentsArray.OfType<LightningReloadAbilityLogic>().SingleOrDefault();
            if (logic == null) return false;
            LightningReloadAvailability now = LightningReloadRuntime.Evaluate(ability.Caster,
                KingmakerGunslinger.Actions.DualPistolActionBinding.BoundTo(ability), logic.BlackPowder, logic.LeadBall, logic.UsedMarker, false);
            string detail;
            return !MatchesPrice(ability, now, out detail);
        }

        internal static bool TryAction(AbilityData ability,
            out LightningReloadAction action)
        {
            LightningReloadAvailability availability;
            return TryAction(ability, out action, out availability);
        }

        internal static bool TryAction(AbilityData ability,
            out LightningReloadAction action, out LightningReloadAvailability availability)
        {
            availability = null;
            action = LightningReloadAction.Unknown;
            if (ability == null || ability.Caster == null ||
                BlueprintBootstrap.GunslingerClass == null ||
                !ReferenceEquals(ability.Blueprint,
                    BlueprintBootstrap.GunslingerClass.LightningReload.Ability))
                return false;
            LightningReloadAbilityLogic logic = ability.Blueprint.ComponentsArray
                .OfType<LightningReloadAbilityLogic>().SingleOrDefault();
            if (logic == null) return false;
            // A command's own bound pistol (two pistols), else the pistol Lightning Reload would choose now.
            availability = LightningReloadRuntime.Evaluate(
                ability.Caster, KingmakerGunslinger.Actions.DualPistolActionBinding.BoundTo(ability),
                logic.BlackPowder, logic.LeadBall, logic.UsedMarker, false);
            // A queued command answers with the price it was ordered at; delivery refuses it if that price changed.
            Price price;
            if (Prices.TryGetValue(ability, out price))
            {
                action = price.Action;
                return action != LightningReloadAction.Unknown;
            }
            if (!availability.Decision.IsAvailable) return false;
            action = availability.Decision.Action;
            return action != LightningReloadAction.Unknown;
        }

        internal static UnitCommand.CommandType Command(LightningReloadAction action)
        {
            return action == LightningReloadAction.Free
                ? UnitCommand.CommandType.Free : UnitCommand.CommandType.Swift;
        }
    }

    [HarmonyPatch(typeof(UnitUseAbility), MethodType.Constructor,
        typeof(UnitCommand.CommandType), typeof(AbilityData), typeof(TargetWrapper))]
    internal static class LightningReloadCommandTypePatch
    {
        private static void Prefix(ref UnitCommand.CommandType __0, AbilityData __1)
        {
            LightningReloadAction action;
            LightningReloadAvailability availability;
            if (LightningReloadPresentation.TryAction(__1, out action, out availability))
            {
                __0 = LightningReloadPresentation.Command(action);
                // The command is priced now; its delivery commits only this action and ammunition profile.
                LightningReloadPresentation.BindPrice(__1, availability);
            }
        }
    }

    [HarmonyPatch(typeof(AbilityData), "get_ActionType")]
    internal static class LightningReloadActionTypePatch
    {
        private static void Postfix(AbilityData __instance,
            ref UnitCommand.CommandType __result)
        {
            LightningReloadAction action;
            if (LightningReloadPresentation.TryAction(__instance, out action))
                __result = LightningReloadPresentation.Command(action);
        }
    }

    [HarmonyPatch(typeof(AbilityData), "get_RuntimeActionType")]
    internal static class LightningReloadRuntimeActionTypePatch
    {
        private static void Postfix(AbilityData __instance,
            ref UnitCommand.CommandType __result)
        {
            LightningReloadAction action;
            if (LightningReloadPresentation.TryAction(__instance, out action))
                __result = LightningReloadPresentation.Command(action);
        }
    }
}
