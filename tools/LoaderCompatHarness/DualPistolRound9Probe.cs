using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Review round 7: Lightning Reload (explicit and in a full attack) with the holstered pistol replaced while its
    /// reaction is held; a queued paid reload and a Swift Lightning Reload repriced by an ammunition change before acting;
    /// turn-based Dead Shot with its pistol replaced before acting.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> DualPistolDefects7()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["defects7"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (bool replace in new[] { true, false })
                    foreach (object w in Round2Step("lightningHolster-" + (replace ? "replaced" : "control"), rows, () => R9LightningHolster(from, rows, replace))) yield return w;
                foreach (bool replace in new[] { true, false })
                    foreach (object w in Round2Step("fullAttackLightningHolster-" + (replace ? "replaced" : "control"), rows, () => R9FullAttackLightning(from, to, rows, replace))) yield return w;
                foreach (string mode in new[] { "reload-repriced", "reload-control", "lightning-repriced", "lightning-control" })
                    foreach (object w in Round2Step("repriced-" + mode, rows, () => R9Repriced(from, to, rows, mode))) yield return w;
            }
            finally
            {
                _holdHolster = false;
                Restore(silenced);
            }
        }

        private static bool _holdHolster;

        /// <summary>Whether a holster reservation is pending and not yet offered (read in the dispatch tick prefix).</summary>
        private static bool HolsterPending()
        {
            var pending = Product(ProvocationType).GetField("Pending", Any).GetValue(null) as System.Collections.IEnumerable;
            if (pending == null) return false;
            foreach (object entry in pending)
            {
                Type t = entry.GetType();
                if (Convert.ToString(t.GetField("Action", Any).GetValue(entry)) == "Holster" &&
                    Convert.ToString(t.GetField("Outcome", Any).GetValue(entry)) == "Pending" && !(bool)t.GetField("Dispatched", Any).GetValue(entry))
                    return true;
            }
            return false;
        }

        private UnitEntityData R9LightningActor(string label, Vector3 from, out UnitEntityData foe, out ItemEntityWeapon a, out ItemEntityWeapon b,
            out BlueprintAbility ability, out BlueprintBuff used, int levels = 1)
        {
            UnitEntityData actor = Gunslinger(label, from, levels, 20);
            actor.IsBrainActive = false;
            foe = ThreateningFoe(actor, from + Vector3.forward * 1.3f, true);
            a = Equip(actor, Firearm("Pistol"));
            b = new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.SecondaryHand.InsertItem(b);
            actor.View.HandsEquipment.UpdateAll();
            HandlingFeats(actor);
            actor.Descriptor.Stats.HitPoints.AddModifier(500, (GameLogicComponent)null, ModifierDescriptor.None);
            object lightning = Member(ProductStatic(Bootstrap, "GunslingerClass"), "LightningReload");
            actor.Descriptor.Progression.Features.AddFeature((BlueprintFeature)Member(lightning, "Feature"));
            ability = (BlueprintAbility)Member(lightning, "Ability");
            used = (BlueprintBuff)Member(lightning, "UsedMarker");
            return actor;
        }

        // ---- R4-F3: explicit Lightning Reload, the holstered pistol replaced while its reaction is held ----

        private IEnumerable<object> R9LightningHolster(Vector3 from, JObject rows, bool replace)
        {
            var row = new JObject();
            rows["lightningHolster-" + (replace ? "replaced" : "control")] = row;
            row["fixture"] = "two early pistols (A empty in the main hand, B loaded in the off hand), Gun Twirling's free holster with Quick Draw, Lightning " +
                "Reload granted, paper mode on (an explicit Free Lightning Reload of A), an adjacent Combat Reflexes foe; the holster's reaction is reserved " +
                "and held (the hold decided in the dispatch tick, harness prefix); " + (replace ? "B is replaced in the off hand by an identical loaded pistol C" :
                "nothing changes (control)") + "; then the reaction is released.";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = R9LightningActor("R9LightningHolster", from, out UnitEntityData foe, out ItemEntityWeapon a, out ItemEntityWeapon b,
                out BlueprintAbility ability, out BlueprintBuff used);
            var c = new ItemEntityWeapon(Firearm("Pistol"));
            var ammunition = new AmmunitionScope();
            var onActor = new RollCounter { Attacker = foe, Target = actor };
            IDisposable subscription = EventBus.Subscribe(onActor);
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
                var command = new UnitUseAbility(new AbilityData(actor.Descriptor.Abilities.GetAbility(ability)), new TargetWrapper(actor));
                row["constructedCommandType"] = command.Type.ToString();
                row["boundPistol"] = Which(actor, BoundTo(command.Spell), a, b);
                HoldDispatch(false);
                _holdHolster = true;
                actor.CombatState.Cooldown.SwiftAction = 0f; actor.CombatState.Cooldown.StandardAction = 0f; actor.CombatState.Cooldown.MoveAction = 0f;
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                bool held = false;
                yield return Until("the holster reservation", () =>
                {
                    if (HolsterPending()) { held = true; return true; }
                    return command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded);
                }, 30);
                row["holsterReactionHeld"] = held;
                if (replace && held)
                {
                    actor.Body.SecondaryHand.RemoveItem(false);
                    SetRounds(c, true);
                    actor.Body.SecondaryHand.InsertItem(c);
                    actor.View.HandsEquipment.UpdateAll();
                }
                row["offHandWhenReleased"] = ReferenceEquals(actor.Body.SecondaryHand.MaybeItem, b) ? "B (holstered)" :
                    ReferenceEquals(actor.Body.SecondaryHand.MaybeItem, c) ? "C (replacement)" : "other";
                _holdHolster = false;
                double started = Now();
                yield return Until("lightning", () => (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 20, 40);
                yield return GameSeconds(1.0);
                row["result"] = Used(command);
                row["reactionsOnActor"] = onActor.Count;
                row["foeAfter"] = FoeBudget(foe);
                row["a"] = Loaded(a);
                row["b"] = Loaded(b);
                row["c"] = replace ? Loaded(c) : null;
                row["roundAllowanceUsed"] = OnUnit(actor, used) != null;
                row["ammunitionAfter"] = ammunition.Counts();
            }
            finally
            {
                _holdHolster = false;
                subscription.Dispose();
                ammunition.Dispose();
                foreach (ItemEntityWeapon item in new[] { b, c }) { if (item.HoldingSlot != null) item.HoldingSlot.RemoveItem(false); if (item.Collection != null) item.Collection.Remove(item); }
            }
            ReleaseWitness(actor, foe);
        }

        // ---- R4-F3: Lightning Reload inside a full attack, the holstered pistol replaced while its reaction is held ----

        private IEnumerable<object> R9FullAttackLightning(Vector3 from, Vector3 to, JObject rows, bool replace)
        {
            var row = new JObject();
            rows["fullAttackLightningHolster-" + (replace ? "replaced" : "control")] = row;
            row["fixture"] = "a full attack by a level-1 Gunslinger with an empty main pistol A and a loaded off-hand pistol B, Lightning Reload as A's only " +
                "route (paper mode, no Rapid Reload), Gun Twirling and Quick Draw, auto-use, an adjacent Combat Reflexes foe as the target; the first " +
                "shot's Lightning Reload holsters B; that reaction is held (dispatch tick prefix); " + (replace ? "B is replaced by an identical loaded pistol C" :
                "nothing changes (control)") + "; then it is released.";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = R9LightningActor("R9FullAttackLightning", from, out UnitEntityData foe, out ItemEntityWeapon a, out ItemEntityWeapon b,
                out BlueprintAbility ability, out BlueprintBuff used);
            actor.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(actor);
            var c = new ItemEntityWeapon(Firearm("Pistol"));
            var ammunition = new AmmunitionScope();
            var onActor = new RollCounter { Attacker = foe, Target = actor };
            IDisposable subscription = EventBus.Subscribe(onActor);
            var log = new ProductLogTap("dual.", "lightning");
            try
            {
                ammunition.Exactly(0, 0, 4);
                SetRounds(a, false);
                SetRounds(b, true);
                LightningOnly(actor);
                foreach (object w in Engage(actor, foe)) yield return w;
                yield return GameSeconds(0.2);
                row["foeBefore"] = FoeBudget(foe);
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
                if (replace && held)
                {
                    actor.Body.SecondaryHand.RemoveItem(false);
                    SetRounds(c, true);
                    actor.Body.SecondaryHand.InsertItem(c);
                    actor.View.HandsEquipment.UpdateAll();
                }
                row["offHandWhenReleased"] = ReferenceEquals(actor.Body.SecondaryHand.MaybeItem, b) ? "B (holstered)" :
                    ReferenceEquals(actor.Body.SecondaryHand.MaybeItem, c) ? "C (replacement)" : "other";
                _holdHolster = false;
                double started = Now();
                yield return Until("full attack", () => attack.IsFinished || Now() > started + 15, 40);
                yield return GameSeconds(1.0);
                row["result"] = attack.Result.ToString();
                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["weapon"] = Which(actor, s.Key.Weapon, a, b) ?? (ReferenceEquals(s.Key.Weapon, c) ? "C" : "other"), ["result"] = s.Key.Result.ToString() }));
                row["reactionsOnActor"] = onActor.Count;
                row["foeAfter"] = FoeBudget(foe);
                row["a"] = Loaded(a);
                row["b"] = Loaded(b);
                row["c"] = replace ? Loaded(c) : null;
                row["roundAllowanceUsed"] = OnUnit(actor, used) != null;
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                _holdHolster = false;
                log.Dispose();
                subscription.Dispose();
                ammunition.Dispose();
                observer.Shooters.Remove(actor);
                foreach (ItemEntityWeapon item in new[] { b, c }) { if (item.HoldingSlot != null) item.HoldingSlot.RemoveItem(false); if (item.Collection != null) item.Collection.Remove(item); }
            }
            ReleaseWitness(actor, foe);
        }

        // ---- R6-F1: a queued order repriced by an ammunition change before it acts ----

        private IEnumerable<object> R9Repriced(Vector3 from, Vector3 to, JObject rows, string mode)
        {
            var row = new JObject();
            rows["repriced-" + mode] = row;
            bool lightningCase = mode.StartsWith("lightning", StringComparison.Ordinal);
            bool change = mode.EndsWith("repriced", StringComparison.Ordinal);
            row["fixture"] = "a level-1 Gunslinger in real-time combat (a disposable hostile at range, no foe engaging), one empty early pistol and a free hand, " +
                (lightningCase ? "Lightning Reload granted, loose ammunition (paper mode off: an explicit Swift Lightning Reload)" :
                "paper mode on and no Rapid Reload (a Move Reload Firearm)") + ", both ammunition types in the shared inventory; the order is given; " +
                (change ? (lightningCase ? "paper mode is then switched on (its price becomes Free)" : "paper mode is then switched off (loose ammunition, a Standard price)") +
                " before it acts" : "nothing changes (control)") + "; the ordinary cooldown applies (no bypass).";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("R9Repriced", from, 1, 20);
            actor.IsBrainActive = false;
            UnitEntityData target = SpawnHostile(actor, to);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
            actor.View.HandsEquipment.UpdateAll();
            BlueprintBuff used = null;
            BlueprintAbility blueprint;
            if (lightningCase)
            {
                object lightning = Member(ProductStatic(Bootstrap, "GunslingerClass"), "LightningReload");
                actor.Descriptor.Progression.Features.AddFeature((BlueprintFeature)Member(lightning, "Feature"));
                blueprint = (BlueprintAbility)Member(lightning, "Ability");
                used = (BlueprintBuff)Member(lightning, "UsedMarker");
            }
            else blueprint = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            var ammunition = new AmmunitionScope();
            var log = new ProductLogTap("dual.", "reload", "lightning");
            try
            {
                ammunition.Exactly(4, 4, 4);
                SetRounds(pistol, false);
                PaperMode(actor, !lightningCase);
                Fight(actor, target);
                yield return GameSeconds(0.3);
                Ability fact = actor.Descriptor.Abilities.GetAbility(blueprint);
                row["granted"] = fact != null;
                if (fact == null) yield break;
                var command = new UnitUseAbility(new AbilityData(fact), new TargetWrapper(actor));
                row["orderedCommandType"] = command.Type.ToString();
                row["orderedAbilityActionType"] = command.Spell.ActionType.ToString();
                if (change) PaperMode(actor, lightningCase);
                yield return GameSeconds(0.2);
                row["commandAvailableWhenActing"] = command.Spell.IsAvailable;
                yield return Until("cooldowns clear", () => actor.CombatState.Cooldown.StandardAction <= 0f && actor.CombatState.Cooldown.MoveAction <= 0f &&
                    actor.CombatState.Cooldown.SwiftAction <= 0f, 20);
                row["cooldownsBefore"] = R8Cooldowns(actor);
                actor.Commands.Run(command);
                double started = Now();
                float move = 0f, standard = 0f, swift = 0f;
                yield return Until("the order", () =>
                {
                    move = Math.Max(move, actor.CombatState.Cooldown.MoveAction);
                    standard = Math.Max(standard, actor.CombatState.Cooldown.StandardAction);
                    swift = Math.Max(swift, actor.CombatState.Cooldown.SwiftAction);
                    return (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 10;
                }, 40);
                yield return GameSeconds(0.3);
                row["started"] = command.IsStarted;
                row["acted"] = command.IsActed;
                row["result"] = Used(command);
                row["chargedMaxCooldowns"] = new JObject { ["move"] = Math.Round(move, 2), ["standard"] = Math.Round(standard, 2), ["swift"] = Math.Round(swift, 2) };
                row["pistol"] = Loaded(pistol);
                row["ammunitionAfter"] = ammunition.Counts();
                row["roundAllowanceUsed"] = used == null ? null : (JToken)(OnUnit(actor, used) != null);
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                ammunition.Dispose();
            }
            ReleaseWitness(actor, target);
        }

        // ---- R7-F1: a queued musket deed when the character switches to a set of two early pistols ----

        private IEnumerator<object> DualPistolMusketSwitch()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["musketSwitch"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (string mode in new[] { "lightning-switched", "lightning-control", "quickclear-switched", "quickclear-control" })
                    foreach (object w in Round2Step("musket-" + mode, rows, () => R9MusketSwitch(from, to, rows, mode))) yield return w;
            }
            finally { Restore(silenced); }
        }

        private IEnumerable<object> R9MusketSwitch(Vector3 from, Vector3 to, JObject rows, string mode)
        {
            var row = new JObject();
            rows["musket-" + mode] = row;
            bool lightningCase = mode.StartsWith("lightning", StringComparison.Ordinal);
            bool switched = mode.EndsWith("switched", StringComparison.Ordinal);
            row["fixture"] = "a level-11 Gunslinger in real-time combat (a disposable hostile at range) with weapon set 0 holding a lone " +
                (lightningCase ? "empty musket" : "Broken musket") + " and weapon set 1 holding two early pistols (" +
                (lightningCase ? "main empty, off hand loaded" : "main Broken, off hand Normal") + "), Quick Draw, Gun Twirling and grit, loose " +
                "ammunition (paper mode off), no Rapid Reload; " + (lightningCase ? "an explicit Swift Lightning Reload" : "Quick Clear") +
                " is ordered with set 0 active; " + (switched ? "the character then switches to set 1 (the native weapon-set change, charged as " +
                "the engine charges it and recorded separately) before the order acts" : "nothing changes (control)") + "; ordinary cooldowns.";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("R9MusketSwitch", from, 11, 20);
            actor.IsBrainActive = false;
            UnitEntityData target = SpawnHostile(actor, to);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false);
            if (actor.Body.SecondaryHand.HasItem) actor.Body.SecondaryHand.RemoveItem(false);
            var musket = new ItemEntityWeapon(Firearm("Musket"));
            var a = new ItemEntityWeapon(Firearm("Pistol"));
            var b = new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(musket);
            actor.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(a);
            actor.Body.HandsEquipmentSets[1].SecondaryHand.InsertItem(b);
            actor.Body.CurrentHandEquipmentSetIndex = 0;
            actor.View.HandsEquipment.UpdateAll();
            HandlingFeats(actor);
            PaperMode(actor, false);
            BlueprintBuff used = null;
            BlueprintAbility blueprint;
            object lightning = Member(ProductStatic(Bootstrap, "GunslingerClass"), "LightningReload");
            if (lightningCase)
            {
                actor.Descriptor.Progression.Features.AddFeature((BlueprintFeature)Member(lightning, "Feature"));
                blueprint = (BlueprintAbility)Member(lightning, "Ability");
                used = (BlueprintBuff)Member(lightning, "UsedMarker");
            }
            else blueprint = (BlueprintAbility)Member(Member(ProductStatic(Bootstrap, "GunslingerClass"), "QuickClear"), "MoveAbility");
            var ammunition = new AmmunitionScope();
            var log = new ProductLogTap("dual.", "lightning", "quick-clear");
            Func<JObject> chambers = () => new JObject
            {
                ["musket"] = Loaded(musket), ["pistolA"] = Loaded(a), ["pistolB"] = Loaded(b),
                ["activeSet"] = actor.Body.CurrentHandEquipmentSetIndex
            };
            try
            {
                ammunition.Exactly(4, 4, 4);
                if (lightningCase) { SetRounds(musket, false); SetRounds(a, false); SetRounds(b, true); }
                else { SetState(musket, StateOf(0, "Broken")); SetState(a, StateOf(0, "Broken")); SetState(b, StateOf(1, "Normal")); }
                Fight(actor, target);
                // The unit's own combat join puts its hands view in combat, so the set change takes the engine's charged path.
                actor.JoinCombat();
                Game.Instance.IsPaused = false;
                yield return Until("the hands view in combat", () => actor.View.HandsEquipment.InCombat, 10);
                Game.Instance.IsPaused = true;
                row["handsViewInCombat"] = actor.View.HandsEquipment.InCombat;
                yield return GameSeconds(0.3);
                Ability fact = actor.Descriptor.Abilities.GetAbility(blueprint);
                row["granted"] = fact != null;
                if (fact == null) yield break;
                var command = new UnitUseAbility(new AbilityData(fact), new TargetWrapper(actor));
                row["orderedCommandType"] = command.Type.ToString();
                row["boundPistol"] = BoundTo(command.Spell) == null ? null : BoundTo(command.Spell).Blueprint.name;
                row["before"] = chambers();
                yield return Until("cooldowns clear", () => actor.CombatState.Cooldown.StandardAction <= 0f && actor.CombatState.Cooldown.MoveAction <= 0f &&
                    actor.CombatState.Cooldown.SwiftAction <= 0f, 20);
                if (switched)
                {
                    actor.Body.CurrentHandEquipmentSetIndex = 1;
                    float move = 0f, standard = 0f;
                    double switchStart = Now();
                    yield return Until("the set change", () =>
                    {
                        move = Math.Max(move, actor.CombatState.Cooldown.MoveAction);
                        standard = Math.Max(standard, actor.CombatState.Cooldown.StandardAction);
                        return Now() > switchStart + 1.5;
                    }, 20);
                    row["setChangeCharge"] = new JObject { ["move"] = Math.Round(move, 2), ["standard"] = Math.Round(standard, 2) };
                    row["afterSwitch"] = chambers();
                    row["priceAfterSwitch"] = command.Spell.ActionType.ToString();
                    row["commandAvailableAfterSwitch"] = command.Spell.IsAvailable;
                }
                row["cooldownsBeforeOrderRuns"] = R8Cooldowns(actor);
                actor.Commands.Run(command);
                double started = Now();
                float swiftCharged = 0f, moveCharged = 0f, standardCharged = 0f;
                float moveBase = actor.CombatState.Cooldown.MoveAction;
                yield return Until("the order", () =>
                {
                    swiftCharged = Math.Max(swiftCharged, actor.CombatState.Cooldown.SwiftAction);
                    standardCharged = Math.Max(standardCharged, actor.CombatState.Cooldown.StandardAction);
                    moveCharged = Math.Max(moveCharged, actor.CombatState.Cooldown.MoveAction);
                    return (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 15;
                }, 60);
                yield return GameSeconds(0.3);
                row["started"] = command.IsStarted;
                row["acted"] = command.IsActed;
                row["result"] = Used(command);
                row["orderWindowMaxCooldowns"] = new JObject { ["swift"] = Math.Round(swiftCharged, 2), ["standard"] = Math.Round(standardCharged, 2),
                    ["move"] = Math.Round(moveCharged, 2), ["moveAtOrderStart"] = Math.Round(moveBase, 2) };
                row["after"] = chambers();
                row["ammunitionAfter"] = ammunition.Counts();
                row["roundAllowanceUsed"] = used == null ? null : (JToken)(OnUnit(actor, used) != null);
                row["gritAfter"] = GritOf(actor);
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                ammunition.Dispose();
                actor.CombatState.LeaveCombat();
                foreach (ItemEntityWeapon item in new[] { musket, a, b }) { if (item.HoldingSlot != null) item.HoldingSlot.RemoveItem(false); if (item.Collection != null) item.Collection.Remove(item); }
            }
            ReleaseWitness(actor, target);
        }

        // ---- R5-F1: turn-based Dead Shot whose pistol was replaced before it acts ----

        private IEnumerator<object> DualPistolDeadShotTurnBased()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["deadShotTurnBased"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (bool replace in new[] { true, false })
                    foreach (object w in Round2Step("deadShotTurnBased-" + (replace ? "replaced" : "control"), rows, () => R9DeadShotTurnBased(from, to, rows, replace))) yield return w;
            }
            finally { Restore(silenced); }
        }

        private IEnumerable<object> R9DeadShotTurnBased(Vector3 from, Vector3 to, JObject rows, bool replace)
        {
            var row = new JObject();
            rows["deadShotTurnBased-" + (replace ? "replaced" : "control")] = row;
            row["fixture"] = "turn-based mode; Gunslinger 19 with two loaded early pistols, a target, and the fixture main character in the fight so a turn " +
                "order forms. Before the actor's measured turn (its combat state is recorded as observed) Dead Shot is ordered with the off hand selected" +
                (replace ? " and the off-hand pistol is replaced by an identical loaded pistol" : " (control: nothing changes)") +
                "; on the actor's own turn the order is run; the turn controller's action states, the command, grit and chambers are recorded, then the next " +
                "legal action on that turn (a single attack) is ordered.";
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            UnitEntityData actor = DualWitness("R9DeadShotTb", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary, 19);
            var deadShot = (BlueprintAbility)Member(Member(ProductStatic(Bootstrap, "GunslingerClass"), "DeadShot"), "Ability");
            UnitEntityData mainCharacter = game.Player.MainCharacter.Value;
            ItemEntityWeapon replacement = null;
            try
            {
                SetRounds(primary, true);
                SetRounds(secondary, true);
                if (actor.CombatState != null && actor.IsInCombat) actor.CombatState.LeaveCombat();
                SelectionToggle(actor).IsOn = true;
                yield return GameSeconds(0.3);
                var command = new UnitUseAbility(new AbilityData(actor.Descriptor.Abilities.GetAbility(deadShot)), new TargetWrapper(target));
                row["boundPistol"] = Which(actor, BoundTo(command.Spell), primary, secondary);
                row["inCombatWhenReplaced"] = actor.IsInCombat;
                if (replace)
                {
                    actor.Body.SecondaryHand.RemoveItem(false);
                    replacement = new ItemEntityWeapon(Firearm("Pistol"));
                    actor.Body.SecondaryHand.InsertItem(replacement);
                    actor.View.HandsEquipment.UpdateAll();
                    SetRounds(replacement, true);
                }
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
                Fight(actor, target);
                mainCharacter.JoinCombat();
                if (!target.Memory.Contains(mainCharacter)) target.Memory.Add(mainCharacter);
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                controller.Activate();
                foreach (object w in WaitWitnessTurn(actor, controller, row, "turnsBeforeActor")) yield return w;
                if (!WitnessTurnReady(actor, controller)) { findings.Add("dead shot turn-based: the actor never got a turn"); yield break; }
                TurnController turn = controller.CurrentTurn;
                row["turnBefore"] = States(turn);
                row["gritBefore"] = GritOf(actor);
                int before = observer.Shots.Count;
                actor.Commands.Run(command);
                float waitStart = Time.realtimeSinceStartup;
                yield return Until("dead shot", () => (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Time.realtimeSinceStartup > waitStart + 20f, 40);
                row["sameTurn"] = controller.CurrentTurn == turn;
                row["turnAfterOrder"] = controller.CurrentTurn == turn ? States(turn) : null;
                row["started"] = command.IsStarted;
                row["acted"] = command.IsActed;
                row["result"] = Used(command);
                row["attackRolls"] = observer.Shots.Count - before;
                row["gritAfter"] = GritOf(actor);
                row["after"] = R7Hands(actor, primary, secondary, replacement);
                // The next legal action on the same turn: a single attack.
                if (controller.CurrentTurn == turn)
                {
                    int next = observer.Shots.Count;
                    var attack = new UnitAttack(target) { IsSingleAttack = true };
                    actor.Commands.Run(attack);
                    float attackStart = Time.realtimeSinceStartup;
                    yield return Until("the next action on the same turn", () => attack.IsFinished || Time.realtimeSinceStartup > attackStart + 8f, 30);
                    row["nextActionStarted"] = attack.IsStarted;
                    row["nextActionResult"] = attack.Result.ToString();
                    row["nextActionRolls"] = observer.Shots.Count - next;
                    row["turnAfterNext"] = controller.CurrentTurn == turn ? States(turn) : null;
                    if (!attack.IsFinished) attack.Interrupt();
                }
                if (controller.CurrentTurn == turn) turn.ForceToEnd(true);
            }
            finally
            {
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
                foreach (UnitEntityData unit in new[] { actor, target, mainCharacter })
                    if (unit != null && unit.CombatState != null) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                controller.Activate();
                if (replacement != null) { if (replacement.HoldingSlot != null) replacement.HoldingSlot.RemoveItem(false); if (replacement.Collection != null) replacement.Collection.Remove(replacement); }
            }
            ReleaseWitness(actor, target);
        }
    }
}
