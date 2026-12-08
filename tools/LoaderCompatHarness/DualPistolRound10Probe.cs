using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Owner review after round 8: a full attack's automatic free Lightning Reload (loose ammunition with Rapid Reload)
    /// whose holster reaction is held while Use Paper Cartridges is switched on; the same with the ammunition switched
    /// back to loose while the ordinary reload's loading reaction is held; and an otherwise identical control. Every
    /// reaction is recorded in order with what the product reserved it for.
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
                foreach (string mode in new[] { "paperOn", "paperOnThenLoose", "control" })
                    foreach (object w in Round2Step("fullAttackLightningAmmunition-" + mode, rows,
                        () => R10FullAttackLightningAmmunition(from, to, rows, mode))) yield return w;
            }
            finally
            {
                _holdHolster = false;
                _holdLoading = false;
                Restore(silenced);
            }
        }

        /// <summary>
        /// R9-F1: a resolved holster applies only to the attack that provoked it. A level-6 full attack (main pistol A empty,
        /// off-hand pistol B loaded; primary, off-hand, primary): A's first free Lightning Reload holsters B and that
        /// reaction is held; all ammunition is removed while it is held, so the reload is abandoned and A's attack skipped;
        /// B fires; the ammunition is restored once B's shot is seen; A's later attack then needs Lightning Reload again.
        /// Control: the same-attack switch-back (Defects8 paperOnThenLoose) at level 6.
        /// </summary>
        private IEnumerator<object> DualPistolDefects9()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["defects9"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (object w in Round2Step("laterAttackAfterOffHandShot", rows, () => R11LaterAttackHolster(from, rows))) yield return w;
                foreach (object w in Round2Step("fullAttackLightningAmmunition-paperOnThenLoose-level6", rows,
                    () => R10FullAttackLightningAmmunition(from, to, rows, "paperOnThenLoose", 6))) yield return w;
            }
            finally
            {
                _holdHolster = false;
                _holdLoading = false;
                Restore(silenced);
            }
        }

        private IEnumerable<object> R11LaterAttackHolster(Vector3 from, JObject rows)
        {
            var row = new JObject();
            rows["laterAttackAfterOffHandShot"] = row;
            row["fixture"] = "a full attack by a level-6 Gunslinger (base attack bonus 6: primary, off-hand, primary) with an empty main pistol A and a " +
                "loaded off-hand pistol B, Rapid Reload (early pistol), Gun Twirling, Quick Draw, Lightning Reload, Reload Firearm auto-use on, loose " +
                "ammunition, an adjacent Combat Reflexes foe as the target; A's first free Lightning Reload holsters B and that reaction is held; all " +
                "ammunition is removed while it is held (the reload is abandoned and A's first attack skipped); B fires; the ammunition (4/4/4) is " +
                "restored inside B's attack rule (before the attack's look-ahead); A's later attack then needs Lightning Reload with B still in the off hand.";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = R9LightningActor("R11LaterAttackHolster", from, out UnitEntityData foe, out ItemEntityWeapon a, out ItemEntityWeapon b,
                out BlueprintAbility ability, out BlueprintBuff used, 6);
            // The foe must survive B's hit to keep threatening the actor for A's later attack.
            foe.Descriptor.Stats.HitPoints.AddModifier(500, (Kingmaker.Blueprints.GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
            AddFeat(actor, RapidReloadPistolChoice);
            AutoUseReload(actor);
            PaperMode(actor, false);
            actor.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(actor);
            var ammunition = new AmmunitionScope();
            var timeline = new RollTimeline { Attacker = foe, Target = actor };
            IDisposable subscription = EventBus.Subscribe(timeline);
            var reservations = new JArray();
            var seen = new HashSet<object>();
            var markers = new JArray();
            var log = new ProductLogTap("dual.");
            var restoreOnB = new OnWeaponAttack { Weapon = b };
            restoreOnB.Then = () =>
            {
                row["atBAttack"] = new JObject
                {
                    ["actorEngaged"] = actor.CombatState.IsEngaged,
                    ["foeHitPointsLeft"] = foe.HPLeft,
                    ["foeConscious"] = foe.Descriptor.State.IsConscious,
                    ["foeDead"] = foe.Descriptor.State.IsDead
                };
                ammunition.Exactly(4, 4, 4);
                markers.Add(new JObject { ["t"] = Math.Round(NowSeconds(), 2), ["event"] = "B's attack resolved; ammunition restored (4/4/4) inside its rule" });
            };
            IDisposable restoreSubscription = EventBus.Subscribe(restoreOnB);
            try
            {
                ammunition.Exactly(4, 4, 4);
                SetRounds(a, false);
                SetRounds(b, true);
                foreach (object w in Engage(actor, foe)) yield return w;
                yield return GameSeconds(0.2);
                row["foeBefore"] = FoeBudget(foe);
                int rollsBefore = timeline.Rolls.Count;
                int before = observer.Shots.Count;
                HoldDispatch(false);
                _holdHolster = true;
                actor.CombatState.Cooldown.StandardAction = 0f; actor.CombatState.Cooldown.MoveAction = 0f;
                var attack = new UnitAttack(foe);
                attack.IgnoreCooldown(null);
                markers.Add(new JObject { ["t"] = Math.Round(NowSeconds(), 2), ["event"] = "full attack ordered" });
                actor.Commands.Run(attack);
                bool held = false;
                yield return Until("the first holster reservation", () =>
                {
                    TrackReservations(reservations, seen);
                    if (HolsterPending()) { held = true; return true; }
                    return attack.IsFinished;
                }, 30);
                row["firstHolsterHeld"] = held;
                row["isFullAttack"] = attack.IsFullAttack;
                row["plannedAttacks"] = attack.AllAttacks == null ? null : new JArray(attack.AllAttacks.Select(h => Which(actor, h.Weapon, a, b) ?? "other"));
                if (held) ammunition.Exactly(0, 0, 0);
                markers.Add(new JObject { ["t"] = Math.Round(NowSeconds(), 2), ["event"] = "all ammunition removed; holster released" });
                _holdHolster = false;
                double started = Now();
                yield return Until("the full attack", () =>
                {
                    TrackReservations(reservations, seen);
                    return attack.IsFinished || Now() > started + 25;
                }, 50);
                row["ammunitionRestoredOnB"] = restoreOnB.Fired;
                row["atEnd"] = new JObject { ["actorEngaged"] = actor.CombatState.IsEngaged, ["foeHitPointsLeft"] = foe.HPLeft, ["foeConscious"] = foe.Descriptor.State.IsConscious };
                yield return GameSeconds(1.0);
                markers.Add(new JObject { ["t"] = Math.Round(NowSeconds(), 2), ["event"] = "attack finished (+1 s)" });
                row["result"] = attack.Result.ToString();
                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["weapon"] = Which(actor, s.Key.Weapon, a, b) ?? "other", ["result"] = s.Key.Result.ToString() }));
                row["foeRollsOnActor"] = new JArray(timeline.Rolls.Skip(rollsBefore));
                row["reservations"] = reservations;
                row["markers"] = markers;
                row["foeAfter"] = FoeBudget(foe);
                row["a"] = Loaded(a);
                row["b"] = Loaded(b);
                row["offHandAtEnd"] = Which(actor, actor.Body.SecondaryHand.MaybeItem as ItemEntityWeapon, a, b) ?? "other";
                row["lightningAllowanceUsed"] = OnUnit(actor, used) != null;
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                _holdHolster = false;
                restoreSubscription.Dispose();
                log.Dispose();
                subscription.Dispose();
                ammunition.Dispose();
                observer.Shooters.Remove(actor);
                if (b.HoldingSlot != null) b.HoldingSlot.RemoveItem(false);
                if (b.Collection != null) b.Collection.Remove(b);
            }
            ReleaseWitness(actor, foe);
        }

        /// <summary>Runs an action once, inside the rule, when the given weapon's attack resolves (before the attack's look-ahead).</summary>
        private sealed class OnWeaponAttack : IGlobalRulebookHandler<RuleAttackWithWeapon>
        {
            internal ItemEntityWeapon Weapon;
            internal Action Then;
            internal bool Fired;
            public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
            public void OnEventDidTrigger(RuleAttackWithWeapon evt)
            {
                if (Fired || evt == null || !ReferenceEquals(evt.Weapon, Weapon)) return;
                Fired = true;
                Then();
            }
        }

        /// <summary>Each attack roll the foe makes against the actor, in order, with the game time and whether it is an attack of opportunity.</summary>
        private sealed class RollTimeline : IGlobalRulebookHandler<RuleAttackWithWeapon>
        {
            internal UnitEntityData Attacker, Target;
            internal readonly JArray Rolls = new JArray();
            public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
            public void OnEventDidTrigger(RuleAttackWithWeapon evt)
            {
                if (evt == null || evt.Initiator != Attacker || evt.Target != Target) return;
                var field = typeof(RuleAttackWithWeapon).GetField("IsAttackOfOpportunity");
                var property = typeof(RuleAttackWithWeapon).GetProperty("IsAttackOfOpportunity");
                object aoo = field != null ? field.GetValue(evt) : property != null ? property.GetValue(evt, null) : null;
                Rolls.Add(new JObject { ["t"] = Math.Round(NowSeconds(), 2), ["attackOfOpportunity"] = aoo == null ? null : JToken.FromObject(aoo) });
            }
        }

        private static double NowSeconds()
        {
            var game = Game.Instance;
            return game == null || game.TimeController == null ? 0 : game.TimeController.GameTime.TotalSeconds;
        }

        /// <summary>New product handling reservations (holster or loading), recorded once each in the order they appear.</summary>
        private static void TrackReservations(JArray into, HashSet<object> seen)
        {
            var pending = Product(ProvocationType).GetField("Pending", Any).GetValue(null) as System.Collections.IEnumerable;
            if (pending == null) return;
            foreach (object entry in pending)
            {
                if (!seen.Add(entry)) continue;
                into.Add(new JObject { ["t"] = Math.Round(NowSeconds(), 2), ["action"] = Convert.ToString(entry.GetType().GetField("Action", Any).GetValue(entry)) });
            }
        }

        private IEnumerable<object> R10FullAttackLightningAmmunition(Vector3 from, Vector3 to, JObject rows, string mode, int levels = 1)
        {
            var row = new JObject();
            rows["fullAttackLightningAmmunition-" + mode + (levels == 1 ? "" : "-level" + levels)] = row;
            bool paperOn = mode != "control", backToLoose = mode == "paperOnThenLoose";
            row["fixture"] = "a full attack by a level-1 Gunslinger (grit) with an empty main pistol A and a loaded off-hand pistol B, Rapid Reload " +
                "(early pistol), Gun Twirling and Quick Draw, Lightning Reload granted, Reload Firearm auto-use on, paper mode off (loose ammunition: the " +
                "ordinary reload is a move action, Lightning Reload is free), 4 powder, 4 balls and 4 paper cartridges, an adjacent Combat Reflexes foe as " +
                "the target; the first shot's free Lightning Reload holsters B and that reaction is held (dispatch tick prefix); " +
                (paperOn ? "Use Paper Cartridges is switched on; then the reaction is released" : "nothing changes (control); then the reaction is released") +
                (backToLoose ? "; the ordinary reload's loading reaction is then held, Use Paper Cartridges switched off again (both pistols unchanged), and released" : "") + ".";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = R9LightningActor("R10FullAttackAmmunition", from, out UnitEntityData foe, out ItemEntityWeapon a, out ItemEntityWeapon b,
                out BlueprintAbility ability, out BlueprintBuff used, levels);
            row["levels"] = levels;
            AddFeat(actor, RapidReloadPistolChoice);
            AutoUseReload(actor);
            PaperMode(actor, false);
            actor.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(actor);
            var ammunition = new AmmunitionScope();
            var timeline = new RollTimeline { Attacker = foe, Target = actor };
            IDisposable subscription = EventBus.Subscribe(timeline);
            var reservations = new JArray();
            var seen = new HashSet<object>();
            var markers = new JArray();
            try
            {
                ammunition.Exactly(4, 4, 4);
                SetRounds(a, false);
                SetRounds(b, true);
                foreach (object w in Engage(actor, foe)) yield return w;
                yield return GameSeconds(0.2);
                row["foeBefore"] = FoeBudget(foe);
                row["ammunitionBefore"] = ammunition.Counts();
                int rollsBefore = timeline.Rolls.Count;
                row["rollsBeforeAttack"] = rollsBefore;
                int before = observer.Shots.Count;
                HoldDispatch(false);
                _holdHolster = true;
                actor.CombatState.Cooldown.StandardAction = 0f; actor.CombatState.Cooldown.MoveAction = 0f;
                var attack = new UnitAttack(foe);
                attack.IgnoreCooldown(null);
                markers.Add(new JObject { ["t"] = Math.Round(NowSeconds(), 2), ["event"] = "full attack ordered" });
                actor.Commands.Run(attack);
                bool held = false;
                yield return Until("the full attack's holster reservation", () =>
                {
                    TrackReservations(reservations, seen);
                    if (HolsterPending()) { held = true; return true; }
                    return attack.IsFinished;
                }, 30);
                row["holsterReactionHeld"] = held;
                row["isFullAttack"] = attack.IsFullAttack;
                row["rollsWhileHolsterHeld"] = timeline.Rolls.Count - rollsBefore;
                if (paperOn && held) PaperMode(actor, true);
                markers.Add(new JObject { ["t"] = Math.Round(NowSeconds(), 2), ["event"] = paperOn ? "paper mode on; holster released" : "holster released" });
                if (backToLoose) _holdLoading = true;
                _holdHolster = false;
                double started = Now();
                if (backToLoose)
                {
                    bool loadingHeld = false;
                    yield return Until("the ordinary reload's loading reservation", () =>
                    {
                        TrackReservations(reservations, seen);
                        if (LoadingPending()) { loadingHeld = true; return true; }
                        return attack.IsFinished || Now() > started + 20;
                    }, 40);
                    row["loadingReactionHeld"] = loadingHeld;
                    row["handsWhenLoadingHeld"] = new JObject
                    {
                        ["main"] = Which(actor, actor.Body.PrimaryHand.MaybeItem as ItemEntityWeapon, a, b) ?? "other",
                        ["off"] = Which(actor, actor.Body.SecondaryHand.MaybeItem as ItemEntityWeapon, a, b) ?? "other"
                    };
                    if (loadingHeld) PaperMode(actor, false);
                    markers.Add(new JObject { ["t"] = Math.Round(NowSeconds(), 2), ["event"] = "paper mode off; loading released" });
                    _holdLoading = false;
                    started = Now();
                }
                yield return Until("full attack", () =>
                {
                    TrackReservations(reservations, seen);
                    return attack.IsFinished || Now() > started + 20;
                }, 40);
                yield return GameSeconds(1.0);
                markers.Add(new JObject { ["t"] = Math.Round(NowSeconds(), 2), ["event"] = "attack finished (+1 s)" });
                row["result"] = attack.Result.ToString();
                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["weapon"] = Which(actor, s.Key.Weapon, a, b) ?? "other", ["result"] = s.Key.Result.ToString() }));
                row["foeRollsOnActor"] = new JArray(timeline.Rolls.Skip(rollsBefore));
                row["reservations"] = reservations;
                row["markers"] = markers;
                row["foeAfter"] = FoeBudget(foe);
                row["a"] = Loaded(a);
                row["b"] = Loaded(b);
                row["lightningAllowanceUsed"] = OnUnit(actor, used) != null;
                row["ammunitionAfter"] = ammunition.Counts();
            }
            finally
            {
                _holdHolster = false;
                _holdLoading = false;
                PaperMode(actor, false);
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
