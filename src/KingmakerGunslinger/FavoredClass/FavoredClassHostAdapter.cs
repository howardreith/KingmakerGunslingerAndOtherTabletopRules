using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Compatibility;

namespace KingmakerGunslinger.FavoredClass
{
    /// <summary>Live reflection handles for a ready host. Never persisted.</summary>
    internal sealed class FavoredClassHostHandles
    {
        internal FavoredClassHostHandles(FavoredClassHostDecision decision,
            FavoredClassHostDecision gunslingerDecision,
            FavoredClassHostObservation binary, FavoredClassHostReadinessObservation readiness,
            IDictionary bonusSelections, BlueprintFeatureSelection gunslingerSelection,
            Type prerequisiteRaceType, FieldInfo prerequisiteRaceField,
            BlueprintFeature genericHitPoint, BlueprintFeature genericSkillFull,
            BlueprintFeature genericSkillPartial, FavoredClassHostDecision raceDecision = null)
        {
            Decision = decision;
            RaceDecision = raceDecision ?? decision;
            GunslingerDecision = gunslingerDecision;
            Binary = binary;
            Readiness = readiness;
            _bonusSelections = bonusSelections;
            GunslingerSelection = gunslingerSelection;
            PrerequisiteRaceType = prerequisiteRaceType;
            PrerequisiteRaceField = prerequisiteRaceField;
            GenericHitPoint = genericHitPoint;
            GenericSkillFull = genericSkillFull;
            GenericSkillPartial = genericSkillPartial;
        }

        private readonly IDictionary _bonusSelections;

        /// <summary>Host-wide decision: binary gate plus complete initialization.</summary>
        internal FavoredClassHostDecision Decision { get; private set; }

        /// <summary>
        /// Whether the Mostly Human access can use the host. It is the host-wide decision, except on a build that is
        /// not the reference pair: there a changed bonus does not concern it.
        /// </summary>
        internal FavoredClassHostDecision RaceDecision { get; private set; }

        /// <summary>Gunslinger favored-class entry decision (scan, identity, shape).</summary>
        internal FavoredClassHostDecision GunslingerDecision { get; private set; }
        internal FavoredClassHostObservation Binary { get; private set; }
        internal FavoredClassHostReadinessObservation Readiness { get; private set; }
        internal BlueprintFeatureSelection GunslingerSelection { get; private set; }
        internal Type PrerequisiteRaceType { get; private set; }
        internal FieldInfo PrerequisiteRaceField { get; private set; }
        internal BlueprintFeature GenericHitPoint { get; private set; }
        internal BlueprintFeature GenericSkillFull { get; private set; }
        internal BlueprintFeature GenericSkillPartial { get; private set; }

        /// <summary>Every scanned class GUID with its host bonus selection.</summary>
        internal IEnumerable<KeyValuePair<string, BlueprintFeatureSelection>> BonusSelections
        {
            get
            {
                if (_bonusSelections == null)
                    yield break;
                foreach (DictionaryEntry entry in _bonusSelections)
                    yield return new KeyValuePair<string, BlueprintFeatureSelection>(
                        entry.Key as string, entry.Value as BlueprintFeatureSelection);
            }
        }

        /// <summary>The host's per-class bonus selection, or null when not scanned.</summary>
        internal BlueprintFeatureSelection BonusSelectionFor(string classGuid)
        {
            if (_bonusSelections == null || string.IsNullOrEmpty(classGuid) ||
                !_bonusSelections.Contains(classGuid))
                return null;
            return _bonusSelections[classGuid] as BlueprintFeatureSelection;
        }
    }

    /// <summary>The host as the combined archetype may use it, decided apart from the bonuses.</summary>
    internal sealed class FavoredClassStackHost
    {
        internal FavoredClassStackHost(FavoredClassHostDecision decision, Assembly assembly)
        {
            Decision = decision;
            Assembly = assembly;
        }

        internal FavoredClassHostDecision Decision { get; private set; }

        /// <summary>The assembly the decision is about, or null when it is not ready.</summary>
        internal Assembly Assembly { get; private set; }
    }

