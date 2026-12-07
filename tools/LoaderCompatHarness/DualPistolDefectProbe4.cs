using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// R1-F6 in turn-based mode: a reaction reserved on the actor's turn against a foe whose budget is full; the foe's own
    /// turn then starts (the engine refills its attacks of opportunity to the same count). The reservation is declined, not
    /// charged to the foe's new turn. And R1-F1's legacy Overhaul alias out of combat from the start.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> DualPistolBudgetTurnBased()
        {
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            game.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var silenced = SilenceOthers();
            var row = new JObject();
            Record["budgetTurnBased"] = row;
            row["fixture"] = "turn-based mode; a level-1 Gunslinger with one empty early pistol and a free hand, an adjacent Combat Reflexes foe with its full budget, and the fixture main character in the fight so a turn order forms. On the actor's turn its Reload Firearm provokes (one reservation); an induced delay holds the product's reaction-dispatch tick (harness Harmony prefix) while the actor's turn is ended and other turns are ended through the turn controller's own ForceToEnd until the foe's own turn starts (the engine refills the foe's attacks of opportunity there); the dispatch is then released.";
            UnitEntityData actor = Gunslinger("TurnBudgetWitness", from, 1, 20);
            actor.IsBrainActive = false;
            UnitEntityData foe = ThreateningFoe(actor, from + Vector3.forward * 1.3f, true);
            ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
            actor.View.HandsEquipment.UpdateAll();
            actor.Descriptor.Stats.HitPoints.AddModifier(500, (GameLogicComponent)null, ModifierDescriptor.None);
            UnitEntityData mainCharacter = game.Player.MainCharacter.Value;
            var ammunition = new AmmunitionScope();
            var onActor = new RollCounter { Attacker = foe, Target = actor };
            IDisposable subscription = EventBus.Subscribe(onActor);
            try
            {
                ammunition.Exactly(4, 4, 0);
                SetRounds(pistol, false);
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
                foreach (object w in Engage(actor, foe)) yield return w;
                mainCharacter.JoinCombat();
                if (!foe.Memory.Contains(mainCharacter)) foe.Memory.Add(mainCharacter);
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                controller.Activate();
                foreach (object w in WaitWitnessTurn(actor, controller, row, "turnsBeforeActor")) yield return w;
                if (!WitnessTurnReady(actor, controller)) { findings.Add("turn budget: the actor never got a turn"); yield break; }
                TurnController actorTurn = controller.CurrentTurn;
                row["foeAtActorTurn"] = FoeBudget(foe);
                int generation = BudgetGeneration(foe);
                HoldDispatch(true);
                UnitUseAbility use = Use(actor, (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"), actor, row);
                // Game time does not advance while the held reaction keeps the actor's command waiting in turn-based mode, so
                // this waits (in real time) for the product's own reservation rather than for game seconds.
                yield return Until("the reload's reaction reservation", () => PendingReservations() > 0, 15);
                row["pendingReservationsAfterUse"] = PendingReservations();
                row["reactionsAfterReserve"] = onActor.Count;
                row["foeAfterReserve"] = FoeBudget(foe);
                // End the actor's turn, then other turns, until the foe's own turn starts.
                var seen = new JArray();
                row["turnsUntilFoe"] = seen;
                string last = null;
                yield return Until("the foe's turn", () =>
                {
                    TurnController current = controller.CurrentTurn;
                    string now = current == null ? "none" : (current.Unit == actor ? "actor" : current.Unit == foe ? "foe" : current.Unit.CharacterName) +
                        ":" + current.Status;
                    if (now != last && seen.Count < 40) { seen.Add(now); last = now; }
                    if (current != null && current.Unit != foe &&
                        (current.Status == TurnController.TurnStatus.Acting || current.Status == TurnController.TurnStatus.Preparing))
                        current.ForceToEnd(true);
                    return current != null && current.Unit == foe && current != actorTurn &&
                        (current.Status == TurnController.TurnStatus.Acting || current.Status == TurnController.TurnStatus.Preparing);
                }, 60);
                row["foeTurnReached"] = controller.CurrentTurn != null && controller.CurrentTurn.Unit == foe;
                row["foeAtItsTurn"] = FoeBudget(foe);
                row["generationChangedAtFoeTurn"] = BudgetGeneration(foe) != generation;
                row["reactionsWhileHeld"] = onActor.Count;
                row["pendingReservationsAtFoeTurn"] = PendingReservations();
                HoldDispatch(false);
                yield return GameSeconds(1.5);
                row["reactionsAfterRelease"] = onActor.Count;
                row["foeAfterRelease"] = FoeBudget(foe);
                row["reloadCommand"] = Used(use);
                row["pistolAfter"] = Loaded(pistol);
                row["ammunitionAfter"] = ammunition.Counts();
            }
            finally
            {
                HoldDispatch(false);
                subscription.Dispose();
                ammunition.Dispose();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
                foreach (UnitEntityData unit in new[] { actor, foe, mainCharacter })
                    if (unit != null && unit.CombatState != null) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                controller.Activate();
                Restore(silenced);
            }
            ReleaseWitness(actor, foe);
        }

        private static int PendingReservations()
        {
            var pending = Product(ProvocationType).GetField("Pending", Any).GetValue(null) as System.Collections.ICollection;
            return pending == null ? -1 : pending.Count;
        }

        /// <summary>The legacy Overhaul alias binds and repairs its own command's pistol, out of combat from the start.</summary>
        private IEnumerator<object> DualPistolOverhaulAlias()
        {
            Game.Instance.IsPaused = true;
            var row = new JObject();
            Record["overhaulAlias"] = row;
            row["fixture"] = "two Broken early pistols on a level-1 Gunslinger out of combat (no hostile ever spawned) with a Gunsmith's Kit; the legacy Overhaul alias ability fact is added as an older save carries it; its command is constructed with the off hand selected, then the toggle switches to the main hand before it acts";
            UnitEntityData actor = Gunslinger("OverhaulOnlyWitness", Near(2f, 0f), 1, 20);
            actor.IsBrainActive = false;
            ItemEntityWeapon primary = Equip(actor, Firearm("Pistol"));
            var secondary = new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.SecondaryHand.InsertItem(secondary);
            actor.View.HandsEquipment.UpdateAll();
            var kit = (BlueprintItem)Member(ProductStatic(Bootstrap, "GunsmithingSupplies"), "GunsmithKit");
            var inventory = Game.Instance.Player.Inventory;
            int kitsBefore = inventory.Count(kit);
            if (kitsBefore == 0) inventory.Add(kit, 1);
            try
            {
                SetState(primary, StateOf(0, "Broken"));
                SetState(secondary, StateOf(0, "Broken"));
                var overhaul = (BlueprintAbility)ProductStatic(Bootstrap, "OverhaulTestMusketAbility");
                if (actor.Descriptor.Abilities.GetAbility(overhaul) == null) actor.Descriptor.AddFact(overhaul);
                Ability fact = actor.Descriptor.Abilities.GetAbility(overhaul);
                row["aliasFact"] = fact != null;
                if (fact == null) yield break;
                SelectionToggle(actor).IsOn = true;
                yield return GameSeconds(0.3);
                row["partyInCombat"] = Game.Instance.Player.IsInCombat;
                var command = new UnitUseAbility(new AbilityData(fact), new TargetWrapper(actor));
                row["boundPistol"] = Which(actor, BoundTo(command.Spell), primary, secondary);
                SelectionToggle(actor).IsOn = false;
                yield return GameSeconds(0.3);
                row["commandAvailableAfterToggle"] = command.Spell.IsAvailable;
                row["slotAvailableAfterToggle"] = new AbilityData(fact).IsAvailable;
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                double started = Now();
                yield return Until("overhaul", () => (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 14, 30);
                yield return GameSeconds(0.4);
                row["result"] = Used(command);
                row["after"] = Pair(primary, secondary);
                row["kitsAfter"] = inventory.Count(kit);
            }
            finally
            {
                int extra = inventory.Count(kit) - kitsBefore;
                if (extra > 0) inventory.Remove(kit, extra);
            }
            RemoveWitness(actor); spawned.Remove(actor); observer.Units.Remove(actor);
        }
    }
}
