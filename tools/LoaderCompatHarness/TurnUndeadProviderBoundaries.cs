using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Enums;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.Selection;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private IEnumerable<object> ProviderLateWrapper()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var unit = Game.Instance.Player.MainCharacter.Value;
            var group = ActionBarManager.Instance?.Group.GroupElements.SingleOrDefault(
                value => value.SlotType == ActionBarSlotType.ActivatableAbility);
            var pin = unit.UISettings.GetSlot(TurnPinSlot, unit);
            if (group == null || SelectionManager.Instance.GetSingleSelectedUnit() != unit ||
                !(pin is MechanicActionBarSlotEmpty))
            {
                problems.Add("The late wrapper control requires the selected disposable hero and an empty pin.");
                yield break;
            }

            unit.Stats.Charisma.BaseValue = 18;
            Level(unit, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 3);
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.RequireA));
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.Permission));
            var permission = unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.RequireB));
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.ValidFeature));
            bool qualified = Feat.GetComponents<Prerequisite>().Single().Check(null, unit.Descriptor, null);
            unit.Descriptor.AddFact(Feat);
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.Resource);
            unit.Descriptor.Resources.Restore(pool);
            var child = RouteAction(TurnChannelFixture.Ability, "Child");
            var direct = RouteAction(TurnChannelFixture.Ability, "Direct");
            var turn = child == null ? null : AcquiredDonor(unit, child);
            var bare = unit.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>(TurnChannelFixture.Ability));
            var original = AcquiredDonor(unit, Blueprint<BlueprintAbility>(TurnChannelFixture.Ability));
            var row = new JObject { ["qualified"] = qualified, ["bareDonor"] = bare != null,
                ["child"] = child?.AssetGuid, ["wrapper"] = child?.Parent?.AssetGuid,
                ["donorFullRound"] = original?.RequireFullRoundAction, ["childFullRound"] = turn?.RequireFullRoundAction,
                ["directFullRound"] = AcquiredDonor(unit, direct)?.RequireFullRoundAction,
                ["funded"] = unit.Descriptor.Resources.GetResourceAmount(pool),
                ["turnCost"] = turn?.ResourceCost, ["donorAvailable"] = original?.IsAvailableForCast,
                ["available"] = turn?.IsAvailableForCast };
            if ((bool?)row["donorFullRound"] != true || (bool?)row["childFullRound"] != false ||
                (bool?)row["directFullRound"] != false)
                problems.Add("A Turn form inherited the donor's full-round duration.");
            result["lateWrapper"] = row;
            if (!qualified || bare != null || turn?.IsAvailableForCast != true || child.Parent.AssetGuid != TurnChannelFixture.Wrapper)
            {
                problems.Add("The final wrapper-only grant did not qualify and obtain the usable Turn child.");
                yield break;
            }

            bool wasOpen = group.ToggleState;
            ActionBarSpellsGroup menu = null;
            try
            {
                unit.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = unit, Ability = turn }, TurnPinSlot);
                if (!group.ToggleState) group.OnClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                var wrapperSlot = PaletteSlot(group, child.Parent);
                wrapperSlot?.OnToggleGroupClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                menu = wrapperSlot == null ? null : (ActionBarSpellsGroup)Member(wrapperSlot, "SubGroup");
                row["allowedMenuRows"] = menu == null ? 0 : MenuRows(menu).Select(SlotAbility)
                    .Count(data => data.Blueprint == child && data.IsAvailableForCast);
                row["allowedDirectVisible"] = PaletteSlot(group, direct) != null;
                if ((int)row["allowedMenuRows"] != 1 || (bool)row["allowedDirectVisible"])
                    problems.Add("The final acquired wrapper did not display exactly one Turn row.");
                menu?.Hide(true);

                unit.Descriptor.RemoveFact(permission);
                if (group.ToggleState) group.OnClick();
                group.OnClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                var target = SpawnNative(Skeleton, "WrapperVisibilityTarget", Spot(3f, 0f));
                yield return null;
                int before = unit.Descriptor.Resources.GetResourceAmount(pool), seq = Seq;
                turnSource = child.AssetGuid;
                var stale = new UnitUseAbility(turn, new TargetWrapper(unit));
                bool allowedWithoutPermission = turn.IsAvailableForCast;
                unit.Commands.Run(stale);
                foreach (object step in Settle(0, 12, () => stale.IsFinished ||
                    !unit.Commands.Raw.Any(command => ReferenceEquals(command, stale)))) yield return step;
                var stillDrawn = PaletteSlot(group, child.Parent);
                stillDrawn?.OnToggleGroupClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                menu = stillDrawn == null ? null : (ActionBarSpellsGroup)Member(stillDrawn, "SubGroup");
                var deniedRows = MenuRows(menu).Select(SlotAbility).Where(data => data.Blueprint == child).ToArray();
                var denied = new JObject { ["wrapperSlotStillDrawn"] = stillDrawn != null,
                    ["nativeWrapperHidden"] = unit.Descriptor.Abilities.GetAbility(child.Parent)?.Hidden,
                    ["turnDataVisible"] = turn.IsVisible(), ["turnMenuRows"] = deniedRows.Length,
                    ["usableTurnMenuRows"] = deniedRows.Count(data => data.IsVisible() && data.IsAvailableForCast),
                    ["directVisible"] = PaletteSlot(group, direct) != null, ["available"] = allowedWithoutPermission,
                    ["command"] = stale.Result.ToString(), ["before"] = before,
                    ["after"] = unit.Descriptor.Resources.GetResourceAmount(pool), ["saves"] = Saves(target, seq) };
                row["permissionRemoved"] = denied;
                // The native palette can keep the wrapper icon cached. Judge its Turn rows
                // and the real command, and record both the icon and the underlying hidden state.
                if ((bool?)denied["nativeWrapperHidden"] != true || (bool)denied["turnDataVisible"] ||
                    (int)denied["usableTurnMenuRows"] != 0 || (bool)denied["directVisible"] || allowedWithoutPermission ||
                    stale.Result.ToString() == "Success" || (int)denied["after"] != before || denied["saves"].HasValues)
                    problems.Add("Removing only wrapper visibility left a usable or paying Turn action.");
                if (menu?.gameObject.activeInHierarchy == true) menu.Hide(true);
                unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.RequireB));
                if (group.ToggleState) group.OnClick();
                group.OnClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                var returnedSlot = PaletteSlot(group, child.Parent);
                returnedSlot?.OnToggleGroupClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                menu = returnedSlot == null ? null : (ActionBarSpellsGroup)Member(returnedSlot, "SubGroup");
                row["returned"] = turn.IsAvailableForCast;
                row["returnedGrants"] = unit.Descriptor.Abilities.Enumerable.Count(ability => ability.Blueprint == direct);
                row["returnedUsableRows"] = MenuRows(menu).Select(SlotAbility).Count(data =>
                    data.Blueprint == child && data.IsVisible() && data.IsAvailableForCast);
                if (!(bool)row["returned"] || (int)row["returnedGrants"] != 1 || (int)row["returnedUsableRows"] != 1)
                    problems.Add("Restoring wrapper permission did not recover one usable Turn entry.");
            }
            finally
            {
                if (menu?.gameObject.activeInHierarchy == true) menu.Hide(true);
                if (group.ToggleState != wasOpen) group.OnClick();
                unit.UISettings.SetSlot(pin, TurnPinSlot);
            }
        }

        private IEnumerable<object> ProviderOverriddenPayment()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var unit = FinalCaster("OverriddenChannelPayment", Alignment.TrueNeutral);
            Level(unit, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 3);
            var prerequisite = Feat.GetComponents<Prerequisite>().Single();
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.RequireA));
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.Permission));
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.InvalidFeature));
            bool malformedQualified = prerequisite.Check(null, unit.Descriptor, null);
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.ValidFeature));
            bool validQualified = prerequisite.Check(null, unit.Descriptor, null);
            unit.Descriptor.AddFact(Feat);
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.Resource);
            unit.Descriptor.Resources.Restore(pool);
            var donor = AcquiredDonor(unit, Blueprint<BlueprintAbility>(TurnChannelFixture.Ability));
            var turn = AcquiredDonor(unit, RouteAction(TurnChannelFixture.Ability, "Direct"));
            var row = new JObject { ["malformedQualified"] = malformedQualified, ["overrideQualified"] = validQualified,
                ["donorCost"] = donor?.ResourceCost, ["turnCost"] = turn?.ResourceCost };
            result["overriddenPayment"] = row;
            if (malformedQualified || !validQualified || donor?.ResourceCost != 2 || turn?.ResourceCost != 2)
            {
                problems.Add("Turn misclassified the actual overridden and inherited custom payment implementations.");
                yield break;
            }
            int available = unit.Descriptor.Resources.GetResourceAmount(pool);
            if (available > 1) unit.Descriptor.Resources.Spend(pool, available - 1);
            row["availableAtOne"] = turn.IsAvailableForCast;
            if ((bool)row["availableAtOne"]) problems.Add("The two-use override was affordable at one use.");
            unit.Descriptor.Resources.Restore(pool);
            var target = SpawnNative(Skeleton, "OverriddenChannelPaymentTarget", Spot(3f, 0f));
            target.Descriptor.Faction = unit.Faction;
            yield return null;
            foreach (object step in CastAndRecordDc(unit, turn, target, EffectiveChannelDc(donor), pool, row, "turn", 2))
                yield return step;
        }

        private IEnumerable<object> ProviderShippedAlias()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var unit = Game.Instance.Player.MainCharacter.Value;
            var group = ActionBarManager.Instance?.Group.GroupElements.SingleOrDefault(
                value => value.SlotType == ActionBarSlotType.ActivatableAbility);
            var pin = unit.UISettings.GetSlot(TurnPinSlot, unit);
            if (group == null || SelectionManager.Instance.GetSingleSelectedUnit() != unit ||
                !(pin is MechanicActionBarSlotEmpty) || unit.Descriptor.HasFact(Feat))
            {
                problems.Add("The shipped-alias control needs the selected disposable hero and an empty pin.");
                yield break;
            }

            var ordinary = Blueprint<BlueprintFeature>(ChannelPositive);
            var healAlias = Blueprint<BlueprintFeature>(TurnChannelFixture.ClericHealAlias);
            var directAlias = Blueprint<BlueprintFeature>(TurnChannelFixture.ClericDirectGrant);
            var pool = Blueprint<BlueprintAbilityResource>(ChannelResource);
            var clericDirect = Direct("Cleric");
            var clericChild = (BlueprintAbility)Member(SourceOf("Cleric"), "MenuChild");
            var row = new JObject { ["direct"] = clericDirect.AssetGuid, ["child"] = clericChild.AssetGuid };
            result["shippedAlias"] = row;

            var chooser = FinalCaster("DirectClericGrantOnly", Alignment.TrueNeutral);
            var fighter = Blueprint<BlueprintCharacterClass>(FighterClass);
            Level(chooser, fighter, 2);
            chooser.Stats.Charisma.BaseValue = 16;
            var acquired = chooser.Descriptor.AddFact(directAlias);
            row["secondaryLivePrerequisite"] = Feat.GetComponents<Prerequisite>().Single().Check(null, chooser.Descriptor, null);
            row["secondaryLiveDonor"] = chooser.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>(TurnChannelFixture.ClericHarm)) != null;
            row["secondaryOnlySelection"] = SelectOracleTurn(chooser, fighter, true, directAlias,
                Blueprint<BlueprintAbility>(TurnChannelFixture.ClericHarm));
            row["ordinaryAbsent"] = !chooser.Descriptor.HasFact(ordinary);
            row["grantedAfterSelection"] = chooser.Descriptor.Abilities.GetAbility(clericDirect) != null;
            chooser.Descriptor.RemoveFact(acquired);
            row["lost"] = chooser.Descriptor.Abilities.GetAbility(clericDirect) == null;
            chooser.Descriptor.AddFact(directAlias);
            row["returnedGrants"] = chooser.Descriptor.Abilities.Enumerable.Count(ability => ability.Blueprint == clericDirect);
            if (!(bool)row["secondaryOnlySelection"]["selected"] || !(bool)row["ordinaryAbsent"] ||
                !(bool)row["grantedAfterSelection"] || !(bool)row["lost"] || (int)row["returnedGrants"] != 1)
                problems.Add("The direct secondary grant did not learn Turn, lose the action and recover it once.");

            var earthOnly = FinalCaster("EarthForwardingControl", Alignment.TrueNeutral);
            earthOnly.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.EarthFeature));
            row["earthQualified"] = Feat.GetComponents<Prerequisite>().Single().Check(null, earthOnly.Descriptor, null);
            if ((bool)row["earthQualified"]) problems.Add("Public registration revived the excluded Earth Channel route.");

            unit.Descriptor.AddFact(Feat);
            var native = unit.Descriptor.AddFact(ordinary);
            var oracle = unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(OracleRevelation));
            var oraclePool = Blueprint<BlueprintAbilityResource>(OraclePool);
            unit.Descriptor.Resources.Restore(oraclePool);
            int oracleBefore = unit.Descriptor.Resources.GetResourceAmount(oraclePool);
            var ownership = new JObject();
            row["visibleRows"] = ownership;
            bool wasOpen = group.ToggleState;
            ActionBarSpellsGroup menu = null;
            Fact heal = null;
            try
            {
                foreach (string owner in new[] { "ordinary", "both", "healOnly", "directOnly", "ordinaryReturned" })
                {
                    if (owner == "both") heal = unit.Descriptor.AddFact(healAlias);
                    if (owner == "healOnly")
                    {
                        // Establish the alternate on its own native pool grant. The engine treats
                        // consecutive Remove/AddAbilityResources for a shared pool as ownership changes.
                        unit.Descriptor.RemoveFact(heal);
                        unit.Descriptor.RemoveFact(native);
                        heal = unit.Descriptor.AddFact(healAlias);
                    }
                    if (owner == "directOnly")
                    {
                        unit.Descriptor.RemoveFact(heal);
                        unit.Descriptor.AddFact(directAlias);
                    }
                    if (owner == "ordinaryReturned")
                    {
                        unit.Descriptor.RemoveFact(unit.Descriptor.GetFact(directAlias));
                        unit.Descriptor.AddFact(ordinary);
                    }
                    unit.Descriptor.Resources.Restore(pool);
                    if (group.ToggleState) group.OnClick();
                    group.OnClick();
                    for (int frame = 0; frame < 20; frame++) yield return null;
                    var paletteDirect = PaletteSlot(group, clericDirect);
                    var wrapperSlot = PaletteSlot(group, clericChild.Parent);
                    wrapperSlot?.OnToggleGroupClick();
                    for (int frame = 0; frame < 20; frame++) yield return null;
                    menu = wrapperSlot == null ? null : (ActionBarSpellsGroup)Member(wrapperSlot, "SubGroup");
                    var menuRows = menu == null ? Array.Empty<AbilityData>() : MenuRows(menu).Select(SlotAbility)
                        .Where(data => data.Blueprint == clericChild && data.IsAvailableForCast).ToArray();
                    bool directVisible = paletteDirect != null && SlotAbility(paletteDirect).IsAvailableForCast;
                    bool expectMenu = owner != "healOnly" && owner != "directOnly";
                    int grantCount = unit.Descriptor.Abilities.Enumerable.Count(ability => ability.Blueprint == clericDirect);
                    var directFact = unit.Descriptor.Abilities.GetAbility(clericDirect);
                    var witness = new JObject { ["directVisible"] = directVisible, ["nativeDirectHidden"] = directFact?.Hidden,
                        ["nativeDirectAvailable"] = directFact?.Data.IsAvailableForCast,
                        ["clericUses"] = unit.Descriptor.Resources.GetResourceAmount(pool),
                        ["menuRows"] = new JArray(menuRows.Select(data => data.Blueprint.AssetGuid)), ["grants"] = grantCount };
                    ownership[owner] = witness;
                    if (directVisible == expectMenu || menuRows.Length != (expectMenu ? 1 : 0) || grantCount != 1)
                        problems.Add("The native Cleric palette did not expose exactly one usable action for " + owner + ".");
                    if (owner == "ordinary" && menuRows.Length == 1)
                        unit.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = unit, Ability = menuRows[0] }, TurnPinSlot);
                    if (owner == "both")
                    {
                        var pinned = unit.UISettings.GetSlot(TurnPinSlot, unit).GetContentData() as AbilityData;
                        row["pinAfterAlias"] = pinned?.Blueprint.AssetGuid;
                        if (pinned?.Blueprint != clericChild || !pinned.IsAvailableForCast)
                            problems.Add("Adding the paired heal alias changed the usable shipped pin.");
                    }
                    if (menu?.gameObject.activeInHierarchy == true) menu.Hide(true);
                }

                row["oracleBefore"] = oracleBefore;
                row["oracleAfter"] = unit.Descriptor.Resources.GetResourceAmount(oraclePool);
                if ((int)row["oracleAfter"] != oracleBefore) problems.Add("Changing Cleric grants touched the independent Oracle pool.");
                var variants = clericChild.Parent.GetComponent<AbilityVariants>();
                var before = variants.Variants;
                try
                {
                    variants.Variants = before.Concat(new[] { clericChild }).ToArray();
                    var duplicate = PlacementProblems(LiveCases(), null);
                    row["duplicateControl"] = new JArray(duplicate);
                    if (!duplicate.Any(value => value.Contains("child appears 2 times")))
                        problems.Add("The placement observer missed a deliberate duplicate entry.");
                }
                finally { variants.Variants = before; }
            }
            finally
            {
                if (menu?.gameObject.activeInHierarchy == true) menu.Hide(true);
                if (group.ToggleState != wasOpen) group.OnClick();
                unit.UISettings.SetSlot(pin, TurnPinSlot);
                unit.Descriptor.RemoveFact(oracle);
            }
        }



        private IEnumerable<object> ProviderExtraMissingMenu()
        {
            object paladin = SourceOf("Paladin");
            var ordinary = (BlueprintAbility)Member(paladin, "MenuChild");
            var extra = (BlueprintAbility)Member(paladin, "ExtraMenuChild");
            var donor = (BlueprintAbility)Member(paladin, "ExtraHarm");
            var oracle = RouteAction(OracleHarm, "Child");
            var engine = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "CallOfTheWild")
                .GetType("CallOfTheWild.ChannelEnergyEngine", true);
            var improved = (BlueprintUnitFact)engine.GetField("improved_channel", Any).GetValue(null);
            var bonus = improved.ComponentsArray.Single(component => component.GetType().Name == "IncreaseSpecifiedSpellsDC");
            var listed = (BlueprintAbility[])bonus.GetType().GetField("spells", Any).GetValue(bonus);
            Func<BlueprintAbility, int> rows = child => child?.Parent?.GetComponent<AbilityVariants>()?
                .Variants?.Count(variant => variant == child) ?? 0;
            var data = new JObject { ["extraStatus"] = (string)Member(set, "ExtraRouteStatus"),
                ["absentDonorVariant"] = ordinary.Parent != null &&
                    !ordinary.Parent.GetComponent<AbilityVariants>().Variants.Contains(donor),
                ["extraResolved"] = extra != null && ReferenceEquals(Blueprint<BlueprintAbility>(extra.AssetGuid), extra),
                ["extraMenuChild"] = extra?.Parent?.AssetGuid, ["ordinaryRows"] = rows(ordinary),
                ["independentRows"] = rows(oracle), ["ordinaryBonus"] = listed.Contains(ordinary),
                ["independentBonus"] = listed.Contains(oracle) };
            result["missingExtraMenu"] = data;
            if ((string)data["extraStatus"] != "present" || !(bool)data["absentDonorVariant"] ||
                !(bool)data["extraResolved"] || extra?.Parent != null || rows(ordinary) != 1 || rows(oracle) != 1 ||
                !(bool)data["ordinaryBonus"] || !(bool)data["independentBonus"])
                problems.Add("One absent Paladin Extra variant affected a healthy ordinary or independent channel integration.");
            yield break;
        }



        private IEnumerable<object> ProviderShippedCost()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var unit = FinalCaster("ShippedChannelBaseCost", Alignment.TrueNeutral);
            Level(unit, Blueprint<BlueprintCharacterClass>(ClericClass), 4);
            Level(unit, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 3);
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(ChannelPositive));
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(OracleRevelation));
            unit.Descriptor.AddFact(Feat);
            var clericPool = Blueprint<BlueprintAbilityResource>(ChannelResource);
            var oraclePool = Blueprint<BlueprintAbilityResource>(OraclePool);
            unit.Descriptor.Resources.Restore(clericPool);
            unit.Descriptor.Resources.Restore(oraclePool);
            var turn = ActionData(unit, "Cleric");
            var oracle = AcquiredDonor(unit, RouteAction(OracleHarm, "Child"));
            var donor = AcquiredDonor(unit, Blueprint<BlueprintAbility>(ExpectedSources.Single(source => source.Kind == "Cleric").NativeHarm));
            var row = new JObject { ["feat"] = Feat.AssetGuid, ["flight"] = Fleeing.AssetGuid,
                ["cleric"] = turn?.Blueprint.AssetGuid, ["oracle"] = oracle?.Blueprint.AssetGuid,
                ["resolvedShippedActions"] = new JArray(ExpectedSources.SelectMany(source =>
                    new[] { (BlueprintAbility)Member(SourceOf(source.Kind), "Direct"), (BlueprintAbility)Member(SourceOf(source.Kind), "MenuChild") })
                    .Where(action => ReferenceEquals(Blueprint<BlueprintAbility>(action.AssetGuid), action)).Select(action => action.AssetGuid)),
                ["description"] = turn?.Blueprint.Description, ["baseCharge"] = donor?.ResourceCost };
            result["shippedBaseCost"] = row;
            if (turn?.ResourceCost != 2 || donor?.ResourceCost != 2 || oracle?.IsAvailableForCast != true ||
                ((JArray)row["resolvedShippedActions"]).Count != 8)
            {
                problems.Add("The changed base charge disabled a released identity or mispriced the native Turn route.");
                yield break;
            }
            int fund = unit.Descriptor.Resources.GetResourceAmount(clericPool);
            if (fund > 1) unit.Descriptor.Resources.Spend(clericPool, fund - 1);
            row["availableAtOne"] = turn.IsAvailableForCast;
            if ((bool)row["availableAtOne"]) problems.Add("The shipped two-use turn was affordable at one use.");
            unit.Descriptor.Resources.Restore(clericPool);
            var first = SpawnNative(Skeleton, "ChangedBaseCostClericTarget", Spot(3f, 0f));
            first.Descriptor.Faction = unit.Faction;
            yield return null;
            foreach (object step in CastAndRecordDc(unit, turn, first, EffectiveChannelDc(donor), clericPool, row, "clericCast", 2))
                yield return step;
            first.Descriptor.RemoveFact(Blueprint<BlueprintFeature>(UndeadType));
            var second = SpawnNative(Skeleton, "ChangedBaseCostOracleTarget", Spot(3f, 0f));
            second.Descriptor.Faction = unit.Faction;
            yield return null;
            var oracleDonor = AcquiredDonor(unit, Blueprint<BlueprintAbility>(OracleHarm));
            foreach (object step in CastAndRecordDc(unit, oracle, second, EffectiveChannelDc(oracleDonor), oraclePool, row, "oracleCast"))
                yield return step;
        }
    }
}

