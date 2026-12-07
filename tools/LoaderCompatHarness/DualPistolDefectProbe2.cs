using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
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
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Round 4 defect fixes, natively (commands and deeds): a queued deed's eligibility and delivery follow the pistol of
    /// its own command, also for two orders from one action-slot ability; a deed armed for a pistol no longer held is
    /// replaced by arming again, and a rolled-back Stunning Shot keeps its pistol; explicit Lightning Reload refuses when
    /// its priced action changed; another character's paper toggle leaves a queued reload valid; an attack with neither
    /// pistol keeps its place; the legacy Overhaul alias repairs the pistol its command was created for.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string NativeLargeBite = "48647a4517e6512419e937f7a617ea5c";

        private static ItemEntityWeapon BoundTo(AbilityData ability)
        {
            return (ItemEntityWeapon)Product(BindingType).GetMethod("BoundTo", Any).Invoke(null, new object[] { ability });
        }

        private static ItemEntityWeapon ArmedItem(Buff marker)
        {
            return (ItemEntityWeapon)Product(BindingType).GetMethod("ArmedItem", Any).Invoke(null, new object[] { marker });
        }

        private static string Which(UnitEntityData actor, ItemEntityWeapon item, ItemEntityWeapon primary, ItemEntityWeapon secondary)
        {
            if (item == null) return null;
            if (ReferenceEquals(item, primary)) return "primary";
            if (ReferenceEquals(item, secondary)) return "secondary";
            return "other:" + Hand(actor, item);
        }

        private IEnumerator<object> DualPistolDefects2()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["defects2"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (string deed in new[] { "StunningShot", "DeathsShot" })
                    foreach (object w in Round2Step("deedBinding-" + deed, rows, () => DeedBindingCase(deed, from, to, rows))) yield return w;
                foreach (object w in Round2Step("staleMarker", rows, () => StaleMarkerCase(from, to, rows))) yield return w;
                foreach (object w in Round2Step("markerRollback", rows, () => MarkerRollbackCase(from, to, rows))) yield return w;
                foreach (bool change in new[] { true, false })
                    foreach (object w in Round2Step("lightningPrice", rows, () => LightningPriceCase(from, rows, change))) yield return w;
                foreach (string mode in new[] { "changed-before-holster", "changed-during-holster", "control" })
                    foreach (object w in Round2Step("lightningHolsterPrice", rows, () => LightningHolsterPriceCase(from, rows, mode))) yield return w;
                foreach (string mode in new[] { "other-character-toggles", "own-toggle-changes" })
                    foreach (object w in Round2Step("paperToggle", rows, () => PaperToggleCase(from, rows, mode))) yield return w;
                foreach (bool limb in new[] { true, false })
                    foreach (object w in Round2Step("otherLimb", rows, () => OtherLimbCase(from, to, rows, limb))) yield return w;
                // The Overhaul alias runs in its own never-in-combat session (dualPistolOverhaulAlias).
            }
            finally
            {
                Restore(silenced);
            }
        }

        // ---- R1-F1: a deed command's own pistol, and two orders from one action-slot ability ----

        private IEnumerable<object> DeedBindingCase(string deed, Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["deedBinding-" + deed] = row;
            row["fixture"] = "Gunslinger 19, two early pistols; one AbilityData object stands for the deed's action-bar slot and every command is constructed from it (as the action bar does); the Use Off-Hand Pistol toggle is switched between constructing and acting";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness(deed + "BindWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary, 19);
            object set = Member(ProductStatic(Bootstrap, "GunslingerClass"), deed);
            var arm = (BlueprintAbility)Member(set, "Ability");
            var marker = (BlueprintBuff)Member(set, "ArmedMarker");
            var log = new ProductLogTap("dual.");
            try
            {
                Ability fact = actor.Descriptor.Abilities.GetAbility(arm);
                row["granted"] = fact != null;
                if (fact == null) yield break;
                var slot = new AbilityData(fact);
                Fight(actor, target);
                yield return GameSeconds(0.3);

                // Loaded off hand, empty main hand: constructed with the off hand selected, then the toggle switches.
                SetRounds(primary, false);
                SetRounds(secondary, true);
                // The toggle's selection takes effect on the next ticks: each switch is given 0.3 game seconds.
                SelectionToggle(actor).IsOn = true;
                yield return GameSeconds(0.3);
                var first = new UnitUseAbility(slot, new TargetWrapper(actor));
                SelectionToggle(actor).IsOn = false;
                yield return GameSeconds(0.3);
                var single = new JObject();
                row["toggleSwitchedAfterConstruct"] = single;
                single["commandOwnsAbilityData"] = !ReferenceEquals(first.Spell, slot);
                single["boundPistol"] = Which(actor, BoundTo(first.Spell), primary, secondary);
                single["slotAvailableNow"] = slot.IsAvailable;
                single["commandAvailableNow"] = first.Spell.IsAvailable;
                actor.CombatState.Cooldown.SwiftAction = 0f;
                actor.CombatState.Cooldown.StandardAction = 0f;
                first.IgnoreCooldown(null);
                actor.Commands.Run(first);
                double started = Now();
                yield return Until("first arm", () => (first.IsFinished && (first.ExecutionProcess == null || first.ExecutionProcess.IsEnded)) || Now() > started + 8, 30);
                yield return GameSeconds(0.3);
                single["result"] = Used(first);
                Buff armed = OnUnit(actor, marker);
                single["markerArmed"] = armed != null;
                single["armedFor"] = armed == null ? null : Which(actor, ArmedItem(armed), primary, secondary);
                if (armed != null) actor.Descriptor.Buffs.RemoveFact(armed);

                // Two orders from the same slot ability: the first with the off hand selected, the second with the main.
                SetRounds(primary, true);
                SetRounds(secondary, true);
                SelectionToggle(actor).IsOn = true;
                yield return GameSeconds(0.3);
                var offOrder = new UnitUseAbility(slot, new TargetWrapper(actor));
                SelectionToggle(actor).IsOn = false;
                yield return GameSeconds(0.3);
                var mainOrder = new UnitUseAbility(slot, new TargetWrapper(actor));
                var two = new JObject();
                row["twoOrdersOneSlot"] = two;
                two["distinctAbilityData"] = !ReferenceEquals(offOrder.Spell, mainOrder.Spell);
                two["firstOrderBound"] = Which(actor, BoundTo(offOrder.Spell), primary, secondary);
                two["secondOrderBound"] = Which(actor, BoundTo(mainOrder.Spell), primary, secondary);
                two["slotBound"] = Which(actor, BoundTo(slot), primary, secondary);
                offOrder.IgnoreCooldown(null);
                actor.CombatState.Cooldown.SwiftAction = 0f;
                actor.Commands.Run(offOrder);
                started = Now();
                yield return Until("first order", () => (offOrder.IsFinished && (offOrder.ExecutionProcess == null || offOrder.ExecutionProcess.IsEnded)) || Now() > started + 8, 30);
                yield return GameSeconds(0.3);
                two["firstOrderResult"] = Used(offOrder);
                armed = OnUnit(actor, marker);
                two["armedForAfterFirst"] = armed == null ? null : Which(actor, ArmedItem(armed), primary, secondary);
                two["secondOrderAvailableWhileFirstArmed"] = mainOrder.Spell.IsAvailable;
                mainOrder.IgnoreCooldown(null);
                actor.CombatState.Cooldown.SwiftAction = 0f;
                actor.Commands.Run(mainOrder);
                started = Now();
                yield return Until("second order", () => (mainOrder.IsFinished && (mainOrder.ExecutionProcess == null || mainOrder.ExecutionProcess.IsEnded)) || Now() > started + 8, 30);
                yield return GameSeconds(0.3);
                two["secondOrderResult"] = Used(mainOrder);
                two["markersAfter"] = actor.Descriptor.Buffs.RawFacts.OfType<Buff>().Count(b => b.Blueprint == marker);
                armed = OnUnit(actor, marker);
                two["armedForAfterSecond"] = armed == null ? null : Which(actor, ArmedItem(armed), primary, secondary);
                row["productLog"] = log.Lines;
            }
            finally { log.Dispose(); }
            ReleaseWitness(actor, target);
        }

        // ---- R3-F1: a deed armed for a pistol that is no longer held ----

        private IEnumerable<object> StaleMarkerCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["staleMarker"] = row;
            row["fixture"] = "Gunslinger 19, two loaded early pistols; Stunning Shot armed for the main hand, then the main-hand pistol is replaced by an identical new pistol (removed and disposed; the new one inserted and loaded)";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("StaleWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary, 19);
            object set = Member(ProductStatic(Bootstrap, "GunslingerClass"), "StunningShot");
            var arm = (BlueprintAbility)Member(set, "Ability");
            var marker = (BlueprintBuff)Member(set, "ArmedMarker");
            var stunned = (BlueprintBuff)Member(set, "Stunned");
            var log = new ProductLogTap("dual.", "stunning");
            ItemEntityWeapon replacement = null;
            try
            {
                SetRounds(primary, true);
                SetRounds(secondary, true);
                SelectionToggle(actor).IsOn = false;
                Fight(actor, target);
                yield return GameSeconds(0.3);
                actor.CombatState.Cooldown.SwiftAction = 0f;
                UnitUseAbility first = Use(actor, arm, actor, row);
                double started = Now();
                yield return Until("arm", () => (first.IsFinished && (first.ExecutionProcess == null || first.ExecutionProcess.IsEnded)) || Now() > started + 8, 30);
                yield return GameSeconds(0.3);
                Buff armed = OnUnit(actor, marker);
                row["armedFor"] = armed == null ? null : Which(actor, ArmedItem(armed), primary, secondary);

                actor.Body.PrimaryHand.RemoveItem(false);
                if (primary.Collection != null) primary.Collection.Remove(primary);
                replacement = new ItemEntityWeapon(Firearm("Pistol"));
                actor.Body.PrimaryHand.InsertItem(replacement);
                actor.View.HandsEquipment.UpdateAll();
                SetRounds(replacement, true);
                yield return GameSeconds(0.3);
                row["afterReplacement"] = new JObject
                {
                    ["markerStillArmed"] = OnUnit(actor, marker) != null,
                    ["armedPistolHeld"] = armed != null && (ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon, ArmedItem(armed)) ||
                        ReferenceEquals(actor.Body.SecondaryHand.MaybeWeapon, ArmedItem(armed))),
                    ["canArmAgain"] = Available(actor, arm)
                };
                actor.CombatState.Cooldown.SwiftAction = 0f;
                UnitUseAbility again = Use(actor, arm, actor, row);
                started = Now();
                yield return Until("arm again", () => (again.IsFinished && (again.ExecutionProcess == null || again.ExecutionProcess.IsEnded)) || Now() > started + 8, 30);
                yield return GameSeconds(0.3);
                row["armAgainResult"] = Used(again);
                row["markersAfterArmAgain"] = actor.Descriptor.Buffs.RawFacts.OfType<Buff>().Count(b => b.Blueprint == marker);
                armed = OnUnit(actor, marker);
                row["armedForAfterArmAgain"] = armed == null ? null : (ReferenceEquals(ArmedItem(armed), replacement) ? "replacement" : Which(actor, ArmedItem(armed), primary, secondary));
                row["gritBeforeShot"] = GritOf(actor);
                int before = observer.Shots.Count;
                actor.CombatState.Cooldown.StandardAction = 0f;
                var shot = new UnitAttack(target) { IsSingleAttack = true };
                shot.IgnoreCooldown(null);
                actor.Commands.Run(shot);
                started = Now();
                yield return Until("armed shot", () => shot.IsFinished || Now() > started + 8, 30);
                yield return GameSeconds(0.5);
                row["shot"] = new JObject
                {
                    ["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["weapon"] = ReferenceEquals(s.Key.Weapon, replacement) ? "replacement" : Hand(actor, s.Key.Weapon), ["result"] = s.Key.Result.ToString() })),
                    ["markerAfter"] = OnUnit(actor, marker) != null,
                    ["gritAfter"] = GritOf(actor),
                    ["targetStunned"] = target.Descriptor.Buffs.RawFacts.Any(b => b.Blueprint == stunned)
                };
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                primary.Dispose();
            }
            ReleaseWitness(actor, target);
        }

        // ---- R3-F1: a rolled-back Stunning Shot keeps its pistol ----

        private static BlueprintBuff _refusedBuff;

        private static bool RefuseBuffPrefix(BlueprintBuff __0, ref Buff __result)
        {
            if (_refusedBuff == null || !ReferenceEquals(__0, _refusedBuff)) return true;
            __result = null;
            return false;
        }

        private IEnumerable<object> MarkerRollbackCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["markerRollback"] = row;
            row["fixture"] = "Gunslinger 19, two loaded early pistols, Stunning Shot armed for the off hand; the target's Fortitude is lowered so the save fails; an induced fault: a harness Harmony prefix makes BuffCollection.AddBuff refuse the native Stunned buff (returns null) for this one shot, so the attack handler rolls back";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("RollbackWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary, 19);
            object set = Member(ProductStatic(Bootstrap, "GunslingerClass"), "StunningShot");
            var arm = (BlueprintAbility)Member(set, "Ability");
            var marker = (BlueprintBuff)Member(set, "ArmedMarker");
            var stunned = (BlueprintBuff)Member(set, "Stunned");
            var harmony = HarmonyInstance.Create("kmg.loadercompat.defects.rollback");
            MethodInfo addBuff = typeof(BuffCollection).GetMethod("AddBuff", new[] { typeof(BlueprintBuff), typeof(MechanicsContext), typeof(TimeSpan?) });
            var log = new ProductLogTap("stunning", "dual.");
            try
            {
                SetRounds(primary, false);
                SetRounds(secondary, true);
                target.Descriptor.Stats.SaveFortitude.BaseValue = -60;
                SelectionToggle(actor).IsOn = true;
                Fight(actor, target);
                yield return GameSeconds(0.3);
                actor.CombatState.Cooldown.SwiftAction = 0f;
                UnitUseAbility use = Use(actor, arm, actor, row);
                double started = Now();
                yield return Until("arm", () => (use.IsFinished && (use.ExecutionProcess == null || use.ExecutionProcess.IsEnded)) || Now() > started + 8, 30);
                yield return GameSeconds(0.3);
                Buff armed = OnUnit(actor, marker);
                row["armedFor"] = armed == null ? null : Which(actor, ArmedItem(armed), primary, secondary);
                row["gritBefore"] = GritOf(actor);
                harmony.Patch(addBuff, new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("RefuseBuffPrefix", Any)), null, null);
                _refusedBuff = stunned;
                int before = observer.Shots.Count;
                actor.CombatState.Cooldown.StandardAction = 0f;
                var shot = new UnitAttack(target) { IsSingleAttack = true };
                shot.IgnoreCooldown(null);
                actor.Commands.Run(shot);
                started = Now();
                yield return Until("shot", () => shot.IsFinished || Now() > started + 8, 30);
                yield return GameSeconds(0.5);
                _refusedBuff = null;
                harmony.Unpatch(addBuff, HarmonyPatchType.Prefix, harmony.Id);
                Buff restored = OnUnit(actor, marker);
                row["shot"] = new JObject
                {
                    ["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["hand"] = Hand(actor, s.Key.Weapon), ["result"] = s.Key.Result.ToString() })),
                    ["markerRestored"] = restored != null,
                    ["restoredMarkerIsNewInstance"] = restored != null && !ReferenceEquals(restored, armed),
                    ["restoredFor"] = restored == null ? null : Which(actor, ArmedItem(restored), primary, secondary),
                    ["gritAfter"] = GritOf(actor),
                    ["targetStunned"] = target.Descriptor.Buffs.RawFacts.Any(b => b.Blueprint == stunned)
                };
                // The restored marker is still used only by its own pistol: a main-hand shot leaves it armed.
                SetRounds(primary, true);
                SelectionToggle(actor).IsOn = false;
                before = observer.Shots.Count;
                actor.CombatState.Cooldown.StandardAction = 0f;
                var mainShot = new UnitAttack(target) { IsSingleAttack = true };
                mainShot.IgnoreCooldown(null);
                actor.Commands.Run(mainShot);
                started = Now();
                yield return Until("main shot", () => mainShot.IsFinished || Now() > started + 8, 30);
                yield return GameSeconds(0.5);
                row["mainHandShotAfterRollback"] = new JObject
                {
                    ["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["hand"] = Hand(actor, s.Key.Weapon), ["result"] = s.Key.Result.ToString() })),
                    ["markerStillArmed"] = OnUnit(actor, marker) != null
                };
                row["productLog"] = log.Lines;
            }
            finally
            {
                _refusedBuff = null;
                try { harmony.Unpatch(addBuff, HarmonyPatchType.Prefix, harmony.Id); } catch (Exception) { }
                log.Dispose();
            }
            ReleaseWitness(actor, target);
        }

        // ---- R3-F2: explicit Lightning Reload commits only the price it was created at ----

        private IEnumerable<object> LightningPriceCase(Vector3 from, JObject rows, bool change)
        {
            var row = new JObject();
            rows[change ? "lightningPrice-changedWhileQueued" : "lightningPrice-control"] = row;
            row["fixture"] = "one empty early pistol, Lightning Reload granted, no Rapid Reload; paper mode on, so the command is priced Free with paper cartridges; " +
                (change ? "paper mode is switched off after the command is constructed and before it acts (delivery would now be a Swift loose reload)" : "nothing changes (control)");
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("LightningPriceWitness", from, 1, 20);
            actor.IsBrainActive = false;
            ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
            actor.View.HandsEquipment.UpdateAll();
            object lightning = Member(ProductStatic(Bootstrap, "GunslingerClass"), "LightningReload");
            actor.Descriptor.Progression.Features.AddFeature((BlueprintFeature)Member(lightning, "Feature"));
            var ability = (BlueprintAbility)Member(lightning, "Ability");
            var used = (BlueprintBuff)Member(lightning, "UsedMarker");
            var ammunition = new AmmunitionScope();
            var log = new ProductLogTap("lightning", "deeds");
            try
            {
                ammunition.Exactly(4, 4, 4);
                SetRounds(pistol, false);
                PaperMode(actor, true);
                yield return GameSeconds(0.2);
                Ability fact = actor.Descriptor.Abilities.GetAbility(ability);
                row["granted"] = fact != null;
                if (fact == null) yield break;
                var command = new UnitUseAbility(new AbilityData(fact), new TargetWrapper(actor));
                row["constructedCommandType"] = command.Type.ToString();
                if (change) PaperMode(actor, false);
                row["slotActionTypeWhenRun"] = new AbilityData(fact).RuntimeActionType.ToString();
                row["gritBefore"] = GritOf(actor);
                actor.CombatState.Cooldown.SwiftAction = 0f;
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                double started = Now();
                yield return Until("lightning", () => (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 8, 30);
                yield return GameSeconds(0.3);
                row["result"] = Used(command);
                row["pistolAfter"] = Loaded(pistol);
                row["usedMarkerOn"] = OnUnit(actor, used) != null;
                row["gritAfter"] = GritOf(actor);
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                ammunition.Dispose();
            }
            observer.Units.Remove(actor);
            RemoveWitness(actor);
            spawned.Remove(actor);
        }

        // ---- Lightning Reload's price is checked before the holster is offered, and again after its reaction ----

        private IEnumerable<object> LightningHolsterPriceCase(Vector3 from, JObject rows, string mode)
        {
            var row = new JObject();
            rows["lightningHolsterPrice-" + mode] = row;
            row["fixture"] = "two early pistols drawn (main empty, off hand loaded), Gun Twirling's free holster with Quick Draw (the loading hand is " +
                "freed by a provoking holster), Lightning Reload granted, no Rapid Reload, paper mode on, so the explicit command for the main " +
                "pistol is priced Free with paper cartridges; an adjacent Combat Reflexes foe. " +
                (mode == "changed-before-holster" ? "Paper mode is switched off after the command is constructed and before it acts." :
                 mode == "changed-during-holster" ? "The holster's reaction is reserved and held by an induced dispatch delay (harness prefix on the product's reaction-dispatch tick); paper mode is switched off while it is held, then the reaction is released and resolves." :
                 "Nothing changes (control).");
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("LightningHolsterWitness", from, 1, 20);
            actor.IsBrainActive = false;
            UnitEntityData foe = ThreateningFoe(actor, from + Vector3.forward * 1.3f, true);
            ItemEntityWeapon primary = Equip(actor, Firearm("Pistol"));
            var secondary = new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.SecondaryHand.InsertItem(secondary);
            actor.View.HandsEquipment.UpdateAll();
            HandlingFeats(actor);
            actor.Descriptor.Stats.HitPoints.AddModifier(500, (GameLogicComponent)null, ModifierDescriptor.None);
            object lightning = Member(ProductStatic(Bootstrap, "GunslingerClass"), "LightningReload");
            actor.Descriptor.Progression.Features.AddFeature((BlueprintFeature)Member(lightning, "Feature"));
            var ability = (BlueprintAbility)Member(lightning, "Ability");
            var used = (BlueprintBuff)Member(lightning, "UsedMarker");
            var ammunition = new AmmunitionScope();
            var onActor = new RollCounter { Attacker = foe, Target = actor };
            IDisposable subscription = EventBus.Subscribe(onActor);
            var log = new ProductLogTap("lightning", "handling.");
            try
            {
                ammunition.Exactly(4, 4, 4);
                SetRounds(primary, false);
                SetRounds(secondary, true);
                PaperMode(actor, true);
                SelectionToggle(actor).IsOn = false;
                foreach (object w in Engage(actor, foe)) yield return w;
                yield return GameSeconds(0.2);
                Ability fact = actor.Descriptor.Abilities.GetAbility(ability);
                row["granted"] = fact != null;
                if (fact == null) yield break;
                row["foeBefore"] = FoeBudget(foe);
                row["ammunitionBefore"] = ammunition.Counts();
                row["gritBefore"] = GritOf(actor);
                var command = new UnitUseAbility(new AbilityData(fact), new TargetWrapper(actor));
                row["constructedCommandType"] = command.Type.ToString();
                row["boundPistol"] = Which(actor, BoundTo(command.Spell), primary, secondary);
                if (mode == "changed-before-holster") PaperMode(actor, false);
                if (mode == "changed-during-holster") HoldDispatch(true);
                actor.CombatState.Cooldown.SwiftAction = 0f;
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                double started = Now();
                if (mode == "changed-during-holster")
                {
                    // Real time: the held reaction keeps the command waiting.
                    yield return Until("the holster's reaction reservation", () => PendingReservations() > 0, 15);
                    row["pendingReservationsWhenChanged"] = PendingReservations();
                    row["reactionsWhenChanged"] = onActor.Count;
                    PaperMode(actor, false);
                    HoldDispatch(false);
                }
                yield return Until("lightning", () => (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 20, 40);
                yield return GameSeconds(1.5);
                row["result"] = Used(command);
                row["reactionsOnActor"] = onActor.Count;
                row["foeAfter"] = FoeBudget(foe);
                row["after"] = Pair(primary, secondary);
                row["usedMarkerOn"] = OnUnit(actor, used) != null;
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
            }
            ReleaseWitness(actor, foe);
        }

        // ---- R3-F3: another character's paper toggle ----

        private IEnumerable<object> PaperToggleCase(Vector3 from, JObject rows, string mode)
        {
            var row = new JObject();
            rows["paperToggle-" + mode] = row;
            row["fixture"] = "two gunslingers with one empty early pistol each, paper mode on for both; the first constructs Reload Firearm, then " +
                (mode == "other-character-toggles" ? "the second character's paper toggle is switched off and on again" : "the first character's own paper toggle is switched off (control: its own price changes)") +
                ", then the first character's command acts";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("PaperOwner", from, 1, 20);
            UnitEntityData other = Gunslinger("PaperOther", from + Vector3.back * 3f, 1, 20);
            actor.IsBrainActive = false;
            other.IsBrainActive = false;
            ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
            Equip(other, Firearm("Pistol"));
            var ammunition = new AmmunitionScope();
            var log = new ProductLogTap("ability.");
            try
            {
                ammunition.Exactly(4, 4, 4);
                SetRounds(pistol, false);
                PaperMode(actor, true);
                PaperMode(other, true);
                yield return GameSeconds(0.2);
                var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                Ability fact = actor.Descriptor.Abilities.GetAbility(reload);
                var command = new UnitUseAbility(new AbilityData(fact), new TargetWrapper(actor));
                if (mode == "other-character-toggles")
                {
                    PaperMode(other, false);
                    PaperMode(other, true);
                }
                else PaperMode(actor, false);
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                double started = Now();
                yield return Until("reload", () => (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 10, 30);
                yield return GameSeconds(0.3);
                row["result"] = Used(command);
                row["pistolAfter"] = Loaded(pistol);
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                ammunition.Dispose();
            }
            foreach (UnitEntityData unit in new[] { actor, other })
            {
                observer.Units.Remove(unit);
                RemoveWitness(unit);
                spawned.Remove(unit);
            }
        }

        // ---- R3-F7: an attack that uses neither pistol ----

        private IEnumerable<object> OtherLimbCase(Vector3 from, Vector3 to, JObject rows, bool limb)
        {
            var row = new JObject();
            rows[limb ? "otherLimb-bite" : "otherLimb-control"] = row;
            row["fixture"] = "two empty early pistols with no reload route (auto-use off); an adjacent target; " +
                (limb ? "a native bite limb added through UnitBody.AddAdditionalLimb (the call native limb facts make)" : "no limb (control)");
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("LimbWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary, 6);
            int index = -1;
            var sequence = new AttackSequence();
            sequence.Units.Add(actor);
            IDisposable subscription = EventBus.Subscribe(sequence);
            var log = new ProductLogTap("dual.");
            try
            {
                actor.AutoUseAbility = null;
                SetRounds(primary, false);
                SetRounds(secondary, false);
                target.Position = actor.Position + (to - from).normalized * 1.2f;
                if (limb) index = actor.Body.AddAdditionalLimb(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeLargeBite));
                Fight(actor, target);
                yield return GameSeconds(0.5);
                string reason = null;
                object[] args = { actor, reason };
                row["factoryAllows"] = (bool)Product("KingmakerGunslinger.Firing.DualFirearmAttackRuntime").GetMethods(Any)
                    .Single(m => m.Name == "MayConstructAttack" && m.GetParameters().Length == 2).Invoke(null, args);
                row["factoryReason"] = (string)args[1];
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                var command = new UnitAttack(target) { ForceFullAttack = true };
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                double started = Now();
                yield return Until("limb attack", () => command.IsFinished || Now() > started + 10, 30);
                yield return GameSeconds(0.5);
                row["commandResult"] = command.Result.ToString();
                row["plannedAttacks"] = command.AllAttacks == null ? null : new JArray(command.AllAttacks.Select(a => a.Weapon == null ? "none" : a.Weapon.Blueprint.name));
                row["attacks"] = sequence.Rows;
                row["after"] = Pair(primary, secondary);
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                subscription.Dispose();
                if (index >= 0) actor.Body.RemoveAdditionalLimb(index);
            }
            ReleaseWitness(actor, target);
        }

        // ---- R1-F1: the legacy Overhaul alias binds and repairs its command's own pistol ----

        private IEnumerable<object> OverhaulAliasCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["overhaulAlias"] = row;
            row["fixture"] = "two Broken early pistols out of combat with a Gunsmith's Kit; the legacy Overhaul alias ability fact is added as an older save carries it; its command is constructed with the off hand selected, then the toggle switches to the main hand before it acts";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("OverhaulWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            var kit = (BlueprintItem)Member(ProductStatic(Bootstrap, "GunsmithingSupplies"), "GunsmithKit");
            var inventory = Game.Instance.Player.Inventory;
            int kitsBefore = inventory.Count(kit);
            if (kitsBefore == 0) inventory.Add(kit, 1);
            var log = new ProductLogTap("dual.", "repair");
            try
            {
                SetState(primary, StateOf(0, "Broken"));
                SetState(secondary, StateOf(0, "Broken"));
                RemoveWitness(target); spawned.Remove(target); observer.Units.Remove(target);
                foreach (UnitEntityData unit in Game.Instance.State.Units.Where(u => u != null && u.IsInCombat).ToArray())
                    unit.CombatState.LeaveCombat();
                double settle = Now();
                yield return Until("party out of combat", () => !Game.Instance.Player.IsInCombat || Now() > settle + 6, 30);
                var overhaul = (BlueprintAbility)ProductStatic(Bootstrap, "OverhaulTestMusketAbility");
                if (actor.Descriptor.Abilities.GetAbility(overhaul) == null) actor.Descriptor.AddFact(overhaul);
                Ability fact = actor.Descriptor.Abilities.GetAbility(overhaul);
                row["aliasFact"] = fact != null;
                if (fact == null) yield break;
                SelectionToggle(actor).IsOn = true;
                yield return GameSeconds(0.3);
                var command = new UnitUseAbility(new AbilityData(fact), new TargetWrapper(actor));
                row["boundPistol"] = Which(actor, BoundTo(command.Spell), primary, secondary);
                SelectionToggle(actor).IsOn = false;
                row["commandAvailableAfterToggle"] = command.Spell.IsAvailable;
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                double started = Now();
                yield return Until("overhaul", () => (command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded)) || Now() > started + 14, 30);
                yield return GameSeconds(0.4);
                row["result"] = Used(command);
                row["after"] = Pair(primary, secondary);
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                int extra = inventory.Count(kit) - kitsBefore;
                if (extra > 0) inventory.Remove(kit, extra);
            }
            observer.Shooters.Remove(actor);
            observer.Units.Remove(actor);
            RemoveWitness(actor);
            spawned.Remove(actor);
        }
    }
}
