using System;
using Harmony12;
using Harmony12.ILCopying;
using System.Reflection.Emit;
using Kingmaker.UI.UnitSettings;
using Kingmaker.Utility;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Abilities;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Reloading;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Runtime.CompilerServices;

namespace KingmakerGunslinger.Firing
{
    // In 2.1.7b the self-target slot calls CreateCastCommand followed by
    // UnitCommands.Run without setting CreatedByPlayer. Mark only the exact
    // private reload command returned to this slot. Do not mutate the shared
    // ability or confer player authority on other callers of the factory.
    [HarmonyPatch(typeof(MechanicActionBarSlotAbility), nameof(MechanicActionBarSlotAbility.OnClick))]
    internal static class ManualReloadSlotPatch
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var create = AccessTools.Method(typeof(UnitUseAbility), "CreateCastCommand",
                new[] { typeof(AbilityData), typeof(TargetWrapper) });
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Call && Equals(instruction.operand, create))
                    instruction.operand = AccessTools.Method(typeof(ManualReloadSlotPatch), nameof(Create));
                yield return instruction;
            }
        }

        private static UnitCommand Create(AbilityData source, TargetWrapper target)
        {
            var command = UnitUseAbility.CreateCastCommand(source, target);
            var use = command as UnitUseAbility;
            var cast = EmptyFirearmAttackCommandPatch.Cast(use?.Spell);
            if (cast != null && !NativeFirearmAttackOrder.SimulatingInput && source.Caster?.Unit?.IsPlayerFaction == true &&
                ReferenceEquals(source.Caster.Unit, target.Unit) && ReferenceEquals(source.Blueprint, use.Spell.Blueprint))
                cast.FromSlot(use, source.Caster, use.Spell);
            return command;
        }
    }

    /// <summary>
    /// Rejects an empty firearm while UnitAttack.CreateAttackCommand is constructing
    /// the command, before a UnitAttack, animation, or attack rule exists.
    /// </summary>
    internal static class EmptyFirearmAttackCommandPatch
    {
        private static long _rejected;
        private static long _autoReloadReplacements;
        private static long _autoReloadResumedAttacks;
        private static long _autoReloadCanceledAttacks;
        private static long _sequenceInterruptionRejections;
        private static long _evaluatedAttacks;
        private static readonly object PendingGate = new object();
        private static readonly ConditionalWeakTable<UnitUseAbility, PendingAttack> Pending =
            new ConditionalWeakTable<UnitUseAbility, PendingAttack>();
        internal static long Rejected { get { return Interlocked.Read(ref _rejected); } }
        internal static long AutoReloadReplacements
        { get { return Interlocked.Read(ref _autoReloadReplacements); } }
        internal static long AutoReloadResumedAttacks
        { get { return Interlocked.Read(ref _autoReloadResumedAttacks); } }
        internal static long AutoReloadCanceledAttacks
        { get { return Interlocked.Read(ref _autoReloadCanceledAttacks); } }
        internal static long SequenceInterruptionRejections
        { get { return Interlocked.Read(ref _sequenceInterruptionRejections); } }
        internal static long EvaluatedAttacks
        { get { return Interlocked.Read(ref _evaluatedAttacks); } }

        internal static void Install(HarmonyInstance harmony)
        {
            if (harmony == null) throw new ArgumentNullException("harmony");
            MethodInfo prefix = typeof(EmptyFirearmAttackCommandPatch).GetMethod(
                "Prefix", BindingFlags.NonPublic | BindingFlags.Static);
            MethodInfo create = typeof(UnitAttack).GetMethod("CreateAttackCommand",
                BindingFlags.Public | BindingFlags.Static, null,
                new[] { typeof(UnitEntityData), typeof(UnitEntityData) }, null);
            MethodInfo ended = typeof(UnitUseAbility).GetMethod("OnEnded",
                BindingFlags.NonPublic | BindingFlags.Instance, null,
                new[] { typeof(bool) }, null);
            MethodInfo endedPostfix = typeof(EmptyFirearmAttackCommandPatch).GetMethod(
                "ReloadEndedPostfix", BindingFlags.NonPublic | BindingFlags.Static);
            if (create == null || prefix == null || ended == null || endedPostfix == null)
                throw new MissingMethodException(
                    "Exact attack construction or reload completion contract was unavailable.");
            harmony.Patch(create, new HarmonyMethod(prefix), null, null);
            harmony.Patch(ended, null, new HarmonyMethod(endedPostfix), null);
            NativeFirearmAttackOrderPatch.Install(harmony);
            RangedSpellstrikeReload.Install(harmony);
            Kingmaker.PubSubSystem.EventBus.Subscribe(WeaponChanges);
        }

        private static readonly WeaponChangeWatcher WeaponChanges = new WeaponChangeWatcher();

        /// <summary>
        /// The reload of a player's order belongs to the firearm that was held at the click. Until it starts, putting that firearm
        /// away withdraws the order for good; holding it again must not bring the attack back. It does not matter whether the
        /// character already had to wait at the click: the cost of drawing may appear only just after it.
        /// </summary>
        private sealed class WeaponChangeWatcher : Kingmaker.PubSubSystem.IUnitEquipmentHandler,
            Kingmaker.PubSubSystem.IUnitActiveEquipmentSetHandler
        {
            public void HandleEquipmentSlotUpdated(Kingmaker.Items.Slots.ItemSlot slot, Kingmaker.Items.ItemEntity previousItem)
            {
                if (slot is Kingmaker.Items.Slots.HandSlot) WithdrawWaitingReload(slot.Owner);
            }

            public void HandleUnitChangeActiveEquipmentSet(UnitDescriptor unit) { WithdrawWaitingReload(unit); }
        }

        private static void WithdrawWaitingReload(UnitDescriptor unit)
        {
            UnitEntityData actor = unit?.Unit;
            if (actor?.Commands == null || unit.Body == null || NativeFirearmAttackOrder.SimulatingInput ||
                TurnBased.Controllers.CombatController.IsInTurnBasedCombat()) return;
            var commands = new List<UnitCommand>(actor.Commands.Raw);
            commands.AddRange(actor.Commands.Queue);
            foreach (UnitCommand command in commands)
            {
                var reload = command as UnitUseAbility;
                if (reload == null || reload.IsStarted || reload.IsFinished) continue;
                PendingAttack pending;
                lock (PendingGate)
                    if (!Pending.TryGetValue(reload, out pending) || !pending.PlayerOrder) continue;
                if (ReferenceEquals(unit.Body.PrimaryHand.MaybeItem, pending.FirearmWeapon) ||
                    ReferenceEquals(unit.Body.SecondaryHand.MaybeItem, pending.FirearmWeapon)) continue;
                NativeFirearmAttackOrder.Withdraw(reload);
            }
        }

        private static bool Prefix(UnitEntityData __0, UnitEntityData __1,
            ref UnitCommand __result)
        {
            UnitEntityData executor = __0;
            if (executor == null || executor.Descriptor == null) return true;
            Interlocked.Increment(ref _evaluatedAttacks);
            ExactEquippedFirearmContext firearm;
            string reason;
            string useReason;
            // Without a firearm in either hand no rule below applies, and the native order stands.
            if (FirearmUseEligibility.HeldFirearm(executor) == null) return true;
            if (FirearmUseEligibility.DeniesFiring(executor, out useReason))
            {
                if (FirearmUseEligibility.RefusesOrder(executor, out useReason, out bool roundLimit))
                    return Reject(executor, __1, EmptyFirearmCommandDisposition.RejectNoClassGrit,
                        useReason, ref __result, roundLimit);
                // The order has an attack that is not a shot (a sword in the other hand): it is built natively and each
                // firearm shot is withheld from its attack list (FirearmUseEligibility). No reload is queued for it.
                return true;
            }
            if (ExactEquippedFirearmResolver.IsDualEarlyPistols(executor.Descriptor))
            {
                // Two pistols: each scheduled attack is decided for its own pistol when the command builds its list
                // (DualFirearmAttackRuntime). The order is refused here only when neither pistol can fire.
                string dualReason;
                if (DualFirearmAttackRuntime.MayConstructAttack(executor, out dualReason)) return true;
                return Reject(executor, __1, EmptyFirearmCommandDisposition.RejectUnloaded,
                    dualReason, ref __result);
            }
            if (!ExactEquippedFirearmResolver.TryResolve(
                executor.Descriptor, out firearm, out reason))
            {
                if (reason != null && reason.IndexOf("ambiguous",
                    StringComparison.OrdinalIgnoreCase) >= 0)
                    return Reject(executor, __1,
                        EmptyFirearmCommandDisposition.RejectAmbiguous,
                        "Firearm attack rejected: equipped firearms are ambiguous.",
                        ref __result);
                return true;
            }
            bool freshPlayerOrder = NativeFirearmAttackOrder.ClaimConstruction(executor, __1, firearm.Weapon);
            var disposition = SingleDecision(executor, firearm, freshPlayerOrder,
                continuation: BrokenSequenceSuppressionRuntime.Orders.ClaimContinuation(executor, firearm.Weapon, __1));
            if (disposition == EmptyFirearmCommandDisposition.Allow) return true;
            if (disposition == EmptyFirearmCommandDisposition.UseOther)
            {
                var alternative = new UnitAttack(__1);
                Alternatives.Add(alternative, firearm.Weapon);
                __result = alternative;
                return false;
            }
            if (disposition == EmptyFirearmCommandDisposition.RejectInterrupted)
                return Reject(executor, __1, disposition, firearm.Firearm.ItemDisplayName +
                    " broke during its attack sequence. Issue a new attack order to fire it again.", ref __result);
            string message = disposition == EmptyFirearmCommandDisposition.QueueReload
                ? firearm.Firearm.ItemDisplayName + " is unloaded; auto-reload will run."
                : disposition == EmptyFirearmCommandDisposition.RejectWrecked
                ? firearm.Firearm.ItemDisplayName + " is Wrecked."
                : firearm.Firearm.ItemDisplayName + " is unloaded.";
            return Reject(executor, __1, disposition, message, ref __result, freshPlayerOrder: freshPlayerOrder);
        }

        // This query is also safe before the brain has chosen its action. Do not claim an
        // order, queue a reload or count a refusal until actual command construction.
        private static readonly ConditionalWeakTable<UnitAttack, Kingmaker.Items.ItemEntityWeapon> Alternatives =
            new ConditionalWeakTable<UnitAttack, Kingmaker.Items.ItemEntityWeapon>();

        internal static bool Alternative(UnitCommand command)
        {
            Kingmaker.Items.ItemEntityWeapon ignored;
            return command is UnitAttack && Alternatives.TryGetValue((UnitAttack)command, out ignored);
        }

        internal static EmptyFirearmCommandDisposition SingleDecision(UnitEntityData executor,
            ExactEquippedFirearmContext firearm, bool freshPlayerOrder, Func<bool> other = null, bool continuation = false)
        {
            var orders = BrokenSequenceSuppressionRuntime.Orders;
            var item = firearm.Weapon;
            string denied;
            bool restricted = FirearmUseEligibility.WithholdsShotsFrom(executor, item, out denied, out _);
            bool interrupted = orders.IsSuppressed(executor, item) || orders.RequiresOrder(executor, item);
            bool autoReload = IsReloadAutoUse(executor);
            bool reloadLegal = autoReload && firearm.Firearm.Repository.State.IsEmpty &&
                OpeningReload(executor, freshPlayerOrder) != null;
            var supply = firearm.EffectiveCondition == Firearms.FirearmCondition.Wrecked
                ? EmptyFirearmCommandDisposition.RejectWrecked
                : EmptyFirearmAttackPolicy.Evaluate(true, false,
                    firearm.Firearm.Repository.State, autoReload, reloadLegal);
            return AutomaticAttackPolicy.Resolve(supply, interrupted, freshPlayerOrder, restricted, other ?? (() =>
                (executor.Body.PrimaryHand.MaybeItem != null && executor.Body.SecondaryHand.MaybeItem != null ||
                executor.Body.AdditionalLimbs != null && executor.Body.AdditionalLimbs.Count != 0) &&
                FirearmUseEligibility.OtherAttackSlot(executor) != null), continuation);
        }

        /// <summary>
        /// The reload that opens an attack on an empty firearm. In real time a move action that is still running down, as
        /// after drawing the weapon, does not lose a player's order: the reload is queued and waits for it, as the game's
        /// own commands do. Ammunition, weapon, target and auto-use are judged again when it starts. In turns the game itself
        /// says whether an action is left for the reload, and automatic attacks are decided as before.
        /// </summary>
        private static AbilityData OpeningReload(UnitEntityData executor, bool freshPlayerOrder)
        {
            AbilityData ready = executor.GetAvailableAutoUseAbility();
            if (ready != null || !freshPlayerOrder || !IsReloadAutoUse(executor) ||
                TurnBased.Controllers.CombatController.IsInTurnBasedCombat()) return ready;
            var attack = executor.Commands.Attack;
            if (attack != null && attack.IsRunning) return null;
            AutomaticReloadScope.Enter();
            try
            {
                AbilityData reload = executor.AutoUseAbility;
                return reload.ActionType == UnitCommand.CommandType.Move &&
                    executor.CombatState.HasCooldownForCommand(UnitCommand.CommandType.Move) &&
                    reload.IsAvailable ? reload : null;
            }
            finally { AutomaticReloadScope.Exit(); }
        }

        private static bool IsReloadAutoUse(UnitEntityData executor)
        {
            if (executor == null || executor.AutoUseAbility == null ||
                BlueprintBootstrap.ReloadTestMusketAbility == null) return false;
            return ReferenceEquals(BlueprintBootstrap.ReloadTestMusketAbility,
                executor.AutoUseAbility.Blueprint);
        }

        private static bool Reject(UnitEntityData executor, UnitEntityData target,
            EmptyFirearmCommandDisposition disposition, string message,
            ref UnitCommand result, bool roundLimit = false, bool freshPlayerOrder = false)
        {
            Interlocked.Increment(ref _rejected);
            if (disposition == EmptyFirearmCommandDisposition.QueueReload)
                Interlocked.Increment(ref _autoReloadReplacements);
            if (disposition == EmptyFirearmCommandDisposition.RejectInterrupted)
                Interlocked.Increment(ref _sequenceInterruptionRejections);
            ModContext context;
            // The class-grit refusal writes its own line (bounded per character and route); the other dispositions log here.
            if (disposition == EmptyFirearmCommandDisposition.RejectNoClassGrit)
                FirearmUseEligibility.Refused(executor, "attack-construction", message,
                    NativeFirearmAttackOrder.SimulatingInput, roundLimit);
            else if (ModContext.TryGet(out context))
                context.Logger.Info("firearms", "attack.command-rejected",
                    message + " disposition=" + disposition);
            result = null;
            if (disposition == EmptyFirearmCommandDisposition.QueueReload &&
                executor != null)
            {
                var reload = OpeningReload(executor, freshPlayerOrder);
                if (reload != null)
                {
                    var command = new UnitUseAbility(reload,
                        new Kingmaker.Utility.TargetWrapper(executor));
                    Kingmaker.Items.ItemEntityWeapon capturedWeapon =
                        ResolveExactWeapon(executor);
                    CaptureReload(command, executor, target, capturedWeapon, freshPlayerOrder);
                    result = command;
                }
            }
            return false;
        }

        internal static void CaptureReload(UnitUseAbility command, UnitEntityData executor,
            UnitEntityData target, Kingmaker.Items.ItemEntityWeapon weapon, bool playerOrder = false)
        {
            if (command == null || weapon == null || target == null) return;
            NativeFirearmAttackOrder.CaptureReloadBinding(command, executor, weapon);
            lock (PendingGate)
            {
                Pending.Remove(command);
                Pending.Add(command, new PendingAttack(executor, target, weapon,
                    GunChemist.AlchemicalCartridgeRuntime.SelectedSupply(executor.Descriptor),
                    BrokenSequenceSuppressionRuntime.GetDegradationEpoch(executor, weapon)) { PlayerOrder = playerOrder });
            }
        }

        // Recheck automatic selection before action pricing and again before delivery.
        // A manual reload may share the same bar slot. Only an opening has a pending enemy.
        internal static bool WithdrawnOpening(UnitUseAbility command)
        {
            if (command == null) return false;
            PendingAttack pending;
            lock (PendingGate) Pending.TryGetValue(command, out pending);
            if (pending != null)
                return GunChemist.ReloadCast.OpeningWithdrawn(pending.Executor, command.Executor,
                    IsReloadAutoUse(command.Executor), pending.Target?.Descriptor?.State.IsDead != false);
            if (command.Spell == null || !ReferenceEquals(command.Spell.Blueprint,
                BlueprintBootstrap.ReloadTestMusketAbility) || NativeFirearmAttackOrder.SimulatingInput) return false;
            var cast = Cast(command.Spell);
            var binding = NativeFirearmAttackOrder.Get(command);
            return cast != null && ReferenceEquals(cast.Command, command) &&
                (binding == null || (!binding.Preview && !binding.Proposal)) &&
                AutoUseStatus(command, cast, binding) == GunChemist.ReloadOccasion.Cancelled;
        }

        private static GunChemist.ReloadOccasion AutoUseStatus(UnitUseAbility command, GunChemist.ReloadCast cast,
            NativeFirearmAttackOrder.Binding binding)
        {
            var actor = command.Executor;
            if (actor == null || !ReferenceEquals(command.Spell.Blueprint, BlueprintBootstrap.ReloadTestMusketAbility))
                return GunChemist.ReloadOccasion.Background;
            return cast.AutoUseStatus(IsReloadAutoUse(actor), actor.IsPlayerFaction, binding != null, command.AiAction != null);
        }

        internal static bool? PrecedesAttack(UnitUseAbility command, UnitEntityData actor,
            Kingmaker.Items.ItemEntityWeapon item)
        {
            PendingAttack pending;
            lock (PendingGate)
                if (!Pending.TryGetValue(command, out pending)) return null;
            return OpeningCurrent(command, pending, actor, item);
        }

        private static bool OpeningCurrent(UnitUseAbility command, PendingAttack pending, UnitEntityData actor,
            Kingmaker.Items.ItemEntityWeapon item)
        {
            var binding = NativeFirearmAttackOrder.Get(command);
            return ReferenceEquals(pending.Executor, actor) && ReferenceEquals(pending.FirearmWeapon, item) &&
                pending.Target != null && pending.Target.IsInGame && !pending.Target.Descriptor.State.IsDead &&
                actor.CanAttack(pending.Target) && actor.Descriptor.State.CanAct && IsReloadAutoUse(actor) &&
                GunChemist.AlchemicalCartridgeRuntime.SelectedSupply(actor.Descriptor) == pending.Supply &&
                NativeFirearmAttackOrder.MayResume(binding) &&
                (binding.Order == null || (ReferenceEquals(binding.Order.Owner, command) &&
                    ReferenceEquals(binding.Order.CommandContainer, actor.Commands) &&
                    ReferenceEquals(binding.Order.Target, pending.Target))) &&
                BrokenSequenceInterruptionPolicy.MayResumeCapturedAttack(pending.DegradationEpoch,
                    BrokenSequenceSuppressionRuntime.GetDegradationEpoch(actor, item));
        }

        internal static void TransferPendingReload(UnitUseAbility proposed, UnitUseAbility survivor)
        {
            if (proposed == null || survivor == null || ReferenceEquals(proposed, survivor)) return;
            // Called only after native merging retained this command and the
            // new explicit order was accepted. Move its immutable target/item
            // capture; never rewrite an already-scheduled old callback.
            lock (PendingGate)
            {
                PendingAttack pending;
                if (!Pending.TryGetValue(proposed, out pending)) return;
                Pending.Remove(proposed);
                Pending.Remove(survivor);
                Pending.Add(survivor, pending);
            }
        }

        private static Kingmaker.Items.ItemEntityWeapon ResolveExactWeapon(
            UnitEntityData executor)
        {
            ExactEquippedFirearmContext resolved;
            string reason;
            return executor != null && executor.Descriptor != null &&
                ExactEquippedFirearmResolver.TryResolve(executor.Descriptor,
                    out resolved, out reason) ? resolved.Weapon : null;
        }

        private static readonly ConditionalWeakTable<AbilityData, GunChemist.ReloadCast> Casts =
            new ConditionalWeakTable<AbilityData, GunChemist.ReloadCast>();

        // DualPistolCommandAbilityPatch clones slot data before pricing. Keep the
        // receipt attached to that copy through command retirement and cleanup.
        internal static void Register(UnitUseAbility command, object item)
        {
            var spell = command.Spell;
            if (spell != null && spell.Caster != null)
                Casts.Add(spell, new GunChemist.ReloadCast(command, spell.Caster, item, spell,
                    AutomaticReloadScope.Active && ReferenceEquals(spell.Blueprint, BlueprintBootstrap.ReloadTestMusketAbility)));
        }

        internal static GunChemist.ReloadCast Cast(AbilityData spell)
        {
            GunChemist.ReloadCast cast;
            return spell != null && Casts.TryGetValue(spell, out cast) ? cast : null;
        }

        internal static GunChemist.ReloadOccasion Purpose(AbilityExecutionContext context,
            UnitDescriptor actor, Kingmaker.Items.ItemEntityWeapon weapon, AbilityData spell)
        {
            return ResolveDelivery(context, actor, weapon, spell, true);
        }

        internal static bool MayDeliver(AbilityExecutionContext context, Kingmaker.Items.ItemEntityWeapon weapon)
        {
            return ResolveDelivery(context, context?.Caster?.Descriptor, weapon, context?.Ability, false) !=
                GunChemist.ReloadOccasion.Cancelled;
        }

        private static GunChemist.ReloadOccasion ResolveDelivery(AbilityExecutionContext context,
            UnitDescriptor actor, Kingmaker.Items.ItemEntityWeapon weapon, AbilityData spell, bool commit)
        {
            if (context == null || actor == null || actor.Unit == null || weapon == null || spell == null ||
                !ReferenceEquals(context.Ability, spell) || !ReferenceEquals(context.Caster, actor.Unit) ||
                !ReferenceEquals(spell.Caster, actor) || actor.State.IsDead || !actor.State.CanAct ||
                NativeFirearmAttackOrder.SimulatingInput)
                return GunChemist.ReloadOccasion.Cancelled;
            var cast = Cast(spell);
            if (cast == null) return GunChemist.ReloadOccasion.Background;
            var command = (UnitUseAbility)cast.Command;
            var binding = NativeFirearmAttackOrder.Get(command);
            if (!ReferenceEquals(command.Executor, actor.Unit) || !ReferenceEquals(command.Spell, spell) ||
                command.IsFinished && command.Result != UnitCommand.ResultType.Success ||
                binding != null && (binding.Preview || binding.Proposal))
                return GunChemist.ReloadOccasion.Cancelled;
            bool? opening = PrecedesAttack(command, actor.Unit, weapon);
            // A player can enable Reload Firearm once and let the brain prepare later rounds.
            // A dual auto-use cast can have a quote but no single-item order binding.
            var autoUse = AutoUseStatus(command, cast, binding);
            if (autoUse == GunChemist.ReloadOccasion.Cancelled) return GunChemist.ReloadOccasion.Cancelled;
            if (binding != null && !opening.HasValue && !GunChemist.ReloadCast.BackgroundAllowed(
                binding.Order != null, IsReloadAutoUse(actor.Unit),
                ReferenceEquals(binding.Actor, actor.Unit) && ReferenceEquals(binding.Weapon, weapon),
                NativeFirearmAttackOrder.MayResume(binding)))
                return GunChemist.ReloadOccasion.Cancelled;
            if (!commit)
                return cast.CanDeliver(command, command.ExecutionProcess?.Context, context, actor, weapon, spell, opening)
                    ? GunChemist.ReloadOccasion.Background : GunChemist.ReloadOccasion.Cancelled;
            return cast.Claim(command, command.ExecutionProcess?.Context, context, actor, weapon, spell,
                command.CreatedByPlayer && binding == null, opening, autoUse == GunChemist.ReloadOccasion.AutoUse);
        }

        internal static void DeliveryEnded(AbilityExecutionContext context, object item, bool committed)
        {
            var cast = Cast(context?.Ability);
            if (cast == null) return;
            var command = (UnitUseAbility)cast.Command;
            if (!cast.Matches(command, command.ExecutionProcess?.Context, context,
                context.Caster?.Descriptor, context.Ability)) return;
            Signal(command, cast.Delivered(context, item, committed));
        }

        private static void ReloadEndedPostfix(UnitUseAbility __instance)
        {
            var cast = Cast(__instance.Spell);
            if (cast == null || !ReferenceEquals(cast.Command, __instance)) return;
            Signal(__instance, cast.End(__instance.ExecutionProcess?.Context,
                __instance.Result == UnitCommand.ResultType.Success));
        }

        private static void Signal(UnitUseAbility command, GunChemist.ReloadSignal signal)
        {
            if (signal == GunChemist.ReloadSignal.Cancel || signal == GunChemist.ReloadSignal.Resume)
                CompletePending(command, signal == GunChemist.ReloadSignal.Cancel, true, false);
        }

        internal static UnitCommand CompletePendingForRuntimeTest(UnitUseAbility command,
            bool interrupted)
        {
            return CompletePending(command, interrupted, false, true);
        }

        private static UnitCommand CompletePending(UnitUseAbility command, bool interrupted,
            bool schedule, bool runtimeObservedSuccess)
        {
            PendingAttack pending;
            lock (PendingGate)
            {
                if (command == null || !Pending.TryGetValue(command, out pending))
                    return null;
                Pending.Remove(command);
                pending.Binding = NativeFirearmAttackOrder.Get(command);
                pending.Reload = command;
            }
            if (interrupted || (!runtimeObservedSuccess &&
                command.Result != UnitCommand.ResultType.Success))
            {
                NativeFirearmAttackOrder.Interrupted(command);
                Interlocked.Increment(ref _autoReloadCanceledAttacks);
                return null;
            }
            if (Kingmaker.Game.Instance == null)
            {
                Interlocked.Increment(ref _autoReloadCanceledAttacks);
                return null;
            }
            if (schedule)
            {
                Kingmaker.Game.Instance.ScheduleAction(() => ResumeAttack(pending));
                return null;
            }
            return ResumeAttack(pending);
        }

        // A reload can finish before the prior shot's marker falls. Wake
        // once on that exact marker, then go through the same ownership and
        // target checks. Nothing polls the command queue or renews a layer.
        private static readonly ConditionalWeakTable<Kingmaker.UnitLogic.Buffs.Buff, PendingAttack> Waiting =
            new ConditionalWeakTable<Kingmaker.UnitLogic.Buffs.Buff, PendingAttack>();

        internal static void AllowanceRestored(Kingmaker.UnitLogic.Buffs.Buff marker)
        {
            PendingAttack pending;
            if (marker == null || !Waiting.TryGetValue(marker, out pending)) return;
            Waiting.Remove(marker);
            if (TurnBased.Controllers.CombatController.IsInTurnBasedCombat())
            {
                // Turn start removes this same marker. Never use that event
                // as authority to carry a real-time attack into a new turn.
                NativeFirearmAttackOrder.Interrupted(pending.Reload);
                return;
            }
            Kingmaker.Game.Instance?.ScheduleAction(() => ResumeAttack(pending));
        }

        /// <summary>
        /// A Ranged Spellstrike cast took over this reload. Its delivery still belongs to the order that opened it, so only
        /// the attack that would have followed is given up. A later attack order brings its own capture.
        /// </summary>
        internal static void SupersedePendingAttack(UnitUseAbility reload)
        {
            PendingAttack pending;
            lock (PendingGate)
                if (reload != null && Pending.TryGetValue(reload, out pending)) pending.Superseded = true;
        }

        private static UnitCommand ResumeAttack(PendingAttack pending)
        {
            if (pending != null && pending.Superseded)
            {
                NativeFirearmAttackOrder.Invalidate(pending.Binding);
                Interlocked.Increment(ref _autoReloadCanceledAttacks);
                return null;
            }
            UnitEntityData executor = pending == null ? null : pending.Executor;
            UnitEntityData target = pending == null ? null : pending.Target;
            ExactEquippedFirearmContext resolved;
            string reason;
            if (pending != null && (!NativeFirearmAttackOrder.MayResume(pending.Binding) ||
                pending.Binding.Order != null && (executor == null ||
                    !ReferenceEquals(pending.Binding.Order.Owner, pending.Reload) ||
                    !ReferenceEquals(pending.Binding.Order.CommandContainer, executor.Commands) ||
                    !ReferenceEquals(pending.Binding.Order.Target, target))))
            {
                // A newer command may already continue this same accepted
                // order. Discard this callback without revoking its successor.
                Interlocked.Increment(ref _autoReloadCanceledAttacks);
                return null;
            }
            if (executor == null || executor.Descriptor == null || target == null ||
                target.Descriptor == null || target.Descriptor.State.IsDead ||
                !executor.CanAttack(target) || !executor.Descriptor.State.CanAct ||
                !IsReloadAutoUse(executor) ||
                !ExactEquippedFirearmResolver.TryResolve(executor.Descriptor,
                    out resolved, out reason) ||
                !ReferenceEquals(resolved.Weapon, pending.FirearmWeapon) ||
                GunChemist.AlchemicalCartridgeRuntime.SelectedSupply(executor.Descriptor) != pending.Supply ||
                resolved.Firearm.Repository.State.IsEmpty ||
                resolved.EffectiveCondition == Firearms.FirearmCondition.Wrecked ||
                !BrokenSequenceInterruptionPolicy.MayResumeCapturedAttack(
                    pending.DegradationEpoch,
                    BrokenSequenceSuppressionRuntime.GetDegradationEpoch(
                        executor, resolved.Weapon)) ||
                !TurnBasedAllowsAttackQueue(executor) ||
                pending.Held != null && (TurnBased.Controllers.CombatController.IsInTurnBasedCombat() ||
                    !executor.IsInGame || !target.IsInGame ||
                    !ReferenceEquals(pending.Slot, resolved.Weapon.HoldingSlot) ||
                    !pending.Held.Equals(GunChemist.GunChemistRuntime.PreviewLayer(resolved.Weapon)) ||
                    GunChemist.GunChemistRuntime.UsedAllowance(executor) ||
                    !FirearmUseEligibility.MayFire(executor)))
            {
                // A defeated target completes a Normal firearm's order; any
                // other failure, or a Broken firearm, cancels it as before.
                var binding = pending == null ? null : pending.Binding;
                if (!NativeFirearmAttackOrder.CompleteDefeated(binding))
                    NativeFirearmAttackOrder.Invalidate(binding);
                Interlocked.Increment(ref _autoReloadCanceledAttacks);
                return null;
            }
            var marker = GunChemist.GunChemistRuntime.ShotMarker(executor);
            if (marker != null && GunChemist.GunChemistRuntime.PreviewLayer(resolved.Weapon) is GunChemist.OrdnanceInfusionRecord paid)
            {
                // No accepted player order means there is no owner to
                // revoke on Stop. Leave the paid round for the brain's next
                // independent decision instead of retaining its old target.
                if (!BrokenSequenceSuppressionRuntime.Orders.MayWaitForAllowance(
                    pending.Binding.Order, pending.Reload, executor.Commands,
                    TurnBased.Controllers.CombatController.IsInTurnBasedCombat()))
                {
                    NativeFirearmAttackOrder.Interrupted(pending.Reload);
                    Interlocked.Increment(ref _autoReloadCanceledAttacks);
                    return null;
                }
                pending.Held = paid;
                pending.Slot = resolved.Weapon.HoldingSlot;
                Waiting.Remove(marker);
                Waiting.Add(marker, pending);
                return null;
            }
            var accepted = pending.Binding;
            UnitCommand attack = accepted.Order == null
                ? UnitAttack.CreateAttackCommand(executor, target)
                : BrokenSequenceSuppressionRuntime.Orders.Continue(accepted.Order, executor,
                    resolved.Weapon, target, pending.DegradationEpoch, accepted.Submission,
                    pending.Reload, executor.Commands, () => UnitAttack.CreateAttackCommand(executor, target));
            if (attack == null)
            {
                Interlocked.Increment(ref _autoReloadCanceledAttacks);
                return null;
            }
            executor.Commands.AddToQueue(attack);
            Interlocked.Increment(ref _autoReloadResumedAttacks);
            return attack;
        }

        private static bool TurnBasedAllowsAttackQueue(UnitEntityData executor)
        {
            TurnBased.Controllers.CombatController controller = Kingmaker.Game.Instance == null
                ? null : Kingmaker.Game.Instance.TurnBasedCombatController;
            bool turnBased = controller != null &&
                TurnBased.Controllers.CombatController.IsInTurnBasedCombat();
            var turn = controller == null ? null : controller.CurrentTurn;
            // CanUse includes UI hover predictions, not just spent actions.
            // Submit this continuation once to the native queue. Its actual
            // cooldown gate controls execution; native turn-end interruption
            // revokes ownership instead of creating a cross-turn retry.
            return TurnBasedAllowsAttackQueue(turnBased,
                turn != null && ReferenceEquals(turn.Unit, executor) && executor.HasStandardAction());
        }

        internal static bool TurnBasedAllowsAttackQueue(bool isTurnBased,
            bool isActorTurn)
        {
            return !isTurnBased || isActorTurn;
        }

        private sealed class PendingAttack
        {
            internal bool Superseded;
            /// <summary>The reload opens an attack that the player has just ordered, not one of the game's own automatic attacks.</summary>
            internal bool PlayerOrder;

            internal PendingAttack(UnitEntityData executor, UnitEntityData target,
                Kingmaker.Items.ItemEntityWeapon firearmWeapon, GunChemist.SelectedCartridgeSupply supply,
                int degradationEpoch)
            {
                Executor = executor;
                Target = target;
                FirearmWeapon = firearmWeapon;
                Supply = supply;
                DegradationEpoch = degradationEpoch;
            }

            internal UnitEntityData Executor { get; private set; }
            internal UnitEntityData Target { get; private set; }
            internal Kingmaker.Items.ItemEntityWeapon FirearmWeapon { get; private set; }
            internal GunChemist.SelectedCartridgeSupply Supply { get; private set; }
            internal int DegradationEpoch { get; private set; }
            internal NativeFirearmAttackOrder.Binding Binding;
            internal UnitUseAbility Reload;
            internal GunChemist.OrdnanceInfusionRecord Held;
            internal object Slot;
        }
    }
}
