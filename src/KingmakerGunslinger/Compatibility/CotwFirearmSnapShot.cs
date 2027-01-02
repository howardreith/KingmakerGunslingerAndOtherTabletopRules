using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Development;
using KingmakerGunslinger.Feats;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Firing;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.Compatibility
{
    /// <summary>
    /// Call of the Wild's Snap Shot feats for firearms. The provider keeps its reach, its bonuses and its rule that the
    /// reaction does not provoke; it only asked for a crossbow category, which a firearm merely borrows. Here the main-hand
    /// firearm threatens when its wielder has Weapon Focus with that firearm and it could really fire: loaded, or empty with
    /// automatic reloading on and a reload that is free now. Asking changes nothing.
    /// A reaction is allowed only for a foe the firearm threatens now, or threatened until it just left, and is refused
    /// before the game counts it otherwise. It belongs to that firearm, hand and foe: it is reloaded and fired with exactly
    /// those or not at all. A melee weapon that reaches the foe always comes first.
    /// Without the provider this mod's own Snap Shot (<see cref="SnapShotFeat"/>) uses the same reactions. Its threat is then
    /// asked here as well, also for the bows and crossbows that the provider would answer for itself.
    /// </summary>
    internal static class CotwFirearmSnapShot
    {
        private const string FeatType = "CallOfTheWild.NewFeats";
        private const string ThreatType = SnapShotFeat.ProviderThreatType;
        private const string SnapShotGuid = SnapShotFeat.ProviderGuid;
        private const string ImprovedSnapShotGuid = "9ee609ba035a4b7db7c8e321337a2e5b";
        private const string PointBlankShotGuid = SnapShotFeat.PointBlankShotGuid;
        private const string RapidShotGuid = SnapShotFeat.RapidShotGuid;
        /// <summary>The game asks about threat every tick, so an older answer is not from the moment a foe left.</summary>
        private const double ThreatSeconds = 0.5;
        private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public |
            BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private static ModContext _context;
        private static FieldInfo _range, _focus, _categories;
        private static PropertyInfo _hand;
        private static bool _ready, _standalone;

        internal static string Status { get; private set; }

        /// <summary>The provider's last "yes" for one foe: the feat that gave it and the firearm it was given for.</summary>
        private sealed class Threat
        {
            internal OwnedGameLogicComponent<UnitDescriptor> Feat;
            internal ItemEntityWeapon Weapon;
            internal UnityEngine.Vector3 At;
        }

        /// <summary>One allowed reaction shot, bound when it was provoked.</summary>
        private sealed class Reaction
        {
            internal UnitEntityData Unit, Target;
            internal HandSlot Hand;
            internal ItemEntityWeapon Weapon;
            internal OwnedGameLogicComponent<UnitDescriptor> Feat;
            internal object Supply;
            internal int Epoch;
            internal bool Unconscious;
            internal FirearmHandlingTicket Ticket;
            internal double Guard;
            internal ReloadHandling Holstered;
            internal bool Provoked, Settled;
        }

        private sealed class FreeReload
        {
            internal ReloadTestMusketAvailability Load;
            internal bool Lightning;
            internal bool NeedsHolster { get { return Load.HandDecision == ReloadHandDecision.FreeHolsterAndDraw; } }
        }

        private static readonly ConditionalWeakTable<UnitAttackOfOpportunity, Reaction> Reactions =
            new ConditionalWeakTable<UnitAttackOfOpportunity, Reaction>();
        // By wielder. A party member outlives every foe and area, so the foes are held weakly.
        private static readonly ConditionalWeakTable<UnitEntityData, RecentNotes<UnitEntityData, Threat>> Threats =
            new ConditionalWeakTable<UnitEntityData, RecentNotes<UnitEntityData, Threat>>();
        // One frame's answer per wielder: many units ask about the same empty firearm in the same tick.
        private static readonly Dictionary<UnitEntityData, KeyValuePair<ItemEntityWeapon, bool>> Answers =
            new Dictionary<UnitEntityData, KeyValuePair<ItemEntityWeapon, bool>>();
        private static int _answersFrame = -1;
        // Both hold only while the engine method they belong to runs: a foe leaving reach, and a reaction being ordered.
        private static UnitCombatState _leftReach;
        private static UnitEntityData _leaving;
        private static Reaction _allowed;
        // This mod's own feat: the ranged hand that the game is told about while it orders one reaction. The frame limits it
        // to that moment even if the game's method fails.
        private static WeaponSlot _rangedHand;
        private static UnitEntityData _rangedUnit;
        private static int _rangedFrame = -1;

        internal static void Install(ModContext context)
        {
            if (context == null || _context != null) return;
            _context = context;
            Status = "pending";
            context.ModEntry.OnUpdate += Update;
        }

        // The last frame that asked must not keep its units, and through them their area, after the questions stop.
        private static void DropAnswers(UnityModManagerNet.UnityModManager.ModEntry entry, float delta)
        {
            if (Answers.Count != 0 && UnityEngine.Time.frameCount != _answersFrame) Answers.Clear();
        }

        private static void Update(UnityModManagerNet.UnityModManager.ModEntry entry, float delta)
        {
            if (!BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            _context.ModEntry.OnUpdate -= Update;
            Status = BlueprintBootstrap.IsFailed ? "blocked" : SnapShotFeat.Standalone ? ApplyStandalone() :
                !_context.FeatureModules.Active.Gunslinger ? "module-off" : Apply();
            if (_ready) _context.ModEntry.OnUpdate += DropAnswers;
        }

        /// <summary>This mod's own feat. It keeps working for a character who has it when the module that offers it is off.</summary>
        private static string ApplyStandalone()
        {
            var installed = new List<KeyValuePair<MethodInfo, MethodInfo>>();
            try
            {
                MethodInfo engages = typeof(UnitEngagementExtension).GetMethod("IsEngage", Declared, null,
                    new[] { typeof(UnitEntityData), typeof(UnitEntityData) }, null);
                MethodInfo hand = typeof(UnitEngagementExtension).GetMethod("GetThreatHand", Declared, null, new[] { typeof(UnitEntityData) }, null);
                if (engages == null || engages.ReturnType != typeof(bool) || hand == null || hand.ReturnType != typeof(WeaponSlot))
                    throw new MissingMethodException("The native threat contract changed.");
                Patch(installed, engages, "AfterEngage", false);
                Patch(installed, hand, "AfterThreatHand", false);
                PatchReactions(installed);
                _standalone = _ready = true;
                _context.Logger.Info("cotw-firearm-snap-shot", "installed", "own-feat;patches=" + installed.Count);
                return "own-feat";
            }
            catch (Exception exception)
            {
                _ready = false;
                foreach (var pair in installed) _context.Harmony.Unpatch(pair.Key, pair.Value);
                _context.Logger.Failure("cotw-firearm-snap-shot", "refused", "Snap Shot has no effect.", exception);
                return "incompatible";
            }
        }

        /// <summary>The game's own attack of opportunity, from the provocation to the shot.</summary>
        private static void PatchReactions(List<KeyValuePair<MethodInfo, MethodInfo>> installed)
        {
            _hand = typeof(UnitAttackOfOpportunity).GetProperty("Hand", Declared);
            MethodInfo provoked = typeof(UnitCombatState).GetMethod("AttackOfOpportunity", Declared, null,
                new[] { typeof(UnitEntityData), typeof(bool) }, null);
            MethodInfo leaves = typeof(UnitCombatState).GetMethod("Disengage", Declared, null, new[] { typeof(UnitEntityData) }, null);
            MethodInfo begins = typeof(UnitAttackOfOpportunity).GetMethod("Init", Declared, null, new[] { typeof(UnitEntityData) }, null);
            MethodInfo tick = typeof(UnitCommand).GetMethod("Tick", Declared, null, Type.EmptyTypes, null);
            MethodInfo action = typeof(UnitAttackOfOpportunity).GetMethod("OnAction", Declared, null, Type.EmptyTypes, null);
            if (_hand == null || _hand.GetSetMethod(true) == null || provoked == null || provoked.ReturnType != typeof(bool) ||
                leaves == null || begins == null || tick == null || action == null)
                throw new MissingMethodException("The native attack-of-opportunity contract changed.");
            Patch(installed, leaves, "BeforeDisengage", true);
            Patch(installed, leaves, "AfterDisengage", false);
            Patch(installed, provoked, "BeforeOpportunity", true);
            Patch(installed, provoked, "AfterOpportunity", false);
            Patch(installed, begins, "AfterInit", false);
            Patch(installed, tick, "BeforeTick", true);
            Patch(installed, action, "BeforeAction", true);
        }

        private static string Apply()
        {
            var installed = new List<KeyValuePair<MethodInfo, MethodInfo>>();
            var changed = new List<KeyValuePair<BlueprintFeature, BlueprintComponent[]>>();
            try
            {
                string state;
                Assembly provider = OptionalProvider.Find("CallOfTheWild", out state);
                if (provider == null) return state;
                Type threat = provider.GetType(ThreatType, true);
                MethodInfo asks = threat.GetMethod("canMakeAoo", Declared, null, new[] { typeof(UnitEntityData) }, null);
                _range = threat.GetField("max_range", Declared);
                _focus = threat.GetField("required_feature", Declared);
                _categories = threat.GetField("weapon_categories", Declared);
                if (asks == null || asks.ReturnType != typeof(bool) || _range == null || _range.FieldType != typeof(Feet) ||
                    _focus == null || !typeof(BlueprintFeature).IsAssignableFrom(_focus.FieldType) ||
                    _categories == null || _categories.FieldType != typeof(WeaponCategory[]) ||
                    !typeof(OwnedGameLogicComponent<UnitDescriptor>).IsAssignableFrom(threat))
                    throw new MissingMethodException("The Snap Shot contract changed.");

                var shots = new[] { ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(PointBlankShotGuid),
                    ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(RapidShotGuid) };
                BlueprintFeature basic = CotwFirearmFocusCompatibility.Feature(provider, FeatType, "snap_shot", SnapShotGuid);
                BlueprintFeature improved = CotwFirearmFocusCompatibility.Feature(provider, FeatType, "improved_snap_shot", ImprovedSnapShotGuid);
                foreach (BlueprintFeature feature in new[] { basic, improved })
                {
                    RequireThreat(feature, threat);
                    changed.Add(new KeyValuePair<BlueprintFeature, BlueprintComponent[]>(feature, feature.ComponentsArray));
                    CotwFirearmFocusCompatibility.AddAlternative(feature,
                        ReferenceEquals(feature, basic) ? shots : shots.Concat(new[] { basic }).ToArray(),
                        new[] { StatType.Dexterity, StatType.BaseAttackBonus }, false);
                }
                Patch(installed, asks, "BeforeThreat", true);
                PatchReactions(installed);
                _ready = true;
                _context.Logger.Info("cotw-firearm-snap-shot", "installed", "feats=2;patches=" + installed.Count);
                return "ready";
            }
            catch (Exception exception)
            {
                _ready = false;
                foreach (var pair in changed) pair.Key.ComponentsArray = pair.Value;
                foreach (var pair in installed) _context.Harmony.Unpatch(pair.Key, pair.Value);
                _context.Logger.Failure("cotw-firearm-snap-shot", "refused",
                    "Call of the Wild's Snap Shot feats were left unchanged; they are not offered for firearms.", exception);
                return "incompatible";
            }
        }

        /// <summary>The feat threatens by the provider's own rule: Weapon Focus with one of its listed ranged weapons.</summary>
        internal static void RequireThreat(BlueprintFeature feature, Type threat)
        {
            BlueprintComponent[] found = (feature.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                .Where(value => value != null && value.GetType() == threat).ToArray();
            var categories = found.Length != 1 ? null : _categories.GetValue(found[0]) as WeaponCategory[];
            if (categories == null || !categories.Contains(WeaponCategory.LightCrossbow) ||
                !ReferenceEquals(_focus.GetValue(found[0]), FirearmFeatOwnership.WeaponFocus))
                throw new InvalidOperationException(feature.name + " no longer threatens through Weapon Focus.");
        }

        private static void Patch(List<KeyValuePair<MethodInfo, MethodInfo>> installed, MethodInfo target, string name, bool before)
        {
            MethodInfo own = typeof(CotwFirearmSnapShot).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
            if (own == null) throw new MissingMethodException(typeof(CotwFirearmSnapShot).FullName, name);
            var patch = new HarmonyMethod(own);
            if (before) patch.prioritiy = Priority.First;
            _context.Harmony.Patch(target, before ? patch : null, before ? null : patch, null);
            installed.Add(new KeyValuePair<MethodInfo, MethodInfo>(target, own));
        }

        private static ItemEntityWeapon MainHandFirearm(UnitEntityData unit)
        {
            ItemEntityWeapon weapon = unit == null || unit.Body == null || unit.Body.PrimaryHand == null
                ? null : unit.Body.PrimaryHand.MaybeWeapon;
            return weapon != null && ExactEquippedFirearmResolver.IsMarkedFirearm(weapon) ? weapon : null;
        }

        /// <summary>The main-hand weapon whose reactions are judged here: a firearm and, for this mod's own feat, any ranged weapon.</summary>
        private static ItemEntityWeapon ReactionWeapon(UnitEntityData unit)
        {
            ItemEntityWeapon weapon = MainHandFirearm(unit);
            if (weapon != null || !_standalone || unit == null || SnapShotThreat.Of(unit.Descriptor) == null) return weapon;
            weapon = unit.Body == null || unit.Body.PrimaryHand == null ? null : unit.Body.PrimaryHand.MaybeWeapon;
            return weapon != null && weapon.Blueprint.IsRanged ? weapon : null;
        }

        private static double Now()
        {
            return Game.Instance == null || Game.Instance.TimeController == null ? 0 :
                Game.Instance.TimeController.GameTime.TotalSeconds;
        }

        // ---- what the firearm could do now ----

        private static bool Waiting(UnitEntityData unit)
        {
            Reaction reaction;
            return unit != null && unit.Commands.Raw.OfType<UnitAttackOfOpportunity>().Any(command => !command.IsFinished &&
                Reactions.TryGetValue(command, out reaction) && reaction.Ticket != null);
        }

        /// <summary>
        /// The free reload that could precede a reaction shot, or null: the ordinary one, otherwise this round's free
        /// Lightning Reload, exactly as a full attack would choose. Only the party has ammunition to load. A reload whose
        /// infused round could not be fired now is not made for a reaction. Neither is one that a foe could answer while that
        /// foe's own reaction still waits for a reload: two such wielders would wait for each other.
        /// </summary>
        private static FreeReload FindReload(UnitEntityData unit, ItemEntityWeapon weapon)
        {
            if (!unit.IsPlayerFaction || !GunChemist.GunChemistRuntime.CanFireAfterAutomaticReload(unit)) return null;
            var reload = new FreeReload { Load = DualFirearmAttackRuntime.LegalFreeReload(unit, weapon) };
            if (reload.Load == null)
            {
                if (DualFirearmAttackRuntime.FreeLightning(unit, weapon, false) == null) return null;
                reload.Lightning = true;
                reload.Load = ReloadTestMusketRuntime.EvaluateItem(unit.Descriptor, weapon,
                    BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall);
                if (!reload.Load.IsAvailable) return null;
            }
            bool answered = reload.NeedsHolster || !reload.Lightning && ReloadTestMusketRuntime.ProvokesHandling(reload.Load);
            return answered && FirearmHandlingProvocation.WouldProvoke(unit) && unit.CombatState.EngagedBy.Any(Waiting) ? null : reload;
        }

        /// <summary>Whether this wielder may make a reaction shot with this main-hand firearm, whatever its load.</summary>
        private static bool MayShoot(UnitEntityData unit, ItemEntityWeapon weapon, out ExactEquippedFirearmContext firearm)
        {
            firearm = null;
            string reason;
            bool roundLimit;
            FirearmKind kind;
            return unit != null && weapon != null && ReferenceEquals(MainHandFirearm(unit), weapon) &&
                NativeFirearmFeatIntegration.TryWeaponKind(weapon, out kind) &&
                FirearmFeatOwnership.Owns(unit.Descriptor, FirearmFeatOwnership.WeaponFocus, kind) &&
                !FirearmUseEligibility.WithholdsShotsFrom(unit, weapon, out reason, out roundLimit) &&
                !BrokenSequenceSuppressionRuntime.IsSuppressed(unit, weapon) &&
                ExactEquippedFirearmResolver.TryResolveItem(unit.Descriptor, weapon, out firearm, out reason) &&
                firearm.EffectiveCondition != FirearmCondition.Wrecked;
        }

        /// <summary>Whether this wielder's main-hand firearm could make one reaction shot now. Read-only.</summary>
        internal static bool CanReact(UnitEntityData unit, ItemEntityWeapon weapon)
        {
            if (weapon != null && !ExactEquippedFirearmResolver.IsMarkedFirearm(weapon))
                return _standalone && SnapShotFeat.IsFocusedRangedWeapon(unit.Descriptor, weapon);
            ExactEquippedFirearmContext firearm;
            return MayShoot(unit, weapon, out firearm) &&
                (!firearm.Firearm.Repository.State.IsEmpty || FindReload(unit, weapon) != null);
        }

        private static bool CanReactThisFrame(UnitEntityData unit, ItemEntityWeapon weapon)
        {
            int frame = UnityEngine.Time.frameCount;
            if (frame != _answersFrame)
            {
                Answers.Clear();
                _answersFrame = frame;
            }
            KeyValuePair<ItemEntityWeapon, bool> answer;
            if (Answers.TryGetValue(unit, out answer) && ReferenceEquals(answer.Key, weapon)) return answer.Value;
            bool result = CanReact(unit, weapon);
            Answers[unit] = new KeyValuePair<ItemEntityWeapon, bool>(weapon, result);
            return result;
        }

        // ---- threat ----

        // The provider's own question, asked for every nearby enemy. Its answer for real crossbows and bows is untouched.
        private static bool BeforeThreat(object __instance, UnitEntityData enemy, ref bool __result)
        {
            if (!_ready) return true;
            var feat = (OwnedGameLogicComponent<UnitDescriptor>)__instance;
            UnitEntityData unit = feat.Owner == null ? null : feat.Owner.Unit;
            ItemEntityWeapon weapon = MainHandFirearm(unit);
            if (weapon == null) return true;
            __result = false;
            try { __result = Threatens(unit, weapon, feat, (Feet)_range.GetValue(__instance), enemy); }
            catch (Exception exception) { Fail("threat", exception); }
            return false;
        }

        private static bool Threatens(UnitEntityData unit, ItemEntityWeapon weapon, OwnedGameLogicComponent<UnitDescriptor> feat, Feet range,
            UnitEntityData enemy)
        {
            if (enemy != null && unit.DistanceTo(enemy) >= unit.View.Corpulence + enemy.View.Corpulence + range.Meters) return false;
            if (!CanReactThisFrame(unit, weapon) || enemy != null && !unit.HasLOS(enemy)) return false;
            if (enemy != null) Remember(unit, enemy, feat, weapon);
            return true;
        }

        // This mod's own feat: the game asks this about every nearby enemy. A melee weapon that reaches has already said yes.
        private static void AfterEngage(UnitEntityData __0, UnitEntityData __1, ref bool __result)
        {
            if (__result || !_ready || __0 == null || __1 == null) return;
            SnapShotThreat feat = SnapShotThreat.Of(__0.Descriptor);
            if (feat == null) return;
            try
            {
                ItemEntityWeapon weapon = ReactionWeapon(__0);
                __result = weapon != null && __0.Descriptor.State.CanAct && Threatens(__0, weapon, feat, SnapShotFeat.RangeFeet.Feet(), __1) &&
                    UnitPartConcealment.Calculate(__0, __1, false) != Concealment.Total;
            }
            catch (Exception exception) { Fail("threat", exception); }
        }

        // This mod's own feat: the game finds no threatening hand on an archer. It is told the ranged hand for the one reaction
        // it is ordering, and at no other time.
        private static void AfterThreatHand(UnitEntityData __0, ref WeaponSlot __result)
        {
            if (_rangedHand != null && ReferenceEquals(_rangedUnit, __0) && _rangedFrame == UnityEngine.Time.frameCount) __result = _rangedHand;
        }

        private static void Remember(UnitEntityData unit, UnitEntityData enemy, OwnedGameLogicComponent<UnitDescriptor> feat, ItemEntityWeapon weapon)
        {
            Threat threat = Threats.GetOrCreateValue(unit).Write(enemy, Now(), ThreatSeconds);
            threat.Feat = feat;
            threat.Weapon = weapon;
            threat.At = enemy.Position;
        }

        private static bool Live(OwnedGameLogicComponent<UnitDescriptor> feat, UnitEntityData unit)
        {
            return feat != null && feat.Fact != null && feat.Fact.Active && feat.Owner != null && ReferenceEquals(feat.Owner.Unit, unit);
        }

        /// <summary>
        /// The threat a foe is just leaving, or null. The game ends an engagement for any reason, also when a foe that stands
        /// still is only out of sight. That is no departure: the foe must have moved from where it was last threatened.
        /// </summary>
        private static Threat LeftThreat(UnitEntityData unit, UnitEntityData enemy, ItemEntityWeapon weapon)
        {
            Threat threat = LastThreat(unit, enemy, weapon);
            return threat != null && (enemy.Position - threat.At).sqrMagnitude > 0.000001f ? threat : null;
        }

        /// <summary>The threat this firearm posed to this foe at its last tick in reach and sight, or null.</summary>
        private static Threat LastThreat(UnitEntityData unit, UnitEntityData enemy, ItemEntityWeapon weapon)
        {
            RecentNotes<UnitEntityData, Threat> known;
            Threat threat = Threats.TryGetValue(unit, out known) ? known.Read(enemy, Now(), ThreatSeconds) : null;
            return threat != null && ReferenceEquals(threat.Weapon, weapon) && Live(threat.Feat, unit) ? threat : null;
        }

        // ---- the opportunity ----

        private static void BeforeDisengage(UnitCombatState __instance, UnitEntityData target)
        {
            _leftReach = __instance;
            _leaving = target;
        }

        private static void AfterDisengage()
        {
            _leftReach = null;
            _leaving = null;
        }

        // The provider lets any ranged main hand take a provoked attack once a Snap Shot feat is owned. A melee weapon that
        // reaches comes first. A firearm takes the opportunity only for a foe it threatens, or that is just leaving its
        // threat; without either, and without a melee weapon, it ends here, before the game counts anything.
        private static bool BeforeOpportunity(UnitCombatState __instance, UnitEntityData target, bool simulate, ref bool __result)
        {
            AfterOpportunity();
            if (!_ready || __instance == null || target == null) return true;
            UnitEntityData unit = __instance.Unit;
            ItemEntityWeapon weapon = ReactionWeapon(unit);
            if (weapon == null) return true;
            WeaponSlot melee = unit.GetThreatHand();
            try
            {
                bool leaving = ReferenceEquals(_leftReach, __instance) && ReferenceEquals(_leaving, target);
                if (melee != null && !leaving && unit.IsReach(target, melee)) return true;
                // A forecast is asked for a foe that is threatened where it stands and would leave.
                bool engaged = simulate || leaving ? __instance.IsEngage(target) : unit.IsEngage(target);
                Threat threat = !engaged ? null : leaving && !simulate ? LeftThreat(unit, target, weapon) : LastThreat(unit, target, weapon);
                // A second provocation would replace a reaction that has not fired yet.
                if (threat != null && unit.CanAttack(target) && CanReact(unit, weapon) &&
                    !unit.Commands.Raw.OfType<UnitAttackOfOpportunity>().Any(command => !command.IsFinished && !command.IsActed))
                {
                    if (_standalone)
                    {
                        _rangedHand = unit.Body.PrimaryHand;
                        _rangedUnit = unit;
                        _rangedFrame = UnityEngine.Time.frameCount;
                    }
                    if (!simulate && ExactEquippedFirearmResolver.IsMarkedFirearm(weapon)) _allowed = new Reaction
                    {
                        Unit = unit, Target = target, Hand = unit.Body.PrimaryHand, Weapon = weapon, Feat = threat.Feat,
                        Supply = GunChemist.AlchemicalCartridgeRuntime.SelectedSupply(unit.Descriptor),
                        Epoch = BrokenSequenceSuppressionRuntime.GetDegradationEpoch(unit, weapon),
                        Unconscious = target.Descriptor.State.IsUnconscious
                    };
                    return true;
                }
            }
            catch (Exception exception) { Fail("opportunity", exception); }
            if (melee != null) return true;
            __result = false;
            return false;
        }

        private static void AfterOpportunity()
        {
            _allowed = null;
            _rangedHand = null;
            _rangedUnit = null;
        }

        /// <summary>The one command the allowed opportunity creates takes over its firearm, hand and target.</summary>
        private static void AfterInit(UnitAttackOfOpportunity __instance, UnitEntityData executor)
        {
            Reaction reaction = _allowed;
            if (reaction == null || !ReferenceEquals(reaction.Unit, executor) || !ReferenceEquals(reaction.Target, __instance.Target)) return;
            _allowed = null;
            Reactions.Add(__instance, reaction);
            if (!ReferenceEquals(__instance.Hand, reaction.Hand)) _hand.SetValue(__instance, reaction.Hand, null);
        }

        // ---- the reaction ----

        /// <summary>A reaction with a firearm that no allowed opportunity created is never made.</summary>
        private static bool HoldsFirearm(UnitAttackOfOpportunity command)
        {
            ItemEntityWeapon weapon = command.Hand == null ? null : command.Hand.MaybeWeapon;
            return weapon != null && ExactEquippedFirearmResolver.IsMarkedFirearm(weapon);
        }

        /// <summary>Runs before the reaction's first moment, and again while it waits for the reload's own reactions.</summary>
        private static bool BeforeTick(UnitCommand __instance)
        {
            var command = __instance as UnitAttackOfOpportunity;
            if (command == null || !_ready || !command.IsRunning) return true;
            Reaction reaction;
            if (!Reactions.TryGetValue(command, out reaction)) return !HoldsFirearm(command) || Stop(command, "not-provoked");
            if (reaction.Settled) return true;
            try
            {
                UnitEntityData unit = reaction.Unit;
                ExactEquippedFirearmContext firearm;
                if (!Valid(command, reaction, out firearm)) return Stop(command, "no-longer-legal");
                if (reaction.Ticket != null)
                {
                    if (!reaction.Ticket.Resolved && Now() < reaction.Guard) return false;
                    if (!reaction.Ticket.Resolved || !reaction.Ticket.Authorizes) return Stop(command, "reload-reactions-unresolved");
                    reaction.Ticket = null;
                }
                while (true)
                {
                    bool loaded = !firearm.Firearm.Repository.State.IsEmpty;
                    FreeReload reload = loaded ? null : FindReload(unit, reaction.Weapon);
                    ItemEntity other;
                    ReloadHandDecision hands = ReloadTestMusketRuntime.HandsNow(unit.Descriptor, reaction.Weapon, out other);
                    switch (ReactionReloadPolicy.Next(loaded, SameSupply(reaction), reload != null && !reload.Lightning, reload != null && reload.Lightning,
                        reload != null && reload.NeedsHolster, reaction.Holstered != null, reaction.Provoked,
                        reaction.Holstered != null && ReloadHandling.Changed(reaction.Holstered, hands, other)))
                    {
                        case ReactionReloadStep.Fire:
                            reaction.Settled = true;
                            return true;
                        case ReactionReloadStep.Holster:
                            reaction.Holstered = ReloadHandling.From(reload.Load);
                            if (Awaits(reaction, "holster", FirearmHandlingProvocation.Provoke(unit, FirearmHandlingAction.Holster, null))) return false;
                            break;
                        case ReactionReloadStep.Provoke:
                            reaction.Provoked = true;
                            if (Awaits(reaction, "reload", ReloadTestMusketRuntime.ProvokeReload(unit.Descriptor, reload.Load, true))) return false;
                            break;
                        case ReactionReloadStep.Load:
                            if (!SameSupply(reaction)) return Stop(command, "supply-changed");
                            if (!Load(reaction, reload)) return Stop(command, "reload-refused");
                            if (!Valid(command, reaction, out firearm) || firearm.Firearm.Repository.State.IsEmpty)
                                return Stop(command, "loaded-round-withheld");
                            break;
                        default:
                            return Stop(command, SameSupply(reaction) ? "reload-no-longer-free" : "supply-changed");
                    }
                }
            }
            catch (Exception exception)
            {
                Fail("reload", exception);
                return Stop(command, "failed");
            }
        }

        /// <summary>The reload is worth making only with the cartridges chosen when the foe provoked.</summary>
        private static bool SameSupply(Reaction reaction)
        {
            return Equals(reaction.Supply, GunChemist.AlchemicalCartridgeRuntime.SelectedSupply(reaction.Unit.Descriptor));
        }

        private static bool Awaits(Reaction reaction, string step, FirearmHandlingTicket ticket)
        {
            if (ticket.Reserved == 0) return false;
            reaction.Ticket = ticket;
            reaction.Guard = Now() + DualFirearmAttackRuntime.ReactionWaitSeconds;
            Log(step + "-awaiting-reactions", reaction.Unit, "reserved=" + ticket.Reserved);
            return true;
        }

        /// <summary>Loads and pays once. It is an automatic reload the player chose, so it buys infusions like any other.</summary>
        private static bool Load(Reaction reaction, FreeReload reload)
        {
            FirearmReloadResult result = reload.Lightning
                ? Deeds.LightningReloadRuntime.ExecuteInline(reaction.Unit, reaction.Weapon,
                    BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall,
                    BlueprintBootstrap.GunslingerClass.LightningReload.UsedMarker, false, null, GunChemist.ReloadOccasion.AutoUse)
                : ReloadTestMusketRuntime.Commit(reaction.Unit.Descriptor,
                    BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall, reload.Load,
                    reaction.Holstered ?? ReloadHandling.From(reload.Load), null, GunChemist.ReloadOccasion.AutoUse);
            Log("reloaded", reaction.Unit, "lightning=" + reload.Lightning + ";rounds=" + result.RoundsLoaded + ";status=" + result.Status);
            return result.Succeeded;
        }

        /// <summary>
        /// Whether this is still the provoked shot: the same hand, firearm and foe, a foe that can be attacked and did not
        /// fall meanwhile, the feat still active, no misfire since, and a wielder who can act and may fire this firearm.
        /// </summary>
        private static bool Valid(UnitAttackOfOpportunity command, Reaction reaction, out ExactEquippedFirearmContext firearm)
        {
            firearm = null;
            UnitEntityData target = command.Target;
            return ReferenceEquals(command.Executor, reaction.Unit) && reaction.Unit.Descriptor.State.CanAct &&
                ReferenceEquals(command.Hand, reaction.Hand) &&
                ReferenceEquals(target, reaction.Target) && target != null && !target.Destroyed && target.IsInGame &&
                !target.Descriptor.State.IsDead &&
                !GunChemist.FastOrdnanceRules.LostConsciousness(reaction.Unconscious, target.Descriptor.State.IsUnconscious) &&
                reaction.Unit.CanAttack(target) && !UnitCommand.CommandTargetUntargetable(reaction.Unit, target) &&
                Live(reaction.Feat, reaction.Unit) &&
                reaction.Epoch == BrokenSequenceSuppressionRuntime.GetDegradationEpoch(reaction.Unit, reaction.Weapon) &&
                MayShoot(reaction.Unit, reaction.Weapon, out firearm);
        }

        /// <summary>The reaction's one shot: the bound firearm, loaded, at the bound foe. Otherwise nothing is fired.</summary>
        private static bool BeforeAction(UnitAttackOfOpportunity __instance, ref UnitCommand.ResultType __result)
        {
            if (!_ready || __instance == null) return true;
            Reaction reaction;
            if (!Reactions.TryGetValue(__instance, out reaction) && !HoldsFirearm(__instance)) return true;
            try
            {
                ExactEquippedFirearmContext firearm;
                if (reaction != null && reaction.Settled && Valid(__instance, reaction, out firearm) &&
                    !firearm.Firearm.Repository.State.IsEmpty)
                {
                    Log("fired", reaction.Unit, "target=" + reaction.Target.CharacterName);
                    return true;
                }
                Log("withheld", __instance.Executor, reaction == null ? "reason=not-provoked" : "reason=no-longer-legal");
            }
            catch (Exception exception) { Fail("shot", exception); }
            __result = UnitCommand.ResultType.Fail;
            return false;
        }

        private static bool Stop(UnitAttackOfOpportunity command, string reason)
        {
            Reaction reaction;
            if (Reactions.TryGetValue(command, out reaction)) reaction.Ticket = null;
            Log("ended", command.Executor, "reason=" + reason);
            command.Interrupt();
            return false;
        }

        private static void Log(string eventName, UnitEntityData unit, string detail)
        {
            _context.Logger.Info("cotw-firearm-snap-shot", eventName, "unit=" + (unit == null ? "none" : unit.CharacterName) + ";" + detail);
        }

        private static void Fail(string step, Exception exception)
        {
            _context.Logger.Failure("cotw-firearm-snap-shot", step + "-failed",
                "A firearm reaction was refused; nothing was fired.", exception);
        }
    }
}
