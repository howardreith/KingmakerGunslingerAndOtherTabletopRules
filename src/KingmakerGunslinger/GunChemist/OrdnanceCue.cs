using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using UnityEngine;

namespace KingmakerGunslinger.GunChemist
{
    // Fixed at discharge. One owned mesh and material per short cue, with no
    // projectile, audio, physics, pooled state or Unity/game random draws.
    internal sealed class OrdnanceCue : MonoBehaviour
    {
        internal static int Fans { get; private set; }
        internal static int Impacts { get; private set; }
        internal static int Rings { get; private set; }
        internal static int Failed { get; private set; }
        internal static int Active { get; private set; }
        internal static string Last { get; private set; }

        private Mesh _mesh;
        private Material _material;
        private readonly List<Vector3> _vertices = new List<Vector3>(512);
        private readonly List<int> _indices = new List<int>(1200);
        private readonly List<Color> _colors = new List<Color>(512);
        private object _area;
        private float _elapsed, _radius, _rise;
        private bool _fan, _counted;
        private ContactCue _kind;

        internal static void Cone(UnitEntityData caster, ItemEntityWeapon item, Vector3 aim)
        {
            try
            {
                Vector3 forward = aim - caster.EyePosition;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.000001f) return;
                bool offHand;
                var muzzle = caster.View == null ? null : Assets.FirearmMuzzleDischargeCue.FindMuzzle(caster, item, out offHand);
                var origin = caster.Position;
                origin.y = muzzle == null ? Mathf.Lerp(origin.y, caster.EyePosition.y, 0.65f) : muzzle.position.y;
                float distance = Scatter.ScatterConeDistanceService.BlunderbussConeDistanceFeet * 0.3048f;
                float slope = (aim.y - caster.Position.y) / Mathf.Max(1f, forward.magnitude);
                if (Show(origin, Quaternion.LookRotation(forward), ContactCue.Fire, true, distance,
                    Mathf.Clamp(slope * distance, -1.4f, 1.4f)))
                {
                    Fans++;
                    Last = "cone/" + caster.UniqueId + "/" + forward.normalized;
                }
            }
            catch (Exception) { Failed++; }
        }

        internal static void Impact(UnitEntityData target, OrdnanceInfusionRecord record, int applied, DispelOutcome dispel)
        {
            try
            {
                var kind = OrdnanceCuePolicy.Contact(record.ModifierCode, record.RiderFlags, applied, dispel);
                bool ring = ExplodingBulletRules.Splashes(record.ModifierCode, true);
                if (kind == ContactCue.None && !ring) return;
                float radius = ring ? ExplodingBulletRules.AdjacentEdgeMeters +
                    (target.View == null ? 0f : target.View.Corpulence) : 0f;
                var center = Vector3.Lerp(target.Position, target.EyePosition, 0.62f);
                if (!Show(center, Quaternion.identity, kind, false, radius, target.Position.y - center.y + 0.08f)) return;
                if (kind != ContactCue.None) Impacts++;
                if (ring) Rings++;
                Last = kind + "/" + target.UniqueId + "/" + record.CreatorId + "/" + record.ModifierCode;
            }
            catch (Exception) { Failed++; }
        }

