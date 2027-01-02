using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Security.Cryptography;
using Harmony12;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker;
using Kingmaker.Controllers.Rest;
using Kingmaker.Designers.TempMapCode.Capital;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UI.Common;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Bootstrap;
using UnityModManagerNet;

namespace KingmakerGunslinger.CraftMagicItemsCompatibility
{
    /// <summary>
    /// Discovers the exact live UMM entry and installs late-bound Harmony 2
    /// adapters without adding a production reference to CraftMagicItems.
    /// </summary>
    internal static class CraftMagicItemsOptionalExtensionCoordinator
    {
        private const string HarmonyOwner =
            "KingmakerGunslinger.craft-magic-items-compatibility";
        private const BindingFlags Static = BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly object Gate = new object();
        private static ModContext _context;
        private static UnityModManager.ModEntry _entry;
        // The selected mod while it is switched off or not loaded. Nothing of
        // it is patched then, so its return is noticed here.
        private static UnityModManager.ModEntry _waitingFor;
        private static CraftMagicItemsContract _contract;
        private static object _harmony;
        private static bool _installed;
        private static bool _patched;
        private static int _appliedPatches;
        private static bool _firstUpdateAttached;
        private static string _firstUpdateCheckpoint;
        private static bool _safeUpdateAttached;
        private static bool _lateAttachmentPending;
        private static bool _incompatibleLogged;

        internal static CraftMagicItemsContract Contract
        { get { lock (Gate) return _contract; } }

        internal static UnityModManager.ModEntry Entry
        { get { lock (Gate) return _entry; } }

        internal static void Install(ModContext context)
        {
            if (context == null) return;
            lock (Gate)
            {
                _context = context;
                if (_installed) return;
                _installed = true;
            }
            CraftMagicItemsCompatibilityStatusRegistry.Update(
                new CraftMagicItemsCompatibilityStatus(
                    CraftMagicItemsCompatibilityAvailability.Pending,
                    "Awaiting a live Craft Magic Items UMM entry.",
                    0, 0, 0));
            AttachSafeUpdate(context);
            TryResolveAndPatch("package-load");
            AttachFirstUpdate(context, "first-update-after-umm-load");
        }

        private static void FirstUpdate(UnityModManager.ModEntry entry,
            float delta)
        {
            ModContext context;
            string checkpoint;
            lock (Gate)
            {
                context = _context;
                _firstUpdateAttached = false;
                checkpoint = _firstUpdateCheckpoint;
            }
            if (context != null) context.ModEntry.OnUpdate -= FirstUpdate;
            TryResolveAndPatch(checkpoint);
        }

        private static void AttachFirstUpdate(ModContext context,
            string checkpoint)
        {
            lock (Gate)
            {
                _firstUpdateCheckpoint = checkpoint;
                if (_firstUpdateAttached) return;
                _firstUpdateAttached = true;
            }
            context.ModEntry.OnUpdate += FirstUpdate;
        }

        private static void AttachSafeUpdate(ModContext context)
        {
            lock (Gate)
            {
                if (_safeUpdateAttached) return;
                _safeUpdateAttached = true;
            }
            context.ModEntry.OnUpdate += SafeUpdate;
        }

        private static void SafeUpdate(UnityModManager.ModEntry entry,
            float delta)
        {
            CraftMagicItemsReflectionBridge.ProcessDeferredUiFailure();
            UnityModManager.ModEntry waiting = _waitingFor;
            if (waiting != null && IsRunning(waiting))
            {
                _waitingFor = null;
                TryResolveAndPatch("provider-switched-on");
            }
            TryFinalizeTargetedGraph("safe-update");
        }

        private static bool IsRunning(UnityModManager.ModEntry entry)
        {
            return entry.HasAssembly && entry.Loaded && entry.Active &&
                !entry.ErrorOnLoading;
        }

        /// <summary>The crafting mod is there, working and switched on now.
        /// Without that no project is touched.</summary>
        private static bool IsProviderLive()
        {
            UnityModManager.ModEntry entry;
            CraftMagicItemsContract contract;
            lock (Gate)
            {
                entry = _entry;
                contract = _patched ? _contract : null;
            }
            return entry != null && contract != null && IsRunning(entry) &&
                (bool)contract.EnabledField.GetValue(null);
        }

