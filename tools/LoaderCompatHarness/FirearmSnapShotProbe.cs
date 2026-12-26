using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Call of the Wild's Snap Shot feats with firearms. Every reaction is provoked through the game's own engagement
    /// controller, so its threat, budget and command rules decide; the probe only sets the starting state and counts.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class SnapCase
        {
            internal string Name, Held = "Pistol", Focus = "Pistol", By = "engine";
            internal bool Improved, Greater, Loaded = true, Auto, Paper, Rapid, Wrecked, Reflexes, Twice, Deadeye, Sword, TurnBased;
            internal int Powder = 20, PaperCount = 20;
            internal double Meters = 1.3;
            // What the repaired build must do: shots, reloads, opportunities spent and the foe's answers to a reload.
            internal int Shots, Reloads, Spent, Answers;
        }

        private static readonly SnapCase[] SnapCases =
        {
            new SnapCase { Name = "crossbow-first", Held = "Crossbow", Focus = "LightCrossbow", Shots = 1, Spent = 1 },
            new SnapCase { Name = "loaded", Shots = 1, Spent = 1 },
            new SnapCase { Name = "loaded-musket", Held = "Musket", Focus = "Musket", Shots = 1, Spent = 1 },
            new SnapCase { Name = "loaded-blunderbuss", Held = "Blunderbuss", Focus = "Blunderbuss", Shots = 1, Spent = 1 },
            new SnapCase { Name = "loaded-other-firearm-focus", Focus = "Musket" },
            new SnapCase { Name = "loaded-crossbow-focus", Focus = "LightCrossbow" },
            new SnapCase { Name = "crossbow-control", Held = "Crossbow", Focus = "LightCrossbow", Shots = 1, Spent = 1 },
            new SnapCase { Name = "crossbow-pistol-focus", Held = "Crossbow", Focus = "Pistol" },
            new SnapCase { Name = "empty-automatic-off", Loaded = false, Paper = true, Rapid = true },
            new SnapCase { Name = "empty-paid-reload", Loaded = false, Auto = true },
            new SnapCase { Name = "empty-no-cartridges", Loaded = false, Auto = true, Paper = true, Rapid = true, PaperCount = 0 },
            new SnapCase { Name = "empty-free-reload", Loaded = false, Auto = true, Paper = true, Rapid = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 1 },
            new SnapCase { Name = "empty-last-cartridge-twice", Loaded = false, Auto = true, Paper = true, Rapid = true, PaperCount = 1, Reflexes = true, Twice = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 1 },
            new SnapCase { Name = "wrecked", Wrecked = true, Loaded = false, Auto = true, Paper = true, Rapid = true },
            new SnapCase { Name = "reflexes-loaded-twice", Reflexes = true, Twice = true, Shots = 1, Spent = 1 },
            new SnapCase { Name = "reflexes-reload-twice", Reflexes = true, Twice = true, Auto = true, Paper = true, Rapid = true, Shots = 2, Reloads = 1, Spent = 2, Answers = 1 },
            new SnapCase { Name = "sword-beside-empty-pistol", Loaded = false, Sword = true, Shots = 1, Spent = 1 },
            new SnapCase { Name = "reach-basic", Meters = 2.8 },
            new SnapCase { Name = "reach-improved", Meters = 2.8, Improved = true, Shots = 1, Spent = 1 },
            new SnapCase { Name = "reach-improved-crossbow", Held = "Crossbow", Focus = "LightCrossbow", Meters = 2.8, Improved = true, Shots = 1, Spent = 1 },
            new SnapCase { Name = "greater", Improved = true, Greater = true, Shots = 1, Spent = 1 },
            new SnapCase { Name = "greater-crossbow", Held = "Crossbow", Focus = "LightCrossbow", Improved = true, Greater = true, Shots = 1, Spent = 1 },
            new SnapCase { Name = "deadeye-adds-no-reach", Meters = 6, Improved = true, Deadeye = true },
            // The foe's own acts: a shot of its own beside the shooter (that attack is the one "answer"), and walking away.
            new SnapCase { Name = "foe-shoots", By = "shot", Shots = 1, Spent = 1, Answers = 1 },
            new SnapCase { Name = "foe-shoots-empty", By = "shot", Loaded = false, Auto = true, Answers = 1 },
            new SnapCase { Name = "foe-leaves", By = "leave", Shots = 1, Spent = 1 },
            new SnapCase { Name = "foe-leaves-crossbow", By = "leave", Held = "Crossbow", Focus = "LightCrossbow", Shots = 1, Spent = 1 },
            // The foe holds a crossbow here, so the shooter's reload draws no answer from it.
            new SnapCase { Name = "turn-based-free-reload", TurnBased = true, By = "shot", Loaded = false, Auto = true, Paper = true, Rapid = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 1 },
            new SnapCase { Name = "turn-based-foe-shoots", TurnBased = true, By = "shot", Shots = 1, Spent = 1, Answers = 1 },
            new SnapCase { Name = "turn-based-foe-shoots-empty", TurnBased = true, By = "shot", Loaded = false, Auto = true, Answers = 1 },
            new SnapCase { Name = "turn-based-sword-control", TurnBased = true, By = "shot", Loaded = false, Sword = true, Shots = 1, Spent = 1, Answers = 1 }
        };

        private static BlueprintFeature WildFeat(string field)
        {
            Assembly wild = AppDomain.CurrentDomain.GetAssemblies().Single(value => value.GetName().Name == "CallOfTheWild");
            return (BlueprintFeature)wild.GetType("CallOfTheWild.NewFeats").GetField(field, Any).GetValue(null);
        }

        private static JToken Rounds(ItemEntityWeapon weapon) => weapon.Blueprint.IsRanged && FirearmKindNames.Any(kind => ReferenceEquals(Firearm(kind), weapon.Blueprint)) ? Loaded(weapon) : null;

        private IEnumerator<object> FollowUpSnapShot()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            Record["component"] = new JArray(WildFeat("snap_shot").ComponentsArray.Select(value => value.GetType().Name).Distinct());
            Type integration = ProductProbes.Entry().Assembly.GetType("KingmakerGunslinger.Compatibility.CotwFirearmSnapShot", false);
            Record["status"] = integration == null ? "none" : (string)integration.GetProperty("Status", Any).GetValue(null, null);
            Judge((string)Record["status"] == "ready", "the Snap Shot integration is " + Record["status"]);

            CombatController controller = game.TurnBasedCombatController;
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
            controller.Activate();
            CloseTurnTutorial();
            var silenced = SilenceOthers();
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 along = (to - from).normalized;
            UnitEntityData shooter = Gunslinger("SnapShooter", from, 1, 20), foe = SpawnHostile(shooter, from + along * 1.3f), main = game.Player.MainCharacter.Value;
            shooter.IsBrainActive = foe.IsBrainActive = false;
            shooter.Descriptor.Proficiencies.Add(WeaponCategory.LightCrossbow);
            shooter.Stats.AdditionalAttackBonus.BaseValue = 40;
            shooter.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            foe.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            foe.Body.PrimaryHand.InsertItem(new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem)));
            foe.View.HandsEquipment.UpdateAll();
            shooter.Descriptor.AddFact(WildFeat("snap_shot"));
            observer.Shooters.Add(shooter);

            // The feat's own requirement, with each Weapon Focus on its own.
            var gates = new JObject();
            Record["prerequisites"] = gates;
            foreach (string weapon in FirearmKindNames.Concat(new[] { "Longbow", "Longsword" }))
            {
                Feature focus = Give(shooter, WeaponFocusParametrized, weapon);
                foreach (string feat in new[] { "snap_shot", "improved_snap_shot" })
                {
                    // Dexterity, attack bonus and the other feats are left out: only the "one of these" group is compared.
                    bool met = WildFeat(feat).ComponentsArray.OfType<Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite>()
                        .Where(value => value.Group == Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite.GroupType.Any)
                        .Any(value => value.Check(null, shooter.Descriptor, null));
                    gates[feat + "-" + weapon] = met;
                    Judge(met == (weapon != "Longsword"), feat + " with Weapon Focus (" + weapon + "): " + met);
                }
                shooter.Descriptor.RemoveFact(focus);
            }

            var ammunition = new AmmunitionScope();
            repairReleases.Add(ammunition.Dispose);
            var answers = new RollCounter { Attacker = foe, Target = shooter };
            repairReleases.Add(EventBus.Subscribe(answers).Dispose);
            WatchRepairs(shooter);
            var rows = new JObject();
            Record["cases"] = rows;
            game.IsPaused = false;
            try
            {
                Fight(shooter, foe);
                shooter.Memory.Add(foe).Visible = true;
                foe.Memory.Add(shooter).Visible = true;
                // The game allows no reaction before a combatant's own initiative.
                yield return GameSeconds(1);
                shooter.CombatState.Cooldown.Initiative = foe.CombatState.Cooldown.Initiative = 0f;
                yield return Until("both to act in combat", () => shooter.CombatState.CanActInCombat && foe.CombatState.CanActInCombat, 20);
                bool turnBasedOnly = ids.TryGetValue("cases", out string only) && only == "turn-based";
                foreach (SnapCase test in SnapCases.Where(value => value.TurnBased || !turnBasedOnly))
                {
                    if (test.TurnBased && !SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue)
                    {
                        main.JoinCombat();
                        if (!foe.Memory.Contains(main)) foe.Memory.Add(main);
                        game.Player.UpdateIsInCombat();
                        yield return GameSeconds(0.3);
                        SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                        controller.Activate();
                        CloseTurnTutorial();
                        yield return Until("turn-based combat", () => CombatController.IsInTurnBasedCombat() && controller.CurrentTurn != null, 15);
                        foreach (object wait in WaitWitnessTurn(shooter, controller, rows, "turn")) yield return wait;
                    }
                    foreach (object wait in RunSnapCase(test, shooter, foe, from, along, ammunition, answers, rows)) yield return wait;
                    if (!test.TurnBased) continue;
                    // Every turn-based case starts its own turn-based fight.
                    SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                    controller.Activate();
                    yield return GameSeconds(1);
                    Fight(shooter, foe);
                }
                // A natural 1 deals no damage; the ordinary shots are alike, so any of them that hit can be compared.
                double plain = new[] { "loaded", "foe-shoots", "foe-leaves", "empty-free-reload" }.Select(name => SnapBonus(rows, name)).FirstOrDefault(value => !double.IsNaN(value));
                if (!turnBasedOnly) Judge(Math.Abs(SnapBonus(rows, "greater") - plain - 2) < 0.1 &&
                    Math.Abs(SnapBonus(rows, "greater-crossbow") - SnapBonus(rows, "crossbow-control") - 2) < 0.1,
                    "Greater Snap Shot adds " + (SnapBonus(rows, "greater") - plain) + " with a pistol and " +
                    (SnapBonus(rows, "greater-crossbow") - SnapBonus(rows, "crossbow-control")) + " with a crossbow");
            }
            finally
            {
                shooter.CombatState.LeaveCombat();
                foe.CombatState.LeaveCombat();
                main.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
            }

            yield return GameSeconds(0.5);
            foreach (object wait in OpposedSnapShots(shooter, foe, from, along, ammunition, rows)) yield return wait;
            game.IsPaused = true;
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
            controller.Activate();
            Restore(silenced);
        }

        private static double SnapBonus(JObject rows, string name)
        {
            JToken packet = rows[name]?["damage"]?.FirstOrDefault()?["packets"]?.FirstOrDefault();
            if (packet == null) return double.NaN;
            string text = (string)packet;
            int plus = text.LastIndexOf('+'), equal = text.LastIndexOf('=');
            return double.Parse(text.Substring(plus + 1, equal - plus - 1), System.Globalization.CultureInfo.InvariantCulture);
        }

        private IEnumerable<object> RunSnapCase(SnapCase test, UnitEntityData shooter, UnitEntityData foe, Vector3 from, Vector3 along,
            AmmunitionScope ammunition, RollCounter answers, JObject rows)
        {
            var row = new JObject();
            rows[test.Name] = row;
            var added = new List<Fact>();
            row["began"] = Math.Round(Now(), 1);
            shooter.Commands.InterruptAll(true);
            foe.Commands.InterruptAll(true);
            // Out of reach while the case is prepared, so that nothing is provoked early.
            foe.Translocate(from + along * 12f, null);
            ammunition.Exactly(test.Powder, test.Powder, test.PaperCount);
            ItemSlot.IgnoreLock.Retain();
            ItemEntityWeapon weapon;
            try
            {
                if (shooter.Body.SecondaryHand.HasItem) shooter.Body.SecondaryHand.RemoveItem(false);
                weapon = Equip(shooter, test.Held == "Crossbow" ? ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeLightCrossbowGuid) : Firearm(test.Held));
                string held = test.By == "shot" ? NativeLightCrossbowGuid : NativeShortswordItem;
                if (test.TurnBased || foe.Body.PrimaryHand.MaybeWeapon?.Blueprint.AssetGuid != held)
                {
                    Equip(foe, ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(held));
                    foe.View.HandsEquipment.UpdateAll();
                    foe.View.HandsEquipment.ForceSwitch(true);
                }
                if (test.Sword) shooter.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem)));
            }
            finally { ItemSlot.IgnoreLock.Release(); }
            bool firearm = test.Held != "Crossbow";
            if (firearm) SetRounds(weapon, test.Loaded);
            if (test.Wrecked) SetState(weapon, WreckedState());
            added.Add(Give(shooter, WeaponFocusParametrized, test.Focus));
            if (test.Improved) added.Add(shooter.Descriptor.AddFact(WildFeat("improved_snap_shot")));
            if (test.Greater) added.Add(shooter.Descriptor.AddFact(WildFeat("greater_snap_shot")));
            if (test.Rapid) added.Add(AddFeat(shooter, RapidReloadPistolChoice));
            if (test.Reflexes) added.Add(shooter.Descriptor.AddFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(CombatReflexesFeat)));
            PaperMode(shooter, test.Paper);
            if (test.Auto) AutoUseReload(shooter); else shooter.AutoUseAbility = null;
            if (test.Deadeye)
            {
                shooter.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
                var arming = Use(shooter, Blueprint<Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility>("ability"), shooter, row);
                yield return Finished(arming);
                row["deadeyeArmed"] = LiveDeadeye(shooter, Blueprint<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>("buff")).Length;
                Expect((int)row["deadeyeArmed"] > 0, test.Name + ": Deadeye was not armed");
            }
            shooter.View.HandsEquipment.UpdateAll();
            shooter.View.HandsEquipment.ForceSwitch(true);
            yield return SnapWait(test, 1.0);
            shooter.Commands.InterruptAll(true);
            shooter.CombatState.Cooldown.StandardAction = shooter.CombatState.Cooldown.MoveAction = 0f;
            shooter.CombatState.AttackOfOpportunityCount = test.Reflexes ? 3 : 1;
            shooter.CombatState.Cooldown.AttackOfOpportunity = 0f;
            foe.CombatState.AttackOfOpportunityCount = 5;
            foe.Translocate(from + along * (float)test.Meters, null);
            repairWatch.Clear();
            answers.Count = 0;
            if (firearm) { QueueNatural(15); if (test.Twice) QueueNatural(15); }
            // Threat alone, asked for a while, must change nothing.
            JObject counts = ammunition.Counts();
            JToken before = Rounds(weapon);
            yield return SnapWait(test, 0.5);
            row["threatens"] = shooter.IsEngage(foe);
            Expect(JToken.DeepEquals(counts, ammunition.Counts()) && JToken.DeepEquals(before, Rounds(weapon)) && repairWatch.Attacks.Count == 0,
                test.Name + ": asking about threat changed something");
            if (!test.TurnBased)
            {
                shooter.CombatState.Cooldown.Initiative = foe.CombatState.Cooldown.Initiative = 0f;
                yield return Until(test.Name + " initiative", () => shooter.CombatState.CanActInCombat, 10);
            }
            if (test.TurnBased)
            {
                // A fresh turn of the foe, so that its shot is an order given in its own turn.
                CombatController controller = Game.Instance.TurnBasedCombatController;
                TurnController current = controller.CurrentTurn;
                foreach (object wait in WaitWitnessTurn(foe, controller, row, "turnOfFoe", current != null && current.Unit == foe ? current : null)) yield return wait;
                row["foeTurn"] = WitnessTurnReady(foe, controller);
                shooter.CombatState.AttackOfOpportunityCount = 1;
                shooter.CombatState.Cooldown.AttackOfOpportunity = 0f;
                repairWatch.Clear();
                answers.Count = 0;
            }
            row["canAct"] = shooter.CombatState.CanActInCombat;
            row["remembered"] = foe.Memory.Contains(shooter);
            row["couldReact"] = shooter.CombatState.AttackOfOpportunity(foe, true);
            int budget = shooter.CombatState.AttackOfOpportunityCount;
            float standard = shooter.CombatState.Cooldown.StandardAction, move = shooter.CombatState.Cooldown.MoveAction;
            Vector3 stood = shooter.Position;
            int spent = 0;
            for (int provocation = 0; provocation < (test.Twice ? 2 : 1); provocation++)
            {
                if (test.By == "shot")
                {
                    var attack = new UnitAttack(shooter) { IsSingleAttack = true };
                    attack.IgnoreCooldown(null);
                    foe.Commands.Run(attack);
                    UnitAttack first = attack;
                    var held = new JArray();
                    row["foeOrder"] = held;
                    string last = null;
                    yield return Until(test.Name + " foe's shot", () =>
                    {
                        string now = "started=" + first.IsStarted + " close=" + first.IsUnitEnoughClose + " handsBusy=" + foe.AreHandsBusyWithAnimation +
                            " handsPending=" + Game.Instance.HandsEquipmentController.IsUpdateScheduledFor(foe) + " canAct=" + foe.Descriptor.State.CanAct +
                            " canStart=" + first.CanStart + " stop=" + first.ShouldBeInterrupted + " turn=" + TurnLabel(foe, null, Game.Instance.TurnBasedCombatController);
                        if (now != last && held.Count < 12) { held.Add(now); last = now; }
                        return first.IsActed || first.IsFinished;
                    }, 15);
                    // An idle foe's turn can end before its order starts. Nothing has happened then; it is given again next turn.
                    for (int again = 0; test.TurnBased && again < 4 && !attack.IsStarted && attack.IsFinished && answers.Count == 0 &&
                        repairWatch.Attacks.Count == 0; again++)
                    {
                        CombatController controller = Game.Instance.TurnBasedCombatController;
                        TurnController ended = controller.CurrentTurn;
                        foreach (object wait in WaitWitnessTurn(foe, controller, row, "turnOfFoeAgain" + again,
                            ended != null && ended.Unit == foe && !WitnessTurnReady(foe, controller) ? ended : null)) yield return wait;
                        attack = new UnitAttack(shooter) { IsSingleAttack = true };
                        attack.IgnoreCooldown(null);
                        foe.Commands.Run(attack);
                        UnitAttack order = attack;
                        yield return Until(test.Name + " foe's next shot", () => order.IsActed || order.IsFinished, 15);
                    }
                    if (test.TurnBased) budget = Math.Max(budget, 1);
                    row["foeStarted"] = attack.IsStarted;
                    row["foeShot"] = attack.Result.ToString();
                }
                else if (test.By == "leave") foe.Commands.Run(new UnitMoveTo(from + along * 7f, 0.3f));
                else Game.Instance.CombatEngagementController.ProvokeAttackOfOpportunity(foe);
                double started = Now();
                yield return SnapWait(test, 0.4);
                float real = Time.realtimeSinceStartup;
                yield return Until(test.Name, () => !shooter.Commands.Raw.Any(value => value is UnitAttackOfOpportunity && !value.IsFinished) ||
                    Now() > started + 12 || Time.realtimeSinceStartup > real + 20f, 40);
                yield return SnapWait(test, 0.8);
            }
            spent = budget - shooter.CombatState.AttackOfOpportunityCount;
            CancelNatural();
            JObject after = ammunition.Counts();
            row["attacks"] = repairWatch.Attacks.DeepClone();
            row["damage"] = repairWatch.Damage.DeepClone();
            row["spent"] = spent;
            row["answers"] = answers.Count;
            row["cartridges"] = new JObject { ["before"] = counts, ["after"] = after };
            row["rounds"] = new JObject { ["before"] = before, ["after"] = Rounds(weapon) };
            row["standardAction"] = shooter.CombatState.Cooldown.StandardAction - standard;
            row["moveAction"] = shooter.CombatState.Cooldown.MoveAction - move;
            row["moved"] = Math.Round((shooter.Position - stood).magnitude, 2);
            row["unfinished"] = shooter.Commands.Raw.Count(value => value != null && !value.IsFinished);
            int reloads = (int)counts["paperCartridges"] - (int)after["paperCartridges"];
            row["reloads"] = reloads;
            Judge(repairWatch.Attacks.Count == test.Shots && reloads == test.Reloads && (int)after["blackPowder"] == (int)counts["blackPowder"] &&
                spent == test.Spent && answers.Count == test.Answers, test.Name + ": shots " + repairWatch.Attacks.Count + "/" + test.Shots + ", reloads " +
                reloads + "/" + test.Reloads + ", opportunities " + spent + "/" + test.Spent + ", answers " + answers.Count + "/" + test.Answers);
            Judge((int)row["unfinished"] == 0 && (double)row["moved"] < 0.1 && (float)row["standardAction"] <= 0f && (float)row["moveAction"] <= 0f,
                test.Name + ": an order, movement or action was left behind");
            string expected = test.Sword ? NativeShortswordName() : weapon.Blueprint.name;
            Judge(repairWatch.Attacks.All(value => (string)value["weapon"] == expected && (string)value["target"] == foe.UniqueId), test.Name + ": another weapon or target was used");
            if (test.Deadeye) foreach (var live in LiveDeadeye(shooter, Blueprint<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>("buff"))) live.Remove();
            PaperMode(shooter, false);
            foreach (Fact fact in added) if (fact != null) shooter.Descriptor.RemoveFact(fact);
        }

        /// <summary>Game time stands still during a turn without an order, so turn-based cases wait in real time.</summary>
        private object SnapWait(SnapCase test, double seconds) => test.TurnBased ? ReachRealSeconds((float)seconds) : GameSeconds(seconds);

        /// <summary>The fixture's save has not seen the turn-based tutorial; its window would pause the game and cover it.</summary>
        private static void CloseTurnTutorial()
        {
            Kingmaker.Blueprints.Root.BlueprintRoot.Instance.UITutorials.TBMStarted.Lock?.Unlock();
            foreach (var hint in UnityEngine.Object.FindObjectsOfType<Kingmaker.UI.Tooltip.TutorialWindow>()) if (hint.isActiveAndEnabled) hint.CloseWindow();
        }

        private static string NativeShortswordName() => ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem).name;

        private static object WreckedState()
        {
            object empty = EmptyNormal();
            Type state = empty.GetType();
            Type condition = state.GetProperty("Condition", Any).PropertyType;
            return Activator.CreateInstance(state, Any, null, new[] { Member(empty, "SchemaVersion"), 0, null, Enum.Parse(condition, "Wrecked") }, null);
        }

        /// <summary>Two opposing Snap Shot users: every answer comes from its own budget, and nothing is left running.</summary>
        private IEnumerable<object> OpposedSnapShots(UnitEntityData shooter, UnitEntityData foe, Vector3 from, Vector3 along, AmmunitionScope ammunition, JObject rows)
        {
            var row = new JObject();
            rows["opposed"] = row;
            shooter.Commands.InterruptAll(true);
            foe.Commands.InterruptAll(true);
            var gunslinger = Blueprint<BlueprintCharacterClass>("class");
            Level(foe, gunslinger, null, 1);
            ammunition.Exactly(20, 20, 20);
            foreach (UnitEntityData unit in new[] { shooter, foe })
            {
                ItemEntityWeapon weapon = Equip(unit, Firearm("Pistol"));
                SetRounds(weapon, ReferenceEquals(unit, foe));
                if (unit != shooter) { unit.Descriptor.AddFact(WildFeat("snap_shot")); unit.Stats.AdditionalAttackBonus.BaseValue = 40; }
                Give(unit, WeaponFocusParametrized, "Pistol");
                AddFeat(unit, RapidReloadPistolChoice);
                unit.Descriptor.AddFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(CombatReflexesFeat));
                PaperMode(unit, true);
                AutoUseReload(unit);
                unit.View.HandsEquipment.UpdateAll();
                unit.View.HandsEquipment.ForceSwitch(true);
            }
            foe.Translocate(from + along * 1.3f, null);
            Fight(shooter, foe);
            shooter.Memory.Add(foe).Visible = true;
            foe.Memory.Add(shooter).Visible = true;
            yield return GameSeconds(1.2);
            foreach (UnitEntityData unit in new[] { shooter, foe })
            {
                unit.CombatState.AttackOfOpportunityCount = 3;
                unit.CombatState.Cooldown.AttackOfOpportunity = 0f;
            }
            var mine = new RollCounter { Attacker = shooter, Target = foe };
            var theirs = new RollCounter { Attacker = foe, Target = shooter };
            repairReleases.Add(EventBus.Subscribe(mine).Dispose);
            repairReleases.Add(EventBus.Subscribe(theirs).Dispose);
            for (int index = 0; index < 8; index++) QueueNatural(15);
            row["threat"] = new JArray(shooter.IsEngage(foe), foe.IsEngage(shooter));
            Game.Instance.CombatEngagementController.ProvokeAttackOfOpportunity(foe);
            double started = Now();
            Func<bool> quiet = () => new[] { shooter, foe }.All(unit => !unit.Commands.Raw.Any(value => value is UnitAttackOfOpportunity && !value.IsFinished));
            yield return GameSeconds(1.0);
            yield return Until("opposed reactions", () => quiet() || Now() > started + 35, 60);
            yield return GameSeconds(2.0);
            CancelNatural();
            row["seconds"] = Math.Round(Now() - started, 1);
            row["shots"] = new JArray(mine.Count, theirs.Count);
            row["left"] = new JArray(shooter.CombatState.AttackOfOpportunityCount, foe.CombatState.AttackOfOpportunityCount);
            row["quiet"] = quiet();
            row["cartridges"] = ammunition.Counts();
            Judge(quiet() && mine.Count >= 1 && mine.Count <= 3 && theirs.Count <= 3 && (double)row["seconds"] < 30,
                "two Snap Shot users: " + row.ToString(Newtonsoft.Json.Formatting.None));
            ReleaseWitness(shooter, foe);
        }
    }
}
