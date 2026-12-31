using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Known issue S04-B, observed in real time with the game's own animation: what a full attack does with its remaining
    /// attacks when the target dies, and what follows by itself. The same cases are run with a native longbow, so that the
    /// base game's behavior is on record beside the pistol's.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class KillCase
        {
            internal string Name;
            internal bool Bow, SecondEnemy = true, Kill = true, ByAlly, WatchOn, Misfire;
        }

        private sealed class KillWatch : IGlobalRulebookHandler<RuleAttackRoll>
        {
            internal UnitEntityData Actor;
            internal Action<RuleAttackRoll> Rolled;
            public void OnEventAboutToTrigger(RuleAttackRoll evt) { }
            public void OnEventDidTrigger(RuleAttackRoll evt) { if (ReferenceEquals(evt.Initiator, Actor)) Rolled(evt); }
        }

        private IEnumerator<object> RealTimeKill()
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["realTimeKill"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (KillCase item in new[]
                {
                    new KillCase { Name = "pistol, target survives", Kill = false },
                    new KillCase { Name = "pistol, target dies, second enemy" },
                    new KillCase { Name = "pistol, target dies, nobody else", SecondEnemy = false },
                    new KillCase { Name = "pistol, killed during the reload, second enemy", ByAlly = true },
                    new KillCase { Name = "pistol, target dies, next attacks on their own", WatchOn = true },
                    new KillCase { Name = "pistol, breaks, Quick Clear, next attacks on their own", WatchOn = true, Misfire = true },
                    new KillCase { Name = "longbow, target dies, second enemy", Bow = true },
                    new KillCase { Name = "longbow, target dies, next attacks on their own", Bow = true, WatchOn = true }
                })
                {
                    KillCase one = item;
                    foreach (object wait in Round2Step(one.Name, rows, () => RealTimeKillCase(one, from, to, rows))) yield return wait;
                    Expect(rows[one.Name + "Fault"] == null, one.Name + ": " + rows[one.Name + "Fault"]);
                }
            }
            finally { Restore(silenced); }
        }

        private static void KillNow(UnitEntityData unit)
        {
            unit.Descriptor.State.Immortality.Release();
            unit.Descriptor.Damage = unit.Descriptor.Stats.HitPoints.ModifiedValue + unit.Descriptor.Stats.Constitution.ModifiedValue + 100;
        }

        private IEnumerable<object> RealTimeKillCase(KillCase item, Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows[item.Name] = row;
            UnitEntityData actor = DualWitness("RealTimeKill", from, to, out UnitEntityData first, out ItemEntityWeapon weapon, out ItemEntityWeapon spare, 11);
            actor.Body.SecondaryHand.RemoveItem(false);
            spare.Dispose();
            UnitEntityData second = null;
            var ammunition = new AmmunitionScope();
            var log = new ProductLogTap("[reload]");
            var watch = new KillWatch { Actor = actor };
            IDisposable watching = EventBus.Subscribe(watch);
            var rolls = new JArray();
            row["rolls"] = rolls;
            try
            {
                if (item.SecondEnemy)
                {
                    Vector3 side = Vector3.Cross((to - from).normalized, Vector3.up).normalized;
                    second = SpawnHostile(actor, first.Position + side * 1.6f);
                    second.IsBrainActive = false;
                    second.Descriptor.State.AddCondition(UnitCondition.CantMove);
                }
                AddFeat(actor, RapidReloadPistolChoice);
                PaperMode(actor, true);
                ammunition.Exactly(0, 0, 20);
                if (item.Bow)
                {
                    actor.AutoUseAbility = null;
                    actor.Body.PrimaryHand.RemoveItem(false);
                    weapon.Dispose();
                    weapon = Equip(actor, ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Where(value => value.name == "StandardLongbow").Single());
                }
                else
                {
                    AutoUseReload(actor);
                    SetRounds(weapon, true);
                }
                yield return GameSeconds(0.3);
                Fight(actor, first);
                if (second != null) Fight(actor, second);
                Game.Instance.Player.UpdateIsInCombat();
                yield return GameSeconds(0.3);
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                actor.IsBrainActive = false;
                actor.Commands.InterruptAll(true);
                var command = new UnitAttack(first) { ForceFullAttack = true };
                double started = Now(), killAt = -1d, clearAt = -1d;
                bool cleared = false;
                watch.Rolled = roll =>
                {
                    UnitCommand owner = actor.Commands.Standard;
                    rolls.Add(new JObject
                    {
                        ["seconds"] = Math.Round(Now() - started, 2), ["target"] = ReferenceEquals(roll.Target, first) ? "first" : ReferenceEquals(roll.Target, second) ? "second" : "other",
                        ["natural"] = (int)roll.Roll, ["order"] = ReferenceEquals(owner, command) ? "the order" : owner == null ? "none" : owner.GetType().Name + " " + owner.GetHashCode(),
                        ["firstDead"] = first.Descriptor.State.IsDead
                    });
                    if (rolls.Count == 1 && item.Kill) killAt = item.ByAlly ? Now() + 0.15d : Now();
                    // Never a chance misfire: only the case that wants one gets a natural 1, on its second shot.
                    if (!item.Bow) QueueNatural(item.Misfire && rolls.Count == 1 ? 1 : 12);
                };
                if (!item.Bow) QueueNatural(12);
                actor.Commands.Run(command);
                double until = item.WatchOn ? 20d : 9d;
                bool brainOn = false, killed = false;
                double? ended = null;
                yield return Until(item.Name, () =>
                {
                    if (!killed && killAt >= 0d && Now() >= killAt && (item.Kill && !item.Misfire || rolls.Count > 1)) { KillNow(first); killed = true; row["killedAt"] = Math.Round(Now() - started, 2); }
                    if (command.IsFinished && ended == null) { ended = Now() - started; row["orderEndedAt"] = Math.Round(ended.Value, 2); row["orderResult"] = command.Result.ToString(); row["rollsWhenOrderEnded"] = rolls.Count; }
                    if (item.Misfire && !cleared && command.IsFinished && killed)
                    {
                        if (clearAt < 0d) clearAt = Now() + 6.5d;
                        else if (Now() >= clearAt)
                        {
                            cleared = true;
                            row["brokenBeforeClear"] = FullState(weapon);
                            actor.Commands.Run(new UnitUseAbility(new Kingmaker.UnitLogic.Abilities.AbilityData(actor.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>("quickClear"))),
                                new Kingmaker.Utility.TargetWrapper(actor)));
                            row["quickClearAt"] = Math.Round(Now() - started, 2);
                        }
                    }
                    // The party AI takes over once nothing more is asked of it; an order in progress is never touched.
                    if (item.WatchOn && !brainOn && command.IsFinished && (!item.Misfire || cleared)) { actor.IsBrainActive = true; brainOn = true; }
                    return Now() > started + until + (item.Misfire ? 10d : 0d);
                }, 90);
                row["weaponAfter"] = item.Bow ? weapon.Blueprint.name : (JToken)FullState(weapon);
                row["cartridgesLeft"] = item.Bow ? null : ammunition.Counts()["paperCartridges"];
                row["plannedAttacks"] = command.AllAttacks == null ? 0 : command.AllAttacks.Count;
                row["productLog"] = log.Lines;
                int atFirst = rolls.Count(roll => (string)roll["target"] == "first"), atSecond = rolls.Count(roll => (string)roll["target"] == "second"),
                    withOrder = rolls.Count(roll => (string)roll["order"] == "the order");
                row["summary"] = "at first " + atFirst + ", at second " + atSecond + ", within the order " + withOrder;
                Expect(rolls.Count > 0 && (int)row["plannedAttacks"] >= 3, item.Name + ": the order did not start with three attacks");
                Expect(!item.Kill || killed && first.Descriptor.State.IsDead, item.Name + ": the first target did not die");
            }
            finally
            {
                watching.Dispose();
                CancelNatural();
                log.Dispose();
                ammunition.Dispose();
                actor.IsBrainActive = false;
                actor.Commands.InterruptAll(true);
                if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false);
                weapon.Dispose();
                foreach (UnitEntityData unit in new[] { actor, first, second }) if (unit != null) unit.CombatState.LeaveCombat();
                Game.Instance.Player.UpdateIsInCombat();
                if (second != null) { observer.Units.Remove(second); RemoveWitness(second); spawned.Remove(second); }
                ReleaseWitness(actor, first);
            }
            yield return GameSeconds(0.3);
        }
    }
}
