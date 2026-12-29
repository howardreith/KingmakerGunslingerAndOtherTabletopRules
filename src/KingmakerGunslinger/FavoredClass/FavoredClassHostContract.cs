using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KingmakerGunslinger.Compatibility;

namespace KingmakerGunslinger.FavoredClass
{
    /// <summary>
    /// What the adapter observed about the loaded Favored Class host and its
    /// Call of the Wild dependency. Gathered by reflection only; no host code
    /// is executed.
    /// </summary>
    internal sealed class FavoredClassHostObservation
    {
        internal FavoredClassHostObservation()
        {
            MethodIlSha256 = new Dictionary<string, string>(StringComparer.Ordinal);
            Behavior = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        /// <summary>The one running host, or why there is none to rely on.</summary>
        internal LiveProviderState HostState { get; set; }
        internal string HostProblem { get; set; }
        internal string HostModVersion { get; set; }
        internal string HostAssemblyName { get; set; }
        internal string HostModuleVersionId { get; set; }
        internal string HostFileSha256 { get; set; }

        internal LiveProviderState CallOfTheWildState { get; set; }
        internal string CallOfTheWildProblem { get; set; }
        internal string CallOfTheWildModuleVersionId { get; set; }
        internal string CallOfTheWildFileSha256 { get; set; }

        /// <summary>
        /// The first type or member that is absent, malformed or ambiguous, by who needs it: every route, the Mostly Human
        /// access, and our own bonuses.
        /// </summary>
        internal string MissingSharedMember { get; set; }
        internal string MissingRaceMember { get; set; }
        internal string MissingMember { get; set; }

        /// <summary>Why the host's own start is not the one the game runs after Call of the Wild's, or null.</summary>
        internal string LoadHookProblem { get; set; }

        /// <summary>SHA-256 of each fingerprinted method's IL body, by contract key.</summary>
        internal Dictionary<string, string> MethodIlSha256 { get; private set; }

        /// <summary>
        /// For a build other than the reference pair: each inspected <see cref="ProviderContract"/> requirement with
        /// null when it is met, or the methods that differ. Empty when nothing was inspected.
        /// </summary>
        internal Dictionary<string, string> Behavior { get; private set; }

        /// <summary>The observed builds, for logs.</summary>
        internal string Builds
        {
            get
            {
                return "favoredClass=" + HostModuleVersionId + "/" + HostFileSha256 + ";callOfTheWild=" +
                    CallOfTheWildModuleVersionId + "/" + CallOfTheWildFileSha256;
            }
        }
    }

    /// <summary>
    /// Initialization facts read after every LoadDictionary postfix ran. A
    /// non-null host library field is never readiness evidence on its own.
    /// </summary>
    internal sealed class FavoredClassHostReadinessObservation
    {
        internal bool LibraryAssigned { get; set; }

        /// <summary>The host's library is the game's own, and not one that a reload left behind.</summary>
        internal bool LibraryIsLive { get; set; }

        /// <summary>
        /// <c>Core.prestigious_spellcaster</c> is assigned by the last step of
        /// <c>Core.load()</c>, after the custom JSON pass.
        /// </summary>
        internal bool CoreLoadCompleted { get; set; }

        /// <summary>That object is the library's own under its fixed identity, and not one that was put in its place.</summary>
        internal bool CompletionIsLive { get; set; }
        internal bool FavoredClassSelectionPresent { get; set; }
        internal string GunslingerClassGuid { get; set; }
        internal string GunslingerProgressionGuid { get; set; }
        internal string GunslingerBonusSelectionGuid { get; set; }

        /// <summary>Both rows are the library's own objects.</summary>
        internal bool GunslingerRowsOwned { get; set; }
        internal bool GunslingerProgressionOffered { get; set; }
        internal int GunslingerProgressionLevels { get; set; }

        /// <summary>Levels 1 to 20, each once and with one bonus menu.</summary>
        internal bool GunslingerLevelsGrantBonusSelection { get; set; }
        internal bool GenericHitPointLeafPresent { get; set; }
        internal bool GenericSkillLeavesPresent { get; set; }

