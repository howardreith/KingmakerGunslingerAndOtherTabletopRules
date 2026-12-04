using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal static partial class TurnChannelFixture
    {
        // Fact.PostLoad clears the serialized component data. Capture the saved
        // Turn grant state before any PostLoad consumer can replace it.
        private static readonly ConditionalWeakTable<UnitDescriptor, JObject> SavedTurnState =
            new ConditionalWeakTable<UnitDescriptor, JObject>();

        internal static void WatchSavedTurnState(HarmonyInstance harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(UnitDescriptor), "PostLoad"),
                prefix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(OnTurnOwnerLoading)))
                    { prioritiy = Priority.First });
        }

        internal static JObject ReadSavedTurnState(UnitDescriptor owner) =>
            owner != null && SavedTurnState.TryGetValue(owner, out var state) ? state : null;

        private static void OnTurnOwnerLoading(UnitDescriptor __instance)
        {
            try
            {
                var field = AccessTools.Field(typeof(Fact), "m_ComponentsData");
                foreach (Fact fact in __instance.Progression.Features.Enumerable)
                {
                    if (!(field?.GetValue(fact) is IEnumerable entries)) continue;
                    var saved = new JArray();
                    foreach (object entry in entries)
                    {
                        var type = entry.GetType();
                        string name = type.GetField("ComponentName")?.GetValue(entry) as string;
                        if (name == null || !name.StartsWith("$KMG_TurnUndead_", StringComparison.Ordinal)) continue;
                        var data = new JObject();
                        if (type.GetField("Data")?.GetValue(entry) is IDictionary values)
                            foreach (DictionaryEntry value in values)
                                data[value.Key.ToString()] = value.Value == null ? null : JToken.FromObject(value.Value.ToString());
                        saved.Add(new JObject { ["component"] = name, ["data"] = data });
                    }
                    if (saved.Count == 0) continue;
                    SavedTurnState.Remove(__instance);
                    SavedTurnState.Add(__instance, new JObject { ["fact"] = fact.Blueprint?.AssetGuid, ["components"] = saved });
                }
            }
            catch (Exception exception)
            {
                SavedTurnState.Remove(__instance);
                SavedTurnState.Add(__instance, new JObject { ["error"] = exception.GetType().Name + ": " + exception.Message });
            }
        }
    }

    internal sealed partial class TurnUndeadProbe
    {
        private const string FreshIndependentLabel = "kmgturnfreshindependent";
        private const string IndependentThirdDirect = "bb749282a818491d0bdb8abf900a4082";
        private const string TurnGrantFormatComponent = "$KMG_TurnUndead_GrantFormat";
        private const string CurrentTurnGrantFormat = "verified-acquisitions-v1";

        private JArray ObserveArchivedRecognition(UnitEntityData hero)
        {
            // The product's own per-owner recognition, read without changing it.
            var rows = new JArray();
            foreach (object pair in ((IEnumerable)Member(set, "ArchivedPairs")).Cast<object>())
            {
                var scope = pair.GetType().GetMethod("RecognizedScope", Any).Invoke(pair, new object[] { hero.Descriptor });
                rows.Add(new JObject { ["harm"] = ((BlueprintAbility)Member(pair, "Harm")).AssetGuid,
                    ["harmOrigin"] = ((BlueprintAbility)Member(pair, "HarmOrigin")).AssetGuid,
                    ["heal"] = ((BlueprintAbility)Member(pair, "Heal")).AssetGuid,
                    ["healOrigin"] = ((BlueprintAbility)Member(pair, "HealOrigin")).AssetGuid,
                    ["scope"] = scope.ToString() });
            }
            return rows;
        }

        private IEnumerable<object> WriteFreshIndependentChannels()
        {
            var game = Game.Instance;
            bool paused = game.IsPaused;
            var hero = game.Player.MainCharacter.Value;
            var source = Blueprint<BlueprintFeature>(TurnChannelFixture.UnlistedPairSource);
            var permission = Blueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission);
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.UnlistedPairPool);
            var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHeal);
            var third = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedIndependent);
            var oracle = Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099");
            var row = new JObject { ["entryPaused"] = paused, ["nativeSaveAllowed"] = game.SaveManager.IsSaveAllowed() };
            result["roundEightWrite"] = row;
            if (!game.SaveManager.IsSaveAllowed() || game.Player.IsInCombat || !game.Player.Party.Contains(hero) ||
                !(hero.UISettings.GetSlot(TurnPinSlot, hero) is MechanicActionBarSlotEmpty) ||
                hero.Descriptor.HasFact(source) || hero.Descriptor.HasFact(Feat) || hero.Descriptor.HasFact(permission))
            {
                problems.Add("The fresh independent owner requires a writable disposable hero without the feature, Turn or third permission.");
                yield break;
            }
            game.IsPaused = true;
            try
            {
                for (int frame = 0; frame < 30 && !game.IsPaused; frame++) yield return null;
                hero.Stats.Wisdom.BaseValue = 18;
                hero.Stats.Charisma.BaseValue = 18;
                Level(hero, oracle, 2);
                if (hero.Descriptor.Progression.CharacterLevel % 2 != 0) Level(hero, oracle, 1);
                hero.Descriptor.AddFact(source);
                row["selection"] = SelectOracleTurn(hero, oracle, true, source, heal.Parent);
                hero.Descriptor.Resources.Restore(pool);
                string thirdDirectId = DeriveWitnessForm(third, pool, null);
                string healDirectId = DeriveWitnessForm(heal, pool, null);
                string harmDirectId = DeriveWitnessForm(harm, pool, null);
                var healRoot = hero.Descriptor.Abilities.GetAbility(heal.Parent);
                var thirdRoot = third.Parent == null ? null : hero.Descriptor.Abilities.GetAbility(third.Parent);
                var thirdDirect = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(thirdDirectId);
                var healDirect = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(healDirectId);
                var harmDirect = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(harmDirectId);
                row["thirdDirect"] = thirdDirectId;
                row["thirdDirectLearned"] = thirdDirect != null && hero.Descriptor.Abilities.GetAbility(thirdDirect) != null;
                row["healDirect"] = healDirectId;
                row["healDirectLearned"] = healDirect != null && hero.Descriptor.Abilities.GetAbility(healDirect) != null;
                row["originalHarmDirectLearned"] = harmDirect != null && hero.Descriptor.Abilities.GetAbility(harmDirect) != null;
                row["originalHarmWrapperLearned"] = hero.Descriptor.Abilities.GetAbility(harm.Parent) != null;
                row["healWrapperLearned"] = healRoot?.Active == true;
                row["thirdWrapperLearned"] = thirdRoot?.Active == true;
                row["recognition"] = ObserveArchivedRecognition(hero);
                var choices = new JArray();
                var actions = new List<AbilityData>();
                foreach (var step in ObserveTurnChoices(hero, pool, choices, reselect: true, actions: actions)) yield return step;
                row["choices"] = choices;
                string healChildId = DeriveWitnessForm(heal, pool, heal.Parent);
                var healChild = actions.SingleOrDefault(action => action.Blueprint.AssetGuid == healChildId);
                int capacity = hero.Descriptor.Resources.GetResourceAmount(pool);
                row["capacity"] = capacity;
                if ((bool?)row["selection"]["selected"] != true || thirdDirectId != IndependentThirdDirect ||
                    !(bool)row["thirdDirectLearned"] || !(bool)row["healDirectLearned"] || (bool)row["originalHarmDirectLearned"] ||
                    (bool)row["originalHarmWrapperLearned"] || !(bool)row["healWrapperLearned"] || !(bool)row["thirdWrapperLearned"] ||
                    ((JArray)row["recognition"]).Count == 0 ||
                    ((JArray)row["recognition"]).Any(pair => (string)pair["scope"] != "None") ||
                    choices.Count != 1 || healChild?.IsAvailableForCast != true || capacity <= 3)
                {
                    problems.Add("The fresh owner did not acquire independent heal and third actions in launch 02's layout.");
                    yield break;
                }
                hero.Descriptor.Resources.Spend(pool, capacity - 3);
                hero.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = hero, Ability = healChild }, TurnPinSlot);
                hero.UISettings.SetDirty();
                row["pin"] = healChild.Blueprint.AssetGuid;
                row["uses"] = hero.Descriptor.Resources.GetResourceAmount(pool);
                if ((int)row["uses"] != 3)
                {
                    problems.Add("The fresh owner did not save at exactly three uses.");
                    yield break;
                }
                foreach (var step in WriteNamedTurnSave(FreshIndependentLabel, row)) yield return step;
            }
            finally { game.IsPaused = paused; }
            for (int frame = 0; frame < 30 && game.IsPaused != paused; frame++) yield return null;
            row["pauseRestored"] = game.IsPaused == paused;
        }

        private IEnumerable<object> ReadFreshIndependentChannels()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var hero = Game.Instance.Player.MainCharacter.Value;
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.UnlistedPairPool);
            var permission = Blueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHeal);
            var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm);
            var third = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedIndependent);
            var saved = TurnChannelFixture.ReadSavedTurnState(hero.Descriptor);
            var marker = (saved?["components"] as JArray)?.OfType<JObject>()
                .SingleOrDefault(component => (string)component["component"] == TurnGrantFormatComponent);
            var legacyMarkers = (saved?["components"] as JArray)?.OfType<JObject>().Count(component =>
                ((string)component["component"]).StartsWith("$KMG_TurnUndead_ArchivedPair_", StringComparison.Ordinal)) ?? -1;
            var healRoot = hero.Descriptor.Abilities.GetAbility(heal.Parent);
            var thirdDirect = hero.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>(IndependentThirdDirect));
            var pin = (hero.UISettings.GetSlot(TurnPinSlot, hero) as MechanicActionBarSlotAbility)?.Ability;
            var row = new JObject { ["savedTurnState"] = saved, ["legacyPairMarkers"] = legacyMarkers,
                ["savedFormat"] = marker?["data"]?["Format"], ["savedCapabilityPairs"] = marker?["data"]?["CapabilityPairs"],
                ["savedWrapperPairs"] = marker?["data"]?["WrapperPairs"], ["pin"] = pin?.Blueprint?.AssetGuid,
                ["thirdDirectLearned"] = thirdDirect?.Active == true,
                ["thirdDirectFromFeatGrant"] = thirdDirect != null && thirdDirect.SourceItem == null,
                ["originalHarmWrapperLearned"] = hero.Descriptor.Abilities.GetAbility(harm.Parent) != null,
                ["thirdWrapperLearned"] = third.Parent != null && hero.Descriptor.Abilities.GetAbility(third.Parent)?.Active == true,
                ["permissionHeldAtLoad"] = hero.Descriptor.HasFact(permission),
                ["recognition"] = ObserveArchivedRecognition(hero),
                ["uses"] = hero.Descriptor.Resources.GetResourceAmount(pool) };
            result["roundEightRead"] = row;
            if ((string)row["savedFormat"] != CurrentTurnGrantFormat ||
                !string.IsNullOrEmpty((string)row["savedCapabilityPairs"]) || !string.IsNullOrEmpty((string)row["savedWrapperPairs"]) ||
                legacyMarkers != 0 || pin?.Blueprint?.AssetGuid != DeriveWitnessForm(heal, pool, heal.Parent) ||
                !(bool)row["thirdDirectLearned"] || !(bool)row["thirdDirectFromFeatGrant"] || (bool)row["originalHarmWrapperLearned"] ||
                !(bool)row["thirdWrapperLearned"] || (bool)row["permissionHeldAtLoad"] || healRoot?.Active != true ||
                ((JArray)row["recognition"]).Count == 0 ||
                ((JArray)row["recognition"]).Any(pair => (string)pair["scope"] != "None") || (int)row["uses"] != 3)
            {
                problems.Add("The cold fresh owner did not keep its current-format marker, independent actions and three uses.");
                yield break;
            }

            var initial = new JArray();
            var actions = new List<AbilityData>();
            foreach (var step in ObserveTurnChoices(hero, pool, initial, reselect: true, actions: actions)) yield return step;
            row["choicesWithoutThirdPermission"] = initial;
            var healChild = actions.SingleOrDefault(action => action.Blueprint == pin.Blueprint);
            if (initial.Count != 1 || healChild?.IsAvailableForCast != true)
            {
                problems.Add("The cold fresh owner did not show only its funded independent heal choice.");
                yield break;
            }
            var target = SpawnNative(Skeleton, "FreshIndependentThird", NearCaster(hero, 3f, 0f));
            yield return null;
            foreach (var step in ObserveDeniedTurn(hero, thirdDirect.Data, target, pool, row, "thirdDirectDenied")) yield return step;

            var held = hero.Descriptor.AddFact(permission);
            try
            {
                var permitted = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, permitted, reselect: true)) yield return step;
                row["choicesWithThirdPermission"] = permitted;
                string thirdChildId = DeriveWitnessForm(third, pool, third.Parent);
                if (permitted.Count != 2 || permitted.Any(choice => (bool?)choice["available"] != true) ||
                    !permitted.Any(choice => (string)choice["ability"] == thirdChildId))
                    problems.Add("Granting the third permission did not add exactly the independent third choice.");
            }
            finally { hero.Descriptor.RemoveFact(held); }
            var revoked = new JArray();
            foreach (var step in ObserveTurnChoices(hero, pool, revoked, reselect: true)) yield return step;
            row["choicesAfterThirdPermission"] = revoked;
            if (revoked.Count != 1 || (string)revoked[0]["ability"] != pin.Blueprint.AssetGuid)
                problems.Add("Revoking the third permission did not return to the single independent heal choice.");

            foreach (var step in CastAndRecordDc(hero, healChild, target, EffectiveChannelDc(new AbilityData(healRoot.Data, heal)),
                pool, row, "independentHealCast", 1)) yield return step;
        }

        private IEnumerable<object> ObserveUnaffectedOriginalPair()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var hero = Game.Instance.Player.MainCharacter.Value;
            bool secondaryPublic = mode == "provider-v27-unlisted-pair-with-unowned-public";
            var source = Blueprint<BlueprintFeature>(TurnChannelFixture.UnlistedPairSource);
            var secondary = Blueprint<BlueprintFeature>(TurnChannelFixture.UnownedHarmGrant);
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.UnlistedPairPool);
            var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHeal);
            var third = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedIndependent);
            var thirdPermission = Blueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission);
            var harmPermission = Blueprint<BlueprintFeature>(TurnChannelFixture.HarmRegistryPermission);
            var oracle = Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099");
            Level(hero, oracle, 2);
            if (hero.Descriptor.Progression.CharacterLevel % 2 != 0) Level(hero, oracle, 1);
            hero.Stats.Charisma.BaseValue = 18;
            hero.Descriptor.AddFact(source);
            var selection = SelectOracleTurn(hero, oracle, true, source, heal.Parent);
            hero.Descriptor.Resources.Restore(pool);
            var healRoot = hero.Descriptor.Abilities.GetAbility(heal.Parent);
            var harmRoot = hero.Descriptor.Abilities.GetAbility(harm.Parent);
            string directId = DeriveWitnessForm(harm, pool, null);
            var direct = hero.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>(directId));
            var row = new JObject { ["secondaryPublicRegistration"] = secondaryPublic, ["selection"] = selection,
                ["secondaryFeature"] = secondary.AssetGuid, ["secondaryOwned"] = hero.Descriptor.HasFact(secondary),
                ["secondaryGrantsOriginalHeal"] = secondary.GetComponents<Kingmaker.UnitLogic.FactLogic.AddFacts>()
                    .Any(grant => grant.Facts.Contains(heal.Parent)),
                ["secondaryGrantsThirdWrapper"] = third.Parent != null && secondary.GetComponents<Kingmaker.UnitLogic.FactLogic.AddFacts>()
                    .Any(grant => grant.Facts.Contains(third.Parent)),
                // The secondary requirement exists only in the public-registration variant.
                ["secondaryRequirementRegistered"] = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission) != null,
                ["permissionsAbsent"] = !hero.Descriptor.HasFact(thirdPermission) && !hero.Descriptor.HasFact(harmPermission) &&
                    (ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission) is BlueprintFeature review
                        ? !hero.Descriptor.HasFact(review) : true),
                ["harmWrapperLearned"] = harmRoot?.Active == true, ["harmWrapperGated"] = harmRoot?.Data.IsVisible() == false,
                ["healWrapperLearned"] = healRoot?.Active == true, ["sharedDirect"] = directId,
                ["sharedDirectLearned"] = direct?.Active == true,
                ["thirdWrapperLearned"] = third.Parent != null && hero.Descriptor.Abilities.GetAbility(third.Parent) != null,
                ["uses"] = hero.Descriptor.Resources.GetResourceAmount(pool) };
            result["originalPairWithSecondary"] = row;
            if ((bool?)selection["selected"] != true || (bool)row["secondaryOwned"] || !(bool)row["secondaryGrantsOriginalHeal"] ||
                !(bool)row["secondaryGrantsThirdWrapper"] || !(bool)row["permissionsAbsent"] || !(bool)row["harmWrapperLearned"] ||
                !(bool)row["harmWrapperGated"] || !(bool)row["healWrapperLearned"] || !(bool)row["sharedDirectLearned"] ||
                (bool)row["thirdWrapperLearned"] || (int)row["uses"] < 2)
            {
                problems.Add("The original-only owner did not hold exactly the original feature, its gated harm and funded pool.");
                yield break;
            }

            var choices = new JArray();
            var menus = new JArray();
            foreach (var step in ObserveTurnChoices(hero, pool, choices, menus, reselect: true)) yield return step;
            row["choices"] = choices;
            row["menus"] = menus;
            if (choices.Count != 1 || (bool?)choices[0]["available"] != true ||
                (string)choices[0]["ability"] != DeriveWitnessForm(harm, pool, heal.Parent))
                problems.Add("The secondary registration changed the original owner's single shared Turn choice.");

            var target = SpawnNative(Skeleton, "OriginalPairThroughHeal", NearCaster(hero, 3f, 0f));
            yield return null;
            foreach (var step in CastAndRecordDc(hero, direct.Data, target, EffectiveChannelDc(new AbilityData(healRoot.Data, heal)),
                pool, row, "originalDirectThroughHeal", 1)) yield return step;

            var thirdDirect = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(DeriveWitnessForm(third, pool, null));
            row["thirdDirectRegistered"] = thirdDirect != null;
            if (thirdDirect == null)
            {
                problems.Add("The unowned independent third has no registered Turn definition to command.");
                yield break;
            }
            // The permission alone must not stand in for the unowned feature.
            var held = hero.Descriptor.AddFact(thirdPermission);
            try
            {
                foreach (var step in ObserveDeniedTurn(hero, new AbilityData(thirdDirect, hero.Descriptor), target, pool, row,
                    "unownedThirdDenied")) yield return step;
            }
            finally { hero.Descriptor.RemoveFact(held); }
        }
    }
}
