using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Enums;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Observations for known issues that need a decision or only a check. Each script records values and judges its own
    /// fixture; it does not say what the right rule is.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        // ---- S07-A ----

        /// <summary>
        /// The game's own Impatience buff on two ordinary bandits, with no summon, swallow or spell anywhere: one save, and
        /// the same wait without a save before it. The buff's owner is the bandit's own ImpatienceTickingFeature, which adds one
        /// more copy at every initiative roll (the buff stacks) and removes the newest one when a save turns the unit off. So
        /// both the rolls and the copies are counted: each save has to cost exactly one copy.
        /// </summary>
        private sealed class InitiativeReader : IGlobalRulebookHandler<RuleInitiativeRoll>
        {
            internal readonly Dictionary<UnitEntityData, int> Rolls = new Dictionary<UnitEntityData, int>();
            public void OnEventAboutToTrigger(RuleInitiativeRoll evt) { }
            public void OnEventDidTrigger(RuleInitiativeRoll evt) { if (Rolls.ContainsKey(evt.Initiator)) Rolls[evt.Initiator]++; }
        }

        private IEnumerator<object> ImpatienceAfterSave()
        {
            Game game = Game.Instance;
            UnitEntityData main = game.Player.MainCharacter.Value;
            var silenced = SilenceOthers();
            BlueprintUnit source = ResourcesLibrary.GetBlueprints<BlueprintUnit>().Single(unit => unit.name == "CR7_BanditFighterRangedLevel8");
            var bandits = new List<UnitEntityData>();
            var initiative = new InitiativeReader();
            foreach (float side in new[] { 3f, 5f })
            {
                UnitEntityData unit = game.EntityCreator.SpawnUnit(source, Near(side, 2f), Quaternion.identity, game.State.LoadedAreaState.MainState);
                spawned.Add(unit);
                bandits.Add(unit);
                initiative.Rolls[unit] = 0;
            }
            EventBus.Subscribe(initiative);
            try
            {
                yield return Until("both bandits in the area", () => bandits.All(unit => unit.IsInState && unit.Descriptor.IsTurnedOn), 20);
                foreach (UnitEntityData unit in bandits) { unit.IsBrainActive = false; unit.Commands.InterruptAll(true); }
                Record["feature"] = bandits.All(unit => unit.Descriptor.Progression.Features.Enumerable.Any(fact => fact.Blueprint.name == "ImpatienceTickingFeature"));
                Record["beforeCombat"] = Impatience(bandits, initiative);
                foreach (UnitEntityData unit in bandits) Fight(main, unit);
                game.Player.UpdateIsInCombat();
                yield return GameSeconds(0.5);
                Record["inCombat"] = Impatience(bandits, initiative);
                // Every fighter leaves together, as at the end of a fight; the game refuses a save in combat.
                yield return Until("the fight to be over", () =>
                {
                    foreach (UnitEntityData unit in game.State.Units.Where(unit => unit.CombatState.IsInCombat).ToArray()) unit.CombatState.LeaveCombat();
                    game.Player.UpdateIsInCombat();
                    return !game.Player.IsInCombat && game.SaveManager.IsSaveAllowed();
                }, 20);
                Record["afterCombat"] = Impatience(bandits, initiative);
                // The bandits still see the party, so the fight would start again by itself and the game would refuse the save.
                double calm = Now() + 4d;
                yield return Until("four quiet seconds", () =>
                {
                    foreach (UnitEntityData unit in game.State.Units.Where(unit => unit.CombatState.IsInCombat).ToArray()) unit.CombatState.LeaveCombat();
                    game.Player.UpdateIsInCombat();
                    return Now() >= calm && !game.Player.IsInCombat && game.SaveManager.IsSaveAllowed();
                }, 40);
                Record["afterWaitWithoutSave"] = Impatience(bandits, initiative);
                game.IsPaused = true;
                TimeSpan clock = game.TimeController.GameTime;
                bool saved = false;
                Buff[] newest = bandits.Select(unit => ImpatienceCopies(unit).LastOrDefault()).ToArray();
                game.SaveGame(game.SaveManager.CreateNewSave("kis07a"), () => saved = true);
                float deadline = Time.realtimeSinceStartup + 90f;
                while (!(saved && !game.SaveManager.CommitInProgress && !LoadingProcess.Instance.IsLoadingInProcess) && Time.realtimeSinceStartup < deadline) yield return null;
                Record["saveCompleted"] = saved;
                Record["clockUnchanged"] = game.TimeController.GameTime == clock;
                Record["afterSave"] = Impatience(bandits, initiative);
                Record["newestCopyGone"] = bandits.Select((unit, index) => newest[index] != null && !ImpatienceCopies(unit).Contains(newest[index])).All(gone => gone);
                // A second save in the same pause: the feature still points at the copy it has already removed.
                bool again = false;
                game.SaveGame(game.SaveManager.CreateNewSave("kis07a2"), () => again = true);
                deadline = Time.realtimeSinceStartup + 90f;
                while (!(again && !game.SaveManager.CommitInProgress && !LoadingProcess.Instance.IsLoadingInProcess) && Time.realtimeSinceStartup < deadline) yield return null;
                Record["afterSecondSave"] = Impatience(bandits, initiative);
                yield return GameSeconds(1);
                foreach (UnitEntityData unit in bandits) Fight(main, unit);
                yield return GameSeconds(0.5);
                Record["nextFight"] = Impatience(bandits, initiative);
                Expect(saved && again, "a save did not finish");
                Expect((bool)Record["feature"], "the bandits do not carry the game's Impatience feature");
                Func<string, string, int[]> read = (when, what) => ((JArray)Record[when]).Select(row => (int)row[what]).ToArray();
                int[] before = read("afterWaitWithoutSave", "copies");
                Expect(read("beforeCombat", "copies").All(count => count == 0), "a bandit had the buff before the fight");
                Expect(before.All(count => count > 0) && before.SequenceEqual(read("afterWaitWithoutSave", "initiativeRolls")), "the bandits do not have one copy for each initiative roll");
                Expect(read("afterSave", "copies").SequenceEqual(before.Select(count => count - 1)) &&
                    read("afterSave", "initiativeRolls").SequenceEqual(read("afterWaitWithoutSave", "initiativeRolls")), "the save did not cost each bandit exactly one copy");
                Expect((bool)Record["newestCopyGone"], "the copy that is gone is not the newest one");
            }
            finally
            {
                EventBus.Unsubscribe(initiative);
                foreach (UnitEntityData unit in bandits.Concat(new[] { main })) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                Restore(silenced);
            }
        }

        private static Buff[] ImpatienceCopies(UnitEntityData unit)
        {
            return unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(value => value.Blueprint.name == "ImpatienceTickingBuff").ToArray();
        }

        private static JArray Impatience(IEnumerable<UnitEntityData> units, InitiativeReader initiative)
        {
            return new JArray(units.Select(unit =>
            {
                Buff[] copies = ImpatienceCopies(unit);
                return new JObject
                {
                    ["unit"] = unit.UniqueId, ["copies"] = copies.Length, ["initiativeRolls"] = initiative.Rolls[unit],
                    ["allOwn"] = copies.All(buff => ReferenceEquals(buff.Context?.MaybeCaster, unit)), ["hiddenInUi"] = copies.Length == 0 ? null : (JToken)copies[0].Blueprint.IsHiddenInUI,
                    ["stacking"] = copies.Length == 0 ? null : copies[0].Blueprint.Stacking.ToString(), ["inCombat"] = unit.CombatState.IsInCombat
                };
            }));
        }

        // ---- S07-D ----

        private sealed class BreathReader : IGlobalRulebookHandler<RuleSavingThrow>, IGlobalRulebookHandler<RuleDealDamage>
        {
            internal Dictionary<UnitEntityData, JObject> Rows = new Dictionary<UnitEntityData, JObject>();
            public void OnEventAboutToTrigger(RuleSavingThrow evt) { }
            public void OnEventAboutToTrigger(RuleDealDamage evt) { }
            private static void Add(JObject row, string key, int value) { row[key] = ((int?)row[key] ?? 0) + value; }

            public void OnEventDidTrigger(RuleSavingThrow evt)
            {
                JObject row;
                if (Rows.TryGetValue(evt.Initiator, out row)) { Add(row, "saves:" + evt.Type, 1); row["dc"] = evt.DifficultyClass; row["savePassed"] = evt.IsPassed; }
            }

            public void OnEventDidTrigger(RuleDealDamage evt)
            {
                JObject row;
                if (Rows.TryGetValue(evt.Target, out row)) { Add(row, "damageEvents", 1); Add(row, "damage", evt.Damage); }
            }
        }

        /// <summary>Every summoned mephit breath over an enemy, an ally of the breather and an ally outside the cone.</summary>
        private IEnumerator<object> MephitBreathSaves()
        {
            var rows = new JObject();
            Record["breaths"] = rows;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 ahead = (to - from).normalized;
            // The cone asks the game's sight lines, not its projectile path: take a direction where nothing stands between.
            for (int turn = 0; turn < 8; turn++)
            {
                Vector3 way = Quaternion.Euler(0f, 45f * turn, 0f) * (to - from).normalized, eye = Vector3.up * 1.6f;
                Vector3 across = Vector3.Cross(way, Vector3.up).normalized;
                if (new[] { way * 3.5f, way * 2.2f + across * 0.5f, way * 2.2f - across * 0.7f }.Any(at =>
                    Kingmaker.Visual.FogOfWar.LineOfSightGeometry.Instance.HasObstacle(from + eye, from + at + eye))) continue;
                ahead = way;
                Record["turnedFromTheLane"] = 45 * turn;
                break;
            }
            Vector3 side = Vector3.Cross(ahead, Vector3.up).normalized;
            var silenced = SilenceOthers();
            UnitEntityData breather = SpawnFriendly("MephitBreather", from);
            UnitEntityData enemy = SpawnHostile(breather, from + ahead * 2.2f + side * 0.5f);
            UnitEntityData ally = SpawnFriendly("MephitAlly", from + ahead * 2.2f - side * 0.7f);
            UnitEntityData outside = SpawnFriendly("MephitOutside", from - ahead * 2.5f);
            var units = new Dictionary<string, UnitEntityData> { ["enemy"] = enemy, ["allyInCone"] = ally, ["allyOutside"] = outside, ["breather"] = breather };
            foreach (UnitEntityData unit in units.Values) unit.IsBrainActive = false;
            foreach (UnitEntityData unit in new[] { enemy, ally, outside }) unit.Descriptor.State.AddCondition(UnitCondition.CantMove);
            var reader = new BreathReader();
            IDisposable watching = EventBus.Subscribe(reader);
            try
            {
                yield return GameSeconds(0.4);
                // A breath of 1d4 that is halved by a save can leave nothing. Each is repeated until the enemy took some damage.
                const int most = 8;
                foreach (BlueprintAbility breath in Blueprints<BlueprintAbility>("breaths"))
                for (int attempt = 1; attempt <= most; attempt++)
                {
                    var row = new JObject();
                    rows[breath.name + " " + attempt] = row;
                    if (!breather.Descriptor.HasFact(breath)) breather.Descriptor.AddFact(breath);
                    foreach (UnitEntityData unit in units.Values)
                    {
                        unit.Descriptor.Damage = 0;
                        foreach (Buff buff in unit.Descriptor.Buffs.RawFacts.OfType<Buff>().ToArray()) buff.Remove();
                    }
                    var before = units.ToDictionary(pair => pair.Key, pair => pair.Value.Descriptor.Buffs.RawFacts.Count);
                    reader.Rows = units.ToDictionary(pair => pair.Value, pair => new JObject());
                    var cone = breath.GetComponent<Kingmaker.UnitLogic.Abilities.Components.AbilityDeliverProjectile>();
                    Vector3 way = (enemy.Position - breather.Position).normalized, launch = breather.EyePosition + way * breather.Corpulence;
                    foreach (string name in new[] { "enemy", "allyInCone", "allyOutside" })
                    {
                        UnitEntityData unit = units[name];
                        row["placing:" + name] = new JObject
                        {
                            ["distance"] = Math.Round(breather.DistanceTo(unit), 2), ["enemyOfBreather"] = unit.IsEnemy(breather), ["inArea"] = unit.IsInState,
                            ["sightBlocked"] = Kingmaker.Visual.FogOfWar.LineOfSightGeometry.Instance.HasObstacle(launch, unit.EyePosition),
                            ["insideTheCone"] = cone == null ? null : (JToken)cone.WouldTargetPointCone(launch, unit.EyePosition, unit.View.Corpulence, way.To2D(), 15.Feet().Meters)
                        };
                    }
                    row["breatherCanAct"] = breather.Descriptor.State.CanAct;
                    UnitUseAbility command = Use(breather, breath, enemy, row);
                    yield return Finished(command);
                    yield return GameSeconds(1);
                    row.Merge(Used(command));
                    foreach (KeyValuePair<string, UnitEntityData> pair in units)
                    {
                        JObject seen = reader.Rows[pair.Value];
                        seen["newBuffs"] = new JArray(pair.Value.Descriptor.Buffs.RawFacts.OfType<Buff>().Skip(before[pair.Key]).Select(buff => (object)buff.Blueprint.name).ToArray());
                        row[pair.Key] = seen;
                    }
                    Expect((int?)row["enemy"]["saves:Reflex"] == 1, breath.name + ": the enemy in the cone did not roll one Reflex save");
                    Expect(row["allyOutside"]["saves:Reflex"] == null, breath.name + ": the ally outside the cone rolled a save");
                    foreach (string friend in new[] { "allyInCone", "allyOutside", "breather" })
                        Expect(row[friend]["damageEvents"] == null && !row[friend]["newBuffs"].Any(), breath.name + ": " + friend + " was harmed");
                    breather.Descriptor.RemoveFact(breath);
                    if ((int?)row["enemy"]["damage"] > 0) break;
                    Expect(attempt < most, breath.name + ": the enemy took no damage in " + most + " breaths");
                }
            }
            finally
            {
                watching.Dispose();
                Restore(silenced);
            }
        }

        // ---- S05-A ----

        /// <summary>The names the game shows for a learned feat with a chosen weapon: two firearms and one ordinary weapon.</summary>
        private IEnumerator<object> FirearmFeatNames()
        {
            UnitEntityData unit = SpawnFriendly("FeatNames", Near(3f, 3f));
            yield return GameSeconds(0.2);
            var rows = new JArray();
            Record["names"] = rows;
            string[] wanted = { "WeaponFocus", "WeaponFocusGreater", "WeaponSpecialization", "WeaponSpecializationGreater", "PointBlankMaster", "ImprovedCritical", "WeaponMasteryParametrized" };
            foreach (BlueprintParametrizedFeature feat in ResourcesLibrary.GetBlueprints<BlueprintParametrizedFeature>().Where(value => wanted.Contains(value.name)).OrderBy(value => value.name, StringComparer.Ordinal))
            {
                var choices = new List<KeyValuePair<string, FeatureParam>> { new KeyValuePair<string, FeatureParam>("Longbow", new FeatureParam(WeaponCategory.Longbow)) };
                foreach (BlueprintFeature firearm in Blueprints<BlueprintFeature>("choices")) choices.Add(new KeyValuePair<string, FeatureParam>(firearm.name, new FeatureParam(firearm)));
                foreach (KeyValuePair<string, FeatureParam> choice in choices)
                {
                    var fact = (Feature)unit.Descriptor.Progression.Features.AddFeature(feat, null);
                    fact.Param = choice.Value;
                    IFeatureSelectionItem item = feat.Items == null ? null : feat.Items.FirstOrDefault(value => value.Param != null && value.Param == choice.Value);
                    rows.Add(new JObject
                    {
                        ["feat"] = feat.name, ["choice"] = choice.Key, ["characterSheet"] = fact.Name,
                        ["selectionList"] = item == null ? null : ((Kingmaker.UI.IUIDataProvider)item).Name, ["feature"] = feat.Name
                    });
                    unit.Descriptor.Progression.Features.RemoveFact(fact);
                }
            }
            Expect(rows.Count > 0, "no feat with a chosen weapon was found");
        }

        // ---- S05-C ----

        /// <summary>
        /// What the action bar counts and allows for deeds that need grit, at 0, 1 and full grit, and what using them
        /// costs. A level-20 Musket Master holds every deed; Steady Aim is repeated with its True Grit choice.
        /// </summary>
        private IEnumerator<object> GritCounters()
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var silenced = SilenceOthers();
            UnitEntityData actor = Gunslinger("GritCounters", from, 20, 20, Blueprint<BlueprintArchetype>("archetype"));
            UnitEntityData target = SpawnHostile(actor, from + (to - from).normalized * 6f);
            actor.IsBrainActive = target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            var rows = new JArray();
            Record["deeds"] = rows;
            Record["maximumGrit"] = Grit(actor);
            try
            {
                foreach (string deed in new[] { "steadyAim", "steadyAimTrueGrit", "quickClear", "utilityShot", "startlingShot", "lightningReload", "deadeye" })
                {
                    BlueprintAbility ability = Blueprint<BlueprintAbility>(deed == "steadyAimTrueGrit" ? "steadyAim" : deed);
                    BlueprintFeature trueGrit = deed == "steadyAimTrueGrit" ? Blueprint<BlueprintFeature>("trueGritSteadyAim") : null;
                    if (trueGrit != null) actor.Descriptor.AddFact(trueGrit);
                    bool added = actor.Descriptor.Abilities.GetAbility(ability) == null;
                    if (added) actor.Descriptor.AddFact(ability);
                    foreach (int amount in new[] { 0, 1, 5 })
                    {
                        var row = new JObject { ["deed"] = deed, ["gritSet"] = amount, ["fixtureGrantedTheDeed"] = added };
                        rows.Add(row);
                        actor.Commands.InterruptAll(true);
                        foreach (Buff buff in actor.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(value => value.Blueprint.name.IndexOf("SteadyAim", StringComparison.Ordinal) >= 0 ||
                            value.Blueprint.name.IndexOf("Deadeye", StringComparison.Ordinal) >= 0).ToArray()) buff.Remove();
                        ItemEntityWeapon weapon = Equip(actor, Firearm("Musket"));
                        // Each deed's own ordinary situation: a Broken gun to clear, an empty one to reload, otherwise loaded.
                        SetRounds(weapon, deed != "lightningReload");
                        if (deed == "quickClear") BreakFirearm(weapon);
                        Fight(actor, target);
                        actor.Descriptor.Resources.Restore(grit, 100);
                        int full = Grit(actor);
                        if (full > amount) actor.Descriptor.Resources.Spend(grit, full - amount);
                        yield return GameSeconds(0.3);
                        var data = new AbilityData(actor.Descriptor.Abilities.GetAbility(ability));
                        row["gritBefore"] = Grit(actor);
                        row["counterShown"] = data.GetAvailableForCastCount();
                        row["available"] = data.IsAvailable;
                        row["availableForCast"] = data.IsAvailableForCast;
                        row["reason"] = data.IsAvailableForCast ? null : data.GetUnavailableReason();
                        var command = new UnitUseAbility(data, new TargetWrapper(ability.CanTargetSelf && !ability.CanTargetEnemies ? actor : target));
                        command.IgnoreCooldown(null);
                        actor.Commands.Run(command);
                        yield return Finished(command);
                        yield return GameSeconds(0.3);
                        row.Merge(Used(command));
                        row["gritAfter"] = Grit(actor);
                        row["weaponAfter"] = FullState(weapon);
                        row["armedBuffs"] = new JArray(actor.Descriptor.Buffs.RawFacts.OfType<Buff>().Select(value => value.Blueprint.name).Where(name =>
                            name.IndexOf("SteadyAim", StringComparison.Ordinal) >= 0 || name.IndexOf("Deadeye", StringComparison.Ordinal) >= 0).Cast<object>().ToArray());
                        Expect((int)row["gritBefore"] == amount, deed + ": the fixture did not reach " + amount + " grit");
                    }
                    if (added) actor.Descriptor.RemoveFact(ability);
                    if (trueGrit != null) actor.Descriptor.RemoveFact(trueGrit);
                }
            }
            finally
            {
                actor.CombatState.LeaveCombat();
                target.CombatState.LeaveCombat();
                Restore(silenced);
            }
        }

        // ---- S08-E ----

        private static void WriteCondition(ItemEntityWeapon weapon, string condition)
        {
            Type stateType = Product("KingmakerGunslinger.Firearms.FirearmState");
            object lead = ProductStatic("KingmakerGunslinger.Firearms.FirearmStateTokenCatalog", "DiagnosticLeadBall");
            object schema = stateType.GetField("CurrentSchemaVersion", Any).GetValue(null);
            object state = stateType.GetConstructors(Any).Single(constructor => constructor.GetParameters().Length == 4)
                .Invoke(new[] { schema, condition == "Wrecked" ? 0 : 1, condition == "Wrecked" ? null : lead, Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), condition) });
            object service = ProductStatic("KingmakerGunslinger.Firearms.FirearmRuntimeState", "Service");
            service.GetType().GetMethods(Any).Single(method => method.Name == "Set" && method.GetParameters().Length == 2).Invoke(service, new[] { (object)weapon, state });
        }

        private static void BreakFirearm(ItemEntityWeapon weapon) => WriteCondition(weapon, "Broken");

        /// <summary>Attack, damage, misfire range and legality of every firearm family, sound, Broken, repaired and Wrecked.</summary>
        private IEnumerator<object> BrokenFirearmFamilies()
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var silenced = SilenceOthers();
            UnitEntityData actor = Gunslinger("BrokenFamilies", from, 5, 14);
            UnitEntityData target = SpawnHostile(actor, from + (to - from).normalized * 2.5f);
            actor.IsBrainActive = target.IsBrainActive = false;
            var rows = new JObject();
            Record["families"] = rows;
            var families = new List<KeyValuePair<string, BlueprintItemWeapon>>();
            foreach (string kind in new[] { "Pistol", "Musket", "Blunderbuss", "Revolver", "Rifle" })
            {
                try { families.Add(new KeyValuePair<string, BlueprintItemWeapon>(kind, Firearm(kind))); }
                catch (MissingMemberException) { rows[kind] = "not in the production catalog"; }
            }
            try
            {
                Fight(actor, target);
                yield return GameSeconds(0.3);
                foreach (KeyValuePair<string, BlueprintItemWeapon> family in families)
                {
                    var row = new JObject();
                    rows[family.Key] = row;
                    if (family.Value == null) { row["missing"] = true; continue; }
                    ItemEntityWeapon weapon = Equip(actor, family.Value);
                    foreach (string stage in new[] { "Normal", "Broken", "Normal again", "Wrecked" })
                    {
                        WriteCondition(weapon, stage.Split(' ')[0]);
                        yield return GameSeconds(0.1);
                        var bonus = Rulebook.Trigger(new RuleCalculateAttackBonus(actor, target, weapon, 0));
                        var stats = Rulebook.Trigger(new RuleCalculateWeaponStats(actor, weapon, null));
                        var attack = new UnitAttack(target);
                        attack.Init(actor);
                        row[stage] = new JObject
                        {
                            ["state"] = FullState(weapon), ["attackBonus"] = bonus.Result,
                            ["damage"] = new JArray(stats.DamageDescription.Select(value => (object)(value.Dice + "+" + value.Bonus)).ToArray()),
                            ["attackCanStart"] = attack.CanStart, ["autoReload"] = actor.AutoUseAbility?.Blueprint?.name
                        };
                    }
                    Expect(JToken.DeepEquals(row["Normal"]["attackBonus"], row["Normal again"]["attackBonus"]) && JToken.DeepEquals(row["Normal"]["damage"], row["Normal again"]["damage"]),
                        family.Key + ": the repaired gun differs from the sound one");
                }
            }
            finally
            {
                actor.CombatState.LeaveCombat();
                target.CombatState.LeaveCombat();
                Restore(silenced);
            }
        }
    }
}