        /// <summary>
        /// For a build other than the reference pair: the first live object that is not the library's own under the
        /// identity the host gives it, or null. Our own class is not part of it.
        /// </summary>
        internal string GraphProblem { get; set; }

        /// <summary>
        /// Why something that only our bonuses read could not be read, or null. It declines the bonuses and nothing else.
        /// </summary>
        internal string RewardProblem { get; set; }
    }

    internal enum FavoredClassHostState
    {
        /// <summary>The host is not installed or not loaded.</summary>
        Absent,
        /// <summary>The host is installed but disabled in Unity Mod Manager.</summary>
        Disabled,
        /// <summary>Neither the reference binary nor a build whose behavior was verified.</summary>
        UnsupportedBinary,
        /// <summary>Qualified binary whose initialization did not complete.</summary>
        IncompleteInitialization,
        /// <summary>The host initialized without a Gunslinger favored-class entry.</summary>
        GunslingerMissing,
        /// <summary>Verified host, complete initialization, Gunslinger scanned.</summary>
        Ready
    }

    /// <summary>
    /// The patience with a host that can still become ready: a bounded number of further looks, and none at a final answer.
    /// Every consumer of the host draws on the same looks, so none gives up while another still waits, or goes on after it.
    /// </summary>
    internal sealed class FavoredClassHostWait
    {
        internal const int LibraryUpdates = 2;

        private int _starts, _libraries;

        /// <summary>Looks granted so far.</summary>
        internal int Used { get { return _starts + _libraries; } }

        /// <summary>Whether to look again on the next update, for any of the routes this consumer decides.</summary>
        internal bool Again(params FavoredClassHostDecision[] decisions)
        {
            if (decisions.Any(FavoredClassHostContract.AwaitsStart))
                return _starts < Compatibility.LiveProvider.StartUpdates && ++_starts > 0;
            return decisions.Any(FavoredClassHostContract.AwaitsLibrary) && _libraries < LibraryUpdates && ++_libraries > 0;
        }
    }

    internal sealed class FavoredClassHostDecision
    {
        private FavoredClassHostDecision(FavoredClassHostState state, string reason,
            string detail)
        {
            State = state;
            Reason = reason ?? string.Empty;
            Detail = detail ?? string.Empty;
        }

        internal FavoredClassHostState State { get; private set; }
        internal string Reason { get; private set; }
        internal string Detail { get; private set; }
        internal bool IsReady { get { return State == FavoredClassHostState.Ready; } }

        internal static FavoredClassHostDecision Of(FavoredClassHostState state,
            string reason, string detail)
        {
            return new FavoredClassHostDecision(state, reason, detail);
        }

        public override string ToString()
        {
            return string.IsNullOrEmpty(Detail)
                ? string.Format(CultureInfo.InvariantCulture, "{0} ({1})", State, Reason)
                : string.Format(CultureInfo.InvariantCulture, "{0} ({1}: {2})", State, Reason,
                    Detail);
        }
    }

    /// <summary>
    /// The verified Favored Class host contract, established by read-only
    /// decompilation and hashing of the installed distribution: UMM entry
    /// ZFavoredClass 1.3.1, file SHA-256
    /// dcd3adf98d1a04c30d772381e7c56ce4beff35a98bcea165aff206a2f0aac26c, MVID
    /// 3efd38e7-8682-4b4d-8d53-e368a3664919, with its dependency Call of the
    /// Wild 1.14.4c-2.1 (SHA-256
    /// 4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915, MVID
    /// 8caab254-aacf-4811-8093-44b9184e6e53). That reference pair keeps its own
    /// checks, with the raw method bodies as consistency checks. Any other
    /// build, for example a translated one, is judged by the behavior each
    /// route needs (<see cref="ProviderContract"/>): a different file hash or
    /// module ID with nothing more known still leaves the integration
    /// inactive, and so does an unreadable file.
    /// </summary>
    internal static class FavoredClassHostContract
    {
        internal const string HostModId = "ZFavoredClass";
        internal const string HostAssemblyName = ProviderBuild.FavoredClass;
        internal const string VerifiedHostModVersion = "1.3.1";
        internal const string VerifiedHostModuleVersionId = ProviderBuild.FavoredClassModuleVersionId;
        internal const string VerifiedHostFileSha256 = ProviderBuild.FavoredClassSha256;