        private static void TryResolveAndPatch(string checkpoint)
        {
            ModContext context;
            lock (Gate) context = _context;
            if (context == null) return;
            try
            {
                UnityModManager.ModEntry[] matches = ReadEntries(
                    context.ModEntry).Where(value => value.Info != null &&
                    CraftMagicItemsProviderPolicy.IsProvider(value.Info.Id))
                    .ToArray();
                int selected = CraftMagicItemsProviderPolicy.Select(
                    matches.Select(value => new CraftMagicItemsProviderState(
                        value.Info.Id, value.Enabled, value.ErrorOnLoading))
                        .ToArray());
                if (selected == CraftMagicItemsProviderPolicy.None)
                {
                    CraftMagicItemsCompatibilityStatusRegistry.Update(
                        new CraftMagicItemsCompatibilityStatus(
                            CraftMagicItemsCompatibilityAvailability
                                .NotInstalled,
                            "No Craft Magic Items UMM entry was detected.",
                            0, 0, 0));
                    context.Logger.Info("craft-magic-items",
                        "dependency.not-installed", "checkpoint=" +
                        checkpoint + ";bridgeActive=false");
                    return;
                }
                if (selected == CraftMagicItemsProviderPolicy.Ambiguous)
                {
                    Incompatible("two-providers-enabled", "checkpoint=" +
                        checkpoint + ";enabled=" + string.Join(",",
                            matches.Where(value => value.Enabled).Select(
                                value => value.Info.Id + "/" +
                                    value.Info.Version).ToArray()) +
                        ";fix=keep only one of Craft Magic Items and its Supplement",
                        null);
                    return;
                }

                UnityModManager.ModEntry live = matches[selected];
                Assembly assembly = live.Assembly;
                if (!IsRunning(live) || assembly == null)
                {
                    // Not patched, not probed and not changed in any way.
                    CraftMagicItemsReflectionBridge.ExternalDisabled();
                    if (!live.ErrorOnLoading) _waitingFor = live;
                    CraftMagicItemsCompatibilityStatusRegistry.Update(
                        new CraftMagicItemsCompatibilityStatus(
                            live.ErrorOnLoading ?
                                CraftMagicItemsCompatibilityAvailability
                                    .ProviderFailed :
                                CraftMagicItemsCompatibilityAvailability
                                    .InstalledDisabled,
                            live.Info.Id + (live.ErrorOnLoading ?
                                " reported an error while it was loading." :
                                " is installed but switched off."),
                            0, 0, 0));
                    context.Logger.Info("craft-magic-items",
                        live.ErrorOnLoading ? "dependency.failed" :
                            "dependency.disabled", "checkpoint=" + checkpoint +
                        ";provider=" + live.Info.Id + ";bridgeActive=false");
                    return;
                }
                lock (Gate)
                {
                    if (_patched && !ReferenceEquals(_contract.Assembly,
                            assembly))
                        throw new InvalidOperationException(
                            "Another Craft Magic Items mod was switched on. Restart the game to use it.");
                    _entry = live;
                }

                CraftMagicItemsContractResolution resolution =
                    CraftMagicItemsContractProbe.Probe(assembly, true);
                if (!resolution.IsCompatible)
                {
                    Incompatible(resolution.FailedCheck, "checkpoint=" +
                        checkpoint + ";" + AssemblyIdentity(assembly), null);
                    return;
                }

                lock (Gate) _contract = resolution.Contract;
                InstallPatches(resolution.Contract);

                if (!(bool)resolution.Contract.EnabledField.GetValue(null))
                {
                    // The mod manager has it on, but its own switch is off. The
                    // toggle observer reports the next change.
                    CraftMagicItemsReflectionBridge.ExternalDisabled();
                    CraftMagicItemsCompatibilityStatusRegistry.Update(
                        new CraftMagicItemsCompatibilityStatus(
                            CraftMagicItemsCompatibilityAvailability
                                .InstalledDisabled,
                            live.Info.Id + " is installed but switched off.",
                            0, 0, 0));
                    context.Logger.Info("craft-magic-items",
                        "dependency.disabled", "checkpoint=" + checkpoint +
                        ";" + AssemblyIdentity(assembly));
                    return;
                }

                if (!BlueprintBootstrap.IsInitialized)
                {
                    CraftMagicItemsCompatibilityStatusRegistry.Update(
                        new CraftMagicItemsCompatibilityStatus(
                            CraftMagicItemsCompatibilityAvailability.Pending,
                            "Compatible CMI contract accepted; awaiting finalized Gunslinger blueprints.",
                            0, 0, 0));
                    context.Logger.Info("craft-magic-items",
                        "blueprints.pending", "checkpoint=" + checkpoint +
                        ";contractAccepted=true;graphMutation=false");
                    return;
                }

                CraftMagicItemsRegistrationCatalog catalog =
                    CraftMagicItemsRegistrationCatalog.Create(
                        context.FeatureModules.Active);
                CraftMagicItemsReflectionBridge.Configure(context,
                    resolution.Contract, catalog);

                context.Logger.Info("craft-magic-items",
                    "contract.accepted", "checkpoint=" + checkpoint +
                    ";provider=" + live.Info.Id + "/" + live.Info.Version + ";" +
                    AssemblyIdentity(assembly) +
                    ";bridge=targeted-equipment-index-finalization");
                if (resolution.Contract.ItemDataField.GetValue(null) != null &&
                    !CraftMagicItemsReflectionBridge.IsFinalized)
                {
                    lock (Gate) _lateAttachmentPending = true;
                    TryFinalizeTargetedGraph("late-attachment");
                }
                else if (!CraftMagicItemsReflectionBridge.IsFinalized)
                    CraftMagicItemsCompatibilityStatusRegistry.Update(
                        new CraftMagicItemsCompatibilityStatus(
                            CraftMagicItemsCompatibilityAvailability.Pending,
                            "Compatible CMI contract accepted; awaiting its finalized data graph.",
                            0, 0, 0));
            }
            catch (Exception exception)
            {
                Incompatible("coordinator-exception", "checkpoint=" +
                    checkpoint, exception);
            }
        }