    /// <summary>
    /// Reflection-only resolution of the optional Favored Class host. It
    /// reads the live mods, assembly identities, member shapes, method bodies
    /// and static fields; it executes no host method. Host statics are read
    /// only after <c>Main.library</c> is observed non-null, because reading
    /// any <c>Core</c> static runs <c>Core</c>'s type initializer, which
    /// dereferences that library.
    /// </summary>
    internal static class FavoredClassHostAdapter
    {
        private const BindingFlags AnyStatic =
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags AnyInstance =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>One look at the loaded host and its dependency, shared by the separate decisions.</summary>
        private sealed class Inspection
        {
            internal readonly FavoredClassHostObservation Observed = new FavoredClassHostObservation();
            internal Assembly Host;
            internal Type PrerequisiteRace, Core, Main;
            internal FieldInfo RaceField;
        }

        private static Inspection Inspect(ModContext context)
        {
            var result = new Inspection();
            FavoredClassHostObservation observed = result.Observed;
            LiveProvider host = OptionalProvider.Observe(FavoredClassHostContract.HostModId),
                cotw = OptionalProvider.Observe(ProviderBuild.CallOfTheWild);
            observed.HostState = host.State;
            observed.HostProblem = host.Problem;
            observed.HostModVersion = host.Version;
            observed.CallOfTheWildState = cotw.State;
            observed.CallOfTheWildProblem = cotw.Problem;
            if (host.Build != null)
            {
                observed.HostAssemblyName = host.Assembly.GetName().Name;
                observed.HostModuleVersionId = host.Build.ModuleVersionId;
                observed.HostFileSha256 = host.Build.Sha256;
            }
            if (cotw.Build != null)
            {
                observed.CallOfTheWildModuleVersionId = cotw.Build.ModuleVersionId;
                observed.CallOfTheWildFileSha256 = cotw.Build.Sha256;
            }
            if (!host.IsReady || !cotw.IsReady) return result;

            result.Host = host.Assembly;
            result.Core = host.Assembly.GetType(FavoredClassHostContract.CoreTypeName, false, false);
            result.Main = host.Assembly.GetType(FavoredClassHostContract.MainTypeName, false, false);
            result.PrerequisiteRace = host.Assembly.GetType(
                FavoredClassHostContract.PrerequisiteRaceTypeName, false, false);
            // Each route has its own members, so one that only our bonuses use cannot refuse another route.
            observed.MissingSharedMember = Members(() => CheckSharedMembers(result.Core, result.Main));
            observed.MissingRaceMember = Members(() =>
            {
                result.RaceField = result.PrerequisiteRace == null ? null : result.PrerequisiteRace.GetField("race", AnyInstance);
                return CheckRaceMembers(result.PrerequisiteRace, result.RaceField, observed);
            });
            MethodInfo postfix = null;
            observed.MissingMember = Members(() => CheckRewardMembers(result.Core, result.Main, cotw.Assembly.GetType(
                FavoredClassHostContract.FullRankPrerequisiteTypeName, false, false), observed, out postfix));
            ProviderContract contract = ProviderContract.Of(host.Assembly, cotw.Assembly);
            bool reference = FavoredClassHostContract.IsReferencePair(observed);
            observed.LoadHookProblem = Members(() => LoadHookProblem(context,
                reference ? postfix : contract.Reviewed(ProviderContract.LoadPostfix)));
            if (!reference)
                // Another build: compare what the code does. The reference pair keeps its own checks above.
                foreach (string requirement in FavoredClassHostContract.RewardRequirements
                    .Concat(FavoredClassHostContract.StackRequirements).Distinct())
                    observed.Behavior[requirement] = contract.Problem(requirement);
            return result;
        }

