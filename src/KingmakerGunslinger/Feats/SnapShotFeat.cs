using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.BodyguardFeats;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.FeatureModules;
using KingmakerGunslinger.QuickDraw;
using UnityEngine;

namespace KingmakerGunslinger.Feats
{
    /// <summary>
    /// One Snap Shot. Call of the Wild's own feat is the only one when that mod supplies it. Without it this mod offers its
    /// base feat: a focused ranged weapon in the main hand threatens within 5 feet and its reaction shots do not provoke
    /// (<see cref="SnapShotThreat"/>; the reactions themselves are CotwFirearmSnapShot's, which serves both feats).
    /// This mod's feat is always registered, so a character who has it can always be loaded. If Call of the Wild is added
    /// later, the feat gives that character Call of the Wild's Snap Shot and does nothing itself.
    /// </summary>
    internal static class SnapShotFeat
    {
        internal const string Symbol = "KMG.Feats.SnapShot";
        internal const string ProviderGuid = "cd0f3d027f524388816392715ff65488";
        internal const string PointBlankShotGuid = "0da0c194d6e1d43419eb8d990b28e0ab";
        internal const string RapidShotGuid = "9c928dc570bb9e54a9649b3ebfe47a41";
        internal const string ProviderThreatType = "CallOfTheWild.AooMechanics.AooWithRangedWeapon";
        internal const int RangeFeet = 5;
        private const string BasicFeatSelectionGuid = "247a4068296e8be42890143f451b4b45";
        private const string CombatFeatSelectionGuid = "41c8486641f7d6d4283ca9dae4147a9f";
        internal const string Description =
            "You threaten foes within 5 feet with a ranged weapon in your main hand if you have Weapon Focus with that weapon. " +
            "You can make attacks of opportunity with it, and those shots do not provoke attacks of opportunity. " +
            "A firearm must be loaded, or you must be able to reload it for free.";

        private static ModContext _context;

        internal static string Status { get; private set; }

        /// <summary>The one Snap Shot that other feats may require, or null while none is trustworthy.</summary>
        internal static BlueprintFeature Canonical { get; private set; }

        /// <summary>Whether this mod's own feat does the work, because no other mod supplies Snap Shot.</summary>
        internal static bool Standalone { get; private set; }

        internal static void Install(ModContext context)
        {
            if (context == null || _context != null) return;
            _context = context;
            Status = "pending";
            context.ModEntry.OnUpdate += Update;
        }

        // The first update comes after every mod has added its blueprints and before any save can be loaded.
        private static void Update(UnityModManagerNet.UnityModManager.ModEntry entry, float delta)
        {
            if (!BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            _context.ModEntry.OnUpdate -= Update;
            if (BlueprintBootstrap.IsFailed) { Status = "blocked"; return; }
            try
            {
                Status = Initialize(BlueprintBootstrap.Library);
                _context.Logger.Info("snap-shot", "initialize.complete", Status);
            }
            catch (Exception exception)
            {
                Canonical = null;
                Standalone = false;
                Status = "failed: " + exception.GetType().Name;
                _context.Logger.Failure("snap-shot", "initialize.failed", "Snap Shot is not offered by this mod; other feats continue.", exception);
            }
        }

        private static string Initialize(LibraryScriptableObject library)
        {
            var pointBlank = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library, PointBlankShotGuid, "native Point-Blank Shot");
            var rapid = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library, RapidShotGuid, "native Rapid Shot");
            BlueprintParametrizedFeature focus = FirearmFeatOwnership.WeaponFocus;
            if (focus == null) throw new InvalidOperationException("Weapon Focus is not available.");
            var registry = new BlueprintRegistry(library,
                BlueprintManifestGeneration.Shared.For(library, Path.GetDirectoryName(_context.Assembly.Location)), _context.Logger);
            BlueprintFeature feat;
            try { feat = registry.Register(Symbol, () => Create("KMG_SnapShot_Feat")); }
            catch { registry.RollbackAll(); throw; }
            feat.ComponentsArray = new BlueprintComponent[] { Stat(StatType.Dexterity, 13), Requires(pointBlank), Requires(rapid), Requires(focus),
                Stat(StatType.BaseAttackBonus, 6), Component<SnapShotThreat>("$KMG_SnapShot_Threat") };
            BlueprintUnitFactAccess.Resolve().Configure(feat, LocalizationService.Create("KMG.Feat.SnapShot.Name", "Snap Shot"),
                LocalizationService.Create("KMG.Feat.SnapShot.Description", Description), null);
            OwnedIconAssignments.ApplyLate(registry, Symbol);

            BlueprintScriptableObject found;
            library.BlueprintsByAssetId.TryGetValue(ProviderGuid, out found);
            var provider = found as BlueprintFeature;
            QuickDrawProviderMode mode = QuickDrawPolicy.DecideProvider(found != null, Threatens(provider));
            bool offered = false;
            switch (mode)
            {
                case QuickDrawProviderMode.ProviderCanonical:
                    // The other mod's own fact is what its rules and requirements look for. It is removed with this feat.
                    var grant = Component<AddFacts>("$KMG_SnapShot_ProviderEquivalence");
                    grant.Facts = new BlueprintUnitFact[] { provider };
                    feat.ComponentsArray = feat.ComponentsArray.Concat(new BlueprintComponent[] { grant }).ToArray();
                    Canonical = provider;
                    break;
                case QuickDrawProviderMode.FallbackPublished:
                    offered = Offer(library, feat);
                    Canonical = feat;
                    Standalone = true;
                    break;
            }
            return "mode=" + mode + ";offered=" + offered;
        }

