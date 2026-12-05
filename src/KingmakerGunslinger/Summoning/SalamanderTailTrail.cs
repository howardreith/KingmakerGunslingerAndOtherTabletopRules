using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// The Salamander's trailing coil (Tabletop follow-up Sprint 5, VIS-07).
    ///
    /// <para>The authored coil used to stay fixed in the renderer's frame while
    /// a lateral wave ran over it, so every travelled metre slid the whole coil
    /// sideways over the ground and a turn swung it rigidly around the body.
    /// Here the coil lies along a world-space path instead. The path starts as
    /// the authored rest coil, in plan view, under the waist. As the waist
    /// advances it deposits new path vertices, each with a serpentine lateral
    /// offset that depends only on the distance travelled when the vertex was
    /// laid. The eleven tail points sit at their authored arc lengths along the
    /// offset path. A laid vertex therefore never moves in the world beyond the
    /// waist ramp: the tail slides along its own curve, like a snake, and does
    /// not skate sideways. A turn in place leaves the path, and so the coil,
    /// where it lies.</para>
    ///
    /// <para>Where the path folds back on itself (the waist reverses over its
    /// own trail), points at authored arc lengths along the fold can lie much
    /// closer than their authored spacing, which would pinch the skinned coil.
    /// Every segment is therefore held to at least <see cref="MinimumChordRatio"/>
    /// of its authored length: the point is pushed out along the segment's own
    /// direction. On an ordinary serpentine the chords are within a few percent
    /// of the arc, and even a sharp right-angle corner sampled mid-segment keeps
    /// about 0.71 of it, above this floor: it acts only at a fold.</para>
    ///
    /// <para>All lengths scale with the view: the arc lengths come from the
    /// authored rest points times <c>scale</c>, and the spacing, serpentine,
    /// entry and margin scale with it, so an enlarged Salamander lays the same
    /// shape larger. Plan-view (x, z) arithmetic only; heights, floor queries,
    /// bones and the slap belong to the attachment. Plain arithmetic, so the
    /// domain tests compile it. Commands, collision, speed, reach and contact
    /// are untouched.</para>
    /// </summary>
    internal sealed class SalamanderTailTrail
    {
        /// <summary>Minimum travel (at scale 1) before the waist lays a new path vertex.</summary>
        internal const float Spacing = .05f;
        /// <summary>Serpentine lateral half-width of the laid path (at scale 1).</summary>
        internal const float SerpentineAmplitude = .45f;
        /// <summary>Distance travelled per full serpentine wave (at scale 1).</summary>
        internal const float SerpentineWavelength = 2f;
        /// <summary>Travel over which a newly laid path takes on its full serpentine offset (at scale 1).</summary>
        internal const float EntryMeters = .6f;
        /// <summary>Extra laid path kept beyond the tail tip (at scale 1).</summary>
        internal const float Margin = 1f;
        /// <summary>No segment of the placed coil is shorter than this share of its authored length.</summary>
        internal const double MinimumChordRatio = .6;
        internal const double MinimumScale = .25, MaximumScale = 4;

        private readonly double[] _arc;
        private readonly double _length;
        private readonly double _scale, _spacing, _amplitude, _wavelength, _entry, _margin;
        // Laid vertices, newest first: x, z and the travel at which each was laid.
        private readonly List<double[]> _laid = new List<double[]>();
        private double _rootX, _rootZ;
        // Reused per-frame buffers (the attachment calls Fill every frame).
        private double[] _baseX = new double[0], _baseZ = new double[0], _lay = new double[0];
        private double[] _pathX = new double[0], _pathZ = new double[0];

        internal SalamanderTailTrail(float[][] rest) : this(rest, 1) { }

        internal SalamanderTailTrail(float[][] rest, double scale)
        {
            if (rest == null || rest.Length != SalamanderTailGait.PointCount)
                throw new ArgumentException("Eleven original tail points are required.", "rest");
            foreach (float[] point in rest)
                if (point == null || point.Length != 3 || !Finite(point[0]) || !Finite(point[1]) || !Finite(point[2]))
                    throw new ArgumentException("Original tail points must be finite (x, y, z).", "rest");
            if (!Finite(scale) || scale < MinimumScale || scale > MaximumScale)
                throw new ArgumentOutOfRangeException("scale", "The view scale must lie in [0.25, 4].");
            _scale = scale;
            _spacing = Spacing * scale; _amplitude = SerpentineAmplitude * scale; _wavelength = SerpentineWavelength * scale;
            _entry = EntryMeters * scale; _margin = Margin * scale;
            _arc = new double[rest.Length];
            for (int i = 1; i < rest.Length; i++)
                _arc[i] = _arc[i - 1] + scale * Math.Sqrt(Square(rest[i][0] - rest[i - 1][0]) + Square(rest[i][2] - rest[i - 1][2]));
            _length = _arc[rest.Length - 1];
            if (_length <= 1e-6) throw new ArgumentException("The original tail has no plan-view length.", "rest");
        }

        /// <summary>Plan-view arc length of each original tail point from the waist (scaled).</summary>
        internal double Arc(int index) { return _arc[index]; }
        internal double Length { get { return _length; } }
        internal double Scale { get { return _scale; } }
        /// <summary>Planar distance the waist has travelled since the coil was last laid at rest.</summary>
        internal double Travelled { get; private set; }
        internal bool Seeded { get; private set; }
        internal int LaidVertices { get { return _laid.Count; } }

        /// <summary>
        /// Lays the authored coil at rest: <paramref name="restWorld"/> holds the
        /// eleven rest points already placed in the world (x, z), waist first.
        /// </summary>
        internal void Seed(double[][] restWorld)
        {
            if (restWorld == null || restWorld.Length != SalamanderTailGait.PointCount)
                throw new ArgumentException("Eleven placed rest points are required.", "restWorld");
            foreach (double[] point in restWorld)
                if (point == null || point.Length != 2 || !Finite(point[0]) || !Finite(point[1]))
                    throw new ArgumentException("Placed rest points must be finite (x, z).", "restWorld");
            _laid.Clear();
            // Rest vertices were never travelled over: they carry a negative lay
            // distance, which keeps the serpentine offset off the authored coil.
            for (int i = 1; i < restWorld.Length; i++)
                _laid.Add(new[] { restWorld[i][0], restWorld[i][1], -_arc[i] });
            _rootX = restWorld[0][0]; _rootZ = restWorld[0][1];
            Travelled = 0;
            Seeded = true;
        }

        /// <summary>
        /// Moves the waist to (x, z). Travel accumulates; a vertex is laid once
        /// the waist is one (scaled) spacing from the newest laid vertex.
        /// </summary>
        internal void Advance(double x, double z)
        {
            if (!Seeded) throw new InvalidOperationException("The trail is not laid.");
            if (!Finite(x) || !Finite(z)) throw new ArgumentException("The waist position must be finite.");
            Travelled += Math.Sqrt(Square(x - _rootX) + Square(z - _rootZ));
            _rootX = x; _rootZ = z;
            double[] newest = _laid[0];
            if (Math.Sqrt(Square(x - newest[0]) + Square(z - newest[1])) >= _spacing)
                _laid.Insert(0, new[] { x, z, Travelled });
            Trim();
        }

        private void Trim()
        {
            double sum = Math.Sqrt(Square(_laid[0][0] - _rootX) + Square(_laid[0][1] - _rootZ));
            for (int i = 1; i < _laid.Count; i++)
            {
                sum += Math.Sqrt(Square(_laid[i][0] - _laid[i - 1][0]) + Square(_laid[i][1] - _laid[i - 1][1]));
                if (sum > _length + _margin && i + 1 < _laid.Count) { _laid.RemoveRange(i + 1, _laid.Count - i - 1); return; }
            }
        }

        /// <summary>
        /// The eleven tail points in plan view (x, z), waist first. The idle
        /// sway is a small lateral wave applied on top, at the given amplitude and
        /// phase, that holds the waist still. Allocates; the attachment uses
        /// <see cref="Fill"/>.
        /// </summary>
        internal double[][] Points(double swayAmplitude, double swayPhase)
        {
            var xs = new double[_arc.Length]; var zs = new double[_arc.Length];
            Fill(swayAmplitude, swayPhase, xs, zs);
            var result = new double[_arc.Length][];
            for (int i = 0; i < result.Length; i++) result[i] = new[] { xs[i], zs[i] };
            return result;
        }

        /// <summary>Points, written into caller-owned arrays of eleven (no allocation once warm).</summary>
        internal void Fill(double swayAmplitude, double swayPhase, double[] xs, double[] zs)
        {
            if (!Seeded) throw new InvalidOperationException("The trail is not laid.");
            if (!Finite(swayAmplitude) || !Finite(swayPhase)) throw new ArgumentException("The sway must be finite.");
            if (xs == null || zs == null || xs.Length != _arc.Length || zs.Length != _arc.Length)
                throw new ArgumentException("Eleven-point output arrays are required.");
            int count = BuildPath();
            int segment = 1; double walked = 0;
            double swayWavelength = SalamanderTailGait.Wavelength * _scale;
            for (int point = 0; point < _arc.Length; point++)
            {
                double target = _arc[point];
                while (segment < count - 1 &&
                       walked + Math.Sqrt(Square(_pathX[segment] - _pathX[segment - 1]) + Square(_pathZ[segment] - _pathZ[segment - 1])) < target)
                {
                    walked += Math.Sqrt(Square(_pathX[segment] - _pathX[segment - 1]) + Square(_pathZ[segment] - _pathZ[segment - 1]));
                    segment++;
                }
                double sx = _pathX[segment] - _pathX[segment - 1], sz = _pathZ[segment] - _pathZ[segment - 1];
                double span = Math.Sqrt(sx * sx + sz * sz);
                double along = span < 1e-9 ? 0 : (target - walked) / span;
                // Past the laid path the tail continues straight along its last segment.
                double px = _pathX[segment - 1] + sx * along, pz = _pathZ[segment - 1] + sz * along;
                if (point > 0 && span >= 1e-9 && swayAmplitude != 0)
                {
                    double sway = swayAmplitude * SalamanderTailGait.Ramp((float)(target / _length)) *
                        Math.Sin(2 * Math.PI * target / swayWavelength - swayPhase);
                    px += sz / span * sway; pz -= sx / span * sway;
                }
                xs[point] = px; zs[point] = pz;
            }
            HoldChords(xs, zs);
        }

        // Each segment at least MinimumChordRatio of its authored length,
        // pushed out along its own direction (or the previous one if the two
        // points coincide), waist outwards.
        private void HoldChords(double[] xs, double[] zs)
        {
            double dirX = 0, dirZ = 0;
            for (int i = 1; i < xs.Length; i++)
            {
                double minimum = MinimumChordRatio * (_arc[i] - _arc[i - 1]);
                double dx = xs[i] - xs[i - 1], dz = zs[i] - zs[i - 1];
                double chord = Math.Sqrt(dx * dx + dz * dz);
                if (chord > 1e-9) { dirX = dx / chord; dirZ = dz / chord; }
                if (chord >= minimum) continue;
                if (dirX == 0 && dirZ == 0) { dirX = 1; dirZ = 0; }
                xs[i] = xs[i - 1] + dirX * minimum; zs[i] = zs[i - 1] + dirZ * minimum;
            }
        }

        /// <summary>The laid path in plan view, waist first, each vertex moved by its serpentine offset. Allocates.</summary>
        internal double[][] Path()
        {
            if (!Seeded) throw new InvalidOperationException("The trail is not laid.");
            int count = BuildPath();
            var result = new double[count][];
            for (int i = 0; i < count; i++) result[i] = new[] { _pathX[i], _pathZ[i] };
            return result;
        }

        private int BuildPath()
        {
            int count = _laid.Count + 1;
            if (_baseX.Length < count)
            {
                int size = Math.Max(count, _baseX.Length * 2);
                _baseX = new double[size]; _baseZ = new double[size]; _lay = new double[size];
                _pathX = new double[size]; _pathZ = new double[size];
            }
            _baseX[0] = _rootX; _baseZ[0] = _rootZ; _lay[0] = Travelled;
            for (int i = 0; i < _laid.Count; i++) { _baseX[i + 1] = _laid[i][0]; _baseZ[i + 1] = _laid[i][1]; _lay[i + 1] = _laid[i][2]; }
            double baseArc = 0;
            for (int i = 0; i < count; i++)
            {
                if (i > 0) baseArc += Math.Sqrt(Square(_baseX[i] - _baseX[i - 1]) + Square(_baseZ[i] - _baseZ[i - 1]));
                double nx, nz;
                Normal(_baseX, _baseZ, count, i, out nx, out nz);
                // Lay distance is fixed for a laid vertex, so its offset is too;
                // only the waist ramp changes it near the body.
                double laid = _lay[i];
                // The first metres of travel fade the wave in; rest vertices carry none.
                double entry = laid <= 0 ? 0 : Smooth(Math.Min(1, laid / _entry));
                double offset = _amplitude * entry * SalamanderTailGait.Ramp((float)Math.Min(1, baseArc / _length)) *
                    Math.Sin(2 * Math.PI * laid / _wavelength);
                _pathX[i] = _baseX[i] + nx * offset; _pathZ[i] = _baseZ[i] + nz * offset;
            }
            return count;
        }

        private static void Normal(double[] x, double[] z, int count, int i, out double nx, out double nz)
        {
            int a = Math.Max(0, i - 1), b = Math.Min(count - 1, i + 1);
            double tx = x[b] - x[a], tz = z[b] - z[a];
            double m = Math.Sqrt(tx * tx + tz * tz);
            if (m < 1e-9) { nx = 0; nz = 0; return; }
            nx = tz / m; nz = -tx / m;
        }

        /// <summary>
        /// The signed turn about the vertical, in degrees in (-180, 180], that
        /// takes the plan heading (fromX, fromZ) to (toX, toZ), in Unity's
        /// convention (a positive angle about +y turns +z toward +x). Zero when
        /// either heading has no plan length. The attachment turns each tail
        /// bone by this yaw and then pitches it in the vertical plane, so the
        /// coil's cross-section never rolls, however far the laid path's heading
        /// is from the authored coil's (a minimal-arc rotation between two nearly
        /// opposite segments can tip the cross-section over instead).
        /// </summary>
        internal static double HeadingTurnDegrees(double fromX, double fromZ, double toX, double toZ)
        {
            if (!Finite(fromX) || !Finite(fromZ) || !Finite(toX) || !Finite(toZ)) throw new ArgumentException("Headings must be finite.");
            if (fromX * fromX + fromZ * fromZ < 1e-18 || toX * toX + toZ * toZ < 1e-18) return 0;
            double angle = Math.Atan2(fromZ * toX - fromX * toZ, fromX * toX + fromZ * toZ) * 180 / Math.PI;
            return angle <= -180 ? 180 : angle;
        }

        private static double Smooth(double u)
        {
            u = Math.Max(0, Math.Min(1, u));
            return u * u * (3 - 2 * u);
        }

        private static double Square(double value) { return value * value; }
        private static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
    }
}
