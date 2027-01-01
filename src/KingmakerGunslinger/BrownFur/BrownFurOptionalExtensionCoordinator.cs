using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.FeatureModules;
using UnityModManagerNet;

namespace KingmakerGunslinger.BrownFur
{
    internal static class BrownFurOptionalExtensionCoordinator
    {
        private const string CotwModId = "CallOfTheWild";
        private const string ArcanistTypeName = "CallOfTheWild.Arcanist";
        private const string CreationMethodName = "createArcanistClass";
        private static readonly object Gate = new object();
        private static readonly BrownFurStartupGate Startup = new BrownFurStartupGate();
        private static string _lastPendingReason;
        private static ModContext _context;
        private static UnityModManager.ModEntry _cotwEntry;
        private static CotwArcanistResolution _current;
        private static BlueprintRegistry _registry;
        private static BrownFurBlueprintSet _blueprints;
        private static BrownFurPublicationTransaction _publication;
        private static string[] _reconciledSelector;
        private static bool _installed;
        private static bool _firstUpdateAttached;
        private static bool _reconciling;
        private static int _successfulReconciliations;

        internal static CotwArcanistResolution Current
        { get { lock (Gate) return _current; } }

        internal static BrownFurBlueprintSet Blueprints
        { get { lock (Gate) return _blueprints; } }

        internal static int SuccessfulReconciliations
        { get { lock (Gate) return _successfulReconciliations; } }

        internal static IReadOnlyList<string> PublicationEvidence
        {
            get
            {
                lock (Gate)
                    return _publication == null ? new string[0] :
                        _publication.Evidence.ToArray();
            }
        }

        /// <summary>What the publication transaction held of each list
        /// surface when it applied, by identity; empty when nothing was
        /// published.</summary>
        internal static IReadOnlyList<BrownFurSurfaceObservation> PublicationObservations
        {
            get
            {
                lock (Gate)
                    return _publication == null ?
                        new BrownFurSurfaceObservation[0] :
                        _publication.Observations.ToArray();
            }
        }

        /// <summary>
        /// The Arcanist archetype selector, by identity and in order, as it
        /// stood when this module first reached its decision to publish or
        /// not: before any Brown-Fur change, and before anything another
        /// mod added afterwards. Null until that moment.
        /// </summary>
        internal static IReadOnlyList<string> ReconciledSelector
        {
            get
            {
                lock (Gate)
                    return _reconciledSelector == null ? null :
                        _reconciledSelector.ToArray();
            }
        }

