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
using KingmakerGunslinger.FeatureModules;
using KingmakerGunslinger.Grit;
using KingmakerGunslinger.QuickDraw;
using KingmakerGunslinger.Reloading;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerGunslinger.GritFeats
{
    /// <summary>
    /// The grit feats of the dual-pistol route: Gun Twirling (both benefits), Amateur Gunslinger, Extra Grit and the
    /// intentional Amateur-to-Extra-Grit exchange. Runs once on the first UMM update after every LoadDictionary
    /// postfix, so Call of the Wild's optional feint feats are resolved by exact identity whatever the load order.
    /// Phase 1 registers every save-referenced identity; phase 2 publishes into the native selections and the
    /// Gunslinger's first level, and rolls back alone on failure.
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
            internal BlueprintFeatureSelection Amateur;
            internal BlueprintFeature ExtraGrit, ExchangeForExtraGrit, KeepAmateur, GunTwirling;
            internal BlueprintFeatureSelection Exchange;
            internal BlueprintAbility Feint;
            internal BlueprintBuff FeintTarget;
            internal BlueprintAbilityResource Grit;
            internal BlueprintUnitFact[] ClassGrit;
        }

        internal const string GunTwirlingDescription =
            "You can spend 1 grit point to feint as a standard action using a one-handed firearm of a type you have " +
            "Weapon Focus in, against a creature within 30 feet that can see you. Make a Bluff check against 10 + the " +
            "target's base attack bonus + Wisdom modifier, or, if the target is trained in Perception (Kingmaker's " +
            "Sense Motive), 10 + its Perception if higher. The check is 4 harder against a nonhumanoid and 8 harder " +
            "against a creature of animal Intelligence; mindless creatures cannot be feinted. On a success the target " +
            "is denied its Dexterity bonus against your next melee attack before the end of your next turn; feinting " +
            "with a firearm does not extend this to ranged attacks (Ranged Feint does). Feints by different " +
            "characters against the same target are kept separately. The grit is spent even if the check fails; an " +
            "invalid target spends nothing. The feint fires no shot and needs no loaded firearm.\n" +
            "In addition, while you have Quick Draw and at least 1 grit point, you can holster a one-handed firearm as a " +
            "free action. This spends no grit and does not shorten reloading.\n" +
            "Prerequisites: Dazzling Display, Weapon Focus, grit class feature or Amateur Gunslinger.";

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
            GritOwnership.AmateurSource = IsAmateurGritOwner;
            context.ModEntry.OnUpdate += OnUpdate;
        }

        internal static bool HasFreeFirearmHolster(UnitDescriptor unit, Kingmaker.Items.ItemEntityWeapon weapon)
        {
            Set set = Blueprints;
            if (set == null || unit == null || weapon == null) return false;
            int grit = unit.Resources.ContainsResource(set.Grit) ? unit.Resources.GetResourceAmount(set.Grit) : 0;
            return GritFeatPolicy.FreeFirearmHolster(unit.HasFact(set.GunTwirling), QuickDrawRuntime.HasQuickDraw(unit),
                grit, Actions.ExactEquippedFirearmResolver.IsMarkedFirearm(weapon) && !weapon.Blueprint.IsTwoHanded);
        }

        /// <summary>Gun Twirling's free holster judged as if the unit had 1 grit (planning a whole firing sequence).</summary>
        internal static bool HasFreeFirearmHolsterWithGrit(UnitDescriptor unit, Kingmaker.Items.ItemEntityWeapon weapon)
        {
            Set set = Blueprints;
            if (set == null || unit == null || weapon == null) return false;
            return GritFeatPolicy.FreeFirearmHolster(unit.HasFact(set.GunTwirling), QuickDrawRuntime.HasQuickDraw(unit),
                1, Actions.ExactEquippedFirearmResolver.IsMarkedFirearm(weapon) && !weapon.Blueprint.IsTwoHanded);
        }

        /// <summary>A unit with a grit pool (maximum above zero) can regain grit during a firing sequence.</summary>
        internal static bool CanRegainGrit(UnitDescriptor unit)
        {
            Set set = Blueprints;
            return set != null && unit != null && unit.Resources.ContainsResource(set.Grit) &&
                set.Grit.GetMaxAmount(unit) > 0;
        }

        internal static bool IsAmateurGritOwner(UnitDescriptor unit)
        {
            Set set = Blueprints;
            return set != null && unit != null && unit.HasFact(set.Amateur) &&
                !set.ClassGrit.Any(fact => fact != null && unit.HasFact(fact));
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
            var classGrit = new List<BlueprintUnitFact> { gunslinger.Grit.Feature };
            if (gunslinger.MysteriousStranger != null && gunslinger.MysteriousStranger.Grit != null)
                classGrit.Add(gunslinger.MysteriousStranger.Grit);
            ImprovedFeint = Optional<BlueprintFeature>(library, CotwImprovedFeintGuid, "ImprovedFeintFeature");
            var greaterFeint = Optional<BlueprintFeature>(library, CotwGreaterFeintGuid, "GreaterFeintFeature");
            var rangedFeint = Optional<BlueprintFeature>(library, CotwRangedFeintGuid, "RangedFeintFeature");
            var greaterFeintBuff = Optional<BlueprintBuff>(library, CotwGreaterFeintBuffGuid, "GreaterFeintBuff");

            string modDirectory = Path.GetDirectoryName(context.Assembly.Location);
            var registry = new BlueprintRegistry(library, BlueprintManifest.Load(modDirectory), context.Logger);
            var set = new Set { Grit = gunslinger.Grit.Resource, ClassGrit = classGrit.ToArray() };
            var fields = BlueprintUnitFactAccess.Resolve();
            Sprite gritIcon = gunslinger.Grit.Feature.Icon;
            Sprite deedIcon = gunslinger.DeedTiers != null && gunslinger.DeedTiers.Length > 0 ? gunslinger.DeedTiers[0].Icon : gritIcon;
            Sprite twirlIcon = dazzling.Icon;
            try
            {
                set.ExtraGrit = registry.Register(ExtraGritSymbol, () => Feature("KMG_ExtraGrit_Feat", GritFeatPolicy.ExtraGritRankCeiling,
                    new[] { FeatureGroup.Feat }));
                set.Amateur = registry.Register(AmateurSymbol, () =>
                {
                    var selection = ScriptableObject.CreateInstance<BlueprintFeatureSelection>();
                    selection.name = "KMG_AmateurGunslinger_Selection";
                    selection.Ranks = 1;
                    selection.IsClassFeature = false;
                    selection.HideInUI = false;
                    selection.Groups = new[] { FeatureGroup.Feat };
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
                    selection.HideInUI = false;
                    selection.Groups = new[] { FeatureGroup.None };
                    selection.Mode = SelectionMode.OnlyNew;
                    selection.ComponentsArray = new BlueprintComponent[0];
                    return selection;
                });
                set.ExchangeForExtraGrit = registry.Register(ExchangeForExtraGritSymbol, () =>
                    Feature("KMG_AmateurGunslinger_ExchangeForExtraGrit", 1, new[] { FeatureGroup.None }));
                set.KeepAmateur = registry.Register(KeepAmateurSymbol, () =>
                    Feature("KMG_AmateurGunslinger_Keep", 1, new[] { FeatureGroup.None }));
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
            BlueprintUnitFact[] gritSources = classGrit.Concat(new BlueprintUnitFact[] { set.Amateur }).ToArray();

            var amateurGrit = Component<AmateurGritComponent>("$KMG_AmateurGunslinger_Grit");
            amateurGrit.Resource = set.Grit;
            amateurGrit.ClassGritFacts = set.ClassGrit;
            amateurGrit.ExtraGrit = set.ExtraGrit;
            var noClass = Component<PrerequisiteNoClassLevel>("$KMG_AmateurGunslinger_NoGritClass");
            noClass.CharacterClass = gunslinger.CharacterClass;
            set.Amateur.ComponentsArray = new BlueprintComponent[] { noClass, amateurGrit };
            fields.Configure(set.Amateur, LocalizationService.Create("KMG.Feat.AmateurGunslinger.Name", "Amateur Gunslinger"),
                LocalizationService.Create("KMG.Feat.AmateurGunslinger.Description",
                    "Choose one 1st-level gunslinger deed (Deadeye, Gunslinger's Dodge or Quick Clear); you can use it. You " +
                    "start each day with 1 grit point and regain grit as a gunslinger does, up to your Wisdom modifier " +
                    "(minimum 1).\nIf you later gain levels in a class that grants grit, you can trade this feat for Extra " +
                    "Grit when you gain that class's first level.\nPrerequisite: no levels in a class that grants grit."),
                deedIcon);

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
                    "You gain 2 extra grit points at the start of each day, and your maximum grit increases by 2.\n" +
                    "Special: a character with gunslinger levels can take this feat more than once; its effects stack.\n" +
                    "Prerequisite: grit class feature or Amateur Gunslinger."), gritIcon);

            var exchangeGrant = Component<AddFacts>("$KMG_AmateurGunslinger_ExchangeGrant");
            exchangeGrant.Facts = new BlueprintUnitFact[] { set.ExtraGrit };
            var exchangeRequires = Component<PrerequisiteAmateurTradeChoice>("$KMG_AmateurGunslinger_ExchangeRequires");
            exchangeRequires.Amateur = set.Amateur;
            exchangeRequires.Trade = set.ExchangeForExtraGrit;
            var exchangeTrade = Component<AmateurGunslingerTrade>("$KMG_AmateurGunslinger_ExchangeSurrender");
            exchangeTrade.Amateur = set.Amateur;
            set.ExchangeForExtraGrit.ComponentsArray = new BlueprintComponent[] { exchangeRequires, exchangeTrade, exchangeGrant };
            fields.Configure(set.ExchangeForExtraGrit, LocalizationService.Create("KMG.Feat.AmateurExchange.Extra.Name",
                "Trade Amateur Gunslinger for Extra Grit"), LocalizationService.Create("KMG.Feat.AmateurExchange.Extra.Description",
                "Give up Amateur Gunslinger and gain one Extra Grit (in addition to any Extra Grit you already have). You " +
                "lose the deed you chose with Amateur Gunslinger unless your class also grants it (a Mysterious Stranger " +
                "does not gain Quick Clear, so an Amateur Quick Clear is lost). Your class grit replaces Amateur " +
                "Gunslinger's grit."), gritIcon);
            var keepRequires = Component<PrerequisiteAmateurTradeChoice>("$KMG_AmateurGunslinger_KeepRequires");
            keepRequires.Amateur = set.Amateur;
            keepRequires.Trade = set.ExchangeForExtraGrit;
            set.KeepAmateur.ComponentsArray = new BlueprintComponent[] { keepRequires };
            fields.Configure(set.KeepAmateur, LocalizationService.Create("KMG.Feat.AmateurExchange.Keep.Name",
                "Keep Amateur Gunslinger"), LocalizationService.Create("KMG.Feat.AmateurExchange.Keep.Description",
                "Keep Amateur Gunslinger and the deed you chose with it. While you have class grit, Amateur Gunslinger's own " +
                "grit adds nothing."), deedIcon);
            set.Exchange.AllFeatures = new[] { set.ExchangeForExtraGrit, set.KeepAmateur };
            set.Exchange.Features = set.Exchange.AllFeatures;
            fields.Configure(set.Exchange, LocalizationService.Create("KMG.Feat.AmateurExchange.Name", "Amateur Gunslinger Trade"),
                LocalizationService.Create("KMG.Feat.AmateurExchange.Description",
                    "Characters with Amateur Gunslinger may trade it for Extra Grit now, or keep it."), gritIcon);

            var effect = Component<GunTwirlingFeintEffect>("$KMG_GunTwirling_FeintEffect");
            effect.RangedFeintFact = rangedFeint;
            set.FeintTarget.ComponentsArray = new BlueprintComponent[] { effect };
            fields.Configure(set.FeintTarget, LocalizationService.Create("KMG.Buff.GunTwirlingFeint.Name", "Feinted"),
                LocalizationService.Create("KMG.Buff.GunTwirlingFeint.Description",
                    "Denied its Dexterity bonus against the feinting gunslinger's next melee attack."), twirlIcon);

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
                LocalizationService.Create("KMG.Ability.GunTwirlingFeint.Description", GunTwirlingDescription), twirlIcon);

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
            // Owner-supplied emblems replace the native donor sprites above on these exact identities.
            OwnedIconAssignments.ApplyLate(registry, GunTwirlingSymbol, FeintSymbol, FeintTargetSymbol, AmateurSymbol,
                KeepAmateurSymbol, ExtraGritSymbol, ExchangeSymbol, ExchangeForExtraGritSymbol);

            lock (Gate) _set = set;

            // Phase 2: publication under the active feature-module policy (rolled back alone). Registration above is
            // unconditional so saves that reference these identities resolve with the module's offers turned off.
            var plan = new FeatureModulePublicationPlan(context.FeatureModules.Active);
            GritFeatPolicy.PublicationDecision decision = GritFeatPolicy.Publication(plan.GunslingerClass, plan.GunslingerFeats);
            BodyguardFeatPublicationTransaction<BlueprintFeature> basicPublication = null, combatPublication = null;
            LevelEntry first = gunslinger.Progression.LevelEntries.FirstOrDefault(entry => entry != null && entry.Level == 1);
            bool addedTrade = false;
            try
            {
                if (decision.OfferFeats)
                {
                    basicPublication = Publish(basic, "basic", new BlueprintFeature[] { set.Amateur, set.ExtraGrit, set.GunTwirling });
                    combatPublication = Publish(combat, "combat", new[] { set.ExtraGrit, set.GunTwirling });
                }
                if (decision.OfferTradeAtGunslingerLevelOne)
                {
                    if (first == null) throw new InvalidOperationException("The Gunslinger progression has no first level.");
                    if (!first.Features.Contains(set.Exchange))
                    {
                        first.Features.Add(set.Exchange);
                        addedTrade = true;
                    }
                }
            }
            catch (Exception exception)
            {
                if (first != null && addedTrade) first.Features.Remove(set.Exchange);
                if (combatPublication != null) combatPublication.Rollback();
                if (basicPublication != null) basicPublication.Rollback();
                Finish(context, "registered; publication failed: " + exception.GetType().Name);
                context.Logger.Failure("grit-feats", "publication.failed",
                    "The grit feats are registered (saves stay loadable) but were not offered.", exception);
                return;
            }

            if (!decision.OfferFeats && !decision.OfferTradeAtGunslingerLevelOne)
            {
                string disabled = "registered; not offered (Gunslinger module off);registered=" + registry.RegisteredCount;
                Finish(context, disabled);
                context.Logger.Info("grit-feats", "initialize.not-offered", disabled);
                return;
            }
            string status = "published;offerFeats=" + decision.OfferFeats + ";offerTrade=" +
                decision.OfferTradeAtGunslingerLevelOne + ";registered=" + registry.RegisteredCount + ";cotwImprovedFeint=" + (ImprovedFeint != null) +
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
