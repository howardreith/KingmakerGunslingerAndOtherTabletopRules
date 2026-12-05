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
    // party camera. Its own body is shown with the native albedo (gain 1.0), the
    // shipped albedo gain and two alternates, on the same live view and camera:
    // the alternates are temporary textures scaled from the shipped albedo and
    // put on the Babau's own driven materials; the shipped state is the real one.
    // Each state renders the game camera (the body's own shadow off) and, for
    // the mask, the body alone through a clean camera copy against a key
    // colour, so the body's own pixels are known exactly: their mean luma, the
    // luma of the surrounding background, the silhouette contrast between them
    // and the spread of luma inside the body (features). The first version
    // masked by hiding the body and differencing two renders; animated candle
    // lights in the dim interior changed thousands of other pixels between them.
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
                ["limits"] = "Published spell (caster level 20), brain inactive, native party camera after ScrollToImmediately and twelve frames, held for every state. The shipped albedo is proven equal, texel for texel, to the policy gain applied to the decoded source PNG; the other gain states are temporary copies of that source scaled exactly by their gain, put on the Babau's own driven materials on one live view, then the shipped albedo is restored and the copies destroyed; the shipped state is the product texture itself. Every state is captured from the same camera pose (pinned to the held pose immediately before its renders; any drift since the previous state is recorded) and the same set of enabled lights (intensities recorded); a mask pixel counts only where hiding the body changes the native frame, and each state needs at least 90% of its mask so visible. Luma is Rec. 709 over the rendered 8-bit frame with depth of field off and the body's own cast shadow off; the body mask is the body renderer alone, drawn by a clean copy of the camera (no post effects, no MSAA) on an isolated layer against a key colour, so animated scene lights cannot enter it. Image metrics support, and do not replace, the owner's visual judgment." };
            var owned = new List<UnitEntityData>();
            Vector3 centre = fixture.Caster.Position;
            JObject lightingBefore = S5Lighting();
            var ledger = new S5SummonLedger(fixture.Caster);
            CameraRig intakeRig = TeleportationCastingCamera();
            Vector3 rigPosition = intakeRig == null ? Vector3.zero : intakeRig.transform.position;
            Quaternion rigRotation = intakeRig == null ? Quaternion.identity : intakeRig.transform.rotation;
            Vector3 rigTarget = intakeRig == null ? Vector3.zero : intakeRig.GetPosition();
            var mapAreaField = typeof(CameraRig).GetField("m_LocalMapArea", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            object rigMapArea = intakeRig != null && mapAreaField != null ? mapAreaField.GetValue(intakeRig) : null;
            Camera intakeCamera = intakeRig == null ? null : intakeRig.Camera;
            Vector3 cameraLocalPosition = intakeCamera == null ? Vector3.zero : intakeCamera.transform.localPosition;
            Quaternion cameraLocalRotation = intakeCamera == null ? Quaternion.identity : intakeCamera.transform.localRotation;
            var renders = new List<S5BabauRenderSet>();
            var restore = new List<KeyValuePair<Material, Texture>>();
            var temporaries = new List<Texture2D>();
            try
            {
                var cast = new JObject(); record["cast"] = cast;
                var spawned = new List<UnitEntityData>();
                // No desktop modal and no ability selected (and, outdoors, native Default
                // with no narrative overlay), before the cast and before every later step.
                Func<bool> admitted = S5Admission(bright ? (Func<bool>)(() => mode.Current && Cleanup2NoNarrativeOverlay()) : null);
                foreach (int step in S5NaturalSummon(fixture, InfernalVisualPolicy36.Babau, cast, spawned, admitted)) yield return step;
                UnitEntityData babau = spawned[0]; owned.Add(babau);
                Sprint28SetBrainActivePreservingActions(babau, false);
                foreach (int step in S5AwaitAppearance(babau, cast)) yield return step;
                S5Admit(admitted, "placing the Babau");
                babau.Commands.InterruptAll(command => true); babau.Commands.RemoveFinishedAndUpdateQueue();
                PlaceExpandedSummoningUnit(babau, ObstacleAnalyzer.GetNearestNode(centre + Vector3.forward * 3f).clampedPosition);
                foreach (int step in R6Wait(30)) yield return step;
                S5Admit(admitted, "settling the camera");
                foreach (int step in SummonOverhaulSettlePartyCamera(babau)) yield return step;
                S5Admit(admitted, "the captures");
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
                if (!((string)record["visualOutcome"] ?? string.Empty).StartsWith("visual:attached", StringComparison.Ordinal))
                    throw new InvalidOperationException("The Babau's original visual did not attach: " + record["visualOutcome"]);
                var materials = body.sharedMaterials.Concat(ExpandedSummoningPteranodonViewPatch.ControllerMaterials(
                        babau.View.GetComponentInChildren<StandardMaterialController>(true)) ?? new Material[0])
                    .Where(material => material != null && material.HasProperty("_MainTex")).Distinct().ToArray();
                Texture2D shipped = materials.Select(material => material.GetTexture("_MainTex") as Texture2D)
                    .FirstOrDefault(texture => texture != null && texture.name == "KMG_" + InfernalVisualPolicy36.Babau + "_Albedo");
                if (shipped == null) throw new InvalidOperationException("The Babau's own albedo is not on its body.");
                materials = materials.Where(material => ReferenceEquals(material.GetTexture("_MainTex"), shipped)).ToArray();
                foreach (Material material in materials) restore.Add(new KeyValuePair<Material, Texture>(material, shipped));
                Color32[] shippedTexels = shipped.GetPixels32();
                // Decode the shipped source PNG the loader read and require the live
                // texture to be exactly the policy gain applied to it.
                Color32[] sourceTexels = S5BabauSourceTexels(shipped.width, shipped.height);
                var expected = new byte[sourceTexels.Length * 4];
                for (int i = 0; i < sourceTexels.Length; i++)
                { expected[i * 4] = sourceTexels[i].r; expected[i * 4 + 1] = sourceTexels[i].g; expected[i * 4 + 2] = sourceTexels[i].b; expected[i * 4 + 3] = sourceTexels[i].a; }
                int sourceClipped = BabauReadabilityPolicy.ScaleRgba32(expected, BabauReadabilityPolicy.Gain);
                int mismatched = 0;
                for (int i = 0; i < shippedTexels.Length; i++)
                    if (shippedTexels[i].r != expected[i * 4] || shippedTexels[i].g != expected[i * 4 + 1] || shippedTexels[i].b != expected[i * 4 + 2] ||
                        shippedTexels[i].a != expected[i * 4 + 3]) mismatched++;
                record["sourceProof"] = new JObject { ["sourceMaxChannel"] = sourceTexels.Max(texel => Math.Max(texel.r, Math.Max(texel.g, texel.b))),
                    ["texelsDifferingFromScaledSource"] = mismatched, ["clippedAtGain"] = sourceClipped };
                record["materials"] = new JArray(materials.Select(material => new JObject { ["name"] = material.name,
                    ["shader"] = material.shader == null ? null : material.shader.name }));
                record["shippedAlbedo"] = new JObject { ["name"] = shipped.name, ["width"] = shipped.width, ["height"] = shipped.height,
                    ["maxChannel"] = shippedTexels.Max(texel => Math.Max(texel.r, Math.Max(texel.g, texel.b))),
                    ["meanLuma"] = Math.Round(shippedTexels.Average(texel => .2126 * texel.r + .7152 * texel.g + .0722 * texel.b) / 255.0, 4) };
                CameraRig rig = TeleportationCastingCamera();
                Camera camera = rig == null ? Camera.main : rig.Camera;
                if (camera == null) throw new InvalidOperationException("Native party camera missing.");
                record["camera"] = new JObject { ["position"] = SurveyVector(camera.transform.position), ["euler"] = SurveyVector(camera.transform.rotation.eulerAngles) };
                Vector3 heldPosition = camera.transform.position; Quaternion heldRotation = camera.transform.rotation;
                var states = new JArray(); record["states"] = states;
                int albedoSlots = body.sharedMaterials.Count(material => material != null && materials.Contains(material));
                if (S5BabauGains.Distinct().Count() != S5BabauGains.Length || S5BabauGains.Count(gain => Math.Abs(gain - BabauReadabilityPolicy.Gain) < 1e-4f) != 1)
                    throw new InvalidOperationException("The comparison gains must be distinct and include the shipped gain exactly once.");
                foreach (float gain in S5BabauGains)
                {
                    bool shippedState = Math.Abs(gain - BabauReadabilityPolicy.Gain) < 1e-4f;
                    Texture2D stateTexture = shipped;
                    if (!shippedState)
                    {
                        // Exact: the source texels times this state's gain (not a
                        // rescale of the already rounded shipped texture).
                        Color32[] scaled = sourceTexels.Select(texel => new Color32(S5BabauChannel(texel.r, gain),
                            S5BabauChannel(texel.g, gain), S5BabauChannel(texel.b, gain), texel.a)).ToArray();
                        stateTexture = new Texture2D(shipped.width, shipped.height, TextureFormat.ARGB32, true)
                        { name = "KMG_S5BabauGainState", filterMode = shipped.filterMode, wrapMode = shipped.wrapMode, anisoLevel = shipped.anisoLevel };
                        temporaries.Add(stateTexture);
                        stateTexture.SetPixels32(scaled);
                        stateTexture.Apply(true, false);
                    }
                    foreach (Material material in materials) material.SetTexture("_MainTex", stateTexture);
                    foreach (int step in R6Wait(4)) yield return step;
                    S5Admit(admitted, "capturing gain " + gain);
                    string name = "s5-babau-" + scene + "-gain-" + gain.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture);
                    // The rig can drift between states: record how far, then pin the
                    // held pose so every state renders from the same camera.
                    // The body renderer itself must sample this state's texture now.
                    // Every body slot showing the Babau's albedo (the shipped texture or a
                    // gain copy, whatever material holds it) shows this state's texture, and
                    // no albedo slot has gone missing since intake.
                    Material[] slots = body.sharedMaterials.Where(material => material != null && material.HasProperty("_MainTex") &&
                        (materials.Contains(material) || ReferenceEquals(material.GetTexture("_MainTex"), shipped) || temporaries.Contains(material.GetTexture("_MainTex") as Texture2D))).ToArray();
                    // At least one body slot must show the albedo (an empty set binds nothing).
                    bool bound = albedoSlots > 0 && slots.Length == albedoSlots && slots.All(material => ReferenceEquals(material.GetTexture("_MainTex"), stateTexture));
                    // A renderer-level property block could draw another texture over
                    // the material's: none may set _MainTex.
                    var block = new MaterialPropertyBlock();
                    body.GetPropertyBlock(block);
                    bool overridden = !block.isEmpty && block.GetTexture("_MainTex") != null;
                    // Per-material blocks too, where this Unity has them.
                    var indexed = typeof(Renderer).GetMethod("GetPropertyBlock", new[] { typeof(MaterialPropertyBlock), typeof(int) });
                    if (indexed != null)
                        for (int slot = 0; slot < body.sharedMaterials.Length; slot++)
                        {
                            var slotBlock = new MaterialPropertyBlock();
                            indexed.Invoke(body, new object[] { slotBlock, slot });
                            if (!slotBlock.isEmpty && slotBlock.GetTexture("_MainTex") != null) overridden = true;
                        }
                    float driftMetres = (camera.transform.position - heldPosition).magnitude;
                    float driftDegrees = Quaternion.Angle(camera.transform.rotation, heldRotation);
                    camera.transform.position = heldPosition; camera.transform.rotation = heldRotation;
                    bool pinned = (camera.transform.position - heldPosition).sqrMagnitude < 1e-10f && Quaternion.Angle(camera.transform.rotation, heldRotation) < .001f;
                    JToken lightsBefore = S5Lighting()["lights"];
                    JObject state = S5BabauMeasure(camera, body, name, renders);
                    state["gain"] = gain; state["shipped"] = shippedState;
                    state["cameraDriftMetres"] = Math.Round(driftMetres, 5); state["cameraDriftDegrees"] = Math.Round(driftDegrees, 4);
                    state["cameraHeld"] = pinned;
                    state["rendererBound"] = bound && !overridden; state["propertyBlockTexture"] = overridden;
                    state["perMaterialBlocksChecked"] = indexed != null; state["albedoSlots"] = albedoSlots;
                    state["lightsBefore"] = lightsBefore;
                    state["lights"] = S5Lighting()["lights"];
                    states.Add(state);
                }
                S5BabauScoreCommon(states, renders);
            }
            finally
            {
                var errors = new JArray();
                foreach (var pair in restore) { try { if (pair.Key != null) pair.Key.SetTexture("_MainTex", pair.Value); } catch (Exception error) { errors.Add("albedo:" + error.Message); } }
                bool albedoRestored = false;
                try { albedoRestored = restore.All(pair => pair.Key == null || ReferenceEquals(pair.Key.GetTexture("_MainTex"), pair.Value)); }
                catch (Exception error) { errors.Add("albedo-readback:" + error.Message); }
                foreach (Texture2D texture in temporaries) { try { UnityEngine.Object.Destroy(texture); } catch (Exception error) { errors.Add("copy:" + error.Message); } }
                if (!albedoRestored) errors.Add("albedo:not-restored");
                // Nothing of another world is touched (another area, or the same map reloaded):
                // the caster, summons and camera steps are skipped and the phase fails.
                bool sameWorld = ledger.SameWorld;
                if (!sameWorld) errors.Add("world:changed");
                if (sameWorld) { try { PlaceExpandedSummoningUnit(fixture.Caster, centre); } catch (Exception error) { errors.Add("caster:" + error.Message); } }
                // Every mod summon created during the phase is settled by attribution:
                // own and attributable retired, foreign preserved, ambiguous recorded.
                // Retirement goes only through the ledger (the Babau by its summoner record).
                if (sameWorld) { try { ledger.Settle(fixture, owned, "final"); } catch (Exception error) { errors.Add("summon-ledger:" + error.Message); } }
                JObject summons = ledger.Summary(); record["summonLedger"] = summons;
                int ownedLeft = owned.Count(value => value != null && !value.Destroyed);
                try
                {
                    if (intakeRig != null && sameWorld)
                    {
                        intakeRig.ScrollToImmediately(rigTarget); intakeRig.transform.position = rigPosition; intakeRig.transform.rotation = rigRotation;
                        typeof(CameraRig).GetField("m_TargetPosition", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(intakeRig, rigTarget);
                        if (mapAreaField == null) errors.Add("camera:map-area-field-missing");
                        else mapAreaField.SetValue(intakeRig, rigMapArea);
                        if (intakeCamera != null) { intakeCamera.transform.localPosition = cameraLocalPosition; intakeCamera.transform.localRotation = cameraLocalRotation; }
                        if (intakeRig.transform.position != rigPosition || intakeRig.transform.rotation != rigRotation || intakeRig.GetPosition() != rigTarget ||
                            (mapAreaField != null && !ReferenceEquals(mapAreaField.GetValue(intakeRig), rigMapArea)) ||
                            (intakeCamera != null && (intakeCamera.transform.localPosition != cameraLocalPosition || intakeCamera.transform.localRotation != cameraLocalRotation)))
                            errors.Add("camera:not-restored");
                    }
                }
                catch (Exception error) { errors.Add("camera:" + error.Message); }
                JObject lightingAfter = S5Lighting();
                JObject lightingDiff = S5LightingDiff(lightingBefore, lightingAfter);
                bool lighting = (bool)lightingDiff["unchanged"];
                record["lightingBefore"] = lightingBefore; record["lightingAfter"] = lightingAfter; record["lightingDiff"] = lightingDiff; record["restoreErrors"] = errors;
                Sprint25Check("s5-babau-" + scene + "-restored", errors.Count == 0 && lighting && ledger.Holds && ownedLeft == 0,
                    new JObject { ["errors"] = errors, ["globalLightingUnchanged"] = lighting, ["lightingDiff"] = lightingDiff, ["summonLedger"] = summons, ["ownedLeft"] = ownedLeft },
                    "The Babau's own materials return to the shipped albedo (temporary copies destroyed); no owned summon survives, every summon attributable to the fixture's caster is retired with none surviving, none is ambiguous and another summoner's summons are left alone; the party camera rig returns to its intake target, position, rotation and local map area and its camera to its intake local pose, ambient and fog are unchanged, every light enabled in both readbacks keeps its type and colour, and no lit light was added (removed lights are listed without a claimed cause; intensities are recorded, since some scene lights are animated).");
                RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, phase + ".json"), record.ToString(Formatting.Indented));
            }
            JArray measured = record["states"] as JArray;
            // Every state sees the same enabled lights with the same type and colour.
            Func<JToken, string> lightKey = lights => string.Join("|", ((JArray)lights).Select(light => (string)light["id"] + ":" + (string)light["type"] + ":" + light["color"].ToString(Formatting.None)));
            bool lightsStable = measured != null && measured.Count > 0 && measured.All(state => lightKey(state["lights"]) == lightKey(measured[0]["lights"]));
            // Intensities are not required equal (scene candles are animated); their
            // largest relative change across the four states is reported.
            double intensityVariation = 0;
            bool lightsBeforeStable = lightsStable && measured.All(state => state["lightsBefore"] != null && lightKey(state["lightsBefore"]) == lightKey(measured[0]["lights"]));
            if (lightsBeforeStable)
                for (int light = 0; light < ((JArray)measured[0]["lights"]).Count; light++)
                {
                    double[] values = measured.SelectMany(state => new[] { (double)((JArray)state["lights"])[light]["intensity"],
                        (double)((JArray)state["lightsBefore"])[light]["intensity"] }).ToArray();
                    if (values.Max() > 0) intensityVariation = Math.Max(intensityVariation, (values.Max() - values.Min()) / values.Max());
                }
            record["stateLightIntensityVariation"] = Math.Round(intensityVariation, 4);
            // An animated light brightening during a state would lift its luma: the
            // intensities read before and after every state's renders agree within 1%.
            bool intensitiesHeld = lightsBeforeStable && intensityVariation <= .01;
            JObject proof = record["sourceProof"] as JObject;
            bool proven = proof != null && (int)proof["texelsDifferingFromScaledSource"] == 0 && (int)proof["clippedAtGain"] == 0;
            JObject babauCast = record["cast"] as JObject;
            bool drawn = babauCast != null && (bool?)babauCast["dissolveSettled"] == true;
            bool complete = drawn && measured != null && measured.Count == S5BabauGains.Length && proven && lightsStable && intensitiesHeld &&
                measured.Select(state => (double)state["gain"]).Distinct().Count() == S5BabauGains.Length && measured.Count(state => (bool)state["shipped"]) == 1 &&
                measured.All(state => (int)state["bodyPixels"] > 400 && (bool)state["inFrame"] && (double)state["maskVisibleShare"] >= .9 && (bool)state["cameraHeld"] &&
                    (bool)state["rendererBound"] && state["commonVisiblePixels"] != null && (int)state["commonVisiblePixels"] > 400);
            // The verdict also lands in the sidecar written above.
            record["measuredVerdict"] = new JObject { ["complete"] = complete, ["intensitiesHeld"] = intensitiesHeld };
            RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, phase + ".json"), record.ToString(Formatting.Indented));
            Sprint25Check("s5-babau-" + scene + "-measured", complete, new JObject { ["states"] = measured == null ? 0 : measured.Count, ["sourceProof"] = proof,
                    ["lightsStable"] = lightsStable, ["intensitiesHeld"] = intensitiesHeld, ["intensityVariation"] = record["stateLightIntensityVariation"],
                    ["commonVisiblePixels"] = measured == null ? null : new JArray(measured.Select(state => state["commonVisiblePixels"])),
                    ["bodyPixels"] = measured == null ? null : new JArray(measured.Select(state => state["bodyPixels"])),
                    ["maskVisibleShare"] = measured == null ? null : new JArray(measured.Select(state => state["maskVisibleShare"])),
                    ["cameraHeld"] = measured == null ? null : new JArray(measured.Select(state => state["cameraHeld"])) },
                "The live shipped albedo equals the policy gain applied to the decoded source PNG with no texel clipped, and the four distinct gain states (the shipped gain exactly once) of the live Babau were rendered from the same held camera pose and the same enabled lights (intensities read before and after every state agreeing within 1%), each with its texture on the body's materials and no renderer property block setting _MainTex, its body mask over 400 pixels, in frame and at least 90% visible in the native frame (pixels that change when the body is hidden); every state's luma statistics are scored on the same pixels, those visible in all four states (over 400).");
        }

        // The Babau albedo PNG the loader read (assets/sprint36-demons), decoded
        // by the engine's own ImageConversion into a temporary texture.
        private Color32[] S5BabauSourceTexels(int width, int height)
        {
            string path = Path.Combine(_context.ModEntry.Path, Path.Combine("assets", Path.Combine("sprint36-demons", InfernalVisualPolicy36.Babau + "-albedo.png")));
            var texture = new Texture2D(2, 2, TextureFormat.ARGB32, false);
            try
            {
                var load = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule", true)
                    .GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });
                if (!(bool)load.Invoke(null, new object[] { texture, File.ReadAllBytes(path), false }) || texture.width != width || texture.height != height)
                    throw new InvalidOperationException("The Babau source albedo did not decode at the shipped size.");
                return texture.GetPixels32();
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        private static byte S5BabauChannel(byte value, double factor)
        {
            double scaled = Math.Round(value * factor, MidpointRounding.AwayFromZero);
            return scaled <= 0 ? (byte)0 : scaled >= 255 ? (byte)255 : (byte)scaled;
        }

        private static JArray S5Color(Color value)
        { return new JArray(Math.Round(value.r, 4), Math.Round(value.g, 4), Math.Round(value.b, 4), Math.Round(value.a, 4)); }

        private static JObject S5Lighting()
        {
            var lights = UnityEngine.Object.FindObjectsOfType<Light>().Where(light => light.enabled && light.gameObject.activeInHierarchy)
                .OrderBy(light => light.GetInstanceID()).Select(light => new JObject { ["id"] = light.GetInstanceID(), ["name"] = light.name, ["type"] = light.type.ToString(),
                    ["intensity"] = Math.Round(light.intensity, 4), ["color"] = S5Color(light.color) });
            return new JObject { ["ambientMode"] = RenderSettings.ambientMode.ToString(), ["ambientLight"] = S5Color(RenderSettings.ambientLight),
                ["ambientEquator"] = S5Color(RenderSettings.ambientEquatorColor), ["ambientGround"] = S5Color(RenderSettings.ambientGroundColor),
                ["ambientIntensity"] = Math.Round(RenderSettings.ambientIntensity, 4), ["fog"] = RenderSettings.fog,
                ["fogColor"] = S5Color(RenderSettings.fogColor), ["fogMode"] = RenderSettings.fogMode.ToString(),
                ["fogDensity"] = Math.Round(RenderSettings.fogDensity, 6), ["fogStart"] = Math.Round(RenderSettings.fogStartDistance, 4),
                ["fogEnd"] = Math.Round(RenderSettings.fogEndDistance, 4), ["lights"] = new JArray(lights) };
        }

        private static JObject S5LightingDiff(JObject before, JObject after)
        {
            bool global = new[] { "ambientMode", "ambientLight", "ambientEquator", "ambientGround", "ambientIntensity", "fog", "fogColor", "fogMode",
                "fogDensity", "fogStart", "fogEnd" }.All(key => JToken.DeepEquals(before[key], after[key]));
            var was = ((JArray)before["lights"]).Cast<JObject>().ToDictionary(light => (int)light["id"]);
            var now = ((JArray)after["lights"]).Cast<JObject>().ToDictionary(light => (int)light["id"]);
            var changed = new JArray(was.Keys.Where(now.ContainsKey).Where(id => !JToken.DeepEquals(was[id]["type"], now[id]["type"]) ||
                !JToken.DeepEquals(was[id]["color"], now[id]["color"])).Select(id => new JObject { ["before"] = was[id], ["after"] = now[id] }));
            var addedLit = now.Keys.Where(id => !was.ContainsKey(id) && (double)now[id]["intensity"] > 0).ToArray();
            return new JObject { ["unchanged"] = global && changed.Count == 0 && addedLit.Length == 0, ["globalUnchanged"] = global, ["changedLights"] = changed,
                ["addedLitLights"] = addedLit.Length,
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
                try { RenderTexture.active = active; if (depth != null) depth.enabled = depthBefore; }
                finally { camera.targetTexture = target; }
            }
        }

        private const int S5BabauMaskLayer = 30;

        // The body renderer alone, drawn by a temporary clean copy of the game
        // camera (no post-processing components, no MSAA) that sees only an
        // isolated layer, against pure green: every other pixel is body. The
        // body's layer is restored and the camera destroyed before returning.
        private static bool[] S5BabauMask(Camera camera, SkinnedMeshRenderer body, RenderTexture texture, Texture2D pixels)
        {
            var holder = new GameObject("KMG_S5BabauMaskCamera");
            int layer = body.gameObject.layer;
            RenderTexture active = RenderTexture.active;
            try
            {
                Camera clean = holder.AddComponent<Camera>();
                clean.CopyFrom(camera);
                clean.enabled = false; clean.allowMSAA = false;
                clean.cullingMask = 1 << S5BabauMaskLayer;
                clean.clearFlags = CameraClearFlags.SolidColor;
                clean.backgroundColor = new Color(0f, 1f, 0f, 1f);
                clean.targetTexture = texture;
                body.gameObject.layer = S5BabauMaskLayer;
                clean.Render();
                RenderTexture.active = texture;
                pixels.ReadPixels(new Rect(0, 0, S5BabauWidth, S5BabauHeight), 0, 0, false);
                pixels.Apply(false);
                Color32[] keyed = pixels.GetPixels32();
                var mask = new bool[keyed.Length];
                for (int i = 0; i < keyed.Length; i++) mask[i] = !(keyed[i].r < 8 && keyed[i].g > 247 && keyed[i].b < 8);
                return mask;
            }
            finally
            {
                try { RenderTexture.active = active; UnityEngine.Object.DestroyImmediate(holder); }
                finally { if (body != null) body.gameObject.layer = layer; }
            }
        }

        private sealed class S5BabauRenderSet { internal Color32[] With; internal bool[] Mask, Visible; }

        // Every gain state's luma statistics on one pixel set: the mask pixels
        // visible (changed by hiding the body) in all four states, so a gain that
        // brightens a patch to the background's level cannot drop it from its own
        // sample. The background ring uses each state's own frame around the
        // shared mask's box.
        private static void S5BabauScoreCommon(JArray states, List<S5BabauRenderSet> renders)
        {
            if (renders.Count == 0 || renders.Count != states.Count) return;
            int length = renders[0].With.Length;
            var common = new bool[length]; var mask = new bool[length];
            int commonCount = 0, minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            for (int i = 0; i < length; i++)
            {
                mask[i] = renders.All(set => set.Mask[i]);
                common[i] = mask[i] && renders.All(set => set.Visible[i]);
                if (!common[i]) continue;
                commonCount++;
                int x = i % S5BabauWidth, y = i / S5BabauWidth;
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
            }
            Func<Color32, double> luma = c => .2126 * c.r + .7152 * c.g + .0722 * c.b;
            for (int s = 0; s < states.Count; s++)
            {
                var state = (JObject)states[s];
                state["commonVisiblePixels"] = commonCount;
                if (commonCount == 0) continue;
                Color32[] with = renders[s].With;
                var bodyLuma = new List<double>(commonCount);
                double sum = 0, square = 0;
                for (int i = 0; i < length; i++) if (common[i]) { double l = luma(with[i]); sum += l; square += l * l; bodyLuma.Add(l); }
                double mean = sum / commonCount, spread = Math.Sqrt(Math.Max(0, square / commonCount - mean * mean));
                bodyLuma.Sort();
                int padX = (maxX - minX + 1) / 4, padY = (maxY - minY + 1) / 4;
                double bgSum = 0; int bgCount = 0;
                for (int y = Math.Max(0, minY - padY); y <= Math.Min(S5BabauHeight - 1, maxY + padY); y++)
                    for (int x = Math.Max(0, minX - padX); x <= Math.Min(S5BabauWidth - 1, maxX + padX); x++)
                    { int i = y * S5BabauWidth + x; if (!renders.Any(set => set.Mask[i])) { bgSum += luma(with[i]); bgCount++; } }
                double background = bgCount == 0 ? 0 : bgSum / bgCount;
                // The state's own-sample figures stay alongside, renamed.
                foreach (string field in new[] { "bodyMeanLuma", "bodyLumaP10", "bodyLumaP90", "bodyLumaSpread", "backgroundMeanLuma", "silhouetteContrast", "bodyPixelsNearBlack" })
                    if (state[field] != null) state["ownSample_" + field] = state[field];
                state["bodyMeanLuma"] = Math.Round(mean, 2);
                state["bodyLumaP10"] = Math.Round(bodyLuma[bodyLuma.Count / 10], 2);
                state["bodyLumaP90"] = Math.Round(bodyLuma[bodyLuma.Count * 9 / 10], 2);
                state["bodyLumaSpread"] = Math.Round(spread, 2);
                state["backgroundMeanLuma"] = Math.Round(background, 2);
                state["silhouetteContrast"] = Math.Round(Math.Abs(mean - background), 2);
                state["bodyPixelsNearBlack"] = bodyLuma.Count(l => l < 16);
            }
        }

        private JObject S5BabauMeasure(Camera camera, SkinnedMeshRenderer body, string name, List<S5BabauRenderSet> renders)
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
                // The metric render drops only the body's own cast shadow, so the
                // background ring holds the scene, not the shadow it throws.
                var casting = body.shadowCastingMode;
                Color32[] with;
                try
                {
                    body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    with = S5BabauRender(camera, texture, pixels);
                }
                finally { body.shadowCastingMode = casting; }
                bool[] mask = S5BabauMask(camera, body, texture, pixels);
                // Occlusion guard: a mask pixel is body only if hiding the body
                // changes the native frame there (scenery in front does not change).
                bool enabled = body.enabled;
                Color32[] without;
                try { body.enabled = false; without = S5BabauRender(camera, texture, pixels); }
                finally { body.enabled = enabled; }
                Func<Color32, double> luma = c => .2126 * c.r + .7152 * c.g + .0722 * c.b;
                int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1, count = 0;
                for (int i = 0; i < with.Length; i++)
                {
                    if (!mask[i]) continue;
                    count++;
                    int x = i % S5BabauWidth, y = i / S5BabauWidth;
                    minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                }
                // Body statistics use only mask pixels that change when the body is
                // hidden: scenery in front of the body, and anything a global
                // post-render callback (a candle halo) draws into the mask camera,
                // does not change and is excluded.
                var visible = new bool[with.Length];
                int visibleCount = 0;
                for (int i = 0; i < with.Length; i++)
                    if (mask[i] && Math.Abs(luma(with[i]) - luma(without[i])) >= 2) { visible[i] = true; visibleCount++; }
                renders.Add(new S5BabauRenderSet { With = with, Mask = mask, Visible = visible });
                var result = new JObject { ["image"] = name + ".jpg", ["bodyPixels"] = count, ["visibleBodyPixels"] = visibleCount,
                    ["maskVisibleShare"] = count == 0 ? 0 : Math.Round(visibleCount / (double)count, 4) };
                if (count == 0 || visibleCount == 0) { result["inFrame"] = false; return result; }
                double sum = 0, square = 0;
                var bodyLuma = new List<double>();
                for (int i = 0; i < with.Length; i++) if (visible[i]) { double l = luma(with[i]); sum += l; square += l * l; bodyLuma.Add(l); }
                double mean = sum / visibleCount, spread = Math.Sqrt(Math.Max(0, square / visibleCount - mean * mean));
                bodyLuma.Sort();
                // The background is the unmasked pixels of the same render inside
                // the body's box grown by a quarter on each side.
                int padX = (maxX - minX + 1) / 4, padY = (maxY - minY + 1) / 4;
                double bgSum = 0; int bgCount = 0;
                for (int y = Math.Max(0, minY - padY); y <= Math.Min(S5BabauHeight - 1, maxY + padY); y++)
                    for (int x = Math.Max(0, minX - padX); x <= Math.Min(S5BabauWidth - 1, maxX + padX); x++)
                    { int i = y * S5BabauWidth + x; if (!mask[i]) { bgSum += luma(with[i]); bgCount++; } }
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
