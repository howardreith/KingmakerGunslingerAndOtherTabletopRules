using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Localization;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.BodyguardFeats;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Reloading;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerGunslinger.QuickDraw
{
    /// <summary>
    /// One general Quick Draw with provider compatibility. Runs once on the first UMM update, after every mod's
    /// LoadDictionary postfix has returned, so a provider's later publication can never race an early absence check.
    /// <list type="bullet">
    /// <item>Phase 1 (always): registers this mod's own fallback feat under a stable owned identity, so a save that
    /// holds it always deserializes.</item>
    /// <item>Phase 2, verified Proper Flanking 2: its Quick Draw stays canonical and the fallback stays unpublished. A
    /// fallback holder is granted the provider's own fact by the fallback, so the provider's runtime and
    /// prerequisites recognize the character without a second feat; only one Quick Draw is selectable and
    /// effective. The provider's three equipment-change prefixes, which also made stowing free, are removed and this
    /// mod's draw/stow handling applies to its holders instead.</item>
    /// <item>Phase 2, no provider: the fallback is published in the basic feat and combat (Fighter and Gunslinger
    /// bonus) feat selections.</item>
    /// <item>Phase 2, provider identity with unverified behavior: nothing is published or credited.</item>
    /// </list>
    /// </summary>
    internal static class QuickDrawModule
    {
        internal const string FallbackSymbol = "KMG.Feats.QuickDraw";
        private const string BasicFeatSelectionGuid = "247a4068296e8be42890143f451b4b45";
        private const string CombatFeatSelectionGuid = "41c8486641f7d6d4283ca9dae4147a9f";
        private const string IconDonorGuid = "797f25d709f559546b29e7bcb181cc74"; // native Improved Initiative
        private static readonly string[] ProviderPatchTypes =
        {
            "ProperFlanking20.QuickDraw.UnitViewHandsEquipment_HandleEquipmentSetChanged_Patch",
            "ProperFlanking20.QuickDraw.UnitViewHandsEquipment_HandleEquipmentSlotUpdated_Patch",
            "ProperFlanking20.QuickDraw.TurnController_HandleEquipmentSetChanged_Patch"
        };

        private static readonly object Gate = new object();
        private static ModContext _context;
        private static bool _installed, _attached, _completed, _providerDescriptionReplaced;
        private static string _status = "pending";
        private static BodyguardFeatPublicationTransaction<BlueprintFeature> _publication;
        private static int _providerPatchesRemoved;

        internal static string Status { get { lock (Gate) return _status; } }
        internal static bool FallbackPublished { get { lock (Gate) return _publication != null; } }
        internal static int ProviderPatchesRemoved { get { lock (Gate) return _providerPatchesRemoved; } }
        internal static bool ProviderDescriptionReplaced { get { lock (Gate) return _providerDescriptionReplaced; } }

        // One description for both versions (owner wording, 2026-12-08): the fallback feat and, with Proper Flanking 2,
        // the provider's own feat, whose name, identity and art are kept.
        internal const string Description =
            "Drawing any weapon is a free action. A weapon-set change still costs a move action if it puts away a " +
            "weapon, unless another ability makes that holster free.";

        internal static void Install(ModContext context)
        {
            if (context == null) return;
            lock (Gate)
            {
                _context = context;
                if (_installed) return;
                _installed = true;
                _attached = true;
            }
            FirearmHandlingCapabilities.QuickDrawSource = QuickDrawRuntime.HasQuickDraw;
            context.ModEntry.OnUpdate += OnUpdate;
        }

        private static void OnUpdate(UnityModManager.ModEntry entry, float delta)
        {
            ModContext context;
            lock (Gate)
            {
                if (_completed) return;
                context = _context;
            }
            if (context == null || !BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            if (BlueprintBootstrap.IsFailed)
            {
                Finish(context, "blocked: core blueprint initialization failed");
                return;
            }
            try
            {
                Initialize(context, BlueprintBootstrap.Library);
            }
            catch (Exception exception)
            {
                Finish(context, "failed: " + exception.GetType().Name);
                context.Logger.Failure("quick-draw", "initialize.failed",
                    "Quick Draw could not start; its changes were rolled back and other modules continue.", exception);
            }
        }

        private static void Finish(ModContext context, string status)
        {
            lock (Gate)
            {
                _completed = true;
                _status = status;
                if (_attached)
                {
                    _attached = false;
                    context.ModEntry.OnUpdate -= OnUpdate;
                }
            }
        }

        private static void Initialize(ModContext context, LibraryScriptableObject library)
        {
            string modDirectory = Path.GetDirectoryName(context.Assembly.Location);
            var registry = new BlueprintRegistry(library, BlueprintManifest.Load(modDirectory), context.Logger);
            BlueprintFeature fallback;
            try
            {
                fallback = registry.Register(FallbackSymbol, () => CreateFallback(library));
            }
            catch
            {
                registry.RollbackAll();
                throw;
            }

            // The KMG fallback carries the owner-supplied emblem; a provider's own Quick Draw keeps its art.
            OwnedIconAssignments.ApplyLate(registry, FallbackSymbol);

            BlueprintScriptableObject found;
            library.BlueprintsByAssetId.TryGetValue(QuickDrawRuntime.ProviderFeatureGuid, out found);
            var provider = found as BlueprintFeature;
            QuickDrawProviderMode mode = QuickDrawPolicy.DecideProvider(found != null,
                QuickDrawRuntime.IsVerifiedProvider(provider));
            QuickDrawRuntime.Configure(mode, provider, fallback);

            BodyguardFeatPublicationTransaction<BlueprintFeature> publication = null;
            switch (mode)
            {
                case QuickDrawProviderMode.FallbackPublished:
                    publication = Publish(library, fallback);
                    break;
                case QuickDrawProviderMode.ProviderCanonical:
                    // The provider's feat promised a free weapon-set switch; the adapter charges a move when the switch
                    // puts a weapon away, so its feat shows the fallback's description (its name and art are kept).
                    var access = BlueprintUnitFactAccess.Resolve();
                    LocalizedString providerDescription = access.GetDescription(provider);
                    try
                    {
                        access.SetDescription(provider, access.GetDescription(fallback));
                        GrantProviderEquivalence(fallback, provider);
                        lock (Gate) _providerPatchesRemoved = RemoveProviderEquipmentPatches(context);
                    }
                    catch
                    {
                        access.RestoreDescription(provider, providerDescription);
                        throw;
                    }
                    lock (Gate) _providerDescriptionReplaced = true;
                    break;
            }

            lock (Gate) _publication = publication;
            string status = "mode=" + mode + ";fallback=" + fallback.AssetGuid + ";published=" + (publication != null) +
                ";providerPatchesRemoved=" + _providerPatchesRemoved + ";providerDescriptionReplaced=" + _providerDescriptionReplaced;
            Finish(context, status);
            if (mode == QuickDrawProviderMode.ProviderUnverified)
                context.Logger.Warning("quick-draw", "provider.unverified",
                    "A blueprint uses Proper Flanking 2's Quick Draw identity but its behavior does not match the verified " +
                    "adapter; no Quick Draw is published or credited. " + status);
            else
                context.Logger.Info("quick-draw", "initialize.complete", status);
        }

        private static BlueprintFeature CreateFallback(LibraryScriptableObject library)
        {
            var feat = ScriptableObject.CreateInstance<BlueprintFeature>();
            feat.name = "KMG_QuickDraw_Feat";
            feat.Ranks = 1;
            feat.HideInUI = false;
            feat.IsClassFeature = false;
            feat.Groups = new[] { FeatureGroup.Feat, FeatureGroup.CombatFeat };
            var bab = ScriptableObject.CreateInstance<PrerequisiteStatValue>();
            bab.name = "$KMG_QuickDraw_BAB";
            bab.Stat = StatType.BaseAttackBonus;
            bab.Value = 1;
            feat.ComponentsArray = new BlueprintComponent[] { bab };
            BlueprintScriptableObject donor;
            Sprite icon = library.BlueprintsByAssetId.TryGetValue(IconDonorGuid, out donor) && donor is BlueprintUnitFact
                ? ((BlueprintUnitFact)donor).Icon : null;
            BlueprintUnitFactAccess.Resolve().Configure(feat,
                LocalizationService.Create("KMG.Feat.QuickDraw.Name", "Quick Draw"),
                LocalizationService.Create("KMG.Feat.QuickDraw.Description", Description),
                icon);
            return feat;
        }

        private static BodyguardFeatPublicationTransaction<BlueprintFeature> Publish(
            LibraryScriptableObject library, BlueprintFeature feat)
        {
            BlueprintFeatureSelection basic = BlueprintLibraryLookup.RequireExact<BlueprintFeatureSelection>(
                library, BasicFeatSelectionGuid, "native basic feat selection");
            BlueprintFeatureSelection combat = BlueprintLibraryLookup.RequireExact<BlueprintFeatureSelection>(
                library, CombatFeatSelectionGuid, "native combat (Fighter and Gunslinger bonus) feat selection");
            var surfaces = new[]
            {
                new BodyguardPublicationSurface<BlueprintFeature>("basic.Features", () => basic.Features, v => basic.Features = v),
                new BodyguardPublicationSurface<BlueprintFeature>("basic.AllFeatures", () => basic.AllFeatures, v => basic.AllFeatures = v),
                new BodyguardPublicationSurface<BlueprintFeature>("combat.Features", () => combat.Features, v => combat.Features = v),
                new BodyguardPublicationSurface<BlueprintFeature>("combat.AllFeatures", () => combat.AllFeatures, v => combat.AllFeatures = v)
            };
            return BodyguardFeatPublicationTransaction<BlueprintFeature>.Publish(surfaces, new[] { feat },
                value => value.AssetGuid, value => value.Name ?? string.Empty);
        }

        /// <summary>
        /// A saved fallback holder keeps a functional Quick Draw after the provider is added: the fallback grants the
        /// provider's own fact (sourced to the fallback, removed with it), which the provider's runtime and
        /// prerequisites recognize. Native selection then never offers the provider's feat to that character again.
        /// </summary>
        private static void GrantProviderEquivalence(BlueprintFeature fallback, BlueprintFeature provider)
        {
            if ((fallback.ComponentsArray ?? new BlueprintComponent[0]).OfType<AddFacts>().Any()) return;
            var grant = ScriptableObject.CreateInstance<AddFacts>();
            grant.name = "$KMG_QuickDraw_ProviderEquivalence";
            grant.Facts = new BlueprintUnitFact[] { provider };
            fallback.ComponentsArray = (fallback.ComponentsArray ?? new BlueprintComponent[0])
                .Concat(new BlueprintComponent[] { grant }).ToArray();
        }

        /// <summary>
        /// Removes exactly the provider's three Quick Draw equipment prefixes (identified by their declaring types),
        /// which made every set switch free including stowing. No other Harmony patch is touched.
        /// </summary>
        private static int RemoveProviderEquipmentPatches(ModContext context)
        {
            int removed = 0;
            var harmony = HarmonyInstance.Create("KMG.QuickDraw.ProviderAdapter");
            foreach (MethodInfo original in QuickDrawEquipmentPatches.PatchedMethods())
            {
                Patches info = original == null ? null : harmony.GetPatchInfo(original);
                if (info == null) continue;
                foreach (Patch prefix in info.Prefixes.ToArray())
                {
                    Type owner = prefix.patch == null ? null : prefix.patch.DeclaringType;
                    if (owner == null || !ProviderPatchTypes.Contains(owner.FullName)) continue;
                    harmony.Unpatch(original, prefix.patch);
                    removed++;
                }
            }
            if (removed != ProviderPatchTypes.Length)
                context.Logger.Warning("quick-draw", "provider.patches-unexpected",
                    "Expected " + ProviderPatchTypes.Length + " Proper Flanking 2 Quick Draw prefixes, removed " + removed +
                    "; set switching may keep the provider's free stowing.");
            return removed;
        }
    }
}
