using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Enums;
using Kingmaker.View;
using Kingmaker.Visual.FogOfWar;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>Wall-clock cost of the spell's own per-frame work, summed over the frames of a measurement.</summary>
    internal static class TentacleCost
    {
        private const string Id = "kmg.loadercompat.blacktentacles.cost";
        private static HarmonyInstance harmony;
        private static readonly Dictionary<string, long> Ticks = new Dictionary<string, long>();
        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        // Handing the finished vertices to the engine. It runs inside LateUpdate, so it is a part of that figure and not added to the total.
        private const string MeshHandover = "Apply";

        internal static void Install(Type runtime)
        {
            harmony = HarmonyInstance.Create(Id);
            Type view = runtime.Assembly.GetType("KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesView", true);
            foreach (MethodInfo method in new[] { runtime.GetMethod("Tick", BindingFlags.Static | BindingFlags.NonPublic), runtime.GetMethod("BeforeTimeAdvances", BindingFlags.Static | BindingFlags.NonPublic),
                view.GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic),
                runtime.Assembly.GetType("KingmakerGunslinger.Spells.BlackTentacles.TentacleMeshBuilder", true).GetMethod(MeshHandover, BindingFlags.Instance | BindingFlags.NonPublic) })
                harmony.Patch(method, new HarmonyMethod(typeof(TentacleCost).GetMethod("Before", BindingFlags.Static | BindingFlags.NonPublic)), new HarmonyMethod(typeof(TentacleCost).GetMethod("After", BindingFlags.Static | BindingFlags.NonPublic)));
        }

        internal static void Remove() { if (harmony != null) harmony.UnpatchAll(Id); harmony = null; }
        internal static void Reset() { Ticks.Clear(); }
        internal static JObject Read(int frames)
        {
            var row = new JObject { ["frames"] = frames };
            foreach (KeyValuePair<string, long> pair in Ticks) row[pair.Key] = Math.Round(pair.Value * 1000.0 / Stopwatch.Frequency / frames, 4);
            row["totalMsPerFrame"] = Math.Round(Ticks.Where(pair => !pair.Key.EndsWith("." + MeshHandover, StringComparison.Ordinal)).Sum(pair => pair.Value) * 1000.0 / Stopwatch.Frequency / frames, 4);
            return row;
        }
        private static void Before(out long __state) { __state = Clock.ElapsedTicks; }
        private static void After(MethodBase __originalMethod, long __state)
        {
            long spent = Clock.ElapsedTicks - __state, before;
            string name = __originalMethod.DeclaringType.Name + "." + __originalMethod.Name;
            Ticks.TryGetValue(name, out before);
            Ticks[name] = before + spent;
        }
    }

    internal sealed partial class DeedLifecycleProbe
    {
        /// <summary>BT34: an outdoor area with lighter and uneven ground, and bodies of different sizes, missed and held.</summary>
        private IEnumerator<object> TentacleScenery()
        {
            Game game = Game.Instance;
            BlueprintAreaEnterPoint away = Blueprint<Kingmaker.Globalmap.Blueprints.BlueprintLocation>("away").AreaEntrance;
            game.LoadArea(away, AutoSaveMode.None);
            yield return Until("the outdoor area", () => !LoadingProcess.Instance.IsLoadingInProcess && game.CurrentlyLoadedArea == away.Area, 150);
            yield return GameFrames(30);
            IEnumerator<object> scene = TentacleScene(TentacleSceneryCases);
            while (scene.MoveNext()) yield return scene.Current;
        }

        private static Vector3 UnevenGround(TentacleStage stage, out float steepest)
        {
            MethodInfo floor = Product("KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesGround").GetMethod("Floor", Any), storey = Product("KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesGround").GetMethod("SameStorey", Any);
            // The most uneven spot within reach whose whole field is still one storey.
            Vector3 slope = stage.Centre;
            steepest = 0;
            for (int ring = 0; ring <= 10; ring++)
                for (int spoke = 0; spoke < 24; spoke++)
                {
                    Vector3 point = stage.Main.Position + Quaternion.Euler(0, spoke * 15f, 0) * Vector3.forward * (ring * 3f);
                    var arguments = new object[] { point, 0f };
                    if (!(bool)floor.Invoke(null, arguments)) continue;
                    point.y = (float)arguments[1];
                    if (LineOfSightGeometry.Instance.HasObstacle(stage.Main.Position, point)) continue;
                    float low = point.y, high = point.y;
                    int open = 0;
                    for (int ray = 0; ray < 12; ray++)
                    {
                        Vector3 edge = point + Quaternion.Euler(0, ray * 30f, 0) * Vector3.forward * 5f;
                        var at = new object[] { edge, 0f };
                        if (!(bool)floor.Invoke(null, at)) continue;
                        edge.y = (float)at[1];
                        if (!(bool)storey.Invoke(null, new object[] { point, edge })) continue;
                        open++;
                        low = Math.Min(low, edge.y);
                        high = Math.Max(high, edge.y);
                    }
                    if (open < 11 || high - low <= steepest) continue;
                    steepest = high - low;
                    slope = point;
                }
            return slope;
        }

        private IEnumerable<object> TentacleSceneryCases(TentacleStage stage)
        {
            Game game = Game.Instance;
            var row = new JObject { ["area"] = game.CurrentlyLoadedArea.name };
            Record["scenery"] = row;
            CameraRig rig = game.UI.GetCameraRig();
            Vector3 cameraBefore = rig.transform.position;
            tentacles.Own("camera", () => rig.ScrollToImmediately(cameraBefore));
            ScreenRecorder film = null;
            tentacles.Own("recorder", () => { if (film != null) film.End(); });
            float steepest;
            Vector3 slope = UnevenGround(stage, out steepest);
            row["slopeMeters"] = Math.Round(steepest, 2);
            stage.Centre = slope;
            Vector3 side = Vector3.Cross(Vector3.up, stage.Away);
            stage.Main.Position = stage.Centre;
            stage.Foe.Position = stage.Centre - stage.Away * 2.5f;
            stage.Foe.Stats.AdditionalCMD.BaseValue += 60;
            tentaclePost = stage.Centre + stage.Away * 9.5f;
            var bodies = new JArray();
            row["bodies"] = bodies;
            var sized = new Dictionary<Size, Vector3> { { Size.Small, stage.Centre + side * 2.6f }, { Size.Large, stage.Centre - side * 3f }, { Size.Huge, stage.Centre + stage.Away * 3.2f } };
            var shown = new List<UnitEntityData>();
            foreach (KeyValuePair<Size, Vector3> pair in sized)
            {
                Size size = pair.Key;
                UnitEntityData unit = SpawnKind(stage, blueprint => blueprint.Size == size && blueprint.Brain != null, pair.Value);
                if (unit == null) { bodies.Add(size + ": none"); continue; }
                unit.Stats.HitPoints.BaseValue = 400;
                shown.Add(unit);
            }
            yield return Running("the creatures to enter", () => shown.All(unit => unit.IsInState), 20);
            film = ScreenRecorder.Begin(Path.Combine(evidenceDirectory, "footage"), rig, stage.Centre);
            foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
            yield return GameFrames(100);
            foreach (UnitEntityData unit in shown) bodies.Add(new JObject { ["blueprint"] = unit.Blueprint.name, ["size"] = unit.Descriptor.State.Size.ToString(), ["corpulence"] = Math.Round(unit.View.Corpulence, 2), ["held"] = OnUnit(unit, stage.Held) != null });
            film.End();
            film = null;
            Record["skinLight"] = SkinLight();
            Expect((string)Record["skinLight"] == "BlendProbes", "ordinary daylight was corrected");
            Expect(shown.Count >= 2 && steepest > 0.3f, "the outdoor scene lacks the bodies or the slope it was meant to show");
        }

        /// <summary>BT35: what the spell costs with none, one and three fields, and that repeated casts leave nothing behind.</summary>
        private IEnumerable<object> TentacleLoad(TentacleStage stage)
        {
            var row = new JObject { ["units"] = Game.Instance.State.Units.Count() };
            Record["load"] = row;
            stage.Foe.Stats.AdditionalCMD.BaseValue += 60;
            tentacles.Own("cost hooks", TentacleCost.Remove);
            TentacleCost.Install(stage.Runtime);
            Func<JObject> counts = () => new JObject
            {
                ["meshes"] = Resources.FindObjectsOfTypeAll<Mesh>().Count(value => value.name.StartsWith("KMG_BlackTentacles", StringComparison.Ordinal)), ["materials"] = Resources.FindObjectsOfTypeAll<Material>().Count(value => value.name.StartsWith("KMG_BlackTentacles", StringComparison.Ordinal)),
                ["textures"] = Resources.FindObjectsOfTypeAll<Texture2D>().Count(value => value.name.StartsWith("KMG_BlackTentacles", StringComparison.Ordinal)), ["objects"] = Resources.FindObjectsOfTypeAll<GameObject>().Count(value => value.name.StartsWith("KMG_BlackTentacles", StringComparison.Ordinal)),
                ["views"] = (int)ProductStatic(TentacleViews, "OpenCount")
            };
            foreach (int wanted in new[] { 0, 1, 3 })
            {
                while (stage.Fields.Length < wanted) foreach (object wait in CastTentacles(stage, stage.Centre + stage.Away * stage.Fields.Length, 10)) yield return wait;
                yield return GameFrames(20);
                TentacleCost.Reset();
                int start = Time.frameCount;
                yield return GameFrames(300);
                JObject cost = TentacleCost.Read(Time.frameCount - start);
                cost["held"] = Game.Instance.State.Units.Count(unit => unit != null && OnUnit(unit, stage.Held) != null);
                row["with" + wanted] = cost;
            }
            JObject before = null;
            for (int round = 0; round < 6; round++)
            {
                foreach (AreaEffectEntityData area in stage.Fields) area.ForceEnd();
                yield return Running("the views to close", () => stage.Fields.Length == 0 && (int)ProductStatic(TentacleViews, "OpenCount") == 0, 15);
                yield return GameFrames(5);
                JObject now = counts();
                if (round == 0) row["leftAfterThree"] = before = now;
                if (round == 5) row["leftAfterEight"] = now;
                if (round < 5) foreach (object wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;
            }
            // The look must not draw from the dice: the same seed gives the same native roll with the field on screen and without it.
            foreach (object wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;
            UnityEngine.Random.InitState(4242);
            float undisturbed = UnityEngine.Random.value;
            UnityEngine.Random.InitState(4242);
            MonoBehaviour view = Resources.FindObjectsOfTypeAll<MonoBehaviour>().First(value => value.GetType().Name == "BlackTentaclesView" && value.isActiveAndEnabled);
            MethodInfo draw = view.GetType().GetMethod("LateUpdate", Any);
            for (int i = 0; i < 30; i++) draw.Invoke(view, null);
            row["diceUntouchedByTheLook"] = UnityEngine.Random.value == undisturbed;
            Expect(JToken.DeepEquals(row["leftAfterThree"], row["leftAfterEight"]) && (int)row["leftAfterEight"]["views"] == 0 && (int)row["leftAfterEight"]["objects"] == 0 && (int)row["leftAfterEight"]["meshes"] == 0, "repeated casts left objects behind");
            Expect((bool)row["diceUntouchedByTheLook"], "drawing the tentacles used the game's dice");
            Expect((double)row["with3"]["totalMsPerFrame"] < 5, "three fields cost more than five milliseconds a frame");
        }
    }
}
