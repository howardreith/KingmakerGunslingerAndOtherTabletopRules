using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Independence and lifecycle of two pistols in one native full attack: Broken/healthy and Wrecked/healthy pairs, a
    /// misfire on the first shot, the target dying after the first shot, a stunned actor, cancellation after the first
    /// shot, and the off-hand pistol removed mid-sequence. Records each shot's hand and bonus, each pistol's state after
    /// and the command's end, so a duplicated shot, a transferred attack, a lost item or a stuck command is visible.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private static object StateOf(int rounds, string condition)
        {
            Type stateType = Product("KingmakerGunslinger.Firearms.FirearmState");
            object cond = Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), condition);
            object lead = ProductStatic("KingmakerGunslinger.Firearms.FirearmStateTokenCatalog", "DiagnosticLeadBall");
            object schema = stateType.GetField("CurrentSchemaVersion", Any).GetValue(null);
            return stateType.GetConstructors(Any).Single(c => c.GetParameters().Length == 4)
                .Invoke(new[] { schema, rounds, rounds > 0 ? lead : null, cond });
        }

        private sealed class LifecycleCase
        {
            internal string Name;
            internal int PrimaryRounds = 1, SecondaryRounds = 1;
            internal string PrimaryCondition = "Normal", SecondaryCondition = "Normal";
            internal int? FirstNatural;
            internal bool KillAfterFirst, Stunned, CancelAfterFirst, RemoveOffHandAfterFirst;
        }

        private IEnumerator<object> DualPistolLifecycle()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var cases = new[]
            {
                new LifecycleCase { Name = "broken-primary-healthy-off-hand", PrimaryCondition = "Broken" },
                new LifecycleCase { Name = "wrecked-primary-healthy-off-hand", PrimaryCondition = "Wrecked", PrimaryRounds = 0 },
                new LifecycleCase { Name = "misfire-on-first-shot", FirstNatural = 1 },
                new LifecycleCase { Name = "target-dies-after-first-shot", KillAfterFirst = true },
                new LifecycleCase { Name = "stunned-actor", Stunned = true },
                new LifecycleCase { Name = "cancel-after-first-shot", CancelAfterFirst = true },
                new LifecycleCase { Name = "off-hand-removed-after-first-shot", RemoveOffHandAfterFirst = true }
            };
            var rows = new JObject();
            Record["lifecycle"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (LifecycleCase item in cases)
                {
                    var row = new JObject();
                    rows[item.Name] = row;
                    foreach (object w in LifecycleRun(item, from, to, row)) yield return w;
                }
            }
            finally
            {
                Restore(silenced);
            }
        }

        private IEnumerable<object> LifecycleRun(LifecycleCase item, Vector3 from, Vector3 to, JObject row)
        {
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("LifecycleWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            try
            {
                SetState(primary, StateOf(item.PrimaryRounds, item.PrimaryCondition));
                SetState(secondary, StateOf(item.SecondaryRounds, item.SecondaryCondition));
                if (item.KillAfterFirst) target.Descriptor.State.Immortality.Release();
                row["before"] = new JObject { ["primary"] = FullState(primary), ["secondary"] = FullState(secondary) };
                if (item.Stunned) actor.Descriptor.State.AddCondition(UnitCondition.Stunned);
                yield return GameSeconds(0.3);
                int before = observer.Shots.Count;
                if (item.FirstNatural.HasValue) QueueNatural(item.FirstNatural.Value);
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                var command = new UnitAttack(target);
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                bool acted = false;
                double started = Now();
                yield return Until(item.Name, () =>
                {
                    if (!acted && observer.Shots.Count > before)
                    {
                        acted = true;
                        CancelNatural();
                        if (item.CancelAfterFirst) actor.Commands.InterruptAll(true);
                        if (item.RemoveOffHandAfterFirst) actor.Body.SecondaryHand.RemoveItem(false);
                        if (item.KillAfterFirst)
                        {
                            // Lethal damage beyond the witness buffer; the native life controller resolves the death.
                            target.Descriptor.Damage = target.Descriptor.Stats.HitPoints.ModifiedValue +
                                target.Descriptor.Stats.Constitution.ModifiedValue + 100;
                            row["lethalDamageApplied"] = target.Descriptor.Damage;
                        }
                    }
                    return command.IsFinished || Now() > started + 10d;
                }, 60);
                CancelNatural();
                yield return GameSeconds(0.5);
                row["commandStarted"] = command.IsStarted;
                row["commandFinished"] = command.IsFinished;
                row["commandResult"] = command.Result.ToString();
                row["plannedAttacks"] = new JArray(command.AllAttacks.Select(a => a.Hand == actor.Body.PrimaryHand ? "primary" : "secondary"));
                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject
                {
                    ["hand"] = Hand(actor, s.Key.Weapon) ?? (ReferenceEquals(s.Key.Weapon, secondary) ? "secondary(removed)" : "other"),
                    ["item"] = s.Key.Weapon == null ? null : s.Key.Weapon.Blueprint.name,
                    ["attackBonusWithoutAdditional100"] = s.Key.AttackBonus - 100,
                    ["natural"] = s.Key.Roll.ToString(),
                    ["result"] = s.Key.Result.ToString()
                }));
                row["after"] = new JObject { ["primary"] = FullState(primary), ["secondary"] = FullState(secondary) };
                row["secondaryStillOwned"] = secondary.Wielder != null || Game.Instance.Player.Inventory.Contains(secondary);
                row["targetDead"] = target.Descriptor.State.IsDead;
                row["actorCommandsIdle"] = !actor.Commands.Raw.Any(c => c != null && !c.IsFinished);
            }
            finally
            {
                CancelNatural();
                actor.Descriptor.State.RemoveCondition(UnitCondition.Stunned);
                if (secondary.Wielder == null && !Game.Instance.Player.Inventory.Contains(secondary)) secondary.Dispose();
            }
            ReleaseWitness(actor, target);
        }
    }
}
