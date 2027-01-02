using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// The real action bar buttons of the two deeds that charge grit through the ability itself, Deadeye and Gunslinger's Dodge, without and
    /// with True Grit chosen for them, at 0, 1 and 3 grit: the number drawn on the button, whether it is grey, what a press does and what it costs.
    /// The selected main character is given the deeds, the grit and the choice by the fixture and gives them back.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class FaultLog : IDisposable
        {
            internal int DividedByZero;
            internal FaultLog() { Application.logMessageReceived += OnLog; }
            private void OnLog(string text, string stack, LogType type)
            {
                if (type == LogType.Exception && text.Contains("DivideByZeroException")) DividedByZero++;
            }
            public void Dispose() { Application.logMessageReceived -= OnLog; }
        }

        private static ActionBarIndexSlot BarButton(int place)
        {
            return ActionBarManager.Instance.GetComponentsInChildren<ActionBarIndexSlot>(true).Single(slot => (int)Member(slot, "m_Index") == place);
        }

        private IEnumerator<object> TrueGritButtons()
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            BlueprintFeature gritFeature = Blueprint<BlueprintFeature>("gritFeature");
            var rows = new JArray();
            Record["presses"] = rows;
            var photos = new JArray();
            Record["screenshots"] = photos;
            const int place = 9;
            MechanicActionBarSlot oldSlot = main.UISettings.GetSlot(place, main);
            bool hadGrit = main.Descriptor.Resources.ContainsResource(grit);
            Expect(!hadGrit && !main.Descriptor.HasFact(gritFeature), "the main character already has grit");
            int wisdom = main.Stats.Wisdom.BaseValue;
            var given = new List<Kingmaker.Blueprints.Facts.BlueprintUnitFact>();
            var states = new List<BlueprintBuff>();
            using (var faults = new FaultLog())
            {
                try
                {
                    // The Gunslinger's own Grit feature brings the grit and raises its maximum with Wisdom. The grit alone holds 1.
                    main.Stats.Wisdom.BaseValue = 20;
                    given.Add(gritFeature);
                    main.Descriptor.AddFact(gritFeature);
                    main.Descriptor.Resources.Restore(grit, 100);
                    Record["maximumGrit"] = Grit(main);
                    Expect(Grit(main) >= 3, "the fixture's character cannot hold 3 grit");
                    // With the selection event, or the game clears the bar and fades it out.
                    SelectAsPlayer(main);
                    foreach (object wait in Frames(40)) yield return wait;
                    foreach (string deed in new[] { "deadeye", "dodge" })
                    {
                        BlueprintAbility ability = Blueprint<BlueprintAbility>(deed);
                        BlueprintBuff state = Blueprint<BlueprintBuff>(deed + "State");
                        states.Add(state);
                        BlueprintFeature choice = ResourcesLibrary.GetBlueprints<BlueprintFeature>().Single(value => value.name == "KMG_TrueGrit_" + (deed == "deadeye" ? "Deadeye" : "GunslingersDodge"));
                        Expect(!main.Descriptor.HasFact(ability) && !main.Descriptor.HasFact(choice), "the main character already has " + deed);
                        given.Add(ability);
                        given.Add(choice);
                        main.Descriptor.AddFact(ability);
                        foreach (bool chosen in new[] { false, true })
                        {
                            if (chosen) main.Descriptor.AddFact(choice);
                            foreach (int amount in new[] { 0, 1, 3 })
                            {
                                var row = new JObject { ["deed"] = deed, ["trueGrit"] = chosen };
                                rows.Add(row);
                                string title = deed + (chosen ? " with True Grit" : "") + " at " + amount;
                                main.Commands.InterruptAll(true);
                                foreach (Buff buff in main.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(value => ReferenceEquals(value.Blueprint, state)).ToArray()) buff.Remove();
                                main.Descriptor.Resources.Restore(grit, 100);
                                if (Grit(main) > amount) main.Descriptor.Resources.Spend(grit, Grit(main) - amount);
                                row["gritBefore"] = Grit(main);
                                Expect(Grit(main) == amount, title + ": the fixture did not reach this grit");
                                main.CombatState.Cooldown.SwiftAction = main.CombatState.Cooldown.StandardAction = main.CombatState.Cooldown.MoveAction = 0f;
                                int faultsBefore = faults.DividedByZero;
                                main.UISettings.SetSlot(new MechanicActionBarSlotAbility { Ability = main.Descriptor.Abilities.GetAbility(ability).Data, Unit = main }, place);
                                ActionBarIndexSlot button = BarButton(place);
                                try { button.Set(main); } catch (Exception exception) { row["drawingFailed"] = exception.GetType().Name; }
                                foreach (object wait in Frames(20)) yield return wait;
                                row["barShown"] = button.gameObject.activeInHierarchy;
                                Expect((bool)row["barShown"], title + ": the action bar is hidden, so nothing was seen");
                                row["buttonShowsTheDeed"] = ReferenceEquals(SlotFact(button), ability);
                                row["numberOnTheButton"] = button.Count.text;
                                row["buttonGrey"] = button.Disable.gameObject.activeInHierarchy;
                                if (amount == 3) foreach (object wait in CaptureIcon(photos, deed + (chosen ? "-true-grit" : ""))) yield return wait;
                                var earlier = new HashSet<object>(main.Commands.Raw.Concat(main.Commands.Queue).Where(value => value != null));
                                try { button.OnClick(); } catch (Exception exception) { row["pressFailed"] = exception.GetType().Name; }
                                UnitUseAbility order = main.Commands.Raw.Concat(main.Commands.Queue).OfType<UnitUseAbility>().FirstOrDefault(value => !earlier.Contains(value));
                                row["pressMadeAnOrder"] = order != null && ReferenceEquals(order.Spell.Blueprint, ability);
                                if (order != null) yield return Finished(order);
                                yield return GameSeconds(0.3);
                                row["orderResult"] = order == null ? null : order.Result.ToString();
                                row["deedActive"] = OnUnit(main, state) != null;
                                row["gritAfter"] = Grit(main);
                                row["divisionsByZeroLogged"] = faults.DividedByZero - faultsBefore;
                                bool usable = amount > 0;
                                Expect((bool)row["buttonShowsTheDeed"], title + ": the button did not hold the deed");
                                Expect(row["drawingFailed"] == null && row["pressFailed"] == null && (int)row["divisionsByZeroLogged"] == 0, title + ": the button threw");
                                Expect((string)row["numberOnTheButton"] == amount.ToString() && (bool)row["buttonGrey"] == !usable, title + ": the button shows '" + row["numberOnTheButton"] + "', grey " + row["buttonGrey"]);
                                Expect((bool)row["pressMadeAnOrder"] == usable && (bool)row["deedActive"] == usable, title + ": a press " + (usable ? "did not use the deed" : "used the deed without grit"));
                                Expect(amount - Grit(main) == (usable && !chosen ? 1 : 0), title + ": the use cost " + (amount - Grit(main)) + " grit");
                            }
                            if (chosen) main.Descriptor.RemoveFact(choice);
                        }
                        main.Descriptor.RemoveFact(ability);
                    }
                }
                finally
                {
                    main.Commands.InterruptAll(true);
                    foreach (Buff buff in main.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(value => states.Contains(value.Blueprint)).ToArray()) buff.Remove();
                    main.UISettings.SetSlot(oldSlot, place);
                    foreach (var fact in given) if (main.Descriptor.HasFact(fact)) main.Descriptor.RemoveFact(fact);
                    if (!hadGrit && main.Descriptor.Resources.ContainsResource(grit)) main.Descriptor.Resources.Remove(grit);
                    main.Stats.Wisdom.BaseValue = wisdom;
                    BarButton(place).Set(main);
                }
            }
            Expect(main.Stats.Wisdom.BaseValue == wisdom, "the character's Wisdom was not put back");
            Expect(given.All(fact => !main.Descriptor.HasFact(fact)) && !main.Descriptor.Resources.ContainsResource(grit), "the fixture's deeds or grit stayed on the main character");
        }
    }
}
