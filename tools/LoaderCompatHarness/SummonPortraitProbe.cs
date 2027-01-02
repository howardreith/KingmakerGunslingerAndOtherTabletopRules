using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI._ConsoleUI.TurnBasedMode;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UI.TurnBasedMode;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;
using UnityEngine.UI;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// What the turn-based initiative tracker really shows for a summon. Each named option is cast by a disposable
    /// caster, real turns run, and the picture is read from the visible portrait zone of the slot bound to that exact
    /// unit: once while the unit waits and once on its own turn. The order view's private m_Portrait is a pooled image
    /// for delayed turns and is recorded only as a decoy. Nothing here changes a portrait.
    ///
    /// invariants: casts = "label=abilityGuid>unitGuid,..." ("scroll:abilityGuid" reads the game's own scroll of that
    /// spell instead); override = "label=unitGuid" gives that subject the named unit's portrait, as a player would; spawns = "label=unitGuid,..." puts the same blueprint in
    /// the fight without any summon spell; dismiss = label of the subject whose summon ends while the tracker is up;
    /// registry = yes first compares all registered portraits with their art and configures them once more;
    /// tier = spell level for the casts; shows = "label=sprite name,..." is the picture each subject must have in both
    /// slots, and every label needs one ("?" only records what is there, "own" means the
    /// game's portrait for that unit). A picture must also be in the frame the game uses for it: the portrait frame, fully
    /// opaque, or the small icon frame for the helmet. For a save and a load, keep = yes has
    /// the main character cast and leaves the summons in the area for the next step to save, and loaded =
    /// "label=unitGuid,..." finds them again afterwards.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class PortraitSubject
        {
            internal string Label, Expected;
            internal UnitEntityData Unit;
            internal JObject Row;
            internal bool Waiting, Active, Photographed;
        }

        private const string Helmet = "EquipIcon_Head", PortraitPrefix = "KMG_SummonPortrait_";
        private readonly HashSet<Sprite> checkedCrops = new HashSet<Sprite>();
        private static readonly FieldInfo ZonePicture = typeof(InitiativeTrackerPortraitZone).GetField("m_Picture", Any);
        private static readonly FieldInfo PortraitFrame = typeof(InitiativeTrackerUnitBaseView).GetField("m_CharacetrPortraitZone", Any);
        private readonly Dictionary<Sprite, string> dumpedSprites = new Dictionary<Sprite, string>();

        private IEnumerator<object> SummonPortraits()
        {
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            var mode = SettingsRoot.Instance.EnableTurnBasedMode;
            bool wasEnabled = mode.CurrentValue;
            UnitEntityData main = game.Player.MainCharacter.Value;
            var silenced = SilenceOthers();
            var subjects = new List<PortraitSubject>();
            var rows = new JArray();
            var photos = new JArray();
            var strangers = new JArray();
            Record["subjects"] = rows;
            Record["photos"] = photos;
            Record["slotsShowingAnotherPicture"] = strangers;
            Record["screen"] = Screen.width + "x" + Screen.height;
            Expect(ZonePicture != null && PortraitFrame != null, "the tracker's picture or frame field is missing");
            if (ZonePicture == null || PortraitFrame == null) yield break;
            if (Pairs("registry").Any()) CheckRegisteredPortraits();
            mode.CurrentValue = false;
            controller.Activate();
            BlueprintRoot.Instance.UITutorials.TBMStarted.Lock?.Unlock();
            main.Stats.HitPoints.BaseValue = 500;
            bool keep = Pairs("keep").Any();
            UnitEntityData caster = keep ? main : SpawnFriendly("PortraitCaster", main.Position + new Vector3(1.5f, 0f, 0f));
            caster.IsBrainActive = false;
            yield return Until("the caster to enter the area", () => caster.IsInState, 20);

            MethodInfo cast = Product("KingmakerGunslinger.RuntimeTesting.RuntimeTestRunner").GetMethods(Any).Single(method =>
                method.Name == "ExecuteExpandedSummoningRuntimeAbility" && method.GetParameters().Length == 3);
            foreach (KeyValuePair<string, string> named in Pairs("casts"))
            {
                bool fromScroll = named.Value.StartsWith("scroll:");
                string[] ids = named.Value.Substring(fromScroll ? 7 : 0).Split('>');
                var ability = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(ids[0]);
                if (ability == null) { findings.Add(named.Key + ": ability " + ids[0] + " is not registered"); continue; }
                var before = new HashSet<UnitEntityData>(game.State.Units);
                string fault = null;
                try
                {
                    if (fromScroll) ReadScroll(caster, ability, named.Key);
                    else
                    {
                        MakeEligible(caster, ability);
                        caster.Descriptor.AddFact(ability);
                        // A class entry spends that class's daily pool, which this plain caster does not have.
                        foreach (AbilityResourceLogic cost in ability.ComponentsArray.OfType<AbilityResourceLogic>().Where(cost => cost.RequiredResource != null))
                        {
                            if (!caster.Descriptor.Resources.ContainsResource(cost.RequiredResource)) caster.Descriptor.Resources.Add(cost.RequiredResource, true);
                            caster.Descriptor.Resources.Restore(cost.RequiredResource, 20);
                        }
                        cast.Invoke(null, new object[] { caster, ability, int.Parse(Id("tier")) });
                    }
                }
                catch (Exception exception) { fault = (exception is TargetInvocationException ? exception.InnerException : exception).Message; }
                finally { if (!fromScroll && caster.Descriptor.HasFact(ability)) caster.Descriptor.RemoveFact(ability); }
                if (fault != null) { findings.Add(named.Key + ": cast failed: " + fault); continue; }
                Func<UnitEntityData[]> arrived = () => game.State.Units.Where(unit => unit != null && !before.Contains(unit) && unit.IsInState).ToArray();
                yield return Until(named.Key + " to arrive", () => arrived().Any(unit => unit.Blueprint.AssetGuid == ids[1]), 20);
                foreach (UnitEntityData unit in arrived())
                {
                    PortraitSubject subject = Subject(named.Key, unit, ids[1], rows);
                    subjects.Add(subject);
                    Expect((string)subject.Row["sourceGuid"] == ids[0], named.Key + ": the summon does not name the spell that was cast");
                }
                // The game carries a scroll's cast out in a later frame, so the scroll stays in hand until then.
                if (fromScroll) caster.Body.QuickSlots.First().RemoveItem();
            }

            foreach (KeyValuePair<string, string> named in Pairs("spawns"))
            {
                var blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintUnit>(named.Value);
                if (blueprint == null) { findings.Add(named.Key + ": unit " + named.Value + " is not registered"); continue; }
                UnitEntityData unit = game.EntityCreator.SpawnUnit(blueprint, main.Position + new Vector3(-2f, 0f, 1f), Quaternion.identity,
                    game.State.LoadedAreaState.MainState);
                yield return Until(named.Key + " to arrive", () => unit.IsInState, 20);
                // A plain copy of the creature, on the party's side only so that it shares this fight.
                unit.Descriptor.SwitchFactions(main.Faction, true);
                subjects.Add(Subject(named.Key, unit, named.Value, rows));
            }
            foreach (KeyValuePair<string, string> named in Pairs("loaded"))
            {
                UnitEntityData[] found = game.State.Units.Where(unit => unit != null && unit.IsInState && unit.Blueprint.AssetGuid == named.Value &&
                    unit.Descriptor.Buffs.GetBuff(BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff) != null).ToArray();
                Expect(found.Length > 0, named.Key + ": no summon of this creature was loaded");
                foreach (UnitEntityData unit in found) subjects.Add(Subject(named.Key, unit, named.Value, rows));
            }
            if (subjects.Count == 0) { findings.Add("no subject arrived"); yield break; }
            if (keep)
            {
                foreach (PortraitSubject subject in subjects)
                {
                    spawned.Remove(subject.Unit);
                    subject.Unit.IsBrainActive = false;
                }
                Restore(silenced);
                mode.CurrentValue = wasEnabled;
                yield break;
            }

            UnitEntityData foe = SpawnHostile(main, main.Position + new Vector3(0f, 0f, 6f));
            foe.IsBrainActive = false;
            foe.Stats.HitPoints.BaseValue = 5000;
            yield return Until("the hostile to enter the area", () => foe.IsInState, 20);
            var fighters = subjects.Select(subject => subject.Unit).Concat(new[] { main, caster }).ToArray();
            foreach (UnitEntityData unit in fighters)
            {
                unit.IsBrainActive = false;
                unit.JoinCombat();
                if (!unit.Memory.Contains(foe)) unit.Memory.Add(foe);
                if (!foe.Memory.Contains(unit)) foe.Memory.Add(unit);
            }
            foe.JoinCombat();
            game.Player.UpdateIsInCombat();
            mode.CurrentValue = true;
            controller.Activate();
            foreach (var hint in Resources.FindObjectsOfTypeAll<Kingmaker.UI.Tooltip.TutorialWindow>()) hint.gameObject.SetActive(false);

            float deadline = Time.realtimeSinceStartup + 40f + 8f * subjects.Count;
            int settled = 0;
            TurnController held = null;
            while (Time.realtimeSinceStartup < deadline && !subjects.All(subject => subject.Waiting && subject.Active && subject.Photographed))
            {
                yield return null;
                ReadTracker(subjects, strangers);
                TurnController turn = controller.CurrentTurn;
                if (turn == null || controller.WaitingForUI.Value || turn.Status != TurnController.TurnStatus.Acting &&
                    turn.Status != TurnController.TurnStatus.Preparing) continue;
                if (!ReferenceEquals(turn, held)) { held = turn; settled = 0; }
                settled++;
                PortraitSubject current = subjects.FirstOrDefault(subject => ReferenceEquals(subject.Unit, turn.Unit));
                if (current != null && !current.Photographed)
                {
                    // A summon with nothing to do ends its own turn soon, so the photo is taken as soon as its slot is up.
                    if (!current.Active && settled < 240) continue;
                    foreach (object wait in PhotographTracker(photos, "tracker-" + current.Label + "-" + (subjects.IndexOf(current) + 1))) yield return wait;
                    current.Photographed = true;
                }
                turn.ForceToEnd(true);
            }
            Record["round"] = controller.RoundNumber;
            foreach (PortraitSubject subject in subjects)
            {
                Expect(subject.Waiting, subject.Label + " " + subject.Unit.UniqueId + ": no visible waiting slot was seen");
                Expect(subject.Active, subject.Label + " " + subject.Unit.UniqueId + ": no visible active slot was seen");
                bool summonedStill = subject.Unit.Descriptor.Buffs.GetBuff(BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff) != null;
                Expect(subject.Row["summonSecondsLeft"].Type == JTokenType.Null || summonedStill, subject.Label + " " + subject.Unit.UniqueId + ": its summon ended during the test, so its picture proves nothing");
                Expect(subject.Photographed, subject.Label + " " + subject.Unit.UniqueId + ": its turn was not photographed");
                foreach (string slot in new[] { "waiting", "active" })
                {
                    string shown = (string)subject.Row.SelectToken(slot + ".shown.sprite");
                    if (shown != null && subject.Expected != "?") Expect(shown == subject.Expected, subject.Label + ": its " + slot + " slot shows " + shown + " instead of " + subject.Expected);
                }
            }

            Expect(strangers.Count == 0, "a visible slot showed the wrong picture, or the right one in the wrong frame");
            foreach (string dismissed in Pairs("dismiss").Select(pair => pair.Key))
            {
                PortraitSubject leaving = subjects.FirstOrDefault(subject => subject.Label == dismissed);
                Expect(leaving != null, dismissed + ": the summon to dismiss is not in this fight");
                if (leaving == null) continue;
                Buff summoned = leaving.Unit.Descriptor.Buffs.GetBuff(BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff);
                var after = new JObject { ["unit"] = leaving.Unit.UniqueId, ["hadSummonBuff"] = summoned != null, ["immortal"] = (bool)leaving.Unit.Descriptor.State.Immortality };
                Record["dismissal" + (Pairs("dismiss").Count() == 1 ? "" : " " + dismissed)] = after;
                if (summoned != null) summoned.Remove();
                after["leavingBuff"] = leaving.Unit.Descriptor.Buffs.GetBuff(BlueprintRoot.Instance.SystemMechanics.DismemberedUnitBuff) != null;
                strangers = new JArray();
                var timeline = new JArray();
                JObject last = null;
                after["itsSlotFrameByFrame"] = timeline;
                after["slotsShowingAnotherPicture"] = strangers;
                for (int frame = 0; frame < 240; frame++)
                {
                    yield return null;
                    JObject seen = Presence(leaving, controller);
                    if (last == null || !JToken.DeepEquals(seen, last))
                    {
                        last = seen;
                        var entry = (JObject)seen.DeepClone();
                        entry["frame"] = frame;
                        timeline.Add(entry);
                    }
                    if (frame > 120) ReadTracker(subjects, strangers);
                }
                int others = TrackerSlots().Count(slot => !ReferenceEquals(slot.Key, leaving.Unit) &&
                    subjects.Any(subject => ReferenceEquals(subject.Unit, slot.Key)) && Pictures(slot.Value).Any(Visible));
                after["otherSubjectsStillShown"] = others;
                Expect(others > 0, dismissed + ": the tracker shows no other subject after the dismissal, so nothing was checked");
                Expect(timeline.All(entry => (string)entry["shows"] == leaving.Expected || (string)entry["shows"] == ""), dismissed + ": its slot showed another picture");
                Expect(summoned != null && Released(last), dismissed + ": the tracker or the area still holds the dismissed summon: " + last.ToString(Newtonsoft.Json.Formatting.None));
                Expect(strangers.Count == 0, "after the dismissal a visible slot showed the wrong picture, or the right one in the wrong frame");
                foreach (object wait in PhotographTracker(photos, "tracker-after-dismissal" + (Pairs("dismiss").Count() == 1 ? "" : "-" + dismissed))) yield return wait;
                if (!leaving.Unit.IsInState) spawned.Remove(leaving.Unit);
            }
            foreach (object wait in PortraitsAtExpiry(subjects, controller, foe, fighters)) yield return wait;

            foreach (UnitEntityData unit in fighters.Concat(new[] { foe })) if (unit.IsInState) unit.CombatState.LeaveCombat();
            game.Player.UpdateIsInCombat();
            mode.CurrentValue = wasEnabled;
            controller.Activate();
            Restore(silenced);
        }

        /// <summary>Everything that can still hold a summon: the fight's order, the tracker's slots (drawn or not), the area and the summon buff.</summary>
        private static JObject Presence(PortraitSubject subject, CombatController controller)
        {
            Component[] slots = TrackerSlots().Where(slot => ReferenceEquals(slot.Key, subject.Unit)).Select(slot => slot.Value).ToArray();
            return new JObject
            {
                ["inTheOrder"] = controller.SortedUnits.Any(unit => ReferenceEquals(unit, subject.Unit)), ["slotsBoundToIt"] = slots.Length,
                ["shows"] = string.Join("+", slots.SelectMany(Pictures).Where(Visible).Select(image => image.sprite.name).Distinct().ToArray()),
                ["summonBuff"] = subject.Unit.Descriptor.Buffs.GetBuff(BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff) != null, ["inArea"] = subject.Unit.IsInState
            };
        }

        private static bool Released(JObject presence) => !(bool)presence["inTheOrder"] && (int)presence["slotsBoundToIt"] == 0 && (string)presence["shows"] == "" &&
            !(bool)presence["summonBuff"] && !(bool)presence["inArea"];

        /// <summary>
        /// Known issue S07-C: the named summons run out of their own time while the tracker is up and turns go on, as in play. Nothing is
        /// shortened or kept alive. Every change of what still holds them is kept with the frame, the round and whose turn it was.
        /// </summary>
        private IEnumerable<object> PortraitsAtExpiry(List<PortraitSubject> subjects, CombatController controller, UnitEntityData foe, UnitEntityData[] fighters)
        {
            var expiring = subjects.Where(subject => Pairs("expire").Any(pair => pair.Key == subject.Label) && subject.Unit.IsInState).ToArray();
            if (!Pairs("expire").Any()) yield break;
            Expect(expiring.Length == Pairs("expire").Count(), "a summon that should expire is not in this fight");
            var rows = new JObject();
            Record["expiry"] = rows;
            var last = new Dictionary<PortraitSubject, JObject>();
            BlueprintBuff summonBuff = BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff;
            foreach (PortraitSubject subject in expiring)
            {
                Buff buff = subject.Unit.Descriptor.Buffs.GetBuff(summonBuff);
                rows[subject.Label] = new JObject { ["immortal"] = (bool)subject.Unit.Descriptor.State.Immortality, ["secondsLeftNow"] = TimeLeft(buff), ["endsAt"] = buff == null ? null : (JToken)Math.Round(buff.EndTime.TotalSeconds, 2),
                    ["changes"] = new JArray() };
                last[subject] = null;
            }
            float deadline = Time.realtimeSinceStartup + 420f;
            int settled = 0, afterwards = 0;
            TurnController held = null;
            var course = new JArray();
            Record["courseOfTheFight"] = course;
            float nextNote = 0f;
            int rejoined = 0, unpaused = 0;
            Game game = Game.Instance;
            while (Time.realtimeSinceStartup < deadline && afterwards < 60)
            {
                yield return null;
                TurnController turn = controller.CurrentTurn;
                // Nobody acts here, so the two sides would forget each other and the fight would end before the summons do.
                foreach (UnitEntityData unit in fighters.Where(unit => unit.IsInState))
                {
                    if (!unit.Memory.Contains(foe)) unit.Memory.Add(foe);
                    if (!foe.Memory.Contains(unit)) foe.Memory.Add(unit);
                }
                if (!foe.IsInCombat || !fighters[fighters.Length - 1].IsInCombat)
                {
                    rejoined++;
                    foreach (UnitEntityData unit in fighters.Where(unit => unit.IsInState).Concat(new[] { foe })) if (!unit.IsInCombat) unit.JoinCombat();
                    game.Player.UpdateIsInCombat();
                }
                if (game.IsPaused) { unpaused++; game.IsPaused = false; }
                if (Time.realtimeSinceStartup > nextNote)
                {
                    nextNote = Time.realtimeSinceStartup + 15f;
                    course.Add(new JObject { ["gameSeconds"] = Math.Round(Now(), 2), ["round"] = controller.RoundNumber, ["turnOf"] = turn == null ? null : turn.Unit.Blueprint.name, ["turnStatus"] = turn == null ? null : turn.Status.ToString(),
                        ["waitingForScreen"] = controller.WaitingForUI.Value, ["partyInCombat"] = game.Player.IsInCombat, ["enemyInCombat"] = foe.IsInCombat, ["enemyAlive"] = !foe.Descriptor.State.IsDead,
                        ["mode"] = game.CurrentMode.ToString(), ["rejoined"] = rejoined, ["pausesLifted"] = unpaused });
                }
                foreach (PortraitSubject subject in expiring)
                {
                    JObject seen = Presence(subject, controller);
                    if (last[subject] != null && JToken.DeepEquals(seen, last[subject])) continue;
                    // A slot is drawn anew at every turn change. Only the first rounds and the end are worth keeping of those.
                    bool onlyDrawing = last[subject] != null && seen.Properties().All(one => one.Name == "shows" || one.Name == "slotsBoundToIt" || JToken.DeepEquals(one.Value, last[subject][one.Name])) && (bool)seen["summonBuff"];
                    last[subject] = seen;
                    var changes = (JArray)rows[subject.Label]["changes"];
                    if (onlyDrawing && changes.Count >= 12) { rows[subject.Label]["redrawnWhileSummoned"] = ((int?)rows[subject.Label]["redrawnWhileSummoned"] ?? 0) + 1; continue; }
                    var entry = (JObject)seen.DeepClone();
                    entry["frame"] = Time.frameCount;
                    entry["gameSeconds"] = Math.Round(Now(), 2);
                    entry["round"] = controller.RoundNumber;
                    entry["itsOwnTurn"] = turn != null && ReferenceEquals(turn.Unit, subject.Unit);
                    changes.Add(entry);
                }
                if (expiring.All(subject => Released(last[subject]))) { afterwards++; continue; }
                if (turn == null || controller.WaitingForUI.Value || turn.Status != TurnController.TurnStatus.Acting && turn.Status != TurnController.TurnStatus.Preparing) continue;
                if (!ReferenceEquals(turn, held)) { held = turn; settled = 0; }
                if (++settled > 4) turn.ForceToEnd(true);
            }
            foreach (PortraitSubject subject in expiring)
            {
                JToken row = rows[subject.Label];
                var changes = (JArray)row["changes"];
                JToken end = changes.FirstOrDefault(entry => !(bool)entry["summonBuff"]);
                row["buffEndedAt"] = end?["gameSeconds"];
                Expect(!(bool)row["immortal"] && !(bool)subject.Row["prolongedByTheTest"], subject.Label + ": the fixture kept it alive");
                Expect(end != null && row["endsAt"].Type != JTokenType.Null && (double)end["gameSeconds"] >= (double)row["endsAt"] - 0.1 && (double)end["gameSeconds"] <= (double)row["endsAt"] + 12d, subject.Label + ": its summon did not end at its own time");
                Expect(Released(last[subject]), subject.Label + ": the tracker or the area still holds it: " + last[subject].ToString(Newtonsoft.Json.Formatting.None));
                Expect(changes.All(entry => (string)entry["shows"] == "" || (string)entry["shows"] == subject.Expected), subject.Label + ": a slot of it showed another picture");
                if (!subject.Unit.IsInState) spawned.Remove(subject.Unit);
            }
        }

        private static bool CropIsReviewed(Sprite sprite, string key)
        {
            var crop = (int[])Product("KingmakerGunslinger.Summoning.SummonPortraitPolicy").GetMethod("CropRect", Any, null,
                new[] { typeof(int), typeof(string) }, null).Invoke(null, new object[] { 128, key });
            var art = (Sprite)Product("KingmakerGunslinger.Blueprints.ExpandedSummoningProjectIcons").GetMethod("Require", Any).Invoke(null, new object[] { key });
            return sprite.rect == new Rect(crop[0], crop[1], crop[2], crop[3]) && ReferenceEquals(sprite.texture, art.texture);
        }

        private static Dictionary<BlueprintUnit, BlueprintPortrait> ProjectPortraits()
        {
            FieldInfo field = typeof(BlueprintUnit).GetField("m_Portrait", Any);
            return ResourcesLibrary.GetBlueprints<BlueprintUnit>().Where(unit => unit != null)
                .Select(unit => new { unit, portrait = field.GetValue(unit) as BlueprintPortrait })
                .Where(pair => pair.portrait != null && pair.portrait.name.StartsWith(PortraitPrefix)).ToDictionary(pair => pair.unit, pair => pair.portrait);
        }

        /// <summary>
        /// Every project creature has its own art in every slot and no other unit in the game has any of it. Configuring
        /// again, as a reload does, must reuse the same portraits and pictures.
        /// </summary>
        private void CheckRegisteredPortraits()
        {
            Type builder = Product("KingmakerGunslinger.Blueprints.ExpandedSummoningPortraitBuilder");
            MethodInfo symbolOf = Product("KingmakerGunslinger.Summoning.ExpandedSummoningIdentityCatalog").GetMethod("UnitSymbol", Any);
            var creatures = ((System.Collections.IEnumerable)Product("KingmakerGunslinger.Summoning.SummonPortraitPolicy")
                .GetMethod("PortraitCreatures", Any).Invoke(null, null)).Cast<object>().ToArray();
            Dictionary<BlueprintUnit, BlueprintPortrait> before = ProjectPortraits();
            var units = before.Keys.ToDictionary(unit => unit.name, StringComparer.Ordinal);
            var registered = new Dictionary<string, BlueprintScriptableObject>(StringComparer.Ordinal);
            foreach (object creature in creatures)
            {
                string key = (string)Member(creature, "Key"), symbol = (string)symbolOf.Invoke(null, new[] { creature });
                BlueprintUnit unit;
                if (!units.TryGetValue(symbol.Replace('.', '_'), out unit)) { findings.Add(key + ": its unit has no project portrait"); continue; }
                registered[symbol] = unit;
                PortraitData data = before[unit].Data;
                Expect(before[unit].name == PortraitPrefix + key && data.SmallPortrait != null && data.SmallPortrait.name == PortraitPrefix + key &&
                    ReferenceEquals(data.SmallPortrait, data.HalfLengthPortrait) && ReferenceEquals(data.SmallPortrait, data.FullLengthPortrait) &&
                    CropIsReviewed(data.SmallPortrait, key), key + ": its registered portrait is not its own art");
            }
            Func<int> sprites = () => Resources.FindObjectsOfTypeAll<Sprite>().Count(sprite => sprite.name.StartsWith(PortraitPrefix));
            int spritesBefore = sprites();
            if (registered.Count == creatures.Length) builder.GetMethod("Configure", Any).Invoke(null, new object[] { registered });
            Dictionary<BlueprintUnit, BlueprintPortrait> after = ProjectPortraits();
            Record["registry"] = new JObject { ["creatures"] = creatures.Length, ["unitsWithProjectPortraits"] = before.Count,
                ["afterSecondConfigure"] = after.Count, ["sprites"] = spritesBefore, ["spritesAfter"] = sprites() };
            Expect(spritesBefore == 136, "there is one picture per project creature and one for each of the two native creatures repaired");
            var pictures = new HashSet<Sprite>(before.Values.Select(portrait => portrait.Data.SmallPortrait));
            FieldInfo own = typeof(BlueprintUnit).GetField("m_Portrait", Any);
            string borrower = ResourcesLibrary.GetBlueprints<BlueprintUnit>().Where(unit => unit != null && !before.ContainsKey(unit))
                .Where(unit => pictures.Contains((own.GetValue(unit) as BlueprintPortrait)?.Data?.SmallPortrait)).Select(unit => unit.name).FirstOrDefault();
            Expect(borrower == null, borrower + " uses a project creature's picture");
            Expect(creatures.Length == 134 && before.Count == 134, "exactly the 134 project creatures have project portraits");
            Expect(after.Count == before.Count && after.All(pair => ReferenceEquals(before[pair.Key], pair.Value)) && sprites() == spritesBefore,
                "configuring again replaced a portrait or made another picture");
        }

        /// <summary>Triton Portal asks for the Undine race and its Hydraulic Push; the disposable caster is given exactly what it names.</summary>
        private static void MakeEligible(UnitEntityData caster, BlueprintAbility ability)
        {
            // Some entries ask for a feature, such as the spider summoner's; the plain caster learns it.
            IEnumerable<Kingmaker.Blueprints.Facts.BlueprintUnitFact> asked = ability.ComponentsArray.OfType<AbilityShowIfCasterHasFact>().Select(show => show.UnitFact)
                .Concat(ability.ComponentsArray.OfType<AbilityCasterHasFacts>().SelectMany(check => check.Facts ?? new Kingmaker.Blueprints.Facts.BlueprintUnitFact[0]));
            foreach (Kingmaker.Blueprints.Facts.BlueprintUnitFact fact in asked)
                if (fact != null && !caster.Descriptor.HasFact(fact)) caster.Descriptor.AddFact(fact);
            object need = ability.ComponentsArray.FirstOrDefault(component => component != null && component.GetType().Name == "ElementalHydraulicSharedResourceAvailability");
            if (need == null) return;
            var resource = (BlueprintAbilityResource)Member(need, "Resource");
            caster.Descriptor.Progression.SetRace((Kingmaker.Blueprints.Classes.BlueprintRace)Member(need, "Undine"));
            foreach (string name in new[] { "HydraulicPushFeature", "HydraulicPushAbility" })
            {
                var fact = (Kingmaker.Blueprints.Facts.BlueprintUnitFact)Member(need, name);
                if (!caster.Descriptor.HasFact(fact)) caster.Descriptor.AddFact(fact);
            }
            if (!caster.Descriptor.Resources.ContainsResource(resource)) caster.Descriptor.Resources.Add(resource, true);
            caster.Descriptor.Resources.Restore(resource, 20);
        }

        private void ReadScroll(UnitEntityData reader, BlueprintAbility ability, string label)
        {
            BlueprintItemEquipmentUsable scroll = ResourcesLibrary.GetBlueprints<BlueprintItemEquipmentUsable>().Where(value => value != null &&
                value.Type == UsableItemType.Scroll && ReferenceEquals(value.Ability, ability)).OrderBy(value => value.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
            if (scroll == null) throw new InvalidOperationException("the game has no scroll of " + ability.name);
            var item = new ItemEntityUsable(scroll);
            item.Identify();
            var slot = reader.Body.QuickSlots.First();
            if (slot.HasItem) slot.RemoveItem();
            slot.InsertItem(item);
            Record["scroll_" + label] = new JObject { ["item"] = scroll.name, ["guid"] = scroll.AssetGuid, ["fromItem"] = item.Ability.Data.SourceItem != null };
            Expect(item.Ability.Data.SourceItem != null, label + ": the cast does not come from the scroll");
            // This plain reader has no class that knows the spell; the game lets a "cheater" unit read it anyway.
            bool before = reader.Blueprint.IsCheater;
            RuleCastSpell read;
            try
            {
                reader.Blueprint.IsCheater = true;
                read = Rulebook.Trigger(new RuleCastSpell(item.Ability.Data, new TargetWrapper(reader.Position)));
            }
            finally { reader.Blueprint.IsCheater = before; }
            Record["scroll_" + label]["success"] = read.Success;
            Expect(read.Success, label + ": the scroll was not read");
        }

        private IEnumerable<object> PhotographTracker(JArray photos, string name)
        {
            string path = Path.Combine(evidenceDirectory, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            float until = Time.realtimeSinceStartup + 10f;
            while ((!File.Exists(path) || new FileInfo(path).Length == 0) && Time.realtimeSinceStartup < until) yield return null;
            bool saved = File.Exists(path) && new FileInfo(path).Length > 0;
            photos.Add((saved ? "" : "MISSING:") + Path.GetFileName(path));
            Expect(saved, name + ": the photo was not saved");
        }

        private IEnumerable<KeyValuePair<string, string>> Pairs(string name)
        {
            string text;
            if (!ids.TryGetValue(name, out text) || string.IsNullOrEmpty(text)) return new KeyValuePair<string, string>[0];
            return text.Split(',').Select(part => part.Split(new[] { '=' }, 2))
                .Select(part => new KeyValuePair<string, string>(part[0].Trim(), part.Length > 1 ? part[1].Trim() : ""));
        }

        private PortraitSubject Subject(string label, UnitEntityData unit, string expectedGuid, JArray rows)
        {
            spawned.Add(unit);
            // Whoever is watched while its summon ends keeps its own mortality and its own time.
            bool untouched = Pairs("expire").Concat(Pairs("dismiss")).Any(pair => pair.Key == label);
            if (!untouched) unit.Descriptor.State.Immortality.Retain();
            Buff summoned = unit.Descriptor.Buffs.GetBuff(BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff);
            BlueprintAbility source = summoned?.Context?.SourceAbility;
            JToken lasts = TimeLeft(summoned);
            // A class entry lasts minutes per class level and this plain caster has none, so its summon would end at once.
            bool prolonged = !untouched && summoned != null && !summoned.IsPermanent && summoned.TimeLeft.TotalSeconds < 60;
            if (prolonged) summoned.MakePermanent();
            string chosen = Pairs("override").Where(pair => pair.Key == label).Select(pair => pair.Value).FirstOrDefault();
            if (chosen != null) unit.UISettings.SetPortrait(ResourcesLibrary.TryGetBlueprint<BlueprintUnit>(chosen).PortraitSafe);
            object settings = unit.UISettings;
            var own = typeof(BlueprintUnit).GetField("m_Portrait", Any).GetValue(unit.Blueprint) as BlueprintPortrait;
            PortraitData resolved = unit.Portrait;
            var row = new JObject
            {
                ["label"] = label, ["unit"] = unit.UniqueId, ["name"] = unit.CharacterName, ["blueprint"] = unit.Blueprint.name,
                ["guid"] = unit.Blueprint.AssetGuid, ["guidExpected"] = expectedGuid, ["sourceAbility"] = source?.name, ["sourceGuid"] = source?.AssetGuid,
                ["summonSecondsLeft"] = lasts, ["prolongedByTheTest"] = prolonged, ["immortal"] = (bool)unit.Descriptor.State.Immortality,
                ["customPortrait"] = Member(settings, "m_CustomPortrait") != null,
                ["uiOverride"] = (Member(settings, "m_Portrait") as BlueprintPortrait)?.name,
                ["blueprintPortrait"] = own == null ? null : own.name, ["blueprintPortraitGuid"] = own == null ? null : own.AssetGuid,
                ["portraitSafe"] = unit.Blueprint.PortraitSafe == null ? null : unit.Blueprint.PortraitSafe.name,
                ["resolved"] = resolved == null ? null : Describe(resolved.SmallPortrait)
            };
            Expect(unit.Blueprint.AssetGuid == expectedGuid, label + ": spawned " + unit.Blueprint.AssetGuid + " instead of " + expectedGuid);
            rows.Add(row);
            string expected = Pairs("shows").Where(pair => pair.Key == label).Select(pair => pair.Value).FirstOrDefault();
            Expect(!string.IsNullOrEmpty(expected), label + ": the step names no expected picture");
            if (expected == "own") expected = resolved == null || resolved.SmallPortrait == null ? Helmet : resolved.SmallPortrait.name;
            row["expected"] = expected;
            return new PortraitSubject { Label = label, Unit = unit, Row = row, Expected = expected };
        }

        private static IEnumerable<KeyValuePair<UnitEntityData, Component>> TrackerSlots()
        {
            return UnityEngine.Object.FindObjectsOfType<InitiativeTrackerUnitBaseView>().Where(view => view != null && view.isActiveAndEnabled)
                .Select(view => new KeyValuePair<UnitEntityData, Component>((Member(view, "ViewModel") as InitiativeTrackerUnitVM)?.Unit, view));
        }

        private static IEnumerable<Image> Pictures(Component view)
        {
            return view.GetComponentsInChildren<InitiativeTrackerPortraitZone>(true).Where(zone => zone.isActiveAndEnabled)
                .Select(zone => ZonePicture.GetValue(zone) as Image).Where(image => image != null);
        }

        /// <summary>Drawn and inside every mask above it. The game's helmet placeholder is drawn half transparent.</summary>
        private static bool Visible(Image image)
        {
            if (!image.isActiveAndEnabled || image.sprite == null || image.color.a < 0.2f || image.canvas == null) return false;
            if (image.GetComponentsInParent<CanvasGroup>(true).Any(group => group.alpha < 0.2f)) return false;
            Rect area = WorldRect(image.rectTransform);
            if (area.width < 2f || area.height < 2f) return false;
            var masks = image.GetComponentsInParent<RectMask2D>(true).Where(mask => mask.isActiveAndEnabled).Select(mask => mask.rectTransform)
                .Concat(image.GetComponentsInParent<Mask>(true).Where(mask => mask.isActiveAndEnabled).Select(mask => mask.rectTransform));
            return masks.All(mask => WorldRect(mask).Contains(area.center));
        }

        private static Rect WorldRect(RectTransform transform)
        {
            var corners = new Vector3[4];
            transform.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners.Min(corner => corner.x), corners.Min(corner => corner.y), corners.Max(corner => corner.x), corners.Max(corner => corner.y));
        }

        private void ReadTracker(List<PortraitSubject> subjects, JArray strangers)
        {
            foreach (KeyValuePair<UnitEntityData, Component> slot in TrackerSlots())
            {
                if (slot.Key == null) continue;
                Image[] visible = Pictures(slot.Value).Where(Visible).ToArray();
                if (visible.Length == 0) continue;
                Image shown = visible[0];
                bool portraitFrame = ReferenceEquals(shown.GetComponentInParent<InitiativeTrackerPortraitZone>(), PortraitFrame.GetValue(slot.Value));
                Sprite own = slot.Key.Portrait == null ? null : slot.Key.Portrait.SmallPortrait;
                bool active = slot.Value is InitiativeTrackerCurrentUnitPCView;
                PortraitSubject subject = subjects.FirstOrDefault(value => ReferenceEquals(value.Unit, slot.Key));
                // Every frame counts, not only the first: a subject must keep its named picture, and any other unit its own.
                bool right = subject != null && subject.Expected != "?" ? shown.sprite.name == subject.Expected
                    : own == null ? !shown.sprite.name.StartsWith("KMG_") : ReferenceEquals(own, shown.sprite);
                if (shown.sprite.name.StartsWith(PortraitPrefix) && checkedCrops.Add(shown.sprite))
                    Expect(CropIsReviewed(shown.sprite, shown.sprite.name.Substring(PortraitPrefix.Length)), shown.sprite.name + " is drawn from the wrong part of its art");
                bool helmet = own == null && !shown.sprite.name.StartsWith("KMG_");
                bool framed = visible.Length == 1 && portraitFrame == !helmet && (helmet || shown.color.a > 0.9f);
                if ((!right || !framed) && strangers.Count < 20)
                    strangers.Add(new JObject { ["unit"] = slot.Key.UniqueId, ["own"] = own == null ? null : own.name, ["shown"] = shown.sprite.name,
                        ["portraitFrame"] = portraitFrame, ["alpha"] = Math.Round(shown.color.a, 2), ["pictures"] = visible.Length });
                if (subject == null || (active ? subject.Active : subject.Waiting)) continue;
                if (active) subject.Active = true; else subject.Waiting = true;
                Rect area = WorldRect(shown.rectTransform);
                var seen = new JObject
                {
                    ["view"] = slot.Value.GetType().Name, ["shown"] = Describe(shown.sprite), ["isResolvedPortrait"] = ReferenceEquals(own, shown.sprite),
                    ["slotSize"] = Math.Round(area.width, 1) + "x" + Math.Round(area.height, 1),
                    ["alpha"] = Math.Round(shown.color.a, 2), ["frame"] = portraitFrame ? "portrait" : "icon", ["preserveAspect"] = shown.preserveAspect, ["imageType"] = shown.type.ToString()
                };
                if (!active) seen["pooledDecoy"] = (Member(slot.Value, "m_Portrait") as Image)?.sprite?.name;
                subject.Row[active ? "active" : "waiting"] = seen;
            }
        }

        private JObject Describe(Sprite sprite)
        {
            if (sprite == null) return null;
            string file;
            if (!dumpedSprites.TryGetValue(sprite, out file)) dumpedSprites[sprite] = file = DumpSprite(sprite, dumpedSprites.Count + 1);
            return new JObject
            {
                ["sprite"] = sprite.name, ["texture"] = sprite.texture == null ? null : sprite.texture.name,
                ["textureSize"] = sprite.texture == null ? null : sprite.texture.width + "x" + sprite.texture.height,
                ["rect"] = sprite.rect.x + "," + sprite.rect.y + "," + sprite.rect.width + "," + sprite.rect.height, ["file"] = file
            };
        }

        /// <summary>The harness is not compiled against Unity's image module; the running game has it.</summary>
        private static byte[] EncodePng(Texture2D texture)
        {
            Type conversion = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule", true);
            return (byte[])conversion.GetMethod("EncodeToPNG", new[] { typeof(Texture2D) }).Invoke(null, new object[] { texture });
        }

        private string DumpSprite(Sprite sprite, int index)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture target = null;
            Texture2D copy = null;
            try
            {
                Texture2D texture = sprite.texture;
                target = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(texture, target);
                RenderTexture.active = target;
                Rect area = sprite.textureRect;
                copy = new Texture2D((int)area.width, (int)area.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(area, 0, 0);
                copy.Apply();
                string name = "sprite-" + index.ToString("00") + "-" + string.Concat(sprite.name.Split(Path.GetInvalidFileNameChars())) + ".png";
                File.WriteAllBytes(Path.Combine(evidenceDirectory, name), EncodePng(copy));
                return name;
            }
            catch (Exception exception) { return "not dumped: " + exception.Message; }
            finally
            {
                RenderTexture.active = previous;
                if (target != null) RenderTexture.ReleaseTemporary(target);
                if (copy != null) UnityEngine.Object.Destroy(copy);
            }
        }
    }
}
