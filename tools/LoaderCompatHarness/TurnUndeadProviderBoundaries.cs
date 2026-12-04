using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Facts;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.Enums;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.Selection;
using Kingmaker.UI.Tooltip;
using TMPro;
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
        private IEnumerable<object> ProviderLateWrapper(bool visibleDenied = false)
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
            var initialSelection = SelectionManager.Instance.SelectedUnits.ToArray();
            var initialCharacter = Kingmaker.UI.Group.GroupController.Instance?.GetCurrentCharacter();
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
                var alternate = unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.DirectLateGrant));
                if (group.ToggleState) group.OnClick();
                group.OnClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                var visible = PaletteSlot(group, direct);
                var visibleAction = SlotAbility(visible);
                var alternateCast = new JObject { ["paletteCount"] = visible == null ? 0 : 1,
                    ["visible"] = visibleAction?.IsVisible(), ["available"] = visibleAction?.IsAvailableForCast,
                    ["hiddenChildAvailable"] = turn.IsAvailableForCast };
                row["alternateWhenWrapperHidden"] = alternateCast;
                alternateCast["wrapperHidden"] = unit.Descriptor.Abilities.GetAbility(child.Parent)?.Hidden;
                if ((bool?)alternateCast["wrapperHidden"] != !visibleDenied)
                    problems.Add("The observer did not establish the requested wrapper visibility state.");
                if (visibleAction?.IsAvailableForCast != true || turn.IsAvailableForCast)
                    problems.Add("A hidden canonical wrapper displaced the acquired direct route.");
                else
                {
                    var alternateTarget = SpawnNative(Skeleton, "VisibleAlternateTarget", NearCaster(unit, 3f, 0f));
                    alternateCast["targetEnemy"] = alternateTarget.IsEnemy(unit);
                    yield return null;
                    var native = unit.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>(TurnChannelFixture.Ability)).Data;
                    foreach (object step in CastAndRecordDc(unit, visibleAction, alternateTarget,
                        EffectiveChannelDc(native), pool, alternateCast, "cast", visibleAction.ResourceCost)) yield return step;
                    alternateTarget.Destroy();
                }
                int balance = unit.Descriptor.Resources.GetResourceAmount(pool);
                if (balance > 0) unit.Descriptor.Resources.Spend(pool, balance);
                bool emptyDirect = visibleAction?.IsVisible() == true;
                bool emptyMenu = turn.IsVisible();
                alternateCast["emptyDirectVisible"] = emptyDirect;
                alternateCast["emptyMenuVisible"] = emptyMenu;
                alternateCast["emptyAvailable"] = visibleAction?.IsAvailableForCast == true || turn.IsAvailableForCast;
                if (emptyDirect == emptyMenu || (bool)alternateCast["emptyAvailable"] ||
                    (visibleDenied ? !emptyMenu : !emptyDirect))
                    problems.Add("An exhausted route must show one disabled action through its visible path.");
                unit.Descriptor.Resources.Restore(pool);
                unit.Descriptor.RemoveFact(alternate);

                if (group.ToggleState) group.OnClick();
                group.OnClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                var target = SpawnNative(Skeleton, "WrapperVisibilityTarget", NearCaster(unit, 3f, 0f));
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
                if ((bool?)denied["nativeWrapperHidden"] != !visibleDenied || (bool)denied["turnDataVisible"] != visibleDenied ||
                    (int)denied["usableTurnMenuRows"] != 0 || (bool)denied["directVisible"] || allowedWithoutPermission ||
                    stale.Result.ToString() == "Success" || (int)denied["after"] != before || denied["saves"].HasValues)
                    problems.Add("Removing only wrapper visibility left a usable or paying Turn action.");
                if (menu?.gameObject.activeInHierarchy == true) menu.Hide(true);
                target.Destroy();
                unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.RequireB));
                row["returnedFromAcquiredPath"] = turn.IsAvailableForCast;
                row["returnedWrapperHidden"] = unit.Descriptor.Abilities.GetAbility(child.Parent)?.Hidden;
                if (group.ToggleState) group.OnClick();
                // Ask the native bar to rebuild its cached palette through the normal selection path.
                SelectionFixture.Set("empty");
                yield return null;
                SelectionFixture.Set("main");
                for (int frame = 0; frame < 20; frame++) yield return null;
                group = ActionBarManager.Instance?.Group.GroupElements.SingleOrDefault(
                    value => value.SlotType == ActionBarSlotType.ActivatableAbility) ?? group;
                if (!group.ToggleState) group.OnClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                var returnedSlot = PaletteSlot(group, child.Parent);
                returnedSlot?.OnToggleGroupClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                menu = returnedSlot == null ? null : (ActionBarSpellsGroup)Member(returnedSlot, "SubGroup");
                row["returned"] = turn.IsAvailableForCast;
                row["returnedWrapperSlot"] = returnedSlot != null;
                row["returnedDirectVisible"] = PaletteSlot(group, direct) != null;
                row["returnedGrants"] = unit.Descriptor.Abilities.Enumerable.Count(ability => ability.Blueprint == direct);
                row["returnedUsableRows"] = MenuRows(menu).Select(SlotAbility).Count(data =>
                    data.Blueprint == child && data.IsVisible() && data.IsAvailableForCast);
                if (!(bool)row["returned"] || (int)row["returnedGrants"] != 1 || (int)row["returnedUsableRows"] != 1 ||
                    (bool)row["returnedDirectVisible"])
                    problems.Add("Restoring wrapper permission did not recover one usable Turn entry.");
            }
            finally
            {
                if (menu?.gameObject.activeInHierarchy == true) menu.Hide(true);
                if (group.ToggleState != wasOpen) group.OnClick();
                unit.UISettings.SetSlot(pin, TurnPinSlot);
                SelectionFixture.Restore(initialSelection, initialCharacter);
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

        private IEnumerable<object> ProviderStockHeal(bool missingHarm = false)
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var unit = FinalCaster("StockCalculatorFreeClericHeal", Alignment.TrueNeutral);
            unit.Stats.Charisma.BaseValue = 18;
            unit.Stats.Wisdom.BaseValue = 24;
            var cleric = Blueprint<BlueprintCharacterClass>(ClericClass);
            var fighter = Blueprint<BlueprintCharacterClass>("48ac8db94d5de7645906c7d0ad3bcfbd");
            for (int i = 0; i < 4; i++) unit.Descriptor.Progression.AddClassLevel(cleric);
            for (int i = 0; i < 2; i++) unit.Descriptor.Progression.AddClassLevel(fighter);
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.ClericHealAlias));
            unit.Descriptor.AddFact(Feat);
            var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.ClericHarm);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.ClericHeal);
            var payment = heal.GetComponent<AbilityResourceLogic>();
            unit.Descriptor.Resources.Restore(payment.RequiredResource);
            var turn = AcquiredDonor(unit, missingHarm ? RouteAction(TurnChannelFixture.ClericHeal, "Direct") : Direct("Cleric"));
            int stockDc = 10 + unit.Descriptor.Progression.GetClassLevel(cleric) / 2 + unit.Stats.Charisma.Bonus;
            int modifiedDc = 10 + unit.Descriptor.Progression.GetClassLevel(fighter) / 2 + unit.Stats.Wisdom.Bonus;
            var row = new JObject { ["heal"] = heal.AssetGuid, ["harmAcquired"] = AcquiredDonor(unit, harm) != null,
                ["harmPayment"] = harm.GetComponent<AbilityResourceLogic>() != null,
                ["qualified"] = Feat.GetComponents<Prerequisite>().Single().Check(null, unit.Descriptor, null),
                ["healCalculators"] = heal.GetComponents<ContextAbilityParamsCalculator>().Count(), ["stockDc"] = stockDc,
                ["independentHarmDc"] = modifiedDc, ["description"] = turn?.Blueprint.Description };
            result["stockHeal"] = row;
            if (stockDc == modifiedDc || (bool)row["harmAcquired"] || (int)row["healCalculators"] != 0 ||
                !(bool)row["qualified"] || (bool)row["harmPayment"] == missingHarm ||
                AcquiredDonor(unit, heal) == null || turn?.IsAvailableForCast != true)
            {
                problems.Add("The stock heal witness did not isolate the calculator-free Cleric path.");
                yield break;
            }
            foreach (object step in CaptureTurnRecovery(unit, turn, stockDc, payment.RequiredResource, row,
                () => unit.Stats.Charisma.BaseValue = 8)) yield return step;
        }

        private IEnumerable<object> ProviderExtraHealWithoutHarm()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var unit = FinalCaster("IndependentExtraHeal", Alignment.LawfulGood);
            var paladin = ExpectedSources.Single(source => source.Kind == "Paladin");
            var paladinClass = Blueprint<BlueprintCharacterClass>(paladin.ClassGuid);
            var fighter = Blueprint<BlueprintCharacterClass>("48ac8db94d5de7645906c7d0ad3bcfbd");
            Level(unit, fighter, 2);
            for (int i = 0; i < 4; i++) unit.Descriptor.Progression.AddClassLevel(paladinClass);
            var grant = Blueprint<BlueprintFeature>(TurnChannelFixture.ExtraSecondary);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.PaladinExtraHeal);
            var pool = heal.GetComponent<AbilityResourceLogic>().RequiredResource;
            unit.Descriptor.AddFact(grant);
            var row = new JObject { ["selection"] = SelectOracleTurn(unit, fighter, true, grant, heal) };
            result["independentExtraHeal"] = row;
            var cotw = AppDomain.CurrentDomain.GetAssemblies().Single(assembly => assembly.GetName().Name == "CallOfTheWild");
            var extraFeat = SafeTypes(cotw).Select(type => type.GetField("paladin_channel_extra", Any))
                .First(field => field != null).GetValue(null) as BlueprintFeature;
            unit.Descriptor.AddFact(extraFeat);
            unit.Descriptor.Resources.Restore(pool);
            var direct = RouteAction(heal.AssetGuid, "Direct");
            var native = AcquiredDonor(unit, heal);
            var action = AcquiredDonor(unit, direct);
            row["direct"] = direct?.AssetGuid;
            row["available"] = action?.IsAvailableForCast;
            row["price"] = action?.ResourceCost;

            var refused = FinalCaster("RejectedExtraHarm", Alignment.LawfulGood);
            Level(refused, fighter, 2);
            var brokenGrant = Blueprint<BlueprintFeature>(TurnChannelFixture.BrokenExtraHarmGrant);
            var harm = Blueprint<BlueprintAbility>(CotwPaladinExtraHarm);
            refused.Descriptor.AddFact(brokenGrant);
            refused.Descriptor.AddFact(extraFeat);
            row["brokenHarmSelection"] = SelectOracleTurn(refused, fighter, false, brokenGrant, harm);
            refused.Descriptor.AddFact(Feat);
            row["brokenHarmHasTurn"] = AcquiredDonor(refused, direct) != null;
            if (!(bool)row["selection"]["selected"] || (bool)row["brokenHarmSelection"]["selectable"] ||
                (bool)row["brokenHarmHasTurn"] || action?.IsAvailableForCast != true ||
                harm.GetComponent<AbilityResourceLogic>() != null)
            {
                problems.Add("Extra heal and its rejected harm counterpart did not qualify independently.");
                yield break;
            }

            var target = SpawnNative(Skeleton, "IndependentExtraHealTarget", NearCaster(unit, 3f, 0f));
            target.Descriptor.Faction = unit.Faction;
            yield return null;
            foreach (var step in CastAndRecordDc(unit, action, target, EffectiveChannelDc(native), pool, row, "cast",
                native.ResourceCost)) yield return step;
        }

        private IEnumerable<object> ProviderShippedPool()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var unit = Game.Instance.Player.MainCharacter.Value;
            var paladin = ExpectedSources.Single(source => source.Kind == "Paladin");
            unit.Descriptor.Alignment.Set(Alignment.LawfulGood);
            Level(unit, Blueprint<BlueprintCharacterClass>(paladin.ClassGuid), 4);
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(paladin.Feature));
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.MovedPaladinPoolGrant));
            unit.Descriptor.AddFact(Feat);
            var moved = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.MovedPaladinPool);
            var ordinary = Blueprint<BlueprintAbilityResource>(paladin.Resource);
            unit.Descriptor.Resources.Restore(moved);
            unit.Descriptor.Resources.Restore(ordinary);
            var native = AcquiredDonor(unit, Blueprint<BlueprintAbility>(paladin.NativeHarm));
            var child = (BlueprintAbility)Member(SourceOf("Paladin"), "MenuChild");
            var action = AcquiredDonor(unit, child);
            var row = new JObject { ["releasedChild"] = child.AssetGuid, ["description"] = child.Description,
                ["layOnHandsBefore"] = unit.Descriptor.Resources.GetResourceAmount(ordinary) };
            result["movedPaladinPool"] = row;
            if (action?.IsAvailableForCast != true || action.ResourceCost != 2 ||
                native.Blueprint.GetComponent<AbilityResourceLogic>().RequiredResource != moved || child.Description.Contains("Lay on Hands"))
            {
                problems.Add("The released Paladin action did not identify its admitted replacement pool.");
                yield break;
            }
            foreach (var step in RenderAcquiredChannelTooltip(unit, action, row, "Harbor Mercy Charge",
                "2 uses of Harbor Mercy Charge", "turn-paladin-moved-pool")) yield return step;
            var target = SpawnNative(Skeleton, "MovedPaladinPoolTarget", NearCaster(unit, 3f, 0f));
            yield return null;
            foreach (var step in CastAndRecordDc(unit, action, target, EffectiveChannelDc(native), moved, row, "cast", 2))
                yield return step;
            row["layOnHandsAfter"] = unit.Descriptor.Resources.GetResourceAmount(ordinary);
            if ((int)row["layOnHandsBefore"] == 0 || (int)row["layOnHandsAfter"] != (int)row["layOnHandsBefore"])
                problems.Add("The moved payment touched or failed to fund the stock Lay on Hands control.");
        }

        private IEnumerable<object> ProviderConflictingClericText()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var unit = Game.Instance.Player.MainCharacter.Value;
            unit.Stats.Charisma.BaseValue = 18;
            Level(unit, Blueprint<BlueprintCharacterClass>(ClericClass), 4);
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.ClericHealAlias));
            unit.Descriptor.AddFact(Feat);
            var donor = AcquiredDonor(unit, Blueprint<BlueprintAbility>(TurnChannelFixture.ClericHeal));
            var pool = donor.Blueprint.GetComponent<AbilityResourceLogic>().RequiredResource;
            unit.Descriptor.Resources.Restore(pool);
            var action = AcquiredDonor(unit, Direct("Cleric"));
            var row = new JObject { ["description"] = action?.Blueprint.Description, ["price"] = action?.ResourceCost };
            result["clericTextFallback"] = row;
            if (action?.IsAvailableForCast != true || action.ResourceCost != 2 ||
                !action.Blueprint.Description.Contains("channel's own pool"))
            {
                problems.Add("The heal owner did not retain truthful payment text after the key collision.");
                yield break;
            }
            foreach (var step in RenderAcquiredChannelTooltip(unit, action, row, "channel's own pool",
                "cost can vary", "turn-cleric-conflict-fallback")) yield return step;
            var target = SpawnNative(Skeleton, "TextFallbackHealTarget", NearCaster(unit, 3f, 0f));
            yield return null;
            foreach (var step in CastAndRecordDc(unit, action, target, EffectiveChannelDc(donor), pool, row, "cast", 2))
                yield return step;
            row["foreignEntriesPreserved"] = new[] { Kingmaker.Localization.LocalizationManager.CurrentPack,
                Kingmaker.Localization.LocalizationManager.CurrentPackFast }.All(pack =>
                    pack.Strings[TurnChannelFixture.ClericAcquiredConflictKey] == TurnChannelFixture.ForeignAcquiredText);
            if (!(bool)row["foreignEntriesPreserved"]) problems.Add("The fallback overwrote a foreign description.");
        }

        private IEnumerable<object> ProviderExtraSecondary(bool brokenOrdinary = false, bool fixedExtraPrice = false)
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var unit = FinalCaster("PaladinExtraSecondary", Alignment.LawfulGood);
            var paladin = ExpectedSources.Single(source => source.Kind == "Paladin");
            var fighter = Blueprint<BlueprintCharacterClass>("48ac8db94d5de7645906c7d0ad3bcfbd");
            var paladinClass = Blueprint<BlueprintCharacterClass>(paladin.ClassGuid);
            Level(unit, fighter, 2);
            for (int i = 0; i < 4; i++) unit.Descriptor.Progression.AddClassLevel(paladinClass);
            var grant = Blueprint<BlueprintFeature>(TurnChannelFixture.ExtraSecondary);
            var applied = unit.Descriptor.AddFact(grant);
            var extra = Blueprint<BlueprintAbility>(CotwPaladinExtraHarm);
            var pool = extra.GetComponent<AbilityResourceLogic>().RequiredResource;
            var selection = SelectOracleTurn(unit, fighter, true, grant, extra);
            var direct = RouteAction(CotwPaladinExtraHarm, "Direct");
            var child = RouteAction(CotwPaladinExtraHarm, "Child");
            var action = AcquiredDonor(unit, direct);
            var ordinary = Blueprint<BlueprintAbility>(paladin.NativeHarm);
            int expectedPrice = fixedExtraPrice ? 2 : 1;
            var row = new JObject { ["selection"] = selection, ["child"] = child.AssetGuid,
                ["childResolves"] = ReferenceEquals(Blueprint<BlueprintAbility>(child.AssetGuid), child),
                ["ordinaryGranted"] = unit.Descriptor.HasFact(Blueprint<BlueprintFeature>(paladin.Feature)),
                ["nominal"] = extra.GetComponent<AbilityResourceLogic>().Amount, ["price"] = action?.ResourceCost,
                ["distinctSpawnEffects"] = child.GetComponents<AbilitySpawnFx>().Select(fx => fx.name).Distinct().Count(),
                ["ordinaryAlignmentChecks"] = ordinary.GetComponents<AbilityCasterAlignment>().Count(),
                ["ordinaryPaymentPresent"] = ordinary.GetComponent<AbilityResourceLogic>() != null,
                ["oracleMenu"] = RouteAction(OracleHarm, "Child").Parent?.AssetGuid };
            result["extraSecondary"] = row;
            if (!(bool)selection["selected"] || (bool)row["ordinaryGranted"] ||
                (bool?)row["childResolves"] != true || (int)row["nominal"] != (fixedExtraPrice ? 2 : brokenOrdinary ? 1 : 0) ||
                action?.ResourceCost != expectedPrice || (bool)row["ordinaryPaymentPresent"] == brokenOrdinary ||
                !brokenOrdinary && !fixedExtraPrice && ((int)row["distinctSpawnEffects"] != 2 || (int)row["ordinaryAlignmentChecks"] != 2) ||
                row["oracleMenu"].Type == JTokenType.Null)
            {
                problems.Add("The secondary Extra grant, payment or repeated-component control failed its setup.");
                yield break;
            }
            row["usesBeforeNativeExtraFeat"] = unit.Descriptor.Resources.GetResourceAmount(pool);
            var cotw = AppDomain.CurrentDomain.GetAssemblies().Single(assembly => assembly.GetName().Name == "CallOfTheWild");
            var extraFeat = SafeTypes(cotw).Select(type => type.GetField("paladin_channel_extra", Any))
                .First(field => field != null).GetValue(null) as BlueprintFeature;
            unit.Descriptor.AddFact(extraFeat);
            unit.Descriptor.Resources.Restore(pool);
            row["usesWithNativeExtraFeat"] = unit.Descriptor.Resources.GetResourceAmount(pool);
            row["nativeExtraFeat"] = extraFeat.AssetGuid;
            row["nativeDonorAvailable"] = AcquiredDonor(unit, extra)?.IsAvailableForCast;
            var target = SpawnNative(Skeleton, "PaladinExtraSecondaryTarget", Spot(3f, 0f));
            target.Descriptor.Faction = unit.Faction;
            yield return null;
            foreach (object step in CastAndRecordDc(unit, action, target, EffectiveChannelDc(AcquiredDonor(unit, extra)),
                pool, row, "cast", expectedPrice)) yield return step;
            target.Descriptor.RemoveFact(Blueprint<BlueprintFeature>(UndeadType));

            var menuOwner = fixedExtraPrice ? Game.Instance.Player.MainCharacter.Value :
                FinalCaster("ReleasedPaladinExtraMenu", Alignment.LawfulGood);
            menuOwner.Descriptor.Alignment.Set(Alignment.LawfulGood);
            Level(menuOwner, paladinClass, 4);
            var ownedChannel = Blueprint<BlueprintFeature>(paladin.Feature);
            if (!menuOwner.Descriptor.HasFact(ownedChannel)) menuOwner.Descriptor.AddFact(ownedChannel);
            menuOwner.Descriptor.AddFact(extraFeat);
            menuOwner.Descriptor.AddFact(Feat);
            menuOwner.Descriptor.Resources.Restore(pool);
            var released = AcquiredDonor(menuOwner, child);
            var layOnHands = Blueprint<BlueprintAbilityResource>(paladin.Resource);
            int ordinaryBefore = menuOwner.Descriptor.Resources.GetResourceAmount(layOnHands);
            row["released"] = new JObject { ["identity"] = child.AssetGuid, ["wrapper"] = child.Parent?.AssetGuid,
                ["availability"] = released?.IsAvailableForCast, ["price"] = released?.ResourceCost,
                ["description"] = child.Description };
            if (child.AssetGuid != "6e07413d323c48dc83e3e376658ba1f7" || released?.ResourceCost != expectedPrice ||
                released.IsAvailableForCast != true || fixedExtraPrice && !child.Description.Contains("2 uses of Paladin Extra Channel"))
                problems.Add("The released Extra child did not expose its installed payment and description.");
            if (fixedExtraPrice && released != null)
                foreach (var step in RenderAcquiredChannelTooltip(menuOwner, released, (JObject)row["released"],
                    "2 uses of Paladin Extra Channel", "2 uses of Paladin Extra Channel", "turn-extra-fixed-two-tooltip"))
                    yield return step;
            var menuTarget = SpawnNative(Skeleton, "ReleasedExtraMenuTarget", NearCaster(menuOwner, 3f, 0f));
            if (!fixedExtraPrice) menuTarget.Descriptor.Faction = menuOwner.Faction;
            yield return null;
            foreach (var step in CastAndRecordDc(menuOwner, released, menuTarget,
                EffectiveChannelDc(AcquiredDonor(menuOwner, extra)), pool, (JObject)row["released"], "cast", expectedPrice))
                yield return step;
            int ordinaryAfter = menuOwner.Descriptor.Resources.GetResourceAmount(layOnHands);
            row["released"]["layOnHandsBefore"] = ordinaryBefore;
            row["released"]["layOnHandsAfter"] = ordinaryAfter;
            if (ordinaryAfter != ordinaryBefore) problems.Add("The released Extra child debited ordinary Lay on Hands.");
            menuTarget.Destroy();

            unit.Descriptor.RemoveFact(applied);
            row["lost"] = AcquiredDonor(unit, direct) == null && !action.IsAvailableForCast;
            unit.Descriptor.AddFact(grant);
            unit.Descriptor.Resources.Restore(pool);
            row["returned"] = AcquiredDonor(unit, direct)?.IsAvailableForCast;
            row["returnedCount"] = unit.Descriptor.Abilities.Enumerable.Count(ability => ability.Blueprint == direct);
            if (!(bool)row["lost"] || (bool?)row["returned"] != true || (int)row["returnedCount"] != 1)
                problems.Add("The isolated Extra Channel grant did not reconcile on loss and return.");

            if (fixedExtraPrice) yield break;
            if (brokenOrdinary)
            {
                var ordinaryOnly = FinalCaster("BrokenOrdinaryPaladinPayment", Alignment.LawfulGood);
                ordinaryOnly.Descriptor.AddFact(Blueprint<BlueprintFeature>(paladin.Feature));
                ordinaryOnly.Descriptor.AddFact(Feat);
                var ordinaryChild = (BlueprintAbility)Member(SourceOf("Paladin"), "MenuChild");
                row["ordinaryChildResolves"] = Blueprint<BlueprintAbility>(ordinaryChild.AssetGuid) == ordinaryChild;
                row["ordinaryRouteDenied"] = AcquiredDonor(ordinaryOnly, Direct("Paladin")) == null;
                if (!(bool)row["ordinaryChildResolves"] || !(bool)row["ordinaryRouteDenied"])
                    problems.Add("A broken ordinary payment was executable or lost its released identity.");
                yield break;
            }

            var paladinUnit = FinalCaster("RepeatedPaladinAlignment", Alignment.LawfulGood);
            Level(paladinUnit, paladinClass, 4);
            var ordinaryFeature = Blueprint<BlueprintFeature>(paladin.Feature);
            if (!paladinUnit.Descriptor.HasFact(ordinaryFeature)) paladinUnit.Descriptor.AddFact(ordinaryFeature);
            paladinUnit.Descriptor.AddFact(Feat);
            var ordinaryPool = ordinary.GetComponent<AbilityResourceLogic>().RequiredResource;
            paladinUnit.Descriptor.Resources.Restore(ordinaryPool);
            var controllable = Game.Instance.Player.ControllableCharacters;
            bool newlyControlled = !controllable.Contains(paladinUnit);
            if (newlyControlled) controllable.Add(paladinUnit);
            try
            {
                var ordinaryTurn = AcquiredDonor(paladinUnit, (BlueprintAbility)Member(SourceOf("Paladin"), "MenuChild"));
                var permittedTarget = SpawnNative(Skeleton, "RepeatedPaladinRestrictionTarget", Spot(3f, 0f));
                permittedTarget.Descriptor.Faction = paladinUnit.Faction;
                yield return null;
                foreach (object step in CastAndRecordDc(paladinUnit, ordinaryTurn, permittedTarget,
                    EffectiveChannelDc(AcquiredDonor(paladinUnit, ordinary)), ordinaryPool, row, "lawfulGoodCast", 2)) yield return step;
                paladinUnit.Descriptor.Alignment.Set(Alignment.NeutralGood);
                paladinUnit.Descriptor.Resources.Restore(ordinaryPool);
                int before = paladinUnit.Descriptor.Resources.GetResourceAmount(ordinaryPool);
                int seq = Seq;
                turnSource = ordinaryTurn.Blueprint.AssetGuid;
                bool available = ordinaryTurn.IsAvailableForCast;
                var refused = new UnitUseAbility(ordinaryTurn, new TargetWrapper(paladinUnit));
                paladinUnit.Commands.Run(refused);
                foreach (var step in Settle(0, 14, () => refused.IsFinished ||
                    !paladinUnit.Commands.Raw.Any(command => ReferenceEquals(command, refused)))) yield return step;
                int after = paladinUnit.Descriptor.Resources.GetResourceAmount(ordinaryPool);
                var saves = Saves(permittedTarget, seq);
                row["neutralGoodCast"] = new JObject { ["available"] = available, ["command"] = refused.Result.ToString(),
                    ["before"] = before, ["after"] = after, ["saves"] = saves,
                    ["nativeAvailable"] = AcquiredDonor(paladinUnit, ordinary)?.IsAvailableForCast };
                if ((bool?)row["neutralGoodCast"]["nativeAvailable"] != false)
                    problems.Add("The native restricted Paladin witness is invalid.");
                if (available || refused.Result.ToString() == "Success" || before != after || saves.Count != 0)
                    problems.Add("The repeated alignment checker broadened the ordinary Paladin restriction.");
            }
            finally { if (newlyControlled) controllable.Remove(paladinUnit); }

            var clericOnly = FinalCaster("ClericWithUnrelatedRejectedDeclaration", Alignment.TrueNeutral);
            clericOnly.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.ClericDirectGrant));
            row["clericWithRejectedSamePoolDonor"] = Feat.GetComponents<Prerequisite>().Single().Check(null, clericOnly.Descriptor, null);
            clericOnly.Descriptor.AddFact(Feat);
            row["clericActionGranted"] = AcquiredDonor(clericOnly, Direct("Cleric")) != null;
            if (!(bool)row["clericWithRejectedSamePoolDonor"] || !(bool)row["clericActionGranted"])
                problems.Add("A rejected unrelated same-pool donor suppressed the exact secondary Cleric grant.");
        }

        private IEnumerable<object> ProviderAffordableAliases()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var unit = FinalCaster("FundedHealAndUnaffordableHarm", Alignment.TrueNeutral);
            unit.Stats.Charisma.BaseValue = 16;
            unit.Stats.Wisdom.BaseValue = 22;
            Level(unit, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 3);
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(OracleRevelation));
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.HealAlias));
            unit.Descriptor.AddFact(Feat);
            var pool = Blueprint<BlueprintAbilityResource>(OraclePool);
            unit.Descriptor.Resources.Restore(pool);
            unit.Descriptor.Resources.Spend(pool, unit.Descriptor.Resources.GetResourceAmount(pool) - 1);
            var direct = AcquiredDonor(unit, RouteAction(OracleHarm, "Direct"));
            var menu = AcquiredDonor(unit, RouteAction(OracleHarm, "Child"));
            var menuActions = unit.Descriptor.Abilities.Enumerable.Where(wrapper => wrapper.Active)
                .SelectMany(wrapper => (wrapper.Blueprint.GetComponent<AbilityVariants>()?.Variants ?? Array.Empty<BlueprintAbility>())
                    .Where(child => child.GetComponent<AbilityResourceLogic>()?.RequiredResource == pool &&
                        child.GetComponents<IAbilityVisibilityProvider>().Any(value => value.GetType().Name == "TurnUndeadChannelAccess"))
                    .Select(child => new AbilityData(wrapper.Data, child)));
            var choices = new[] { direct }.Concat(menuActions).Where(action => action != null).ToArray();
            var visible = choices.Where(action => action.IsVisible()).ToArray();
            AbilityData chosen = visible.Length == 1 ? visible[0] : null;
            var harm = AcquiredDonor(unit, Blueprint<BlueprintAbility>(OracleHarm));
            var heal = AcquiredDonor(unit, Blueprint<BlueprintAbility>(TurnChannelFixture.OracleHeal));
            int dc = EffectiveChannelDc(heal);
            var row = new JObject { ["harmPrice"] = harm.ResourceCost, ["healPrice"] = heal.ResourceCost,
                ["harmDc"] = EffectiveChannelDc(harm), ["healDc"] = dc,
                ["directVisible"] = direct.IsVisible(), ["menuVisible"] = menu.IsVisible(), ["menuAffordable"] = menu.IsAvailableForCast,
                ["choices"] = new JArray(choices.Select(action => new JObject
                {
                    ["ability"] = action.Blueprint.AssetGuid,
                    ["wrapper"] = action.Blueprint.Parent?.AssetGuid,
                    ["price"] = action.ResourceCost,
                    ["visible"] = action.IsVisible(),
                    ["available"] = action.IsAvailableForCast
                })) };
            result["affordableAliases"] = row;
            if (harm.ResourceCost != 2 || heal.ResourceCost != 1 || dc == (int)row["harmDc"] ||
                chosen?.ResourceCost != 1 || chosen.IsAvailableForCast != true || menu.IsVisible() || menu.IsAvailableForCast)
            {
                problems.Add("A higher-priced harm path masked or duplicated its one usable heal counterpart.");
                yield break;
            }
            row["selected"] = chosen.Blueprint.AssetGuid;
            foreach (var step in CaptureTurnRecovery(unit, chosen, dc, pool, row,
                () => unit.Stats.Wisdom.BaseValue = 8)) yield return step;

            var target = SpawnNative(Skeleton, "NoAffordableChannelTarget", NearCaster(unit, 3f, 0f));
            target.Descriptor.Faction = unit.Faction;
            yield return null;
            int before = unit.Descriptor.Resources.GetResourceAmount(pool), seq = Seq;
            turnSource = chosen.Blueprint.AssetGuid;
            var refused = new UnitUseAbility(chosen, new TargetWrapper(unit));
            unit.Commands.Run(refused);
            foreach (var step in Settle(0, 16, () => refused.IsFinished ||
                !unit.Commands.Raw.Any(command => ReferenceEquals(command, refused)))) yield return step;
            var saves = Saves(target, seq);
            int after = unit.Descriptor.Resources.GetResourceAmount(pool);
            row["empty"] = new JObject { ["before"] = before, ["after"] = after,
                ["command"] = refused.Result.ToString(), ["saves"] = saves,
                ["visibleDisabled"] = choices.Count(action => action.IsVisible()) == 1 &&
                    choices.All(action => !action.IsVisible() || !action.IsAvailableForCast) };
            if (before != 0 || after != 0 || refused.Result.ToString() == "Success" || saves.Count != 0 ||
                (bool?)row["empty"]["visibleDisabled"] != true)
                problems.Add("The empty pool did not keep one visible disabled row and refuse the command.");
        }

        private IEnumerable<object> ProviderExternalPools()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var unit = Game.Instance.Player.MainCharacter.Value;
            var group = ActionBarManager.Instance?.Group.GroupElements.SingleOrDefault(
                value => value.SlotType == ActionBarSlotType.ActivatableAbility);
            if (group == null || SelectionManager.Instance.GetSingleSelectedUnit() != unit)
            {
                problems.Add("The external pools control requires the selected hero's abilities palette.");
                yield break;
            }
            unit.Stats.Charisma.BaseValue = 18;
            Level(unit, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 3);
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.RequireA));
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.Permission));
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.ValidFeature));
            unit.Descriptor.AddFact(Feat);
            var ids = new[] { TurnChannelFixture.Ability, TurnChannelFixture.ExternalSecondAbility };
            var pools = ids.Select(id => Blueprint<BlueprintAbility>(id).GetComponent<AbilityResourceLogic>().RequiredResource).ToArray();
            foreach (var pool in pools) unit.Descriptor.Resources.Restore(pool);
            var row = new JObject { ["funded"] = new JArray(pools.Select(pool => unit.Descriptor.Resources.GetResourceAmount(pool))) };
            result["externalPools"] = row;
            bool wasOpen = group.ToggleState;
            try
            {
                if (group.ToggleState) group.OnClick();
                group.OnClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                var actions = ids.Select(id => SlotAbility(PaletteSlot(group, RouteAction(id, "Direct")))).ToArray();
                row["labels"] = new JArray(actions.Select(action => action?.Blueprint.Name));
                if (actions.Any(action => action?.Blueprint.Name != "Turn Undead") ||
                    actions[0].Blueprint == actions[1].Blueprint)
                {
                    problems.Add("The two external pools did not each present their own Turn Undead action.");
                    yield break;
                }
                for (int i = 0; i < actions.Length; i++)
                {
                    var donor = AcquiredDonor(unit, Blueprint<BlueprintAbility>(ids[i]));
                    var pool = pools[i];
                    var otherPool = pools[1 - i];
                    string poolName = i == 0 ? "Lantern Channel" : "Beacon of Hope";
                    var witness = new JObject { ["price"] = actions[i].ResourceCost, ["available"] = actions[i].IsAvailableForCast };
                    row[pool.AssetGuid] = witness;
                    foreach (var step in RenderAcquiredChannelTooltip(unit, actions[i], witness,
                        poolName, "cost can vary", "turn-external-pool-" + i)) yield return step;
                    int unrelatedBefore = unit.Descriptor.Resources.GetResourceAmount(otherPool);
                    var target = SpawnNative(Skeleton, "ExternalPoolTarget" + i, NearCaster(unit, 3f, 0f));
                    yield return null;
                    foreach (var step in CastAndRecordDc(unit, actions[i], target, EffectiveChannelDc(donor),
                        pool, witness, "cast", donor.ResourceCost)) yield return step;
                    int unrelatedAfter = unit.Descriptor.Resources.GetResourceAmount(otherPool);
                    witness["otherPoolBefore"] = unrelatedBefore;
                    witness["otherPoolAfter"] = unrelatedAfter;
                    if (unrelatedBefore != unrelatedAfter) problems.Add("The external cast spent the other supported pool.");
                    target.Destroy();
                }
            }
            finally { if (group.ToggleState != wasOpen) group.OnClick(); }
        }

        private IEnumerable<object> ProviderWrapperReplacement(bool ambiguous)
        {
            var source = LiveCases().Single(value => value.Kind == "Cleric");
            var reachable = source.Feature.GetComponents<AddFacts>().SelectMany(grant => grant.Facts)
                .OfType<BlueprintAbility>().Where(wrapper => wrapper.GetComponent<AbilityVariants>()?.Variants?
                    .Contains(source.Harm) == true).Distinct().ToArray();
            var oracle = RouteAction(OracleHarm, "Child");
            var engine = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "CallOfTheWild")
                .GetType("CallOfTheWild.ChannelEnergyEngine", true);
            var holder = (BlueprintUnitFact)engine.GetField("improved_channel", Any).GetValue(null);
            var bonus = holder.ComponentsArray.First(component => component.GetType().Name == "IncreaseSpecifiedSpellsDC");
            var listed = (BlueprintAbility[])bonus.GetType().GetField("spells", Any).GetValue(bonus);
            var row = new JObject { ["donorParent"] = source.Harm.Parent?.AssetGuid, ["turnParent"] = source.Child.Parent?.AssetGuid,
                ["wrapperMemberships"] = new JObject(reachable.Select(wrapper =>
                    new JProperty(wrapper.AssetGuid, wrapper.GetComponent<AbilityVariants>().Variants.Count(value => value == source.Child)))),
                ["oracleMenu"] = oracle.Parent?.AssetGuid, ["oracleImproved"] = listed.Contains(oracle),
                ["clericImproved"] = listed.Contains(source.Direct) };
            result["wrapperReplacement"] = row;
            if (reachable.Length != 2 || oracle.Parent == null || !listed.Contains(oracle) || !listed.Contains(source.Direct) ||
                (ambiguous ? source.Child.Parent != null || source.Direct.Hidden
                    : source.Child.Parent?.AssetGuid != TurnChannelFixture.ReplacementWrapper ||
                        reachable.Sum(wrapper => wrapper.GetComponent<AbilityVariants>().Variants.Count(value => value == source.Child)) != 1))
                problems.Add("Wrapper selection or local fallback affected independent publication.");
            yield break;
        }

        private IEnumerable<object> RenderAcquiredChannelTooltip(UnitEntityData unit, AbilityData action, JObject row,
            string expected = "save DC of your acquired channel", string price = "cost can vary",
            string filename = "turn-heal-alias-tooltip")
        {
            var original = unit.UISettings.GetSlot(TurnPinSlot, unit);
            var bar = ActionBarManager.Instance;
            if (!(original is MechanicActionBarSlotEmpty) || bar == null ||
                SelectionManager.Instance.GetSingleSelectedUnit() != unit)
            {
                problems.Add("The alternate tooltip needs the selected hero and empty disposable pin.");
                yield break;
            }

            TooltipTrigger tooltip = null;
            try
            {
                unit.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = unit, Ability = action }, TurnPinSlot);
                unit.UISettings.SetDirty();
                for (int frame = 0; frame < 25; frame++) yield return null;
                var slot = bar.GetComponentsInChildren<ActionBarIndexSlot>(false)
                    .Single(value => (int)Member(value, "m_Index") == TurnPinSlot);
                tooltip = (TooltipTrigger)Member(slot, "Tooltip");
                tooltip.ShowTooltipManual(true);
                for (int frame = 0; frame < 25; frame++) yield return null;
                string rendered = UnityEngine.Object.FindObjectsOfType<TMP_Text>()
                    .Where(text => text.isActiveAndEnabled && text.text.Contains(expected))
                    .Select(text => text.text).FirstOrDefault();
                var photos = new JArray();
                row["tooltip"] = new JObject { ["ability"] = tooltip.Data?.AbilityData?.Blueprint?.AssetGuid,
                    ["text"] = rendered, ["screenshots"] = photos };
                string poolId = action.Blueprint.GetComponent<AbilityResourceLogic>().RequiredResource.AssetGuid;
                if (tooltip.Data?.AbilityData?.Blueprint != action.Blueprint || action.Blueprint.Name != "Turn Undead" ||
                    rendered?.Contains(price) != true || rendered.Contains(poolId.Substring(0, 8)))
                    problems.Add("The live Turn Undead tooltip had an incorrect heading, payment description, or exposed resource ID.");
                foreach (var step in CaptureFinalView(photos, filename)) yield return step;
            }
            finally
            {
                tooltip?.OnPointerExit(null);
                unit.UISettings.SetSlot(original, TurnPinSlot);
                unit.UISettings.SetDirty();
            }
        }

        private IEnumerable<object> ProviderVariableLabels()
        {
            var unit = Game.Instance.Player.MainCharacter.Value;
            var group = ActionBarManager.Instance?.Group.GroupElements.SingleOrDefault(
                value => value.SlotType == ActionBarSlotType.ActivatableAbility);
            var warpriest = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "CallOfTheWild")
                .GetType("CallOfTheWild.Warpriest", true);
            var @class = (BlueprintCharacterClass)warpriest.GetField("warpriest_class", Any).GetValue(null);
            for (int i = 0; i < 6; i++) unit.Descriptor.Progression.AddClassLevel(@class);
            foreach (string name in new[] { "warpriest_fervor", "fervor_positive", "channel_positive_energy", "extra_channel" })
            {
                var feature = (BlueprintFeature)warpriest.GetField(name, Any).GetValue(null);
                if (!unit.Descriptor.HasFact(feature)) unit.Descriptor.AddFact(feature);
            }
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.AlternateCost));
            unit.Descriptor.AddFact(Feat);
            var routes = new[] { TurnChannelFixture.WarpriestFervorDonor, TurnChannelFixture.WarpriestExtraDonor };
            var children = routes.Select(id => RouteAction(id, "Child")).ToArray();
            foreach (string id in routes)
                unit.Descriptor.Resources.Restore(Blueprint<BlueprintAbility>(id).GetComponent<AbilityResourceLogic>().RequiredResource);
            if (group == null || SelectionManager.Instance.GetSingleSelectedUnit() != unit)
            {
                problems.Add("The variable labels control needs the selected fixture hero.");
                yield break;
            }

            bool wasOpen = group.ToggleState;
            ActionBarSpellsGroup menu = null;
            try
            {
                if (group.ToggleState) group.OnClick();
                group.OnClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                var wrapper = PaletteSlot(group, children[0].Parent);
                wrapper?.OnToggleGroupClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                menu = wrapper == null ? null : (ActionBarSpellsGroup)Member(wrapper, "SubGroup");
                var rows = MenuRows(menu).Select(SlotAbility).Where(data => children.Contains(data.Blueprint)).ToArray();
                var photos = new JArray();
                result["variableLabels"] = new JObject { ["rows"] = new JArray(rows.Select(data =>
                    new JObject { ["name"] = data.Blueprint.Name, ["description"] = data.Blueprint.Description, ["cost"] = data.ResourceCost,
                    ["pool"] = data.Blueprint.GetComponent<AbilityResourceLogic>().RequiredResource.AssetGuid,
                    ["available"] = data.IsAvailableForCast })), ["screenshots"] = photos };
                if (rows.Length != 2 || !rows.All(value => value.Blueprint.Name == "Turn Undead" &&
                        value.Blueprint.Description.Contains("cost can vary")) ||
                    !rows.Any(value => value.Blueprint == children[0] && value.Blueprint.Description.Contains("Fervor")) ||
                    !rows.Any(value => value.Blueprint == children[1] && value.Blueprint.Description.Contains("Warpriest Extra Channel")))
                    problems.Add("The Turn Undead submenu actions did not describe their respective variable-cost pools.");
                foreach (object step in CaptureFinalView(photos, "turn-variable-warpriest-pools")) yield return step;
            }
            finally
            {
                if (menu?.gameObject.activeInHierarchy == true) menu.Hide(true);
                if (group.ToggleState != wasOpen) group.OnClick();
            }
        }
    }
}
