using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Items.Shields;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Combat;
using Kingmaker.Controllers.Rest;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Review round 5 (owner UMM 0.33.0): a queued Reload Firearm and a selector deed keep the pistol their command was
    /// ordered for, and a replaced pistol cancels them; a reload whose hands change during its loading reaction does not
    /// commit; an expired reservation never reduces a new action's reservations; a native drop is classified as not a
    /// stow; Call of the Wild loaded after the product still recognizes firearm Weapon Focus; an Amateur Gunslinger's grit
    /// through a qualifying critical and an ordinary native rest; shield and quick-slot costs with and without Quick Draw;
    /// turn-based feint expiry and Greater Feint's in-window allied melee; the respec carry-over scope.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> DualPistolDefects5()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["defects5"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (string mode in new[] { "toggle-switched", "bound-pistol-replaced" })
                    foreach (object w in Round2Step("reloadBinding-" + mode, rows, () => R7ReloadBinding(from, rows, mode))) yield return w;
                foreach (string mode in new[] { "toggle-switched", "bound-pistol-replaced" })
                    foreach (object w in Round2Step("deadShotBinding-" + mode, rows, () => R7DeadShotBinding(from, to, rows, mode))) yield return w;
                foreach (bool draw in new[] { true, false })
                    foreach (object w in Round2Step("drawDuringReload-" + (draw ? "draw" : "control"), rows, () => R7DrawDuringReload(from, rows, draw))) yield return w;
                foreach (object w in Round2Step("expiredReservation", rows, () => R7ExpiredReservation(from, rows))) yield return w;
                foreach (string mode in new[] { "inventory-double-click", "inventory-drop" })
                    foreach (object w in Round2Step("stow-" + mode, rows, () => VoluntaryStowCase(mode, rows))) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        // ---- R4-F1: Reload Firearm keeps the pistol its command was ordered for ----

        private IEnumerable<object> R7ReloadBinding(Vector3 from, JObject rows, string mode)
        {
            var row = new JObject();
            rows["reloadBinding-" + mode] = row;
            row["fixture"] = "a level-1 Gunslinger out of combat with two empty early pistols, Gun Twirling and Quick Draw (the loading hand is freed by " +
                "the free holster), paper mode on; Reload Firearm is constructed from its action-bar ability with Use Off-Hand Pistol on, then the toggle " +
                "is switched off before the command acts" + (mode == "bound-pistol-replaced" ? "; the off-hand pistol is then replaced by an identical " +
                "empty pistol before the command acts" : "");
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("R7ReloadBind", from, 1, 20);
            actor.IsBrainActive = false;
            ItemEntityWeapon primary = Equip(actor, Firearm("Pistol"));
            var secondary = new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.SecondaryHand.InsertItem(secondary);
            actor.View.HandsEquipment.UpdateAll();
            HandlingFeats(actor);
            var ammunition = new AmmunitionScope();
            var log = new ProductLogTap("reload", "dual.");
            ItemEntityWeapon replacement = null;
            try
            {
                ammunition.Exactly(4, 4, 4);
                SetRounds(primary, false);
                SetRounds(secondary, false);
                PaperMode(actor, true);
                var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                Ability fact = actor.Descriptor.Abilities.GetAbility(reload);
                row["granted"] = fact != null;
                if (fact == null) yield break;
                var slot = new AbilityData(fact);
                SelectionToggle(actor).IsOn = true;
                yield return GameSeconds(0.3);
                var command = new UnitUseAbility(slot, new TargetWrapper(actor));
                row["commandOwnsAbilityData"] = !ReferenceEquals(command.Spell, slot);
                row["constructedCommandType"] = command.Type.ToString();
                SelectionToggle(actor).IsOn = false;
                yield return GameSeconds(0.3);
                if (mode == "bound-pistol-replaced")
                {
                    actor.Body.SecondaryHand.RemoveItem(false);
                    replacement = new ItemEntityWeapon(Firearm("Pistol"));
                    actor.Body.SecondaryHand.InsertItem(replacement);
                    actor.View.HandsEquipment.UpdateAll();
                    SetRounds(replacement, false);
                    yield return GameSeconds(0.2);
                }
                row["toggleOnWhenActing"] = SelectionToggle(actor).IsOn;
                row["commandAvailableWhenActing"] = command.Spell.IsAvailable;
                row["slotAvailableWhenActing"] = slot.IsAvailable;
                row["before"] = R7Hands(actor, primary, secondary, replacement);
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                double started = Now();
                yield return Until("reload", () => (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 10, 30);
                yield return GameSeconds(0.3);
                row["result"] = Used(command);
                row["after"] = R7Hands(actor, primary, secondary, replacement);
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                ammunition.Dispose();
                if (replacement != null && replacement.Collection != null) { if (replacement.HoldingSlot != null) replacement.HoldingSlot.RemoveItem(false); replacement.Collection.Remove(replacement); }
                if (secondary.Collection != null && secondary.HoldingSlot == null) secondary.Collection.Remove(secondary);
            }
            RemoveWitness(actor); spawned.Remove(actor); observer.Units.Remove(actor);
        }

        private static JObject R7Hands(UnitEntityData actor, ItemEntityWeapon primary, ItemEntityWeapon secondary, ItemEntityWeapon replacement)
        {
            Func<ItemEntityWeapon, string> who = item => item == null ? null : ReferenceEquals(item, primary) ? "original-primary" :
                ReferenceEquals(item, secondary) ? "original-secondary" : ReferenceEquals(item, replacement) ? "replacement" : "other";
            return new JObject
            {
                ["mainHand"] = who(actor.Body.PrimaryHand.MaybeWeapon),
                ["offHand"] = who(actor.Body.SecondaryHand.MaybeWeapon),
                ["originalPrimary"] = Loaded(primary),
                ["originalSecondary"] = Loaded(secondary),
                ["replacement"] = replacement == null ? null : Loaded(replacement)
            };
        }

        // ---- R4-F1: Dead Shot keeps the pistol its command was ordered for ----

        private IEnumerable<object> R7DeadShotBinding(Vector3 from, Vector3 to, JObject rows, string mode)
        {
            var row = new JObject();
            rows["deadShotBinding-" + mode] = row;
            row["fixture"] = "Gunslinger 19 with two loaded early pistols against a target; Dead Shot is constructed from its action-bar ability with Use " +
                "Off-Hand Pistol on, then the toggle is switched off before it acts" + (mode == "bound-pistol-replaced"
                    ? "; the off-hand pistol is then replaced by an identical loaded pistol before it acts" : "");
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("R7DeadShot", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary, 19);
            object set = Member(ProductStatic(Bootstrap, "GunslingerClass"), "DeadShot");
            var deadShot = (BlueprintAbility)Member(set, "Ability");
            var log = new ProductLogTap("dual.", "dead-shot", "deadshot");
            ItemEntityWeapon replacement = null;
            try
            {
                Ability fact = actor.Descriptor.Abilities.GetAbility(deadShot);
                row["granted"] = fact != null;
                if (fact == null) yield break;
                SetRounds(primary, true);
                SetRounds(secondary, true);
                Fight(actor, target);
                yield return GameSeconds(0.3);
                var slot = new AbilityData(fact);
                SelectionToggle(actor).IsOn = true;
                yield return GameSeconds(0.3);
                var command = new UnitUseAbility(slot, new TargetWrapper(target));
                row["commandOwnsAbilityData"] = !ReferenceEquals(command.Spell, slot);
                row["boundPistol"] = Which(actor, BoundTo(command.Spell), primary, secondary);
                SelectionToggle(actor).IsOn = false;
                yield return GameSeconds(0.3);
                if (mode == "bound-pistol-replaced")
                {
                    actor.Body.SecondaryHand.RemoveItem(false);
                    replacement = new ItemEntityWeapon(Firearm("Pistol"));
                    actor.Body.SecondaryHand.InsertItem(replacement);
                    actor.View.HandsEquipment.UpdateAll();
                    SetRounds(replacement, true);
                    yield return GameSeconds(0.2);
                }
                row["toggleOnWhenActing"] = SelectionToggle(actor).IsOn;
                row["commandAvailableWhenActing"] = command.Spell.IsAvailable;
                row["slotAvailableWhenActing"] = slot.IsAvailable;
                row["gritBefore"] = GritOf(actor);
                row["before"] = R7Hands(actor, primary, secondary, replacement);
                int before = observer.Shots.Count;
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                double started = Now();
                yield return Until("dead shot", () => (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 12, 40);
                yield return GameSeconds(0.5);
                row["result"] = Used(command);
                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject
                {
                    ["hand"] = Hand(actor, s.Key.Weapon), ["weapon"] = Which(actor, s.Key.Weapon, primary, secondary), ["result"] = s.Key.Result.ToString()
                }));
                row["gritAfter"] = GritOf(actor);
                row["after"] = R7Hands(actor, primary, secondary, replacement);
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                if (replacement != null && replacement.Collection != null) { if (replacement.HoldingSlot != null) replacement.HoldingSlot.RemoveItem(false); replacement.Collection.Remove(replacement); }
            }
            ReleaseWitness(actor, target);
        }

        // ---- R4-F3: a pistol drawn into the loading hand during the loading reaction ----

        private IEnumerable<object> R7DrawDuringReload(Vector3 from, JObject rows, bool draw)
        {
            var row = new JObject();
            rows["drawDuringReload-" + (draw ? "draw" : "control")] = row;
            row["fixture"] = "a level-1 Gunslinger with one empty early pistol in the main hand and an empty off hand, Rapid Reload (pistol), Quick " +
                "Draw, Gun Twirling and grit, paper mode on (a Free paper reload), beside an adjacent Combat Reflexes foe; the loading step's " +
                "reaction is reserved and held by an induced dispatch delay (harness prefix on the product's reaction-dispatch tick); " +
                (draw ? "while it is held, a second early pistol is drawn into the off hand (HandSlot.InsertItem); then the reaction is released"
                      : "nothing changes while it is held (control); then the reaction is released");
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("R7DrawDuringReload", from, 1, 20);
            actor.IsBrainActive = false;
            UnitEntityData foe = ThreateningFoe(actor, from + Vector3.forward * 1.3f, true);
            ItemEntityWeapon primary = Equip(actor, Firearm("Pistol"));
            actor.View.HandsEquipment.UpdateAll();
            HandlingFeats(actor);
            AddFeat(actor, RapidReloadPistolChoice);
            actor.Descriptor.Stats.HitPoints.AddModifier(500, (GameLogicComponent)null, ModifierDescriptor.None);
            var drawn = new ItemEntityWeapon(Firearm("Pistol"));
            var ammunition = new AmmunitionScope();
            var onActor = new RollCounter { Attacker = foe, Target = actor };
            IDisposable subscription = EventBus.Subscribe(onActor);
            var log = new ProductLogTap("reload", "handling.");
            try
            {
                ammunition.Exactly(4, 4, 4);
                SetRounds(primary, false);
                PaperMode(actor, true);
                foreach (object w in Engage(actor, foe)) yield return w;
                yield return GameSeconds(0.2);
                row["foeBefore"] = FoeBudget(foe);
                row["gritBefore"] = GritOf(actor);
                var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                Ability fact = actor.Descriptor.Abilities.GetAbility(reload);
                var command = new UnitUseAbility(new AbilityData(fact), new TargetWrapper(actor));
                row["constructedCommandType"] = command.Type.ToString();
                HoldDispatch(true);
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                yield return Until("the loading reaction's reservation", () => PendingReservations() > 0, 15);
                row["pendingReservationsWhenHeld"] = PendingReservations();
                row["reactionsWhileHeld"] = onActor.Count;
                if (draw)
                {
                    SetRounds(drawn, false);
                    actor.Body.SecondaryHand.InsertItem(drawn);
                    actor.View.HandsEquipment.UpdateAll();
                }
                row["handsWhenReleased"] = new JObject
                {
                    ["mainHand"] = actor.Body.PrimaryHand.MaybeItem == null ? null : actor.Body.PrimaryHand.MaybeItem.Blueprint.name,
                    ["offHand"] = actor.Body.SecondaryHand.MaybeItem == null ? null : actor.Body.SecondaryHand.MaybeItem.Blueprint.name
                };
                HoldDispatch(false);
                double started = Now();
                yield return Until("reload", () => (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 15, 40);
                yield return GameSeconds(1.0);
                row["result"] = Used(command);
                row["reactionsOnActor"] = onActor.Count;
                row["foeAfter"] = FoeBudget(foe);
                row["mainPistolAfter"] = Loaded(primary);
                row["drawnPistolAfter"] = draw ? Loaded(drawn) : null;
                row["gritAfter"] = GritOf(actor);
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                HoldDispatch(false);
                log.Dispose();
                subscription.Dispose();
                ammunition.Dispose();
                if (drawn.HoldingSlot != null) drawn.HoldingSlot.RemoveItem(false);
                if (drawn.Collection != null) drawn.Collection.Remove(drawn);
            }
            ReleaseWitness(actor, foe);
        }

        // ---- R1-F6: an expired reservation never reduces a new action's reservations ----

        private IEnumerable<object> R7ExpiredReservation(Vector3 from, JObject rows)
        {
            var row = new JObject();
            rows["expiredReservation"] = row;
            row["fixture"] = "real time; a foe with exactly one attack of opportunity (no Combat Reflexes) engaging two level-1 Gunslingers A and B (each one empty " +
                "early pistol, a free hand, paper mode) and a bystander; the product's reaction-dispatch tick is held (harness prefix) throughout until " +
                "released. A's Reload Firearm reserves the foe's opportunity; the foe then spends it natively on the bystander (its own " +
                "attack-of-opportunity entry point, UnitCombatState.AttackOfOpportunity), which opens its real-time cooldown; the window closes and " +
                "the engine refills the count to the same number (1/1). Before any dispatch cleanup, B's Reload Firearm provokes; then dispatch is " +
                "released.";
            Game game = Game.Instance;
            game.IsPaused = true;
            // A, B and the bystander stand around the foe, each 1.2 m from it (inside its reach).
            Vector3 foeAt = from + Vector3.forward * 1.3f;
            UnitEntityData a = Gunslinger("R7ReserveA", from, 1, 20);
            UnitEntityData b = Gunslinger("R7ReserveB", foeAt + Vector3.right * 1.2f, 1, 20);
            UnitEntityData bystander = Gunslinger("R7Bystander", foeAt + Vector3.left * 1.2f, 1, 20);
            foreach (UnitEntityData unit in new[] { a, b, bystander })
            {
                unit.IsBrainActive = false;
                unit.Descriptor.Stats.HitPoints.AddModifier(500, (GameLogicComponent)null, ModifierDescriptor.None);
            }
            UnitEntityData foe = ThreateningFoe(a, foeAt, false);
            ItemEntityWeapon pistolA = Equip(a, Firearm("Pistol"));
            ItemEntityWeapon pistolB = Equip(b, Firearm("Pistol"));
            Equip(bystander, ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem));
            foreach (UnitEntityData unit in new[] { a, b, bystander }) unit.View.HandsEquipment.UpdateAll();
            var ammunition = new AmmunitionScope();
            var onA = new RollCounter { Attacker = foe, Target = a };
            var onB = new RollCounter { Attacker = foe, Target = b };
            var onBystander = new RollCounter { Attacker = foe, Target = bystander };
            var subscriptions = new List<IDisposable> { EventBus.Subscribe(onA), EventBus.Subscribe(onB), EventBus.Subscribe(onBystander) };
            var log = new ProductLogTap("handling.", "reload");
            try
            {
                ammunition.Exactly(4, 4, 4);
                SetRounds(pistolA, false);
                SetRounds(pistolB, false);
                PaperMode(a, true);
                PaperMode(b, true);
                foreach (object w in Engage(a, foe)) yield return w;
                foreach (object w in Engage(b, foe)) yield return w;
                foreach (object w in Engage(bystander, foe)) yield return w;
                yield return GameSeconds(0.3);
                row["engaged"] = new JObject { ["a"] = foe.IsEngage(a), ["b"] = foe.IsEngage(b), ["bystander"] = foe.IsEngage(bystander) };
                row["foeBefore"] = FoeBudget(foe);
                var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                HoldDispatch(true);
                var first = new UnitUseAbility(new AbilityData(a.Descriptor.Abilities.GetAbility(reload)), new TargetWrapper(a));
                a.CombatState.Cooldown.StandardAction = 0f; a.CombatState.Cooldown.MoveAction = 0f;
                first.IgnoreCooldown(null);
                a.Commands.Run(first);
                yield return Until("A's reservation", () => PendingReservations() > 0, 15);
                row["reservationsAfterA"] = PendingReservations();
                int generation = BudgetGeneration(foe);
                // The foe spends its one opportunity natively on the bystander.
                bool spent = foe.CombatState.AttackOfOpportunity(bystander);
                row["nativeSpendOnBystander"] = spent;
                row["foeAfterSpend"] = FoeBudget(foe);
                game.IsPaused = false;
                double waitStart = Now();
                yield return Until("the foe's refill", () => BudgetGeneration(foe) != generation || Now() > waitStart + 15, 60);
                row["refillAfterSeconds"] = Math.Round(Now() - waitStart, 2);
                row["foeAfterRefill"] = FoeBudget(foe);
                row["generationMoved"] = BudgetGeneration(foe) != generation;
                row["entriesAfterRefill"] = R7Entries();
                // A second legitimate provoking action, before any dispatch cleanup.
                var second = new UnitUseAbility(new AbilityData(b.Descriptor.Abilities.GetAbility(reload)), new TargetWrapper(b));
                b.CombatState.Cooldown.StandardAction = 0f; b.CombatState.Cooldown.MoveAction = 0f;
                second.IgnoreCooldown(null);
                b.Commands.Run(second);
                yield return Until("B's provocation", () => R7Entries().Count > ((JArray)row["entriesAfterRefill"]).Count, 15);
                row["entriesAfterB"] = R7Entries();
                yield return GameSeconds(0.8);
                row["bLoadedWhileHeld"] = Loaded(pistolB);
                row["bCommandFinishedWhileHeld"] = second.IsFinished;
                row["reactionsOnBWhileHeld"] = onB.Count;
                HoldDispatch(false);
                double started = Now();
                yield return Until("B's reload", () => (second.IsFinished && (second.ExecutionProcess == null || second.ExecutionProcess.IsEnded)) || Now() > started + 15, 60);
                yield return GameSeconds(1.0);
                row["firstResult"] = Used(first);
                row["secondResult"] = Used(second);
                row["reactionsOnA"] = onA.Count;
                row["reactionsOnB"] = onB.Count;
                row["reactionsOnBystander"] = onBystander.Count;
                row["foeAfter"] = FoeBudget(foe);
                row["pistolA"] = Loaded(pistolA);
                row["pistolB"] = Loaded(pistolB);
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                HoldDispatch(false);
                game.IsPaused = true;
                log.Dispose();
                foreach (IDisposable s in subscriptions) s.Dispose();
                ammunition.Dispose();
                foreach (UnitEntityData unit in new[] { a, b, bystander, foe })
                    if (unit != null && unit.CombatState != null) unit.CombatState.LeaveCombat();
            }
            foreach (UnitEntityData unit in new[] { b, bystander }) { RemoveWitness(unit); spawned.Remove(unit); observer.Units.Remove(unit); }
            ReleaseWitness(a, foe);
        }

        /// <summary>The product's pending reaction entries: foe, target, action, generation, outcome.</summary>
        private static JArray R7Entries()
        {
            var result = new JArray();
            var pending = Product(ProvocationType).GetField("Pending", Any).GetValue(null) as System.Collections.IEnumerable;
            if (pending == null) return result;
            foreach (object entry in pending)
            {
                Type t = entry.GetType();
                Func<string, object> f = name => t.GetField(name, Any).GetValue(entry);
                var foe = f("Foe") as UnitEntityData;
                var target = f("Target") as UnitEntityData;
                result.Add(new JObject
                {
                    ["foe"] = foe == null ? null : foe.CharacterName, ["target"] = target == null ? null : target.CharacterName,
                    ["action"] = Convert.ToString(f("Action")), ["generation"] = Convert.ToInt32(f("BudgetGeneration")),
                    ["outcome"] = Convert.ToString(f("Outcome")), ["dispatched"] = (bool)f("Dispatched")
                });
            }
            return result;
        }

        private IEnumerator<object> DualPistolExpiredReservation()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["defects5b"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (object w in Round2Step("expiredReservation", rows, () => R7ExpiredReservation(from, rows))) yield return w;
            }
            finally { Restore(silenced); }
        }

        private IEnumerator<object> DualPistolGreaterFeintAlly()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["greaterFeintAlly"] = rows;
            rows["providerGreaterFeintPresent"] = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(CotwGreaterFeint) != null;
            var silenced = SilenceOthers();
            r6 = new R6Rules();
            IDisposable subscription = EventBus.Subscribe(r6);
            try
            {
                foreach (bool greater in new[] { false, true })
                    foreach (object w in Round2Step("greaterFeintAllyFirst-" + (greater ? "with" : "control"), rows, () => R7GreaterFeintAllyFirst(from, to, rows, greater))) yield return w;
            }
            finally
            {
                subscription.Dispose();
                Restore(silenced);
            }
        }

        /// <summary>The mod manager's load order and the adapter's install, recorded (R4-F2's ordering contract).</summary>
        private IEnumerator<object> DualPistolLoadOrder()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["loadOrder"] = rows;
            var entries = UnityModManagerNet.UnityModManager.modEntries;
            rows["modEntriesInLoadOrder"] = new JArray(entries.Select(e => e.Info.Id + "@" + System.IO.Path.GetFileName(e.Path.TrimEnd('\\', '/')) +
                (e.Active ? "" : "(inactive)")));
            var product = entries.FirstOrDefault(e => e.Info.Id == "KingmakerGunslinger");
            rows["productFolder"] = product == null ? null : System.IO.Path.GetFileName(product.Path.TrimEnd('\\', '/'));
            rows["productLoadAfter"] = product == null || product.Info.LoadAfter == null ? null : new JArray(product.Info.LoadAfter);
            int productIndex = entries.FindIndex(e => e.Info.Id == "KingmakerGunslinger");
            int cotwIndex = entries.FindIndex(e => e.Info.Id == "CallOfTheWild");
            rows["callOfTheWildActive"] = cotwIndex >= 0 && entries[cotwIndex].Active;
            rows["callOfTheWildLoadedBeforeProduct"] = cotwIndex >= 0 && cotwIndex < productIndex;
            var folders = entries.Select(e => System.IO.Path.GetFileName(e.Path.TrimEnd('\\', '/'))).ToList();
            rows["productFolderSortsBeforeCallOfTheWild"] = cotwIndex >= 0 && productIndex >= 0 &&
                string.CompareOrdinal(folders[productIndex], folders[cotwIndex]) < 0;
            Type adapter = Product("KingmakerGunslinger.Compatibility.CotwWeaponFocusCasterCheckCompatibility");
            rows["adapterInstalled"] = (bool)adapter.GetField("_installed", Any).GetValue(null);
            rows["adapterDeferred"] = (bool)adapter.GetField("_deferred", Any).GetValue(null);
            rows["providerImprovedFeintPresent"] = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(CotwImprovedFeint) != null;
            var silenced = SilenceOthers();
            r6 = new R6Rules();
            IDisposable subscription = EventBus.Subscribe(r6);
            try
            {
                foreach (object w in Round2Step("dazzlingDisplayProductFolderFirst", rows, () => R6Dazzling(from, to, rows, "dazzlingDisplayProductFolderFirst"))) yield return w;
                foreach (bool greater in new[] { false, true })
                    foreach (object w in Round2Step("greaterFeintAllyFirst-" + (greater ? "with" : "control"), rows, () => R7GreaterFeintAllyFirst(from, to, rows, greater))) yield return w;
            }
            finally
            {
                subscription.Dispose();
                Restore(silenced);
            }
        }

        // ---- R4-F2: Call of the Wild loaded after the product ----

        private IEnumerator<object> DualPistolCotwLateDazzling()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["cotwLate"] = rows;
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            int cotw = Array.FindIndex(assemblies, x => x.GetName().Name == "CallOfTheWild");
            int kmg = Array.FindIndex(assemblies, x => x.GetName().Name == "KingmakerGunslinger");
            rows["assemblyLoadIndex"] = new JObject { ["CallOfTheWild"] = cotw, ["KingmakerGunslinger"] = kmg, ["cotwLoadedAfterProduct"] = cotw > kmg && kmg >= 0 };
            Type adapter = Product("KingmakerGunslinger.Compatibility.CotwWeaponFocusCasterCheckCompatibility");
            rows["adapterInstalled"] = (bool)adapter.GetField("_installed", Any).GetValue(null);
            rows["adapterDeferred"] = (bool)adapter.GetField("_deferred", Any).GetValue(null);
            var silenced = SilenceOthers();
            r6 = new R6Rules();
            IDisposable subscription = EventBus.Subscribe(r6);
            try
            {
                foreach (object w in Round2Step("dazzlingDisplayCotwAfterProduct", rows, () => R6Dazzling(from, to, rows, "dazzlingDisplayCotwAfterProduct"))) yield return w;
            }
            finally
            {
                subscription.Dispose();
                Restore(silenced);
            }
        }

        // ---- R1-F9: an Amateur Gunslinger's grit through a qualifying critical and an ordinary native rest ----

        private IEnumerator<object> DualPistolAmateurNative()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var row = new JObject();
            Record["amateurNative"] = row;
            row["fixture"] = "the fixture main character (a Fighter, no grit class) with Amateur Gunslinger (Deadeye) added, Wisdom 14 (cap 2), an early pistol " +
                "with Weapon Focus; a hostile with four Fighter levels (a qualifying foe). Grit is set to 1 (the Amateur daily start). Two forced natural-20 " +
                "single shots, each a confirmed critical through the native attack rule; then an ordinary native rest (RestController.StartScripted, " +
                "the engine's own rest mode and its IRestFinishedHandler); then one Extra Grit rank and a second native rest.";
            UnitEntityData main = game.Player.MainCharacter.Value;
            var grit = Blueprint<BlueprintAbilityResource>("grit");
            ItemEntity priorPrimary = main.Body.PrimaryHand.MaybeItem, priorSecondary = main.Body.SecondaryHand.MaybeItem;
            bool priorBrain = main.IsBrainActive;
            int priorWisdom = main.Descriptor.Stats.Wisdom.BaseValue;
            var feats = new List<Kingmaker.UnitLogic.Feature>();
            var pistol = new ItemEntityWeapon(Firearm("Pistol"));
            UnitEntityData target = null;
            var silenced = SilenceOthers();
            var log = new ProductLogTap("grit", "rest", "amateur");
            try
            {
                main.IsBrainActive = false;
                main.Descriptor.Stats.Wisdom.BaseValue = 14;
                row["classes"] = new JArray(main.Descriptor.Progression.Classes.Select(c => c.CharacterClass.name + ":" + c.Level));
                row["gritResourceBeforeAmateur"] = main.Descriptor.Resources.ContainsResource(grit);
                feats.Add(AddFeatRecorded(main, AmateurGunslingerFeat));
                var amateurSelection = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(AmateurGunslingerFeat);
                row["amateurOwned"] = main.Descriptor.HasFact(amateurSelection);
                row["gritResourceAfterAmateur"] = main.Descriptor.Resources.ContainsResource(grit);
                row["capAfterAmateur"] = grit.GetMaxAmount(main.Descriptor);
                if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem(false);
                if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem(false);
                main.Body.PrimaryHand.InsertItem(pistol);
                main.View.HandsEquipment.UpdateAll();
                main.Stats.AdditionalAttackBonus.BaseValue = 100;
                int current = main.Descriptor.Resources.GetResourceAmount(grit);
                if (current > 1) main.Descriptor.Resources.Spend(grit, current - 1);
                else if (current < 1) main.Descriptor.Resources.Restore(grit, 1 - current);
                row["gritBeforeCriticals"] = main.Descriptor.Resources.GetResourceAmount(grit);
                target = SpawnHostile(main, main.Position + (to - from).normalized * 4f);
                target.IsBrainActive = false;
                target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
                Level(target, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass), null, 4);
                row["targetCharacterLevel"] = target.Descriptor.Progression.CharacterLevel;
                observer.Shooters.Add(main);
                Fight(main, target);
                yield return GameSeconds(0.5);
                var shots = new JArray();
                row["criticals"] = shots;
                for (int i = 0; i < 2; i++)
                {
                    var shot = new JObject();
                    shots.Add(shot);
                    shot["gritBefore"] = main.Descriptor.Resources.GetResourceAmount(grit);
                    foreach (object w in Shoot(main, target, pistol, 20, shot, singleAttack: true)) yield return w;
                    yield return GameSeconds(0.5);
                    shot["gritAfter"] = main.Descriptor.Resources.GetResourceAmount(grit);
                    shot["cap"] = grit.GetMaxAmount(main.Descriptor);
                }
                CancelNatural();
                observer.Shooters.Remove(main);
                RemoveWitness(target); spawned.Remove(target); observer.Units.Remove(target); target = null;
                main.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                yield return GameSeconds(0.5);
                var rest = new JObject(); row["firstRest"] = rest;
                foreach (object w in R7NativeRest(main, grit, rest)) yield return w;
                feats.Add(AddFeatRecorded(main, ExtraGritFeat));
                row["capWithExtraGrit"] = grit.GetMaxAmount(main.Descriptor);
                var second = new JObject(); row["restWithExtraGrit"] = second;
                foreach (object w in R7NativeRest(main, grit, second)) yield return w;
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                CancelNatural();
                observer.Shooters.Remove(main);
                if (target != null) { RemoveWitness(target); spawned.Remove(target); observer.Units.Remove(target); }
                if (main.CombatState != null && main.IsInCombat) main.CombatState.LeaveCombat();
                main.Stats.AdditionalAttackBonus.BaseValue = 0;
                if (ReferenceEquals(main.Body.PrimaryHand.MaybeItem, pistol)) main.Body.PrimaryHand.RemoveItem(false);
                if (pistol.Collection != null) pistol.Collection.Remove(pistol);
                if (priorPrimary != null && priorPrimary.Collection != null && !main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.InsertItem(priorPrimary);
                if (priorSecondary != null && priorSecondary.Collection != null && !main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.InsertItem(priorSecondary);
                foreach (var feat in feats) if (feat != null) main.Descriptor.Progression.Features.RemoveFact(feat);
                main.Descriptor.Stats.Wisdom.BaseValue = priorWisdom;
                main.IsBrainActive = priorBrain;
                Restore(silenced);
            }
        }

        private Kingmaker.UnitLogic.Feature AddFeatRecorded(UnitEntityData unit, string guid)
        {
            var feature = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(guid);
            return feature == null ? null : unit.Descriptor.Progression.Features.AddFeature(feature);
        }

        /// <summary>An ordinary native rest: the engine's scripted rest (its own Rest game mode, phases and finish event).</summary>
        private IEnumerable<object> R7NativeRest(UnitEntityData unit, BlueprintAbilityResource grit, JObject row)
        {
            Game game = Game.Instance;
            row["gritBefore"] = unit.Descriptor.Resources.GetResourceAmount(grit);
            row["cap"] = grit.GetMaxAmount(unit.Descriptor);
            var finished = new RestWatcher();
            IDisposable subscription = EventBus.Subscribe(finished);
            try
            {
                game.IsPaused = false;
                RestController.Instance.StartScripted(false);
                float started = Time.realtimeSinceStartup;
                yield return Until("the native rest to finish", () => finished.Count > 0 && game.CurrentMode != Kingmaker.GameModes.GameModeType.Rest ||
                    Time.realtimeSinceStartup > started + 90f, 120);
                for (int i = 0; i < 30; i++) yield return null;
                row["restFinishedEvents"] = finished.Count;
                row["restResult"] = finished.Result;
                row["restSucceeded"] = finished.Succeeded;
                row["modeAfter"] = game.CurrentMode.ToString();
                row["realSeconds"] = Math.Round(Time.realtimeSinceStartup - started, 1);
                row["gritAfter"] = unit.Descriptor.Resources.GetResourceAmount(grit);
            }
            finally { subscription.Dispose(); game.IsPaused = true; }
        }

        private sealed class RestWatcher : IRestFinishedHandler
        {
            internal int Count;
            internal string Result;
            internal bool Succeeded;
            public void HandleRestFinished(RestStatus status)
            {
                Count++;
                Result = status == null ? null : status.Result.ToString();
                Succeeded = status != null && status.RestSucceeded;
            }
        }

        // ---- R1-F15: shield and quick-slot costs with and without Quick Draw ----

        private IEnumerator<object> DualPistolShieldCosts()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["shieldCosts"] = rows;
            const string fallbackQuickDraw = "fb4768a7d0314e268a4ce0b3d2a1db4a";
            var shield = ResourcesLibrary.GetBlueprints<BlueprintItemShield>()
                .Where(s => s != null && s.name.IndexOf("HeavyShield", StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(s => s.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
            var potion = ResourcesLibrary.GetBlueprints<BlueprintItemEquipmentUsable>()
                .Where(u => u != null && u.Type == UsableItemType.Potion && u.name.IndexOf("CureLight", StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(u => u.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
            rows["shield"] = shield == null ? null : shield.name;
            rows["potion"] = potion == null ? null : potion.name;
            var silenced = SilenceOthers();
            try
            {
                foreach (bool quick in new[] { false, true })
                {
                    string key = quick ? "with-quick-draw" : "without-quick-draw";
                    var row = new JObject();
                    rows[key] = row;
                    row["fixture"] = "a level-1 Gunslinger holding one early pistol (off hand empty) in real-time combat against a disposable hostile, the " +
                        "unit's own combat join (its hands view in combat); " + (quick ? "Quick Draw (the product's fallback) added" : "no Quick Draw") +
                        "; each operation is a real equipment change and the native charge (the equipment-change path and the move/standard cooldowns " +
                        "the engine sets) is observed with no cost bypassed after it";
                    Game.Instance.IsPaused = true;
                    UnitEntityData actor = Gunslinger("R7CostWitness", from, 1, 20);
                    UnitEntityData target = SpawnHostile(actor, to);
                    actor.IsBrainActive = false;
                    target.IsBrainActive = false;
                    target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                    ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
                    actor.View.HandsEquipment.UpdateAll();
                    Kingmaker.UnitLogic.Feature granted = quick ? AddFeatRecorded(actor, fallbackQuickDraw) : null;
                    var shieldItem = shield == null ? null : new ItemEntityShield(shield);
                    var potionItem = potion == null ? null : (ItemEntity)new ItemEntityUsable(potion);
                    try
                    {
                        row["effectiveQuickDraw"] = (bool)Product("KingmakerGunslinger.QuickDraw.QuickDrawRuntime")
                            .GetMethod("HasQuickDraw", Any).Invoke(null, new object[] { actor.Descriptor });
                        actor.JoinCombat();
                        if (!target.Memory.Contains(actor)) target.Memory.Add(actor);
                        Game.Instance.Player.UpdateIsInCombat();
                        Game.Instance.IsPaused = false;
                        yield return Until("the hands view in combat", () => actor.View.HandsEquipment.InCombat, 10);
                        row["handsViewInCombat"] = actor.View.HandsEquipment.InCombat;
                        using (new ChargeReader())
                        {
                            if (shieldItem != null)
                            {
                                Game.Instance.Player.Inventory.Add(shieldItem);
                                foreach (object w in ObserveChange(actor, () => actor.Body.SecondaryHand.InsertItem(shieldItem), row, "donShieldIntoEmptyOffHand")) yield return w;
                                row["shieldHeldAfterDon"] = ReferenceEquals(actor.Body.SecondaryHand.MaybeItem, shieldItem);
                                foreach (object w in ObserveChange(actor, () => actor.Body.SecondaryHand.RemoveItem(false), row, "removeShieldFromOffHand")) yield return w;
                            }
                            foreach (object w in ObserveChange(actor, () => actor.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(Firearm("Pistol"))), row, "drawPistolIntoEmptyOffHandControl")) yield return w;
                            if (potionItem != null && actor.Body.QuickSlots.Any())
                            {
                                Game.Instance.Player.Inventory.Add(potionItem);
                                foreach (object w in ObserveChange(actor, () => actor.Body.QuickSlots.First().InsertItem(potionItem), row, "retrievePotionIntoQuickSlot")) yield return w;
                                row["potionInQuickSlot"] = ReferenceEquals(actor.Body.QuickSlots.First().MaybeItem, potionItem);
                            }
                        }
                    }
                    finally
                    {
                        Game.Instance.IsPaused = true;
                        if (granted != null) actor.Descriptor.Progression.Features.RemoveFact(granted);
                        foreach (ItemEntity item in new[] { (ItemEntity)shieldItem, potionItem, actor.Body.SecondaryHand.MaybeItem })
                        {
                            if (item == null) continue;
                            if (item.HoldingSlot != null) item.HoldingSlot.RemoveItem(false);
                            if (item.Collection != null) item.Collection.Remove(item);
                        }
                        actor.CombatState.LeaveCombat();
                    }
                    ReleaseWitness(actor, target);
                }
            }
            finally
            {
                Restore(silenced);
            }
        }

        // ---- R1-F12: turn-based feint expiry and Greater Feint's in-window allied melee ----

        private IEnumerator<object> DualPistolFeintTurnBased()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["feintTurnBased"] = rows;
            var silenced = SilenceOthers();
            r6 = new R6Rules();
            IDisposable subscription = EventBus.Subscribe(r6);
            try
            {
                foreach (object w in Round2Step("turnBasedExpiry", rows, () => R7TurnBasedExpiry(from, to, rows))) yield return w;
                foreach (bool greater in new[] { false, true })
                    foreach (object w in Round2Step("greaterFeintAllyFirst-" + (greater ? "with" : "control"), rows, () => R7GreaterFeintAllyFirst(from, to, rows, greater))) yield return w;
            }
            finally
            {
                subscription.Dispose();
                Restore(silenced);
            }
        }

        private IEnumerable<object> R7TurnBasedExpiry(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["turnBasedExpiry"] = row;
            row["fixture"] = "turn-based mode; two synthetic level-1 Gunslinger performers A and B (+200 Persuasion) and one hostile target (Dexterity 20) with " +
                "the fixture main character in the fight so a turn order forms. A feints on its own first turn and B on its own first turn (ordinary " +
                "commands); every turn ends through the turn controller's own ForceToEnd (performers after acting, others at once). At each turn change " +
                "the turn's unit and both performers' strict feint effects on the target are recorded, until both have ended or 30 turn changes.";
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            Vector3 dir = (to - from).normalized;
            UnitEntityData a = FeintPerformer("R7TbFeintA", from);
            UnitEntityData b = FeintPerformer("R7TbFeintB", from + Vector3.Cross(dir, Vector3.up).normalized * 2.5f);
            r6.Actors.Add(a); r6.Actors.Add(b);
            UnitEntityData target = R6FeintTarget(a, from + dir * 4f);
            UnitEntityData mainCharacter = game.Player.MainCharacter.Value;
            try
            {
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
                Fight(a, target);
                Fight(b, target);
                mainCharacter.JoinCombat();
                if (!target.Memory.Contains(mainCharacter)) target.Memory.Add(mainCharacter);
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                controller.Activate();
                var trace = new JArray();
                row["turns"] = trace;
                bool aDone = false, bDone = false;
                TurnController last = null;
                double startedReal = Time.realtimeSinceStartup;
                int changes = 0;
                while (changes < 30 && Time.realtimeSinceStartup < startedReal + 240)
                {
                    TurnController current = controller.CurrentTurn;
                    if (current == null || (current.Status != TurnController.TurnStatus.Acting && current.Status != TurnController.TurnStatus.Preparing))
                    {
                        yield return null;
                        continue;
                    }
                    if (!ReferenceEquals(current, last))
                    {
                        last = current;
                        changes++;
                        string who = current.Unit == a ? "A" : current.Unit == b ? "B" : current.Unit == target ? "target" : current.Unit == mainCharacter ? "main" : current.Unit.CharacterName;
                        var entry = new JObject
                        {
                            ["turn"] = changes, ["unit"] = who, ["round"] = game.TurnBasedCombatController == null ? null : (JToken)R7Round(controller),
                            ["aEffect"] = R6FeintOf(target, a) != null, ["bEffect"] = R6FeintOf(target, b) != null
                        };
                        trace.Add(entry);
                        if (current.Unit == a && !aDone)
                        {
                            var attempt = new JObject(); entry["feint"] = attempt;
                            foreach (object w in R6FeintAttempt(a, target, attempt, false)) yield return w;
                            aDone = true;
                            entry["aEffectAfterFeint"] = R6FeintOf(target, a) != null;
                        }
                        else if (current.Unit == b && !bDone)
                        {
                            var attempt = new JObject(); entry["feint"] = attempt;
                            foreach (object w in R6FeintAttempt(b, target, attempt, false)) yield return w;
                            bDone = true;
                            entry["bEffectAfterFeint"] = R6FeintOf(target, b) != null;
                        }
                        entry["aEffectAtTurnEnd"] = R6FeintOf(target, a) != null;
                        entry["bEffectAtTurnEnd"] = R6FeintOf(target, b) != null;
                        if (aDone && bDone && R6FeintOf(target, a) == null && R6FeintOf(target, b) == null && changes > 2) break;
                        if (controller.CurrentTurn == current) current.ForceToEnd(true);
                    }
                    yield return null;
                }
                row["aFeinted"] = aDone;
                row["bFeinted"] = bDone;
                row["aEffectAtEnd"] = R6FeintOf(target, a) != null;
                row["bEffectAtEnd"] = R6FeintOf(target, b) != null;
            }
            finally
            {
                r6.Actors.Remove(a); r6.Actors.Remove(b);
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
                foreach (UnitEntityData unit in new[] { a, b, target, mainCharacter })
                    if (unit != null && unit.CombatState != null) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                controller.Activate();
            }
            RemoveWitness(b); spawned.Remove(b); observer.Units.Remove(b);
            ReleaseWitness(a, target);
        }

        private static JToken R7Round(CombatController controller)
        {
            PropertyInfo round = controller.GetType().GetProperty("RoundNumber", Any) ?? controller.GetType().GetProperty("Round", Any);
            return round == null ? null : JToken.FromObject(round.GetValue(controller, null));
        }

        private IEnumerable<object> R7GreaterFeintAllyFirst(Vector3 from, Vector3 to, JObject rows, bool greater)
        {
            string key = "greaterFeintAllyFirst-" + (greater ? "with" : "control");
            var row = new JObject();
            rows[key] = row;
            row["fixture"] = "real time; a synthetic level-1 Gunslinger performer with Call of the Wild's Improved Feint" + (greater ? " and Greater Feint" : " (control: no Greater Feint)") +
                "; a target with Dexterity 20 (CantMove); an adjacent ally with a native shortsword whose melee attack is the first follow-up after the " +
                "feint (no shot before it). At the ally's attack roll the target's buffs with their casters, the target's AC and flat-footed AC, and the " +
                "roll's target AC and flat-footed state are recorded.";
            Game.Instance.IsPaused = true;
            Vector3 dir = (to - from).normalized;
            UnitEntityData actor = FeintPerformer("R7GreaterFeint", from);
            AddFeat(actor, CotwImprovedFeint);
            if (greater) AddFeat(actor, CotwGreaterFeint);
            r6.Actors.Add(actor);
            UnitEntityData target = R6FeintTarget(actor, from + dir * 4f);
            UnitEntityData melee = Gunslinger("R7MeleeAlly", target.Position - dir * 1.2f + Vector3.Cross(dir, Vector3.up).normalized * 0.6f, 1, 20);
            melee.IsBrainActive = false;
            Equip(melee, ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem));
            melee.View.HandsEquipment.UpdateAll();
            observer.Shooters.Add(melee);
            var rolls = new R7AttackRollWatch { Attacker = melee, Target = target, Performer = actor };
            IDisposable watch = EventBus.Subscribe(rolls);
            try
            {
                Fight(actor, target);
                Fight(melee, target);
                // The engine's flat-footed rule also holds while the target cannot act in combat yet or does not remember the
                // attacker; both are settled before the feint so only the feint's effects differ between the rows.
                if (!target.Memory.Contains(melee)) target.Memory.Add(melee);
                if (!target.Memory.Contains(actor)) target.Memory.Add(actor);
                // Combat time must run for the target's first combat tick (the probe keeps the game paused otherwise).
                Game.Instance.IsPaused = false;
                yield return Until("the target able to act in combat", () => target.CombatState.CanActInCombat, 20);
                Game.Instance.IsPaused = true;
                yield return GameSeconds(0.4);
                row["targetCanActBeforeFeint"] = target.CombatState.CanActInCombat;
                row["targetRemembersAllyBeforeFeint"] = target.Memory.Contains(melee);
                row["targetAc"] = target.Descriptor.Stats.AC.ModifiedValue;
                row["targetFlatFootedAc"] = target.Descriptor.Stats.AC.FlatFooted;
                foreach (object w in R6FeintAttempt(actor, target, row, false)) yield return w;
                double feintAt = Now();
                row["targetBuffsAfterFeint"] = R7Buffs(target, actor, melee);
                // Immediately before the swing the target is in combat and past its initiative wait (otherwise the engine's own
                // flat-footed rule applies to any attacker), while the feint's effects are still running.
                if (!target.IsInCombat) Fight(melee, target);
                Game.Instance.IsPaused = false;
                yield return Until("the target able to act before the swing", () => target.CombatState.CanActInCombat, 8);
                Game.Instance.IsPaused = true;
                row["targetCanActAtSwing"] = target.CombatState.CanActInCombat;
                row["targetBuffsAtSwing"] = R7Buffs(target, actor, melee);
                melee.CombatState.Cooldown.StandardAction = 0f;
                var swing = new UnitAttack(target) { IsSingleAttack = true };
                swing.IgnoreCooldown(null);
                melee.Commands.Run(swing);
                double swingStart = Now();
                yield return Until("ally melee attack", () => swing.IsFinished || Now() > swingStart + 10, 40);
                yield return GameSeconds(0.3);
                row["allySwingSecondsAfterFeint"] = Math.Round(swingStart - feintAt, 2);
                row["allySwingResult"] = swing.Result.ToString();
                row["allyRolls"] = rolls.Rolls;
            }
            finally
            {
                watch.Dispose();
                r6.Actors.Remove(actor);
                observer.Shooters.Remove(melee);
            }
            RemoveWitness(melee); spawned.Remove(melee); observer.Units.Remove(melee);
            ReleaseWitness(actor, target);
        }

        private static JArray R7Buffs(UnitEntityData target, UnitEntityData performer, UnitEntityData ally)
        {
            return new JArray(target.Descriptor.Buffs.RawFacts.OfType<Buff>().Select(b => new JObject
            {
                ["buff"] = b.Blueprint.name,
                ["caster"] = b.MaybeContext == null || b.MaybeContext.MaybeCaster == null ? "none" :
                    ReferenceEquals(b.MaybeContext.MaybeCaster, performer) ? "performer" : ReferenceEquals(b.MaybeContext.MaybeCaster, ally) ? "ally" : "other",
                ["secondsLeft"] = TimeLeft(b),
                ["components"] = new JArray(b.Blueprint.ComponentsArray.Where(c => c != null).Select(c => c.GetType().Name))
            }));
        }

        private sealed class R7AttackRollWatch : IGlobalRulebookHandler<Kingmaker.RuleSystem.Rules.RuleAttackRoll>
        {
            internal UnitEntityData Attacker, Target, Performer;
            internal readonly JArray Rolls = new JArray();
            public void OnEventAboutToTrigger(Kingmaker.RuleSystem.Rules.RuleAttackRoll evt)
            {
                if (evt.Initiator != Attacker || evt.Target != Target) return;
                Rolls.Add(new JObject { ["stage"] = "about-to-trigger", ["targetBuffs"] = R7Buffs(Target, Performer, Attacker),
                    ["targetCanActInCombat"] = Target.CombatState.CanActInCombat, ["targetRemembersAttacker"] = Target.Memory.Contains(Attacker),
                    ["targetLosesDexterityCondition"] = Target.Descriptor.State.HasCondition(UnitCondition.LoseDexterityToAC),
                    ["targetHelpless"] = Target.Descriptor.State.IsHelpless });
            }
            public void OnEventDidTrigger(Kingmaker.RuleSystem.Rules.RuleAttackRoll evt)
            {
                if (evt.Initiator != Attacker || evt.Target != Target) return;
                Rolls.Add(new JObject
                {
                    ["stage"] = "did-trigger", ["targetAc"] = evt.TargetAC, ["flatFooted"] = evt.IsTargetFlatFooted,
                    ["natural"] = (int)evt.Roll, ["result"] = evt.Result.ToString(), ["weapon"] = evt.Weapon == null ? null : evt.Weapon.Blueprint.name
                });
            }
        }

        // ---- R4-F4: the respec carry-over skip is scoped to the rebuilt unit and its frame ----

        private static bool _respecInterrupt;
        private static Action _respecDuring;
        private static HarmonyInstance _respecHarmony;
        private static UnitEntityData _respecReplacement;

        private static void R7CreateUnitVacuumPostfix(UnitEntityData __result)
        {
            if (!_respecInterrupt) return;
            _respecInterrupt = false;
            _respecReplacement = __result;
            Action during = _respecDuring;
            _respecDuring = null;
            if (during != null) during();
            throw new InvalidOperationException("induced interruption of the respec rebuild (harness)");
        }

        private IEnumerator<object> DualPistolQuickDrawRespecScope()
        {
            var rows = new JObject();
            Record["quickDrawRespecScope"] = rows;
            rows["fixture"] = "the quick-draw-build-A save in a fresh process with Call of the Wild and Proper Flanking 2 (its main character holds the " +
                "fallback Quick Draw and the provider fact it grants). A harness postfix on Game.CreateUnitVacuum (called inside the native respec after " +
                "the product's carry-over scope opens) grants the provider's Quick Draw to another character, then throws, interrupting the respec " +
                "before its carry-over and before the product's respec postfix. Afterwards the provider fact is granted to a third character in the " +
                "same frame and to a fourth on a later frame; then the migrated character is rebuilt by an ordinary native respec without Quick Draw.";
            yield return GameSeconds(0.5);
            Game game = Game.Instance;
            UnitEntityData main = game.Player.MainCharacter.Value;
            var provider = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw);
            rows["providerInstalled"] = provider != null;
            if (provider == null) { findings.Add("respec scope: the provider's Quick Draw is not installed"); yield break; }
            rows["beforeRespec"] = QuickDrawOwnership(main);
            UnitEntityData during = SpawnFriendly("R7GrantDuringRespec", main.Position + Vector3.right * 2f);
            UnitEntityData sameFrame = SpawnFriendly("R7GrantSameFrame", main.Position + Vector3.right * 3f);
            UnitEntityData laterFrame = SpawnFriendly("R7GrantLaterFrame", main.Position + Vector3.right * 4f);
            MethodInfo vacuum = typeof(Game).GetMethods(BindingFlags.Instance | BindingFlags.Public).FirstOrDefault(m => m.Name == "CreateUnitVacuum");
            rows["createUnitVacuumFound"] = vacuum != null;
            if (vacuum == null) yield break;
            _respecHarmony = _respecHarmony ?? HarmonyInstance.Create("kmg.loadercompat.respec-scope");
            _respecHarmony.Patch(vacuum, null, new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("R7CreateUnitVacuumPostfix", Any)), null);
            var log = new ProductLogTap("quick-draw");
            try
            {
                var interrupted = new JObject(); rows["interruptedRespec"] = interrupted;
                _respecDuring = () => interrupted["duringGrantAdded"] = during.Descriptor.AddFact(provider) != null;
                _respecInterrupt = true;
                bool paused = game.IsPaused;
                game.IsPaused = true;
                try { game.Player.RespecCompanion(main, null); interrupted["threw"] = false; }
                catch (Exception exception) { interrupted["threw"] = true; interrupted["exception"] = (exception.InnerException ?? exception).Message; }
                interrupted["duringGrantHolds"] = during.Descriptor.HasFact(provider);
                interrupted["sameFrameGrantAdded"] = sameFrame.Descriptor.AddFact(provider) != null;
                interrupted["sameFrameGrantHolds"] = sameFrame.Descriptor.HasFact(provider);
                // The replacement unit the failed rebuild created (it carries the respecced unit's identity): granted the
                // provider fact after unwinding, in the same frame.
                UnitEntityData replacement = _respecReplacement;
                _respecReplacement = null;
                var replacementRow = new JObject(); interrupted["replacement"] = replacementRow;
                replacementRow["created"] = replacement != null;
                if (replacement != null)
                {
                    replacementRow["sameUniqueIdAsMigrated"] = replacement.UniqueId == main.UniqueId;
                    replacementRow["distinctDescriptor"] = !ReferenceEquals(replacement.Descriptor, main.Descriptor);
                    replacementRow["frameOfGrant"] = Time.frameCount;
                    replacementRow["grantAdded"] = replacement.Descriptor.AddFact(provider) != null;
                    replacementRow["holdsProvider"] = replacement.Descriptor.HasFact(provider);
                    var aldori = ResourcesLibrary.GetBlueprints<BlueprintFeature>()
                        .FirstOrDefault(f => f != null && f.name == "AldoriSwordLordQuickDrawDuelingMasteryFeature");
                    var prerequisite = aldori == null ? null : aldori.GetComponents<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteFeature>()
                        .FirstOrDefault(x => x.Feature == provider);
                    replacementRow["providerPrerequisitePasses"] = prerequisite != null && prerequisite.Check(null, replacement.Descriptor, null);
                    replacementRow["effectiveQuickDraw"] = (bool)Product("KingmakerGunslinger.QuickDraw.QuickDrawRuntime")
                        .GetMethod("HasQuickDraw", Any).Invoke(null, new object[] { replacement.Descriptor });
                }
                game.IsPaused = paused;
                yield return null;
                yield return null;
                interrupted["laterFrameGrantAdded"] = laterFrame.Descriptor.AddFact(provider) != null;
                interrupted["laterFrameGrantHolds"] = laterFrame.Descriptor.HasFact(provider);
                interrupted["mainCharacterUnchanged"] = ReferenceEquals(game.Player.MainCharacter.Value, main);
                interrupted["mainAfterInterruption"] = QuickDrawOwnership(game.Player.MainCharacter.Value);
                yield return GameSeconds(0.3);
            }
            finally
            {
                _respecInterrupt = false;
                _respecDuring = null;
                _respecHarmony.Unpatch(vacuum, HarmonyPatchType.Postfix, "kmg.loadercompat.respec-scope");
                rows["productLog"] = log.Lines;
                log.Dispose();
            }
            foreach (UnitEntityData unit in new[] { during, sameFrame, laterFrame }) { RemoveWitness(unit); spawned.Remove(unit); observer.Units.Remove(unit); }
            // The existing drop control on the same character, after the interruption.
            var drop = new JObject(); rows["dropAfterInterruption"] = drop;
            Pick[] picks = { new Pick(BasicFeatSelection, ToughnessFeat), new Pick(BasicFeatSelection, PointBlankShotFeat),
                new Pick(CombatFeatSelection, ImprovedInitiativeFeat) };
            foreach (object w in RespecInto(drop, "respec", picks, null, null, null)) yield return w;
            if (!RespecCommitted(drop, "respec")) yield break;
            yield return GameSeconds(0.3);
            drop["afterRespec"] = QuickDrawOwnership(Game.Instance.Player.MainCharacter.Value);
        }
    }
}
