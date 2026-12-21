using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.Items;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// A live field through a real save, the same session afterwards, a load in a fresh process, and a real change of area.
    /// The wizard, the held and the escaped creature are the game's own default character, so the save can name them.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private static readonly string[] TentacleCast = { "Tentacle Wizard", "Tentacle Captive", "Tentacle Runaway", "Tentacle Twice" };
        private static JObject tentacleSaved;

        private TentacleStage SavedStage()
        {
            object set = Product(TentacleRuntime).GetProperty("Blueprints", Any).GetValue(null, null);
            var stage = new TentacleStage
            {
                Runtime = Product(TentacleRuntime), Spell = (BlueprintAbility)Member(set, "Spell"), BreakFree = (BlueprintAbility)Member(set, "BreakFree"),
                Dismiss = (BlueprintAbility)Member(set, "Dismiss"), Keep = (BlueprintActivatableAbility)Member(set, "KeepStruggling"),
                Held = (BlueprintBuff)Member(set, "Held"), Terrain = (BlueprintBuff)Member(set, "Terrain"), Control = (BlueprintBuff)Member(set, "Control"),
                Main = Game.Instance.Player.MainCharacter.Value, Combat = Game.Instance.TurnBasedCombatController
            };
            stage.Caster = CastMember(0);
            return stage;
        }

        private static UnitEntityData CastMember(int index)
        {
            return Game.Instance.State.Units.FirstOrDefault(unit => unit != null && unit.Descriptor != null && unit.Descriptor.CustomName == TentacleCast[index]);
        }

        /// <summary>Everything about the spell that a save has to keep.</summary>
        private JObject TentacleState(TentacleStage stage)
        {
            var units = new JObject();
            AreaEffectEntityData[] areas = stage.Fields;
            foreach (string name in TentacleCast.Concat(new[] { "main" }))
            {
                UnitEntityData unit = name == "main" ? stage.Main : CastMember(Array.IndexOf(TentacleCast, name));
                if (unit == null) { units[name] = "missing"; continue; }
                units[name] = new JObject
                {
                    ["id"] = unit.UniqueId, ["hitPoints"] = unit.HPLeft, ["held"] = OnUnit(unit, stage.Held) != null, ["terrain"] = unit.Buffs.Enumerable.Count(value => ReferenceEquals(value.Blueprint, stage.Terrain)),
                    ["holds"] = new JArray(areas.Select(area => (object)(int)stage.State(area).GetType().GetMethod("HoldOf", Any).Invoke(stage.State(area), new object[] { unit.UniqueId })).ToArray()),
                    ["breakFree"] = unit.Descriptor.Abilities.GetAbility(stage.BreakFree) != null, ["mayTry"] = unit.Descriptor.Abilities.GetAbility(stage.BreakFree) != null && new AbilityData(unit.Descriptor.Abilities.GetAbility(stage.BreakFree)).IsAvailableForCast,
                    ["lastAttempt"] = unit.FreeformData.HasValue("KMG.BlackTentacles.tried.low") ? (JToken)(((long)unit.FreeformData["KMG.BlackTentacles.tried.high"] << 32) | (uint)unit.FreeformData["KMG.BlackTentacles.tried.low"]) : null,
                    ["keep"] = unit.Descriptor.ActivatableAbilities.Enumerable.Any(value => ReferenceEquals(value.Blueprint, stage.Keep)),
                    ["autoEscape"] = unit.Descriptor.ActivatableAbilities.Enumerable.SingleOrDefault(value => ReferenceEquals(value.Blueprint, stage.Keep))?.IsOn,
                    ["autoEffect"] = OnUnit(unit, stage.Keep.Buff) != null,
                    ["dismiss"] = unit.Descriptor.Abilities.GetAbility(stage.Dismiss) != null, ["dexterity"] = unit.Stats.Dexterity.ModifiedValue, ["canMove"] = unit.Descriptor.State.CanMove,
                    ["monster"] = unit.Get<UnitPartGrappleTarget>() != null, ["buffs"] = unit.Buffs.Enumerable.Count(), ["spellsReady"] = unit.Descriptor.Spellbooks.Sum(book => book.GetMemorizedSpells(4).Count(value => value.Available && value.Spell != null)),
                    ["standardCooldown"] = Math.Round(unit.CombatState.Cooldown.StandardAction, 3), ["moveCooldown"] = Math.Round(unit.CombatState.Cooldown.MoveAction, 3), ["swiftCooldown"] = Math.Round(unit.CombatState.Cooldown.SwiftAction, 3)
                };
            }
            return new JObject
            {
                ["clock"] = Game.Instance.TimeController.GameTime.Ticks, ["units"] = units, ["scrolls"] = KeptScrolls(),
                ["fields"] = new JArray(areas.Select(area => (object)new JObject
                {
                    ["id"] = area.UniqueId, ["casterLevel"] = (int)TentacleTrace.Read(stage.State(area), "CasterLevel"), ["cast"] = (long)TentacleTrace.Read(stage.State(area), "CastAt"),
                    ["deadline"] = (long)TentacleTrace.Read(stage.State(area), "Deadline"), ["next"] = (long)TentacleTrace.Read(stage.State(area), "NextPulse"), ["round"] = (int)TentacleTrace.Read(stage.State(area), "Round"),
                    ["die"] = (int)TentacleTrace.Read(stage.State(area), "Die"), ["caster"] = area.Context.MaybeCaster == null ? null : area.Context.MaybeCaster.UniqueId, ["view"] = area.View != null
                }).ToArray())
            };
        }

        // The game gives items no identity of their own. Their time of acquisition is saved with them, so these two are marked by it.
        private static readonly TimeSpan BeltMark = TimeSpan.FromSeconds(1234567), StashMark = TimeSpan.FromSeconds(7654321);

        private static ItemEntityUsable KeptScroll(TimeSpan mark)
        {
            return Game.Instance.Player.Inventory.OfType<ItemEntityUsable>().FirstOrDefault(item => item.Time == mark && item.Blueprint.name == "KMG_Spells_BlackTentacles_Scroll");
        }

        /// <summary>The player's own scrolls of the save: which item it is, how many, how much is left in them, and where they are.</summary>
        private static JObject KeptScrolls()
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var row = new JObject();
            foreach (bool belt in new[] { true, false })
            {
                ItemEntityUsable item = KeptScroll(belt ? BeltMark : StashMark);
                int slot = item == null ? -1 : main.Body.QuickSlots.ToList().FindIndex(one => one.HasItem && ReferenceEquals(one.Item, item));
                row[belt ? "belt" : "stash"] = item == null ? null : new JObject
                {
                    ["item"] = item.Blueprint.AssetGuid, ["mark"] = item.Time.Ticks, ["count"] = item.Count, ["charges"] = item.Charges, ["identified"] = item.IsIdentified, ["beltSlot"] = slot, ["inASlot"] = item.HoldingSlot != null
                };
            }
            return row;
        }

        private static string WithoutClock(JObject state) { var copy = (JObject)state.DeepClone(); copy.Remove("clock"); return copy.ToString(Newtonsoft.Json.Formatting.None); }

        private void OwnTentacleTrace(bool manual = true)
        {
            tentacles.Own("trace hooks", () =>
            {
                TentacleTrace.Remove();
                if (TentacleTrace.HooksLeft != 0) throw new InvalidOperationException(TentacleTrace.HooksLeft + " trace hooks are still installed");
            });
            TentacleTrace.Install(Product(TentacleRuntime));
            object set = Product(TentacleRuntime).GetProperty("Blueprints", Any).GetValue(null, null);
            if (manual) ChooseManualEscape((BlueprintActivatableAbility)Member(set, "KeepStruggling"));
            Record["trace"] = TentacleTrace.Events;
        }

        private static JObject MountedSaveState(RiddenPair pair)
        {
            var stage = pair.Stage;
            var horse = pair.Horse;
            var area = stage.Fields.Single();
            if (OnUnit(horse, stage.Held)?.SourceAreaEffectId != area.UniqueId ||
                !horse.FreeformData.HasValue("KMG.BlackTentacles.tried.low"))
                throw new InvalidOperationException("The saved horse needs an active grip and a prior attempt.");
            long tried = ((long)horse.FreeformData["KMG.BlackTentacles.tried.high"] << 32) |
                (uint)horse.FreeformData["KMG.BlackTentacles.tried.low"];
            return new JObject
            {
                ["clock"] = Game.Instance.TimeController.GameTime.Ticks,
                ["rider"] = pair.Rider.UniqueId, ["horse"] = horse.UniqueId, ["field"] = area.UniqueId,
                ["grip"] = Generation(stage, area, horse), ["lastAttempt"] = tried,
                ["next"] = (long)TentacleTrace.Read(stage.State(area), "NextPulse")
            };
        }

        private IEnumerator<object> MountedPersistence(bool loaded)
        {
            var game = Game.Instance;
            game.IsPaused = true;
            var stage = SavedStage();
            var main = stage.Main;
            OwnTentacleTrace(manual: false);
            if (!loaded)
            {
                Record["ground"] = TentacleGround(main.Position, out stage.Centre, out stage.Away);
                main.Position = stage.Centre;
                main.Stats.HitPoints.BaseValue = 300;
                stage.Caster = game.EntityCreator.SpawnUnit(BlueprintRoot.Instance.DefaultPlayerCharacter,
                    stage.Centre + stage.Away * 10.5f, Quaternion.identity, game.State.LoadedAreaState.MainState);
                stage.Caster.Descriptor.CustomName = TentacleCast[0];
                stage.Caster.IsBrainActive = false;
                yield return Until("the caster to enter the area", () => stage.Caster.IsInState, 20);
                stage.Caster.Descriptor.Stats.Intelligence.BaseValue = 20;
                var wizard = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>("ba34257984f4c41408ce1dc2004e342e");
                Level(stage.Caster, wizard, null, 7);
                stage.Book = stage.Caster.Descriptor.DemandSpellbook(wizard);
                for (int raised = 0; stage.Book.CasterLevel < 7 && raised < 7; raised++) stage.Book.AddCasterLevel();
                Record["casterLevel"] = stage.Book.CasterLevel;
                stage.Book.AddKnown(4, stage.Spell, true);
                stage.Book.Rest();
                if (!stage.Book.Memorize(new AbilityData(stage.Spell, stage.Book)))
                    throw new InvalidOperationException("The mounted save fixture could not prepare Black Tentacles.");
                game.IsPaused = false;
                foreach (var wait in TentacleMounted(stage)) yield return wait;
                yield break;
            }

            if (!HeldClock.Holding || game.Player.IsInCombat || stage.Caster == null || main.Descriptor.Pet == null)
                throw new InvalidOperationException("The first frame of the mounted save was unavailable.");
            var pair = ObservePair(stage);
            var horse = pair.Horse = main.Descriptor.Pet;
            var facts = pair.Facts;
            facts["horse"] = horse.UniqueId;
            facts["horseBlueprint"] = horse.Blueprint.AssetGuid;
            facts["clockWasHeld"] = HeldClock.Holding;
            var saved = MountedSaveState(pair);
            facts["loadedHold"] = saved;
            long tried = (long)saved["lastAttempt"];
            ListenToPair(pair);
            TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
            TentacleTrace.FieldSeeds.Enqueue(Seed(10));
            HeldClock.Holding = false;
            yield return Running("KMC to restore the saved pair", () => pair.Attached, 12);
            if (!pair.Attached || horse.Descriptor.Master.Value != main || horse.IsInCombat ||
                horse.Blueprint.AssetGuid != "4016c7db400ab721ff125aef9e65e202")
                throw new InvalidOperationException("The loaded pair was not restored in exploration.");
            pair.Mark("restored");
            yield return Running("one mounted retry after loading", () => pair.Checks(horse).Length > 0, 15);
            yield return GameFrames(20);
            pair.Mark("after retry");
            var check = pair.Checks(horse).Single();
            double seconds = (double)check["gameSeconds"] - TimeSpan.FromTicks(tried).TotalSeconds;
            facts["retryAfter"] = seconds;
            Expect(pair.Attached && !game.Player.IsInCombat && !horse.IsInCombat && pair.Checks(main).Length == 0 &&
                seconds >= 5.999 && seconds < 7 && (int)check["Generation"] == (int)saved["grip"] &&
                (bool)check["resolved"] && (bool)check["Success"] && !(bool)check["Automatic"] &&
                OnUnit(horse, stage.Held) == null, "the mounted retry was early, late or for the wrong grip");
        }

        /// <summary>Leaves a live field in a peaceful area: one creature held, one that has broken free and stayed inside, the party outside.</summary>
        private IEnumerator<object> TentaclePersistSetup()
        {
            Game game = Game.Instance;
            TentacleStage stage = SavedStage();
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
            stage.Combat.Activate();
            SilenceOthers();
            Record["ground"] = TentacleGround(stage.Main.Position, out stage.Centre, out stage.Away);
            stage.Main.Position = stage.Centre + stage.Away * 9.5f;
            Vector3[] places = { stage.Centre + stage.Away * 10.5f, stage.Centre, stage.Centre - stage.Away * 1.8f, stage.Centre + Vector3.Cross(Vector3.up, stage.Away) * 5f };
            var cast = new List<UnitEntityData>();
            for (int i = 0; i < 4; i++)
            {
                UnitEntityData unit = game.EntityCreator.SpawnUnit(BlueprintRoot.Instance.DefaultPlayerCharacter, places[i], Quaternion.identity, game.State.LoadedAreaState.MainState);
                unit.Descriptor.CustomName = TentacleCast[i];
                unit.IsBrainActive = false;
                unit.Stats.HitPoints.BaseValue = 200;
                cast.Add(unit);
            }
            yield return Until("the characters to enter the area", () => cast.All(unit => unit.IsInState), 20);
            stage.Caster = cast[0];
            stage.Caster.Descriptor.Stats.Intelligence.BaseValue = 20;
            var wizard = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>("ba34257984f4c41408ce1dc2004e342e");
            Level(stage.Caster, wizard, null, 7);
            stage.Book = stage.Caster.Descriptor.DemandSpellbook(wizard);
            for (int raised = 0; stage.Book.CasterLevel < 7 && raised < 7; raised++) stage.Book.AddCasterLevel();
            stage.Book.AddKnown(4, stage.Spell, true);
            stage.Book.Rest();
            stage.Book.Memorize(new AbilityData(stage.Spell, stage.Book));
            OwnTentacleTrace();
            foreach (object wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;
            Expect(OnUnit(cast[1], stage.Held) != null && OnUnit(cast[2], stage.Held) != null, "the fixture needs both creatures held");
            TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
            UnitUseAbility escape = ClickBreakFree(stage, cast[2]);
            yield return Until("the escape", () => escape == null || escape.IsFinished, 20);
            yield return GameFrames(5);
            // One creature is held by the tentacles and by one of this mod's summoned monsters, whose grapples end when a game is loaded.
            BlueprintUnit kind = ResourcesLibrary.GetBlueprints<BlueprintUnit>().Where(value => value != null && value.name.StartsWith("KMG_", StringComparison.Ordinal) && value.name.IndexOf("Crocodile", StringComparison.Ordinal) >= 0)
                .OrderBy(value => value.name.Length).ThenBy(value => value.AssetGuid, StringComparer.Ordinal).First();
            UnitEntityData monster = Rulebook.Trigger(new RuleSummonUnit(stage.Caster, kind, cast[3].Position + Vector3.Cross(Vector3.up, stage.Away) * 2.6f, new Rounds(50), 5)).SummonedUnit;
            monster.IsBrainActive = false;
            monster.Stats.AdditionalCMD.BaseValue += 200;
            monster.Stats.HitPoints.BaseValue = 500;
            yield return Until("the summoned monster", () => monster.IsInState, 15);
            Record["summon"] = monster.Blueprint.name;
            monster.Position = cast[3].Position + Vector3.Cross(Vector3.up, stage.Away) * 1.3f; // in reach of its bite, or the engine ends the grapple at once
            yield return GameFrames(3);
            Record["grip"] = MonsterGrapples(monster, cast[3], stage.Spell);
            // And it has just failed to break free, so it has to wait also in the loaded games.
            TentacleTrace.EscapeSeeds.Enqueue(Seed(2));
            UnitUseAbility failed = ClickBreakFree(stage, cast[3]);
            yield return Until("the failed escape", () => failed == null || failed.IsFinished, 20);
            // Keep opposite choices across the save. The second actor's last attempt also
            // has to survive, so its enabled switch cannot grant an extra immediate check.
            cast[1].Descriptor.ActivatableAbilities.Enumerable.Single(a => a.Blueprint == stage.Keep).IsOn = false;
            cast[3].Descriptor.ActivatableAbilities.Enumerable.Single(a => a.Blueprint == stage.Keep).IsOn = true;
            stage.Book.Rest(); // the spell stands prepared again for the loaded games
            // Two kinds of scroll the player keeps: one on the main character's belt and two in the common inventory. The belt has to
            // be a party member's: the game writes the party and its bag into one file, and creatures of the area into another. The
            // main character takes one level of wizard, so it can read the scroll.
            OneLevel(stage.Main, wizard);
            Record["reader"] = new JObject { ["characterLevel"] = stage.Main.Descriptor.Progression.CharacterLevel, ["wizardLevel"] = stage.Main.Descriptor.Progression.GetClassLevel(wizard), ["hitPoints"] = stage.Main.HPLeft };
            Expect(stage.Main.Descriptor.Progression.GetClassLevel(wizard) == 1, "the fixture needs a party member who can read the scroll");
            var scroll = (Kingmaker.Blueprints.Items.Equipment.BlueprintItemEquipmentUsable)Member(Product(TentacleRuntime).GetProperty("Blueprints", Any).GetValue(null, null), "Scroll");
            foreach (TimeSpan mark in new[] { BeltMark, StashMark })
            {
                var kept = new Kingmaker.Items.ItemEntityUsable(scroll);
                kept.Identify();
                game.Player.Inventory.Add(kept, true);
                kept.Time = mark;
                if (mark == BeltMark) stage.Main.Body.QuickSlots.First(slot => !slot.HasItem).InsertItem(kept);
                else kept.IncrementCount(1);
            }
            yield return GameFrames(5);
            JObject state = TentacleState(stage);
            Record["persistence"] = state;
            tentacleSaved = state;
            CheckEscapeChoices(state, "before saving");
            Expect((bool)state["units"]["Tentacle Twice"]["held"] && (bool)state["units"]["Tentacle Twice"]["monster"] && (int)state["units"]["Tentacle Wizard"]["spellsReady"] > 0, "the fixture needs a creature held twice, and a prepared spell");
            Expect((bool)state["units"]["Tentacle Captive"]["mayTry"] && !(bool)state["units"]["Tentacle Twice"]["mayTry"] && state["units"]["Tentacle Twice"]["lastAttempt"].Type == JTokenType.Integer, "the fixture needs one creature that may try to escape and one that has just failed");
            Expect(stage.Fields.Length == 1 && OnUnit(cast[1], stage.Held) != null && OnUnit(cast[2], stage.Held) == null, "the fixture needs one held and one escaped creature");
            Expect((int?)state["scrolls"]["belt"]?["beltSlot"] >= 0 && (int?)state["scrolls"]["belt"]?["count"] == 1 && (int?)state["scrolls"]["stash"]?["count"] == 2 && !(bool)state["scrolls"]["stash"]["inASlot"], "the fixture needs one scroll on the belt and two in the inventory");
            Expect(!game.Player.IsInCombat && game.SaveManager.IsSaveAllowed(), "the game does not allow a save here");
            game.IsPaused = true;
        }

        /// <summary>One more level for a character that may already have some, by the game's own controller.</summary>
        private static void OneLevel(UnitEntityData unit, BlueprintCharacterClass characterClass)
        {
            LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null,
                unit.Descriptor.Progression.CharacterLevel == 0 ? LevelUpState.CharBuildMode.CharGen : LevelUpState.CharBuildMode.LevelUp);
            try
            {
                if (!controller.SelectClass(characterClass, false)) throw new InvalidOperationException("the level-up controller refused " + characterClass.name);
                controller.ApplyClassMechanics();
                typeof(LevelUpController).GetMethod("ApplyLevelup", Any).Invoke(controller, new object[] { unit.Descriptor });
            }
            finally { controller.Cancel(); }
        }

        private void CheckEscapeChoices(JToken state, string when)
        {
            var optedOut = state["units"]["Tentacle Captive"];
            var armed = state["units"]["Tentacle Twice"];
            Expect((bool?)optedOut["autoEscape"] == false && !(bool)optedOut["autoEffect"] &&
                (bool?)armed["autoEscape"] == true && (bool)armed["autoEffect"],
                "the two escape choices were not distinct " + when);
        }

        /// <summary>The same session right after the save: nothing about the field, the hold or the escaped creature has changed.</summary>
        private IEnumerator<object> TentaclePersistAfterSave()
        {
            TentacleStage stage = SavedStage();
            JObject state = TentacleState(stage);
            Record["persistence"] = state;
            Record["before"] = tentacleSaved;
            Expect(tentacleSaved != null && WithoutClock(state) == WithoutClock(tentacleSaved), "the save changed the live field");
            OwnTentacleTrace();
            TentacleTrace.FieldSeeds.Enqueue(Seed(11));
            int dice = TraceCount("field-die", null);
            yield return Until("the next round after the save", () => TraceCount("field-die", null) > dice, 20);
            yield return GameFrames(5);
            Record["afterTheNextRound"] = TentacleState(stage);
            Expect(TraceCount("tighten", CastMember(1)) == 1 && TraceCount("grab", CastMember(2)) == 1, "the next round after the save did not keep one creature and catch the other");
        }

        /// <summary>A fresh process. The field goes on from the save: its die serves a true entry, then one new round, then its own deadline.</summary>
        private IEnumerator<object> TentaclePersistLoaded()
        {
            Game.Instance.IsPaused = true;
            TentacleStage stage = SavedStage();
            OwnTentacleTrace();
            Record["persistence"] = TentacleState(stage);
            Expect(stage.Fields.Length == 1, "the field is not in the loaded game");
            if (stage.Fields.Length != 1) yield break;
            CheckEscapeChoices(Record["persistence"], "after loading");
            bool open = (bool)ProductStatic(TentacleAccess_, "Open");
            Record["openForNewCasts"] = open;
            Expect(open == (Id("expect") == "on"), "the spell's setting did not apply after the restart");
            Expect(new AbilityData(stage.Spell, stage.Caster.Descriptor.Spellbooks.First()).IsAvailableForCast == open, "a new cast does not follow the setting");
            var checker = (Kingmaker.UnitLogic.Abilities.Components.Base.IAbilityCasterChecker)stage.Spell.ComponentsArray.First(value => value.GetType().Name == "BlackTentaclesAccessChecker");
            Expect(checker.CorrectCaster(stage.Caster) == open, "the spell's own gate does not follow the setting");
            AreaEffectEntityData area = stage.Fields[0];
            object field = stage.State(area);
            int round = (int)TentacleTrace.Read(field, "Round"), die = (int)TentacleTrace.Read(field, "Die");
            long next = (long)TentacleTrace.Read(field, "NextPulse"), deadline = (long)TentacleTrace.Read(field, "Deadline");
            UnitEntityData captive = CastMember(1), runaway = CastMember(2);
            TentacleTrace.FieldSeeds.Enqueue(Seed(12));
            yield return GameFrames(10);
            Record["afterTenFrames"] = TentacleState(stage);
            CheckEscapeChoices(Record["afterTenFrames"], "ten frames after loading");
            Expect(TraceCount("break-free", CastMember(3)) == 0 && TraceCount("break-free", captive) == 0,
                "loading granted an extra attempt");
            Expect(TentacleTrace.Events.Count(value => (string)value["event"] == "check") == 0, "loading brought an attack");
            stage.Main.Position = area.View.transform.position + Vector3.right * 1.5f;
            yield return Until("the party member to enter", () => TraceCount("check", stage.Main) > 0, 5);
            JToken entry = TentacleTrace.Events.First(value => (string)value["event"] == "check");
            Record["entry"] = entry;
            Expect((int)entry["dieUsed"] == die && (int)entry["round"] == round && TraceCount("field-die", null) == 0 && TraceCount("check", captive) == 0 && TraceCount("check", runaway) == 0,
                "an entry after loading did not meet the saved die alone");
            yield return Until("the next round", () => TraceCount("field-die", null) > 0, 15);
            yield return GameFrames(5);
            JToken roll = TentacleTrace.Events.First(value => (string)value["event"] == "field-die");
            Record["nextRound"] = new JObject { ["die"] = roll["natural"], ["msAfterItsTime"] = Math.Round((double)roll["gameSeconds"] * 1000 - next / 10000.0), ["round"] = (int)TentacleTrace.Read(field, "Round"),
                ["captive"] = TraceCount("tighten", captive), ["runaway"] = TraceCount("check", runaway) };
            Expect(TraceCount("field-die", null) == 1 && (int)Record["nextRound"]["round"] == round + 1 && TraceCount("tighten", captive) == 1 && TraceCount("check", runaway) == 1, "the first round after loading was not one ordinary round");
            yield return Until("the field's own end", () => stage.Fields.Length == 0, 60);
            Record["end"] = new JObject { ["msAfterTheDeadline"] = Math.Round((Game.Instance.TimeController.GameTime.Ticks - deadline) / 10000.0), ["dice"] = TraceCount("field-die", null), ["captiveHeld"] = OnUnit(captive, stage.Held) != null,
                ["captiveTerrain"] = OnUnit(captive, stage.Terrain) != null, ["dismissLeft"] = stage.Caster.Descriptor.Abilities.GetAbility(stage.Dismiss) != null };
            Expect((int)Record["end"]["dice"] == 6 - round && (double)Record["end"]["msAfterTheDeadline"] >= 0 && (double)Record["end"]["msAfterTheDeadline"] < 200 && !(bool)Record["end"]["captiveHeld"] &&
                !(bool)Record["end"]["captiveTerrain"] && !(bool)Record["end"]["dismissLeft"], "the loaded field did not live exactly to its own deadline, or left something");
        }

        /// <summary>The same save: the party really leaves and comes back, once while the field lasts and once after it should have ended.</summary>
        private IEnumerator<object> TentaclePersistTravel()
        {
            Game game = Game.Instance;
            TentacleStage stage = SavedStage();
            OwnTentacleTrace();
            Expect(stage.Fields.Length == 1, "the field is not in the loaded game");
            if (stage.Fields.Length != 1) yield break;
            BlueprintAreaEnterPoint home = ResourcesLibrary.GetBlueprints<BlueprintAreaEnterPoint>().Where(value => value.Area == game.CurrentlyLoadedArea && value.GetType() == typeof(BlueprintAreaEnterPoint)).OrderBy(value => value.AssetGuid, StringComparer.Ordinal).First();
            BlueprintAreaEnterPoint away = Blueprint<Kingmaker.Globalmap.Blueprints.BlueprintLocation>("away").AreaEntrance;
            string id = stage.Fields[0].UniqueId;
            long deadline = (long)TentacleTrace.Read(stage.State(stage.Fields[0]), "Deadline");
            var journeys = new JArray();
            Record["journeys"] = journeys;
            foreach (bool late in new[] { false, true })
            {
                var journey = new JObject { ["late"] = late, ["before"] = TentacleState(stage) };
                journeys.Add(journey);
                foreach (BlueprintAreaEnterPoint goal in new[] { away, home })
                {
                    game.LoadArea(goal, AutoSaveMode.None);
                    yield return Until("the journey to " + goal.name, () => !LoadingProcess.Instance.IsLoadingInProcess && game.CurrentlyLoadedArea == goal.Area, 150);
                    if (ReferenceEquals(goal, away))
                    {
                        journey["fieldsElsewhere"] = stage.Fields.Length;
                        journey["viewsElsewhere"] = (int)ProductStatic(TentacleViews, "OpenCount");
                        if (late) game.AdvanceGameTime(TimeSpan.FromSeconds(60));
                    }
                }
                int events = TentacleTrace.Events.Count;
                long arrived = game.TimeController.GameTime.Ticks;
                yield return GameFrames(5);
                stage.Caster = CastMember(0);
                JObject state = TentacleState(stage);
                journey["after"] = state;
                JToken[] seen = TentacleTrace.Events.Skip(events).ToArray();
                journey["attacksOnArrival"] = seen.Count(value => (string)value["event"] == "check");
                journey["diceOnArrival"] = seen.Count(value => (string)value["event"] == "field-die");
                UnitEntityData captive = CastMember(1);
                if (!late && arrived < deadline)
                    Expect(stage.Fields.Length == 1 && stage.Fields[0].UniqueId == id && (int)journey["attacksOnArrival"] == 0 && OnUnit(captive, stage.Held) != null && (long)state["fields"][0]["deadline"] == deadline,
                        "the field did not simply go on after the journey");
                else
                {
                    yield return GameFrames(10);
                    Expect(stage.Fields.Length == 0 && (int)journey["attacksOnArrival"] == 0 && OnUnit(captive, stage.Held) == null && OnUnit(captive, stage.Terrain) == null && captive.Descriptor.Abilities.GetAbility(stage.BreakFree) == null &&
                        (int)ProductStatic(TentacleViews, "OpenCount") == 0, "a field that should have ended came back, or left something");
                }
            }
            Expect((int)journeys[0]["fieldsElsewhere"] == 0 && (int)journeys[0]["viewsElsewhere"] == 0, "the field followed the party");
        }
    }
}
