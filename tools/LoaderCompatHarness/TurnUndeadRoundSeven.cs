using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.UnitLogic;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Enums;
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

        private IEnumerable<object> ProviderOrdinaryCollision(bool wrongType)
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var hero = Game.Instance.Player.MainCharacter.Value;
            Level(hero, Blueprint<BlueprintCharacterClass>(ClericClass), 4);
            Level(hero, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 3);
            hero.Stats.Charisma.BaseValue = 18;
            hero.Descriptor.AddFact(Blueprint<BlueprintFeature>(ChannelPositive));
            hero.Descriptor.AddFact(Blueprint<BlueprintFeature>(OracleRevelation));
            var nativePool = Blueprint<BlueprintAbilityResource>(ChannelResource);
            hero.Descriptor.Resources.Restore(nativePool);
            hero.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>(OraclePool));

            var released = SourceOf("Cleric");
            var child = (BlueprintAbility)Member(released, "MenuChild");
            var occupant = Blueprint<BlueprintUnitFact>(ClericSavedDirect);
            bool selectable = Feat.GetComponents<Prerequisite>().Single().Check(null, hero.Descriptor, null);
            hero.Descriptor.AddFact(Feat);
            var oracle = AcquiredDonor(hero, RouteAction(OracleHarm, "Child"));
            var row = new JObject { ["wrongType"] = wrongType, ["occupantType"] = occupant.GetType().Name,
                ["occupantPreserved"] = ReferenceEquals(occupant, TurnChannelFixture.OrdinaryCollisionOccupant),
                ["iconPreserved"] = ReferenceEquals(occupant.Icon, TurnChannelFixture.OrdinaryCollisionIcon),
                ["differentIcon"] = occupant.Icon != child.Icon,
                ["directAbsent"] = Member(released, "Direct") == null,
                ["child"] = child.AssetGuid, ["childPublished"] = child.Parent != null,
                ["childAvailable"] = AcquiredDonor(hero, child)?.IsAvailableForCast,
                ["selectable"] = selectable, ["offered"] = (bool)result["featPublished"],
                ["oracleAvailable"] = oracle?.IsAvailableForCast };
            result["ordinaryCollision"] = row;
            if ((occupant is BlueprintFeature) != wrongType ||
                new[] { "occupantPreserved", "iconPreserved", "differentIcon", "directAbsent", "childPublished",
                    "childAvailable", "selectable", "offered", "oracleAvailable" }.Any(name => (bool?)row[name] != true))
                problems.Add("The ordinary collision altered a foreign icon or disabled the surviving form, feat or Oracle.");
            yield break;
        }

        private IEnumerable<object> ProviderClericDirectPin(bool redundant)
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var hero = Game.Instance.Player.MainCharacter.Value;
            var pool = Blueprint<BlueprintAbilityResource>(ChannelResource);
            var pin = hero.UISettings.GetSlot(TurnPinSlot, hero) as MechanicActionBarSlotAbility;
            var action = Direct("Cleric");
            var choices = new JArray();
            foreach (var step in ObserveTurnChoices(hero, pool, choices, reselect: true)) yield return step;
            var access = action.ComponentsArray.Single(component => component.GetType().Name == "TurnUndeadChannelAccess");
            var route = Member(access, "Route");
            var donor = route == null ? null : (BlueprintAbility)Member(route, "Donor");
            var row = new JObject { ["redundantDeclaration"] = redundant, ["pin"] = pin?.Ability?.Blueprint?.AssetGuid,
                ["uses"] = hero.Descriptor.Resources.GetResourceAmount(pool), ["choices"] = choices,
                ["boundDonor"] = donor?.AssetGuid, ["pinAvailable"] = pin?.Ability?.IsAvailableForCast };
            result["clericDirectPin"] = row;
            string expectedDonor = redundant ? TurnChannelFixture.ClericHeal : TurnChannelFixture.ClericHarm;
            if (pin?.Ability?.Blueprint != action || action.AssetGuid != ClericSavedDirect || (int)row["uses"] != 3 ||
                (bool?)row["pinAvailable"] != true || choices.Count != 1 || (string)choices[0]["ability"] != ClericSavedDirect ||
                donor?.AssetGuid != expectedDonor)
            {
                problems.Add("The released Cleric identity or admitted stock counterpart did not survive cold-load.");
                yield break;
            }
            var nativeClass = Blueprint<BlueprintCharacterClass>(ClericClass);
            int expectedDc = 10 + hero.Descriptor.Progression.GetClassLevel(nativeClass) / 2 + hero.Stats.Charisma.Bonus;
            row["expectedDc"] = expectedDc;
            var target = SpawnNative(Skeleton, "StockClericPinTarget", NearCaster(hero, 3f, 0f));
            yield return null;
            foreach (var step in CastAndRecordDc(hero, pin.Ability, target, expectedDc, pool, row, "cast", 1))
                yield return step;
        }

        private IEnumerable<object> ProviderShamanThirdPin()
        {
            var hero = Game.Instance.Player.MainCharacter.Value;
            var pool = Blueprint<BlueprintAbility>(ShamanPairHarm).GetComponent<AbilityResourceLogic>().RequiredResource;
            var pin = hero.UISettings.GetSlot(TurnPinSlot, hero) as MechanicActionBarSlotAbility;
            var original = RouteAction(ShamanPairHarm, "Child");
            var additional = RouteAction(TurnChannelFixture.ShamanIndependentDonor, "Direct");
            var permission = Blueprint<BlueprintFeature>(TurnChannelFixture.ShamanIndependentPermission);
            var before = new JArray();
            var beforeMenus = new JArray();
            foreach (var step in ObserveTurnChoices(hero, pool, before, beforeMenus)) yield return step;
            var row = new JObject { ["pin"] = pin?.Ability?.Blueprint?.AssetGuid,
                ["pinWrapper"] = pin?.Ability?.Blueprint?.Parent?.AssetGuid, ["pinUsable"] = pin?.Ability?.IsAvailableForCast,
                ["uses"] = hero.Descriptor.Resources.GetResourceAmount(pool), ["before"] = before, ["menusBefore"] = beforeMenus,
                ["extraBefore"] = AcquiredDonor(hero, additional)?.IsAvailableForCast ?? false };
            result["shamanHealPin"] = row;
            var fact = hero.Descriptor.AddFact(permission);
            var after = new JArray();
            try
            {
                var menus = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, after, menus, reselect: true)) yield return step;
                row["after"] = after;
                row["menusAfter"] = menus;
                row["extraAfter"] = AcquiredDonor(hero, additional)?.IsAvailableForCast;
                row["pinUsableAfter"] = pin?.Ability?.IsAvailableForCast;
            }
            finally { hero.Descriptor.RemoveFact(fact); }
            var lost = new JArray();
            var lostMenus = new JArray();
            foreach (var step in ObserveTurnChoices(hero, pool, lost, lostMenus, reselect: true)) yield return step;
            row["afterLoss"] = lost;
            row["menusAfterLoss"] = lostMenus;
            row["extraAfterLoss"] = AcquiredDonor(hero, additional)?.IsAvailableForCast ?? false;
            row["pinUsableAfterLoss"] = pin?.Ability?.IsAvailableForCast;
            row["usesAfter"] = hero.Descriptor.Resources.GetResourceAmount(pool);
            bool OriginalOnly(JArray rows) => rows.Count == 1 && (string)rows[0]["ability"] == original.AssetGuid &&
                (bool)rows[0]["available"];
            if ((string)row["pin"] != ShamanSavedHeal || (string)row["pinWrapper"] != "329f58fe5cc245a8bdf66c338ce1b2ba" ||
                (int)row["uses"] != 3 || (int)row["usesAfter"] != 3 ||
                new[] { "pinUsable", "pinUsableAfter", "pinUsableAfterLoss", "extraAfter" }.Any(name => (bool?)row[name] != true) ||
                (bool)row["extraBefore"] || (bool)row["extraAfterLoss"] || !OriginalOnly(before) || !OriginalOnly(lost) ||
                after.Count != 2 || !after.Any(choice => (string)choice["ability"] == additional.AssetGuid && (bool)choice["available"]))
                problems.Add("The original Shaman heal pin or the independent ability-gated choices did not survive cold-load.");
        }
    }
}
