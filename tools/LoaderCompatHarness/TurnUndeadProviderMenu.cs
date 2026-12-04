using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private IEnumerable<object> ProviderMenu()
        {
            var game = Game.Instance;
            var main = game.Player.MainCharacter.Value;
            var group = ActionBarManager.Instance?.Group.GroupElements
                .SingleOrDefault(value => value.SlotType == ActionBarSlotType.ActivatableAbility);
            if (group == null || SelectionManager.Instance.GetSingleSelectedUnit() != main || game.Player.IsInCombat)
            {
                problems.Add("The native abilities palette needs the idle selected fixture character.");
                yield break;
            }
            game.IsPaused = true;
            var cotw = System.AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "CallOfTheWild");
            var warpriest = cotw.GetType("CallOfTheWild.Warpriest", true);
            var wpClass = (BlueprintCharacterClass)warpriest.GetField("warpriest_class", Any).GetValue(null);
            main.Stats.Charisma.BaseValue = 16;
            main.Stats.Wisdom.BaseValue = 20;
            Level(main, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 3);
            for (int i = 0; i < 6; i++) main.Descriptor.Progression.AddClassLevel(wpClass);
            foreach (string field in new[] { "warpriest_fervor", "fervor_positive", "channel_positive_energy", "extra_channel" })
            {
                var fact = (BlueprintFeature)warpriest.GetField(field, Any).GetValue(null);
                if (!main.Descriptor.HasFact(fact)) main.Descriptor.AddFact(fact);
            }
            main.Descriptor.AddFact(Blueprint<BlueprintFeature>(OracleRevelation));
            main.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.RequireA));
            main.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.Permission));
            main.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.ValidFeature));
            main.Descriptor.AddFact(Feat);
            var oracle = RouteAction(OracleHarm, "Child");
            var fervor = RouteAction("a3a954850142480d843e650d578ff210", "Child");
            var extra = RouteAction("2f22717ec541494aa20cebc6ef6a4e89", "Child");
            var fallback = RouteAction(TurnChannelFixture.Ability, "Direct");
            var checks = new[] { oracle, fervor, extra, fallback };
            foreach (var ability in checks)
                main.Descriptor.Resources.Restore(ability.GetComponent<AbilityResourceLogic>().RequiredResource);
            var captures = new JArray();
            var rows = new JObject { ["captures"] = captures };
            result["nativeMenus"] = rows;
            ActionBarSpellsGroup menu = null;
            bool groupWasOpen = group.ToggleState;
            restorePresentation = () =>
            {
                if (menu != null && menu.gameObject.activeInHierarchy) menu.Hide(true);
                if (group.ToggleState != groupWasOpen) group.OnClick();
                restorePresentation = null;
            };
            try
            {
                if (!group.ToggleState) group.OnClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                rows["fallback"] = PaletteSlot(group, fallback) is ActionBarGroupSlot row ? ObservePaletteAction(SlotAbility(row)) : null;
                if (rows["fallback"].Type == JTokenType.Null || !(bool)rows["fallback"]["available"])
                    problems.Add("The native palette did not show the usable direct-only route.");
                var directGuids = new[] { OracleHarm, "a3a954850142480d843e650d578ff210", "2f22717ec541494aa20cebc6ef6a4e89" }
                    .Select(id => RouteAction(id, "Direct")).ToArray();
                rows["duplicateDirects"] = new JArray(directGuids.Where(id => PaletteSlot(group, id) != null)
                    .Select(ability => ability.AssetGuid));
                if (rows["duplicateDirects"].HasValues) problems.Add("A menu route also appeared as a direct palette action.");
                foreach (var wrapper in new[] { oracle.Parent, fervor.Parent, extra.Parent }.Distinct())
                {
                    var paletteSlot = PaletteSlot(group, wrapper);
                    if (paletteSlot == null)
                    {
                        problems.Add("The native palette did not show channel wrapper " + wrapper.AssetGuid + ".");
                        continue;
                    }
                    paletteSlot.OnToggleGroupClick();
                    for (int frame = 0; frame < 20; frame++) yield return null;
                    menu = (ActionBarSpellsGroup)Member(paletteSlot, "SubGroup");
                    var entries = MenuRows(menu).Select(SlotAbility).ToArray();
                    var expected = checks.Where(ability => ability.Parent == wrapper).ToArray();
                    rows[wrapper.AssetGuid] = new JArray(entries.Select(ObservePaletteAction));
                    if (expected.Any(ability => entries.Count(data => data.Blueprint == ability && data.IsAvailableForCast) != 1))
                        problems.Add("The native submenu did not show exactly one usable row for each acquired payment route.");
                    foreach (var step in CaptureFinalView(captures, wrapper == oracle.Parent ? "turn-oracle-live-menu" : "turn-warpriest-live-menu"))
                        yield return step;
                    menu?.Hide(true);
                }
                if (fervor.Name == extra.Name)
                    problems.Add("Different Warpriest payment routes have identical action labels.");
            }
            finally { restorePresentation?.Invoke(); }
            game.IsPaused = pausedBefore.Value;
            yield return null;
        }

        private static JObject ObservePaletteAction(AbilityData data)
        {
            return new JObject { ["ability"] = data.Blueprint.AssetGuid, ["name"] = data.Name,
                ["available"] = data.IsAvailableForCast,
                ["pool"] = data.Blueprint.GetComponent<AbilityResourceLogic>()?.RequiredResource?.AssetGuid };
        }
    }
}
