using Harmony12;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.GunChemist;
using Kingmaker.UI.Tooltip;

namespace KingmakerGunslinger.Firearms
{
    [HarmonyPatch(typeof(DescriptionTemplatesItem), "ItemQualities")]
    internal static class FirearmQualitiesTooltipPatch
    {
        internal static string Describe(Kingmaker.Items.ItemEntityWeapon weapon, FirearmItemStateSnapshot snapshot)
        {
            var state = snapshot.Repository.State;
            var owner = weapon == null ? null : weapon.Wielder;
            Actions.ExactEquippedFirearmContext held;
            string reason;
            // A borrowed gun can count as Broken or be unusable even when empty.
            FirearmCondition? wielded = null;
            int? threshold = null;
            if (owner != null && owner.Unit != null &&
                Actions.ExactEquippedFirearmResolver.TryResolveItem(owner, weapon, out held, out reason))
            {
                wielded = held.EffectiveCondition;
                if (FirearmConditionPresentation.HasShot(state) &&
                    held.EffectiveCondition != FirearmCondition.Wrecked &&
                    !FirearmConditionPresentation.HoldsDragonsBreath(state))
                {
                    var kind = held.Definition.Kind;
                    var live = GunChemist.GunChemistRuntime.PreviewLayer(weapon);
                    threshold = Misfires.EffectiveFirearmMisfirePolicy.Evaluate(held.Definition.MisfireValue,
                        held.EffectiveCondition, Classes.FirearmTrainingRuntime.Resolve(owner.Unit, kind).ReducedBrokenMisfire,
                        weapon, state.LoadedAmmunition, FavoredClass.Mechanics.FavoredClassEarnedSteps.MisfireReduction(owner.Unit, kind),
                        GunChemist.GunChemistRuntime.MisfireAdjustment(owner.Unit, live, state.LoadedAmmunition, kind));
                }
            }
            return FirearmConditionPresentation.DescribeQualities(snapshot.Definition, state, threshold, wielded);
        }

        [HarmonyPrefix]
        private static bool Prefix(DescriptionBricksBox box, TooltipData data,
            ref bool __result)
        {
            if (box == null || data == null || data.Item == null ||
                !FirearmRuntimeState.IsConfigured)
                return true;

            FirearmItemStateSnapshot firearm;
            string ignored;
            if (!FirearmRuntimeState.Service.TryGetOrCreate(
                data.Item, out firearm, out ignored))
            {
                string unreadable = FirearmRuntimeState.Service.UnreadableReason(data.Item);
                if (unreadable != null) box.Add(DescriptionTemplatesBase.Bricks.SimpleTextBold).SetText(FirearmBarrelPresentation.Unreadable);
                return true;
            }

            box.Add(DescriptionTemplatesBase.Bricks.TitleH2)
                .SetText("Qualities");
            box.Add(DescriptionTemplatesBase.Bricks.Separator2);
            box.Add(DescriptionTemplatesBase.Bricks.SimpleTextBold).SetText(
                Describe(data.Item as Kingmaker.Items.ItemEntityWeapon, firearm));
            var state = firearm.Repository.State;
            if (state.Barrels != null)
            {
                for (int barrel = 0; barrel < FirearmBarrels.Count; barrel++)
                {
                    box.Add(DescriptionTemplatesBase.Bricks.SimpleTextBold).SetText(FirearmBarrelPresentation.Line(state.Barrels, barrel));
                    AddInfusion(box, GunChemistRuntime.Carrier.Of(barrel).Read(data.Item));
                    AddGhostbane(box, Graveslinger.GhostbaneRuntime.DescribeBarrel(data.Item, state, barrel));
                }
                __result = true;
                return false;
            }
            ReloadAmmunitionProfile profile;
            if (ReloadAmmunitionProfileCatalog.TryResolve(state.LoadedAmmunition, out profile))
                box.Add(DescriptionTemplatesBase.Bricks.SimpleTextBold).SetText("Loaded: " + profile.DisplayName);
            else if (state.LoadedRounds == 0)
                box.Add(DescriptionTemplatesBase.Bricks.SimpleTextBold).SetText("Unloaded");

            AddInfusion(box, GunChemistRuntime.Carrier.Instance.Read(data.Item));
            AddGhostbane(box, Graveslinger.GhostbaneRuntime.DescribeBarrel(data.Item, state, 0));
            __result = true;
            return false;
        }

        private static void AddGhostbane(DescriptionBricksBox box, string text)
        {
            if (text != null) box.Add(DescriptionTemplatesBase.Bricks.CursiveText).SetText(text);
        }

        private static void AddInfusion(DescriptionBricksBox box, OrdnanceCarrierRead layer)
        {
            if (layer.Status == OrdnanceCarrierStatus.Present)
            {
                long seconds = layer.Record.RemainingSecondsAt(GunChemistRuntime.GameSeconds());
                if (seconds > 0)
                    box.Add(DescriptionTemplatesBase.Bricks.CursiveText).SetText(
                        string.Format("Alchemical ordnance ({0} {1} remaining)", seconds, seconds == 1 ? "second" : "seconds"));
            }
        }
    }
}