        private static bool Show(Vector3 position, Quaternion rotation, ContactCue kind, bool fan,
            float radius, float rise)
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader == null || !shader.isSupported || Game.Instance == null) { Failed++; return false; }
            var root = new GameObject(fan ? "KMG Dragon fan" : "KMG Ordnance contact");
            try
            {
                root.transform.position = position;
                root.transform.rotation = rotation;
                var cue = root.AddComponent<OrdnanceCue>();
                cue._area = Game.Instance.CurrentlyLoadedArea;
                cue._mesh = new Mesh { name = "KMG transient light" };
                cue._mesh.MarkDynamic();
                cue._material = new Material(shader);
                root.AddComponent<MeshFilter>().sharedMesh = cue._mesh;
                var renderer = root.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = cue._material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                cue._kind = kind;
                cue._fan = fan;
                cue._radius = radius;
                cue._rise = rise;
                cue.Draw(0f);
                cue._counted = true;
                Active++;
                return true;
            }
            catch (Exception)
            {
                Destroy(root);
                throw;
            }
        }

        private void Update()
        {
            try
            {
                var game = Game.Instance;
                if (game == null || !ReferenceEquals(_area, game.CurrentlyLoadedArea)) { Destroy(gameObject); return; }
                if (game.IsPaused) return;
                _elapsed += Time.deltaTime;
                float t = _elapsed / (_fan ? 0.52f : 0.34f);
                if (t >= 1f) Destroy(gameObject);
                else Draw(t);
            }
            catch (Exception) { Failed++; Destroy(gameObject); }
        }

        private void OnDestroy()
        {
            if (_counted) Active--;
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
        }

        private static Vector3 Direction(float radians)
        {
            return new Vector3(Mathf.Sin(radians), 0, Mathf.Cos(radians));
        }

        private void Tri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        {
            int i = _vertices.Count;
            _vertices.Add(a); _vertices.Add(b); _vertices.Add(c);
            _colors.Add(ca); _colors.Add(cb); _colors.Add(cc);
            _indices.Add(i); _indices.Add(i + 1); _indices.Add(i + 2);
        }

        private void Spark(Vector3 at, Vector3 axis, Vector3 side, Color tint)
        {
            Tri(at, at + axis, at + side, tint, Color.clear, Color.clear);
            Tri(at, at + side, at - axis, tint, Color.clear, Color.clear);
            Tri(at, at - axis, at - side, tint, Color.clear, Color.clear);
            Tri(at, at - side, at + axis, tint, Color.clear, Color.clear);
        }

        private static Color Hue(ContactCue kind)
        {
            switch (kind)
            {
                case ContactCue.Acid: return new Color(0.48f, 1f, 0.11f);
                case ContactCue.Force: return new Color(0.41f, 0.55f, 1f);
                case ContactCue.Holy: return new Color(1f, 0.94f, 0.58f);
                case ContactCue.Dispelling: return new Color(0.43f, 1f, 1f);
                case ContactCue.Tanglefoot: return new Color(0.9f, 0.71f, 0.24f);
                case ContactCue.Curse: return new Color(0.8f, 0.32f, 1f);
                case ContactCue.Choking: return new Color(0.6f, 0.66f, 0.36f);
                case ContactCue.Blinding: return Color.white;
                case ContactCue.Burning: return new Color(1f, 0.21f, 0.04f);
                default: return new Color(1f, 0.59f, 0.08f);
            }
        }

        private void Draw(float t)
        {
            _vertices.Clear(); _colors.Clear(); _indices.Clear();
            float fade = 1f - t * t;
            if (_fan)
            {
                float reach = _radius * Mathf.Lerp(0.28f, 1f, Mathf.Min(1f, 3.4f * t));
                var core = new Color(1f, 0.92f, 0.5f, 0.91f * fade);
                var fire = new Color(1f, 0.31f, 0.035f, 0.62f * fade);
                for (int i = 0; i < 28; i++)
                {
                    // Same 45-degree half-angle as WouldTargetPointCone.
                    float a = (i / 28f - 0.5f) * Mathf.PI * 0.5f;
                    float step = Mathf.PI / 56f;
                    Vector3 slope = Vector3.up * (_rise / _radius);
                    var left = Direction(a) + slope;
                    var right = Direction(a + step) + slope;
                    var mid = Direction(a + step * 0.5f) + slope;
                    var l = left * (reach * 0.63f);
                    var r = right * (reach * 0.63f);
                    var tip = mid * (reach * (0.93f + 0.07f * Mathf.Sin(7f * i + 14f * t))) +
                        Vector3.up * (0.07f + 0.28f * t);
                    Tri(mid * 0.24f, l, r, core, fire, fire);
                    Tri(l, tip, r, fire, Color.clear, fire);
                    Spark(mid * reach * (0.36f + 0.19f * Mathf.Cos(11f * i + 9f * t)), mid * 0.95f,
                        (right - left) * 2.6f, core);
                    Spark(tip, mid * 0.22f + Vector3.up * 0.15f, (right - left) * 1.8f, core);
                }
            }
            else
            {
                var hue = Hue(_kind);
                hue.a = fade;
                if (_kind != ContactCue.None)
                {
                    float size = 0.46f * (1f - 0.66f * t);
                    Spark(Vector3.zero, Vector3.forward * size, Vector3.right * size, hue);
                    Spark(Vector3.zero, Vector3.up * size, Vector3.right * size,
                        Color.Lerp(hue, new Color(1f, 1f, 1f, fade), 0.65f));
                    for (int i = 0; i < 13; i++)
                    {
                        var ray = Direction(i * 2.4f);
                        float distance = _kind == ContactCue.Force ? (1f - t) * 0.52f :
                            (0.08f + 0.54f * t) * (0.7f + 0.3f * Mathf.Cos(i * 11f));
                        float lift = _kind == ContactCue.Force ? 0 :
                            t * (0.24f + 0.43f * Mathf.Sin(i * 3.1f)) - t * t * 0.28f;
                        Spark(ray * distance + Vector3.up * lift, ray * 0.17f + Vector3.up * 0.08f,
                            Vector3.Cross(ray, Vector3.up) * 0.087f, hue);
                    }
                }
                if (_radius > 0f)
                {
                    float radius = _radius * Mathf.Min(1f, 0.17f + 1.55f * t);
                    var up = Vector3.up * _rise;
                    for (int i = 0; i < 40; i++)
                    {
                        var a = Direction(i * Mathf.PI / 20f);
                        var b = Direction((i + 1) * Mathf.PI / 20f);
                        var l = up + a * radius;
                        var r = up + b * radius;
                        Tri(l, r, l - a * 0.11f, hue, hue, Color.clear);
                        Tri(r, r - b * 0.11f, l - a * 0.11f, hue, Color.clear, Color.clear);
                    }
                }
            }
            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_indices, 0);
            _mesh.RecalculateBounds();
        }
    }
}