        /// <summary>
        /// The host starts from the game's own load, and needs what Call of the Wild added there before it. When our own
        /// class came too late for its scan, the live menus say so.
        /// </summary>
        private static string LoadHookProblem(ModContext context, MethodInfo postfix)
        {
            MethodInfo target = typeof(LibraryScriptableObject).GetMethod("LoadDictionary", AnyInstance, null, Type.EmptyTypes, null);
            return EffectiveHook.Problem(context.Harmony, target, postfix, false, FavoredClassHostContract.HostModId) ??
                EffectiveHook.OrderProblem(context.Harmony, target, postfix, ProviderBuild.CallOfTheWild);
        }

        /// <summary>A member that cannot be read, or that exists twice, is a missing one.</summary>
        private static string Members(Func<string> check)
        {
            try { return check(); }
            catch (AmbiguousMatchException) { return "ambiguous-member"; }
            catch (Exception exception) { return "unreadable-member:" + exception.GetType().Name; }
        }

        /// <summary>
        /// The host for the combined archetype, from its own evidence. A refused bonus does not refuse it; an
        /// initialization the two share does.
        /// </summary>
        internal static FavoredClassStackHost ResolveStack(ModContext context)
        {
            Inspection found = Inspect(context);
            FavoredClassHostDecision decision = FavoredClassHostContract.EvaluateStack(found.Observed);
            if (decision.IsReady)
            {
                var readiness = new FavoredClassHostReadinessObservation();
                ReadShared(found, readiness);
                decision = FavoredClassHostContract.EvaluateStackReadiness(decision, readiness);
            }
            return new FavoredClassStackHost(decision, decision.IsReady ? found.Host : null);
        }

        /// <summary>
        /// What every route shares: the host works on the game's own library and has finished, which its last own object in
        /// that library shows. Core's own initializer needs the library, so nothing reads Core before it is there.
        /// </summary>
        private static void ReadShared(Inspection found, FavoredClassHostReadinessObservation readiness)
        {
            object library = ReadStatic(found.Main, FavoredClassHostContract.LibraryField);
            readiness.LibraryAssigned = library != null;
            readiness.LibraryIsLive = library != null && ReferenceEquals(library, BlueprintBootstrap.Library);
            var last = !readiness.LibraryIsLive ? null :
                ReadStatic(found.Core, FavoredClassHostContract.PrestigiousSpellcasterField) as BlueprintScriptableObject;
            readiness.CoreLoadCompleted = last != null;
            readiness.CompletionIsLive = Owned(last, FavoredClassHostContract.PrestigiousSpellcasterGuid);
        }

        internal static FavoredClassHostHandles Resolve(ModContext context, string gunslingerClassGuid)
        {
            Inspection found = Inspect(context);
            FavoredClassHostObservation observed = found.Observed;
            Type core = found.Core;

            FavoredClassHostDecision decision = FavoredClassHostContract.EvaluateBinary(observed);
            FavoredClassHostDecision raceDecision = FavoredClassHostContract.EvaluateRaceRoute(observed);
            if (!decision.IsReady && !raceDecision.IsReady)
                return new FavoredClassHostHandles(decision, decision, observed, null, null, null,
                    null, null, null, null, null, raceDecision);

            var readiness = new FavoredClassHostReadinessObservation
            {
                GunslingerClassGuid = gunslingerClassGuid
            };
            ReadShared(found, readiness);
            IDictionary bonusMap = null;
            BlueprintFeatureSelection gunslingerSelection = null;
            BlueprintFeature hitPoint = null;
            BlueprintFeature skillFull = null;
            BlueprintFeature skillPartial = null;
            bool finished = readiness.CoreLoadCompleted && readiness.CompletionIsLive;
            // The Mostly Human access finds its prerequisites without the menus, and only names them by these. So whatever
            // cannot be read from here on declines our bonuses, and nothing else.
            if (finished)
                readiness.RewardProblem = Members(() =>
                {
                    bonusMap = ReadStatic(core, FavoredClassHostContract.BonusSelectionMapField) as IDictionary;
                    return null;
                });
            if (finished && decision.IsReady && readiness.RewardProblem == null) readiness.RewardProblem = Members(() =>
            {
                var favoredClassSelection = ReadStatic(core,
                    FavoredClassHostContract.FavoredClassSelectionField) as BlueprintFeatureSelection;
                readiness.FavoredClassSelectionPresent = favoredClassSelection != null;
                var progressionMap = ReadStatic(core,
                    FavoredClassHostContract.ProgressionMapField) as IDictionary;
                hitPoint = ReadFavoredFeature(core, FavoredClassHostContract.FavoredHitPointsField,
                    "full");
                skillFull = ReadFavoredFeature(core, FavoredClassHostContract.FavoredSkillField,
                    "full");
                skillPartial = ReadFavoredFeature(core, FavoredClassHostContract.FavoredSkillField,
                    "partial");
                gunslingerSelection = ReadGunslinger(readiness, progressionMap, bonusMap, favoredClassSelection,
                    hitPoint, skillFull, skillPartial);
                if (!FavoredClassHostContract.IsReferencePair(observed))
                    readiness.GraphProblem = GraphProblem(progressionMap, bonusMap, gunslingerClassGuid, favoredClassSelection,
                        hitPoint, skillFull, skillPartial);
                return null;
            });
            FavoredClassHostDecision hostDecision =
                FavoredClassHostContract.EvaluateHost(decision, readiness);
            raceDecision = FavoredClassHostContract.EvaluateRaceHost(raceDecision, readiness);
            FavoredClassHostDecision gunslingerDecision =
                FavoredClassHostContract.EvaluateGunslinger(hostDecision, readiness);
            return new FavoredClassHostHandles(hostDecision, gunslingerDecision, observed, readiness,
                hostDecision.IsReady || raceDecision.IsReady ? bonusMap : null,
                gunslingerDecision.IsReady ? gunslingerSelection : null,
                found.PrerequisiteRace, found.RaceField, hitPoint, skillFull, skillPartial, raceDecision);
        }