        private static void InstallPatches(CraftMagicItemsContract contract)
        {
            lock (Gate)
            {
                if (_patched) return;
            }
            Type harmonyType = contract.HarmonyInstanceField.FieldType;
            Type harmonyMethodType = harmonyType == null ? null :
                harmonyType.Assembly.GetType("HarmonyLib.HarmonyMethod", false,
                    false);
            ConstructorInfo harmonyConstructor = harmonyType == null ? null :
                harmonyType.GetConstructor(new[] { typeof(string) });
            ConstructorInfo methodConstructor = harmonyMethodType == null ?
                null : harmonyMethodType.GetConstructor(new[] {
                    typeof(MethodInfo) });
            MethodInfo patch = harmonyType == null ? null : harmonyType
                .GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .SingleOrDefault(value => value.Name == "Patch" &&
                    value.GetParameters().Length == 5 &&
                    typeof(MethodBase).IsAssignableFrom(value.GetParameters()[0]
                        .ParameterType));
            MethodInfo unpatchAll = harmonyType == null ? null : harmonyType
                .GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .SingleOrDefault(value => value.Name == "UnpatchAll" &&
                    value.ReturnType == typeof(void) &&
                    value.GetParameters().Length == 1 &&
                    value.GetParameters()[0].ParameterType == typeof(string));
            if (harmonyConstructor == null || methodConstructor == null ||
                patch == null || unpatchAll == null)
                throw new MissingMemberException(
                    "The loaded Harmony 2 patch contract is unavailable.");

            CraftMagicItemsTransactionGuard.Configure(contract);
            CraftMagicItemsConversionGuard.Configure(contract);
            _appliedPatches = 0;
            object harmony = harmonyConstructor.Invoke(new object[] {
                HarmonyOwner });
            try
            {
                Apply("equipment-index", harmony, patch, methodConstructor,
                    contract.AddItemIdForEnchantment,
                    Callback("BeforeEquipmentIndexPrefix"), null);
                Apply("crafting-feats", harmony, patch, methodConstructor,
                    contract.AddAllCraftingFeats, null,
                    Callback("AddAllCraftingFeatsPostfix"));
                Apply("recipe-category", harmony, patch, methodConstructor,
                    contract.RenderRecipeBased,
                    Callback("RenderRecipeBasedPrefix"),
                    Callback("RenderRecipeBasedPostfix"));
                Apply("enchant-candidate", harmony, patch, methodConstructor,
                    contract.CanEnchant, null, Callback("CanEnchantPostfix"));
                Apply("slot-boundary", harmony, patch, methodConstructor,
                    contract.BlueprintMatchesSlot, null,
                    Callback("BlueprintMatchesSlotPostfix"));
                Apply("authored-target-boundary", harmony, patch,
                    methodConstructor,
                    contract.ItemMatchesEnchantments, null,
                    Callback("ItemMatchesEnchantmentsPostfix"));
                Apply("recipe-applicability", harmony, patch,
                    methodConstructor, contract.RecipeApplies, null,
                    Callback("RecipeAppliesPostfix"));
                Apply("custom-guid-boundary", harmony, patch,
                    methodConstructor, contract.BuildCustomRecipeGuid,
                    Callback("BuildCustomRecipeGuidPrefix"), null);
                Apply("owned-state-transfer", harmony, patch,
                    methodConstructor, contract.CraftItem,
                    Callback("CraftItemPrefix"), null, null,
                    Callback("CraftItemFinalizer"));
                Apply("craft-payment", harmony, patch, methodConstructor,
                    contract.RenderCraftControl,
                    Callback("CraftControlPrefix"), null, null,
                    Callback("CraftControlFinalizer"));
                if (CraftMagicItemsTransactionGuard.WorkOnProjects != null)
                    Apply("timed-projects", harmony, patch, methodConstructor,
                        CraftMagicItemsTransactionGuard.WorkOnProjects,
                        Callback("WorkOnProjectsPrefix"), null, null,
                        Callback("WorkOnProjectsFinalizer"));
                else
                    // The provider's own method is not known. The two places
                    // where the game gives it time are, so projects of this mod
                    // are out of its reach there.
                    foreach (MethodInfo time in new[] {
                        typeof(RestController).GetMethod("ApplyRest",
                            new[] { typeof(UnitDescriptor) }),
                        typeof(CapitalCompanionLogic).GetMethod(
                            "OnFactActivate", Type.EmptyTypes) })
                        Apply("timed-projects-" + time.Name, harmony, patch,
                            methodConstructor, time,
                            Callback("CraftingTimePrefix"), null, null,
                            Callback("CraftingTimeFinalizer"));
                Apply("stashed-projects-save", harmony, patch,
                    methodConstructor, typeof(Player).GetMethod("PreSave",
                        Type.EmptyTypes),
                    Callback("PlayerPreSavePrefix"), null);
                Apply("stashed-projects", harmony, patch,
                    methodConstructor, typeof(Player).GetMethod("PostLoad",
                        Type.EmptyTypes), null,
                    Callback("PlayerPostLoadPostfix"));
                if (CraftMagicItemsTransactionGuard.BattleLog != null)
                    Apply("completion-message", harmony, patch,
                        methodConstructor,
                        CraftMagicItemsTransactionGuard.BattleLog,
                        Callback("BattleLogPrefix"), null);
                InstallOperationGuards(harmony, patch, methodConstructor);
                Apply("ammunition-ui-inner-seam", harmony, patch,
                    methodConstructor, contract.RenderMundane, null, null,
                    Callback("RenderMundaneTranspiler"));
                Apply("ammunition-project-target", harmony, patch,
                    methodConstructor, contract.CraftingProjectConstructor,
                    null, Callback("CraftingProjectPostfix"));
                Apply("ammunition-project-migration", harmony, patch,
                    methodConstructor, contract.GetCraftingTimer, null,
                    Callback("GetCraftingTimerPostfix"));
                Apply("toggle-observer", harmony, patch, methodConstructor,
                    contract.OnToggle, null, Callback("OnExternalToggleObservedPostfix"));
            }
            catch (Exception patchException)
            {
                Exception rollbackException = null;
                try
                {
                    unpatchAll.Invoke(harmony, new object[] { HarmonyOwner });
                }
                catch (Exception exception)
                {
                    rollbackException = exception;
                }
                if (rollbackException != null)
                    throw new InvalidOperationException(
                        "Harmony2 patch transaction and owner rollback failed;" +
                        "patch=" + ExceptionSummary(patchException) +
                        ";rollback=" + ExceptionSummary(rollbackException),
                        new AggregateException(patchException,
                            rollbackException));
                if (_context != null)
                    _context.Logger.Warning("craft-magic-items",
                        "harmony.patch-install-rollback", "owner=" +
                        HarmonyOwner + ";cause=" +
                        ExceptionSummary(patchException));
                throw;
            }

            lock (Gate)
            {
                _harmony = harmony;
                _patched = true;
            }
            InstallConversionPanels(contract, harmonyConstructor, patch,
                methodConstructor, unpatchAll);
            _context.Logger.Info("craft-magic-items",
                "harmony.installed",
                "owner=" + HarmonyOwner + ";patches=" + _appliedPatches +
                ";harmony=" +
                harmonyType.Assembly.GetName().Version + ";mundaneUiSeam=" +
                contract.MundaneUiAnchor.Identity);
            string projects = CraftMagicItemsTransactionGuard.ProjectsOff,
                upgrades = CraftMagicItemsTransactionGuard.UpgradesOff,
                reforging = CraftMagicItemsConversionGuard.ReforgeOff,
                looks = CraftMagicItemsConversionGuard.TransmuteOff;
            if (upgrades != null)
                _context.Logger.Warning("craft-magic-items",
                    "projects.unguarded", "missing=" + upgrades + ";" +
                    AssemblyIdentity(contract.Assembly) + ";ownItems=" +
                    (projects != null ? "allOrdersDeclined" :
                        "upgradesDeclined") +
                    ";existingProjects=waitAndCanBeCancelled;otherCrafting=unchanged");
            WarnUnguarded("reforging", reforging, contract);
            WarnUnguarded("appearance", looks, contract);
            CraftMagicItemsCompatibilityStatusRegistry.Limit(new[] {
                projects != null ? "crafting of this mod's items" :
                    upgrades != null ? "upgrades of this mod's items" : null,
                reforging != null ? "reforging them" : null,
                looks != null ? "changing their look" : null }.Where(value =>
                    value != null));
        }