        internal const string CallOfTheWildAssemblyName = ProviderBuild.CallOfTheWild;
        internal const string VerifiedCallOfTheWildModuleVersionId = ProviderBuild.CallOfTheWildModuleVersionId;
        internal const string VerifiedCallOfTheWildFileSha256 = ProviderBuild.CallOfTheWildSha256;

        /// <summary>The reason of a build that is not the reference pair but was verified.</summary>
        internal const string EquivalentBuild = "equivalent-build";

        /// <summary>What our own bonuses rely on: the host's checks, its bonus wrapper, its menus and their order.</summary>
        internal static readonly string[] RewardRequirements =
        {
            ProviderContract.RaceCheck, ProviderContract.CoreInitialization, ProviderContract.FullRankCheck,
            ProviderContract.AddBonus, ProviderContract.CustomBonus, ProviderContract.CoreLoad,
            ProviderContract.LoadPostfix
        };

        /// <summary>What the Mostly Human access relies on: which race check it widens, and readable class maps.</summary>
        internal static readonly string[] RaceRequirements =
        {
            ProviderContract.RaceCheck, ProviderContract.CoreInitialization
        };

        /// <summary>What the combined archetype relies on. No bonus takes part.</summary>
        internal static readonly string[] StackRequirements =
        {
            ProviderContract.CoreInitialization, ProviderContract.StackLookup, ProviderContract.StackPredicate,
            ProviderContract.StackHook
        };

        internal const string CoreTypeName = "ZFavoredClass.Core";
        internal const string MainTypeName = "ZFavoredClass.Main";
        internal const string PrerequisiteRaceTypeName = "ZFavoredClass.NewMechanics.PrerequisiteRace";
        internal const string FullRankPrerequisiteTypeName =
            "CallOfTheWild.NewMechanics.PrerequisiteFeatureFullRank";

        internal const string ProgressionMapField = "class_guid_progression_map";
        internal const string BonusSelectionMapField = "class_guid_bonus_selection_map";
        internal const string FavoredClassSelectionField = "favored_class_selection";
        internal const string FavoredHitPointsField = "favored_hp";
        internal const string FavoredSkillField = "favored_skill";
        internal const string PrestigiousSpellcasterField = "prestigious_spellcaster";
        internal const string LibraryField = "library";

        internal const string PrerequisiteRaceCheckKey = "PrerequisiteRace.Check";
        internal const string CoreLoadKey = "Core.load";
        internal const string AddFavoredClassBonusKey = "Core.addFavoredClassBonus";
        internal const string LoadCustomFeatureKey = "Core.loadCustomFeature";
        internal const string LoadDictionaryPostfixKey = "Main.LoadDictionary.Postfix";
        internal const string FullRankCheckKey = "PrerequisiteFeatureFullRank.Check";

        /// <summary>Host MergeIds seed for per-class favored progressions.</summary>
        internal const string ProgressionSeed = "602ea6032c324258a183588f84522ea1";

        /// <summary>Host MergeIds seed for per-class favored bonus selections.</summary>
        internal const string BonusSelectionSeed = "f431abc7ab7b4771a58fff7ee2af8a01";

        /// <summary>The host's shared choices. Its favored class choice is in the dependency policy.</summary>
        internal const string HitPointGuid = "c16eded5cc1948faab43177135fc7845";
        internal const string SkillGuid = "c89e40e58ef24c59af77c50eff6dbc1b";
        internal const string PartOfSkillGuid = "e2aa9c64c4a20ac03e39e52e2c4897d3";
        internal const string PrestigiousSpellcasterGuid = "be5be3cd68cc4574ab0ff3ee72ec59a1";

        /// <summary>Levels the host gives a base-class favored progression.</summary>
        internal const int BaseClassProgressionLevels = 20;