        /// <summary>
        /// Our own class in the host: its row in both maps, each the library's own object, and one bonus menu at every
        /// level from 1 to 20. It says nothing about any other class.
        /// </summary>
        private static BlueprintFeatureSelection ReadGunslinger(FavoredClassHostReadinessObservation readiness,
            IDictionary progressions, IDictionary selections, BlueprintFeatureSelection choice, params BlueprintFeature[] generic)
        {
            string guid = readiness.GunslingerClassGuid;
            var progression = progressions == null || !progressions.Contains(guid) ? null : progressions[guid] as BlueprintProgression;
            var selection = selections == null || !selections.Contains(guid) ? null : selections[guid] as BlueprintFeatureSelection;
            readiness.GunslingerProgressionGuid = progression == null ? null : progression.AssetGuid;
            readiness.GunslingerBonusSelectionGuid = selection == null ? null : selection.AssetGuid;
            readiness.GunslingerRowsOwned = Owned(progression) && Owned(selection);
            readiness.GunslingerProgressionOffered = progression != null && choice != null &&
                choice.AllFeatures.Count(value => ReferenceEquals(value, progression)) == 1;
            LevelEntry[] entries = progression == null || progression.LevelEntries == null ? new LevelEntry[0] : progression.LevelEntries;
            readiness.GunslingerProgressionLevels = entries.Length;
            readiness.GunslingerLevelsGrantBonusSelection = selection != null &&
                entries.All(entry => entry != null && entry.Features != null &&
                    entry.Features.Count(value => ReferenceEquals(value, selection)) == 1) &&
                entries.Select(entry => entry.Level).OrderBy(value => value).SequenceEqual(
                    Enumerable.Range(1, FavoredClassHostContract.BaseClassProgressionLevels));
            Func<BlueprintFeature, bool> offered = value => value != null && selection != null &&
                selection.AllFeatures.Count(leaf => ReferenceEquals(leaf, value)) == 1;
            readiness.GenericHitPointLeafPresent = offered(generic[0]);
            readiness.GenericSkillLeavesPresent = offered(generic[1]) && offered(generic[2]);
            return selection;
        }

        /// <summary>The object that a save or another mod finds under its GUID.</summary>
        private static bool Owned(BlueprintScriptableObject blueprint)
        {
            BlueprintScriptableObject known;
            return blueprint != null && blueprint.AssetGuid != null && BlueprintBootstrap.Library.BlueprintsByAssetId
                .TryGetValue(blueprint.AssetGuid, out known) && ReferenceEquals(known, blueprint);
        }