        private static void WarnUnguarded(string operation, string reason,
            CraftMagicItemsContract contract)
        {
            if (reason != null) _context.Logger.Warning("craft-magic-items",
                "conversion.unguarded", "operation=" + operation +
                ";missing=" + reason + ";" +
                AssemblyIdentity(contract.Assembly) +
                ";ownWeapons=declined;otherItems=unchanged");
        }

        /// <summary>The two operations themselves are guarded even when a panel
        /// is not the known one; then items of this mod are declined.</summary>
        private static void InstallOperationGuards(object harmony,
            MethodInfo patch, ConstructorInfo methodConstructor)
        {
            foreach (MethodInfo operation in CraftMagicItemsConversionGuard
                .Operations)
                if (operation.Equals(CraftMagicItemsConversionGuard.Reforge))
                    Apply("reforge", harmony, patch, methodConstructor,
                        operation, Callback("ReforgePrefix"), null, null,
                        Callback("ReforgeFinalizer"));
                else if (operation.Equals(CraftMagicItemsConversionGuard
                        .Transmute))
                    Apply("transmute", harmony, patch, methodConstructor,
                        operation, Callback("TransmutePrefix"), null, null,
                        Callback("CraftControlFinalizer"));
                else Apply("unknown-conversion", harmony, patch,
                    methodConstructor, operation,
                    Callback("UnknownConversionPrefix"), null);
        }