        private static readonly Dictionary<string, string> VerifiedIl =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { PrerequisiteRaceCheckKey,
                    "083d124cf6ec67b7622471bcafdaa25d6b7365bf821ba0af1aeac8bb3022ff2a" },
                { CoreLoadKey,
                    "45a5e19f74b4dd89967e1e61d4b86dd9a4db074a9d8dfe206687d6bf1dcf4c94" },
                { AddFavoredClassBonusKey,
                    "19b7bfe4f7a9b6308642cd192fcddaa4d70f9db70a3cdc7d44fbb948fdf795a6" },
                { LoadCustomFeatureKey,
                    "6076940a4512984048b8df957545091f09fb3005380acb6cba71795fa000620e" },
                { LoadDictionaryPostfixKey,
                    "0a7b468774d41414a7d66a42cc266b292dfe7eb8d3fe774ebcdea12537b5b85b" },
                { FullRankCheckKey,
                    "3bababf7ac8e38f0da58347198ea3aeefd247eafcf40b7d4b01d86a33fddfaf6" },
            };

        internal static string[] FingerprintKeys
        {
            get { return VerifiedIl.Keys.OrderBy(value => value, StringComparer.Ordinal).ToArray(); }
        }

        internal static string VerifiedIlSha256(string key)
        {
            string value;
            if (!VerifiedIl.TryGetValue(key, out value))
                throw new KeyNotFoundException("Unknown fingerprint key " + key);
            return value;
        }

        /// <summary>
        /// Call of the Wild's <c>Helpers.MergeIds</c>: a 128-bit XOR of two
        /// 32-digit hexadecimal identities, rendered as lowercase hexadecimal.
        /// </summary>
        internal static string MergeIds(string first, string second)
        {
            ulong firstHigh = ParseHalf(first, 0);
            ulong firstLow = ParseHalf(first, 16);
            ulong secondHigh = ParseHalf(second, 0);
            ulong secondLow = ParseHalf(second, 16);
            return (firstHigh ^ secondHigh).ToString("x16", CultureInfo.InvariantCulture) +
                (firstLow ^ secondLow).ToString("x16", CultureInfo.InvariantCulture);
        }

        internal static string ExpectedProgressionGuid(string classGuid)
        {
            return MergeIds(ProgressionSeed, classGuid);
        }

        internal static string ExpectedBonusSelectionGuid(string classGuid)
        {
            return MergeIds(BonusSelectionSeed, classGuid);
        }

        /// <summary>The exact pair the reference checks were written for.</summary>
        internal static bool IsReferencePair(FavoredClassHostObservation observed)
        {
            return Same(observed.HostFileSha256, VerifiedHostFileSha256) &&
                Same(observed.HostModuleVersionId, VerifiedHostModuleVersionId) &&
                Same(observed.CallOfTheWildFileSha256, VerifiedCallOfTheWildFileSha256) &&
                Same(observed.CallOfTheWildModuleVersionId, VerifiedCallOfTheWildModuleVersionId);
        }

        /// <summary>
        /// The binary gate for our own bonuses. The UMM version label is
        /// diagnostic only.
        /// </summary>
        internal static FavoredClassHostDecision EvaluateBinary(FavoredClassHostObservation observed)
        {
            return Evaluate(observed, RewardRequirements, value => value.MissingSharedMember ?? value.MissingRaceMember ??
                value.MissingMember, value => value.LoadHookProblem, VerifiedIl.Keys.ToArray());
        }

        /// <summary>The binary gate for the Mostly Human access alone, whatever our own bonuses decide.</summary>
        internal static FavoredClassHostDecision EvaluateRaceRoute(FavoredClassHostObservation observed)
        {
            return Evaluate(observed, RaceRequirements, value => value.MissingSharedMember ?? value.MissingRaceMember, value => null,
                new[] { PrerequisiteRaceCheckKey });
        }

        /// <summary>
        /// The binary gate for the combined archetype alone. A changed bonus does not concern it, and the stack reads
        /// its own members.
        /// </summary>
        internal static FavoredClassHostDecision EvaluateStack(FavoredClassHostObservation observed)
        {
            return Evaluate(observed, StackRequirements, value => value.MissingSharedMember, value => null, new string[0]);
        }