        private static bool Threatens(BlueprintFeature provider)
        {
            return provider != null && (provider.ComponentsArray ?? new BlueprintComponent[0])
                .Count(value => value != null && value.GetType().FullName == ProviderThreatType) == 1;
        }

        /// <summary>Offers a combat feat among the ordinary feats and the Fighter and Gunslinger bonus feats, if the module is on.</summary>
        internal static bool Offer(LibraryScriptableObject library, BlueprintFeature feat)
        {
            if (!new FeatureModulePublicationPlan(_context.FeatureModules.Active).GunslingerFeats) return false;
            var basic = BlueprintLibraryLookup.RequireExact<BlueprintFeatureSelection>(library, BasicFeatSelectionGuid, "native basic feat selection");
            var combat = BlueprintLibraryLookup.RequireExact<BlueprintFeatureSelection>(library, CombatFeatSelectionGuid,
                "native combat (Fighter and Gunslinger bonus) feat selection");
            BodyguardFeatPublicationTransaction<BlueprintFeature>.Publish(new[]
            {
                new BodyguardPublicationSurface<BlueprintFeature>("basic.Features", () => basic.Features, v => basic.Features = v),
                new BodyguardPublicationSurface<BlueprintFeature>("basic.AllFeatures", () => basic.AllFeatures, v => basic.AllFeatures = v),
                new BodyguardPublicationSurface<BlueprintFeature>("combat.Features", () => combat.Features, v => combat.Features = v),
                new BodyguardPublicationSurface<BlueprintFeature>("combat.AllFeatures", () => combat.AllFeatures, v => combat.AllFeatures = v)
            }, new[] { feat }, value => value.AssetGuid, value => value.Name ?? string.Empty);
            return true;
        }

        internal static BlueprintFeature Create(string name)
        {
            var feat = ScriptableObject.CreateInstance<BlueprintFeature>();
            feat.name = name;
            feat.Ranks = 1;
            feat.Groups = new[] { FeatureGroup.Feat, FeatureGroup.CombatFeat };
            feat.ComponentsArray = new BlueprintComponent[0];
            return feat;
        }

        internal static T Component<T>(string name) where T : BlueprintComponent
        {
            var component = ScriptableObject.CreateInstance<T>();
            component.name = name;
            return component;
        }

        internal static PrerequisiteFeature Requires(BlueprintFeature feature)
        {
            var needed = Component<PrerequisiteFeature>("$KMG_Requires_" + feature.name);
            needed.Feature = feature;
            return needed;
        }

        internal static PrerequisiteStatValue Stat(StatType stat, int value)
        {
            var needed = Component<PrerequisiteStatValue>("$KMG_Requires_" + stat);
            needed.Stat = stat;
            needed.Value = value;
            return needed;
        }

        /// <summary>Whether this is a bow, crossbow or thrown weapon (not a firearm) that its wielder has Weapon Focus with.</summary>
        internal static bool IsFocusedRangedWeapon(UnitDescriptor unit, ItemEntityWeapon weapon)
        {
            BlueprintParametrizedFeature focus = FirearmFeatOwnership.WeaponFocus;
            return unit != null && weapon != null && focus != null && weapon.Blueprint.IsRanged && !weapon.Blueprint.IsNatural &&
                !ExactEquippedFirearmResolver.IsMarkedFirearm(weapon) && unit.Progression.Features.Enumerable.Any(fact =>
                    ReferenceEquals(fact.Blueprint, focus) && !ReferenceEquals(fact.Param, null) && fact.Param.WeaponCategory == weapon.Blueprint.Category);
        }
    }

    /// <summary>This mod's Snap Shot on one character: who has it, and its shots that do not provoke.</summary>
    internal sealed class SnapShotThreat : RuleInitiatorLogicComponent<RuleAttackRoll>
    {
        private static readonly ConditionalWeakTable<UnitDescriptor, SnapShotThreat> Owners = new ConditionalWeakTable<UnitDescriptor, SnapShotThreat>();

        internal static SnapShotThreat Of(UnitDescriptor unit)
        {
            SnapShotThreat feat;
            return unit != null && Owners.TryGetValue(unit, out feat) ? feat : null;
        }

        public override void OnTurnOn()
        {
            Owners.Remove(Owner);
            Owners.Add(Owner, this);
        }

        public override void OnTurnOff()
        {
            if (ReferenceEquals(Of(Owner), this)) Owners.Remove(Owner);
        }

        public override void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            RuleAttackWithWeapon attack = evt == null ? null : evt.RuleAttackWithWeapon;
            if (SnapShotFeat.Standalone && attack != null && attack.IsAttackOfOpportunity && evt.Weapon != null && evt.Weapon.Blueprint.IsRanged)
                evt.DoNotProvokeAttacksOfOpportunity = true;
        }

        public override void OnEventDidTrigger(RuleAttackRoll evt) { }
    }
}
