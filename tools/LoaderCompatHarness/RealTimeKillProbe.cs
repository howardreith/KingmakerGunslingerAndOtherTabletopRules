using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Known issue S04-B in real time: the player clicks an enemy once, with the main character of the save and its own brain
    /// on, as in play. A real hit kills that enemy, by the same character or by an ally while the character reloads. Recorded
    /// are every order with its owner, every attack with its index, target and ammunition, the damage and the death. A native
    /// longbow goes through the same cases, so that the base game's behavior is on record beside the firearm's.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class KillCase
        {
            internal string Name, Weapon = "Pistol";
            internal bool SecondEnemy = true, Kill = true, ByAlly, Misfire;
            internal double Seconds = 16d;
            internal bool Bow => Weapon == "Longbow";
        }

        /// <summary>Everything the character and the ally do, in the game's own order.</summary>
        private sealed class KillJournal : IGlobalRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleDealDamage>, IUnitLifeStateChanged,
            IUnitCommandStartHandler, IUnitCommandActHandler, IUnitCommandEndHandler
        {
            internal readonly Dictionary<UnitEntityData, string> Names = new Dictionary<UnitEntityData, string>();
            internal readonly JArray Events = new JArray();
            internal Func<JObject> Supplies;
            internal Action<RuleAttackRoll> Rolled;
            internal double Started;
            private readonly List<UnitCommand> commands = new List<UnitCommand>();

            internal string Name(UnitEntityData unit) { string name; return unit != null && Names.TryGetValue(unit, out name) ? name : null; }

            internal int Number(UnitCommand command)
            {
                if (command == null) return 0;
                if (!commands.Contains(command)) commands.Add(command);
                return commands.IndexOf(command) + 1;
            }

            internal JObject Describe(UnitCommand command)
            {
                if (command == null) return null;
                var attack = command as UnitAttack;
                return new JObject
                {
                    ["order"] = Number(command), ["type"] = command.GetType().Name, ["ability"] = (command as UnitUseAbility)?.Spell?.Blueprint?.name,
                    ["by"] = command.AiAction != null ? "brain" : "player or mod", ["at"] = Name(attack == null ? command.TargetUnit : attack.Target),
                    ["attackIndex"] = attack?.GetAttackIndex(), ["attacksPlanned"] = attack?.AllAttacks.Count, ["result"] = command.Result.ToString(), ["finished"] = command.IsFinished
                };
            }

            internal void Add(string what, UnitEntityData who, JObject more)
            {
                if (Events.Count >= 300) return;
                var row = new JObject { ["seconds"] = Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds - Started, 2), ["event"] = what, ["who"] = Name(who) };
                if (more != null) row.Merge(more);
                if (Supplies != null) row["supplies"] = Supplies();
                Events.Add(row);
            }

            private void Command(string what, UnitCommand command)
            {
                if (command != null && (Name(command.Executor) == "shooter" || Name(command.Executor) == "ally")) Add(what, command.Executor, Describe(command));
            }

            public void HandleUnitCommandDidStart(UnitCommand command) => Command("order started", command);
            public void HandleUnitCommandDidAct(UnitCommand command) => Command("order acted", command);
            public void HandleUnitCommandDidEnd(UnitCommand command) => Command("order ended", command);
            public void OnEventAboutToTrigger(RuleAttackRoll evt) { }
            public void OnEventAboutToTrigger(RuleDealDamage evt) { }

            public void OnEventDidTrigger(RuleAttackRoll evt)
            {
                if (Name(evt.Initiator) != "shooter" && Name(evt.Initiator) != "ally") return;
                RuleAttackWithWeapon attack = evt.RuleAttackWithWeapon;
                Add("attack roll", evt.Initiator, new JObject
                {
                    ["order"] = Number(evt.Initiator.Commands.Standard), ["at"] = Name(evt.Target), ["natural"] = (int)evt.Roll, ["hit"] = evt.IsHit,
                    ["attackNumber"] = attack?.AttackNumber, ["attacksInOrder"] = attack?.AttacksCount, ["weapon"] = evt.Weapon?.Blueprint.name
                });
                Rolled(evt);
            }

            public void OnEventDidTrigger(RuleDealDamage evt)
            {
                if (Name(evt.Target) != null) Add("damage", evt.Initiator, new JObject { ["at"] = Name(evt.Target), ["dealt"] = evt.Damage, ["hitPointsLeft"] = evt.Target.HPLeft });
            }

            public void HandleUnitLifeStateChanged(UnitEntityData unit, UnitLifeState before)
            {
                if (Name(unit) != null) Add("life state", unit, new JObject { ["from"] = before.ToString(), ["to"] = unit.Descriptor.State.LifeState.ToString() });
            }
        }

        private IEnumerator<object> RealTimeKill()
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 ahead = (to - from).normalized;
            var rows = new JObject();
            Record["realTimeKill"] = rows;
            if (KnownIssueFault != null) { KnownIssueWatch.Before = KnownIssueState(); KnownIssueWatch.AtFault = null; }
            using (QuietArea())
            {
                if (KnownIssueFault == "setup")
                {
                    KnownIssueWatch.AtFault = KnownIssueState();
                    throw new InvalidOperationException("made to fail by the test after the others were silenced");
                }
                foreach (KillCase item in new[]
                {
                    new KillCase { Name = "pistol, target survives", Kill = false },
                    new KillCase { Name = "pistol, target dies, second enemy" },
                    new KillCase { Name = "pistol, target dies, nobody else", SecondEnemy = false },
                    new KillCase { Name = "musket, ally kills during the reload, second enemy", Weapon = "Musket", ByAlly = true, Seconds = 24d },
                    new KillCase { Name = "pistol, breaks, Quick Clear", Kill = false, Misfire = true, Seconds = 24d },
                    new KillCase { Name = "longbow, target survives", Weapon = "Longbow", Kill = false },
                    new KillCase { Name = "longbow, target dies, second enemy", Weapon = "Longbow" },
                    new KillCase { Name = "longbow, target dies, nobody else", Weapon = "Longbow", SecondEnemy = false }
                })
                {
                    KillCase one = item;
                    foreach (object wait in Round2Step(one.Name, rows, () => RealTimeKillCase(one, ahead, rows))) yield return wait;
                    Expect(rows[one.Name + "Fault"] == null, one.Name + ": " + rows[one.Name + "Fault"]);
                }
            }
        }

        /// <summary>One hit away from death. The next hit that lands, whoever makes it, kills.</summary>
        private static void OneHitLeft(UnitEntityData unit)
        {
            unit.Descriptor.State.Immortality.Release();
            unit.Descriptor.Stats.Constitution.BaseValue = 1;
            unit.Descriptor.Damage = unit.Descriptor.Stats.HitPoints.ModifiedValue - 1;
        }

        private IEnumerable<object> RealTimeKillCase(KillCase item, Vector3 ahead, JObject rows)
        {
            var row = new JObject();
            rows[item.Name] = row;
            Game game = Game.Instance;
            game.IsPaused = true;
            UnitEntityData shooter = game.Player.MainCharacter.Value, first = null, second = null, ally = null;
            Vector3 side = Vector3.Cross(ahead, Vector3.up).normalized;
            var journal = new KillJournal();
            var ammunition = new AmmunitionScope();
            ItemEntityWeapon weapon = null, allysWeapon = null;
            IDisposable watching = null;
            var added = new List<Kingmaker.EntitySystem.Entities.UnitEntityData>();
            var facts = new List<Fact>();
            ItemEntity oldPrimary = shooter.Body.PrimaryHand.MaybeItem, oldSecondary = shooter.Body.SecondaryHand.MaybeItem;
            AbilityData oldAutoUse = shooter.AutoUseAbility;
            int oldAttack = shooter.Stats.BaseAttackBonus.BaseValue, oldExtra = shooter.Stats.AdditionalAttackBonus.BaseValue, oldDamage = shooter.Stats.AdditionalDamage.BaseValue;
            using (HoldNewUnits("the enemies and the ally"))
            using (tentacles.Hold("the character's hands and numbers", () =>
            {
                shooter.Commands.InterruptAll(true);
                shooter.AutoUseAbility = oldAutoUse;
                shooter.Stats.BaseAttackBonus.BaseValue = oldAttack;
                shooter.Stats.AdditionalAttackBonus.BaseValue = oldExtra;
                shooter.Stats.AdditionalDamage.BaseValue = oldDamage;
                Kingmaker.Items.Slots.ItemSlot.IgnoreLock.Retain();
                try
                {
                    if (shooter.Body.PrimaryHand.HasItem) shooter.Body.PrimaryHand.RemoveItem(false);
                    if (oldPrimary != null) shooter.Body.PrimaryHand.InsertItem(oldPrimary);
                    if (oldSecondary != null && !shooter.Body.SecondaryHand.HasItem) shooter.Body.SecondaryHand.InsertItem(oldSecondary);
                }
                finally { Kingmaker.Items.Slots.ItemSlot.IgnoreLock.Release(); }
                if (weapon != null) weapon.Dispose();
                foreach (Fact fact in facts.AsEnumerable().Reverse()) shooter.Descriptor.RemoveFact(fact);
            }))
            using (tentacles.Hold("the fight", () =>
            {
                foreach (UnitEntityData unit in new[] { shooter, first, second, ally }.Where(unit => unit != null)) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
            }))
            using (tentacles.Hold("the character's brain", () => { shooter.IsBrainActive = false; shooter.Commands.InterruptAll(true); }))
            using (tentacles.Hold("ammunition", ammunition.Dispose))
            using (tentacles.Hold("chosen rolls", CancelNatural))
            using (tentacles.Hold("journal", () => { if (watching != null) watching.Dispose(); }))
            {
                first = SpawnHostile(shooter, shooter.Position + ahead * 4f);
                if (item.SecondEnemy) second = SpawnHostile(shooter, first.Position + side * 1.6f);
                foreach (UnitEntityData unit in new[] { first, second }.Where(unit => unit != null))
                {
                    unit.IsBrainActive = false;
                    unit.Descriptor.State.AddCondition(UnitCondition.CantMove);
                    unit.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
                }
                if (item.ByAlly)
                {
                    ally = Gunslinger("KillingAlly", shooter.Position - side * 2f, 5, 14);
                    ally.IsBrainActive = false;
                    ally.Stats.AdditionalAttackBonus.BaseValue = 100;
                    ally.Stats.AdditionalDamage.BaseValue = 10;
                    allysWeapon = Equip(ally, Firearm("Pistol"));
                    SetRounds(allysWeapon, true);
                }
                journal.Names[shooter] = "shooter";
                journal.Names[first] = "first";
                if (second != null) journal.Names[second] = "second";
                if (ally != null) journal.Names[ally] = "ally";

                // The character of the save gets what a Gunslinger with this weapon has, and three attacks a round.
                object gunslinger = ProductStatic(Bootstrap, "GunslingerClass");
                var wanted = new List<BlueprintUnitFact> { (BlueprintFeature)Member(Member(gunslinger, "Grit"), "Feature"),
                    (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"), Blueprint<BlueprintAbility>("quickClear") };
                if (item.Weapon == "Pistol") wanted.Add(Asset<BlueprintFeature>(RapidReloadPistolChoice));
                if (!item.Bow) wanted.Add((BlueprintUnitFact)Member(ProductStatic(Bootstrap, "PaperCartridgeMode"), "Ability"));
                foreach (BlueprintUnitFact fact in wanted.Where(fact => !shooter.Descriptor.HasFact(fact))) facts.Add(shooter.Descriptor.AddFact(fact));
                shooter.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 5);
                shooter.Stats.BaseAttackBonus.BaseValue = 11;
                shooter.Stats.AdditionalAttackBonus.BaseValue = 100;
                // At 0 hit points a creature is only down. Every hit has to take it past that.
                if (item.Kill) shooter.Stats.AdditionalDamage.BaseValue = 10;
                shooter.Body.SecondaryHand.RemoveItem(false);
                weapon = Equip(shooter, item.Bow ? ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardLongbow") : Firearm(item.Weapon));
                shooter.View.HandsEquipment.UpdateAll();
                if (item.Bow) shooter.AutoUseAbility = null;
                else
                {
                    SetRounds(weapon, true);
                    PaperMode(shooter, item.Weapon == "Pistol");
                    AutoUseReload(shooter);
                }
                ammunition.Exactly(20, 20, item.Weapon == "Pistol" ? 20 : 0);
                journal.Supplies = () => new JObject { ["weapon"] = item.Bow ? weapon.Blueprint.name : (JToken)FullState(weapon), ["left"] = ammunition.Counts() };
                Fight(shooter, first);
                if (second != null) Fight(shooter, second);
                if (ally != null) Fight(ally, first);
                game.Player.UpdateIsInCombat();
                yield return GameSeconds(0.6);
                shooter.CombatState.Cooldown.StandardAction = shooter.CombatState.Cooldown.MoveAction = 0f;
                shooter.Commands.InterruptAll(true);
                row["shooter"] = new JObject { ["partyMember"] = game.Player.Party.Contains(shooter), ["directlyControllable"] = shooter.IsDirectlyControllable, ["aiEnabled"] = shooter.IsAIEnabled,
                    ["inCombat"] = shooter.IsInCombat, ["autoUseReload"] = shooter.AutoUseAbility != null };
                if (item.Kill && !item.ByAlly) OneHitLeft(first);

                int shots = 0;
                journal.Rolled = roll =>
                {
                    if (journal.Name(roll.Initiator) == "shooter") shots++;
                    // No chance misfire: only the case that wants one gets a natural 1, on the second shot.
                    if (!item.Bow) QueueNatural(item.Misfire && shots == 1 ? 1 : 12);
                };
                if (!item.Bow) QueueNatural(12);
                journal.Started = Now();
                watching = EventBus.Subscribe(journal);
                shooter.IsBrainActive = true;
                game.UI.SelectionManager.SelectUnit(shooter.View, true, false, false);
                row["clickHandled"] = new ClickUnitHandler().OnClick(first.View.gameObject, first.Position, 0);
                UnitCommand order = shooter.Commands.Raw.FirstOrDefault(command => command != null && !command.IsFinished);
                row["orderAfterClick"] = journal.Describe(order);
                JObject atDeath = null;
                UnitUseAbility clear = null;
                UnitAttack allysShot = null;
                double? broken = null;
                bool stalled = false;
                yield return Until(item.Name, () =>
                {
                    UnitUseAbility reloading = shooter.Commands.Raw.OfType<UnitUseAbility>().FirstOrDefault(command => command.IsStarted && !command.IsFinished && command.Spell.Blueprint.name == "KMG_ReloadTestMusket_Ability");
                    if (item.ByAlly && allysShot == null && reloading != null && shots > 0)
                    {
                        OneHitLeft(first);
                        ally.CombatState.Cooldown.StandardAction = 0f;
                        allysShot = new UnitAttack(first) { IsSingleAttack = true };
                        ally.Commands.Run(allysShot);
                        journal.Add("ally ordered to shoot", ally, null);
                    }
                    if (atDeath == null && first.Descriptor.State.IsDead)
                        row["atDeath"] = atDeath = new JObject
                        {
                            ["seconds"] = Math.Round(Now() - journal.Started, 2), ["reloadRunning"] = reloading != null, ["order"] = journal.Describe(shooter.Commands.Standard),
                            ["secondRemembered"] = second != null && shooter.Memory.Contains(second), ["secondConscious"] = second != null && second.Descriptor.State.IsConscious,
                            ["secondInRange"] = second != null && shooter.DistanceTo(second) <= shooter.View.Corpulence + second.View.Corpulence + weapon.AttackRange.Meters
                        };
                    if (item.Misfire && broken == null && (string)FullState(weapon)["condition"] == "Broken") { broken = Now(); row["broken"] = FullState(weapon); row["brokenAt"] = Math.Round(Now() - journal.Started, 2); }
                    // The player clears the gun three seconds after it broke; until then the character does what it does.
                    if (broken != null && clear == null && Now() > broken + 3d)
                    {
                        row["shotsWhileBroken"] = shots - 2;
                        clear = new UnitUseAbility(new AbilityData(shooter.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>("quickClear"))), new TargetWrapper(shooter)) { CreatedByPlayer = true };
                        shooter.Commands.Run(clear);
                        journal.Add("Quick Clear ordered", shooter, null);
                    }
                    if (clear != null && clear.IsFinished && row["cleared"] == null)
                    {
                        row["cleared"] = new JObject { ["result"] = clear.Result.ToString(), ["weapon"] = FullState(weapon), ["seconds"] = Math.Round(Now() - journal.Started, 2) };
                        row["shotsAtClear"] = shots;
                    }
                    if (KnownIssueFault == "timeout" && !stalled && shots > 0) { stalled = true; KnownIssueWatch.AtFault = KnownIssueState(); }
                    return KnownIssueFault == null && Now() > journal.Started + item.Seconds;
                }, KnownIssueFault == null ? 120 : 3600);
                shooter.IsBrainActive = false;
                CancelNatural();
                row["events"] = journal.Events;
                JudgeKillCase(item, row, journal);
            }
            yield return GameSeconds(0.3);
        }

        private void JudgeKillCase(KillCase item, JObject row, KillJournal journal)
        {
            Action<bool, string> check = (passed, text) => Expect(passed, item.Name + ": " + text);
            JObject[] events = journal.Events.OfType<JObject>().ToArray(), attacks = events.Where(one => (string)one["event"] == "attack roll" && (string)one["who"] == "shooter").ToArray();
            check((bool)row["clickHandled"] && (string)row["orderAfterClick"]?["type"] == "UnitAttack" && (string)row["orderAfterClick"]["at"] == "first", "the click did not order an attack on the first enemy");
            check((bool)row["shooter"]["partyMember"] && (bool)row["shooter"]["aiEnabled"] && (bool)row["shooter"]["inCombat"], "the shooter is not a party member that acts on its own in a fight");
            if (row["orderAfterClick"] is JObject clicked)
            {
                int order = (int)clicked["order"];
                JObject ended = events.FirstOrDefault(one => (string)one["event"] == "order ended" && (int?)one["order"] == order);
                row["clickedOrderEnded"] = ended?.DeepClone();
                check(ended != null, "the end of the clicked order was not seen");
                row["summary"] = new JObject
                {
                    ["withinTheOrder"] = new JArray(attacks.Where(one => (int)one["order"] == order).Select(one => one["at"])),
                    ["afterwards"] = new JArray(attacks.Where(one => (int)one["order"] != order).Select(one => (object)(one["at"] + " after " + one["seconds"] + " s")))
                };
            }
            if (!item.Kill) check(row["atDeath"] == null, "the first enemy died");
            else
            {
                JObject death = events.FirstOrDefault(one => (string)one["event"] == "life state" && (string)one["who"] == "first" && (string)one["to"] == "Dead");
                JObject blow = death == null ? null : events.LastOrDefault(one => (string)one["event"] == "damage" && (string)one["at"] == "first" && (double)one["seconds"] <= (double)death["seconds"]);
                row["killedBy"] = blow?.DeepClone();
                check(blow != null && (string)blow["who"] == (item.ByAlly ? "ally" : "shooter") && (int)blow["dealt"] > 0 && (int)blow["hitPointsLeft"] <= 0, "the first enemy did not die from a real hit of the intended character");
                check(row["atDeath"] != null && (bool)row["atDeath"]["secondRemembered"] == item.SecondEnemy && (bool)row["atDeath"]["secondConscious"] == item.SecondEnemy &&
                    (bool)row["atDeath"]["secondInRange"] == item.SecondEnemy, "a second enemy that could be attacked was " + (item.SecondEnemy ? "not " : "") + "there");
                if (item.ByAlly) check((bool?)row["atDeath"]?["reloadRunning"] == true, "the character was not reloading when the enemy died");
                if (item.SecondEnemy) check(attacks.Any(one => (string)one["at"] == "second"), "the character never went on to the second enemy by itself");
            }
            if (item.Misfire)
            {
                check((string)row["broken"]?["condition"] == "Broken", "the pistol did not break");
                check((string)row["cleared"]?["result"] == "Success" && (string)row["cleared"]["weapon"]["condition"] == "Normal", "Quick Clear did not repair it");
                check(row["shotsAtClear"] != null && attacks.Length > (int)row["shotsAtClear"], "no attack followed Quick Clear");
            }
        }
    }
}