        /// <summary>
        /// Both providers running, once each and readable; then the reference pair by its exact files, or another build by
        /// the inspected behavior. Without that evidence the file identity is all that is known, and it refuses.
        /// <paramref name="member"/>, <paramref name="hook"/> and <paramref name="methods"/> name what this route alone needs
        /// of the live host.
        /// </summary>
        private static FavoredClassHostDecision Evaluate(FavoredClassHostObservation observed, string[] requirements,
            Func<FavoredClassHostObservation, string> member, Func<FavoredClassHostObservation, string> hook,
            string[] methods)
        {
            if (observed == null || observed.HostState == LiveProviderState.Absent)
                return FavoredClassHostDecision.Of(FavoredClassHostState.Absent, "not-installed", null);
            switch (observed.HostState)
            {
                case LiveProviderState.Disabled: return FavoredClassHostDecision.Of(FavoredClassHostState.Disabled, "disabled", null);
                case LiveProviderState.NotReady: return Incomplete(HostNotStarted);
                case LiveProviderState.Failed: return FavoredClassHostDecision.Of(FavoredClassHostState.Absent, "load-failed", null);
                case LiveProviderState.Ambiguous: return Unsupported("provider-binding", observed.HostProblem);
            }
            if (!string.Equals(observed.HostAssemblyName, HostAssemblyName, StringComparison.Ordinal))
                return Unsupported("assembly-name", observed.HostAssemblyName);
            if (observed.HostState == LiveProviderState.Unreadable) return Unsupported("binary-unreadable", observed.HostModuleVersionId);
            switch (observed.CallOfTheWildState)
            {
                case LiveProviderState.Absent: return Unsupported("dependency-not-loaded", CallOfTheWildAssemblyName);
                case LiveProviderState.NotReady: return Unsupported(DependencyNotStarted, CallOfTheWildAssemblyName);
                case LiveProviderState.Disabled: return Unsupported("dependency-disabled", CallOfTheWildAssemblyName);
                case LiveProviderState.Failed: return Unsupported("dependency-failed", CallOfTheWildAssemblyName);
                case LiveProviderState.Ambiguous: return Unsupported("provider-binding", observed.CallOfTheWildProblem);
                case LiveProviderState.Unreadable: return Unsupported("dependency-unreadable", observed.CallOfTheWildModuleVersionId);
            }
            if (!IsReferencePair(observed) && observed.Behavior.Count != 0)
                return EvaluateRebuilt(observed, requirements, member(observed), hook(observed));
            if (!string.Equals(observed.HostFileSha256, VerifiedHostFileSha256,
                    StringComparison.OrdinalIgnoreCase))
                return Unsupported("binary-sha256", observed.HostFileSha256);
            if (!string.Equals(observed.HostModuleVersionId, VerifiedHostModuleVersionId,
                    StringComparison.OrdinalIgnoreCase))
                return Unsupported("binary-mvid", observed.HostModuleVersionId);
            if (!string.Equals(observed.CallOfTheWildFileSha256, VerifiedCallOfTheWildFileSha256,
                    StringComparison.OrdinalIgnoreCase))
                return Unsupported("dependency-sha256", observed.CallOfTheWildFileSha256);
            if (!string.Equals(observed.CallOfTheWildModuleVersionId,
                    VerifiedCallOfTheWildModuleVersionId, StringComparison.OrdinalIgnoreCase))
                return Unsupported("dependency-mvid", observed.CallOfTheWildModuleVersionId);
            if (member(observed) != null) return Unsupported("required-member", member(observed));
            foreach (KeyValuePair<string, string> expected in VerifiedIl.Where(value => methods.Contains(value.Key)).OrderBy(
                value => value.Key, StringComparer.Ordinal))
            {
                string actual;
                if (!observed.MethodIlSha256.TryGetValue(expected.Key, out actual) ||
                    !string.Equals(actual, expected.Value, StringComparison.OrdinalIgnoreCase))
                    return Unsupported("unverified-behavior:" + expected.Key, actual);
            }
            if (hook(observed) != null) return Unsupported("unverified-hook:" + LoadDictionaryPostfixKey, hook(observed));
            return FavoredClassHostDecision.Of(FavoredClassHostState.Ready, "binary-qualified", null);
        }

