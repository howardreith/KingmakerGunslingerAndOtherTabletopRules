using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Review round 6: the pistol a holster put away is carried through the loading reaction; a deed ordered with one
    /// pistol keeps it after a second is drawn and selected; a queued reload's price queries keep its ordered price; a
    /// queued order whose pistol was replaced is cancelled before it acts (no action charged); a queued reload does not
    /// cross the dual-revolver exclusion.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> DualPistolDefects6()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["defects6"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (bool replace in new[] { true, false })
                    foreach (object w in Round2Step("holsteredReplaced-" + (replace ? "replaced" : "control"), rows, () => R8HolsterReplaced(from, rows, replace))) yield return w;
                foreach (object w in Round2Step("deadShotSolePistol", rows, () => R8DeadShotSole(from, to, rows))) yield return w;
                foreach (object w in Round2Step("reloadPrice", rows, () => R8ReloadPrice(from, to, rows))) yield return w;
                foreach (bool replace in new[] { true, false })
                    foreach (object w in Round2Step("deadShotStale-" + (replace ? "replaced" : "control"), rows, () => R8DeadShotStale(from, to, rows, replace))) yield return w;
                foreach (bool second in new[] { true, false })
                    foreach (object w in Round2Step("revolverReload-" + (second ? "second-drawn" : "control"), rows, () => R8RevolverReload(from, rows, second))) yield return w;
            }
            finally { Restore(silenced); }
        }

        private IEnumerator<object> DualPistolHolsterReplaced()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["defects6b"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (bool replace in new[] { true, false })
                    foreach (object w in Round2Step("holsteredReplaced-" + (replace ? "replaced" : "control"), rows, () => R8HolsterReplaced(from, rows, replace))) yield return w;
            }
            finally { Restore(silenced); }
        }

        private static JObject R8Cooldowns(UnitEntityData unit)
        {
            return new JObject
            {
                ["standard"] = Math.Round(unit.CombatState.Cooldown.StandardAction, 2), ["move"] = Math.Round(unit.CombatState.Cooldown.MoveAction, 2),
                ["swift"] = Math.Round(unit.CombatState.Cooldown.SwiftAction, 2)
            };
        }

        // ---- R4-F3: the holstered pistol replaced while the loading reaction is held ----

        private IEnumerable<object> R8HolsterReplaced(Vector3 from, JObject rows, bool replace)
        {
            var row = new JObject();
            rows["holsteredReplaced-" + (replace ? "replaced" : "control")] = row;
            row["fixture"] = "a level-1 Gunslinger with an empty early pistol A in the main hand and a loaded early pistol B in the off hand, Rapid Reload " +
                "(pistol), Quick Draw, Gun Twirling and grit, paper mode on (a Free paper reload of A, B put away by the free holster), beside an adjacent " +
                "Combat Reflexes foe. The holster's reaction resolves; the loading step's reaction is then held by an induced dispatch delay (harness " +
                "prefix on the product's reaction-dispatch tick). " + (replace ? "While it is held, B is replaced in the off hand by an identical loaded pistol C." :
                "Nothing changes while it is held (control).") + " Then the reaction is released.";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("R8HolsterReplaced", from, 1, 20);
            actor.IsBrainActive = false;
            UnitEntityData foe = ThreateningFoe(actor, from + Vector3.forward * 1.3f, true);
            ItemEntityWeapon a = Equip(actor, Firearm("Pistol"));
            var b = new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.SecondaryHand.InsertItem(b);
            actor.View.HandsEquipment.UpdateAll();
            HandlingFeats(actor);
            AddFeat(actor, RapidReloadPistolChoice);
            actor.Descriptor.Stats.HitPoints.AddModifier(500, (GameLogicComponent)null, ModifierDescriptor.None);
            var c = new ItemEntityWeapon(Firearm("Pistol"));
            var ammunition = new AmmunitionScope();
            var onActor = new RollCounter { Attacker = foe, Target = actor };
            IDisposable subscription = EventBus.Subscribe(onActor);
            var log = new ProductLogTap("reload", "handling.");
            try
            {
                ammunition.Exactly(4, 4, 4);
                SetRounds(a, false);
                SetRounds(b, true);
                PaperMode(actor, true);
                SelectionToggle(actor).IsOn = false;
                foreach (object w in Engage(actor, foe)) yield return w;
                yield return GameSeconds(0.2);
                row["foeBefore"] = FoeBudget(foe);
                var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                var command = new UnitUseAbility(new AbilityData(actor.Descriptor.Abilities.GetAbility(reload)), new TargetWrapper(actor));
                row["constructedCommandType"] = command.Type.ToString();
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                // The holster's reaction is dispatched normally; the dispatch tick stops itself once the loading step's
                // reservation exists (harness prefix), so that reaction is held before it can be offered.
                HoldDispatch(false);
                _holdLoading = true;
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                bool loadingHeld = false;
                yield return Until("the loading step's reservation", () =>
                {
                    if (LoadingPending()) { loadingHeld = true; return true; }
                    // A Free command finishes as its execution starts; the delivery (and its reactions) runs on.
                    return command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded);
                }, 30);
                row["loadingReactionHeld"] = loadingHeld;
                row["reactionsAfterHolster"] = onActor.Count;
                row["entriesWhenHeld"] = R7Entries();
                if (replace && loadingHeld)
                {
                    actor.Body.SecondaryHand.RemoveItem(false);
                    SetRounds(c, true);
                    actor.Body.SecondaryHand.InsertItem(c);
                    actor.View.HandsEquipment.UpdateAll();
                }
                row["offHandWhenReleased"] = ReferenceEquals(actor.Body.SecondaryHand.MaybeItem, b) ? "B (holstered)" :
                    ReferenceEquals(actor.Body.SecondaryHand.MaybeItem, c) ? "C (replacement)" : "other";
                _holdLoading = false;
                HoldDispatch(false);
                double started = Now();
                yield return Until("reload", () => (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 15, 40);
                yield return GameSeconds(1.0);
                row["result"] = Used(command);
                row["reactionsOnActor"] = onActor.Count;
                row["foeAfter"] = FoeBudget(foe);
                row["a"] = Loaded(a);
                row["b"] = Loaded(b);
                row["c"] = replace ? Loaded(c) : null;
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                _holdLoading = false;
                HoldDispatch(false);
                log.Dispose();
                subscription.Dispose();
                ammunition.Dispose();
                foreach (ItemEntityWeapon item in new[] { b, c })
                {
                    if (item.HoldingSlot != null) item.HoldingSlot.RemoveItem(false);
                    if (item.Collection != null) item.Collection.Remove(item);
                }
            }
            ReleaseWitness(actor, foe);
        }

        // ---- R4-F1: a deed ordered with one pistol, a second drawn and selected before it acts ----

        private IEnumerable<object> R8DeadShotSole(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["deadShotSolePistol"] = row;
            row["fixture"] = "Gunslinger 19 in real-time combat holding one loaded early pistol (off hand empty); Dead Shot is ordered against a target; " +
                "a second loaded early pistol is then drawn into the off hand and Use Off-Hand Pistol is switched on before the order acts; the " +
                "ordinary cooldown applies (no bypass)";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("R8DeadShotSole", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary, 19);
            var deadShot = (BlueprintAbility)Member(Member(ProductStatic(Bootstrap, "GunslingerClass"), "DeadShot"), "Ability");
            var log = new ProductLogTap("dual.");
            try
            {
                actor.Body.SecondaryHand.RemoveItem(false);
                actor.View.HandsEquipment.UpdateAll();
                SetRounds(primary, true);
                SetRounds(secondary, true);
                SelectionToggle(actor);
                Fight(actor, target);
                yield return GameSeconds(0.3);
                Ability fact = actor.Descriptor.Abilities.GetAbility(deadShot);
                row["granted"] = fact != null;
                if (fact == null) yield break;
                var command = new UnitUseAbility(new AbilityData(fact), new TargetWrapper(target));
                row["boundPistol"] = Which(actor, BoundTo(command.Spell), primary, secondary);
                actor.Body.SecondaryHand.InsertItem(secondary);
                actor.View.HandsEquipment.UpdateAll();
                yield return GameSeconds(0.3);
                var toggle = SelectionToggle(actor);
                row["toggleGrantedAfterDraw"] = toggle != null;
                if (toggle != null) toggle.IsOn = true;
                yield return GameSeconds(0.3);
                row["toggleOnWhenActing"] = toggle != null && toggle.IsOn;
                row["commandType"] = command.Type.ToString();
                row["abilityActionType"] = command.Spell.ActionType.ToString();
                row["gritBefore"] = GritOf(actor);
                row["before"] = Pair(primary, secondary);
                yield return Until("cooldowns clear", () => actor.CombatState.Cooldown.StandardAction <= 0f && actor.CombatState.Cooldown.MoveAction <= 0f, 20);
                row["cooldownsBefore"] = R8Cooldowns(actor);
                int before = observer.Shots.Count;
                actor.Commands.Run(command);
                double started = Now();
                yield return Until("dead shot", () => (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 12, 40);
                row["cooldownsAfter"] = R8Cooldowns(actor);
                yield return GameSeconds(0.5);
                row["result"] = Used(command);
                row["acted"] = command.IsActed;
                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["weapon"] = Which(actor, s.Key.Weapon, primary, secondary), ["result"] = s.Key.Result.ToString() }));
                row["gritAfter"] = GritOf(actor);
                row["after"] = Pair(primary, secondary);
                row["productLog"] = log.Lines;
            }
            finally { log.Dispose(); }
            ReleaseWitness(actor, target);
        }

        // ---- R4-F1: a queued Move reload's price after the loaded off hand is selected ----

        private IEnumerable<object> R8ReloadPrice(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["reloadPrice"] = row;
            row["fixture"] = "a level-1 Gunslinger in real-time combat (a disposable hostile at range, no foe engaging) with an empty early pistol in the main " +
                "hand and a loaded one in the off hand, Gun Twirling and Quick Draw, paper mode on and no Rapid Reload (a Move reload of the main pistol); " +
                "Reload Firearm is ordered with the main hand selected, then Use Off-Hand Pistol is switched on (the loaded off hand) before it acts; " +
                "the command's type, its ability's ActionType, RuntimeActionType and RequireFullRoundAction, and the action slot's, are recorded; the " +
                "ordinary cooldown applies";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("R8ReloadPrice", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            HandlingFeats(actor);
            var ammunition = new AmmunitionScope();
            try
            {
                ammunition.Exactly(4, 4, 4);
                SetRounds(primary, false);
                SetRounds(secondary, true);
                PaperMode(actor, true);
                SelectionToggle(actor).IsOn = false;
                Fight(actor, target);
                yield return GameSeconds(0.3);
                var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                Ability fact = actor.Descriptor.Abilities.GetAbility(reload);
                var slot = new AbilityData(fact);
                var command = new UnitUseAbility(slot, new TargetWrapper(actor));
                Func<AbilityData, JObject> price = data => new JObject
                {
                    ["actionType"] = data.ActionType.ToString(), ["runtimeActionType"] = data.RuntimeActionType.ToString(),
                    ["requireFullRound"] = data.RequireFullRoundAction, ["available"] = data.IsAvailable
                };
                row["atOrder"] = new JObject { ["commandType"] = command.Type.ToString(), ["command"] = price(command.Spell) };
                SelectionToggle(actor).IsOn = true;
                yield return GameSeconds(0.3);
                row["afterLoadedOffHandSelected"] = new JObject { ["commandType"] = command.Type.ToString(), ["command"] = price(command.Spell), ["slot"] = price(slot) };
                yield return Until("cooldowns clear", () => actor.CombatState.Cooldown.StandardAction <= 0f && actor.CombatState.Cooldown.MoveAction <= 0f, 20);
                row["cooldownsBefore"] = R8Cooldowns(actor);
                actor.Commands.Run(command);
                double started = Now();
                float move = 0f, standard = 0f;
                yield return Until("reload", () =>
                {
                    move = Math.Max(move, actor.CombatState.Cooldown.MoveAction);
                    standard = Math.Max(standard, actor.CombatState.Cooldown.StandardAction);
                    return (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 10;
                }, 40);
                row["result"] = Used(command);
                row["chargedMaxCooldowns"] = new JObject { ["move"] = Math.Round(move, 2), ["standard"] = Math.Round(standard, 2) };
                row["after"] = Pair(primary, secondary);
                row["ammunitionAfter"] = ammunition.Counts();
            }
            finally { ammunition.Dispose(); }
            ReleaseWitness(actor, target);
        }

        // ---- R5-F1: Dead Shot whose pistol was replaced, with the ordinary cooldown, and the next legal action ----

        private IEnumerable<object> R8DeadShotStale(Vector3 from, Vector3 to, JObject rows, bool replace)
        {
            var row = new JObject();
            rows["deadShotStale-" + (replace ? "replaced" : "control")] = row;
            row["fixture"] = "Gunslinger 19 in real-time combat with two loaded early pistols; Dead Shot is ordered with the off hand selected; " +
                (replace ? "the off-hand pistol is then replaced by an identical loaded pistol before the order acts" : "nothing changes (control)") +
                "; the ordinary cooldown applies (no bypass). Afterwards the next ordinary action, a single attack, is ordered and its start time recorded.";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("R8DeadShotStale", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary, 19);
            var deadShot = (BlueprintAbility)Member(Member(ProductStatic(Bootstrap, "GunslingerClass"), "DeadShot"), "Ability");
            var log = new ProductLogTap("dual.");
            ItemEntityWeapon replacement = null;
            try
            {
                SetRounds(primary, true);
                SetRounds(secondary, true);
                Ability fact = actor.Descriptor.Abilities.GetAbility(deadShot);
                SelectionToggle(actor).IsOn = true;
                yield return GameSeconds(0.3);
                // The order is given and (in one row) its pistol replaced before combat starts, so the replacement is not an
                // in-combat equipment change (which the engine charges as a move action) and only the order's own cost shows.
                var command = new UnitUseAbility(new AbilityData(fact), new TargetWrapper(target));
                row["boundPistol"] = Which(actor, BoundTo(command.Spell), primary, secondary);
                if (replace)
                {
                    actor.Body.SecondaryHand.RemoveItem(false);
                    replacement = new ItemEntityWeapon(Firearm("Pistol"));
                    actor.Body.SecondaryHand.InsertItem(replacement);
                    actor.View.HandsEquipment.UpdateAll();
                    SetRounds(replacement, true);
                }
                row["inCombatWhenReplaced"] = actor.IsInCombat;
                Fight(actor, target);
                yield return GameSeconds(0.3);
                yield return Until("cooldowns clear", () => actor.CombatState.Cooldown.StandardAction <= 0f && actor.CombatState.Cooldown.MoveAction <= 0f, 20);
                row["gritBefore"] = GritOf(actor);
                row["cooldownsBefore"] = R8Cooldowns(actor);
                int before = observer.Shots.Count;
                actor.Commands.Run(command);
                double started = Now();
                float move = 0f, standard = 0f;
                yield return Until("dead shot", () =>
                {
                    move = Math.Max(move, actor.CombatState.Cooldown.MoveAction);
                    standard = Math.Max(standard, actor.CombatState.Cooldown.StandardAction);
                    return (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 12;
                }, 40);
                row["started"] = command.IsStarted;
                row["acted"] = command.IsActed;
                row["result"] = Used(command);
                row["chargedMaxCooldowns"] = new JObject { ["move"] = Math.Round(move, 2), ["standard"] = Math.Round(standard, 2) };
                row["cooldownsAfter"] = R8Cooldowns(actor);
                row["attackRolls"] = observer.Shots.Count - before;
                row["gritAfter"] = GritOf(actor);
                row["after"] = R7Hands(actor, primary, secondary, replacement);
                // The next ordinary action: a single attack, recorded from order to start.
                int next = observer.Shots.Count;
                var attack = new UnitAttack(target) { IsSingleAttack = true };
                double ordered = Now();
                actor.Commands.Run(attack);
                yield return Until("the next single attack starts", () => attack.IsStarted || attack.IsFinished || Now() > ordered + 12, 40);
                row["nextActionStartedAfterSeconds"] = attack.IsStarted ? (JToken)Math.Round(Now() - ordered, 2) : null;
                double attackStart = Now();
                yield return Until("the next single attack", () => attack.IsFinished || Now() > attackStart + 10, 40);
                row["nextActionResult"] = attack.Result.ToString();
                row["nextActionRolls"] = observer.Shots.Count - next;
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                if (replacement != null) { if (replacement.HoldingSlot != null) replacement.HoldingSlot.RemoveItem(false); if (replacement.Collection != null) replacement.Collection.Remove(replacement); }
            }
            ReleaseWitness(actor, target);
        }

        // ---- R5-F2: a queued reload of a revolver when a second revolver is drawn ----

        private IEnumerable<object> R8RevolverReload(Vector3 from, JObject rows, bool second)
        {
            var row = new JObject();
            rows["revolverReload-" + (second ? "second-drawn" : "control")] = row;
            row["fixture"] = "a level-1 Gunslinger out of combat with one empty Advanced Revolver in the main hand and a free off hand, Quick Draw, Gun " +
                "Twirling and grit, loose ammunition (paper mode off); Reload Firearm is ordered" + (second ? ", then a second Advanced Revolver is " +
                "inserted into the off hand before the order acts" : " (control: nothing changes)");
            Game.Instance.IsPaused = true;
            var revolver = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(AdvancedRevolverGuid);
            row["found"] = revolver != null;
            if (revolver == null) yield break;
            UnitEntityData actor = Gunslinger("R8Revolver", from, 1, 20);
            actor.IsBrainActive = false;
            ItemEntityWeapon first = Equip(actor, revolver);
            actor.View.HandsEquipment.UpdateAll();
            HandlingFeats(actor);
            var other = new ItemEntityWeapon(revolver);
            var ammunition = new AmmunitionScope();
            var log = new ProductLogTap("reload");
            try
            {
                ammunition.Exactly(12, 12, 0);
                SetRounds(first, false);
                PaperMode(actor, false);
                var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                var command = new UnitUseAbility(new AbilityData(actor.Descriptor.Abilities.GetAbility(reload)), new TargetWrapper(actor));
                row["commandAvailableAtOrder"] = command.Spell.IsAvailable;
                if (second)
                {
                    SetRounds(other, false);
                    actor.Body.SecondaryHand.InsertItem(other);
                    actor.View.HandsEquipment.UpdateAll();
                    row["secondRevolverInserted"] = ReferenceEquals(actor.Body.SecondaryHand.MaybeItem, other);
                }
                yield return GameSeconds(0.2);
                row["commandAvailableWhenActing"] = command.Spell.IsAvailable;
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                double started = Now();
                yield return Until("reload", () => (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 10, 30);
                yield return GameSeconds(0.3);
                row["result"] = Used(command);
                row["first"] = Loaded(first);
                row["second"] = second ? Loaded(other) : null;
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                ammunition.Dispose();
                if (other.HoldingSlot != null) other.HoldingSlot.RemoveItem(false);
                if (other.Collection != null) other.Collection.Remove(other);
            }
            RemoveWitness(actor); spawned.Remove(actor); observer.Units.Remove(actor);
        }
    }
}
