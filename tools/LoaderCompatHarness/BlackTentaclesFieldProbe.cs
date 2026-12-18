using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        private static int HeldBy(TentacleStage stage, UnitEntityData unit) { return unit.Buffs.Enumerable.Count(value => ReferenceEquals(value.Blueprint, stage.Held)); }

        private JObject FieldChecks(UnitEntityData unit, int since)
        {
            JToken[] rows = TentacleTrace.Events.Skip(since).Where(value => (string)value["event"] == "check" && (string)value["unit"] == unit.UniqueId).ToArray();
            return new JObject { ["checks"] = rows.Length, ["fields"] = new JArray(rows.Select(value => value["field"]).ToArray()), ["maintaining"] = new JArray(rows.Select(value => value["maintaining"]).ToArray()),
                ["dealt"] = TentacleTrace.Events.Skip(since).Count(value => (string)value["event"] == "dealt" && (string)value["unit"] == unit.UniqueId) };
        }

        /// <summary>BT21 and BT01's second caster level. One caster, two fields on one spot, cast at caster level 7 and then 9.</summary>
        private IEnumerable<object> TentacleOverlap(TentacleStage stage)
        {
            UnitEntityData main = stage.Main;
            var row = new JObject();
            Record["overlap"] = row;
            stage.Foe.Stats.AdditionalCMD.BaseValue += 60;
            foreach (object wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;
            AreaEffectEntityData low = stage.Fields.Single();
            Expect(HeldBy(stage, main) == 1, "the fixture needs the ally held by the first field");
            yield return Running("two seconds", WaitSeconds(2), 10);
            while (stage.Book.CasterLevel < 9) stage.Book.AddCasterLevel();
            int since = TentacleTrace.Events.Count;
            foreach (object wait in CastTentacles(stage, stage.Centre + stage.Away * 0.4f, 10)) yield return wait;
            AreaEffectEntityData high = stage.Fields.Single(value => !ReferenceEquals(value, low));
            string lowId = low.UniqueId, highId = high.UniqueId;
            Func<JObject, string, bool> only = (seen, id) => (int)seen["checks"] == 1 && (string)seen["fields"][0] == id;
            JObject takeover = FieldChecks(main, since);
            takeover["levels"] = new JArray((int)TentacleTrace.Read(stage.State(low), "CasterLevel"), (int)TentacleTrace.Read(stage.State(high), "CasterLevel"));
            takeover["release"] = TentacleTrace.Events.Skip(since).FirstOrDefault(value => (string)value["event"] == "release")?["reason"];
            takeover["holds"] = HeldBy(stage, main);
            takeover["holder"] = OnUnit(main, stage.Held)?.SourceAreaEffectId;
            takeover["terrain"] = main.Buffs.Enumerable.Count(value => ReferenceEquals(value.Blueprint, stage.Terrain));
            row["takeover"] = takeover;
            Expect(only(takeover, highId) && !(bool)takeover["maintaining"][0] && (string)takeover["release"] == "Superseded" && (int)takeover["holds"] == 1 && (string)takeover["holder"] == highId && (int)takeover["terrain"] == 2 && (int)takeover["levels"][1] == 9,
                "the stronger field did not take the hold over with one ordinary catch");

            // The weaker field's own round rolls its own die and leaves the creature alone.
            since = TentacleTrace.Events.Count;
            TentacleTrace.FieldSeeds.Clear();
            TentacleTrace.FieldSeeds.Enqueue(Seed(19));
            yield return Running("the weaker field's round", () => TraceCount("field-die", null) >= 3, 15);
            yield return GameFrames(3);
            row["weakerRound"] = FieldChecks(main, since);
            Expect((int)row["weakerRound"]["checks"] == 0 && (int)row["weakerRound"]["dealt"] == 0, "a suppressed field still attacked");
            since = TentacleTrace.Events.Count;
            yield return Running("the stronger field's round", () => TraceCount("field-die", null) >= 4, 15);
            yield return GameFrames(3);
            row["strongerRound"] = FieldChecks(main, since);
            Expect(only((JObject)row["strongerRound"], highId) && (bool)row["strongerRound"]["maintaining"][0], "the stronger field did not maintain its hold");

            // Stepping into both at once is one attack, by the stronger.
            main.Position = stage.Centre - stage.Away * 10f;
            yield return Running("leaving both", () => OnUnit(main, stage.Terrain) == null, 10);
            row["holdAfterLeaving"] = HeldBy(stage, main);
            since = TentacleTrace.Events.Count;
            main.Position = stage.Centre;
            yield return Running("entering both", () => OnUnit(main, stage.Terrain) != null, 10);
            yield return GameFrames(5);
            row["entry"] = FieldChecks(main, since);
            Expect(only((JObject)row["entry"], highId), "entering two fields was not one attack by the stronger");

            // The stronger one is dismissed. Nothing happens until the weaker one's own next round.
            since = TentacleTrace.Events.Count;
            high.ForceEnd();
            yield return GameFrames(5);
            JObject after = FieldChecks(main, since);
            after["holds"] = HeldBy(stage, main);
            after["terrain"] = main.Buffs.Enumerable.Count(value => ReferenceEquals(value.Blueprint, stage.Terrain));
            row["strongerGone"] = after;
            Expect((int)after["checks"] == 0 && (int)after["holds"] == 0 && (int)after["terrain"] == 1, "the end of the stronger field attacked again, or kept its hold");
            TentacleTrace.FieldSeeds.Clear();
            TentacleTrace.FieldSeeds.Enqueue(Seed(15));
            int dice = TraceCount("field-die", null);
            yield return Running("the weaker field's next round", () => TraceCount("field-die", null) > dice, 15);
            yield return GameFrames(3);
            row["weakerAlone"] = FieldChecks(main, since);
            Expect(only((JObject)row["weakerAlone"], lowId) && !(bool)row["weakerAlone"]["maintaining"][0] && HeldBy(stage, main) == 1, "the weaker field did not simply act at its own next round");
            row["names"] = new JObject { [lowId] = "level 7", [highId] = "level 9" };
        }

        /// <summary>BT31 and BT08's range. Metamagic is put on the spell directly and cast by the native rule, because a seventh-level wizard has no slots for it.</summary>
        private IEnumerable<object> TentacleMetamagic(TentacleStage stage)
        {
            var row = new JObject();
            Record["metamagic"] = row;
            stage.Foe.Stats.AdditionalCMD.BaseValue += 60;
            foreach (Metamagic kind in new[] { (Metamagic)0, Metamagic.Extend, Metamagic.Maximize, Metamagic.Empower, Metamagic.Quicken, Metamagic.Reach, Metamagic.Heighten })
            {
                string name = kind == 0 ? "none" : kind.ToString();
                var data = new AbilityData(stage.Spell, stage.Book);
                if (kind != 0)
                {
                    data.MetamagicData = new MetamagicData();
                    data.MetamagicData.Add(kind);
                    if (kind == Metamagic.Heighten) data.MetamagicData.HeightenLevel = 6;
                }
                int since = TentacleTrace.Events.Count;
                TentacleTrace.FieldSeeds.Clear();
                TentacleTrace.FieldSeeds.Enqueue(Seed(10));
                Rulebook.Trigger(new RuleCastSpell(data, new TargetWrapper(stage.Centre)));
                yield return Running("the " + name + " field", () => stage.Fields.Length == 1 && (int)TentacleTrace.Read(stage.State(stage.Fields[0]), "Round") == 0, 10);
                object field = stage.State(stage.Fields[0]);
                for (int i = 0; i < 3; i++) yield return NextPulse(stage, 12);
                yield return GameFrames(3);
                int[] damage = TentacleTrace.Events.Skip(since).Where(value => (string)value["event"] == "dealt" && (string)value["unit"] == stage.Main.UniqueId).Select(value => (int)value["damage"]).ToArray(); // the prologue protects its own characters
                row[name] = new JObject
                {
                    ["allowed"] = kind == 0 || (stage.Spell.AvailableMetamagic & kind) == kind, ["action"] = data.ActionType.ToString(), ["reachMeters"] = Math.Round(data.GetApproachDistance(null), 2), ["casterLevel"] = (int)TentacleTrace.Read(field, "CasterLevel"),
                    ["rounds"] = (int)TentacleTrace.Read(field, "TotalRounds"), ["damage"] = new JArray(damage.Select(value => (object)value).ToArray()),
                    ["dice"] = new JArray(TentacleTrace.Events.Skip(since).Where(value => (string)value["event"] == "check").Select(value => value["dieUsed"]).Distinct().ToArray())
                };
                Expect((bool)row[name]["allowed"] && damage.Length > 0, name + " was not allowed, or did no damage");
                Expect((int)row[name]["rounds"] == (kind == Metamagic.Extend ? 14 : 7) && (int)row[name]["casterLevel"] == 7, name + ": wrong duration or caster level");
                Expect((string)row[name]["action"] == (kind == Metamagic.Quicken ? "Swift" : "Standard"), name + ": wrong action");
                Expect(((double)row[name]["reachMeters"] > (double)row["none"]["reachMeters"] + 1) == (kind == Metamagic.Reach), name + ": wrong range");
                int least = kind == Metamagic.Maximize ? 10 : kind == Metamagic.Empower ? 7 : 5, most = kind == Metamagic.Maximize ? 10 : kind == Metamagic.Empower ? 15 : 10;
                Expect(damage.All(value => value >= least && value <= most), name + ": damage outside " + least + " to " + most);
                foreach (AreaEffectEntityData area in stage.Fields) area.ForceEnd();
                yield return Running("the field's end", () => stage.Fields.Length == 0, 15);
            }
        }

        /// <summary>The edge, and the highlight with the remaining time while a dismissal is aimed, as the screen shows them. Two overlapping fields.</summary>
        private IEnumerable<object> TentacleHighlight(TentacleStage stage)
        {
            Game game = Game.Instance;
            var row = new JObject();
            Record["highlight"] = row;
            stage.Foe.Stats.AdditionalCMD.BaseValue += 60;
            CameraRig rig = game.UI.GetCameraRig();
            Vector3 cameraBefore = rig.transform.position;
            tentacles.Own("camera", () => rig.ScrollToImmediately(cameraBefore));
            ScreenRecorder film = null;
            tentacles.Own("recorder", () => { if (film != null) film.End(); });
            tentacles.Own("selected ability", () => game.SelectedAbilityHandler.DropAbility());
            int sounds = (int)ProductStatic(TentacleSound, "Played");
            film = ScreenRecorder.Begin(Path.Combine(evidenceDirectory, "footage"), rig, stage.Centre);
            foreach (object wait in CastTentacles(stage, stage.Centre - stage.Away * 3f, 10)) yield return wait;
            row["soundsAfterOneCast"] = (int)ProductStatic(TentacleSound, "Played") - sounds;
            foreach (object wait in CastTentacles(stage, stage.Centre + stage.Away * 3f, 4)) yield return wait;
            yield return GameFrames(45);
            Func<int> edges = () => Resources.FindObjectsOfTypeAll<Kingmaker.Visual.Decals.ScreenSpaceDecal>().Count(value => value.name == "KMG_BlackTentacles_Edge" && value.enabled && value.gameObject.activeInHierarchy);
            Func<string[]> labels = () => Resources.FindObjectsOfTypeAll<MeshRenderer>().Where(value => value.name == "KMG_BlackTentacles_Label" && value.gameObject.activeInHierarchy)
                .Select(value => { Component text = value.GetComponent("TextMesh"); return (string)text.GetType().GetProperty("text").GetValue(text, null); }).ToArray();
            Func<string[]> marked = () => Resources.FindObjectsOfTypeAll<MeshRenderer>().Where(value => value.name == "KMG_BlackTentacles_Label" && value.gameObject.activeInHierarchy)
                .Select(value => value.transform.parent.name).ToArray();
            row["edges"] = edges();
            row["labelsBefore"] = labels().Length;
            game.SelectedAbilityHandler.SetAbility(new AbilityData(stage.Caster.Descriptor.Abilities.GetAbility(stage.Dismiss)));
            var aims = new JArray();
            row["aims"] = aims;
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 point = stage.Centre + stage.Away * side * 3f;
                var seen = new HashSet<string>();
                int until = Time.frameCount + 45;
                string wanted = "KMG_BlackTentacles_" + stage.Fields.OrderBy(area => (area.View.transform.position - point).sqrMagnitude).First().UniqueId;
                TentacleTrace.Aim = point;
                yield return GameFrames(5);
                int others = 0;
                yield return Running("aiming", () =>
                {
                    foreach (string text in labels()) seen.Add(text.Replace("\n", " "));
                    if (marked().Any(name => name != wanted)) others++;
                    return Time.frameCount >= until;
                }, 20);
                aims.Add(new JObject { ["side"] = side, ["field"] = wanted.Substring(19), ["labels"] = new JArray(seen.Cast<object>().ToArray()), ["shownAtOnce"] = labels().Length, ["onTheAimedField"] = marked().SequenceEqual(new[] { wanted }), ["framesOnAnother"] = others });
            }
            TentacleTrace.Aim = null;
            game.SelectedAbilityHandler.DropAbility();
            yield return GameFrames(10);
            row["labelsAfter"] = labels().Length;
            film.End();
            film = null;
            row["skinLight"] = SkinLight();
            Expect((string)row["skinLight"] == "BlendProbes", "the hall's warm light was corrected");
            foreach (AreaEffectEntityData area in stage.Fields) area.ForceEnd();
            yield return Running("the fields' end", () => stage.Fields.Length == 0 && (int)ProductStatic(TentacleViews, "OpenCount") == 0, 15);
            yield return GameFrames(5);
            row["edgesLeft"] = edges();
            Expect((int)row["edges"] == 2 && (int)row["edgesLeft"] == 0, "the edges are missing or were left behind");
            Expect((int)row["labelsBefore"] == 0 && (int)row["labelsAfter"] == 0 && aims.Select(value => (string)value["field"]).Distinct().Count() == 2 && aims.All(value => (int)value["shownAtOnce"] == 1 && (bool)value["onTheAimedField"] && (int)value["framesOnAnother"] == 0 && value["labels"].Any() && value["labels"].All(text => ((string)text).StartsWith("Dismiss ", StringComparison.Ordinal))), "the aimed field was not marked alone with its time");
            Expect((int)row["soundsAfterOneCast"] >= 2, "the cast and the catch were silent");
        }

        private const string TentacleSound = "KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesSound";
    }
}
