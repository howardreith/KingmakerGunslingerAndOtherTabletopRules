using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Cancel and recovery of a dual-pistol full attack (R1-F5, owner round 3 checklist), each from the first shot's attack
    /// roll: a player move order (the native route a click takes: the running attack is marked to interrupt as soon as
    /// possible), the actor killed, the target moved out of reach, the off-hand pistol replaced by an identical one, real
    /// time switched to turn-based; and a move order while the first attack waits for its holster reaction. After each,
    /// both items, chambers, ammunition, the command's end and the next ordinary single attack are recorded.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> DualPistolCancel()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["cancel"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (string mode in new[] { "player-move-after-first-shot", "actor-killed-after-first-shot", "target-out-of-reach-after-first-shot",
                    "off-hand-identical-replacement-after-first-shot", "turn-based-switch-after-first-shot", "player-move-while-reaction-pending" })
                    foreach (object w in Round2Step(mode, rows, () => CancelCase(mode, from, to, rows))) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private IEnumerable<object> CancelCase(string mode, Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows[mode] = row;
            Game.Instance.IsPaused = true;
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            bool wasTurnBased = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            UnitEntityData actor = DualWitness("CancelWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            bool pending = mode == "player-move-while-reaction-pending";
            UnitEntityData foe = pending ? ThreateningFoe(actor, from + Vector3.forward * 1.3f, true) : null;
            var ammunition = new AmmunitionScope();
            ItemEntityWeapon replacement = null;
            try
            {
                actor.Descriptor.Stats.HitPoints.AddModifier(500, (Kingmaker.Blueprints.GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                if (pending)
                {
                    HandlingFeats(actor);
                    AddFeat(actor, RapidReloadPistolChoice);
                    PaperMode(actor, true);
                    AutoUseReload(actor);
                    ammunition.Exactly(0, 0, 6);
                    SetRounds(primary, false);
                    SetRounds(secondary, true);
                    foreach (object w in Engage(actor, foe)) yield return w;
                }
                else
                {
                    ammunition.Exactly(4, 4, 0);
                    SetRounds(primary, true);
                    SetRounds(secondary, true);
                }
                row["primaryId"] = ItemIdentity(primary);
                row["secondaryId"] = ItemIdentity(secondary);
                row["before"] = Pair(primary, secondary);
                Fight(actor, target);
                yield return GameSeconds(0.3);
                int before = observer.Shots.Count;
                int foeRolls = 0;
                var counter = foe == null ? null : new RollCounter { Attacker = foe, Target = actor };
                IDisposable subscription = counter == null ? null : Kingmaker.PubSubSystem.EventBus.Subscribe(counter);
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                var command = new UnitAttack(target) { ForceFullAttack = true };
                actor.Commands.Run(command);
                bool acted = false;
                Vector3 away = actor.Position - (to - from).normalized * 3f;
                if (pending)
                {
                    // The first attack is waiting for the holster reaction: the player orders a move.
                    for (int f = 0; f < 3; f++) yield return null;
                    row["pendingWhenCancelled"] = observer.Shots.Count == before;
                    actor.Commands.Run(new UnitMoveTo(away, 0.3f));
                    acted = true;
                }
                double started = Now();
                float realStarted = Time.realtimeSinceStartup;
                yield return Until(mode, () =>
                {
                    if (!acted && observer.Shots.Count > before)
                    {
                        acted = true;
                        if (mode == "player-move-after-first-shot") actor.Commands.Run(new UnitMoveTo(away, 0.3f));
                        else if (mode == "actor-killed-after-first-shot")
                        {
                            actor.Descriptor.State.Immortality.Release();
                            actor.Descriptor.Damage = actor.Descriptor.Stats.HitPoints.ModifiedValue + actor.Descriptor.Stats.Constitution.ModifiedValue + 100;
                        }
                        else if (mode == "target-out-of-reach-after-first-shot") target.Position = target.Position + (to - from).normalized * 40f;
                        else if (mode == "off-hand-identical-replacement-after-first-shot")
                        {
                            actor.Body.SecondaryHand.RemoveItem(false);
                            replacement = new ItemEntityWeapon(Firearm("Pistol"));
                            actor.Body.SecondaryHand.InsertItem(replacement);
                            SetRounds(replacement, true);
                        }
                        else if (mode == "turn-based-switch-after-first-shot")
                        {
                            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                            controller.Activate();
                        }
                    }
                    return command.IsFinished || Now() > started + 12d || Time.realtimeSinceStartup > realStarted + 15f;
                }, 60);
                if (mode == "turn-based-switch-after-first-shot") { for (int f = 0; f < 30; f++) yield return null; }
                else yield return GameSeconds(1.5);
                if (counter != null) { foeRolls = counter.Count; subscription.Dispose(); }
                row["commandResult"] = command.Result.ToString();
                row["commandFinished"] = command.IsFinished;
                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject
                {
                    ["hand"] = Hand(actor, s.Key.Weapon) ?? (ReferenceEquals(s.Key.Weapon, secondary) ? "secondary(original, removed)" : "other"),
                    ["result"] = s.Key.Result.ToString()
                }));
                row["after"] = Pair(primary, secondary);
                row["replacementAfter"] = replacement == null ? null : FullState(replacement);
                row["replacementId"] = replacement == null ? null : ItemIdentity(replacement);
                row["originalSecondaryOwned"] = secondary.Wielder != null || Game.Instance.Player.Inventory.Contains(secondary);
                row["ammunitionAfter"] = ammunition.Counts();
                row["foeReactions"] = foe == null ? (JToken)null : foeRolls;
                row["turnBasedNow"] = CombatController.IsInTurnBasedCombat();
                row["actorDead"] = actor.Descriptor.State.IsDead;
                row["actorCommandsIdle"] = !actor.Commands.Raw.Any(c => c != null && !c.IsFinished && !(c is UnitMoveTo));
                if (mode == "turn-based-switch-after-first-shot")
                {
                    SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasTurnBased;
                    controller.Activate();
                    actor.CombatState.LeaveCombat();
                    target.CombatState.LeaveCombat();
                    game.Player.UpdateIsInCombat();
                    yield return GameSeconds(0.5);
                    row["turnBasedRestored"] = !CombatController.IsInTurnBasedCombat();
                }
                // The next ordinary action: a single attack with a loaded pistol.
                if (!actor.Descriptor.State.IsDead)
                {
                    if (mode == "target-out-of-reach-after-first-shot") target.Position = to;
                    foreach (var unit in new[] { actor }) unit.Commands.InterruptAll(true);
                    yield return GameSeconds(0.5);
                    SetRounds(primary, true);
                    var next = new JObject();
                    row["nextSingleAttack"] = next;
                    Fight(actor, target);
                    foreach (object w in SingleShot(actor, target, next)) yield return w;
                }
            }
            finally
            {
                ammunition.Dispose();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasTurnBased;
                if (replacement != null && replacement.Wielder == null) replacement.Dispose();
            }
            if (foe != null) { RemoveWitness(foe); spawned.Remove(foe); observer.Units.Remove(foe); }
            ReleaseWitness(actor, target);
        }
    }
}
