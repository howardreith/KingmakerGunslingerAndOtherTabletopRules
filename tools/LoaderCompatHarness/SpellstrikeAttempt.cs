using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Controllers.Projectiles;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;

namespace KmgLoaderCompatHarness
{
    internal sealed class SpellstrikeTurns
    {
        private readonly List<TurnController> claimed = new List<TurnController>();

        // Suppress automatic combat entry only for pre-existing nonparticipants.
        // Own exactly one retain on a clear flag. Never clear someone else's hold.
        public static Action ExcludeBystander(CountableFlag ignored)
        {
            if (ignored.Count != 0) return null;
            ignored.Retain();
            return () =>
            {
                if (ignored.Count == 0) throw new InvalidOperationException("Bystander combat hold lost.");
                ignored.Release();
                if (ignored.Count != 0) throw new InvalidOperationException("Bystander combat flag changed.");
            };
        }

        public static bool Ready(TurnController.TurnStatus status, bool blocked, bool active, int queued)
        {
            return !blocked && !active && queued == 0 &&
                (status == TurnController.TurnStatus.Preparing || status == TurnController.TurnStatus.Acting);
        }

        // Claim before any side effect. A Preparing -> Acting transition is still the same turn.
        public string Claim(TurnController turn, bool archer, bool permitted, bool blocked, bool active, int queued)
        {
            if (turn == null || blocked || claimed.Any(t => ReferenceEquals(t, turn))) return "wait";
            if (!permitted) return "unexpected";
            if (!Ready(turn.Status, blocked, active, queued)) return "wait";
            claimed.Add(turn);
            return archer ? "archer" : "pass";
        }
    }

    internal static class SpellstrikeSlots
    {
        public static bool Ready(int casterLevel, bool spontaneous, bool sameBook, SpellSlot first, SpellSlot second)
        {
            return casterLevel == 19 && !spontaneous && sameBook &&
                first?.SpellLevel == 1 && first.Available && !ReferenceEquals(first.Spell, null) &&
                second?.SpellLevel == 2 && second.Available && !ReferenceEquals(second.Spell, null);
        }

        public static bool SpentOnly(SpellSlot selected, SpellSlot[] availableBefore, SpellSlot[] preparedAfter)
        {
            // A has no selected slot. Check both levels, including the unselected spell.
            if (selected != null && !availableBefore.Any(s => ReferenceEquals(s, selected))) return false;
            return availableBefore.All(s => preparedAfter.Any(other => ReferenceEquals(other, s)) &&
                s.Available == !ReferenceEquals(s, selected));
        }
    }

