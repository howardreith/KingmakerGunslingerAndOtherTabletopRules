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
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.UnitLogic.Class.LevelUp;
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

        internal const string Conditional = "17eab56c51e34c99a605f3d9262221c8";
        internal const string AliasFeature = "5a3e13f183cb4b1ea94a966103956477";
        internal const string RequireA = "b5196e4578684f349d5a82742f868793";
        internal const string RequireB = "93656305ad7042a6b26c75d3c534da32";
        internal const string Wrapper = "9ccd6523bff549e1866ca692fa2e52b0";
        internal const string ShipCost = "36a7432083174cf98c794f0b8624c0e8";

        private static bool checkConditional;
        private static bool addAlias;
        private static bool useWrapper;
        private static string installedDc;

        internal static void Install(HarmonyInstance harmony, HarnessRequest request)
        {
            checkConditional = request.Steps.Any(step => step.Match == "provider-conditional");
            addAlias = request.Steps.Any(step => step.Match == "provider-alias" || step.Match == "provider-alias-reload");
            useWrapper = request.Steps.Any(step => step.Match?.StartsWith("provider-alias", StringComparison.Ordinal) == true);
            bool installProviders = checkConditional || useWrapper || request.Steps.Any(step =>
                step.Match == "provider-extension" || step.Match == "provider-menu" || step.Match == "provider-favored-dc");
            MethodInfo load = AccessTools.Method(typeof(LibraryScriptableObject), "LoadDictionary");
            if (installProviders)
                harmony.Patch(load, postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(AddProviders)))
                    { prioritiy = Priority.Last });
            installedDc = request.Steps.FirstOrDefault(step => step.Match == "provider-installed-dc" ||
                step.Match == "provider-installed-cotw-dc")?.Match;
            if (installedDc != null)
                harmony.Patch(load, postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnChannelFixture), nameof(InstallCalculator)))
                    { prioritiy = Priority.Last });
        }

        private static void InstallCalculator(LibraryScriptableObject __instance)
        {
            var donor = (BlueprintAbility)__instance.BlueprintsByAssetId["279447a6bf2d3544d93a0a39c3b8e91d"];
            var fighter = (BlueprintCharacterClass)__instance.BlueprintsByAssetId["48ac8db94d5de7645906c7d0ad3bcfbd"];
            var higherCost = Add(__instance, ScriptableObject.CreateInstance<BlueprintFeature>(), ShipCost);
            var payment = UnityEngine.Object.Instantiate(donor.GetComponent<AbilityResourceLogic>());
            payment.ResourceCostIncreasingFacts = new List<BlueprintUnitFact> { higherCost };
            donor.ComponentsArray = donor.ComponentsArray.Select(component => component is AbilityResourceLogic ? payment : component).ToArray();
            var original = donor.GetComponents<ContextAbilityParamsCalculator>().Single();
            if (installedDc == "provider-installed-cotw-dc")
            {
                AccessTools.Field(original.GetType(), "CharacterClasses").SetValue(original, new[] { fighter });
                AccessTools.Field(original.GetType(), "StatType").SetValue(original, Kingmaker.EntitySystem.Stats.StatType.Wisdom);
                return;
            }
            var calculator = ScriptableObject.CreateInstance<ContextCalculateAbilityParamsBasedOnClass>();
            calculator.name = original.name;
            calculator.CharacterClass = fighter;
            calculator.StatType = Kingmaker.EntitySystem.Stats.StatType.Wisdom;
            donor.ComponentsArray = donor.ComponentsArray.Select(component => component == original ? calculator : component).ToArray();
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
            BlueprintAbility wrapper = null;
            if (useWrapper)
            {
                wrapper = Add(__instance, UnityEngine.Object.Instantiate(oracle.Parent), Wrapper);
                var variants = ScriptableObject.CreateInstance<AbilityVariants>();
                variants.name = "$FixtureChannelVariants";
                variants.Variants = new[] { ability };
                wrapper.ComponentsArray = new BlueprintComponent[] { variants };
                ability.Parent = wrapper;
            }
            var broken = Add(__instance, UnityEngine.Object.Instantiate(ability), "d2b9597f01014952925faabce3598e60");
            broken.Parent = null;
            broken.ComponentsArray = ability.ComponentsArray.Where(component => !(component is ContextAbilityParamsCalculator)).ToArray();

            var product = ProductProbes.Entry().Assembly;
            var registration = product.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadChannelProviders", true)
                .GetMethod("Register", BindingFlags.Public | BindingFlags.Static);
            var requiredA = Add(__instance, ScriptableObject.CreateInstance<BlueprintFeature>(), RequireA);
            var requiredB = Add(__instance, ScriptableObject.CreateInstance<BlueprintFeature>(), RequireB);
            var grants = new List<Tuple<string, BlueprintAbility, BlueprintUnitFact[]>>
            {
                Tuple.Create(ValidFeature, ability, new BlueprintUnitFact[] { requiredA }),
                Tuple.Create(InvalidFeature, broken, Array.Empty<BlueprintUnitFact>())
            };
            if (addAlias) grants.Add(Tuple.Create(AliasFeature, ability, new BlueprintUnitFact[] { requiredB }));
            foreach (var pair in grants)
            {
                var feature = Add(__instance, UnityEngine.Object.Instantiate(original), pair.Item1);
                var grant = ScriptableObject.CreateInstance<AddFacts>();
                grant.name = "$FixtureChannelGrant";
                grant.Facts = new BlueprintUnitFact[] { pair.Item2 == ability && wrapper != null ? wrapper : pair.Item2 };
                var grantPool = ScriptableObject.CreateInstance<AddAbilityResources>();
                grantPool.name = "$FixtureChannelPool";
                grantPool.Resource = pool;
                grantPool.RestoreAmount = true;
                feature.ComponentsArray = new BlueprintComponent[] { grantPool, grant };
                registration.Invoke(null, new object[] { feature, pair.Item2, pair.Item3 });
                if (pair.Item1 == ValidFeature)
                    registration.Invoke(null, new object[] { feature, broken, pair.Item3 });
            }
            if (checkConditional) AddConditional(__instance, registration, ability,
                (BlueprintFeature)__instance.BlueprintsByAssetId[ValidFeature], requiredA);
        }

        private static void AddConditional(LibraryScriptableObject library, MethodInfo registration, BlueprintAbility ability,
            BlueprintFeature donorGrant, BlueprintFeature condition)
        {
            var conditional = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), Conditional);
            conditional.Ranks = 1;
            var conditionalGrant = ScriptableObject.CreateInstance<AddFeatureIfHasFact>();
            conditionalGrant.name = "$ConditionalChannel";
            conditionalGrant.CheckedFact = condition;
            conditionalGrant.Feature = donorGrant;
            var fund = ScriptableObject.CreateInstance<AddAbilityResources>();
            fund.name = "$ConditionalChannelPool";
            fund.Resource = ability.GetComponent<AbilityResourceLogic>().RequiredResource;
            fund.RestoreAmount = true;
            conditional.ComponentsArray = new BlueprintComponent[] { conditionalGrant, fund };
            registration.Invoke(null, new object[] { conditional, ability, Array.Empty<BlueprintUnitFact>() });
            var feats = (BlueprintFeatureSelection)library.BlueprintsByAssetId["247a4068296e8be42890143f451b4b45"];
            feats.AllFeatures = feats.AllFeatures.Concat(new[] { conditional }).ToArray();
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
        private IEnumerable<object> ProviderAlias()
        {
            var a = Blueprint<BlueprintFeature>(TurnChannelFixture.ValidFeature);
            var b = Blueprint<BlueprintFeature>(TurnChannelFixture.AliasFeature);
            var x = Blueprint<BlueprintFeature>(TurnChannelFixture.RequireA);
            var y = Blueprint<BlueprintFeature>(TurnChannelFixture.RequireB);
            var prerequisite = Feat.GetComponents<Prerequisite>().Single();
            var cases = new[]
            {
                (Name: "A+Y", Facts: new[] { a, y }, Expected: false),
                (Name: "B+X", Facts: new[] { b, x }, Expected: false),
                (Name: "A+X", Facts: new[] { a, x }, Expected: true),
                (Name: "B+Y", Facts: new[] { b, y }, Expected: true),
                (Name: "both", Facts: new[] { a, b, x, y }, Expected: true)
            };
            var rows = new JObject();
            result["aliasPaths"] = rows;
            foreach (var witness in cases)
            {
                var unit = FinalCaster("Alias" + witness.Name, Alignment.TrueNeutral);
                Level(unit, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 2);
                foreach (var fact in witness.Facts) unit.Descriptor.AddFact(fact);
                unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.Permission));
                bool qualified = prerequisite.Check(null, unit.Descriptor, null);
                unit.Descriptor.AddFact(Feat);
                var child = RouteAction(TurnChannelFixture.Ability, "Child");
                var direct = RouteAction(TurnChannelFixture.Ability, "Direct");
                var wrapper = unit.Descriptor.Abilities.GetAbility(child.Parent);
                bool available = wrapper != null && new AbilityData(wrapper.Data, child).IsAvailableForCast;
                int grants = unit.Descriptor.Abilities.Enumerable.Count(ability => ability.Blueprint == direct);
                rows[witness.Name] = new JObject { ["qualification"] = qualified, ["usable"] = available,
                    ["grants"] = grants, ["wrapper"] = wrapper?.Blueprint.AssetGuid, ["child"] = child.AssetGuid };
                if (qualified != witness.Expected || available != witness.Expected || grants != (witness.Expected ? 1 : 0))
                    problems.Add("The acquired grant and required facts were mismatched for " + witness.Name + ".");
            }
            yield break;
        }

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
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.RequireA));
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
            var target = SpawnNative(Skeleton, "OutsideDonorBurstInsideTurn", Spot(6f, 0f));
            var living = SpawnFriendly("LivingPositiveChannelControl", Spot(4.5f, 0f));
            yield return null;
            int funded = unit.Descriptor.Resources.GetResourceAmount(pool), refusedSeq = Seq;
            turnSource = direct.AssetGuid;
            var attempt = new UnitUseAbility(turn, new TargetWrapper(unit));
            unit.Commands.Run(attempt);
            foreach (object step in Settle(0, 12, () => attempt.IsFinished ||
                !unit.Commands.Raw.Any(current => ReferenceEquals(current, attempt)))) yield return step;
            row["refusedCommand"] = new JObject { ["result"] = attempt.Result.ToString(), ["before"] = funded,
                ["after"] = unit.Descriptor.Resources.GetResourceAmount(pool), ["saves"] = Saves(target, refusedSeq) };
            if (funded < 2 || attempt.Result.ToString() == "Success" ||
                (int)row["refusedCommand"]["after"] != funded || Saves(target, refusedSeq).Count != 0)
                problems.Add("The funded donor checker refused availability but allowed a Turn command or debit.");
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
            float distance = Vector3.Distance(target.Position, unit.Position);
            row["distanceMeters"] = distance;
            if (distance <= 5.Feet().Meters || distance >= 30.Feet().Meters)
            {
                problems.Add("The fixture target was outside its required donor/Turn distance band.");
                yield break;
            }
            int sequence = Seq;
            int dc = 10 + 2 / 2 + unit.Stats.Charisma.Bonus;
            int undeadDamage = target.Descriptor.Damage, livingDamage = living.Descriptor.Damage;
            turnSource = direct.AssetGuid;
            var command = new UnitUseAbility(turn, new TargetWrapper(unit));
            unit.Commands.Run(command);
            foreach (object step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
            row["command"] = command.Result.ToString();
            row["poolAfter"] = unit.Descriptor.Resources.GetResourceAmount(pool);
            row["saves"] = Saves(target, sequence);
            row["livingSaves"] = Saves(living, sequence);
            row["unchangedHp"] = undeadDamage == target.Descriptor.Damage && livingDamage == living.Descriptor.Damage;
            if ((int)row["poolAfter"] != 0 || command.Result.ToString() != "Success")
                problems.Add("The registered Turn route did not cast and debit its own pool.");
            if (Saves(living, sequence).Count != 0 || !(bool)row["unchangedHp"])
                problems.Add("Turn reapplied a donor effect or affected the living control.");
            Judge("unfamiliar-provider", target, true, sequence, dc);
        }
    }
}