        /// <summary>
        /// The panels belong to the provider and may change. Each group of
        /// patches stands alone: when one fails only its own patches are taken
        /// back, and only that operation is declined.
        /// </summary>
        private static void InstallConversionPanels(
            CraftMagicItemsContract contract, ConstructorInfo harmony,
            MethodInfo patch, ConstructorInfo method, MethodInfo unpatchAll)
        {
            // Items that were reforged earlier keep their ability either way.
            if (CraftMagicItemsConversionGuard.BuildBlueprint != null)
                Group("reforged-ability", harmony, unpatchAll, owner =>
                    Apply("reforged-ability", owner, patch, method,
                        CraftMagicItemsConversionGuard.BuildBlueprint, null,
                        Callback("BuildBlueprintPostfix")),
                    reason => CraftMagicItemsConversionGuard.TurnOff(true,
                        reason));
            // Without this every further upgrade of a reforged named weapon is
            // declined, so none is made then.
            if (CraftMagicItemsConversionGuard.BuildBlueprint != null &&
                CraftMagicItemsConversionGuard.KeepsDescriptions)
                Group("reforged-description", harmony, unpatchAll, owner =>
                    Apply("reforged-description", owner, patch, method,
                        contract.BuildCustomRecipeGuid,
                        Callback("ReforgedDescriptionPrefix"), null),
                    reason => CraftMagicItemsConversionGuard.TurnOff(true,
                        reason));
            if (CraftMagicItemsConversionGuard.Reforge != null &&
                CraftMagicItemsConversionGuard.ReforgeOff == null)
                Group("reforge-panel", harmony, unpatchAll, owner =>
                {
                    Apply("reforge-panel", owner, patch, method,
                        CraftMagicItemsConversionGuard.RenderReforge,
                        Callback("ReforgePanelPrefix"), null,
                        Callback("ReforgePanelTranspiler"),
                        Callback("ReforgePanelFinalizer"));
                    Apply("reforge-preview", owner, patch, method,
                        CraftMagicItemsConversionGuard.FindSourceRecipe, null,
                        Callback("FindSourceRecipePostfix"));
                }, reason => CraftMagicItemsConversionGuard.TurnOff(true,
                    reason));
            if (CraftMagicItemsConversionGuard.Transmute != null &&
                CraftMagicItemsConversionGuard.TransmuteOff == null)
                Group("transmute-panel", harmony, unpatchAll, owner =>
                {
                    Apply("transmute-panel", owner, patch, method,
                        CraftMagicItemsConversionGuard.RenderTransmute, null,
                        null, Callback("TransmutePanelTranspiler"));
                    Apply("appearance-group", owner, patch, method,
                        CraftMagicItemsConversionGuard.TransmuteGroup, null,
                        Callback("TransmuteGroupPostfix"));
                }, reason => CraftMagicItemsConversionGuard.TurnOff(false,
                    reason));
        }

        private static void Group(string name, ConstructorInfo harmony,
            MethodInfo unpatchAll, Action<object> install,
            Action<string> turnOff)
        {
            string id = HarmonyOwner + "." + name;
            object owner = harmony.Invoke(new object[] { id });
            int before = _appliedPatches;
            try { install(owner); }
            catch (Exception exception)
            {
                turnOff(name + ": " + ExceptionSummary(exception));
                unpatchAll.Invoke(owner, new object[] { id });
                _appliedPatches = before;
            }
        }

        private static void Apply(string identity, object harmony,
            MethodInfo patch, ConstructorInfo harmonyMethodConstructor,
            MethodBase target, MethodInfo prefix, MethodInfo postfix,
            MethodInfo transpiler = null, MethodInfo finalizer = null)
        {
            if (target == null) throw new ArgumentNullException("target");
            try
            {
                object prefixValue = prefix == null ? null :
                    harmonyMethodConstructor.Invoke(new object[] { prefix });
                // The provider's own work starts in a prefix too.
                if (prefix != null && prefix.Name == "CraftingTimePrefix")
                    harmonyMethodConstructor.DeclaringType.GetField("priority")
                        .SetValue(prefixValue, Priority.First);
                object postfixValue = postfix == null ? null :
                    harmonyMethodConstructor.Invoke(new object[] { postfix });
                object transpilerValue = transpiler == null ? null :
                    harmonyMethodConstructor.Invoke(new object[] {
                        transpiler });
                object finalizerValue = finalizer == null ? null :
                    harmonyMethodConstructor.Invoke(new object[] {
                        finalizer });
                patch.Invoke(harmony, new[] { target, prefixValue,
                    postfixValue, transpilerValue, finalizerValue });
                _appliedPatches++;
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    "Harmony2 patch failed at " + identity + ";target=" +
                    target.DeclaringType.FullName + "." + target.Name +
                    ";cause=" + ExceptionSummary(exception), exception);
            }
        }

        private static string ExceptionSummary(Exception exception)
        {
            var parts = new List<string>();
            Exception current = exception;
            for (int depth = 0; current != null && depth < 5; depth++)
            {
                parts.Add(current.GetType().FullName + ":" +
                    (current.Message ?? string.Empty).Replace('\r', ' ')
                        .Replace('\n', ' '));
                current = current.InnerException;
            }
            return string.Join(" -> ", parts.ToArray());
        }