        private static FavoredClassHostDecision EvaluateRebuilt(FavoredClassHostObservation observed,
            string[] requirements, string member, string hook)
        {
            if (member != null) return Unsupported("required-member", member + ";" + observed.Builds);
            foreach (string requirement in requirements)
            {
                string problem;
                if (!observed.Behavior.TryGetValue(requirement, out problem)) problem = "not-inspected";
                if (problem != null)
                    return Unsupported("unverified-behavior:" + requirement, problem + ";" + observed.Builds);
            }
            if (hook != null) return Unsupported("unverified-hook:" + ProviderContract.LoadPostfix, hook + ";" + observed.Builds);
            return FavoredClassHostDecision.Of(FavoredClassHostState.Ready, EquivalentBuild, observed.Builds);
        }

        private static bool Same(string actual, string expected)
        {
            return string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Host-wide initialization gate, evaluated only after the binary gate
        /// passed and every LoadDictionary postfix completed. It governs every
        /// class family; the Gunslinger entry is checked separately so a
        /// missing Gunslinger scan blocks only Gunslinger-class publication.
        /// </summary>
        internal static FavoredClassHostDecision EvaluateHost(
            FavoredClassHostDecision binary, FavoredClassHostReadinessObservation observed)
        {
            return EvaluateHost(binary, observed, true);
        }

        /// <summary>
        /// The finished host for Mostly Human access. That route finds each race prerequisite by its own object, so the
        /// bonus menus do not concern it.
        /// </summary>
        internal static FavoredClassHostDecision EvaluateRaceHost(
            FavoredClassHostDecision binary, FavoredClassHostReadinessObservation observed)
        {
            return EvaluateHost(binary, observed, false);
        }

        private static FavoredClassHostDecision EvaluateHost(
            FavoredClassHostDecision binary, FavoredClassHostReadinessObservation observed, bool menus)
        {
            if (binary == null)
                throw new ArgumentNullException("binary");
            if (!binary.IsReady)
                return binary;
            string unfinished = Unfinished(observed);
            if (unfinished != null) return Incomplete(unfinished);
            if (menus && !string.IsNullOrEmpty(observed.RewardProblem))
                return FavoredClassHostDecision.Of(FavoredClassHostState.IncompleteInitialization,
                    "unreadable-rewards", observed.RewardProblem);
            if (menus && !observed.FavoredClassSelectionPresent)
                return Incomplete("favored-class-selection-missing");
            if (menus && !string.IsNullOrEmpty(observed.GraphProblem))
                return FavoredClassHostDecision.Of(FavoredClassHostState.IncompleteInitialization,
                    "unverified-graph", observed.GraphProblem);
            return FavoredClassHostDecision.Of(FavoredClassHostState.Ready, "host-ready",
                binary.Reason == EquivalentBuild ? EquivalentBuild + ";" + binary.Detail : null);
        }

        /// <summary>The part of the host's initialization that every route shares, or null when it is complete.</summary>
        private static string Unfinished(FavoredClassHostReadinessObservation observed)
        {
            return observed == null || !observed.LibraryAssigned ? LibraryUnassigned :
                !observed.LibraryIsLive ? LibraryNotLive : !observed.CoreLoadCompleted ? "core-load-incomplete" :
                !observed.CompletionIsLive ? "completion-object-not-live" : null;
        }

        // The only answers that a later update can still change. Every other refusal is final.
        private const string HostNotStarted = "not-started", DependencyNotStarted = "dependency-not-started",
            LibraryUnassigned = "library-unassigned", LibraryNotLive = "library-not-live";

        /// <summary>The host or Call of the Wild is installed and switched on, and has not started.</summary>
        internal static bool AwaitsStart(FavoredClassHostDecision decision)
        {
            return decision.Reason == HostNotStarted || decision.Reason == DependencyNotStarted;
        }

        /// <summary>The host takes the library from the load that has just run, so a later update may find it there.</summary>
        internal static bool AwaitsLibrary(FavoredClassHostDecision decision)
        {
            return decision.Reason == LibraryUnassigned || decision.Reason == LibraryNotLive;
        }

        /// <summary>
        /// The finished host for the combined archetype. Whether the host's own combinations are complete is read from
        /// the selector.
        /// </summary>
        internal static FavoredClassHostDecision EvaluateStackReadiness(FavoredClassHostDecision binary,
            FavoredClassHostReadinessObservation observed)
        {
            if (binary == null)
                throw new ArgumentNullException("binary");
            if (!binary.IsReady)
                return binary;
            string unfinished = Unfinished(observed);
            return unfinished == null ? binary : Incomplete(unfinished);
        }

        /// <summary>
        /// Both gates: host readiness, then the Gunslinger favored-class
        /// progression, bonus selection and generic host rewards.
        /// </summary>
        internal static FavoredClassHostDecision EvaluateReadiness(
            FavoredClassHostDecision binary, FavoredClassHostReadinessObservation observed)
        {
            return EvaluateGunslinger(EvaluateHost(binary, observed), observed);
        }

        internal static FavoredClassHostDecision EvaluateGunslinger(
            FavoredClassHostDecision host, FavoredClassHostReadinessObservation observed)
        {
            if (host == null)
                throw new ArgumentNullException("host");
            if (!host.IsReady)
                return host;
            if (string.IsNullOrEmpty(observed.GunslingerProgressionGuid) ||
                string.IsNullOrEmpty(observed.GunslingerBonusSelectionGuid))
                return FavoredClassHostDecision.Of(FavoredClassHostState.GunslingerMissing,
                    "gunslinger-not-scanned", observed.GunslingerClassGuid);
            if (!string.Equals(observed.GunslingerProgressionGuid,
                    ExpectedProgressionGuid(observed.GunslingerClassGuid), StringComparison.Ordinal) ||
                !string.Equals(observed.GunslingerBonusSelectionGuid,
                    ExpectedBonusSelectionGuid(observed.GunslingerClassGuid), StringComparison.Ordinal))
                return FavoredClassHostDecision.Of(FavoredClassHostState.GunslingerMissing,
                    "gunslinger-identity-mismatch", observed.GunslingerProgressionGuid + "/" +
                    observed.GunslingerBonusSelectionGuid);
            if (!observed.GunslingerRowsOwned)
                return FavoredClassHostDecision.Of(FavoredClassHostState.GunslingerMissing,
                    "gunslinger-row-replaced", null);
            if (!observed.GunslingerProgressionOffered)
                return FavoredClassHostDecision.Of(FavoredClassHostState.GunslingerMissing,
                    "gunslinger-progression-not-offered", null);
            if (observed.GunslingerProgressionLevels != BaseClassProgressionLevels ||
                !observed.GunslingerLevelsGrantBonusSelection)
                return FavoredClassHostDecision.Of(FavoredClassHostState.GunslingerMissing,
                    "gunslinger-progression-shape",
                    observed.GunslingerProgressionLevels.ToString(CultureInfo.InvariantCulture));
            // Only a scanned class has a menu to look for them in.
            if (!observed.GenericHitPointLeafPresent || !observed.GenericSkillLeavesPresent)
                return Incomplete("generic-rewards-missing");
            return FavoredClassHostDecision.Of(FavoredClassHostState.Ready, "ready", null);
        }

        private static FavoredClassHostDecision Unsupported(string reason, string detail)
        {
            return FavoredClassHostDecision.Of(FavoredClassHostState.UnsupportedBinary, reason,
                detail ?? "<absent>");
        }

        private static FavoredClassHostDecision Incomplete(string reason)
        {
            return FavoredClassHostDecision.Of(FavoredClassHostState.IncompleteInitialization,
                reason, null);
        }

        private static ulong ParseHalf(string guid, int offset)
        {
            if (guid == null || guid.Length != 32)
                throw new FormatException("Expected a 32-digit hexadecimal identity.");
            return ulong.Parse(guid.Substring(offset, 16), NumberStyles.HexNumber,
                CultureInfo.InvariantCulture);
        }
    }
}