        private static bool Owned(BlueprintScriptableObject blueprint, string guid)
        {
            return Owned(blueprint) && blueprint.AssetGuid == guid;
        }

        /// <summary>32 hexadecimal digits, the only form an identity can be derived from.</summary>
        private static bool IsGuid(string value)
        {
            return value != null && value.Length == 32 && value.All(Uri.IsHexDigit);
        }

        /// <summary>
        /// The live objects of a build that is not the reference pair: every class but ours with the progression and bonus
        /// menu the host derives from its GUID, then the shared menus and choices under their fixed identities and with
        /// their own number of ranks, each the library's own object.
        /// </summary>
        private static string GraphProblem(IDictionary progressions, IDictionary selections, string gunslinger,
            BlueprintFeatureSelection choice, BlueprintFeature hitPoint, BlueprintFeature skill, BlueprintFeature partOfSkill)
        {
            if (progressions == null || selections == null || progressions.Count == 0) return "class maps";
            var classes = new HashSet<string>(StringComparer.Ordinal);
            foreach (object key in progressions.Keys.Cast<object>().Concat(selections.Keys.Cast<object>()))
            {
                var guid = key as string;
                if (guid == gunslinger || guid != null && !classes.Add(guid)) continue;
                if (!IsGuid(guid) || !progressions.Contains(guid) || !selections.Contains(guid) ||
                    !Owned(progressions[guid] as BlueprintScriptableObject, FavoredClassHostContract.ExpectedProgressionGuid(guid)) ||
                    !Owned(selections[guid] as BlueprintScriptableObject,
                        FavoredClassHostContract.ExpectedBonusSelectionGuid(guid)))
                    return "class " + (guid ?? "<null>");
            }
            return !Owned(choice, FavoredClassDependencyPolicy.FavoredClassChoiceGuid) ? "shared favored-class-choice" :
                !Owned(hitPoint, FavoredClassHostContract.HitPointGuid) || hitPoint.Ranks != 20 ? "shared hit-point" :
                !Owned(skill, FavoredClassHostContract.SkillGuid) || skill.Ranks != 10 ? "shared skill-rank" :
                !Owned(partOfSkill, FavoredClassHostContract.PartOfSkillGuid) || partOfSkill.Ranks != 10 ? "shared part-of-skill-rank" : null;
        }

        /// <summary>The library and the last thing the host's own load assigns.</summary>
        private static string CheckSharedMembers(Type core, Type main)
        {
            if (core == null || main == null) return "required-types";
            return MissingStatic(main, FavoredClassHostContract.LibraryField, typeof(LibraryScriptableObject)) ??
                MissingStatic(core, FavoredClassHostContract.PrestigiousSpellcasterField, typeof(BlueprintFeatureSelection));
        }

        private static string CheckRaceMembers(Type prerequisiteRace, FieldInfo raceField, FavoredClassHostObservation observed)
        {
            if (prerequisiteRace == null) return "required-types";
            if (raceField == null || raceField.FieldType != typeof(BlueprintRace)) return "PrerequisiteRace.race";
            if (!typeof(Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite).IsAssignableFrom(prerequisiteRace))
                return "PrerequisiteRace base type";
            MethodInfo check = Check(prerequisiteRace);
            if (check == null || check.ReturnType != typeof(bool) || check.DeclaringType != prerequisiteRace)
                return "PrerequisiteRace.Check";
            observed.MethodIlSha256[FavoredClassHostContract.PrerequisiteRaceCheckKey] = IlSha256(check);
            return null;
        }

        private static MethodInfo Check(Type prerequisite)
        {
            return prerequisite.GetMethod("Check", AnyInstance, null,
                new[] { typeof(FeatureSelectionState), typeof(UnitDescriptor), typeof(LevelUpState) }, null);
        }