        internal static void Install(ModContext context)
        {
            if (context == null) return;
            try
            {
                lock (Gate)
                {
                    _context = context;
                    if (_installed) return;
                    _installed = true;
                }

                UnityModManager.ModEntry[] matches = ReadEntries(context.ModEntry)
                    .Where(value => value.Info != null && string.Equals(
                        value.Info.Id, CotwModId, StringComparison.Ordinal)).ToArray();
                if (matches.Length == 0)
                {
                    BrownFurFeatureStatusRegistry.Update(new BrownFurFeatureStatus(
                        BrownFurDependencyAvailability.Unavailable, false,
                        "Call of the Wild UMM entry was not detected."));
                    BrownFurDiagnostics.Info(context, "dependency.unavailable",
                        "Call of the Wild was not detected; Brown-Fur was not registered or published. Independent modules remain active.");
                    return;
                }
                if (matches.Length != 1)
                {
                    Block(context, "cotw-mod-entry-ambiguous",
                        "Expected one Call of the Wild UMM entry but found " +
                        matches.Length + ".", null);
                    return;
                }
                _cotwEntry = matches[0];
                Assembly assembly = _cotwEntry.Assembly;
                if (!_cotwEntry.Loaded || !_cotwEntry.Active ||
                    !_cotwEntry.HasAssembly || _cotwEntry.ErrorOnLoading ||
                    assembly == null)
                {
                    Block(context, "cotw-not-active",
                        "Call of the Wild is installed but its live UMM entry is not loaded, active, assembly-backed, and error-free.", null);
                    return;
                }

                Type arcanist = assembly.GetType(ArcanistTypeName, false, false);
                MethodInfo creation = arcanist == null ? null : arcanist.GetMethod(
                    CreationMethodName, BindingFlags.Static | BindingFlags.Public |
                    BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                if (creation == null || creation.ReturnType != typeof(void) ||
                    creation.IsGenericMethod)
                {
                    Block(context, "arcanist-creation-signature",
                        "CotW Arcanist creation method did not match the exact static void zero-argument contract.", null);
                    return;
                }

                MethodInfo postfix = typeof(BrownFurOptionalExtensionCoordinator)
                    .GetMethod("AfterCotwArcanistCreation", BindingFlags.Static |
                        BindingFlags.NonPublic);
                if (postfix == null)
                {
                    Block(context, "coordinator-postfix-missing",
                        "The Brown-Fur lifecycle postfix was unavailable.", null);
                    return;
                }
                context.Harmony.Patch(creation, null, new HarmonyMethod(postfix), null);
                BrownFurDiagnostics.Info(context, "lifecycle.patch-installed",
                    DescribePatchOrder(context, creation));

                if (CotwArcanistResolver.HasConstructedArcanist(assembly))
                    TryReconcile("install-after-cotw");
                else
                    BrownFurDiagnostics.Info(context, "lifecycle.awaiting-cotw",
                        "CotW Arcanist is not constructed yet; the exact creation postfix is awaiting it.");
                AttachFirstUpdate(context);
            }
            catch (Exception exception)
            {
                Block(context, "coordinator-install-exception",
                    "Brown-Fur optional coordination failed without failing the package bootstrap.",
                    exception);
            }
        }

        private static void AfterCotwArcanistCreation()
        {
            TryReconcile("cotw-create-postfix", true);
        }

        // Synchronous notification from the committed package bootstrap,
        // before its LoadDictionary postfix (or retained initialization) returns.
        internal static void OnPackageBlueprintLibraryReady()
        {
            TryReconcile("package-blueprint-library-ready");
        }

        private static void FirstUpdate(UnityModManager.ModEntry entry, float delta)
        {
            ModContext context;
            lock (Gate)
            {
                context = _context;
                _firstUpdateAttached = false;
            }
            if (context != null) context.ModEntry.OnUpdate -= FirstUpdate;
            TryReconcile("first-update-fallback");
        }

        private static void AttachFirstUpdate(ModContext context)
        {
            lock (Gate)
            {
                if (_firstUpdateAttached) return;
                _firstUpdateAttached = true;
            }
            context.ModEntry.OnUpdate += FirstUpdate;
        }

        private static void TryReconcile(string checkpoint, bool creationCompleted = false)
        {
            ModContext context;
            UnityModManager.ModEntry cotw;
            lock (Gate)
            {
                if (_reconciling || _context == null || _cotwEntry == null) return;
                _reconciling = true;
                context = _context;
                cotw = _cotwEntry;
            }
            try
            {
                bool begin;
                lock (Gate)
                    begin = Startup.TryBegin(CotwArcanistResolver.HasConstructedArcanist(cotw.Assembly),
                        creationCompleted, BlueprintBootstrap.IsInitialized && BlueprintBootstrap.Library != null);
                if (!begin)
                {
                    if (Startup.State == BrownFurStartupState.WaitingForCotw ||
                        Startup.State == BrownFurStartupState.WaitingForLibrary)
                    {
                        string reason = Startup.State == BrownFurStartupState.WaitingForCotw
                            ? "cotw-arcanist-construction-pending" : "package-blueprint-library-not-ready";
                        BrownFurFeatureStatusRegistry.Update(new BrownFurFeatureStatus(
                            BrownFurDependencyAvailability.Pending, false, reason));
                        if (_lastPendingReason != reason)
                        {
                            _lastPendingReason = reason;
                            BrownFurDiagnostics.Info(context, "registration.deferred",
                                "checkpoint=" + checkpoint + ";reason=" + reason);
                        }
                    }
                    return;
                }
                CotwArcanistResolution resolution =
                    CotwArcanistResolver.Resolve(cotw);
                lock (Gate) _current = resolution;
                if (!resolution.Decision.IsCompatible)
                {
                    Block(context, resolution.Decision.FailedCheck,
                        "CotW structural contract failed at " + checkpoint +
                        "; Brown-Fur publication remains blocked.", null);
                    return;
                }

                if (!EnsureBlueprintsRegistered(context, resolution.Contract, checkpoint))
                {
                    lock (Gate) Startup.AwaitLibrary();
                    return;
                }

                string[] selector = (resolution.Contract.ArcanistClass.Archetypes ??
                    new Kingmaker.Blueprints.Classes.BlueprintArchetype[0])
                    .Select(value => value == null ? null : value.AssetGuid)
                    .ToArray();
                lock (Gate)
                    if (_reconciledSelector == null) _reconciledSelector = selector;

                bool published = context.FeatureModules.Active
                    .BrownFurTransmuter && EnsurePublished(context,
                        resolution.Contract, checkpoint);
                if (!context.FeatureModules.Active.BrownFurTransmuter)
                    ValidateNotPublished(resolution.Contract);

                resolution.Contract.Fingerprint.PublicationStatus = published ?
                    "published" : "compatible-not-published-module-off";

                lock (Gate)
                {
                    Startup.Complete();
                    _successfulReconciliations++;
                }
                BrownFurFeatureStatusRegistry.Update(new BrownFurFeatureStatus(
                    BrownFurDependencyAvailability.Available, published,
                    published ?
                        "Compatible CotW contract resolved; 25 stable Brown-Fur identities registered and the archetype is published exactly once." :
                        "Compatible CotW contract resolved; 25 stable Brown-Fur identities remain registered for existing owners, while the saved OFF setting hides the archetype from new selection."));
                BrownFurDiagnostics.Info(context, "contract.compatible",
                    "checkpoint=" + checkpoint + ";activeSetting=" +
                    context.FeatureModules.Active.BrownFurTransmuter + ";" +
                    resolution.Contract.Fingerprint);
            }
            catch (Exception exception)
            {
                Block(context, "reconcile-exception",
                    "Brown-Fur reconciliation failed closed at " + checkpoint +
                    " without disabling unrelated modules.", exception);
            }
            finally
            {
                lock (Gate) _reconciling = false;
            }
        }

        private static bool EnsurePublished(ModContext context,
            CotwArcanistContract contract, string checkpoint)
        {
            BrownFurPublicationTransaction existing;
            BrownFurBlueprintSet blueprints;
            lock (Gate)
            {
                existing = _publication;
                blueprints = _blueprints;
            }
            if (blueprints == null) throw new InvalidOperationException(
                "Brown-Fur identities must be registered before publication.");
            if (existing != null)
            {
                existing.Commit();
                ValidatePublished(contract, blueprints);
                BrownFurDiagnostics.Info(context, "publication.idempotent",
                    "checkpoint=" + checkpoint + ";" +
                    string.Join("|", existing.Evidence.ToArray()));
                return true;
            }

            var transaction = new BrownFurPublicationTransaction()
                .Step("brown-fur-registered-identities", () => { },
                    RollbackRegisteredIdentities)
                .InsertBefore("cotw-arcanist-archetypes",
                    () => (IList<Kingmaker.Blueprints.Classes.BlueprintArchetype>)
                        (contract.ArcanistClass.Archetypes ??
                            new Kingmaker.Blueprints.Classes.BlueprintArchetype[0])
                        .ToList(),
                    values => contract.ArcanistClass.Archetypes =
                        values.ToArray(),
                    new[] { blueprints.Archetype }, value => value.AssetGuid,
                    value => BrownFurArchetypeOrdering.IsKnownCombinedArchetype(
                        value.AssetGuid));
            lock (Gate) _publication = transaction;
            try
            {
                transaction.Commit();
                ValidatePublished(contract, blueprints);
                BrownFurDiagnostics.Info(context, "publication.complete",
                    "checkpoint=" + checkpoint + ";" +
                    string.Join("|", transaction.Evidence.ToArray()));
                return true;
            }
            catch (Exception publicationFailure)
            {
                lock (Gate) _publication = null;
                try { transaction.Rollback(); }
                catch (Exception rollbackFailure)
                {
                    throw new InvalidOperationException(
                        "Brown-Fur publication validation failed and rollback was incomplete.",
                        new AggregateException(publicationFailure,
                            rollbackFailure));
                }
                throw;
            }
        }

        private static void ValidatePublished(CotwArcanistContract contract,
            BrownFurBlueprintSet blueprints)
        {
            Kingmaker.Blueprints.Classes.BlueprintArchetype[] archetypes =
                contract.ArcanistClass.Archetypes ??
                    new Kingmaker.Blueprints.Classes.BlueprintArchetype[0];
            if (archetypes.Count(value => ReferenceEquals(value,
                    blueprints.Archetype)) != 1 ||
                archetypes.Count(value => string.Equals(value.AssetGuid,
                    blueprints.Archetype.AssetGuid,
                    StringComparison.Ordinal)) != 1)
                throw new InvalidOperationException(
                    "Brown-Fur archetype publication was not retained exactly once by reference and GUID.");
            int brownFurIndex = Array.FindIndex(archetypes, value =>
                ReferenceEquals(value, blueprints.Archetype));
            int combinedIndex = Array.FindIndex(archetypes, value =>
                BrownFurArchetypeOrdering.IsKnownCombinedArchetype(
                    value.AssetGuid));
            if (combinedIndex >= 0 && brownFurIndex >= combinedIndex)
                throw new InvalidOperationException(
                    "Brown-Fur must appear before the installed combined Arcanist archetype block.");
        }

        private static void ValidateNotPublished(CotwArcanistContract contract)
        {
            BrownFurBlueprintSet blueprints;
            lock (Gate) blueprints = _blueprints;
            if (blueprints == null) throw new InvalidOperationException(
                "Brown-Fur identities must remain registered while the module is OFF.");
            Kingmaker.Blueprints.Classes.BlueprintArchetype[] archetypes =
                contract.ArcanistClass.Archetypes ??
                    new Kingmaker.Blueprints.Classes.BlueprintArchetype[0];
            if (archetypes.Any(value => ReferenceEquals(value,
                    blueprints.Archetype) || string.Equals(value.AssetGuid,
                    blueprints.Archetype.AssetGuid,
                    StringComparison.Ordinal)))
                throw new InvalidOperationException(
                    "Brown-Fur is present in the CotW Arcanist selector while its active setting is OFF.");
        }

        private static void RollbackRegisteredIdentities()
        {
            BlueprintRegistry registry;
            lock (Gate) registry = _registry;
            if (registry != null) registry.RollbackAll();
            lock (Gate)
            {
                _registry = null;
                _blueprints = null;
            }
        }

        private static bool EnsureBlueprintsRegistered(ModContext context,
            CotwArcanistContract contract, string checkpoint)
        {
            BrownFurBlueprintSet existing;
            lock (Gate) existing = _blueprints;
            if (existing != null)
            {
                BrownFurBlueprints.Validate(existing, contract);
                BrownFurBlueprints.ValidateRegistered(BlueprintBootstrap.Library, existing);
                BrownFurDiagnostics.Info(context, "registration.idempotent",
                    "checkpoint=" + checkpoint + ";count=" + existing.Count);
                return true;
            }

            var library = BlueprintBootstrap.Library;
            if (library == null)
            {
                BrownFurFeatureStatusRegistry.Update(new BrownFurFeatureStatus(
                    BrownFurDependencyAvailability.Pending, false,
                    "Compatible CotW contract resolved; awaiting the package blueprint lifecycle before optional Brown-Fur identity registration."));
                BrownFurDiagnostics.Info(context, "registration.deferred",
                    "checkpoint=" + checkpoint +
                    ";reason=package-blueprint-library-not-ready");
                return false;
            }

            string assemblyLocation = context == null || context.Assembly == null ?
                string.Empty : context.Assembly.Location;
            string modDirectory = string.IsNullOrWhiteSpace(assemblyLocation) ?
                string.Empty : Path.GetDirectoryName(assemblyLocation);
            if (string.IsNullOrWhiteSpace(modDirectory))
                throw new InvalidOperationException(
                    "The installed package directory was unavailable for Brown-Fur manifest registration.");

            var registry = new BlueprintRegistry(library,
                BlueprintManifestGeneration.Shared.For(library, modDirectory), context.Logger);
            try
            {
                BrownFurBlueprintSet registered = BrownFurBlueprints.Register(
                    registry, contract);
                if (registered.Count != BrownFurIdentityCatalog.IdentityCount ||
                    registry.RegisteredCount != BrownFurIdentityCatalog.IdentityCount)
                    throw new InvalidOperationException(
                        "Brown-Fur optional registration did not create exactly " +
                        BrownFurIdentityCatalog.IdentityCount + " identities.");
                BrownFurBlueprints.ValidateRegistered(library, registered);
                lock (Gate)
                {
                    _registry = registry;
                    _blueprints = registered;
                }
                BrownFurDiagnostics.Info(context, "registration.complete",
                    "checkpoint=" + checkpoint + ";count=" +
                    registry.RegisteredCount + ";resolvedTypes=25;published=false");
                return true;
            }
            catch
            {
                try { registry.RollbackAll(); }
                catch (Exception rollbackFailure)
                {
                    BrownFurDiagnostics.Failure(context,
                        "registration.rollback-failed",
                        "Brown-Fur identity registration failed and its owned blueprint rollback was incomplete.",
                        rollbackFailure);
                }
                throw;
            }
        }

        private static void Block(ModContext context, string failedCheck,
            string message, Exception exception)
        {
            lock (Gate) Startup.Reject();
            BrownFurFeatureStatusRegistry.Update(new BrownFurFeatureStatus(
                BrownFurDependencyAvailability.Blocked, false,
                failedCheck + ": " + message));
            if (exception == null)
                BrownFurDiagnostics.Warning(context, "contract.blocked",
                    "failedCheck=" + failedCheck + ";" + message);
            else
                BrownFurDiagnostics.Failure(context, "contract.blocked",
                    "failedCheck=" + failedCheck + ";" + message, exception);
        }

        private static UnityModManager.ModEntry[] ReadEntries(
            UnityModManager.ModEntry current)
        {
            Type manager = current == null ? null : current.GetType().DeclaringType;
            FieldInfo field = manager == null ? null : manager.GetField("modEntries",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            IEnumerable values = field == null ? null : field.GetValue(null) as IEnumerable;
            if (values == null) throw new InvalidOperationException(
                "The live UMM modEntries collection was unavailable.");
            return values.Cast<object>().Select(value =>
                value as UnityModManager.ModEntry).Where(value => value != null).ToArray();
        }

        private static string DescribePatchOrder(ModContext context,
            MethodInfo target)
        {
            Patches patches = context.Harmony.GetPatchInfo(target);
            if (patches == null) return "target=" + target.DeclaringType.FullName +
                "." + target.Name + ";patches=<unavailable>";
            return "target=" + target.DeclaringType.FullName + "." + target.Name +
                ";prefixes=" + Describe(patches.Prefixes) +
                ";postfixes=" + Describe(patches.Postfixes) +
                ";transpilers=" + Describe(patches.Transpilers);
        }

        private static string Describe(System.Collections.Generic.IEnumerable<Patch> values)
        {
            return string.Join("|", values.Select((value, index) => index + ":" +
                value.owner + "/" + value.priority + "/" +
                (value.patch == null ? "<missing>" :
                    value.patch.DeclaringType.FullName + "." + value.patch.Name))
                .ToArray());
        }
    }
}
