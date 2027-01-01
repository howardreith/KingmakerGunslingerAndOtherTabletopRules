using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        private static T Element<T>(List<UnityEngine.Object> made, string name) where T : ScriptableObject
        {
            T value = ScriptableObject.CreateInstance<T>();
            value.name = name;
            made.Add(value);
            return value;
        }

        /// <summary>
        /// An ability whose component, or whose action deep inside a component, is replaced within the same array while its user is held.
        /// The game's own questions are asked in the same frame: whether it is offered, why not, and what becomes of an order.
        /// </summary>
        private IEnumerable<object> TentacleHandEdits(TentacleStage stage)
        {
            var rows = new JObject();
            Record["handEdits"] = rows;
            UnitEntityData foe = stage.Foe;
            foe.Stats.AdditionalCMD.BaseValue += 80;
            stage.Main.Position = stage.Centre - stage.Away * 12f;
            UnitEntityData gunner = Gunslinger("TentacleHandEdits", stage.Centre, 11, 18);
            gunner.IsBrainActive = false;
            gunner.Stats.HitPoints.BaseValue = 300;
            yield return Running("the gunslinger", () => gunner.IsInState, 10);
            gunner.JoinCombat();
            var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            BlueprintComponent loading = reload.ComponentsArray.Single(component => component.GetType().Name == "ReloadTestMusketAbilityLogic");
            var made = new List<UnityEngine.Object>();
            tentacles.Own("the edited abilities", () => { foreach (UnityEngine.Object value in made) UnityEngine.Object.Destroy(value); });
            var supplies = new AmmunitionScope();
            using (tentacles.Hold("ammunition", supplies.Dispose))
            {
                foreach (bool nested in new[] { false, true })
                    foreach (bool becomesLegal in new[] { true, false })
                    {
                        string name = (nested ? "nestedStrike" : "loading") + (becomesLegal ? "BecomesLegal" : "BecomesImpossible");
                        var row = new JObject();
                        rows[name] = row;
                        // One harmless effect: a condition that is always met and holds one action, which is either empty or a strike.
                        var empty = Element<Conditional>(made, "KMG_ProbeEmpty");
                        empty.ConditionsChecker = new ConditionsChecker();
                        empty.IfTrue = new ActionList();
                        empty.IfFalse = new ActionList();
                        var strike = Element<ContextActionMeleeAttack>(made, "KMG_ProbeStrike");
                        var condition = Element<Conditional>(made, "KMG_ProbeCondition");
                        condition.ConditionsChecker = new ConditionsChecker();
                        condition.IfTrue = new ActionList { Actions = new GameAction[] { empty } };
                        condition.IfFalse = new ActionList();
                        var effect = Element<AbilityEffectRunAction>(made, "KMG_ProbeEffect");
                        effect.Actions = new ActionList { Actions = new GameAction[] { condition } };
                        BlueprintAbility ability = UnityEngine.Object.Instantiate(reload);
                        made.Add(ability);
                        ability.name = "KMG_Probe_" + name;
                        // The reload is a free action. This one has a price, so that a refusal has something to spare.
                        ability.ActionType = UnitCommand.CommandType.Standard;
                        BlueprintComponent[] components = { effect };
                        ability.ComponentsArray = components;
                        // The game keeps the components that have a say in this once it has asked. Asked now, it keeps none, so that afterwards only the
                        // rule about free hands can refuse the ability, and never the reload's own check, which would outlast its removal.
                        row["gameChecks"] = ability.AvailabilityProviders.Length + ability.CasterCheckers.Length + ability.TargetCheckers.Length;
                        GameAction[] actions = condition.IfTrue.Actions;
                        Action forbid = () => { if (nested) actions[0] = strike; else components[0] = loading; };
                        Action allow = () => { if (nested) actions[0] = empty; else components[0] = effect; };
                        string expected = nested ? "two-handed" : "reload";

                        ItemEntityWeapon weapon = Equip(gunner, Firearm(nested ? "Musket" : "Pistol"));
                        PaperMode(gunner, false);
                        SetRounds(weapon, nested);
                        supplies.Exactly(20, 20, 0);
                        gunner.Descriptor.Abilities.RemoveFact(ability);
                        var fact = gunner.Descriptor.AddFact<Ability>(ability);
                        Conjure(stage, stage.Caster, stage.Centre, 20);
                        yield return Running("the hold", () => OnUnit(gunner, stage.Held) != null, 10);
                        Ready(gunner);
                        yield return Running("the weapon in hand", WaitSeconds(0.6), 10);
                        row["held"] = OnUnit(gunner, stage.Held) != null;
                        var data = new AbilityData(fact);
                        int rounds = PistolRounds(weapon), started = Time.frameCount;
                        UnitUseAbility order;
                        if (becomesLegal)
                        {
                            forbid();
                            for (int i = 0; i < 3; i++) { row["offeredBefore"] = data.IsAvailableForCast; row["reasonBefore"] = data.GetUnavailableReason(); }
                            allow();
                            row["offeredAfter"] = data.IsAvailableForCast;
                            order = new UnitUseAbility(data, gunner);
                            gunner.Commands.Run(order);
                        }
                        else
                        {
                            allow();
                            for (int i = 0; i < 3; i++) row["offeredBefore"] = data.IsAvailableForCast;
                            // An order starts at the next tick at the earliest, so the edit comes before that.
                            order = new UnitUseAbility(data, gunner);
                            gunner.Commands.Run(order);
                            row["waiting"] = !order.IsStarted && !order.IsFinished;
                            forbid();
                            row["offeredAfter"] = data.IsAvailableForCast;
                            row["reasonAfter"] = data.GetUnavailableReason();
                        }
                        row["sameFrame"] = Time.frameCount == started;
                        row["sameArray"] = ReferenceEquals(ability.ComponentsArray, components) && ReferenceEquals(condition.IfTrue.Actions, actions);
                        row["price"] = order.Type.ToString();
                        var debit = new ActionDebitWatch();
                        Action look = () => debit.Look(gunner.CombatState.Cooldown.StandardAction, gunner.CombatState.Cooldown.MoveAction);
                        look();
                        yield return Running(name, () => { look(); return order.IsFinished && (order.ExecutionProcess == null || order.ExecutionProcess.IsEnded); }, 6);
                        Func<bool> later = WaitSeconds(0.5);
                        yield return Running("the moment after " + name, () => { look(); return later(); }, 5);
                        row["finished"] = order.IsFinished;
                        row["acted"] = order.IsActed;
                        row["result"] = order.Result.ToString();
                        row["roundsSpent"] = rounds - PistolRounds(weapon);
                        row["powderSpent"] = 20 - (int)supplies.Counts()["blackPowder"];
                        row["booked"] = new JObject { ["looks"] = debit.Looks, ["standard"] = Math.Round(debit.Standard, 2), ["move"] = Math.Round(debit.Move, 2) };
                        if (!becomesLegal)
                        {
                            // The same ability once more, allowed again: this is what the refused order would have cost.
                            allow();
                            var control = new UnitUseAbility(data, gunner);
                            var paid = new ActionDebitWatch();
                            gunner.Commands.Run(control);
                            yield return Running("the control of " + name, () => { paid.Look(gunner.CombatState.Cooldown.StandardAction, gunner.CombatState.Cooldown.MoveAction); return control.IsFinished; }, 6);
                            row["control"] = new JObject { ["acted"] = control.IsActed, ["result"] = control.Result.ToString(), ["standard"] = Math.Round(paid.Standard, 2) };
                            Expect(control.IsActed && control.Result == UnitCommand.ResultType.Success && paid.PaidStandard, name + ": the allowed order did not cost a standard action, so the refusal proves nothing");
                        }
                        row["heldToTheEnd"] = OnUnit(gunner, stage.Held) != null;
                        gunner.Commands.InterruptAll(true);
                        gunner.Descriptor.Abilities.RemoveFact(ability);
                        yield return FieldsEnd(stage);

                        Expect((string)row["price"] == "Standard", name + ": the order had no price");
                        Expect((int)row["gameChecks"] == 0, name + ": another check than the one about hands can refuse this ability");
                        Expect((bool)row["held"] && (bool)row["heldToTheEnd"], name + ": the hold was lost, so nothing was tested");
                        Expect((bool)row["sameFrame"] && (bool)row["sameArray"], name + ": the edit was not made in place and in one frame");
                        Expect((int)row["roundsSpent"] == 0 && (int)row["powderSpent"] == 0, name + ": it cost ammunition");
                        if (becomesLegal)
                        {
                            Expect(!(bool)row["offeredBefore"] && ((string)row["reasonBefore"]).Contains(expected), name + ": the impossible ability was offered, or gave another reason");
                            Expect((bool)row["offeredAfter"] && (bool)row["acted"] && (string)row["result"] == "Success", name + ": an old answer stopped the legal order");
                            Expect(debit.PaidStandard, name + ": the legal order did not cost a standard action");
                        }
                        else
                        {
                            Expect((bool)row["offeredBefore"] && (bool)row["waiting"], name + ": the legal order was not given");
                            Expect(!(bool)row["offeredAfter"] && ((string)row["reasonAfter"]).Contains(expected), name + ": an old answer still offered it");
                            Expect((bool)row["finished"] && !(bool)row["acted"] && (string)row["result"] != "Success", name + ": the impossible order was carried out");
                            Expect(debit.Free, name + ": the refusal cost an action");
                        }
                    }
            }
        }
    }
}
