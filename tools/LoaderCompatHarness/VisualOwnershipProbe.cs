using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.View;
using Kingmaker.Visual.MaterialEffects;
using Kingmaker.Visual.MaterialEffects.RimLighting;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        private const string SummoningTypes = "KingmakerGunslinger.Summoning.";

        /// <summary>
        /// Who still holds a texture, a target body or a rim colour, asked of the running engine: a texture bound only through another
        /// property of an unused material, forty dismissals at once, a pause, an area reload, a body whose bones change under one mesh, and a
        /// material controller that moves from one creature to another.
        /// </summary>
        private IEnumerator<object> VisualOwnership()
        {
            foreach (object wait in RetiredTextures()) yield return wait;
            foreach (object wait in StrikeTargets()) yield return wait;
            using (HoldNewUnits("creatures with a rim colour")) foreach (object wait in RimOwners()) yield return wait;
            foreach (object wait in TexturesAcrossAreas()) yield return wait;
        }

        /// <summary>Retired in one area, looked for in another. It leaves the area, so it comes last.</summary>
        private IEnumerable<object> TexturesAcrossAreas()
        {
            var row = new JObject();
            Record["areaChange"] = row;
            MethodInfo retire = Product(SummoningTypes + "GiantSummonPaletteJanitor").GetMethod("Retire", Any);
            // Marked so that the engine's own clean-up between areas leaves them to the product.
            Func<string, Texture2D> make = name => new Texture2D(64, 64) { name = name, hideFlags = HideFlags.HideAndDontSave };
            Texture2D free = make("KMG_ProbeFree"), held = make("KMG_ProbeHeld"), late = make("KMG_ProbeLater");
            Material source = Resources.FindObjectsOfTypeAll<Material>().First(value => value != null && value.HasProperty("_MainTex"));
            var foreign = new Material(source) { name = "KMG_ProbeForeignArea", hideFlags = HideFlags.HideAndDontSave };
            var second = new Material(source) { name = "KMG_ProbeSecondArea", hideFlags = HideFlags.HideAndDontSave };
            tentacles.Own("area probe", () =>
            {
                UnityEngine.Object.Destroy(foreign);
                UnityEngine.Object.Destroy(second);
                foreach (Texture2D texture in new[] { held, free, late }) if (texture != null) UnityEngine.Object.Destroy(texture);
            });
            foreign.SetTexture("_MainTex", held);
            second.SetTexture("_MainTex", free);
            var away = Blueprint<Kingmaker.Globalmap.Blueprints.BlueprintLocation>("away").AreaEntrance;
            retire.Invoke(null, new object[] { held });
            retire.Invoke(null, new object[] { free });
            double retired = Time.realtimeSinceStartup;
            Game.Instance.LoadArea(away, AutoSaveMode.None);
            yield return Until("the other area", () => !LoadingProcess.Instance.IsLoadingInProcess && Game.Instance.CurrentlyLoadedArea == away.Area, 150);
            double waited = Time.realtimeSinceStartup - retired;
            row["secondsUntilArrival"] = Math.Round(waited, 1);
            row["outcomeOnArrival"] = (string)ProductStatic(SummoningTypes + "GiantSummonPaletteJanitor", "Outcome");
            Expect(free != null && held != null, "a texture that a material holds did not survive the change of area");
            // Let go in the new area. Only a retirement that came along can still know this texture, and only before its deadline.
            second.SetTexture("_MainTex", null);
            yield return Until("two seconds", RealSeconds(2), 5);
            bool withinDeadline = waited < 8;
            row["retirementCameAlong"] = withinDeadline ? (JToken)(free == null) : "not decided: the load took longer than the deadline";
            if (withinDeadline) Expect(free == null, "a texture let go after the change of area was forgotten");
            // Retirement works in the new area too.
            retire.Invoke(null, new object[] { late });
            yield return Until("one second", RealSeconds(1), 5);
            row["lateGone"] = late == null;
            Expect(late == null, "a texture retired in the new area was kept");
            yield return Until("the deadline", () => Time.realtimeSinceStartup > retired + 11, 20);
            row["heldKept"] = held != null;
            row["outcome"] = (string)ProductStatic(SummoningTypes + "GiantSummonPaletteJanitor", "Outcome");
            Expect(held != null, "a texture was destroyed at its deadline while a material held it");
            Expect(((string)row["outcome"]).StartsWith("outstanding=0;", StringComparison.Ordinal), "a texture was still waiting after its deadline: " + row["outcome"]);
        }

        private IEnumerable<object> RetiredTextures()
        {
            var row = new JObject();
            Record["textures"] = row;
            Type janitor = Product(SummoningTypes + "GiantSummonPaletteJanitor");
            MethodInfo retire = janitor.GetMethod("Retire", Any), bound = janitor.GetMethod("Bound", Any);
            Func<string, Texture2D> make = name => new Texture2D(64, 64, TextureFormat.RGBA32, false) { name = name };
            Func<Texture2D, bool> held = texture => (bool)bound.Invoke(null, new object[] { texture });

            // A material that no renderer uses, from a shader of the game with more than one texture property.
            Material source = null;
            int property = 0;
            string propertyName = null;
            Texture2D sample = make("KMG_ProbeSample");
            var shaders = new HashSet<Shader>();
            foreach (Material material in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (material == null || material.shader == null || !shaders.Add(material.shader)) continue;
                // Not one of the usual names, which an observer that knows only those would have found, and one that takes a flat texture:
                // a slot for a cube map refuses it.
                var trial = new Material(material) { hideFlags = HideFlags.HideAndDontSave };
                propertyName = material.GetTexturePropertyNames().FirstOrDefault(name =>
                {
                    if (name == "_MainTex" || name == "_BaseMap" || name == "_BumpMap" || name == "_MasksMap" || !trial.HasProperty(name)) return false;
                    trial.SetTexture(name, sample);
                    return ReferenceEquals(trial.GetTexture(name), sample);
                });
                UnityEngine.Object.DestroyImmediate(trial);
                if (propertyName == null) continue;
                source = material;
                property = Shader.PropertyToID(propertyName);
                break;
            }
            UnityEngine.Object.DestroyImmediate(sample);
            Expect(source != null, "no loaded material has a second texture property");
            if (source == null) yield break;
            row["shader"] = source.shader.name;
            row["property"] = propertyName;
            var foreign = new Material(source) { name = "KMG_ProbeForeign", hideFlags = HideFlags.HideAndDontSave };
            Texture2D kept = make("KMG_ProbeKept"), late = make("KMG_ProbeLate");
            tentacles.Own("probe material", () => { if (foreign != null) UnityEngine.Object.Destroy(foreign); });
            tentacles.Own("probe textures", () => { foreach (Texture2D texture in new[] { kept, late }) if (texture != null) UnityEngine.Object.Destroy(texture); });
            Expect(!held(kept), "an unbound texture counts as held");
            foreign.SetTexture(property, kept);
            Expect(held(kept), "a texture held only through " + propertyName + " of an unused material counts as free");
            row["materials"] = Resources.FindObjectsOfTypeAll<Material>().Length;
            var times = new List<double>();
            for (int i = 0; i < 20; i++)
            {
                var watch = Stopwatch.StartNew();
                held(late);
                times.Add(watch.Elapsed.TotalMilliseconds);
            }
            row["sweepMs"] = new JObject { ["median"] = Math.Round(times.OrderBy(value => value).ElementAt(10), 3), ["max"] = Math.Round(times.Max(), 3) };

            foreach (bool paused in new[] { false, true })
            {
                staysPaused = paused;
                Game.Instance.IsPaused = paused;
                int looks = 0, looksPaused = 0;
                Action look = () => { looks++; if (Game.Instance.IsPaused) looksPaused++; };
                var many = Enumerable.Range(0, 40).Select(i => make("KMG_ProbeMany" + i)).ToArray();
                Texture2D released = make("KMG_ProbeReleased");
                foreign.SetTexture(property, released);
                foreach (Texture2D texture in many.Concat(new[] { released })) retire.Invoke(null, new object[] { texture });
                double began = Time.realtimeSinceStartup;
                yield return Until("the free textures to go", () => { look(); return many.All(texture => texture == null) || Time.realtimeSinceStartup > began + 5; }, 10);
                string at = paused ? "paused" : "running";
                row[at + " fortyGoneAfterMs"] = Math.Round((Time.realtimeSinceStartup - began) * 1000);
                Expect(many.All(texture => texture == null), at + ": textures that nothing uses were kept");
                yield return Until("a second", RealSeconds(1), 5);
                Expect(released != null, at + ": a texture was destroyed while a material held it");
                foreign.SetTexture(property, null);
                began = Time.realtimeSinceStartup;
                yield return Until("the released texture to go", () => { look(); return released == null || Time.realtimeSinceStartup > began + 3; }, 6);
                Expect(released == null, at + ": a texture was kept after its last material let go");
                look();
                row[at + " looks"] = looks;
                row[at + " looksWhilePaused"] = looksPaused;
                Expect(looksPaused == (paused ? looks : 0), at + ": the pause did not last as planned");
                row[at + " outcome"] = (string)ProductStatic(SummoningTypes + "GiantSummonPaletteJanitor", "Outcome");
            }

            // Held past the deadline.
            staysPaused = false;
            Game.Instance.IsPaused = false;
            foreign.SetTexture(property, kept);
            retire.Invoke(null, new object[] { kept });
            GameObject holder = Resources.FindObjectsOfTypeAll<GameObject>().FirstOrDefault(value => value != null && value.name == "KMG_GiantPaletteJanitor");
            row["holderScene"] = holder == null ? null : holder.scene.name;
            Expect(holder != null && holder.scene.name == "DontDestroyOnLoad", "the retirement would end with the area's scene");
            yield return Until("the deadline", RealSeconds(11), 20);
            Expect(kept != null, "a texture was destroyed at its deadline while a material held it");
            row["afterDeadline"] = (string)ProductStatic(SummoningTypes + "GiantSummonPaletteJanitor", "Outcome");
        }

        private static Func<bool> RealSeconds(double seconds)
        {
            double until = Time.realtimeSinceStartup + seconds;
            return () => Time.realtimeSinceStartup >= until;
        }

        private IEnumerable<object> StrikeTargets()
        {
            var row = new JObject();
            Record["strikeTargets"] = row;
            Type type = Product(SummoningTypes + "StrikeTargetRenderer");
            object finder = Activator.CreateInstance(type, true);
            MethodInfo find = type.GetMethod("Find", Any), clear = type.GetMethod("Clear", Any);
            Func<bool> holds = () => (bool)type.GetProperty("HoldsAnything", Any).GetValue(finder, null);
            var root = new GameObject("KMG_ProbeBody");
            Mesh mesh = null, other = null;
            using (tentacles.Hold("probe body", () =>
            {
                UnityEngine.Object.Destroy(root);
                if (mesh != null) UnityEngine.Object.Destroy(mesh);
                if (other != null) UnityEngine.Object.Destroy(other);
            }))
            {
                Func<int, Mesh> body = count =>
                {
                    var made = new Mesh { vertices = Enumerable.Range(0, count).Select(i => new Vector3(i % 10, i / 10, i % 3)).ToArray() };
                    made.triangles = new[] { 0, 1, 11 };
                    made.RecalculateBounds();
                    return made;
                };
                Func<string, int, Transform[]> bones = (name, count) => Enumerable.Range(0, count).Select(i => { var bone = new GameObject(name + i); bone.transform.SetParent(root.transform, false); return bone.transform; }).ToArray();
                mesh = body(120);
                other = body(120);
                SkinnedMeshRenderer[] parts = new[] { "A", "B" }.Select((name, i) =>
                {
                    var part = new GameObject(name);
                    part.transform.SetParent(root.transform, false);
                    SkinnedMeshRenderer renderer = part.AddComponent<SkinnedMeshRenderer>();
                    renderer.sharedMesh = mesh;
                    renderer.bones = bones(name, 10 + i * 5);
                    return renderer;
                }).ToArray();
                Transform view = root.transform;
                Func<object> found = () => find.Invoke(finder, new object[] { view });
                Expect(ReferenceEquals(found(), parts[1]), "the body with more bones was not chosen");
                Expect(holds(), "nothing is remembered during a strike");
                parts[1].enabled = false;
                Expect(ReferenceEquals(found(), parts[0]), "a hidden body is still chosen");
                parts[1].enabled = true;
                // New bones under the same mesh and vertex count.
                found();
                int due = Convert.ToInt32(type.GetField("FramesPerCount", Any).GetRawConstantValue()), changed = Time.frameCount, seen = -1;
                parts[1].bones = bones("fewer", 8);
                yield return Until("the changed bones", () =>
                {
                    if (seen < 0 && ReferenceEquals(found(), parts[0])) seen = Time.frameCount - changed;
                    return seen >= 0 || Time.frameCount - changed > due * 5;
                }, 20);
                row["framesUntilNewBonesCount"] = seen;
                Expect(seen >= 0 && seen <= due + 1, "new bones under the same mesh were seen after " + seen + " frames");
                // A new mesh is read at once, as is another view.
                parts[1].bones = bones("more", 20);
                parts[1].sharedMesh = other;
                Expect(ReferenceEquals(found(), parts[1]), "a new mesh with its bones was not read at once");
                find.Invoke(finder, new object[] { null });
                Expect(!holds(), "a target without a view is still held");
                found();
                clear.Invoke(finder, null);
                Expect(!holds(), "a finished strike still holds its target");
                // Same mesh, fewer bones: only a kept count could still choose this body.
                parts[1].bones = bones("few", 8);
                Expect(ReferenceEquals(found(), parts[0]), "a cleared strike remembered the bones of the last one");
                // Every pose clears before it aims at a hit. A body that has lost its bones under the same mesh is no target then, although it was one a moment ago.
                parts[0].bones = bones("tooFew", 7);
                clear.Invoke(finder, null);
                Expect(ReferenceEquals(found(), parts[1]), "a body with seven bones was still chosen for the hit");
                parts[1].bones = bones("tooFewAsWell", 7);
                clear.Invoke(finder, null);
                Expect(found() == null, "a hit was aimed at a view without an eligible body");
            }
        }

        private IEnumerable<object> RimOwners()
        {
            var row = new JObject();
            Record["rim"] = row;
            Type variants = Product(SummoningTypes + "ExpandedSummoningVisualVariantPatch"), patch = Product(SummoningTypes + "ExpandedSummoningRimAnimationPatch");
            Vector3 at = Game.Instance.Player.MainCharacter.Value.Position;
            var registered = (IDictionary)variants.GetField("Variants", Any).GetValue(null);
            string lit = registered.Keys.Cast<string>().OrderBy(name => name, StringComparer.Ordinal).FirstOrDefault(name => Member(registered[name], "Rim") != null);
            Expect(lit != null, "no summon has a rim colour");
            if (lit == null) yield break;
            BlueprintUnit blueprint = ResourcesLibrary.GetBlueprints<BlueprintUnit>().First(value => value != null && value.name == lit);
            UnitEntityData bright = Game.Instance.EntityCreator.SpawnUnit(blueprint, at + Vector3.right * 2f, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
            spawned.Add(bright);
            UnitEntityData plain = Gunslinger("RimWitness", at + Vector3.left * 2f, 1, 12);
            yield return Until("two views", () => bright.IsInState && bright.View != null && plain.IsInState && plain.View != null, 20);
            var moved = new GameObject("KMG_ProbeRim");
            using (tentacles.Hold("probe rim", () => UnityEngine.Object.Destroy(moved)))
            {
                moved.SetActive(false);
                moved.transform.SetParent(bright.View.transform, false);
                StandardMaterialController controller = moved.AddComponent<StandardMaterialController>();
                var rims = (RimLightingAnimationController)patch.GetMethod("RimControllerOf", Any).Invoke(null, new object[] { controller });
                MethodInfo prefix = patch.GetMethod("Prefix", Any);
                Func<UnitEntityData, string> ask = owner =>
                {
                    moved.transform.SetParent(owner.View.transform, false);
                    // Each creature brings its own animation, as the game's setups do.
                    var gradient = new Gradient();
                    gradient.SetKeys(new[] { new GradientColorKey(Color.gray, 0f), new GradientColorKey(Color.gray, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
                    var settings = new RimLightingAnimationSettings { LoopAnimation = true, ColorOverLifetime = gradient, IntensityOverLifetime = AnimationCurve.Linear(0, 1, 1, 1), IntensityScale = 0.123f };
                    rims.Animations.Clear();
                    rims.Animations.Add(settings);
                    prefix.Invoke(null, new object[] { controller });
                    return settings.IntensityScale == 0.123f ? "left alone" : "recoloured";
                };
                string[] order = { ask(bright), ask(plain), ask(bright), ask(plain) };
                // One pooled effect that serves both creatures in turn, as the game's pool may do.
                var own = new Gradient();
                own.SetKeys(new[] { new GradientColorKey(Color.gray, 0f), new GradientColorKey(Color.gray, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
                var pooled = new RimLightingAnimationSettings { LoopAnimation = true, ColorOverLifetime = own, IntensityOverLifetime = AnimationCurve.Linear(0, 1, 1, 1), IntensityScale = 0.123f };
                Func<UnitEntityData, string> serve = owner =>
                {
                    moved.transform.SetParent(owner.View.transform, false);
                    rims.Animations.Clear();
                    rims.Animations.Add(pooled);
                    prefix.Invoke(null, new object[] { controller });
                    return pooled.IntensityScale == 0.123f && ReferenceEquals(pooled.ColorOverLifetime, own) ? "its own" : "recoloured";
                };
                var served = new List<string>();
                foreach (UnitEntityData owner in new[] { bright, plain, bright, plain })
                {
                    served.Add(serve(owner));
                    yield return GameFrames(3);
                }
                row["pooledEffect"] = new JArray(served);
                Expect(served.SequenceEqual(new[] { "recoloured", "its own", "recoloured", "its own" }), "a pooled effect kept another creature's rim colour: " + string.Join(", ", served));
                row["creature"] = lit;
                row["order"] = new JArray(order);
                Expect(order.SequenceEqual(new[] { "recoloured", "left alone", "recoloured", "left alone" }), "a rim colour, or its absence, followed the controller to another creature: " + string.Join(", ", order));
            }
        }
    }
}
