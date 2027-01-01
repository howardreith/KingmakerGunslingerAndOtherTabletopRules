using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "kmgSavedForm": who loses an ordinary longsword when a form ends. Uses the game's own types only, so the same steps run
    /// with and without the product installed. Three party members hold the game's longsword and take the game's own form; the
    /// form of one runs out, one is dispelled through the game's dispel rule and one is removed directly. A fourth holds the
    /// same sword and takes no form.
    ///   setup    enters and leaves the form without a save, then enters it again and leaves the game ready to save;
    ///   continue ends the forms in the process that saved;
    ///   loaded   ends the forms in a new process that loaded the save.
    /// Without a load every sword must come back. What a load does is recorded, not judged.
    /// </summary>
    internal sealed class SavedFormProbe : IOwnedProbe, IGlobalRulebookHandler<RuleAttackWithWeapon>
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const string Prefix = "KmgSavedForm ", Bystander = "noForm", FormName = "AdventurerDwarfWarrior_IllusionShape", Sword = "StandardLongsword";
        private const string Fighter = "48ac8db94d5de7645906c7d0ad3bcfbd";
        private const double FormSeconds = 40;
        private static readonly string[] Ends = { "expires", "dispelled", "removed" };

        private readonly JObject record = new JObject();
        private readonly List<string> findings = new List<string>();
        private readonly List<RuleAttackWithWeapon> attacks = new List<RuleAttackWithWeapon>();
        private readonly Dictionary<string, ItemEntity> swords = new Dictionary<string, ItemEntity>();
        private readonly string stage;
        private IEnumerator<object> routine;
        private Func<bool> waiting;
        private string waitingFor;
        private float waitingUntil;
        private UnitEntityData hostile;
        private BlueprintUnit hostileClone;
        private bool subscribed;

        internal SavedFormProbe(string stage) { this.stage = stage; }

        public object Result { get { return record; } }

        private bool? turnBasedBefore;

        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }

        public void OnEventDidTrigger(RuleAttackWithWeapon evt) { attacks.Add(evt); }

        public string Poll()
        {
            try
            {
                if (routine == null)
                {
                    record["stage"] = stage;
                    record["productLoaded"] = AppDomain.CurrentDomain.GetAssemblies().Any(value => value.GetName().Name == "KingmakerGunslinger");
                    EventBus.Subscribe(this);
                    subscribed = true;
                    routine = stage == "setup" ? Setup() : stage == "continue" || stage == "loaded" ? End(stage) : throw new ArgumentException("unknown stage " + stage);
                }

                if (waiting != null)
                {
                    if (!waiting())
                    {
                        if (Time.realtimeSinceStartup < waitingUntil) return null;
                        throw new TimeoutException("timed out waiting for " + waitingFor);
                    }
                    waiting = null;
                }

                if (routine.MoveNext()) return null;
            }
            catch (Exception exception) { findings.Add(exception.ToString()); }
            return string.Join("; ", findings.ToArray());
        }

        public CleanupReport Release(string testFailure)
        {
            record["findings"] = new JArray(findings.Cast<object>().ToArray());
            record["endedBecause"] = testFailure;
            return ProbeCleanup.RunAll(new[]
            {
                new KeyValuePair<string, Action>("event subscription", () => { if (subscribed) EventBus.Unsubscribe(this); subscribed = false; }),
                new KeyValuePair<string, Action>("pause", () => Game.Instance.IsPaused = true),
                new KeyValuePair<string, Action>("turn-based setting", () =>
                {
                    if (turnBasedBefore.HasValue) Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = turnBasedBefore.Value;
                    turnBasedBefore = null;
                }),
                new KeyValuePair<string, Action>("hostile", () =>
                {
                    if (hostile == null) return;
                    hostile.Commands.InterruptAll(true);
                    if (!hostile.IsInState) throw new InvalidOperationException("the hostile was never added to the area");
                    hostile.Destroy();
                    Game.Instance.EntityDestroyer.Tick();
                    hostile = null;
                }),
                new KeyValuePair<string, Action>("hostile blueprint", () => { if (hostileClone != null) UnityEngine.Object.DestroyImmediate(hostileClone); })
            });
        }

        private void Expect(bool held, string finding) { if (!held) findings.Add(finding); }

        private object Until(string what, Func<bool> condition, float seconds)
        {
            waiting = condition;
            waitingFor = what;
            waitingUntil = Time.realtimeSinceStartup + seconds;
            return null;
        }

        private object Frames(int count)
        {
            int end = Time.frameCount + count;
            return Until(count + " frames", () => Time.frameCount >= end, 30);
        }

        private static double Now() { return Game.Instance.TimeController.GameTime.TotalSeconds; }

        private static BlueprintBuff Form()
        {
            return ResourcesLibrary.GetBlueprints<BlueprintBuff>().Single(value => value.name == FormName);
        }

        private static Buff FormOn(UnitEntityData unit) { return unit.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(value => value.Blueprint.name == FormName); }

        private IEnumerator<object> Setup()
        {
            Game game = Game.Instance;
            Func<bool> maySave = () => !game.Player.IsInCombat && game.SaveManager.IsSaveAllowed();
            game.IsPaused = false;
            yield return Until("the game to allow a save", maySave, 40);
            game.IsPaused = true;
            var units = new Dictionary<string, UnitEntityData>();
            BlueprintItemWeapon longsword = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == Sword);
            foreach (string name in Ends.Concat(new[] { Bystander }))
            {
                UnitEntityData unit = Companion(name, game.Player.MainCharacter.Value.Position + new Vector3(1.2f * (units.Count + 1), 0f, 0.8f));
                units[name] = unit;
                yield return Until(name + " to join", () => unit.IsInState, 15);
                LevelOnce(unit);
                foreach (HandSlot hand in new[] { unit.Body.SecondaryHand, unit.Body.PrimaryHand }) if (hand.HasItem) hand.RemoveItem();
                unit.Body.PrimaryHand.InsertItem(new ItemEntityWeapon(longsword));
            }
            yield return Frames(5);
            Remember(units);
            Observe("0 armed", units);

            foreach (string name in Ends) units[name].Descriptor.AddBuff(Form(), units[name], TimeSpan.FromSeconds(6));
            yield return Frames(3);
            Observe("1 in the form, not saved", units);
            foreach (string name in Ends) Expect(units[name].Body.IsPolymorphed, name + " did not take the form");
            foreach (object wait in EndForms(units)) yield return wait;
            Observe("2 form ended, no save", units);
            Kept("2 form ended, no save", Ends);

            foreach (string name in Ends) units[name].Descriptor.AddBuff(Form(), units[name], TimeSpan.FromSeconds(FormSeconds));
            yield return Frames(3);
            Observe("3 in the form, saving", units);
            foreach (string name in Ends) Expect(units[name].Body.IsPolymorphed, name + " is not in the form before saving");
            Expect(maySave(), "the game does not allow a save here");
        }

        private IEnumerator<object> End(string from)
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            yield return Frames(5);
            var units = Ends.Concat(new[] { Bystander }).ToDictionary(name => name,
                name => game.Player.PartyCharacters.Select(value => value.Value).Single(value => value != null && value.Descriptor.CustomName == Prefix + name));
            Remember(units);
            Observe("4 " + from + ", in the form", units);
            foreach (string name in Ends) Expect(units[name].Body.IsPolymorphed, name + " is not in the form after the save");
            foreach (object wait in EndForms(units)) yield return wait;
            string ended = "5 " + from + ", form ended";
            Observe(ended, units);
            Kept(ended, from == "continue" ? Ends.Concat(new[] { Bystander }) : new[] { Bystander });

            UnitEntityData main = game.Player.MainCharacter.Value;
            hostile = Hostile(main, main.Position + new Vector3(2.5f, 0f, 3f));
            // The game adds a spawned unit only while it runs.
            game.IsPaused = false;
            yield return Until("the hostile", () => hostile.IsInState, 15);
            game.IsPaused = true;
            hostile.IsBrainActive = false;
            // It has to stay on its feet through all four attacks: a downed enemy is not attacked again.
            hostile.Stats.HitPoints.BaseValue = 5000;
            hostile.Descriptor.State.AddCondition(UnitCondition.CantMove);
            var turnBased = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode;
            turnBasedBefore = turnBased.CurrentValue;
            record["turnBasedModeBefore"] = turnBasedBefore;
            turnBased.CurrentValue = false;
            var next = new JObject();
            record["nextAttack"] = next;
            foreach (var pair in units)
            {
                UnitEntityData unit = pair.Value;
                unit.CombatState.JoinCombat();
                hostile.CombatState.JoinCombat();
                unit.CombatState.Cooldown.Initiative = 0f;
                unit.CombatState.Cooldown.StandardAction = 0f;
                if (!unit.Memory.Contains(hostile)) unit.Memory.Add(hostile);
                hostile.Descriptor.Damage = 0;
                // Each attacker has its own side of the enemy, so that the earlier ones cannot stand in the way of the last.
                Vector3 side = Quaternion.Euler(0f, 90f * next.Count, 0f) * Vector3.forward;
                unit.Translocate(hostile.Position + side * 1.8f, null);
                int before = attacks.Count;
                var command = new UnitAttack(hostile);
                unit.Commands.InterruptAll(true);
                unit.Commands.Run(command);
                game.IsPaused = false;
                yield return Until(pair.Key + "'s next attack", () => attacks.Skip(before).Any(value => ReferenceEquals(value.Initiator, unit)) || command.IsFinished, 25);
                game.IsPaused = true;
                RuleAttackWithWeapon attack = attacks.Skip(before).FirstOrDefault(value => ReferenceEquals(value.Initiator, unit));
                next[pair.Key] = attack == null ? null : new JObject
                {
                    ["weapon"] = attack.Weapon.Blueprint.name, ["ownSword"] = ReferenceEquals(attack.Weapon, swords[pair.Key]),
                    ["attackBonus"] = attack.AttackRoll == null ? 0 : attack.AttackRoll.AttackBonus,
                    ["damageDice"] = attack.WeaponStats == null ? null : attack.WeaponStats.DamageDescription.Count == 0 ? null : attack.WeaponStats.DamageDescription[0].Dice.ToString()
                };
                Expect(attack != null, pair.Key + " made no attack (" + command.Result + ", enemy conscious " + hostile.Descriptor.State.IsConscious + ")");
                if (attack != null && (from == "continue" || pair.Key == Bystander)) Expect((bool)next[pair.Key]["ownSword"], pair.Key + " did not attack with its own sword");
                unit.Commands.InterruptAll(true);
            }
            Observe("6 " + from + ", after the attack", units);

            // The documented workaround: another weapon set and back.
            foreach (UnitEntityData unit in units.Values)
            {
                int set = unit.Body.CurrentHandEquipmentSetIndex;
                unit.Body.CurrentHandEquipmentSetIndex = (set + 1) % 4;
                unit.Body.CurrentHandEquipmentSetIndex = set;
            }
            yield return Frames(3);
            Observe("7 " + from + ", weapon sets switched and back", units);
            Kept("7 " + from + ", weapon sets switched and back", Ends.Concat(new[] { Bystander }));
        }

        private IEnumerable<object> EndForms(Dictionary<string, UnitEntityData> units)
        {
            Game game = Game.Instance;
            UnitEntityData caster = units["dispelled"];
            var dispel = new RuleDispelMagic(caster, caster, FormOn(caster), RuleDispelMagic.CheckType.CasterLevel, Kingmaker.EntitySystem.Stats.StatType.Unknown) { Bonus = 100 };
            Rulebook.Trigger(dispel);
            Expect(dispel.Success, "the dispel check failed");
            FormOn(units["removed"]).Remove();
            game.IsPaused = false;
            double started = Now();
            yield return Until("the form to run out", () => FormOn(units["expires"]) == null, (float)FormSeconds + 60);
            record["secondsUntilExpiry_" + record.Count] = Math.Round(Now() - started, 1);
            yield return Frames(30);
            game.IsPaused = true;
            foreach (string name in Ends) Expect(!units[name].Body.IsPolymorphed, name + " is still in the form");
        }

        /// <summary>The sword each unit owns now, by its own slot, whatever the hand reports.</summary>
        private void Remember(Dictionary<string, UnitEntityData> units)
        {
            foreach (var pair in units) swords[pair.Key] = OwnSet(pair.Value).PrimaryHand.MaybeItem;
        }

        private static HandsEquipmentSet OwnSet(UnitEntityData unit) { return unit.Body.HandsEquipmentSets[unit.Body.CurrentHandEquipmentSetIndex]; }

        private void Observe(string moment, Dictionary<string, UnitEntityData> units)
        {
            var rows = new JObject();
            record[moment] = rows;
            foreach (var pair in units)
            {
                UnitEntityData unit = pair.Value;
                HandsEquipmentSet own = OwnSet(unit);
                ItemEntity sword = swords[pair.Key];
                ItemEntityWeapon attackWeapon = unit.GetFirstWeapon();
                rows[pair.Key] = new JObject
                {
                    ["unit"] = unit.UniqueId, ["inForm"] = unit.Body.IsPolymorphed, ["set"] = unit.Body.CurrentHandEquipmentSetIndex,
                    ["ownPrimary"] = Slot(own.PrimaryHand), ["ownSecondary"] = Slot(own.SecondaryHand),
                    ["handWeapon"] = unit.Body.PrimaryHand.MaybeWeapon == null ? null : unit.Body.PrimaryHand.MaybeWeapon.Blueprint.name,
                    ["attackWeapon"] = attackWeapon == null ? null : attackWeapon.Blueprint.name,
                    ["ownSwordInHand"] = sword != null && ReferenceEquals(unit.Body.PrimaryHand.MaybeWeapon, sword) && ReferenceEquals(attackWeapon, sword),
                    ["swordInstance"] = sword == null ? null : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(sword).ToString("x8"),
                    ["swordsInParty"] = Game.Instance.Player.Inventory.Count(value => value.Blueprint.name == Sword),
                    ["attackBonus"] = unit.Stats.AdditionalAttackBonus.ModifiedValue, ["damageBonus"] = unit.Stats.AdditionalDamage.ModifiedValue,
                    ["facts"] = unit.Descriptor.Progression.Features.Enumerable.Count(), ["buffs"] = unit.Buffs.RawFacts.Count,
                    ["abilities"] = unit.Descriptor.Abilities.Enumerable.Count(), ["toggles"] = unit.Descriptor.ActivatableAbilities.Enumerable.Count()
                };
            }
        }

        private static JObject Slot(HandSlot slot)
        {
            return new JObject { ["item"] = slot.MaybeItem == null ? null : slot.MaybeItem.Blueprint.name, ["active"] = slot.Active, ["disabled"] = slot.Disabled };
        }

        private void Kept(string moment, IEnumerable<string> names)
        {
            foreach (string name in names) Expect((bool)record[moment][name]["ownSwordInHand"], moment + ": " + name + " does not hold its sword");
        }

        private static UnitEntityData Companion(string name, Vector3 at)
        {
            MethodInfo add = typeof(Game).GetMethod("AddUnitToPersistentSate", Any);
            var unit = (UnitEntityData)add.Invoke(Game.Instance, new object[] { BlueprintRoot.Instance.DefaultPlayerCharacter });
            unit.Descriptor.State.CanRemoveFromParty = true;
            unit.Descriptor.CustomName = Prefix + name;
            unit.AttachToViewOnLoad(null);
            Game.Instance.Player.AddCompanion(unit);
            unit.IsInGame = true;
            unit.Position = at;
            if (!unit.Descriptor.IsTurnedOn) unit.Descriptor.TurnOn();
            unit.IsBrainActive = false;
            return unit;
        }

        private static void LevelOnce(UnitEntityData unit)
        {
            LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null, LevelUpState.CharBuildMode.CharGen);
            try
            {
                if (!controller.SelectClass(ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(Fighter), false)) throw new InvalidOperationException("the level-up refused Fighter");
                controller.ApplyClassMechanics();
                typeof(LevelUpController).GetMethod("ApplyLevelup", Any).Invoke(controller, new object[] { unit.Descriptor });
            }
            finally { controller.Cancel(); }
        }

        private UnitEntityData Hostile(UnitEntityData enemyOf, Vector3 at)
        {
            BlueprintUnit source = BlueprintRoot.Instance.DefaultPlayerCharacter;
            foreach (BlueprintFaction faction in ResourcesLibrary.GetBlueprints<BlueprintUnit>().OrderBy(value => value.AssetGuid, StringComparer.Ordinal)
                .Select(value => value.Faction).Where(value => value != null && !ReferenceEquals(value, source.Faction)).Distinct())
            {
                BlueprintUnit clone = UnityEngine.Object.Instantiate(source);
                clone.name = "KmgSavedForm_Hostile";
                clone.Faction = faction;
                UnitEntityData unit = Game.Instance.EntityCreator.SpawnUnit(clone, at, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
                if (unit.IsEnemy(enemyOf))
                {
                    hostileClone = clone;
                    unit.Descriptor.State.Immortality.Retain();
                    return unit;
                }
                Unqueue(unit);
                unit.Dispose();
                UnityEngine.Object.DestroyImmediate(clone);
            }
            throw new InvalidOperationException("no faction is hostile to the party");
        }

        /// <summary>SpawnUnit only queues a unit; one disposed while still queued would break the queue for every later one.</summary>
        private static void Unqueue(UnitEntityData unit)
        {
            var queue = (System.Collections.IList)typeof(Kingmaker.Controllers.EntityCreationController).GetField("m_ToCreate", Any).GetValue(Game.Instance.EntityCreator);
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                FieldInfo entity = queue[i].GetType().GetField("Entity", Any);
                if (entity != null && ReferenceEquals(entity.GetValue(queue[i]), unit)) queue.RemoveAt(i);
            }
        }
    }
}
