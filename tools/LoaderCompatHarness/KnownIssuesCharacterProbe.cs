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
    /// Known issues S10-B, S10-C and S10-D: the Fighter's Firearms group on the real level-up screen, retraining into and out
    /// of Toxicant / Gun Chemist above level 6, and an Oread with Treacherous Earth. Characters are built with the game's own
    /// retraining (Player.RespecCompanion) and level-up controller.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        // ---- S10-D ----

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

        /// <summary>
        /// Where Treacherous Earth can be aimed from here: the floor under 72 spots within reach, read with the colliders that the game's
        /// own pointer uses (PointerController, mask 2118913), and the ability's own answer for each.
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
                JObject row = GroundAt(hit.point);
                row["floor"] = true;
                row["canTarget"] = ability.CanTarget(new TargetWrapper(hit.point));
                spots.Add(row);
                if ((bool)row["canTarget"] && accepted == null && (hit.point - caster.Position).magnitude > 0.8f) accepted = hit.point;
            }
            JObject[] floor = spots.OfType<JObject>().Where(row => (bool)row["floor"]).ToArray();
            return new JObject { ["caster"] = GroundAt(caster.Position), ["reach"] = Math.Round(ability.GetApproachDistance(), 2), ["spots"] = spots.Count, ["withFloor"] = floor.Length,
                ["targetable"] = floor.Count(row => (bool)row["canTarget"]), ["takenForGround"] = floor.Count(row => (bool)row["taken"]), ["rows"] = spots };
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
                return row;
            }));
            var surveys = new JArray();
            rows["surveys"] = surveys;
            Vector3 home = main.Position;
            Vector3? accepted = null, castFrom = null, castAt = null;
            // From where the character stands, then from six other walkable places around it.
            for (int place = 0; place < 7; place++)
            {
                Vector3 wanted = place == 0 ? home : home + Quaternion.Euler(0f, place * 60f, 0f) * Vector3.forward * 4f;
                main.Position = place == 0 ? home : (Vector3)AstarPath.active.GetNearest(wanted).clampedPosition;
                yield return GameSeconds(0.3);
                JObject survey = GroundSurvey(main, aimed, out accepted);
                survey["metersFromHome"] = Math.Round((main.Position - home).magnitude, 1);
                surveys.Add(survey);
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
            cast["insideAfter"] = Footing(inside);
            cast["outsideAfter"] = Footing(outside);
            cast["availableAgain"] = data.IsAvailableForCast;
            Expect((string)cast["action"] == "Standard" && (int)cast["usesBefore"] == 1 && (int)cast["usesAfter"] == 0 && !(bool)cast["availableAgain"], "the use was not spent once: " + cast);
            Expect(((JArray)cast["areas"]).Count == 1 && (bool)cast["insideAfter"]["difficultTerrain"] && !(bool)cast["insideBefore"]["difficultTerrain"] &&
                !(bool)cast["outsideAfter"]["difficultTerrain"], "the ground is not difficult inside the area only");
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

        // ---- S10-C ----

        /// <summary>Everything whose prerequisite is a Mutagen feature, and whether this character meets it.</summary>
        private static JObject MutagenPrerequisites(UnitEntityData unit)
        {
            var rows = new JObject();
            foreach (BlueprintFeature feature in ResourcesLibrary.GetBlueprints<BlueprintFeature>().OrderBy(value => value.AssetGuid, StringComparer.Ordinal))
                foreach (PrerequisiteFeature needed in feature.ComponentsArray.OfType<PrerequisiteFeature>().Where(value => value.Feature != null && value.Feature.AssetGuid == MutagenGuid))
                    rows[feature.name] = needed.Check(null, unit.Descriptor, null);
            return rows;
        }

        private IEnumerator<object> GunChemistHighRetrain()
        {
            Game.Instance.IsPaused = true;
            var alchemist = Asset<BlueprintCharacterClass>(AlchemistClassGuid);
            var pair = Asset<BlueprintArchetype>(ToxicantPairGuid);
            var plain = Asset<BlueprintArchetype>(GunChemistArchetypeGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var pool = (BlueprintAbilityResource)Member(set, "Resource");
            var wanted = new[] { ((BlueprintScriptableObject)Member(set, "RepeatFire")).name, "DiscoverySelection", Asset<BlueprintFeatureSelection>(PoisonImprovement).name };
            var rows = new JObject();
            Record["highRetrain"] = rows;
            // The character is always retrained from the level reached before, so every step after the first starts above level 6.
            foreach (var step in new[]
            {
                new { Name = "alchemist", Archetype = (BlueprintArchetype)null, Level = 8 }, new { Name = "intoPair", Archetype = pair, Level = 8 },
                new { Name = "outToAlchemist", Archetype = (BlueprintArchetype)null, Level = 7 }, new { Name = "gunChemist", Archetype = plain, Level = 7 },
                new { Name = "backIntoPair", Archetype = pair, Level = 10 }
            })
            {
                UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
                int before = main.Descriptor.Progression.CharacterLevel;
                foreach (object wait in RespecInto(rows, step.Name, new Pick[0], null, alchemist, (controller, evidence) => CompleteRespec(controller, evidence, step.Archetype))) yield return wait;
                if (!RespecCommitted(rows, step.Name)) yield break;
                main = Game.Instance.Player.MainCharacter.Value;
                main.Descriptor.Stats.Intelligence.BaseValue = 18;
                var row = new JObject { ["retrainedFromLevel"] = before };
                rows[step.Name + "State"] = row;
                var levels = new JArray();
                row["levels"] = levels;
                for (int level = 2; level <= step.Level; level++)
                {
                    var one = new JObject { ["level"] = level };
                    levels.Add(one);
                    LevelWith(main, alchemist, level, new Pick[0], one, false, null, false, true);
                    Expect((bool)one["nativeLevelUpComplete"], step.Name + " level " + level + ": a choice was left open");
                    if (level == 6 && step.Archetype == pair)
                    {
                        string[] chosen = one["automaticPicks"].Select(pick => (string)pick["selection"]).ToArray();
                        one["choices"] = new JArray(chosen);
                        Expect(wanted.All(name => chosen.Count(value => value == name) == 1), step.Name + " level 6: Repeat Fire, a discovery and a poison improvement were not each offered once");
                    }
                    yield return null;
                }
                Kingmaker.Controllers.Rest.RestController.ApplyRest(main.Descriptor);
                row["mutagenPrerequisites"] = MutagenPrerequisites(main);
                bool mutagen = step.Archetype == null;
                Expect(row["mutagenPrerequisites"].Any() && row["mutagenPrerequisites"].Children<JProperty>().All(entry => (bool)entry.Value == (mutagen || step.Archetype == plain && HasGuid(main, MutagenGuid))),
                    step.Name + ": something that needs Mutagen judges it wrongly");
                if (step.Archetype == pair)
                {
                    CheckStackLevel(main, step.Level, row);
                    int ordnance = pool.GetMaxAmount(main.Descriptor), poison = Asset<BlueprintAbilityResource>(PoisonResource).GetMaxAmount(main.Descriptor);
                    row["pools"] = new JObject { ["ordnance"] = Uses(main), ["ordnanceMaximum"] = ordnance, ["poison"] = Poison(main), ["poisonMaximum"] = poison };
                    int expected = step.Level + main.Descriptor.Stats.Intelligence.Bonus;
                    row["levelPlusIntelligence"] = expected;
                    Expect(Uses(main) == ordnance && ordnance == expected && Poison(main) == poison && poison == expected, step.Name + ": the two pools are not level plus Intelligence");
                    foreach (object wait in SpendBothPools(main, step.Name, row)) yield return wait;
                }
                else
                {
                    row["state"] = DescribeStack(main);
                    Expect(((JArray)row["state"]["archetypes"]).Values<string>().SequenceEqual(step.Archetype == null ? new string[0] : new[] { step.Archetype.AssetGuid }),
                        step.Name + ": archetypes " + row["state"]["archetypes"]);
                    Expect((bool)row["state"]["ordnance"] == (step.Archetype == plain) && !(bool)row["state"]["secretion"] && (bool)row["state"]["mutagen"] == HasGuid(main, MutagenGuid) &&
                        (step.Archetype != null || (bool)row["state"]["mutagen"] && (bool)row["state"]["bombs"]) && !row["state"]["improvements"].Any(),
                        step.Name + ": something of the pair stayed, or the class's own features are missing");
                }
            }
            rows["saved"] = DescribeStack(Game.Instance.Player.MainCharacter.Value);
        }

        private IEnumerable<object> SpendBothPools(UnitEntityData unit, string label, JObject row)
        {
            var ammunition = new AmmunitionScope();
            unit.IsBrainActive = false;
            ItemEntityWeapon held = null;
            try
            {
                ammunition.Exactly(5, 5, 0);
                held = Equip(unit, Firearm("Pistol"));
                SetRounds(held, false);
                yield return GameSeconds(0.5);
                int poison = Poison(unit), ordnance = Uses(unit);
                Toggle(unit).IsOn = true;
                row["infusedReload"] = ProductReload(unit, ammunition.Powder, ammunition.Ball);
                Toggle(unit).IsOn = false;
                row["reloadSpent"] = new JObject { ["ordnance"] = ordnance - Uses(unit), ["poison"] = poison - Poison(unit) };
                var coating = new JObject();
                row["coating"] = coating;
                foreach (object wait in UsePoison(unit, PoisonWeaponAbility, unit, coating)) yield return wait;
                Expect((int)row["reloadSpent"]["ordnance"] == 1 && (int)row["reloadSpent"]["poison"] == 0, label + ": infusing did not spend one ordnance use only");
                Expect((int?)coating["poisonSpent"] == 1 && (int?)coating["ordnanceSpent"] == 0, label + ": coating did not spend one toxin use only");
            }
            finally
            {
                if (held != null) { unit.Body.PrimaryHand.RemoveItem(false); held.Dispose(); }
                ammunition.Dispose();
                Game.Instance.IsPaused = true;
            }
        }

        private IEnumerator<object> GunChemistHighRetrainLoaded()
        {
            yield return GameSeconds(0.5);
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var row = new JObject();
            Record["highRetrainLoaded"] = row;
            CheckStackLevel(main, 10, row);
            row["pools"] = new JObject { ["ordnance"] = Uses(main), ["poison"] = Poison(main) };
            // One use of each was spent before the save.
            int left = 10 + main.Descriptor.Stats.Intelligence.Bonus - 1;
            row["expectedLeft"] = left;
            Expect(Uses(main) == left && Poison(main) == left, "the pools changed across the save: " + row["pools"]);
            row["mutagenPrerequisites"] = MutagenPrerequisites(main);
            Expect(row["mutagenPrerequisites"].Children<JProperty>().All(entry => !(bool)entry.Value), "something that needs Mutagen accepts the pair after loading");
        }

        // ---- S10-B ----

        /// <summary>The game's own level-up screen for a Fighter: the new group at level 5 and the rank at level 9.</summary>
        private IEnumerator<object> FighterFirearmScreen()
        {
            var rows = new JObject();
            Record["screen"] = rows;
            var photos = new JArray();
            rows["screenshots"] = photos;
            var game = Game.Instance;
            game.IsPaused = true;
            UnitEntityData unit = TrainedFighter("FirearmsOnScreen", Near(2f, 0f), 4, null, rows);
            foreach (bool raise in new[] { false, true })
            {
                int level = raise ? 9 : 5;
                if (raise) Advance(unit, 5, 8, new Dictionary<int, string[]> { [5] = new[] { FirearmTrainingGuid } }, rows);
                var row = new JObject { ["ranksBefore"] = TrainingRanks(unit) };
                rows["level" + level] = row;
                foreach (object wait in GroupOnScreen(unit, level, raise ? RaiseGroupSelection : NewGroupSelection, row, photos)) yield return wait;
                Expect(row["refused"] == null, "level " + level + ": " + row["refused"]);
                Expect((bool?)row["shown"] == true && (bool?)row["chosen"] == true, "level " + level + ": Firearms is not on the screen or cannot be chosen there");
                Expect((int?)row["previewRank"] == (raise ? 2 : 1), "level " + level + ": the preview holds rank " + row["previewRank"]);
            }
            RemoveSpawned();
        }

        private IEnumerable<object> GroupOnScreen(UnitEntityData unit, int level, string selection, JObject row, JArray photos)
        {
            var game = Game.Instance;
            CharacterBuildController screen = game.UI.CharacterBuildController;
            if (screen == null || screen.IsShow || screen.LevelUpController != null || string.IsNullOrEmpty(evidenceDirectory)) { row["refused"] = "the build screen is not available"; yield break; }
            typeof(UnitProgressionData).GetProperty("Experience").SetValue(unit.Descriptor.Progression, game.BlueprintRoot.Progression.XPTable.GetBonus(level), null);
            var oldUnit = screen.Unit;
            var oldController = game.UI.LevelUpController;
            LevelUpController controller = null;
            try
            {
                screen.HandleLevelUpStart(unit.Descriptor, null, () => { });
                controller = screen.LevelUpController;
                if (controller == null || !screen.IsShow) { row["refused"] = "the level-up screen did not open"; yield break; }
                foreach (object wait in Frames(20)) yield return wait;
                screen.SetClass(FighterBlueprint);
                foreach (object wait in Frames(20)) yield return wait;
                for (int phase = 0; phase < 7 && screen.CurrentPhase != CharBPhase.Type.Abilities; phase++)
                {
                    var previous = screen.CurrentPhase;
                    if (previous == CharBPhase.Type.Skills)
                        foreach (StatType skill in StatTypeHelper.Skills)
                            for (int left = controller.State.SkillPointsRemaining; left > 0; left = controller.State.SkillPointsRemaining)
                            {
                                screen.SpendSkillPoint(skill, true);
                                if (controller.State.SkillPointsRemaining >= left) break;
                            }
                    typeof(CharacterBuildController).GetMethod("SetupButton", Any).Invoke(screen, null);
                    screen.ToNextPhase();
                    foreach (object wait in Frames(18)) yield return wait;
                    if (screen.CurrentPhase == previous) break;
                }
                row["phase"] = screen.CurrentPhase.ToString();
                if (screen.CurrentPhase != CharBPhase.Type.Abilities) { row["refused"] = "the feature page was not reached"; yield break; }
                var selector = (CharBFeatureSelector)Member(screen.Abilities, "m_Selector");
                var switcher = (CharBSelectionSwitchFeatures)Member(screen.Abilities, "m_CollectionSwitcher");
                var collections = (List<FeatureSelectionState>)Member(switcher, "m_ShowedFeatureCollections");
                int index = collections.FindIndex(state => (state.Selection as BlueprintScriptableObject)?.AssetGuid == selection);
                if (index < 0 || index >= switcher.Items.Count) { row["refused"] = "the weapon group choice is not on the page"; yield break; }
                var tab = switcher.Items[index];
                if (!tab.Toggle.isOn) tab.Toggle.isOn = true;
                switcher.OnChangeSelectedItem(tab);
                foreach (object wait in Frames(24)) yield return wait;
                var entry = selector.SelectorLayerBody.SelectorItems.FirstOrDefault(value => value != null && value.gameObject.activeInHierarchy && value.Feature != null &&
                    value.Feature.Feature != null && value.Feature.Feature.AssetGuid == FirearmTrainingGuid);
                row["shown"] = entry != null;
                row["entries"] = new JArray(selector.SelectorLayerBody.SelectorItems.Where(value => value != null && value.gameObject.activeInHierarchy && value.Feature != null && value.Feature.Feature != null)
                    .Select(value => (object)value.Feature.Feature.Name).ToArray());
                if (entry == null) yield break;
                row["title"] = entry.Feature.Feature.Name;
                row["selectable"] = entry.Toggle.interactable;
                RevealIconRow(entry.transform);
                foreach (object wait in Frames(12)) yield return wait;
                foreach (object wait in CaptureIcon(photos, "fighter-level-" + level + "-list")) yield return wait;
                entry.Toggle.isOn = true;
                foreach (object wait in Frames(24)) yield return wait;
                FeatureSelectionState now = controller.State.Selections.FirstOrDefault(state => (state.Selection as BlueprintScriptableObject)?.AssetGuid == selection);
                row["chosen"] = now != null && now.SelectedItem != null && now.SelectedItem.Feature.AssetGuid == FirearmTrainingGuid;
                row["previewRank"] = controller.Preview.Progression.Features.GetRank(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FirearmTrainingGuid));
                foreach (object wait in CaptureIcon(photos, "fighter-level-" + level + "-chosen")) yield return wait;
            }
            finally
            {
                if (screen.IsShow && ReferenceEquals(screen.LevelUpController, controller)) screen.Show(false);
                if (controller != null) controller.Cancel();
                game.UI.LevelUpController = oldController;
                screen.Unit = oldUnit;
            }
        }
    }
}
