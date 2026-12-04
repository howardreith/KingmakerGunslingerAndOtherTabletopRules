using System;
using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.FactLogic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal static partial class TurnChannelFixture
    {
        internal const string ReplacementOnlySource = "581a2559e9b1495db97e9ff0839fb201";
        internal const string MovedUnlistedHarmSource = "581a2559e9b1495db97e9ff0839fb202";
        internal const string CataloguedShamanHeal = "dc6f1e4db2d946b199c76567d27d7e40";
        private static string roundTenMode;

        private static void InstallRoundTen(LibraryScriptableObject __instance)
        {
            var library = __instance;
            if (roundTenMode.StartsWith("provider-v10-promoted-wrapper-", StringComparison.Ordinal))
            {
                roundNineMode = roundTenMode.EndsWith("-write", StringComparison.Ordinal)
                    ? "provider-v9-later-wrapper-read" : "provider-v9-later-wrapper-write";
                InstallRoundNine(library);
                return;
            }
            if (roundTenMode == "provider-v10-moved-pair-read")
            {
                if (library.BlueprintsByAssetId.ContainsKey(MovedUnlistedHarmSource)) return;
                InstallUnlistedPair(library, includeHarm: true);
                var source = (BlueprintFeature)library.BlueprintsByAssetId[UnlistedPairSource];
                var harm = (BlueprintAbility)library.BlueprintsByAssetId[UnlistedPairHarm];
                RemoveGrant(source, harm, harm.Parent);
                GrantFixturePool(AddGrant(library, MovedUnlistedHarmSource, source, harm.Parent),
                    harm.GetComponent<AbilityResourceLogic>().RequiredResource);
                return;
            }
            if (roundTenMode.StartsWith("provider-v10-catalogued-heal-", StringComparison.Ordinal))
            {
                var donor = (BlueprintAbility)library.BlueprintsByAssetId["c1f06365791c4aa9a7481ea1253efaab"];
                donor.ComponentsArray = donor.ComponentsArray.Where(component => !(component is AbilityResourceLogic)).ToArray();
                return;
            }
            if (roundTenMode != "provider-v10-direct-scope" && roundTenMode != "provider-v10-rejected-sibling") return;
            if (library.BlueprintsByAssetId.ContainsKey(ScopedWrapper)) return;

            var cleric = (BlueprintFeature)library.BlueprintsByAssetId[ClericSource];
            var heal = (BlueprintAbility)library.BlueprintsByAssetId[OracleHeal];
            var wrapper = CloneWrapper(library, heal.Parent, heal, ScopedWrapper);
            var permission = Add(library, ScriptableObject.CreateInstance<BlueprintFeature>(), ReviewPermission);
            var original = FindCotwEntry(CotwRegistry(), heal, "PositiveHeal");
            BlueprintFeature grant;
            if (roundTenMode == "provider-v10-direct-scope")
            {
                grant = AddGrant(library, TwoWrappersGrant, cleric, heal, wrapper);
                AppendRegistryEntry(original, heal, heal, grant);
                AppendRegistryEntry(original, heal, wrapper, grant, permission);
            }
            else
            {
                grant = AddGrant(library, ReplacementOnlySource, cleric, wrapper);
                GhostRequirement = UnityEngine.Object.Instantiate(permission);
                AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid").SetValue(GhostRequirement, permission.AssetGuid);
                AppendRegistryEntry(original, heal, heal.Parent, grant);
                AppendRegistryEntry(original, heal, wrapper, grant, GhostRequirement);
            }
            GrantFixturePool(grant, heal.GetComponent<AbilityResourceLogic>().RequiredResource);
        }
    }

    internal sealed partial class TurnUndeadProbe
    {
        private IEnumerable<object> RoundTenProvider()
        {
            switch (mode)
            {
                case "provider-v10-direct-scope": return ObserveWrapperOwnership(sameSource: true, directRoot: true);
                case "provider-v10-rejected-sibling": return ObserveReplacementAfterRejection();
                case "provider-v10-private": return CotwRegistrationBoundary();
                default: return RoundEightProvider();
            }
        }

        private IEnumerable<object> ObserveReplacementAfterRejection()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            bool movedRequired = mode == "provider-v15-moved-required-root-with-direct";
            bool bothRoots = mode == "provider-v14-unrelated-root-with-direct" || movedRequired;
            bool unrelated = mode == "provider-v12-unrelated-root" || bothRoots;
            bool newControl = mode.StartsWith("provider-v11-", StringComparison.Ordinal) || unrelated;
            var owner = newControl ? Game.Instance.Player.MainCharacter.Value :
                FinalCaster("ReplacementAfterMalformedSibling", Alignment.TrueNeutral);
            var oracle = Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099");
            Level(owner, oracle, 2);
            if (newControl && owner.Descriptor.Progression.CharacterLevel % 2 != 0) Level(owner, oracle, 1);
            owner.Stats.Charisma.BaseValue = 18;
            var grant = Blueprint<BlueprintFeature>(TurnChannelFixture.ReplacementOnlySource);
            var wrapper = Blueprint<BlueprintAbility>(TurnChannelFixture.ScopedWrapper);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.OracleHeal);
            var pool = heal.GetComponent<AbilityResourceLogic>().RequiredResource;
            owner.Descriptor.AddFact(grant);
            owner.Descriptor.Resources.Restore(pool);
            var rejected = TurnChannelFixture.GhostRequirement;
            var original = Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission);
            var heldRequirement = movedRequired ? owner.Descriptor.AddFact(original) : null;

            var row = new JObject
            {
                ["sameGuidDifferentRequirement"] = rejected != null && rejected != original && rejected.AssetGuid == original.AssetGuid,
                ["copiedRoot"] = TurnChannelFixture.GhostDeclaredRoot != null &&
                    TurnChannelFixture.GhostDeclaredRoot != wrapper && TurnChannelFixture.GhostDeclaredRoot.AssetGuid == wrapper.AssetGuid,
                ["exactDuplicate"] = mode == "provider-v11-duplicate-root",
                ["registeredUnrelatedRoot"] = unrelated && Blueprint<BlueprintAbility>(TurnChannelFixture.PaladinDonor)
                    .GetComponent<AbilityVariants>() == null,
                ["levelBeforePicker"] = owner.Descriptor.Progression.CharacterLevel,
                ["withoutRealPermission"] = !owner.Descriptor.HasFact(original),
                ["selection"] = SelectOracleTurn(owner, oracle, true, grant, wrapper),
                ["wrapper"] = wrapper.AssetGuid
            };
            result["rejectedSibling"] = row;
            var learned = owner.Descriptor.Abilities.GetAbility(wrapper);
            var action = learned == null ? null : wrapper.GetComponent<AbilityVariants>().Variants
                .Where(ability => ability.ComponentsArray.Any(component => component.GetType().Name == "TurnUndeadChannelAccess"))
                .Select(ability => new AbilityData(learned.Data, ability)).SingleOrDefault(ability => ability.IsVisible());
            row["selectedChild"] = action?.Blueprint.AssetGuid;
            if (newControl)
            {
                var choices = new JArray();
                var menus = new JArray();
                foreach (var step in ObserveTurnChoices(owner, pool, choices, menus, reselect: true)) yield return step;
                row["visibleChoices"] = choices;
                row["menus"] = menus;
                if (choices.Count != 1 || (string)choices[0]["ability"] != action?.Blueprint.AssetGuid)
                    problems.Add("The sole verified replacement did not produce one usable choice.");
            }
            if (!(bool)row["sameGuidDifferentRequirement"] && !(bool)row["copiedRoot"] &&
                !(bool)row["exactDuplicate"] && !(bool)row["registeredUnrelatedRoot"] ||
                (bool?)row["withoutRealPermission"] != !movedRequired ||
                (bool?)row["selection"]["selected"] != true || action?.IsAvailableForCast != true)
            {
                problems.Add("The malformed sibling suppressed the admitted replacement wrapper.");
                yield break;
            }
            if (bothRoots)
            {
                var direct = owner.Descriptor.Abilities.GetAbility(heal);
                if (direct == null)
                {
                    problems.Add("The exact native donor is missing from the direct grant.");
                    yield break;
                }
                if (movedRequired)
                {
                    bool hidden = direct.Hidden;
                    direct.Hidden = true;
                    owner.Descriptor.RemoveFact(heldRequirement);
                    try
                    {
                        var denied = new JArray();
                        foreach (var step in ObserveTurnChoices(owner, pool, denied, reselect: true)) yield return step;
                        row["withoutMovedRequirementChoices"] = denied;
                        if (denied.Count != 0) problems.Add("The replacement wrapper leaked its required-fact scope.");
                        var witness = SpawnNative(Skeleton, "ReplacementMissingPublicFact", NearCaster(owner, 3f, 0f));
                        yield return null;
                        foreach (var step in ObserveDeniedTurn(owner, action, witness, pool, row, "withoutMovedRequirement")) yield return step;
                    }
                    finally
                    {
                        owner.Descriptor.AddFact(original);
                        direct.Hidden = hidden;
                    }
                }
                var roots = new[] { (Hide: direct, Cast: learned, Key: "wrapped"), (Hide: learned, Cast: direct, Key: "direct") };
                foreach (var root in roots)
                {
                    bool wasHidden = root.Hide.Hidden;
                    try
                    {
                        root.Hide.Hidden = true;
                        var alternatives = new JArray();
                        foreach (var step in ObserveTurnChoices(owner, pool, alternatives, reselect: true)) yield return step;
                        row[root.Key + "Choices"] = alternatives;
                        var visible = alternatives.Count == 1 ? Blueprint<BlueprintAbility>((string)alternatives[0]["ability"]) : null;
                        bool wrapped = root.Cast == learned;
                        if (visible == null || (wrapped ? visible.Parent != wrapper : visible.Parent != null))
                        {
                            problems.Add("The other native grant did not provide exactly one correct Turn choice.");
                            yield break;
                        }
                        var usable = wrapped ? new AbilityData(learned.Data, visible) : AcquiredDonor(owner, visible);
                        if (usable?.IsAvailableForCast != true)
                        {
                            problems.Add("The remaining root could not cast its Turn action.");
                            yield break;
                        }
                        var witness = SpawnNative(Skeleton, "ReplacementRoot" + root.Key, NearCaster(owner, 3f, 0f));
                        yield return null;
                        var dc = EffectiveChannelDc(wrapped ? new AbilityData(learned.Data, heal) : direct.Data);
                        foreach (var step in CastAndRecordDc(owner, usable, witness, dc, pool, row, root.Key + "Cast", 1))
                            yield return step;
                    }
                    finally { root.Hide.Hidden = wasHidden; }
                }
                yield break;
            }
            var target = SpawnNative(Skeleton, "ReplacementWrapperTarget", NearCaster(owner, 3f, 0f));
            yield return null;
            foreach (var step in CastAndRecordDc(owner, action, target, EffectiveChannelDc(new AbilityData(learned.Data, heal)),
                pool, row, "cast", 1)) yield return step;
        }

        private IEnumerable<object> ObserveMovedRequirementSplit(bool invalid)
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var owner = Game.Instance.Player.MainCharacter.Value;
            var oracle = Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099");
            Level(owner, oracle, 2);
            if (owner.Descriptor.Progression.CharacterLevel % 2 != 0) Level(owner, oracle, 1);
            owner.Stats.Charisma.BaseValue = 18;
            var source = Blueprint<BlueprintFeature>(TurnChannelFixture.ReplacementOnlySource);
            var wrapper = Blueprint<BlueprintAbility>(TurnChannelFixture.ScopedWrapper);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.OracleHeal);
            var real = Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission);
            var copied = TurnChannelFixture.GhostRequirement;
            var pool = heal.GetComponent<AbilityResourceLogic>().RequiredResource;
            owner.Descriptor.AddFact(source);
            owner.Descriptor.Resources.Restore(pool);
            var selection = SelectOracleTurn(owner, oracle, true, source, wrapper);
            var direct = owner.Descriptor.Abilities.GetAbility(heal);
            var wrapped = owner.Descriptor.Abilities.GetAbility(wrapper);
            var before = new JArray();
            var commands = new List<AbilityData>();
            foreach (var step in ObserveTurnChoices(owner, pool, before, reselect: true, actions: commands)) yield return step;
            var row = new JObject { ["selection"] = selection, ["wrapper"] = wrapper.AssetGuid,
                ["invalidMovedRequirement"] = invalid,
                ["sameGuidDifferentRequirement"] = copied != null && copied != real && copied.AssetGuid == real.AssetGuid,
                ["withoutRealPermission"] = !owner.Descriptor.HasFact(real), ["before"] = before };
            result["rejectedSibling"] = row;
            if ((bool)row["sameGuidDifferentRequirement"] != invalid || !(bool)row["withoutRealPermission"] ||
                (bool?)selection["selected"] != true || direct == null || wrapped == null || commands.Count != 1 ||
                commands[0].Blueprint.Parent != null || !commands[0].IsAvailableForCast)
            {
                problems.Add("The moved wrapper's permission governed the independently learned direct action.");
                yield break;
            }
            var target = SpawnNative(Skeleton, "RejectedMovedRequirement", NearCaster(owner, 3f, 0f));
            yield return null;
            var action = commands[0];
            var harm = Blueprint<BlueprintAbility>("0013d37dd8b247b496cfe4c5853e4cf6");
            var child = wrapper.GetComponent<AbilityVariants>().Variants
                .SingleOrDefault(ability => ability.AssetGuid == DeriveWitnessForm(harm, pool, wrapper));
            row["replacementChild"] = child?.AssetGuid;
            if ((child == null) != invalid) problems.Add("The replacement wrapper's child did not match its admission verdict.");
            bool hidden = direct.Hidden;
            try
            {
                direct.Hidden = true;
                var denied = new JArray();
                var menus = new JArray();
                foreach (var step in ObserveTurnChoices(owner, pool, denied, menus, reselect: true)) yield return step;
                row["deniedChoices"] = denied;
                row["deniedMenus"] = menus;
                if (denied.Count != 0) problems.Add("The moved wrapper's unmet requirement exposed a choice.");
                var command = child == null ? action : new AbilityData(wrapped.Data, child);
                foreach (var step in ObserveDeniedTurn(owner, command, target, pool, row, "deniedCast")) yield return step;
            }
            finally { direct.Hidden = hidden; }
            foreach (var step in CastAndRecordDc(owner, action, target, EffectiveChannelDc(direct.Data),
                pool, row, "directCast", 1)) yield return step;
            var allowed = owner.Descriptor.AddFact(real);
            try
            {
                direct.Hidden = true;
                var choices = new JArray();
                foreach (var step in ObserveTurnChoices(owner, pool, choices, reselect: true)) yield return step;
                row["wrappedChoicesWithRealFact"] = choices;
                if (choices.Count != (invalid ? 0 : 1))
                    problems.Add("The real fact did not distinguish the admitted and rejected wrapper requirements.");
                if (!invalid && child != null)
                {
                    var alternate = SpawnNative(Skeleton, "AdmittedMovedWrapper", NearCaster(owner, 3f, 1f));
                    yield return null;
                    foreach (var step in CastAndRecordDc(owner, new AbilityData(wrapped.Data, child), alternate,
                        EffectiveChannelDc(new AbilityData(wrapped.Data, heal)), pool, row, "wrappedCast", 1)) yield return step;
                }
            }
            finally
            {
                direct.Hidden = hidden;
                owner.Descriptor.RemoveFact(allowed);
            }
        }

        private IEnumerable<object> ObservePublicAndMovedGrants(bool rejected)
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var owner = Game.Instance.Player.MainCharacter.Value;
            var oracle = Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099");
            Level(owner, oracle, 2);
            if (owner.Descriptor.Progression.CharacterLevel % 2 != 0) Level(owner, oracle, 1);
            owner.Stats.Charisma.BaseValue = 18;
            var source = Blueprint<BlueprintFeature>(TurnChannelFixture.ReplacementOnlySource);
            var wrapper = Blueprint<BlueprintAbility>(TurnChannelFixture.ScopedWrapper);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.OracleHeal);
            var harm = Blueprint<BlueprintAbility>("0013d37dd8b247b496cfe4c5853e4cf6");
            var pool = heal.GetComponent<AbilityResourceLogic>().RequiredResource;
            var publicPermission = Blueprint<BlueprintFeature>(TurnChannelFixture.PublicDirectPermission);
            var wrapperPermission = Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission);
            var copied = TurnChannelFixture.GhostRequirement;
            owner.Descriptor.AddFact(source);
            var heldPublic = owner.Descriptor.AddFact(publicPermission);
            owner.Descriptor.Resources.Restore(pool);
            var direct = owner.Descriptor.Abilities.GetAbility(heal);
            var wrapped = owner.Descriptor.Abilities.GetAbility(wrapper);
            var directAction = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(DeriveWitnessForm(harm, pool, null));
            var child = wrapper.GetComponent<AbilityVariants>().Variants
                .SingleOrDefault(ability => ability.AssetGuid == DeriveWitnessForm(harm, pool, wrapper));
            var row = new JObject { ["copiedPublicRequirement"] = copied != null && copied != publicPermission && copied.AssetGuid == publicPermission.AssetGuid,
                ["publicRequirement"] = publicPermission.AssetGuid, ["wrapperRequirement"] = wrapperPermission.AssetGuid,
                ["publicOnlySelection"] = SelectOracleTurn(owner, oracle, !rejected, source, wrapper) };
            result["rejectedSibling"] = row;
            if ((bool)row["copiedPublicRequirement"] != rejected ||
                (bool?)row["publicOnlySelection"]["selected"] != !rejected || direct == null || wrapped == null || child == null || directAction == null)
            {
                problems.Add("The public and moved grants did not retain distinct definitions and selection permissions.");
                yield break;
            }

            var directCommand = AcquiredDonor(owner, directAction) ?? new AbilityData(directAction, owner.Descriptor);
            var wrappedCommand = new AbilityData(wrapped.Data, child);
            var target = SpawnNative(Skeleton, "PublicAndMovedChannelGrant", NearCaster(owner, 3f, 0f));
            yield return null;
            if (!rejected)
            {
                direct.Hidden = true;
                try
                {
                    foreach (var step in ObserveDeniedTurn(owner, wrappedCommand, target, pool, row, "wrapperWithOnlyPublicFact"))
                        yield return step;
                }
                finally { direct.Hidden = false; }
                wrapped.Hidden = true;
                try
                {
                    foreach (var step in CastAndRecordDc(owner, directCommand, target, EffectiveChannelDc(direct.Data),
                        pool, row, "directWithPublicFact", 1)) yield return step;
                }
                finally { wrapped.Hidden = false; }
                owner.Descriptor.RemoveFact(heldPublic);
            }

            owner.Descriptor.AddFact(wrapperPermission);
            if (rejected)
            {
                row["wrappedSelection"] = SelectOracleTurn(owner, oracle, true, source, wrapper);
                if ((bool?)row["wrappedSelection"]["selected"] != true)
                    problems.Add("The rejected public declaration displaced the permitted wrapper in normal selection.");
            }
            wrapped.Hidden = true;
            try
            {
                var deniedChoices = new JArray();
                foreach (var step in ObserveTurnChoices(owner, pool, deniedChoices, reselect: true)) yield return step;
                row["withoutValidPublicPermissionChoices"] = deniedChoices;
                if (deniedChoices.Count != 0) problems.Add("The direct root borrowed the wrapper's permission.");
                foreach (var step in ObserveDeniedTurn(owner, directCommand, target, pool, row, "directWithOnlyWrapperPermission"))
                    yield return step;
            }
            finally { wrapped.Hidden = false; }
            direct.Hidden = true;
            try
            {
                var choices = new JArray();
                foreach (var step in ObserveTurnChoices(owner, pool, choices, reselect: true)) yield return step;
                row["wrappedChoices"] = choices;
                if (choices.Count != 1 || (string)choices[0]["ability"] != child.AssetGuid)
                    problems.Add("The admitted wrapper did not expose its own single choice.");
                var wrappedTarget = SpawnNative(Skeleton, "MovedGrantWithoutPublicPermission", NearCaster(owner, 3f, 1f));
                yield return null;
                foreach (var step in CastAndRecordDc(owner, wrappedCommand, wrappedTarget,
                    EffectiveChannelDc(new AbilityData(wrapped.Data, heal)), pool, row, "castThroughNamedWrapper", 1))
                    yield return step;
            }
            finally { direct.Hidden = false; }
        }

        private IEnumerable<object> ObserveReplacementOfDirectGrant(bool publicWrapper)
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var owner = Game.Instance.Player.MainCharacter.Value;
            var oracle = Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099");
            Level(owner, oracle, 2);
            if (owner.Descriptor.Progression.CharacterLevel % 2 != 0) Level(owner, oracle, 1);
            owner.Stats.Charisma.BaseValue = 18;
            var source = Blueprint<BlueprintFeature>(TurnChannelFixture.ReplacementOnlySource);
            var wrapper = Blueprint<BlueprintAbility>(TurnChannelFixture.ScopedWrapper);
            var heal = Blueprint<BlueprintAbility>(TurnChannelFixture.OracleHeal);
            var harm = Blueprint<BlueprintAbility>("0013d37dd8b247b496cfe4c5853e4cf6");
            var pool = heal.GetComponent<AbilityResourceLogic>().RequiredResource;
            var namedFact = Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission);
            var wrapperFact = publicWrapper ? Blueprint<BlueprintFeature>(TurnChannelFixture.PublicDirectPermission) : namedFact;
            owner.Descriptor.AddFact(source);
            owner.Descriptor.Resources.Restore(pool);
            var named = publicWrapper ? owner.Descriptor.AddFact(namedFact) : null;
            var row = new JObject { ["publicWrapper"] = publicWrapper, ["namedFact"] = namedFact.AssetGuid,
                ["wrapperFact"] = wrapperFact.AssetGuid,
                ["directGrantRemoved"] = owner.Descriptor.Abilities.GetAbility(heal) == null,
                ["withoutWrapperFact"] = SelectOracleTurn(owner, oracle, false, source, wrapper) };
            result["rejectedSibling"] = row;
            if (named != null) owner.Descriptor.RemoveFact(named);
            var held = owner.Descriptor.AddFact(wrapperFact);
            row["withWrapperFact"] = SelectOracleTurn(owner, oracle, true, source, wrapper);
            var learned = owner.Descriptor.Abilities.GetAbility(wrapper);
            var child = wrapper.GetComponent<AbilityVariants>().Variants
                .SingleOrDefault(ability => ability.AssetGuid == DeriveWitnessForm(harm, pool, wrapper));
            if (!(bool)row["directGrantRemoved"] || (bool?)row["withoutWrapperFact"]["selectable"] != false ||
                (bool?)row["withWrapperFact"]["selected"] != true || learned == null || child == null)
            {
                problems.Add("The remaining wrapper did not qualify through its own declared scope.");
                yield break;
            }
            var target = SpawnNative(Skeleton, "RemainingWrapperDenial", NearCaster(owner, 3f, 0f));
            yield return null;
            var command = new AbilityData(learned.Data, child);
            owner.Descriptor.RemoveFact(held);
            named = publicWrapper ? owner.Descriptor.AddFact(namedFact) : null;
            try
            {
                var denied = new JArray();
                foreach (var step in ObserveTurnChoices(owner, pool, denied, reselect: true)) yield return step;
                row["withoutWrapperFactChoices"] = denied;
                if (denied.Count != 0) problems.Add("The surviving wrapper borrowed the former direct scope.");
                foreach (var step in ObserveDeniedTurn(owner, command, target, pool, row, "withoutWrapperFactCommand"))
                    yield return step;
            }
            finally
            {
                if (named != null) owner.Descriptor.RemoveFact(named);
                owner.Descriptor.AddFact(wrapperFact);
            }
            var choices = new JArray();
            foreach (var step in ObserveTurnChoices(owner, pool, choices, reselect: true)) yield return step;
            row["withWrapperFactChoices"] = choices;
            if (choices.Count != 1 || (string)choices[0]["ability"] != child.AssetGuid)
                problems.Add("The separately authorized wrapper did not have its own usable choice.");
            foreach (var step in CastAndRecordDc(owner, command, target, EffectiveChannelDc(new AbilityData(learned.Data, heal)),
                pool, row, "wrapperCast", 1)) yield return step;
        }

        private IEnumerable<object> ObserveMovedWrapperBesidePublicParent()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var owner = Game.Instance.Player.MainCharacter.Value;
            bool spiritWarden = mode == "provider-v24-spirit-warden-reparented-wrapper";
            bool unlisted = TurnChannelFixture.IsUnlistedSecondaryWrapperControl(mode);
            var oracle = Blueprint<BlueprintCharacterClass>(spiritWarden
                ? "6b1d00511e824f0fbc27ec8f54b8edb2" : "32c02466b2364c8a906e6e4761175099");
            Level(owner, oracle, 2);
            if (owner.Descriptor.Progression.CharacterLevel % 2 != 0) Level(owner, oracle, 1);
            owner.Stats.Charisma.BaseValue = 18;
            owner.Stats.Wisdom.BaseValue = 18;
            var source = Blueprint<BlueprintFeature>(TurnChannelFixture.TwoWrappersGrant);
            var heal = Blueprint<BlueprintAbility>(unlisted ? TurnChannelFixture.UnlistedPairHeal :
                spiritWarden ? TurnChannelFixture.SpiritWardenPositive : TurnChannelFixture.OracleHeal);
            var harm = spiritWarden ? heal : Blueprint<BlueprintAbility>(unlisted ? TurnChannelFixture.UnlistedPairHarm :
                "0013d37dd8b247b496cfe4c5853e4cf6");
            var pool = heal.GetComponent<AbilityResourceLogic>().RequiredResource;
            var replacement = Blueprint<BlueprintAbility>(TurnChannelFixture.ReplacementWrapper);
            var parent = source.GetComponent<AddFacts>().Facts.OfType<BlueprintAbility>()
                .Single(ability => ability != heal && ability != replacement);
            var removed = Blueprint<BlueprintAbility>(TurnChannelFixture.ScopedWrapper);
            var publicFact = Blueprint<BlueprintFeature>(TurnChannelFixture.PublicDirectPermission);
            var namedFact = Blueprint<BlueprintFeature>(TurnChannelFixture.ReviewPermission);
            owner.Descriptor.AddFact(source);
            owner.Descriptor.Resources.Restore(pool);
            var publicGrant = owner.Descriptor.Abilities.GetAbility(parent);
            var replacementGrant = owner.Descriptor.Abilities.GetAbility(replacement);
            var directGrant = owner.Descriptor.Abilities.GetAbility(heal);
            bool earlyParent = mode == "provider-v23-reparented-wrapper-before-public-with-direct";
            bool originalParentRetained = mode == "provider-v27-unlisted-unowned-original-parent";
            bool reparentedBeforeRegister = unlisted && !originalParentRetained || spiritWarden || earlyParent;
            bool reparented = reparentedBeforeRegister || mode.StartsWith("provider-v20-", StringComparison.Ordinal);
            bool expectDirect = earlyParent || mode == "provider-v20-reparented-wrapper-with-direct";
            var row = new JObject { ["publicWrapper"] = parent.AssetGuid, ["replacementWrapper"] = replacement.AssetGuid,
                ["donorParent"] = heal.Parent.AssetGuid, ["directAcquired"] = directGrant != null,
                ["oldWrapperRemoved"] = owner.Descriptor.Abilities.GetAbility(removed) == null,
                ["reparentBeforeRegister"] = reparentedBeforeRegister,
                ["donorParentIsPublicWrapper"] = heal.Parent == parent,
                ["nativeDonor"] = heal.AssetGuid, ["pool"] = pool.AssetGuid };
            result["rejectedSibling"] = row;
            if (unlisted)
            {
                row["baseSourceAbsent"] = !owner.Descriptor.HasFact(Blueprint<BlueprintFeature>(TurnChannelFixture.UnlistedPairSource));
                row["baseRequirementAbsent"] = !owner.Descriptor.HasFact(Blueprint<BlueprintFeature>(TurnChannelFixture.ThirdPermission));
                row["donorNamedBase"] = mode == "provider-v25-unlisted-base-donor-named-secondary-wrappers";
                row["publicBase"] = mode == "provider-v26-unlisted-public-base-wrapper";
                if (!(bool)row["baseSourceAbsent"] || !(bool)row["baseRequirementAbsent"])
                    problems.Add("The secondary fixture acquired the corroborating base source or its unrelated requirement.");
            }
            if (mode == "provider-v21-wrapper-also-declared-by-unowned-feature" || mode == "provider-v22-wrapper-on-unowned-paired-feature" ||
                mode == "provider-v26-unlisted-with-unowned-wrapper-declaration" ||
                mode == "provider-v27-unlisted-unowned-original-parent")
            {
                var unrelated = Blueprint<BlueprintFeature>(TurnChannelFixture.UnownedHarmGrant);
                row["unownedOtherFeature"] = unrelated.AssetGuid;
                row["unownedFeatureGrantsExactReplacement"] = !owner.Descriptor.HasFact(unrelated) &&
                    unrelated.GetComponents<AddFacts>().Any(grant => grant.Facts.Contains(replacement));
                if (!(bool)row["unownedFeatureGrantsExactReplacement"])
                    problems.Add("The independent declaration did not remain on an unowned feature granting the exact replacement.");
                if (mode == "provider-v22-wrapper-on-unowned-paired-feature")
                {
                    row["unownedFeatureAlsoGrantsNativeHarm"] = unrelated.GetComponents<AddFacts>()
                        .Any(grant => grant.Facts.Contains(harm.Parent));
                    if (!(bool)row["unownedFeatureAlsoGrantsNativeHarm"])
                        problems.Add("The unowned fixture did not also grant the original harm wrapper.");
                }
            }
            if (publicGrant == null || replacementGrant == null || !(bool)row["oldWrapperRemoved"] ||
                heal.Parent != (reparented ? replacement : parent) || (directGrant != null) != expectDirect)
            {
                problems.Add("The two-wrapper fixture did not retain its actual public and replacement roots.");
                yield break;
            }

            var held = owner.Descriptor.AddFact(namedFact);
            row["namedPicker"] = SelectOracleTurn(owner, oracle, false, source, replacement);
            owner.Descriptor.RemoveFact(held);
            held = owner.Descriptor.AddFact(publicFact);
            row["publicPicker"] = SelectOracleTurn(owner, oracle, true, source, parent);
            owner.Descriptor.RemoveFact(held);
            if ((bool?)row["namedPicker"]["selectable"] != true || (bool?)row["publicPicker"]["selected"] != true)
                problems.Add("A wrapper lost its independent normal selection permission.");

            foreach (var scope in new[] { (Key: "public", Root: parent, Other: replacement, Permission: publicFact),
                                          (Key: "named", Root: replacement, Other: parent, Permission: namedFact) })
            {
                var root = owner.Descriptor.Abilities.GetAbility(scope.Root);
                var other = owner.Descriptor.Abilities.GetAbility(scope.Other);
                var child = root.Blueprint.GetComponent<AbilityVariants>().Variants.SingleOrDefault(ability =>
                    ability.AssetGuid == DeriveWitnessForm(harm, pool, scope.Root));
                var otherChild = other.Blueprint.GetComponent<AbilityVariants>().Variants.SingleOrDefault(ability =>
                    ability.AssetGuid == DeriveWitnessForm(harm, pool, scope.Other));
                if (child == null || otherChild == null)
                {
                    problems.Add("A verified wrapper lacks its own Turn definition.");
                    yield break;
                }
                var right = owner.Descriptor.AddFact(scope.Permission);
                var target = SpawnNative(Skeleton, "ScopedWrapper_" + scope.Key, NearCaster(owner, 3f, 0f));
                yield return null;
                bool directWasHidden = directGrant?.Hidden ?? false;
                try
                {
                    if (directGrant != null) directGrant.Hidden = true;
                    root.Hidden = true;
                    var deniedChoices = new JArray();
                    foreach (var step in ObserveTurnChoices(owner, pool, deniedChoices, reselect: true)) yield return step;
                    row[scope.Key + "OtherWrapperChoices"] = deniedChoices;
                    if (deniedChoices.Count != 0) problems.Add("The other wrapper borrowed this scope's requirement.");
                    foreach (var step in ObserveDeniedTurn(owner, new AbilityData(other.Data, otherChild), target,
                        pool, row, scope.Key + "DeniedOtherWrapper")) yield return step;
                    root.Hidden = false;
                    other.Hidden = true;
                    var allowedChoices = new JArray();
                    foreach (var step in ObserveTurnChoices(owner, pool, allowedChoices, reselect: true)) yield return step;
                    row[scope.Key + "Choices"] = allowedChoices;
                    if (allowedChoices.Count != 1 || (string)allowedChoices[0]["ability"] != child.AssetGuid)
                        problems.Add("The owner's verified wrapper did not expose exactly its own choice.");
                    foreach (var step in CastAndRecordDc(owner, new AbilityData(root.Data, child), target,
                        EffectiveChannelDc(new AbilityData(root.Data, heal)), pool, row, scope.Key + "Cast", 1)) yield return step;
                }
                finally
                {
                    if (directGrant != null) directGrant.Hidden = directWasHidden;
                    root.Hidden = false;
                    other.Hidden = false;
                    owner.Descriptor.RemoveFact(right);
                }
            }
            if (directGrant != null)
            {
                var target = SpawnNative(Skeleton, "ReparentedDirectSibling", NearCaster(owner, 3f, 0f));
                yield return null;
                var direct = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(DeriveWitnessForm(harm, pool, null));
                if (direct == null)
                {
                    problems.Add("The public direct sibling has no registered Turn definition.");
                    yield break;
                }
                var heldNamed = owner.Descriptor.AddFact(namedFact);
                try
                {
                    publicGrant.Hidden = replacementGrant.Hidden = true;
                    foreach (var step in ObserveDeniedTurn(owner, new AbilityData(direct, owner.Descriptor),
                        target, pool, row, "directWithOnlyNamedFact")) yield return step;
                }
                finally { owner.Descriptor.RemoveFact(heldNamed); }

                var heldPublic = owner.Descriptor.AddFact(publicFact);
                try
                {
                    var choices = new JArray();
                    var actions = new List<AbilityData>();
                    foreach (var step in ObserveTurnChoices(owner, pool, choices, reselect: true, actions: actions))
                        yield return step;
                    row["directWithPublicFact"] = choices;
                    if (actions.Count != 1 || actions[0].Blueprint != direct)
                        problems.Add("The additional native direct grant did not retain the public permission.");
                    else
                        foreach (var step in CastAndRecordDc(owner, actions[0], target, EffectiveChannelDc(directGrant.Data),
                            pool, row, "directPublicCast", 1)) yield return step;
                }
                finally
                {
                    publicGrant.Hidden = replacementGrant.Hidden = false;
                    owner.Descriptor.RemoveFact(heldPublic);
                }
            }
        }

        private void ObserveReleasedPinMembership(BlueprintAbility action, JObject row)
        {
            var native = Blueprint<BlueprintFeature>(ChannelResistance);
            var cotw = AppDomain.CurrentDomain.GetAssemblies().Single(value => value.GetName().Name == "CallOfTheWild");
            var engine = cotw.GetType("CallOfTheWild.ChannelEnergyEngine", true);
            var cotwLists = ((IEnumerable<BlueprintUnitFact>)engine.GetField("channel_resistances", Any).GetValue(null))
                .SelectMany(fact => fact.ComponentsArray
                    .Where(component => component.GetType().Name == "SavingThrowBonusAgainstSpecificSpells" ||
                        component.GetType().Name == "ContextSavingThrowBonusAgainstSpecificSpells")
                    .Select(component => new JObject { ["fact"] = fact.AssetGuid, ["holder"] = component.name,
                        ["count"] = ListAbilities(component, "Spells").Count(ability => ability == action) })).ToArray();
            var nativeLists = native.ComponentsArray.Where(component => component.GetType().Name ==
                "SavingThrowBonusAgainstSpecificSpells").Select(component =>
                    ListAbilities(component, "Spells").Count(ability => ability == action)).ToArray();
            row["nativeResistanceMembership"] = new JArray(nativeLists);
            row["cotwResistanceMembership"] = new JArray(cotwLists);
            if (nativeLists.Sum() != 1 || cotwLists.Length == 0 || cotwLists.Any(list => (int)list["count"] != 1))
                problems.Add("The executable released pin did not have exact native and CotW resistance membership.");
        }
    }
}
