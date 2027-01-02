using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Weapon Training (Firearms) on characters who chose it in a native level-up, against a twin who chose Bows (or
    /// Crossbows) at the same level and took every other step alike. Nobody here is given a training by the fixture.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string GunTrainingChoice = "3f6c5b8a19d447df9d6af862bc4f83a1", GunTrainingPistolGuid = "58b90ab430a249a8a482eaf27b65d874";

        /// <summary>
        /// Every attack of one unit as it happened: item, hand, target, roll, the facts behind the attack bonus and behind the
        /// weapon damage (by blueprint GUID), and each damage event with the attack it belongs to and its packets.
        /// </summary>
        private sealed class TrainingWatch : IGlobalRulebookHandler<RuleAttackWithWeapon>, IGlobalRulebookHandler<RuleCalculateWeaponStats>,
            IGlobalRulebookHandler<RuleDealDamage>
        {
            private readonly Dictionary<int, JArray> damageFacts = new Dictionary<int, JArray>();
            internal UnitEntityData Actor;
            internal JArray Attacks = new JArray(), Damage = new JArray();

            internal void Start(UnitEntityData actor) { Actor = actor; Attacks = new JArray(); Damage = new JArray(); damageFacts.Clear(); }

            internal JObject Volley() => new JObject { ["attacks"] = Attacks, ["damage"] = Damage };

            public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt) { }
            public void OnEventDidTrigger(RuleCalculateWeaponStats evt)
            {
                if (!ReferenceEquals(evt.Initiator, Actor) || evt.AttackWithWeapon == null) return;
                damageFacts[RuntimeHelpers.GetHashCode(evt.AttackWithWeapon)] = new JArray(evt.Initiator.Stats.AdditionalDamage.Modifiers
                    .Select(value => (value.Source?.Blueprint?.AssetGuid ?? "?") + ":" + value.ModValue));
            }

            public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
            public void OnEventDidTrigger(RuleAttackWithWeapon evt)
            {
                if (!ReferenceEquals(evt.Initiator, Actor) || evt.AttackRoll == null) return;
                damageFacts.TryGetValue(RuntimeHelpers.GetHashCode(evt), out JArray facts);
                Attacks.Add(new JObject
                {
                    ["attack"] = RuntimeHelpers.GetHashCode(evt.AttackRoll), ["weapon"] = evt.Weapon.Blueprint.name, ["hand"] = Hand(Actor, evt.Weapon),
                    ["target"] = evt.Target.UniqueId, ["natural"] = (int)evt.AttackRoll.Roll, ["bonus"] = evt.AttackRoll.AttackBonus,
                    ["hit"] = evt.AttackRoll.IsHit, ["critical"] = evt.AttackRoll.IsCriticalConfirmed,
                    ["attackFacts"] = new JArray((evt.AttackRoll.AttackBonusRule?.BonusSources ?? new List<BonusSource>())
                        .Select(value => (value.Source?.Blueprint?.AssetGuid ?? "?") + ":" + value.Bonus)),
                    ["damageFacts"] = facts ?? new JArray()
                });
            }

            public void OnEventAboutToTrigger(RuleDealDamage evt) { }
            public void OnEventDidTrigger(RuleDealDamage evt)
            {
                if (!ReferenceEquals(evt.Initiator, Actor)) return;
                bool weapon = evt.AttackRoll?.RuleAttackWithWeapon != null;
                Damage.Add(new JObject
                {
                    ["kind"] = weapon ? "weapon" : "other", ["attack"] = weapon ? RuntimeHelpers.GetHashCode(evt.AttackRoll) : 0, ["target"] = evt.Target.UniqueId,
                    ["packets"] = new JArray(evt.ResultDamage.Select(value => new JObject { ["type"] = Packet(value.Source), ["dice"] = value.Source.Dice.ToString(),
                        ["flat"] = value.Source.Bonus }))
                });
            }

            private static string Packet(BaseDamage value) => value.GetType().Name + (value is EnergyDamage energy ? ":" + energy.EnergyType : "");
        }

        /// <summary>
        /// Null if the two volleys differ by this one training and nothing else: +1 to hit and +1 on the first packet of the
        /// weapon hit, once, from the training itself, on every covered attack; every other packet and event the same.
        /// </summary>
        private static string VolleyProblem(JToken trained, JToken control, bool covered, bool sameRolls = true)
        {
            Func<JToken, Dictionary<string, JToken>> keyed = volley => volley["attacks"].GroupBy(value => value["target"] + "|" + value["hand"])
                .SelectMany(group => group.Select((value, index) => new KeyValuePair<string, JToken>(group.Key + "|" + index, value)))
                .ToDictionary(value => value.Key, value => value.Value);
            Dictionary<string, JToken> with = keyed(trained), without = keyed(control);
            if (with.Count == 0 || !with.Keys.OrderBy(value => value, StringComparer.Ordinal).SequenceEqual(without.Keys.OrderBy(value => value, StringComparer.Ordinal)))
                return "different attacks";
            string own = FirearmTrainingGuid + ":1";
            int expected = covered ? 1 : 0;
            foreach (string key in with.Keys)
            {
                JToken a = without[key], b = with[key];
                if ((string)a["weapon"] != (string)b["weapon"] || !(bool)a["hit"] || !(bool)b["hit"] || key.Contains("|neither|")) return key + ": no matching hits";
                if (sameRolls && ((int)a["natural"] != (int)b["natural"] || (bool)a["critical"] != (bool)b["critical"])) return key + ": different rolls";
                if ((int)b["bonus"] - (int)a["bonus"] != expected) return key + ": attack bonus " + a["bonus"] + " -> " + b["bonus"];
                foreach (string facts in new[] { "attackFacts", "damageFacts" })
                    if (b[facts].Count(value => (string)value == own) != expected || b[facts].Count(value => ((string)value).StartsWith(FirearmTrainingGuid)) != expected ||
                        a[facts].Any(value => ((string)value).StartsWith(FirearmTrainingGuid))) return key + ": " + facts + " " + b[facts].ToString(Newtonsoft.Json.Formatting.None);
                Func<JToken, JToken, JToken[]> hits = (volley, attack) => volley["damage"].Where(value => (string)value["kind"] == "weapon" &&
                    (int)value["attack"] == (int)attack["attack"] && (string)value["target"] == (string)attack["target"]).ToArray();
                JToken[] old = hits(control, a), now = hits(trained, b);
                if (old.Length != 1 || now.Length != 1) return key + ": " + old.Length + " and " + now.Length + " weapon hits";
                JToken[] p = old[0]["packets"].ToArray(), q = now[0]["packets"].ToArray();
                if (p.Length == 0 || p.Length != q.Length) return key + ": different weapon packets";
                for (int i = 0; i < p.Length; i++)
                    if ((string)p[i]["type"] != (string)q[i]["type"] || (string)p[i]["dice"] != (string)q[i]["dice"] ||
                        (int)q[i]["flat"] - (int)p[i]["flat"] != (i == 0 ? expected : 0)) return key + ": weapon packet " + i + " " + p[i].ToString(Newtonsoft.Json.Formatting.None) + " -> " + q[i].ToString(Newtonsoft.Json.Formatting.None);
            }
            if (trained["damage"].Count(value => (string)value["kind"] == "weapon") != with.Count) return "a weapon hit without its attack";
            Func<JToken, string[]> others = volley => volley["damage"].Where(value => (string)value["kind"] != "weapon")
                .Select(value => value["target"] + "|" + value["packets"].ToString(Newtonsoft.Json.Formatting.None)).OrderBy(value => value, StringComparer.Ordinal).ToArray();
            return others(control).SequenceEqual(others(trained)) ? null : "another damage event changed";
        }

        private UnitEntityData[] Twins(string label, Vector3 at, JObject row, Action<UnitEntityData, JObject> more)
        {
            return new[] { FirearmTrainingGuid, BowTrainingGuid }.Select(group =>
            {
                var steps = new JObject();
                row[group == FirearmTrainingGuid ? "trained" : "control"] = steps;
                UnitEntityData unit = TrainedFighter(label + (group == FirearmTrainingGuid ? "Trained" : "Control"), at, 5, new Dictionary<int, string[]> { [5] = new[] { group } }, steps);
                steps["pureFighterMayFire"] = MayFireNow(unit);
                steps["pureFighterProficient"] = unit.Descriptor.HasFact((BlueprintFeature)ProductStatic(Bootstrap, "FirearmProficiency"));
                more(unit, steps);
                steps["mayFire"] = MayFireNow(unit);
                steps["ranks"] = TrainingRanks(unit);
                steps["dexterity"] = unit.Descriptor.Stats.Dexterity.ModifiedValue;
                steps["dexterityBonus"] = unit.Descriptor.Stats.Dexterity.Bonus;
                steps["automatic"] = new JArray(steps.Descendants().OfType<JProperty>().Where(value => value.Name == "automaticPicks").SelectMany(value => value.Value)
                    .Select(value => value["selection"] + ">" + value["feature"] + ">" + value["param"]));
                observer.Shooters.Add(unit);
                return unit;
            }).ToArray();
        }

        private static bool MayFireNow(UnitEntityData unit) => (bool)Product("KingmakerGunslinger.Firing.FirearmUseEligibility").GetMethod("HasFiringAuthority", Any)
            .Invoke(null, new object[] { unit.Descriptor });

        private void JudgeTwins(JObject row, string what)
        {
            JToken a = row["control"], b = row["trained"];
            Expect(!(bool)b["pureFighterMayFire"] && !(bool)b["pureFighterProficient"] && (int)b["ranks"]["KMG_WeaponTrainingFirearms"] == 1 && b["ranks"].Count() == 1 &&
                a["ranks"].Count() == 1 && (int)a["ranks"]["WeaponTrainingBows"] == 1, what + ": the trainings, or a pure Fighter's permission or proficiency");
            Expect((bool)a["mayFire"] && (bool)b["mayFire"] && JToken.DeepEquals(a["automatic"], b["automatic"]) && (int)a["dexterity"] == (int)b["dexterity"], what + ": the two characters are no match");
        }

        private static ItemEntityWeapon Arm(UnitEntityData unit, ItemEntityWeapon main, ItemEntityWeapon off = null)
        {
            if (unit.Body.SecondaryHand != null && unit.Body.SecondaryHand.HasItem) unit.Body.SecondaryHand.RemoveItem(false);
            if (unit.Body.PrimaryHand.HasItem) unit.Body.PrimaryHand.RemoveItem(false);
            unit.Body.PrimaryHand.InsertItem(main);
            if (off != null) unit.Body.SecondaryHand.InsertItem(off);
            unit.View.HandsEquipment.UpdateAll();
            unit.View.HandsEquipment.ForceSwitch(true);
            if (!ReferenceEquals(unit.Body.PrimaryHand.MaybeWeapon, main)) throw new InvalidOperationException(main.Blueprint.name + " did not stay in the hand");
            return main;
        }

        /// <summary>For a weapon in the hand: equipping it takes away what its blueprint does not list.</summary>
        private static void Enchant(ItemEntityWeapon weapon, BlueprintWeaponEnchantment property)
        {
            weapon.AddEnchantment(property, null, null);
            if (weapon.Enchantments.Count(value => value.Blueprint == property && value.Active) != 1) throw new InvalidOperationException(property.name + " is not active on the weapon");
        }

        /// <summary>One single attack ordered through the game's own command, its natural roll fixed.</summary>
        private IEnumerable<object> OrderShot(TrainingWatch watch, UnitEntityData shooter, UnitEntityData target, int natural, JObject row)
        {
            Game.Instance.IsPaused = true;
            Fight(shooter, target);
            shooter.CombatState.Cooldown.StandardAction = 0f;
            shooter.CombatState.Cooldown.MoveAction = 0f;
            shooter.Commands.InterruptAll(true);
            if (!shooter.IsInState || !target.IsInState) throw new InvalidOperationException("the shooter or the target was never added to the area");
            watch.Start(shooter);
            QueueNatural(natural);
            var order = new UnitAttack(target) { IsSingleAttack = true };
            order.IgnoreCooldown(null);
            Game.Instance.IsPaused = false;
            shooter.Commands.Run(order);
            float started = Time.realtimeSinceStartup;
            yield return Until("the ordered shot", () => order.IsFinished || Time.realtimeSinceStartup > started + 12f, 60);
            Game.Instance.IsPaused = false;
            yield return GameSeconds(1.2);
            CancelNatural();
            row.Merge(watch.Volley());
            row["command"] = new JObject { ["acted"] = order.IsActed, ["finished"] = order.IsFinished, ["result"] = order.Result.ToString() };
            Expect(order.IsActed && order.Result == UnitCommand.ResultType.Success, shooter.Blueprint.name + ": the ordered shot ended " + order.Result);
            Game.Instance.IsPaused = true;
        }

        private IEnumerator<object> FighterFirearmShots()
        {
            Game.Instance.IsPaused = true;
            Record["clearanceMeters"] = FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 along = (to - from).normalized, across = Vector3.Cross(along, Vector3.up).normalized, wait = from - along * 3f;
            var gunslinger = Blueprint<BlueprintCharacterClass>("class");
            var build = new JObject();
            Record["build"] = build;
            // Fighter 5 and Gunslinger 5: both classes' trainings, each from its own native choice.
            UnitEntityData[] pair = Twins("Shooter", from, build, (unit, steps) =>
            {
                var levels = new JArray();
                steps["gunslinger"] = levels;
                for (int level = 1; level <= 5; level++)
                {
                    var one = new JObject();
                    LevelWith(unit, gunslinger, level, level == 5 ? new[] { new Pick(GunTrainingChoice, GunTrainingPistolGuid) } : new Pick[0], one, true, null, false, CotwLoaded);
                    levels.Add(one);
                    if (level == 5) Expect(one["picks"].All(value => (bool)value["selected"]), "Gun Training (Pistol) was not selectable");
                }
                unit.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
            });
            JudgeTwins(build, "the shooters");
            UnitEntityData trained = pair[0], control = pair[1];
            var watch = new TrainingWatch();
            EventBus.Subscribe(watch);
            try
            {
                // What the character sheet shows for the held weapon.
                var weapons = new[] { Firearm("Pistol"), Firearm("Musket"), Firearm("Blunderbuss"), PlainWeapon(WeaponCategory.LightCrossbow) };
                JObject sheet = ModifiersOf(trained, weapons), other = ModifiersOf(control, weapons);
                Record["sheet"] = new JObject { ["trained"] = sheet, ["control"] = other };
                int dexterity = (int)build["trained"]["dexterityBonus"];
                Expect(weapons.Take(3).All(value => Gain(other, sheet, value.name, 1)) && Same(other, sheet, weapons[3].name), "the sheet: more or less than +1/+1 on firearms only");
                Expect(dexterity > 0 && (int)other[weapons[0].name]["damage"] - (int)other[weapons[1].name]["damage"] == dexterity &&
                    (int)sheet[weapons[0].name]["damage"] - (int)sheet[weapons[1].name]["damage"] == dexterity, "Gun Training (Pistol) does not add Dexterity once to pistols only");

                Record["isolated"] = IsolateAttackWitnesses(trained, control);
                foreach (UnitEntityData unit in pair) unit.Stats.AdditionalAttackBonus.BaseValue = 60;
                UnitEntityData target = Dummy(trained, Vector3.Lerp(from, to, 0.5f));
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                Pin(target, false);
                Action<UnitEntityData> stand = active =>
                {
                    foreach (UnitEntityData unit in pair) { unit.Commands.InterruptAll(true); unit.Position = ReferenceEquals(unit, active) ? from : wait; }
                };
                BlueprintItemWeapon named = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "KMG_DuelistsRebuttal_Item"),
                    magical = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "KMG_MusketPlus1_Item");
                BlueprintWeaponEnchantment flaming = ResourcesLibrary.GetBlueprints<BlueprintWeaponEnchantment>().Single(value => value.name == "Flaming");
                var cases = new Dictionary<string, Func<UnitEntityData, ItemEntityWeapon>>
                {
                    ["pistol"] = unit => new ItemEntityWeapon(weapons[0]), ["musket"] = unit => new ItemEntityWeapon(weapons[1]), ["blunderbuss"] = unit => new ItemEntityWeapon(weapons[2]),
                    ["named pistol"] = unit => new ItemEntityWeapon(named), ["musket +1"] = unit => new ItemEntityWeapon(magical),
                    ["battered pistol"] = unit => { var item = new ItemEntityWeapon(weapons[0]); ProductItems.BindBattered(item, unit); return item; },
                    ["flaming pistol"] = unit => new ItemEntityWeapon(weapons[0]),
                    ["light crossbow"] = unit => new ItemEntityWeapon(weapons[3])
                };
                var shots = new JObject();
                Record["shots"] = shots;
                foreach (string name in cases.Keys)
                    foreach (int natural in name == "pistol" || name == "musket" || name == "blunderbuss" || name == "light crossbow" ? new[] { 15, 20 } : new[] { 15 })
                    {
                        // A blunderbuss fires its cone below; here it is one attack like the others.
                        var row = new JObject();
                        shots[name + " natural " + natural] = row;
                        foreach (UnitEntityData unit in pair)
                        {
                            Game.Instance.IsPaused = true;
                            stand(unit);
                            ItemEntityWeapon weapon = Arm(unit, cases[name](unit));
                            if (name == "flaming pistol") Enchant(weapon, flaming);
                            if (name != "light crossbow") LoadRound(weapon);
                            var one = new JObject();
                            row[ReferenceEquals(unit, trained) ? "trained" : "control"] = one;
                            foreach (object step in OrderShot(watch, unit, target, natural, one)) yield return step;
                        }
                        string problem = VolleyProblem(row["trained"], row["control"], name != "light crossbow");
                        row["verdict"] = problem ?? "ok";
                        Expect(problem == null, name + " at natural " + natural + ": " + problem);
                        Expect(row["trained"]["attacks"].Count() == 1 && (bool)row["trained"]["attacks"][0]["critical"] == (natural == 20), name + " at natural " + natural + ": attacks or critical");
                        if (name == "flaming pistol") Expect(row["trained"]["damage"].Count() == 1 && row["trained"]["damage"][0]["packets"].Count() == 2, "the flaming pistol did not deal two packets in its one hit");
                    }

                // A natural 1 misfires for both alike.
                var misfire = new JObject();
                Record["misfire"] = misfire;
                foreach (UnitEntityData unit in pair)
                {
                    Game.Instance.IsPaused = true;
                    stand(unit);
                    ItemEntityWeapon weapon = Arm(unit, new ItemEntityWeapon(weapons[1]));
                    LoadRound(weapon);
                    var one = new JObject();
                    misfire[ReferenceEquals(unit, trained) ? "trained" : "control"] = one;
                    foreach (object step in OrderShot(watch, unit, target, 1, one)) yield return step;
                    one["weapon"] = FullState(weapon);
                }
                Expect((string)misfire["trained"]["weapon"]["condition"] == "Broken" && (string)misfire["control"]["weapon"]["condition"] == "Broken" &&
                    misfire.Properties().All(value => !value.Value["damage"].Any() && value.Value["attacks"].All(attack => !(bool)attack["hit"])), "a natural 1 did not misfire alike: " + misfire["trained"]["weapon"] + misfire["control"]["weapon"]);

                // A player's full attack with a loaded pistol in each hand, until both land. A natural 1 needs another volley.
                var dual = new JObject();
                Record["dualPistols"] = dual;
                Type orders = Product("KingmakerGunslinger.Firing.NativeFirearmAttackOrder");
                foreach (UnitEntityData unit in pair)
                {
                    string who = ReferenceEquals(unit, trained) ? "trained" : "control";
                    var tries = new JArray();
                    dual[who + "Volleys"] = tries;
                    for (int volley = 1; volley <= 4 && dual[who] == null; volley++)
                    {
                        Game.Instance.IsPaused = true;
                        stand(unit);
                        ItemEntityWeapon main = new ItemEntityWeapon(weapons[0]), off = new ItemEntityWeapon(weapons[0]);
                        Arm(unit, main, off);
                        SetRounds(main, true);
                        SetRounds(off, true);
                        Fight(unit, target);
                        unit.CombatState.Cooldown.StandardAction = 0f;
                        unit.CombatState.Cooldown.MoveAction = 0f;
                        watch.Start(unit);
                        Game.Instance.IsPaused = false;
                        yield return GameSeconds(0.5);
                        var command = (UnitCommand)orders.GetMethod("CreateAttack", Any).Invoke(null, new object[] { unit, target });
                        if (command == null) throw new InvalidOperationException("the player's attack order was refused");
                        object invocation = orders.GetMethod("BeginInput", Any).Invoke(null, null);
                        orders.GetMethod("Submit", Any).Invoke(null, new object[] { unit.Commands, command, invocation });
                        orders.GetMethod("CompleteInput", Any).Invoke(null, new[] { invocation });
                        orders.GetMethod("EndInput", Any).Invoke(null, new[] { invocation });
                        double ordered = Now();
                        yield return Until("the player's full attack", () => command.IsFinished || Now() > ordered + 12d, 60);
                        yield return GameSeconds(1.2);
                        JObject one = watch.Volley();
                        one["command"] = new JObject { ["acted"] = command.IsActed, ["finished"] = command.IsFinished, ["result"] = command.Result.ToString() };
                        tries.Add(one);
                        if (command.Result == UnitCommand.ResultType.Success && one["attacks"].Count() == 2 && one["attacks"].All(value => (bool)value["hit"]) &&
                            one["attacks"].Select(value => (string)value["hand"]).OrderBy(value => value).SequenceEqual(new[] { "primary", "secondary" })) dual[who] = one;
                        yield return GameSeconds(6.5);
                    }
                }
                string dualProblem = dual["trained"] == null || dual["control"] == null ? "no volley in which both pistols hit" : VolleyProblem(dual["trained"], dual["control"], true, false);
                dual["verdict"] = dualProblem ?? "ok";
                Expect(dualProblem == null, "two pistols: " + dualProblem);
                Game.Instance.IsPaused = true;
                RemoveWitness(target);

                // One cone over the same two creatures.
                var volleyRow = new JObject();
                Record["scatter"] = volleyRow;
                UnitEntityData left = Dummy(trained, from + along * 3f + across * 0.8f), right = Dummy(trained, from + along * 3f - across * 0.8f);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                Pin(left, false);
                Pin(right, false);
                foreach (UnitEntityData unit in pair)
                {
                    Game.Instance.IsPaused = true;
                    stand(unit);
                    LoadRound(Arm(unit, new ItemEntityWeapon(weapons[2])));
                    foreach (object step in Cone(watch, unit, left, volleyRow, ReferenceEquals(unit, trained) ? "trained" : "control")) yield return step;
                }
                string cone = VolleyProblem(volleyRow["trained"], volleyRow["control"], true);
                volleyRow["verdict"] = cone ?? "ok";
                Expect(cone == null && new[] { left, right }.All(unit => volleyRow["trained"]["attacks"].Count(value => (string)value["target"] == unit.UniqueId) == 1) &&
                    volleyRow["trained"]["attacks"].Count() == 2, "scatter volley: " + cone);
                RemoveWitness(left);
                RemoveWitness(right);
            }
            finally { EventBus.Unsubscribe(watch); }
            RemoveSpawned();
            yield return null;
        }

        private IEnumerable<object> Cone(TrainingWatch watch, UnitEntityData shooter, UnitEntityData aim, JObject into, string key)
        {
            watch.Start(shooter);
            string error = null;
            Game.Instance.IsPaused = false;
            yield return null;
            int seed = SeedD20(15);
            try
            {
                Product("KingmakerGunslinger.Scatter.ScatterShotRuntime").GetMethods(Any).Single(method => method.Name == "Execute" && method.GetParameters()[1].ParameterType == typeof(UnitEntityData))
                    .Invoke(null, new object[] { shooter, aim, (Action<RuleAttackWithWeapon>)(attack =>
                    {
                        UnityEngine.Random.InitState(seed);
                        Kingmaker.RuleSystem.Rulebook.Trigger(attack);
                    }), new[] { 15, 15 } });
            }
            catch (TargetInvocationException exception) { error = (exception.InnerException ?? exception).Message; }
            yield return GameSeconds(1.5);
            JObject row = watch.Volley();
            row["error"] = error;
            into[key] = row;
            Expect(error == null, key + " cone: " + error);
        }

        /// <summary>A trained Fighter who is a Gun Chemist too: only the weapon's own packet gains the bonus.</summary>
        private IEnumerator<object> FighterFirearmOrdnance()
        {
            Game.Instance.IsPaused = true;
            Record["clearanceMeters"] = FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 along = (to - from).normalized, across = Vector3.Cross(along, Vector3.up).normalized, wait = from - along * 3f;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            BlueprintArchetype archetype = ChemistArchetype();
            var resource = (BlueprintAbilityResource)Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "Resource");
            var build = new JObject();
            Record["build"] = build;
            UnitEntityData[] pair = Twins("Chemist", from, build, (unit, steps) =>
            {
                unit.Descriptor.Stats.Intelligence.BaseValue = 18;
                var levels = new JArray();
                steps["gunChemist"] = levels;
                for (int level = 1; level <= 4; level++)
                {
                    var one = new JObject();
                    LevelWith(unit, alchemist, level, new Pick[0], one, true, level == 1 ? archetype : null, false, true);
                    levels.Add(one);
                }
            });
            JudgeTwins(build, "the Gun Chemists");
            UnitEntityData trained = pair[0], control = pair[1];
            var watch = new TrainingWatch();
            EventBus.Subscribe(watch);
            try
            {
                using (var ammo = new AmmunitionScope())
                {
                    ammo.Exactly(40, 40, 0);
                    Record["isolated"] = IsolateAttackWitnesses(trained, control);
                    foreach (UnitEntityData unit in pair) unit.Stats.AdditionalAttackBonus.BaseValue = 60;
                    Action<UnitEntityData> stand = active =>
                    {
                        foreach (UnitEntityData unit in pair) { unit.Commands.InterruptAll(true); unit.Position = ReferenceEquals(unit, active) ? from : wait; }
                    };
                    BlueprintWeaponEnchantment flaming = ResourcesLibrary.GetBlueprints<BlueprintWeaponEnchantment>().Single(value => value.name == "Flaming");
                    UnitEntityData target = Dummy(trained, Vector3.Lerp(from, to, 0.5f));
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(0.5);
                    Pin(target, true);
                    Buff[] own = target.Buffs.Enumerable.ToArray();
                    foreach (string name in new[] { "infused", "infused flaming", "infused flare cartridge", "flare cartridge", "infused upgraded flaming", "ordinary at zero ordnance" })
                    {
                        // The crafting mod's own upgraded pistol, where there is a crafting mod.
                        bool upgraded = name == "infused upgraded flaming";
                        if (upgraded && !HasCrafting()) continue;
                        var row = new JObject();
                        Record[name] = row;
                        foreach (UnitEntityData unit in pair)
                        {
                            Game.Instance.IsPaused = true;
                            stand(unit);
                            var pistol = new ItemEntityWeapon(upgraded ? CraftedCopy(Firearm("Pistol"), "Flaming") : Firearm("Pistol"));
                            Arm(unit, pistol);
                            if (name == "infused flaming") Enchant(pistol, flaming);
                            bool empty = name == "ordinary at zero ordnance", flare = name.EndsWith("flare cartridge", StringComparison.Ordinal);
                            PrepareLoad(unit, pistol, resource, Toggle(unit), name.StartsWith("infused", StringComparison.Ordinal));
                            if (flare) LoadDragonsBreath(pistol, "FlareCartridge");
                            if (empty) unit.Descriptor.Resources.Spend(resource, unit.Descriptor.Resources.GetResourceAmount(resource));
                            var one = new JObject { ["ordnanceBefore"] = unit.Descriptor.Resources.GetResourceAmount(resource), ["maximum"] = resource.GetMaxAmount(unit.Descriptor), ["mayFire"] = MayFireNow(unit), ["cartridge"] = LoadedWith(pistol) };
                            row[ReferenceEquals(unit, trained) ? "trained" : "control"] = one;
                            // A Flare Cartridge blinds its target, which helps the next attack, and dazzles others within 20 ft, which hinders it.
                            Buff[] added = target.Buffs.Enumerable.Except(own).ToArray();
                            one["takenOffTheTarget"] = new JArray(added.Select(value => value.Blueprint.name));
                            foreach (Buff buff in added) target.Buffs.RemoveFact(buff);
                            Buff[] caught = unit.Buffs.Enumerable.Where(value => ReferenceEquals(value.Context.MaybeCaster, ReferenceEquals(unit, trained) ? control : trained)).ToArray();
                            one["takenOffTheShooter"] = new JArray(caught.Select(value => value.Blueprint.name));
                            foreach (Buff buff in caught) unit.Buffs.RemoveFact(buff);
                            foreach (object step in OrderShot(watch, unit, target, 15, one)) yield return step;
                            one["ordnanceAfter"] = unit.Descriptor.Resources.GetResourceAmount(resource);
                            one["roundsAfter"] = FullState(pistol)["loadedRounds"];
                        }
                        // One infused shot a round.
                        Game.Instance.IsPaused = false;
                        yield return GameSeconds(6.5);
                        string problem = VolleyProblem(row["trained"], row["control"], true);
                        row["verdict"] = problem ?? "ok";
                        Expect(problem == null, name + " shot: " + problem);
                        int separate = row["trained"]["damage"].Count(value => (string)value["kind"] == "other"), packets = row["trained"]["damage"].Where(value => (string)value["kind"] == "weapon").Sum(value => value["packets"].Count());
                        Expect(separate == (name.StartsWith("infused", StringComparison.Ordinal) ? 1 : 0) && new[] { "trained", "control" }.All(who => ((string)row[who]["cartridge"] == "FlareCartridge") == name.EndsWith("flare cartridge", StringComparison.Ordinal)) && packets == (name.EndsWith("flaming", StringComparison.Ordinal) ? 2 : 1), name + " shot: " + separate + " separate damage events, " + packets + " weapon packets");
                        if (name == "ordinary at zero ordnance")
                            foreach (string who in new[] { "trained", "control" })
                                Expect((int)row[who]["ordnanceBefore"] == 0 && (int)row[who]["ordnanceAfter"] == 0 && (bool)row[who]["mayFire"] && (int)row[who]["roundsAfter"] == 0, who + ": the ordinary shot without ordnance");
                    }

                    // The comparison itself has to refuse a bonus that moved from the weapon to the ordnance.
                    JObject moved = (JObject)Record["infused"]["trained"].DeepClone();
                    JToken from1 = moved["damage"].First(value => (string)value["kind"] == "weapon")["packets"][0], to1 = moved["damage"].First(value => (string)value["kind"] == "other")["packets"][0];
                    from1["flat"] = (int)from1["flat"] - 1;
                    to1["flat"] = (int)to1["flat"] + 1;
                    JObject copied = (JObject)Record["infused"]["trained"].DeepClone();
                    JToken extra = copied["damage"].First(value => (string)value["kind"] == "other")["packets"][0];
                    extra["flat"] = (int)extra["flat"] + 1;
                    Record["selfCheck"] = new JObject { ["moved"] = VolleyProblem(moved, Record["infused"]["control"], true), ["alsoOnOrdnance"] = VolleyProblem(copied, Record["infused"]["control"], true) };
                    Expect((string)Record["selfCheck"]["moved"] != null && (string)Record["selfCheck"]["alsoOnOrdnance"] != null, "the comparison accepts the bonus on the ordnance");
                    Game.Instance.IsPaused = true;
                    RemoveWitness(target);

                    // An infused cone: one weapon hit and one splash on each creature.
                    var volley = new JObject();
                    Record["infused scatter"] = volley;
                    UnitEntityData left = Dummy(trained, from + along * 3f + across * 0.8f), right = Dummy(trained, from + along * 3f - across * 0.8f);
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(0.5);
                    Pin(left, true);
                    Pin(right, true);
                    foreach (UnitEntityData unit in pair)
                    {
                        Game.Instance.IsPaused = true;
                        stand(unit);
                        ItemEntityWeapon gun = Arm(unit, new ItemEntityWeapon(Firearm("Blunderbuss")));
                        PrepareLoad(unit, gun, resource, Toggle(unit), true);
                        foreach (object step in Cone(watch, unit, left, volley, ReferenceEquals(unit, trained) ? "trained" : "control")) yield return step;
                    }
                    string cone = VolleyProblem(volley["trained"], volley["control"], true);
                    volley["verdict"] = cone ?? "ok";
                    Expect(cone == null && new[] { left, right }.All(unit => volley["trained"]["damage"].Count(value => (string)value["target"] == unit.UniqueId && (string)value["kind"] == "other") == 1 &&
                        volley["trained"]["damage"].Count(value => (string)value["target"] == unit.UniqueId && (string)value["kind"] == "weapon") == 1), "infused cone: " + cone);

                    // A Dragon's Breath Cartridge does its own damage and is no weapon attack, so the training changes nothing. The gun
                    // is the crafting mod's upgraded blunderbuss, where there is a crafting mod. Same dice and same saves for both.
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                    var breath = new JObject();
                    Record["infused dragon's breath"] = breath;
                    var saves = new CartridgeSaves();
                    saves.Tracked.Add(left);
                    saves.Tracked.Add(right);
                    EventBus.Subscribe(saves);
                    try
                    {
                        foreach (UnitEntityData unit in pair)
                        {
                            string who = ReferenceEquals(unit, trained) ? "trained" : "control";
                            Game.Instance.IsPaused = true;
                            stand(unit);
                            ItemEntityWeapon gun = Arm(unit, new ItemEntityWeapon(HasCrafting() ? CraftedCopy(Firearm("Blunderbuss"), "Flaming") : Firearm("Blunderbuss")));
                            PrepareLoad(unit, gun, resource, Toggle(unit), true);
                            LoadDragonsBreath(gun);
                            string loaded = LoadedWith(gun);
                            watch.Start(unit);
                            Game.Instance.IsPaused = false;
                            yield return null;
                            FireCone(unit, left, breath, who);
                            yield return GameSeconds(1.5);
                            breath[who]["cartridge"] = loaded;
                            ((JObject)breath[who]).Merge(watch.Volley());
                        }
                    }
                    finally { EventBus.Unsubscribe(saves); }
                    breath["saves"] = saves.Rows;
                    Func<JToken, string[]> events = who => who["damage"].Select(value => value["target"] + "|" + value["kind"] + "|" + value["packets"].ToString(Newtonsoft.Json.Formatting.None)).OrderBy(value => value, StringComparer.Ordinal).ToArray();
                    Expect(new[] { "trained", "control" }.All(who => breath[who]["error"] == null && (string)breath[who]["cartridge"] == "DragonsBreathCartridge" && (long)breath[who]["liveDischargesDelta"] == 1 && (long)breath[who]["deliveriesDelta"] == 1 && !breath[who]["attacks"].Any() &&
                            new[] { left, right }.All(unit => breath[who]["damage"].Count(value => (string)value["target"] == unit.UniqueId) >= 2)) && events(breath["trained"]).SequenceEqual(events(breath["control"])),
                        "infused dragon's breath: the training changed the cartridge's or the infusion's own damage, or one of them is missing: " + breath);
                    RemoveWitness(left);
                    RemoveWitness(right);
                }
            }
            finally { EventBus.Unsubscribe(watch); }
            RemoveSpawned();
            yield return null;
        }

        /// <summary>Gloves of Dueling worn before the choice, a cancelled level, and two armed weapon sets.</summary>
        private IEnumerator<object> FighterFirearmGloves()
        {
            Game.Instance.IsPaused = true;
            var groups = new Dictionary<string, string> { ["firearms"] = FirearmTrainingGuid, ["crossbows"] = CrossbowTrainingGuid, ["bows"] = BowTrainingGuid };
            string axes = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(NewGroupSelection).AllFeatures.Single(value => value.name == "WeaponTrainingAxes").AssetGuid;
            var units = new Dictionary<string, UnitEntityData>();
            var gloves = new Dictionary<string, ItemEntity>();
            var stages = new JObject();
            Record["stages"] = stages;
            foreach (string name in groups.Keys)
            {
                var row = new JObject();
                Record[name] = row;
                UnitEntityData unit = units[name] = TrainedFighter("Gloves" + name, Near(units.Count * 1.5f - 1.5f, 3f), 4, null, row);
                unit.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(new ItemEntityWeapon(Firearm("Pistol")));
                unit.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(new ItemEntityWeapon(PlainWeapon(WeaponCategory.LightCrossbow)));
                gloves[name] = ItemsEntityFactory.CreateEntity(ResourcesLibrary.TryGetBlueprint<BlueprintItemEquipmentGloves>(DuelingGloves));
                gloves[name].Identify();
                unit.Body.Gloves.InsertItem(gloves[name]);
                yield return null;
            }
            // Both sets stay armed for the whole test; only the active set changes.
            Func<UnitEntityData, JObject> read = unit =>
            {
                var row = new JObject { ["ranks"] = TrainingRanks(unit), ["part"] = unit.Get<UnitPartWeaponTraining>()?.WeaponTrainings.Count ?? 0, ["gloves"] = unit.Body.Gloves.MaybeItem != null };
                foreach (int set in new[] { 0, 1, 0, 1 })
                {
                    unit.Body.CurrentHandEquipmentSetIndex = set;
                    ItemEntityWeapon held = unit.Body.PrimaryHand.MaybeWeapon;
                    string key = set == 0 ? "pistol" : "crossbow";
                    if (held == null || Covers(held) != (set == 0)) throw new InvalidOperationException("weapon set " + set + " is not armed as planned");
                    JObject now = Modifiers(unit, held);
                    if (row[key] == null) row[key] = now;
                    else if (!JToken.DeepEquals(row[key], now)) row[key + "AfterSwitchingBack"] = now;
                }
                return row;
            };
            Action<string, int> stage = (name, expected) =>
            {
                var row = new JObject();
                stages[name] = row;
                foreach (string group in units.Keys) row[group] = read(units[group]);
                Func<string, string, string, int> over = (group, weapon, number) => (int)row[group][weapon][number] - (int)row["bows"][weapon][number];
                var gain = new JObject { ["firearms"] = over("firearms", "pistol", "attack") + "/" + over("firearms", "pistol", "damage"), ["crossbows"] = over("crossbows", "crossbow", "attack") + "/" + over("crossbows", "crossbow", "damage") };
                row["gain"] = gain;
                Expect((string)gain["firearms"] == (string)gain["crossbows"] && (int)row["firearms"]["pistol"]["trainingRank"] == (int)row["crossbows"]["crossbow"]["trainingRank"], name + ": the groups differ " + gain.ToString(Newtonsoft.Json.Formatting.None));
                Expect(over("firearms", "crossbow", "attack") == 0 && over("firearms", "crossbow", "damage") == 0 && over("crossbows", "pistol", "attack") == 0 && over("crossbows", "pistol", "damage") == 0, name + ": a bonus on the other weapon");
                Expect(!row.Descendants().OfType<JProperty>().Any(value => value.Name.EndsWith("AfterSwitchingBack")), name + ": switching weapon sets changed a number");
                Expect(expected < 0 || (string)gain["firearms"] == expected + "/" + expected, name + ": expected " + expected + ", got " + gain["firearms"]);
            };
            stage("level 4, gloves worn", 0);
            foreach (string name in new[] { "firearms", "crossbows" })
            {
                UnitEntityData unit = units[name];
                var row = new JObject();
                Record[name + "Cancelled"] = row;
                LevelWith(unit, FighterBlueprint, 5, new[] { new Pick(NewGroupSelection, groups[name]) }, row, false, null, true, CotwLoaded);
                Expect(row["picks"].All(value => (bool)value["selected"]) && (int)row["previewTrainings"].Count() == 1 && (bool)row["cancelled"] && (int)row["classLevelAfter"] == 4 &&
                    !unit.Descriptor.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(groups[name])), name + ": the cancelled choice " + row["previewTrainings"]);
                yield return null;
            }
            stage("choice previewed and cancelled", 0);
            JObject before = (JObject)stages["level 4, gloves worn"], after = (JObject)stages["choice previewed and cancelled"];
            Expect(JToken.DeepEquals(before, after), "a cancelled choice left something behind");
            foreach (string name in groups.Keys) Advance(units[name], 5, 5, new Dictionary<int, string[]> { [5] = new[] { groups[name] } }, (JObject)Record[name]);
            stage("level 5 taken with the gloves worn", -1);
            yield return null;
            Action<bool> wear = on =>
            {
                foreach (string name in units.Keys)
                    if (on) units[name].Body.Gloves.InsertItem(gloves[name]);
                    else units[name].Body.Gloves.RemoveItem(false);
            };
            wear(false);
            stage("gloves taken off", 1);
            wear(true);
            stage("gloves put on again", 3);
            wear(false);
            stage("gloves taken off again", 1);
            wear(true);
            foreach (string name in groups.Keys)
            {
                Advance(units[name], 6, 8, null, (JObject)Record[name]);
                Advance(units[name], 9, 9, new Dictionary<int, string[]> { [9] = new[] { axes, groups[name] } }, (JObject)Record[name]);
            }
            stage("level 9 raised with the gloves worn", 4);
            yield return null;
            wear(false);
            stage("level 9, gloves taken off", 2);
            wear(true);
            stage("level 9, gloves put on again", 4);
            RemoveSpawned();
            yield return null;
        }

        /// <summary>
        /// Call of the Wild's advanced weapon training at the next level: which choices are open, and what every one of their
        /// requirements answers. Weapon Focus is given by the fixture, so that only the training decides Focused Weapon.
        /// </summary>
        private static JObject AdvancedTraining(UnitEntityData unit)
        {
            var row = new JObject();
            var given = new List<Feature>();
            var focus = ResourcesLibrary.TryGetBlueprint<BlueprintParametrizedFeature>("1e1f627d26ad36f43bbd26cc2bf8ac7e");
            foreach (FeatureParam param in new[] { new FeatureParam(WeaponCategory.LightCrossbow), new FeatureParam(WeaponCategory.HeavyCrossbow), PistolFocusParam() })
            {
                Feature feature = unit.Descriptor.Progression.Features.AddFeature(focus, null);
                feature.Param = param;
                feature.Deactivate();
                feature.Activate();
                given.Add(feature);
            }
            LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null, LevelUpState.CharBuildMode.LevelUp);
            try
            {
                controller.SelectClass(FighterBlueprint, false);
                controller.ApplyClassMechanics();
                Func<BlueprintFeature, JObject> ask = feature => new JObject(feature.ComponentsArray.OfType<Prerequisite>().Select((value, index) =>
                    new JProperty(index + ":" + value.GetType().Name, value.Check(null, controller.Preview, controller.State))));
                Func<BlueprintFeature, bool> open = feature => feature.MeetsPrerequisites(null, controller.Preview, controller.State);
                var choices = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(NewGroupSelection).AllFeatures.Where(value => !value.Groups.Contains(FeatureGroup.WeaponTraining)).ToArray();
                row["choices"] = new JObject(choices.Select(value => new JProperty(value.name, new JObject { ["open"] = open(value), ["requirements"] = ask(value) })));
                row["feats"] = new JObject(ResourcesLibrary.GetBlueprints<BlueprintFeatureSelection>().Where(value => value.name != null && value.name.StartsWith("AdvancedWeaponTrainingExtra"))
                    .OrderBy(value => value.name, StringComparer.Ordinal).Select(value => new JProperty(value.name, new JObject { ["open"] = open(value), ["requirements"] = ask(value) })));
                var focused = choices.OfType<BlueprintFeatureSelection>().FirstOrDefault(value => value.name.StartsWith("FocusedWeapon"));
                row["focusedWeaponCount"] = focused == null ? 0 : focused.AllFeatures.Length;
                row["focusedWeapon"] = focused == null ? new JArray() : new JArray(focused.AllFeatures.Where(open).Select(value => value.name));
            }
            finally
            {
                controller.Cancel();
                foreach (Feature feature in given) unit.Descriptor.RemoveFact(feature);
            }
            return row;
        }
    }
}