    // One subscription per issued command. The initiating UnitUseAbility finishes
    // separately from the attack that dispatches RuleCastSpell. Keep the rule itself
    // because LaunchProjectile sets Context.AttackRoll *after* the callbacks.
    internal sealed class SpellstrikeAttempt : IGlobalRulebookHandler<RuleCastSpell>,
        IGlobalRulebookHandler<RuleDealDamage>, IProjectileHitHandler,
        IUnitCommandActHandler, IUnitCommandEndHandler
    {
        private readonly UnitEntityData actor;
        private readonly UnitEntityData target;
        private readonly AbilityData spell;
        private readonly UnitCommand issued;
        private readonly JArray commandEvents = new JArray();
        private readonly List<WeaponCommand> weaponCommands = new List<WeaponCommand>();
        private readonly List<RuleCastSpell> casts = new List<RuleCastSpell>();
        private readonly List<Projectile> projectiles = new List<Projectile>();
        private readonly List<DamageObservation> damage = new List<DamageObservation>();
        private bool subscribed;

        // The first callback may arrive before the queue can be polled. Freeze
        // the first action's rule even when it is null. A later attack in the
        // same full attack must never fill in for a missing first action.
        private sealed class WeaponCommand
        {
            public readonly UnitAttack Command;
            public readonly RuleAttackWithWeapon FirstAttack;
            public readonly JArray Events = new JArray();
            public RuleAttackWithWeapon LastAttack { get; private set; }
            public bool? SuccessfulEnd { get; private set; }

            public WeaponCommand(UnitAttack command, bool action)
            {
                Command = command;
                if (action && command.IsActed) FirstAttack = command.LastAttackRule;
            }

            public void Observe(bool end)
            {
                LastAttack = Command.LastAttackRule;
                if (!end) return;
                // A second end callback cannot overwrite a failure with success.
                SuccessfulEnd = !SuccessfulEnd.HasValue && Command.IsActed &&
                    Command.IsFinished && Command.Result == UnitCommand.ResultType.Success;
            }
        }

        private sealed class DamageObservation
        {
            public RuleDealDamage Rule;
            public int Before;
            public int? After;
        }

        public SpellstrikeAttempt(UnitEntityData actor, UnitEntityData target, AbilityData spell, UnitCommand issued)
        {
            this.actor = actor;
            this.target = target;
            this.spell = spell;
            this.issued = issued;
        }

        public void HandleUnitCommandDidAct(UnitCommand command) => RecordCommand(command, "act");
        public void HandleUnitCommandDidEnd(UnitCommand command) => RecordCommand(command, "end");

        // The command's result can change while waiting for animation. Snapshot it
        // at dispatch. OnEnded may already have released the animation by then.
        private void RecordCommand(UnitCommand command, string phase)
        {
            var events = commandEvents;
            if (!ReferenceEquals(command, issued))
            {
                if (ReferenceEquals(spell, null) || !(command is UnitAttack child) ||
                    !ReferenceEquals(child.Executor, actor)) return;
                var weapon = weaponCommands.FirstOrDefault(w => ReferenceEquals(w.Command, child));
                if (weapon == null)
                {
                    weapon = new WeaponCommand(child, phase == "act");
                    weaponCommands.Add(weapon);
                }
                weapon.Observe(phase == "end");
                events = weapon.Events;
            }
            var sample = new JObject { ["phase"] = phase };
            events.Add(sample);
            try
            {
                sample["result"] = command.Result.ToString();
                sample["acted"] = command.IsActed;
                sample["finished"] = command.IsFinished;
                sample["seconds"] = command.TimeSinceStart;
                sample["animationFinished"] = command.Animation?.IsFinished;
                sample["damageCallbacksCompleted"] = damage.Count(d => d.After.HasValue);
                if (command is UnitAttack attack)
                {
                    sample["attackIndex"] = attack.GetAttackIndex();
                    sample["attacks"] = attack.AllAttacks.Count;
                }
                if (phase == "end" && command.Result == UnitCommand.ResultType.Interrupt)
                    sample["interruptCaller"] = InterruptCaller();
            }
            catch (Exception error)
            {
                // Diagnostics must not propagate a reflection failure into the game's event bus.
                sample["observationError"] = error.GetType().Name;
            }
        }

        // OnEnded dispatches synchronously. Retain only the immediate native caller,
        // never a full stack or file paths. Mono may omit frames or IL offsets.
        private static JObject InterruptCaller()
        {
            var stack = new System.Diagnostics.StackTrace(false);
            for (int i = 0; i + 1 < stack.FrameCount; i++)
            {
                var method = stack.GetFrame(i)?.GetMethod();
                if (method?.DeclaringType != typeof(UnitCommand) || method.Name != "Interrupt") continue;
                var frame = stack.GetFrame(i + 1);
                var caller = frame?.GetMethod();
                if (caller?.DeclaringType?.Assembly != typeof(UnitCommand).Assembly) return null;
                return new JObject
                {
                    ["type"] = caller.DeclaringType.FullName, ["method"] = caller.Name,
                    ["ilOffset"] = frame.GetILOffset()
                };
            }
            return null;
        }

        internal void Subscribe()
        {
            subscribed = true;
            EventBus.Subscribe(this);
        }

        internal void Unsubscribe()
        {
            if (!subscribed) return;
            EventBus.Unsubscribe(this);
            subscribed = false;
        }

        public void OnEventAboutToTrigger(RuleCastSpell evt) { }
        public void OnEventDidTrigger(RuleCastSpell evt)
        {
            if (ReferenceEquals(evt.Initiator, actor) && (ReferenceEquals(evt.Spell, spell) ||
                (ReferenceEquals(spell, null) && evt.Spell?.Spellbook != null))) casts.Add(evt);
        }

        public void OnEventAboutToTrigger(RuleDealDamage evt)
        {
            if (!ReferenceEquals(evt.Initiator, actor) || !ReferenceEquals(evt.Target, target)) return;
            damage.Add(new DamageObservation { Rule = evt, Before = target.HPLeft });
            Remember(evt.Projectile);
        }

        public void OnEventDidTrigger(RuleDealDamage evt)
        {
            var observation = damage.LastOrDefault(d => ReferenceEquals(d.Rule, evt));
            if (observation != null) observation.After = target.HPLeft;
        }

        private void Remember(Projectile projectile)
        {
            if (projectile != null && !projectiles.Any(p => ReferenceEquals(p, projectile))) projectiles.Add(projectile);
        }

        public void HandleProjectileHit(Projectile projectile)
        {
            if (ReferenceEquals(projectile.Launcher, actor)) Remember(projectile);
        }

        public int Observe(IEnumerable<Projectile> active, IEnumerable<Projectile> pending)
        {
            int count = 0;
            foreach (var projectile in active.Concat(pending))
            {
                if (!ReferenceEquals(projectile.Launcher, actor)) continue;
                Remember(projectile);
                count++;
            }
            return count;
        }

        public bool SingleWeaponProjectile(RuleAttackRoll roll)
        {
            return projectiles.Count == 1 && projectiles[0].IsFromWeapon &&
                ReferenceEquals(projectiles[0].AttackRoll, roll) &&
                ReferenceEquals(projectiles[0], roll.RuleAttackWithWeapon?.Projectile);
        }

        public string Status { get; private set; } = "not-issued";

        private string WeaponStatus(RuleAttackWithWeapon first)
        {
            if (first == null) return "missing-weapon-command";
            var matches = weaponCommands.Where(w => ReferenceEquals(w.FirstAttack, first)).ToArray();
            if (matches.Length == 0) return "missing-weapon-command";
            if (matches.Length != 1) return "ambiguous-weapon-command";
            var weapon = matches[0];
            if (!weapon.Command.IsFinished) return "weapon-command";
            if (!weapon.Command.IsActed || weapon.Command.Result != UnitCommand.ResultType.Success ||
                weapon.SuccessfulEnd == false) return "weapon-command-failed";
            return weapon.SuccessfulEnd == true ? "complete" : "missing-weapon-end";
        }

        public bool Poll(bool active, int queued, int flying, RuleAttackRoll first)
        {
            // No idle-frame threshold. Even an empty scene can be between rays.
            if (!issued.IsFinished) Status = "command";
            else if (active) Status = "active-command";
            else if (queued != 0) Status = "queued-command";
            else if (flying != 0) Status = "projectiles";
            else if (casts.Any(c => c.ExecutionProcess != null && !c.ExecutionProcess.IsEnded)) Status = "spell-process";
            else if (!issued.IsActed) Status = "interrupted-before-action";
            else if (issued.Result != UnitCommand.ResultType.Success) Status = "command-failed";
            else if (ReferenceEquals(spell, null)) Status = casts.Count == 0 ? "complete" : "unexpected-cast";
            else if (casts.Count == 0) Status = "missing-cast";
            else if (casts.Count != 1) Status = "duplicate-cast";
            else
            {
                var cast = casts[0];
                if (!cast.Success) Status = "failed-cast";
                else if (cast.ExecutionProcess == null) Status = "missing-process";
                else if (!ReferenceEquals(cast.SpellTarget?.Unit, target) || cast.Context == null ||
                    !ReferenceEquals(cast.ExecutionProcess.Context, cast.Context) || first == null ||
                    !ReferenceEquals(cast.Context.AttackRoll, first)) Status = "unbound-cast";
                else Status = WeaponStatus(first.RuleAttackWithWeapon);
            }

            // Terminal failures stop this comparison. Missing events/processes stay
            // pending through the bounded wait, with their specific reason retained.
            switch (Status)
            {
                case "command":
                case "active-command":
                case "queued-command":
                case "projectiles":
                case "spell-process":
                case "missing-cast":
                case "missing-process":
                case "weapon-command":
                case "missing-weapon-command":
                case "missing-weapon-end":
                    return false;
                default: return true;
            }
        }

        internal void Report(JObject row, Func<object, long> id)
        {
            row["delivery"] = Status;
            row["issuedCommand"] = id(issued);
            row["commandEvents"] = commandEvents;
            row["weaponCommands"] = new JArray(weaponCommands.Select(w => new JObject
            {
                ["command"] = id(w.Command), ["firstAttack"] = id(w.FirstAttack),
                ["lastAttack"] = id(w.LastAttack), ["events"] = w.Events
            }));
            row["casts"] = new JArray(casts.Select(c => new JObject
            {
                ["cast"] = id(c), ["success"] = c.Success, ["target"] = id(c.SpellTarget?.Unit),
                ["spell"] = c.Spell?.Blueprint?.AssetGuid, ["context"] = id(c.Context),
                ["roll"] = id(c.Context?.AttackRoll), ["process"] = id(c.ExecutionProcess),
                ["processContext"] = id(c.ExecutionProcess?.Context), ["ended"] = c.ExecutionProcess?.IsEnded
            }));
            // Rays can reuse a roll. Never merge them by roll or by blueprint.
            row["projectiles"] = new JArray(projectiles.Select(p => new JObject
            {
                ["projectile"] = id(p), ["weapon"] = p.IsFromWeapon, ["roll"] = id(p.AttackRoll),
                ["result"] = p.AttackResult.ToString(), ["target"] = id(p.Target?.Unit),
                ["isHitFlag"] = p.IsHit, ["cleared"] = p.Cleared
            }));
            row["damageEvents"] = new JArray(damage.Select(d => new JObject
            {
                ["event"] = id(d.Rule), ["projectile"] = id(d.Rule.Projectile),
                ["roll"] = id(d.Rule.AttackRoll), ["ability"] = d.Rule.SourceAbility?.AssetGuid,
                ["hpBefore"] = d.Before, ["hpAfter"] = d.After, ["damage"] = d.Rule.Damage
            }));
        }
    }
}