        private static MethodInfo Callback(string name)
        {
            MethodInfo value = typeof(
                CraftMagicItemsOptionalExtensionCoordinator).GetMethod(name,
                    Static);
            if (value == null) throw new MissingMethodException(
                typeof(CraftMagicItemsOptionalExtensionCoordinator).FullName,
                name);
            return value;
        }

        private static void BeforeEquipmentIndexPrefix()
        {
            CraftMagicItemsReflectionBridge.AfterDataRead();
            CraftMagicItemsReflectionBridge.BeforeEquipmentIndexes();
        }

        private static void AddAllCraftingFeatsPostfix()
        {
            try
            {
                CraftMagicItemsReflectionBridge.ActivateMagicFeatCategories();
            }
            catch (Exception exception)
            {
                CraftMagicItemsReflectionBridge.ReportBoundaryFailure(
                    "magic-category-feat-activation", exception);
            }
        }

        private static void RenderRecipeBasedPrefix(object craftingData,
            out CraftMagicItemsReflectionBridge.CategoryScope __state)
        {
            CraftMagicItemsReflectionBridge.EnterRecipeCategory(craftingData,
                out __state);
        }

        private static void RenderRecipeBasedPostfix(
            CraftMagicItemsReflectionBridge.CategoryScope __state)
        { CraftMagicItemsReflectionBridge.ExitRecipeCategory(__state); }

        private static void CanEnchantPostfix(ItemEntity item,
            ref bool __result)
        {
            __result = __result ? !CraftMagicItemsReflectionBridge
                .ShouldRejectUpgrade(item) : CraftMagicItemsReflectionBridge
                .ShouldAdmitOwnedWeapon(item);
        }

        private static void BlueprintMatchesSlotPostfix(
            BlueprintItemEquipment blueprint, ref bool __result)
        {
            if (__result) __result = CraftMagicItemsReflectionBridge
                .IsCandidateAllowed(blueprint);
        }

        private static void ItemMatchesEnchantmentsPostfix(object[] __args,
            ref bool __result)
        {
            if (!__result || __args == null || __args.Length < 4) return;
            if (CraftMagicItemsReflectionBridge.ShouldRejectMatchingItem(
                    __args[0] as BlueprintItemEquipment,
                    __args[3] as BlueprintItemEquipment))
                __result = false;
        }

        private static void RecipeAppliesPostfix(object recipe,
            BlueprintItem blueprint, ref bool __result)
        {
            if (CraftMagicItemsReflectionBridge.IsReliableRecipe(recipe))
                __result = __result && CraftMagicItemsReflectionBridge
                    .ReliableAppliesTo(blueprint);
        }

        private static bool BuildCustomRecipeGuidPrefix(string originalGuid,
            IEnumerable<string> enchantments, ref string __result)
        {
            string blocked;
            bool allowed = CraftMagicItemsReflectionBridge
                .GuardCustomRecipeGuid(originalGuid, enchantments,
                    out blocked);
            if (!allowed) __result = blocked;
            return allowed;
        }

        private static bool CraftControlPrefix(object[] __args,
            out CraftMagicItemsTransactionGuard.PaymentScope __state)
        {
            return CraftMagicItemsTransactionGuard.BeforeCraftControl(__args,
                out __state);
        }

        private static void CraftControlFinalizer(
            CraftMagicItemsTransactionGuard.PaymentScope __state)
        { CraftMagicItemsTransactionGuard.AfterPayment(__state); }

        private static bool ReforgePrefix(ItemEntity __0,
            BlueprintItemEquipment __1,
            out CraftMagicItemsConversionGuard.ConversionScope __state)
        {
            return CraftMagicItemsConversionGuard.BeforeReforge(__0, __1,
                out __state);
        }

        private static void ReforgeFinalizer(
            CraftMagicItemsConversionGuard.ConversionScope __state)
        { CraftMagicItemsConversionGuard.AfterReforge(__state); }

        private static bool UnknownConversionPrefix(MethodBase __originalMethod,
            object[] __args)
        {
            return CraftMagicItemsConversionGuard.MayRunUnknown(
                __originalMethod.Name, __args);
        }

        private static bool TransmutePrefix(ItemEntity __0,
            out CraftMagicItemsTransactionGuard.PaymentScope __state)
        {
            return CraftMagicItemsConversionGuard.BeforeTransmute(__0,
                out __state);
        }

        private static void ReforgePanelPrefix()
        { CraftMagicItemsConversionGuard.EnterReforgePreview(); }

        private static void ReforgePanelFinalizer()
        { CraftMagicItemsConversionGuard.ExitReforgePreview(); }

        private static IEnumerable<CodeInstruction> ReforgePanelTranspiler(
            IEnumerable<CodeInstruction> instructions)
        {
            return CraftMagicItemsConversionGuard.ReforgePanel(instructions);
        }

        private static IEnumerable<CodeInstruction> TransmutePanelTranspiler(
            IEnumerable<CodeInstruction> instructions)
        {
            return CraftMagicItemsConversionGuard.TransmutePanel(instructions);
        }

