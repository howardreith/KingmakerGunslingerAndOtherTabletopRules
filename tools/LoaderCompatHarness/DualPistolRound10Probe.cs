using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Owner review after round 8: a full attack's automatic free Lightning Reload (loose ammunition with Rapid Reload)
    /// whose holster reaction is held while Use Paper Cartridges is switched on, against an otherwise identical control.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> DualPistolDefects8()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["defects8"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (bool toggle in new[] { true, false })
                    foreach (object w in Round2Step("fullAttackLightningAmmunition-" + (toggle ? "paperOn" : "control"), rows,
                        () => R10FullAttackLightningAmmunition(from, to, rows, toggle))) yield return w;
            }
            finally
            {
                _holdHolster = false;
                Restore(silenced);
            }
        }

        private IEnumerable<object> R10FullAttackLightningAmmunition(Vector3 from, Vector3 to, JObject rows, bool toggle)
        {
            var row = new JObject();
            rows["fullAttackLightningAmmunition-" + (toggle ? "paperOn" : "control")] = row;
            row["fixture"] = "a full attack by a level-1 Gunslinger (grit) with an empty main pistol A and a loaded off-hand pistol B, Rapid Reload " +
                "(early pistol), Gun Twirling and Quick Draw, Lightning Reload granted, Reload Firearm auto-use on, paper mode off (loose ammunition: the " +
                "ordinary reload is a move action, Lightning Reload is free), 4 powder, 4 balls and 4 paper cartridges, an adjacent Combat Reflexes foe as " +
                "the target; the first shot's free Lightning Reload holsters B and that reaction is held (dispatch tick prefix); " +
                (toggle ? "Use Paper Cartridges is switched on" : "nothing changes (control)") + "; then the reaction is released.";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = R9LightningActor("R10FullAttackAmmunition", from, out UnitEntityData foe, out ItemEntityWeapon a, out ItemEntityWeapon b,
                out BlueprintAbility ability, out BlueprintBuff used);
            AddFeat(actor, RapidReloadPistolChoice);
            AutoUseReload(actor);
            PaperMode(actor, false);
            actor.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(actor);
            var ammunition = new AmmunitionScope();
            var onActor = new RollCounter { Attacker = foe, Target = actor };
            IDisposable subscription = EventBus.Subscribe(onActor);
            var log = new ProductLogTap("dual.", "lightning", "reload");
            try
            {
                ammunition.Exactly(4, 4, 4);
                SetRounds(a, false);
                SetRounds(b, true);
                foreach (object w in Engage(actor, foe)) yield return w;
                yield return GameSeconds(0.2);
                row["foeBefore"] = FoeBudget(foe);
                row["ammunitionBefore"] = ammunition.Counts();
                int before = observer.Shots.Count;
                HoldDispatch(false);
                _holdHolster = true;
                actor.CombatState.Cooldown.StandardAction = 0f; actor.CombatState.Cooldown.MoveAction = 0f;
                var attack = new UnitAttack(foe);
                attack.IgnoreCooldown(null);
                actor.Commands.Run(attack);
                bool held = false;
                yield return Until("the full attack's holster reservation", () =>
                {
                    if (HolsterPending()) { held = true; return true; }
                    return attack.IsFinished;
                }, 30);
                row["holsterReactionHeld"] = held;
                row["isFullAttack"] = attack.IsFullAttack;
                row["reactionsOnActorWhileHeld"] = onActor.Count;
                if (toggle && held) PaperMode(actor, true);
                row["paperModeWhenReleased"] = toggle && held;
                _holdHolster = false;
                double started = Now();
                yield return Until("full attack", () => attack.IsFinished || Now() > started + 20, 40);
                yield return GameSeconds(1.0);
                row["result"] = attack.Result.ToString();
                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["weapon"] = Which(actor, s.Key.Weapon, a, b) ?? "other", ["result"] = s.Key.Result.ToString() }));
                row["reactionsOnActor"] = onActor.Count;
                row["foeAfter"] = FoeBudget(foe);
                row["a"] = Loaded(a);
                row["b"] = Loaded(b);
                row["lightningAllowanceUsed"] = OnUnit(actor, used) != null;
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                _holdHolster = false;
                PaperMode(actor, false);
                log.Dispose();
                subscription.Dispose();
                ammunition.Dispose();
                observer.Shooters.Remove(actor);
                if (b.HoldingSlot != null) b.HoldingSlot.RemoveItem(false);
                if (b.Collection != null) b.Collection.Remove(b);
            }
            ReleaseWitness(actor, foe);
        }
    }
}
