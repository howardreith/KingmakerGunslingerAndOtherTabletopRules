using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameModes;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Development;
using TurnBased.Controllers;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    /// <summary>
    /// Kingmaker Mounted Combat owns the shared turn. Its partner is prepared but never
    /// CurrentTurn. Extend just its command checks for a single native paid self-cast. In particular,
    /// don't change its general command ownership test, which also controls movement cancellation.
    /// While a field holds the rider, the mount under that rider cannot travel either.
    /// </summary>
    internal static class MountedEscape
    {
        private const BindingFlags Instance = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        private const BindingFlags Static = BindingFlags.NonPublic | BindingFlags.Static;
        private const string Integration = "KingmakerMountedCombat.Integration.";
        private static MethodInfo s_owner, s_combat, s_exact, s_address, s_run;
        private static PropertyInfo s_state, s_mount, s_rider, s_generation, s_participant, s_sequence, s_partner;
        private static MethodInfo s_mayMove, s_paired, s_current;
        private static PropertyInfo s_pairOwner;
        private static FieldInfo s_controller, s_relationship;
        private static ConstructorInfo s_facts;
        // What Mounted Combat calls its own cancellation of an ordered attack after a ground click. The same method also serves
        // Stop, Hold and the use of an item, which stay as they are. In a release with other words a refused click ends the
        // attack again, as it does without this mod; nothing else depends on them.
        private const string MoveRequest = "native move request replaced stock attack intent";
        internal static bool Installed { get; private set; }

        private static HarmonyMethod Hook(string name)
        {
            return new HarmonyMethod(typeof(MountedEscape).GetMethod(name, Static));
        }

        internal static void Install(ModContext context)
        {
            try
            {
                var assembly = AppDomain.CurrentDomain.GetAssemblies().SingleOrDefault(a => a.GetName().Name == "KingmakerMountedCombat");
                if (assembly == null) return;
                var target = Bind(assembly);
                context.Harmony.Patch(target[0], Hook("KeepRefusedOrder"));
                context.Harmony.Patch(target[1], Hook("KeepRefusedAttack"));
                context.Harmony.Patch(target[2], null, Hook("RiderHoldsMount"));
                context.Harmony.Patch(target[3], null, Hook("ActorPostfix"));
                context.Harmony.Patch(target[4], null, Hook("PreparingPostfix"));
                context.Harmony.Patch(target[5], null, null, Hook("BeforeDispatch"));
                context.Harmony.Patch(target[6], null, null, Hook("KeepGroundOrder"));
                Installed = true;
                context.Logger.Info("black-tentacles", "mounted.ready", "Kingmaker Mounted Combat " +
                    (UnityModManagerNet.UnityModManager.FindMod("KingmakerMountedCombat")?.Info.Version ?? "?") + " (" + assembly.ManifestModule.ModuleVersionId + ")");
            }
            catch (Exception ex)
            {
                context.Logger.Failure("black-tentacles", "mounted.unavailable", "Automatic mount escape is unavailable.", ex);
            }
        }

        /// <summary>
        /// Everything this file asks of Mounted Combat, resolved together before the first patch. Nothing is patched here. This is
        /// the only test of a release, on purpose: an update that keeps these members keeps working without an update of this mod.
        /// </summary>
        /// <returns>The methods to patch, in the order used by Install.</returns>
        private static MethodInfo[] Bind(Assembly assembly)
        {
            Type bridge = assembly.GetType(Integration + "MountedPatchController+PatchBridge", true);
            Type pair = assembly.GetType(Integration + "MountedPairTurnParticipant", true);
            Type unit = typeof(UnitEntityData), command = typeof(UnitCommand);
            s_owner = ProviderMembers.Method(bridge, "Owner", null, unit);
            s_combat = ProviderMembers.Method(bridge, "CombatFor", null, unit);
            Type service = s_owner.ReturnType;
            Type combat = s_combat.ReturnType;
            s_exact = ProviderMembers.Method(service, "IsExactActivePairUnit", typeof(bool), unit);
            s_address = ProviderMembers.Method(pair, "CanAddressActor", typeof(bool), unit, typeof(TurnController));
            s_state = ProviderMembers.Property(service, "State", typeof(Enum));
            if (!Enum.IsDefined(s_state.PropertyType, "Mounted")) throw new MissingFieldException(s_state.PropertyType.FullName, "Mounted");
            s_mount = ProviderMembers.Property(service, "Mount", unit);
            s_rider = ProviderMembers.Property(service, "Rider", unit);
            s_generation = ProviderMembers.Property(service, "MountedPairGeneration", typeof(long));
            s_participant = ProviderMembers.Property(combat, "TurnParticipant", pair);
            s_sequence = ProviderMembers.Property(pair, "ActivationSequence", typeof(long));
            s_partner = ProviderMembers.Property(pair, "PartnerContext", typeof(TurnController));
            s_pairOwner = ProviderMembers.Property(service, "PairOwner", typeof(object));
            s_current = ProviderMembers.Method(service, "IsCurrentPairOwner", typeof(bool), s_pairOwner.PropertyType);
            var eligible = ProviderMembers.Method(pair, "NativeActorEligibleForCommand", typeof(bool), unit, command);
            var admit = ProviderMembers.Method(pair, "AdmitExactMountCommand", typeof(void), command, typeof(bool).MakeByRefType());
            var dispatch = combat.GetMethod("PlanStockDispatch", Instance);
            var args = dispatch?.GetParameters();
            s_run = ProviderMembers.Method(typeof(UnitCommands), "Run", null, command, typeof(bool), typeof(bool));
            // Harmony passes these arguments by name, and the strike filter reads the mount as the second one.
            if (args == null || args.Length < 2 || args[1].ParameterType != unit || args[1].Name != "mount" ||
                eligible.GetParameters()[0].Name != "actor" || eligible.GetParameters()[1].Name != "command" ||
                admit.GetParameters()[0].Name != "command" || admit.GetParameters()[1].Name != "result")
                throw new MissingMethodException("Mounted Combat command contract");
            // The order cancels the pair's commands, and only then asks whether the pair can move. The click is then
            // reported once more, and that report ends an ordered attack.
            Type facts = combat.GetNestedType("GroundOrderFacts", BindingFlags.NonPublic | BindingFlags.Public);
            if (facts == null) throw new TypeLoadException(combat.FullName + "+GroundOrderFacts");
            var cancel = ProviderMembers.Method(facts, "CancelPairCommands", typeof(void));
            s_mayMove = ProviderMembers.Method(facts, "CanMovePairedMount", typeof(bool));
            s_paired = ProviderMembers.Property(facts, "PairedActivationEnabled", typeof(bool)).GetGetMethod(true);
            s_controller = ProviderMembers.Field(facts, "controller", combat);
            s_facts = facts.GetConstructor(Instance, null, new[] { combat }, null);
            if (s_facts == null) throw new MissingMethodException(facts.FullName, ".ctor");
            var retire = ProviderMembers.Method(combat, "CancelSelectedInput", typeof(void), typeof(string));
            if (retire.GetParameters()[0].Name != "reason") throw new MissingMethodException("Mounted Combat ground order contract");
            s_relationship = ProviderMembers.Field(combat, "relationship", service);
            var canMove = ProviderMembers.Property(typeof(UnitState), "CanMove", typeof(bool)).GetGetMethod();
            return new[] { cancel, retire, canMove, eligible, admit, dispatch, s_run };
        }

        // Remove only the horse from the stock strike choice before KMC picks an actor. Its rider's
        // readiness, orders and target, and strikes already in progress, remain entirely KMC's.
        private static IEnumerable<CodeInstruction> BeforeDispatch(IEnumerable<CodeInstruction> instructions)
        {
            int sites = 0;
            foreach (var instruction in instructions)
            {
                var field = instruction.operand as FieldInfo;
                if (instruction.opcode == OpCodes.Stfld && field != null && field.FieldType == typeof(bool) && field.Name == "MountEligible" &&
                    field.DeclaringType.FullName == "KingmakerMountedCombat.Domain.MountedDispatchFacts")
                {
                    sites++;
                    yield return new CodeInstruction(OpCodes.Ldarg_2);
                    yield return new CodeInstruction(OpCodes.Call, typeof(MountedEscape).GetMethod("MayStrike", Static));
                }
                yield return instruction;
            }
            if (sites != 1) throw new InvalidOperationException("Expected one stock mount decision.");
        }

        private static bool MayStrike(bool eligible, UnitEntityData mount)
        {
            AreaEffectEntityData area;
            return eligible && (!Installed || BlackTentaclesRuntime.HoldOn(mount, out area) == null || !IsRidden(mount));
        }

        [ThreadStatic] private static bool s_asking;

        // The attached pair travels on the mount. The engine's movement tick and Mounted Combat's walk, approach, first step
        // and charge all ask whether the mount can move. A held mount already answers no. Give the same answer for the exact
        // mount of a rider that a live field holds. Nothing is written: no condition, hold, cost or order, and the answer
        // changes back with the rider's own hold. Scripted scenes move the pair as before.
        private static void RiderHoldsMount(UnitState __instance, ref bool __result)
        {
            // The engine asks this for every creature, many times a frame, and usually no field is there.
            if (!__result || !Installed || s_asking) return;
            if (GuardedQuestion.Ask(ref s_asking, __instance, AnyField, HeldByRider, Report)) __result = false;
        }

        private static readonly Func<bool> AnyField = BlackTentaclesRuntime.AnyField;
        private static readonly Func<UnitState, bool> HeldByRider = IsHeldByRider;
        private static readonly Action<Exception> Report = ReportOnce;

        private static bool IsHeldByRider(UnitState state)
        {
            var unit = state.Owner?.Unit;
            return unit != null && Game.Instance.CurrentMode != GameModeType.Cutscene && RiderIsHeld(Owner(unit));
        }

        private static bool RiderIsHeld(object owner)
        {
            AreaEffectEntityData field;
            return owner != null && BlackTentaclesRuntime.HoldOn(s_rider.GetValue(owner) as UnitEntityData, out field) != null;
        }

        // In turns Mounted Combat refuses a ground order for a pair that cannot move, but first cancels what the pair is doing,
        // and after the click it ends an ordered attack as well. Skip both when either hold is the reason for the refusal: an
        // escape in progress and an ordered attack then go on, the very same commands. An order the pair can obey, any order in
        // real time, where it waits for the release, and every other refusal still replace them.
        private static bool KeepRefusedOrder(object __instance)
        {
            if (!Installed || !CombatController.IsInTurnBasedCombat()) return true;
            try { return !BlackTentaclesRuntime.AnyField() || !RefusedByHold(s_relationship.GetValue(s_controller.GetValue(__instance)), __instance); }
            catch (Exception ex) { ReportOnce(ex); return true; }
        }

        private static bool KeepRefusedAttack(object __instance, string reason)
        {
            if (!Installed || reason != MoveRequest || !CombatController.IsInTurnBasedCombat()) return true;
            // The report follows the refusal within the same click, so Mounted Combat's own facts still give the same answer.
            try { return !BlackTentaclesRuntime.AnyField() || !RefusedByHold(s_relationship.GetValue(__instance), s_facts.Invoke(new[] { __instance })); }
            catch (Exception ex) { ReportOnce(ex); return true; }
        }

        private static bool RefusedByHold(object service, object facts)
        {
            var mount = service == null ? null : s_mount.GetValue(service) as UnitEntityData;
            object owner = Owner(mount);
            AreaEffectEntityData field;
            return TentaclePairTravel.RefusedBeforeCancel((bool)s_paired.Invoke(facts, null), owner != null && ReferenceEquals(owner, service),
                BlackTentaclesRuntime.HoldOn(mount, out field) != null, RiderIsHeld(owner), () => (bool)s_mayMove.Invoke(facts, null));
        }

        private static bool s_reported;

        private static void ReportOnce(Exception ex)
        {
            if (s_reported) return;
            s_reported = true;
            BlackTentaclesRuntime.Report("mounted.travel-failed", "A ridden mount's movement could not be checked against its rider's hold.", ex);
        }

        // 2.1.7b Run normally clears both Standard and Move on admission. The first call
        // restores a merged command and must stay untouched. At the second call use the
        // engine's interruptPaired argument, normally true. Never detach or replay a move.
        private static IEnumerable<CodeInstruction> KeepGroundOrder(IEnumerable<CodeInstruction> instructions)
        {
            var type = typeof(UnitCommand.CommandType);
            var normal = typeof(UnitCommands).GetMethod("InterruptAndRemoveCommand", Instance, null, new[] { type }, null);
            var selective = typeof(UnitCommands).GetMethod("InterruptAndRemoveCommand", Instance, null, new[] { type, typeof(bool) }, null);
            if (normal == null || selective == null) throw new MissingMethodException("Command interruption contract");
            int sites = 0;
            foreach (var instruction in instructions)
            {
                if (instruction.opcode != OpCodes.Call || !normal.Equals(instruction.operand) || ++sites != 2)
                {
                    yield return instruction;
                    continue;
                }
                // Keep labels on the first instruction. The stack already has the container and slot.
                instruction.opcode = OpCodes.Ldarg_1;
                instruction.operand = null;
                yield return instruction;
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Call, typeof(MountedEscape).GetMethod("InterruptPaired", Static));
                yield return new CodeInstruction(OpCodes.Call, selective);
            }
            if (sites != 2) throw new InvalidOperationException("Unexpected command admission sequence.");
        }

        private static bool InterruptPaired(UnitCommand command, UnitCommands slots)
        {
            Attempt attempt;
            return !Installed || !(command is UnitUseAbility) || !Tracked.TryGetValue(command, out attempt) ||
                attempt.Walk == null || !ReferenceEquals(slots, command.Executor?.Commands) ||
                !ReferenceEquals(attempt.Walk, slots.Move);
        }

        // Asked anew for every decision, nothing is kept: the live pair of this mount, both ways round, and Mounted Combat's own
        // word that its owner record is the active one of the present generation. A pair remounted on the same horse is a new one.
        private static object Owner(UnitEntityData unit)
        {
            if (!Installed || unit == null) return null;
            var owner = s_owner.Invoke(null, new object[] { unit });
            if (owner == null || !ReferenceEquals(s_mount.GetValue(owner), unit) || s_state.GetValue(owner).ToString() != "Mounted" ||
                !(bool)s_exact.Invoke(owner, new object[] { unit })) return null;
            var rider = s_rider.GetValue(owner) as UnitEntityData;
            return rider != null && ReferenceEquals(owner, s_owner.Invoke(null, new object[] { rider })) &&
                (bool)s_exact.Invoke(owner, new object[] { rider }) &&
                (bool)s_current.Invoke(owner, new[] { s_pairOwner.GetValue(owner, null) }) ? owner : null;
        }

        internal static bool IsRidden(UnitEntityData unit) { return Owner(unit) != null; }

        private sealed class Attempt
        {
            internal TentacleMountGrant Grant;
            internal Buff Hold;
            internal AreaEffectEntityData Field;
            internal int Grip;
            internal UnitUseAbility Command;
            internal UnitMoveTo Walk;
            internal long RetryAfter;
        }

        private static readonly ConditionalWeakTable<UnitEntityData, Attempt> Pending = new ConditionalWeakTable<UnitEntityData, Attempt>();
        private static readonly ConditionalWeakTable<UnitCommand, Attempt> Tracked = new ConditionalWeakTable<UnitCommand, Attempt>();

        // CanAddressActor checks both preparations, suspension, split, end, actor and exact boundary.
        private static object Grant(object owner, UnitEntityData unit, TurnController turn)
        {
            if (turn == null || !ReferenceEquals(turn.Unit, s_rider.GetValue(owner))) return null;
            var combat = s_combat.Invoke(null, new object[] { unit });
            var pair = combat == null ? null : s_participant.GetValue(combat);
            if (pair == null || !(bool)s_address.Invoke(pair, new object[] { unit, turn })) return null;
            var partner = s_partner.GetValue(pair) as TurnController;
            return partner != null && ReferenceEquals(partner.Unit, unit) ? pair : null;
        }

        private static bool Current(Attempt attempt, object owner, UnitEntityData unit, bool turns)
        {
            if (owner == null) return false;
            var turn = turns ? Game.Instance.TurnBasedCombatController.CurrentTurn : null;
            var pair = turns ? Grant(owner, unit, turn) : null;
            return attempt.Grant.Matches(owner, (long)s_generation.GetValue(owner), turns, turn, pair,
                pair == null ? 0 : (long)s_sequence.GetValue(pair));
        }

        internal static bool Stale(UnitUseAbility command)
        {
            Attempt attempt, latest;
            if (!Installed || !Tracked.TryGetValue(command, out attempt)) return false;
            UnitEntityData unit = command.Executor;
            AreaEffectEntityData field;
            return unit == null || !Pending.TryGetValue(unit, out latest) || !ReferenceEquals(attempt, latest) ||
                !ReferenceEquals(unit.Commands.GetCommand(command.Type), command) ||
                !ReferenceEquals(command.Spell.Caster.Unit, unit) || !ReferenceEquals(command.Target.Unit, unit) ||
                command.CreatedByPlayer || command.IsIgnoreCooldown || command.Type != UnitCommand.CommandType.Standard ||
                !Current(attempt, Owner(unit), unit, CombatController.IsInTurnBasedCombat()) ||
                !ReferenceEquals(BlackTentaclesRuntime.HoldOn(unit, out field), attempt.Hold) || !ReferenceEquals(field, attempt.Field) ||
                BlackTentaclesRuntime.FieldOf(field).HoldOf(unit.UniqueId) != attempt.Grip ||
                !ReferenceEquals(unit.Descriptor.Abilities.GetAbility(BlackTentaclesRuntime.Blueprints.BreakFree), command.Spell.Fact) ||
                !unit.Descriptor.State.CanAct || !BlackTentaclesRuntime.MayStruggle(unit) ||
                !command.IsStarted && (!command.Spell.IsAvailableForCast || !command.Spell.CanTarget(command.Target) ||
                    !command.IsUnitEnoughClose || unit.CombatState.HasCooldownForCommand(command));
        }

        private static bool Exact(object pair, UnitCommand command)
        {
            Attempt attempt;
            if (!Installed || command == null || command.IsFinished || !Tracked.TryGetValue(command, out attempt) ||
                !ReferenceEquals(pair, attempt.Grant.Participant) || Game.Instance.IsPaused ||
                Game.Instance.TurnBasedCombatController.WaitingForUI || !CombatController.IsInTurnBasedCombat() ||
                !ReferenceEquals(command.Executor?.Commands?.GetCommand(command.Type), command)) return false;
            // Let native finish a command which already paid and may just have removed its own hold.
            return command.IsActed ? Current(attempt, Owner(command.Executor), command.Executor, true) : !Stale(attempt.Command);
        }

        private static void ActorPostfix(object __instance, UnitEntityData actor, UnitCommand command, ref bool __result)
        {
            if (!__result && command != null && ReferenceEquals(actor, command.Executor) && Exact(__instance, command))
                __result = true;
        }

        private static void PreparingPostfix(object __instance, UnitCommand command, ref bool result)
        {
            // As with KMC's Smite, Preparing won't advance on the partner's command alone.
            if (!result && Game.Instance?.TurnBasedCombatController?.CurrentTurn?.Status == TurnController.TurnStatus.Preparing &&
                Exact(__instance, command)) result = true;
        }

        /// <returns>True for a ridden mount, including while waiting for its next budget.</returns>
        internal static bool Handle(UnitEntityData unit, bool turns)
        {
            if (!Installed) return false;
            object owner = Owner(unit);
            Attempt previous;
            long now = Game.Instance.TimeController.GameTime.Ticks;
            if (Pending.TryGetValue(unit, out previous))
            {
                var command = previous.Command;
                if (!command.IsFinished && !command.IsActed && Stale(command)) command.Interrupt();
                if (owner != null && Current(previous, owner, unit, turns) &&
                    (turns || now < previous.RetryAfter || !command.IsFinished)) return true;
            }
            if (owner == null) return false;
            if (turns && Game.Instance.TurnBasedCombatController.WaitingForUI || !unit.HasStandardAction() ||
                !unit.Descriptor.State.CanAct || unit.IsInCombat && !unit.CombatState.CanActInCombat) return true;
            var turn = turns ? Game.Instance.TurnBasedCombatController.CurrentTurn : null;
            var pair = turns ? Grant(owner, unit, turn) : null;
            if (turns && pair == null) return true;
            AreaEffectEntityData field;
            Buff hold = BlackTentaclesRuntime.HoldOn(unit, out field);
            if (hold == null) return true;
            // A rider ground click can leave a real Move on the horse. Waiting for it
            // to finish would prevent the very escape that makes movement possible.
            var slots = unit.Commands;
            var walk = slots.Move;
            if (walk == null)
            {
                if (slots.Queue.Count != 0 || slots.HasUnfinished()) return true;
            }
            else
            {
                if (unit.Descriptor.State.CanMove || !ReferenceEquals(walk.Executor, unit)) return true;
                foreach (var other in slots.Raw)
                    if (other != null && !other.IsFinished && !ReferenceEquals(other, walk)) return true;
                foreach (var later in slots.Queue)
                    if (later is UnitUseAbility cast && ReferenceEquals(cast.Spell?.Blueprint, BlackTentaclesRuntime.Blueprints.BreakFree))
                        return true;
            }
            var escape = BlackTentaclesControl.CreateStruggle(unit);
            if (escape == null || escape.Type != UnitCommand.CommandType.Standard || escape.IsIgnoreCooldown) return true;
            var attempt = new Attempt
            {
                Grant = new TentacleMountGrant(owner, (long)s_generation.GetValue(owner), turn, pair,
                    pair == null ? 0 : (long)s_sequence.GetValue(pair)), Field = field, Hold = hold,
                Grip = BlackTentaclesRuntime.FieldOf(field).HoldOf(unit.UniqueId), Command = escape, Walk = walk,
                RetryAfter = now + TimeSpan.TicksPerSecond
            };
            Pending.Remove(unit);
            Pending.Add(unit, attempt);
            Tracked.Add(escape, attempt);
            if (walk == null) slots.Run(escape);
            else s_run.Invoke(slots, new object[] { escape, false, true }); // fresh command, preserve queued orders
            return true;
        }

        internal static void Forget(UnitEntityData unit) { Pending.Remove(unit); }
    }
}
