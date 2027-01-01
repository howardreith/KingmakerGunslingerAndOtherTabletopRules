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
    /// Known issue S10-D: a character retrained into an Oread with Treacherous Earth uses it on the real floor of an authored
    /// hall, is saved and loaded, and retrains out and back. Retraining is the game's own (Player.RespecCompanion).
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string OreadRace = "7ef60bcda0204429bf4859e2faa3cbf8", OreadHeritages = "e115e1e0a17a4aceb001000000000002",
            OreadGeneral = "e115e1e0a17a4aceb001000000000008", OreadEnergySlot = "e117e1e0a17a4acec001000000000004", OreadAffinitySlot = "e117e1e0a17a4acec001000000000005",
            OreadSpellSlot = "e117e1e0a17a4acec001000000000006", OreadEnergyKept = "e117e1e0a17a4acec001000000000014", OreadAffinityKept = "e117e1e0a17a4acec001000000000015",
            OreadSpellKept = "e117e1e0a17a4acec001000000000016", TreacherousChoice = "e117e1e0a17a4acec001000000000031", TreacherousUses = "e118e1e0a17a4acec001000000000008",
            TreacherousAbility = "e118e1e0a17a4acec001000000000009", TreacherousBuff = "e118e1e0a17a4acec001000000000010", TreacherousArea = "e118e1e0a17a4acec001000000000011",
            StoneFistAbility = "991d605c411343308177004ed88aa693", StoneFistUses = "e90357b48674496da461a8f36a1080a3";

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
                ["retainedChosen"] = d.Progression.Features.Enumerable.Count(fact => fact.Blueprint.AssetGuid == OreadSpellKept)
            };
        }

        private void JudgeOread(string label, JObject state, bool treacherous)
        {
            Expect((string)state["raceGuid"] == OreadRace, label + ": the race is " + state["race"]);
            Expect((int)state["treacherousAbility"] == (treacherous ? 1 : 0) && (int)state["treacherousChosen"] == (treacherous ? 1 : 0) &&
                (int)state["stoneFistAbility"] == (treacherous ? 0 : 1) && (int)state["retainedChosen"] == (treacherous ? 0 : 1),
                label + ": the racial ability or its replacement is missing or present twice: " + state.ToString(Newtonsoft.Json.Formatting.None));
            Expect(state["racialFeatures"].Children<JProperty>().All(entry => (int)entry.Value == 1), label + ": a racial trait was granted twice");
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

        private static JArray TreacherousAreas() => new JArray(Game.Instance.State.AreaEffects.All.Where(area => area.Blueprint.AssetGuid == TreacherousArea)
            .Select(area => new JObject { ["id"] = area.UniqueId, ["position"] = area.View == null ? null : area.View.transform.position.ToString("F2") }));

        private static JObject Footing(UnitEntityData unit) => new JObject
        {
            ["terrainBuffs"] = unit.Descriptor.Buffs.RawFacts.Count(buff => buff.Blueprint.AssetGuid == TreacherousBuff),
            ["difficultTerrain"] = unit.Descriptor.State.HasCondition(UnitCondition.DifficultTerrain)
        };

        private const string GroundRuntime = "KingmakerGunslinger.ElementalRaces.ElementalTreacherousGroundRuntime";

        // Whether the product takes this spot for walkable ground, and how far above the nearest walkable ground of the area map it lies.
        private static JObject GroundAt(Vector3 point)
        {
            object[] arguments = { point, null };
            bool taken = (bool)Product(GroundRuntime).GetMethod("TryGround", Any).Invoke(null, arguments);
            Pathfinding.NNInfo near = AstarPath.active.GetNearest(point);
            return new JObject { ["taken"] = taken, ["aboveWalkable"] = Math.Round(point.y - near.clampedPosition.y, 3),
                ["besideWalkable"] = Math.Round(new Vector2(point.x - near.clampedPosition.x, point.z - near.clampedPosition.z).magnitude, 3) };
        }

        // The floor that the rule finds for this place, or nothing.
        private static Vector3? FloorAt(Vector3 point)
        {
            var arguments = new object[] { point, 0.1f, 0.5f, null };
            return (bool)Product("KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesGround").GetMethod("FloorAt", Any).Invoke(null, arguments) ? (Vector3?)arguments[3] : null;
        }

        // Every condition of the rule that this spot fails, each asked on its own. None means that the rule has to accept it.
        private static JArray Refusals(UnitEntityData caster, AbilityData ability, Vector3 point)
        {
            Type ground = Product(GroundRuntime);
            object[] from = { caster.Position, null }, to = { point, null };
            bool origin = (bool)ground.GetMethod("TryGround", Any).Invoke(null, from), target = (bool)ground.GetMethod("TryGround", Any).Invoke(null, to);
            var reasons = new JArray();
            if (!origin) reasons.Add("no walkable ground under the caster");
            if (!target) reasons.Add("no walkable ground above or below the spot");
            if (FloorAt(point) == null) reasons.Add("no floor at the spot");
            point = FloorAt(point) ?? point;
            if (Vector3.Distance(caster.Position, point) > ability.GetApproachDistance()) reasons.Add("out of reach");
            if (Kingmaker.Visual.FogOfWar.LineOfSightGeometry.Instance.HasObstacle(caster.Position, point, 0)) reasons.Add("something stands between");
            if (origin && target && !(bool)ground.GetMethod("ConnectedSurface", Any).Invoke(null, new[] { from[1], to[1] })) reasons.Add("no straight walkable way");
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
                row["distance"] = Math.Round(Vector3.Distance(caster.Position, aim), 2);
                spots.Add(row);
                if ((bool)row["canTarget"] && accepted == null && body == null && (aim - caster.Position).magnitude > 0.8f) accepted = aim;
            }
            JObject[] floor = spots.OfType<JObject>().Where(row => (bool)row["floor"]).ToArray();
            return new JObject { ["caster"] = GroundAt(caster.Position), ["reach"] = Math.Round(ability.GetApproachDistance(), 2), ["spots"] = spots.Count, ["withFloor"] = floor.Length,
                ["targetable"] = floor.Count(row => (bool)row["canTarget"]),
                ["touched"] = new JObject(floor.GroupBy(row => (string)row["touched"]).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group =>
                    new JProperty(group.Key, group.Count(row => (bool)row["canTarget"]) + " of " + group.Count()))),
                ["refusals"] = new JObject(floor.Where(row => !(bool)row["canTarget"]).GroupBy(row => string.Join(" + ", row["refusedFor"].Select(value => (string)value).ToArray()))
                    .OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => new JProperty(group.Key.Length == 0 ? "none found" : group.Key, group.Count()))),
                ["unexplained"] = floor.Count(row => (bool)row["canTarget"] != (((JArray)row["refusedFor"]).Count == 0)), ["takenForGround"] = floor.Count(row => (bool)row["taken"]), ["rows"] = spots };
        }

        private IEnumerator<object> OreadTreacherousSetup()
        {
            var rows = new JObject();
            Record["oread"] = rows;
            yield return GameSeconds(0.5);
            var races = ResourcesLibrary.GetBlueprints<BlueprintRace>().ToArray();
            foreach (object wait in RespecInto(rows, "intoAasimar", new Pick[0], null, null, null, races.Single(value => value.name == "AasimarRace"))) yield return wait;
            if (!RespecCommitted(rows, "intoAasimar")) yield break;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var aasimar = RacialState(main);
            rows["aasimar"] = aasimar;
            rows["aasimarPrerequisites"] = RacePrerequisites(main);
            Expect((int)aasimar["treacherousAbility"] == 0 && (int)aasimar["stoneFistAbility"] == 0 && !aasimar["racialFeatures"].Any(), "a real Aasimar has Oread traits");

            foreach (object wait in RespecInto(rows, "intoOread", OreadPicks(true), null, null, null, races.Single(value => value.AssetGuid == OreadRace))) yield return wait;
            if (!RespecCommitted(rows, "intoOread")) yield break;
            main = Game.Instance.Player.MainCharacter.Value;
            rows["oreadState"] = RacialState(main);
            JudgeOread("retrained into Oread", (JObject)rows["oreadState"], true);
            rows["oreadPrerequisites"] = RacePrerequisites(main);
            foreach (JProperty entry in rows["oreadPrerequisites"].Children<JProperty>())
                Expect((bool)entry.Value == entry.Name.EndsWith("needs " + main.Descriptor.Progression.Race.name, StringComparison.Ordinal), "Oread: " + entry.Name + " = " + entry.Value);
            foreach (JProperty entry in rows["aasimarPrerequisites"].Children<JProperty>())
                Expect((bool)entry.Value == entry.Name.EndsWith("needs AasimarRace", StringComparison.Ordinal), "Aasimar: " + entry.Name + " = " + entry.Value);

            var silenced = SilenceOthers();
            main.IsBrainActive = false;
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
                if (place != 0)
                {
                    wanted = AstarPath.active.GetNearest(wanted).clampedPosition;
                    RaycastHit under;
                    // The walkable map only follows the floor; a creature stands on the floor itself (the pointer's mask without the creatures' layer).
                    if (Physics.Raycast(wanted + Vector3.up * 1.5f, Vector3.down, out under, 3f, 2118913 & ~(1 << 10))) wanted = under.point;
                }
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
            if (castAt == null) { Restore(silenced); main.IsBrainActive = true; yield break; }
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
            cast["areas"] = TreacherousAreas();
            cast["aimedAt"] = point.ToString("F2");
            cast["insideAfter"] = Footing(inside);
            cast["outsideAfter"] = Footing(outside);
            cast["availableAgain"] = data.IsAvailableForCast;
            Expect((string)cast["action"] == "Standard" && (int)cast["usesBefore"] == 1 && (int)cast["usesAfter"] == 0 && !(bool)cast["availableAgain"], "the use was not spent once: " + cast);
            Expect(((JArray)cast["areas"]).Count == 1 && (bool)cast["insideAfter"]["difficultTerrain"] && !(bool)cast["insideBefore"]["difficultTerrain"] &&
                !(bool)cast["outsideAfter"]["difficultTerrain"], "the ground is not difficult inside the area only");
            Expect(((JArray)cast["areas"]).All(area => (string)area["position"] == (string)cast["aimedAt"]), "the area does not lie where the floor was touched");
            Restore(silenced);
            main.IsBrainActive = true;
            RemoveSpawned();
            yield return GameSeconds(0.3);
            rows["beforeSave"] = RacialState(main);
        }

        private IEnumerator<object> OreadTreacherousLoaded()
        {
            var rows = new JObject();
            Record["oreadLoaded"] = rows;
            yield return GameSeconds(0.5);
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            rows["loaded"] = RacialState(main);
            rows["areas"] = TreacherousAreas();
            JudgeOread("after loading", (JObject)rows["loaded"], true);
            Expect((int)rows["loaded"]["treacherousUses"] == 0, "loading gave the spent use back");
            Expect(((JArray)rows["areas"]).Count == 1, "the area did not come back exactly once");
            foreach (bool back in new[] { false, true })
            {
                string key = back ? "retrainedBack" : "retrainedOut";
                foreach (object wait in RespecInto(rows, key, OreadPicks(back), null)) yield return wait;
                if (!RespecCommitted(rows, key)) yield break;
                main = Game.Instance.Player.MainCharacter.Value;
                yield return GameSeconds(0.3);
                rows[key + "State"] = RacialState(main);
                rows[key + "Areas"] = TreacherousAreas();
                JudgeOread(key, (JObject)rows[key + "State"], back);
                Expect((int)rows[key + "State"]["treacherousUses"] <= (back ? 1 : -1), key + ": the pool of the replaced trait stayed, or holds more than one use");
            }
            Kingmaker.Controllers.Rest.RestController.ApplyRest(main.Descriptor);
            rows["afterRest"] = RacialState(main);
            Expect((int)rows["afterRest"]["treacherousUses"] == 1, "a rest does not leave exactly one use");
        }
    }
}
