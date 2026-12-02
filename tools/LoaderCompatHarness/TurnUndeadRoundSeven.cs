using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.UnitLogic;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private const string ShamanPairFeature = "708b7f1172bd48aca05454a9791447b3";
        private const string ShamanPairHarm = "c1f06365791c4aa9a7481ea1253efaab";
        private const string ShamanSavedHeal = "6e1e3ab4fbf5b5514fc8279b7eff669c";
        private const string ClericSavedDirect = "8ec33a2aab964efc8b02448c2a3257c0";
        private const string ShamanPairLabel = "kmgturnshamanhealpin";
        private const string ClericPairLabel = "kmgturnclericdirectpin";

        private void ObserveBasePositiveRegistry()
        {
            var assembly = AppDomain.CurrentDomain.GetAssemblies().Single(value => value.GetName().Name == "CallOfTheWild");
            var registry = ReadRegistry(assembly.GetType("CallOfTheWild.ChannelEnergyEngine", true), out string status);
            result["basePositiveRegistry"] = status;
            if (registry == null)
            {
                problems.Add("Could not read the installed positive channel entries.");
                return;
            }
            var rows = new JArray();
            foreach (var entry in registry)
            {
                var type = entry.GetType();
                string role = type.GetField("channel_type", Any).GetValue(entry).ToString();
                if (role != "PositiveHarm" && role != "PositiveHeal") continue;
                var donor = (BlueprintAbility)type.GetField("ability", Any).GetValue(entry);
                var wrapper = (BlueprintAbility)type.GetField("base_ability", Any).GetValue(entry);
                var feature = (BlueprintFeature)type.GetField("parent_feature", Any).GetValue(entry);
                var requirements = (BlueprintUnitFact[])type.GetField("required_facts", Any).GetValue(entry);
                rows.Add(new JObject { ["role"] = role, ["donor"] = donor?.AssetGuid, ["wrapper"] = wrapper?.AssetGuid,
                    ["feature"] = feature?.AssetGuid, ["pool"] = donor?.GetComponent<AbilityResourceLogic>()?.RequiredResource?.AssetGuid,
                    ["requires"] = new JArray((requirements ?? Array.Empty<BlueprintUnitFact>()).Select(fact => fact.AssetGuid).OrderBy(id => id)) });
            }
            result["basePositiveEntries"] = rows;
        }

        private IEnumerable<object> ProviderPairPinWrite(bool shaman)
        {
            if (shaman) ObserveBasePositiveRegistry();
            var game = Game.Instance;
            bool entryPaused = game.IsPaused;
            game.IsPaused = true;
            for (int frame = 0; frame < 30 && !game.IsPaused; frame++) yield return null;
            var hero = game.Player.MainCharacter.Value;
            var source = Blueprint<BlueprintFeature>(shaman ? ShamanPairFeature : ChannelPositive);
            var row = new JObject { ["entryPaused"] = entryPaused, ["nativeSaveAllowed"] = game.SaveManager.IsSaveAllowed() };
            result["pairPinWrite"] = row;
            if (!game.IsPaused || game.Player.IsInCombat || !game.SaveManager.IsSaveAllowed() ||
                !(hero.UISettings.GetSlot(TurnPinSlot, hero) is MechanicActionBarSlotEmpty) ||
                hero.Descriptor.HasFact(Feat) || hero.Descriptor.HasFact(source))
            {
                problems.Add("The isolated pair writer requires an idle writable fixture with an empty pin and no prior channel.");
                yield break;
            }
            hero.Stats.Charisma.BaseValue = 18;
            hero.Stats.Wisdom.BaseValue = 18;
            var levelClass = shaman
                ? (BlueprintCharacterClass)AppDomain.CurrentDomain.GetAssemblies().Single(value => value.GetName().Name == "CallOfTheWild")
                    .GetType("CallOfTheWild.Shaman", true).GetField("shaman_class", Any).GetValue(null)
                : Blueprint<BlueprintCharacterClass>(ClericClass);
            Level(hero, levelClass, 4);
            hero.Descriptor.AddFact(source);
            hero.Descriptor.AddFact(Feat);
            var action = Blueprint<BlueprintAbility>(shaman ? ShamanSavedHeal : ClericSavedDirect);
            var pool = action.GetComponent<AbilityResourceLogic>().RequiredResource;
            hero.Descriptor.Resources.Restore(pool);
            int capacity = hero.Descriptor.Resources.GetResourceAmount(pool);
            var data = AcquiredDonor(hero, action);
            row["capacity"] = capacity;
            if (capacity <= 3 || data?.IsAvailableForCast != true)
            {
                problems.Add("The pair writer did not find the original, funded Turn action.");
                yield break;
            }
            hero.Descriptor.Resources.Spend(pool, capacity - 3);
            hero.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = hero, Ability = data }, TurnPinSlot);
            hero.UISettings.SetDirty();
            row["pin"] = action.AssetGuid;
            row["wrapper"] = action.Parent?.AssetGuid;
            row["pool"] = pool.AssetGuid;
            row["uses"] = hero.Descriptor.Resources.GetResourceAmount(pool);
            foreach (object step in WriteNamedTurnSave(shaman ? ShamanPairLabel : ClericPairLabel, row)) yield return step;
            game.IsPaused = entryPaused;
            int ticks = 0;
            while (ticks < 30 && game.IsPaused != entryPaused)
            {
                ticks++;
                yield return null;
            }
            row["pauseFrames"] = ticks;
            row["pauseRestored"] = game.IsPaused == entryPaused;
        }
    }
}
