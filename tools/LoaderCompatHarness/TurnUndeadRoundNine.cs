using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Enums;
using Kingmaker.Localization;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.FactLogic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal static partial class TurnChannelFixture
    {
        internal const string SpiritDonor = "d2d8193d87fa4e5a830516d9c009347a";
        internal const string SpiritSource = "43472cbc1d424597afa8f8e254f4c35c";
        internal const string MovedSpirit = "4f562119ce694954861856fd837ef101";
        internal const string TwoWrappersGrant = "4f562119ce694954861856fd837ef102";
        internal const string ScopedWrapper = "4f562119ce694954861856fd837ef103";
        internal const string ArchivedStockWrapper = "4f562119ce694954861856fd837ef104";
        internal const string LaterStockGrant = "4f562119ce694954861856fd837ef105";
        internal const string AnyFactA = "4f562119ce694954861856fd837ef106";
        internal const string AnyFactB = "4f562119ce694954861856fd837ef107";
        internal const string CoreBaseDescription = "KMG.TurnUndead.Cleric.Description";
        internal const string CoreBaseName = "KMG.TurnUndead.Cleric.Name";
        internal const string CoreForeignText = "Turn harness foreign base description";
        private static string roundNineMode;
        internal static BlueprintAbility SavedDirectOccupant;
        internal static BlueprintFeature GhostRequirement;
        private static Dictionary<string, string> oldCurrent, oldFast;
        private static string oldCurrentText, oldFastText;
        private static bool oldCurrentPresent, oldFastPresent;

        private static void InstallRoundNine(LibraryScriptableObject __instance)
        {
            if (__instance.BlueprintsByAssetId.ContainsKey(ReviewPermission)) return;
            var permission = Add(__instance, ScriptableObject.CreateInstance<BlueprintFeature>(), ReviewPermission);
            var cleric = (BlueprintFeature)__instance.BlueprintsByAssetId[ClericSource];
            var harm = (BlueprintAbility)__instance.BlueprintsByAssetId[ClericHarm];
            var heal = (BlueprintAbility)__instance.BlueprintsByAssetId[ClericHeal];
            var pool = heal.GetComponent<AbilityResourceLogic>().RequiredResource;
            if (roundNineMode == "provider-v9-moved-spirit")
            {
                var feature = (BlueprintFeature)__instance.BlueprintsByAssetId[SpiritSource];
                var donor = (BlueprintAbility)__instance.BlueprintsByAssetId[SpiritDonor];
                RemoveGrant(feature, donor, donor.Parent);
                GrantFixturePool(AddGrant(__instance, MovedSpirit, feature, donor.Parent),
                    donor.GetComponent<AbilityResourceLogic>().RequiredResource);
            }
            else if (roundNineMode == "provider-v9-scoped-wrappers")
            {
                var donor = (BlueprintAbility)__instance.BlueprintsByAssetId[OracleHeal];
                var alternate = CloneWrapper(__instance, donor.Parent, donor, ScopedWrapper);
                var source = AddGrant(__instance, TwoWrappersGrant, cleric, donor.Parent, alternate);
                GrantFixturePool(source, donor.GetComponent<AbilityResourceLogic>().RequiredResource);
                var entry = FindCotwEntry(CotwRegistry(), donor, "PositiveHeal");
                AppendRegistryEntry(entry, donor, donor.Parent, source);
                AppendRegistryEntry(entry, donor, alternate, source, permission);
            }
            else if (roundNineMode.Contains("shared-stock"))
            {
                var shared = harm.Parent;
                var oldHealWrapper = heal.Parent;
                var variants = shared.GetComponent<AbilityVariants>();
                variants.Variants = variants.Variants.Concat(new[] { heal }).Distinct().ToArray();
                heal.Parent = shared;
                RemoveGrant(cleric, oldHealWrapper, harm, heal);
                EntryField(FindCotwEntry(CotwRegistry(), heal, "PositiveHeal"), "base_ability")
                    .SetValue(FindCotwEntry(CotwRegistry(), heal, "PositiveHeal"), shared);
                RegisterProvider(GrantStockWitness(ClericHealAlias, shared), heal);
                if (roundNineMode == "provider-v9-shared-stock-released-read" ||
                    roundNineMode == "provider-v9-shared-stock-legacy-write")
                    harm.ComponentsArray = harm.ComponentsArray.Where(value => !(value is AbilityResourceLogic)).ToArray();
            }
            else if (roundNineMode.Contains("later-wrapper"))
            {
                var primary = harm.Parent;
                var previous = CloneWrapper(__instance, primary, harm, ArchivedStockWrapper);
                var secondary = GrantStockWitness(SecondaryStockWrapperGrant, previous);
                var entry = FindCotwEntry(CotwRegistry(), harm, "PositiveHarm");
                EntryField(entry, "parent_feature").SetValue(entry, secondary);
                EntryField(entry, "base_ability").SetValue(entry, previous);
                RemoveGrant(cleric, primary, harm);
                if (roundNineMode.EndsWith("-read", StringComparison.Ordinal))
                    RegisterProvider(GrantStockWitness(LaterStockGrant, primary), harm);
            }
            else if (roundNineMode == "provider-v9-collision-legacy-direct-read")
            {
                RegisterProvider(GrantStockWitness(ClericHealAlias, heal), heal);
                SavedDirectOccupant = Add(__instance, UnityEngine.Object.Instantiate(harm), "8ec33a2aab964efc8b02448c2a3257c0");
            }
            else if (roundNineMode.Contains("unlisted"))
            {
                InstallUnlistedPair(__instance, includeHarm: roundNineMode != "provider-v9-unlisted-solo-write");
                if (roundNineMode == "provider-v9-unlisted-payment-read" || roundNineMode == "provider-v9-unlisted-required-copy-read")
                    InstallUnlistedBoundary(__instance, roundNineMode.EndsWith("required-copy-read", StringComparison.Ordinal));
            }
            else if (roundNineMode == "provider-v9-live-text")
            {
                oldCurrent = LocalizationManager.CurrentPack.Strings;
                oldFast = LocalizationManager.CurrentPackFast.Strings;
                if (ReferenceEquals(oldCurrent, oldFast)) throw new InvalidOperationException("The fixture needs distinct localization packs.");
                oldCurrentPresent = oldCurrent.TryGetValue(CoreBaseDescription, out oldCurrentText);
                oldFastPresent = oldFast.TryGetValue(CoreBaseDescription, out oldFastText);
                if (oldCurrent.ContainsKey(CoreBaseName) || oldFast.ContainsKey(CoreBaseName))
                    throw new InvalidOperationException("The fixture must install its description before Turn publication.");
                oldCurrent.Remove(CoreBaseDescription);
                oldFast[CoreBaseDescription] = CoreForeignText;
            }

            BlueprintFeature GrantStockWitness(string identity, BlueprintAbility ability)
            {
                var source = AddGrant(__instance, identity, cleric, ability);
                if (ability.GetComponent<AbilityResourceLogic>() == null) GrantFixturePool(source, pool);
                return source;
            }
        }

        private static void RemoveGrant(BlueprintFeature source, params BlueprintAbility[] removed)
        {
            foreach (var grant in source.GetComponents<AddFacts>())
                grant.Facts = grant.Facts.Where(fact => !removed.Any(value => value == fact)).ToArray();
        }

        private static BlueprintAbility CloneWrapper(LibraryScriptableObject library, BlueprintAbility template,
            BlueprintAbility donor, string id)
        {
            var wrapper = Add(library, UnityEngine.Object.Instantiate(template), id);
            var variants = ScriptableObject.CreateInstance<AbilityVariants>();
            variants.name = "$ScopedChannelVariants";
            variants.Variants = new[] { donor };
            wrapper.ComponentsArray = new BlueprintComponent[] { variants };
            return wrapper;
        }

        private static void AppendRegistryEntry(object original, BlueprintAbility donor, BlueprintAbility wrapper,
            BlueprintFeature source, params BlueprintUnitFact[] required)
        {
            var copy = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(original, null);
            EntryField(copy, "ability").SetValue(copy, donor);
            EntryField(copy, "base_ability").SetValue(copy, wrapper);
            EntryField(copy, "parent_feature").SetValue(copy, source);
            EntryField(copy, "required_facts").SetValue(copy, required);
            CotwRegistry().Add(copy);
        }

        private static void InstallUnlistedBoundary(LibraryScriptableObject library, bool invalidRequired)
        {
            var first = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), AnyFactA);
            var second = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), AnyFactB);
            var harm = (BlueprintAbility)library.BlueprintsByAssetId[UnlistedPairHarm];
            var heal = (BlueprintAbility)library.BlueprintsByAssetId[UnlistedPairHeal];
            var source = (BlueprintFeature)library.BlueprintsByAssetId[UnlistedPairSource];
            foreach (var donor in new[] { harm, heal })
            {
                var alternatives = ScriptableObject.CreateInstance<AbilityCasterHasFacts>();
                alternatives.name = "$FixtureAnyNativeAlternative";
                alternatives.Facts = donor == harm ? new BlueprintUnitFact[] { first, second } : new BlueprintUnitFact[] { second, first };
                alternatives.NeedsAll = false;
                donor.ComponentsArray = donor.ComponentsArray.Concat(new BlueprintComponent[] { alternatives }).ToArray();
                if (invalidRequired)
                {
                    var entry = FindCotwEntry(CotwRegistry(), donor, donor == harm ? "PositiveHarm" : "PositiveHeal");
                    EntryField(entry, "required_facts").SetValue(entry, new BlueprintUnitFact[] { first });
                }
            }
            var extra = Add(library, UnityEngine.Object.Instantiate(harm), UnlistedIndependent);
            extra.Parent = null;
            var grant = ScriptableObject.CreateInstance<AddFacts>();
            grant.name = "$FixtureExtraSameSourceGrant";
            grant.Facts = new BlueprintUnitFact[] { extra };
            source.ComponentsArray = source.ComponentsArray.Concat(new BlueprintComponent[] { grant }).ToArray();
            var baseEntry = FindCotwEntry(CotwRegistry(), harm, "PositiveHarm");
            if (invalidRequired)
            {
                GhostRequirement = UnityEngine.Object.Instantiate(first);
                AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(GhostRequirement, first.AssetGuid);
                AppendRegistryEntry(baseEntry, extra, extra, source, GhostRequirement);
                return;
            }
            var permission = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), "a7e9503d633a4299a55bbc2f7939f00d");
            var standard = extra.GetComponent<AbilityResourceLogic>();
            var gated = ScriptableObject.CreateInstance<FixtureChannelPaymentGate>();
            gated.name = "$FixturePaymentPermission";
            gated.Permission = permission;
            gated.RequiredResource = standard.RequiredResource;
            gated.IsSpendResource = standard.IsSpendResource;
            gated.Amount = standard.Amount;
            extra.ComponentsArray = extra.ComponentsArray.Select(value => value == standard ? gated : value).ToArray();
            AppendRegistryEntry(baseEntry, extra, extra, source);
        }

        internal static bool OriginalTextConflictPresent() => ReferenceEquals(oldCurrent, LocalizationManager.CurrentPack.Strings) &&
            ReferenceEquals(oldFast, LocalizationManager.CurrentPackFast.Strings) && !oldCurrent.ContainsKey(CoreBaseDescription) &&
            !oldCurrent.ContainsKey(CoreBaseName) && !oldFast.ContainsKey(CoreBaseName) &&
            oldFast.TryGetValue(CoreBaseDescription, out string value) && value == CoreForeignText;

        internal static bool RestoreOriginalTextFixture()
        {
            if (!OriginalTextConflictPresent()) return false;
            if (!oldCurrentPresent) oldCurrent.Remove(CoreBaseDescription);
            else oldCurrent[CoreBaseDescription] = oldCurrentText;
            if (!oldFastPresent) oldFast.Remove(CoreBaseDescription);
            else oldFast[CoreBaseDescription] = oldFastText;
            return oldCurrent.TryGetValue(CoreBaseDescription, out string current) == oldCurrentPresent && current == oldCurrentText &&
                oldFast.TryGetValue(CoreBaseDescription, out string fast) == oldFastPresent && fast == oldFastText;
        }
    }

    internal sealed class FixtureChannelPaymentGate : AbilityResourceLogic
    {
        internal BlueprintFeature Permission;
        public override bool IsAvailableFor(AbilityData ability) => ability.Caster.HasFact(Permission) && base.IsAvailableFor(ability);
    }

    internal sealed partial class TurnUndeadProbe
    {
        private IEnumerable<object> RoundNineProvider()
        {
            switch (mode)
            {
                case "provider-v9-moved-spirit": return ObserveMovedSpirit();
                case "provider-v9-scoped-wrappers": return ObserveWrapperOwnership(sameSource: true);
                case "provider-v9-live-text": return ObserveActualCollisionPublication();
                case "provider-v9-private-edges": return CotwRegistrationBoundary();
                case "provider-v9-fatal-text": return ObserveFatalTextControl();
                default: return RoundEightProvider();
            }
        }

        private IEnumerable<object> ObserveFatalTextControl()
        {
            var cases = new JObject();
            result["registrationBoundaryStop"] = cases;
            foreach (var step in CotwRegistrationNegativeControls(cases, new[] { "coreTextCollision" }, false)) yield return step;
        }

        private IEnumerable<object> ObserveMovedSpirit()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var cotw = AppDomain.CurrentDomain.GetAssemblies().Single(asm => asm.GetName().Name == "CallOfTheWild");
            var shaman = (BlueprintCharacterClass)cotw.GetType("CallOfTheWild.Shaman", true).GetField("shaman_class", Any).GetValue(null);
            var owner = FinalCaster("GenuineMovedSpiritWarden", Alignment.TrueNeutral);
            var donor = Blueprint<BlueprintAbility>(TurnChannelFixture.SpiritDonor);
            var pool = donor.GetComponent<AbilityResourceLogic>().RequiredResource;
            var original = Blueprint<BlueprintFeature>(TurnChannelFixture.SpiritSource);
            var live = Blueprint<BlueprintFeature>(TurnChannelFixture.MovedSpirit);
            Level(owner, shaman, 2);
            owner.Stats.Wisdom.BaseValue = 18;
            owner.Stats.Charisma.BaseValue = 18;
            owner.Descriptor.AddFact(original);
            var row = new JObject { ["parentOnly"] = SelectOracleTurn(owner, shaman, false, original, donor.Parent) };
            result["movedSpirit"] = row;
            var fact = owner.Descriptor.AddFact(live);
            row["secondary"] = SelectOracleTurn(owner, shaman, true, live, donor.Parent);
            var child = RouteAction(donor.AssetGuid, "Child");
            var action = AcquiredDonor(owner, child);
            owner.Descriptor.Resources.Restore(pool);
            if ((bool)row["parentOnly"]["selectable"] || (bool)row["parentOnly"]["abilityInPreview"] ||
                !(bool)row["secondary"]["selected"] || action?.IsAvailableForCast != true)
            {
                problems.Add("The Spirit Warden route did not follow the actual secondary grant.");
                yield break;
            }
            var native = AcquiredDonor(owner, donor);
            var target = SpawnNative(Skeleton, "MovedSpiritWardenTarget", NearCaster(owner, 3f, 0f));
            yield return null;
            foreach (var step in CastAndRecordDc(owner, action, target, EffectiveChannelDc(native), pool, row, "cast", 1))
                yield return step;
            owner.Descriptor.RemoveFact(fact);
            row["lost"] = !action.IsAvailableForCast;
            if (!(bool)row["lost"]) problems.Add("The old Spirit Warden Turn still cast after losing its actual grant.");
        }

        private IEnumerable<object> ObserveActualCollisionPublication()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var cos = AppDomain.CurrentDomain.GetAssemblies().Single(asm => asm.GetName().Name == "CallOfTheWild");
            var oracle = (BlueprintCharacterClass)cos.GetType("CallOfTheWild.Oracle", true).GetField("oracle_class", Any).GetValue(null);
            var witness = FinalCaster("CollisionPublishedOracle", Alignment.TrueNeutral);
            Level(witness, oracle, 2);
            witness.Stats.Charisma.BaseValue = 18;
            witness.Descriptor.AddFact(Blueprint<BlueprintFeature>(OracleRevelation));
            var pool = Blueprint<BlueprintAbilityResource>(OraclePool);
            witness.Descriptor.Resources.Restore(pool);
            var row = new JObject { ["collisionBeforePicker"] = TurnChannelFixture.OriginalTextConflictPresent(),
                ["feat"] = Feat.AssetGuid, ["fallbackDescription"] = Direct("Cleric").Description,
                ["poolBeforePicker"] = witness.Descriptor.Resources.GetResourceAmount(pool) };
            result["liveTextPublication"] = row;
            try
            {
                row["generalFeatSelection"] = SelectOracleTurn(witness, oracle, true);
                var action = AcquiredDonor(witness, RouteAction(OracleHarm, "Child"));
                row["oracleAvailable"] = action?.IsAvailableForCast;
                row["collisionAfterPicker"] = TurnChannelFixture.OriginalTextConflictPresent();
                if (!(bool)row["collisionBeforePicker"] || !(bool)row["collisionAfterPicker"] ||
                    !(bool)row["generalFeatSelection"]["selected"] || (bool?)row["oracleAvailable"] != true ||
                    !((string)row["fallbackDescription"]).Contains("1 use of channel positive energy"))
                    problems.Add("The actual collision-bearing feat was not offered or did not retain truthful text and the funded Oracle.");
            }
            finally
            {
                row["fixtureTextRestored"] = TurnChannelFixture.RestoreOriginalTextFixture();
                if (!(bool)row["fixtureTextRestored"]) ObserveRestorationFailure("The live localization fixture could not restore its exact seeded key.");
            }
            yield break;
        }
    }
}
