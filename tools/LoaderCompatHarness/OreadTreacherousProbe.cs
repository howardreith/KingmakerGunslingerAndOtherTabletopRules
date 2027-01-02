using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Known issue S10-D: an Oread with Treacherous Earth, once made on the game's own new-character screen and once retrained from
    /// another race (Player.RespecCompanion), uses it on the real floor of an authored hall. The created one is then saved and
    /// loaded, and retrains out and back.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string OreadRace = "7ef60bcda0204429bf4859e2faa3cbf8", OreadHeritages = "e115e1e0a17a4aceb001000000000002",
            OreadGeneral = "e115e1e0a17a4aceb001000000000008", OreadEnergySlot = "e117e1e0a17a4acec001000000000004", OreadAffinitySlot = "e117e1e0a17a4acec001000000000005",
            OreadSpellSlot = "e117e1e0a17a4acec001000000000006", OreadEnergyKept = "e117e1e0a17a4acec001000000000014", OreadAffinityKept = "e117e1e0a17a4acec001000000000015",
            OreadSpellKept = "e117e1e0a17a4acec001000000000016", TreacherousChoice = "e117e1e0a17a4acec001000000000031", TreacherousUses = "e118e1e0a17a4acec001000000000008",
            TreacherousAbility = "e118e1e0a17a4acec001000000000009", TreacherousBuff = "e118e1e0a17a4acec001000000000010", TreacherousArea = "e118e1e0a17a4acec001000000000011",
            StoneFistAbility = "991d605c411343308177004ed88aa693", StoneFistUses = "e90357b48674496da461a8f36a1080a3";

        private const string CreatedOread = "Probe Oread";

        private static Pick[] OreadPicks(bool treacherous) => new[]
        {
            new Pick(OreadHeritages, OreadGeneral), new Pick(OreadEnergySlot, OreadEnergyKept), new Pick(OreadAffinitySlot, OreadAffinityKept),
            new Pick(OreadSpellSlot, treacherous ? TreacherousChoice : OreadSpellKept)
        };

        private static int UsesLeft(UnitEntityData unit, string resource)
        {
            var pool = ResourcesLibrary.TryGetBlueprint<BlueprintAbilityResource>(resource);
            return pool == null || !unit.Descriptor.Resources.ContainsResource(pool) ? -1 : unit.Descriptor.Resources.GetResourceAmount(pool);
        }

        /// <summary>Race, every racial trait with its count, both racial abilities and their uses (-1: no such pool).</summary>
        private static JObject RacialState(UnitEntityData unit)
        {
            UnitDescriptor d = unit.Descriptor;
            BlueprintRace race = d.Progression.Race;
            Func<string, int> granted = id => d.Abilities.RawFacts.Count(fact => fact.Blueprint.AssetGuid == id);
            return new JObject
            {
                ["unit"] = unit.UniqueId, ["race"] = race?.name, ["raceGuid"] = race?.AssetGuid, ["raceId"] = race?.RaceId.ToString(),
                ["racialFeatures"] = new JObject(d.Progression.Features.Enumerable.Where(fact => fact.Blueprint.name.IndexOf("ElementalRaces", StringComparison.Ordinal) >= 0)
                    .GroupBy(fact => fact.Blueprint.name).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => new JProperty(group.Key, group.Count()))),
                ["treacherousAbility"] = granted(TreacherousAbility), ["treacherousUses"] = UsesLeft(unit, TreacherousUses),
                ["stoneFistAbility"] = granted(StoneFistAbility), ["stoneFistUses"] = UsesLeft(unit, StoneFistUses),
                ["treacherousChosen"] = d.Progression.Features.Enumerable.Count(fact => fact.Blueprint.AssetGuid == TreacherousChoice),
                ["retainedChosen"] = d.Progression.Features.Enumerable.Count(fact => fact.Blueprint.AssetGuid == OreadSpellKept),
                ["areas"] = TreacherousAreas(unit).Count
            };
        }

        /// <summary>Everything that differs from one exact Oread: uses is the pool of the racial ability that this build has.</summary>
        private static JArray OreadFaults(JObject state, bool treacherous, int uses, int areas)
        {
            var wanted = new Dictionary<string, object>
            {
                { "raceGuid", OreadRace }, { "treacherousAbility", treacherous ? 1 : 0 }, { "treacherousChosen", treacherous ? 1 : 0 },
                { "treacherousUses", treacherous ? uses : -1 }, { "stoneFistAbility", treacherous ? 0 : 1 }, { "retainedChosen", treacherous ? 0 : 1 },
                { "stoneFistUses", treacherous ? -1 : uses }, { "areas", areas }
            };
            var faults = new JArray();
            foreach (KeyValuePair<string, object> one in wanted)
                if ((string)state[one.Key] != one.Value.ToString()) faults.Add(one.Key + "=" + state[one.Key] + ", expected " + one.Value);
            foreach (JProperty trait in state["racialFeatures"].Children<JProperty>().Where(entry => (int)entry.Value != 1)) faults.Add(trait.Name + " is there " + trait.Value + " times");
            return faults;
        }

        private void JudgeOread(string label, JObject state, bool treacherous, int uses, int areas)
        {
            JArray faults = OreadFaults(state, treacherous, uses, areas);
            Expect(faults.Count == 0, label + ": " + string.Join("; ", faults.Select(value => (string)value).ToArray()));
        }

        /// <summary>The comparison itself has to see each single wrong value.</summary>
        private void JudgeTheJudge(JObject rows, JObject good)
        {
            Expect(OreadFaults(good, true, 1, 0).Count == 0, "the comparison refuses the state it was given as good");
            var seen = new JObject();
            rows["wrongStatesSeen"] = seen;
            foreach (KeyValuePair<string, JToken> wrong in new Dictionary<string, JToken> { { "treacherousUses", 0 }, { "stoneFistUses", 1 }, { "stoneFistAbility", 1 },
                { "treacherousAbility", 2 }, { "retainedChosen", 1 }, { "areas", 1 } })
            {
                var copy = (JObject)good.DeepClone();
                copy[wrong.Key] = wrong.Value;
                seen[wrong.Key + "=" + wrong.Value] = OreadFaults(copy, true, 1, 0);
                Expect(((JArray)seen[wrong.Key + "=" + wrong.Value]).Count == 1, "the comparison does not see " + wrong.Key + "=" + wrong.Value);
            }
        }

        /// <summary>Which prerequisites that name a race blueprint accept this character. The shared visual race must not count.</summary>
        private JObject RacePrerequisites(UnitEntityData unit)
        {
            var rows = new JObject();
            foreach (BlueprintFeature feature in ResourcesLibrary.GetBlueprints<BlueprintFeature>().OrderBy(value => value.AssetGuid, StringComparer.Ordinal))
                foreach (PrerequisiteFeature needed in feature.ComponentsArray.OfType<PrerequisiteFeature>().Where(value => value.Feature is BlueprintRace &&
                    (value.Feature.AssetGuid == OreadRace || value.Feature.name == "AasimarRace")))
                    rows[feature.name + " needs " + needed.Feature.name] = needed.Check(null, unit.Descriptor, null);
            return rows;
        }

        private static JArray TreacherousAreas(UnitEntityData caster) => new JArray(Game.Instance.State.AreaEffects.All.Where(area => area.Blueprint.AssetGuid == TreacherousArea &&
                area.Context.MaybeCaster != null && area.Context.MaybeCaster.UniqueId == caster.UniqueId)
            .Select(TreacherousPatch));

        /// <summary>Every patch of the area, whoever made it.</summary>
        private static JArray AllTreacherousAreas() => new JArray(Game.Instance.State.AreaEffects.All.Where(area => area.Blueprint.AssetGuid == TreacherousArea).Select(TreacherousPatch));

        private static JObject TreacherousPatch(AreaEffectEntityData area) => new JObject
        {
            ["id"] = area.UniqueId, ["caster"] = area.Context.MaybeCaster == null ? null : area.Context.MaybeCaster.UniqueId,
            ["position"] = area.View == null ? null : area.View.transform.position.ToString("F2")
        };

        private static JObject Footing(UnitEntityData unit) => new JObject
        {
            ["terrainBuffs"] = unit.Descriptor.Buffs.RawFacts.Count(buff => buff.Blueprint.AssetGuid == TreacherousBuff),
            ["difficultTerrain"] = unit.Descriptor.State.HasCondition(UnitCondition.DifficultTerrain)
        };

        private const string GroundRuntime = "KingmakerGunslinger.ElementalRaces.ElementalTreacherousGroundRuntime";

        private static bool Ask(string method, Vector3 point, out object answer)
        {
            object[] arguments = { point, null };
            bool taken = (bool)Product(GroundRuntime).GetMethod(method, Any).Invoke(null, arguments);
            answer = arguments[1];
            return taken;
        }

        // Whether the product takes this place for ground someone stands on, and how far above the nearest walkable ground of the area map it lies.
        private static JObject GroundAt(Vector3 point)
        {
            object ground;
            bool taken = Ask("TryStanding", point, out ground);
            Pathfinding.NNInfo near = AstarPath.active.GetNearest(point);
            return new JObject { ["taken"] = taken, ["aboveWalkable"] = Math.Round(point.y - near.clampedPosition.y, 3),
                ["besideWalkable"] = Math.Round(new Vector2(point.x - near.clampedPosition.x, point.z - near.clampedPosition.z).magnitude, 3) };
        }

        // The floor that the rule finds for this place, or nothing.
        private static Vector3? FloorAt(Vector3 point)
        {
            object floor;
            return Ask("TryFloor", point, out floor) ? (Vector3?)floor : null;
        }

        // Every condition of the rule that this spot fails, each asked on its own. None means that the rule has to accept it.
        // Reach and line of effect go from the caster's place to the floor under the aimed place, not to the aimed place itself.
        private static JArray Refusals(UnitEntityData caster, AbilityData ability, Vector3 point)
        {
            object from, to = null;
            bool origin = Ask("TryStanding", caster.Position, out from);
            Vector3? floor = FloorAt(point);
            bool target = floor != null && Ask("TryWalkable", floor.Value, out to);
            var reasons = new JArray();
            if (!origin) reasons.Add("no walkable ground under the caster");
            if (floor == null) reasons.Add("no floor at the spot");
            else if (!target) reasons.Add("no walkable ground above or below the floor");
            Vector3 end = floor ?? point;
            if (Vector3.Distance(caster.Position, end) > ability.GetApproachDistance()) reasons.Add("out of reach");
            if (Kingmaker.Visual.FogOfWar.LineOfSightGeometry.Instance.HasObstacle(caster.Position, end, 0)) reasons.Add("something stands between");
            if (origin && target && !(bool)Product(GroundRuntime).GetMethod("ConnectedSurface", Any).Invoke(null, new[] { from, to })) reasons.Add("no straight walkable way");
            return reasons;
        }

        /// <summary>
        /// Where Treacherous Earth can be aimed from here: 72 spots within reach, read with the colliders that the game's own pointer
        /// uses (PointerController, mask 2118913), and the ability's own answer for each. A spot on a creature's body aims at the place
        /// where that creature stands, as a click on it does (ClickWithSelectedAbilityHandler.GetTarget).
        /// </summary>
        private static JObject GroundSurvey(UnitEntityData caster, AbilityData ability, out Vector3? accepted)
        {
            accepted = null;
            var spots = new JArray();
            for (int step = 0; step < 72; step++)
            {
                Vector3 flat = caster.Position + Quaternion.Euler(0f, step % 24 * 15f, 0f) * Vector3.forward * (0.5f + 0.45f * (step / 24));
                RaycastHit hit;
                if (!Physics.Raycast(flat + Vector3.up * 1.5f, Vector3.down, out hit, 4f, 2118913)) { spots.Add(new JObject { ["floor"] = false }); continue; }
                var body = hit.collider.GetComponentInParent<Kingmaker.View.UnitEntityView>();
                Vector3 aim = body == null ? hit.point : body.EntityData.Position;
                JObject row = GroundAt(aim);
                row["floor"] = true;
                row["canTarget"] = ability.CanTarget(new TargetWrapper(aim));
                row["refusedFor"] = Refusals(caster, ability, aim);
                row["touched"] = body == null ? hit.collider.gameObject.name + ", layer " + hit.collider.gameObject.layer : body.EntityData == caster ? "the caster" : "another creature";
                row["aimedAt"] = body == null ? "a place on the floor" : body.EntityData == caster ? "the caster's own place" : "another creature's place";
                row["distance"] = Math.Round(Vector3.Distance(caster.Position, FloorAt(aim) ?? aim), 2);
                spots.Add(row);
                if ((bool)row["canTarget"] && accepted == null && body == null && (aim - caster.Position).magnitude > 0.8f) accepted = aim;
            }
            JObject[] floor = spots.OfType<JObject>().Where(row => (bool)row["floor"]).ToArray();
            return new JObject { ["caster"] = GroundAt(caster.Position), ["reach"] = Math.Round(ability.GetApproachDistance(), 2), ["spots"] = spots.Count, ["withFloor"] = floor.Length,
                ["targetable"] = floor.Count(row => (bool)row["canTarget"]),
                ["aimedAt"] = new JObject(floor.GroupBy(row => (string)row["aimedAt"]).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group =>
                    new JProperty(group.Key, new JObject { ["accepted"] = group.Count(row => (bool)row["canTarget"]), ["all"] = group.Count() }))),
                ["touched"] = new JObject(floor.GroupBy(row => (string)row["touched"]).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group =>
                    new JProperty(group.Key, group.Count(row => (bool)row["canTarget"]) + " of " + group.Count()))),
                ["refusals"] = new JObject(floor.Where(row => !(bool)row["canTarget"]).GroupBy(row => string.Join(" + ", row["refusedFor"].Select(value => (string)value).ToArray()))
                    .OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => new JProperty(group.Key.Length == 0 ? "none found" : group.Key, group.Count()))),
                ["unexplained"] = floor.Count(row => (bool)row["canTarget"] != (((JArray)row["refusedFor"]).Count == 0)), ["takenForGround"] = floor.Count(row => (bool)row["taken"]), ["rows"] = spots };
        }

        /// <summary>
        /// The game's own new-character screen (Player.CreateCustomCompanion, free). Each choice is made on its own page; the Oread's own
        /// choices are the named ones, everything else is the first that the screen takes. The screen's Commit makes the character, who
        /// waits outside the party as the game leaves them; they then join and come to this place as Player.CreateImportedCompanion does it.
        /// </summary>
        private IEnumerable<object> CreateOread(JObject rows, Pick[] picks)
        {
            var row = new JObject();
            rows["creation"] = row;
            Game game = Game.Instance;
            CharacterBuildController screen = game.UI.CharacterBuildController;
            if (screen == null || screen.IsShow || screen.LevelUpController != null) { findings.Add("the new-character screen is not free"); yield break; }
            string[] before = game.Player.AllCharacters.Select(unit => unit.UniqueId).ToArray();
            int created = 0;
            bool committed = false;
            game.Player.CreateCustomCompanion(() => created++, null, true);
            LevelUpController controller = null;
            using (tentacles.Hold("the new-character screen", () =>
            {
                if (committed) return;
                if (screen.IsShow) screen.Show(false);
                if (screen.LevelUpController != null) screen.LevelUpController.Cancel();
            }))
            {
                foreach (object w in Frames(60)) yield return w;
                controller = screen.LevelUpController;
                if (controller == null || !screen.IsShow) { findings.Add("the new-character screen did not open"); yield break; }
                row["mode"] = controller.State.Mode.ToString();
                row["level"] = controller.State.NextLevel;
                Expect(controller.State.Mode == LevelUpState.CharBuildMode.CharGen && controller.State.NextLevel == 1, "the screen does not make a new character");
                BlueprintRace oread = BlueprintRoot.Instance.Progression.CharacterRaces.SingleOrDefault(race => race.AssetGuid == OreadRace);
                row["racesOffered"] = new JArray(BlueprintRoot.Instance.Progression.CharacterRaces.Select(race => (object)race.name).ToArray());
                if (oread == null) { findings.Add("the game's list of races has no Oread"); yield break; }
                var pages = new JArray();
                var chosen = new JArray();
                row["pages"] = pages;
                row["choices"] = chosen;
                var open = picks.ToList();
                Func<FeatureSelectionState, bool> choose = state =>
                {
                    string id = (state.Selection as BlueprintScriptableObject)?.AssetGuid;
                    Pick named = open.FirstOrDefault(pick => pick.Selection == id);
                    IFeatureSelectionItem[] offered = state.Selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                        .Where(item => item.Feature != null && state.Selection.CanSelect(controller.Preview, controller.State, state, item)).ToArray();
                    IFeatureSelectionItem choice = named == null ? FirstChoice(controller, state) : offered.FirstOrDefault(item => item.Feature.AssetGuid == named.Feature);
                    if (named != null) open.Remove(named);
                    var entry = new JObject { ["page"] = screen.CurrentPhase.ToString(), ["selection"] = (state.Selection as BlueprintScriptableObject)?.name, ["named"] = named != null,
                        ["offered"] = new JArray(offered.Select(item => (object)item.Feature.name).ToArray()), ["chosen"] = choice?.Feature.name };
                    chosen.Add(entry);
                    if (choice == null) return false;
                    screen.SetFeature(state, choice);
                    entry["taken"] = controller.State.Selections.Any(now => ReferenceEquals(now.Selection, state.Selection) && now.Selected &&
                        ReferenceEquals(now.SelectedItem.Feature, choice.Feature));
                    return true;
                };
                var order = new[] { StatType.Dexterity, StatType.Constitution, StatType.Strength, StatType.Wisdom, StatType.Intelligence, StatType.Charisma };
                for (int step = 0; step < 16; step++)
                {
                    CharBPhase.Type? page = screen.CurrentPhase;
                    pages.Add(page.ToString());
                    if (page == CharBPhase.Type.Portrait) screen.SetPortrait(BlueprintRoot.Instance.CharGen.Portraits.First());
                    else if (page == CharBPhase.Type.Race)
                    {
                        screen.SetGender(Gender.Female);
                        foreach (object w in Frames(5)) yield return w;
                        screen.SetRace(oread);
                        foreach (object w in Frames(10)) yield return w;
                        if (controller.State.CanSelectRaceStat) screen.SetRacialBonus(StatType.Dexterity);
                    }
                    else if (page == CharBPhase.Type.Class || page == CharBPhase.Type.ClassInChargen) screen.SetClass(ClassOf(FighterClass));
                    else if (page == CharBPhase.Type.Determinator || page == CharBPhase.Type.Skills || page == CharBPhase.Type.Abilities)
                    {
                        for (int guard = 0; guard < 200 && !controller.State.StatsDistribution.IsComplete(); guard++)
                            if (!order.Any(stat => controller.AddStatPoint(stat))) break;
                        SpendSkills(controller);
                    }
                    if (page == CharBPhase.Type.Determinator)
                        for (int guard = 0; guard < 20; guard++)
                        {
                            FeatureSelectionState next = screen.Determinators.FeatureCollections.FirstOrDefault(state => !state.Selected && state.CanSelectAnything(controller.State, controller.Preview));
                            if (next == null || !choose(next)) break;
                            foreach (object w in Frames(5)) yield return w;
                        }
                    foreach (object w in Frames(15)) yield return w;
                    if (page == CharBPhase.Type.Abilities) break;
                    typeof(CharacterBuildController).GetMethod("SetupButton", Any).Invoke(screen, null);
                    screen.ToNextPhase();
                    foreach (object w in Frames(18)) yield return w;
                    if (screen.CurrentPhase == page) { pages.Add("stayed"); break; }
                }
                row["raceSelected"] = controller.Preview.Progression.Race?.AssetGuid;
                for (int guard = 0; guard < 60; guard++)
                {
                    FeatureSelectionState next = controller.State.Selections.FirstOrDefault(state => !state.Selected && state.CanSelectAnything(controller.State, controller.Preview));
                    if (next == null || !choose(next)) break;
                    foreach (object w in Frames(2)) yield return w;
                }
                SpendSkills(controller);
                foreach (Kingmaker.Enums.Alignment alignment in Enum.GetValues(typeof(Kingmaker.Enums.Alignment)))
                    if (controller.State.CanSelectAlignment) screen.SelectAlignment(alignment);
                if (controller.State.CanSelectName) screen.SetName(CreatedOread);
                if (controller.State.CanSelectVoice) screen.SetVoice(BlueprintRoot.Instance.CharGen.FemaleVoices.First());
                row["namedChoicesNotOffered"] = new JArray(open.Select(pick => (object)pick.Selection).ToArray());
                row["complete"] = controller.State.IsComplete();
                Expect(open.Count == 0 && chosen.Where(one => (bool)one["named"]).All(one => (bool?)one["taken"] == true), "the screen did not offer or take every named Oread choice");
                if (!controller.State.IsComplete() || findings.Count != 0) { findings.Add("the new character was not finished on the screen"); yield break; }
                screen.Commit();
                committed = true;
                foreach (object w in Frames(60)) yield return w;
            }
            UnitEntityData made = game.Player.AllCharacters.SingleOrDefault(unit => !before.Contains(unit.UniqueId));
            row["callbacks"] = created;
            row["newCharacters"] = game.Player.AllCharacters.Count(unit => !before.Contains(unit.UniqueId));
            row["screenClosed"] = !screen.IsShow;
            row["name"] = made?.CharacterName;
            row["unit"] = made?.UniqueId;
            row["classLevel"] = made == null ? 0 : made.Descriptor.Progression.GetClassLevel(ClassOf(FighterClass));
            row["characterLevel"] = made == null ? 0 : made.Descriptor.Progression.CharacterLevel;
            Expect(made != null && created == 1 && made.CharacterName == CreatedOread && (int)row["classLevel"] == 1 && (int)row["characterLevel"] == 1,
                "the screen's Commit did not make exactly one first-level character");
            if (made == null) yield break;
            game.Player.AddCompanion(made);
            made.IsInGame = true;
            made.Position = OnFloor(game.Player.MainCharacter.Value.Position + Quaternion.Euler(0f, 90f, 0f) * Vector3.forward * 1.5f);
            foreach (object w in Frames(10)) yield return w;
            row["inParty"] = game.Player.PartyCharacters.Any(reference => reference.Value == made);
            row["hasView"] = made.View != null;
        }

        // The walkable map only follows the floor; a creature stands on the floor itself (the pointer's mask without the creatures' layer).
        private static Vector3 OnFloor(Vector3 wanted)
        {
            wanted = AstarPath.active.GetNearest(wanted).clampedPosition;
            RaycastHit under;
            return Physics.Raycast(wanted + Vector3.up * 1.5f, Vector3.down, out under, 3f, 2118913 & ~(1 << 10)) ? under.point : wanted;
        }

        private UnitEntityData TheCreatedOread()
        {
            return Game.Instance.Player.AllCharacters.Single(unit => unit.CharacterName == CreatedOread);
        }

        /// <summary>What a fault in the middle of the setup has to leave as it was: which creatures act by themselves, and the probe's own.</summary>
        private static class OreadWatch
        {
            internal static string[] Acting, Spawned;
            internal static int Silenced;
        }

        private static string[] ActingUnits() => Game.Instance.State.Units.Where(unit => unit != null && unit.IsBrainActive).Select(unit => unit.UniqueId)
            .OrderBy(id => id, StringComparer.Ordinal).ToArray();

        private IEnumerator<object> OreadTreacherousSetup()
        {
            var rows = new JObject();
            Record["oread"] = rows;
            string fault;
            ids.TryGetValue("fault", out fault);
            yield return GameSeconds(0.5);
            var races = ResourcesLibrary.GetBlueprints<BlueprintRace>().ToArray();
            if (fault == null)
            {
                foreach (object wait in RespecInto(rows, "intoAasimar", new Pick[0], null, null, null, races.Single(value => value.name == "AasimarRace"))) yield return wait;
                if (!RespecCommitted(rows, "intoAasimar")) yield break;
                UnitEntityData aasimarUnit = Game.Instance.Player.MainCharacter.Value;
                var aasimar = RacialState(aasimarUnit);
                rows["aasimar"] = aasimar;
                rows["aasimarPrerequisites"] = RacePrerequisites(aasimarUnit);
                Expect((int)aasimar["treacherousAbility"] == 0 && (int)aasimar["stoneFistAbility"] == 0 && !aasimar["racialFeatures"].Any(), "a real Aasimar has Oread traits");
            }
            foreach (object wait in RespecInto(rows, "intoOread", OreadPicks(true), null, null, null, races.Single(value => value.AssetGuid == OreadRace))) yield return wait;
            if (!RespecCommitted(rows, "intoOread")) yield break;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            rows["oreadState"] = RacialState(main);
            JudgeOread("retrained into Oread", (JObject)rows["oreadState"], true, 1, 0);
            if (fault != null)
            {
                foreach (object wait in UseTreacherous(rows, "interrupted", main, fault)) yield return wait;
                yield break;
            }
            JudgeTheJudge(rows, (JObject)rows["oreadState"]);
            rows["oreadPrerequisites"] = RacePrerequisites(main);
            JudgePrerequisites("retrained Oread", (JObject)rows["oreadPrerequisites"], main.Descriptor.Progression.Race.name);
            JudgePrerequisites("Aasimar", (JObject)rows["aasimarPrerequisites"], "AasimarRace");

            foreach (object wait in CreateOread(rows, OreadPicks(true))) yield return wait;
            if (findings.Count != 0) yield break;
            UnitEntityData made = TheCreatedOread();
            rows["createdState"] = RacialState(made);
            JudgeOread("created Oread", (JObject)rows["createdState"], true, 1, 0);
            rows["createdPrerequisites"] = RacePrerequisites(made);
            JudgePrerequisites("created Oread", (JObject)rows["createdPrerequisites"], made.Descriptor.Progression.Race.name);

            foreach (object wait in UseTreacherous(rows, "retrained", main, null)) yield return wait;
            // That patch ends here, so that the second use is judged on its own ground.
            foreach (var area in Game.Instance.State.AreaEffects.All.Where(value => value.Blueprint.AssetGuid == TreacherousArea).ToArray()) area.ForceEnd();
            yield return GameSeconds(0.5);
            rows["retrainedAfterUse"] = RacialState(main);
            JudgeOread("retrained Oread after the use", (JObject)rows["retrainedAfterUse"], true, 0, 0);
            foreach (object wait in UseTreacherous(rows, "created", made, null)) yield return wait;
            rows["beforeSave"] = RacialState(made);
            JudgeOread("created Oread before saving", (JObject)rows["beforeSave"], true, 0, 1);
            JArray patches = AllTreacherousAreas();
            rows["patchesWhenSaved"] = patches;
            Expect(patches.Count == 1 && (string)patches[0]["caster"] == made.UniqueId && (string)patches[0]["id"] == (string)rows["created"]["cast"]["areas"][0]["id"],
                "the patch to be saved is not the one from the created Oread's use: " + patches);
        }

        private void JudgePrerequisites(string label, JObject rows, string race)
        {
            string[] names = rows.Properties().Select(entry => entry.Name).ToArray();
            Expect(names.Any(name => name.EndsWith("needs AasimarRace", StringComparison.Ordinal)) && names.Any(name => !name.EndsWith("needs AasimarRace", StringComparison.Ordinal)),
                label + ": not both races are named by a prerequisite");
            foreach (JProperty entry in rows.Properties())
                Expect((bool)entry.Value == entry.Name.EndsWith("needs " + race, StringComparison.Ordinal), label + ": " + entry.Name + " = " + entry.Value);
        }

        /// <summary>Aims from seven places of the hall, then uses the ability once. The creatures around do not act meanwhile.</summary>
        private IEnumerable<object> UseTreacherous(JObject all, string key, UnitEntityData main, string fault)
        {
            var rows = new JObject();
            all[key] = rows;
            var silenced = new List<UnitEntityData>();
            string[] acting = ActingUnits();
            // Each way back is held before anything changes, so it is used however this ends.
            using (tentacles.Hold("silenced brains, " + key, () => Restore(silenced)))
            using (HoldNewUnits("witnesses, " + key))
            {
                SilenceOthers(silenced);
                rows["silenced"] = silenced.Count;
                rows["actingMeanwhile"] = ActingUnits().Length;
                if (fault == "silenced")
                {
                    OreadWatch.Acting = acting;
                    OreadWatch.Silenced = silenced.Count;
                    SpawnFriendly("TerrainInside", OnFloor(main.Position + Vector3.forward * 1.5f));
                    OreadWatch.Spawned = spawned.Select(unit => unit.UniqueId).ToArray();
                    yield return GameSeconds(0.3);
                    throw new InvalidOperationException("injected fault after silencing");
                }
                foreach (object wait in AimAndUse(rows, main)) yield return wait;
            }
            yield return GameSeconds(0.3);
        }

        /// <summary>After a setup that failed in its middle: the creatures act by themselves as before, and nothing of the probe is left.</summary>
        private IEnumerator<object> OreadTreacherousAfterFault()
        {
            var rows = new JObject();
            Record["afterFault"] = rows;
            for (int frame = 0; frame < 10; frame++) yield return null;
            string[] now = ActingUnits(), before = OreadWatch.Acting ?? new string[0];
            string[] present = Game.Instance.State.Units.Where(unit => unit != null).Select(unit => unit.UniqueId).ToArray();
            rows["silencedAtFault"] = OreadWatch.Silenced;
            rows["actingBefore"] = before.Length;
            rows["actingNow"] = now.Length;
            rows["stillSilent"] = new JArray(before.Where(id => present.Contains(id) && !now.Contains(id)).Cast<object>().ToArray());
            rows["spawnedAtFault"] = (OreadWatch.Spawned ?? new string[0]).Length;
            rows["spawnedLeft"] = new JArray((OreadWatch.Spawned ?? new string[0]).Where(present.Contains).Cast<object>().ToArray());
            Expect(OreadWatch.Silenced > 0 && before.Length > 0 && (int)rows["spawnedAtFault"] == 1, "the fault came before anything was changed");
            Expect(!rows["stillSilent"].Any(), "creatures stay silent after the fault");
            Expect(!rows["spawnedLeft"].Any(), "a creature of the probe is left after the fault");
        }

        private IEnumerable<object> AimAndUse(JObject rows, UnitEntityData main)
        {
            var aimed = new AbilityData(main.Descriptor.Abilities.GetAbility(ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(TreacherousAbility)));
            // Every creature of the area stands on ground that a character can walk on, so the same rule has to take it.
            rows["standing"] = new JArray(Game.Instance.State.Units.Where(unit => unit != null && unit.IsInGame && unit.View != null).Select(unit =>
            {
                JObject row = GroundAt(unit.Position);
                row["unit"] = unit.Blueprint.name;
                Vector3? floor = FloorAt(unit.Position);
                row["onFloor"] = floor != null;
                row["aboveFloor"] = floor == null ? null : (JToken)Math.Round(unit.Position.y - floor.Value.y, 3);
                return row;
            }));
            Expect(rows["standing"].All(row => (bool)row["taken"] && (bool)row["onFloor"]), "the place of a standing creature is no ground to the rule: " +
                rows["standing"].Where(row => !(bool)row["taken"] || !(bool)row["onFloor"]).Select(row => row.ToString(Newtonsoft.Json.Formatting.None)).FirstOrDefault());
            var surveys = new JArray();
            rows["surveys"] = surveys;
            Vector3 home = main.Position;
            Vector3? accepted = null, castFrom = null, castAt = null;
            // From where the character stands, then from six other walkable places around it.
            for (int place = 0; place < 7; place++)
            {
                Vector3 wanted = place == 0 ? home : home + Quaternion.Euler(0f, place * 60f, 0f) * Vector3.forward * 4f;
                if (place != 0) wanted = OnFloor(wanted);
                main.Position = wanted;
                yield return GameSeconds(0.3);
                JObject survey = GroundSurvey(main, aimed, out accepted);
                survey["metersFromHome"] = Math.Round((main.Position - home).magnitude, 1);
                survey["casterAboveFloor"] = FloorAt(main.Position) == null ? null : (JToken)Math.Round(main.Position.y - FloorAt(main.Position).Value.y, 3);
                surveys.Add(survey);
                Expect(survey["refusals"].Children<JProperty>().All(one => one.Name == "out of reach"), "a spot on real ground is refused: " + survey["refusals"].ToString(Newtonsoft.Json.Formatting.None));
                Expect((int)survey["unexplained"] == 0, survey["unexplained"] + " spots are refused without a reason or accepted against one");
                if (accepted != null && castAt == null) { castFrom = main.Position; castAt = accepted; }
            }
            Expect(castAt != null, "no spot within reach can be targeted from any of the seven places");
            main.Position = castFrom ?? home;
            yield return GameSeconds(0.3);
            if (castAt == null) yield break;
            Vector3 aim = castAt.Value - main.Position;
            main.ForceLookAt(castAt.Value);
            UnitEntityData inside = SpawnFriendly("TerrainInside", main.Position + aim.normalized * 1.8f);
            UnitEntityData outside = SpawnFriendly("TerrainOutside", main.Position - aim.normalized * 7f);
            inside.IsBrainActive = outside.IsBrainActive = false;
            yield return GameSeconds(0.5);
            var cast = new JObject { ["usesBefore"] = UsesLeft(main, TreacherousUses), ["insideBefore"] = Footing(inside), ["outsideBefore"] = Footing(outside) };
            rows["cast"] = cast;
            var data = new AbilityData(main.Descriptor.Abilities.GetAbility(ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(TreacherousAbility)));
            cast["action"] = data.ActionType.ToString();
            Vector3 point = castAt.Value;
            var orders = new JArray();
            cast["orders"] = orders;
            UnitUseAbility command = null;
            // A second order is given only if the game drops the first before it acts; both are recorded.
            for (int attempt = 0; attempt < 2 && (command == null || !command.IsActed); attempt++)
            {
                yield return Until("the character to be free", () => main.Commands.Raw.All(value => value == null || value.IsFinished) && main.Descriptor.State.CanAct, 20);
                var order = new JObject();
                orders.Add(order);
                command = new UnitUseAbility(data, new TargetWrapper(point));
                UnitUseAbility given = command;
                order["canTarget"] = data.CanTarget(given.Target);
                order["available"] = data.IsAvailableForCast;
                main.Commands.InterruptAll(true);
                main.Commands.Run(given);
                order["approachRadius"] = Math.Round(given.ApproachRadius, 2);
                order["closeEnough"] = given.IsUnitEnoughClose;
                var course = new JArray();
                order["course"] = course;
                string last = null;
                yield return Until("the order to end", () =>
                {
                    var now = new JObject { ["started"] = given.IsStarted, ["acted"] = given.IsActed, ["finished"] = given.IsFinished, ["result"] = given.Result.ToString(),
                        ["canAct"] = main.Descriptor.State.CanAct, ["mode"] = Game.Instance.CurrentMode.ToString(), ["stillHeld"] = main.Commands.Raw.Contains(given),
                        ["otherCommands"] = new JArray(main.Commands.Raw.Where(value => value != null && !ReferenceEquals(value, given)).Select(value => (object)value.GetType().Name).ToArray()) };
                    string text = now.ToString(Newtonsoft.Json.Formatting.None);
                    if (text != last && course.Count < 20) { last = text; now["seconds"] = Math.Round(Now(), 2); course.Add(now); }
                    return given.IsFinished && (given.ExecutionProcess == null || given.ExecutionProcess.IsEnded);
                }, 20);
            }
            yield return GameSeconds(1);
            cast.Merge(Used(command));
            cast["standardCooldown"] = Math.Round(main.CombatState.Cooldown.StandardAction, 1);
            cast["usesAfter"] = UsesLeft(main, TreacherousUses);
            cast["areas"] = TreacherousAreas(main);
            cast["aimedAt"] = point.ToString("F2");
            cast["insideAfter"] = Footing(inside);
            cast["outsideAfter"] = Footing(outside);
            cast["availableAgain"] = data.IsAvailableForCast;
            Expect((string)cast["action"] == "Standard" && (int)cast["usesBefore"] == 1 && (int)cast["usesAfter"] == 0 && !(bool)cast["availableAgain"], "the use was not spent once: " + cast);
            Expect(((JArray)cast["areas"]).Count == 1 && (bool)cast["insideAfter"]["difficultTerrain"] && !(bool)cast["insideBefore"]["difficultTerrain"] &&
                !(bool)cast["outsideAfter"]["difficultTerrain"], "the ground is not difficult inside the area only");
            Expect(((JArray)cast["areas"]).All(area => (string)area["position"] == (string)cast["aimedAt"]), "the area does not lie where the floor was touched");
        }

        private IEnumerator<object> OreadTreacherousLoaded()
        {
            var rows = new JObject();
            Record["oreadLoaded"] = rows;
            yield return GameSeconds(0.5);
            UnitEntityData made = TheCreatedOread();
            rows["loaded"] = RacialState(made);
            JudgeOread("created Oread after loading", (JObject)rows["loaded"], true, 0, 1);
            // The same patch as in the process that saved it: compared with patchesWhenSaved by its ID, its caster and its place.
            JArray patches = AllTreacherousAreas();
            rows["patchesAfterLoading"] = patches;
            Expect(patches.Count == 1 && (string)patches[0]["caster"] == made.UniqueId, "after loading, the created Oread's patch is not the only one: " + patches);
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            rows["retrainedLoaded"] = RacialState(main);
            JudgeOread("retrained Oread after loading", (JObject)rows["retrainedLoaded"], true, 0, 0);
            foreach (bool back in new[] { false, true })
            {
                string key = back ? "retrainedBack" : "retrainedOut";
                foreach (object wait in RespecInto(rows, key, OreadPicks(back), null, null, null, null, TheCreatedOread())) yield return wait;
                if (!RespecCommitted(rows, key)) yield break;
                made = TheCreatedOread();
                yield return GameSeconds(0.3);
                rows[key + "State"] = RacialState(made);
                JudgeOread(key, (JObject)rows[key + "State"], back, back ? 0 : 1, 0);
                rows[key + "Patches"] = AllTreacherousAreas();
                Expect(!rows[key + "Patches"].Any(), key + ": a patch is left: " + rows[key + "Patches"]);
            }
            Kingmaker.Controllers.Rest.RestController.ApplyRest(made.Descriptor);
            rows["afterRest"] = RacialState(made);
            JudgeOread("after a rest", (JObject)rows["afterRest"], true, 1, 0);
        }
    }
}
