using System;
using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal static partial class TurnChannelFixture
    {
        internal const string ApiPairHeal = "581a2559e9b1495db97e9ff0839fb203";
        internal const string ApiPairHarm = "581a2559e9b1495db97e9ff0839fb204";
        internal const string ExtraPairHarm = "c2d7e09fb9484d09932e62b6ed8339d1";
        internal const string ThirdPermission = "a7e9503d633a4299a55bbc2f7939f00d";
        private const string ThirdWrapper = "581a2559e9b1495db97e9ff0839fb205";
        private static string roundElevenMode;
        internal static BlueprintAbility GhostDeclaredRoot;

        private static void InstallRoundEleven(LibraryScriptableObject __instance)
        {
            switch (roundElevenMode)
            {
                case "provider-v11-rejected-wrapper":
                case "provider-v11-copied-root":
                case "provider-v11-duplicate-root":
                    InstallDeclarationControl(__instance);
                    break;
                case "provider-v11-unlisted-no-harm-read":
                case "provider-v11-unlisted-final-wrapper-read":
                case "provider-v11-unlisted-api-write":
                case "provider-v11-unlisted-api-read":
                    InstallRoundElevenPair(__instance);
                    break;
                case "provider-v11-extra-write":
                case "provider-v11-extra-read":
                    InstallExtraPair(__instance);
                    break;
            }
        }

        private static void InstallDeclarationControl(LibraryScriptableObject library)
        {
            if (library.BlueprintsByAssetId.ContainsKey(ScopedWrapper)) return;
            var template = (BlueprintFeature)library.BlueprintsByAssetId[ClericSource];
            var heal = (BlueprintAbility)library.BlueprintsByAssetId[OracleHeal];
            var wrapper = CloneWrapper(library, heal.Parent, heal, ScopedWrapper);
            var permission = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ReviewPermission);
            var original = FindCotwEntry(CotwRegistry(), heal, "PositiveHeal");
            if (roundElevenMode == "provider-v11-rejected-wrapper")
            {
                var grant = AddGrant(library, TwoWrappersGrant, template, heal, wrapper);
                GhostRequirement = UnityEngine.Object.Instantiate(permission);
                AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(GhostRequirement, permission.AssetGuid);
                AppendRegistryEntry(original, heal, heal, grant);
                AppendRegistryEntry(original, heal, wrapper, grant, GhostRequirement);
                GrantFixturePool(grant, heal.GetComponent<AbilityResourceLogic>().RequiredResource);
                return;
            }

            var owner = AddGrant(library, ReplacementOnlySource, template, wrapper);
            AppendRegistryEntry(original, heal, heal.Parent, owner);
            if (roundElevenMode == "provider-v11-copied-root")
            {
                GhostDeclaredRoot = UnityEngine.Object.Instantiate(wrapper);
                AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(GhostDeclaredRoot, wrapper.AssetGuid);
                AppendRegistryEntry(original, heal, GhostDeclaredRoot, owner, permission);
            }
            else
                AppendRegistryEntry(original, heal, heal.Parent, owner);
            GrantFixturePool(owner, heal.GetComponent<AbilityResourceLogic>().RequiredResource);
        }

        private static void InstallRoundElevenPair(LibraryScriptableObject library)
        {
            if (library.BlueprintsByAssetId.ContainsKey(UnlistedPairSource)) return;
            bool api = roundElevenMode.Contains("-api-");
            InstallUnlistedPair(library, healFirst: api);
            var source = (BlueprintFeature)library.BlueprintsByAssetId[UnlistedPairSource];
            var harm = (BlueprintAbility)library.BlueprintsByAssetId[api ? ApiPairHarm : UnlistedPairHarm];
            if (roundElevenMode == "provider-v11-unlisted-final-wrapper-read")
            {
                var third = Add(library, UnityEngine.Object.Instantiate(harm), UnlistedIndependent);
                var wrapper = CloneWrapper(library, harm.Parent, third, ThirdWrapper);
                var permission = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ThirdPermission);
                var gate = ScriptableObject.CreateInstance<AbilityShowIfCasterHasFact>();
                gate.name = "$FixtureFinalWrapperVisibility";
                gate.UnitFact = permission;
                wrapper.ComponentsArray = wrapper.ComponentsArray.Concat(new BlueprintComponent[] { gate }).ToArray();
                third.Parent = wrapper;
                var grant = ScriptableObject.CreateInstance<Kingmaker.UnitLogic.FactLogic.AddFacts>();
                grant.name = "$FixtureFinalWrapperGrant";
                grant.Facts = new BlueprintUnitFact[] { wrapper };
                source.ComponentsArray = source.ComponentsArray.Concat(new BlueprintComponent[] { grant }).ToArray();
                AppendRegistryEntry(FindCotwEntry(CotwRegistry(), harm, "PositiveHarm"), third, third, source);
                return;
            }

            if (!roundElevenMode.EndsWith("-write", StringComparison.Ordinal)) RemoveGrant(source, harm, harm.Parent);
            if (!api) return;
            bool writing = roundElevenMode.EndsWith("-write", StringComparison.Ordinal);
            var secondary = AddGrant(library, MovedUnlistedHarmSource, source,
                writing ? Array.Empty<BlueprintAbility>() : new[] { harm.Parent });
            GrantFixturePool(secondary, harm.GetComponent<AbilityResourceLogic>().RequiredResource);
            var requirement = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ReviewPermission);
            if (!writing) RegisterProviderWithRequirements(secondary, harm, requirement);
        }

        private static void InstallExtraPair(LibraryScriptableObject library)
        {
            var source = (BlueprintFeature)library.BlueprintsByAssetId[PaladinSource];
            var harm = (BlueprintAbility)library.BlueprintsByAssetId[ExtraPairHarm];
            var heal = (BlueprintAbility)library.BlueprintsByAssetId[PaladinExtraHeal];
            var wrapper = harm.Parent;
            var oldHealWrapper = heal.Parent;
            if (oldHealWrapper != wrapper) RemoveGrant(source, oldHealWrapper);
            RemoveGrant(source, harm, heal);
            heal.Parent = wrapper;
            var healEntry = FindCotwEntry(CotwRegistry(), heal, "PositiveHeal");
            EntryField(healEntry, "base_ability").SetValue(healEntry, wrapper);
            var variants = wrapper.GetComponent<AbilityVariants>();
            variants.Variants = variants.Variants.Concat(new[] { heal }).Distinct()
                .Where(ability => roundElevenMode == "provider-v11-extra-write" || ability != harm).ToArray();
        }
    }

    internal sealed partial class TurnUndeadProbe
    {
        private IEnumerable<object> RoundElevenProvider()
        {
            switch (mode)
            {
                case "provider-v11-rejected-wrapper": return ObserveRejectedWrapper();
                case "provider-v11-copied-root":
                case "provider-v11-duplicate-root": return ObserveReplacementAfterRejection();
                case "provider-v11-private": return CotwRegistrationBoundary();
                default: return RoundEightProvider();
            }
        }

        private IEnumerable<object> ObserveRejectedWrapper()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var hero = Game.Instance.Player.MainCharacter.Value;
            var donor = Blueprint<BlueprintAbility>(TurnChannelFixture.OracleHeal);
            var wrapper = Blueprint<BlueprintAbility>(TurnChannelFixture.ScopedWrapper);
            var pool = donor.GetComponent<AbilityResourceLogic>().RequiredResource;
            Level(hero, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 3);
            hero.Stats.Charisma.BaseValue = 18;
            hero.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.TwoWrappersGrant));
            hero.Descriptor.AddFact(Feat);
            hero.Descriptor.Resources.Restore(pool);
            var nativeDirect = hero.Descriptor.Abilities.GetAbility(donor);
            var learnedWrapper = hero.Descriptor.Abilities.GetAbility(wrapper);
            var visible = new JArray();
            var actions = new List<AbilityData>();
            foreach (var step in ObserveTurnChoices(hero, pool, visible, reselect: true, actions: actions)) yield return step;
            var row = new JObject { ["initialChoices"] = visible,
                ["requirementRejectedWitness"] = TurnChannelFixture.GhostRequirement.AssetGuid ==
                    Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission).AssetGuid &&
                    TurnChannelFixture.GhostRequirement != Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission),
                ["wrapperTurnChildren"] = wrapper.GetComponent<AbilityVariants>().Variants.Count(ability =>
                    ability.ComponentsArray.Any(component => component.GetType().Name == "TurnUndeadChannelAccess")) };
            result["rejectedWrapper"] = row;
            if (nativeDirect == null || learnedWrapper == null || actions.Count != 1 || !(bool)row["requirementRejectedWitness"])
            {
                problems.Add("The rejected-wrapper control did not acquire both exact native roots and the one permitted choice.");
                yield break;
            }

            var target = SpawnNative(Skeleton, "RejectedWrapperTarget", NearCaster(hero, 3f, 0f));
            yield return null;
            bool hidden = nativeDirect.Hidden;
            try
            {
                nativeDirect.Hidden = true;
                var denied = new JArray();
                var menus = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, denied, menus, reselect: true)) yield return step;
                row["deniedChoices"] = denied;
                row["deniedMenus"] = menus;
                if (denied.Count != 0) problems.Add("The rejected wrapper borrowed the hidden direct grant.");
                foreach (var step in ObserveDeniedTurn(hero, actions[0], target, pool, row, "deniedCommand")) yield return step;
            }
            finally { nativeDirect.Hidden = hidden; }

            var restored = new JArray();
            foreach (var step in ObserveTurnChoices(hero, pool, restored, reselect: true)) yield return step;
            row["restoredChoices"] = restored;
            if (restored.Count != 1 || (string)restored[0]["ability"] != actions[0].Blueprint.AssetGuid)
                problems.Add("The original direct grant did not return.");
            foreach (var step in CastAndRecordDc(hero, actions[0], target, EffectiveChannelDc(nativeDirect.Data),
                pool, row, "restoredCast", 1)) yield return step;
        }

        private IEnumerable<object> ObserveDeniedTurn(UnitEntityData owner, AbilityData action, UnitEntityData target,
            BlueprintAbilityResource pool, JObject row, string field)
        {
            int before = owner.Descriptor.Resources.GetResourceAmount(pool);
            int seq = Seq;
            bool available = action.IsAvailableForCast;
            turnSource = action.Blueprint.AssetGuid;
            var command = new UnitUseAbility(action, new TargetWrapper(owner));
            owner.Commands.Run(command);
            foreach (var step in Settle(0, 16, () => command.IsFinished ||
                !owner.Commands.Raw.Any(value => ReferenceEquals(value, command)))) yield return step;
            int after = owner.Descriptor.Resources.GetResourceAmount(pool);
            var saves = Saves(target, seq);
            row[field] = new JObject { ["ability"] = action.Blueprint.AssetGuid, ["available"] = available,
                ["before"] = before, ["after"] = after, ["command"] = command.Result.ToString(), ["saves"] = saves };
            if (available || before <= 0 || before != after || saves.Count != 0 || command.Result.ToString() == "Success")
                problems.Add("The denied saved action spent its pool or affected a target.");
        }

        private IEnumerable<object> ReadExplicitPairPins(UnitEntityData hero, AbilityData child,
            BlueprintAbilityResource pool, string childId, BlueprintAbility wrapper, JObject row)
        {
            var harm = Blueprint<BlueprintAbility>(TurnChannelFixture.ApiPairHarm);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.ApiPairHeal);
            var secondary = Blueprint<BlueprintFeature>(TurnChannelFixture.MovedUnlistedHarmSource);
            var permission = Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission);
            var direct = (hero.UISettings.GetSlot(TurnPinSlot + 1, hero) as
                Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility)?.Ability;
            var oldHeal = hero.Descriptor.Abilities.GetAbility(heal.Parent);
            var learnedHarm = hero.Descriptor.Abilities.GetAbility(wrapper);
            string directId = DeriveWitnessForm(harm, pool, null);
            row["directPin"] = direct?.Blueprint?.AssetGuid;
            row["expectedDirect"] = directId;
            row["registeredChild"] = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(childId)?.AssetGuid;
            row["learnedHarmRoot"] = learnedHarm?.Blueprint.AssetGuid;
            row["directAvailableViaHeal"] = direct?.IsAvailableForCast;
            row["originalPool"] = pool.AssetGuid;
            row["secondaryAlreadyOwned"] = hero.Descriptor.HasFact(secondary);
            row["requirementInitiallyAbsent"] = !hero.Descriptor.HasFact(permission);
            row["healSortsFirst"] = string.CompareOrdinal(heal.AssetGuid, harm.AssetGuid) < 0;
            if (child?.Blueprint.AssetGuid != childId || child.Blueprint.Parent != wrapper ||
                direct?.Blueprint.AssetGuid != directId || oldHeal == null || learnedHarm == null ||
                !(bool)row["secondaryAlreadyOwned"] || !(bool)row["requirementInitiallyAbsent"] || !(bool)row["healSortsFirst"] ||
                (int)row["uses"] != 3 || ((JArray)row["visible"]).Count != 1 ||
                child.IsAvailableForCast || !direct.IsAvailableForCast)
            {
                problems.Add("The archived pair did not retain its two identities and the independent heal choice before permission.");
                yield break;
            }

            var deniedTarget = SpawnNative(Skeleton, "MovedApiDeniedTarget", NearCaster(hero, 3f, 0f));
            yield return null;
            bool hidden = oldHeal.Hidden;
            try
            {
                oldHeal.Hidden = true;
                var denied = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, denied, reselect: true)) yield return step;
                row["deniedChoices"] = denied;
                if (denied.Count != 0) problems.Add("A moved pair bypassed its public acquisition requirement.");
                foreach (var step in ObserveDeniedTurn(hero, child, deniedTarget, pool, row, "deniedChild")) yield return step;
                foreach (var step in ObserveDeniedTurn(hero, direct, deniedTarget, pool, row, "deniedDirect")) yield return step;
            }
            finally { oldHeal.Hidden = hidden; }

            var required = hero.Descriptor.AddFact(permission);
            try
            {
                var allowed = new JArray();
                var menus = new JArray();
                foreach (var step in ObserveTurnChoices(hero, pool, allowed, menus, reselect: true)) yield return step;
                row["withPermission"] = allowed;
                row["withPermissionMenus"] = menus;
                if (allowed.Count != 1 || !child.IsAvailableForCast || !direct.IsAvailableForCast)
                {
                    problems.Add("The explicitly moved grant did not restore both pins and one current choice.");
                    yield break;
                }

                oldHeal.Hidden = true;
                int dc = EffectiveChannelDc(new AbilityData(learnedHarm.Data, harm));
                foreach (var step in CastAndRecordDc(hero, child, deniedTarget, dc, pool, row, "wrappedCast", 1))
                    yield return step;
                var second = SpawnNative(Skeleton, "MovedApiDirectTarget", NearCaster(hero, 3f, 1f));
                yield return null;
                foreach (var step in CastAndRecordDc(hero, direct, second, dc, pool, row, "directCast", 1))
                    yield return step;
            }
            finally
            {
                oldHeal.Hidden = hidden;
                hero.Descriptor.RemoveFact(required);
            }
            row["wrapperDeniedAfterLoss"] = !child.IsAvailableForCast;
            if (!(bool)row["wrapperDeniedAfterLoss"]) problems.Add("The archived wrapper ignored loss of its own requirement.");
        }

        private static BlueprintFeature NativePaladinExtraFeat()
        {
            var cotw = AppDomain.CurrentDomain.GetAssemblies().Single(assembly => assembly.GetName().Name == "CallOfTheWild");
            return (BlueprintFeature)SafeTypes(cotw).Select(type => type.GetField("paladin_channel_extra", Any))
                .First(field => field != null).GetValue(null);
        }
    }
}
