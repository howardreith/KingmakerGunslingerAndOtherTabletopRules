using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.Visual.MaterialEffects;
using KingmakerGunslinger.Summoning;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerGunslinger.RuntimeTesting
{
    // Tabletop follow-up Sprint 5, VIS-10: Babau readability. A Babau cast
    // through its published spell (caster level 20) stands in the dim mansion
    // interior, or in the bright outdoor fixture as the control, at the native
    // party camera. Its own materials are shown at the native tint (1.0), the
    // shipped albedo gain and two alternates, on the same live view and camera.
    // Each state renders the game camera twice in the same frame, with and
    // without the Babau's body, so the body's own pixels are known exactly:
    // their mean luma, the luma of the surrounding background, the silhouette
    // contrast between them and the spread of luma inside the body (features).
    // Global lighting is read before and after and is never written.
    internal sealed partial class RuntimeTestRunner
    {
        private static readonly float[] S5BabauGains = { 1f, 1.3f, BabauReadabilityPolicy.Gain, 2f };
        private const int S5BabauWidth = 1280, S5BabauHeight = 720;

        private IEnumerable<int> ReviewTabletopS5Babau(ExpandedSummoningCorrectionFixture fixture, string phase)
        {
            return ReviewTabletopS5Babau(fixture, phase, null);
        }

        private IEnumerable<int> ReviewTabletopS5Babau(ExpandedSummoningCorrectionFixture fixture, string phase, Cleanup2NativeDefaultScope mode)
        {
            bool bright = phase == ExpandedSummoningNativeProfilePolicy.Sprint39TabletopFiveBabauBrightPhase;
            if (!IsSprint32Review || !_request.ExitAfterCompletion || !ReferenceEquals(fixture, _sprint25Fixture) ||
                fixture?.Scene == null || fixture.Caster == null || !_context.FeatureModules.Active.ExpandedSummoning ||
                (!bright && phase != ExpandedSummoningNativeProfilePolicy.Sprint39TabletopFiveBabauDimPhase) ||
                (bright && (mode == null || !mode.Current || !Cleanup2NoNarrativeOverlay())))
                throw new InvalidOperationException("Exact fresh Babau readability fixture with the summoning module enabled required.");
            string scene = bright ? "bright" : "dim";
            var record = new JObject { ["phase"] = phase, ["runId"] = _request.RunId, ["scene"] = scene,
                ["area"] = Game.Instance.CurrentlyLoadedArea?.name, ["productGain"] = BabauReadabilityPolicy.Gain,
                ["limits"] = "Published spell (caster level 20), brain inactive, native party camera after ScrollToImmediately and twelve frames, held for every state. Tint states are applied to the Babau's own driven materials on one live view and restored to the shipped value. Luma is Rec. 709 over the rendered 8-bit frame with depth of field off; the body mask is the set of pixels that change when only the body renderer is hidden. Image metrics support, and do not replace, the owner's visual judgment." };
            var owned = new List<UnitEntityData>();
            Vector3 centre = fixture.Caster.Position;
            JObject lightingBefore = S5Lighting();
            var restore = new List<KeyValuePair<Material, Color>>();
            try
            {
                var cast = new JObject(); record["cast"] = cast;
                var spawned = new List<UnitEntityData>();
                foreach (int step in S7NaturalSummon(fixture, InfernalVisualPolicy36.Babau, cast, spawned)) yield return step;
                UnitEntityData babau = spawned[0]; owned.Add(babau);
                Sprint28SetBrainActivePreservingActions(babau, false);
                DateTime appear = DateTime.UtcNow.AddSeconds(30);
                while (DateTime.UtcNow < appear && S7Buff(babau, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) != null) yield return 0;
                foreach (int step in R6Seconds(1f)) yield return step;
                DateTime settle = DateTime.UtcNow.AddSeconds(15);
                while (DateTime.UtcNow < settle && S7MaxDissolve(babau) > .02f) yield return 0;
                babau.Commands.InterruptAll(command => true); babau.Commands.RemoveFinishedAndUpdateQueue();
                PlaceExpandedSummoningUnit(babau, ObstacleAnalyzer.GetNearestNode(centre + Vector3.forward * 3f).clampedPosition);
                foreach (int step in R6Wait(30)) yield return step;
                foreach (int step in SummonOverhaulSettlePartyCamera(babau)) yield return step;
                record["visualOutcome"] = ExpandedSummoningPteranodonViewPatch.DescribeView(babau.View);
                SkinnedMeshRenderer[] skins = babau.View.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                record["renderers"] = new JArray(skins.Select(value => new JObject { ["name"] = value.name, ["enabled"] = value.enabled,
                    ["active"] = value.gameObject.activeInHierarchy, ["mesh"] = value.sharedMesh == null ? null : value.sharedMesh.name,
                    ["vertices"] = value.sharedMesh == null ? 0 : value.sharedMesh.vertexCount,
                    ["materials"] = new JArray(value.sharedMaterials.Select(material => material == null ? null : material.name)) }));
                Func<string, bool> owns = name => name != null && name.StartsWith("KMG_", StringComparison.Ordinal);
                SkinnedMeshRenderer body = skins.FirstOrDefault(value => value.enabled && value.gameObject.activeInHierarchy &&
                    ((value.sharedMesh != null && owns(value.sharedMesh.name)) || value.sharedMaterials.Any(material => material != null && owns(material.name))));
                if (body == null) throw new InvalidOperationException("The Babau's owned body renderer is not live: " + record["visualOutcome"]);
                record["body"] = body.name;
                var materials = body.sharedMaterials.Concat(ExpandedSummoningPteranodonViewPatch.ControllerMaterials(
                        babau.View.GetComponentInChildren<StandardMaterialController>(true)) ?? new Material[0])
                    .Where(material => material != null && material.HasProperty("_Color")).Distinct().ToArray();
                foreach (Material material in materials) restore.Add(new KeyValuePair<Material, Color>(material, material.GetColor("_Color")));
                record["materials"] = new JArray(materials.Select(material => new JObject { ["name"] = material.name,
                    ["shader"] = material.shader == null ? null : material.shader.name, ["color"] = S5Color(material.GetColor("_Color")) }));
                record["shippedTint"] = restore.Count == 0 ? null : S5Color(restore[0].Value);
                CameraRig rig = TeleportationCastingCamera();
                Camera camera = rig == null ? Camera.main : rig.Camera;
                if (camera == null) throw new InvalidOperationException("Native party camera missing.");
                record["camera"] = new JObject { ["position"] = SurveyVector(camera.transform.position), ["euler"] = SurveyVector(camera.transform.rotation.eulerAngles) };
                var states = new JArray(); record["states"] = states;
                foreach (float gain in S5BabauGains)
                {
                    float[] tint = BabauReadabilityPolicy.Tint(gain);
                    foreach (Material material in materials) material.SetColor("_Color", new Color(tint[0], tint[1], tint[2], tint[3]));
                    foreach (int step in R6Wait(4)) yield return step;
                    string name = "s5-babau-" + scene + "-gain-" + gain.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture);
                    JObject state = S5BabauMeasure(camera, body, name);
                    state["gain"] = gain; state["shipped"] = Math.Abs(gain - BabauReadabilityPolicy.Gain) < 1e-4f;
                    states.Add(state);
                }
            }
            finally
            {
                var errors = new JArray();
                foreach (var pair in restore) { try { if (pair.Key != null) pair.Key.SetColor("_Color", pair.Value); } catch (Exception error) { errors.Add("tint:" + error.Message); } }
                try { PlaceExpandedSummoningUnit(fixture.Caster, centre); } catch (Exception error) { errors.Add("caster:" + error.Message); }
                try { DisposeExpandedSummoningUnits(fixture.Created, owned.Where(value => !value.Destroyed).ToArray()); } catch (Exception error) { errors.Add("summons:" + error.Message); }
                JObject lightingAfter = S5Lighting();
                JObject lightingDiff = S5LightingDiff(lightingBefore, lightingAfter);
                bool lighting = (bool)lightingDiff["unchanged"];
                record["lightingBefore"] = lightingBefore; record["lightingAfter"] = lightingAfter; record["lightingDiff"] = lightingDiff; record["restoreErrors"] = errors;
                Sprint25Check("s5-babau-" + scene + "-restored", errors.Count == 0 && lighting,
                    new JObject { ["errors"] = errors, ["globalLightingUnchanged"] = lighting, ["lightingDiff"] = lightingDiff },
                    "The Babau's own materials return to the shipped tint, the summon is disposed, ambient and fog are unchanged and every light enabled in both readbacks keeps its type and colour (scene lights the engine culls or pooled effect lights it adds are listed, and intensities are recorded, since some scene lights are animated).");
                RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, phase + ".json"), record.ToString(Formatting.Indented));
            }
            JArray measured = record["states"] as JArray;
            bool complete = measured != null && measured.Count == S5BabauGains.Length &&
                measured.All(state => (int)state["bodyPixels"] > 400 && (bool)state["inFrame"]);
            Sprint25Check("s5-babau-" + scene + "-measured", complete, new JObject { ["states"] = measured == null ? 0 : measured.Count,
                    ["bodyPixels"] = measured == null ? null : new JArray(measured.Select(state => state["bodyPixels"])) },
                "Every tint state of the live Babau was rendered at the native party camera with its body mask resolved (over 400 pixels) and in frame.");
        }

        private static JArray S5Color(Color value)
        { return new JArray(Math.Round(value.r, 4), Math.Round(value.g, 4), Math.Round(value.b, 4), Math.Round(value.a, 4)); }

        private static JObject S5Lighting()
        {
            var lights = UnityEngine.Object.FindObjectsOfType<Light>().Where(light => light.enabled && light.gameObject.activeInHierarchy)
                .OrderBy(light => light.GetInstanceID()).Select(light => new JObject { ["id"] = light.GetInstanceID(), ["name"] = light.name, ["type"] = light.type.ToString(),
                    ["intensity"] = Math.Round(light.intensity, 4), ["color"] = S5Color(light.color) });
            return new JObject { ["ambientMode"] = RenderSettings.ambientMode.ToString(), ["ambientLight"] = S5Color(RenderSettings.ambientLight),
                ["ambientIntensity"] = Math.Round(RenderSettings.ambientIntensity, 4), ["fog"] = RenderSettings.fog,
                ["fogColor"] = S5Color(RenderSettings.fogColor), ["lights"] = new JArray(lights) };
        }

        private static JObject S5LightingDiff(JObject before, JObject after)
        {
            bool global = new[] { "ambientMode", "ambientLight", "ambientIntensity", "fog", "fogColor" }.All(key => JToken.DeepEquals(before[key], after[key]));
            var was = ((JArray)before["lights"]).Cast<JObject>().ToDictionary(light => (int)light["id"]);
            var now = ((JArray)after["lights"]).Cast<JObject>().ToDictionary(light => (int)light["id"]);
            var changed = new JArray(was.Keys.Where(now.ContainsKey).Where(id => !JToken.DeepEquals(was[id]["type"], now[id]["type"]) ||
                !JToken.DeepEquals(was[id]["color"], now[id]["color"])).Select(id => new JObject { ["before"] = was[id], ["after"] = now[id] }));
            return new JObject { ["unchanged"] = global && changed.Count == 0, ["globalUnchanged"] = global, ["changedLights"] = changed,
                ["removedLights"] = new JArray(was.Keys.Where(id => !now.ContainsKey(id)).Select(id => was[id])),
                ["addedLights"] = new JArray(now.Keys.Where(id => !was.ContainsKey(id)).Select(id => now[id])) };
        }

        private Color32[] S5BabauRender(Camera camera, RenderTexture texture, Texture2D pixels)
        {
            RenderTexture target = camera.targetTexture, active = RenderTexture.active;
            var post = camera.GetComponent<UnityEngine.PostProcessing.PostProcessingBehaviour>();
            var depth = post != null && post.profile != null ? post.profile.depthOfField : null;
            bool depthBefore = depth != null && depth.enabled;
            try
            {
                if (depth != null) depth.enabled = false;
                camera.targetTexture = texture;
                camera.Render();
                RenderTexture.active = texture;
                pixels.ReadPixels(new Rect(0, 0, S5BabauWidth, S5BabauHeight), 0, 0, false);
                pixels.Apply(false);
                return pixels.GetPixels32();
            }
            finally
            {
                camera.targetTexture = target; RenderTexture.active = active;
                if (depth != null) depth.enabled = depthBefore;
            }
        }

        private JObject S5BabauMeasure(Camera camera, SkinnedMeshRenderer body, string name)
        {
            var texture = new RenderTexture(S5BabauWidth, S5BabauHeight, 24, RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(S5BabauWidth, S5BabauHeight, TextureFormat.RGB24, false, false);
            try
            {
                // The saved still is the ordinary render, shadow included.
                S5BabauRender(camera, texture, pixels);
                byte[] jpg = (byte[])Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule", true)
                    .GetMethod("EncodeToJPG", new[] { typeof(Texture2D), typeof(int) }).Invoke(null, new object[] { pixels, 92 });
                File.WriteAllBytes(Path.Combine(_request.EvidenceDirectory, name + ".jpg"), jpg);
                // The two metric renders drop only the body's own cast shadow, so
                // the mask holds body pixels, not the shadow it throws.
                bool enabled = body.enabled;
                var casting = body.shadowCastingMode;
                Color32[] with, without;
                try
                {
                    body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    with = S5BabauRender(camera, texture, pixels);
                    body.enabled = false;
                    without = S5BabauRender(camera, texture, pixels);
                }
                finally { body.enabled = enabled; body.shadowCastingMode = casting; }
                Func<Color32, double> luma = c => .2126 * c.r + .7152 * c.g + .0722 * c.b;
                var mask = new bool[with.Length];
                int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1, count = 0;
                for (int i = 0; i < with.Length; i++)
                {
                    if (Math.Abs(luma(with[i]) - luma(without[i])) + Math.Abs(with[i].r - without[i].r) * .3 < 4) continue;
                    mask[i] = true; count++;
                    int x = i % S5BabauWidth, y = i / S5BabauWidth;
                    minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                }
                var result = new JObject { ["image"] = name + ".jpg", ["bodyPixels"] = count };
                if (count == 0) { result["inFrame"] = false; return result; }
                double sum = 0, square = 0;
                var bodyLuma = new List<double>();
                for (int i = 0; i < with.Length; i++) if (mask[i]) { double l = luma(with[i]); sum += l; square += l * l; bodyLuma.Add(l); }
                double mean = sum / count, spread = Math.Sqrt(Math.Max(0, square / count - mean * mean));
                bodyLuma.Sort();
                // The background is the unmasked pixels of the hidden-body render
                // inside the body's box grown by a quarter on each side.
                int padX = (maxX - minX + 1) / 4, padY = (maxY - minY + 1) / 4;
                double bgSum = 0; int bgCount = 0;
                for (int y = Math.Max(0, minY - padY); y <= Math.Min(S5BabauHeight - 1, maxY + padY); y++)
                    for (int x = Math.Max(0, minX - padX); x <= Math.Min(S5BabauWidth - 1, maxX + padX); x++)
                    { int i = y * S5BabauWidth + x; if (!mask[i]) { bgSum += luma(without[i]); bgCount++; } }
                double background = bgCount == 0 ? 0 : bgSum / bgCount;
                result["inFrame"] = minX > 0 && minY > 0 && maxX < S5BabauWidth - 1 && maxY < S5BabauHeight - 1;
                result["box"] = new JArray(minX, minY, maxX, maxY);
                result["bodyMeanLuma"] = Math.Round(mean, 2);
                result["bodyLumaP10"] = Math.Round(bodyLuma[bodyLuma.Count / 10], 2);
                result["bodyLumaP90"] = Math.Round(bodyLuma[bodyLuma.Count * 9 / 10], 2);
                result["bodyLumaSpread"] = Math.Round(spread, 2);
                result["backgroundMeanLuma"] = Math.Round(background, 2);
                result["silhouetteContrast"] = Math.Round(Math.Abs(mean - background), 2);
                result["bodyPixelsNearBlack"] = bodyLuma.Count(l => l < 16);
                return result;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(pixels);
            }
        }
    }
}
