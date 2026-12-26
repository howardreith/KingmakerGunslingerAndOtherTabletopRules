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
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;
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
    /// automatic reloading on and an ordinary reload that is a free action now. Asking changes nothing. A reaction that
    /// cannot fire is refused before the game counts it. An empty firearm is reloaded once, after any attacks that reload
    /// provokes, and then fires once at the same target or not at all. Nothing is installed without Call of the Wild.
    /// </summary>
    internal static class CotwFirearmSnapShot
    {
        private const string FeatType = "CallOfTheWild.NewFeats";
        private const string ThreatType = "CallOfTheWild.AooMechanics.AooWithRangedWeapon";
        private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public |
            BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private static ModContext _context;
        private static FieldInfo _range;
        private static bool _ready;

        internal static string Status { get; private set; }

        /// <summary>One reaction shot: the firearm it was provoked with, and the reload it still waits for.</summary>
        private sealed class Reaction
        {
            internal ItemEntityWeapon Weapon;
            internal FirearmHandlingTicket Ticket;
            internal double Guard;
        }

        private static readonly ConditionalWeakTable<UnitAttackOfOpportunity, Reaction> Reactions =
            new ConditionalWeakTable<UnitAttackOfOpportunity, Reaction>();
        // One frame's answer per wielder: many units ask about the same empty firearm in the same tick.
        private static readonly Dictionary<UnitEntityData, KeyValuePair<ItemEntityWeapon, bool>> Answers =
            new Dictionary<UnitEntityData, KeyValuePair<ItemEntityWeapon, bool>>();
        private static int _answersFrame = -1;

        internal static void Install(ModContext context)
        {
            if (context == null || _context != null) return;
            _context = context;
            Status = "pending";
            context.ModEntry.OnUpdate += Update;
        }

        private static void Update(UnityModManagerNet.UnityModManager.ModEntry entry, float delta)
        {
            if (!BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            _context.ModEntry.OnUpdate -= Update;
            Status = BlueprintBootstrap.IsFailed ? "blocked" :
                !_context.FeatureModules.Active.Gunslinger ? "module-off" : Apply();
        }

        private static string Apply()
        {
            var installed = new List<KeyValuePair<MethodInfo, MethodInfo>>();
            var changed = new List<KeyValuePair<BlueprintFeature, BlueprintComponent[]>>();
            try
            {
                Assembly[] matches = AppDomain.CurrentDomain.GetAssemblies()
                    .Where(value => value.GetName().Name == "CallOfTheWild").ToArray();
                if (matches.Length == 0) return "absent";
                if (matches.Length != 1) throw new InvalidOperationException("Ambiguous CotW assembly.");
                Type threat = matches[0].GetType(ThreatType, true);
                MethodInfo asks = threat.GetMethod("canMakeAoo", Declared, null, new[] { typeof(UnitEntityData) }, null);
                _range = threat.GetField("max_range", Declared);
                MethodInfo provoked = typeof(UnitCombatState).GetMethod("AttackOfOpportunity", Declared, null,
                    new[] { typeof(UnitEntityData), typeof(bool) }, null);
                MethodInfo tick = typeof(UnitCommand).GetMethod("Tick", Declared, null, Type.EmptyTypes, null);
                MethodInfo action = typeof(UnitAttackOfOpportunity).GetMethod("OnAction", Declared, null, Type.EmptyTypes, null);
                if (asks == null || asks.ReturnType != typeof(bool) || _range == null || _range.FieldType != typeof(Feet) ||
                    !typeof(OwnedGameLogicComponent<UnitDescriptor>).IsAssignableFrom(threat) ||
                    provoked == null || provoked.ReturnType != typeof(bool) || tick == null || action == null)
                    throw new MissingMethodException("The Snap Shot or native attack-of-opportunity contract changed.");
                foreach (var pair in new[] { Pair(asks, "BeforeThreat"), Pair(provoked, "BeforeOpportunity"),
                    Pair(tick, "BeforeTick"), Pair(action, "BeforeAction") })
                {
                    var prefix = new HarmonyMethod(pair.Value);
                    prefix.prioritiy = Priority.First;
                    _context.Harmony.Patch(pair.Key, prefix, null, null);
                    installed.Add(pair);
                }
                foreach (string field in new[] { "snap_shot", "improved_snap_shot" })
                {
                    BlueprintFeature feature = CotwFirearmFocusCompatibility.Feature(matches[0], FeatType, field);
                    changed.Add(new KeyValuePair<BlueprintFeature, BlueprintComponent[]>(feature, feature.ComponentsArray));
                    CotwFirearmFocusCompatibility.AddAlternative(feature);
                }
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

        private static KeyValuePair<MethodInfo, MethodInfo> Pair(MethodInfo target, string prefix)
        {
            MethodInfo own = typeof(CotwFirearmSnapShot).GetMethod(prefix, BindingFlags.Static | BindingFlags.NonPublic);
            if (own == null) throw new MissingMethodException(typeof(CotwFirearmSnapShot).FullName, prefix);
            return new KeyValuePair<MethodInfo, MethodInfo>(target, own);
        }

        private static ItemEntityWeapon MainHandFirearm(UnitEntityData unit)
        {
            ItemEntityWeapon weapon = unit == null || unit.Body == null || unit.Body.PrimaryHand == null
                ? null : unit.Body.PrimaryHand.MaybeWeapon;
            return weapon != null && ExactEquippedFirearmResolver.IsMarkedFirearm(weapon) ? weapon : null;
        }

        private static double Now()
        {
            return Game.Instance == null || Game.Instance.TimeController == null ? 0 :
                Game.Instance.TimeController.GameTime.TotalSeconds;
        }

        private static bool Waiting(UnitEntityData unit)
        {
            Reaction reaction;
            return unit != null && unit.Commands.Raw.OfType<UnitAttackOfOpportunity>().Any(command => !command.IsFinished &&
                Reactions.TryGetValue(command, out reaction) && reaction.Ticket != null);
        }

        /// <summary>
        /// The ordinary free reload that could precede a reaction shot, or null. A reload that would first holster another
        /// pistol is not made for a reaction. Neither is one that a foe could answer while that foe's own reaction still
        /// waits for a reload: two such wielders would wait for each other.
        /// </summary>
        private static ReloadTestMusketAvailability FreeReload(UnitEntityData unit, ItemEntityWeapon weapon)
        {
            if (!DualFirearmAttackRuntime.AutoUseReload(unit) || BlueprintBootstrap.BasicAmmunition == null) return null;
            ReloadTestMusketAvailability reload = ReloadTestMusketRuntime.EvaluateItem(unit.Descriptor, weapon,
                BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall, false);
            if (!reload.IsAvailable || reload.Plan == null || reload.Plan.Action != EffectiveReloadAction.Free ||
                reload.Plan.Profile.SourceKind == Ammunition.ReloadAmmunitionSourceKind.DragonsBreathCartridge ||
                reload.HandDecision == ReloadHandDecision.FreeHolsterAndDraw) return null;
            return ReloadTestMusketRuntime.ProvokesHandling(reload) && FirearmHandlingProvocation.WouldProvoke(unit) &&
                unit.CombatState.EngagedBy.Any(Waiting) ? null : reload;
        }

        /// <summary>Whether this wielder's main-hand firearm could make one reaction shot now. Read-only.</summary>
        internal static bool CanReact(UnitEntityData unit, ItemEntityWeapon weapon)
        {
            string reason;
            bool roundLimit;
            FirearmKind kind;
            ExactEquippedFirearmContext firearm;
            if (unit == null || weapon == null || !ReferenceEquals(MainHandFirearm(unit), weapon) ||
                !NativeFirearmFeatIntegration.TryWeaponKind(weapon, out kind) ||
                !FirearmFeatOwnership.Owns(unit.Descriptor, FirearmFeatOwnership.WeaponFocus, kind) ||
                FirearmUseEligibility.WithholdsShotsFrom(unit, weapon, out reason, out roundLimit) ||
                BrokenSequenceSuppressionRuntime.IsSuppressed(unit, weapon) ||
                !ExactEquippedFirearmResolver.TryResolveItem(unit.Descriptor, weapon, out firearm, out reason) ||
                firearm.EffectiveCondition == FirearmCondition.Wrecked) return false;
            return !firearm.Firearm.Repository.State.IsEmpty || FreeReload(unit, weapon) != null;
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

        // The provider's own question, asked for every nearby enemy. Its answer for real crossbows and bows is untouched.
        private static bool BeforeThreat(object __instance, UnitEntityData enemy, ref bool __result)
        {
            if (!_ready) return true;
            UnitDescriptor owner = ((OwnedGameLogicComponent<UnitDescriptor>)__instance).Owner;
            UnitEntityData unit = owner == null ? null : owner.Unit;
            ItemEntityWeapon weapon = MainHandFirearm(unit);
            if (weapon == null) return true;
            __result = false;
            try
            {
                if (enemy != null && (unit.DistanceTo(enemy) >= unit.View.Corpulence + enemy.View.Corpulence +
                    ((Feet)_range.GetValue(__instance)).Meters)) return false;
                __result = CanReactThisFrame(unit, weapon) && (enemy == null || unit.HasLOS(enemy));
            }
            catch (Exception exception) { Fail("threat", exception); }
            return false;
        }

        // The provider lets any ranged main hand take a provoked attack once a Snap Shot feat is owned. A melee hand always
        // comes first; without one, a firearm reaction that cannot fire ends here, before the game counts the opportunity.
        private static bool BeforeOpportunity(UnitCombatState __instance, UnitEntityData target, ref bool __result)
        {
            if (!_ready || __instance == null) return true;
            UnitEntityData unit = __instance.Unit;
            ItemEntityWeapon weapon = MainHandFirearm(unit);
            if (weapon == null || unit.GetThreatHand() != null) return true;
            try
            {
                // A second provocation would replace a reaction that has not fired yet. Reach is not asked again: a foe that
                // leaves it provokes just after it has left.
                if (!unit.Commands.Raw.OfType<UnitAttackOfOpportunity>().Any(command => !command.IsFinished && !command.IsActed) &&
                    CanReact(unit, weapon)) return true;
            }
            catch (Exception exception) { Fail("opportunity", exception); }
            __result = false;
            return false;
        }

        private static bool IsFirearmReaction(UnitAttackOfOpportunity command)
        {
            return command.Executor != null && command.Hand != null && ReferenceEquals(command.Hand, command.Executor.Body.PrimaryHand) &&
                MainHandFirearm(command.Executor) != null;
        }

        /// <summary>Runs before the reaction's first moment, and again while it waits for the reload's own reactions.</summary>
        private static bool BeforeTick(UnitCommand __instance)
        {
            var command = __instance as UnitAttackOfOpportunity;
            if (command == null || !_ready || !command.IsRunning) return true;
            Reaction reaction;
            bool known = Reactions.TryGetValue(command, out reaction);
            if (known && reaction.Ticket == null) return true;
            try
            {
                if (!known)
                {
                    if (!IsFirearmReaction(command)) return true;
                    reaction = new Reaction { Weapon = command.Hand.MaybeWeapon };
                    Reactions.Add(command, reaction);
                }
                UnitEntityData unit = command.Executor;
                if (!unit.Descriptor.State.CanAct || !Valid(command, reaction)) return Stop(command, "no-longer-legal");
                if (reaction.Ticket != null)
                {
                    if (!reaction.Ticket.Resolved && Now() < reaction.Guard) return false;
                    if (!reaction.Ticket.Resolved || !reaction.Ticket.Authorizes) return Stop(command, "reload-reactions-unresolved");
                }
                ExactEquippedFirearmContext firearm;
                string reason;
                if (!ExactEquippedFirearmResolver.TryResolveItem(unit.Descriptor, reaction.Weapon, out firearm, out reason))
                    return Stop(command, "firearm-changed");
                if (firearm.Firearm.Repository.State.IsEmpty)
                {
                    ReloadTestMusketAvailability reload = FreeReload(unit, reaction.Weapon);
                    if (reload == null) return Stop(command, "reload-no-longer-free");
                    if (reaction.Ticket == null)
                    {
                        FirearmHandlingTicket ticket = ReloadTestMusketRuntime.ProvokeReload(unit.Descriptor, reload, true);
                        if (ticket.Reserved > 0)
                        {
                            reaction.Ticket = ticket;
                            reaction.Guard = Now() + DualFirearmAttackRuntime.ReactionWaitSeconds;
                            Log("reload-awaiting-reactions", unit, "reserved=" + ticket.Reserved);
                            return false;
                        }
                    }
                    FirearmReloadResult result = ReloadTestMusketRuntime.Commit(unit.Descriptor,
                        BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall, reload);
                    if (!result.Succeeded) return Stop(command, "reload-refused");
                    Log("reloaded", unit, "rounds=" + result.RoundsLoaded);
                }
                reaction.Ticket = null;
                return true;
            }
            catch (Exception exception)
            {
                Fail("reload", exception);
                return Stop(command, "failed");
            }
        }

        private static bool Valid(UnitAttackOfOpportunity command, Reaction reaction)
        {
            string reason;
            bool roundLimit;
            UnitEntityData target = command.Target;
            return ReferenceEquals(MainHandFirearm(command.Executor), reaction.Weapon) && target != null && !target.Destroyed &&
                target.IsInGame && !target.Descriptor.State.IsDead &&
                !FirearmUseEligibility.WithholdsShotsFrom(command.Executor, reaction.Weapon, out reason, out roundLimit);
        }

        /// <summary>The reaction's one shot: the same firearm, loaded, at the same target. Otherwise nothing is fired.</summary>
        private static bool BeforeAction(UnitAttackOfOpportunity __instance, ref UnitCommand.ResultType __result)
        {
            if (!_ready || __instance == null) return true;
            Reaction reaction;
            if (!Reactions.TryGetValue(__instance, out reaction)) return true;
            try
            {
                ExactEquippedFirearmContext firearm;
                string reason;
                if (Valid(__instance, reaction) && ExactEquippedFirearmResolver.TryResolveItem(__instance.Executor.Descriptor,
                        reaction.Weapon, out firearm, out reason) && !firearm.Firearm.Repository.State.IsEmpty &&
                    firearm.EffectiveCondition != FirearmCondition.Wrecked)
                {
                    Log("fired", __instance.Executor, "target=" + __instance.Target.CharacterName);
                    return true;
                }
                Log("withheld", __instance.Executor, "reason=firearm-or-target-changed");
            }
            catch (Exception exception) { Fail("shot", exception); }
            __result = UnitCommand.ResultType.Success;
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
