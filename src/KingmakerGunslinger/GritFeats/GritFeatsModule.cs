using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.BodyguardFeats;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Deeds;
using KingmakerGunslinger.FeatureModules;
using KingmakerGunslinger.Grit;
using KingmakerGunslinger.QuickDraw;
using KingmakerGunslinger.Reloading;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerGunslinger.GritFeats
{
    /// <summary>
    /// The grit feats: Gun Twirling (both benefits), Extra Grit and Signature Deed, all for owners of the
    /// class grit feature. Runs once on the first UMM update after every LoadDictionary postfix, so Call of the Wild's
    /// optional feint feats are resolved by exact identity whatever the load order. Phase 1 registers every
    /// save-referenced identity; phase 2 publishes into the native feat selections and rolls back alone on failure.
    /// <para>Amateur Gunslinger and its keep/trade choices are retired (owner decision, 2026-12-09): their four
    /// released identities stay registered, hidden and unpublished, only so older saves deserialize;
    /// <see cref="AmateurRetirement"/> removes the grants attributable to them when such a save loads.</para>
    /// </summary>
    internal static class GritFeatsModule
    {
        internal const string AmateurSymbol = "KMG.Feats.AmateurGunslinger";
        internal const string ExtraGritSymbol = "KMG.Feats.ExtraGrit";
        internal const string ExchangeSymbol = "KMG.Feats.AmateurGunslinger.Exchange";
        internal const string ExchangeForExtraGritSymbol = "KMG.Feats.AmateurGunslinger.ExchangeForExtraGrit";
        internal const string KeepAmateurSymbol = "KMG.Feats.AmateurGunslinger.KeepAmateur";
        internal const string GunTwirlingSymbol = "KMG.Feats.GunTwirling";
        internal const string FeintSymbol = "KMG.Feats.GunTwirling.Feint";
        internal const string FeintTargetSymbol = "KMG.Feats.GunTwirling.FeintTarget";

        private const string BasicFeatSelectionGuid = "247a4068296e8be42890143f451b4b45";
        private const string CombatFeatSelectionGuid = "41c8486641f7d6d4283ca9dae4147a9f";
        private const string WeaponFocusGuid = "1e1f627d26ad36f43bbd26cc2bf8ac7e";
        private const string DazzlingDisplayGuid = "bcbd674ec70ff6f4894bb5f07b6f4095";
        // Call of the Wild's optional feint feats (installed blueprints.txt), verified by internal name too.
        private const string CotwImprovedFeintGuid = "c83ab6231c1b43eb8edb05835aa7789b";
        private const string CotwGreaterFeintGuid = "7a5c5d9cfe254079816b9731186c8808";
        private const string CotwRangedFeintGuid = "71abadf0e9824858ad2a5ca5728483a3";
        private const string CotwGreaterFeintBuffGuid = "3cd99aa7f380453bbfe7f97e9db747d8";

        private static readonly object Gate = new object();
        private static ModContext _context;
        private static bool _installed, _attached, _completed;
        private static string _status = "pending";
        private static Set _set;

        internal static string Status { get { lock (Gate) return _status; } }
        internal static Set Blueprints { get { lock (Gate) return _set; } }
        internal static BlueprintUnitFact ImprovedFeint { get; private set; }

        internal sealed class Set
        {
            // Retired legacy identities (registered for deserialization only; never offered).
            internal BlueprintFeatureSelection Amateur;
            internal BlueprintFeature ExtraGrit, ExchangeForExtraGrit, KeepAmateur, GunTwirling;
            internal BlueprintFeatureSelection Exchange;
            internal BlueprintAbility Feint;
            internal BlueprintBuff FeintTarget;
            internal BlueprintAbilityResource Grit;
            internal BlueprintUnitFact[] ClassGrit;
            internal SignatureDeedBlueprints.Set SignatureDeed;
        }

        private static string ImprovedFeintText
        {
            get { return ImprovedFeint != null ? " With Improved Feint, this takes a move action." : string.Empty; }
        }

        internal static string GunTwirlingDescription =>
            "Spend 1 grit as a standard action to feint with a one-handed firearm for which you have Weapon Focus." + ImprovedFeintText + " If you succeed at a Bluff check against a foe within 30 feet who can see you, it loses its Dexterity bonus to AC against your next melee attack before the end of your next turn.\n\nWith Ranged Feint, that attack can be ranged. You spend the grit even if the check fails. You need no ammunition.\n\nWith Quick Draw and at least 1 grit, you can also holster a one-handed firearm as a free action. Holstering still provokes attacks of opportunity.\n\nThe DC is 10 + the target’s base attack bonus + its Wisdom modifier, or 10 + its Perception bonus if trained and higher. Increase the DC by 4 for nonhumanoids or by 8 for creatures with Intelligence 1–2. Mindless creatures are immune.\n\nRequires Dazzling Display, Weapon Focus and the grit class feature.";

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
            FirearmHandlingCapabilities.FreeFirearmHolsterSource = HasFreeFirearmHolster;
            FirearmHandlingCapabilities.FreeFirearmHolsterWithGritSource = HasFreeFirearmHolsterWithGrit;
            FirearmHandlingCapabilities.CanRegainGritSource = CanRegainGrit;
            context.ModEntry.OnUpdate += OnUpdate;
        }

        internal static bool HasFreeFirearmHolster(UnitDescriptor unit, Kingmaker.Items.ItemEntityWeapon weapon)
        {
            Set set = Blueprints;
            if (set == null || unit == null || weapon == null || !GritOwnership.HasClassGrit(unit)) return false;
            int grit = unit.Resources.ContainsResource(set.Grit) ? unit.Resources.GetResourceAmount(set.Grit) : 0;
            return GritFeatPolicy.FreeFirearmHolster(unit.HasFact(set.GunTwirling), QuickDrawRuntime.HasQuickDraw(unit),
                grit, Actions.ExactEquippedFirearmResolver.IsMarkedFirearm(weapon) && !weapon.Blueprint.IsTwoHanded);
        }

        /// <summary>Gun Twirling's free holster judged as if the unit had 1 grit (planning a whole firing sequence).</summary>
        internal static bool HasFreeFirearmHolsterWithGrit(UnitDescriptor unit, Kingmaker.Items.ItemEntityWeapon weapon)
        {
            Set set = Blueprints;
            if (set == null || unit == null || weapon == null || !GritOwnership.HasClassGrit(unit)) return false;
            return GritFeatPolicy.FreeFirearmHolster(unit.HasFact(set.GunTwirling), QuickDrawRuntime.HasQuickDraw(unit),
                1, Actions.ExactEquippedFirearmResolver.IsMarkedFirearm(weapon) && !weapon.Blueprint.IsTwoHanded);
        }

        /// <summary>
        /// An owner of the class grit feature with a grit pool (maximum above zero) can regain grit during a firing
        /// sequence. A leftover pool without the class feature regains nothing.
        /// </summary>
        internal static bool CanRegainGrit(UnitDescriptor unit)
        {
            Set set = Blueprints;
            return set != null && unit != null && GritOwnership.HasClassGrit(unit) &&
                unit.Resources.ContainsResource(set.Grit) && set.Grit.GetMaxAmount(unit) > 0;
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
            if (BlueprintBootstrap.IsFailed || BlueprintBootstrap.GunslingerClass == null)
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
                context.Logger.Failure("grit-feats", "initialize.failed",
                    "The grit feats could not start; their changes were rolled back and other modules continue.", exception);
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

        private static T Optional<T>(LibraryScriptableObject library, string guid, string internalName) where T : BlueprintScriptableObject
        {
            BlueprintScriptableObject found;
            return library.BlueprintsByAssetId.TryGetValue(guid, out found) && found is T && found.name == internalName
                ? (T)found : null;
        }

        private static void Initialize(ModContext context, LibraryScriptableObject library)
        {
            GunslingerClassBlueprintSet gunslinger = BlueprintBootstrap.GunslingerClass;
            var weaponFocus = BlueprintLibraryLookup.RequireExact<BlueprintParametrizedFeature>(library, WeaponFocusGuid, "native Weapon Focus");
            var dazzling = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library, DazzlingDisplayGuid, "native Dazzling Display");
            var classGrit = new List<BlueprintUnitFact>(GritOwnership.ClassGritFacts(gunslinger));
            ImprovedFeint = Optional<BlueprintFeature>(library, CotwImprovedFeintGuid, "ImprovedFeintFeature");
            var greaterFeint = Optional<BlueprintFeature>(library, CotwGreaterFeintGuid, "GreaterFeintFeature");
            var rangedFeint = Optional<BlueprintFeature>(library, CotwRangedFeintGuid, "RangedFeintFeature");
            var greaterFeintBuff = Optional<BlueprintBuff>(library, CotwGreaterFeintBuffGuid, "GreaterFeintBuff");

            string modDirectory = Path.GetDirectoryName(context.Assembly.Location);
            var registry = new BlueprintRegistry(library, BlueprintManifestGeneration.Shared.For(library, modDirectory), context.Logger);
            var set = new Set { Grit = gunslinger.Grit.Resource, ClassGrit = classGrit.ToArray() };
            var fields = BlueprintUnitFactAccess.Resolve();
            Sprite gritIcon = gunslinger.Grit.Feature.Icon;
            Sprite deedIcon = gunslinger.DeedTiers != null && gunslinger.DeedTiers.Length > 0 ? gunslinger.DeedTiers[0].Icon : gritIcon;
            Sprite twirlIcon = dazzling.Icon;
            try
            {
                set.ExtraGrit = registry.Register(ExtraGritSymbol, () => Feature("KMG_ExtraGrit_Feat", GritFeatPolicy.ExtraGritRankCeiling,
                    new[] { FeatureGroup.Feat }));
                // Retired: registered (hidden) so a saved Amateur Gunslinger and its selection history deserialize.
                set.Amateur = registry.Register(AmateurSymbol, () =>
                {
                    var selection = ScriptableObject.CreateInstance<BlueprintFeatureSelection>();
                    selection.name = "KMG_AmateurGunslinger_Selection";
                    selection.Ranks = 1;
                    selection.IsClassFeature = false;
                    selection.HideInUI = true;
                    selection.Groups = new[] { FeatureGroup.None };
                    selection.Mode = SelectionMode.OnlyNew;
                    selection.Group = FeatureGroup.None;
                    selection.AllFeatures = new BlueprintFeature[] { gunslinger.Deadeye.Feature, gunslinger.Dodge.Feature, gunslinger.QuickClear.Feature };
                    selection.Features = selection.AllFeatures;
                    selection.ComponentsArray = new BlueprintComponent[0];
                    return selection;
                });
                set.Exchange = registry.Register(ExchangeSymbol, () =>
                {
                    var selection = ScriptableObject.CreateInstance<BlueprintFeatureSelection>();
                    selection.name = "KMG_AmateurGunslinger_Exchange_Selection";
                    selection.Ranks = 1;
                    selection.IsClassFeature = true;
                    selection.HideInUI = true;
                    selection.Groups = new[] { FeatureGroup.None };
                    selection.Mode = SelectionMode.OnlyNew;
                    selection.ComponentsArray = new BlueprintComponent[0];
                    return selection;
                });
                set.ExchangeForExtraGrit = registry.Register(ExchangeForExtraGritSymbol, () =>
                    Hidden(Feature("KMG_AmateurGunslinger_ExchangeForExtraGrit", 1, new[] { FeatureGroup.None })));
                set.KeepAmateur = registry.Register(KeepAmateurSymbol, () =>
                    Hidden(Feature("KMG_AmateurGunslinger_Keep", 1, new[] { FeatureGroup.None })));
                set.FeintTarget = registry.Register(FeintTargetSymbol, () =>
                {
                    var buff = ScriptableObject.CreateInstance<BlueprintBuff>();
                    buff.name = "KMG_GunTwirling_FeintTarget_Buff";
                    // One instance per performer: the logic replaces only the same performer's earlier instance.
                    buff.Stacking = StackingType.Stack;
                    buff.ComponentsArray = new BlueprintComponent[0];
                    buff.FxOnStart = new Kingmaker.ResourceLinks.PrefabLink();
                    buff.FxOnRemove = new Kingmaker.ResourceLinks.PrefabLink();
                    return buff;
                });
                set.Feint = registry.Register(FeintSymbol, () =>
                {
                    var ability = ScriptableObject.CreateInstance<BlueprintAbility>();
                    ability.name = "KMG_GunTwirling_Feint_Ability";
                    ability.Type = AbilityType.Extraordinary;
                    ability.Range = AbilityRange.Custom;
                    ability.CustomRange = new Kingmaker.Utility.Feet(GritFeatPolicy.GunTwirlingFeintRangeFeet);
                    ability.CanTargetEnemies = true;
                    ability.CanTargetFriends = false;
                    ability.CanTargetSelf = false;
                    ability.CanTargetPoint = false;
                    ability.SpellResistance = false;
                    ability.EffectOnEnemy = AbilityEffectOnUnit.Harmful;
                    ability.EffectOnAlly = AbilityEffectOnUnit.None;
                    ability.ActionType = UnitCommand.CommandType.Standard;
                    ability.Animation = Kingmaker.Visual.Animation.Kingmaker.Actions.UnitAnimationActionCastSpell.CastAnimationStyle.Immediate;
                    ability.ComponentsArray = new BlueprintComponent[0];
                    ability.ResourceAssetIds = new string[0];
                    return ability;
                });
                set.GunTwirling = registry.Register(GunTwirlingSymbol, () => Feature("KMG_GunTwirling_Feat", 1,
                    new[] { FeatureGroup.Feat }));
                set.SignatureDeed = SignatureDeedBlueprints.Register(registry);
            }
            catch
            {
                registry.RollbackAll();
                throw;
            }

            // Components and presentation (own blueprints only).
            var combat = BlueprintLibraryLookup.RequireExact<BlueprintFeatureSelection>(library, CombatFeatSelectionGuid,
                "native combat (Fighter and Gunslinger bonus) feat selection");
            var basic = BlueprintLibraryLookup.RequireExact<BlueprintFeatureSelection>(library, BasicFeatSelectionGuid,
                "native basic feat selection");
            BlueprintUnitFact[] gritSources = classGrit.ToArray();

            // Retired Amateur Gunslinger: only the cleanup of the grit pool it added survives (AmateurRetirement).
            var amateurGrit = Component<AmateurGritComponent>("$KMG_AmateurGunslinger_Grit");
            amateurGrit.Resource = set.Grit;
            amateurGrit.ClassGritFacts = set.ClassGrit;
            set.Amateur.ComponentsArray = new BlueprintComponent[] { amateurGrit };
            fields.Configure(set.Amateur, LocalizationService.Create("KMG.Feat.AmateurGunslinger.Name", "Amateur Gunslinger"),
                LocalizationService.Create("KMG.Feat.AmateurGunslinger.Retired", RetiredDescription), deedIcon);

            var extraBonus = Component<ExtraGritBonus>("$KMG_ExtraGrit_Bonus");
            extraBonus.Resource = set.Grit;
            var extraSource = Component<PrerequisiteGritSource>("$KMG_ExtraGrit_GritSource");
            extraSource.Sources = gritSources;
            var extraRepeat = Component<PrerequisiteExtraGritRepeat>("$KMG_ExtraGrit_Repeat");
            extraRepeat.ExtraGrit = set.ExtraGrit;
            extraRepeat.GunslingerClass = gunslinger.CharacterClass;
            set.ExtraGrit.ComponentsArray = new BlueprintComponent[] { extraSource, extraRepeat,
                Route(combat, gunslinger.CharacterClass, "$KMG_ExtraGrit_Route"), extraBonus };
            fields.Configure(set.ExtraGrit, LocalizationService.Create("KMG.Feat.ExtraGrit.Name", "Extra Grit"),
                LocalizationService.Create("KMG.Feat.ExtraGrit.Description",
                    "Increase your starting and maximum grit by 2. Gunslingers can take this feat more than once. Its effects stack. Requires the grit class feature."), gritIcon);

            // Retired keep/trade choices. A completed trade keeps its Extra Grit (the trade fact's AddFacts) so a saved
            // trade loses nothing; the choices themselves are never offered again.
            var exchangeGrant = Component<AddFacts>("$KMG_AmateurGunslinger_ExchangeGrant");
            exchangeGrant.Facts = new BlueprintUnitFact[] { set.ExtraGrit };
            set.ExchangeForExtraGrit.ComponentsArray = new BlueprintComponent[] { exchangeGrant };
            fields.Configure(set.ExchangeForExtraGrit, LocalizationService.Create("KMG.Feat.AmateurExchange.Extra.Name",
                "Trade Amateur Gunslinger for Extra Grit"), LocalizationService.Create("KMG.Feat.AmateurExchange.Retired",
                RetiredDescription), gritIcon);
            set.KeepAmateur.ComponentsArray = new BlueprintComponent[0];
            fields.Configure(set.KeepAmateur, LocalizationService.Create("KMG.Feat.AmateurExchange.Keep.Name",
                "Keep Amateur Gunslinger"), LocalizationService.Create("KMG.Feat.AmateurExchange.Retired", RetiredDescription),
                deedIcon);
            set.Exchange.AllFeatures = new[] { set.ExchangeForExtraGrit, set.KeepAmateur };
            set.Exchange.Features = set.Exchange.AllFeatures;
            fields.Configure(set.Exchange, LocalizationService.Create("KMG.Feat.AmateurExchange.Name", "Amateur Gunslinger Trade"),
                LocalizationService.Create("KMG.Feat.AmateurExchange.Retired", RetiredDescription), gritIcon);

            var effect = Component<GunTwirlingFeintEffect>("$KMG_GunTwirling_FeintEffect");
            effect.RangedFeintFact = rangedFeint;
            set.FeintTarget.ComponentsArray = new BlueprintComponent[] { effect };
            fields.Configure(set.FeintTarget, LocalizationService.Create("KMG.Buff.GunTwirlingFeint.Name", "Feinted"),
                LocalizationService.Create("KMG.Buff.GunTwirlingFeint.Description",
                    "This creature loses its Dexterity bonus to AC against the gunslinger’s next melee attack. The feint expires at the end of the gunslinger’s next turn. With Ranged Feint, a ranged attack also qualifies."), twirlIcon);

            var resource = Component<AbilityResourceLogic>("$KMG_GunTwirling_Grit");
            resource.RequiredResource = set.Grit;
            resource.IsSpendResource = true;
            resource.Amount = 1;
            var firearm = Component<GunTwirlingFirearmRequirement>("$KMG_GunTwirling_Firearm");
            firearm.WeaponFocus = weaponFocus;
            var targetCheck = Component<GunTwirlingFeintTargetRequirement>("$KMG_GunTwirling_Target");
            var logic = Component<GunTwirlingFeintLogic>("$KMG_GunTwirling_Logic");
            logic.FeintTarget = set.FeintTarget;
            logic.GreaterFeintFact = greaterFeint;
            logic.GreaterFeintBuff = greaterFeintBuff;
            set.Feint.ComponentsArray = new BlueprintComponent[] { resource, firearm, targetCheck, logic };
            fields.Configure(set.Feint, LocalizationService.Create("KMG.Ability.GunTwirlingFeint.Name", "Gun Twirling Feint"),
                LocalizationService.Create("KMG.Ability.GunTwirlingFeint.Description", "Spend 1 grit as a standard action to feint with a one-handed firearm for which you have Weapon Focus." + ImprovedFeintText + " Choose a foe within 30 feet who can see you. On a successful Bluff check, the foe loses its Dexterity bonus to AC against your next melee attack before the end of your next turn. With Ranged Feint, that attack can be ranged. Mindless creatures are immune. You spend the grit even if the check fails."), twirlIcon);

            var focus = Component<PrerequisiteFeature>("$KMG_GunTwirling_WeaponFocus");
            focus.Feature = weaponFocus;
            var display = Component<PrerequisiteFeature>("$KMG_GunTwirling_DazzlingDisplay");
            display.Feature = dazzling;
            var twirlSource = Component<PrerequisiteGritSource>("$KMG_GunTwirling_GritSource");
            twirlSource.Sources = gritSources;
            var grant = Component<AddFacts>("$KMG_GunTwirling_GrantFeint");
            grant.Facts = new BlueprintUnitFact[] { set.Feint };
            set.GunTwirling.ComponentsArray = new BlueprintComponent[] { focus, display, twirlSource,
                Route(combat, gunslinger.CharacterClass, "$KMG_GunTwirling_Route"), grant };
            fields.Configure(set.GunTwirling, LocalizationService.Create("KMG.Feat.GunTwirling.Name", "Gun Twirling"),
                LocalizationService.Create("KMG.Feat.GunTwirling.Description", GunTwirlingDescription), twirlIcon);
            SignatureDeedBlueprints.Configure(set.SignatureDeed, gunslinger, gritSources,
                Route(combat, gunslinger.CharacterClass, "$KMG_SignatureDeed_Route"), gritIcon);
            SignatureDeedRuntime.Configure(set.SignatureDeed.Choices, set.SignatureDeed.Used);
            // Owner-supplied emblems replace the native donor sprites above on these exact identities.
            OwnedIconAssignments.ApplyLate(registry, new[] { GunTwirlingSymbol, FeintSymbol, FeintTargetSymbol, ExtraGritSymbol }
                .Concat(SignatureDeedBlueprints.Symbols).ToArray());

            lock (Gate) _set = set;

            // Phase 2: publication under the active feature-module policy (rolled back alone). Registration above is
            // unconditional so saves that reference these identities resolve with the module's offers turned off.
            var plan = new FeatureModulePublicationPlan(context.FeatureModules.Active);
            GritFeatPolicy.PublicationDecision decision = GritFeatPolicy.Publication(plan.GunslingerFeats);
            BodyguardFeatPublicationTransaction<BlueprintFeature> basicPublication = null, combatPublication = null;
            try
            {
                if (decision.OfferFeats)
                {
                    basicPublication = Publish(basic, "basic", new BlueprintFeature[] { set.ExtraGrit, set.GunTwirling, set.SignatureDeed.Selection });
                    combatPublication = Publish(combat, "combat", new BlueprintFeature[] { set.ExtraGrit, set.GunTwirling, set.SignatureDeed.Selection });
                }
            }
            catch (Exception exception)
            {
                if (combatPublication != null) combatPublication.Rollback();
                if (basicPublication != null) basicPublication.Rollback();
                Finish(context, "registered; publication failed: " + exception.GetType().Name);
                context.Logger.Failure("grit-feats", "publication.failed",
                    "The grit feats are registered (saves stay loadable) but were not offered.", exception);
                return;
            }

            if (!decision.OfferFeats)
            {
                string disabled = "registered; not offered (Gunslinger module off);registered=" + registry.RegisteredCount;
                Finish(context, disabled);
                context.Logger.Info("grit-feats", "initialize.not-offered", disabled);
                return;
            }
            string status = "published;offerFeats=" + decision.OfferFeats + ";amateurRetired=True;registered=" +
                registry.RegisteredCount + ";cotwImprovedFeint=" + (ImprovedFeint != null) +
                ";cotwGreaterFeint=" + (greaterFeint != null && greaterFeintBuff != null) + ";cotwRangedFeint=" + (rangedFeint != null);
            Finish(context, status);
            context.Logger.Info("grit-feats", "initialize.complete", status);
        }

        private static BlueprintFeature Feature(string name, int ranks, FeatureGroup[] groups)
        {
            var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
            feature.name = name;
            feature.Ranks = ranks;
            feature.IsClassFeature = false;
            feature.HideInUI = false;
            feature.Groups = groups;
            feature.ComponentsArray = new BlueprintComponent[0];
            return feature;
        }

        internal const string RetiredDescription =
            "Retired. Amateur Gunslinger is no longer offered; the grit class feature is required for firearms and grit feats.";

        private static BlueprintFeature Hidden(BlueprintFeature feature)
        {
            feature.HideInUI = true;
            return feature;
        }

        private static T Component<T>(string name) where T : BlueprintComponent
        {
            var component = ScriptableObject.CreateInstance<T>();
            component.name = name;
            return component;
        }

        private static PrerequisiteGritFeatRoute Route(BlueprintFeatureSelection combat, BlueprintCharacterClass gunslinger, string name)
        {
            var route = Component<PrerequisiteGritFeatRoute>(name);
            route.CombatFeatSelection = combat;
            route.GunslingerClass = gunslinger;
            return route;
        }

        private static BodyguardFeatPublicationTransaction<BlueprintFeature> Publish(BlueprintFeatureSelection selection,
            string label, BlueprintFeature[] feats)
        {
            var surfaces = new[]
            {
                new BodyguardPublicationSurface<BlueprintFeature>(label + ".Features", () => selection.Features, v => selection.Features = v),
                new BodyguardPublicationSurface<BlueprintFeature>(label + ".AllFeatures", () => selection.AllFeatures, v => selection.AllFeatures = v)
            };
            return BodyguardFeatPublicationTransaction<BlueprintFeature>.Publish(surfaces, feats,
                value => value.AssetGuid, value => value.Name ?? string.Empty);
        }
    }
}
