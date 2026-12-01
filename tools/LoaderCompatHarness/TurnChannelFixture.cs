using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal static class TurnChannelFixture
    {
        internal const string ValidFeature = "a808ba204ce14223a61cc7fd70c2228c";
        internal const string InvalidFeature = "4b98d1b920694bbc8facac9e20a13ad4";
        internal const string Permission = "5e6256a9489c4f878fc6def50c09a2bb";
        internal const string Discount = "2c8cafabff664e96869d20fb363fe69e";
        internal const string Ability = "e42e33f41a7648aa9e8b63f0634d96be";
        internal const string Resource = "40d91cddb6814b4e9510e8d0bd9cc761";

        internal static void Install(HarmonyInstance harmony, HarnessRequest request)
        {
            if (!request.Steps.Any(step => step.Op == "kmgTurnUndead" && step.Match == "provider-extension")) return;
            MethodInfo load = AccessTools.Method(typeof(LibraryScriptableObject), "LoadDictionary");
            MethodInfo append = AccessTools.Method(typeof(TurnChannelFixture), nameof(AddProviders));
            harmony.Patch(load, postfix: new HarmonyMethod(append) { prioritiy = Priority.Last });
        }

        private static void AddProviders(LibraryScriptableObject __instance)
        {
            if (__instance.BlueprintsByAssetId.ContainsKey(ValidFeature)) return;
            var oracle = (BlueprintAbility)__instance.BlueprintsByAssetId["0013d37dd8b247b496cfe4c5853e4cf6"];
            var original = (BlueprintFeature)__instance.BlueprintsByAssetId["98382c1e21e1444b9c5274f86a5d0ad4"];
            var sourceResource = oracle.GetComponent<AbilityResourceLogic>().RequiredResource;
            var pool = Add(__instance, UnityEngine.Object.Instantiate(sourceResource), Resource);
            var permit = Add(__instance, ScriptableObject.CreateInstance<BlueprintFeature>(), Permission);
            var discount = Add(__instance, ScriptableObject.CreateInstance<BlueprintFeature>(), Discount);
            var payer = ScriptableObject.CreateInstance<AbilityResourceLogic>();
            payer.name = "$FixtureChannelPayment";
            payer.RequiredResource = pool;
            payer.Amount = 2;
            payer.IsSpendResource = payer.CostIsCustom = true;
            var cost = ScriptableObject.CreateInstance<FixtureChannelCost>();
            cost.name = "$FixtureChannelCost";
            cost.Discount = discount;
            var checker = ScriptableObject.CreateInstance<AbilityCasterHasFacts>();
            checker.name = "$FixtureChannelCheck";
            checker.Facts = new BlueprintUnitFact[] { permit };
            var burst = UnityEngine.Object.Instantiate(oracle.GetComponent<AbilityTargetsAround>());
            AccessTools.Field(typeof(AbilityTargetsAround), "m_Radius").SetValue(burst, new Feet(5));
            var ability = Add(__instance, UnityEngine.Object.Instantiate(oracle), Ability);
            ability.Parent = null;
            ability.ComponentsArray = oracle.ComponentsArray.Where(component =>
                !(component is AbilityResourceLogic) && !(component is AbilityTargetsAround))
                .Concat(new BlueprintComponent[] { payer, cost, checker, burst }).ToArray();
            var broken = Add(__instance, UnityEngine.Object.Instantiate(ability), "d2b9597f01014952925faabce3598e6");
            broken.Parent = null;
            broken.ComponentsArray = ability.ComponentsArray.Where(component => !(component is ContextAbilityParamsCalculator)).ToArray();

            var product = ProductProbes.Entry().Assembly;
            var registration = product.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadChannelProviders", true)
                .GetMethod("Register", BindingFlags.Public | BindingFlags.Static);
            foreach (var pair in new[] { Tuple.Create(ValidFeature, ability), Tuple.Create(InvalidFeature, broken) })
            {
                var feature = Add(__instance, UnityEngine.Object.Instantiate(original), pair.Item1);
                var grant = ScriptableObject.CreateInstance<AddFacts>();
                grant.name = "$FixtureChannelGrant";
                grant.Facts = new BlueprintUnitFact[] { pair.Item2 };
                var grantPool = ScriptableObject.CreateInstance<AddAbilityResources>();
                grantPool.name = "$FixtureChannelPool";
                grantPool.Resource = pool;
                grantPool.RestoreAmount = true;
                feature.ComponentsArray = new BlueprintComponent[] { grantPool, grant };
                registration.Invoke(null, new object[] { feature, pair.Item2, Array.Empty<BlueprintUnitFact>() });
            }
        }

        private static T Add<T>(LibraryScriptableObject library, T blueprint, string id) where T : BlueprintScriptableObject
        {
            blueprint.name = "TurnChannelFixture_" + id;
            AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(blueprint, id);
            library.BlueprintsByAssetId.Add(id, blueprint);
            library.GetAllBlueprints().Add(blueprint);
            return blueprint;
        }
    }

    internal sealed class FixtureChannelCost : BlueprintComponent, IAbilityResourceCostCalculator
    {
        internal BlueprintFeature Discount;
        public int Calculate(AbilityData ability) { return ability.Caster.HasFact(Discount) ? 1 : 2; }
    }

    internal sealed partial class TurnUndeadProbe
    {
        private IEnumerable<object> ProviderExtension()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var unit = FinalCaster("AdditionalRegisteredChannel", Alignment.TrueNeutral);
            Level(unit, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 2);
            var invalid = Blueprint<BlueprintFeature>(TurnChannelFixture.InvalidFeature);
            var valid = Blueprint<BlueprintFeature>(TurnChannelFixture.ValidFeature);
            var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.Resource);
            var prerequisite = Feat.GetComponents<Prerequisite>().Single();
            unit.Descriptor.AddFact(invalid);
            var row = new JObject { ["invalidQualified"] = prerequisite.Check(null, unit.Descriptor, null) };
            result["extension"] = row;
            if ((bool)row["invalidQualified"]) problems.Add("The malformed optional route qualified.");
            unit.Descriptor.AddFact(valid);
            row["validQualified"] = prerequisite.Check(null, unit.Descriptor, null);
            if (!(bool)row["validQualified"]) problems.Add("The unfamiliar provider did not qualify.");
            unit.Descriptor.AddFact(Feat);
            var routes = ((IEnumerable)Member(set, "Routes")).Cast<object>().ToArray();
            var route = routes.Single(entry => (BlueprintFeature)Member(entry, "Source") == valid);
            var direct = (BlueprintAbility)Member(route, "Direct");
            row["direct"] = direct.AssetGuid;
            var acquired = unit.Descriptor.Abilities.GetAbility(direct);
            if (acquired == null) { problems.Add("The unfamiliar provider did not grant a direct action."); yield break; }
            var turn = acquired.Data;
            var donor = unit.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>(TurnChannelFixture.Ability)).Data;
            row["checkerRefused"] = !turn.IsAvailableForCast;
            if (!(bool)row["checkerRefused"] || !donor.Blueprint.CasterCheckers.Any(checker => !checker.CorrectCaster(unit)))
                problems.Add("Turn bypassed the donor's checker-only permission.");
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.Permission));
            int remaining = unit.Descriptor.Resources.GetResourceAmount(pool);
            if (remaining > 1) unit.Descriptor.Resources.Spend(pool, remaining - 1);
            row["undiscounted"] = turn.ResourceCost;
            row["oneUseBeforeDiscount"] = turn.IsAvailableForCast;
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.Discount));
            row["discounted"] = turn.ResourceCost;
            row["oneUseAfterDiscount"] = turn.IsAvailableForCast;
            if ((int)row["undiscounted"] != 2 || (bool)row["oneUseBeforeDiscount"] ||
                (int)row["discounted"] != 1 || !(bool)row["oneUseAfterDiscount"] || donor.ResourceCost != turn.ResourceCost)
                problems.Add("The registered caster-dependent cost did not mirror its donor.");
            var target = SpawnNative(Skeleton, "OutsideDonorBurstInsideTurn", Spot(6f, 0f));
            yield return null;
            float distance = Vector3.Distance(target.Position, unit.Position);
            row["distanceMeters"] = distance;
            if (distance <= 5.Feet().Meters || distance >= 30.Feet().Meters)
            {
                problems.Add("The fixture target was outside its required donor/Turn distance band.");
                yield break;
            }
            int sequence = Seq;
            int dc = 10 + 2 / 2 + unit.Stats.Charisma.Bonus;
            turnSource = direct.AssetGuid;
            var command = new UnitUseAbility(turn, new TargetWrapper(unit));
            unit.Commands.Run(command);
            foreach (object step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
            row["command"] = command.Result.ToString();
            row["poolAfter"] = unit.Descriptor.Resources.GetResourceAmount(pool);
            row["saves"] = Saves(target, sequence);
            if ((int)row["poolAfter"] != 0 || command.Result.ToString() != "Success")
                problems.Add("The registered Turn route did not cast and debit its own pool.");
            Judge("unfamiliar-provider", target, true, sequence, dc);
        }
    }
}