        private static void FindSourceRecipePostfix(string __0,
            BlueprintItem __1, ref object __result)
        {
            CraftMagicItemsConversionGuard.PreviewRecipe(__0, __1,
                ref __result);
        }

        private static void ReforgedDescriptionPrefix(string originalGuid,
            ref string descriptionId)
        {
            CraftMagicItemsConversionGuard.ReforgedDescription(originalGuid,
                ref descriptionId);
        }

        private static void BuildBlueprintPostfix(BlueprintItemEquipment __0,
            string __result)
        {
            CraftMagicItemsConversionGuard.RestoreNamedAbility(__0, __result);
        }

        private static void TransmuteGroupPostfix(BlueprintItemEquipment __0,
            ref string __result)
        {
            __result = CraftMagicItemsConversionGuard.AppearanceGroup(__0,
                __result);
        }

        private static bool BattleLogPrefix(object[] __args)
        { return CraftMagicItemsTransactionGuard.MaySay(__args); }

        private static void WorkOnProjectsPrefix(UnitDescriptor __0,
            out CraftMagicItemsTransactionGuard.ProjectScope __state)
        { CraftMagicItemsTransactionGuard.BeforeWork(__0, out __state); }

        private static void CraftingTimePrefix(
            out List<CraftMagicItemsTransactionGuard.ProjectScope> __state)
        {
            __state = new List<CraftMagicItemsTransactionGuard.ProjectScope>();
            if (!IsProviderLive()) return;
            // Any crafter may be given time here, not only the one who rests.
            foreach (UnitEntityData unit in UIUtility.GetGroup(true))
            {
                CraftMagicItemsTransactionGuard.ProjectScope scope;
                CraftMagicItemsTransactionGuard.BeforeWork(unit.Descriptor,
                    out scope);
                if (scope != null) __state.Add(scope);
            }
        }

        private static void CraftingTimeFinalizer(
            List<CraftMagicItemsTransactionGuard.ProjectScope> __state)
        {
            foreach (CraftMagicItemsTransactionGuard.ProjectScope scope in
                __state) CraftMagicItemsTransactionGuard.AfterWork(scope);
        }

        private static void PlayerPreSavePrefix()
        {
            // A save must never fail over a crafting project.
            if (!IsProviderLive()) return;
            try { CraftMagicItemsTransactionGuard.BeforePlayerSave(); }
            catch (Exception exception)
            { _context.Logger.Failure("craft-magic-items",
                "stashed-projects.save-failed", "saveContinues=true",
                exception); }
        }

        private static void PlayerPostLoadPostfix()
        {
            if (!IsProviderLive()) return;
            // A load must never fail over a crafting project. A project that
            // stays detached waits for its firearm and can be cancelled.
            try { CraftMagicItemsTransactionGuard.AfterPlayerLoad(); }
            catch (Exception exception)
            { _context.Logger.Failure("craft-magic-items",
                "stashed-projects.failed", "projectsKept=true", exception); }
        }

        private static void WorkOnProjectsFinalizer(
            CraftMagicItemsTransactionGuard.ProjectScope __state)
        { CraftMagicItemsTransactionGuard.AfterWork(__state); }

        private static bool CraftItemPrefix(object[] __args,
            out CraftMagicItemsTransactionGuard.ReplacementScope __state)
        {
            return CraftMagicItemsTransactionGuard.BeforeReplacement(
                __args != null && __args.Length > 0 ? __args[0] as ItemEntity :
                    null, __args != null && __args.Length > 1 ? __args[1] as
                    ItemEntity : null, out __state);
        }

        private static Exception CraftItemFinalizer(Exception __exception,
            CraftMagicItemsTransactionGuard.ReplacementScope __state)
        {
            return CraftMagicItemsTransactionGuard.AfterReplacement(__state,
                __exception);
        }

        private static IEnumerable<CodeInstruction> RenderMundaneTranspiler(
            IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            CraftMagicItemsContract contract = Contract;
            if (contract == null) throw new InvalidOperationException(
                "CMI mundane UI contract was unavailable during patching.");
            return CraftMagicItemsMundaneUiTranspiler.Transpile(instructions,
                generator, contract.MundaneUiAnchor,
                contract.RecipeBasedType, contract.GetSelectedCrafter,
                typeof(CraftMagicItemsReflectionBridge).GetMethod(
                    "TryRenderSelectedAmmunition", Static));
        }

        private static void CraftingProjectPostfix(object __instance)
        {
            CraftMagicItemsReflectionBridge.NormalizeNewAmmunitionProject(
                __instance);
        }

        private static void GetCraftingTimerPostfix(object __result)
        {
            if (IsProviderLive()) CraftMagicItemsReflectionBridge
                .MigrateExistingAmmunitionProjects(__result);
        }

