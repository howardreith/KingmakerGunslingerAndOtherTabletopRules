using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Loot;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Keeps the game clock still from the start of the process until a scene lets it go, so that a loaded game can be looked at
    /// before any game time has passed. Everything else of the frame runs as usual.
    /// </summary>
    internal static class HeldClock
    {
        internal const string Condition = "holdClockUntilObserved";
        internal static bool Holding;

        internal static void Install(HarmonyInstance harmony)
        {
            harmony.Patch(typeof(TimeController).GetMethod("Tick", BindingFlags.Instance | BindingFlags.Public), new HarmonyMethod(typeof(HeldClock).GetMethod("Before", BindingFlags.Static | BindingFlags.NonPublic)));
            Holding = true;
        }

        private static bool Before() { return !Holding; }
    }

    internal sealed partial class DeedLifecycleProbe
    {
        private const string TentacleKeys = "KMG.BlackTentacles.";

        private UnitEntityData[] SavedCast(TentacleStage stage) { return TentacleCast.Select((name, index) => CastMember(index)).Concat(new[] { stage.Main }).ToArray(); }

        /// <summary>
        /// The field as the game wrote it: read from the save file itself, not from the running game. Names are the spell's own
        /// keys; creatures are named by their part in this scene. Nothing else of the save leaves this method.
        /// </summary>
        private JObject WrittenState(TentacleStage stage, string label)
        {
            string path = Directory.GetFiles(Game.Instance.SaveManager.SavePath, "*_" + label + ".zks").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (path == null) throw new InvalidOperationException("the save " + label + " was not found");
            SaveInfo info = Game.Instance.SaveManager.LoadZipSave(path);
            var zip = (IEnumerable)info.Saver.GetType().GetProperty("ZipFile", Any).GetValue(info.Saver, null);
            UnitEntityData[] cast = SavedCast(stage);
            var found = new JObject { ["fields"] = new JArray(), ["holds"] = new JArray(), ["clock"] = null };
            foreach (object entry in zip)
            {
                string name = (string)entry.GetType().GetProperty("FileName").GetValue(entry, null);
                if (!name.EndsWith(".json", StringComparison.Ordinal)) continue;
                string text;
                using (var reader = new StreamReader((Stream)entry.GetType().GetMethod("OpenReader", Type.EmptyTypes).Invoke(entry, null))) text = reader.ReadToEnd();
                if (name != "player.json" && text.IndexOf(TentacleKeys + "schema", StringComparison.Ordinal) < 0 && text.IndexOf(stage.Held.AssetGuid, StringComparison.Ordinal) < 0) continue;
                JToken root;
                using (var json = new JsonTextReader(new StringReader(text)) { DateParseHandling = DateParseHandling.None }) root = JToken.ReadFrom(json);
                if (name == "player.json") { found["clock"] = TimeSpan.Parse((string)root["GameTime"], System.Globalization.CultureInfo.InvariantCulture).Ticks; continue; }
                JObject[] parts = ((JContainer)root).DescendantsAndSelf().OfType<JObject>().ToArray();
                // The game writes this dictionary as a list of pairs.
                foreach (JObject area in parts.Where(value => value["FreeformData"] is JObject && value["FreeformData"]["m_Data"] is JArray &&
                    value["FreeformData"]["m_Data"].Any(pair => (string)pair["Key"] == TentacleKeys + "schema")))
                {
                    Dictionary<string, int> data = area["FreeformData"]["m_Data"].ToDictionary(pair => (string)pair["Key"], pair => (int)pair["Value"]);
                    Func<string, int> number = key => { int value; return data.TryGetValue(TentacleKeys + key, out value) ? value : 0; };
                    Func<string, long> whole = key => ((long)number(key + ".high") << 32) | (uint)number(key + ".low");
                    ((JArray)found["fields"]).Add(new JObject
                    {
                        ["id"] = area["UniqueId"], ["casterLevel"] = number("level"), ["cast"] = whole("cast"), ["deadline"] = whole("deadline"), ["next"] = whole("next"), ["round"] = number("round") - 1, ["die"] = number("die"),
                        ["holds"] = new JArray(cast.Select(unit => (object)(unit == null ? 0 : number("hold." + unit.UniqueId))).ToArray()),
                        ["residents"] = new JArray(cast.Select(unit => (object)(unit != null && number("in." + unit.UniqueId) == 1)).ToArray())
                    });
                }
                foreach (JObject buff in parts.Where(value => value["SourceAreaEffectId"] != null && value["SourceAreaEffectId"].Type == JTokenType.String && (string)value["Blueprint"] == stage.Held.AssetGuid))
                    ((JArray)found["holds"]).Add(new JObject { ["field"] = buff["SourceAreaEffectId"] });
            }
            return found;
        }

        /// <summary>The part of the live state that a save must hold, in the written form's own shape.</summary>
        private JObject AsWritten(TentacleStage stage)
        {
            UnitEntityData[] cast = SavedCast(stage);
            return new JObject
            {
                ["clock"] = Game.Instance.TimeController.GameTime.Ticks,
                ["fields"] = new JArray(stage.Fields.Select(area =>
                {
                    object state = stage.State(area);
                    MethodInfo resident = state.GetType().GetMethod("IsResident", Any);
                    return (object)new JObject
                    {
                        ["id"] = area.UniqueId, ["casterLevel"] = (int)TentacleTrace.Read(state, "CasterLevel"), ["cast"] = (long)TentacleTrace.Read(state, "CastAt"), ["deadline"] = (long)TentacleTrace.Read(state, "Deadline"),
                        ["next"] = (long)TentacleTrace.Read(state, "NextPulse"), ["round"] = (int)TentacleTrace.Read(state, "Round"), ["die"] = (int)TentacleTrace.Read(state, "Die"),
                        ["holds"] = new JArray(cast.Select(unit => (object)(unit == null ? 0 : Generation(stage, area, unit))).ToArray()),
                        ["residents"] = new JArray(cast.Select(unit => (object)(unit != null && (bool)resident.Invoke(state, new object[] { unit.UniqueId }))).ToArray())
                    };
                }).ToArray()),
                ["holds"] = new JArray(Game.Instance.State.Units.Where(unit => unit != null).SelectMany(unit => unit.Buffs.Enumerable.Where(buff => ReferenceEquals(buff.Blueprint, stage.Held)))
                    .Select(buff => (object)new JObject { ["field"] = buff.SourceAreaEffectId }).ToArray())
            };
        }

        // Beside the disposable saves of this session, for its later launches.
        private static string StateFile(string label) { return Path.Combine(Game.Instance.SaveManager.SavePath, "kmg-state-" + label + ".json"); }

        /// <summary>R6-F11. In the saving session: the file against the running game. In a fresh process: the file against the first frame, before game time moves.</summary>
        private IEnumerator<object> TentaclePersistWritten()
        {
            TentacleStage stage = SavedStage();
            string save = Id("save");
            bool loaded = Id("expect") == "loaded";
            JObject written = WrittenState(stage, save), live = AsWritten(stage), now = TentacleState(stage);
            Record["written"] = written;
            Record["live"] = live;
            Record["state"] = now;
            Record["clockWasHeld"] = HeldClock.Holding;
            Expect(((JArray)written["fields"]).Count == 1, "the file does not hold exactly one field");
            foreach (string part in new[] { "fields", "holds" }) Expect(JToken.DeepEquals(written[part], live[part]), "the file and the " + (loaded ? "first frame after loading" : "running game") + " differ in: " + part);
            if (!loaded) File.WriteAllText(StateFile(save), now.ToString(Formatting.None));
            else
            {
                Expect(HeldClock.Holding && (long)written["clock"] == (long)live["clock"], "game time had already moved at the first look");
                JObject before = JObject.Parse(File.ReadAllText(StateFile(save)));
                Record["stateBeforeTheSave"] = before;
                // A summoned monster's own grapple is released by this mod's standing rule for loaded games. The tentacles' hold is not.
                JToken twice = now["units"]["Tentacle Twice"], twiceBefore = before["units"]["Tentacle Twice"];
                Record["summonsGrapple"] = new JObject { ["beforeTheSave"] = twiceBefore["monster"], ["afterLoading"] = twice["monster"], ["tentaclesHold"] = twice["held"] };
                if (save == "bt1") Expect((bool)twiceBefore["monster"] && !(bool)twice["monster"] && (bool)twice["held"], "the reset of summoned grapples also released the tentacles, or did not happen");
                var first = (JObject)now.DeepClone();
                foreach (JObject state in new[] { first, before }) foreach (string part in new[] { "monster", "buffs" }) ((JObject)state["units"]["Tentacle Twice"]).Remove(part);
                Expect(first.ToString(Formatting.None) == before.ToString(Formatting.None), "the first frame after loading is not the state that was saved");
            }
            HeldClock.Holding = false;
            yield break;
        }

        /// <summary>A field with nobody in it, saved: only the area itself can remember its die and its time.</summary>
        private IEnumerator<object> TentaclePersistEmpty()
        {
            Game game = Game.Instance;
            TentacleStage stage = SavedStage();
            OwnTentacleTrace();
            foreach (AreaEffectEntityData area in stage.Fields) area.ForceEnd();
            yield return Until("the old field's end", () => { game.IsPaused = false; return stage.Fields.Length == 0; }, 15);
            Record["ground"] = TentacleGround(stage.Main.Position, out stage.Centre, out stage.Away);
            Vector3 far = stage.Centre - stage.Away * 13f;
            foreach (UnitEntityData unit in SavedCast(stage)) if (unit != null) unit.Position = far;
            // The area's own people wander about.
            foreach (UnitEntityData unit in game.State.Units.Where(value => value != null && value.IsInGame && Vector3.Distance(value.Position, stage.Centre) < 12f).ToArray()) { unit.Commands.InterruptAll(); unit.Position = far; }
            yield return GameFrames(5);
            Conjure(stage, stage.Caster, stage.Centre, 14);
            yield return GameFrames(5);
            JObject state = TentacleState(stage);
            Record["persistence"] = state;
            Expect(stage.Fields.Length == 1 && (int)state["fields"][0]["die"] == 14 && TraceCount("check", null) == 0, "the fixture needs an empty field with a die of 14");
            game.IsPaused = true;
        }

        private IEnumerator<object> TentaclePersistEmptyLoaded()
        {
            Game game = Game.Instance;
            TentacleStage stage = SavedStage();
            OwnTentacleTrace();
            AreaEffectEntityData area = stage.Fields.Single();
            long deadline = (long)TentacleTrace.Read(stage.State(area), "Deadline");
            stage.Main.Position = area.View.transform.position;
            yield return Until("the first entrant", () => { game.IsPaused = false; return TraceCount("check", stage.Main) > 0; }, 5);
            JToken entry = TentacleTrace.Events.First(value => (string)value["event"] == "check");
            Record["entry"] = entry;
            Expect((int)entry["dieUsed"] == 14 && TraceCount("field-die", null) == 0, "the first entrant after loading did not meet the empty field's saved die");
            yield return Until("the field's own end", () => { game.IsPaused = false; return stage.Fields.Length == 0; }, 60);
            Record["endedAfterDeadlineMs"] = Math.Round((game.TimeController.GameTime.Ticks - deadline) / 10000.0);
            Expect((double)Record["endedAfterDeadlineMs"] >= 0 && (double)Record["endedAfterDeadlineMs"] < 200, "the empty field did not keep its deadline");
        }

        /// <summary>A field ended for good by a dispel stays away when the party comes back.</summary>
        private IEnumerator<object> TentaclePersistDispelled()
        {
            Game game = Game.Instance;
            TentacleStage stage = SavedStage();
            OwnTentacleTrace();
            AreaEffectEntityData area = stage.Fields.Single();
            string id = area.UniqueId;
            UnityEngine.Random.InitState(Seed(20));
            var dispel = new RuleDispelMagic(stage.Caster, stage.Caster, area, RuleDispelMagic.CheckType.CasterLevel, StatType.Unknown);
            Rulebook.Trigger(dispel);
            yield return Until("the field's end", () => { game.IsPaused = false; return stage.Fields.Length == 0; }, 10);
            BlueprintAreaEnterPoint home = ResourcesLibrary.GetBlueprints<BlueprintAreaEnterPoint>().Where(value => value.Area == game.CurrentlyLoadedArea && value.GetType() == typeof(BlueprintAreaEnterPoint)).OrderBy(value => value.AssetGuid, StringComparer.Ordinal).First();
            BlueprintAreaEnterPoint away = Blueprint<Kingmaker.Globalmap.Blueprints.BlueprintLocation>("away").AreaEntrance;
            foreach (BlueprintAreaEnterPoint goal in new[] { away, home })
            {
                game.LoadArea(goal, AutoSaveMode.None);
                yield return Until("the journey to " + goal.name, () => !LoadingProcess.Instance.IsLoadingInProcess && game.CurrentlyLoadedArea == goal.Area, 150);
            }
            yield return GameFrames(20);
            UnitEntityData captive = CastMember(1);
            var back = new JObject
            {
                ["dispelled"] = dispel.Success, ["fields"] = stage.Fields.Length, ["views"] = (int)ProductStatic(TentacleViews, "OpenCount"), ["captiveHeld"] = OnUnit(captive, stage.Held) != null,
                ["captiveSlowed"] = OnUnit(captive, stage.Terrain) != null, ["attacks"] = TraceCount("check", null), ["theSameAreaIsBack"] = game.State.AreaEffects[id] != null
            };
            Record["afterTheReturn"] = back;
            Expect(dispel.Success && (int)back["fields"] == 0 && (int)back["views"] == 0 && !(bool)back["captiveHeld"] && !(bool)back["captiveSlowed"] && (int)back["attacks"] == 0 && !(bool)back["theSameAreaIsBack"], "a dispelled field came back with the area");
        }

        // ---- R6-F10: the same book, belt and scroll while the spell is off, and again when it is on -------------------------------

        private IEnumerator<object> TentaclePersistRoutes()
        {
            Game game = Game.Instance;
            TentacleStage stage = SavedStage();
            OwnTentacleTrace();
            bool on = Id("expect") == "on";
            var row = new JObject { ["spellIsOn"] = on };
            Record["routes"] = row;
            Expect((bool)ProductStatic(TentacleAccess_, "Open") == on, "the spell's setting did not apply after the restart");
            scrollRows = row;
            scrollStarted = true;
            scrollSilenced = new List<UnitEntityData>();
            scrollCasts = new ScrollCastObserver();
            EventBus.Subscribe(scrollCasts);
            scrollCastsSubscribed = true;
            ScrollObserversLive++;
            ScrollIntakeRosters = RosterText();
            scrollIntakeBuffs = game.State.Units.Where(unit => unit != null).Distinct().ToDictionary(unit => unit, BuffState);
            var scroll = (BlueprintItemEquipmentUsable)Member(Product(TentacleRuntime).GetProperty("Blueprints", Any).GetValue(null, null), "Scroll");
            UnitEntityData captive = CastMember(1), wizard = stage.Caster;
            AreaEffectEntityData saved = stage.Fields.Single();
            stage.Centre = saved.View.transform.position;

            // While the spell is off, the field of the save is served as before: a paid escape, then its caster's dismissal.
            if (!on)
            {
                var served = new JObject();
                row["savedField"] = served;
                TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
                captive.JoinCombat();
                ClearCooldowns(captive);
                UnitUseAbility escape = ClickBreakFree(stage, captive);
                // No enemy is near, so the engine would end this fight after three seconds and take back what actions cost.
                yield return Until("the escape", () => { game.IsPaused = false; if (!escape.IsFinished && !captive.IsInCombat) captive.JoinCombat(); return escape.IsFinished; }, 20);
                served["escape"] = new JObject { ["attempts"] = TraceCount("break-free", captive), ["inCombat"] = captive.IsInCombat, ["free"] = OnUnit(captive, stage.Held) == null, ["standardCooldown"] = Math.Round(captive.CombatState.Cooldown.StandardAction, 2) };
                yield return GameFrames(5);
                captive.CombatState.LeaveCombat();
                ClearCooldowns(wizard);
                Vector3 point = Enumerable.Range(0, 16).Select(i => stage.Centre + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * 4f).First(place => !Kingmaker.Designers.GameHelper.GetTargetsAround(place, 0.5f, false).Any());
                var dismiss = new UnitUseAbility(new AbilityData(wizard.Descriptor.Abilities.GetAbility(stage.Dismiss)), new TargetWrapper(point));
                wizard.Commands.Run(dismiss);
                yield return Until("the dismissal", () => { game.IsPaused = false; return dismiss.IsFinished && (dismiss.ExecutionProcess == null || dismiss.ExecutionProcess.IsEnded); }, 20);
                yield return GameFrames(5);
                served["dismissal"] = new JObject { ["result"] = dismiss.Result.ToString(), ["fields"] = stage.Fields.Length };
                Expect((int)served["escape"]["attempts"] == 1 && (bool)served["escape"]["free"] && (double)served["escape"]["standardCooldown"] > 0 && dismiss.Result == UnitCommand.ResultType.Success && stage.Fields.Length == 0,
                    "while the spell is off, a saved field was not served as before");
            }
            else foreach (object wait in ClearField(stage)) yield return wait;
            game.IsPaused = false;

            // The prepared spell: its own slot, pressed as the player presses it, then the order itself.
            var prepared = new JObject();
            row["preparedSpell"] = prepared;
            Spellbook book = wizard.Descriptor.Spellbooks.First();
            SpellSlot slot = book.GetMemorizedSpells(4).FirstOrDefault(value => value.Available && value.Spell != null && ReferenceEquals(value.Spell.Blueprint, stage.Spell));
            prepared["stillPrepared"] = slot != null;
            prepared["stillKnown"] = book.IsKnown(stage.Spell);
            Expect(slot != null && (bool)prepared["stillKnown"], "the save lost the prepared spell");
            if (slot == null) yield break;
            MechanicActionBarSlot button = new MechanicActionBarSlotMemorizedSpell { SpellSlot = slot, Unit = wizard };
            game.SelectedAbilityHandler.DropAbility();
            ClearCooldowns(wizard);
            prepared["buttonActive"] = button.IsPossibleActive;
            button.OnClick();
            prepared["aimingAfterTheClick"] = game.SelectedAbilityHandler.Ability != null;
            game.SelectedAbilityHandler.DropAbility();
            game.ClickEventsController.ClearPointerMode();
            var order = new UnitUseAbility(slot.Spell, new TargetWrapper(stage.Centre));
            wizard.Commands.Run(order);
            yield return Until("the order to cast", () => { game.IsPaused = false; return order.IsFinished && (order.ExecutionProcess == null || order.ExecutionProcess.IsEnded); }, 20);
            yield return GameSeconds(0.5);
            prepared["order"] = order.Result.ToString();
            prepared["fields"] = stage.Fields.Length;
            prepared["slotSpent"] = !slot.Available;
            Expect((bool)prepared["buttonActive"] == on && (bool)prepared["aimingAfterTheClick"] == on && (int)prepared["fields"] == (on ? 1 : 0) && (bool)prepared["slotSpent"] == on, "the prepared spell did not follow the setting");
            if (stage.Fields.Length > 0) foreach (object wait in ClearField(stage)) yield return wait;

            // The scroll on the belt, and one copied into the book.
            foreach (object wait in ScrollFromBelt(stage, scroll, wizard, "belt", row)) yield return wait;
            Expect((bool)row["belt"]["slotClicked"] == on && (int)row["belt"]["fields"] == (on ? 1 : 0) && (int)row["belt"]["scrollsSpent"] == (on ? 1 : 0), "the scroll on the belt did not follow the setting");
            if (stage.Fields.Length > 0) foreach (object wait in ClearField(stage)) yield return wait;
            BlueprintRace human = game.BlueprintRoot.Progression.CharacterRaces.First(race => race.name == "HumanRace");
            BlueprintCharacterClass wizardClass = ClassNamed("WizardClass");
            UnitEntityData scribe = ScrollPartyMember("Tentacle Scribe", stage.Centre + Vector3.right * 9f, human, Gender.Male, wizardClass, Alignment.TrueNeutral, value => value.Descriptor.Stats.Intelligence.BaseValue = 18);
            ScrollLevel(scribe, wizardClass, 9, null, null);
            yield return GameSeconds(0.5);
            foreach (object wait in ScrollFromInventory(stage, scroll, scribe, "copy", "CopyItem", row)) yield return wait;
            row["copy"]["known"] = scribe.Descriptor.DemandSpellbook(wizardClass).IsKnown(stage.Spell);
            Expect((bool)row["copy"]["known"] == on && (int)row["copy"]["scrollsSpent"] == (on ? 1 : 0), "copying the scroll did not follow the setting");
        }

        // ---- R6-F3: the supplier's one batch, by real purchases across saves and the setting ---------------------------------------

        private IEnumerator<object> TentacleMarket()
        {
            Game game = Game.Instance;
            TentacleStage stage = SavedStage();
            string phase = Id("phase");
            bool on = (bool)ProductStatic(TentacleAccess_, "Open");
            var row = new JObject { ["phase"] = phase, ["spellIsOn"] = on };
            Record["market"] = row;
            Expect(on == (Id("expect") == "on"), "the spell's setting did not apply after the restart");
            var scroll = (BlueprintItemEquipmentUsable)Member(Product(TentacleRuntime).GetProperty("Blueprints", Any).GetValue(null, null), "Scroll");
            BlueprintSharedVendorTable table = ResourcesLibrary.TryGetBlueprint<BlueprintSharedVendorTable>("5450d563aab78134196ee9a932e88671");
            // The seller is a fixture; its goods are the game's own shared supplier, which lives in the save.
            // It is of a blueprint the next process knows too, and leaves before the save.
            UnitEntityData seller = game.EntityCreator.SpawnUnit(Kingmaker.Blueprints.Root.BlueprintRoot.Instance.DefaultPlayerCharacter, stage.Main.Position + Vector3.right * 2f, Quaternion.identity, game.State.LoadedAreaState.MainState);
            yield return Until("the seller", () => { game.IsPaused = false; return seller.IsInState; }, 15);
            seller.Descriptor.Ensure<UnitPartVendor>().SetSharedInventory(table);
            Func<ItemsCollection> goods = () => game.Player.SharedVendorTables.GetTable(table);
            Func<int> stock = () => goods().Where(item => ReferenceEquals(item.Blueprint, scroll)).Sum(item => item.Count);
            Func<int> others = () => goods().Where(item => !ReferenceEquals(item.Blueprint, scroll)).Sum(item => item.Count);
            var visits = new JArray();
            row["visits"] = visits;
            Action<int> visit = buy =>
            {
                int before = others(), owned = Held(scroll);
                if (buy > 0) game.Player.GainMoney(50000);
                long money = game.Player.Money;
                game.Vendor.BeginTrading(seller);
                int shown = stock();
                if (buy > 0)
                {
                    game.Vendor.AddForBuy(goods().First(item => ReferenceEquals(item.Blueprint, scroll)), buy);
                    game.Vendor.Deal();
                }
                game.Vendor.EndTraiding();
                visits.Add(new JObject { ["onTheCounter"] = shown, ["bought"] = Held(scroll) - owned, ["paid"] = money - game.Player.Money, ["left"] = stock(), ["otherGoodsChanged"] = others() - before });
            };
            // As a save from before this spell has it: the goods are laid out without the scroll, and nobody remembers a delivery.
            if (phase == "oldMarket") foreach (ItemEntity item in goods().Where(value => ReferenceEquals(value.Blueprint, scroll)).ToArray()) goods().Remove(item);
            foreach (string count in Id("buy").Split(',')) visit(int.Parse(count));
            string seen = string.Join(" ", visits.Select(value => (string)value["onTheCounter"] + "-" + (string)value["bought"]).ToArray());
            row["seen"] = seen;
            Expect(seen == Id("seen"), "the counter showed " + seen + " instead of " + Id("seen"));
            Expect(visits.All(value => (int)value["otherGoodsChanged"] == 0 && ((int)value["bought"] == 0) == ((long)value["paid"] == 0)), "other goods changed, or a purchase was not paid");
            seller.Descriptor.Remove<UnitPartVendor>();
            seller.Destroy();
            yield return Until("the seller to leave", () => { game.IsPaused = false; return !seller.IsInState; }, 15);
            game.IsPaused = true;
        }
    }
}
