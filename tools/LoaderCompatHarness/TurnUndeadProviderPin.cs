using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private const string ProviderSaveLabel = "kmgturnundeadoraclepin";
        private const string AliasSaveLabel = "kmgturnundeadaliaspin";
        private const string MigrationSaveLabel = "kmgturnundeadmigration";

        private BlueprintAbility RouteAction(string donorId, string member)
        {
            var route = ((IEnumerable)Member(set, "Routes")).Cast<object>().Single(entry =>
                ((BlueprintAbility)Member(entry, "Donor")).AssetGuid == donorId);
            return (BlueprintAbility)Member(route, member);
        }

        private IEnumerable<object> ProviderPinWrite(bool alias = false, bool preExpansion = false)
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
            var source = Blueprint<BlueprintFeature>(alias ? TurnChannelFixture.ValidFeature : OracleRevelation);
            if (!(unit.UISettings.GetSlot(TurnPinSlot, unit) is MechanicActionBarSlotEmpty) ||
                unit.Descriptor.HasFact(Feat) || unit.Descriptor.HasFact(source))
            {
                problems.Add("The fixture already occupies the reserved hotbar slot or has an existing Turn source.");
                yield break;
            }
            unit.Stats.Charisma.BaseValue = 16;
            Level(unit, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 3);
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
            unit.Descriptor.AddFact(source);
            unit.Descriptor.AddFact(Feat);
            var pool = Blueprint<BlueprintAbilityResource>(alias ? TurnChannelFixture.Resource : OraclePool);
            var resources = unit.Descriptor.Resources;
            resources.Restore(pool);
            if (resources.GetResourceAmount(pool) != 4)
            {
                problems.Add("The writer did not have the expected four native uses.");
                yield break;
            }
            resources.Spend(pool, 1);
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
                var child = RouteAction(alias ? TurnChannelFixture.Ability : OracleHarm, "Child");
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
            string label = preExpansion ? MigrationSaveLabel : alias ? AliasSaveLabel : ProviderSaveLabel;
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

        private IEnumerable<object> ProviderPinReload(bool alias = false, bool aliasPresent = false, bool moduleOff = false)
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
            if (!unit.Descriptor.HasFact(Feat) || !available || uses != 3 || offer == moduleOff)
                problems.Add("The cold-loaded pin, partly spent native pool or expected module setting did not survive.");
            yield break;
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
