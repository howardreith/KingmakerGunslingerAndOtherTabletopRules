using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Enums;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.FactLogic;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private const string ProviderSaveLabel = "kmgturnundeadoraclepin";
        private const string AliasSaveLabel = "kmgturnundeadaliaspin";
        private const string SharedGrantSaveLabel = "kmgturnundeadantipin";
        private const string AntipaladinChildGuid = "fe9ac54cd71ae26555130e026fd78910";
        private const string MigrationSaveLabel = "kmgturnundeadmigration";

        private BlueprintAbility RouteAction(string donorId, string member)
        {
            var route = ((IEnumerable)Member(set, "Routes")).Cast<object>().Single(entry =>
                ((BlueprintAbility)Member(entry, "Donor")).AssetGuid == donorId);
            return (BlueprintAbility)Member(route, member);
        }

        private IEnumerable<object> ProviderPinWrite(bool alias = false, bool preExpansion = false, bool sharedChannel = false)
        {
            var game = Game.Instance;
            bool entryPaused = game.IsPaused;
            game.IsPaused = true;
            // Starting or stopping a native mode can be queued to the next Game.Tick.
            for (int frame = 0; frame < 30 && !game.IsPaused; frame++) yield return null;
            var row = new JObject { ["entryPaused"] = entryPaused, ["writePaused"] = game.IsPaused,
                ["entryMode"] = game.CurrentMode.ToString(), ["entryInCombat"] = game.Player.IsInCombat,
                ["entryCanSave"] = game.SaveManager.IsSaveAllowed() };
            result["providerPin"] = row;
            if (!(bool)row["writePaused"] || (bool)row["entryInCombat"] || !(bool)row["entryCanSave"])
            {
                problems.Add("The disposable fixture cannot save at entry.");
                yield break;
            }

            var unit = game.Player.MainCharacter.Value;
            var source = Blueprint<BlueprintFeature>(sharedChannel ? TurnChannelFixture.AntipaladinSource :
                alias ? TurnChannelFixture.ValidFeature : OracleRevelation);
            if (!(unit.UISettings.GetSlot(TurnPinSlot, unit) is MechanicActionBarSlotEmpty) ||
                unit.Descriptor.HasFact(Feat) || unit.Descriptor.HasFact(source))
            {
                problems.Add("The fixture already occupies the reserved hotbar slot or has an existing Turn source.");
                yield break;
            }
            unit.Stats.Charisma.BaseValue = 16;
            if (sharedChannel)
            {
                PrepareInsinuator(unit);
                GrantInsinuatorInvocation(unit);
            }
            else Level(unit, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 3);
            if (alias)
            {
                unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.RequireA));
                unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.Permission));
            }
            if (preExpansion)
            {
                Level(unit, Blueprint<BlueprintCharacterClass>(ClericClass), 1);
                unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(ChannelPositive));
            }
            if (!unit.Descriptor.HasFact(source)) unit.Descriptor.AddFact(source);
            unit.Descriptor.AddFact(Feat);
            string donorId = sharedChannel ? TurnChannelFixture.AntipaladinDonor : alias ? TurnChannelFixture.Ability : OracleHarm;
            var pool = Blueprint<BlueprintAbility>(donorId).GetComponent<AbilityResourceLogic>().RequiredResource;
            var resources = unit.Descriptor.Resources;
            resources.Restore(pool);
            int capacity = resources.GetResourceAmount(pool);
            row["capacity"] = capacity;
            if ((!sharedChannel && capacity != 4) || (sharedChannel && capacity <= 3))
            {
                problems.Add("The writer did not have the expected four native uses.");
                yield break;
            }
            resources.Spend(pool, capacity - 3);
            if (preExpansion)
            {
                var oracleAbilities = unit.Descriptor.Abilities.Enumerable.Where(ability =>
                    ability.Blueprint.GetComponent<AbilityResourceLogic>()?.RequiredResource == pool).ToArray();
                var oracleWrapper = unit.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>(OracleHarm).Parent);
                row["oracleActionsBeforeMigration"] = new JArray(oracleAbilities.Select(ability => ability.Blueprint.AssetGuid));
                row["oracleWrapper"] = oracleWrapper?.Blueprint.AssetGuid;
                row["shippedAction"] = unit.Descriptor.Abilities.GetAbility(Direct("Cleric"))?.Blueprint.AssetGuid;
                if (oracleAbilities.Length != 0 || oracleWrapper == null || row["shippedAction"].Type == JTokenType.Null)
                {
                    problems.Add("The pre-expansion writer must have native Oracle channel and the original Turn grant.");
                    yield break;
                }
            }
            else
            {
                var child = RouteAction(donorId, "Child");
                if (sharedChannel && child.AssetGuid != AntipaladinChildGuid)
                    problems.Add("The writer changed the preexisting Antipaladin child identity.");
                var wrapper = unit.Descriptor.Abilities.GetAbility(child.Parent);
                var action = wrapper == null ? null : new AbilityData(wrapper.Data, child);
                if (action?.IsAvailableForCast != true)
                {
                    problems.Add("The writer did not have a usable native menu action.");
                    yield break;
                }
                unit.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = unit, Ability = action }, TurnPinSlot);
                unit.UISettings.SetDirty();
                row["pin"] = child.AssetGuid;
                row["wrapper"] = wrapper.Blueprint.AssetGuid;
            }
            row["pool"] = resources.GetResourceAmount(pool);
            row["feat"] = unit.Descriptor.HasFact(Feat);
            string label = sharedChannel ? SharedGrantSaveLabel :
                preExpansion ? MigrationSaveLabel : alias ? AliasSaveLabel : ProviderSaveLabel;
            foreach (object step in WriteNamedTurnSave(label, row)) yield return step;

            game.IsPaused = entryPaused;
            row["pauseAfterRequest"] = game.IsPaused;
            int frames = 0;
            while (frames < 30 && game.IsPaused != entryPaused)
            {
                frames++;
                yield return null;
            }
            row["pauseFrames"] = frames;
            row["pauseRestored"] = game.IsPaused == entryPaused;
            // Run's ordinary release still verifies the original state, including on early failure.
        }

        private IEnumerable<object> ProviderPinReload(bool alias = false, bool aliasPresent = false, bool moduleOff = false, bool displacedParent = false)
        {
            var unit = Game.Instance.Player.MainCharacter.Value;
            var pool = Blueprint<BlueprintAbilityResource>(alias ? TurnChannelFixture.Resource : OraclePool);
            var child = RouteAction(alias ? TurnChannelFixture.Ability : OracleHarm, "Child");
            var slot = unit.UISettings.GetSlot(TurnPinSlot, unit) as MechanicActionBarSlotAbility;
            int uses = unit.Descriptor.Resources.GetResourceAmount(pool);
            bool matches = slot?.Ability?.Blueprint == child;
            bool available = matches && slot.Ability.IsAvailableForCast;
            bool offer = (bool)result["featPublished"];
            var row = new JObject { ["pin"] = slot?.Ability?.Blueprint?.AssetGuid, ["resolved"] = matches,
                ["available"] = available, ["pool"] = uses, ["feat"] = unit.Descriptor.HasFact(Feat), ["offer"] = offer };
            result["providerPin"] = row;
            if (alias)
            {
                bool enrolled = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(TurnChannelFixture.AliasFeature) != null;
                row["aliasPresent"] = enrolled;
                if (enrolled != aliasPresent) problems.Add("The saved-pin process loaded the wrong alias configuration.");
            }
            if (displacedParent)
            {
                var donor = Blueprint<BlueprintAbility>(TurnChannelFixture.Ability);
                var granted = Blueprint<BlueprintAbility>(TurnChannelFixture.Wrapper);
                int rows = granted.GetComponent<AbilityVariants>().Variants.Count(ability => ability == child);
                row["ungrantedFinalParent"] = donor.Parent?.AssetGuid;
                row["grantedParent"] = child.Parent?.AssetGuid;
                row["grantedRows"] = rows;
                if (donor.Parent?.AssetGuid != TurnChannelFixture.UngrantedWrapper || child.Parent != granted ||
                    child.AssetGuid != "ecc8ea43e3ae9dadf6707604e41d9cd0" || rows != 1)
                    problems.Add("The donor's ungranted Parent changed the existing submenu pin identity or placement.");
                var group = ActionBarManager.Instance?.Group.GroupElements.SingleOrDefault(
                    value => value.SlotType == ActionBarSlotType.ActivatableAbility);
                if (group == null || SelectionManager.Instance.GetSingleSelectedUnit() != unit)
                    problems.Add("The ungranted parent control requires the main character's live abilities palette.");
                else
                {
                    bool wasOpen = group.ToggleState;
                    ActionBarSpellsGroup menu = null;
                    try
                    {
                        if (!group.ToggleState) group.OnClick();
                        for (int frame = 0; frame < 20; frame++) yield return null;
                        var wrapperSlot = PaletteSlot(group, granted);
                        wrapperSlot?.OnToggleGroupClick();
                        for (int frame = 0; frame < 20; frame++) yield return null;
                        menu = wrapperSlot == null ? null : (ActionBarSpellsGroup)Member(wrapperSlot, "SubGroup");
                        row["usablePaletteRows"] = MenuRows(menu).Select(SlotAbility)
                            .Count(action => action.Blueprint == child && action.IsAvailableForCast);
                        row["ungrantedWrapperVisible"] = PaletteSlot(group, donor.Parent) != null;
                        if ((int)row["usablePaletteRows"] != 1 || (bool)row["ungrantedWrapperVisible"])
                            problems.Add("The real palette did not expose exactly one usable child under the granted wrapper.");
                    }
                    finally
                    {
                        if (menu?.gameObject.activeInHierarchy == true) menu.Hide(true);
                        if (group.ToggleState != wasOpen) group.OnClick();
                    }
                }
            }
            if (!unit.Descriptor.HasFact(Feat) || !available || uses != 3 || offer == moduleOff)
                problems.Add("The cold-loaded pin, partly spent native pool or expected module setting did not survive.");
            yield break;
        }

        private IEnumerable<object> ObserveTurnChoices(UnitEntityData unit, BlueprintAbilityResource pool, JArray rows,
            JArray inspectedMenus = null, bool reselect = false, ICollection<AbilityData> actions = null)
        {
            if (reselect)
            {
                // The native palette keeps its cached slots when only an ability's
                // visibility changes. Rebuild them through the normal selection path.
                SelectionFixture.Set("empty");
                yield return null;
                SelectionFixture.Set("main");
                for (int frame = 0; frame < 20; frame++) yield return null;
            }
            var group = ActionBarManager.Instance?.Group.GroupElements.SingleOrDefault(
                value => value.SlotType == ActionBarSlotType.ActivatableAbility);
            if (group == null || SelectionManager.Instance.GetSingleSelectedUnit() != unit)
            {
                problems.Add("The Turn choice count needs the selected character's abilities palette.");
                yield break;
            }
            bool IsTurn(AbilityData action)
            {
                return action != null && action.Blueprint.GetComponent<AbilityResourceLogic>()?.RequiredResource == pool &&
                    action.Blueprint.GetComponents<IAbilityVisibilityProvider>().Any(value =>
                        value.GetType().Name == "TurnUndeadChannelAccess");
            }
            bool wasOpen = group.ToggleState;
            ActionBarSpellsGroup menu = null;
            try
            {
                if (group.ToggleState) group.OnClick();
                group.OnClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                var abilities = unit.Descriptor.Abilities.Enumerable.Where(fact => fact.Active)
                    .Select(fact => fact.Blueprint).Distinct().ToArray();
                foreach (var ability in abilities)
                {
                    var variants = ability.GetComponent<AbilityVariants>();
                    bool inspect = variants?.Variants?.Any(variant =>
                        variant.GetComponent<AbilityResourceLogic>()?.RequiredResource == pool) == true;
                    var slots = group.GetComponentsInChildren<ActionBarGroupSlot>(false)
                        .Where(slot => SlotAbility(slot)?.Blueprint == ability).ToArray();
                    if (slots.Length == 0 && inspect)
                        inspectedMenus?.Add(new JObject { ["wrapper"] = ability.AssetGuid, ["drawn"] = false });
                    for (int index = 0; index < slots.Length; index++)
                    {
                        var slot = slots[index];
                        var direct = SlotAbility(slot);
                        if (IsTurn(direct))
                        {
                            var row = ObservePaletteAction(direct);
                            row["wrapper"] = null;
                            rows.Add(row);
                            actions?.Add(direct);
                        }
                        if (!inspect) continue;
                        slot.OnToggleGroupClick();
                        for (int frame = 0; frame < 20; frame++) yield return null;
                        menu = (ActionBarSpellsGroup)Member(slot, "SubGroup");
                        var visible = MenuRows(menu).Select(SlotAbility).Where(IsTurn).ToArray();
                        inspectedMenus?.Add(new JObject { ["wrapper"] = ability.AssetGuid, ["drawn"] = true,
                            ["wrapperSlotIndex"] = index, ["turnChoices"] = visible.Length });
                        foreach (var child in visible)
                        {
                            var row = ObservePaletteAction(child);
                            row["wrapper"] = ability.AssetGuid;
                            row["wrapperSlotIndex"] = index;
                            rows.Add(row);
                            actions?.Add(child);
                        }
                        menu?.Hide(true);
                    }
                }
            }
            finally
            {
                if (menu?.gameObject.activeInHierarchy == true) menu.Hide(true);
                if (group.ToggleState != wasOpen) group.OnClick();
            }
        }

        private IEnumerable<object> ProviderSecondWrapperPin(bool added)
        {
            const string originalId = "ecc8ea43e3ae9dadf6707604e41d9cd0";
            var unit = Game.Instance.Player.MainCharacter.Value;
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.Resource);
            var original = Blueprint<BlueprintAbility>(originalId);
            var originalWrapper = Blueprint<BlueprintAbility>(TurnChannelFixture.Wrapper);
            var otherWrapper = Blueprint<BlueprintAbility>(TurnChannelFixture.UngrantedWrapper);
            var otherGrant = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(TurnChannelFixture.AliasFeature);
            var slot = unit.UISettings.GetSlot(TurnPinSlot, unit) as MechanicActionBarSlotAbility;
            var before = new JArray();
            foreach (var step in ObserveTurnChoices(unit, pool, before)) yield return step;
            var row = new JObject { ["pin"] = slot?.Ability?.Blueprint?.AssetGuid,
                ["available"] = slot?.Ability?.IsAvailableForCast, ["uses"] = unit.Descriptor.Resources.GetResourceAmount(pool),
                ["noSecondFeatureOnLoad"] = otherGrant == null || !unit.Descriptor.HasFact(otherGrant),
                ["secondGrantInstalled"] = otherGrant != null, ["before"] = before };
            result["secondWrapperPin"] = row;
            bool SingleUsable(JArray target) => target.Count == 1 && (bool)target[0]["available"];
            if (slot?.Ability?.Blueprint != original || slot.Ability.IsAvailableForCast != true ||
                original.Parent != originalWrapper || (int)row["uses"] != 3 || !(bool)row["noSecondFeatureOnLoad"] ||
                (otherGrant != null) != added || !SingleUsable(before) || (string)before[0]["ability"] != originalId)
                problems.Add("The original cold pin or its single acquired submenu row was lost.");
            if (!added || otherGrant == null) yield break;

            var secondChild = otherWrapper.GetComponent<AbilityVariants>().Variants
                .Single(value => value.GetComponent<AbilityResourceLogic>()?.RequiredResource == pool &&
                    value.GetComponents<IAbilityVisibilityProvider>().Any(component => component.GetType().Name == "TurnUndeadChannelAccess"));
            Fact applied = unit.Descriptor.AddFact(otherGrant);
            try
            {
                var dual = new JArray();
                foreach (var step in ObserveTurnChoices(unit, pool, dual)) yield return step;
                row["dual"] = dual;
                row["secondChild"] = secondChild.AssetGuid;
                row["secondChildAvailable"] = AcquiredDonor(unit, secondChild)?.IsAvailableForCast;
                if (!SingleUsable(dual) || original == secondChild || (bool?)row["secondChildAvailable"] != true)
                    problems.Add("The second legitimate wrapper did not resolve, or the dual owner saw duplicate choices.");
            }
            finally { unit.Descriptor.RemoveFact(applied); }
            var restored = new JArray();
            foreach (var step in ObserveTurnChoices(unit, pool, restored)) yield return step;
            row["afterRemoval"] = restored;
            row["afterRemovalUses"] = unit.Descriptor.Resources.GetResourceAmount(pool);
            if (!SingleUsable(restored) || (string)restored[0]["ability"] != originalId ||
                (int)row["afterRemovalUses"] != 3 || !slot.Ability.IsAvailableForCast)
                problems.Add("Removing the second grant affected the original external channel.");
        }

        private IEnumerable<object> ProviderPairedRegistryReload()
        {
            var unit = Game.Instance.Player.MainCharacter.Value;
            var original = RouteAction(OracleHarm, "Child");
            var extra = RouteAction(TurnChannelFixture.AddedOracleHarm, "Direct");
            var pool = Blueprint<BlueprintAbilityResource>(OraclePool);
            var slot = unit.UISettings.GetSlot(TurnPinSlot, unit) as MechanicActionBarSlotAbility;
            var permission = Blueprint<BlueprintFeature>(TurnChannelFixture.AddedOraclePermission);
            var before = new JArray();
            var beforeMenus = new JArray();
            foreach (var step in ObserveTurnChoices(unit, pool, before, beforeMenus)) yield return step;
            var row = new JObject { ["pin"] = slot?.Ability?.Blueprint?.AssetGuid,
                ["pinUsable"] = slot?.Ability?.IsAvailableForCast, ["uses"] = unit.Descriptor.Resources.GetResourceAmount(pool),
                ["before"] = before, ["menusBefore"] = beforeMenus, ["extraAvailableBefore"] = AcquiredDonor(unit, extra)?.IsAvailableForCast ?? false };
            result["pairedRegistry"] = row;
            var applied = unit.Descriptor.AddFact(permission);
            var after = new JArray();
            try
            {
                row["extraDataVisibleBeforeReselect"] = AcquiredDonor(unit, extra)?.IsVisible();
                var afterMenus = new JArray();
                foreach (var step in ObserveTurnChoices(unit, pool, after, afterMenus, reselect: true)) yield return step;
                row["after"] = after;
                row["menusAfter"] = afterMenus;
                row["extraAvailableAfter"] = AcquiredDonor(unit, extra)?.IsAvailableForCast;
                row["independent"] = extra.AssetGuid;
            }
            finally { unit.Descriptor.RemoveFact(applied); }
            var lost = new JArray();
            var lostMenus = new JArray();
            foreach (var step in ObserveTurnChoices(unit, pool, lost, lostMenus, reselect: true)) yield return step;
            row["afterLoss"] = lost;
            row["menusAfterLoss"] = lostMenus;
            row["extraAvailableAfterLoss"] = AcquiredDonor(unit, extra)?.IsAvailableForCast ?? false;
            bool OriginalOnly(JArray choices) => choices.Count == 1 &&
                (string)choices[0]["ability"] == original.AssetGuid && (bool)choices[0]["available"];
            if (slot?.Ability?.Blueprint != original || !slot.Ability.IsAvailableForCast || (int)row["uses"] != 3 ||
                !OriginalOnly(before) || (bool)row["extraAvailableBefore"] || after.Count != 2 ||
                !after.Any(choice => (string)choice["ability"] == extra.AssetGuid && (bool)choice["available"]) ||
                (bool?)row["extraAvailableAfter"] != true || !OriginalOnly(lost) || (bool)row["extraAvailableAfterLoss"])
                problems.Add("Actual direct or submenu choices split the Life pair, lost its pin or ignored the independent native gate.");
        }

        private IEnumerable<object> ProviderSharedPin(bool added)
        {
            var unit = Game.Instance.Player.MainCharacter.Value;
            var antipaladin = RouteAction(TurnChannelFixture.AntipaladinDonor, "Child");
            var paladin = (BlueprintAbility)Member(SourceOf("Paladin"), "MenuChild");
            var shared = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(TurnChannelFixture.SharedGrant);
            var slot = unit.UISettings.GetSlot(TurnPinSlot, unit) as MechanicActionBarSlotAbility;
            var donor = Blueprint<BlueprintAbility>(TurnChannelFixture.AntipaladinDonor);
            var pool = donor.GetComponent<AbilityResourceLogic>().RequiredResource;
            var row = new JObject
            {
                ["addonPresent"] = shared != null,
                ["addonAcquiredByPinOwner"] = shared != null && unit.Descriptor.HasFact(shared),
                ["pin"] = slot?.Ability?.Blueprint?.AssetGuid,
                ["pinAvailable"] = slot?.Ability?.IsAvailableForCast,
                ["uses"] = unit.Descriptor.Resources.GetResourceAmount(pool),
                ["antipaladin"] = antipaladin.AssetGuid,
                ["paladin"] = paladin.AssetGuid,
                ["antipaladinMenu"] = antipaladin.Parent?.AssetGuid,
                ["paladinMenu"] = paladin.Parent?.AssetGuid,
                ["antipaladinMenuRows"] = antipaladin.Parent?.GetComponent<AbilityVariants>()?.Variants?.Count(ability => ability == antipaladin),
                ["paladinMenuRows"] = paladin.Parent?.GetComponent<AbilityVariants>()?.Variants?.Count(ability => ability == paladin)
            };
            result["sharedPin"] = row;
            if ((shared != null) != added || (bool)row["addonAcquiredByPinOwner"] || slot?.Ability?.Blueprint != antipaladin ||
                slot.Ability.IsAvailableForCast != true || (int)row["uses"] != 3 || antipaladin.AssetGuid != AntipaladinChildGuid ||
                paladin.AssetGuid != "1f5435313e6f44afa9b9f71b2001ef10" ||
                (int?)row["antipaladinMenuRows"] != 1 || (int?)row["paladinMenuRows"] != 1 ||
                antipaladin.Parent != donor.Parent || paladin.Parent != Blueprint<BlueprintAbility>(TurnChannelFixture.PaladinDonor).Parent)
                problems.Add("The independent channel identities or cold Antipaladin pin were changed by the shared grant.");
            if (!added || shared == null) yield break;

            SilenceArea();
            Game.Instance.IsPaused = true;
            var both = FinalCaster("SharedChannelDonorWitness", Alignment.LawfulEvil);
            PrepareInsinuator(both);
            if (both.Descriptor.GetFact(Blueprint<BlueprintFeature>(TurnChannelFixture.AntipaladinSource)) is Fact own)
                both.Descriptor.RemoveFact(own);
            both.Descriptor.AddFact(shared);
            both.Descriptor.AddFact(Feat);
            both.Descriptor.Resources.Restore(pool);
            var controllable = Game.Instance.Player.ControllableCharacters;
            bool newlyControlled = !controllable.Contains(both);
            if (newlyControlled) controllable.Add(both);
            try
            {
                var antiAction = AcquiredDonor(both, RouteAction(TurnChannelFixture.AntipaladinDonor, "Direct"));
                var palAction = AcquiredDonor(both, Direct("Paladin"));
                row["separateChoices"] = new JObject { ["antipaladin"] = antiAction?.Blueprint.AssetGuid,
                    ["paladin"] = palAction?.Blueprint.AssetGuid, ["nativeSharedGrantFacts"] = new JArray(shared.GetComponents<AddFacts>()
                        .SelectMany(grant => grant.Facts).Select(fact => fact.AssetGuid)), ["antiWithoutInvocation"] = antiAction?.IsAvailableForCast,
                    ["paladinEvil"] = palAction?.IsAvailableForCast, ["controlled"] = controllable.Contains(both),
                    ["nativePaladinEvil"] = AcquiredDonor(both, Blueprint<BlueprintAbility>(TurnChannelFixture.PaladinDonor))?.IsAvailableForCast,
                    ["nativeAntipaladinWithoutInvocation"] = AcquiredDonor(both, donor)?.IsAvailableForCast };
                if (antiAction == null || palAction == null || antiAction.IsAvailableForCast || palAction.IsAvailableForCast ||
                    (bool?)row["separateChoices"]["nativePaladinEvil"] != false ||
                    (bool?)row["separateChoices"]["nativeAntipaladinWithoutInvocation"] != false)
                {
                    problems.Add("The shared acquisition did not keep each donor's permission checks.");
                    yield break;
                }
                GrantInsinuatorInvocation(both);
                var target = SpawnNative(Skeleton, "SharedChannelTarget", Spot(3f, 0f));
                target.Descriptor.Faction = both.Faction;
                yield return null;
                foreach (object step in CastAndRecordDc(both, antiAction, target, EffectiveChannelDc(AcquiredDonor(both, donor)),
                    pool, row, "antipaladinCast", 2)) yield return step;
                target.Descriptor.RemoveFact(Blueprint<BlueprintFeature>(UndeadType));

                // Keep the same shared grant, align for ordinary Paladin and fund its own native progression.
                both.Descriptor.Alignment.Set(Alignment.LawfulGood);
                for (int i = 0; i < 4; i++) both.Descriptor.Progression.AddClassLevel(
                    Blueprint<BlueprintCharacterClass>(ExpectedSources.Single(source => source.Kind == "Paladin").ClassGuid));
                both.Descriptor.Resources.Restore(pool);
                var other = SpawnNative(Skeleton, "SharedPaladinTarget", Spot(3f, 0f));
                other.Descriptor.Faction = both.Faction;
                yield return null;
                foreach (object step in CastAndRecordDc(both, palAction, other,
                    EffectiveChannelDc(AcquiredDonor(both, Blueprint<BlueprintAbility>(TurnChannelFixture.PaladinDonor))),
                    pool, row, "paladinCast", 2)) yield return step;
            }
            finally { if (newlyControlled) controllable.Remove(both); }
        }

        private IEnumerable<object> ProviderMigration()
        {
            var unit = Game.Instance.Player.MainCharacter.Value;
            var pool = Blueprint<BlueprintAbilityResource>(OraclePool);
            var direct = RouteAction(OracleHarm, "Direct");
            var child = RouteAction(OracleHarm, "Child");
            var wrapper = unit.Descriptor.Abilities.GetAbility(child.Parent);
            var action = wrapper == null ? null : new AbilityData(wrapper.Data, child);
            var row = new JObject { ["feat"] = unit.Descriptor.HasFact(Feat),
                ["source"] = unit.Descriptor.HasFact(Blueprint<BlueprintFeature>(OracleRevelation)),
                ["oracleDirectGrants"] = unit.Descriptor.Abilities.Enumerable.Count(ability => ability.Blueprint == direct),
                ["child"] = child.AssetGuid, ["available"] = action?.IsAvailableForCast == true,
                ["pool"] = unit.Descriptor.Resources.GetResourceAmount(pool),
                ["slotEmpty"] = unit.UISettings.GetSlot(TurnPinSlot, unit) is MechanicActionBarSlotEmpty };
            result["migration"] = row;
            if (!(bool)row["feat"] || !(bool)row["source"] || (int)row["oracleDirectGrants"] != 1 ||
                !(bool)row["available"] || (int)row["pool"] != 3 || !(bool)row["slotEmpty"])
                problems.Add("The Oracle Turn grant failed to reconcile after loading the pre-expansion fixture.");
            yield break;
        }
    }
}
