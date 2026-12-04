using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private const string OldSharedHealChild = "43d7460be504da6e6b57be3ce0d7b156";
        private const string OldThirdChild = "7dd13a23b8092c25f7a8cebba22d38f6";
        private const string SwappedPermissionLabel = "kmgturnthirdpinswapped";

        // The unchanged two-pin archive under its original declarations has two old
        // harm candidates for one heal. Neither may be chosen by current permissions.
        private JObject ObserveThirdPinIdentity(UnitEntityData hero, BlueprintAbilityResource pool)
        {
            var raw = Member(hero.UISettings, "Slots") as MechanicActionBarSlot[];
            var healWrapper = hero.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedHealWrapper));
            JObject Slot(int index)
            {
                var stored = (raw?[index] as MechanicActionBarSlotAbility)?.Ability;
                var resolved = (hero.UISettings.GetSlot(index, hero) as MechanicActionBarSlotAbility)?.Ability;
                return new JObject { ["raw"] = stored?.Blueprint?.AssetGuid, ["resolved"] = resolved?.Blueprint?.AssetGuid,
                    ["origin"] = resolved?.ConvertedFrom?.Blueprint?.AssetGuid,
                    ["onLiveOriginalWrapper"] = healWrapper?.Active == true && ReferenceEquals(resolved?.Fact, healWrapper),
                    ["available"] = resolved?.IsAvailableForCast };
            }
            return new JObject { ["slot11"] = Slot(TurnPinSlot), ["slot12"] = Slot(TurnPinSlot + 1),
                ["recognition"] = ObserveArchivedRecognition(hero),
                ["uses"] = hero.Descriptor.Resources.GetResourceAmount(pool) };
        }

        private bool IdentityKeptUnrecognized(JObject identity) =>
            (string)identity["slot11"]["raw"] == OldSharedHealChild && (string)identity["slot11"]["resolved"] == OldSharedHealChild &&
            (bool)identity["slot11"]["onLiveOriginalWrapper"] && (bool?)identity["slot11"]["available"] == false &&
            (string)identity["slot12"]["raw"] == OldThirdChild && (string)identity["slot12"]["resolved"] == OldThirdChild &&
            (bool)identity["slot12"]["onLiveOriginalWrapper"] && (bool?)identity["slot12"]["available"] == false &&
            ((JArray)identity["recognition"]).Count >= 2 &&
            ((JArray)identity["recognition"]).All(pair => (string)pair["scope"] == "None") && (int)identity["uses"] == 3;

        private IEnumerable<object> ReadAmbiguousThirdPin(bool swapped, bool upgrade = false)
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var hero = Game.Instance.Player.MainCharacter.Value;
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.UnlistedPairPool);
            var thirdPermission = Blueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission);
            var harmPermission = Blueprint<BlueprintFeature>(TurnChannelFixture.HarmRegistryPermission);
            var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHeal);
            var third = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedIndependent);
            var healRoot = hero.Descriptor.Abilities.GetAbility(heal.Parent);
            var harmRoot = hero.Descriptor.Abilities.GetAbility(harm.Parent);
            var thirdDirect = hero.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>(IndependentThirdDirect));
            var saved = TurnChannelFixture.ReadSavedTurnState(hero.Descriptor);
            var marker = (saved?["components"] as JArray)?.OfType<JObject>()
                .SingleOrDefault(component => (string)component["component"] == TurnGrantFormatComponent);
            var row = ObserveThirdPinIdentity(hero, pool);
            row["swappedPermissions"] = swapped;
            row["savedFormat"] = marker?["data"]?["Format"];
            row["savedCapabilityPairs"] = marker?["data"]?["CapabilityPairs"];
            row["savedWrapperPairs"] = marker?["data"]?["WrapperPairs"];
            row["originalHarmWrapper"] = harm.Parent?.AssetGuid;
            row["independentThirdWrapper"] = third.Parent?.AssetGuid;
            row["upgradingV1Candidates"] = upgrade;
            row["thirdPermissionAtLoad"] = hero.Descriptor.HasFact(thirdPermission);
            row["originalHarmRequirementAtLoad"] = hero.Descriptor.HasFact(harmPermission);
            row["harmWrapperLearned"] = harmRoot?.Active == true;
            row["thirdDirectLearned"] = thirdDirect?.Active == true;
            result["roundEightRead"] = row;
            bool markerExpected = swapped
                ? (string)row["savedFormat"] == CurrentTurnGrantFormat && string.IsNullOrEmpty((string)row["savedCapabilityPairs"]) &&
                    string.IsNullOrEmpty((string)row["savedWrapperPairs"])
                : marker == null;
            if (upgrade)
            {
                var oldPairs = ((string)row["savedWrapperPairs"] ?? string.Empty).Split(',');
                markerExpected = (string)row["savedFormat"] == CurrentTurnGrantFormat &&
                    oldPairs.Length == 2 && oldPairs.Distinct().Count() == 2 &&
                    oldPairs.Any(key => key.Contains("." + harm.AssetGuid + "." + TurnChannelFixture.UnlistedHarmWrapper + ".")) &&
                    oldPairs.Any(key => key.Contains("." + third.AssetGuid + "." + third.Parent.AssetGuid + ".")) &&
                    harm.Parent.AssetGuid == TurnChannelFixture.ReplacementWrapper;
            }
            if (!IdentityKeptUnrecognized(row) || !markerExpected || (bool)row["thirdPermissionAtLoad"] == swapped ||
                (bool)row["originalHarmRequirementAtLoad"] != swapped || !(bool)row["harmWrapperLearned"] ||
                !(bool)row["thirdDirectLearned"] || healRoot?.Active != true)
            {
                problems.Add("The archive did not keep both old identities unavailable under the expected permissions and saved format.");
                yield break;
            }

            string currentHealId = DeriveWitnessForm(heal, pool, heal.Parent);
            string currentHarmId = DeriveWitnessForm(harm, pool, harm.Parent);
            string thirdChildId = DeriveWitnessForm(third, pool, third.Parent);
            var choices = new JArray();
            var actions = new List<AbilityData>();
            foreach (var step in ObserveTurnChoices(hero, pool, choices, reselect: true, actions: actions)) yield return step;
            row["choicesAtLoad"] = choices;
            var expected = swapped ? new[] { currentHarmId, currentHealId } : new[] { currentHealId, thirdChildId };
            if (choices.Count != 2 || choices.Any(choice => (bool?)choice["available"] != true) ||
                !expected.All(id => choices.Any(choice => (string)choice["ability"] == id)))
            {
                problems.Add("The current Turn menu did not offer exactly the currently authorized actions.");
                yield break;
            }
            if (!swapped)
            {
                hero.Descriptor.RemoveFact(hero.Descriptor.GetFact(thirdPermission));
                var revoked = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, revoked, reselect: true)) yield return step;
                row["choicesWithoutThirdPermission"] = revoked;
                if (revoked.Count != 1 || (string)revoked[0]["ability"] != currentHealId)
                    problems.Add("Removing the third permission did not leave only the current heal action.");
            }

            if (upgrade)
            {
                // Capture the migrated state before the disposable combat target exists.
                foreach (var step in WriteNamedTurnSave("kmgturnv1upgraded", row)) yield return step;
            }
            var target = SpawnNative(Skeleton, swapped ? "SwappedThirdPinScope" : "AmbiguousThirdPinScope", NearCaster(hero, 3f, 0f));
            yield return null;
            var oldHeal = (hero.UISettings.GetSlot(TurnPinSlot, hero) as MechanicActionBarSlotAbility)?.Ability;
            var oldThird = (hero.UISettings.GetSlot(TurnPinSlot + 1, hero) as MechanicActionBarSlotAbility)?.Ability;
            foreach (var step in ObserveDeniedTurn(hero, oldThird, target, pool, row, "oldThirdChildDenied")) yield return step;
            foreach (var step in ObserveDeniedTurn(hero, thirdDirect.Data, target, pool, row, "thirdDirectDenied")) yield return step;
            // Amended expectation: the ambiguous old shared heal child keeps its slot but is unavailable.
            foreach (var step in ObserveDeniedTurn(hero, oldHeal, target, pool, row, "ambiguousOldHealChildUnavailable")) yield return step;
            var current = actions.Single(action => action.Blueprint.AssetGuid == currentHealId);
            foreach (var step in CastAndRecordDc(hero, current, target, EffectiveChannelDc(new AbilityData(healRoot.Data, heal)),
                pool, row, "currentHealCast", 1)) yield return step;
        }

        private IEnumerable<object> WriteV1Candidates()
        {
            var game = Game.Instance;
            bool paused = game.IsPaused;
            var hero = game.Player.MainCharacter.Value;
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.UnlistedPairPool);
            var third = Blueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission);
            var harm = Blueprint<BlueprintFeature>(TurnChannelFixture.HarmRegistryPermission);
            var row = ObserveThirdPinIdentity(hero, pool);
            result["roundEightWrite"] = row;
            if ((string)row["slot11"]["raw"] != OldSharedHealChild || (string)row["slot12"]["raw"] != OldThirdChild ||
                (int)row["uses"] != 3 || !hero.Descriptor.HasFact(third) || !game.SaveManager.IsSaveAllowed())
            {
                problems.Add("The round-27 writer needs the funded, unchanged two-pin archive.");
                yield break;
            }
            game.IsPaused = true;
            try
            {
                hero.Descriptor.RemoveFact(hero.Descriptor.GetFact(third));
                hero.Descriptor.AddFact(harm);
                row["thirdPermissionBeforeSave"] = hero.Descriptor.HasFact(third);
                row["originalHarmRequirementBeforeSave"] = hero.Descriptor.HasFact(harm);
                foreach (var step in WriteNamedTurnSave("kmgturnv1candidates", row)) yield return step;
            }
            finally { game.IsPaused = paused; }
            for (int frame = 0; frame < 30 && game.IsPaused != paused; frame++) yield return null;
            row["pauseRestored"] = game.IsPaused == paused;
        }

        private IEnumerable<object> WriteSwappedThirdPinPermissions()
        {
            var game = Game.Instance;
            bool paused = game.IsPaused;
            var hero = game.Player.MainCharacter.Value;
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.UnlistedPairPool);
            var thirdPermission = Blueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission);
            var harmPermission = Blueprint<BlueprintFeature>(TurnChannelFixture.HarmRegistryPermission);
            var row = ObserveThirdPinIdentity(hero, pool);
            row["entryPaused"] = paused;
            row["thirdPermissionAtLoad"] = hero.Descriptor.HasFact(thirdPermission);
            row["originalHarmRequirementAtLoad"] = hero.Descriptor.HasFact(harmPermission);
            result["roundEightWrite"] = row;
            if (!game.SaveManager.IsSaveAllowed() || !IdentityKeptUnrecognized(row) || !(bool)row["thirdPermissionAtLoad"] ||
                (bool)row["originalHarmRequirementAtLoad"])
            {
                problems.Add("The writer needs the unchanged archive with both old identities unrecognized under its original permissions.");
                yield break;
            }
            game.IsPaused = true;
            try
            {
                for (int frame = 0; frame < 30 && !game.IsPaused; frame++) yield return null;
                hero.Descriptor.RemoveFact(hero.Descriptor.GetFact(thirdPermission));
                hero.Descriptor.AddFact(harmPermission);
                row["thirdPermissionBeforeSave"] = hero.Descriptor.HasFact(thirdPermission);
                row["originalHarmRequirementBeforeSave"] = hero.Descriptor.HasFact(harmPermission);
                row["recognitionBeforeSave"] = ObserveArchivedRecognition(hero);
                row["usesBeforeSave"] = hero.Descriptor.Resources.GetResourceAmount(pool);
                if ((bool)row["thirdPermissionBeforeSave"] || !(bool)row["originalHarmRequirementBeforeSave"] ||
                    ((JArray)row["recognitionBeforeSave"]).Any(pair => (string)pair["scope"] != "None") ||
                    (int)row["usesBeforeSave"] != 3)
                {
                    problems.Add("Changing the permissions changed the historical recognition or the funded pool.");
                    yield break;
                }
                foreach (var step in WriteNamedTurnSave(SwappedPermissionLabel, row)) yield return step;
            }
            finally { game.IsPaused = paused; }
            for (int frame = 0; frame < 30 && game.IsPaused != paused; frame++) yield return null;
            row["pauseRestored"] = game.IsPaused == paused;
        }
    }
}
