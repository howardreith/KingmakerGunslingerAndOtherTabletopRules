using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using UnityEngine;
using UnityEngine.Rendering;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    /// <summary>
    /// The field as the player sees it. It reads which creatures are held and never decides anything: no dice, timers that
    /// matter, colliders, units or navigation. It stands beside the native area view, so a finished field can retract.
    /// </summary>
    internal sealed class BlackTentaclesView : MonoBehaviour
    {
        private const int Searchers = 38, Rim = 20, FirstGripSlots = 16, LimbsPerGrip = 3;
        private const float EmergeSeconds = 0.6f, GrabSeconds = 0.42f, LoosenSeconds = 0.5f, SinkSeconds = 0.55f, SqueezeSeconds = 0.6f;
        private const int FloorMask = 0x200101;
        private static readonly RaycastHit[] FloorHits = new RaycastHit[16];
        private static readonly Dictionary<string, BlackTentaclesView> Open = new Dictionary<string, BlackTentaclesView>(StringComparer.Ordinal);
        private static Texture2D s_skin, s_light;

        private sealed class Grip
        {
            internal UnitEntityData Unit;
            internal Vector3 Feet;
            internal float Radius, Height, Emerged, Closed, Squeeze;
            internal bool Holding;
            internal int Slot;
        }

        /// <summary>Where a nearby creature stands in this frame, from the field's centre.</summary>
        private struct Body { internal float X, Z, Radius; }

        private static readonly TentacleFrameLoad Load = new TentacleFrameLoad();

        private AreaEffectEntityData _area;
        private TentacleShape[] _limbs;
        private Vector3[] _roots;
        private bool[] _planted;
        // Each searcher's current turn away from a nearby creature, and how far it has sunk to make room.
        private float[] _turn, _sink;
        private readonly List<UnitEntityData> _bodies = new List<UnitEntityData>();
        private readonly List<Body> _near = new List<Body>();
        private float _nextBodies;
        private TentacleMeshBuilder _builder;
        private int _gripSlots = FirstGripSlots;
        private Material _material;
        private readonly List<Grip> _grips = new List<Grip>();
        private Grip[] _bySlot = new Grip[FirstGripSlots];
        private readonly TentaclePoint[] _search = new TentaclePoint[TentaclePose.Rings], _wrap = new TentaclePoint[TentaclePose.Rings];
        private float _time, _age, _ending;
        private bool _retreating, _chosen;
        private MeshRenderer _renderer;
        private int _turnOfFrame;
        private BlackTentaclesEdge _edge;
        private BlackTentaclesSound _sound;
        private TextMesh _label;
        private double _labelLeft = -1;
        private string _labelShare;

        internal static int OpenCount { get { return Open.Count; } }
        internal int GripCount { get { return _grips.Count; } }
        internal bool Retreating { get { return _retreating; } }

        internal static BlackTentaclesView For(AreaEffectEntityData area)
        {
            BlackTentaclesView view;
            return area != null && Open.TryGetValue(area.UniqueId, out view) && view != null && !view._retreating ? view : null;
        }

        /// <summary>Opens the view. A restored field appears already risen, with its current holds already closed.</summary>
        internal static void Ensure(AreaEffectEntityData area, bool justCast, IEnumerable<UnitEntityData> held)
        {
            if (area == null || area.View == null || For(area) != null) return;
            var root = new GameObject("KMG_BlackTentacles_" + area.UniqueId);
            BlackTentaclesView view = null;
            try
            {
                root.transform.position = area.View.transform.position;
                root.layer = area.View.gameObject.layer;
                view = root.AddComponent<BlackTentaclesView>();
                view.Build(area, justCast);
                if (!justCast)
                {
                    foreach (UnitEntityData unit in held) view.Close(unit, true);
                    // Also right in a paused game, where the first movement may be a long time off.
                    view.Pose(false);
                }
                view.Adorn(justCast);
                Open[area.UniqueId] = view;
            }
            catch
            {
                Destroy(root);
                throw;
            }
        }

        private void Build(AreaEffectEntityData area, bool justCast)
        {
            _area = area;
            _limbs = TentaclePose.Field(StableSeed(area.UniqueId), area.Blueprint.Size.Meters, Searchers, Rim);
            _roots = new Vector3[_limbs.Length];
            _planted = new bool[_limbs.Length];
            _turn = new float[_limbs.Length];
            _sink = new float[_limbs.Length];
            Vector3 centre = transform.position;
            for (int i = 0; i < _limbs.Length; i++)
            {
                float height;
                var point = centre + new Vector3(_limbs[i].RootX, 0, _limbs[i].RootZ);
                // No floor on this storey, or a wall between the root and the centre: the limb is left out.
                if (!BlackTentaclesGround.Floor(point, out height) || !BlackTentaclesGround.SameStorey(centre, new Vector3(point.x, height, point.z)) ||
                    BlackTentaclesGround.Blocked(centre, point)) continue;
                _planted[i] = true;
                _roots[i] = new Vector3(_limbs[i].RootX, height - centre.y, _limbs[i].RootZ);
            }
            _age = justCast ? 0 : 100;
            _time = (StableSeed(area.UniqueId) & 1023) * 0.1f;
            if (s_skin == null) s_skin = TentacleSkin.Paint(false);
            if (s_light == null) s_light = TentacleSkin.Paint(true);
            Shader shader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse");
            if (shader == null) throw new InvalidOperationException("No lit shader is available for the tentacles.");
            _material = new Material(shader) { name = "KMG_BlackTentacles_Material", mainTexture = s_skin };
            if (_material.HasProperty("_Glossiness")) _material.SetFloat("_Glossiness", 0.52f);
            if (_material.HasProperty("_Metallic")) _material.SetFloat("_Metallic", 0f);
            if (_material.HasProperty("_EmissionMap"))
            {
                _material.SetTexture("_EmissionMap", s_light);
                _material.SetColor("_EmissionColor", Color.white);
                _material.EnableKeyword("_EMISSION");
            }
            _builder = new TentacleMeshBuilder("KMG_BlackTentacles_Mesh", _limbs.Length + _gripSlots * LimbsPerGrip);
            gameObject.AddComponent<MeshFilter>().sharedMesh = _builder.Mesh;
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = ShadowCastingMode.On;
            TakeRoomLight();
            Pose(false);
        }

        private void TakeRoomLight()
        {
            SphericalHarmonicsL2 light;
            LightProbes.GetInterpolatedProbe(transform.position + Vector3.up, _renderer, out light);
            float keep, dim;
            TentaclePose.RoomLight(light[0, 0], light[1, 0], light[2, 0], out keep, out dim);
            if (keep >= 1 && dim >= 1) return;
            for (int part = 0; part < 9; part++)
            {
                float grey = TentaclePose.Luminance(light[0, part], light[1, part], light[2, part]);
                for (int channel = 0; channel < 3; channel++) light[channel, part] = dim * Mathf.Lerp(grey, light[channel, part], keep);
            }
            var block = new MaterialPropertyBlock();
            block.CopySHCoefficientArraysFrom(new[] { light });
            _renderer.lightProbeUsage = LightProbeUsage.CustomProvided;
            _renderer.SetPropertyBlock(block);
        }

        /// <summary>The edge and the sounds. The tentacles stand without them if the game's own parts are missing.</summary>
        private void Adorn(bool justCast)
        {
            try
            {
                _edge = BlackTentaclesEdge.Attach(transform, _area.Blueprint.Size.Meters, _roots.Where((root, i) => _planted[i]).Select(root => Mathf.Abs(root.y)).DefaultIfEmpty(0f).Max());
                _sound = gameObject.AddComponent<BlackTentaclesSound>();
                if (justCast) _sound.PlayErupt();
            }
            catch (Exception exception) { BlackTentaclesRuntime.Report("view.edge-failed", "The edge or the sounds of the tentacles are missing; everything else is unaffected.", exception); }
        }

        /// <summary>Also while the game is paused, when a player is most likely to choose.</summary>
        private void MarkChoice()
        {
            bool chosen = !_retreating && ReferenceEquals(BlackTentaclesPointer.Chosen, _area);
            if (chosen != _chosen)
            {
                _chosen = chosen;
                if (_edge != null) _edge.Show(chosen);
                if (chosen && _label == null)
                {
                    var root = new GameObject("KMG_BlackTentacles_Label");
                    root.transform.SetParent(transform, false);
                    _label = root.AddComponent<TextMesh>();
                    _label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    _label.GetComponent<MeshRenderer>().sharedMaterial = _label.font.material;
                    _label.anchor = TextAnchor.LowerCenter;
                    _label.alignment = TextAlignment.Center;
                    _label.fontSize = 64;
                    _label.characterSize = 0.075f;
                    _label.color = new Color(0.95f, 0.85f, 1f);
                }
                if (_label != null) _label.gameObject.SetActive(chosen);
            }
            if (!chosen || _label == null) return;
            double left = TimeSpan.FromTicks(BlackTentaclesRuntime.FieldOf(_area).Deadline - Game.Instance.TimeController.GameTime.Ticks).TotalSeconds;
            string share = BlackTentaclesPointer.Share;
            left = Math.Max(0, Math.Ceiling(left));
            if (left != _labelLeft || share != _labelShare)
            {
                _labelLeft = left;
                _labelShare = share;
                _label.text = "Dismiss\n" + left + " s left" + (share == null ? "" : "\n" + share + " here");
            }
            Camera camera = Camera.main;
            if (camera == null) return;
            _label.transform.rotation = camera.transform.rotation;
            _label.transform.position = LabelPlace(camera, share == null ? 2 : 3);
        }

        /// <summary>
        /// Above the centre, and higher where a creature stands there: the game draws names, health and orders over everything in
        /// the world, two metres above a creature's feet or at the mark its model has for them.
        /// </summary>
        private Vector3 LabelPlace(Camera camera, int lines)
        {
            Vector3 place = transform.position + Vector3.up * 1.5f, own = camera.WorldToViewportPoint(place);
            float width = camera.WorldToViewportPoint(place + camera.transform.right).x - own.x, height = camera.WorldToViewportPoint(place + camera.transform.up).y - own.y;
            var label = new ScreenBox { Left = own.x - 1.25f * width, Right = own.x + 1.25f * width, Bottom = own.y, Top = own.y + 0.62f * lines * height };
            var plates = new List<ScreenBox>();
            foreach (UnitEntityData unit in Game.Instance.State.Units)
            {
                if (unit == null || !unit.IsInGame || unit.View == null || !unit.IsVisibleForPlayer || unit.Descriptor.State.IsDead) continue;
                Vector3 plate = camera.WorldToViewportPoint(unit.Position + Vector3.up * 2);
                if (plate.z <= 0 || Mathf.Abs(plate.x - own.x) > 0.25f) continue;
                Transform mark = unit.View.transform.FindChildRecursive("UI_Overtip_Bone");
                if (mark != null) plate = camera.WorldToViewportPoint(mark.position);
                plates.Add(new ScreenBox { Left = plate.x - 0.05f, Right = plate.x + 0.05f, Bottom = plate.y - 0.02f, Top = plate.y + 0.075f });
            }
            return camera.ViewportToWorldPoint(new Vector3(own.x, (float)BlackTentaclesRules.FreeHeight(label, plates, 0.97), own.z));
        }

        internal void Close(UnitEntityData unit, bool settled)
        {
            if (!settled && _sound != null) _sound.PlayCatch();
            Grip grip = null;
            foreach (Grip value in _grips) if (ReferenceEquals(value.Unit, unit)) { grip = value; break; }
            if (grip == null)
            {
                int slot = Array.IndexOf(_bySlot, null);
                if (slot < 0) { slot = _gripSlots; Grow(); }
                _grips.Add(grip = new Grip { Unit = unit, Slot = slot });
                _bySlot[slot] = grip;
            }
            Measure(grip);
            grip.Holding = true;
            if (settled) grip.Emerged = grip.Closed = 1;
        }

        /// <summary>Room for twice as many held creatures. Each one is always drawn; a crowd costs a larger mesh, not a missing coil.</summary>
        private void Grow()
        {
            _gripSlots *= 2;
            Array.Resize(ref _bySlot, _gripSlots);
            TentacleMeshBuilder old = _builder;
            _builder = new TentacleMeshBuilder("KMG_BlackTentacles_Mesh", _limbs.Length + _gripSlots * LimbsPerGrip);
            GetComponent<MeshFilter>().sharedMesh = _builder.Mesh;
            Destroy(old.Mesh);
            Pose(false);
        }

        /// <summary>The creatures the rules hold now. Anyone else stops looking held, and a held one without a coil gets one.</summary>
        internal void Show(List<UnitEntityData> held)
        {
            foreach (Grip grip in _grips)
            {
                if (!grip.Holding) continue;
                bool still = false;
                foreach (UnitEntityData unit in held) if (ReferenceEquals(grip.Unit, unit)) { still = true; break; }
                grip.Holding = still;
            }
            foreach (UnitEntityData unit in held)
            {
                bool shown = false;
                foreach (Grip grip in _grips) if (grip.Holding && ReferenceEquals(grip.Unit, unit)) { shown = true; break; }
                if (!shown) Close(unit, false);
            }
        }

        internal IEnumerable<string> Shown { get { return _grips.Where(grip => grip.Holding).Select(grip => grip.Unit.UniqueId); } }

        internal void Squeeze(UnitEntityData unit)
        {
            foreach (Grip grip in _grips) if (ReferenceEquals(grip.Unit, unit)) grip.Squeeze = 1;
        }

        internal void Loosen(UnitEntityData unit)
        {
            foreach (Grip grip in _grips) if (ReferenceEquals(grip.Unit, unit)) grip.Holding = false;
        }

        // The selection footprint is wider than the legs the coil goes around.
        private static float BodyRadius(Kingmaker.View.UnitEntityView view)
        {
            return Mathf.Clamp(view.Corpulence * 0.54f, 0.22f, 2f);
        }

        private void GiveWay(float delta)
        {
            if (_time >= _nextBodies)
            {
                _nextBodies = _time + 0.25f;
                _bodies.Clear();
                float reach = _area.Blueprint.Size.Meters + 3f;
                foreach (UnitEntityData unit in Game.Instance.State.Units)
                    if (unit != null && unit.View != null && unit.IsInGame && (unit.Position - transform.position).sqrMagnitude < reach * reach) _bodies.Add(unit);
            }
            // Read once for all limbs: asking the engine for a position costs more than the arithmetic below.
            _near.Clear();
            Vector3 centre = transform.position;
            foreach (UnitEntityData unit in _bodies)
            {
                var view = unit.View;
                if (view == null) continue;
                Vector3 body = view.transform.position - centre;
                _near.Add(new Body { X = body.x, Z = body.z, Radius = BodyRadius(view) });
            }
            for (int i = 0; i < _limbs.Length; i++)
            {
                if (!_planted[i]) continue;
                float turn = 0, sink = 0, nearest = float.MaxValue;
                foreach (Body body in _near)
                {
                    float x = _roots[i].x - body.X, z = _roots[i].z - body.Z, distance = Mathf.Sqrt(x * x + z * z);
                    if (distance >= nearest) continue;
                    nearest = distance;
                    float away;
                    TentaclePose.GiveWay(distance, body.Radius, _limbs[i].Length, out away, out sink);
                    turn = away * Mathf.DeltaAngle(_limbs[i].Heading * Mathf.Rad2Deg, Mathf.Atan2(z, x) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                }
                bool settled = _age < delta * 1.5f || _age > 99 && _age < 100 + delta * 1.5f;
                _turn[i] = settled ? turn : Mathf.MoveTowards(_turn[i], turn, 2.4f * delta);
                _sink[i] = settled ? sink : Mathf.MoveTowards(_sink[i], sink, 1.8f * delta);
            }
        }

        private static void Measure(Grip grip)
        {
            var view = grip.Unit.View;
            if (view == null) return;
            grip.Feet = view.transform.position;
            float corpulence = view.Corpulence;
            grip.Radius = BodyRadius(view);
            float height = 0;
            foreach (Renderer body in view.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (body.enabled) height = Mathf.Max(height, body.bounds.max.y - grip.Feet.y);
            grip.Height = Mathf.Clamp(height <= 0 ? corpulence * 3.4f : height, 0.7f, 3.6f);
        }

        private void LateUpdate()
        {
            if (_area == null || _builder == null) { Destroy(gameObject); return; }
            if (Game.Instance == null) return;
            MarkChoice();
            if (Game.Instance.IsPaused) return;
            float delta = Time.deltaTime;
            _time += delta;
            _age += delta;
            if (!_retreating && (_area.IsEnded || _area.Destroyed || !_area.IsInState))
            {
                _retreating = true;
                if (_edge != null) _edge.enabled = false;
            }
            if (_retreating)
            {
                _ending += delta;
                foreach (Grip grip in _grips) grip.Holding = false;
                if (_ending > 1.5f) { Destroy(gameObject); return; }
            }
            for (int i = _grips.Count - 1; i >= 0; i--)
            {
                Grip grip = _grips[i];
                if (grip.Holding && grip.Unit.View != null && grip.Unit.IsInState) grip.Feet = grip.Unit.View.transform.position;
                grip.Emerged = Mathf.MoveTowards(grip.Emerged, grip.Holding || grip.Closed > 0.25f ? 1 : 0, delta / (grip.Holding ? 0.2f : SinkSeconds));
                grip.Closed = Mathf.MoveTowards(grip.Closed, grip.Holding ? 1 : 0, delta / (grip.Holding ? GrabSeconds : LoosenSeconds));
                grip.Squeeze = Mathf.MoveTowards(grip.Squeeze, 0, delta / SqueezeSeconds);
                if (grip.Holding || grip.Emerged > 0) continue;
                _grips.RemoveAt(i);
                _bySlot[grip.Slot] = null;
            }
            // Nobody sees it: the clocks above run on, and the next visible frame shows where everything has got to.
            if (!_renderer.isVisible) return;
            GiveWay(delta);
            // Above about forty frames a second the searching limbs take turns; what holds a creature moves in every frame.
            Pose(TentacleFrameLoad.TakeTurns(delta, Load.Before(Time.frameCount)) && _age > 2f && !_retreating);
        }

        private void Pose(bool half)
        {
            _turnOfFrame ^= 1;
            long started = half ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
            for (int i = 0; i < _limbs.Length; i++)
            {
                if (half && (i & 1) == _turnOfFrame) continue;
                float risen = !_planted[i] ? 0 : TentaclePose.Smooth(0, EmergeSeconds, _age - _limbs[i].Delay) *
                    (1 - TentaclePose.Smooth(0, 0.8f, _ending - _limbs[i].Delay * 0.6f));
                risen *= 1 - _sink[i];
                if (risen <= 0.001f) { _builder.Hide(i); continue; }
                TentacleShape shape = _limbs[i];
                shape.Heading += _turn[i];
                TentaclePose.Search(ref shape, _time, _search);
                float sunk = (1 - risen) * (shape.Length * 0.8f + 0.25f);
                _builder.Write(i, _roots[i] + Vector3.down * sunk, _search, shape.Radius,
                    new Vector3(Mathf.Cos(shape.Heading), 0, Mathf.Sin(shape.Heading)));
            }
            if (!half) Load.Add(Time.frameCount, (System.Diagnostics.Stopwatch.GetTimestamp() - started) * 0.5f / System.Diagnostics.Stopwatch.Frequency);
            for (int slot = 0; slot < _gripSlots; slot++)
            {
                Grip grip = _bySlot[slot];
                for (int limb = 0; limb < LimbsPerGrip; limb++)
                {
                    int index = _limbs.Length + slot * LimbsPerGrip + limb;
                    if (grip == null || grip.Emerged <= 0.001f) { _builder.Hide(index); continue; }
                    WriteGrip(index, grip, limb);
                }
            }
            float reach = _area.Blueprint.Size.Meters + 3f;
            _builder.Apply(new Bounds(Vector3.up, new Vector3(reach * 2, 12, reach * 2)));
        }

        private void WriteGrip(int index, Grip grip, int limb)
        {
            float phase = grip.Slot * 1.7f + limb * 2.1f, start = phase + limb * 2.0944f, direction = limb == 1 ? -1 : 1;
            float thickness = Mathf.Lerp(0.085f, 0.2f, Mathf.InverseLerp(0.7f, 3.6f, grip.Height)) * (limb == 2 ? 0.8f : 1f);
            // Wind-up, then a quick pull past the final size, then settle: a catch reads faster than the searching around it.
            float squeeze = Mathf.Sin(Mathf.Clamp01(grip.Squeeze) * Mathf.PI) + 0.35f * Mathf.Sin(Mathf.Clamp01(grip.Closed) * Mathf.PI);
            TentaclePose.Wrap(grip.Radius, grip.Height * (limb == 2 ? 0.7f : 1f), start, direction, limb == 2 ? 0.75f : 1.2f,
                thickness, squeeze, _time, phase, _wrap);
            var loose = new TentacleShape { Length = grip.Height * 0.95f, Radius = thickness, Heading = start + Mathf.PI, Lean = 0.15f, Bow = 0.3f, Hook = 2.4f, Rate = 0.9f, Phase = phase };
            TentaclePose.Search(ref loose, _time, _search);
            var root = new TentaclePoint(_wrap[0].X, 0, _wrap[0].Z);
            for (int ring = 0; ring < TentaclePose.Rings; ring++)
            {
                float s = ring / (float)(TentaclePose.Rings - 1);
                _wrap[ring] = TentaclePose.Mix(root + _search[ring], _wrap[ring], TentaclePose.WrapShare(grip.Closed, s));
                // A loosening tip falls onto the floor, not through it.
                if (s > 0.3f) _wrap[ring].Y = Mathf.Max(_wrap[ring].Y, TentaclePose.Thickness(thickness, s) * 0.8f);
            }
            float sunk = (1 - TentaclePose.Smooth(0, 1, grip.Emerged)) * (grip.Height * 0.9f + 0.3f);
            _builder.Write(index, grip.Feet - transform.position + Vector3.down * sunk, _wrap, thickness,
                new Vector3(-Mathf.Cos(start), 0, -Mathf.Sin(start)));
        }

        private void OnDestroy()
        {
            if (_area != null)
            {
                BlackTentaclesView registered;
                if (Open.TryGetValue(_area.UniqueId, out registered) && ReferenceEquals(registered, this)) Open.Remove(_area.UniqueId);
            }
            if (_builder != null) Destroy(_builder.Mesh);
            if (_material != null) Destroy(_material);
        }

        private static int StableSeed(string id)
        {
            uint hash = 2166136261;
            foreach (char c in id) hash = unchecked((hash ^ c) * 16777619);
            return (int)(hash & 0x7fffffff);
        }
    }
}