        private static void OnExternalToggleObservedPostfix(bool enabled)
        {
            if (!enabled)
            {
                CraftMagicItemsReflectionBridge.ExternalDisabled();
                lock (Gate) _lateAttachmentPending = false;
                CraftMagicItemsCompatibilityStatusRegistry.Update(
                    new CraftMagicItemsCompatibilityStatus(
                        CraftMagicItemsCompatibilityAvailability
                            .InstalledDisabled,
                        "CraftMagicItems was disabled through UMM.", 0, 0, 0));
            }
            else if (!CraftMagicItemsReflectionBridge.IsFinalized)
            {
                if (CraftMagicItemsReflectionBridge.IsFailed)
                    CraftMagicItemsCompatibilityStatusRegistry.Update(
                        new CraftMagicItemsCompatibilityStatus(
                            CraftMagicItemsReflectionBridge.IsUiFaulted ?
                                CraftMagicItemsCompatibilityAvailability
                                    .BridgeFaulted :
                                CraftMagicItemsCompatibilityAvailability
                                    .Incompatible,
                            "The KMG compatibility bridge failed closed earlier in this process.",
                            0, 0, 0));
                else
                    CraftMagicItemsCompatibilityStatusRegistry.Update(
                        new CraftMagicItemsCompatibilityStatus(
                            CraftMagicItemsCompatibilityAvailability.Pending,
                            "CraftMagicItems was enabled; awaiting its finalized data graph.",
                            0, 0, 0));
            }
            // UMM marks the entry active only after this call has returned, so
            // a check here would still see it switched off.
            ModContext context;
            lock (Gate) context = _context;
            if (enabled && context != null)
                AttachFirstUpdate(context, "observed-user-toggle");
        }

        internal static void RepeatTargetedFinalizationForQualification()
        {
            if (!TryFinalizeTargetedGraph("guarded-runtime-qualification",
                    true)) throw new InvalidOperationException(
                "The targeted CMI bridge is not ready for qualification.");
        }

        private static bool TryFinalizeTargetedGraph(string checkpoint,
            bool force = false)
        {
            ModContext context;
            UnityModManager.ModEntry entry;
            CraftMagicItemsContract contract;
            bool pending;
            lock (Gate)
            {
                context = _context;
                entry = _entry;
                contract = _contract;
                pending = _lateAttachmentPending;
            }
            if ((!force && !pending) || context == null || entry == null ||
                contract == null || !entry.Loaded || !entry.Active ||
                entry.ErrorOnLoading ||
                !(bool)contract.EnabledField.GetValue(null))
                return false;
            bool finalized = CraftMagicItemsReflectionBridge
                .TryFinalizeLateAttachment();
            if (!finalized) return false;
            lock (Gate) _lateAttachmentPending = false;
            context.Logger.Info("craft-magic-items", "targeted-finalization",
                "checkpoint=" + checkpoint + ";generation=" +
                CraftMagicItemsReflectionBridge.Snapshot.Generation);
            return true;
        }

        private static void Incompatible(string failedCheck, string detail,
            Exception exception)
        {
            ModContext context;
            bool log;
            lock (Gate)
            {
                context = _context;
                log = !_incompatibleLogged;
                _incompatibleLogged = true;
            }
            CraftMagicItemsCompatibilityStatusRegistry.Update(
                new CraftMagicItemsCompatibilityStatus(
                    CraftMagicItemsCompatibilityAvailability.Incompatible,
                    failedCheck, 0, 0, 0));
            if (!log || context == null) return;
            string message = "failedCheck=" + failedCheck + ";" + detail +
                ";the optional bridge was disabled without failing KMG";
            if (exception == null) context.Logger.Warning(
                "craft-magic-items", "contract.incompatible", message);
            else context.Logger.Failure("craft-magic-items",
                "contract.incompatible", message, exception);
        }

        private static string AssemblyIdentity(Assembly assembly)
        {
            string location = assembly == null ? null : assembly.Location;
            string hash = string.IsNullOrWhiteSpace(location) ||
                !File.Exists(location) ? "unavailable" : Sha256(location);
            string fileVersion = string.IsNullOrWhiteSpace(location) ?
                "unavailable" : FileVersionInfo.GetVersionInfo(location)
                    .FileVersion;
            return string.Format(CultureInfo.InvariantCulture,
                "assembly={0};assemblyVersion={1};fileVersion={2};mvid={3};sha256={4}",
                assembly.GetName().Name, assembly.GetName().Version,
                fileVersion, assembly.ManifestModule.ModuleVersionId, hash);
        }

        private static string Sha256(string path)
        {
            using (SHA256 value = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
                return BitConverter.ToString(value.ComputeHash(stream))
                    .Replace("-", string.Empty).ToLowerInvariant();
        }

        private static UnityModManager.ModEntry[] ReadEntries(
            UnityModManager.ModEntry current)
        {
            Type manager = current == null ? null :
                current.GetType().DeclaringType;
            FieldInfo field = manager == null ? null : manager.GetField(
                "modEntries", BindingFlags.Static | BindingFlags.Public |
                    BindingFlags.NonPublic);
            IEnumerable values = field == null ? null :
                field.GetValue(null) as IEnumerable;
            if (values == null) throw new InvalidOperationException(
                "The live UMM modEntries collection was unavailable.");
            return values.Cast<object>().Select(value => value as
                    UnityModManager.ModEntry)
                .Where(value => value != null).ToArray();
        }
    }
}
