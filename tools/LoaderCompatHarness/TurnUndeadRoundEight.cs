using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Enums;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal static partial class TurnChannelFixture
    {
        private static string roundEightMode;
        internal const string ReviewPermission = "a7e9503d633a4299a55bbc2f7939f001";
        internal const string UnrestrictedWrapperGrant = "a7e9503d633a4299a55bbc2f7939f002";
        internal const string RestrictedWrapperGrant = "a7e9503d633a4299a55bbc2f7939f003";
        internal const string SecondaryStockWrapperGrant = "a7e9503d633a4299a55bbc2f7939f004";
        internal const string UnlistedPairSource = "a7e9503d633a4299a55bbc2f7939f005";
        internal const string UnlistedPairPool = "a7e9503d633a4299a55bbc2f7939f006";
        internal const string UnlistedPairHarm = "a7e9503d633a4299a55bbc2f7939f007";
        internal const string UnlistedPairHeal = "a7e9503d633a4299a55bbc2f7939f008";
        internal const string UnlistedHarmWrapper = "a7e9503d633a4299a55bbc2f7939f009";
        internal const string UnlistedHealWrapper = "a7e9503d633a4299a55bbc2f7939f00a";
        internal const string UnlistedIndependent = "a7e9503d633a4299a55bbc2f7939f00b";
        internal const string UnregisteredWrapperGrant = "a7e9503d633a4299a55bbc2f7939f00c";

        private static void InstallRoundEight(LibraryScriptableObject __instance)
        {
            if (__instance.BlueprintsByAssetId.ContainsKey(ReviewPermission)) return;
            var permission = Add(__instance, ScriptableObject.CreateInstance<BlueprintFeature>(), ReviewPermission);
            var clerk = (BlueprintFeature)__instance.BlueprintsByAssetId[ClericSource];
            var harm = (BlueprintAbility)__instance.BlueprintsByAssetId[ClericHarm];
            var heal = (BlueprintAbility)__instance.BlueprintsByAssetId[ClericHeal];
            var stockPool = heal.GetComponent<AbilityResourceLogic>().RequiredResource;
            switch (roundEightMode)
            {
                case "provider-v8-wrapper-ownership":
                    var oracleHeal = (BlueprintAbility)__instance.BlueprintsByAssetId[OracleHeal];
                    var oraclePool = oracleHeal.GetComponent<AbilityResourceLogic>().RequiredResource;
                    var unrestricted = AddGrant(__instance, UnrestrictedWrapperGrant, clerk, oracleHeal.Parent);
                    var restricted = AddGrant(__instance, RestrictedWrapperGrant, clerk, oracleHeal.Parent);
                    GrantFixturePool(unrestricted, oraclePool);
                    GrantFixturePool(restricted, oraclePool);
                    RegisterProvider(unrestricted, oracleHeal);
                    RegisterProviderWithRequirements(restricted, oracleHeal, permission);
                    return;

                case "provider-v8-stock-affordable":
                    heal.GetComponent<AbilityResourceLogic>().Amount = 2;
                    RegisterProvider(clerk, heal);
                    var gated = AddGrant(__instance, ClericHealAlias, clerk, heal);
                    RegisterProviderWithRequirements(gated, heal, permission);
                    return;

                case "provider-v8-heal-direct-write":
                case "provider-v8-heal-direct-read":
                case "provider-v8-legacy-direct-write":
                case "provider-v8-legacy-direct-read":
                case "provider-v8-pool-clone-read":
                case "provider-v8-heal-child-write":
                case "provider-v8-heal-child-read":
                    bool wrapped = roundEightMode.Contains("heal-child");
                    var healOwner = AddGrant(__instance, ClericHealAlias, clerk, wrapped ? heal.Parent : heal);
                    if (wrapped) GrantFixturePool(healOwner, stockPool);
                    RegisterProvider(healOwner, heal);
                    var harmOwner = AddGrant(__instance, ClericDirectGrant, clerk, harm);
                    if (roundEightMode == "provider-v8-heal-direct-read" || roundEightMode == "provider-v8-heal-child-write" ||
                        roundEightMode == "provider-v8-legacy-direct-write")
                        harm.ComponentsArray = harm.ComponentsArray.Where(value => !(value is AbilityResourceLogic)).ToArray();
                    if (roundEightMode == "provider-v8-pool-clone-read")
                    {
                        var ghost = UnityEngine.Object.Instantiate(stockPool);
                        AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(ghost, stockPool.AssetGuid);
                        harm.GetComponent<AbilityResourceLogic>().RequiredResource = ghost;
                        RegisterProvider(harmOwner, harm);
                    }
                    return;

                case "provider-v8-secondary-write":
                case "provider-v8-secondary-read":
                    var wrapper = harm.Parent;
                    var secondary = AddGrant(__instance, SecondaryStockWrapperGrant, clerk, wrapper);
                    GrantFixturePool(secondary, stockPool);
                    var registry = CotwRegistry();
                    var original = FindCotwEntry(registry, harm, "PositiveHarm");
                    EntryField(original, "parent_feature").SetValue(original, secondary);
                    foreach (var grant in clerk.GetComponents<AddFacts>())
                        grant.Facts = grant.Facts.Where(fact => fact != wrapper && fact != harm).ToArray();
                    if (roundEightMode == "provider-v8-secondary-read")
                    {
                        var direct = ScriptableObject.CreateInstance<AddFacts>();
                        direct.name = "$EarlierDirectOnlyStockGrant";
                        direct.Facts = new BlueprintUnitFact[] { harm };
                        clerk.ComponentsArray = clerk.ComponentsArray.Concat(new BlueprintComponent[] { direct }).ToArray();
                        RegisterProvider(clerk, harm);
                    }
                    return;

                case "provider-v8-unlisted-write":
                case "provider-v8-unlisted-read":
                    InstallUnlistedPair(__instance);
                    return;
            }
        }

        private static void AddUnregisteredWrapper(LibraryScriptableObject library, BlueprintAbility real,
            BlueprintFeature template, BlueprintAbility donor, BlueprintUnitFact[] permissions)
        {
            var ghost = UnityEngine.Object.Instantiate(real);
            AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(ghost, real.AssetGuid);
            var source = AddGrant(library, UnregisteredWrapperGrant, template, ghost);
            RegisterProviderWithRequirements(source, donor, permissions);
        }

        private static void InstallUnlistedPair(LibraryScriptableObject library, bool includeHarm = true, bool healFirst = false)
        {
            var oracle = (BlueprintFeature)library.BlueprintsByAssetId["98382c1e21e1444b9c5274f86a5d0ad4"];
            var registry = CotwRegistry();
            var templateHarm = (BlueprintAbility)library.BlueprintsByAssetId["0013d37dd8b247b496cfe4c5853e4cf6"];
            var templateHeal = (BlueprintAbility)library.BlueprintsByAssetId[OracleHeal];
            var pool = Add(library, UnityEngine.Object.Instantiate(templateHarm.GetComponent<AbilityResourceLogic>().RequiredResource), UnlistedPairPool);

            BlueprintAbility CreateDonor(BlueprintAbility template, string donorId, string wrapperId)
            {
                var ability = Add(library, UnityEngine.Object.Instantiate(template), donorId);
                var originalPayment = template.GetComponent<AbilityResourceLogic>();
                var payment = UnityEngine.Object.Instantiate(originalPayment);
                payment.RequiredResource = pool;
                ability.ComponentsArray = template.ComponentsArray.Select(value => value == originalPayment ? payment : value).ToArray();
                var wrapper = Add(library, UnityEngine.Object.Instantiate(template.Parent), wrapperId);
                var variants = ScriptableObject.CreateInstance<AbilityVariants>();
                variants.name = "$FixtureUnlistedVariants";
                variants.Variants = new[] { ability };
                wrapper.ComponentsArray = new BlueprintComponent[] { variants };
                ability.Parent = wrapper;
                return ability;
            }

            var harm = CreateDonor(templateHarm, healFirst ? ApiPairHarm : UnlistedPairHarm, UnlistedHarmWrapper);
            var heal = CreateDonor(templateHeal, healFirst ? ApiPairHeal : UnlistedPairHeal, UnlistedHealWrapper);
            var source = includeHarm ? AddGrant(library, UnlistedPairSource, oracle, harm.Parent, heal.Parent) :
                AddGrant(library, UnlistedPairSource, oracle, heal.Parent);
            GrantFixturePool(source, pool);
            if (includeHarm) AddEntry(templateHarm, harm, "PositiveHarm");
            AddEntry(templateHeal, heal, "PositiveHeal");
            if (roundEightMode == "provider-v8-unlisted-read")
                AddIndependentRegistryDonor(library, UnlistedPairHarm, UnlistedPairSource, UnlistedIndependent,
                    "a7e9503d633a4299a55bbc2f7939f00d");

            void AddEntry(BlueprintAbility template, BlueprintAbility ability, string role)
            {
                var original = FindCotwEntry(registry, template, role);
                var entry = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(original, null);
                EntryField(entry, "ability").SetValue(entry, ability);
                EntryField(entry, "base_ability").SetValue(entry, ability.Parent);
                EntryField(entry, "parent_feature").SetValue(entry, source);
                EntryField(entry, "required_facts").SetValue(entry, Array.Empty<BlueprintUnitFact>());
                registry.Add(entry);
            }
        }

        private static IList CotwRegistry()
        {
            var engine = AppDomain.CurrentDomain.GetAssemblies().Single(value => value.GetName().Name == "CallOfTheWild")
                .GetType("CallOfTheWild.ChannelEnergyEngine", true);
            return (IList)AccessTools.Field(engine, "channel_entires").GetValue(null);
        }

        private static object FindCotwEntry(IList registry, BlueprintAbility donor, string role) =>
            registry.Cast<object>().Single(entry => ReferenceEquals(EntryField(entry, "ability").GetValue(entry), donor) &&
                EntryField(entry, "channel_type").GetValue(entry).ToString() == role);

        private static FieldInfo EntryField(object entry, string name) => AccessTools.Field(entry.GetType(), name);

        private static void RegisterProviderWithRequirements(BlueprintFeature feature, BlueprintAbility ability,
            params BlueprintUnitFact[] facts) => ProductProbes.Entry().Assembly
                .GetType("KingmakerGunslinger.TurnUndead.TurnUndeadChannelProviders", true)
                .GetMethod("Register", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { feature, ability, facts });

        private static void GrantFixturePool(BlueprintFeature feature, BlueprintAbilityResource pool)
        {
            var resource = ScriptableObject.CreateInstance<AddAbilityResources>();
            resource.name = "$FixtureOwnedChannelPool";
            resource.Resource = pool;
            resource.RestoreAmount = true;
            feature.ComponentsArray = feature.ComponentsArray.Concat(new BlueprintComponent[] { resource }).ToArray();
        }
    }

    internal sealed partial class TurnUndeadProbe
    {
        private const string StockClericChild = "f912eecd256d4fec847a3176e46fb1ca";
        private const string OriginalExternalChild = "ecc8ea43e3ae9dadf6707604e41d9cd0";

        private IEnumerable<object> RoundEightProvider()
        {
            if (mode == "provider-v22-unlisted-api-secondary-direct-heal-prepare") return PrepareArchivedHealSave();
            if (mode == "provider-v8-base-text") return CotwRegistrationBoundary();
            if (mode == "provider-v8-wrapper-ownership") return ObserveWrapperOwnership();
            if (mode.EndsWith("-write", StringComparison.Ordinal)) return WriteRoundEightPin();
            return ReadRoundEightPin();
        }

        private IEnumerable<object> PrepareArchivedHealSave()
        {
            Game game = Game.Instance;
            bool paused = game.IsPaused;
            try
            {
                foreach (var step in ReadRoundEightPin()) yield return step;
            }
            finally { game.IsPaused = paused; }
            for (int frame = 0; frame < 30 && game.IsPaused != paused; frame++) yield return null;
            if (result["roundEightRead"] is JObject row)
                row["pauseRestored"] = game.IsPaused == paused;
        }

        private string DeriveWitnessForm(BlueprintAbility donorKey, BlueprintAbilityResource pool, BlueprintAbility wrapper)
        {
            // This is the documented earlier save format, independent of the current route registry.
            string input = Feat.AssetGuid + "/KMG.Feats.TurnUndead.Feat.Derived.PositiveChannel." +
                donorKey.AssetGuid + "." + pool.AssetGuid + (wrapper == null ? ".Ability" : "." + wrapper.AssetGuid + ".MenuChild");
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(input)), 0, 16).Replace("-", "").ToLowerInvariant();
        }

        private (string Label, string Feature, string Donor, BlueprintAbilityResource Pool, string Identity, BlueprintAbility Parent)
            RoundEightPinContract()
        {
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.ClericHeal);
            var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.ClericHarm);
            var pool = heal.GetComponent<AbilityResourceLogic>().RequiredResource;
            bool extraUnparented = mode == "provider-v16-extra-second-heal-wrapper-read" ||
                mode.StartsWith("provider-v15-extra-unparented-replacement-", StringComparison.Ordinal);
            bool extraReplacement = extraUnparented || mode.StartsWith("provider-v14-extra-replacement-", StringComparison.Ordinal);
            if (extraReplacement || mode.StartsWith("provider-v11-extra-", StringComparison.Ordinal) ||
                mode == "provider-v12-extra-read" || mode == "provider-v13-extra-read")
            {
                var extraPool = Blueprint<BlueprintAbilityResource>(CotwPaladinExtraResource);
                string label = extraUnparented ? "kmgturnextraunparented" : extraReplacement ? "kmgturnextrareplacement" : "kmgturnextraheal";
                return (label, TurnChannelFixture.PaladinSource,
                    mode.EndsWith("-write", StringComparison.Ordinal) ? CotwPaladinExtraHarm : TurnChannelFixture.PaladinExtraHeal,
                    extraPool, "6e07413d323c48dc83e3e376658ba1f7",
                    Blueprint<BlueprintAbility>(extraReplacement ? TurnChannelFixture.ExtraReplacementWrapper : TurnChannelFixture.ExtraPairWrapper));
            }
            if (mode.Contains("unlisted-api"))
            {
                var apiHarm = Blueprint<BlueprintAbility>(TurnChannelFixture.ApiPairHarm);
                var apiPool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.UnlistedPairPool);
                return ("kmgturnexplicitpair", TurnChannelFixture.UnlistedPairSource, apiHarm.AssetGuid,
                    apiPool, DeriveWitnessForm(apiHarm, apiPool, apiHarm.Parent), apiHarm.Parent);
            }
            if (mode.Contains("promoted-wrapper"))
            {
                var wrapper = Blueprint<BlueprintAbility>(TurnChannelFixture.ArchivedStockWrapper);
                return ("kmgturnpromotedwrapper", TurnChannelFixture.SecondaryStockWrapperGrant, harm.AssetGuid,
                    pool, DeriveWitnessForm(harm, pool, wrapper), wrapper);
            }
            if (mode.Contains("unplaced-pin"))
                return ("kmgturnunplacedcleric", TurnChannelFixture.ClericSource, harm.AssetGuid,
                    pool, StockClericChild, Blueprint<BlueprintAbility>("7168998a2f8342c088c5bf41263d4e60"));
            if (mode.Contains("catalogued-heal"))
            {
                var shamanHeal = Blueprint<BlueprintAbility>(TurnChannelFixture.CataloguedShamanHeal);
                var shamanPool = shamanHeal.GetComponent<AbilityResourceLogic>().RequiredResource;
                return ("kmgturncataloguedheal", ShamanPairFeature, shamanHeal.AssetGuid, shamanPool,
                    DeriveWitnessForm(shamanHeal, shamanPool, shamanHeal.Parent), shamanHeal.Parent);
            }
            if (mode.Contains("shared-stock"))
                return (mode.Contains("released") ? "kmgturnsharedreleased" : "kmgturnsharedlegacy",
                    TurnChannelFixture.ClericHealAlias, heal.AssetGuid, pool,
                    mode.Contains("released") ? StockClericChild : DeriveWitnessForm(heal, pool, heal.Parent), heal.Parent);
            if (mode.Contains("later-wrapper"))
                return ("kmgturnfirstsecondary", TurnChannelFixture.SecondaryStockWrapperGrant, harm.AssetGuid,
                    pool, StockClericChild, Blueprint<BlueprintAbility>(TurnChannelFixture.ArchivedStockWrapper));
            if (mode.Contains("secondary"))
                return ("kmgturnsecondaryreleased", TurnChannelFixture.SecondaryStockWrapperGrant, harm.AssetGuid,
                    pool, StockClericChild, harm.Parent);
            if (mode.Contains("heal-child"))
                return ("kmgturnlegacyhealchild", TurnChannelFixture.ClericHealAlias, heal.AssetGuid,
                    pool, DeriveWitnessForm(heal, pool, heal.Parent), heal.Parent);
            if (mode.Contains("legacy-direct"))
                return ("kmgturnlegacyhealdirect", TurnChannelFixture.ClericHealAlias, heal.AssetGuid,
                    pool, DeriveWitnessForm(heal, pool, null), null);
            if (mode.Contains("unlisted") || mode == "provider-v10-moved-pair-read")
            {
                bool solo = mode.Contains("unlisted-solo");
                var key = Blueprint<BlueprintAbility>(solo ? TurnChannelFixture.UnlistedPairHeal : TurnChannelFixture.UnlistedPairHarm);
                var wrapper = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedHealWrapper);
                var ownPool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.UnlistedPairPool);
                string label = mode == "provider-v24-unlisted-direct-only-write" ? "kmgturnunlisteddirectonly" :
                    solo ? "kmgturnsolounlisted" : "kmgturnunlistedheal";
                return (label, TurnChannelFixture.UnlistedPairSource,
                    TurnChannelFixture.UnlistedPairHeal, ownPool, DeriveWitnessForm(key, ownPool, wrapper), wrapper);
            }
            if (mode == "provider-v8-wrapper-clone")
                return (AliasSaveLabel, TurnChannelFixture.ValidFeature, TurnChannelFixture.Ability,
                    Blueprint<BlueprintAbilityResource>(TurnChannelFixture.Resource), OriginalExternalChild,
                    Blueprint<BlueprintAbility>(TurnChannelFixture.Wrapper));
            return ("kmgturnhealthyhealdirect", TurnChannelFixture.ClericHealAlias, heal.AssetGuid,
                pool, ClericSavedDirect, null);
        }

        private IEnumerable<object> WriteRoundEightPin()
        {
            var contract = RoundEightPinContract();
            var game = Game.Instance;
            bool paused = game.IsPaused;
            var hero = game.Player.MainCharacter.Value;
            var feature = Blueprint<BlueprintFeature>(contract.Feature);
            var row = new JObject { ["entryPaused"] = paused, ["nativeSaveAllowed"] = game.SaveManager.IsSaveAllowed() };
            result["roundEightWrite"] = row;
            if (!game.SaveManager.IsSaveAllowed() || game.Player.IsInCombat || !game.Player.Party.Contains(hero) ||
                !(hero.UISettings.GetSlot(TurnPinSlot, hero) is MechanicActionBarSlotEmpty) ||
                hero.Descriptor.HasFact(feature) || hero.Descriptor.HasFact(Feat))
            {
                problems.Add("The new Turn pin requires a writable disposable hero with an empty reserve slot.");
                yield break;
            }
            game.IsPaused = true;
            try
            {
                for (int frame = 0; frame < 30 && !game.IsPaused; frame++) yield return null;
                hero.Stats.Wisdom.BaseValue = 18;
                hero.Stats.Charisma.BaseValue = 18;
                var levelClass = mode.Contains("catalogued-heal")
                    ? (BlueprintCharacterClass)AppDomain.CurrentDomain.GetAssemblies().Single(value => value.GetName().Name == "CallOfTheWild")
                        .GetType("CallOfTheWild.Shaman", true).GetField("shaman_class", Any).GetValue(null)
                    : Blueprint<BlueprintCharacterClass>(mode.Contains("unlisted") ? "32c02466b2364c8a906e6e4761175099" : ClericClass);
                bool extra = mode == "provider-v11-extra-write" || mode == "provider-v14-extra-replacement-write" ||
                    mode == "provider-v15-extra-unparented-replacement-write";
                if (extra)
                {
                    hero.Descriptor.Alignment.Set(Alignment.LawfulGood);
                    levelClass = Blueprint<BlueprintCharacterClass>(ExpectedSources.Single(source => source.Kind == "Paladin").ClassGuid);
                }
                Level(hero, levelClass, 4);
                hero.Descriptor.AddFact(feature);
                if (mode == "provider-v11-unlisted-api-write")
                    hero.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.MovedUnlistedHarmSource));
                if (extra) hero.Descriptor.AddFact(NativePaladinExtraFeat());
                hero.Descriptor.AddFact(Feat);
                hero.Descriptor.Resources.Restore(contract.Pool);
                var blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(contract.Identity);
                var action = blueprint == null ? null : AcquiredDonor(hero, blueprint);
                int capacity = hero.Descriptor.Resources.GetResourceAmount(contract.Pool);
                row["capacity"] = capacity;
                if (mode == "provider-v10-promoted-wrapper-write")
                {
                    var visible = new JArray();
                    foreach (var step in ObserveTurnChoices(hero, contract.Pool, visible, reselect: true)) yield return step;
                    row["visible"] = visible;
                    if (visible.Count != 1 || (string)visible[0]["ability"] != contract.Identity)
                    {
                        problems.Add("The earlier wrapper did not display its actual derived Turn child.");
                        yield break;
                    }
                }
                row["recognized"] = blueprint?.AssetGuid;
                row["root"] = blueprint?.Parent?.AssetGuid;
                row["available"] = action?.IsAvailableForCast;
                bool directOnly = mode == "provider-v24-unlisted-direct-only-write";
                if (directOnly)
                {
                    var directDonor = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm);
                    blueprint = Blueprint<BlueprintAbility>(DeriveWitnessForm(directDonor, contract.Pool, null));
                    action = AcquiredDonor(hero, blueprint);
                    row["recognized"] = blueprint.AssetGuid;
                    row["root"] = blueprint.Parent?.AssetGuid;
                    row["available"] = action?.IsAvailableForCast;
                }
                int savedUses = extra ? 1 : 3;
                if (action?.IsAvailableForCast != true || blueprint.Parent != (directOnly ? null : contract.Parent) || capacity <= savedUses)
                {
                    problems.Add("The prior producer did not provide the requested usable pin and funded original pool.");
                    yield break;
                }
                hero.Descriptor.Resources.Spend(contract.Pool, capacity - savedUses);
                hero.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = hero, Ability = action }, TurnPinSlot);
                if (mode == "provider-v9-unlisted-solo-write" || mode == "provider-v10-catalogued-heal-write" || mode == "provider-v11-unlisted-api-write")
                {
                    var donor = Blueprint<BlueprintAbility>(contract.Donor);
                    string expected = DeriveWitnessForm(donor, contract.Pool, null);
                    var direct = AcquiredDonor(hero, Blueprint<BlueprintAbility>(expected));
                    if (!(hero.UISettings.GetSlot(TurnPinSlot + 1, hero) is MechanicActionBarSlotEmpty) ||
                        direct?.IsAvailableForCast != true)
                    {
                        problems.Add("The old heal-only direct form or its second reserved slot is unavailable.");
                        yield break;
                    }
                    hero.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = hero, Ability = direct }, TurnPinSlot + 1);
                    row["directPin"] = direct.Blueprint.AssetGuid;
                }
                hero.UISettings.SetDirty();
                if (directOnly)
                {
                    var slots = Member(hero.UISettings, "Slots") as MechanicActionBarSlot[];
                    row["originalHealChildNeverPinned"] = slots?.OfType<MechanicActionBarSlotAbility>().All(slot =>
                        slot.Ability?.Blueprint.AssetGuid != contract.Identity) == true;
                    if (!(bool)row["originalHealChildNeverPinned"])
                    {
                        problems.Add("The direct-only writer pinned a heal child.");
                        yield break;
                    }
                }
                if (extra)
                {
                    row["nativeVariantsBeforeSave"] = new JArray(contract.Parent.GetComponent<AbilityVariants>().Variants
                        .Where(variant => variant.AssetGuid == CotwPaladinExtraHarm || variant.AssetGuid == TurnChannelFixture.PaladinExtraHeal)
                        .Select(variant => variant.AssetGuid));
                    if (((JArray)row["nativeVariantsBeforeSave"]).Count != 2)
                        problems.Add("The older Extra pin lacked one of its original native variants.");
                    if (mode == "provider-v15-extra-unparented-replacement-write")
                        ObserveInactiveExtraParents(hero, contract.Parent, row);
                }
                row["pin"] = action.Blueprint.AssetGuid;
                row["pool"] = contract.Pool.AssetGuid;
                row["uses"] = hero.Descriptor.Resources.GetResourceAmount(contract.Pool);
                foreach (var step in WriteNamedTurnSave(contract.Label, row)) yield return step;
            }
            finally { game.IsPaused = paused; }
            for (int frame = 0; frame < 30 && game.IsPaused != paused; frame++) yield return null;
            row["pauseRestored"] = game.IsPaused == paused;
        }

        private IEnumerable<object> ReadRoundEightPin()
        {
            string layout = TurnChannelFixture.UnlistedLayout(mode);
            SilenceArea();
            Game.Instance.IsPaused = true;
            var contract = RoundEightPinContract();
            var hero = Game.Instance.Player.MainCharacter.Value;
            bool anyAlternatives = layout == "provider-v9-unlisted-payment-read" || layout == "provider-v9-unlisted-required-copy-read";
            if (anyAlternatives) hero.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.AnyFactA));
            var rawSlots = Member(hero.UISettings, "Slots") as MechanicActionBarSlot[];
            bool apiPair = layout.Contains("unlisted-api");
            var savedSlots = (layout == "provider-v9-unlisted-solo-read" || apiPair) && rawSlots?.Length > TurnPinSlot + 1
                ? new JArray(rawSlots.Skip(TurnPinSlot).Take(2).Select(slot =>
                {
                    var data = (slot as MechanicActionBarSlotAbility)?.Ability;
                    return new JObject { ["ability"] = data?.Blueprint?.AssetGuid,
                        ["fact"] = data?.Fact?.Blueprint?.AssetGuid, ["active"] = data?.Fact?.Active,
                        ["origin"] = data?.ConvertedFrom?.Blueprint?.AssetGuid };
                })) : null;
            var pin = hero.UISettings.GetSlot(TurnPinSlot, hero) as MechanicActionBarSlotAbility;
            var before = new JArray();
            var menus = new JArray();
            foreach (var step in ObserveTurnChoices(hero, contract.Pool, before, menus, reselect: true)) yield return step;
            var row = new JObject { ["pin"] = pin?.Ability?.Blueprint?.AssetGuid,
                ["parent"] = pin?.Ability?.Blueprint?.Parent?.AssetGuid, ["available"] = pin?.Ability?.IsAvailableForCast,
                ["variantOrigin"] = pin?.Ability?.ConvertedFrom?.Blueprint?.AssetGuid,
                ["pool"] = contract.Pool.AssetGuid, ["uses"] = hero.Descriptor.Resources.GetResourceAmount(contract.Pool),
                ["visible"] = before, ["menus"] = menus };
            if (savedSlots != null) row["slotsBeforeObservation"] = savedSlots;
            result["roundEightRead"] = row;
            if (mode == "provider-v27-unlisted-rejected-spender")
            {
                var rejected = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm).GetComponent<AbilityResourceLogic>();
                row["rejectedHarmSpends"] = rejected?.IsSpendResource;
                row["rejectedHarmPool"] = rejected?.RequiredResource?.AssetGuid;
                var thirdPayment = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedIndependent).GetComponent<AbilityResourceLogic>();
                row["thirdPaymentSpendsFixturePool"] = thirdPayment != null && thirdPayment != rejected &&
                    thirdPayment.IsSpendResource && thirdPayment.RequiredResource == contract.Pool;
                if (rejected == null || rejected.IsSpendResource || rejected.RequiredResource == null ||
                    rejected.RequiredResource == contract.Pool || !(bool)row["thirdPaymentSpendsFixturePool"])
                    problems.Add("The original harm alone did not keep a non-spending component naming a different pool.");
            }
            if (mode == "provider-v27-unlisted-spare-heal-root")
            {
                var spare = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(TurnChannelFixture.ScopedWrapper);
                row["spareHealRootRegistered"] = spare != null;
                row["spareHealRootLearned"] = spare != null && hero.Descriptor.Abilities.GetAbility(spare) != null;
                row["spareHealRootGranted"] = spare != null && Blueprint<BlueprintFeature>(TurnChannelFixture.UnlistedPairSource)
                    .GetComponents<AddFacts>().Any(grant => grant.Facts.Contains(spare));
                if (spare == null || (bool)row["spareHealRootLearned"] || (bool)row["spareHealRootGranted"])
                    problems.Add("The declared spare heal root was not a registered but ungranted wrapper.");
            }
            if (layout == "provider-v13-unlisted-api-harm-gate-read")
            {
                foreach (var step in ReadSharedPinAfterHarmGate(hero, pin?.Ability, contract.Pool, contract.Identity, contract.Parent, row))
                    yield return step;
                yield break;
            }
            if (layout == "provider-v21-unlisted-api-secondary-direct-heal-read" ||
                layout == "provider-v23-unlisted-api-secondary-direct-heal-rejected-read" ||
                layout.StartsWith("provider-v22-unlisted-api-secondary-direct-heal-", StringComparison.Ordinal))
            {
                foreach (var step in ReadSecondaryDirectHeal(hero, pin?.Ability, contract.Pool, contract.Parent, row))
                    yield return step;
                yield break;
            }
            if (layout == "provider-v23-unlisted-api-secondary-wrapped-heal-read")
            {
                foreach (var step in ReadSecondaryWrappedHeal(hero, pin?.Ability, contract.Pool, contract.Parent, row))
                    yield return step;
                yield break;
            }
            if (apiPair)
            {
                foreach (var step in ReadExplicitPairPins(hero, pin?.Ability, contract.Pool, contract.Identity, contract.Parent, row))
                    yield return step;
                yield break;
            }
            bool rejectedHarmSharedDirect = layout == "provider-v24-unlisted-rejected-harm-shared-direct-read";
            bool separateValidThird = rejectedHarmSharedDirect || layout == "provider-v23-unlisted-rejected-harm-valid-third-read" ||
                layout == "provider-v24-unlisted-rejected-harm-donor-named-heal-read";
            bool extraHarmDetached = layout == "provider-v13-extra-read";
            bool extraReplacement = layout == "provider-v14-extra-replacement-read";
            bool extraSecondHealWrapper = layout == "provider-v16-extra-second-heal-wrapper-read";
            bool extraUnparented = extraSecondHealWrapper || layout == "provider-v15-extra-unparented-replacement-read";
            bool extraHarmUnfunded = extraHarmDetached || extraReplacement || extraUnparented || layout == "provider-v12-extra-read";
            bool extraOnly = layout == "provider-v11-extra-read" || extraHarmUnfunded;
            bool unplaced = layout == "provider-v10-unplaced-pin-read";
            bool parentMatches = layout == "provider-v9-later-wrapper-read" || unplaced
                ? pin?.Ability?.ConvertedFrom?.Blueprint == contract.Parent : pin?.Ability?.Blueprint?.Parent == contract.Parent;
            if ((string)row["pin"] != contract.Identity || !parentMatches ||
                (bool?)row["available"] != true || (int)row["uses"] != (extraOnly ? 1 : 3) || before.Count != (separateValidThird ? 2 : 1) ||
                before.Any(choice => (bool?)choice["available"] != true))
            {
                problems.Add("The cold reader did not recover the exact pin, parent, uses and sole usable choice.");
                yield break;
            }

            if (layout == "provider-v11-unlisted-final-wrapper-read")
            {
                foreach (var step in ObserveUnlistedPermission(hero, pin.Ability, contract.Pool, row, wrapped: true)) yield return step;
                yield break;
            }

            bool publiclyMovedHarm = layout == "provider-v24-unlisted-moved-public-harm-with-third-read";
            bool movedHarmWithThird = publiclyMovedHarm || layout == "provider-v16-unlisted-moved-harm-with-third-read";
            bool reciprocal = layout == "provider-v20-unlisted-reciprocal-shared-direct-read";
            bool registryHarmRemoved = layout == "provider-v20-unlisted-registry-harm-removed-read";
            bool donorGatedThird = layout == "provider-v23-unlisted-co-granted-native-donor-gate-read";
            bool registryHarmWithWrappedThird = donorGatedThird ||
                layout == "provider-v20-unlisted-registry-harm-native-wrapper-third-read" ||
                layout == "provider-v22-unlisted-co-granted-registry-harm-and-third-read";
            bool casterOnlyHarm = layout == "provider-v22-unlisted-native-caster-only-shared-direct-read";
            bool solePairGates = layout == "provider-v22-unlisted-sole-pair-permissions-differ-read";
            bool hardHarmSharedDirect = casterOnlyHarm || layout == "provider-v21-unlisted-native-hard-gate-shared-direct-read";
            bool nativeHarmSharedDirect = hardHarmSharedDirect || layout == "provider-v19-unlisted-shared-direct-after-divergent-gates-read";
            bool dormantThird = layout == "provider-v14-unlisted-dormant-third-harm-gate-read";
            bool sharedDirect = reciprocal || nativeHarmSharedDirect || solePairGates || dormantThird;
            bool coGrantedRegistryHarm = donorGatedThird || layout == "provider-v22-unlisted-co-granted-registry-harm-and-third-read";
            bool coGrantedThird = coGrantedRegistryHarm || layout == "provider-v21-unlisted-co-granted-native-wrapper-third-read";
            bool learnedThirdWrapper = coGrantedThird || layout == "provider-v19-unlisted-learned-third-wrapper-native-gate-read";
            bool mixedThird = nativeHarmSharedDirect || layout == "provider-v18-unlisted-wrapped-third-and-native-harm-gates-read";
            bool wrappedThird = mixedThird || learnedThirdWrapper || registryHarmWithWrappedThird ||
                layout == "provider-v19-unlisted-shared-wrapper-third-registry-gate-read" ||
                layout == "provider-v18-unlisted-wrapped-third-registry-gate-read" ||
                layout == "provider-v18-unlisted-rejected-wrapped-third-read";
            bool registryThird = layout == "provider-v17-unlisted-registry-gated-third-read" || wrappedThird;
            bool rejectedRegistryThird = layout == "provider-v17-unlisted-rejected-third-registry-read" ||
                layout == "provider-v18-unlisted-rejected-wrapped-third-read";
            bool noHarmWithThird = registryHarmRemoved || layout == "provider-v16-unlisted-no-harm-with-third-read" ||
                !mixedThird && !registryHarmWithWrappedThird && (registryThird || rejectedRegistryThird);
            if (mixedThird || movedHarmWithThird || noHarmWithThird || reciprocal || registryHarmWithWrappedThird ||
                layout == "provider-v16-unlisted-harm-requirement-with-third-read")
            {
                var independent = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedIndependent);
                var thirdRoot = wrappedThird ? independent.Parent : independent;
                if (donorGatedThird)
                {
                    var gate = Blueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission);
                    row["thirdGateOnLearnedDonor"] = thirdRoot == independent.Parent && thirdRoot != null &&
                        !thirdRoot.GetComponents<AbilityShowIfCasterHasFact>().Any(check => check.UnitFact == gate) &&
                        independent.GetComponents<AbilityShowIfCasterHasFact>().Any(check => check.UnitFact == gate);
                    if (!(bool)row["thirdGateOnLearnedDonor"])
                        problems.Add("The independent visibility and caster requirements were not on its learned donor.");
                }
                row["thirdLearnedRoot"] = thirdRoot?.AssetGuid;
                row["thirdDonorLearned"] = thirdRoot != null && hero.Descriptor.Abilities.GetAbility(thirdRoot) != null;
                if (!(bool)row["thirdDonorLearned"]) problems.Add("The native third donor was not learned on the saved owner.");
                if (coGrantedThird)
                {
                    var source = Blueprint<BlueprintFeature>(TurnChannelFixture.UnlistedPairSource);
                    row["thirdAndHealShareAddFacts"] = source.GetComponents<AddFacts>().Any(grant =>
                        grant.Facts.Contains(thirdRoot) && grant.Facts.Contains(contract.Parent));
                    if (!(bool)row["thirdAndHealShareAddFacts"]) problems.Add("The two exact wrappers did not share a single AddFacts.");
                }
                if (movedHarmWithThird || noHarmWithThird)
                {
                    var originalHarm = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm);
                    row["originalHarmWithoutGrant"] = hero.Descriptor.Abilities.GetAbility(originalHarm) == null &&
                        hero.Descriptor.Abilities.GetAbility(originalHarm.Parent) == null;
                    if (!(bool)row["originalHarmWithoutGrant"]) problems.Add("The archived owner still had the original harm grant.");
                }
                if (rejectedRegistryThird)
                {
                    var genuine = Blueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission);
                    var copy = TurnChannelFixture.GhostRequirement;
                    row["copiedThirdRequirement"] = copy != null && copy != genuine && copy.AssetGuid == genuine.AssetGuid;
                    var held = hero.Descriptor.AddFact(genuine);
                    try
                    {
                        var after = new JArray();
                        foreach (var step in ObserveTurnChoices(hero, contract.Pool, after, reselect: true)) yield return step;
                        row["rejectedThirdChoicesWithRealFact"] = after;
                        var savedDirect = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(
                            DeriveWitnessForm(independent, contract.Pool, null));
                        var savedChild = wrappedThird ? ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(
                            DeriveWitnessForm(independent, contract.Pool, thirdRoot)) : null;
                        row["rejectedThirdHasDefinition"] = savedDirect != null || savedChild != null;
                        var command = savedDirect != null ? new AbilityData(savedDirect, hero.Descriptor) :
                            savedChild != null ? new AbilityData(hero.Descriptor.Abilities.GetAbility(thirdRoot).Data, savedChild) : null;
                        if (command != null)
                        {
                            var deniedTarget = SpawnNative(Skeleton, "RejectedThirdSavedIdentity", NearCaster(hero, 3f, 0f));
                            yield return null;
                            foreach (var step in ObserveDeniedTurn(hero, command, deniedTarget, contract.Pool, row, "rejectedThirdCommand"))
                                yield return step;
                        }
                        if (!(bool)row["copiedThirdRequirement"] || !JToken.DeepEquals(after, before))
                            problems.Add("The rejected third declaration affected the surviving heal route or became executable.");
                    }
                    finally { hero.Descriptor.RemoveFact(held); }
                }
                else
                    foreach (var step in ObserveUnlistedPermission(hero, pin.Ability, contract.Pool, row,
                        wrapped: wrappedThird, tryDeniedCommand: mixedThird || movedHarmWithThird || noHarmWithThird ||
                            reciprocal || registryHarmWithWrappedThird))
                        yield return step;
            }
            if (layout == "provider-v8-unlisted-read" || layout == "provider-v9-unlisted-payment-read")
            {
                if (anyAlternatives)
                {
                    var donors = new[] { TurnChannelFixture.UnlistedPairHarm, TurnChannelFixture.UnlistedPairHeal };
                    row["nativeAnyAlternatives"] = new JArray(donors.Select(id =>
                    {
                        var checker = Blueprint<BlueprintAbility>(id).GetComponents<AbilityCasterHasFacts>()
                            .Single(value => value.name == "$FixtureAnyNativeAlternative");
                        return new JObject { ["needsAll"] = checker.NeedsAll, ["facts"] = new JArray(checker.Facts.Select(value => value.AssetGuid)) };
                    }));
                    var payer = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedIndependent).GetComponent<AbilityResourceLogic>();
                    row["extraPaymentType"] = payer.GetType().Name;
                    if (!(payer is FixtureChannelPaymentGate)) problems.Add("The independent permission was not on the installed payment logic.");
                }
                foreach (var step in ObserveUnlistedPermission(hero, pin.Ability, contract.Pool, row)) yield return step;
                yield break;
            }
            if (layout == "provider-v9-unlisted-required-copy-read")
            {
                var actual = Blueprint<BlueprintFeature>(TurnChannelFixture.AnyFactA);
                var copy = TurnChannelFixture.GhostRequirement;
                row["copiedRequirementSameGuid"] = copy.AssetGuid == actual.AssetGuid && !ReferenceEquals(copy, actual);
                row["copiedRequirementBound"] = ((IEnumerable)Member(set, "Routes")).Cast<object>().Any(route =>
                    ((BlueprintAbility)Member(route, "Donor")).AssetGuid == TurnChannelFixture.UnlistedIndependent);
                if (!(bool)row["copiedRequirementSameGuid"] || (bool)row["copiedRequirementBound"])
                    problems.Add("A same-GUID required-fact copy entered a live route or the copy witness was invalid.");
            }
            if (layout == "provider-v10-promoted-wrapper-read")
            {
                var added = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(TurnChannelFixture.LaterStockGrant);
                row["otherFeatureExists"] = added != null;
                row["displayedReleasedChild"] = before.Count == 1 && (string)before[0]["ability"] == StockClericChild;
                if ((bool)row["otherFeatureExists"] || !(bool)row["displayedReleasedChild"])
                    problems.Add("The sole remaining wrapper did not display the released child once.");
            }
            if (layout == "provider-v9-later-wrapper-read")
            {
                row["newGrantAcquired"] = hero.Descriptor.HasFact(Blueprint<BlueprintFeature>(TurnChannelFixture.LaterStockGrant));
                if ((bool)row["newGrantAcquired"] || pin.Ability.Blueprint.Parent == contract.Parent)
                    problems.Add("The later-wrapper witness did not retain its original feature after global placement moved.");
            }
            if (layout == "provider-v9-collision-legacy-direct-read")
            {
                row["occupantPreserved"] = ReferenceEquals(TurnChannelFixture.SavedDirectOccupant,
                    Blueprint<BlueprintAbility>(ClericSavedDirect));
                if (!(bool)row["occupantPreserved"] || (string)before[0]["ability"] != contract.Identity)
                    problems.Add("The released slot collision replaced the occupant or hid the earlier usable heal direct.");
            }
            if (layout == "provider-v8-stock-affordable")
            {
                hero.Descriptor.Resources.Spend(contract.Pool, 2);
                var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.ClericHarm);
                var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.ClericHeal);
                row["harmPrice"] = AcquiredDonor(hero, harm).ResourceCost;
                row["healPrice"] = AcquiredDonor(hero, heal).ResourceCost;
                row["turnPrice"] = pin.Ability.ResourceCost;
                var access = pin.Ability.Blueprint.ComponentsArray.Single(value => value.GetType().Name == "TurnUndeadChannelAccess");
                var route = Member(access, "Route");
                var chosen = (AbilityData)route.GetType().GetMethod("FindCastDonor", Any).Invoke(route, new object[] { pin.Ability, null });
                row["selectedDonor"] = chosen?.Blueprint.AssetGuid;
                if ((int)row["harmPrice"] != 1 || (int)row["healPrice"] != 2 || (int)row["turnPrice"] != 1 ||
                    (string)row["selectedDonor"] != harm.AssetGuid)
                    problems.Add("The standalone pin did not select the affordable stock harm donor.");
                var restricted = FinalCaster("GenuinelyRestrictedStockHeal", Alignment.TrueNeutral);
                restricted.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.ClericHealAlias));
                var requirement = Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission);
                var prereq = Feat.GetComponents<Prerequisite>().Single();
                row["restrictedWithoutFact"] = prereq.Check(null, restricted.Descriptor, null);
                restricted.Descriptor.AddFact(requirement);
                row["restrictedWithFact"] = prereq.Check(null, restricted.Descriptor, null);
                if ((bool)row["restrictedWithoutFact"] || !(bool)row["restrictedWithFact"])
                    problems.Add("Discovering the sibling donor bypassed an exact declaration's requirement.");
            }
            if (layout == "provider-v8-heal-direct-read" || layout == "provider-v8-pool-clone-read")
            {
                var rejected = FinalCaster("RejectedStockHarmOnly", Alignment.TrueNeutral);
                rejected.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.ClericDirectGrant));
                row["brokenHarmSelectable"] = Feat.GetComponents<Prerequisite>().Single().Check(null, rejected.Descriptor, null);
                rejected.Descriptor.AddFact(Feat);
                row["brokenHarmAction"] = AcquiredDonor(rejected, Direct("Cleric")) != null;
                var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.ClericHarm);
                var wrongPool = harm.GetComponent<AbilityResourceLogic>()?.RequiredResource;
                row["copiedPoolSameGuid"] = wrongPool != null && !ReferenceEquals(wrongPool, contract.Pool) &&
                    wrongPool.AssetGuid == contract.Pool.AssetGuid;
                if ((bool)row["brokenHarmSelectable"] || (bool)row["brokenHarmAction"] ||
                    ((bool)row["copiedPoolSameGuid"] != (layout == "provider-v8-pool-clone-read")))
                    problems.Add("The refused stock harm route revived or the copied-pool witness was invalid.");
            }
            if (layout == "provider-v8-wrapper-clone")
            {
                var feature = Blueprint<BlueprintFeature>(TurnChannelFixture.UnregisteredWrapperGrant);
                var wrapper = feature.GetComponent<AddFacts>().Facts.OfType<BlueprintAbility>().Single();
                var rejected = FinalCaster("RejectedCopiedWrapperOnly", Alignment.TrueNeutral);
                rejected.Descriptor.AddFact(feature);
                rejected.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.RequireA));
                row["ghostWrapperSameGuid"] = wrapper.AssetGuid == contract.Parent.AssetGuid && !ReferenceEquals(wrapper, contract.Parent);
                row["ghostWrapperSelectable"] = Feat.GetComponents<Prerequisite>().Single().Check(null, rejected.Descriptor, null);
                if (!(bool)row["ghostWrapperSameGuid"] || (bool)row["ghostWrapperSelectable"])
                    problems.Add("An unregistered wrapper copy retained a usable acquisition path.");
            }

            var nativeBlueprint = Blueprint<BlueprintAbility>(layout == "provider-v8-stock-affordable" ?
                TurnChannelFixture.ClericHarm : contract.Donor);
            var donor = AcquiredDonor(hero, nativeBlueprint);
            if (extraUnparented || layout == "provider-v9-later-wrapper-read" || layout == "provider-v10-promoted-wrapper-read" || unplaced)
            {
                var originalWrapper = hero.Descriptor.Abilities.GetAbility(contract.Parent);
                if (extraUnparented && contract.Parent.GetComponent<AbilityVariants>()?.Variants?.Contains(nativeBlueprint) != true)
                    originalWrapper = null;
                donor = originalWrapper == null ? null : new AbilityData(originalWrapper.Data, nativeBlueprint);
                row["nativeWitnessWrapper"] = donor?.Fact?.Blueprint?.AssetGuid;
            }
            row["expectedDonor"] = donor?.Blueprint?.AssetGuid;
            if (donor == null) { problems.Add("The witness lacks its exact native channel."); yield break; }
            int cost = layout == "provider-v8-wrapper-clone" ? 2 : 1;
            row["donorPrice"] = donor.ResourceCost;
            if (donor.ResourceCost != cost) problems.Add("The saved witness's native payment differs from the fixture contract.");
            var target = SpawnNative(Skeleton, "ReadArchivedTurnPin", NearCaster(hero, 3f, 0f));
            var ordinaryPool = extraOnly ? Blueprint<BlueprintAbilityResource>(ExpectedSources.Single(source => source.Kind == "Paladin").Resource) : null;
            if (extraOnly)
            {
                var nativeHarm = Blueprint<BlueprintAbility>(CotwPaladinExtraHarm);
                var nativeHeal = Blueprint<BlueprintAbility>(TurnChannelFixture.PaladinExtraHeal);
                var variants = contract.Parent.GetComponent<AbilityVariants>().Variants;
                row["layOnHandsBefore"] = hero.Descriptor.Resources.GetResourceAmount(ordinaryPool);
                var harmPayment = nativeHarm.GetComponent<AbilityResourceLogic>();
                row["nativeHarmPayment"] = harmPayment?.RequiredResource?.AssetGuid;
                row["nativeHealPayment"] = nativeHeal.GetComponent<AbilityResourceLogic>()?.RequiredResource?.AssetGuid;
                row["nativeHarmVariantRetained"] = variants.Contains(nativeHarm);
                row["nativeHarmParent"] = nativeHarm.Parent?.AssetGuid;
                row["healRetained"] = variants.Contains(nativeHeal);
                if ((string)row["nativeHealPayment"] != contract.Pool.AssetGuid || !(bool)row["healRetained"] ||
                    (bool)row["nativeHarmVariantRetained"] != (extraHarmUnfunded && !extraHarmDetached) ||
                    extraHarmDetached && nativeHarm.Parent != null ||
                    extraReplacement && nativeHarm.Parent != contract.Parent ||
                    (extraHarmUnfunded ? harmPayment != null : harmPayment?.RequiredResource != contract.Pool) ||
                    (int)row["layOnHandsBefore"] <= 0 || (string)before[0]["ability"] != contract.Identity)
                    problems.Add("The Extra reader did not isolate the intended change to the original harm payer.");
                if (extraUnparented) ObserveInactiveExtraParents(hero, contract.Parent, row);
                if (extraSecondHealWrapper)
                {
                    var second = Blueprint<BlueprintAbility>(TurnChannelFixture.ExtraSecondHealWrapper);
                    var acquired = hero.Descriptor.Abilities.GetAbility(second);
                    row["secondHealWrapper"] = second.AssetGuid;
                    row["secondHealWrapperAcquired"] = acquired?.Active == true;
                    row["secondHasOnlyNativeHeal"] = second.GetComponent<AbilityVariants>().Variants
                        .Where(ability => !ability.ComponentsArray.Any(component => component.GetType().Name == "TurnUndeadChannelAccess"))
                        .SequenceEqual(new[] { nativeHeal });
                    if (!(bool)row["secondHealWrapperAcquired"] || !(bool)row["secondHasOnlyNativeHeal"] ||
                        (string)row["variantOrigin"] != contract.Parent.AssetGuid)
                        problems.Add("The second Extra wrapper was not learned with the exact heal donor or changed the serialized origin.");
                }
            }
            bool separateGrant = layout == "provider-v15-unlisted-third-other-feature-harm-gate-read";
            bool twoRejected = layout == "provider-v22-unlisted-two-rejected-harm-rows-read";
            bool invalidWithNativeWrapper = twoRejected || separateValidThird || layout == "provider-v21-unlisted-rejected-harm-native-wrapper-read";
            bool invalidRegistryGate = invalidWithNativeWrapper ||
                layout == "provider-v16-unlisted-rejected-harm-requirement-read";
            bool registryGate = invalidRegistryGate || reciprocal || registryHarmWithWrappedThird ||
                layout == "provider-v15-unlisted-harm-requirement-read" ||
                layout == "provider-v16-unlisted-harm-requirement-with-third-read";
            bool donorNamedHarmRemoved = layout == "provider-v18-unlisted-donor-named-harm-removed-read" ||
                layout == "provider-v19-unlisted-donor-named-heal-surviving-wrapper-read";
            bool combined = separateGrant || layout == "provider-v14-unlisted-dormant-third-harm-gate-read";
            if (layout == "provider-v12-unlisted-dormant-third-read" || combined)
            {
                var third = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedIndependent);
                row["thirdDonor"] = third.AssetGuid;
                row["thirdRootDormant"] = third.Parent != null && hero.Descriptor.Abilities.GetAbility(third.Parent) == null &&
                    hero.Descriptor.Abilities.GetAbility(third) == null;
                if (!(bool)row["thirdRootDormant"]) problems.Add("The third declaration was not dormant for the loaded owner.");
                if (separateGrant)
                {
                    var other = Blueprint<BlueprintFeature>(TurnChannelFixture.UnownedHarmGrant);
                    row["separateThirdGrant"] = other.AssetGuid;
                    row["separateThirdGrantOwned"] = hero.Descriptor.HasFact(other);
                    row["separateThirdGrantHasExactWrapper"] = other.GetComponents<AddFacts>()
                        .Any(grant => grant.Facts.Contains(third.Parent));
                    if ((bool)row["separateThirdGrantOwned"] || !(bool)row["separateThirdGrantHasExactWrapper"])
                        problems.Add("The unrelated granted wrapper was not present on a separate unowned feature.");
                }
            }
            if (layout == "provider-v12-unlisted-harm-gate-read" || combined)
            {
                var harmWrapper = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedHarmWrapper);
                var learned = hero.Descriptor.Abilities.GetAbility(harmWrapper);
                row["harmRootLearned"] = learned != null;
                row["harmVisibilityDenied"] = learned?.Data.IsVisible() == false;
                if (!(bool)row["harmRootLearned"] || !(bool)row["harmVisibilityDenied"])
                    problems.Add("The original acquired harm wrapper did not enforce its new visibility requirement.");
            }
            if (unplaced)
            {
                row["releasedChildUnplaced"] = pin.Ability.Blueprint.Parent == null;
                if (!(bool)row["releasedChildUnplaced"]) problems.Add("The released pin still has a menu placement.");
                ObserveReleasedPinMembership(pin.Ability.Blueprint, row);
                target.Descriptor.AddFact(Blueprint<BlueprintFeature>(ChannelResistance));
                target.Stats.SaveWill.BaseValue = -30;
                row["ordinaryWill"] = target.Stats.SaveWill.ModifiedValue;
            }
            yield return null;
            if (learnedThirdWrapper && !coGrantedRegistryHarm || registryHarmRemoved)
            {
                var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm);
                var savedDirect = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(DeriveWitnessForm(harm, contract.Pool, null));
                row["archivedDirectDefinition"] = savedDirect?.AssetGuid;
                if (savedDirect == null) problems.Add("The serialized shared direct fact had no loadable definition.");
                else
                {
                    var savedFact = hero.Descriptor.Abilities.GetAbility(savedDirect);
                    var action = savedFact?.Data ?? new AbilityData(savedDirect, hero.Descriptor);
                    var learned = hero.Descriptor.Abilities.GetAbility(contract.Parent);
                    bool hidden = learned.Hidden;
                    try
                    {
                        learned.Hidden = true;
                        foreach (var step in ObserveDeniedTurn(hero, action, target, contract.Pool, row, "archivedDirectWithoutVisiblePayer"))
                            yield return step;
                    }
                    finally { learned.Hidden = hidden; }
                }
            }
            if (mixedThird || solePairGates || layout == "provider-v17-unlisted-native-gated-harm-read" ||
                layout == "provider-v18-unlisted-donor-named-harm-native-gate-read")
            {
                string permissionId = mixedThird || solePairGates ? TurnChannelFixture.HarmRegistryPermission : TurnChannelFixture.ThirdPermission;
                foreach (var step in ObserveNativeGateOnPairedHarm(hero, target, contract.Pool, contract.Parent, permissionId, row))
                    yield return step;
            }
            if (donorNamedHarmRemoved)
            {
                var originalHarm = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm);
                row["originalHarmWithoutGrant"] = hero.Descriptor.Abilities.GetAbility(originalHarm) == null &&
                    hero.Descriptor.Abilities.GetAbility(originalHarm.Parent) == null;
                if (!(bool)row["originalHarmWithoutGrant"]) problems.Add("The named harm donor still had its removed native grant.");
            }
            if (extraHarmUnfunded || layout == "provider-v12-unlisted-harm-gate-read" || combined || registryGate || donorNamedHarmRemoved)
            {
                var learned = hero.Descriptor.Abilities.GetAbility(contract.Parent);
                var distinctThird = separateValidThird ? Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedIndependent) : null;
                var thirdLearned = distinctThird == null ? null : hero.Descriptor.Abilities.GetAbility(distinctThird.Parent);
                bool thirdHidden = thirdLearned?.Hidden == true;
                bool hidden = learned.Hidden;
                try
                {
                    learned.Hidden = true;
                    if (thirdLearned != null) thirdLearned.Hidden = true;
                    if (extraSecondHealWrapper)
                    {
                        var otherChoices = new JArray();
                        foreach (var step in ObserveTurnChoices(hero, contract.Pool, otherChoices, reselect: true)) yield return step;
                        row["secondWrapperChoicesWhileSavedRootHidden"] = otherChoices;
                        if (otherChoices.Count != 1 || (string)otherChoices[0]["wrapper"] != TurnChannelFixture.ExtraSecondHealWrapper)
                            problems.Add("Hiding the saved Extra origin did not leave the independent wrapper's own choice.");
                    }
                    if (registryGate)
                    {
                        var required = Blueprint<BlueprintFeature>(reciprocal || registryHarmWithWrappedThird ||
                            twoRejected || separateValidThird ||
                            layout == "provider-v16-unlisted-harm-requirement-with-third-read"
                            ? TurnChannelFixture.HarmRegistryPermission : TurnChannelFixture.ThirdPermission);
                        row["harmRegistryRequirementAbsent"] = !hero.Descriptor.HasFact(required);
                        if (invalidRegistryGate)
                        {
                            var copy = TurnChannelFixture.GhostRequirement;
                            row["invalidHarmFactIsSameGuidCopy"] = copy != null && copy != required && copy.AssetGuid == required.AssetGuid;
                            if (!(bool)row["invalidHarmFactIsSameGuidCopy"])
                                problems.Add("The rejected harm fact was not the intended same-GUID copy.");
                        }
                        var without = new JArray();
                        foreach (var step in ObserveTurnChoices(hero, contract.Pool, without, reselect: true)) yield return step;
                        row["harmWithoutRegistryRequirementChoices"] = without;
                        if (!(bool)row["harmRegistryRequirementAbsent"] || without.Count != 0)
                            problems.Add("The original harm grant leaked its new registry requirement.");
                        var held = hero.Descriptor.AddFact(required);
                        var heldThird = twoRejected ? hero.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission)) : null;
                        try
                        {
                            var with = new JArray();
                            foreach (var step in ObserveTurnChoices(hero, contract.Pool, with, reselect: true)) yield return step;
                            row["harmWithRegistryRequirementChoices"] = with;
                            if (with.Count != (invalidRegistryGate ? 0 : 1) ||
                                !invalidRegistryGate && (bool?)with[0]["available"] != true)
                                problems.Add("The original harm grant did not follow its requirement's admission verdict.");
                            if (invalidWithNativeWrapper)
                            {
                                var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm);
                                var harmRoot = hero.Descriptor.Abilities.GetAbility(harm.Parent);
                                var saved = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(DeriveWitnessForm(harm, contract.Pool, null));
                                row["harmNativeGateSatisfied"] = harmRoot?.Data.IsVisible() == true;
                                row["archivedDirectDefinition"] = saved?.AssetGuid;
                                if (saved == null || !(bool)row["harmNativeGateSatisfied"])
                                    problems.Add("The archive lacked its original direct definition or the real native gate remained withheld.");
                                else
                                {
                                    var action = hero.Descriptor.Abilities.GetAbility(saved)?.Data ?? new AbilityData(saved, hero.Descriptor);
                                    foreach (var step in ObserveDeniedTurn(hero, action, target, contract.Pool, row, "archivedDirectWithRejectedHarmOnly"))
                                        yield return step;
                                }
                            }
                        }
                        finally
                        {
                            if (heldThird != null) hero.Descriptor.RemoveFact(heldThird);
                            hero.Descriptor.RemoveFact(held);
                        }
                    }
                    foreach (var step in ObserveDeniedTurn(hero, pin.Ability, target, contract.Pool, row, "deniedWithSurvivingRootHidden"))
                        yield return step;
                }
                finally
                {
                    learned.Hidden = hidden;
                    if (thirdLearned != null) thirdLearned.Hidden = thirdHidden;
                }
            }
            if (separateValidThird)
            {
                var third = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedIndependent);
                var source = Blueprint<BlueprintFeature>(TurnChannelFixture.UnlistedPairSource);
                row["archivedChildDefinition"] = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(contract.Identity)?.AssetGuid;
                row["separateThirdGrantEdge"] = source.GetComponents<AddFacts>().Any(grant =>
                    grant.Facts.Contains(third.Parent) && !grant.Facts.Contains(contract.Parent));
                row["distinctThirdAtLoad"] = before.Any(value => (string)value["wrapper"] == third.Parent.AssetGuid &&
                    (bool?)value["available"] == true);
                if (!(bool)row["separateThirdGrantEdge"] || !(bool)row["distinctThirdAtLoad"])
                    problems.Add("The valid separate third grant did not remain independent of the archived pin.");
            }
            if (rejectedHarmSharedDirect || publiclyMovedHarm)
            {
                var originalHarm = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm);
                var shared = Blueprint<BlueprintAbility>(DeriveWitnessForm(originalHarm, contract.Pool, null));
                var action = hero.Descriptor.Abilities.GetAbility(shared)?.Data;
                var third = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedIndependent);
                var thirdLearned = hero.Descriptor.Abilities.GetAbility(third.Parent ?? third);
                var healLearned = hero.Descriptor.Abilities.GetAbility(contract.Parent);
                if (action == null || thirdLearned == null || healLearned == null)
                {
                    problems.Add("The acquired shared direct and its two separate native controls were not present.");
                    yield break;
                }
                bool hiddenThird = thirdLearned.Hidden;
                bool hiddenHeal = healLearned.Hidden;
                try
                {
                    thirdLearned.Hidden = true;
                    foreach (var step in CastAndRecordDc(hero, action, target, EffectiveChannelDc(donor), contract.Pool,
                        row, "sharedDirectThroughSurvivingHeal", 1)) yield return step;
                    healLearned.Hidden = true;
                    foreach (var step in ObserveDeniedTurn(hero, action, target, contract.Pool, row, "sharedDirectWithNoPermittedPayer"))
                        yield return step;
                }
                finally
                {
                    thirdLearned.Hidden = hiddenThird;
                    healLearned.Hidden = hiddenHeal;
                }
                if (rejectedHarmSharedDirect) yield break;
                target = SpawnNative(Skeleton, "PublicMovedHarmThenArchivedHealPin", NearCaster(hero, 3f, 0f));
                yield return null;
            }
            if (sharedDirect)
            {
                foreach (var step in ObserveSharedDirectAfterGate(hero, donor, contract.Pool, row)) yield return step;
                // The first area cast can frighten the old witness out of the burst.
                target = SpawnNative(Skeleton, "ReadArchivedTurnPinAfterSharedDirect", NearCaster(hero, 3f, 0f));
                yield return null;
            }
            foreach (var step in CastAndRecordDc(hero, pin.Ability, target, EffectiveChannelDc(donor), contract.Pool, row, "cast", cost))
                yield return step;
            if (extraOnly)
            {
                row["layOnHandsAfter"] = hero.Descriptor.Resources.GetResourceAmount(ordinaryPool);
                if (!JToken.DeepEquals(row["layOnHandsBefore"], row["layOnHandsAfter"]))
                    problems.Add("The retained Extra pin charged Lay on Hands.");
            }
            if (layout == "provider-v11-unlisted-no-harm-read")
            {
                var learned = hero.Descriptor.Abilities.GetAbility(contract.Parent);
                row["harmStillGranted"] = hero.Descriptor.Abilities.Enumerable.Any(fact =>
                    fact.Blueprint == Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedHarmWrapper) ||
                    fact.Blueprint == Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm));
                if ((bool)row["harmStillGranted"] || learned == null)
                    problems.Add("The archived heal pin did not independently exercise the last surviving grant.");
                else
                {
                    bool wasHidden = learned.Hidden;
                    try
                    {
                        learned.Hidden = true;
                        foreach (var step in ObserveDeniedTurn(hero, pin.Ability, target, contract.Pool, row, "deniedWithoutNativeVisibility"))
                            yield return step;
                    }
                    finally { learned.Hidden = wasHidden; }
                }
            }
            if (unplaced)
            {
                var saves = row["cast"]?["saves"] as JArray;
                int? bonus = saves?.Count == 1 ? (int)saves[0]["total"] - (int)saves[0]["natural"] - (int)row["ordinaryWill"] : (int?)null;
                row["observedResistanceBonus"] = bonus;
                if (bonus != 4) problems.Add("The actual resistant undead save did not receive the native bonus of four.");
            }
            if (layout == "provider-v10-moved-pair-read" || movedHarmWithThird)
            {
                var secondary = Blueprint<BlueprintFeature>(TurnChannelFixture.MovedUnlistedHarmSource);
                if (hero.Descriptor.HasFact(secondary)) problems.Add("The original saved owner already held the moved grant.");
                var both = new JArray();
                var bothMenus = new JArray();
                hero.Descriptor.AddFact(secondary);
                foreach (var step in ObserveTurnChoices(hero, contract.Pool, both, bothMenus, reselect: true)) yield return step;
                row["dualChoices"] = both;
                row["dualMenus"] = bothMenus;
                row["dualPinAvailable"] = pin.Ability.IsAvailableForCast;
                if (both.Count != 1 || (bool?)both[0]["available"] != true || !(bool)row["dualPinAvailable"])
                    problems.Add("Owning both acquired counterparts did not preserve a single usable choice.");
            }
            if (layout == "provider-v9-unlisted-solo-read" || layout == "provider-v10-catalogued-heal-read")
            {
                var direct = hero.UISettings.GetSlot(TurnPinSlot + 1, hero) as MechanicActionBarSlotAbility;
                var expected = DeriveWitnessForm(donor.Blueprint, contract.Pool, null);
                row["directPin"] = direct?.Ability?.Blueprint?.AssetGuid;
                if ((string)row["directPin"] != expected || direct?.Ability?.IsAvailableForCast != true)
                {
                    problems.Add("Pairing a new harm donor did not preserve the old heal-only direct pin.");
                    yield break;
                }
                var directTarget = SpawnNative(Skeleton, "ReadDerivedDirectPin", NearCaster(hero, 3f, 1f));
                yield return null;
                foreach (var step in CastAndRecordDc(hero, direct.Ability, directTarget, EffectiveChannelDc(donor),
                    contract.Pool, row, "directCast", 1)) yield return step;
            }
        }

        private IEnumerable<object> ObserveSharedDirectAfterGate(Kingmaker.EntitySystem.Entities.UnitEntityData hero,
            AbilityData heal, BlueprintAbilityResource pool, JObject row)
        {
            var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm);
            var originalAction = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(DeriveWitnessForm(harm, pool, null));
            var learnedDirect = originalAction == null ? null : hero.Descriptor.Abilities.GetAbility(originalAction);
            var harmRoot = hero.Descriptor.Abilities.GetAbility(harm.Parent);
            bool dormantThird = mode == "provider-v14-unlisted-dormant-third-harm-gate-read";
            var permission = Blueprint<BlueprintFeature>(dormantThird ? TurnChannelFixture.ThirdPermission :
                TurnChannelFixture.HarmRegistryPermission);
            var thirdPermission = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission);
            if (mode == "provider-v21-unlisted-native-hard-gate-shared-direct-read" ||
                mode == "provider-v22-unlisted-native-caster-only-shared-direct-read")
            {
                bool casterOnly = mode == "provider-v22-unlisted-native-caster-only-shared-direct-read";
                row["nativeHardGateUsesExpectedFact"] = harm.GetComponents<AbilityCasterHasFacts>().Any(checker =>
                    checker.Facts.SequenceEqual(new[] { permission }));
                row["nativeMatchingVisibilityGate"] =
                    harm.GetComponents<AbilityShowIfCasterHasFact>().Any(gate => gate.UnitFact == permission);
                if (!(bool)row["nativeHardGateUsesExpectedFact"] || (bool)row["nativeMatchingVisibilityGate"] == casterOnly)
                    problems.Add("The original harm fixture had the wrong native caster or visibility contract.");
            }
            row["sharedDirect"] = originalAction?.AssetGuid;
            row["sharedDirectFactLearned"] = learnedDirect?.Active == true;
            row["bothIndependentFactsWithheld"] = !hero.Descriptor.HasFact(permission) &&
                (thirdPermission == null || !hero.Descriptor.HasFact(thirdPermission));
            if (!(bool)row["sharedDirectFactLearned"] || harmRoot == null || !(bool)row["bothIndependentFactsWithheld"])
            {
                problems.Add("The original shared direct definition or the withheld-gate fixture was missing.");
                yield break;
            }
            var target = SpawnNative(Skeleton, "ArchivedSharedDirectThroughHeal", NearCaster(hero, 3f, 1f));
            yield return null;
            foreach (var step in CastAndRecordDc(hero, learnedDirect.Data, target,
                EffectiveChannelDc(heal), pool, row, "sharedDirectThroughHeal", 1)) yield return step;
            bool hidden = heal.Fact.Hidden;
            try
            {
                heal.Fact.Hidden = true;
                foreach (var step in ObserveDeniedTurn(hero, learnedDirect.Data, target, pool, row, "sharedDirectWithHealHidden"))
                    yield return step;
            }
            finally { heal.Fact.Hidden = hidden; }
            var held = hero.Descriptor.AddFact(permission);
            try
            {
                var choices = new JArray();
                var menus = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, choices, menus, reselect: true)) yield return step;
                row["pairChoicesWithNativeHarmFact"] = choices;
                row["pairMenusWithNativeHarmFact"] = menus;
                row["bothOriginalDonorsVisible"] = heal.IsVisible() && new AbilityData(harmRoot.Data, harm).IsVisible();
                if (choices.Count != 1 || !(bool)row["bothOriginalDonorsVisible"])
                    problems.Add("The two permitted original variants did not share a single visible choice.");
            }
            finally { hero.Descriptor.RemoveFact(held); }
        }

        private IEnumerable<object> ObserveNativeGateOnPairedHarm(Kingmaker.EntitySystem.Entities.UnitEntityData hero,
            Kingmaker.EntitySystem.Entities.UnitEntityData target, BlueprintAbilityResource pool, BlueprintAbility healWrapper,
            string permissionId, JObject row)
        {
            var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.UnlistedPairHarm);
            var nativeWrapper = hero.Descriptor.Abilities.GetAbility(harm.Parent);
            var heal = hero.Descriptor.Abilities.GetAbility(healWrapper);
            var permission = Blueprint<BlueprintFeature>(permissionId);
            var child = harm.Parent.GetComponent<AbilityVariants>().Variants
                .SingleOrDefault(ability => ability.AssetGuid == DeriveWitnessForm(harm, pool, harm.Parent));
            if (nativeWrapper == null || heal == null || child == null)
            {
                problems.Add("The paired native harm gate had no learned wrapper or distinct command to inspect.");
                yield break;
            }
            var command = new AbilityData(nativeWrapper.Data, child);
            if (mode == "provider-v22-unlisted-sole-pair-permissions-differ-read" ||
                mode == "provider-v22-unlisted-native-caster-only-shared-direct-read")
                foreach (var step in ObserveDeniedTurn(hero, command, target, pool, row, "harmCommandWithHealVisible"))
                    yield return step;
            bool hidden = heal.Hidden;
            heal.Hidden = true;
            try
            {
                var denied = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, denied, reselect: true)) yield return step;
                row["nativeHarmChoicesWithoutFact"] = denied;
                bool casterOnly = mode == "provider-v22-unlisted-native-caster-only-shared-direct-read";
                if (denied.Any(choice => (bool?)choice["available"] != false) || !casterOnly && denied.Count != 0)
                    problems.Add("The paired harm ability's native permission was bypassed.");
                foreach (var step in ObserveDeniedTurn(hero, command, target, pool, row, "nativeHarmDenied")) yield return step;
                var held = hero.Descriptor.AddFact(permission);
                try
                {
                    var allowed = new JArray();
                    foreach (var step in ObserveTurnChoices(hero, pool, allowed, reselect: true)) yield return step;
                    row["nativeHarmChoicesWithFact"] = allowed;
                    if (allowed.Count != 1 || (string)allowed[0]["ability"] != child.AssetGuid || !command.IsAvailableForCast)
                        problems.Add("The original harm ability did not follow its own native permission.");
                }
                finally { hero.Descriptor.RemoveFact(held); }
            }
            finally { heal.Hidden = hidden; }
        }

        private IEnumerable<object> ObserveUnlistedPermission(Kingmaker.EntitySystem.Entities.UnitEntityData hero,
            AbilityData pin, BlueprintAbilityResource pool, JObject row, bool wrapped = false, bool tryDeniedCommand = false)
        {
            var extra = RouteAction(TurnChannelFixture.UnlistedIndependent, wrapped ? "Child" : "Direct");
            var permission = Blueprint<BlueprintFeature>("a7e9503d633a4299a55bbc2f7939f00d");
            row["extraBefore"] = AcquiredDonor(hero, extra)?.IsAvailableForCast ?? false;
            if (tryDeniedCommand)
            {
                var direct = wrapped ? RouteAction(TurnChannelFixture.UnlistedIndependent, "Direct") : extra;
                var target = SpawnNative(Skeleton, "IndependentThirdWithheld", NearCaster(hero, 3f, 0f));
                yield return null;
                foreach (var step in ObserveDeniedTurn(hero, new AbilityData(direct, hero.Descriptor), target, pool,
                    row, "thirdWithoutPermissionCast")) yield return step;
            }
            var fact = hero.Descriptor.AddFact(permission);
            var withPermission = new JArray();
            var withMenus = new JArray();
            try
            {
                foreach (var step in ObserveTurnChoices(hero, pool, withPermission, withMenus, reselect: true)) yield return step;
                row["withPermission"] = withPermission;
                row["withMenus"] = withMenus;
                row["pinWithPermission"] = pin.IsAvailableForCast;
            }
            finally { hero.Descriptor.RemoveFact(fact); }
            var after = new JArray();
            var afterMenus = new JArray();
            foreach (var step in ObserveTurnChoices(hero, pool, after, afterMenus, reselect: true)) yield return step;
            row["afterLoss"] = after;
            row["menusAfterLoss"] = afterMenus;
            row["extraAfterLoss"] = AcquiredDonor(hero, extra)?.IsAvailableForCast ?? false;
            row["pinAfterLoss"] = pin.IsAvailableForCast;
            row["usesAfterLoss"] = hero.Descriptor.Resources.GetResourceAmount(pool);
            if ((bool)row["extraBefore"] || (bool)row["extraAfterLoss"] || !(bool)row["pinWithPermission"] ||
                !(bool)row["pinAfterLoss"] || (int)row["usesAfterLoss"] != 3 || withPermission.Count != 2 ||
                !withPermission.Any(choice => (string)choice["ability"] == extra.AssetGuid && (bool)choice["available"]) ||
                after.Count != 1 || !JToken.DeepEquals(after, row["visible"]))
                problems.Add("The unlisted third donor changed the original pin or borrowed its permission.");
        }

        private IEnumerable<object> ObserveWrapperOwnership(bool sameSource = false, bool directRoot = false)
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var hero = Game.Instance.Player.MainCharacter.Value;
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.OracleHeal);
            var pool = heal.GetComponent<AbilityResourceLogic>().RequiredResource;
            var unrest = Blueprint<BlueprintFeature>(sameSource ? TurnChannelFixture.TwoWrappersGrant : TurnChannelFixture.UnrestrictedWrapperGrant);
            var rest = sameSource ? null : Blueprint<BlueprintFeature>(TurnChannelFixture.RestrictedWrapperGrant);
            Level(hero, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 3);
            hero.Stats.Charisma.BaseValue = 18;
            hero.Descriptor.AddFact(unrest);
            var first = hero.Descriptor.Abilities.Enumerable.Single(fact => fact.Blueprint == (directRoot ? heal : heal.Parent));
            if (rest != null) hero.Descriptor.AddFact(rest);
            var otherWrapper = sameSource ? Blueprint<BlueprintAbility>(TurnChannelFixture.ScopedWrapper) : heal.Parent;
            var second = hero.Descriptor.Abilities.Enumerable.Single(fact => fact.Blueprint == otherWrapper && fact != first);
            hero.Descriptor.AddFact(Feat);
            hero.Descriptor.Resources.Restore(pool);
            var start = new JArray();
            foreach (var step in ObserveTurnChoices(hero, pool, start, reselect: true)) yield return step;
            var child = otherWrapper.GetComponent<AbilityVariants>().Variants.First(ability => sameSource
                ? ability.GetComponent<AbilityResourceLogic>()?.RequiredResource == pool && ability.ComponentsArray.Any(value =>
                    value.GetType().Name == "TurnUndeadChannelAccess")
                : start.Any(choice => (string)choice["ability"] == ability.AssetGuid));
            var forged = new AbilityData(second.Data, child);
            var row = new JObject { ["start"] = start, ["separateNativeFacts"] = first != second,
                ["sameGrantSource"] = sameSource, ["directRoot"] = directRoot, ["firstWrapper"] = first.Blueprint.AssetGuid, ["secondWrapper"] = second.Blueprint.AssetGuid };
            result["wrapperOwnership"] = row;
            bool hidden = first.Hidden;
            try
            {
                first.Hidden = true;
                var denied = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, denied, reselect: true)) yield return step;
                var target = SpawnNative(Skeleton, "GatedWrapperTarget", NearCaster(hero, 3f, 0f));
                yield return null;
                int before = hero.Descriptor.Resources.GetResourceAmount(pool), seq = Seq;
                bool available = forged.IsAvailableForCast;
                turnSource = child.AssetGuid;
                var refused = new UnitUseAbility(forged, new TargetWrapper(hero));
                hero.Commands.Run(refused);
                foreach (var step in Settle(0, 16, () => refused.IsFinished ||
                    !hero.Commands.Raw.Any(command => ReferenceEquals(command, refused)))) yield return step;
                int after = hero.Descriptor.Resources.GetResourceAmount(pool);
                var saves = Saves(target, seq);
                row["denied"] = new JObject { ["visible"] = denied, ["available"] = available, ["before"] = before,
                    ["after"] = after, ["command"] = refused.Result.ToString(), ["saves"] = saves };
                if (start.Count != 1 || denied.Count != 0 || available || before <= 0 || before != after ||
                    saves.Count != 0 || refused.Result.ToString() == "Success")
                    problems.Add("The visible restricted wrapper borrowed another grant's permission.");

                hero.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission));
                var allowed = new JArray();
                var actions = new List<AbilityData>();
                foreach (var step in ObserveTurnChoices(hero, pool, allowed, reselect: true, actions: actions)) yield return step;
                row["allowed"] = allowed;
                if (actions.Count != 1 || actions[0].Fact != second || !actions[0].IsAvailableForCast)
                {
                    problems.Add("Granting the requirement did not expose the actual restricted copy.");
                    yield break;
                }
                int dc = EffectiveChannelDc(new AbilityData(second.Data, heal));
                foreach (var step in CastAndRecordDc(hero, actions[0], target, dc, pool, row, "allowedCast", 1)) yield return step;
            }
            finally { first.Hidden = hidden; }
        }
    }
}
