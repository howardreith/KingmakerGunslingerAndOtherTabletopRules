using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Localization;
using Kingmaker.Localization.Shared;
using Kingmaker.UI.Common;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Reloading;
using TurnBased.Controllers;

namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// Reloads an empty firearm before a Ranged Spellstrike cast, or refuses the cast before its slot is spent.
    ///
    /// The reload is the normal automatic Reload Firearm command: its cost, ammunition, provocation and interruption are
    /// unchanged. The cast is the player's own command object, held at the head of the native command queue exactly as the
    /// game holds a kinetic blast behind Gather Power, so Stop, a newer order and the end of a turn discard it natively.
    /// It is resumed once. No ordinary attack is ever resumed in its place.
    /// </summary>
    internal static class RangedSpellstrikeReload
    {
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Instance | BindingFlags.Static;

        private sealed class Ticket
        {
            internal ItemEntityWeapon Weapon;
            internal bool ReloadRequested;
            /// <summary>Waiting in the queue, for its reload or for the moment that reload can start.</summary>
            internal bool Held;
            internal UnitUseAbility Reload;
        }

        private sealed class AiRefusal
        {
            internal SpellstrikeRefusal Reason;
            internal object Spell;
        }

        private static readonly ConditionalWeakTable<UnitUseAbility, Ticket> Tickets =
            new ConditionalWeakTable<UnitUseAbility, Ticket>();
        private static readonly ConditionalWeakTable<UnitEntityData, AiRefusal> AiRefusals =
            new ConditionalWeakTable<UnitEntityData, AiRefusal>();
        private static MethodInfo _enqueue, _run, _remove, _interruptFx;
        private static FieldInfo _prediction;
        private static long _reloads, _resumed, _refused;

        internal static long Reloads { get { return Interlocked.Read(ref _reloads); } }
        internal static long Resumed { get { return Interlocked.Read(ref _resumed); } }
        internal static long RefusedCasts { get { return Interlocked.Read(ref _refused); } }
        internal static SpellstrikeRefusal LastRefusal { get; private set; }

        internal static void Install(HarmonyInstance harmony)
        {
            _enqueue = typeof(UnitCommands).GetMethod("AddToQueueInternal", All, null,
                new[] { typeof(UnitCommand), typeof(bool) }, null);
            _run = typeof(UnitCommands).GetMethod("Run", All, null,
                new[] { typeof(UnitCommand), typeof(bool), typeof(bool) }, null);
            _remove = typeof(UnitCommands).GetMethod("InterruptAndRemoveCommand", All, null,
                new[] { typeof(UnitCommand.CommandType), typeof(bool) }, null);
            _interruptFx = typeof(UnitUseAbility).GetMethod("SpawnInterruptFx", All, null, Type.EmptyTypes, null);
            _prediction = typeof(TurnController).GetField("m_PredictionCommands", All);
            MethodInfo handler = typeof(UnitCommands).GetMethod("TryUseCustomHandler", All, null,
                new[] { typeof(UnitCommand), typeof(bool) }, null);
            MethodInfo action = typeof(UnitUseAbility).GetMethod("OnAction", All, null, Type.EmptyTypes, null);
            if (_enqueue == null || _run == null || _remove == null || _interruptFx == null || _prediction == null ||
                _prediction.FieldType != typeof(UnitCommands) || handler == null || handler.ReturnType != typeof(bool) ||
                action == null || typeof(UnitUseAbility).GetField("m_IsEldritchArcherSpell", All) == null)
                throw new MissingMethodException("Native Ranged Spellstrike command contract was unavailable.");
            harmony.Patch(handler, null, new HarmonyMethod(typeof(RangedSpellstrikeReload).GetMethod("HeldBefore", All)), null);
            var commit = new HarmonyMethod(typeof(RangedSpellstrikeReload).GetMethod("Committing", All));
            commit.prioritiy = Priority.First;
            harmony.Patch(action, commit, null, null);
        }

        /// <summary>Native submission, including release from the queue. False drops the cast before it does anything.</summary>
        internal static bool Submitting(UnitCommands commands, UnitEntityData actor, UnitCommand command, ref bool keepQueue)
        {
            UnitUseAbility held = HeldCast(commands);
            if (held != null && !IsPrediction(commands))
            {
                Ticket waiting;
                bool own = ReferenceEquals(command, held) ||
                    Tickets.TryGetValue(held, out waiting) && ReferenceEquals(waiting.Reload, command);
                if (!RangedSpellstrikePolicy.MayReplaceHeldCast(true, command.AiAction != null, own)) return false;
                if (RangedSpellstrikePolicy.HeldCastStays(true, own || IsReload(command),
                    command.Type == UnitCommand.CommandType.Swift || command.Type == UnitCommand.CommandType.Free)) keepQueue = true;
            }
            var cast = command as UnitUseAbility;
            SpellstrikeRefusal refusal;
            SpellstrikeFirearm firearm;
            if (cast == null || Decide(commands, actor, cast, out firearm, out refusal) != SpellstrikeStep.Refuse) return true;
            Refuse(actor, cast, refusal, "submission");
            return false;
        }

        /// <summary>The cast waiting in this queue for its reload, or null.</summary>
        internal static UnitUseAbility HeldCast(UnitCommands commands)
        {
            if (commands == null || commands.Queue.Count == 0) return null;
            Ticket ticket;
            return commands.Queue.OfType<UnitUseAbility>().FirstOrDefault(value =>
                Tickets.TryGetValue(value, out ticket) && ticket.Held);
        }

        // Runs where the native game asks whether another command must go first (Gather Power, blade activation).
        private static void HeldBefore(UnitCommands __instance, UnitCommand __0, bool __1, UnitEntityData ___m_Owner,
            ref bool __result)
        {
            var cast = __0 as UnitUseAbility;
            if (__result || cast == null) return;
            SpellstrikeRefusal refusal;
            SpellstrikeFirearm firearm;
            SpellstrikeStep step = Decide(__instance, ___m_Owner, cast, out firearm, out refusal);
            if (step == SpellstrikeStep.Native)
            {
                Ticket finished;
                if (Tickets.TryGetValue(cast, out finished) && finished.ReloadRequested)
                    Interlocked.Increment(ref _resumed);
                else if (firearm != SpellstrikeFirearm.None)
                {
                    Track(cast, ___m_Owner);
                    AiRefusals.Remove(___m_Owner);
                }
                return;
            }
            if (step == SpellstrikeStep.Refuse)
            {
                // Submission already refused this state; it can only differ if another handler changed it in between.
                Refuse(___m_Owner, cast, refusal, "queue");
                __result = true;
                return;
            }
            Ticket ticket = Track(cast, ___m_Owner);
            if (ticket.ReloadRequested)
            {
                _enqueue.Invoke(__instance, new object[] { cast, true });
                __result = true;
                return;
            }
            UnitUseAbility running = RunningReload(__instance);
            ticket.Held = true;
            if (running == null && __instance.HasUniterrapitble())
            {
                // A swift or free action is still playing. The game would queue the reload behind this cast, so wait for it.
                _enqueue.Invoke(__instance, new object[] { cast, true });
                __result = true;
                return;
            }
            UnitUseAbility reload = running ?? CreateReload(___m_Owner);
            if (reload == null)
            {
                Refuse(___m_Owner, cast, SpellstrikeRefusal.Unloaded, "reload-withdrawn");
                __result = true;
                return;
            }
            ticket.ReloadRequested = true;
            ticket.Reload = reload;
            // The native cast would replace the standing attack or movement; the held cast does the same, but never
            // interrupts the reload it is waiting for.
            Displace(__instance, UnitCommand.CommandType.Standard, reload);
            Displace(__instance, UnitCommand.CommandType.Move, reload);
            _enqueue.Invoke(__instance, new object[] { cast, true });
            if (running != null)
            {
                // The reload may have opened an ordinary attack. This cast replaces that attack, as it would have natively;
                // the reload itself keeps its own order until it is delivered.
                EmptyFirearmAttackCommandPatch.SupersedePendingAttack(running);
            }
            else
            {
                Interlocked.Increment(ref _reloads);
                Log("spellstrike.reload-first", ___m_Owner, cast, "action=" + reload.Type);
                reload.DoNotUpdateManualTarget();
                _run.Invoke(__instance, new object[] { reload, false, true });
                // While paused, a reload displaced a moment ago takes this one in, and that merge clears the queue.
                UnitUseAbility survivor = RunningReload(__instance);
                if (survivor != null && !ReferenceEquals(survivor, reload))
                {
                    ticket.Reload = survivor;
                    EmptyFirearmAttackCommandPatch.SupersedePendingAttack(survivor);
                }
                if (!__instance.Queue.Contains(cast)) _enqueue.Invoke(__instance, new object[] { cast, true });
            }
            __result = true;
        }

        private static bool Committing(UnitUseAbility __instance, bool ___m_IsEldritchArcherSpell,
            ref UnitCommand.ResultType __result)
        {
            if (!___m_IsEldritchArcherSpell || __instance.Executor == null) return true;
            Ticket ticket;
            bool tracked = Tickets.TryGetValue(__instance, out ticket);
            ItemEntityWeapon weapon = __instance.Executor.GetFirstWeapon();
            string detail;
            SpellstrikeFirearm firearm = Inspect(__instance.Executor, out detail);
            if (!tracked && firearm == SpellstrikeFirearm.None) return true;
            SpellstrikeRefusal refusal;
            if (RangedSpellstrikePolicy.MayCommit(firearm, !tracked || ReferenceEquals(ticket.Weapon, weapon), out refusal))
                return true;
            Refuse(__instance.Executor, __instance, refusal, "commit");
            _interruptFx.Invoke(__instance, null);
            __result = UnitCommand.ResultType.Fail;
            return false;
        }

        private static SpellstrikeStep Decide(UnitCommands commands, UnitEntityData actor, UnitUseAbility cast,
            out SpellstrikeFirearm firearm, out SpellstrikeRefusal refusal)
        {
            firearm = SpellstrikeFirearm.None;
            refusal = SpellstrikeRefusal.None;
            if (actor == null || actor.Descriptor == null || cast.Type != UnitCommand.CommandType.Standard ||
                NativeFirearmAttackOrder.SimulatingInput || IsPrediction(commands)) return SpellstrikeStep.Native;
            Ticket ticket;
            bool requested = Tickets.TryGetValue(cast, out ticket) && ticket.ReloadRequested;
            bool delivers = DeliversWithWeapon(actor, cast);
            if (!requested && !delivers) return SpellstrikeStep.Native;
            string detail;
            if (delivers) firearm = Inspect(actor, out detail);
            if (!requested && (firearm == SpellstrikeFirearm.None || firearm == SpellstrikeFirearm.Ready))
                return SpellstrikeStep.Native;
            bool running = RunningReload(commands) != null || requested && StillDelivering(ticket.Reload);
            bool actionLeft = requested ? HasAction(actor, cast) : !KnownWithoutAction(actor, cast);
            return RangedSpellstrikePolicy.Submit(firearm, requested,
                requested && ReferenceEquals(ticket.Weapon, actor.GetFirstWeapon()), running,
                !requested && !running && AvailableReload(actor) != null, TargetValid(cast), actionLeft,
                out refusal);
        }

        // The same conditions the native command reads when it is initialized. A held touch spell spends its slot on this
        // cast and is delivered by a second, free one, so it must be stopped here, not at its delivery.
        private static bool DeliversWithWeapon(UnitEntityData actor, UnitUseAbility cast)
        {
            var magus = actor.Get<UnitPartMagus>();
            if (magus == null || !(bool)magus.EldritchArcher || !magus.Spellstrike.Active || cast.Cutscene ||
                cast.Spell == null || cast.Target == null || cast.Target.Unit == null) return false;
            if (magus.IsSuitableForEldritchArcherSpellStrike(cast.Spell)) return true;
            var touch = cast.Spell.Blueprint.StickyTouch;
            return touch != null && touch.TouchDeliveryAbility != null && !ReferenceEquals(cast.Target.Unit, actor) &&
                magus.IsSuitableForEldritchArcherSpellStrike(new AbilityData(cast.Spell, touch.TouchDeliveryAbility));
        }

        private static SpellstrikeFirearm Inspect(UnitEntityData actor, out string detail)
        {
            detail = null;
            if (!ExactEquippedFirearmResolver.IsMarkedFirearm(actor.GetFirstWeapon())) return SpellstrikeFirearm.None;
            if (FirearmUseEligibility.DeniesFiring(actor, out detail)) return SpellstrikeFirearm.Blocked;
            if (ExactEquippedFirearmResolver.IsDualEarlyPistols(actor.Descriptor))
                return DualFirearmAttackRuntime.MayFirePistol(actor, out detail)
                    ? SpellstrikeFirearm.Ready : SpellstrikeFirearm.Empty;
            ExactEquippedFirearmContext firearm;
            if (!ExactEquippedFirearmResolver.TryResolve(actor.Descriptor, out firearm, out detail))
                return SpellstrikeFirearm.Blocked;
            switch (EmptyFirearmAttackCommandPatch.SingleDecision(actor, firearm, false, () => false))
            {
                case EmptyFirearmCommandDisposition.Allow: return SpellstrikeFirearm.Ready;
                case EmptyFirearmCommandDisposition.QueueReload:
                case EmptyFirearmCommandDisposition.RejectUnloaded: return SpellstrikeFirearm.Empty;
                case EmptyFirearmCommandDisposition.RejectInterrupted: return SpellstrikeFirearm.Held;
                default: return SpellstrikeFirearm.Blocked;
            }
        }

        private static AbilityData AvailableReload(UnitEntityData actor)
        {
            if (actor.AutoUseAbility == null || BlueprintBootstrap.ReloadTestMusketAbility == null ||
                !ReferenceEquals(actor.AutoUseAbility.Blueprint, BlueprintBootstrap.ReloadTestMusketAbility)) return null;
            AbilityData ready = actor.GetAvailableAutoUseAbility();
            if (ready != null) return ready;
            // The game's automatic use skips a move action for a few seconds after a weapon is drawn, for example. An
            // ordered command waits for that instead, so the reload of an ordered cast does too.
            AbilityData reload = actor.AutoUseAbility;
            AutomaticReloadScope.Enter();
            try
            {
                return RangedSpellstrikePolicy.ReloadMayWait(CombatController.IsInTurnBasedCombat() && actor.IsInCombat,
                    actor.CombatState.HasCooldownForCommand(reload.ActionType),
                    reload.IsSuitableForAutoUse && reload.IsAvailable) ? reload : null;
            }
            finally { AutomaticReloadScope.Exit(); }
        }

        private static UnitUseAbility CreateReload(UnitEntityData actor)
        {
            // The game issues this reload, as for an ordinary attack: it follows the selected automatic reload and is
            // withdrawn if the player switches that off before it is delivered.
            AutomaticReloadScope.Enter();
            try
            {
                var reload = AvailableReload(actor);
                return reload == null ? null : new UnitUseAbility(reload, new TargetWrapper(actor));
            }
            finally { AutomaticReloadScope.Exit(); }
        }

        private static UnitUseAbility RunningReload(UnitCommands commands)
        {
            return commands.Raw.OfType<UnitUseAbility>().FirstOrDefault(command => !command.IsFinished && IsReload(command));
        }

        private static bool IsReload(UnitCommand command)
        {
            var ability = command as UnitUseAbility;
            return ability != null && ability.Spell != null &&
                ReferenceEquals(ability.Spell.Blueprint, BlueprintBootstrap.ReloadTestMusketAbility);
        }

        // The command can finish a moment before its load is committed.
        private static bool StillDelivering(UnitUseAbility reload)
        {
            return reload != null && reload.IsFinished && reload.Result == UnitCommand.ResultType.Success &&
                reload.ExecutionProcess != null && !reload.ExecutionProcess.IsEnded;
        }

        private static bool TargetValid(UnitUseAbility cast)
        {
            UnitEntityData target = cast.Target == null ? null : cast.Target.Unit;
            return target != null && target.IsInGame && target.Descriptor != null && !target.Descriptor.State.IsDead &&
                cast.Spell.CanTarget(cast.Target);
        }

        // The action the native game will ask for; without it, it drops the command and clears the queue silently.
        private static bool HasAction(UnitEntityData actor, UnitUseAbility cast)
        {
            if (cast.IsIgnoreCooldown || !CombatController.IsInTurnBasedCombat() || !actor.IsInCombat) return true;
            return OwnTurn(actor) && ActionRemains(actor, cast);
        }

        private static bool KnownWithoutAction(UnitEntityData actor, UnitUseAbility cast)
        {
            return !cast.IsIgnoreCooldown && CombatController.IsInTurnBasedCombat() && actor.IsInCombat && OwnTurn(actor) && !ActionRemains(actor, cast);
        }

        private static bool ActionRemains(UnitEntityData actor, UnitUseAbility cast)
        {
            return cast.Spell.RequireFullRoundAction ? actor.HasFullRoundAction() : actor.HasStandardAction();
        }

        private static bool OwnTurn(UnitEntityData actor)
        {
            var controller = Game.Instance == null ? null : Game.Instance.TurnBasedCombatController;
            var turn = controller == null ? null : controller.CurrentTurn;
            return turn != null && ReferenceEquals(turn.Unit, actor);
        }

        private static bool IsPrediction(UnitCommands commands)
        {
            var controller = Game.Instance == null ? null : Game.Instance.TurnBasedCombatController;
            var turn = controller == null ? null : controller.CurrentTurn;
            return turn != null && ReferenceEquals(_prediction.GetValue(turn), commands);
        }

        private static void Displace(UnitCommands commands, UnitCommand.CommandType type, UnitCommand keep)
        {
            UnitCommand standing = commands.GetCommand(type);
            if (standing != null && !ReferenceEquals(standing, keep))
                _remove.Invoke(commands, new object[] { type, false });
        }

        private static Ticket Track(UnitUseAbility cast, UnitEntityData actor)
        {
            Ticket ticket;
            if (Tickets.TryGetValue(cast, out ticket)) return ticket;
            ticket = new Ticket { Weapon = actor.GetFirstWeapon() };
            Tickets.Add(cast, ticket);
            return ticket;
        }

        private static void Refuse(UnitEntityData actor, UnitUseAbility cast, SpellstrikeRefusal refusal, string stage)
        {
            Interlocked.Increment(ref _refused);
            LastRefusal = refusal;
            if (!Announced(actor, cast, refusal)) return;
            Log("spellstrike.refused", actor, cast, "stage=" + stage + ";reason=" + refusal);
            if (actor == null || !actor.IsPlayerFaction) return;
            try
            {
                ItemEntityWeapon weapon = actor.GetFirstWeapon();
                UIUtility.SendWarning(RangedSpellstrikePolicy.Message(refusal, weapon == null ? string.Empty : weapon.Name,
                    cast.Spell.Name, LocalizationManager.CurrentLocale == Locale.zhCN));
            }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context))
                    context.Logger.Failure("firearms", "spellstrike.warning-failed",
                        "The Ranged Spellstrike refusal stood, but its warning could not be shown.", exception);
            }
        }

        private static bool Announced(UnitEntityData actor, UnitUseAbility cast, SpellstrikeRefusal refusal)
        {
            if (actor == null) return true;
            AiRefusal last;
            bool known = AiRefusals.TryGetValue(actor, out last);
            bool same = known && last.Reason == refusal && ReferenceEquals(last.Spell, cast.Spell.Blueprint);
            if (known && !same) AiRefusals.Remove(actor);
            if (cast.AiAction != null && !same)
                AiRefusals.Add(actor, new AiRefusal { Reason = refusal, Spell = cast.Spell.Blueprint });
            return RangedSpellstrikePolicy.Announce(cast.AiAction != null, same);
        }

        private static void Log(string name, UnitEntityData actor, UnitUseAbility cast, string detail)
        {
            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Info("firearms", name, detail + ";spell=" + cast.Spell.Blueprint.AssetGuid +
                    ";weapon=" + (actor == null || actor.GetFirstWeapon() == null ? "<none>"
                        : actor.GetFirstWeapon().Blueprint.AssetGuid));
        }
    }
}