        /// <summary>What only our own bonuses use.</summary>
        private static string CheckRewardMembers(Type core, Type main, Type fullRank, FavoredClassHostObservation observed,
            out MethodInfo postfix)
        {
            postfix = null;
            if (observed.MissingSharedMember != null) return observed.MissingSharedMember;
            if (observed.MissingRaceMember != null) return observed.MissingRaceMember;
            if (fullRank == null) return "required-types";
            string missing =
                MissingStatic(core, FavoredClassHostContract.ProgressionMapField,
                    typeof(Dictionary<string, BlueprintProgression>)) ??
                MissingStatic(core, FavoredClassHostContract.BonusSelectionMapField,
                    typeof(Dictionary<string, BlueprintFeatureSelection>)) ??
                MissingStatic(core, FavoredClassHostContract.FavoredClassSelectionField,
                    typeof(BlueprintFeatureSelection));
            if (missing != null)
                return missing;
            FieldInfo favoredHp = core.GetField(FavoredClassHostContract.FavoredHitPointsField, AnyStatic);
            FieldInfo favoredSkill = core.GetField(FavoredClassHostContract.FavoredSkillField, AnyStatic);
            if (favoredHp == null || favoredSkill == null || favoredHp.FieldType != favoredSkill.FieldType ||
                favoredHp.FieldType.GetField("full", AnyInstance) == null ||
                favoredHp.FieldType.GetField("partial", AnyInstance) == null)
                return "Core.FavoredClassFeature";

            MethodInfo fullRankCheck = Check(fullRank);
            MethodInfo load = core.GetMethod("load", AnyStatic, null, Type.EmptyTypes, null);
            MethodInfo add = core.GetMethod("addFavoredClassBonus", AnyStatic, null,
                new[] { typeof(BlueprintFeature), typeof(BlueprintFeature),
                    typeof(BlueprintCharacterClass[]), typeof(int), typeof(BlueprintRace[]) }, null);
            MethodInfo custom = core.GetMethod("loadCustomFeature", AnyStatic, null,
                new[] { typeof(string) }, null);
            Type patch = main.GetNestedType("LibraryScriptableObject_LoadDictionary_Patch", AnyStatic);
            postfix = patch == null ? null : patch.GetMethod("Postfix", AnyStatic);
            if (fullRankCheck == null)
                return "PrerequisiteFeatureFullRank.Check";
            if (load == null || add == null || custom == null || postfix == null)
                return "Core lifecycle methods";
            observed.MethodIlSha256[FavoredClassHostContract.FullRankCheckKey] = IlSha256(fullRankCheck);
            observed.MethodIlSha256[FavoredClassHostContract.CoreLoadKey] = IlSha256(load);
            observed.MethodIlSha256[FavoredClassHostContract.AddFavoredClassBonusKey] = IlSha256(add);
            observed.MethodIlSha256[FavoredClassHostContract.LoadCustomFeatureKey] = IlSha256(custom);
            observed.MethodIlSha256[FavoredClassHostContract.LoadDictionaryPostfixKey] = IlSha256(postfix);
            return null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string MissingStatic(Type type, string name, Type expected)
        {
            FieldInfo field = type.GetField(name, AnyStatic);
            return field == null || field.FieldType != expected ? type.Name + "." + name : null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static object ReadStatic(Type type, string name)
        {
            FieldInfo field = type == null ? null : type.GetField(name, AnyStatic);
            return field == null ? null : field.GetValue(null);
        }

        private static BlueprintFeature ReadFavoredFeature(Type core, string field, string member)
        {
            object feature = ReadStatic(core, field);
            if (feature == null)
                return null;
            FieldInfo value = feature.GetType().GetField(member, AnyInstance);
            return value == null ? null : value.GetValue(feature) as BlueprintFeature;
        }

        internal static string IlSha256(MethodInfo method)
        {
            MethodBody body = method == null ? null : method.GetMethodBody();
            byte[] il = body == null ? null : body.GetILAsByteArray();
            if (il == null)
                return null;
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(il)).Replace("-", string.Empty)
                    .ToLowerInvariant();
        }
    }
}
