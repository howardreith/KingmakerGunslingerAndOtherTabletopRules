using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Weapons that went through the installed crafting mod's own blueprint builder and its own CraftItem and WorkOnProjects
    /// methods. "craftedNamedWeapons" compares each named weapon with its upgraded copy; "craftedFirearmProjects" follows
    /// single pistols through timed projects; "craftedSaveSetup" and "craftedSaveCheck" do the reading across a save.
    /// Only the crafting mod's IMGUI button is not pressed here.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const BindingFlags CraftAny = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string CarrierType = "KingmakerGunslinger.GunChemist.GunChemistRuntime+Carrier";
        private const string RecordType = "KingmakerGunslinger.GunChemist.OrdnanceInfusionRecord";
        private const string GuardType = "KingmakerGunslinger.CraftMagicItemsCompatibility.CraftMagicItemsTransactionGuard";

        private static Type CraftMain() => AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "CraftMagicItems").GetType("CraftMagicItems.Main", true);

        /// <summary>The crafting mod's copy of a weapon with one more enchantment it does not have yet.</summary>
        private static BlueprintItemWeapon CraftedCopy(BlueprintItemWeapon weapon, string enchantment = null)
        {
            BlueprintWeaponEnchantment added = (enchantment == null ? new[] { "Frost", "Flaming", "Corrosive" } : new[] { enchantment }).Select(CraftOps.Enchantment)
                .First(value => !weapon.Enchantments.Contains(value));
            var copy = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(CraftOps.CustomGuid(weapon.AssetGuid, added.AssetGuid));
            if (copy == null || ReferenceEquals(copy, weapon) || !copy.Enchantments.Contains(added))
                throw new InvalidOperationException("the crafting mod made no upgraded copy of " + weapon.name);
            return copy;
        }

        private static ItemEntityWeapon GiveItem(BlueprintItemWeapon blueprint) => (ItemEntityWeapon)Game.Instance.Player.Inventory.Add(new ItemEntityWeapon(blueprint));

        private static ItemEntityWeapon CraftNow(ItemEntityWeapon source, BlueprintItemWeapon copy)
        {
            var result = new ItemEntityWeapon(copy);
            CraftMain().GetMethod("CraftItem", CraftAny).Invoke(null, new object[] { result, source });
            return result;
        }

        private static bool InBag(ItemEntity item) => Game.Instance.Player.Inventory.Contains(item);

        /// <summary>
        /// Removes finished actors the engine's own way. One that is only disposed stays in the area's unit list, the engine
        /// keeps remembering it as an enemy, and Cleave then fails on it because it has no body to measure a reach to.
        /// </summary>
        private void TakeAway(params UnitEntityData[] units)
        {
            foreach (UnitEntityData unit in units)
            {
                observer.Units.Remove(unit);
                spawned.Remove(unit);
                RemoveWitness(unit);
                Game.Instance.State.AwakeUnits.Remove(unit);
            }
        }

        private static int Bodiless(UnitEntityData unit) => unit.Memory.Enemies.Count(info => info.Unit != null && info.Unit.View == null);

        // ---- named weapons ----

        private IEnumerator<object> CraftedNamedWeapons()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            try
            {
                HeldBonus[] named = NamedWeaponBonuses().ToArray();
                Expect(named.Length == 4, "expected four named weapon bonuses, found " + named.Length);
                foreach (HeldBonus bonus in named)
                    foreach (object w in CraftedStat(bonus, from, to)) yield return w;
                foreach (object w in CraftedMoonlitDamage(named.Single(value => value.OneHanded), from, to)) yield return w;
                foreach (object w in CraftedCleave(from, to)) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private int StatWith(UnitEntityData unit, UnitEntityData target, HeldBonus bonus, BlueprintItemWeapon weapon)
        {
            Wield(unit, new HeldBonus { Weapon = weapon, OneHanded = bonus.OneHanded });
            return bonus.Read(unit, target);
        }

        /// <summary>How the copies under test are made, and what their rows are called. Without it: one ordinary upgrade.</summary>
        private Func<BlueprintItemWeapon, BlueprintItemWeapon> copyOf;
        private string copyKind = "";

        private BlueprintItemWeapon CopyOf(BlueprintItemWeapon weapon) => copyOf == null ? CraftedCopy(weapon) : copyOf(weapon);

        /// <summary>The buff-based bonuses are earned by the copy itself: a confirmed critical hit or an opportunity attack.</summary>
        private IEnumerable<object> CraftedStat(HeldBonus bonus, Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record[copyKind + bonus.Key] = row;
            UnitEntityData unit = Heir("Crafted_" + bonus.Key, FighterClass, from, to, out UnitEntityData target);
            yield return Until("the wielder", () => unit.IsInState && target.IsInState, 10);
            unit.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            BlueprintItemWeapon copy = CopyOf(bonus.Weapon);
            row["copy"] = copy.AssetGuid;
            var fact = ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Facts.BlueprintUnitFact>().Single(value => value.name == bonus.Key);
            var buff = fact as BlueprintBuff;
            BlueprintItemWeapon plain = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardLongsword");
            Wield(unit, new HeldBonus { Weapon = copy, OneHanded = bonus.OneHanded });
            if (buff != null)
            {
                ItemEntityWeapon held = unit.Body.PrimaryHand.MaybeWeapon;
                if (bonus.Key.Contains("Boughkeeper"))
                {
                    AttackBonus(unit, target, held, false);
                    row["afterOrdinaryAttack"] = OnUnit(unit, buff) != null;
                    AttackBonus(unit, target, held, true);
                }
                else
                {
                    Attack(unit, target, held, 10, false, null);
                    row["afterOrdinaryAttack"] = OnUnit(unit, buff) != null;
                    ConfirmedCritical(unit, target, held, null);
                }
                Expect(!(bool)row["afterOrdinaryAttack"] && OnUnit(unit, buff) != null, bonus.Key + ": the copy did not earn its bonus");
                // The buff lasts one round and every reading below is made in this same frame.
            }
            else Expect(unit.Descriptor.HasFact(fact), bonus.Key + ": the copy does not grant its feature");
            int withCopy = bonus.Read(unit, target);
            int withPlain = StatWith(unit, target, bonus, plain);
            int withOriginal = StatWith(unit, target, bonus, bonus.Weapon);
            row["plainOriginalCopy"] = new JArray(withPlain, withOriginal, withCopy);
            Expect(withOriginal - withPlain == bonus.Value, bonus.Key + ": the original gives " + (withOriginal - withPlain));
            Expect(withCopy == withOriginal, bonus.Key + ": the copy gives " + (withCopy - withPlain) + ", the original " + (withOriginal - withPlain));
            if (bonus.OneHanded)
            {
                Equip(unit, copy);
                int twoHands = bonus.Read(unit, target);
                row["copyInTwoHands"] = twoHands;
                Expect(twoHands == withPlain, bonus.Key + ": the copy keeps its one-handed bonus in two hands");
            }
            if (buff != null)
            {
                // Still held by the copy when its round is over: the bonus must end by itself.
                int early = StatWith(unit, target, bonus, copy);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(7.0);
                Game.Instance.IsPaused = true;
                int late = bonus.Read(unit, target);
                row["earlyAndAfterSevenSeconds"] = new JArray(early, late);
                Expect(early == withCopy && late == withPlain && OnUnit(unit, buff) == null, bonus.Key + ": the copy's bonus did not end after one round: " + early + ", " + late);
            }
            TakeAway(unit, target);
            yield return null;
        }

        private static int Rolled(UnitEntityData unit, UnitEntityData target)
        {
            RuleAttackRoll roll = Rulebook.Trigger(new RuleAttackRoll(unit, target, unit.Body.PrimaryHand.MaybeWeapon, 0));
            return roll.AttackBonus;
        }

        private IEnumerable<object> CraftedMoonlitDamage(HeldBonus bonus, Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record[copyKind + "moonlitDamage"] = row;
            UnitEntityData unit = Heir("CraftedMoonlit", FighterClass, from, to, out UnitEntityData target);
            yield return Until("the wielder", () => unit.IsInState && target.IsInState, 10);
            BlueprintItemWeapon copy = CopyOf(bonus.Weapon);
            // A copy of another type follows that type's own grip rules; only the katana costs a Fighter 4 in one hand. A
            // shield fills the other hand: a second weapon has its own penalty, and the game adds 4 for the grip to the roll only.
            bool katana = copy.Type == bonus.Weapon.Type;
            Func<BlueprintItemWeapon, bool, JArray> read = (weapon, twoHands) =>
            {
                Equip(unit, weapon);
                if (!twoHands) unit.Body.SecondaryHand.InsertItem(ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Items.Shields.BlueprintItemShield>().Where(value => value.WeaponComponent == null && value.ArmorComponent != null && value.ArmorComponent.Enchantments.Count == 0 && value.ArmorComponent.ProficiencyGroup != Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.TowerShield && value.AssetGuid.Length == 32).OrderBy(value => value.ArmorComponent.ProficiencyGroup == Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.Buckler ? 0 : 1).ThenBy(value => value.name, StringComparer.Ordinal).First().CreateEntity());
                long before = Counter(EasternDiagnostics, "MoonlitDamageApplications");
                RuleCalculateWeaponStats stats = Rulebook.Trigger(new RuleCalculateWeaponStats(unit, unit.Body.PrimaryHand.MaybeWeapon, null));
                return new JArray(stats.DamageDescription.First().Bonus, Counter(EasternDiagnostics, "MoonlitDamageApplications") - before,
                    Rolled(unit, target));
            };
            var attack = new Dictionary<bool, int>();
            foreach (bool twoHands in new[] { true, false })
            {
                JArray original = read(bonus.Weapon, twoHands), upgraded = read(copy, twoHands);
                row[twoHands ? "twoHands" : "oneHand"] = new JObject { ["original: damage bonus, applications, attack bonus"] = original, ["copy"] = upgraded };
                attack[twoHands] = (int)upgraded[2];
                Expect((int)original[1] == (twoHands ? 1 : 0), "Moonlit Crossing itself applied its damage " + original[1] + " times");
                Expect(JToken.DeepEquals(original[0], upgraded[0]) && JToken.DeepEquals(original[1], upgraded[1]) && (!katana || JToken.DeepEquals(original, upgraded)), "Moonlit Crossing copy: damage and attack " + upgraded + ", original " + original);
            }
            // A Fighter has the martial two-handed grip only, so the katana costs exactly 4 in one hand.
            Expect(attack[true] - attack[false] == (katana ? 4 : 0), "the katana copy's one-handed penalty is " + (attack[true] - attack[false]));
            TakeAway(unit, target);
            yield return null;
        }

        /// <summary>Kingmaker's Cleave against four neighbours: an ordinary weapon reaches two, Mountain-Sunder and its copy three.</summary>
        private IEnumerable<object> CraftedCleave(Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record[copyKind + "mightyCleaving"] = row;
            var original = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "KMG_EasternWeapons_MountainSunder");
            var cleave = ResourcesLibrary.GetBlueprints<BlueprintAbility>().Where(value => value.ComponentsArray.OfType<AbilityCustomCleave>().Any())
                .OrderBy(value => value.name.Length).First();
            row["ability"] = cleave.name + " " + cleave.AssetGuid;
            BlueprintItemWeapon plain = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardGreatsword");
            foreach (var test in new[] { new { Name = "ordinary", Weapon = plain, Reach = 2 }, new { Name = "original", Weapon = original, Reach = 3 },
                new { Name = "copy", Weapon = CopyOf(original), Reach = 3 } }.Where(value => copyKind == "" || value.Name == "copy"))
            {
                UnitEntityData unit = Heir("Cleaver_" + test.Name, FighterClass, from, to, out UnitEntityData first);
                Vector3 ahead = (to - from).normalized, side = Vector3.Cross(Vector3.up, ahead);
                // Four separate neighbours on an arc, all inside a greatsword's reach.
                var foes = new List<UnitEntityData> { first };
                while (foes.Count < 4) foes.Add(SpawnHostile(unit, from + ahead * 2f));
                yield return Until("the cleaver's neighbours", () => unit.IsInState && foes.All(foe => foe.IsInState), 10);
                float[] angles = { -25f, 25f, -75f, 75f };
                for (int index = 0; index < foes.Count; index++)
                {
                    foes[index].IsBrainActive = false;
                    foes[index].Position = from + Quaternion.AngleAxis(angles[index], Vector3.up) * ahead * 1.4f;
                    foes[index].Stats.HitPoints.BaseValue = 100000;
                }
                unit.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
                unit.Descriptor.AddFact(cleave);
                Equip(unit, test.Weapon);
                foreach (UnitEntityData foe in foes) Fight(unit, foe);
                foreach (UnitEntityData one in foes.Concat(new[] { unit })) if (!Game.Instance.State.AwakeUnits.Contains(one)) Game.Instance.State.AwakeUnits.Add(one);
                foreach (object w in Frames(2)) yield return w;
                int[] before = foes.Select(foe => foe.Damage).ToArray();
                var made = new JObject();
                row[test.Name] = made;
                made["bodilessEnemiesRemembered"] = Bodiless(unit);
                Expect((int)made["bodilessEnemiesRemembered"] == 0, "the cleaver remembers " + made["bodilessEnemiesRemembered"] + " enemies that were taken away");
                Game.Instance.IsPaused = false;
                // A natural 1 misses at any bonus and ends the chain, so every swing of this one actor rolls a 10.
                observer.EverySwing = new KeyValuePair<UnitEntityData, int>(unit, Seed(10));
                UnitUseAbility command = Use(unit, cleave, first, made);
                yield return Until("the cleave", () => command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded), 20);
                observer.EverySwing = default;
                Game.Instance.IsPaused = true;
                int hurt = foes.Where((foe, index) => foe.Damage > before[index]).Count();
                made["command"] = Used(command);
                made["started"] = command.IsStarted;
                made["reachable"] = foes.Count(foe => Kingmaker.Controllers.Combat.UnitEngagementExtension.IsReach(unit, foe, unit.Body.PrimaryHand));
                Expect((int)made["reachable"] == 4, "only " + made["reachable"] + " of four neighbours were within reach");
                made["hurt"] = hurt;
                Expect(hurt == test.Reach, "Cleave with the " + test.Name + " weapon hurt " + hurt + " of four, expected " + test.Reach);
                foreach (UnitEntityData one in foes.Concat(new[] { unit })) one.CombatState.LeaveCombat();
                TakeAway(foes.Concat(new[] { unit }).ToArray());
                Game.Instance.Player.UpdateIsInCombat();
                yield return null;
                if (!command.IsStarted) break;
            }

            foreach (object w in CraftedForceDamage(CopyOf(original), row, from, to)) yield return w;
        }

        private IEnumerable<object> CraftedForceDamage(BlueprintItemWeapon copy, JObject row, Vector3 from, Vector3 to)
        {
            UnitEntityData unit = Heir("CraftedForce", FighterClass, from, to, out UnitEntityData target);
            yield return Until("the wielder", () => unit.IsInState && target.IsInState, 10);
            unit.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            unit.Descriptor.AddFact(ResourcesLibrary.GetBlueprints<BlueprintFeature>().Single(value => value.name == "PowerAttackFeature"));
            ItemEntityWeapon weapon = Equip(unit, copy);
            var power = unit.Descriptor.ActivatableAbilities.Enumerable.Single(value => value.Blueprint.name.StartsWith("PowerAttack"));
            // The toggle is on by default.
            power.IsOn = false;
            Game.Instance.IsPaused = false;
            yield return Until("Power Attack to end", () => !power.IsRunning, 15);
            long start = Counter(EasternDiagnostics, "MountainSunderApplications");
            Attack(unit, target, weapon, 10, false, null);
            long without = Counter(EasternDiagnostics, "MountainSunderApplications") - start;
            Game.Instance.IsPaused = false;
            power.IsOn = true;
            yield return Until("Power Attack", () => power.IsRunning, 15);
            Attack(unit, target, weapon, 10, false, null);
            Attack(unit, target, weapon, 10, false, null);
            long with = Counter(EasternDiagnostics, "MountainSunderApplications") - start - without;
            Game.Instance.IsPaused = true;
            row["copyForceWithoutAndWithPowerAttack"] = new JArray(without, with);
            Expect(without == 0 && with == 1, "the copy's force damage applied " + without + " and " + with + " times, expected 0 and 1");
            TakeAway(unit, target);
            yield return null;
        }

        // ---- firearms in timed projects ----

        private static object InfusionCarrier() => Product(CarrierType).GetField("Instance", CraftAny).GetValue(null);

        private static object Infusion(ItemEntity item)
        {
            object read = InfusionCarrier().GetType().GetMethod("Read", CraftAny).Invoke(InfusionCarrier(), new object[] { item });
            return Member(read, "Status").ToString() == "Absent" ? null : Member(read, "Record") ?? "invalid: " + Member(read, "Reason");
        }

        private static object Infuse(ItemEntity item, UnitEntityData creator, int level, double ageSeconds)
        {
            object record = Product(RecordType).GetMethod("Create", CraftAny).Invoke(null,
                new object[] { creator.UniqueId, level, 4, 0, 0, (decimal)Math.Floor(Now() - ageSeconds), null });
            InfusionCarrier().GetType().GetMethod("Attach", CraftAny).Invoke(InfusionCarrier(), new[] { item, record, creator });
            return record;
        }

        private static string[] Tokens(ItemEntityWeapon item) => ((JArray)CraftOps.Describe(item)["stateTokens"]).Select(token => (string)token["guid"]).ToArray();

        private static IList Projects(UnitEntityData caster, out object timer)
        {
            timer = CraftMain().GetMethod("GetCraftingTimerComponentForCaster", CraftAny).Invoke(null, new object[] { caster.Descriptor, true });
            return (IList)Member(timer, "CraftingProjects");
        }

        /// <summary>A paid timed upgrade with one point of work left, built by the crafting mod's own project constructor.</summary>
        private static object Queue(UnitEntityData caster, ItemEntityWeapon source, ItemEntityWeapon result, int gold)
        {
            IList projects = Projects(caster, out object timer);
            Type type = projects.GetType().GetGenericArguments()[0];
            ConstructorInfo constructor = type.GetConstructors(CraftAny).Single(value => value.GetParameters().Length > 5);
            object[] arguments = constructor.GetParameters().Select(value => value.HasDefaultValue ? value.DefaultValue : null).ToArray();
            arguments[0] = caster; arguments[1] = 1; arguments[2] = gold; arguments[3] = 1; arguments[4] = result; arguments[5] = "KMGMagicFirearms";
            arguments[Array.FindIndex(constructor.GetParameters(), value => value.Name == "upgradeItem")] = source;
            foreach (string list in new[] { "spellPrerequisites", "featPrerequisites", "crafterPrerequisites" })
            {
                int index = Array.FindIndex(constructor.GetParameters(), value => value.Name == list);
                arguments[index] = Array.CreateInstance(constructor.GetParameters()[index].ParameterType.GetElementType(), 0);
            }
            object project = constructor.Invoke(arguments);
            timer.GetType().GetMethod("AddProject", CraftAny).Invoke(timer, new[] { project });
            ((IDictionary)CraftMain().GetField("ItemUpgradeProjects", CraftAny).GetValue(null))[source] = project;
            return project;
        }

        private static void Work(UnitEntityData caster)
        {
            Projects(caster, out object timer);
            timer.GetType().GetField("LastUpdated", CraftAny).SetValue(timer, Game.Instance.Player.GameTime - TimeSpan.FromDays(3));
            CraftMain().GetMethod("WorkOnProjects", CraftAny).Invoke(null, new object[] { caster.Descriptor, false });
        }

        private IEnumerator<object> CraftedFirearmProjects()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            ModifiableValue arcana = caster.Stats.GetStat(StatType.SkillKnowledgeArcana);
            int skill = arcana.BaseValue;
            arcana.BaseValue = 60;
            var given = new List<ItemEntityWeapon>();
            Func<ItemEntityWeapon> pistol = () => { ItemEntityWeapon item = GiveItem(Firearm("Pistol")); given.Add(item); return item; };
            BlueprintItemWeapon copy = CraftedCopy(Firearm("Pistol"), "Enhancement1");
            Func<ItemEntityWeapon> result = () => { var item = new ItemEntityWeapon(copy); given.Add(item); return item; };
            IList projects = Projects(caster, out object timer);
            Expect(projects.Count == 0, "the fixture already has " + projects.Count + " projects");
            Func<object, string> message = project => (string)Member(project, "LastMessage") ?? "";
            try
            {
                // 1. A loaded, infused pistol beside an identical plain one.
                ItemEntityWeapon paid = pistol(), twin = pistol(), made = result();
                LoadRound(paid);
                object layer = Infuse(paid, caster, 8, 0);
                string[] tokens = Tokens(paid);
                TimeSpan? ends = paid.Enchantments.Single(value => ReferenceEquals(value.Blueprint, Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "Infusion"))).EndTime;
                Queue(caster, paid, made, 100);
                Work(caster);
                var row = new JObject { ["sourceTokens"] = new JArray(tokens), ["resultTokens"] = new JArray(Tokens(made)), ["resultInfusion"] = Infusion(made)?.ToString(),
                    ["sameRecord"] = layer.Equals(Infusion(made)), ["projectsLeft"] = projects.Count, ["resultInBag"] = InBag(made), ["sourceInBag"] = InBag(paid), ["twinInBag"] = InBag(twin) };
                Record["finished"] = row;
                Expect(tokens.Length == 1 && tokens.SequenceEqual(Tokens(made)), "the loaded round did not move to the upgraded pistol");
                Expect(layer.Equals(Infusion(made)), "the paid infusion did not move to the upgraded pistol");
                Expect(made.Enchantments.Any(value => ReferenceEquals(value.Blueprint, Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "Infusion")) && value.EndTime == ends), "the infusion's deadline changed");
                Expect(projects.Count == 0 && InBag(made) && !InBag(paid) && InBag(twin) && Tokens(twin).Length == 0 && Infusion(twin) == null, "the finished upgrade left the wrong items");

                // 1b. The pistol is in the hand when the work starts, and in another weapon set when it ends.
                ItemEntityWeapon carried = pistol(), better = result();
                LoadRound(carried);
                foreach (var set in caster.Body.HandsEquipmentSets.Take(2)) if (set.PrimaryHand.HasItem) set.PrimaryHand.RemoveItem();
                Kingmaker.Items.Slots.ItemSlot first = caster.Body.HandsEquipmentSets[0].PrimaryHand, last = caster.Body.HandsEquipmentSets[1].PrimaryHand;
                first.InsertItem(carried);
                Queue(caster, carried, better, 100);
                first.RemoveItem();
                last.InsertItem(carried);
                Work(caster);
                Record["movedBetweenSets"] = new JObject { ["projectsLeft"] = projects.Count, ["first"] = first.MaybeItem?.Blueprint.AssetGuid, ["last"] = last.MaybeItem?.Blueprint.AssetGuid, ["resultTokens"] = Tokens(better).Length, ["twinInBag"] = InBag(twin) };
                Expect(projects.Count == 0 && !first.HasItem && (ReferenceEquals(last.MaybeItem, better) || InBag(better)) && !InBag(carried) && InBag(twin) && Tokens(better).Length == 1,
                    "a pistol moved to another weapon set did not finish its own project: " + Record["movedBetweenSets"]);
                if (last.HasItem) last.RemoveItem();

                // 2. The original is out of reach while its identical twin is in the bag; then it comes back.
                ItemEntityWeapon away = pistol(), second = result();
                LoadRound(away);
                object waiting = Queue(caster, away, second, 100);
                Game.Instance.Player.Inventory.Remove(away);
                Work(caster);
                TimeSpan clock = (TimeSpan)Member(timer, "LastUpdated");
                row = new JObject { ["message"] = message(waiting), ["kept"] = projects.Contains(waiting), ["sameInput"] = ReferenceEquals(Member(waiting, "UpgradeItem"), away),
                    ["twinInBag"] = InBag(twin), ["resultInBag"] = InBag(second), ["clockBehindSeconds"] = (Game.Instance.Player.GameTime - clock).TotalSeconds };
                Record["missingOriginal"] = row;
                Expect((bool)row["kept"] && (bool)row["sameInput"] && InBag(twin) && !InBag(second), "a look-alike paid for the missing pistol");
                Expect(message(waiting).StartsWith("Waiting for the original"), "no waiting message: " + message(waiting));
                Expect((double)row["clockBehindSeconds"] <= 0, "waiting days are still owed as work");
                Game.Instance.Player.Inventory.Add(away);
                Work(caster);
                row["afterReturn"] = new JObject { ["projectsLeft"] = projects.Count, ["resultTokens"] = Tokens(second).Length, ["twinInBag"] = InBag(twin) };
                Expect(projects.Count == 0 && InBag(second) && !InBag(away) && InBag(twin) && Tokens(second).Length == 1, "the returned pistol did not finish its own project");

                // 3. An unclear loading record holds the project; cancelling it refunds the price.
                ItemEntityWeapon unclear = pistol(), third = result();
                LoadRound(unclear);
                var other = ResourcesLibrary.GetBlueprints<BlueprintWeaponEnchantment>().First(value => value.AssetGuid != Tokens(unclear)[0] &&
                    value.ComponentsArray.Any(part => part != null && part.GetType().Name == "FirearmStateTokenComponent"));
                unclear.AddEnchantment(other, new Kingmaker.UnitLogic.Mechanics.MechanicsContext(caster, caster.Descriptor, other), null);
                object held = Queue(caster, unclear, third, 100);
                Work(caster);
                long money = Game.Instance.Player.Money;
                row = new JObject { ["message"] = message(held), ["kept"] = projects.Contains(held), ["sourceInBag"] = InBag(unclear), ["resultInBag"] = InBag(third) };
                Record["unclearState"] = row;
                Expect((bool)row["kept"] && InBag(unclear) && !InBag(third), "an unclear pistol was replaced or its project was lost");
                CraftMain().GetMethod("CancelCraftingProject", CraftAny).Invoke(null, new[] { held });
                row["refund"] = Game.Instance.Player.Money - money;
                row["projectsLeft"] = projects.Count;
                Expect((long)row["refund"] == 100 && projects.Count == 0, "cancelling refunded " + row["refund"] + " of 100");

                // 4. The final transfer itself fails: another infusion is already on the result.
                ItemEntityWeapon good = pistol(), blocked = result();
                Infuse(good, caster, 8, 0);
                Infuse(blocked, caster, 9, 0);
                object failed = Queue(caster, good, blocked, 100);
                Work(caster);
                row = new JObject { ["message"] = message(failed), ["kept"] = projects.Contains(failed), ["sourceInBag"] = InBag(good), ["resultInBag"] = InBag(blocked),
                    ["indexed"] = ((IDictionary)CraftMain().GetField("ItemUpgradeProjects", CraftAny).GetValue(null)).Contains(good) };
                Record["failedTransfer"] = row;
                Expect((bool)row["kept"] && (bool)row["indexed"] && InBag(good) && !InBag(blocked), "a failed transfer lost the project or the pistol");
                if (projects.Contains(failed)) CraftMain().GetMethod("CancelCraftingProject", CraftAny).Invoke(null, new[] { failed });

                // 5. An expired layer stays behind; the plain round moves.
                ItemEntityWeapon late = pistol();
                LoadRound(late);
                Infuse(late, caster, 8, 40000);
                ItemEntityWeapon plain = CraftNow(late, copy);
                given.Add(plain);
                Record["expired"] = new JObject { ["infusion"] = Infusion(plain)?.ToString(), ["tokens"] = Tokens(plain).Length, ["inBag"] = InBag(plain) };
                Expect(Infusion(plain) == null && Tokens(plain).Length == 1 && InBag(plain), "an expired infusion was carried over, or its round was lost");

                // 6. The guard's own refund for an instant craft, with the price taken as the crafting mod takes it.
                Type guard = Product("KingmakerGunslinger.Bootstrap.BlueprintBootstrap").Assembly.GetType(GuardType);
                if (guard == null) findings.Add("this build has no crafting guard");
                else
                {
                    ItemEntityWeapon kept = pistol(), refused = result();
                    Infuse(kept, caster, 8, 0);
                    Infuse(refused, caster, 9, 0);
                    long purse = Game.Instance.Player.Money;
                    object[] control = { new object[] { caster, null, null, 1, copy, kept }, null };
                    bool shown = (bool)guard.GetMethod("BeforeCraftControl", CraftAny).Invoke(null, control);
                    Game.Instance.Player.SpendMoney(50);
                    CraftMain().GetMethod("CraftItem", CraftAny).Invoke(null, new object[] { refused, kept });
                    long paidPurse = Game.Instance.Player.Money;
                    guard.GetMethod("AfterCraftControl", CraftAny).Invoke(null, new[] { control[1] });
                    Record["instantRefund"] = new JObject { ["shown"] = shown, ["spent"] = purse - paidPurse, ["missingAfter"] = purse - Game.Instance.Player.Money, ["sourceInBag"] = InBag(kept) };
                    Expect(shown && purse - paidPurse == 50 && Game.Instance.Player.Money == purse && InBag(kept) && !InBag(refused), "an instant craft that failed was not refunded");

                    // 7. Types the owner can never craft or upgrade, and an owned Advanced Rifle.
                    MethodInfo refusal = guard.Assembly.GetType("KingmakerGunslinger.CraftMagicItemsCompatibility.CraftMagicItemsReflectionBridge", true).GetMethod("CraftRefusal", CraftAny);
                    var types = new JObject();
                    Record["typeRules"] = types;
                    foreach (string kind in new[] { "Pistol", "AdvancedRifle", "AdvancedRevolver" })
                    {
                        object weapon = Member(ProductStatic(Bootstrap, "ProductionFirearms"), kind);
                        var blueprint = (BlueprintItemWeapon)Member(weapon, "Item");
                        string create = (string)refusal.Invoke(null, new object[] { blueprint, null, null });
                        string upgrade = (string)refusal.Invoke(null, new object[] { blueprint, new ItemEntityWeapon(blueprint), null });
                        types[kind] = new JObject { ["create"] = create ?? "allowed", ["upgrade"] = upgrade ?? "allowed" };
                        Expect((create == null) == (kind == "Pistol") && (upgrade == null) == (kind != "AdvancedRevolver"), kind + " crafting rules are wrong: " + types[kind]);
                    }
                }
            }
            finally
            {
                arcana.BaseValue = skill;
                foreach (object project in projects.Cast<object>().ToArray()) projects.Remove(project);
                foreach (ItemEntityWeapon item in given) if (InBag(item)) Game.Instance.Player.Inventory.Remove(item);
            }
            yield return null;
        }

        // ---- controls ----

        /// <summary>
        /// What an upgraded copy must not do, and what it must keep doing outside its own ability: a sheathed copy and a
        /// look-alike give nothing, two sources give one bonus, forms take it away and give it back, the moved round is the one
        /// that is fired, Fighter training follows the gun, and an owned copy counts as owned for campaign recovery.
        /// </summary>
        private IEnumerator<object> CraftedControls()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            try
            {
                HeldBonus[] named = NamedWeaponBonuses().ToArray();
                RecoveryOwnership(named.Select(value => value.Weapon).ToArray());
                foreach (object w in CraftedShot(from, to)) yield return w;
                foreach (HeldBonus bonus in named)
                    foreach (object w in SheathedAndDoubled(bonus, from, to)) yield return w;
                BlueprintBuff[] forms = ResourcesLibrary.GetBlueprints<BlueprintBuff>().Where(buff => buff.ComponentsArray.OfType<Kingmaker.UnitLogic.Buffs.Polymorph>().Any())
                    .OrderBy(buff => buff.name, StringComparer.Ordinal).ToArray();
                foreach (HeldBonus bonus in named)
                    foreach (object w in ThroughForms(new HeldBonus { Key = bonus.Key + "_copyInForms", Weapon = CraftedCopy(bonus.Weapon), Grant = bonus.Grant, Read = bonus.Read,
                        Value = bonus.Value, OneHanded = bonus.OneHanded }, forms, false, from, to)) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private IEnumerable<object> SheathedAndDoubled(HeldBonus bonus, Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record[bonus.Key + "_controls"] = row;
            UnitEntityData unit = Heir("Control_" + bonus.Key, FighterClass, from, to, out UnitEntityData target);
            yield return Until("the wielder", () => unit.IsInState && target.IsInState, 10);
            BlueprintItemWeapon copy = CraftedCopy(bonus.Weapon);
            BlueprintItemWeapon plain = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardLongsword");
            Equip(unit, plain);
            int bare = bonus.Read(unit, target);

            // The copy waits in the second weapon set. A buff that is still running must not lend its bonus to the longsword.
            var spare = unit.Body.HandsEquipmentSets[1].PrimaryHand;
            spare.InsertItem(new ItemEntityWeapon(copy));
            bool buffed = ResourcesLibrary.GetBlueprints<BlueprintBuff>().Any(value => value.name == bonus.Key);
            if (buffed) bonus.Grant(unit);
            int sheathed = bonus.Read(unit, target);
            row["sheathed"] = new JObject { ["inSecondSet"] = spare.HasItem, ["bonus"] = sheathed - bare };
            Expect(spare.HasItem && sheathed == bare, bonus.Key + ": a sheathed copy gives " + (sheathed - bare));
            spare.RemoveItem();

            // The same type with the same added enchantment, but not made from the named weapon.
            BlueprintItemWeapon ordinary = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().First(value => value.Type == bonus.Weapon.Type && value.AssetGuid.Length == 32 &&
                value.name.IndexOf("Masterwork", StringComparison.OrdinalIgnoreCase) >= 0);
            Wield(unit, new HeldBonus { Weapon = CraftedCopy(ordinary), OneHanded = bonus.OneHanded });
            if (buffed) bonus.Grant(unit);
            int lookAlike = bonus.Read(unit, target);
            row["lookAlike"] = new JObject { ["item"] = ordinary.name, ["bonus"] = lookAlike - bare };
            Expect(lookAlike == bare, bonus.Key + ": an upgraded " + ordinary.name + " gives " + (lookAlike - bare));

            // The original in one hand and its copy in the other, where the weapon allows it.
            Equip(unit, copy);
            if (!copy.IsTwoHanded && unit.Body.SecondaryHand.CanInsertItem(new ItemEntityWeapon(bonus.Weapon)))
            {
                unit.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(bonus.Weapon));
                bonus.Grant(unit);
                int both = bonus.Read(unit, target);
                row["bothHands"] = both - bare;
                Expect(unit.Body.SecondaryHand.HasItem && both - bare == bonus.Value, bonus.Key + ": the original and its copy together give " + (both - bare));
            }
            else row["bothHands"] = "the weapon needs both hands";
            TakeAway(unit, target);
            yield return null;
        }

        /// <summary>A loaded, infused pistol is upgraded and the copy fired by an ordinary attack order without loading it again, beside a pistol that was never upgraded.</summary>
        private IEnumerable<object> CraftedShot(Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record["firedCopy"] = row;
            UnitEntityData shooter = SpawnFriendly("CraftedGunner", from);
            shooter.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(shooter, ClassOf("abca4797366d4df0831a418eee39069a"), null, 5);
            shooter.IsBrainActive = false;
            UnitEntityData mark = SpawnHostile(shooter, Vector3.Lerp(from, to, 0.35f));
            mark.IsBrainActive = false;
            observer.Shooters.Add(shooter);
            yield return Until("the gunner", () => shooter.IsInState && mark.IsInState, 10);
            // The game ends an attack order against a target that is already down.
            mark.Stats.HitPoints.BaseValue = 100000;
            Fight(shooter, mark);
            Func<ItemEntityWeapon> paidPistol = () => { var item = new ItemEntityWeapon(Firearm("Pistol")); LoadRound(item); Infuse(item, shooter, 8, 0); return item; };
            ItemEntityWeapon source = paidPistol();
            Game.Instance.Player.Inventory.Add(source);
            ItemEntityWeapon made = CraftNow(source, CraftedCopy(Firearm("Pistol"), "Enhancement1"));
            Game.Instance.Player.Inventory.Remove(made);
            var shots = new JObject();
            row["shots"] = shots;
            Game.Instance.IsPaused = false;
            foreach (KeyValuePair<string, ItemEntityWeapon> gun in new Dictionary<string, ItemEntityWeapon> { { "copy", made }, { "ordinary", paidPistol() } })
            {
                if (shooter.Body.PrimaryHand.HasItem) shooter.Body.PrimaryHand.RemoveItem();
                shooter.Body.PrimaryHand.InsertItem(gun.Value);
                // Nothing loads or infuses the pistol from here on.
                bool paid = Infusion(gun.Value) != null;
                foreach (object w in FireHeld(shooter, mark, shots, gun.Key, 10)) yield return w;
                JToken shot = shots[gun.Key];
                shot["infusedBefore"] = paid;
                shot["infusedAfter"] = Infusion(gun.Value) != null;
                Expect(paid && !(bool)shot["infusedAfter"] && (int)shot["itemAfter"]["loadedRounds"] == 0 && (long)shot["liveDischargesDelta"] == 1 && (long)shot["deliveriesDelta"] == 1,
                    "the " + gun.Key + " pistol did not spend its round and its infusion exactly once");
            }
            Game.Instance.IsPaused = true;
            foreach (UnitEntityData one in new[] { shooter, mark }) one.CombatState.LeaveCombat();
            observer.Shooters.Remove(shooter);
            TakeAway(shooter, mark);
            Game.Instance.Player.UpdateIsInCombat();

            UnitEntityData unit = Heir("CraftedTrainee", FighterClass, from, to, out UnitEntityData target);
            yield return Until("the trainee", () => unit.IsInState && target.IsInState, 10);
            unit.Descriptor.AddFact((BlueprintFeature)ProductStatic(Bootstrap, "FirearmProficiency"));
            var training = new JObject();
            Record["fighterTraining"] = training;
            BlueprintItemWeapon bow = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardLightCrossbow");
            var weapons = new Dictionary<string, BlueprintItemWeapon> { { "pistol", Firearm("Pistol") }, { "pistolCopy", CraftedCopy(Firearm("Pistol"), "Enhancement1") }, { "crossbowCopy", CraftedCopy(bow, "Enhancement1") } };
            Func<BlueprintItemWeapon, int[]> bonusOf = blueprint =>
            {
                ItemEntityWeapon held = Equip(unit, blueprint);
                return new[] { Rulebook.Trigger(new RuleCalculateAttackBonusWithoutTarget(unit, held, 0)).Result,
                    Rulebook.Trigger(new RuleCalculateWeaponStats(unit, held, null)).DamageDescription.First().Bonus };
            };
            Dictionary<string, int[]> untrained = weapons.ToDictionary(value => value.Key, value => bonusOf(value.Value));
            AddFeat(unit, FirearmTrainingGuid);
            foreach (KeyValuePair<string, BlueprintItemWeapon> value in weapons)
            {
                int[] trained = bonusOf(value.Value);
                int expected = value.Key == "crossbowCopy" ? 0 : 1, attack = trained[0] - untrained[value.Key][0], damage = trained[1] - untrained[value.Key][1];
                training[value.Key] = new JArray(attack, damage);
                Expect(attack == expected && damage == expected, "Fighter firearm training gives " + value.Key + " " + attack + " attack and " + damage + " damage");
            }
            TakeAway(unit, target);
            yield return null;
        }

        /// <summary>The product's own ownership inspection, before and after each place an upgraded copy can be kept.</summary>
        private void RecoveryOwnership(BlueprintItemWeapon[] named)
        {
            var rows = new JObject();
            Record["recovery"] = rows;
            Type registry = Product("KingmakerGunslinger.Acquisition.CampaignWeaponRegistry"), recovery = Product("KingmakerGunslinger.Acquisition.CampaignWeaponRecovery");
            var placements = ((IEnumerable)registry.GetMethod("Read", CraftAny).Invoke(null, null)).Cast<object>().ToArray();
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory, stash = Game.Instance.Player.SharedStash;
            int found = 0;
            foreach (BlueprintItemWeapon weapon in named)
            {
                object placement = placements.SingleOrDefault(value => ReferenceEquals(Member(value, "Item"), weapon));
                if (placement == null) continue;
                found++;
                string key = (string)Member(placement, "Key");
                var row = new JObject();
                rows[key] = row;
                Func<int> owned = () => ((ICollection)Member(recovery.GetMethod("Inspect", CraftAny).Invoke(null, new object[] { key }), "OwnedCopies")).Count;
                Func<string> refusal = () => (string)Member(recovery.GetMethod("Inspect", CraftAny).Invoke(null, new object[] { key }), "Refusal");
                // The saved game of this session may hold copies already, so every place is read as a change.
                int none = owned();
                BlueprintItemWeapon once = CraftedCopy(weapon), twice = CraftedCopy(once);
                row["before"] = none;
                row["upgradedTwice"] = twice.AssetGuid;
                var copies = new Dictionary<string, BlueprintItemWeapon> { { "once", once }, { "twice", twice } };
                if (lookCopies.ContainsKey(weapon)) copies.Add("newLook", lookCopies[weapon]);
                if (nestedCopies.ContainsKey(weapon)) copies.Add("reforged", nestedCopies[weapon]);
                foreach (KeyValuePair<string, BlueprintItemWeapon> made in copies)
                {
                    string name = made.Key;
                    BlueprintItemWeapon copy = made.Value;
                    var item = (ItemEntityWeapon)bag.Add(new ItemEntityWeapon(copy));
                    int inBag = owned() - none;
                    string why = refusal();
                    bag.Transfer(item, stash);
                    int inStash = owned() - none;
                    stash.Remove(item);
                    var slot = main.Body.HandsEquipmentSets.Last().PrimaryHand;
                    int inSet = -1;
                    if (!slot.HasItem)
                    {
                        slot.InsertItem(item);
                        inSet = owned() - none;
                        slot.RemoveItem();
                        if (InBag(item)) bag.Remove(item);
                    }
                    row[name] = new JObject { ["bag"] = inBag, ["stash"] = inStash, ["weaponSet"] = inSet, ["refusal"] = why };
                    Expect(inBag >= 1 && inStash >= 1 && inSet != 0 && why != null && why.StartsWith("Owned"), key + ": an owned copy is not recognized: " + row[name]);
                }
                // The same type from another root is not this weapon.
                BlueprintItemWeapon stranger = CraftedCopy(ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().First(value => value.Type == weapon.Type && value.AssetGuid.Length == 32 && !ReferenceEquals(value, weapon)));
                var other = (ItemEntityWeapon)bag.Add(new ItemEntityWeapon(stranger));
                row["unrelated"] = owned() - none;
                bag.Remove(other);
                row["after"] = owned() - none;
                Expect((int)row["unrelated"] == 0 && (int)row["after"] == 0, key + ": an unrelated copy counts as owned, or a test copy was left behind");
            }
            Record["recoveryWeapons"] = found;
            Expect(found >= 3, "only " + found + " named weapons have a campaign recovery");
        }

        // ---- across a save ----

        private IEnumerator<object> CraftedSaveSetup()
        {
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            ItemEntityWeapon source = GiveItem(Firearm("Pistol"));
            LoadRound(source);
            Infuse(source, caster, 8, 0);
            ItemEntityWeapon made = CraftNow(source, CraftedCopy(source.Blueprint, "Enhancement1"));
            Record["pistol"] = CraftOps.Describe(made);
            Expect(InBag(made) && Tokens(made).Length == 1 && Infusion(made) != null, "the crafted pistol was not ready to be saved");

            // Two identical pistols in the stash; the project belongs to the second, loaded one.
            ItemsCollection stash = Game.Instance.Player.SharedStash;
            stash.Add(new ItemEntityWeapon(Firearm("Pistol")));
            var stored = (ItemEntityWeapon)stash.Add(new ItemEntityWeapon(Firearm("Pistol")));
            LoadRound(stored);
            Queue(caster, stored, new ItemEntityWeapon(CraftedCopy(Firearm("Pistol"), "Enhancement1")), 100);
            Record["stashedPlace"] = stash.ToList().IndexOf(stored);
            foreach (HeldBonus bonus in NamedWeaponBonuses())
            {
                ItemEntityWeapon item = CraftNow(GiveItem(bonus.Weapon), CraftedCopy(bonus.Weapon));
                Expect(InBag(item), bonus.Key + ": the crafted copy is not in the bag");
            }
            yield return null;
        }

        private IEnumerator<object> CraftedSaveCheck()
        {
            Game.Instance.IsPaused = true;
            string pistol = Firearm("Pistol").AssetGuid;
            ItemEntityWeapon made = Game.Instance.Player.Inventory.OfType<ItemEntityWeapon>().Single(item => ReferenceEquals(item.Blueprint, CraftedCopy(Firearm("Pistol"), "Enhancement1")));
            Record["pistol"] = CraftOps.Describe(made);
            Record["infusion"] = Infusion(made)?.ToString();
            Expect(Tokens(made).Length == 1 && Infusion(made) != null && Infusion(made).GetType().Name == "OrdnanceInfusionRecord", "the loaded, infused pistol did not survive the save");
            ItemEntityWeapon repaired = Game.Instance.Player.Inventory.OfType<ItemEntityWeapon>().Single(item => ReferenceEquals(item.Blueprint, CraftedCopy(Firearm("Pistol"), "Frost")));
            Record["repairedPistol"] = CraftOps.Describe(repaired);
            Record["repairedCondition"] = FullState(repaired)["condition"];
            Expect(repaired.Enchantments.Count(value => value.Blueprint.name == "Frost") == 1 && (string)Record["repairedCondition"] != "Broken" && made.Enchantments.Count(value => value.Blueprint.name == "Enhancement1") == 1,
                "an upgraded pistol lost its added quality or its repair in the save");
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection stash = Game.Instance.Player.SharedStash;
            IList projects = Projects(caster, out object timer);
            object project = projects.Cast<object>().Single(value => ((ItemEntity)Member(value, "UpgradeItem")).Blueprint.AssetGuid == pistol);
            var input = (ItemEntityWeapon)Member(project, "UpgradeItem");
            ItemEntityWeapon[] stored = stash.OfType<ItemEntityWeapon>().Where(item => item.Blueprint.AssetGuid == pistol).ToArray();
            var row = new JObject { ["pistolsInStash"] = stored.Length, ["inputIsLive"] = stored.Contains(input), ["inputTokens"] = Tokens(input).Length };
            Record["stashedProject"] = row;
            Expect(stored.Length == 2 && stored.Contains(input) && Tokens(input).Length == 1, "the reloaded project does not point at its own stashed pistol");
            stash.Transfer(input, Game.Instance.Player.Inventory);
            row["sameObjectAfterMove"] = ReferenceEquals(input.Collection, Game.Instance.Player.Inventory);
            ModifiableValue arcana = caster.Stats.GetStat(StatType.SkillKnowledgeArcana);
            int skill = arcana.BaseValue;
            arcana.BaseValue = 60;
            try { Work(caster); }
            finally { arcana.BaseValue = skill; }
            var finished = (ItemEntityWeapon)Member(project, "ResultItem");
            row["projectsLeft"] = projects.Count;
            row["message"] = (string)Member(project, "LastMessage");
            Expect(projects.Count == 0 && InBag(finished) && Tokens(finished).Length == 1 && stash.OfType<ItemEntityWeapon>().Count(item => item.Blueprint.AssetGuid == pistol) == 1,
                "the reloaded project did not finish with its own pistol");
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            try
            {
                foreach (HeldBonus bonus in NamedWeaponBonuses().ToArray())
                {
                    ItemEntityWeapon saved = Game.Instance.Player.Inventory.OfType<ItemEntityWeapon>().FirstOrDefault(item => ReferenceEquals(item.Blueprint, CraftedCopy(bonus.Weapon)));
                    Expect(saved != null, bonus.Key + ": the saved copy is gone or has another blueprint");
                    foreach (object w in CraftedStat(bonus, from, to)) yield return w;
                }
            }
            finally
            {
                Restore(silenced);
            }
        }
    }
}
