using System;
using System.Collections.Generic;
using System.Linq;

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
    /// <para>Plan-view (x, z) arithmetic only; heights, floor queries, bones
    /// and the slap belong to the attachment. Plain arithmetic, so the domain
    /// tests compile it. Commands, collision, speed, reach and contact are
    /// untouched.</para>
    /// </summary>
    internal sealed class SalamanderTailTrail
    {
        /// <summary>Minimum travel before the waist lays a new path vertex.</summary>
        internal const float Spacing = .05f;
        /// <summary>Serpentine lateral half-width of the laid path.</summary>
        internal const float SerpentineAmplitude = .45f;
        /// <summary>Distance travelled per full serpentine wave.</summary>
        internal const float SerpentineWavelength = 2f;
        /// <summary>Travel over which a newly laid path takes on its full serpentine offset.</summary>
        internal const float EntryMeters = .6f;
        /// <summary>Extra laid path kept beyond the tail tip.</summary>
        internal const float Margin = 1f;

        private readonly double[] _arc;
        private readonly double _length;
        // Laid vertices, newest first: x, z and the travel at which each was laid.
        private readonly List<double[]> _laid = new List<double[]>();
        private double _rootX, _rootZ;

        internal SalamanderTailTrail(float[][] rest)
        {
            if (rest == null || rest.Length != SalamanderTailGait.PointCount)
                throw new ArgumentException("Eleven original tail points are required.", "rest");
            foreach (float[] point in rest)
                if (point == null || point.Length != 3 || !Finite(point[0]) || !Finite(point[1]) || !Finite(point[2]))
                    throw new ArgumentException("Original tail points must be finite (x, y, z).", "rest");
            _arc = new double[rest.Length];
            for (int i = 1; i < rest.Length; i++)
                _arc[i] = _arc[i - 1] + Math.Sqrt(Square(rest[i][0] - rest[i - 1][0]) + Square(rest[i][2] - rest[i - 1][2]));
            _length = _arc[rest.Length - 1];
            if (_length <= 1e-6) throw new ArgumentException("The original tail has no plan-view length.", "rest");
        }

        /// <summary>Plan-view arc length of each original tail point from the waist.</summary>
        internal double Arc(int index) { return _arc[index]; }
        internal double Length { get { return _length; } }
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
        /// the waist is <see cref="Spacing"/> from the newest laid vertex.
        /// </summary>
        internal void Advance(double x, double z)
        {
            if (!Seeded) throw new InvalidOperationException("The trail is not laid.");
            if (!Finite(x) || !Finite(z)) throw new ArgumentException("The waist position must be finite.");
            Travelled += Math.Sqrt(Square(x - _rootX) + Square(z - _rootZ));
            _rootX = x; _rootZ = z;
            double[] newest = _laid[0];
            if (Math.Sqrt(Square(x - newest[0]) + Square(z - newest[1])) >= Spacing)
                _laid.Insert(0, new[] { x, z, Travelled });
            Trim();
        }

        private void Trim()
        {
            double sum = Math.Sqrt(Square(_laid[0][0] - _rootX) + Square(_laid[0][1] - _rootZ));
            for (int i = 1; i < _laid.Count; i++)
            {
                sum += Math.Sqrt(Square(_laid[i][0] - _laid[i - 1][0]) + Square(_laid[i][1] - _laid[i - 1][1]));
                if (sum > _length + Margin && i + 1 < _laid.Count) { _laid.RemoveRange(i + 1, _laid.Count - i - 1); return; }
            }
        }

        /// <summary>
        /// The eleven tail points in plan view (x, z), waist first. The idle
        /// sway is a small lateral wave applied on top, at the given amplitude and
        /// phase, that holds the waist still.
        /// </summary>
        internal double[][] Points(double swayAmplitude, double swayPhase)
        {
            if (!Seeded) throw new InvalidOperationException("The trail is not laid.");
            if (!Finite(swayAmplitude) || !Finite(swayPhase)) throw new ArgumentException("The sway must be finite.");
            double[] pathX, pathZ;
            Path(out pathX, out pathZ);
            int count = pathX.Length;
            var result = new double[_arc.Length][];
            int segment = 1; double walked = 0;
            for (int point = 0; point < _arc.Length; point++)
            {
                double target = _arc[point];
                while (segment < count - 1 &&
                       walked + Math.Sqrt(Square(pathX[segment] - pathX[segment - 1]) + Square(pathZ[segment] - pathZ[segment - 1])) < target)
                {
                    walked += Math.Sqrt(Square(pathX[segment] - pathX[segment - 1]) + Square(pathZ[segment] - pathZ[segment - 1]));
                    segment++;
                }
                double sx = pathX[segment] - pathX[segment - 1], sz = pathZ[segment] - pathZ[segment - 1];
                double span = Math.Sqrt(sx * sx + sz * sz);
                double along = span < 1e-9 ? 0 : (target - walked) / span;
                // Past the laid path the tail continues straight along its last segment.
                double px = pathX[segment - 1] + sx * along, pz = pathZ[segment - 1] + sz * along;
                if (point > 0 && span >= 1e-9 && swayAmplitude != 0)
                {
                    double sway = swayAmplitude * SalamanderTailGait.Ramp((float)(target / _length)) *
                        Math.Sin(2 * Math.PI * target / SalamanderTailGait.Wavelength - swayPhase);
                    px += sz / span * sway; pz -= sx / span * sway;
                }
                result[point] = new[] { px, pz };
            }
            return result;
        }

        /// <summary>The laid path in plan view, waist first, each vertex moved by its serpentine offset.</summary>
        internal double[][] Path()
        {
            if (!Seeded) throw new InvalidOperationException("The trail is not laid.");
            double[] x, z;
            Path(out x, out z);
            return x.Select((value, index) => new[] { value, z[index] }).ToArray();
        }

        private void Path(out double[] pathX, out double[] pathZ)
        {
            int count = _laid.Count + 1;
            var baseX = new double[count]; var baseZ = new double[count]; var lay = new double[count];
            baseX[0] = _rootX; baseZ[0] = _rootZ; lay[0] = Travelled;
            for (int i = 0; i < _laid.Count; i++) { baseX[i + 1] = _laid[i][0]; baseZ[i + 1] = _laid[i][1]; lay[i + 1] = _laid[i][2]; }
            pathX = new double[count]; pathZ = new double[count];
            double baseArc = 0;
            for (int i = 0; i < count; i++)
            {
                if (i > 0) baseArc += Math.Sqrt(Square(baseX[i] - baseX[i - 1]) + Square(baseZ[i] - baseZ[i - 1]));
                double nx, nz;
                Normal(baseX, baseZ, i, out nx, out nz);
                // Lay distance is fixed for a laid vertex, so its offset is too;
                // only the waist ramp changes it near the body.
                double laid = lay[i];
                // The first metres of travel fade the wave in; rest vertices carry none.
                double entry = laid <= 0 ? 0 : Smooth(Math.Min(1, laid / EntryMeters));
                double offset = SerpentineAmplitude * entry * SalamanderTailGait.Ramp((float)Math.Min(1, baseArc / _length)) *
                    Math.Sin(2 * Math.PI * laid / SerpentineWavelength);
                pathX[i] = baseX[i] + nx * offset; pathZ[i] = baseZ[i] + nz * offset;
            }
        }

        private static void Normal(double[] x, double[] z, int i, out double nx, out double nz)
        {
            int a = Math.Max(0, i - 1), b = Math.Min(x.Length - 1, i + 1);
            double tx = x[b] - x[a], tz = z[b] - z[a];
            double m = Math.Sqrt(tx * tx + tz * tz);
            if (m < 1e-9) { nx = 0; nz = 0; return; }
            nx = tz / m; nz = -tx / m;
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
