using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using Harmony12;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Misfires;
using KingmakerGunslinger.Reloading;
using KingmakerGunslinger.Spells.BlackTentacles;

namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// Native attack integration for a unit holding two pistols of the supported early-pistol family. The native command
    /// still plans every attack (hands, iteratives, Rapid Shot, haste, two-weapon feats) and its penalties. This
    /// component only:
    /// <list type="bullet">
    /// <item>removes, when the command builds its list, scheduled attacks no source could ever supply (its own chamber,
    /// a legal free reload, the shared once-per-round free Lightning Reload, each reload drawing on the one shared
    /// ammunition supply), so no empty pistol is animated firing and no attack moves to the other hand;</item>
    /// <item>at the start of every attack, re-checks that attack's exact pistol against the live state and either lets
    /// it fire, performs that pistol's legal free reload (or the shared Lightning Reload for it), or skips it;</item>
    /// <item>after each attack resolves, ends the command when no remaining attack could fire;</item>
    /// <item>withholds the two-weapon penalty from a full attack that keeps no off-hand attack;</item>
    /// <item>picks, for a single attack, a held pistol that could fire.</item>
    /// </list>
    /// A pistol held back after a committed misfire is used again only on the authority of a player order accepted
    /// through ordinary input for this target and this exact item at its current degradation generation; previews and
    /// cancelled or unaccepted orders release nothing.
    /// </summary>
    internal static class DualFirearmAttackRuntime
    {
        private static readonly FieldInfo AttackIndexField = AccessTools.Field(typeof(UnitAttack), "m_AttackIndex");
        private static readonly FieldInfo ClearAnimationField = AccessTools.Field(typeof(UnitAttack), "m_ClearAnimationOnFinish");
        private static readonly FieldInfo HasStartedAttackField = AccessTools.Field(typeof(UnitAttack), "m_HasStartedAttack");
        // UnitCommand.HasAnimation: while false, the base Tick acts at once (OnAction, which triggers the planned attack).
        private static readonly FieldInfo HasAnimationField = AccessTools.Field(typeof(Kingmaker.UnitLogic.Commands.Base.UnitCommand), "HasAnimation");
        private static readonly FieldInfo PretendActTimeField = AccessTools.Field(typeof(Kingmaker.UnitLogic.Commands.Base.UnitCommand), "m_PretendActTime");
        // Outer guard only (game seconds): each reaction ends definitively, or times out (never authorizing) at the
        // provocation's own safety bound first.
        internal const double ReactionWaitSeconds = 45.0;
        private static readonly ConditionalWeakTable<UnitAttack, State> States = new ConditionalWeakTable<UnitAttack, State>();
        private static readonly ConditionalWeakTable<UnitCommand, DualOrder> Orders = new ConditionalWeakTable<UnitCommand, DualOrder>();
        [ThreadStatic] private static DualOrder _constructing;
        [ThreadStatic] private static State _acting;
        private static long _filtered, _skipped, _reloaded, _penaltiesWithheld, _refused;

        internal static long FilteredAttacks { get { return Interlocked.Read(ref _filtered); } }
        internal static long SkippedAttacks { get { return Interlocked.Read(ref _skipped); } }
        internal static long ContinuationReloads { get { return Interlocked.Read(ref _reloaded); } }
        internal static long PenaltiesWithheld { get { return Interlocked.Read(ref _penaltiesWithheld); } }
        internal static long RefusedCommands { get { return Interlocked.Read(ref _refused); } }

        private static FirearmAttackOrderLedger Ledger { get { return BrokenSequenceSuppressionRuntime.Orders; } }

        /// <summary>A player attack order for a unit holding two pistols, bound to its target and exact items.</summary>
        private sealed class DualOrder
        {
            internal UnitEntityData Actor, Target;
            internal ItemEntityWeapon Primary, Secondary;
            internal int PrimaryEpoch, SecondaryEpoch;
            internal bool Submitting, Accepted, Preview, Cancelled;
            internal readonly List<ItemEntityWeapon> Released = new List<ItemEntityWeapon>();
        }

        private sealed class State
        {
            internal UnitEntityData Actor;
            internal ItemEntityWeapon Primary, Secondary;
            internal DualOrder Order;
            internal UnitEntityData OriginalTarget, PreparedTarget;
            internal bool OriginalUnconscious, LeftOriginal;
            internal string BoundaryDecision, BoundaryTarget;
            internal int BoundaryIndex = -1;
            internal bool PendingCancelled;
            internal DualFirearmAttackPlan Plan;
            internal PlannedAttackHand[] NativeOrder;
            internal readonly List<int> Skipped = new List<int>();
            internal readonly List<string> Reasons = new List<string>();
            internal bool TwoWeaponPenalty, OffHandAttackClaimed, Refused, FullAttack;
            internal readonly HashSet<ItemEntityWeapon> BrokeDuringCommand = new HashSet<ItemEntityWeapon>();
            internal PendingHandling Pending;
            // A holster whose reactions already resolved for the scheduled attack being started (the pistol it freed a hand
            // for, the exact item it puts away, and that attack's index). Reconsidering that attack's reload does not put a
            // weapon away again, so while the hands are unchanged it provokes no second holster. It applies only to that
            // attack: it is discarded when the attack is skipped, when any attack is made, or when a reload commits.
            internal ItemEntityWeapon HolsterResolvedFor;
            internal ReloadHandling HolsterResolved;
            internal int HolsterResolvedAttackIndex;
        }

        /// <summary>A later attack's provoking handling, waiting for its reactions before the reload commits.</summary>
        private sealed class PendingHandling
        {
            internal AttackReload Demand;
            internal bool Cancelled;
            internal ItemEntityWeapon Weapon;
            internal bool Lightning;
            internal FirearmHandlingTicket Ticket;
            internal double Deadline;
            // Ordinary reload in two provoking steps: the holster resolves first, then the loading step is provoked.
            internal bool LoadingProvoked;
            // The handling performed before the wait: the holster's decision and the exact item it put away.
            internal ReloadHandling Performed;
            internal bool HandlingChanged;
            // A Lightning Reload's ammunition profile when it started; it commits only with that profile, and only while
            // no ordinary free reload has become legal (a fresh decision would make that reload instead).
            internal object LightningProfile;
            internal bool LightningChanged;
        }

        internal static void Install(HarmonyInstance harmony)
        {
            if (harmony == null) throw new ArgumentNullException("harmony");
            if (AttackIndexField == null || ClearAnimationField == null || HasStartedAttackField == null ||
                HasAnimationField == null || PretendActTimeField == null)
                throw new MissingFieldException("UnitAttack attack index or animation fields were unavailable.");
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo full = typeof(UnitAttack).GetMethod("CreateFullAttack", all, null, Type.EmptyTypes, null);
            MethodInfo single = typeof(UnitAttack).GetMethod("CreateSingleAttack", all, null, Type.EmptyTypes, null);
            MethodInfo start = typeof(UnitAttack).GetMethod("TryStartNextAttack", all, null, new[] { typeof(bool) }, null);
            MethodInfo action = typeof(UnitAttack).GetMethod("OnAction", all, null, Type.EmptyTypes, null);
            MethodInfo penalty = typeof(TwoWeaponFightingAttackPenalty).GetMethod("OnEventAboutToTrigger", all, null,
                new[] { typeof(RuleCalculateAttackBonusWithoutTarget) }, null);
            if (full == null || single == null || start == null || action == null || penalty == null)
                throw new MissingMethodException("Native dual-weapon attack contract was unavailable.");
            harmony.Patch(full, null, new HarmonyMethod(Own("AfterCreateFullAttack")), null);
            harmony.Patch(single, null, new HarmonyMethod(Own("AfterCreateSingleAttack")), null);
            harmony.Patch(start, new HarmonyMethod(Own("BeforeStartAttack")), null, null);
            MethodInfo onStart = typeof(UnitAttack).GetMethod("OnStart", all, null, Type.EmptyTypes, null);
            if (onStart == null) throw new MissingMethodException("UnitAttack.OnStart was unavailable.");
            harmony.Patch(onStart, null, new HarmonyMethod(Own("AfterOnStart")), null);
            harmony.Patch(action, new HarmonyMethod(Own("BeforeAction")), new HarmonyMethod(Own("AfterAction")), null);
            harmony.Patch(penalty, new HarmonyMethod(Own("BeforeTwoWeaponPenalty")), null, null);
        }

        private static MethodInfo Own(string name)
        {
            return typeof(DualFirearmAttackRuntime).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
        }

        // ---- player order provenance ----

        /// <summary>
        /// Wraps the native construction of a player attack order for a unit holding two pistols. The order captures its
        /// target, both exact pistols and their degradation generations. It authorizes nothing until accepted through
        /// ordinary input (<see cref="SubmitDual"/>).
        /// </summary>
        internal static UnitCommand ConstructPlayerOrder(UnitEntityData actor, UnitEntityData target, Func<UnitCommand> construct)
        {
            if (construct == null) throw new ArgumentNullException("construct");
            DualOrder order = Capture(actor, target);
            DualOrder previous = _constructing;
            _constructing = order;
            UnitCommand command;
            try { command = construct(); }
            finally { _constructing = previous; }
            if (command != null && order != null)
            {
                Orders.Remove(command);
                Orders.Add(command, order);
            }
            return command;
        }

        private static DualOrder Capture(UnitEntityData actor, UnitEntityData target)
        {
            ExactEquippedFirearmContext primary, secondary;
            if (actor == null || actor.Descriptor == null || target == null ||
                !ExactEquippedFirearmResolver.TryResolveDualEarlyPistols(actor.Descriptor, out primary, out secondary))
                return null;
            return new DualOrder
            {
                Actor = actor, Target = target, Primary = primary.Weapon, Secondary = secondary.Weapon,
                PrimaryEpoch = Ledger.Epoch(actor, primary.Weapon), SecondaryEpoch = Ledger.Epoch(actor, secondary.Weapon)
            };
        }

        internal static bool IsConstructingPlayerOrder { get { return _constructing != null; } }

        /// <summary>
        /// Ordinary-input submission of a two-pistol order. A preview never accepts or releases anything. Otherwise the
        /// order is accepted only if the native command is actually retained for the same actor (or already completed
        /// successfully inside the submission); a refused or merged submission cancels it and restores any hold it
        /// released. Returns false when the command is not a dual order.
        /// </summary>
        internal static bool SubmitDual(UnitCommands commands, UnitCommand command, NativeFirearmAttackOrder.InputInvocation invocation)
        {
            DualOrder order;
            if (command == null || commands == null || !Orders.TryGetValue(command, out order) || order == null) return false;
            if (invocation != null && invocation.Simulated)
            {
                order.Preview = true;
                commands.Run(command);
                return true;
            }
            if (!ReferenceEquals(commands, order.Actor.Commands) || order.Cancelled)
            {
                Cancel(order);
                commands.Run(command);
                return true;
            }
            order.Submitting = true;
            try
            {
                commands.Run(command);
            }
            catch
            {
                order.Submitting = false;
                Cancel(order);
                throw;
            }
            order.Submitting = false;
            bool retained = ReferenceEquals(command.Executor, order.Actor) && !command.IsFinished &&
                (commands.Raw.Contains(command) || commands.Queue.Contains(command));
            bool finishedNormally = command.IsFinished && command.Result == UnitCommand.ResultType.Success;
            if ((retained || finishedNormally) && !order.Cancelled)
            {
                order.Accepted = true;
                if (invocation != null) invocation.SubmittedDual.Add(command);
            }
            else
            {
                Cancel(order);
            }
            return true;
        }

        /// <summary>A later native input failure in the same handler revokes the orders it submitted.</summary>
        internal static void RevokeSubmitted(UnitCommand command)
        {
            DualOrder order;
            if (command == null || !Orders.TryGetValue(command, out order) || order == null) return;
            Cancel(order);
            if (order.Actor != null && (order.Actor.Commands.Raw.Contains(command) || order.Actor.Commands.Queue.Contains(command)))
                command.Interrupt(true);
        }

        /// <summary>The native command ended without success or was force-finished: its order is cancelled.</summary>
        internal static void Interrupted(UnitCommand command)
        {
            DualOrder order;
            if (command != null && Orders.TryGetValue(command, out order) && order != null && !order.Preview) Cancel(order);
        }

        private static void Cancel(DualOrder order)
        {
            if (order == null) return;
            order.Cancelled = true;
            foreach (ItemEntityWeapon item in order.Released) Ledger.ResuppressAfterCancelledOrder(order.Actor, item);
            order.Released.Clear();
        }

        /// <summary>Whether this order currently authorizes using this exact item despite a misfire hold.</summary>
        private static bool Authorizes(DualOrder order, UnitAttack command, UnitEntityData actor, ItemEntityWeapon item)
        {
            if (order == null || item == null || actor == null || order.Cancelled || order.Preview ||
                !(order.Accepted || order.Submitting) || !ReferenceEquals(order.Actor, actor)) return false;
            if (command != null && !ReferenceEquals(command.Target, order.Target)) return false;
            int epoch;
            if (ReferenceEquals(item, order.Primary)) epoch = order.PrimaryEpoch;
            else if (ReferenceEquals(item, order.Secondary)) epoch = order.SecondaryEpoch;
            else return false;
            return epoch == Ledger.Epoch(actor, item);
        }

        private static bool ConstructionAuthorizes(UnitEntityData actor, ItemEntityWeapon item)
        {
            DualOrder order = _constructing;
            if (order == null || item == null || !ReferenceEquals(order.Actor, actor)) return false;
            if (ReferenceEquals(item, order.Primary)) return order.PrimaryEpoch == Ledger.Epoch(actor, item);
            if (ReferenceEquals(item, order.Secondary)) return order.SecondaryEpoch == Ledger.Epoch(actor, item);
            return false;
        }

        private static bool Held(UnitEntityData actor, ItemEntityWeapon item, bool authorized)
        {
            return !authorized && (Ledger.IsSuppressed(actor, item) || Ledger.RequiresOrder(actor, item));
        }

        /// <summary>
        /// An order captured before this item's latest committed degradation stays stale for the item, whatever its hold
        /// flags say now (a later recovery clears the flags but keeps the newer generation): it may not use that item.
        /// </summary>
        private static bool Stale(DualOrder order, UnitEntityData actor, ItemEntityWeapon item)
        {
            if (order == null || item == null) return false;
            if (ReferenceEquals(item, order.Primary)) return order.PrimaryEpoch != Ledger.Epoch(actor, item);
            if (ReferenceEquals(item, order.Secondary)) return order.SecondaryEpoch != Ledger.Epoch(actor, item);
            return false;
        }

        private static bool HeldFor(State state, UnitAttack command, ItemEntityWeapon item)
        {
            return Stale(state.Order, state.Actor, item) || Held(state.Actor, item, Authorized(state, command, item));
        }

        // ---- resources ----

        private struct Planning
        {
            internal HandResources Primary, Secondary;
            internal int SharedReloads;
            internal bool LightningAvailable;
        }

        /// <summary>What one held pistol can draw on for a new command, from its live state and the unit's capabilities.</summary>
        internal static HandResources Resources(UnitEntityData actor, ItemEntityWeapon weapon, bool authorized, bool stale,
            bool sequence, ref int sharedReloads)
        {
            ExactEquippedFirearmContext context;
            string reason;
            if (actor == null || weapon == null ||
                !ExactEquippedFirearmResolver.TryResolveItem(actor.Descriptor, weapon, out context, out reason))
                return new HandResources(0, false, false, false);
            // An item restriction (a Dragon's Breath load, a live infusion past the wielder's round allowance) leaves this
            // pistol out of the order; its load, infusion and duration stay. The other pistol is planned as usual (F17).
            bool usable = context.EffectiveCondition != FirearmCondition.Wrecked && !stale && !Held(actor, weapon, authorized) &&
                FirearmUseEligibility.ItemShotRefusal(actor, weapon) == null;
            // A whole sequence counts grit regainable during it; a shot that must be possible now does not.
            // Both questions are about the same reload, and nothing is spent between them.
            var priced = PriceReload(actor, weapon, true);
            var free = FreeReload(priced);
            var lightning = FreeLightning(actor, weapon, true, priced);
            bool immediateFree = usable && free != null && IsIterative(free.Plan.Profile);
            bool immediateLightning = usable && lightning != null && IsIterative(lightning.ReloadPlan.Profile);
            if (sequence && usable && !immediateFree && !immediateLightning)
            {
                using (FirearmHandlingCapabilities.PlanningSequence())
                {
                    // The scope changes which hands can be freed, so the reload is evaluated again.
                    priced = PriceReload(actor, weapon, true);
                    free = FreeReload(priced);
                    lightning = FreeLightning(actor, weapon, true, priced);
                }
            }
            int units = 0;
            if (free != null && free.Plan != null && free.Inventory != null) units = free.Inventory.AvailableLoads(free.Plan.Profile);
            else if (lightning != null && lightning.ReloadPlan != null && lightning.ReloadPlan.Inventory != null)
                units = lightning.ReloadPlan.Inventory.AvailableLoads(lightning.ReloadPlan.Profile);
            if (units > sharedReloads) sharedReloads = units;
            return new HandResources(context.Firearm.Repository.State.LoadedRounds, usable,
                immediateFree, immediateLightning,
                !immediateFree && usable && free != null && IsIterative(free.Plan.Profile),
                !immediateLightning && usable && lightning != null && IsIterative(lightning.ReloadPlan.Profile));
        }

        private static bool IsIterative(Ammunition.ReloadAmmunitionProfile profile)
        {
            return profile != null && profile.SourceKind != Ammunition.ReloadAmmunitionSourceKind.DragonsBreathCartridge;
        }

        private static Planning Plan(UnitEntityData actor, ItemEntityWeapon primary, bool primaryAuthorized,
            ItemEntityWeapon secondary, bool secondaryAuthorized, DualOrder order = null, bool sequence = false)
        {
            var planning = new Planning();
            int shared = 0;
            planning.Primary = Resources(actor, primary, primaryAuthorized, Stale(order, actor, primary), sequence, ref shared);
            planning.Secondary = Resources(actor, secondary, secondaryAuthorized, Stale(order, actor, secondary), sequence, ref shared);
            planning.SharedReloads = shared;
            planning.LightningAvailable = planning.Primary.LightningEligible || planning.Secondary.LightningEligible;
            return planning;
        }

        /// <summary>
        /// The available reload plan for this exact pistol when the Reload Firearm auto-use setting is on and the
        /// effective reload is genuinely free with a legally obtained hand; otherwise null.
        /// </summary>
        internal static ReloadTestMusketAvailability LegalFreeReload(UnitEntityData actor, ItemEntityWeapon weapon)
        {
            return LegalFreeReload(actor, weapon, false);
        }

        internal static ReloadTestMusketAvailability LegalFreeReload(UnitEntityData actor, ItemEntityWeapon weapon,
            bool assumeEmpty)
        {
            return FreeReload(PriceReload(actor, weapon, assumeEmpty));
        }

        /// <summary>What reloading this exact pistol takes now, or null when the auto-use setting is off. It is read for one
        /// decision and never kept: handling, reloading and firing evaluate it again.</summary>
        private static ReloadTestMusketAvailability PriceReload(UnitEntityData actor, ItemEntityWeapon weapon, bool assumeEmpty)
        {
            if (actor == null || actor.Descriptor == null || weapon == null) return null;
            if (!AutoUseReload(actor) || BlueprintBootstrap.BasicAmmunition == null) return null;
            return ReloadTestMusketRuntime.EvaluateItem(actor.Descriptor, weapon,
                BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall, assumeEmpty);
        }

        private static ReloadTestMusketAvailability FreeReload(ReloadTestMusketAvailability availability)
        {
            return availability != null && availability.IsAvailable && availability.Plan != null &&
                availability.Plan.Action == EffectiveReloadAction.Free && IsIterative(availability.Plan.Profile) ? availability : null;
        }

        internal static bool AutoUseReload(UnitEntityData actor)
        {
            return actor.AutoUseAbility != null && BlueprintBootstrap.ReloadTestMusketAbility != null &&
                ReferenceEquals(actor.AutoUseAbility.Blueprint, BlueprintBootstrap.ReloadTestMusketAbility);
        }

        /// <summary>
        /// The free Lightning Reload of this exact pistol (Reload Firearm auto-use on, the deed granted, its shared
        /// once-per-round allowance unused, its action Free, a legally obtained hand), or null.
        /// </summary>
        internal static Deeds.LightningReloadAvailability FreeLightning(UnitEntityData actor, ItemEntityWeapon weapon, bool assumeEmpty)
        {
            return FreeLightning(actor, weapon, assumeEmpty, null);
        }

        /// <param name="priced">The ordinary reload of this pistol under the same assumption, already evaluated by this same
        /// decision; null evaluates it here.</param>
        internal static Deeds.LightningReloadAvailability FreeLightning(UnitEntityData actor, ItemEntityWeapon weapon, bool assumeEmpty,
            ReloadTestMusketAvailability priced)
        {
            if (actor == null || actor.Descriptor == null || weapon == null || !AutoUseReload(actor)) return null;
            var gunslinger = BlueprintBootstrap.GunslingerClass;
            var lightning = gunslinger == null ? null : gunslinger.LightningReload;
            if (lightning == null || actor.Descriptor.Abilities.GetAbility(lightning.Ability) == null ||
                BlueprintBootstrap.BasicAmmunition == null) return null;
            // The deed's price and its hand rule rest on one evaluation of the ordinary reload.
            ReloadTestMusketAvailability hands = priced ?? ReloadTestMusketRuntime.EvaluateItem(actor.Descriptor, weapon,
                BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall, assumeEmpty);
            Deeds.LightningReloadAvailability availability = Deeds.LightningReloadRuntime.Evaluate(actor.Descriptor, weapon,
                BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall,
                lightning.UsedMarker, assumeEmpty, hands);
            if (!availability.Decision.IsAvailable || availability.Decision.Action != Deeds.LightningReloadAction.Free ||
                availability.Firearm == null || !ReferenceEquals(availability.Firearm.Weapon, weapon) ||
                availability.ReloadPlan == null || !IsIterative(availability.ReloadPlan.Profile)) return null;
            // Freeing the loading hand must itself be legal (the deed's reload exception does not create a hand).
            return hands.HandDecision == ReloadHandDecision.Blocked ? null : availability;
        }

        /// <summary>
        /// Attack-factory decision for two held pistols: allowed when either pistol could make a shot (chamber, legal
        /// free reload, or the shared free Lightning Reload); otherwise the player-facing reason.
        /// </summary>
        internal static bool MayConstructAttack(UnitEntityData actor, out string reason)
        {
            return MayConstructAttack(actor, null, out reason);
        }

        /// <summary>
        /// The factory decision for a fresh player order against <paramref name="target"/>: evaluated with the
        /// authorization that this order can supply (as its construction will), before the order exists. A preview or a
        /// stale order releases nothing: release happens only when an accepted order begins.
        /// </summary>
        internal static bool MayConstructAttack(UnitEntityData actor, UnitEntityData target, out string reason)
        {
            return MayConstructAttack(actor, target, out reason, out _);
        }

        internal static bool MayConstructAttack(UnitEntityData actor, UnitEntityData target, out string reason,
            out bool roundLimit)
        {
            roundLimit = false;
            reason = null;
            ExactEquippedFirearmContext primary, secondary;
            if (actor == null || !ExactEquippedFirearmResolver.TryResolveDualEarlyPistols(actor.Descriptor, out primary, out secondary))
                return true;
            DualOrder previous = _constructing;
            if (target != null && previous == null) _constructing = Capture(actor, target);
            try { return MayConstructAttackNow(actor, primary, secondary, out reason, out roundLimit); }
            finally { _constructing = previous; }
        }

        /// <summary>
        /// Whether one of the two pistols itself can fire. A spell carried by the shot needs that; another limb does not help.
        /// </summary>
        internal static bool MayFirePistol(UnitEntityData actor, out string reason)
        {
            reason = null;
            ExactEquippedFirearmContext primary, secondary;
            return actor != null && ExactEquippedFirearmResolver.TryResolveDualEarlyPistols(actor.Descriptor, out primary, out secondary) &&
                MayConstructAttackNow(actor, primary, secondary, out reason, out _, false);
        }

        private static bool MayConstructAttackNow(UnitEntityData actor, ExactEquippedFirearmContext primary,
            ExactEquippedFirearmContext secondary, out string reason, out bool roundLimit, bool otherLimbs = true)
        {
            roundLimit = false;
            reason = null;
            // An attack that uses neither pistol (a natural or other limb the native full attack includes) can still be
            // made when neither pistol can fire.
            if (otherLimbs && OtherLimb(actor) != null) return true;
            Planning planning = Plan(actor, primary.Weapon, ConstructionAuthorizes(actor, primary.Weapon),
                secondary.Weapon, ConstructionAuthorizes(actor, secondary.Weapon));
            if (DualFirearmAttackPlanPolicy.SelectSingleAttack(planning.Primary, planning.Secondary,
                planning.SharedReloads, planning.LightningAvailable,
                GunChemist.GunChemistRuntime.Budget(actor, primary.Weapon, secondary.Weapon)).HasValue) return true;
            if (planning.Primary.CanShoot(planning.SharedReloads, planning.LightningAvailable) ||
                planning.Secondary.CanShoot(planning.SharedReloads, planning.LightningAvailable))
            {
                roundLimit = true;
                reason = actor.CharacterName + " already fired an infused shot this round.";
                return false;
            }
            bool bothWrecked = primary.EffectiveCondition == FirearmCondition.Wrecked &&
                secondary.EffectiveCondition == FirearmCondition.Wrecked;
            string restricted = FirearmUseEligibility.ItemRestriction(actor, primary.Weapon, out roundLimit) ??
                FirearmUseEligibility.ItemRestriction(actor, secondary.Weapon, out roundLimit);
            reason = restricted != null ? restricted + " The other pistol cannot fire now." : bothWrecked
                ? "Both pistols are Wrecked."
                : "Neither pistol is ready. Reload an empty pistol, or give a new attack order after a misfire.";
            return false;
        }

        /// <summary>A limb that is not a hand and carries a weapon (as the native full attack includes it), or null.</summary>
        private static WeaponSlot OtherLimb(UnitEntityData actor)
        {
            if (actor == null || actor.Body == null || actor.Body.AdditionalLimbs == null) return null;
            return actor.Body.AdditionalLimbs.FirstOrDefault(limb => limb != null && limb.HasWeapon && limb.HasItem);
        }

        // ---- command list construction ----

        private static State Begin(UnitAttack command)
        {
            UnitEntityData actor = command == null ? null : command.Executor;
            ExactEquippedFirearmContext primary, secondary;
            // A character who may not fire has both pistols' shots withheld (FirearmShotWithholding): nothing is planned,
            // reloaded or held back for them, and any other attack (a natural weapon) proceeds natively.
            if (actor == null || actor.Descriptor == null || !FirearmUseEligibility.MayFire(actor) ||
                !ExactEquippedFirearmResolver.TryResolveDualEarlyPistols(actor.Descriptor, out primary, out secondary))
                return null;
            DualOrder order;
            if (!Orders.TryGetValue(command, out order)) order = null;
            var state = new State { OriginalTarget = command.Target, Actor = actor, Primary = primary.Weapon, Secondary = secondary.Weapon, Order = order };
            state.OriginalUnconscious = command.Target != null && command.Target.Descriptor.State.IsUnconscious;
            States.Remove(command);
            States.Add(command, state);
            foreach (ItemEntityWeapon item in new[] { state.Primary, state.Secondary })
            {
                // An accepted order for this target and this exact item at its current generation releases its hold.
                if (Authorizes(order, command, actor, item) && Ledger.IsSuppressed(actor, item))
                {
                    Ledger.ReleaseForPlayerOrder(actor, item);
                    if (!order.Released.Contains(item)) order.Released.Add(item);
                }
            }
            return state;
        }

        private static bool Authorized(State state, UnitAttack command, ItemEntityWeapon item)
        {
            return Authorizes(state.Order, command, state.Actor, item);
        }

        private static PlannedAttackHand HandOf(AttackHandInfo attack)
        {
            HandSlot hand = attack == null ? null : attack.Hand as HandSlot;
            if (hand == null) return PlannedAttackHand.Other;
            return hand.IsPrimaryHand ? PlannedAttackHand.Primary : PlannedAttackHand.Secondary;
        }

        private static void AfterCreateFullAttack(UnitAttack __instance, ref List<AttackHandInfo> __result)
        {
            try
            {
                State state = Begin(__instance);
                if (state == null || __result == null || __result.Count == 0) return;
                var hands = new List<PlannedAttackHand>(__result.Count);
                foreach (AttackHandInfo attack in __result) hands.Add(HandOf(attack));
                Planning planning = Plan(state.Actor, state.Primary, Authorized(state, __instance, state.Primary),
                    state.Secondary, Authorized(state, __instance, state.Secondary), state.Order, true);
                DualFirearmAttackPlan plan = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, planning.Primary,
                    planning.Secondary, planning.SharedReloads, planning.LightningAvailable,
                    GunChemist.GunChemistRuntime.Budget(state.Actor, state.Primary, state.Secondary));
                state.NativeOrder = hands.ToArray();
                state.Plan = plan;
                if (!plan.HasAttack)
                {
                    // Keep the native list so the command can initialize; it is refused before any animation starts.
                    state.Refused = true;
                    Interlocked.Increment(ref _refused);
                    Log("dual.command-refused", "reason=no-pistol-can-fire;planned=" + __result.Count);
                    return;
                }

                state.OffHandAttackClaimed = plan.OffHandAttackClaimed;
                state.TwoWeaponPenalty = plan.TwoWeaponPenalty;
                state.FullAttack = true;
                if (plan.Kept.Count == __result.Count) return;
                var kept = new List<AttackHandInfo>(plan.Kept.Count);
                for (int number = 0; number < plan.Kept.Count; number++)
                {
                    AttackHandInfo original = __result[plan.Kept[number]];
                    // Keep the native hand and penalty; renumber so the first attack made is the command's first attack.
                    kept.Add(new AttackHandInfo(original.Hand, original.AttackBonusPenalty, number));
                }
                Interlocked.Add(ref _filtered, __result.Count - kept.Count);
                Log("dual.full-attack-planned", "planned=" + __result.Count + ";kept=" + kept.Count +
                    ";offHandClaimed=" + plan.OffHandAttackClaimed + ";sharedReloads=" + planning.SharedReloads +
                    ";lightning=" + (plan.LightningHand.HasValue ? plan.LightningHand.Value.ToString() : "none") +
                    ";order=" + (state.Order != null));
                __result = kept;
            }
            catch (Exception exception)
            {
                Failure("dual.full-attack-plan-failed", exception);
            }
        }

        private static void AfterCreateSingleAttack(UnitAttack __instance, ref List<AttackHandInfo> __result)
        {
            try
            {
                State state = Begin(__instance);
                if (state == null) return;
                state.OffHandAttackClaimed = false;
                Planning planning = Plan(state.Actor, state.Primary, Authorized(state, __instance, state.Primary),
                    state.Secondary, Authorized(state, __instance, state.Secondary), state.Order);
                PlannedAttackHand? hand = DualFirearmAttackPlanPolicy.SelectSingleAttack(planning.Primary,
                    planning.Secondary, planning.SharedReloads, planning.LightningAvailable,
                    GunChemist.GunChemistRuntime.Budget(state.Actor, state.Primary, state.Secondary));
                if (!hand.HasValue)
                {
                    // Neither pistol can fire: the native single attack's own fallback, a limb that is not a hand.
                    WeaponSlot limb = OtherLimb(state.Actor);
                    if (limb != null)
                    {
                        __result = new List<AttackHandInfo> { new AttackHandInfo(limb, 0, 0) };
                        Log("dual.single-attack-other-limb", "item=" + limb.MaybeItem.Blueprint.name);
                        return;
                    }
                    state.Refused = true;
                    Interlocked.Increment(ref _refused);
                    Log("dual.command-refused", "reason=no-pistol-can-fire;single=true");
                    return;
                }

                HandSlot slot = hand.Value == PlannedAttackHand.Primary
                    ? state.Actor.Body.PrimaryHand : state.Actor.Body.SecondaryHand;
                if (__result != null && __result.Count == 1 && ReferenceEquals(__result[0].Hand, slot)) return;
                __result = new List<AttackHandInfo> { new AttackHandInfo(slot, 0, 0) };
                Log("dual.single-attack-hand", "hand=" + hand.Value);
            }
            catch (Exception exception)
            {
                Failure("dual.single-attack-select-failed", exception);
            }
        }

        // ---- per-attack continuation ----

        /// <summary>
        /// Every attack's start: the exact pistol is checked against the live state at the last point the attack can still
        /// be stopped, and its free reload (or the shared Lightning Reload for it) is performed here, immediately before
        /// the shot that uses it. An attack that can no longer be made is skipped; if none remains the native command is
        /// interrupted before any further animation.
        /// </summary>
        // The observer reads this command's original indices independently of
        // the compressed native list. State is weakly keyed to the command.
        internal static object PlanFor(UnitAttack command)
        {
            State state;
            return command != null && States.TryGetValue(command, out state) ? state : null;
        }

        private static bool ObserveBoundary(UnitAttack command, State state)
        {
            GunChemist.GunChemistRuntime.ObserveTarget(command);
            var original = state.OriginalTarget;
            state.LeftOriginal |= !ReferenceEquals(command.Target, original) || original == null ||
                original.Destroyed || !original.IsInGame || original.Descriptor.State.IsDead ||
                GunChemist.FastOrdnanceRules.LostConsciousness(state.OriginalUnconscious,
                    original.Descriptor.State.IsUnconscious) || !command.IsUnitEnoughClose;
            return state.LeftOriginal;
        }

        // LeftOriginal controls native replanning only. The current reload
        // ticket, including the exact target and slot, is validated separately.
        private static bool LegalTarget(UnitAttack command, State state)
        {
            var target = command.Target;
            return target != null && !target.Destroyed && target.IsInGame && !target.Descriptor.State.IsDead &&
                CanAct(state.Actor) && state.Actor.CanAttack(target) && command.IsUnitEnoughClose;
        }

        private static bool BeforeStartAttack(UnitAttack __instance, bool __0, ref bool __result)
        {
            State state;
            if (__instance == null) return true;
            // One firearm: a provoking reload before a later iterative shot resolves its reactions first.
            if (!States.TryGetValue(__instance, out state))
                return FreeActionFullAttackReloadPatch.BeforeStartNext(__instance, __0, ref __result);
            if (state.Refused)
            {
                __result = false;
                return false;
            }
            try
            {
                ObserveBoundary(__instance, state);
                if (state.Pending != null)
                {
                    PendingHandling waiting = state.Pending;
                    if (!waiting.Cancelled && state.LeftOriginal && !waiting.Demand.Valid(state.Actor, waiting.Weapon))
                    {
                        waiting.Cancelled = state.PendingCancelled = true;
                        ForgetResolvedHolster(state);
                    }
                    switch (ReactionBoundary.Next(waiting.Cancelled, waiting.Ticket.Resolved,
                        waiting.Ticket.Authorizes, Now() < waiting.Deadline, CanAct(state.Actor)))
                    {
                        case ReactionStep.Wait:
                            return Postpone(__instance, ref __result);
                        case ReactionStep.Stop:
                            state.Pending = null;
                            state.Refused = true;
                            __result = false;
                            return false;
                        case ReactionStep.Replan:
                            state.Pending = null;
                            break;
                    }
                }
                if (state.Pending != null)
                {
                    PendingHandling pending = state.Pending;
                    if (!pending.Demand.Valid(state.Actor, pending.Weapon))
                    {
                        state.Pending = null;
                        Log("dual.reload-cancelled", "hand=" + HandName(state, pending.Weapon));
                        __result = false;
                        return false;
                    }
                    // The preference and both round limits may have changed
                    // during handling. Replan before another reaction or debit.
                    if (!GunChemist.GunChemistRuntime.CanFireAfterReload(__instance))
                    {
                        state.Pending = null;
                        ForgetResolvedHolster(state);
                    }
                }
                if (state.Pending != null)
                {
                    PendingHandling pending = state.Pending;
                    if (pending.Ticket.Resolved && pending.Ticket.Authorizes && (pending.Lightning || !pending.LoadingProvoked) &&
                        pending.Performed != null && pending.Performed.Decision == ReloadHandDecision.FreeHolsterAndDraw)
                    {
                        state.HolsterResolvedFor = pending.Weapon;
                        state.HolsterResolved = pending.Performed;
                        state.HolsterResolvedAttackIndex = (int)AttackIndexField.GetValue(__instance);
                    }
                    if (pending.Ticket.Resolved && pending.Ticket.Authorizes && pending.Lightning && CanAct(state.Actor))
                        RecheckLightning(state, pending);
                    if (pending.Ticket.Resolved && pending.Ticket.Authorizes && !pending.Lightning && !pending.LoadingProvoked &&
                        CanAct(state.Actor))
                    {
                        // The holster's reactions resolved and the actor can act: now the loading step provokes.
                        ReloadTestMusketAvailability live = LegalFreeReload(state.Actor, pending.Weapon);
                        if (live != null && ReloadHandling.Changed(pending.Performed, live.HandDecision, live.OtherHandItem))
                        {
                            // The hands now need handling the holster did not perform (another item in that hand): the
                            // loading step is not provoked and this reload does not commit.
                            pending.HandlingChanged = true;
                            live = null;
                        }
                        if (live != null)
                        {
                            pending.LoadingProvoked = true;
                            pending.Ticket = ReloadTestMusketRuntime.ProvokeReload(state.Actor.Descriptor, live, true);
                            pending.Deadline = Now() + ReactionWaitSeconds;
                            if (!pending.Ticket.Resolved) return Postpone(__instance, ref __result);
                        }
                    }
                    state.Pending = null;
                    if (!pending.Ticket.Resolved || !pending.Ticket.Authorizes)
                    {
                        // Fail closed: a handling reaction never resolved, so the dependent reload is not committed.
                        Log("dual.handling-unresolved", "hand=" + HandName(state, pending.Weapon));
                        __result = false;
                        return false;
                    }
                    if (!CanAct(state.Actor))
                    {
                        // A reaction left the actor unable to act: the reload does not happen and the attack is not made.
                        Log("dual.handling-interrupted", "hand=" + HandName(state, pending.Weapon));
                        __result = false;
                        return false;
                    }
                    if (pending.HandlingChanged)
                        Log("dual.reload-handling-changed", "hand=" + HandName(state, pending.Weapon));
                    else if (!pending.LightningChanged) CommitPending(__instance, state, pending);
                    // A changed Lightning Reload commits nothing; the attack's reload is decided afresh below.
                }
                // Do not consume slots against the old target before the native
                // selector has had its chance. A pending demand above remains
                // strictly bound to the old target throughout its lifetime.
                if (state.LeftOriginal)
                {
                    bool resolved = (bool)FreeActionFullAttackReloadPatch.UpdateTargetMethod.Invoke(__instance, null);
                    state.BoundaryIndex = __instance.GetAttackIndex();
                    state.BoundaryTarget = __instance.Target?.UniqueId;
                    state.BoundaryDecision = resolved ? "resolved" : "no-target";
                    if (!resolved)
                    {
                        __result = false;
                        return false;
                    }
                }
                ObserveBoundary(__instance, state);
                if (!LegalTarget(__instance, state))
                {
                    __result = false;
                    return false;
                }
                state.PreparedTarget = __instance.Target;
                if (Prepare(__instance, state, true, true) == Step.Postponed) return Postpone(__instance, ref __result);
            }
            catch (Exception exception)
            {
                Failure("dual.start-check-failed", exception);
                __result = false;
                return false;
            }
            if (__instance.PlannedAttack == null)
            {
                __result = false;
                return false;
            }
            return true;
        }

        /// <summary>
        /// The native OnStart marks the first attack started after trying it; when that first attack is waiting for its
        /// handling reactions, the start is re-armed so the native tick retries it.
        /// </summary>
        private static void AfterOnStart(UnitAttack __instance)
        {
            State state;
            if (__instance != null && States.TryGetValue(__instance, out state) && state.Pending != null && !__instance.IsFinished)
                HasStartedAttackField.SetValue(__instance, false);
        }

        /// <summary>Delays this attack's start to a later tick (the native command retries while it has not started).</summary>
        internal static bool Postpone(UnitAttack command, ref bool result)
        {
            HasStartedAttackField.SetValue(command, false);
            // The first attack has started no animation yet. With HasAnimation false the base command would act on its
            // next tick and trigger the planned attack while its handling reactions are still pending (an empty pistol
            // then makes a forced-miss attack). Marking it animated, with no animation and no scheduled act, holds the
            // act until the attack really starts: the native StartAnimation/ScheduleAct then takes over.
            if (command.Animation == null && !(bool)HasAnimationField.GetValue(command) &&
                (float)PretendActTimeField.GetValue(command) <= 0f)
                HasAnimationField.SetValue(command, true);
            result = true;
            return false;
        }

        private static bool CanAct(UnitEntityData actor)
        {
            return actor != null && actor.Descriptor != null && !actor.Descriptor.State.IsDead && actor.Descriptor.State.CanAct;
        }

        private static double Now()
        {
            var game = Kingmaker.Game.Instance;
            return game == null || game.TimeController == null ? 0 : game.TimeController.GameTime.TotalSeconds;
        }

        private static string HandName(State state, ItemEntityWeapon weapon)
        {
            return ReferenceEquals(weapon, state.Primary) ? "Primary" : ReferenceEquals(weapon, state.Secondary) ? "Secondary" : "unknown";
        }

        private static void Reloaded(State state)
        {
            System.Threading.Interlocked.Increment(ref _reloaded);
            ForgetResolvedHolster(state);
        }

        private static void ForgetResolvedHolster(State state)
        {
            state.HolsterResolvedFor = null;
            state.HolsterResolved = null;
        }

        private static bool HolsterAlreadyResolved(UnitAttack command, State state, ItemEntityWeapon weapon,
            ReloadHandDecision decision, ItemEntity other)
        {
            return state.HolsterResolved != null && ReferenceEquals(state.HolsterResolvedFor, weapon) &&
                state.HolsterResolvedAttackIndex == (int)AttackIndexField.GetValue(command) &&
                decision == ReloadHandDecision.FreeHolsterAndDraw && !ReloadHandling.Changed(state.HolsterResolved, decision, other);
        }

        private static object LightningProfileOf(Deeds.LightningReloadAvailability availability)
        {
            return availability == null || availability.ReloadPlan == null ? null : availability.ReloadPlan.Profile;
        }

        /// <summary>
        /// After the holster's reactions for a pending free Lightning Reload resolved: it commits only if a fresh decision
        /// would still make it with the ammunition it started with. If an ordinary free reload has become legal (for
        /// example Use Paper Cartridges switched on with Rapid Reload), that reload is made instead, as a fresh decision
        /// would: its holster's reactions already resolved, so only its loading step provokes, and Lightning Reload stays
        /// unused. If Lightning Reload's ammunition changed otherwise, or it is no longer available, nothing commits.
        /// </summary>
        private static void RecheckLightning(State state, PendingHandling pending)
        {
            ReloadTestMusketAvailability ordinary = LegalFreeReload(state.Actor, pending.Weapon);
            Deeds.LightningReloadAvailability now = FreeLightning(state.Actor, pending.Weapon, false);
            object profileNow = LightningProfileOf(now);
            bool profileChanged = !ReferenceEquals(profileNow, pending.LightningProfile);
            if (ordinary == null && !profileChanged) return;
            string detail = "hand=" + HandName(state, pending.Weapon) + ";ordinaryFreeReload=" + (ordinary != null) +
                ";lightningAvailable=" + (now != null) + ";profileChanged=" + profileChanged;
            if (ordinary != null && !ReloadHandling.Changed(pending.Performed, ordinary.HandDecision, ordinary.OtherHandItem))
            {
                pending.Lightning = false;
                pending.LoadingProvoked = false;
                Log("dual.lightning-replaced-by-reload", detail);
                return;
            }
            pending.LightningChanged = true;
            Log("dual.lightning-reload-changed", detail + ";Lightning Reload was not committed.");
        }

        /// <summary>After its reactions resolved, the pending reload of that exact pistol commits without provoking again.</summary>
        private static void CommitPending(UnitAttack command, State state, PendingHandling pending)
        {
            AttackHandInfo planned = command.PlannedAttack;
            if (planned == null || !ReferenceEquals(planned.Weapon, pending.Weapon) ||
                !pending.Demand.Valid(state.Actor, pending.Weapon)) return;
            FirearmReloadResult result = null;
            if (pending.Lightning)
            {
                ItemEntity otherNow;
                ReloadHandDecision handsNow = ReloadTestMusketRuntime.HandsNow(state.Actor.Descriptor, pending.Weapon, out otherNow);
                if (ReloadHandling.Changed(pending.Performed, handsNow, otherNow))
                    // The holster put away a different item than the one now in that hand: the free reload is not made.
                    Log("dual.lightning-handling-changed", "hand=" + HandName(state, pending.Weapon) + ";liveHand=" + handsNow);
                else if (FreeLightning(state.Actor, pending.Weapon, false) != null)
                    result = Deeds.LightningReloadRuntime.ExecuteInline(state.Actor, pending.Weapon,
                        BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall,
                        BlueprintBootstrap.GunslingerClass.LightningReload.UsedMarker, false, pending.Demand);
            }
            else
            {
                ReloadTestMusketAvailability reload = LegalFreeReload(state.Actor, pending.Weapon);
                if (reload != null)
                    result = ReloadTestMusketRuntime.Commit(state.Actor.Descriptor,
                        BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall, reload,
                        pending.Performed, pending.Demand);
                else
                    // No longer a legal free reload (for example the ammunition was changed back during its reactions):
                    // nothing commits and the attack's reload is decided afresh.
                    Log("dual.reload-no-longer-free", "hand=" + HandName(state, pending.Weapon));
            }
            if (result != null && result.Succeeded)
            {
                Reloaded(state);
                Log(pending.Lightning ? "dual.lightning-reload-before-attack" : "dual.reload-before-attack",
                    "hand=" + HandName(state, pending.Weapon) + ";rounds=" + result.RoundsLoaded + ";afterReactions=true");
            }
            // Otherwise the attack is re-checked by Prepare and skipped if its pistol is still empty.
        }

        // The acting command is saved and restored around each OnAction so a nested attack resolution cannot drop or
        // leak the outer command's state.
        private static bool BeforeAction(UnitAttack __instance, out State __state, ref UnitCommand.ResultType __result)
        {
            __state = _acting;
            State state;
            _acting = __instance != null && States.TryGetValue(__instance, out state) ? state : null;
            if (_acting == null) return true;
            state = _acting;
            ObserveBoundary(__instance, state);
            if (state.Refused || state.Pending != null)
            {
                __result = UnitCommand.ResultType.Interrupt;
                return false;
            }
            var step = __instance.PlannedAttack;
            var slot = step == null ? null : step.Hand as HandSlot;
            if (slot == null) return true;
            var item = slot.IsPrimaryHand ? state.Primary : state.Secondary;
            ExactEquippedFirearmContext current;
            string reason;
            // The animation may have started before an interruption or change of equipment.
            // Never substitute the new item or issue a roll on a now-blocked paid layer.
            if (ReferenceEquals(step.Weapon, item) && ReferenceEquals(slot.MaybeWeapon, item) &&
                AttackReloadStep.MayResolve(state.PreparedTarget, __instance.Target, LegalTarget(__instance, state)) &&
                FirearmUseEligibility.MayFire(state.Actor) &&
                !HeldFor(state, __instance, item) &&
                ExactEquippedFirearmResolver.TryResolveItem(state.Actor.Descriptor, item, out current, out reason) &&
                current.EffectiveCondition != FirearmCondition.Wrecked && !current.Firearm.Repository.State.IsEmpty &&
                !GunChemist.CartridgeResolutionRuntime.HoldsDragonsBreath(item) &&
                GunChemist.GunChemistRuntime.CanFirePlanned(__instance, item)) return true;
            __result = UnitCommand.ResultType.Interrupt;
            return false;
        }

        private static void AfterAction(UnitAttack __instance, ref UnitCommand.ResultType __result, State __state)
        {
            _acting = __state;
            State state;
            try
            {
                if (__instance == null || !States.TryGetValue(__instance, out state)) return;
                RuleAttackWithWeapon previous = __instance.LastAttackRule;
                object degraded;
                if (previous != null && previous.AttackRoll != null &&
                    FirearmMisfireRuntime.TryGetCommittedDegradation(previous.AttackRoll, out degraded))
                {
                    var item = degraded as ItemEntityWeapon;
                    if (item != null) state.BrokeDuringCommand.Add(item);
                }

                // An attack was made: a holster resolved for an earlier attempt no longer applies to any later attack.
                ForgetResolvedHolster(state);
                if (ObserveBoundary(__instance, state)) return;
                if (__result != UnitCommand.ResultType.None) return;
                // Look ahead without side effects: skip attacks that can no longer be made and end the command when none
                // remains. Reloads happen only at the start of the attack that uses them.
                Prepare(__instance, state, false);
                if (__instance.PlannedAttack == null)
                {
                    ClearAnimationField.SetValue(__instance, false);
                    __result = UnitCommand.ResultType.Success;
                    Log("dual.sequence-ended", "reason=no-remaining-attack-can-fire");
                }
            }
            catch (Exception exception)
            {
                Failure("dual.continuation-failed", exception);
                // Fail closed: end the remaining attacks rather than animate a shot that may not be legal.
                ClearAnimationField.SetValue(__instance, false);
                __result = UnitCommand.ResultType.Success;
            }
        }

        /// <summary>
        /// Advances past scheduled attacks whose pistol cannot fire now. With <paramref name="execute"/>, performs the
        /// legal free reload (or the shared Lightning Reload) of the next attack's exact pistol. Never reassigns an attack.
        /// </summary>
        private enum Step { Ready, Postponed }

        private static Step Prepare(UnitAttack command, State state, bool execute)
        {
            return Prepare(command, state, execute, false);
        }

        /// <param name="mayWait">A later attack's start: provoking handling raises its reactions and postpones the attack
        /// until they resolve. The first attack of a command commits its handling at once.</param>
        private static Step Prepare(UnitAttack command, State state, bool execute, bool mayWait)
        {
            int scheduled = command.GetAttackIndex();
            while (true)
            {
                AttackHandInfo planned = command.PlannedAttack;
                if (planned == null) return Step.Ready;
                ItemEntityWeapon weapon = planned.Weapon;
                // The start prefix checked the scheduled hand. Skipping an unavailable pistol can select
                // another hand in this same call, before the next animation or any reload has started.
                if (execute && command.GetAttackIndex() != scheduled && BlackTentaclesControl.LeavesOneHand(state.Actor))
                {
                    if (BlackTentaclesControl.NextStrike(command) != command.GetAttackIndex())
                    {
                        Skip(command, "held-hand", HandName(state, weapon), weapon);
                        continue;
                    }
                    // A later legal slot still has its own start time. Let OnTick retry it at that time.
                    if (command.IsActed) return Step.Postponed;
                }
                HandSlot hand = planned.Hand as HandSlot;
                ItemEntityWeapon recorded = hand == null ? null : hand.IsPrimaryHand ? state.Primary : state.Secondary;
                if (recorded != null && !ReferenceEquals(weapon, recorded))
                {
                    // The hand no longer holds the pistol this attack was planned for (a real equipment change): the
                    // attack is not made with whatever replaced it.
                    Skip(command, "hand-changed", hand.IsPrimaryHand ? "Primary" : "Secondary", weapon);
                    continue;
                }
                if (!ReferenceEquals(weapon, state.Primary) && !ReferenceEquals(weapon, state.Secondary)) return Step.Ready;
                if (hand != null && !hand.IsPrimaryHand && !state.OffHandAttackClaimed && state.FullAttack)
                {
                    // No off-hand attack was claimed (no two-weapon penalty applied): an off-hand slot is not made.
                    Skip(command, "off-hand-not-claimed", "Secondary", weapon);
                    continue;
                }
                ExactEquippedFirearmContext context;
                string reason;
                if (!ExactEquippedFirearmResolver.TryResolveItem(state.Actor.Descriptor, weapon, out context, out reason))
                {
                    Skip(command, "unresolved", hand == null ? "unknown" : hand.IsPrimaryHand ? "Primary" : "Secondary", weapon);
                    continue;
                }

                bool loaded = !context.Firearm.Repository.State.IsEmpty;
                bool blockedPaid = loaded ? !GunChemist.GunChemistRuntime.CanFirePlanned(command, weapon)
                    : !GunChemist.GunChemistRuntime.CanFireAfterReload(command);
                if (blockedPaid && state.LeftOriginal) state.BoundaryDecision = "paid-repeat-denied";
                if (!LegalTarget(command, state) || !FirearmUseEligibility.MayFire(state.Actor) ||
                    blockedPaid || loaded && GunChemist.CartridgeResolutionRuntime.HoldsDragonsBreath(weapon))
                {
                    Skip(command, blockedPaid ? "paid-repeat-denied" : "order-no-longer-legal", HandName(state, weapon), weapon);
                    continue;
                }
                var demand = loaded || !execute ? null : new AttackReload(command, weapon);
                bool held = HeldFor(state, command, weapon);
                ReloadTestMusketAvailability reload = loaded ? null : LegalFreeReload(state.Actor, weapon);
                DualFirearmContinuation decision = DualFirearmContinuationPolicy.Decide(
                    state.BrokeDuringCommand.Contains(weapon),
                    context.EffectiveCondition == FirearmCondition.Wrecked,
                    held,
                    loaded,
                    reload != null);

                if (decision == DualFirearmContinuation.Fire) return Step.Ready;
                if (decision == DualFirearmContinuation.ReloadThenFire)
                {
                    if (!execute) return Step.Ready;
                    if (mayWait && ReloadTestMusketRuntime.ProvokesHandling(reload) &&
                        FirearmHandlingProvocation.WouldProvoke(state.Actor))
                    {
                        // A holster already resolved for this pistol with the same hands is not provoked again: only the
                        // loading step provokes.
                        bool holster = ReloadTestMusketRuntime.NeedsHolster(reload) &&
                            !HolsterAlreadyResolved(command, state, weapon, reload.HandDecision, reload.OtherHandItem);
                        if (!holster && ReloadTestMusketRuntime.NeedsHolster(reload))
                            Log("dual.holster-already-resolved", "hand=" + context.Hand + ";reload=ordinary");
                        FirearmHandlingTicket ticket = holster
                            ? ReloadTestMusketRuntime.ProvokeHolster(state.Actor.Descriptor, reload)
                            : ReloadTestMusketRuntime.ProvokeReload(state.Actor.Descriptor, reload, true);
                        if (ticket.Reserved > 0 || holster)
                        {
                            state.Pending = new PendingHandling
                            {
                                Demand = demand, Weapon = weapon, Lightning = false, Ticket = ticket, Deadline = Now() + ReactionWaitSeconds,
                                LoadingProvoked = !holster, Performed = ReloadHandling.From(reload)
                            };
                            return Step.Postponed;
                        }
                        // No foe could react: commit now, without provoking again.
                        FirearmReloadResult quiet = ReloadTestMusketRuntime.Commit(state.Actor.Descriptor,
                            BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall, reload,
                            ReloadHandling.From(reload), demand);
                        if (quiet.Succeeded)
                        {
                            Reloaded(state);
                            if (!GunChemist.GunChemistRuntime.CanFirePlanned(command, weapon)) continue;
                            Log("dual.reload-before-attack", "hand=" + context.Hand + ";rounds=" + quiet.RoundsLoaded);
                            return Step.Ready;
                        }
                    }
                    FirearmReloadResult result = ReloadTestMusketRuntime.Execute(state.Actor.Descriptor,
                        BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall, reload, true, demand);
                    if (result.Succeeded)
                    {
                        Reloaded(state);
                        if (!GunChemist.GunChemistRuntime.CanFirePlanned(command, weapon)) continue;
                        Log("dual.reload-before-attack", "hand=" + context.Hand + ";rounds=" + result.RoundsLoaded +
                            ";handling=" + reload.HandDecision);
                        return Step.Ready;
                    }
                    Log("dual.reload-before-attack-failed", "hand=" + context.Hand + ";result=" + result);
                }

                if (!loaded && !held && context.EffectiveCondition != FirearmCondition.Wrecked &&
                    !state.BrokeDuringCommand.Contains(weapon) && FreeLightning(state.Actor, weapon, false) != null)
                {
                    // Lightning Reload: once per round (shared by both pistols), free here, its reload nonprovoking.
                    if (!execute) return Step.Ready;
                    var lightning = BlueprintBootstrap.GunslingerClass.LightningReload;
                    ReloadTestMusketAvailability lightningHands = ReloadTestMusketRuntime.EvaluateItem(state.Actor.Descriptor,
                        weapon, BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall);
                    // A holster already resolved for this pistol with the same hands is not provoked again.
                    bool holsterResolved = HolsterAlreadyResolved(command, state, weapon, lightningHands.HandDecision, lightningHands.OtherHandItem);
                    if (mayWait && lightningHands.HandDecision == ReloadHandDecision.FreeHolsterAndDraw &&
                        (holsterResolved || FirearmHandlingProvocation.WouldProvoke(state.Actor)))
                    {
                        FirearmHandlingTicket ticket = holsterResolved ? null : FirearmHandlingProvocation.Provoke(state.Actor,
                            FirearmHandlingAction.Holster, null);
                        if (holsterResolved)
                            Log("dual.holster-already-resolved", "hand=" + context.Hand + ";reload=lightning");
                        if (ticket != null && ticket.Reserved > 0)
                        {
                            Deeds.LightningReloadAvailability started = FreeLightning(state.Actor, weapon, false);
                            state.Pending = new PendingHandling
                            {
                                Demand = demand, Weapon = weapon, Lightning = true, Ticket = ticket, Deadline = Now() + ReactionWaitSeconds,
                                Performed = ReloadHandling.From(lightningHands),
                                LightningProfile = LightningProfileOf(started)
                            };
                            return Step.Postponed;
                        }
                        FirearmReloadResult quiet = Deeds.LightningReloadRuntime.ExecuteInline(state.Actor, weapon,
                            BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall,
                            lightning.UsedMarker, false, demand);
                        if (quiet.Succeeded)
                        {
                            Reloaded(state);
                            if (!GunChemist.GunChemistRuntime.CanFirePlanned(command, weapon)) continue;
                            Log("dual.lightning-reload-before-attack", "hand=" + context.Hand + ";rounds=" + quiet.RoundsLoaded);
                            return Step.Ready;
                        }
                    }
                    FirearmReloadResult result = Deeds.LightningReloadRuntime.ExecuteInline(state.Actor, weapon,
                        BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall,
                        lightning.UsedMarker, true, demand);
                    if (result.Succeeded)
                    {
                        Reloaded(state);
                        if (!GunChemist.GunChemistRuntime.CanFirePlanned(command, weapon)) continue;
                        Log("dual.lightning-reload-before-attack", "hand=" + context.Hand + ";rounds=" + result.RoundsLoaded);
                        return Step.Ready;
                    }
                }

                Skip(command, decision.ToString(), context.Hand.ToString(), weapon);
            }
        }

        private static void Skip(UnitAttack command, string reason, string hand, ItemEntityWeapon weapon)
        {
            State skipped;
            if (States.TryGetValue(command, out skipped))
            {
                ForgetResolvedHolster(skipped);
                int index = command.GetAttackIndex();
                if (skipped.Plan != null && index >= 0 && index < skipped.Plan.Kept.Count)
                {
                    skipped.Skipped.Add(skipped.Plan.Kept[index]);
                    skipped.Reasons.Add(reason);
                }
            }
            AttackIndexField.SetValue(command, (int)AttackIndexField.GetValue(command) + 1);
            Interlocked.Increment(ref _skipped);
            Log("dual.attack-skipped", FirearmAttackPreview.Detail(command, weapon) + ";hand=" + hand + ";reason=" + reason + ";item=" +
                (weapon == null ? "none" : weapon.Blueprint.name));
        }

        // ---- two-weapon penalty ----

        private static bool BeforeTwoWeaponPenalty(RuleCalculateAttackBonusWithoutTarget __0)
        {
            State state = _acting;
            if (state == null || __0 == null || state.TwoWeaponPenalty) return true;
            var attack = __0.Reason == null ? null : __0.Reason.Rule as RuleAttackWithWeapon;
            if (attack == null || !attack.IsFullAttack || !ReferenceEquals(attack.Initiator, state.Actor)) return true;
            Interlocked.Increment(ref _penaltiesWithheld);
            return false;
        }

        private static void Log(string eventName, string detail)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Info("firearms", eventName, detail);
        }

        private static void Failure(string eventName, Exception exception)
        {
            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Failure("firearms", eventName, "Dual-pistol attack handling failed.", exception);
        }
    }
}
