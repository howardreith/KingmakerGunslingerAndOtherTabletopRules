using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI.Log;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// GS08, Signature Deed: who can take it and for which deed, one grit off each deed's price once per round, what ends the round,
    /// and the used state through saves. Prices are read from the grit pool after the game's own commands and rules, never from a quote.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string SignatureFeat = "4b6132e2f8be4316a69e86bc906d26fc";
        private const string SignatureUsedState = "d5fdeb0f85b44dc79b79af28451a364f";

        private static BlueprintFeatureSelection SignatureSelection() => ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(SignatureFeat);

        private static BlueprintBuff SignatureUsed() => ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(SignatureUsedState);

        private static BlueprintFeature SignatureChoice(string key) => SignatureSelection().AllFeatures.Single(value => value.name == "KMG_SignatureDeed_" + key);

        private static string SignatureKey(BlueprintFeature feature) => feature.name.Substring("KMG_SignatureDeed_".Length);

        private static object Slinger(string member) => Member(ProductStatic(Bootstrap, "GunslingerClass"), member);

        private static JArray SignaturesOf(UnitDescriptor unit) => new JArray(SignatureSelection().AllFeatures.Where(unit.HasFact).Select(SignatureKey).ToArray());

        // ---- who can take it ----

        /// <summary>One level-up visit, looked at and then cancelled unless the script takes it itself.</summary>
        private static void SignatureVisit(UnitEntityData unit, BlueprintCharacterClass characterClass, Action<LevelUpController> look)
        {
            LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null, LevelUpState.CharBuildMode.LevelUp);
            try
            {
                if (!controller.SelectClass(characterClass, false)) throw new InvalidOperationException("the level-up refused " + characterClass.name);
                controller.ApplyClassMechanics();
                look(controller);
            }
            finally { controller.Cancel(); }
        }

        private static FeatureSelectionState FeatRow(LevelUpController controller, string selection) => controller.State.Selections
            .FirstOrDefault(state => (state.Selection as BlueprintScriptableObject)?.AssetGuid == selection);

        private static IFeatureSelectionItem FeatItem(LevelUpController controller, FeatureSelectionState state, BlueprintFeature feature) => state?.Selection
            .ExtractSelectionItems(controller.Unit, controller.Preview).FirstOrDefault(item => ReferenceEquals(item.Feature, feature));

        private static string FeatOffer(LevelUpController controller, string selection, BlueprintFeature feature)
        {
            FeatureSelectionState state = FeatRow(controller, selection);
            if (state == null) return "no such pick";
            IFeatureSelectionItem item = FeatItem(controller, state, feature);
            return item == null ? "not listed" : state.Selection.CanSelect(controller.Preview, controller.State, state, item) ? "offered" : "refused";
        }

        private static bool TakeFeat(LevelUpController controller, string selection, BlueprintFeature feature)
        {
            FeatureSelectionState state = FeatRow(controller, selection);
            IFeatureSelectionItem item = FeatItem(controller, state, feature);
            return item != null && state.Selection.CanSelect(controller.Preview, controller.State, state, item) && controller.SelectFeature(state, item);
        }

        private static string[] OpenDeeds(LevelUpController controller)
        {
            FeatureSelectionState state = FeatRow(controller, SignatureFeat);
            return state == null ? new string[0] : SignatureSelection().AllFeatures.Where(choice => FeatOffer(controller, SignatureFeat, choice) == "offered").Select(SignatureKey).ToArray();
        }

        private IEnumerator<object> SignatureChoices()
        {
            Game.Instance.IsPaused = true;
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class"), fighter = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass);
            BlueprintFeatureSelection feat = SignatureSelection();
            var rows = new JObject();
            Record["cases"] = rows;

            // Every entry has a name, a text and a picture of its own.
            JObject entries = Row2(rows, "entries");
            foreach (BlueprintFeature entry in new BlueprintFeature[] { feat }.Concat(feat.AllFeatures))
                entries[entry.name] = new JObject { ["name"] = entry.Name, ["text"] = entry.Description, ["icon"] = entry.Icon == null ? null : entry.Icon.name };
            BlueprintBuff used = SignatureUsed();
            entries[used.name] = new JObject { ["name"] = used.Name, ["text"] = used.Description, ["icon"] = used.Icon == null ? null : used.Icon.name };
            Expect(feat.AllFeatures.Length == 14 && entries.Properties().All(entry => !string.IsNullOrEmpty((string)entry.Value["name"]) && !string.IsNullOrEmpty((string)entry.Value["text"]) && entry.Value["icon"].Type != JTokenType.Null),
                "an entry of Signature Deed has no name, text or icon");

            // Who is offered the feat: 11 gunslinger levels are needed, not 11 character levels, and grit.
            foreach (var one in new[] {
                new { Name = "gunslinger 9", First = (BlueprintCharacterClass)null, Before = 8, Next = slinger, Want = "refused" },
                new { Name = "fighter 1, gunslinger 10", First = fighter, Before = 9, Next = slinger, Want = "refused" },
                new { Name = "fighter 11", First = (BlueprintCharacterClass)null, Before = 10, Next = fighter, Want = "refused" },
                new { Name = "gunslinger 11", First = (BlueprintCharacterClass)null, Before = 10, Next = slinger, Want = "offered" } })
            {
                JObject row = Row2(rows, one.Name);
                UnitEntityData unit = SpawnFriendly("SignatureWho", Near(3f, 3f));
                unit.Descriptor.Stats.Dexterity.BaseValue = 18;
                if (one.First != null)
                {
                    LevelWith(unit, one.First, 1, new Pick[0], Row2(row, "first class"));
                    for (int level = 1; level <= one.Before; level++) LevelWith(unit, one.Next, level, new Pick[0], new JObject(), true);
                }
                else Level(unit, one.Next, null, one.Before);
                SignatureVisit(unit, one.Next, controller =>
                {
                    row["characterLevel"] = controller.Preview.Progression.CharacterLevel;
                    row["classLevel"] = controller.Preview.Progression.GetClassLevel(one.Next);
                    row["feat"] = FeatOffer(controller, BasicFeatSelection, feat);
                });
                Expect((string)row["feat"] == one.Want, one.Name + ": the feat is " + row["feat"]);
                yield return null;
            }

            // Which deeds each kind of gunslinger can choose, at the first feat and after every deed is learned.
            const string common = "GunslingersDodge,QuickClear,PistolWhip,DeadShot,Targeting,ExpertLoading";
            foreach (var one in new[] {
                new { Archetype = (string)null, At11 = "Deadeye," + common.Replace("ExpertLoading", "BleedingWound,ExpertLoading") },
                new { Archetype = "MusketMaster", At11 = "Deadeye,QuickClear,PistolWhip,DeadShot,Targeting,BleedingWound,ExpertLoading" },
                new { Archetype = "Pistolero", At11 = "Deadeye," + common + ",TwinShotKnockdown" },
                new { Archetype = "MysteriousStranger", At11 = "Deadeye,GunslingersDodge,PistolWhip,DeadShot,Targeting,ExpertLoading,FocusedAim" } })
            {
                string title = one.Archetype ?? "Gunslinger";
                JObject row = Row2(rows, "deeds of " + title);
                UnitEntityData unit = SpawnFriendly("SignatureDeeds", Near(3f, 3f));
                Level(unit, slinger, one.Archetype == null ? null : SlingerArchetype(one.Archetype), 10);
                string late = null;
                SignatureVisit(unit, slinger, controller =>
                {
                    TakeFeat(controller, BasicFeatSelection, feat);
                    row["at 11"] = string.Join(",", OpenDeeds(controller));
                });
                UnitEntityData master = SpawnFriendly("SignatureMaster", Near(3f, 3f));
                Level(master, slinger, one.Archetype == null ? null : SlingerArchetype(one.Archetype), 18);
                SignatureVisit(master, slinger, controller =>
                {
                    TakeFeat(controller, BasicFeatSelection, feat);
                    late = string.Join(",", OpenDeeds(controller));
                });
                row["at 19"] = late;
                string[] added = { "MenacingShot", "CheatDeath", "DeathsShot", "StunningShot" };
                string[] expected = SignatureSelection().AllFeatures.Select(SignatureKey).Where(key => one.At11.Split(',').Contains(key) || added.Contains(key)).ToArray();
                Expect((string)row["at 11"] == string.Join(",", expected.Except(added).ToArray()), title + " 11 can choose " + row["at 11"]);
                Expect(late == string.Join(",", expected), title + " 19 can choose " + late);
                yield return null;
            }

            // Two feats in one visit, going back, changing the deed, cancelling, then taking it for good: never more than one deed.
            {
                JObject row = Row2(rows, "two feats in one visit");
                UnitEntityData unit = SpawnFriendly("SignatureTwice", Near(3f, 3f));
                unit.Descriptor.Stats.Dexterity.BaseValue = 18;
                LevelWith(unit, fighter, 1, new Pick[0], new JObject());
                Level2(unit, slinger, 11);
                row["before"] = SignaturesOf(unit.Descriptor);
                SignatureVisit(unit, slinger, controller =>
                {
                    row["basic"] = FeatOffer(controller, BasicFeatSelection, feat);
                    row["bonus"] = FeatOffer(controller, CombatFeatSelection, feat);
                    row["taken"] = TakeFeat(controller, BasicFeatSelection, feat);
                    row["bonus before the deed"] = FeatOffer(controller, CombatFeatSelection, feat);
                    row["deed"] = TakeFeat(controller, SignatureFeat, SignatureChoice("Deadeye"));
                    row["bonus after the deed"] = FeatOffer(controller, CombatFeatSelection, feat);
                    row["preview"] = SignaturesOf(controller.Preview);
                    // Back to the deed, and another one.
                    controller.UnselectFeature(FeatRow(controller, SignatureFeat));
                    row["preview after going back"] = SignaturesOf(controller.Preview);
                    row["other deed"] = TakeFeat(controller, SignatureFeat, SignatureChoice("QuickClear"));
                    row["preview of the other"] = SignaturesOf(controller.Preview);
                    // Back to the feat itself: its deed goes with it, and the bonus feat may have it instead.
                    controller.UnselectFeature(FeatRow(controller, BasicFeatSelection));
                    row["preview without the feat"] = SignaturesOf(controller.Preview);
                    row["deed pick left"] = FeatRow(controller, SignatureFeat) != null;
                    row["bonus instead"] = TakeFeat(controller, CombatFeatSelection, feat);
                    row["basic while the bonus has it"] = FeatOffer(controller, BasicFeatSelection, feat);
                });
                row["after cancelling"] = SignaturesOf(unit.Descriptor);
                Expect((string)row["basic"] == "offered" && (string)row["bonus"] == "offered" && (bool)row["taken"] && (bool)row["deed"], "the feat and its deed could not be taken");
                Expect((string)row["bonus before the deed"] == "refused" && (string)row["bonus after the deed"] == "refused" && (string)row["basic while the bonus has it"] == "refused", "the feat can be picked twice in one visit");
                Expect(List(row["preview"]) == "Deadeye" && List(row["preview after going back"]) == "" && (bool)row["other deed"] && List(row["preview of the other"]) == "QuickClear", "changing the deed: " + List(row["preview"]) + " / " + List(row["preview after going back"]) + " / " + List(row["preview of the other"]));
                Expect(List(row["preview without the feat"]) == "" && !(bool)row["deed pick left"] && (bool)row["bonus instead"] && List(row["after cancelling"]) == "", "going back from the feat left something behind");

                LevelWith(unit, slinger, 12, new[] { new Pick(CombatFeatSelection, SignatureFeat), new Pick(SignatureFeat, SignatureChoice("QuickClear").AssetGuid) }, Row2(row, "taken for good"), true);
                row["after the level"] = SignaturesOf(unit.Descriptor);
                row["used state after the level"] = OnUnit(unit, used) != null;
                Expect(List(row["after the level"]) == "QuickClear" && !(bool)row["used state after the level"] && row["taken for good"]["picks"].All(pick => (bool)pick["selected"]), "the feat was not taken for Quick Clear: " + List(row["after the level"]));
                LevelWith(unit, slinger, 13, new Pick[0], new JObject(), true);
                SignatureVisit(unit, slinger, controller => row["at the next feat"] = FeatOffer(controller, BasicFeatSelection, feat));
                Expect((string)row["at the next feat"] == "refused", "a second Signature Deed is " + row["at the next feat"]);
            }
        }

        private static string List(JToken values) => string.Join(",", values.Select(value => (string)value).ToArray());

        /// <summary>Levels in a further class, without feats: the character's other levels already exist.</summary>
        private static void Level2(UnitEntityData unit, BlueprintCharacterClass characterClass, int levels)
        {
            var apply = typeof(LevelUpController).GetMethod("ApplyLevelup", Any);
            for (int level = 1; level <= levels; level++) SignatureVisit(unit, characterClass, controller => apply.Invoke(controller, new object[] { unit.Descriptor }));
            int reached = unit.Descriptor.Progression.GetClassLevel(characterClass);
            if (reached != levels) throw new InvalidOperationException("levelling reached " + reached + " instead of " + levels);
        }

        /// <summary>Retraining: the deed goes with the old build, and the new build can take the feat once again.</summary>
        private IEnumerator<object> SignatureRespec()
        {
            Game.Instance.IsPaused = true;
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class"), fighter = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass);
            var rows = new JObject();
            Record["respecs"] = rows;
            Func<UnitEntityData> main = () => Game.Instance.Player.MainCharacter.Value;
            foreach (string key in new[] { "Deadeye", "QuickClear" })
            {
                foreach (object wait in RespecInto(rows, "to gunslinger, " + key, new Pick[0], null, slinger)) yield return wait;
                JObject row = Row2(rows, key);
                row["after retraining"] = SignaturesOf(main().Descriptor);
                row["used state"] = OnUnit(main(), SignatureUsed()) != null;
                Expect(List(row["after retraining"]) == "" && !(bool)row["used state"], "retraining kept a signature deed: " + List(row["after retraining"]));
                for (int level = 2; level <= 10; level++) LevelWith(main(), slinger, level, new Pick[0], new JObject());
                LevelWith(main(), slinger, 11, new[] { new Pick(BasicFeatSelection, SignatureFeat), new Pick(SignatureFeat, SignatureChoice(key).AssetGuid) }, Row2(row, "level 11"));
                row["taken"] = SignaturesOf(main().Descriptor);
                Expect(List(row["taken"]) == key, "after retraining the signature deed is " + List(row["taken"]));
                main().Descriptor.AddBuff(SignatureUsed(), main(), null);
                row["marked"] = OnUnit(main(), SignatureUsed()) != null;
            }
            foreach (object wait in RespecInto(rows, "to fighter", new Pick[0], null, fighter)) yield return wait;
            rows["fighter has"] = SignaturesOf(main().Descriptor);
            rows["fighter used state"] = OnUnit(main(), SignatureUsed()) != null;
            Expect(List(rows["fighter has"]) == "" && !(bool)rows["fighter used state"], "the fighter kept the signature deed or its used state");
        }

        // ---- prices ----

        private void Sign(UnitEntityData unit, string key)
        {
            foreach (BlueprintFeature choice in SignatureSelection().AllFeatures) if (unit.Descriptor.HasFact(choice)) unit.Descriptor.RemoveFact(choice);
            if (key != null) unit.Descriptor.AddFact(SignatureChoice(key));
        }

        private static void NewRound(UnitEntityData unit)
        {
            Buff marker = OnUnit(unit, SignatureUsed());
            if (marker != null) unit.Descriptor.Buffs.RemoveFact(marker);
        }

        /// <summary>The price table measures two uses in one round however long their animations take. The rounds script uses the game's own clock.</summary>
        private static void HoldRound(UnitEntityData unit)
        {
            Buff marker = OnUnit(unit, SignatureUsed());
            if (marker != null) typeof(Buff).GetProperty("NextTickTime", Any).SetValue(marker, Game.Instance.TimeController.GameTime + TimeSpan.FromSeconds(60), null);
        }

        private static HashSet<LogItemData> CombatLog() => new HashSet<LogItemData>(((LogDataManager)typeof(BattleLogView).GetField("m_LogDataList", Any).GetValue(null)).GetChannelData((int)LogChannel.Combat));

        private static string SignatureLines(HashSet<LogItemData> before) => string.Join(" | ", CombatLog().Except(before).Select(line => line.Msg)
            .Where(text => text != null && text.Contains("Signature Deed")).ToArray());

        private sealed class DeedCase
        {
            internal string Title, Key, Archetype;
            internal int Cost, Start = 5;
            internal BlueprintAbility Ability;
            /// <summary>Makes the gun and the actor ready, before the button is read and again before it is used.</summary>
            internal Action Prepare;
            /// <summary>Makes one use through the game's own command and rules.</summary>
            internal Func<JObject, IEnumerable<object>> Use;
        }

        private IEnumerable<object> UseNow(UnitEntityData actor, BlueprintAbility ability, UnitEntityData target, JObject row)
        {
            actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = actor.CombatState.Cooldown.SwiftAction = 0f;
            UnitUseAbility command = Use(actor, ability, target, row);
            yield return Finished(command);
            row.Merge(Used(command));
            yield return GameSeconds(0.2);
        }

        private void DropState(UnitEntityData unit, BlueprintBuff state)
        {
            Buff buff = OnUnit(unit, state);
            if (buff != null) unit.Descriptor.Buffs.RemoveFact(buff);
        }

        private IEnumerator<object> SignaturePrices()
        {
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            BlueprintAbility deadeye = Blueprint<BlueprintAbility>("ability");
            BlueprintBuff intent = Blueprint<BlueprintBuff>("buff"), used = SignatureUsed();
            Watch(intent, used);
            observer.ArmedState = intent;
            var rows = new JObject();
            Record["cases"] = rows;

            // Each deed twice in one round: 1 grit less, then the whole price. The last column uses it without the feat.
            foreach (string archetype in new[] { null, "Pistolero", "MysteriousStranger" })
            {
                UnitEntityData actor = PriceDuel("Signature" + (archetype ?? "Gunslinger"), 20d, 19, archetype == null ? null : SlingerArchetype(archetype), out UnitEntityData target);
                actor.Descriptor.Stats.BaseAttackBonus.BaseValue = 60;
                actor.Descriptor.Stats.Charisma.BaseValue = 20;
                target.Descriptor.Stats.SaveFortitude.AddModifier(100, (GameLogicComponent)null, ModifierDescriptor.None);
                target.Descriptor.Stats.SaveWill.AddModifier(100, (GameLogicComponent)null, ModifierDescriptor.None);
                ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
                yield return GameSeconds(0.5);
                Fight(actor, target);
                foreach (DeedCase deed in archetype == null ? SlingerDeeds(actor, target, pistol) : archetype == "Pistolero" ? PistoleroDeeds(actor, target, pistol) : StrangerDeeds(actor))
                {
                    JObject row = Row2(rows, deed.Title);
                    Sign(actor, deed.Key);
                    NewRound(actor);
                    foreach (string use in new[] { "first", "second", "without the feat" })
                    {
                        JObject one = Row2(row, use);
                        if (use == "without the feat") { Sign(actor, null); NewRound(actor); }
                        bool less = use == "first";
                        SetGrit(actor, grit, deed.Start);
                        PlaceTarget(actor, target, deed.Key == "PistolWhip" ? 2d : 15d);
                        HoldRound(actor);
                        if (deed.Ability != null)
                        {
                            deed.Prepare();
                            var data = new AbilityData(actor.Descriptor.Abilities.GetAbility(deed.Ability));
                            one["offered"] = data.IsAvailable;
                            one["number on the button"] = data.GetAvailableForCastCount();
                            CancelNatural();
                            Expect((bool)one["offered"], deed.Title + ", " + use + ": the button is off");
                            if (deed.Key == "GunslingersDodge") Expect((int)one["number on the button"] == deed.Start, "the Dodge button shows " + one["number on the button"]);
                        }
                        HashSet<LogItemData> log = CombatLog();
                        foreach (object wait in deed.Use(one)) yield return wait;
                        one["price"] = deed.Start - Grit(actor);
                        one["used this round"] = OnUnit(actor, used) != null;
                        one["log"] = SignatureLines(log);
                        int full = deed.Cost < 0 ? deed.Start : deed.Cost, want = less ? full - 1 : full;
                        Expect((int)one["price"] == want, deed.Title + ", " + use + ": " + one["price"] + " grit instead of " + want);
                        Expect((bool)one["used this round"] == (use != "without the feat"), deed.Title + ", " + use + ": the used state is " + one["used this round"]);
                        Expect(less ? ((string)one["log"]).Contains(" costs " + want + " grit instead of " + full + ".") && !((string)one["log"]).Contains(" | ") : (string)one["log"] == "", deed.Title + ", " + use + ": the log says '" + one["log"] + "'");
                    }
                }
                NewRound(actor);
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }

            // One grit: a free use that still needs it, then the last point. With none left nothing can be used, and nothing is marked.
            {
                JObject row = Row2(rows, "one grit");
                UnitEntityData actor = PriceDuel("SignatureOne", 20d, 11, null, out UnitEntityData target);
                ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
                var move = (BlueprintAbility)Member(Slinger("QuickClear"), "MoveAbility");
                var standard = (BlueprintAbility)Member(Slinger("QuickClear"), "StandardAbility");
                var dodge = (BlueprintAbility)Member(Slinger("Dodge"), "ProneAbility");
                yield return GameSeconds(0.5);
                Fight(actor, target);
                Sign(actor, "QuickClear");
                SetGrit(actor, grit, 1);
                foreach (var one in new[] { Tuple.Create("free standard action", standard, 1, false), Tuple.Create("first move action", move, 1, true), Tuple.Create("second move action", move, 0, true) })
                {
                    JObject use = Row2(row, one.Item1);
                    SetState(pistol, BrokenLoaded());
                    HoldRound(actor);
                    foreach (object wait in UseNow(actor, one.Item2, actor, use)) yield return wait;
                    use["left"] = Grit(actor);
                    use["used this round"] = OnUnit(actor, used) != null;
                    use["after"] = Barrels(pistol);
                    Expect((int)use["left"] == one.Item3 && (bool)use["used this round"] == one.Item4 && ((string)use["after"]).EndsWith("Normal", StringComparison.Ordinal), "one grit, " + one.Item1 + ": " + use["left"] + " left, used " + use["used this round"] + ", " + use["after"]);
                }
                NewRound(actor);
                SetState(pistol, BrokenLoaded());
                row["move action with no grit"] = Available(actor, move);
                row["standard action with no grit"] = Available(actor, standard);
                Expect(!(bool)row["move action with no grit"] && !(bool)row["standard action with no grit"] && OnUnit(actor, used) == null, "Quick Clear can be used with no grit");

                // Another deed pays its own price and leaves the feat alone.
                SetGrit(actor, grit, 3);
                foreach (object wait in UseNow(actor, dodge, actor, Row2(row, "another deed"))) yield return wait;
                row["another deed"]["left"] = Grit(actor);
                Expect(Grit(actor) == 2 && OnUnit(actor, used) == null, "another deed used the feat: " + Grit(actor) + " grit left");

                // True Grit for the same deed already makes it free, so the feat waits.
                actor.Descriptor.AddFact(TrueGritFor("QuickClear"));
                SetState(pistol, BrokenLoaded());
                foreach (object wait in UseNow(actor, move, actor, Row2(row, "free by True Grit"))) yield return wait;
                row["free by True Grit"]["left"] = Grit(actor);
                Expect(Grit(actor) == 2 && OnUnit(actor, used) == null, "a deed that True Grit made free used the feat");
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }

            // Deadeye with a pistol. At 50 ft it costs 2: 1 less with the feat, and another 1 less with True Grit, if there is a point to hold.
            {
                JObject row = Row2(rows, "deadeye");
                UnitEntityData actor = PriceDuel("SignatureDeadeye", 50d, 11, null, out UnitEntityData target);
                actor.Descriptor.Stats.BaseAttackBonus.BaseValue = 60;
                ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
                yield return GameSeconds(0.5);
                Fight(actor, target);
                foreach (var one in new[] {
                    new { Name = "neither", Sign = false, True = false, Feet = 50d, Grit = 3, Natural = 15, Price = 2, Used = false },
                    new { Name = "signature", Sign = true, True = false, Feet = 50d, Grit = 3, Natural = 15, Price = 1, Used = true },
                    new { Name = "signature, again this round", Sign = true, True = false, Feet = 50d, Grit = 3, Natural = 15, Price = 2, Used = true },
                    new { Name = "true grit", Sign = false, True = true, Feet = 50d, Grit = 3, Natural = 15, Price = 1, Used = false },
                    new { Name = "both, one grit", Sign = true, True = true, Feet = 50d, Grit = 1, Natural = 15, Price = 0, Used = true },
                    new { Name = "both, already free", Sign = true, True = true, Feet = 30d, Grit = 1, Natural = 15, Price = 0, Used = false },
                    new { Name = "signature, a miss", Sign = true, True = false, Feet = 50d, Grit = 3, Natural = 2, Price = 1, Used = true },
                    new { Name = "signature, a misfire", Sign = true, True = false, Feet = 50d, Grit = 3, Natural = 1, Price = 1, Used = true } })
                {
                    JObject use = Row2(row, one.Name);
                    bool again = one.Name.EndsWith("this round", StringComparison.Ordinal);
                    Sign(actor, one.Sign ? "Deadeye" : null);
                    if (again) { Expect(OnUnit(actor, used) != null, "the round ended before the second shot"); HoldRound(actor); } else NewRound(actor);
                    BlueprintFeature trueGrit = Blueprint<BlueprintFeature>("trueGrit");
                    if (actor.Descriptor.HasFact(trueGrit) != one.True) { if (one.True) actor.Descriptor.AddFact(trueGrit); else actor.Descriptor.RemoveFact(trueGrit); }
                    PlaceTarget(actor, target, one.Feet);
                    // A natural 2 misses only a defense that is out of reach.
                    var wall = one.Natural == 2 ? target.Descriptor.Stats.AC.AddModifier(500, (GameLogicComponent)null, ModifierDescriptor.Deflection) : null;
                    SetGrit(actor, grit, one.Grit);
                    foreach (object wait in DeadeyeArm(actor, deadeye, intent, Row2(use, "deadeye"))) yield return wait;
                    // Looking at the target, the button and the price changes nothing.
                    for (int look = 0; look < 5; look++) { use["label"] = ShotLabel(actor, target); Available(actor, deadeye); }
                    use["used after looking"] = OnUnit(actor, used) != null;
                    int before = observer.Shots.Count;
                    HashSet<LogItemData> log = CombatLog();
                    foreach (object wait in Shoot(actor, target, pistol, one.Natural, Row2(use, "shot"), singleAttack: true)) yield return wait;
                    if (wall != null) target.Descriptor.Stats.AC.RemoveModifier(wall);
                    use["price"] = one.Grit - Grit(actor);
                    use["used"] = OnUnit(actor, used) != null;
                    use["defense"] = observer.Shots.Count > before ? observer.Shots[before].Value["selected"] : null;
                    use["log"] = SignatureLines(log);
                    Expect((int)use["price"] == one.Price && (bool)use["used"] == one.Used && (bool)use["used after looking"] == again && (string)use["defense"] == "touch",
                        "deadeye, " + one.Name + ": " + use["price"] + " grit, used " + use["used"] + ", " + use["defense"]);
                    Expect(((string)use["log"] != "") == (one.Used && !again), "deadeye, " + one.Name + ": the log says '" + use["log"] + "'");
                }

                // Armed, cancelled; armed, then too dear; armed with one gun and fired with another.
                Sign(actor, "Deadeye");
                NewRound(actor);
                actor.Descriptor.RemoveFact(Blueprint<BlueprintFeature>("trueGrit"));
                pistol = Equip(actor, Firearm("Pistol"));
                SetGrit(actor, grit, 3);
                JObject cancelled = Row2(row, "cancelled");
                foreach (object wait in DeadeyeArm(actor, deadeye, intent, Row2(cancelled, "deadeye"))) yield return wait;
                foreach (object wait in UseNow(actor, CancelDeadeye(), actor, cancelled)) yield return wait;
                cancelled["left"] = Grit(actor);
                Expect(Grit(actor) == 3 && LiveDeadeye(actor, intent).Length == 0 && OnUnit(actor, used) == null, "a cancelled Deadeye cost something");

                JObject swapped = Row2(row, "another gun");
                PlaceTarget(actor, target, 30d);
                foreach (object wait in DeadeyeArm(actor, deadeye, intent, Row2(swapped, "deadeye"))) yield return wait;
                ItemEntityWeapon musket = Equip(actor, Firearm("Musket"));
                actor.View.HandsEquipment.UpdateAll();
                foreach (object wait in Shoot(actor, target, musket, 15, Row2(swapped, "shot"), singleAttack: true)) yield return wait;
                swapped["price"] = 3 - Grit(actor);
                swapped["used"] = OnUnit(actor, used) != null;
                swapped["armed"] = LiveDeadeye(actor, intent).Length;
                // 30 ft is the musket's first increment, where Deadeye costs its ordinary 1 grit.
                Expect((int)swapped["price"] == 0 && (bool)swapped["used"] && (int)swapped["armed"] == 0, "after changing guns: " + swapped["price"] + " grit, used " + swapped["used"]);

                JObject dear = Row2(row, "too dear this round");
                pistol = Equip(actor, Firearm("Pistol"));
                actor.View.HandsEquipment.UpdateAll();
                PlaceTarget(actor, target, 50d);
                SetGrit(actor, grit, 1);
                HoldRound(actor);
                foreach (object wait in DeadeyeArm(actor, deadeye, intent, Row2(dear, "deadeye"))) yield return wait;
                foreach (object wait in Shoot(actor, target, pistol, 15, Row2(dear, "shot"), observeNoRollGameSeconds: 2d, singleAttack: true)) yield return wait;
                dear["left"] = Grit(actor);
                dear["round"] = ReachRounds(pistol);
                Expect((int)dear["shot"]["attackRollsResolved"] == 0 && (int)dear["left"] == 1 && (string)dear["round"] == "loaded", "a second Deadeye of 2 grit was fired with 1 grit");
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }
        }

        private static BlueprintFeature TrueGritFor(string deed)
        {
            object set = Slinger("TrueGrit");
            return (BlueprintFeature)set.GetType().GetMethod("ChoiceFor", Any).Invoke(set, new[] { Enum.Parse(Product("KingmakerGunslinger.Deeds.TrueGritDeed"), deed) });
        }

        private List<DeedCase> SlingerDeeds(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon pistol)
        {
            var deeds = new List<DeedCase>();
            Func<string, string, BlueprintAbility> ability = (set, member) => (BlueprintAbility)Member(Slinger(set), member);
            // A deed that is paid when its button is used.
            Action<string, string, BlueprintAbility, int, UnitEntityData, Action> direct = (title, key, button, cost, at, prepare) =>
            {
                deeds.Add(new DeedCase { Title = title, Key = key, Cost = cost, Ability = button, Prepare = prepare, Use = row => DirectUse(actor, button, at, prepare, row) });
            };
            direct("gunslinger's dodge", "GunslingersDodge", ability("Dodge", "ProneAbility"), 1, actor, () => DropState(actor, (BlueprintBuff)Member(Slinger("Dodge"), "ArmorClassBuff")));
            direct("quick clear, move action", "QuickClear", ability("QuickClear", "MoveAbility"), 1, actor, () => SetState(pistol, BrokenLoaded()));
            direct("pistol-whip", "PistolWhip", ability("PistolWhip", "Ability"), 1, target, () => SetRounds(pistol, true));
            direct("dead shot", "DeadShot", ability("DeadShot", "Ability"), 1, target, () => { SetRounds(pistol, true); QueueNatural(15); });
            foreach (string part in new[] { "Arms", "Head", "Torso", "Legs" })
                direct("targeting, " + part.ToLowerInvariant(), "Targeting", ability("Targeting" + part, "Ability"), 1, target, () => { SetRounds(pistol, true); QueueNatural(15); });
            direct("menacing shot", "MenacingShot", ability("MenacingShot", "Ability"), 1, actor, () => SetRounds(pistol, true));
            // A deed that is prepared and paid by the shot.
            var bleeding = (BlueprintAbility[])Member(Slinger("BleedingWound"), "Abilities");
            var wounds = (BlueprintBuff[])Member(Slinger("BleedingWound"), "Markers");
            for (int kind = 0; kind < 4; kind++)
            {
                BlueprintAbility button = bleeding[kind];
                BlueprintBuff state = wounds[kind];
                deeds.Add(new DeedCase { Title = "bleeding wound " + kind, Key = "BleedingWound", Cost = kind == 0 ? 1 : 2, Use = row => ArmedShot(actor, target, pistol, button, state, 15, false, row) });
            }
            foreach (var one in new[] { Tuple.Create("StunningShot", 2, 15), Tuple.Create("DeathsShot", 1, 20), Tuple.Create("ExpertLoading", 1, 1) })
                deeds.Add(new DeedCase { Title = one.Item1, Key = one.Item1, Cost = one.Item2, Use = row => ArmedShot(actor, target, pistol, ability(one.Item1, "Ability"), (BlueprintBuff)Member(Slinger(one.Item1), "ArmedMarker"), one.Item3, one.Item1 == "ExpertLoading", row) });
            deeds.Add(new DeedCase { Title = "cheat death", Key = "CheatDeath", Cost = -1, Start = 4, Use = row => Dying(actor, target, row) });
            return deeds;
        }

        private List<DeedCase> PistoleroDeeds(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon pistol)
        {
            return new List<DeedCase> { new DeedCase { Title = "twin shot knockdown", Key = "TwinShotKnockdown", Cost = 1, Use = row => KnockDown(actor, target, pistol, (BlueprintAbility)Member(Slinger("Pistolero"), "TwinShotAbility"), row) } };
        }

        private List<DeedCase> StrangerDeeds(UnitEntityData actor)
        {
            var aim = (BlueprintAbility)Member(Slinger("MysteriousStranger"), "FocusedAimAbility");
            var aimed = (BlueprintBuff)Member(Slinger("MysteriousStranger"), "FocusedAimBuff");
            return new List<DeedCase> { new DeedCase { Title = "focused aim", Key = "FocusedAim", Cost = 1, Ability = aim, Prepare = () => DropState(actor, aimed), Use = row => DirectUse(actor, aim, actor, () => DropState(actor, aimed), row) } };
        }

        private IEnumerable<object> DirectUse(UnitEntityData actor, BlueprintAbility ability, UnitEntityData target, Action prepare, JObject row)
        {
            target.Descriptor.Damage = 0;
            prepare();
            foreach (object wait in UseNow(actor, ability, target, row)) yield return wait;
            CancelNatural();
            Expect((string)row["commandResult"] == "Success", ability.name + " ended as " + row["commandResult"]);
        }

        private IEnumerable<object> ArmedShot(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon pistol, BlueprintAbility ability, BlueprintBuff state, int natural, bool broken, JObject row)
        {
            DropState(actor, state);
            if (broken) SetState(pistol, BrokenLoaded()); else SetRounds(pistol, true);
            int grit = Grit(actor);
            JObject arming = Row2(row, "arming");
            foreach (object wait in UseNow(actor, ability, actor, arming)) yield return wait;
            arming["price"] = grit - Grit(actor);
            arming["armed"] = OnUnit(actor, state) != null;
            Expect((bool)arming["armed"] && (int)arming["price"] == 0, ability.name + " was not armed for nothing");
            // The preparation takes time of its own; the second use must still fall in the same round.
            HoldRound(actor);
            if (broken) foreach (object wait in BrokenShot(actor, target, pistol, natural, Row2(row, "shot"))) yield return wait;
            else foreach (object wait in Shoot(actor, target, pistol, natural, Row2(row, "shot"), singleAttack: true)) yield return wait;
            row["still armed"] = OnUnit(actor, state) != null;
            row["gun"] = Barrels(pistol);
            Expect(!(bool)row["still armed"], ability.name + " is still armed after the shot");
        }

        private IEnumerable<object> Dying(UnitEntityData actor, UnitEntityData target, JObject row)
        {
            actor.Descriptor.Damage = actor.MaxHP - 5;
            Rulebook.Trigger(new RuleDealDamage(target, actor, new PhysicalDamage(new DiceFormula(60, DiceType.One), PhysicalDamageForm.Bludgeoning)));
            row["hit points"] = actor.HPLeft;
            Expect(actor.HPLeft == 1, "Cheat Death left " + actor.HPLeft + " hit points");
            actor.Descriptor.Damage = 0;
            yield return GameSeconds(0.2);
        }

        private IEnumerable<object> KnockDown(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon pistol, BlueprintAbility ability, JObject row)
        {
            Type runtime = Product("KingmakerGunslinger.Archetypes.TwinShotKnockdownRuntime");
            var tries = new JArray();
            row["tries"] = tries;
            // The deed's own six-second count of hits can end between the shots and the button, so a try that missed it is made again.
            for (int attempt = 0; attempt < 3; attempt++)
            {
                target.Descriptor.State.RemoveCondition(UnitCondition.Prone);
                runtime.GetMethod("Clear", Any).Invoke(null, new object[] { actor });
                for (int shot = 0; shot < 2; shot++) ShootByRule(actor, target, pistol, 15, new JObject());
                HoldRound(actor);
                int grit = Grit(actor);
                var one = new JObject { ["hits"] = (int)runtime.GetMethod("HitCount", Any).Invoke(null, new object[] { actor, target }) };
                tries.Add(one);
                foreach (object wait in UseNow(actor, ability, target, one)) yield return wait;
                one["prone"] = target.Descriptor.State.HasCondition(UnitCondition.Prone);
                if ((bool)one["prone"]) break;
                Expect(Grit(actor) == grit, "a Twin Shot Knockdown that did nothing cost grit");
            }
            Expect((bool)tries.Last["prone"], "Twin Shot Knockdown never took effect");
            target.Descriptor.State.RemoveCondition(UnitCondition.Prone);
        }

        // ---- rounds ----

        private IEnumerable<object> ClearJam(UnitEntityData actor, BlueprintAbility move, JObject row)
        {
            ItemEntityWeapon gun = actor.Body.PrimaryHand.MaybeWeapon;
            SetState(gun, BrokenLoaded());
            int grit = Grit(actor);
            foreach (object wait in UseNow(actor, move, actor, row)) yield return wait;
            row["price"] = grit - Grit(actor);
            row["used"] = OnUnit(actor, SignatureUsed()) != null;
        }

        private IEnumerator<object> SignatureRounds()
        {
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            BlueprintBuff used = SignatureUsed();
            var move = (BlueprintAbility)Member(Slinger("QuickClear"), "MoveAbility");
            Watch(used);
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
            controller.Activate();
            game.IsPaused = true;
            var silenced = SilenceOthers();
            var rows = new JObject();
            Record["cases"] = rows;
            UnitEntityData first = PriceDuel("SignatureFirst", 20d, 19, null, out UnitEntityData target);
            UnitEntityData second = Gunslinger("SignatureSecond", first.Position + new Vector3(1.5f, 0f, 1.5f), 11, 20), main = game.Player.MainCharacter.Value;
            second.IsBrainActive = false;
            foreach (UnitEntityData unit in new[] { first, second })
            {
                Equip(unit, Firearm("Pistol"));
                Sign(unit, "QuickClear");
                SetGrit(unit, grit, 5);
            }
            try
            {
                yield return GameSeconds(0.5);

                // Real time: six seconds of game time from each actor's own use, whatever the other one does.
                {
                    JObject row = Row2(rows, "real time");
                    Fight(first, target);
                    Fight(second, target);
                    double began = Now();
                    foreach (object wait in ClearJam(first, move, Row2(row, "first, 1"))) yield return wait;
                    yield return GameSeconds(2);
                    JObject other = Row2(row, "second, 1");
                    other["used before"] = OnUnit(second, used) != null;
                    foreach (object wait in ClearJam(second, move, other)) yield return wait;
                    row["first still used"] = OnUnit(first, used) != null;
                    yield return Ended(used, first);
                    row["first lasted"] = Seconds(Lasted(used, first, began));
                    row["second when the first ended"] = OnUnit(second, used) != null;
                    foreach (object wait in ClearJam(first, move, Row2(row, "first, 2"))) yield return wait;
                    yield return Ended(used, second);
                    row["second lasted"] = Seconds(Lasted(used, second, began));
                    Expect(!(bool)other["used before"] && (int)row["first, 1"]["price"] == 0 && (int)other["price"] == 0 && (int)row["first, 2"]["price"] == 0, "real time: one actor's use changed another's price");
                    Expect((bool)row["first still used"] && (bool)row["second when the first ended"] && OneRound((double?)row["first lasted"]) && OneRound((double?)row["second lasted"]), "real time: the rounds lasted " + row["first lasted"] + " and " + row["second lasted"] + " s");
                    yield return Ended(used, first);
                }

                // Turn-based: from the use to the start of the actor's own next turn, also when it was used in another's turn.
                {
                    JObject row = Row2(rows, "turn-based");
                    SetGrit(first, grit, 5);
                    SetGrit(second, grit, 5);
                    foreach (UnitEntityData unit in new[] { first, second, target }) { Fight(unit, unit == target ? first : target); unit.Commands.InterruptAll(true); }
                    main.JoinCombat();
                    if (!target.Memory.Contains(main)) target.Memory.Add(main);
                    game.Player.UpdateIsInCombat();
                    yield return GameSeconds(0.3);
                    // Used in real time; the change to turns does not give it back, and the first own turn does.
                    JObject changed = Row2(row, "used before the change of mode");
                    foreach (object wait in ClearJam(first, move, changed)) yield return wait;
                    SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                    controller.Activate();
                    yield return Until("turn-based combat", () => CombatController.IsInTurnBasedCombat() && controller.CurrentTurn != null, 15);
                    foreach (object wait in WaitWitnessTurn(first, controller, row, "turns before", null)) yield return wait;
                    if (!WitnessTurnReady(first, controller)) throw new InvalidOperationException("the gunslinger never got a turn");
                    TurnController turn = controller.CurrentTurn;
                    changed["used in the first turn"] = OnUnit(first, used) != null;
                    Expect((bool)changed["used"] && !(bool)changed["used in the first turn"], "the use before the change of mode lasted into the first turn");
                    foreach (object wait in ClearJam(first, move, Row2(row, "own turn, 1"))) yield return wait;
                    foreach (object wait in ClearJam(first, move, Row2(row, "own turn, 2"))) yield return wait;
                    Expect((int)row["own turn, 1"]["price"] == 0 && (int)row["own turn, 2"]["price"] == 1, "turn-based: the two uses cost " + row["own turn, 1"]["price"] + " and " + row["own turn, 2"]["price"]);
                    // Everyone else's turn: the state stays. Then the actor's own turn starts and it is gone at once.
                    foreach (object wait in OthersTurns(first, used, controller, turn, Row2(row, "round 1"))) yield return wait;
                    turn = controller.CurrentTurn;
                    JObject next = Row2(row, "next turn");
                    next["used at the start"] = OnUnit(first, used) != null;
                    foreach (object wait in ClearJam(first, move, next)) yield return wait;
                    Expect(!(bool)next["used at the start"] && (int)next["price"] == 0, "turn-based: the next turn began with the feat used, or the deed cost " + next["price"]);

                    // Cheat Death in another actor's turn.
                    Sign(first, "CheatDeath");
                    turn.ForceToEnd(true);
                    yield return Until("another actor's turn", () => controller.CurrentTurn != null && controller.CurrentTurn.Unit != null && controller.CurrentTurn.Unit != first &&
                        (controller.CurrentTurn.Status == TurnController.TurnStatus.Preparing || controller.CurrentTurn.Status == TurnController.TurnStatus.Acting), 30);
                    JObject dying = Row2(row, "another's turn");
                    dying["turn of"] = controller.CurrentTurn.Unit.Blueprint.name;
                    NewRound(first);
                    SetGrit(first, grit, 4);
                    first.Descriptor.Damage = first.MaxHP - 5;
                    Rulebook.Trigger(new RuleDealDamage(target, first, new PhysicalDamage(new DiceFormula(60, DiceType.One), PhysicalDamageForm.Bludgeoning)));
                    dying["left"] = Grit(first);
                    dying["hit points"] = first.HPLeft;
                    dying["used"] = OnUnit(first, used) != null;
                    first.Descriptor.Damage = 0;
                    Expect((int)dying["left"] == 1 && (bool)dying["used"], "Cheat Death in another's turn left " + dying["left"] + " grit");
                    foreach (object wait in OthersTurns(first, used, controller, null, Row2(row, "round 2"))) yield return wait;
                    dying["used in the own turn"] = OnUnit(first, used) != null;
                    Expect(!(bool)dying["used in the own turn"], "a use in another's turn lasted into the actor's own turn");
                }
            }
            finally
            {
                foreach (UnitEntityData unit in new[] { first, second, target, main }) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
                controller.Activate();
                Restore(silenced);
            }
            foreach (object wait in EndDuel(target, first, second)) yield return wait;
        }

        /// <summary>Lets every other actor's turn pass and notes for each whether the used state was still there; ends in the actor's own turn.</summary>
        private IEnumerable<object> OthersTurns(UnitEntityData actor, BlueprintBuff used, CombatController controller, TurnController own, JObject row)
        {
            var seen = new JArray();
            row["others"] = seen;
            bool lost = false;
            if (own != null) own.ForceToEnd(true);
            TurnController last = own;
            yield return Until("the actor's next turn", () =>
            {
                TurnController turn = controller.CurrentTurn;
                if (turn == null || turn.Unit == null || turn == own) return false;
                bool ready = turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting;
                if (!ready) return false;
                if (turn.Unit == actor) return WitnessTurnReady(actor, controller);
                if (turn != last)
                {
                    bool still = OnUnit(actor, used) != null;
                    lost |= !still;
                    seen.Add(turn.Unit.Blueprint.name + ": " + (still ? "used" : "gone"));
                    last = turn;
                }
                turn.ForceToEnd(true);
                return false;
            }, 90);
            Expect(seen.Count > 0 && !lost, "the used state did not last through the other turns: " + List(seen));
        }

        // ---- saves ----

        private IEnumerator<object> SignatureSaveUsed()
        {
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class");
            var move = (BlueprintAbility)Member(Slinger("QuickClear"), "MoveAbility");
            foreach (string name in new[] { "KMG Signature Used", "KMG Signature Fresh" })
            {
                UnitEntityData unit = StarterCompanion(Near(2f, name.EndsWith("Used", StringComparison.Ordinal) ? 0f : 2f));
                unit.IsBrainActive = false;
                unit.Descriptor.CustomName = name;
                unit.Descriptor.Stats.Wisdom.BaseValue = 20;
                unit.Descriptor.Stats.Dexterity.BaseValue = 18;
                Level(unit, slinger, null, 10);
                LevelWith(unit, slinger, 11, new[] { new Pick(BasicFeatSelection, SignatureFeat), new Pick(SignatureFeat, SignatureChoice("QuickClear").AssetGuid) }, Row2(Record, name + ", level 11"));
                Equip(unit, Firearm("Pistol"));
                SetGrit(unit, grit, 3);
            }
            yield return GameSeconds(0.5);
            JObject use = Row2(Record, "use");
            foreach (object wait in ClearJam(Named("KMG Signature Used"), move, use)) yield return wait;
            yield return GameSeconds(1.5);
            Game.Instance.IsPaused = true;
            foreach (string name in new[] { "KMG Signature Used", "KMG Signature Fresh" }) Record[name] = SavedSignature(Named(name));
            Expect((int)use["price"] == 0 && (bool)Record["KMG Signature Used"]["used"] && !(bool)Record["KMG Signature Fresh"]["used"], "the two states to save were not prepared");
        }

        private JObject SavedSignature(UnitEntityData unit)
        {
            Buff marker = OnUnit(unit, SignatureUsed());
            return new JObject
            {
                ["deeds"] = SignaturesOf(unit.Descriptor), ["used"] = marker != null, ["grit"] = Grit(unit),
                ["states"] = unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Count(buff => ReferenceEquals(buff.Blueprint, SignatureUsed())),
                ["secondsToTheRoundEnd"] = marker == null ? null : (JToken)Math.Round(((TimeSpan)Member(marker, "NextTickTime") - Game.Instance.TimeController.GameTime).TotalSeconds, 2),
                ["picks"] = new JArray(unit.Descriptor.Progression.GetSelectionData(SignatureSelection()).SelectionsByLevel.Select(pick => pick.Key + ": " + List(new JArray(pick.Value.Select(SignatureKey).ToArray()))).ToArray())
            };
        }

        /// <summary>After a load the round goes on where it was: no second discount now, one when it has passed, and the feat stays taken once.</summary>
        private IEnumerator<object> SignatureSaveLoaded()
        {
            var move = (BlueprintAbility)Member(Slinger("QuickClear"), "MoveAbility");
            BlueprintBuff used = SignatureUsed();
            Watch(used);
            Game.Instance.IsPaused = true;
            UnitEntityData spent = Named("KMG Signature Used"), fresh = Named("KMG Signature Fresh");
            foreach (UnitEntityData unit in new[] { spent, fresh }) { unit.IsBrainActive = false; Record[unit.Descriptor.CustomName] = SavedSignature(unit); }
            JToken one = Record["KMG Signature Used"], other = Record["KMG Signature Fresh"];
            Expect((int)one["states"] == 1 && (double?)one["secondsToTheRoundEnd"] > 0d && (double)one["secondsToTheRoundEnd"] <= 4.6d && !(bool)other["used"], "the used state changed in the save");
            foreach (JToken row in new[] { one, other }) Expect(List(row["deeds"]) == "QuickClear" && row["picks"].Count() == 1 && (string)row["picks"][0] == "11: QuickClear", "the chosen deed changed in the save");
            double loadedAt = Now(), left = (double?)one["secondsToTheRoundEnd"] ?? 0d;
            foreach (object wait in ClearJam(spent, move, Row2(Record, "in the same round"))) yield return wait;
            Record["in the same round"]["after"] = Math.Round(Now() - loadedAt, 2);
            foreach (object wait in ClearJam(fresh, move, Row2(Record, "the other"))) yield return wait;
            yield return Ended(used, spent);
            Record["roundEndedAfter"] = Math.Round(Now() - loadedAt, 2);
            foreach (object wait in ClearJam(spent, move, Row2(Record, "in the next round"))) yield return wait;
            Expect((int)Record["in the same round"]["price"] == 1 && (int)Record["the other"]["price"] == 0 && (int)Record["in the next round"]["price"] == 0,
                "after the load the uses cost " + Record["in the same round"]["price"] + ", " + Record["the other"]["price"] + " and " + Record["in the next round"]["price"]);
            Expect(Close((double)Record["roundEndedAfter"], left, 0.6), "the round ended " + Record["roundEndedAfter"] + " s after the load, " + left + " s were left");
            yield return Ended(used, spent);
            yield return Ended(used, fresh);
            Game.Instance.IsPaused = true;
            foreach (UnitEntityData unit in new[] { spent, fresh })
                SignatureVisit(unit, Blueprint<BlueprintCharacterClass>("class"), controller =>
                {
                    string offer = FeatOffer(controller, CombatFeatSelection, SignatureSelection());
                    Record[unit.Descriptor.CustomName]["second feat"] = offer;
                    Expect(offer == "refused", "after the load a second Signature Deed is " + offer);
                });
        }

        /// <summary>Saved again after the round passed: the used state does not come back.</summary>
        private IEnumerator<object> SignatureSaveSpent()
        {
            foreach (string name in new[] { "KMG Signature Used", "KMG Signature Fresh" })
            {
                JObject row = SavedSignature(Named(name));
                Record[name] = row;
                Expect(!(bool)row["used"] && List(row["deeds"]) == "QuickClear" && (int)row["grit"] == (name.EndsWith("Used", StringComparison.Ordinal) ? 2 : 3), name + ": the used state came back, or the deed or the grit changed");
            }
            yield return null;
        }
    }
}
